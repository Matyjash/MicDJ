namespace MicDJ;

internal sealed class StudioVolume : Control
{
    private const int MinimumVolume = 0;
    private const int MaximumVolume = 100;
    private const int SmallStep = 1;
    private const int LargeStep = 10;
    private const int LogicalDpi = 96;
    private const int TrackInset = 6;
    private const int LabelHeight = 22;
    private const int TrackThickness = 4;
    private const int ThumbWidth = 8;
    private const int ThumbHeight = 12;
    private const int AccessibleSelf = -1;

    private int value = MaximumVolume;
    public event EventHandler? ValueChanged;

    [System.ComponentModel.DefaultValue(100)]
    public int Value
    {
        get => value;
        set
        {
            int next = Math.Clamp(value, MinimumVolume, MaximumVolume);
            if (this.value == next) return;
            this.value = next;
            Invalidate();
            AccessibilityNotifyClients(AccessibleEvents.ValueChange, AccessibleSelf);
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public StudioVolume()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        BackColor = StudioTheme.Background;
        AccessibleName = "Sound volume";
        AccessibleRole = AccessibleRole.Slider;
        AccessibleDescription = "Adjust with arrow keys, Page Up, Page Down, Home or End.";
        TabStop = true;
        Cursor = Cursors.Hand;
    }

    private int Inset => Math.Max(1, (int)(TrackInset * DeviceDpi / (float)LogicalDpi));
    private int TrackWidth => Math.Max(1, Width - 2 * Inset);

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(BackColor);
        float scale = DeviceDpi / (float)LogicalDpi;
        int labelHeight = (int)(LabelHeight * scale);
        var label = new Rectangle(0, 0, Width, labelHeight);
        TextRenderer.DrawText(e.Graphics, "Sound volume", Font, label, StudioTheme.Text,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(e.Graphics, $"{Value}%", Font, label, StudioTheme.Muted,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        int y = labelHeight + Math.Max(0, Height - labelHeight) / 2;
        int x = Inset + (int)Math.Round(TrackWidth * Value / (float)MaximumVolume);
        using var track = new Pen(StudioTheme.Border, TrackThickness * scale);
        using var fill = new Pen(StudioTheme.Red, TrackThickness * scale);
        using var thumb = new SolidBrush(StudioTheme.Text);
        e.Graphics.DrawLine(track, Inset, y, Inset + TrackWidth, y);
        e.Graphics.DrawLine(fill, Inset, y, x, y);
        e.Graphics.FillRectangle(thumb, x - ThumbWidth / 2 * scale, y - ThumbHeight / 2 * scale, ThumbWidth * scale, ThumbHeight * scale);
        if (Focused && ShowFocusCues)
            ControlPaint.DrawFocusRectangle(e.Graphics, ClientRectangle, StudioTheme.Text, BackColor);
    }

    private void SetFromMouse(int x) => Value = (int)Math.Round((x - Inset) * (double)MaximumVolume / TrackWidth);
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        Focus();
        Capture = true;
        SetFromMouse(e.X);
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (Capture && e.Button == MouseButtons.Left) SetFromMouse(e.X);
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Left) Capture = false;
    }
    protected override bool IsInputKey(Keys keyData) => (keyData & Keys.KeyCode) is
        Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.End or Keys.PageUp or Keys.PageDown || base.IsInputKey(keyData);
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        int? next = e.KeyCode switch
        {
            Keys.Left or Keys.Down => Value - SmallStep,
            Keys.Right or Keys.Up => Value + SmallStep,
            Keys.PageDown => Value - LargeStep,
            Keys.PageUp => Value + LargeStep,
            Keys.Home => MinimumVolume,
            Keys.End => MaximumVolume,
            _ => null
        };
        if (next is not int volume) return;
        Value = volume;
        e.Handled = e.SuppressKeyPress = true;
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
    protected override AccessibleObject CreateAccessibilityInstance() => new VolumeAccessibleObject(this);

    private sealed class VolumeAccessibleObject(StudioVolume owner) : ControlAccessibleObject(owner)
    {
        public override string? Value
        {
            get => $"{owner.Value}%";
            set { if (int.TryParse(value?.TrimEnd('%'), out int volume)) owner.Value = volume; }
        }
    }
}
