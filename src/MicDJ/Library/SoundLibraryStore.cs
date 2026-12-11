using MicDJ.Audio;

namespace MicDJ;

internal sealed class SoundLibraryStore(string directory)
{
    private const int DuplicateSuffixLength = 6;

    public IEnumerable<SoundItem> Load()
    {
        Directory.CreateDirectory(directory);
        yield return new SoundItem(Path.Combine(AppContext.BaseDirectory, "Assets", "chime.wav"), BuiltIn: true);
        foreach (string path in Directory.EnumerateFiles(directory, "*.wav"))
            yield return new SoundItem(path);
    }

    public SoundItem Import(string source, CancellationToken cancellationToken = default)
    {
        WaveSoundLoader.Load(source, cancellationToken);
        Directory.CreateDirectory(directory);
        string target = Path.Combine(directory, Path.GetFileName(source));
        if (File.Exists(target))
        {
            string suffix = Guid.NewGuid().ToString("N")[..DuplicateSuffixLength];
            target = Path.Combine(directory, $"{Path.GetFileNameWithoutExtension(source)}-{suffix}.wav");
        }
        cancellationToken.ThrowIfCancellationRequested();
        File.Copy(source, target);
        return new SoundItem(target);
    }

    public void Remove(SoundItem sound)
    {
        if (sound.BuiltIn)
            throw new InvalidOperationException("The sample sound is a permanent part of the library.");
        File.Delete(sound.Path);
    }
}
