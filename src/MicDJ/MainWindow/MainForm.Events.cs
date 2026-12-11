using MicDJ.Core;

namespace MicDJ;

internal sealed partial class MainForm
{
    private void ConnectEvents(Button add, Button remove)
    {
        soundList.ShortcutText = item => item is SoundItem sound && keyMappings.Bindings.TryGetValue(sound.Id, out var shortcut)
            ? KeyMappings.Format(shortcut) : null;
        playbackTimer.Tick += (_, _) => UpdatePlayback();
        playback.Changed += UpdatePlayback;
        session.Failed += MixerFailed;
        Disposed += MainFormDisposed;
        hotKeys.Pressed += HotKeyPressed;
        startButton.Click += (_, _) => StartMix();
        stopButton.Click += (_, _) => StopMix();
        refreshButton.Click += (_, _) => Guard(RefreshDevices);
        add.Click += async (_, _) => await GuardAsync(() => AddSoundsAsync(add));
        remove.Click += async (_, _) => await GuardAsync(RemoveSoundAsync);
        playButton.Click += async (_, _) => await GuardAsync(ToggleSelectedSoundAsync);
        soundList.DoubleClick += async (_, _) => await GuardAsync(ToggleSelectedSoundAsync);
        soundList.SelectedIndexChanged += (_, _) => UpdatePlayButton();
        micToggle.CheckedChanged += (_, _) => session.MicrophoneEnabled = micToggle.Checked;
        monitorMicrophoneToggle.CheckedChanged += (_, _) => session.MonitorMicrophone = monitorMicrophoneToggle.Checked;
        monitorSoundsToggle.CheckedChanged += (_, _) => session.MonitorSounds = monitorSoundsToggle.Checked;
        volumeControl.ValueChanged += (_, _) => session.SoundVolume = volumeControl.Value / VolumePercentScale;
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

    private async void HotKeyPressed(string id)
    {
        if (!session.IsRunning || !Enabled || closing || ContainsOpenDropdown()) return;
        var sound = soundLibrary.Find(id);
        if (sound != null) await GuardAsync(() => playback.PlayAsync(sound));
    }

    private void MainFormShown(object? sender, EventArgs e)
    {
        Guard(() => session.RestoreInput());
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

    private void MainFormDisposed(object? sender, EventArgs e)
    {
        lifetime.Cancel();
        playback.Dispose();
        playbackTimer.Dispose();
        hotKeys.Dispose();
        session.Failed -= MixerFailed;
        try { session.Dispose(); }
        finally { lifetime.Dispose(); }
    }
}
