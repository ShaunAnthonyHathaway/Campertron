using System.Reflection;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Interactive;
using CampertronLibrary.function.RecDotOrg.data;
using CampertronUnitTests.function.Base;
using static CampertronUnitTests.function.Interactive.ScriptedTerminal;

namespace CampertronUnitTests.function.Interactive
{
    // The interactive console (InteractiveConsole; v0.4.0's phase 6, D115, D121): its main menu (Status, Help, Exit), its
    // ends and exit codes, its read-only status and its help, driven by a scripted terminal and judged by the outcome and
    // the words written, never a screen; then the real console terminal with scripted keys and the console's own streams,
    // for what reaches a terminal (no escape sequence where there is no color, no secret); and what the interactive
    // console's code can reach at all (its IL): no monitoring, search, web host, refresh, writer or sender. Each test has
    // its own settings folder in the temporary folder; nothing reaches the network.
    [NonParallelizable]
    public class InteractiveConsoleTests
    {
        private const string Sentinel = "S3ntinel-Secret-4f1c";
        private string Root = string.Empty;
        private string Settings => Path.Join(Root, "CampertronConfig");
        private ConsoleUi.Capabilities OriginalCapabilities = null!;
        private Action<ConsoleColor?> OriginalApplyColor = null!;
        private bool OriginalUnacknowledged;
        private TextWriter OriginalOut = null!;
        private TextWriter OriginalError = null!;
        private StringWriter Out = null!;
        private StringWriter Err = null!;
        private Func<string> OriginalLookup = null!;
        private string? OriginalContainer;
        private string? OriginalContainers;

        [SetUp]
        public void Setup()
        {
            Root = Path.Join(Path.GetTempPath(), "CampertronInteractiveTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Root);
            OriginalCapabilities = ConsoleUi.Current;
            OriginalApplyColor = ConsoleUi.ApplyColor;
            OriginalUnacknowledged = ConsoleUi.Unacknowledged;
            OriginalOut = Console.Out;
            OriginalError = Console.Error;
            Out = new StringWriter();
            Err = new StringWriter();
            Console.SetOut(Out);
            Console.SetError(Err);
            OriginalLookup = Load.LocalApplicationDataLookup;
            OriginalContainer = Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER");
            OriginalContainers = Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINERS");
        }

        [TearDown]
        public void TearDown()
        {
            Console.SetOut(OriginalOut);
            Console.SetError(OriginalError);
            Out.Dispose();
            Err.Dispose();
            ConsoleUi.Current = OriginalCapabilities;
            ConsoleUi.ApplyColor = OriginalApplyColor;
            ConsoleUi.Unacknowledged = OriginalUnacknowledged;
            Load.LocalApplicationDataLookup = OriginalLookup;
            Environment.SetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER", OriginalContainer);
            Environment.SetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINERS", OriginalContainers);
            if (Directory.Exists(Root))
            {
                Directory.Delete(Root, true);
            }
        }

        private InteractiveSession Session(InteractiveTerminal Terminal, bool Container = false) =>
            new InteractiveSession(Terminal, typeof(InteractiveConsole).Assembly, () => new DateTime(2026, 11, 26, 12, 0, 0, DateTimeKind.Utc),
                () => new CampertronInternalConfig { ConfigPath = Settings, CachePath = Path.Join(Root, "CampertronCache"), ContainerMode = Container });

        private int Run(ScriptedTerminal Terminal, IReadOnlyList<InteractiveMenuItem>? Items = null) => InteractiveConsole.Run(Session(Terminal), Items);

        private static readonly string[] Menu = { string.Empty, "  1. Status", "  2. Notifications", "  3. Settings", "  4. Searches", "  5. Help", "  6. Exit" };

        // ---- the main menu ----

        [Test]
        public void TheMainMenu_IsStatusNotificationsSettingsSearchesCampgroundsResultsMonitoringGuidedSetupExportAndImportHelpAndExit_Only()
        {
            Assert.That(InteractiveConsole.MainMenu().Select(Item => Item.Label), Is.EqualTo(new[] { "Status", "Notifications", "Settings", "Searches", "Campgrounds", "Results", "Monitoring", "Guided setup", "Export and Import", "Help", "Exit" }),
                "phase 7 adds Notifications (D122), phase 7a Settings (D123), phase 8 Searches (D124), phase 9 Campgrounds (D125), phase 10 Results (D126), phase 11 Monitoring (D127), phase 12 Guided setup (D128) and phase 17 Export and Import (D136) before Help; no capability of a later phase");
        }

        [Test]
        public void Exit_EndsTheConsoleWithZero_AfterTheTitleTheIntroductionAndTheMenu()
        {
            var Terminal = new ScriptedTerminal(Line("11"));

            Assert.That(Run(Terminal), Is.EqualTo(InteractiveConsole.ExitCodeDone));
            //since D130 (PT1): the screen cleared first, then the branding (the plain name: this terminal's width is not known)
            Assert.That(Terminal.Written, Is.EqualTo(new List<(string, string)>
            {
                (ScriptedTerminal.ClearKind, ""), (ScriptedTerminal.LogoKind, "Campertron"),
                (ScriptedTerminal.Out, ""), (HeadingKind, "Campertron interactive console"),
                (ScriptedTerminal.Out, "Type the number of a choice and press Enter. Esc or Ctrl+C cancels a question; Help says more."),
                (ScriptedTerminal.Out, ""), (HeadingKind, "Main menu"),
                (ScriptedTerminal.Out, "  1. Status"), (ScriptedTerminal.Out, "  2. Notifications"), (ScriptedTerminal.Out, "  3. Settings"),
                (ScriptedTerminal.Out, "  4. Searches"), (ScriptedTerminal.Out, "  5. Campgrounds"), (ScriptedTerminal.Out, "  6. Results"), (ScriptedTerminal.Out, "  7. Monitoring"),
                (ScriptedTerminal.Out, "  8. Guided setup"), (ScriptedTerminal.Out, "  9. Export and Import"), (ScriptedTerminal.Out, "  10. Help"), (ScriptedTerminal.Out, "  11. Exit"),
                (PromptKind, "Choose a number from 1 to 11: ")
            }));
            Assert.That(Terminal.Reads, Is.EqualTo(1));
        }

        [Test]
        public void TheEndOfTheInput_AtTheMainMenu_EndsTheConsoleWithZero_ReadingOnce()
        {
            var Terminal = new ScriptedTerminal(End, Line("1"));

            Assert.That(Run(Terminal), Is.EqualTo(InteractiveConsole.ExitCodeDone));
            Assert.That(Terminal.Reads, Is.EqualTo(1), "an empty or closed input is never read as answer after answer");
            Assert.That(Terminal.Texts.Last(), Is.EqualTo("The input ended, so the interactive console ended."));
            Assert.That(Terminal.Left, Is.EqualTo(1));
        }

        [Test]
        public void AnEmptyInput_EndsTheConsoleAtOnce()
        {
            var Terminal = new ScriptedTerminal();

            Assert.That(Run(Terminal), Is.EqualTo(InteractiveConsole.ExitCodeDone));
            Assert.That(Terminal.Reads, Is.EqualTo(1));
            Assert.That(Terminal.OfKind(ErrorKind), Is.Empty);
        }

        [Test]
        public void CtrlC_AtTheMainMenu_StopsTheConsole_WithStoppedAnd130()
        {
            var Terminal = new ScriptedTerminal(CtrlC, Line("11"));

            Assert.That(Run(Terminal), Is.EqualTo(InteractiveConsole.ExitCodeStopped));
            Assert.That(InteractiveConsole.ExitCodeStopped, Is.EqualTo(130));
            Assert.That(Terminal.OfKind(StoppedKind), Is.EqualTo(new[] { "Stopped." }));
            Assert.That(Terminal.Left, Is.EqualTo(1), "nothing is read after it");
            Assert.That(Terminal.OfKind(ErrorKind), Is.Empty);
        }

        [Test]
        public void Esc_AtTheMainMenu_HasNothingToCancel_AndTheMenuStays_AlsoAgainAndAgain()
        {
            var Terminal = new ScriptedTerminal(Esc, Esc, Esc, Esc, Esc, Line("11"));

            Assert.That(Run(Terminal), Is.EqualTo(0));
            Assert.That(Terminal.Texts.Count(T => T == "There is nothing to cancel here. Choose Exit to leave."), Is.EqualTo(5));
            Assert.That(Terminal.OfKind(HeadingKind).Count(T => T == "Main menu"), Is.EqualTo(6));
            Assert.That(Terminal.Reads, Is.EqualTo(6));
        }

        [Test]
        public void AnAnswerThatIsNotAChoice_OrNone_IsToldAndTheMenuComesAgain()
        {
            var Terminal = new ScriptedTerminal(Line("12"), Line(""), Line("exit"), Line("11"));

            Assert.That(Run(Terminal), Is.EqualTo(0));
            Assert.That(Terminal.Texts.Count(T => T == "That is not one of the choices. Type a number from 1 to 11."), Is.EqualTo(2));
            Assert.That(Terminal.Texts.Count(T => T == "Type the number of a choice, from 1 to 11, then press Enter."), Is.EqualTo(1));
            Assert.That(Terminal.OfKind(HeadingKind).Count(T => T == "Main menu"), Is.EqualTo(4));
        }

        [Test]
        public void AChoicesQuestion_CancelledByEscOrCtrlC_ReturnsToTheMainMenu_AndASecondCtrlCThereStops()
        {
            var Ask = new InteractiveMenuItem("Ask", S => S.Prompts.Text("Name", true).IsCancelled ? InteractiveStep.Cancelled : InteractiveStep.Done);
            var Items = new List<InteractiveMenuItem> { Ask, InteractiveConsole.MainMenu().Single(Item => Item.Label == "Exit") };
            var Terminal = new ScriptedTerminal(Line("1"), Esc, Line("1"), CtrlC, CtrlC, Line("2"));

            Assert.That(Run(Terminal, Items), Is.EqualTo(InteractiveConsole.ExitCodeStopped));
            Assert.That(Terminal.Texts.Count(T => T == "Cancelled."), Is.EqualTo(2), "Esc and the first Ctrl+C each cancel the question");
            Assert.That(Terminal.OfKind(StoppedKind), Has.Count.EqualTo(1), "the second Ctrl+C, at the main menu, stops the console");
            Assert.That(Terminal.Left, Is.EqualTo(1));
        }

        [Test]
        public void AChoicesQuestion_AtTheEndOfTheInput_EndsTheConsoleWithZero()
        {
            var Ask = new InteractiveMenuItem("Ask", S => S.Prompts.Confirm("Go on?", false).End == PromptEnd.EndOfInput ? InteractiveStep.EndOfInput : InteractiveStep.Done);
            var Terminal = new ScriptedTerminal(Line("1"));

            Assert.That(Run(Terminal, new[] { Ask }), Is.EqualTo(0));
            Assert.That(Terminal.Texts.Last(), Is.EqualTo("The input ended, so the interactive console ended."));
            Assert.That(Terminal.Reads, Is.EqualTo(2));
        }

        [Test]
        public void AChoiceThatFails_IsToldInFixedWords_NeverTheExceptionsTextOrStack_AndTheMenuComesAgain()
        {
            var Fails = new InteractiveMenuItem("Fails", S => throw new InvalidOperationException("MARKER " + Sentinel + " at " + Root));
            var Terminal = new ScriptedTerminal(Line("1"), Line("2"));

            int Code = Run(Terminal, new[] { Fails, InteractiveConsole.MainMenu().Single(Item => Item.Label == "Exit") });
            Assert.That(Terminal.AllText.Contains("MARKER") || Terminal.AllText.Contains(Sentinel) || Terminal.AllText.Contains(" at "), Is.False, "no exception text and no stack");
            Assert.That(Code, Is.EqualTo(0));
            Assert.That(Terminal.OfKind(ErrorKind), Is.EqualTo(new[] { "That could not be done because of an unexpected problem (InvalidOperationException)." }));
        }

        [Test]
        public void TheConsoleItselfFailing_EndsWithOne_InFixedWords()
        {
            var Terminal = new FailingTerminal(new InvalidOperationException("MARKER the console broke " + Sentinel));

            int Code = InteractiveConsole.Run(Session(Terminal));

            //a boolean check first: a failure must not print the exception's text, which holds the sentinel
            Assert.That(Terminal.Errors.Any(E => E.Contains("MARKER") || E.Contains(Sentinel)), Is.False, "never the exception's text");
            Assert.That(Code, Is.EqualTo(InteractiveConsole.ExitCodeRefused));
            Assert.That(Terminal.Errors, Is.EqualTo(new[] { "the interactive console stopped because of an unexpected problem (InvalidOperationException)." }));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ATerminalThatIsGone_EndsTheConsoleWithZero_AsTheEndOfTheInput_EvenWhenNothingCanBeWritten(bool WritesFail)
        {
            //a closed terminal window whose hang-up signal was ignored: reading (and writing) it fails with an IOException
            var Terminal = new FailingTerminal(new IOException("MARKER the terminal is gone"), WritesFail);

            int Code = InteractiveConsole.Run(Session(Terminal));

            Assert.That(Code, Is.EqualTo(InteractiveConsole.ExitCodeDone));
            Assert.That(Terminal.Errors, Is.Empty, "nothing to report: the terminal is gone");
        }

        // a terminal whose reads fail with Failure; with WritesFail its writes fail too (with an IOException), as a gone one's do
        private sealed class FailingTerminal : InteractiveTerminal
        {
            private readonly Exception Failure;
            private readonly bool WritesFail;
            internal List<string> Errors { get; } = new();
            internal FailingTerminal(Exception Failure, bool WritesFail = false)
            {
                this.Failure = Failure;
                this.WritesFail = WritesFail;
            }
            private void Write()
            {
                if (WritesFail)
                {
                    throw new IOException("MARKER the terminal is gone");
                }
            }
            public override int Width => 80;
            public override bool CanHideInput => true;
            public override void WriteLine(string Text) => Write();
            public override void WriteHeading(string Text) => Write();
            public override void WriteWarning(string Text) => Write();
            public override void WriteError(string Text) { Write(); Errors.Add(Text); }
            public override void WritePrompt(string Text) => Write();
            public override void WriteStopped() => Write();
            public override TerminalInput ReadLine() => throw Failure;
            public override TerminalInput ReadSecret() => throw Failure;
        }

        [Test]
        public void OnANarrowTerminal_EveryLineFits_ButAWordLongerThanALine()
        {
            Directory.CreateDirectory(Settings);
            var Terminal = new ScriptedTerminal(Line("1"), Line("10"), Line("11")) { TerminalWidth = 20 };

            Assert.That(Run(Terminal), Is.EqualTo(0));
            List<string> TooLong = Terminal.Written.Where(W => W.Kind != PromptKind).Select(W => W.Text).Where(T => T.Length > 20).ToList();
            Assert.That(TooLong.Where(T => T.Trim().Contains(' ')), Is.Empty, "only a single word (a path) can be longer than the line");
            //since D130: Status and Help are screens of their own, so the main menu after each asks for Enter first
            Assert.That(Terminal.OfKind(PromptKind), Is.EqualTo(new[] { "Choose a number from 1 to 11: ", InteractiveWording.PressEnter, "Choose a number from 1 to 11: ",
                InteractiveWording.PressEnter, "Choose a number from 1 to 11: " }));
        }

        // ---- help ----

        [Test]
        public void Help_ExplainsTheConsole_AndOffersNothingItCantDo()
        {
            var Terminal = new ScriptedTerminal(Line("10"), Line("11"));

            Assert.That(Run(Terminal), Is.EqualTo(0));
            Assert.That(Terminal.OfKind(HeadingKind), Does.Contain("Help"));
            foreach (string Line_ in InteractiveWording.HelpLines)
            {
                Assert.That(Terminal.Texts, Does.Contain("  " + Line_));
            }
            string Help = string.Join(" ", InteractiveWording.HelpLines);
            //D166: the console's own start, without arguments in a terminal; --interactive kept
            Assert.That(Help, Does.Contain("CampertronConsole opens it in a terminal, and so does CampertronConsole --interactive."));
            Assert.That(Help, Does.Contain("type the number of a choice and press Enter"));
            Assert.That(Help, Does.Contain("Esc or Ctrl+C cancels the question"));
            Assert.That(Help, Does.Contain("Exit: choose Exit."));
            Assert.That(Help, Does.Contain("With --classic, and without a terminal (its input or output redirected) or in a container, CampertronConsole starts the classic way of earlier versions"));
            //D166: the first choice marked where Enter alone changes nothing at once, nothing marked where it would
            Assert.That(Help, Does.Contain("A menu starts with its first choice marked, so Enter alone takes it"));
            Assert.That(Help, Does.Contain("there nothing is marked until you press an arrow"));
            Assert.That(Help, Does.Not.Contain("nothing is marked at first"));
            Assert.That(Help, Does.Contain("Missing or incomplete settings can limit what Campertron can do."));
            Assert.That(Help, Does.Contain("Notifications: Email.yaml, Ntfy.yaml, Pushover.yaml, OpenClaw.yaml and Webhook.yaml"), "phase 7's Notifications (D122), Pushover since v0.7.1 (D204), OpenClaw and the webhook since v0.7.2 (D213, D214)");
            Assert.That(Help, Does.Contain("Nothing is saved or sent until you choose it and answer y"));
            Assert.That(Help, Does.Contain("Settings: General.yaml (where results go, outputTo, and the campground data's automatic update) and Web.yaml (the web UI's settings)"), "phase 7a's Settings (D123)");
            Assert.That(Help, Does.Contain("saving starts, stops and restarts nothing"));
            Assert.That(Help, Does.Contain("The web UI's password is set and changed in the web UI only."));
            Assert.That(Help, Does.Contain("Searches: the search files, with the same choices, checks and words as the desktop app and the web UI"), "phase 8's Searches (D124)");
            Assert.That(Help, Does.Contain("nothing here runs a search, and no search file is deleted or renamed"));
            Assert.That(Help, Does.Contain("Campgrounds: look up a campground"), "phase 9's Campgrounds (D125)");
            Assert.That(Help, Does.Contain("refresh or install the campground data from Recreation.gov"));
            Assert.That(Help, Does.Contain("Esc or Ctrl+C cancels it until the new data is being installed"));
            Assert.That(Help, Does.Contain("Results: run saved search files now at recreation.gov and see what they found"), "phase 10's Results (D126)");
            Assert.That(Help, Does.Contain("Nothing is searched until you choose Start search; Esc or Ctrl+C cancels a running search"));
            Assert.That(Help, Does.Contain("A search here sends no email or notification, never reads or changes Camp.History or a search file, and starts no monitoring."));
            Assert.That(Help, Does.Contain("Monitoring: start, stop and restart the unattended monitoring"), "phase 11's Monitoring (D127)");
            Assert.That(Help, Does.Contain("It starts only when you choose Start and answer y, never by itself, and a later start of the console does not start it again."));
            Assert.That(Help, Does.Contain("It goes on while you use the other menus; a refresh of the campground data pauses it and starts it again afterwards; ending the console stops it first, and Exit asks before it does."));
            Assert.That(Help, Does.Contain("Guided setup: set up the unattended monitoring step by step"), "phase 12's Guided setup (D128)");
            Assert.That(Help, Does.Contain("starts where the saved files say, so you can leave at any time and come back later"));
            Assert.That(Help, Does.Contain("It never starts the monitoring by itself: at the end it offers Start the monitoring."));
            Assert.That(Help, Does.Contain("Export and Import: Export writes the saved settings files and the search files you choose into one settings package file"), "phase 17's Export and Import (D136)");
            Assert.That(Help, Does.Contain("Secrets (the SMTP password, ntfy's access token, ntfy's topic, Pushover's application token and user key, OpenClaw's hook token, and the webhook's address and token) are left out unless you include each one"));
            //D166: --monitor, the unattended monitoring alone, is named as a start (not a capability the console offers)
            Assert.That(Help, Does.Contain("CampertronConsole --monitor starts the unattended monitoring alone, without a menu, where nobody is at a terminal (a container, a scheduled start)."));
            //since phase 17 (D136) Export and Import are offered; Beam stays a later phase's
            foreach (string Later in new[] { "Beam", "Settings >", "monitoring now",
                "search now", "Search now", "setup code", "same campsite", "service", "login" })
            {
                Assert.That(Help, Does.Not.Contain(Later), "no capability of a later phase is offered (Beam, TD-65's option, a background service or a start at login)");
            }
        }

        // ---- status ----

        private static string Value(List<(string Label, string Value)> Facts, string Label) => Facts.Single(F => F.Label == Label).Value;

        [Test]
        public void Status_WithoutAnySettings_SaysWhatIsMissing_AndCreatesNothing()
        {
            List<(string Label, string Value)> Facts = InteractiveConsole.Status(Session(new ScriptedTerminal()));

            Assert.That(Facts.Select(F => F.Label), Is.EqualTo(new[] { "Version", "Settings folder", "Cache folder", "General.yaml", "Email.yaml", "Ntfy.yaml", "Pushover.yaml", "OpenClaw.yaml", "Webhook.yaml", "Web.yaml", "Search files", "Campground data", "Operating system", "Framework" }));
            Assert.That(Value(Facts, "Version"), Does.StartWith("CampertronLibrary "));
            Assert.That(Value(Facts, "Settings folder"), Is.EqualTo(Settings + " (not created yet: Guided setup, in the main menu, offers to create it)"));
            Assert.That(Value(Facts, "General.yaml"), Is.EqualTo("not found: Settings, in the main menu, offers to create it (outputTo: Console); CampertronConsole --classic, or the desktop app, creates it too"));
            Assert.That(Value(Facts, "Email.yaml"), Is.EqualTo("not found"));
            Assert.That(Value(Facts, "Ntfy.yaml"), Is.EqualTo("not found"));
            Assert.That(Value(Facts, "Web.yaml"), Is.EqualTo("not found"));
            Assert.That(Value(Facts, "Search files"), Is.EqualTo("0"));
            Assert.That(Value(Facts, "Campground data"), Is.EqualTo("not prepared yet: Campgrounds, in the main menu, can install it; CampertronConsole --classic, or the desktop app, prepares the copy that comes with Campertron"));
            Assert.That(Directory.GetFileSystemEntries(Root), Is.Empty, "no folder or file was created");
        }

        [Test]
        public void Status_InAContainerWithoutItsFolder_SaysWhereToMountIt()
        {
            List<(string Label, string Value)> Facts = InteractiveConsole.Status(Session(new ScriptedTerminal(), Container: true));

            Assert.That(Value(Facts, "Settings folder"), Is.EqualTo(Settings + " (not found: in a container, mount the settings folder at /config)"));
        }

        [Test]
        public void Status_WithoutAFolderForTheSettings_SaysSo_AndStops()
        {
            var NoFolder = new InteractiveSession(new ScriptedTerminal(), typeof(InteractiveConsole).Assembly, () => DateTime.UtcNow,
                () => throw new InvalidOperationException("The local application data folder (LocalApplicationData) is not available"));

            List<(string Label, string Value)> Facts = InteractiveConsole.Status(NoFolder);

            Assert.That(Facts.Select(F => F.Label), Is.EqualTo(new[] { "Version", "Settings folder", "Operating system", "Framework" }), "no folder, so no cache folder either; the program's own facts stay");
            Assert.That(Value(Facts, "Settings folder"), Is.EqualTo("unknown: this computer gives Campertron no folder for its settings"));
            Assert.That((Value(Facts, "Operating system"), Value(Facts, "Framework")), Is.EqualTo((CurrentConfiguration.OperatingSystemText, CurrentConfiguration.FrameworkText)));
        }

        // v0.6.0's PR 3 (D182, PS-11): Status says the cache folder, the operating system and the framework, which the desktop
        // GUI's and the web UI's current configuration had and Status lacked. Each value is the shared CurrentConfiguration's
        // own (the one the desktop GUI's card shows under "Cache", "OS" and "Framework"), never worded again here; the labels
        // are the console's. Nothing of a settings file, no secret and no environment variable comes with them, and nothing
        // is created: the cache folder is named whether or not it exists
        [Test]
        public void PS11_Status_SaysTheCacheFolderTheOperatingSystemAndTheFramework_AsTheSharedCurrentConfigurationWordsThem()
        {
            string Cache = Path.Join(Root, "CampertronCache");
            List<(string Label, string Value)> Facts = InteractiveConsole.Status(Session(new ScriptedTerminal()));
            Dictionary<string, string> Card = CurrentConfiguration.Read(Settings, Cache, new DateTime(2026, 11, 26, 12, 0, 0, DateTimeKind.Utc), System.Globalization.CultureInfo.InvariantCulture, typeof(InteractiveConsole).Assembly)
                .Items.ToDictionary(I => I.Label, I => I.Value);

            Assert.That(Value(Facts, "Cache folder"), Is.EqualTo(Cache).And.EqualTo(Card["Cache"]));
            Assert.That(Value(Facts, "Operating system"), Is.EqualTo(Card["OS"]));
            Assert.That(Value(Facts, "Framework"), Is.EqualTo(Card["Framework"]));
            Assert.That(Value(Facts, "Operating system"), Does.EndWith(" (" + System.Runtime.InteropServices.RuntimeInformation.OSArchitecture + ")"));
            Assert.That(Value(Facts, "Framework"), Does.StartWith(".NET ").And.EndWith(" (" + System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture + ")"));
            Assert.That(Directory.GetFileSystemEntries(Root), Is.Empty, "no folder or file was created, the cache folder neither");

            //a session that knows no cache folder says so in the shared owner's word
            var NoCache = new InteractiveSession(new ScriptedTerminal(), typeof(InteractiveConsole).Assembly, () => DateTime.UtcNow, () => new CampertronInternalConfig { ConfigPath = Settings });
            Assert.That(Value(InteractiveConsole.Status(NoCache), "Cache folder"), Is.EqualTo(CurrentConfiguration.Unknown));
        }

        // PS-11 on the screen: the three lines as Status writes them, in the console's order, on a narrow terminal and one
        // without colors too (Status is plain text: its lines wrap under their label, and no color or control sequence is
        // needed to read them)
        [TestCase(int.MaxValue)]
        [TestCase(40)]
        [TestCase(20)]
        public void PS11_Status_WritesTheThreeFacts_AlsoOnANarrowTerminal(int Width)
        {
            var Terminal = new ScriptedTerminal(Line("1"), Line("11")) { TerminalWidth = Width };

            Assert.That(Run(Terminal), Is.EqualTo(0));

            static string Packed(string Text) => new string(Text.Where(C => !char.IsWhiteSpace(C)).ToArray());
            string Whole = Packed(Terminal.AllText);
            foreach ((string Label, string Fact) in new[]
            {
                ("Cache folder", Path.Join(Root, "CampertronCache")),
                ("Operating system", CurrentConfiguration.OperatingSystemText),
                ("Framework", CurrentConfiguration.FrameworkText)
            })
            {
                string First = Label.Split(' ')[0];
                Assert.That(Terminal.Texts.Count(T => T.StartsWith("  " + First, StringComparison.Ordinal) && T.Contains(Label.Length <= Width - 3 ? Label + ":" : First, StringComparison.Ordinal)), Is.EqualTo(1), Label + " starts one line of its own, at the labels' indent");
                Assert.That(Whole.Contains(Packed(Label + ": " + Fact), StringComparison.Ordinal), Is.True, Label + ", whole, however it is wrapped");
            }
            Assert.That(Terminal.AllText.Contains('\u001b'), Is.False, "no control sequence is written for them (an ordinal check)");
        }

        [Test]
        public void Status_WithSettings_SaysWhatIsThere_ShowsNoValueButOutputTo_AndChangesNothing()
        {
            Directory.CreateDirectory(Settings);
            File.WriteAllText(Path.Join(Settings, "General.yaml"), "# " + Sentinel + "-general\noutputTo: Email\nrefreshRidbDataDayInterval: 4321\n");
            File.WriteAllText(Path.Join(Settings, "Email.yaml"), "smtpServer: smtp." + Sentinel + ".example\nsmtpPassword: " + Sentinel + "-password\n");
            File.WriteAllText(Path.Join(Settings, "Ntfy.yaml"), "enabled: true\nserver: https://ntfy.example\ntopic: " + Sentinel + "-topic\n");
            File.WriteAllText(Path.Join(Settings, "Web.yaml"), "networkListening: false\n");
            File.WriteAllText(Path.Join(Settings, "Web.password"), Sentinel + "-web-password-record");
            File.WriteAllText(Path.Join(Settings, "Watchman " + Sentinel + ".yaml"), "displayName: " + Sentinel + "-search\n");
            File.WriteAllText(Path.Join(Settings, "Zion.yaml"), "displayName: Zion\n");
            File.WriteAllText(Path.Join(Settings, "RecreationDotOrg.db"), "not opened");
            File.WriteAllText(Path.Join(Settings, "Camp.History"), Sentinel + "-history");
            List<string> Before = Snapshot(Settings);

            var Terminal = new ScriptedTerminal(Line("1"), Line("11"));
            int Code = Run(Terminal);
            List<(string Label, string Value)> Facts = InteractiveConsole.Status(Session(new ScriptedTerminal()));

            //boolean checks first: a failure must not print a secret
            Assert.That(Terminal.AllText.Contains(Sentinel) || Facts.Any(F => F.Value.Contains(Sentinel)), Is.False, "no value, name or secret of a file is shown");
            Assert.That(Terminal.AllText.Contains("4321"), Is.False);
            Assert.That(Code, Is.EqualTo(0));
            Assert.That(Value(Facts, "Settings folder"), Is.EqualTo(Settings));
            Assert.That(Value(Facts, "General.yaml"), Is.EqualTo("found; outputTo: Email"));
            Assert.That(Value(Facts, "Email.yaml"), Is.EqualTo("found"));
            Assert.That(Value(Facts, "Ntfy.yaml"), Is.EqualTo("found"));
            Assert.That(Value(Facts, "Web.yaml"), Is.EqualTo("found"));
            Assert.That(Value(Facts, "Search files"), Is.EqualTo("2"));
            Assert.That(Value(Facts, "Campground data"), Is.EqualTo("prepared"));
            Assert.That(Value(Facts, "Cache folder"), Is.EqualTo(Path.Join(Root, "CampertronCache")), "D182 (PS-11): the path, as View Config shows it; nothing of it is opened");
            Assert.That(Terminal.Texts, Does.Contain("  General.yaml: found; outputTo: Email"));
            Assert.That(Terminal.OfKind(HeadingKind), Does.Contain("Status (read only: nothing is changed)"));
            Assert.That(Snapshot(Settings).SequenceEqual(Before), Is.True, "nothing was created, changed or deleted");
        }

        [TestCase("outputTo: [Console\n")]
        [TestCase("outputTo: Sometimes\n")]
        [TestCase("outputTo: Console\nsearchBy: DaysOut\n")]
        [TestCase("")]
        public void Status_AGeneralYamlAStartCantUse_IsFoundButUnusable_WithoutItsProblemsText(string Text)
        {
            Directory.CreateDirectory(Settings);
            File.WriteAllText(Path.Join(Settings, "General.yaml"), Text);

            List<(string Label, string Value)> Facts = InteractiveConsole.Status(Session(new ScriptedTerminal()));

            Assert.That(Value(Facts, "General.yaml"), Is.EqualTo("found, but it can't be used as it is: a start stops with its problem"));
            Assert.That(File.ReadAllText(Path.Join(Settings, "General.yaml")), Is.EqualTo(Text), "never rewritten");
        }

        private static List<string> Snapshot(string Folder) =>
            Directory.GetFileSystemEntries(Folder, "*", SearchOption.AllDirectories)
                .Select(P => Path.GetFileName(P) + " " + new FileInfo(P).Length + " " + File.GetLastWriteTimeUtc(P).Ticks + " " + System.Convert.ToHexString(File.ReadAllBytes(P)))
                .OrderBy(P => P, StringComparer.Ordinal).ToList();

        [Test]
        public void TheFolders_AreFoundWhereEveryStartFindsThem_WithoutCreatingThem()
        {
            Environment.SetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER", null);
            Environment.SetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINERS", null);
            string Local = Path.Join(Root, "local");
            Directory.CreateDirectory(Local);
            Load.LocalApplicationDataLookup = () => Local;

            CampertronInternalConfig Found = Load.FolderLocations();
            Assert.That(Directory.GetFileSystemEntries(Local), Is.Empty, "nothing created");
            CampertronInternalConfig Started = Load.GetFolders();

            Assert.That(Found.ConfigPath, Is.EqualTo(Started.ConfigPath));
            Assert.That(Found.CachePath, Is.EqualTo(Started.CachePath));
            Assert.That(Found.ContainerMode, Is.False);
            Assert.That(Found.ConfigPath, Is.EqualTo(Path.Join(Local, "CampertronConfig")));

            Environment.SetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER", "true");
            CampertronInternalConfig Container = Load.FolderLocations();
            Assert.That((Container.ConfigPath, Container.CachePath, Container.ContainerMode), Is.EqualTo(("/config", "/cache", true)));
        }

        // ---- the console's terminal: ConsoleUi's streams, scripted keys ----

        private static ConsoleKeyInfo Key(char C) => new ConsoleKeyInfo(C, C == '\r' ? ConsoleKey.Enter : ConsoleKey.NoName, false, false, false);

        private static Func<ConsoleKeyInfo?> Keys(string Typed)
        {
            var Queue = new Queue<char>(Typed);
            return () => Queue.Count > 0 ? Key(Queue.Dequeue()) : null;
        }

        private static ConsoleUi.Capabilities Terminal_(bool Color) =>
            new ConsoleUi.Capabilities { OutputIsTerminal = true, InputIsTerminal = true, ErrorIsTerminal = true, ControlSequences = Color, Color = Color, Width = 80 };

        [Test]
        public void OnTheConsole_WithoutColor_NothingButPlainText_IsWritten()
        {
            ConsoleUi.Current = Terminal_(false);
            ConsoleUi.ApplyColor = Color => Out.Write("\u001b[COLOR]");
            var Terminal = new ConsoleTerminal(ConsoleUi.Current, Keys("1\r9\r\u001b10\r"), () => false, V => { });

            int Code = InteractiveConsole.Run(Session(Terminal));

            Assert.That(Code, Is.EqualTo(0));
            string Written = Out.ToString();
            Assert.That(Written.Contains('\u001b'), Is.False, "no escape sequence: no color, no cursor movement, no clearing (an ordinal check)");
            Assert.That(Written.Where(C => char.IsControl(C) && C != '\r' && C != '\n'), Is.Empty);
            Assert.That(Written, Does.Contain("Choose a number from 1 to 11: 1" + Environment.NewLine), "the answer is written back after its question");
            Assert.That(Written, Does.Contain("Status (read only: nothing is changed)"));
            Assert.That(Written, Does.Contain("There is nothing to cancel here. Choose Exit to leave."));
            Assert.That(Err.ToString(), Is.Empty);
        }

        [Test]
        public void OnTheConsole_WithColor_OnlyHeadingsAreColored_AndEveryColorIsReset()
        {
            ConsoleUi.Current = Terminal_(true);
            var Colors = new List<string>();
            ConsoleUi.ApplyColor = Color => Colors.Add(Color?.ToString() ?? "reset");
            var Terminal = new ConsoleTerminal(ConsoleUi.Current, Keys("11\r"), () => false, V => { });

            Assert.That(InteractiveConsole.Run(Session(Terminal)), Is.EqualTo(0));
            //since D130: the branding first, in the no-argument menu's logo color
            Assert.That(Colors, Is.EqualTo(new[] { "DarkGreen", "reset", "Green", "reset", "Green", "reset" }), "the branding, the title and Main menu");
        }

        // ---- the screen and the branding on the console itself (since D130, PT1's console findings) ----

        [Test]
        public void OnATerminalThatUnderstandsControlSequences_EachNewScreenStartsCleared_ByTheOneSequence()
        {
            ConsoleUi.Current = Terminal_(true);
            ConsoleUi.ApplyColor = Color => { };
            //Status, Enter at "Press Enter to continue.", Exit
            var Terminal = new ConsoleTerminal(ConsoleUi.Current, Keys("1\r\r11\r"), () => false, V => { });

            Assert.That(InteractiveConsole.Run(Session(Terminal)), Is.EqualTo(0));
            string Written = Out.ToString();
            Assert.That(Written, Does.StartWith(ConsoleUi.ClearSequence), "cleared before the first screen");
            Assert.That(Written.Split(ConsoleUi.ClearSequence).Length - 1, Is.EqualTo(3), "the main menu, Status, the main menu again");
            Assert.That(Written.IndexOf(InteractiveWording.PressEnter, StringComparison.Ordinal), Is.LessThan(Written.LastIndexOf(ConsoleUi.ClearSequence, StringComparison.Ordinal)),
                "the status read before the main menu clears it");
            Assert.That(Written.Replace(ConsoleUi.ClearSequence, string.Empty).Contains('\u001b'), Is.False, "no other control sequence");
        }

        [Test]
        public void OnATerminalWithoutControlSequences_NothingIsCleared_AndEachNewScreenFollowsBelow()
        {
            ConsoleUi.Current = Terminal_(false);
            var Terminal = new ConsoleTerminal(ConsoleUi.Current, Keys("1\r\r11\r"), () => false, V => { });

            Assert.That(InteractiveConsole.Run(Session(Terminal)), Is.EqualTo(0));
            Assert.That(Out.ToString().Contains('\u001b'), Is.False, "not one control sequence (a dumb terminal, or no TERM)");
            Assert.That(Out.ToString(), Does.Contain(InteractiveWording.PressEnter));
        }

        [TestCase(false, true, true)]
        [TestCase(true, false, true)]
        [TestCase(true, true, false)]
        public void TheOneWayToClear_WritesNothing_ForRedirectedOutputOrInputOrATerminalWithoutControlSequences(bool OutputIsTerminal, bool InputIsTerminal, bool ControlSequences)
        {
            var Caps = new ConsoleUi.Capabilities { OutputIsTerminal = OutputIsTerminal, InputIsTerminal = InputIsTerminal, ControlSequences = ControlSequences };
            Assert.That(ConsoleUi.ClearVisibleScreen(Caps), Is.False);
            Assert.That(Out.ToString(), Is.Empty);
            Assert.That(ConsoleUi.ClearVisibleScreen(Terminal_(true)), Is.True, "and a terminal that has them gets exactly the sequence");
            Assert.That(Out.ToString(), Is.EqualTo(ConsoleUi.ClearSequence));
        }

        [TestCase(120, "full")]
        [TestCase(58, "full")]
        [TestCase(57, "compact")]
        [TestCase(40, "compact")]
        [TestCase(20, "compact")]
        public void TheBranding_FollowsTheTerminalsWidth_NeverWrappedOrCut(int Columns, string Kind)
        {
            var Terminal = new ConsoleTerminal(Terminal_(false), Keys(""), () => false, V => { }, WindowWidth: () => Columns);

            IReadOnlyList<string> Lines = InteractiveBranding.For(Terminal);
            Assert.That(Lines, Is.EqualTo(Kind == "full" ? CampertronLibrary.function.Base.Menu.LogoLines : new[] { InteractiveBranding.Compact }));
            Assert.That(Lines.Select(L => L.Length), Has.All.LessThanOrEqualTo(Columns));
        }

        [Test]
        public void TheBranding_IsThePlainName_WhereTheWidthIsNotKnown_AndAResizeIsFollowed()
        {
            //the width found at the start was the default (not the terminal's), and the window gives nothing usable
            Assert.That(InteractiveBranding.For(new ConsoleTerminal(Terminal_(false), Keys(""), () => false, V => { })), Is.EqualTo(new[] { InteractiveBranding.Plain }));
            Assert.That(InteractiveBranding.For(new ConsoleTerminal(Terminal_(false), Keys(""), () => false, V => { }, WindowWidth: () => throw new IOException("no window"))),
                Is.EqualTo(new[] { InteractiveBranding.Plain }), "a width that can't be read is no crash");
            Assert.That(InteractiveBranding.For(new ConsoleTerminal(Terminal_(false), Keys(""), () => false, V => { }, WindowWidth: () => 0)), Is.EqualTo(new[] { InteractiveBranding.Plain }));
            int Columns = 100;
            var Resized = new ConsoleTerminal(Terminal_(false), Keys(""), () => false, V => { }, WindowWidth: () => Columns);
            Assert.That(InteractiveBranding.For(Resized), Is.EqualTo(CampertronLibrary.function.Base.Menu.LogoLines));
            Columns = 40;
            Assert.That(InteractiveBranding.For(Resized), Is.EqualTo(new[] { InteractiveBranding.Compact }), "the next screen follows the new width");
            Assert.That(Resized.Width, Is.EqualTo(40), "and lines are wrapped at it");
        }

        [Test]
        public void OnTheConsole_ASecret_IsNeverWrittenToTheTerminal()
        {
            ConsoleUi.Current = Terminal_(false);
            var Terminal = new ConsoleTerminal(ConsoleUi.Current, Keys(Sentinel + "x\b\r"), () => false, V => { });

            PromptResult<SecretText> Result = new InteractivePrompts(Terminal).Secret("Token");

            //boolean checks only: a failure must not print the secret
            Assert.That(Out.ToString().Contains(Sentinel) || Err.ToString().Contains(Sentinel), Is.False, "the secret reached neither stream");
            Assert.That(Out.ToString() == "Token (not shown as you type): " + Environment.NewLine, Is.True, "the question and the line break, nothing else");
            Assert.That(Result.Value!.Reveal() == Sentinel, Is.True);
        }

        [Test]
        public void OnTheConsole_TheInputEnding_EndsTheConsole()
        {
            ConsoleUi.Current = Terminal_(false);
            var Terminal = new ConsoleTerminal(ConsoleUi.Current, Keys(""), () => false, V => { });

            Assert.That(InteractiveConsole.Run(Session(Terminal)), Is.EqualTo(0));
            Assert.That(Out.ToString(), Does.EndWith("The input ended, so the interactive console ended." + Environment.NewLine));
        }

        // the keys by name: a test case's name holds no control character (the test adapter would drop the case)
        [TestCase("Exit", 0)]
        [TestCase("CtrlC", 130)]
        [TestCase("EscThenCtrlD", 0)]
        [TestCase("InputEnded", 0)]
        [TestCase("TerminalGone", 0)]
        [TestCase("FAIL", 1)]
        public void OnTheConsole_CtrlCIsAKey_OnlyWhileAnAnswerIsRead_AndIsRestoredAfterEveryEnd(string Typed, int Expected)
        {
            ConsoleUi.Current = Terminal_(false);
            bool ControlCAsInput = false;
            var Seen = new List<bool>();
            string Keys_ = Typed switch { "Exit" => "4\r", "CtrlC" => "\u0003", "EscThenCtrlD" => "\u001b\u0004", _ => string.Empty };
            var Queue = new Queue<char>(Keys_);
            Func<ConsoleKeyInfo?> Next = () =>
            {
                Seen.Add(ControlCAsInput);
                if (Typed == "TerminalGone")
                {
                    throw new IOException("the terminal is gone");
                }
                if (Typed == "FAIL")
                {
                    throw new InvalidOperationException("the read failed");
                }
                return Queue.Count > 0 ? Key(Queue.Dequeue()) : null;
            };
            var Terminal = new ConsoleTerminal(ConsoleUi.Current, Next, () => ControlCAsInput, V => ControlCAsInput = V);

            Assert.That(InteractiveConsole.Run(Session(Terminal)), Is.EqualTo(Expected));
            Assert.That(Seen, Is.Not.Empty);
            Assert.That(Seen, Has.All.True, "every key is read with Ctrl+C as a key");
            Assert.That(ControlCAsInput, Is.False, "and Ctrl+C is as it was after the read, however it ended");
        }

        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public void WithoutATerminal_TheInteractiveConsoleIsRefused_WithExitCode1_HavingReadNothing(bool OutputRedirected, bool InputRedirected)
        {
            ConsoleUi.Current = ConsoleUi.Detect(OutputRedirected, InputRedirected, true, null, "xterm", false, () => 80);
            Load.LocalApplicationDataLookup = () => throw new AssertionException("the folders were looked up");

            int Code = InteractiveConsole.RunInTerminal(typeof(InteractiveConsole).Assembly);

            Assert.That(Code, Is.EqualTo(InteractiveConsole.ExitCodeRefused));
            Assert.That(Out.ToString(), Is.Empty);
            Assert.That(Err.ToString().Replace(Environment.NewLine, "\n"), Is.EqualTo("Error: the interactive console needs an interactive terminal. Start CampertronConsole in a terminal, without redirecting its input or output.\n"));
        }

        // ---- what the interactive console's code can reach ----

        private static List<string> Reached()
        {
            var Called = new List<string>();
            foreach (Type T in typeof(InteractiveConsole).Assembly.GetTypes().Where(T => T.Namespace == typeof(InteractiveConsole).Namespace))
            {
                const BindingFlags Declared = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                foreach (MethodBase Method in T.GetMethods(Declared).Cast<MethodBase>().Concat(T.GetConstructors(Declared)))
                {
                    Called.AddRange(YamlDocumentPreservationTests.ReferencedMembers(Method).Select(M => ((M as Type)?.FullName ?? M.DeclaringType?.FullName ?? "?") + "::" + M.Name));
                }
            }
            return Called.Distinct().ToList();
        }

        // since v0.4.0's phase 11 (D127) the console's own code reaches its monitoring only through the session's host's end
        // (InteractiveMonitoringHost.End: its every end stops the monitoring) and the session's shared hold after a block;
        // nothing of the monitoring's service, controller or lock itself
        [Test]
        public void TheInteractiveConsole_ReachesNoMonitoringSearchWebHostRefreshWriterOrSender_ButItsOwnMonitoringsEnd()
        {
            List<string> Called = Reached();
            //since D130 (PT1): the no-argument menu's logo (its lines only) and the first start's own preparation, which only the
            //guided setup's first setup calls, after the user's y (InteractiveSession.SetUp)
            string[] Allowed = { "CampertronLibrary.function.Forms.BlockHold::.ctor", "CampertronLibrary.function.Base.Menu::LogoLines", "CampertronLibrary.function.Base.Menu::get_LogoLines",
                "CampertronLibrary.function.RecDotOrg.data.Load::GetConfig" };
            string[] Forbidden =
            {
                "CampertronLibrary.function.RecDotOrg.monitoring.", "CampertronLibrary.function.RecDotOrg.search.", "CampertronLibrary.function.RecDotOrg.api.",
                "CampertronLibrary.function.Forms.", "CampertronLibrary.function.WebAccess.", "CampertronWeb.",
                "CampertronLibrary.function.Base.ConfigFileReplace", "CampertronLibrary.function.Base.ConfigEditSession", "CampertronLibrary.function.Base.TestNotification",
                "CampertronLibrary.function.Base.SmtpPassword", "CampertronLibrary.function.Base.NtfyToken", "CampertronLibrary.function.Base.NtfyPublisher",
                "CampertronLibrary.function.Base.SecretFile", "CampertronLibrary.function.Base.Menu", "CampertronLibrary.function.Base.Yaml::",
                "CampertronLibrary.function.Base.NtfyTopic", "CampertronLibrary.function.Base.NtfyEndpoint", "CampertronLibrary.function.Base.Notifications",
                "CampertronLibrary.function.Base.ConsoleResults", "CampertronLibrary.function.Base.ResultsHtml", "CampertronLibrary.function.Base.ResultsEmail",
                "CampertronLibrary.function.Base.CampsiteConfig",
                "CampertronLibrary.function.RecDotOrg.data.Load::GetConfig", "CampertronLibrary.function.RecDotOrg.data.Load::GetFolders",
                "CampertronLibrary.function.RecDotOrg.data.Load::RunConsole", "CampertronLibrary.function.RecDotOrg.data.Load::DbExistsCheck",
                "CampertronLibrary.function.RecDotOrg.data.Load::PrepareDatabase", "CampertronLibrary.function.RecDotOrg.data.RefreshRidbRecreationData",
                "CampertronLibrary.function.RecDotOrg.data.RidbRefreshService", "CampertronLibrary.function.RecDotOrg.data.Cache",
                "System.IO.File::Write", "System.IO.File::Create", "System.IO.File::Delete", "System.IO.File::Move", "System.IO.File::Copy", "System.IO.File::Open",
                "System.IO.File::Append", "System.IO.File::Replace", "System.IO.Directory::Create", "System.IO.Directory::Delete", "System.IO.Directory::Move",
                "System.IO.FileStream", "System.IO.StreamWriter", "System.Diagnostics.Process", "System.Net.", "System.Environment::Exit", "System.Environment::GetEnvironmentVariable"
            };
            Assert.That(Called.Where(C => Forbidden.Any(F => C.StartsWith(F, StringComparison.Ordinal)) && !Allowed.Contains(C)), Is.Empty);
            //and the scan sees what it does reach
            Assert.That(Called, Does.Contain("CampertronLibrary.function.Interactive.Monitoring.InteractiveMonitoringHost::End"));
            Assert.That(Called, Does.Contain("CampertronLibrary.function.Base.CurrentConfiguration::ReadGeneral"));
            Assert.That(Called, Does.Contain("CampertronLibrary.function.RecDotOrg.data.Load::FolderLocations"));
            Assert.That(Called, Does.Contain("CampertronLibrary.function.RecDotOrg.data.Load::DbExists"));
            Assert.That(Called, Does.Contain("System.Console::ReadKey"));
            Assert.That(Called, Does.Contain("CampertronLibrary.function.Base.ConsoleUi::Echo"));
        }

        [Test]
        public void TheInteractiveConsole_MovesTheCursorOnlyForTheChoiceMarker_AndClearsOnlyThroughTheOneScreenCapability()
        {
            List<string> Called = Reached();
            string[] Screen =
            {
                "System.Console::SetCursorPosition", "System.Console::GetCursorPosition", "System.Console::get_CursorTop", "System.Console::set_CursorTop",
                "System.Console::get_CursorLeft", "System.Console::set_CursorLeft", "System.Console::Clear", "System.Console::set_CursorVisible",
                "System.Console::set_Title", "System.Console::get_BufferHeight",
                "CampertronLibrary.function.Base.ConsoleUi::ClearScreen", "CampertronLibrary.function.Base.ConsoleUi::HideCursor", "CampertronLibrary.function.Base.ConsoleUi::WaitForKey"
            };
            Assert.That(Called.Where(C => Screen.Contains(C)), Is.Empty);
            //since v0.4.0's phase 19a (D141): the choice marker's relative moves are its one cursor movement, and the terminal's
            //rows are read only to judge whether a choice fits on the screen (InteractiveChoiceMarker.Fits)
            Assert.That(Called, Does.Contain("CampertronLibrary.function.Base.ConsoleUi::OverwriteRowAbove"));
            Assert.That(Called, Does.Contain("System.Console::get_WindowHeight"));
            //since D130 (PT1): the screen is cleared only by the one capability (a terminal that understands control sequences)
            Assert.That(Called, Does.Contain("CampertronLibrary.function.Base.ConsoleUi::ClearVisibleScreen"));
            Assert.That(StringLiteralsOfTheNamespace().Where(S => S.Contains('\u001b')), Is.Empty, "no escape sequence in its words");
        }

        [Test]
        public void TheCommandLine_IsDecidedFromTheArgumentsAlone_NeverFromATerminal()
        {
            MethodBase Parse = typeof(ConsoleArguments).GetMethod(nameof(ConsoleArguments.Parse))!;
            List<string> Called = YamlDocumentPreservationTests.ReferencedMembers(Parse).Select(M => (M.DeclaringType?.FullName ?? "?") + "::" + M.Name).ToList();

            Assert.That(Called.Where(C => C.StartsWith("System.Console", StringComparison.Ordinal) || C.StartsWith("CampertronLibrary.function.Base.ConsoleUi", StringComparison.Ordinal)
                || C.StartsWith("System.Environment", StringComparison.Ordinal) || C.StartsWith("System.IO.", StringComparison.Ordinal)), Is.Empty);
        }

        private static List<string> StringLiteralsOfTheNamespace()
        {
            var Literals = new List<string>();
            const BindingFlags Declared = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (Type T in typeof(InteractiveConsole).Assembly.GetTypes().Where(T => T.Namespace == typeof(InteractiveConsole).Namespace))
            {
                foreach (MethodBase Method in T.GetMethods(Declared).Cast<MethodBase>().Concat(T.GetConstructors(Declared)))
                {
                    Literals.AddRange(ConsoleStartContractTests.StringLiterals(Method));
                }
                Literals.AddRange(T.GetFields(Declared).Where(F => F.IsLiteral && F.FieldType == typeof(string)).Select(F => (string)F.GetRawConstantValue()!));
            }
            return Literals;
        }
    }
}
