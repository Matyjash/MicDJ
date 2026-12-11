using MicDJ.Audio;

namespace MicDJ;

// Commands and async continuations share the UI thread; decoding alone runs in the background.
internal sealed class SoundPlaybackController : IDisposable
{
    private readonly MixerSession session;
    private readonly Func<string, CancellationToken, float[]> loadSound;
    private CancellationTokenSource? pendingLoad;
    private readonly Dictionary<CancellationTokenSource, (SoundItem Sound, TaskCompletionSource Completion)> loads = [];
    private readonly HashSet<SoundItem> removingSounds = [];
    private bool disposed;

    public event Action? Changed;
    public SoundItem? PlayingSound { get; private set; }
    public SoundItem? LoadingSound { get; private set; }

    public SoundPlaybackController(MixerSession session, Func<string, CancellationToken, float[]> loadSound)
    {
        this.session = session;
        this.loadSound = loadSound;
        session.StateChanged += SessionChanged;
    }

    public Task ToggleAsync(SoundItem sound)
    {
        if (LoadingSound == sound || (PlayingSound == sound && session.IsPlaying))
        {
            Stop();
            return Task.CompletedTask;
        }
        return PlayAsync(sound);
    }

    public async Task PlayAsync(SoundItem sound)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        if (!session.IsRunning || removingSounds.Contains(sound)) return;
        CancelLoad();
        using var request = new CancellationTokenSource();
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        loads.Add(request, (sound, completion));
        pendingLoad = request;
        LoadingSound = sound;
        long generation = session.Generation;
        Changed?.Invoke();
        try
        {
            float[] samples = await Task.Run(() => loadSound(sound.Path, request.Token), request.Token);
            if (request.IsCancellationRequested || disposed || pendingLoad != request) return;
            if (session.Play(samples, generation)) PlayingSound = sound;
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { }
        // An obsolete request must not surface a late decoder error over the current sound.
        catch (Exception) when (request.IsCancellationRequested) { }
        finally
        {
            loads.Remove(request);
            completion.SetResult();
            if (pendingLoad == request)
            {
                pendingLoad = null;
                LoadingSound = null;
                Changed?.Invoke();
            }
        }
    }

    public void Refresh()
    {
        if (!session.IsPlaying) PlayingSound = null;
    }

    public void Stop()
    {
        CancelLoad();
        session.StopSound();
        PlayingSound = null;
        Changed?.Invoke();
    }

    public async Task RemoveAsync(SoundItem sound, Action remove)
    {
        if (!removingSounds.Add(sound)) return;
        try
        {
            var matchingLoads = loads.Where(pair => pair.Value.Sound == sound).ToArray();
            if (LoadingSound == sound || PlayingSound == sound) Stop();
            foreach (var request in matchingLoads) request.Key.Cancel();
            await Task.WhenAll(matchingLoads.Select(request => request.Value.Completion.Task));
            if (!disposed) remove();
        }
        finally
        {
            removingSounds.Remove(sound);
        }
    }

    private void SessionChanged()
    {
        if (!session.IsRunning) Stop();
    }

    private void CancelLoad()
    {
        pendingLoad?.Cancel();
        pendingLoad = null;
        LoadingSound = null;
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        session.StateChanged -= SessionChanged;
        CancelLoad();
        Changed = null;
    }
}
