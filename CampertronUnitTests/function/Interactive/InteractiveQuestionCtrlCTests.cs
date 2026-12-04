using CampertronLibrary.function.Base;
using CampertronLibrary.function.Interactive;

namespace CampertronUnitTests.function.Interactive
{
    // The interactive console's Ctrl+C at a question (D155, Release dry run #190's finding): Ctrl+C is read as a key from before a
    // question's first character until its answer is read, its retries included, so that a Ctrl+C typed at any moment of the
    // question cancels it instead of reaching the terminal as an interrupt that ends the console ("Stopped."). Outside a question
    // it keeps ending the console, and the mode before the question is given back however it ends. Deterministic: the terminal's
    // mode is recorded at every character the console writes (however its writes are cut), the prompts are found in what was
    // written, and a Ctrl+C is typed at an exact character (its index from a run without it, the output being the same up to it)
    // or at the read's own look at the mode: never a timer, never a pseudo-terminal's timing.
    [NonParallelizable]
    public class InteractiveQuestionCtrlCTests
    {
        private string Root = string.Empty;
        private string Settings => Path.Join(Root, "CampertronConfig");
        private ConsoleUi.Capabilities OriginalCapabilities = null!;
        private Action<ConsoleColor?> OriginalApplyColor = null!;
        private TextWriter OriginalOut = null!;
        private TextWriter OriginalError = null!;
        private Recording Out = null!;
        private StringWriter Err = null!;

        private const string WebText = "passwordProtection: true\nnetworkListening: true\n";
        private const string YesNo = "Require a password (passwordProtection)? [Y/n]: ";
        private const string FormMenu = "Choose a number from 1 to 6: ";

        // what the console writes, character by character, with the terminal's Ctrl+C mode at each (Mode, set by the test), and a
        // hook before and after each character (its index)
        private sealed class Recording : StringWriter
        {
            internal Func<bool> Mode = () => false;
            internal readonly List<bool> ModeAt = new List<bool>();
            internal Action<int>? Before;
            internal Action<int>? After;

            public override void Write(char Value)
            {
                int At = GetStringBuilder().Length;
                Before?.Invoke(At);
                ModeAt.Add(Mode());
                base.Write(Value);
                After?.Invoke(At);
            }
            public override void Write(string? Value)
            {
                foreach (char C in Value ?? string.Empty)
                {
                    Write(C);
                }
            }
            public override void Write(char[] Buffer, int Index, int Count)
            {
                for (int I = 0; I < Count; I++)
                {
                    Write(Buffer[Index + I]);
                }
            }
            public override void Write(ReadOnlySpan<char> Buffer)
            {
                foreach (char C in Buffer)
                {
                    Write(C);
                }
            }
            public override void WriteLine(string? Value)
            {
                Write(Value);
                Write(CoreNewLine);
            }
            public override void WriteLine(ReadOnlySpan<char> Buffer)
            {
                Write(Buffer);
                Write(CoreNewLine);
            }
            public override void WriteLine() => Write(CoreNewLine);

            // the mode at each character of Text where it was written (its Nth appearance)
            internal IReadOnlyList<bool> ModeOver(string Text, int Nth = 1)
            {
                int At = IndexOf(Text, Nth);
                Assert.That(At, Is.GreaterThanOrEqualTo(0), "written: " + Text);
                return ModeAt.Skip(At).Take(Text.Length).ToList();
            }

            internal int IndexOf(string Text, int Nth = 1)
            {
                string All = ToString();
                int At = -1;
                for (int N = 0; N < Nth; N++)
                {
                    At = All.IndexOf(Text, At + 1, StringComparison.Ordinal);
                    if (At < 0)
                    {
                        return -1;
                    }
                }
                return At;
            }
        }

        // the terminal's Ctrl+C mode as the console sets it
        private sealed class Mode
        {
            internal bool Now;
            internal int Sets;
            internal Func<bool> Throwing = () => false;
            internal bool Get() => Now;
            internal void Set(bool Value)
            {
                Sets++;
                if (Throwing())
                {
                    throw new IOException("the terminal can't");
                }
                Now = Value;
            }
        }

        [SetUp]
        public void Setup()
        {
            Root = Path.Join(Path.GetTempPath(), "CampertronQuestionCtrlC-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Settings);
            File.WriteAllText(Path.Join(Settings, "General.yaml"), "outputTo: Console\n");
            File.WriteAllText(Path.Join(Settings, "Web.yaml"), WebText);
            OriginalCapabilities = ConsoleUi.Current;
            OriginalApplyColor = ConsoleUi.ApplyColor;
            OriginalOut = Console.Out;
            OriginalError = Console.Error;
            Fresh();
            ConsoleUi.Current = new ConsoleUi.Capabilities { OutputIsTerminal = true, InputIsTerminal = true, ErrorIsTerminal = true, ControlSequences = false, Color = false, Width = 80 };
            ConsoleUi.ApplyColor = Color => { };
        }

        private void Fresh()
        {
            Out?.Dispose();
            Err?.Dispose();
            Out = new Recording();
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
            Directory.Delete(Root, true);
        }

        private static ConsoleKeyInfo Key(char C) => new ConsoleKeyInfo(C, C == '\r' ? ConsoleKey.Enter : C == '\u001b' ? ConsoleKey.Escape : ConsoleKey.NoName, false, false, false);

        private InteractiveSession Session(InteractiveTerminal Terminal) =>
            new InteractiveSession(Terminal, typeof(InteractiveConsole).Assembly, () => new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc),
                () => new CampertronInternalConfig { ConfigPath = Settings, CachePath = Path.Join(Root, "CampertronCache") });

        // keys the test can still add to while the console reads them
        private sealed class Keys
        {
            private readonly LinkedList<char> Left;
            internal Keys(string Typed) => Left = new LinkedList<char>(Typed);
            internal void TypeNext(char C) => Left.AddFirst(C);
            internal ConsoleKeyInfo? Next()
            {
                if (Left.Count == 0)
                {
                    return null;
                }
                char C = Left.First!.Value;
                Left.RemoveFirst();
                return Key(C);
            }
        }

        public enum Kind
        {
            Choose,
            Confirm,
            Text,
            Secret,
            Continue
        }

        // every kind of question reads Ctrl+C as a key at each character of its prompt and when its read begins, and gives the mode
        // back once it ends
        [TestCase(Kind.Choose)]
        [TestCase(Kind.Confirm)]
        [TestCase(Kind.Text)]
        [TestCase(Kind.Secret)]
        [TestCase(Kind.Continue)]
        public void EveryKindOfQuestion_ReadsCtrlCAsAKey_FromItsFirstCharacterToItsRead_ThenGivesTheModeBack(Kind Asked)
        {
            var M = new Mode();
            Out.Mode = M.Get;
            var AtReads = new List<bool>();
            string Typed = Asked switch { Kind.Choose => "1\r", Kind.Confirm => "y\r", Kind.Secret => "s3cret\r", Kind.Continue => "\r", _ => "words\r" };
            var K = new Keys(Typed);
            bool Reading = false;
            string Prompt = Asked switch
            {
                Kind.Choose => "Choose a number from 1 to 2: ",
                Kind.Confirm => "Go on [y/N]: ",
                Kind.Secret => "The secret" + InteractiveWording.SecretSuffix,
                Kind.Continue => InteractiveWording.PressEnter,
                _ => "A word: "
            };
            var Terminal = new ConsoleTerminal(ConsoleUi.Current, () => { Reading = true; return K.Next(); }, () =>
            {
                //the read's own look at the mode as it begins, once the prompt is written (it takes the mode before it to give
                //it back; the question's own look, before its prompt, sees the mode before the question)
                if (!Reading && Out.ToString().EndsWith(Prompt, StringComparison.Ordinal))
                {
                    AtReads.Add(M.Now);
                }
                return M.Get();
            }, M.Set);
            var Prompts = new InteractivePrompts(Terminal);

            bool Answered = Asked switch
            {
                Kind.Choose => Prompts.Choose("Pick one", new[] { "One", "Two" }, ChoiceStart.FirstMarked).End == PromptEnd.Answered,
                Kind.Confirm => Prompts.Confirm("Go on", false).End == PromptEnd.Answered,
                Kind.Secret => Prompts.Secret("The secret").End == PromptEnd.Answered,
                Kind.Continue => true,
                _ => Prompts.Text("A word", true).End == PromptEnd.Answered
            };
            if (Asked == Kind.Continue)
            {
                Prompts.Continue();
            }

            Assert.That(Answered, Is.True);
            Assert.That(Out.ModeOver(Prompt), Is.Not.Empty.And.All.True, "Ctrl+C a key at every character of the prompt, the first and the last included");
            Assert.That(AtReads, Is.Not.Empty.And.All.True, "and when the read begins: no moment between the prompt and the read");
            Assert.That(M.Now, Is.False, "the mode before the question, given back");
        }

        public enum Moment
        {
            BeforeTheFirstCharacter,
            DuringThePrompt,
            AfterTheLastCharacter,
            AsTheReadBegins,
            DuringTheRead
        }

        // A Ctrl+C typed at each moment of a question, as the terminal treats it: a key when Ctrl+C is read as one, else the
        // interrupt (ConsoleUi's handler: "Stopped." and the process's end, nothing read after it). At every moment the mode is
        // a key's, and the key cancels the question as the console's rule says (the form's menu again), never the console's end:
        // no "Stopped.", the console ends at the end of its input with 0, nothing written
        [TestCase(Moment.BeforeTheFirstCharacter)]
        [TestCase(Moment.DuringThePrompt)]
        [TestCase(Moment.AfterTheLastCharacter)]
        [TestCase(Moment.AsTheReadBegins)]
        [TestCase(Moment.DuringTheRead)]
        public void ACtrlCAtAnyMomentOfAQuestion_CancelsIt_AndNeverEndsTheConsole(Moment When)
        {
            //where the prompt is written, from a run without the Ctrl+C (the console writes the same up to it)
            var Dry = new Mode();
            var DryKeys = new Keys("3\r2\r1\r");
            Assert.That(InteractiveConsole.Run(Session(new ConsoleTerminal(ConsoleUi.Current, DryKeys.Next, Dry.Get, Dry.Set))), Is.Zero);
            int At = Out.IndexOf(YesNo);
            Assert.That(At, Is.GreaterThan(0), Out.ToString());
            Fresh();

            var M = new Mode();
            Out.Mode = M.Get;
            var K = new Keys("3\r2\r1\r");
            bool? ModeWhenTyped = null;
            bool Interrupted = false;
            bool PromptWritten = false;
            int ReadAfterPrompt = 0;
            void TypeCtrlC()
            {
                if (ModeWhenTyped != null)
                {
                    return;
                }
                ModeWhenTyped = M.Now;
                if (M.Now)
                {
                    K.TypeNext('\u0003');
                }
                else
                {
                    //the terminal's interrupt: what ConsoleUi's handler does, then nothing more is read from the ended process
                    Interrupted = true;
                    Console.Error.WriteLine(ConsoleUi.StoppedText);
                }
            }
            Out.Before = I =>
            {
                if ((When == Moment.BeforeTheFirstCharacter && I == At) || (When == Moment.DuringThePrompt && I == At + YesNo.Length / 2))
                {
                    TypeCtrlC();
                }
            };
            Out.After = I =>
            {
                if (I == At + YesNo.Length - 1)
                {
                    PromptWritten = true;
                    if (When == Moment.AfterTheLastCharacter)
                    {
                        TypeCtrlC();
                    }
                    if (When == Moment.DuringTheRead)
                    {
                        //one key typed into the answer, then the Ctrl+C while it is read
                        K.TypeNext('y');
                    }
                }
            };
            var Terminal = new ConsoleTerminal(ConsoleUi.Current, () =>
            {
                if (PromptWritten && When == Moment.DuringTheRead && ReadAfterPrompt++ == 1)
                {
                    TypeCtrlC();
                }
                return Interrupted ? null : K.Next();
            }, () =>
            {
                if (PromptWritten && When == Moment.AsTheReadBegins)
                {
                    TypeCtrlC();
                }
                return M.Get();
            }, M.Set);

            int Code = InteractiveConsole.Run(Session(Terminal));

            Assert.That(ModeWhenTyped, Is.True, "Ctrl+C typed at " + When + " is read as a key, never the terminal's interrupt");
            Assert.That(Err.ToString(), Does.Not.Contain(ConsoleUi.StoppedText), "the console never ended as an interrupt");
            Assert.That(Out.ToString().Split(FormMenu).Length - 1, Is.EqualTo(2), "the question cancelled: the form's menu again");
            Assert.That(Code, Is.Zero, "the console ends at the end of its input");
            Assert.That(File.ReadAllText(Path.Join(Settings, "Web.yaml")), Is.EqualTo(WebText), "nothing written");
            Assert.That(M.Now, Is.False);
        }

        // outside a question Ctrl+C keeps ending the console: the screens' own lines (a menu's screen, a form's words, a field's
        // explanation) are written with the mode as it was, never a key's
        [Test]
        public void OutsideAQuestion_CtrlCIsNoKey_SoItStillEndsTheConsole()
        {
            var M = new Mode();
            Out.Mode = M.Get;
            var K = new Keys("3\r2\r1\rn\r");
            var Terminal = new ConsoleTerminal(ConsoleUi.Current, K.Next, M.Get, M.Set);

            Assert.That(InteractiveConsole.Run(Session(Terminal)), Is.Zero);
            foreach (string Line in new[] { "Settings (nothing is saved until you choose to)", "Web.yaml holds the settings", "On (the default): the web UI asks for its password" })
            {
                Assert.That(Out.ModeOver(Line), Has.All.False, "a screen's line with Ctrl+C as it was, so it ends the console there: " + Line);
            }
            Assert.That(M.Now, Is.False);
        }

        public enum Ending
        {
            Answered,
            AnsweredAfterARetry,
            Escape,
            CtrlC,
            EndOfInput,
            TerminalGone,
            RestoreFails
        }

        // the mode before a question is given back exactly, however the question ends: an answer, after a retry, Esc, Ctrl+C, the
        // end of the input, a terminal that is gone during the read (the exception goes on, the mode given back first) or one that
        // can't take the mode back (nothing thrown at the question's end); a question asked while Ctrl+C is already a key (an
        // operation) leaves it a key
        [TestCase(Ending.Answered, false)]
        [TestCase(Ending.Answered, true)]
        [TestCase(Ending.AnsweredAfterARetry, false)]
        [TestCase(Ending.Escape, false)]
        [TestCase(Ending.CtrlC, false)]
        [TestCase(Ending.EndOfInput, false)]
        [TestCase(Ending.TerminalGone, false)]
        [TestCase(Ending.RestoreFails, false)]
        public void TheModeBeforeAQuestion_IsGivenBack_HoweverItEnds(Ending Ends, bool Before)
        {
            var M = new Mode { Now = Before };
            string Typed = Ends switch { Ending.Answered => "y\r", Ending.AnsweredAfterARetry => "x\ry\r", Ending.Escape => "\u001b", Ending.CtrlC => "\u0003", _ => string.Empty };
            var K = new Keys(Typed);
            //the terminal can't take the mode back: every set after the question's own (its scope's and its read's) fails
            M.Throwing = () => Ends == Ending.RestoreFails && M.Sets > 2;
            var Terminal = new ConsoleTerminal(ConsoleUi.Current, () =>
            {
                if (Ends == Ending.TerminalGone)
                {
                    throw new IOException("the terminal is gone");
                }
                return K.Next();
            }, M.Get, M.Set);
            var Prompts = new InteractivePrompts(Terminal);

            if (Ends == Ending.TerminalGone)
            {
                Assert.That(() => Prompts.Confirm("Go on", false), Throws.InstanceOf<IOException>());
            }
            else
            {
                PromptResult<bool> Result = Prompts.Confirm("Go on", false);
                Assert.That(Result.End, Is.EqualTo(Ends switch
                {
                    Ending.Escape => PromptEnd.Cancelled,
                    Ending.CtrlC => PromptEnd.Interrupted,
                    Ending.EndOfInput or Ending.RestoreFails => PromptEnd.EndOfInput,
                    _ => PromptEnd.Answered
                }));
            }
            if (Ends == Ending.RestoreFails)
            {
                Assert.That(M.Now, Is.True, "a terminal that can't take the mode back: nothing thrown, the question ended");
                return;
            }
            Assert.That(M.Now, Is.EqualTo(Before), "the mode before the question, exactly");
        }

        // a retry keeps the question: Ctrl+C stays a key between its answers (the problem said, the prompt again), and a Ctrl+C at
        // the second prompt's first character cancels it
        [Test]
        public void ARetry_KeepsCtrlCAKey_BetweenItsAnswers_AndAtTheSecondPrompt()
        {
            const string Prompt = "Go on [y/N]: ";
            var Dry = new Mode();
            new InteractivePrompts(new ConsoleTerminal(ConsoleUi.Current, new Keys("x\r").Next, Dry.Get, Dry.Set)).Confirm("Go on", false);
            int First = Out.IndexOf(Prompt), Second = Out.IndexOf(Prompt, 2);
            Assert.That(Second, Is.GreaterThan(First), Out.ToString());
            Fresh();

            var M = new Mode();
            Out.Mode = M.Get;
            var K = new Keys("x\r");
            bool? AtSecond = null;
            Out.Before = I =>
            {
                if (I == Second)
                {
                    AtSecond = M.Now;
                    K.TypeNext('\u0003');
                }
            };

            PromptResult<bool> Result = new InteractivePrompts(new ConsoleTerminal(ConsoleUi.Current, K.Next, M.Get, M.Set)).Confirm("Go on", false);

            Assert.That(Out.ModeAt.Skip(First).Take(Second - First), Is.Not.Empty.And.All.True, "Ctrl+C a key between the answers: the problem said, the prompt again");
            Assert.That(AtSecond, Is.True);
            Assert.That(Result.End, Is.EqualTo(PromptEnd.Interrupted), "the Ctrl+C at the second prompt ended the question as Ctrl+C does");
            Assert.That(M.Now, Is.False);
        }

        // a terminal that can't read Ctrl+C as a key (no console handle, as when the input is not a terminal) is asked as before:
        // the question reads its answer, the mode is never changed, nothing is thrown
        [Test]
        public void ATerminalThatCantReadCtrlCAsAKey_IsAskedAsBefore_AndNothingChanges()
        {
            var M = new Mode { Throwing = () => true };
            var K = new Keys("y\r");

            PromptResult<bool> Result = new InteractivePrompts(new ConsoleTerminal(ConsoleUi.Current, K.Next, M.Get, M.Set)).Confirm("Go on", false);

            Assert.That((Result.End, Result.Value), Is.EqualTo((PromptEnd.Answered, true)));
            Assert.That(M.Now, Is.False, "never a key");
            Assert.That(M.Sets, Is.GreaterThan(0), "it was asked");
        }

        // the question's scope gives the mode back once, even disposed twice
        [Test]
        public void AQuestionsScope_GivesTheModeBackOnce()
        {
            var M = new Mode();
            var Terminal = new ConsoleTerminal(ConsoleUi.Current, () => null, M.Get, M.Set);
            IDisposable Scope = Terminal.Question();
            Assert.That((M.Now, M.Sets), Is.EqualTo((true, 1)));
            Scope.Dispose();
            Scope.Dispose();
            Assert.That((M.Now, M.Sets), Is.EqualTo((false, 2)));
        }
    }
}
