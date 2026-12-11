using System.Text;
using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Interactive
{
    // A deterministic terminal for the tests (since D191, the maintainer's finding on candidate #242: Results' Start search with
    // the cache folder missing wrote the whole Results screen again below its error). It is given the very characters the
    // console writes, to standard output and standard error alike (Console.SetOut and Console.SetError, so they keep their
    // order as on a terminal), and keeps what a terminal of Columns by Rows shows: its visible rows, the rows scrolled off above
    // them (all of them, and those since the visible screen was last cleared) and how often it was cleared. It understands what
    // the console writes and nothing more: printable text, a line break (as a terminal's output translates it: the row's start
    // and one row down, scrolling at the bottom), a carriage return, a backspace, the visible screen's clear (ESC [ H, then
    // ESC [ 2 J: the rows scrolled off kept, as xterm keeps them), the choice marker's relative moves (ESC [ n A, ESC [ n B,
    // ESC [ n G) and colors (ESC [ ... m, which change no character). Anything else (another control character or sequence) is
    // kept in Unexpected, so a test sees it. A row wraps as xterm's does: a character written in the last column leaves the
    // cursor there, and the next printable character starts the next row. Each UTF-16 character is one column (the tests'
    // words are ASCII).
    internal sealed class VirtualTerminal : TextWriter
    {
        internal int Columns { get; }
        internal int Rows { get; }
        private readonly char[][] Screen;
        private int Row;
        private int Column;
        private bool WrapNext;
        private bool Escaped;
        private StringBuilder? Sequence;

        // every row scrolled off the top, in order; how many of them since the last clear
        internal List<string> ScrolledOff { get; } = new();
        internal int ScrolledSinceClear { get; private set; }
        internal int Clears { get; private set; }
        internal int ColorSequences { get; private set; }
        internal List<string> Unexpected { get; } = new();
        // every character written, as written
        internal StringBuilder Raw { get; } = new();

        internal VirtualTerminal(int Columns, int Rows)
        {
            if (Columns < 1 || Rows < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(Columns));
            }
            this.Columns = Columns;
            this.Rows = Rows;
            Screen = Enumerable.Range(0, Rows).Select(_ => Blank()).ToArray();
        }

        public override Encoding Encoding => Encoding.UTF8;

        public override void Write(char C)
        {
            Raw.Append(C);
            if (Sequence != null)
            {
                Sequence.Append(C);
                if (C >= '@' && C <= '~')
                {
                    Run(Sequence.ToString());
                    Sequence = null;
                }
                return;
            }
            if (Escaped)
            {
                Escaped = false;
                if (C == '[')
                {
                    Sequence = new StringBuilder();
                }
                else
                {
                    Unexpected.Add("ESC " + C);
                }
                return;
            }
            switch (C)
            {
                case '\u001b':
                    Escaped = true;
                    return;
                case '\n':
                    Column = 0;
                    WrapNext = false;
                    LineFeed();
                    return;
                case '\r':
                    Column = 0;
                    WrapNext = false;
                    return;
                case '\b':
                    Column = Math.Max(0, Column - 1);
                    WrapNext = false;
                    return;
            }
            if (char.IsControl(C))
            {
                Unexpected.Add("control U+" + ((int)C).ToString("X4", System.Globalization.CultureInfo.InvariantCulture));
                return;
            }
            if (WrapNext)
            {
                WrapNext = false;
                Column = 0;
                LineFeed();
            }
            Screen[Row][Column] = C;
            if (Column == Columns - 1)
            {
                WrapNext = true;
            }
            else
            {
                Column++;
            }
        }

        private static readonly Regex Move = new Regex(@"^(\d+)([ABG])$", RegexOptions.CultureInvariant);

        // a control sequence after ESC [ (its parameters and final character)
        private void Run(string Text)
        {
            if (Text == "H")
            {
                Row = 0;
                Column = 0;
                WrapNext = false;
                return;
            }
            if (Text == "2J")
            {
                foreach (char[] Each in Screen)
                {
                    Array.Fill(Each, ' ');
                }
                Clears++;
                ScrolledSinceClear = 0;
                return;
            }
            if (Text.EndsWith('m') && Regex.IsMatch(Text, @"^[0-9;]*m$", RegexOptions.CultureInvariant))
            {
                ColorSequences++;
                return;
            }
            Match M = Move.Match(Text);
            if (!M.Success)
            {
                Unexpected.Add("ESC [" + Text);
                return;
            }
            int N = int.Parse(M.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
            WrapNext = false;
            switch (M.Groups[2].Value)
            {
                case "A":
                    Row = Math.Max(0, Row - N);
                    break;
                case "B":
                    Row = Math.Min(Rows - 1, Row + N);
                    break;
                default:
                    Column = Math.Clamp(N - 1, 0, Columns - 1);
                    break;
            }
        }

        private void LineFeed()
        {
            if (Row < Rows - 1)
            {
                Row++;
                return;
            }
            ScrolledOff.Add(Text(Screen[0]));
            ScrolledSinceClear++;
            for (int At = 0; At < Rows - 1; At++)
            {
                Screen[At] = Screen[At + 1];
            }
            Screen[Rows - 1] = Blank();
        }

        private char[] Blank() => Enumerable.Repeat(' ', Columns).ToArray();
        private static string Text(char[] Row) => new string(Row).TrimEnd();

        // what the screen shows now: its rows, without the spaces at their ends, the empty rows below the last one left out
        internal List<string> Visible()
        {
            List<string> All = Screen.Select(Text).ToList();
            int Last = All.FindLastIndex(R => R.Length > 0);
            return All.Take(Last + 1).ToList();
        }

        // what was written since the visible screen was last cleared: the rows scrolled off since, then the visible ones
        internal List<string> Drawing() => ScrolledOff.Skip(ScrolledOff.Count - ScrolledSinceClear).Concat(Visible()).ToList();

        // the row the cursor is on, as shown
        internal string CursorRow => Text(Screen[Row]);
    }
}
