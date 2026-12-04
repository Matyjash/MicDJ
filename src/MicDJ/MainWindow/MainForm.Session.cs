using MicDJ.Audio;

namespace MicDJ;

internal sealed partial class MainForm
{
    private void StartMix()
    {
        try
        {
            string mic = SelectedId(microphoneSelector);
            string phones = SelectedId(headphonesSelector);
            string? output = PreviewOnly ? null : SelectedId(destinationSelector);
            string? input = PreviewOnly ? null : SelectedId(virtualInputSelector);
            if (input == mic) throw new InvalidOperationException("The physical microphone and virtual input must be different devices.");
            if (output == phones) throw new InvalidOperationException("Monitoring must use a different device from the mix output.");
            defaultInputSession.Restore();
            engine = new AudioEngine();
            var currentEngine = engine;
            engine.Failed += message => QueueEngineFailure(currentEngine, message);
            engine.Start(mic, output, phones, micToggle.Checked, monitorMicrophoneToggle.Checked, monitorSoundsToggle.Checked);
            engine.SoundVolume = volumeControl.Value / VolumePercentScale;
            if (input != null) defaultInputSession.Begin(input);
            statusLabel.Text = PreviewOnly ? "● Running · test mode" : "● Running · mix as Windows input";
            RegisterHotKeys();
        }
        catch (Exception ex)
        {
            StopMix();
            ShowError(ex.Message);
        }
        UpdateState();
    }

    private bool StopMix()
    {
        hotKeys.Clear();
        List<string> errors = [];
        // Restore first, even if subsequently disposing an unplugged endpoint fails.
        CollectStopError(defaultInputSession.Restore, errors);
        CollectStopError(() => engine?.Dispose(), errors);
        engine = null;
        UpdatePlayback();
        statusLabel.Text = errors.Count == 0 ? "Stopped · previous input preserved" : "Click Stop again to retry";
        UpdateState();
        if (errors.Count > 0) ShowError(string.Join(Environment.NewLine, errors));
        return !defaultInputSession.HasPendingRestore;
    }

    private void QueueEngineFailure(AudioEngine failedEngine, string message)
    {
        if (IsDisposed || !IsHandleCreated || closing) return;

        BeginInvoke((Action)(() =>
        {
            if (engine != failedEngine) return;
            StopMix();
            ShowError(message);
        }));
    }

    private static void CollectStopError(Action action, List<string> errors)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            errors.Add(ex.Message);
        }
    }
}
