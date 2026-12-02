namespace MicDJ.Audio;

internal sealed record DeviceChoice(string Id, string Name)
{
    public override string ToString() => Name;
}
