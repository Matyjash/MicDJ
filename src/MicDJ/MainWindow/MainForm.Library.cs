namespace MicDJ;

internal sealed partial class MainForm
{
    private void LoadLibrary()
    {
        soundLibrary.Load();
        soundList.Items.Clear();
        soundList.Items.AddRange(soundLibrary.Items.ToArray());
        soundList.SelectedIndex = 0;
    }

    private async Task AddSoundsAsync(Button addButton)
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "WAV files (*.wav)|*.wav",
            Multiselect = true,
            Title = "Add sounds (up to 2 minutes)"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        addButton.Enabled = false;
        try
        {
            foreach (string source in dialog.FileNames)
            {
                if (lifetime.IsCancellationRequested) break;
                await GuardAsync(async () =>
                {
                    var sound = await soundLibrary.ImportAsync(source, lifetime.Token);
                    if (IsDisposed || closing) return;
                    soundList.Items.Add(sound);
                    soundList.SelectedItem = sound;
                });
            }
        }
        finally
        {
            if (!IsDisposed) addButton.Enabled = true;
        }
    }

    private async Task RemoveSoundAsync()
    {
        if (soundList.SelectedItem is not SoundItem item) return;
        if (item.BuiltIn) throw new InvalidOperationException("The sample sound is a permanent part of the library.");
        await playback.RemoveAsync(item, () => soundLibrary.Remove(item));
        if (IsDisposed || closing) return;
        soundList.Items.Remove(item);
        keyMappings.Remove(item.Id);
        RegisterHotKeys();
        keyMappings.Save(KeyMappingsPath);
    }

    private async Task ToggleSelectedSoundAsync()
    {
        if (soundList.SelectedItem is SoundItem sound)
            await playback.ToggleAsync(sound);
    }

    private void UpdatePlayback()
    {
        if (IsDisposed) return;
        playback.Refresh();
        if (playback.PlayingSound != null) playbackTimer.Start();
        else playbackTimer.Stop();
        soundList.UpdatePlayback(playback.PlayingSound);
        UpdatePlayButton();
    }

    private void UpdatePlayButton()
    {
        playButton.Enabled = session.IsRunning && soundList.SelectedItem is SoundItem;
        var selected = soundList.SelectedItem as SoundItem;
        playButton.Text = selected != null && playback.LoadingSound == selected
            ? "Cancel loading"
            : selected != null && playback.PlayingSound == selected && session.IsPlaying
                ? "■  Stop sound" : "▶  Play";
    }
}
