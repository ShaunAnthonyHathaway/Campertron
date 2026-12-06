using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.RecDotOrg.api;
using CampertronLibrary.function.RecDotOrg.monitoring;
using CampertronUnitTests.function.RecDotOrg.search;

namespace CampertronUnitTests.function.RecDotOrg.monitoring
{
    // TD-85 (D178) in the monitoring: a new search given its campground and Enabled (autoRun), its window, People and nights
    // never touched, is checked for its DaysOut 1: tomorrow's night, for one person, found, sent and recorded. Beside it,
    // the same search as candidate #219 wrote it (searchValue 0), enabled with a campground of its own, is still checked as
    // any file's 0 always was: today only, which is never matched, so nothing of it is sent or recorded. Whole checks of the
    // service with a fixed clock for the searches and synthetic answers; nothing reaches the network.
    public class NewSearchDaysOutMonitoringTests : MonitoringTestBase
    {
        private static readonly DateTime Clock = MonitoringRequestBoundTests.Clock;

        // every day of the month asked for: the campground's first campsite allows one person, its second two only
        private static string OneAndTwo(string Url)
        {
            Match Asked = Regex.Match(Url, @"/campground/([^/]*)/month\?start_date=(\d{4})-(\d{2})-");
            Assert.That(Asked.Success, Is.True, "a month's URL: " + Url);
            var First = new DateTime(int.Parse(Asked.Groups[2].Value, CultureInfo.InvariantCulture), int.Parse(Asked.Groups[3].Value, CultureInfo.InvariantCulture), 1);
            List<string> Ids = Sites(Asked.Groups[1].Value);
            JsonNode Root = JsonNode.Parse(SearchTestBase.MonthJson(First, Ids, (Site, Day) => true))!;
            Root["campsites"]![Ids[0]]!["min_num_people"] = 1;
            Root["campsites"]![Ids[0]]!["max_num_people"] = 1;
            Root["campsites"]![Ids[1]]!["min_num_people"] = 2;
            Root["campsites"]![Ids[1]]!["max_num_people"] = 2;
            return Root.ToJsonString();
        }

        // New search's file, then a campground and Enabled (autoRun) only, as a form saves them
        private void NewSearch(string Name, string Id)
        {
            Assert.That(SearchFiles.Create(ConfigPath, Name, out _).Succeeded, Is.True);
            var Session = new ConfigEditSession<CampertronConfig>(ConfigPath, Name + ".yaml", () => Clock, null);
            Session.Set("campgroundID", Id);
            Session.Set("autoRun", true);
            ConfigEditResult Saved = Session.Save();
            Assert.That(Saved.Succeeded, Is.True, Saved.Message);
        }

        // ND13: the monitoring checks a new search's untouched DaysOut 1 (tomorrow) for one person; a file's 0 matches nothing, as before
        [Test]
        public void TheMonitoring_ChecksANewSearchsTomorrow_AndAFilesZeroAsBefore()
        {
            NewSearch("Trip", Campground);
            string Trip = File.ReadAllText(Path.Join(ConfigPath, "Trip.yaml"));
            Assert.That(Trip.Replace("\r\n", "\n"), Does.Contain("\ntotalHumans: 1\nsearchBy: DaysOut\nsearchValue: 1\n").And.Contain("\nautoRun: true\n"));
            NewSearch("Before", OtherCampground);
            string Before = File.ReadAllText(Path.Join(ConfigPath, "Before.yaml")).Replace("\nsearchValue: 1\n", "\nsearchValue: 0\n");
            Assert.That(Before, Does.Contain("\nsearchValue: 0\n"));
            File.WriteAllText(Path.Join(ConfigPath, "Before.yaml"), Before);
            Answer = OneAndTwo;
            Recorder Run = NewService(SearchNow: () => Clock);

            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Run.AwaitWaits(1);
            MonitoringStatus Stopped = Run.Service.Stop();

            Assert.That((Stopped.State, Stopped.LastError), Is.EqualTo((MonitoringState.Stopped, (MonitoringFailure?)null)));
            MonitoringEvent First = Run.Of(MonitoringEventKind.CheckReported).First();
            Assert.That((First.CheckNumber, First.SearchCount), Is.EqualTo((1, 2)));
            Assert.That(First.NewOpenings, Is.EqualTo(1), "tomorrow's night at the one-person campsite; never today's, never the two-person one's");
            DateTime Tomorrow = Clock.Date.AddDays(1);
            Assert.That(Markers(), Is.EqualTo(new[] { "Camp.History/" + Tomorrow.Year + "/" + Tomorrow.Month + "/" + Tomorrow.Day + "/" + Sites(Campground)[0] }),
                "recorded: the new search's one night only");
            Assert.That(Run.Of(MonitoringEventKind.EmailSent).Where(E => E.Openings > 0).Select(E => E.Openings), Is.EqualTo(new[] { 1 }), "sent: the new search's opening");
            Assert.That(File.ReadAllText(Path.Join(ConfigPath, "Trip.yaml")), Is.EqualTo(Trip), "a check writes nothing to a search file");
            Assert.That(File.ReadAllText(Path.Join(ConfigPath, "Before.yaml")), Is.EqualTo(Before), "nor rewrites a file's 0");
            AssertNothingOnTheConsole();
        }
    }
}
