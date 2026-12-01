using System.Runtime.InteropServices;

namespace MicDJ;

internal static class KeyMappingsWindowAppearance
{
    private const int UseImmersiveDarkMode = 20;
    private const int CaptionColor = 35;
    private const int Enabled = 1;

    public static void Apply(IntPtr window)
    {
        int darkMode = Enabled;
        DwmSetWindowAttribute(window, UseImmersiveDarkMode, ref darkMode, sizeof(int));
        int captionColor = ColorTranslator.ToWin32(StudioTheme.Panel);
        DwmSetWindowAttribute(window, CaptionColor, ref captionColor, sizeof(int));
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);
}
