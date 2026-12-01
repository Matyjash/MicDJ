using MicDJ.Core;

namespace MicDJ;

internal sealed class ShortcutCapture : Control
{
    private const int ShortcutFontSize = 18;
    private const int PlaceholderFontSize = 12;
    private const int BorderWidth = 1;

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Keys? Shortcut { get; private set; }
    public event EventHandler? ShortcutChanged;

    public ShortcutCapture()
    {
        SetStyle(ControlStyles.Selectable | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        TabStop = true;
        Cursor = Cursors.Hand;
        AccessibleName = "Press shortcut";
        AccessibleRole = AccessibleRole.Text;
    }

    public void Reset() => UpdateShortcut(null);

    public void SetShortcut(Keys keys) => UpdateShortcut(keys);

    private void UpdateShortcut(Keys? shortcut)
    {
        Shortcut = shortcut;
        ShortcutChanged?.Invoke(this, EventArgs.Empty);
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Tab || keyData == (Keys.Shift | Keys.Tab)) return base.ProcessCmdKey(ref msg, keyData);
        if (keyData == Keys.Escape)
        {
            Reset();
            return true;
        }
        Keys key = keyData & Keys.KeyCode;
        if (key is not (Keys.ControlKey or Keys.ShiftKey or Keys.Menu or Keys.LWin or Keys.RWin)) SetShortcut(keyData);
        return true;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        using var fill = new SolidBrush(StudioTheme.Field);
        e.Graphics.FillRectangle(fill, ClientRectangle);
        using var border = new Pen(Focused ? StudioTheme.Red : StudioTheme.Border);
        e.Graphics.DrawRectangle(border, 0, 0, Width - BorderWidth, Height - BorderWidth);
        using var font = new Font(Font.FontFamily, Shortcut.HasValue ? ShortcutFontSize : PlaceholderFontSize, Shortcut.HasValue ? FontStyle.Bold : FontStyle.Regular);
        string text = Shortcut is Keys key
            ? KeyMappings.Format(key)
            : Focused ? "Press a shortcut…" : "Click to capture shortcut";
        TextRenderer.DrawText(e.Graphics, text, font, ClientRectangle,
            Enabled ? StudioTheme.Text : StudioTheme.Muted,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }
}
