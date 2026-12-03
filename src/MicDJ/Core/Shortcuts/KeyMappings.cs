using System.Text.Json;

namespace MicDJ.Core;

public sealed class KeyMappings
{
    private readonly Dictionary<string, Keys> bindings = new(StringComparer.OrdinalIgnoreCase);
    public IReadOnlyDictionary<string, Keys> Bindings => bindings;

    public KeyMappings Clone()
    {
        var result = new KeyMappings();
        foreach (var pair in bindings)
            result.bindings.Add(pair.Key, pair.Value);
        return result;
    }

    public string? FindSound(Keys shortcut) => bindings.FirstOrDefault(pair => pair.Value == shortcut).Key;
    public void Remove(string soundId) => bindings.Remove(soundId);

    public void Assign(string soundId, Keys shortcut)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(soundId);
        if (!IsValid(shortcut))
            throw new ArgumentException("Use a letter, number, or function key, optionally with Ctrl, Alt, or Shift.");
        string? conflict = FindSound(shortcut);
        if (conflict != null && !StringComparer.OrdinalIgnoreCase.Equals(conflict, soundId))
            throw new InvalidOperationException("This shortcut is already assigned to another sound.");
        bindings[soundId] = shortcut;
    }

    public static bool IsValid(Keys shortcut) => ShortcutDefinition.IsValid(shortcut);

    public static string Format(Keys shortcut) => ShortcutDefinition.Format(shortcut);

    public static KeyMappings Load(string path)
    {
        var result = new KeyMappings();
        if (!File.Exists(path)) return result;
        var saved = JsonSerializer.Deserialize<Dictionary<string, int>>(File.ReadAllText(path))
            ?? throw new InvalidDataException("The key mappings file is empty.");
        foreach (var pair in saved)
            result.Assign(pair.Key, (Keys)pair.Value);
        return result;
    }

    public void Save(string path)
    {
        var saved = bindings.ToDictionary(pair => pair.Key, pair => (int)pair.Value);
        AtomicJsonFile.Save(path, saved, new JsonSerializerOptions { WriteIndented = true });
    }
}
