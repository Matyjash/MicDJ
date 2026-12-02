namespace MicDJ.Core;

public sealed record SoundChoice(string Id, string Name)
{
    public override string ToString() => Name;
}
