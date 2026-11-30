using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using CampertronLibrary.function.Interactive;

namespace CampertronGUITests
{
    // What the desktop GUI's Beam tests share (v0.4.0's phase 22b, D151): a clock whose time and timers the test moves (the
    // receiver's 10 minutes, a received package's 15), a port both loopback addresses can bind, and an interactive console's terminal
    // whose script answers a choice by its label, so a real console session beams with the window in this process. Loopback only.
    internal sealed class BeamClock : TimeProvider
    {
        private readonly object Gate = new object();
        private readonly List<Timer_> Timers = new List<Timer_>();
        private DateTimeOffset Now = new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow()
        {
            lock (Gate)
            {
                return Now;
            }
        }

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => GetUtcNow().Ticks;

        // whether a timer is due exactly this long from now (a limit the code armed)
        internal bool HasTimerDueIn(TimeSpan In)
        {
            lock (Gate)
            {
                return Timers.Any(T => T.Due == Now + In);
            }
        }

        public override ITimer CreateTimer(TimerCallback Callback, object? State, TimeSpan DueTime, TimeSpan Period)
        {
            var Timer = new Timer_(this, Callback, State);
            Timer.Change(DueTime, Period);
            return Timer;
        }

        internal void Advance(TimeSpan By)
        {
            List<Timer_> Due;
            lock (Gate)
            {
                Now += By;
                Due = Timers.Where(T => T.Due <= Now).ToList();
                foreach (Timer_ Timer in Due)
                {
                    Timers.Remove(Timer);
                }
            }
            foreach (Timer_ Timer in Due)
            {
                Timer.Fire();
            }
        }

        private sealed class Timer_ : ITimer
        {
            private readonly BeamClock Clock;
            private readonly TimerCallback Callback;
            private readonly object? State;
            internal DateTimeOffset Due;

            internal Timer_(BeamClock Clock, TimerCallback Callback, object? State)
            {
                this.Clock = Clock;
                this.Callback = Callback;
                this.State = State;
            }

            internal void Fire() => Callback(State);

            public bool Change(TimeSpan DueTime, TimeSpan Period)
            {
                lock (Clock.Gate)
                {
                    Clock.Timers.Remove(this);
                    if (DueTime != Timeout.InfiniteTimeSpan)
                    {
                        Due = Clock.Now + DueTime;
                        Clock.Timers.Add(this);
                    }
                }
                return true;
            }

            public void Dispose()
            {
                lock (Clock.Gate)
                {
                    Clock.Timers.Remove(this);
                }
            }

            public ValueTask DisposeAsync()
            {
                Dispose();
                return ValueTask.CompletedTask;
            }
        }
    }

    internal static class BeamPorts
    {
        // a port both loopback addresses can bind now (a starting point only)
        internal static int Free()
        {
            for (int i = 0; i < 50; i++)
            {
                int Port;
                using (var Probe = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp))
                {
                    Probe.Bind(new IPEndPoint(IPAddress.Loopback, 0));
                    Port = ((IPEndPoint)Probe.LocalEndPoint!).Port;
                }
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
                using var S = new Socket(Address.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
                if (Address.AddressFamily == AddressFamily.InterNetworkV6)
                {
                    S.DualMode = false;
                }
                S.Bind(new IPEndPoint(Address, Port));
                return true;
            }
            catch (SocketException)
            {
                return false;
            }
        }

        internal static readonly Regex Code = new Regex(@"^[A-Z2-9]{4}-[A-Z2-9]{4}-[A-Z2-9]{4}$", RegexOptions.CultureInvariant);
        internal static readonly Regex CodeLine = new Regex(@"^\s+([A-Z2-9]{4}-[A-Z2-9]{4}-[A-Z2-9]{4})$", RegexOptions.CultureInvariant);
    }

    // a choice by its label; a key while an operation runs, read when When holds; an action run when the script reaches it
    internal sealed record ConsolePick(string Label);
    internal sealed record ConsoleKey_(TerminalInputKind Key, Func<bool>? When = null);

    // The interactive console's terminal for these tests (as the unit tests' MenuTerminal): every line written is kept, a script of
    // answers, choices by label, keys and actions, read on the console's own thread. Thread-safe for the test's reads of Written.
    internal sealed class ConsoleScript : InteractiveTerminal
    {
        private readonly Queue<object> Script;
        private readonly object Gate = new object();
        private readonly List<(string Kind, string Text)> Lines = new();
        private bool KeysAsTyped;

        internal ConsoleScript(params object[] Script)
        {
            this.Script = new Queue<object>(Script);
        }

        internal List<string> Texts
        {
            get
            {
                lock (Gate)
                {
                    return Lines.Select(L => L.Text).ToList();
                }
            }
        }
        internal string AllText => string.Join("\n", Texts);
        internal int SecretReads;

        private void Add(string Kind, string Text)
        {
            lock (Gate)
            {
                Lines.Add((Kind, Text));
            }
        }

        public override int Width => int.MaxValue;
        public override bool CanHideInput => true;
        public override void WriteLine(string Text) => Add("out", Text);
        public override void WriteHeading(string Text) => Add("heading", Text);
        public override void WriteWarning(string Text) => Add("warning", Text);
        public override void WriteError(string Text) => Add("error", Text);
        public override void WritePrompt(string Text) => Add("prompt", Text);
        public override void WriteStopped() => Add("stopped", "Stopped.");
        public override TerminalInput ReadContinue() => TerminalInput.Line(string.Empty);

        private static readonly Regex Numbered = new Regex(@"^  (\d+)\. (.*)$", RegexOptions.CultureInvariant);

        private List<string> LastChoices()
        {
            lock (Gate)
            {
                int Heading = Lines.FindLastIndex(W => W.Kind == "heading");
                return Lines.Skip(Heading + 1).Where(W => W.Kind == "out").Select(W => Numbered.Match(W.Text)).Where(M => M.Success).Select(M => M.Groups[2].Value).ToList();
            }
        }

        private object Next()
        {
            while (Script.Count > 0)
            {
                object Item = Script.Dequeue();
                if (Item is Action Do)
                {
                    Do();
                    continue;
                }
                if (Item is Func<TerminalInput> Make)
                {
                    return Make();
                }
                return Item;
            }
            return TerminalInput.EndOfInput;
        }

        public override TerminalInput ReadLine()
        {
            object Item = Next();
            if (Item is ConsolePick Pick)
            {
                List<string> Offered = LastChoices();
                int At = Offered.IndexOf(Pick.Label);
                if (At < 0)
                {
                    throw new InvalidOperationException("no choice " + Pick.Label + "; offered: " + string.Join(" | ", Offered));
                }
                return TerminalInput.Line((At + 1).ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            if (Item is ConsoleKey_ Key)
            {
                throw new InvalidOperationException("a key (" + Key.Key + ") was scripted, but the console asked a question");
            }
            return (TerminalInput)Item;
        }

        public override TerminalInput ReadSecret()
        {
            Interlocked.Increment(ref SecretReads);
            return (TerminalInput)Next();
        }

        public override IDisposable ReadKeysAsTheyAreTyped()
        {
            KeysAsTyped = true;
            return new Undo(() => KeysAsTyped = false);
        }

        public override TerminalInputKind? NextKeyTyped()
        {
            while (Script.Count > 0 && Script.Peek() is Action Do)
            {
                Script.Dequeue();
                Do();
            }
            if (Script.Count > 0 && Script.Peek() is ConsoleKey_ Key && (Key.When?.Invoke() ?? true))
            {
                Script.Dequeue();
                return Key.Key;
            }
            return null;
        }

        internal bool ReadsKeys => KeysAsTyped;

        // the code the console's receiver showed, from its own lines
        internal string? ShownCode() => Texts.Select(T => BeamPorts.CodeLine.Match(T)).LastOrDefault(M => M.Success)?.Groups[1].Value;

        private sealed class Undo : IDisposable
        {
            private readonly Action Do;
            internal Undo(Action Do) => this.Do = Do;
            public void Dispose() => Do();
        }
    }
}
