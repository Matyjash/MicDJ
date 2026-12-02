namespace MicDJ.Core;

internal sealed class MicrophoneProcessor
{
    // First-order 80 Hz high-pass filter at the mix sample rate.
    private const float HighPassCoefficient = .9896f;
    private const float EnvelopeDecay = .9995f;
    // Soft noise gate threshold is approximately -43 dBFS.
    private const float NoiseGateThreshold = .007f;
    private const float GateAttack = .015f;
    private const float GateRelease = .001f;
    private const float OpenGateGain = 1;
    private const float ClosedGateGain = 0;

    private readonly float[] previousInput = new float[AudioMixFormat.ChannelCount];
    private readonly float[] previousOutput = new float[AudioMixFormat.ChannelCount];
    private float envelope;
    private float gain;

    public float ProcessFrame(float[] buffer, int offset, int channelCount)
    {
        float peak = 0;
        for (int channel = 0; channel < channelCount; channel++)
        {
            int index = offset + channel;
            float input = buffer[index];
            float filtered = HighPassCoefficient * (previousOutput[channel] + input - previousInput[channel]);
            previousInput[channel] = input;
            previousOutput[channel] = filtered;
            buffer[index] = filtered;
            peak = Math.Max(peak, Math.Abs(filtered));
        }

        envelope = Math.Max(peak, envelope * EnvelopeDecay);
        float targetGain = envelope > NoiseGateThreshold ? OpenGateGain : ClosedGateGain;
        float adjustment = targetGain > gain ? GateAttack : GateRelease;
        gain += (targetGain - gain) * adjustment;
        return gain;
    }
}
