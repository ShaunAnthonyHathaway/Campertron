using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.RecDotOrg.search;

namespace CampertronParity
{
    // v0.6.0's PR 1 (Parity Sync, the characterization and cross-interface foundation): one manual search and one
    // monitoring check that every modern interface is given the same way, one file compiled into the three test projects
    // (linked into CampertronGUITests and CampertronWebTests, as ParityScenarios.cs is). It holds a campground of the tests'
    // own (the cache's files and format, so no database is opened), a search file, recreation.gov's answers in memory, and
    // what a person must learn from them, written out as facts: which campsite is open on which night, which month was not
    // checked, and that the answers name a campsite the campground data does not have. The interactive console, the desktop
    // GUI and the web UI each run it through their own adapter; none of them is compared by its layout. Each also runs the
    // shared layer itself (Anchor) and must show every sentence and row that layer gives, so what the three show is the same
    // meaning: the facts are checked against the layer once (ParityRunTests). Synthetic values only; nothing is reached,
    // sent or recorded.
    internal static class ParityRun
    {
        internal const string CampgroundId = "9900777";
        internal const string CampgroundName = "PARITY CAMPGROUND";
        internal const string ParkName = "Campertron Parity Park";
        internal const string Alder = "990077701";
        internal const string Birch = "990077702";
        internal const string Cedar = "990077703";
        // a campsite the answers name and the campground data does not have (v0.5.0's PR 5: counted, never shown)
        internal const string Stranger = "990077799";
        internal static readonly (string Id, string Name)[] Sites = { (Alder, "Alder"), (Birch, "Birch"), (Cedar, "Cedar") };
        internal const string SearchFile = "Parity run.yaml";
        internal const string SearchName = "Parity run";

        // the day the scenario's dates are counted from, read once for the process
        internal static readonly DateTime Today = DateTime.Today;
        // the month that is answered (two months ahead) and the month after it, which is never answered
        internal static DateTime MonthA => new DateTime(Today.Year, Today.Month, 1).AddMonths(2);
        internal static DateTime MonthB => MonthA.AddMonths(1);
        internal static DateTime NightA(int Day) => MonthA.AddDays(Day - 1);
        private static string Iso(DateTime Day) => Day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        // the nights that are open, each at one campsite: a stay of two nights that needs a change of campsite (the 10th at
        // Alder, the 11th at Birch) and one at one campsite (the 20th and the 21st at Cedar)
        internal static readonly (string Site, int Day)[] Open = { (Alder, 10), (Birch, 11), (Cedar, 20), (Cedar, 21) };

        // the search: two nights, across campsites (the default), from the 9th of the answered month to the 3rd of the next
        internal static string SearchText(bool AutoRun = true) =>
            "# parity: one search for every interface\n" +
            "displayName: " + SearchName + "\n" +
            "autoRun: " + (AutoRun ? "true" : "false") + "\n" +
            "campgroundID: '" + CampgroundId + "'\n" +
            "totalHumans: 2\n" +
            "searchBy: StartEndDate\n" +
            "searchValue: 0\n" +
            "searchValueDates:\n  - " + Iso(NightA(9)) + "\n  - " + Iso(MonthB.AddDays(2)) + "\n" +
            "showMonday: true\nshowTuesday: true\nshowWednesday: true\nshowThursday: true\nshowFriday: true\nshowSaturday: true\nshowSunday: true\n" +
            "filterMatching: Exact\n" +
            "includeEquipment: []\nexcludeEquipment: []\nincludeSites: []\nexcludeSites: []\nincludeAttributes: []\nexcludeAttributes: []\n" +
            "includeCampsiteType: []\nexcludeCampsiteType: []\n" +
            "consecutiveDays: 2\nstayAtOneCampsite: false\n";

        // the campground's campsite details in the cache's own files and format (the completion marker last), as the desktop
        // GUI's smoke test and the web suite write theirs: no database is needed
        internal static void WriteCampground(string CachePath)
        {
            Directory.CreateDirectory(CachePath);
            void Write(string Name, object Value) => File.WriteAllText(Path.Join(CachePath, Name), JsonSerializer.Serialize(Value), new UTF8Encoding(false));
            Write(CampgroundId + "-CampInfo.json", new ReturnParkCampground { CampsiteName = CampgroundName, ParkName = ParkName });
            Write(CampgroundId + "-Campsites.json", Sites.Select(Site => new CampsitesRecdata
            {
                CampsiteID = Site.Id,
                FacilityID = CampgroundId,
                CampsiteName = Site.Name,
                CampsiteType = "STANDARD NONELECTRIC",
                Loop = "P",
                TypeOfUse = "Overnight",
            }).ToList());
            Write(CampgroundId + "-CampsitesByPark.json", Sites.Select(Site => Site.Id).ToList());
            foreach ((string Id, _) in Sites)
            {
                Write(Id + "-Equipment.json", new List<string> { "Tent" });
                Write(Id + "-Attributes.json", new List<AttributeValuePair>
                {
                    new AttributeValuePair { AttributeName = "Checkin Time", AttributeValue = "2:00 PM" },
                    new AttributeValuePair { AttributeName = "Checkout Time", AttributeValue = "12:00 PM" },
                });
            }
            Write(CampgroundId + "-Cached.json", DateTime.UtcNow.ToString(CultureInfo.InvariantCulture));
        }

        // ---- recreation.gov as every interface is answered: never the network ----

        // the answered month: every campsite of the campground and the stranger, each night Reserved but the open ones
        internal static string MonthABody()
        {
            int Days = DateTime.DaysInMonth(MonthA.Year, MonthA.Month);
            var Json = new StringBuilder("{\"campsites\":{");
            int Count = 0;
            foreach (string Site in Sites.Select(S => S.Id).Append(Stranger))
            {
                Json.Append(Count++ > 0 ? "," : "").Append('"').Append(Site).Append("\":{\"availabilities\":{");
                for (int Day = 1; Day <= Days; Day++)
                {
                    bool IsOpen = Open.Contains((Site, Day));
                    Json.Append(Day > 1 ? "," : "").Append('"').Append(Iso(NightA(Day))).Append("T00:00:00Z\":\"").Append(IsOpen ? "Available" : "Reserved").Append('"');
                }
                Json.Append("},\"campsite_id\":\"").Append(Site).Append("\",\"campsite_type\":\"STANDARD NONELECTRIC\",\"loop\":\"P\",\"max_num_people\":6,\"min_num_people\":1,\"site\":\"")
                    .Append(Site).Append("\"}");
            }
            return Json.Append("},\"count\":").Append(Count).Append('}').ToString();
        }

        // a month's answer: the answered month's body, HTTP 503 for every other month (so the month after it is asked for
        // as often as the bounds allow and then not checked)
        internal static (int Status, string Body) Answer(DateTime Month) =>
            Month.Year == MonthA.Year && Month.Month == MonthA.Month ? (200, MonthABody()) : (503, string.Empty);

        // the search service's transport (SearchHostOptions.Transport)
        internal static SearchResponse Send(SearchRequest Request, CancellationToken Token)
        {
            (int Status, string Body) = Answer(Request.Month);
            return new SearchResponse(Status, Body);
        }

        // the month a request's address asks for (the fixtures that answer by address)
        internal static DateTime MonthOf(string Url)
        {
            Match Asked = Regex.Match(Url, @"/month\?start_date=(\d{4})-(\d{2})-");
            if (!Asked.Success)
            {
                throw new InvalidOperationException("not a month's address: " + Url);
            }
            return new DateTime(int.Parse(Asked.Groups[1].Value, CultureInfo.InvariantCulture), int.Parse(Asked.Groups[2].Value, CultureInfo.InvariantCulture), 1);
        }

        // the bounds of a run's requests with waits that take no time: at most three requests for a month, as in production
        internal static SearchHostOptions Options() => new SearchHostOptions
        {
            Transport = Send,
            RetryDelay = TimeSpan.FromMilliseconds(1),
            HeavyTrafficDelay = TimeSpan.FromMilliseconds(1),
        };

        // ---- the monitoring's check of the same answers ----

        // a second search for a monitoring: one night of the answered month, and a word that is no date, which the
        // monitoring's start says once as a warning (the search's dates)
        internal const string DatesFile = "Parity dates.yaml";
        internal const string DatesName = "Parity dates";
        internal static string DatesSearchText() =>
            "displayName: " + DatesName + "\nautoRun: true\ncampgroundID: '" + CampgroundId + "'\ntotalHumans: 2\nsearchBy: SpecificDates\nsearchValue: 0\n" +
            "searchValueDates:\n  - " + Iso(NightA(10)) + "\n  - soon\n" +
            "showMonday: true\nshowTuesday: true\nshowWednesday: true\nshowThursday: true\nshowFriday: true\nshowSaturday: true\nshowSunday: true\n" +
            "filterMatching: Exact\nconsecutiveDays: 1\n";
        internal const string DateNote = "search \"" + DatesName + "\": \"soon\" in searchValueDates is not a date and is ignored.";

        // recreation.gov's answer in heavy traffic (status 200): a request that is tried again, within the bounds
        internal const string HeavyTraffic = "{\"campsites\":\"We are currently experiencing heavy traffic on our site\"}";

        // the answers for a seam that gives a body only (the monitoring's download seam, taken as status 200): the answered
        // month's body, heavy traffic for every other month (asked three times, a second apart, then not checked)
        internal static string Download(string Url)
        {
            DateTime Month = MonthOf(Url);
            return Month.Year == MonthA.Year && Month.Month == MonthA.Month ? MonthABody() : HeavyTraffic;
        }

        // A Camp.History marker a check cannot remove: Alder's 12th night of the answered month (not open there, so the
        // check re-arms it), with a file inside, which keeps the marker. The check says so in one warning and goes on
        internal static string KeepAMarker(string ConfigPath)
        {
            DateTime Night = NightA(12);
            string Marker = Path.Join(ConfigPath, "Camp.History", Night.Year.ToString(CultureInfo.InvariantCulture), Night.Month.ToString(CultureInfo.InvariantCulture),
                Night.Day.ToString(CultureInfo.InvariantCulture), Alder);
            Directory.CreateDirectory(Marker);
            File.WriteAllText(Path.Join(Marker, "kept.txt"), "kept");
            return Marker;
        }

        // ---- the shared layer itself: what every interface must show ----

        // The run through the search service and the Results layer, with the given folders (the settings folder holds
        // SearchFile, the cache folder the campground): the sentences and rows every interface is given
        internal static ResultsOutcome Anchor(string ConfigPath, string CachePath)
        {
            var Files = new[] { SearchFile };
            SearchRunPlan Plan = CampsiteSearch.Plan(new SearchRunRequest(ConfigPath, CachePath, Files), DateTime.Now);
            SearchRunResult Result = CampsiteSearch.Run(Plan, null, CancellationToken.None, Options());
            return new ResultsOutcome(Result, Files);
        }

        // the campsite's name as the answers' ID names it
        internal static string NameOf(string Id) => Sites.Single(Site => Site.Id == Id).Name;

        // What the shared layer says of a run, sentence by sentence: the run's summary and its warnings (the campsites the
        // campground data does not have), each search's status, counts, months (which were checked and which were not) and
        // problems, each stay with whether one campsite is open every night, each night and each opening's campsite. An
        // interface shows every one of them, in its own layout
        internal static List<string> Sentences(ResultsOutcome Outcome)
        {
            var All = new List<string> { Outcome.Summary };
            All.AddRange(Outcome.IssueLines);
            foreach (ResultSearchViewModel Search in Outcome.Searches)
            {
                All.Add(Search.StatusText);
                All.Add(Search.CountsText);
                All.Add(Search.MonthsText);
                All.AddRange(Search.IssueLines);
                foreach (ResultRow Row in Search.Rows)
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
            }
            return All.Where(Text => Text.Length > 0).Distinct(StringComparer.Ordinal).ToList();
        }

        // The same without anything of a layout: the sentences above but a list's rows that only group (a night's row with
        // its count of campsites), and each opening's own night in their place. An interface that lists the openings one by
        // one and says a stay with its opening (the interactive console) shows every one of these
        internal static List<string> Facts(ResultsOutcome Outcome)
        {
            var Grouping = new HashSet<string>(Outcome.Searches.SelectMany(Search => Search.Rows).OfType<ResultDateRow>().Select(Row => Row.Text), StringComparer.Ordinal);
            List<string> All = Sentences(Outcome).Where(Text => !Grouping.Contains(Text)).ToList();
            All.AddRange(Outcome.Result.Searches.SelectMany(Search => Search.Openings).Select(Opening => ResultText.Night(Opening.Night)));
            return All.Distinct(StringComparer.Ordinal).ToList();
        }
    }

    // v0.6.0's PR 1: what the three interfaces each write for themselves and must keep alike, because a difference would
    // change what a person saves or is told (never a layout): the search settings the guided setup's search step shows,
    // by their keys. Each interface's own test holds its step to this one list
    internal static class ParityContracts
    {
        internal static readonly string[] GuidedSearchSettings =
        {
            "displayName", "autoRun", "campgroundID", "totalHumans", "searchBy", "searchValue", "searchValueDates", "consecutiveDays", "stayAtOneCampsite"
        };
    }

    // v0.6.0's PR 1: one guided setup that every modern interface is taken through with the same answers, and what it must
    // leave saved. The start: a General.yaml that monitors nothing and an Ntfy.yaml that is turned off. The answers: ntfy;
    // ntfy turned on, saved; a new search by its name, its campground chosen (the campground the host's own fixture offers),
    // enabled, saved; the monitoring turned on. Each interface's own forms save; the saved files are then read back by their
    // meaning (every key and value of every settings and search file, and how the monitoring's start judges the folder),
    // never by their bytes or a layout.
    internal static class ParityGuided
    {
        internal const string SearchName = "Guided trip";
        internal const string SearchFile = SearchName + ".yaml";
        // a server that is never asked: the guided setup's own test notification is no part of this scenario
        internal const string Server = "https://ntfy.example.invalid";
        internal const string Topic = "parity-guided-topic-0123456789";
        internal const string GeneralBefore = "outputTo: Console\nrefreshRidbDataDayInterval: 30\nlastRidbDataRefresh: 2026-11-20T00:00:00Z\nautoRefresh: false\n";
        internal const string NtfyBefore = "enabled: false\nserver: " + Server + "\ntopic: " + Topic + "\n";

        internal static void WriteStart(string Folder)
        {
            File.WriteAllText(Path.Join(Folder, "General.yaml"), GeneralBefore);
            File.WriteAllText(Path.Join(Folder, "Ntfy.yaml"), NtfyBefore);
        }

        // what the answers must leave, whichever interface saved it
        internal static string[] Expected(string CampgroundId) => new[]
        {
            "General.yaml: autoRefresh = false",
            "General.yaml: lastRidbDataRefresh = 2026-11-20T00:00:00Z",
            "General.yaml: outputTo = Ntfy",
            "General.yaml: refreshRidbDataDayInterval = 30",
            SearchFile + ": autoRun = true",
            SearchFile + ": campgroundID = " + CampgroundId,
            SearchFile + ": consecutiveDays = 1",
            // a new search is the blank search under its file's name: no display name is written (D161)
            SearchFile + ": displayName = ",
            SearchFile + ": excludeAttributes = []",
            SearchFile + ": excludeCampsiteType = []",
            SearchFile + ": excludeEquipment = []",
            SearchFile + ": excludeSites = []",
            SearchFile + ": filterMatching = Exact",
            SearchFile + ": includeAttributes = []",
            SearchFile + ": includeCampsiteType = []",
            SearchFile + ": includeEquipment = []",
            SearchFile + ": includeSites = []",
            SearchFile + ": searchBy = DaysOut",
            SearchFile + ": searchValue = 1",
            SearchFile + ": searchValueDates = []",
            SearchFile + ": showFriday = true",
            SearchFile + ": showMonday = true",
            SearchFile + ": showSaturday = true",
            SearchFile + ": showSunday = true",
            SearchFile + ": showThursday = true",
            SearchFile + ": showTuesday = true",
            SearchFile + ": showWednesday = true",
            SearchFile + ": stayAtOneCampsite = false",
            SearchFile + ": totalHumans = 1",
            "Ntfy.yaml: enabled = true",
            "Ntfy.yaml: server = " + Server,
            "Ntfy.yaml: topic = " + Topic,
            "the monitoring's start: outputTo Ntfy, 1 search file, 0 problems",
        };

        // The folder's saved meaning: every key and value of each settings and search file (Web.yaml is the web UI's own and
        // left out), in the files' and keys' order by name, then how the monitoring's start judges the folder for ntfy
        internal static List<string> Meaning(string Folder)
        {
            var Lines = new List<string>();
            var Reader = new YamlDotNet.Serialization.DeserializerBuilder().Build();
            foreach (string Path_ in Directory.GetFiles(Folder, "*.yaml").OrderBy(P => Path.GetFileName(P), StringComparer.Ordinal))
            {
                string Name = Path.GetFileName(Path_);
                if (Name == "Web.yaml")
                {
                    continue;
                }
                var Keys = Reader.Deserialize<Dictionary<string, object?>>(File.ReadAllText(Path_)) ?? new Dictionary<string, object?>();
                foreach (KeyValuePair<string, object?> Key in Keys.OrderBy(K => K.Key, StringComparer.Ordinal))
                {
                    Lines.Add(Name + ": " + Key.Key + " = " + Say(Key.Value));
                }
            }
            GuidedSetupStatus Status = GuidedSetupStatus.Read(Folder, DateTime.Now);
            int Problems = Status.StartProblems(GuidedSetupMethod.Ntfy).Count + Status.SearchProblems.Count;
            Lines.Add("the monitoring's start: outputTo " + (Status.SavedOutput?.ToString() ?? "none") + ", "
                + Status.SearchFileCount.ToString(CultureInfo.InvariantCulture) + " search file" + (Status.SearchFileCount == 1 ? "" : "s") + ", "
                + Problems.ToString(CultureInfo.InvariantCulture) + " problems");
            return Lines;
        }

        private static string Say(object? Value) => Value switch
        {
            null => "",
            string Text => Text,
            System.Collections.IEnumerable Items => "[" + string.Join(", ", Items.Cast<object?>().Select(Say)) + "]",
            _ => System.Convert.ToString(Value, CultureInfo.InvariantCulture) ?? ""
        };
    }
}
