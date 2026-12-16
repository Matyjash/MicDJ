using System.Runtime.InteropServices;

namespace MicDJ;

// The popup is a separate native list box with its own mouse and paint messages.
internal sealed class ComboBoxList
{
    private const int ListItemFromPoint = 0x01A9;
    private const int ListGetItemRect = 0x0198;
    private const int ListBoxError = -1;
    private const int WordBits = 16;
    private readonly nint handle;

    private ComboBoxList(nint handle) => this.handle = handle;

    internal static ComboBoxList? FromComboBox(nint combo)
    {
        var info = new ComboBoxInfo { Size = Marshal.SizeOf<ComboBoxInfo>() };
        if (!GetComboBoxInfo(combo, ref info) || info.List == nint.Zero) return null;
        return new ComboBoxList(info.List);
    }

    internal int? ItemAtPoint(Point screenPoint)
    {
        if (!ScreenToClient(handle, ref screenPoint)) return null;
        int coordinates = (screenPoint.Y << WordBits) | (screenPoint.X & ushort.MaxValue);
        int result = (int)SendMessage(handle, ListItemFromPoint, nint.Zero, coordinates);
        bool outsideList = (result >> WordBits) != 0;
        return outsideList ? null : result;
    }

    internal Rectangle GetItemBounds(int index)
    {
        return TryGetItemRect(index, out var row)
            ? Rectangle.FromLTRB(row.Left, row.Top, row.Right, row.Bottom)
            : Rectangle.Empty;
    }

    internal void InvalidateItem(int index)
    {
        if (TryGetItemRect(index, out var row))
            InvalidateRect(handle, ref row, erase: false);
    }

    private bool TryGetItemRect(int index, out NativeRect row) =>
        SendMessage(handle, ListGetItemRect, index, out row) != ListBoxError;

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ComboBoxInfo
    {
        public int Size;
        public NativeRect Item, Button;
        public int ButtonState;
        public nint Combo, Edit, List;
    }

    [DllImport("user32.dll")]
    private static extern bool GetComboBoxInfo(nint combo, ref ComboBoxInfo info);

    [DllImport("user32.dll")]
    private static extern bool ScreenToClient(nint window, ref Point point);

    [DllImport("user32.dll")]
    private static extern nint SendMessage(nint window, int message, nint wParam, nint lParam);

    [DllImport("user32.dll")]
    private static extern nint SendMessage(nint window, int message, nint wParam, out NativeRect rect);

    [DllImport("user32.dll")]
    private static extern bool InvalidateRect(nint window, ref NativeRect rect, bool erase);
}
