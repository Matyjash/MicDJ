using MicDJ.Core;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace MicDJ.Audio;

internal static class AudioSampleNormalizer
{
    private const int MonoChannelCount = 1;

    public static ISampleProvider Normalize(ISampleProvider source)
    {
        if (source.WaveFormat.Channels == MonoChannelCount)
            source = new MonoToStereoSampleProvider(source);
        else if (source.WaveFormat.Channels != AudioMixFormat.ChannelCount)
            throw new NotSupportedException("Only mono or stereo devices and files are supported.");

        if (source.WaveFormat.SampleRate != AudioMixFormat.SampleRate)
            source = new WdlResamplingSampleProvider(source, AudioMixFormat.SampleRate);

        return source;
    }
}
