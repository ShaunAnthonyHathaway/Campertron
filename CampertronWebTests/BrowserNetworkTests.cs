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
            ["CANCELLED"] = 13, ["URL_REQUEST_DELEGATE_CONNECTED"] = 14, ["HTTP_TRANSACTION_SEND_REQUEST"] = 15
        };

        private sealed class Log
        {
            private readonly List<object> Events = new();

            internal Log Add(string Type, int Source, int Phase, object? Params = null)
            {
                Events.Add(new Dictionary<string, object?> { ["type"] = Types[Type], ["source"] = new { id = Source, type = 1 }, ["phase"] = Phase, ["time"] = "1", ["params"] = Params });
                return this;
            }

            internal Log Request(int Source, string Url, string Annotation, int Error) =>
                Begin(Source, Url, Annotation).Add("REQUEST_ALIVE", Source, 2, new { net_error = Error });

            internal Log Begin(int Source, string Url, string Annotation) => Add("REQUEST_ALIVE", Source, 1, new { url = Url, traffic_annotation = Annotation });

            // an end as Chrome writes it for a success or a cancel: no error
            internal Log End(int Source) => Add("REQUEST_ALIVE", Source, 2);

            internal string Text(bool Whole = true)
            {
                string Json = JsonSerializer.Serialize(new { constants = new { logEventTypes = Types }, events = Events });
                // as Chrome leaves it when killed: the events so far, no end
                return Whole ? Json : Json[..^2] + ",";
            }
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

        [Test]
        public void TheNetLog_RecordsTheDocumentedResidual_OnlyWhileTheResolverRuleRefusedIt()
        {
            var Log_ = new Log();
            int Source = 1;
            foreach (ChromeNetLog.ResidualRequest Known in ChromeNetLog.Residuals)
            {
                Log_.Request(Source++, Known.Url + "?cup2key=1", Known.Annotation, -105);
            }
            Log_.Add("UDP_CONNECT", Source++, 1, new { address = ChromeNetLog.Probe });
            ChromeNetLogReport Report = ChromeNetLog.Parse(Log_.Text());
            Assert.That(Report.Violations, Is.Empty);
            Assert.That(Report.Residual.Values.Sum(), Is.EqualTo(4));
            Assert.That(Report.Residual.Keys, Has.Some.EqualTo(ChromeNetLog.ProbeWhat));

            // the same requests otherwise: another error (it went further), another annotation (another service), a probe that sent
            ChromeNetLog.ResidualRequest First = ChromeNetLog.Residuals[0];
            ChromeNetLogReport Further = ChromeNetLog.Parse(new Log()
                .Request(1, First.Url, First.Annotation, -102)
                .Request(2, First.Url, "12345", -105)
                .Add("UDP_CONNECT", 3, 1, new { address = ChromeNetLog.Probe }).Add("UDP_BYTES_SENT", 3, 0, new { byte_count = 1 })
                .Text());
            Assert.That(Further.Violations, Has.Count.EqualTo(3));
            Assert.That(Further.Residual, Is.Empty);
        }

        // CI run 448: the documented residual request still open when the harness closed the browser, its outcome not in the log
        [Test]
        public void TheNetLog_CountsAResidualRequestTheCloseCancelled_OrALogCutShortLeftOpen_AsResidual()
        {
            ChromeNetLog.ResidualRequest Update = ChromeNetLog.Residuals[2];
            // as Chrome logs every request open at its close (BrowserGuardTests): a CANCELLED event, an end without an error
            ChromeNetLogReport Closed = ChromeNetLog.Parse(new Log()
                .Begin(1, Update.Url + "?cup2key=1", Update.Annotation).Add("CANCELLED", 1, 0).End(1)
                .Begin(2, "http://127.0.0.1:5000/never-answers", "101845102").Add("URL_REQUEST_DELEGATE_CONNECTED", 2, 1).Add("CANCELLED", 2, 0).End(2)
                .Text());
            Assert.That(Closed.Violations, Is.Empty);
            Assert.That(Closed.Residual.Keys, Is.EqualTo(new[] { Update.What + ": " + Update.Url + " (cancelled by the browser's close before an outcome)" }));
            Assert.That(Closed.Cancelled, Is.EqualTo(2), "loopback's cancelled request is counted too");
            ChromeNetLogReport Cut = ChromeNetLog.Parse(new Log().Begin(1, Update.Url, Update.Annotation).Text(Whole: false));
            Assert.That(Cut.Violations, Is.Empty);
            Assert.That(Cut.Residual.Keys, Is.EqualTo(new[] { Update.What + ": " + Update.Url + " (the log cut short before its outcome)" }));
        }

        [TestCase("succeeded", TestName = "A residual request that succeeded")]
        [TestCase("open", TestName = "A residual request with no outcome in a whole log")]
        [TestCase("connected", TestName = "A residual request cancelled after it connected")]
        [TestCase("connectedCut", TestName = "A residual request that connected in a cut log")]
        [TestCase("other", TestName = "Another request cancelled at the close")]
        public void TheNetLog_FindsARequestWithoutARefusal_UnlessItIsTheResidualCancelledOrCutBeforeItConnected(string Case)
        {
            ChromeNetLog.ResidualRequest Update = ChromeNetLog.Residuals[2];
            Log Log_ = Case == "other" ? new Log().Begin(1, "https://campertron.example/x", "999") : new Log().Begin(1, Update.Url, Update.Annotation);
            string Text = Case switch
            {
                "succeeded" => Log_.End(1).Text(),
                "open" => Log_.Text(),
                "connected" => Log_.Add("URL_REQUEST_DELEGATE_CONNECTED", 1, 1).Add("CANCELLED", 1, 0).End(1).Text(),
                "connectedCut" => Log_.Add("HTTP_TRANSACTION_SEND_REQUEST", 1, 1).Text(Whole: false),
                _ => Log_.Add("CANCELLED", 1, 0).End(1).Text()
            };
            ChromeNetLogReport Report = ChromeNetLog.Parse(Text);
            Assert.That(Report.Violations, Has.Count.EqualTo(1));
            Assert.That(Report.Violations[0], Does.StartWith("a request to https://"));
            Assert.That(Report.Residual, Is.Empty);
        }

        [Test]
        public void TheNetLog_IsReadWhenCutShort_AndAMissingOrUnreadableLogIsAViolation()
        {
            ChromeNetLogReport Cut = ChromeNetLog.Parse(new Log().Request(1, "http://127.0.0.1:5000/", "1", 0).Add("TCP_CONNECT_ATTEMPT", 2, 1, new { address = "203.0.113.9:443" }).Text(Whole: false));
            Assert.That(Cut.Complete, Is.False);
            Assert.That(Cut.Violations, Is.EqualTo(new[] { "a TCP connect to 203.0.113.9:443" }), "what was written before the kill is read");
            Assert.That(ChromeNetLog.Read(Path.Join(Path.GetTempPath(), "CampertronNoSuchNetLog-" + Guid.NewGuid().ToString("N") + ".json")).Violations, Has.Count.EqualTo(1));
            Assert.That(ChromeNetLog.Parse("{\"constants\": [").Violations, Has.Count.EqualTo(1));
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
