using MicDJ.Audio;

namespace MicDJ;

internal sealed partial class MainForm
{
    private void StartMix()
    {
        try
        {
            session.Start(new MixerSettings(
                SelectedId(microphoneSelector),
                PreviewOnly ? null : SelectedId(destinationSelector),
                SelectedId(headphonesSelector),
                PreviewOnly ? null : SelectedId(virtualInputSelector),
                micToggle.Checked, monitorMicrophoneToggle.Checked, monitorSoundsToggle.Checked,
                volumeControl.Value / VolumePercentScale));
            statusLabel.Text = PreviewOnly ? "● Running · test mode" : "● Running · mix as Windows input";
            RegisterHotKeys();
        }
        catch (Exception ex)
        {
            hotKeys.Clear();
            statusLabel.Text = session.HasPendingRestore ? "Click Stop again to retry" : "Could not start mixer";
            ShowError(ex.Message);
        }
        UpdateState();
    }

    private bool StopMix()
    {
        hotKeys.Clear();
        var errors = session.Stop();
        UpdatePlayback();
        statusLabel.Text = errors.Count == 0 ? "Stopped · previous input preserved" : "Click Stop again to retry";
        UpdateState();
        if (errors.Count > 0) ShowError(string.Join(Environment.NewLine, errors.Select(error => error.Message)));
        return !session.HasPendingRestore;
    }

    private async void MixerFailed(MixerFailure failure)
    {
        try
        {
            await HandleMixerFailureAsync(failure);
        }
        catch (OperationCanceledException) when (lifetime.IsCancellationRequested) { }
        catch (InvalidOperationException) when (IsDisposed || Disposing || closing) { }
    }

    private async Task HandleMixerFailureAsync(MixerFailure failure)
    {
        if (IsDisposed || !IsHandleCreated || closing) return;
        await InvokeAsync(() =>
        {
            if (closing || !session.IsCurrent(failure)) return;
            StopMix();
            ShowError(failure.Message);
        }, lifetime.Token);
    }
}
