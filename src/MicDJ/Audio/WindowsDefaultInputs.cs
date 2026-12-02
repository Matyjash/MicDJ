using System.Runtime.InteropServices;
using MicDJ.Core;
using NAudio.CoreAudioApi;

namespace MicDJ.Audio;

internal sealed class WindowsDefaultInputs : IDefaultInputs
{
    public string Get(int role)
    {
        using var enumerator = new MMDeviceEnumerator();
        using var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Capture, (Role)role);
        return device.ID;
    }

    public void Set(string id, int role)
    {
        object policy = new WindowsAudioPolicy.PolicyConfigClient();
        try
        {
            int result = ((WindowsAudioPolicy.IPolicyConfig)policy).SetDefaultEndpoint(id, role);
            Marshal.ThrowExceptionForHR(result);
        }
        finally
        {
            Marshal.ReleaseComObject(policy);
        }
    }
}
