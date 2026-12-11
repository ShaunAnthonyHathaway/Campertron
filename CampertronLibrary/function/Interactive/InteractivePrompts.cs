using System.Globalization;
using CampertronLibrary.function.Base;

namespace CampertronLibrary.function.Interactive
{
    // how a question of the interactive console ended
    public enum PromptEnd
    {
        Answered,
        // Esc: the question was cancelled
        Cancelled,
        // Ctrl+C: below the main menu it cancels the question as Esc does; at the main menu it ends the console
        Interrupted,
        // the end of the input: the console ends
        EndOfInput,
        // the terminal can't ask it (a secret, without a terminal that hides what is typed): nothing was read
        Unavailable
    }

    // How a numbered choice starts where the Up and Down arrows can mark it (D166, after candidate #204's personal test; the
    // marker is phase 19a's, D141). Every caller of InteractivePrompts.Choose says which, so no menu gets a start by accident.
    // Where the terminal can't mark a choice (redirected, dumb, without TERM, its size unknown, a list taller than the screen)
    // both are the same: nothing is marked and the numbers are the only way, as always.
    public enum ChoiceStart
    {
        // The first choice is marked as soon as the menu is shown, so Enter alone takes it and Down moves to the second: a
        // menu whose first choice opens a screen or a list, asks a question, or acts only after a y
        FirstMarked,
        // Nothing is marked until an arrow is pressed, so Enter alone asks for a number, as before D166: a choice whose first
        // option would change something at once (a toggle in a list, a setting's value, a removal), an action that asks no y
        // (the monitoring's Stop, a conflict's resolution), or a risk to confirm (Web.yaml's save with the password off, the
        // network address Beam listens on)
        NothingMarked
    }

    // the outcome of a question: its end and, when it was answered, the answer. ToString never shows the answer
    public sealed class PromptResult<T>
    {
        public PromptEnd End { get; }
        // the answer (Answered only)
        public T? Value { get; }

        internal PromptResult(PromptEnd End, T? Value = default)
        {
            this.End = End;
            this.Value = Value;
        }

        public bool IsAnswered => End == PromptEnd.Answered;
        // Esc or Ctrl+C: a question below the main menu is cancelled by either
        public bool IsCancelled => End == PromptEnd.Cancelled || End == PromptEnd.Interrupted;

        public override string ToString() => End.ToString();
    }

    // A secret the user typed (a password, a token), kept out of every text by mistake: ToString is "[hidden]", so it can't
    // reach a line, a log or a test's failure message through string formatting. Reveal gives it to the one place that uses
    // it, which never writes, shows or logs it
    public sealed class SecretText
    {
        private readonly string Value;

        internal SecretText(string Value)
        {
            this.Value = Value;
        }

        public int Length => Value.Length;
        public string Reveal() => Value;
        public override string ToString() => "[hidden]";
    }

    // The questions every screen of the interactive console asks (v0.4.0's phase 6, D121; business-rules §11): a numbered
    // choice, yes or no with an explicit default, text that is required or optional, and a secret. Each one asks in a loop,
    // never by calling itself: an answer it can't use is told in a short sentence and the question is asked again (with its
    // choices), up to its number of attempts, after which it ends as cancelled. Esc cancels a question and Ctrl+C
    // interrupts it (PromptEnd), and the end of the input ends it at once, whatever was typed before, so an input that has
    // ended can never be asked again and again. Nothing here writes a file or reads anything but the terminal; the words
    // are InteractiveWording's.
    public sealed class InteractivePrompts
    {
        // how many unusable answers a question below the main menu takes before it ends as cancelled
        public const int DefaultAttempts = 5;

        public InteractiveTerminal Terminal { get; }

        public InteractivePrompts(InteractiveTerminal Terminal)
        {
            this.Terminal = Terminal ?? throw new ArgumentNullException(nameof(Terminal));
        }

        // ---- the screen (since D130, PT1's console findings; since D191 one current screen) ----

        // the screen drawn last; something written since the last answer that a new screen would take away; the input that
        // ended at "Press Enter to continue."; a notice for the next screen
        private InteractiveScreen? Shown;
        private bool Unread;
        private bool InputEnded;
        private string? Carried;

        // Since D191 (the maintainer's finding on candidate #242: Results' Start search with the cache folder missing wrote the
        // whole Results screen again below its error): what the screen shows now, as it was written through these prompts since
        // it was last cleared (its lines, headings, questions and the answers typed after them; never a secret, which is never
        // shown), so that a round or a question asked again can draw the screen again instead of writing one more copy below.
        // Bounded: past MaxFrame entries nothing more is kept and the screen is not drawn again (it goes on below, as always)
        internal enum Kind { Line, Heading, Error, Stopped, Prompt, Answer, Logo, Alone }
        internal readonly record struct Entry(Kind Kind, string Text);
        internal const int MaxFrame = 5000;
        private List<Entry> Frame = new List<Entry>();
        private bool FrameLost;
        // where in Frame the last answer was read (what follows it is what the last action said), how many answers were read,
        // and whether one was read since the screen was last drawn from its top
        private int AnswerAt;
        private int Answers;
        private bool AnsweredSinceDrawn;
        // what the last action said, to be written again on the screen drawn again: right before the round's question (its
        // choices' heading, or its prompt) for a round that writes itself; right after Top for a screen drawn again with its top
        private List<Entry>? Pending;

        // A screen of the console (the main menu, a menu, a form, a step): made when the user arrives at it, shown at the top
        // of each of its rounds. Main: the main menu, which shows the Campertron logo
        public InteractiveScreen Screen(bool Main = false) => new InteractiveScreen(this, Main);

        // A screen's round begins. Arriving at another screen (a choice, a return, Esc) starts it on a cleared screen, after
        // "Press Enter to continue." when something was written since the last answer that the user may not have read yet (a
        // result, an error, a summary), never while a question is asked or an operation runs. Since D191 the same screen's
        // next round after an answer is drawn again whole where the terminal can (InteractiveTerminal.CanRedraw): the visible
        // screen is cleared (never the scrollback), the round writes itself, and what its last action said (an error, a
        // result, a notice) is written again right before the round's question, so the screen shows one current copy of
        // itself with the message still on it, next to its choices; when that message is longer than half the screen, "Press
        // Enter to continue."
        // is asked first and the round is drawn without it. Elsewhere (redirected output, a dumb terminal, one without TERM,
        // one whose size is not known) the round goes on below exactly as before. The main menu then shows the logo; a notice
        // carried from the screen before follows
        internal void Show(InteractiveScreen Screen) => _ = Begin(Screen, null, false);

        // Since D158 (PT3's human review, HR-01): a round of the same screen after one of its own choices that stays on it (a
        // choice included or left out, another part of a list, a day or a value checked) is drawn again whole, Top writing
        // the screen's top again (its title and explanations: what its round does not write), then what the choice said (since
        // D191 also while it is still to be read) and a notice it carried (Carry: a secret that can't be chosen, a file
        // chosen); the round then writes the rest (its state, its choices, its question). Where the terminal can't draw a
        // screen again the round goes on below exactly as Show's. Coming back to the screen from another (a part of it) is
        // arriving, as Show's, with Top written again when the screen was cleared. True when the screen was drawn from its
        // top (Top written)
        internal bool Redraw(InteractiveScreen Screen, Action? Top) => Begin(Screen, Top, true);

        private bool Begin(InteractiveScreen Screen, Action? Top, bool Again)
        {
            bool Cleared = false;
            if (!ReferenceEquals(Shown, Screen))
            {
                //what a round of the screen before was to show again, had it asked a question: below, to be read
                Flush();
                if (Unread && Shown != null)
                {
                    Continue();
                }
                Cleared = Terminal.ClearScreen();
                if (!Cleared && Shown != null)
                {
                    //the plain fallback: the new screen follows after an empty line
                    Line(string.Empty);
                }
                NewFrame();
                Shown = Screen;
                if (Screen.Main)
                {
                    Logo();
                }
                Unread = false;
            }
            else if (AnsweredSinceDrawn && Terminal.CanRedraw)
            {
                //the same screen drawn again: one current copy, never one more below the last (D158, D191), with what the last
                //action said kept on it, or read first where it would not fit
                List<Entry> Said = SinceAnswer();
                if (!Fits(Said))
                {
                    Continue();
                    Said.Clear();
                }
                Cleared = Terminal.ClearScreen();
                if (Cleared)
                {
                    NewFrame();
                    if (Screen.Main)
                    {
                        Logo();
                    }
                    if (Carried != null)
                    {
                        Said.AddRange(ConsoleUi.Wrap(Carried, Terminal.Width, "  ").Select(Text => new Entry(Kind.Line, Text)));
                        Carried = null;
                    }
                    Unread = false;
                    if (Said.Count > 0)
                    {
                        Pending = Said;
                    }
                }
            }
            if (Again && Cleared && Top != null)
            {
                Top();
                Flush();
            }
            if (Carried != null)
            {
                string Notice = Carried;
                Carried = null;
                Say(Notice);
            }
            return Again && Cleared;
        }

        // a notice for the next screen's top (Cancelled., after Esc in a menu below the main menu); since D158 also a choice's
        // own sentence for the top of its screen drawn again (Redraw), said once
        public void Carry(string Text) => Carried = Text;

        // "Press Enter to continue.", answered by a line; Esc and Ctrl+C continue too. The end of the input ends the next
        // question at once (the console then ends as it always does at the end of the input)
        public void Continue()
        {
            if (InputEnded)
            {
                return;
            }
            TerminalInput Input;
            //Ctrl+C a key from before the prompt's first character until its answer is read (D155)
            using (Terminal.Question())
            {
                Prompt(InteractiveWording.PressEnter);
                Input = Terminal.ReadContinue();
            }
            Record(Kind.Answer, string.Empty);
            AnswerAt = Frame.Count;
            if (Input.Kind == TerminalInputKind.EndOfInput)
            {
                InputEnded = true;
            }
            Unread = false;
        }

        // an error or Stopped. written by the console itself (InteractiveConsole), counted as something to read
        public void Error(string Text)
        {
            Put(Kind.Error, Text);
            Unread = true;
        }
        public void Stopped()
        {
            Put(Kind.Stopped, string.Empty);
            Unread = true;
        }
        // a line alone, never wrapped or indented, so the terminal copies it whole (InteractiveResultsView: a booking link, a
        // campsite's ID); counted as something to read
        internal void Alone(string Text)
        {
            Put(Kind.Alone, Text);
            Unread = true;
        }

        private void Prompt(string Text)
        {
            //a question: what the round's last action said, to be shown again, comes right before it
            Flush();
            Put(Kind.Prompt, Text);
            Unread = true;
        }

        // an answer: nothing is read once the input ended at a continuation; what was shown before it has been seen. Hidden:
        // a secret, of which nothing is kept (only the line it ended)
        private TerminalInput ReadAnswer(Func<TerminalInput> Read, bool Hidden = false)
        {
            if (InputEnded)
            {
                return TerminalInput.EndOfInput;
            }
            TerminalInput Input = Read();
            if (Input.Kind != TerminalInputKind.Unavailable)
            {
                //the answer as the line editor wrote it back (KeyLineReader): what was typed, else only the line's end
                Record(Kind.Answer, !Hidden && Input.Kind == TerminalInputKind.Line ? Input.Text : string.Empty);
            }
            AnswerAt = Frame.Count;
            Answers++;
            AnsweredSinceDrawn = true;
            Unread = false;
            return Input;
        }

        // a plain line, wrapped at the terminal's width; a wrapped part starts with Indent
        public void Say(string Text, string Indent = "  ")
        {
            foreach (string Wrapped in ConsoleUi.Wrap(Text, Terminal.Width, Indent))
            {
                Line(Wrapped);
            }
            Unread = true;
        }

        // an empty line, then the heading
        public void Heading(string Text)
        {
            Unread = true;
            Line(string.Empty);
            foreach (string Wrapped in ConsoleUi.Wrap(Text, Terminal.Width, "  "))
            {
                Put(Kind.Heading, Wrapped);
            }
        }

        // ---- what the screen shows (since D191) ----

        // A place on the screen shown now: what it shows up to there, for a question or a loop of questions on one screen
        // that is asked again after an answer (Again)
        public sealed class ScreenPlace
        {
            internal InteractiveScreen? Screen { get; }
            internal IReadOnlyList<Entry>? Above { get; }
            internal int Answers { get; }

            internal ScreenPlace(InteractiveScreen? Screen, IReadOnlyList<Entry>? Above, int Answers)
            {
                this.Screen = Screen;
                this.Above = Above;
                this.Answers = Answers;
            }
        }

        public ScreenPlace Place() => new ScreenPlace(Shown, FrameLost ? null : Frame.ToList(), Answers);

        // Since D191: a question, or a loop's question, asked again on the same screen after an answer (one it could not use,
        // a path that could not be read, a destination not offered) draws the screen again where the terminal can: cleared
        // (never the scrollback), what it showed up to At written again (the answers typed into it included, never a secret),
        // then what was said since the last answer (why it is asked again), or, when that is longer than half the screen,
        // after "Press Enter to continue." without it; the question then follows, never one more copy below the last.
        // Elsewhere, and when nothing was answered since At, nothing happens: the question goes on below as before
        public void Again(ScreenPlace At)
        {
            if (At.Above == null || Answers == At.Answers || FrameLost || !Terminal.CanRedraw)
            {
                return;
            }
            List<Entry> Said = SinceAnswer();
            if (!Fits(Said))
            {
                Continue();
                Said.Clear();
            }
            if (!Terminal.ClearScreen())
            {
                return;
            }
            NewFrame();
            Shown = At.Screen;
            foreach (Entry Above in At.Above)
            {
                Write(Above);
            }
            foreach (Entry Line in Said)
            {
                Write(Line);
            }
            Unread = Said.Count > 0;
        }

        // the screen was cleared (or a new one began): nothing of the last is shown
        private void NewFrame()
        {
            Frame = new List<Entry>();
            FrameLost = false;
            AnswerAt = 0;
            AnsweredSinceDrawn = false;
            Pending = null;
        }

        // what was written since the last answer, but questions (the one being asked is not yet answered)
        private List<Entry> SinceAnswer() =>
            FrameLost ? new List<Entry>() : Frame.Skip(Math.Min(AnswerAt, Frame.Count)).Where(E => E.Kind != Kind.Prompt && E.Kind != Kind.Answer && E.Kind != Kind.Logo).ToList();

        // whether what the last action said can stay on the screen drawn again: at most half the rows the terminal shows (a
        // terminal that draws again but tells no height: always)
        private bool Fits(List<Entry> Said) => Terminal.Height <= 0 || Rows(Said) <= Terminal.Height / 2;

        // the rows these lines take at the terminal's width (an error's word before it counted)
        private int Rows(IEnumerable<Entry> Lines)
        {
            int Width = Terminal.Width;
            int Total = 0;
            foreach (Entry E in Lines)
            {
                int Length = E.Text.Length + (E.Kind == Kind.Error ? 7 : E.Kind == Kind.Stopped ? 8 : 0);
                Total += Width <= 0 || Width == int.MaxValue ? 1 : Math.Max(1, (Length + Width - 1) / Width);
            }
            return Total;
        }

        private void Flush()
        {
            if (Pending == null)
            {
                return;
            }
            List<Entry> Lines = Pending;
            Pending = null;
            foreach (Entry E in Lines)
            {
                Write(E);
            }
            Unread = true;
        }

        private void Line(string Text) => Put(Kind.Line, Text);

        private void Logo()
        {
            foreach (string Text in InteractiveBranding.For(Terminal))
            {
                Write(new Entry(Kind.Logo, Text));
            }
        }

        // a line of the round
        private void Put(Kind Of, string Text) => Write(new Entry(Of, Text));

        // written to the terminal, and kept as what the screen shows
        private void Write(Entry E)
        {
            switch (E.Kind)
            {
                case Kind.Heading:
                    Terminal.WriteHeading(E.Text);
                    break;
                case Kind.Error:
                    Terminal.WriteError(E.Text);
                    break;
                case Kind.Stopped:
                    Terminal.WriteStopped();
                    break;
                case Kind.Prompt:
                    Terminal.WritePrompt(E.Text);
                    break;
                case Kind.Answer:
                    Terminal.WriteAnswer(E.Text);
                    break;
                case Kind.Logo:
                    Terminal.WriteLogo(E.Text);
                    break;
                default:
                    Terminal.WriteLine(E.Text);
                    break;
            }
            Record(E.Kind, E.Text);
        }

        private void Record(Kind Of, string Text)
        {
            if (FrameLost)
            {
                return;
            }
            if (Frame.Count >= MaxFrame)
            {
                FrameLost = true;
                Frame = new List<Entry>();
                return;
            }
            Frame.Add(new Entry(Of, Text));
        }

        // How many entries a part of a paged list shows (v0.6.0's PR 3, D182; PS-14). A list of the console is shown a part at
        // a time, Most entries at most (25). A choice is marked only where all its rows and the question's fit the screen with
        // one row to spare (InteractiveChoiceMarker.Fits), so until D182 a full part with its other choices (the next part,
        // Find, the way back: 29 rows) was never marked on a terminal of 24 rows: the arrows did nothing there. Now the caller
        // says which choices a part of a given size would show, and the largest size whose choices the screen can mark is
        // taken, counted by the marker's own rule (InteractiveChoiceMarker.RowsNeeded: each row as it is written, a wrapped entry's
        // rows included). Never fewer than LeastPart entries (or Most, if that is less): where not even that part can be
        // marked, the list is shown Most at a time as before, unmarked. A list that fits whole is still shown whole.
        // Where the choices could not be marked on a screen of any height (redirected, no control sequences, no size
        // reported, text of uncertain width) a part is Most entries, as always: nothing changes there. The numbers work
        // everywhere either way, and no word about the arrows or the height is written.
        internal const int LeastPart = 5;
        public int PartSize(int Most, Func<int, IReadOnlyList<string>> ChoicesOf)
        {
            int? RowsOf(int Size)
            {
                IReadOnlyList<string> Options = ChoicesOf(Size);
                return Options.Count == 0 ? null : InteractiveChoiceMarker.RowsNeeded(Terminal, Numbered(Options), InteractiveWording.ChoosePrompt(Options.Count));
            }
            if (Most < 1 || RowsOf(Most) == null)
            {
                //nothing of the height: these choices are not marked here on any screen
                return Most;
            }
            int Height = Terminal.Height;
            int Least = Math.Min(LeastPart, Most);
            for (int Size = Most; Size >= Least; Size--)
            {
                if (RowsOf(Size) is int Rows && Rows < Height)
                {
                    return Size;
                }
            }
            return Most;
        }

        // the choices as Choose writes them: each with its number, and the indent its wrapped rows start with
        private static List<(string Text, string Indent)> Numbered(IReadOnlyList<string> Options)
        {
            var Written = new List<(string Text, string Indent)>(Options.Count);
            for (int i = 0; i < Options.Count; i++)
            {
                string Number = (i + 1).ToString(CultureInfo.InvariantCulture);
                Written.Add(("  " + Number + ". " + Options[i], new string(' ', 4 + Number.Length + 2)));
            }
            return Written;
        }


        // a numbered choice: the heading, the options numbered from 1, and the question; the answer is the option's index
        // (from 0). Start (D166): whether the first choice is marked when the choices are shown, where the terminal can mark
        // one (ChoiceStart). Attempts: null asks until there is an answer (the main menu, where every answer needs a key)
        public PromptResult<int> Choose(string Title, IReadOnlyList<string> Options, ChoiceStart Start, int? Attempts = DefaultAttempts)
        {
            if (Options == null || Options.Count == 0)
            {
                throw new ArgumentException("A choice needs at least one option.", nameof(Options));
            }
            int Tries = 0;
            //since D191: an answer it can't use draws the screen again (AskAgain), never one more copy of the choices below
            ScreenPlace Before = Place();
            //Ctrl+C a key for the whole question, its retries included, from before its first character (D155)
            using IDisposable Asking = Terminal.Question();
            while (true)
            {
                //what the round's last action said, to be shown again, comes right before its choices
                Flush();
                Heading(Title);
                List<(string Text, string Indent)> Written = Numbered(Options);
                foreach ((string Text, string Indent) in Written)
                {
                    Say(Text, Indent);
                }
                string Question = InteractiveWording.ChoosePrompt(Options.Count);
                Prompt(Question);
                //since v0.4.0's phase 19a (D141): where the terminal can show it, the Up and Down arrows mark a choice and Enter
                //takes it, answered with its number as if typed; the numbers work everywhere, and the answer is judged below
                //either way. A terminal that can't (or choices it can't mark) reads the answer as before
                InteractiveChoiceMarker? Marker = InteractiveChoiceMarker.Fits(Terminal, Written, Question);
                //since D166: a menu that starts on its first choice marks it at once, with the question written and before a key
                //is read, by the marker's own move (as Down from nothing marked), so the first choice shows "> " and Enter takes it;
                //each round (an answer that could not be used included) starts the same way. Nothing once the input has ended
                if (Marker != null && Start == ChoiceStart.FirstMarked && !InputEnded)
                {
                    Marker.MarkFirst();
                }
                TerminalInput Input = ReadAnswer(Marker != null ? () => Terminal.ReadChoice(Marker) : Terminal.ReadLine);
                if (Input.Kind != TerminalInputKind.Line)
                {
                    return Ended<int>(Input);
                }
                if (TryNumber(Input.Text, Options.Count, out int Chosen))
                {
                    return new PromptResult<int>(PromptEnd.Answered, Chosen - 1);
                }
                if (OutOfAttempts(ref Tries, Attempts))
                {
                    return new PromptResult<int>(PromptEnd.Cancelled);
                }
                AskAgain(Before, Input.Text.Trim().Length == 0 ? InteractiveWording.NoChoice(Options.Count) : InteractiveWording.NotAChoice(Options.Count));
            }
        }

        // yes or no. DefaultAnswer is what Enter alone answers, shown as the capital letter of [Y/n] or [y/N]; y, yes, n and
        // no are understood in any case
        public PromptResult<bool> Confirm(string Question, bool DefaultAnswer, int Attempts = DefaultAttempts)
        {
            int Tries = 0;
            //since D191: an answer it can't use draws the screen again (AskAgain), never one more question below
            ScreenPlace Before = Place();
            //Ctrl+C a key for the whole question, its retries included, from before its first character (D155)
            using IDisposable Asking = Terminal.Question();
            while (true)
            {
                Prompt(Question + (DefaultAnswer ? " [Y/n]: " : " [y/N]: "));
                TerminalInput Input = ReadAnswer(Terminal.ReadLine);
                if (Input.Kind != TerminalInputKind.Line)
                {
                    return Ended<bool>(Input);
                }
                string Answer = Input.Text.Trim().ToLowerInvariant();
                if (Answer.Length == 0)
                {
                    return new PromptResult<bool>(PromptEnd.Answered, DefaultAnswer);
                }
                if (Answer == "y" || Answer == "yes")
                {
                    return new PromptResult<bool>(PromptEnd.Answered, true);
                }
                if (Answer == "n" || Answer == "no")
                {
                    return new PromptResult<bool>(PromptEnd.Answered, false);
                }
                if (OutOfAttempts(ref Tries, Attempts))
                {
                    return new PromptResult<bool>(PromptEnd.Cancelled);
                }
                AskAgain(Before, InteractiveWording.YesOrNo);
            }
        }

        // text, without the spaces around it. Required: an empty answer is asked again; else it is the answer (""). Check
        // returns what is wrong with an answer, in fixed words that never repeat it, or null when it can be used. Trim false
        // (since v0.4.0's phase 8, D124): the answer exactly as typed, spaces included, for a form that judges them itself
        // (a search's name, a filter's value, a file name); an answer of only spaces is then empty for Required alone
        // (since v0.4.0's phase 22, D150) EnterKeeps: for an answer that is not Required, the value an empty answer stands for,
        // named in the question instead of "Enter leaves it empty"; the answer is still "" and the caller uses that value
        public PromptResult<string> Text(string Question, bool Required, Func<string, string?>? Check = null, int Attempts = DefaultAttempts, bool Trim = true, string? EnterKeeps = null)
        {
            int Tries = 0;
            //since D191: an answer it can't use draws the screen again (AskAgain), never one more question below
            ScreenPlace Before = Place();
            //Ctrl+C a key for the whole question, its retries included, from before its first character (D155)
            using IDisposable Asking = Terminal.Question();
            while (true)
            {
                Prompt(Question + (Required ? ": " : EnterKeeps != null ? InteractiveWording.EnterKeeps(EnterKeeps) : InteractiveWording.OptionalSuffix));
                TerminalInput Input = ReadAnswer(Terminal.ReadLine);
                if (Input.Kind != TerminalInputKind.Line)
                {
                    return Ended<string>(Input);
                }
                string Answer = Trim ? Input.Text.Trim() : Input.Text;
                string? Problem = Answer.Trim().Length == 0
                    ? (Required ? InteractiveWording.Required : null)
                    : Check?.Invoke(Answer);
                if (Problem == null)
                {
                    return new PromptResult<string>(PromptEnd.Answered, Answer);
                }
                if (OutOfAttempts(ref Tries, Attempts))
                {
                    return new PromptResult<string>(PromptEnd.Cancelled);
                }
                AskAgain(Before, Problem);
            }
        }

        // a secret, typed without being shown and never written back; an empty one is asked again. On a terminal that can't
        // hide what is typed nothing is read: the question says so and ends Unavailable (it never pretends to hide it)
        public PromptResult<SecretText> Secret(string Question, int Attempts = DefaultAttempts)
        {
            int Tries = 0;
            //since D191: an answer it can't use draws the screen again (AskAgain), never one more question below
            ScreenPlace Before = Place();
            //Ctrl+C a key for the whole question, its retries included, from before its first character (D155)
            using IDisposable Asking = Terminal.Question();
            while (true)
            {
                if (!Terminal.CanHideInput)
                {
                    Say(InteractiveWording.SecretNeedsTerminal);
                    return new PromptResult<SecretText>(PromptEnd.Unavailable);
                }
                Prompt(Question + InteractiveWording.SecretSuffix);
                TerminalInput Input = ReadAnswer(Terminal.ReadSecret, Hidden: true);
                if (Input.Kind == TerminalInputKind.Unavailable)
                {
                    Say(InteractiveWording.SecretNeedsTerminal);
                    return new PromptResult<SecretText>(PromptEnd.Unavailable);
                }
                if (Input.Kind != TerminalInputKind.Line)
                {
                    return Ended<SecretText>(Input);
                }
                if (Input.Text.Length > 0)
                {
                    return new PromptResult<SecretText>(PromptEnd.Answered, new SecretText(Input.Text));
                }
                if (OutOfAttempts(ref Tries, Attempts))
                {
                    return new PromptResult<SecretText>(PromptEnd.Cancelled);
                }
                AskAgain(Before, InteractiveWording.SecretEmpty);
            }
        }

        // since D191: why a question is asked again, on the screen drawn again as it was before the question where the
        // terminal can (Again), else below the answer as always; the question then follows
        private void AskAgain(ScreenPlace Start, string Problem)
        {
            Again(Start);
            Say(Problem);
        }

        // one more unusable answer; true (and the reason said) when it was the last one allowed
        private bool OutOfAttempts(ref int Tries, int? Attempts)
        {
            Tries++;
            if (Attempts.HasValue && Tries >= Attempts.Value)
            {
                Say(InteractiveWording.TooManyAttempts);
                return true;
            }
            return false;
        }

        private static PromptResult<T> Ended<T>(TerminalInput Input)
        {
            return new PromptResult<T>(Input.Kind switch
            {
                TerminalInputKind.Escape => PromptEnd.Cancelled,
                TerminalInputKind.Interrupt => PromptEnd.Interrupted,
                TerminalInputKind.Unavailable => PromptEnd.Unavailable,
                _ => PromptEnd.EndOfInput
            });
        }

        // a whole number from 1 to Count, in ASCII digits, with spaces around it allowed (no sign, no other characters)
        internal static bool TryNumber(string Text, int Count, out int Number)
        {
            Number = 0;
            string Digits = (Text ?? string.Empty).Trim();
            if (Digits.Length == 0 || Digits.Length > 9 || !Digits.All(C => C >= '0' && C <= '9'))
            {
                return false;
            }
            Number = int.Parse(Digits, NumberStyles.None, CultureInfo.InvariantCulture);
            return Number >= 1 && Number <= Count;
        }
    }
}
