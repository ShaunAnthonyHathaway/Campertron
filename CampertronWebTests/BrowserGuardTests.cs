using System.Diagnostics;
using System.Globalization;
using System.Net;

namespace CampertronWebTests
{
    // TD-75 (§EU) with the real browser: a Chrome's whole life, from its start through a page on loopback and an idle moment to
    // its end, stays on loopback but for the documented residual (its NetLog, read when it ends); DevTools listens on loopback
    // only; an attempt beyond loopback fails the test even when it is refused at once; a Chrome killed at once leaves nothing
    // running and no folder, and its cut log is still read. Nothing here leaves the computer: the one address beyond loopback
    // is a name in .invalid, which the resolver rule refuses inside the browser.
    [NonParallelizable]
    public class BrowserGuardTests
    {
        // the page the tests open: a listener of their own on 127.0.0.1 that answers every request with one fixed page. Not
        // .NET's HttpListener, whose start looks up this computer's name, by DNS where the name service can't answer it from its
        // files (Ubuntu's, as on GitHub's runners; CI run 454, D153): the containment counts that lookup, as it must
        internal sealed class Page : IDisposable
        {
            private readonly System.Net.Sockets.TcpListener _Listener;
            private readonly CancellationTokenSource _Stop = new CancellationTokenSource();
            internal string Root { get; }

            internal Page()
            {
                _Listener = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
                _Listener.Start();
                Root = "http://127.0.0.1:" + ((IPEndPoint)_Listener.LocalEndpoint).Port.ToString(CultureInfo.InvariantCulture) + "/";
                _ = Task.Run(Serve);
            }

            private async Task Serve()
            {
                byte[] Body = "<!doctype html><title>synthetic</title><p>synthetic page</p><textarea>synthetic text</textarea>"u8.ToArray();
                byte[] Head = System.Text.Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: text/html\r\nContent-Length: "
                    + Body.Length.ToString(CultureInfo.InvariantCulture) + "\r\nConnection: close\r\n\r\n");
                while (!_Stop.IsCancellationRequested)
                {
                    System.Net.Sockets.TcpClient Client;
                    try
                    {
                        Client = await _Listener.AcceptTcpClientAsync(_Stop.Token);
                    }
                    catch (Exception Ended) when (Ended is OperationCanceledException or ObjectDisposedException or System.Net.Sockets.SocketException or InvalidOperationException)
                    {
                        return;
                    }
                    _ = Task.Run(async () =>
                    {
                        using (Client)
                        {
                            try
                            {
                                System.Net.Sockets.NetworkStream Stream = Client.GetStream();
                                // the request's head, up to its empty line (a GET has no body)
                                var Buffer = new byte[8192];
                                int Read = 0;
                                while (Read < Buffer.Length && !System.Text.Encoding.ASCII.GetString(Buffer, 0, Read).Contains("\r\n\r\n", StringComparison.Ordinal))
                                {
                                    int Got = await Stream.ReadAsync(Buffer.AsMemory(Read), _Stop.Token);
                                    if (Got == 0)
                                    {
                                        return;
                                    }
                                    Read += Got;
                                }
                                await Stream.WriteAsync(Head, _Stop.Token);
                                await Stream.WriteAsync(Body, _Stop.Token);
                            }
                            catch (Exception Ended) when (Ended is IOException or OperationCanceledException or System.Net.Sockets.SocketException or ObjectDisposedException)
                            {
                                //the browser went away
                            }
                        }
                    });
                }
            }

            public void Dispose()
            {
                _Stop.Cancel();
                _Listener.Stop();
            }
        }

        // the addresses a process of this computer listens on for a port (/proc/net/tcp and tcp6), in their kernel form
        private static List<string> ListenersOn(int Port)
        {
            var Found = new List<string>();
            string Hex = ":" + Port.ToString("X4", CultureInfo.InvariantCulture);
            foreach (string Table in new[] { "/proc/net/tcp", "/proc/net/tcp6" })
            {
                foreach (string Line in File.ReadLines(Table).Skip(1))
                {
                    string[] Fields = Line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    // the local address and port, the state 0A (listening)
                    if (Fields[1].EndsWith(Hex, StringComparison.Ordinal) && Fields[3] == "0A")
                    {
                        Found.Add(Fields[1][..^5]);
                    }
                }
            }
            return Found;
        }

        [Test]
        public async Task AChromesWholeLife_StartPageIdleAndEnd_StaysOnLoopback_AndLeavesNothing()
        {
            Chrome.Require();
            using var Server = new Page();
            string Root = Server.Root;
            int Before = BrowserNetwork.Instances;
            int Violations = BrowserNetwork.Violations.Count;
            Chrome B = await Chrome.Start();
            string Folder = B.Folder;
            string? Binaries = B.Binaries;
            try
            {
                string[] Port = File.ReadAllLines(Path.Join(Folder, "profile", "DevToolsActivePort"));
                int DevTools = int.Parse(Port[0].Trim(), CultureInfo.InvariantCulture);
                Assert.That(ListenersOn(DevTools), Is.Not.Empty.And.All.EqualTo("0100007F"), "DevTools listens on 127.0.0.1 only");
                await B.Open(Root);
                Assert.That(await B.Text("document.title"), Is.EqualTo("synthetic"));
                await B.Evaluate("document.querySelector('textarea').focus()");
                await Task.Delay(5000);
                await B.DisposeAsync();
                Assert.That(ListenersOn(DevTools), Is.Empty, "no listener is left");
            }
            finally
            {
                await B.DisposeAsync();
                Server.Dispose();
            }
            Assert.That(Chrome.ProcessesOf(Folder, Binaries), Is.Empty, "no process of it is left");
            Assert.That(Directory.Exists(Folder), Is.False, "its profile, home, data and NetLog are gone");
            Assert.That(BrowserNetwork.Instances, Is.EqualTo(Before + 1), "its NetLog was read");
            Assert.That(BrowserNetwork.Violations, Has.Count.EqualTo(Violations), "nothing beyond loopback but the documented residual");
            Assert.That(BrowserNetwork.Loopback, Does.Contain("http 127.0.0.1"));
        }

        [Test]
        public async Task AnAttemptBeyondLoopback_FailsTheTest_EvenWhenTheBrowserRefusedItAtOnce()
        {
            Chrome.Require();
            Chrome B = await Chrome.Start();
            string Instance = Path.GetFileName(B.Folder) + "/" + Path.GetFileName(B.NetLog);
            await B.Send("Page.navigate", new { url = "http://campertron-td75.invalid/page?token=cnry-4" });
            await Task.Delay(1500);
            AssertionException? Failed = null;
            try
            {
                await B.DisposeAsync();
            }
            catch (AssertionException Caught)
            {
                Failed = Caught;
            }
            Assert.That(Failed, Is.Not.Null, "the guard failed the test");
            Assert.That(Failed!.Message, Does.Contain("a request to http://campertron-td75.invalid/page").And.Not.Contain("cnry-4"));
            // the attempt was this test's own: only it is taken back, so the run's own check does not fail for it; anything else
            // the browser did meanwhile stays a violation (CI run 454: on Ubuntu, Chrome's DNS probe after the name error asked
            // Google's public DNS directly, which a take-back of everything hid)
            List<string> Found = BrowserNetwork.Of(Instance);
            Assert.That(Found, Is.Not.Empty);
            Assert.That(Found, Is.All.StartsWith("a request to http://campertron-td75.invalid/page (traffic annotation "),
                "nothing but the test's own request: " + string.Join(" | ", Found));
            BrowserNetwork.Forget(Instance);
            Assert.That(Directory.Exists(B.Folder), Is.False);
        }

        // a process of this instance that outlives its browser (D109's leak: here another Chrome started inside the instance's
        // folder, not a child of it) is stopped when the instance ends, and its own NetLog is judged too.
        // Since TD-83 the instance's end begins only once the straggler's NetLog holds a whole event: its DevTools' port file
        // says that it listens, not that its network service has written anything, and a straggler killed in between leaves
        // a log without an event, which the judge rightly calls not observed (CI run 506)
        [Test]
        public async Task AProcessOfThisInstanceThatOutlivesItsBrowser_IsStoppedWithIt_AndItsNetLogJudged()
        {
            Chrome.Require();
            int Read = BrowserNetwork.Instances;
            Chrome B = await Chrome.Start();
            (string Folder, string? Binaries) = (B.Folder, B.Binaries);
            string Straggler = Path.Join(Folder, "straggler");
            try
            {
                using Process Other = Process.Start(ChromeLaunch.Info(Chrome.Require(), Straggler, 0, "about:blank"))!;
                Other.OutputDataReceived += (_, _) => { };
                Other.ErrorDataReceived += (_, _) => { };
                Other.BeginOutputReadLine();
                Other.BeginErrorReadLine();
                var Clock = Stopwatch.StartNew();
                while (!File.Exists(Path.Join(Straggler, "profile", "DevToolsActivePort")) && Clock.Elapsed < TimeSpan.FromSeconds(30))
                {
                    await Task.Delay(50);
                }
                Assert.That(Chrome.ProcessesOf(Straggler, Binaries), Does.Contain(Other.Id), "the straggler runs: the browser this test started, with its folder");
                Assert.That(Chrome.ProcessesOf(Folder, Binaries), Does.Contain(Other.Id).And.Contain(B.Pid), "a process of this instance (its folder is inside), beside the instance's own");
                KillEvidence Kill = await AwaitFirstNetLogEvent(Folder, Path.Join(Straggler, "netlog-0.json"), () => Other.HasExited, FirstEventBound);
                Assert.That(Kill.Instance, Is.EqualTo(Path.GetFileName(Folder) + "/straggler/netlog-0.json"), "the straggler's own log, as the run's record names it");
                Assert.That(Other.HasExited, Is.False, "the straggler still runs when the instance's end begins: nothing but that end stops it");
                // the harness kills the straggler (a leftover is stopped, not closed): its log is cut
                await KilledOnPurpose(() => B.DisposeAsync().AsTask(), Kill, Path.GetFileName(Folder) + "/netlog-0.json");
                Assert.That(Other.WaitForExit(5000), Is.True, "the straggler was stopped");
                Assert.That(Other.ExitCode, Is.EqualTo(128 + 9), "stopped by a kill (SIGKILL), the harness's: it neither closed nor ended by itself");
                Assert.That(Chrome.ProcessesOf(Folder, Binaries), Is.Empty);
                Assert.That(Directory.Exists(Folder), Is.False);
            }
            catch
            {
                await EndAfterAFailure(B);
                throw;
            }
            Assert.That(BrowserNetwork.Instances, Is.EqualTo(Read + 2), "both NetLogs were judged");
        }

        // a request still open when the browser closes: Chrome logs it cancelled, a CANCELLED event and an end without an error,
        // which is how the guard tells a documented residual request the close cancelled (CI run 448) from one that succeeded;
        // here a loopback request to a listener that never answers
        [Test]
        public async Task ARequestOpenWhenTheBrowserCloses_IsLoggedCancelled_AsTheGuardReadsIt()
        {
            Chrome.Require();
            var Silent = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
            Silent.Start();
            int Port = ((IPEndPoint)Silent.LocalEndpoint).Port;
            int Cancelled = BrowserNetwork.Cancelled;
            int Cut = BrowserNetwork.Incomplete;
            int Violations = BrowserNetwork.Violations.Count;
            Chrome B = await Chrome.Start();
            try
            {
                await B.Evaluate("fetch('http://127.0.0.1:" + Port.ToString(CultureInfo.InvariantCulture) + "/never-answers', { mode: 'no-cors' }); 1");
                using System.Net.Sockets.TcpClient Held = await Silent.AcceptTcpClientAsync().WaitAsync(TimeSpan.FromSeconds(10));
                // its request sent, and never answered
                await Task.Delay(300);
                await B.DisposeAsync();
            }
            finally
            {
                await B.DisposeAsync();
                Silent.Stop();
            }
            Assert.That(BrowserNetwork.Incomplete, Is.EqualTo(Cut), "the closed browser's log is whole");
            Assert.That(BrowserNetwork.Cancelled, Is.GreaterThan(Cancelled), "its NetLog holds the request cancelled: a CANCELLED event and an end without an error");
            Assert.That(BrowserNetwork.Violations, Has.Count.EqualTo(Violations));
        }

        // a browser a test kills on purpose: its log is cut, and a residual request the kill left open has no evidence of its
        // refusal or of its cancellation at the close (D153), so the judge finds it and the dispose fails; that alone may be
        // found in the killed browser's log, nothing in another, and the test takes back only that.
        // Since TD-83 a kill is judged only with its evidence, the killed browser's own log and the whole events it held
        // before the kill (AwaitFirstNetLogEvent's): a log with a whole event is read up to its last one wherever it is cut (since
        // TD-89 in its end too, where a network service still ending its log when it is stopped cuts it), so a
        // log the judge could not observe (missing, unreadable or without an event) is never a kill's doing and is taken back
        // by nobody, and the evidence of one browser explains nothing in another's log
        internal static async Task KilledOnPurpose(Func<Task> Dispose, KillEvidence Kill, params string[] Others)
        {
            AssertionException? Failed = null;
            try
            {
                await Dispose();
            }
            catch (AssertionException Caught)
            {
                Failed = Caught;
            }
            // the browser is ended either way; without the evidence nothing of it is judged as a kill's or taken back
            Assert.That(Kill.Events, Is.GreaterThan(0), "a kill is judged only when the browser's NetLog held a whole event before it (TD-83)");
            if (Failed != null)
            {
                Assert.That(Failed.Message, Does.StartWith("Chrome reached beyond loopback (TD-75): "));
            }
            foreach (string Other in Others)
            {
                Assert.That(NotLeftByAKill(Kill, Other, BrowserNetwork.Of(Other)), Is.Empty, Other + ": nothing found in a browser that was closed");
            }
            Assert.That(NotLeftByAKill(Kill, Kill.Instance, BrowserNetwork.Of(Kill.Instance)), Is.Empty, "the killed browser's log held nothing but a residual the kill left open");
            BrowserNetwork.Forget(Kill.Instance);
        }

        // ends an instance after its test's own failure, whatever failed, and what is left of it with it (a straggler too): what
        // that end finds stays in the run's record, taken back by nobody, so the run's end check fails as well, and the test's
        // first failure stays the one it says
        internal static async Task EndAfterAFailure(Chrome Instance)
        {
            try
            {
                await Instance.DisposeAsync();
            }
            catch (AssertionException)
            {
            }
        }

        // a kill's evidence (TD-83): the killed browser's own log, as the run's record names it, and the whole events it held
        // before the kill
        internal sealed record KillEvidence(string Instance, int Events);

        // what the judge found in a browser's log that a kill does not explain: in the killed browser's own log, with the kill's
        // evidence, everything but a documented residual whose outcome the cut log does not hold; in any other log, or without
        // the evidence, everything
        internal static List<string> NotLeftByAKill(KillEvidence Kill, string Instance, IEnumerable<string> Found) => Found.Where(One =>
            !(Kill.Events > 0 && string.Equals(Instance, Kill.Instance, StringComparison.Ordinal)
              && One.StartsWith("the documented residual ", StringComparison.Ordinal)
              && One.EndsWith("out of its rule: the log was cut short before its outcome: no evidence of its refusal or of its cancellation at the close", StringComparison.Ordinal))).ToList();

        // how long a started browser may take until its NetLog holds its first whole events (TD-83): measured some 40
        // milliseconds after its DevTools' port file on an idle computer and seconds after its start on a loaded one; bounded
        // as the browser's own start is (Chrome.Start)
        internal static readonly TimeSpan FirstEventBound = TimeSpan.FromSeconds(30);

        // a NetLog as far as it is written: the whole events its judge reads from it now (a log still open is a cut one), and
        // what it is while it has none. Chrome writes the log's head, then its events in batches, each event a line
        internal static (int Events, string State) NetLogSoFar(string NetLog)
        {
            string Text;
            try
            {
                if (!File.Exists(NetLog))
                {
                    return (0, "no file yet");
                }
                Text = File.ReadAllText(NetLog);
            }
            catch (Exception Busy) when (Busy is IOException or UnauthorizedAccessException)
            {
                return (0, "not readable now");
            }
            ChromeNetLogReport Read = ChromeNetLog.Parse(Text);
            bool Observed = !Read.Violations.Any(V => V.EndsWith("so its network was not observed", StringComparison.Ordinal));
            return Observed && Read.Events > 0 ? (Read.Events, "whole events")
                : (0, Text.Length.ToString(CultureInfo.InvariantCulture) + " characters and no whole event");
        }

        // waits, bounded, until a running browser's NetLog holds a whole event, and gives the kill's evidence then (TD-83): the
        // moment from which a kill leaves a log its judge can read. A browser that ended meanwhile was not killed by the test
        // (whatever its log holds), and one that writes no event within the bound is not judged: both fail here, with what the
        // log was. InstanceFolder: the folder of the harness's instance the log belongs to (its own, or one inside it)
        internal static async Task<KillEvidence> AwaitFirstNetLogEvent(string InstanceFolder, string NetLog, Func<bool> Ended, TimeSpan Bound)
        {
            var Clock = Stopwatch.StartNew();
            while (true)
            {
                bool Gone = Ended();
                (int Events, string State) = NetLogSoFar(NetLog);
                if (Gone)
                {
                    Assert.Fail("The browser ended by itself before the test's kill (its NetLog: " + State + "): it was not killed on purpose.");
                }
                if (Events > 0)
                {
                    return new KillEvidence(Path.GetRelativePath(Path.GetDirectoryName(InstanceFolder)!, NetLog), Events);
                }
                if (Clock.Elapsed >= Bound)
                {
                    Assert.Fail("The browser's NetLog held no whole event within " + Bound.TotalSeconds.ToString("0.###", CultureInfo.InvariantCulture) + " s (" + State + ").");
                }
                await Task.Delay(20);
            }
        }

        [Test]
        public async Task AChromeKilledAtOnce_LeavesNothing_AndItsLogIsStillRead_WholeOrCut()
        {
            Chrome.Require();
            int Read = BrowserNetwork.Instances;
            int Cut = BrowserNetwork.Incomplete;
            // the browser's own process alone, at once (SIGKILL): the harness stops what it left
            Chrome B = await Chrome.Start();
            (string Folder, string? Binaries) = (B.Folder, B.Binaries);
            KillEvidence Kill;
            try
            {
                await B.Open("about:blank");
                using Process Main = Process.GetProcessById(B.Pid);
                // killed without a close, not before its log holds a whole event (TD-83)
                Kill = await AwaitFirstNetLogEvent(Folder, B.NetLog, () => Main.HasExited, FirstEventBound);
                Main.Kill(entireProcessTree: false);
                Main.WaitForExit(5000);
            }
            catch
            {
                await EndAfterAFailure(B);
                throw;
            }
            Assert.That(Kill.Instance, Is.EqualTo(Path.GetFileName(Folder) + "/netlog-0.json"));
            await KilledOnPurpose(() => B.DisposeAsync().AsTask(), Kill);
            Assert.That(Chrome.ProcessesOf(Folder, Binaries), Is.Empty, "its children were stopped");
            Assert.That(Directory.Exists(Folder), Is.False, "its folder is gone");
            // the whole tree at once: its network service never ends its NetLog, which is read as far as it was written
            Chrome C = await Chrome.Start();
            (Folder, Binaries) = (C.Folder, C.Binaries);
            try
            {
                await C.Open("about:blank");
                using Process Main = Process.GetProcessById(C.Pid);
                Kill = await AwaitFirstNetLogEvent(Folder, C.NetLog, () => Main.HasExited, FirstEventBound);
                Main.Kill(entireProcessTree: true);
                Main.WaitForExit(5000);
            }
            catch
            {
                await EndAfterAFailure(C);
                throw;
            }
            Assert.That(Kill.Instance, Is.EqualTo(Path.GetFileName(Folder) + "/netlog-0.json"));
            await KilledOnPurpose(() => C.DisposeAsync().AsTask(), Kill);
            Assert.That(Chrome.ProcessesOf(Folder, Binaries), Is.Empty);
            Assert.That(Directory.Exists(Folder), Is.False);
            Assert.That(BrowserNetwork.Instances, Is.EqualTo(Read + 2), "both logs were read");
            Assert.That(BrowserNetwork.Incomplete, Is.GreaterThan(Cut), "the cut one too");
        }

        // the end a real Chrome writes, as its reader knows it (TD-89): a Chrome closed as the harness closes it (Restart keeps
        // its folder, and so its first NetLog, whole) ends the log with the events' "]", its polled data on a line of its own and
        // the log's last "}". Cut anywhere from its last event on, as a kill while its network service ends the log leaves it
        // (the browser's own process killed first, as above; Release dry run #244), the log is read: in its last event without
        // that event, from that event's "}" on with every event, judged as the whole log
        [Test]
        public async Task AClosedChromesLog_EndsAsItsReaderKnows_AndIsReadWithEveryEvent_WhereverAKillCutsItsEnd()
        {
            Chrome.Require();
            Chrome B = await Chrome.Start();
            string First = B.NetLog;
            Chrome Again;
            try
            {
                await B.Open("about:blank");
                Again = await B.Restart();
            }
            catch
            {
                await EndAfterAFailure(B);
                throw;
            }
            string Whole;
            try
            {
                Whole = File.ReadAllText(First);
            }
            finally
            {
                await Again.DisposeAsync();
            }
            ChromeNetLogReport Read = ChromeNetLog.Parse(Whole);
            Assert.That((Read.Complete, Read.Events > 1), Is.EqualTo((true, true)), "the closed browser's log is whole, with its events");
            int End = Whole.IndexOf(ChromeNetLog.EventsEnd, StringComparison.Ordinal);
            Assert.That(End, Is.GreaterThan(0), "the last event's \"}\", the events' \"]\", then the polled data on a line of its own");
            Assert.That(Whole.IndexOf(ChromeNetLog.EventsEnd, End + 1, StringComparison.Ordinal), Is.EqualTo(-1), "once");
            Assert.That(Whole, Does.EndWith("\n}\n"), "the log's last \"}\" on its own line");
            Assert.That(Whole[(End + ChromeNetLog.EventsEnd.Length)..^3], Does.Not.Contain("\n"), "the polled data is one line");
            int Close = End + 1;
            int LastEvent = Whole.LastIndexOf('\n', Close) + 1;
            for (int Length = LastEvent; Length < Whole.Length - 1; Length++)
            {
                ChromeNetLogReport Of = ChromeNetLog.Parse(Whole[..Length]);
                string What = "cut after " + Length.ToString(CultureInfo.InvariantCulture) + " of " + Whole.Length.ToString(CultureInfo.InvariantCulture) + " characters";
                Assert.That((Of.Complete, Of.Events), Is.EqualTo((false, Length >= Close ? Read.Events : Read.Events - 1)), What);
                if (Length >= Close)
                {
                    Assert.That(Of.Violations, Is.EqualTo(Read.Violations), What);
                }
            }
            // the events' "]" put over the comma, with the line's end that followed it still after it
            ChromeNetLogReport Overwritten = ChromeNetLog.Parse(Whole[..(Close + 1)] + "\n");
            Assert.That((Overwritten.Complete, Overwritten.Events, Overwritten.Violations), Is.EqualTo((false, Read.Events, Read.Violations)));
        }

        // a process's namespace of one kind (/proc/PID/ns/KIND: "net:[4026531840]"), or null when it ended
        internal static string? Namespace(int Pid, string Kind)
        {
            try
            {
                return new FileInfo("/proc/" + Pid.ToString(CultureInfo.InvariantCulture) + "/ns/" + Kind).LinkTarget;
            }
            catch (Exception Gone) when (Gone is IOException or UnauthorizedAccessException)
            {
                return null;
            }
        }

        // D153: Chrome keeps its own sandbox, inside the containment too: each renderer under seccomp-BPF (Seccomp: 2) in PID
        // and network namespaces of its own (Chrome's namespace or setuid sandbox), while the browser and its network service
        // are in this test's network namespace (inside the containment, the containment's: nothing of the browser is elsewhere),
        // and every one of its processes is in this PID namespace's view (a process outside the containment would not be)
        [Test]
        public async Task TheBrowser_KeepsItsSandbox_AndEveryProcessOfItStaysInsideThisNamespace()
        {
            Chrome.Require();
            if (!OperatingSystem.IsLinux())
            {
                Assert.Ignore("Linux's namespaces and seccomp only.");
            }
            using var Server = new Page();
            string Root = Server.Root;
            Chrome B = await Chrome.Start();
            try
            {
                await B.Open(Root);
                string Net = Namespace(Environment.ProcessId, "net")!;
                string Pid = Namespace(Environment.ProcessId, "pid")!;
                List<int> Processes = Chrome.ProcessesOf(B.Folder, B.Binaries);
                Assert.That(Processes, Has.Count.GreaterThanOrEqualTo(3), "the browser, its network service and a renderer");
                int Renderers = 0, InThisNetwork = 0;
                foreach (int One in Processes)
                {
                    string CommandLine = File.ReadAllText("/proc/" + One.ToString(CultureInfo.InvariantCulture) + "/cmdline").Replace('\0', ' ');
                    string Status = File.ReadAllText("/proc/" + One.ToString(CultureInfo.InvariantCulture) + "/status");
                    string? Its = Namespace(One, "net");
                    if (Its == null)
                    {
                        continue;
                    }
                    Assert.That(ChromeLaunch.Forbidden.Where(F => CommandLine.Split(' ').Any(A => A == F || A.StartsWith(F + "=", StringComparison.Ordinal))), Is.Empty,
                        "no Chrome process runs with a forbidden switch (--no-sandbox among them)");
                    if (CommandLine.Contains("--type=renderer", StringComparison.Ordinal))
                    {
                        //a renderer is judged when its sandbox is in place: a new one (Chrome starts spare renderers) runs for its first
                        //milliseconds with one thread and no filter yet; waited for, bounded, never taken from its first look (D155)
                        (SandboxSample? Final, List<SandboxSample> Seen) = AwaitSandboxed(() => SandboxSample.Of(One), One, SandboxBound);
                        if (Final == null)
                        {
                            continue;
                        }
                        Renderers++;
                        Assert.That(Final.Seccomp, Is.EqualTo(2), "a renderer under seccomp-BPF: " + SandboxSample.Evidence(Seen));
                        Assert.That(Final.NoNewPrivs, Is.EqualTo(1), "a renderer that can't gain privileges: " + SandboxSample.Evidence(Seen));
                        Assert.That(Its, Is.Not.EqualTo(Net), "a renderer in a network namespace of its own (sandboxed)");
                        Assert.That(Namespace(One, "pid"), Is.Not.EqualTo(Pid), "a renderer in a PID namespace of its own (sandboxed)");
                    }
                    else if (!CommandLine.Contains("--type=", StringComparison.Ordinal) || CommandLine.Contains("network.mojom.NetworkService", StringComparison.Ordinal))
                    {
                        InThisNetwork++;
                        Assert.That(Its, Is.EqualTo(Net), "the browser and its network service in this test's network namespace");
                        Assert.That(Namespace(One, "pid"), Is.EqualTo(Pid), "the browser and its network service in this PID namespace");
                    }
                }
                Assert.That(Renderers, Is.GreaterThanOrEqualTo(1), "a renderer ran");
                Assert.That(InThisNetwork, Is.GreaterThanOrEqualTo(2), "the browser's own process and its network service");
                Assert.That(ChromeLaunch.Hardening, Has.None.Matches<string>(S => ChromeLaunch.Forbidden.Any(F => S == F || S.StartsWith(F + "=", StringComparison.Ordinal))));
            }
            finally
            {
                await B.DisposeAsync();
                Server.Dispose();
            }
        }

        // how long a new renderer may take to install its filter: measured in 1 to 4 milliseconds (D155, §EX); bounded far above
        internal static readonly TimeSpan SandboxBound = TimeSpan.FromSeconds(10);

        // a process's sandbox as /proc says (its id and parent, threads, voluntary switches, NoNewPrivs, seccomp mode, the depth of
        // its PID namespaces, state): numbers and fixed words only, never its arguments, environment or memory
        internal sealed record SandboxSample(int Pid, int PPid, int Threads, long Switches, int NoNewPrivs, int Seccomp, int Depth, string State, long At)
        {
            internal static SandboxSample? Of(int Pid)
            {
                try
                {
                    return Parse(File.ReadAllText("/proc/" + Pid.ToString(CultureInfo.InvariantCulture) + "/status"));
                }
                catch (Exception Gone) when (Gone is IOException or UnauthorizedAccessException)
                {
                    return null;
                }
            }

            internal static SandboxSample Parse(string Status)
            {
                string Get(string Key) => System.Text.RegularExpressions.Regex.Match(Status, "(?m)^" + Key + @":\s+(.*)$").Groups[1].Value.Trim();
                int Int(string Key) => int.TryParse(Get(Key).Split(' ', '\t')[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int V) ? V : -1;
                return new SandboxSample(Int("Pid"), Int("PPid"), Int("Threads"), long.TryParse(Get("voluntary_ctxt_switches"), NumberStyles.Integer, CultureInfo.InvariantCulture, out long S) ? S : -1,
                    Int("NoNewPrivs"), Int("Seccomp"), Get("NSpid").Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries).Length, Get("State").Split(' ')[0],
                    System.Diagnostics.Stopwatch.GetTimestamp());
            }

            internal static string Evidence(IReadOnlyList<SandboxSample> Seen) => Seen.Count == 0 ? "no sample" : string.Join("; ", Seen.Select((S, I) =>
                (I == 0 ? "" : "+" + System.Diagnostics.Stopwatch.GetElapsedTime(Seen[0].At, S.At).TotalMilliseconds.ToString("0.0", CultureInfo.InvariantCulture) + "ms ")
                + "pid " + S.Pid + " ppid " + S.PPid + " threads " + S.Threads + " switches " + S.Switches + " nnp " + S.NoNewPrivs + " seccomp " + S.Seccomp
                + " pid-namespaces " + S.Depth + " state " + S.State));
        }

        // a process's sandbox once in place: looked at until its filter is installed (seccomp mode 2), it ends, or the bound passes;
        // every look kept, the same process each time (a look at another is the test's own mistake)
        internal static (SandboxSample? Final, List<SandboxSample> Seen) AwaitSandboxed(Func<SandboxSample?> Next, int Pid, TimeSpan Bound)
        {
            var Seen = new List<SandboxSample>();
            var Clock = System.Diagnostics.Stopwatch.StartNew();
            while (true)
            {
                SandboxSample? Now = Next();
                if (Now == null)
                {
                    return (null, Seen);
                }
                Assert.That(Now.Pid, Is.EqualTo(Pid), "the process looked at is the one judged");
                if (Seen.Count == 0 || Seen[^1] with { At = Now.At } != Now)
                {
                    Seen.Add(Now);
                }
                if (Now.Seccomp == 2 || Clock.Elapsed >= Bound)
                {
                    return (Now, Seen);
                }
                Thread.Sleep(2);
            }
        }

        // the judge of a renderer's sandbox on /proc texts the test gives: a new renderer seen before its filter is waited for, one
        // that never installs it fails with every look, one that ends is no renderer to judge, and a look at another process is refused
        [Test]
        public void TheSandboxJudge_WaitsForANewRenderersFilter_AndFailsOneThatNeverInstallsIt()
        {
            static string Status(int Pid, int Threads, int Nnp, int Seccomp) => "Name:\tchrome\nState:\tR (running)\nPid:\t" + Pid + "\nPPid:\t68\nNSpid:\t" + Pid + "\t68\t1\nThreads:\t" + Threads
                + "\nNoNewPrivs:\t" + Nnp + "\nSeccomp:\t" + Seccomp + "\nvoluntary_ctxt_switches:\t1\n";
            //Release dry run #190's look: one thread, NoNewPrivs set, the filter not yet installed, then installed
            var Born = new Queue<string>(new[] { Status(83047, 1, 1, 0), Status(83047, 1, 1, 0), Status(83047, 9, 1, 2) });
            (SandboxSample? Final, List<SandboxSample> Seen) = AwaitSandboxed(() => SandboxSample.Parse(Born.Dequeue()), 83047, TimeSpan.FromSeconds(10));
            Assert.That((Final!.Seccomp, Final.NoNewPrivs, Final.Depth, Seen.Count), Is.EqualTo((2, 1, 3, 2)), "waited for, its first looks kept");
            (Final, Seen) = AwaitSandboxed(() => SandboxSample.Parse(Status(83048, 1, 1, 0)), 83048, TimeSpan.FromMilliseconds(100));
            Assert.That(Final!.Seccomp, Is.EqualTo(0), "never installed: judged at the bound as it is");
            Assert.That(SandboxSample.Evidence(Seen), Does.Contain("pid 83048 ppid 68 threads 1").And.Contain("seccomp 0 pid-namespaces 3"));
            (Final, Seen) = AwaitSandboxed(() => null, 83049, TimeSpan.FromSeconds(10));
            Assert.That((Final, Seen.Count), Is.EqualTo(((SandboxSample?)null, 0)), "a process that ended is not judged");
            Assert.That(() => AwaitSandboxed(() => SandboxSample.Parse(Status(1, 9, 1, 2)), 83050, TimeSpan.FromSeconds(1)), Throws.InstanceOf<AssertionException>(), "another process's look is refused");
        }

        // every renderer Chrome starts while it runs installs its filter within the bound, the first moments included (new targets,
        // each with renderers of its own, looked at as soon as they appear)
        [Test]
        public async Task EveryNewRenderer_InstallsItsFilterWithinTheBound_TheFirstMomentsIncluded()
        {
            Chrome.Require();
            if (!OperatingSystem.IsLinux())
            {
                Assert.Ignore("Linux's seccomp only.");
            }
            using var Server = new Page();
            Chrome B = await Chrome.Start();
            try
            {
                await B.Open(Server.Root);
                var Known = Chrome.ProcessesOf(B.Folder, B.Binaries).ToHashSet();
                var Judged = new List<(int Pid, SandboxSample First, SandboxSample? Final, List<SandboxSample> Seen)>();
                for (int N = 0; N < 3; N++)
                {
                    await B.Send("Target.createTarget", new { url = Server.Root + "?n=" + N, newWindow = true }, OfBrowser: true);
                    var Clock = System.Diagnostics.Stopwatch.StartNew();
                    while (Clock.Elapsed < TimeSpan.FromSeconds(5) && Judged.Count <= N)
                    {
                        foreach (int One in Chrome.ProcessesOf(B.Folder, B.Binaries).Where(P => !Known.Contains(P)))
                        {
                            Known.Add(One);
                            string? CommandLine = null;
                            try
                            {
                                CommandLine = File.ReadAllText("/proc/" + One.ToString(CultureInfo.InvariantCulture) + "/cmdline").Replace('\0', ' ');
                            }
                            catch (Exception Gone) when (Gone is IOException or UnauthorizedAccessException)
                            {
                            }
                            if (CommandLine == null || !CommandLine.Contains("--type=renderer", StringComparison.Ordinal))
                            {
                                continue;
                            }
                            (SandboxSample? Final, List<SandboxSample> Seen) = AwaitSandboxed(() => SandboxSample.Of(One), One, SandboxBound);
                            if (Seen.Count > 0)
                            {
                                Judged.Add((One, Seen[0], Final, Seen));
                            }
                        }
                    }
                }
                Assert.That(Judged, Is.Not.Empty, "a new renderer was looked at");
                foreach (var J in Judged.Where(J => J.Final != null))
                {
                    Assert.That((J.Final!.Seccomp, J.Final.NoNewPrivs), Is.EqualTo((2, 1)), "renderer " + J.Pid + ": " + SandboxSample.Evidence(J.Seen));
                }
            }
            finally
            {
                await B.DisposeAsync();
                Server.Dispose();
            }
        }

        // a process the tests start (as ConsoleProcess starts the console: this process's environment, the sink's proxy) stays
        // in this test's namespaces and inherits the opt-outs: .NET's and Avalonia's telemetry, the SDK's check (inside the
        // containment, the containment's own)
        [Test]
        public void AChildOfTheTests_StaysInTheseNamespaces_AndInheritsTheOptOuts()
        {
            if (!OperatingSystem.IsLinux() || !File.Exists("/bin/sh"))
            {
                Assert.Ignore("Linux's namespaces only.");
            }
            var Info = new ProcessStartInfo("/bin/sh") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
            Info.ArgumentList.Add("-c");
            Info.ArgumentList.Add("readlink /proc/self/ns/net; readlink /proc/self/ns/pid; readlink /proc/self/ns/user; readlink /proc/self/ns/mnt; "
                + "echo \"${DOTNET_CLI_TELEMETRY_OPTOUT:-unset} ${AVALONIA_TELEMETRY_OPTOUT:-unset} ${DOTNET_SDK_VULNERABILITY_CHECK_DISABLE:-unset} ${CAMPERTRON_TEST_CONTAINED:-unset}\"");
            foreach ((string Name, string Value) in NoLiveNetwork.ChildEnvironment())
            {
                Info.Environment[Name] = Value;
            }
            using Process Child = Process.Start(Info)!;
            string[] Lines = Child.StandardOutput.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries);
            Child.WaitForExit(10000);
            Assert.That(Lines, Has.Length.EqualTo(5));
            Assert.That(Lines[..4], Is.EqualTo(new[] { "net", "pid", "user", "mnt" }.Select(K => Namespace(Environment.ProcessId, K)).ToArray()), "its namespaces are this test's");
            string Expected = string.Join(" ", new[] { "DOTNET_CLI_TELEMETRY_OPTOUT", "AVALONIA_TELEMETRY_OPTOUT", "DOTNET_SDK_VULNERABILITY_CHECK_DISABLE", "CAMPERTRON_TEST_CONTAINED" }
                .Select(N => Environment.GetEnvironmentVariable(N) is { Length: > 0 } V ? V : "unset"));
            Assert.That(Lines[4], Is.EqualTo(Expected), "it inherits this process's opt-outs");
            if (Environment.GetEnvironmentVariable("CAMPERTRON_TEST_CONTAINED") == "1")
            {
                Assert.That(Lines[4], Is.EqualTo("1 1 true 1"), "inside the containment: .NET's and Avalonia's telemetry and the SDK's check off");
            }
        }
    }

    // TD-75 (§EU, D153): inside .github/test-network/run-contained.sh (CAMPERTRON_TEST_CONTAINED=1), that the run is contained:
    // no interface but loopback and the dropping dummy (ctn0), the default routes into the dummy only, none of the host's
    // daemons reachable through /run, no session bus, no proxy, .NET's and Avalonia's telemetry and the SDK's check off, this
    // process in the containment's PID namespace as an ordinary user. Where CI requires the containment
    // (CAMPERTRON_REQUIRE_CONTAINMENT=1, ci.yml's contained step) a run outside it fails here; elsewhere (a run outside the
    // script, release.yml's verify job) it says so.
    public class ContainmentTests
    {
        [Test]
        public void TheRun_IsContained_OnlyLoopbackAndTheDroppingDummy_NoHostDaemon_NoProxy()
        {
            if (Environment.GetEnvironmentVariable("CAMPERTRON_TEST_CONTAINED") != "1")
            {
                if (Environment.GetEnvironmentVariable("CAMPERTRON_REQUIRE_CONTAINMENT") == "1")
                {
                    Assert.Fail("CI requires the containment (CAMPERTRON_REQUIRE_CONTAINMENT=1), and this run is outside .github/test-network/run-contained.sh (TD-75).");
                }
                Assert.Ignore("Not run inside .github/test-network/run-contained.sh: the operating system's containment is the local procedure's (TD-75).");
            }
            // this process's own network namespace's interfaces (/proc/net is the namespace's; /sys may be the host's)
            string[] Interfaces = File.ReadLines("/proc/net/dev").Skip(2).Select(L => L.Split(':')[0].Trim()).OrderBy(N => N, StringComparer.Ordinal).ToArray();
            Assert.That(Interfaces, Is.EqualTo(new[] { "ctn0", "lo" }));
            List<string[]> Routes = File.ReadLines("/proc/net/route").Skip(1).Select(L => L.Split('\t', StringSplitOptions.TrimEntries)).ToList();
            Assert.That(Routes.Where(R => R[1] == "00000000").Select(R => R[0]), Is.All.EqualTo("ctn0"), "IPv4's default route only into the dummy");
            List<string[]> Routes6 = File.ReadLines("/proc/net/ipv6_route").Select(L => L.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToList();
            // the kernel's own unreachable catch-all on lo (RTF_REJECT, 0x0200) leads nowhere
            Assert.That(Routes6.Where(R => R[0] == new string('0', 32) && R[1] == "00" && (System.Convert.ToInt32(R[8], 16) & 0x0200) == 0).Select(R => R[9]),
                Is.EqualTo(new[] { "ctn0" }), "IPv6's default route only into the dummy");
            foreach (string Daemon in new[] { "/run/systemd/resolve", "/run/dbus", "/run/docker.sock", "/run/avahi-daemon", "/run/nscd" })
            {
                Assert.That(File.Exists(Daemon) || Directory.Exists(Daemon), Is.False, Daemon + " is out of reach");
            }
            foreach (string Name in ChromeLaunch.ProxyVariables)
            {
                Assert.That(Environment.GetEnvironmentVariable(Name), Is.Null, Name);
            }
            Assert.That(Environment.GetEnvironmentVariable("DOTNET_CLI_TELEMETRY_OPTOUT"), Is.EqualTo("1"));
            Assert.That(Environment.GetEnvironmentVariable("AVALONIA_TELEMETRY_OPTOUT"), Is.EqualTo("1"));
            // the literal value the SDK reads: "1" would leave its periodic check on (D153)
            Assert.That(Environment.GetEnvironmentVariable("DOTNET_SDK_VULNERABILITY_CHECK_DISABLE"), Is.EqualTo("true"));
            // the SDK's background check for workload updates, which asks api.nuget.org from a build (CI run 453)
            Assert.That(Environment.GetEnvironmentVariable("DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE"), Is.EqualTo("true"));
            Assert.That(Environment.GetEnvironmentVariable("DBUS_SESSION_BUS_ADDRESS"), Is.Null);
            Assert.That(Directory.Exists("/run/user") ? Directory.EnumerateFileSystemEntries("/run/user", "bus", SearchOption.AllDirectories) : Enumerable.Empty<string>(),
                Is.Empty, "no session bus in the runtime folder");
            // the containment's PID namespace: its first process is the containment's own shell, and this one runs as the
            // invoking user, not root
            Assert.That(File.ReadAllText("/proc/1/cmdline").Split('\0')[0], Does.EndWith("bash"), "PID 1 is the containment's shell");
            Assert.That(File.ReadAllText("/proc/self/status"), Does.Not.Match(@"(?m)^Uid:\s+0\s"), "not root");
        }
    }
}
