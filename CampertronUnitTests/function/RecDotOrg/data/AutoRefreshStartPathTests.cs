using CampertronLibrary.function.Interactive;
using CampertronLibrary.function.Interactive.Campgrounds;
using CampertronLibrary.function.RecDotOrg.data;
using CampertronLibrary.function.RecDotOrg.sqlite;
using CampertronUnitTests.function.Interactive;
using Microsoft.Data.Sqlite;

namespace CampertronUnitTests.function.RecDotOrg.data
{
    // v0.6.0's PR 1 (Parity Sync; the audit's PS-01 and PS-02): which starts honor General.yaml's autoRefresh, as they are
    // today. Load.GetConfig is the start of the classic console, of the unattended monitoring (--monitor) and of the desktop
    // GUI, and it alone refreshes the campground data by itself when autoRefresh is on and the interval has passed; the
    // interactive console (its session's folders only) and web mode (Load.GetFolders, and Load.PrepareDatabase without the
    // start's refresh) never do. The decision D-A keeps that split; later pull requests make the desktop's refresh visible
    // and keep a failed one from failing its start.
    //
    // The attempt is shown without a download: the test holds the refresh's own lock (RecreationDotOrg.refresh.lock), which
    // the refresh takes before anything else, so an attempt ends at once as "Another RIDB refresh is running" and nothing
    // is asked of any server. That one refusal is also the start's lock failure: it is one error on the console and the
    // start goes on with the installed data. What a failed download or a failed validation does at a start is not run here:
    // the start's refresh has no transport of the tests' own (RefreshData's default rethrows the refresh's error).
    //
    // Since v0.6.0's PR 2 (PS-02) the desktop GUI's start asks Load.GetConfig to hand its due refresh over (the overload
    // with a host's own refresh): the decision is the same one, made at the same place, and the console's adapter is then
    // not called. What the host's refresh does with a failure, a cancel and a success is RidbRefreshServiceTests' (the
    // real service over a synthetic export) and the desktop GUI's own tests'.
    [NonParallelizable]
    public class AutoRefreshStartPathTests
    {
        private const string Refused = "Another RIDB refresh is running";
        private const string LongAgo = "2020-01-02T03:04:05.0000000Z";
        private static string Root = string.Empty;
        private static string ConfigPath => Path.Join(Root, "CampertronConfig");
        private static string CachePath => Path.Join(Root, "CampertronCache");
        private static string DbFile => Path.Join(ConfigPath, "RecreationDotOrg.db");
        private static string General => Path.Join(ConfigPath, "General.yaml");
        private Func<string> OriginalLookup = null!;
        private string? OriginalContainer;
        private string? OriginalContainers;
        private TextWriter OriginalOut = null!;
        private TextWriter OriginalErr = null!;
        private StringWriter Out = null!;
        private StringWriter Err = null!;
        private Func<RidbRefreshRequest, IProgress<RidbRefreshProgress>, CancellationToken, RidbRefreshResult> OriginalService = null!;
        private int ServiceCalls;

        // the installed campground data, once: the bundled database, prepared as a start prepares it (its index built)
        [OneTimeSetUp]
        public void Install()
        {
            Root = Path.Join(Path.GetTempPath(), "CampertronAutoRefreshStart-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(ConfigPath);
            Directory.CreateDirectory(CachePath);
            Load.ExtractEmbeddedDbTo(DbFile);
            Load.PrepareDatabase(ConfigPath, CachePath);
            SqliteConnection.ClearAllPools();
        }

        [OneTimeTearDown]
        public void Remove()
        {
            SqliteConnection.ClearAllPools();
            if (Directory.Exists(Root))
            {
                Directory.Delete(Root, true);
            }
        }

        [SetUp]
        public void SetUp()
        {
            OriginalLookup = Load.LocalApplicationDataLookup;
            OriginalContainer = Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER");
            OriginalContainers = Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINERS");
            Environment.SetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER", null);
            Environment.SetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINERS", null);
            Load.LocalApplicationDataLookup = () => Root;
            OriginalOut = Console.Out;
            OriginalErr = Console.Error;
            Out = new StringWriter();
            Err = new StringWriter();
            Console.SetOut(Out);
            Console.SetError(Err);
            OriginalService = InteractiveCampgroundRefresh.Service;
            ServiceCalls = 0;
            InteractiveCampgroundRefresh.Service = (Request, Progress, Token) =>
            {
                ServiceCalls++;
                throw new AssertionException("no refresh was asked for");
            };
            foreach (string Other in Directory.GetFiles(ConfigPath).Where(P => P != DbFile))
            {
                File.Delete(Other);
            }
        }

        [TearDown]
        public void TearDown()
        {
            InteractiveCampgroundRefresh.Service = OriginalService;
            Console.SetOut(OriginalOut);
            Console.SetError(OriginalErr);
            Out.Dispose();
            Err.Dispose();
            Load.LocalApplicationDataLookup = OriginalLookup;
            Environment.SetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER", OriginalContainer);
            Environment.SetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINERS", OriginalContainers);
            SqliteConnection.ClearAllPools();
        }

        private static string GeneralText(string OutputTo, bool AutoRefresh, string Last = LongAgo, int Interval = 30) =>
            "outputTo: " + OutputTo + "\nrefreshRidbDataDayInterval: " + Interval + "\nlastRidbDataRefresh: '" + Last + "'\nautoRefresh: " + (AutoRefresh ? "true" : "false") + "\n";

        private static string Recent => DateTime.UtcNow.AddDays(-1).ToString("o", System.Globalization.CultureInfo.InvariantCulture);

        // the refresh's lock, held by the test as a refresh that is running holds it: an attempt ends at its first step
        private static FileStream HoldTheRefreshLock()
        {
            FileStream? Held = RidbStagedRefresh.TryAcquireRefreshLock(ConfigPath, out string Problem);
            Assert.That(Held, Is.Not.Null, "the test holds the refresh's lock: " + Problem);
            return Held!;
        }

        private static (long Length, DateTime Written) Installed() => (new FileInfo(DbFile).Length, File.GetLastWriteTimeUtc(DbFile));

        private string Said => Out.ToString() + Err.ToString();

        // nothing a refresh makes: no staging folder, no download or extraction folder, nothing but the settings and the lock
        private static void AssertNothingOfARefreshWasMade()
        {
            Assert.That(Directory.GetDirectories(ConfigPath), Is.Empty, "no staging folder");
            Assert.That(Directory.GetFileSystemEntries(Root).Select(Path.GetFileName), Is.EquivalentTo(new[] { "CampertronConfig", "CampertronCache" }),
                "no download or extraction folder");
        }

        // ---- Load.GetConfig: the classic console's, the unattended monitoring's and the desktop GUI's start ----

        // Console and HtmlFile: the classic console and, as the desktop GUI's own General.yaml usually has it, the desktop;
        // Email and Ntfy: the unattended monitoring
        [TestCase("Console")]
        [TestCase("HtmlFile")]
        [TestCase("Email")]
        [TestCase("Ntfy")]
        public void GetConfig_AttemptsTheRefresh_WhenAutoRefreshIsOnAndTheIntervalHasPassed_AndGoesOnWithTheInstalledDataWhenItIsRefused(string OutputTo)
        {
            File.WriteAllText(General, GeneralText(OutputTo, AutoRefresh: true));
            (long Length, DateTime Written) Before = Installed();
            CampertronInternalConfig Config;
            using (HoldTheRefreshLock())
            {
                Config = Load.GetConfig();
            }

            Assert.That(Err.ToString(), Does.Contain(Refused).And.Contain("Nothing was changed."), "the start asked for a refresh, which the held lock refused");
            Assert.That(Config.ConfigPath, Is.EqualTo(ConfigPath), "the start went on: its configuration is returned");
            Assert.That(Config.GeneralConfig!.AutoRefresh, Is.True);
            Assert.That(Config.GeneralConfig.LastRidbDataRefresh, Is.EqualTo(new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc)), "no refresh time is taken from a refused refresh");
            Assert.That(File.ReadAllText(General), Is.EqualTo(GeneralText(OutputTo, AutoRefresh: true)), "General.yaml is as it was");
            Assert.That(Installed(), Is.EqualTo(Before), "the installed campground data is as it was");
            Assert.That(Said, Does.Not.Contain("Press any key"), "no key is waited for where no terminal is");
            AssertNothingOfARefreshWasMade();
        }

        [TestCase(false, LongAgo)]
        [TestCase(true, null)]
        public void GetConfig_AsksForNoRefresh_WhenAutoRefreshIsOff_OrTheIntervalHasNotPassed(bool AutoRefresh, string? Last)
        {
            string Text = GeneralText("Console", AutoRefresh, Last ?? Recent);
            File.WriteAllText(General, Text);
            (long Length, DateTime Written) Before = Installed();
            using (HoldTheRefreshLock())
            {
                Load.GetConfig();
            }

            Assert.That(Said, Does.Not.Contain(Refused).And.Not.Contain("refresh"), "nothing was asked of the refresh: its lock was never tried");
            Assert.That(File.ReadAllText(General), Is.EqualTo(Text));
            Assert.That(Installed(), Is.EqualTo(Before));
            AssertNothingOfARefreshWasMade();
        }

        // ---- Load.GetConfig for a host that runs the start's refresh itself (v0.6.0's PR 2: the desktop GUI) ----

        // The same decision at the same place, handed to the host once with the settings the start loaded; the console's
        // adapter is not called (the held lock would have made it say so), nothing is written to a console, and the start
        // goes on whatever the host's refresh does
        [TestCase("Console")]
        [TestCase("HtmlFile")]
        public void GetConfigForAHost_HandsTheDueRefreshToTheHost_Once_AndNeverToTheConsolesAdapter(string OutputTo)
        {
            File.WriteAllText(General, GeneralText(OutputTo, AutoRefresh: true));
            (long Length, DateTime Written) Before = Installed();
            var Handed = new List<CampertronInternalConfig>();
            CampertronInternalConfig Config;
            using (HoldTheRefreshLock())
            {
                Config = Load.GetConfig(Handed.Add);
            }

            Assert.That(Handed, Has.Count.EqualTo(1), "the host's refresh was asked for once");
            Assert.That(Handed[0], Is.SameAs(Config), "with the settings the start loaded and returns");
            Assert.That((Handed[0].ConfigPath, Handed[0].CachePath, Handed[0].GeneralConfig!.AutoRefresh), Is.EqualTo((ConfigPath, CachePath, true)));
            Assert.That(Said, Is.Empty, "the console's adapter was not called: no refusal, no line, no key");
            Assert.That(File.ReadAllText(General), Is.EqualTo(GeneralText(OutputTo, AutoRefresh: true)));
            Assert.That(Installed(), Is.EqualTo(Before));
            AssertNothingOfARefreshWasMade();
        }

        [TestCase(false, LongAgo)]
        [TestCase(true, null)]
        public void GetConfigForAHost_AsksTheHostForNoRefresh_WhenAutoRefreshIsOff_OrTheIntervalHasNotPassed(bool AutoRefresh, string? Last)
        {
            File.WriteAllText(General, GeneralText("Console", AutoRefresh, Last ?? Recent));
            int Handed = 0;
            using (HoldTheRefreshLock())
            {
                Load.GetConfig(Config => Handed++);
            }

            Assert.That(Handed, Is.Zero);
            Assert.That(Said, Is.Empty);
            AssertNothingOfARefreshWasMade();
        }

        // The whole of the desktop GUI's start path below its window: the host's refresh is the shared layer's StartRefresh.
        // A refresh that can't run (here: another one holds the lock) is its result, in the shared words; the start is
        // returned its configuration, nothing reaches a console, no key is waited for, and the installed data is as it was
        [Test]
        public void TheHostsRefreshAtAStart_ThatCantRun_IsAResult_AndTheStartGoesOnWithTheInstalledData()
        {
            File.WriteAllText(General, GeneralText("Console", AutoRefresh: true));
            (long Length, DateTime Written) Before = Installed();
            RidbRefreshResult? Result = null;
            CampertronInternalConfig Config;
            using (HoldTheRefreshLock())
            {
                Config = Load.GetConfig(Loaded => Result = CampertronLibrary.function.Forms.StartRefresh.Run(Loaded, null, CancellationToken.None));
            }

            Assert.That(Result!.Outcome, Is.EqualTo(RidbRefreshOutcome.AnotherRefreshRunning));
            Assert.That(Result.Installed, Is.False);
            Assert.That(Config.ConfigPath, Is.EqualTo(ConfigPath), "the start went on");
            Assert.That(Config.GeneralConfig!.LastRidbDataRefresh, Is.EqualTo(new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc)));
            Assert.That(Said, Is.Empty, "nothing on a console: no error line, no \"Press any key\"");
            Assert.That(File.ReadAllText(General), Is.EqualTo(GeneralText("Console", AutoRefresh: true)));
            Assert.That(Installed(), Is.EqualTo(Before));
            AssertNothingOfARefreshWasMade();
        }

        // In a container the start's check is the same: it looks at the General.yaml it read, never at the container (the
        // folders' own autoRefresh: false of a container is replaced when GetConfig reads General.yaml, TD-03)
        [Test]
        public void TheStartsCheck_IsTheSameInAContainer_AndWaitsForNoKey()
        {
            using (HoldTheRefreshLock())
            {
                Assert.That(Load.DbExistsCheck(new CampertronInternalConfig
                {
                    ConfigPath = ConfigPath,
                    CachePath = CachePath,
                    ContainerMode = true,
                    GeneralConfig = new GeneralConfig { OutputTo = OutputType.Email, AutoRefresh = true, RefreshRidbDataDayInterval = 30, LastRidbDataRefresh = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc) }
                }), Is.True, "the start goes on");
            }
            Assert.That(Err.ToString(), Does.Contain(Refused));
            Assert.That(Said, Does.Not.Contain("Press any key"));
            AssertNothingOfARefreshWasMade();
        }

        // ---- the interactive console: its session's folders only ----

        [Test]
        public void TheInteractiveConsole_AsksForNoRefreshAtItsStart_WhateverAutoRefreshSays_AndItsStatusOnlyLooks()
        {
            string Text = GeneralText("Console", AutoRefresh: true);
            File.WriteAllText(General, Text);
            (long Length, DateTime Written) Before = Installed();
            var Terminal = new MenuTerminal(new Pick("Status"), new Pick("Exit"));
            int Code;
            using (HoldTheRefreshLock())
            {
                Code = InteractiveConsole.Run(new InteractiveSession(Terminal, typeof(InteractiveConsole).Assembly, () => DateTime.UtcNow, Load.FolderLocations));
            }

            Assert.That(Code, Is.EqualTo(0));
            Assert.That(ServiceCalls, Is.Zero, "the console's own refresh was not started");
            Assert.That(Terminal.AllText + Said, Does.Not.Contain(Refused).And.Not.Contain("Nothing was changed"), "the refresh's lock was never tried");
            Assert.That(Terminal.AllText, Does.Contain(ConfigPath), "its Status names the settings folder it looked at");
            Assert.That(File.ReadAllText(General), Is.EqualTo(Text));
            Assert.That(Installed(), Is.EqualTo(Before));
            AssertNothingOfARefreshWasMade();
        }

        // ---- web mode: the folders alone, and the campground data prepared without the start's refresh ----

        [Test]
        public void WebModesStart_FindsTheFoldersAndPreparesTheData_AskingForNoRefresh_WhateverAutoRefreshSays()
        {
            string Text = GeneralText("Email", AutoRefresh: true);
            File.WriteAllText(General, Text);
            (long Length, DateTime Written) Before = Installed();
            using (HoldTheRefreshLock())
            {
                CampertronInternalConfig Folders = Load.GetFolders();
                Assert.That(Folders.ConfigPath, Is.EqualTo(ConfigPath));
                Assert.That(Folders.GeneralConfig, Is.Null, "web mode's start reads no General.yaml");
                //the web UI's campground data (WebCampgroundData): prepared as every start prepares it, without the start's refresh
                Load.PrepareDatabase(Folders.ConfigPath, Folders.CachePath);
            }

            Assert.That(Said, Does.Not.Contain(Refused).And.Not.Contain("refresh"));
            Assert.That(File.ReadAllText(General), Is.EqualTo(Text));
            Assert.That(Installed(), Is.EqualTo(Before));
            AssertNothingOfARefreshWasMade();
        }
    }
}
