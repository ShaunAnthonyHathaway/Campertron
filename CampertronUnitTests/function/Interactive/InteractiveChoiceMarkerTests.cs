using System.Text.RegularExpressions;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Interactive;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.Interactive.Campgrounds;
using CampertronLibrary.function.Interactive.Results;
using CampertronLibrary.function.Interactive.Transfer;
using CampertronUnitTests.function.Forms;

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
        // since D191 a question asked again draws the screen again where the terminal can (the visible screen's clear): every
        // other control sequence is a mark
        private static int Marks(string Text) => Sequences(Text.Replace(ConsoleUi.ClearSequence, string.Empty));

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
            Assert.That(Marks(Written), Is.Zero, "no arrow pressed: nothing but the plain choice");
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
            Assert.That(Marks(Written), Is.Zero, "five choices and the question need six rows: one less than a screen of six would scroll");

            Out.GetStringBuilder().Clear();
            Choose(Terminal(new[] { Down, Enter }, Height: () => 7), Five);
            Assert.That(Written, Does.Contain("> 1. Alpha"), "seven rows hold them");
        }

        [Test]
        public void TextWhoseWidthOnTheScreenIsNotCertain_IsNotMarked()
        {
            PromptResult<int> Result = Choose(Terminal(new[] { Down, Enter, Char('2'), Enter }), new[] { "Plain", "東京.yaml" });

            Assert.That(Result.Value, Is.EqualTo(1));
            Assert.That(Marks(Written), Is.Zero);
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

            Assert.That(Regex.Matches(Written.Replace(ConsoleUi.ClearSequence, string.Empty), Regex.Escape(Esc + "[")).Count, Is.EqualTo(3), "the first mark only (one move: up, down, column)");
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

            Assert.That(Marks(Written), Is.Zero);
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
            Assert.That(Marks(Written), Is.Zero, "a list taller than the screen");

            Out.GetStringBuilder().Clear();
            First(Terminal(new[] { Enter, Char('1'), Enter }), new[] { "東京.yaml", "Plain" });
            Assert.That(Marks(Written), Is.Zero, "text whose width on the screen is not certain");

            Out.GetStringBuilder().Clear();
            First(Terminal(new[] { Enter, Char('1'), Enter }, Caps(Width: 29), Width: () => 29), Five);
            Assert.That(Marks(Written), Is.Zero, "a question ending exactly at the edge");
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
            Assert.That(Calls, Is.EqualTo(31), "the numbered choices of the interactive console (since D189 also the send's destination)");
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
                //the network address Beam listens on: none is a default; since D189 the send's destination in a container, where
                //the first choice, This computer, is listed but unavailable (natively the first is marked, as D166 says)
                ["InteractiveBeam.cs"] = 2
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

        // ---- PS-14 (v0.6.0; characterized by PR 1, corrected by PR 3, D182): a part of a paged list and the terminal's height ----
        //
        // A list of the console is shown a part at a time, 25 entries at most. A choice is marked only where all its rows and
        // the question's fit the screen with a row to spare. Until PR 3 a full part of a longer list (25 entries, "Show the
        // next ...", "Find in this list" and the way back: 28 choices and the question, 29 rows) was therefore never marked on
        // a terminal of 24 rows, the common default: the arrows did nothing there, and nothing said so. Since PR 3 a part is
        // the largest one the screen can mark (InteractivePrompts.PartSize, counted by the marker's own rule), so the arrows
        // and Enter work in a paged list on 24 rows as everywhere; never fewer than 5 entries, below which the list is shown
        // as before. The numbers work everywhere, a terminal that marks nothing shows 25 at a time as always, and no word
        // about the arrows or the height is written.

        private static readonly string[] Thirty = Enumerable.Range(1, 30).Select(N => "Campground " + N.ToString("00", System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        private const int FullPartChoices = 28;

        private static (ListEnd End, int Index) ShowTheList(ConsoleTerminal T, IReadOnlyList<string>? Entries = null, bool Choosable = true) =>
            new InteractiveCampgroundList(Entries ?? Thirty).Show(new InteractivePrompts(T), "Campgrounds", Choosable, "Back");

        // a list of 30 on a screen of Height rows: a part of Size entries has Size + 3 choices (the next part, Find, the way
        // back) and the question, Size + 4 rows, and is marked where that is less than the height
        [TestCase(10, 5)]
        [TestCase(11, 6)]
        [TestCase(23, 18)]
        [TestCase(24, 19)]
        [TestCase(25, 20)]
        [TestCase(28, 23)]
        [TestCase(29, 24)]
        [TestCase(30, 25)]
        [TestCase(40, 25)]
        public void PS14_APartOfAPagedList_IsTheLargestTheScreenCanMark_SoTheArrowsAndEnterTakeAChoice(int Height, int Size)
        {
            (ListEnd End, int Index) = ShowTheList(Terminal(new[] { Down, Down, Enter }, Height: () => Height));

            Assert.That((End, Index), Is.EqualTo((ListEnd.Chosen, 2)), "the first choice is marked at once; Down twice and Enter take the third");
            Assert.That(Written, Does.Contain("> 1. Campground 01").And.Contain("> 3. Campground 03"));
            Assert.That(Transcript, Does.Contain(InteractiveCampgroundsWording.Shown(1, Size, 30)));
            Assert.That(Transcript, Does.Contain((Size + 1) + ". " + InteractiveCampgroundsWording.NextPart(Math.Min(Size, 30 - Size))));
            Assert.That(Transcript, Does.Contain((Size + 2) + ". " + InteractiveCampgroundsWording.FindInList).And.Contain((Size + 3) + ". Back"));
            Assert.That(Transcript, Does.Not.Contain((Size + 4) + ". "), "no other choice");
            Assert.That(Written, Does.Not.Contain(InteractiveWording.NoChoice(Size + 3)), "Enter took the marked choice; no number was asked for");
        }

        // a number with Enter chooses in such a part as everywhere, the arrows untouched or not
        [TestCase(24)]
        [TestCase(30)]
        public void PS14_ANumberWithEnter_ChoosesInAPartTheScreenMarks_AsEverywhere(int Height)
        {
            Assert.That(ShowTheList(Terminal(new[] { Down, Down, Up, Char('7'), Enter }, Height: () => Height)), Is.EqualTo((ListEnd.Chosen, 6)), "the number typed, not the choice the arrows had marked");
            Out.GetStringBuilder().Clear();
            Assert.That(ShowTheList(Terminal(new[] { Char('7'), Enter }, Height: () => Height)), Is.EqualTo((ListEnd.Chosen, 6)));
        }

        // every entry is reached on 24 rows: the next part begins after the last entry shown, and the previous part is the one
        // that was shown, whatever its size
        [Test]
        public void PS14_OnTwentyFourRows_TheNextPartFollowsTheLastEntryShown_AndThePreviousPartIsTheOneThatWasShown()
        {
            //the first part: 19 entries, the next part is choice 20; the second: entries 20 to 30, then the previous part, Find, Back
            (ListEnd End, int Index) = ShowTheList(Terminal(Typed("20\r").Concat(new[] { Down, Enter }), Height: () => 24));
            Assert.That((End, Index), Is.EqualTo((ListEnd.Chosen, 20)), "the second part's first choice is marked; Down and Enter take its second entry, Campground 21");
            Assert.That(Transcript, Does.Contain(InteractiveCampgroundsWording.Shown(1, 19, 30)).And.Contain(InteractiveCampgroundsWording.Shown(20, 30, 30)));
            Assert.That(Transcript, Does.Contain("20. " + InteractiveCampgroundsWording.NextPart(11)).And.Contain("12. " + InteractiveCampgroundsWording.PreviousPart(19)));
            Assert.That(Written, Does.Contain("> 1. Campground 20").And.Contain("> 2. Campground 21"));

            Out.GetStringBuilder().Clear();
            (End, Index) = ShowTheList(Terminal(Typed("20\r12\r").Concat(new[] { Enter }), Height: () => 24));
            Assert.That((End, Index), Is.EqualTo((ListEnd.Chosen, 0)), "next, previous, and Enter alone takes the first part's marked first entry again");
            Assert.That(Regex.Matches(Transcript, Regex.Escape(InteractiveCampgroundsWording.Shown(1, 19, 30))).Count, Is.EqualTo(2), "the first part as it was shown");

            Out.GetStringBuilder().Clear();
            (End, Index) = ShowTheList(Terminal(Typed("20\r11\r"), Height: () => 24));
            Assert.That((End, Index), Is.EqualTo((ListEnd.Chosen, 29)), "the last entry, by its number in the second part");
        }

        // below the least part (5 entries: 9 rows with their other choices and the question) nothing can be marked: the list
        // is shown 25 at a time as before, the arrows do nothing, Enter alone asks for a number, and a number with Enter works
        [TestCase(9)]
        [TestCase(5)]
        [TestCase(2)]
        public void PS14_OnATerminalTooShortForTheLeastPart_TheListIsShownAsBefore_AndANumberWithEnterWorks(int Height)
        {
            (ListEnd End, int Index) = ShowTheList(Terminal(new[] { Down, Down, Enter, Up, Char('3'), Enter }, Height: () => Height));

            Assert.That((End, Index), Is.EqualTo((ListEnd.Chosen, 2)), "the number typed, not what the arrows would have reached");
            Assert.That(Marks(Written), Is.Zero, "no mark was written");
            Assert.That(Written, Does.Contain(InteractiveCampgroundsWording.Shown(1, 25, 30)), "25 entries, as before");
            Assert.That(Regex.Matches(Written, Regex.Escape(InteractiveWording.NoChoice(FullPartChoices))).Count, Is.EqualTo(1), "Enter after the arrows chose nothing: the number is asked for");
        }

        [Test]
        public void PS14_NoWordAboutTheArrowsOrTheHeight_IsWritten_WhateverTheHeight()
        {
            foreach (int Height in new[] { 9, 24, 40 })
            {
                Out.GetStringBuilder().Clear();
                ShowTheList(Terminal(new[] { Char('3'), Enter }, Height: () => Height));
                Assert.That(Transcript, Does.Not.Contain("arrow").IgnoreCase.And.Not.Contain("mark").IgnoreCase.And.Not.Contain("rows").IgnoreCase, Height + " rows");
            }
        }

        // the shorter lists: a list that fits whole (its entries, the way back and the question in fewer rows than the screen
        // has) is still shown whole; one that does not is shown in parts the screen can mark, though it has 25 entries or fewer
        [TestCase(21, 24, 21)]
        [TestCase(22, 24, 19)]
        [TestCase(25, 27, 22)]
        [TestCase(25, 28, 25)]
        [TestCase(4, 7, 4)]
        public void PS14_AListThatFitsWhole_IsShownWhole_AndOneThatDoesNot_InPartsTheScreenCanMark(int Entries, int Height, int Size)
        {
            ShowTheList(Terminal(new[] { Char('1'), Enter }, Height: () => Height), Thirty.Take(Entries).ToArray());

            Assert.That(Written, Does.Contain("> 1. Campground 01"), "marked");
            Assert.That(Transcript.Contains(InteractiveCampgroundsWording.Shown(1, Size, Entries), StringComparison.Ordinal), Is.EqualTo(Size < Entries), "in parts only where it does not fit whole");
            Assert.That(Transcript, Does.Contain(Size + ". Campground " + Size.ToString("00", System.Globalization.CultureInfo.InvariantCulture)).And.Not.Contain((Size + 1) + ". Campground"));
        }

        // entries that wrap take the rows they are written on: the part is counted by the marker's own rule, so it is smaller
        // and still marked (40 columns: each entry two rows; 9 entries, their three other choices and the question are 22 rows)
        [Test]
        public void PS14_EntriesThatWrap_AreCountedByTheRowsTheyTake_SoTheirPartIsStillMarked()
        {
            string[] Long = Thirty.Select(Name => Name + " at a lake with a long name").ToArray();
            ConsoleUi.Capabilities Narrow = Caps(Width: 40);

            (ListEnd End, int Index) = ShowTheList(Terminal(new[] { Down, Enter }, Narrow, Height: () => 24), Long);

            Assert.That((End, Index), Is.EqualTo((ListEnd.Chosen, 1)));
            Assert.That(Transcript, Does.Contain(InteractiveCampgroundsWording.Shown(1, 9, 30)));
            Assert.That(Written, Does.Contain("> 1. Campground 01").And.Contain("> 2. Campground 02"));
        }

        // the terminals that mark nothing (a redirected output or input, one without control sequences, a width not
        // reported): a full part is 25 entries there at any height, as always, and the numbers work
        [TestCaseSource(nameof(NoMark))]
        public void PS14_WhereTheTerminalMarksNothingAnyway_AFullPartIsTwentyFiveEntries_ChosenByItsNumber(ConsoleUi.Capabilities With)
        {
            (ListEnd End, int Index) = ShowTheList(Terminal(new[] { Down, Char('2'), Char('5'), Enter }, With, Height: () => 24));

            Assert.That((End, Index), Is.EqualTo((ListEnd.Chosen, 24)));
            Assert.That(Sequences(Written), Is.Zero);
            Assert.That(Regex.Replace(Written, @"\s+", " "), Does.Contain(InteractiveCampgroundsWording.Shown(1, 25, 30)));
        }

        // a list whose entries are no choices (only read) is no matter of marking: 25 at a time, as always
        [Test]
        public void PS14_AListThatIsOnlyRead_IsShownTwentyFiveAtATime_AsAlways()
        {
            //its choices are the next part, Find and the way back: Down twice from the first and Enter go back
            (ListEnd End, _) = ShowTheList(Terminal(new[] { Down, Down, Enter }, Height: () => 24), Choosable: false);

            Assert.That(End, Is.EqualTo(ListEnd.Back));
            Assert.That(Transcript, Does.Contain(InteractiveCampgroundsWording.Shown(1, 25, 30)));
        }

        // the two other paged lists of the console, by the same rule. An export's or import's search files: a part of Size
        // files has Size + 4 choices (include all, leave all out, the next part, Done) and the question: 18 files on 24 rows
        [Test]
        public void PS14_TheSearchFilesOfAnExport_AreShownInPartsTheScreenCanMark()
        {
            string[] Names = Enumerable.Range(1, 30).Select(N => "Trip " + N.ToString("00", System.Globalization.CultureInfo.InvariantCulture) + ".yaml").ToArray();
            var Chosen = new HashSet<string>();
            //nothing is marked at first (the files check and uncheck, D166): Down marks the first file and Enter includes it;
            //then the next part by its number (choice 21), its first file by Down and Enter, and Done by its number (16)
            ConsoleTerminal T = Terminal(new[] { Down, Enter }.Concat(Typed("21\r")).Concat(new[] { Down, Enter }).Concat(Typed("16\r")), Height: () => 24);

            bool Went = InteractiveTransfer.ChooseSearches(new InteractivePrompts(T), Names, Chosen.Contains, (Name, On) => { if (On) { Chosen.Add(Name); } else { Chosen.Remove(Name); } }, On => { });

            Assert.That(Went, Is.True);
            Assert.That(Chosen.Order(StringComparer.Ordinal), Is.EqualTo(new[] { "Trip 01.yaml", "Trip 19.yaml" }), "the first file of each part, marked by the arrows");
            Assert.That(Transcript, Does.Contain(InteractiveTransferWording.Part(1, 18, 30)).And.Contain(InteractiveTransferWording.Part(19, 30, 30)));
            Assert.That(Written, Does.Contain("> 1. Trip 01.yaml").And.Contain("> 1. Trip 19.yaml"));
        }

        // a search's openings in Results: a page is the largest the screen can mark, each opening counted by the rows it takes;
        // Next rows goes on after the last opening shown, so every opening is shown, and Previous rows leads back
        [TestCase(24)]
        [TestCase(40)]
        public void PS14_ASearchsOpenings_AreShownInPagesTheScreenCanMark_AndEveryOpeningIsReached(int Height)
        {
            var Night = new DateTime(2027, 7, 2);
            var Search = new ResultSearchViewModel(ResultsPagesFormsTests.Result("Bravo.yaml", Enumerable.Range(1, 60).Select(N => ResultsPagesFormsTests.Opening((100 + N).ToString(System.Globalization.CultureInfo.InvariantCulture), Night))), false);
            var Seen = new List<(int First, int Last)>();
            var Keys = new Queue<ConsoleKeyInfo>();
            ConsoleUi.Current = Caps();
            bool WentBack = false;
            var T = new ConsoleTerminal(ConsoleUi.Current, () =>
            {
                if (Keys.Count == 0)
                {
                    //a new page was written: note its range, check its first opening is marked, and go on to the next rows (the
                    //choice after the page's openings) until the last page, from there once back and then out by Esc
                    Match Range = Regex.Matches(Transcript, @"Showing openings (\d+) to (\d+) of 60\.").Last();
                    (int First, int Last) = (int.Parse(Range.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture), int.Parse(Range.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture));
                    Seen.Add((First, Last));
                    Assert.That(Written.Substring(Written.LastIndexOf("Showing openings", StringComparison.Ordinal)), Does.Contain("> 1. "), "the page's first opening is marked: " + First);
                    if (WentBack)
                    {
                        Keys.Enqueue(Escape);
                    }
                    else
                    {
                        //the choice after the page's openings: Next rows, or on the last page Previous rows
                        WentBack = Last == 60;
                        foreach (ConsoleKeyInfo K in Repeat(Down, Last - First + 1).Append(Enter)) { Keys.Enqueue(K); }
                    }
                }
                return Keys.Dequeue();
            }, () => false, V => { }, () => true, () => 100, () => Height);

            ListEnd End = InteractiveResultsView.ShowSearch(new InteractivePrompts(T), Search, "Back");

            Assert.That(End, Is.EqualTo(ListEnd.Back));
            List<(int First, int Last)> Forward = Seen.Take(Seen.Count - 1).ToList();
            Assert.That(Forward[0].First, Is.EqualTo(1));
            Assert.That(Forward.Last().Last, Is.EqualTo(60));
            for (int i = 1; i < Forward.Count; i++)
            {
                Assert.That(Forward[i].First, Is.EqualTo(Forward[i - 1].Last + 1), "each page begins after the last opening shown: none passed over, none shown twice");
            }
            Assert.That(Forward.All(P => P.Last - P.First + 1 <= 25), Is.True, "never more than 25 on a page");
            Assert.That(Forward.Count, Is.GreaterThan(Height == 24 ? 3 : 2), "smaller pages than 25 where the screen is short");
            Assert.That(Seen.Last(), Is.EqualTo(Forward[Forward.Count - 2]), "Previous rows shows the page that was shown before the last");
        }
    }
}
