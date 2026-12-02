using System.Text.Json;

namespace MicDJ.Core;

public sealed class DeviceSelections
{
    public string? Microphone { get; set; }
    public string? Destination { get; set; }
    public string? VirtualInput { get; set; }
    public string? Headphones { get; set; }

    public static DeviceSelections Load(string path) => File.Exists(path)
        ? JsonSerializer.Deserialize<DeviceSelections>(File.ReadAllText(path))
            ?? throw new InvalidDataException("The device settings file is empty.")
        : new();

    public void Save(string path) => AtomicJsonFile.Save(path, this);
}
