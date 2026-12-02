using System.Diagnostics;
using System.Text;
using CampertronWeb;

namespace CampertronWebTests
{
    // CI run 461's investigation (D155): a web test whose host made no progress for ten minutes, with no evidence of where. These
    // are the web suite's own evidence of a hang: the fixed points a test and the web UI pass (HangTrace) and watchdogs that bound
    // a test, a host's stop, the transfer's shutdown and Beam's (HangWatch). Evidence is words of this file, numbers and a test
    // method's name only: never a code, key, package, path, setting, cookie, token, exception or value; it is written as soon as a
    // watchdog fires (the test's output and a file of its own), so it needs no teardown to reach the record.

    // a test's own points (the web UI's are WebDiagnosticPoint)
    internal enum HangPoint
    {
        TestStarted,
        HostStarted,
        ReceiverStartAsked,
        ReceiverListening,
        CodeShown,
        PeerSendStarted,
        PeerSendEnded,
        ArrivedTaken,
        PreviewShown,
        ConfirmSubmitted,
        ApplyAsked,
        ApplyAnswered,
        ApplyStage,
        HostStopBegan,
        HostStopEnded,
        HostDisposed,
        TeardownBegan,
        TeardownEnded
    }

    // The points of one test, in their order, each with its time since the trace began (monotonic), a synthetic operation (the
    // managed thread's number, a number and nothing more) and a small number (a step's kind, an apply's stage, a yes or no). Bounded:
    // the last Capacity points are kept. Safe from any thread; a point is never lost to a concurrent one, and recording never waits
    // for anything but this trace's own short lock.
    internal sealed class HangTrace
    {
        internal const int Capacity = 512;
        // the apply's stages as TransferApply.Step names them, each by the part before a colon (the file a stage names is never kept;
        // a fixed list, any other is -1)
        internal static readonly string[] ApplyStages = { "lock", "stale-check", "compare", "backup-folder", "backup-install", "secret-reference", "commit", "verify", "rollback-verify", "release",
            "backup-file", "write", "readback", "secret-create", "secret-permission", "secret-placed", "secret-verify", "cleanup", "rollback" };

        private readonly object _Gate = new object();
        private readonly (long At, int Op, bool Web, int Point, int Detail)[] _Ring = new (long, int, bool, int, int)[Capacity];
        private long _Count;
        private readonly long _Began = Stopwatch.GetTimestamp();
        private readonly Dictionary<WebDiagnosticPoint, HangWatch> _Spans = new();
        private readonly List<Func<IEnumerable<string>>> _Probes = new();

        internal HangTrace(string Test)
        {
            this.Test = Test;
        }

        // the running test's trace (the web suite runs one test at a time): the hosts a test starts report into it
        internal static HangTrace? Active { get; set; }

        internal string Test { get; }
        internal long Count { get { lock (_Gate) { return _Count; } } }

        // the bounds of the web UI's own spans, observed separately (the transfer's shutdown waits for an apply, which is never
        // abandoned; Beam's waits a bounded 10 seconds for an activity's end): evidence only, the host's stop has the last resort
        internal TimeSpan TransferShutdownBound { get; set; } = TimeSpan.FromSeconds(45);
        internal TimeSpan BeamShutdownBound { get; set; } = TimeSpan.FromSeconds(20);
        internal Action<string>? SpanExpired { get; set; }
        // a fault a test injects once at a point of the web UI (the callback throws there, as an unexpected exception would)
        internal WebDiagnosticPoint? ThrowAt { get; set; }

        internal void Mark(HangPoint Point, int Detail = -1) => Add(false, (int)Point, Detail);

        // a point of the web UI (WebHostSettings.Diagnostics): the transfer's and Beam's shutdowns are watched while they run
        internal void Web(WebDiagnosticPoint Point, int Detail)
        {
            Add(true, (int)Point, Detail);
            if (ThrowAt == Point)
            {
                ThrowAt = null;
                throw new InvalidOperationException("a test's injected fault");
            }
            switch (Point)
            {
                case WebDiagnosticPoint.TransferShutdownBegan:
                    Begin(Point, "the transfer's shutdown", TransferShutdownBound);
                    break;
                case WebDiagnosticPoint.TransferShutdownEnded:
                    End(WebDiagnosticPoint.TransferShutdownBegan);
                    break;
                case WebDiagnosticPoint.BeamShutdownBegan:
                    Begin(Point, "Beam's shutdown", BeamShutdownBound);
                    break;
                case WebDiagnosticPoint.BeamShutdownEnded:
                    End(WebDiagnosticPoint.BeamShutdownBegan);
                    break;
            }
        }

        // an apply's stage, by its fixed name (TransferApply.Step); the path it names is never kept
        internal void Stage(string Name) => Mark(HangPoint.ApplyStage, Array.IndexOf(ApplyStages, Name.Split(':')[0]));

        // what a watchdog reads when it fires, besides the points: each probe answers without waiting (WebTransfer.Probe, WebBeam.Probe)
        internal void AddProbe(Func<IEnumerable<string>> Probe)
        {
            lock (_Gate)
            {
                _Probes.Add(Probe);
            }
        }

        internal IReadOnlyList<Func<IEnumerable<string>>> Probes()
        {
            lock (_Gate)
            {
                return _Probes.ToList();
            }
        }

        internal bool Has(WebDiagnosticPoint Point, int Detail = int.MinValue) => Entries().Any(E => E.Web && E.Point == (int)Point && (Detail == int.MinValue || E.Detail == Detail));
        internal bool Has(HangPoint Point) => Entries().Any(E => !E.Web && E.Point == (int)Point);

        // the points' names in their order, the web UI's with "web:", for a test's assertions
        internal IReadOnlyList<string> Names() => Entries().Select(E => E.Web ? "web:" + (WebDiagnosticPoint)E.Point : ((HangPoint)E.Point).ToString()).ToList();

        internal IReadOnlyList<string> Lines() => Entries().Select(E => string.Create(System.Globalization.CultureInfo.InvariantCulture,
            $"+{E.At,9:0.0}ms op{E.Op,-4} {(E.Web ? "web:" + (WebDiagnosticPoint)E.Point : ((HangPoint)E.Point).ToString())} {E.Detail}")).ToList();

        // the spans that began and did not end (a watchdog's own evidence)
        internal IReadOnlyList<string> Open()
        {
            lock (_Gate)
            {
                return _Spans.Keys.Select(K => K.ToString()).ToList();
            }
        }

        // the spans' watches are stopped (the test ended): none is left running
        internal void EndAll()
        {
            List<HangWatch> Left;
            lock (_Gate)
            {
                Left = _Spans.Values.ToList();
                _Spans.Clear();
            }
            foreach (HangWatch Watch in Left)
            {
                Watch.Dispose();
            }
        }

        private void Begin(WebDiagnosticPoint Point, string What, TimeSpan Bound)
        {
            var Watch = new HangWatch(What, Bound, null, this, LastResort: null, Expired: SpanExpired);
            HangWatch? Old;
            lock (_Gate)
            {
                _Spans.Remove(Point, out Old);
                _Spans[Point] = Watch;
            }
            Old?.Dispose();
        }

        private void End(WebDiagnosticPoint Began)
        {
            HangWatch? Watch;
            lock (_Gate)
            {
                _Spans.Remove(Began, out Watch);
            }
            Watch?.Dispose();
        }

        private void Add(bool Web, int Point, int Detail)
        {
            long At = Stopwatch.GetTimestamp();
            int Op = Environment.CurrentManagedThreadId;
            lock (_Gate)
            {
                _Ring[_Count % Capacity] = (At, Op, Web, Point, Detail);
                _Count++;
            }
        }

        private List<(double At, int Op, bool Web, int Point, int Detail)> Entries()
        {
            lock (_Gate)
            {
                long First = Math.Max(0, _Count - Capacity);
                var List = new List<(double, int, bool, int, int)>();
                for (long I = First; I < _Count; I++)
                {
                    var E = _Ring[I % Capacity];
                    List.Add((Stopwatch.GetElapsedTime(_Began, E.At).TotalMilliseconds, E.Op, E.Web, E.Point, E.Detail));
                }
                return List;
            }
        }
    }

    // A watchdog on a thread of its own (a starved thread pool can't delay it): when its bound passes before it is disposed, it
    // writes its evidence at once (the points, its probes' answers, the thread pool's and the process's counts) to the test's
    // output and a file, cancels Cancel (on a thread of the pool, never waiting for its callbacks), and when Grace passes too, gives
    // the last resort its words: by default the process ends (Environment.FailFast) instead of hanging on to the runner's
    // ten-minute backstop. It waits for nothing the work holds: the probes never wait, and the work is never abandoned while the
    // process lives (a test's own task is not left running: the process ends, or the work ends and the test goes on).
    internal sealed class HangWatch : IDisposable
    {
        private readonly string _What;
        private readonly TimeSpan _Bound;
        private readonly TimeSpan? _Grace;
        private readonly HangTrace _Trace;
        private readonly CancellationTokenSource? _Cancel;
        private readonly Action<string>? _LastResort;
        private readonly Action<string>? _Expired;
        private readonly ManualResetEventSlim _Disposed = new ManualResetEventSlim(false);
        private readonly long _Began = Stopwatch.GetTimestamp();
        private readonly Thread _Thread;
        private int _State;

        internal static Action<string> FailFast => Words => Environment.FailFast(Words);

        internal HangWatch(string What, TimeSpan Bound, TimeSpan? Grace, HangTrace Trace, CancellationTokenSource? Cancel = null,
            Action<string>? LastResort = null, Action<string>? Expired = null)
        {
            _What = What;
            _Bound = Bound;
            _Grace = Grace;
            _Trace = Trace;
            _Cancel = Cancel;
            _LastResort = LastResort;
            _Expired = Expired;
            _Thread = new Thread(Run, 256 * 1024) { IsBackground = true, Name = "Campertron hang watch" };
            _Thread.Start();
        }

        internal bool Fired => Volatile.Read(ref _State) >= 1;
        internal string? Evidence { get; private set; }

        public void Dispose()
        {
            _Disposed.Set();
            //the watch's own thread ends with it (a disposed watch never fires): waited for, it holds nothing
            if (Environment.CurrentManagedThreadId != _Thread.ManagedThreadId)
            {
                _Thread.Join();
            }
        }

        private void Run()
        {
            if (_Disposed.Wait(_Bound))
            {
                return;
            }
            //the evidence first: a test that sees the watch fired reads it at once
            Evidence = Capture("expired");
            Volatile.Write(ref _State, 1);
            //a test that makes a watch fire on purpose gives it a sink of its own; every other watch writes to the record
            Sink(Evidence);
            if (_Cancel != null)
            {
                CancellationTokenSource Cancel = _Cancel;
                ThreadPool.UnsafeQueueUserWorkItem(_ => { try { Cancel.Cancel(); } catch (ObjectDisposedException) { } }, null);
            }
            if (_Grace is not TimeSpan Grace || _Disposed.Wait(Grace))
            {
                return;
            }
            Volatile.Write(ref _State, 2);
            string Still = Capture("still blocked after its grace");
            Sink(Still);
            _LastResort?.Invoke("Campertron test watchdog: " + _What + " made no progress within its bound and grace (D155); the evidence is above.");
        }

        // the evidence: fixed words, numbers and the test's method name only
        internal string Capture(string Why)
        {
            var Text = new StringBuilder();
            Text.AppendLine("=== Campertron hang evidence (D155) ===");
            Text.AppendLine("watch: " + _What + "; " + Why + " after " + Stopwatch.GetElapsedTime(_Began).TotalSeconds.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " s (bound " + _Bound.TotalSeconds.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + " s)");
            Text.AppendLine("test: " + _Trace.Test);
            ThreadPool.GetMinThreads(out int MinWorkers, out _);
            Text.AppendLine("thread pool: threads " + ThreadPool.ThreadCount + ", queued " + ThreadPool.PendingWorkItemCount + ", completed " + ThreadPool.CompletedWorkItemCount + ", minimum " + MinWorkers + ", processors " + Environment.ProcessorCount);
            Text.AppendLine("process threads: " + Process.GetCurrentProcess().Threads.Count);
            Text.AppendLine("open spans: " + string.Join(", ", _Trace.Open()));
            foreach (Func<IEnumerable<string>> Probe in _Trace.Probes())
            {
                foreach (string Line in Probe())
                {
                    Text.AppendLine("probe: " + Line);
                }
            }
            Text.AppendLine("points (" + _Trace.Count + " in all, the last " + HangTrace.Capacity + " kept):");
            foreach (string Line in _Trace.Lines())
            {
                Text.AppendLine("  " + Line);
            }
            Text.AppendLine("=== end ===");
            return Text.ToString();
        }

        private void Sink(string Evidence)
        {
            if (_Expired != null)
            {
                _Expired(Evidence);
            }
            else
            {
                Write(Evidence);
            }
        }

        private static int _Files;

        // the test's output (the runner's log) and a file of its own in the evidence folder: CAMPERTRON_HANG_EVIDENCE, else the
        // test's work folder's hang-evidence
        private static void Write(string Evidence)
        {
            try
            {
                TestContext.Progress.WriteLine(Evidence);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                // the file below still holds it
            }
            try
            {
                string Folder = Environment.GetEnvironmentVariable("CAMPERTRON_HANG_EVIDENCE") is { Length: > 0 } Set ? Set : Path.Join(AppContext.BaseDirectory, "hang-evidence");
                Directory.CreateDirectory(Folder);
                string Name = "hang-evidence-" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff", System.Globalization.CultureInfo.InvariantCulture) + "-" + Interlocked.Increment(ref _Files) + ".txt";
                File.WriteAllText(Path.Join(Folder, Name), Evidence);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                // the test's output above still holds it
            }
        }
    }
}
