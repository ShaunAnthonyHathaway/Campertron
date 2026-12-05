using CampertronLibrary.function.RecDotOrg.api;
using CampertronLibrary.function.RecDotOrg.monitoring;

namespace CampertronUnitTests.function.RecDotOrg.monitoring
{
    // v0.5.0's PR 1 (D171): the clock a monitoring's searches read, as a seam (MonitoringOptions.SearchNow): for a search's
    // dates when the start loads it, for its dates again before every later check, and by the check's searches for each
    // month and each night. Production reads the local system clock at those places, as before; here the clock is the
    // test's, so a check at a month's end is the same on every day the tests run. The last tests show what a check that
    // crosses a month's end does today (the audit's SA-07); they pin it and change nothing.
    public class MonitoringClockTests : MonitoringTestBase
    {
        private static string UrlOf(int Year, int Month) => AvailabilityApi.MonthUrl(Campground, new DateTime(Year, Month, 1));

        // the nights of Camp.History's markers, as "month/day"
        private List<string> MarkedNights() => Markers().Select(M => M.Split('/')).Select(P => P[2] + "/" + P[3]).ToList();

        [Test]
        public void TheStartsDates_AndEveryLaterChecksDates_FollowTheSearchesClock()
        {
            WriteSearch("Trip.yaml", "Trip");
            Answer = Openings;
            DateTime Clock = new DateTime(2027, 6, 14, 10, 0, 0);
            Recorder Run = NewService(PassWaits: 1, SearchNow: () => Clock, OnEvent: Event =>
            {
                //the next check is a day later
                if (Event.Kind == MonitoringEventKind.CheckReported && Event.CheckNumber == 1)
                {
                    Clock = new DateTime(2027, 6, 15, 10, 0, 0);
                }
            });
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Run.AwaitWaits(2);

            List<MonitoringEvent> Checks = Run.Of(MonitoringEventKind.CheckReported);
            Assert.That(Checks[0].NewOpenings, Is.EqualTo(7), "seven days out from 14 June: the nights of 15 to 21 June (the 14th has begun)");
            Assert.That(Checks[1].NewOpenings, Is.EqualTo(1), "a day later the window is 15 to 22 June: only the night of the 22nd is new");
            Assert.That(MarkedNights(), Is.EqualTo(new[] { "6/15", "6/16", "6/17", "6/18", "6/19", "6/20", "6/21", "6/22" }));
            Assert.That(Requested, Is.EqualTo(new[] { UrlOf(2027, 6), UrlOf(2027, 6) }), "June of the clock's year, whatever the system clock says");
            Assert.That(Run.Service.Stop().State, Is.EqualTo(MonitoringState.Stopped));
            AssertNothingOnTheConsole();
        }

        // the two clocks are apart: the service's own (the status's times, the time an email carries) decides nothing of a search
        [Test]
        public void TheStatusClock_DecidesNothingOfASearch()
        {
            WriteSearch("Trip.yaml", "Trip");
            Answer = Openings;
            DateTime StatusTime = new DateTime(2001, 2, 3, 4, 5, 6);
            var Waiting = new SemaphoreSlim(0);
            var Reported = new System.Collections.Concurrent.ConcurrentQueue<MonitoringEvent>();
            var Service = new MonitoringService(new MonitoringOptions
            {
                Now = () => StatusTime,
                SearchNow = () => new DateTime(2027, 6, 14, 10, 0, 0),
                Report = Reported.Enqueue,
                Wait = (Delay, Token) =>
                {
                    Waiting.Release();
                    Token.WaitHandle.WaitOne();
                }
            });
            Services.Add(Service);
            Assert.That(Service.Start(Settings()).Started, Is.True);
            Assert.That(Waiting.Wait(Long), Is.True);

            MonitoringStatus Status = Service.GetStatus();
            Assert.That((Status.StartedAt, Status.LastCheckAt, Status.NextCheckAt), Is.EqualTo(((DateTime?)StatusTime, (DateTime?)StatusTime, (DateTime?)StatusTime.AddMinutes(1))));
            Assert.That(Reported.Single(E => E.Kind == MonitoringEventKind.CheckReported).NewOpenings, Is.EqualTo(7), "the searches' clock found June 2027's nights");
            Assert.That(Requested, Is.EqualTo(new[] { UrlOf(2027, 6) }));
            Assert.That(Service.Stop().State, Is.EqualTo(MonitoringState.Stopped));
        }

        // ---- a check at a month's end ----

        [Test]
        public void ACheckWithTheClockStandingJustBeforeAMonthsEnd_AsksForBothMonths()
        {
            WriteSearch("Trip.yaml", "Trip");
            Answer = Openings;
            Recorder Run = NewService(SearchNow: () => new DateTime(2027, 1, 31, 23, 59, 58));
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Run.AwaitWaits(1);

            Assert.That(Requested, Is.EqualTo(new[] { UrlOf(2027, 1), UrlOf(2027, 2) }), "seven days out from 31 January: January and February");
            Assert.That(Run.Of(MonitoringEventKind.CheckReported).Single().NewOpenings, Is.EqualTo(7));
            Assert.That(MarkedNights(), Is.EqualTo(new[] { "2/1", "2/2", "2/3", "2/4", "2/5", "2/6", "2/7" }));
            Assert.That(Run.Service.Stop().State, Is.EqualTo(MonitoringState.Stopped));
        }

        // The check reads the clock again for every month it asks for and counts the months from that moment. When the
        // month's end passes while January is fetched, "the next month" is March by then, which holds no date of the
        // search: February is not asked for, and the check reports nothing new without saying that a month was left out.
        // The next check, a minute later, starts in February and finds its nights
        [Test]
        public void ACheckThatCrossesAMonthsEnd_DoesNotAskForTheNextMonth_AndTheNextCheckFindsItsNights()
        {
            WriteSearch("Trip.yaml", "Trip");
            DateTime Clock = new DateTime(2027, 1, 31, 23, 59, 58);
            Answer = Url =>
            {
                if (Url == UrlOf(2027, 1))
                {
                    //the request takes until after midnight
                    Clock = new DateTime(2027, 2, 1, 0, 0, 5);
                }
                return Openings(Url);
            };
            var AfterFirst = new List<string>();
            Recorder Run = NewService(PassWaits: 1, SearchNow: () => Clock, OnEvent: Event =>
            {
                if (Event.Kind == MonitoringEventKind.CheckReported && Event.CheckNumber == 1)
                {
                    AfterFirst.AddRange(Requested);
                }
            });
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Run.AwaitWaits(2);

            List<MonitoringEvent> Checks = Run.Of(MonitoringEventKind.CheckReported);
            Assert.That(AfterFirst, Is.EqualTo(new[] { UrlOf(2027, 1) }), "the first check asked for January only");
            Assert.That((Checks[0].NewOpenings, Run.Of(MonitoringEventKind.Warning).Count), Is.EqualTo((0, 0)), "nothing new, and no word of February");
            Assert.That(Requested, Is.EqualTo(new[] { UrlOf(2027, 1), UrlOf(2027, 2) }), "the second check asks for February");
            Assert.That(Checks[1].NewOpenings, Is.EqualTo(7), "the nights of 2 to 8 February");
            Assert.That(MarkedNights(), Is.EqualTo(new[] { "2/2", "2/3", "2/4", "2/5", "2/6", "2/7", "2/8" }));
            Assert.That(Run.Service.Stop().State, Is.EqualTo(MonitoringState.Stopped));
            AssertNothingOnTheConsole();
        }
    }
}
