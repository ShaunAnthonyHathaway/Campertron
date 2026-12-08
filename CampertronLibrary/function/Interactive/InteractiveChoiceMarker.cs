using System.Globalization;
using CampertronLibrary.function.Base;

namespace CampertronLibrary.function.Interactive
{
    // A numbered choice's arrow keys (v0.4.0's phase 19a, D141): what the line editor (KeyLineReader) tells and asks while an
    // answer to a choice is still empty. Move: Up (-1) or Down (+1) was pressed. Chosen: the number Enter answers with now, or
    // null when nothing is marked (Enter alone then reads as an empty answer, as before)
    public interface IChoiceKeys
    {
        void Move(int Delta);
        string? Chosen { get; }
    }

    // The interactive console's one semantic selector for a numbered choice (v0.4.0's phase 19a, D141), beside the numbers it
    // has always had: InteractivePrompts.Choose writes the choices as before, and on a terminal that can show it (see Fits and
    // InteractiveTerminal.CanMarkChoices) this marker lets the Up and Down arrows mark one of them; Enter then answers with the
    // marked choice's number, written after the question as if it had been typed, so both ways end in the same answer, judged
    // by the same rule (InteractivePrompts.TryNumber) and taken by the same action. Since D166 a menu that starts on its first
    // choice (ChoiceStart.FirstMarked) has it marked as soon as it is shown (MarkFirst: the same write as Down from nothing
    // marked), so Enter alone takes it and Down moves to the second; elsewhere (ChoiceStart.NothingMarked) nothing is marked at
    // first (Enter alone still asks for a number), Down marks the first choice and Up the last; the marker stops at the first
    // and the last choice;
    // arrows mark only while nothing is typed (a typed number is the answer). The mark is the choice's own row with "> " in place
    // of its two leading spaces (the same width, so nothing wraps differently), in the heading color only where the terminal
    // shows color; never color alone. Only the rows that change are written again (the choice left, then the choice marked),
    // through ConsoleUi.OverwriteRowAbove's relative moves. When the terminal's width or height has changed since the choices
    // were written, the rows can no longer be found: the mark is given up (nothing is marked, the arrows do nothing more) and
    // the numbers go on as always.
    internal sealed class InteractiveChoiceMarker : IChoiceKeys
    {
        internal const string MarkerText = "> ";
        internal const string UnmarkedText = "  ";

        private readonly InteractiveTerminal Terminal;
        private readonly IReadOnlyList<string> FirstRows;
        private readonly IReadOnlyList<int> RowsUp;
        private readonly int PromptColumn;
        private readonly int Width;
        private readonly int Height;
        private readonly int Rows;
        private int Marked = -1;
        private bool GivenUp;

        private InteractiveChoiceMarker(InteractiveTerminal Terminal, IReadOnlyList<string> FirstRows, IReadOnlyList<int> RowsUp, int PromptColumn, int Width, int Height, int Rows)
        {
            this.Terminal = Terminal;
            this.FirstRows = FirstRows;
            this.RowsUp = RowsUp;
            this.PromptColumn = PromptColumn;
            this.Width = Width;
            this.Height = Height;
            this.Rows = Rows;
        }

        // the index marked now (from 0), or -1; the rows from the first choice to the question
        internal int MarkedIndex => GivenUp ? -1 : Marked;
        internal int RowCount => Rows;

        public string? Chosen => GivenUp || Marked < 0 ? null : (Marked + 1).ToString(CultureInfo.InvariantCulture);

        // since D166: the first choice marked before any key, where nothing is marked yet (ChoiceStart.FirstMarked): exactly
        // Down's move from nothing marked, so it writes, gives up and is judged as that move is
        internal void MarkFirst()
        {
            if (Marked < 0)
            {
                Move(1);
            }
        }

        public void Move(int Delta)
        {
            if (GivenUp || Delta == 0)
            {
                return;
            }
            if (Terminal.Width != Width || Terminal.Height != Height)
            {
                //resized since the choices were written: their rows are no longer where they were
                GivenUp = true;
                return;
            }
            int Next = Marked < 0 ? (Delta > 0 ? 0 : FirstRows.Count - 1) : Math.Clamp(Marked + Math.Sign(Delta), 0, FirstRows.Count - 1);
            if (Next == Marked)
            {
                return;
            }
            if (Marked >= 0 && !Terminal.MarkChoiceRow(RowsUp[Marked], UnmarkedText + FirstRows[Marked].Substring(UnmarkedText.Length), false, PromptColumn))
            {
                GivenUp = true;
                return;
            }
            if (!Terminal.MarkChoiceRow(RowsUp[Next], MarkerText + FirstRows[Next].Substring(UnmarkedText.Length), true, PromptColumn))
            {
                GivenUp = true;
                Marked = -1;
                return;
            }
            Marked = Next;
        }

        // The marker for choices just written (each option's text as Choose wrote it, with its wrapping indent, and the question
        // after them), or null where the choices can't be marked: a terminal that can't (CanMarkChoices: a person at a terminal
        // that understands control sequences, its width and height reported), text whose width on the screen is not certain
        // (anything but plain single-width characters), a question that ends exactly at the edge, or more rows than the screen
        // holds (a mark could not reach a row that scrolled away). The rows are counted exactly as they were written: each line
        // ConsoleUi.Wrap made, and a word longer than a line (never broken) on as many rows as it takes
        internal static InteractiveChoiceMarker? Fits(InteractiveTerminal Terminal, IReadOnlyList<(string Text, string Indent)> Options, string Prompt)
        {
            if (!Terminal.CanMarkChoices || Options.Count == 0)
            {
                return null;
            }
            int Width = Terminal.Width;
            int Height = Terminal.Height;
            if (Width < 20 || Width == int.MaxValue || Height < 2)
            {
                return null;
            }
            if (Measure(Width, Options, Prompt) is not (List<string> FirstRows, List<int> Starts, int All, int PromptRows))
            {
                return null;
            }
            if (All >= Height)
            {
                return null;
            }
            int LastRow = All - 1;
            var RowsUp = Starts.Select(Start => LastRow - Start).ToList();
            return new InteractiveChoiceMarker(Terminal, FirstRows, RowsUp, Prompt.Length - (PromptRows - 1) * Width, Width, Height, All);
        }

        // Since D182 (PS-14): the rows these choices and their question take on this terminal, counted as Fits counts them, or
        // null where they could not be marked on a screen of any height (a terminal that can't, text of uncertain width, a
        // question that ends at the edge). Fits marks them exactly where this is less than the terminal's height; a paged
        // list asks it for the part its screen can mark (InteractivePrompts.PartSize). Nothing is written
        internal static int? RowsNeeded(InteractiveTerminal Terminal, IReadOnlyList<(string Text, string Indent)> Options, string Prompt)
        {
            if (!Terminal.CanMarkChoices || Options.Count == 0)
            {
                return null;
            }
            int Width = Terminal.Width;
            if (Width < 20 || Width == int.MaxValue || Terminal.Height < 2)
            {
                return null;
            }
            return Measure(Width, Options, Prompt)?.All;
        }

        // the choices' rows as they were written: each choice's first row and the row it starts on, and all rows with the
        // question's; null where a row's place is not certain
        private static (List<string> FirstRows, List<int> Starts, int All, int PromptRows)? Measure(int Width, IReadOnlyList<(string Text, string Indent)> Options, string Prompt)
        {
            var FirstRows = new List<string>();
            var Starts = new List<int>();
            int Rows = 0;
            foreach ((string Text, string Indent) in Options)
            {
                if (!SingleWidth(Text) || !Text.StartsWith(UnmarkedText, StringComparison.Ordinal))
                {
                    return null;
                }
                List<string> Lines = ConsoleUi.Wrap(Text, Width, Indent);
                if (Lines[0].Length > Width)
                {
                    //its first row is a word wider than the screen: rewriting it would leave the cursor on another row
                    return null;
                }
                Starts.Add(Rows);
                FirstRows.Add(Lines[0]);
                foreach (string Line in Lines)
                {
                    Rows += RowsOf(Line.Length, Width);
                }
            }
            if (!SingleWidth(Prompt) || Prompt.Length == 0 || Prompt.Length % Width == 0)
            {
                return null;
            }
            int PromptRows = RowsOf(Prompt.Length, Width);
            return (FirstRows, Starts, Rows + PromptRows, PromptRows);
        }

        private static int RowsOf(int Length, int Width) => Math.Max(1, (Length + Width - 1) / Width);

        // a character a terminal certainly shows in one column: printable, not combining, not a surrogate, below U+1100 (the
        // first wide block); anything else makes the choice's rows uncertain, so it is not marked
        internal static bool SingleWidth(string Text)
        {
            foreach (char C in Text)
            {
                if (C < ' ' || C == '\u007f' || C >= 'ᄀ' || char.IsSurrogate(C))
                {
                    return false;
                }
                UnicodeCategory Category = char.GetUnicodeCategory(C);
                if (Category is UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.Format or UnicodeCategory.Control)
                {
                    return false;
                }
            }
            return true;
        }
    }
}
