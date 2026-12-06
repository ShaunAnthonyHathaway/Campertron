using System.Collections.Concurrent;
using System.Globalization;
using System.Net.Mail;
using System.Reflection;
using System.Text;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.RecDotOrg.api;
using CampertronLibrary.function.RecDotOrg.data;
using CampertronLibrary.function.RecDotOrg.monitoring;
using CampertronUnitTests.function.Base;
using CampertronUnitTests.function.RecDotOrg.search;

namespace CampertronUnitTests.function.RecDotOrg.monitoring
{
    // v0.5.0's PR 5: a monitoring at sizes that show what the completed v0.5.0 changes bound: checks repeated, a history
    // of every night of a campground of 360 campsites, a check whose results are larger than a message may be, and a
    // stop while ten searches work. What is asserted is counted and follows from a rule of the product; no elapsed time
    // or heap size is a condition (they are written for a maintainer). No size here is a supported limit.
    //
    // The campgrounds are SearchScale's, in the monitoring's own temporary folders; the requests are the base's
    // in-memory answers; nothing is sent (the base's seams take the email and the notification).
    public class MonitoringScaleMatrixTests : MonitoringTestBase
    {
        private static readonly ScaleCampground Two = SearchScale.Two;
        private static readonly ScaleCampground Three = SearchScale.Three;
        private static readonly DateTime August = new DateTime(2027, 8, 1);

        [SetUp]
        public void WriteTheCampgrounds()
        {
            SearchScale.WriteCache(CachePath, Two);
            SearchScale.WriteCache(CachePath, Three);
        }

        private void Write(string FileName, string Text) => File.WriteAllText(Path.Join(ConfigPath, FileName), Text);

        private static RunningData DataOf(MonitoringService Service)
        {
            object Run = typeof(MonitoringService).GetField("_Run", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Service)!;
            return (RunningData)Run.GetType().GetField("Data", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!.GetValue(Run)!;
        }

        private static string Month(string Url, Func<int, DateTime, bool> Open)
        {
            Assert.That(AvailabilityApi.TryMonthOfUrl(Url, out DateTime Month), Is.True, Url);
            return SearchScale.Month(Url.Contains("/" + Two.Id + "/", StringComparison.Ordinal) ? Two : Three, Month, Open);
        }

        private static void Record(params string[] Values) => TestContext.Out.WriteLine("scale-matrix " + string.Join(" ", Values));

        // ---- checks repeated ----

        // Ten search files over two campgrounds need three campground-months. Each of twelve checks asks for exactly those
        // three, whatever the number of search files and whatever came before; a check's months, its campsite details and
        // its count of unmatched campsites are let go before the next begins; and what the monitoring holds while it
        // waits is what it held after the first check: the searches and their campgrounds, nothing of an answer
        [Test]
        public void TwelveChecksOfTenSearches_AskTheSameThreeRequestsEach_AndHoldNothingOfACheckBetweenTwo()
        {
            const int Checks = 12;
            string TwoMonths = SearchScale.Range(new DateTime(2027, 7, 10), new DateTime(2027, 8, 20));
            for (int Index = 0; Index < 6; Index++)
            {
                string Extra = Index % 3 == 1 ? "includeEquipment:\n- Tent\n" : string.Empty;
                Write("Two" + Index + ".yaml", SearchScale.SearchText("Two " + Index, Two, TwoMonths, Index % 3 == 2 ? 2 : 1, OneCampsite: Index == 5, Extra: Extra));
            }
            for (int Index = 0; Index < 4; Index++)
            {
                Write("Three" + Index + ".yaml", SearchScale.SearchText("Three " + Index, Three, SearchScale.WholeJuly, Index % 2 == 1 ? 2 : 1, Humans: Index == 3 ? 40 : 2));
            }
            string[] Pairs = { AvailabilityApi.MonthUrl(Two.Id, SearchScale.July), AvailabilityApi.MonthUrl(Two.Id, August), AvailabilityApi.MonthUrl(Three.Id, SearchScale.July) };
            var AtAReport = new ConcurrentQueue<(int Check, int Months, int Searches, int Campgrounds)>();
            var Months = new ConcurrentQueue<WeakReference>();
            var Heap = new ConcurrentDictionary<int, long>();
            Recorder Run = null!;
            Answer = Url => Month(Url, SearchScale.OneInTen);
            Run = NewService(PassWaits: Checks - 1, SearchNow: () => SearchScale.Clock, OnEvent: Event =>
            {
                if (Event.Kind != MonitoringEventKind.CheckReported)
                {
                    return;
                }
                RunningData Data = DataOf(Run.Service);
                AtAReport.Enqueue((Event.CheckNumber, Data.SiteData.Count, Data.CampertronConfigFiles.Count, Data.UniqueCampgroundIds.Count));
                foreach (AvailabilityEntries Each in Data.SiteData.Values)
                {
                    Months.Enqueue(new WeakReference(Each));
                }
                if (Event.CheckNumber == 2 || Event.CheckNumber == Checks)
                {
                    //supporting evidence only: the managed heap while a check's own data is still held, early and late
                    Heap[Event.CheckNumber] = GC.GetTotalMemory(true);
                }
            });

            long Allocated = GC.GetTotalAllocatedBytes(true);
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Run.AwaitWaits(Checks);
            Allocated = GC.GetTotalAllocatedBytes(true) - Allocated;
            //the monitoring waits for its thirteenth check: what does it hold?
            RunningData Waiting = DataOf(Run.Service);
            var Held = (Waiting.SiteData.Count, Waiting.Urls.Count, Waiting.AllConsoleConfigItems.Count, Waiting.FilteredAvailableData.Count, Waiting.CampsiteDetails.Count, Waiting.UnmatchedCampsites.Months);
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            int EarlierAlive = Months.Take((Checks - 1) * Pairs.Length).Count(Each => Each.IsAlive);
            int LastAlive = Months.Skip((Checks - 1) * Pairs.Length).Count(Each => Each.IsAlive);
            MonitoringStatus Stopped = Run.Service.Stop();
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            int AliveAfterTheStop = Months.Count(Each => Each.IsAlive);

            List<MonitoringEvent> Reports = Run.Of(MonitoringEventKind.CheckReported);
            Record("monitoring-repeated", "checks=" + Checks, "searches=10", "requests=" + Requested.Count, "openings=" + Reports.Sum(Report => Report.NewOpenings), "markers=" + Markers().Count,
                "lastChecksAnswersHeldInTheWait=" + LastAlive, "allocatedBytes=" + Allocated.ToString(CultureInfo.InvariantCulture), "heapAtCheck2=" + Heap.GetValueOrDefault(2), "heapAtCheck" + Checks + "=" + Heap.GetValueOrDefault(Checks));
            Assert.Multiple(() =>
            {
                Assert.That((Stopped.State, Stopped.LastError, Stopped.CheckNumber), Is.EqualTo((MonitoringState.Stopped, (MonitoringFailure?)null, Checks)));
                Assert.That(Requested, Has.Count.EqualTo(Checks * Pairs.Length), "three requests at each check: the distinct campground-months, not one for each search file");
                Assert.That(Requested.GroupBy(Each => Each).ToDictionary(G => G.Key, G => G.Count()), Is.EquivalentTo(Pairs.ToDictionary(Each => Each, Each => Checks)), "each campground-month once at each check");
                Assert.That(Requested.Chunk(Pairs.Length).Select(Check => Check.Distinct().Count()), Has.All.EqualTo(Pairs.Length), "and all three within every check: no check asks twice for one or leaves one out");
                Assert.That(AtAReport, Is.EqualTo(Enumerable.Range(1, Checks).Select(Check => (Check, 3, 10, 2))), "every check has its three months, the ten searches and their two campgrounds: nothing adds up");
                Assert.That(Held, Is.EqualTo((0, 0, 0, 0, 0, 0)), "while the monitoring waits it holds no month, address, output line, opening, campsite detail or count of a check");
                Assert.That(Months, Has.Count.EqualTo(Checks * Pairs.Length));
                Assert.That(EarlierAlive, Is.Zero, "no answer of the first eleven checks is held: the number of checks adds nothing");
                //the check loop's own local can still name the last check's requests until the next check replaces them
                //(seen in a Debug build): one check's answers at most, never more with more checks
                Assert.That(LastAlive, Is.LessThanOrEqualTo(Pairs.Length), "at most the last check's own three answers");
                Assert.That(AliveAfterTheStop, Is.Zero, "and nothing of any check once the monitoring has stopped");
                //what is new is the first check's; the later checks find it recorded
                Assert.That(Reports.Skip(1).Select(Report => Report.NewOpenings), Has.All.Zero);
                Assert.That(Reports[0].NewOpenings, Is.GreaterThan(1000));
                Assert.That(Emails, Has.Count.EqualTo(10), "the first check's emails, one for each search of a check with news (the email's own rule); no later check sent");
                Assert.That(Emails.Distinct().Count(), Is.EqualTo(10));
                Assert.That(LockIsHeld(), Is.False);
            });
            AssertNothingOnTheConsole();
        }

        // ---- the history at a size ----

        // Camp.History holds a marker for every night of July at every one of 360 campsites but five (11,155 markers). A
        // check of that month, everything open, notifies the five and records them; the next finds nothing new; when one
        // campsite's nights are taken, their 31 markers are re-armed; when they are open again, those 31 are notified.
        // One request at each check, whatever the history's size
        [Test]
        public void AHistoryOfEveryNightOfALargeCampground_IsReadForWhatIsNew_AndReArmedForWhatWasTaken()
        {
            Write("July.yaml", SearchScale.SearchText("July", Three, SearchScale.WholeJuly));
            (int Site, int Day)[] Missing = { (0, 1), (17, 9), (180, 15), (359, 31), (200, 20) };
            int Seeded = 0;
            for (int Site = 0; Site < Three.Sites; Site++)
            {
                for (int Day = 1; Day <= 31; Day++)
                {
                    if (!Missing.Contains((Site, Day)))
                    {
                        Directory.CreateDirectory(Path.Join(HistoryPath, "2027", "7", Day.ToString(CultureInfo.InvariantCulture), SearchScale.SiteId(Three, Site)));
                        Seeded++;
                    }
                }
            }
            const int Taken = 123;
            Answer = Url => Month(Url, (Site, Night) => Requested.Count != 3 || Site != Taken);
            Recorder Run = NewService(PassWaits: 3, SearchNow: () => SearchScale.Clock);

            var Clock = System.Diagnostics.Stopwatch.StartNew();
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Run.AwaitWaits(4);
            MonitoringStatus Stopped = Run.Service.Stop();
            Clock.Stop();

            List<MonitoringEvent> Reports = Run.Of(MonitoringEventKind.CheckReported);
            List<string> After = Markers();
            Record("monitoring-history", "markersSeeded=" + Seeded, "checks=4", "requests=" + Requested.Count, "newOpenings=" + string.Join("/", Reports.Select(Report => Report.NewOpenings)),
                "markersAfter=" + After.Count, "elapsedMs=" + Clock.ElapsedMilliseconds);
            Assert.Multiple(() =>
            {
                Assert.That(Seeded, Is.EqualTo(360 * 31 - 5));
                Assert.That((Stopped.State, Stopped.LastError, Stopped.CheckNumber), Is.EqualTo((MonitoringState.Stopped, (MonitoringFailure?)null, 4)));
                Assert.That(Reports.Select(Report => Report.NewOpenings), Is.EqualTo(new[] { 5, 0, 0, 31 }),
                    "the five nights without a marker; nothing; nothing while a campsite's nights are taken; its 31 nights when they are open again");
                Assert.That(Emails, Is.EqualTo(new[] { "July", "July" }), "one email at the first check and one at the fourth");
                Assert.That(After, Has.Count.EqualTo(360 * 31), "every night is recorded again at the end");
                Assert.That(Requested, Is.EqualTo(Enumerable.Repeat(AvailabilityApi.MonthUrl(Three.Id, SearchScale.July), 4)), "one request at each check");
                Assert.That(Run.Of(MonitoringEventKind.Warning), Is.Empty);
            });
            AssertNothingOnTheConsole();
        }

        // ---- results larger than a message may be ----

        // Every night of July at each of 360 campsites is new: 11,160 openings in one search. The email's body stays
        // within its fixed size (a summary, and the results page attached once); the ntfy message's body within its own;
        // both say the whole number; and every opening is recorded once the two were delivered
        [Test]
        public void AChecksLargestResults_AreOneEmailAndOneNotification_WithinTheirFixedSizes()
        {
            Write("July.yaml", SearchScale.SearchText("July", Three, SearchScale.WholeJuly));
            Write("OneNight.yaml", SearchScale.SearchText("OneNight", Two, SearchScale.OneDate(new DateTime(2027, 7, 15)), Extra: "includeSites:\n- " + SearchScale.SiteName(7) + "\n"));
            var Sent = new ConcurrentQueue<(string Name, int BodyBytes, bool Notice, int Attachments, long AttachmentBytes)>();
            var Notified = new ConcurrentQueue<(string Name, int BodyBytes, int TitleChars, int Openings)>();
            CampsiteConfig.SendResultsEmail = (Settings, Message) =>
            {
                string Html = ResultsEmails.Html(Message);
                Sent.Enqueue((System.Text.RegularExpressions.Regex.Match(Html, "<h2[^>]*>(.*?)</h2>").Groups[1].Value, ResultsEmail.EncodedSize(Html), Html.Contains(ResultsEmail.AttachmentNotice, StringComparison.Ordinal),
                    Message.Attachments.Count, Message.Attachments.Sum(Each => (long)ResultsEmails.AttachmentBytes(Each).Length)));
                Message.Dispose();
            };
            Notifications.PublishNtfy = (Settings, Message) =>
                Notified.Enqueue((Message.Body.Split('\n')[0], new UTF8Encoding(false).GetByteCount(Message.Body), Message.Title.Length, Message.Openings));
            Answer = Url => Month(Url, SearchScale.FullyOpen);
            Recorder Run = NewService(SearchNow: () => SearchScale.Clock);

            Assert.That(Run.Service.Start(Settings(Ntfy: true)).Started, Is.True);
            Run.AwaitWaits(1);
            MonitoringStatus Stopped = Run.Service.Stop();

            var Large = Sent.Single(Each => Each.Name == "July");
            var Little = Sent.Single(Each => Each.Name == "OneNight");
            var LargeNote = Notified.Single(Each => Each.Openings > 1);
            var LittleNote = Notified.Single(Each => Each.Openings == 1);
            Record("monitoring-projection", "openings=" + Run.Of(MonitoringEventKind.CheckReported).Single().NewOpenings, "emailBodyBytes=" + Large.BodyBytes, "attachmentBytes=" + Large.AttachmentBytes,
                "ntfyBodyBytes=" + LargeNote.BodyBytes, "smallEmailBodyBytes=" + Little.BodyBytes, "markers=" + Markers().Count);
            Assert.Multiple(() =>
            {
                Assert.That((Stopped.State, Stopped.LastError), Is.EqualTo((MonitoringState.Stopped, (MonitoringFailure?)null)));
                Assert.That(Run.Of(MonitoringEventKind.CheckReported).Single().NewOpenings, Is.EqualTo(360 * 31 + 1));
                Assert.That(Large.BodyBytes, Is.LessThanOrEqualTo(ResultsEmail.BodyLimitBytes), "the body as sent stays within its fixed size");
                Assert.That((Large.Notice, Large.Attachments), Is.EqualTo((true, 1)), "the results are too large for the body: a summary, and the page attached once");
                Assert.That(Large.AttachmentBytes, Is.GreaterThan(ResultsEmail.BodyLimitBytes), "the attached page holds the results");
                Assert.That((Little.Notice, Little.Attachments), Is.EqualTo((false, 0)), "a small result is in its email's body, as ever");
                Assert.That(Little.BodyBytes, Is.LessThanOrEqualTo(ResultsEmail.BodyLimitBytes));
                Assert.That(LargeNote.Openings, Is.EqualTo(360 * 31), "the notification says the whole number");
                Assert.That(new[] { LargeNote.BodyBytes, LittleNote.BodyBytes }, Has.All.LessThanOrEqualTo(NtfyMessages.MaxBodyBytes), "a notification's body stays within its fixed size");
                Assert.That(new[] { LargeNote.TitleChars, LittleNote.TitleChars }, Has.All.LessThanOrEqualTo(NtfyMessages.MaxTitleChars));
                Assert.That((Sent.Count, Notified.Count), Is.EqualTo((2, 2)), "one email and one notification for each search, whatever the number of openings");
                Assert.That(Markers(), Has.Count.EqualTo(360 * 31 + 1), "each opening recorded once");
                Assert.That(Requested, Has.Count.EqualTo(2));
            });
            AssertNothingOnTheConsole();
        }

        // ---- a stop at this size ----

        // ten searches of a campground of 360 campsites work on a month when the monitoring is stopped: the stop returns,
        // the monitoring ends stopped, nothing of the check is reported, sent or recorded, the lock is free, no further
        // request follows and no campsite's file is read after the monitoring ended
        [Test]
        public void AStopWhileTenSearchesWork_EndsTheMonitoring_AndLeavesNothingOfTheCheck()
        {
            for (int Index = 0; Index < 10; Index++)
            {
                Write("Work" + Index + ".yaml", SearchScale.SearchText("Work " + Index, Three, SearchScale.WholeJuly, Index % 2 == 0 ? 1 : 2, Extra: "includeEquipment:\n- Tent\n"));
            }
            Answer = Url => Month(Url, SearchScale.FullyOpen);
            Recorder Run = null!;
            Task<MonitoringStatus>? Stopping = null;
            int Seen = 0, Ended_ = 0, ReadAfterTheEnd = 0;
            MonitoringStatus Final;
            using (var Reads = new CacheReads(CachePath, Path =>
            {
                if (Volatile.Read(ref Ended_) == 1)
                {
                    Interlocked.Increment(ref ReadAfterTheEnd);
                }
                if (Path.EndsWith("-Equipment.json", StringComparison.Ordinal) && Interlocked.Increment(ref Seen) == 40)
                {
                    object Current = typeof(MonitoringService).GetField("_Run", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Run.Service)!;
                    var Cancel = (CancellationTokenSource)Current.GetType().GetField("Cancel", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!.GetValue(Current)!;
                    Stopping = Task.Run(() => Run.Service.Stop());
                    Assert.That(SpinWait.SpinUntil(() => Cancel.IsCancellationRequested, Long), Is.True, "the stop arrived");
                }
            }))
            {
                Run = NewService(SearchNow: () => SearchScale.Clock);
                Assert.That(Run.Service.Start(Settings()).Started, Is.True);
                Final = Ended(Run.Service);
                Volatile.Write(ref Ended_, 1);
                Assert.That(Stopping, Is.Not.Null, "the stop was asked for while the check read its campsites");
                Assert.That(Stopping!.Wait(Long), Is.True, "the stop returned");
                //a moment for anything that still worked after the end to show itself
                Thread.Sleep(200);
            }

            Record("monitoring-stop", "searches=10", "requests=" + Requested.Count, "equipmentReadsBeforeTheStop=" + Seen, "readsAfterTheEnd=" + ReadAfterTheEnd);
            Assert.Multiple(() =>
            {
                Assert.That((Final.State, Final.LastError), Is.EqualTo((MonitoringState.Stopped, (MonitoringFailure?)null)));
                Assert.That(Run.Of(MonitoringEventKind.CheckReported), Is.Empty, "the abandoned check is not reported");
                Assert.That((Emails.Count, Published.Count, Markers().Count), Is.EqualTo((0, 0, 0)), "nothing sent, nothing recorded");
                Assert.That(Requested, Is.EqualTo(new[] { AvailabilityApi.MonthUrl(Three.Id, SearchScale.July) }), "the one request before the stop; none after it");
                Assert.That(ReadAfterTheEnd, Is.Zero, "no search of the check still worked once the monitoring had ended");
                Assert.That(LockIsHeld(), Is.False);
                Assert.That(Run.Of(MonitoringEventKind.Warning), Is.Empty);
            });
            AssertNothingOnTheConsole();
        }
    }
}
