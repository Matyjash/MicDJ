namespace MicDJ;

internal sealed record SoundItem(string Path, bool BuiltIn = false)
{
    public string Id => BuiltIn ? "builtin:welcome" : "sound:" + System.IO.Path.GetFileName(Path);
    public override string ToString() => BuiltIn ? "Welcome · sample sound" : System.IO.Path.GetFileNameWithoutExtension(Path);
}
