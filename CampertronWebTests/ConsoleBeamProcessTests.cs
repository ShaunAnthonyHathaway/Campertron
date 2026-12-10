using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;

namespace CampertronWebTests
{
    // The interactive console's Beam as real processes on pseudo-terminals (v0.4.0's phase 22, D150; business-rules §43; groups
    // BM-I, BM-L, BM-S): CampertronConsole --interactive, each with its own data, home and working folders, on loopback only. One
    // console receives and another sends to it, typing the code the first one shows; the keys, the input's end, SIGTERM and SIGHUP
    // and a terminal that goes away stop a listening receiver, leave no process and no listener, and leave the terminal as it was;
    // a forty-column xterm without color reaches Beam by the arrows and breaks no line. The pairing code is read from the
    // receiver's own terminal and searched for in the sender's (where it is typed without echo).
    [Platform("Linux")]
    [NonParallelizable]
    public class ConsoleBeamProcessTests
    {
        internal const string Choose = "Choose a number from 1 to 11: ";
        internal const string PressEnter = "Press Enter to continue.";
        internal const string StopHow = "Press Esc or Ctrl+C to stop the receiver.";
        internal static readonly Regex CodeLine = new Regex(@"\n {4}([A-Z2-9]{4}-[A-Z2-9]{4}-[A-Z2-9]{4})\r?\n", RegexOptions.CultureInvariant);

        internal static ConsoleProcess OnTerminal()
        {
            if (!ConsoleProcess.CanUseTerminal)
            {
                Assert.Ignore("no util-linux script(1) on this computer: the console is not run on a pseudo-terminal here");
            }
            return new ConsoleProcess();
        }

        // a port both loopback addresses can bind now (only a starting point: another program may take it)
        internal static int FreePort()
        {
            for (int i = 0; i < 50; i++)
            {
                using var Probe = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                Probe.Bind(new IPEndPoint(IPAddress.Loopback, 0));
                int Port = ((IPEndPoint)Probe.LocalEndPoint!).Port;
                Probe.Dispose();
                if (Port >= 1024 && CanBind(IPAddress.Loopback, Port) && CanBind(IPAddress.IPv6Loopback, Port))
                {
                    return Port;
                }
            }
            Assert.Inconclusive("no port both loopback addresses could bind");
            return 0;
        }

        internal static bool CanBind(IPAddress Address, int Port)
        {
            try
            {
                using var Socket_ = new Socket(Address.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
                if (Address.AddressFamily == AddressFamily.InterNetworkV6)
                {
                    Socket_.DualMode = false;
                }
                Socket_.Bind(new IPEndPoint(Address, Port));
                return true;
            }
            catch (SocketException)
            {
                return false;
            }
        }

        // the settings folder of a computer: a receiver's or a sender's
        internal static void Settings(ConsoleProcess Console, bool Sender)
        {
            Directory.CreateDirectory(Console.Settings);
            File.WriteAllText(Path.Join(Console.Settings, "General.yaml"), Sender
                ? "# the sender\noutputTo: Console\nrefreshRidbDataDayInterval: 30\nautoRefresh: false\n"
                : "# the receiver\noutputTo: Console\nrefreshRidbDataDayInterval: 14\nautoRefresh: true\n");
            if (Sender)
            {
                File.WriteAllText(Path.Join(Console.Settings, "Trip.yaml"), "# a trip\ndisplayName: Trip\nautoRun: false\ncampgroundID: '232447'\n");
            }
        }

        // waits for Text (Times times), answering "Press Enter to continue." meanwhile, then types Keys
        internal static void Answer(ConsoleProcess Console, ref int Pages, string Text, string Keys, int Times = 1)
        {
            var Watch = System.Diagnostics.Stopwatch.StartNew();
            while (ConsoleProcess.Occurrences(Console.Out, Text) < Times)
            {
                int Shown = ConsoleProcess.Occurrences(Console.Out, PressEnter);
                if (Shown > Pages)
                {
                    Pages = Shown;
                    Console.Type("\r");
                }
                if (Console.Process.HasExited || Watch.Elapsed > TimeSpan.FromSeconds(60))
                {
                    Assert.Fail("not shown (" + Times + "): " + Text + " | " + Console.Out);
                }
                Thread.Sleep(25);
            }
            Console.Type(Keys);
        }

        // the output with each wrapped line joined to the line before it (a wrapped part starts with two spaces)
        internal static string Joined(string Out) => Out.Replace("\r\n", "\n").Replace("\n  ", " ");

        // whether the output holds Sentence whole, its wrapped lines joined, in its exact words and order
        internal static bool HoldsWhole(string Out, string Sentence) => Joined(Out).Contains(Sentence, StringComparison.Ordinal);

        // CI #468: a console writes a long sentence as wrapped lines, each a write of its own, so its reader can hold the first line
        // a moment before the last; a wait for the first line alone followed at once by an assertion of the whole sentence failed
        // whenever the last line came after it. The wait is for the whole sentence: Output is looked at, and while the sentence is
        // not in it whole Pause says whether to look again (a real one waits 25 ms, false once the process ended or the time is
        // over, as ConsoleProcess.WaitFor); once Pause says no, one last look decides. The tests give it a scripted output and
        // pauses (ConsoleWrappedSentenceTests), so no clock or scheduling decides them
        internal static bool WaitForWhole(Func<string> Output, string Sentence, Func<bool> Pause)
        {
            while (!HoldsWhole(Output(), Sentence))
            {
                if (!Pause())
                {
                    return HoldsWhole(Output(), Sentence);
                }
            }
            return true;
        }

        // waits up to Seconds for Sentence whole in Console's output; on failure says the sentence, how long it looked, the bound,
        // the process's state and the output it had
        internal static void AssertShownWhole(ConsoleProcess Console, string Sentence, int Seconds = 30)
        {
            var Watch = System.Diagnostics.Stopwatch.StartNew();
            bool Ended = false;
            bool Pause()
            {
                if (Console.Process.HasExited)
                {
                    Console.Process.WaitForExit();
                    Ended = true;
                    return false;
                }
                if (Watch.Elapsed >= TimeSpan.FromSeconds(Seconds))
                {
                    return false;
                }
                Thread.Sleep(25);
                return true;
            }
            bool Shown = WaitForWhole(() => Console.Out, Sentence, Pause);
            Assert.That(Shown, Is.True, "the whole sentence, its wrapped lines joined: \"" + Sentence + "\"; looked for "
                + Watch.Elapsed.TotalSeconds.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " s of at most " + Seconds
                + " s, until " + (Ended ? "the process ended" : "the time was over") + "; the process: " + Console.State() + "; its output: " + Console.Out);
        }

        // waits for a choice by its label, then types its number
        internal static void AnswerChoice(ConsoleProcess Console, ref int Pages, string Label)
        {
            Answer(Console, ref Pages, Label + "\r\n", string.Empty);
            Console.Type(Number(Console, Label) + "\r");
        }

        // the number of a choice by its label, as the console numbered it last
        internal static string Number(ConsoleProcess Console, string Label)
        {
            MatchCollection Found = Regex.Matches(Console.Out.Replace("\r\n", "\n"), @"\n  (\d+)\. " + Regex.Escape(Label) + "\n");
            Assert.That(Found, Is.Not.Empty, "no choice " + Label + ": " + Console.Out);
            return Found[^1].Groups[1].Value;
        }

        // a receiver of this computer only on Port, started by numbers; returns once its code is shown
        internal static string StartReceiver(ConsoleProcess Receiver, int Port, ref int Pages)
        {
            Answer(Receiver, ref Pages, Choose, "9\r");
            Answer(Receiver, ref Pages, "  4. Receive settings by Beam", "4\r");
            Answer(Receiver, ref Pages, "  1. This computer only", "1\r");
            Answer(Receiver, ref Pages, "Port (Enter keeps 8791): ", Port + "\r");
            Answer(Receiver, ref Pages, "Start the receiver now? [y/N]: ", "y\r");
            Assert.That(Receiver.WaitFor(StopHow), Is.True, Receiver.Out);
            Match Code = CodeLine.Match(Receiver.Out.Replace("\r\n", "\n"));
            Assert.That(Code.Success, Is.True, "the code on a line of its own: " + Receiver.Out);
            return Code.Groups[1].Value;
        }

        [Test]
        public void TwoConsoles_OneReceives_TheOtherSendsWithTheCodeItShows_AndOnlyTheReceiversYesApplies()
        {
            using ConsoleProcess Receiver = OnTerminal();
            using ConsoleProcess Sender = new ConsoleProcess();
            Settings(Receiver, false);
            Settings(Sender, true);
            int Port = FreePort();
            int ReceiverPages = 0, SenderPages = 0;

            Receiver.StartOnTerminal(new[] { "--interactive" });
            string Code = StartReceiver(Receiver, Port, ref ReceiverPages);

            Sender.StartOnTerminal(new[] { "--interactive" });
            Answer(Sender, ref SenderPages, Choose, "9\r");
            Answer(Sender, ref SenderPages, "  3. Send settings by Beam", "3\r");
            AnswerChoice(Sender, ref SenderPages, "Continue with these choices");
            // where the receiving Campertron is (D189): This computer, a separate Campertron program receiving with This computer
            // only; no address is asked, the send goes to 127.0.0.1
            AnswerChoice(Sender, ref SenderPages, "This computer");
            Assert.That(Sender.Out, Does.Not.Contain("Address shown by the receiving Campertron"), "This computer asks for no address");
            Answer(Sender, ref SenderPages, "Port shown by the receiving Campertron (Enter keeps 8791): ", Port + "\r");
            Answer(Sender, ref SenderPages, "The pairing code the receiver shows (not shown as you type): ", Code.ToLowerInvariant() + "\r");
            Answer(Sender, ref SenderPages, "Send these settings now? [y/N]: ", "y\r");
            AssertShownWhole(Sender, "Destination: This computer. The receiving Campertron's address 127.0.0.1, port " + Port + ".");
            AssertShownWhole(Sender, CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.SendRoles);
            // the delivery's sentence, waited for whole (two wrapped lines, each a write of its own; CI #468)
            AssertShownWhole(Sender, "Info: The receiver has the settings. They are applied only if the person at the receiver confirms them there.");
            Answer(Sender, ref SenderPages, "  5. Back to the main menu", "5\r", 2);
            Answer(Sender, ref SenderPages, Choose, "11\r", 2);
            Assert.That(Sender.Exit(60), Is.Zero, Sender.Out);

            // the receiver: what arrived, on a new screen, then its own preview and yes
            Answer(Receiver, ref ReceiverPages, "Settings received by Beam", string.Empty);
            AnswerChoice(Receiver, ref ReceiverPages, "Show what the import would change");
            Answer(Receiver, ref ReceiverPages, "  1. Apply the import", "1\r");
            Answer(Receiver, ref ReceiverPages, "Apply this import to the settings folder now? [y/N]: ", "y\r");
            Answer(Receiver, ref ReceiverPages, "  5. Back to the main menu", "5\r", 2);
            Answer(Receiver, ref ReceiverPages, Choose, "11\r", 2);
            Assert.That(Receiver.Exit(60), Is.Zero, Receiver.Out);

            Assert.That(File.ReadAllText(Path.Join(Receiver.Settings, "Trip.yaml")), Is.EqualTo("# a trip\ndisplayName: Trip\nautoRun: false\ncampgroundID: '232447'\n"));
            string In = Joined(Receiver.Out);
            Assert.That(In, Does.Contain("Info: The import was applied."));
            Assert.That(In, Does.Contain("These settings came by Beam from another Campertron."));
            Assert.That(ConsoleProcess.Occurrences(In, Code), Is.EqualTo(1), "the code shown once, at the receiver");
            string Out = Sender.Out;
            Assert.That(Out.Contains(Code, StringComparison.Ordinal) || Out.Contains(Code.ToLowerInvariant(), StringComparison.Ordinal), Is.False, "the code typed is never echoed");
            Assert.That(Out, Does.Not.Contain("The import was applied").And.Not.Contain(Receiver.Settings), "the sender learns nothing of the receiver's import");
            Assert.That(Receiver.ConsolePid() ?? Sender.ConsolePid(), Is.Null, "no console left");
            Assert.That(CanBind(IPAddress.Loopback, Port) && CanBind(IPAddress.IPv6Loopback, Port), Is.True, "no listener left");
        }

        // SIGTERM and SIGHUP while the receiver listens: its own handler stops it first (the port closed, the code gone), and the
        // console then ends in order, with 0, leaving the terminal exactly as it found it
        [TestCase("SIGTERM")]
        [TestCase("SIGHUP")]
        public void ASignal_WhileTheReceiverListens_StopsItFirst_EndsTheConsoleInOrder_AndLeavesTheTerminalAsItWas(string SignalName)
        {
            using ConsoleProcess Receiver = OnTerminal();
            Settings(Receiver, false);
            List<string> Before = ConsoleProcess.Snapshot(Receiver.Settings);
            int Port = FreePort();
            int Pages = 0;
            Receiver.StartOnTerminalThenSettings(new[] { "--interactive" }, 100, 40, ("TERM", "xterm-256color"), ("NO_COLOR", "1"));
            StartReceiver(Receiver, Port, ref Pages);
            Assert.That(CanBind(IPAddress.Loopback, Port), Is.False, "it listens");

            Receiver.Signal(SignalName.Substring(3));
            Assert.That(Receiver.WaitFor("CONSOLE-EXIT="), Is.True, "the console ended: " + Receiver.Out);
            Assert.That(Receiver.WaitFor("icanon", 2), Is.True, Receiver.Out);
            Receiver.Exit();

            string Out = Receiver.Out.Replace("\r\n", "\n");
            Assert.That(Joined(Out), Does.Contain("Campertron was asked to stop: the receiver is stopped first."));
            Assert.That(Out, Does.Contain("Info: Stopped. Nothing was changed."));
            Assert.That(Regex.Match(Out, @"\nCONSOLE-EXIT=(\d+)").Groups[1].Value, Is.EqualTo("0"), "ended in order");
            string SettingsBefore = Out.Substring(0, Out.IndexOf(ConsoleProcess.SettingsBeforeEnd, StringComparison.Ordinal));
            string SettingsAfter = Out.Substring(Out.LastIndexOf("CONSOLE-EXIT=", StringComparison.Ordinal));
            SettingsAfter = SettingsAfter.Substring(SettingsAfter.IndexOf('\n') + 1);
            Assert.That(SettingsAfter.Trim(), Is.EqualTo(SettingsBefore.Trim()), "the terminal left exactly as the console found it");
            Assert.That(Receiver.ConsolePid(), Is.Null, "no console left");
            Assert.That(CanBind(IPAddress.Loopback, Port) && CanBind(IPAddress.IPv6Loopback, Port), Is.True, "no listener left");
            Assert.That(ConsoleProcess.Snapshot(Receiver.Settings), Is.EqualTo(Before), "nothing written");
        }

        // PT3's F-01 on a real terminal: SIGTERM and SIGHUP sent by the output's reader itself the moment the receiver's screen
        // begins (its heading) and the moment its line "Press Esc or Ctrl+C to stop the receiver." is read: the receiver's own
        // handler already holds and stops it first, and the console ends in order with 0 (before the correction a signal there ended
        // the process by itself, 143 or 129, the receiver's stop never said), the terminal exactly as it was, no listener left
        [TestCase("SIGTERM", "Receiving")]
        [TestCase("SIGHUP", "Receiving")]
        [TestCase("SIGTERM", StopHow)]
        [TestCase("SIGHUP", StopHow)]
        public void ASignal_TheMomentTheReceiversScreenIsRead_StopsItFirst_AndEndsTheConsoleInOrder(string SignalName, string Shown)
        {
            using ConsoleProcess Receiver = OnTerminal();
            Settings(Receiver, false);
            List<string> Before = ConsoleProcess.Snapshot(Receiver.Settings);
            int Port = FreePort();
            int Pages = 0;
            Receiver.StartOnTerminalThenSettings(new[] { "--interactive" }, 100, 40, ("TERM", "xterm-256color"), ("NO_COLOR", "1"));
            Answer(Receiver, ref Pages, Choose, "9\r");
            Answer(Receiver, ref Pages, "  4. Receive settings by Beam", "4\r");
            Answer(Receiver, ref Pages, "  1. This computer only", "1\r");
            Answer(Receiver, ref Pages, "Port (Enter keeps 8791): ", Port + "\r");
            Answer(Receiver, ref Pages, "Start the receiver now? [y/N]: ", string.Empty);
            Task<bool> Sent = Receiver.SignalWhenShown(Shown, SignalName.Substring(3));
            Receiver.Type("y\r");
            Assert.That(Sent.Wait(TimeSpan.FromSeconds(30)) && Sent.Result, Is.True, "the signal was sent at the moment: " + Receiver.Out);
            Assert.That(Receiver.WaitFor("CONSOLE-EXIT="), Is.True, "the console ended: " + Receiver.Out);
            Assert.That(Receiver.WaitFor("icanon", 2), Is.True, Receiver.Out);
            Receiver.Exit();

            string Out = Receiver.Out.Replace("\r\n", "\n");
            Assert.That(Regex.Match(Out, @"\nCONSOLE-EXIT=(\d+)").Groups[1].Value, Is.EqualTo("0"), "ended in order, not by the signal: " + Out);
            Assert.That(Joined(Out), Does.Contain("Campertron was asked to stop: the receiver is stopped first."));
            Assert.That(Out, Does.Contain("Info: Stopped. Nothing was changed."));
            string SettingsBefore = Out.Substring(0, Out.IndexOf(ConsoleProcess.SettingsBeforeEnd, StringComparison.Ordinal));
            string SettingsAfter = Out.Substring(Out.LastIndexOf("CONSOLE-EXIT=", StringComparison.Ordinal));
            SettingsAfter = SettingsAfter.Substring(SettingsAfter.IndexOf('\n') + 1);
            Assert.That(SettingsAfter.Trim(), Is.EqualTo(SettingsBefore.Trim()), "the terminal left exactly as the console found it");
            Assert.That(Receiver.ConsolePid(), Is.Null, "no console left");
            Assert.That(CanBind(IPAddress.Loopback, Port) && CanBind(IPAddress.IPv6Loopback, Port), Is.True, "no listener left");
            Assert.That(ConsoleProcess.Snapshot(Receiver.Settings), Is.EqualTo(Before), "nothing written");
        }

        [Test]
        public void TheInputsEnd_WhileTheReceiverListens_StopsIt_AndEndsTheConsoleWith0()
        {
            using ConsoleProcess Receiver = OnTerminal();
            Settings(Receiver, false);
            int Port = FreePort();
            int Pages = 0;
            Receiver.StartOnTerminal(new[] { "--interactive" });
            StartReceiver(Receiver, Port, ref Pages);
            Receiver.Type("\u0004");
            Assert.That(Receiver.Exit(60), Is.Zero, Receiver.Out);
            string Out = Joined(Receiver.Out);
            Assert.That(Out, Does.Contain("The input ended: the receiver is stopped and the console ends."));
            Assert.That(Out, Does.Contain("Info: Stopped. Nothing was changed."));
            Assert.That(Receiver.ConsolePid(), Is.Null);
            Assert.That(CanBind(IPAddress.Loopback, Port), Is.True, "no listener left");
        }

        [Test]
        public void ATerminalThatGoesAway_WhileTheReceiverListens_LeavesNoProcessAndNoListener()
        {
            using ConsoleProcess Receiver = OnTerminal();
            Settings(Receiver, false);
            int Port = FreePort();
            int Pages = 0;
            Receiver.StartOnTerminal(new[] { "--interactive" });
            StartReceiver(Receiver, Port, ref Pages);
            int? Pid = Receiver.ConsolePid();
            Assert.That(Pid, Is.Not.Null);
            Receiver.KillTerminal();
            Assert.That(SpinWait.SpinUntil(() => !Directory.Exists("/proc/" + Pid), TimeSpan.FromSeconds(30)), Is.True, "the console ended when its terminal went away");
            Assert.That(CanBind(IPAddress.Loopback, Port) && CanBind(IPAddress.IPv6Loopback, Port), Is.True, "no listener left");
        }

        // a forty-column xterm without color: the arrows reach Receive settings by Beam as its number would, Esc stops the
        // receiver, and no line is wider than the terminal (the code's own line is 18 columns)
        [Test]
        public void OnAFortyColumnXterm_WithoutColor_TheArrowsReachBeam_EscStopsTheReceiver_AndNoLineBreaks()
        {
            const string Down = "\u001b[B";
            using ConsoleProcess Receiver = OnTerminal();
            Settings(Receiver, false);
            int Port = FreePort();
            int Pages = 0;
            Receiver.StartOnTerminal(new[] { "--interactive" }, 40, ("TERM", "xterm-256color"), ("NO_COLOR", "1"));
            Assert.That(Receiver.WaitFor(Choose), Is.True, Receiver.Out);
            Receiver.Type("x\u007f");
            //since D166 each menu starts on its first choice: eight presses of Down reach the ninth, three the fourth
            Receiver.Type(string.Concat(Enumerable.Repeat(Down, 8)));
            Assert.That(Receiver.WaitFor("\r> 9. Export and Import"), Is.True, Receiver.Out);
            Receiver.Type("\r");
            Assert.That(Receiver.WaitFor("Choose a number from 1 to 5: "), Is.True, Receiver.Out);
            Receiver.Type("x\u007f");
            Receiver.Type(string.Concat(Enumerable.Repeat(Down, 3)));
            Assert.That(Receiver.WaitFor("\r> 4. Receive settings by Beam"), Is.True, Receiver.Out);
            Receiver.Type("\r");
            Answer(Receiver, ref Pages, "Choose a number from 1 to 3: ", "1\r");
            Answer(Receiver, ref Pages, "(Enter keeps 8791): ", Port + "\r");
            Answer(Receiver, ref Pages, "[y/N]: ", "y\r");
            Assert.That(Receiver.WaitFor("Press Esc or Ctrl+C to stop the"), Is.True, Receiver.Out);
            Receiver.Type("\u001b");
            Assert.That(Receiver.WaitFor("Info: Stopped. Nothing was changed."), Is.True, Receiver.Out);
            Answer(Receiver, ref Pages, "Choose a number from 1 to 5: ", "5\r", 2);
            Answer(Receiver, ref Pages, Choose, "11\r", 2);
            Assert.That(Receiver.Exit(60), Is.Zero, Receiver.Out);

            string Shown = Regex.Replace(Receiver.Out.Replace("\r\n", "\n").Replace("\u001b[?1h\u001b=", "").Replace("\u001b[?1l\u001b>", "").Replace("\u001b[H\u001b[2J", ""),
                "\u001b\\[\\d+A\r(?:\u001b\\[[0-9;]*m)*[^\u001b]*(?:\u001b\\[[0-9;]*m)*\u001b\\[\\d+B\u001b\\[\\d+G", "").Replace("x\b \b", "");
            Assert.That(Shown.Contains('\u001b'), Is.False, "no color and no other control sequence");
            Assert.That(Shown.Split('\n').Where(L => L.Length > 40), Is.Empty, "no line wider than the terminal");
            Assert.That(CodeLine.IsMatch(Shown), Is.True, "the code on a line of its own");
            Assert.That(CanBind(IPAddress.Loopback, Port), Is.True, "no listener left");
        }
    }
}
