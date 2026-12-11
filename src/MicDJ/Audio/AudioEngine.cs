using MicDJ.Core;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace MicDJ.Audio;

internal sealed class AudioEngine : IAudioEngine
{
    private const int OutputLatencyMilliseconds = 60;
    private const int MonitorLatencyMilliseconds = 80;
    private static readonly TimeSpan MicrophoneBufferDuration = TimeSpan.FromMilliseconds(300);
    private static readonly TimeSpan MonitorBufferDuration = TimeSpan.FromMilliseconds(200);

    private readonly List<MMDevice> devices = [];
    private WasapiCapture? capture;
    private WasapiOut? output;
    private WasapiOut? monitor;
    private MixProvider? mixer;
    private MonitorRoutingProvider? routing;
    private volatile bool stopping;

    public event Action<string>? Failed;

    public bool MicrophoneEnabled
    {
        set
        {
            if (mixer != null) mixer.MicrophoneEnabled = value;
        }
    }

    public bool MonitorMicrophone
    {
        set
        {
            if (routing != null) routing.MonitorMicrophone = value;
        }
    }

    public bool MonitorSounds
    {
        set
        {
            if (routing != null) routing.MonitorSounds = value;
        }
    }

    public float SoundVolume
    {
        set
        {
            if (mixer != null) mixer.SoundVolume = value;
        }
    }

    public bool IsPlaying => mixer?.IsPlaying == true;

    public void Start(
        string microphone,
        string? destination,
        string headphones,
        bool micEnabled,
        bool monitorMicrophone,
        bool monitorSounds)
    {
        stopping = false;
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            var microphoneBuffer = InitializeCapture(OpenDevice(enumerator, microphone));
            mixer = new MixProvider(AudioSampleNormalizer.Normalize(microphoneBuffer.ToSampleProvider()))
            {
                MicrophoneEnabled = micEnabled
            };
            var monitorBuffer = CreateBuffer(mixer.WaveFormat, MonitorBufferDuration);
            routing = new MonitorRoutingProvider(mixer, monitorBuffer, previewOnly: destination == null)
            {
                MonitorMicrophone = monitorMicrophone,
                MonitorSounds = monitorSounds
            };

            InitializeOutput(OpenDevice(enumerator, destination ?? headphones), routing);
            if (destination != null)
            {
                InitializeMonitor(OpenDevice(enumerator, headphones), monitorBuffer);
                monitor!.Play();
            }
            capture!.StartRecording();
            output!.Play();
        }
        catch (Exception startError)
        {
            try
            {
                Dispose();
            }
            catch (Exception disposeError)
            {
                throw new AggregateException(startError, disposeError);
            }
            throw;
        }
    }

    public void Play(float[] samples) => mixer?.Play(samples);

    public void StopSound() => mixer?.StopSound();

    private MMDevice OpenDevice(MMDeviceEnumerator enumerator, string id)
    {
        var device = enumerator.GetDevice(id);
        devices.Add(device);
        return device;
    }

    private BufferedWaveProvider InitializeCapture(MMDevice device)
    {
        capture = new WasapiCapture(device);
        var buffer = CreateBuffer(capture.WaveFormat, MicrophoneBufferDuration);
        capture.DataAvailable += (_, e) => buffer.AddSamples(e.Buffer, 0, e.BytesRecorded);
        capture.RecordingStopped += CaptureStopped;
        return buffer;
    }

    private void InitializeOutput(MMDevice device, IWaveProvider source)
    {
        output = new WasapiOut(device, AudioClientShareMode.Shared, true, OutputLatencyMilliseconds);
        output.Init(source);
        output.PlaybackStopped += OutputStopped;
    }

    private void InitializeMonitor(MMDevice device, IWaveProvider source)
    {
        monitor = new WasapiOut(device, AudioClientShareMode.Shared, true, MonitorLatencyMilliseconds);
        monitor.Init(source);
        monitor.PlaybackStopped += MonitorStopped;
    }

    private static BufferedWaveProvider CreateBuffer(WaveFormat format, TimeSpan duration) => new(format)
    {
        BufferDuration = duration,
        DiscardOnBufferOverflow = true,
        ReadFully = true
    };

    private void CaptureStopped(object? sender, StoppedEventArgs e) =>
        ReportFailure(e.Exception, "Microphone capture was interrupted.");

    private void OutputStopped(object? sender, StoppedEventArgs e) =>
        ReportFailure(e.Exception, "Audio output stopped.");

    private void MonitorStopped(object? sender, StoppedEventArgs e) =>
        ReportFailure(e.Exception, "Audio monitoring stopped.");

    private void ReportFailure(Exception? exception, string message)
    {
        if (!stopping) Failed?.Invoke(exception?.Message ?? message);
    }

    public void Dispose()
    {
        stopping = true;
        List<Exception> errors = [];
        if (capture != null)
        {
            Release(capture.StopRecording, errors);
            Release(capture.Dispose, errors);
            capture = null;
        }
        ReleasePlayback(ref output, errors);
        ReleasePlayback(ref monitor, errors);
        foreach (var device in devices)
            Release(device.Dispose, errors);

        devices.Clear();
        mixer = null;
        routing = null;
        if (errors.Count > 0)
            throw new AggregateException("Could not release an audio device.", errors);
    }

    private static void ReleasePlayback(ref WasapiOut? playback, List<Exception> errors)
    {
        if (playback == null) return;

        Release(playback.Stop, errors);
        Release(playback.Dispose, errors);
        playback = null;
    }

    private static void Release(Action release, List<Exception> errors)
    {
        // A removed device must not prevent the remaining endpoints from being released.
        try
        {
            release();
        }
        catch (Exception ex)
        {
            errors.Add(ex);
        }
    }
}
