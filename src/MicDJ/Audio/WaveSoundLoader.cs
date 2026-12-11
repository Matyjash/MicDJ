using MicDJ.Core;
using NAudio.Wave;

namespace MicDJ.Audio;

internal static class WaveSoundLoader
{
    private const int MaximumDurationSeconds = 120;
    private const int ReadBufferSamples = 8_192;
    private const int MaximumSampleCount =
        AudioMixFormat.SampleRate * AudioMixFormat.ChannelCount * MaximumDurationSeconds;
    private static readonly TimeSpan MaximumDuration = TimeSpan.FromSeconds(MaximumDurationSeconds);

    public static float[] Load(string path, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var reader = new WaveFileReader(path);
        if (reader.TotalTime > MaximumDuration)
            throw new InvalidDataException("Sounds must be no longer than 2 minutes.");

        var source = AudioSampleNormalizer.Normalize(reader.ToSampleProvider());
        var samples = new List<float>();
        var buffer = new float[ReadBufferSamples];
        int samplesRead;
        while ((samplesRead = source.Read(buffer, 0, buffer.Length)) > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (samples.Count + samplesRead > MaximumSampleCount)
                throw new InvalidDataException("The sound exceeds the 2-minute limit.");

            AppendSamples(samples, buffer, samplesRead);
        }

        cancellationToken.ThrowIfCancellationRequested();
        if (samples.Count == 0)
            throw new InvalidDataException("The WAV file is empty.");

        return samples.ToArray();
    }

    private static void AppendSamples(List<float> samples, float[] buffer, int count)
    {
        for (int index = 0; index < count; index++)
        {
            float sample = buffer[index];
            if (!float.IsFinite(sample))
                throw new InvalidDataException("The file contains invalid audio samples.");

            samples.Add(sample);
        }
    }
}
