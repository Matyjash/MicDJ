using MicDJ.Core;

namespace MicDJ;

internal sealed partial class MainForm
{
    private void ConnectEvents(Button add, Button remove)
    {
        soundList.ShortcutText = item => item is SoundItem sound && keyMappings.Bindings.TryGetValue(sound.Id, out var shortcut)
            ? KeyMappings.Format(shortcut) : null;
        playbackTimer.Tick += (_, _) => UpdatePlayback();
        FormClosed += (_, _) => playbackTimer.Dispose();
        Disposed += (_, _) => hotKeys.Dispose();
        hotKeys.Pressed += HotKeyPressed;
        startButton.Click += (_, _) => StartMix();
        stopButton.Click += (_, _) => StopMix();
        refreshButton.Click += (_, _) => Guard(RefreshDevices);
        add.Click += (_, _) => AddSounds();
        remove.Click += (_, _) => Guard(RemoveSound);
        playButton.Click += (_, _) => Guard(PlaySound);
        soundList.DoubleClick += (_, _) => Guard(PlaySound);
        soundList.SelectedIndexChanged += (_, _) => UpdatePlayButton();
        micToggle.CheckedChanged += (_, _) => { if (engine != null) engine.MicrophoneEnabled = micToggle.Checked; };
        monitorMicrophoneToggle.CheckedChanged += (_, _) => { if (engine != null) engine.MonitorMicrophone = monitorMicrophoneToggle.Checked; };
        monitorSoundsToggle.CheckedChanged += (_, _) => { if (engine != null) engine.MonitorSounds = monitorSoundsToggle.Checked; };
        volumeControl.ValueChanged += (_, _) => { if (engine != null) engine.SoundVolume = volumeControl.Value / VolumePercentScale; };
        destinationSelector.SelectedIndexChanged += (_, _) => UpdateMode();
        RememberDeviceSelection(microphoneSelector, id => deviceSelections.Microphone = id);
        RememberDeviceSelection(destinationSelector, id => deviceSelections.Destination = id);
        RememberDeviceSelection(virtualInputSelector, id => deviceSelections.VirtualInput = id);
        RememberDeviceSelection(headphonesSelector, id => deviceSelections.Headphones = id);
        Shown += MainFormShown;
        FormClosing += MainFormClosing;
    }

    private void RememberDeviceSelection(ComboBox combo, Action<string> assign)
    {
        combo.SelectionChangeCommitted += (_, _) => Guard(() =>
        {
            assign(SelectedId(combo));
            deviceSelections.Save(DeviceSelectionsPath);
        });
    }

    private void HotKeyPressed(string id)
    {
        if (engine == null || !Enabled || closing || ContainsOpenDropdown()) return;
        var sound = soundList.Items.Cast<SoundItem>().FirstOrDefault(item => StringComparer.OrdinalIgnoreCase.Equals(item.Id, id));
        if (sound != null) Guard(() => PlaySound(sound));
    }

    private void MainFormShown(object? sender, EventArgs e)
    {
        Guard(() => defaultInputSession.Restore());
        Guard(() => deviceSelections = DeviceSelections.Load(DeviceSelectionsPath));
        Guard(RefreshDevices);
        Guard(LoadLibrary);
        Guard(LoadKeyMappings);
        UpdateState();
    }

    private void MainFormClosing(object? sender, FormClosingEventArgs e)
    {
        closing = true;
        if (!StopMix())
        {
            e.Cancel = true;
            closing = false;
        }
    }
}
