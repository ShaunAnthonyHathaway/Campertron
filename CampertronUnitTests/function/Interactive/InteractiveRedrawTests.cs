using System.Text.RegularExpressions;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Interactive;

namespace CampertronUnitTests.function.Interactive
{
    // PT3's human review, HR-01 (decision D158, amending D130), on the real ConsoleTerminal: the review's own sequence, main menu >
    // Export and Import > Send settings by Beam, the three secrets by number (ntfy's access token not available: its refusal), then
    // one more by the arrows. Which terminals draw a screen again (ConsoleTerminal.CanRedraw: a person at a terminal with control
    // sequences whose width and height it reports; NO_COLOR changes nothing) and which go on below with no control sequence at all
    // (TERM=dumb, no TERM), described by ConsoleUi.Detect from the same values the console's start reads; and a choice by the
    // arrows gives the very same screens as the number typed. What ConsoleUi writes is standard output, captured; nothing is sent.
    [NonParallelizable]
    public class InteractiveRedrawTests
    {
        private const string Clear = "\u001b[H\u001b[2J";
        private const string SendMenu = "Choose what to send";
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
            Root = Path.Join(Path.GetTempPath(), "CampertronRedrawTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Settings);
            File.WriteAllText(Path.Join(Settings, "General.yaml"), "# the sender's settings\noutputTo: Console\nrefreshRidbDataDayInterval: 30\nautoRefresh: false\n");
            File.WriteAllText(Path.Join(Settings, "Email.yaml"), "smtpServer: mail.example.com\nsmtpPort: 587\nsmtpUsername: there@example.com\nsmtpPassword: CANARY-redraw-password\n" +
                "sendToAddressList:\n- there@example.com\nsendFromAddress: there@example.com\n");
            File.WriteAllText(Path.Join(Settings, "Ntfy.yaml"), "enabled: true\nserver: https://ntfy.example.com\ntopic: CANARY-redraw-topic\n");
            File.WriteAllText(Path.Join(Settings, "Trip.yaml"), "# a trip\ndisplayName: Trip\nautoRun: true\ncampgroundID: '232447'\nsearchBy: DaysOut\nsearchValue: 7\n");
            OriginalCapabilities = ConsoleUi.Current;
            OriginalApplyColor = ConsoleUi.ApplyColor;
            OriginalUnacknowledged = ConsoleUi.Unacknowledged;
            OriginalSmtpEnvironment = SmtpPassword.GetEnvironment;
            OriginalNtfyEnvironment = NtfyToken.GetEnvironment;
            SmtpPassword.GetEnvironment = _ => null;
            NtfyToken.GetEnvironment = _ => null;
            ConsoleUi.ApplyColor = _ => { };
            OriginalOut = Console.Out;
            OriginalError = Console.Error;
            Out = new StringWriter();
            Err = new StringWriter();
            Console.SetOut(Out);
            Console.SetError(Err);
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

        // ---- keys, terminals and the console ----

        private static ConsoleKeyInfo Char(char C) => new ConsoleKeyInfo(C, C == '\r' ? ConsoleKey.Enter : ConsoleKey.NoName, false, false, false);
        private static readonly ConsoleKeyInfo Down = new ConsoleKeyInfo('\0', ConsoleKey.DownArrow, false, false, false);
        private static readonly ConsoleKeyInfo Enter = new ConsoleKeyInfo('\r', ConsoleKey.Enter, false, false, false);
        private static IEnumerable<ConsoleKeyInfo> Typed(string Text) => Text.Select(Char);

        // the review's sequence: Export and Import (9), Send settings by Beam (3), the three secrets (5, 6, 7), one more (the SMTP
        // password again: by its number, or by the arrows), Back (9), Back to the main menu (5), Exit (11)
        private static IEnumerable<ConsoleKeyInfo> Review(bool LastByArrows) =>
            Typed("9\r3\r5\r6\r7\r").Concat(LastByArrows ? Enumerable.Repeat(Down, 5).Append(Enter) : Typed("5\r")).Concat(Typed("9\r5\r11\r"));

        // a terminal as the console's start describes it (ConsoleUi.Detect: TERM, NO_COLOR, the width), with the rows it reports
        private static ConsoleUi.Capabilities Described(string? Term, string? NoColor, int Columns, bool Redirected = false) =>
            ConsoleUi.Detect(Redirected, false, false, NoColor, Term, false, () => Columns);

        private ConsoleTerminal Terminal(IEnumerable<ConsoleKeyInfo> Keys, ConsoleUi.Capabilities Caps, int Columns, int Rows)
        {
            ConsoleUi.Current = Caps;
            var Queue = new Queue<ConsoleKeyInfo>(Keys);
            return new ConsoleTerminal(Caps, () => Queue.Count > 0 ? Queue.Dequeue() : null, () => false, _ => { }, () => Queue.Count > 0, () => Columns, () => Rows);
        }

        private int Run(ConsoleTerminal T) => InteractiveConsole.Run(new InteractiveSession(T, typeof(InteractiveConsole).Assembly,
            () => new DateTime(2026, 12, 2, 12, 0, 0, DateTimeKind.Utc), () => new CampertronInternalConfig { ConfigPath = Settings, CachePath = Path.Join(Root, "cache"), ContainerMode = false }));

        // each arrow's mark (up to the choice's row, the row, down, back to the answer's column) taken out: what stays on the screen
        private const string MarkWrite = "\u001b\\[\\d+A\r[^\u001b]*\u001b\\[\\d+B\u001b\\[\\d+G";
        private static string Shown(string Written) => Regex.Replace(Written, MarkWrite, string.Empty);

        // the drawings of the screen (the output between one clear and the next), and those that show the send's choices
        private static List<string> Drawings(string Written) => Shown(Written).Split(Clear).ToList();
        private static List<int> SendDrawings(string Written) => Drawings(Written).Select((D, At) => (D, At)).Where(X => X.D.Contains(SendMenu, StringComparison.Ordinal)).Select(X => X.At).ToList();

        private static int Count(string Text, string Part) => Regex.Matches(Text, Regex.Escape(Part)).Count;

        // ---- which terminal draws a screen again ----

        // (the least size: by numbers, as the arrows can't reach a choice above a two-row window, D141)
        [TestCase("xterm-256color", null, 120, 40, true, TestName = "D158_ACapableTerminal_DrawsTheSendAgainPerChoice")]
        [TestCase("xterm-256color", "1", 120, 40, true, TestName = "D158_NO_COLOR_StillDrawsTheSendAgainPerChoice")]
        [TestCase("xterm-256color", "1", 40, 40, true, TestName = "D158_AFortyColumnTerminal_DrawsTheSendAgainPerChoice_NoLineWiderThanIt")]
        [TestCase("xterm-256color", null, 20, 2, false, TestName = "D158_TheLeastSizeTheArrowsMarkOn_DrawsTheSendAgainPerChoice")]
        public void D158_OnATerminalThatCanDrawAgain_EachChoiceIsOneClearAndOneWholeDrawing(string Term, string? NoColor, int Columns, int Rows, bool Arrows)
        {
            ConsoleTerminal T = Terminal(Review(Arrows), Described(Term, NoColor, Columns), Columns, Rows);
            Assert.That(T.CanRedraw, Is.True);

            Assert.That(Run(T), Is.Zero, Out.ToString());
            string Written = Out.ToString();
            List<string> All = Drawings(Written);
            List<int> Send = SendDrawings(Written);
            Assert.That(Send, Has.Count.EqualTo(5), "arriving, then once for each of the four choices");
            for (int i = 0; i < Send.Count; i++)
            {
                string Drawing = All[Send[i]];
                Assert.That(Count(Drawing, SendMenu), Is.EqualTo(1), i + ": one copy of the choices");
                Assert.That(Drawing.TrimStart().StartsWith("Send settings by", StringComparison.Ordinal), Is.True, i + ": the title at the top");
                Assert.That(Count(Drawing, "Web.yaml"), Is.EqualTo(1), i + ": what is never sent");
                if (i > 0)
                {
                    Assert.That(Send[i], Is.EqualTo(Send[i - 1] + 1), i + ": one clear before it, nothing between");
                }
            }
            Assert.That(All[Send[2]], Does.Contain("Info: "), "the access token that can't be chosen: said on the drawing after it");
            Assert.That(Count(Shown(Written), "Info: "), Is.EqualTo(1), "said once");
            Assert.That(Regex.Replace(All[Send[4]], @"\s+", " "), Does.Contain("SECRET the SMTP password: left out").And.Contain("SECRET ntfy's topic: included"), "the states now (wrapped lines joined)");
            Assert.That(All[Send[4] + 1], Does.Not.Contain(SendMenu), "Back: Export and Import entered as always");
            Assert.That(Written, Does.Not.Contain("CANARY-redraw"), "no secret shown");
            if (Columns == 40)
            {
                //at 40 columns (the narrow terminal the console's pseudo-terminal tests use); at 20 a question with its answer is
                //longer than the window already, before D158, and the terminal wraps it
                string Plain = Shown(Written).Replace(Clear, string.Empty).Replace("\r\n", "\n");
                Assert.That(Plain.Split('\n').Where(L => L.Length > Columns), Is.Empty, "nothing wider than the terminal");
            }
        }

        // TERM=dumb and no TERM: no control sequence at all; a terminal whose size is unknown (or under 20 columns, or one row):
        // the arrival's clear only; every choice goes on below, as before D158
        [TestCase("dumb", null, 120, 40, false, TestName = "D158_TERM_dumb_GoesOnBelow_WithNoControlSequence")]
        [TestCase(null, null, 120, 40, false, TestName = "D158_NoTERM_GoesOnBelow_WithNoControlSequence")]
        [TestCase("xterm-256color", null, 0, 40, true, TestName = "D158_ASizeNotReported_GoesOnBelow")]
        [TestCase("xterm-256color", null, 19, 40, true, TestName = "D158_UnderTwentyColumns_GoesOnBelow")]
        [TestCase("xterm-256color", null, 120, 1, true, TestName = "D158_OneRow_GoesOnBelow")]
        public void D158_OnATerminalThatCantDrawAgain_EveryChoiceGoesOnBelow(string? Term, string? NoColor, int Columns, int Rows, bool Clears)
        {
            ConsoleTerminal T = Terminal(Typed("9\r3\r5\r6\r7\r5\r9\r5\r11\r"), Described(Term, NoColor, Columns), Columns, Rows);
            Assert.That(T.CanRedraw, Is.False);

            Assert.That(Run(T), Is.Zero, Out.ToString());
            string Written = Out.ToString();
            List<int> Send = SendDrawings(Written);
            Assert.That(Send, Has.Count.EqualTo(1), "never drawn again");
            Assert.That(Count(Drawings(Written)[Send[0]], SendMenu), Is.EqualTo(5), "five rounds below each other");
            if (!Clears)
            {
                Assert.That(Written.Contains('\u001b'), Is.False, "not one control sequence");
            }
            else
            {
                Assert.That(Count(Written, Clear), Is.GreaterThan(0), "a new screen is still entered cleared (D130)");
            }
        }

        // redirected output: never drawn again (and the interactive console refuses to start there, ConsoleArgumentsTests)
        [Test]
        public void D158_RedirectedOutput_NeverDrawsAgain_AndControlsNothing()
        {
            ConsoleUi.Capabilities Caps = Described("xterm-256color", null, 120, Redirected: true);
            Assert.That((Caps.Interactive, Caps.ControlSequences), Is.EqualTo((false, false)));
            Assert.That(Terminal(Array.Empty<ConsoleKeyInfo>(), Caps, 120, 40).CanRedraw, Is.False);
            // the input redirected, the output an xterm's: no person at the terminal, never drawn again
            ConsoleUi.Capabilities NoPerson = ConsoleUi.Detect(false, true, false, null, "xterm-256color", false, () => 120);
            Assert.That((NoPerson.Interactive, NoPerson.ControlSequences), Is.EqualTo((false, true)));
            Assert.That(Terminal(Array.Empty<ConsoleKeyInfo>(), NoPerson, 120, 40).CanRedraw, Is.False);
        }

        // ---- numbers and arrows ----

        [Test]
        public void D158_AChoiceByTheArrows_DrawsTheVerySameScreens_AsItsNumberTyped()
        {
            ConsoleTerminal ByNumber = Terminal(Review(false), Described("xterm-256color", null, 120), 120, 40);
            Assert.That(Run(ByNumber), Is.Zero);
            string Numbers = Out.ToString();
            Out.GetStringBuilder().Clear();
            ConsoleTerminal ByArrows = Terminal(Review(true), Described("xterm-256color", null, 120), 120, 40);
            Assert.That(Run(ByArrows), Is.Zero);
            string Arrows = Out.ToString();

            //since D166 a menu that starts on its first choice marks it at once, numbers typed or not: by numbers only those
            //first choices are marked, and the arrows mark more
            Assert.That(Regex.Matches(Numbers, MarkWrite).Select(M => M.Value), Has.All.Contains("\r> 1. "), "by numbers, only the first choices marked at once");
            Assert.That(Regex.Matches(Arrows, MarkWrite).Count, Is.GreaterThan(Regex.Matches(Numbers, MarkWrite).Count), "the arrows marked the choice");
            Assert.That(Shown(Arrows), Is.EqualTo(Shown(Numbers)), "the same drawings, the same states and the same words, the answer written back as typed");
            Assert.That(SendDrawings(Arrows), Is.EqualTo(SendDrawings(Numbers)));
        }
    }
}
