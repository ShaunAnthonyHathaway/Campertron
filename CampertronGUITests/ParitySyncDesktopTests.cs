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
    // on purpose (PR 2: the automatic refresh at the start and the monitoring's warnings; PR 3: Revert); it is then changed
    // with that pull request, not weakened here. Nothing is refreshed or downloaded: the start's loader is the test's (as
    // StartupTests'), recreation.gov is answered in memory and an email is recorded, never sent (DesktopMonitoringTestBase).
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

        // PS-02, characterization (v0.6.0's PR 2 makes the start's automatic refresh visible). The desktop GUI's start runs
        // Load.GetConfig on a worker, and that call is what refreshes the campground data when autoRefresh is on and the
        // interval has passed (the unit suite pins Load's own decision). Whatever that call does, and however long, the
        // window says one thing: "Preparing campground data…" with an indeterminate bar and the first start's sentence about
        // unpacking. It names no refresh and no download, shows no progress of one and offers no action at all: nothing to
        // cancel, stop or retry. The tabs are not there. StartupTests.WhilePreparing_ShowsProgress_HidesTheTabs_AndRunsNoDatabaseQuery
        // pins the card and the hidden tabs; this adds what a person waiting for a refresh is, and is not, told and offered
        [AvaloniaTest]
        public void WhileTheStartsLoaderRuns_TheWindowSaysOnlyPreparing_NamesNoRefresh_AndOffersNothingToCancel()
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
                "today the window names no refresh and no download while its start may be running one");
            Assert.That(Named<ProgressBar>(Status, "PreparingProgress").IsIndeterminate, Is.True, "no progress of a refresh: a bar without a value");
            Assert.That(Window.GetVisualDescendants().OfType<Button>().Where(B => B.IsEffectivelyVisible), Is.Empty, "no action at all: nothing cancels or stops what the start does");
            Assert.That(Named<TabControl>(Window, "MainTabControl").IsVisible, Is.False, "no tab can be used meanwhile");
            Assert.That(ViewModel.Retry(), Is.False, "nor is another attempt started while one runs");
            Assert.That(ViewModel.HoldsClose(true), Is.False, "the window's close is not held: closing it is the only way out");
            Assert.That(Fingerprint(Folders.Config), Is.EqualTo(Before), "the window writes nothing while it waits");

            Gate.Set();
            WaitForState(ViewModel, StartupState.Ready);
            Assert.That(Named<TabControl>(Window, "MainTabControl").IsVisible, Is.True, "a loader that completes: started as always");
            Assert.That(ViewModel.Monitoring!.Controller.View().Generation, Is.Zero, "and nothing monitors by itself");
        }

        // PS-02, characterization (v0.6.0's PR 2: a failed automatic refresh no longer fails the desktop GUI's start). A
        // failure of the automatic refresh reaches the start as the exception Load.GetConfig rethrows (the console's refresh
        // rethrows the service's error for a failed download). Today that is a failed start like any other: no tabs, though
        // the installed campground data is there and untouched; the card's heading and advice speak of a settings file that
        // can't be read, not of a refresh; Try again runs the loader, and so the refresh, again
        [AvaloniaTest]
        public void ALoaderThatFailsAsAFailedAutomaticRefreshWould_FailsTheStart_WithoutTabs_ThoughTheInstalledDataIsUntouched()
        {
            const string Failure = "No such host is known. (ridb.recreation.gov.invalid:443)";
            int Calls = 0;
            InstallCampgroundData();
            Dictionary<string, string> Before = Fingerprint(Folders.Config);
            var (Window, ViewModel) = Start(() =>
            {
                if (Interlocked.Increment(ref Calls) == 1)
                {
                    throw new HttpRequestException(Failure);
                }
                return Loaded();
            });
            WaitForState(ViewModel, StartupState.Failed);
            Window.UpdateLayout();

            Assert.That(ViewModel.ErrorMessage, Is.EqualTo(Failure), "the exception's own message");
            Assert.That(ViewModel.ReactiveViewModel, Is.Null);
            Assert.That(Named<TabControl>(Window, "MainTabControl").IsVisible, Is.False, "no tabs: the start failed");
            Assert.That((ViewModel.Settings, ViewModel.Searches, ViewModel.Results, ViewModel.Monitoring), Is.EqualTo(((object?)null, (object?)null, (object?)null, (object?)null)),
                "nothing of the application is made, though the installed data could serve it");
            StartupStatusView Status = Named<StartupStatusView>(Window, "StartupStatus");
            Assert.That(Named<TextBlock>(Status, "ErrorHeading").Text, Is.EqualTo("Campertron couldn't prepare its campground data"));
            Assert.That(Named<TextBlock>(Status, "ErrorAdviceText").Text, Does.StartWith("This usually means that a settings file in this folder, General.yaml or Email.yaml, can't be read."),
                "the advice is the settings files': it names no refresh");
            Assert.That(Shown(Window).Where(T => T.Contains("refresh", StringComparison.OrdinalIgnoreCase)), Is.Empty);
            Assert.That(File.Exists(Folders.In("RecreationDotOrg.db")), Is.True);
            Assert.That(Fingerprint(Folders.Config), Is.EqualTo(Before), "the installed campground data and the settings files are as they were");

            // Try again is the whole start again: the loader, and with it whatever it refreshes
            Assert.That(ViewModel.Retry(), Is.True);
            WaitForState(ViewModel, StartupState.Ready);
            Assert.That(Volatile.Read(ref Calls), Is.EqualTo(2));
            Assert.That(Named<TabControl>(Window, "MainTabControl").IsVisible, Is.True);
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

        // PS-09, characterization (v0.6.0's PR 3). The desktop GUI offers Revert only while the editing session has a change.
        // A valid edit is one. An entry the field itself refuses (a word where a number of days belongs) never reaches the
        // session, so with nothing else changed Revert is NOT offered, and neither is Save: the entry and its error stay
        // until the person types a value again or chooses Reload from disk, which is offered and puts the saved value back.
        // The interactive console offers Revert in that state and the web UI always runs it (their own tests)
        [AvaloniaTest]
        public void Revert_IsOfferedForAValidEdit_ButNotWhenAnEntryInErrorIsTheOnlyOne_WhereReloadPutsTheSavedValueBack()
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
            Assert.That(General.RevertCommand.CanExecute(null), Is.False);
            Assert.That(Offered(Editor), Is.EqualTo((false, false, true)), "no Save and no Revert: only Reload from disk");
            Assert.That(Interval.Text, Is.EqualTo("about a week"), "the entry stays in its box");

            // the two ways out the window has: Reload from disk, or typing a value again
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

        // PS-09, characterization: Revert follows the editing session's changes only, whatever the saved file's own state.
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

        // PS-03, characterization (v0.6.0's PR 2 shows the monitoring's warnings in the desktop GUI and the web UI). One check
        // of the desktop GUI's monitoring over the shared scenario's search and answers. The Monitoring tab shows the check's
        // summary with its new openings and the sent email, that one month was not checked and why, and the campground-data
        // warning; the search's own line says some months were not checked; the rows are the manual search's rows (a first
        // check: every opening is new). What it does NOT show: which month was not checked (the Results tab names it), and
        // any warning the monitoring service raises while it checks: its notice before each retry ("…; retrying in …")
        // and its warning that names the month. The desktop's controller takes the check's report and the deliveries only;
        // a warning event has no place in it, so the person sees none of their words (the console prints them)
        [AvaloniaTest]
        public void TheSharedMonitoringCheck_ThroughTheMonitoringTab_ShowsItsSummaryAndTheMonthNotChecked_ButNoneOfTheServicesWarnings()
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

                // not shown: which month, the search's own state and month sentences, and every warning of the service
                // the month as the shared layer writes it (the computer's own year and month pattern), never a spelling of the test's
                string MonthB = ResultText.Month(ParityRun.MonthB);
                Assert.That(Search.MonthsText, Does.Contain("Not checked: " + MonthB), "the check's report has the month");
                Assert.That(All, Does.Not.Contain(MonthB), "the tab does not name it");
                Assert.That(All, Does.Not.Contain(Search.StatusText).And.Not.Contain("Months checked"), "nor the search's state and months as the Results tab shows them");
                Assert.That(All, Does.Not.Contain("retrying").And.Not.Contain("Heavy traffic at recreation.gov"), "no notice of a retry");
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
