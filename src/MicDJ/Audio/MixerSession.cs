using MicDJ.Core;

namespace MicDJ.Audio;

// Session commands run on the owner thread; failures can arrive from an audio thread.
internal sealed class MixerSession(DefaultInputSession defaults, Func<IAudioEngine> createEngine) : IDisposable
{
    private IAudioEngine? engine;
    private bool disposed;

    public event Action<MixerFailure>? Failed;
    public event Action? StateChanged;
    public long Generation { get; private set; }
    public bool IsRunning => engine != null;
    public bool IsPlaying => engine?.IsPlaying == true;
    public bool HasPendingRestore => defaults.HasPendingRestore;
    public bool MicrophoneEnabled { set { if (engine != null) engine.MicrophoneEnabled = value; } }
    public bool MonitorMicrophone { set { if (engine != null) engine.MonitorMicrophone = value; } }
    public bool MonitorSounds { set { if (engine != null) engine.MonitorSounds = value; } }
    public float SoundVolume { set { if (engine != null) engine.SoundVolume = value; } }

    public void RestoreInput() => defaults.Restore();

    public void Start(MixerSettings settings)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        if (IsRunning) throw new InvalidOperationException("The mixer is already running.");
        settings.Validate();
        defaults.Restore();
        long generation = ++Generation;
        try
        {
            engine = createEngine();
            engine.Failed += message => Failed?.Invoke(new MixerFailure(generation, message));
            engine.Start(settings.Microphone, settings.Destination, settings.Headphones,
                settings.MicrophoneEnabled, settings.MonitorMicrophone, settings.MonitorSounds);
            engine.SoundVolume = settings.SoundVolume;
            if (settings.VirtualInput != null) defaults.Begin(settings.VirtualInput);
        }
        catch (Exception startError)
        {
            var errors = Stop();
            if (errors.Count > 0) throw new AggregateException(new[] { startError }.Concat(errors));
            throw;
        }
        StateChanged?.Invoke();
    }

    public IReadOnlyList<Exception> Stop()
    {
        ++Generation;
        var previousEngine = engine;
        engine = null;
        List<Exception> errors = [];
        // Restore first, even if an unplugged endpoint subsequently fails to dispose.
        CollectError(defaults.Restore, errors);
        CollectError(() => previousEngine?.Dispose(), errors);
        StateChanged?.Invoke();
        return errors;
    }

    public bool IsCurrent(MixerFailure failure) => IsRunning && failure.Generation == Generation;

    public bool Play(float[] samples, long generation)
    {
        if (engine == null || generation != Generation) return false;
        engine.Play(samples);
        return true;
    }

    public void StopSound() => engine?.StopSound();

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        var errors = Stop();
        if (errors.Count > 0) throw new AggregateException("Could not stop the mixer.", errors);
    }

    private static void CollectError(Action action, List<Exception> errors)
    {
        try { action(); }
        catch (Exception ex) { errors.Add(ex); }
    }
}

internal sealed record MixerFailure(long Generation, string Message);

internal sealed record MixerSettings(
    string Microphone, string? Destination, string Headphones, string? VirtualInput,
    bool MicrophoneEnabled, bool MonitorMicrophone, bool MonitorSounds, float SoundVolume)
{
    public void Validate()
    {
        if (VirtualInput == Microphone)
            throw new InvalidOperationException("The physical microphone and virtual input must be different devices.");
        if (Destination == Headphones)
            throw new InvalidOperationException("Monitoring must use a different device from the mix output.");
        if (!float.IsFinite(SoundVolume)) throw new ArgumentOutOfRangeException(nameof(SoundVolume));
    }
}
