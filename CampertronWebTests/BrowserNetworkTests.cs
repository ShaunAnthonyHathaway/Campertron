using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace CampertronWebTests
{
    // TD-75 (§EU): the web suite's browser and its network, without a browser. How the browser is started (ChromeLaunch: the
    // hardened switches, the instance's own profile, home and data, no proxy, its own NetLog), that nothing else in the suite
    // starts one, how its NetLog is judged (ChromeNetLog: loopback in policy; DNS, a proxy, a socket or a request beyond it a
    // violation, attempted or not; the documented residual only when refused by the resolver rule) and the suite's sink for
    // the processes the tests start. Synthetic logs only; nothing here reaches beyond loopback.
    public class BrowserNetworkTests
    {
        private static string NewFolder() => Path.Join(Path.GetTempPath(), "CampertronChromeLaunch-" + Guid.NewGuid().ToString("N"));

        private static string Value(ProcessStartInfo Info, string Switch) =>
            Info.ArgumentList.Single(A => A.StartsWith(Switch + "=", StringComparison.Ordinal))[(Switch.Length + 1)..];

        // ---- the launch ----

        [Test]
        public void TheLaunch_HasEveryHardeningSwitchOnce_AndNoForbiddenOne()
        {
            string Folder = NewFolder();
            try
            {
                ProcessStartInfo Info = ChromeLaunch.Info("/bin/true", Folder, 0, "--window-size=800,600", "about:blank");
                List<string> Arguments = Info.ArgumentList.ToList();
                foreach (string Required in new[] { "--no-proxy-server", "--host-resolver-rules=MAP * ~NOTFOUND , EXCLUDE 127.0.0.1", "--disable-background-networking",
                    "--disable-component-update", "--disable-sync", "--disable-breakpad", "--disable-crash-reporter", "--disable-domain-reliability",
                    "--disable-client-side-phishing-detection", "--no-first-run", "--no-default-browser-check", "--metrics-recording-only",
                    "--disable-default-apps", "--disable-extensions", "--remote-debugging-port=0", "--headless=new" })
                {
                    Assert.That(Arguments.Count(A => A == Required), Is.EqualTo(1), Required);
                }
                Assert.That(Value(Info, "--disable-features").Split(','), Does.Contain("NetworkTimeServiceQuerying").And.Contain("AimServerRequestOnStartupEnabled"));
                // each switch once, whatever its value
                List<string> Names = Arguments.Where(A => A.StartsWith("--", StringComparison.Ordinal)).Select(A => A.Split('=')[0]).ToList();
                Assert.That(Names, Is.Unique, "no switch given twice (Chrome takes the last)");
                foreach (string Forbidden in ChromeLaunch.Forbidden)
                {
                    Assert.That(Arguments.Where(A => A == Forbidden || A.StartsWith(Forbidden + "=", StringComparison.Ordinal)), Is.Empty, Forbidden);
                }
                // its only page is about:blank: no address, loopback or not, is given at its start
                Assert.That(Arguments.Where(A => !A.StartsWith("--", StringComparison.Ordinal)), Is.EqualTo(new[] { "about:blank" }));
                Assert.That(() => ChromeLaunch.Info("/bin/true", Folder, 1, "https://example.com/"), Throws.ArgumentException, "an external address at its start");
                Assert.That(() => ChromeLaunch.Info("/bin/true", Folder, 1, "--proxy-server=http://127.0.0.1:9"), Throws.ArgumentException, "a switch of the caller's own");
            }
            finally
            {
                Directory.Delete(Folder, true);
            }
        }

        [Test]
        public void TheLaunch_KeepsTheProfileHomeAndDataInTheInstancesFolder_WithItsPreferencesAndNoProxy()
        {
            string Folder = NewFolder();
            string[] Proxies = ChromeLaunch.ProxyVariables;
            var Before = Proxies.ToDictionary(N => N, Environment.GetEnvironmentVariable);
            try
            {
                foreach (string Name in Proxies)
                {
                    Environment.SetEnvironmentVariable(Name, "http://127.0.0.1:9");
                }
                ProcessStartInfo Info = ChromeLaunch.Info("/bin/true", Folder, 0, "about:blank");
                string Profile = Value(Info, "--user-data-dir");
                Assert.That(Profile, Is.EqualTo(Path.Join(Folder, "profile")));
                Assert.That(Value(Info, "--log-net-log"), Is.EqualTo(Path.Join(Folder, "netlog-0.json")));
                string Home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                foreach (string Name in new[] { "HOME", "XDG_CONFIG_HOME", "XDG_CACHE_HOME", "XDG_DATA_HOME" })
                {
                    Assert.That(Info.Environment[Name], Does.StartWith(Folder + Path.DirectorySeparatorChar), Name);
                }
                Assert.That(Info.ArgumentList.Concat(Info.Environment.Values.Where(V => V != null).Select(V => V!)).Where(V => V.Contains(Path.Join(Home, ".config", "google-chrome"), StringComparison.Ordinal)),
                    Is.Empty, "never the user's own profile");
                foreach (string Name in Proxies)
                {
                    Assert.That(Info.Environment.ContainsKey(Name), Is.False, Name + " is not inherited");
                }
                using (JsonDocument Prefs = JsonDocument.Parse(File.ReadAllText(Path.Join(Profile, "Default", "Preferences"))))
                {
                    Assert.That(Prefs.RootElement.GetProperty("safebrowsing").GetProperty("enabled").GetBoolean(), Is.False);
                    Assert.That(Prefs.RootElement.GetProperty("browser").GetProperty("enable_spellchecking").GetBoolean(), Is.False);
                    // the error pages' web service, whose DNS probe asks Google's public DNS directly (D153, CI run 454)
                    Assert.That(Prefs.RootElement.GetProperty("alternate_error_pages").GetProperty("enabled").GetBoolean(), Is.False);
                }
                // a restarted instance keeps the profile the browser wrote, and gets a log of its own
                File.WriteAllText(Path.Join(Profile, "Default", "Preferences"), "{\"kept\":true}");
                ProcessStartInfo Again = ChromeLaunch.Info("/bin/true", Folder, 1, "about:blank");
                Assert.That(File.ReadAllText(Path.Join(Profile, "Default", "Preferences")), Is.EqualTo("{\"kept\":true}"));
                Assert.That(Value(Again, "--log-net-log"), Is.EqualTo(Path.Join(Folder, "netlog-1.json")));
                // nothing of the tests' secrets is in the command or its environment
                string Everything = string.Join("\n", Info.ArgumentList.Concat(Info.Environment.Select(E => E.Key + "=" + E.Value)));
                Assert.That(Everything, Does.Not.Contain(WebTestHost.Password));
            }
            finally
            {
                foreach ((string Name, string? Value_) in Before)
                {
                    Environment.SetEnvironmentVariable(Name, Value_);
                }
                Directory.Delete(Folder, true);
            }
        }

        // nothing in the suite starts a browser but ChromeLaunch, names a forbidden switch, or brings another browser or driver
        [Test]
        public void OnlyChromeLaunch_StartsABrowser_AndNoSourceNamesAForbiddenSwitchOrAnotherBrowser()
        {
            string Root = Path.GetFullPath(Path.Join(AppContext.BaseDirectory, "..", "..", "..", ".."));
            string[] Sources = Directory.GetFiles(Path.Join(Root, "CampertronWebTests"), "*.cs");
            Assert.That(Sources, Has.Length.GreaterThan(30), "the suite's sources were found");
            foreach (string Source in Sources)
            {
                string Name = Path.GetFileName(Source);
                string Text = File.ReadAllText(Source);
                if (Name == "ChromeLaunch.cs")
                {
                    continue;
                }
                Assert.That(Regex.IsMatch(Text, @"new ProcessStartInfo\((Chrome\.Require\(\)|Executable)\)"), Is.False, Name + ": a browser started without ChromeLaunch");
                if (Name == "BrowserNetworkTests.cs")
                {
                    // this test names them to check them
                    continue;
                }
                Assert.That(Text, Does.Not.Contain("--headless").And.Not.Contain("--user-data-dir").And.Not.Contain("--host-resolver-rules"), Name + ": a browser's own switches");
                foreach (string Forbidden in ChromeLaunch.Forbidden)
                {
                    Assert.That(Text, Does.Not.Contain(Forbidden + "\"").And.Not.Contain(Forbidden + "="), Name + ": " + Forbidden);
                }
                Assert.That(Regex.IsMatch(Text, @"(?i)\b(firefox|geckodriver|chromedriver|webkit|minibrowser|playwright|selenium|puppeteer)\b"), Is.False,
                    Name + ": another browser or driver needs a launcher and a guard of its own first (TD-75)");
            }
        }

        // ---- the NetLog ----

        private static readonly Dictionary<string, int> Types = new()
        {
            ["REQUEST_ALIVE"] = 1, ["URL_REQUEST_START_JOB"] = 2, ["TCP_CONNECT_ATTEMPT"] = 3, ["UDP_CONNECT"] = 4, ["UDP_BYTES_SENT"] = 5,
            ["HOST_RESOLVER_MANAGER_REQUEST"] = 6, ["DNS_TRANSACTION"] = 7, ["PROXY_RESOLUTION_SERVICE_RESOLVED_PROXY_LIST"] = 8,
            ["PROXY_CONFIG_CHANGED"] = 9, ["TCP_CONNECT"] = 10, ["HOST_RESOLVER_SYSTEM_TASK"] = 11, ["HTTP_STREAM_JOB_CONTROLLER"] = 12,
            ["CANCELLED"] = 13, ["URL_REQUEST_DELEGATE_CONNECTED"] = 14, ["HTTP_TRANSACTION_SEND_REQUEST"] = 15, ["URL_REQUEST_JOB_BYTES_READ"] = 16,
            ["SOCKET_ALIVE"] = 17
        };

        // the source types the judge reads (a URL request; the probe's UDP socket and the host resolver's probe socket)
        private static readonly Dictionary<string, int> SourceTypes = new() { ["URL_REQUEST"] = 1, ["UDP_SOCKET"] = 2, ["UDP_CLIENT_SOCKET"] = 3 };

        // a synthetic NetLog as Chrome writes one: its constants (the event and source types, the clock's offset, the browser's
        // command line and version) and its events, each at the log's clock (milliseconds; Now moves it)
        private sealed class Log
        {
            internal const long Offset = 1_795_000_000_000;
            private readonly List<object> Events = new();
            internal long Now = 5_000;

            internal Log At(long Milliseconds)
            {
                Now = Milliseconds;
                return this;
            }

            internal Log Add(string Type, int Source, int Phase, object? Params = null, int SourceType = 1)
            {
                Events.Add(new Dictionary<string, object?> { ["type"] = Types[Type], ["source"] = new { id = Source, type = SourceType }, ["phase"] = Phase, ["time"] = Now.ToString(System.Globalization.CultureInfo.InvariantCulture), ["params"] = Params });
                return this;
            }

            internal Log Request(int Source, string Url, string Annotation, int Error) =>
                Begin(Source, Url, Annotation).Add("REQUEST_ALIVE", Source, 2, new { net_error = Error });

            internal Log Begin(int Source, string Url, string Annotation) => Add("REQUEST_ALIVE", Source, 1, new { url = Url, traffic_annotation = Annotation });

            // a residual request as Chrome 155 makes it: its URL with its query's parameters (values made up), its start job's
            // method, initiator (none: the browser's own service), load flags and type; then its end, refused unless Error is null
            internal Log Residual(int Source, ChromeNetLog.ResidualRequest Of, int? Error = -105, string? Url = null, string? Annotation = null,
                string? Method = null, int? LoadFlags = null, string Initiator = ChromeNetLog.BrowserInitiated, string[]? Query = null)
            {
                string[] Names = Query ?? Of.Query;
                string Address = (Url ?? Of.Url) + (Names.Length == 0 ? string.Empty : "?" + string.Join("&", Names.Select(N => N + "=v")));
                Begin(Source, Address, Annotation ?? Of.Annotation);
                Add("URL_REQUEST_START_JOB", Source, 1, new { method = Method ?? Of.Method, initiator = Initiator, load_flags = LoadFlags ?? Of.LoadFlags, request_type = "other", url = Address });
                return Error is int Refusal ? Add("REQUEST_ALIVE", Source, 2, new { net_error = Refusal }) : this;
            }

            // the host resolver's probe: a UDP socket of the probe socket's, connecting to the one address
            internal Log Probe(int Source, string Address = ChromeNetLog.Probe, string Dependency = "UDP_CLIENT_SOCKET") =>
                Add("SOCKET_ALIVE", Source, 1, new { source_dependency = new { id = Source + 1000, type = SourceTypes[Dependency] } }, SourceTypes["UDP_SOCKET"])
                    .Add("UDP_CONNECT", Source, 1, new { address = Address }, SourceTypes["UDP_SOCKET"]);

            // an end as Chrome writes it for a success or a cancel: no error
            internal Log End(int Source) => Add("REQUEST_ALIVE", Source, 2);

            // the moment the harness closed the browser, in the log's clock
            internal static DateTimeOffset Closed(long Milliseconds) => DateTimeOffset.FromUnixTimeMilliseconds(Offset + Milliseconds);

            internal string Text(bool Whole = true, bool Hardened = true, string Version = "155.0.8059.39")
            {
                string CommandLine = "/opt/google/chrome/chrome " + string.Join(" ", Hardened ? ChromeLaunch.Hardening : ChromeLaunch.Hardening.Skip(1))
                    + " --user-data-dir=/tmp/CampertronChrome-synthetic/profile about:blank";
                var Constants = new { logEventTypes = Types, logSourceType = SourceTypes, timeTickOffset = Offset, clientInfo = new { command_line = CommandLine, version = Version } };
                string Json = JsonSerializer.Serialize(new { constants = Constants, events = Events });
                // as Chrome leaves it when killed: the events so far, no end
                return Whole ? Json : Json[..^2] + ",";
            }

            // the log as Chrome has it on disk while it runs, and so after a kill (TD-83): its head ending with the line that
            // opens its events, then each whole event on a line of its own that ends with a comma, then whatever was being
            // written (Tail)
            internal string OnDisk(string Tail = "")
            {
                string Whole = Text();
                string Head = Whole[..Whole.IndexOf(",\"events\":[", StringComparison.Ordinal)] + ",\n\"events\": [\n";
                return Head + string.Concat(Events.Select(Event => JsonSerializer.Serialize(Event) + ",\n")) + Tail;
            }

            // the log as Chrome ends it (TD-89): the comma after its last event replaced by the events' "]" (without events, the
            // "]" after the head), then, when it has polled data, ",\n\"polledData\": " with it and a line's end, then the log's
            // last "}" and a line's end
            internal string Ended(string? PolledData) =>
                (Events.Count == 0 ? OnDisk() : OnDisk()[..^2]) + "]" + (PolledData == null ? string.Empty : ",\n\"polledData\": " + PolledData + "\n") + "}\n";
        }

        [Test]
        public void TheNetLog_AllowsLoopback_OnIPv4AndIPv6()
        {
            ChromeNetLogReport Report = ChromeNetLog.Parse(new Log()
                .Request(1, "http://127.0.0.1:5000/results?handler=view", "63171670", 0)
                .Add("TCP_CONNECT_ATTEMPT", 2, 1, new { address = "127.0.0.1:5000" })
                .Request(3, "http://[::1]:5001/", "63171670", 0)
                .Add("TCP_CONNECT", 4, 1, new { address_list = new[] { "[::1]:5001" } })
                .Add("UDP_CONNECT", 5, 1, new { address = "127.0.0.1:443" })
                .Add("HOST_RESOLVER_MANAGER_REQUEST", 6, 1, new { host = "http://127.0.0.1:5000" })
                .Add("HOST_RESOLVER_MANAGER_REQUEST", 7, 1, new { host = "https://~notfound" })
                .Add("PROXY_RESOLUTION_SERVICE_RESOLVED_PROXY_LIST", 8, 0, new { proxy_info = "DIRECT" })
                .Add("PROXY_CONFIG_CHANGED", 9, 0, new { new_config = new { } })
                .Add("HTTP_STREAM_JOB_CONTROLLER", 10, 1, new { url = "https://www.example.com/" })
                .Text());
            Assert.That(Report.Violations, Is.Empty);
            Assert.That(Report.Complete, Is.True);
            Assert.That(Report.Loopback, Is.EquivalentTo(new[] { "http 127.0.0.1:5000", "tcp 127.0.0.1:5000", "http [::1]:5001", "tcp [::1]:5001", "udp 127.0.0.1:443" }));
        }

        [TestCase("TCP_CONNECT_ATTEMPT", "{\"address\":\"93.184.216.34:443\"}", "a TCP connect to 93.184.216.34:443", TestName = "A public IPv4 connect")]
        [TestCase("TCP_CONNECT_ATTEMPT", "{\"address\":\"[2001:db8::1]:443\"}", "a TCP connect to [2001:db8::1]:443", TestName = "A public IPv6 connect")]
        [TestCase("TCP_CONNECT", "{\"address_list\":[\"192.168.1.7:80\"]}", "a TCP connect to 192.168.1.7:80", TestName = "A LAN connect")]
        [TestCase("UDP_CONNECT", "{\"address\":\"8.8.8.8:53\"}", "a UDP connect to 8.8.8.8:53", TestName = "A UDP connect beyond loopback")]
        [TestCase("DNS_TRANSACTION", "{}", "a name resolution by DNS or the system (DNS_TRANSACTION)", TestName = "A DNS transaction")]
        [TestCase("HOST_RESOLVER_SYSTEM_TASK", "{}", "a name resolution by DNS or the system (HOST_RESOLVER_SYSTEM_TASK)", TestName = "A system resolution")]
        [TestCase("HOST_RESOLVER_MANAGER_REQUEST", "{\"host\":\"https://campertron.example\"}", "a host name resolved: https://campertron.example", TestName = "A name resolved")]
        [TestCase("PROXY_RESOLUTION_SERVICE_RESOLVED_PROXY_LIST", "{\"proxy_info\":\"PROXY 10.0.0.1:3128\"}", "a proxy used (PROXY 10.0.0.1:3128)", TestName = "A proxy used")]
        [TestCase("PROXY_CONFIG_CHANGED", "{\"new_config\":{\"pac_url\":\"http://wpad/wpad.dat\"}}", "a proxy configured (pac_url)", TestName = "A PAC file configured")]
        [TestCase("PROXY_CONFIG_CHANGED", "{\"new_config\":{\"auto_detect\":true}}", "a proxy configured (auto_detect)", TestName = "WPAD configured")]
        public void TheNetLog_FindsEveryAttemptBeyondLoopback(string Type, string ParamsJson, string Expected)
        {
            object? Params = JsonSerializer.Deserialize<JsonElement>(ParamsJson);
            ChromeNetLogReport Report = ChromeNetLog.Parse(new Log().Add(Type, 1, 1, Params).Text());
            Assert.That(Report.Violations, Is.EqualTo(new[] { Expected }));
        }

        [Test]
        public void TheNetLog_CountsAFailedRequestBeyondLoopback_AndDescribesItWithoutItsQueryOrCredentials()
        {
            ChromeNetLogReport Report = ChromeNetLog.Parse(new Log()
                .Request(1, "https://user:secret-pass@campertron.example/path?token=cnry-1#x", "999", -105)
                .Request(2, "ws://campertron.example:8080/socket", "998", -102).Text());
            Assert.That(Report.Violations, Has.Count.EqualTo(2));
            Assert.That(Report.Violations[0], Is.EqualTo("a request to https://campertron.example/path (traffic annotation 999, net error -105)"), "refused at once is still an attempt");
            Assert.That(string.Join(" ", Report.Violations), Does.Not.Contain("token").And.Not.Contain("cnry").And.Not.Contain("secret-pass").And.Not.Contain("user:"));
        }

        // the browser's start, a residual's whole life and the close, as one log: the four documented attempts, each refused
        // inside the browser (or the update check cancelled by the close), at the times Chrome 155 makes them (§EV)
        private static Log Documented(bool UpdateCancelledAtClose = false)
        {
            ChromeNetLog.ResidualRequest[] R = ChromeNetLog.Residuals;
            var Log_ = new Log().At(5_000).Add("SOCKET_ALIVE", 99, 1);
            Log_.At(5_040).Residual(1, R[0]).At(5_050).Probe(2);
            if (UpdateCancelledAtClose)
            {
                Log_.At(5_090).Residual(3, R[2], Error: null);
            }
            else
            {
                Log_.At(5_090).Residual(3, R[2]);
            }
            Log_.At(5_900).Residual(4, R[0]).At(6_800).Probe(5).At(7_100).Residual(6, R[1]).At(8_800).Residual(7, R[0]);
            if (UpdateCancelledAtClose)
            {
                Log_.At(9_020).Add("CANCELLED", 3, 0).End(3);
            }
            return Log_.At(9_050);
        }

        [Test]
        public void TheNetLog_RecordsTheFourDocumentedAttempts_ExactlyAsDocumented_AndNothingElse()
        {
            ChromeNetLogReport Report = ChromeNetLog.Parse(Documented().Text(), Log.Closed(9_000));
            Assert.That(Report.Violations, Is.Empty);
            ChromeNetLog.ResidualRequest[] R = ChromeNetLog.Residuals;
            Assert.That(Report.Residual, Is.EqualTo(new SortedDictionary<string, int>(StringComparer.Ordinal)
            {
                [R[0].What + ": " + R[0].Url + ChromeNetLog.Refused] = 3,
                [R[1].What + ": " + R[1].Url + ChromeNetLog.Refused] = 1,
                [R[2].What + ": " + R[2].Url + ChromeNetLog.Refused] = 1,
                [ChromeNetLog.ProbeWhat] = 2
            }));
            Assert.That(Report.FirstAfterStart[R[1].What], Is.EqualTo(2_100), "when each first began after the browser's start");
            Assert.That(Report.Version, Is.EqualTo("155.0.8059.39"));
            // the close cancelled the update check (CI run 448): from the moment the harness closed it, before it connected
            ChromeNetLogReport Closed = ChromeNetLog.Parse(Documented(UpdateCancelledAtClose: true).Text(), Log.Closed(9_000));
            Assert.That(Closed.Violations, Is.Empty);
            Assert.That(Closed.Residual.Keys, Has.Member(R[2].What + ": " + R[2].Url + ChromeNetLog.CancelledAtClose));
            Assert.That(Closed.Cancelled, Is.EqualTo(1));
            // the identities are exact: no host, domain or prefix, no other annotation
            Assert.That(ChromeNetLog.Residuals.Select(K => K.Url), Is.EqualTo(new[] { "https://accounts.google.com/ListAccounts", "https://android.clients.google.com/checkin", "https://update.googleapis.com/service/update2/json" }));
            Assert.That(ChromeNetLog.Residuals.Select(K => K.Annotation), Is.EqualTo(new[] { "35565745", "65957842", "54845618" }));
            Assert.That(ChromeNetLog.Residuals.Select(K => K.Method), Is.All.EqualTo("POST"));
            Assert.That(ChromeNetLog.Residuals.Select(K => K.LoadFlags), Is.EqualTo(new[] { 0, 64, 80 }));
            Assert.That(ChromeNetLog.Probe, Is.EqualTo("[2001:4860:4860::8888]:443"));
            Assert.That(ChromeNetLog.StartupWindow, Is.EqualTo(TimeSpan.FromSeconds(15)));
        }

        // each rule of the residual (D153), broken once: the four attempts as documented plus one that is not, which alone is
        // the violation, described without its query's values
        [TestCase("destination", "a request to https://accounts.google.example/ListAccounts (traffic annotation 35565745", TestName = "A residual's identity at another host is a new request")]
        [TestCase("path", "a request to https://accounts.google.com/ListAccounts/other", TestName = "A residual's identity at another path is a new request")]
        [TestCase("annotation", "a request to https://accounts.google.com/ListAccounts (traffic annotation 12345", TestName = "A residual's identity with another traffic annotation is a new request")]
        [TestCase("method", "its method is GET, not POST", TestName = "A residual request with another method")]
        [TestCase("query", "its query's parameters are gpsia, source, json, laf, extra", TestName = "A residual request with another query parameter")]
        [TestCase("flags", "its load flags are 1, not 0", TestName = "A residual request with other load flags")]
        [TestCase("page", "a page asked for it (its initiator is http://127.0.0.1:5000)", TestName = "A residual request a page asked for (another process's origin)")]
        [TestCase("unhardened", "from a browser not started hardened", TestName = "A residual request of a browser not started hardened")]
        [TestCase("resolved", "a host name resolved: https://accounts.google.com", TestName = "A residual request whose name was resolved")]
        [TestCase("dns", "a name resolution by DNS or the system (DNS_TRANSACTION)", TestName = "A residual request that asked DNS")]
        [TestCase("connected", "it connected or moved bytes", TestName = "A residual request that connected")]
        [TestCase("bytes", "it connected or moved bytes", TestName = "A residual request that moved bytes")]
        [TestCase("tcp", "a TCP connect to 142.250.0.1:443", TestName = "A residual request whose socket connected")]
        [TestCase("succeeded", "it ended without an error (a success)", TestName = "A residual request that succeeded")]
        [TestCase("refusedOtherwise", "it ended with net error -102", TestName = "A residual request that went further than the resolver rule")]
        [TestCase("cancelledEarly", "it was cancelled before the browser's close (an unrecognized cancellation)", TestName = "A residual request cancelled before the close")]
        [TestCase("open", "the whole log holds no outcome of it", TestName = "A residual request with no outcome in a whole log")]
        [TestCase("cut", "the log was cut short before its outcome: no evidence", TestName = "A residual request open when the log was cut short")]
        [TestCase("cutNoShape", "the log was cut short before its outcome: no evidence", TestName = "A residual request cut short before its start was logged")]
        [TestCase("late", "its first began 15.1 s after the browser's start, outside the startup window", TestName = "A residual request first after the startup window")]
        [TestCase("notRetry", "it began with no earlier one refused: not a retry", TestName = "A residual request again with no refusal before it")]
        [TestCase("afterClose", "it began after the browser's close began", TestName = "A residual request after the close began")]
        [TestCase("newRequest", "a request to https://clients2.google.com/time/1/current", TestName = "A new request of the browser's own")]
        [TestCase("otherCancelled", "a request to https://campertron.example/x", TestName = "Another request cancelled at the close")]
        [TestCase("probeSent", "out of its rule: it sent or received", TestName = "The probe that sent")]
        [TestCase("probeOther", "a UDP connect to [2001:4860:4860::8844]:443", TestName = "A probe to another address")]
        [TestCase("probeSocket", "out of its rule: not from the host resolver's probe socket", TestName = "A probe from another socket")]
        [TestCase("probeLate", "out of its rule: its first came 15.5 s after the browser's start", TestName = "A probe first after the startup window")]
        [TestCase("probeAfterClose", "out of its rule: it came after the browser's close began", TestName = "A probe after the close began")]
        [TestCase("version", "its load flags are 16, not 80", TestName = "Another browser version whose request changed is not let through")]
        public void TheNetLog_FindsEveryResidualAttemptOutOfItsRule(string Case, string Expected)
        {
            ChromeNetLog.ResidualRequest[] R = ChromeNetLog.Residuals;
            bool Whole = Case is not ("cut" or "cutNoShape"), Hardened = Case != "unhardened";
            string Version = Case == "version" ? "158.0.8127.36" : "155.0.8059.39";
            Log Log_ = Case is "late" or "probeLate" or "notRetry" ? new Log().At(5_000).Add("SOCKET_ALIVE", 99, 1) : Documented();
            int S = 50;
            _ = Case switch
            {
                "destination" => Log_.At(8_900).Residual(S, R[0], Url: "https://accounts.google.example/ListAccounts"),
                "path" => Log_.At(8_900).Residual(S, R[0], Url: "https://accounts.google.com/ListAccounts/other"),
                "annotation" => Log_.At(8_900).Residual(S, R[0], Annotation: "12345"),
                "method" => Log_.At(8_900).Residual(S, R[0], Method: "GET"),
                "query" => Log_.At(8_900).Residual(S, R[0], Query: new[] { "gpsia", "source", "json", "laf", "extra" }),
                "flags" => Log_.At(8_900).Residual(S, R[0], LoadFlags: 1),
                "page" => Log_.At(8_900).Residual(S, R[0], Initiator: "http://127.0.0.1:5000"),
                "unhardened" => Log_,
                "resolved" => Log_.At(8_900).Add("HOST_RESOLVER_MANAGER_REQUEST", S, 1, new { host = "https://accounts.google.com" }),
                "dns" => Log_.At(8_900).Add("DNS_TRANSACTION", S, 1, new { }),
                "connected" => Log_.At(8_900).Residual(S, R[0], Error: null).Add("URL_REQUEST_DELEGATE_CONNECTED", S, 1).Add("CANCELLED", S, 0).End(S),
                "bytes" => Log_.At(8_900).Residual(S, R[0], Error: null).Add("URL_REQUEST_JOB_BYTES_READ", S, 0, new { byte_count = 1 }).Add("REQUEST_ALIVE", S, 2, new { net_error = -105 }),
                "tcp" => Log_.At(8_900).Add("TCP_CONNECT_ATTEMPT", S, 1, new { address = "142.250.0.1:443" }),
                "succeeded" => Log_.At(8_900).Residual(S, R[0], Error: null).End(S),
                "refusedOtherwise" => Log_.At(8_900).Residual(S, R[0], Error: -102),
                "cancelledEarly" => Log_.At(7_400).Residual(S, R[1], Error: null).At(7_500).Add("CANCELLED", S, 0).End(S),
                "open" => Log_.At(8_900).Residual(S, R[0], Error: null),
                "cut" => Log_.At(8_900).Residual(S, R[0], Error: null),
                "cutNoShape" => Log_.At(8_900).Begin(S, R[0].Url + "?gpsia=v&source=v&json=v&laf=v", R[0].Annotation),
                "late" => Log_.At(20_100).Residual(S, R[1]),
                "notRetry" => Log_.At(5_100).Residual(S, R[1], Error: null).At(5_200).Residual(S + 1, R[1]).At(9_000).Add("CANCELLED", S, 0).End(S),
                "afterClose" => Log_.At(10_100).Residual(S, R[0]),
                "newRequest" => Log_.At(8_900).Residual(S, new ChromeNetLog.ResidualRequest("https://clients2.google.com/time/1/current", Array.Empty<string>(), "POST", 0, "999", "x")),
                "otherCancelled" => Log_.At(8_900).Begin(S, "https://campertron.example/x?token=cnry-5", "999").At(9_020).Add("CANCELLED", S, 0).End(S),
                "probeSent" => Log_.At(8_900).Probe(S).Add("UDP_BYTES_SENT", S, 0, new { byte_count = 1 }, 2),
                "probeOther" => Log_.At(8_900).Probe(S, Address: "[2001:4860:4860::8844]:443"),
                "probeSocket" => Log_.At(8_900).Probe(S, Dependency: "URL_REQUEST"),
                "probeLate" => Log_.At(20_500).Probe(S),
                "probeAfterClose" => Log_.At(10_100).Probe(S),
                "version" => Log_.At(8_900).Residual(S, R[2], LoadFlags: 16),
                _ => throw new ArgumentException(Case)
            };
            ChromeNetLogReport Report = ChromeNetLog.Parse(Log_.At(9_050).Text(Whole, Hardened, Version), Log.Closed(9_000));
            Assert.That(Report.Violations, Has.Count.GreaterThanOrEqualTo(1));
            Assert.That(Report.Violations, Has.Some.Contains(Expected), string.Join(" | ", Report.Violations));
            Assert.That(string.Join(" ", Report.Violations), Does.Not.Contain("cnry").And.Not.Contain("=v"), "no query's value");
            if (Case != "unhardened")
            {
                // only the broken one: the documented four around it still pass
                Assert.That(Report.Violations, Has.Count.EqualTo(1), string.Join(" | ", Report.Violations));
            }
        }

        // a browser of another version is let through only where its requests are exactly the documented ones; its report names
        // the version its NetLog gives, which the run's evidence collects (CI's Chrome is not the maintainer's); a synthetic log
        // is never recorded in the run's evidence
        [Test]
        public void AnotherBrowserVersion_IsHeldToTheSameExactRules_AndNamed()
        {
            ChromeNetLogReport Report = ChromeNetLog.Parse(Documented().Text(Version: "158.0.8127.36"), Log.Closed(9_000));
            Assert.That(Report.Violations, Is.Empty);
            Assert.That(Report.Version, Is.EqualTo("158.0.8127.36"));
        }

        // the close, as the harness's clock says it: a residual cancelled from then on is the close's; one cancelled more than
        // the tolerance before it is not; a log without the harness's moment takes its own end
        [Test]
        public void TheCloseIsTheHarnesssMoment_WithinItsTolerance()
        {
            ChromeNetLog.ResidualRequest Update = ChromeNetLog.Residuals[2];
            string Text(long CancelAt) => Documented().At(8_000).Residual(60, Update, Error: null).At(CancelAt).Add("CANCELLED", 60, 0).End(60).At(9_500).Text();
            Assert.That(ChromeNetLog.Parse(Text(9_000), Log.Closed(9_000)).Violations, Is.Empty, "cancelled at the close");
            Assert.That(ChromeNetLog.Parse(Text(8_100), Log.Closed(9_000)).Violations, Is.Empty, "within the second's tolerance");
            Assert.That(ChromeNetLog.Parse(Text(8_000), Log.Closed(9_500)).Violations, Has.Count.EqualTo(1), "1.5 s before the close: not the close's");
            Assert.That(ChromeNetLog.Parse(Text(9_400)).Violations, Is.Empty, "no harness moment: the log's end");
        }

        [Test]
        public void TheNetLog_IsReadWhenCutShort_AndAMissingOrUnreadableLogIsAViolation()
        {
            ChromeNetLogReport Cut = ChromeNetLog.Parse(new Log().Request(1, "http://127.0.0.1:5000/", "1", 0).Add("TCP_CONNECT_ATTEMPT", 2, 1, new { address = "203.0.113.9:443" }).Text(Whole: false));
            Assert.That(Cut.Complete, Is.False);
            Assert.That(Cut.Violations, Is.EqualTo(new[] { "a TCP connect to 203.0.113.9:443" }), "what was written before the kill is read");
            Assert.That(ChromeNetLog.Read(Path.Join(Path.GetTempPath(), "CampertronNoSuchNetLog-" + Guid.NewGuid().ToString("N") + ".json")).Violations, Has.Count.EqualTo(1));
            Assert.That(ChromeNetLog.Parse("{\"constants\": [").Violations, Has.Count.EqualTo(1));
            // cut in the middle of an event (one a line, as Chrome writes them): read up to the last whole one
            string Whole = new Log().Request(1, "http://127.0.0.1:5000/", "1", 0).Add("TCP_CONNECT_ATTEMPT", 2, 1, new { address = "203.0.113.9:443" }).Text();
            string Lines = Whole.Replace("},{\"type\"", "},\n{\"type\"", StringComparison.Ordinal);
            ChromeNetLogReport MidEvent = ChromeNetLog.Parse(Lines[..(Lines.LastIndexOf("address", StringComparison.Ordinal) + 4)]);
            Assert.That(MidEvent.Complete, Is.False);
            Assert.That(MidEvent.Violations, Is.Empty, "the events before the cut one were read; the cut one was not");
            Assert.That(MidEvent.Loopback, Has.Member("http 127.0.0.1:5000"));
        }

        // ---- a log without a whole event, and the browsers a test kills on purpose (TD-83) ----

        private const string NotObserved = "so its network was not observed";
        // a killed browser's log, as the run's record names it, with the kill's evidence: the whole events it held before
        private const string KilledLog = "CampertronChrome-synthetic/straggler/netlog-0.json";
        private static readonly BrowserGuardTests.KillEvidence Killed = new(KilledLog, 15);
        private static List<string> Unexplained(IEnumerable<string> Found) => BrowserGuardTests.NotLeftByAKill(Killed, KilledLog, Found);
        // the beginning of an event, as a kill leaves one that was being written
        private const string HalfAnEvent = "{\"params\":{\"url\":\"http://127.0.0.1:50";

        // a log that holds no whole event was not observed, wherever it ended: no file, an empty one, one cut in its head, its
        // head alone (what a browser killed between its DevTools' port file and its first events leaves; CI run 506) or cut in
        // its first event. Each is one violation that no kill explains. From its first whole event on, a log is read up to
        // its last whole one wherever it is cut, so a kill then leaves nothing but what its events say
        [Test]
        public void ALogWithoutAWholeEvent_IsNotObserved_WhereverItEnded_AndNoKillExplainsIt()
        {
            string Head = new Log().OnDisk();
            Assert.That(Head, Does.StartWith("{\"constants\":{").And.EndWith("},\n\"events\": [\n"), "the head as Chrome writes it");
            var Without = new (string What, string Text, string Says)[]
            {
                ("an empty file", string.Empty, "the browser's NetLog could not be read, " + NotObserved),
                ("cut in its head", Head[..(Head.Length / 2)], "the browser's NetLog could not be read, " + NotObserved),
                ("its head alone", Head, "the browser's NetLog holds no events, " + NotObserved),
                ("cut in its first event", Head + HalfAnEvent, "the browser's NetLog could not be read, " + NotObserved)
            };
            foreach ((string What, string Text, string Says) in Without)
            {
                ChromeNetLogReport Read = ChromeNetLog.Parse(Text);
                Assert.That(Read.Violations, Is.EqualTo(new[] { Says }), What);
                Assert.That((Read.Complete, Read.Events), Is.EqualTo((false, 0)), What);
                Assert.That(Unexplained(Read.Violations), Is.EqualTo(Read.Violations), What + ": no kill explains it");
            }
            string Nowhere = Path.Join(Path.GetTempPath(), "CampertronNoSuchNetLog-" + Guid.NewGuid().ToString("N") + ".json");
            List<string> Missing = ChromeNetLog.Read(Nowhere).Violations;
            Assert.That(Missing, Is.EqualTo(new[] { "the browser's NetLog is missing, " + NotObserved }));
            Assert.That(Unexplained(Missing), Is.EqualTo(Missing), "a missing log: no kill explains it");

            // from the first whole event on: read, whole events only, wherever the kill cut it
            Log Loopback() => new Log().Request(1, "http://127.0.0.1:5000/", "1", 0);
            foreach (string Tail in new[] { string.Empty, HalfAnEvent, "{", "{\"params\":{\"address\":\"203.0.113.9:443\"},\"phase\":1,\"sour" })
            {
                ChromeNetLogReport Cut = ChromeNetLog.Parse(Loopback().OnDisk(Tail));
                Assert.That((Cut.Complete, Cut.Events, Cut.Violations.Count), Is.EqualTo((false, 2, 0)), "cut after two whole events, then: " + Tail);
                Assert.That(Cut.Loopback, Has.Member("http 127.0.0.1:5000"));
            }
        }

        // what a kill explains: in the killed browser's own log, with the kill's evidence, a documented residual whose outcome
        // the cut log does not hold, and nothing else. Not the same request in a whole log (a closed browser's), not anything
        // beyond loopback the cut log does hold, not a residual out of another of its rules; and nothing at all in another
        // browser's log or without the evidence (the events the killed browser's log held before the kill)
        [Test]
        public void AKill_ExplainsOnlyADocumentedResidualItLeftOpen_InTheKilledBrowsersOwnLog_WithItsEvidence()
        {
            ChromeNetLog.ResidualRequest Account = ChromeNetLog.Residuals[0];
            List<string> LeftOpen = ChromeNetLog.Parse(new Log().Residual(1, Account, Error: null).OnDisk()).Violations;
            Assert.That(LeftOpen, Has.Count.EqualTo(1));
            Assert.That(LeftOpen[0], Does.StartWith("the documented residual ").And.EndWith("the log was cut short before its outcome: no evidence of its refusal or of its cancellation at the close"));
            Assert.That(Unexplained(LeftOpen), Is.Empty, "a residual the kill left open");
            // the wrong browser: the instance's own log, another instance's, a name that only begins alike
            foreach (string Another in new[] { "CampertronChrome-synthetic/netlog-0.json", "CampertronChrome-another/straggler/netlog-0.json", KilledLog + ".json", string.Empty })
            {
                Assert.That(BrowserGuardTests.NotLeftByAKill(Killed, Another, LeftOpen), Is.EqualTo(LeftOpen), "one browser's kill explains nothing in another's log: " + Another);
            }
            // no evidence: the log held no whole event before the kill
            foreach (int Held in new[] { 0, -1 })
            {
                Assert.That(BrowserGuardTests.NotLeftByAKill(new BrowserGuardTests.KillEvidence(KilledLog, Held), KilledLog, LeftOpen), Is.EqualTo(LeftOpen), "a kill without its evidence explains nothing");
            }

            List<string> InAWholeLog = ChromeNetLog.Parse(new Log().Residual(1, Account, Error: null).Text()).Violations;
            Assert.That(InAWholeLog, Has.Count.EqualTo(1));
            Assert.That(Unexplained(InAWholeLog), Is.EqualTo(InAWholeLog), "a whole log is no killed browser's");

            List<string> Beyond = ChromeNetLog.Parse(new Log().Residual(1, Account, Error: null).Add("TCP_CONNECT_ATTEMPT", 2, 1, new { address = "203.0.113.9:443" }).OnDisk()).Violations;
            Assert.That(Beyond, Has.Count.EqualTo(2));
            Assert.That(Unexplained(Beyond), Is.EqualTo(new[] { "a TCP connect to 203.0.113.9:443" }), "what a cut log holds beyond loopback stays");

            List<string> OtherMethod = ChromeNetLog.Parse(new Log().Residual(1, Account, Error: null, Method: "GET").OnDisk()).Violations;
            Assert.That(OtherMethod, Has.Count.EqualTo(1));
            Assert.That(Unexplained(OtherMethod), Is.EqualTo(OtherMethod), "a residual out of another rule");
        }

        // a log while its browser writes it: it holds an event only once a whole one is on disk; the wait for that moment
        // returns then with the events it holds, fails at its bound with what the log was, and fails for a browser that ended
        // by itself, whatever its log holds (such a browser was not killed by the test)
        [Test]
        public async Task TheWaitForAFirstEvent_ReturnsOnceAWholeOneIsOnDisk_AndFailsAtItsBoundOrForABrowserThatEnded()
        {
            // how long this test waits for the wait itself: a wait that no longer ends fails here, not at the run's watchdog
            TimeSpan Patience = TimeSpan.FromSeconds(20);
            string Folder = NewFolder();
            Directory.CreateDirectory(Folder);
            string File_ = Path.Join(Folder, "netlog-0.json");
            try
            {
                string Head = new Log().OnDisk();
                string Whole = new Log().Request(1, "http://127.0.0.1:5000/", "1", 0).OnDisk();
                Assert.That(BrowserGuardTests.NetLogSoFar(File_), Is.EqualTo((0, "no file yet")));
                foreach (string Early in new[] { string.Empty, Head[..(Head.Length / 2)], Head, Head + HalfAnEvent })
                {
                    File.WriteAllText(File_, Early);
                    Assert.That(BrowserGuardTests.NetLogSoFar(File_).Events, Is.Zero, Early.Length + " characters");
                    Assert.That(BrowserGuardTests.NetLogSoFar(File_).State, Does.EndWith(" characters and no whole event"));
                }

                // its head alone: the wait goes on; a whole event later: it returns with what the log holds
                File.WriteAllText(File_, Head);
                Task<BrowserGuardTests.KillEvidence> Waiting = BrowserGuardTests.AwaitFirstNetLogEvent(Folder, File_, () => false, TimeSpan.FromSeconds(30));
                await Task.Delay(300);
                Assert.That(Waiting.IsCompleted, Is.False, "no event yet: still waiting");
                File.WriteAllText(File_, Whole + HalfAnEvent);
                Assert.That(await Waiting.WaitAsync(Patience), Is.EqualTo(new BrowserGuardTests.KillEvidence(Path.GetFileName(Folder) + "/netlog-0.json", 2)),
                    "this log, as the run's record names it, and its two whole events, not the one being written");
                // a log in a folder inside the instance's (another browser's of it) is named with that folder
                string Inner = Path.Join(Folder, "straggler", "netlog-0.json");
                Directory.CreateDirectory(Path.GetDirectoryName(Inner)!);
                File.WriteAllText(Inner, Whole);
                Assert.That((await BrowserGuardTests.AwaitFirstNetLogEvent(Folder, Inner, () => false, TimeSpan.FromSeconds(30)).WaitAsync(Patience)).Instance,
                    Is.EqualTo(Path.GetFileName(Folder) + "/straggler/netlog-0.json"));
                Assert.That(BrowserGuardTests.NetLogSoFar(File_), Is.EqualTo((2, "whole events")));

                // its bound: a log that never gets an event is not waited for longer, and is not judged
                File.WriteAllText(File_, Head);
                Assert.That(async () => await BrowserGuardTests.AwaitFirstNetLogEvent(Folder, File_, () => false, TimeSpan.FromMilliseconds(200)).WaitAsync(Patience),
                    Throws.InstanceOf<AssertionException>().With.Message.Contains("held no whole event within 0.2 s (" + Head.Length + " characters and no whole event)"));
                File.Delete(File_);
                Assert.That(async () => await BrowserGuardTests.AwaitFirstNetLogEvent(Folder, File_, () => false, TimeSpan.FromMilliseconds(200)).WaitAsync(Patience),
                    Throws.InstanceOf<AssertionException>().With.Message.Contains("(no file yet)"));

                // a browser that ended by itself: never taken for a killed one, with or without events in its log
                File.WriteAllText(File_, Head);
                Assert.That(async () => await BrowserGuardTests.AwaitFirstNetLogEvent(Folder, File_, () => true, TimeSpan.FromSeconds(30)).WaitAsync(Patience),
                    Throws.InstanceOf<AssertionException>().With.Message.Contains("ended by itself before the test's kill"));
                File.WriteAllText(File_, Whole);
                Assert.That(async () => await BrowserGuardTests.AwaitFirstNetLogEvent(Folder, File_, () => true, TimeSpan.FromSeconds(30)).WaitAsync(Patience),
                    Throws.InstanceOf<AssertionException>().With.Message.Contains("ended by itself before the test's kill (its NetLog: whole events)"));
            }
            finally
            {
                Directory.Delete(Folder, true);
            }
        }

        // a kill without its evidence (the whole events the browser's log held before it) is not judged: the browser is ended
        // all the same, and nothing found in its log is taken for the kill's or taken back
        [Test]
        public void AKillWithoutItsEvidence_IsNotJudged_ThoughTheBrowserIsEnded()
        {
            foreach (int Held in new[] { 0, -1 })
            {
                bool Ended = false;
                Assert.That(async () => await BrowserGuardTests.KilledOnPurpose(() => { Ended = true; return Task.CompletedTask; }, new BrowserGuardTests.KillEvidence(KilledLog, Held)),
                    Throws.InstanceOf<AssertionException>().With.Message.Contains("a kill is judged only when the browser's NetLog held a whole event before it (TD-83)"));
                Assert.That(Ended, Is.True, "the browser was ended");
            }
            // with its evidence, and nothing found: judged, and nothing to take back
            bool Closed = false;
            Assert.That(async () => await BrowserGuardTests.KilledOnPurpose(() => { Closed = true; return Task.CompletedTask; }, Killed, "CampertronChrome-synthetic/netlog-0.json"), Throws.Nothing);
            Assert.That(Closed, Is.True);
            Assert.That(BrowserNetwork.Of(KilledLog), Is.Empty, "a synthetic instance is never in the run's record");
        }

        // ---- a log cut in its end (TD-89) ----

        // polled data as Chrome's own ends: a list of objects, so its text ends with "}]" too
        private const string PolledData = "[{\"socketPoolInfo\":{\"pools\":[{\"name\":\"direct\",\"idle\":0}]},\"spdyStatus\":{\"enable_http2\":true}}]";

        // a log Chrome was ending when a kill cut it (TD-89; Release dry run #244): every event whole, the end cut anywhere from
        // the events' "]" (with the line's end it was put before too) up to the log's last "}". Each is read as cut, with every
        // event, and what it holds beyond loopback is found as in the whole log; before TD-89 one cut there could not be read
        // and one right after the "]" was read without its last event
        [Test]
        public void ALogCutInItsEnd_IsReadWithEveryEvent_AndWhatItHoldsBeyondLoopbackStaysFound()
        {
            Log Written() => new Log().Request(1, "http://127.0.0.1:5000/", "1", 0).Add("TCP_CONNECT_ATTEMPT", 2, 1, new { address = "203.0.113.9:443" });
            string[] Beyond = { "a TCP connect to 203.0.113.9:443" };
            foreach (string? Polled in new[] { PolledData, "{}", null })
            {
                string Whole = Written().Ended(Polled);
                ChromeNetLogReport Read = ChromeNetLog.Parse(Whole);
                Assert.That((Read.Complete, Read.Violations), Is.EqualTo((true, Beyond)), "the whole log");
                Assert.That(Read.Events, Is.EqualTo(3));
                int Close = Written().OnDisk().Length - 2;
                Assert.That(Whole[(Close - 1)..(Close + 1)], Is.EqualTo("}]"), "the events' end");
                // from the "]" up to all but the log's last "}"; and the "]" over the comma with the line's end still after it
                IEnumerable<string> Cuts = Enumerable.Range(Close + 1, Whole.Length - 2 - Close).Select(Length => Whole[..Length]).Append(Whole[..(Close + 1)] + "\n");
                foreach (string Cut in Cuts)
                {
                    string What = (Polled ?? "no polled data") + ", cut after " + Cut.Length.ToString(System.Globalization.CultureInfo.InvariantCulture) + " of " + Whole.Length.ToString(System.Globalization.CultureInfo.InvariantCulture) + " characters";
                    ChromeNetLogReport Of = ChromeNetLog.Parse(Cut);
                    Assert.That((Of.Complete, Of.Events), Is.EqualTo((false, Read.Events)), What);
                    Assert.That(Of.Violations, Is.EqualTo(Beyond), What);
                    Assert.That(Of.Loopback, Has.Member("http 127.0.0.1:5000"), What);
                }
            }
        }

        // what only looks like the events' end is not taken for it: an event cut where its own text has "}]" (a list of objects
        // in its parameters) is not read, the whole events before it are; and a log without events, ended and cut in its end,
        // holds no event and was not observed, wherever it is cut, which no kill explains
        [Test]
        public void WhatOnlyLooksLikeTheEventsEnd_IsNotTakenForIt_AndALogWithoutEventsStaysNotObserved()
        {
            Log Loopback() => new Log().Request(1, "http://127.0.0.1:5000/", "1", 0);
            const string Beyond = "{\"params\":{\"address_list\":[{\"address\":\"203.0.113.9:443\"}]";
            foreach (string Tail in new[] { Beyond, Beyond + ",", Beyond + ",\"phase\":1}" })
            {
                ChromeNetLogReport Cut = ChromeNetLog.Parse(Loopback().OnDisk(Tail));
                Assert.That((Cut.Complete, Cut.Events, Cut.Violations.Count), Is.EqualTo((false, 2, 0)), "cut in an event whose text has \"}]\": " + Tail);
                Assert.That(Cut.Loopback, Has.Member("http 127.0.0.1:5000"));
            }

            string Ended = new Log().Ended(PolledData);
            Assert.That(Ended, Does.Contain("\"events\": [\n],\n\"polledData\": "), "Chrome's end of a log without events");
            Assert.That(ChromeNetLog.Parse(Ended).Violations, Is.EqualTo(new[] { "the browser's NetLog holds no events, " + NotObserved }));
            int Close = new Log().OnDisk().Length;
            for (int Length = Close + 1; Length < Ended.Length - 1; Length++)
            {
                ChromeNetLogReport Read = ChromeNetLog.Parse(Ended[..Length]);
                Assert.That((Read.Complete, Read.Events), Is.EqualTo((false, 0)), Length.ToString(System.Globalization.CultureInfo.InvariantCulture) + " characters");
                // unreadable, or (its polled data whole) read with no event: not observed either way
                Assert.That(Read.Violations, Has.Count.EqualTo(1).And.All.EndsWith(NotObserved), Length.ToString(System.Globalization.CultureInfo.InvariantCulture) + " characters");
                Assert.That(Unexplained(Read.Violations), Is.EqualTo(Read.Violations), "no kill explains it");
            }
        }

        // ---- the sink of the processes the tests start ----

        [Test]
        public void TheSuitesOwnRequestBeyondLoopback_IsRecordedAndRefused_ByTheSink()
        {
            int Reached = NoLiveNetwork.Reached.Count;
            using (var Client = new HttpClient())
            {
                // a name that no resolver would ever answer: the guard's proxy takes it, the sink records it and refuses it
                HttpResponseMessage Answer = Client.GetAsync("http://campertron-td75.invalid/path?token=cnry-2").GetAwaiter().GetResult();
                Assert.That((int)Answer.StatusCode, Is.EqualTo(502));
            }
            Assert.That(NoLiveNetwork.Take(R => R == "http://campertron-td75.invalid:80"), Is.EqualTo(1), "the test process's attempt");
            Assert.That(NoLiveNetwork.TakeSunk(R => R == "GET campertron-td75.invalid:80"), Is.EqualTo(1), "the sink's record, the host and port only");
            Assert.That(NoLiveNetwork.Reached.Count, Is.EqualTo(Reached));
            Assert.That(NoLiveNetwork.RequestLine("CONNECT campertron-td75.invalid:443 HTTP/1.1\r\nHost: x\r\n\r\n"), Is.EqualTo("CONNECT campertron-td75.invalid:443"));
        }

        [Test]
        public void AChildsRequestBeyondLoopback_ReachesTheSink_AndLoopbackGoesStraight()
        {
            if (!File.Exists("/usr/bin/curl"))
            {
                Assert.Ignore("No curl here: the console's own environment is checked by ConsoleProcess's tests.");
            }
            var Info = new ProcessStartInfo("/usr/bin/curl") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
            foreach (string Argument in new[] { "-s", "-o", "/dev/null", "-w", "%{http_code}", "-m", "5", "http://campertron-td75.invalid/child?token=cnry-3" })
            {
                Info.ArgumentList.Add(Argument);
            }
            foreach ((string Name, string Value_) in NoLiveNetwork.ChildEnvironment())
            {
                Info.Environment[Name] = Value_;
            }
            Assert.That(Info.Environment["NO_PROXY"], Is.EqualTo("127.0.0.1,localhost,::1"));
            using Process Child = Process.Start(Info)!;
            string Code = Child.StandardOutput.ReadToEnd();
            Child.WaitForExit(10000);
            Assert.That(Code, Is.EqualTo("502"), "the sink answered for the child");
            Assert.That(NoLiveNetwork.TakeSunk(R => R == "GET campertron-td75.invalid:80"), Is.EqualTo(1));
        }
    }
}
