namespace MicDJ;

internal sealed class StudioCombo : ComboBox
{
    private const int PaintMessage = 0x000F;
    private const int PrintMessage = 0x0317;
    private const int PrintClientMessage = 0x0318;
    private const int DefaultDropDownWidth = 600;
    private const int DefaultItemHeight = 28;
    private const int LogicalDpi = 96;
    private const int ArrowAreaWidth = 20;
    private const int TextPadding = 6;
    private const int ItemTextInset = 5;
    private const int ArrowHalfWidth = 4;
    private const int ArrowHalfHeight = 2;
    private const float ArrowStrokeWidth = 1.5f;
    private const int FocusInset = 2;

    public StudioCombo()
    {
        DropDownStyle = ComboBoxStyle.DropDownList;
        Dock = DockStyle.Fill;
        DropDownWidth = DefaultDropDownWidth;
        FlatStyle = FlatStyle.Flat;
        BackColor = StudioTheme.Field;
        ForeColor = StudioTheme.Text;
        DrawMode = DrawMode.OwnerDrawFixed;
        ItemHeight = DefaultItemHeight;
    }
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg != PaintMessage && m.Msg != PrintMessage && m.Msg != PrintClientMessage) return;
        // Replace the complete native face, including its inset white border.
        using var graphics = m.Msg == PaintMessage ? Graphics.FromHwnd(Handle) : Graphics.FromHdc(m.WParam);
        int arrowWidth = (int)(ArrowAreaWidth * DeviceDpi / (float)LogicalDpi);
        using var fill = new SolidBrush(StudioTheme.Field);
        graphics.FillRectangle(fill, ClientRectangle);
        int padding = (int)(TextPadding * DeviceDpi / (float)LogicalDpi);
        var textBounds = new Rectangle(padding, 1, Math.Max(0, Width - arrowWidth - padding), Height - 2);
        TextRenderer.DrawText(graphics, Text, Font, textBounds, Enabled ? StudioTheme.Text : StudioTheme.Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
        using var border = new Pen(StudioTheme.Border);
        graphics.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
        using var arrow = new Pen(Enabled ? StudioTheme.Text : StudioTheme.Muted, ArrowStrokeWidth * DeviceDpi / (float)LogicalDpi);
        int x = Width - arrowWidth / 2, y = Height / 2;
        graphics.DrawLines(arrow, [new Point(x - ArrowHalfWidth, y - ArrowHalfHeight), new Point(x, y + ArrowHalfHeight), new Point(x + ArrowHalfWidth, y - ArrowHalfHeight)]);
        if (Focused && ShowFocusCues)
            ControlPaint.DrawFocusRectangle(graphics, Rectangle.Inflate(textBounds, -FocusInset, -FocusInset), StudioTheme.Muted, StudioTheme.Field);
    }
    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        using var fill = new SolidBrush((e.State & DrawItemState.Selected) != 0 ? StudioTheme.Selection : StudioTheme.Field);
        e.Graphics.FillRectangle(fill, e.Bounds);
        string text = (e.Index >= 0 ? GetItemText(Items[e.Index]) : Text) ?? string.Empty;
        TextRenderer.DrawText(e.Graphics, text, Font, Rectangle.Inflate(e.Bounds, -ItemTextInset, 0), Enabled ? StudioTheme.Text : StudioTheme.Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        e.DrawFocusRectangle();
    }
}
