using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace MicDJ.Audio;

internal static class AudioSampleNormalizer
{
    public const int SampleRate = 48_000;
    public const int ChannelCount = 2;
    private const int MonoChannelCount = 1;

    public static ISampleProvider Normalize(ISampleProvider source)
    {
        if (source.WaveFormat.Channels == MonoChannelCount)
            source = new MonoToStereoSampleProvider(source);
        else if (source.WaveFormat.Channels != ChannelCount)
            throw new NotSupportedException("Only mono or stereo devices and files are supported.");

        if (source.WaveFormat.SampleRate != SampleRate)
            source = new WdlResamplingSampleProvider(source, SampleRate);

        return source;
    }
}
