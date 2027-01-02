using System.Collections.Concurrent;
using System.Net.Mail;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.RecDotOrg.monitoring;
using CampertronUnitTests.function.Base;
using CampertronUnitTests.function.RecDotOrg.monitoring;

namespace CampertronUnitTests.function.Forms
{
    // The monitoring controller (v0.4.0's phase 2; business-rules-settings §35) as any host gets it, with no web host:
    // a start that reads the settings files and starts the library's MonitoringService, a refused start in the start's
    // words with the host's own fix, the host's start, an action only for the moment the host showed and one at a time,
    // Stop, Restart, a failed send and a block (the run ends as failed, the host's searches held after a block, nothing
    // starts it again by itself), the refresh's pause, the host's stop, the monitoring lock between two controllers, the
    // host's lines without any prefix, and nothing written to a console. The web UI's use of it is MonitoringPageTests'.
    public class MonitoringControllerTests : MonitoringTestBase
    {
        private static readonly DateTime Fixed = new DateTime(2026, 11, 26, 9, 30, 0);

        // the host's own words: markers, so a line shows whose words it holds
        private static readonly MonitoringHostWords Host = new MonitoringHostWords
        {
            EmailMissingFix = "HOST: create Email.yaml.",
            NoCacheFolderFix = "HOST: restart the host.",
            NoCampgroundDataFix = "HOST: restart the host or check the folder.",
            RefusedFileFix = "HOST: fix the file.",
            InvalidYamlFix = "HOST: fix the YAML.",
            UnreadableFileFix = "HOST: check the file.",
            NotificationFix = "HOST: test the notification, then start.",
            NotStartedWithHost = "HOST: it did not start with the host.",
            UnavailableShuttingDown = "HOST: the host is stopping.",
            ShuttingDownText = "HOST: nothing was done, the host is stopping.",
            StaleText = "HOST: the view was out of date."
        };

        // another host's words (v0.7.0's PR B): a web UI that shows the monitoring it borrowed from the controller's host says the
        // host's own sentence in its own words (LinesFor)
        private static readonly MonitoringHostWords Other = new MonitoringHostWords
        {
            EmailMissingFix = "OTHER: create Email.yaml.",
            NoCacheFolderFix = "OTHER: restart.",
            NoCampgroundDataFix = "OTHER: restart or check the folder.",
            RefusedFileFix = "OTHER: fix the file.",
            InvalidYamlFix = "OTHER: fix the YAML.",
            UnreadableFileFix = "OTHER: check the file.",
            NotificationFix = "OTHER: test the notification.",
            NotStartedWithHost = "OTHER: not started with it.",
            UnavailableShuttingDown = "OTHER: stopping.",
            ShuttingDownText = "OTHER: nothing was done.",
            StaleText = "OTHER: out of date."
        };

        private readonly List<MonitoringController> Controllers = new();
        private readonly ConcurrentQueue<string> Lines = new();
        private int Prepared;
        private int Holds;
        private string? Cooldown;
        private Action Prepare = () => { };
        private Waits Waited = null!;

        [SetUp]
        public void SetUp()
        {
            Lines.Clear();
            Prepared = 0;
            Holds = 0;
            Cooldown = null;
            Prepare = () => { };
            Waited = new Waits();
        }

        // no test leaves a monitoring behind: its thread would use the next test's seams
        [TearDown]
        public void TearDown()
        {
            foreach (MonitoringController Controller in Controllers)
            {
                Controller.Shutdown();
            }
            Controllers.Clear();
        }

        // ---- the host ----

        // the waits between two checks: each holds until the monitoring is stopped or the test lets the next check begin
        private sealed class Waits
        {
            private readonly AutoResetEvent _Next = new AutoResetEvent(false);
            internal readonly SemaphoreSlim Began = new SemaphoreSlim(0);
            internal void Wait(TimeSpan Delay, CancellationToken Token)
            {
                Assert.That(Delay, Is.EqualTo(MonitoringService.CheckInterval).Or.EqualTo(MonitoringService.BlockWait), "checks are one minute apart, but after a block");
                Began.Release();
                WaitHandle.WaitAny(new[] { Token.WaitHandle, _Next });
            }
            internal void Await()
            {
                Assert.That(Began.Wait(Long), Is.True, "a wait between two checks began");
            }
            internal void LetGo() => _Next.Set();
        }

        private MonitoringController NewController(string? Folder = null, string? Cache = "", Waits? Wait = null, Action<string>? Line = null)
        {
            var Controller = new MonitoringController(new MonitoringControllerOptions
            {
                SettingsFolder = Folder ?? ConfigPath,
                CachePath = Cache == "" ? CachePath : Cache,
                PrepareCampgroundData = () =>
                {
                    Interlocked.Increment(ref Prepared);
                    Prepare();
                },
                CooldownText = () => Volatile.Read(ref Cooldown),
                HoldAfterBlock = () => Interlocked.Increment(ref Holds),
                Line = Line ?? (Text => Lines.Enqueue(Text)),
                Words = Host,
                Now = () => Fixed,
                Wait = (Wait ?? Waited).Wait
            });
            Controllers.Add(Controller);
            return Controller;
        }

        private void WriteSettings(string OutputTo = "Email", bool WithEmail = true, string? Folder = null)
        {
            File.WriteAllText(Path.Join(Folder ?? ConfigPath, "General.yaml"), "outputTo: " + OutputTo + "\nrefreshRidbDataDayInterval: 30\nlastRidbDataRefresh: 2026-01-01T00:00:00.0000000Z\nautoRefresh: false\n");
            if (WithEmail)
            {
                File.WriteAllText(Path.Join(Folder ?? ConfigPath, "Email.yaml"), "smtpServer: smtp.example.invalid\nsmtpPort: 587\nsmtpUsername: tester\nsmtpPassword: " + Password
                    + "\nsendToAddressList:\n  - to@example.invalid\nsendFromAddress: from@example.invalid\n");
            }
        }

        // the view once Wanted says so
        private static MonitoringControlView Until(MonitoringController Controller, Func<MonitoringControlView, bool> Wanted, string What)
        {
            var Clock = System.Diagnostics.Stopwatch.StartNew();
            while (true)
            {
                MonitoringControlView View = Controller.View();
                if (Wanted(View))
                {
                    return View;
                }
                Assert.That(Clock.Elapsed, Is.LessThan(Long), What);
                Thread.Sleep(10);
            }
        }

        // an action for the moment the host shows now
        private static MonitoringControlOutcome Act(MonitoringController Controller, MonitoringControlAction Action) => Controller.Act(Action, Controller.View().Token);

        private static MonitoringControlView Ended(MonitoringController Controller) =>
            Until(Controller, V => V.Busy == MonitoringControlBusy.None && !V.Status.IsRunning && (V.ThisEnd != null || (V.ThisStart != null && !V.ThisStart.Started)), "the run ended or the start was refused");

        private string Snapshot() => string.Join("\n", Directory.GetFileSystemEntries(ConfigPath, "*", SearchOption.AllDirectories).OrderBy(P => P, StringComparer.Ordinal)
            .Select(P => Path.GetRelativePath(ConfigPath, P) + (File.Exists(P) ? " " + new FileInfo(P).Length : "")));

        // v0.5.0's PR 2 (V050-D1): a check can end with months it could not check. The last check then counts them (a
        // campground's month once, whichever of its searches needed it) with their reasons, and each search with one is the
        // shared result model's incomplete search, or its failed one when none of its months was checked: its status, its
        // months and its label say so in the results' own words, never as a search without availability. A search whose
        // months were all checked is shown as before
        [Test]
        public void TheLastCheck_CountsTheMonthsThatWereNotChecked_AndItsSearchesSayWhichOfThemHadOne()
        {
            MonitoringController Controller = NewController();
            DateTime March = new DateTime(2027, 3, 1), April = new DateTime(2027, 4, 1);
            var Alpha = new CampertronConfig { DisplayName = "Alpha", CampgroundID = "232445", ConsecutiveDays = 1 };
            var Bravo = new CampertronConfig { DisplayName = "Bravo", CampgroundID = "232445", ConsecutiveDays = 1 };
            var Charlie = new CampertronConfig { DisplayName = "Charlie", CampgroundID = "232446", ConsecutiveDays = 1 };
            var Delta = new CampertronConfig { DisplayName = "Delta", CampgroundID = "232447", ConsecutiveDays = 1 };
            var Part = new[] { new SearchMonthResult(March, true, null), new SearchMonthResult(April, false, SearchIssueCode.NetworkFailure) };

            MonitoringControlCheck Check = Controller.Snapshot(new MonitoringEvent(MonitoringEventKind.CheckReported)
            {
                CheckNumber = 3,
                SearchCount = 4,
                Checked = new[]
                {
                    new MonitoringCheckedSearch(Alpha, OutputStreams.Header("Alpha")) { Months = Part },
                    new MonitoringCheckedSearch(Bravo, OutputStreams.Header("Bravo")) { Months = Part },
                    new MonitoringCheckedSearch(Charlie, OutputStreams.Header("Charlie")) { Months = new[] { new SearchMonthResult(April, false, SearchIssueCode.Timeout) } },
                    new MonitoringCheckedSearch(Delta, OutputStreams.Header("Delta")) { Months = new[] { new SearchMonthResult(March, true, null), new SearchMonthResult(April, true, null) } }
                }
            });

            Assert.That(Check.MonthsNotChecked, Is.EqualTo(2), "April of the campground Alpha and Bravo share, once, and April of Charlie's");
            Assert.That(Check.NotCheckedReasons, Is.EqualTo(new[] { SearchIssueCode.NetworkFailure, SearchIssueCode.Timeout }));
            Assert.That(Check.Searches.Select(S => (S.Title, S.Kind)), Is.EqualTo(new[]
            {
                ("Alpha", ResultKind.Incomplete), ("Bravo", ResultKind.Incomplete), ("Charlie", ResultKind.Failed), ("Delta", ResultKind.NoAvailability)
            }));
            Assert.That(Check.Searches.Select(MonitoringWording.SearchLabel), Is.EqualTo(new[]
            {
                "Alpha · no new opening · some months were not checked", "Bravo · no new opening · some months were not checked",
                "Charlie · no new opening · no month could be checked", "Delta · no new opening"
            }));
            ResultSearchViewModel Incomplete = Check.Searches[0], Failed = Check.Searches[2], Complete = Check.Searches[3];
            Assert.That(Incomplete.StatusText, Is.EqualTo("Incomplete: some months were not checked"));
            Assert.That(Incomplete.MonthsText, Is.EqualTo("Months checked: " + ResultText.Month(March) + ". Not checked: " + ResultText.Month(April) + " (recreation.gov could not be reached)."));
            Assert.That(Failed.StatusText, Is.EqualTo("Failed: no month could be checked"));
            Assert.That(Failed.MonthsText, Is.EqualTo("No month was checked. Not checked: " + ResultText.Month(April) + " (recreation.gov did not answer in time)."));
            Assert.That(new[] { Incomplete.EmptyText, Failed.EmptyText }, Has.All.EqualTo("Nothing was found in the months checked. The months that were not checked are listed above; they are not without availability."));
            Assert.That((Complete.StatusText, Complete.MonthsText), Is.EqualTo(("Complete: no matching availability in the months checked", "No month was searched.")),
                "a search whose months were all checked is the result it was before: no month listed");
            Assert.That(MonitoringWording.CheckSummary(Check, false),
                Does.EndWith(": 4 searches, nothing new to notify. 2 months were not checked (recreation.gov could not be reached; recreation.gov did not answer in time)."));
        }

        // v0.5.0's PR 5 (V050-D8): the last check keeps the check's sentence about campsites the campground data does not
        // have, and its line (the Monitoring tab's, the monitoring page's and the console's) says it last; a check without
        // one is the check it was
        [Test]
        public void TheLastCheck_KeepsTheChecksSentenceAboutCampsitesThatWereNotMatched()
        {
            MonitoringController Controller = NewController();
            const string Sentence = "2 campsites in recreation.gov's answers for FIXTURE CAMPGROUND could not be matched to Campertron's campground data, so their availability is not shown. " +
                "Refreshing the campground data may add them.";
            var Alpha = new CampertronConfig { DisplayName = "Alpha", CampgroundID = "232445", ConsecutiveDays = 1 };
            MonitoringEvent Report(string? NotMatched) => new MonitoringEvent(MonitoringEventKind.CheckReported)
            {
                CheckNumber = 3, SearchCount = 1, Checked = new[] { new MonitoringCheckedSearch(Alpha, OutputStreams.Header("Alpha")) }, CampsitesNotMatched = NotMatched
            };

            MonitoringControlCheck With = Controller.Snapshot(Report(Sentence));
            MonitoringControlCheck Without = Controller.Snapshot(Report(null));

            Assert.That((With.CampsitesNotMatched, Without.CampsitesNotMatched), Is.EqualTo((Sentence, (string?)null)));
            Assert.That(MonitoringWording.CheckSummary(With, false), Does.EndWith(": 1 search, nothing new to notify. " + Sentence));
            Assert.That(MonitoringWording.CheckSummary(Without, false), Does.EndWith(": 1 search, nothing new to notify."));
            Assert.That(With.Searches.Select(MonitoringWording.SearchLabel), Is.EqualTo(Without.Searches.Select(MonitoringWording.SearchLabel)), "no search of the check reads differently");
            Assert.That((With.Searches.Single().StatusText, With.MonthsNotChecked), Is.EqualTo((Without.Searches.Single().StatusText, 0)));
        }

        // TD-65 (D160): the last check's searches (the Monitoring tab's, the monitoring page's and the console's) are read with
        // each search's own stayAtOneCampsite: consecutive stays that may require changing campsites, or stays at one campsite
        [Test]
        public void TheLastChecksSearches_AreReadWithTheirOwnStayAtOneCampsite()
        {
            MonitoringController Controller = NewController();
            var Night = new DateTime(2027, 7, 10);
            var Moving = new CampertronConfig { DisplayName = "Moving", CampgroundID = "232445", ConsecutiveDays = 2 };
            var One = new CampertronConfig { DisplayName = "One", CampgroundID = "232445", ConsecutiveDays = 2, StayAtOneCampsite = true };
            var MovingValues = OutputStreams.Header("Moving", ConsecutiveDays: 2, StayAtOneCampsite: false);
            MovingValues.AddRange(OutputStreams.Stay(OutputStreams.Hit("101", "A001", Night), OutputStreams.Hit("102", "A002", Night.AddDays(1))));
            var OneValues = OutputStreams.Header("One", ConsecutiveDays: 2);
            OneValues.AddRange(OutputStreams.ConsecutiveSite(OutputStreams.Hit("103", "A003", Night), OutputStreams.Hit("103", "A003", Night.AddDays(1))));

            MonitoringControlCheck Check = Controller.Snapshot(new MonitoringEvent(MonitoringEventKind.CheckReported)
            {
                Checked = new[] { new MonitoringCheckedSearch(One, OneValues), new MonitoringCheckedSearch(Moving, MovingValues) }
            });

            ResultSearchViewModel Across = Check.Searches.Single(S => S.Title == "Moving"), Fixed_ = Check.Searches.Single(S => S.Title == "One");
            Assert.That(Across.AcrossCampsites, Is.True);
            Assert.That(Across.Rows[0], Is.InstanceOf<ResultAcrossStayRow>());
            Assert.That(((ResultAcrossStayRow)Across.Rows[0]).EveryNightText, Is.EqualTo(StayWording.NoneEveryNight));
            Assert.That(Across.CountsText, Does.EndWith(StayWording.MayChange));
            Assert.That(Fixed_.AcrossCampsites, Is.False);
            Assert.That(Fixed_.Rows[0], Is.InstanceOf<ResultSiteRow>());
            Assert.That(Fixed_.CountsText, Is.EqualTo("1 campsite with at least 2 nights in a row (2 nights in all)"));
        }

        // v0.5.0's PR 3 (V050-D6, D173): the last check's view of a search whose consecutiveDays is missing (it reads as 0)
        // or below 1 is the view of a search of single nights: its openings as single nights, the same counts and rows as
        // with 1, never a stay. Before PR 3 a check's stream of such a search held no opening to show
        [TestCase(0)]
        [TestCase(-2)]
        public void TheLastChecksSearch_WhoseNightsAreMissingOrBelowOne_IsShownAsASearchOfSingleNights(int Written)
        {
            MonitoringController Controller = NewController();
            var Night = new DateTime(2027, 7, 10);
            ResultSearchViewModel ViewOf(int Nights)
            {
                var Search = new CampertronConfig { DisplayName = "Low", CampgroundID = "232445", ConsecutiveDays = Nights };
                var Values = OutputStreams.Header("Low", ConsecutiveDays: Search.EffectiveConsecutiveDays);
                Values.AddRange(OutputStreams.Month(new DateTime(2027, 7, 1), OutputStreams.Hit("101", "A001", Night), OutputStreams.Hit("102", "A002", Night.AddDays(1))));
                return Controller.Snapshot(new MonitoringEvent(MonitoringEventKind.CheckReported) { Checked = new[] { new MonitoringCheckedSearch(Search, Values) } }).Searches.Single();
            }

            ResultSearchViewModel Low = ViewOf(Written), One = ViewOf(1);

            Assert.That(Low.AcrossCampsites, Is.False);
            Assert.That(Low.Rows, Has.Count.EqualTo(One.Rows.Count).And.Count.GreaterThan(0));
            Assert.That(Low.Rows.Select(R => R.GetType()), Is.EqualTo(One.Rows.Select(R => R.GetType())));
            Assert.That(Low.CountsText, Is.EqualTo(One.CountsText));
            Assert.That(Low.CountsText, Does.Not.Contain("in a row").And.Not.Contain("consecutive"));
        }

        // ---- a start, its check, Stop ----

        [Test]
        public void AStart_ReadsTheSettingsFiles_RunsTheService_AndStopEndsIt_InTheHostsLinesWithoutAPrefix()
        {
            WriteSettings();
            WriteSearch("Trip.yaml", "Trip");
            MonitoringController Controller = NewController();
            MonitoringControlView Idle = Controller.View();
            Assert.That((Idle.Generation, Idle.Phase, Idle.Token, Idle.CanStart), Is.EqualTo((0L, MonitoringControlPhase.Idle, "0-idle", true)));

            Assert.That(Controller.Act(MonitoringControlAction.Start, Idle.Token), Is.EqualTo(MonitoringControlOutcome.Accepted));
            Waited.Await();
            MonitoringControlView Running = Until(Controller, V => V.Phase == MonitoringControlPhase.Running && V.LastCheck != null, "the first check");
            Assert.That((Running.Generation, Running.Token, Running.Status.State, Running.Status.CheckNumber), Is.EqualTo((1L, "1-running", MonitoringState.Waiting, 1)));
            MonitoringControlStart Start = Running.ThisStart!;
            Assert.That((Start.Started, Start.Problem, Start.WithHost, Start.AfterRefresh, Start.Searches, Start.Output, Start.At), Is.EqualTo((true, MonitoringStartProblem.None, false, false, 1, "Email", Fixed)));
            Assert.That((Running.LastCheck!.Generation, Running.LastCheck.Number, Running.LastCheck.SearchCount, Running.LastCheck.NewOpenings, Running.LastCheck.Delivered),
                Is.EqualTo((1L, 1, 1, 0, true)), "nothing new: nothing to deliver");
            Assert.That(Running.LastCheck.Searches.Select(S => S.Title), Is.EqualTo(new[] { "Trip" }));
            Assert.That(Prepared, Is.EqualTo(1), "the start prepared the campground data through the host");
            Assert.That(LockIsHeld(), Is.True, "the service holds the settings folder's lock");

            Assert.That(Act(Controller, MonitoringControlAction.Stop), Is.EqualTo(MonitoringControlOutcome.Accepted));
            MonitoringControlView Stopped = Ended(Controller);
            Assert.That((Stopped.Generation, Stopped.ThisEnd!.Failed, Stopped.ThisEnd.At, Stopped.Status.State), Is.EqualTo((1L, false, Fixed, MonitoringState.Stopped)));
            Assert.That(LockIsHeld(), Is.False);
            Assert.That(Lines, Is.EqualTo(new[] { "started (Email; 1 search checked every minute).", "stopped." }), "the shared lines; a prefix is the host's own");
            Assert.That((Holds, Emails.Count, Markers().Count), Is.EqualTo((0, 0, 0)));
            AssertNothingOnTheConsole();
        }

        [Test]
        public void TheHostsOwnStart_IsMarkedAsSuch_AndAStartWithoutAMonitoringSaysNothing()
        {
            WriteSettings(OutputTo: "Console", WithEmail: false);
            MonitoringController Controller = NewController();
            Controller.StartWithHost();
            MonitoringControlView View = Ended(Controller);
            Assert.That((View.ThisStart!.WithHost, View.ThisStart.Started, View.ThisStart.Problem), Is.EqualTo((true, false, MonitoringStartProblem.NotMonitoring)));
            Assert.That(MonitoringWording.StateText(View, Host), Is.EqualTo("Not running: HOST: it did not start with the host."));
            Assert.That(Lines, Is.Empty, "a start whose outputTo is no monitoring writes no line");
            Assert.That(Prepared, Is.Zero, "nothing prepared without a monitoring");

            Controller.Act(MonitoringControlAction.Start, View.Token);
            //TD-67 (the readiness audit's sweep): the controller publishes a start's facts a moment before its start task ends and
            //clears its Starting. The state's words are read once that action has ended too: waited for on that condition only
            MonitoringControlView OnRequest = Until(Controller, V => V.Generation == 2 && V.ThisStart != null && V.Busy == MonitoringControlBusy.None, "the second start, ended");
            Assert.That(OnRequest.ThisStart!.WithHost, Is.False);
            Assert.That(MonitoringWording.StateText(OnRequest, Host), Is.EqualTo("Not running: the last start did not start it."));
            AssertNothingOnTheConsole();
        }

        // ---- what a host shows, and what its end would stop (v0.4.0's phase 4) ----

        // The view's own answers, which both hosts show: the facts once it started, a refused start, a failure, and whether the
        // monitoring is on (what a host's end would stop: the desktop GUI asks before its window closes then)
        [Test]
        public void TheView_SaysWhatAHostShows_AndWhetherTheMonitoringIsOn()
        {
            WriteSettings();
            MonitoringController Controller = NewController();
            MonitoringControlView Idle = Controller.View();
            Assert.That((Idle.ShowsFacts, Idle.ShowsStartRefused, Idle.ShowsFailure, Idle.IsActive), Is.EqualTo((false, false, false, false)));

            // refused: no search file to check (D64)
            Act(Controller, MonitoringControlAction.Start);
            MonitoringControlView Refused = Ended(Controller);
            Assert.That((Refused.ShowsFacts, Refused.ShowsStartRefused, Refused.ShowsFailure, Refused.IsActive), Is.EqualTo((false, true, false, false)));

            WriteSearch("Trip.yaml", "Trip");
            Act(Controller, MonitoringControlAction.Start);
            Waited.Await();
            MonitoringControlView Running = Until(Controller, V => V.Phase == MonitoringControlPhase.Running && V.LastCheck != null, "the first check");
            Assert.That((Running.ShowsFacts, Running.ShowsStartRefused, Running.ShowsFailure, Running.IsActive), Is.EqualTo((true, false, false, true)));
            Assert.That(MonitoringWording.StartedText(Running, " (HOST)"), Is.EqualTo("2026-11-26 09:30"), "the user's start: no note");
            Assert.That(MonitoringWording.SearchesText(Running.Status.Searches), Is.EqualTo("1 (the Enabled (autoRun) searches it read when it started)"));
            Assert.That(MonitoringWording.LastFinishedText(Running.Status), Is.EqualTo("Check 1 at 2026-11-26 09:30"));

            // paused for a refresh that starts it again: on; resumed: on again, after the refresh
            Assert.That(Controller.PauseForRefresh(), Is.True);
            MonitoringControlView Paused = Controller.View();
            Assert.That((Paused.Status.IsRunning, Paused.IsActive), Is.EqualTo((false, true)), "paused, it starts again by itself: on");
            Controller.ResumeAfterRefresh(true);
            Waited.Await();
            MonitoringControlView Again = Until(Controller, V => V.Generation == 3 && V.Phase == MonitoringControlPhase.Running, "started again");
            Assert.That(MonitoringWording.StartedText(Again, " (HOST)"), Is.EqualTo("2026-11-26 09:30" + MonitoringWording.AfterRefreshNote));

            // stopped: not on, its facts and its end shown
            Act(Controller, MonitoringControlAction.Stop);
            MonitoringControlView Stopped = Ended(Controller);
            Assert.That((Stopped.ShowsFacts, Stopped.ShowsFailure, Stopped.IsActive), Is.EqualTo((true, false, false)));

            // the host's start: its own note after the time
            Controller.StartWithHost();
            Waited.Await();
            MonitoringControlView WithHost = Until(Controller, V => V.Generation == 4 && V.Phase == MonitoringControlPhase.Running, "the host's start");
            Assert.That(MonitoringWording.StartedText(WithHost, " (HOST)"), Is.EqualTo("2026-11-26 09:30 (HOST)"));

            // the host stops: nothing is on any more
            Controller.Shutdown();
            MonitoringControlView Down = Controller.View();
            Assert.That((Down.IsActive, Down.CanStart), Is.EqualTo((false, false)));
        }

        // ---- a refused start ----

        [Test]
        public void ARefusedStart_SaysTheStartsWordsWithTheHostsFix_AndCreatesNothing()
        {
            MonitoringController Controller = NewController();
            IReadOnlyList<string> Refused()
            {
                string Before = Snapshot();
                Assert.That(Act(Controller, MonitoringControlAction.Start), Is.EqualTo(MonitoringControlOutcome.Accepted));
                long Generation = Controller.View().Generation;
                MonitoringControlView View = Until(Controller, V => V.Busy == MonitoringControlBusy.None && V.ThisStart?.Generation == Generation, "the start's answer");
                Assert.That((View.ThisStart!.Started, View.Status.IsRunning), Is.EqualTo((false, false)));
                Assert.That(Snapshot(), Is.EqualTo(Before), "a refused start creates and changes nothing: no settings file, lock file or example search");
                Assert.That(Lines.Last(), Is.EqualTo("not started: " + View.ThisStart.Lines[0]));
                return View.ThisStart.Lines;
            }
            // outputTo: Email without Email.yaml
            WriteSettings(WithEmail: false);
            Assert.That(Refused(), Is.EqualTo(new[] { "email mode can't start: Email.yaml does not exist yet.", "HOST: create Email.yaml.", "Nothing was searched or sent." }));
            // an Email.yaml the start refuses: the validation's value-free words and the host's fix
            File.WriteAllText(Path.Join(ConfigPath, "Email.yaml"), "smtpServer: ''\nsmtpPort: 587\nsmtpPassword: " + Password + "\nsendToAddressList:\n  - to@example.invalid\nsendFromAddress: from@example.invalid\n");
            IReadOnlyList<string> Invalid = Refused();
            Assert.That(Invalid[0], Does.StartWith("email mode can't start: Email.yaml can't be used: ").And.Contain("smtpServer"));
            Assert.That(Invalid.Skip(1), Is.EqualTo(new[] { "HOST: fix the file.", "Nothing was searched or sent." }));
            Assert.That(string.Join("\n", Invalid), Does.Not.Contain(Password).And.Not.Contain(ConfigPath));
            // no search file: the service's own words (D64), no example search created (D65)
            WriteSettings();
            Assert.That(Refused()[0], Does.StartWith("email mode has no search to check, so it stopped: the settings folder has no search file."));
            WriteSearch("Trip.yaml", "Trip");
            // the campground data can't be prepared: the host's fix
            Prepare = () => throw new IOException("detail");
            Assert.That(Refused(), Is.EqualTo(new[]
            {
                "email mode can't start: Campertron couldn't read its campground data, so it can't prepare the searches' campsite details.",
                "HOST: restart the host or check the folder.",
                "Nothing was searched or sent."
            }));
            Prepare = () => { };
            Assert.That((Requested.Count, Emails.Count, Holds), Is.EqualTo((0, 0, 0)), "nothing searched or sent");
            Assert.That(string.Join("\n", Lines), Does.Not.Contain(Password).And.Not.Contain(ConfigPath));

            // no cache folder: the host's fix
            MonitoringController WithoutCache = NewController(Cache: null);
            WithoutCache.Act(MonitoringControlAction.Start, WithoutCache.View().Token);
            MonitoringControlView View = Ended(WithoutCache);
            Assert.That(View.ThisStart!.Lines, Is.EqualTo(new[] { "email mode can't start: Campertron couldn't find its cache folder.", "HOST: restart the host.", "Nothing was searched or sent." }));
            AssertNothingOnTheConsole();
        }

        // ---- the moment an action is for, one action at a time ----

        [Test]
        public void AnAction_AppliesOnlyToTheMomentTheHostShowed_AndOnlyOneAtATime()
        {
            WriteSettings();
            WriteSearch("Trip.yaml", "Trip");
            var Gate = new ManualResetEventSlim(false);
            Prepare = () => Gate.Wait(Long);
            MonitoringController Controller = NewController();
            string Idle = Controller.View().Token;
            Assert.That(Controller.Act(MonitoringControlAction.Start, "0-running"), Is.EqualTo(MonitoringControlOutcome.Stale));
            Assert.That(Controller.Act(MonitoringControlAction.Start, null), Is.EqualTo(MonitoringControlOutcome.Stale));
            Assert.That(Controller.Act(MonitoringControlAction.Start, Idle), Is.EqualTo(MonitoringControlOutcome.Accepted));
            // the start waits in the host's preparation: busy, and an action meanwhile does nothing
            MonitoringControlView Starting = Controller.View();
            Assert.That((Starting.Phase, Starting.Busy, Starting.Token, Starting.CanStart, Starting.CanStop), Is.EqualTo((MonitoringControlPhase.Busy, MonitoringControlBusy.Starting, "1-busy", false, false)));
            Assert.That(Controller.Act(MonitoringControlAction.Start, Idle), Is.EqualTo(MonitoringControlOutcome.Stale), "the idle moment is gone");
            Assert.That(Controller.Act(MonitoringControlAction.Stop, Starting.Token), Is.EqualTo(MonitoringControlOutcome.Busy));
            Gate.Set();
            Waited.Await();
            MonitoringControlView Running = Until(Controller, V => V.Phase == MonitoringControlPhase.Running, "running");
            Assert.That(Controller.Act(MonitoringControlAction.Start, Running.Token), Is.EqualTo(MonitoringControlOutcome.AlreadyRunning));
            Assert.That(Controller.Act(MonitoringControlAction.Stop, Starting.Token), Is.EqualTo(MonitoringControlOutcome.Stale));
            Assert.That(Controller.View().Generation, Is.EqualTo(1), "one start");
            Assert.That(Controller.Act(MonitoringControlAction.Stop, Running.Token), Is.EqualTo(MonitoringControlOutcome.Accepted));
            MonitoringControlView Stopped = Ended(Controller);
            Assert.That(Controller.Act(MonitoringControlAction.Stop, Stopped.Token), Is.EqualTo(MonitoringControlOutcome.NotRunning));
            Assert.That(Controller.Act(MonitoringControlAction.Restart, Stopped.Token), Is.EqualTo(MonitoringControlOutcome.NotRunning));
            AssertNothingOnTheConsole();
        }

        [Test]
        public void Restart_StopsAndStartsAgain_AsANewStartThatReadsTheSearchFilesAgain()
        {
            WriteSettings();
            WriteSearch("A.yaml", "Alpha");
            MonitoringController Controller = NewController();
            Act(Controller, MonitoringControlAction.Start);
            Waited.Await();
            Until(Controller, V => V.Phase == MonitoringControlPhase.Running, "running");
            WriteSearch("B.yaml", "Bravo", Id: OtherCampground);
            Assert.That(Controller.View().Status.SearchFilesChangedSinceStart, Is.True);

            Assert.That(Act(Controller, MonitoringControlAction.Restart), Is.EqualTo(MonitoringControlOutcome.Accepted));
            Waited.Await();
            MonitoringControlView Again = Until(Controller, V => V.Generation == 2 && V.Phase == MonitoringControlPhase.Running && V.LastCheck != null, "running again");
            Assert.That((Again.ThisStart!.Searches, Again.Status.CheckNumber, Again.ThisEnd, Again.Status.SearchFilesChangedSinceStart), Is.EqualTo((2, 1, (MonitoringControlEnd?)null, false)));
            Assert.That(Again.LastCheck!.Searches.Select(S => S.Title), Is.EqualTo(new[] { "Alpha", "Bravo" }), "the last check's searches by name");
            Assert.That(Lines, Is.EqualTo(new[] { "started (Email; 1 search checked every minute).", "stopped.", "started (Email; 2 searches checked every minute)." }));
            AssertNothingOnTheConsole();
        }

        // ---- a failed send and a block: the monitoring goes on (v0.7.2's PR 2, D212) ----

        [Test]
        public void AFailedSend_IsShownAndSaid_InTheHostsWords_RecordsNothing_AndTheMonitoringGoesOn()
        {
            WriteSettings();
            WriteSearch("Trip.yaml", "Trip");
            Answer = Openings;
            Send = Name => throw new SmtpException(SmtpStatusCode.MailboxUnavailable, "s3cret-server-answer for someone@example.invalid");
            MonitoringController Controller = NewController();
            Act(Controller, MonitoringControlAction.Start);
            Waited.Await();
            MonitoringControlView View = Until(Controller, V => V.Phase == MonitoringControlPhase.Running && V.LastCheck != null, "the check");

            int Openings_ = View.LastCheck!.NewOpenings;
            Assert.That((View.ThisEnd, View.ShowsFailure, View.Status.State), Is.EqualTo(((MonitoringControlEnd?)null, false, MonitoringState.Waiting)));
            const string Problem = "Email: the email could not be sent: the SMTP server refused an address of the email (SMTP 550). Check sendFromAddress and sendToAddressList in Email.yaml. It has failed since 2026-11-26 09:30.";
            Assert.That(MonitoringWording.SendProblemLines(View, Host), Is.EqualTo(new[]
            {
                Problem + " The next try is at 2026-11-26 09:31 at the earliest.",
                Openings_ + " openings are not notified yet. A later check tries again while they are available.",
                "HOST: test the notification, then start."
            }));
            Assert.That(MonitoringWording.SendProblemLines(View, Other).Last(), Is.EqualTo("OTHER: test the notification."), "another host's own sentence in its place");
            Assert.That(Lines, Is.EqualTo(new[] { StartedLine, "the email could not be sent: the SMTP server refused an address of the email (SMTP 550). Check sendFromAddress and sendToAddressList in Email.yaml."
                + " The monitoring goes on; the next try is in 1 minute at the earliest." }), "the host's line of it, for a container's log");
            Assert.That(MonitoringWording.CheckSummary(View.LastCheck, false), Does.EndWith(Openings_ + " new openings; 0 of 1 email sent."));
            Assert.That(Markers(), Is.Empty, "what was not delivered is not recorded");

            //the next check, a minute too early for another try by this clock, which stands still
            Waited.LetGo();
            Waited.Await();
            View = Until(Controller, V => V.LastCheck?.Number == 2, "the second check");
            Assert.That((View.LastCheck!.NewOpenings, View.LastCheck.WaitingOpenings, View.LastCheck.Emails, Emails.Count), Is.EqualTo((0, Openings_, 0, 1)));
            Assert.That(MonitoringWording.CheckSummary(View.LastCheck, false), Is.EqualTo("Check 2 at 2026-11-26 09:30: 1 search, " + Openings_ + " openings not notified yet; the next try is at 2026-11-26 09:31 at the earliest."));
            Assert.That(Lines, Has.Count.EqualTo(2), "said once, not at every check");

            Act(Controller, MonitoringControlAction.Stop);
            View = Ended(Controller);
            Assert.That(MonitoringWording.SendProblemLines(View, Host).Take(2), Is.EqualTo(new[]
            {
                Problem, Openings_ + " openings were not notified when the monitoring stopped. The next monitoring notifies what is still available then."
            }), "a stopped monitoring says what it left");
            Assert.That(string.Join("\n", Lines.Concat(MonitoringWording.SendProblemLines(View, Host))), Does.Not.Contain("s3cret").And.Not.Contain("someone@").And.Not.Contain(Password));
            Assert.That((LockIsHeld(), Holds), Is.EqualTo((false, 0)));
            AssertNothingOnTheConsole();
        }

        [Test]
        public void ABlockedCheck_LeavesItRunning_HoldsTheHostsSearches_AndRestartWaitsForTheHold()
        {
            WriteSettings();
            WriteSearch("Trip.yaml", "Trip");
            Answer = Url => "<html>Request blocked</html>";
            MonitoringController Controller = NewController();
            Act(Controller, MonitoringControlAction.Start);
            Waited.Await();
            MonitoringControlView Blocked = Until(Controller, V => V.Phase == MonitoringControlPhase.Running, "running");
            Assert.That((Blocked.ThisEnd, Blocked.LastCheck, Holds), Is.EqualTo(((MonitoringControlEnd?)null, (MonitoringControlCheck?)null, 1)));
            Assert.That(MonitoringWording.StateText(Blocked, Host), Is.EqualTo("Running, but recreation.gov has limited Campertron's requests since 2026-11-26 09:30 (too many requests)."
                + " The monitoring asks it nothing until its next check, which starts at 2026-11-26 09:45."));
            Assert.That(Lines, Has.Count.EqualTo(2));
            Assert.That(Lines.Last(), Does.StartWith("recreation.gov limited Campertron's requests (too many requests; FIXTURE CAMPGROUND, ")
                .And.EndWith("), so this check sent nothing. The monitoring goes on; the next check is in 15 minutes."));
            Assert.That(BlockedSteps, Is.Empty, "the console's five-minute wait and exit are its Search's only");
            Cooldown = "held for fifteen minutes";
            MonitoringControlView Held = Controller.View();
            Assert.That((Held.Cooldown, Held.CanStop, Held.CanRestart), Is.EqualTo(("held for fifteen minutes", true, false)));
            Assert.That(Controller.Act(MonitoringControlAction.Restart, Held.Token), Is.EqualTo(MonitoringControlOutcome.CoolingDown));
            Assert.That(MonitoringWording.Outcome(MonitoringControlOutcome.CoolingDown, Held.Cooldown, Host), Is.EqualTo("Nothing was started: held for fifteen minutes"));
            Act(Controller, MonitoringControlAction.Stop);
            MonitoringControlView Stopped = Ended(Controller);
            Assert.That((Stopped.ThisEnd!.Failed, Stopped.CanStart), Is.EqualTo((false, false)), "a stop ends it at once; a start waits for the hold");
            AssertNothingOnTheConsole();
        }

        // the first check can be blocked, or its send fail, before the thread that starts the run has said the start (PR #291's
        // CI #670 met it): the host's line of it still comes after the start's, here with the start's line held until the check
        // is over, and the check never waits for it
        [Test]
        public void AFirstCheckThatIsBlockedOrCantSend_IsSaidAfterTheStart_NeverBeforeIt([Values] bool IsBlocked)
        {
            WriteSettings();
            WriteSearch("Trip.yaml", "Trip");
            Answer = IsBlocked ? Url => "<html>Request blocked</html>" : Openings;
            Send = Name => throw new SmtpException(SmtpStatusCode.MailboxUnavailable, "refused");
            bool CheckWasOver = false;
            MonitoringController Controller = NewController(Line: Text =>
            {
                if (Text == StartedLine)
                {
                    CheckWasOver = Waited.Began.Wait(Guard);
                }
                Lines.Enqueue(Text);
            });
            Act(Controller, MonitoringControlAction.Start);
            Until(Controller, V => V.Phase == MonitoringControlPhase.Running, "running");
            Assert.That(CheckWasOver, Is.True, "the check said its line and went on to its wait while the start's line was held");
            Assert.That(Lines, Has.Count.EqualTo(2));
            Assert.That(Lines.First(), Is.EqualTo(StartedLine));
            Assert.That(Lines.Last(), Does.StartWith(IsBlocked ? "recreation.gov limited Campertron's requests" : "the email could not be sent"));
            AssertNothingOnTheConsole();
        }

        // a refresh's pause doesn't shorten the wait either: the monitoring that starts again after it asks nothing before its end
        [Test]
        public void ARefreshDuringABlocksWait_StartsTheMonitoringAgain_ButItWaitsTheRest()
        {
            WriteSettings();
            WriteSearch("Trip.yaml", "Trip");
            Answer = Url => "<html>Request blocked</html>";
            MonitoringController Controller = NewController();
            Act(Controller, MonitoringControlAction.Start);
            Waited.Await();
            Until(Controller, V => V.Phase == MonitoringControlPhase.Running, "running");
            int Asked = Requested.Count;
            Assert.That(Controller.PauseForRefresh(), Is.True);
            Controller.ResumeAfterRefresh(true);
            Waited.Await();
            MonitoringControlView Again = Until(Controller, V => V.Generation == 2 && V.Phase == MonitoringControlPhase.Running, "running again");
            Assert.That((Requested.Count, Again.Status.State, Again.Status.NextCheckAt), Is.EqualTo((Asked, MonitoringState.Waiting, (DateTime?)Fixed.AddMinutes(15))));
            Answer = Openings;
            Waited.LetGo();
            Waited.Await();
            Assert.That(Requested.Count, Is.GreaterThan(Asked), "then it checks");
            Assert.That(Controller.View().Status.BlockedSince, Is.Null);
            Assert.That(Lines.Last(), Does.StartWith("recreation.gov answers again"));
        }

        // ---- the refresh's pause, the host's stop ----

        [Test]
        public void ThePauseForARefresh_StopsARunningMonitoring_RefusesActions_AndStartsItAgainAfterwards()
        {
            WriteSettings();
            WriteSearch("Trip.yaml", "Trip");
            MonitoringController Controller = NewController();
            Assert.That(Controller.PauseForRefresh(), Is.False, "nothing ran: nothing to start again");
            Assert.That(Controller.View().Paused, Is.True);
            Assert.That(Act(Controller, MonitoringControlAction.Start), Is.EqualTo(MonitoringControlOutcome.PausedForRefresh));
            Controller.ResumeAfterRefresh(false);
            Assert.That((Controller.View().Paused, Controller.View().Generation), Is.EqualTo((false, 0L)), "nothing started");

            Act(Controller, MonitoringControlAction.Start);
            Waited.Await();
            Until(Controller, V => V.Phase == MonitoringControlPhase.Running, "running");
            Assert.That(Controller.PauseForRefresh(), Is.True, "the pause stopped a running monitoring");
            MonitoringControlView Paused = Controller.View();
            Assert.That((Paused.Paused, Paused.Resumes, Paused.Status.IsRunning, Paused.Busy, Paused.CanStart), Is.EqualTo((true, true, false, MonitoringControlBusy.None, false)));
            Assert.That(MonitoringWording.StateText(Paused, Host), Is.EqualTo("Paused while the campground data is refreshed (Settings > System): the monitoring starts again by itself when the refresh has finished."));
            Assert.That(Controller.Act(MonitoringControlAction.Start, Paused.Token), Is.EqualTo(MonitoringControlOutcome.PausedForRefresh));
            Assert.That(LockIsHeld(), Is.False, "no check runs while the refresh clears the cache");
            Controller.StartWithHost();
            Assert.That(Controller.View().Generation, Is.EqualTo(1), "the host's own start waits for the refresh too");

            Controller.ResumeAfterRefresh(true);
            Waited.Await();
            MonitoringControlView Again = Until(Controller, V => V.Generation == 2 && V.Phase == MonitoringControlPhase.Running, "running again");
            Assert.That((Again.ThisStart!.AfterRefresh, Again.ThisStart.WithHost, Again.Paused), Is.EqualTo((true, false, false)));
            Assert.That(Lines, Is.EqualTo(new[] { "started (Email; 1 search checked every minute).", "paused while the campground data is refreshed.", "started (Email; 1 search checked every minute)." }));
            AssertNothingOnTheConsole();
        }

        // v0.7.0's PR B: a refused start's lines in another host's words. Each of the host's own sentences is in its place; the
        // start's own words and a problem's are every host's
        [Test]
        public void ARefusedStartsLines_AreSaidInAnotherHostsWords_EachHostSentenceInItsPlace()
        {
            MonitoringController Controller = NewController();
            MonitoringControlStart Refused()
            {
                Act(Controller, MonitoringControlAction.Start);
                long Generation = Controller.View().Generation;
                return Until(Controller, V => V.Busy == MonitoringControlBusy.None && V.ThisStart?.Generation == Generation, "the start's answer").ThisStart!;
            }
            void Said(MonitoringControlStart Start, string Mine, string Theirs)
            {
                Assert.That(Start.Lines[1], Is.EqualTo(Mine));
                Assert.That(Start.LinesFor(Other), Is.EqualTo(Start.Lines.Select((Line, Index) => Index == 1 ? Theirs : Line)));
                Assert.That(Start.LinesFor(Host), Is.EqualTo(Start.Lines));
            }
            WriteSettings(WithEmail: false);
            Said(Refused(), "HOST: create Email.yaml.", "OTHER: create Email.yaml.");
            File.WriteAllText(Path.Join(ConfigPath, "Email.yaml"), "smtpServer: ''\nsmtpPort: 587\nsmtpPassword: " + Password + "\nsendToAddressList:\n  - to@example.invalid\nsendFromAddress: from@example.invalid\n");
            Said(Refused(), "HOST: fix the file.", "OTHER: fix the file.");
            File.WriteAllText(Path.Join(ConfigPath, "Email.yaml"), "smtpServer: [\n");
            Said(Refused(), "HOST: fix the YAML.", "OTHER: fix the YAML.");
            WriteSettings();
            WriteSearch("Trip.yaml", "Trip");
            Prepare = () => throw new IOException("detail");
            Said(Refused(), "HOST: restart the host or check the folder.", "OTHER: restart or check the folder.");
            Prepare = () => { };

            MonitoringController WithoutCache = NewController(Cache: null);
            WithoutCache.Act(MonitoringControlAction.Start, WithoutCache.View().Token);
            Said(Ended(WithoutCache).ThisStart!, "HOST: restart the host.", "OTHER: restart.");

            //a start that refused for a reason with no host's sentence: every host says it alike
            File.Delete(Path.Join(ConfigPath, "Trip.yaml"));
            MonitoringControlStart NoSearch = Refused();
            Assert.That(NoSearch.Lines[0], Does.StartWith("email mode has no search to check"));
            Assert.That((NoSearch.HostLine, NoSearch.LinesFor(Other)), Is.EqualTo(((MonitoringHostLine?)null, NoSearch.Lines)));
            AssertNothingOnTheConsole();
        }

        // v0.7.0's PR B: two refreshes of one process can pause one controller (its host's and a web UI's that borrowed it). The
        // pause ends with the last refresh's end, and the monitoring starts again then if either refresh's pause stopped it
        [Test]
        public void TwoRefreshesThatPauseOneController_EndThePauseOnlyWithTheLast_AndItStartsAgainIfEitherStoppedIt()
        {
            WriteSettings();
            WriteSearch("Trip.yaml", "Trip");
            MonitoringController Controller = NewController();
            Act(Controller, MonitoringControlAction.Start);
            Waited.Await();
            Until(Controller, V => V.Phase == MonitoringControlPhase.Running, "running");

            //the refresh that stopped it ends first: the other still holds the pause
            Assert.That(Controller.PauseForRefresh(), Is.True, "the first refresh stopped it");
            Assert.That(Controller.PauseForRefresh(), Is.False, "the second found it stopped");
            Controller.ResumeAfterRefresh(true);
            MonitoringControlView Held = Controller.View();
            Assert.That((Held.Paused, Held.Status.IsRunning, Held.Generation), Is.EqualTo((true, false, 1L)), "the second refresh still holds it");
            Assert.That(Controller.Act(MonitoringControlAction.Start, Held.Token), Is.EqualTo(MonitoringControlOutcome.PausedForRefresh));
            Controller.ResumeAfterRefresh(false);
            Waited.Await();
            MonitoringControlView Again = Until(Controller, V => V.Generation == 2 && V.Phase == MonitoringControlPhase.Running, "running again after the last refresh");
            Assert.That((Again.ThisStart!.AfterRefresh, Again.Paused), Is.EqualTo((true, false)));

            //the refresh that stopped it ends last
            Assert.That(Controller.PauseForRefresh(), Is.True);
            Assert.That(Controller.PauseForRefresh(), Is.False);
            Controller.ResumeAfterRefresh(false);
            Assert.That((Controller.View().Paused, Controller.View().Generation), Is.EqualTo((true, 2L)));
            Controller.ResumeAfterRefresh(true);
            Waited.Await();
            Until(Controller, V => V.Generation == 3 && V.Phase == MonitoringControlPhase.Running, "running again");

            //neither stopped it: nothing starts
            Act(Controller, MonitoringControlAction.Stop);
            Until(Controller, V => V.Busy == MonitoringControlBusy.None && !V.Status.IsRunning, "stopped");
            Assert.That(Controller.PauseForRefresh(), Is.False);
            Assert.That(Controller.PauseForRefresh(), Is.False);
            Controller.ResumeAfterRefresh(false);
            Controller.ResumeAfterRefresh(false);
            Thread.Sleep(100);
            MonitoringControlView Idle = Controller.View();
            Assert.That((Idle.Paused, Idle.Status.IsRunning, Idle.Generation), Is.EqualTo((false, false, 3L)));
            Assert.That(Lines, Is.EqualTo(new[]
            {
                "started (Email; 1 search checked every minute).", "paused while the campground data is refreshed.", "started (Email; 1 search checked every minute).",
                "paused while the campground data is refreshed.", "started (Email; 1 search checked every minute).", "stopped."
            }));
            AssertNothingOnTheConsole();
        }

        [Test]
        public void TheHostsStop_StopsTheMonitoring_AndEveryActionAfterIt_DoesNothing()
        {
            WriteSettings();
            WriteSearch("Trip.yaml", "Trip");
            MonitoringController Controller = NewController();
            Act(Controller, MonitoringControlAction.Start);
            Waited.Await();
            Until(Controller, V => V.Phase == MonitoringControlPhase.Running, "running");

            Controller.Shutdown();
            MonitoringControlView Stopped = Controller.View();
            Assert.That((Stopped.ShuttingDown, Stopped.Status.IsRunning, Stopped.Status.State, Stopped.CanStart, Stopped.CanStop), Is.EqualTo((true, false, MonitoringState.Stopped, false, false)));
            Assert.That(LockIsHeld(), Is.False);
            Assert.That(Lines.Last(), Is.EqualTo("stopped."), "the end's line before the host's own last line");
            Assert.That(Controller.Act(MonitoringControlAction.Start, Stopped.Token), Is.EqualTo(MonitoringControlOutcome.ShuttingDown));
            Assert.That(MonitoringWording.Unavailable(Stopped, Host), Is.EqualTo("HOST: the host is stopping."));
            Controller.StartWithHost();
            Assert.That(Controller.PauseForRefresh(), Is.False);
            Controller.ResumeAfterRefresh(true);
            Assert.That(Controller.View().Generation, Is.EqualTo(1), "nothing starts once the host stops");
            AssertNothingOnTheConsole();
        }

        // ---- the host's stop: what a host that ends relies on (baseline before v0.4.0's phase 11, the interactive console's
        // monitoring, which stops its monitoring this way at its every end) ----

        // A check that is sending when the host stops finishes its notifications and records them first (D76's rule kept by
        // the stop): the stop waits for it within its bound, and the lock is released afterwards
        [Test]
        public void TheHostsStop_WhileACheckSends_WaitsForItsNotifications_AndRecordsThem()
        {
            WriteSettings();
            WriteSearch("Trip.yaml", "Trip");
            Answer = Openings;
            using var Sending = new ManualResetEventSlim(false);
            using var Release = new ManualResetEventSlim(false);
            Send = Name =>
            {
                Sending.Set();
                Release.Wait(Long);
            };
            MonitoringController Controller = NewController();
            Act(Controller, MonitoringControlAction.Start);
            Assert.That(Sending.Wait(Long), Is.True, "the first check sends");

            Task Stopping = Task.Run(Controller.Shutdown);
            Assert.That(Stopping.Wait(TimeSpan.FromMilliseconds(300)), Is.False, "the stop waits for the check that sends");
            Assert.That(Markers(), Is.Empty, "nothing recorded before the delivery");
            Release.Set();
            Assert.That(Stopping.Wait(Long), Is.True, "the stop returns once the check has sent and recorded");

            MonitoringControlView Stopped = Controller.View();
            Assert.That((Stopped.ShuttingDown, Stopped.Status.IsRunning, Stopped.ThisEnd?.Failed), Is.EqualTo((true, false, (bool?)false)));
            Assert.That(Emails.Count, Is.EqualTo(1), "the email went out");
            Assert.That(Markers(), Is.Not.Empty, "and what it delivered is recorded");
            Assert.That(LockIsHeld(), Is.False);
            AssertNothingOnTheConsole();
        }

        // Nothing to stop: the host's stop returns without waiting its bound (StopWait)
        [Test]
        public void TheHostsStop_WithNothingRunning_ReturnsWithoutWaitingItsBound()
        {
            WriteSettings();
            WriteSearch("Trip.yaml", "Trip");
            MonitoringController Controller = NewController();
            var Clock = System.Diagnostics.Stopwatch.StartNew();
            Controller.Shutdown();
            Assert.That(Clock.Elapsed, Is.LessThan(TimeSpan.FromTicks(MonitoringController.StopWait.Ticks / 2)), "never started: nothing to wait for");

            MonitoringController Done = NewController();
            Act(Done, MonitoringControlAction.Start);
            Waited.Await();
            Until(Done, V => V.Phase == MonitoringControlPhase.Running, "running");
            Act(Done, MonitoringControlAction.Stop);
            Ended(Done);
            Clock.Restart();
            Done.Shutdown();
            Assert.That(Clock.Elapsed, Is.LessThan(TimeSpan.FromTicks(MonitoringController.StopWait.Ticks / 2)), "stopped already: nothing to wait for");
            AssertNothingOnTheConsole();
        }

        // A host started again after its stop (a new controller of the same settings folder: a new process) starts idle and
        // starts nothing by itself: no resume is kept anywhere (only D62's one-time handoff resumes, and only when asked)
        [Test]
        public void AControllerOfTheSameFolder_AfterTheHostsStop_IsIdle_AndStartsNothingByItself()
        {
            WriteSettings();
            WriteSearch("Trip.yaml", "Trip");
            MonitoringController First = NewController();
            Act(First, MonitoringControlAction.Start);
            Waited.Await();
            Until(First, V => V.Phase == MonitoringControlPhase.Running, "running");
            string Before = Snapshot();
            First.Shutdown();
            int Requests = Requested.Count;

            MonitoringController Next = NewController(Wait: new Waits());
            Thread.Sleep(300);
            MonitoringControlView Idle = Next.View();
            Assert.That((Idle.Generation, Idle.Phase, Idle.ThisStart, Idle.IsActive, Idle.CanStart), Is.EqualTo((0L, MonitoringControlPhase.Idle, (MonitoringControlStart?)null, false, true)));
            Assert.That(Requested.Count, Is.EqualTo(Requests), "no check after the host's stop");
            Assert.That(LockIsHeld(), Is.False);
            Assert.That(Snapshot(), Is.EqualTo(Before), "the stop wrote nothing to the settings folder (no resume flag, no file)");
            AssertNothingOnTheConsole();
        }

        // ---- two hosts on one settings folder ----

        [Test]
        public void TwoControllers_OnOneSettingsFolder_TheLockRefusesTheSecondsStart()
        {
            WriteSettings();
            WriteSearch("Trip.yaml", "Trip");
            MonitoringController First = NewController();
            Act(First, MonitoringControlAction.Start);
            Waited.Await();
            Until(First, V => V.Phase == MonitoringControlPhase.Running, "the first runs");

            var OtherWaits = new Waits();
            MonitoringController Second = NewController(Wait: OtherWaits);
            Act(Second, MonitoringControlAction.Start);
            MonitoringControlView Refused = Ended(Second);
            Assert.That(Refused.ThisStart!.Problem, Is.EqualTo(MonitoringStartProblem.LockHeld));
            Assert.That(Lines.Last(), Is.EqualTo("not started: " + Refused.ThisStart.Lines[0]));
            Assert.That(First.View().Phase, Is.EqualTo(MonitoringControlPhase.Running), "the first goes on");
            AssertNothingOnTheConsole();
        }

        // ---- TD-81: a run's start is recorded and said before its end, whatever the end and whenever it comes ----

        private const string StartedLine = "started (Email; 1 search checked every minute).";
        private static readonly string FailedLine = "stopped because a check failed: an unexpected problem stopped the monitoring (" + HistoryProblem() + ").";
        private const string PausedLine = "paused while the campground data is refreshed.";
        private static readonly TimeSpan Guard = MonitoringWatcherHold.Guard;

        // what was said and recorded of a generation as its watcher began
        private string Look(MonitoringController Controller, long Generation)
        {
            MonitoringControlView V = Controller.View();
            string Start = V.LastStart is MonitoringControlStart S && S.Generation == Generation ? (S.Started ? "started" : "refused") : "none";
            string End = V.LastEnd is MonitoringControlEnd E && E.Generation == Generation ? (E.Failed ? "failed" : "stopped") : "none";
            return "said: " + string.Join(" / ", Lines) + "; start: " + Start + "; end: " + End;
        }

        private static string Said(params string[] Said) => "said: " + string.Join(" / ", Said) + "; start: started; end: none";

        // CI #491's failure, held still: the first check fails at once (a send's failure until v0.7.2's PR 2, D212; since then a
        // Camp.History that can't be written), so the run can end before its start is said.
        // The watcher begins only once the start is recorded and said, and records and says the end only after it: the
        // start's line first, the failure's line last, never a start after it, and nothing starts the monitoring again
        [Test]
        public void TD81_AFirstCheckThatFailsAtOnce_IsSaidAfterTheStart_NeverBeforeIt_AndTheLastLineIsTheFailure()
        {
            WriteSettings();
            WriteSearch("Trip.yaml", "Trip");
            Answer = Openings;
            BreakHistory();
            MonitoringController Controller = NewController();
            using var Hold = new MonitoringWatcherHold(Controller, G => Look(Controller, G));
            Assert.That(Act(Controller, MonitoringControlAction.Start), Is.EqualTo(MonitoringControlOutcome.Accepted));

            Assert.That(Hold.AwaitHeld(), Is.True, "the run ended and its watcher waits");
            Assert.That(Hold.Began, Is.EqualTo(new[] { (1L, Said(StartedLine)) }), "the watcher began once the start was recorded and said");
            MonitoringControlView Held = Until(Controller, V => V.Busy == MonitoringControlBusy.Ending, "the start's own action ended; the run's end is not recorded yet");
            Assert.That((Held.Status.IsRunning, Held.Status.State, Held.Busy), Is.EqualTo((false, MonitoringState.Failed, MonitoringControlBusy.Ending)), "the run has ended; its end is not recorded yet");
            Assert.That((Held.ThisStart?.Started, Held.ThisEnd, Held.ShowsFailure), Is.EqualTo(((bool?)true, (MonitoringControlEnd?)null, false)));
            Assert.That(Lines, Is.EqualTo(new[] { StartedLine }), "the start is said; its end not yet");

            Hold.Release();
            MonitoringControlView Failed = Ended(Controller);
            Assert.That(Lines, Is.EqualTo(new[] { StartedLine, FailedLine }), "the start, then the failure, and nothing after it");
            Assert.That(Lines.Last(), Is.EqualTo(FailedLine));
            Assert.That((Failed.Generation, Failed.ThisStart!.Generation, Failed.ThisEnd!.Generation, Failed.ThisEnd.Failed, Failed.ShowsFailure, Failed.Status.State),
                Is.EqualTo((1L, 1L, 1L, true, true, MonitoringState.Failed)));
            Assert.That(MonitoringWording.StateText(Failed, Host), Is.EqualTo("Not running: it stopped at 2026-11-26 09:30 because a check failed. It does not start again by itself."));
            Assert.That((Markers().Count, LockIsHeld(), Emails.Count, Holds), Is.EqualTo((0, false, 1, 0)), "nothing undelivered recorded, the lock released, one send");
            Assert.That(Hold.HeldToItsBound, Is.False, "the test let the watcher go, not its bound");
            MonitoringControlView After = Controller.View();
            Assert.That((After.Generation, After.Busy, After.Phase, Lines.Count, Hold.Began.Count), Is.EqualTo((1L, MonitoringControlBusy.None, MonitoringControlPhase.Idle, 2, 1)),
                "nothing starts it again by itself: no action, watcher or line is left");
            AssertNothingOnTheConsole();
        }

        // The run ends before its watcher even begins (its first check failed while its start was being recorded): the end is
        // recorded at once, and said after the start
        [Test]
        public void TD81_ARunThatEndedBeforeItsWatcherBegan_IsSaidStartedThenStopped()
        {
            WriteSettings();
            WriteSearch("Trip.yaml", "Trip");
            Answer = Openings;
            BreakHistory();
            MonitoringController Controller = NewController();
            bool EndedFirst = false;
            using var Hold = new MonitoringWatcherHold(Controller, G =>
            {
                //the run's end, waited for on the thread that starts the run, before its watcher begins
                EndedFirst = SpinWait.SpinUntil(() => Controller.View().Status.State == MonitoringState.Failed, Guard);
                return Look(Controller, G);
            }, Holds: G => false);
            Act(Controller, MonitoringControlAction.Start);

            MonitoringControlView Failed = Ended(Controller);
            Assert.That(EndedFirst, Is.True, "the run had ended before its watcher began");
            Assert.That(Hold.Began, Is.EqualTo(new[] { (1L, Said(StartedLine)) }));
            Assert.That(Lines, Is.EqualTo(new[] { StartedLine, FailedLine }));
            Assert.That((Failed.Generation, Failed.ThisEnd!.Failed, Failed.ShowsFailure), Is.EqualTo((1L, true, true)));
            AssertNothingOnTheConsole();
        }

        // A start that succeeds, then Stop as soon as it can be asked: the start said before the watcher began, the stop's line
        // after it, no start said after the stop. During the start a Stop is refused (busy), never kept for later
        [Test]
        public void TD81_AStartThatSucceeds_AndAStopAsSoonAsItCanBeAsked_AreSaidInTheirOrder_AndAStopDuringTheStartIsRefused()
        {
            WriteSettings();
            WriteSearch("Trip.yaml", "Trip");
            var InThePreparation = new ManualResetEventSlim(false);
            var LetItPrepare = new ManualResetEventSlim(false);
            Prepare = () =>
            {
                InThePreparation.Set();
                LetItPrepare.Wait(Guard);
            };
            MonitoringController Controller = NewController();
            using var Hold = new MonitoringWatcherHold(Controller, G => Look(Controller, G));
            try
            {
                Act(Controller, MonitoringControlAction.Start);
                Assert.That(InThePreparation.Wait(Guard), Is.True, "the start prepares the campground data");
                MonitoringControlView Starting = Controller.View();
                Assert.That((Starting.Busy, Starting.Token), Is.EqualTo((MonitoringControlBusy.Starting, "1-busy")));
                Assert.That(Controller.Act(MonitoringControlAction.Stop, Starting.Token), Is.EqualTo(MonitoringControlOutcome.Busy), "a stop during the start is refused");
                Assert.That(Lines, Is.Empty, "nothing said before the run started");
            }
            finally
            {
                LetItPrepare.Set();
            }
            Waited.Await();
            Until(Controller, V => V.Phase == MonitoringControlPhase.Running, "running");
            Assert.That(Hold.Began, Is.EqualTo(new[] { (1L, Said(StartedLine)) }));
            Assert.That(Lines, Is.EqualTo(new[] { StartedLine }));

            Assert.That(Act(Controller, MonitoringControlAction.Stop), Is.EqualTo(MonitoringControlOutcome.Accepted));
            Assert.That(Hold.AwaitHeld(), Is.True, "the stop ended the run; its watcher waits");
            Assert.That(Lines, Is.EqualTo(new[] { StartedLine }));
            Hold.Release();
            MonitoringControlView Stopped = Ended(Controller);
            Assert.That(Lines, Is.EqualTo(new[] { StartedLine, "stopped." }), "the stop's line last: no start said after it");
            Assert.That((Stopped.Generation, Stopped.ThisEnd!.Failed, Stopped.Phase, Stopped.Status.State), Is.EqualTo((1L, false, MonitoringControlPhase.Idle, MonitoringState.Stopped)));
            Assert.That(Hold.HeldToItsBound, Is.False);
            AssertNothingOnTheConsole();
        }

        // Restart: the old run's end is said before the new start, and each start before its own watcher begins
        [Test]
        public void TD81_ARestart_SaysTheStopBeforeTheNewStart_AndEachStartBeforeItsWatcherBegins()
        {
            WriteSettings();
            WriteSearch("Trip.yaml", "Trip");
            MonitoringController Controller = NewController();
            using var Hold = new MonitoringWatcherHold(Controller, G => Look(Controller, G), Holds: G => false);
            Act(Controller, MonitoringControlAction.Start);
            Waited.Await();
            Until(Controller, V => V.Phase == MonitoringControlPhase.Running && V.Generation == 1, "running");
            Assert.That(Act(Controller, MonitoringControlAction.Restart), Is.EqualTo(MonitoringControlOutcome.Accepted));
            Waited.Await();
            MonitoringControlView Again = Until(Controller, V => V.Phase == MonitoringControlPhase.Running && V.Generation == 2, "running again");

            Assert.That(Lines, Is.EqualTo(new[] { StartedLine, "stopped.", StartedLine }));
            Assert.That(Hold.Began, Is.EqualTo(new[] { (1L, Said(StartedLine)), (2L, Said(StartedLine, "stopped.", StartedLine)) }));
            Assert.That((Again.ThisStart!.Generation, Again.ThisEnd, Again.LastEnd!.Generation), Is.EqualTo((2L, (MonitoringControlEnd?)null, 1L)));
            AssertNothingOnTheConsole();
        }

        // The host stops during the start (its token cancelled): the start, which the service still begins, is said first and
        // its end after it, before the host's stop returns; no start is said after the end
        [Test]
        public void TD81_TheHostsStopDuringTheStart_SaysTheStartThenItsEnd_BeforeTheStopReturns()
        {
            WriteSettings();
            WriteSearch("Trip.yaml", "Trip");
            var InThePreparation = new ManualResetEventSlim(false);
            var LetItPrepare = new ManualResetEventSlim(false);
            Prepare = () =>
            {
                InThePreparation.Set();
                LetItPrepare.Wait(Guard);
            };
            MonitoringController Controller = NewController();
            using var Hold = new MonitoringWatcherHold(Controller, G => Look(Controller, G));
            Task Stopping;
            try
            {
                Act(Controller, MonitoringControlAction.Start);
                Assert.That(InThePreparation.Wait(Guard), Is.True);
                Stopping = Task.Run(Controller.Shutdown);
                Until(Controller, V => V.ShuttingDown, "the host stops");
            }
            finally
            {
                LetItPrepare.Set();
            }
            Assert.That(Hold.AwaitHeld(), Is.True, "the host's token ended the run; its watcher waits");
            Assert.That(Hold.Began, Is.EqualTo(new[] { (1L, Said(StartedLine)) }));
            Assert.That(Lines, Is.EqualTo(new[] { StartedLine }), "the start is said");
            Assert.That(Stopping.IsCompleted, Is.False, "the stop waits for the end to be recorded");
            Hold.Release();
            Assert.That(Stopping.Wait(Guard), Is.True);
            Assert.That(Lines, Is.EqualTo(new[] { StartedLine, "stopped." }), "the end's line before the host's stop returned, and nothing after it");
            MonitoringControlView Stopped = Controller.View();
            Assert.That((Stopped.Generation, Stopped.ShuttingDown, Stopped.Status.IsRunning, Stopped.ThisEnd!.Failed), Is.EqualTo((1L, true, false, false)));
            Assert.That(Hold.HeldToItsBound, Is.False);
            AssertNothingOnTheConsole();
        }

        // The host stops while a failure's end is not recorded yet: its stop waits for it, and the failure is said last
        [Test]
        public void TD81_TheHostsStop_WhileAFailuresEndIsNotRecordedYet_WaitsForIt_AndTheFailureIsSaidLast()
        {
            WriteSettings();
            WriteSearch("Trip.yaml", "Trip");
            Answer = Openings;
            BreakHistory();
            MonitoringController Controller = NewController();
            using var Hold = new MonitoringWatcherHold(Controller, G => Look(Controller, G));
            Act(Controller, MonitoringControlAction.Start);
            Assert.That(Hold.AwaitHeld(), Is.True);
            Task Stopping = Task.Run(Controller.Shutdown);
            Until(Controller, V => V.ShuttingDown, "the host stops");
            Assert.That(Stopping.IsCompleted, Is.False, "the stop waits for the end to be recorded");
            Assert.That(Lines, Is.EqualTo(new[] { StartedLine }));
            Hold.Release();
            Assert.That(Stopping.Wait(Guard), Is.True);
            Assert.That(Lines, Is.EqualTo(new[] { StartedLine, FailedLine }));
            Assert.That((Controller.View().Generation, Controller.View().ThisEnd!.Failed), Is.EqualTo((1L, true)));
            Assert.That(Hold.HeldToItsBound, Is.False);
            AssertNothingOnTheConsole();
        }

        // The refresh's pause during the start: it waits for the start, which is said first; then it stops the run, whose end
        // (the pause's line) is said before the pause returns; the start after the refresh is said after that
        [Test]
        public void TD81_ThePauseForARefreshDuringTheStart_SaysTheStartThePauseAndTheResumedStart_InThatOrder()
        {
            WriteSettings();
            WriteSearch("Trip.yaml", "Trip");
            var InThePreparation = new ManualResetEventSlim(false);
            var LetItPrepare = new ManualResetEventSlim(false);
            Prepare = () =>
            {
                InThePreparation.Set();
                LetItPrepare.Wait(Guard);
            };
            MonitoringController Controller = NewController();
            using var Hold = new MonitoringWatcherHold(Controller, G => Look(Controller, G), Holds: G => G == 1);
            Task<bool> Pausing;
            try
            {
                Act(Controller, MonitoringControlAction.Start);
                Assert.That(InThePreparation.Wait(Guard), Is.True);
                Pausing = Task.Run(Controller.PauseForRefresh);
                Until(Controller, V => V.Paused, "the pause began");
            }
            finally
            {
                LetItPrepare.Set();
            }
            Assert.That(Hold.AwaitHeld(), Is.True, "the pause ended the run; its watcher waits");
            Assert.That(Lines, Is.EqualTo(new[] { StartedLine }));
            Assert.That(Pausing.IsCompleted, Is.False, "the pause waits for the end to be recorded");
            Hold.Release();
            Assert.That(Pausing.Wait(Guard), Is.True);
            Assert.That(Pausing.Result, Is.True, "the pause stopped a running monitoring");
            Assert.That(Lines, Is.EqualTo(new[] { StartedLine, PausedLine }));

            Prepare = () => { };
            Controller.ResumeAfterRefresh(true);
            Until(Controller, V => V.Generation == 2 && V.Phase == MonitoringControlPhase.Running, "started again");
            Assert.That(Lines, Is.EqualTo(new[] { StartedLine, PausedLine, StartedLine }));
            Assert.That(Hold.Began, Is.EqualTo(new[] { (1L, Said(StartedLine)), (2L, Said(StartedLine, PausedLine, StartedLine)) }));
            Assert.That(Hold.HeldToItsBound, Is.False);
            AssertNothingOnTheConsole();
        }

        // The refresh's pause while a failure's end is not recorded yet: it waits for it, the failure is said, and nothing
        // starts again after the refresh (the pause stopped nothing)
        [Test]
        public void TD81_ThePauseForARefresh_WaitsForAFailuresEnd_AndAfterTheRefreshNothingStarts()
        {
            WriteSettings();
            WriteSearch("Trip.yaml", "Trip");
            Answer = Openings;
            BreakHistory();
            MonitoringController Controller = NewController();
            using var Hold = new MonitoringWatcherHold(Controller, G => Look(Controller, G));
            Act(Controller, MonitoringControlAction.Start);
            Assert.That(Hold.AwaitHeld(), Is.True);
            Task<bool> Pausing = Task.Run(Controller.PauseForRefresh);
            Until(Controller, V => V.Paused, "the pause began");
            Assert.That(Pausing.IsCompleted, Is.False, "the pause waits for the end to be recorded");
            Hold.Release();
            Assert.That(Pausing.Wait(Guard), Is.True);
            Assert.That(Pausing.Result, Is.False, "the pause stopped nothing");
            Assert.That(Lines, Is.EqualTo(new[] { StartedLine, FailedLine }));
            Controller.ResumeAfterRefresh(Pausing.Result);
            MonitoringControlView After = Controller.View();
            Assert.That((After.Generation, After.Paused, After.Phase, After.ThisEnd!.Failed, Lines.Count), Is.EqualTo((1L, false, MonitoringControlPhase.Idle, true, 2)), "nothing started after the refresh");
            Assert.That(Hold.HeldToItsBound, Is.False);
            AssertNothingOnTheConsole();
        }

        // A new start while the last run's end is not recorded yet is refused (busy), so an older generation's end can never
        // come after a newer start; the next start, once that end is said, is said after it and shows no end of its own
        [Test]
        public void TD81_AStartWhileTheLastRunsEndIsNotRecorded_IsRefused_AndTheNextStartIsSaidAfterThatEnd()
        {
            WriteSettings();
            WriteSearch("Trip.yaml", "Trip");
            Answer = Openings;
            BreakHistory();
            MonitoringController Controller = NewController();
            using var Hold = new MonitoringWatcherHold(Controller, G => Look(Controller, G), Holds: G => G == 1);
            Act(Controller, MonitoringControlAction.Start);
            Assert.That(Hold.AwaitHeld(), Is.True);
            MonitoringControlView Held = Until(Controller, V => V.Busy == MonitoringControlBusy.Ending, "the start's own action ended; the run's end is not recorded yet");
            Assert.That((Held.Token, Held.CanStart, Held.IsActive), Is.EqualTo(("1-busy", false, false)));
            Assert.That(Controller.Act(MonitoringControlAction.Start, Held.Token), Is.EqualTo(MonitoringControlOutcome.Busy), "no start before the last end is recorded");
            Assert.That(Controller.Act(MonitoringControlAction.Restart, Held.Token), Is.EqualTo(MonitoringControlOutcome.Busy));
            Assert.That(Controller.Act(MonitoringControlAction.Start, "1-idle"), Is.EqualTo(MonitoringControlOutcome.Stale));
            Assert.That(Controller.View().Generation, Is.EqualTo(1));
            Hold.Release();
            Ended(Controller);

            File.Delete(HistoryPath);
            Assert.That(Act(Controller, MonitoringControlAction.Start), Is.EqualTo(MonitoringControlOutcome.Accepted));
            Waited.Await();
            MonitoringControlView Second = Until(Controller, V => V.Generation == 2 && V.Phase == MonitoringControlPhase.Running, "the next start runs");
            Assert.That(Lines, Is.EqualTo(new[] { StartedLine, FailedLine, StartedLine }));
            Assert.That((Second.ThisStart!.Generation, Second.ThisEnd, Second.LastEnd!.Generation, Second.ShowsFailure),
                Is.EqualTo((2L, (MonitoringControlEnd?)null, 1L, false)), "the older end is not this monitoring's");
            Assert.That(MonitoringWording.StateText(Second, Host), Does.StartWith("Running"));
            Assert.That(Hold.Began, Is.EqualTo(new[] { (1L, Said(StartedLine)), (2L, Said(StartedLine, FailedLine, StartedLine)) }));
            Assert.That(Hold.HeldToItsBound, Is.False);
            AssertNothingOnTheConsole();
        }

        // The host's line of the start fails (its console is gone): the watcher still begins, so the end is still recorded and
        // its line still written; the start is never lost behind the end
        [Test]
        public void TD81_WhenTheHostsStartLineFails_TheWatcherStillBegins_AndTheEndIsRecordedAndSaid()
        {
            WriteSettings();
            WriteSearch("Trip.yaml", "Trip");
            Answer = Openings;
            BreakHistory();
            MonitoringController Controller = NewController(Line: Text =>
            {
                Lines.Enqueue(Text);
                if (Text.StartsWith("started", StringComparison.Ordinal))
                {
                    throw new IOException("the host's console is gone");
                }
            });
            using var Hold = new MonitoringWatcherHold(Controller, G => Look(Controller, G), Holds: G => false);
            Act(Controller, MonitoringControlAction.Start);
            MonitoringControlView Failed = Ended(Controller);
            Assert.That(Hold.Began, Is.EqualTo(new[] { (1L, Said(StartedLine)) }), "the watcher began after the start's line, which failed");
            Assert.That(Lines, Is.EqualTo(new[] { StartedLine, FailedLine }));
            Assert.That((Failed.Generation, Failed.ThisStart!.Started, Failed.ThisEnd!.Failed, LockIsHeld()), Is.EqualTo((1L, true, true, false)));
            AssertNothingOnTheConsole();
        }

        // The order is the code's, not a time's: the controller and the hold wait only for conditions (no sleep, delay, spin or
        // timer of their own)
        [TestCase("Thread.Sleep")]
        [TestCase("Task.Delay")]
        [TestCase("SpinWait")]
        [TestCase("Timer")]
        public void TD81_TheControllerAndTheHold_NeverSleep_TheyWaitForConditions(string Word)
        {
            string Root = DocumentationTests.RepositoryRoot();
            foreach (string File in new[] { Path.Join(Root, "CampertronLibrary", "function", "Forms", "MonitoringControl.cs"),
                Path.Join(Root, "CampertronUnitTests", "function", "Forms", "MonitoringWatcherHold.cs") })
            {
                Assert.That(System.IO.File.ReadAllText(File), Does.Not.Contain(Word), Path.GetFileName(File));
            }
        }
    }
}
