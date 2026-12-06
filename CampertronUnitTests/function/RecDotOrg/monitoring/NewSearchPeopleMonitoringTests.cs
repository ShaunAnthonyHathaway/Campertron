using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.RecDotOrg.api;
using CampertronLibrary.function.RecDotOrg.monitoring;
using CampertronUnitTests.function.RecDotOrg.search;

namespace CampertronUnitTests.function.RecDotOrg.monitoring
{
    // TD-84 (D177) in the monitoring: a new search given its campground, its window and Enabled (autoRun), People never
    // touched, is checked for one person: its check finds, sends and records the campsite that allows one person, never the
    // one for two. Beside it, D161's blank search as an older Campertron wrote it (no number of people), enabled with a
    // campground of its own, is still checked as it always was: it matches nothing, and nothing of it is sent or recorded.
    // Whole checks of the service with a fixed clock for the searches and synthetic answers; nothing reaches the network.
    public class NewSearchPeopleMonitoringTests : MonitoringTestBase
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

        // New search's file, then a campground, a window of seven days and Enabled (autoRun), as a form saves them
        private void NewSearch(string Name, string Id)
        {
            Assert.That(SearchFiles.Create(ConfigPath, Name, out _).Succeeded, Is.True);
            var Session = new ConfigEditSession<CampertronConfig>(ConfigPath, Name + ".yaml", () => Clock, null);
            Session.Set("campgroundID", Id);
            Session.Set("searchValue", 7);
            Session.Set("autoRun", true);
            ConfigEditResult Saved = Session.Save();
            Assert.That(Saved.Succeeded, Is.True, Saved.Message);
        }

        // NP13: the monitoring checks a new search for one person; a file without people matches nothing, as before
        [Test]
        public void TheMonitoring_ChecksANewSearchForOnePerson_AndAFileWithoutPeopleAsBefore()
        {
            NewSearch("Trip", Campground);
            string Trip = File.ReadAllText(Path.Join(ConfigPath, "Trip.yaml"));
            Assert.That(Trip, Does.Contain("\ntotalHumans: 1\n").And.Contain("\nautoRun: true\n"));
            NewSearch("Before", OtherCampground);
            string Before = File.ReadAllText(Path.Join(ConfigPath, "Before.yaml")).Replace("\ntotalHumans: 1\n", "\ntotalHumans:\n");
            File.WriteAllText(Path.Join(ConfigPath, "Before.yaml"), Before);
            Answer = OneAndTwo;
            var Seen = new List<(string? Name, int Values)>();
            Recorder Run = NewService(SearchNow: () => Clock, OnEvent: Event =>
            {
                if (Event.Kind == MonitoringEventKind.CheckReported && Event.CheckNumber == 1)
                {
                    lock (Seen)
                    {
                        Seen.AddRange(Event.Checked!.Select(C => (C.Search.DisplayName, C.Values.Count)));
                    }
                }
            });

            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Run.AwaitWaits(1);
            MonitoringStatus Stopped = Run.Service.Stop();

            Assert.That((Stopped.State, Stopped.LastError), Is.EqualTo((MonitoringState.Stopped, (MonitoringFailure?)null)));
            MonitoringEvent First = Run.Of(MonitoringEventKind.CheckReported).First();
            Assert.That((First.CheckNumber, First.SearchCount), Is.EqualTo((1, 2)));
            Assert.That(First.NewOpenings, Is.EqualTo(7), "the seven nights of the one-person campsite, never the two-person one's");
            Assert.That(Markers(), Has.Count.EqualTo(7));
            Assert.That(Markers(), Has.All.EndWith("/" + Sites(Campground)[0]), "recorded: the new search's one-person campsite only");
            Assert.That(Run.Of(MonitoringEventKind.EmailSent).Where(E => E.Openings > 0).Select(E => E.Openings), Is.EqualTo(new[] { 7 }), "sent: the new search's openings");
            Assert.That(File.ReadAllText(Path.Join(ConfigPath, "Trip.yaml")), Is.EqualTo(Trip), "a check writes nothing to a search file");
            Assert.That(File.ReadAllText(Path.Join(ConfigPath, "Before.yaml")), Is.EqualTo(Before), "nor rewrites a file without people");
            AssertNothingOnTheConsole();
        }
    }
}
