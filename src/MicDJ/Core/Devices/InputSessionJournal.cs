using System.Text.Json;

namespace MicDJ.Core;

internal sealed class InputSessionJournal(string path)
{
    public bool Exists => File.Exists(path);

    public void Save(InputSnapshot snapshot)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temporaryPath = path + ".tmp";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(snapshot));
        File.Move(temporaryPath, path, overwrite: true);
    }

    public InputSnapshot Load()
    {
        var snapshot = JsonSerializer.Deserialize<InputSnapshot>(File.ReadAllText(path))
            ?? throw new InvalidDataException("The microphone settings backup is invalid.");
        if (snapshot.Previous.Length != DefaultInputRoles.Count)
            throw new InvalidDataException("The microphone settings backup is incomplete.");
        return snapshot;
    }

    public void Delete() => File.Delete(path);
}
