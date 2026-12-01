using MicDJ.Core;

namespace MicDJ;

internal sealed class KeyMappingsGrid : DataGridView
{
    private const int SoundColumn = 0;
    private const int ShortcutColumn = 1;
    private const int EditColumn = 2;
    private const int ClearColumn = 3;
    private const int HeaderHeight = 36;
    private const int MappingRowHeight = 52;
    private const int CellHorizontalPadding = 12;
    private const int SoundColumnWeight = 60;
    private const int ShortcutColumnWeight = 40;
    private const int ActionColumnWidth = 64;
    private const int LogicalDpi = 96;
    private const int SelectionStripeWidth = 4;
    private const int CellInset = 8;
    private const int ShortcutTextPadding = 18;
    private const int FocusInset = 3;
    private const int BorderWidth = 1;

    public event Action<SoundChoice>? EditRequested;
    public event Action<SoundChoice>? ClearRequested;

    public KeyMappingsGrid()
    {
        Dock = DockStyle.Fill;
        BackgroundColor = StudioTheme.Background;
        BorderStyle = BorderStyle.None;
        CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        ColumnHeadersHeight = HeaderHeight;
        ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        GridColor = StudioTheme.Border;
        EnableHeadersVisualStyles = false;
        ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle { BackColor = StudioTheme.Panel, ForeColor = StudioTheme.Text };
        ColumnHeadersDefaultCellStyle.SelectionBackColor = StudioTheme.Panel;
        ColumnHeadersDefaultCellStyle.SelectionForeColor = StudioTheme.Text;
        DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = StudioTheme.Background,
            ForeColor = StudioTheme.Text,
            SelectionBackColor = StudioTheme.Selection,
            SelectionForeColor = StudioTheme.Text,
            Padding = new Padding(CellHorizontalPadding, 0, CellHorizontalPadding, 0)
        };
        RowTemplate.Height = MappingRowHeight;
        RowHeadersVisible = false;
        AllowUserToAddRows = AllowUserToDeleteRows = AllowUserToResizeRows = false;
        ReadOnly = true;
        MultiSelect = false;
        SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        ScrollBars = ScrollBars.Vertical;
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        AccessibleName = "Existing key mappings";
        Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Sound",
            FillWeight = SoundColumnWeight,
            SortMode = DataGridViewColumnSortMode.NotSortable
        });
        Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Shortcut",
            FillWeight = ShortcutColumnWeight,
            SortMode = DataGridViewColumnSortMode.NotSortable
        });
        Columns.Add(new DataGridViewButtonColumn
        {
            HeaderText = "",
            Text = "Edit",
            UseColumnTextForButtonValue = true,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
            Width = ActionColumnWidth,
            FlatStyle = FlatStyle.Flat
        });
        Columns.Add(new DataGridViewButtonColumn
        {
            HeaderText = "",
            Text = "Clear",
            UseColumnTextForButtonValue = true,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
            Width = ActionColumnWidth,
            FlatStyle = FlatStyle.Flat
        });
        CellPainting += PaintMappingCell;
    }

    public void ShowMappings(IEnumerable<KeyMappingEntry> mappings)
    {
        Rows.Clear();
        foreach (var mapping in mappings)
        {
            int index = Rows.Add(mapping.Sound.Name, KeyMappings.Format(mapping.Shortcut));
            Rows[index].Tag = mapping.Sound;
        }
    }

    protected override void OnCellContentClick(DataGridViewCellEventArgs e)
    {
        base.OnCellContentClick(e);
        if (e.RowIndex < 0 || Rows[e.RowIndex].Tag is not SoundChoice selected) return;

        switch (e.ColumnIndex)
        {
            case EditColumn:
                EditRequested?.Invoke(selected);
                break;
            case ClearColumn:
                ClearRequested?.Invoke(selected);
                break;
        }
    }

    private void PaintMappingCell(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || e.Graphics == null || e.ColumnIndex < 0) return;
        e.PaintBackground(e.ClipBounds, true);
        bool selected = (e.State & DataGridViewElementStates.Selected) != 0;
        using var border = new Pen(StudioTheme.Border);
        e.Graphics.DrawLine(border, e.CellBounds.Left, e.CellBounds.Bottom - BorderWidth, e.CellBounds.Right, e.CellBounds.Bottom - BorderWidth);
        if (e.ColumnIndex == SoundColumn)
        {
            e.PaintContent(e.ClipBounds);
            if (selected)
            {
                using var red = new SolidBrush(StudioTheme.Red);
                e.Graphics.FillRectangle(red, e.CellBounds.Left, e.CellBounds.Top, SelectionStripeWidth * DeviceDpi / (float)LogicalDpi, e.CellBounds.Height - BorderWidth);
            }
        }
        else
        {
            int inset = (int)(CellInset * DeviceDpi / (float)LogicalDpi);
            Rectangle box = Rectangle.Inflate(e.CellBounds, -inset, -inset);
            string text = Convert.ToString(e.FormattedValue) ?? string.Empty;
            if (e.ColumnIndex == ShortcutColumn)
                box.Width = Math.Min(box.Width, TextRenderer.MeasureText(text, Font).Width + ShortcutTextPadding * DeviceDpi / LogicalDpi);
            using var fill = new SolidBrush(StudioTheme.Field);
            e.Graphics.FillRectangle(fill, box);
            e.Graphics.DrawRectangle(border, box.X, box.Y, box.Width - BorderWidth, box.Height - BorderWidth);
            TextRenderer.DrawText(e.Graphics, text, Font, box, StudioTheme.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            if (Focused && CurrentCell?.RowIndex == e.RowIndex && CurrentCell.ColumnIndex == e.ColumnIndex)
                ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(box, -FocusInset, -FocusInset));
        }
        e.Handled = true;
    }

}
