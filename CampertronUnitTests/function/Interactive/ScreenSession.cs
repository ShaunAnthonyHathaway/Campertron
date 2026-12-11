using System.Globalization;
using System.Text.RegularExpressions;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Interactive;

namespace CampertronUnitTests.function.Interactive
{
    // what the screen showed when a step of the script began: the question then waiting for its answer
    internal sealed record Shot(string Step, List<string> Visible, List<string> Drawing, string CursorRow, int Clears, int ScrolledOff);

    // one answer of the script: its name and its keys, made from the screen as it is when the answer is asked for
    internal sealed record Step(string Name, Func<VirtualTerminal, IEnumerable<ConsoleKeyInfo>> Keys);

    // The interactive console on its real terminal (ConsoleTerminal, as the console's start makes it, ConsoleUi.Detect's
    // capabilities) for a test of what the screen shows (since D191): everything it writes, to standard output and standard
    // error, goes to one VirtualTerminal of Columns by Rows; its keys come from the script's steps, each made from the screen
    // as it is then (a choice picked by its label, as a person reads it), and when each step begins (the console waiting for
    // an answer) the screen is kept as a Shot. Colors are written as color sequences, as a terminal gets them. Disposed, the
    // console's output, capabilities and colors are as they were. Nothing is sent: nothing here has a network.
    internal sealed class ScreenSession : IDisposable
    {
        internal const string Clear = ConsoleUi.ClearSequence;
        internal VirtualTerminal Screen { get; }
        internal List<Shot> Shots { get; } = new();
        internal ConsoleTerminal Terminal { get; }
        internal ConsoleUi.Capabilities Caps { get; }

        private readonly Queue<Step> Steps;
        private readonly Queue<ConsoleKeyInfo> Ready = new();
        private readonly TextWriter OriginalOut;
        private readonly TextWriter OriginalError;
        private readonly ConsoleUi.Capabilities OriginalCapabilities;
        private readonly Action<ConsoleColor?> OriginalApplyColor;
        private readonly bool OriginalUnacknowledged;
        private readonly Func<string, string?> OriginalSmtpEnvironment;
        private readonly Func<string, string?> OriginalNtfyEnvironment;
        internal Exception? ScriptFailure { get; private set; }

        // Term, NoColor, Redirected: as the console's start reads them. Reported: whether the terminal tells its size now (its
        // columns and rows); a terminal that doesn't is one whose size is not known
        internal ScreenSession(int Columns, int Rows, IEnumerable<Step> Steps, string? Term = "xterm-256color", string? NoColor = null,
            bool OutputRedirected = false, bool InputRedirected = false, bool Reported = true)
        {
            Screen = new VirtualTerminal(Columns, Rows);
            this.Steps = new Queue<Step>(Steps);
            OriginalOut = Console.Out;
            OriginalError = Console.Error;
            OriginalCapabilities = ConsoleUi.Current;
            OriginalApplyColor = ConsoleUi.ApplyColor;
            OriginalUnacknowledged = ConsoleUi.Unacknowledged;
            OriginalSmtpEnvironment = SmtpPassword.GetEnvironment;
            OriginalNtfyEnvironment = NtfyToken.GetEnvironment;
            SmtpPassword.GetEnvironment = _ => null;
            NtfyToken.GetEnvironment = _ => null;
            Console.SetOut(Screen);
            Console.SetError(Screen);
            ConsoleUi.ApplyColor = Color => Console.Out.Write(Color.HasValue ? "\u001b[38;5;" + ((int)Color.Value).ToString(CultureInfo.InvariantCulture) + "m" : "\u001b[0m");
            Caps = ConsoleUi.Detect(OutputRedirected, InputRedirected, false, NoColor, Term, false, () => Reported ? Columns : 0);
            ConsoleUi.Current = Caps;
            Terminal = new ConsoleTerminal(Caps, Next, () => false, _ => { }, () => false, () => Reported ? Columns : 0, () => Reported ? Rows : 0);
        }

        private ConsoleKeyInfo? Next()
        {
            try
            {
                while (Ready.Count == 0)
                {
                    Shots.Add(new Shot(Steps.Count > 0 ? Steps.Peek().Name : "(the end of the input)", Screen.Visible(), Screen.Drawing(), Screen.CursorRow,
                        Screen.Clears, Screen.ScrolledOff.Count));
                    if (Steps.Count == 0)
                    {
                        return null;
                    }
                    //a step with no key (one for what this screen may or may not ask) leaves the screen as it is
                    foreach (ConsoleKeyInfo Key in Steps.Dequeue().Keys(Screen))
                    {
                        Ready.Enqueue(Key);
                    }
                }
                return Ready.Dequeue();
            }
            catch (Exception ex)
            {
                ScriptFailure ??= ex;
                throw;
            }
        }

        // the console in a session with this settings folder and cache folder (neither created here)
        internal int Run(string Settings, string Cache, IReadOnlyList<InteractiveMenuItem>? Items = null)
        {
            int Code = InteractiveConsole.Run(new InteractiveSession(Terminal, typeof(InteractiveConsole).Assembly, () => new DateTime(2026, 12, 11, 12, 0, 0, DateTimeKind.Utc),
                () => new CampertronInternalConfig { ConfigPath = Settings, CachePath = Cache, ContainerMode = false }), Items);
            Assert.That(ScriptFailure, Is.Null, "a step of the script failed: " + ScriptFailure?.Message);
            Assert.That(Steps, Is.Empty, "every step of the script was used");
            return Code;
        }

        internal string Raw => Screen.Raw.ToString();

        // the first shot of the step Name (the screen as the answer was asked for)
        internal Shot At(string Name) => Shots.First(S => S.Step == Name);
        internal List<Shot> AllAt(string Name) => Shots.Where(S => S.Step == Name).ToList();

        public void Dispose()
        {
            Console.SetOut(OriginalOut);
            Console.SetError(OriginalError);
            ConsoleUi.Current = OriginalCapabilities;
            ConsoleUi.ApplyColor = OriginalApplyColor;
            ConsoleUi.Unacknowledged = OriginalUnacknowledged;
            SmtpPassword.GetEnvironment = OriginalSmtpEnvironment;
            NtfyToken.GetEnvironment = OriginalNtfyEnvironment;
            Screen.Dispose();
        }

        // ---- the script ----

        internal static ConsoleKeyInfo Char(char C) => new ConsoleKeyInfo(C, C == '\r' ? ConsoleKey.Enter : ConsoleKey.NoName, false, false, false);
        internal static readonly ConsoleKeyInfo DownKey = new ConsoleKeyInfo('\0', ConsoleKey.DownArrow, false, false, false);
        internal static readonly ConsoleKeyInfo UpKey = new ConsoleKeyInfo('\0', ConsoleKey.UpArrow, false, false, false);
        internal static readonly ConsoleKeyInfo EnterKey = new ConsoleKeyInfo('\r', ConsoleKey.Enter, false, false, false);
        internal static readonly ConsoleKeyInfo EscapeKey = new ConsoleKeyInfo('\u001b', ConsoleKey.Escape, false, false, false);
        internal static readonly ConsoleKeyInfo CtrlCKey = new ConsoleKeyInfo('\u0003', ConsoleKey.C, false, false, true);

        internal static IEnumerable<ConsoleKeyInfo> Typed(string Text) => Text.Select(Char);

        // the choice whose label starts with Label, by its number as the screen shows it now (the last menu listing it)
        internal static Step Pick(string Label, string? Name = null) => new Step(Name ?? Label, T => Typed(NumberOf(T, Label) + "\r"));
        // the same choice by the arrows: Down from the first choice (marked or not) to it, then Enter
        internal static Step Arrow(string Label, bool FirstMarked, string? Name = null) =>
            new Step(Name ?? Label, T => Enumerable.Repeat(DownKey, int.Parse(NumberOf(T, Label), CultureInfo.InvariantCulture) - (FirstMarked ? 1 : 0)).Append(EnterKey));
        internal static Step Type(string Text, string? Name = null) => new Step(Name ?? Text, _ => Typed(Text));
        internal static Step Key(ConsoleKeyInfo Key, string Name) => new Step(Name, _ => new[] { Key });
        // Enter where "Press Enter to continue." is asked (a message longer than half a short terminal), else no key
        internal static Step IfContinue(string Name) => new Step(Name, T => T.CursorRow == InteractiveWording.PressEnter ? new[] { EnterKey } : Array.Empty<ConsoleKeyInfo>());

        private static readonly Regex Choice = new Regex(@"^(?:> |  )(\d+)\. (.*)$", RegexOptions.CultureInvariant);

        internal static string NumberOf(VirtualTerminal T, string Label)
        {
            List<string> Rows = T.Drawing();
            for (int At = Rows.Count - 1; At >= 0; At--)
            {
                Match M = Choice.Match(Rows[At]);
                if (!M.Success)
                {
                    continue;
                }
                //a wrapped choice: its rows after it, indented, joined to its label
                string Whole = M.Groups[2].Value;
                for (int Next = At + 1; Next < Rows.Count && !Choice.IsMatch(Rows[Next]) && Rows[Next].StartsWith("     ", StringComparison.Ordinal); Next++)
                {
                    Whole += " " + Rows[Next].Trim();
                }
                if (Whole.StartsWith(Label, StringComparison.Ordinal))
                {
                    return M.Groups[1].Value;
                }
            }
            throw new AssertionException("no choice \"" + Label + "\" on the screen:\n" + string.Join("\n", Rows));
        }

        // ---- what the screen shows ----

        // the rows' words, without their wrapping
        internal static string Words(IEnumerable<string> Rows) => Regex.Replace(string.Join(" ", Rows), @"\s+", " ").Trim();
        internal static int Times(string Text, string Part) => Regex.Matches(Text, Regex.Escape(Part)).Count;

        // The menus a drawing shows: each run of numbered choices (a wrapped choice's rows with it), the mark taken out
        internal static List<string> Menus(IReadOnlyList<string> Rows)
        {
            var Found = new List<string>();
            List<string>? Current = null;
            foreach (string Row in Rows)
            {
                if (Choice.IsMatch(Row))
                {
                    Current ??= new List<string>();
                    Current.Add(Row.StartsWith("> ", StringComparison.Ordinal) ? "  " + Row.Substring(2) : Row);
                    continue;
                }
                if (Current != null && Row.StartsWith("     ", StringComparison.Ordinal))
                {
                    Current.Add(Row.Trim());
                    continue;
                }
                if (Current != null)
                {
                    Found.Add(string.Join("\n", Current));
                    Current = null;
                }
            }
            if (Current != null)
            {
                Found.Add(string.Join("\n", Current));
            }
            return Found;
        }

        // the one rule of D191 for a drawing: no menu twice on it, and no more questions for a number than menus
        internal static void AssertOneCopy(Shot S, string Because)
        {
            List<string> Shown = Menus(S.Drawing);
            Assert.That(Shown, Is.Unique, Because + ": no menu twice since the screen was last cleared\n" + string.Join("\n", S.Drawing));
            int Asked = S.Drawing.Count(R => R.Contains("Choose a number from 1 to ", StringComparison.Ordinal) || R.StartsWith("Type 1 and press Enter", StringComparison.Ordinal));
            Assert.That(Asked, Is.LessThanOrEqualTo(Math.Max(1, Shown.Count)), Because + ": one question for each menu shown\n" + string.Join("\n", S.Drawing));
        }
    }
}
