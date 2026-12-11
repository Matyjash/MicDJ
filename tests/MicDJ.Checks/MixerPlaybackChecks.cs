using MicDJ;
using MicDJ.Audio;
using MicDJ.Core;
using System.Diagnostics;
using System.Runtime.ExceptionServices;

internal static class MixerPlaybackChecks
{
    public static void Run(string directory)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            using var context = new WindowsFormsSynchronizationContext();
            SynchronizationContext.SetSynchronizationContext(context);
            try
            {
                Task check = ExerciseAsync(directory);
                var timeout = Stopwatch.StartNew();
                while (!check.IsCompleted)
                {
                    if (timeout.Elapsed > TimeSpan.FromSeconds(20)) throw new TimeoutException("Playback integration check timed out.");
                    Application.DoEvents();
                    Thread.Sleep(1);
                }
                check.GetAwaiter().GetResult();
            }
            catch (Exception ex) { failure = ex; }
            finally { SynchronizationContext.SetSynchronizationContext(null); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (failure != null) ExceptionDispatchInfo.Capture(failure).Throw();
    }

    private static async Task ExerciseAsync(string directory)
    {
        var inputs = new Inputs();
        var endpoints = new List<Endpoint>();
        string journal = Path.Combine(directory, "mixer-session.json");
        using var session = new MixerSession(new DefaultInputSession(inputs, journal), () =>
        {
            var endpoint = new Endpoint();
            endpoints.Add(endpoint);
            return endpoint;
        });
        var settings = new MixerSettings("mic", "output", "phones", "cable", true, false, true, .5f);
        session.Start(settings);
        Require(inputs.Current.All(id => id == "cable") && File.Exists(journal), "Start did not switch and journal inputs");

        string clipPath = Path.Combine(AppContext.BaseDirectory, "Assets", "chime.wav");
        var sound = new SoundItem(clipPath, true);
        int ownerThread = Environment.CurrentManagedThreadId;
        int decoderThread = ownerThread;
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        bool delay = true;
        using var playback = new SoundPlaybackController(session, (path, token) =>
        {
            decoderThread = Environment.CurrentManagedThreadId;
            if (delay)
            {
                entered.Set();
                if (!release.Wait(TimeSpan.FromSeconds(10))) throw new TimeoutException("Decoder was not released.");
            }
            return WaveSoundLoader.Load(path, token);
        });

        Task oldLoad = playback.PlayAsync(sound);
        Require(await Task.Run(() => entered.Wait(TimeSpan.FromSeconds(5))), "Decoder did not start");
        Require(playback.LoadingSound == sound && !oldLoad.IsCompleted, "Loading state is missing");
        delay = false;
        await playback.PlayAsync(sound);
        int playCount = endpoints[^1].PlayCount;
        release.Set();
        await oldLoad;
        Require(playCount == 1 && endpoints[^1].PlayCount == 1, "Obsolete load replaced the newest playback");
        Require(decoderThread != ownerThread, "WAV decoding ran on the owner thread");
        Require(endpoints[^1].Samples.SequenceEqual(WaveSoundLoader.Load(clipPath)), "Decoded WAV samples changed");
        await playback.ToggleAsync(sound);
        Require(!session.IsPlaying && playback.PlayingSound == null, "Toggle did not stop playback");

        entered.Reset();
        release.Reset();
        delay = true;
        Task stoppedLoad = playback.PlayAsync(sound);
        Require(await Task.Run(() => entered.Wait(TimeSpan.FromSeconds(5))), "Pending decoder did not start");
        var oldEndpoint = endpoints[^1];
        MixerFailure? staleFailure = null;
        session.Failed += failure => staleFailure = failure;
        oldEndpoint.Fail("Disconnected");
        Require(session.Stop().Count == 0, "Stop failed");
        Require(oldEndpoint.Disposed && !File.Exists(journal) && inputs.Current.All(id => id == "mic"), "Stop did not release and restore");
        session.Start(settings);
        Require(staleFailure != null && !session.IsCurrent(staleFailure), "Old failure applies to new session");
        release.Set();
        await stoppedLoad;
        Require(endpoints[^1].PlayCount == 0, "Stopped load played after session restart");

        delay = false;
        try
        {
            await playback.PlayAsync(new SoundItem(Path.Combine(directory, "missing.wav")));
            throw new Exception("Missing file was not reported");
        }
        catch (FileNotFoundException) { }
        Require(playback.LoadingSound == null, "Failed load left pending state");
        await playback.PlayAsync(sound);
        Require(session.IsPlaying, "Playback did not recover after a load error");

        entered.Reset();
        release.Reset();
        delay = true;
        Task removalLoad = playback.PlayAsync(sound);
        Require(await Task.Run(() => entered.Wait(TimeSpan.FromSeconds(5))), "Removal decoder did not start");
        Task removal = playback.RemoveAsync(sound, () => { });
        await playback.PlayAsync(sound);
        Require(!removal.IsCompleted, "Removal did not wait for decoder release");
        release.Set();
        await Task.WhenAll(removalLoad, removal);

        inputs.FailRestore = true;
        Require(session.Stop().Count > 0 && session.HasPendingRestore && endpoints[^1].Disposed,
            "Failed restoration did not retain recovery or release audio");
        inputs.FailRestore = false;
        Require(session.Stop().Count == 0 && !session.HasPendingRestore, "Restoration retry failed");

        session.Start(settings);
        entered.Reset();
        release.Reset();
        Task closingLoad = playback.PlayAsync(sound);
        Require(await Task.Run(() => entered.Wait(TimeSpan.FromSeconds(5))), "Closing decoder did not start");
        playback.Dispose();
        session.Stop();
        int playsBeforeClose = endpoints[^1].PlayCount;
        release.Set();
        await closingLoad;
        Require(endpoints[^1].PlayCount == playsBeforeClose, "Disposed playback accepted a late decoder result");

        string libraryPath = Path.Combine(directory, "library");
        var library = new SoundLibrary(new SoundLibraryStore(libraryPath));
        try
        {
            library.Load();
            var imported = await library.ImportAsync(clipPath, CancellationToken.None);
            Require(library.Items.Count == 2 && library.Find(imported.Id) == imported && File.Exists(imported.Path),
                "Imported sound did not update independent library state");
            library.Remove(imported);
            Require(library.Items.Count == 1 && !File.Exists(imported.Path), "Removal did not update library and disk");
            using var canceled = new CancellationTokenSource();
            canceled.Cancel();
            try
            {
                await library.ImportAsync(clipPath, canceled.Token);
                throw new Exception("Canceled import succeeded");
            }
            catch (OperationCanceledException) { }
            Require(library.Items.Count == 1 && !Directory.EnumerateFiles(libraryPath).Any(), "Canceled import changed library");
        }
        finally
        {
            foreach (string file in Directory.EnumerateFiles(libraryPath)) File.Delete(file);
            Directory.Delete(libraryPath);
        }

        var failedEndpoint = new Endpoint { FailStart = true };
        using var failedSession = new MixerSession(new DefaultInputSession(inputs, journal), () => failedEndpoint);
        try { failedSession.Start(settings); throw new Exception("Expected startup failure"); }
        catch (InvalidOperationException) { }
        Require(!failedSession.IsRunning && failedEndpoint.Disposed, "Startup failure leaked an engine");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    private sealed class Inputs : IDefaultInputs
    {
        public string[] Current = ["mic", "mic", "mic"];
        public bool FailRestore;
        public string Get(int role) => Current[role];
        public void Set(string id, int role)
        {
            if (FailRestore && id == "mic") throw new InvalidOperationException("Endpoint unavailable");
            Current[role] = id;
        }
    }

    private sealed class Endpoint : IAudioEngine
    {
        public event Action<string>? Failed;
        public bool MicrophoneEnabled { private get; set; }
        public bool MonitorMicrophone { private get; set; }
        public bool MonitorSounds { private get; set; }
        public float SoundVolume { private get; set; }
        public bool IsPlaying { get; private set; }
        public bool Disposed;
        public bool FailStart;
        public int PlayCount;
        public float[] Samples = [];
        public void Start(string mic, string? output, string phones, bool micEnabled, bool monitorMic, bool monitorSounds)
        {
            if (FailStart) throw new InvalidOperationException("Cannot open endpoint");
        }
        public void Play(float[] samples) { Samples = samples; PlayCount++; IsPlaying = true; }
        public void StopSound() => IsPlaying = false;
        public void Fail(string message) => Failed?.Invoke(message);
        public void Dispose() { Disposed = true; IsPlaying = false; }
    }
}
