using System.Net;
using System.Net.Sockets;
using CampertronLibrary.function.Transfer.Apply;
using CampertronWeb;
using CampertronWeb.Pages;
using static CampertronWebTests.TransferPageTests;
using SystemHost = CampertronWebTests.SystemPageTests.SystemHost;

namespace CampertronWebTests
{
    // CI run 461's investigation (D155): web mode's stop at every point of a receive and its apply, in a deterministic order (gates,
    // never a sleep), with the web UI's own points (WebDiagnostics) as the evidence of what holds what: each transfer step taken is
    // given back, Beam's activity ends and closes its port, an apply in its critical stage is waited for to its end (never
    // abandoned), and the stop ends within its bound. Also the hang evidence's own rule: words and numbers only.
    public partial class BeamPageTests
    {
        public enum StopPoint
        {
            Listening,
            DeliveredNotTaken,
            ArrivedInTheChoices,
            Previewed,
            Applied
        }

        [Test]
        public async Task WebModesStop_AtEachPointOfAReceiveAndItsApply_EndsInTime_AndGivesEveryStepBack([Values] StopPoint At)
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            string Peer = PeerFolder(false);
            try
            {
                int Port = FreePort();
                string Code = CodeOf(await Listen(Owner, Port));
                if (At != StopPoint.Listening)
                {
                    Assert.That((await PeerSend(Peer, Port, Code)).Delivered, Is.True);
                    Assert.That(await Until(() => S.Host.Trace.Has(WebDiagnosticPoint.BeamActivityEnded)), Is.True, "the end recorded by the flow's own completion");
                }
                if (At >= StopPoint.ArrivedInTheChoices)
                {
                    WebPage Arrived = await Settled(Owner, S);
                    if (At >= StopPoint.Previewed)
                    {
                        WebPage Preview = await Act(Owner, "select", Checked(Arrived, "select").Append(("action", "show")).ToArray());
                        if (At == StopPoint.Applied)
                        {
                            WebPage Applied = await Act(Owner, "apply", ("confirm", TransferModel.ConfirmValue));
                            Assert.That(Said(Applied, "result"), Is.EqualTo("Info: " + TransferImportWording.Applied), Preview.Body);
                        }
                    }
                }
                WebBeamProbe Before = S.Host.Service<WebBeam>().Probe();
                Assert.That(Before.LockFree, Is.True);
                Assert.That(Before.Kind, Is.EqualTo(At == StopPoint.Listening ? WebBeamKind.Receive : null), "a receiver only while it listens");
                Assert.That(Before.EndsUntaken, Is.EqualTo(At == StopPoint.DeliveredNotTaken ? 1 : 0), "an end its page never took");

                await Task.Run(() => S.Host.App.StopAsync()).WaitAsync(Long);

                IReadOnlyList<string> Names = S.Host.Trace.Names();
                Assert.That(Names, Does.Contain("web:HostStoppingEnded"), string.Join(" | ", Names));
                Assert.That(new[] { "web:HostStoppingBegan", "web:BeamShutdownBegan", "web:BeamShutdownEnded", "web:TransferShutdownBegan", "web:TransferShutdownEnded", "web:HostStoppingEnded" }
                    .Select(N => Names.ToList().IndexOf(N)), Is.Ordered.And.All.GreaterThanOrEqualTo(0), "Beam stops before the transfer's shutdown waits: " + string.Join(" | ", Names));
                AssertEveryStepGivenBack(S.Host.Trace);
                if (At == StopPoint.Listening)
                {
                    Assert.That(S.Host.Trace.Has(WebDiagnosticPoint.BeamFlowDisposed, (int)WebBeamKind.Receive), Is.True, "the listener disposed by the stop");
                }
                WebTransferProbe After = S.Host.Service<WebTransfer>().Probe();
                Assert.That((After.LockFree, After.Held, After.ShuttingDown), Is.EqualTo((true, (WebTransferStepKind?)null, true)), "no step held");
                WebBeamProbe BeamAfter = S.Host.Service<WebBeam>().Probe();
                Assert.That((BeamAfter.Kind, BeamAfter.EndsUntaken, BeamAfter.ShuttingDown), Is.EqualTo(((WebBeamKind?)null, 0, true)), "no activity, nothing kept");
                Assert.That(Free(Port), Is.True, "the port closed");
                if (At == StopPoint.Applied)
                {
                    Assert.That(File.ReadAllText(S.In("Beamed.yaml")), Is.EqualTo(PeerSearch));
                }
            }
            finally
            {
                Directory.Delete(Peer, true);
            }
        }

        // an apply in its critical stage (past the lock, at its commit) holds web mode's stop to its end: the transfer's shutdown and
        // the host's stop are each watched apart, their watches write the evidence while the apply runs, and the apply is never
        // abandoned; given its gate back, it ends applied, and so does the stop
        [Test]
        public async Task WebModesStop_DuringAnApplysCriticalStage_WaitsForIt_AndItsWatchesWriteTheEvidence()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            string Peer = PeerFolder(false);
            using var Held = new ManualResetEventSlim(false);
            using var Reached = new ManualResetEventSlim(false);
            try
            {
                int Port = FreePort();
                string Code = CodeOf(await Listen(Owner, Port));
                Assert.That((await PeerSend(Peer, Port, Code)).Delivered, Is.True);
                WebPage Arrived = await Settled(Owner, S);
                WebPage Preview = await Act(Owner, "select", Checked(Arrived, "select").Append(("action", "show")).ToArray());
                TransferApply.Step = (Name, Path_) =>
                {
                    S.Host.Trace.Stage(Name);
                    if (Name == "commit")
                    {
                        Reached.Set();
                        Held.Wait(Long);
                    }
                };
                var Spans = new List<string>();
                S.Host.Trace.TransferShutdownBound = TimeSpan.FromMilliseconds(500);
                S.Host.Trace.SpanExpired = Evidence => { lock (Spans) { Spans.Add(Evidence); } };
                var LastResort = new List<string>();
                S.Host.StopBound = TimeSpan.FromSeconds(1);
                S.Host.StopLastResort = Words => { lock (LastResort) { LastResort.Add(Words); } };
                S.Host.StopEvidence = Evidence => { lock (Spans) { Spans.Add(Evidence); } };
                string? AfterStop = null;
                S.Host.App.Lifetime.ApplicationStopped.Register(() => AfterStop = File.ReadAllText(S.In("Beamed.yaml")));

                var Request = new HttpRequestMessage(HttpMethod.Post, Address + "?handler=apply")
                {
                    Content = new FormUrlEncodedContent(new[] { KeyValuePair.Create("state", StateOf(Preview, "apply")), KeyValuePair.Create("confirm", TransferModel.ConfirmValue), KeyValuePair.Create("__RequestVerificationToken", Owner.Token!) })
                };
                Task<HttpResponseMessage> Applying = Owner.SendCancellable(Request, CancellationToken.None);
                Assert.That(Reached.Wait(Long), Is.True, "the apply is in its critical stage");
                Assert.That(S.Host.Service<WebTransfer>().Probe().Held, Is.EqualTo(WebTransferStepKind.Apply));

                Task Stopping = Task.Run(async () => await S.DisposeAsync());
                Assert.That(await Until(() => S.Host.StopWatch?.Fired == true), Is.True, "the host's stop watch fired while the apply runs");
                Assert.That(await Until(() => { lock (Spans) { return Spans.Any(E => E.Contains("watch: the transfer's shutdown; expired", StringComparison.Ordinal)); } }), Is.True, "the transfer's shutdown watch fired");
                Assert.That(Stopping.IsCompleted, Is.False, "the stop waits for the apply, never abandoning it");
                string Evidence = S.Host.StopWatch!.Evidence!;
                Assert.That(Evidence, Does.Contain("watch: a web host's stop; expired").And.Contain("transfer step Apply, shutting down")
                    .And.Contain("open spans: TransferShutdownBegan").And.Contain("web:ApplyBegan").And.Contain("web:TransferShutdownBegan " + (int)WebTransferStepKind.Apply)
                    .And.Contain("ApplyStage " + Array.IndexOf(HangTrace.ApplyStages, "commit")).And.Not.Contain("web:ApplyEnded"));
                Assert.That(LastResort, Is.Empty, "no last resort within the grace");

                Held.Set();
                await Stopping.WaitAsync(Long);
                IReadOnlyList<string> Names = S.Host.Trace.Names();
                Assert.That(new[] { "web:ApplyEnded", "web:StepReleased", "web:TransferShutdownEnded", "web:HostStoppingEnded" }.Select(N => Names.ToList().LastIndexOf(N)),
                    Is.Ordered.And.All.GreaterThanOrEqualTo(0), string.Join(" | ", Names));
                AssertEveryStepGivenBack(S.Host.Trace);
                Assert.That(AfterStop, Is.EqualTo(PeerSearch), "applied, never abandoned");
                try
                {
                    (await Applying).Dispose();
                }
                catch (HttpRequestException)
                {
                    // the server stopped after the apply ended: its answer may be cut off
                }
            }
            finally
            {
                Held.Set();
                Directory.Delete(Peer, true);
            }
        }

        // an apply that fails with an exception nobody expected (injected where the apply begins) answers in the page's words and
        // gives its step back: the next step is not refused as busy, and web mode's stop does not wait for it
        [Test]
        public async Task AnApplyThatFailsUnexpectedly_GivesItsStepBack_AndNothingWaitsForIt()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            string Peer = PeerFolder(false);
            try
            {
                int Port = FreePort();
                string Code = CodeOf(await Listen(Owner, Port));
                Assert.That((await PeerSend(Peer, Port, Code)).Delivered, Is.True);
                WebPage Arrived = await Settled(Owner, S);
                await Act(Owner, "select", Checked(Arrived, "select").Append(("action", "show")).ToArray());
                S.Host.Trace.ThrowAt = WebDiagnosticPoint.ApplyBegan;
                WebPage Failed = await Act(Owner, "apply", ("confirm", TransferModel.ConfirmValue));
                Assert.That(Said(Failed, "result"), Does.Contain(WebTransferWording.Unexpected(nameof(InvalidOperationException))), Failed.Body);
                Assert.That(S.Host.Service<WebTransfer>().Probe().Held, Is.Null, "the apply's step given back");
                AssertEveryStepGivenBack(S.Host.Trace);
                WebTransfer.Step? Next = S.Host.Service<WebTransfer>().TryBegin(WebTransferStepKind.Export);
                Assert.That(Next, Is.Not.Null, "the next step is not refused");
                S.Host.Service<WebTransfer>().End(Next!);
                await Task.Run(() => S.Host.App.StopAsync()).WaitAsync(Long);
                Assert.That(S.Host.Trace.Has(WebDiagnosticPoint.HostStoppingEnded), Is.True);
            }
            finally
            {
                Directory.Delete(Peer, true);
            }
        }

        // the temporary folder's scan never opens a named pipe (another .NET process's debugger pipe, say): it would wait for a writer
        // for good; given back by a reader-and-writer open if a scan ever did open it, so nothing is left waiting
        [Test]
        public void TheTemporaryFolderScan_ReadsNoNamedPipe_AndNeverWaitsForOne()
        {
            if (OperatingSystem.IsWindows())
            {
                Assert.Ignore("a named pipe in a folder is Unix's");
            }
            string Folder = WebTestHost.NewFolder();
            string Pipe = Path.Join(Folder, "clr-debug-pipe-4242-4242-in");
            try
            {
                File.WriteAllText(Path.Join(Folder, "kept.txt"), "words");
                File.WriteAllText(Path.Join(Folder, "empty.txt"), "");
                using (var Make = System.Diagnostics.Process.Start("mkfifo", new[] { Pipe })!)
                {
                    Make.WaitForExit();
                    Assert.That(Make.ExitCode, Is.Zero, "the named pipe made");
                }
                Task<List<(string Path, string Text)>> Scan = Task.Run(() => NewTextFiles(Folder, new HashSet<string>(StringComparer.Ordinal)).ToList());
                bool Ended = Scan.Wait(TimeSpan.FromSeconds(5));
                if (!Ended)
                {
                    //a scan that opened the pipe waits for a writer: one opens and closes it, so the scan ends and nothing is left waiting
                    using (new FileStream(Pipe, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite))
                    {
                    }
                    Scan.Wait(Long);
                }
                Assert.That(Ended, Is.True, "the scan never waits for a pipe's writer");
                Assert.That(Scan.Result.Select(F => Path.GetFileName(F.Path)), Is.EqualTo(new[] { "kept.txt" }), "regular files with something in them only");
            }
            finally
            {
                Directory.Delete(Folder, true);
            }
        }

        // a sender that connects and says nothing: web mode's stop closes its connection and the port, within its bound
        [Test]
        public async Task WebModesStop_WhileASenderIsConnectedAndSaysNothing_ClosesItsConnection_AndThePort()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            int Port = FreePort();
            CodeOf(await Listen(Owner, Port));
            using var Silent = new TcpClient();
            await Silent.ConnectAsync(IPAddress.Loopback, Port).WaitAsync(Long);
            await Task.Run(() => S.Host.App.StopAsync()).WaitAsync(Long);
            var Buffer = new byte[64];
            int Read;
            try
            {
                Read = await Silent.GetStream().ReadAsync(Buffer).AsTask().WaitAsync(Long);
            }
            catch (IOException)
            {
                Read = 0;
            }
            Assert.That(Read, Is.Zero, "the connection closed by the stop");
            Assert.That(Free(Port), Is.True);
            AssertEveryStepGivenBack(S.Host.Trace);
        }

        // a thread pool whose every thread is taken: the flow's end is recorded on the pool, late, yet the page and web mode's stop
        // take it, the step is given back once, and nothing waits for the pool's work while holding a lock that work needs
        [Test]
        public async Task AStarvedThreadPool_DelaysTheEndsRecording_YetTheStepIsGivenBackOnce_AndWebModeStops()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            string Peer = PeerFolder(false);
            using var Release = new ManualResetEventSlim(false);
            ThreadPool.GetMinThreads(out int Workers, out int CompletionPorts);
            int Started = 0;
            try
            {
                int Port = FreePort();
                string Code = CodeOf(await Listen(Owner, Port));
                for (int I = 0; I < Workers; I++)
                {
                    ThreadPool.UnsafeQueueUserWorkItem(State => { Interlocked.Increment(ref Started); Release.Wait(TimeSpan.FromSeconds(60)); }, null);
                }
                Assert.That(await Until(() => Volatile.Read(ref Started) >= Workers), Is.True, "the pool's minimum threads all taken");
                Assert.That((await PeerSend(Peer, Port, Code)).Delivered, Is.True);
                WebPage Arrived = await Settled(Owner, S);
                Assert.That(Said(Arrived, "came-by-beam"), Is.Not.Null, "taken into the import's steps");
                await Task.Run(() => S.Host.App.StopAsync()).WaitAsync(Long);
                AssertEveryStepGivenBack(S.Host.Trace);
                Assert.That(S.Host.Trace.Names().Count(N => N == "web:BeamActivityEnded"), Is.EqualTo(1), "the end recorded once, by the page or by the flow's completion");
            }
            finally
            {
                Release.Set();
                Directory.Delete(Peer, true);
            }
        }

        // the evidence a watchdog writes is words and numbers only: after a receive with a secret and its apply, a capture holds no
        // code, canary, path, cookie or token value
        [Test]
        public async Task TheHangEvidence_OfAReceiveWithASecretAndItsApply_IsWordsAndNumbersOnly()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            string Peer = PeerFolder();
            try
            {
                int Port = FreePort();
                WebPage Listening = await Listen(Owner, Port);
                string Code = CodeOf(Listening);
                Assert.That((await PeerSend(Peer, Port, Code, "127.0.0.1", CampertronLibrary.function.Transfer.TransferSecretKind.SmtpPassword)).Delivered, Is.True);
                WebPage Arrived = await Settled(Owner, S);
                WebPage Preview = await Act(Owner, "select", Checked(Arrived, "select").Append(("action", "show")).ToArray());
                WebPage Applied = await Act(Owner, "apply", ("confirm", TransferModel.ConfirmValue));
                Assert.That(Said(Applied, "result"), Is.EqualTo("Info: " + TransferImportWording.Applied), Preview.Body);
                using var Watch = new HangWatch("the evidence's own test", TimeSpan.FromMinutes(10), null, S.Host.Trace);
                string Evidence = Watch.Capture("captured on purpose");
                Assert.That(Evidence, Does.Contain("web:ApplyEnded").And.Contain("PeerSendEnded 1").And.Contain("CodeShown"));
                AssertWordsAndNumbersOnly(Evidence, Code, S.Folder, Peer);
            }
            finally
            {
                Directory.Delete(Peer, true);
            }
        }

        internal static void AssertWordsAndNumbersOnly(string Evidence, string Code, params string[] Folders)
        {
            Assert.That(Evidence, Does.Not.Contain(Code).And.Not.Contain(Code.Replace("-", "", StringComparison.Ordinal)), "no pairing code");
            Assert.That(Evidence, Does.Not.Contain("cnry-"), "no canary of a secret");
            Assert.That(System.Text.RegularExpressions.Regex.IsMatch(Evidence, CodeCanaryPattern), Is.False, "nothing like a code");
            foreach (string Folder in Folders)
            {
                Assert.That(Evidence, Does.Not.Contain(Folder), "no path");
            }
            Assert.That(Evidence.Split('\n').Select(L => L.TrimEnd('\r')).Where(L => L.Length > 0).ToList(),
                Has.All.Matches(@"^[A-Za-z0-9 _.,:;()+=\-']*$"), "printable words and numbers, no slash, quote or other value");
        }

        // each step taken was given back, as many times as it was taken, each kind
        internal static void AssertEveryStepGivenBack(HangTrace Trace)
        {
            IReadOnlyList<string> Lines = Trace.Lines();
            foreach (WebTransferStepKind Kind in Enum.GetValues<WebTransferStepKind>())
            {
                int Taken = Lines.Count(L => L.EndsWith(" web:StepTaken " + (int)Kind, StringComparison.Ordinal));
                int Released = Lines.Count(L => L.EndsWith(" web:StepReleased " + (int)Kind, StringComparison.Ordinal));
                Assert.That(Released, Is.EqualTo(Taken), Kind + " taken " + Taken + ", given back " + Released + ": " + string.Join(" | ", Lines));
            }
        }

        // a condition, looked at until it holds, bounded at Long
        internal static async Task<bool> Until(Func<bool> Holds)
        {
            var Clock = System.Diagnostics.Stopwatch.StartNew();
            while (!Holds())
            {
                if (Clock.Elapsed >= Long)
                {
                    return false;
                }
                await Task.Delay(20);
            }
            return true;
        }
    }
}
