using System.Diagnostics;
using System.Text;

namespace CampertronWebTests
{
    // CampertronConsole as a process for the console's start tests (ConsoleStartProcessTests): the program this project
    // builds (dotnet CampertronConsole.dll), with a data folder, a home folder and a working directory of its own in the
    // temporary folder, so it never sees the user's settings. Either with every stream redirected (a script, a pipe, a
    // container without a terminal) or on a pseudo-terminal that util-linux's script(1) gives it, whose keys the test types
    // after the output it waits for. Nothing here reaches the network.
    internal sealed class ConsoleProcess : IDisposable
    {
        internal string Root { get; } = WebTestHost.NewFolder();
        internal string Data => Path.Join(Root, "data");
        internal string Home => Path.Join(Root, "home");
        internal string Work => Path.Join(Root, "work");
        internal string Settings => Path.Join(Data, "CampertronConfig");
        internal string Cache => Path.Join(Data, "CampertronCache");
        internal Process Process { get; private set; } = null!;
        private readonly StringBuilder Output = new();
        private readonly StringBuilder Errors = new();
        private Task? Reading;
        private Task? ReadingErrors;
        // since PT3's F-01: told by the output's reader after each read, on its thread (SignalWhenShown)
        private volatile Action? AfterRead;

        internal ConsoleProcess()
        {
            Directory.CreateDirectory(Data);
            Directory.CreateDirectory(Home);
            Directory.CreateDirectory(Work);
        }

        internal string Out
        {
            get
            {
                lock (Output)
                {
                    return Output.ToString();
                }
            }
        }

        internal string Err
        {
            get
            {
                lock (Errors)
                {
                    return Errors.ToString();
                }
            }
        }

        internal static string Dll => Path.Join(AppContext.BaseDirectory, "CampertronConsole.dll");

        // whether this computer can give the console a pseudo-terminal (util-linux's script, on Linux)
        internal static bool CanUseTerminal => OperatingSystem.IsLinux() && File.Exists("/usr/bin/script");

        private ProcessStartInfo Info(string FileName, IEnumerable<string> Arguments, params (string Name, string? Value)[] Environment_)
        {
            var Start = new ProcessStartInfo(FileName)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                RedirectStandardInput = true,
                UseShellExecute = false,
                WorkingDirectory = Work
            };
            foreach (string Argument in Arguments)
            {
                Start.ArgumentList.Add(Argument);
            }
            Start.Environment["XDG_DATA_HOME"] = Data;
            Start.Environment["HOME"] = Home;
            Start.Environment.Remove("DOTNET_RUNNING_IN_CONTAINER");
            Start.Environment.Remove("DOTNET_RUNNING_IN_CONTAINERS");
            Start.Environment.Remove("NO_COLOR");
            // since TD-75: a request of its own beyond loopback goes to the suite's sink, is recorded and refused (NoLiveNetwork)
            foreach ((string Name, string Value) in NoLiveNetwork.ChildEnvironment())
            {
                Start.Environment[Name] = Value;
            }
            foreach ((string Name, string? Value) in Environment_)
            {
                if (Value == null)
                {
                    Start.Environment.Remove(Name);
                }
                else
                {
                    Start.Environment[Name] = Value;
                }
            }
            return Start;
        }

        // the console with standard input, output and error redirected (standard input stays empty until Type writes to it)
        internal ConsoleProcess Start(string[] Arguments, params (string Name, string? Value)[] Environment_)
        {
            return Begin(Info("dotnet", new[] { Dll }.Concat(Arguments), Environment_));
        }

        // the console on a pseudo-terminal: script(1) runs it with the terminal as its standard input, output and error,
        // echoes nothing of what the test types itself (--echo never) and ends with the console's exit code (-e). Its output
        // is the terminal's, standard error included; TERM is dumb unless the test names another, so the terminal knows
        // no control sequence
        internal ConsoleProcess StartOnTerminal(string[] Arguments, params (string Name, string? Value)[] Environment_) => StartOnTerminal(Arguments, null, Environment_);

        // the same on a terminal of Columns columns (since v0.4.0's phase 17: stty sets the pseudo-terminal's size before the console starts)
        internal ConsoleProcess StartOnTerminal(string[] Arguments, int? Columns, params (string Name, string? Value)[] Environment_)
        {
            string Command = (Columns is int Width ? "stty cols " + Width + " rows 40; " : string.Empty) + "exec dotnet " + Quote(Dll) + string.Concat(Arguments.Select(A => " " + Quote(A)));
            var Environment = new List<(string, string?)> { ("SHELL", "/bin/sh"), ("TERM", "dumb") };
            Environment.AddRange(Environment_);
            return Begin(Info("/usr/bin/script", new[] { "-q", "-e", "-E", "never", "-c", Command, "/dev/null" }, Environment.ToArray()));
        }

        // since v0.4.0's phase 19a: the console on a terminal of Columns and Rows that starts with its own echo on, as a person's
        // terminal does (script's "-E auto" with standard input a pipe; "-E never", StartOnTerminal's, starts it with echo off), and
        // NOT the shell's last command: the shell first writes the terminal's settings (stty -a, then "SETTINGS-BEFORE-END") and,
        // after the console ended, its exit code ("CONSOLE-EXIT=") and the settings again, so a test compares what the console
        // left with what it found
        internal ConsoleProcess StartOnTerminalThenSettings(string[] Arguments, int Columns, int Rows, params (string Name, string? Value)[] Environment_)
        {
            string Command = "stty cols " + Columns + " rows " + Rows + "; stty -a; echo " + SettingsBeforeEnd + "; dotnet " + Quote(Dll) + string.Concat(Arguments.Select(A => " " + Quote(A)))
                + "; rc=$?; echo; echo CONSOLE-EXIT=$rc; stty -a";
            var Environment = new List<(string, string?)> { ("SHELL", "/bin/sh"), ("TERM", "dumb") };
            Environment.AddRange(Environment_);
            return Begin(Info("/usr/bin/script", new[] { "-q", "-e", "-E", "auto", "-c", Command, "/dev/null" }, Environment.ToArray()));
        }

        internal const string SettingsBeforeEnd = "SETTINGS-BEFORE-END";

        // since D166: the console on a pseudo-terminal of 100 columns with one of its standard streams redirected by the shell
        // (Redirect, for example "< /dev/null" or "> file"): a person at a terminal whose console's input or output is a file
        internal ConsoleProcess StartOnTerminalRedirected(string[] Arguments, string Redirect, params (string Name, string? Value)[] Environment_)
        {
            string Command = "stty cols 100 rows 40; exec dotnet " + Quote(Dll) + string.Concat(Arguments.Select(A => " " + Quote(A))) + " " + Redirect;
            var Environment = new List<(string, string?)> { ("SHELL", "/bin/sh"), ("TERM", "dumb") };
            Environment.AddRange(Environment_);
            return Begin(Info("/usr/bin/script", new[] { "-q", "-e", "-E", "never", "-c", Command, "/dev/null" }, Environment.ToArray()));
        }

        // since TD-72 (D142): the console's own terminal (its standard input's pseudo-terminal, from /proc), or null once it ended
        internal string? ConsoleTerminalDevice()
        {
            int? Pid = ConsolePid();
            if (Pid == null)
            {
                return null;
            }
            try
            {
                return new FileInfo("/proc/" + Pid + "/fd/0").LinkTarget;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return null;
            }
        }

        // that terminal's settings now (stty -a of it, read from outside: nothing is typed into it), or null
        internal string? TerminalSettingsNow()
        {
            string? Device = ConsoleTerminalDevice();
            if (Device == null || !Device.StartsWith("/dev/pts/", StringComparison.Ordinal))
            {
                return null;
            }
            var Info = new ProcessStartInfo("stty") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            foreach (string Argument in new[] { "-F", Device, "-a" })
            {
                Info.ArgumentList.Add(Argument);
            }
            using Process? Stty = Process.Start(Info);
            if (Stty == null)
            {
                return null;
            }
            string Settings = Stty.StandardOutput.ReadToEnd();
            Stty.WaitForExit();
            return Stty.ExitCode == 0 ? Settings : null;
        }

        // waits, bounded, until the console is reading a key: .NET has its terminal out of canonical mode only while it reads one
        // (between two keys, and before the first, the terminal has its own settings), so a signal sent then meets the read's mode
        internal bool WaitUntilReadingAKey(int Seconds = 30)
        {
            var Watch = Stopwatch.StartNew();
            while (Watch.Elapsed < TimeSpan.FromSeconds(Seconds))
            {
                string? Settings = TerminalSettingsNow();
                if (Settings != null && System.Text.RegularExpressions.Regex.IsMatch(Settings, @"(^|\s)-icanon(\s|$)"))
                {
                    return true;
                }
                Thread.Sleep(10);
            }
            return false;
        }

        // a signal to the console's own process (not to script or the shell)
        internal void Signal(string Name)
        {
            int? Pid = ConsolePid();
            Assert.That(Pid, Is.Not.Null, "the console runs");
            using var Kill = Process.Start("kill", new[] { "-" + Name, Pid!.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) });
            Kill.WaitForExit();
        }

        // the terminal's other end goes away (script killed, not its children): the console then gets the hang-up
        internal void KillTerminal()
        {
            Process.Kill(false);
            Process.WaitForExit();
        }

        // the console's own process (dotnet running CampertronConsole.dll with this test's data folder), or null once it ended
        internal int? ConsolePid()
        {
            foreach (string Dir in Directory.GetDirectories("/proc"))
            {
                if (!int.TryParse(Path.GetFileName(Dir), out int Pid))
                {
                    continue;
                }
                try
                {
                    //dotnet itself, running the console's DLL (never the shell whose command line names it too)
                    string[] Arguments_ = File.ReadAllText(Path.Join(Dir, "cmdline")).Split('\0');
                    if (Arguments_.Length < 2 || Path.GetFileName(Arguments_[0]) != "dotnet" || Arguments_[1] != Dll)
                    {
                        continue;
                    }
                    string Environ = File.ReadAllText(Path.Join(Dir, "environ"));
                    if (Environ.Split('\0').Contains("XDG_DATA_HOME=" + Data))
                    {
                        return Pid;
                    }
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    //a process that ended meanwhile, or another user's
                }
            }
            return null;
        }

        private static string Quote(string Text) => "'" + Text.Replace("'", "'\\''") + "'";

        private ConsoleProcess Begin(ProcessStartInfo Start)
        {
            Process = new Process { StartInfo = Start };
            Process.Start();
            Reading = Copy(Process.StandardOutput, Output, () => AfterRead);
            ReadingErrors = Copy(Process.StandardError, Errors, () => null);
            return this;
        }

        // reads a stream as it comes, not line by line: a question has no line break after it
        private static Task Copy(StreamReader From, StringBuilder To, Func<Action?> After)
        {
            return Task.Run(() =>
            {
                char[] Buffer = new char[4096];
                int Count;
                while ((Count = From.Read(Buffer, 0, Buffer.Length)) > 0)
                {
                    lock (To)
                    {
                        To.Append(Buffer, 0, Count);
                    }
                    After()?.Invoke();
                }
            });
        }

        [System.Runtime.InteropServices.DllImport("libc", EntryPoint = "kill", SetLastError = true)]
        private static extern int SendSignal(int Pid, int Signal);

        // since PT3's F-01: the signal (TERM or HUP) sent by the output's reader itself, with no poll and no other process, the
        // moment the output read after this call holds Text; to the console's process as it is found now. The task ends when it was
        // sent (true), or false when the console ended first
        internal Task<bool> SignalWhenShown(string Text, string Name)
        {
            int? Pid = ConsolePid();
            Assert.That(Pid, Is.Not.Null, "the console runs");
            int Number = Name switch
            {
                "TERM" => 15,
                "HUP" => 1,
                _ => throw new ArgumentException("TERM or HUP", nameof(Name))
            };
            int From = Out.Length;
            var Sent = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            AfterRead = () =>
            {
                string Now = Out;
                if (Now.IndexOf(Text, Math.Min(From, Now.Length), StringComparison.Ordinal) >= 0)
                {
                    AfterRead = null;
                    Sent.TrySetResult(SendSignal(Pid.Value, Number) == 0);
                }
            };
            _ = Reading!.ContinueWith(_ => Sent.TrySetResult(false), TaskScheduler.Default);
            return Sent.Task;
        }

        // since D166: waits until Seen says yes to the output; false when the process ended first or the time is over
        internal bool WaitUntil(Func<string, bool> Seen, int Seconds = 30)
        {
            Stopwatch Watch = Stopwatch.StartNew();
            while (Watch.Elapsed < TimeSpan.FromSeconds(Seconds))
            {
                if (Seen(Out))
                {
                    return true;
                }
                if (Process.HasExited)
                {
                    Process.WaitForExit();
                    return Seen(Out);
                }
                Thread.Sleep(25);
            }
            return false;
        }

        // waits until the output holds Text Times times (or more); false when the process ended first or the time is over
        internal bool WaitFor(string Text, int Times = 1, int Seconds = 30)
        {
            Stopwatch Watch = Stopwatch.StartNew();
            while (Watch.Elapsed < TimeSpan.FromSeconds(Seconds))
            {
                if (Occurrences(Out, Text) >= Times)
                {
                    return true;
                }
                if (Process.HasExited)
                {
                    Process.WaitForExit();
                    return Occurrences(Out, Text) >= Times;
                }
                Thread.Sleep(25);
            }
            return false;
        }

        // the process's state for a failure's message: still running (and its console's process, if one is found) or ended, with its code
        internal string State()
        {
            if (Process.HasExited)
            {
                return "ended with exit code " + Process.ExitCode.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
            int? Console_ = ConsolePid();
            return "still running" + (Console_ is int Pid ? ", its console process " + Pid.ToString(System.Globalization.CultureInfo.InvariantCulture) : ", no console process found");
        }

        internal static int Occurrences(string Text, string Part)
        {
            int Count = 0;
            for (int At = Text.IndexOf(Part, StringComparison.Ordinal); At >= 0; At = Text.IndexOf(Part, At + Part.Length, StringComparison.Ordinal))
            {
                Count++;
            }
            return Count;
        }

        // types Keys (on the terminal: as its keys; else onto standard input)
        internal void Type(string Keys)
        {
            try
            {
                Process.StandardInput.Write(Keys);
                Process.StandardInput.Flush();
            }
            catch (IOException)
            {
                //the process ended and closed its input: the test's own checks tell what it did
            }
        }

        // the exit code once the process ended (fails after Seconds)
        internal int Exit(int Seconds = 30)
        {
            if (!Process.WaitForExit(Seconds * 1000))
            {
                Process.Kill(true);
                Process.WaitForExit();
                Assert.Fail("the console did not end within " + Seconds + " seconds; its output: " + Out + " | " + Err);
            }
            Process.WaitForExit();
            Task.WaitAll(new[] { Reading!, ReadingErrors! }, 10000);
            return Process.ExitCode;
        }

        // every file and folder under Folder, as paths relative to it, with each file's length and last write time
        internal static List<string> Snapshot(string Folder)
        {
            if (!Directory.Exists(Folder))
            {
                return new List<string>();
            }
            return Directory.GetFileSystemEntries(Folder, "*", SearchOption.AllDirectories)
                .Select(P => Path.GetRelativePath(Folder, P) + (File.Exists(P) ? " " + new FileInfo(P).Length + " " + File.GetLastWriteTimeUtc(P).Ticks : "/"))
                .OrderBy(P => P, StringComparer.Ordinal).ToList();
        }

        public void Dispose()
        {
            if (Process != null)
            {
                if (!Process.HasExited)
                {
                    Process.Kill(true);
                    Process.WaitForExit();
                }
                Process.Dispose();
            }
            try
            {
                Directory.Delete(Root, true);
            }
            catch (IOException)
            {
                //a file still open: the temporary folder is cleaned later
            }
        }
    }
}
