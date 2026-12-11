using MicDJ.Audio;
using MicDJ.Core;

namespace MicDJ;

internal sealed partial class MainForm : Form
{
    private const int PlaybackRefreshMilliseconds = 80;
    private const float VolumePercentScale = 100f;
    private const string FontFamilyName = "Bahnschrift";
    private const int BodyFontSize = 10;
    private static readonly Size DefaultClientSize = new(760, 840);
    private static readonly Size MinimumWindowSize = new(710, 820);

    private readonly ComboBox microphoneSelector = NewCombo();
    private readonly ComboBox destinationSelector = NewCombo();
    private readonly ComboBox virtualInputSelector = NewCombo();
    private readonly ComboBox headphonesSelector = NewCombo();
    private readonly CheckBox micToggle = new StudioToggle { Text = "Microphone enabled", Checked = true };
    private readonly CheckBox monitorMicrophoneToggle = new StudioToggle { Text = "Monitor mic" };
    private readonly CheckBox monitorSoundsToggle = new StudioToggle { Text = "Monitor sounds", Checked = true };
    private readonly StudioLibrary soundList = new();
    private readonly StudioVolume volumeControl = new();
    private readonly Button startButton = NewButton("▶  Start", true);
    private readonly Button stopButton = NewButton("■  Stop");
    private readonly Button playButton = NewButton("▶  Play");
    private readonly Button refreshButton = NewButton("Refresh devices");
    private readonly Label statusLabel = new() { Text = "Ready" };
    private readonly string dataDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MicDJ");
    private readonly MixerSession session;
    private readonly SoundLibrary soundLibrary;
    private readonly SoundPlaybackController playback;
    private readonly CancellationTokenSource lifetime = new();
    private bool closing;
    private readonly System.Windows.Forms.Timer playbackTimer = new() { Interval = PlaybackRefreshMilliseconds };
    private DeviceSelections deviceSelections = new();
    private string DeviceSelectionsPath => Path.Combine(dataDirectory, "devices.json");
    private KeyMappings keyMappings = new();
    private readonly GlobalHotKeys hotKeys = new();
    private string KeyMappingsPath => Path.Combine(dataDirectory, "key-mappings.json");

    public MainForm()
    {
        Text = "MicDJ";
        Font = new Font(FontFamilyName, BodyFontSize);
        BackColor = StudioTheme.Background;
        ForeColor = StudioTheme.Text;
        ClientSize = DefaultClientSize;
        MinimumSize = MinimumWindowSize;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;
        session = new MixerSession(
            new DefaultInputSession(new WindowsDefaultInputs(), Path.Combine(dataDirectory, "input-session.json")),
            () => new AudioEngine());
        soundLibrary = new SoundLibrary(new SoundLibraryStore(Path.Combine(dataDirectory, "Sounds")));
        playback = new SoundPlaybackController(session, WaveSoundLoader.Load);

        var (add, remove) = BuildStudioLayout();
        ConnectEvents(add, remove);
        UpdateState();
    }

    private static ComboBox NewCombo() => new StudioCombo();
    private static Button NewButton(string text, bool accent = false) => new StudioButton { Text = text, Accent = accent };
    private void Guard(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
    }
    private async Task GuardAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (OperationCanceledException) when (lifetime.IsCancellationRequested) { }
        catch (Exception ex)
        {
            if (!IsDisposed && !closing) ShowError(ex.Message);
        }
    }

    private void ShowError(string message) => MessageBox.Show(this, message, "MicDJ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
}
