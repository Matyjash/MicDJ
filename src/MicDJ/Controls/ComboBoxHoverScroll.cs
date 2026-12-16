using System.Diagnostics;

namespace MicDJ;

internal sealed class ComboBoxHoverScroll : IDisposable
{
    private const int FrameIntervalMilliseconds = 30;
    private const double PauseSeconds = 0.7;
    private const int LogicalPixelsPerSecond = 45;

    private readonly ComboBoxList list;
    private readonly Func<int, Rectangle, int> measureOverflow;
    private readonly double pixelsPerSecond;
    private readonly System.Windows.Forms.Timer timer = new() { Interval = FrameIntervalMilliseconds };
    private readonly Stopwatch elapsed = new();
    private int? hoveredIndex;
    private int overflow;
    private int offset;

    internal ComboBoxHoverScroll(ComboBoxList list, Func<int, Rectangle, int> measureOverflow, double dpiScale)
    {
        this.list = list;
        this.measureOverflow = measureOverflow;
        pixelsPerSecond = LogicalPixelsPerSecond * dpiScale;
        timer.Tick += UpdateHover;
        timer.Start();
    }

    internal int? OffsetFor(int index) => hoveredIndex == index && overflow > 0 ? offset : null;

    private void UpdateHover(object? sender, EventArgs e)
    {
        int? index = list.ItemAtPoint(Control.MousePosition);
        if (index != hoveredIndex)
        {
            ChangeItem(index);
            return;
        }

        if (index is not int item || overflow <= 0) return;
        int nextOffset = CalculateOffset(elapsed.Elapsed.TotalSeconds);
        if (nextOffset == offset) return;

        offset = nextOffset;
        list.InvalidateItem(item);
    }

    private void ChangeItem(int? index)
    {
        if (hoveredIndex is int previous && overflow > 0) list.InvalidateItem(previous);
        hoveredIndex = index;
        offset = 0;
        overflow = 0;
        if (index is not int item) return;

        overflow = measureOverflow(item, list.GetItemBounds(item));
        if (overflow <= 0) return;
        elapsed.Restart();
        list.InvalidateItem(item);
    }

    private int CalculateOffset(double elapsedSeconds)
    {
        double travelSeconds = overflow / pixelsPerSecond;
        double cycleSeconds = PauseSeconds + travelSeconds + PauseSeconds;
        double scrollingSeconds = elapsedSeconds % cycleSeconds - PauseSeconds;
        return Math.Clamp((int)(scrollingSeconds * pixelsPerSecond), 0, overflow);
    }

    public void Dispose() => timer.Dispose();
}
