using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.RecDotOrg.api;
using CampertronLibrary.function.RecDotOrg.data;
using CampertronLibrary.function.RecDotOrg.search;

namespace CampertronUnitTests.function.RecDotOrg.search
{
    // v0.5.0's PR 1 (D171): the output-equivalence harness. A later change that only makes the search's local work
    // faster (the plan's PR 4) must give, for the same input, the same output: the same text, the same tagged values in
    // the same order, the same typed results. The harness runs fixed scenarios of synthetic input (a campground cache it
    // writes itself, months it builds itself, a fixed clock, a set culture) through the search's two entries, the
    // console's and the monitoring's call (AvailabilityApi.GetAvailabilitiesByCampground, for Console, HtmlFile and
    // Email) and the search service (CampsiteSearch.Run), and writes everything they give into one text, the
    // transcript: every value of every search's stream (its write type, color, tag, text and every metadata field), the
    // text the values spell, the openings the monitoring would hand to its history, and the typed results with each
    // stay's nights and each night's campsites. Two transcripts are equal exactly when all of that is equal, byte for
    // byte; FirstDifference names the first line that is not. Nothing here is a recreation.gov answer: the campgrounds,
    // campsites and months are invented, and their shape is the one the existing tests use.
    internal sealed record EquivalenceSite(string Id, string Name, string Loop, string Type, int Min, int Max, string[] Equipment, (string Name, string Value)[] Attributes);

    // Humans: the search's totalHumans; OmitNights: a file without consecutiveDays (v0.5.0's PR 4 added both, for its three
    // scenarios; a search without them is written exactly as before)
    internal sealed record EquivalenceSearch(string File, string Campground, string Dates, int Consecutive = 1, bool OneCampsite = false, string Weekdays = "MTWTFSS", string Extra = "",
        int Humans = 2, bool OmitNights = false);

    internal sealed record EquivalenceScenario(string Name, EquivalenceSearch[] Searches, Func<string, string, DateTime, bool> Open)
    {
        public override string ToString() => Name;
    }

    // what one scenario gave in one culture, as the objects the search returned (a test may change them to see that the
    // transcript notices)
    internal sealed class EquivalenceCapture
    {
        internal string Scenario = string.Empty;
        internal string Culture = string.Empty;
        internal readonly List<(OutputType Output, string File, List<ConsoleConfig.ConsoleConfigValue> Values)> Streams = new();
        internal readonly List<(OutputType Output, List<string> Hits)> Filtered = new();
        internal SearchRunResult Run = null!;
        internal readonly List<string> Asked = new();
    }

    internal static class SearchEquivalence
    {
        internal const string Alpha = "990001";
        internal const string Bravo = "990002";
        internal static readonly DateTime Clock = new DateTime(2027, 6, 10, 8, 0, 0);
        internal static readonly string[] Cultures = { "en-US", "de-DE" };
        internal static readonly OutputType[] Outputs = { OutputType.Console, OutputType.HtmlFile, OutputType.Email };

        // ---- the synthetic campgrounds ----

        // Alpha's campsites in the order its cache file has them. The IDs sort differently as text and as numbers; one
        // campsite takes only groups of eight or more; one has neither equipment nor attributes
        internal static readonly EquivalenceSite[] AlphaSites =
        {
            new("9300", "C03", "Loop C", "STANDARD NONELECTRIC", 1, 6, new[] { "Tent", "RV" }, new[] { ("Checkin Time", "2:00 PM"), ("Checkout Time", "12:00 PM"), ("Shade", "Yes") }),
            new("9020", "A01", "Loop A", "TENT ONLY NONELECTRIC", 1, 4, new[] { "Tent" }, new[] { ("Checkout Time", "11:00 AM"), ("Checkin Time", "1:00 PM"), ("Pets Allowed", "Yes") }),
            new("9101", "B07", "Loop B", "STANDARD ELECTRIC", 1, 8, new[] { "RV", "Trailer", "Tent" }, new[] { ("Checkin Time", "3:00 PM"), ("Checkout Time", "11:00 AM") }),
            new("10005", "G1", "Group", "GROUP STANDARD NONELECTRIC", 8, 30, new[] { "Tent" }, new[] { ("Checkin Time", "2:00 PM"), ("Checkout Time", "12:00 PM") }),
            new("9102", "B08", "Loop B", "STANDARD ELECTRIC", 1, 8, Array.Empty<string>(), Array.Empty<(string, string)>()),
            new("9110", "W02", "Walk-In", "WALK TO", 1, 2, new[] { "Tent" }, new[] { ("Checkin Time", "2:00 PM"), ("Checkout Time", "12:00 PM") }),
            // in the cache and in no month
            new("9500", "X01", "Loop X", "STANDARD NONELECTRIC", 1, 6, new[] { "Tent" }, new[] { ("Checkin Time", "2:00 PM"), ("Checkout Time", "12:00 PM") })
        };

        internal static readonly EquivalenceSite[] BravoSites =
        {
            new("8002", "002", "Main", "STANDARD NONELECTRIC", 1, 6, new[] { "Tent" }, new[] { ("Checkin Time", "4:00 PM"), ("Checkout Time", "10:00 AM") }),
            new("8001", "001", "Main", "STANDARD NONELECTRIC", 1, 6, new[] { "Tent", "RV" }, new[] { ("Checkin Time", "4:00 PM"), ("Checkout Time", "10:00 AM") })
        };

        // the order a month lists the campsites in: neither the cache's nor the IDs'; 9999 is in every month and in no cache
        private static readonly Dictionary<string, string[]> AnswerOrder = new()
        {
            [Alpha] = new[] { "9110", "9999", "9020", "10005", "9300", "9102", "9101" },
            [Bravo] = new[] { "8001", "8002" }
        };

        private static EquivalenceSite? SiteOf(string Id) => AlphaSites.Concat(BravoSites).FirstOrDefault(S => S.Id == Id);

        // a campground's search cache as a search builds it
        internal static void WriteCache(string CachePath)
        {
            Directory.CreateDirectory(CachePath);
            foreach ((string Id, string Name, EquivalenceSite[] Sites) in new[] { (Alpha, "ALPHA CAMPGROUND", AlphaSites), (Bravo, "BRAVO CAMPGROUND", BravoSites) })
            {
                File.WriteAllText(Path.Join(CachePath, Id + "-CampInfo.json"), JsonSerializer.Serialize(new ReturnParkCampground { ParkName = "Equivalence National Park", CampsiteName = Name }));
                File.WriteAllText(Path.Join(CachePath, Id + "-Campsites.json"), JsonSerializer.Serialize(Sites.Select(Site => new CampsitesRecdata
                {
                    CampsiteID = Site.Id, FacilityID = Id, CampsiteName = Site.Name, CampsiteType = Site.Type, Loop = Site.Loop
                }).ToList()));
                foreach (EquivalenceSite Site in Sites)
                {
                    File.WriteAllText(Path.Join(CachePath, Site.Id + "-Equipment.json"), JsonSerializer.Serialize(Site.Equipment.ToList()));
                    File.WriteAllText(Path.Join(CachePath, Site.Id + "-Attributes.json"),
                        JsonSerializer.Serialize(Site.Attributes.Select(A => new AttributeValuePair { AttributeName = A.Name, AttributeValue = A.Value }).ToList()));
                }
                File.WriteAllText(Path.Join(CachePath, Id + "-Cached.json"), "\"2027-06-01\"");
            }
        }

        // a campground's month: each campsite with a status under every day of the month, as the existing tests write it
        internal static string MonthOf(string Campground, DateTime Month, Func<string, string, DateTime, bool> Open)
        {
            int Days = DateTime.DaysInMonth(Month.Year, Month.Month);
            var Json = new StringBuilder("{\"campsites\":{");
            string[] Ids = AnswerOrder[Campground];
            for (int Index = 0; Index < Ids.Length; Index++)
            {
                string Id = Ids[Index];
                EquivalenceSite? Site = SiteOf(Id);
                Json.Append(Index > 0 ? "," : string.Empty).Append('"').Append(Id).Append("\":{\"availabilities\":{");
                for (int Day = 0; Day < Days; Day++)
                {
                    DateTime Night = Month.AddDays(Day);
                    Json.Append(Day > 0 ? "," : string.Empty).Append('"').Append(Night.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append("T00:00:00Z\":\"")
                        .Append(Open(Campground, Id, Night) ? "Available" : (Day % 2 == 0 ? "Reserved" : "Not Reservable")).Append('"');
                }
                Json.Append("},\"campsite_id\":\"").Append(Id).Append("\",\"campsite_type\":\"").Append(Site?.Type ?? "STANDARD NONELECTRIC").Append("\",\"loop\":\"")
                    .Append(Site?.Loop ?? "Loop Z").Append("\",\"max_num_people\":").Append((Site?.Max ?? 6).ToString(CultureInfo.InvariantCulture)).Append(",\"min_num_people\":")
                    .Append((Site?.Min ?? 1).ToString(CultureInfo.InvariantCulture)).Append(",\"site\":\"").Append(Site?.Name ?? "Z99").Append("\"}");
            }
            return Json.Append("},\"count\":").Append(Ids.Length.ToString(CultureInfo.InvariantCulture)).Append('}').ToString();
        }

        // ---- the scenarios ----

        private static DateTime D(int Month, int Day) => new DateTime(2027, Month, Day);

        private static string Range(DateTime First, DateTime Last) => "searchBy: StartEndDate\nsearchValue: 0\nsearchValueDates:\n- " + Iso(First) + "\n- " + Iso(Last) + "\n";

        private static string Specific(params DateTime[] Dates) => "searchBy: SpecificDates\nsearchValue: 0\nsearchValueDates:\n" + string.Concat(Dates.Select(Date => "- " + Iso(Date) + "\n"));

        private static string Iso(DateTime Date) => Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        // the nights each campsite is open, as a lookup
        private static Func<string, string, DateTime, bool> Nights(params (string Site, DateTime[] Nights)[] Open)
        {
            var Set = new HashSet<(string, DateTime)>(Open.SelectMany(O => O.Nights.Select(N => (O.Site, N))));
            return (Campground, Site, Night) => Set.Contains((Site, Night));
        }

        private static DateTime[] Of(params DateTime[] Nights) => Nights;

        // the group campsite (never for two people) and the campsite no cache knows are open every night: neither is ever a result
        private static Func<string, string, DateTime, bool> WithNeverMatching(Func<string, string, DateTime, bool> Open) =>
            (Campground, Site, Night) => Site == "10005" || Site == "9999" || Open(Campground, Site, Night);

        private static readonly Func<string, string, DateTime, bool> StayNights = Nights(
            ("9020", Of(D(6, 27), D(6, 28), D(7, 5), D(7, 6))),
            ("9101", Of(D(6, 28), D(6, 29), D(6, 30))),
            ("9300", Of(D(6, 30), D(7, 1), D(7, 2))),
            ("9102", Of(D(7, 1))),
            ("9110", Of(D(7, 4))));

        private static readonly Func<string, string, DateTime, bool> Pattern = (Campground, Site, Night) =>
            (Night.DayOfYear + int.Parse(Site, CultureInfo.InvariantCulture)) % (Site.EndsWith('0') ? 2 : 3) == 0;

        internal static readonly EquivalenceScenario[] Scenarios =
        {
            //one date is a list of one date (a range from a day to the same day is refused when a search is loaded)
            new("one-date", new[] { new EquivalenceSearch("Trip.yaml", Alpha, Specific(D(6, 18))) },
                WithNeverMatching(Nights(("9020", Of(D(6, 18))), ("9300", Of(D(6, 18))), ("9101", Of(D(6, 17), D(6, 19)))))),
            new("full-month", new[] { new EquivalenceSearch("Trip.yaml", Alpha, Range(D(7, 1), D(7, 31))) }, WithNeverMatching(Pattern)),
            new("one-campsite", new[] { new EquivalenceSearch("Trip.yaml", Alpha, Range(D(6, 12), D(7, 5))) },
                WithNeverMatching(Nights(("9101", Of(D(6, 12), D(6, 13), D(6, 20), D(6, 30), D(7, 1), D(7, 5)))))),
            new("multiple-campsites", new[] { new EquivalenceSearch("Trip.yaml", Alpha, Range(D(6, 12), D(6, 30))) }, WithNeverMatching(Pattern)),
            new("no-matching-campsite", new[]
                {
                    new EquivalenceSearch("Nights.yaml", Alpha, Range(D(6, 12), D(7, 10))),
                    new EquivalenceSearch("Moving.yaml", Alpha, Range(D(6, 12), D(7, 10)), 2),
                    new EquivalenceSearch("Staying.yaml", Alpha, Range(D(6, 12), D(7, 10)), 2, OneCampsite: true)
                },
                WithNeverMatching((Campground, Site, Night) => false)),
            new("moving-stays", new[] { new EquivalenceSearch("Stay.yaml", Alpha, Range(D(6, 26), D(7, 6)), 3) }, WithNeverMatching(StayNights)),
            new("same-campsite-stays", new[] { new EquivalenceSearch("Stay.yaml", Alpha, Range(D(6, 26), D(7, 6)), 2, OneCampsite: true) }, WithNeverMatching(StayNights)),
            new("shared-campground-and-month", new[]
                {
                    new EquivalenceSearch("One.yaml", Alpha, Range(D(6, 12), D(6, 20))),
                    new EquivalenceSearch("Two.yaml", Alpha, Range(D(6, 15), D(6, 25)), 2),
                    new EquivalenceSearch("Three.yaml", Alpha, Range(D(6, 14), D(6, 28)), 2, OneCampsite: true, Extra: "includeEquipment:\n- Tent\n"),
                    new EquivalenceSearch("Four.yaml", Bravo, Range(D(6, 12), D(6, 20))),
                    new EquivalenceSearch("Five.yaml", Alpha, Range(D(6, 12), D(6, 30)), Weekdays: "----FS-", Extra: "excludeSites:\n- B07\n")
                },
                //the pattern, and two campsites with nights in a row (the pattern alone has none at one campsite)
                WithNeverMatching((Campground, Site, Night) => Pattern(Campground, Site, Night) || (Site == "9020" && Night >= D(6, 16) && Night <= D(6, 18)) ||
                    (Site == "9101" && Night >= D(6, 21) && Night <= D(6, 22)))),
            new("duplicate-and-unsorted-dates", new[]
                {
                    new EquivalenceSearch("Nights.yaml", Alpha, Specific(D(6, 22), D(6, 19), D(6, 22), D(7, 2), D(6, 20), D(6, 19), D(7, 1))),
                    new EquivalenceSearch("Moving.yaml", Alpha, Specific(D(6, 22), D(6, 19), D(6, 22), D(7, 2), D(6, 20), D(6, 19), D(7, 1)), 2),
                    new EquivalenceSearch("Staying.yaml", Alpha, Specific(D(7, 2), D(6, 20), D(6, 19), D(7, 1), D(6, 19)), 2, OneCampsite: true)
                },
                WithNeverMatching((Campground, Site, Night) => Site != "9110" && Site != "8002")),
            //v0.5.0's PR 4: three scenarios more, their reference lines taken from the search as it was before that pull
            //request changed how it works (the lines of the nine above were not touched).
            //Campsites are open and nobody fits: forty people at campsites for at most thirty
            new("nobody-fits", new[]
                {
                    new EquivalenceSearch("Nights.yaml", Alpha, Range(D(6, 12), D(7, 10)), Humans: 40),
                    new EquivalenceSearch("Moving.yaml", Alpha, Range(D(6, 12), D(7, 10)), 2, Humans: 40),
                    new EquivalenceSearch("Staying.yaml", Alpha, Range(D(6, 12), D(7, 10)), 2, OneCampsite: true, Humans: 40)
                },
                WithNeverMatching(Pattern)),
            //consecutiveDays missing, 0, negative, 1 and above 1 beside each other (the first three are searches of single
            //nights since v0.5.0's PR 3)
            new("nights-missing-zero-negative-one-and-more", new[]
                {
                    new EquivalenceSearch("Missing.yaml", Alpha, Range(D(6, 14), D(6, 24)), OmitNights: true),
                    new EquivalenceSearch("Zero.yaml", Alpha, Range(D(6, 14), D(6, 24)), 0),
                    new EquivalenceSearch("Negative.yaml", Alpha, Range(D(6, 14), D(6, 24)), -2),
                    new EquivalenceSearch("One.yaml", Alpha, Range(D(6, 14), D(6, 24)), 1),
                    new EquivalenceSearch("Two.yaml", Alpha, Range(D(6, 14), D(6, 24)), 2),
                    new EquivalenceSearch("TwoStaying.yaml", Alpha, Range(D(6, 14), D(6, 24)), 2, OneCampsite: true)
                },
                WithNeverMatching((Campground, Site, Night) => Pattern(Campground, Site, Night) || (Site == "9020" && Night >= D(6, 16) && Night <= D(6, 18)))),
            //dates written exactly as yyyy-MM-dd, year first in other spellings (with a time of day, with a Z), in a
            //spelling left to the culture's reading that en-US and de-DE read alike (the compatibility reading; the
            //spellings they read differently are SearchDateTextTests' and SearchDatesTests'), and a date that does not exist
            new("written-dates", new[]
                {
                    new EquivalenceSearch("Iso.yaml", Alpha, "searchBy: SpecificDates\nsearchValue: 0\nsearchValueDates:\n- 2027-06-19\n- 2027-06-22\n- 2027-07-02\n"),
                    new EquivalenceSearch("Older.yaml", Alpha, "searchBy: SpecificDates\nsearchValue: 0\nsearchValueDates:\n- '2027-6-19'\n- 2027-06-22 14:30\n- 2027-07-02T08:00:00Z\n" +
                        "- 2027/06/25\n- 2027-02-30\n"),
                    new EquivalenceSearch("Range.yaml", Alpha, "searchBy: StartEndDate\nsearchValue: 0\nsearchValueDates:\n- '2027-6-19'\n- 2027-06-22 14:30\n")
                },
                WithNeverMatching(Pattern))
        };

        internal static EquivalenceScenario Scenario(string Name) => Scenarios.Single(S => S.Name == Name);

        private static string SearchText(EquivalenceSearch Search)
        {
            string Day(int Index) => Search.Weekdays[Index] == '-' ? "false" : "true";
            return "displayName: " + Path.GetFileNameWithoutExtension(Search.File) + " search\nautoRun: true\ncampgroundID: '" + Search.Campground + "'\ntotalHumans: " +
                Search.Humans.ToString(CultureInfo.InvariantCulture) + "\n" + Search.Dates +
                "showMonday: " + Day(0) + "\nshowTuesday: " + Day(1) + "\nshowWednesday: " + Day(2) + "\nshowThursday: " + Day(3) + "\nshowFriday: " + Day(4) +
                "\nshowSaturday: " + Day(5) + "\nshowSunday: " + Day(6) + (Search.OmitNights ? string.Empty : "\nconsecutiveDays: " + Search.Consecutive.ToString(CultureInfo.InvariantCulture)) +
                "\nstayAtOneCampsite: " + (Search.OneCampsite ? "true" : "false") + "\n" + Search.Extra;
        }

        // ---- the capture ----

        // One scenario in one culture, through both entries. ConfigPath is an empty folder of the caller's (the search
        // files are written into it), CachePath the folder WriteCache filled. The culture is set for the capture and put back
        internal static EquivalenceCapture Capture(EquivalenceScenario Scenario, string Culture, string ConfigPath, string CachePath)
        {
            CultureInfo Original = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = new CultureInfo(Culture);
            try
            {
                var Captured = new EquivalenceCapture { Scenario = Scenario.Name, Culture = Culture };
                foreach (EquivalenceSearch Search in Scenario.Searches)
                {
                    File.WriteAllText(Path.Join(ConfigPath, Search.File), SearchText(Search));
                }
                string[] Files = Scenario.Searches.Select(S => S.File).ToArray();

                //the search service, its months from memory
                var Asked = new ConcurrentQueue<string>();
                SearchRunPlan Plan = CampsiteSearch.Plan(new SearchRunRequest(ConfigPath, CachePath, Files), Clock);
                Task<SearchRunResult> Running = Task.Run(() => CampsiteSearch.Run(Plan, null, CancellationToken.None, new SearchHostOptions
                {
                    Transport = (Request, Token) =>
                    {
                        Asked.Enqueue(Request.Url);
                        return new SearchResponse(200, MonthOf(Request.CampgroundId, Request.Month, Scenario.Open));
                    },
                    RetryDelay = TimeSpan.Zero,
                    HeavyTrafficDelay = TimeSpan.Zero,
                    Now = () => Clock,
                    KeepOutputValues = true
                }));
                Assert.That(Running.Wait(TimeSpan.FromSeconds(120)), Is.True, "the run returned");
                Captured.Run = Running.Result;
                Captured.Asked.AddRange(Asked.OrderBy(Url => Url, StringComparer.Ordinal));

                //the console's and the monitoring's call: the same files, the months already in the run's data
                foreach (OutputType Output in Outputs)
                {
                    RunningData RunData = SearchTestBase.EmptyRun();
                    RunData.Now = () => Clock;
                    foreach (string Campground in new[] { Alpha, Bravo })
                    {
                        for (int Ahead = 0; Ahead < 6; Ahead++)
                        {
                            DateTime Month = new DateTime(Clock.Year, Clock.Month, 1).AddMonths(Ahead);
                            bool Heavy = false;
                            bool Received = false;
                            string Url = AvailabilityApi.MonthUrl(Campground, Month);
                            RunData.SiteData[Url] = Data.DynamicDeserialize(MonthOf(Campground, Month, Scenario.Open), ref Heavy, ref Received);
                            RunData.Urls[Url] = true;
                        }
                    }
                    var Config = new CampertronInternalConfig { GeneralConfig = new GeneralConfig { OutputTo = Output }, ConfigPath = ConfigPath, CachePath = CachePath };
                    foreach (string FileName in Files)
                    {
                        CampertronConfig Search = Yaml.LoadSettingsText<CampertronConfig>(File.ReadAllText(Path.Join(ConfigPath, FileName)))!;
                        Search.RegenerateSearchData(Clock);
                        Captured.Streams.Add((Output, FileName, AvailabilityApi.GetAvailabilitiesByCampground(Search, ref RunData, Config)));
                    }
                    Captured.Filtered.Add((Output, RunData.FilteredAvailableData.Select(Hit => Hit.CampsiteID + "|" + Stamp(Hit.HitDate)).OrderBy(Line => Line, StringComparer.Ordinal).ToList()));
                }
                return Captured;
            }
            finally
            {
                CultureInfo.CurrentCulture = Original;
            }
        }

        // ---- the transcript ----

        private static string Stamp(DateTime Value) => Value.ToString("yyyy-MM-dd'T'HH:mm:ss.fffffff", CultureInfo.InvariantCulture);

        private static string Escape(string? Text) => Text == null ? "<null>" : Text.Replace("\\", "\\\\").Replace("\r", "\\r").Replace("\n", "\\n");

        private static string Plain(object? Value) => Value switch
        {
            null => "<null>",
            DateTime Date => Stamp(Date),
            string Text => Escape(Text),
            IEnumerable<string> List => "[" + string.Join(",", List.Select(Escape)) + "]",
            IFormattable Formattable => Formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => Value.ToString() ?? string.Empty
        };

        private static readonly PropertyInfo[] MetadataFields =
            typeof(ConsoleConfig.OutputMetadata).GetProperties(BindingFlags.Public | BindingFlags.Instance).OrderBy(P => P.Name, StringComparer.Ordinal).ToArray();

        // every field of a value's metadata, by name: a field a later version adds is in the transcript without a change here
        private static string Meta(ConsoleConfig.OutputMetadata? Metadata) =>
            Metadata == null ? "-" : string.Join(";", MetadataFields.Select(Field => Field.Name + "=" + Plain(Field.GetValue(Metadata))));

        internal static string Line(ConsoleConfig.ConsoleConfigValue Value) =>
            string.Join("|", Value.ConfigType, Value.Color, Value.Kind, Escape(Value.ConfigValue), Meta(Value.Metadata));

        // what the values spell when written one after another (ConsoleOutputGoldenTests.Spell): the text of the stream
        internal static string Spell(IEnumerable<ConsoleConfig.ConsoleConfigValue> Values)
        {
            var Text = new StringBuilder();
            foreach (ConsoleConfig.ConsoleConfigValue Value in Values)
            {
                Text.Append(Value.ConfigValue);
                if (Value.ConfigType == ConsoleConfig.ConfigType.WriteLine || Value.ConfigType == ConsoleConfig.ConfigType.WriteLineColor)
                {
                    Text.Append('\n');
                }
            }
            return Text.ToString();
        }

        private static string Opening(SearchOpening O) => string.Join("|", O.CampsiteId, Stamp(O.Night), Plain(O.CampsiteName), Plain(O.Loop), Plain(O.CampsiteType), Plain(O.Equipment),
            Plain(O.CheckinTime), Plain(O.CheckoutTime), Plain(O.MinOccupancy), Plain(O.MaxOccupancy), O.BookingUrl);

        // the typed results of a run: nothing in these lines is written in the run's culture
        internal static List<string> Typed(SearchRunResult Run)
        {
            var Lines = new List<string>
            {
                "run status=" + Run.Status + " planned=" + Run.RequestsPlanned + " completed=" + Run.RequestsCompleted + " failed=" + Run.RequestsFailed +
                " issues=" + Run.Issues.Count + " defects=" + Run.Defects.Count
            };
            foreach (SearchResult Search in Run.Searches)
            {
                Lines.Add("search " + Search.FileName + " name=" + Plain(Search.DisplayName) + " autoRun=" + Search.AutoRun + " campground=" + Plain(Search.CampgroundId) +
                    " campgroundName=" + Plain(Search.CampgroundName) + " park=" + Plain(Search.ParkName) + " nights=" + Search.ConsecutiveNights + " oneCampsite=" + Search.StayAtOneCampsite +
                    " state=" + Search.State + " planned=" + Search.RequestsPlanned + " completed=" + Search.RequestsCompleted + " issues=" + Search.Issues.Count +
                    " diagnostics=" + Search.Diagnostics.Count);
                Lines.AddRange(Search.Months.Select(Month => "  month " + Stamp(Month.Month) + " checked=" + Month.Checked + " reason=" + Plain(Month.Reason)));
                Lines.AddRange(Search.Openings.Select(O => "  opening " + Opening(O)));
                foreach (SearchSite Site in Search.Sites)
                {
                    Lines.Add("  site " + string.Join("|", Site.CampsiteId, Plain(Site.CampsiteName), Plain(Site.Loop), Plain(Site.CampsiteType), Plain(Site.Equipment), Plain(Site.CheckinTime),
                        Plain(Site.CheckoutTime), Plain(Site.MinOccupancy), Plain(Site.MaxOccupancy), Site.BookingUrl) + " nights=" + Plain(Site.Nights.Select(Stamp)) +
                        " stays=" + Plain(Site.Stays.Select(Stay => Stamp(Stay.FirstNight) + "+" + Stay.Nights)));
                }
                foreach (SearchAcrossStay Stay in Search.AcrossStays)
                {
                    Lines.Add("  stay " + Stamp(Stay.FirstNight) + "+" + Stay.Nights + " checkout=" + Stamp(Stay.CheckoutDate) + " everyNight=" + Plain(Stay.EveryNight.Select(O => O.CampsiteId)));
                    //each night of the stay with the campsites open that night, in the stay's order
                    Lines.AddRange(Stay.Openings.Select(O => "    night " + Stamp(O.Night) + " campsite " + O.CampsiteId));
                }
            }
            return Lines;
        }

        // The transcript: a section for the typed results, then for each stream its text and its values, then what the
        // call handed on for the history. Lines end with a line feed; a text's line ends are escaped, so one value is one line
        internal static List<string> Transcript(EquivalenceCapture Captured)
        {
            var Lines = new List<string> { "# scenario " + Captured.Scenario + " culture " + Captured.Culture };
            Lines.Add("## asked");
            Lines.AddRange(Captured.Asked);
            Lines.Add("## typed");
            Lines.AddRange(Typed(Captured.Run));
            foreach (SearchResult Search in Captured.Run.Searches)
            {
                Stream(Lines, "Run", Search.FileName, Search.OutputValues);
            }
            foreach ((OutputType Output, string FileName, List<ConsoleConfig.ConsoleConfigValue> Values) in Captured.Streams)
            {
                Stream(Lines, Output.ToString(), FileName, Values);
            }
            foreach ((OutputType Output, List<string> Hits) in Captured.Filtered)
            {
                Lines.Add("## handed-on " + Output);
                Lines.AddRange(Hits);
            }
            return Lines;
        }

        private static void Stream(List<string> Lines, string Entry, string FileName, IReadOnlyList<ConsoleConfig.ConsoleConfigValue>? Values)
        {
            Lines.Add("## text " + Entry + " " + FileName);
            Lines.Add(Values == null ? "<none>" : Escape(Spell(Values)));
            Lines.Add("## values " + Entry + " " + FileName + " " + (Values?.Count ?? 0).ToString(CultureInfo.InvariantCulture));
            Lines.AddRange((Values ?? Array.Empty<ConsoleConfig.ConsoleConfigValue>()).Select(Line));
        }

        internal static byte[] Bytes(IEnumerable<string> Lines) => Encoding.UTF8.GetBytes(string.Concat(Lines.Select(L => L + "\n")));

        internal static string Digest(IEnumerable<string> Lines) => System.Convert.ToHexString(SHA256.HashData(Bytes(Lines))).ToLowerInvariant();

        // null when the two are equal, line by line and byte by byte; else the first line that differs, with its section
        internal static string? FirstDifference(IReadOnlyList<string> Expected, IReadOnlyList<string> Actual)
        {
            string Section = "(start)";
            for (int Index = 0; Index < Math.Max(Expected.Count, Actual.Count); Index++)
            {
                string? Left = Index < Expected.Count ? Expected[Index] : null;
                string? Right = Index < Actual.Count ? Actual[Index] : null;
                if (!string.Equals(Left, Right, StringComparison.Ordinal))
                {
                    return "line " + (Index + 1).ToString(CultureInfo.InvariantCulture) + " in section \"" + Section + "\":\n  expected: " + (Left ?? "(no line)") + "\n  actual:   " + (Right ?? "(no line)");
                }
                if (Left!.StartsWith("## ", StringComparison.Ordinal))
                {
                    Section = Left.Substring(3);
                }
            }
            return null;
        }
    }
}
