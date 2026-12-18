using System.Net;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.WebAccess;

namespace CampertronWeb
{
    // What a web UI is started with (decision D92): the settings folder, where it listens and where its few console lines
    // go. The console fills it from the command line and Web.yaml (WebMode); no request can change any of it, and no
    // request names a folder or a file (D81).
    public sealed class WebHostSettings
    {
        // the settings folder (in a container /config): Web.yaml, Web.password and Web.keys are in it, and the campground
        // data (RecreationDotOrg.db) the searches pages read
        public string SettingsFolder { get; set; } = string.Empty;
        // the cache folder (in a container /cache): the campground data's one-time repair (WebCampgroundData) and refresh
        // (WebRefresh) clear what it holds; null when not known
        public string? CachePath { get; set; }
        // Campertron runs in its container (Load.GetFolders: /config and /cache, Load.InContainer's word): the campground data's
        // refresh then downloads and extracts into the cache folder (D85 point 5, v0.3.0's PR 9), and since v0.6.1 (D188) the web
        // UI's Beam is a container's: it receives only through the published Beam port (WebBeam)
        public bool ContainerMode { get; set; }
        // the address to listen on; null with ListenLocalhost false is every network interface
        public IPAddress? Listen { get; set; }
        // this computer only, on its IPv4 and IPv6 loopback addresses
        public bool ListenLocalhost { get; set; }
        public int Port { get; set; } = WebArguments.DefaultPort;
        // Web.yaml's settings (the defaults without the file)
        public WebConfig Access { get; set; } = new WebConfig();
        // whether this process listens beyond this computer because of --listen (then Web.yaml's networkListening does not
        // decide for it); null without --listen. Web.yaml's save asks its one confirmation with it (WebAccessRule, D81)
        internal bool? ListensOnNetwork { get; set; }

        // the web UI's console lines (D81: only Campertron's own fixed lines; ASP.NET Core's log output is off): a line of
        // the log with its time, a warning and an error on standard error
        public Action<string> Line { get; set; } = ConsoleUi.LoopLine;
        public Action<string> Warning { get; set; } = ConsoleUi.Warning;
        public Action<string, string[]> Error { get; set; } = (Text, Details) => ConsoleUi.Error(Text, Details);

        // ---- a web UI an application runs in its own process (v0.7.0's PR B, D195; WebInterfaceHost) ----

        // null: CampertronConsole's web mode, alone or in its container. Set only by WebInterfaceHost, which also makes the lines
        // above write nothing: the hosted web UI's state is the façade's, and its setup code goes only to the application
        internal WebHostedParts? Hosted { get; set; }
        // the words that name the program that runs this web UI (WebHostWords)
        internal WebHostWords Words => Hosted == null ? WebHostWords.Console : WebHostWords.Desktop;

        // ---- seams for tests ----

        internal Func<DateTime> UtcNow { get; set; } = () => DateTime.UtcNow;
        // the iterations of a new password hash (tests can't spend 600,000 on every case)
        internal int PasswordIterations { get; set; } = WebPasswordHash.Iterations;
        // this computer's name for the Host check
        internal string? MachineName { get; set; } = SafeMachineName();
        // the window of the rate limits (one minute)
        internal TimeSpan RateWindow { get; set; } = TimeSpan.FromMinutes(1);
        // Export and Import's limits in a window (D139): the transfer page's POSTs of a client, and its key derivations of a client and
        // of all clients (tests that walk through many steps raise them; the rate limits' own tests keep these)
        internal int TransferActionsPerClient { get; set; } = CampertronWebHost.TransferActionsPerClient;
        internal int PassphraseChecksPerClient { get; set; } = CampertronWebHost.PassphraseChecksPerClient;
        internal int PassphraseChecksInAll { get; set; } = CampertronWebHost.PassphraseChecksInAll;
        // a page that throws, so the tests can see what an unexpected failure shows; never mapped in production
        internal bool MapFailingPage { get; set; }
        // the searches pages' campground data (v0.3.0's PR 6): the campgrounds of the picker, a campground's filter values
        // and the preparation of the database; null is the settings folder's RecreationDotOrg.db (WebCampgroundData)
        internal Func<List<CampgroundPickerEntry>>? Campgrounds { get; set; }
        internal Func<string, CampgroundFilterChoices>? FilterChoices { get; set; }
        internal Action? PrepareCampgroundData { get; set; }
        // the results page's run (v0.3.0's PR 7): GS1's plan and run, the listing's reader, the clocks
        internal WebResultsSeams Results { get; set; } = new WebResultsSeams();
        // the monitoring page's monitoring (v0.3.0's PR 8): its clock and the wait between two checks
        internal WebMonitoringSeams Monitoring { get; set; } = new WebMonitoringSeams();
        // the system page's refresh (v0.3.0's PR 9): the refresh service, the clock and the last refresh's date
        internal WebRefreshSeams Refresh { get; set; } = new WebRefreshSeams();
        // the campgrounds pages' lookup (v0.3.0's PR 9): null is the settings folder's RecreationDotOrg.db (Read)
        internal WebLookupSeams? Lookup { get; set; }
        // the live pages' automatic progress (D108, D109): how often a page of an operation that goes on asks for its state,
        // and how long it waits for an answer before it says that it gets none
        internal TimeSpan LiveInterval { get; set; } = TimeSpan.FromSeconds(2);
        internal TimeSpan LiveTimeout { get; set; } = TimeSpan.FromSeconds(10);
        // Beam (v0.4.0's phase 23, D154): the clock of a receiver's 10 minutes, its second's pause, a send's limits and a received
        // package's 15 minutes (the system's unless a test gives one), and this computer's own "Local network" addresses (the
        // system's list, read when a person opens Receive settings by Beam, unless a test gives one). Never a request's
        internal TimeProvider? BeamTime { get; set; }
        internal Func<IReadOnlyList<(IPAddress Address, string InterfaceName)>>? BeamAddressList { get; set; }
        // the subnets attached to the container's interfaces, for a container's receive (D188): the system's, read when a person
        // opens or starts one, unless a test gives a list (null from it: they can't be read). Never a request's, never shown
        internal Func<IReadOnlyList<(IPAddress Address, int PrefixLength)>?>? BeamSubnetList { get; set; }
        // how long Stop and Cancel wait for a receiver's or a send's end before the page is shown again (its end is then the page's)
        internal TimeSpan BeamStopWait { get; set; } = TimeSpan.FromSeconds(5);
        // a test's hold between a Beam flow's own end and the web UI's record of it (TD-97): it gets the flow's completion and gives the
        // one the web UI watches in its place, later than the flow's; never set in web mode, which watches the flow's
        internal Func<Task, Task>? BeamCompletion { get; set; }
        // a test's view of the transfer's and Beam's lifecycle (CI run 461's investigation, D155): each fixed point as it passes, with a
        // step's kind or -1; never set in web mode (WebDiagnostics)
        internal Action<WebDiagnosticPoint, int>? Diagnostics { get; set; }

        private static string? SafeMachineName()
        {
            try
            {
                return Environment.MachineName;
            }
            catch (InvalidOperationException)
            {
                return null;
            }
        }
    }
}
