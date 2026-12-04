using System.Drawing.Drawing2D;

namespace MicDJ;

internal sealed class BrandHeader : Control
{
    private const int LogicalDpi = 96;
    private static readonly RectangleF LogoSource = new(355, 92, 825, 618);
    private static readonly RectangleF LetteringSource = new(280, 733, 984, 212);
    private static readonly RectangleF LogoBounds = new(24, 14, 75, 59);
    private static readonly RectangleF LetteringBounds = new(110, 30, 148, 31);

    private readonly Image brand = Image.FromFile(Path.Combine(AppContext.BaseDirectory, "Assets", "brand.png"));
    public BrandHeader()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        AccessibleName = "MicDJ";
        BackColor = Color.Black;
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        float scale = DeviceDpi / (float)LogicalDpi;
        e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        // Both source regions come from the approved logo, preserving its custom lettering.
        e.Graphics.DrawImage(brand, ScaleBounds(LogoBounds, scale), LogoSource, GraphicsUnit.Pixel);
        e.Graphics.DrawImage(brand, ScaleBounds(LetteringBounds, scale), LetteringSource, GraphicsUnit.Pixel);
        using var border = new Pen(StudioTheme.Border);
        e.Graphics.DrawLine(border, 0, Height - 1, Width, Height - 1);
    }
    private static RectangleF ScaleBounds(RectangleF bounds, float scale) =>
        new(bounds.X * scale, bounds.Y * scale, bounds.Width * scale, bounds.Height * scale);

    protected override void Dispose(bool disposing)
    {
        if (disposing) brand.Dispose();
        base.Dispose(disposing);
    }
}
