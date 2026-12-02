using System.Net;
using System.Net.Sockets;
using System.Reflection;
using CampertronWeb;

namespace CampertronWebTests
{
    // The hang evidence's own rules (CI run 461's investigation, D155): a watch fires within its bound and writes its evidence even
    // when what it watches holds a lock or a cancellation callback blocks; a disposed watch never fires and leaves no thread; the
    // probes answer at once while their locks are held; a test's lifetime and its teardown are each bounded; a web host's stop is
    // waited for to its end, never abandoned. Every watch here fires on purpose into a sink of its own: no file, no last resort.
    [NonParallelizable]
    public class HangWatchTests
    {
        private static readonly TimeSpan Long = TimeSpan.FromSeconds(30);

        [Test]
        public void AWatch_PastItsBound_WritesItsEvidence_CancelsWithoutWaiting_AndGivesTheLastResortItsWords()
        {
            var Trace = new HangTrace("a self-test");
            Trace.Mark(HangPoint.TestStarted);
            Trace.Web(WebDiagnosticPoint.StepTaken, (int)WebTransferStepKind.Apply);
            var Evidence = new List<string>();
            var Words = new List<string>();
            using var Cancel = new CancellationTokenSource();
            using var CallbackHeld = new ManualResetEventSlim(false);
            //a cancellation callback that blocks: the watch never waits for it
            Cancel.Token.Register(() => CallbackHeld.Wait(Long));
            try
            {
                using var Watch = new HangWatch("a self-test", TimeSpan.FromMilliseconds(200), TimeSpan.FromMilliseconds(300), Trace, Cancel,
                    LastResort: W => { lock (Words) { Words.Add(W); } }, Expired: E => { lock (Evidence) { Evidence.Add(E); } });
                Assert.That(SpinWait.SpinUntil(() => { lock (Words) { return Words.Count == 1; } }, Long), Is.True, "the last resort after the grace, though a callback blocks");
                Assert.That(Watch.Fired, Is.True);
                Assert.That(Cancel.IsCancellationRequested, Is.True, "cancelled at the bound");
            }
            finally
            {
                CallbackHeld.Set();
            }
            lock (Evidence)
            {
                Assert.That(Evidence, Has.Count.EqualTo(2));
                Assert.That(Evidence[0], Does.Contain("watch: a self-test; expired").And.Contain("test: a self-test").And.Contain("TestStarted -1")
                    .And.Contain("web:StepTaken " + (int)WebTransferStepKind.Apply).And.Contain("thread pool: threads"));
                Assert.That(Evidence[1], Does.Contain("watch: a self-test; still blocked after its grace"));
            }
            Assert.That(Words[0], Does.StartWith("Campertron test watchdog: a self-test made no progress within its bound and grace (D155)"));
        }

        [Test]
        public void AWatch_DisposedWithinItsBound_NeverFires_AndItsThreadHasEnded()
        {
            var Trace = new HangTrace("a self-test");
            var Evidence = new List<string>();
            var Words = new List<string>();
            var Watch = new HangWatch("a self-test", TimeSpan.FromMilliseconds(300), TimeSpan.FromMilliseconds(100), Trace,
                LastResort: W => { lock (Words) { Words.Add(W); } }, Expired: E => { lock (Evidence) { Evidence.Add(E); } });
            //Dispose returns once the watch's own thread has ended: nothing fires after it
            Watch.Dispose();
            Assert.That(Watch.Fired, Is.False);
            Assert.That(Evidence, Is.Empty);
            Assert.That(Words, Is.Empty);
        }

        [Test]
        public async Task TheProbes_AnswerAtOnce_WhileTheirLocksAreHeld_AndSoDoesAWatchsEvidence()
        {
            await using WebTestHost Host = await WebTestHost.Start(WebYaml: "passwordProtection: false\n");
            object TransferLock = typeof(WebTransfer).GetField("_Lock", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(Host.Service<WebTransfer>())!;
            object BeamLock = typeof(WebBeam).GetField("_Lock", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(Host.Service<WebBeam>())!;
            using var Holding = new ManualResetEventSlim(false);
            using var Release = new ManualResetEventSlim(false);
            var Holder = new Thread(() =>
            {
                lock (TransferLock)
                {
                    lock (BeamLock)
                    {
                        Holding.Set();
                        Release.Wait(Long);
                    }
                }
            });
            Holder.Start();
            try
            {
                Assert.That(Holding.Wait(Long), Is.True);
                Task<List<string>> Probing = Task.Run(() => Host.Probe().ToList());
                Assert.That(Probing.Wait(TimeSpan.FromSeconds(2)), Is.True, "the probes never wait for a held lock");
                Assert.That(Probing.Result, Has.Some.EndsWith("the transfer's lock is held").And.Some.EndsWith("Beam's lock is held"));
                var Evidence = new List<string>();
                using var Watch = new HangWatch("a self-test", TimeSpan.FromMilliseconds(100), null, Host.Trace, Expired: E => { lock (Evidence) { Evidence.Add(E); } });
                Assert.That(SpinWait.SpinUntil(() => { lock (Evidence) { return Evidence.Count == 1; } }, TimeSpan.FromSeconds(5)), Is.True, "a watch's capture never waits for the locks either");
                Assert.That(Evidence[0], Does.Contain("the transfer's lock is held").And.Contain("Beam's lock is held"));
            }
            finally
            {
                Release.Set();
                Holder.Join();
            }
            Assert.That(Host.Probe(), Has.Some.EndsWith("transfer step none").And.Some.Contains("activity none"), "the locks given back, the probes read again");
        }

        [Test]
        public void ATestsLifetime_AndItsTeardown_AreEachBounded()
        {
            var Evidence = new List<string>();
            var Words = new List<string>();
            HangTrace? Before = HangTrace.Active;
            try
            {
                var Scope = new HangScope(W => { lock (Words) { Words.Add(W); } }, TimeSpan.FromMilliseconds(200), TimeSpan.FromMilliseconds(200), TimeSpan.FromMilliseconds(200),
                    E => { lock (Evidence) { Evidence.Add(E); } });
                Assert.That(HangTrace.Active, Is.SameAs(Scope.Trace), "the hosts a test starts report into its trace");
                Assert.That(SpinWait.SpinUntil(() => { lock (Words) { return Words.Count == 1; } }, Long), Is.True, "the test's own bound and grace");
                Scope.TearDown(() => Assert.That(SpinWait.SpinUntil(() => Scope.TeardownWatch!.Fired, Long), Is.True, "a teardown that does not end is reported"));
                Assert.That(HangTrace.Active, Is.Null, "nothing of the test left active");
                Assert.That(Scope.Trace.Names(), Is.EqualTo(new[] { "TestStarted", "TeardownBegan", "TeardownEnded" }));
            }
            finally
            {
                HangTrace.Active = Before;
            }
            lock (Evidence)
            {
                Assert.That(Evidence, Has.Some.Contains("watch: the test; expired").And.Some.Contains("watch: the test; still blocked after its grace")
                    .And.Some.Contains("watch: the test's teardown; expired"));
            }
        }

        [Test]
        public async Task AWebHostsStop_IsWaitedForToItsEnd_NeverAbandoned()
        {
            WebTestHost Host = await WebTestHost.Start(WebYaml: "passwordProtection: false\n");
            int Port = Host.Port;
            bool Stopped = false;
            using var Entered = new ManualResetEventSlim(false);
            using var Gate = new ManualResetEventSlim(false);
            //registered after the web UI's own, so it runs first: the stop is held here until the test lets it go
            Host.App.Lifetime.ApplicationStopping.Register(() => { Entered.Set(); Gate.Wait(Long); });
            Host.App.Lifetime.ApplicationStopped.Register(() => Stopped = true);
            Task Disposing = Task.Run(async () => await Host.DisposeAsync());
            Assert.That(Entered.Wait(Long), Is.True, "the stop began");
            //while the stop is held, a dispose that waits for it can't have returned: a second's look, then the stop goes on
            bool ReturnedWhileHeld = await Task.WhenAny(Disposing, Task.Delay(TimeSpan.FromSeconds(1))) == Disposing;
            Gate.Set();
            await Disposing.WaitAsync(Long);
            Assert.That(ReturnedWhileHeld, Is.False, "the dispose waits for the stop it began, never abandons it");
            Assert.That(Stopped, Is.True, "the stop ended before the dispose returned");
            Assert.That(Host.StopWatch!.Fired, Is.False);
            IReadOnlyList<string> Names = Host.Trace.Names();
            Assert.That(new[] { "HostStopBegan", "web:HostStoppingBegan", "web:HostStoppingEnded", "HostStopEnded", "HostDisposed" }.Select(N => Names.ToList().IndexOf(N)),
                Is.Ordered.And.All.GreaterThanOrEqualTo(0), string.Join(" | ", Names));
            using var Late = new TcpClient();
            Assert.That(async () => await Late.ConnectAsync(IPAddress.Loopback, Port).WaitAsync(Long), Throws.InstanceOf<SocketException>(), "nothing listens after the stop");
            await Host.DisposeAsync();
            Assert.That(Host.Trace.Names().Count(N => N == "HostStopBegan"), Is.EqualTo(1), "a second dispose does nothing");
        }
    }
}
