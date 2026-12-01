namespace MicDJ;

internal sealed partial class KeyMappingsForm
{
    private const string FontFamilyName = "Bahnschrift";
    private const int HeaderHeight = 88;
    private const int FooterHeight = 94;
    private const int ContentPadding = 20;
    private const int HeadingFontSize = 18;
    private const int BodyFontSize = 10;
    private const int BrandWidthPercent = 55;
    private const int TitleWidthPercent = 45;
    private const int SearchLabelWidth = 120;
    private const int FieldBottomMargin = 10;
    private const int SearchHorizontalPadding = 10;
    private const int SearchTopPadding = 8;
    private const int SearchBottomPadding = 5;
    private const int EditorPadding = 16;
    private const int AssignButtonWidth = 140;
    private const int ShortcutLabelHeight = 30;
    private const int AssignButtonSpacing = 12;
    private const int FooterVerticalPadding = 22;
    private const int CancelButtonWidth = 140;
    private const int SaveButtonWidth = 170;
    private const int FooterButtonSpacing = 8;
    private const int SectionHeadingHeight = 36;
    private const int InstructionHeight = 28;
    private const int SearchRowHeight = 44;
    private const int SoundLabelHeight = 26;
    private const int SoundRowHeight = 44;
    private const int ShortcutEditorHeight = 128;
    private const int FeedbackHeight = 48;
    private const int ListHeadingHeight = 40;
    private const int BorderWidth = 1;

    private void BuildLayout()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Margin = Padding.Empty, ColumnCount = 1, RowCount = 3 };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, HeaderHeight));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, FooterHeight));
        root.Controls.Add(CreateHeader(), 0, 0);
        root.Controls.Add(CreateBody(), 0, 1);
        root.Controls.Add(CreateFooter(), 0, 2);
        Controls.Add(root);
    }

    private Control CreateHeader()
    {
        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            BackColor = Color.Black,
            ColumnCount = 2,
            RowCount = 1
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, BrandWidthPercent));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, TitleWidthPercent));
        header.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        header.Controls.Add(new BrandHeader { Dock = DockStyle.Fill, Margin = Padding.Empty }, 0, 0);
        header.Controls.Add(new Label
        {
            Text = "Key mappings",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleRight,
            Padding = new Padding(0, 0, ContentPadding, 0),
            Font = new Font(FontFamilyName, HeadingFontSize, FontStyle.Bold)
        }, 1, 0);
        header.Paint += (_, e) =>
        {
            using var pen = new Pen(StudioTheme.Border);
            e.Graphics.DrawLine(pen, 0, header.Height - BorderWidth, header.Width, header.Height - BorderWidth);
        };
        return header;
    }

    private Control CreateBody()
    {
        var body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            Padding = new Padding(ContentPadding),
            ColumnCount = 1,
            RowCount = 9
        };
        int[] rowHeights =
        [
            SectionHeadingHeight, InstructionHeight, SearchRowHeight, SoundLabelHeight,
            SoundRowHeight, ShortcutEditorHeight, FeedbackHeight, ListHeadingHeight
        ];
        foreach (int height in rowHeights)
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        body.Controls.Add(new Label
        {
            Text = "Assign a shortcut",
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            Font = new Font(FontFamilyName, HeadingFontSize, FontStyle.Bold)
        }, 0, 0);
        body.Controls.Add(new Label
        {
            Text = "Select a sound, capture a shortcut, then assign it.",
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            ForeColor = StudioTheme.Muted
        }, 0, 1);
        body.Controls.Add(CreateSearchRow(), 0, 2);
        body.Controls.Add(new Label
        {
            Text = "Sound",
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            Font = new Font(FontFamilyName, BodyFontSize, FontStyle.Bold)
        }, 0, 3);
        soundSelector.Margin = new Padding(0, 0, 0, FieldBottomMargin);
        body.Controls.Add(soundSelector, 0, 4);

        body.Controls.Add(CreateShortcutEditor(), 0, 5);
        feedbackLabel.Margin = Padding.Empty;
        body.Controls.Add(feedbackLabel, 0, 6);
        listTitle.Margin = Padding.Empty;
        body.Controls.Add(listTitle, 0, 7);
        body.Controls.Add(CreateMappingList(), 0, 8);
        return body;
    }

    private Control CreateSearchRow()
    {
        var searchRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, FieldBottomMargin),
            ColumnCount = 2,
            RowCount = 1
        };
        searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, SearchLabelWidth));
        searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        searchRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        searchRow.Controls.Add(new Label
        {
            Text = "Search",
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, 0);
        var searchFrame = new Panel
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            BackColor = StudioTheme.Field,
            Padding = new Padding(SearchHorizontalPadding, SearchTopPadding, SearchHorizontalPadding, SearchBottomPadding)
        };
        // Clear the old right border when the searchBox frame changes size.
        searchFrame.SizeChanged += (_, _) => searchFrame.Invalidate();
        searchFrame.Paint += (_, e) =>
        {
            using var pen = new Pen(searchBox.ContainsFocus ? StudioTheme.Red : StudioTheme.Border);
            e.Graphics.DrawRectangle(pen, 0, 0, searchFrame.Width - BorderWidth, searchFrame.Height - BorderWidth);
        };
        searchBox.Enter += (_, _) => searchFrame.Invalidate();
        searchBox.Leave += (_, _) => searchFrame.Invalidate();
        searchBox.BorderStyle = BorderStyle.None;
        searchFrame.Controls.Add(searchBox);
        searchRow.Controls.Add(searchFrame, 1, 0);
        return searchRow;
    }

    private Control CreateShortcutEditor()
    {
        var shortcutEditor = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            BackColor = StudioTheme.Panel,
            Padding = new Padding(EditorPadding),
            ColumnCount = 2,
            RowCount = 2
        };
        shortcutEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        shortcutEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, AssignButtonWidth));
        shortcutEditor.RowStyles.Add(new RowStyle(SizeType.Absolute, ShortcutLabelHeight));
        shortcutEditor.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var hint = new Label
        {
            Text = "Shortcut",
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            Font = new Font(FontFamilyName, BodyFontSize, FontStyle.Bold)
        };
        shortcutEditor.Controls.Add(hint, 0, 0);
        shortcutEditor.SetColumnSpan(hint, 2);
        shortcutCapture.Margin = Padding.Empty;
        assignButton.Margin = new Padding(AssignButtonSpacing, 0, 0, 0);
        shortcutEditor.Controls.Add(shortcutCapture, 0, 1);
        shortcutEditor.Controls.Add(assignButton, 1, 1);
        return shortcutEditor;
    }

    private Control CreateMappingList()
    {
        var listFrame = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(BorderWidth),
            BackColor = StudioTheme.Border,
            Margin = Padding.Empty
        };
        listFrame.Controls.Add(mappingsGrid);
        listFrame.Controls.Add(emptyState);
        return listFrame;
    }

    private Control CreateFooter()
    {
        var footer = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            Padding = new Padding(ContentPadding, FooterVerticalPadding, ContentPadding, FooterVerticalPadding),
            ColumnCount = 3,
            RowCount = 1
        };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, CancelButtonWidth));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, SaveButtonWidth));
        footer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        footer.Controls.Add(new Label
        {
            Text = "Changes apply when saved",
            ForeColor = StudioTheme.Muted,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = Padding.Empty
        }, 0, 0);
        var save = new StudioButton
        {
            Text = "Save mappings",
            Accent = true,
            Dock = DockStyle.Fill,
            Margin = new Padding(FooterButtonSpacing, 0, 0, 0)
        };
        var cancel = new StudioButton
        {
            Text = "Cancel",
            Dock = DockStyle.Fill,
            Margin = new Padding(FooterButtonSpacing, 0, 0, 0),
            DialogResult = DialogResult.Cancel
        };
        save.Click += SaveClicked;
        footer.Controls.Add(cancel, 1, 0);
        footer.Controls.Add(save, 2, 0);
        footer.Paint += (_, e) =>
        {
            using var pen = new Pen(StudioTheme.Border);
            e.Graphics.DrawLine(pen, ContentPadding, 0, footer.Width - ContentPadding, 0);
        };
        CancelButton = cancel;
        return footer;
    }
}
