using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Campertron;
using Campertron.ViewModels;
using Campertron.Views;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.RecDotOrg.api;
using CampertronLibrary.function.WebAccess;
using CampertronWeb;
using static CampertronGUITests.GuiTestHelpers;

namespace CampertronGUITests
{
    // The web interface the desktop GUI hosts (v0.7.0's PR C; D195 M1 to M5, M7; D197; business-rules-gui §52): the real window, its
    // MainWindowViewModel and DesktopWebHost, CampertronWeb's real WebInterfaceHost listening on a loopback port of the test's, real
    // HTTP requests of the test's own to it (never a browser), the browser's launch replaced (a GUI test never opens one; the window's
    // own launcher refuses in the tests), and the monitoring and recreation.gov of DesktopMonitoringTestBase. Nothing reaches beyond
    // loopback (ER-51).
    public partial class WebInterfaceTests : DesktopMonitoringTestBase
    {
        internal const string Password = "correct horse battery";
        internal static readonly Regex CodePattern = new("^[A-Z2-9]{4}-[A-Z2-9]{4}-[A-Z2-9]{4}$");

        // what the tests' web interface did: the hosts it made with their options, each address the browser was asked to open (and
        // whether the web interface answered there at that moment)
        internal sealed class WebRecord
        {
            internal readonly List<WebInterfaceOptions> Options = new();
            internal readonly List<WebInterfaceHost> Hosts = new();
            internal readonly ConcurrentQueue<(Uri Address, bool Answered, bool OnUiThread)> Opened = new();
            // what the browser's launch answers (true: opened); it may throw, as a platform's launcher can
            internal Func<Uri, bool> Launch = _ => true;
            // a host's options as the test wants them (by default as given)
            internal Func<WebInterfaceOptions, WebInterfaceOptions> Change = Given => Given;
            // since v0.7.0's PR D (D198): this computer's addresses on its local network as the test gives them (never the system's:
            // no GUI test listens beyond loopback), how often the card read them, and whether this computer has an address now (the
            // system's own check, which knows every loopback address, unless the test says otherwise) with how often it was asked
            internal Func<IReadOnlyList<WebLocalAddress>> Local = () => Array.Empty<WebLocalAddress>();
            internal int LocalReads;
            internal Func<IPAddress, bool> Has = WebAddresses.IsThisComputers;
            internal int HasAsked;
        }

        private WebRecord Web = null!;

        [SetUp]
        public void NewWeb() => Web = new WebRecord();

        internal DesktopWebHostSeams WebSeams(bool WindowLauncher = false) => new DesktopWebHostSeams
        {
            NewHost = Given =>
            {
                WebInterfaceOptions Used = Web.Change(Given);
                Web.Options.Add(Used);
                var Made = new WebInterfaceHost(Used);
                Web.Hosts.Add(Made);
                return Made;
            },
            OpenBrowser = WindowLauncher ? null : Address =>
            {
                Web.Opened.Enqueue((Address, Answers(Address), Dispatcher.UIThread.CheckAccess()));
                return Task.FromResult(Web.Launch(Address));
            },
            Ticker = Timers.Every,
            LocalAddresses = () =>
            {
                Interlocked.Increment(ref Web.LocalReads);
                return Web.Local();
            },
            HasAddress = Address =>
            {
                Interlocked.Increment(ref Web.HasAsked);
                return Web.Has(Address);
            }
        };

        // the web interface's options with another setup-code callback (the rest as given)
        internal static WebInterfaceOptions WithSetupCode(WebInterfaceOptions Given, Action<string> SetupCode) => new WebInterfaceOptions
        {
            SettingsFolder = Given.SettingsFolder,
            CachePath = Given.CachePath,
            Address = Given.Address,
            Port = Given.Port,
            Monitoring = Given.Monitoring,
            SetupCode = SetupCode,
            Line = Given.Line,
            CampgroundDataRefreshed = Given.CampgroundDataRefreshed,
            NoPasswordConfirmed = Given.NoPasswordConfirmed
        };

        // the web UI answers its health check at this address now
        internal static bool Answers(Uri Root)
        {
            try
            {
                using var Client = new HttpClient(new HttpClientHandler { UseProxy = false }) { Timeout = TimeSpan.FromSeconds(10) };
                return Task.Run(async () => (await Client.GetAsync(new Uri(Root, "/healthz"))).StatusCode == HttpStatusCode.OK).GetAwaiter().GetResult();
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                return false;
            }
        }

        // nothing listens on the port, on either loopback address
        internal static bool Closed(int Port) => BeamPorts.CanBind(IPAddress.Loopback, Port) && (!Socket.OSSupportsIPv6 || BeamPorts.CanBind(IPAddress.IPv6Loopback, Port));

        // a password for the web interface, as its setup page would write it (the hash's lowest count: the tests' speed)
        internal void WithPassword() => Assert.That(new WebPasswordFile(Folders.Config).Create(Password, WebPasswordHash.MinIterations), Is.True);

        internal (MainWindow Window, MainWindowViewModel ViewModel, WebInterfaceViewModel Card) Open(bool WindowLauncher = false, RefreshSeams? Refresh = null)
        {
            var (Window, ViewModel) = ShowWindow(Refresh: Refresh, Web: WebSeams(WindowLauncher));
            ShowSettingsTab(Window, MainWindow.SystemSettingsTabIndex);
            Settle(Window);
            return (Window, ViewModel, ViewModel.SystemSettings.WebInterface!);
        }

        internal static WebInterfaceView CardView(MainWindow Window) =>
            Named<SystemSettingsView>(Window, "SystemSettingsContent").FindControl<WebInterfaceView>("WebInterfaceContent") ?? throw new AssertionException("the card");

        internal static T InCard<T>(MainWindow Window, string Name) where T : Control =>
            CardView(Window).FindControl<T>(Name) ?? CardView(Window).GetVisualDescendants().OfType<T>().FirstOrDefault(C => C.Name == Name)
            ?? throw new AssertionException(Name + " not found in the card");

        // the card's Start on a free port (or the one given), until it runs and the card has asked for the browser for this start
        internal static int StartOn(MainWindow Window, WebInterfaceViewModel Card, int? Port = null)
        {
            int Chosen = Port ?? BeamPorts.Free();
            int Asked = Card.BrowserOpenings;
            Card.PortText = Chosen.ToString(CultureInfo.InvariantCulture);
            Press(Card.StartCommand);
            Ended(Card);
            Settle(Window);
            Assert.That(Card.State, Is.EqualTo(WebInterfaceState.Running), Card.ProblemText);
            BrowserAsked(Card, Asked);
            return Chosen;
        }

        // until the card has asked for the browser since it had asked Before times: the card shows Running before its start has
        // ended, and a start's opening comes with that end, a job of its own (DesktopWebHost's StartEnded, then Ready), so a test that
        // counts the openings or stops next waits for it (TD-100)
        internal static void BrowserAsked(WebInterfaceViewModel Card, int Before) =>
            WaitUntil(() => Card.BrowserOpenings > Before, () => "the card asked for the browser for this start ("
                + Card.BrowserOpenings.ToString(CultureInfo.InvariantCulture) + " asked, " + Before.ToString(CultureInfo.InvariantCulture) + " before)");

        internal static void Ended(WebInterfaceViewModel Card) =>
            WaitUntil(() => Card.State is WebInterfaceState.Running or WebInterfaceState.Failed or WebInterfaceState.Stopped, () => "the start ended: " + Card.StateText);

        internal static void Stopped(WebInterfaceViewModel Card) => WaitUntil(() => Card.State == WebInterfaceState.Stopped, () => "stopped: " + Card.StateText);

        // the user's close, as the platform asks for it (MonitoringLifetimeTests'): true when the window held it back
        internal static bool UserClose(MainWindow Window, WindowCloseReason Reason = WindowCloseReason.WindowClosing)
        {
            System.Reflection.MethodInfo Handle = typeof(Window).GetMethod("HandleClosing", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                new[] { typeof(WindowCloseReason) }) ?? throw new AssertionException("Avalonia's Window.HandleClosing(WindowCloseReason) was not found");
            bool Held = (bool)Handle.Invoke(Window, new object[] { Reason })!;
            Dispatcher.UIThread.RunJobs();
            return Held;
        }

        // ---- a browser of the test's own: HTTP to the loopback port, cookies, the forms' antiforgery token, the page's Origin ----

        internal sealed class TestBrowser : IDisposable
        {
            private static readonly Regex TokenPattern = new("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");
            private readonly HttpClient Client;
            private readonly Uri Root;
            private string? Token;

            internal TestBrowser(Uri Root)
            {
                this.Root = Root;
                Client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = true, CookieContainer = new CookieContainer(), UseProxy = false })
                {
                    BaseAddress = Root,
                    Timeout = TimeSpan.FromSeconds(30)
                };
            }

            internal (HttpStatusCode Status, string Body, string? Location) Get(string Path) => Send(new HttpRequestMessage(HttpMethod.Get, Path));

            internal (HttpStatusCode Status, string Body, string? Location) Post(string Path, params (string Name, string Value)[] Fields)
            {
                var Form = Fields.Select(F => new KeyValuePair<string, string>(F.Name, F.Value)).ToList();
                if (Token != null)
                {
                    Form.Add(new KeyValuePair<string, string>("__RequestVerificationToken", Token));
                }
                var Request = new HttpRequestMessage(HttpMethod.Post, Path) { Content = new FormUrlEncodedContent(Form) };
                Request.Headers.TryAddWithoutValidation("Origin", Root.GetLeftPart(UriPartial.Authority));
                return Send(Request);
            }

            // on a thread of the pool (the UI thread waits: the web interface needs none of it to answer)
            private (HttpStatusCode Status, string Body, string? Location) Send(HttpRequestMessage Request)
            {
                (HttpStatusCode Status, string Body, string? Location) Answer = Task.Run(async () =>
                {
                    using HttpResponseMessage Response = await Client.SendAsync(Request);
                    return (Response.StatusCode, await Response.Content.ReadAsStringAsync(), Response.Headers.Location?.OriginalString);
                }).GetAwaiter().GetResult();
                Match Found = TokenPattern.Match(Answer.Body);
                if (Found.Success)
                {
                    Token = Found.Groups[1].Value;
                }
                return Answer;
            }

            public void Dispose() => Client.Dispose();
        }

        internal static TestBrowser SignedIn(WebInterfaceViewModel Card)
        {
            var Owner = new TestBrowser(new Uri(Card.AddressText!));
            Owner.Get("/signin");
            Assert.That(Owner.Post("/signin", ("Password", Password)).Status, Is.EqualTo(HttpStatusCode.Redirect), "the test's sign-in");
            return Owner;
        }

        // the monitoring page's action, with the moment it showed
        internal static void Act(TestBrowser Owner, string Handler)
        {
            string Page = Owner.Get("/monitoring").Body;
            Match State = Regex.Match(Page, "<input[^>]*name=\"state\"[^>]*value=\"([^\"]*)\"|<input[^>]*value=\"([^\"]*)\"[^>]*name=\"state\"");
            Assert.That(State.Success, Is.True, "the monitoring page's moment");
            string Moment = State.Groups[1].Success ? State.Groups[1].Value : State.Groups[2].Value;
            var Posted = Owner.Post("/monitoring?handler=" + Handler, ("state", WebUtility.HtmlDecode(Moment)));
            Assert.That((Posted.Status, Posted.Location), Is.EqualTo((HttpStatusCode.Redirect, "/monitoring")), Posted.Body);
        }

        // ---- the card in Settings > System ----

        [AvaloniaTest]
        public void TheCard_IsSettingsSystemsLast_ItsPortIs8790_AndNothingStartsByItself()
        {
            var (Window, ViewModel, Card) = Open();
            StackPanel Column = Named<SystemSettingsView>(Window, "SystemSettingsContent").FindControl<StackPanel>("SystemColumn")!;
            Assert.That(Column.Children.Last() is Panel Last && Last.Children.OfType<WebInterfaceView>().Any(), Is.True, "after Export and Import");
            Assert.That(Card.PortText, Is.EqualTo("8790"));
            Assert.That((Card.State, Card.StateText, Card.IsRunning, Card.CanStart, Card.CanStop), Is.EqualTo((WebInterfaceState.Stopped, DesktopWebWording.StoppedText, false, true, false)));
            Assert.That(InCard<TextBlock>(Window, "WebInterfaceHeading").Text, Is.EqualTo("Web interface"));
            Assert.That(AutomationProperties.GetHeadingLevel(InCard<TextBlock>(Window, "WebInterfaceHeading")), Is.EqualTo(2));
            Assert.That(InCard<StackPanel>(Window, "WebInterfaceRunningPanel").IsVisible, Is.False);
            Assert.That(Card.Host.Starts, Is.Zero, "no web interface was made");
            Assert.That(Web.Options, Is.Empty);
            Assert.That(Directory.Exists(Folders.In("Web.keys")) || File.Exists(Folders.In("Web.password")), Is.False, "nothing written");
            Timers.Tick();
            Assert.That(Card.Host.Starts, Is.Zero);
            Window.Close();
            Assert.That(Card.Host.Starts, Is.Zero, "nor at the end");
        }

        [AvaloniaTest]
        public void Start_ListensOnThisComputerOnly_EvenWithNetworkListening_ThenOpensTheBrowserOnce_AfterItAnswers()
        {
            //networkListening: true is the standalone web UI's and the container's; the desktop's start never reads it
            Folders.Write("Web.yaml", "networkListening: true\n");
            WithPassword();
            var (Window, ViewModel, Card) = Open();
            int Port = StartOn(Window, Card);
            WebInterfaceOptions Options = Web.Options.Single();
            Assert.That((Options.Address, Options.Port, Options.Line, Options.SettingsFolder, Options.CachePath), Is.EqualTo(((IPAddress?)null, Port, (Action<string>?)null, Folders.Config, Folders.Cache)));
            Assert.That(Options.Monitoring, Is.SameAs(ViewModel.Monitoring!.Lent), "the application's monitoring, lent");
            WebInterfaceHost Host = Web.Hosts.Single();
            Assert.That(Host.EndPoints, Is.Not.Empty);
            Assert.That(Host.EndPoints.All(E => IPAddress.IsLoopback(E.Address) && E.Port == Port), Is.True, string.Join(", ", Host.EndPoints));
            string Address = "http://127.0.0.1:" + Port.ToString(CultureInfo.InvariantCulture) + "/";
            Assert.That((Card.AddressText, Card.StateText), Is.EqualTo((Address, DesktopWebWording.RunningText(Address))));
            Assert.That(Card.StateText, Does.Contain("on this computer only"));

            Assert.That(Web.Opened.Select(O => O.Address.AbsoluteUri), Is.EqualTo(new[] { Address }), "once");
            Assert.That(Web.Opened.Single().Answered, Is.True, "only once the web interface answers");
            Assert.That(Web.Opened.Single().OnUiThread, Is.True);
            Assert.That(Card.BrowserOpenings, Is.EqualTo(1));
            Timers.Tick();
            Settle(Window);
            Assert.That(Web.Opened, Has.Count.EqualTo(1), "nothing opens it again by itself");
            Assert.That(InCard<StackPanel>(Window, "WebInterfaceRunningPanel").IsVisible, Is.True);
            Assert.That(InCard<TextBox>(Window, "WebInterfacePortBox").IsEnabled, Is.False, "the port is the running start's");
        }

        [AvaloniaTest]
        public void Stop_ClosesThePort_AndAStartAgain_IsANewWebInterface_OpenedOnceMore()
        {
            WithPassword();
            var (Window, ViewModel, Card) = Open();
            int Port = StartOn(Window, Card);
            using (TestBrowser Owner = SignedIn(Card))
            {
                Assert.That(Owner.Get("/monitoring").Status, Is.EqualTo(HttpStatusCode.OK));
            }
            Press(Card.StopCommand);
            Stopped(Card);
            Assert.That(Closed(Port), Is.True, "nothing listens after the stop");
            Assert.That((Card.StateText, Card.AddressText, Card.HasProblem, Card.CanStart), Is.EqualTo((DesktopWebWording.StoppedText, (string?)null, false, true)));
            Assert.That(Web.Opened, Has.Count.EqualTo(1));

            int Second = StartOn(Window, Card, Port);
            Assert.That((Second, Web.Hosts.Count, Card.Host.Starts), Is.EqualTo((Port, 2, 2)), "a new web interface for each start");
            Assert.That(Web.Opened, Has.Count.EqualTo(2), "once for each start");
            Assert.That(Web.Hosts[0].State, Is.EqualTo(WebInterfaceState.Stopped));
            for (int Cycle = 0; Cycle < 3; Cycle++)
            {
                Press(Card.StopCommand);
                Stopped(Card);
                Assert.That(Closed(Port), Is.True);
                StartOn(Window, Card, Port);
            }
            Assert.That((Web.Hosts.Count, Web.Opened.Count), Is.EqualTo((5, 5)));

            // an earlier start's late news changes nothing of a later start (each callback names its host): a web interface of the
            // test's own, whose posts for the UI thread wait in a queue the test runs one at a time
            Press(Card.StopCommand);
            Stopped(Card);
            var Queued = new ConcurrentQueue<Action>();
            var Own = new DesktopWebHost(Web.Options[0].SettingsFolder, Web.Options[0].CachePath, ViewModel.Monitoring!.Lent, Queued.Enqueue, WebSeams());
            void RunQueued()
            {
                while (Queued.TryDequeue(out Action? Job))
                {
                    Job();
                }
            }
            int Readied = 0;
            Own.Ready += _ => Readied++;
            Assert.That(Own.Start(Port), Is.True);
            WaitUntil(() => { RunQueued(); return Readied == 1; }, () => "its start: " + Own.State);
            Assert.That((Own.State, Queued.IsEmpty), Is.EqualTo((WebInterfaceState.Running, true)));
            Assert.That(Own.Stop().Wait(Long), Is.True);
            Assert.That(Queued, Has.Count.EqualTo(2), "the stop's two changes, Stopping and Stopped, not heard yet");
            Assert.That(Queued.TryDequeue(out Action? Heard), Is.True);
            Heard!();
            Assert.That(Own.State, Is.EqualTo(WebInterfaceState.Stopped), "its host's state, read when its first change is heard");
            Assert.That(Own.Start(Port), Is.True, "a start again: a new host");
            Assert.That(Queued.TryDequeue(out Action? Late), Is.True);
            Late!();
            Assert.That((Own.State, Own.Address), Is.EqualTo((WebInterfaceState.Starting, (Uri?)null)), "the earlier host's last change, heard after the new start, changes nothing");
            WaitUntil(() => { RunQueued(); return Readied == 2; }, () => "the new start: " + Own.State);
            Assert.That(Own.BeginShutdown().Wait(Long), Is.True);
            RunQueued();
            Assert.That(Closed(Port), Is.True);

            // Campertron's own close while it runs: never held back, and it stops it
            StartOn(Window, Card, Port);
            Window.Close();
            WaitUntil(() => ViewModel.PendingWebStop?.IsCompleted == true, () => "the window's end stopped it");
            Assert.That(Closed(Port), Is.True);
        }

        [TestCase("80")]
        [TestCase("1023")]
        [TestCase("65536")]
        [TestCase("0")]
        [TestCase("")]
        [TestCase("abc")]
        [TestCase("+8790")]
        [TestCase("-8790")]
        [TestCase("87 90")]
        [TestCase("8790.0")]
        [TestCase("٨٧٩٠")]
        [TestCase("123456")]
        public void APortOutsideTheRange_OrNotDigits_IsRefused(string Text)
        {
            Assert.That(WebInterfaceViewModel.ParsePort(Text), Is.Null);
        }

        [TestCase("1024", 1024)]
        [TestCase("8790", 8790)]
        [TestCase(" 8791 ", 8791)]
        [TestCase("65535", 65535)]
        public void APortFrom1024To65535_IsTaken(string Text, int Port)
        {
            Assert.That(WebInterfaceViewModel.ParsePort(Text), Is.EqualTo(Port));
        }

        [AvaloniaTest]
        public void APortTheCardRefuses_IsSaidThere_StartsNothing_AndACorrectionClearsIt()
        {
            var (Window, ViewModel, Card) = Open();
            Card.PortText = "80";
            Press(Card.StartCommand);
            Settle(Window);
            Assert.That((Card.PortError, Card.State, Card.Host.Starts), Is.EqualTo((DesktopWebWording.PortError, WebInterfaceState.Stopped, 0)));
            TextBlock Error = InCard<TextBlock>(Window, "WebInterfacePortErrorText");
            Assert.That((Error.IsVisible, Error.Text, SeverityOf(Error)), Is.EqualTo((true, DesktopWebWording.PortError, "Error")));
            Card.PortText = "8790";
            Settle(Window);
            Assert.That((Card.PortError, Error.IsVisible), Is.EqualTo(((string?)null, false)));
            Assert.That(Web.Options, Is.Empty);
        }

        [AvaloniaTest]
        public void APortInUse_IsTheFixedRefusal_Failed_NoOtherPortIsTried_AndAStartAgainWorks()
        {
            var (Window, ViewModel, Card) = Open();
            int Port = BeamPorts.Free();
            var Taken = new TcpListener(IPAddress.Loopback, Port);
            Taken.Start();
            try
            {
                Card.PortText = Port.ToString(CultureInfo.InvariantCulture);
                Press(Card.StartCommand);
                Ended(Card);
                Settle(Window);
                Assert.That(Card.State, Is.EqualTo(WebInterfaceState.Failed));
                Assert.That(Card.StateText, Is.EqualTo(DesktopWebWording.FailedText));
                Assert.That(Card.ProblemText, Does.StartWith("The web interface can't start: ").And.Contain("port " + Port.ToString(CultureInfo.InvariantCulture)));
                Assert.That(Card.ProblemText, Does.Not.Contain("Exception").And.Not.Contain("errno").And.Not.Contain(Folders.Root));
                TextBlock Problem = InCard<TextBlock>(Window, "WebInterfaceProblemText");
                Assert.That((Problem.IsVisible, SeverityOf(Problem)), Is.EqualTo((true, "Error")));
                Assert.That(Web.Options.Select(O => O.Port), Is.EqualTo(new[] { Port }), "never another port by itself");
                Assert.That(Web.Opened, Is.Empty, "no browser for a start that failed");
                Assert.That((Card.CanStart, Card.CanEditPort, Card.IsRunning), Is.EqualTo((true, true, false)));
            }
            finally
            {
                Taken.Stop();
            }
            StartOn(Window, Card, Port);
            Assert.That((Card.HasProblem, Web.Opened.Count), Is.EqualTo((false, 1)), "the same port, once it is free");
        }

        [AvaloniaTest]
        public void AStartIsTakenOnlyWhileItIsOff_NoSecondWebInterface()
        {
            var (Window, ViewModel, Card) = Open();
            int Port = BeamPorts.Free();
            Card.PortText = Port.ToString(CultureInfo.InvariantCulture);
            Card.Start();
            Assert.That(Card.State, Is.EqualTo(WebInterfaceState.Starting));
            Assert.That((Card.CanStart, Card.CanEditPort, Card.StartCommand.CanExecute(null)), Is.EqualTo((false, false, false)));
            Assert.That(Card.Host.Start(BeamPorts.Free()), Is.False, "starting: refused");
            Ended(Card);
            Assert.That(Card.Host.Start(BeamPorts.Free()), Is.False, "running: refused");
            Card.Start();
            Assert.That((Card.Host.Starts, Web.Hosts.Count), Is.EqualTo((1, 1)));
        }

        [AvaloniaTest]
        public void StopWhileItStarts_CancelsTheStart_NoBrowserOpens_AndNothingListens()
        {
            var (Window, ViewModel, Card) = Open();
            int Port = BeamPorts.Free();
            Card.PortText = Port.ToString(CultureInfo.InvariantCulture);
            //no job of the UI thread runs between the two: the stop meets the start under way
            Card.Start();
            Assert.That((Card.State, Card.CanStop), Is.EqualTo((WebInterfaceState.Starting, true)));
            Card.Stop();
            Stopped(Card);
            Settle(Window);
            WaitUntil(() => Web.Hosts.Single().State == WebInterfaceState.Stopped, () => "the web interface stopped");
            Assert.That(Closed(Port), Is.True);
            Assert.That((Web.Opened.Count, Card.BrowserOpenings), Is.EqualTo((0, 0)), "no browser for a start that was stopped");
            Assert.That(Card.CanStart, Is.True);
            StartOn(Window, Card, Port);
        }

        // TD-100: the card shows Running before its start has ended, and the browser's opening comes only with that end (DesktopWebHost's
        // StartEnded, then Ready), a job of its own. Held at that moment: the web interface's start hands the setup code to its callback
        // after it runs and before its start ends, and the test's callback waits there. A count read then is one short; a Stop then
        // means no browser for that start, as for a start a stop met (above); StartOn waits for the opening, however late it comes.
        // Before the correction StartOn returned once the card showed Running, and CI #647 failed with one opening short (record §IE)
        [AvaloniaTest]
        public void TheBrowsersOpening_ComesWithTheStartsEnd_AfterTheCardShowsRunning_AndStartOnWaitsForIt()
        {
            TaskCompletionSource[] Gates = { new(), new(), new() };
            Gates[1].SetResult();
            int Starts = 0, Held = 0;
            Web.Change = Given =>
            {
                TaskCompletionSource Gate = Gates[Interlocked.Increment(ref Starts) - 1];
                return WithSetupCode(Given, Code =>
                {
                    Interlocked.Increment(ref Held);
                    Gate.Task.Wait(Long);
                    Given.SetupCode!(Code);
                });
            };
            try
            {
                var (Window, ViewModel, Card) = Open();
                int Port = BeamPorts.Free();

                // StartOn's steps before TD-100's correction: the card's Start, until it runs; its start held where it runs and has not ended
                Card.PortText = Port.ToString(CultureInfo.InvariantCulture);
                Press(Card.StartCommand);
                Ended(Card);
                Settle(Window);
                WaitUntil(() => Volatile.Read(ref Held) == 1, () => "the first start, held at its setup code");
                Settle(Window);
                Assert.That((Card.State, Web.Hosts.Single().State, Answers(new Uri(Card.AddressText!))), Is.EqualTo((WebInterfaceState.Running, WebInterfaceState.Running, true)),
                    "it runs and answers, and the card says so");
                Assert.That((Card.BrowserOpenings, Web.Opened.Count), Is.EqualTo((0, 0)), "its start has not ended: no opening yet, so a count read now is one short");

                // a Stop at that moment: the start ends after it, and that start never opens the browser
                Press(Card.StopCommand);
                Stopped(Card);
                Assert.That(Closed(Port), Is.True);
                Gates[0].SetResult();

                // the second start, not held: StartOn returns with its opening, the only one
                StartOn(Window, Card, Port);
                Assert.That((Web.Hosts.Count, Card.BrowserOpenings, Web.Opened.Count), Is.EqualTo((2, 1, 1)), "the stopped start opened nothing, this one once");

                // the third, held until 300 ms after the card shows it running, then let go from a thread of the pool: its opening comes
                // that late, StartOn as it was had returned before, and StartOn as corrected waits for it
                Press(Card.StopCommand);
                Stopped(Card);
                void LetGo()
                {
                    if (Card.State == WebInterfaceState.Running)
                    {
                        _ = Task.Delay(300).ContinueWith(_ => Gates[2].TrySetResult(), TaskScheduler.Default);
                    }
                }
                Card.Host.Changed += LetGo;
                StartOn(Window, Card, Port);
                Card.Host.Changed -= LetGo;
                Assert.That((Web.Hosts.Count, Volatile.Read(ref Held), Card.BrowserOpenings, Web.Opened.Count), Is.EqualTo((3, 3, 2, 2)), "once more, with its start's end");
                Press(Card.StopCommand);
                Stopped(Card);
                Assert.That(Closed(Port), Is.True);
            }
            finally
            {
                foreach (TaskCompletionSource Gate in Gates)
                {
                    Gate.TrySetResult();
                }
            }
        }

        // ---- the browser ----

        [AvaloniaTest]
        public void ABrowserThatCantBeOpened_IsAWarningWithTheAddress_TheWebInterfaceRuns_AndOpenTriesAgain()
        {
            Web.Launch = _ => false;
            var (Window, ViewModel, Card) = Open();
            int Port = StartOn(Window, Card);
            WaitUntil(() => Card.HasBrowserWarning, () => "the warning");
            Settle(Window);
            string Address = Card.AddressText!;
            Assert.That(Card.BrowserWarning, Is.EqualTo(DesktopWebWording.BrowserFailed(Address)));
            TextBlock Warning = InCard<TextBlock>(Window, "WebBrowserWarningText");
            Assert.That((Warning.IsVisible, SeverityOf(Warning)), Is.EqualTo((true, "Warning")));
            Assert.That((Card.State, Answers(new Uri(Address))), Is.EqualTo((WebInterfaceState.Running, true)), "the web interface keeps running");

            //a launcher that throws (a platform's failure): the same fixed words, never its message
            Web.Launch = _ => throw new InvalidOperationException("the platform's own detail");
            Press(Card.OpenCommand);
            WaitUntil(() => Web.Opened.Count == 2, () => "opened on request");
            Settle(Window);
            Assert.That(Card.BrowserWarning, Is.EqualTo(DesktopWebWording.BrowserFailed(Address)));
            Assert.That(Card.BrowserWarning, Does.Not.Contain("detail"));

            Web.Launch = _ => true;
            Press(Card.OpenCommand);
            WaitUntil(() => !Card.HasBrowserWarning, () => "the warning goes once it opened");
            Assert.That(Web.Opened.Select(O => O.Address.AbsoluteUri), Is.EqualTo(new[] { Address, Address, Address }));
            Assert.That(Card.State, Is.EqualTo(WebInterfaceState.Running));

            //Copy address: the address the browser opens, and words that say it was copied
            var Copied = new List<string>();
            Card.CopyText = Text => { Copied.Add(Text); return Task.FromResult(true); };
            Press(Card.CopyAddressCommand);
            WaitUntil(() => Card.CopyStatus != null, () => "copied");
            Assert.That((Copied.Single(), Card.CopyStatus), Is.EqualTo((Address, DesktopWebWording.AddressCopied)));
            Card.CopyText = Text => Task.FromResult(false);
            Press(Card.CopyAddressCommand);
            WaitUntil(() => Card.CopyStatus == DesktopWebWording.AddressNotCopied, () => "not copied");
            Assert.That(Closed(Port), Is.False);
        }

        [AvaloniaTest]
        public void TheWindowsOwnLauncher_IsForbiddenInTheTests_AndItsRefusalIsTheWarning()
        {
            var (Window, ViewModel, Card) = Open(WindowLauncher: true);
            Assert.That(DesktopWebHost.LaunchForbidden, Is.True, "set by the GUI tests' fixture");
            Assert.That(ViewModel.WindowLauncher, Is.Not.Null, "the window gives its launcher");
            StartOn(Window, Card);
            WaitUntil(() => Card.HasBrowserWarning, () => "the window's launcher refused");
            Assert.That(Card.BrowserWarning, Is.EqualTo(DesktopWebWording.BrowserFailed(Card.AddressText!)));
            Assert.That(Card.BrowserOpenings, Is.EqualTo(1));
        }

        // ---- the setup code (D195 M7) ----

        [AvaloniaTest]
        public void TheSetupCode_IsOnTheScreenOnly_CopiedAndSpelledOnRequest_AndGoesOnceAPasswordIsSet()
        {
            TextWriter Out = Console.Out, Error = Console.Error;
            var Written = new StringWriter();
            Console.SetOut(Written);
            Console.SetError(Written);
            try
            {
                var (Window, ViewModel, Card) = Open();
                StartOn(Window, Card);
                WaitUntil(() => Card.HasShownCode, () => "the code arrived");
                Settle(Window);
                string Code = Card.ShownCode!;
                Assert.That(CodePattern.IsMatch(Code), Is.True, Code);
                ScreenOnlyText Shown = InCard<ScreenOnlyText>(Window, "ShownSetupCodeText");
                Assert.That((Shown.IsEffectivelyVisible, Shown.Text), Is.EqualTo((true, Code)));
                Assert.That(InCard<StackPanel>(Window, "SetupCodePanel").IsVisible, Is.True);
                Assert.That(HoldsCode(AccessibilityTree(Window), Code), Is.False, "never in the accessibility tree");
                foreach (string? Said in new[] { Card.StateText, Card.Announcement, Card.AddressText, Card.ProblemText, Card.BrowserWarning, Card.CopyStatus, Card.UnavailableReason })
                {
                    Assert.That(Said ?? string.Empty, Does.Not.Contain(Code), "never in the card's other words");
                }
                Assert.That(Web.Opened.Single().Address.AbsoluteUri, Does.Not.Contain(Code), "never in the browser's address");
                Assert.That(Card.CodeIsMissing, Is.False);

                //Spell: the deliberate way for a screen reader, focused, only on request
                Press(Card.SpellCodeCommand);
                Settle(Window);
                Assert.That(Card.SpelledCode, Is.EqualTo(DesktopWebWording.Spelled(Code)));
                Assert.That(Card.SpelledCode, Does.Contain(" , "), "a hyphen is a pause");
                Assert.That(Focused(Window), Is.SameAs(InCard<TextBlock>(Window, "SpelledSetupCodeText")));
                //Copy: the code itself, and words without it
                var Copied = new List<string>();
                Card.CopyText = Text => { Copied.Add(Text); return Task.FromResult(true); };
                Press(Card.CopyCodeCommand);
                WaitUntil(() => Card.CopyStatus != null, () => "copied");
                Assert.That((Copied.Single(), Card.CopyStatus), Is.EqualTo((Code, DesktopWebWording.CodeCopied)));

                //the password set in the browser: the code goes at the card's next look
                using (var Owner = new TestBrowser(new Uri(Card.AddressText!)))
                {
                    Owner.Get("/setup");
                    var Done = Owner.Post("/setup", ("Code", Code), ("Password", Password), ("Repeat", Password));
                    Assert.That((Done.Status, Done.Location), Is.EqualTo((HttpStatusCode.Redirect, "/signin?notice=password-set")), "no automatic sign-in");
                }
                Assert.That(Card.HasShownCode, Is.True, "until the card looks again");
                Timers.Tick();
                Settle(Window);
                Assert.That((Card.HasShownCode, Card.SpelledCode, Card.CodeIsMissing, Card.CopyStatus), Is.EqualTo((false, (string?)null, false, (string?)null)));
                Assert.That(InCard<StackPanel>(Window, "SetupCodePanel").IsVisible, Is.False);
                Assert.That(Card.State, Is.EqualTo(WebInterfaceState.Running));
                Press(Card.StopCommand);
                Stopped(Card);
                Assert.That(Written.ToString(), Does.Not.Contain(Code), "never on standard output or standard error");
            }
            finally
            {
                Console.SetOut(Out);
                Console.SetError(Error);
            }
        }

        [AvaloniaTest]
        public void ANewSetupCode_ReplacesTheShownOne_AndAnEarlierStartsCodeChangesNothing()
        {
            var (Window, ViewModel, Card) = Open();
            StartOn(Window, Card);
            WaitUntil(() => Card.HasShownCode, () => "the first code");
            string First = Card.ShownCode!;
            Press(Card.SpellCodeCommand);
            Assert.That(Card.HasSpelledCode, Is.True);
            //the setup page's new code, as the web interface gives it: on its own thread
            Task.Run(() => Web.Options[0].SetupCode("ABCD-EFGH-JKMN")).Wait();
            WaitUntil(() => Card.ShownCode == "ABCD-EFGH-JKMN", () => "the new code");
            Assert.That((Card.SpelledCode, Card.CodeIsMissing), Is.EqualTo(((string?)null, false)), "the old code's spelling goes");

            Press(Card.StopCommand);
            Stopped(Card);
            Assert.That(Card.ShownCode, Is.Null, "no code while it is off");
            Task.Run(() => Web.Options[0].SetupCode("ZZZZ-ZZZZ-ZZZZ")).Wait();
            Settle(Window);
            Assert.That(Card.ShownCode, Is.Null, "a stopped web interface's code changes nothing");
            StartOn(Window, Card);
            WaitUntil(() => Card.HasShownCode, () => "the second start's code");
            string Second = Card.ShownCode!;
            Assert.That(Second, Is.Not.EqualTo(First).And.Not.EqualTo("ABCD-EFGH-JKMN"));
            Task.Run(() => Web.Options[0].SetupCode("YYYY-YYYY-YYYY")).Wait();
            Settle(Window);
            Assert.That(Card.ShownCode, Is.EqualTo(Second), "an earlier start's code never replaces this start's");
        }

        [AvaloniaTest]
        public void ASetupCodeThatCantReachTheCard_IsSaid_WithTheWayBack_AndTheWebInterfaceRuns()
        {
            int Calls = 0;
            Web.Change = Given => Interlocked.Increment(ref Calls) == 1 ? WithSetupCode(Given, _ => throw new InvalidOperationException("the window's callback failed")) : Given;
            var (Window, ViewModel, Card) = Open();
            StartOn(Window, Card);
            //nothing is said before the card's first look: a start never flashes the warning while its code may still be on its way
            Settle(Window);
            Assert.That((Card.CodeIsMissing, InCard<TextBlock>(Window, "SetupCodeMissingText").IsVisible), Is.EqualTo((false, false)), "before the first look");
            Timers.Tick();
            Settle(Window);
            Assert.That((Card.HasShownCode, Card.CodeIsMissing, Card.State), Is.EqualTo((false, true, WebInterfaceState.Running)));
            TextBlock Missing = InCard<TextBlock>(Window, "SetupCodeMissingText");
            Assert.That((Missing.IsVisible, Missing.Text, SeverityOf(Missing)), Is.EqualTo((true, DesktopWebWording.CodeMissing, "Warning")));
            Assert.That(Answers(new Uri(Card.AddressText!)), Is.True, "the web interface stays up");
            //the way back: Stop, then Start, which shows a new code
            Press(Card.StopCommand);
            Stopped(Card);
            StartOn(Window, Card);
            WaitUntil(() => Card.HasShownCode, () => "the new start's code");
            Timers.Tick();
            Assert.That(Card.CodeIsMissing, Is.False);
            Assert.That(Missing.IsVisible, Is.False);
        }

        [AvaloniaTest]
        public void WithAPasswordSet_NoCodeIsShownOrAskedFor()
        {
            WithPassword();
            var (Window, ViewModel, Card) = Open();
            StartOn(Window, Card);
            Timers.Tick();
            Settle(Window);
            Assert.That((Card.HasShownCode, Card.CodeIsMissing), Is.EqualTo((false, false)));
            Assert.That(InCard<TextBlock>(Window, "SetupCodeMissingText").IsVisible, Is.False);
        }

        // ---- the UI thread ----

        [AvaloniaTest]
        public void TheCardHearsTheWebInterface_OnTheUIThreadOnly()
        {
            var Threads = new ConcurrentQueue<bool>();
            var (Window, ViewModel, Card) = Open();
            Card.Host.Changed += () => Threads.Enqueue(Dispatcher.UIThread.CheckAccess());
            Card.Host.Ready += _ => Threads.Enqueue(Dispatcher.UIThread.CheckAccess());
            Card.Host.Refreshed += () => Threads.Enqueue(Dispatcher.UIThread.CheckAccess());
            StartOn(Window, Card);
            WaitUntil(() => Card.HasShownCode, () => "the code");
            Task.Run(() => Web.Options[0].CampgroundDataRefreshed!()).Wait();
            Settle(Window);
            Press(Card.StopCommand);
            Stopped(Card);
            Assert.That(Threads.Count, Is.GreaterThanOrEqualTo(5));
            Assert.That(Threads.All(OnUi => OnUi), Is.True);
        }

        // ---- the monitoring: the application's, lent (D195 M3) ----

        [AvaloniaTest]
        public void TheMonitoringStartedFromTheWebInterface_IsTheApplications_TheTabShowsIt_AndTheWebInterfacesStopLeavesItRunning()
        {
            WriteSearch();
            WithPassword();
            var (Window, ViewModel, Card) = Open();
            StartOn(Window, Card);
            Assert.That(ViewModel.Monitoring!.Controller.View().Generation, Is.Zero, "the web interface's start started nothing");
            using TestBrowser Owner = SignedIn(Card);
            Assert.That(Owner.Get("/monitoring").Body, Does.Contain("Not running"));
            Act(Owner, "start");
            Waited.Await();
            Waiting(ViewModel);
            ViewModel.MonitoringTab!.Update();
            Assert.That(ViewModel.MonitoringTab.CanStop, Is.True, "the Monitoring tab shows the one monitoring");
            Assert.That(LockIsHeld(), Is.True);
            Assert.That(Owner.Get("/monitoring").Body, Does.Contain("Running: the next check starts at "));

            //the web interface stops: the monitoring goes on
            ShowSettingsTab(Window, MainWindow.SystemSettingsTabIndex);
            Press(Card.StopCommand);
            Stopped(Card);
            MonitoringControlView After = ViewModel.Monitoring.Controller.View();
            Assert.That((After.Status.IsRunning, After.ShuttingDown, After.Generation), Is.EqualTo((true, false, 1L)));
            Assert.That(LockIsHeld(), Is.True);

            //a new start shows the same monitoring; the desktop's Stop stops it there too
            StartOn(Window, Card);
            using TestBrowser Later = SignedIn(Card);
            Assert.That(Later.Get("/monitoring").Body, Does.Contain("Running: the next check starts at "));
            ViewModel.MonitoringTab.Update();
            Press(ViewModel.MonitoringTab.StopCommand);
            Ended(ViewModel);
            WaitUntil(() => Later.Get("/monitoring").Body.Contains("Not running", StringComparison.Ordinal), () => "the web page shows the stop");
            //and the web page's Start starts the desktop's again
            Act(Later, "start");
            Waited.Await();
            Waiting(ViewModel);
            Assert.That(ViewModel.Monitoring.Controller.View().Generation, Is.EqualTo(2));
            Press(Card.StopCommand);
            Stopped(Card);
            Assert.That(ViewModel.Monitoring.Controller.View().Status.IsRunning, Is.True, "the web interface's stop left it running");
            Window.Close();
        }

        [AvaloniaTest]
        public void TheHoldAfterABlock_IsOneForTheMonitoringTheResultsTabAndTheWebInterface()
        {
            WithPassword();
            var (Window, ViewModel, Card) = Open();
            StartOn(Window, Card);
            BorrowedMonitoring Lent = ViewModel.Monitoring!.Lent;
            Assert.That(Web.Options.Single().Monitoring, Is.SameAs(Lent));
            Assert.That(Lent.Controller, Is.SameAs(ViewModel.Monitoring.Controller), "no second controller");
            Assert.That((Lent.Hold != null, Lent.HoldBegun != null), Is.EqualTo((true, true)));
            Assert.That(ViewModel.Results!.HasCooldown, Is.False);
            //a search of the web interface that recreation.gov blocked, as its results' end does it: on its own thread
            Task.Run(() =>
            {
                Lent.Hold!.Begin();
                Lent.HoldBegun!();
            }).Wait();
            WaitUntil(() => ViewModel.Results.HasCooldown, () => "the Results tab holds too");
            Assert.That(ViewModel.Results.StartCommand.CanExecute(null), Is.False);
            using TestBrowser Owner = SignedIn(Card);
            Assert.That(WebUtility.HtmlDecode(Owner.Get("/results").Body), Does.Contain("recreation.gov limited Campertron's requests. Start is available again in "),
                "and the web interface's results page");
        }

        // ---- the refresh of the campground data and the restart (D195 M5) ----

        private static RidbRefreshResult Installed() =>
            new RidbRefreshResult(RidbRefreshOutcome.Refreshed, RidbRefreshStage.Completed, true, DateTime.UtcNow, TimeSpan.FromSeconds(1), RidbRefreshResult.NoProblems, null, null, false);

        [AvaloniaTest]
        public void ARefreshWhileTheWebInterfaceIsOn_SkipsTheRestart_StartsTheMonitoringAgainHere_AndItsStopLaterRestartsNothing()
        {
            var Refresh = new TestRefresh();
            WriteSearch();
            var (Window, ViewModel, Card) = Open(Refresh: Refresh.Seams());
            Press(ViewModel.MonitoringTab!.StartCommand);
            Waited.Await();
            Waiting(ViewModel);
            StartOn(Window, Card);
            CampgroundDataViewModel Data = ViewModel.SystemSettings.CampgroundData!;
            Press(Data.RefreshCommand);
            Press(Data.StartCommand);
            Assert.That(Refresh.WaitForCall(), Is.True);
            Refresh.Finish(Installed());
            Until(ViewModel, V => V.Generation == 2 && V.Phase == MonitoringControlPhase.Running, "started again here");
            Assert.That((Refresh.Handoffs.Count, Refresh.Exits, Data.IsRestarting, Data.IsRestartWaiting), Is.EqualTo((0, 0, false, false)), "no restart");
            Assert.That(Data.NeedsManualRestart, Is.True);
            Assert.That(Data.StatusText, Does.StartWith(CampgroundDataViewModel.WebInterfaceOnText));
            Assert.That(Data.ResultKind, Is.EqualTo(RefreshResultKind.Warning));
            Assert.That(Card.State, Is.EqualTo(WebInterfaceState.Running), "the web interface runs on");

            Press(Card.StopCommand);
            Stopped(Card);
            Timers.Tick();
            Refresh.Timers.Tick();
            Settle(Window);
            Assert.That((Refresh.Handoffs.Count, Refresh.Exits, Data.IsRestarting, Data.IsRestartWaiting), Is.EqualTo((0, 0, false, false)), "no restart later");
            Window.Close();
        }

        [AvaloniaTest]
        public void WithoutAWebInterface_TheRestartIsAsBefore_AndStartWaitsWhileCampertronRestarts()
        {
            var Refresh = new TestRefresh { HoldRestart = new ManualResetEventSlim(false), NextRestart = new RestartAttempt(RestartAttemptStatus.LaunchFailed, "Win32Exception") };
            var (Window, ViewModel, Card) = Open(Refresh: Refresh.Seams());
            CampgroundDataViewModel Data = ViewModel.SystemSettings.CampgroundData!;
            Press(Data.RefreshCommand);
            Press(Data.StartCommand);
            Assert.That(Refresh.WaitForCall(), Is.True);
            Refresh.Finish(Installed());
            WaitUntil(() => Data.IsRestarting, () => "the restart began");
            Settle(Window);
            Assert.That((Card.CanStart, Card.UnavailableReason), Is.EqualTo((false, DesktopWebWording.RestartingUnavailable)));
            Assert.That(InCard<TextBlock>(Window, "WebInterfaceUnavailableText").IsVisible, Is.True);
            Refresh.HoldRestart.Set();
            WaitUntil(() => !Data.IsRestarting, () => "the restart failed");
            Settle(Window);
            Assert.That((Card.CanStart, Card.UnavailableReason, Refresh.Handoffs.Count), Is.EqualTo((true, (string?)null, 1)));
        }

        [AvaloniaTest]
        public void ARefreshTheWebInterfaceInstalled_IsSaidOnTheCampgroundDataCard_AndRestartsNothing()
        {
            var Refresh = new TestRefresh();
            var (Window, ViewModel, Card) = Open(Refresh: Refresh.Seams());
            StartOn(Window, Card);
            CampgroundDataViewModel Data = ViewModel.SystemSettings.CampgroundData!;
            Assert.That(Data.NeedsManualRestart, Is.False);
            Task.Run(() => Web.Options[0].CampgroundDataRefreshed!()).Wait();
            WaitUntil(() => Data.NeedsManualRestart, () => "said on the card");
            Assert.That((Data.StatusText, Data.ResultKind), Is.EqualTo((CampgroundDataViewModel.RefreshedByWebText, RefreshResultKind.Warning)));
            Assert.That((Refresh.Calls, Refresh.Handoffs.Count, Refresh.Exits, Data.IsRestarting), Is.EqualTo((0, 0, 0, false)));
            //a web interface's refresh may end after its stop: still said
            Press(Card.StopCommand);
            Stopped(Card);
            Task.Run(() => Web.Options[0].CampgroundDataRefreshed!()).Wait();
            Settle(Window);
            Assert.That((Data.StatusText, Data.NeedsManualRestart, Refresh.Exits), Is.EqualTo((CampgroundDataViewModel.RefreshedByWebText, true, 0)));
        }

        // ---- the window's close (D195 M5) ----

        [AvaloniaTest]
        public void AUserClose_WhileItIsOn_Asks_KeepOpenAndEscapeChangeNothing()
        {
            var (Window, ViewModel, Card) = Open();
            int Port = StartOn(Window, Card);
            AnnouncedText Before = InCard<AnnouncedText>(Window, "WebInterfaceStateText");
            Before.Focus();
            Settle(Window);
            Assert.That(UserClose(Window), Is.True, "held back");
            Settle(Window);
            Assert.That((ViewModel.IsConfirmingWebClose, ViewModel.IsAskingAboutClose, ViewModel.IsConfirmingClose), Is.EqualTo((true, true, false)));
            Assert.That(Named<Border>(Window, "WebCloseConfirmationScrim").IsVisible, Is.True);
            Assert.That(Named<TextBlock>(Window, "WebCloseHeading").Text, Is.EqualTo(DesktopWebWording.CloseHeading));
            Assert.That(Named<Button>(Window, "KeepWebOpenButton").IsFocused, Is.True, "Keep Campertron open first");
            Assert.That(Named<TabControl>(Window, "MainTabControl").IsEnabled, Is.False);
            Window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
            Settle(Window);
            Assert.That((ViewModel.IsConfirmingWebClose, Window.IsVisible, Card.State), Is.EqualTo((false, true, WebInterfaceState.Running)));
            Assert.That(Focused(Window), Is.SameAs(Before), "the focus goes back where it was");
            Assert.That(UserClose(Window), Is.True);
            Press(ViewModel.KeepWebOpenCommand);
            Assert.That((ViewModel.IsConfirmingWebClose, Card.State, Closed(Port)), Is.EqualTo((false, WebInterfaceState.Running, false)));
            Assert.That(ViewModel.HoldsClose(false), Is.False, "never asked for a close that is not the person's");
        }

        [AvaloniaTest]
        public void StopTheWebInterfaceAndClose_StopsIt_ThenAsksAboutTheMonitoring_AndKeptOpenTheCardStartsAgain()
        {
            WriteSearch();
            var (Window, ViewModel, Card) = Open();
            Press(ViewModel.MonitoringTab!.StartCommand);
            Waited.Await();
            Waiting(ViewModel);
            int Port = StartOn(Window, Card);
            bool Allowed = false;
            ViewModel.CloseAllowed += () => Allowed = true;
            AnnouncedText Before = InCard<AnnouncedText>(Window, "WebInterfaceStateText");
            Before.Focus();
            Settle(Window);
            Assert.That(UserClose(Window), Is.True);
            Settle(Window);
            Assert.That((ViewModel.IsConfirmingWebClose, ViewModel.IsConfirmingClose), Is.EqualTo((true, false)), "the web interface's question first");
            Press(ViewModel.StopWebAndCloseCommand);
            Assert.That(UserClose(Window), Is.True, "a close meanwhile waits for the stop");
            WaitUntil(() => ViewModel.IsConfirmingClose, () => "then the monitoring's question");
            Settle(Window);
            Assert.That((ViewModel.IsConfirmingWebClose, ViewModel.IsStoppingWebForClose, Allowed, Window.IsVisible), Is.EqualTo((false, false, false, true)));
            Assert.That((Card.State, Closed(Port)), Is.EqualTo((WebInterfaceState.Stopped, true)), "stopped before the monitoring's question");
            Assert.That(Named<Button>(Window, "KeepOpenButton").IsFocused, Is.True, "the monitoring's question has the focus");
            Press(ViewModel.KeepOpenCommand);
            Settle(Window);
            Assert.That((ViewModel.IsConfirmingClose, Window.IsVisible), Is.EqualTo((false, true)));
            Assert.That(Focused(Window), Is.SameAs(Before), "the focus goes back where the close began");
            Assert.That(ViewModel.Monitoring!.Controller.View().Phase, Is.EqualTo(MonitoringControlPhase.Running), "the monitoring runs on");
            //kept open: the card can start it again
            Assert.That(Card.CanStart, Is.True);
            StartOn(Window, Card, Port);
            Window.Close();
        }

        [AvaloniaTest]
        public void StopTheWebInterfaceAndClose_WithoutTheMonitoring_ClosesTheWindow()
        {
            var (Window, ViewModel, Card) = Open();
            int Port = StartOn(Window, Card);
            bool Allowed = false;
            ViewModel.CloseAllowed += () => Allowed = true;
            Assert.That(UserClose(Window), Is.True);
            Press(ViewModel.StopWebAndCloseCommand);
            Assert.That(ViewModel.IsStoppingWebForClose || Allowed, Is.True);
            WaitUntil(() => Allowed, () => "the close goes on once it stopped");
            Assert.That(Closed(Port), Is.True, "stopped before the window closed");
            WaitUntil(() => !Window.IsVisible, () => "closed");
        }

        [AvaloniaTest]
        public void TheOperatingSystemsShutdown_AndAProgrammaticClose_NeverAsk_AndStopTheWebInterfaceBeforeTheMonitoring()
        {
            WriteSearch();
            var (Window, ViewModel, Card) = Open();
            Press(ViewModel.MonitoringTab!.StartCommand);
            Waited.Await();
            Waiting(ViewModel);
            int Port = StartOn(Window, Card);
            DesktopMonitoring Monitoring = ViewModel.Monitoring!;
            Assert.That(ViewModel.HoldsClose(false), Is.False, "a close that is not the person's (Campertron's own, the system's shutdown) is never asked about");
            // a request the web interface has begun to read holds its stop (Kestrel waits for it, within its bound), so the order is
            // seen, not raced: its request line and a header sent, the headers' end not yet
            using var Held = new TcpClient(AddressFamily.InterNetwork);
            Held.Connect(IPAddress.Loopback, Port);
            NetworkStream Request = Held.GetStream();
            Request.Write(System.Text.Encoding.ASCII.GetBytes("GET /healthz HTTP/1.1\r\nHost: 127.0.0.1:" + Port.ToString(CultureInfo.InvariantCulture) + "\r\n"));
            Thread.Sleep(200);
            Assert.That(UserClose(Window, WindowCloseReason.OSShutdown), Is.False, "the operating system's shutdown is never held back");
            Assert.That((ViewModel.IsConfirmingWebClose, Window.IsVisible), Is.EqualTo((false, false)), "nothing asked: the window closed");
            Task WebStop = ViewModel.PendingWebStop!;
            Thread.Sleep(300);
            Assert.That((WebStop.IsCompleted, Monitoring.Stopping), Is.EqualTo((false, (Task?)null)), "the request holds the web interface's stop, and the monitoring's stop waits for it");
            Request.Write("\r\n"u8);
            WaitUntil(() => WebStop.IsCompleted, () => "the web interface stopped once the request ended");
            WaitUntil(() => Monitoring.Stopping != null, () => "then the monitoring's stop began");
            Assert.That(Monitoring.Stopping!.Wait(Long), Is.True);
            Assert.That((Closed(Port), Card.Host.Start(Port)), Is.EqualTo((true, false)), "nothing listens, and no start is taken any more");
        }

        [AvaloniaTest]
        public void AfterTheWindowClosed_TheProcessWaitsForTheStop_SayingWhyPastItsNotice_WithoutAPathOrAnAddress()
        {
            var (Window, ViewModel, Card) = Open();
            int Port = StartOn(Window, Card);
            var Error = new StringWriter();
            //a notice of no time: the stop takes longer, so its line is written, and the wait goes on to its end
            Assert.That(App.StopWebInterface(Card.Host, TimeSpan.Zero, Error), Is.False);
            Assert.That(Error.ToString(), Is.EqualTo(DesktopWebWording.StillStoppingLine + Environment.NewLine));
            Assert.That(Error.ToString(), Does.Not.Contain(Port.ToString(CultureInfo.InvariantCulture)).And.Not.Contain(Folders.Root).And.Not.Contain("127.0.0.1"));
            Assert.That((Card.Host.Stopping!.IsCompleted, Closed(Port)), Is.EqualTo((true, true)));
            var Quiet = new StringWriter();
            Assert.That(App.StopWebInterface(Card.Host, TimeSpan.FromSeconds(30), Quiet), Is.True, "already stopped");
            Assert.That(App.StopWebInterface(null, TimeSpan.Zero, Quiet), Is.True, "no web interface: nothing to wait for");
            Assert.That(Quiet.ToString(), Is.Empty);
            // Program.Run, after the window closed: the web interface's stop first, then the monitoring's (D195 M5)
            List<string> Run = ReferencedMembers(typeof(Program).GetMethod("Run", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!);
            int Web = Run.IndexOf("Campertron.App::StopWebInterface");
            int Monitoring = Run.IndexOf("Campertron.App::StopMonitoring");
            Assert.That((Web >= 0, Monitoring > Web), Is.EqualTo((true, true)), string.Join(", ", Run));
        }

        [AvaloniaTest]
        public void AfterTheWindowClosed_TheCardHearsNothing_AndItsActionsAreUnavailable()
        {
            var (Window, ViewModel, Card) = Open();
            StartOn(Window, Card);
            Window.Close();
            Settle(Window);
            Assert.That((Card.StartCommand.CanExecute(null), Card.StopCommand.CanExecute(null)), Is.EqualTo((false, false)));
            WaitUntil(() => ViewModel.PendingWebStop?.IsCompleted == true, () => "stopped");
            Settle(Window);
            Assert.That(Card.State, Is.EqualTo(WebInterfaceState.Stopped));
            Assert.That(Card.Host.Start(BeamPorts.Free()), Is.False);
        }

        // ---- the layout, the keyboard and the accessibility tree ----

        [AvaloniaTest]
        public void AtTheMinimumWidthAndWide_InLightAndDark_TheCardsControls_AreInsideIt()
        {
            foreach (ThemeVariant Theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
            {
                foreach (double Width in new[] { 720.0, 1400.0 })
                {
                    var (Window, _, Card) = Open();
                    Application.Current!.RequestedThemeVariant = Theme;
                    Window.Width = Width;
                    Settle(Window);
                    AssertInsideCard(Window, "WebInterfaceHeading", "WebInterfaceIntro", "WebInterfaceStateText", "WebInterfacePortBox", "StartWebInterfaceButton", "StopWebInterfaceButton");
                    StartOn(Window, Card);
                    WaitUntil(() => Card.HasShownCode, () => "the code");
                    Press(Card.SpellCodeCommand);
                    Settle(Window);
                    AssertInsideCard(Window, "WebInterfaceAddressText", "OpenWebInterfaceButton", "CopyWebAddressButton", "ShownSetupCodeText", "CopySetupCodeButton", "SpellSetupCodeButton",
                        "SpelledSetupCodeText");
                    Window.Close();
                }
            }
            Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
        }

        private static void AssertInsideCard(MainWindow Window, params string[] Names)
        {
            Border CardBorder = InCard<Border>(Window, "WebInterfaceCard");
            foreach (string Name in Names)
            {
                Control C = InCard<Control>(Window, Name);
                Assert.That(C.IsEffectivelyVisible, Is.True, Name + " is shown");
                Point? TopLeft = C.TranslatePoint(new Point(0, 0), CardBorder);
                Assert.That(TopLeft, Is.Not.Null, Name);
                Assert.That(TopLeft!.Value.X >= 0 && TopLeft.Value.Y >= 0 && TopLeft.Value.X + C.Bounds.Width <= CardBorder.Bounds.Width + 0.5
                    && TopLeft.Value.Y + C.Bounds.Height <= CardBorder.Bounds.Height + 0.5, Is.True, Name + " is inside the card at " + Window.Width);
            }
        }

        [AvaloniaTest]
        public void TheCardsNamesAndLiveRegion_AreAScreenReadersAndTheKeyboardReachesItsActions()
        {
            var (Window, ViewModel, Card) = Open();
            TextBox Port = InCard<TextBox>(Window, "WebInterfacePortBox");
            Assert.That(AutomationProperties.GetName(Port), Is.EqualTo(DesktopWebWording.PortLabel));
            Assert.That(AutomationProperties.GetHelpText(Port), Is.EqualTo(DesktopWebWording.PortHelp));
            Assert.That(CardView(Window).GetVisualDescendants().OfType<Label>().Any(L => ReferenceEquals(L.Target, Port)), Is.True, "the label names the box");
            AnnouncedText State = InCard<AnnouncedText>(Window, "WebInterfaceStateText");
            Assert.That(AutomationProperties.GetLiveSetting(State), Is.EqualTo(AutomationLiveSetting.Polite));
            Assert.That(AutomationProperties.GetName(InCard<Button>(Window, "StartWebInterfaceButton")), Is.EqualTo(DesktopWebWording.StartName));
            Assert.That(AutomationProperties.GetName(InCard<Button>(Window, "StopWebInterfaceButton")), Is.EqualTo(DesktopWebWording.StopName));
            Card.PortText = BeamPorts.Free().ToString(CultureInfo.InvariantCulture);
            Port.Focus();
            Window.KeyPress(Key.Tab, RawInputModifiers.None, PhysicalKey.Tab, null);
            Settle(Window);
            Assert.That(Focused(Window), Is.SameAs(InCard<Button>(Window, "StartWebInterfaceButton")), "Tab from the port reaches Start");
            Window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
            Ended(Card);
            Settle(Window);
            Assert.That(Card.State, Is.EqualTo(WebInterfaceState.Running), "Enter on Start starts it: " + Card.ProblemText);
            Assert.That(State.Text, Is.EqualTo(Card.StateText));
            List<string> Tree = AccessibilityTree(Window);
            Assert.That(Tree, Has.Some.Contains(Card.AddressText!), "the address is read");
            Press(Card.StopCommand);
            Stopped(Card);
        }

        // every name, help text and value of the window's accessibility tree (BeamCardTests')
        internal static List<string> AccessibilityTree(Control Root)
        {
            var Out = new List<string>();
            void Walk(AutomationPeer Peer)
            {
                Out.Add(Peer.GetName() ?? string.Empty);
                Out.Add(Peer.GetHelpText() ?? string.Empty);
                if (Peer.GetProvider<IValueProvider>() is IValueProvider Value)
                {
                    Out.Add(Value.Value ?? string.Empty);
                }
                foreach (AutomationPeer Child in Peer.GetChildren())
                {
                    Walk(Child);
                }
            }
            Walk(ControlAutomationPeer.CreatePeerForElement(Root));
            return Out;
        }

        internal static bool HoldsCode(IEnumerable<string> Texts, string Code) =>
            Texts.Any(T => T.Contains(Code, StringComparison.Ordinal) || T.Replace("-", "").Replace(" ", "").Replace(",", "").Contains(Code.Replace("-", ""), StringComparison.Ordinal));
    }
}
