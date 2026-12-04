namespace MicDJ;

internal sealed class StudioToggle : CheckBox
{
    private const int LogicalDpi = 96;
    private const int TrackWidth = 36;
    private const int TrackHeight = 20;
    private const int ThumbInset = 4;
    private const int TextSpacing = 8;

    public StudioToggle()
    {
        FlatStyle = FlatStyle.Flat;
        UseVisualStyleBackColor = false;
        BackColor = StudioTheme.Background;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Opaque, true);
        AutoSize = false;
        Cursor = Cursors.Hand;
    }
    protected override void OnCheckedChanged(EventArgs e)
    {
        base.OnCheckedChanged(e);
        Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        // Repaint the full surface so hover and focus cannot leave native checkbox pixels behind.
        e.Graphics.Clear(BackColor);
        float scale = DeviceDpi / (float)LogicalDpi;
        int width = (int)(TrackWidth * scale), height = (int)(TrackHeight * scale), inset = (int)(ThumbInset * scale);
        var track = new Rectangle(0, (Height - height) / 2, width, height);
        using var fill = new SolidBrush(Checked ? StudioTheme.Red : StudioTheme.Border);
        e.Graphics.FillRectangle(fill, track);
        using var thumb = new SolidBrush(StudioTheme.Text);
        int size = height - 2 * inset;
        e.Graphics.FillRectangle(thumb, track.Left + (Checked ? width - inset - size : inset), track.Top + inset, size, size);
        TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(width + (int)(TextSpacing * scale), 0, Width - width - (int)(TextSpacing * scale), Height), StudioTheme.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(e.Graphics, ClientRectangle);
    }
}
