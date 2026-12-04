using System.Runtime.InteropServices;

namespace MicDJ;

internal sealed partial class MainForm
{
    private const int HeaderHeight = 88;
    private const int FooterHeight = 94;
    private const int MappingButtonWidth = 200;
    private const int MappingVerticalMargin = 24;
    private const int ContentPadding = 20;
    private const int DevicePanelInset = 16;
    private const int DevicesWidthPercent = 35;
    private const int LibraryWidthPercent = 65;
    private const int DeviceHeadingHeight = 38;
    private const int DeviceHintHeight = 44;
    private const int DeviceRowHeight = 82;
    private const int DeviceSelectorCount = 4;
    private const int RefreshButtonHeight = 44;
    private const int TogglesHeight = 100;
    private const int LibraryHeadingHeight = 48;
    private const int LibraryActionsHeight = 56;
    private const int ToggleBottomMargin = 10;
    private const int ActionsTopMargin = 14;
    private const int AddButtonWidthPercent = 32;
    private const int PlayButtonWidthPercent = 26;
    private const int RemoveButtonWidthPercent = 42;
    private const int ActionButtonSpacing = 7;
    private const int FooterVerticalPadding = 22;
    private const int SessionButtonWidth = 140;
    private const int SessionButtonSpacing = 8;
    private const int HeadingFontSize = 18;
    private const int DeviceLabelHeight = 27;
    private const int DeviceBottomMargin = 18;
    private const int BorderWidth = 1;
    private const int DarkModeAttribute = 20;
    private const int DarkModeEnabled = 1;

    private (Button Add, Button Remove) BuildStudioLayout()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Margin = Padding.Empty, ColumnCount = 1, RowCount = 3 };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, HeaderHeight));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, FooterHeight));
        root.Controls.Add(CreateHeader(), 0, 0);
        var body = new TableLayoutPanel { Dock = DockStyle.Fill, Margin = Padding.Empty, ColumnCount = 2, RowCount = 1 };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, DevicesWidthPercent));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, LibraryWidthPercent));
        root.Controls.Add(body, 0, 1);

        body.Controls.Add(CreateDevicePanel(), 0, 0);
        var (library, add, remove) = CreateLibraryPanel();
        body.Controls.Add(library, 1, 0);
        root.Controls.Add(CreateFooter(), 0, 2);
        Controls.Add(root);
        Icon = new Icon(Path.Combine(AppContext.BaseDirectory, "Assets", "MicDJ.ico"));
        return (add, remove);
    }

    private Control CreateHeader()
    {
        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.Black
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, MappingButtonWidth));
        header.Controls.Add(new BrandHeader { Dock = DockStyle.Fill, Margin = Padding.Empty }, 0, 0);
        var mappingButton = new StudioButton
        {
            Text = "Key mappings",
            KeyboardIcon = true,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, MappingVerticalMargin, ContentPadding, MappingVerticalMargin),
            AccessibleName = "Open key mappings"
        };
        mappingButton.Click += (_, _) => Guard(OpenKeyMappings);
        header.Controls.Add(mappingButton, 1, 0);
        header.Paint += (_, e) => { using var border = new Pen(StudioTheme.Border); e.Graphics.DrawLine(border, 0, header.Height - BorderWidth, header.Width, header.Height - BorderWidth); };
        return header;
    }

    private Control CreateDevicePanel()
    {
        var devices = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = StudioTheme.Panel,
            Padding = new Padding(ContentPadding, ContentPadding, DevicePanelInset, DevicePanelInset),
            Margin = Padding.Empty,
            ColumnCount = 1,
            RowCount = 8
        };
        devices.RowStyles.Add(new RowStyle(SizeType.Absolute, DeviceHeadingHeight));
        devices.RowStyles.Add(new RowStyle(SizeType.Absolute, DeviceHintHeight));
        for (int i = 0; i < DeviceSelectorCount; i++) devices.RowStyles.Add(new RowStyle(SizeType.Absolute, DeviceRowHeight));
        devices.RowStyles.Add(new RowStyle(SizeType.Absolute, RefreshButtonHeight));
        devices.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        devices.Controls.Add(Heading("Devices"), 0, 0);
        devices.Controls.Add(new Label
        {
            Text = "Select the audio devices used by MicDJ.",
            Dock = DockStyle.Fill,
            ForeColor = StudioTheme.Muted,
            Margin = Padding.Empty
        }, 0, 1);
        AddDevice(devices, 2, "Physical microphone", microphoneSelector);
        AddDevice(devices, 3, "Mix output", destinationSelector);
        AddDevice(devices, 4, "Virtual input", virtualInputSelector);
        AddDevice(devices, 5, "Headphones / monitor", headphonesSelector);
        refreshButton.Dock = DockStyle.Fill;
        devices.Controls.Add(refreshButton, 0, 6);
        return devices;
    }

    private (Control Panel, Button Add, Button Remove) CreateLibraryPanel()
    {
        var library = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            Padding = new Padding(ContentPadding),
            ColumnCount = 1,
            RowCount = 4
        };
        library.RowStyles.Add(new RowStyle(SizeType.Absolute, TogglesHeight));
        library.RowStyles.Add(new RowStyle(SizeType.Absolute, LibraryHeadingHeight));
        library.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        library.RowStyles.Add(new RowStyle(SizeType.Absolute, LibraryActionsHeight));
        var toggles = new TableLayoutPanel { Dock = DockStyle.Fill, Margin = Padding.Empty, ColumnCount = 2, RowCount = 2 };
        toggles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        toggles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        toggles.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        toggles.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        micToggle.Dock = monitorMicrophoneToggle.Dock = monitorSoundsToggle.Dock = DockStyle.Fill;
        micToggle.Margin = monitorMicrophoneToggle.Margin = monitorSoundsToggle.Margin = new Padding(0, 0, 0, ToggleBottomMargin);
        toggles.Controls.Add(micToggle, 0, 0);
        volumeControl.Dock = DockStyle.Fill;
        volumeControl.Margin = new Padding(0, 0, 0, ToggleBottomMargin);
        toggles.Controls.Add(volumeControl, 1, 0);
        toggles.Controls.Add(monitorMicrophoneToggle, 0, 1);
        toggles.Controls.Add(monitorSoundsToggle, 1, 1);
        library.Controls.Add(toggles, 0, 0);
        library.Controls.Add(Heading("Sound library"), 0, 1);
        var listFrame = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(BorderWidth),
            BackColor = StudioTheme.Border,
            Margin = Padding.Empty
        };
        listFrame.Controls.Add(soundList);
        library.Controls.Add(listFrame, 0, 2);
        var actions = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, ActionsTopMargin, 0, 0),
            ColumnCount = 3,
            RowCount = 1
        };
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, AddButtonWidthPercent));
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, PlayButtonWidthPercent));
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, RemoveButtonWidthPercent));
        var add = NewButton("+  Add WAV");
        var remove = NewButton("Remove from list");
        Button[] buttons = [add, playButton, remove];
        for (int i = 0; i < buttons.Length; i++)
        {
            buttons[i].Dock = DockStyle.Fill;
            buttons[i].Margin = new Padding(i == 0 ? 0 : ActionButtonSpacing, 0, 0, 0);
            actions.Controls.Add(buttons[i], i, 0);
        }
        library.Controls.Add(actions, 0, 3);
        return (library, add, remove);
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
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, SessionButtonWidth));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, SessionButtonWidth));
        statusLabel.Dock = DockStyle.Fill;
        statusLabel.AutoSize = false;
        statusLabel.Padding = Padding.Empty;
        statusLabel.TextAlign = ContentAlignment.MiddleLeft;
        statusLabel.ForeColor = StudioTheme.Text;
        startButton.Dock = stopButton.Dock = DockStyle.Fill;
        startButton.Margin = new Padding(SessionButtonSpacing, 0, 0, 0);
        stopButton.Margin = new Padding(SessionButtonSpacing, 0, 0, 0);
        footer.Controls.Add(statusLabel, 0, 0);
        footer.Controls.Add(startButton, 1, 0);
        footer.Controls.Add(stopButton, 2, 0);
        footer.Paint += (_, e) => e.Graphics.DrawLine(Pens.DimGray, ContentPadding, 0, footer.Width - ContentPadding, 0);
        return footer;
    }

    private static Label Heading(string text) => new() { Text = text, Font = new Font(FontFamilyName, HeadingFontSize, FontStyle.Bold), Dock = DockStyle.Fill, Margin = Padding.Empty };

    private static void AddDevice(TableLayoutPanel parent, int row, string text, ComboBox combo)
    {
        var group = new TableLayoutPanel { Dock = DockStyle.Fill, Margin = Padding.Empty, ColumnCount = 1, RowCount = 2 };
        group.RowStyles.Add(new RowStyle(SizeType.Absolute, DeviceLabelHeight));
        group.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        group.Controls.Add(new Label
        {
            Text = text,
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            Font = new Font(FontFamilyName, BodyFontSize, FontStyle.Bold)
        }, 0, 0);
        combo.AccessibleName = text;
        combo.Margin = new Padding(0, 0, 0, DeviceBottomMargin);
        group.Controls.Add(combo, 0, 1);
        parent.Controls.Add(group, 0, row);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int dark = DarkModeEnabled;
        DwmSetWindowAttribute(Handle, DarkModeAttribute, ref dark, sizeof(int));
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);
}
