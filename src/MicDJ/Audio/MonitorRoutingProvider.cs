using MicDJ.Core;
using NAudio.Wave;

namespace MicDJ.Audio;

internal sealed class MonitorRoutingProvider(
    MixProvider mixer,
    BufferedWaveProvider monitorBuffer,
    bool previewOnly) : IWaveProvider
{
    private float[] outputSamples = [];
    private float[] monitorSamples = [];
    private byte[] monitorBytes = [];
    private volatile bool monitorMicrophone;
    private volatile bool monitorSounds = true;

    public bool MonitorMicrophone
    {
        set
        {
            monitorMicrophone = value;
            monitorBuffer.ClearBuffer();
        }
    }

    public bool MonitorSounds
    {
        set
        {
            monitorSounds = value;
            monitorBuffer.ClearBuffer();
        }
    }

    public WaveFormat WaveFormat => mixer.WaveFormat;

    public int Read(byte[] buffer, int offset, int count)
    {
        int sampleCount = count / sizeof(float);
        EnsureBufferCapacity(sampleCount, count);
        mixer.Read(outputSamples, 0, sampleCount, monitorSamples, monitorMicrophone, monitorSounds);

        float[] selectedMix = previewOnly ? monitorSamples : outputSamples;
        Buffer.BlockCopy(selectedMix, 0, buffer, offset, count);
        if (!previewOnly)
        {
            Buffer.BlockCopy(monitorSamples, 0, monitorBytes, 0, count);
            monitorBuffer.AddSamples(monitorBytes, 0, count);
        }
        return count;
    }

    private void EnsureBufferCapacity(int sampleCount, int byteCount)
    {
        if (outputSamples.Length >= sampleCount) return;

        outputSamples = new float[sampleCount];
        monitorSamples = new float[sampleCount];
        monitorBytes = new byte[byteCount];
    }
}
