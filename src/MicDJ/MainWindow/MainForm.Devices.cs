using MicDJ.Audio;
using MicDJ.Core;
using NAudio.CoreAudioApi;

namespace MicDJ;

internal sealed partial class MainForm
{
    private void RefreshDevices()
    {
        var inputs = AudioDeviceCatalog.ListDevices(DataFlow.Capture);
        var outputs = AudioDeviceCatalog.ListDevices(DataFlow.Render);
        FillDeviceSelector(microphoneSelector, inputs, deviceSelections.Microphone, AudioDeviceCatalog.DefaultDevice(DataFlow.Capture));
        FillDeviceSelector(headphonesSelector, outputs, deviceSelections.Headphones, AudioDeviceCatalog.DefaultDevice(DataFlow.Render));
        var cableOut = outputs.FirstOrDefault(x => x.Name.Contains("CABLE Input", StringComparison.OrdinalIgnoreCase));
        var cableIn = inputs.FirstOrDefault(x => x.Name.Contains("CABLE Output", StringComparison.OrdinalIgnoreCase));
        FillDeviceSelector(destinationSelector, new[]
        {
            new DeviceChoice("", "Monitor only — no virtual microphone")
        }.Concat(outputs), deviceSelections.Destination, cableOut?.Id ?? "");
        FillDeviceSelector(virtualInputSelector, inputs, deviceSelections.VirtualInput, cableIn?.Id);
        UpdateMode();
    }
    private bool PreviewOnly => (destinationSelector.SelectedItem as DeviceChoice)?.Id is null or "";
    private void UpdateMode()
    {
        virtualInputSelector.Enabled = engine == null && !PreviewOnly;
    }
    private void UpdateState()
    {
        bool running = engine != null;
        startButton.Enabled = !running && !defaultInputSession.HasPendingRestore;
        stopButton.Enabled = running || defaultInputSession.HasPendingRestore;
        UpdatePlayButton();
        microphoneSelector.Enabled = destinationSelector.Enabled = headphonesSelector.Enabled = refreshButton.Enabled = !running;
        UpdateMode();
    }
    private static string SelectedId(ComboBox combo) => (combo.SelectedItem as DeviceChoice)?.Id
        ?? throw new InvalidOperationException("Select the required audio devices. Connect them and click Refresh devices.");

    private static void FillDeviceSelector(ComboBox combo, IEnumerable<DeviceChoice> items, string? saved, string? preferred)
    {
        string? old = (combo.SelectedItem as DeviceChoice)?.Id;
        combo.Items.Clear();
        combo.Items.AddRange(items.Cast<object>().ToArray());
        var selected = combo.Items.Cast<DeviceChoice>().FirstOrDefault(x => x.Id == saved)
            ?? combo.Items.Cast<DeviceChoice>().FirstOrDefault(x => x.Id == old)
            ?? combo.Items.Cast<DeviceChoice>().FirstOrDefault(x => x.Id == preferred);
        combo.SelectedItem = selected;
        if (combo.SelectedIndex < 0 && combo.Items.Count > 0) combo.SelectedIndex = 0;
    }
}
