namespace MicDJ;

internal sealed class StudioLibrary : ListBox
{
    private const int LogicalDpi = 96;
    private const int RowHeight = 52;
    private const int AnimationFrameCount = 12;
    private const int SelectionStripeWidth = 4;
    private const int IconLeft = 19;
    private const int IconTop = 15;
    private const int TextLeft = 46;
    private const int TextHorizontalSpace = 54;
    private const int ShortcutPadding = 12;
    private const int AnimationBarCount = 3;
    private const int MinimumBarHeight = 5;
    private const int BarHeightRange = 16;
    private const int BarPhaseOffset = 3;
    private const int AnimationHalfPeriod = 6;
    private const int BarSpacing = 6;
    private const int BarWidth = 4;
    private const int IconHeight = 21;
    private static readonly Rectangle IconInvalidationBounds = new(17, 13, 21, 26);

    internal Func<object, string?>? ShortcutText;
    private object? playingItem;
    private int animationFrame;
    public StudioLibrary()
    {
        Dock = DockStyle.Fill;
        BorderStyle = BorderStyle.None;
        IntegralHeight = false;
        BackColor = StudioTheme.Background;
        ForeColor = StudioTheme.Text;
        DrawMode = DrawMode.OwnerDrawFixed;
        ItemHeight = RowHeight;
        AccessibleName = "Sound library";
    }

    internal void UpdatePlayback(object? item)
    {
        object? previous = playingItem;
        playingItem = item;
        animationFrame = (animationFrame + 1) % AnimationFrameCount;
        if (!Equals(previous, item)) InvalidateIcon(previous);
        InvalidateIcon(item);
    }

    private void InvalidateIcon(object? item)
    {
        if (item == null || !IsHandleCreated) return;
        int index = Items.IndexOf(item);
        if (index < 0) return;
        Rectangle row = GetItemRectangle(index);
        float scale = DeviceDpi / (float)LogicalDpi;
        var icon = new Rectangle(row.Left + (int)(IconInvalidationBounds.X * scale), row.Top + (int)(IconInvalidationBounds.Y * scale),
            (int)Math.Ceiling(IconInvalidationBounds.Width * scale), (int)Math.Ceiling(IconInvalidationBounds.Height * scale));
        icon.Intersect(ClientRectangle);
        if (!icon.IsEmpty) Invalidate(icon);
    }
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        // Right-aligned shortcuts move on resize, so repaint the entire native list box.
        Invalidate();
    }
    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        ItemHeight = (int)(RowHeight * DeviceDpi / (float)LogicalDpi);
    }
    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if (e.Index < 0) return;
        // Native ListBox painting does not use Control.OptimizedDoubleBuffer.
        using var buffer = BufferedGraphicsManager.Current.Allocate(e.Graphics, e.Bounds);
        buffer.Graphics.ResetTransform();
        var localBounds = new Rectangle(Point.Empty, e.Bounds.Size);
        DrawSound(new DrawItemEventArgs(buffer.Graphics, e.Font, localBounds, e.Index, e.State, e.ForeColor, e.BackColor));
        buffer.Render(e.Graphics);
    }

    private void DrawSound(DrawItemEventArgs e)
    {
        float scale = DeviceDpi / (float)LogicalDpi;
        bool selected = (e.State & DrawItemState.Selected) != 0;
        using var fill = new SolidBrush(selected ? StudioTheme.Selection : BackColor);
        e.Graphics.FillRectangle(fill, e.Bounds);
        if (selected)
        {
            using var accent = new SolidBrush(StudioTheme.Red);
            e.Graphics.FillRectangle(accent, e.Bounds.X, e.Bounds.Y, SelectionStripeWidth * scale, e.Bounds.Height);
        }
        using var line = new Pen(StudioTheme.Border);
        e.Graphics.DrawLine(line, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
        int x = e.Bounds.Left + (int)(IconLeft * scale), y = e.Bounds.Top + (int)(IconTop * scale);
        using var icon = new Pen(StudioTheme.Text, scale);
        if (Equals(Items[e.Index], playingItem))
        {
            using var bar = new SolidBrush(StudioTheme.Red);
            for (int column = 0; column < AnimationBarCount; column++)
            {
                float height = (MinimumBarHeight + BarHeightRange * Math.Abs(MathF.Sin((animationFrame + column * BarPhaseOffset) * MathF.PI / AnimationHalfPeriod))) * scale;
                e.Graphics.FillRectangle(bar, x + column * BarSpacing * scale, y + IconHeight * scale - height, BarWidth * scale, height);
            }
        }
        else
        {
            e.Graphics.DrawLines(icon, [new PointF(x, y), new PointF(x + 9 * scale, y), new PointF(x + 14 * scale, y + 5 * scale), new PointF(x + 14 * scale, y + IconHeight * scale), new PointF(x, y + IconHeight * scale), new PointF(x, y)]);
            e.Graphics.DrawLines(icon, [new PointF(x + 9 * scale, y), new PointF(x + 9 * scale, y + 5 * scale), new PointF(x + 14 * scale, y + 5 * scale)]);
        }
        var textBounds = new Rectangle(e.Bounds.Left + (int)(TextLeft * scale), e.Bounds.Top, e.Bounds.Width - (int)(TextHorizontalSpace * scale), e.Bounds.Height);
        string? shortcut = ShortcutText?.Invoke(Items[e.Index]);
        if (!string.IsNullOrEmpty(shortcut))
        {
            int width = Math.Min(textBounds.Width / 2, TextRenderer.MeasureText(e.Graphics, shortcut, Font).Width + (int)(ShortcutPadding * scale));
            var shortcutBounds = new Rectangle(textBounds.Right - width, textBounds.Top, width, textBounds.Height);
            TextRenderer.DrawText(e.Graphics, shortcut, Font, shortcutBounds, StudioTheme.Muted,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            textBounds.Width -= width;
        }
        TextRenderer.DrawText(e.Graphics, Items[e.Index].ToString(), Font, textBounds, ForeColor, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        e.DrawFocusRectangle();
    }
}
