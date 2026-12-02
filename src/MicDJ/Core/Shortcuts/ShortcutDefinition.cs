namespace MicDJ.Core;

internal static class ShortcutDefinition
{
    private const Keys SupportedModifiers = Keys.Control | Keys.Alt | Keys.Shift;
    private const Keys CharacterModifiers = Keys.Control | Keys.Alt;

    public static bool IsValid(Keys shortcut)
    {
        Keys key = shortcut & Keys.KeyCode;
        Keys modifiers = shortcut & Keys.Modifiers;
        if ((modifiers & ~SupportedModifiers) != 0) return false;
        if (key >= Keys.F1 && key <= Keys.F24)
            return !(key == Keys.F4 && modifiers.HasFlag(Keys.Alt));

        return IsCharacterKey(key) && (modifiers & CharacterModifiers) != 0;
    }

    private static bool IsCharacterKey(Keys key) =>
        key >= Keys.A && key <= Keys.Z ||
        key >= Keys.D0 && key <= Keys.D9 ||
        key >= Keys.NumPad0 && key <= Keys.NumPad9;

    public static string Format(Keys shortcut)
    {
        var parts = new List<string>();
        if (shortcut.HasFlag(Keys.Control)) parts.Add("Ctrl");
        if (shortcut.HasFlag(Keys.Alt)) parts.Add("Alt");
        if (shortcut.HasFlag(Keys.Shift)) parts.Add("Shift");

        Keys key = shortcut & Keys.KeyCode;
        string keyName = key >= Keys.D0 && key <= Keys.D9
            ? ((int)key - (int)Keys.D0).ToString()
            : key.ToString();
        parts.Add(keyName);
        return string.Join(" + ", parts);
    }
}
