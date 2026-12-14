using System.Collections;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.RecDotOrg.monitoring;
using CampertronWeb.Pages;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using static CampertronWebTests.MonitoringPageTests;
using static CampertronWebTests.ResultsPageTests;

namespace CampertronWebTests
{
    // A web UI an application hosts in its own process (v0.7.0's PR B; D195 M1, M3 to M5, M7; WebInterfaceHost): the web UI that
    // CampertronConsole --web runs, started and stopped by the application. Where it listens is the application's, on this computer
    // only by default and never from Web.yaml's networkListening; its lifetime takes none of the process's signals; its setup code
    // goes only to the application's callback; the monitoring it shows is the application's, borrowed, never started or stopped by
    // its start or stop; its pages name the application's window; every protection of the web UI stays. Each test is the
    // application: a settings folder of its own, its monitoring controller (the one it lends), its callback and its line sink.
    // Recreation.gov, the notifications and the campground's details are MonitoringPageTests' stand-ins: nothing reaches the network
    [NonParallelizable]
    public class WebInterfaceHostTests
    {
        private readonly MonitoringPageTests Seams = new MonitoringPageTests();

        [SetUp]
        public void SetUp() => Seams.SetUp();

        [TearDown]
        public void TearDown() => Seams.TearDown();

        // the application's own words for its monitoring: markers, so a page shows whose words it holds
        private static readonly MonitoringHostWords ApplicationWords = new MonitoringHostWords
        {
            EmailMissingFix = "APPLICATION: create Email.yaml.",
            NoCacheFolderFix = "APPLICATION: restart.",
            NoCampgroundDataFix = "APPLICATION: restart or check the folder.",
            RefusedFileFix = "APPLICATION: fix the file.",
            InvalidYamlFix = "APPLICATION: fix the YAML.",
            UnreadableFileFix = "APPLICATION: check the file.",
            BlockedFix = "APPLICATION: the searches wait too.",
            NotificationFix = "APPLICATION: test the notification.",
            NotStartedWithHost = "APPLICATION: not started with it.",
            UnavailableShuttingDown = "APPLICATION: closing.",
            ShuttingDownText = "APPLICATION: nothing was done, closing.",
            StaleText = "APPLICATION: out of date."
        };

        private static readonly Regex CodePattern = new Regex(@"^[A-Z2-9]{4}-[A-Z2-9]{4}-[A-Z2-9]{4}$");

        // ---- the application ----

        // An application with its settings folder and cache folder, its monitoring controller (lent to each web UI it starts), the
        // setup codes its callback got, the lines its sink got and each state its event saw. Ready: General.yaml (outputTo Email),
        // Email.yaml, a search and the campground's details, so its monitoring can run
        private sealed class Application : IAsyncDisposable
        {
            internal string Folder { get; } = WebTestHost.NewFolder();
            internal string Cache { get; }
            internal MonitoringController Controller { get; }
            internal Waits Waits { get; } = new Waits();
            internal ConcurrentQueue<string> Codes { get; } = new();
            internal ConcurrentQueue<string> Lines { get; } = new();
            internal ConcurrentQueue<WebInterfaceState> States { get; } = new();
            internal DateTime Now { get; set; } = new DateTime(2026, 11, 23, 12, 0, 0, DateTimeKind.Utc);
            // the application's preparation of the campground data for its monitoring's start
            internal Action Prepare { get; set; } = () => { };
            internal WebInterfaceHost Host { get; private set; } = null!;
            internal int Port { get; private set; }
            private readonly List<WebInterfaceHost> Hosts = new();

            internal Application(bool WithPassword = true, string? WebYaml = null, bool Ready = false)
            {
                Cache = Folder + "-cache";
                Directory.CreateDirectory(Cache);
                if (WithPassword)
                {
                    Assert.That(new WebPasswordFile(Folder).Create(WebTestHost.Password, WebTestHost.Iterations), Is.True);
                }
                if (WebYaml != null)
                {
                    File.WriteAllText(In("Web.yaml"), WebYaml);
                }
                if (Ready)
                {
                    WriteCampground(Cache);
                    File.WriteAllText(In("RecreationDotOrg.db"), string.Empty);
                    File.WriteAllText(In("General.yaml"), "outputTo: Email\nrefreshRidbDataDayInterval: 30\nlastRidbDataRefresh: 2026-01-01T00:00:00.0000000Z\nautoRefresh: false\n");
                    File.WriteAllText(In("Email.yaml"), "smtpServer: smtp.example.invalid\nsmtpPort: 587\nsmtpUsername: someone\nsmtpPassword: " + MonitoringPageTests.Sentinel
                        + "\nsendToAddressList:\n  - someone@example.invalid\nsendFromAddress: someone@example.invalid\n");
                    File.WriteAllText(In("Trip.yaml"), Search("First trip"));
                }
                Controller = new MonitoringController(new MonitoringControllerOptions
                {
                    SettingsFolder = Folder,
                    CachePath = Cache,
                    PrepareCampgroundData = () => Prepare(),
                    CooldownText = () => null,
                    HoldAfterBlock = () => { },
                    Line = Text => Lines.Enqueue("APPLICATION'S MONITORING: " + Text),
                    Words = ApplicationWords,
                    Wait = Waits.Wait
                });
            }

            internal string In(string Name) => Path.Join(Folder, Name);

            // a web UI of this application: on a port nothing listens on unless one is given
            // (since v0.7.0's PR C: the application's hold after a block, lent with its monitoring, and its news of an installed refresh)
            // (since v0.7.0's PR D, D198: the confirmation of a start on the network without a password, and whether this computer has
            // an address, the system's own answer unless the test gives one)
            internal WebInterfaceHost NewHost(IPAddress? Address = null, int? Port = null, string? SettingsFolder = null, Action<string>? SetupCode = null,
                Action<string>? Line = null, Action<WebHostSettings>? More = null, BlockHold? Hold = null, Action? HoldBegun = null, Action? Refreshed = null,
                bool NoPasswordConfirmed = false, Func<IPAddress, bool>? HasAddress = null)
            {
                this.Port = Port ?? WebStartTests.FreePort();
                Host = new WebInterfaceHost(new WebInterfaceOptions
                {
                    SettingsFolder = SettingsFolder ?? Folder,
                    CachePath = Cache,
                    Address = Address,
                    Port = this.Port,
                    Monitoring = new BorrowedMonitoring(Controller, Hold, HoldBegun),
                    SetupCode = SetupCode ?? (Code => Codes.Enqueue(Code)),
                    Line = Line ?? (Text => Lines.Enqueue(Text)),
                    CampgroundDataRefreshed = Refreshed,
                    NoPasswordConfirmed = NoPasswordConfirmed,
                    HasAddress = HasAddress,
                    Configure = Settings =>
                    {
                        Settings.UtcNow = () => Now;
                        Settings.PasswordIterations = WebTestHost.Iterations;
                        Settings.MachineName = "campbox";
                        Settings.PrepareCampgroundData = () => { };
                        More?.Invoke(Settings);
                    }
                });
                Host.StateChanged += (Sender, Args) => States.Enqueue(((WebInterfaceHost)Sender!).State);
                Hosts.Add(Host);
                return Host;
            }

            internal async Task<WebInterfaceHost> Started(IPAddress? Address = null, int? Port = null, Action<WebHostSettings>? More = null, BlockHold? Hold = null,
                Action? HoldBegun = null, Action? Refreshed = null)
            {
                WebInterfaceHost Made = NewHost(Address, Port, More: More, Hold: Hold, HoldBegun: HoldBegun, Refreshed: Refreshed);
                Assert.That(await Made.StartAsync(), Is.True, "the web UI did not start: " + string.Join(" | ", Made.Problem));
                return Made;
            }

            internal Browser Browser() => new Browser(Host.BrowserAddress!);

            internal async Task<Browser> SignedIn()
            {
                Browser Signed = Browser();
                await Signed.Get("/signin");
                WebPage Result = await Signed.Post("/signin", ("Password", WebTestHost.Password));
                Assert.That(Result.Status, Is.EqualTo(HttpStatusCode.Redirect), "the test sign-in failed");
                return Signed;
            }

            internal T Service<T>() where T : notnull => Host.App!.Services.GetRequiredService<T>();

            public async ValueTask DisposeAsync()
            {
                foreach (WebInterfaceHost Made in Hosts)
                {
                    await Made.DisposeAsync();
                }
                Controller.Shutdown();
                foreach (string Made in new[] { Folder, Cache })
                {
                    if (Directory.Exists(Made))
                    {
                        Directory.Delete(Made, true);
                    }
                }
            }
        }

        // true when nothing listens on the port at that address: a listener of the test's own can take it
        private static bool Free(IPAddress Address, int Port)
        {
            try
            {
                using var Probe = new TcpListener(Address, Port);
                Probe.Start();
                return true;
            }
            catch (SocketException)
            {
                return false;
            }
        }

        private static bool HasIPv6Loopback()
        {
            if (!Socket.OSSupportsIPv6)
            {
                return false;
            }
            try
            {
                using var Probe = new TcpListener(IPAddress.IPv6Loopback, 0);
                Probe.Start();
                return true;
            }
            catch (SocketException)
            {
                return false;
            }
        }

        private static async Task<string> Health(Uri Root)
        {
            using var Client = new HttpClient(new HttpClientHandler { UseProxy = false }) { Timeout = TimeSpan.FromSeconds(30) };
            HttpResponseMessage Answer = await Client.GetAsync(new Uri(Root, CampertronWebHost.HealthPath));
            Assert.That(Answer.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            return await Answer.Content.ReadAsStringAsync();
        }

        private static IReadOnlyList<string> Addresses(WebInterfaceHost Host) =>
            Host.App!.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.ToList();

        private static async Task Eventually(Func<bool> Wanted, string What)
        {
            var Clock = System.Diagnostics.Stopwatch.StartNew();
            while (!Wanted())
            {
                Assert.That(Clock.Elapsed, Is.LessThan(Long), What);
                await Task.Delay(10);
            }
        }

        // ---- the start, readiness and the stop ----

        [Test]
        public async Task TheStart_ListensOnThisComputerOnly_IsReadyWhenItReturns_AndTheStopClosesItsPort()
        {
            //networkListening: true is web mode's; the application's start never reads it
            await using var App = new Application(WebYaml: "networkListening: true\n");
            WebInterfaceHost Host = App.NewHost();
            Assert.That((Host.State, Host.EndPoints, Host.BrowserAddress, Host.Problem, Host.AwaitsPassword), Is.EqualTo((WebInterfaceState.Stopped, Array.Empty<IPEndPoint>(), (Uri?)null, Array.Empty<string>(), false)));

            Assert.That(await Host.StartAsync(), Is.True);
            Assert.That(Host.State, Is.EqualTo(WebInterfaceState.Running));
            Assert.That(App.States, Is.EqualTo(new[] { WebInterfaceState.Starting, WebInterfaceState.Running }));
            Assert.That(Host.EndPoints, Is.EqualTo(new[] { new IPEndPoint(IPAddress.Loopback, App.Port) }));
            Assert.That(Host.BrowserAddress, Is.EqualTo(new Uri("http://127.0.0.1:" + App.Port + "/")), "an address, never a token or a code");
            Assert.That(Addresses(Host), Is.EqualTo(new[] { "http://localhost:" + App.Port }), "Kestrel's localhost: the IPv4 and IPv6 loopback addresses only");
            Assert.That(App.Service<WebHostSettings>().ListensOnNetwork, Is.False);
            Assert.That(await Health(Host.BrowserAddress!), Is.EqualTo("ok"), "ready when the start returns");
            if (HasIPv6Loopback())
            {
                Assert.That(await Health(new Uri("http://[::1]:" + App.Port + "/")), Is.EqualTo("ok"));
            }
            Assert.That(Free(IPAddress.Loopback, App.Port), Is.False);
            Assert.That((Host.Problem, Host.AwaitsPassword, App.Codes.Count), Is.EqualTo((Array.Empty<string>(), false, 0)), "a password is set: no setup code");
            Assert.That(App.Controller.View().Generation, Is.Zero, "the start starts no monitoring, even with outputTo set");

            await Host.StopAsync();
            Assert.That(Host.State, Is.EqualTo(WebInterfaceState.Stopped));
            Assert.That(App.States, Is.EqualTo(new[] { WebInterfaceState.Starting, WebInterfaceState.Running, WebInterfaceState.Stopping, WebInterfaceState.Stopped }));
            Assert.That((Host.EndPoints, Host.BrowserAddress, Host.Problem, Host.App), Is.EqualTo((Array.Empty<IPEndPoint>(), (Uri?)null, Array.Empty<string>(), (WebApplication?)null)));
            Assert.That(Free(IPAddress.Loopback, App.Port), Is.True, "nothing listens after the stop");
            if (HasIPv6Loopback())
            {
                Assert.That(Free(IPAddress.IPv6Loopback, App.Port), Is.True);
            }
            Assert.That(App.Lines, Is.Empty, "the start and the stop say nothing on a line: their state is the host's");
            Assert.That(Host.StopAsync().IsCompletedSuccessfully, Is.True, "a stop of a stopped web UI does nothing");
        }

        [Test]
        public async Task OneChosenAddress_IsTheOnlyOne_AndWebYaml_NeverDecides()
        {
            await using var App = new Application(WebYaml: "networkListening: false\n");
            WebInterfaceHost Host = await App.Started(IPAddress.Loopback);
            Assert.That(Host.EndPoints, Is.EqualTo(new[] { new IPEndPoint(IPAddress.Loopback, App.Port) }));
            Assert.That(Addresses(Host), Is.EqualTo(new[] { "http://127.0.0.1:" + App.Port }), "that address only");
            Assert.That(await Health(Host.BrowserAddress!), Is.EqualTo("ok"));
            if (HasIPv6Loopback())
            {
                Assert.That(Free(IPAddress.IPv6Loopback, App.Port), Is.True, "not IPv6's loopback address");
            }
            await Host.StopAsync();

            if (HasIPv6Loopback())
            {
                WebInterfaceHost Six = await App.Started(IPAddress.IPv6Loopback);
                Assert.That(Six.BrowserAddress, Is.EqualTo(new Uri("http://[::1]:" + App.Port + "/")), "IPv6 in brackets");
                Assert.That(await Health(Six.BrowserAddress!), Is.EqualTo("ok"));
                Assert.That(Free(IPAddress.Loopback, App.Port), Is.True, "not IPv4's loopback address");
                await Six.StopAsync();
            }
            //what PrepareHosted decides, whatever networkListening says: loopback without an address, else that address
            foreach (string Yaml in new[] { "networkListening: true\n", "networkListening: false\n" })
            {
                var Settings = new WebHostSettings { SettingsFolder = App.Folder };
                File.WriteAllText(App.In("Web.yaml"), Yaml);
                Assert.That(WebMode.PrepareHosted(Settings, null), Is.Null);
                Assert.That((Settings.ListenLocalhost, Settings.Listen, Settings.ListensOnNetwork), Is.EqualTo((true, (IPAddress?)null, (bool?)false)), Yaml);
                Assert.That(WebMode.PrepareHosted(Settings, IPAddress.Parse("192.0.2.10")), Is.Null);
                Assert.That((Settings.ListenLocalhost, Settings.Listen, Settings.ListensOnNetwork), Is.EqualTo((false, (IPAddress?)IPAddress.Parse("192.0.2.10"), (bool?)true)), Yaml);
            }
        }

        [TestCase(0)]
        [TestCase(80)]
        [TestCase(1023)]
        [TestCase(65536)]
        [TestCase(-1)]
        public async Task APortOutsideItsRange_IsRefused_AndNothingIsBuilt(int Port)
        {
            await using var App = new Application(WithPassword: false);
            WebInterfaceHost Host = App.NewHost(Port: Port);
            Assert.That(await Host.StartAsync(), Is.False);
            Assert.That(Host.State, Is.EqualTo(WebInterfaceState.Failed));
            Assert.That(Host.Problem, Is.EqualTo(new[] { "The web interface can't start: port " + Port + " can't be used.", "Choose a port from 1024 to 65535.", "The web interface was not started." }));
            Assert.That(Directory.GetFileSystemEntries(App.Folder), Is.Empty, "no keys folder, no file: nothing was prepared");
            Assert.That((App.Codes.Count, App.Lines.Count), Is.EqualTo((0, 0)));
        }

        [TestCase("0.0.0.0")]
        [TestCase("::")]
        [TestCase("255.255.255.255")]
        [TestCase("224.0.0.1")]
        [TestCase("239.255.255.250")]
        [TestCase("240.0.0.1")]
        [TestCase("169.254.10.20")]
        [TestCase("0.1.2.3")]
        [TestCase("ff02::1")]
        [TestCase("fe80::1")]
        [TestCase("fe80::1%2")]
        [TestCase("::ffff:127.0.0.1")]
        [TestCase("::ffff:192.168.1.20")]
        public async Task AnAddressThatIsNotOneOfThisComputersOwn_IsRefused_NeverEveryAddressAtOnce(string Address)
        {
            await using var App = new Application(WithPassword: false);
            WebInterfaceHost Host = App.NewHost(IPAddress.Parse(Address));
            Assert.That(await Host.StartAsync(), Is.False);
            Assert.That(Host.State, Is.EqualTo(WebInterfaceState.Failed));
            Assert.That(Host.Problem[0], Is.EqualTo("The web interface can't start: it listens only on this computer, or on one address of this computer."));
            Assert.That(Host.Problem.Last(), Is.EqualTo("The web interface was not started."));
            Assert.That(string.Join("\n", Host.Problem), Does.Not.Contain(Address), "the address is not repeated");
            Assert.That(Directory.GetFileSystemEntries(App.Folder), Is.Empty);
            Assert.That(WebInterfaceHost.IsUsableAddress(IPAddress.Parse(Address)), Is.False);
        }

        [TestCase("127.0.0.1")]
        [TestCase("::1")]
        [TestCase("192.168.1.20")]
        [TestCase("10.0.0.5")]
        [TestCase("2001:db8::5")]
        public void OneUnicastAddress_CanBeChosen(string Address)
        {
            Assert.That(WebInterfaceHost.IsUsableAddress(IPAddress.Parse(Address)), Is.True);
        }

        [Test]
        public async Task ASettingsFolderThatIsNotAFullPath_IsRefused()
        {
            await using var App = new Application(WithPassword: false);
            WebInterfaceHost Host = App.NewHost(SettingsFolder: "relative/folder");
            Assert.That(await Host.StartAsync(), Is.False);
            Assert.That(Host.Problem, Is.EqualTo(new[] { "The web interface can't start: Campertron's settings folder is not known.", "The web interface was not started." }));
        }

        [Test]
        public async Task APortInUse_FailsInFixedWords_LeavesNoListener_TriesNoOtherPort_AndTheNextStartSucceeds()
        {
            await using var App = new Application();
            int Port = WebStartTests.FreePort();
            using (var Taken = new TcpListener(IPAddress.Loopback, Port))
            {
                Taken.Start();
                WebInterfaceHost Host = App.NewHost(Port: Port);
                Assert.That(await Host.StartAsync(), Is.False);
                Assert.That(Host.State, Is.EqualTo(WebInterfaceState.Failed));
                Assert.That(Host.Problem, Is.EqualTo(new[]
                {
                    "The web interface can't start: it can't listen on port " + Port + " at the address it was given.",
                    "Another program may be using the port, or this computer may have no such address. Choose another port.",
                    "The web interface was not started."
                }));
                Assert.That((Host.EndPoints, Host.BrowserAddress, Host.App), Is.EqualTo((Array.Empty<IPEndPoint>(), (Uri?)null, (WebApplication?)null)), "no other port was tried");
                Assert.That(App.States, Is.EqualTo(new[] { WebInterfaceState.Starting, WebInterfaceState.Failed }));
                if (HasIPv6Loopback())
                {
                    Assert.That(Free(IPAddress.IPv6Loopback, Port), Is.True, "what it bound before the failure is closed");
                }
            }
            //IPv6's loopback address taken: Kestrel binds IPv4's first, then fails; what it bound is closed
            if (HasIPv6Loopback())
            {
                using var Taken = new TcpListener(IPAddress.IPv6Loopback, Port);
                Taken.Start();
                WebInterfaceHost Host = App.NewHost(Port: Port);
                Assert.That(await Host.StartAsync(), Is.False);
                Assert.That(Host.Problem[0], Is.EqualTo("The web interface can't start: it can't listen on port " + Port + " at the address it was given."));
                Assert.That(Free(IPAddress.Loopback, Port), Is.True, "IPv4's listener of the failed start is closed");
            }
            //a Failed web UI starts again, on the same port
            WebInterfaceHost Again = App.Host;
            Assert.That(await Again.StartAsync(), Is.True);
            Assert.That((Again.State, Again.Problem, Again.EndPoints.Single().Port), Is.EqualTo((WebInterfaceState.Running, Array.Empty<string>(), Port)));
            Assert.That(App.Lines, Is.Empty);
        }

        [Test]
        public async Task AnUnusableWebYaml_PasswordFile_OrKeysFolder_FailsInTheHostsWords_WithoutAPath()
        {
            await using var App = new Application(WithPassword: false);
            void Refused(IReadOnlyList<string> Problem)
            {
                Assert.That(App.Host.State, Is.EqualTo(WebInterfaceState.Failed));
                Assert.That(Problem[0], Does.StartWith("The web interface can't start: "));
                Assert.That(Problem.Last(), Is.EqualTo("The web interface was not started."));
                Assert.That(string.Join("\n", Problem), Does.Not.Contain(App.Folder).And.Not.Contain("File: ").And.Not.Contain("web mode").And.Not.Contain("--"),
                    "no path and no command line");
                Assert.That((App.Host.EndPoints.Count, App.Codes.Count, App.Lines.Count), Is.EqualTo((0, 0, 0)));
            }

            File.WriteAllText(App.In("Web.yaml"), "passwordProtection: maybe\n");
            WebInterfaceHost Host = App.NewHost();
            Assert.That(await Host.StartAsync(), Is.False);
            Refused(Host.Problem);
            Assert.That(Host.Problem[0], Is.EqualTo("The web interface can't start: Web.yaml can't be used."));
            Assert.That(Host.Problem[^2], Is.EqualTo("Fix the file in a text editor, or move it out of the settings folder: the web interface then uses its defaults (a password required)."));
            File.Delete(App.In("Web.yaml"));

            File.WriteAllText(App.In("Web.password"), "not a password record\n");
            Assert.That(await Host.StartAsync(), Is.False);
            Refused(Host.Problem);
            Assert.That(Host.Problem, Is.EqualTo(new[]
            {
                "The web interface can't start: the web UI's password file can't be used.",
                "Web.password in the settings folder is not a password record that Campertron wrote, or it can't be read, or it can't be kept from other users.",
                "To set a new password, delete the file and start the web interface again: Campertron's window then shows a one-time setup code.",
                "The web interface was not started."
            }));
            File.Delete(App.In("Web.password"));

            File.WriteAllText(App.In("Web.keys"), "a file where the keys' folder belongs");
            Assert.That(await Host.StartAsync(), Is.False);
            Refused(Host.Problem);
            Assert.That(Host.Problem[0], Is.EqualTo("The web interface can't start: Web.keys in the settings folder is a link or a file, not a folder."));
            File.Delete(App.In("Web.keys"));

            Assert.That(await Host.StartAsync(), Is.True, "once the folder is right, the same web UI starts");
            Assert.That(App.Codes.Single(), Does.Match(CodePattern.ToString()));
        }

        // ---- the setup code: the application's callback alone ----

        [Test]
        public async Task TheSetupCode_GoesOnlyToTheCallback_AtTheStartAndOnRenewal_NeverToAnOutputALineOrAPage()
        {
            TextWriter Out = Console.Out, Error = Console.Error;
            var Written = new StringWriter();
            Console.SetOut(Written);
            Console.SetError(Written);
            try
            {
                await using var App = new Application(WithPassword: false);
                WebInterfaceHost Host = await App.Started();
                Assert.That(Host.AwaitsPassword, Is.True);
                string First = App.Codes.Single();
                Assert.That(First, Does.Match(CodePattern.ToString()));
                using Browser Owner = App.Browser();
                WebPage Setup = await Owner.Get("/setup");
                Assert.That(Setup.Text(), Does.Contain(WebHostWords.Desktop.SetupIntro).And.Not.Contain("console").And.Not.Contain("log"));
                Assert.That(Setup.Xml().Descendants("button").Select(B => B.Value.Trim()), Does.Contain(WebHostWords.Desktop.NewCodeButton));

                //while the code is valid nobody can replace it
                Assert.That((await Owner.Post("/setup?handler=NewCode")).Text(), Does.Contain(WebHostWords.Desktop.CodeStillValid));
                Assert.That(App.Codes.Count, Is.EqualTo(1));
                //a wrong code: the hosted words; the failed sign-in's line to the application's sink, without what was entered
                WebPage Wrong = await Owner.Post("/setup", ("Code", "AAAA-AAAA-AAAA"), ("Password", WebTestHost.Password), ("Repeat", WebTestHost.Password));
                Assert.That(Wrong.Text(), Does.Contain(WebHostWords.Desktop.WrongCode).And.Not.Contain(SetupModel.WrongCode));
                Assert.That(App.Lines, Is.EqualTo(new[] { "Web UI: failed sign-in from 127.0.0.1 (1 failed sign-in from it since the web UI started)." }));

                //older than thirty minutes: refused, and a new one goes to the callback on request
                App.Now = App.Now.AddMinutes(30);
                WebPage Expired = await Owner.Post("/setup", ("Code", First), ("Password", WebTestHost.Password), ("Repeat", WebTestHost.Password));
                Assert.That(Expired.Text(), Does.Contain(WebHostWords.Desktop.ExpiredCode));
                WebPage Fresh = await Owner.Post("/setup?handler=NewCode");
                Assert.That(Fresh.Text(), Does.Contain(WebHostWords.Desktop.NewCodeWritten));
                Assert.That(App.Codes.Count, Is.EqualTo(2));
                string Second = App.Codes.Last();
                Assert.That(Second, Does.Match(CodePattern.ToString()).And.Not.EqualTo(First));
                foreach (WebPage Page in new[] { Setup, Wrong, Expired, Fresh })
                {
                    Assert.That(Page.Body, Does.Not.Contain(First).And.Not.Contain(Second), "never on a page");
                    Assert.That(Page.Response.Headers.Location?.OriginalString ?? "", Does.Not.Contain(First).And.Not.Contain(Second), "never in an address");
                }
                WebPage Done = await Owner.Post("/setup", ("Code", Second), ("Password", WebTestHost.Password), ("Repeat", WebTestHost.Password));
                Assert.That(Done.Location, Is.EqualTo("/signin?notice=password-set"), "no automatic sign-in: the browser signs in with the password");
                Assert.That(Host.AwaitsPassword, Is.False);
                Assert.That((await Owner.Get("/signin")).Text(), Does.Contain(WebHostWords.Desktop.ForgotPassword));

                await Host.StopAsync();
                Assert.That(Written.ToString(), Is.Empty, "nothing on standard output or standard error");
                string Everything = string.Join("\n", App.Lines);
                Assert.That(Everything, Does.Not.Contain(First).And.Not.Contain(Second).And.Not.Contain("setup code"), "never on a line");
                foreach (DictionaryEntry Variable in Environment.GetEnvironmentVariables())
                {
                    Assert.That(Variable.Value?.ToString() ?? "", Does.Not.Contain(First).And.Not.Contain(Second), "never in an environment variable");
                }
                Assert.That(string.Join(" ", Environment.GetCommandLineArgs()), Does.Not.Contain(First).And.Not.Contain(Second));
            }
            finally
            {
                Console.SetOut(Out);
                Console.SetError(Error);
            }
        }

        [Test]
        public async Task ACallbackOrALineSinkThatFails_LeavesTheWebUIRunning()
        {
            await using var App = new Application(WithPassword: false);
            WebInterfaceHost Host = App.NewHost(SetupCode: Code => throw new InvalidOperationException("the application's callback failed"),
                Line: Text => throw new InvalidOperationException("the application's sink failed"));
            Assert.That(await Host.StartAsync(), Is.True);
            Assert.That(Host.State, Is.EqualTo(WebInterfaceState.Running));
            using Browser Owner = App.Browser();
            await Owner.Get("/setup");
            WebPage Wrong = await Owner.Post("/setup", ("Code", "AAAA-AAAA-AAAA"), ("Password", WebTestHost.Password), ("Repeat", WebTestHost.Password));
            Assert.That(Wrong.Status, Is.EqualTo(HttpStatusCode.OK), "the failed sign-in's line failed; the page did not");
            Assert.That(Wrong.Text(), Does.Contain(WebHostWords.Desktop.WrongCode));
        }

        // ---- the lifetime: the process's signals stay the application's ----

        [Test]
        public async Task TheHostedWebUI_TakesNoSignalOfTheProcess_AndWebModeKeepsTheConsolesLifetime()
        {
            await using var App = new Application();
            WebInterfaceHost Host = await App.Started();
            IHostLifetime[] Hosted = Host.App!.Services.GetServices<IHostLifetime>().ToArray();
            Assert.That(Hosted.Select(L => L.GetType().Name), Is.EqualTo(new[] { "WebHostedLifetime" }), "one lifetime, the hosted one: no ConsoleLifetime");
            Assert.That(Host.App.Services.GetRequiredService<IHostLifetime>(), Is.TypeOf<WebHostedLifetime>());

            await using WebTestHost Standalone = await WebTestHost.Start(WithPassword: true);
            Assert.That(Standalone.App.Services.GetRequiredService<IHostLifetime>().GetType().Name, Is.EqualTo("ConsoleLifetime"), "web mode's own: its SIGTERM and Ctrl+C stop it (D92)");
            Assert.That(Standalone.Settings.Hosted, Is.Null);
            Assert.That(Standalone.Settings.Words, Is.SameAs(WebHostWords.Console));
        }

        [Test]
        public async Task AStopTheApplicationDidNotAsk_IsSaidInFixedWords_NothingRestartsIt_AndAStartDoes()
        {
            await using var App = new Application();
            WebInterfaceHost Host = await App.Started();
            Host.App!.Services.GetRequiredService<IHostApplicationLifetime>().StopApplication();
            await Eventually(() => Host.State == WebInterfaceState.Stopped, "the web UI stopped");
            Assert.That(Host.Problem, Is.EqualTo(WebInterfaceHost.EndedByItselfText));
            Assert.That(App.States.Skip(2), Is.EqualTo(new[] { WebInterfaceState.Stopping, WebInterfaceState.Stopped }));
            Assert.That(Free(IPAddress.Loopback, App.Port), Is.True);
            await Task.Delay(200);
            Assert.That(Host.State, Is.EqualTo(WebInterfaceState.Stopped), "nothing restarts it");
            Assert.That(await Host.StartAsync(), Is.True);
            Assert.That(Host.Problem, Is.Empty);
        }

        // ---- the lifecycle ----

        [Test]
        public async Task AStartWhileItStartsOrRuns_IsRefused_AndThereIsNeverASecondWebUI()
        {
            await using var App = new Application();
            using var Hold = new ManualResetEventSlim(false);
            WebInterfaceHost Host = App.NewHost(More: Settings => Hold.Wait(Long));
            Task<bool> First = Host.StartAsync();
            Assert.That(Host.State, Is.EqualTo(WebInterfaceState.Starting));
            Assert.That(await Host.StartAsync(), Is.False, "refused while it starts");
            Hold.Set();
            Assert.That(await First, Is.True);
            WebApplication Running = Host.App!;
            Assert.That(await Host.StartAsync(), Is.False, "refused while it runs");
            Assert.That((Host.State, Host.App), Is.EqualTo((WebInterfaceState.Running, Running)));
            Assert.That(App.States, Is.EqualTo(new[] { WebInterfaceState.Starting, WebInterfaceState.Running }));
        }

        [Test]
        public async Task AStopWhileItStarts_EndsItStopped_WithNothingListening()
        {
            await using var App = new Application();
            using var Hold = new ManualResetEventSlim(false);
            WebInterfaceHost Host = App.NewHost(More: Settings => Hold.Wait(Long));
            Task<bool> Start = Host.StartAsync();
            Task Stop = Host.StopAsync();
            Assert.That(Host.State, Is.EqualTo(WebInterfaceState.Stopping));
            Assert.That(Host.StopAsync(), Is.SameAs(Stop), "asked again: the same stop");
            Assert.That(await Host.StartAsync(), Is.False, "no start while it stops");
            Hold.Set();
            await Stop.WaitAsync(Long);
            Assert.That(await Start, Is.False);
            Assert.That((Host.State, Host.Problem, Host.EndPoints, Host.App), Is.EqualTo((WebInterfaceState.Stopped, Array.Empty<string>(), Array.Empty<IPEndPoint>(), (WebApplication?)null)));
            Assert.That(App.States, Is.EqualTo(new[] { WebInterfaceState.Starting, WebInterfaceState.Stopping, WebInterfaceState.Stopped }));
            Assert.That(Free(IPAddress.Loopback, App.Port), Is.True);
        }

        [Test]
        public async Task EachStart_BuildsANewWebUI_SessionsEnd_TheKeysAndThePasswordStay_AndCyclesLeaveNothingBehind()
        {
            await using var App = new Application();
            WebInterfaceHost Host = await App.Started();
            WebApplication First = Host.App!;
            using Browser Owner = await App.SignedIn();
            Assert.That((await Owner.StartPage()).Status, Is.EqualTo(HttpStatusCode.OK));
            string[] Keys = Directory.GetFiles(App.In("Web.keys")).Select(Path.GetFileName).OrderBy(N => N, StringComparer.Ordinal).ToArray()!;
            await Host.StopAsync();

            Assert.That(await Host.StartAsync(), Is.True);
            Assert.That(Host.App, Is.Not.SameAs(First), "a new web UI");
            Assert.That((await Owner.Get("/")).Location, Is.EqualTo("/signin"), "the sessions were the last web UI's");
            using Browser Again = await App.SignedIn();
            Assert.That(Directory.GetFiles(App.In("Web.keys")).Select(Path.GetFileName).OrderBy(N => N, StringComparer.Ordinal), Is.EqualTo(Keys), "the same keys");
            await Host.StopAsync();

            for (int i = 0; i < 5; i++)
            {
                Assert.That(await Host.StartAsync(), Is.True, "cycle " + i);
                Assert.That(await Health(Host.BrowserAddress!), Is.EqualTo("ok"));
                await Host.StopAsync();
                Assert.That((Host.State, Free(IPAddress.Loopback, App.Port)), Is.EqualTo((WebInterfaceState.Stopped, true)), "cycle " + i);
            }
            Assert.That(App.Controller.View().Generation, Is.Zero);
            Assert.That(App.Controller.View().ShuttingDown, Is.False, "seven stops, and the application's monitoring was never shut down");
        }

        [Test]
        public async Task TheDisposal_StopsIt_AndRefusesEveryLaterStart()
        {
            await using var App = new Application();
            WebInterfaceHost Host = await App.Started();
            await Host.DisposeAsync();
            Assert.That(Host.State, Is.EqualTo(WebInterfaceState.Stopped));
            Assert.That(Free(IPAddress.Loopback, App.Port), Is.True);
            Assert.ThrowsAsync<ObjectDisposedException>(() => Host.StartAsync());
            await Host.StopAsync();
            await Host.DisposeAsync();
            Assert.That(Host.State, Is.EqualTo(WebInterfaceState.Stopped));
        }

        // ---- the borrowed monitoring (M3) ----

        [Test]
        public async Task TheBorrowedMonitoring_IsTheApplications_NeverStartedByTheStart_NorStoppedByTheStop_AndBothInterfacesActOnIt()
        {
            await using var App = new Application(Ready: true);
            WebInterfaceHost Host = await App.Started();
            WebMonitoring Monitoring = App.Service<WebMonitoring>();
            Assert.That((Monitoring.Owned, Monitoring.Controller), Is.EqualTo((false, App.Controller)), "the application's controller, no second one");
            Assert.That(App.Controller.View().Generation, Is.Zero, "outputTo is Email, and the web UI's start started nothing (web mode's would)");

            using Browser Owner = await App.SignedIn();
            WebPage Idle = await Owner.Get("/monitoring");
            Assert.That(Idle.Text(), Does.Contain(WebHostWords.Desktop.MonitoringIntro).And.Contain(WebHostWords.Desktop.MonitoringStopHelp).And.Not.Contain(WebMonitoringWording.Intro));
            Assert.That(State(Idle), Is.EqualTo("Not running."));

            //the application starts it: the web UI shows it
            App.Controller.Act(MonitoringControlAction.Start, App.Controller.View().Token);
            App.Waits.Await();
            WebPage Running = await Waiting(Owner);
            Assert.That(App.Lines.Where(L => L.StartsWith("APPLICATION'S MONITORING: ", StringComparison.Ordinal)), Is.EqualTo(new[] { "APPLICATION'S MONITORING: started (Email; 1 search checked every minute)." }),
                "its lines are the application's, never the web UI's");

            //the web UI stops: the monitoring goes on, its lock held
            await Host.StopAsync();
            MonitoringControlView After = App.Controller.View();
            Assert.That((After.Status.IsRunning, After.ShuttingDown, After.Generation), Is.EqualTo((true, false, 1L)));
            Assert.That(LockIsHeld(App.Folder), Is.True);

            //a new web UI shows the same monitoring, and its Stop stops it: one monitoring for both
            Assert.That(await Host.StartAsync(), Is.True);
            using Browser Later = await App.SignedIn();
            WebPage Shown = await Waiting(Later);
            await Act(Later, "stop", Shown);
            WebPage Stopped = await NotRunning(Later);
            Assert.That((App.Controller.View().Status.IsRunning, App.Controller.View().Generation, LockIsHeld(App.Folder)), Is.EqualTo((false, 1L, false)));
            //and its Start starts it
            await Act(Later, "start", Stopped);
            App.Waits.Await();
            await Waiting(Later);
            Assert.That(App.Controller.View().Generation, Is.EqualTo(2));
            await Host.StopAsync();
            Assert.That(App.Controller.View().Status.IsRunning, Is.True, "the web UI's stop left it running");
            Assert.That(Free(IPAddress.Loopback, App.Port), Is.True);
        }

        [Test]
        public async Task ARefreshInTheHostedWebUI_PausesTheBorrowedMonitoring_AndStartsItAgain_EvenWhenTheWebUIStopsMeanwhile()
        {
            await using var App = new Application(Ready: true);
            using var Began = new SemaphoreSlim(0);
            WebInterfaceHost Host = await App.Started(More: Settings => Settings.Refresh = new WebRefreshSeams
            {
                Run = (Request, Progress, Token) =>
                {
                    Began.Release();
                    Token.WaitHandle.WaitOne(Long);
                    return new RidbRefreshResult(RidbRefreshOutcome.Canceled, RidbRefreshStage.AcquiringLock, false, null, TimeSpan.Zero, RidbRefreshResult.NoProblems, null, null, true);
                }
            });
            App.Controller.Act(MonitoringControlAction.Start, App.Controller.View().Token);
            App.Waits.Await();
            await Eventually(() => App.Controller.View().Phase == MonitoringControlPhase.Running, "running");

            WebRefresh Refresh = App.Service<WebRefresh>();
            Assert.That(Refresh.Begin(Refresh.View().Token), Is.EqualTo(WebRefreshOutcome.Accepted));
            Assert.That(await Began.WaitAsync(Long), Is.True);
            Assert.That((App.Controller.View().Paused, App.Controller.View().Status.IsRunning), Is.EqualTo((true, false)), "paused for the refresh");

            //the web UI stops during the refresh: the refresh ends canceled, and the application's monitoring starts again
            await Host.StopAsync().WaitAsync(Long);
            App.Waits.Await();
            await Eventually(() => App.Controller.View() is { Generation: 2, Phase: MonitoringControlPhase.Running, Paused: false }, "started again after the refresh");
            Assert.That((App.Controller.View().ThisStart!.AfterRefresh, App.Controller.View().ShuttingDown), Is.EqualTo((true, false)));
        }

        // ---- v0.7.0's PR C (D197): the application's news of an installed refresh, and its hold after a block ----

        [Test]
        public async Task ARefreshInTheHostedWebUI_ThatInstalledNewData_TellsTheApplicationOnce_AndOneThatInstalledNothing_Never()
        {
            await using var App = new Application(Ready: true);
            var Told = new ConcurrentQueue<string>();
            var Outcomes = new ConcurrentQueue<RidbRefreshResult>(new[]
            {
                new RidbRefreshResult(RidbRefreshOutcome.Canceled, RidbRefreshStage.Downloading, false, null, TimeSpan.Zero, RidbRefreshResult.NoProblems, null, null, true),
                new RidbRefreshResult(RidbRefreshOutcome.DownloadFailed, RidbRefreshStage.Downloading, false, null, TimeSpan.Zero, RidbRefreshResult.NoProblems, null, null, false),
                new RidbRefreshResult(RidbRefreshOutcome.Refreshed, RidbRefreshStage.Completed, true, App.Now, TimeSpan.FromSeconds(1), RidbRefreshResult.NoProblems, null, null, false)
            });
            WebInterfaceHost Host = await App.Started(Refreshed: () => Told.Enqueue("refreshed"), More: Settings => Settings.Refresh = new WebRefreshSeams
            {
                Run = (Request, Progress, Token) => Outcomes.TryDequeue(out RidbRefreshResult? Next) ? Next : throw new AssertionException("one refresh too many")
            });
            WebRefresh Refresh = App.Service<WebRefresh>();
            for (int Each = 1; Each <= 3; Each++)
            {
                int Before = App.Lines.Count;
                Assert.That(Refresh.Begin(Refresh.View().Token), Is.EqualTo(WebRefreshOutcome.Accepted));
                //its result's line comes just before the application is told
                await Eventually(() => App.Lines.Count > Before && !Refresh.View().IsRunning, "refresh " + Each + " ended");
                await Task.Delay(Each == 3 ? 0 : 50);
            }
            await Eventually(() => !Told.IsEmpty, "the application was told");
            await Task.Delay(100);
            Assert.That(Told, Is.EqualTo(new[] { "refreshed" }), "once, for the refresh that installed new data only");
            await Host.StopAsync();
        }

        [Test]
        public async Task TheLentHold_IsTheHostedWebUIsHold_ABlockOfEitherHoldsBoth_AndTheApplicationIsTold()
        {
            await using var App = new Application(Ready: true);
            var Hold = new BlockHold(TimeProvider.System);
            int Begun = 0;
            WebInterfaceHost Host = await App.Started(Hold: Hold, HoldBegun: () => Interlocked.Increment(ref Begun));
            WebResultsRuns Runs = App.Service<WebResultsRuns>();
            Assert.That((Runs.IsCoolingDown, Runs.CooldownText()), Is.EqualTo((false, (string?)null)));
            //the application's monitoring or its own window was blocked: this web UI's searches wait too
            Hold.Begin();
            Assert.That(Runs.IsCoolingDown, Is.True);
            Assert.That(Runs.CooldownText(), Does.StartWith("recreation.gov limited Campertron's requests. Start is available again in "));
            using Browser Owner = await App.SignedIn();
            Assert.That(WebUtility.HtmlDecode((await Owner.Get("/results")).Body), Does.Contain("recreation.gov limited Campertron's requests."));
            Assert.That(Begun, Is.Zero, "the application's own block is its own news");

            //this web UI's search blocked: the application's hold, and the application told once; a run that was not blocked tells nothing
            var Other = new BlockHold(TimeProvider.System);
            await Host.StopAsync();
            WebInterfaceHost Second = await App.Started(Hold: Other, HoldBegun: () => Interlocked.Increment(ref Begun));
            WebResultsRuns Again = App.Service<WebResultsRuns>();
            Again.End(new WebResultsRun(1, null!, Array.Empty<string>(), 0), Blocked: false);
            Assert.That((Other.IsSet, Begun), Is.EqualTo((false, 0)));
            Again.End(new WebResultsRun(2, null!, Array.Empty<string>(), 0), Blocked: true);
            Assert.That((Other.IsActive, Begun), Is.EqualTo((true, 1)));
            //a failing application callback is its own: the hold stands
            WebInterfaceHost Third = App.NewHost(Hold: new BlockHold(TimeProvider.System), HoldBegun: () => throw new InvalidOperationException("the application's own failure"));
            await Second.StopAsync();
            Assert.That(await Third.StartAsync(), Is.True);
            WebResultsRuns Failing = App.Service<WebResultsRuns>();
            Assert.DoesNotThrow(() => Failing.End(new WebResultsRun(3, null!, Array.Empty<string>(), 0), Blocked: true));
            Assert.That(Failing.IsCoolingDown, Is.True);
            await Third.StopAsync();
        }

        [Test]
        public async Task WithoutALentHold_TheHostedWebUIKeepsItsOwn_AsWebModeDoes()
        {
            await using var App = new Application(Ready: true);
            WebInterfaceHost Host = await App.Started();
            WebResultsRuns Runs = App.Service<WebResultsRuns>();
            Runs.End(new WebResultsRun(1, null!, Array.Empty<string>(), 0), Blocked: true);
            Assert.That(Runs.IsCoolingDown, Is.True);
            await Host.StopAsync();
            Assert.That(await Host.StartAsync(), Is.True);
            Assert.That(App.Service<WebResultsRuns>().IsCoolingDown, Is.False, "each start's web UI has its own hold, empty at its start");
            await Host.StopAsync();
        }

        // ---- the hosted words and the web UI's protections ----

        [Test]
        public async Task TheHostedPages_NameTheApplicationsWindow_InEveryPlaceThatNamedTheConsole()
        {
            await using var App = new Application(Ready: true);
            WebInterfaceHost Host = await App.Started(More: Settings => Settings.MapFailingPage = true);
            using Browser Owner = await App.SignedIn();
            WebPage Confirm = await Owner.Get("/settings/system?confirm=refresh");
            Assert.That(Confirm.Text(), Does.Contain(WebHostWords.Desktop.RefreshConfirmationAfter).And.Not.Contain(WebSystemWording.ConfirmationAfter));
            WebPage TurnOn = await Owner.Get("/guided-setup/email/turn-on");
            Assert.That(TurnOn.Text(), Does.Contain(WebHostWords.Desktop.TurnOnHelp(GuidedSetupMethod.Email)).And.Not.Contain(WebGuidedSetupWording.TurnOnHelp(GuidedSetupMethod.Email)));
            WebPage Done = await Owner.Get("/guided-setup/email/done");
            Assert.That(Done.Text(), Does.Contain(WebHostWords.Desktop.MonitoringNotRunning).And.Not.Contain(WebGuidedSetupWording.MonitoringNotRunning));
            WebPage Failed = await Owner.Get("/test/fail");
            Assert.That(Failed.Status, Is.EqualTo(HttpStatusCode.InternalServerError));
            Assert.That(Failed.Text(), Does.Contain(WebHostWords.Desktop.Unexpected).And.Not.Contain("secret detail"));
            Assert.That(App.Lines, Has.Some.EqualTo("Web UI: a request failed unexpectedly (InvalidOperationException); the browser was shown an error page."),
                "the line goes to the application's sink");

            //a refused start of the application's monitoring, on the web UI's monitoring page: the hosted web UI's fix, neither the
            //application's own sentence nor web mode's
            App.Prepare = () => throw new IOException("detail");
            WebPage Refused = await Act(Owner, "start", await Owner.Get("/monitoring"));
            Refused = await Until(Owner, P => Said(P, "not-started") != null, "the refused start");
            Assert.That(Said(Refused, "not-started"), Is.EqualTo("Error: email mode can't start: Campertron couldn't read its campground data, so it can't prepare the searches' campsite details. "
                + WebMonitoringWording.Desktop.NoCampgroundDataFix + " Nothing was searched or sent."));
            Assert.That(Refused.Body, Does.Not.Contain("APPLICATION:").And.Not.Contain(WebMonitoringWording.Host.NoCampgroundDataFix));
            MonitoringControlStart Start = App.Controller.View().ThisStart!;
            Assert.That(Start.Lines[1], Is.EqualTo(ApplicationWords.NoCampgroundDataFix), "the controller keeps its own host's words");
            Assert.That(Start.LinesFor(WebMonitoringWording.Desktop), Is.EqualTo(new[] { Start.Lines[0], WebMonitoringWording.Desktop.NoCampgroundDataFix, Start.Lines[2] }));
            await Host.StopAsync();
        }

        [Test]
        public async Task WebModesWords_AreTheConstantsTheyWereBefore()
        {
            WebHostWords Console_ = WebHostWords.Console;
            Assert.That(Console_.Hosted, Is.False);
            Assert.That(new[] { Console_.WrongCode, Console_.ExpiredCode, Console_.NotSaved, Console_.NewCodeWritten, Console_.CodeStillValid },
                Is.EqualTo(new[] { SetupModel.WrongCode, SetupModel.ExpiredCode, SetupModel.NotSaved, SetupModel.NewCodeWritten, SetupModel.CodeStillValid }));
            Assert.That((Console_.SetupIntro, Console_.NewCodeIntro, Console_.NewCodeButton, Console_.ForgotPassword), Is.EqualTo(((string?)null, (string?)null, (string?)null, (string?)null)),
                "web mode's pages keep their own markup");
            Assert.That(new[] { Console_.Unexpected, Console_.RefreshConfirmationAfter, Console_.RefreshRestartNote, Console_.MonitoringIntro, Console_.MonitoringStopHelp, Console_.MonitoringNotRunning },
                Is.EqualTo(new[] { WebFixedPages.UnexpectedText, WebSystemWording.ConfirmationAfter, WebSystemWording.RestartNote, WebMonitoringWording.Intro, WebMonitoringWording.StopHelp,
                    WebGuidedSetupWording.MonitoringNotRunning }));
            Assert.That((Console_.MonitoringLive, Console_.Monitoring), Is.EqualTo((WebMonitoringWording.Live, WebMonitoringWording.Host)));
            foreach (GuidedSetupMethod Method in Enum.GetValues<GuidedSetupMethod>())
            {
                Assert.That(Console_.TurnOnHelp(Method), Is.EqualTo(WebGuidedSetupWording.TurnOnHelp(Method)));
            }
            Assert.That(WebFixedPages.UnexpectedText, Is.EqualTo("Campertron could not show this page because of an unexpected error. Nothing was changed. Campertron's console output says more."),
                "web mode's own words, as before");
            //the hosted words name the window, never the console, a log, a command line or a container
            WebHostWords Desktop = WebHostWords.Desktop;
            string Hosted = string.Join("\n", new[] { Desktop.WrongCode, Desktop.ExpiredCode, Desktop.NotSaved, Desktop.NewCodeWritten, Desktop.CodeStillValid, Desktop.SetupIntro!,
                Desktop.NewCodeIntro!, Desktop.NewCodeButton!, Desktop.ForgotPassword!, Desktop.RefreshConfirmationAfter, Desktop.RefreshRestartNote, Desktop.MonitoringIntro,
                Desktop.MonitoringStopHelp, Desktop.MonitoringNotRunning, Desktop.MonitoringLive.SignedOut, WebMonitoringWording.Desktop.NoCacheFolderFix,
                WebMonitoringWording.Desktop.NoCampgroundDataFix, WebMonitoringWording.Desktop.BlockedFix, WebMonitoringWording.Desktop.UnavailableShuttingDown,
                WebMonitoringWording.Desktop.ShuttingDownText });
            Assert.That(Hosted, Does.Not.Contain("console").And.Not.Contain(" log").And.Not.Contain("--").And.Not.Contain("container").And.Not.Contain("web mode"));
            Assert.That(Desktop.Hosted, Is.True);
        }

        [Test]
        public async Task TheHostedWebUI_KeepsEveryRequestCheck_TheSignIn_TheHostAndOriginChecks_AndTheAntiforgeryToken()
        {
            await using var App = new Application();
            await App.Started();
            using Browser Visitor = App.Browser();
            Assert.That((await Visitor.Get("/")).Location, Is.EqualTo("/signin"), "no automatic sign-in");
            await Visitor.Get("/signin");
            Visitor.Token = null;
            Assert.That((await Visitor.Post("/signin", ("Password", WebTestHost.Password))).Status, Is.EqualTo(HttpStatusCode.BadRequest), "the antiforgery token");
            await Visitor.Get("/signin");
            Visitor.Origin = "http://evil.example";
            Assert.That((await Visitor.Post("/signin", ("Password", WebTestHost.Password))).Status, Is.EqualTo(HttpStatusCode.Forbidden), "the Origin check");
            Visitor.Origin = App.Host.BrowserAddress!.GetLeftPart(UriPartial.Authority);
            Assert.That((await Visitor.Post("/signin", ("Password", "a wrong password"))).Status, Is.EqualTo(HttpStatusCode.OK), "a wrong password signs nobody in");
            Assert.That((await Visitor.Get("/")).Location, Is.EqualTo("/signin"));

            using Browser Rebound = App.Browser();
            Rebound.Headers["Host"] = "evil.example";
            WebPage Refused = await Rebound.Get("/signin");
            Assert.That(Refused.Status, Is.EqualTo(HttpStatusCode.BadRequest), "the Host check (DNS rebinding)");
            Assert.That(Refused.Body, Does.Not.Contain("evil"));
            Assert.That((await App.SignedIn()).Cookie(CampertronWebHost.SessionCookie(new WebKeyRepository(App.Folder).InstanceId())), Is.Not.Null, "the password signs in");
        }

        // ---- one address of this computer, chosen for one start (v0.7.0's PR D, D198; D195 M4) ----

        // an address this computer doesn't have now is refused before anything is prepared or bound, in fixed words that don't repeat it;
        // nothing else is tried instead (the documentation blocks are never a computer's address)
        [TestCase("192.0.2.10")]
        [TestCase("198.51.100.7")]
        [TestCase("2001:db8::10")]
        public async Task AnAddressThisComputerDoesntHaveNow_IsRefusedBeforeAnythingIsPreparedOrBound_AndNoOtherIsTried(string Address)
        {
            await using var App = new Application(WithPassword: false);
            WebInterfaceHost Host = App.NewHost(IPAddress.Parse(Address));
            Assert.That(await Host.StartAsync(), Is.False);
            Assert.That((Host.State, Host.EndPoints.Count), Is.EqualTo((WebInterfaceState.Failed, 0)));
            Assert.That(Host.Problem, Is.EqualTo(WebInterfaceHost.NotThisComputersText));
            Assert.That(Host.Problem, Is.EqualTo(new[]
            {
                "The web interface can't start: this computer doesn't have the address it was given now.",
                "Its network connection may have changed or ended. Choose an address this computer has, or this computer only. No other address was tried.",
                "The web interface was not started."
            }));
            Assert.That(string.Join("\n", Host.Problem), Does.Not.Contain(Address), "the address is not repeated");
            Assert.That(Directory.GetFileSystemEntries(App.Folder), Is.Empty, "no keys folder, no file: nothing was prepared");
            Assert.That((Free(IPAddress.Loopback, App.Port), App.Codes.Count, App.Lines.Count), Is.EqualTo((true, 0, 0)), "nothing listens, on loopback either");
            Assert.That(WebAddresses.IsThisComputers(IPAddress.Parse(Address)), Is.False);
        }

        // An address the check let through that the system then refuses to bind (gone in between): the bind's fixed words, never the
        // socket's text, and nothing listening. With the password off on the network, the start is refused without the confirmation
        // of that start, before anything is built; with it, it goes on to its bind. Loopback and the password on need none (D81)
        [Test]
        public async Task WithThePasswordOff_AStartOnTheNetwork_NeedsTheConfirmationOfThatStart_AndAnAddressGoneAtTheBind_IsSaidInFixedWords()
        {
            IPAddress Gone = IPAddress.Parse("192.0.2.10");
            await using var App = new Application(WithPassword: false, WebYaml: "passwordProtection: false\n");
            Assert.That(WebInterfaceHost.PasswordIsOff(App.Folder), Is.True);

            WebInterfaceHost Unconfirmed = App.NewHost(Gone, HasAddress: _ => true);
            Assert.That(await Unconfirmed.StartAsync(), Is.False);
            Assert.That((Unconfirmed.State, Unconfirmed.Problem), Is.EqualTo((WebInterfaceState.Failed, WebInterfaceHost.NotConfirmedText)));
            Assert.That(Unconfirmed.Problem, Is.EqualTo(new[]
            {
                "The web interface can't start: its password is turned off, and it starts on the network without a password only when you confirm that at this start.",
                "Start it again and confirm, or turn on Require a password in the web interface's settings.",
                "The web interface was not started."
            }));
            Assert.That(await Unconfirmed.StartAsync(), Is.False, "a start again is asked again: no earlier answer is kept");
            Assert.That(Unconfirmed.Problem, Is.EqualTo(WebInterfaceHost.NotConfirmedText));

            WebInterfaceHost Confirmed = App.NewHost(Gone, NoPasswordConfirmed: true, HasAddress: _ => true);
            Assert.That(await Confirmed.StartAsync(), Is.False);
            Assert.That(Confirmed.Problem, Is.EqualTo(WebMode.CantListen(App.Port, WebStartWords.Desktop)), "confirmed, it went on to the bind, which the system refused");
            Assert.That(string.Join("\n", Confirmed.Problem), Does.Not.Contain("192.0.2").And.Not.Contain("Exception").And.Not.Contain("assign"));
            Assert.That(Free(IPAddress.Loopback, App.Port), Is.True);

            // this computer only, with the password off: as before (D81), no confirmation
            WebInterfaceHost Local = await App.Started();
            Assert.That(Local.EndPoints.Select(E => E.Address), Has.All.Matches<IPAddress>(IPAddress.IsLoopback));
            await Local.StopAsync();

            // the password on: no confirmation on the network either (the bind decides)
            File.WriteAllText(App.In("Web.yaml"), "passwordProtection: true\n");
            Assert.That(WebInterfaceHost.PasswordIsOff(App.Folder), Is.False);
            WebInterfaceHost Protected = App.NewHost(Gone, HasAddress: _ => true);
            Assert.That(await Protected.StartAsync(), Is.False);
            Assert.That(Protected.Problem, Is.EqualTo(WebMode.CantListen(App.Port, WebStartWords.Desktop)));
        }

        [Test]
        public async Task WhetherThePasswordIsOff_IsReadAsAStartReadsWebYaml()
        {
            await using var App = new Application(WithPassword: false);
            Assert.That(WebInterfaceHost.PasswordIsOff(App.Folder), Is.False, "no Web.yaml: the defaults, a password required");
            foreach ((string Yaml, bool Off) in new[] { ("passwordProtection: false\n", true), ("passwordProtection: true\nnetworkListening: false\n", false),
                ("networkListening: true\n", false), ("passwordProtection: [\n", false), ("passwordProtection: false\nnetworkListening: false\n", true), ("passwordProtection: false\nnoSuchKey: 1\n", false) })
            {
                File.WriteAllText(App.In("Web.yaml"), Yaml);
                Assert.That(WebInterfaceHost.PasswordIsOff(App.Folder), Is.EqualTo(Off), Yaml);
            }
            File.WriteAllText(App.In("Web.yaml"), "passwordProtection: [\n");
            WebInterfaceHost Refused = App.NewHost(IPAddress.Parse("127.0.0.1"));
            Assert.That(await Refused.StartAsync(), Is.False);
            Assert.That(Refused.Problem[0], Is.EqualTo("The web interface can't start: Web.yaml can't be used."), "a file that can't be used is the start's own refusal");
        }

        // One chosen address, another loopback address standing for an address of the local network on Linux and Windows (the
        // network itself: the namespace case below): it alone is bound (not 127.0.0.1, not ::1, never every address), the browser's
        // address is it, and the sign-in, the Host check and the Origin check hold there as on this computer only
        [Test]
        [Platform(Include = "Linux,Win")]
        public async Task OneChosenAddress_IsTheOnlyOneBound_ItsBrowserAddressIsIt_AndTheSignInHostAndOriginChecksHoldThere()
        {
            await using var App = new Application();
            IPAddress Chosen = IPAddress.Parse("127.0.0.2");
            WebInterfaceHost Host = await App.Started(Chosen);
            Assert.That(Host.EndPoints, Is.EqualTo(new[] { new IPEndPoint(Chosen, App.Port) }));
            Assert.That(Addresses(Host), Is.EqualTo(new[] { "http://127.0.0.2:" + App.Port }));
            Assert.That(Host.BrowserAddress, Is.EqualTo(new Uri("http://127.0.0.2:" + App.Port + "/")));
            Assert.That(await Health(Host.BrowserAddress!), Is.EqualTo("ok"));
            Assert.That(Free(IPAddress.Loopback, App.Port), Is.True, "not 127.0.0.1");
            if (HasIPv6Loopback())
            {
                Assert.That(Free(IPAddress.IPv6Loopback, App.Port), Is.True, "not ::1");
            }
            Assert.That(App.Service<WebHostSettings>().ListensOnNetwork, Is.False, "a loopback address is this computer's");

            using Browser Visitor = App.Browser();
            Assert.That((await Visitor.Get("/")).Location, Is.EqualTo("/signin"), "no automatic sign-in");
            await Visitor.Get("/signin");
            Visitor.Origin = "http://127.0.0.1:" + App.Port;
            Assert.That((await Visitor.Post("/signin", ("Password", WebTestHost.Password))).Status, Is.EqualTo(HttpStatusCode.Forbidden), "another origin, even this computer's");
            using Browser Rebound = App.Browser();
            Rebound.Headers["Host"] = "evil.example:" + App.Port;
            Assert.That((await Rebound.Get("/signin")).Status, Is.EqualTo(HttpStatusCode.BadRequest), "the Host check");
            Assert.That((await App.SignedIn()).Cookie(CampertronWebHost.SessionCookie(new WebKeyRepository(App.Folder).InstanceId())), Is.Not.Null,
                "the password signs in at the chosen address, its own origin");
            await Host.StopAsync();
            Assert.That(Free(Chosen, App.Port), Is.True, "the stop closed it");
        }

        // The local network on a real address that is not loopback (D198): the one deliberate exception to the tests' loopback rule,
        // so it runs only in an isolated network namespace whose only interfaces are loopback and the one that holds the addresses
        // CAMPERTRON_BEAM_LAN_TEST and CAMPERTRON_BEAM_LAN_TEST6 name, with no gateway (maintainer-procedures.md §Beam's network tests
        // in a namespace: the same namespace and variables as Beam's local network cases). Everywhere else it is ignored, CI's
        // containment included; where the namespace is not isolated it fails before it binds anything. Linux only
        [Test]
        [Platform(Include = "Linux")]
        public async Task LocalNetwork_InAnIsolatedNamespace_TheHostedWebUIListensOnTheChosenAddressOnly_IPv4AndIPv6_AndAnAddressGoneIsRefused()
        {
            string? Named = Environment.GetEnvironmentVariable("CAMPERTRON_BEAM_LAN_TEST");
            string? Named6 = Environment.GetEnvironmentVariable("CAMPERTRON_BEAM_LAN_TEST6");
            if (string.IsNullOrEmpty(Named) || string.IsNullOrEmpty(Named6))
            {
                Assert.Ignore("runs only in an isolated network namespace (CAMPERTRON_BEAM_LAN_TEST, CAMPERTRON_BEAM_LAN_TEST6)");
            }
            IPAddress Lan = IPAddress.Parse(Named!);
            IPAddress Lan6 = IPAddress.Parse(Named6!);
            // the isolation, checked before any socket: loopback and the one interface with the addresses, no gateway anywhere
            System.Net.NetworkInformation.NetworkInterface[] Interfaces = System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces();
            System.Net.NetworkInformation.NetworkInterface[] Others = Interfaces.Where(I => I.NetworkInterfaceType != System.Net.NetworkInformation.NetworkInterfaceType.Loopback).ToArray();
            Assert.That(Others, Has.Length.EqualTo(1), "refused: the namespace has interfaces other than loopback and the test's");
            Assert.That(Others[0].GetIPProperties().UnicastAddresses.Select(U => U.Address), Does.Contain(Lan).And.Contain(Lan6), "refused: the test's interface does not hold the addresses");
            Assert.That(Interfaces.SelectMany(I => I.GetIPProperties().GatewayAddresses), Is.Empty, "refused: the namespace has a gateway");

            // the library's list offers both, with the connection's name, IPv4 first; this computer has them
            Assert.That(WebAddresses.LocalNetwork().Select(A => (A.Address, A.InterfaceName)), Is.EqualTo(new[] { (Lan, Others[0].Name), (Lan6, Others[0].Name) }));
            Assert.That((WebAddresses.IsThisComputers(Lan), WebAddresses.IsThisComputers(Lan6)), Is.EqualTo((true, true)));

            await using var App = new Application();
            foreach (IPAddress Chosen in new[] { Lan, Lan6 })
            {
                WebInterfaceHost Host = await App.Started(Chosen);
                Assert.That(Host.EndPoints, Is.EqualTo(new[] { new IPEndPoint(Chosen, App.Port) }), "that address only");
                Uri Expected = Chosen.AddressFamily == AddressFamily.InterNetworkV6 ? new Uri("http://[" + Chosen + "]:" + App.Port + "/") : new Uri("http://" + Chosen + ":" + App.Port + "/");
                Assert.That(Host.BrowserAddress, Is.EqualTo(Expected));
                Assert.That(await Health(Host.BrowserAddress!), Is.EqualTo("ok"));
                Assert.That(App.Service<WebHostSettings>().ListensOnNetwork, Is.True, "the hosted settings page asks D81's confirmation for a save");
                Assert.That(Free(IPAddress.Loopback, App.Port) && Free(IPAddress.IPv6Loopback, App.Port), Is.True, "not on loopback");
                Assert.That(Free(Chosen.AddressFamily == AddressFamily.InterNetworkV6 ? Lan : Lan6, App.Port), Is.True, "not on the other address");
                using Browser Visitor = App.Browser();
                Assert.That((await Visitor.Get("/")).Location, Is.EqualTo("/signin"), "no automatic sign-in");
                Assert.That((await App.SignedIn()).Cookie(CampertronWebHost.SessionCookie(new WebKeyRepository(App.Folder).InstanceId())), Is.Not.Null, "signed in there");
                await Visitor.Get("/signin");
                Visitor.Origin = "http://evil.example";
                Assert.That((await Visitor.Post("/signin", ("Password", WebTestHost.Password))).Status, Is.EqualTo(HttpStatusCode.Forbidden), "the Origin check");
                await Host.StopAsync();
                Assert.That(Free(Chosen, App.Port), Is.True);
            }

            // the password off: refused without the confirmation of the start, started with it
            File.WriteAllText(App.In("Web.yaml"), "passwordProtection: false\n");
            WebInterfaceHost Unconfirmed = App.NewHost(Lan);
            Assert.That(await Unconfirmed.StartAsync(), Is.False);
            Assert.That((Unconfirmed.Problem, Free(Lan, App.Port)), Is.EqualTo((WebInterfaceHost.NotConfirmedText, true)));
            WebInterfaceHost Open = App.NewHost(Lan, NoPasswordConfirmed: true);
            Assert.That(await Open.StartAsync(), Is.True, string.Join(" | ", Open.Problem));
            await Open.StopAsync();
            File.Delete(App.In("Web.yaml"));

            // the address goes away: a start on it is refused before the bind, and one running on it still listens there
            WebInterfaceHost Running = await App.Started(Lan);
            Assert.That(Ip("addr", "del", Lan + "/24", "dev", Others[0].Name), Is.EqualTo(0));
            try
            {
                Assert.That(WebAddresses.IsThisComputers(Lan), Is.False);
                Assert.That(WebAddresses.LocalNetwork().Select(A => A.Address), Does.Not.Contain(Lan));
                Assert.That(Running.State, Is.EqualTo(WebInterfaceState.Running), "nothing stops or moves it");
                await Running.StopAsync();
                WebInterfaceHost Again = App.NewHost(Lan);
                Assert.That(await Again.StartAsync(), Is.False);
                Assert.That(Again.Problem, Is.EqualTo(WebInterfaceHost.NotThisComputersText));
            }
            finally
            {
                Ip("addr", "add", Lan + "/24", "dev", Others[0].Name);
            }
        }

        // ip(8) in the test's own namespace (only the namespace case runs it)
        private static int Ip(params string[] Arguments)
        {
            var Start = new System.Diagnostics.ProcessStartInfo("ip") { RedirectStandardError = true, RedirectStandardOutput = true };
            foreach (string Argument in Arguments)
            {
                Start.ArgumentList.Add(Argument);
            }
            using System.Diagnostics.Process Run = System.Diagnostics.Process.Start(Start)!;
            Run.WaitForExit();
            return Run.ExitCode;
        }

        private static bool LockIsHeld(string Folder)
        {
            using FileStream? Taken = MonitoringLock.TryAcquire(Folder, out MonitoringLockProblem? Problem);
            return Taken == null && Problem == MonitoringLockProblem.Held;
        }
    }
}
