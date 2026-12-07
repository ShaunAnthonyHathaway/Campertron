using System.Text.RegularExpressions;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Interactive;
using CampertronLibrary.function.Interactive.Campgrounds;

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

        // Start: phase 19a's tests below are of a choice that starts with nothing marked (ChoiceStart.NothingMarked, D166's
        // exceptions); D166's own tests of a menu that starts on its first choice pass ChoiceStart.FirstMarked
        private PromptResult<int> Choose(ConsoleTerminal T, IReadOnlyList<string>? Options = null, int? Attempts = InteractivePrompts.DefaultAttempts,
            ChoiceStart Start = ChoiceStart.NothingMarked) =>
            new InteractivePrompts(T).Choose("Pick one", Options ?? Five, Start, Attempts);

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

        // ---- D166: a menu that starts on its first choice (ChoiceStart.FirstMarked) ----

        private PromptResult<int> First(ConsoleTerminal T, IReadOnlyList<string>? Options = null) => Choose(T, Options, Start: ChoiceStart.FirstMarked);

        [Test]
        public void D166_FirstMarked_MarksTheFirstChoice_AsSoonAsTheMenuIsShown_BeforeAnyKey()
        {
            First(Terminal(Array.Empty<ConsoleKeyInfo>()));

            string W = Written;
            string Question = "Choose a number from 1 to 5: ";
            string After = W.Substring(W.IndexOf(Question, StringComparison.Ordinal) + Question.Length);
            //the first choice's row written again with its marker and the cursor back at the answer: exactly Down's first write
            //from nothing marked (phase 19a's), before the first key; then the end of the input
            Assert.That(After, Is.EqualTo(Esc + "[5A\r> 1. Alpha" + Esc + "[5B" + Esc + "[30G" + Environment.NewLine));
            Assert.That(W.IndexOf("  1. Alpha", StringComparison.Ordinal), Is.LessThan(W.IndexOf(Question, StringComparison.Ordinal)), "the choices written as always, then marked");
        }

        [Test]
        public void D166_FirstMarked_EnterAlone_TakesTheFirstChoice_WrittenBackAsIfTyped()
        {
            PromptResult<int> Result = First(Terminal(new[] { Enter }));

            Assert.That((Result.End, Result.Value), Is.EqualTo((PromptEnd.Answered, 0)));
            Assert.That(Transcript, Does.Contain("Choose a number from 1 to 5: 1" + Environment.NewLine));
            Assert.That(Written, Does.Not.Contain(InteractiveWording.NoChoice(5)));
        }

        [TestCase(0, 1)]
        [TestCase(1, 2)]
        [TestCase(2, 3)]
        [TestCase(4, 5)]
        [TestCase(9, 5)]
        public void D166_FirstMarked_DownMovesFromTheFirst_AndStopsAtTheLast(int Downs, int Expected)
        {
            PromptResult<int> Result = First(Terminal(Repeat(Down, Downs).Append(Enter)));

            Assert.That(Result.Value, Is.EqualTo(Expected - 1));
            Assert.That(Transcript, Does.Contain("Choose a number from 1 to 5: " + Expected + Environment.NewLine));
        }

        [Test]
        public void D166_FirstMarked_DownToTheSecond_WritesTheFirstUnmarked_AndTheSecondMarked()
        {
            First(Terminal(new[] { Down, Enter }));

            string W = Written;
            string Question = "Choose a number from 1 to 5: ";
            string After = W.Substring(W.IndexOf(Question, StringComparison.Ordinal) + Question.Length);
            Assert.That(After, Is.EqualTo(
                Esc + "[5A\r> 1. Alpha" + Esc + "[5B" + Esc + "[30G" +
                Esc + "[5A\r  1. Alpha" + Esc + "[5B" + Esc + "[30G" +
                Esc + "[4A\r> 2. Bravo" + Esc + "[4B" + Esc + "[30G" +
                "2" + Environment.NewLine));
        }

        [TestCase(1)]
        [TestCase(3)]
        public void D166_FirstMarked_UpAtTheFirstChoice_StaysThere_NothingMoreWritten(int Ups)
        {
            PromptResult<int> Result = First(Terminal(Repeat(Up, Ups).Append(Enter)));

            Assert.That(Result.Value, Is.EqualTo(0), "the mark stops at the first choice: it does not wrap to the last");
            Assert.That(Regex.Matches(Written, MarkWrite).Count, Is.EqualTo(1), "only the first mark: Up at the first choice writes nothing");
        }

        [Test]
        public void D166_FirstMarked_DownThenUp_ReturnsToTheFirst()
        {
            Assert.That(First(Terminal(new[] { Down, Down, Up, Up, Enter })).Value, Is.EqualTo(0));
        }

        [TestCase("1", 0)]
        [TestCase("3", 2)]
        [TestCase("5", 4)]
        public void D166_FirstMarked_ATypedNumber_StillWins(string Number, int Expected)
        {
            Assert.That(First(Terminal(Typed(Number).Append(Enter))).Value, Is.EqualTo(Expected));
            Out.GetStringBuilder().Clear();
            Assert.That(First(Terminal(new[] { Down, Down }.Concat(Typed(Number)).Append(Enter))).Value, Is.EqualTo(Expected), "after arrows too");
        }

        [Test]
        public void D166_FirstMarked_EveryNumberAndItsMark_GiveTheSameChoice()
        {
            for (int N = 1; N <= Five.Length; N++)
            {
                int Typed_ = First(Terminal(Typed(N.ToString()).Append(Enter))).Value;
                int ByDown = First(Terminal(Repeat(Down, N - 1).Append(Enter))).Value;
                Assert.That((Typed_, ByDown), Is.EqualTo((N - 1, N - 1)), "choice " + N);
            }
        }

        [Test]
        public void D166_FirstMarked_AnAnswerThatCantBeUsed_IsToldAsBefore_AndTheNextRoundStartsOnTheFirstChoiceAgain()
        {
            PromptResult<int> Result = First(Terminal(new[] { Down, Char('9'), Enter, Enter }));

            Assert.That(Written, Does.Contain(InteractiveWording.NotAChoice(5)), "the typed 9 is the answer, not the mark");
            Assert.That(Result.Value, Is.EqualTo(0), "the new round starts on the first choice: Enter alone takes it");
            Assert.That(Regex.Matches(Written, Regex.Escape("\r> 1. Alpha")).Count, Is.EqualTo(2), "marked at the start of each round");
        }

        [TestCaseSource(nameof(NoMark))]
        public void D166_FirstMarked_WhereTheTerminalCantShowAMark_NothingIsMarked_AndEnterAsksForANumber(ConsoleUi.Capabilities With)
        {
            PromptResult<int> Result = First(Terminal(new[] { Enter, Char('3'), Enter }, With));

            Assert.That(Result.Value, Is.EqualTo(2));
            Assert.That(Sequences(Written), Is.Zero, "no control sequence: the choices as they always were");
            Assert.That(Written, Does.Contain(InteractiveWording.NoChoice(5)), "Enter alone chose nothing");
        }

        [Test]
        public void D166_FirstMarked_AHeightNotReported_TooFewRows_OrAWidthNotCertain_MarksNothing()
        {
            First(Terminal(new[] { Enter, Char('1'), Enter }, Height: () => 0));
            Assert.That(Sequences(Written), Is.Zero, "height not known");

            Out.GetStringBuilder().Clear();
            First(Terminal(new[] { Enter, Char('1'), Enter }, Height: () => 6), Five);
            Assert.That(Sequences(Written), Is.Zero, "a list taller than the screen");

            Out.GetStringBuilder().Clear();
            First(Terminal(new[] { Enter, Char('1'), Enter }), new[] { "東京.yaml", "Plain" });
            Assert.That(Sequences(Written), Is.Zero, "text whose width on the screen is not certain");

            Out.GetStringBuilder().Clear();
            First(Terminal(new[] { Enter, Char('1'), Enter }, Caps(Width: 29), Width: () => 29), Five);
            Assert.That(Sequences(Written), Is.Zero, "a question ending exactly at the edge");
        }

        [Test]
        public void D166_FirstMarked_ANarrowedWindow_MarksNothing_AndTheNumbersGoOn()
        {
            int Columns = 100;
            ConsoleTerminal T = Terminal(new[] { Enter, Char('2'), Enter }, Width: () => Columns);
            Columns = 19;
            Assert.That(First(T).Value, Is.EqualTo(1));
            Assert.That(Sequences(Written), Is.Zero);
            Assert.That(Written, Does.Contain(InteractiveWording.NoChoice(5)));
        }

        [Test]
        public void D166_FirstMarked_WithColor_TheMarkedRowIsInTheHeadingColor_WithoutColorTheMarkerAlone()
        {
            First(Terminal(new[] { Enter }, Caps(Color: true)));
            Assert.That(Colors, Is.EqualTo(new[] { "Green", "reset", "Green", "reset" }), "the heading, then the first choice marked");

            Out.GetStringBuilder().Clear();
            Colors.Clear();
            First(Terminal(new[] { Enter }, Caps(Color: false)));
            Assert.That(Colors, Is.Empty, "NO_COLOR: no color at all");
            Assert.That(Written, Does.Contain("\r> 1. Alpha"), "the marker shows the mark without color");
        }

        [Test]
        public void D166_FirstMarked_Esc_CtrlC_AndTheEndOfTheInput_EndTheQuestionAsBefore()
        {
            Assert.That(First(Terminal(new[] { Escape })).End, Is.EqualTo(PromptEnd.Cancelled));
            Assert.That(First(Terminal(new[] { CtrlC })).End, Is.EqualTo(PromptEnd.Interrupted));
            Assert.That(First(Terminal(new[] { CtrlD })).End, Is.EqualTo(PromptEnd.EndOfInput));
            Assert.That(First(Terminal(Array.Empty<ConsoleKeyInfo>())).End, Is.EqualTo(PromptEnd.EndOfInput));
        }

        [Test]
        public void D166_FirstMarked_OnceTheInputHasEnded_NothingIsMarked()
        {
            var P = new InteractivePrompts(Terminal(Array.Empty<ConsoleKeyInfo>()));
            P.Continue();
            Out.GetStringBuilder().Clear();

            Assert.That(P.Choose("Pick one", Five, ChoiceStart.FirstMarked).End, Is.EqualTo(PromptEnd.EndOfInput));
            Assert.That(Regex.IsMatch(Written, MarkWrite), Is.False, "the input ended at a continuation: no mark is written");
        }

        [Test]
        public void D166_NothingMarked_IsPhase19asChoice_Unchanged()
        {
            PromptResult<int> Result = Choose(Terminal(new[] { Enter, Down, Down, Enter }), Start: ChoiceStart.NothingMarked);

            Assert.That(Written, Does.Contain(InteractiveWording.NoChoice(5)), "Enter alone chose nothing");
            Assert.That(Result.Value, Is.EqualTo(1), "Down from nothing marked marks the first, then the second");
            Out.GetStringBuilder().Clear();
            Assert.That(Choose(Terminal(new[] { Up, Enter }), Start: ChoiceStart.NothingMarked).Value, Is.EqualTo(4), "Up from nothing marked: the last");
        }

        // Shaun's finding on candidate #204: the main menu opened with nothing marked. Since D166 it opens on Status, marked
        [Test]
        public void D166_TheMainMenu_OpensWithStatusMarked_AndEnterAloneOpensStatus()
        {
            int Code = InteractiveConsole.Run(Session(Terminal(new[] { Enter, Enter }.Concat(Typed("11\r")))));

            Assert.That(Code, Is.EqualTo(0));
            string W = Written;
            int Menu = W.IndexOf("Choose a number from 1 to 11: ", StringComparison.Ordinal);
            Assert.That(Menu, Is.GreaterThan(0));
            Assert.That(W.Substring(Menu), Does.StartWith("Choose a number from 1 to 11: " + Esc + "[11A\r> 1. Status" + Esc + "[11B" + Esc + "[31G"),
                "Status marked as soon as the menu is shown, before a key");
            Assert.That(Transcript, Does.Contain("Choose a number from 1 to 11: 1" + Environment.NewLine), "Enter alone took Status, written back as if typed");
            Assert.That(Words, Does.Contain("Status"));
            Assert.That(Words, Does.Contain(InteractiveWording.ArrowsIntroduction));
        }

        // every numbered choice in the interactive console says how it starts; the ones that start with nothing marked are
        // exactly D166's exceptions, each where Enter alone would change something at once or confirm a risk
        [Test]
        public void D166_EveryNumberedChoice_SaysHowItStarts_AndTheExceptionsAreExactlyTheListedOnes()
        {
            string Folder = Library();
            var NothingMarked = new Dictionary<string, int>();
            int Calls = 0;
            foreach (string File_ in Directory.EnumerateFiles(Folder, "*.cs", SearchOption.AllDirectories))
            {
                //the code only: a comment that names a start is no call's start
                string Text = Regex.Replace(File.ReadAllText(File_), @"//[^\n]*", "");
                foreach (Match Call in Regex.Matches(Text, @"Prompts\.Choose\(([^;]*);"))
                {
                    Calls++;
                    Assert.That(Call.Groups[1].Value, Does.Match(@"ChoiceStart\.(FirstMarked|NothingMarked)|, Start\)"), Path.GetFileName(File_) + ": " + Call.Value);
                }
                int Count = Regex.Matches(Text, @"ChoiceStart\.NothingMarked").Count;
                if (Count > 0 && Path.GetFileName(File_) != "InteractivePrompts.cs")
                {
                    NothingMarked[Path.GetFileName(File_)] = Count;
                }
            }
            Assert.That(Calls, Is.EqualTo(30), "the numbered choices of the interactive console");
            Assert.That(NothingMarked, Is.EquivalentTo(new Dictionary<string, int>
            {
                //the form's choices while the file changed on disk (a conflict's resolution acts at once), a setting's value,
                //a list's row to remove or move (three), Web.yaml's save with the password off
                ["InteractiveSettingsForm.cs"] = 6,
                //the days, a filter's values (both check and uncheck), the campground a search gets, a value to remove
                ["InteractiveSearchForm.cs"] = 4,
                //Results' search files to run (check and uncheck; Start search runs without a y)
                ["InteractiveResults.cs"] = 1,
                //Monitoring's actions while Stop is the first (it stops without a y)
                ["InteractiveMonitoring.cs"] = 1,
                //Export's search files, Export's and Import's files and secrets (check and uncheck)
                ["InteractiveTransfer.cs"] = 1,
                ["InteractiveTransferExport.cs"] = 1,
                ["InteractiveTransferImport.cs"] = 1,
                //the network address Beam listens on: none is a default
                ["InteractiveBeam.cs"] = 1
            }));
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
                    //since D166 the main menu starts on its first choice: N - 1 presses of Down reach the Nth
                    IEnumerable<ConsoleKeyInfo> Keys = Arrows ? Repeat(Down, N - 1).Append(Enter) : Typed(N + "\r");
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
            //Export and Import (9) by arrows, its Back to the main menu (the fifth) and Exit (the eleventh) by Down; since D166
            //each menu starts on its first choice (8 presses reach the ninth), and Up there stays on the first
            var Keys = Repeat(Down, 8).Append(Enter).Concat(new[] { Up }).Concat(Repeat(Down, 4)).Append(Enter).Concat(Repeat(Down, 10)).Append(Enter);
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

        // ---- v0.6.0's PR 1 (Parity Sync; the audit's PS-14): a full part of a paged list and the terminal's height ----
        //
        // A characterization, nothing changed: a list of the console is shown 25 entries at a time. A full part of a longer
        // list is 25 entries, "Show the next ...", "Find in this list" and the way back: 28 choices and the question, 29
        // rows. A choice is marked only where all its rows and one more fit the screen, so a terminal of 24 rows (the common
        // default) never marks a full part: the arrows do nothing there, Enter alone asks for a number, and a number with
        // Enter works as everywhere. Nothing on the screen says the arrows are off; what is written is what a terminal that
        // can mark shows before its first mark.

        private static readonly string[] Thirty = Enumerable.Range(1, 30).Select(N => "Campground " + N.ToString("00", System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        private const int FullPartChoices = 28;

        private static (ListEnd End, int Index) ShowTheList(ConsoleTerminal T, IReadOnlyList<string>? Entries = null) =>
            new InteractiveCampgroundList(Entries ?? Thirty).Show(new InteractivePrompts(T), "Campgrounds", true, "Back");

        [TestCase(24)]
        [TestCase(25)]
        [TestCase(29)]
        public void PS14_OnATerminalTooShortForAFullPart_TheArrowsDoNothing_EnterAloneAsksForANumber_AndANumberWithEnterWorks(int Height)
        {
            (ListEnd End, int Index) = ShowTheList(Terminal(new[] { Down, Down, Enter, Up, Char('3'), Enter }, Height: () => Height));

            Assert.That((End, Index), Is.EqualTo((ListEnd.Chosen, 2)), "the number typed, not what the arrows would have reached");
            Assert.That(Sequences(Written), Is.Zero, "no mark was written");
            Assert.That(Written, Does.Not.Contain("> 1. "), "the first choice is not marked, though the list starts on it elsewhere");
            Assert.That(Regex.Matches(Written, Regex.Escape(InteractiveWording.NoChoice(FullPartChoices))).Count, Is.EqualTo(1), "Enter after the arrows chose nothing: the number is asked for");
        }

        [TestCase(30)]
        [TestCase(40)]
        public void PS14_WhereAFullPartFits_ItsFirstChoiceIsMarked_AndTheArrowsAndEnterTakeAChoice(int Height)
        {
            (ListEnd End, int Index) = ShowTheList(Terminal(new[] { Down, Down, Enter }, Height: () => Height));

            Assert.That((End, Index), Is.EqualTo((ListEnd.Chosen, 2)));
            Assert.That(Written, Does.Contain("> 1. Campground 01").And.Contain("> 3. Campground 03"));
            Assert.That(Written, Does.Not.Contain(InteractiveWording.NoChoice(FullPartChoices)));
        }

        [Test]
        public void PS14_TheShortTerminal_IsToldNothingAboutIt_ItsScreenIsTheOtherOnesBeforeAMark()
        {
            ShowTheList(Terminal(new[] { Char('3'), Enter }, Height: () => 24));
            string Short = Written;
            Out.GetStringBuilder().Clear();
            ShowTheList(Terminal(new[] { Char('3'), Enter }, Height: () => 40));

            Assert.That(Short, Is.EqualTo(Transcript), "the same words and rows as a terminal that marks, its marks taken out");
            Assert.That(Short, Does.Not.Contain("arrow").IgnoreCase.And.Not.Contain("mark").IgnoreCase.And.Not.Contain("rows").IgnoreCase, "no word about the arrows or the height");
        }

        // the shorter lists: a list of 21 entries or fewer (with its way back and the question, 23 rows) is marked on 24 rows
        [TestCase(21, 24, true)]
        [TestCase(22, 24, false)]
        [TestCase(25, 27, false)]
        [TestCase(25, 28, true)]
        public void PS14_AListThatIsNotPaged_IsMarkedWhereItsEntriesTheWayBackAndTheQuestionFit(int Entries, int Height, bool Marked)
        {
            ShowTheList(Terminal(new[] { Char('1'), Enter }, Height: () => Height), Thirty.Take(Entries).ToArray());

            Assert.That(Written.Contains("> 1. Campground 01", StringComparison.Ordinal), Is.EqualTo(Marked));
        }

        // the other terminals that mark nothing (a redirected output or input, one without control sequences, a width not
        // reported): a full part is the same there at any height, and the numbers work
        [TestCaseSource(nameof(NoMark))]
        public void PS14_WhereTheTerminalMarksNothingAnyway_AFullPartIsChosenByItsNumber(ConsoleUi.Capabilities With)
        {
            (ListEnd End, int Index) = ShowTheList(Terminal(new[] { Down, Char('2'), Char('5'), Enter }, With, Height: () => 60));

            Assert.That((End, Index), Is.EqualTo((ListEnd.Chosen, 24)));
            Assert.That(Sequences(Written), Is.Zero);
        }
    }
}
