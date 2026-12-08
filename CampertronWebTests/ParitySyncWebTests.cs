using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Xml.Linq;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.Interactive;
using CampertronLibrary.function.Interactive.Settings;
using CampertronLibrary.function.Interactive.Transfer;
using CampertronLibrary.function.RecDotOrg.data;
using CampertronLibrary.function.RecDotOrg.monitoring;
using CampertronLibrary.function.RecDotOrg.search;
using CampertronLibrary.function.Transfer.Apply;
using CampertronParity;
using CampertronUnitTests.function.Interactive;
using Microsoft.AspNetCore.Builder;
using IW = CampertronLibrary.function.Interactive.Transfer.InteractiveTransferWording;

namespace CampertronWebTests
{
    // v0.6.0's PR 1 (Parity Sync): the web UI's part of the characterization and of the cross-interface foundation, on the
    // real host. Each test pins what the web UI does today for one finding of the v0.6.0 audit, in its meaning and never in
    // its layout, so that the later pull requests change only what they mean to:
    //  - PS-01: web mode's start refreshes no campground data, whatever autoRefresh says (D-A: this stays);
    //  - PS-03: what a monitoring's check tells the monitoring page; since PR 2 also the service's warnings that last (the
    //    start's note about a search's dates, a request tried again while its check searches, the marker not removed);
    //  - PS-09: the settings pages' Revert, offered and run whatever was entered;
    //  - the cross-interface scenarios every modern interface is given the same way (CampertronParity.ParityRun and
    //    ParityGuided, one file for the three suites): the manual search, the monitoring's check, the guided setup, and a
    //    settings package the interactive console exports and this web UI imports;
    //  - PS-12: the few things each interface writes for itself and must keep alike (the guided search step's settings,
    //    the import preview's parts, the words for whether a secret's environment variable is set, a form's actions).
    // recreation.gov is answered in memory, an email and an ntfy notification are recorded by their seams and never sent,
    // the campground data is a list in memory or the cache's own files, and every folder is the test's own.
    [NonParallelizable]
    public class ParitySyncWebTests
    {
        private static readonly TimeSpan Long = TimeSpan.FromSeconds(30);
        private MonitoringPageTests Monitoring = null!;
        private TransferPageTests Transfer = null!;
        private Func<HttpMessageHandler> OriginalHandler = null!;
        private InteractiveTransferSeams OriginalConsoleTransfer = null!;
        private Counting Ntfy = null!;
        private readonly List<string> Scratch = new();

        [SetUp]
        public void SetUp()
        {
            Monitoring = new MonitoringPageTests();
            Monitoring.SetUp();
            Transfer = new TransferPageTests();
            Transfer.SetUp();
            OriginalHandler = NtfyPublisher.CreateHandler;
            OriginalConsoleTransfer = InteractiveTransfer.Seams;
            Ntfy = new Counting();
            NtfyPublisher.CreateHandler = () => Ntfy;
            Scratch.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            InteractiveTransfer.Seams = OriginalConsoleTransfer;
            NtfyPublisher.CreateHandler = OriginalHandler;
            Transfer.TearDown();
            Monitoring.TearDown();
            Ntfy.Dispose();
            foreach (string Folder in Scratch.Where(Directory.Exists))
            {
                Directory.Delete(Folder, true);
            }
        }

        // ntfy's server as the tests have it: every request counted, none sent
        private sealed class Counting : HttpMessageHandler
        {
            internal int Seen;
            protected override HttpResponseMessage Send(HttpRequestMessage Request, CancellationToken Cancel)
            {
                Interlocked.Increment(ref Seen);
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"id\":\"parity1\"}") };
            }
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage Request, CancellationToken Cancel) => Task.FromResult(Send(Request, Cancel));
        }

        private sealed class Nothing : IDisposable
        {
            public void Dispose()
            {
            }
        }

        private string NewFolder()
        {
            string Folder = WebTestHost.NewFolder();
            Scratch.Add(Folder);
            return Folder;
        }

        private static XElement? Element(WebPage Page, string Id) => SettingsForm.Element(Page, Id);
        private static string Iso(DateTime Day) => Day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        // ---- PS-01: web mode's start and autoRefresh ----

        // a General.yaml whose automatic refresh is on and long due: refreshed in 2020, every 30 days
        internal static string DueGeneral(string OutputTo) =>
            "outputTo: " + OutputTo + "\nrefreshRidbDataDayInterval: 30\nlastRidbDataRefresh: 2020-01-02T03:04:05.0000000Z\nautoRefresh: true\n";

        private sealed class WebModeRun : IAsyncDisposable
        {
            internal WebHostSettings Settings = null!;
            internal readonly CancellationTokenSource Stop = new();
            internal Task<int> Run = Task.FromResult(-1);
            internal WebApplication? App;
            internal readonly List<string> Lines = new();
            internal readonly List<string> Warnings = new();
            internal readonly List<string> Errors = new();
            internal Uri Root => new Uri("http://127.0.0.1:" + CampertronWebHost.EndPoints(App!).Single().Port + "/");

            public async ValueTask DisposeAsync()
            {
                Stop.Cancel();
                await Run;
                Stop.Dispose();
            }
        }

        // web mode as the console starts it (WebMode.Run: the start's checks, the listening, then the monitoring's start with
        // the host), on a background thread until the test stops it; returns once it listens or has ended
        private static async Task<WebModeRun> StartWebMode(Action<WebHostSettings> Configure)
        {
            var Web = new WebModeRun();
            Web.Settings = new WebHostSettings
            {
                Port = 0,
                Line = Text => { lock (Web.Lines) { Web.Lines.Add(Text); } },
                Warning = Text => { lock (Web.Warnings) { Web.Warnings.Add(Text); } },
                Error = (Text, Details) => { lock (Web.Errors) { Web.Errors.Add(Text); Web.Errors.AddRange(Details); } },
                UtcNow = () => new DateTime(2026, 11, 23, 12, 0, 0, DateTimeKind.Utc),
                PasswordIterations = WebTestHost.Iterations,
                MachineName = "campbox"
            };
            Configure(Web.Settings);
            var Listening = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            Web.Run = Task.Run(() =>
            {
                try
                {
                    return WebMode.Run(Web.Settings, WebArguments.Parse(new[] { "--web", "--listen", "127.0.0.1" }), Web.Stop.Token, App => { Web.App = App; Listening.TrySetResult(true); });
                }
                finally
                {
                    Listening.TrySetResult(false);
                }
            });
            Assert.That(await Listening.Task, Is.True, "web mode did not start: " + string.Join(" | ", Web.Errors));
            return Web;
        }

        private static async Task<Browser> SignIn(Uri Root)
        {
            var Signed = new Browser(Root);
            await Signed.Get("/signin");
            WebPage Result = await Signed.Post("/signin", ("Password", WebTestHost.Password));
            Assert.That(Result.Status, Is.EqualTo(HttpStatusCode.Redirect), "the test sign-in failed");
            return Signed;
        }

        // PS-01 (D-A: this stays). Web mode's start, as the console runs it, with a General.yaml whose automatic refresh is on
        // and long due, and with its monitoring starting with it (outputTo: Ntfy): the monitoring starts and checks, the
        // campground data is prepared as every start prepares it, and no refresh is started, downloaded or recorded; General.yaml
        // stays byte for byte. The system page says how old the data is and offers the refresh, which is the user's to start.
        // Characterization: the General.yaml page of this same web UI still says, in the shared form's sentence, that
        // Campertron refreshes the data at each start
        [TestCase(false)]
        [TestCase(true)]
        public async Task WebModesStart_WithAutoRefreshOnAndLongDue_StartsItsMonitoring_AndRefreshesNothing(bool Container)
        {
            string Folder = NewFolder();
            string Cache = NewFolder();
            ParityRun.WriteCampground(Cache);
            string General = Path.Join(Folder, "General.yaml");
            File.WriteAllText(General, DueGeneral("Ntfy"));
            File.WriteAllText(Path.Join(Folder, "Ntfy.yaml"), GuidedSetupPageTests.ValidNtfy);
            File.WriteAllText(Path.Join(Folder, ParityRun.SearchFile), ParityRun.SearchText());
            //a placeholder for the campground data, never opened: the cache holds every detail (as the monitoring page's tests)
            File.WriteAllText(Path.Join(Folder, "RecreationDotOrg.db"), string.Empty);
            Assert.That(new WebPasswordFile(Folder).Create(WebTestHost.Password, WebTestHost.Iterations), Is.True);
            MonitoringPageTests.Answer = Url => ParityRun.MonthOf(Url) == ParityRun.MonthA ? ParityRun.MonthABody() : MonitoringPageTests.Nothing(Url);
            var Refresh = new SystemPageTests.FakeRefresh();
            var Waits = new MonitoringPageTests.Waits();
            int Prepared = 0;

            await using WebModeRun Web = await StartWebMode(Settings =>
            {
                Settings.SettingsFolder = Folder;
                Settings.CachePath = Cache;
                Settings.ContainerMode = Container;
                Settings.PrepareCampgroundData = () => Interlocked.Increment(ref Prepared);
                Settings.Campgrounds = () => new List<CampgroundPickerEntry>();
                Settings.Monitoring = new WebMonitoringSeams { Wait = Waits.Wait };
                Settings.Refresh = new WebRefreshSeams { Run = Refresh.Run };
            });
            //the monitoring that started with web mode has checked once and waits for its next check
            Waits.Await();
            MonitoringControlView View = ((WebMonitoring)Web.App!.Services.GetService(typeof(WebMonitoring))!).Controller.View();
            Assert.That(View.Status.IsRunning, Is.True, "the monitoring started with web mode");
            Assert.That(View.LastCheck!.NewOpenings, Is.EqualTo(ParityRun.Open.Length));
            Assert.That(MonitoringPageTests.Published, Has.Count.EqualTo(1), "the check notified (recorded by the seam, never sent)");

            Assert.That(Refresh.Calls, Is.Zero, "no refresh was started by the start or by the monitoring's start");
            Assert.That(Volatile.Read(ref Prepared), Is.GreaterThan(0), "the campground data was prepared as every start prepares it");
            Assert.That(File.ReadAllText(General), Is.EqualTo(DueGeneral("Ntfy")), "General.yaml as it was: no refresh was recorded");
            Assert.That(MonitoringPageTests.Requested.All(Url => Url.Contains("/api/camps/availability/campground/", StringComparison.Ordinal)), Is.True, "only a check's months were asked for");

            using Browser Owner = await SignIn(Web.Root);
            WebPage System = await Owner.Get(SystemPageTests.Address);
            XElement Facts = System.Xml().Descendants("dl").Single(D => (string?)D.Attribute("id") == "configuration");
            int Item = CurrentConfiguration.Labels.ToList().IndexOf("RIDB refresh");
            Assert.That(Facts.Elements("dd").ElementAt(Item).Value, Does.Contain("2020").And.Contain("days ago"), "the page says when the data was last refreshed: in 2020");
            Assert.That(System.Xml().Descendants("button").Select(B => B.Value.Trim()), Does.Contain(RefreshWording.RefreshLabel), "the refresh is offered, for the user to start");
            Assert.That(SystemPageTests.CancelForm(System), Is.Null, "no refresh is running");

            //since v0.6.0's PR 3 (D182, PS-01's words): the same web UI's General.yaml page says which starts refresh the data, and
            //that the web UI's is none of them (until then it said "At each start, Campertron refreshes the campground data")
            WebPage Settings_ = await Owner.Get("/settings/general");
            Assert.That(Element(Settings_, "f-autoRefresh")!.Attribute("checked"), Is.Not.Null);
            Assert.That(Settings_.Text(), Does.Contain("When the interval has passed since the last refresh, the campground data is refreshed at a start of the desktop app, the classic console or CampertronConsole --monitor; the interactive console and the web UI never refresh it at their start. You can also refresh it yourself in every interface. If the desktop app's automatic refresh fails or is canceled, it opens with the installed data and a warning; no refresh can be canceled once the new data is being installed."));
            Assert.That(Settings_.Text(), Does.Not.Contain("At each start"));

            Assert.That(Refresh.Calls, Is.Zero, "looking at the pages starts no refresh");
            Assert.That(Web.Errors, Is.Empty);
            Assert.That(string.Join("\n", Web.Lines.Concat(Web.Warnings)), Does.Not.Contain("refresh").And.Not.Contain("RIDB").And.Not.Contain("download"), "no console line of a refresh");
            Web.Stop.Cancel();
            Assert.That(await Web.Run, Is.Zero);
            Assert.That(File.ReadAllText(General), Is.EqualTo(DueGeneral("Ntfy")));
        }

        // ---- PS-03: a monitoring's check and the service's warnings ----

        private const string HeavyTraffic = "{\"campsites\":\"We are currently experiencing heavy traffic on our site\"}";
        private const string NoteSearchFile = "Date note.yaml";
        private const string NoteSearchName = "Date note";

        // a second search, on the fixture's own campground, with an entry of searchValueDates that is no date: the start
        // warns of it and ignores it
        private static string NoteSearch() =>
            "displayName: " + NoteSearchName + "\nautoRun: true\ncampgroundID: '" + ResultsPageTests.CampgroundId + "'\ntotalHumans: 2\nsearchBy: SpecificDates\nsearchValue: 0\n" +
            "searchValueDates:\n  - " + Iso(ParityRun.NightA(12)) + "\n  - not-a-date\n" +
            "showMonday: true\nshowTuesday: true\nshowWednesday: true\nshowThursday: true\nshowFriday: true\nshowSaturday: true\nshowSunday: true\nconsecutiveDays: 1\n";

        // The shared scenario's answers as the monitoring's tests give them (an answer's body for a month's address; the web
        // UI's monitoring has no seam for an answer's HTTP status or for a check's waits): the answered month as ParityRun
        // answers it, the month after it recreation.gov's heavy-traffic answer (asked for three times, a second apart, then
        // not checked), and nothing open at the fixture's own campground
        private static string CheckAnswer(string Url)
        {
            if (!Url.Contains("/campground/" + ParityRun.CampgroundId + "/", StringComparison.Ordinal))
            {
                return MonitoringPageTests.Nothing(Url);
            }
            return ParityRun.MonthOf(Url) == ParityRun.MonthA ? ParityRun.MonthABody() : HeavyTraffic;
        }

        // every event the monitoring service itself raises for one check of the settings folder's copy (a service of the
        // test's own, its waits taking no time): what a host is told
        private List<(MonitoringEventKind Kind, string? Text)> EventsOfOneCheck(string Folder, string Cache)
        {
            string Copy = NewFolder();
            string CacheCopy = NewFolder();
            foreach (string Yaml_ in Directory.GetFiles(Folder, "*.yaml"))
            {
                File.Copy(Yaml_, Path.Join(Copy, Path.GetFileName(Yaml_)));
            }
            foreach (string Detail in Directory.GetFiles(Cache))
            {
                File.Copy(Detail, Path.Join(CacheCopy, Path.GetFileName(Detail)));
            }
            var Events = new ConcurrentQueue<(MonitoringEventKind, string?)>();
            using var Checked = new ManualResetEventSlim(false);
            var Service = new MonitoringService(new MonitoringOptions
            {
                Report = Event => Events.Enqueue((Event.Kind, Event.Text)),
                CheckWait = (Delay, Token) => { },
                Wait = (Delay, Token) =>
                {
                    Checked.Set();
                    Token.WaitHandle.WaitOne();
                }
            });
            try
            {
                MonitoringStartResult Started = Service.Start(new CampertronInternalConfig
                {
                    ConfigPath = Copy,
                    CachePath = CacheCopy,
                    GeneralConfig = new GeneralConfig { OutputTo = OutputType.Email },
                    EmailConfig = Yaml.EmailConfigGetExisting(Copy)
                });
                Assert.That(Started.Started, Is.True, string.Join(" | ", Started.Lines));
                Assert.That(Checked.Wait(Long), Is.True, "the service's own check ended");
            }
            finally
            {
                Service.Stop();
            }
            return Events.ToList();
        }

        // PS-03. One check of the web UI's monitoring with the shared scenario's answers. The monitoring service raises
        // warnings for the check: a search's date that is no date (at the start), each further attempt of a request, the
        // month that was not checked with its search, campground, month and number of requests, and the campsite the
        // campground data does not have; with a Camp.History marker that cannot be removed, that too. The page's line of the
        // last check says how many months were not checked and why, and the campsite that was not matched, both from the
        // check's own report (never the service's warning text, which names the month and the search).
        // Since v0.6.0's PR 2 the page also says, as warnings in its status: the start's note about the search's date, for as
        // long as that start is shown, and, while the check searches and a request is tried again, one notice of it, which is
        // gone when the check has reported; and with the check, last in its line, the marker that could not be removed. The
        // web UI's console lines are as they were: the monitoring's start, and no warning
        [Test]
        public async Task AMonitoringsCheck_SaysItsOpeningsTheMonthsNotCheckedAndTheCampsiteNotMatched_AndTheDatesNoteTheRequestTriedAgainAndTheMarker()
        {
            MonitoringPageTests.Answer = CheckAnswer;
            await using MonitoringPageTests.MonitoringHost M = await MonitoringPageTests.MonitoringHost.Start();
            ParityRun.WriteCampground(M.Cache);
            File.WriteAllText(M.In(ParityRun.SearchFile), ParityRun.SearchText());
            File.WriteAllText(M.In(NoteSearchFile), NoteSearch());

            //what the service tells a host for this check
            List<(MonitoringEventKind Kind, string? Text)> Events = EventsOfOneCheck(M.Folder, M.Cache);
            List<string> Warnings = Events.Where(E => E.Kind == MonitoringEventKind.Warning).Select(E => E.Text!).ToList();
            string Month = ParityRun.MonthB.ToString("Y", CultureInfo.CurrentCulture);
            string DateNote = "search \"" + NoteSearchName + "\": \"not-a-date\" in searchValueDates is not a date and is ignored.";
            string Retry = "Heavy traffic at recreation.gov (" + ParityRun.CampgroundName + ", " + Month + "); retrying in 1 second.";
            string NotChecked = "\"" + ParityRun.SearchName + "\": recreation.gov reported heavy traffic, so this month was not checked. (" + ParityRun.CampgroundName + ", " + Month + ", HTTP 200, 3 requests)";
            string NotMatched = "1 campsite in recreation.gov's answers for " + ParityRun.CampgroundName + " could not be matched to Campertron's campground data, so its availability is not shown. " +
                "Refreshing the campground data may add it.";
            string NotRemoved = NotificationHistory.NotRemovedText(1);
            Assert.That(Warnings.Distinct(), Is.EquivalentTo(new[] { DateNote, Retry, NotChecked, NotMatched }), "the service's warnings of one check");
            Assert.That(Warnings.Count(W => W == Retry), Is.EqualTo(2), "a warning before the second and the third request of the month");
            Assert.That(Events.Count(E => E.Kind == MonitoringEventKind.CheckReported), Is.EqualTo(1));
            MonitoringPageTests.Emails.Clear();
            MonitoringPageTests.Requested.Clear();

            //the same check in the web UI, with a Camp.History marker it cannot remove; the third request of the month that is
            //tried again waits, so the page can be read while the check searches
            string Marker = ParityRun.KeepAMarker(M.Folder);
            using var Second = new ManualResetEventSlim(false);
            using var GoOn = new ManualResetEventSlim(false);
            using var Third = new ManualResetEventSlim(false);
            using var Go = new ManualResetEventSlim(false);
            int Asked = 0;
            MonitoringPageTests.Answer = Url =>
            {
                if (Url.Contains("/campground/" + ParityRun.CampgroundId + "/", StringComparison.Ordinal) && ParityRun.MonthOf(Url) == ParityRun.MonthB)
                {
                    int Request = Interlocked.Increment(ref Asked);
                    if (Request == 2)
                    {
                        Second.Set();
                        GoOn.Wait(Long);
                    }
                    else if (Request == 3)
                    {
                        Third.Set();
                        Go.Wait(Long);
                    }
                }
                return CheckAnswer(Url);
            };
            using Browser Owner = await M.Host.SignedIn();
            try
            {
                await MonitoringPageTests.Act(Owner, "start", await Owner.Get("/monitoring"));

                //the first further attempt: said without a count, and the page's status part names it for the page that
                //updates by itself, so the next attempt is another state of that part
                Assert.That(Second.Wait(Long), Is.True, "the month was asked for a second time");
                WebPage First = await Owner.Get("/monitoring");
                Assert.That(MonitoringPageTests.Said(First, "retrying"), Does.StartWith("Warning: Trying again. At ").And.EndWith(": " + Retry));
                GoOn.Set();
                Assert.That(Third.Wait(Long), Is.True, "the month was asked for a third time");

                //while the check searches: the start's note and the one notice of the request that is tried again, as warnings
                WebPage During = await Owner.Get("/monitoring");
                Assert.That(MonitoringPageTests.Said(During, "start-notes"), Is.EqualTo("Warning: " + DateNote));
                Assert.That(MonitoringPageTests.Said(During, "retrying"), Does.StartWith("Warning: Trying again. At ").And.EndWith(": " + Retry + " 2 further attempts in this check so far."));
                Assert.That(During.Body, Does.Contain("<div class=\"message warning\" id=\"start-notes\">").And.Contain("<div class=\"message warning\" id=\"retrying\">"),
                    "the page's own warning blocks, their severity in words");
                Assert.That(During.Body, Does.Not.Contain("not-a-date\" in").And.Contain("&quot;not-a-date&quot;"), "a file's text is encoded");
                Assert.That(MonitoringLiveTests.PartOf(During, WebMonitoringLive.StatusPart), Is.Not.EqualTo(MonitoringLiveTests.PartOf(First, WebMonitoringLive.StatusPart)),
                    "a further attempt changes the status part: an open page shows it without being asked");
                string LiveDuring = WebUtility.HtmlDecode((await Owner.Get("/monitoring?handler=view")).Body);
                Assert.That(LiveDuring, Does.Contain("Warning: " + DateNote).And.Contain(Retry), "the page that updates by itself has them too");
            }
            finally
            {
                GoOn.Set();
                Go.Set();
            }
            M.Waits.Await();
            WebPage Page = await MonitoringPageTests.Waiting(Owner);
            string Text = Page.Text();

            MonitoringControlCheck Check = M.Monitoring.Controller.View().LastCheck!;
            Assert.That(Check.NewOpenings, Is.EqualTo(ParityRun.Open.Length), "the open nights of the shared scenario");
            Assert.That(Check.MonthsNotChecked, Is.EqualTo(1));
            Assert.That(MonitoringPageTests.Requested.Count(Url => Url.Contains(ParityRun.CampgroundId, StringComparison.Ordinal) && ParityRun.MonthOf(Url) == ParityRun.MonthB), Is.EqualTo(3),
                "at most three requests for a month");
            Assert.That(MonitoringPageTests.Emails, Has.Count.EqualTo(2), "a check with news emails each of its searches, also the one without an opening (recorded, never sent)");
            Assert.That(MonitoringPageTests.Said(Page, "check-summary"), Does.StartWith("Check 1 at ").And.EndWith(": 2 searches, 4 new openings; 2 of 2 emails sent. " +
                "1 month was not checked (recreation.gov reported heavy traffic). " + NotMatched + " " + NotRemoved), "the marker that could not be removed: last in the check's line");
            Assert.That(File.Exists(Path.Join(Marker, "kept.txt")), Is.True, "the marker is kept, as the warning says");
            Assert.That(MonitoringPageTests.Said(Page, "shown-heading"), Is.EqualTo(ParityRun.SearchName));
            Assert.That(Text, Does.Contain(MonitoringWording.SomeMonthsNotChecked), "the search is marked: some of its months were not checked");
            Assert.That(Text, Does.Contain("Booking page of Site Alder").And.Contain("Booking page of Site Birch").And.Contain("Booking page of Site Cedar"));
            Assert.That(Page.Body, Does.Not.Contain(ParityRun.Stranger), "the campsite that was not matched is counted, never named");

            //after the check: the start's note lasts with the start, nothing is tried again any more, and the service's
            //warning for the month (which names the search, the month and the requests) is still not the page's
            Assert.That(MonitoringPageTests.Said(Page, "start-notes"), Is.EqualTo("Warning: " + DateNote));
            Assert.That(Page.Body, Does.Not.Contain("id=\"retrying\""));
            string Live = (await Owner.Get("/monitoring?handler=view")).Body + (await Owner.Get("/monitoring?handler=progress")).Body;
            string Console_ = string.Join("\n", M.Host.Lines.Concat(M.Host.Warnings).Concat(M.Host.Errors));
            foreach (string Said in new[] { Page.Body, Live, Console_ })
            {
                string Shown = WebUtility.HtmlDecode(Said);
                Assert.That(Shown, Does.Not.Contain("retrying in").And.Not.Contain("Heavy traffic at recreation.gov"), "no attempt of a request is said once the check has ended");
                Assert.That(Shown, Does.Not.Contain(Month + ", HTTP 200, 3 requests").And.Not.Contain("so this month was not checked"), "which month of which search was not checked is not said");
                Assert.That(Shown, Does.Not.Contain(M.Folder).And.Not.Contain(M.Cache), "no folder");
            }
            Assert.That(WebUtility.HtmlDecode(Live), Does.Contain("Warning: " + DateNote).And.Contain(NotRemoved));
            Assert.That(Console_, Does.Not.Contain("not-a-date").And.Not.Contain("Camp.History"), "the web UI's console lines are as they were");
            Assert.That(M.Host.Warnings, Is.Empty);
            Assert.That(M.Host.Lines.Where(L => L.StartsWith(WebMonitoring.LinePrefix, StringComparison.Ordinal)).ToList(), Has.Count.EqualTo(1), "the monitoring's one console line: its start");
        }

        // ---- PS-09: Revert on the settings pages ----

        private static XElement RevertButton(WebPage Page) => Page.Xml().Descendants("button").Single(B => (string?)B.Attribute("name") == "action" && (string?)B.Attribute("value") == "revert");

        // PS-09 (characterization: v0.6.0's PR 3 brings the desktop GUI to this). The settings pages offer Revert changes whenever the file can be edited, whatever was
        // entered, and a POST of it always runs: with nothing entered, with a valid change, with an entry the form refuses as
        // the only entry (the shared form's own Revert command is available only while the form has a change it accepted), and
        // for a saved file with a problem. It gives the file's values back, says the changes were reverted also when there
        // were none, and writes nothing
        [Test]
        public async Task Revert_IsOfferedWheneverTheFileCanBeEdited_AndRuns_AlsoWhenARefusedEntryIsTheOnlyOne()
        {
            await using WebTestHost Host = await WebTestHost.Start(WithPassword: true);
            string General = Path.Join(Host.Folder, "General.yaml");
            string Text = "outputTo: Console\nrefreshRidbDataDayInterval: 30\nlastRidbDataRefresh: 2026-11-20T00:00:00.0000000Z\nautoRefresh: false\n";
            File.WriteAllText(General, Text);
            using Browser Owner = await Host.SignedIn();
            const string Address = "/settings/general";
            const string Reverted = "Your changes to General.yaml were reverted.";

            //nothing entered: offered, and it runs
            WebPage Clean = await Owner.Get(Address);
            Assert.That(RevertButton(Clean).Attribute("disabled"), Is.Null, "offered with nothing entered");
            Assert.That(RevertButton(Clean).Value, Is.EqualTo(InteractiveSettingsWording.Revert));
            WebPage CleanReverted = await Owner.Post(Address, SettingsForm.Fields(Clean, "revert").ToArray());
            Assert.That(CleanReverted.Status, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(CleanReverted.Text(), Does.Contain(Reverted));

            //a valid change
            WebPage Changed = await Owner.Post(Address, SettingsForm.Fields(CleanReverted, "check", ("f.refreshRidbDataDayInterval", "12")).ToArray());
            Assert.That(Element(Changed, "f-refreshRidbDataDayInterval")!.Attribute("value")?.Value, Is.EqualTo("12"));
            Assert.That(RevertButton(Changed).Attribute("disabled"), Is.Null);
            WebPage ChangedReverted = await Owner.Post(Address, SettingsForm.Fields(Changed, "revert").ToArray());
            Assert.That(Element(ChangedReverted, "f-refreshRidbDataDayInterval")!.Attribute("value")?.Value, Is.EqualTo("30"));
            Assert.That(ChangedReverted.Text(), Does.Contain(Reverted));

            //an entry the form refuses, and nothing else: offered, and it takes the entry back
            WebPage Refused = await Owner.Post(Address, SettingsForm.Fields(ChangedReverted, "check", ("f.refreshRidbDataDayInterval", "soon")).ToArray());
            Assert.That(Element(Refused, "f-refreshRidbDataDayInterval")!.Attribute("aria-invalid")?.Value, Is.EqualTo("true"));
            Assert.That(Element(Refused, "f-refreshRidbDataDayInterval")!.Attribute("value")?.Value, Is.EqualTo("soon"));
            Assert.That(RevertButton(Refused).Attribute("disabled"), Is.Null, "offered while a refused entry is the only one");
            WebPage RefusedReverted = await Owner.Post(Address, SettingsForm.Fields(Refused, "revert").ToArray());
            Assert.That(Element(RefusedReverted, "f-refreshRidbDataDayInterval")!.Attribute("value")?.Value, Is.EqualTo("30"), "the file's value again");
            Assert.That(Element(RefusedReverted, "f-refreshRidbDataDayInterval")!.Attribute("aria-invalid"), Is.Null);
            Assert.That(Element(RefusedReverted, "error-summary"), Is.Null);
            Assert.That(RefusedReverted.Text(), Does.Contain(Reverted));

            Assert.That(File.ReadAllText(General), Is.EqualTo(Text), "Revert writes nothing");
            Assert.That(File.Exists(General + ".bak"), Is.False);

            //the shared form itself, in the same three states: since D182 (PS-09) its Revert command is available for a change
            //it accepted and for a refused entry alike, as the page's button always was
            GeneralSettingsViewModel Form = new SettingsViewModel(Host.Folder).General;
            Assert.That((Form.IsEditable, Form.RevertCommand.CanExecute(null)), Is.EqualTo((true, false)), "nothing entered");
            Form.RefreshInterval.Text = "soon";
            Assert.That((Form.RefreshInterval.InputError != null, Form.IsDirty, Form.RevertCommand.CanExecute(null)), Is.EqualTo((true, false, true)), "a refused entry alone");
            Form.RefreshInterval.Text = "12";
            Assert.That((Form.IsDirty, Form.RevertCommand.CanExecute(null)), Is.EqualTo((true, true)), "a valid change");

            //a saved file with a problem the validation names (no recipient), and nothing entered: offered, and it runs
            string Email = "smtpServer: smtp.example.invalid\nsmtpPort: 587\nsmtpUsername: web-user\nsendFromAddress: from@example.invalid\n";
            File.WriteAllText(Path.Join(Host.Folder, "Email.yaml"), Email);
            WebPage Stored = await Owner.Get("/settings/email");
            Assert.That(RevertButton(Stored).Attribute("disabled"), Is.Null);
            WebPage StoredReverted = await Owner.Post("/settings/email", SettingsForm.Fields(Stored, "revert").ToArray());
            Assert.That(StoredReverted.Status, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(StoredReverted.Text(), Does.Contain("Your changes to Email.yaml were reverted."));
            Assert.That(File.ReadAllText(Path.Join(Host.Folder, "Email.yaml")), Is.EqualTo(Email));
        }

        // ---- the shared scenario: one manual search ----

        // every sentence of the page's main part, its markup decoded (WebPage.Text joins the text nodes)
        private static async Task<List<WebPage>> ResultPages(Browser Owner, WebPage First)
        {
            var Pages = new List<WebPage> { First };
            WebPage Page = First;
            while (Page.Xml().Descendants("a").FirstOrDefault(A => A.Value == ResultsWording.NextRows) is XElement Next)
            {
                Page = await Owner.Get((string)Next.Attribute("href")!);
                Assert.That(Page.Status, Is.EqualTo(HttpStatusCode.OK));
                Pages.Add(Page);
                Assert.That(Pages, Has.Count.LessThan(50), "the result's pages end");
            }
            return Pages;
        }

        // The manual search every modern interface is given (ParityRun), through the results page as a user runs it. The
        // page shows every sentence the shared layer gives for the same folders: the summary, the warning for the campsite the
        // campground data does not have, the search's status, counts and months (which was checked, which was not, and why),
        // the month's problem, the two stays with whether one campsite is open every night, each night and each opening's
        // campsite. The other interfaces' suites are given the same scenario and the same sentences. The campsite that was not
        // matched is in no answer; the run wrote nothing to the settings folder
        [Test]
        public async Task TheSharedManualSearch_ShowsEverySentenceOfTheSharedLayer_AndNeverTheCampsiteNotMatched()
        {
            string Cache = string.Empty;
            var Asked = new ConcurrentQueue<DateTime>();
            await using WebTestHost Host = await SearchesPageTests.Start(Configure: Settings =>
            {
                Cache = Settings.SettingsFolder + "-cache";
                Scratch.Add(Cache);
                ParityRun.WriteCampground(Cache);
                Settings.CachePath = Cache;
                SearchHostOptions Bounds = ParityRun.Options();
                Settings.Results = new WebResultsSeams
                {
                    Options = new SearchHostOptions
                    {
                        Transport = (Request, Token) =>
                        {
                            Asked.Enqueue(Request.Month);
                            return ParityRun.Send(Request, Token);
                        },
                        RetryDelay = Bounds.RetryDelay,
                        HeavyTrafficDelay = Bounds.HeavyTrafficDelay
                    }
                };
            });
            File.WriteAllText(Path.Join(Host.Folder, "General.yaml"), "outputTo: Console\nrefreshRidbDataDayInterval: 30\nlastRidbDataRefresh: 2026-01-01T00:00:00.0000000Z\nautoRefresh: false\n");
            File.WriteAllText(Path.Join(Host.Folder, ParityRun.SearchFile), ParityRun.SearchText());
            using Browser Owner = await Host.SignedIn();
            string Before = ResultsPageTests.Snapshot(Host.Folder);

            WebPage Page = await Owner.Get("/results");
            Assert.That(ResultsPageTests.Checked(Page, ParityRun.SearchFile), Is.True, "the enabled search is chosen");
            WebPage Started = await ResultsPageTests.Act(Owner, "/results?handler=start", ResultsPageTests.Fields(Page));
            WebPage Done = await ResultsPageTests.Ended(Owner);
            List<WebPage> Pages = await ResultPages(Owner, Done);
            string Shown = string.Join("\n", Pages.Select(P => P.Text()));

            ResultsOutcome Layer = ParityRun.Anchor(Host.Folder, Cache);
            List<string> Sentences = ParityRun.Sentences(Layer);
            Assert.That(Sentences, Has.Count.GreaterThan(12), "the shared layer's sentences of this run");
            foreach (string Sentence in Sentences)
            {
                Assert.That(Shown, Does.Contain(Sentence), "the results page shows the shared layer's sentence");
            }
            Assert.That(ResultsPageTests.Status(Done), Does.StartWith(Layer.Summary), "the status is the run's summary, then its time");
            Assert.That(Asked.Count(Month => Month == ParityRun.MonthA), Is.EqualTo(1));
            Assert.That(Asked.Count(Month => Month == ParityRun.MonthB), Is.EqualTo(3), "the month that is not answered: three requests, then not checked");
            Assert.That(Asked, Has.Count.EqualTo(4));
            foreach (WebPage Answer in Pages.Append(Page).Append(Started))
            {
                Assert.That(Answer.Body, Does.Not.Contain(ParityRun.Stranger), "the campsite that was not matched is in no answer");
            }
            Assert.That(ResultsPageTests.Snapshot(Host.Folder), Is.EqualTo(Before), "a manual search writes nothing to the settings folder: no Camp.History, no lock, no setting");
            Assert.That(MonitoringPageTests.Emails, Is.Empty);
            Assert.That(MonitoringPageTests.Published, Is.Empty);
        }

        // ---- the shared scenario: the guided setup ----

        // The guided setup every modern interface is taken through with the same answers (ParityGuided), through this web
        // UI's own pages and POSTs: ntfy turned on and saved, a new search with its campground, enabled and saved, the
        // monitoring turned on. What it leaves saved is the meaning the scenario expects of every interface (ParityGuided.Expected,
        // one list for the three suites): every key and value, and the monitoring's start finds nothing to refuse. Nothing is
        // sent and nothing started
        [Test]
        public async Task TheSameAnswers_LeaveTheSavedMeaningEveryInterfaceLeaves()
        {
            await using WebTestHost Host = await GuidedSetupPageTests.Start();
            ParityGuided.WriteStart(Host.Folder);
            using Browser Owner = await Host.SignedIn();

            //step 1: ntfy; step 2: ntfy turned on, Save and continue
            Assert.That((await Owner.Get("/guided-setup/ntfy")).Location, Is.EqualTo("/guided-setup/ntfy/notifications"), "turned off: the method resumes at its settings");
            const string Notifications = "/guided-setup/ntfy/notifications";
            WebPage Step2 = await Owner.Get(Notifications);
            WebPage On = await Owner.Post(Notifications, GuidedForm.Fields(Step2, Notifications, "continue", ("f.enabled", "true")).ToArray());
            Assert.That(On.Location, Is.EqualTo("/guided-setup/ntfy/search"), On.Body);

            //step 3: New search, its campground, enabled, Save and continue
            const string List = "/guided-setup/ntfy/search";
            WebPage Step3 = await Owner.Get(List);
            WebPage Created = await Owner.Post(List + "?handler=create", GuidedForm.Fields(Step3, List, null, ("new.name", ParityGuided.SearchName)).ToArray());
            Assert.That(Created.Location, Is.EqualTo("/guided-setup/ntfy/search/" + Uri.EscapeDataString(ParityGuided.SearchFile)));
            string Address = Created.Location!;
            WebPage Editor = await Owner.Get(Address);
            WebPage Used = await Owner.Post(Address, GuidedForm.Fields(Editor, Address, "use-campground-id", ("campground.id", SearchesPageTests.Campground)).ToArray());
            WebPage Ready = await Owner.Post(Address, GuidedForm.Fields(Used, Address, "continue", ("f.autoRun", "true")).ToArray());
            Assert.That(Ready.Location, Is.EqualTo("/guided-setup/ntfy/turn-on"), Ready.Body);

            //step 4: the monitoring turned on
            const string TurnOn = "/guided-setup/ntfy/turn-on";
            WebPage Step4 = await Owner.Get(TurnOn);
            WebPage TurnedOn = await Owner.Post(TurnOn + "?handler=turnon", GuidedForm.Fields(Step4, TurnOn, null).ToArray());
            Assert.That(TurnedOn.Location, Is.EqualTo("/guided-setup/ntfy/done"), TurnedOn.Body);
            WebPage Done = await Owner.Get("/guided-setup/ntfy/done");

            Assert.That(ParityGuided.Meaning(Host.Folder), Is.EqualTo(ParityGuided.Expected(SearchesPageTests.Campground)));
            Assert.That(Done.Text(), Does.Contain(GuidedSetupWording.DoneHeading(GuidedSetupMethod.Ntfy)));
            Assert.That(Ntfy.Seen, Is.Zero, "no ntfy request: nothing was tested or sent");
            Assert.That(MonitoringPageTests.Published, Is.Empty);
            Assert.That(MonitoringPageTests.Emails, Is.Empty);
            Assert.That(Host.Service<WebMonitoring>().Controller.View().Status.IsRunning, Is.False, "turning it on starts nothing");
            Assert.That(Directory.GetFileSystemEntries(Host.Folder).Select(Path.GetFileName), Has.None.EqualTo("Camp.History").And.None.EqualTo("Campertron.monitoring.lock"));
            foreach (WebPage Page in new[] { Step3, Editor, Used, Step4, Done })
            {
                Assert.That(Page.Body, Does.Not.Contain(ParityGuided.Topic), "the topic is shown only in Ntfy.yaml's editor");
            }
        }

        // ---- a settings package: exported by the interactive console, imported by the web UI ----

        private const string Passphrase = "cnry-parity-passphrase-horse-staple";
        private const string SenderPassword = "cnry-parity-smtp-password-4410";
        private const string SenderTopic = "cnry-parity-ntfy-topic-8802";

        // Export in one interface, Import in another. The library's interactive console (its own Export and Import menu, at
        // the tests' scripted terminal) exports a settings folder with its secrets into an encrypted package file outside it;
        // this web UI's transfer page uploads that file, asks its passphrase, previews and applies it into its own, different
        // settings folder. The receiver's settings and search files then mean what the sender's do, but for what an import
        // keeps of this computer (when its data was last refreshed, and the web UI's own Web.yaml) and for where the SMTP
        // password is kept (a file of its own, never Email.yaml). No secret and no passphrase is in a line the console wrote,
        // in an answer of the web UI or in its console lines
        [Test]
        public async Task APackageTheInteractiveConsoleExports_IsImportedByTheWebUI_WithTheSendersMeaning()
        {
            string Sender = NewFolder();
            string Outside = NewFolder();
            string Package_ = Path.Join(Outside, "settings.package");
            File.WriteAllText(Path.Join(Sender, "General.yaml"), "# the sender's settings\noutputTo: Ntfy\nrefreshRidbDataDayInterval: 14\nlastRidbDataRefresh: '2026-10-01T08:00:00.0000000Z'\nautoRefresh: false\n");
            File.WriteAllText(Path.Join(Sender, "Email.yaml"), "smtpServer: mail.example.invalid\nsmtpPort: 587\nsmtpUsername: there@example.invalid\nsmtpPassword: " + SenderPassword
                + "\nsendToAddressList:\n- there@example.invalid\nsendFromAddress: there@example.invalid\n");
            File.WriteAllText(Path.Join(Sender, "Ntfy.yaml"), "enabled: true\nserver: https://ntfy.example.invalid\ntopic: " + SenderTopic + "\n");
            File.WriteAllText(Path.Join(Sender, "Alpha.yaml"), ResultsPageTests.Search("First trip"));
            File.WriteAllText(Path.Join(Sender, "Bravo.yaml"), ResultsPageTests.Search("Second trip", AutoRun: false));
            List<string> SenderMeaning = ParityGuided.Meaning(Sender);

            //the interactive console exports: both secrets included, so the package is encrypted with a passphrase typed twice
            InteractiveTransfer.Seams = new InteractiveTransferSeams { PollInterval = TimeSpan.FromMilliseconds(5), WhenAskedToStop = Ask => new Nothing() };
            var Terminal = new MenuTerminal(new Pick(IW.ExportAndImport), new Pick(IW.Export),
                new Pick("SECRET the SMTP password: left out"), new Pick("SECRET ntfy's topic: left out"), new Pick(IW.ContinueExport),
                TerminalInput.Line(Package_), TerminalInput.Line(Passphrase), TerminalInput.Line(Passphrase), TerminalInput.Line("y"),
                new Pick("Back to the main menu"), new Pick("Exit"));
            var Console_ = new InteractiveSession(Terminal, typeof(InteractiveConsole).Assembly, () => new DateTime(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc),
                () => new CampertronInternalConfig { ConfigPath = Sender, CachePath = Path.Join(Outside, "cache"), ContainerMode = false });
            Assert.That(InteractiveConsole.Run(Console_), Is.Zero);
            Assert.That(File.Exists(Package_), Is.True, "the console wrote the package: " + Terminal.AllText);
            byte[] Bytes = File.ReadAllBytes(Package_);
            Assert.That(ParityGuided.Meaning(Sender), Is.EqualTo(SenderMeaning), "an export changes no setting");

            //the web UI imports it into its own settings folder
            var (S, Owner) = await TransferPageTests.Scene(Files: false);
            await using SystemPageTests.SystemHost _ = S;
            using Browser __ = Owner;
            var Answers = new List<WebPage>();
            Answers.Add(await TransferPageTests.ImportToChoices(Owner, Bytes, Passphrase));
            Answers.Add(await TransferPageTests.Preview(Owner));
            WebPage Applied = await TransferPageTests.Apply(Owner);
            Answers.Add(Applied);
            Assert.That(TransferPageTests.Said(Applied, "result"), Is.EqualTo("Info: " + TransferImportWording.Applied));

            //what the receiver's files mean now, against the sender's
            List<string> Received = ParityGuided.Meaning(S.Folder);
            string PasswordFile = Received.Single(L => L.StartsWith("Email.yaml: smtpPasswordFile = ", StringComparison.Ordinal)).Substring("Email.yaml: smtpPasswordFile = ".Length);
            List<string> Expected = SenderMeaning
                .Select(L => L.StartsWith("General.yaml: lastRidbDataRefresh = ", StringComparison.Ordinal) ? "General.yaml: lastRidbDataRefresh = 2026-11-20T00:00:00.0000000Z"
                    : L == "Email.yaml: smtpPassword = " + SenderPassword ? "Email.yaml: smtpPasswordFile = " + PasswordFile : L)
                .ToList();
            Assert.That(Received.OrderBy(L => L, StringComparer.Ordinal), Is.EqualTo(Expected.OrderBy(L => L, StringComparer.Ordinal)),
                "the sender's meaning, but for this computer's last refresh and for where the SMTP password is kept");
            Assert.That(Received, Does.Contain("Ntfy.yaml: topic = " + SenderTopic).And.Contain("General.yaml: outputTo = Ntfy").And.Contain("the monitoring's start: outputTo Ntfy, 2 search files, 0 problems"));
            Assert.That(File.ReadAllText(Path.IsPathRooted(PasswordFile) ? PasswordFile : Path.Join(S.Folder, PasswordFile)), Is.EqualTo(SenderPassword), "the SMTP password, in a file of its own");
            foreach (string Search in new[] { "Alpha.yaml", "Bravo.yaml" })
            {
                Assert.That(File.ReadAllText(S.In(Search)), Is.EqualTo(File.ReadAllText(Path.Join(Sender, Search))), Search + ": byte for byte");
            }
            Assert.That(File.ReadAllText(S.In("Web.yaml")), Is.EqualTo(TransferPageTests.WebText), "the web UI's own Web.yaml is never part of a package");

            //no secret and no passphrase anywhere a person or a log reads
            string Said = Terminal.AllText + "\n" + string.Join("\n", Answers.Select(TransferPageTests.Everything)) + "\n" + string.Join("\n", S.Host.Lines.Concat(S.Host.Warnings).Concat(S.Host.Errors));
            foreach (string Canary in new[] { Passphrase, SenderPassword, SenderTopic })
            {
                Assert.That(Said.Contains(Canary, StringComparison.Ordinal), Is.False, "a secret or the passphrase was written (not repeated here)");
            }
            Assert.That(Ntfy.Seen, Is.Zero);
            Assert.That(MonitoringPageTests.Emails, Is.Empty);
            Assert.That(S.Host.Service<WebMonitoring>().Controller.View().Status.IsRunning, Is.False, "an import starts no monitoring");
            Assert.That(S.Fake.Calls, Is.Zero, "and no refresh");
        }

        // ---- PS-12: what each interface writes for itself and must keep alike ----

        // PS-12. The guided setup's search step shows the same settings of a search in every interface (ParityContracts, one
        // list for the three suites): its name, whether it is enabled, its campground, people, dates and nights; the days of
        // the week and the filters keep their values and are edited on the searches page
        [Test]
        public async Task TheGuidedSearchStep_ShowsTheSearchSettingsEveryInterfaceShows_AndNoOther()
        {
            await using WebTestHost Host = await GuidedSetupPageTests.Start();
            File.WriteAllText(Path.Join(Host.Folder, "Ntfy.yaml"), GuidedSetupPageTests.ValidNtfy);
            File.WriteAllText(Path.Join(Host.Folder, "Trip.yaml"), Yaml.BlankSearchText());
            using Browser Owner = await Host.SignedIn();
            WebPage Page = await Owner.Get("/guided-setup/ntfy/search/Trip.yaml");
            Assert.That(Page.Status, Is.EqualTo(HttpStatusCode.OK));

            //every setting of a search file, by its key (the shared form's own list), and whether the step shows an entry for it
            var Form = new SearchesViewModel(Host.Folder, () => DateTime.Now, SearchesPageTests.Campgrounds,
                () => new FilterChoiceSource(SearchesPageTests.Choices, () => "db", Job => Job(), Job => { Job(); return Task.CompletedTask; }));
            Form.Show();
            Form.SelectedFile = Form.Files.Single();
            List<string> Keys = Form.SelectedFile.FieldList.Select(Field => Field.Key).ToList();
            HashSet<string> Ids = Page.Xml().Descendants().Select(E => (string?)E.Attribute("id")).Where(Id => Id != null).Select(Id => Id!).ToHashSet(StringComparer.Ordinal);
            bool Shows(string Key) => Ids.Contains("f-" + Key) || Ids.Any(Id => Id.StartsWith("f-" + Key + "-", StringComparison.Ordinal));
            Assert.That(Keys, Is.SupersetOf(ParityContracts.GuidedSearchSettings), "the list names settings of a search file");
            Assert.That(Keys.Where(Shows), Is.EquivalentTo(ParityContracts.GuidedSearchSettings));
            Assert.That(Keys.Where(Key => !Shows(Key)), Does.Contain("showMonday").And.Contain("filterMatching").And.Contain("includeEquipment"), "the days and the filters are not on the step");
        }

        // PS-12. The parts of an import's preview have the same names, in the same order, in the web UI and in the interactive
        // console (each writes them itself)
        [Test]
        public void TheImportPreviewsParts_HaveTheInteractiveConsolesNames_InItsOrder()
        {
            Assert.That(new[]
            {
                WebTransferWording.PackageHeading, WebTransferWording.PreviewHeading, WebTransferWording.FilesPart, WebTransferWording.KeptPart, WebTransferWording.SecretsPart,
                WebTransferWording.OutputToPart, WebTransferWording.WarningsPart, WebTransferWording.RefusalsPart, WebTransferWording.BackupPart, WebTransferWording.AfterPart
            }, Is.EqualTo(new[]
            {
                IW.PackageHeading, IW.PreviewHeading, IW.FilesHeading, IW.KeptHeading, IW.SecretsPreviewHeading,
                IW.OutputToHeading, IW.WarningsHeading, IW.RefusalsHeading, IW.BackupHeading, IW.AfterHeading
            }));
        }

        // PS-12, and since v0.6.0's PR 3 PS-04 (D182, TD-78). Whether CAMPERTRON_EMAIL_PASSWORD and CAMPERTRON_NTFY_TOKEN are
        // set is said by the web UI's settings pages in the words every interface shares (SecretVariableWording, their one
        // owner since D182): the same sentence but for how each interface names itself ("this web UI", "this console", "this
        // desktop app"), Yes or No, and the same note. The words are pinned here. Never a value
        [Test]
        public async Task WhetherASecretsVariableIsSet_IsSaidInTheWordsEveryInterfaceShares_YesOrNo_NeverAValue()
        {
            const string Canary = "cnry-parity-variable-5571";
            var Set = new Dictionary<string, string>(StringComparer.Ordinal);
            SmtpPassword.GetEnvironment = Name => Set.TryGetValue(Name, out string? Value) ? Value : null;
            NtfyToken.GetEnvironment = Name => Set.TryGetValue(Name, out string? Value) ? Value : null;
            await using WebTestHost Host = await WebTestHost.Start(WithPassword: true);
            using Browser Owner = await Host.SignedIn();

            Assert.That((SecretVariableWording.Console, SecretVariableWording.Desktop, SecretVariableWording.Web), Is.EqualTo(("this console", "this desktop app", "this web UI")));
            Assert.That(SecretVariableWording.EmailLabel(SecretVariableWording.Console), Is.EqualTo("CAMPERTRON_EMAIL_PASSWORD set where this console runs"));
            Assert.That(SecretVariableWording.NtfyLabel(SecretVariableWording.Console), Is.EqualTo("CAMPERTRON_NTFY_TOKEN set where this console runs"));
            Assert.That(SecretVariableWording.EmailLabel(SecretVariableWording.Web), Is.EqualTo("CAMPERTRON_EMAIL_PASSWORD set where this web UI runs"));
            Assert.That(SecretVariableWording.NtfyLabel(SecretVariableWording.Web), Is.EqualTo("CAMPERTRON_NTFY_TOKEN set where this web UI runs"));
            Assert.That((SecretVariableWording.Yes, SecretVariableWording.No), Is.EqualTo(("Yes", "No")));
            Assert.That(SecretVariableWording.EmailNote, Is.EqualTo("Only whether it is set is shown, never its value. Email mode uses it when Email.yaml has no smtpPasswordFile, before the plain-text password."));
            Assert.That(SecretVariableWording.NtfyNote, Is.EqualTo("Only whether it is set is shown, never its value. The monitoring uses it when Ntfy.yaml has no tokenFile."));
            foreach (bool IsSet in new[] { false, true })
            {
                if (IsSet)
                {
                    Set["CAMPERTRON_EMAIL_PASSWORD"] = Canary + "-password";
                    Set["CAMPERTRON_NTFY_TOKEN"] = Canary + "-token";
                }
                string Answer = SecretVariableWording.Answer(IsSet);
                foreach ((string Address, string Id, string Label, string Note) in new[]
                {
                    ("/settings/email", "email-variable", SecretVariableWording.EmailLabel(SecretVariableWording.Web), SecretVariableWording.EmailNote),
                    ("/settings/ntfy", "ntfy-variable", SecretVariableWording.NtfyLabel(SecretVariableWording.Web), SecretVariableWording.NtfyNote)
                })
                {
                    WebPage Page = await Owner.Get(Address);
                    XElement Fact = Element(Page, Id)!;
                    Assert.That(Fact.Element("dt")!.Value, Is.EqualTo(Label), Address);
                    Assert.That(Fact.Element("dd")!.Value, Is.EqualTo(Answer), Address + ", set: " + IsSet);
                    Assert.That(Fact.ElementsAfterSelf("p").First().Value, Is.EqualTo(Note), Address);
                    Assert.That(Page.Body.Contains(Canary, StringComparison.Ordinal), Is.False, "a variable's value was written (not repeated here)");
                }
            }
        }

        // PS-12. A settings form's actions have the interactive console's names where the page shows them: Save, Revert
        // changes, Reload from disk
        [Test]
        public async Task ASettingsFormsActions_HaveTheInteractiveConsolesNames()
        {
            await using WebTestHost Host = await WebTestHost.Start(WithPassword: true);
            File.WriteAllText(Path.Join(Host.Folder, "General.yaml"), "outputTo: Console\nrefreshRidbDataDayInterval: 30\nlastRidbDataRefresh: 2026-11-20T00:00:00.0000000Z\nautoRefresh: false\n");
            File.WriteAllText(Path.Join(Host.Folder, "Trip.yaml"), Yaml.BlankSearchText());
            using Browser Owner = await Host.SignedIn();
            foreach (string Address in new[] { "/settings/general", "/searches/Trip.yaml" })
            {
                WebPage Page = await Owner.Get(Address);
                string? Label(string Action) => Page.Xml().Descendants("button").SingleOrDefault(B => (string?)B.Attribute("name") == "action" && (string?)B.Attribute("value") == Action)?.Value.Trim();
                Assert.That(Label("save"), Is.EqualTo(InteractiveSettingsWording.Save), Address);
                Assert.That(Label("revert"), Is.EqualTo(InteractiveSettingsWording.Revert), Address);
                Assert.That(Label("reload"), Is.EqualTo(InteractiveSettingsWording.Reload), Address);
            }
        }

        // ---- Web.yaml: the page and the shared form ----

        // The pairwise parity suite (ParityScenarios) has no step for Web.yaml. One edit of Web.yaml saved through the web
        // UI's page leaves the file, and its backup, that the shared form itself leaves in another folder (the form the
        // desktop GUI and the interactive console host too): the comments and the other lines kept
        [Test]
        public async Task AnEditOfWebYaml_SavedByThePage_LeavesTheBytesTheSharedFormLeaves()
        {
            const string Before = "# my web settings\npasswordProtection: true   # keep the password\nnetworkListening: true\nallowedHosts:\n- campbox.home.example\ntrustedProxies: []\n";
            const string Added = "camp.example.invalid";
            await using WebTestHost Host = await WebTestHost.Start(WebYaml: Before, WithPassword: true);
            using Browser Owner = await Host.SignedIn();
            WebPage Page = await Owner.Get("/settings/web");
            WebPage Row = await Owner.Post("/settings/web", SettingsForm.Fields(Page, "row-add.allowedHosts").ToArray());
            WebPage Saved = await Owner.Post("/settings/web", SettingsForm.Fields(Row, "save", ("f.allowedHosts.1", Added)).ToArray());
            Assert.That(Saved.Status, Is.EqualTo(HttpStatusCode.OK));

            //the shared form itself, in another folder
            string Other = NewFolder();
            File.WriteAllText(Path.Join(Other, "Web.yaml"), Before);
            WebSettingsViewModel Form = new SettingsViewModel(Other).Web;
            Form.AllowedHosts.AddCommand.Execute(null);
            Form.AllowedHosts.Rows[^1].Text = Added;
            Form.SaveCommand.Execute(null);

            string After = File.ReadAllText(Path.Join(Other, "Web.yaml"));
            Assert.That(After, Does.Contain("- " + Added).And.Contain("# my web settings").And.Contain("# keep the password"), "the shared form saved the edit and kept the comments");
            Assert.That(File.ReadAllText(Path.Join(Host.Folder, "Web.yaml")), Is.EqualTo(After), "the page's file, byte for byte");
            Assert.That(File.ReadAllText(Path.Join(Host.Folder, "Web.yaml.bak")), Is.EqualTo(File.ReadAllText(Path.Join(Other, "Web.yaml.bak"))), "and its backup");
            Assert.That(Saved.Text(), Does.Contain(Form.StatusText!), "the form's sentence");
        }
    }
}
