using System.ComponentModel;
using System.Runtime.InteropServices;
using MicDJ.Core;

namespace MicDJ;

internal sealed class GlobalHotKeys : NativeWindow, IDisposable
{
    private const int HotKeyMessage = 0x0312;
    private const int MaximumRegistrationId = 0xBFFF;
    private const uint NoRepeatModifier = 0x4000;
    private const uint AltModifier = 0x0001;
    private const uint ControlModifier = 0x0002;
    private const uint ShiftModifier = 0x0004;
    private static readonly IntPtr MessageOnlyWindow = new(-3);

    private readonly Dictionary<int, string> sounds = [];
    private int nextId;
    public event Action<string>? Pressed;

    public GlobalHotKeys() => CreateHandle(new CreateParams { Parent = MessageOnlyWindow });

    public IReadOnlyList<string> Register(KeyMappings mappings)
    {
        Clear();
        List<string> failures = [];
        foreach (var (sound, shortcut) in mappings.Bindings)
        {
            if ((shortcut & Keys.KeyCode) == Keys.F12)
            {
                failures.Add($"{KeyMappings.Format(shortcut)}: F12 is reserved by Windows. Choose another shortcut.");
                continue;
            }
            uint modifiers = GetModifiers(shortcut);
            int id = ++nextId;
            if (id > MaximumRegistrationId) throw new InvalidOperationException("Restart MicDJ to register more shortcuts.");
            if (HotKeyNativeMethods.RegisterHotKey(Handle, id, modifiers, (uint)(shortcut & Keys.KeyCode)))
                sounds.Add(id, sound);
            else
                failures.Add($"{KeyMappings.Format(shortcut)}: {new Win32Exception(Marshal.GetLastWin32Error()).Message}");
        }
        return failures;
    }

    private static uint GetModifiers(Keys shortcut)
    {
        // Prevent held keys from restarting sounds.
        uint modifiers = NoRepeatModifier;
        if (shortcut.HasFlag(Keys.Alt)) modifiers |= AltModifier;
        if (shortcut.HasFlag(Keys.Control)) modifiers |= ControlModifier;
        if (shortcut.HasFlag(Keys.Shift)) modifiers |= ShiftModifier;
        return modifiers;
    }

    public void Clear()
    {
        foreach (int id in sounds.Keys) HotKeyNativeMethods.UnregisterHotKey(Handle, id);
        sounds.Clear();
    }

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == HotKeyMessage)
        {
            if (sounds.TryGetValue(message.WParam.ToInt32(), out string? sound)) Pressed?.Invoke(sound);
            return;
        }
        base.WndProc(ref message);
    }

    public void Dispose()
    {
        Clear();
        if (Handle != IntPtr.Zero) DestroyHandle();
    }

}
