using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;

namespace MicDJ.Audio;

internal static class AudioDeviceCatalog
{
    public static List<DeviceChoice> ListDevices(DataFlow flow)
    {
        using var enumerator = new MMDeviceEnumerator();
        List<DeviceChoice> choices = [];
        foreach (var device in enumerator.EnumerateAudioEndPoints(flow, DeviceState.Active))
        {
            using (device)
                choices.Add(new DeviceChoice(device.ID, device.FriendlyName));
        }
        return choices;
    }

    public static string? DefaultDevice(DataFlow flow)
    {
        using var enumerator = new MMDeviceEnumerator();
        try
        {
            using var device = enumerator.GetDefaultAudioEndpoint(flow, Role.Multimedia);
            return device.ID;
        }
        catch (COMException)
        {
            return null;
        }
    }
}
