using MicDJ.Audio;

namespace MicDJ;

internal sealed partial class MainForm
{
    private void LoadLibrary()
    {
        var items = soundLibrary.Load().ToArray();
        soundList.Items.Clear();
        soundList.Items.AddRange(items);
        soundList.SelectedIndex = 0;
    }
    private void AddSounds()
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "WAV files (*.wav)|*.wav",
            Multiselect = true,
            Title = "Add sounds (up to 2 minutes)"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        foreach (string source in dialog.FileNames)
            Guard(() =>
            {
                soundList.Items.Add(soundLibrary.Import(source));
                soundList.SelectedIndex = soundList.Items.Count - 1;
            });
    }
    private void RemoveSound()
    {
        if (soundList.SelectedItem is not SoundItem item) return;
        soundLibrary.Remove(item);
        if (playingSound == item)
        {
            engine?.StopSound();
            UpdatePlayback();
        }
        soundList.Items.Remove(item);
        keyMappings.Remove(item.Id);
        RegisterHotKeys();
        keyMappings.Save(KeyMappingsPath);
    }
    private void PlaySound()
    {
        if (engine == null || soundList.SelectedItem is not SoundItem sound) return;
        if (playingSound == sound && engine.IsPlaying)
        {
            engine.StopSound();
            UpdatePlayback();
            return;
        }
        PlaySound(sound);
    }

    private void PlaySound(SoundItem sound)
    {
        if (engine == null) return;
        engine.Play(WaveSoundLoader.Load(sound.Path));
        playingSound = sound;
        playbackTimer.Start();
        UpdatePlayback();
    }

    private void UpdatePlayback()
    {
        if (engine?.IsPlaying != true)
        {
            playingSound = null;
            playbackTimer.Stop();
        }
        soundList.UpdatePlayback(playingSound);
        UpdatePlayButton();
    }

    private void UpdatePlayButton()
    {
        playButton.Enabled = engine != null && soundList.SelectedItem is SoundItem;
        playButton.Text = engine?.IsPlaying == true && soundList.SelectedItem is SoundItem selected && playingSound == selected
            ? "■  Stop sound" : "▶  Play";
    }
}
