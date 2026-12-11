namespace MicDJ.Audio;

internal interface IAudioEngine : IDisposable
{
    event Action<string>? Failed;
    bool MicrophoneEnabled { set; }
    bool MonitorMicrophone { set; }
    bool MonitorSounds { set; }
    float SoundVolume { set; }
    bool IsPlaying { get; }
    void Start(string microphone, string? destination, string headphones, bool micEnabled, bool monitorMicrophone, bool monitorSounds);
    void Play(float[] samples);
    void StopSound();
}
