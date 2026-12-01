using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using CampertronWebTests;

// The web suite never reaches beyond loopback (TD-01's rule, the unit and GUI suites' NoLiveNetwork; since TD-75, §EU). This
// assembly-wide fixture is in force from before the first test until after the last:
// - every HttpClient of the test process (the tests' own, the web UI the tests host, the stand-ins) gets a proxy that lets
//   only loopback through and records anything else, which goes to the sink below and is refused;
// - every console the tests start (ConsoleProcess, WebProcessTests) has HTTP_PROXY, HTTPS_PROXY and ALL_PROXY pointing at the
//   sink, NO_PROXY naming loopback only, so a request of its own beyond loopback is recorded the same way;
// - the sink is a listener on 127.0.0.1 that records what was asked for (the method and the host and port only) and answers
//   502: it forwards nothing, so it is no proxy; it is the tests' own code, no package;
// - every Chrome the tests start reads its own NetLog when it ends (ChromeNetLog, BrowserNetwork).
// When the run ends it writes its evidence (browser-network-evidence.json in the test's work directory: counts, endpoint
// kinds, residuals and violations, sanitized) and fails the run on any record beyond loopback. The operating-system
// containment around a local run is the maintainers' procedure (tools/run-contained.sh), not this fixture's.
[SetUpFixture]
public class NoLiveNetwork
{
    internal static readonly ConcurrentQueue<string> Reached = new ConcurrentQueue<string>();
    internal static readonly ConcurrentQueue<string> Sunk = new ConcurrentQueue<string>();
    private static TcpListener? Sink;
    private static CancellationTokenSource? Stopping;
    private IWebProxy? OriginalProxy;
    internal static string ChromeVersion { get; private set; } = "none";

    // the sink's address, for a child's environment
    internal static string SinkUrl => "http://127.0.0.1:" + ((IPEndPoint)Sink!.LocalEndpoint).Port.ToString(System.Globalization.CultureInfo.InvariantCulture);

    // what a console the tests start gets in its environment
    internal static IEnumerable<(string Name, string Value)> ChildEnvironment()
    {
        foreach (string Name in new[] { "HTTP_PROXY", "HTTPS_PROXY", "ALL_PROXY", "http_proxy", "https_proxy", "all_proxy" })
        {
            yield return (Name, SinkUrl);
        }
        foreach (string Name in new[] { "NO_PROXY", "no_proxy" })
        {
            yield return (Name, "127.0.0.1,localhost,::1");
        }
    }

    [OneTimeSetUp]
    public void Guard()
    {
        Sink = new TcpListener(IPAddress.Loopback, 0);
        Sink.Start();
        Stopping = new CancellationTokenSource();
        _ = Task.Run(() => Serve(Sink, Stopping.Token));
        OriginalProxy = HttpClient.DefaultProxy;
        HttpClient.DefaultProxy = new LoopbackOnly();
    }

    private static async Task Serve(TcpListener Listener, CancellationToken Token)
    {
        while (!Token.IsCancellationRequested)
        {
            TcpClient Client;
            try
            {
                Client = await Listener.AcceptTcpClientAsync(Token);
            }
            catch (Exception Ended) when (Ended is OperationCanceledException or ObjectDisposedException or SocketException)
            {
                return;
            }
            _ = Task.Run(async () =>
            {
                using (Client)
                {
                    try
                    {
                        NetworkStream Stream = Client.GetStream();
                        var Buffer = new byte[2048];
                        int Read = await Stream.ReadAsync(Buffer, Token).AsTask().WaitAsync(TimeSpan.FromSeconds(5), Token);
                        Sunk.Enqueue(RequestLine(Encoding.Latin1.GetString(Buffer, 0, Read)));
                        await Stream.WriteAsync("HTTP/1.1 502 Bad Gateway\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"u8.ToArray(), Token);
                    }
                    catch (Exception Ended) when (Ended is IOException or OperationCanceledException or TimeoutException or SocketException or ObjectDisposedException)
                    {
                        Sunk.Enqueue("an attempt that sent no request line");
                    }
                }
            });
        }
    }

    // a request line, sanitized: the method and the host and port asked for ("CONNECT example.com:443", "GET example.com:80")
    internal static string RequestLine(string Received)
    {
        string Line = Received.Split("\r\n")[0];
        string[] Parts = Line.Split(' ');
        if (Parts.Length < 2)
        {
            return "an attempt without a request line";
        }
        string Target = Parts[1];
        if (Uri.TryCreate(Target, UriKind.Absolute, out Uri? Address) && Address.Host.Length > 0)
        {
            Target = Address.Host + ":" + Address.Port.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
        else
        {
            int Cut = Target.IndexOfAny(new[] { '/', '?', '#' });
            Target = Cut < 0 ? Target : Target[..Cut];
        }
        return Parts[0] + " " + Target;
    }

    [OneTimeTearDown]
    public void Check()
    {
        HttpClient.DefaultProxy = OriginalProxy!;
        Stopping?.Cancel();
        Sink?.Stop();
        Sink?.Dispose();
        Stopping?.Dispose();
        var Evidence = new Dictionary<string, object?>
        {
            ["chromeVersion"] = ChromeVersion,
            ["chromeVersionsInNetLogs"] = BrowserNetwork.Versions,
            ["chromeResidualFirstAfterStartMsLatest"] = BrowserNetwork.LatestFirstAfterStart,
            ["chromeInstances"] = BrowserNetwork.Instances,
            ["chromeLogsCutShort"] = BrowserNetwork.Incomplete,
            ["chromeRequestsCancelledAtClose"] = BrowserNetwork.Cancelled,
            ["chromeResidual"] = BrowserNetwork.Residual,
            ["chromeLoopbackKinds"] = BrowserNetwork.Loopback,
            ["chromeViolations"] = BrowserNetwork.Violations,
            ["dotnetReached"] = Reached.ToArray(),
            ["sinkRecorded"] = Sunk.ToArray()
        };
        File.WriteAllText(Path.Join(TestContext.CurrentContext.WorkDirectory, "browser-network-evidence.json"),
            JsonSerializer.Serialize(Evidence, new JsonSerializerOptions { WriteIndented = true }));
        Assert.That(BrowserNetwork.Violations, Is.Empty, "a Chrome reached beyond loopback (TD-75)");
        Assert.That(Reached, Is.Empty, "a test reached for the network instead of a seam or a loopback stand-in: " + string.Join(", ", Reached));
        Assert.That(Sunk, Is.Empty, "a process of the tests asked for an address beyond loopback: " + string.Join(", ", Sunk));
    }

    // a test that made an attempt on purpose takes back exactly its own records; how many it took
    private static readonly object Draining = new object();

    internal static int Take(Func<string, bool> Which) => Drain(Reached, Which);

    internal static int TakeSunk(Func<string, bool> Which)
    {
        // the sink records on its own thread: its record of the attempt may come just after the answer
        var Clock = System.Diagnostics.Stopwatch.StartNew();
        int Taken;
        while ((Taken = Drain(Sunk, Which)) == 0 && Clock.Elapsed < TimeSpan.FromSeconds(5))
        {
            Thread.Sleep(20);
        }
        return Taken;
    }

    private static int Drain(ConcurrentQueue<string> Queue, Func<string, bool> Which)
    {
        lock (Draining)
        {
            var Kept = new List<string>();
            int Taken = 0;
            while (Queue.TryDequeue(out string? Each))
            {
                if (Which(Each))
                {
                    Taken++;
                }
                else
                {
                    Kept.Add(Each);
                }
            }
            foreach (string Each in Kept)
            {
                Queue.Enqueue(Each);
            }
            return Taken;
        }
    }

    // the version of the Chrome the tests found, recorded once for the evidence
    internal static void NoteChrome(string Executable)
    {
        if (ChromeVersion == "none")
        {
            ChromeVersion = ChromeLaunch.Version(Executable);
        }
    }

    private sealed class LoopbackOnly : IWebProxy
    {
        public ICredentials? Credentials { get; set; }
        public Uri GetProxy(Uri Destination) => new Uri(SinkUrl + "/");
        public bool IsBypassed(Uri Host)
        {
            if (Host.IsLoopback)
            {
                return true;
            }
            Reached.Enqueue(Host.Scheme + "://" + Host.Host + ":" + Host.Port.ToString(System.Globalization.CultureInfo.InvariantCulture));
            return false;
        }
    }
}
