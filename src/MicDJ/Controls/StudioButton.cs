namespace MicDJ;

internal sealed class StudioButton : Button
{
    private const int LogicalDpi = 96;
    private const float HoverLightening = .12f;
    private const int FocusInset = 4;
    private const int KeyboardLeft = 12;
    private const int KeyboardWidth = 28;
    private const int KeyboardHeight = 18;
    private const int KeyboardRows = 2;
    private const int KeyboardColumns = 5;
    private const int KeySpacing = 4;
    private const int KeySize = 2;
    private const int SpacebarLeft = 7;
    private const int SpacebarTop = 13;
    private const int SpacebarWidth = 14;
    private const int KeyboardTextOffset = 46;

    [System.ComponentModel.DefaultValue(false)]
    public bool Accent { get; init; }
    [System.ComponentModel.DefaultValue(false)]
    public bool KeyboardIcon { get; init; }
    private bool hovered;
    public StudioButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        Cursor = Cursors.Hand;
        Margin = Padding.Empty;
    }
    protected override void OnMouseEnter(EventArgs e)
    {
        hovered = true;
        Invalidate();
        base.OnMouseEnter(e);
    }
    protected override void OnMouseLeave(EventArgs e)
    {
        hovered = false;
        Invalidate();
        base.OnMouseLeave(e);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        Color fill = Accent && Enabled ? StudioTheme.Red : StudioTheme.Field;
        if (hovered && Enabled) fill = ControlPaint.Light(fill, HoverLightening);
        e.Graphics.Clear(fill);
        using var border = new Pen(Focused ? StudioTheme.Text : Accent && Enabled ? StudioTheme.Red : StudioTheme.Border);
        e.Graphics.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
        var textBounds = ClientRectangle;
        if (KeyboardIcon)
        {
            float scale = DeviceDpi / (float)LogicalDpi;
            float x = KeyboardLeft * scale, y = (Height - KeyboardHeight * scale) / 2;
            using var pen = new Pen(StudioTheme.Text, scale);
            using var key = new SolidBrush(StudioTheme.Text);
            e.Graphics.DrawRectangle(pen, x, y, KeyboardWidth * scale, KeyboardHeight * scale);
            for (int row = 0; row < KeyboardRows; row++)
                for (int column = 0; column < KeyboardColumns; column++)
                    e.Graphics.FillRectangle(key, x + (KeySpacing + column * KeySpacing) * scale, y + (KeySpacing + row * KeySpacing) * scale, KeySize * scale, KeySize * scale);
            e.Graphics.FillRectangle(key, x + SpacebarLeft * scale, y + SpacebarTop * scale, SpacebarWidth * scale, KeySize * scale);
            textBounds.X += (int)(KeyboardTextOffset * scale);
            textBounds.Width -= (int)(KeyboardTextOffset * scale);
        }
        TextRenderer.DrawText(e.Graphics, Text, Font, textBounds, Enabled ? StudioTheme.Text : StudioTheme.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(ClientRectangle, -FocusInset, -FocusInset));
    }
}
