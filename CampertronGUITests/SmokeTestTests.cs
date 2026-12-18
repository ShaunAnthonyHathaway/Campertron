using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Threading;
using Campertron;
using Campertron.ViewModels;
using Campertron.Views;
using CampertronLibrary.function.Base;
using static CampertronGUITests.GuiTestHelpers;

namespace CampertronGUITests
{
    // `CampertronGUI --smoke-test` (R8). These tests attach the smoke test to a real MainWindow on the headless platform,
    // as SmokeTest.Run does with the classic desktop lifetime. The headless window has no native handle, so the tests
    // pass one; the rendered-frame signal is Avalonia's own (render timer ticks forced) except where a test removes it.
    public class SmokeTestTests
    {
        private static readonly string[] AttachedKeys =
        {
            "window-opened", "native-handle", "ready", "config-path", "rendered-frame", "navigation", "parks", "states",
            "window-size", "render-scaling", "theme", "theme-probe", "settings-probe", "settings-tab", "system-tab", "search-probe", "searches-tab",
            "filter-probe", "results-tab", "run-probe", "monitoring-tab", "guided-setup", "web-start", "web-ready", "web-health", "web-stop", "web-released",
            "close-requested", "closing", "web-secrets", "shutdown", "result",
        };

        // v0.7.0's PR E: a run that starts the web interface creates the web UI's keys in the fixture's settings folder, as every start of it
        // does; removed after each test that made them (the fixture is shared)
        private bool _KeysBefore;
        private static string KeysFolder => Path.Join(GuiTestEnvironment.ConfigPath, "Web.keys");

        [SetUp]
        public void NoteKeys() => _KeysBefore = Directory.Exists(KeysFolder);

        [TearDown]
        public void RemoveKeys()
        {
            if (!_KeysBefore && Directory.Exists(KeysFolder))
            {
                Directory.Delete(KeysFolder, true);
            }
        }

        private sealed class Harness
        {
            public readonly StringWriter Out = new StringWriter();
            public readonly StringWriter Err = new StringWriter();
            private int _Aborted = -1;
            public int Aborted => Volatile.Read(ref _Aborted);
            public SmokeTest Smoke = null!;
            public MainWindow Window = null!;
            public MainWindowViewModel ViewModel = null!;
            public bool Closed;

            public Harness(Func<CampertronInternalConfig>? Loader = null, Func<TopLevel, IPlatformHandle?>? Handle = null,
                Action<TopLevel, Action>? Frame = null, double TimeoutSeconds = 30, Func<int>? WebPort = null,
                Func<SettingsView, SettingsViewModel, string?>? PushoverEditor = null)
            {
                Smoke = new SmokeTest(Out, Err, TimeSpan.FromSeconds(TimeoutSeconds), Code => Interlocked.Exchange(ref _Aborted, Code),
                    Handle ?? (_ => new PlatformHandle(new IntPtr(0x2a), "TEST")), Frame ?? SmokeTest.WaitForRenderedFrame)
                {
                    WebPort = WebPort ?? WebInterfaceProbe.FreeLoopbackPort,
                    Written = () => Out.ToString() + Err.ToString(),
                    PushoverEditor = PushoverEditor ?? SmokeTest.PushoverEditorProblem,
                };
                ViewModel = Loader == null ? new MainWindowViewModel() : new MainWindowViewModel(Loader);
                Window = new MainWindow { DataContext = ViewModel };
                Window.Closed += (_, _) => Closed = true;
                Smoke.Attach(Window);
                Window.Show();
            }

            // Pumps the UI thread (and the render timer, which drives animation frames) until Done.
            public void PumpUntil(Func<bool> Done, int Milliseconds = 15000)
            {
                var Clock = System.Diagnostics.Stopwatch.StartNew();
                while (!Done() && Clock.ElapsedMilliseconds < Milliseconds)
                {
                    Dispatcher.UIThread.RunJobs();
                    AvaloniaHeadlessPlatform.ForceRenderTimerTick();
                    Thread.Sleep(1);
                }
                Dispatcher.UIThread.RunJobs();
            }

            public List<string> Lines => Out.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => l.TrimEnd('\r')).ToList();

            public string Value(string Key) => Lines.Single(l => l.StartsWith("SMOKE " + Key + "=")).Substring(("SMOKE " + Key + "=").Length);
        }

        [Test]
        public void Argument_IsRecognisedOnlyAlone_AndDoesNotAffectVersion()
        {
            Assert.That(SmokeTest.IsRequest(new[] { "--smoke-test" }), Is.True);
            Assert.That(SmokeTest.IsRequest(Array.Empty<string>()), Is.False);
            Assert.That(SmokeTest.IsRequest(null), Is.False);
            Assert.That(SmokeTest.IsRequest(new[] { "--smoke-test", "--version" }), Is.False);
            Assert.That(SmokeTest.IsRequest(new[] { "--SMOKE-TEST" }), Is.False);
            Assert.That(SmokeTest.IsRequest(new[] { "--version" }), Is.False);
            Assert.That(RuntimeInfo.IsVersionRequest(new[] { "--smoke-test" }), Is.False);
            Assert.That(RuntimeInfo.IsVersionRequest(new[] { "--version" }), Is.True);
        }

        [AvaloniaTest]
        public void Success_ReportsEveryStepInOrder_ClosesTheWindow_AndReturnsZero()
        {
            var Run = new Harness();
            Run.PumpUntil(() => Run.Closed);
            int ExitCode = Run.Smoke.Finish(0);

            Assert.That(ExitCode, Is.EqualTo(SmokeTest.PassExitCode), Run.Err.ToString());
            Assert.That(Run.Err.ToString(), Is.Empty);
            Assert.That(Run.Lines.All(l => l.StartsWith("SMOKE ")), Is.True, string.Join("\n", Run.Lines));
            Assert.That(Run.Lines.Select(l => l.Substring(6, l.IndexOf('=') - 6)), Is.EqualTo(AttachedKeys), string.Join("\n", Run.Lines));
            Assert.That(Run.Value("window-opened"), Is.EqualTo("yes"));
            Assert.That(Run.Value("native-handle"), Is.EqualTo("TEST:0x2a"));
            Assert.That(Run.Value("ready"), Is.EqualTo("yes"));
            Assert.That(Run.Value("config-path"), Is.EqualTo(GuiTestEnvironment.ConfigPath));
            Assert.That(Run.Value("parks"), Is.EqualTo("4"));
            Assert.That(Run.Value("states"), Is.EqualTo("2"));
            Assert.That(Run.Value("rendered-frame"), Is.EqualTo("yes"));
            Assert.That(Run.Value("window-size"), Is.EqualTo("1024x768"));
            Assert.That(Run.Value("render-scaling"), Is.EqualTo("1"));
            Assert.That(Run.Value("theme"), Is.EqualTo("Light").Or.EqualTo("Dark"));
            // D50: five top-level tabs (Monitoring since v0.4.0's phase 4) and the nested rows (Monitoring's since phase 5); the
            // fixture has nothing of the guided setup saved, so the window led to Monitoring > Guided setup at the start (phase
            // 5); the parks were counted in Campgrounds > By Park (the row's key keeps the name campsites, D55)
            Assert.That(Run.Value("navigation"), Is.EqualTo("start=Monitoring/Guided setup tabs=Searches,Results,Monitoring,Settings,Campgrounds monitoring=Status,Guided setup settings=Campertron,System campsites=By Park,By City,By State"));
            Assert.That(Run.Value("navigation"), Is.EqualTo(SmokeTest.ExpectedNavigation(true)));
            Assert.That(Run.ViewModel.GuidedSetupLed, Is.True);
            // D50: the theme probe ran in a temporary folder and restored the application's theme; Settings > System shows
            // the theme of the start: System, without a preferences file (the fixture has none)
            Assert.That(Run.Value("theme-probe"), Is.EqualTo("pass default=System saved=Dark reloaded=Dark kept-keys=yes malformed=System unknown=System applied=Light,Dark,System"));
            Assert.That(Directory.GetDirectories(Path.GetTempPath(), "campertron-theme-probe-*"), Is.Empty, "the probe removes its folder");
            Assert.That(Application.Current!.RequestedThemeVariant, Is.EqualTo(ThemeVariant.Default), "the probe restored the application's theme");
            // V011-2 and V011-1: the current configuration and the campground data, nothing pressed and no refresh started;
            // D62: the automatic restart's launcher of this process (the test host runs under the dotnet host; a release
            // archive reports apphost), resolved without starting anything or writing a handoff
            Assert.That(RestartTargets.Current(), Is.Not.Null);
            Assert.That(Run.Value("system-tab"), Is.EqualTo("yes choices=System,Light,Dark selected=System preference=missing configuration=8 paths=startup copy=bound open-folder=bound actions=idle"
                + " campground-data=shown last-refreshed=shown refresh=bound confirmation=ready refresh-state=idle restart=" + RestartTargets.Current()!.Kind));
            Assert.That(Directory.Exists(Path.Join(GuiTestEnvironment.Root, ThemePreferenceStore.FolderName, RestartHandoffStore.FolderName)), Is.False,
                "the smoke test writes no restart handoff");
            Assert.That(File.Exists(Path.Join(GuiTestEnvironment.Root, ThemePreferenceStore.FolderName, ThemePreferenceStore.FileName)), Is.False,
                "the smoke test never writes the user's theme preference");
            // CM5: the settings editor's probe ran in a temporary folder, and the Settings tab opened the fixture's files; since
            // D69 the probe also created and saved a Ntfy.yaml, and the tab's Ntfy.yaml editor is a new file (the fixture has
            // none, and none is written by showing it)
            Assert.That(Run.Value("settings-probe"), Is.EqualTo("pass general=saved email=created,saved ntfy=created,saved backups=exact line-endings=crlf bom=kept comments=kept permissions="
                + (OperatingSystem.IsWindows() ? "access-rules-kept" : "640,600")));
            Assert.That(Run.Value("settings-tab"), Is.EqualTo("yes general=editable email=editable ntfy=new web=new"));
            Assert.That(File.Exists(Path.Join(GuiTestEnvironment.ConfigPath, "Ntfy.yaml")), Is.False, "showing the Ntfy.yaml editor creates nothing");
            Assert.That(Directory.GetDirectories(Path.GetTempPath(), "campertron-settings-probe-*"), Is.Empty, "the probe removes its folder");
            // CM6: the search editor's probe ran in a temporary folder with the fixture's campground data, and the Searches
            // tab listed the fixture's (no) search files and its 12 reservable, enabled campgrounds
            Assert.That(Run.Value("search-probe"), Is.EqualTo("pass created=disabled auto-run=toggled-alone lists=kept comments=kept line-endings=crlf bom=kept "
                + "save-as=created,no-overwrite campground-id=exact permissions=" + (OperatingSystem.IsWindows() ? "access-rules-kept" : "640")));
            Assert.That(Run.Value("searches-tab"), Is.EqualTo("yes files=0 campgrounds=12"));
            Assert.That(Directory.GetDirectories(Path.GetTempPath(), "campertron-search-probe-*"), Is.Empty, "the probe removes its folder");
            Assert.That(Directory.GetFiles(GuiTestEnvironment.ConfigPath, "*.yaml").Select(Path.GetFileName), Is.SubsetOf(new[] { "General.yaml", "Email.yaml" }), "no search file written into the settings folder");
            // D51: the first listed campground with campsites (the fixture's Alpha) gave its filter values on a worker thread,
            // the fixture database has Campertron's index, and a selector checked a value
            Assert.That(Run.Value("filter-probe"), Is.EqualTo("pass campground=" + GuiTestEnvironment.CampgroundAlphaID
                + " campsites=4 equipment=5 types=3 names=3 attributes=4 thread=worker index=yes selector=toggled"));
            // GS2: the Results tab with the startup's folders and its bound buttons, then the run probe in a temporary folder
            // with a fixture campground and transport: a completed run bound to the list, a prompt cancel, a block without exit
            Assert.That(Run.Value("results-tab"), Is.EqualTo("yes files=0 paths=startup start=bound cancel=bound"));
            Assert.That(Run.Value("run-probe"), Does.Match("^pass planned=1 completed=openings:[1-9][0-9]* results=bound canceled=prompt blocked=no-exit cooldown=on network=none$"));
            Assert.That(Directory.GetDirectories(Path.GetTempPath(), "campertron-run-probe-*"), Is.Empty, "the probe removes its folder");
            Assert.That(Run.ViewModel.Results!.IsDetached, Is.True, "the close detached the Results tab");
            Assert.That(Named<ResultsView>(Run.Window, "ResultsContent").DataContext, Is.SameAs(Run.ViewModel.Results), "the real tab got its view model back");
            // v0.4.0's phase 4 (D115, D118): the Monitoring tab bound to the application's monitoring, which no start starts;
            // Start is never pressed: no monitoring, no lock file, no request; the close stopped the tab's reading and the
            // application's monitoring
            Assert.That(Run.Value("monitoring-tab"), Is.EqualTo("yes state=idle generation=0 start=bound stop=unavailable restart=unavailable timer=on"));
            Assert.That(Run.ViewModel.Monitoring!.Controller.View().Generation, Is.Zero, "the smoke test starts no monitoring");
            Assert.That(File.Exists(Path.Join(GuiTestEnvironment.ConfigPath, CampertronLibrary.function.RecDotOrg.monitoring.MonitoringLock.FileName)), Is.False, "no monitoring lock");
            Assert.That(Run.ViewModel.MonitoringTab!.IsDetached, Is.True, "the close detached the Monitoring tab");
            Assert.That(Run.ViewModel.MonitoringTab.TimerRunning, Is.False, "the tab's reading stopped with the window");
            // v0.4.0's phase 5: the guided setup shown at its first step after the lead; Continue is never pressed: nothing chosen,
            // saved or started (no search file, no settings file but the fixture's, no monitoring); the close detached it
            Assert.That(Run.Value("guided-setup"), Is.EqualTo("yes led=yes step=method state=unconfigured methods=email,ntfy continue=bound"));
            Assert.That(Run.ViewModel.GuidedSetup!.Method, Is.Null, "nothing was chosen");
            Assert.That(Run.ViewModel.GuidedSetup.IsDetached, Is.True, "the close detached the guided setup");
            // v0.7.0's PR E (D199): the application's web interface started by the card's Start on this computer only at a free port, its
            // address, its setup code on the screen and the browser asked once after it listened (the probe's launcher: nothing opened), the
            // health answer on both loopback addresses, a page led to the setup and another host name refused, then the card's Stop, the
            // port released on both addresses, nothing started again, and the output without the setup code, a key or a key's path
            string Runtime = "rid=" + System.Runtime.InteropServices.RuntimeInformation.RuntimeIdentifier + " arch=" + System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture;
            Assert.That(Run.Value("web-start"), Does.Match("^running " + System.Text.RegularExpressions.Regex.Escape(Runtime) + " listen=this-computer port=[1-9][0-9]{3,4} starts=1$"));
            string Port = System.Text.RegularExpressions.Regex.Match(Run.Value("web-start"), " port=([0-9]+) ").Groups[1].Value;
            Assert.That(int.Parse(Port, System.Globalization.CultureInfo.InvariantCulture), Is.InRange(1024, 65535));
            Assert.That(Run.Value("web-ready"), Is.EqualTo("yes address=http://127.0.0.1:" + Port + "/ setup-code=on-screen browser=asked-once-after-ready,not-opened"));
            Assert.That(Run.Value("web-health"), Is.EqualTo("ok ipv4=200 ipv6=200 body=ok pages=setup host-check=400 session-cookies=none"));
            Assert.That(Run.Value("web-stop"), Is.EqualTo("stopped state=Stopped address=none setup-code=cleared listen=this-computer starts=1"));
            Assert.That(Run.Value("web-released"), Is.EqualTo("yes ipv4=refused ipv6=refused restart=none"));
            Assert.That(Run.Value("web-secrets"), Is.EqualTo("none setup-code=absent keys=absent paths=absent"));
            DesktopWebHost Web = Run.ViewModel.WebHost!;
            Assert.That((Web.State, Web.IsOn, Web.Starts, Web.Address, Web.SetupCode), Is.EqualTo((CampertronWeb.WebInterfaceState.Stopped, false, 1, (Uri?)null, (string?)null)));
            Assert.That(Run.ViewModel.SystemSettings.WebInterface!.BrowserOpenings, Is.EqualTo(1), "the card asked for the browser once, after the start");
            Assert.That(Run.ViewModel.SystemSettings.WebInterface.BrowserWarning, Is.Null, "the probe's launcher answered; no browser was opened");
            Assert.That(WebInterfaceProbe.Connect(System.Net.IPAddress.Loopback, int.Parse(Port, System.Globalization.CultureInfo.InvariantCulture)), Is.EqualTo("refused"));
            Assert.That(Directory.Exists(KeysFolder), Is.True, "the web interface's start made its keys, as every start does");
            Assert.That(File.Exists(Path.Join(GuiTestEnvironment.ConfigPath, "Web.password")) || File.Exists(Path.Join(GuiTestEnvironment.ConfigPath, "Web.yaml")), Is.False,
                "no password and no Web.yaml written");
            Assert.That(Run.Out.ToString(), Does.Not.Match("[ABCDEFGHJKMNPQRSTVWXYZ23456789]{4}-[ABCDEFGHJKMNPQRSTVWXYZ23456789]{4}-[ABCDEFGHJKMNPQRSTVWXYZ23456789]{4}"),
                "no setup code in the report");
            Assert.That(Run.Value("close-requested"), Is.EqualTo("yes"));
            Assert.That(Run.Value("closing"), Is.EqualTo("programmatic=yes reason=WindowClosing"));
            Assert.That(Run.Value("shutdown"), Is.EqualTo("clean exit-code=0"));
            Assert.That(Run.Value("result"), Is.EqualTo("pass"));
            Assert.That(Run.Aborted, Is.EqualTo(-1));
        }

        [AvaloniaTest]
        public void StartupFailure_FailsWithTheReasonOnStandardError()
        {
            var Run = new Harness(Loader: () => throw new InvalidDataException("Property 'theme' not found on type 'GeneralConfig'."));
            Run.PumpUntil(() => Run.Closed);
            int ExitCode = Run.Smoke.Finish(0);

            Assert.That(ExitCode, Is.EqualTo(SmokeTest.FailExitCode));
            Assert.That(Run.Err.ToString(), Does.Contain("startup failed: Property 'theme' not found on type 'GeneralConfig'."));
            Assert.That(Run.Value("result"), Is.EqualTo("fail"));
            Assert.That(Run.Lines.Any(l => l.StartsWith("SMOKE ready=")), Is.False);
            Assert.That(Run.Lines.Any(l => l.StartsWith("SMOKE shutdown=")), Is.False);
        }

        // v0.7.1's readiness corrections: Pushover.yaml's editor is checked on the Settings tab after its line, which keeps its words
        // (the release policy checks each line as it is); one that did not initialize fails the smoke test there, and nothing after
        // the line runs. The check itself: PushoverSettingsEditorTests; that it passes on a clean start: the success test above
        [AvaloniaTest]
        public void APushoverEditorThatDidNotInitialize_FailsTheSmokeTest_AfterTheSettingsTabsLine()
        {
            SettingsViewModel? Checked = null;
            var Run = new Harness(PushoverEditor: (View, Settings) =>
            {
                Checked = Settings;
                return "its view is not bound to its form";
            });
            Run.PumpUntil(() => Run.Closed);

            Assert.That(Run.Smoke.Finish(0), Is.EqualTo(SmokeTest.FailExitCode));
            Assert.That(Checked, Is.SameAs(Run.ViewModel.Settings), "the window's own settings");
            Assert.That(Run.Err.ToString(), Does.Contain("the Pushover.yaml editor did not initialize: its view is not bound to its form"));
            Assert.That(Run.Value("settings-tab"), Is.EqualTo("yes general=editable email=editable ntfy=new web=new"), "its line as it was");
            Assert.That(Run.Lines.Select(l => l.Substring(6, l.IndexOf('=') - 6)).SkipWhile(K => K != "settings-tab").Skip(1), Is.EqualTo(new[] { "result" }),
                string.Join("\n", Run.Lines));
            Assert.That(Run.Value("result"), Is.EqualTo("fail"));
        }

        [AvaloniaTest]
        public void MissingNativeHandle_Fails()
        {
            var Run = new Harness(Handle: _ => null);
            Run.PumpUntil(() => Run.Closed);

            Assert.That(Run.Smoke.Finish(0), Is.EqualTo(SmokeTest.FailExitCode));
            Assert.That(Run.Err.ToString(), Does.Contain("no native platform handle"));
            Assert.That(Run.Value("result"), Is.EqualTo("fail"));

            var Zero = new Harness(Handle: _ => new PlatformHandle(IntPtr.Zero, "TEST"));
            Zero.PumpUntil(() => Zero.Closed);
            Assert.That(Zero.Smoke.Finish(0), Is.EqualTo(SmokeTest.FailExitCode));
            Assert.That(Zero.Err.ToString(), Does.Contain("no native platform handle"));
        }

        // Without a rendered frame the smoke test times out: it reports the step it waited for and exits with code 2
        // (the process exits even if the UI thread is blocked).
        [AvaloniaTest]
        public void MissingRenderedFrame_TimesOut()
        {
            var Run = new Harness(Frame: (_, _) => { }, TimeoutSeconds: 1);
            Run.PumpUntil(() => Run.Aborted != -1, 10000);

            Assert.That(Run.Aborted, Is.EqualTo(SmokeTest.TimeoutExitCode));
            Assert.That(Run.Err.ToString(), Does.Contain("timed out after 1 s waiting for a rendered frame"));
            Assert.That(Run.Value("result"), Is.EqualTo("fail"));
            Assert.That(Run.Lines.Any(l => l.StartsWith("SMOKE rendered-frame=")), Is.False);
            Assert.That(Run.Lines.Any(l => l.StartsWith("SMOKE parks=")), Is.False);
            Assert.That(Run.Lines.Any(l => l.StartsWith("SMOKE close-requested=")), Is.False);
            Run.Window.Close();
            Dispatcher.UIThread.RunJobs();
            Assert.That(Run.Smoke.Finish(0), Is.Not.EqualTo(SmokeTest.PassExitCode));
            Assert.That(Run.Lines.Count(l => l.StartsWith("SMOKE result=")), Is.EqualTo(1), "no second result after the timeout");
        }

        // A window closed by anything but the smoke test (here, while the data is still being prepared) is a failure.
        [AvaloniaTest]
        public void WindowClosedBeforeTheSmokeTestFinished_Fails()
        {
            using var Gate = new ManualResetEventSlim();
            var Run = new Harness(Loader: () => { Gate.Wait(TimeSpan.FromSeconds(20)); return CampertronLibrary.function.RecDotOrg.data.Load.GetConfig(); });
            Run.PumpUntil(() => Run.Lines.Any(l => l.StartsWith("SMOKE native-handle=")));
            Run.Window.Close();
            Dispatcher.UIThread.RunJobs();
            Gate.Set();
            Run.ViewModel.PendingPreparation.Wait(TimeSpan.FromSeconds(20));

            Assert.That(Run.Smoke.Finish(0), Is.EqualTo(SmokeTest.FailExitCode));
            Assert.That(Run.Err.ToString(), Does.Contain("the window was closed before the smoke test finished (programmatic=yes reason=WindowClosing)"));
            Assert.That(Run.Value("result"), Is.EqualTo("fail"));
        }

        // TD-56: a failure reported from another thread (an unhandled exception on a worker) closes the window through the
        // dispatcher Attach captured on the UI thread
        [AvaloniaTest]
        public void AFailureFromAWorkerThread_ClosesTheWindow()
        {
            using var Gate = new ManualResetEventSlim();
            var Run = new Harness(Loader: () => { Gate.Wait(TimeSpan.FromSeconds(20)); return CampertronLibrary.function.RecDotOrg.data.Load.GetConfig(); });
            Run.PumpUntil(() => Run.Lines.Any(l => l.StartsWith("SMOKE native-handle=")));
            Assert.That(Task.Run(() => Run.Smoke.Fail("a failure on a worker thread")).Wait(TimeSpan.FromSeconds(10)), Is.True);
            Run.PumpUntil(() => Run.Closed);
            Gate.Set();
            Run.ViewModel.PendingPreparation.Wait(TimeSpan.FromSeconds(20));

            Assert.That(Run.Closed, Is.True, "the close reached the window's dispatcher");
            Assert.That(Run.Smoke.Finish(0), Is.EqualTo(SmokeTest.FailExitCode));
            Assert.That(Run.Err.ToString(), Does.Contain("a failure on a worker thread"));
            Assert.That(Run.Value("result"), Is.EqualTo("fail"));
        }

        // TD-56: a failure reported from a worker thread before anything was attached (no window to close) asks for no
        // dispatcher, so the worker never becomes the UI thread. A plain test, so that this thread plays the UI thread; the
        // reset stands for the moment between two headless tests
        [Test]
        public void AFailureFromAWorkerThread_BeforeAttach_MakesNoWorkerTheUiThread()
        {
            MethodInfo? Reset = typeof(Dispatcher).GetMethod("ResetBeforeUnitTests", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.That(Reset, Is.Not.Null, "Avalonia's reset between two headless tests (Dispatcher.ResetBeforeUnitTests) was not found: reassess this test after the Avalonia change");
            Reset!.Invoke(null, null);
            try
            {
                var Smoke = new SmokeTest(new StringWriter(), new StringWriter(), TimeSpan.FromSeconds(30), _ => { }, _ => null, (_, _) => { });
                Assert.That(Task.Run(() => Smoke.Fail("an early failure")).Wait(TimeSpan.FromSeconds(10)), Is.True);
                Assert.That(Smoke.Failure, Is.EqualTo("an early failure"));
                Assert.That(Dispatcher.UIThread.CheckAccess(), Is.True, "the worker asked for Dispatcher.UIThread and became the UI thread");
            }
            finally
            {
                Reset.Invoke(null, null);
            }
        }

        // TD-56: only Attach, which runs on the UI thread, asks for Dispatcher.UIThread; Fail and every lambda use the
        // dispatcher it captured
        [Test]
        public void TheSmokeTest_AsksForTheUiDispatcherOnlyInAttach()
        {
            const string UiThread = "Avalonia.Threading.Dispatcher::get_UIThread";
            const BindingFlags Declared = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            Assert.That(typeof(SmokeTest).GetMethods(Declared).Where(M => ReferencedMembers(M).Contains(UiThread)).Select(M => M.Name), Is.EqualTo(new[] { "Attach" }));
            List<string> FromLambdas = typeof(SmokeTest).GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic)
                .SelectMany(T => T.GetMethods(Declared)).SelectMany(ReferencedMembers).ToList();
            Assert.That(FromLambdas, Does.Not.Contain(UiThread));
            Assert.That(ReferencedMembers(typeof(SmokeTest).GetMethod(nameof(SmokeTest.Fail))!), Does.Contain("Avalonia.Threading.Dispatcher::Post"), "Fail posts to the captured dispatcher");
        }

        // v0.7.0's PR E: a port another program holds fails the web interface's start in the hosted web UI's fixed words; the probe
        // reports where it stopped, nothing listens after it and the window closes (no question about a web interface that runs)
        [AvaloniaTest]
        public void WebInterface_AtAPortInUse_FailsTheStart_AndTheWindowCloses()
        {
            var Held = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
            Held.Start();
            try
            {
                int Port = ((System.Net.IPEndPoint)Held.LocalEndpoint).Port;
                var Run = new Harness(WebPort: () => Port);
                Run.PumpUntil(() => Run.Closed, 30000);

                Assert.That(Run.Closed, Is.True, "the window closed after the failed start");
                Assert.That(Run.Smoke.Finish(0), Is.EqualTo(SmokeTest.FailExitCode));
                Assert.That(Run.Value("web-start"), Does.Match("^failed rid=[a-z0-9-]+ arch=[A-Za-z0-9]+ port=" + Port + "$"));
                Assert.That(Run.Err.ToString(), Does.Contain("the web interface probe failed: the web interface did not start: ").And.Contain("port " + Port));
                Assert.That(Run.Err.ToString(), Does.Not.Contain("Exception").And.Not.Contain(GuiTestEnvironment.Root));
                Assert.That(Run.Lines.Any(l => l.StartsWith("SMOKE web-ready=") || l.StartsWith("SMOKE close-requested=") || l.StartsWith("SMOKE web-secrets=")), Is.False);
                Assert.That(Run.Value("result"), Is.EqualTo("fail"));
                Assert.That(Run.ViewModel.WebHost!.IsOn, Is.False);
            }
            finally
            {
                Held.Stop();
            }
        }

        // v0.7.0's PR E: a setup code in the process's output fails web-secrets, which names the finding and never the code
        [AvaloniaTest]
        public void WebSecrets_ASetupCodeInTheOutput_Fails_WithoutShowingIt()
        {
            var Run = new Harness();
            Run.PumpUntil(() => Run.ViewModel.WebHost?.SetupCode != null, 30000);
            string Code = Run.ViewModel.WebHost!.SetupCode!;
            Run.Out.WriteLine("a leak: " + Code);
            Run.PumpUntil(() => Run.Closed, 30000);

            Assert.That(Run.Smoke.Finish(0), Is.EqualTo(SmokeTest.FailExitCode));
            Assert.That(Run.Value("web-secrets"), Is.EqualTo("found setup-code=present keys=absent paths=absent"));
            Assert.That(Run.Err.ToString(), Does.Contain("the output holds a secret of the web interface").And.Not.Contain(Code));
            Assert.That(Run.Value("result"), Is.EqualTo("fail"));
            Assert.That(Run.Lines.Any(l => l.StartsWith("SMOKE shutdown=")), Is.False);
        }

        // v0.7.0's PR E: the port the release's smoke test starts at is free on both loopback addresses, from 1024 up
        [Test]
        public void FreeLoopbackPort_IsFreeOnBothLoopbackAddresses()
        {
            int Port = WebInterfaceProbe.FreeLoopbackPort();
            Assert.That(Port, Is.InRange(1024, 65535));
            var V4 = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, Port);
            var V6 = new System.Net.Sockets.TcpListener(System.Net.IPAddress.IPv6Loopback, Port);
            V4.Start();
            V6.Start();
            V6.Stop();
            V4.Stop();
            Assert.That(WebInterfaceProbe.Connect(System.Net.IPAddress.Loopback, Port), Is.EqualTo("refused"));
        }

        // v0.7.0's PR E: the smoke test's console writes both streams on as before and keeps what they were given for web-secrets
        [Test]
        public void SmokeConsole_WritesBothStreamsOn_AndRecordsThem()
        {
            TextWriter Out = Console.Out, Error = Console.Error;
            var To = new StringWriter();
            var ErrorTo = new StringWriter();
            Console.SetOut(To);
            Console.SetError(ErrorTo);
            try
            {
                SmokeConsole Recorded = SmokeConsole.Install();
                Console.Out.WriteLine("SMOKE startup=one");
                Console.Error.Write('x');
                Console.Error.Write(new[] { 'a', 'b', 'c' }, 1, 2);
                Assert.That(To.ToString(), Is.EqualTo("SMOKE startup=one" + Environment.NewLine));
                Assert.That(ErrorTo.ToString(), Is.EqualTo("xbc"));
                Assert.That(Recorded.Text(), Is.EqualTo("SMOKE startup=one" + Environment.NewLine + "xbc"));
            }
            finally
            {
                Console.SetOut(Out);
                Console.SetError(Error);
            }
        }

        // v0.7.0's PR E: the answers a running web UI gives a stranger, read without a proxy, a redirect or a name; a closed port answers
        // nothing (no web UI runs here)
        [Test]
        public void Answers_WithoutAWebUi_AreUnreachable_AndFailTheLine()
        {
            int Port = WebInterfaceProbe.FreeLoopbackPort();
            (bool Passed, string Line) = WebInterfaceProbe.Answers(Port);
            Assert.That(Passed, Is.False);
            Assert.That(Line, Is.EqualTo("failed ipv4=unreachable ipv6=unreachable body=other pages=open-unreachable host-check=unreachable session-cookies=none"));
        }

        // v0.7.0's PR E: each loopback address is asked on its own, so an answer on one never stands for the other; a stand-in server
        // that answers everything with 200 "ok" and a session cookie, on one loopback address only (no web UI runs here), is seen at
        // that address alone, its cookie said, and the line fails
        [TestCase("127.0.0.1", "failed ipv4=200 ipv6=unreachable body=other pages=open-200 host-check=200 session-cookies=set")]
        [TestCase("::1", "failed ipv4=unreachable ipv6=200 body=other pages=open-unreachable host-check=unreachable session-cookies=set")]
        public void Answers_AskEachLoopbackAddressOnItsOwn_AndSayASessionCookie(string Address, string Expected)
        {
            using var Server = new StandInServer(Address);
            (bool Passed, string Line) = WebInterfaceProbe.Answers(Server.Port);
            Assert.That(Passed, Is.False);
            Assert.That(Line, Is.EqualTo(Expected));
            Assert.That(Server.Answered, Is.EqualTo(Address == "127.0.0.1" ? 3 : 1), "the stand-in answered only the requests for its own address");
        }

        // TD-93: the stand-in is held from the moment its last answer is sent until the count was read, so a count added only after the
        // send cannot be there yet; CI #616 met that moment by chance (expected 3, was 2)
        [TestCase("127.0.0.1", 3)]
        [TestCase("::1", 1)]
        public void TheStandInsCount_IsCertain_AsSoonAsItsLastAnswerArrived(string Address, int Expected)
        {
            var CountRead = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using var Server = new StandInServer(Address, async (Stream, Answer, Number) =>
            {
                await Stream.WriteAsync(Answer);
                if (Number == Expected)
                {
                    await CountRead.Task;
                }
            });
            try
            {
                WebInterfaceProbe.Answers(Server.Port);
                Assert.That(Server.Answered, Is.EqualTo(Expected));
            }
            finally
            {
                CountRead.SetResult();
            }
        }

        // TD-93: an answer that is cut short is said in the line, at its own place, whichever of the requests it was
        [TestCase("127.0.0.1", 1, "failed ipv4=unreachable ipv6=unreachable body=other pages=open-200 host-check=200 session-cookies=set")]
        [TestCase("127.0.0.1", 2, "failed ipv4=200 ipv6=unreachable body=other pages=open-unreachable host-check=200 session-cookies=set")]
        [TestCase("127.0.0.1", 3, "failed ipv4=200 ipv6=unreachable body=other pages=open-200 host-check=unreachable session-cookies=set")]
        [TestCase("::1", 1, "failed ipv4=unreachable ipv6=unreachable body=other pages=open-unreachable host-check=unreachable session-cookies=none")]
        public void AnAnswerCutShort_IsSaidInTheLine(string Address, int Cut, string Expected)
        {
            using var Server = new StandInServer(Address, (Stream, Answer, Number) => Stream.WriteAsync(Number == Cut ? Answer[..^1] : Answer).AsTask());
            (bool Passed, string Line) = WebInterfaceProbe.Answers(Server.Port);
            Assert.That(Passed, Is.False);
            Assert.That(Line, Is.EqualTo(Expected));
        }

        // TD-93: an answer that never came (its connection closed without a byte) is seen too: .NET sends such a request again by itself,
        // so the line can be whole, and then the count is one too many
        [TestCase("127.0.0.1", 1, "failed ipv4=200 ipv6=unreachable body=other pages=open-200 host-check=200 session-cookies=set", 3)]
        [TestCase("127.0.0.1", 2, "failed ipv4=200 ipv6=unreachable body=other pages=open-200 host-check=200 session-cookies=set", 3)]
        [TestCase("127.0.0.1", 3, "failed ipv4=200 ipv6=unreachable body=other pages=open-200 host-check=200 session-cookies=set", 3)]
        [TestCase("::1", 1, "failed ipv4=unreachable ipv6=200 body=other pages=open-unreachable host-check=unreachable session-cookies=set", 1)]
        public void AnAnswerThatNeverCame_IsSeenInTheLineOrInTheCount(string Address, int Missing, string Whole, int Requests)
        {
            using var Server = new StandInServer(Address, (Stream, Answer, Number) => Number == Missing ? Task.CompletedTask : Stream.WriteAsync(Answer).AsTask());
            (_, string Line) = WebInterfaceProbe.Answers(Server.Port);
            Assert.That((Line, Server.Answered), Is.Not.EqualTo((Whole, Requests)));
        }

        // A server on one loopback address only that answers every request with 200 "ok" and a session cookie, one connection after the
        // other, and counts its answers. Send replaces how an answer is sent (the stream, the answer, its number from 1).
        private sealed class StandInServer : IDisposable
        {
            private readonly System.Net.Sockets.TcpListener _Listener;
            private readonly Task _Served;
            private int _Answered;

            internal StandInServer(string Address, Func<System.Net.Sockets.NetworkStream, byte[], int, Task>? Send = null)
            {
                Port = WebInterfaceProbe.FreeLoopbackPort();
                _Listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Parse(Address), Port);
                _Listener.Start();
                _Served = Task.Run(() => Serve(Send ?? ((Stream, Answer, _) => Stream.WriteAsync(Answer).AsTask())));
            }

            internal int Port { get; }

            internal int Answered => Volatile.Read(ref _Answered);

            private async Task Serve(Func<System.Net.Sockets.NetworkStream, byte[], int, Task> Send)
            {
                try
                {
                    for (int Number = 1; ; Number++)
                    {
                        using System.Net.Sockets.TcpClient Client = await _Listener.AcceptTcpClientAsync();
                        using System.Net.Sockets.NetworkStream Stream = Client.GetStream();
                        var Head = new System.Text.StringBuilder();
                        var Buffer = new byte[4096];
                        while (!Head.ToString().Contains("\r\n\r\n", StringComparison.Ordinal))
                        {
                            int Read = await Stream.ReadAsync(Buffer);
                            if (Read == 0)
                            {
                                break;
                            }
                            Head.Append(System.Text.Encoding.ASCII.GetString(Buffer, 0, Read));
                        }
                        byte[] Answer = System.Text.Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Length: 2\r\nSet-Cookie: campertron-session-stand-in=1\r\nConnection: close\r\n\r\nok");
                        // counted before it is sent: whoever has the answer finds it counted (TD-93)
                        Interlocked.Increment(ref _Answered);
                        await Send(Stream, Answer, Number);
                    }
                }
                catch (Exception ex) when (ex is System.Net.Sockets.SocketException or ObjectDisposedException or IOException or InvalidOperationException)
                {
                    // the listener stopped
                }
            }

            public void Dispose()
            {
                _Listener.Stop();
                Assert.That(_Served.Wait(TimeSpan.FromSeconds(10)), Is.True, "the stand-in stopped");
            }
        }

        [AvaloniaTest]
        public void UncleanLifetimeExit_Fails()
        {
            var Run = new Harness();
            Run.PumpUntil(() => Run.Closed);

            Assert.That(Run.Smoke.Finish(3), Is.EqualTo(SmokeTest.FailExitCode));
            Assert.That(Run.Err.ToString(), Does.Contain("the application lifetime returned exit code 3"));
            Assert.That(Run.Value("result"), Is.EqualTo("fail"));
            Assert.That(Run.Lines.Any(l => l.StartsWith("SMOKE shutdown=")), Is.False);
        }
    }
}
