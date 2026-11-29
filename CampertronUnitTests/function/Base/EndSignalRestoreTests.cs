using System.Reflection;
using System.Runtime.InteropServices;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Interactive;
using CampertronLibrary.function.RecDotOrg.monitoring;

namespace CampertronUnitTests.function.Base
{
    // TD-72 (D142): the handler of SIGTERM and SIGHUP that ConsoleUi registers while a person's terminal is read key by key.
    // Its presence alone makes .NET put back the terminal's settings and then end the process by the signal (the process tests
    // on a real pseudo-terminal show that, in ConsoleStartProcessTests); here, without any signal, what the handler itself does:
    // nothing for a canceled signal, the color (and the cursor it hid) put back otherwise, never canceling, safe from several
    // paths at once, after a write in progress and never held by one; and where it is registered. The colors are recorded through
    // ConsoleUi.ApplyColor, as ConsoleUiTests do; no handler is registered in this process (ConsoleUi.Current is never a terminal
    // when InstallEndSignalRestore runs here).
    [NonParallelizable]
    public class EndSignalRestoreTests
    {
        private ConsoleUi.Capabilities OriginalCapabilities = null!;
        private Action<ConsoleColor?> OriginalApplyColor = null!;
        private TextWriter OriginalOut = null!;
        private StringWriter Out = null!;
        private List<string> Colors = null!;
        private readonly object ColorsLock = new object();

        private static ConsoleUi.Capabilities ColorTerminal() =>
            new ConsoleUi.Capabilities { OutputIsTerminal = true, InputIsTerminal = true, ErrorIsTerminal = true, ControlSequences = true, Color = true, Width = 80, WidthReported = true };

        [SetUp]
        public void Setup()
        {
            OriginalCapabilities = ConsoleUi.Current;
            OriginalApplyColor = ConsoleUi.ApplyColor;
            OriginalOut = Console.Out;
            Out = new StringWriter();
            Console.SetOut(TextWriter.Synchronized(Out));
            Colors = new List<string>();
            ConsoleUi.ApplyColor = Color =>
            {
                lock (ColorsLock)
                {
                    Colors.Add(Color?.ToString() ?? "reset");
                }
                Console.Out.Write(Color.HasValue ? "<" + Color + ">" : "</>");
            };
            ConsoleUi.Current = ColorTerminal();
        }

        [TearDown]
        public void TearDown()
        {
            Console.SetOut(OriginalOut);
            Out.Dispose();
            ConsoleUi.Current = OriginalCapabilities;
            ConsoleUi.ApplyColor = OriginalApplyColor;
        }

        private static PosixSignalContext Signal(PosixSignal Which, bool Canceled = false) => new PosixSignalContext(Which) { Cancel = Canceled };

        [TestCase(PosixSignal.SIGTERM)]
        [TestCase(PosixSignal.SIGHUP)]
        public void ASignalThatEndsTheProcess_PutsTheColorBack_AndNeverCancelsIt(PosixSignal Which)
        {
            PosixSignalContext Context = Signal(Which);

            ConsoleUi.OnEndSignal(Context);

            Assert.That(Colors, Is.EqualTo(new[] { "reset" }));
            Assert.That(Context.Cancel, Is.False, "the process still ends by the signal: .NET's own handling goes on");
        }

        [TestCase(PosixSignal.SIGTERM)]
        [TestCase(PosixSignal.SIGHUP)]
        public void ASignalAnotherHandlerCanceled_IsLeftAlone_NothingWritten(PosixSignal Which)
        {
            //the console's refresh and search cancel a signal and end the console in order afterwards (D125, D126)
            PosixSignalContext Context = Signal(Which, Canceled: true);

            ConsoleUi.OnEndSignal(Context);

            Assert.That(Colors, Is.Empty);
            Assert.That(Out.ToString(), Is.Empty);
            Assert.That(Context.Cancel, Is.True, "never undone");
        }

        [Test]
        public void WithoutColor_OrWithoutATerminal_NothingIsWritten()
        {
            ConsoleUi.Current = new ConsoleUi.Capabilities { OutputIsTerminal = true, InputIsTerminal = true, ControlSequences = true, Color = false, Width = 80 };
            ConsoleUi.OnEndSignal(Signal(PosixSignal.SIGTERM));
            ConsoleUi.Current = new ConsoleUi.Capabilities();
            ConsoleUi.OnEndSignal(Signal(PosixSignal.SIGHUP));

            Assert.That(Colors, Is.Empty);
            Assert.That(Out.ToString(), Is.Empty, "redirected output gets no control sequence");
        }

        [Test]
        public void RepeatedAndRacingRequests_AreSafe_AndEndInTheSameState()
        {
            ConsoleUi.OnEndSignal(Signal(PosixSignal.SIGTERM));
            ConsoleUi.OnEndSignal(Signal(PosixSignal.SIGTERM));
            using var Go = new ManualResetEventSlim(false);
            Thread[] Racing = Enumerable.Range(0, 8).Select(i => new Thread(() =>
            {
                Go.Wait();
                ConsoleUi.OnEndSignal(Signal(i % 2 == 0 ? PosixSignal.SIGTERM : PosixSignal.SIGHUP));
            }) { IsBackground = true }).ToArray();
            foreach (Thread T in Racing)
            {
                T.Start();
            }
            Go.Set();
            foreach (Thread T in Racing)
            {
                Assert.That(T.Join(TimeSpan.FromSeconds(30)), Is.True, "each request ends");
            }

            Assert.That(Colors, Has.Count.EqualTo(10).And.All.EqualTo("reset"), "every request puts the same state back, and nothing else");
            Assert.That(Out.ToString(), Is.EqualTo(string.Concat(Enumerable.Repeat("</>", 10))), "the requests' writes never interleave");
        }

        // a thread that holds the console (ConsoleUi.Sync) as a write does, until Release; a background thread, and every test
        // that starts one releases it in a finally, so a failed assertion never leaves it holding the console or the test host
        private static Thread HoldingTheConsole(ManualResetEventSlim Entered, ManualResetEventSlim Release, string? Row)
        {
            var Writer = new Thread(() =>
            {
                lock (ConsoleUi.Sync)
                {
                    if (Row != null)
                    {
                        Console.Out.Write("<Green>" + Row);
                    }
                    Entered.Set();
                    Release.Wait();
                    if (Row != null)
                    {
                        Console.Out.Write("</>");
                    }
                }
            }) { IsBackground = true };
            Writer.Start();
            return Writer;
        }

        [Test]
        public void AWriteInProgress_IsFinishedFirst_ThenTheColorIsPutBack()
        {
            using var Entered = new ManualResetEventSlim(false);
            using var Release = new ManualResetEventSlim(false);
            Thread Writer = HoldingTheConsole(Entered, Release, "row");
            try
            {
                Assert.That(Entered.Wait(TimeSpan.FromSeconds(30)), Is.True);
                var Handler = new Thread(() => ConsoleUi.OnEndSignal(Signal(PosixSignal.SIGTERM))) { IsBackground = true };
                Handler.Start();
                //the handler is waiting for the write (its thread blocked on ConsoleUi.Sync), observed, not slept for
                Assert.That(SpinWait.SpinUntil(() => (Handler.ThreadState & ThreadState.WaitSleepJoin) != 0 || !Handler.IsAlive, TimeSpan.FromSeconds(30)), Is.True);
                Assert.That(Handler.IsAlive, Is.True, "the handler waits while the write holds the console");
                Release.Set();

                Assert.That(Handler.Join(TimeSpan.FromSeconds(30)) && Writer.Join(TimeSpan.FromSeconds(30)), Is.True);
                Assert.That(Out.ToString(), Is.EqualTo("<Green>row</></>"), "the row written whole, then the color put back");
            }
            finally
            {
                Release.Set();
                Writer.Join(TimeSpan.FromSeconds(30));
            }
        }

        [Test]
        public void AWriteThatNeverFinishes_DoesNotHoldTheProcesssEnd_PastItsWait()
        {
            using var Entered = new ManualResetEventSlim(false);
            using var Release = new ManualResetEventSlim(false);
            Thread Writer = HoldingTheConsole(Entered, Release, null);
            try
            {
                Assert.That(Entered.Wait(TimeSpan.FromSeconds(30)), Is.True);
                var Watch = System.Diagnostics.Stopwatch.StartNew();
                var Handler = new Thread(() => ConsoleUi.OnEndSignal(Signal(PosixSignal.SIGHUP))) { IsBackground = true };
                Handler.Start();
                bool Ended = Handler.Join(ConsoleUi.EndSignalWriteWait + TimeSpan.FromSeconds(10));
                Watch.Stop();

                Assert.That(Ended, Is.True, "the handler returns, so .NET's own handling ends the process");
                Assert.That(Watch.Elapsed, Is.GreaterThanOrEqualTo(ConsoleUi.EndSignalWriteWait - TimeSpan.FromMilliseconds(100)), "it waited for the write");
                Assert.That(Colors, Is.Empty, "nothing written past a write that still holds the console");
            }
            finally
            {
                Release.Set();
                Writer.Join(TimeSpan.FromSeconds(30));
            }
        }

        [Test]
        public void WithoutAPersonAtATerminal_NoHandlerIsRegistered()
        {
            Assume.That(ConsoleUi.EndSignalRestoreInstalled, Is.False, "no test of this process registers one");
            foreach (ConsoleUi.Capabilities Caps in new[]
            {
                new ConsoleUi.Capabilities(),
                new ConsoleUi.Capabilities { OutputIsTerminal = true, InputIsTerminal = false, ControlSequences = true },
                new ConsoleUi.Capabilities { OutputIsTerminal = false, InputIsTerminal = true },
            })
            {
                ConsoleUi.Current = Caps;
                ConsoleUi.InstallEndSignalRestore();
                ConsoleUi.HideCursor();
                Assert.That(ConsoleUi.EndSignalRestoreInstalled, Is.False);
            }
        }

        // what registers it: the interactive console's start and the no-argument menu's (through HideCursor, which only the
        // menu calls), never email or ntfy mode's console, which reads no key; and the handler never cancels a signal
        [Test]
        public void ItIsRegisteredWhereKeysAreRead_AndTheHandlerNeverCancels()
        {
            static List<string> Calls(MethodBase M) => YamlDocumentPreservationTests.ReferencedMembers(M).Select(R => (R.DeclaringType?.FullName ?? "?") + "::" + R.Name).ToList();
            const string Install = "CampertronLibrary.function.Base.ConsoleUi::InstallEndSignalRestore";

            Assert.That(Calls(typeof(InteractiveConsole).GetMethod(nameof(InteractiveConsole.RunInTerminal))!), Does.Contain(Install));
            Assert.That(Calls(typeof(ConsoleUi).GetMethod(nameof(ConsoleUi.HideCursor))!), Does.Contain(Install));
            foreach (MethodInfo M in typeof(MonitoringConsole).GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                Assert.That(Calls(M), Does.Not.Contain(Install), M.Name);
            }
            List<string> Handler = Calls(typeof(ConsoleUi).GetMethod(nameof(ConsoleUi.OnEndSignal), BindingFlags.Static | BindingFlags.NonPublic)!);
            Assert.That(Handler, Does.Not.Contain("System.Runtime.InteropServices.PosixSignalContext::set_Cancel"));
            Assert.That(Handler, Does.Contain("System.Threading.Monitor::TryEnter"), "a bounded wait for the console");
            Assert.That(Handler, Does.Not.Contain("System.Threading.Monitor::Enter"), "never an unbounded one");
            Assert.That(Handler, Does.Contain("CampertronLibrary.function.Base.ConsoleUi::RestoreTerminal"));
        }
    }
}
