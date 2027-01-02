using System.Reflection;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Campertron;
using Campertron.ViewModels;
using Campertron.Views;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.Interactive.Settings;
using CampertronLibrary.function.RecDotOrg.search;
using CampertronParity;
using static CampertronGUITests.GuiTestHelpers;

namespace CampertronGUITests
{
    // v0.6.0's PR 1 (Parity Sync): the desktop GUI's part of the characterization and the cross-interface foundation, in the
    // real window on the headless platform. Each test pins what the desktop GUI does today, where the accepted audit found
    // it to differ from the interactive console and the web UI (PS-01, PS-02, PS-03, PS-09), or holds it to the scenario all
    // three interfaces are given (ParityRun: one manual search and one monitoring check, the same answers), by meaning and
    // never by a layout. A test whose comment says "characterization" pins a behavior a later pull request of v0.6.0 changes
    // on purpose (PR 3: Revert); it is then changed with that pull request, not weakened here. PR 2 changed the tests of the
    // automatic refresh at the start (PS-02: shown, cancelable until the installation, never a failed start) and of the
    // monitoring's warnings (PS-03: the start's notes, a request tried again, the marker) to the corrected behavior.
    // Nothing is refreshed or downloaded: the start's loader is the test's (as StartupTests'), its automatic refresh the
    // refresh tests' faked one (TestRefresh), recreation.gov is answered in memory and an email is recorded, never sent
    // (DesktopMonitoringTestBase).
    // The automatic restart and Beam (PS-05) are BeamCardTests', the guided setup's scenario GuidedSetupTabTests', the
    // export for another interface's import TransferCardTests': each needs its class's own fixture.
    [NonParallelizable]
    public class ParitySyncDesktopTests : DesktopMonitoringTestBase
    {
        private readonly List<MainWindow> Opened = new();
        private readonly List<ManualResetEventSlim> Gates = new();

        [TearDown]
        public void CloseWhatThisTestOpened()
        {
            foreach (ManualResetEventSlim Gate in Gates)
            {
                Gate.Set();
            }
            foreach (MainWindow Window in Opened.Where(W => W.IsVisible))
            {
                Window.Close();
            }
            Dispatcher.UIThread.RunJobs();
            Opened.Clear();
            Gates.Clear();
        }

        // every text a part of the window shows now, and every name and help text it gives a screen reader
        private static List<string> Shown(Visual Root)
        {
            var Out = new List<string>();
            foreach (Visual V in Root.GetVisualDescendants().Where(V => V is Control C && C.IsEffectivelyVisible))
            {
                switch (V)
                {
                    case TextBlock Block:
                        Out.Add(Block.Text ?? string.Empty);
                        break;
                    case ContentControl { Content: string Content }:
                        Out.Add(Content);
                        break;
                }
                Out.Add(AutomationProperties.GetName((Control)V) ?? string.Empty);
                Out.Add(AutomationProperties.GetHelpText((Control)V) ?? string.Empty);
            }
            return Out.Where(T => T.Length > 0).ToList();
        }

        private static T In<T>(Control Root, string Name) where T : Control =>
            Root.GetVisualDescendants().OfType<T>().SingleOrDefault(C => C.Name == Name) ?? throw new AssertionException(Name + " not found in " + Root.Name);

        // ---- PS-01, PS-02: the start, while and after its loader runs ----

        // the window with a loader of the test's (never Load.GetConfig: nothing is extracted, refreshed or downloaded)
        private (MainWindow Window, MainWindowViewModel ViewModel) Start(Func<CampertronInternalConfig> Loader)
        {
            var (Window, ViewModel) = ShowMainWindow(new MainWindowViewModel(Loader, null, null, null, MonitoringSeams(), null));
            Opened.Add(Window);
            return (Window, ViewModel);
        }

        private CampertronInternalConfig Loaded() => new CampertronInternalConfig { ConfigPath = Folders.Config, CachePath = Folders.Cache };

        // the installed campground data in the test's settings folder (the fixture's small database), before the window opens
        private void InstallCampgroundData() => File.Copy(GuiTestEnvironment.DbFile, Folders.In("RecreationDotOrg.db"), overwrite: true);

        // PS-02. A start whose loader refreshes nothing (no automatic refresh is due: autoRefresh is off or the interval has
        // not passed; the unit suite pins Load's own decision) says what it always said: "Preparing campground data…" with
        // an indeterminate bar and the first start's sentence about unpacking. It names no refresh and no download and
        // offers no action, because none runs. The tabs are not there.
        // StartupTests.WhilePreparing_ShowsProgress_HidesTheTabs_AndRunsNoDatabaseQuery pins the card and the hidden tabs
        [AvaloniaTest]
        public void WhileTheStartsLoaderRuns_WithoutARefresh_TheWindowSaysOnlyPreparing_NamesNoRefresh_AndOffersNothingToCancel()
        {
            using var Gate = new ManualResetEventSlim(false);
            Gates.Add(Gate);
            using var Entered = new ManualResetEventSlim(false);
            InstallCampgroundData();
            Dictionary<string, string> Before = Fingerprint(Folders.Config);
            var (Window, ViewModel) = Start(() =>
            {
                Entered.Set();
                Gate.Wait(Long);
                return Loaded();
            });
            WaitUntil(() => Entered.IsSet, () => "the loader was not called once the window opened");
            Dispatcher.UIThread.RunJobs();
            Window.UpdateLayout();

            Assert.That(ViewModel.State, Is.EqualTo(StartupState.Preparing));
            StartupStatusView Status = Named<StartupStatusView>(Window, "StartupStatus");
            List<string> Said = Shown(Window);
            Assert.That(Said, Does.Contain("Preparing campground data…"));
            Assert.That(Said, Does.Contain("The first start unpacks Campertron's copy of the recreation.gov campground list. This can take a moment."));
            Assert.That(Said.Where(T => T.Contains("refresh", StringComparison.OrdinalIgnoreCase) || T.Contains("download", StringComparison.OrdinalIgnoreCase)), Is.Empty,
                "no refresh runs, so the window names none");
            Assert.That(Named<ProgressBar>(Status, "PreparingProgress").IsIndeterminate, Is.True);
            Assert.That(Window.GetVisualDescendants().OfType<Button>().Where(B => B.IsEffectivelyVisible), Is.Empty, "no action: nothing runs that could be canceled");
            Assert.That(ViewModel.StartupRefresh.IsRunning, Is.False);
            Assert.That(Named<TabControl>(Window, "MainTabControl").IsVisible, Is.False, "no tab can be used meanwhile");
            Assert.That(ViewModel.Retry(), Is.False, "nor is another attempt started while one runs");
            Assert.That(ViewModel.HoldsClose(true), Is.False, "the window's close is not held");
            Assert.That(Fingerprint(Folders.Config), Is.EqualTo(Before), "the window writes nothing while it waits");

            Gate.Set();
            WaitForState(ViewModel, StartupState.Ready);
            Assert.That(Named<TabControl>(Window, "MainTabControl").IsVisible, Is.True, "a loader that completes: started as always");
            Assert.That((ViewModel.StartupRefresh.Runs, ViewModel.StartupRefresh.HasNotice), Is.EqualTo((0, false)), "no automatic refresh ran and nothing is said of one");
            Assert.That(ViewModel.Monitoring!.Controller.View().Generation, Is.Zero, "and nothing monitors by itself");
        }

        // The window with a start whose automatic refresh is due. Load.GetConfig decides that (the unit suite's
        // AutoRefreshStartPathTests: the database existed, autoRefresh is on, the interval has passed) and then hands the
        // loaded settings to the window's refresh; this loader does the same with the test's settings, as often as it is
        // asked to load. The refresh itself is the refresh tests' faked one: nothing is downloaded
        private (MainWindow Window, MainWindowViewModel ViewModel) StartWithADueRefresh(TestRefresh Refresh, Action<int>? AfterTheRefresh = null)
        {
            int Loads = 0;
            var Model = new MainWindowViewModel(() => throw new AssertionException("the loader with the start's refresh is the one used"), null, null, Refresh.Seams(), MonitoringSeams(), null)
            {
                LoadWithStartRefresh = StartRefresh =>
                {
                    int Load = Interlocked.Increment(ref Loads);
                    CampertronInternalConfig Config = Loaded();
                    Config.GeneralConfig = new GeneralConfig { OutputTo = OutputType.Console, AutoRefresh = true, RefreshRidbDataDayInterval = 30, LastRidbDataRefresh = LongAgo };
                    StartsSettings = Config;
                    StartRefresh?.Invoke(Config);
                    AfterTheRefresh?.Invoke(Load);
                    return Config;
                }
            };
            var (Window, ViewModel) = ShowMainWindow(Model);
            Opened.Add(Window);
            return (Window, ViewModel);
        }

        // The settings folder after a start that went on to the ready window: every file that was there is as it was (the
        // installed campground database and the settings files, byte for byte and by their time), and nothing is new but the
        // two files SQLite keeps beside a database the ready window reads
        private void AssertNothingOfTheFolderChanged(Dictionary<string, string> Before)
        {
            Dictionary<string, string> After = Fingerprint(Folders.Config);
            Assert.That(After.Where(F => Before.ContainsKey(F.Key)).ToDictionary(F => F.Key, F => F.Value), Is.EqualTo(Before),
                "the installed campground data and the settings files are as they were");
            Assert.That(After.Keys.Except(Before.Keys), Is.SubsetOf(new[] { "RecreationDotOrg.db-shm", "RecreationDotOrg.db-wal" }),
                "nothing new but SQLite's own files beside the database");
        }

        private static readonly DateTime LongAgo = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        // the settings the last start loaded and went on with
        private volatile CampertronInternalConfig? StartsSettings;

        private static RidbRefreshResult RefreshEnded(RidbRefreshOutcome Outcome, bool Installed = false, Exception? Error = null, bool CancelRequested = false) =>
            new RidbRefreshResult(Outcome, Installed ? RidbRefreshStage.Completed : RidbRefreshStage.Downloading, Installed, Installed ? TestRefresh.Now : null, TimeSpan.FromSeconds(1),
                RidbRefreshResult.NoProblems, null, Error, CancelRequested);

        // the fake refresh's progress reaches the window: the first snapshot at once, a later one after the gate's interval
        private static void Report(MainWindow Window, TestRefresh Refresh, RidbRefreshStage Stage, long? Done, long? Total, bool CanCancel)
        {
            Refresh.Time.Advance(TimeSpan.FromSeconds(1));
            Refresh.Send(Stage, Done, Total, CanCancel);
            Dispatcher.UIThread.RunJobs();
            Refresh.Timers.FireOnce();
            Dispatcher.UIThread.RunJobs();
            Window.UpdateLayout();
        }

        // PS-02. While the start's automatic refresh runs, the window says so: that the campground data is being refreshed
        // automatically and why, what that does and how long it can take, the refresh's stage in the shared words (a polite
        // live region) and its counts where their total is known, and Cancel. The refresh runs off the UI thread on the
        // settings and cache folders the start loaded. From the cache step on (the installation's boundary, the refresh's
        // own rule, as in Settings > System) Cancel is unavailable and the window says the refresh finishes safely. A
        // refresh that succeeds is followed by the start as always, with nothing left to say
        [AvaloniaTest]
        public void WhileTheStartsAutomaticRefreshRuns_TheWindowSaysSo_ShowsItsStage_OffersCancelUntilTheInstallation_AndThenStartsAsAlways()
        {
            InstallCampgroundData();
            var Refresh = new TestRefresh();
            int UiThread = Environment.CurrentManagedThreadId;
            var (Window, ViewModel) = StartWithADueRefresh(Refresh);
            Assert.That(Refresh.WaitForCall(), Is.True, "the start's automatic refresh ran");
            Dispatcher.UIThread.RunJobs();
            Window.UpdateLayout();
            StartupRefreshViewModel Auto = ViewModel.StartupRefresh;
            StartupStatusView Status = Named<StartupStatusView>(Window, "StartupStatus");

            // it is the library's refresh on the start's own folders, off the UI thread
            Assert.That((Refresh.Request!.ConfigPath, Refresh.Request.CachePath, Refresh.Request.InContainer), Is.EqualTo((Folders.Config, Folders.Cache, false)));
            Assert.That(Refresh.Thread, Is.Not.EqualTo(UiThread));
            Assert.That(Refresh.Progress, Is.Not.Null);

            // shown: what runs and why, in words; no tab meanwhile
            Assert.That(ViewModel.State, Is.EqualTo(StartupState.Preparing));
            Assert.That(Auto.IsRunning, Is.True);
            List<string> Said = Shown(Window);
            Assert.That(Said, Does.Contain("Preparing campground data…"));
            Assert.That(Said, Does.Contain(StartupRefreshViewModel.RunningHeading).And.Contain(StartupRefreshViewModel.Explanation));
            Assert.That(StartupRefreshViewModel.RunningHeading, Is.EqualTo("Refreshing the campground data automatically…"));
            Assert.That(StartupRefreshViewModel.Explanation, Does.Contain("automatic refresh").And.Contain("about 570 MB").And.Contain("You can cancel until the new data is being installed"));
            Assert.That(Said, Has.None.StartWith("The first start unpacks"), "the first start's sentence is not this start's");
            TextBlock Stage = Named<TextBlock>(Status, "StartupRefreshStatus");
            Assert.That(Stage.Text, Is.EqualTo("Refreshing the campground data: starting."));
            Assert.That(AutomationProperties.GetLiveSetting(Stage), Is.EqualTo(AutomationLiveSetting.Polite), "a screen reader hears each stage");
            Assert.That(Named<TabControl>(Window, "MainTabControl").IsVisible, Is.False);

            // Cancel is offered, by name, and is the only action
            Button Cancel = Named<Button>(Status, "StartupRefreshCancelButton");
            Assert.That(Window.GetVisualDescendants().OfType<Button>().Where(B => B.IsEffectivelyVisible), Is.EqualTo(new[] { Cancel }));
            Assert.That((Cancel.Content, Cancel.IsEffectivelyEnabled, AutomationProperties.GetName(Cancel)), Is.EqualTo(((object)"Cancel", true, StartupRefreshViewModel.CancelName)));
            Assert.That(AutomationProperties.GetHelpText(Cancel), Is.EqualTo(StartupRefreshViewModel.CancelHelp));

            // its stage and counts as they come, in the refresh's own words
            Report(Window, Refresh, RidbRefreshStage.Downloading, 5_000_000, 570_000_000, true);
            Assert.That(Stage.Text, Is.EqualTo("Refreshing the campground data: downloading the campground data from Recreation.gov."));
            TextBlock Count = Named<TextBlock>(Status, "StartupRefreshCount");
            Assert.That((Count.IsEffectivelyVisible, Count.Text), Is.EqualTo((true, RefreshWording.Count(new RidbRefreshProgress(1, RidbRefreshStage.Downloading, true, 5_000_000, 570_000_000)))));
            Assert.That(Count.Text, Does.EndWith(" downloaded"));
            Assert.That(Cancel.IsEffectivelyEnabled, Is.True);

            // from the cache step on the new data is being installed: Cancel is unavailable, and a cancel does nothing
            Report(Window, Refresh, RidbRefreshStage.ClearingCache, null, null, false);
            Assert.That(Stage.Text, Is.EqualTo("Clearing the cache. " + RefreshWording.FinishingText));
            Assert.That((Auto.CanCancel, Cancel.IsEffectivelyEnabled, Count.IsEffectivelyVisible), Is.EqualTo((false, false, false)));
            Auto.Cancel();
            Assert.That((Refresh.Token.IsCancellationRequested, Auto.IsCanceling), Is.EqualTo((false, false)), "nothing is canceled once the installation began");
            Assert.That(ViewModel.State, Is.EqualTo(StartupState.Preparing), "and the start waits for it");

            // the refresh succeeded: the start goes on with the refreshed data and says nothing more
            Refresh.Finish(RefreshEnded(RidbRefreshOutcome.Refreshed, Installed: true));
            WaitForState(ViewModel, StartupState.Ready);
            Window.UpdateLayout();
            Assert.That(Named<TabControl>(Window, "MainTabControl").IsVisible, Is.True);
            Assert.That((Auto.IsRunning, Auto.HasNotice, Auto.Runs, Refresh.Calls), Is.EqualTo((false, false, 1, 1)));
            Assert.That(Named<Border>(Window, "StartupRefreshNotice").IsVisible, Is.False);
            Assert.That(Shown(Window).Where(T => T.Contains("automatic refresh", StringComparison.OrdinalIgnoreCase)), Is.Empty);
            Assert.That(StartsSettings!.GeneralConfig!.LastRidbDataRefresh, Is.EqualTo(TestRefresh.Now), "the start goes on with the refresh's time");
            Assert.That(ViewModel.SystemSettings.CampgroundData!.IsRestarting, Is.False, "nothing restarts: the tabs read the refreshed data for the first time");
            Assert.That(ViewModel.Monitoring!.Controller.View().Generation, Is.Zero, "and nothing monitors by itself");
        }

        // PS-02. An automatic refresh that fails does not fail the start. The window opens with every tab, on the campground
        // data that was installed (nothing of it or of the settings folder is touched by the window), and says above the
        // tabs, as a warning in fixed words, that the automatic refresh did not finish, the refresh's own reason, that the
        // campground data was not changed and where a refresh can be started by hand. It is not the settings files' advice,
        // names no file, folder or server's text, does not call the data current, and promises nothing of another attempt.
        // Nothing is tried again: Try again is for a failed start, and this start did not fail. Dismiss hides the notice
        [AvaloniaTest]
        public void AnAutomaticRefreshThatFails_DoesNotFailTheStart_TheWindowOpensOnTheInstalledData_AndSaysSoAsAWarning()
        {
            const string Failure = "No such host is known. (ridb.recreation.gov.invalid:443)";
            InstallCampgroundData();
            Dictionary<string, string> Before = Fingerprint(Folders.Config);
            var Refresh = new TestRefresh();
            var (Window, ViewModel) = StartWithADueRefresh(Refresh);
            Assert.That(Refresh.WaitForCall(), Is.True);
            Refresh.Finish(RefreshEnded(RidbRefreshOutcome.DownloadFailed, Error: new HttpRequestException(Failure)));
            WaitForState(ViewModel, StartupState.Ready);
            Resize(Window, 1600, 1200);
            Settle(Window);
            StartupRefreshViewModel Auto = ViewModel.StartupRefresh;

            // the start went on: everything of the application is there, nothing of a failed start
            Assert.That((ViewModel.IsFailed, ViewModel.ErrorMessage), Is.EqualTo((false, (string?)null)));
            Assert.That(Named<TabControl>(Window, "MainTabControl").IsVisible, Is.True);
            Assert.That(Named<StartupStatusView>(Window, "StartupStatus").IsVisible, Is.False);
            Assert.That(new object?[] { ViewModel.Settings, ViewModel.Searches, ViewModel.Results, ViewModel.Monitoring }, Has.None.Null);
            Assert.That(ViewModel.Retry(), Is.False, "the start did not fail: there is nothing to try again");
            Assert.That((Auto.Runs, Refresh.Calls), Is.EqualTo((1, 1)), "one attempt, never repeated");
            Assert.That(Auto.LastResult!.Outcome, Is.EqualTo(RidbRefreshOutcome.DownloadFailed));

            // the installed data and the settings are as they were, and the start's settings took no refresh time
            Assert.That(File.Exists(Folders.In("RecreationDotOrg.db")), Is.True);
            AssertNothingOfTheFolderChanged(Before);
            Assert.That(StartsSettings!.GeneralConfig!.LastRidbDataRefresh, Is.EqualTo(LongAgo));

            // the notice: a warning above the tabs, in fixed words
            const string Expected = "The automatic refresh of the campground data at this start did not finish. The download from Recreation.gov failed. Check the internet connection "
                + "and try again. The campground data was not changed. Campertron opened with the campground data it already had. To refresh it yourself, use "
                + "Settings > System > Campground data.";
            Assert.That((Auto.HasNotice, Auto.NoticeSeverity, Auto.NoticeText), Is.EqualTo((true, MessageSeverity.Warning, Expected)));
            Border Notice = Named<Border>(Window, "StartupRefreshNotice");
            TextBlock Text = Named<TextBlock>(Window, "StartupRefreshNoticeText");
            Assert.That((Notice.IsEffectivelyVisible, Text.IsEffectivelyVisible, Text.Text), Is.EqualTo((true, true, Expected)));
            Assert.That(AutomationProperties.GetLiveSetting(Text), Is.EqualTo(AutomationLiveSetting.Polite));
            SeverityBlock Block = Text.GetVisualAncestors().OfType<SeverityBlock>().First();
            Assert.That(Block.Severity, Is.EqualTo(MessageSeverity.Warning), "its severity in the block's label and icon, never by color alone (ER-35)");
            Assert.That(Notice.Bounds.Bottom, Is.LessThanOrEqualTo(Named<TabControl>(Window, "MainTabControl").Bounds.Top + 0.5), "above the tabs");
            Assert.That(Expected, Has.Length.LessThan(400), "bounded");
            Assert.That(Expected, Does.Not.Contain(Failure).And.Not.Contain("ridb.recreation.gov.invalid").And.Not.Contain(Folders.Config), "no server's text, no folder");
            Assert.That(Expected, Does.Not.Contain("settings file").And.Not.Contain("General.yaml").And.Not.Contain("Email.yaml"), "not the settings files' advice");
            Assert.That(Expected, Does.Not.Contain("up to date").And.Not.Contain("is current").And.Not.Contain("will work").And.Not.Contain("fixes"), "no claim about the data's age or a retry's success");

            // Dismiss hides it; nothing else changes
            Button Dismiss = Named<Button>(Window, "StartupRefreshDismissButton");
            Assert.That((Dismiss.Content, Dismiss.IsEffectivelyEnabled), Is.EqualTo(((object)"Dismiss", true)));
            Dismiss.Command!.Execute(null);
            Settle(Window);
            Assert.That((Auto.HasNotice, Notice.IsVisible), Is.EqualTo((false, false)));
            Assert.That(Named<TabControl>(Window, "MainTabControl").IsVisible, Is.True);
            Assert.That(ViewModel.Monitoring!.Controller.View().Generation, Is.Zero, "nothing monitors by itself");
        }

        // PS-02: real cancellation, by the manual refresh's own rule. Cancel asks the refresh to stop (its token; the
        // service stops at its next checkpoint and removes what it downloaded); the window says it is canceling; when the
        // refresh has stopped, the start goes on with the installed data and says, as information, that the automatic
        // refresh was canceled and the campground data not changed. A second Cancel changes nothing
        [AvaloniaTest]
        public void Cancel_StopsTheStartsAutomaticRefresh_AndTheStartGoesOnWithTheInstalledData_SayingItWasCanceled()
        {
            InstallCampgroundData();
            Dictionary<string, string> Before = Fingerprint(Folders.Config);
            var Refresh = new TestRefresh();
            var (Window, ViewModel) = StartWithADueRefresh(Refresh);
            Assert.That(Refresh.WaitForCall(), Is.True);
            Dispatcher.UIThread.RunJobs();
            Window.UpdateLayout();
            StartupRefreshViewModel Auto = ViewModel.StartupRefresh;
            Report(Window, Refresh, RidbRefreshStage.Downloading, 1_000_000, null, true);
            Refresh.FinishWhenCanceled();
            Button Cancel = Named<Button>(Named<StartupStatusView>(Window, "StartupStatus"), "StartupRefreshCancelButton");
            Assert.That(Refresh.Token.IsCancellationRequested, Is.False);

            Cancel.Command!.Execute(null);

            Assert.That(Refresh.Token.IsCancellationRequested, Is.True, "the refresh was asked to stop");
            Assert.That((Auto.IsCanceling, Auto.CanCancel, Auto.CancelLabel, Auto.StatusText), Is.EqualTo((true, false, "Canceling…", RefreshWording.CancelingText)));
            Auto.Cancel();
            WaitForState(ViewModel, StartupState.Ready);
            Settle(Window);

            Assert.That(Named<TabControl>(Window, "MainTabControl").IsVisible, Is.True, "the start went on");
            Assert.That(Auto.LastResult!.Outcome, Is.EqualTo(RidbRefreshOutcome.Canceled));
            Assert.That((Auto.NoticeSeverity, Auto.NoticeText), Is.EqualTo((MessageSeverity.Info,
                "The automatic refresh of the campground data at this start was canceled. The campground data was not changed: Campertron opened with the campground data it already had.")));
            Assert.That(Named<TextBlock>(Window, "StartupRefreshNoticeText").IsEffectivelyVisible, Is.True);
            AssertNothingOfTheFolderChanged(Before);
            Assert.That((Auto.Runs, Refresh.Calls), Is.EqualTo((1, 1)));
        }

        // PS-02: at most one automatic refresh in a process. When the start fails for a reason of its own after a refresh
        // that did not finish (here: the loader throws afterwards), it is a failed start as always, and Try again loads
        // again but refreshes nothing: no second download behind the person's back. What the refresh left to say is kept
        [AvaloniaTest]
        public void TryAgainAfterAStartThatFailedForItsOwnReason_RunsNoSecondAutomaticRefresh()
        {
            InstallCampgroundData();
            var Refresh = new TestRefresh();
            var Loads = new List<int>();
            var (Window, ViewModel) = StartWithADueRefresh(Refresh, Load =>
            {
                lock (Loads)
                {
                    Loads.Add(Load);
                }
                if (Load == 1)
                {
                    throw new InvalidDataException("a settings file can't be read");
                }
            });
            Assert.That(Refresh.WaitForCall(), Is.True);
            Refresh.Finish(RefreshEnded(RidbRefreshOutcome.DownloadTimedOut, Error: new TimeoutException("stalled")));
            WaitForState(ViewModel, StartupState.Failed);
            Assert.That(ViewModel.ErrorMessage, Is.EqualTo("a settings file can't be read"), "the start's own failure, as always");
            Assert.That(Named<TabControl>(Window, "MainTabControl").IsVisible, Is.False);

            Assert.That(ViewModel.Retry(), Is.True);
            WaitForState(ViewModel, StartupState.Ready);
            Settle(Window);

            Assert.That(Loads, Is.EqualTo(new[] { 1, 2 }), "Try again loaded again");
            Assert.That((ViewModel.StartupRefresh.Runs, Refresh.Calls), Is.EqualTo((1, 1)), "and refreshed nothing a second time");
            Assert.That(ViewModel.StartupRefresh.NoticeText, Does.StartWith(StartupRefreshViewModel.NotFinished + "The download from Recreation.gov stopped responding"));
            Assert.That(Named<TabControl>(Window, "MainTabControl").IsVisible, Is.True);
        }

        // PS-02: the window's close while the automatic refresh can still stop cancels it, as a manual refresh's close does;
        // the startup's worker ends (Program.Main waits for it), and nothing of the closed window changes afterwards
        [AvaloniaTest]
        public void ClosingTheWindowWhileTheAutomaticRefreshRuns_CancelsIt_AndTheStartupsWorkerEnds()
        {
            InstallCampgroundData();
            var Refresh = new TestRefresh();
            var (Window, ViewModel) = StartWithADueRefresh(Refresh);
            Assert.That(Refresh.WaitForCall(), Is.True);
            Dispatcher.UIThread.RunJobs();
            Refresh.FinishWhenCanceled();
            Assert.That(ViewModel.HoldsClose(true), Is.False, "the close is not held");

            Window.Close();

            Assert.That(Refresh.Token.IsCancellationRequested, Is.True, "the refresh was asked to stop");
            Assert.That(ViewModel.PendingPreparation.Wait(Long), Is.True, "the startup's worker ended");
            Dispatcher.UIThread.RunJobs();
            Assert.That((ViewModel.StartupRefresh.HasNotice, ViewModel.State), Is.EqualTo((false, StartupState.Preparing)), "nothing of the closed window changes");
        }

        // PS-02: what the window says after an automatic refresh, by its end. Fixed words from the refresh's own result:
        // nothing after a success; information after a cancel; a warning otherwise, which says whether the campground data
        // was changed (it never calls data it did not install new). An unexpected problem is named by its type only
        [Test]
        public void TheNoticeAfterAnAutomaticRefresh_IsTheRefreshsOwnResultInFixedWords_ByItsEnd()
        {
            Assert.That(StartupRefreshViewModel.Notice(RefreshEnded(RidbRefreshOutcome.Refreshed, Installed: true)), Is.Null);
            Assert.That(StartupRefreshViewModel.Notice(RefreshEnded(RidbRefreshOutcome.Refreshed, Installed: true, CancelRequested: true)), Is.Null, "a cancel that came too late: the data was refreshed");
            Assert.That(StartupRefreshViewModel.Notice(RefreshEnded(RidbRefreshOutcome.Canceled, CancelRequested: true))!.Value.Severity, Is.EqualTo(MessageSeverity.Info));

            (string Severity, string Text) Without = StartupRefreshViewModel.Notice(RefreshEnded(RidbRefreshOutcome.RefreshedWithoutTimestamp, Installed: true))!.Value;
            Assert.That(Without, Is.EqualTo((MessageSeverity.Warning, "The automatic refresh of the campground data at this start: The campground data was refreshed, but Campertron couldn't "
                + "record the date in General.yaml, so it may refresh again when it starts.")));
            Assert.That(StartupRefreshViewModel.Notice(RefreshEnded(RidbRefreshOutcome.InstalledButCheckFailed, Installed: true))!.Value.Text,
                Does.StartWith(StartupRefreshViewModel.EndedWith + "The new campground data was installed, but").And.Not.Contain("already had"), "installed data is never called the data it had");

            string Secret = Path.Join(Folders.Config, "General.yaml");
            foreach (RidbRefreshOutcome Outcome in new[] { RidbRefreshOutcome.AnotherRefreshRunning, RidbRefreshOutcome.DownloadFailed, RidbRefreshOutcome.DownloadTimedOut,
                RidbRefreshOutcome.ExtractionFailed, RidbRefreshOutcome.ImportFailed, RidbRefreshOutcome.ValidationFailed, RidbRefreshOutcome.StorageFailed,
                RidbRefreshOutcome.InstallationFailed, RidbRefreshOutcome.Unexpected })
            {
                (string Severity, string Text) = StartupRefreshViewModel.Notice(RefreshEnded(Outcome, Error: new IOException("could not write " + Secret)))!.Value;
                Assert.That(Severity, Is.EqualTo(MessageSeverity.Warning), Outcome.ToString());
                Assert.That(Text, Does.StartWith(StartupRefreshViewModel.NotFinished).And.Contain("The campground data was not changed.").And.EndWith(StartupRefreshViewModel.WentOn), Outcome.ToString());
                Assert.That(Text, Does.Not.Contain(Secret).And.Not.Contain("could not write").And.Not.Contain(Folders.Config), Outcome + ": no message, no path");
                Assert.That(Text, Has.Length.LessThan(500), Outcome + ": bounded");
            }
            Assert.That(StartupRefreshViewModel.Notice(RefreshEnded(RidbRefreshOutcome.Unexpected, Error: new IOException(Secret)))!.Value.Text, Does.Contain("an unexpected problem (IOException)"));
        }

        // ---- PS-04: whether a secret's environment variable is set ----

        // PS-04 (v0.6.0's PR 3, D182; D-B; TD-78). The desktop GUI's Email.yaml and Ntfy.yaml editors say whether
        // CAMPERTRON_EMAIL_PASSWORD and CAMPERTRON_NTFY_TOKEN are set where the desktop app runs: Yes or No, in the words the
        // interactive console and the web UI use (SecretVariableWording, their one owner; only how each interface names itself
        // differs), with the same note. Never the value: not in the window, not in what a screen reader is given, not in a
        // saved file. Nothing edits, copies or reveals it. Until PR 3 the desktop GUI said nothing of the variables' state
        [AvaloniaTest]
        [TestCase(true, true)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(false, false)]
        public void PS04_TheEditorsSayWhetherEachSecretsVariableIsSet_YesOrNo_InTheSharedWords_NeverTheValue(bool EmailSet, bool NtfySet)
        {
            const string EmailCanary = "ps04-env-password-canary", NtfyCanary = "ps04-env-token-canary";
            Func<string, string?> OriginalSmtp = SmtpPassword.GetEnvironment, OriginalNtfy = NtfyToken.GetEnvironment;
            var Names = new List<string>();
            SmtpPassword.GetEnvironment = Name => { Names.Add(Name); return EmailSet ? EmailCanary : null; };
            NtfyToken.GetEnvironment = Name => { Names.Add(Name); return NtfySet ? NtfyCanary : null; };
            try
            {
                var (Window, ViewModel) = ShowWindow();
                ShowSettingsTab(Window);
                ViewModel.Settings!.IsEmailSelected = true;
                Settle(Window);
                Control Mail = In<Control>(Named<SettingsView>(Window, "SettingsContent"), "EmailEditor");
                TextBlock EmailState = In<TextBlock>(Mail, "PasswordVariableText"), EmailNote = In<TextBlock>(Mail, "PasswordVariableNote");
                Assert.That(EmailState.Text, Is.EqualTo("CAMPERTRON_EMAIL_PASSWORD set where this desktop app runs: " + (EmailSet ? "Yes" : "No")));
                Assert.That(EmailState.Text, Is.EqualTo(SecretVariableWording.Line(SecretVariableWording.EmailLabel(SecretVariableWording.Desktop), EmailSet)), "the shared words");
                Assert.That(EmailNote.Text, Is.EqualTo(SecretVariableWording.EmailNote).And.StartWith("Only whether it is set is shown, never its value."));
                Assert.That((EmailState.IsEffectivelyVisible, EmailNote.IsEffectivelyVisible), Is.EqualTo((true, true)), "beside the list of the password's sources");
                Assert.That(In<Control>(Mail, "PasswordSourcesPanel").GetVisualDescendants().Contains(EmailState), Is.True);

                ViewModel.Settings.IsNtfySelected = true;
                Settle(Window);
                Control Push = In<Control>(Named<SettingsView>(Window, "SettingsContent"), "NtfyEditor");
                TextBlock NtfyState = In<TextBlock>(Push, "TokenVariableText"), NtfyNote = In<TextBlock>(Push, "TokenVariableNote");
                Assert.That(NtfyState.Text, Is.EqualTo("CAMPERTRON_NTFY_TOKEN set where this desktop app runs: " + (NtfySet ? "Yes" : "No")));
                Assert.That(NtfyState.Text, Is.EqualTo(SecretVariableWording.Line(SecretVariableWording.NtfyLabel(SecretVariableWording.Desktop), NtfySet)), "the shared words");
                Assert.That(NtfyNote.Text, Is.EqualTo(SecretVariableWording.NtfyNote));
                Assert.That((NtfyState.IsEffectivelyVisible, NtfyNote.IsEffectivelyVisible), Is.EqualTo((true, true)));

                //the same sentence in every interface, but for how the interface names itself
                foreach ((Func<string, string> Label, string Variable) in new (Func<string, string>, string)[] { (SecretVariableWording.EmailLabel, "CAMPERTRON_EMAIL_PASSWORD"), (SecretVariableWording.NtfyLabel, "CAMPERTRON_NTFY_TOKEN") })
                {
                    Assert.That(new[] { SecretVariableWording.Console, SecretVariableWording.Desktop, SecretVariableWording.Web }.Select(Program_ => Label(Program_).Replace(Program_, "X", StringComparison.Ordinal)).Distinct(),
                        Is.EqualTo(new[] { Variable + " set where X runs" }));
                }

                //never a value: in the window's texts, names and help texts, both editors shown, and after a save
                foreach (bool EmailShown in new[] { true, false })
                {
                    ViewModel.Settings.IsEmailSelected = EmailShown;
                    ViewModel.Settings.IsNtfySelected = !EmailShown;
                    Settle(Window);
                    List<string> Texts = SettingsEditorTests.Exposed(Window);
                    Assert.That(Texts.Count, Is.GreaterThan(100), "the scan saw the window");
                    Assert.That(Texts.Any(T => T.Contains(EmailCanary, StringComparison.Ordinal) || T.Contains(NtfyCanary, StringComparison.Ordinal)), Is.False, "no value of a variable anywhere");
                    Assert.That(Texts.Count(T => T.Contains("set where this desktop app runs: ", StringComparison.Ordinal)), Is.GreaterThanOrEqualTo(1), "the state is text a screen reader is given");
                }
                ViewModel.Settings.IsEmailSelected = true;
                Settle(Window);
                In<TextBox>(Mail, "SmtpServerBox").Text = "other.example.org";
                Settle(Window);
                Assert.That(In<SelectableTextBlock>(Mail, "PreviewText").Text, Does.Not.Contain(EmailCanary).And.Not.Contain(NtfyCanary));
                In<Button>(Mail, "SaveButton").Command!.Execute(null);
                Settle(Window);
                foreach (string File_ in Directory.GetFiles(Folders.Config))
                {
                    Assert.That(File.ReadAllText(File_).Contains(EmailCanary, StringComparison.Ordinal) || File.ReadAllText(File_).Contains(NtfyCanary, StringComparison.Ordinal), Is.False, Path.GetFileName(File_) + ": no value saved");
                }
                Assert.That(Names.Distinct().Order(StringComparer.Ordinal), Is.EqualTo(new[] { "CAMPERTRON_EMAIL_PASSWORD", "CAMPERTRON_NTFY_TOKEN" }), "only these two variables, each only for whether it is set");
            }
            finally
            {
                SmtpPassword.GetEnvironment = OriginalSmtp;
                NtfyToken.GetEnvironment = OriginalNtfy;
            }
        }

        // PS-04: no way to the value. The desktop GUI's own code reaches the two secrets only through VariableIsSet (a yes or
        // a no); nothing of it resolves a password or a token, reads the environment itself, or offers to edit, copy or show
        // the variable. The shared words hold no value either
        [Test]
        public void PS04_TheDesktopGui_AsksOnlyWhetherAVariableIsSet_AndOffersNoWayToItsValue()
        {
            List<string> OfTheState = ReferencedMembers(typeof(DesktopSecretVariables)).Select(C => C.Member).Distinct().ToList();
            Assert.That(OfTheState.Where(M => M.Contains("SmtpPassword::", StringComparison.Ordinal) || M.Contains("NtfyToken::", StringComparison.Ordinal) || M.Contains("PushoverCredentials::", StringComparison.Ordinal)
                    || M.Contains("BearerTokens::", StringComparison.Ordinal) || M.Contains("CredentialSettings::get_VariableIsSet", StringComparison.Ordinal)).Order(StringComparer.Ordinal),
                Is.EqualTo(new[] { "CampertronLibrary.function.Base.NtfyToken::VariableIsSet", "CampertronLibrary.function.Base.SmtpPassword::VariableIsSet", "CampertronLibrary.function.Forms.CredentialSettings::get_VariableIsSet" }));
            Assert.That(OfTheState.Where(M => M.Contains("Environment", StringComparison.Ordinal) || M.Contains("Clipboard", StringComparison.Ordinal) || M.Contains("System.IO.", StringComparison.Ordinal)), Is.Empty);

            Assembly Gui = typeof(MainWindow).Assembly;
            List<(string Type, string Member)> Reaching = Gui.GetTypes().SelectMany(T => ReferencedMembers(T).Select(C => (T.FullName ?? T.Name, C.Member)))
                .Where(C => C.Member.StartsWith("CampertronLibrary.function.Base.SmtpPassword::", StringComparison.Ordinal) || C.Member.StartsWith("CampertronLibrary.function.Base.NtfyToken::", StringComparison.Ordinal) || C.Member.StartsWith("CampertronLibrary.function.Base.PushoverCredentials::", StringComparison.Ordinal)
                    || C.Member.StartsWith("CampertronLibrary.function.Base.BearerTokens::", StringComparison.Ordinal) || C.Member == "CampertronLibrary.function.Forms.CredentialSettings::get_VariableIsSet")
                .Distinct().ToList();
            Assert.That(Reaching.Select(C => C.Type).Distinct(), Is.EqualTo(new[] { typeof(DesktopSecretVariables).FullName }), "one place of the desktop GUI asks");
            Assert.That(Reaching.All(C => C.Member.EndsWith("VariableIsSet", StringComparison.Ordinal)), Is.True);

            string Root = TestContext.CurrentContext.TestDirectory;
            while (!File.Exists(Path.Join(Root, "Campertron.sln")))
            {
                Root = Path.GetDirectoryName(Root)!;
            }
            foreach (string Name in new[] { "EmailSettingsView.axaml", "NtfySettingsView.axaml" })
            {
                string Xaml = File.ReadAllText(Path.Join(Root, "CampertronGUI", "Views", Name));
                string Lines = string.Join("\n", Xaml.Split('\n').Where(L => L.Contains("VariableText", StringComparison.Ordinal) || L.Contains("VariableNote", StringComparison.Ordinal)));
                Assert.That(Regex.Matches(Lines, "<TextBlock ").Count, Is.EqualTo(2), Name + ": two lines of text");
                Assert.That(Lines, Does.Not.Contain("Button").And.Not.Contain("TextBox").And.Not.Contain("Command").And.Not.Contain("Binding "), Name + ": text only, nothing to press or type");
            }
        }

        // ---- PS-09: Revert in the Settings tab ----

        private (MainWindow Window, MainWindowViewModel ViewModel, Control Editor) GeneralEditor()
        {
            var (Window, ViewModel) = ShowWindow();
            ShowSettingsTab(Window);
            Settle(Window);
            return (Window, ViewModel, In<Control>(Named<SettingsView>(Window, "SettingsContent"), "GeneralEditor"));
        }

        private static (bool Save, bool Revert, bool Reload) Offered(Control Editor) =>
            (In<Button>(Editor, "SaveButton").IsEffectivelyEnabled, In<Button>(Editor, "RevertButton").IsEffectivelyEnabled, In<Button>(Editor, "ReloadButton").IsEffectivelyEnabled);

        // PS-09 (characterized by v0.6.0's PR 1, corrected by PR 3, D182). The desktop GUI offers Revert while the editing
        // session has a change, and since PR 3 also while a field holds an entry it refused. A valid edit is a change. An
        // entry the field itself refuses (a word where a number of days belongs) never reaches the session; with nothing else
        // changed Save is not offered, and Revert now is: it puts the saved value back and drops the error, as the
        // interactive console's choice and the web UI's button do (their own tests). Until PR 3 Revert was off in that state
        // and only Reload from disk or typing a value again led out; both still do
        [AvaloniaTest]
        public void Revert_IsOfferedForAValidEdit_AndWhenAnEntryInErrorIsTheOnlyOne_AndPutsTheSavedValueBack()
        {
            var (Window, ViewModel, Editor) = GeneralEditor();
            GeneralSettingsViewModel General = ViewModel.Settings!.General;
            TextBox Interval = In<TextBox>(Editor, "RefreshIntervalBox");
            string Saved = File.ReadAllText(Folders.In("General.yaml"));
            Assert.That(Offered(Editor), Is.EqualTo((false, false, true)), "nothing changed: only Reload");

            // (i) a valid edit
            Interval.Text = "45";
            Settle(Window);
            Assert.That(General.IsDirty, Is.True);
            Assert.That(Offered(Editor), Is.EqualTo((true, true, false)), "a valid edit: Save and Revert, no Reload");
            In<Button>(Editor, "RevertButton").Command!.Execute(null);
            Settle(Window);
            Assert.That((Interval.Text, General.IsDirty), Is.EqualTo(("30", false)));
            Assert.That(In<TextBlock>(Editor, "StatusText").Text, Is.EqualTo("Your changes to General.yaml were reverted."));

            // (ii) an entry in error as the only entry
            Interval.Text = "about a week";
            Settle(Window);
            Assert.That(General.RefreshInterval.MessageText, Is.EqualTo("Error: Enter a number of days, such as 30 or 7.5."));
            Assert.That(General.IsDirty, Is.False, "the entry never reached the editing session");
            Assert.That(General.RevertCommand.CanExecute(null), Is.True);
            Assert.That(Offered(Editor), Is.EqualTo((false, true, true)), "no Save; Revert for the entry, and Reload from disk as before");
            Assert.That(Interval.Text, Is.EqualTo("about a week"), "the entry stays in its box until then");
            In<Button>(Editor, "RevertButton").Command!.Execute(null);
            Settle(Window);
            Assert.That((Interval.Text, General.RefreshInterval.MessageText, General.RefreshInterval.IsError), Is.EqualTo(("30", string.Empty, false)), "Revert puts the saved value back and drops the error");
            Assert.That(In<TextBlock>(Editor, "StatusText").Text, Is.EqualTo("Your changes to General.yaml were reverted."));
            Assert.That(Offered(Editor), Is.EqualTo((false, false, true)), "and nothing is left to revert");

            // the two other ways out the window has, as before: Reload from disk, or typing a value again
            Interval.Text = "about a week";
            Settle(Window);
            In<Button>(Editor, "ReloadButton").Command!.Execute(null);
            Settle(Window);
            Assert.That((Interval.Text, General.RefreshInterval.MessageText), Is.EqualTo(("30", string.Empty)), "Reload puts the saved value back and drops the error");
            Assert.That(In<TextBlock>(Editor, "StatusText").Text, Is.EqualTo("Reloaded General.yaml."));
            Interval.Text = "about a week";
            Settle(Window);
            Interval.Text = "30";
            Settle(Window);
            Assert.That((General.RefreshInterval.IsError, General.IsDirty), Is.EqualTo((false, false)), "or the saved value typed again");

            // an entry in error beside a valid edit: Revert is offered (for the edit) and takes both away
            In<CheckBox>(Editor, "AutoRefreshCheckBox").IsChecked = true;
            Interval.Text = "about a week";
            Settle(Window);
            Assert.That(Offered(Editor), Is.EqualTo((false, true, false)), "Revert for the other change; Save is blocked by the error");
            In<Button>(Editor, "RevertButton").Command!.Execute(null);
            Settle(Window);
            Assert.That((Interval.Text, In<CheckBox>(Editor, "AutoRefreshCheckBox").IsChecked, General.RefreshInterval.IsError), Is.EqualTo(("30", (bool?)false, false)));
            Assert.That(File.ReadAllText(Folders.In("General.yaml")), Is.EqualTo(Saved), "nothing of this was written");
        }

        // PS-09: Revert follows what the person typed here only (the session's changes, and since PR 3 an entry a field
        // refused), whatever the saved file's own state; none of the states below changed with PR 3.
        // (iii) A saved file with a problem and no edit: a file Campertron can't read as settings is not editable and offers
        // only Reload from disk; a file with a value its validation refuses shows the problem at its field and offers only
        // Reload: in neither is there anything to revert. (iv) A change by another program with no edit here: the form follows
        // the file, still nothing to revert. With an edit here it is a conflict: Revert stays offered and drops the edit, but
        // the conflict card stays and the form keeps the version it had before the other program's change, until Reload from
        // disk (then offered) reads the file
        [AvaloniaTest]
        public void Revert_FollowsOnlyTheSessionsChanges_WhateverTheSavedFilesProblems_OrAChangeByAnotherProgram()
        {
            Folders.Write("General.yaml", "outputTo: Console\nrefreshRidbDataDayInterval: 30\nlastRidbDataRefresh: 2026-01-01T00:00:00.0000000Z\nautoRefresh: maybe\n");
            string Email = File.ReadAllText(Folders.In("Email.yaml"));
            Folders.Write("Email.yaml", Email.Replace("smtpPort: 587", "smtpPort: 70000"));
            var (Window, ViewModel, Editor) = GeneralEditor();

            // (iii) a saved General.yaml that can't be read as settings: nothing can be edited, so nothing can be reverted
            GeneralSettingsViewModel General = ViewModel.Settings!.General;
            Assert.That((General.IsEditable, General.IsDirty), Is.EqualTo((false, false)));
            Assert.That(General.AutoRefresh.MessageText, Is.EqualTo("Error: autoRefresh must be true or false."));
            Assert.That(Offered(Editor), Is.EqualTo((false, false, true)), "only Reload from disk");
            Assert.That(In<Button>(Editor, "StateReloadButton").IsEffectivelyEnabled, Is.True, "also beside the reason the file can't be edited here");

            // (iii) a saved Email.yaml with a value the validation refuses: editable, its problem at its field, nothing to revert
            ViewModel.Settings.IsEmailSelected = true;
            Settle(Window);
            Control Mail = In<Control>(Named<SettingsView>(Window, "SettingsContent"), "EmailEditor");
            EmailSettingsViewModel Form = ViewModel.Settings.Email;
            Assert.That((Form.IsEditable, Form.IsDirty), Is.EqualTo((true, false)));
            Assert.That(Form.SmtpPort.MessageText, Is.EqualTo("Error: smtpPort is not between 1 and 65535."));
            Assert.That(Offered(Mail), Is.EqualTo((false, false, true)), "the saved file's own problem is no change: no Save, no Revert");

            // (iv) another program changes the file, nothing edited here: the form follows it
            Folders.Write("Email.yaml", Email.Replace("smtpPort: 587", "smtpPort: 2525"));
            ViewModel.Settings.CheckForExternalChanges();
            Settle(Window);
            Assert.That(In<TextBox>(Mail, "SmtpPortBox").Text, Is.EqualTo("2525"));
            Assert.That(In<TextBlock>(Mail, "StatusText").Text, Is.EqualTo("Email.yaml was changed on disk and has been reloaded."));
            Assert.That(Offered(Mail), Is.EqualTo((false, false, true)), "still nothing to revert");

            // (iv) another program changes the file while it is edited here: a conflict
            In<TextBox>(Mail, "SmtpServerBox").Text = "other.example.org";
            Settle(Window);
            Assert.That(Offered(Mail), Is.EqualTo((true, true, false)));
            string Theirs = Email.Replace("smtpPort: 587", "smtpPort: 465");
            Folders.Write("Email.yaml", Theirs);
            ViewModel.Settings.CheckForExternalChanges();
            Settle(Window);
            Assert.That(In<Border>(Mail, "ConflictCard").IsVisible, Is.True);
            Assert.That(Offered(Mail), Is.EqualTo((false, true, false)), "Revert stays offered in a conflict; Save and Reload do not");
            In<Button>(Mail, "RevertButton").Command!.Execute(null);
            Settle(Window);
            Assert.That((Form.IsDirty, In<TextBox>(Mail, "SmtpServerBox").Text), Is.EqualTo((false, "smtp.example.com")), "the edit is dropped");
            Assert.That(In<TextBlock>(Mail, "StatusText").Text, Is.EqualTo("Your changes to Email.yaml were reverted."));
            Assert.That((Form.HasConflict, In<Border>(Mail, "ConflictCard").IsVisible), Is.EqualTo((true, true)), "today the conflict stays, though nothing of this person's is left in it");
            Assert.That(In<TextBox>(Mail, "SmtpPortBox").Text, Is.EqualTo("2525"), "and the form keeps the version from before the other program's change");
            Assert.That(Offered(Mail), Is.EqualTo((false, false, true)), "Reload from disk is offered again");
            In<Button>(Mail, "ReloadButton").Command!.Execute(null);
            Settle(Window);
            Assert.That((Form.HasConflict, In<Border>(Mail, "ConflictCard").IsVisible, In<TextBox>(Mail, "SmtpPortBox").Text), Is.EqualTo((false, false, "465")), "which reads the file as it is now");
            Assert.That(File.ReadAllText(Folders.In("Email.yaml")), Is.EqualTo(Theirs), "nothing of this was written");
        }

        // ---- the scenario every interface is given: one manual search ----

        // every sentence a search's rows say, as the shared layer gives them
        private static List<string> RowSentences(IEnumerable<ResultRow> Rows)
        {
            var All = new List<string>();
            foreach (ResultRow Row in Rows)
            {
                switch (Row)
                {
                    case ResultAcrossStayRow Stay:
                        All.Add(Stay.Text);
                        All.Add(Stay.EveryNightText);
                        break;
                    case ResultDateRow Night:
                        All.Add(Night.Text);
                        break;
                    case ResultOpeningRow Opening:
                        All.Add(Opening.Title);
                        break;
                }
            }
            return All.Where(Text => Text.Length > 0).Distinct(StringComparer.Ordinal).ToList();
        }

        // The shared scenario (CampertronParity.ParityRun: a stay across campsites, a stay at one campsite, a month
        // recreation.gov answers with an error three times, and a campsite the campground data does not have) run as a manual
        // search from the Results tab. Everything the shared layer says of that run (the anchor: the same search through
        // the library's CampsiteSearch and ResultsOutcome, which the interactive console's and the web UI's tests are held
        // to as well) is shown in the tab, sentence for sentence: the summary, the campground-data warning, the search's
        // state, counts and months, the month's error and every row. The unmatched campsite's ID is nowhere. A manual
        // search writes nothing into the settings folder, sends nothing and leaves no history
        [AvaloniaTest]
        public void TheSharedManualSearch_ThroughTheResultsTab_ShowsEverySentenceOfTheSharedLayer_AndWritesNothing()
        {
            Folders.Write(ParityRun.SearchFile, ParityRun.SearchText());
            ParityRun.WriteCampground(Folders.Cache);
            var (Window, ViewModel) = ShowWindow(new ResultsSeams { Options = ParityRun.Options(), Delay = Timers.Once, Ticker = Timers.Every, Time = Time });
            Tabs(Window).SelectedIndex = MainWindow.ResultsTabIndex;
            Resize(Window, 1600, 2400);
            Settle(Window);
            ResultsViewModel Results = ViewModel.Results!;
            Assert.That(Results.Searches.Select(S => S.FileName), Is.EqualTo(new[] { ParityRun.SearchFile }));
            Dictionary<string, string> Before = Fingerprint(Folders.Config);
            ResultsTestHelpers.Run(Results);
            Settle(Window);
            Dictionary<string, string> After = Fingerprint(Folders.Config);

            ResultsOutcome Anchor = ParityRun.Anchor(Folders.Config, Folders.Cache);
            List<string> Sentences = ParityRun.Sentences(Anchor);
            Assert.That(Sentences, Has.Count.GreaterThanOrEqualTo(15), "the anchor says the summary, the warning, the search's state, counts, months and error, and its rows");
            List<string> Said = Shown(Named<ResultsView>(Window, "ResultsContent"));
            Assert.That(Sentences.Where(S => !Said.Any(T => T.Contains(S, StringComparison.Ordinal))), Is.Empty, "every sentence of the shared layer is shown, word for word");
            Assert.That(Results.RunStatus, Is.EqualTo(Anchor.Status), "the same end");
            Assert.That(Results.RunSummary, Is.EqualTo(Anchor.Summary));
            Assert.That(Results.RunIssueLines, Is.EqualTo(Anchor.IssueLines));
            Assert.That(RowSentences(Results.SelectedRows), Is.EqualTo(RowSentences(Anchor.Searches.Single().Rows)), "the same rows in the same order");
            Assert.That(Shown(Window).Where(T => T.Contains(ParityRun.Stranger, StringComparison.Ordinal)), Is.Empty, "the campsite the campground data lacks is counted, never shown");
            Assert.That(After, Is.EqualTo(Before), "a manual search writes nothing into the settings folder");
            Assert.That(Directory.Exists(Folders.In("Camp.History")), Is.False, "no history");
            Assert.That((Emails.Count, Published.Count), Is.EqualTo((0, 0)), "nothing sent");
            Assert.That(ViewModel.Monitoring!.Controller.View().Generation, Is.Zero, "no monitoring");
        }

        // ---- the scenario every interface is given: one monitoring check ----

        // what recreation.gov's heavy-traffic page is to the monitoring's requests (the GUI suite answers the monitoring in
        // memory with a body only, status 200: the scenario's own HTTP 503 can't be given here, so the month that is not
        // checked fails for this reason instead; the bound is the same three requests)
        private const string HeavyTraffic = "{\"message\":\"We are currently experiencing heavy traffic on our site. Please try again.\"}";

        // PS-03. One check of the desktop GUI's monitoring over the shared scenario's search and answers. The Monitoring tab
        // shows the check's summary with its new openings and the sent email, that one month was not checked and why, and
        // the campground-data warning; the search's own line says some months were not checked; the rows are the manual
        // search's rows (a first check: every opening is new). It does not name the month (the Results tab does; the month
        // travels with the check's report, never as the service's warning text, which names the search first). Once the
        // check has ended, no notice of a request tried again is left: that notice lasts while its check searches (the next
        // test), and this search has no note about its dates and no marker to warn of
        [AvaloniaTest]
        public void TheSharedMonitoringCheck_ThroughTheMonitoringTab_ShowsItsSummaryAndTheMonthNotChecked_AndNoNoticeIsLeftOnceTheCheckHasEnded()
        {
            Folders.Write(ParityRun.SearchFile, ParityRun.SearchText());
            ParityRun.WriteCampground(Folders.Cache);
            ResultSearchViewModel Manual = ParityRun.Anchor(Folders.Config, Folders.Cache).Searches.Single();
            Answer = Url => ParityRun.MonthOf(Url) == ParityRun.MonthA ? ParityRun.MonthABody() : HeavyTraffic;
            var (Window, ViewModel) = ShowWindow();
            ShowMonitoringTab(Window);
            Resize(Window, 1600, 2400);
            MonitoringViewModel Tab = ViewModel.MonitoringTab!;
            Press(InTab<Button>(Window, "StartMonitoringButton").Command!);
            Waited.Await();
            Waiting(ViewModel);
            Tab.Update();
            Settle(Window);
            try
            {
                List<string> Said = Shown(TabView(Window));
                string All = string.Join("\n", Said);
                string NotMatched = "1 campsite in recreation.gov's answers for " + ParityRun.CampgroundName + " could not be matched to Campertron's campground data, so its availability is not shown. "
                    + "Refreshing the campground data may add it.";

                // the check's requests: the month that answers once, the other three times and no more
                Assert.That(Requested.Count(Url => ParityRun.MonthOf(Url) == ParityRun.MonthA), Is.EqualTo(1));
                Assert.That(Requested.Count(Url => ParityRun.MonthOf(Url) == ParityRun.MonthB), Is.EqualTo(3), "bounded: three requests, so two retries, each with the service's notice");

                // shown: the summary, with the month not checked and the campground-data warning
                Assert.That(Tab.CheckSummary, Is.EqualTo("Check 1 at 2026-11-26 09:30: 1 search, 4 new openings; 1 of 1 email sent. 1 month was not checked (recreation.gov reported heavy traffic). " + NotMatched));
                Assert.That(Said, Does.Contain(Tab.CheckSummary), "in the tab's words");
                Assert.That(InTab<TextBlock>(Window, "CheckSummaryText").IsEffectivelyVisible, Is.True);
                // shown: the search, marked as incomplete in its own line, and its openings as the manual search has them
                ResultSearchViewModel Search = Tab.CheckSearches.Single();
                Assert.That(MonitoringWording.SearchLabel(Search), Is.EqualTo(ParityRun.SearchName + " · " + Manual.CountsText + " · some months were not checked"));
                Assert.That(Said, Does.Contain(Manual.CountsText));
                Assert.That(RowSentences(Tab.SelectedRows), Is.EqualTo(RowSentences(Manual.Rows)), "a first check: every opening is new, the manual search's rows");
                Assert.That(RowSentences(Manual.Rows).Where(S => !Said.Any(T => T.Contains(S, StringComparison.Ordinal))), Is.Empty, "each of them on the screen");
                Assert.That(Shown(Window).Where(T => T.Contains(ParityRun.Stranger, StringComparison.Ordinal)), Is.Empty, "the unmatched campsite is counted, never shown");

                // not shown: which month, the search's own state and month sentences, and nothing of a request tried again any more
                // the month as the shared layer writes it (the computer's own year and month pattern), never a spelling of the test's
                string MonthB = ResultText.Month(ParityRun.MonthB);
                Assert.That(Search.MonthsText, Does.Contain("Not checked: " + MonthB), "the check's report has the month");
                Assert.That(All, Does.Not.Contain(MonthB), "the tab does not name it");
                Assert.That(All, Does.Not.Contain(Search.StatusText).And.Not.Contain("Months checked"), "nor the search's state and months as the Results tab shows them");
                Assert.That(All, Does.Not.Contain("retrying").And.Not.Contain("Heavy traffic at recreation.gov"), "no notice of a retry is left: the check has ended");
                Assert.That((Tab.IsRetrying, Tab.HasStartNotes), Is.EqualTo((false, false)), "nothing was said of this search's dates, and nothing is tried again now");
                Assert.That(Said.Where(T => T.StartsWith("\"" + ParityRun.SearchName + "\":", StringComparison.Ordinal)), Is.Empty, "nor the service's warning for the month, which names the search first");
                Assert.That((Tab.Notice, Tab.FailureText), Is.EqualTo(((string?)null, (string?)null)), "and nothing else stands in for them");

                // the check itself is as the monitoring's always: one email, its openings recorded
                Assert.That(Emails, Has.Count.EqualTo(1));
                Assert.That(Markers(), Is.Not.Empty, "the delivered openings are in Camp.History");
                Assert.That(ViewModel.Monitoring!.Controller.View().Phase, Is.EqualTo(MonitoringControlPhase.Running), "an incomplete check does not end the monitoring");
            }
            finally
            {
                Press(InTab<Button>(Window, "StopMonitoringButton").Command!);
                Ended(ViewModel);
            }
            Assert.That(LockIsHeld(), Is.False);
        }
        // PS-03 (v0.6.0's PR 2). What the unattended monitoring writes as warnings and the desktop GUI did not show, over the
        // shared scenario's two searches (one whose dates hold a word that is no date) and a Camp.History marker that
        // cannot be removed. In the Monitoring tab's status, as warnings in words: the start's note about the search's dates,
        // for as long as this start is shown; and, while the check searches and a request is tried again, one notice of
        // it (the service's own sentence with its time and the count of further attempts; a polite live region), gone when
        // the check has reported. With the check: the marker that could not be removed, last in its summary. Nothing of
        // the check itself changes
        [AvaloniaTest]
        public void TheMonitoringTab_ShowsTheStartsDatesNote_TheRequestTriedAgainWhileItsCheckSearches_AndTheMarkerWithTheCheck()
        {
            Folders.Write(ParityRun.SearchFile, ParityRun.SearchText());
            Folders.Write(ParityRun.DatesFile, ParityRun.DatesSearchText());
            string Marker = ParityRun.KeepAMarker(Folders.Config);
            ParityRun.WriteCampground(Folders.Cache);
            string MonthB = ResultText.Month(ParityRun.MonthB);
            using var Third = new ManualResetEventSlim(false);
            using var Go = new ManualResetEventSlim(false);
            Gates.Add(Go);
            int Asked = 0;
            Answer = Url =>
            {
                if (ParityRun.MonthOf(Url) == ParityRun.MonthA)
                {
                    return ParityRun.MonthABody();
                }
                //the third request of the month that is tried again waits, so the window can be looked at meanwhile
                if (Interlocked.Increment(ref Asked) == 3)
                {
                    Third.Set();
                    Go.Wait(Long);
                }
                return HeavyTraffic;
            };
            var (Window, ViewModel) = ShowWindow();
            ShowMonitoringTab(Window);
            Resize(Window, 1600, 2400);
            MonitoringViewModel Tab = ViewModel.MonitoringTab!;
            Press(InTab<Button>(Window, "StartMonitoringButton").Command!);
            try
            {
                WaitUntil(() => Third.IsSet, () => "the month was not asked for a third time");
                Tab.Update();
                Settle(Window);

                // while the check searches: the start's note and the notice of the request that is tried again
                TextBlock Notes = InTab<TextBlock>(Window, "MonitoringStartNotesText");
                TextBlock Retrying = InTab<TextBlock>(Window, "MonitoringRetryingText");
                Assert.That((Notes.IsEffectivelyVisible, Notes.Text), Is.EqualTo((true, ParityRun.DateNote)));
                Assert.That(Retrying.IsEffectivelyVisible, Is.True);
                Assert.That(Retrying.Text, Does.StartWith("Trying again. At 2026-11-26 09:30: Heavy traffic at recreation.gov (" + ParityRun.CampgroundName + ", " + MonthB + "); retrying in ")
                    .And.EndWith(" 2 further attempts in this check so far."), "one notice: the latest, with the count");
                Assert.That(AutomationProperties.GetLiveSetting(Retrying), Is.EqualTo(AutomationLiveSetting.Polite), "a screen reader hears it");
                foreach (TextBlock Block in new[] { Notes, Retrying })
                {
                    Assert.That(Block.GetVisualAncestors().OfType<SeverityBlock>().First().Severity, Is.EqualTo(MessageSeverity.Warning), Block.Name + ": a warning in words and shape (ER-35)");
                }
                Assert.That(Tab.CheckSummary, Is.Null.Or.Empty, "the check has not reported yet");

                Go.Set();
                Waited.Await();
                Waiting(ViewModel);
                Tab.Update();
                Settle(Window);

                // the check has reported: nothing is tried again; the start's note stays; the marker is said with the check
                Assert.That((Tab.IsRetrying, Retrying.IsEffectivelyVisible), Is.EqualTo((false, false)), "the notice lasted only while the check searched");
                Assert.That((Notes.IsEffectivelyVisible, Notes.Text), Is.EqualTo((true, ParityRun.DateNote)), "the start's note lasts with the start");
                Assert.That(Tab.CheckSummary, Does.StartWith("Check 1 at 2026-11-26 09:30: 2 searches, 5 new openings; 2 of 2 emails sent. 1 month was not checked (recreation.gov reported heavy traffic). ")
                    .And.EndWith(" Camp.History: 1 marker of notified openings that are no longer available could not be removed; those openings are not notified again until a later check removes them."));
                Assert.That(InTab<TextBlock>(Window, "CheckSummaryText").Text, Is.EqualTo(Tab.CheckSummary));
                List<string> Said = Shown(TabView(Window));
                Assert.That(Said.Where(T => T.Contains("retrying", StringComparison.Ordinal)), Is.Empty);
                Assert.That(Shown(Window).Where(T => T.Contains(ParityRun.Stranger, StringComparison.Ordinal) || T.Contains(Folders.Config, StringComparison.Ordinal)), Is.Empty, "no campsite ID, no folder");

                // the check itself is as the monitoring's always
                Assert.That(Requested.Count(Url => ParityRun.MonthOf(Url) == ParityRun.MonthB), Is.EqualTo(3), "bounded: three requests");
                Assert.That(Emails, Has.Count.EqualTo(2));
                Assert.That(File.Exists(Path.Join(Marker, "kept.txt")), Is.True, "the marker is kept, as the warning says");
                Assert.That(ViewModel.Monitoring!.Controller.View().Phase, Is.EqualTo(MonitoringControlPhase.Running));
            }
            finally
            {
                Go.Set();
                Press(InTab<Button>(Window, "StopMonitoringButton").Command!);
                Ended(ViewModel);
            }
            Assert.That(LockIsHeld(), Is.False);
        }

        // ---- PS-12: the words of the actions the later corrections touch ----

        // The settings files' actions are named by the same words in the desktop GUI as in the interactive console, though
        // each interface writes them for itself (the window's buttons in XAML, the console's choices in its own wording): Save,
        // Revert changes, Reload from disk. A difference would name one action two ways
        [AvaloniaTest]
        public void TheSettingsActions_AreNamedByTheSameWordsAsTheInteractiveConsoles()
        {
            var (Window, _, Editor) = GeneralEditor();
            Assert.That((In<Button>(Editor, "SaveButton").Content, In<Button>(Editor, "RevertButton").Content, In<Button>(Editor, "ReloadButton").Content),
                Is.EqualTo(((object)InteractiveSettingsWording.Save, (object)InteractiveSettingsWording.Revert, (object)InteractiveSettingsWording.Reload)));
            Assert.That((InteractiveSettingsWording.Save, InteractiveSettingsWording.Revert, InteractiveSettingsWording.Reload), Is.EqualTo(("Save", "Revert changes", "Reload from disk")));
        }
    }
}
