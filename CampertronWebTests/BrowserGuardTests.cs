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
        private static (HttpListener Server, string Root) Serve()
        {
            for (int Attempt = 0; ; Attempt++)
            {
                var Probe = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
                Probe.Start();
                int Port = ((IPEndPoint)Probe.LocalEndpoint).Port;
                Probe.Stop();
                var Server = new HttpListener();
                string Root = "http://127.0.0.1:" + Port.ToString(CultureInfo.InvariantCulture) + "/";
                Server.Prefixes.Add(Root);
                try
                {
                    Server.Start();
                }
                catch (HttpListenerException) when (Attempt < 5)
                {
                    continue;
                }
                _ = Task.Run(async () =>
                {
                    while (Server.IsListening)
                    {
                        HttpListenerContext Context;
                        try
                        {
                            Context = await Server.GetContextAsync();
                        }
                        catch (Exception Ended) when (Ended is HttpListenerException or ObjectDisposedException or InvalidOperationException)
                        {
                            return;
                        }
                        byte[] Page = "<!doctype html><title>synthetic</title><p>synthetic page</p><textarea>synthetic text</textarea>"u8.ToArray();
                        Context.Response.ContentType = "text/html";
                        Context.Response.ContentLength64 = Page.Length;
                        await Context.Response.OutputStream.WriteAsync(Page);
                        Context.Response.Close();
                    }
                });
                return (Server, Root);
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
            (HttpListener Server, string Root) = Serve();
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
                Server.Stop();
                Server.Close();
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
            Assert.That(BrowserNetwork.Violations.Count(V => V.StartsWith(Instance + ": ", StringComparison.Ordinal)), Is.GreaterThan(0));
            // the attempt was this test's own: taken back, so the run's own check does not fail for it
            BrowserNetwork.Forget(Instance);
            Assert.That(Directory.Exists(B.Folder), Is.False);
        }

        // a process of this instance that outlives its browser (D109's leak: here another Chrome started inside the instance's
        // folder, not a child of it) is stopped when the instance ends, and its own NetLog is judged too
        [Test]
        public async Task AProcessOfThisInstanceThatOutlivesItsBrowser_IsStoppedWithIt_AndItsNetLogJudged()
        {
            Chrome.Require();
            int Read = BrowserNetwork.Instances;
            Chrome B = await Chrome.Start();
            (string Folder, string? Binaries) = (B.Folder, B.Binaries);
            string Straggler = Path.Join(Folder, "straggler");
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
            Assert.That(Chrome.ProcessesOf(Straggler, Binaries), Is.Not.Empty, "the straggler runs, a process of this instance (its folder is inside)");
            await B.DisposeAsync();
            Assert.That(Other.WaitForExit(5000), Is.True, "the straggler was stopped");
            Assert.That(Chrome.ProcessesOf(Folder, Binaries), Is.Empty);
            Assert.That(Directory.Exists(Folder), Is.False);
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

        [Test]
        public async Task AChromeKilledAtOnce_LeavesNothing_AndItsLogIsStillRead_WholeOrCut()
        {
            Chrome.Require();
            int Read = BrowserNetwork.Instances;
            int Cut = BrowserNetwork.Incomplete;
            // the browser's own process alone, at once (SIGKILL): the harness stops what it left
            Chrome B = await Chrome.Start();
            (string Folder, string? Binaries) = (B.Folder, B.Binaries);
            await B.Open("about:blank");
            using (Process Main = Process.GetProcessById(B.Pid))
            {
                Main.Kill(entireProcessTree: false);
                Main.WaitForExit(5000);
            }
            await B.DisposeAsync();
            Assert.That(Chrome.ProcessesOf(Folder, Binaries), Is.Empty, "its children were stopped");
            Assert.That(Directory.Exists(Folder), Is.False, "its folder is gone");
            // the whole tree at once: its network service never ends its NetLog, which is read as far as it was written
            Chrome C = await Chrome.Start();
            (Folder, Binaries) = (C.Folder, C.Binaries);
            await C.Open("about:blank");
            using (Process Main = Process.GetProcessById(C.Pid))
            {
                Main.Kill(entireProcessTree: true);
                Main.WaitForExit(5000);
            }
            await C.DisposeAsync();
            Assert.That(Chrome.ProcessesOf(Folder, Binaries), Is.Empty);
            Assert.That(Directory.Exists(Folder), Is.False);
            Assert.That(BrowserNetwork.Instances, Is.EqualTo(Read + 2), "both logs were read");
            Assert.That(BrowserNetwork.Incomplete, Is.GreaterThan(Cut), "the cut one too");
        }
    }

    // TD-75 (§EU): inside .github/test-network/run-contained.sh only (CAMPERTRON_TEST_CONTAINED=1), that the run is contained:
    // no interface but loopback and the dropping dummy (ctn0), the default routes into the dummy only, none of the host's
    // daemons reachable through /run, no proxy and .NET's telemetry off. Elsewhere (CI, a run outside the script) it says so.
    public class ContainmentTests
    {
        [Test]
        public void TheRun_IsContained_OnlyLoopbackAndTheDroppingDummy_NoHostDaemon_NoProxy()
        {
            if (Environment.GetEnvironmentVariable("CAMPERTRON_TEST_CONTAINED") != "1")
            {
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
        }
    }
}
