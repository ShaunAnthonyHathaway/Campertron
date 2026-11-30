using System.Text.RegularExpressions;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Interactive;

namespace CampertronUnitTests.function.Interactive
{
    // The interactive console's dual navigation (v0.4.0's phase 19a, D141): the one numbered choice (InteractivePrompts.Choose)
    // with the Up and Down arrows marking a choice where the terminal can show it (InteractiveChoiceMarker), and the numbers
    // everywhere. The real ConsoleTerminal with scripted keys (as Console.ReadKey gives them) and a described terminal
    // (ConsoleUi.Capabilities, its width and height); what it writes is ConsoleUi's standard output, captured.
    [NonParallelizable]
    public class InteractiveChoiceMarkerTests
    {
        private const string Esc = "\u001b";
        private string Root = string.Empty;
        private ConsoleUi.Capabilities OriginalCapabilities = null!;
        private Action<ConsoleColor?> OriginalApplyColor = null!;
        private bool OriginalUnacknowledged;
        private TextWriter OriginalOut = null!;
        private TextWriter OriginalError = null!;
        private StringWriter Out = null!;
        private StringWriter Err = null!;
        private List<string> Colors = null!;

        [SetUp]
        public void Setup()
        {
            Root = Path.Join(Path.GetTempPath(), "CampertronChoiceMarkerTests-" + Guid.NewGuid().ToString("N"));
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
            Colors = new List<string>();
            ConsoleUi.ApplyColor = Color => Colors.Add(Color?.ToString() ?? "reset");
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
            if (Directory.Exists(Root))
            {
                Directory.Delete(Root, true);
            }
        }

        // ---- keys and terminals ----

        private static ConsoleKeyInfo Char(char C) => new ConsoleKeyInfo(C, C == '\r' ? ConsoleKey.Enter : ConsoleKey.NoName, false, false, false);
        private static ConsoleKeyInfo Key(ConsoleKey K, char C = '\0', bool Control = false) => new ConsoleKeyInfo(C, K, false, false, Control);
        private static readonly ConsoleKeyInfo Up = Key(ConsoleKey.UpArrow);
        private static readonly ConsoleKeyInfo Down = Key(ConsoleKey.DownArrow);
        private static readonly ConsoleKeyInfo Enter = Key(ConsoleKey.Enter, '\r');
        private static readonly ConsoleKeyInfo Escape = Key(ConsoleKey.Escape, '\u001b');
        private static readonly ConsoleKeyInfo CtrlC = Key(ConsoleKey.C, '\u0003', true);
        private static readonly ConsoleKeyInfo CtrlD = Key(ConsoleKey.D, '\u0004', true);

        private static IEnumerable<ConsoleKeyInfo> Typed(string Text) => Text.Select(Char);
        private static IEnumerable<ConsoleKeyInfo> Repeat(ConsoleKeyInfo K, int Times) => Enumerable.Repeat(K, Times);

        // a person at a terminal: control sequences (or not), color (or not), the width reported (or not)
        private static ConsoleUi.Capabilities Caps(bool Sequences = true, bool Color = false, bool Reported = true, bool Output = true, int Width = 100) =>
            new ConsoleUi.Capabilities
            {
                OutputIsTerminal = Output, InputIsTerminal = true, ErrorIsTerminal = true, ControlSequences = Sequences && Output,
                Color = Color && Sequences && Output, Width = Output ? Width : int.MaxValue, WidthReported = Reported && Output
            };

        private ConsoleTerminal Terminal(IEnumerable<ConsoleKeyInfo> Keys, ConsoleUi.Capabilities? With = null, Func<int>? Width = null, Func<int>? Height = null)
        {
            ConsoleUi.Current = With ?? Caps();
            var Queue = new Queue<ConsoleKeyInfo>(Keys);
            int Columns = ConsoleUi.Current.Width;
            return new ConsoleTerminal(ConsoleUi.Current, () => Queue.Count > 0 ? Queue.Dequeue() : (ConsoleKeyInfo?)null, () => false, V => { },
                () => Queue.Count > 0, ConsoleUi.Current.WidthReported ? (Width ?? (() => Columns)) : null, Height ?? (() => 40));
        }

        private static readonly string[] Five = { "Alpha", "Bravo", "Charlie", "Delta", "Echo" };

        private PromptResult<int> Choose(ConsoleTerminal T, IReadOnlyList<string>? Options = null, int? Attempts = InteractivePrompts.DefaultAttempts) =>
            new InteractivePrompts(T).Choose("Pick one", Options ?? Five, Attempts);

        private string Written => Out.ToString();
        // what the terminal shows in the end, line by line: each mark's write (up, the row, down, back to the answer's column)
        // taken out, and the words without their wrapping
        private const string MarkWrite = "\u001b\\[\\d+A\r[^\u001b]*\u001b\\[\\d+B\u001b\\[\\d+G";
        private string Transcript => Regex.Replace(Written, MarkWrite, string.Empty);
        private string Words => Regex.Replace(Transcript, @"\s+", " ");
        private static int Sequences(string Text) => Text.Count(C => C == '\u001b');

        // ---- the same choice, either way ----

        [TestCase(1, 1)]
        [TestCase(2, 2)]
        [TestCase(5, 5)]
        public void Down_ThenEnter_ChoosesTheChoiceItReached(int Downs, int Expected)
        {
            PromptResult<int> Result = Choose(Terminal(Repeat(Down, Downs).Append(Enter)));

            Assert.That((Result.End, Result.Value), Is.EqualTo((PromptEnd.Answered, Expected - 1)));
            Assert.That(Transcript, Does.Contain("Choose a number from 1 to 5: " + Expected + Environment.NewLine), "written back as if typed");
        }

        [TestCase(1, 5)]
        [TestCase(2, 4)]
        [TestCase(5, 1)]
        public void Up_ThenEnter_StartsFromTheLastChoice(int Ups, int Expected)
        {
            PromptResult<int> Result = Choose(Terminal(Repeat(Up, Ups).Append(Enter)));

            Assert.That(Result.Value, Is.EqualTo(Expected - 1));
        }

        [Test]
        public void TheMark_StopsAtTheFirstAndTheLastChoice_ItDoesNotWrap()
        {
            Assert.That(Choose(Terminal(Repeat(Down, 9).Append(Enter))).Value, Is.EqualTo(4), "held at the last");
            Out.GetStringBuilder().Clear();
            Assert.That(Choose(Terminal(Repeat(Up, 9).Append(Enter))).Value, Is.EqualTo(0), "held at the first");
            Out.GetStringBuilder().Clear();
            Assert.That(Choose(Terminal(Repeat(Down, 9).Concat(Repeat(Up, 2)).Append(Enter))).Value, Is.EqualTo(2));
        }

        [Test]
        public void EveryNumberAndEveryWayOfMarkingIt_GiveTheSameChoice()
        {
            for (int N = 1; N <= Five.Length; N++)
            {
                int Typed_ = Choose(Terminal(Typed(N.ToString()).Append(Enter))).Value;
                int ByDown = Choose(Terminal(Repeat(Down, N).Append(Enter))).Value;
                int ByUp = Choose(Terminal(Repeat(Up, Five.Length + 1 - N).Append(Enter))).Value;
                Assert.That((ByDown, ByUp), Is.EqualTo((Typed_, Typed_)), "choice " + N);
            }
        }

        [Test]
        public void EnterAlone_WithNothingMarked_AsksForANumber_AsBefore()
        {
            PromptResult<int> Result = Choose(Terminal(new[] { Enter, Char('2'), Enter }));

            Assert.That(Result.Value, Is.EqualTo(1));
            Assert.That(Written, Does.Contain(InteractiveWording.NoChoice(5)));
            Assert.That(Sequences(Written), Is.Zero, "no arrow pressed: nothing but the plain choice");
        }

        [Test]
        public void AnInvalidNumber_IsToldAsBefore_EvenWithAChoiceMarked_AndTheNextRoundStartsUnmarked()
        {
            PromptResult<int> Result = Choose(Terminal(new[] { Down, Char('9'), Enter, Enter, Down, Down, Enter }));

            Assert.That(Written, Does.Contain(InteractiveWording.NotAChoice(5)), "the typed 9 is the answer, not the mark");
            Assert.That(Written, Does.Contain(InteractiveWording.NoChoice(5)), "the new round marks nothing until an arrow");
            Assert.That(Result.Value, Is.EqualTo(1));
        }

        [Test]
        public void ATypedNumber_WinsOverTheMark()
        {
            Assert.That(Choose(Terminal(new[] { Down, Down, Char('4'), Enter })).Value, Is.EqualTo(3));
        }

        [Test]
        public void PastedDigits_StillWork()
        {
            Assert.That(Choose(Terminal(Typed(" 3 \r"))).Value, Is.EqualTo(2));
        }

        // ---- what it writes ----

        [Test]
        public void TheMark_IsTheChoicesRowWithAMarker_OnlyTheRowsThatChangeAreWritten_AndTheCursorReturnsToTheAnswer()
        {
            Choose(Terminal(new[] { Down, Down, Enter }));

            string W = Written;
            string Question = "Choose a number from 1 to 5: ";
            string After = W.Substring(W.IndexOf(Question, StringComparison.Ordinal) + Question.Length);
            //rows from each choice's row to the question's: Alpha 5, Bravo 4; the cursor back at column 30 (1-based) of the question
            Assert.That(After, Is.EqualTo(
                Esc + "[5A\r> 1. Alpha" + Esc + "[5B" + Esc + "[30G" +
                Esc + "[5A\r  1. Alpha" + Esc + "[5B" + Esc + "[30G" +
                Esc + "[4A\r> 2. Bravo" + Esc + "[4B" + Esc + "[30G" +
                "2" + Environment.NewLine));
            Assert.That(Regex.Matches(W, Esc + @"\[(\d+)([A-Za-z])").Select(M => M.Groups[2].Value).Distinct(), Is.EquivalentTo(new[] { "A", "B", "G" }),
                "relative moves only: no screen position, erase, scroll region or full-screen mode");
        }

        [Test]
        public void WithColor_TheMarkedRowIsInTheHeadingColor_AndReset_TheMarkerNeverDependsOnColor()
        {
            Choose(Terminal(new[] { Down, Down, Enter }, Caps(Color: true)));

            //the heading (Green, reset), then each marked row (Green, reset); an unmarked row is written without color
            Assert.That(Colors, Is.EqualTo(new[] { "Green", "reset", "Green", "reset", "Green", "reset" }));
            Assert.That(Written, Does.Contain("> 2. Bravo"));
        }

        [Test]
        public void WithoutColor_NO_COLOR_TheMarkerAloneShowsTheMark_NoColorAtAll()
        {
            Choose(Terminal(new[] { Down, Enter }, Caps(Color: false)));

            Assert.That(Colors, Is.Empty);
            Assert.That(Written, Does.Contain("\r> 1. Alpha"));
        }

        // ---- where the numbers alone are used ----

        private static IEnumerable<TestCaseData> NoMark()
        {
            yield return new TestCaseData(new ConsoleUi.Capabilities { OutputIsTerminal = true, InputIsTerminal = true, ControlSequences = false, Width = 100, WidthReported = true }).SetName("ADumbTerminal_OrOneWithoutTERM");
            yield return new TestCaseData(new ConsoleUi.Capabilities { OutputIsTerminal = false, InputIsTerminal = true, ControlSequences = false, Width = int.MaxValue }).SetName("RedirectedOutput");
            yield return new TestCaseData(new ConsoleUi.Capabilities { OutputIsTerminal = true, InputIsTerminal = false, ControlSequences = true, Width = 100, WidthReported = true }).SetName("RedirectedInput");
            yield return new TestCaseData(new ConsoleUi.Capabilities { OutputIsTerminal = true, InputIsTerminal = true, ControlSequences = true, Width = 80, WidthReported = false }).SetName("AWidthNotReported");
        }

        [TestCaseSource(nameof(NoMark))]
        public void WhereTheTerminalCantShowAMark_TheArrowsDoNothing_NoControlSequenceIsWritten_AndTheNumbersWork(ConsoleUi.Capabilities With)
        {
            PromptResult<int> Result = Choose(Terminal(new[] { Down, Down, Enter, Up, Char('3'), Enter }, With));

            Assert.That(Result.Value, Is.EqualTo(2));
            Assert.That(Sequences(Written), Is.Zero);
            Assert.That(Written, Does.Contain(InteractiveWording.NoChoice(5)), "Enter after arrows chose nothing");
        }

        [TestCaseSource(nameof(NoMark))]
        public void WhereTheTerminalCantShowAMark_ItSaysSo_AndTheConsolesWriterRefusesToMove(ConsoleUi.Capabilities With)
        {
            ConsoleTerminal T = Terminal(Array.Empty<ConsoleKeyInfo>(), With);

            Assert.That(T.CanMarkChoices, Is.False);
            Assert.That(T.MarkChoiceRow(2, "> 1. Alpha", true, 10), Is.False, "the terminal's own check");
            if (!With.Interactive || !With.ControlSequences)
            {
                Assert.That(ConsoleUi.OverwriteRowAbove(With, 2, "> 1. Alpha", ConsoleColor.Green, 10), Is.False, "the writer's own check");
            }
            Assert.That(Written, Is.Empty);
            Assert.That(Colors, Is.Empty);
        }

        [Test]
        public void ACapableTerminal_SaysItCanMark_AndTheWriterMovesOnlyWithinWhatWasWritten()
        {
            ConsoleTerminal T = Terminal(Array.Empty<ConsoleKeyInfo>());

            Assert.That(T.CanMarkChoices, Is.True);
            Assert.That(ConsoleUi.OverwriteRowAbove(ConsoleUi.Current, 0, "x", null, 1), Is.False, "no row above: nothing to move to");
            Assert.That(ConsoleUi.OverwriteRowAbove(ConsoleUi.Current, 3, "  2. Bravo", null, 29), Is.True);
            Assert.That(Written, Is.EqualTo(Esc + "[3A\r  2. Bravo" + Esc + "[3B" + Esc + "[30G"));
        }

        [Test]
        public void AWindowWhoseWidthIsNoLongerUsable_MarksNothing_AndAMarkMadeBeforeIsGivenUp()
        {
            int Columns = 100;
            ConsoleTerminal T = Terminal(new[] { Down, Enter, Char('2'), Enter }, Width: () => Columns);
            Columns = 19;
            Assert.That(T.CanMarkChoices, Is.False, "narrowed below 20 columns since the start");
            Assert.That(Choose(T).Value, Is.EqualTo(1), "2 typed (the index from 0)");
            Assert.That(Sequences(Written), Is.Zero);

            Out.GetStringBuilder().Clear();
            Columns = 100;
            var Keys = new Queue<Func<ConsoleKeyInfo>>(new Func<ConsoleKeyInfo>[] { () => Down, () => { Columns = 501; return Down; }, () => Enter, () => Char('1'), () => Enter });
            ConsoleUi.Current = Caps();
            var Live = new ConsoleTerminal(ConsoleUi.Current, () => Keys.Count > 0 ? Keys.Dequeue()() : (ConsoleKeyInfo?)null, () => false, V => { },
                () => Keys.Count > 0, () => Columns, () => 40);
            Assert.That(Choose(Live).Value, Is.EqualTo(0), "the mark given up: Enter asked for a number, and 1 was typed");
            Assert.That(Regex.Matches(Written, MarkWrite).Count, Is.EqualTo(1), "only the first mark was written; then the window was wider than 500 columns");
            Assert.That(Written, Does.Contain(InteractiveWording.NoChoice(5)));
        }

        [Test]
        public void AHeightNotReported_OrTooFewRowsForTheChoices_MarksNothing()
        {
            Choose(Terminal(new[] { Down, Enter, Char('1'), Enter }, Height: () => 0));
            Assert.That(Sequences(Written), Is.Zero, "height not known");

            Out.GetStringBuilder().Clear();
            Choose(Terminal(new[] { Down, Enter, Char('1'), Enter }, Height: () => 6), Five);
            Assert.That(Sequences(Written), Is.Zero, "five choices and the question need six rows: one less than a screen of six would scroll");

            Out.GetStringBuilder().Clear();
            Choose(Terminal(new[] { Down, Enter }, Height: () => 7), Five);
            Assert.That(Written, Does.Contain("> 1. Alpha"), "seven rows hold them");
        }

        [Test]
        public void TextWhoseWidthOnTheScreenIsNotCertain_IsNotMarked()
        {
            PromptResult<int> Result = Choose(Terminal(new[] { Down, Enter, Char('2'), Enter }), new[] { "Plain", "東京.yaml" });

            Assert.That(Result.Value, Is.EqualTo(1));
            Assert.That(Sequences(Written), Is.Zero);
            Assert.That(InteractiveChoiceMarker.SingleWidth("Crème brûlée (2).yaml"), Is.True, "Latin letters are one column");
            Assert.That(InteractiveChoiceMarker.SingleWidth("é"), Is.False, "a combining mark");
            Assert.That(InteractiveChoiceMarker.SingleWidth("\U0001F3D5"), Is.False, "an emoji");
        }

        [Test]
        public void AResizeDuringTheQuestion_GivesTheMarkUp_TheNumbersGoOn()
        {
            int Columns = 100;
            PromptResult<int> Result = Choose(Terminal(new[] { Down, Down, Enter, Char('5'), Enter }, Width: () => Columns, Height: () => 40), Five);
            Assert.That(Result.Value, Is.EqualTo(1), "no resize: the mark");

            Out.GetStringBuilder().Clear();
            var Queue = new Queue<ConsoleKeyInfo>(new[] { Down, Down, Enter, Char('5'), Enter });
            ConsoleUi.Current = Caps();
            int Moves = 0;
            var T = new ConsoleTerminal(ConsoleUi.Current, () =>
            {
                ConsoleKeyInfo K = Queue.Dequeue();
                if (K.Key == ConsoleKey.DownArrow && ++Moves == 2)
                {
                    Columns = 60;
                }
                return K;
            }, () => false, V => { }, () => Queue.Count > 0, () => Columns, () => 40);
            Result = Choose(T, Five);

            Assert.That(Regex.Matches(Written, Regex.Escape(Esc + "[")).Count, Is.EqualTo(3), "the first mark only (one move: up, down, column)");
            Assert.That(Written, Does.Contain(InteractiveWording.NoChoice(5)), "given up: Enter alone chose nothing");
            Assert.That(Result.Value, Is.EqualTo(4));
        }

        // ---- narrow, wide and wrapped ----

        [Test]
        public void OnANarrowTerminal_WrappedChoicesAreCountedRowByRow_AndTheMarkLandsOnEachChoicesFirstRow()
        {
            var Long = new[] { "Short", "A choice whose words take more than one row of a forty-column terminal to show", "Last" };
            Choose(Terminal(new[] { Down, Down, Down, Enter }, Caps(Width: 40), Width: () => 40), Long);

            List<string> Wrapped = ConsoleUi.Wrap("  2. " + Long[1], 40, "      ");
            Assert.That(Wrapped.Count, Is.EqualTo(3), "the long choice is three rows");
            //Short is 1 row, the long one 3, Last 1, the question 1: from Short's row up 5, from the long one's first row 4, Last 1
            string W = Written;
            Assert.That(W, Does.Contain(Esc + "[5A\r> 1. Short"));
            Assert.That(W, Does.Contain(Esc + "[4A\r> 2. A choice whose words take more"));
            Assert.That(W, Does.Contain(Esc + "[1A\r> 3. Last"));
            Assert.That(W.Split('\n').All(L => L.Replace("\r", string.Empty).Length <= 40 || L.Contains(Esc)), Is.True, "no written line wider than the terminal");
        }

        [Test]
        public void AQuestionEndingExactlyAtTheEdge_IsNotMarked()
        {
            //"Choose a number from 1 to 5: " is 29 characters: on 29 columns the cursor waits at the edge
            Choose(Terminal(new[] { Down, Enter, Char('1'), Enter }, Caps(Width: 29), Width: () => 29), Five);

            Assert.That(Sequences(Written), Is.Zero);
        }

        [Test]
        public void OnAWideTerminal_TheMarkIsTheSame()
        {
            Choose(Terminal(new[] { Up, Enter }, Caps(Width: 300), Width: () => 300, Height: () => 120));

            Assert.That(Written, Does.Contain(Esc + "[1A\r> 5. Echo" + Esc + "[1B" + Esc + "[30G"));
        }

        // ---- what keeps asking as before ----

        [Test]
        public void Esc_CtrlC_AndTheEndOfTheInput_WithAChoiceMarked_EndTheQuestionAsBefore()
        {
            Assert.That(Choose(Terminal(new[] { Down, Escape })).End, Is.EqualTo(PromptEnd.Cancelled));
            Assert.That(Choose(Terminal(new[] { Down, CtrlC })).End, Is.EqualTo(PromptEnd.Interrupted));
            Assert.That(Choose(Terminal(new[] { Down, CtrlD })).End, Is.EqualTo(PromptEnd.EndOfInput));
            Assert.That(Choose(Terminal(new[] { Down })).End, Is.EqualTo(PromptEnd.EndOfInput), "the keys end: the end of the input");
        }

        [Test]
        public void TextSecretsAndYesOrNo_NeverMarkAnything_AndTheArrowsStayIgnoredThere()
        {
            var P = new InteractivePrompts(Terminal(new[] { Down, Char('a'), Enter, Down, Char('s'), Char('x'), Up, Enter, Down, Char('y'), Enter }));

            Assert.That(P.Text("A name", true).Value, Is.EqualTo("a"));
            PromptResult<SecretText> Secret = P.Secret("A secret");
            Assert.That(Secret.Value!.Length, Is.EqualTo(2));
            Assert.That(P.Confirm("Go on?", false).Value, Is.True);
            Assert.That(Sequences(Written), Is.Zero);
            Assert.That(Written.Contains("sx", StringComparison.Ordinal), Is.False, "the secret is never written back");
        }

        // ---- the console itself: every main-menu choice, either way ----

        private InteractiveSession Session(InteractiveTerminal T) =>
            new InteractiveSession(T, typeof(InteractiveConsole).Assembly, () => new DateTime(2026, 11, 29, 12, 0, 0, DateTimeKind.Utc),
                () => new CampertronInternalConfig { ConfigPath = Path.Join(Root, "CampertronConfig"), CachePath = Path.Join(Root, "CampertronCache"), ContainerMode = false });

        [Test]
        public void EveryMainMenuChoice_ReachedByArrowsOrByItsNumber_RunsTheSameAction()
        {
            List<InteractiveMenuItem> Real = InteractiveConsole.MainMenu();
            for (int N = 1; N <= Real.Count; N++)
            {
                foreach (bool Arrows in new[] { false, true })
                {
                    var Ran = new List<string>();
                    var Items = Real.Select(Item => new InteractiveMenuItem(Item.Label, S => { Ran.Add(Item.Label); return InteractiveStep.Exit; })).ToList();
                    IEnumerable<ConsoleKeyInfo> Keys = Arrows ? Repeat(Down, N).Append(Enter) : Typed(N + "\r");
                    Out.GetStringBuilder().Clear();
                    Assert.That(InteractiveConsole.Run(Session(Terminal(Keys)), Items), Is.EqualTo(0));
                    Assert.That(Ran, Is.EqualTo(new[] { Real[N - 1].Label }), (Arrows ? "arrows to " : "the number ") + N);
                }
            }
        }

        [Test]
        public void TheIntroduction_TellsOfTheArrows_OnlyWhereTheyMark()
        {
            InteractiveConsole.Run(Session(Terminal(Typed("11\r"))));
            Assert.That(Words, Does.Contain(InteractiveWording.ArrowsIntroduction));

            Out.GetStringBuilder().Clear();
            InteractiveConsole.Run(Session(Terminal(Typed("11\r"), Caps(Sequences: false))));
            Assert.That(Words, Does.Not.Contain("Up and Down arrows"));

            Out.GetStringBuilder().Clear();
            ConsoleTerminal NoHeight = Terminal(Typed("11\r"), Height: () => 0);
            Assert.That(NoHeight.CanMarkChoices, Is.False, "a height not reported");
            InteractiveConsole.Run(Session(NoHeight));
            Assert.That(Words, Does.Not.Contain("Up and Down arrows"), "never told of arrows that can't mark");
            Assert.That(InteractiveWording.HelpLines.Any(L => L.Contains("Up and Down arrows", StringComparison.Ordinal) && L.Contains("A number always works", StringComparison.Ordinal)), Is.True);
        }

        [Test]
        public void TheRealMenus_AreDrivenByArrows_ExportAndImport_BackAndExit()
        {
            //Export and Import (9) by arrows, its Back to the main menu by Up (the last), Exit by Up (the last)
            var Keys = Repeat(Down, 9).Append(Enter).Concat(new[] { Up, Enter }).Concat(new[] { Up, Enter });
            int Code = InteractiveConsole.Run(Session(Terminal(Keys)));

            Assert.That(Code, Is.EqualTo(0));
            string W = Transcript;
            Assert.That(W, Does.Contain("Choose a number from 1 to 11: 9"));
            Assert.That(W, Does.Contain("Export or import"));
            //since v0.4.0's phase 22 (D150) its menu has Beam's two choices too: Back is the fifth
            Assert.That(W, Does.Contain("Choose a number from 1 to 5: 5"));
            Assert.That(W, Does.Contain("Choose a number from 1 to 11: 11"));
            Assert.That(Directory.Exists(Path.Join(Root, "CampertronConfig")), Is.False, "nothing created by choosing");
        }

        [Test]
        public void AtTheMainMenu_CtrlC_AfterAMark_StillEndsTheConsoleWith130_AndTheEndOfTheInputWith0()
        {
            Assert.That(InteractiveConsole.Run(Session(Terminal(new[] { Down, Down, CtrlC }))), Is.EqualTo(130));
            Assert.That(Err.ToString(), Does.Contain("Stopped."));
            Assert.That(InteractiveConsole.Run(Session(Terminal(new[] { Down, CtrlD }))), Is.EqualTo(0));
        }

        // ---- one selector: nothing else in the interactive console decides a choice or reads an arrow ----

        private static string Library()
        {
            for (DirectoryInfo? At = new DirectoryInfo(AppContext.BaseDirectory); At != null; At = At.Parent)
            {
                if (File.Exists(Path.Join(At.FullName, "Campertron.sln")))
                {
                    return Path.Join(At.FullName, "CampertronLibrary", "function", "Interactive");
                }
            }
            Assert.Fail("the repository was not found above the test folder");
            return string.Empty;
        }

        [Test]
        public void OneSelector_TheNumbersAreJudgedOnlyByChoose_TheArrowsReadOnlyByTheLineEditor_TheMarkWrittenOnlyByTheMarker()
        {
            var Files = Directory.GetFiles(Library(), "*.cs", SearchOption.AllDirectories).ToDictionary(F => Path.GetRelativePath(Library(), F), File.ReadAllText);
            Assert.That(Files.Where(F => F.Value.Contains("TryNumber(", StringComparison.Ordinal)).Select(F => F.Key).ToArray(), Is.EqualTo(new[] { "InteractivePrompts.cs" }));
            Assert.That(Files.Where(F => Regex.IsMatch(F.Value, @"ConsoleKey\.(UpArrow|DownArrow)")).Select(F => F.Key).ToArray(), Is.EqualTo(new[] { "InteractiveTerminal.cs" }));
            Assert.That(Files.Where(F => F.Value.Contains("MarkChoiceRow(", StringComparison.Ordinal)).Select(F => F.Key).Order(StringComparer.Ordinal).ToArray(),
                Is.EqualTo(new[] { "InteractiveChoiceMarker.cs", "InteractiveTerminal.cs" }));
            Assert.That(Files.Where(F => F.Value.Contains("ReadChoice(", StringComparison.Ordinal)).Select(F => F.Key).Order(StringComparer.Ordinal).ToArray(),
                Is.EqualTo(new[] { "InteractivePrompts.cs", "InteractiveTerminal.cs" }));
            Assert.That(Files.Where(F => Regex.IsMatch(F.Value, @"\bReadLine\b")).Select(F => F.Key).Order(StringComparer.Ordinal).ToArray(),
                Is.EqualTo(new[] { "InteractivePrompts.cs", "InteractiveTerminal.cs" }), "every answer is a prompt's");
        }
    }
}
