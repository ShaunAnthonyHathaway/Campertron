using System.Diagnostics;

namespace CampertronWebTests
{
    // TD-75 (D153): the two scripts' behavior, with stand-ins on PATH for what they would otherwise do to this computer: no
    // namespace is made, no sysctl written, no sudo run (a stand-in that records its arguments takes sudo's place).
    // run-contained.sh: when the containment can't be made (unshare's own failure, as AppArmor's restriction makes it on a
    // GitHub-hosted runner, CI run 451; a step inside; a run as root) it exits 4 and the command never starts, never a test's
    // own code. ci-userns-window.sh: the sysctl relaxed only for the command and verified first, the command as this user,
    // the starting value restored and verified at every end (a failure, a signal), sudo for the sysctl's two writes only, and
    // a failure when it can't be restored; its backstop restores what a killed step left.
    public class ContainmentScriptTests
    {
        private const string Key = "kernel.apparmor_restrict_unprivileged_userns";

        private static string Script(string Name)
        {
            string Root = AppContext.BaseDirectory;
            while (!File.Exists(Path.Join(Root, "Campertron.sln")))
            {
                Root = Path.GetDirectoryName(Root) ?? throw new InvalidOperationException("The repository was not found.");
            }
            return Path.Join(Root, ".github", "test-network", Name);
        }

        private sealed class Stand : IDisposable
        {
            internal string Folder { get; } = Path.Join(Path.GetTempPath(), "CampertronContainmentScript-" + Guid.NewGuid().ToString("N"));
            internal string Bin => Path.Join(Folder, "bin");
            internal string State => Path.Join(Folder, "sysctl-value");
            internal string SudoLog => Path.Join(Folder, "sudo.log");
            internal string Record => Path.Join(Folder, "window.txt");

            internal Stand()
            {
                Directory.CreateDirectory(Bin);
                // sysctl: the value in State (none: no such sysctl); -n reads, -q -w writes
                Write("sysctl", "#!/bin/bash\ncase \"$1\" in\n  -n) [ \"$2\" = " + Key + " ] && [ -e \"$STAND_STATE\" ] || exit 255; cat \"$STAND_STATE\" ;;\n"
                    + "  -q) [ \"$2\" = -w ] || exit 2; echo \"${3#*=}\" > \"$STAND_STATE\" ;;\n  *) exit 2 ;;\nesac\n");
                // sudo: records every call; only the sysctl's write is carried out (unless the case makes it fail or do nothing)
                Write("sudo", "#!/bin/bash\nprintf '%s\\n' \"$*\" >> \"$STAND_SUDO_LOG\"\n"
                    + "[ \"$1\" = -n ] && [ \"$2\" = sysctl ] && [ \"$3\" = -q ] && [ \"$4\" = -w ] || exit 1\nV=${5#" + Key + "=}\n"
                    + "case \"${STAND_SUDO:-}\" in fail-all) exit 1 ;; fail-restore) [ \"$V\" = 0 ] || exit 1 ;; noop-all) exit 0 ;; noop-restore) [ \"$V\" = 0 ] || exit 0 ;; esac\n"
                    + "exec \"$(dirname \"$0\")/sysctl\" -q -w \"$5\"\n");
            }

            internal void Write(string Name, string Content)
            {
                string Path_ = Path.Join(Bin, Name);
                File.WriteAllText(Path_, Content);
                if (!OperatingSystem.IsWindows())
                {
                    File.SetUnixFileMode(Path_, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
                }
            }

            internal ProcessStartInfo Info(string ScriptName, params string[] Arguments)
            {
                var Info = new ProcessStartInfo("/bin/bash") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
                Info.ArgumentList.Add(Script(ScriptName));
                foreach (string Argument in Arguments)
                {
                    Info.ArgumentList.Add(Argument);
                }
                Info.Environment["PATH"] = Bin + ":" + Environment.GetEnvironmentVariable("PATH");
                Info.Environment["STAND_STATE"] = State;
                Info.Environment["STAND_SUDO_LOG"] = SudoLog;
                return Info;
            }

            internal static (int Code, string Output) Run(ProcessStartInfo Info, int Seconds = 60)
            {
                using Process Started = Process.Start(Info)!;
                Task<string> Out = Started.StandardOutput.ReadToEndAsync(), Err = Started.StandardError.ReadToEndAsync();
                Assert.That(Started.WaitForExit(Seconds * 1000), Is.True, "the script ended");
                return (Started.ExitCode, Out.Result + Err.Result);
            }

            internal string[] SudoCalls => File.Exists(SudoLog) ? File.ReadAllLines(SudoLog) : Array.Empty<string>();

            internal string Value => File.Exists(State) ? File.ReadAllText(State).Trim() : "absent";

            public void Dispose() => Directory.Delete(Folder, true);
        }

        private static void RequireLinux()
        {
            if (!OperatingSystem.IsLinux() || !File.Exists("/bin/bash"))
            {
                Assert.Ignore("The scripts run on Linux only.");
            }
        }

        // ---- run-contained.sh: the containment that can't be made ----

        [TestCase("unshare", TestName = "unshare itself fails (AppArmor's restriction, CI run 451)")]
        [TestCase("inside", TestName = "a step inside the namespace fails")]
        [TestCase("root", TestName = "a run as root")]
        [TestCase("selfTest", TestName = "the self-check where unshare fails")]
        public void TheContainmentThatCannotBeMade_Exits4_AndRunsNothing(string Case)
        {
            RequireLinux();
            using var Stand_ = new Stand();
            string Ran = Path.Join(Stand_.Folder, "ran");
            switch (Case)
            {
                case "unshare":
                case "selfTest":
                    Stand_.Write("unshare", "#!/bin/sh\necho \"unshare: write failed /proc/self/uid_map: Operation not permitted\" >&2\nexit 1\n");
                    break;
                case "inside":
                    // no namespace: its options dropped, the script's own steps run here, where ip (a stand-in) fails at once
                    Stand_.Write("unshare", "#!/bin/bash\nwhile [ \"${1#--}\" != \"$1\" ]; do shift; done\nexec \"$@\"\n");
                    Stand_.Write("ip", "#!/bin/sh\nexit 1\n");
                    Stand_.Write("mount", "#!/bin/sh\nexit 1\n");
                    break;
                case "root":
                    Stand_.Write("id", "#!/bin/sh\n[ \"$1\" = -u ] && echo 0 || echo 0\n");
                    break;
            }
            string[] Arguments = Case == "selfTest"
                ? new[] { "--evidence", Path.Join(Stand_.Folder, "evidence"), "--self-test" }
                : new[] { "--evidence", Path.Join(Stand_.Folder, "evidence"), "--", "/bin/sh", "-c", "echo ran > \"$0\"", Ran };
            (int Code, string Output) = Stand.Run(Stand_.Info("run-contained.sh", Arguments));
            Assert.That(Code, Is.EqualTo(4), Output);
            Assert.That(File.Exists(Ran), Is.False, "the command never ran, contained or not");
            Assert.That(Output, Does.Contain("nothing was run"));
            Assert.That(File.Exists(Path.Join(Stand_.Folder, "evidence", "started")), Is.False);
        }

        // a DNS query alone (Avalonia's build telemetry's first act, TD-76; the SDK's periodic check's) fails a contained run,
        // counted apart from the packets beyond loopback, and one to a resolver beyond loopback is counted as both, recorded
        // with its address and port, gets no answer and fails it too. D159 (CI run 474): the query goes to the test's own
        // address (NestedContainment's probe), never through the computer's resolver configuration, which every containment
        // inherits and a runner sets: run 474's named a resolver beyond loopback, so its lookup was counted beyond loopback too
        // and the expectation of none failed; elsewhere it was a link into the masked /run, and the lookup went to 127.0.0.1.
        // The name service's own lookup, through whichever resolver, is the script's self-test's. Run in a containment of its
        // own, nested in the run's, so the query reaches nothing (only inside the containment: where it can't be made, as on a
        // GitHub-hosted runner outside CI's window, it would exit 4); its evidence is judged whole, and a failure's message is
        // the run's bounded diagnostic (CI's log keeps it) before its folder is removed
        [TestCase("127.0.0.1")]
        [TestCase("192.0.2.53")]
        [TestCase("2001:db8::53")]
        public void ADnsLookupAlone_FailsTheContainedRun(string Address)
        {
            RequireLinux();
            if (Environment.GetEnvironmentVariable("CAMPERTRON_TEST_CONTAINED") != "1")
            {
                Assert.Ignore("Run inside .github/test-network/run-contained.sh only: the query is made in a containment nested in it.");
            }
            using NestedContainment Run = NestedContainment.Run(Script("run-contained.sh"), Address);
            string? Failure = Run.Failure();
            if (Failure != null)
            {
                Assert.Fail(Failure);
            }
        }

        // D159: the containment's chain only counts and records; no rule lets a packet through uncounted or skips the rules
        // after it (an address or a port allowed, as a resolver of a runner's might be), whatever a runner's resolver is
        [Test]
        public void TheContainmentsChain_OnlyCountsAndRecords_NoRuleLetsAPacketThroughOrSkipsTheRest()
        {
            string Text = File.ReadAllText(Script("run-contained.sh"));
            int From = Text.IndexOf("nft -f - <<'NFT'", StringComparison.Ordinal);
            int To = Text.IndexOf("\nNFT\n", From, StringComparison.Ordinal);
            Assert.That(From, Is.GreaterThan(0), "the table");
            Assert.That(To, Is.GreaterThan(From), "the table's end");
            string[] Chain = Text[From..To].Split('\n').SkipWhile(L => !L.Contains("chain out {", StringComparison.Ordinal)).Skip(1)
                .TakeWhile(L => L.Trim() != "}").Select(L => L.Trim()).Where(L => L.Length > 0).ToArray();
            Assert.That(Chain[0], Is.EqualTo("type filter hook output priority 0; policy accept;"), "a hook on every packet sent");
            string[] Rules = Chain[1..];
            Assert.That(Rules, Has.Length.GreaterThanOrEqualTo(12), "its counters and sets");
            Assert.That(Rules[0], Is.EqualTo("meta l4proto { tcp, udp } th dport 53 counter name \"dns\""), "every DNS packet counted first, to any address");
            foreach (string Rule in Rules)
            {
                Assert.That(Rule, Does.Match(@"(counter name ""(dns|beyond)""|update @[a-z0-9]+ \{ [^}]+ \})$"), "a rule that only counts or records: " + Rule);
                Assert.That(Rule.Split(' ', '{', '}', ',', ';'), Has.None.AnyOf("accept", "drop", "reject", "return", "jump", "goto", "queue", "continue"), "no verdict: " + Rule);
            }
        }

        // ---- ci-userns-window.sh ----

        private static string Window(Stand Stand_, string? Sudo, string Starting, string Command, out int Code)
        {
            if (Starting == "absent")
            {
                File.Delete(Stand_.State);
            }
            else
            {
                File.WriteAllText(Stand_.State, Starting + "\n");
            }
            ProcessStartInfo Info = Stand_.Info("ci-userns-window.sh", "--record", Stand_.Record, "--", "/bin/bash", "-c", Command);
            if (Sudo != null)
            {
                Info.Environment["STAND_SUDO"] = Sudo;
            }
            (Code, string Output) = Stand.Run(Info);
            return Output;
        }

        private static readonly string[] BothWrites = { "-n sysctl -q -w " + Key + "=0", "-n sysctl -q -w " + Key + "=1" };

        [Test]
        public void TheWindow_OpensForTheCommandOnly_VerifiedFirst_AndClosesVerified()
        {
            RequireLinux();
            using var Stand_ = new Stand();
            string Saw = Path.Join(Stand_.Folder, "saw");
            string Output = Window(Stand_, null, "1", "cat \"$STAND_STATE\" > " + Saw + "; id -u >> " + Saw + "; awk '/^SigIgn:/ { print $2 }' /proc/self/status >> " + Saw, out int Code);
            Assert.That(Code, Is.EqualTo(0), Output);
            string Own = File.ReadAllLines("/proc/self/status").Single(L => L.StartsWith("Uid:", StringComparison.Ordinal)).Split('\t', StringSplitOptions.RemoveEmptyEntries)[1];
            Assert.That(File.ReadAllLines(Saw)[..2], Is.EqualTo(new[] { "0", Own }), "the command ran after the value was 0, as this user");
            // SIGINT (2) and SIGQUIT (3) not ignored in the command, whatever bash does to what it starts with & (its consoles' Ctrl+C)
            ulong Ignored = System.Convert.ToUInt64(File.ReadAllLines(Saw)[2], 16);
            Assert.That(Ignored & 0x6UL, Is.EqualTo(0UL), "SIGINT and SIGQUIT at their defaults in the command");
            Assert.That(Own, Is.Not.EqualTo("0"), "not as root");
            Assert.That(Stand_.Value, Is.EqualTo("1"), "restored");
            Assert.That(Stand_.SudoCalls, Is.EqualTo(BothWrites), "sudo for the sysctl's two writes only");
            Assert.That(File.ReadAllLines(Stand_.Record), Is.EqualTo(new[] { "starting value: 1", "relaxed value: 0 (verified)", "restored value: 1 (verified)" }));
        }

        [Test]
        public void TheCommandsFailure_IsItsOwnExitCode_AndTheValueIsRestoredAnyway()
        {
            RequireLinux();
            using var Stand_ = new Stand();
            string Output = Window(Stand_, null, "1", "exit 7", out int Code);
            Assert.That(Code, Is.EqualTo(7), Output);
            Assert.That(Stand_.Value, Is.EqualTo("1"));
            Assert.That(Stand_.SudoCalls, Is.EqualTo(BothWrites));
        }

        [TestCase("fail-all", TestName = "The sysctl's write fails: nothing runs")]
        [TestCase("noop-all", TestName = "The sysctl's write changes nothing: the check before the command finds it, nothing runs")]
        public void AWindowThatDidNotOpen_Exits4_AndRunsNothing(string Sudo)
        {
            RequireLinux();
            using var Stand_ = new Stand();
            string Ran = Path.Join(Stand_.Folder, "ran");
            string Output = Window(Stand_, Sudo, "1", "touch " + Ran, out int Code);
            Assert.That(Code, Is.EqualTo(4), Output);
            Assert.That(File.Exists(Ran), Is.False);
            Assert.That(Stand_.Value, Is.EqualTo("1"));
            Assert.That(Stand_.SudoCalls, Is.EqualTo(new[] { BothWrites[0] }), "no write back where nothing changed");
        }

        [TestCase("fail-restore", TestName = "The write back fails: the step fails although the command passed")]
        [TestCase("noop-restore", TestName = "The write back changes nothing: its check finds it, the step fails")]
        public void AValueNotRestored_FailsTheStep_WhateverTheCommandDid(string Sudo)
        {
            RequireLinux();
            using var Stand_ = new Stand();
            string Output = Window(Stand_, Sudo, "1", "exit 0", out int Code);
            Assert.That(Code, Is.EqualTo(6), Output);
            Assert.That(Output, Does.Contain("::error title=Containment::" + Key + " is 0 after the window, not its starting value 1"));
            Assert.That(File.ReadAllLines(Stand_.Record), Has.Member("restored value: FAILED (0, expected 1)"));
            // the backstop restores it and fails its step
            ProcessStartInfo Check = Stand_.Info("ci-userns-window.sh", "--check-restored", Stand_.Record);
            (int Backstop, string Said) = Stand.Run(Check);
            Assert.That(Backstop, Is.EqualTo(6), Said);
            Assert.That(Stand_.Value, Is.EqualTo("1"), "the backstop put it back");
        }

        [TestCase("0", TestName = "A runner without the restriction: nothing relaxed, no sudo")]
        [TestCase("absent", TestName = "A kernel without the sysctl: nothing relaxed, no sudo")]
        public void ARunnerWithNothingToRelax_RunsTheCommand_WithoutSudo(string Starting)
        {
            RequireLinux();
            using var Stand_ = new Stand();
            string Output = Window(Stand_, null, Starting, "exit 0", out int Code);
            Assert.That(Code, Is.EqualTo(0), Output);
            Assert.That(Stand_.SudoCalls, Is.Empty);
            Assert.That(Stand_.Value, Is.EqualTo(Starting));
        }

        [TestCase("2", TestName = "An unexpected starting value is refused")]
        [TestCase("root", TestName = "A run as root is refused")]
        public void AnUnexpectedState_IsRefused_AndNothingRuns(string Case)
        {
            RequireLinux();
            using var Stand_ = new Stand();
            if (Case == "root")
            {
                Stand_.Write("id", "#!/bin/sh\necho 0\n");
            }
            string Ran = Path.Join(Stand_.Folder, "ran");
            string Output = Window(Stand_, null, Case == "root" ? "1" : Case, "touch " + Ran, out int Code);
            Assert.That(Code, Is.EqualTo(4), Output);
            Assert.That(File.Exists(Ran), Is.False);
            Assert.That(Stand_.SudoCalls, Is.Empty);
            Assert.That(Stand_.Value, Is.EqualTo(Case == "root" ? "1" : Case));
        }

        // as GitHub cancels a step or ends one at its time limit: a signal to the step's process (the wrapper, by exec)
        [TestCase("TERM", 143, TestName = "SIGTERM: restored first, the command stopped")]
        [TestCase("INT", 130, TestName = "SIGINT: restored first, the command stopped")]
        [TestCase("HUP", 129, TestName = "SIGHUP: restored first, the command stopped")]
        public void ASignal_RestoresTheValueFirst_ThenStopsTheCommand(string Signal, int Expected)
        {
            RequireLinux();
            using var Stand_ = new Stand();
            File.WriteAllText(Stand_.State, "1\n");
            string Child = Path.Join(Stand_.Folder, "child");
            ProcessStartInfo Info = Stand_.Info("ci-userns-window.sh", "--record", Stand_.Record, "--", "/bin/bash", "-c", "echo $$ > " + Child + "; sleep 60; echo not-stopped");
            // as GitHub's step process: SIGINT and SIGQUIT at their defaults, whatever this test process inherited (a shell's &
            // ignores them, and bash can't trap a signal ignored when it started)
            Info.ArgumentList.Insert(0, "/bin/bash");
            Info.ArgumentList.Insert(0, "import os, signal, sys; signal.signal(signal.SIGINT, signal.SIG_DFL); signal.signal(signal.SIGQUIT, signal.SIG_DFL); os.execv(sys.argv[1], sys.argv[1:])");
            Info.ArgumentList.Insert(0, "-c");
            Info.ArgumentList.Insert(0, "-I");
            Info.FileName = "/usr/bin/python3";
            using Process Started = Process.Start(Info)!;
            Task<string> Out = Started.StandardOutput.ReadToEndAsync(), Err = Started.StandardError.ReadToEndAsync();
            var Clock = Stopwatch.StartNew();
            while (!(File.Exists(Child) && File.ReadAllText(Child).Trim().Length > 0) && Clock.Elapsed < TimeSpan.FromSeconds(20))
            {
                Thread.Sleep(50);
            }
            int ChildPid = int.Parse(File.ReadAllText(Child).Trim(), System.Globalization.CultureInfo.InvariantCulture);
            Assert.That(Stand_.Value, Is.EqualTo("0"), "open while the command runs");
            using (Process Kill = Process.Start("/bin/kill", new[] { "-" + Signal, Started.Id.ToString(System.Globalization.CultureInfo.InvariantCulture) })!)
            {
                Kill.WaitForExit(5000);
            }
            Assert.That(Started.WaitForExit(20000), Is.True);
            Assert.That(Started.ExitCode, Is.EqualTo(Expected), Out.Result + Err.Result);
            Assert.That(Stand_.Value, Is.EqualTo("1"), "restored");
            Assert.That(Out.Result, Does.Not.Contain("not-stopped"));
            Clock.Restart();
            while (Directory.Exists("/proc/" + ChildPid.ToString(System.Globalization.CultureInfo.InvariantCulture)) && Clock.Elapsed < TimeSpan.FromSeconds(10))
            {
                Thread.Sleep(50);
            }
            Assert.That(Directory.Exists("/proc/" + ChildPid.ToString(System.Globalization.CultureInfo.InvariantCulture)), Is.False, "the command was stopped");
            Assert.That(Stand_.SudoCalls, Is.EqualTo(BothWrites));
        }

        [Test]
        public void TheBackstop_PassesWhenRestored_OrWhenNoWindowOpened()
        {
            RequireLinux();
            using var Stand_ = new Stand();
            string Output = Window(Stand_, null, "1", "exit 0", out int Code);
            Assert.That(Code, Is.EqualTo(0), Output);
            (int Restored, string Said) = Stand.Run(Stand_.Info("ci-userns-window.sh", "--check-restored", Stand_.Record));
            Assert.That(Restored, Is.EqualTo(0), Said);
            (int NoWindow, string Said2) = Stand.Run(Stand_.Info("ci-userns-window.sh", "--check-restored", Path.Join(Stand_.Folder, "no-such-record")));
            Assert.That(NoWindow, Is.EqualTo(0), Said2);
            Assert.That(Stand_.SudoCalls, Is.EqualTo(BothWrites), "the backstop wrote nothing");
        }
    }
}
