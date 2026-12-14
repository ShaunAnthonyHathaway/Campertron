using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Campertron.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Campertron.Views
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            // Size, minimum size and startup position are set in MainWindow.axaml.
            //CanResize = false;
            AddHandler(KeyDownEvent, RememberFocusBeforeTab, RoutingStrategies.Tunnel);
            AddHandler(KeyDownEvent, WrapTabAtContentEdge, RoutingStrategies.Bubble, handledEventsToo: true);
            // CM5: the settings editors look at their files when Settings > Campertron is shown or the window is activated
            // (another program may have changed them meanwhile), and the revealed password is masked again when the user
            // leaves that tab or the window. CM6 and GS2: the Searches and Results tabs look at the search files when they
            // are shown. D50: either level of tabs can show or hide them.
            MainTabControl.PropertyChanged += Tabs_PropertyChanged;
            SettingsTabControl.PropertyChanged += Tabs_PropertyChanged;
            // v0.4.0's phase 5: the Monitoring tab's own row, Status and Guided setup
            MonitoringTabControl.PropertyChanged += Tabs_PropertyChanged;
            Activated += (_, _) =>
            {
                SettingsShown()?.CheckForExternalChanges();
                // CM6: the search files too, when the Searches tab is shown
                if (MainTabControl.SelectedIndex == SearchesTabIndex)
                {
                    Searches()?.CheckForExternalChanges();
                }
                // GS2: and when the Results tab is shown (not while a search runs: its choice is fixed)
                if (MainTabControl.SelectedIndex == ResultsTabIndex)
                {
                    Results()?.CheckForExternalChanges();
                }
                // V011-2: Settings > System's current configuration reads again (another program may have changed
                // General.yaml or the search files meanwhile); V011-1: so does the campground data's last refresh
                SystemShown()?.Configuration?.Refresh();
                SystemShown()?.CampgroundData?.Show();
                // v0.4.0's phase 5: the guided setup reads the saved files again while it is shown
                GuidedSetupShown()?.Activated();
            };
            Deactivated += (_, _) => Settings()?.HideSecrets();
            // v0.4.0's phase 4: Escape in the close confirmation is Keep Campertron open
            CloseConfirmation.AddHandler(KeyDownEvent, CloseConfirmationKeyDown, RoutingStrategies.Tunnel);
            BeamCloseConfirmation.AddHandler(KeyDownEvent, BeamCloseConfirmationKeyDown, RoutingStrategies.Tunnel);
            // v0.7.0's PR C: and in the web interface's, Keep Campertron open too
            WebCloseConfirmation.AddHandler(KeyDownEvent, WebCloseConfirmationKeyDown, RoutingStrategies.Tunnel);
            // D62: the window's normal bounds, kept in memory only, for an automatic restart after a refresh (Avalonia reports
            // no restore bounds of a maximized window); nothing is stored or reused by an ordinary start
            PositionChanged += (_, _) => RememberNormalBoundsSoon();
            Resized += (_, _) => RememberNormalBoundsSoon();
        }

        // ---- the automatic restart after a refresh (decision D62, business-rules-gui.md §26) ----

        private PixelPoint? _NormalPosition;
        private Size? _NormalSize;
        private PlacementResult? _PendingPlacement;

        // the placement a restarted process applied (tests)
        internal PlacementResult? AppliedPlacement { get; private set; }

        // After the move or resize has settled: a maximize also moves and resizes the window before its state reads
        // Maximized, so the bounds are taken only if the window is still normal then.
        private void RememberNormalBoundsSoon()
        {
            Dispatcher.UIThread.Post(RememberNormalBounds, DispatcherPriority.Background);
        }

        internal void RememberNormalBounds()
        {
            if (WindowState == WindowState.Normal && IsVisible)
            {
                _NormalPosition = Position;
                _NormalSize = ClientSize;
            }
        }

        // The window and the tabs as the automatic restart hands them on: the normal bounds (those it had before it was
        // maximized or minimized), whether it is maximized (never minimized or full screen: those restore as a normal window).
        internal RestartCapture? CaptureForRestart()
        {
            RestartWindow? Window = null;
            if (_NormalPosition is PixelPoint At && _NormalSize is Size Size)
            {
                Window = new RestartWindow(At.X, At.Y, Size.Width, Size.Height, WindowState == WindowState.Maximized);
            }
            else if (WindowState == WindowState.Normal)
            {
                Window = new RestartWindow(Position.X, Position.Y, ClientSize.Width, ClientSize.Height, false);
            }
            RestartTopTab Tab = MainTabControl.SelectedIndex switch
            {
                ResultsTabIndex => RestartTopTab.Results,
                MonitoringTabIndex => RestartTopTab.Monitoring,
                SettingsTabIndex => RestartTopTab.Settings,
                CampsitesTabIndex => RestartTopTab.Campgrounds,
                _ => RestartTopTab.Searches,
            };
            RestartSettingsTab Settings = SettingsTabControl.SelectedIndex == SystemSettingsTabIndex ? RestartSettingsTab.System : RestartSettingsTab.Campertron;
            return new RestartCapture(Window, Tab, Settings);
        }

        // A restarted process's window, before it is shown: the old window's normal bounds fitted to the screens there are
        // now (WindowPlacement). Without a usable result the window keeps its ordinary startup placement.
        internal PlacementResult? ApplyRestartPlacement(RestartWindow Stored)
        {
            var Available = new List<PlacementScreen>();
            try
            {
                if (Screens != null)
                {
                    Available.AddRange(Screens.All.Select(S => new PlacementScreen(S.Bounds, S.WorkingArea, S.Scaling, S.IsPrimary)));
                }
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is NotSupportedException)
            {
                // no screen information: the size alone is used
            }
            if (WindowPlacement.Fit(Stored, Available, MinWidth, MinHeight) is not PlacementResult Result)
            {
                return null;
            }
            Width = Result.Width;
            Height = Result.Height;
            if (Result.Position is PixelPoint At)
            {
                WindowStartupLocation = WindowStartupLocation.Manual;
                Position = At;
            }
            _PendingPlacement = Result;
            AppliedPlacement = Result;
            return Result;
        }

        private SettingsViewModel? Settings() => (DataContext as MainWindowViewModel)?.Settings;
        private SearchesViewModel? Searches() => (DataContext as MainWindowViewModel)?.Searches;
        private ResultsViewModel? Results() => (DataContext as MainWindowViewModel)?.Results;
        private MonitoringViewModel? MonitoringTabModel() => (DataContext as MainWindowViewModel)?.MonitoringTab;
        private GuidedSetupViewModel? GuidedSetupModel() => (DataContext as MainWindowViewModel)?.GuidedSetup;

        // whether Monitoring > Status or Monitoring > Guided setup is the tab shown
        private bool MonitoringStatusIsShown() => MainTabControl.SelectedIndex == MonitoringTabIndex && MonitoringTabControl.SelectedIndex == MonitoringStatusTabIndex;
        private bool GuidedSetupIsShown() => MainTabControl.SelectedIndex == MonitoringTabIndex && MonitoringTabControl.SelectedIndex == GuidedSetupTabIndex;
        private GuidedSetupViewModel? GuidedSetupShown() => GuidedSetupIsShown() ? GuidedSetupModel() : null;

        // the Settings view model if Settings > Campertron is the tab shown
        private SettingsViewModel? SettingsShown() =>
            MainTabControl.SelectedIndex == SettingsTabIndex && SettingsTabControl.SelectedIndex == CampertronSettingsTabIndex ? Settings() : null;

        // the System settings view model if Settings > System is the tab shown (V011-2: its current configuration)
        private SystemSettingsViewModel? SystemShown() =>
            MainTabControl.SelectedIndex == SettingsTabIndex && SettingsTabControl.SelectedIndex == SystemSettingsTabIndex
                ? (DataContext as MainWindowViewModel)?.SystemSettings : null;

        // The top-level tabs, in this order (decision D50; Monitoring since v0.4.0's phase 4, D118); Searches is the first and
        // the one shown at the start.
        internal const int SearchesTabIndex = 0;
        internal const int ResultsTabIndex = 1;
        internal const int MonitoringTabIndex = 2;
        internal const int SettingsTabIndex = 3;
        internal const int CampsitesTabIndex = 4;
        // Settings' own tabs
        internal const int CampertronSettingsTabIndex = 0;
        internal const int SystemSettingsTabIndex = 1;
        // the Monitoring tab's own tabs (v0.4.0's phase 5): the monitoring's Status (the first) and the guided setup
        internal const int MonitoringStatusTabIndex = 0;
        internal const int GuidedSetupTabIndex = 1;
        // the Campgrounds tab's own tabs, the campground lookup (By Park is the first; the tab's index, x:Name and automation ID
        // keep the name Campsites, its label until D55)
        internal const int ByParkTabIndex = 0;
        internal const int ByCityTabIndex = 1;
        internal const int ByStateTabIndex = 2;

        private void Tabs_PropertyChanged(object? Sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == SelectingItemsControl.SelectedIndexProperty)
            {
                ShownTabChanged();
            }
        }

        // The tab shown changed (on either level), or the startup made the tabs' view models (the first tab is shown before
        // they exist).
        private void ShownTabChanged()
        {
            if (SettingsShown() is SettingsViewModel ShownSettings)
            {
                ShownSettings.CheckForExternalChanges();
            }
            else
            {
                Settings()?.HideSecrets();
            }
            // CM6: the Searches tab reads the search files and the campground data when it is first shown, and looks at
            // the files on disk again each time it is shown
            if (MainTabControl.SelectedIndex == SearchesTabIndex)
            {
                Searches()?.Show();
            }
            // GS2: the Results tab lists the search files (and whether the Searches tab holds unsaved changes to them) each
            // time it is shown
            if (MainTabControl.SelectedIndex == ResultsTabIndex)
            {
                Results()?.Show();
            }
            // V011-2: Settings > System's current configuration reads General.yaml (read-only) and counts the search files
            // each time it is shown, so a save in another tab shows there; V011-1: the campground data's last refresh too
            SystemShown()?.Configuration?.Refresh();
            SystemShown()?.CampgroundData?.Show();
            // v0.4.0's phase 4: the Monitoring tab reads the monitoring's view while it is shown, and stops reading when it is
            // not; the monitoring itself goes on either way (it is the application's). Since phase 5 that is its Status
            if (MonitoringStatusIsShown())
            {
                MonitoringTabModel()?.Show();
            }
            else
            {
                MonitoringTabModel()?.Hide();
            }
            // v0.4.0's phase 5: the guided setup resumes where the saved files say the first time it is shown, and shows its step
            // as it is now each time; hidden, it masks a revealed password again and changes nothing else (nothing is saved,
            // discarded or stopped)
            if (GuidedSetupIsShown())
            {
                GuidedSetupModel()?.Show();
            }
            else
            {
                GuidedSetupModel()?.Hide();
            }
        }

        // ---- the guided setup's ways to the window's other tabs (v0.4.0's phase 5) ----

        private GuidedSetupViewModel? _GuidedObserved;

        private void ObserveGuidedSetup(GuidedSetupViewModel? Guided)
        {
            if (ReferenceEquals(Guided, _GuidedObserved))
            {
                return;
            }
            if (_GuidedObserved != null)
            {
                _GuidedObserved.Navigate -= ShowPlace;
            }
            _GuidedObserved = Guided;
            if (_GuidedObserved != null)
            {
                _GuidedObserved.Navigate += ShowPlace;
            }
        }

        // the tab the guided setup sends the user to, with the focus on it: the monitoring's Status on its state line (after
        // Start the monitoring), Settings > System on its row's header with the campground data card in view (the campground
        // data that can't be read), the Searches tab on its header (a search's other settings)
        internal void ShowPlace(GuidedSetupPlace Place)
        {
            switch (Place)
            {
                case GuidedSetupPlace.MonitoringStatus:
                    MonitoringTabControl.SelectedIndex = MonitoringStatusTabIndex;
                    MainTabControl.SelectedIndex = MonitoringTabIndex;
                    FocusLater(MonitoringContent.FindControl<AnnouncedText>("MonitoringStateText")!);
                    break;
                case GuidedSetupPlace.SettingsSystem:
                    SettingsTabControl.SelectedIndex = SystemSettingsTabIndex;
                    MainTabControl.SelectedIndex = SettingsTabIndex;
                    FocusLater(SystemSettingsTab);
                    Dispatcher.UIThread.Post(() => SystemSettingsContent.FindControl<CampgroundDataView>("CampgroundDataContent")?.BringIntoView(),
                        DispatcherPriority.Loaded);
                    break;
                case GuidedSetupPlace.Searches:
                    MainTabControl.SelectedIndex = SearchesTabIndex;
                    FocusLater(SearchesTab);
                    break;
            }
        }

        private MainWindowViewModel? _Observed;

        // The startup creates the tabs' view models when it succeeds; the tab shown then (Searches) is shown to them.
        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);
            if (_Observed != null)
            {
                _Observed.PropertyChanged -= ViewModel_PropertyChanged;
                _Observed.RestartHooks.Capture = null;
                _Observed.CloseAllowed -= CloseNow;
                _Observed.WindowLauncher = null;
            }
            _Observed = DataContext as MainWindowViewModel;
            if (_Observed != null)
            {
                _Observed.PropertyChanged += ViewModel_PropertyChanged;
                _Observed.RestartHooks.Capture = CaptureForRestart;
                _Observed.CloseAllowed += CloseNow;
                // v0.7.0's PR C (D195): the web interface opens in the operating system's default browser through this window's launcher
                // (Avalonia's ILauncher, never a shell), unless the seams give a launcher of their own
                _Observed.WindowLauncher = LaunchWebInterface;
            }
            ObserveGuidedSetup(_Observed?.GuidedSetup);
        }

        private void ViewModel_PropertyChanged(object? Sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            // v0.4.0's phase 4: the close confirmation takes the focus to its first, safe choice and gives it back when it
            // closes without closing the window; while it stops the monitoring, its words have the focus
            if (e.PropertyName == nameof(MainWindowViewModel.IsConfirmingClose) && _Observed != null)
            {
                if (_Observed.IsConfirmingClose)
                {
                    // (since v0.7.0's PR C: after the web interface's question, the focus the close began with is kept)
                    _FocusBeforeClose = _Observed.IsConfirmingWebClose ? _FocusBeforeClose : FocusManager?.GetFocusedElement();
                    FocusLater(KeepOpenButton);
                }
                else if (!_Observed.CloseIsAllowed)
                {
                    IInputElement? Before = _FocusBeforeClose;
                    _FocusBeforeClose = null;
                    Dispatcher.UIThread.Post(() => Before?.Focus(NavigationMethod.Tab), DispatcherPriority.Loaded);
                }
                return;
            }
            // v0.4.0's phase 22b (D151): Beam's close question the same way, its first choice Keep Campertron open
            if (e.PropertyName == nameof(MainWindowViewModel.IsConfirmingBeamClose) && _Observed != null)
            {
                if (_Observed.IsConfirmingBeamClose)
                {
                    _FocusBeforeClose = FocusManager?.GetFocusedElement();
                    FocusLater(KeepBeamOpenButton);
                }
                else if (!_Observed.CloseIsAllowed && !_Observed.IsConfirmingClose && !_Observed.IsConfirmingWebClose)
                {
                    IInputElement? Before = _FocusBeforeClose;
                    _FocusBeforeClose = null;
                    Dispatcher.UIThread.Post(() => Before?.Focus(NavigationMethod.Tab), DispatcherPriority.Loaded);
                }
                return;
            }
            // v0.7.0's PR C (D195 M5): the web interface's close question too, its first choice Keep Campertron open
            if (e.PropertyName == nameof(MainWindowViewModel.IsConfirmingWebClose) && _Observed != null)
            {
                if (_Observed.IsConfirmingWebClose)
                {
                    _FocusBeforeClose ??= FocusManager?.GetFocusedElement();
                    FocusLater(KeepWebOpenButton);
                }
                else if (!_Observed.CloseIsAllowed && !_Observed.IsConfirmingClose)
                {
                    IInputElement? Before = _FocusBeforeClose;
                    _FocusBeforeClose = null;
                    Dispatcher.UIThread.Post(() => Before?.Focus(NavigationMethod.Tab), DispatcherPriority.Loaded);
                }
                return;
            }
            if (e.PropertyName == nameof(MainWindowViewModel.IsStoppingWebForClose) && _Observed?.IsStoppingWebForClose == true)
            {
                FocusLater(WebCloseStoppingText);
                return;
            }
            if (e.PropertyName == nameof(MainWindowViewModel.IsStoppingForClose) && _Observed?.IsStoppingForClose == true)
            {
                FocusLater(CloseStoppingText);
                return;
            }
            if (e.PropertyName == nameof(MainWindowViewModel.GuidedSetup))
            {
                ObserveGuidedSetup(_Observed?.GuidedSetup);
                return;
            }
            if (e.PropertyName == nameof(MainWindowViewModel.State) && _Observed?.IsReady == true)
            {
                ShownTabChanged();
                // D62: a process an automatic restart started opens at Settings > System, once its startup is ready (the tabs'
                // own handlers show it: the current configuration and the campground data read again)
                if (_Observed.TakeRestartNavigation())
                {
                    SettingsTabControl.SelectedIndex = SystemSettingsTabIndex;
                    MainTabControl.SelectedIndex = SettingsTabIndex;
                    // the campground data card, with the restart's status and the new date, scrolled into view once laid out
                    Dispatcher.UIThread.Post(() => SystemSettingsContent.FindControl<CampgroundDataView>("CampgroundDataContent")?.BringIntoView(),
                        DispatcherPriority.Loaded);
                }
                // v0.4.0's phase 5: an ordinary start while nothing of the guided setup is saved opens at Monitoring > Guided setup,
                // once (the web UI's start page leads a session there once, ER-40), with its step's heading in focus
                else if (_Observed.TakeGuidedSetupLead())
                {
                    MonitoringTabControl.SelectedIndex = GuidedSetupTabIndex;
                    MainTabControl.SelectedIndex = MonitoringTabIndex;
                    GuidedSetupContent.FocusHeading();
                }
            }
        }

        // R8: the configuration and the campground database are prepared after the window is shown (they used to be
        // prepared here, in the constructor, before any window existed). See MainWindowViewModel.
        protected override void OnOpened(EventArgs e)
        {
            base.OnOpened(e);
            // D62: a window manager may place a new window itself; the restored position is asked for once more, then the
            // window is maximized if the old one was (its normal bounds stay for when it is restored)
            PlacementResult? Placement = _PendingPlacement;
            _PendingPlacement = null;
            if (Placement?.Position is PixelPoint At && Position != At)
            {
                Position = At;
            }
            RememberNormalBounds();
            if (Placement?.Maximized == true)
            {
                WindowState = WindowState.Maximized;
            }
            (DataContext as MainWindowViewModel)?.Start();
        }

        // ---- the close while the monitoring is on (v0.4.0's phase 4, D115) ----

        private IInputElement? _FocusBeforeClose;

        // The user's close (the window's own close, not Campertron's programmatic one, which the automatic restart after a
        // refresh and the smoke test use, and not the operating system's shutdown) while the monitoring is on is held back,
        // and the window asks (MainWindowViewModel.HoldsClose); a close while the monitoring stops for it waits for that.
        protected override void OnClosing(WindowClosingEventArgs e)
        {
            bool ByTheUser = !e.IsProgrammatic && e.CloseReason != WindowCloseReason.OSShutdown;
            if (DataContext is MainWindowViewModel ViewModel && ViewModel.HoldsClose(ByTheUser))
            {
                e.Cancel = true;
            }
            base.OnClosing(e);
        }

        // the monitoring stopped for the close the user chose
        private void CloseNow()
        {
            Close();
        }

        private void BeamCloseConfirmationKeyDown(object? Sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && e.KeyModifiers == KeyModifiers.None && _Observed?.IsConfirmingBeamClose == true)
            {
                _Observed.KeepBeamOpen();
                e.Handled = true;
            }
        }

        private void WebCloseConfirmationKeyDown(object? Sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && e.KeyModifiers == KeyModifiers.None && _Observed?.IsConfirmingWebClose == true && !_Observed.IsStoppingWebForClose)
            {
                _Observed.KeepWebOpen();
                e.Handled = true;
            }
        }

        // v0.7.0's PR C: the web interface's address in the operating system's default browser, through this window's launcher. Never in
        // the GUI tests (DesktopWebHost.LaunchForbidden: a real browser is never opened by a test, ER-51)
        private async System.Threading.Tasks.Task<bool> LaunchWebInterface(Uri Address)
        {
            if (DesktopWebHost.LaunchForbidden)
            {
                throw new InvalidOperationException("Opening a browser is forbidden in the GUI tests.");
            }
            TopLevel? Top = GetTopLevel(this);
            return Top != null && await Top.Launcher.LaunchUriAsync(Address);
        }

        private void CloseConfirmationKeyDown(object? Sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && e.KeyModifiers == KeyModifiers.None && _Observed?.IsConfirmingClose == true && !_Observed.IsStoppingForClose)
            {
                _Observed.KeepOpen();
                e.Handled = true;
            }
        }

        // after the layout has shown the target (a control that is not visible yet can't take the focus)
        private static void FocusLater(Control Target)
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (Target.IsEffectivelyVisible && Target.IsEffectivelyEnabled)
                {
                    Target.Focus(NavigationMethod.Tab);
                }
            }, DispatcherPriority.Loaded);
        }

        // A preparation still running when the window closes must not change it afterwards; a search still running is
        // canceled (GS2), and nothing it reports later changes the window; a refresh of the campground data that can still
        // stop is canceled (V011-1), and Program.Main waits for it. Since v0.4.0's phase 4 the monitoring is stopped too
        // (MainWindowViewModel.Detach), and Program.Main waits for that.
        protected override void OnClosed(EventArgs e)
        {
            (DataContext as MainWindowViewModel)?.Detach();
            base.OnClosed(e);
        }

        // Keyboard-trap workaround (TD-39, beta.8, build-and-test.md §P), tested in Campertron. With Avalonia 12.1.6,
        // Campertron's window and a minimal TabControl with two buttons both reproduce this: Tab and Shift+Tab do not
        // leave a TabControl's selected content, and at its last (or first) focusable element focus stays where it is
        // (a window without a TabControl wraps normally). Since D50 two tab rows are nested in the top-level tabs
        // (Settings and Campgrounds), and there it traps on the nested tab header too. Avalonia's own navigation runs first;
        // only a plain Tab or Shift+Tab is corrected, in three cases:
        // - Tab left focus unchanged inside the tabs: focus moves to the selected top-level tab header (the window's first
        //   stop), so Tab cycles through the whole window;
        // - Shift+Tab left focus unchanged: focus moves to the selected header of the innermost tab row whose content
        //   holds it (from a nested header, the top-level header), so Shift+Tab walks back through every header;
        // - Tab from a tab header went into a nested tab row's content past that row's header (Avalonia does this once the
        //   nested row was left by the first case): focus moves to the nested row's selected header.
        // Arrow keys on a header switch that row's tabs, as before. Other keys and modified Tab combinations are left to
        // Avalonia. Reassess after any Avalonia upgrade or an upstream fix for this exact behavior.
        private IInputElement? _FocusBeforeTab;

        private static bool IsPlainTab(KeyEventArgs e)
        {
            return e.Key == Key.Tab && (e.KeyModifiers & ~KeyModifiers.Shift) == KeyModifiers.None;
        }

        private void RememberFocusBeforeTab(object? Sender, KeyEventArgs e)
        {
            _FocusBeforeTab = IsPlainTab(e) ? FocusManager?.GetFocusedElement() : null;
        }

        private void WrapTabAtContentEdge(object? Sender, KeyEventArgs e)
        {
            IInputElement? Before = _FocusBeforeTab;
            _FocusBeforeTab = null;
            if (!IsPlainTab(e) || Before is not Visual Focused || !MainTabControl.IsVisualAncestorOf(Focused))
            {
                return;
            }
            bool Backward = (e.KeyModifiers & KeyModifiers.Shift) != 0;
            IInputElement? After = FocusManager?.GetFocusedElement();
            TabItem? Target;
            if (ReferenceEquals(After, Before))
            {
                // trapped: Tab wraps to the top-level header; Shift+Tab goes to the header of the row that holds the focus
                Target = Backward ? SelectedHeader(RowHolding(Focused)) : SelectedHeader(MainTabControl);
            }
            else if (!Backward && Focused is TabItem && After is Visual Entered)
            {
                // from a header into its content: the first stop there is a nested row's header
                Target = SelectedHeader(NestedRowEntered(RowOf(Focused), Entered));
            }
            else
            {
                return;
            }
            if (Target != null && !ReferenceEquals(Target, After))
            {
                e.Handled = Target.Focus(NavigationMethod.Tab) || e.Handled;
            }
        }

        // the tab row (TabControl) a header belongs to, or that shows an element in its selected content
        private static TabControl? RowOf(Visual Element)
        {
            return Element.FindAncestorOfType<TabControl>();
        }

        // The innermost tab row whose selected content holds the element: for a header, the row around its own row (a
        // tab's content is shown by its TabControl, not inside its TabItem). Null outside the window's tabs.
        private TabControl? RowHolding(Visual Element)
        {
            TabControl? Row = Element is TabItem ? RowOf(Element) is TabControl Own ? RowOf(Own) : null : RowOf(Element);
            return Row != null && (ReferenceEquals(Row, MainTabControl) || MainTabControl.IsVisualAncestorOf(Row)) ? Row : null;
        }

        // The outermost tab row nested in Row's content that holds Entered, unless Entered is that row's own header.
        private static TabControl? NestedRowEntered(TabControl? Row, Visual Entered)
        {
            if (Row == null)
            {
                return null;
            }
            TabControl? Nested = null;
            for (TabControl? Candidate = RowOf(Entered); Candidate != null && !ReferenceEquals(Candidate, Row); Candidate = RowOf(Candidate))
            {
                Nested = Candidate;
            }
            if (Nested == null || !Row.IsVisualAncestorOf(Nested))
            {
                return null;
            }
            return Entered is TabItem && ReferenceEquals(RowOf(Entered), Nested) ? null : Nested;
        }

        private static TabItem? SelectedHeader(TabControl? Row)
        {
            return Row?.SelectedItem as TabItem;
        }
    }
}