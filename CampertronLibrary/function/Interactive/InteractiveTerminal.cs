using System.Text;
using CampertronLibrary.function.Base;

namespace CampertronLibrary.function.Interactive
{
    // how a read from the interactive console's terminal ended
    public enum TerminalInputKind
    {
        // a line, ended by Enter
        Line,
        // Esc: the question is cancelled
        Escape,
        // Ctrl+C, read as a key while the console waits for an answer
        Interrupt,
        // the end of the input: Ctrl+D (on Windows also Ctrl+Z) on an empty line, or a terminal that is gone
        EndOfInput,
        // nothing was read: the terminal can't do what was asked (a secret, on a terminal that can't hide what is typed)
        Unavailable
    }

    // one read from the terminal. The text is never in ToString: it can be a secret, and a test's failure message or a log
    // line must never show it
    public sealed class TerminalInput
    {
        public TerminalInputKind Kind { get; }
        // the line typed (Kind Line only, else empty)
        public string Text { get; }

        private TerminalInput(TerminalInputKind Kind, string Text)
        {
            this.Kind = Kind;
            this.Text = Text;
        }

        public static TerminalInput Line(string Text) => new TerminalInput(TerminalInputKind.Line, Text ?? string.Empty);
        public static readonly TerminalInput Escape = new TerminalInput(TerminalInputKind.Escape, string.Empty);
        public static readonly TerminalInput Interrupt = new TerminalInput(TerminalInputKind.Interrupt, string.Empty);
        public static readonly TerminalInput EndOfInput = new TerminalInput(TerminalInputKind.EndOfInput, string.Empty);
        public static readonly TerminalInput Unavailable = new TerminalInput(TerminalInputKind.Unavailable, string.Empty);

        public override string ToString() => Kind == TerminalInputKind.Line ? "Line (" + Text.Length + " characters)" : Kind.ToString();
    }

    // The interactive console's terminal (v0.4.0's phase 6, D121; business-rules §11): where its lines go and where its
    // answers come from. ConsoleTerminal is the real one; the tests give their own, with scripted answers and the lines
    // recorded by kind, so they judge words and outcomes, never a screen. Plain lines only: no cursor movement and no
    // full-screen drawing. Since D130 (PT1) a new screen may start on a cleared screen (ClearScreen: the visible screen
    // only, where the terminal can; elsewhere the screen just follows), the main menu shows the logo (WriteLogo) where the
    // width is known (WidthKnown), and "Press Enter to continue." is answered by ReadContinue.
    public abstract class InteractiveTerminal
    {
        // the columns a line is wrapped at; int.MaxValue: never wrapped
        public abstract int Width { get; }
        // whether what is typed can be kept from being shown (a secret)
        public abstract bool CanHideInput { get; }
        // a plain line on standard output
        public abstract void WriteLine(string Text);
        // a heading: a plain line, emphasized only where the terminal can show it
        public abstract void WriteHeading(string Text);
        // a warning or an error, on standard error with its word ("Warning:", "Error:") before it
        public abstract void WriteWarning(string Text);
        public abstract void WriteError(string Text);
        // "Stopped." on standard error, as a Ctrl+C that ends any start of the console writes it (no "Error:" before it)
        public abstract void WriteStopped();
        // the text of a question, without a line break: the answer is typed after it
        public abstract void WritePrompt(string Text);
        // since D191: an answer written again, as the line editor wrote it back when it was typed (KeyLineReader: the text,
        // then the line's end), on a screen drawn again; never a secret's text (only the line's end)
        public virtual void WriteAnswer(string Text) => WriteLine(Text);
        // the answer to a question, shown as it is typed
        public abstract TerminalInput ReadLine();
        // a secret, never shown as it is typed; Unavailable, with nothing read, where CanHideInput is false
        public abstract TerminalInput ReadSecret();

        // ---- the screen (since D130, PT1's console findings) ----

        // Clears the visible screen (never the scrollback) and returns true, or returns false where this terminal can't
        // (redirected, a dumb terminal, one without TERM): the new screen then just follows what is shown
        public virtual bool ClearScreen() => false;
        // Width is this terminal's own, not a default: the logo is drawn whole only then
        public virtual bool WidthKnown => false;
        // a line of the Campertron logo, in the logo's color where the terminal shows color
        public virtual void WriteLogo(string Text) => WriteLine(Text);
        // the answer to "Press Enter to continue.": a line, as every answer (a test's terminal may answer it by itself)
        public virtual TerminalInput ReadContinue() => ReadLine();
        // Whether this terminal can draw a screen again over itself (since D158, PT3's HR-01: a round after a choice that stays
        // on its screen, InteractivePrompts.Redraw): a person at a terminal that clears (ClearScreen's rule) and reports its
        // size (the arrows' rule, CanMarkChoices). Elsewhere a round goes on below, as always
        public virtual bool CanRedraw => false;

        // ---- a numbered choice's marker (since v0.4.0's phase 19a, D141) ----

        // Whether this terminal can mark a choice with the Up and Down arrows (InteractiveChoiceMarker): a person at a terminal
        // that understands control sequences, whose width and height it reports. Elsewhere the numbers alone, as always
        public virtual bool CanMarkChoices => false;
        // the rows the terminal shows now (0: not known)
        public virtual int Height => 0;
        // Row written over the row RowsUp rows above the cursor, emphasized when Marked where the terminal shows color, the
        // cursor then back at Column of its own row; false where it can't (nothing written)
        public virtual bool MarkChoiceRow(int RowsUp, string Row, bool Marked, int Column) => false;
        // the answer to a numbered choice, its arrow keys told to Keys while nothing is typed; a terminal that can't mark
        // choices reads it as any answer
        public virtual TerminalInput ReadChoice(IChoiceKeys Keys) => ReadLine();

        // ---- an operation that goes on while the console waits (since v0.4.0's phase 9, D125: the campground data's refresh) ----

        // While the returned object is not disposed, Ctrl+C is read as a key (it never ends the process), so that the
        // operation's own rule decides what it does. A terminal that can't read Ctrl+C as a key keeps its own handling
        public virtual IDisposable ReadKeysAsTheyAreTyped() => NothingToRestore.Instance;

        // ---- a question (since D155: Release dry run #190's finding, the console's Ctrl+C window) ----

        // While the returned object is not disposed, a question is on the screen: Ctrl+C is read as a key from before its first
        // character until its answer is read, its retries included, so that a Ctrl+C typed at any moment of the question cancels
        // it (as Esc does; at the main menu it ends the console with 130, as it always did) instead of ending the console as an
        // interrupt; disposed (an answer, Esc, Ctrl+C, the end of the input, an exception), Ctrl+C is as it was before. Outside a
        // question it keeps ending the console. A terminal that can't read Ctrl+C as a key keeps its own handling
        public virtual IDisposable Question() => NothingToRestore.Instance;

        // The next key typed, without waiting for one and without Enter: null when none was typed; Escape, Interrupt (Ctrl+C)
        // and EndOfInput (Ctrl+D, on Windows also Ctrl+Z, or a terminal that is gone) as a question reads them; Line for any
        // other key, which an operation ignores. The key is never written back
        public virtual TerminalInputKind? NextKeyTyped() => null;

        private sealed class NothingToRestore : IDisposable
        {
            internal static readonly NothingToRestore Instance = new NothingToRestore();
            public void Dispose()
            {
            }
        }
    }

    // The terminal the console runs in. Its lines go through ConsoleUi (ER-13), so color and wrapping follow the console's
    // one policy (color only on a terminal that has it, never with NO_COLOR or TERM=dumb). Its answers are read key by key
    // (KeyLineReader), so Esc can cancel a question and a secret is never echoed; while a question is asked, from before its
    // prompt is written until its answer is read (Question, since D155), Ctrl+C is read as a key (Console.TreatControlCAsInput,
    // restored after the question), so the first Ctrl+C cancels the question instead of ending the process. Only for a person
    // at a terminal: InteractiveConsole refuses to start without one.
    internal sealed class ConsoleTerminal : InteractiveTerminal
    {
        private readonly ConsoleUi.Capabilities Caps;
        private readonly Func<ConsoleKeyInfo?> NextKey;
        private readonly Func<bool> ControlCAsInput;
        private readonly Action<bool> SetControlCAsInput;
        private readonly Func<bool> KeyAvailable;
        private readonly Func<int>? WindowWidth;
        private readonly Func<int>? WindowHeight;

        // NextKey: the next key, or null at the end of the input. ControlCAsInput and SetControlCAsInput: whether Ctrl+C is
        // read as a key. KeyAvailable: whether a key was typed (since phase 9). All the terminal's (Console.ReadKey,
        // Console.TreatControlCAsInput, Console.KeyAvailable) unless a test gives its own
        // WindowWidth (since D130): the terminal's columns as they are now, so a resized terminal wraps and draws its next
        // screen at its new width; without it (a test), or where it gives nothing usable, the width found at the start
        // WindowHeight (since phase 19a): the terminal's rows as they are now; without it, or where it gives nothing usable, no
        // choice is marked (the numbers alone)
        internal ConsoleTerminal(ConsoleUi.Capabilities Caps, Func<ConsoleKeyInfo?>? NextKey = null, Func<bool>? ControlCAsInput = null, Action<bool>? SetControlCAsInput = null,
            Func<bool>? KeyAvailable = null, Func<int>? WindowWidth = null, Func<int>? WindowHeight = null)
        {
            this.WindowWidth = WindowWidth;
            this.WindowHeight = WindowHeight;
            this.Caps = Caps;
            this.NextKey = NextKey ?? ReadKey;
            this.ControlCAsInput = ControlCAsInput ?? (() => Console.TreatControlCAsInput);
            this.SetControlCAsInput = SetControlCAsInput ?? (Value => Console.TreatControlCAsInput = Value);
            this.KeyAvailable = KeyAvailable ?? (() => Console.KeyAvailable);
        }

        public override int Width => Reported() ?? Caps.Width;
        public override bool WidthKnown => Reported() != null || Caps.WidthReported;
        public override bool CanHideInput => Caps.InputIsTerminal;
        // the console's one way of clearing (ConsoleUi.ClearVisibleScreen: a terminal that understands control sequences only)
        public override bool ClearScreen() => ConsoleUi.ClearVisibleScreen(Caps);
        // the logo's color, as the no-argument menu draws it (ConsoleUi: color only where the terminal has it)
        public override void WriteLogo(string Text) => ConsoleUi.Line(Text, ConsoleColor.DarkGreen);

        // since phase 19a: the arrows mark a choice only where the terminal understands control sequences and reports its size
        // the window's own width now (20 to 500 columns), never the width found at the start alone: a window narrowed below
        // 20 columns since would otherwise be drawn on as if it still had that width
        public override bool CanMarkChoices => Caps.Interactive && Caps.ControlSequences && Reported() != null && Height >= 2;
        // since D158: a screen is drawn again only on the terminals the arrows mark choices on: one that clears (control
        // sequences, a person at it; never redirected, dumb or without TERM; NO_COLOR changes nothing) and reports its width
        // (20 to 500 columns) and height (2 rows or more) now; elsewhere a round goes on below
        public override bool CanRedraw => Caps.Interactive && Caps.ControlSequences && Reported() != null && Height >= 2;
        public override int Height
        {
            get
            {
                if (WindowHeight == null || !Caps.OutputIsTerminal)
                {
                    return 0;
                }
                try
                {
                    int Rows = WindowHeight();
                    return Rows >= 2 && Rows <= 1000 ? Rows : 0;
                }
                catch (Exception ex) when (ex is IOException || ex is InvalidOperationException || ex is PlatformNotSupportedException || ex is ArgumentOutOfRangeException)
                {
                    return 0;
                }
            }
        }
        // only where a mark can show (its own check too, not only its caller's)
        public override bool MarkChoiceRow(int RowsUp, string Row, bool Marked, int Column) =>
            CanMarkChoices && ConsoleUi.OverwriteRowAbove(Caps, RowsUp, Row, Marked ? ConsoleColor.Green : null, Column);
        public override TerminalInput ReadChoice(IChoiceKeys Keys) => CanMarkChoices ? Read(false, Keys) : ReadLine();

        // the terminal's columns now, when it gives a usable number (as ConsoleUi.Detect judges it), else null
        private int? Reported()
        {
            if (WindowWidth == null || !Caps.OutputIsTerminal)
            {
                return null;
            }
            try
            {
                int Columns = WindowWidth();
                return Columns >= 20 && Columns <= 500 ? Columns : null;
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidOperationException || ex is PlatformNotSupportedException || ex is ArgumentOutOfRangeException)
            {
                return null;
            }
        }
        public override void WriteLine(string Text) => ConsoleUi.Line(Text);
        public override void WriteHeading(string Text) => ConsoleUi.Line(Text, ConsoleColor.Green);
        public override void WriteWarning(string Text) => ConsoleUi.Warning(Text);
        public override void WriteError(string Text) => ConsoleUi.Error(Text);
        public override void WriteStopped() => ConsoleUi.Stopped();
        public override void WritePrompt(string Text) => ConsoleUi.Prompt(Text);
        // the very bytes KeyLineReader wrote back: the text as typed (never a control character) and the line break of Enter
        public override void WriteAnswer(string Text) => ConsoleUi.Echo(ConsoleUi.Printable(Text) + Environment.NewLine);
        public override TerminalInput ReadLine() => Read(false);
        public override TerminalInput ReadSecret() => CanHideInput ? Read(true) : TerminalInput.Unavailable;

        // Ctrl+C read as a key until the operation ends, then as it was before
        public override IDisposable ReadKeysAsTheyAreTyped() => ControlCAsAKey(base.ReadKeysAsTheyAreTyped);

        // Ctrl+C read as a key from before a question's first character until its answer is read, then as it was before (D155)
        public override IDisposable Question() => ControlCAsAKey(base.Question);

        // the one way the console reads Ctrl+C as a key for a while: the mode before taken, Ctrl+C a key, and that mode given
        // back once, whatever ends it (a terminal that is gone by then changes nothing)
        private IDisposable ControlCAsAKey(Func<IDisposable> Otherwise)
        {
            bool Before;
            try
            {
                Before = ControlCAsInput();
                SetControlCAsInput(true);
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidOperationException || ex is PlatformNotSupportedException)
            {
                //a console that can't read Ctrl+C as a key: Ctrl+C keeps ending the process (ConsoleUi's handler)
                return Otherwise();
            }
            return new Restore(() => SetControlCAsInput(Before));
        }

        public override TerminalInputKind? NextKeyTyped()
        {
            try
            {
                if (!KeyAvailable())
                {
                    return null;
                }
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidOperationException)
            {
                //no terminal to read from any more: the end of the input
                return TerminalInputKind.EndOfInput;
            }
            return OperationKey(NextKey(), OperatingSystem.IsWindows());
        }

        // a key typed while an operation runs, as a question would read it (KeyLineReader's keys)
        internal static TerminalInputKind OperationKey(ConsoleKeyInfo? Next, bool CtrlZEndsInput)
        {
            if (Next == null)
            {
                return TerminalInputKind.EndOfInput;
            }
            ConsoleKeyInfo Key = Next.Value;
            char C = Key.KeyChar;
            if (C == '\u001b' || (C == '\0' && Key.Key == ConsoleKey.Escape))
            {
                return TerminalInputKind.Escape;
            }
            if (C == '\u0003')
            {
                return TerminalInputKind.Interrupt;
            }
            if (C == '\u0004' || (CtrlZEndsInput && C == '\u001a'))
            {
                return TerminalInputKind.EndOfInput;
            }
            return TerminalInputKind.Line;
        }

        private sealed class Restore : IDisposable
        {
            private Action? Undo;
            internal Restore(Action Undo) => this.Undo = Undo;
            public void Dispose()
            {
                try
                {
                    Undo?.Invoke();
                }
                catch (Exception ex) when (ex is IOException || ex is InvalidOperationException || ex is PlatformNotSupportedException)
                {
                    //the terminal is gone
                }
                Undo = null;
            }
        }

        private TerminalInput Read(bool Hidden, IChoiceKeys? Choice = null)
        {
            bool Restore = false;
            bool Before = false;
            try
            {
                Before = ControlCAsInput();
                SetControlCAsInput(true);
                Restore = true;
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidOperationException || ex is PlatformNotSupportedException)
            {
                //a console that can't read Ctrl+C as a key: Ctrl+C keeps ending the process (ConsoleUi's handler)
            }
            try
            {
                return KeyLineReader.Read(NextKey, ConsoleUi.Echo, Hidden, OperatingSystem.IsWindows(), Hidden ? null : Choice);
            }
            finally
            {
                //however the read ended (an answer, Esc, Ctrl+C, the end of the input, a failure): Ctrl+C as it was before
                if (Restore)
                {
                    try
                    {
                        SetControlCAsInput(Before);
                    }
                    catch (Exception ex) when (ex is IOException || ex is InvalidOperationException || ex is PlatformNotSupportedException)
                    {
                        //the terminal is gone
                    }
                }
            }
        }

        private static ConsoleKeyInfo? ReadKey()
        {
            try
            {
                return Console.ReadKey(true);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is IOException)
            {
                //no terminal to read from any more: the end of the input
                return null;
            }
        }
    }

    // The interactive console's line editor: an answer read key by key. Enter ends it; Backspace removes the last character
    // (written back as backspace, space, backspace, the one way to rub a character out that every terminal knows, never an
    // escape sequence; nothing for a secret); Esc and Ctrl+C end the read without an answer; Ctrl+D on an empty line, on
    // Windows also Ctrl+Z, and a key source that has ended are the end of the input. Every other control character and
    // every key without a character (the arrows, the function keys) is ignored: no cursor moves. Since v0.4.0's phase 19a
    // (D141) a numbered choice's read gives its Choice: Up and Down are told to it while nothing is typed, and Enter with
    // nothing typed answers with the choice it marked, written back as if it had been typed (one answer, one rule, whichever
    // way it was given); a secret's read never has one. A secret is never written back, not even as a mask. An answer has at
    // most MaxLength characters, so a held key or a long paste can't grow it without bound; the keys after that are ignored.
    public static class KeyLineReader
    {
        public const int MaxLength = 4096;
        public const string RubOut = "\b \b";

        // NextKey: the next key, or null at the end of the input. Echo: what is written back, as it is typed.
        // CtrlZEndsInput: Ctrl+Z on an empty line is the end of the input (Windows' end-of-file key; elsewhere it is ignored)
        public static TerminalInput Read(Func<ConsoleKeyInfo?> NextKey, Action<string> Echo, bool Hidden, bool CtrlZEndsInput) =>
            Read(NextKey, Echo, Hidden, CtrlZEndsInput, null);

        // Choice: a numbered choice's arrow keys (null: none; never for a secret)
        public static TerminalInput Read(Func<ConsoleKeyInfo?> NextKey, Action<string> Echo, bool Hidden, bool CtrlZEndsInput, IChoiceKeys? Choice)
        {
            if (Hidden)
            {
                Choice = null;
            }
            var Text = new StringBuilder();
            while (true)
            {
                ConsoleKeyInfo? Next = NextKey();
                if (Next == null)
                {
                    Echo(Environment.NewLine);
                    return TerminalInput.EndOfInput;
                }
                ConsoleKeyInfo Key = Next.Value;
                char C = Key.KeyChar;
                if (C == '\r' || C == '\n' || (C == '\0' && Key.Key == ConsoleKey.Enter))
                {
                    //Enter with nothing typed takes the marked choice, its number written back as if typed
                    string? Marked = Text.Length == 0 ? Choice?.Chosen : null;
                    if (Marked != null)
                    {
                        Echo(Marked);
                        Echo(Environment.NewLine);
                        return TerminalInput.Line(Marked);
                    }
                    Echo(Environment.NewLine);
                    return TerminalInput.Line(WithoutLoneSurrogate(Text));
                }
                if (Choice != null && C == '\0' && (Key.Key == ConsoleKey.UpArrow || Key.Key == ConsoleKey.DownArrow))
                {
                    //an arrow marks a choice only while nothing is typed; otherwise it is ignored, as every key without a character
                    if (Text.Length == 0)
                    {
                        Choice.Move(Key.Key == ConsoleKey.UpArrow ? -1 : 1);
                    }
                    continue;
                }
                if (C == '\u001b' || (C == '\0' && Key.Key == ConsoleKey.Escape))
                {
                    Echo(Environment.NewLine);
                    return TerminalInput.Escape;
                }
                if (C == '\u0003')
                {
                    Echo(Environment.NewLine);
                    return TerminalInput.Interrupt;
                }
                if (C == '\u0004' || (CtrlZEndsInput && C == '\u001a'))
                {
                    if (Text.Length == 0)
                    {
                        Echo(Environment.NewLine);
                        return TerminalInput.EndOfInput;
                    }
                    continue;
                }
                if (C == '\b' || C == '\u007f' || (C == '\0' && Key.Key == ConsoleKey.Backspace))
                {
                    if (Text.Length > 0)
                    {
                        //a character outside the Basic Multilingual Plane is two UTF-16 units: removed together
                        int Remove = Text.Length >= 2 && char.IsLowSurrogate(Text[Text.Length - 1]) && char.IsHighSurrogate(Text[Text.Length - 2]) ? 2 : 1;
                        Text.Remove(Text.Length - Remove, Remove);
                        if (!Hidden)
                        {
                            Echo(RubOut);
                        }
                    }
                    continue;
                }
                if (C == '\0' || char.IsControl(C) || Text.Length >= MaxLength)
                {
                    continue;
                }
                Text.Append(C);
                if (!Hidden)
                {
                    Echo(C.ToString());
                }
            }
        }

        // a high surrogate whose low half did not fit is not a character: left out
        private static string WithoutLoneSurrogate(StringBuilder Text)
        {
            if (Text.Length > 0 && char.IsHighSurrogate(Text[Text.Length - 1]))
            {
                Text.Remove(Text.Length - 1, 1);
            }
            return Text.ToString();
        }
    }
}
