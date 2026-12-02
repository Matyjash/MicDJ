using NAudio.Wave;

namespace MicDJ.Core;

// One consumer advances both the output mix and the independently selected monitor mix.
public sealed class MixProvider : ISampleProvider
{
    private const float MixHeadroomGain = .7f;
    private const float MinimumSample = -1;
    private const float MaximumSample = 1;
    private const float MinimumSoundVolume = 0;
    private const float MaximumSoundVolume = 1;

    private readonly ISampleProvider microphone;
    private readonly MicrophoneProcessor microphoneProcessor = new();
    private readonly object sync = new();
    private float[] clip = [];
    private int clipPosition;
    private volatile bool microphoneEnabled = true;
    private float soundVolume = MaximumSoundVolume;

    public MixProvider(ISampleProvider microphone) => this.microphone = microphone;

    public float SoundVolume
    {
        get
        {
            lock (sync) return soundVolume;
        }
        set
        {
            if (!float.IsFinite(value)) throw new ArgumentOutOfRangeException(nameof(value));
            lock (sync)
                soundVolume = Math.Clamp(value, MinimumSoundVolume, MaximumSoundVolume);
        }
    }

    public bool MicrophoneEnabled
    {
        get => microphoneEnabled;
        set => microphoneEnabled = value;
    }

    public bool IsPlaying
    {
        get
        {
            lock (sync) return clipPosition < clip.Length;
        }
    }

    public WaveFormat WaveFormat { get; } =
        WaveFormat.CreateIeeeFloatWaveFormat(AudioMixFormat.SampleRate, AudioMixFormat.ChannelCount);

    public void Play(float[] samples)
    {
        lock (sync)
        {
            clip = samples;
            clipPosition = 0;
        }
    }

    public void StopSound()
    {
        lock (sync) ClearClip();
    }

    public int Read(float[] buffer, int offset, int count) => Read(buffer, offset, count, null, false, false);

    internal int Read(float[] buffer, int offset, int count, float[]? monitor, bool monitorMicrophone, bool monitorSounds)
    {
        int samplesRead = microphone.Read(buffer, offset, count);
        Array.Clear(buffer, offset + samplesRead, count - samplesRead);
        lock (sync)
        {
            for (int frameOffset = 0; frameOffset < count; frameOffset += AudioMixFormat.ChannelCount)
            {
                int channelCount = Math.Min(AudioMixFormat.ChannelCount, count - frameOffset);
                float microphoneGain = microphoneProcessor.ProcessFrame(buffer, offset + frameOffset, channelCount);
                for (int channel = 0; channel < channelCount; channel++)
                {
                    int index = offset + frameOffset + channel;
                    float sound = ReadSoundSample();
                    float mic = microphoneEnabled ? buffer[index] * microphoneGain : 0;
                    buffer[index] = Mix(mic, sound);
                    if (monitor != null)
                        monitor[frameOffset + channel] = Mix(monitorMicrophone ? mic : 0, monitorSounds ? sound : 0);
                }
            }
            if (clipPosition >= clip.Length) ClearClip();
        }
        return count;
    }

    private float ReadSoundSample() => clipPosition < clip.Length ? clip[clipPosition++] * soundVolume : 0;

    private static float Mix(float microphoneSample, float soundSample) =>
        Math.Clamp((microphoneSample + soundSample) * MixHeadroomGain, MinimumSample, MaximumSample);

    private void ClearClip()
    {
        clip = [];
        clipPosition = 0;
    }
}
