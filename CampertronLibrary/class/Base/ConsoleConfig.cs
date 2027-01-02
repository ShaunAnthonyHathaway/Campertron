using System.Collections.Concurrent;
using static ConsoleConfig;

public class ConsoleConfig
{
    public class ConsoleConfigItem
    {
        public String? Name { get; set; }
        public List<ConsoleConfigValue>? Values { get; set; }
        // the loaded search a monitoring's check made it for: what tells two searches of one name apart between two checks
        // (v0.7.2's PR 2); null anywhere else
        internal CampertronConfig? Source { get; set; }
    }
    public class ConsoleConfigValue
    {
        public ConfigType ConfigType { get; set; }
        public String? ConfigValue { get; set; }
        public System.ConsoleColor Color { get; set; }
        // Presentation metadata: the HTML results page (ResultsHtml) and the console results (ConsoleResults) are
        // rendered from Kind and Metadata, never from the text. Text (the default) is an untyped value.
        public OutputKind Kind { get; set; }
        public OutputMetadata? Metadata { get; set; }
    }
    // What a tagged value is to ResultsHtml. Detail marks the remaining values of a tagged record
    // (separators, labels, the URL text); the record's first tagged value carries the Metadata.
    public enum OutputKind
    {
        Text,
        Detail,
        SearchHeader,
        MonthHeader,
        NoEntries,
        Availability,
        ConsecutiveSite,
        ConsecutiveDate,
        // a value of the calendar that Calendar.GenerateCalendar writes into Console streams. The console draws its
        // own calendar from the results (ConsoleResults); HtmlFile and Email streams never contain one
        Calendar,
        // a stay of consecutive nights across campsites (TD-65, D160: consecutiveDays above 1, stayAtOneCampsite false):
        // its first night (Date) and its number of nights (Nights); the ConsecutiveDate values of its nights follow it,
        // night by night, each night's campsites in campsite ID order
        ConsecutiveStay
    }
    public class OutputMetadata
    {
        // SearchHeader
        public String? SearchName { get; set; }
        public String? ParkName { get; set; }
        public String? CampgroundName { get; set; }
        public String? CampgroundID { get; set; }
        public int ConsecutiveDays { get; set; }
        // SearchHeader: the search's stayAtOneCampsite (TD-65, D160), which tells a renderer how its stays were built
        public bool StayAtOneCampsite { get; set; }
        // ConsecutiveStay: the stay's number of nights (its first night is Date)
        public int Nights { get; set; }
        // MonthHeader / NoEntries: the first day of the month. Availability / ConsecutiveDate: the available date
        public DateTime? Date { get; set; }
        // Availability / ConsecutiveSite / ConsecutiveDate
        public String? CampsiteID { get; set; }
        public String? CampsiteName { get; set; }
        public String? CampsiteLoop { get; set; }
        public String? CampsiteType { get; set; }
        public List<String>? Equipment { get; set; }
        public String? Checkin { get; set; }
        public String? Checkout { get; set; }
        // Availability / ConsecutiveSite / ConsecutiveDate: the campsite's occupancy in the month's data, for the typed
        // results of an interactive search (GS1). No renderer reads them: the console and the page are unchanged
        public int? MinOccupancy { get; set; }
        public int? MaxOccupancy { get; set; }
    }
    public enum ConfigType
    {
        WriteLine,
        Write,
        WriteLineColor,
        WriteColor,
        WriteEmptyLine
    }
}
public class RunningData
{
    public ConcurrentBag<ConsoleConfigItem> AllConsoleConfigItems { get; set; }
    public ConcurrentDictionary<string, AvailabilityEntries> SiteData { get; set; }
    public ConcurrentDictionary<string, bool> Urls { get; set; }
    public List<string> UniqueCampgroundIds { get; set; }
    public List<CampertronConfig> CampertronConfigFiles { get; set; }
    public ConcurrentBag<AvailableData> FilteredAvailableData { get; set; }
    // the per-run host of an interactive search (CampsiteSearch, GS1): cancellation, the transport, bounded retries,
    // the shared months' signals and the progress. Null for the console, whose search is unchanged
    internal CampertronLibrary.function.RecDotOrg.search.SearchHost? Host { get; set; }
    // the monitoring that runs this run's checks (MonitoringService, D90): where the searches' warnings go, what a blocked
    // request does and the token that ends the searching. Null for the console's Search and for an interactive search
    internal CampertronLibrary.function.RecDotOrg.monitoring.MonitoringRun? Monitoring { get; set; }
    // the clock this run's searches read (v0.5.0's PR 1, D171): for each month a search asks for, for each candidate night
    // (is it still ahead) and for the calendars of a stay at one campsite. The local system clock, read at each of those
    // places as before; a manual run takes SearchHostOptions.Now, a monitoring MonitoringOptions.SearchNow, and only tests
    // give another, so that a day's, a month's or a year's end can be tested
    internal Func<DateTime> Now { get; set; } = () => DateTime.Now;
    // the campsite details this run's searches read from the search cache (v0.5.0's PR 4, SA-10): each campsite's files
    // at most once, and only when a search needs them. As long-lived as its owner makes it and no longer: a manual run's
    // own; a monitoring gives each check a new one and drops it when the check ends (MonitoringService), so nothing is
    // kept from one check to the next
    internal CampertronLibrary.function.RecDotOrg.data.CampsiteDetailSet CampsiteDetails { get; set; } = new CampertronLibrary.function.RecDotOrg.data.CampsiteDetailSet();
    // the campsites this run's answers named that the campground data does not have (v0.5.0's PR 5, V050-D8): counted, each
    // campsite once, so the run can say once that their availability is not shown. Its lifetime is the campsite details':
    // a manual run's own; a monitoring gives each check a new one and drops it when the check's searches have ended
    internal CampertronLibrary.function.RecDotOrg.data.UnmatchedCampsiteSet UnmatchedCampsites { get; set; } = new CampertronLibrary.function.RecDotOrg.data.UnmatchedCampsiteSet();
}