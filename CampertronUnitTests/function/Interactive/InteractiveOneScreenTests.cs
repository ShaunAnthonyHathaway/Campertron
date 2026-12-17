using System.Text.RegularExpressions;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Interactive;
using CampertronLibrary.function.Interactive.Settings;
using static CampertronUnitTests.function.Interactive.ScreenSession;
using RW = CampertronLibrary.function.Forms.ResultsWording;
using W = CampertronLibrary.function.Interactive.Results.InteractiveResultsWording;

namespace CampertronUnitTests.function.Interactive
{
    // The maintainer's finding on candidate #242 (decision D191): in Results, Start search with the cache folder missing said why
    // ("The cache folder does not exist yet, ...") and then wrote the whole Results screen again below it, one more copy after each
    // try. The cause was shared: a screen's next round after one of its actions went on below the last (D130, kept by D158 for an
    // action whose output must stay readable), and a choice asked again after an answer it could not use wrote its choices again
    // below. Now, where the terminal can draw a screen again, each round is drawn whole on a cleared screen with what its last
    // action said kept on it, right before its question, and a question asked again draws its screen again; elsewhere every
    // round goes on below exactly as before. Judged on the real terminal (ConsoleTerminal) by what a VirtualTerminal shows.
    [NonParallelizable]
    public class InteractiveOneScreenTests
    {
        private string Root = string.Empty;
        private string Settings => Path.Join(Root, "CampertronConfig");
        // never created: the maintainer's case
        private string Cache => Path.Join(Root, "CampertronCache");

        [SetUp]
        public void Setup()
        {
            Root = Path.Join(Path.GetTempPath(), "CampertronOneScreenTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Settings);
            File.WriteAllText(Path.Join(Settings, "General.yaml"), "# my general settings\noutputTo: Console\nrefreshRidbDataDayInterval: 30\nautoRefresh: false\n");
            File.WriteAllText(Path.Join(Settings, "Trip.yaml"), "displayName: Trip\nautoRun: true\ncampgroundID: '232447'\nsearchBy: DaysOut\nsearchValue: 7\ntotalHumans: 2\nconsecutiveDays: 1\n"
                + "showMonday: true\nshowTuesday: true\nshowWednesday: true\nshowThursday: true\nshowFriday: true\nshowSaturday: true\nshowSunday: true\n");
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(Root))
            {
                Directory.Delete(Root, true);
            }
        }

        private const string Missing = W.CacheFolderMissing;
        private const string Start = "Start search";

        // the maintainer's sequence: Results, then Start search with the cache folder missing, Times times; then Back and Exit
        private static List<Step> TheSequence(int Times, bool ByArrows = false)
        {
            var Steps = new List<Step> { Pick(W.Results, "Results") };
            for (int N = 1; N <= Times; N++)
            {
                Steps.Add(ByArrows ? Arrow(Start, false, "Start " + N) : Pick(Start, "Start " + N));
            }
            Steps.Add(Pick(InteractiveSettingsWording.BackToMainMenu, "Back"));
            Steps.Add(Pick(InteractiveWording.Exit, "Exit"));
            return Steps;
        }

        // the Results screen as one drawing shows it: its title once, its question's heading once, its one menu with Start
        // search at 2 (one search file), and the search file still chosen
        private static void AssertOneResultsScreen(Shot S, string At)
        {
            string Words_ = Words(S.Drawing);
            AssertOneCopy(S, At);
            Assert.That(Times(Words_, W.ResultsTitle), Is.EqualTo(1), At + ": the title once");
            Assert.That(S.Drawing.Count(R => R.Trim() == RW.RunHeading), Is.EqualTo(1), At + ": the question's heading once");
            Assert.That(Menus(S.Drawing), Has.Count.EqualTo(1), At + ": one menu");
            Assert.That(Menus(S.Drawing)[0], Does.Contain("  2. " + Start), At + ": Start search at 2");
            Assert.That(Times(Words_, W.ChosenCount(1, 1)), Is.EqualTo(1), At + ": the search file still chosen");
            Assert.That(S.CursorRow, Does.StartWith("Choose a number from 1 to 6:"), At + ": the question waits for its answer");
        }

        [Test]
        public void D191_Results_StartSearchWithTheCacheFolderMissing_TheErrorStaysOnOneResultsScreen_TheChoiceIsKept_AndBackWorks()
        {
            using var Session = new ScreenSession(80, 24, TheSequence(3));
            Assert.That(Session.Terminal.CanRedraw, Is.True);
            int Before = 0;

            Assert.That(Session.Run(Settings, Cache), Is.Zero);
            Assert.That(Session.Screen.Unexpected, Is.Empty, "only what a terminal understands");
            Shot Arrived = Session.At("Start 1");
            AssertOneResultsScreen(Arrived, "arriving");
            Assert.That(Words(Arrived.Drawing), Does.Not.Contain(Missing), "nothing said yet");
            for (int N = 1; N <= 3; N++)
            {
                Shot After = N < 3 ? Session.At("Start " + (N + 1)) : Session.At("Back");
                string At = "after Start search " + N;
                AssertOneResultsScreen(After, At);
                Assert.That(Times(Words(After.Drawing), Missing), Is.EqualTo(1), At + ": the error once on the screen");
                Assert.That(Times(Words(After.Visible), Missing), Is.EqualTo(1), At + ": and visible, not scrolled off");
                Assert.That(After.Clears, Is.EqualTo(Arrived.Clears + N), At + ": one clear for each try, nothing else");
                //a screen taller than the terminal scrolls its own top off, the same rows each time: nothing more accumulates
                int Scrolled = After.ScrolledOff - (N == 1 ? Arrived.ScrolledOff : Session.At("Start " + N).ScrolledOff);
                if (N > 1)
                {
                    Assert.That(Scrolled, Is.EqualTo(Before), At + ": the same rows scrolled as the try before");
                }
                Before = Scrolled;
                //right before the question: after the screen's state, before its question's heading
                int Error = After.Drawing.FindIndex(R => R.StartsWith(Missing.Substring(0, 30), StringComparison.Ordinal));
                int Question = After.Drawing.FindIndex(R => R.Trim() == RW.RunHeading);
                int Chosen = After.Drawing.FindIndex(R => R.Contains(W.ChosenCount(1, 1), StringComparison.Ordinal));
                Assert.That(Error, Is.GreaterThan(Chosen).And.LessThan(Question), At + ": the error between the state and the question");
            }
            Shot Back = Session.At("Exit");
            AssertOneCopy(Back, "Back");
            Assert.That(Words(Back.Drawing), Does.Contain(InteractiveWording.MainMenu).And.Not.Contain(W.ResultsTitle), "Back: the main menu, on a screen of its own");
            Assert.That(Words(Back.Drawing), Does.Not.Contain(InteractiveWording.PressEnter), "nothing was left to read");
            Assert.That(Directory.Exists(Cache), Is.False, "nothing created");
        }

        // the same failure again and again: never one more copy, nothing pushed into the scrollback
        [Test]
        public void D191_Results_TheSameFailureTenTimes_NeverAccumulates()
        {
            //a terminal tall enough for the Results screen: not one row ever pushed above it
            using var Session = new ScreenSession(80, 50, TheSequence(10));
            Assert.That(Session.Run(Settings, Cache), Is.Zero);
            List<Shot> Rounds = Session.Shots.Where(S => S.Step.StartsWith("Start ", StringComparison.Ordinal) || S.Step == "Back").ToList();
            Assert.That(Rounds, Has.Count.EqualTo(11));
            foreach (Shot S in Rounds.Skip(1))
            {
                AssertOneResultsScreen(S, S.Step);
                Assert.That(Times(Words(S.Drawing), Missing), Is.EqualTo(1), S.Step);
                Assert.That(S.Drawing, Has.Count.EqualTo(Rounds[1].Drawing.Count), S.Step + ": the same drawing each time");
            }
            Assert.That(Session.Screen.ScrolledOff, Is.Empty, "no row ever pushed above the screen");
        }

        // the choice by the arrows gives the very same screens as its number typed
        [Test]
        public void D191_Results_StartSearchByTheArrows_DrawsTheSameScreens_AsItsNumber()
        {
            List<List<string>> ScreensOf(bool Arrows)
            {
                using var Session = new ScreenSession(80, 24, TheSequence(2, Arrows));
                Assert.That(Session.Run(Settings, Cache), Is.Zero);
                return Session.Shots.Select(S => S.Visible.Select(R => R.StartsWith("> ", StringComparison.Ordinal) ? "  " + R.Substring(2) : R).ToList()).ToList();
            }
            List<List<string>> ByNumber = ScreensOf(false);
            List<List<string>> ByArrows = ScreensOf(true);
            Assert.That(ByArrows, Has.Count.EqualTo(ByNumber.Count));
            for (int At = 0; At < ByNumber.Count; At++)
            {
                Assert.That(ByArrows[At], Is.EqualTo(ByNumber[At]), "screen " + At);
            }
        }

        // a narrow terminal, the least width the console draws on, and NO_COLOR: the same one screen, nothing wider than it,
        // and with NO_COLOR not one color sequence
        [TestCase(40, 24, null, TestName = "D191_Results_OnAFortyColumnTerminal_StaysOneScreen")]
        [TestCase(20, 40, null, TestName = "D191_Results_OnATwentyColumnTerminal_StaysOneScreen")]
        [TestCase(80, 24, "1", TestName = "D191_Results_WithNO_COLOR_StaysOneScreen_WithoutAColorSequence")]
        public void D191_Results_NarrowOrWithoutColor(int Columns, int Rows, string? NoColor)
        {
            using var Session = new ScreenSession(Columns, Rows, TheSequence(2), NoColor: NoColor);
            Assert.That(Session.Terminal.CanRedraw, Is.True);
            Assert.That(Session.Run(Settings, Cache), Is.Zero);
            Assert.That(Session.Screen.Unexpected, Is.Empty);
            foreach (Shot S in new[] { Session.At("Start 2"), Session.At("Back") })
            {
                AssertOneCopy(S, S.Step);
                Assert.That(Times(Words(S.Drawing), Missing), Is.EqualTo(1), S.Step + ": the error once");
                Assert.That(Times(Words(S.Drawing), RW.RunHeading), Is.EqualTo(1), S.Step + ": the question once");
                Assert.That(S.Drawing.All(R => R.Length <= Columns), Is.True, S.Step + ": nothing wider than the terminal");
            }
            if (NoColor != null)
            {
                Assert.That(Session.Screen.ColorSequences, Is.Zero, "NO_COLOR: not one color sequence");
            }
            else
            {
                Assert.That(Session.Screen.ColorSequences, Is.GreaterThan(0), "colors where the terminal shows them");
            }
        }

        // a terminal so short that the error would take more than half of it: "Press Enter to continue." under the error first
        // (read where it was said), then the Results screen drawn without it, one copy
        [Test]
        public void D191_Results_OnAShortTerminal_ALongErrorIsReadFirst_ThenTheScreenIsDrawnWithoutIt()
        {
            var Steps = new List<Step> { Pick(W.Results, "Results"), Pick(Start, "Start"), Type("\r", "Continue"), Pick(InteractiveSettingsWording.BackToMainMenu, "Back"), Pick(InteractiveWording.Exit, "Exit") };
            using var Session = new ScreenSession(30, 8, Steps);
            Assert.That(Session.Run(Settings, Cache), Is.Zero);
            Shot Read = Session.At("Continue");
            Assert.That(Read.CursorRow, Is.EqualTo(InteractiveWording.PressEnter), "asked to continue");
            Assert.That(Words(Read.Visible), Does.Contain("creates it."), "the error's end on the screen above it");
            Shot After = Session.At("Back");
            AssertOneCopy(After, "after it");
            Assert.That(Words(After.Drawing), Does.Not.Contain(Missing.Substring(0, 20)), "drawn without it");
            Assert.That(After.Clears, Is.EqualTo(Read.Clears + 1), "one clear");
        }

        // where the terminal can't draw a screen again, every round goes on below exactly as before D191: with TERM=dumb, without
        // TERM and with the output redirected not one control sequence; with a size it does not tell, the arrival's clear only
        [TestCase("dumb", false, true, TestName = "D191_Results_WithTERM_dumb_GoesOnBelow_WithNoControlSequence")]
        [TestCase(null, false, true, TestName = "D191_Results_WithoutTERM_GoesOnBelow_WithNoControlSequence")]
        [TestCase("xterm-256color", true, true, TestName = "D191_Results_WithTheOutputRedirected_GoesOnBelow_WithNoControlSequence")]
        [TestCase("xterm-256color", false, false, TestName = "D191_Results_OnATerminalThatDoesNotTellItsSize_GoesOnBelow")]
        public void D191_Results_WhereTheTerminalCantDrawAgain(string? Term, bool Redirected, bool Reported)
        {
            using var Session = new ScreenSession(80, 200, TheSequence(3), Term: Term, OutputRedirected: Redirected, Reported: Reported);
            Assert.That(Session.Terminal.CanRedraw, Is.False);
            Assert.That(Session.Run(Settings, Cache), Is.Zero);
            string Raw = Session.Raw;
            string Said = Regex.Replace(Raw, @"\s+", " ");
            Assert.That(Times(Said, Missing), Is.EqualTo(3), "said once for each try");
            Assert.That(Times(Raw, RW.RunHeading), Is.EqualTo(4), "four rounds of Results below each other, as before");
            Assert.That(Times(Raw, InteractiveWording.PressEnter), Is.Zero, "nothing asked: Back was an answer");
            if (Reported)
            {
                Assert.That(Raw.Contains('\u001b'), Is.False, "not one control sequence");
            }
            else
            {
                Assert.That(Times(Raw, Clear), Is.EqualTo(3), "a new screen is still entered cleared (D130): the main menu, Results, the main menu");
            }
        }

        // Esc in Results and at the main menu: one level back, one copy each; the main menu's own sentence kept on it
        [Test]
        public void D191_EscInResults_GoesBack_AndEscAtTheMainMenu_KeepsItsSentenceOnTheMainMenu()
        {
            var Steps = new List<Step>
            {
                Pick(W.Results, "Results"), Pick(Start, "Start"), Key(EscapeKey, "Esc in Results"), Key(EscapeKey, "Esc at the main menu"),
                Type("99\r", "Not a choice"), Pick(InteractiveWording.Exit, "Exit")
            };
            using var Session = new ScreenSession(80, 24, Steps);
            Assert.That(Session.Run(Settings, Cache), Is.Zero);
            Shot Main = Session.At("Esc at the main menu");
            AssertOneCopy(Main, "Esc in Results");
            Assert.That(Words(Main.Drawing), Does.Contain(InteractiveWording.MainMenu).And.Not.Contain(W.ResultsTitle));
            Shot Nothing = Session.At("Not a choice");
            AssertOneCopy(Nothing, "Esc at the main menu");
            Assert.That(Times(Words(Nothing.Drawing), InteractiveWording.NothingToCancel), Is.EqualTo(1), "its sentence once, on the main menu drawn again");
            Assert.That(Nothing.Clears, Is.EqualTo(Main.Clears + 1));
            Shot Again = Session.At("Exit");
            AssertOneCopy(Again, "a number that is not a choice");
            Assert.That(Times(Words(Again.Drawing), InteractiveWording.NotAChoice(11)), Is.EqualTo(1), "why it is asked again, once");
            Assert.That(Words(Again.Drawing), Does.Not.Contain(InteractiveWording.NothingToCancel), "the sentence before it is gone with its answer");
            Assert.That(Words(Again.Visible), Does.Contain(InteractiveWording.MainMenu), "the logo and the main menu still on the screen");
        }

        // ---- every menu: one current screen, whatever was answered ----

        private const string Nope = "That is not one of the choices. Type a number from 1 to ";
        private static Step Esc(string Name) => Key(EscapeKey, Name);
        private static Step Enter(string Name) => Type("\r", Name);

        // A walk through every menu of the console and the questions under them: an answer that is not a choice, Esc, Back, a
        // child screen and its return, an action that says something (done, refused or failed), the same action again, an
        // operation's questions answered wrongly twice. Each step is named for what it answers; Expect names what the screen
        // must show, once, when the next answer is asked for.
        private static List<Step> TheWalk() => new()
        {
            Esc("Esc at the main menu"),
            Pick(InteractiveWording.Status, "Status"), Enter("Status read"),
            Type("99\r", "Not a choice at the main menu"),
            Pick("Notifications"), Type("99\r", "Not a choice in Notifications"), Pick("Email"), Type("99\r", "Not a choice in Email.yaml"),
            Pick("Back to Notifications"), Pick("Pushover"), Type("99\r", "Not a choice in Pushover.yaml"), Pick("Back to Notifications", "Pushover back"),
            Pick(InteractiveSettingsWording.BackToMainMenu, "Notifications back"),
            Pick("Settings"), Pick("General settings"), Type("99\r", "Not a choice in General.yaml"), Pick("Back to Settings"),
            Pick("Web UI settings"), Esc("Esc in Web.yaml"), Pick(InteractiveSettingsWording.BackToMainMenu, "Settings back"),
            Pick("Searches"), Pick("Trip.yaml"), Type("99\r", "Not a choice in Trip.yaml"), Pick("Back to Searches"),
            Pick("Look for changes on disk"), Pick("Look for changes on disk", "Look again"), Pick(InteractiveSettingsWording.BackToMainMenu, "Searches back"),
            Pick("Campgrounds"), Pick("Look up a campground"), Enter("Lookup read"), Pick("Campground data status"),
            IfContinue("Status read first where it does not fit"), Pick("Campground data status", "Status again"), IfContinue("Status read where it does not fit"),
            Pick(InteractiveSettingsWording.BackToMainMenu, "Campgrounds back"),
            Pick(W.Results, "Results"), Pick(Start, "Start 1"), Pick(Start, "Start 2"), Pick("Clear selection"), Pick(Start, "Start none"),
            Pick(InteractiveSettingsWording.BackToMainMenu, "Results back"),
            Pick("Monitoring"), Pick("Start", "Monitoring start"), Esc("Esc at its confirmation"), Pick("Start", "Monitoring start again"),
            Type("n\r", "No to its confirmation"), Pick("Show the latest status"), Pick(InteractiveSettingsWording.BackToMainMenu, "Monitoring back"),
            Pick("Guided setup"), Type("99\r", "Not a choice in guided setup"), Esc("Leave guided setup"), Enter("Leaving read"),
            Pick("Export and Import"), Pick("Export settings"), Type("99\r", "Not a choice in Export"), Pick("Continue with these choices", "Export continue"),
            Type("/nonexistent-campertron-folder/a\r", "Export path 1"), Type("/nonexistent-campertron-folder/b\r", "Export path 2"), Esc("Esc at the path"),
            Esc("Esc in Export"),
            Pick("Import settings"), Type("/nonexistent-campertron-folder/a\r", "Import path 1"), Type("/nonexistent-campertron-folder/b\r", "Import path 2"),
            Esc("Esc at the package"),
            Pick("Send settings by Beam"), Pick("Continue with these choices", "Send continue"), Type("99\r", "Not a choice at the destination"),
            Pick("Another computer"), Type("not an address\r", "Address 1"), Type("nope\r", "Address 2"), Esc("Esc at the address"),
            Esc("Esc at the destination"), Esc("Esc in Send"),
            Pick("Receive settings by Beam"), Type("99\r", "Not a choice in Receive"), Pick("Back to Export and Import"),
            Pick(InteractiveSettingsWording.BackToMainMenu, "Export and Import back"),
            Pick(InteractiveWording.Help), Enter("Help read"),
            Pick(InteractiveWording.Exit),
        };

        // what the screen shows, once, as the named step is asked for (after the step before it)
        private static readonly (string At, string Shows)[] Expected =
        {
            ("Status", InteractiveWording.NothingToCancel),
            ("Status read", InteractiveWording.StatusTitle),
            ("Notifications", Nope + "11."),
            ("Email", Nope + "4."),
            ("Back to Notifications", Nope + "2."),
            ("Pushover back", Nope + "7."),
            ("Back to Settings", Nope + "6."),
            ("Back to Searches", Nope + "14."),
            ("Start 2", Missing),
            ("Clear selection", Missing),
            ("Start none", "No search file is chosen."),
            ("Results back", "No search file is chosen."),
            ("Results back", Missing),
            ("Monitoring start again", "Nothing was started."),
            ("Show the latest status", "Nothing was started."),
            ("Esc at the main menu", InteractiveWording.Title),
            ("Leave guided setup", Nope + "3."),
            ("Export continue", Nope + "7."),
            ("Export path 2", "The folder of that path does not exist, and Campertron creates no folder for a settings package."),
            ("Esc at the path", "The folder of that path does not exist, and Campertron creates no folder for a settings package."),
            ("Import path 2", "There is no file at that path."),
            ("Esc at the package", "There is no file at that path."),
            ("Another computer", Nope + "3."),
            ("Address 2", "That is not an address to send to."),
            ("Esc at the address", "That is not an address to send to."),
            ("Back to Export and Import", Nope + "3."),
        };

        [TestCase(100, 60, TestName = "D191_EveryMenu_OnAWideTerminal_ShowsOneCurrentScreen_WithWhatItsLastAnswerSaid")]
        [TestCase(80, 24, TestName = "D191_EveryMenu_OnAnEightyByTwentyFourTerminal_ShowsOneCurrentScreen_WithWhatItsLastAnswerSaid")]
        [TestCase(40, 30, TestName = "D191_EveryMenu_OnAFortyColumnTerminal_ShowsOneCurrentScreen_WithWhatItsLastAnswerSaid")]
        public void D191_EveryMenu(int Columns, int Rows)
        {
            List<string> Before = Saved();
            using var Session = new ScreenSession(Columns, Rows, TheWalk());
            Assert.That(Session.Run(Settings, Cache), Is.Zero);
            Assert.That(Session.Screen.Unexpected, Is.Empty, "only what a terminal understands");
            foreach (Shot S in Session.Shots)
            {
                AssertOneCopy(S, S.Step);
                Assert.That(S.Drawing.All(R => R.Length <= Columns), Is.True, S.Step + ": nothing wider than the terminal");
            }
            foreach ((string At, string Shows) in Expected)
            {
                Shot S = Session.At(At);
                Assert.That(Times(Words(S.Drawing), Shows), Is.EqualTo(1), At + ": shows \"" + Shows + "\" once\n" + string.Join("\n", S.Drawing));
            }
            //the status, twice: kept on the Campgrounds screen drawn again where it fits in half the terminal (the wide one),
            //else read first, below the question it answered, then the screen drawn without it
            string StatusTitle = "Campground data status (read only: nothing is changed)";
            foreach ((string Read, string Next) in new[] { ("Status read first where it does not fit", "Status again"), ("Status read where it does not fit", "Campgrounds back") })
            {
                Shot S = Session.At(Read);
                Assert.That(S.CursorRow == InteractiveWording.PressEnter, Is.EqualTo(Rows < 50), Read + ": asked to continue only on a short terminal");
                Assert.That(Times(Words(S.Drawing), StatusTitle), Is.EqualTo(1), Read + ": the status once");
                Assert.That(Times(Words(Session.At(Next).Drawing), StatusTitle), Is.EqualTo(Rows < 50 ? 0 : 1), Next + ": kept where it fits, else read first");
            }
            //a message is gone with the next answer: never carried onto a later screen
            Assert.That(Words(Session.At("Status read").Drawing), Does.Not.Contain(InteractiveWording.NothingToCancel));
            Assert.That(Words(Session.At("Start none").Drawing), Does.Not.Contain(Missing), "Clear selection's answer took the error away");
            Assert.That(Words(Session.At("Esc at the address").Drawing), Does.Contain("Address shown by the receiving"), "the address asked again after its problem");
            //Esc goes one level back: the address to the destination, the destination to what to send, that to Export and Import
            Assert.That(Words(Session.At("Esc at the destination").Drawing), Does.Contain("Where is the receiving Campertron?"));
            Assert.That(Words(Session.At("Esc in Send").Drawing), Does.Contain("Choose what to send"));
            Assert.That(Menus(Session.At("Receive settings by Beam").Drawing).Single(), Does.Contain("Send settings by Beam"));
            //the walk changed nothing: it saved, wrote and created nothing
            Assert.That(Saved(), Is.EqualTo(Before), "nothing written");
            Assert.That(Directory.Exists(Cache), Is.False);
        }

        // every settings folder's file with its bytes, and nothing beside it
        private List<string> Saved() => Directory.GetFileSystemEntries(Root, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal)
            .Select(P => Path.GetRelativePath(Root, P) + (File.Exists(P) ? " " + System.Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(P))) : "/")).ToList();

        // ---- the questions themselves (InteractivePrompts) ----

        private static (ScreenSession Session, InteractivePrompts Prompts) Questions(IEnumerable<Step> Steps, int Columns = 80, int Rows = 24, string? Term = "xterm-256color")
        {
            var Session = new ScreenSession(Columns, Rows, Steps, Term: Term);
            return (Session, new InteractivePrompts(Session.Terminal));
        }

        // a question asked again draws its screen again as it was before the question: the answers before it with it (what was
        // typed, as the terminal showed it), a secret never (nothing of it was shown), the problem once and the question once
        [Test]
        public void D191_AQuestionAskedAgain_DrawsItsScreenAgain_WithTheAnswersBeforeIt_ButNeverASecret()
        {
            const string Secret = "correct-horse-battery";
            var Steps = new List<Step> { Type("Alpha\r", "Name"), Type(Secret + "\r", "Passphrase"), Type("abc\r", "Port"), Type("xyz\r", "Port again"), Type("8791\r", "Port last") };
            var (Session, Prompts) = Questions(Steps);
            using (Session)
            {
                InteractiveScreen Screen = Prompts.Screen();
                Screen.Show();
                Prompts.Heading("A form");
                Assert.That(Prompts.Text("Name", true).Value, Is.EqualTo("Alpha"));
                Assert.That(Prompts.Secret("Passphrase").Value!.Reveal(), Is.EqualTo(Secret));
                Assert.That(Prompts.Text("Port", true, A => A.All(char.IsDigit) ? null : "A port is a number.").Value, Is.EqualTo("8791"));
                Assert.That(Session.Raw, Does.Not.Contain(Secret), "the secret never written, not even drawn again");
                foreach (string At in new[] { "Port again", "Port last" })
                {
                    Shot S = Session.At(At);
                    string Shown = string.Join("\n", S.Drawing);
                    Assert.That(Times(Shown, "A form"), Is.EqualTo(1), At + ": the screen's heading once");
                    Assert.That(S.Drawing, Has.Some.EqualTo("Name: Alpha"), At + ": the answer before it, as typed");
                    Assert.That(S.Drawing, Has.Some.EqualTo("Passphrase" + InteractiveWording.SecretSuffix.TrimEnd()), At + ": the secret's question, with nothing after it");
                    Assert.That(Times(Shown, "A port is a number."), Is.EqualTo(1), At + ": the problem once");
                    Assert.That(Times(Shown, "Port:"), Is.EqualTo(1), At + ": the question once");
                    Assert.That(S.CursorRow, Is.EqualTo("Port:"), At + ": waiting for its answer");
                }
            }
        }

        // Show again with no answer in between is no new round: nothing is cleared, nothing written again
        [Test]
        public void D191_AScreenShownAgainWithoutAnAnswer_IsNotDrawnAgain()
        {
            var (Session, Prompts) = Questions(Array.Empty<Step>());
            using (Session)
            {
                InteractiveScreen Screen = Prompts.Screen();
                Screen.Show();
                Prompts.Say("Something said.");
                Screen.Show();
                Screen.Show();
                Assert.That(Session.Screen.Clears, Is.EqualTo(1), "the arrival's clear only");
                Assert.That(Times(Session.Raw, "Something said."), Is.EqualTo(1));
            }
        }

        // past MaxFrame lines a screen is no longer kept, so it is not drawn again: the question goes on below, as before D191
        [Test]
        public void D191_AScreenLongerThanItsBound_GoesOnBelow_InsteadOfBeingDrawnAgain()
        {
            var (Session, Prompts) = Questions(new[] { Type("9\r", "Not a choice"), Type("1\r", "One") }, Rows: 50);
            using (Session)
            {
                InteractiveScreen Screen = Prompts.Screen();
                Screen.Show();
                for (int N = 0; N <= InteractivePrompts.MaxFrame; N++)
                {
                    Prompts.Say("Line " + N);
                }
                Assert.That(Prompts.Choose("Pick", new[] { "First", "Second" }, ChoiceStart.NothingMarked).Value, Is.EqualTo(0));
                Assert.That(Session.Screen.Clears, Is.EqualTo(1), "never cleared again");
                Assert.That(Times(Session.Raw, "1. First"), Is.EqualTo(2), "asked again below");
            }
        }
    }
}
