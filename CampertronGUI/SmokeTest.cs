using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform;
using Avalonia.Threading;
using Campertron.ViewModels;
using Campertron.Views;
using CampertronLibrary.function.Base;
using System;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;

namespace Campertron
{
    // `CampertronGUI --smoke-test` (R8): a release smoke test of the real GUI on a real platform. It starts the normal
    // application and window, lets the normal startup prepare the configuration and database, waits for the window's
    // native handle, the ready state with data and a rendered frame, then closes the window through the normal lifetime.
    // Every step prints one "SMOKE key=value" line to standard output; the exit code is 0 only if every step passed.
    // Failures are explained on standard error. Nothing else differs from a normal start: same data folder, same
    // Load.GetConfig, no extra network access. Since CM5 it also runs the settings editor's probe (SettingsProbe) in a
    // new temporary folder, which it removes, and shows the Settings tab; since CM6 the search editor's probe
    // (SearchProbe, also in a temporary folder, with the installed campground data) and the Searches tab; since GS2 the
    // Results tab and runs of the search service with a fixture campground and a fixture transport (RunProbe, in a
    // temporary folder); since D50 the four top-level tabs and the two nested rows, the theme preference's store and the
    // three themes (ThemeProbe, in a temporary folder) and Settings > System; since V011-2 (D60) its current configuration,
    // whose Copy and Open settings folder it never presses; since V011-1 (D61) its campground data, whose Refresh campground
    // data… it never presses (no refresh, download or confirmation); since v0.4.0's phase 4 (D118) the Monitoring tab
    // between Results and Settings, whose Start it never presses: the monitoring exists, was never started and Start, Stop
    // and Restart are bound (no monitoring, lock file or request); since phase 5 its own row (Status, Guided setup), the
    // window's lead to the guided setup when nothing of it is saved, and the guided setup's step shown, whose Continue it
    // never presses. Since v0.7.0's PR E (D199) the web interface the application hosts (WebInterfaceProbe): started by the Web interface
    // card's Start on this computer only, at a free port of its loopback addresses, its health answer, its sign-in and Host checks, then
    // the card's Stop and the port released; the browser is never opened (the probe replaces the window's launcher) and the setup code is
    // never printed: at the end the process's own output is searched for it, the web UI's key values and their paths (web-secrets), and
    // the application's end stops the web interface as Program.Run does. Nothing is written into the settings folder but the web UI's
    // keys (Web.keys, which every start of the web interface creates), nothing into the user's theme preference, nothing listens beyond
    // this computer's loopback addresses and nothing reaches recreation.gov.
    public sealed class SmokeTest
    {
        public const string Argument = "--smoke-test";
        public const int PassExitCode = 0;
        public const int FailExitCode = 1;
        public const int TimeoutExitCode = 2;
        public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(60);

        private readonly TextWriter _Out;
        private readonly TextWriter _Err;
        private readonly TimeSpan _Timeout;
        private readonly Action<int> _Abort;
        private readonly Func<TopLevel, IPlatformHandle?> _Handle;
        private readonly Action<TopLevel, Action> _OnRenderedFrame;
        private readonly object _Lock = new object();
        private Timer? _Timer;
        private MainWindow? _Window;
        private MainWindowViewModel? _ViewModel;
        // the UI thread's dispatcher, captured by Attach on the UI thread: Fail posts to it from any thread and never asks
        // for Dispatcher.UIThread itself (TD-56)
        private Dispatcher? _Ui;
        private string _Waiting = "the window to open";
        private bool _Opened;
        private bool _Ready;
        private bool _CloseRequested;
        private bool _Closed;
        private bool _Finished;
        private string? _Failure;
        private WebInterfaceProbe? _WebProbe;

        // the port of the web interface's start (tests: a port in use); production: a free port of this computer's loopback addresses
        internal Func<int> WebPort { get; init; } = WebInterfaceProbe.FreeLoopbackPort;
        // everything the process wrote to standard output and standard error so far (Run: the console's recorder); the web-secrets
        // line looks in it. Tests: their two writers
        internal Func<string> Written { get; init; } = () => string.Empty;
        // Pushover.yaml's editor's check (tests: one that names a problem); production: PushoverEditorProblem
        internal Func<SettingsView, SettingsViewModel, string?> PushoverEditor { get; init; } = PushoverEditorProblem;
        // OpenClaw.yaml's, as Pushover's (v0.7.2, D213)
        internal Func<SettingsView, SettingsViewModel, string?> OpenClawEditor { get; init; } = OpenClawEditorProblem;
        // Webhook.yaml's likewise (v0.7.2, D214)
        internal Func<SettingsView, SettingsViewModel, string?> WebhookEditor { get; init; } = WebhookEditorProblem;

        public static bool IsRequest(string[]? Args)
        {
            return Args != null && Args.Length == 1 && Args[0] == Argument;
        }

        // Production: the process exits with code 2 on timeout, even if the UI thread is blocked.
        public SmokeTest(TextWriter Out, TextWriter Err)
            : this(Out, Err, DefaultTimeout, Code => Environment.Exit(Code), Window => Window.TryGetPlatformHandle(), WaitForRenderedFrame)
        {
        }

        // Tests replace the timeout, the abort, the native handle and the rendered-frame signal.
        public SmokeTest(TextWriter Out, TextWriter Err, TimeSpan Timeout, Action<int> Abort,
            Func<TopLevel, IPlatformHandle?> Handle, Action<TopLevel, Action> OnRenderedFrame)
        {
            _Out = Out;
            _Err = Err;
            _Timeout = Timeout;
            _Abort = Abort;
            _Handle = Handle;
            _OnRenderedFrame = OnRenderedFrame;
        }

        public string? Failure => _Failure;

        // Runs the GUI exactly as Program.Main does, with the smoke test attached to the main window.
        public static int Run(AppBuilder Builder, string[] Args)
        {
            // v0.7.0's PR E: what the process writes is recorded (and written on as before), for web-secrets at the end
            SmokeConsole Recorded = SmokeConsole.Install();
            var Smoke = new SmokeTest(Console.Out, Console.Error) { Written = Recorded.Text };
            Smoke.Line("startup", RuntimeInfo.Describe(typeof(SmokeTest).Assembly).Split('\n')[0].Trim());
            AppDomain.CurrentDomain.UnhandledException += (_, e) => Smoke.Fail("unhandled exception: " + e.ExceptionObject);
            int LifetimeExitCode = Builder.StartWithClassicDesktopLifetime(Args, Lifetime =>
            {
                Lifetime.Startup += (_, _) =>
                {
                    if (Lifetime.MainWindow is MainWindow Window)
                    {
                        Smoke.Attach(Window);
                    }
                    else
                    {
                        Smoke.Fail("the application created no main window");
                    }
                };
            });
            // v0.7.0's PR E: the application's end stops the web interface first, as Program.Run does (the probe stopped it already)
            (Application.Current as App)?.StopWebInterface(Console.Error);
            (Application.Current as App)?.WaitForPendingPreparation();
            (Application.Current as App)?.WaitForPendingSearch(App.SearchShutdownWait);
            // the smoke test never starts a refresh (V011-1): nothing is pending, nothing is reported
            App.ReportRefreshAfterClose((Application.Current as App)?.WaitForPendingRefresh(), Console.Error);
            return Smoke.Finish(LifetimeExitCode);
        }

        // On the UI thread, before or after the window is shown.
        public void Attach(MainWindow Window)
        {
            _Ui = Dispatcher.UIThread;
            _Window = Window;
            _ViewModel = Window.DataContext as MainWindowViewModel;
            if (_ViewModel == null)
            {
                Fail("the main window has no MainWindowViewModel");
                return;
            }
            _Ui.UnhandledException += (_, e) => Fail("unhandled UI exception: " + e.Exception);
            _ViewModel.PropertyChanged += ViewModel_PropertyChanged;
            Window.Opened += (_, _) => OnOpened();
            Window.Closing += Window_Closing;
            Window.Closed += (_, _) => _Closed = true;
            _Timer = new Timer(_ => OnTimeout(), null, _Timeout, System.Threading.Timeout.InfiniteTimeSpan);
            if (Window.IsVisible)
            {
                OnOpened();
            }
        }

        private void OnOpened()
        {
            if (_Opened || _Finished || _Window == null)
            {
                return;
            }
            _Opened = true;
            Line("window-opened", "yes");
            IPlatformHandle? Handle = _Handle(_Window);
            if (Handle == null || Handle.Handle == IntPtr.Zero)
            {
                Fail("the main window has no native platform handle");
                return;
            }
            Line("native-handle", (Handle.HandleDescriptor ?? "handle") + ":0x" + Handle.Handle.ToString("x"));
            _Waiting = "the startup to prepare the campground data";
            CheckState();
        }

        private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(MainWindowViewModel.State))
            {
                CheckState();
            }
        }

        private void CheckState()
        {
            if (!_Opened || _Ready || _Finished || _ViewModel == null || _Window == null)
            {
                return;
            }
            if (_ViewModel.IsFailed)
            {
                Fail("startup failed: " + _ViewModel.ErrorMessage);
                return;
            }
            if (!_ViewModel.IsReady || _ViewModel.ReactiveViewModel == null)
            {
                return;
            }
            _Ready = true;
            Line("ready", "yes");
            Line("config-path", _ViewModel.ConfigPath);
            _Waiting = "a rendered frame";
            _OnRenderedFrame(_Window, OnRenderedFrame);
        }

        // After a rendered frame the ready window has been laid out, so its selectors show the data.
        private void OnRenderedFrame()
        {
            if (_Finished || _Window == null || _ViewModel?.ReactiveViewModel == null || _CloseRequested || _Failure != null)
            {
                return;
            }
            Line("rendered-frame", "yes");
            // D50: the top-level tabs with Searches shown at the start, and the Settings and Campgrounds tabs' own rows (the line's
            // key "campsites" and the control's name keep the tab's label before D55); since v0.4.0's phase 5 the Monitoring tab's
            // own row, and Monitoring > Guided setup shown at the start instead when the window led there (nothing of the guided
            // setup saved: a clean data folder)
            TabControl? Tabs = _Window.FindControl<TabControl>("MainTabControl");
            TabControl? MonitoringRow = _Window.FindControl<TabControl>("MonitoringTabControl");
            TabControl? SettingsRow = _Window.FindControl<TabControl>("SettingsTabControl");
            TabControl? CampsitesRow = _Window.FindControl<TabControl>("CampsitesTabControl");
            if (Tabs == null || MonitoringRow == null || SettingsRow == null || CampsitesRow == null)
            {
                Fail("the main window has no tabs");
                return;
            }
            string Start = Header(Tabs.SelectedItem) + (Tabs.SelectedIndex == MainWindow.MonitoringTabIndex ? "/" + Header(MonitoringRow.SelectedItem) : string.Empty);
            string Navigation = "start=" + Start + " tabs=" + Headers(Tabs) + " monitoring=" + Headers(MonitoringRow) + " settings=" + Headers(SettingsRow)
                + " campsites=" + Headers(CampsitesRow);
            Line("navigation", Navigation);
            if (Navigation != ExpectedNavigation(_ViewModel.GuidedSetupLed))
            {
                Fail("the tabs are not the expected ones: " + Navigation);
                return;
            }
            // the campground lookup: Campgrounds > By Park, its views created, bound and laid out now
            _Waiting = "the Campgrounds tab";
            Tabs.SelectedIndex = MainWindow.CampsitesTabIndex;
            CampsitesRow.SelectedIndex = MainWindow.ByParkTabIndex;
            _Window.UpdateLayout();
            int Parks = _Window.FindControl<ComboBox>("ParkComboBox")?.ItemCount ?? 0;
            int States = _ViewModel.ReactiveViewModel.StateList.Count;
            Line("parks", Parks.ToString(CultureInfo.InvariantCulture));
            Line("states", States.ToString(CultureInfo.InvariantCulture));
            if (Parks <= 0 || States <= 0)
            {
                Fail("the campground data is empty (parks " + Parks + ", states " + States + ")");
                return;
            }
            Line("window-size", _Window.ClientSize.Width.ToString("0", CultureInfo.InvariantCulture) + "x"
                + _Window.ClientSize.Height.ToString("0", CultureInfo.InvariantCulture));
            Line("render-scaling", _Window.RenderScaling.ToString("0.###", CultureInfo.InvariantCulture));
            Line("theme", Application.Current?.ActualThemeVariant?.ToString() ?? "unknown");
            // D50: the theme preference's store and the three themes on this platform, in a temporary folder (ThemeProbe)
            (bool ThemePassed, string Theme) = ThemeProbe.Run(Application.Current);
            Line("theme-probe", Theme);
            if (!ThemePassed)
            {
                Fail("the theme probe failed: " + Theme);
                return;
            }
            // CM5: the settings editor's writer on this platform, in a temporary folder (SettingsProbe), then the Settings
            // tab with the real settings folder: its views and bindings initialize and both files open for editing
            (bool ProbePassed, string Probe) = SettingsProbe.Run();
            Line("settings-probe", Probe);
            if (!ProbePassed)
            {
                Fail("the settings editor probe failed: " + Probe);
                return;
            }
            // Settings > Campertron: the tab's views are created, bound and laid out now (the frame above already proved
            // rendering)
            _Waiting = "the Settings tab";
            Tabs.SelectedIndex = MainWindow.SettingsTabIndex;
            SettingsRow.SelectedIndex = MainWindow.CampertronSettingsTabIndex;
            _Window.UpdateLayout();
            OnSettingsShown();
        }

        private void OnSettingsShown()
        {
            if (_Finished || _Window == null || _ViewModel == null || _CloseRequested || _Failure != null)
            {
                return;
            }
            SettingsViewModel? Settings = _ViewModel.Settings;
            SettingsView? SettingsContent = _Window.FindControl<SettingsView>("SettingsContent");
            bool Shown = SettingsContent is { IsEffectivelyVisible: true };
            if (!Shown || Settings == null)
            {
                Line("settings-tab", "no");
                Fail("the Settings tab was not shown");
                return;
            }
            // D69: Ntfy.yaml's editor too; on a clean start Ntfy.yaml does not exist, so the editor is a new file (nothing written).
            // v0.3.0's PR 5: Web.yaml's editor too, likewise a new file on a clean start
            Line("settings-tab", "yes general=" + (Settings.General.IsEditable ? "editable" : "not-editable")
                + " email=" + (Settings.Email.IsEditable ? "editable" : "not-editable")
                + " ntfy=" + (Settings.Ntfy.IsNew ? "new" : Settings.Ntfy.IsEditable ? "editable" : "not-editable")
                + " web=" + (Settings.Web.IsNew ? "new" : Settings.Web.IsEditable ? "editable" : "not-editable"));
            // v0.7.1's readiness corrections: Pushover.yaml's editor (D204) initialized beside them. No word of its own on the line,
            // which the release policy checks as it is: an editor that did not initialize fails the smoke test instead
            string? PushoverProblem = PushoverEditor(SettingsContent!, Settings);
            if (PushoverProblem != null)
            {
                Fail("the Pushover.yaml editor did not initialize: " + PushoverProblem);
                return;
            }
            string? OpenClawProblem = OpenClawEditor(SettingsContent!, Settings);
            if (OpenClawProblem != null)
            {
                Fail("the OpenClaw.yaml editor did not initialize: " + OpenClawProblem);
                return;
            }
            string? WebhookProblem = WebhookEditor(SettingsContent!, Settings);
            if (WebhookProblem != null)
            {
                Fail("the Webhook.yaml editor did not initialize: " + WebhookProblem);
                return;
            }
            // D50: Settings > System with the theme the application started with (on a new computer: System, no file)
            _Waiting = "the System settings tab";
            TabControl? SettingsRow = _Window.FindControl<TabControl>("SettingsTabControl");
            SystemSettingsViewModel SystemTab = _ViewModel.SystemSettings;
            if (SettingsRow == null)
            {
                Line("system-tab", "no");
                Fail("the System settings tab was not shown");
                return;
            }
            SettingsRow.SelectedIndex = MainWindow.SystemSettingsTabIndex;
            _Window.UpdateLayout();
            SystemSettingsView? SystemView = _Window.FindControl<SystemSettingsView>("SystemSettingsContent");
            string[] Choices = { "SystemThemeButton", "LightThemeButton", "DarkThemeButton" };
            RadioButton?[] Buttons = Choices.Select(Name => SystemView?.FindControl<RadioButton>(Name)).ToArray();
            if (SystemView is not { IsEffectivelyVisible: true } || !ReferenceEquals(SystemView.DataContext, SystemTab) || Buttons.Any(b => b == null)
                || Buttons.Count(b => b!.IsChecked == true) != 1 || Buttons[(int)SystemTab.Theme]!.IsChecked != true)
            {
                Line("system-tab", "no");
                Fail("the System settings tab was not shown with the theme choices");
                return;
            }
            // V011-2 (D60): below the theme, the current configuration with the console's eight View Config items, the
            // startup's settings folder and its two actions bound. Neither action is pressed (no clipboard, no file manager),
            // and a status would mean one ran.
            CurrentConfigurationViewModel? Configuration = SystemTab.Configuration;
            CurrentConfigurationView? Card = SystemView.FindControl<CurrentConfigurationView>("CurrentConfigurationContent");
            Button? CopyButton = Card?.FindControl<Button>("CopyConfigurationButton");
            Button? FolderButton = Card?.FindControl<Button>("OpenConfigFolderButton");
            if (Configuration == null || Card is not { IsEffectivelyVisible: true } || !ReferenceEquals(Card.DataContext, Configuration)
                || !Configuration.Items.Select(i => i.Label).SequenceEqual(CurrentConfiguration.Labels)
                || (Card.FindControl<ItemsControl>("ConfigurationItems")?.ItemCount ?? 0) != CurrentConfiguration.Labels.Count)
            {
                Line("system-tab", "no");
                Fail("the System settings tab was not shown with the current configuration");
                return;
            }
            // V011-1 (D61): below it, the campground data with the last refresh and Refresh campground data… bound, its
            // confirmation built but hidden with Start refresh and Back bound, and no refresh started. Nothing is pressed.
            CampgroundDataViewModel? Data = SystemTab.CampgroundData;
            CampgroundDataView? DataCard = SystemView.FindControl<CampgroundDataView>("CampgroundDataContent");
            SelectableTextBlock? LastRefreshed = DataCard?.FindControl<SelectableTextBlock>("LastRefreshedValue");
            Border? Confirmation = DataCard?.FindControl<Border>("RefreshConfirmation");
            Button? StartRefresh = DataCard?.FindControl<Button>("StartRefreshButton");
            Button? Back = DataCard?.FindControl<Button>("RefreshBackButton");
            if (Data == null || DataCard is not { IsEffectivelyVisible: true } || !ReferenceEquals(DataCard.DataContext, Data))
            {
                Line("system-tab", "no");
                Fail("the System settings tab was not shown with the campground data");
                return;
            }
            bool ConfirmationReady = Confirmation != null && !Confirmation.IsVisible && StartRefresh != null && ReferenceEquals(StartRefresh.Command, Data.StartCommand)
                && Back != null && ReferenceEquals(Back.Command, Data.BackCommand);
            bool RefreshIdle = !Data.IsRunning && !Data.IsConfirming && Data.CurrentRefreshId == 0 && Data.LastResult == null && !Data.HasStatus;
            Line("system-tab", "yes choices=" + string.Join(",", Buttons.Select(b => b!.Content as string)) + " selected=" + SystemTab.Theme
                + " preference=" + SystemTab.StartSource.ToString().ToLowerInvariant()
                + " configuration=" + Configuration.Items.Count.ToString(CultureInfo.InvariantCulture)
                + " paths=" + (Configuration.ConfigPath == _ViewModel.ConfigPath && Configuration.Items[1].Value == _ViewModel.ConfigPath ? "startup" : "other")
                + " copy=" + Bound(CopyButton, Configuration.CopyCommand) + " open-folder=" + Bound(FolderButton, Configuration.OpenFolderCommand)
                + " actions=" + (Configuration.HasStatus ? "ran" : "idle")
                + " campground-data=shown"
                + " last-refreshed=" + (LastRefreshed is { IsEffectivelyVisible: true } && !string.IsNullOrWhiteSpace(LastRefreshed.Text) && LastRefreshed.Text == Data.LastRefreshedText ? "shown" : "missing")
                + " refresh=" + Bound(DataCard.FindControl<Button>("RefreshDatabaseButton"), Data.RefreshCommand)
                + " confirmation=" + (ConfirmationReady ? "ready" : "missing")
                + " refresh-state=" + (RefreshIdle ? "idle" : "started")
                // D62: the automatic restart's launcher, resolved from this process's own executable (nothing is started, no
                // handoff is written) with the window's capture bound
                + " restart=" + (_ViewModel.RestartHooks.Capture == null ? "unbound" : RestartTargets.Current()?.Kind ?? "unavailable"));
            // CM6: the search editor's writer, Save As and campground lookup on this platform, in a temporary folder
            // (SearchProbe), then the Searches tab with the real settings folder (read only) and the campground data
            (bool SearchPassed, string Search) = SearchProbe.Run(_ViewModel.ConfigPath);
            Line("search-probe", Search);
            if (!SearchPassed)
            {
                Fail("the search editor probe failed: " + Search);
                return;
            }
            TabControl? Tabs = _Window.FindControl<TabControl>("MainTabControl");
            SearchesViewModel? Searches = _ViewModel.Searches;
            if (Tabs == null || Searches == null)
            {
                Line("searches-tab", "no");
                Fail("the Searches tab was not shown");
                return;
            }
            _Waiting = "the Searches tab";
            Tabs.SelectedIndex = MainWindow.SearchesTabIndex;
            _Window.UpdateLayout();
            bool SearchesShown = _Window.FindControl<SearchesView>("SearchesContent") is { IsEffectivelyVisible: true };
            if (!SearchesShown || !Searches.IsLoaded || Searches.Catalog.LoadError != null || Searches.Catalog.Entries.Count == 0)
            {
                Line("searches-tab", "no");
                Fail("the Searches tab was not shown with the campground data");
                return;
            }
            Line("searches-tab", "yes files=" + Searches.Files.Count.ToString(CultureInfo.InvariantCulture)
                + " campgrounds=" + Searches.Catalog.Entries.Count.ToString(CultureInfo.InvariantCulture));
            // D51: a campground's filter values from the installed data, read on a worker thread by the selectors' source,
            // Campertron's attribute index built by the start, and a selector checking a value (FilterProbe)
            _Waiting = "the filter probe";
            OnFilterProbe(Searches.Catalog.Entries.Select(E => E.FacilityID).ToList());
        }

        private async void OnFilterProbe(System.Collections.Generic.List<string> CampgroundIds)
        {
            if (_Finished || _Window == null || _ViewModel == null || _CloseRequested || _Failure != null)
            {
                return;
            }
            (bool FilterPassed, string Filter) = await FilterProbe.RunAsync(_ViewModel.ConfigPath, CampgroundIds);
            if (_Finished || _CloseRequested || _Failure != null)
            {
                return;
            }
            Line("filter-probe", Filter);
            if (!FilterPassed)
            {
                Fail("the filter selector probe failed: " + Filter);
                return;
            }
            // GS2: the Results tab with the startup's folders, then runs of GS1's search service through the tab's view model
            // and view in a temporary folder, with a fixture transport (RunProbe): never recreation.gov
            _Waiting = "the Results tab";
            OnResultsShown();
        }

        private async void OnResultsShown()
        {
            if (_Finished || _Window == null || _ViewModel == null || _CloseRequested || _Failure != null)
            {
                return;
            }
            (bool RunPassed, string Tab, string Run) = await RunProbe.RunAsync(_Window, _ViewModel);
            if (_Finished || _CloseRequested || _Failure != null)
            {
                return;
            }
            Line("results-tab", Tab);
            Line("run-probe", Run);
            if (!RunPassed)
            {
                Fail("the Results tab probe failed: " + Run);
                return;
            }
            // v0.4.0's phase 4 (D118): the Monitoring tab, its view created, bound and laid out, and the application's
            // monitoring never started by the start (D115); Start is never pressed
            _Waiting = "the Monitoring tab";
            (bool MonitoringShown, string Monitoring) = MonitoringTab();
            Line("monitoring-tab", Monitoring);
            if (!MonitoringShown)
            {
                Fail("the Monitoring tab was not shown as expected: " + Monitoring);
                return;
            }
            // v0.4.0's phase 5: Monitoring > Guided setup, its view bound to the window's guided setup at the step the saved files
            // say; Continue is never pressed (nothing is chosen, saved or started)
            _Waiting = "the guided setup";
            (bool GuidedShown, string Guided) = GuidedSetupTab();
            Line("guided-setup", Guided);
            if (!GuidedShown)
            {
                Fail("the guided setup was not shown as expected: " + Guided);
                return;
            }
            // v0.7.0's PR E (D199): the web interface the application hosts, started and stopped by the card (WebInterfaceProbe)
            _Waiting = "the web interface";
            OnWebInterface();
        }

        private async void OnWebInterface()
        {
            if (_Finished || _Window == null || _ViewModel == null || _CloseRequested || _Failure != null)
            {
                return;
            }
            var Probe = new WebInterfaceProbe(_Window, _ViewModel, WebPort, Waiting => _Waiting = Waiting);
            _WebProbe = Probe;
            string? Failure = await Probe.RunAsync();
            if (_Finished || _CloseRequested || _Failure != null)
            {
                return;
            }
            foreach ((string Key, string Value) in Probe.Lines)
            {
                Line(Key, Value);
            }
            if (Failure != null)
            {
                Fail("the web interface probe failed: " + Failure);
                return;
            }
            _Waiting = "the window to close";
            _CloseRequested = true;
            Line("close-requested", "yes");
            _Window.Close();
        }

        // the tabs the window must have (D50; Monitoring since v0.4.0's phase 4, its own row since phase 5), as the navigation line
        // reports them: Searches shown at the start, or Monitoring > Guided setup when the window led there
        internal const string ExpectedTabs = "tabs=Searches,Results,Monitoring,Settings,Campgrounds monitoring=Status,Guided setup settings=Campertron,System campsites=By Park,By City,By State";
        internal static string ExpectedNavigation(bool Led) => "start=" + (Led ? "Monitoring/Guided setup" : "Searches") + " " + ExpectedTabs;

        // The Monitoring tab shown: its view bound to the application's monitoring, which no start of the GUI starts (its
        // state and its first generation), Start available and Stop and Restart shown, bound and unavailable
        private (bool Passed, string Line) MonitoringTab()
        {
            TabControl? Tabs = _Window?.FindControl<TabControl>("MainTabControl");
            TabControl? MonitoringRow = _Window?.FindControl<TabControl>("MonitoringTabControl");
            if (_Window == null || _ViewModel?.MonitoringTab == null || _ViewModel.Monitoring == null || Tabs == null || MonitoringRow == null)
            {
                return (false, "no");
            }
            MonitoringRow.SelectedIndex = MainWindow.MonitoringStatusTabIndex;
            Tabs.SelectedIndex = MainWindow.MonitoringTabIndex;
            _Window.UpdateLayout();
            MonitoringView? View = _Window.FindControl<MonitoringView>("MonitoringContent");
            MonitoringViewModel Tab = _ViewModel.MonitoringTab;
            CampertronLibrary.function.Forms.MonitoringControlView State = _ViewModel.Monitoring.Controller.View();
            if (View == null || !View.IsEffectivelyVisible || !ReferenceEquals(View.DataContext, Tab))
            {
                return (false, "no");
            }
            string Text = "yes state=" + (State.Phase == CampertronLibrary.function.Forms.MonitoringControlPhase.Idle && !State.IsActive ? "idle" : "active")
                + " generation=" + State.Generation.ToString(CultureInfo.InvariantCulture)
                + " start=" + Bound(View.FindControl<Button>("StartMonitoringButton"), Tab.StartCommand)
                + " stop=" + Unavailable(View.FindControl<Button>("StopMonitoringButton"), Tab.StopCommand)
                + " restart=" + Unavailable(View.FindControl<Button>("RestartMonitoringButton"), Tab.RestartCommand)
                + " timer=" + (Tab.TimerRunning ? "on" : "off");
            // the Results tab again, as the run probe left the window (the close follows)
            Tabs.SelectedIndex = MainWindow.ResultsTabIndex;
            _Window.UpdateLayout();
            return (Text == "yes state=idle generation=0 start=bound stop=unavailable restart=unavailable timer=on", Text);
        }

        // Monitoring > Guided setup shown (v0.4.0's phase 5): its view bound to the window's guided setup, whether the window led
        // there at the start, the step it shows and the saved files' state; on its first step, both methods offered and Continue
        // bound (never pressed). Its step and state are the data folder's; a clean folder (the release workflow's) is led there
        // and shows step 1 of an unconfigured setup
        private (bool Passed, string Line) GuidedSetupTab()
        {
            TabControl? Tabs = _Window?.FindControl<TabControl>("MainTabControl");
            TabControl? MonitoringRow = _Window?.FindControl<TabControl>("MonitoringTabControl");
            if (_Window == null || _ViewModel?.GuidedSetup == null || Tabs == null || MonitoringRow == null)
            {
                return (false, "no");
            }
            MonitoringRow.SelectedIndex = MainWindow.GuidedSetupTabIndex;
            Tabs.SelectedIndex = MainWindow.MonitoringTabIndex;
            _Window.UpdateLayout();
            GuidedSetupView? View = _Window.FindControl<GuidedSetupView>("GuidedSetupContent");
            GuidedSetupViewModel Guided = _ViewModel.GuidedSetup;
            if (View == null || !View.IsEffectivelyVisible || !ReferenceEquals(View.DataContext, Guided) || !Guided.IsShown)
            {
                return (false, "no");
            }
            string Step = Guided.Step switch
            {
                CampertronLibrary.function.Forms.GuidedSetupStep.Method => "method",
                CampertronLibrary.function.Forms.GuidedSetupStep.Notifications => "notifications",
                CampertronLibrary.function.Forms.GuidedSetupStep.Search => "search",
                CampertronLibrary.function.Forms.GuidedSetupStep.TurnOn => "turn-on",
                _ => "done",
            };
            string Text = "yes led=" + (_ViewModel.GuidedSetupLed ? "yes" : "no") + " step=" + Step + " state=" + Guided.Status.Overall.ToString().ToLowerInvariant();
            bool Passed = true;
            if (Guided.Step == CampertronLibrary.function.Forms.GuidedSetupStep.Method)
            {
                bool Methods = View.FindControl<RadioButton>("GuidedEmailChoice") is { IsEffectivelyVisible: true } && View.FindControl<RadioButton>("GuidedNtfyChoice") is { IsEffectivelyVisible: true };
                string Continue = Bound(View.FindControl<Button>("GuidedContinueButton"), Guided.ContinueCommand);
                Text += " methods=" + (Methods ? "email,ntfy" : "missing") + " continue=" + Continue;
                Passed = Methods && Continue == "bound";
            }
            // the window led there exactly when nothing of the guided setup is saved, and then shows its first step
            Passed = Passed && _ViewModel.GuidedSetupLed == Guided.IsUnconfigured
                && (!_ViewModel.GuidedSetupLed || Guided.Step == CampertronLibrary.function.Forms.GuidedSetupStep.Method);
            Tabs.SelectedIndex = MainWindow.ResultsTabIndex;
            _Window.UpdateLayout();
            return (Passed, Text);
        }

        // a button shown and bound to the command it should run, which can't be run now
        private static string Unavailable(Button? Button, System.Windows.Input.ICommand Command)
        {
            return Button is { IsEffectivelyVisible: true, IsEffectivelyEnabled: false } && ReferenceEquals(Button.Command, Command) ? "unavailable" : "unbound";
        }

        // a button shown, enabled and bound to the command it should run
        private static string Bound(Button? Button, System.Windows.Input.ICommand Command)
        {
            return Button is { IsEffectivelyVisible: true, IsEffectivelyEnabled: true } && ReferenceEquals(Button.Command, Command) ? "bound" : "unbound";
        }

        private static string Header(object? Item)
        {
            return (Item as TabItem)?.Header as string ?? "none";
        }

        private static string Headers(TabControl Row)
        {
            return string.Join(",", Row.Items.Select(Header));
        }

        private void Window_Closing(object? sender, WindowClosingEventArgs e)
        {
            if (_Finished)
            {
                return;
            }
            if (!_CloseRequested)
            {
                Fail("the window was closed before the smoke test finished (" + Classify(e) + ")");
                return;
            }
            Line("closing", Classify(e));
            if (!e.IsProgrammatic)
            {
                Fail("the window closed for another reason than the smoke test's request");
            }
        }

        private static string Classify(WindowClosingEventArgs e)
        {
            return "programmatic=" + (e.IsProgrammatic ? "yes" : "no") + " reason=" + e.CloseReason;
        }

        // After the application lifetime has ended (in tests: after the window closed). Returns the exit code.
        public int Finish(int LifetimeExitCode)
        {
            lock (_Lock)
            {
                if (_Finished)
                {
                    return _Failure == null ? PassExitCode : TimeoutExitCode;
                }
                _Finished = true;
            }
            _Timer?.Dispose();
            if (_Failure == null)
            {
                if (!_CloseRequested || !_Closed)
                {
                    _Failure = "the application ended before the smoke test finished, while waiting for " + _Waiting;
                }
                else if (LifetimeExitCode != 0)
                {
                    _Failure = "the application lifetime returned exit code " + LifetimeExitCode;
                }
                else if (_ViewModel != null && !_ViewModel.PendingPreparation.IsCompleted)
                {
                    _Failure = "the startup preparation was still running after the window closed";
                }
                else if (_ViewModel?.WebHost is { IsOn: true })
                {
                    _Failure = "the web interface was still on after the application ended";
                }
                else if (_WebProbe == null)
                {
                    _Failure = "the web interface was never started";
                }
            }
            // v0.7.0's PR E (D199): the process's output (both streams) holds no setup code, key value or path of the web UI's secrets
            if (_Failure == null && _WebProbe != null)
            {
                (bool Clean, string Secrets) = _WebProbe.Secrets(Written());
                Line("web-secrets", Secrets);
                if (!Clean)
                {
                    _Failure = "the output holds a secret of the web interface, or it could not be checked (" + Secrets + ")";
                }
            }
            if (_Failure != null)
            {
                Explain(_Failure);
                Line("result", "fail");
                return FailExitCode;
            }
            Line("shutdown", "clean exit-code=" + LifetimeExitCode.ToString(CultureInfo.InvariantCulture));
            Line("result", "pass");
            return PassExitCode;
        }

        // Pushover.yaml's editor in the Settings tab (D204), whichever file is chosen there: its view bound to its form, each of the
        // two credentials' views bound to its own part of it with its masked box, empty (a saved credential is never put into a
        // box, so the box is empty on every computer), and Pushover.yaml not written by showing it. Nothing is read from a
        // credential's file or variable and nothing is sent; null when it initialized, else what did not
        internal static string? PushoverEditorProblem(SettingsView Content, SettingsViewModel Settings) =>
            ProviderEditorProblem(Content.FindControl<PushoverSettingsView>("PushoverEditor"), Settings.Pushover, ("AppTokenEditor", Settings.Pushover.AppToken), ("UserKeyEditor", Settings.Pushover.UserKey));

        // OpenClaw.yaml's editor with its hook token's view, by the same checks (v0.7.2, D213)
        internal static string? OpenClawEditorProblem(SettingsView Content, SettingsViewModel Settings) =>
            ProviderEditorProblem(Content.FindControl<OpenClawSettingsView>("OpenClawEditor"), Settings.OpenClaw, ("HookTokenEditor", Settings.OpenClaw.HookToken));

        // Webhook.yaml's editor with its token's view, likewise (v0.7.2, D214)
        internal static string? WebhookEditorProblem(SettingsView Content, SettingsViewModel Settings) =>
            ProviderEditorProblem(Content.FindControl<WebhookSettingsView>("WebhookEditor"), Settings.Webhook, ("WebhookTokenEditor", Settings.Webhook.Token));

        private static string? ProviderEditorProblem(UserControl? Editor, SettingsFileViewModel Form, params (string Name, CredentialSettings Credential)[] Secrets)
        {
            if (Editor == null || !ReferenceEquals(Editor.DataContext, Form))
            {
                return "its view is not bound to its form";
            }
            foreach ((string Name, CredentialSettings Credential) in Secrets)
            {
                CredentialView? View = Editor.FindControl<CredentialView>(Name);
                SecretTextBox? Box = View?.FindControl<SecretTextBox>("CredentialBox");
                if (View == null || !ReferenceEquals(View.DataContext, Credential) || Box == null)
                {
                    return "the " + Credential.Noun + "'s view is not bound to its form";
                }
                if (Box.PasswordChar == default || !string.IsNullOrEmpty(Box.Text))
                {
                    return "the " + Credential.Noun + "'s box is not masked and empty";
                }
            }
            if (Form.IsNew && File.Exists(Form.FilePath))
            {
                return "showing it wrote " + Form.FileName;
            }
            return null;
        }

        // Records the first failure and closes the window so the lifetime ends; Finish reports it. Any thread (an unhandled
        // exception can be reported from a worker): the close goes to the dispatcher Attach captured; before Attach there is
        // no window to close
        public void Fail(string Reason)
        {
            lock (_Lock)
            {
                if (_Finished || _Failure != null)
                {
                    return;
                }
                _Failure = Reason;
            }
            _Ui?.Post(() =>
            {
                if (_Window != null && !_Closed)
                {
                    _Window.Close();
                }
            });
        }

        private void OnTimeout()
        {
            lock (_Lock)
            {
                if (_Finished)
                {
                    return;
                }
                _Finished = true;
                _Failure ??= "timed out after " + _Timeout.TotalSeconds.ToString("0.###", CultureInfo.InvariantCulture)
                    + " s waiting for " + _Waiting;
            }
            Explain(_Failure);
            Line("result", "fail");
            _Out.Flush();
            _Err.Flush();
            _Abort(TimeoutExitCode);
        }

        private void Explain(string Failure)
        {
            lock (_Out)
            {
                _Err.WriteLine("CampertronGUI smoke test failed: " + Failure);
                _Err.Flush();
            }
        }

        private void Line(string Key, string Value)
        {
            string Clean = string.Join(" ", (Value ?? string.Empty).Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)).Trim();
            lock (_Out)
            {
                _Out.WriteLine("SMOKE " + Key + "=" + Clean);
                _Out.Flush();
            }
        }

        // Avalonia calls an animation-frame callback when it renders the next frame; the second callback comes after
        // the first frame was rendered and presented.
        public static void WaitForRenderedFrame(TopLevel Window, Action Rendered)
        {
            Window.RequestAnimationFrame(_ => Window.RequestAnimationFrame(_ => Rendered()));
        }
    }

    // The smoke test's console (v0.7.0's PR E, D199): standard output and standard error written on as before, and what is written also
    // kept in memory, so that the web-secrets line can search the process's own output once at its end. Nothing of it is written elsewhere
    internal sealed class SmokeConsole
    {
        private readonly System.Text.StringBuilder _Text = new System.Text.StringBuilder();
        private readonly object _Lock = new object();

        internal static SmokeConsole Install()
        {
            var Recorded = new SmokeConsole();
            Console.SetOut(new Recorder(Console.Out, Recorded));
            Console.SetError(new Recorder(Console.Error, Recorded));
            return Recorded;
        }

        internal string Text()
        {
            lock (_Lock)
            {
                return _Text.ToString();
            }
        }

        private void Add(string? Value)
        {
            lock (_Lock)
            {
                _Text.Append(Value);
            }
        }

        private sealed class Recorder : TextWriter
        {
            private readonly TextWriter _Inner;
            private readonly SmokeConsole _Into;

            internal Recorder(TextWriter Inner, SmokeConsole Into)
            {
                _Inner = Inner;
                _Into = Into;
            }

            public override System.Text.Encoding Encoding => _Inner.Encoding;

            public override void Write(char Value)
            {
                _Inner.Write(Value);
                _Into.Add(Value.ToString());
            }

            public override void Write(string? Value)
            {
                _Inner.Write(Value);
                _Into.Add(Value);
            }

            public override void Write(char[] Buffer, int Index, int Count)
            {
                _Inner.Write(Buffer, Index, Count);
                _Into.Add(new string(Buffer, Index, Count));
            }

            public override void Flush() => _Inner.Flush();
        }
    }
}
