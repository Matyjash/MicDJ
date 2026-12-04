using MicDJ.Core;

namespace MicDJ;

internal sealed partial class MainForm
{
    private void LoadKeyMappings()
    {
        var loaded = KeyMappings.Load(KeyMappingsPath);
        var available = soundList.Items.Cast<SoundItem>().Select(item => item.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (string id in loaded.Bindings.Keys.Where(id => !available.Contains(id)).ToArray()) loaded.Remove(id);
        keyMappings = loaded;
        soundList.Invalidate();
    }

    private void OpenKeyMappings()
    {
        hotKeys.Clear();
        try
        {
            using var dialog = new KeyMappingsForm(soundList.Items.Cast<SoundItem>().Select(item => new SoundChoice(item.Id, item.ToString())).ToArray(), keyMappings, KeyMappingsPath);
            if (dialog.ShowDialog(this) == DialogResult.OK) Guard(LoadKeyMappings);
        }
        finally { RegisterHotKeys(); }
    }

    private void RegisterHotKeys()
    {
        if (engine == null) return;
        var failures = hotKeys.Register(keyMappings);
        if (failures.Count > 0)
            ShowError("Some global shortcuts could not be activated. Choose different combinations in Key mappings.\n\n" + string.Join(Environment.NewLine, failures));
    }

    private bool ContainsOpenDropdown() => microphoneSelector.DroppedDown || destinationSelector.DroppedDown || virtualInputSelector.DroppedDown || headphonesSelector.DroppedDown;
}
