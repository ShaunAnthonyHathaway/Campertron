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
    // console, the desktop GUI and the web UI host, keeps the check's report only: 3 and 4 reach a host through it (as the
    // check's months and its sentence), while 1, 2 and 5 are raised and never kept, so no modern interface can show them.
    // That is the meaning a later pull request must carry to them (1 and 5 lasting; 2 while it lasts); nothing of a check,
    // a send, the history or the monitoring's lifetime is changed here.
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

        // everything a host of the controller is given: its own lines, the start's and the end's lines, and the last check
        // (its line, each search's label, status, months and problems, its rows)
        private static string EverythingAHostIsGiven(MonitoringControlView View, IEnumerable<string> HostLines)
        {
            var All = new List<string>(HostLines);
            All.AddRange(View.LastStart?.Lines ?? Array.Empty<string>());
            All.AddRange(View.LastEnd?.Lines ?? Array.Empty<string>());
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

        // The same check through the controller. Its requests are the download seam's (a body only, so the month after the
        // answered one is recreation.gov's heavy traffic: asked three times, a second apart, then not checked)
        [Test]
        public void AHostOfTheController_IsGivenTheMonthsNotCheckedAndTheCampsitesNotMatched_ButNotTheDatesNoteTheFurtherAttemptsOrTheMarker()
        {
            File.WriteAllText(Path.Join(ConfigPath, "General.yaml"), "outputTo: Email\nrefreshRidbDataDayInterval: 30\nlastRidbDataRefresh: 2026-01-01T00:00:00.0000000Z\nautoRefresh: false\n");
            File.WriteAllText(Path.Join(ConfigPath, "Email.yaml"), "smtpServer: smtp.example.invalid\nsmtpPort: 587\nsmtpUsername: tester\nsmtpPassword: " + Password
                + "\nsendToAddressList:\n  - to@example.invalid\nsendFromAddress: from@example.invalid\n");
            Answer = ParityRun.Download;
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
                Wait = (Delay, Token) =>
                {
                    WaitBegan.Release();
                    Token.WaitHandle.WaitOne();
                }
            });
            Controllers.Add(Controller);

            Assert.That(Controller.Act(MonitoringControlAction.Start, Controller.View().Token), Is.EqualTo(MonitoringControlOutcome.Accepted));
            var Clock = System.Diagnostics.Stopwatch.StartNew();
            while (Controller.View().ThisStart == null)
            {
                Assert.That(Clock.Elapsed, Is.LessThan(Long), "the start ended");
                Thread.Sleep(10);
            }
            Assert.That(Controller.View().ThisStart!.Started, Is.True, string.Join(" | ", Controller.View().ThisStart!.Lines));
            Assert.That(WaitBegan.Wait(Long), Is.True, "the first check ended and the wait before the second began");
            MonitoringControlView View = Controller.View();
            MonitoringControlCheck Check = View.LastCheck!;

            //what reaches a host: the month that was not checked, counted, with its reason and at its search, and the campsite
            //the campground data does not have, in the check's own sentence
            Assert.That(Check.MonthsNotChecked, Is.EqualTo(1));
            Assert.That(Check.NotCheckedReasons, Is.EqualTo(new[] { SearchIssueCode.HeavyTraffic }));
            Assert.That(Check.CampsitesNotMatched, Is.EqualTo(NotMatched));
            Assert.That(MonitoringWording.CheckSummary(Check, false), Does.Contain("1 month was not checked (" + ResultText.Reason(SearchIssueCode.HeavyTraffic) + ").").And.EndWith(NotMatched));
            ResultSearchViewModel Run = Check.Searches.Single(S => S.Title == ParityRun.SearchName);
            Assert.That(Run.Kind, Is.EqualTo(ResultKind.Incomplete));
            Assert.That(MonitoringWording.SearchLabel(Run), Does.EndWith(" · " + MonitoringWording.SomeMonthsNotChecked));
            Assert.That(Run.MonthsText, Does.Contain("Not checked: " + MonthB));
            Assert.That(Check.Searches.Single(S => S.Title == ParityRun.DatesName).Kind, Is.EqualTo(ResultKind.Openings), "a search whose months were all checked is complete");
            Assert.That(Check.NewOpenings, Is.EqualTo(5));

            //what does not: the service raised them (the same check above; here the requests show the further attempts were
            //made), and nothing the controller gives a host holds them
            Assert.That(Requested.Count(Url => ParityRun.MonthOf(Url) == ParityRun.MonthB), Is.EqualTo(3), "the month was asked for three times: two further attempts");
            string Given = EverythingAHostIsGiven(View, HostLines);
            Assert.That(Given, Does.Not.Contain(ParityRun.DateNote).And.Not.Contain("is not a date"), "1. the search's dates: not given");
            Assert.That(Given, Does.Not.Contain("retrying in").And.Not.Contain("Heavy traffic at recreation.gov"), "2. the further attempts: not given");
            Assert.That(Given, Does.Not.Contain("Camp.History").And.Not.Contain("could not be removed"), "5. the marker that could not be removed: not given");
            Assert.That(File.Exists(Path.Join(Marker, "kept.txt")), Is.True, "the marker is kept, as the service's warning says");
            Assert.That(Given, Does.Not.Contain(ParityRun.Stranger), "the campsite that was not matched is counted, never named");

            Controller.Act(MonitoringControlAction.Stop, Controller.View().Token);
            AssertNothingOnTheConsole();
        }
    }
}
