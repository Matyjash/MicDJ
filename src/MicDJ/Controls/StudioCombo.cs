namespace MicDJ;

internal sealed class StudioCombo : ComboBox
{
    private const int PaintMessage = 0x000F;
    private const int PrintMessage = 0x0317;
    private const int PrintClientMessage = 0x0318;
    private const int DefaultItemHeight = 28;
    private const int LogicalDpi = 96;
    private const int BorderWidth = 1;
    private const int ArrowAreaWidth = 20;
    private const int TextPadding = 6;
    private const int ItemTextInset = 5;
    private const int ArrowHalfWidth = 4;
    private const int ArrowHalfHeight = 2;
    private const float ArrowStrokeWidth = 1.5f;
    private const int FocusInset = 2;
    private const TextFormatFlags TextFlags = TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix;

    private ComboBoxHoverScroll? hoverScroll;
    private float DpiScale => DeviceDpi / (float)LogicalDpi;
    private Color TextColor => Enabled ? StudioTheme.Text : StudioTheme.Muted;

    public StudioCombo()
    {
        DropDownStyle = ComboBoxStyle.DropDownList;
        Dock = DockStyle.Fill;
        FlatStyle = FlatStyle.Flat;
        BackColor = StudioTheme.Field;
        ForeColor = StudioTheme.Text;
        DrawMode = DrawMode.OwnerDrawFixed;
        ItemHeight = DefaultItemHeight;
    }

    protected override void OnDropDown(EventArgs e)
    {
        base.OnDropDown(e);
        StopScrolling();
        if (ComboBoxList.FromComboBox(Handle) is { } list)
            hoverScroll = new ComboBoxHoverScroll(list, MeasureOverflow, DpiScale);
    }

    protected override void OnDropDownClosed(EventArgs e)
    {
        StopScrolling();
        base.OnDropDownClosed(e);
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        StopScrolling();
        base.OnHandleDestroyed(e);
    }

    private void StopScrolling()
    {
        hoverScroll?.Dispose();
        hoverScroll = null;
    }

    private string ItemText(int index) => GetItemText(Items[index]) ?? string.Empty;

    private static Rectangle ItemTextBounds(Rectangle row) => Rectangle.Inflate(row, -ItemTextInset, 0);

    private int MeasureOverflow(int index, Rectangle row)
    {
        if (row.IsEmpty || index >= Items.Count) return 0;
        int textWidth = TextRenderer.MeasureText(ItemText(index), Font, Size.Empty, TextFlags).Width;
        return Math.Max(0, textWidth - ItemTextBounds(row).Width);
    }

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        string text = e.Index >= 0 ? ItemText(e.Index) : Text;
        Color background = e.State.HasFlag(DrawItemState.Selected) ? StudioTheme.Selection : StudioTheme.Field;
        using var fill = new SolidBrush(background);
        if (!e.State.HasFlag(DrawItemState.ComboBoxEdit) && hoverScroll?.OffsetFor(e.Index) is int offset)
            DrawScrollingItem(e, text, fill, offset);
        else
        {
            e.Graphics.FillRectangle(fill, e.Bounds);
            DrawLabel(e.Graphics, text, ItemTextBounds(e.Bounds));
        }
        e.DrawFocusRectangle();
    }

    private void DrawScrollingItem(DrawItemEventArgs e, string text, Brush fill, int offset)
    {
        using var buffer = BufferedGraphicsManager.Current.Allocate(e.Graphics, e.Bounds);
        Graphics graphics = buffer.Graphics;
        graphics.ResetTransform();
        var row = new Rectangle(Point.Empty, e.Bounds.Size);
        graphics.FillRectangle(fill, row);
        var viewport = ItemTextBounds(row);
        graphics.SetClip(viewport);
        var bounds = Rectangle.FromLTRB(viewport.Left - offset, viewport.Top, viewport.Right, viewport.Bottom);
        TextRenderer.DrawText(graphics, text, Font, bounds, TextColor, TextFlags | TextFormatFlags.PreserveGraphicsClipping);
        buffer.Render(e.Graphics);
    }

    private void DrawLabel(Graphics graphics, string text, Rectangle bounds) =>
        TextRenderer.DrawText(graphics, text, Font, bounds, TextColor, TextFlags | TextFormatFlags.EndEllipsis);

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg is not (PaintMessage or PrintMessage or PrintClientMessage)) return;
        // Replace the complete native face, including its inset white border.
        using var graphics = m.Msg == PaintMessage ? Graphics.FromHwnd(Handle) : Graphics.FromHdc(m.WParam);
        DrawFace(graphics);
    }

    private void DrawFace(Graphics graphics)
    {
        int arrowWidth = (int)(ArrowAreaWidth * DpiScale);
        int padding = (int)(TextPadding * DpiScale);
        int textWidth = Math.Max(0, Width - arrowWidth - padding);
        var textBounds = new Rectangle(padding, BorderWidth, textWidth, Height - 2 * BorderWidth);

        using var fill = new SolidBrush(StudioTheme.Field);
        graphics.FillRectangle(fill, ClientRectangle);
        DrawLabel(graphics, Text, textBounds);
        using var border = new Pen(StudioTheme.Border, BorderWidth);
        graphics.DrawRectangle(border, 0, 0, Width - BorderWidth, Height - BorderWidth);
        DrawArrow(graphics, Width - arrowWidth / 2, Height / 2);

        if (Focused && ShowFocusCues)
            ControlPaint.DrawFocusRectangle(graphics, Rectangle.Inflate(textBounds, -FocusInset, -FocusInset), StudioTheme.Muted, StudioTheme.Field);
    }

    private void DrawArrow(Graphics graphics, int x, int y)
    {
        using var arrow = new Pen(TextColor, ArrowStrokeWidth * DpiScale);
        graphics.DrawLines(arrow, [
            new Point(x - ArrowHalfWidth, y - ArrowHalfHeight),
            new Point(x, y + ArrowHalfHeight),
            new Point(x + ArrowHalfWidth, y - ArrowHalfHeight)
        ]);
    }
}
