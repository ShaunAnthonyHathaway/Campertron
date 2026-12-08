using System.Collections.Concurrent;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.RecDotOrg.data;
using CampertronLibrary.function.RecDotOrg.monitoring;
using CampertronLibrary.function.RecDotOrg.search;
using CampertronParity;

namespace CampertronUnitTests.function.RecDotOrg.monitoring
{
    // v0.6.0's PR 1 (Parity Sync; the audit's PS-03): what a monitoring's check says as a warning, and how much of it a host
    // of the shared controller is given, as it is today. One check of the cross-interface scenario (ParityRun: a month that
    // is not checked after the bounded requests, a campsite the campground data does not have) with a search whose dates
    // hold a word that is no date and a Camp.History marker that cannot be removed raises five kinds of warning:
    //   1. the search's dates, at the start;
    //   2. a request that is tried again, before each further attempt;
    //   3. a month that was not checked, for each search that needed it;
    //   4. the campsites the campground data does not have;
    //   5. the Camp.History marker that could not be removed.
    // The unattended monitoring's console adapter writes every one of them. The shared controller, which the interactive
    // console, the desktop GUI and the web UI host, kept the check's report only until v0.6.0's PR 2: 3 and 4 reached a host
    // through it (as the check's months and its sentence), while 1, 2 and 5 were raised and never kept.
    // Since v0.6.0's PR 2 each warning says what it is about (MonitoringWarningKind) and the controller keeps what lasts of
    // 1, 2 and 5 for its hosts: the start's notes about its searches' dates with the start (bounded in length and number),
    // the one notice of a request that is tried again while its check searches, and the marker's warning with the check's
    // report. Nothing of a check, a send, the history or the monitoring's lifetime is changed by it, and the console
    // adapter writes what it always wrote.
    public class MonitoringWarningPropagationTests : MonitoringTestBase
    {
        private static string MonthB => ResultText.Month(ParityRun.MonthB);
        private static readonly string NotMatched = "1 campsite in recreation.gov's answers for " + ParityRun.CampgroundName +
            " could not be matched to Campertron's campground data, so its availability is not shown. Refreshing the campground data may add it.";
        private string Marker = string.Empty;
        private readonly List<MonitoringController> Controllers = new();

        [SetUp]
        public void Scenario()
        {
            ParityRun.WriteCampground(CachePath);
            File.WriteAllText(Path.Join(ConfigPath, ParityRun.SearchFile), ParityRun.SearchText());
            File.WriteAllText(Path.Join(ConfigPath, ParityRun.DatesFile), ParityRun.DatesSearchText());
            Marker = ParityRun.KeepAMarker(ConfigPath);
        }

        [TearDown]
        public void StopTheControllers()
        {
            foreach (MonitoringController Controller in Controllers)
            {
                Controller.Shutdown();
            }
            Controllers.Clear();
        }

        // one check through the service itself, its requests answered as ParityRun answers them (HTTP 503 for the month after
        // the answered one) and the waits before another attempt taking no time
        private List<MonitoringEvent> OneCheck()
        {
            Recorder Run = NewService(CheckWait: (Delay, Token) => { }, Requests: new SearchHostOptions { Transport = ParityRun.Send });
            MonitoringStartResult Start = Run.Service.Start(Settings());
            Assert.That(Start.Started, Is.True, Start.Problem + ": " + string.Join(" | ", Start.Lines) + " " + Start.Error);
            Run.AwaitWaits(1);
            Assert.That(Run.Service.Stop().State, Is.EqualTo(MonitoringState.Stopped));
            return Run.Events.ToList();
        }

        [Test]
        public void OneCheck_RaisesTheFiveKindsOfWarning_InTheirOrder_AndItsReportCarriesOnlyTheMonthsAndTheCampsitesNotMatched()
        {
            List<MonitoringEvent> Events = OneCheck();

            List<string> Warnings = Events.Where(E => E.Kind == MonitoringEventKind.Warning).Select(E => E.Text!).ToList();
            Assert.That(Warnings, Has.Count.EqualTo(6));
            Assert.That(Warnings[0], Is.EqualTo(ParityRun.DateNote), "1. the search's dates");
            Assert.That(Warnings.Skip(1).Take(2), Is.EqualTo(new[]
            {
                "the request to recreation.gov for " + ParityRun.CampgroundName + ", " + MonthB + " failed (attempt 1: recreation.gov answered with an error, HTTP 503); retrying in 30 seconds.",
                "the request to recreation.gov for " + ParityRun.CampgroundName + ", " + MonthB + " failed (attempt 2: recreation.gov answered with an error, HTTP 503); retrying in 30 seconds."
            }), "2. a request that is tried again: before the second and the third request, none after the third");
            Assert.That(Warnings[3], Is.EqualTo("\"" + ParityRun.SearchName + "\": recreation.gov answered with an error, so this month was not checked. ("
                + ParityRun.CampgroundName + ", " + MonthB + ", HTTP 503, 3 requests)"), "3. the month that was not checked, for the search that needed it");
            Assert.That(Warnings[4], Is.EqualTo(NotMatched), "4. the campsite the campground data does not have");
            Assert.That(Warnings[5], Is.EqualTo(NotificationHistory.NotRemovedText(1)), "5. the marker that could not be removed");
            //since v0.6.0's PR 2 each warning says what it is about, so a host can tell a lasting note from a notice of the moment
            Assert.That(Events.Where(E => E.Kind == MonitoringEventKind.Warning).Select(E => E.Warning), Is.EqualTo(new[]
            {
                MonitoringWarningKind.SearchDates, MonitoringWarningKind.Retrying, MonitoringWarningKind.Retrying, MonitoringWarningKind.MonthNotChecked,
                MonitoringWarningKind.CampsitesNotMatched, MonitoringWarningKind.HistoryNotRemoved
            }));
            Assert.That(Events.Where(E => E.Kind != MonitoringEventKind.Warning).Select(E => E.Warning), Has.All.EqualTo(MonitoringWarningKind.Unspecified));

            //the order of a run: the dates' warning belongs to the start, the others to the check, before its report
            List<MonitoringEventKind> Kinds = Events.Select(E => E.Kind).ToList();
            Assert.That(Kinds.IndexOf(MonitoringEventKind.Warning), Is.LessThan(Kinds.IndexOf(MonitoringEventKind.SearchesLoaded)));
            Assert.That(Kinds.LastIndexOf(MonitoringEventKind.Warning), Is.LessThan(Kinds.IndexOf(MonitoringEventKind.CheckReported)));
            Assert.That(Kinds, Has.None.EqualTo(MonitoringEventKind.Status), "no status line: the campground's details were ready");

            //the check's report: the months and the campsites not matched travel with it; the dates' note, the further attempts
            //and the marker do not (they are warnings only)
            MonitoringEvent Report = Events.Single(E => E.Kind == MonitoringEventKind.CheckReported);
            Assert.That(Report.Text, Is.Null);
            Assert.That(Report.CampsitesNotMatched, Is.EqualTo(NotMatched));
            MonitoringCheckedSearch Run = Report.Checked!.Single(C => C.Search.DisplayName == ParityRun.SearchName);
            Assert.That(Run.Months.Select(M => (M.Month, M.Checked, M.Reason)), Is.EqualTo(new (DateTime, bool, SearchIssueCode?)[]
            {
                (ParityRun.MonthA, true, null), (ParityRun.MonthB, false, SearchIssueCode.HttpStatus)
            }));
            Assert.That(Report.Checked!.Single(C => C.Search.DisplayName == ParityRun.DatesName).Months.Select(M => (M.Month, M.Checked)), Is.EqualTo(new[] { (ParityRun.MonthA, true) }));

            //nothing of the check changed for the warnings: both searches' openings were sent, and the marker is kept
            Assert.That(Report.NewOpenings, Is.EqualTo(5), "the four open nights of the one search and the one of the other");
            Assert.That(Emails, Is.EquivalentTo(new[] { ParityRun.SearchName, ParityRun.DatesName }));
            Assert.That(File.Exists(Path.Join(Marker, "kept.txt")), Is.True);
            AssertNothingOnTheConsole();
        }

        // the unattended monitoring's adapter (MonitoringConsole): every warning of the check is written, each on its own line
        [Test]
        public void TheUnattendedMonitoringsConsole_WritesEveryWarningOfTheCheck()
        {
            List<MonitoringEvent> Warnings = OneCheck().Where(E => E.Kind == MonitoringEventKind.Warning).ToList();
            CampertronInternalConfig Config = Settings();

            foreach (MonitoringEvent Warning in Warnings)
            {
                MonitoringConsole.Write(Config, Warning);
            }

            List<string> Written = Err.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(L => L.TrimEnd('\r')).ToList();
            Assert.That(Written, Is.EqualTo(Warnings.Select(W => "Warning: " + W.Text)), "all six, in their order, as warnings");
        }

        // ---- the shared controller, which the three modern interfaces host ----

        private static readonly MonitoringHostWords Host = new MonitoringHostWords
        {
            EmailMissingFix = "HOST: create Email.yaml.",
            NoCacheFolderFix = "HOST: restart the host.",
            NoCampgroundDataFix = "HOST: restart the host or check the folder.",
            RefusedFileFix = "HOST: fix the file.",
            InvalidYamlFix = "HOST: fix the YAML.",
            UnreadableFileFix = "HOST: check the file.",
            BlockedFix = "HOST: the host's searches wait too.",
            NotificationFix = "HOST: test the notification, then start.",
            NotStartedWithHost = "HOST: it did not start with the host.",
            UnavailableShuttingDown = "HOST: the host is stopping.",
            ShuttingDownText = "HOST: nothing was done, the host is stopping.",
            StaleText = "HOST: the view was out of date."
        };

        // everything a host of the controller is given: its own lines, the start's and the end's lines, since v0.6.0's PR 2
        // the start's notes and the notice of a request tried again, and the last check (its line, each search's label,
        // status, months and problems, its rows)
        private static string EverythingAHostIsGiven(MonitoringControlView View, IEnumerable<string> HostLines)
        {
            var All = new List<string>(HostLines);
            All.AddRange(View.LastStart?.Lines ?? Array.Empty<string>());
            All.AddRange(View.LastEnd?.Lines ?? Array.Empty<string>());
            All.AddRange(MonitoringWording.StartNoteLines(View));
            if (View.Retrying is MonitoringControlRetry Retry)
            {
                All.Add(MonitoringWording.RetryingText(Retry));
            }
            if (View.LastCheck is MonitoringControlCheck Check)
            {
                All.Add(MonitoringWording.CheckSummary(Check, false));
                All.Add(MonitoringWording.CheckSummary(Check, true));
                All.Add(Check.CampsitesNotMatched ?? string.Empty);
                foreach (ResultSearchViewModel Search in Check.Searches)
                {
                    All.Add(MonitoringWording.SearchLabel(Search));
                    All.AddRange(new[] { Search.StatusText, Search.CampgroundText, Search.CountsText, Search.MonthsText, Search.EmptyText });
                    All.AddRange(Search.IssueLines);
                    All.AddRange(Search.Rows.Select(Row => Row.AccessibleName));
                }
            }
            return string.Join("\n", All);
        }

        private void WriteEmailSettings()
        {
            File.WriteAllText(Path.Join(ConfigPath, "General.yaml"), "outputTo: Email\nrefreshRidbDataDayInterval: 30\nlastRidbDataRefresh: 2026-01-01T00:00:00.0000000Z\nautoRefresh: false\n");
            File.WriteAllText(Path.Join(ConfigPath, "Email.yaml"), "smtpServer: smtp.example.invalid\nsmtpPort: 587\nsmtpUsername: tester\nsmtpPassword: " + Password
                + "\nsendToAddressList:\n  - to@example.invalid\nsendFromAddress: from@example.invalid\n");
        }

        private static readonly DateTime Clock0 = new DateTime(2026, 11, 26, 9, 30, 0);

        // a controller over the test's folders whose wait between two checks lasts until the test ends it (WaitBegan: a
        // check ended and its wait began)
        // NextCheck: released once by the test, the wait between two checks ends and the next check runs
        private (MonitoringController Controller, ConcurrentQueue<string> HostLines, SemaphoreSlim WaitBegan) NewController(SemaphoreSlim? NextCheck = null)
        {
            var HostLines = new ConcurrentQueue<string>();
            var WaitBegan = new SemaphoreSlim(0);
            var Controller = new MonitoringController(new MonitoringControllerOptions
            {
                SettingsFolder = ConfigPath,
                CachePath = CachePath,
                PrepareCampgroundData = () => { },
                CooldownText = () => null,
                HoldAfterBlock = () => { },
                Line = Text => HostLines.Enqueue(Text),
                Words = Host,
                Now = () => Clock0,
                Wait = (Delay, Token) =>
                {
                    WaitBegan.Release();
                    if (NextCheck == null)
                    {
                        Token.WaitHandle.WaitOne();
                    }
                    else if (WaitHandle.WaitAny(new[] { Token.WaitHandle, NextCheck.AvailableWaitHandle }) == 1)
                    {
                        NextCheck.Wait(0);
                    }
                }
            });
            Controllers.Add(Controller);
            return (Controller, HostLines, WaitBegan);
        }

        private MonitoringControlView StartAndAwaitTheFirstCheck(MonitoringController Controller, SemaphoreSlim WaitBegan)
        {
            Assert.That(Controller.Act(MonitoringControlAction.Start, Controller.View().Token), Is.EqualTo(MonitoringControlOutcome.Accepted));
            var Clock = System.Diagnostics.Stopwatch.StartNew();
            while (Controller.View().ThisStart == null)
            {
                Assert.That(Clock.Elapsed, Is.LessThan(Long), "the start ended");
                Thread.Sleep(10);
            }
            Assert.That(Controller.View().ThisStart!.Started, Is.True, string.Join(" | ", Controller.View().ThisStart!.Lines));
            Assert.That(WaitBegan.Wait(Long), Is.True, "the first check ended and the wait before the second began");
            return Controller.View();
        }

        // The same check through the controller. Its requests are the download seam's (a body only, so the month after the
        // answered one is recreation.gov's heavy traffic: asked three times, a second apart, then not checked).
        // Since v0.6.0's PR 2 (PS-03) a host is given every kind: the months not checked and the campsites not matched as
        // before, and now the start's note about the search's dates (with the start), the notice of the request that is
        // tried again (while the check searches: the view the third request sees has it, the view after the check does not)
        // and the marker's warning (with the check, in its summary)
        [Test]
        public void AHostOfTheController_IsGivenEveryKindOfWarning_TheDatesNoteWithTheStart_TheFurtherAttemptsWhileTheCheckSearches_AndTheMarkerWithTheCheck()
        {
            WriteEmailSettings();
            var (Controller, HostLines, WaitBegan) = NewController();
            //the view as it is while the check searches: at each request of the month that is tried again
            var Seen = new ConcurrentQueue<MonitoringControlView>();
            Answer = Url =>
            {
                if (ParityRun.MonthOf(Url) == ParityRun.MonthB)
                {
                    Seen.Enqueue(Controller.View());
                }
                return ParityRun.Download(Url);
            };

            MonitoringControlView View = StartAndAwaitTheFirstCheck(Controller, WaitBegan);
            MonitoringControlCheck Check = View.LastCheck!;

            //what reached a host before: the month that was not checked, counted, with its reason and at its search, and the
            //campsite the campground data does not have, in the check's own sentence
            Assert.That(Check.MonthsNotChecked, Is.EqualTo(1));
            Assert.That(Check.NotCheckedReasons, Is.EqualTo(new[] { SearchIssueCode.HeavyTraffic }));
            Assert.That(Check.CampsitesNotMatched, Is.EqualTo(NotMatched));
            Assert.That(MonitoringWording.CheckSummary(Check, false), Does.Contain("1 month was not checked (" + ResultText.Reason(SearchIssueCode.HeavyTraffic) + "). " + NotMatched));
            ResultSearchViewModel Run = Check.Searches.Single(S => S.Title == ParityRun.SearchName);
            Assert.That(Run.Kind, Is.EqualTo(ResultKind.Incomplete));
            Assert.That(MonitoringWording.SearchLabel(Run), Does.EndWith(" · " + MonitoringWording.SomeMonthsNotChecked));
            Assert.That(Run.MonthsText, Does.Contain("Not checked: " + MonthB));
            Assert.That(Check.Searches.Single(S => S.Title == ParityRun.DatesName).Kind, Is.EqualTo(ResultKind.Openings), "a search whose months were all checked is complete");
            Assert.That(Check.NewOpenings, Is.EqualTo(5));

            //1. the search's dates: the start's note, in the service's own words, for as long as this start is shown
            Assert.That(View.StartNotes, Is.EqualTo(new[] { ParityRun.DateNote }));
            Assert.That(View.StartNotesLeftOut, Is.Zero);
            Assert.That(MonitoringWording.StartNoteLines(View), Is.EqualTo(new[] { ParityRun.DateNote }));

            //2. the further attempts: one notice while the check searches. The month was asked for three times; the first
            //request saw none, the second the notice of the first further attempt, the third that of the second, counted
            Assert.That(Requested.Count(Url => ParityRun.MonthOf(Url) == ParityRun.MonthB), Is.EqualTo(3), "the month was asked for three times: two further attempts");
            List<MonitoringControlView> During = Seen.ToList();
            Assert.That(During, Has.Count.EqualTo(3));
            Assert.That(During[0].Retrying, Is.Null, "nothing was tried again before the first request");
            string Traffic = "Heavy traffic at recreation.gov (" + ParityRun.CampgroundName + ", " + MonthB + "); retrying in 1 second.";
            Assert.That(During[1].Retrying, Is.EqualTo(new MonitoringControlRetry(View.Generation, 1, Traffic, Clock0)));
            Assert.That(During[2].Retrying, Is.EqualTo(new MonitoringControlRetry(View.Generation, 2, Traffic, Clock0)), "the latest notice replaces the one before: one notice, counted");
            Assert.That(MonitoringWording.RetryingText(During[1].Retrying!), Is.EqualTo("At 2026-11-26 09:30: " + Traffic));
            Assert.That(MonitoringWording.RetryingText(During[2].Retrying!), Is.EqualTo("At 2026-11-26 09:30: " + Traffic + " 2 further attempts in this check so far."));
            Assert.That(During.Select(V => V.Status.State), Has.All.EqualTo(MonitoringState.Checking));
            Assert.That(During.Select(V => V.StartNotes.Single()), Has.All.EqualTo(ParityRun.DateNote), "the start's note is there from the start on");
            Assert.That(View.Retrying, Is.Null, "the check has reported: nothing is tried again any more");

            //5. the marker that could not be removed: with the check, last in its summary, whenever a host says the check
            Assert.That(Check.HistoryNotRemoved, Is.EqualTo(NotificationHistory.NotRemovedText(1)));
            Assert.That(MonitoringWording.CheckSummary(Check, false), Does.EndWith(NotMatched + " " + NotificationHistory.NotRemovedText(1)));
            Assert.That(MonitoringWording.CheckSummary(Check, true), Does.EndWith(NotMatched + " " + NotificationHistory.NotRemovedText(1)));
            Assert.That(File.Exists(Path.Join(Marker, "kept.txt")), Is.True, "the marker is kept, as the warning says");

            //nothing a host is given holds a secret, a folder, a recipient or the campsite that was only counted
            string Given = EverythingAHostIsGiven(View, HostLines) + "\n" + string.Join("\n", During.Select(V => EverythingAHostIsGiven(V, Array.Empty<string>())));
            Assert.That(Given, Does.Contain(ParityRun.DateNote).And.Contain("Camp.History: 1 marker").And.Contain("retrying in 1 second"));
            Assert.That(Given, Does.Not.Contain(ParityRun.Stranger), "the campsite that was not matched is counted, never named");
            Assert.That(Given, Does.Not.Contain(Password).And.Not.Contain("to@example.invalid").And.Not.Contain("smtp.example.invalid").And.Not.Contain("tester"));
            Assert.That(Given, Does.Not.Contain(ConfigPath).And.Not.Contain(CachePath).And.Not.Contain(Path.GetTempPath().TrimEnd(Path.DirectorySeparatorChar)), "no folder");
            //the check itself is as it was: both searches' openings were sent
            Assert.That(Emails, Is.EquivalentTo(new[] { ParityRun.SearchName, ParityRun.DatesName }));

            Controller.Act(MonitoringControlAction.Stop, Controller.View().Token);
            AssertNothingOnTheConsole();
        }

        // The notice of a request that is tried again is its check's only. A first check tries the month again twice; the
        // second check of the same start, whose months all answer, searches with no notice at all: nothing of the check
        // before is shown while it searches, and its count starts again. The start's note lasts through both checks
        [Test]
        public void TheNoticeOfARequestTriedAgain_IsItsChecksOnly_TheNextCheckOfTheStartShowsNoneOfIt()
        {
            WriteEmailSettings();
            using var NextCheck = new SemaphoreSlim(0);
            var (Controller, _, WaitBegan) = NewController(NextCheck);
            var SeenInTheSecond = new ConcurrentQueue<MonitoringControlView>();
            bool Second = false;
            Answer = Url =>
            {
                if (!Volatile.Read(ref Second))
                {
                    return ParityRun.Download(Url);
                }
                //the second check: every month answers (the month after the answered one with no campsite open)
                SeenInTheSecond.Enqueue(Controller.View());
                return ParityRun.MonthOf(Url) == ParityRun.MonthB ? "{\"campsites\":{}}" : ParityRun.Download(Url);
            };

            MonitoringControlView First = StartAndAwaitTheFirstCheck(Controller, WaitBegan);
            Assert.That(First.LastCheck!.Number, Is.EqualTo(1));
            Assert.That(First.LastCheck!.MonthsNotChecked, Is.EqualTo(1), "the first check tried its month again and could not check it");
            Assert.That(First.Retrying, Is.Null, "the first check has reported");

            Volatile.Write(ref Second, true);
            NextCheck.Release();
            Assert.That(WaitBegan.Wait(Long), Is.True, "the second check ended and its wait began");
            MonitoringControlView After = Controller.View();

            Assert.That(After.LastCheck!.Number, Is.EqualTo(2));
            Assert.That(After.LastCheck!.MonthsNotChecked, Is.Zero, "the second check checked every month");
            List<MonitoringControlView> During = SeenInTheSecond.ToList();
            Assert.That(During, Is.Not.Empty, "the second check asked for its months");
            Assert.That(During.Select(V => V.Status.State), Has.All.EqualTo(MonitoringState.Checking));
            Assert.That(During.Select(V => V.Retrying), Has.All.Null, "nothing of the first check's further attempts is shown while the second searches");
            Assert.That(After.Retrying, Is.Null);
            Assert.That(During.Select(V => V.StartNotes.Single()), Has.All.EqualTo(ParityRun.DateNote), "the start's note lasts with the start");
            Assert.That(After.StartNotes, Is.EqualTo(new[] { ParityRun.DateNote }));

            Controller.Act(MonitoringControlAction.Stop, Controller.View().Token);
            AssertNothingOnTheConsole();
        }

        // What a host keeps is bounded: at most MaxStartNotes notes of a start, the rest counted in one line, and a note no
        // longer than MaxNoteLength characters, on one line (a search's name and its written date are as long as their file
        // has them). The unattended monitoring's console still writes every warning whole
        [Test]
        public void TheStartsNotes_AreBounded_InTheirNumberAndTheirLength()
        {
            WriteEmailSettings();
            File.Delete(Path.Join(ConfigPath, ParityRun.DatesFile));
            string LongWord = new string('x', 500);
            var Words = Enumerable.Range(1, 12).Select(I => "word" + I.ToString("00", System.Globalization.CultureInfo.InvariantCulture)).Append(LongWord).ToList();
            File.WriteAllText(Path.Join(ConfigPath, "Many dates.yaml"), ParityRun.DatesSearchText().Replace("displayName: " + ParityRun.DatesName, "displayName: Many dates")
                .Replace("  - soon\n", string.Concat(Words.Select(W => "  - " + W + "\n"))));
            Answer = ParityRun.Download;
            var (Controller, _, WaitBegan) = NewController();

            MonitoringControlView View = StartAndAwaitTheFirstCheck(Controller, WaitBegan);

            Assert.That(View.StartNotes, Has.Count.EqualTo(MonitoringWording.MaxStartNotes));
            Assert.That(View.StartNotes, Is.EqualTo(Words.Take(10).Select(W => "search \"Many dates\": \"" + W + "\" in searchValueDates is not a date and is ignored.")));
            Assert.That(View.StartNotesLeftOut, Is.EqualTo(3), "twelve words and the long one: three more than are kept");
            IReadOnlyList<string> Lines = MonitoringWording.StartNoteLines(View);
            Assert.That(Lines, Has.Count.EqualTo(11));
            Assert.That(Lines[10], Is.EqualTo("3 more notes about the searches' dates are not listed here."));
            Assert.That(string.Join("\n", Lines), Does.Not.Contain(LongWord));

            //a note's length, by the shared layer's own bound
            string Long = "search \"Many dates\": \"" + LongWord + "\" in searchValueDates is not a date and is ignored.";
            string Kept = MonitoringWording.Bounded(Long);
            Assert.That(Kept, Has.Length.EqualTo(MonitoringWording.MaxNoteLength));
            Assert.That(Kept, Does.StartWith("search \"Many dates\": \"xxx").And.EndWith("x…"));
            Assert.That(MonitoringWording.Bounded("one\r\ntwo\n three "), Is.EqualTo("one two  three"), "one line");
            Assert.That(MonitoringWording.Bounded(null), Is.Empty);
            Assert.That(MonitoringWording.Bounded(ParityRun.DateNote), Is.EqualTo(ParityRun.DateNote), "a note within the bound is kept word for word");

            Controller.Act(MonitoringControlAction.Stop, Controller.View().Token);
        }

        // A start's notes and a check's warnings belong to that start: the next start reads the search files again and
        // says what it finds then, and nothing of the start before is shown with it
        [Test]
        public void AnotherStart_SaysItsOwn_AndKeepsNothingOfTheStartBefore()
        {
            WriteEmailSettings();
            Answer = ParityRun.Download;
            var (Controller, _, WaitBegan) = NewController();
            MonitoringControlView First = StartAndAwaitTheFirstCheck(Controller, WaitBegan);
            Assert.That((First.StartNotes.Count, First.LastCheck!.HistoryNotRemoved), Is.EqualTo((1, NotificationHistory.NotRemovedText(1))));

            Assert.That(Controller.Act(MonitoringControlAction.Stop, Controller.View().Token), Is.EqualTo(MonitoringControlOutcome.Accepted));
            var Clock = System.Diagnostics.Stopwatch.StartNew();
            while (Controller.View().Status.IsRunning || Controller.View().Busy != MonitoringControlBusy.None)
            {
                Assert.That(Clock.Elapsed, Is.LessThan(Long), "the monitoring stopped");
                Thread.Sleep(10);
            }
            //stopped: the start it belonged to is still the one shown, with its notes and its last check
            MonitoringControlView Stopped = Controller.View();
            Assert.That(Stopped.StartNotes, Is.EqualTo(new[] { ParityRun.DateNote }));
            Assert.That(Stopped.Retrying, Is.Null);

            //the search's dates corrected and the marker made removable: the next start has nothing to say
            File.WriteAllText(Path.Join(ConfigPath, ParityRun.DatesFile), ParityRun.DatesSearchText().Replace("  - soon\n", string.Empty));
            File.Delete(Path.Join(Marker, "kept.txt"));
            MonitoringControlView Second = StartAndAwaitTheFirstCheck(Controller, WaitBegan);
            Assert.That(Second.Generation, Is.GreaterThan(First.Generation));
            Assert.That(Second.StartNotes, Is.Empty, "no note of the start before");
            Assert.That(MonitoringWording.StartNoteLines(Second), Is.Empty);
            Assert.That(Second.LastCheck!.HistoryNotRemoved, Is.Null, "the marker was removed: the check says nothing of it");
            Assert.That(MonitoringWording.CheckSummary(Second.LastCheck, false), Does.Not.Contain("Camp.History"));
            Assert.That(Directory.Exists(Marker), Is.False);

            Controller.Act(MonitoringControlAction.Stop, Controller.View().Token);
        }
    }
}
