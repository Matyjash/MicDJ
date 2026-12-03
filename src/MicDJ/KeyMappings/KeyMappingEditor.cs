using MicDJ.Core;

namespace MicDJ;

internal sealed class KeyMappingEditor
{
    private readonly SoundChoice[] library;
    private readonly KeyMappings draft;
    private readonly string savePath;

    public KeyMappingEditor(SoundChoice[] library, KeyMappings mappings, string savePath)
    {
        this.library = library;
        draft = mappings.Clone();
        this.savePath = savePath;
    }

    public SoundChoice[] FilterSounds(string searchText)
    {
        string query = searchText.Trim();
        return library.Where(sound => sound.Name.Contains(query, StringComparison.OrdinalIgnoreCase)).ToArray();
    }

    public Keys? GetShortcut(string soundId) =>
        draft.Bindings.TryGetValue(soundId, out Keys shortcut) ? shortcut : null;

    public IEnumerable<KeyMappingEntry> GetMappings(IEnumerable<SoundChoice> sounds)
    {
        foreach (var sound in sounds)
            if (GetShortcut(sound.Id) is Keys shortcut)
                yield return new KeyMappingEntry(sound, shortcut);
    }

    public ShortcutFeedback Validate(SoundChoice? sound, Keys? shortcut)
    {
        if (sound is null)
            return new("No matching sounds. Add WAV files from the main window.");
        if (shortcut is not Keys keys)
            return new("Use a letter, number, or F1–F24 (except F12), optionally with Ctrl, Alt, or Shift.");
        if ((keys & Keys.KeyCode) == Keys.F12)
            return new("F12 is reserved by Windows. Choose another shortcut.", IsError: true);
        if (!KeyMappings.IsValid(keys))
            return new("Choose a letter, number, or function key, optionally with Ctrl, Alt, or Shift.", IsError: true);

        string? conflict = draft.FindSound(keys);
        if (conflict != null && !StringComparer.OrdinalIgnoreCase.Equals(conflict, sound.Id))
        {
            string conflictName = library.FirstOrDefault(item => item.Id == conflict)?.Name ?? conflict;
            return new($"{KeyMappings.Format(keys)} is already assigned to {conflictName}.", IsError: true);
        }

        return new($"{KeyMappings.Format(keys)} is available for {sound.Name}.", CanAssign: true);
    }

    public void Assign(SoundChoice sound, Keys shortcut)
    {
        var validation = Validate(sound, shortcut);
        if (!validation.CanAssign) throw new InvalidOperationException(validation.Message);
        draft.Assign(sound.Id, shortcut);
    }

    public void Remove(string soundId) => draft.Remove(soundId);

    public void Save() => draft.Save(savePath);
}

internal sealed record ShortcutFeedback(string Message, bool CanAssign = false, bool IsError = false);

internal sealed record KeyMappingEntry(SoundChoice Sound, Keys Shortcut);
