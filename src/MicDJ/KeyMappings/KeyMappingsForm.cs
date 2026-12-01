using MicDJ.Core;

namespace MicDJ;

internal sealed partial class KeyMappingsForm : Form
{
    private static readonly Size DefaultClientSize = new(760, 840);
    private static readonly Size MinimumWindowSize = new(710, 820);
    private readonly KeyMappingEditor editor;
    private SoundChoice[] filteredSounds = [];
    private readonly TextBox searchBox = new()
    {
        PlaceholderText = "Search sounds by name…",
        Dock = DockStyle.Fill,
        BorderStyle = BorderStyle.FixedSingle
    };
    private readonly StudioCombo soundSelector = new();
    private readonly ShortcutCapture shortcutCapture = new() { Dock = DockStyle.Fill };
    private readonly Label feedbackLabel = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
    private readonly StudioButton assignButton = new() { Text = "Assign", Accent = true, Dock = DockStyle.Fill, Enabled = false };
    private readonly KeyMappingsGrid mappingsGrid = new();
    private readonly Label listTitle = new()
    {
        Text = "Existing mappings",
        Dock = DockStyle.Fill,
        Font = new Font(FontFamilyName, HeadingFontSize, FontStyle.Bold)
    };
    private readonly Label emptyState = new()
    {
        Dock = DockStyle.Fill,
        BackColor = StudioTheme.Background,
        ForeColor = StudioTheme.Muted,
        TextAlign = ContentAlignment.MiddleCenter,
        Text = "No shortcuts assigned yet\nChoose a sound above to create your first mapping."
    };


    public KeyMappingsForm(SoundChoice[] library, KeyMappings mappings, string savePath)
    {
        editor = new KeyMappingEditor(library, mappings, savePath);
        ConfigureWindow();
        BuildLayout();
        ConnectEvents();
        FilterSounds();
    }

    private void ConfigureWindow()
    {
        Text = "MicDJ — Key mappings";
        Font = new Font(FontFamilyName, BodyFontSize);
        BackColor = StudioTheme.Background;
        ForeColor = StudioTheme.Text;
        ClientSize = DefaultClientSize;
        MinimumSize = MinimumWindowSize;
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        Icon = new Icon(Path.Combine(AppContext.BaseDirectory, "Assets", "MicDJ.ico"));
        searchBox.BackColor = StudioTheme.Field;
        searchBox.ForeColor = StudioTheme.Text;
        searchBox.AccessibleName = "Search sounds by name";
        soundSelector.AccessibleName = "Sound to assign";
    }

    private void ConnectEvents()
    {
        searchBox.TextChanged += SearchChanged;
        soundSelector.SelectedIndexChanged += SoundChanged;
        shortcutCapture.ShortcutChanged += ShortcutChanged;
        assignButton.Click += AssignClicked;
        mappingsGrid.EditRequested += EditMapping;
        mappingsGrid.ClearRequested += ClearMapping;
    }

    private void SearchChanged(object? sender, EventArgs e) => FilterSounds();

    private void SoundChanged(object? sender, EventArgs e)
    {
        shortcutCapture.Reset();
        UpdateFeedback();
    }

    private void ShortcutChanged(object? sender, EventArgs e) => UpdateFeedback();

    private void AssignClicked(object? sender, EventArgs e) => Assign();

    private void SaveClicked(object? sender, EventArgs e) => Save();

    private void EditMapping(SoundChoice selected)
    {
        soundSelector.SelectedItem = selected;
        if (editor.GetShortcut(selected.Id) is Keys shortcut)
            shortcutCapture.SetShortcut(shortcut);
        shortcutCapture.Focus();
    }

    private void ClearMapping(SoundChoice selected)
    {
        editor.Remove(selected.Id);
        shortcutCapture.Reset();
        RefreshRows();
        UpdateFeedback();
    }

    private void FilterSounds()
    {
        string? previousId = (soundSelector.SelectedItem as SoundChoice)?.Id;
        filteredSounds = editor.FilterSounds(searchBox.Text);
        soundSelector.BeginUpdate();
        try
        {
            soundSelector.Items.Clear();
            soundSelector.Items.AddRange(filteredSounds);
            soundSelector.SelectedItem = filteredSounds.FirstOrDefault(item => item.Id == previousId);
            if (soundSelector.SelectedIndex < 0 && soundSelector.Items.Count > 0)
                soundSelector.SelectedIndex = 0;
        }
        finally
        {
            soundSelector.EndUpdate();
        }

        soundSelector.Enabled = shortcutCapture.Enabled = filteredSounds.Length > 0;
        RefreshRows();
        UpdateFeedback();
    }

    private void RefreshRows()
    {
        mappingsGrid.ShowMappings(editor.GetMappings(filteredSounds));
        bool hasMappings = mappingsGrid.Rows.Count > 0;
        listTitle.Text = hasMappings ? $"Existing mappings ({mappingsGrid.Rows.Count})" : "Existing mappings";
        emptyState.Text = !string.IsNullOrWhiteSpace(searchBox.Text)
            ? "No mappings match your search.\nTry another sound name."
            : "No shortcuts assigned yet\nChoose a sound above to create your first mapping.";
        emptyState.Visible = !hasMappings;
        mappingsGrid.Visible = hasMappings;
        if (emptyState.Visible) emptyState.BringToFront();
    }

    private void UpdateFeedback()
    {
        var validation = editor.Validate(soundSelector.SelectedItem as SoundChoice, shortcutCapture.Shortcut);
        feedbackLabel.Text = validation.Message;
        feedbackLabel.ForeColor = validation.IsError ? StudioTheme.Red : StudioTheme.Muted;
        assignButton.Enabled = validation.CanAssign;
    }

    private void Assign()
    {
        if (!assignButton.Enabled || soundSelector.SelectedItem is not SoundChoice selected || shortcutCapture.Shortcut is not Keys shortcut)
            return;

        editor.Assign(selected, shortcut);
        RefreshRows();
        shortcutCapture.Reset();
        feedbackLabel.Text = $"Assigned {KeyMappings.Format(shortcut)} to {selected.Name}. Save to apply.";
    }

    private void Save()
    {
        if (shortcutCapture.Shortcut != null)
        {
            feedbackLabel.Text = "Assign the captured shortcut first, or press Esc in the capture field to discard it.";
            return;
        }

        try
        {
            editor.Save();
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Could not save key mappings", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        KeyMappingsWindowAppearance.Apply(Handle);
    }
}
