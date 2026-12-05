using System.Globalization;
using System.Net;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.RecDotOrg.api;
using CampertronLibrary.function.RecDotOrg.data;

namespace CampertronUnitTests.function.Base
{
    // TD-11: the search dates (CampertronConfig.ConvertToZeroHour) and the requested month (AvailabilityApi) were built by
    // writing a date as "M/d/yyyy 0:00:00 AM" text and parsing it back with the current culture. In en-GB, en-AU, de-DE,
    // fr-FR and es-MX "11/14/2026" is no date (FormatException) and "11/1/2026" is 11 January; the month number in the
    // request URL followed the culture's calendar (fa-IR wrote 08 for November). They are now built from numbers.
    // These tests generate every search type at fixed times in each culture and compare with en-US, with the rules of
    // business-rules §2 and with the former parse in en-US, and run real searches over months held in memory.
    // User-written searchValueDates were parsed with the current culture, including its calendar, so until v0.5.0's PR 3
    // searches with written dates were compared only in cultures with the Gregorian calendar. Since PR 3 (V050-D7, D173;
    // SearchDateText) a date written yyyy-MM-dd is the same day in every culture, so they are compared in all of them,
    // th-TH and fa-IR included, and the tests at the end are those of the written dates themselves.
    public class SearchDatesTests
    {
        // the cultures of TD-11, the invariant culture (""), and two whose default calendar is not Gregorian
        public static readonly string[] Cultures = { "en-US", "en-GB", "en-AU", "de-DE", "fr-FR", "es-MX", "ja-JP", "", "th-TH", "fa-IR" };

        // a month end, a year end and a month without a 29th, at different times of the day
        private static readonly DateTime[] Times =
        {
            new DateTime(2026, 11, 28, 15, 30, 0),
            new DateTime(2026, 12, 31, 23, 59, 30),
            new DateTime(2027, 2, 27, 0, 0, 1)
        };

        private static CultureInfo Culture(string Name) => Name == "" ? CultureInfo.InvariantCulture : new CultureInfo(Name);

        private static void RequireCultureData()
        {
            if (new CultureInfo("de-DE").DateTimeFormat.GetDayName(DayOfWeek.Friday) != "Freitag")
            {
                Assert.Ignore("culture data not available (invariant globalization)");
            }
        }

        private static T InCulture<T>(string Name, Func<T> Action)
        {
            CultureInfo Original = CultureInfo.CurrentCulture;
            TextWriter OriginalOut = Console.Out;
            TextWriter OriginalError = Console.Error;
            try
            {
                CultureInfo.CurrentCulture = Culture(Name);
                // invalid dates and the 12-month cap write warnings; they are not what these tests look at
                Console.SetOut(TextWriter.Null);
                Console.SetError(TextWriter.Null);
                return Action();
            }
            finally
            {
                Console.SetOut(OriginalOut);
                Console.SetError(OriginalError);
                CultureInfo.CurrentCulture = Original;
            }
        }

        private static CampertronConfig Search(SearchTypes By, int Value = 0, params string[] Dates) => new CampertronConfig
        {
            DisplayName = "dates",
            CampgroundID = "232445",
            TotalHumans = 2,
            SearchBy = By,
            SearchValue = Value,
            SearchValueDates = Dates.ToList(),
            ShowMonday = true, ShowTuesday = true, ShowWednesday = true, ShowThursday = true, ShowFriday = true, ShowSaturday = true, ShowSunday = true,
            ConsecutiveDays = 1
        };

        // every search type; the ones with written dates (yyyy-MM-dd) in every culture since v0.5.0's PR 3
        private static List<(string Name, Func<CampertronConfig> Make)> Searches(bool WithWrittenDates)
        {
            var All = new List<(string, Func<CampertronConfig>)>
            {
                ("DaysOut 7", () => Search(SearchTypes.DaysOut, 7)),
                ("DaysOut 0", () => Search(SearchTypes.DaysOut, 0)),
                ("MonthsOut 2", () => Search(SearchTypes.MonthsOut, 2)),
                ("MonthsOut 14 (capped)", () => Search(SearchTypes.MonthsOut, 14)),
                ("SpecificDates, none", () => Search(SearchTypes.SpecificDates))
            };
            if (WithWrittenDates)
            {
                All.Add(("Until", () => Search(SearchTypes.Until, 0, "2027-03-03")));
                All.Add(("Until, past", () => Search(SearchTypes.Until, 0, "2026-11-01")));
                All.Add(("StartEndDate", () => Search(SearchTypes.StartEndDate, 0, "2026-12-30", "2027-01-02")));
                All.Add(("SpecificDates", () => Search(SearchTypes.SpecificDates, 0, "2027-01-01", "not a date", "2026-12-24")));
            }
            return All;
        }

        private static (List<DateTime> Dates, double? Months) Generate(Func<CampertronConfig> Make, string CultureName, DateTime Now) =>
            InCulture(CultureName, () =>
            {
                CampertronConfig Config = Make();
                Config.GenerateSearchData(Now);
                return (Config.GetSearchDates().ToList(), Config.GetMonthsToCheck());
            });

        [TestCaseSource(nameof(Cultures))]
        public void SearchDates_AreTheSameAsInEnUs(string CultureName)
        {
            RequireCultureData();
            foreach (DateTime Now in Times)
            {
                foreach (var (Name, Make) in Searches(true))
                {
                    var Expected = Generate(Make, "en-US", Now);
                    var Actual = Generate(Make, CultureName, Now);
                    Assert.That(Actual.Dates, Is.EqualTo(Expected.Dates), $"{Name} at {Now:yyyy-MM-dd HH:mm:ss}");
                    Assert.That(Actual.Months, Is.EqualTo(Expected.Months), $"{Name} at {Now:yyyy-MM-dd HH:mm:ss}: months to check");
                    Assert.That(Actual.Dates, Is.Not.Empty, $"{Name}: at least one date");
                }
            }
        }

        // business-rules §2 at 2026-11-28 15:30, and every computed date equal to what the former parse gave in en-US
        [Test]
        public void SearchDates_FollowTheRules_AsBefore()
        {
            DateTime Now = Times[0];
            DateTime Today = new DateTime(2026, 11, 28);
            List<DateTime> Days(DateTime From, DateTime To) => Enumerable.Range(0, (To - From).Days + 1).Select(i => From.AddDays(i)).ToList();
            var Expected = new Dictionary<string, (List<DateTime> Dates, double Months)>
            {
                ["DaysOut 7"] = (Days(Today, new DateTime(2026, 12, 5)), 1),
                ["DaysOut 0"] = (new List<DateTime> { Today }, 0),
                ["MonthsOut 2"] = (Days(Today, new DateTime(2027, 1, 28)), 2),
                ["MonthsOut 14 (capped)"] = (Days(Today, new DateTime(2028, 1, 28)), 12),
                ["SpecificDates, none"] = (new List<DateTime> { Today }, 0),
                ["Until"] = (Days(Today, new DateTime(2027, 3, 3)), 4),
                ["Until, past"] = (new List<DateTime> { Today }, 0),
                ["StartEndDate"] = (Days(new DateTime(2026, 12, 30), new DateTime(2027, 1, 2)), 2),
                ["SpecificDates"] = (new List<DateTime> { new DateTime(2026, 12, 24), new DateTime(2027, 1, 1) }, 2)
            };
            CultureInfo English = new CultureInfo("en-US");
            foreach (var (Name, Make) in Searches(true))
            {
                var Actual = Generate(Make, "en-US", Now);
                Assert.That(Actual.Dates, Is.EqualTo(Expected[Name].Dates), Name);
                Assert.That(Actual.Months, Is.EqualTo(Expected[Name].Months), Name + ": months to check");
                foreach (DateTime Date in Actual.Dates)
                {
                    // the former ConvertToZeroHour, which gave these values in en-US
                    DateTime Former = System.Convert.ToDateTime($"{Date.Month}/{Date.Day}/{Date.Year} 0:00:00 AM", English);
                    Assert.That(Date, Is.EqualTo(Former), Name);
                    Assert.That(Date.Kind, Is.EqualTo(Former.Kind), Name + ": DateTimeKind");
                    Assert.That(Date.TimeOfDay, Is.EqualTo(TimeSpan.Zero), Name + ": midnight");
                }
            }
        }

        // ---- TD-46: the Email loop regenerates the dates before every check after the first ----

        private static (List<DateTime> Dates, double? Months) Current(CampertronConfig Config) => (Config.GetSearchDates().ToList(), Config.GetMonthsToCheck());

        private static (string Out, string Error) Captured(Action Action)
        {
            TextWriter OriginalOut = Console.Out;
            TextWriter OriginalError = Console.Error;
            StringWriter Out = new StringWriter();
            StringWriter Error = new StringWriter();
            try
            {
                Console.SetOut(Out);
                Console.SetError(Error);
                Action();
            }
            finally
            {
                Console.SetOut(OriginalOut);
                Console.SetError(OriginalError);
            }
            return (Out.ToString(), Error.ToString());
        }

        [Test]
        public void Regeneration_RollsRelativeWindowsWithTheTime_AndKeepsWrittenDates()
        {
            DateTime Start = Times[0];
            foreach (var (Name, Make) in Searches(true))
            {
                foreach (int Days in new[] { 1, 10, 45, 90 })
                {
                    DateTime Later = Start.AddDays(Days).AddHours(3);
                    CampertronConfig Running = Make();
                    CampertronConfig Fresh = Make();
                    InCulture("en-US", () =>
                    {
                        Running.GenerateSearchData(Start);
                        Running.RegenerateSearchData(Later);
                        // a search loaded at the later time has exactly these dates: relative windows roll forward,
                        // written dates (StartEndDate, SpecificDates) mean what they meant
                        Fresh.GenerateSearchData(Later);
                        return true;
                    });
                    Assert.That(Current(Running).Dates, Is.EqualTo(Current(Fresh).Dates), $"{Name}, {Days} days later");
                    Assert.That(Current(Running).Months, Is.EqualTo(Current(Fresh).Months), $"{Name}, {Days} days later: months to check");
                }
            }
            // spelled out for the two relative windows of the examples
            CampertronConfig DaysOut = Search(SearchTypes.DaysOut, 7);
            CampertronConfig MonthsOut = Search(SearchTypes.MonthsOut, 2);
            InCulture("en-US", () =>
            {
                DaysOut.GenerateSearchData(Start);
                MonthsOut.GenerateSearchData(Start);
                DaysOut.RegenerateSearchData(new DateTime(2026, 12, 9, 6, 0, 0));
                MonthsOut.RegenerateSearchData(new DateTime(2026, 12, 9, 6, 0, 0));
                return true;
            });
            Assert.That(DaysOut.GetSearchDates().First(), Is.EqualTo(new DateTime(2026, 12, 9)));
            Assert.That(DaysOut.GetSearchDates().Last(), Is.EqualTo(new DateTime(2026, 12, 16)));
            Assert.That(MonthsOut.GetSearchDates().First(), Is.EqualTo(new DateTime(2026, 12, 9)));
            Assert.That(MonthsOut.GetSearchDates().Last(), Is.EqualTo(new DateTime(2027, 2, 9)));
            Assert.That(MonthsOut.GetMonthsToCheck(), Is.EqualTo(2));
        }

        [Test]
        public void Regeneration_RepeatsNoWarning()
        {
            CampertronConfig Capped = Search(SearchTypes.MonthsOut, 14);
            CampertronConfig Invalid = Search(SearchTypes.SpecificDates, 0, "2027-01-01", "not a date");
            var Loaded = Captured(() =>
            {
                Capped.GenerateSearchData(Times[0]);
                Invalid.GenerateSearchData(Times[0]);
            });
            Assert.That(Loaded.Error, Does.Contain("results are limited to 12 months out."), "the cap is reported when the search is loaded");
            Assert.That(Loaded.Error, Does.Contain("\"not a date\" in searchValueDates is not a date and is ignored."), "so is an invalid date");

            var Regenerated = Captured(() =>
            {
                for (int Check = 1; Check <= 5; Check++)
                {
                    Capped.RegenerateSearchData(Times[0].AddMinutes(Check));
                    Invalid.RegenerateSearchData(Times[0].AddMinutes(Check));
                    Load.RegenerateSearchDates(new[] { Capped, Invalid }, Times[0].AddDays(Check));
                }
            });
            Assert.That(Regenerated.Out, Is.Empty);
            Assert.That(Regenerated.Error, Is.Empty);
            Assert.That(Capped.GetMonthsToCheck(), Is.EqualTo(12), "still capped");
            Assert.That(Invalid.GetSearchDates(), Is.EqualTo(new[] { new DateTime(2027, 1, 1) }), "the invalid date is still ignored");
        }

        [Test]
        public void EmailLoopRegeneration_UsesTheLoadedSearches_WithoutReadingTheFiles()
        {
            string Folder = Path.Join(Path.GetTempPath(), "CampertronRegenerateTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Folder);
            List<CampertronConfig> Loaded;
            try
            {
                File.WriteAllText(Path.Join(Folder, "Rolling.yaml"), "displayName: Rolling\nautoRun: true\ncampgroundID: '232445'\ntotalHumans: 2\nsearchBy: DaysOut\nsearchValue: 3\nshowSaturday: true\nconsecutiveDays: 1\n");
                File.WriteAllText(Path.Join(Folder, "Fixed.yaml"), "displayName: Fixed\nautoRun: true\ncampgroundID: '232490'\ntotalHumans: 4\nsearchBy: SpecificDates\nsearchValueDates:\n- 2027-07-04\nconsecutiveDays: 2\n");
                Loaded = Yaml.CampertronConfigGetConfigs(Folder);
            }
            finally
            {
                // the files and their folder are gone before the next check
                Directory.Delete(Folder, true);
            }
            Assert.That(Loaded.Select(p => p.DisplayName), Is.EquivalentTo(new[] { "Rolling", "Fixed" }));
            DateTime Later = DateTime.Now.AddDays(5);
            var Written = Captured(() => Load.RegenerateSearchDates(Loaded, Later));

            Assert.That(Written.Out + Written.Error, Is.Empty);
            Assert.That(Directory.Exists(Folder), Is.False, "nothing was read or written in the settings folder");
            CampertronConfig Rolling = Loaded.Single(p => p.DisplayName == "Rolling");
            CampertronConfig Fixed = Loaded.Single(p => p.DisplayName == "Fixed");
            Assert.That(Rolling.GetSearchDates(), Is.EqualTo(Enumerable.Range(0, 4).Select(i => Later.Date.AddDays(i))));
            Assert.That(Fixed.GetSearchDates(), Is.EqualTo(new[] { new DateTime(2027, 7, 4) }));
            // everything else is as loaded
            Assert.That((Rolling.CampgroundID, Rolling.TotalHumans, Rolling.ShowSaturday, Rolling.ShowSunday, Rolling.ConsecutiveDays), Is.EqualTo(("232445", (int?)2, true, false, 1)));
            Assert.That((Fixed.CampgroundID, Fixed.TotalHumans, Fixed.SearchBy, Fixed.ConsecutiveDays), Is.EqualTo(("232490", (int?)4, SearchTypes.SpecificDates, 2)));
        }

        [TestCaseSource(nameof(Cultures))]
        public void RequestedMonth_IsTheFirstOfTheMonth_WithTheSameUrl(string CultureName)
        {
            RequireCultureData();
            InCulture(CultureName, () =>
            {
                for (DateTime Day = new DateTime(2026, 1, 1); Day < new DateTime(2028, 1, 1); Day = Day.AddDays(1))
                {
                    DateTime First = AvailabilityApi.MonthStart(Day.AddHours(13));
                    Assert.That(First, Is.EqualTo(new DateTime(Day.Year, Day.Month, 1)), $"{Day:yyyy-MM-dd}");
                    // the former expression in en-US
                    Assert.That(First, Is.EqualTo(System.Convert.ToDateTime($"{Day.Month}/1/{Day.Year} 0:00:00 AM", new CultureInfo("en-US"))));
                }
                Assert.That(AvailabilityApi.MonthUrl("232445", new DateTime(2026, 11, 1)),
                    Is.EqualTo("https://www.recreation.gov/api/camps/availability/campground/232445/month?start_date=2026-11-01T00%3A00%3A00.000Z"));
                Assert.That(AvailabilityApi.MonthUrl("232490", new DateTime(2027, 2, 1)),
                    Is.EqualTo("https://www.recreation.gov/api/camps/availability/campground/232490/month?start_date=2027-02-01T00%3A00%3A00.000Z"));
                return true;
            });
        }

        // ---- real searches over months held in memory (as SharedMonthSearchTests; no request leaves the process) ----

        private const string CampgroundId = "232445";
        private string FixtureRoot = string.Empty;
        private string CachePath => Path.Join(FixtureRoot, "cache");
        private List<string> SiteIds = new();
        private DateTime Target;

        [OneTimeSetUp]
        public void FixtureSetup()
        {
            CultureInfo Original = CultureInfo.CurrentCulture;
            TextWriter OriginalOut = Console.Out;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("en-US");
                Console.SetOut(TextWriter.Null);
                CampertronInternalConfig Installed = Load.GetConfig();
                FixtureRoot = Path.Join(Path.GetTempPath(), "CampertronSearchDatesTests-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(CachePath);
                Cache.PreCheckCache(CampgroundId, CachePath, Installed.ConfigPath!);
                DateTime Ahead = DateTime.Now.AddMonths(2);
                Target = new DateTime(Ahead.Year, Ahead.Month, 1);
                var Header = new List<ConsoleConfig.ConsoleConfigValue>();
                SiteIds = Cache.CheckCache(Search(SearchTypes.DaysOut, 1), ref Header, Config(OutputType.UnitTest)).Select(p => p.CampsiteID!).Distinct().Take(3).ToList();
                Assert.That(SiteIds, Has.Count.EqualTo(3), "the bundled campground has at least three campsites");
            }
            finally
            {
                Console.SetOut(OriginalOut);
                CultureInfo.CurrentCulture = Original;
            }
        }

        [OneTimeTearDown]
        public void FixtureTearDown()
        {
            if (Directory.Exists(FixtureRoot))
            {
                Directory.Delete(FixtureRoot, true);
            }
        }

        private CampertronInternalConfig Config(OutputType Output) => new CampertronInternalConfig
        {
            GeneralConfig = new GeneralConfig { OutputTo = Output },
            CachePath = CachePath,
            ConfigPath = FixtureRoot
        };

        // site 0: days 3, 4, 5 and 10 of the target month; site 1: days 3, 20 and 21; site 2: none
        private static readonly int[][] TargetDays = { new[] { 3, 4, 5, 10 }, new[] { 3, 20, 21 }, Array.Empty<int>() };

        private AvailabilityEntries Month(DateTime First, bool WithAvailability)
        {
            int DaysInMonth = DateTime.DaysInMonth(First.Year, First.Month);
            return new AvailabilityEntries
            {
                campsites = SiteIds.Select((Id, i) => new CampsitesDataEntry
                {
                    campsite_id = Id,
                    min_num_people = 1,
                    max_num_people = 6,
                    availabilities = Enumerable.Range(1, DaysInMonth).Select(Day => new availabilities { availability = WithAvailability && TargetDays[i].Contains(Day) ? "Available" : "Reserved" }).ToList()
                }).ToList()
            };
        }

        // every month of this year and the next is held in memory (only the target month has availability) and its URL,
        // written here with the invariant culture, already claimed: a wrong month reads an empty month instead of
        // calling recreation.gov
        private RunningData Run()
        {
            RunningData RunData = new RunningData
            {
                AllConsoleConfigItems = new(), SiteData = new(), Urls = new(), UniqueCampgroundIds = new(), CampertronConfigFiles = new(), FilteredAvailableData = new()
            };
            for (DateTime First = new DateTime(Target.Year - 1, 1, 1); First.Year <= Target.Year + 1; First = First.AddMonths(1))
            {
                string Url = $"https://www.recreation.gov/api/camps/availability/campground/{CampgroundId}/month?start_date={First.ToString("yyyy-MM", CultureInfo.InvariantCulture)}-01T00%3A00%3A00.000Z";
                RunData.SiteData.TryAdd(Url, Month(First, First == Target));
                RunData.Urls.TryAdd(Url, false);
            }
            return RunData;
        }

        private List<string> Hits(CampertronConfig ThisSearch, string CultureName)
        {
            IWebProxy OriginalProxy = HttpClient.DefaultProxy;
            try
            {
                // belt and braces: if a month were ever requested that the test does not hold, it must not reach the network
                HttpClient.DefaultProxy = new WebProxy("http://127.0.0.1:9");
                return InCulture(CultureName, () =>
                {
                    ThisSearch.GenerateSearchData();
                    RunningData RunData = Run();
                    Task<List<ConsoleConfig.ConsoleConfigValue>> Searching = Task.Run(() =>
                    {
                        CultureInfo.CurrentCulture = Culture(CultureName);
                        return AvailabilityApi.GetAvailabilitiesByCampground(ThisSearch, ref RunData, Config(OutputType.UnitTest));
                    });
                    Assert.That(Searching.Wait(TimeSpan.FromSeconds(60)), Is.True, "the search asked for a month the test does not hold");
                    Assert.That(RunData.Urls.Keys, Is.SubsetOf(RunData.SiteData.Keys), "only months the test holds were requested");
                    return Searching.Result.Where(p => p.Kind == ConsoleConfig.OutputKind.Availability)
                        .Select(p => p.Metadata!.CampsiteID + " " + p.Metadata.Date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).OrderBy(p => p, StringComparer.Ordinal).ToList();
                });
            }
            finally
            {
                HttpClient.DefaultProxy = OriginalProxy;
            }
        }

        [TestCaseSource(nameof(Cultures))]
        public void Search_FindsTheSameAvailabilityAsInEnUs(string CultureName)
        {
            RequireCultureData();
            DateTime Last = Target.AddMonths(1).AddDays(-1);
            var Expected = TargetDays.SelectMany((Days, i) => Days.Select(Day => $"{SiteIds[i]} {Target.AddDays(Day - 1):yyyy-MM-dd}")).OrderBy(p => p, StringComparer.Ordinal).ToList();
            var Searches = new List<(string, Func<CampertronConfig>)> { ("DaysOut 120", () => Search(SearchTypes.DaysOut, 120)) };
            //written dates in every culture (v0.5.0's PR 3): th-TH and fa-IR read these as days of their own calendars before,
            //and found nothing
            string Iso(DateTime Day) => Day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            Searches.Add(("StartEndDate", () => Search(SearchTypes.StartEndDate, 0, Iso(Target), Iso(Last))));
            Searches.Add(("Until", () => Search(SearchTypes.Until, 0, Iso(Last))));
            Searches.Add(("SpecificDates", () => Search(SearchTypes.SpecificDates, 0, Enumerable.Range(0, (Last - Target).Days + 1).Select(i => Iso(Target.AddDays(i))).ToArray())));
            foreach (var (Name, Make) in Searches)
            {
                Assert.That(Hits(Make(), "en-US"), Is.EqualTo(Expected), Name + " in en-US");
                Assert.That(Hits(Make(), CultureName), Is.EqualTo(Expected), Name);
            }
        }

        // ---- v0.5.0's PR 3 (V050-D7): the written dates themselves ----

        private static List<DateTime> Days(DateTime From, DateTime To) => Enumerable.Range(0, (To - From).Days + 1).Select(i => From.AddDays(i)).ToList();

        // a date with a time of day is its day: before PR 3 a SpecificDates entry kept its time and matched no night, and
        // the two ends of a StartEndDate range kept theirs
        [TestCaseSource(nameof(Cultures))]
        public void WrittenDates_AreDaysWithoutATimeOfDay_InEveryCulture(string CultureName)
        {
            RequireCultureData();
            DateTime Now = Times[0];
            var Specific = Generate(() => Search(SearchTypes.SpecificDates, 0, "2027-01-01T14:30:00", "2026-12-24 23:59", "2027-01-03"), CultureName, Now);
            Assert.That(Specific.Dates, Is.EqualTo(new[] { new DateTime(2026, 12, 24), new DateTime(2027, 1, 1), new DateTime(2027, 1, 3) }));
            var Range = Generate(() => Search(SearchTypes.StartEndDate, 0, "2026-12-30 18:00", "2027-01-02T06:00:00"), CultureName, Now);
            Assert.That(Range.Dates, Is.EqualTo(Days(new DateTime(2026, 12, 30), new DateTime(2027, 1, 2))));
            var Until = Generate(() => Search(SearchTypes.Until, 0, "2027-03-03 23:00"), CultureName, Now);
            Assert.That(Until.Dates, Is.EqualTo(Generate(() => Search(SearchTypes.Until, 0, "2027-03-03"), CultureName, Now).Dates));
            foreach (DateTime Date in Specific.Dates.Concat(Range.Dates).Concat(Until.Dates))
            {
                Assert.That((Date.TimeOfDay, Date.Kind), Is.EqualTo((TimeSpan.Zero, DateTimeKind.Unspecified)));
            }
        }

        // the two ends are compared as days: the same day at two times is the same date (an error, as two equal dates
        // always were)
        [TestCaseSource(nameof(Cultures))]
        public void StartAndEndOnTheSameDay_AreTheSameDate_WhateverTimeTheyHave(string CultureName)
        {
            RequireCultureData();
            ArgumentException? Error = InCulture(CultureName, () => Assert.Throws<ArgumentException>(() =>
                Search(SearchTypes.StartEndDate, 0, "2027-01-02 08:00", "2027-01-02 20:00").GenerateSearchData(Times[0])));
            Assert.That(Error!.Message, Is.EqualTo("search \"dates\": Start date and End date cannot be the same."));
        }

        // unsorted and repeated dates are handled as before: sorted, none removed
        [TestCaseSource(nameof(Cultures))]
        public void UnsortedAndRepeatedSpecificDates_AreSorted_AndNoneIsRemoved_AsBefore(string CultureName)
        {
            RequireCultureData();
            var Actual = Generate(() => Search(SearchTypes.SpecificDates, 0, "2027-01-05", "2026-12-24", "2027-01-05", "2027-01-01"), CultureName, Times[0]);
            Assert.That(Actual.Dates, Is.EqualTo(new[] { new DateTime(2026, 12, 24), new DateTime(2027, 1, 1), new DateTime(2027, 1, 5), new DateTime(2027, 1, 5) }));
            Assert.That(Actual.Months, Is.EqualTo(2));
        }

        // a date that does not exist is no date in every culture: a SpecificDates entry is ignored with its warning, and
        // a range or an Until with one is an unusable search. th-TH read 2027-02-29 as 29 February 1484 before
        [TestCaseSource(nameof(Cultures))]
        public void AnIsoDateThatDoesNotExist_IsIgnoredOrRefused_InEveryCulture(string CultureName)
        {
            RequireCultureData();
            DateTime Now = Times[0];
            List<string> Warnings = new List<string>();
            List<DateTime> Kept = WithCulture(CultureName, () =>
            {
                CampertronConfig Config = Search(SearchTypes.SpecificDates, 0, "2027-02-29", "2027-03-01", "2027-02-30");
                Config.GenerateSearchData(Now, Warnings.Add);
                return Config.GetSearchDates().ToList();
            });
            Assert.That(Kept, Is.EqualTo(new[] { new DateTime(2027, 3, 1) }));
            Assert.That(Warnings, Is.EqualTo(new[]
            {
                "search \"dates\": \"2027-02-29\" in searchValueDates is not a date and is ignored.",
                "search \"dates\": \"2027-02-30\" in searchValueDates is not a date and is ignored."
            }));
            foreach (CampertronConfig Unusable in new[] { Search(SearchTypes.StartEndDate, 0, "2027-02-27", "2027-02-30"), Search(SearchTypes.StartEndDate, 0, "2027-02-29", "2027-03-02"),
                Search(SearchTypes.Until, 0, "2027-02-29") })
            {
                Assert.That(WithCulture(CultureName, () => Assert.Throws<FormatException>(() => Unusable.GenerateSearchData(Now, (Action<string>?)null))), Is.Not.Null, Unusable.SearchBy.ToString());
            }
        }

        // the leap day is a date in every culture (th-TH refused 2028-02-29 before: 2028 of the Buddhist era is no leap year)
        [TestCaseSource(nameof(Cultures))]
        public void TheLeapDay_IsADate_InEveryCulture(string CultureName)
        {
            RequireCultureData();
            var Actual = Generate(() => Search(SearchTypes.StartEndDate, 0, "2028-02-28", "2028-03-01"), CultureName, new DateTime(2028, 2, 1, 9, 0, 0));
            Assert.That(Actual.Dates, Is.EqualTo(new[] { new DateTime(2028, 2, 28), new DateTime(2028, 2, 29), new DateTime(2028, 3, 1) }));
        }

        // a written date never moves the clock's part of a search: Until still starts today, and a past Until is today
        [TestCaseSource(nameof(Cultures))]
        public void Until_StillStartsAtTheClocksDay_InEveryCulture(string CultureName)
        {
            RequireCultureData();
            foreach (DateTime Now in Times)
            {
                DateTime Today = new DateTime(Now.Year, Now.Month, Now.Day);
                Assert.That(Generate(() => Search(SearchTypes.Until, 0, "2027-03-03"), CultureName, Now).Dates, Is.EqualTo(Days(Today, new DateTime(2027, 3, 3))), Now.ToString("s"));
                Assert.That(Generate(() => Search(SearchTypes.Until, 0, "2026-11-01"), CultureName, Now).Dates, Is.EqualTo(new[] { Today }), Now.ToString("s"));
            }
        }

        // the culture without the console's redirection of InCulture (for a test that collects the warnings itself)
        private static T WithCulture<T>(string Name, Func<T> Action)
        {
            CultureInfo Original = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = Culture(Name);
                return Action();
            }
            finally
            {
                CultureInfo.CurrentCulture = Original;
            }
        }

        // a real search: a SpecificDates entry written with a time of day finds its night (it found nothing before), and a
        // date that is not written yyyy-MM-dd but year first finds it in every culture
        [TestCaseSource(nameof(Cultures))]
        public void Search_FindsTheNightOfADateWrittenWithATime_OrYearFirst_InEveryCulture(string CultureName)
        {
            RequireCultureData();
            DateTime Third = Target.AddDays(2);
            string Iso = Third.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var Expected = new[] { 0, 1 }.Select(i => $"{SiteIds[i]} {Iso}").OrderBy(p => p, StringComparer.Ordinal).ToList();
            foreach (string Written in new[] { Iso, Iso + "T15:00:00", Iso + " 23:59", Third.Year + "-" + Third.Month + "-" + Third.Day, Iso + "Z" })
            {
                Assert.That(Hits(Search(SearchTypes.SpecificDates, 0, Written), CultureName), Is.EqualTo(Expected), "[" + Written + "]");
            }
        }
    }
}
