namespace MicDJ;

internal sealed class SoundLibrary(SoundLibraryStore store)
{
    private readonly List<SoundItem> items = [];
    public IReadOnlyList<SoundItem> Items => items.AsReadOnly();

    public void Load()
    {
        var loaded = store.Load().ToArray();
        items.Clear();
        items.AddRange(loaded);
    }

    public SoundItem? Find(string id) =>
        items.FirstOrDefault(item => StringComparer.OrdinalIgnoreCase.Equals(item.Id, id));

    public async Task<SoundItem> ImportAsync(string path, CancellationToken cancellationToken)
    {
        var sound = await Task.Run(() => store.Import(path, cancellationToken), cancellationToken);
        items.Add(sound);
        return sound;
    }

    public void Remove(SoundItem sound)
    {
        store.Remove(sound);
        items.Remove(sound);
    }
}
