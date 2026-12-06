using CampertronLibrary.function.Base;
using CampertronLibrary.function.RecDotOrg.data;
using CampertronLibrary.function.RecDotOrg.monitoring;
using CampertronLibrary.function.RecDotOrg.search;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using static CampertronLibrary.function.RecDotOrg.data.Load;

namespace CampertronLibrary.function.RecDotOrg.api
{
    static public class AvailabilityApi
    {
        static public void GetData(String Url, ref AvailabilityEntries source, ref RunningData RunData)
        {
            bool HeavyTraffic = false;
            bool ReceivedData = false;
            GetWebApiData(Url, ref source, ref RunData, ref HeavyTraffic, ref ReceivedData);
        }
        //after a blocked request Campertron waits BlockedWaitTime (5 minutes) and ends with exit code 1. Replaceable so
        //tests can see the wait and the exit code without waiting or ending the test run (production: Thread.Sleep and
        //Environment.Exit, unchanged)
        internal static readonly TimeSpan BlockedWaitTime = TimeSpan.FromMinutes(5);
        internal static Action<TimeSpan> BlockedWait { get; set; } = Thread.Sleep;
        internal static Action<int> ExitProcess { get; set; } = Environment.Exit;
        //the console's answer to a blocked request, given the request's description: one error, the wait and exit code 1.
        //The console's monitoring takes it as its service's Blocked (MonitoringConsole); since v0.4.0's phase 14 (D131) the
        //console's Search gives it once, after its shared run (ConsoleSearch), and GetWebApiData below only for a request of
        //no monitoring, which no production code makes any more
        internal static void ConsoleBlocked(string Request)
        {
            ConsoleUi.Error("Blocked by API for exceeding request limit, try again later (" + Request + "). Campertron waits 5 minutes and then exits.");
            BlockedWait(BlockedWaitTime);
            //exit code 1, a failure: a supervisor that restarts on failure starts Campertron again (TD-44)
            ExitProcess(1);
        }
        //The console's request loop of before the shared search, without bounds: no production code reaches it any more.
        //The console's Search requests through the shared search since v0.4.0's phase 14 (D131), and a monitoring's check
        //through the same bounded fetch since v0.5.0's PR 2 (V050-D1: MonitoringRun.GetMonth; ProcessMonth never comes here
        //for a monitoring). What is left runs a search that has neither (RunningData.Host and RunningData.Monitoring both
        //null): the tests' reference for the console's Search as it was, and their searches of months given beforehand
        static public void GetWebApiData(
            String Url,
            ref AvailabilityEntries source,
            ref RunningData RunData,
            ref bool HeavyTraffic,
            ref bool ReceivedData)
        {
            bool CompletedTransaction = false;
            int Attempt = 0;
            while (!CompletedTransaction)
            {
                try
                {
                    Attempt++;
                    string json = ConsoleDownload(Url);
                    //too many requests in short time period generate blocked error
                    if (json != null && json.ToUpper().Contains("REQUEST BLOCKED"))
                    {
                        ConsoleBlocked(DescribeRequest(Url));
                    }
                    else
                    {
                        while (ReceivedData == false)
                        {
                            source = Data.DynamicDeserialize(json, ref HeavyTraffic, ref ReceivedData);
                            if (HeavyTraffic == false)
                            {
                                RunData.SiteData.TryAdd(Url, source);
                            }
                            else
                            {
                                ConsoleUi.Warning("Heavy traffic at recreation.gov (" + DescribeRequest(Url) + "); retrying in 1 second.");
                                Thread.Sleep(1000);
                                GetWebApiData(Url, ref source, ref RunData, ref HeavyTraffic, ref ReceivedData);
                            }
                        }
                    }
                    CompletedTransaction = true;
                }
                catch (Exception ex)
                {
                    //the retry is unchanged (every 30 seconds, without limit); it is no longer silent
                    ConsoleUi.Warning("the request to recreation.gov for " + DescribeRequest(Url) + " failed (attempt " + Attempt + ": " + ConsoleUi.Reason(ex) + "); retrying in 30 seconds.");
                    Thread.Sleep(30000);
                }
            }
        }
        //that loop's download of a month's availability: a new HttpClient per request and the body read whatever the
        //status, as always. Replaceable so the tests answer without recreation.gov (TD-01). Production never replaces it
        //and, since v0.5.0's PR 2, never calls it: a monitoring's check sends its requests through its own HttpClient
        //(MonitoringService.CheckRequests, HttpSearchTransport), and the shared search has its own per-run transport
        private static readonly Func<string, string> ProductionDownload = DownloadText;
        internal static Func<string, string> ConsoleDownload { get; set; } = ProductionDownload;
        //the tests' download when one replaced ConsoleDownload, else null: a monitoring's check then answers its requests
        //from it in memory, as answers with status 200, instead of sending them (the suites' monitoring tests and their
        //network guard answer through it)
        internal static Func<string, string>? InMemoryDownload()
        {
            Func<string, string> Current = ConsoleDownload;
            return ReferenceEquals(Current, ProductionDownload) ? null : Current;
        }
        private static string DownloadText(string Url)
        {
            using (var httpClient = new HttpClient())
            {
                using (var response = httpClient.GetAsync(Url))
                {
                    var apiResponse = response.Result.Content.ReadAsStream();
                    using (StreamReader r = new StreamReader(apiResponse))
                    {
                        return r.ReadToEnd();
                    }
                }
            }
        }
        //"WATCHMAN CAMPGROUND, November 2026" (or "campground 232445, November 2026") for a monthly availability URL
        public static string DescribeRequest(string Url)
        {
            var Match = System.Text.RegularExpressions.Regex.Match(Url ?? string.Empty, @"/campground/([^/]*)/month\?start_date=(\d{4})-(\d{2})-");
            if (!Match.Success)
            {
                return Url ?? string.Empty;
            }
            string Id = Match.Groups[1].Value;
            string Month = new DateTime(int.Parse(Match.Groups[2].Value, CultureInfo.InvariantCulture), Math.Clamp(int.Parse(Match.Groups[3].Value, CultureInfo.InvariantCulture), 1, 12), 1).ToString("Y", CultureInfo.CurrentCulture);
            return (Cache.KnownCampgroundNames.TryGetValue(Id, out string? Name) && !string.IsNullOrWhiteSpace(Name) ? Name : "campground " + Id) + ", " + Month;
        }
        public static List<ConsoleConfig.ConsoleConfigValue> GetAvailabilitiesByCampground(CampertronConfig CampgroundConfig,
            ref RunningData RunData,
            CampertronInternalConfig config)
        {
            //Holds running content we are writing to the console
            List<ConsoleConfig.ConsoleConfigValue> ConsoleResultHolder = new List<ConsoleConfig.ConsoleConfigValue>();
            //this search's own hits: FilterData collects them and FilterConsecutiveDays reads and replaces only them, so
            //searches running in parallel can neither take nor lend each other hits (TD-04). Only the final hits join the
            //run's FilteredAvailableData. A ConcurrentBag, as the run-wide set was, keeps a search's output order as it was
            ConcurrentBag<AvailableData> SearchHits = new ConcurrentBag<AvailableData>();
            //the shared search's per-run host (GS1; since v0.4.0's phase 14, D131, also the console's Search's), null for a
            //monitoring's check: it only adds cancellation checkpoints, a bounded fetch and the months' bookkeeping, so the
            //search itself and its output stay the same
            SearchHost? Host = RunData.Host;
            //a search without a campgroundID is skipped: none at all, an empty one or a blank one alike (v0.5.0's PR 2,
            //V050-D2; TD-59: the manual search's rule, CampsiteSearch's Skipped), so no cache is read or built and no
            //request made for it. A campgroundID that cannot be an ID names no campground either (Cache.CantBeAnId, D162)
            if (!string.IsNullOrWhiteSpace(CampgroundConfig.CampgroundID) && !Cache.CantBeAnId(CampgroundConfig.CampgroundID))
            {
                //we cache campsite data in local json files to make faster
                //a monitoring's check (D90) builds a missing cache as the console does, its status line through its service
                MonitoringRun? Monitor = RunData.Monitoring;
                List<CampsitesRecdata> Sites = Host != null
                    ? Cache.CheckCache(CampgroundConfig, ref ConsoleResultHolder, config, null, Host.Token, false)
                    : Monitor != null
                        ? Cache.CheckCache(CampgroundConfig, ref ConsoleResultHolder, config, Monitor.Status, Monitor.Token, true)
                        : Cache.CheckCache(CampgroundConfig, ref ConsoleResultHolder, config);
                //this search's campsite details (v0.5.0's PR 4, SA-10): its own copies, from what the run read; a
                //campsite's files are read when a candidate night of it needs them, at most once for the run
                SearchCampsiteDetails Details = RunData.CampsiteDetails.ForSearch(config.CachePath);
                int totalcounter = 0;
                //api is by month so get total months of data we need to receive
                while (totalcounter <= CampgroundConfig.GetMonthsToCheck())
                {
                    Host?.ThrowIfCanceled();
                    Monitor?.ThrowIfStopped();
                    //Dates that match criteria
                    List<DateTime> HitDates = new List<DateTime>();
                    int HitCounter = 0;
                    //the run's clock (RunningData.Now): the local system clock in production, read here as before
                    DateTime Pdt = RunData.Now().AddMonths(totalcounter);
                    DateTime CheckDt = MonthStart(Pdt);
                    //verify we have any dates in this month, else skip
                    if (HasDatesDuringThisMonth(CampgroundConfig, Pdt.Month, Pdt.Year))
                    {
                        ProcessMonth(CampgroundConfig, config, Pdt, CheckDt, HitCounter, ref ConsoleResultHolder, ref RunData, ref Sites, ref HitDates, SearchHits, Details);
                    }
                    totalcounter++;
                }
            }
            //filter consecutive days: at one campsite (stayAtOneCampsite, the only rule before TD-65), or across campsites
            //(TD-65, D160: the default, also of a search file without the key). The nights asked for are the search's
            //effective ones everywhere here (v0.5.0's PR 3, V050-D6): a file without consecutiveDays, or with one below 1,
            //is a search of single nights, shown, counted and recorded as any other
            if (CampgroundConfig.EffectiveConsecutiveDays > 1)
            {
                SearchHits = CampgroundConfig.StayAtOneCampsite
                    ? FilterConsecutiveDays(CampgroundConfig, config, SearchHits, ref ConsoleResultHolder, Host, RunData.Now)
                    : FilterStaysAcrossCampsites(CampgroundConfig, config, SearchHits, ref ConsoleResultHolder, Host);
            }
            foreach (AvailableData Hit in SearchHits)
            {
                RunData.FilteredAvailableData.Add(Hit);
            }
            return ConsoleResultHolder;
        }
        private static void ProcessMonth(
            CampertronConfig CampgroundConfig,
            CampertronInternalConfig config,
            DateTime Pdt,
            DateTime CheckDt,
            int HitCounter,
            ref List<ConsoleConfig.ConsoleConfigValue> ConsoleResultHolder,
            ref RunningData RunData,
            ref List<CampsitesRecdata> Sites,
            ref List<DateTime> HitDates,
            ConcurrentBag<AvailableData> SearchHits,
            SearchCampsiteDetails Details)
        {
            SearchHost? Host = RunData.Host;
            //we only retrieve unique urls per search session, overlaping config files use the same data that's only retrieved once
            string Url = MonthUrl(CampgroundConfig.CampgroundID, CheckDt);
            //first thread to create entry receives data, remaining threads wait for data
            AvailabilityEntries source = new AvailabilityEntries();
            if (Host != null)
            {
                //an interactive search (GS1): fetched with the run's bounds, or waited for until whoever fetches it is done
                //(with data, a final failure, a block or the end of the run). A month that could not be checked adds
                //nothing to the output, so it never reads as a month without availability
                AvailabilityEntries? Month = Host.GetMonth(Url, CampgroundConfig, CheckDt, RunData);
                if (Month == null)
                {
                    return;
                }
                source = Month;
            }
            else if (RunData.Monitoring != null)
            {
                //a monitoring's check (v0.5.0's PR 2, V050-D1): the same bounded fetch, its own for the check, or the wait
                //until whoever fetches the month is done. A month that could not be checked adds its note instead of a
                //month to the output (the check's warning says the same), so it never reads as a month without
                //availability, and nothing of it is found, recorded or re-armed
                AvailabilityEntries? Month = RunData.Monitoring.GetMonth(Url, CampgroundConfig, CheckDt, RunData, out string? Note);
                if (Month == null)
                {
                    if (Note != null)
                    {
                        ConsoleResultHolder.AddRange(MonthNotCheckedValues(Note));
                    }
                    return;
                }
                source = Month;
            }
            else if (RunData.Urls.TryAdd(Url, false))
            {
                GetData(Url, ref source, ref RunData);
            }
            else
            {
                //loop until thread is finished retrieving data
                bool DataReady = false;
                while (!DataReady)
                {
                    source = RunData.SiteData.Where(p => p.Key == Url).FirstOrDefault().Value;
                    if (source != null)
                    {
                        DataReady = true;
                    }
                    else
                    {
                        Thread.Sleep(500);
                    }
                }
            }
            //the month's header follows the fetch (nothing is added to the output while a month is fetched, so the
            //console's output is the same as when it came first)
            if (CampgroundConfig.EffectiveConsecutiveDays == 1)
            {
                ConsoleResultHolder.AddRange(MonthHeaderValues(Pdt));
            }
            if (source?.campsites != null)
            {
                int DaysInCurrentMonth = DateTime.DaysInMonth(CheckDt.Year, CheckDt.Month);
                //source is shared with every other search of this campground and month: read it, never write it (TD-40)
                List<CampsiteAvailableDates> SearchDates = AvailableDatesBySite(source, CheckDt, DaysInCurrentMonth);
                int counter = 0;
                while (counter < DaysInCurrentMonth)
                {
                    Host?.ThrowIfCanceled();
                    //find matches
                    DateTime Checker = CheckDt.AddDays(counter);
                    //the day's candidates carry no equipment and no attributes yet: FilterData reads a campsite's
                    //files when a candidate needs them (v0.5.0's PR 4, SA-10; before, both files were read here for
                    //every open campsite-night, and twice, the query being enumerated twice)
                    var CampsiteAvailabilityEntries = from SiteDates in SearchDates
                                                      let CampsitesTable = SiteDates.Entry
                                                      join SitesTable in Sites on CampsitesTable.campsite_id equals SitesTable.CampsiteID
                                                      where SiteDates.AvailableDates.Contains(Checker)
                                                      orderby CampsitesTable.campsite_id
                                                      select new AvailabilityData
                                                      {
                                                          CampsiteID = CampsitesTable.campsite_id,
                                                          CampsiteType = SitesTable.CampsiteType,
                                                          CampsiteName = SitesTable.CampsiteName,
                                                          CampsiteLoop = SitesTable.Loop,
                                                          CampsiteAvailableDate = Checker,
                                                          Maxppl = CampsitesTable.max_num_people,
                                                          Minppl = CampsitesTable.min_num_people
                                                      };
                    //the campsite-type lists: excludeCampsiteType drops a campsite whose type matches any of its values,
                    //includeCampsiteType keeps one whose type matches any of its values (OR since D51; before, every value)
                    if ((CampgroundConfig.ExcludeCampsiteType != null && CampgroundConfig.ExcludeCampsiteType.Count > 0) ||
                        (CampgroundConfig.IncludeCampsiteType != null && CampgroundConfig.IncludeCampsiteType.Count > 0))
                    {
                        CampsiteAvailabilityEntries = CampsiteAvailabilityEntries.Where(x => SearchFilters.KeepsCampsiteType(CampgroundConfig, x.CampsiteType));
                    }
                    //if matches: the day's candidates, enumerated once, in the query's order
                    List<AvailabilityData> Candidates = CampsiteAvailabilityEntries.ToList();
                    foreach (AvailabilityData ThisEntry in Candidates)
                    {
                        Host?.ThrowIfCanceled();
                        FilterData(CampgroundConfig, config, ThisEntry, SearchHits, ref ConsoleResultHolder, ref HitCounter, ref HitDates, RunData.Now, Details);
                    }
                    counter++;
                }
            }
            if (CampgroundConfig.EffectiveConsecutiveDays == 1)
            {
                if (HitCounter == 0)
                {
                    ConsoleResultHolder.AddRange(NoEntriesValues(Pdt));
                }
                else
                {
                    if (config.GeneralConfig.OutputTo == OutputType.Console)
                    {
                        function.Base.Calendar.GenerateCalendar(Pdt.Month, Pdt.Year, HitDates, ref ConsoleResultHolder);
                    }
                }
            }
        }
        //the first of Pdt's month, built from its numbers: parsing "M/1/yyyy" text depended on the current culture and
        //turned November into 11 January in en-GB (TD-11)
        internal static DateTime MonthStart(DateTime Pdt)
        {
            return new DateTime(Pdt.Year, Pdt.Month, 1);
        }
        //the month's availability URL, written with the invariant culture: a culture with another calendar (fa-IR)
        //writes another month number (TD-11)
        internal static string MonthUrl(string? CampgroundID, DateTime FirstOfMonth)
        {
            return $"https://www.recreation.gov/api/camps/availability/campground/{CampgroundID}/month?start_date={FirstOfMonth.Year.ToString(CultureInfo.InvariantCulture)}-{FirstOfMonth.ToString("MM", CultureInfo.InvariantCulture)}-01T00%3A00%3A00.000Z";
        }
        //the first of the month a URL of MonthUrl's asks for, built from its numbers; false for any other text (the re-arm
        //of Camp.History reads a check's months by their URLs, NotificationHistory.Rearm)
        internal static bool TryMonthOfUrl(string? Url, out DateTime FirstOfMonth)
        {
            FirstOfMonth = default;
            var Match = System.Text.RegularExpressions.Regex.Match(Url ?? string.Empty,
                @"^https://www\.recreation\.gov/api/camps/availability/campground/[^/?#]+/month\?start_date=([0-9]{4})-([0-9]{2})-01T00%3A00%3A00\.000Z$",
                System.Text.RegularExpressions.RegexOptions.CultureInvariant);
            if (!Match.Success)
            {
                return false;
            }
            int Year = int.Parse(Match.Groups[1].Value, CultureInfo.InvariantCulture);
            int Month = int.Parse(Match.Groups[2].Value, CultureInfo.InvariantCulture);
            if (Year < 1 || Month < 1 || Month > 12)
            {
                return false;
            }
            FirstOfMonth = new DateTime(Year, Month, 1);
            return true;
        }
        //each campsite of the month with its available dates, in source.campsites order (duplicates kept). The entries
        //are the shared cached objects and are only read; the date lists are new and belong to the calling search (TD-40)
        public static List<CampsiteAvailableDates> AvailableDatesBySite(AvailabilityEntries Source, DateTime CheckDt, int DaysInMonth)
        {
            List<CampsiteAvailableDates> ReturnList = new List<CampsiteAvailableDates>();
            foreach (CampsitesDataEntry Entry in Source.campsites ?? new List<CampsitesDataEntry>())
            {
                ReturnList.Add(new CampsiteAvailableDates(Entry, CampsitesDataEntry.CalculateAvailableDates(Entry.availabilities, CheckDt, DaysInMonth)));
            }
            return ReturnList;
        }
        private static void FilterData(CampertronConfig CampgroundConfig,
            CampertronInternalConfig InternalConfig,
            AvailabilityData ThisEntry,
            ConcurrentBag<AvailableData> SearchHits,
            ref List<ConsoleConfig.ConsoleConfigValue> ConsoleResultHolder,
            ref int HitCounter,
            ref List<DateTime> HitDates,
            Func<DateTime> Now,
            SearchCampsiteDetails Details)
        {
            //duplicate notification check
            var CampHistoryPath = Path.Join(InternalConfig.ConfigPath, "Camp.History");
            String NotificationPath = CampHistoryPath + '/' +
                          ThisEntry.CampsiteAvailableDate?.Year.ToString() + '/' +
                          ThisEntry.CampsiteAvailableDate?.Month.ToString() + '/' +
                          ThisEntry.CampsiteAvailableDate?.Day.ToString() + '/' +
                          ThisEntry.CampsiteID.ToString();

            //total humans is mandatory
            if (CampgroundConfig.TotalHumans >= ThisEntry.Minppl &&
                CampgroundConfig.TotalHumans <= ThisEntry.Maxppl &&
                //the run's clock, read for each candidate as before (RunningData.Now)
                ThisEntry.CampsiteAvailableDate >= Now() &&
                CampgroundConfig.GetSearchDates().Contains((DateTime)ThisEntry.CampsiteAvailableDate) &&
                //search days is mandatory
                CampgroundConfig.ShowThisDay(ThisEntry.CampsiteAvailableDate?.DayOfWeek.ToString()) &&
                //the equipment, campsite-name and attribute lists, each with OR semantics, matched by the search's
                //filterMatching (SearchFilters, D51). The campsite's equipment and attributes are read from the cache
                //here, and only for a search with a list of them (v0.5.0's PR 4, SA-10)
                SearchFilters.KeepsCampsite(CampgroundConfig, ThisEntry, Details) &&
                
                //prevents duplicate notifications: the unattended monitoring only (Load.UsesNotificationHistory). A search of
                //consecutive nights keeps its notified nights here: its stays are built from every night first, and a stay
                //is dropped only when every night of it was notified (FilterConsecutiveDays, TD-61)
                (CampgroundConfig.EffectiveConsecutiveDays > 1 || Load.UsesNotificationHistory(InternalConfig) == false || Directory.Exists(NotificationPath) == false))
            {
                //store the entry
                AvailableData ThisAvailableData = new AvailableData();
                ThisAvailableData.CampsiteID = ThisEntry?.CampsiteID;
                ThisAvailableData.HitDate = (DateTime)ThisEntry.CampsiteAvailableDate;
                ThisAvailableData.AvailablityObj = ThisEntry;
                ThisAvailableData.ConsoleData = new List<ConsoleConfig.ConsoleConfigValue>();
                //an opening the search shows carries its campsite's equipment and attributes, as every candidate did
                //before: this search's own copies, read once for the run (SearchCampsiteDetails)
                Details.Equipment(ThisEntry);
                Details.Attributes(ThisEntry);
                //get property values to show
                string? Checkin = ThisEntry.CampsiteAttributeLists.AttValuePair.Where(p => p.AttributeName == "Checkin Time").Select(p => p.AttributeValue).FirstOrDefault() ?? "";
                string? Checkout = ThisEntry.CampsiteAttributeLists.AttValuePair.Where(p => p.AttributeName == "Checkout Time").Select(p => p.AttributeValue).FirstOrDefault() ?? "";
                if (CampgroundConfig.EffectiveConsecutiveDays != 1)
                {
                    ThisAvailableData.ConsoleData.AddRange(AvailabilityValues(ThisEntry, Checkin, Checkout, true));
                }
                else
                {
                    ConsoleResultHolder.AddRange(AvailabilityValues(ThisEntry, Checkin, Checkout, false));
                    //get unique hitdates for calendar generation
                    if (HitDates.Contains((DateTime)ThisEntry.CampsiteAvailableDate) == false)
                    {
                        HitDates.Add((DateTime)ThisEntry.CampsiteAvailableDate);
                    }

                    HitCounter++;
                }
                //get unique hitdates for calendar generation
                if (HitDates.Contains((DateTime)ThisEntry.CampsiteAvailableDate) == false)
                {
                    HitDates.Add((DateTime)ThisEntry.CampsiteAvailableDate);
                }

                HitCounter++;
                SearchHits.Add(ThisAvailableData);
            }
        }
        //TD-65 (D160): the stays of ConsecutiveDays nights or more in a row whose every night has at least one of this search's
        //campsites open (stayAtOneCampsite false, the default): the camper may change campsites between nights. A stay is a
        //longest run of such nights (GetConsecutiveDays, as a campsite's run below), so every stay of exactly ConsecutiveDays
        //nights that starts on one of its first (length - ConsecutiveDays + 1) nights qualifies, and no other stay does.
        //Every campsite open on a night of a stay is kept, so the results show each night's campsites; nothing combines them
        //into itineraries, so the output is never larger than the search's own hits (one per campsite and night: a campsite
        //listed twice in a month is kept once). Output: per stay a ConsecutiveStay value, then the date part of each opening
        //(its ConsecutiveDate value carries the campsite), by night, each night's campsites by campsite ID (shorter first,
        //then ordinal). For the unattended monitoring a stay is kept whole when any of its openings has no Camp.History
        //marker and dropped when every one has (TD-61's rule, over the stay's every campsite). It reads only SearchHits, this
        //search's own hits (TD-04); a night of a month that was not checked has no hit, so it is never part of a stay and never
        //taken for a night without availability either (the search's months say which were not checked)
        private static ConcurrentBag<AvailableData> FilterStaysAcrossCampsites(
            CampertronConfig CampgroundConfig,
            CampertronInternalConfig config,
            ConcurrentBag<AvailableData> SearchHits,
            ref List<ConsoleConfig.ConsoleConfigValue> ConsoleResultHolder,
            SearchHost? Host)
        {
            List<AvailableData> Hits = StayOrder(SearchHits);
            //each night's openings once, in StayOrder: every hit is read once, whatever the number of stays
            ILookup<DateTime, AvailableData> ByNight = Hits.ToLookup(p => p.HitDate.Date);
            List<AvailableData> Kept = new List<AvailableData>();
            foreach (List<DateTime> Stay in Hits.Select(p => p.HitDate.Date).Distinct().ToList().GetConsecutiveDays(CampgroundConfig.EffectiveConsecutiveDays))
            {
                Host?.ThrowIfCanceled();
                List<AvailableData> Openings = Stay.SelectMany(Night => ByNight[Night]).ToList();
                if (Load.UsesNotificationHistory(config) && Openings.All(p => Load.HasNotificationMarker(config, p.HitDate, p.CampsiteID)))
                {
                    continue;
                }
                ConsoleResultHolder.AddRange(StayValues(Stay[0], Stay.Count));
                foreach (AvailableData Opening in Openings)
                {
                    ConsoleResultHolder.AddRange((Opening.ConsoleData ?? new List<ConsoleConfig.ConsoleConfigValue>()).Take(4));
                }
                ConsoleResultHolder.Add(CampsiteConfig.AddConsoleConfigItem(true));
                Kept.AddRange(Openings);
            }
            return new ConcurrentBag<AvailableData>(Kept);
        }
        //this search's hits by night, each night's campsites by campsite ID (shorter first, then ordinal, as the typed results
        //sort them), one per campsite and night (the first in the bag's order)
        internal static List<AvailableData> StayOrder(IEnumerable<AvailableData> Hits)
        {
            HashSet<(string, DateTime)> Seen = new HashSet<(string, DateTime)>();
            return Hits
                .OrderBy(p => p.HitDate.Date)
                .ThenBy(p => (p.CampsiteID ?? string.Empty).Length)
                .ThenBy(p => p.CampsiteID ?? string.Empty, StringComparer.Ordinal)
                .Where(p => Seen.Add((p.CampsiteID ?? string.Empty, p.HitDate.Date)))
                .ToList();
        }
        //the header of a stay across campsites (TD-65): its first night and its number of nights, tagged ConsecutiveStay
        public static List<ConsoleConfig.ConsoleConfigValue> StayValues(DateTime FirstNight, int Nights)
        {
            var Stay = CampsiteConfig.AddConsoleConfigItem($"\tStay:\t   {FirstNight.ToShortDateString()} to {FirstNight.AddDays(Nights).ToShortDateString()} ({Nights} nights)", ConsoleColor.Yellow);
            Stay.Kind = ConsoleConfig.OutputKind.ConsecutiveStay;
            Stay.Metadata = new ConsoleConfig.OutputMetadata { Date = FirstNight, Nights = Nights };
            return new List<ConsoleConfig.ConsoleConfigValue> { CampsiteConfig.AddConsoleConfigItem(true), Stay };
        }
        //the hits of this search that belong to runs of ConsecutiveDays nights on one campsite, written to the output;
        //it reads only SearchHits, this search's own hits, never another search's (TD-04). For the unattended monitoring a
        //run (a stay: the longest run of consecutive nights, GetConsecutiveDays) is kept whole when any night of it has no
        //Camp.History marker, and dropped when every night has one: a stay notified before is not notified again while it
        //stays available, and a new or longer stay, or one with a night that became available again, is (TD-61; before,
        //FilterData dropped the notified nights first, so such a stay was never notified)
        private static ConcurrentBag<AvailableData> FilterConsecutiveDays(
            CampertronConfig CampgroundConfig,
            CampertronInternalConfig config,
            ConcurrentBag<AvailableData> SearchHits,
            ref List<ConsoleConfig.ConsoleConfigValue> ConsoleResultHolder,
            SearchHost? Host,
            Func<DateTime> Now)
        {
            //hold results for this campsite
            List<AvailableData> Filtered = new List<AvailableData>();
            //initial filter
            var EntriesWithEnoughValues = SearchHits.GroupBy(p => p.CampsiteID).Where(p => p.Count() >= CampgroundConfig.EffectiveConsecutiveDays);
            foreach (var ThisCampsiteData in EntriesWithEnoughValues)
            {
                Host?.ThrowIfCanceled();
                List<DateTime> UniqueDates = new List<DateTime>();
                var ThisCampsiteDates = ThisCampsiteData.Select(p => p.HitDate).Distinct().ToList().GetConsecutiveDays(CampgroundConfig.EffectiveConsecutiveDays);
                foreach (var ThisDateGroup in ThisCampsiteDates)
                {
                    if (Load.UsesNotificationHistory(config) && ThisDateGroup.All(Night => Load.HasNotificationMarker(config, Night, ThisCampsiteData.Key)))
                    {
                        continue;
                    }
                    foreach (var ThisDate in ThisDateGroup)
                    {
                        if (UniqueDates.Contains(ThisDate) == false)
                        {
                            UniqueDates.Add(ThisDate);
                        }
                    }
                }
                //the campsite's hits by night, indexed once from the campsite's own group, which holds them in the
                //hits' order (v0.5.0's PR 4, SA-11; before, every hit of the search was enumerated again for each
                //campsite and night)
                ILookup<DateTime, AvailableData> HitsByNight = ThisCampsiteData.ToLookup(p => p.HitDate);
                foreach (var ThisDate in UniqueDates)
                {
                    Filtered.AddRange(HitsByNight[ThisDate]);
                }
            }
            ConcurrentBag<AvailableData> FinalHits = new ConcurrentBag<AvailableData>(Filtered);
            var GroupedAvailableData = FinalHits.GroupBy(p => p.CampsiteID);
            foreach (var ThisGroupedAvailableData in GroupedAvailableData)
            {
                Host?.ThrowIfCanceled();
                var First = ThisGroupedAvailableData.FirstOrDefault();
                if (First != null)
                {
                    int SkipCounter = 0;
                    foreach (var ThisConsoleItem in First.ConsoleData)
                    {
                        if (SkipCounter >= 4)
                        {
                            ConsoleResultHolder.Add(ThisConsoleItem);
                        }
                        SkipCounter++;
                    }
                    List<DateTime> HitDates = new List<DateTime>();
                    foreach (var ThisSubGroupedAvailableData in ThisGroupedAvailableData)
                    {
                        //get unique hitdates for calendar generation
                        if (HitDates.Contains(ThisSubGroupedAvailableData.HitDate) == false)
                        {
                            HitDates.Add(ThisSubGroupedAvailableData.HitDate);
                        }
                        SkipCounter = 0;
                        foreach (var ThisConsoleItem in ThisSubGroupedAvailableData.ConsoleData)
                        {
                            if (SkipCounter < 4)
                            {
                                ConsoleResultHolder.Add(ThisConsoleItem);
                                SkipCounter++;
                            }
                        }
                    }

                    ConsoleResultHolder.Add(CampsiteConfig.AddConsoleConfigItem(true));

                    int totalcounter = 0;
                    while (totalcounter <= CampgroundConfig.GetMonthsToCheck())
                    {
                        DateTime Pdt = Now().AddMonths(totalcounter);
                        if (HasDatesDuringThisMonth(HitDates, Pdt.Month, Pdt.Year))
                        {
                            if (config.GeneralConfig.OutputTo == OutputType.Console)
                            {
                                function.Base.Calendar.GenerateCalendar(Pdt.Month, Pdt.Year, HitDates, ref ConsoleResultHolder);
                            }
                        }
                        totalcounter++;
                    }
                }
            }
            return FinalHits;
        }
        //"Searching for entries during {Month}/{Year}" (consecutiveDays == 1), tagged MonthHeader for the HTML results
        public static List<ConsoleConfig.ConsoleConfigValue> MonthHeaderValues(DateTime Pdt)
        {
            var Header = CampsiteConfig.AddConsoleConfigItem($"Searching for entries during {CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(Pdt.Month)}/{Pdt.Year} 🔎", ConsoleColor.Yellow);
            Header.Kind = ConsoleConfig.OutputKind.MonthHeader;
            Header.Metadata = new ConsoleConfig.OutputMetadata { Date = new DateTime(Pdt.Year, Pdt.Month, 1) };
            return new List<ConsoleConfig.ConsoleConfigValue>
            {
                CampsiteConfig.AddConsoleConfigItem(true),
                Header,
                CampsiteConfig.AddConsoleConfigItem(true)
            };
        }
        //"No entries found on {M}/{yyyy}" (consecutiveDays == 1), tagged NoEntries for the HTML results
        public static List<ConsoleConfig.ConsoleConfigValue> NoEntriesValues(DateTime Pdt)
        {
            var Message = CampsiteConfig.AddConsoleConfigItem($"\tNo entries found on {Pdt.Month}/{Pdt.Year}", ConsoleColor.DarkRed);
            Message.Kind = ConsoleConfig.OutputKind.NoEntries;
            Message.Metadata = new ConsoleConfig.OutputMetadata { Date = new DateTime(Pdt.Year, Pdt.Month, 1) };
            return new List<ConsoleConfig.ConsoleConfigValue> { Message, CampsiteConfig.AddConsoleConfigItem(true) };
        }
        //What is said of one month that was not checked, after the search's name: the shared search's fixed message
        //(CampsiteSearch.Message, never an answer's or an exception's text), then the campground and the month as a
        //request's warning names them, the HTTP status when there was one and the requests made. The console's Search says
        //it of a run's months (ConsoleSearch.UncheckedMonths) and, since v0.5.0's PR 2, a monitoring's check of its own
        //(MonitoringRun.GetMonth)
        internal static string MonthNotCheckedText(string? CampgroundId, DateTime Month, SearchIssueCode Reason, int? StatusCode, int Attempts)
        {
            var Facts = new List<string> { DescribeRequest(MonthUrl(CampgroundId, Month)) };
            if (StatusCode != null)
            {
                Facts.Add("HTTP " + StatusCode.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            if (Attempts > 0)
            {
                Facts.Add(ConsoleUi.Count(Attempts, "request", "requests"));
            }
            return CampsiteSearch.Message(Reason) + " (" + string.Join(", ", Facts) + ")";
        }
        //a month a monitoring's check could not check (v0.5.0's PR 2): its note, an untyped line as a renderer shows any
        //note (the results page and the email as a note, never as a month), so it is never a month without entries
        internal static List<ConsoleConfig.ConsoleConfigValue> MonthNotCheckedValues(string Note)
        {
            return new List<ConsoleConfig.ConsoleConfigValue>
            {
                CampsiteConfig.AddConsoleConfigItem("\t" + Note, ConsoleColor.DarkYellow),
                CampsiteConfig.AddConsoleConfigItem(true)
            };
        }
        //the values of one hit. Single nights (Consecutive false): 10 values written in order, the first tagged
        //Availability. Consecutive: the AvailableData.ConsoleData layout FilterConsecutiveDays relies on: values 0-3
        //are the date part (written once per date; value 0 tagged ConsecutiveDate) and 4-9 the site part (written
        //once per campsite; value 5 tagged ConsecutiveSite). Every other value is tagged Detail.
        public static List<ConsoleConfig.ConsoleConfigValue> AvailabilityValues(AvailabilityData ThisEntry, string Checkin, string Checkout, bool Consecutive)
        {
            List<ConsoleConfig.ConsoleConfigValue> Values = new List<ConsoleConfig.ConsoleConfigValue>();
            Values.Add(CampsiteConfig.AddConsoleConfigItem($"\tDate:\t   {ThisEntry.CampsiteAvailableDate?.ToShortDateString()} (", true));
            Values.Add(CampsiteConfig.AddConsoleConfigItem($"{ThisEntry.CampsiteAvailableDate?.DayOfWeek}", ConsoleColor.Cyan, true));
            Values.Add(CampsiteConfig.AddConsoleConfigItem($") 📆 Checkin:{Checkin} CheckOut:{Checkout}", true));
            Values.Add(CampsiteConfig.AddConsoleConfigItem(true));
            if (Consecutive)
            {
                Values.Add(CampsiteConfig.AddConsoleConfigItem(true));
            }
            Values.Add(CampsiteConfig.AddConsoleConfigItem($"\tSite:\t   {ThisEntry.CampsiteName} ➰ {ThisEntry.CampsiteLoop} ({ThisEntry.CampsiteType})"));
            Values.Add(CampsiteConfig.AddConsoleConfigItem($"\tEquipment: {string.Join(",", ThisEntry.PermittedEquipmentList.ToArray())}"));
            Values.Add(CampsiteConfig.AddConsoleConfigItem("\tURL:\t   ", true));
            Values.Add(CampsiteConfig.AddConsoleConfigItem($"https://www.recreation.gov/camping/campsites/{ThisEntry.CampsiteID}", ConsoleColor.Blue, true));
            Values.Add(CampsiteConfig.AddConsoleConfigItem(true));
            if (!Consecutive)
            {
                Values.Add(CampsiteConfig.AddConsoleConfigItem(true));
            }

            ConsoleConfig.OutputMetadata Meta = new ConsoleConfig.OutputMetadata
            {
                Date = ThisEntry.CampsiteAvailableDate,
                CampsiteID = ThisEntry.CampsiteID,
                CampsiteName = ThisEntry.CampsiteName,
                CampsiteLoop = ThisEntry.CampsiteLoop,
                CampsiteType = ThisEntry.CampsiteType,
                Equipment = new List<string>(ThisEntry.PermittedEquipmentList ?? new List<string>()),
                Checkin = Checkin,
                Checkout = Checkout,
                MinOccupancy = ThisEntry.Minppl,
                MaxOccupancy = ThisEntry.Maxppl
            };
            foreach (ConsoleConfig.ConsoleConfigValue Value in Values)
            {
                Value.Kind = ConsoleConfig.OutputKind.Detail;
            }
            Values[0].Kind = Consecutive ? ConsoleConfig.OutputKind.ConsecutiveDate : ConsoleConfig.OutputKind.Availability;
            Values[0].Metadata = Meta;
            if (Consecutive)
            {
                Values[5].Kind = ConsoleConfig.OutputKind.ConsecutiveSite;
                Values[5].Metadata = Meta;
            }
            return Values;
        }
        //used to determine if we need to get data for this month (also by CampsiteSearch, to plan the same months)
        internal static bool HasDatesDuringThisMonth(CampertronConfig CampgroundConfig, int Month, int Year)
        {
            bool ReturnBool = false;
            foreach (DateTime ThisConfigSearchDate in CampgroundConfig.GetSearchDates())
            {
                if (ThisConfigSearchDate.Year == Year && ThisConfigSearchDate.Month == Month)
                {
                    ReturnBool = true;
                    break;
                }
            }
            return ReturnBool;
        }
        //used to determine if we need to generate a calendar for this month
        private static bool HasDatesDuringThisMonth(List<DateTime> HitDates, int Month, int Year)
        {
            bool ReturnBool = false;
            foreach (DateTime ThisConfigSearchDate in HitDates)
            {
                if (ThisConfigSearchDate.Year == Year && ThisConfigSearchDate.Month == Month)
                {
                    ReturnBool = true;
                    break;
                }
            }
            return ReturnBool;
        }
    }
}