using System.Globalization;
using System.Text.RegularExpressions;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Interactive;
using CampertronLibrary.function.Interactive.Settings;
using W =CampertronLibrary.function.Interactive.Transfer.InteractiveTransferWording;

namespace CampertronUnitTests.function.Interactive
{
    // PS-16 (v0.6.0 Parity Sync, PR 4): the interactive console's keys, narrow and short terminals and its fallbacks, as
    // evidence across its menus. One session of the real console (InteractiveConsole.Run over the real ConsoleTerminal, its
    // keys scripted as Console.ReadKey gives them, its terminal described by ConsoleUi.Detect from the values the console's
    // start reads: TERM, NO_COLOR, what is redirected, the width; the rows given) goes through a menu that is not paged (the
    // main menu), a settings form (General.yaml's) and a paged list (the search files of an export, 30 of them), and what
    // ConsoleUi writes is standard output and standard error, captured. A color is written here as a color sequence into
    // standard output (ConsoleUi.ApplyColor, the seam: .NET's console writes its own there), so a color that is applied can be
    // seen and searched for.
    //
    // Each rule of one question or one list has its own tests already, which these do not repeat: the mark's bytes, its
    // stops, a typed number against the mark, the terminals that mark nothing, D166's starts and their source check and
    // PS-14's parts on every height (InteractiveChoiceMarkerTests); the line editor's keys (KeyLineReaderTests); the main
    // menu's ends and exit codes, Esc there, the branding by width and the refusal of --interactive without a terminal
    // (InteractiveConsoleTests); a cancelled question that saves nothing (InteractiveSettingsTests, InteractiveQuestionCtrlCTests);
    // which terminals clear and draw again (InteractiveRedrawTests, InteractiveScreenTests); NO_COLOR, TERM and a redirected
    // stream as ConsoleUi.Detect reads them (ConsoleUiTests). These tests hold what none of them shows: the same rules across
    // the menus of one session, at 80, 40 and 20 columns on 24 rows and at 80 columns on 10, and on the terminals that get
    // the numbers alone.
    //
    // The settings folder is a temporary one; nothing is saved, sent, searched or refreshed, and nothing reaches the network.
    [NonParallelizable]
    public class ParitySyncConsoleKeyboardTests
    {
        private const string Esc = "\u001b";
        private const int Files = 30;
        private string Root = string.Empty;
        private string Settings => Path.Join(Root, "CampertronConfig");
        private ConsoleUi.Capabilities OriginalCapabilities = null!;
        private Action<ConsoleColor?> OriginalApplyColor = null!;
        private bool OriginalUnacknowledged;
        private Func<string, string?> OriginalSmtpEnvironment = null!;
        private Func<string, string?> OriginalNtfyEnvironment = null!;
        private TextWriter OriginalOut = null!;
        private TextWriter OriginalError = null!;
        private StringWriter Out = null!;
        private StringWriter Err = null!;

        [SetUp]
        public void Setup()
        {
            Root = Path.Join(Path.GetTempPath(), "CampertronParityKeyboardTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Settings);
            File.WriteAllText(Path.Join(Settings, "General.yaml"), "# my general settings\noutputTo: Console\nrefreshRidbDataDayInterval: 30\nlastRidbDataRefresh: '2020-01-02T03:04:05.0000000Z'\nautoRefresh: false\n");
            for (int N = 1; N <= Files; N++)
            {
                File.WriteAllText(Path.Join(Settings, Trip(N)), "displayName: Trip " + N.ToString(CultureInfo.InvariantCulture) + "\nautoRun: false\ncampgroundID: '232447'\nsearchBy: DaysOut\nsearchValue: 7\n");
            }
            OriginalCapabilities = ConsoleUi.Current;
            OriginalApplyColor = ConsoleUi.ApplyColor;
            OriginalUnacknowledged = ConsoleUi.Unacknowledged;
            OriginalSmtpEnvironment = SmtpPassword.GetEnvironment;
            OriginalNtfyEnvironment = NtfyToken.GetEnvironment;
            SmtpPassword.GetEnvironment = _ => null;
            NtfyToken.GetEnvironment = _ => null;
            OriginalOut = Console.Out;
            OriginalError = Console.Error;
            Out = new StringWriter();
            Err = new StringWriter();
            Console.SetOut(Out);
            Console.SetError(Err);
            //a color applied is a color sequence in standard output (the terminal both streams share), a reset one too
            ConsoleUi.ApplyColor = Color => Out.Write(Color.HasValue ? Esc + "[38;5;" + ((int)Color.Value).ToString(CultureInfo.InvariantCulture) + "m" : Esc + "[0m");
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
            SmtpPassword.GetEnvironment = OriginalSmtpEnvironment;
            NtfyToken.GetEnvironment = OriginalNtfyEnvironment;
            if (Directory.Exists(Root))
            {
                Directory.Delete(Root, true);
            }
        }

        private static string Trip(int N) => "Trip " + N.ToString("00", CultureInfo.InvariantCulture) + ".yaml";

        // every file of the settings folder with its bytes' hash, and nothing beside the folder: what a session must leave as it was
        private List<string> Saved() => Directory.GetFileSystemEntries(Root, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal)
            .Select(P => Path.GetRelativePath(Root, P) + (File.Exists(P) ? " " + System.Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(P))) : "/")).ToList();

        // ---- keys, terminals and the console ----

        private static ConsoleKeyInfo Char(char C) => new ConsoleKeyInfo(C, C == '\r' ? ConsoleKey.Enter : ConsoleKey.NoName, false, false, false);
        private static readonly ConsoleKeyInfo Up = new ConsoleKeyInfo('\0', ConsoleKey.UpArrow, false, false, false);
        private static readonly ConsoleKeyInfo Down = new ConsoleKeyInfo('\0', ConsoleKey.DownArrow, false, false, false);
        private static readonly ConsoleKeyInfo Enter = new ConsoleKeyInfo('\r', ConsoleKey.Enter, false, false, false);
        private static readonly ConsoleKeyInfo Escape = new ConsoleKeyInfo('\u001b', ConsoleKey.Escape, false, false, false);
        private static readonly ConsoleKeyInfo CtrlC = new ConsoleKeyInfo('\u0003', ConsoleKey.C, false, false, true);
        private static readonly ConsoleKeyInfo CtrlD = new ConsoleKeyInfo('\u0004', ConsoleKey.D, false, false, true);
        private static IEnumerable<ConsoleKeyInfo> Repeat(ConsoleKeyInfo Key, int Times) => Enumerable.Repeat(Key, Times);

        // a terminal as the console's start describes it (ConsoleUi.Detect: TERM, NO_COLOR, what is redirected, the width)
        private static ConsoleUi.Capabilities Described(string? Term, string? NoColor, int Columns, bool OutputRedirected = false, bool InputRedirected = false) =>
            ConsoleUi.Detect(OutputRedirected, InputRedirected, OutputRedirected, NoColor, Term, false, () => Columns);

        // the row marked before the first key of each question for a number, in order (null: none): what a menu starts with
        private List<string?> Starts = new();
        // a step of the script that failed (the console says an unexpected problem's kind only, so the test says the rest)
        private Exception? ScriptFailure;
        private Func<int> StepsLeft = () => 0;

        // The real terminal with a script. A step is a key, keys, a text typed key by key, a text made when it is typed (the
        // number of a choice now shown), more steps made then, or an action; when the script has run out the input has ended
        private ConsoleTerminal Terminal(ConsoleUi.Capabilities Caps, int Columns, int Rows, params object[] Steps)
        {
            ConsoleUi.Current = Caps;
            Starts = new List<string?>();
            ScriptFailure = null;
            var Left = new LinkedList<object>(Steps);
            var Ready = new Queue<ConsoleKeyInfo>();
            StepsLeft = () => Left.Count + Ready.Count;
            ConsoleKeyInfo? Next()
            {
                try
                {
                    string Written = Out.ToString();
                    int Asked = Question.Matches(Written).Count;
                    if (Asked > Starts.Count)
                    {
                        Starts.AddRange(Enumerable.Repeat<string?>(null, Asked - Starts.Count - 1));
                        Match Start = StartOfARound.Match(Written);
                        Starts.Add(Start.Success && Start.Groups[1].Success ? Start.Groups[1].Value : null);
                    }
                    while (Ready.Count == 0 && Left.Count > 0)
                    {
                        object Step = Left.First!.Value;
                        Left.RemoveFirst();
                        switch (Step)
                        {
                            case ConsoleKeyInfo Key:
                                Ready.Enqueue(Key);
                                break;
                            case IEnumerable<ConsoleKeyInfo> Keys:
                                foreach (ConsoleKeyInfo Key in Keys) { Ready.Enqueue(Key); }
                                break;
                            case string Text:
                                foreach (char C in Text) { Ready.Enqueue(Char(C)); }
                                break;
                            case Func<string> Make:
                                foreach (char C in Make()) { Ready.Enqueue(Char(C)); }
                                break;
                            case Func<object[]> More:
                                foreach (object Added in More().Reverse()) { Left.AddFirst(Added); }
                                break;
                            case Action Do:
                                Do();
                                break;
                            default:
                                throw new ArgumentException("a step of the script is no key, text or action");
                        }
                    }
                    return Ready.Count > 0 ? Ready.Dequeue() : null;
                }
                catch (Exception ex)
                {
                    ScriptFailure ??= ex;
                    throw;
                }
            }
            return new ConsoleTerminal(Caps, Next, () => false, _ => { }, () => false, () => Columns, () => Rows);
        }

        private int Run(ConsoleTerminal T, IReadOnlyList<InteractiveMenuItem>? Items = null)
        {
            int Code = InteractiveConsole.Run(new InteractiveSession(T, typeof(InteractiveConsole).Assembly, () => new DateTime(2026, 12, 8, 12, 0, 0, DateTimeKind.Utc),
                () => new CampertronInternalConfig { ConfigPath = Settings, CachePath = Path.Join(Root, "CampertronCache"), ContainerMode = false }), Items);
            Assert.That(ScriptFailure, Is.Null, "a step of the script failed: " + ScriptFailure?.Message);
            return Code;
        }

        // ---- what was written ----

        private const string Color = "\u001b\\[[0-9;]*m";
        // a mark's write: up to the choice's row, the row (in its color where color is shown), down, back to the answer's column
        private const string MarkWrite = "\u001b\\[\\d+A\r(?:" + Color + ")?([^\u001b]*)(?:" + Color + ")?\u001b\\[\\d+B\u001b\\[\\d+G";
        private const string Asking = @"(?:Choose a number from 1 to \d+: |Type 1 and press Enter: )";
        private static readonly Regex Question = new Regex(@"Choose a number from 1 to (\d+): |Type 1 and press Enter: ", RegexOptions.CultureInvariant);
        private static readonly Regex StartOfARound = new Regex(Asking + "(?:" + MarkWrite + ")?$", RegexOptions.CultureInvariant);

        // the rows the marks wrote, in order: "> " and the row for a choice marked, two spaces and the row for one left
        private static List<string> Marks(string Written) => Regex.Matches(Written, MarkWrite).Select(M => M.Groups[1].Value).ToList();
        private static List<string> Marked(string Written) => Marks(Written).Where(Row => Row.StartsWith("> ", StringComparison.Ordinal)).ToList();
        // what the terminal shows in the end: each mark's write and every other control sequence (a clear, a color) taken out
        private static string Shown(string Written) => Regex.Replace(Regex.Replace(Written, MarkWrite, string.Empty), "\u001b\\[[0-9;?]*[A-Za-z]", string.Empty);
        // its words without their wrapping
        private static string Words(string Written) => Regex.Replace(Shown(Written), @"\s+", " ");
        private static int Times(string Text, string Part) => Regex.Matches(Text, Regex.Escape(Part)).Count;

        // The numbered choices of every question asked, in order, read back from the words written: a question for a number
        // from 1 to N has its N choices before it, the last " N. " back to the last " 1. " before that
        private static List<List<string>> Menus(string Written)
        {
            string All = Words(Written);
            var Found = new List<List<string>>();
            foreach (Match Asked in Question.Matches(All))
            {
                int Choices = Asked.Groups[1].Success ? int.Parse(Asked.Groups[1].Value, CultureInfo.InvariantCulture) : 1;
                var Labels = new List<string>();
                int End = Asked.Index;
                for (int N = Choices; N >= 1; N--)
                {
                    string Number = " " + N.ToString(CultureInfo.InvariantCulture) + ". ";
                    int At = All.LastIndexOf(Number, End, StringComparison.Ordinal);
                    Assert.That(At, Is.GreaterThanOrEqualTo(0), "choice " + N + " of " + Choices + " was written before its question");
                    Labels.Insert(0, All.Substring(At + Number.Length, End - At - Number.Length).Trim());
                    End = At;
                }
                Found.Add(Labels);
            }
            return Found;
        }

        // the number of the choice that begins with Label in the menu shown now, typed with Enter when the script comes to it
        private Func<string> Number(string Label) => () =>
        {
            List<string> Now = Menus(Out.ToString()).Last();
            int At = Now.FindIndex(Choice => Choice.StartsWith(Label, StringComparison.Ordinal));
            Assert.That(At, Is.GreaterThanOrEqualTo(0), "no choice " + Label + " among: " + string.Join(" | ", Now));
            return (At + 1).ToString(CultureInfo.InvariantCulture) + "\r";
        };

        private static bool IsSearchFile(string Choice) => Choice.StartsWith("Trip ", StringComparison.Ordinal);
        private static bool IsExportsChoices(List<string> Menu) => Menu[0].StartsWith("General.yaml:", StringComparison.Ordinal);
        private static string NameOf(string Choice) => Choice.Substring(0, Choice.IndexOf(':'));
        // a list whose entries are already chosen or not: a number includes or leaves out (D166: nothing marked at first)
        private static bool ChecksAndUnchecks(List<string> Menu) => Menu[0].EndsWith(": " + W.Included, StringComparison.Ordinal) || Menu[0].EndsWith(": " + W.LeftOut, StringComparison.Ordinal);
        // the menus that are no part of the paged list, each once, in the order they were first shown
        private static List<string> FixedMenus(string Written) => Menus(Written).Where(M => !IsSearchFile(M[0])).Select(M => string.Join(" | ", M)).Distinct().ToList();
        private static string[] MainMenuLabels => InteractiveConsole.MainMenu().Select(Item => Item.Label).ToArray();

        // the parts of the search files as they were shown: every file once, in order, each part with its other choices (include
        // all, leave all out, the next part but in the last, the previous but in the first, Done); the size of each part
        private static List<int> PartsThatShowEveryFileOnce(string Written)
        {
            List<List<string>> Parts = Menus(Written).Where(M => IsSearchFile(M[0])).DistinctBy(M => NameOf(M[0])).ToList();
            var Names = new List<string>();
            for (int i = 0; i < Parts.Count; i++)
            {
                List<string> Entries = Parts[i].TakeWhile(IsSearchFile).ToList();
                Names.AddRange(Entries.Select(NameOf));
                var Others = new List<string> { W.IncludeAll, W.LeaveAllOut };
                if (i < Parts.Count - 1) { Others.Add(W.NextPart); }
                if (i > 0) { Others.Add(W.PreviousPart); }
                Others.Add(W.Done);
                Assert.That(Parts[i].Skip(Entries.Count), Is.EqualTo(Others), "part " + (i + 1) + ": its other choices");
            }
            Assert.That(Names, Is.EqualTo(Enumerable.Range(1, Files).Select(Trip)), "every search file, once, in order");
            return Parts.Select(P => P.TakeWhile(IsSearchFile).Count()).ToList();
        }

        // ---- the tour: by numbers alone, so every terminal can take it ----

        // Settings and General.yaml's form, opened and left; then Export's search files: Down and Enter at their first part
        // (which include or leave out the first file where the part is marked, and else choose nothing, so its number follows),
        // every further part shown, and Done. Then back to the main menu and Exit, or nothing more: the input ends
        private object[] Tour(bool ListIsMarked, bool Exit = true)
        {
            object[] EveryPart() => Menus(Out.ToString()).Last().Contains(W.NextPart) ? new object[] { Number(W.NextPart), (Func<object[]>)EveryPart } : Array.Empty<object>();
            var Steps = new List<object>
            {
                Number("Settings"), Number("General settings"), Number("Back to Settings"), Number("Back to the main menu"),
                Number(W.ExportAndImport), Number(W.Export), Number("Search files"), Down, Enter
            };
            if (!ListIsMarked)
            {
                Steps.Add("1\r");
            }
            Steps.Add((Func<object[]>)EveryPart);
            Steps.Add(Number(W.Done));
            if (Exit)
            {
                Steps.AddRange(new object[] { Number(W.BackToExportAndImport), Number("Back to the main menu"), Number(InteractiveWording.Exit) });
            }
            return Steps.ToArray();
        }

        // the tour on a wide and tall terminal (200 columns, 60 rows), where no choice wraps and a part is the full 25: what the
        // other terminals are compared with
        private string TheTourOnAWideTerminal()
        {
            Assert.That(Run(Terminal(Described("xterm-256color", null, 200), 200, 60, Tour(true))), Is.Zero);
            string Wide = Out.ToString();
            Assert.That(PartsThatShowEveryFileOnce(Wide), Is.EqualTo(new[] { 25, 5 }));
            Out.GetStringBuilder().Clear();
            return Wide;
        }

        // General.yaml's form as it is first shown, from its title to its question: its explanation, fields, values and choices
        private static string FormWords(string Written)
        {
            string All = Words(Written);
            int From = All.IndexOf("General settings (General.yaml)", StringComparison.Ordinal);
            int To = From < 0 ? -1 : All.IndexOf(InteractiveWording.ChoosePrompt(6), From, StringComparison.Ordinal);
            Assert.That(To, Is.GreaterThan(0), "the form was shown");
            return All.Substring(From, To - From);
        }

        // ---- the arrows and the numbers, in one session ----

        // The main menu (not paged) and the search files of an export (paged, 18 of 30 on 24 rows): Down and Up move the mark,
        // Enter takes the marked choice, and a number with Enter takes its choice at any time, the mark moved or not. The same
        // choices by their numbers alone show the very same screens
        [Test]
        public void InOneSession_TheArrowsMoveTheMark_EnterTakesIt_AndANumberTakesItsChoiceAtAnyTime_OnTheMainMenuAndInAPagedList()
        {
            List<string> Before = Saved();
            ConsoleUi.Capabilities Caps = Described("xterm-256color", null, 80);

            int Code = Run(Terminal(Caps, 80, 24,
                //Export and Import, the ninth: down past it and back
                Repeat(Down, 9), Up, Up, Down, Enter,
                //Export settings: the first, marked at once
                Enter,
                //a number where nothing is marked
                Number("Search files"),
                //the third search file, by the arrows; then the fifth by its number, although a mark stands on another
                Down, Down, Up, Down, Down, Enter, Down, "5\r",
                //the next part by its number, and its first file (Trip 19) by the arrows
                Number(W.NextPart), Down, Enter,
                Number(W.Done), Number(W.BackToExportAndImport),
                //Back to the main menu, the fifth, and Exit, the eleventh, by the arrows
                Repeat(Down, 4), Enter, Repeat(Down, 10), Enter));

            Assert.That((Code, Err.ToString(), StepsLeft()), Is.EqualTo((0, string.Empty, 0)));
            string Arrows = Out.ToString();
            string[] Labels = MainMenuLabels;
            string Row(int N) => "> " + N.ToString(CultureInfo.InvariantCulture) + ". " + Labels[N - 1];
            Assert.That(Marked(Arrows).Take(13), Is.EqualTo(Enumerable.Range(1, 10).Select(Row).Concat(new[] { Row(9), Row(8), Row(9) })),
                "the main menu's mark: the first at once, down to Help, up to Guided setup, down again");
            Assert.That(Shown(Arrows), Does.Contain(InteractiveWording.ChoosePrompt(11) + "9" + Environment.NewLine), "Enter took the marked choice, its number written as if typed");
            Assert.That(Marked(Arrows), Does.Contain("> 3. " + Trip(3) + ": " + W.Included).And.Contain("> 1. " + Trip(19) + ": " + W.Included).And.Contain("> 5. Back to the main menu").And.Contain(Row(11)));
            List<List<string>> Asked = Menus(Arrows);
            Assert.That(Asked.Last(M => M[0] == Trip(1) + ": " + W.Included), Does.Contain(Trip(3) + ": " + W.LeftOut).And.Contain(Trip(5) + ": " + W.LeftOut).And.Contain(Trip(4) + ": " + W.Included));
            Assert.That(Asked.Last(M => IsSearchFile(M[0])), Does.Contain(Trip(19) + ": " + W.LeftOut).And.Contain(Trip(20) + ": " + W.Included));
            Assert.That(Asked.Last(IsExportsChoices), Does.Contain(W.SearchesChoice(27, Files)));
            Assert.That(PartsThatShowEveryFileOnce(Arrows), Is.EqualTo(new[] { 18, 12 }), "PS-14: a part the 24 rows can mark");

            Out.GetStringBuilder().Clear();
            Code = Run(Terminal(Caps, 80, 24, "9\r1\r", Number("Search files"), "3\r5\r", Number(W.NextPart), "1\r", Number(W.Done), Number(W.BackToExportAndImport), "5\r11\r"));

            Assert.That((Code, StepsLeft()), Is.EqualTo((0, 0)));
            Assert.That(Shown(Arrows), Is.EqualTo(Shown(Out.ToString())), "by the numbers alone: the same screens, states and words");
            Assert.That(Saved(), Is.EqualTo(Before), "nothing written by choosing");
        }

        // ---- what is marked first ----

        // D166 across the menus of one session: a menu starts with its first choice marked, before any key (the main menu, the
        // Settings menu, General.yaml's form, Export and Import), so Enter alone takes it; a list whose entries are already
        // included or left out (Export's choices, and each part of its search files) starts with nothing marked, so Enter alone
        // changes nothing and asks for a number, and Down then marks its first entry
        [Test]
        public void InOneSession_EachMenuStartsOnItsFirstChoice_ButAListOfChosenEntriesStartsUnmarked_AndEnterAloneChangesNothingThere()
        {
            List<string> Before = Saved();

            int Code = Run(Terminal(Described("xterm-256color", null, 80), 80, 24,
                //Enter alone: Status, the main menu's first choice; Enter again at "Press Enter to continue."
                Enter, Enter,
                //Enter alone at the Settings menu: General.yaml's form; Esc leaves it and the menu
                Number("Settings"), Enter, Escape, Escape,
                //Enter alone at Export and Import: Export settings; Enter alone at its choices: nothing
                Number(W.ExportAndImport), Enter, Enter,
                //Enter alone at the search files' first part: nothing; Down and Enter: the first file left out
                Number("Search files"), Enter, Down, Enter,
                //the same in the second part
                Number(W.NextPart), Enter, Down, Enter,
                Number(W.Done), Escape, Escape, Number(InteractiveWording.Exit)));

            Assert.That((Code, Err.ToString(), StepsLeft()), Is.EqualTo((0, string.Empty, 0)));
            string Written = Out.ToString();
            List<List<string>> Asked = Menus(Written);
            Assert.That(Starts, Has.Count.EqualTo(Asked.Count), "every question's start was seen");
            for (int i = 0; i < Asked.Count; i++)
            {
                Assert.That(Starts[i], ChecksAndUnchecks(Asked[i]) ? Is.Null : Is.EqualTo("> 1. " + Asked[i][0]), "question " + (i + 1) + ", whose first choice is " + Asked[i][0]);
            }
            Assert.That(Asked.Where(M => !ChecksAndUnchecks(M)).Select(M => M[0]).Distinct(), Is.EqualTo(new[] { InteractiveWording.Status, "General settings", "Change Output", W.Export }),
                "the menus that start on their first choice");
            Assert.That((Asked.Count(IsExportsChoices), Asked.Count(M => IsSearchFile(M[0]))), Is.EqualTo((3, 6)), "the lists that start unmarked: Export's choices, and each part three times");
            string All = Words(Written);
            Assert.That(All, Does.Contain(InteractiveWording.StatusTitle).And.Contain("General settings (General.yaml)").And.Contain(W.ChooseWhatToExport), "Enter alone took each first choice");
            Assert.That((Times(All, InteractiveWording.NoChoice(7)), Times(All, InteractiveWording.NoChoice(22)), Times(All, InteractiveWording.NoChoice(16))), Is.EqualTo((1, 1, 1)),
                "Enter alone in a list of chosen entries asks for a number");
            Assert.That(Asked.Last(IsExportsChoices), Does.Contain(W.SearchesChoice(28, Files)), "only the two files the arrows marked were left out");
            Assert.That(Saved(), Is.EqualTo(Before));
        }

        // ---- Esc, Ctrl+C and the end of the input ----

        private static string ScreenOf(List<string> Menu) => Menu[0] switch
        {
            "Status" => "Main menu",
            "General settings" => "Settings",
            "Change Output" => "General.yaml",
            "Export settings" => "Export and Import",
            _ => IsSearchFile(Menu[0]) ? "Search files" : IsExportsChoices(Menu) ? "Export" : Menu[0]
        };

        // The keys themselves (Esc, Ctrl+C read as a key, Ctrl+D), one level at a time through one session: a question
        // cancelled by Esc or Ctrl+C goes back to its form with nothing saved; Esc at a form, a menu or a part of a paged
        // list, and Ctrl+C there, go back one level; Esc at the main menu has nothing to cancel; Ctrl+C at the main menu ends
        // the console with "Stopped." and 130, and the end of the input (Ctrl+D on an empty line, or no more input) with 0
        [TestCase("CtrlC", 130)]
        [TestCase("CtrlD", 0)]
        [TestCase("NoMoreInput", 0)]
        public void InOneSession_EscAndCtrlCGoBackOneLevelAtATime_ACancelledQuestionSavesNothing_AndTheMainMenusEndsKeepTheirExitCodes(string Ending, int Expected)
        {
            List<string> Before = Saved();
            var Steps = new List<object>
            {
                //a change in General.yaml's form, then Save's question cancelled by Esc and again by Ctrl+C
                Number("Settings"), Number("General settings"), Number("Change Refresh interval"), "9\r",
                Number("Save"), Escape, (Action)(() => Assert.That(Saved(), Is.EqualTo(Before), "Esc at Save's question saved nothing")),
                Number("Save"), CtrlC, (Action)(() => Assert.That(Saved(), Is.EqualTo(Before), "Ctrl+C at Save's question saved nothing")),
                //Esc at the form asks before it leaves the change; y; Esc at the Settings menu: the main menu
                Escape, "y\r", Escape,
                //into a part of the search files, and back: Esc, Ctrl+C, Esc; then Esc at the main menu
                Number(W.ExportAndImport), Number(W.Export), Number("Search files"), Escape, CtrlC, Escape, Escape
            };
            if (Ending != "NoMoreInput")
            {
                Steps.Add(Ending == "CtrlC" ? CtrlC : CtrlD);
            }

            int Code = Run(Terminal(Described("xterm-256color", null, 80), 80, 24, Steps.ToArray()));

            Assert.That((Code, StepsLeft()), Is.EqualTo((Expected, 0)));
            string Written = Out.ToString();
            Assert.That(Menus(Written).Select(ScreenOf), Is.EqualTo(new[]
            {
                "Main menu", "Settings", "General.yaml", "General.yaml", "General.yaml", "General.yaml", "Settings", "Main menu",
                "Export and Import", "Export", "Search files", "Export", "Export and Import", "Main menu", "Main menu"
            }), "each Esc and Ctrl+C: its question cancelled, or one level back");
            string All = Words(Written);
            Assert.That(Menus(Written).Skip(3).Take(3), Has.All.Contain("Save"), "the change was there to save, after each cancelled question too");
            Assert.That((Times(All, InteractiveSettingsWording.SaveQuestion("General.yaml")), Times(All, InteractiveSettingsWording.LeaveQuestion("General.yaml"))), Is.EqualTo((2, 1)),
                "Save's question twice, and Esc at the form asked before it left the change");
            //since D191: said below the Esc, then kept on the main menu drawn again after it: one copy on the screen
            Assert.That(Times(All, InteractiveWording.NothingToCancel), Is.EqualTo(2), "Esc at the main menu");
            Assert.That(Written.Split(ConsoleUi.ClearSequence).Count(Drawing => Times(Drawing, InteractiveWording.NothingToCancel) == 1), Is.EqualTo(2),
                "each drawing that shows it shows it once: the one the Esc was answered on, and the main menu drawn again");
            Assert.That(Saved(), Is.EqualTo(Before), "nothing saved, no backup, no other file");
            if (Expected == InteractiveConsole.ExitCodeStopped)
            {
                Assert.That(Err.ToString(), Is.EqualTo(ConsoleUi.StoppedText + Environment.NewLine));
            }
            else
            {
                Assert.That(Err.ToString(), Is.Empty);
                Assert.That(Shown(Written), Does.EndWith(InteractiveWording.InputEnded + Environment.NewLine));
            }
        }

        // ---- narrow and short terminals ----

        // 80, 40 and 20 columns on 24 rows, and 80 columns on 10 rows, against the wide terminal: the main menu has every
        // choice of the console; every menu and General.yaml's form show the same choices and the same words; the search files
        // are all shown, once, in parts with their other choices. No line the console wrapped is wider than the terminal (a
        // question is written whole, business-rules §43 "The screen", so the terminal breaks one that is longer). On 24 rows
        // the main menu and a part of the list are marked at every width (PS-14's part: 18 files, or 6 where each takes two
        // rows of 20 columns), so Down and Enter take the list's first file; on 10 rows neither fits, the list is shown 25 at
        // a time as before, Enter after Down chooses nothing and the number does, while a short menu is still marked
        [TestCase(80, 24, 18, true)]
        [TestCase(40, 24, 18, true)]
        [TestCase(20, 24, 6, true)]
        [TestCase(80, 10, 25, false)]
        public void OnANarrowOrShortTerminal_EveryChoiceOfTheMainMenuASettingsFormAndAPagedList_IsStillShown_AndNoWrappedLineIsWiderThanIt(int Columns, int Rows, int FirstPart, bool ListIsMarked)
        {
            string Wide = TheTourOnAWideTerminal();

            int Code = Run(Terminal(Described("xterm-256color", null, Columns), Columns, Rows, Tour(ListIsMarked)));

            Assert.That((Code, Err.ToString(), StepsLeft()), Is.EqualTo((0, string.Empty, 0)));
            string Written = Out.ToString();
            Assert.That(Menus(Written).Where(M => M[0] == InteractiveWording.Status), Has.Exactly(3).Items.And.All.EqualTo(MainMenuLabels), "the main menu, each time: every choice of the console");
            Assert.That(FixedMenus(Written), Is.EqualTo(FixedMenus(Wide)), "every menu's choices and their numbers, as on the wide terminal");
            Assert.That(FormWords(Written), Is.EqualTo(FormWords(Wide)), "General.yaml's form: the same words, only wrapped");
            List<int> Parts = PartsThatShowEveryFileOnce(Written);
            Assert.That(Parts[0], Is.EqualTo(FirstPart));
            Assert.That(Parts, Has.All.InRange(1, 25));
            Assert.That(Menus(Written).Last(IsExportsChoices), Does.Contain(W.SearchesChoice(29, Files)), "the first file was left out, by the mark or by its number");

            //a word longer than a line is written whole, as a path is (InteractiveConsoleTests' narrow test): here only the
            //saved time of the last refresh at 20 columns, 28 characters without a space
            List<string> Lines = Shown(Written).Replace("\r", string.Empty).Split('\n').Where(L => L.Length > Columns).ToList();
            List<string> TooWide = Lines.Where(L => L.Trim().Contains(' ') && !Regex.IsMatch(L, "^" + Asking + @"\d*$")).ToList();
            Assert.That(TooWide, Is.Empty, "no line wider than the " + Columns + " columns, but a question with its answer and a single word");
            List<string> LongWords = Lines.Where(L => !L.Trim().Contains(' ')).Select(L => L.Trim()).Distinct().ToList();
            Assert.That(LongWords, Columns == 20 ? Is.EqualTo(new[] { "2020-01-02T03:04:05.0000000Z" }) : Is.Empty, "the words that are longer than a line");

            List<string> Rows_ = Marked(Written);
            string All = Words(Written);
            if (ListIsMarked)
            {
                Assert.That(Rows_, Does.Contain("> 1. " + InteractiveWording.Status), "the main menu is marked");
                Assert.That(Rows_.Any(R => R.StartsWith("> 1. " + Trip(1) + ":", StringComparison.Ordinal)), Is.True, "Down marked the list's first file, and Enter took it");
                Assert.That(All, Does.Not.Contain("Type the number of a choice, from 1 to"), "no Enter chose nothing");
            }
            else
            {
                Assert.That(Rows_.Where(R => R.Contains(InteractiveWording.Status) || R.Contains("Trip ")), Is.Empty, "neither the main menu nor the list fits the 10 rows: not marked");
                Assert.That(Rows_, Does.Contain("> 1. General settings"), "a menu that fits is");
                Assert.That(Times(All, InteractiveWording.NoChoice(29)), Is.EqualTo(1), "Enter after Down chose nothing; then the number did");
            }
        }

        // ---- the numbers alone: a redirected stream, TERM=dumb, no TERM ----

        // Where the output is redirected, or the terminal knows no control sequence (TERM=dumb, no TERM), the whole session is
        // the numbers alone: not one control sequence in standard output or standard error, the arrows choose nothing, every
        // menu has the choices of the wide terminal, the list is shown 25 at a time, a number takes its choice, and the end of
        // the input ends the console with 0. Where only the input is redirected the output is still a terminal that shows
        // color: the headings' color is written, and no other sequence (no mark, no clear). (CampertronConsole --interactive
        // refuses to start without a terminal on both, and the start without arguments is then the classic one:
        // InteractiveConsoleTests, ConsoleArgumentsTests. This is the session itself on such a terminal.)
        [TestCase("xterm-256color", true, false, false, TestName = "PS16_RedirectedOutput_TheNumbersAlone_NoControlSequence_AndTheInputsEndIsZero")]
        [TestCase("xterm-256color", true, true, false, TestName = "PS16_RedirectedInputAndOutput_TheNumbersAlone_NoControlSequence_AndTheInputsEndIsZero")]
        [TestCase("xterm-256color", false, true, true, TestName = "PS16_RedirectedInput_TheNumbersAlone_NoSequenceButTheHeadingsColor_AndTheInputsEndIsZero")]
        [TestCase("dumb", false, false, false, TestName = "PS16_TERM_dumb_TheNumbersAlone_NoControlSequence_AndTheInputsEndIsZero")]
        [TestCase(null, false, false, false, TestName = "PS16_NoTERM_TheNumbersAlone_NoControlSequence_AndTheInputsEndIsZero")]
        public void WhereNothingCanBeMarked_TheSessionIsTheNumbersAlone(string? Term, bool OutputRedirected, bool InputRedirected, bool ColorStays)
        {
            string Wide = TheTourOnAWideTerminal();
            List<string> Before = Saved();
            ConsoleUi.Capabilities Caps = Described(Term, null, 80, OutputRedirected, InputRedirected);
            Assert.That((Caps.Interactive && Caps.ControlSequences, Caps.Color), Is.EqualTo((false, ColorStays)));

            //Down and Enter at the main menu choose nothing; then the tour, which ends with the input
            int Code = Run(Terminal(Caps, 80, 24, new object[] { Down, Down, Enter }.Concat(Tour(false, Exit: false)).ToArray()));

            Assert.That((Code, Err.ToString(), StepsLeft()), Is.EqualTo((0, string.Empty, 0)));
            string Written = Out.ToString();
            if (ColorStays)
            {
                Assert.That(Regex.Matches(Written, Color).Count, Is.GreaterThan(0), "the output is a terminal that shows color");
            }
            Assert.That((ColorStays ? Regex.Replace(Written, Color, string.Empty) : Written).Contains('\u001b'), Is.False, "no control sequence: no mark, no cursor movement, no clear");
            Assert.That(Written.Where(C => char.IsControl(C) && C != '\r' && C != '\n' && C != '\u001b'), Is.Empty, "and no other control character");
            string All = Words(Written);
            Assert.That(All, Does.Not.Contain(InteractiveWording.ArrowsIntroduction), "never told of arrows that mark nothing");
            Assert.That((Times(All, InteractiveWording.NoChoice(11)), Times(All, InteractiveWording.NoChoice(29))), Is.EqualTo((1, 1)), "Enter after the arrows chose nothing, at the main menu and in the list");
            Assert.That(Menus(Written).Where(M => M[0] == InteractiveWording.Status), Has.Exactly(3).Items.And.All.EqualTo(MainMenuLabels));
            Assert.That(FixedMenus(Written), Is.EqualTo(FixedMenus(Wide)), "every menu's choices and their numbers, as on the wide terminal");
            Assert.That(FormWords(Written), Is.EqualTo(FormWords(Wide)));
            Assert.That(PartsThatShowEveryFileOnce(Written), Is.EqualTo(new[] { 25, 5 }), "25 at a time, as always");
            Assert.That(Menus(Written).Last(), Does.Contain(W.SearchesChoice(29, Files)), "the number took the first file");
            Assert.That(Shown(Written), Does.EndWith(InteractiveWording.InputEnded + Environment.NewLine), "the input ended at Export's choices");
            Assert.That(Saved(), Is.EqualTo(Before));
        }

        // ---- NO_COLOR ----

        // The same keys on the same terminal with and without NO_COLOR: without it colors are written (the branding, the
        // headings, each marked row, an error's word); with it not one color sequence, and what is left is the same, byte for
        // byte: the same words, the same marks. So nothing is said by color alone: a marked choice has "> " at its start, an
        // error "Error: " before it on standard error, a form's note its severity's word
        [Test]
        public void WithNO_COLOR_NoColorSequenceIsWritten_AndTheWordsTheMarkAndAnErrorsWordAreTheSame()
        {
            List<InteractiveMenuItem> Items = InteractiveConsole.MainMenu().Append(new InteractiveMenuItem("A choice that fails", _ => throw new InvalidOperationException("never shown"))).ToList();
            object[] Keys() => new object[]
            {
                //Settings by the arrows, General.yaml's form by Enter alone, a field marked there, Esc; then the choice that fails, and Exit
                Down, Down, Enter, Enter, Down, Down, Escape, Number("Back to the main menu"), Number("A choice that fails"), Number(InteractiveWording.Exit)
            };

            ConsoleUi.Capabilities WithColor = Described("xterm-256color", null, 80);
            Assert.That((Run(Terminal(WithColor, 80, 24, Keys()), Items), StepsLeft()), Is.EqualTo((0, 0)));
            (string Colored, string ColoredError) = (Out.ToString(), Err.ToString());
            Out.GetStringBuilder().Clear();
            Err.GetStringBuilder().Clear();
            ConsoleUi.Capabilities NoColor = Described("xterm-256color", "1", 80);
            Assert.That((WithColor.Color, NoColor.Color, NoColor.ControlSequences), Is.EqualTo((true, false, true)), "NO_COLOR is about color only");
            Assert.That((Run(Terminal(NoColor, 80, 24, Keys()), Items), StepsLeft()), Is.EqualTo((0, 0)));
            (string Plain, string PlainError) = (Out.ToString(), Err.ToString());

            Assert.That(Regex.Matches(Colored, Color).Count, Is.GreaterThan(10), "without NO_COLOR the colors are written");
            Assert.That(Regex.IsMatch(Colored, "\r" + Color + Regex.Escape("> 3. Settings") + Color), Is.True, "a marked row in its color");
            Assert.That(Regex.IsMatch(Plain, Color), Is.False, "with NO_COLOR not one color sequence");
            Assert.That(Regex.Replace(Colored, Color, string.Empty), Is.EqualTo(Plain), "the colors taken out: the same bytes");
            Assert.That(Marked(Plain), Is.EqualTo(Marked(Colored)).And.Contain("> 1. " + InteractiveWording.Status).And.Contain("> 3. Settings").And.Contain("> 3. Change Refresh interval (days)"),
                "the mark is the two characters at the row's start, with or without color");
            Assert.That(Plain, Does.Contain("\r> 3. Settings" + Esc + "["), "the arrows still mark with NO_COLOR");
            Assert.That(PlainError, Is.EqualTo(ColoredError), "standard error: the same bytes");
            //since D191 the error is said, then kept on the main menu drawn again after it (standard error both times)
            Assert.That(Regex.Replace(PlainError, @"\s+", " "), Is.EqualTo(string.Concat(Enumerable.Repeat("Error: " + InteractiveWording.ChoiceFailed(nameof(InvalidOperationException)) + " ", 2))), "an error by its word");
            Assert.That(Words(Plain), Does.Contain("Info: "), "a note of the form by its severity's word");
        }
    }
}
