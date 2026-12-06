using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.RecDotOrg.api;
using CampertronLibrary.function.RecDotOrg.data;

namespace CampertronUnitTests.function.RecDotOrg.search
{
    // v0.5.0's PR 4 (SA-10, SA-11): synthetic campgrounds of a size that shows what the search's local work costs, and the
    // counting of what a search reads from the cache. Everything is invented: a campground of 200 campsites and one of
    // 360 (the largest number of campsites the audit found for one campground in the bundled data), each campsite with
    // its equipment and 25 attributes, written as a search's cache into a folder of the test's own; months built in
    // memory. Nothing here is a recreation.gov answer, no database is opened and nothing is requested.
    internal sealed record ScaleCampground(string Id, string Name, int Sites, int FirstSiteId)
    {
        public override string ToString() => Sites.ToString(CultureInfo.InvariantCulture);
    }

    internal static class SearchScale
    {
        internal static readonly ScaleCampground Two = new("770200", "SCALE CAMPGROUND", 200, 7_100_000);
        internal static readonly ScaleCampground Three = new("770360", "LARGE SCALE CAMPGROUND", 360, 7_200_000);
        // a campground small enough to say each campsite's part in a test
        internal static readonly ScaleCampground Small = new("770006", "SMALL SCALE CAMPGROUND", 6, 7_300_000);
        // the clock of every scale search, and the month that is searched: all of it lies ahead of the clock
        internal static readonly DateTime Clock = new DateTime(2027, 6, 10, 8, 0, 0);
        internal static readonly DateTime July = new DateTime(2027, 7, 1);
        internal const int AttributesPerSite = 25;

        private static readonly string[] Types = { "STANDARD NONELECTRIC", "STANDARD ELECTRIC", "TENT ONLY NONELECTRIC", "RV NONELECTRIC" };
        private static readonly string[][] EquipmentSets =
        {
            new[] { "Tent" },
            new[] { "Tent", "RV", "Trailer" },
            new[] { "RV", "Trailer", "Fifth Wheel", "Pickup Camper" },
            new[] { "Tent", "Small Tent", "Vehicle", "Caravan/Camper Van" }
        };

        internal static string SiteId(ScaleCampground Campground, int Index) => (Campground.FirstSiteId + Index).ToString(CultureInfo.InvariantCulture);
        internal static string SiteName(int Index) => "S" + (Index + 1).ToString("000", CultureInfo.InvariantCulture);
        internal static string[] Equipment(int Index) => EquipmentSets[Index % EquipmentSets.Length];
        internal static bool PermitsTent(int Index) => Equipment(Index).Contains("Tent");
        // most campsites take up to eight people; every fifth one up to four
        internal static int MaxPeople(int Index) => Index % 5 == 4 ? 4 : 8;

        internal static List<AttributeValuePair> Attributes(int Index)
        {
            var Pairs = new List<AttributeValuePair>();
            for (int Number = 0; Number < AttributesPerSite; Number++)
            {
                Pairs.Add(Number switch
                {
                    6 => new AttributeValuePair { AttributeName = "Checkin Time", AttributeValue = Index % 2 == 0 ? "2:00 PM" : "3:00 PM" },
                    11 => new AttributeValuePair { AttributeName = "Checkout Time", AttributeValue = "12:00 PM" },
                    17 => new AttributeValuePair { AttributeName = "Pets Allowed", AttributeValue = Index % 3 == 0 ? "No" : "Yes" },
                    _ => new AttributeValuePair
                    {
                        AttributeName = "Attribute " + Number.ToString("00", CultureInfo.InvariantCulture),
                        AttributeValue = "Value " + (Index % 7).ToString(CultureInfo.InvariantCulture) + "-" + Number.ToString("00", CultureInfo.InvariantCulture)
                    }
                });
            }
            return Pairs;
        }

        // the campground's cache as a search builds it: its two files, each campsite's two files, the marker last
        internal static void WriteCache(string CachePath, ScaleCampground Campground)
        {
            Directory.CreateDirectory(CachePath);
            File.WriteAllText(Path.Join(CachePath, Campground.Id + "-CampInfo.json"), JsonSerializer.Serialize(new ReturnParkCampground { ParkName = "Scale National Park", CampsiteName = Campground.Name }));
            File.WriteAllText(Path.Join(CachePath, Campground.Id + "-Campsites.json"), JsonSerializer.Serialize(Enumerable.Range(0, Campground.Sites).Select(Index => new CampsitesRecdata
            {
                CampsiteID = SiteId(Campground, Index), FacilityID = Campground.Id, CampsiteName = SiteName(Index), CampsiteType = Types[Index % Types.Length],
                Loop = "Loop " + (char)('A' + Index % 6)
            }).ToList()));
            for (int Index = 0; Index < Campground.Sites; Index++)
            {
                File.WriteAllText(Path.Join(CachePath, SiteId(Campground, Index) + "-Equipment.json"), JsonSerializer.Serialize(Equipment(Index).ToList()));
                File.WriteAllText(Path.Join(CachePath, SiteId(Campground, Index) + "-Attributes.json"), JsonSerializer.Serialize(Attributes(Index)));
            }
            File.WriteAllText(Path.Join(CachePath, Campground.Id + "-Cached.json"), "\"2027-06-01\"");
        }

        // a month of the campground: every campsite with a status under every day, in an order that is neither the
        // cache's nor the IDs' (a fixed permutation). Twice: the campsites listed a second time, under another key, as
        // recreation.gov has listed one. Strangers: campsite IDs the campground's cache does not have, open every night
        internal static string Month(ScaleCampground Campground, DateTime Month, Func<int, DateTime, bool> Open, Func<int, bool>? Twice = null, IEnumerable<string>? Strangers = null)
        {
            int Days = DateTime.DaysInMonth(Month.Year, Month.Month);
            var Json = new StringBuilder("{\"campsites\":{");
            int Listed = 0;
            void Site(string Key, string Id, string Type, string Loop, int Most, string Name, Func<DateTime, bool> IsOpen)
            {
                Json.Append(Listed++ > 0 ? "," : string.Empty).Append(JsonSerializer.Serialize(Key)).Append(":{\"availabilities\":{");
                for (int Day = 0; Day < Days; Day++)
                {
                    DateTime Night = Month.AddDays(Day);
                    Json.Append(Day > 0 ? "," : string.Empty).Append('"').Append(Night.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append("T00:00:00Z\":\"")
                        .Append(IsOpen(Night) ? "Available" : "Reserved").Append('"');
                }
                Json.Append("},\"campsite_id\":").Append(JsonSerializer.Serialize(Id)).Append(",\"campsite_type\":\"").Append(Type).Append("\",\"loop\":\"").Append(Loop)
                    .Append("\",\"max_num_people\":").Append(Most.ToString(CultureInfo.InvariantCulture)).Append(",\"min_num_people\":1,\"site\":\"").Append(Name).Append("\"}");
            }
            for (int Position = 0; Position < Campground.Sites; Position++)
            {
                int Index = (int)((long)Position * 7919 % Campground.Sites);
                string Id = SiteId(Campground, Index);
                Site(Id, Id, Types[Index % Types.Length], "Loop " + (char)('A' + Index % 6), MaxPeople(Index), SiteName(Index), Night => Open(Index, Night));
                if (Twice != null && Twice(Index))
                {
                    Site(Id + "-again", Id, Types[Index % Types.Length], "Loop " + (char)('A' + Index % 6), MaxPeople(Index), SiteName(Index), Night => Open(Index, Night));
                }
            }
            foreach (string Stranger in Strangers ?? Array.Empty<string>())
            {
                Site(Stranger, Stranger, Types[0], "Loop Z", 8, "Z99", Night => true);
            }
            return Json.Append("},\"count\":").Append(Listed.ToString(CultureInfo.InvariantCulture)).Append('}').ToString();
        }

        internal static readonly Func<int, DateTime, bool> FullyOpen = (Index, Night) => true;
        // about one campsite-night in ten, without two nights in a row at one campsite
        internal static readonly Func<int, DateTime, bool> OneInTen = (Index, Night) => (Index * 3 + Night.Day) % 10 == 0;
        // runs of one to five nights at a campsite, every seventh night a new one, over the months' ends
        internal static readonly Func<int, DateTime, bool> Ragged = (Index, Night) => (Index + Night.DayOfYear) % 7 < Index % 5 + 1;

        // a search file of the scale tests, written as SearchEquivalence writes its own
        internal static string SearchText(string Name, ScaleCampground Campground, string Dates, int Nights = 1, bool OneCampsite = false, int Humans = 2, string Extra = "") =>
            "displayName: " + Name + "\nautoRun: true\ncampgroundID: '" + Campground.Id + "'\ntotalHumans: " + Humans.ToString(CultureInfo.InvariantCulture) + "\n" + Dates +
            "showMonday: true\nshowTuesday: true\nshowWednesday: true\nshowThursday: true\nshowFriday: true\nshowSaturday: true\nshowSunday: true\nconsecutiveDays: " +
            Nights.ToString(CultureInfo.InvariantCulture) + "\nstayAtOneCampsite: " + (OneCampsite ? "true" : "false") + "\n" + Extra;

        internal static string OneDate(DateTime Date) => "searchBy: SpecificDates\nsearchValue: 0\nsearchValueDates:\n- " + Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "\n";
        internal static string WholeJuly => Range(July, new DateTime(2027, 7, 31));
        internal static string Range(DateTime First, DateTime Last) => "searchBy: StartEndDate\nsearchValue: 0\nsearchValueDates:\n- " + First.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) +
            "\n- " + Last.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "\n";

        // a run's data with the months already in it, as the console's and the monitoring's call find them (no request)
        internal static RunningData RunWith(ScaleCampground Campground, Func<int, DateTime, bool> Open, Func<int, bool>? Twice = null, IEnumerable<string>? Strangers = null)
        {
            RunningData RunData = SearchTestBase.EmptyRun();
            RunData.Now = () => Clock;
            for (int Ahead = 0; Ahead < 3; Ahead++)
            {
                DateTime Month = new DateTime(Clock.Year, Clock.Month, 1).AddMonths(Ahead);
                bool Heavy = false;
                bool Received = false;
                string Url = AvailabilityApi.MonthUrl(Campground.Id, Month);
                RunData.SiteData[Url] = Data.DynamicDeserialize(SearchScale.Month(Campground, Month, Open, Twice, Strangers), ref Heavy, ref Received);
                RunData.Urls[Url] = true;
            }
            return RunData;
        }

        internal static CampertronConfig Load(string Text)
        {
            CampertronConfig Search = Yaml.LoadSettingsText<CampertronConfig>(Text)!;
            Search.RegenerateSearchData(Clock);
            return Search;
        }

        // one search through the console's and the monitoring's call, as it is (what it throws, it throws)
        internal static List<ConsoleConfig.ConsoleConfigValue> Search(string Text, RunningData RunData, string ConfigPath, string CachePath, OutputType Output = OutputType.HtmlFile)
        {
            var Config = new CampertronInternalConfig { GeneralConfig = new GeneralConfig { OutputTo = Output }, ConfigPath = ConfigPath, CachePath = CachePath };
            return AvailabilityApi.GetAvailabilitiesByCampground(Load(Text), ref RunData, Config);
        }

        // one search through the console's and the monitoring's call, measured: what it read from the cache, what the
        // calling thread allocated, how long it took (a supporting number, never a condition) and what it gave
        internal static ScaleMeasurement Measure(string Scenario, string Text, RunningData RunData, string ConfigPath, string CachePath, OutputType Output = OutputType.HtmlFile)
        {
            CampertronConfig Search = Load(Text);
            var Config = new CampertronInternalConfig { GeneralConfig = new GeneralConfig { OutputTo = Output }, ConfigPath = ConfigPath, CachePath = CachePath };
            int HitsBefore = RunData.FilteredAvailableData.Count;
            using var Reads = new CacheReads(CachePath);
            long Allocated = GC.GetAllocatedBytesForCurrentThread();
            Stopwatch Elapsed = Stopwatch.StartNew();
            List<ConsoleConfig.ConsoleConfigValue> Values = AvailabilityApi.GetAvailabilitiesByCampground(Search, ref RunData, Config);
            Elapsed.Stop();
            Allocated = GC.GetAllocatedBytesForCurrentThread() - Allocated;
            var Lines = new List<string> { "## values " + Values.Count.ToString(CultureInfo.InvariantCulture) };
            Lines.AddRange(Values.Select(SearchEquivalence.Line));
            Lines.Add("## handed-on");
            Lines.AddRange(RunData.FilteredAvailableData.Select(Hit => Hit.CampsiteID + "|" + Hit.HitDate.ToString("yyyy-MM-dd'T'HH:mm:ss.fffffff", CultureInfo.InvariantCulture))
                .OrderBy(Line => Line, StringComparer.Ordinal));
            var Measured = new ScaleMeasurement(Scenario, Values, RunData.FilteredAvailableData.Count - HitsBefore, Reads.Snapshot(), Allocated, Elapsed.Elapsed,
                SearchEquivalence.Bytes(Lines).Length, SearchEquivalence.Digest(Lines));
            Measured.Record();
            return Measured;
        }
    }

    // What a search read from a cache folder while this was in place: every file's path, in the order of the reads (the
    // library's observer, Cache.FileRead, which production never sets). Put back when disposed
    internal sealed class CacheReads : IDisposable
    {
        private readonly Action<string>? Before;
        private readonly ConcurrentQueue<string> Paths = new();

        internal CacheReads(string CachePath, Action<string>? OnRead = null)
        {
            Before = Cache.FileRead;
            string Folder = Path.EndsInDirectorySeparator(CachePath) ? CachePath : CachePath + Path.DirectorySeparatorChar;
            Cache.FileRead = Read =>
            {
                if (Read.StartsWith(Folder, StringComparison.Ordinal))
                {
                    Paths.Enqueue(Read);
                    OnRead?.Invoke(Read);
                }
            };
        }

        // every read, wherever the file is
        internal static CacheReads Everywhere() => new CacheReads(Path.GetPathRoot(Path.GetTempPath())!);

        public void Dispose() => Cache.FileRead = Before;

        internal ReadCounts Snapshot() => new ReadCounts(Paths.ToList());
    }

    internal sealed class ReadCounts
    {
        internal ReadCounts(List<string> Paths)
        {
            this.Paths = Paths;
        }
        internal List<string> Paths { get; }
        private int Ending(string Suffix) => Paths.Count(P => P.EndsWith(Suffix, StringComparison.Ordinal));
        internal int Equipment => Ending("-Equipment.json");
        internal int Attributes => Ending("-Attributes.json");
        // a campsite's details are its two files
        internal int Details => Equipment + Attributes;
        // the campground's own files: its name and its campsites
        internal int Campground => Ending("-CampInfo.json") + Ending("-Campsites.json");
        internal int Other => Paths.Count - Details - Campground;
        internal long Bytes => Paths.Sum(P => new FileInfo(P).Length);
        internal int MostReadsOfOneFile => Paths.Count == 0 ? 0 : Paths.GroupBy(P => P, StringComparer.Ordinal).Max(G => G.Count());
        internal List<string> DetailPaths => Paths.Where(P => P.EndsWith("-Equipment.json", StringComparison.Ordinal) || P.EndsWith("-Attributes.json", StringComparison.Ordinal)).ToList();
        private static string SiteOf(string P) => Path.GetFileName(P).Split('-')[0];
        internal List<string> SitesWithEquipment => Paths.Where(P => P.EndsWith("-Equipment.json", StringComparison.Ordinal)).Select(SiteOf).Distinct().OrderBy(S => S, StringComparer.Ordinal).ToList();
        internal List<string> SitesWithAttributes => Paths.Where(P => P.EndsWith("-Attributes.json", StringComparison.Ordinal)).Select(SiteOf).Distinct().OrderBy(S => S, StringComparer.Ordinal).ToList();
    }

    internal sealed record ScaleMeasurement(string Scenario, List<ConsoleConfig.ConsoleConfigValue> Values, int Hits, ReadCounts Reads, long AllocatedBytes, TimeSpan Elapsed, int Bytes, string Digest)
    {
        internal const string MeasurementsVariable = "CAMPERTRON_SEARCH_MEASUREMENTS";

        // With CAMPERTRON_SEARCH_MEASUREMENTS=<folder> each measured search adds a line to measurements.tsv there, before
        // anything is asserted: how a maintainer writes down what the search cost before and after a change of its work
        internal void Record()
        {
            string? Folder = Environment.GetEnvironmentVariable(MeasurementsVariable);
            if (string.IsNullOrEmpty(Folder))
            {
                return;
            }
            Directory.CreateDirectory(Folder);
            string Line = string.Join("\t", Scenario, Values.Count, Hits, Reads.Equipment, Reads.Attributes, Reads.Campground, Reads.Other, Reads.Bytes, Reads.MostReadsOfOneFile, AllocatedBytes,
                Elapsed.TotalMilliseconds.ToString("0.0", CultureInfo.InvariantCulture), Bytes, Digest);
            lock (MeasurementsVariable)
            {
                File.AppendAllText(Path.Join(Folder, "measurements.tsv"), Line + "\n");
            }
        }
    }
}
