using System.Diagnostics;
using CampertronLibrary.function.Interactive;

namespace CampertronWebTests
{
    // CampertronConsole's start as a process: the interactive console (--interactive) and the help (--help) are v0.4.0's
    // phase 6 (D121). Since D166 a start without arguments, or with arguments it does not read, opens the interactive console
    // on a terminal outside a container, and elsewhere starts as it always did (General.yaml's outputTo decides); --classic is
    // that classic start everywhere, and --monitor the unattended monitoring alone.
    // Each test has its own data, home and working folders in the temporary folder; nothing reaches the network.
    [Platform("Linux")]
    public class ConsoleStartProcessTests
    {
        private const string BrokenGeneral = "outputTo: [unclosed\n";

        private static string[] Split(string Arguments) => Arguments.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        private static string[] Lines(string Text) => Text.Replace("\r\n", "\n").TrimEnd('\n').Split('\n');

        private static string[] GeneralCantBeRead(ConsoleProcess Console) => new[]
        {
            "Error: General.yaml could not be read: While parsing a flow sequence, did not find expected ',' or ']' (line 2, column 1)",
            "  File: " + Path.Join(Console.Settings, "General.yaml"),
            "  Fix the file, or delete it and Campertron creates a new one with the default settings (outputTo: Console)."
        };

        [TestCase("")]
        [TestCase("anything")]
        [TestCase("-h")]
        [TestCase("/?")]
        [TestCase("--Interactive")]
        [TestCase("--version extra")]
        [TestCase("--transfer-selftest extra")]
        [TestCase("--Transfer-Selftest")]
        [TestCase("--beam-selftest extra")]
        [TestCase("--beam-selftest 127.0.0.1 8791")]
        [TestCase("--Beam-Selftest")]
        [TestCase("--Classic")]
        [TestCase("--classic")]
        //without a terminal (every stream redirected: a script, a pipe, a service, a container without -t) a start without
        //arguments is the classic start, as before D166; so is --classic everywhere
        public void WithoutATerminal_WithoutArguments_OrWithArgumentsItDoesNotRead_OrClassic_TheConsoleStartsTheClassicWay(string Arguments)
        {
            using var Console = new ConsoleProcess();
            Directory.CreateDirectory(Console.Settings);
            File.WriteAllText(Path.Join(Console.Settings, "General.yaml"), BrokenGeneral);

            Console.Start(Split(Arguments));
            int Code = Console.Exit();

            Assert.That(Code, Is.EqualTo(1));
            Assert.That(Console.Out, Is.Empty);
            Assert.That(Lines(Console.Err), Is.EqualTo(GeneralCantBeRead(Console)), "the start read General.yaml: the no-argument start");
        }

        // --transfer-selftest (TD-69), the release smoke tests' run of the transfer package's self-test: in memory, its fixed facts
        // on standard output only, exit code 0, and nothing created in the data, home or working folders
        [Test]
        public void TheTransferSelfTest_RunsInMemory_PrintsOnlyItsFacts_AndCreatesNothing()
        {
            using var Console = new ConsoleProcess();

            Console.Start(new[] { "--transfer-selftest" });
            int Code = Console.Exit(120);

            Assert.That(Code, Is.EqualTo(0), Console.Out);
            Assert.That(Console.Err, Is.Empty);
            string[] Out = Lines(Console.Out);
            Assert.That(Out, Has.Length.EqualTo(15));
            Assert.That(Out[0], Is.EqualTo("transfer-selftest runtime=" + System.Runtime.InteropServices.RuntimeInformation.RuntimeIdentifier + " "
                + System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture));
            Assert.That(Out[1], Is.EqualTo("transfer-selftest os-architecture=" + System.Runtime.InteropServices.RuntimeInformation.OSArchitecture));
            Assert.That(Out[2], Is.EqualTo("transfer-selftest format=1"));
            Assert.That(Out.Skip(3), Has.All.Match(@"^transfer-selftest [a-z0-9-]+=ok$"));
            Assert.That(Out.Last(), Is.EqualTo("transfer-selftest result=ok"));
            foreach (string Folder in new[] { Console.Data, Console.Home, Console.Work })
            {
                Assert.That(Directory.GetFileSystemEntries(Folder), Is.Empty, Folder);
            }
        }

        // --beam-selftest (TD-73), the release smoke tests' run of Beam's self-test: protocol 1's known answers and its exchanges in
        // memory and over loopback TCP, its fixed facts on standard output only, exit code 0, nothing created in the data, home or
        // working folders, and no listener left (the process has ended)
        [Test]
        public void TheBeamSelfTest_PrintsOnlyItsFacts_AndCreatesNothing()
        {
            using var Console = new ConsoleProcess();

            Console.Start(new[] { "--beam-selftest" });
            int Code = Console.Exit(120);

            Assert.That(Code, Is.EqualTo(0), Console.Out);
            Assert.That(Console.Err, Is.Empty);
            string[] Out = Lines(Console.Out);
            Assert.That(Out, Has.Length.EqualTo(29));
            Assert.That(Out[0], Is.EqualTo("beam-selftest runtime=" + System.Runtime.InteropServices.RuntimeInformation.RuntimeIdentifier + " "
                + System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture));
            Assert.That(Out[1], Is.EqualTo("beam-selftest os-architecture=" + System.Runtime.InteropServices.RuntimeInformation.OSArchitecture));
            Assert.That(Out[2], Is.EqualTo("beam-selftest protocol=1"));
            Assert.That(Out.Skip(3).Take(25), Has.All.Match(@"^beam-selftest [a-z0-9-]+=(ok|unavailable)$"));
            Assert.That(Out.Skip(3).Where(L => L.EndsWith("=unavailable", StringComparison.Ordinal)), Is.SubsetOf(new[] { "beam-selftest tcp-ipv6-exchange=unavailable" }));
            Assert.That(Out.Last(), Is.EqualTo("beam-selftest result=ok"));
            foreach (string Folder in new[] { Console.Data, Console.Home, Console.Work })
            {
                Assert.That(Directory.GetFileSystemEntries(Folder), Is.Empty, Folder);
            }
        }

        [Test]
        public void AFirstStartWithoutArguments_PreparesItsData_AndTheMenuRefusesWithoutATerminal()
        {
            using var Console = new ConsoleProcess();

            Console.Start(Array.Empty<string>());
            int Code = Console.Exit(120);

            Assert.That(Code, Is.EqualTo(1));
            Assert.That(Lines(Console.Out), Is.EqualTo(new[] { "Preparing campground data (first start)..." }));
            Assert.That(Lines(Console.Err), Is.EqualTo(new[] { "Error: the Campertron menu needs an interactive terminal. For unattended use, set outputTo: Email, Ntfy or Notifications in General.yaml." }));
            Assert.That(Directory.GetFileSystemEntries(Console.Settings).Select(Path.GetFileName).OrderBy(N => N, StringComparer.Ordinal),
                Is.EqualTo(new[] { "Email.yaml", "General.yaml", "RecreationDotOrg.db" }), "a first start creates the settings and the campground data, as before");
            Assert.That(File.ReadAllText(Path.Join(Console.Settings, "General.yaml")), Does.Contain("outputTo: Console"));
            Assert.That(Directory.GetFileSystemEntries(Console.Cache), Is.Empty);
            Assert.That(Directory.GetFileSystemEntries(Console.Work), Is.Empty, "nothing in the working directory");
        }

        // D166: --classic on a terminal is the classic start (General.yaml's outputTo decides), the start without arguments
        // before D166: here it reads the broken General.yaml and says so
        [Test]
        public void D166_OnATerminal_Classic_StartsTheClassicWay()
        {
            using ConsoleProcess Console = OnTerminal();
            Directory.CreateDirectory(Console.Settings);
            File.WriteAllText(Path.Join(Console.Settings, "General.yaml"), BrokenGeneral);

            Console.StartOnTerminal(new[] { "--classic" });
            int Code = Console.Exit();

            Assert.That(Code, Is.EqualTo(1));
            //on a terminal the error is wrapped at its width (80 columns: script's terminal reports none), as before
            Assert.That(Unwrapped(Lines(Console.Out)), Is.EqualTo(Unwrapped(GeneralCantBeRead(Console))), "the classic start read General.yaml");
            Assert.That(Lines(Console.Out)[0], Does.StartWith("Error: General.yaml could not be read: ").And.Length.LessThanOrEqualTo(80));
        }

        // ---- D166: --monitor, the unattended monitoring alone (the clarification of 2026-12-04) ----

        private const string NoSearchToCheck = "Error: email mode has no search to check, so it stopped: the settings folder has no search file.";

        // --monitor's first start prepares what the classic start prepares (the settings folder, the campground data), then,
        // with outputTo: Console, refuses in its own words: never the classic menu, never the interactive console. With
        // outputTo: Email it is email mode's own start (here its refusal without a search file, D64), without a terminal, on a
        // terminal and on a terminal in a container's environment alike; nothing is locked or recorded
        [Test]
        public void D166_Monitor_IsTheMonitoringAlone_WithoutATerminal_OnATerminal_AndNeverTheMenu()
        {
            using var First = new ConsoleProcess();
            First.Start(new[] { "--monitor" });
            int FirstCode = First.Exit(120);

            Assert.That(FirstCode, Is.EqualTo(1));
            Assert.That(Lines(First.Out), Is.EqualTo(new[] { "Preparing campground data (first start)..." }));
            Assert.That(Lines(First.Err), Is.EqualTo(new[] { "Error: " + ConsoleArguments.MonitorNeedsNotifications, "  " + ConsoleArguments.MonitorNeedsNotificationsFix }));
            Assert.That(Directory.GetFileSystemEntries(First.Settings).Select(Path.GetFileName).OrderBy(N => N, StringComparer.Ordinal),
                Is.EqualTo(new[] { "Email.yaml", "General.yaml", "RecreationDotOrg.db" }), "the classic start's preparation, nothing else: no lock");
            Assert.That(Directory.GetFileSystemEntries(First.Work), Is.Empty);
            string Database = Path.Join(First.Settings, "RecreationDotOrg.db");

            void EmailMode(ConsoleProcess Console)
            {
                Directory.CreateDirectory(Console.Settings);
                Directory.CreateDirectory(Console.Cache);
                File.Copy(Database, Path.Join(Console.Settings, "RecreationDotOrg.db"));
                File.WriteAllText(Path.Join(Console.Settings, "General.yaml"), "outputTo: Email\nautoRefresh: false\n");
                File.WriteAllText(Path.Join(Console.Settings, "Email.yaml"), "smtpServer: smtp.example.invalid\nsmtpPort: 587\nsmtpUsername: someone\nsmtpPassword: not-a-real-password\nsendFromAddress: from@example.invalid\nsendToAddressList:\n- to@example.invalid\n");
            }

            using (var Redirected = new ConsoleProcess())
            {
                EmailMode(Redirected);
                Redirected.Start(new[] { "--monitor" });
                Assert.That(Redirected.Exit(60), Is.EqualTo(1));
                Assert.That(Redirected.Err, Does.Contain(NoSearchToCheck), "email mode's own start");
                Assert.That(Redirected.Err + Redirected.Out, Does.Not.Contain("menu").And.Not.Contain("not-a-real-password"));
                Assert.That(File.Exists(Path.Join(Redirected.Settings, "Campertron.monitoring.lock")), Is.False);
            }
            if (!ConsoleProcess.CanUseTerminal)
            {
                return;
            }
            foreach ((string Name, string? Value)[] Environment_ in new[] { new (string, string?)[] { ("NO_COLOR", "1") }, new (string, string?)[] { ("TERM", "xterm-256color"), ("NO_COLOR", "1") } })
            {
                using ConsoleProcess Terminal = OnTerminal();
                EmailMode(Terminal);
                Terminal.StartOnTerminal(new[] { "--monitor" }, Environment_);
                Assert.That(Terminal.Exit(60), Is.EqualTo(1), Terminal.Out);
                Assert.That(Unwrapped(Lines(Terminal.Out)), Does.Contain(NoSearchToCheck), "on a terminal: the same start, not a menu");
                Assert.That(Terminal.Out, Does.Not.Contain(Choose).And.Not.Contain("Main menu").And.Not.Contain("Refresh Ridb Data"));
            }
            if (!Directory.Exists("/config"))
            {
                //in a container's environment the folders are /config and /cache: here there is none, so the start says so, as
                //the container's classic start does (the release workflow's container smoke test), and never shows a menu
                using ConsoleProcess Container = OnTerminal();
                Container.StartOnTerminal(new[] { "--monitor" }, ("DOTNET_RUNNING_IN_CONTAINER", "true"));
                Assert.That(Container.Exit(), Is.EqualTo(1), Container.Out);
                Assert.That(Container.Out, Does.Contain("Config path does not exist"));
                Assert.That(Container.Out, Does.Not.Contain(Choose).And.Not.Contain("Main menu"));
                Assert.That(Directory.GetFileSystemEntries(Container.Data), Is.Empty, "nothing created");
            }
        }

        // ---- D166: the start without arguments on a terminal is the interactive console ----

        // Shaun's findings on candidate #204 (Release dry run #204): CampertronConsole started without arguments in a terminal
        // opened the classic four-choice menu, and the interactive console showed no choice marked. Since D166 the same start
        // opens the interactive console with Status marked at once, and Enter alone takes it
        [Test]
        public void D166_OnAnXterm_WithoutArguments_TheInteractiveConsoleOpens_WithStatusMarked_AndEnterTakesIt()
        {
            using ConsoleProcess Console = OnTerminal();
            List<string> Before = ConsoleProcess.Snapshot(Console.Root);

            Console.StartOnTerminal(Array.Empty<string>(), 100, ("TERM", "xterm-256color"), ("NO_COLOR", "1"));
            Assert.That(Console.WaitFor(Choose), Is.True, Console.Out);
            Assert.That(Console.WaitFor("\r> 1. Status"), Is.True, "Status marked before any key: " + Console.Out);
            Console.Type("\r");
            Assert.That(Console.WaitFor("Status (read only"), Is.True, Console.Out);
            Assert.That(Console.WaitFor(PressEnter), Is.True, Console.Out);
            Console.Type("\r");
            Assert.That(Console.WaitFor(Choose, 2), Is.True, Console.Out);
            Console.Type("11\r");
            int Code = Console.Exit();

            Assert.That(Code, Is.Zero, Console.Out);
            string Out = Console.Out;
            string AfterQuestion = Out.Substring(Out.IndexOf(Choose, StringComparison.Ordinal) + Choose.Length);
            Assert.That(AfterQuestion, Does.StartWith("\u001b[11A\r> 1. Status\u001b[11B\u001b[31G"), "the mark written right after the question, before a key");
            string S = Shown(Out);
            Assert.That(S, Does.Contain("  1. Status\n  2. Notifications\n  3. Settings\n  4. Searches\n  5. Campgrounds\n  6. Results\n  7. Monitoring\n  8. Guided setup\n  9. Export and Import\n  10. Help\n  11. Exit\n" + Choose + "1\n"),
                "the eleven choices; Enter alone took Status, written back as if typed");
            Assert.That(S, Does.Not.Contain("Refresh Ridb Data (slow)").And.Not.Contain("View Config"), "not the classic menu");
            Assert.That(S, Does.Not.Contain("Preparing campground data"), "nothing prepared");
            Assert.That(ConsoleProcess.Snapshot(Console.Root), Is.EqualTo(Before), "nothing created, changed or deleted");
        }

        // D166: on a terminal the start without arguments opens the interactive console whatever outputTo says: never the
        // classic menu, never the unattended monitoring (which --monitor, --classic or a start without a terminal give)
        [TestCase("Console")]
        [TestCase("HtmlFile")]
        [TestCase("Email")]
        [TestCase("Ntfy")]
        public void D166_OnATerminal_WithoutArguments_EveryOutputTo_OpensTheInteractiveConsole_NeverTheMonitoring(string OutputTo)
        {
            using ConsoleProcess Console = OnTerminal();
            Directory.CreateDirectory(Console.Settings);
            Directory.CreateDirectory(Console.Cache);
            File.WriteAllText(Path.Join(Console.Settings, "General.yaml"), "outputTo: " + OutputTo + "\n");
            File.WriteAllText(Path.Join(Console.Settings, "Email.yaml"), "smtpServer: smtp.example.invalid\nsmtpPort: 587\nsmtpUsername: someone\nsendFromAddress: from@example.invalid\nsendToAddressList:\n- to@example.invalid\n");
            File.WriteAllText(Path.Join(Console.Settings, "Ntfy.yaml"), "enabled: true\nserver: https://ntfy.example.invalid\ntopic: d166-topic\n");
            File.WriteAllText(Path.Join(Console.Settings, "Trip.yaml"), "displayName: Trip\nautoRun: true\ncampgroundID: '232447'\n");
            List<string> Before = ConsoleProcess.Snapshot(Console.Root);

            Console.StartOnTerminal(Array.Empty<string>());
            Assert.That(Console.WaitFor(Choose), Is.True, Console.Out);
            Console.Type("11\r");
            int Code = Console.Exit();

            Assert.That(Code, Is.Zero, Console.Out);
            string Out = Console.Out.Replace("\r\n", "\n");
            Assert.That(Out, Does.Contain("Main menu\n  1. Status\n"));
            Assert.That(Out, Does.EndWith(Choose + "11\n"));
            Assert.That(Out, Does.Not.Contain("Refresh Ridb Data (slow)").And.Not.Contain("Preparing campground data"));
            Assert.That(File.Exists(Path.Join(Console.Settings, "Campertron.monitoring.lock")), Is.False, "no monitoring");
            Assert.That(ConsoleProcess.Snapshot(Console.Root), Is.EqualTo(Before), "nothing created, changed or deleted: no lock, history or data");
        }

        // D166: where a person is at a terminal but the console's standard input or output is redirected by the shell, the
        // start without arguments is the classic start (it reads the broken General.yaml and says so on standard error, which
        // stays the terminal's), never a question it can't ask
        [TestCase("< /dev/null")]
        [TestCase("> OUTPUT")]
        public void D166_OnATerminal_WithAStreamRedirected_WithoutArguments_StartsTheClassicWay(string Redirect)
        {
            using ConsoleProcess Console = OnTerminal();
            Directory.CreateDirectory(Console.Settings);
            File.WriteAllText(Path.Join(Console.Settings, "General.yaml"), BrokenGeneral);
            string Output = Path.Join(Console.Root, "redirected-output.txt");

            Console.StartOnTerminalRedirected(Array.Empty<string>(), Redirect.Replace("OUTPUT", "'" + Output + "'"));
            int Code = Console.Exit();

            Assert.That(Code, Is.EqualTo(1), Console.Out);
            Assert.That(Unwrapped(Lines(Console.Out)), Is.EqualTo(Unwrapped(GeneralCantBeRead(Console))), "the classic start read General.yaml");
            Assert.That(Console.Out, Does.Not.Contain(Choose));
            if (Redirect.StartsWith(">", StringComparison.Ordinal))
            {
                Assert.That(File.ReadAllText(Output), Is.Empty, "nothing on the redirected output");
            }
        }

        // D166: in a container (.NET's images set DOTNET_RUNNING_IN_CONTAINER), even with a terminal (docker run -it), the start
        // without arguments is the classic start, as before: here it finds no /config folder and says so, never a menu
        [Test]
        public void D166_InAContainer_OnATerminal_WithoutArguments_StartsTheClassicWay()
        {
            if (Directory.Exists("/config"))
            {
                Assert.Ignore("this computer has a /config folder: the classic start in a container would read it");
            }
            using ConsoleProcess Console = OnTerminal();

            Console.StartOnTerminal(Array.Empty<string>(), ("DOTNET_RUNNING_IN_CONTAINER", "true"));
            int Code = Console.Exit();

            Assert.That(Code, Is.EqualTo(1), Console.Out);
            Assert.That(Console.Out, Does.Contain("Error: "), "the classic start's failure: no /config folder");
            Assert.That(Console.Out, Does.Not.Contain(Choose).And.Not.Contain("Main menu"));
            Assert.That(Directory.GetFileSystemEntries(Console.Data), Is.Empty, "nothing created");
        }

        // D166 keeps open question #66's rule: an argument the console does not read is ignored, so on a terminal the start is the
        // one without arguments, the interactive console; it does not read the broken General.yaml before a choice
        [TestCase("anything")]
        [TestCase("--Interactive")]
        [TestCase("-h")]
        public void D166_OnATerminal_WithArgumentsItDoesNotRead_TheInteractiveConsoleOpens(string Arguments)
        {
            using ConsoleProcess Console = OnTerminal();
            Directory.CreateDirectory(Console.Settings);
            File.WriteAllText(Path.Join(Console.Settings, "General.yaml"), BrokenGeneral);
            List<string> Before = ConsoleProcess.Snapshot(Console.Root);

            Console.StartOnTerminal(Split(Arguments));
            Assert.That(Console.WaitFor(Choose), Is.True, Console.Out);
            Console.Type("11\r");
            int Code = Console.Exit();

            Assert.That(Code, Is.Zero, Console.Out);
            Assert.That(Console.Out, Does.Not.Contain("Error: General.yaml could not be read"));
            Assert.That(ConsoleProcess.Snapshot(Console.Root), Is.EqualTo(Before));
        }

        // D166 on terminals that can't show a mark (TERM=dumb, no TERM): the interactive console all the same, nothing marked,
        // Enter alone chooses nothing, the numbers work, not one escape sequence; on a forty-column xterm Status marked and no
        // line wider than the terminal
        [TestCase("dumb")]
        [TestCase(null)]
        public void D166_OnATerminalThatCantShowAMark_WithoutArguments_TheInteractiveConsoleOpens_TheNumbersWork(string? Term)
        {
            using ConsoleProcess Console = OnTerminal();

            Console.StartOnTerminal(Array.Empty<string>(), 100, ("TERM", Term));
            Reading(Console, Choose);
            Console.Type("\r");
            Assert.That(Console.WaitFor(InteractiveWording.NoChoice(11)), Is.True, "Enter alone chose nothing: " + Console.Out);
            Reading(Console, Choose, 2);
            Console.Type("11\r");

            Assert.That(Console.Exit(), Is.Zero, Console.Out);
            Assert.That(Console.Out.Contains('\u001b'), Is.False, "not one escape sequence (an ordinal check)");
            Assert.That(Directory.GetFileSystemEntries(Console.Data), Is.Empty);
        }

        [Test]
        public void D166_OnAFortyColumnXterm_WithoutArguments_StatusIsMarked_AndNoLineIsWiderThanTheTerminal()
        {
            using ConsoleProcess Console = OnTerminal();

            Console.StartOnTerminal(Array.Empty<string>(), 40, ("TERM", "xterm-256color"), ("NO_COLOR", "1"));
            Reading(Console, Choose);
            Assert.That(Console.WaitFor("\r> 1. Status"), Is.True, Console.Out);
            Console.Type("11\r");

            Assert.That(Console.Exit(), Is.Zero, Console.Out);
            string S = Shown(Console.Out).Replace(Clear, string.Empty);
            Assert.That(S.Contains('\u001b'), Is.False);
            Assert.That(Lines(S).Where(L => L.Length > 40), Is.Empty, "no line wider than the terminal");
        }

        private static string Unwrapped(IEnumerable<string> Lines) => string.Join(" ", Lines.Select(L => L.Trim()));

        // ---- --help and the refusals (D121) ----

        [Test]
        public void Help_ListsEveryWayToStart_ExitCode0_AndReadsOrCreatesNothing()
        {
            using var Console = new ConsoleProcess();

            Console.Start(new[] { "--help" });
            int Code = Console.Exit();

            Assert.That(Code, Is.Zero);
            Assert.That(Lines(Console.Out), Is.EqualTo(ConsoleArguments.HelpLines), "redirected: the lines as they are");
            Assert.That(Console.Err, Is.Empty);
            Assert.That(Directory.GetFileSystemEntries(Console.Data), Is.Empty, "no folder was created");
            Assert.That(Directory.GetFileSystemEntries(Console.Home), Is.Empty);
            Assert.That(Directory.GetFileSystemEntries(Console.Work), Is.Empty);
        }

        [TestCase("--interactive extra", "--interactive opens the interactive console and takes no value and no other argument.")]
        [TestCase("--interactive --interactive", "--interactive opens the interactive console and takes no value and no other argument.")]
        [TestCase("--interactive=yes", "--interactive opens the interactive console and takes no value and no other argument.")]
        [TestCase("--version --interactive", "--interactive opens the interactive console and takes no value and no other argument.")]
        [TestCase("--help --interactive", "--interactive opens the interactive console and takes no value and no other argument.")]
        [TestCase("--help extra", "--help shows how to start CampertronConsole and takes no value and no other argument.")]
        [TestCase("--help=all", "--help shows how to start CampertronConsole and takes no value and no other argument.")]
        [TestCase("--classic extra", "--classic starts the classic console and takes no value and no other argument.")]
        [TestCase("--classic=yes", "--classic starts the classic console and takes no value and no other argument.")]
        [TestCase("--help --classic", "--classic starts the classic console and takes no value and no other argument.")]
        [TestCase("--classic --interactive", "--interactive opens the interactive console and takes no value and no other argument.")]
        [TestCase("--monitor extra", "--monitor starts the monitoring and takes no value and no other argument.")]
        [TestCase("--monitor=yes", "--monitor starts the monitoring and takes no value and no other argument.")]
        [TestCase("--help --monitor", "--monitor starts the monitoring and takes no value and no other argument.")]
        [TestCase("--monitor --classic", "--classic starts the classic console and takes no value and no other argument.")]
        public void AnInteractiveClassicOrHelpCommandLineThatIsWrong_IsRefused_ExitCode1_AndNothingIsCreated(string Arguments, string Problem)
        {
            using var Console = new ConsoleProcess();
            Directory.CreateDirectory(Console.Settings);
            File.WriteAllText(Path.Join(Console.Settings, "General.yaml"), BrokenGeneral);

            Console.Start(Split(Arguments));
            int Code = Console.Exit();

            Assert.That(Code, Is.EqualTo(1));
            Assert.That(Console.Out, Is.Empty);
            Assert.That(Lines(Console.Err), Is.EqualTo(new[] { "Error: " + Problem, "  " + ConsoleArguments.Usage }));
            Assert.That(Directory.GetFileSystemEntries(Console.Data).Select(Path.GetFileName), Is.EqualTo(new[] { "CampertronConfig" }), "General.yaml was not read: nothing else was created");
        }

        [TestCase("--web --interactive")]
        [TestCase("--interactive --web")]
        [TestCase("--port 8790 --help")]
        [TestCase("--web --monitor")]
        [TestCase("--monitor --healthcheck")]
        public void AWebModeCommandLine_WithTheNewArguments_IsStillWebModesToRefuse(string Arguments)
        {
            using var Console = new ConsoleProcess();

            Console.Start(Split(Arguments));
            int Code = Console.Exit();

            Assert.That(Code, Is.EqualTo(1));
            Assert.That(Console.Out, Is.Empty);
            Assert.That(Lines(Console.Err), Is.EqualTo(new[] { "Error: an argument was given that web mode does not know: it knows --web, --healthcheck, --listen and --port.", "  " + WebArguments.Usage }));
            Assert.That(Directory.GetFileSystemEntries(Console.Data), Is.Empty);
        }

        // ---- --interactive (D115, D121) ----

        [TestCase(true)]
        [TestCase(false)]
        public void Interactive_WithoutATerminal_IsRefused_ExitCode1_AndReadsOrCreatesNothing(bool WithAnswers)
        {
            //every stream is redirected (a script, a pipe, a container without -t); answers on standard input are never read
            using var Console = new ConsoleProcess();

            Console.Start(new[] { "--interactive" });
            Console.Type(WithAnswers ? "1\n3\n" : string.Empty);
            int Code = Console.Exit();

            Assert.That(Code, Is.EqualTo(1));
            Assert.That(Console.Out, Is.Empty, "no menu");
            Assert.That(Lines(Console.Err), Is.EqualTo(new[] { "Error: " + InteractiveWording.NeedsTerminal }));
            Assert.That(Directory.GetFileSystemEntries(Console.Data), Is.Empty);
            Assert.That(Directory.GetFileSystemEntries(Console.Home), Is.Empty);
            Assert.That(Directory.GetFileSystemEntries(Console.Work), Is.Empty);
        }

        private static ConsoleProcess OnTerminal(Action<ConsoleProcess>? Prepare = null, params (string Name, string? Value)[] Environment_)
        {
            if (!ConsoleProcess.CanUseTerminal)
            {
                Assert.Ignore("no util-linux script(1) on this computer: the console is not run on a pseudo-terminal here");
            }
            var Console = new ConsoleProcess();
            Prepare?.Invoke(Console);
            return Console;
        }

        private const string Choose = "Choose a number from 1 to 11: ";
        //since D130 (PT1): before a new screen takes away what is shown
        private const string PressEnter = "Press Enter to continue.";

        [Test]
        public void Interactive_OnATerminal_ShowsTheMenuStatusAndHelp_ExitsWith0_AndCreatesNothing()
        {
            using ConsoleProcess Console = OnTerminal();
            List<string> Before = ConsoleProcess.Snapshot(Console.Root);

            Console.StartOnTerminal(new[] { "--interactive" });
            Assert.That(Console.WaitFor(Choose), Is.True, Console.Out);
            Console.Type("1\r");
            //since D130 (PT1): Status and Help are screens of their own, so the main menu after each asks for Enter first
            Assert.That(Console.WaitFor(PressEnter), Is.True, Console.Out);
            Console.Type("\r");
            Assert.That(Console.WaitFor(Choose, 2), Is.True, Console.Out);
            Console.Type("10\r");
            Assert.That(Console.WaitFor(PressEnter, 2), Is.True, Console.Out);
            Console.Type("\r");
            Assert.That(Console.WaitFor(Choose, 3), Is.True, Console.Out);
            Console.Type("11\r");
            int Code = Console.Exit();

            string Out = Console.Out.Replace("\r\n", "\n");
            Assert.That(Code, Is.Zero, Out);
            //the plain branding (TERM=dumb, the width not known), then the title; on a terminal that can't clear, each new screen
            //follows after an empty line
            Assert.That(Out, Does.StartWith("Campertron\n\nCampertron interactive console\n"));
            Assert.That(Out.Split(PressEnter).Length - 1, Is.EqualTo(2), "after Status and after Help");
            Assert.That(Out, Does.Contain("Main menu\n  1. Status\n  2. Notifications\n  3. Settings\n  4. Searches\n  5. Campgrounds\n  6. Results\n  7. Monitoring\n  8. Guided setup\n  9. Export and Import\n  10. Help\n  11. Exit\n" + Choose + "1\n"));
            Assert.That(Out, Does.Contain("Status (read only: nothing is changed)\n  Version: CampertronConsole "));
            Assert.That(Out, Does.Contain("  Email.yaml: not found\n"));
            Assert.That(Out, Does.Contain("  Search files: 0\n"));
            Assert.That(Out, Does.Contain("Help\n  This is Campertron's interactive console"));
            Assert.That(Out, Does.EndWith(Choose + "11\n"));
            Assert.That(Out.Contains('\u001b'), Is.False, "TERM=dumb: not one escape sequence (an ordinal check)");
            Assert.That(Out, Does.Not.Contain("Preparing campground data"), "no start: no settings and no campground data prepared");
            Assert.That(ConsoleProcess.Snapshot(Console.Root), Is.EqualTo(Before), "nothing was created, changed or deleted");
        }

        [Test]
        public void Interactive_OnATerminal_WithSettings_ShowsTheirStatus_StartsNothing_AndChangesNothing()
        {
            const string Sentinel = "S3ntinel-Secret-4f1c";
            using ConsoleProcess Console = OnTerminal();
            Directory.CreateDirectory(Console.Settings);
            Directory.CreateDirectory(Console.Cache);
            File.WriteAllText(Path.Join(Console.Settings, "General.yaml"), "outputTo: Email\n");
            File.WriteAllText(Path.Join(Console.Settings, "Email.yaml"), "smtpServer: smtp.example\nsmtpPort: 587\nsmtpPassword: " + Sentinel + "\n");
            File.WriteAllText(Path.Join(Console.Settings, "Ntfy.yaml"), "enabled: true\nserver: https://ntfy.example\ntopic: " + Sentinel + "\n");
            File.WriteAllText(Path.Join(Console.Settings, "Zion.yaml"), "displayName: " + Sentinel + "\nautoRun: true\n");
            List<string> Before = ConsoleProcess.Snapshot(Console.Root);

            //a failure's message never shows the secret: the output is told with it replaced
            string Told() => Console.Out.Replace(Sentinel, "[sentinel]");
            Console.StartOnTerminal(new[] { "--interactive" }, ("CAMPERTRON_EMAIL_PASSWORD", Sentinel));
            Assert.That(Console.WaitFor(Choose), Is.True, Told());
            Console.Type("1\r");
            Assert.That(Console.WaitFor(PressEnter), Is.True, Told());
            Console.Type("\r");
            Assert.That(Console.WaitFor(Choose, 2), Is.True, Told());
            Console.Type("11\r");
            int Code = Console.Exit();

            Assert.That(Console.Out.Contains(Sentinel) || Console.Err.Contains(Sentinel), Is.False, "no value of a file and no environment variable is shown");
            string Out = Told().Replace("\r\n", "\n");
            Assert.That(Code, Is.Zero, Out);
            Assert.That(Out, Does.Contain("  General.yaml: found; outputTo: Email\n  Email.yaml: found\n  Ntfy.yaml: found\n  Pushover.yaml: not found\n  OpenClaw.yaml: not found\n  Webhook.yaml: not found\n  Web.yaml: not found\n  Search files: 1\n"));
            Assert.That(Out, Does.Not.Contain("Status: Running").And.Not.Contain("Status: Starting").And.Not.Contain("monitoring is").And.Not.Contain("Checking"),
                "outputTo: Email starts no monitoring here (since phase 11, D127, only Monitoring's Start does)");
            Assert.That(ConsoleProcess.Snapshot(Console.Root), Is.EqualTo(Before), "no Camp.History, no lock, no database, nothing written");
        }

        // v0.4.0's phase 7 (D122): Notifications > Email on a real pseudo-terminal: Esc and Ctrl+C at a field's question
        // cancel it (never "Stopped."), the plain-text password is typed without one character of it written back, Save
        // writes it through the shared form, and the backup holds no replaced password
        [Test]
        public void Interactive_OnATerminal_TheEmailForm_HidesThePassword_CancelsAQuestion_AndSavesThroughTheSharedForm()
        {
            string Old = "PwOld-pty-" + Guid.NewGuid().ToString("N");
            string New = "PwNew-pty-" + Guid.NewGuid().ToString("N");
            using ConsoleProcess Console = OnTerminal();
            Directory.CreateDirectory(Console.Settings);
            File.WriteAllText(Path.Join(Console.Settings, "General.yaml"), "outputTo: Console\n");
            string Email = Path.Join(Console.Settings, "Email.yaml");
            File.WriteAllText(Email, "smtpServer: smtp.example.invalid\nsmtpPort: 587\nsmtpUsername: someone\nsmtpPassword: " + Old + "\nsendFromAddress: from@example.invalid\nsendToAddressList:\n- to@example.invalid\n");
            string Told() => Console.Out.Replace(Old, "[old]").Replace(New, "[new]");
            //since v0.7.1's PR 4 (D204) the form has email's own switch first: twelve choices, and one more with an edit
            const string Clean = "Choose a number from 1 to 12: ";
            const string Edited = "Choose a number from 1 to 13: ";

            Console.StartOnTerminal(new[] { "--interactive" });
            Assert.That(Console.WaitFor(Choose), Is.True, Told());
            Console.Type("2\r");
            Assert.That(Console.WaitFor("Choose a number from 1 to 6: "), Is.True, Told());
            Console.Type("1\r");
            Assert.That(Console.WaitFor(Clean), Is.True, Told());
            Console.Type("2\r");
            Assert.That(Console.WaitFor("New value (optional, Enter leaves it empty): "), Is.True, Told());
            Console.Type("\u001b");
            Assert.That(Console.WaitFor(Clean, 2), Is.True, Told());
            Console.Type("3\r");
            Assert.That(Console.WaitFor("New value (optional, Enter leaves it empty): ", 2), Is.True, Told());
            Console.Type("\u0003");
            Assert.That(Console.WaitFor(Clean, 3), Is.True, Told());
            Console.Type("6\r");
            Assert.That(Console.WaitFor("New plain-text password (not shown as you type): "), Is.True, Told());
            Console.Type(New + "\r");
            Assert.That(Console.WaitFor(Edited), Is.True, Told());
            Console.Type("11\r");
            Assert.That(Console.WaitFor("Save Email.yaml now? [y/N]: "), Is.True, Told());
            Console.Type("y\r");
            Assert.That(Console.WaitFor("Info: Saved Email.yaml."), Is.True, Told());
            Assert.That(Console.WaitFor(Clean, 4), Is.True, Told());
            Console.Type("\u0004");
            int Code = Console.Exit();

            string Out = Told().Replace("\r\n", "\n");
            Assert.That(Code, Is.Zero, Out);
            Assert.That(Console.Out.Contains(Old) || Console.Out.Contains(New) || Console.Err.Contains(Old) || Console.Err.Contains(New), Is.False,
                "neither password was ever written to the terminal");
            Assert.That(Out, Does.Contain("New plain-text password (not shown as you type): \n"), "only the line break is written back");
            Assert.That(ConsoleProcess.Occurrences(Out, "Cancelled.\n"), Is.EqualTo(2), "Esc and Ctrl+C each cancelled a question");
            Assert.That(Out, Does.Not.Contain("Stopped."));
            Assert.That(Out.Contains('\u001b'), Is.False, "TERM=dumb: not one escape sequence (an ordinal check)");
            Assert.That(Out, Does.EndWith("The input ended, so the interactive console ended.\n"));
            string Saved = File.ReadAllText(Email);
            Assert.That(Saved.Contains("smtpPassword: '" + New + "'") || Saved.Contains("smtpPassword: " + New + "\n"), Is.True, "the new password was saved");
            Assert.That(File.ReadAllText(Email + ".bak").Contains(Old), Is.False, "D111: the replaced password is not in the backup");
            Assert.That(File.ReadAllText(Email + ".bak"), Does.Contain("smtpUsername: someone"));
        }

        // v0.4.0's phase 7a (D123): Settings > Web UI settings on a real pseudo-terminal: Ctrl+C at a switch's question
        // cancels it, the password's switch turned off, Save after y asks the form's one confirmation (D81), Esc there writes
        // nothing, Don't save writes nothing, its first choice saves through the shared form; the web UI's password record is
        // never read, shown or changed, and no web host is started
        [Test]
        public void Interactive_OnATerminal_TheWebForm_AsksItsOneConfirmation_AndSavesThroughTheSharedForm()
        {
            string Record = "WebRecord-pty-" + Guid.NewGuid().ToString("N");
            using ConsoleProcess Console = OnTerminal();
            Directory.CreateDirectory(Console.Settings);
            File.WriteAllText(Path.Join(Console.Settings, "General.yaml"), "outputTo: Console\n");
            string Web = Path.Join(Console.Settings, "Web.yaml");
            const string WebText = "# my web settings\npasswordProtection: true\nnetworkListening: true\n";
            File.WriteAllText(Web, WebText);
            string PasswordRecord = Path.Join(Console.Settings, "Web.password");
            File.WriteAllText(PasswordRecord, Record);
            DateTime RecordTime = File.GetLastWriteTimeUtc(PasswordRecord);
            string Told() => Console.Out.Replace(Record, "[record]");
            //the form's clean choices (six; since phase 9, D125, no longer the main menu's prompt); its edited choices (eight; the
            //main menu's prompt too from phase 10 to phase 11, D127, which gave the main menu nine)
            const string Clean = "Choose a number from 1 to 6: ";
            const string Edited = "Choose a number from 1 to 8: ";
            const string Confirm = "Choose a number from 1 to 2: ";

            Console.StartOnTerminal(new[] { "--interactive" });
            Assert.That(Console.WaitFor(Choose), Is.True, Told());
            Console.Type("3\r");
            Assert.That(Console.WaitFor("Choose a number from 1 to 3: "), Is.True, Told());
            Console.Type("2\r");
            Assert.That(Console.WaitFor(Clean), Is.True, Told());
            Console.Type("1\r");
            Assert.That(Console.WaitFor("Require a password? [Y/n]: "), Is.True, Told());
            Console.Type("\u0003");
            Assert.That(Console.WaitFor(Clean, 2), Is.True, Told());
            Console.Type("1\r");
            Assert.That(Console.WaitFor("Require a password? [Y/n]: ", 2), Is.True, Told());
            Console.Type("n\r");
            Assert.That(Console.WaitFor(Edited), Is.True, Told());
            Console.Type("6\r");
            Assert.That(Console.WaitFor("Save Web.yaml now? [y/N]: "), Is.True, Told());
            Console.Type("y\r");
            Assert.That(Console.WaitFor(Confirm), Is.True, Told());
            Console.Type("\u001b");
            Assert.That(Console.WaitFor(Edited, 2), Is.True, Told());
            Assert.That(File.ReadAllText(Web), Is.EqualTo(WebText), "Esc at the confirmation writes nothing");
            Console.Type("6\r");
            Assert.That(Console.WaitFor("Save Web.yaml now? [y/N]: ", 2), Is.True, Told());
            Console.Type("y\r");
            Assert.That(Console.WaitFor(Confirm, 2), Is.True, Told());
            Console.Type("2\r");
            Assert.That(Console.WaitFor(Edited, 3), Is.True, Told());
            Assert.That(File.ReadAllText(Web), Is.EqualTo(WebText), "Don't save writes nothing");
            Console.Type("6\r");
            Assert.That(Console.WaitFor("Save Web.yaml now? [y/N]: ", 3), Is.True, Told());
            Console.Type("y\r");
            Assert.That(Console.WaitFor(Confirm, 3), Is.True, Told());
            Console.Type("1\r");
            Assert.That(Console.WaitFor("Info: Saved Web.yaml."), Is.True, Told());
            Assert.That(Console.WaitFor(Clean, 3), Is.True, Told());
            Console.Type("\u0004");
            int Code = Console.Exit();

            string Out = Told().Replace("\r\n", "\n");
            Assert.That(Code, Is.Zero, Out);
            Assert.That(Console.Out.Contains(Record) || Console.Err.Contains(Record), Is.False, "the web UI's password record is never shown");
            Assert.That(Out, Does.Contain("Main menu\n  1. Status\n  2. Notifications\n  3. Settings\n  4. Searches\n  5. Campgrounds\n  6. Results\n  7. Monitoring\n  8. Guided setup\n  9. Export and Import\n  10. Help\n  11. Exit\n"));
            Assert.That(Out, Does.Contain("Settings\n  1. General settings\n  2. Web UI settings\n  3. Back to the main menu\n"));
            Assert.That(Out, Does.Contain("Save without a password?\n"));
            Assert.That(Out, Does.Contain("  1. Save without a password, reachable from the network\n  2. Don't save\n"));
            Assert.That(ConsoleProcess.Occurrences(Out, "Cancelled.\n"), Is.EqualTo(2), "Ctrl+C at the switch and Esc at the confirmation");
            Assert.That(ConsoleProcess.Occurrences(Out, "Info: Nothing was saved. Your changes are still here.\n"), Is.EqualTo(2));
            Assert.That(Out, Does.Not.Contain("Stopped."));
            Assert.That(Out, Does.Not.Contain("Web UI: listening").And.Not.Contain("Web UI setup code"), "no web host was started, no setup code made");
            Assert.That(Out.Contains('\u001b'), Is.False, "TERM=dumb: not one escape sequence (an ordinal check)");
            Assert.That(Out, Does.EndWith("The input ended, so the interactive console ended.\n"));
            Assert.That(File.ReadAllText(Web), Is.EqualTo(WebText.Replace("passwordProtection: true", "passwordProtection: false")), "the confirmed save, through the shared form");
            Assert.That(File.ReadAllText(Web + ".bak"), Is.EqualTo(WebText));
            Assert.That(File.ReadAllText(PasswordRecord), Is.EqualTo(Record));
            Assert.That(File.GetLastWriteTimeUtc(PasswordRecord), Is.EqualTo(RecordTime), "the password record is the web UI's: never written");
            Assert.That(File.Exists(Path.Join(Console.Settings, "Web.keys")), Is.False, "no key ring: no web host");
        }

        // v0.4.0's phase 8 (D124): Searches on a real pseudo-terminal: the list (the shared form's line, the campground data
        // not prepared, so said and never opened), Ctrl+C at New search's name cancels it and creates nothing, Esc at a
        // field's question cancels it, a name typed with spaces around it goes to the form as typed, and Save after y writes
        // it through the shared form with the backup; nothing is searched, prepared or started
        [Test]
        public void Interactive_OnATerminal_Searches_CancelsAQuestion_AndSavesASearchThroughTheSharedForm()
        {
            using ConsoleProcess Console = OnTerminal();
            Directory.CreateDirectory(Console.Settings);
            File.WriteAllText(Path.Join(Console.Settings, "General.yaml"), "outputTo: Console\n");
            string Alpha = Path.Join(Console.Settings, "Alpha.yaml");
            const string AlphaText = "# my search\ndisplayName: First trip\nautoRun: true\ncampgroundID: '232447'\ntotalHumans: 2\nsearchBy: DaysOut\nsearchValue: 7\n" +
                "showMonday: true\nshowTuesday: true\nshowWednesday: true\nshowThursday: true\nshowFriday: true\nshowSaturday: true\nshowSunday: true\nconsecutiveDays: 1\n";
            File.WriteAllText(Alpha, AlphaText);
            const string List = "Choose a number from 1 to 4: ";
            //TD-65 (D160): Stay at one campsite without moving is the form's twelfth field, so Save is choice 13
            const string Clean = "Choose a number from 1 to 14: ";
            const string Edited = "Choose a number from 1 to 16: ";

            Console.StartOnTerminal(new[] { "--interactive" });
            Assert.That(Console.WaitFor(Choose), Is.True, Console.Out);
            Console.Type("4\r");
            Assert.That(Console.WaitFor(List), Is.True, Console.Out);
            Console.Type("2\r");
            Assert.That(Console.WaitFor("New search file name (optional, Enter leaves it empty): "), Is.True, Console.Out);
            Console.Type("\u0003");
            Assert.That(Console.WaitFor(List, 2), Is.True, Console.Out);
            Console.Type("1\r");
            Assert.That(Console.WaitFor(Clean), Is.True, Console.Out);
            Console.Type("1\r");
            Assert.That(Console.WaitFor("New value (optional, Enter leaves it empty): "), Is.True, Console.Out);
            Console.Type("\u001b");
            Assert.That(Console.WaitFor(Clean, 2), Is.True, Console.Out);
            Console.Type("1\r");
            Assert.That(Console.WaitFor("New value (optional, Enter leaves it empty): ", 2), Is.True, Console.Out);
            Console.Type("  Weekend trip  \r");
            Assert.That(Console.WaitFor(Edited), Is.True, Console.Out);
            Console.Type("13\r");
            Assert.That(Console.WaitFor("Save Alpha.yaml now? [y/N]: "), Is.True, Console.Out);
            Console.Type("y\r");
            Assert.That(Console.WaitFor("Info: Saved Alpha.yaml."), Is.True, Console.Out);
            Assert.That(Console.WaitFor(Clean, 3), Is.True, Console.Out);
            Console.Type("\u0004");
            int Code = Console.Exit();

            string Out = Console.Out.Replace("\r\n", "\n");
            Assert.That(Code, Is.Zero, Out);
            Assert.That(Out, Does.Contain("Main menu\n  1. Status\n  2. Notifications\n  3. Settings\n  4. Searches\n  5. Campgrounds\n  6. Results\n  7. Monitoring\n  8. Guided setup\n  9. Export and Import\n  10. Help\n  11. Exit\n"));
            Assert.That(Out, Does.Contain("Search files\n  1. Alpha.yaml, First trip \u00B7 Enabled (autoRun) \u00B7 ID 232447, No problems\n  2. New search file\n  3. Look for changes on disk\n  4. Back to the main menu\n"));
            Assert.That(Out, Does.Contain("The campground data is not prepared yet"), "said, never prepared");
            Assert.That(ConsoleProcess.Occurrences(Out, "Cancelled.\n"), Is.EqualTo(2), "Ctrl+C at the name and Esc at the field each cancelled a question");
            Assert.That(Out, Does.Not.Contain("Stopped."));
            Assert.That(Out.Contains('\u001b'), Is.False, "TERM=dumb: not one escape sequence (an ordinal check)");
            Assert.That(Out, Does.EndWith("The input ended, so the interactive console ended.\n"));
            Assert.That(File.ReadAllText(Alpha), Is.EqualTo(AlphaText.Replace("displayName: First trip", "displayName: '  Weekend trip  '")), "the name as typed, through the shared form");
            Assert.That(File.ReadAllText(Alpha + ".bak"), Is.EqualTo(AlphaText));
            Assert.That(Directory.GetFiles(Console.Settings).Select(Path.GetFileName).OrderBy(N => N, StringComparer.Ordinal),
                Is.EqualTo(new[] { "Alpha.yaml", "Alpha.yaml.bak", "General.yaml" }), "no new search, no database, no Camp.History, no lock");
            Assert.That(Directory.Exists(Console.Cache) && Directory.GetFileSystemEntries(Console.Cache).Length > 0, Is.False, "nothing searched");
        }

        // v0.4.0's phase 9 (D125): Campgrounds on a real pseudo-terminal without the campground data: the lookup says so and
        // opens nothing, the status reads only, and the refresh's confirmation is No by default (Enter) and cancelled by Esc
        // and Ctrl+C, so nothing is downloaded, prepared, created or started
        [Test]
        public void Interactive_OnATerminal_Campgrounds_LooksUpNothingWithoutData_AndItsRefreshIsNoByDefault()
        {
            using ConsoleProcess Console = OnTerminal();
            Directory.CreateDirectory(Console.Settings);
            Directory.CreateDirectory(Console.Cache);
            File.WriteAllText(Path.Join(Console.Settings, "General.yaml"), "outputTo: Console\nautoRefresh: false\n");
            List<string> Before = ConsoleProcess.Snapshot(Console.Root);
            const string Menu = "Choose a number from 1 to 4: ";
            const string Start = "Start the refresh now? [y/N]: ";

            Console.StartOnTerminal(new[] { "--interactive" });
            Assert.That(Console.WaitFor(Choose), Is.True, Console.Out);
            Console.Type("5\r");
            Assert.That(Console.WaitFor(Menu), Is.True, Console.Out);
            Console.Type("1\r");
            //the look-up is a screen of its own: what it said is read before Campgrounds is shown again
            Assert.That(Console.WaitFor(PressEnter), Is.True, Console.Out);
            Console.Type("\r");
            Assert.That(Console.WaitFor(Menu, 2), Is.True, Console.Out);
            Console.Type("2\r");
            Assert.That(Console.WaitFor(Menu, 3), Is.True, Console.Out);
            Console.Type("3\r");
            Assert.That(Console.WaitFor(Start), Is.True, Console.Out);
            Console.Type("\r");
            Assert.That(Console.WaitFor(Menu, 4), Is.True, Console.Out);
            Console.Type("3\r");
            Assert.That(Console.WaitFor(Start, 2), Is.True, Console.Out);
            Console.Type("\u001b");
            Assert.That(Console.WaitFor(Menu, 5), Is.True, Console.Out);
            Console.Type("3\r");
            Assert.That(Console.WaitFor(Start, 3), Is.True, Console.Out);
            Console.Type("\u0003");
            Assert.That(Console.WaitFor(Menu, 6), Is.True, Console.Out);
            Console.Type("\u001b");
            Assert.That(Console.WaitFor(Choose, 2), Is.True, Console.Out);
            Console.Type("\u0004");
            int Code = Console.Exit();

            string Out = Console.Out.Replace("\r\n", "\n");
            Assert.That(Code, Is.Zero, Out);
            Assert.That(Out, Does.Contain("Campgrounds and the campground data\n  1. Look up a campground\n  2. Campground data status\n  3. Refresh or install campground data\n  4. Back to the main menu\n"));
            //a sentence longer than the terminal's line is wrapped, its next lines indented: compared without the wrapping
            string Unwrapped = System.Text.RegularExpressions.Regex.Replace(Out, "\n +", " ");
            Assert.That(Unwrapped, Does.Contain("The campground data is not prepared yet, so there are no campgrounds to look up."));
            Assert.That(Out, Does.Contain("Campground data status (read only: nothing is changed)\n  Prepared: no: not prepared yet (nothing was opened)\n"));
            Assert.That(Unwrapped, Does.Contain("The campground data is not prepared yet, so the refresh installs the campground data it downloads."));
            Assert.That(ConsoleProcess.Occurrences(Out, "Nothing was started.\n"), Is.EqualTo(3), "Enter, Esc and Ctrl+C");
            Assert.That(Out, Does.Not.Contain("Stopped."));
            Assert.That(Out, Does.Not.Contain("Refreshing the campground data"), "nothing was started");
            Assert.That(Out.Contains('\u001b'), Is.False, "TERM=dumb: not one escape sequence (an ordinal check)");
            Assert.That(Out, Does.EndWith("The input ended, so the interactive console ended.\n"));
            Assert.That(ConsoleProcess.Snapshot(Console.Root), Is.EqualTo(Before), "no database, lock, download, cache or settings file created or changed");
        }

        // v0.4.0's phase 10 (D126): Results on a real pseudo-terminal, where no request may leave the process: the search
        // files listed with the shared row's words and their choice, Start without the cache folder starts nothing (the
        // console never creates it), Esc and Ctrl+C go back, Ctrl+D ends it; nothing is searched, created, changed or
        // started, and the search file is never written
        [Test]
        public void Interactive_OnATerminal_Results_ListsAndChoosesTheSearches_AndStartsNothingItCantStart()
        {
            using ConsoleProcess Console = OnTerminal();
            Directory.CreateDirectory(Console.Settings);
            File.WriteAllText(Path.Join(Console.Settings, "General.yaml"), "outputTo: Console\nautoRefresh: false\n");
            string Later = Path.Join(Console.Settings, "Later.yaml");
            const string LaterText = "displayName: Later trip\nautoRun: false\ncampgroundID: '232447'\ntotalHumans: 2\nsearchBy: DaysOut\nsearchValue: 7\n" +
                "showMonday: true\nshowTuesday: true\nshowWednesday: true\nshowThursday: true\nshowFriday: true\nshowSaturday: true\nshowSunday: true\nconsecutiveDays: 1\n";
            File.WriteAllText(Later, LaterText);
            List<string> Before = ConsoleProcess.Snapshot(Console.Root);
            const string Menu = "Choose a number from 1 to 6: ";

            Console.StartOnTerminal(new[] { "--interactive" });
            Assert.That(Console.WaitFor(Choose), Is.True, Console.Out);
            Console.Type("6\r");
            Assert.That(Console.WaitFor(Menu), Is.True, Console.Out);
            Console.Type("2\r");
            Assert.That(Console.WaitFor("The cache folder does not exist yet, so nothing can be searched here."), Is.True, Console.Out);
            Assert.That(Console.WaitFor(Menu, 2), Is.True, Console.Out);
            Console.Type("1\r");
            Assert.That(Console.WaitFor("Later trip (Later.yaml) is chosen."), Is.True, Console.Out);
            Assert.That(Console.WaitFor(Menu, 3), Is.True, Console.Out);
            Console.Type("2\r");
            Assert.That(Console.WaitFor("The cache folder does not exist yet, so nothing can be searched here.", 2), Is.True, Console.Out);
            Assert.That(Console.WaitFor(Menu, 4), Is.True, Console.Out);
            Console.Type("\u001b");
            Assert.That(Console.WaitFor(Choose, 2), Is.True, Console.Out);
            Console.Type("6\r");
            Assert.That(Console.WaitFor(Menu, 5), Is.True, Console.Out);
            Console.Type("\u0003");
            Assert.That(Console.WaitFor(Choose, 3), Is.True, Console.Out);
            Console.Type("\u0004");
            int Code = Console.Exit();

            string Out = Console.Out.Replace("\r\n", "\n");
            Assert.That(Code, Is.Zero, Out);
            //a sentence longer than the terminal's line is wrapped, its next lines indented: compared without the wrapping
            string Unwrapped = System.Text.RegularExpressions.Regex.Replace(Out, "\n +", " ");
            Assert.That(Out, Does.Contain("Results (nothing is searched until you choose Start search)\n"));
            Assert.That(Unwrapped, Does.Contain("1. Later trip [not chosen] · Later.yaml · Campground ID 232447 · Not enabled: runs when selected"),
                "the shared row's words; without the campground data the campground by its ID");
            Assert.That(Unwrapped, Does.Contain("1. Later trip [chosen] · Later.yaml"), "chosen as the shared row's rule allows");
            Assert.That(Unwrapped, Does.Contain("The campground data is not prepared yet, so a search can't prepare a campground's campsite details"), "said, never prepared");
            Assert.That(Out, Does.Contain("  2. Start search\n  3. Select enabled\n  4. Select all that can run\n  5. Clear selection\n  6. Back to the main menu\n"));
            Assert.That(Out, Does.Not.Contain("Stopped."));
            Assert.That(Out, Does.Not.Contain("Searching 1 search"), "nothing was searched");
            Assert.That(Out.Contains('\u001b'), Is.False, "TERM=dumb: not one escape sequence (an ordinal check)");
            Assert.That(Out, Does.EndWith("The input ended, so the interactive console ended.\n"));
            Assert.That(File.ReadAllText(Later), Is.EqualTo(LaterText), "choosing it never changes its autoRun");
            Assert.That(ConsoleProcess.Snapshot(Console.Root), Is.EqualTo(Before), "no cache folder, database, Camp.History, lock or settings file created or changed");
        }

        // v0.4.0's phase 11 (D127): Monitoring on a real pseudo-terminal, where no request may leave the process: the state in
        // the shared words, Start asked first (No by default: Enter), Start without the cache folder starts nothing (the
        // console never creates it), and with it the controller's refusal when General.yaml turns no monitoring on (said as
        // information), Esc back to the main menu, Exit without a question (nothing is on), exit code 0; nothing searched,
        // locked, created or changed
        [Test]
        public void Interactive_OnATerminal_Monitoring_AsksBeforeStart_AndAStartWithoutAMonitoringStartsNothing()
        {
            using ConsoleProcess Console = OnTerminal();
            Directory.CreateDirectory(Console.Settings);
            File.WriteAllText(Path.Join(Console.Settings, "General.yaml"), "outputTo: Console\nautoRefresh: false\n");
            const string Menu = "Choose a number from 1 to 3: ";
            const string Start = "Start the monitoring now? [y/N]: ";

            Console.StartOnTerminal(new[] { "--interactive" });
            Assert.That(Console.WaitFor(Choose), Is.True, Console.Out);
            Console.Type("7\r");
            Assert.That(Console.WaitFor(Menu), Is.True, Console.Out);
            Console.Type("1\r");
            Assert.That(Console.WaitFor(Start), Is.True, Console.Out);
            Console.Type("\r");
            Assert.That(Console.WaitFor(Menu, 2), Is.True, Console.Out);
            Console.Type("1\r");
            Assert.That(Console.WaitFor(Start, 2), Is.True, Console.Out);
            Console.Type("y\r");
            Assert.That(Console.WaitFor("The cache folder does not exist yet, so the monitoring can't start here."), Is.True, Console.Out);
            Assert.That(Console.WaitFor(Menu, 3), Is.True, Console.Out);
            Directory.CreateDirectory(Console.Cache);
            List<string> Before = ConsoleProcess.Snapshot(Console.Root);
            Console.Type("1\r");
            Assert.That(Console.WaitFor(Start, 3), Is.True, Console.Out);
            Console.Type("y\r");
            Assert.That(Console.WaitFor("Status: Not running: the last start did not start it."), Is.True, Console.Out);
            Assert.That(Console.WaitFor(Menu, 4), Is.True, Console.Out);
            Console.Type("\u001b");
            Assert.That(Console.WaitFor(Choose, 2), Is.True, Console.Out);
            Console.Type("11\r");
            int Code = Console.Exit();

            string Out = Console.Out.Replace("\r\n", "\n");
            Assert.That(Code, Is.Zero, Out);
            string Unwrapped = System.Text.RegularExpressions.Regex.Replace(Out, "\n +", " ");
            Assert.That(Out, Does.Contain("Monitoring (nothing starts or stops until you choose it)\n"));
            Assert.That(Out, Does.Contain("  Status: Not running.\n"));
            Assert.That(Out, Does.Contain("Start and stop\n  1. Start\n  2. Show the latest status\n  3. Back to the main menu\n"));
            Assert.That(Unwrapped, Does.Contain("Info: "), "no monitoring turned on: information, not an error");
            Assert.That(ConsoleProcess.Occurrences(Out, "Nothing was started.\n"), Is.EqualTo(1), "Enter: No");
            Assert.That(Out, Does.Not.Contain("The monitoring is running").And.Not.Contain("Stopping the monitoring"), "Exit asks nothing: nothing is on");
            Assert.That(Out, Does.Not.Contain("Stopped."));
            Assert.That(Out.Contains('\u001b'), Is.False, "TERM=dumb: not one escape sequence (an ordinal check)");
            Assert.That(ConsoleProcess.Snapshot(Console.Root), Is.EqualTo(Before), "no lock, database, Camp.History, cache or settings file created or changed");
        }

        // D130 (PT1's console findings): on a fresh computer the guided setup offers to create the settings folder, creates
        // it only after a y, by the first start's own preparation (the folders, General.yaml, Email.yaml and the bundled
        // campground data: nothing else, no search), and goes on into its first step; the main menu itself created nothing
        [Test]
        public void Interactive_OnATerminal_GuidedSetup_CreatesTheSettingsFolderAfterAYes_AndGoesOnIntoItsFirstStep()
        {
            using ConsoleProcess Console = OnTerminal();

            Console.StartOnTerminal(new[] { "--interactive" });
            Assert.That(Console.WaitFor(Choose), Is.True, Console.Out);
            Assert.That(Directory.Exists(Console.Settings), Is.False, "the main menu creates nothing");
            Console.Type("8\r");
            Assert.That(Console.WaitFor("Create the settings folder now? [y/N]: "), Is.True, Console.Out);
            Console.Type("y\r");
            Assert.That(Console.WaitFor("Step 1 of 4: How you are notified"), Is.True, Console.Out);
            Assert.That(Console.WaitFor("Choose a number from 1 to ", 2), Is.True, Console.Out);
            Console.Type("\u001b");
            Assert.That(Console.WaitFor(PressEnter), Is.True, Console.Out);
            Console.Type("\r");
            Assert.That(Console.WaitFor(Choose, 2), Is.True, Console.Out);
            Console.Type("\u0004");
            int Code = Console.Exit();

            string Out = Console.Out.Replace("\r\n", "\n");
            Assert.That(Code, Is.Zero, Out);
            Assert.That(Out, Does.Contain("The settings folder was created. Guided setup goes on with the saved files."));
            Assert.That(Directory.GetFiles(Console.Settings).Select(Path.GetFileName).OrderBy(N => N, StringComparer.Ordinal),
                Is.EqualTo(new[] { "Email.yaml", "General.yaml", "RecreationDotOrg.db" }), "what a first start creates: no search, no Camp.History, no lock");
            Assert.That(Directory.Exists(Console.Cache), Is.True);
            Assert.That(File.ReadAllText(Path.Join(Console.Settings, "General.yaml")), Does.Contain("outputTo: Console").And.Contain("autoRefresh: false"));
            Assert.That(Out.Contains('\u001b'), Is.False, "TERM=dumb: no control sequence");
        }

        // D130: on a terminal that understands control sequences each new screen starts on a cleared screen (the visible
        // screen only, by the no-argument menu's own sequence) and the main menu shows the branding before its title
        [Test]
        public void Interactive_OnAnXtermTerminal_StartsEachNewScreenCleared_WithTheBrandingAtTheMainMenusTop()
        {
            using ConsoleProcess Console = OnTerminal();

            Console.StartOnTerminal(new[] { "--interactive" }, ("TERM", "xterm-256color"), ("NO_COLOR", "1"));
            Assert.That(Console.WaitFor(Choose), Is.True, Console.Out);
            Console.Type("1\r");
            Assert.That(Console.WaitFor(PressEnter), Is.True, Console.Out);
            Console.Type("\r");
            Assert.That(Console.WaitFor(Choose, 2), Is.True, Console.Out);
            Console.Type("11\r");
            int Code = Console.Exit();

            string Out = Console.Out.Replace("\r\n", "\n");
            Assert.That(Code, Is.Zero, Out);
            const string Clear = "\u001b[H\u001b[2J";
            //.NET's own keypad sequences on an xterm (application keypad on, and off at the end) are the runtime's, not Campertron's
            Out = Out.Replace("\u001b[?1h\u001b=", string.Empty).Replace("\u001b[?1l\u001b>", string.Empty);
            Assert.That(Out, Does.StartWith(Clear), "cleared before the first screen, nothing shown before it");
            Assert.That(Out.Split(Clear).Length - 1, Is.EqualTo(3), "the main menu, Status, the main menu again");
            string First = Out.Split(Clear)[1];
            Assert.That(First.IndexOf("Campertron interactive console", StringComparison.Ordinal), Is.GreaterThan(0));
            Assert.That(First.Substring(0, First.IndexOf("Campertron interactive console", StringComparison.Ordinal)),
                Does.Contain("  ____").Or.Contain("== CAMPERTRON ==").Or.StartWith("Campertron\n"), "the branding first");
            Assert.That(Out.Replace(Clear, string.Empty).Contains('\u001b'), Is.False, "NO_COLOR: no other control sequence");
            Assert.That(Directory.Exists(Console.Settings), Is.False, "nothing created");
        }

        // v0.4.0's phase 12 (D128): Guided setup on a real pseudo-terminal: it opens where the saved files say (step 1: nothing
        // is ready), the shared words, a method chosen leads to its form (Email.yaml's, with Save and continue where Save is),
        // Esc at the form leaves the guided setup (nothing changed: no question), the end of the input ends the console with 0;
        // nothing created, saved, sent or started
        [Test]
        public void Interactive_OnATerminal_GuidedSetup_OpensWhereTheFilesSay_AndEscLeavesIt_ChangingNothing()
        {
            using ConsoleProcess Console = OnTerminal();
            Directory.CreateDirectory(Console.Settings);
            File.WriteAllText(Path.Join(Console.Settings, "General.yaml"), "outputTo: Console\nautoRefresh: false\n");
            File.WriteAllText(Path.Join(Console.Settings, "Email.yaml"), "smtpServer: smtp.example.invalid\nsmtpPort: 587\nsendFromAddress: from@example.invalid\n");
            List<string> Before = ConsoleProcess.Snapshot(Console.Root);
            const string Methods = "Choose a number from 1 to 3: ";

            Console.StartOnTerminal(new[] { "--interactive" });
            Assert.That(Console.WaitFor(Choose), Is.True, Console.Out);
            Console.Type("8\r");
            Assert.That(Console.WaitFor(Methods), Is.True, Console.Out);
            Console.Type("1\r");
            Assert.That(Console.WaitFor(". Leave guided setup", 2), Is.True, Console.Out);
            Assert.That(Console.WaitFor("Choose a number from 1 to ", 3), Is.True, Console.Out);
            Console.Type("\u001b");
            Assert.That(Console.WaitFor("You left guided setup"), Is.True, Console.Out);
            Assert.That(Console.WaitFor(PressEnter), Is.True, Console.Out);
            Console.Type("\r");
            Assert.That(Console.WaitFor(Choose, 2), Is.True, Console.Out);
            Console.Type("\u0004");
            int Code = Console.Exit();

            string Out = Console.Out.Replace("\r\n", "\n");
            Assert.That(Code, Is.Zero, Out);
            Assert.That(Out, Does.Contain("Guided setup (nothing is saved, sent or started until you choose to)\n"));
            Assert.That(Out, Does.Contain("Step 1 of 4: How you are notified\n  Step 1 of 4: How you are notified (current step)\n"));
            Assert.That(Out, Does.Contain("How do you want to be told about new openings?\n  1. By email: "));
            Assert.That(Out, Does.Contain("Step 2 of 4: Email settings\n"));
            Assert.That(Out, Does.Contain(". Save and continue\n").And.Contain(". Back\n").And.Not.Contain(". Save\n"), "Save and continue stands where Save is");
            Assert.That(Out, Does.Not.Contain("Leave without saving"), "nothing was changed: no question");
            Assert.That(Out.Contains('\u001b'), Is.False, "TERM=dumb: not one escape sequence (an ordinal check)");
            Assert.That(Out, Does.EndWith("The input ended, so the interactive console ended.\n"));
            Assert.That(ConsoleProcess.Snapshot(Console.Root), Is.EqualTo(Before), "no settings, search, history, lock, database or cache file created or changed");
        }

        //since D166 also the start without arguments
        [TestCase("--interactive")]
        [TestCase("")]
        public void Interactive_OnATerminal_CtrlCAtTheMainMenu_StopsWith130(string Arguments)
        {
            using ConsoleProcess Console = OnTerminal();

            Console.StartOnTerminal(Split(Arguments));
            Assert.That(Console.WaitFor(Choose), Is.True, Console.Out);
            //TD-68 (§EA): the prompt is written a moment before the console starts reading keys (and only then reads Ctrl+C as a
            //key), so a Ctrl+C typed at once can reach the terminal as the process's signal (CI #385: "...: Stopped." without
            //the line break). The terminal echoes nothing itself (script's --echo never): a harmless visible key echoed back is
            //the console's own echo, so it is reading keys, Ctrl+C a key. "x" is no choice and has no Enter after it
            Console.Type("x");
            Assert.That(Console.WaitFor(Choose + "x"), Is.True, "the console read and echoed the harmless key: " + Console.Out);
            Console.Type("\u0003");
            int Code = Console.Exit();

            Assert.That(Code, Is.EqualTo(130), Console.Out);
            string Out = Console.Out.Replace("\r\n", "\n");
            Assert.That(Out, Does.EndWith(Choose + "x\nStopped.\n"), "Ctrl+C was read as a key: the line ends, then Stopped.");
            Assert.That(Out.Split("Main menu").Length - 1, Is.EqualTo(1), "the harmless key chose nothing: one main menu and no other screen");
            Assert.That(Directory.GetFileSystemEntries(Console.Data), Is.Empty);
        }

        public enum CtrlCAt
        {
            AMenuAsItShows,
            ALongPromptAsItBegins,
            AMarkedChoice,
            AfterADigit,
            AfterAWrongNumber,
            AYesNoQuestion,
            ATextQuestion,
            ASecretQuestion,
            APause
        }

        // D155 (Release dry run #190): Ctrl+C typed the moment a question below the main menu shows (no harmless key first: the
        // moment the console's Ctrl+C window was) cancels that question as Esc does (a pause goes on, as its Enter would), and the
        // console goes on: the screen before it again, then the end of the input ends it with 0. Never "Stopped.", never the
        // console's end, nothing written, the terminal (one that starts with its own echo on, as a person's) left exactly as the
        // console found it, no console process left. The unit tests' InteractiveQuestionCtrlCTests are the deterministic proof;
        // this is the real console on a real pseudo-terminal
        [TestCase(CtrlCAt.AMenuAsItShows)]
        [TestCase(CtrlCAt.ALongPromptAsItBegins)]
        [TestCase(CtrlCAt.AMarkedChoice)]
        [TestCase(CtrlCAt.AfterADigit)]
        [TestCase(CtrlCAt.AfterAWrongNumber)]
        [TestCase(CtrlCAt.AYesNoQuestion)]
        [TestCase(CtrlCAt.ATextQuestion)]
        [TestCase(CtrlCAt.ASecretQuestion)]
        [TestCase(CtrlCAt.APause)]
        public void Interactive_OnATerminal_CtrlCAsSoonAsAQuestionShows_CancelsIt_AndTheConsoleGoesOn(CtrlCAt At)
        {
            using ConsoleProcess Console = OnTerminal();
            Directory.CreateDirectory(Console.Settings);
            File.WriteAllText(Path.Join(Console.Settings, "General.yaml"), "outputTo: Console\nrefreshRidbDataDayInterval: 30\n");
            File.WriteAllText(Path.Join(Console.Settings, "Web.yaml"), "passwordProtection: true\nnetworkListening: true\n");
            File.WriteAllText(Path.Join(Console.Settings, "Email.yaml"), "smtpServer: smtp.example.invalid\nsmtpPort: 587\nsmtpUsername: someone\nsmtpPassword: stored-cnry\nsendFromAddress: from@example.invalid\nsendToAddressList:\n- to@example.invalid\n");
            List<string> Before = ConsoleProcess.Snapshot(Console.Settings);
            const string ThreeChoices = "Choose a number from 1 to 3: ";
            const string WebForm = "Choose a number from 1 to 6: ";

            //a long prompt on a narrow terminal: the yes/no question's prompt is wider than the terminal
            Console.StartOnTerminalThenSettings(new[] { "--interactive" }, At == CtrlCAt.ALongPromptAsItBegins ? 30 : 100, 40, ("TERM", "xterm-256color"), ("NO_COLOR", "1"));
            ReadingOnAnEchoingTerminal(Console, Choose);
            string BackTo;
            if (At == CtrlCAt.APause)
            {
                Console.Type("1\r");
                Assert.That(Console.WaitFor(InteractiveWording.PressEnter), Is.True, Console.Out);
                BackTo = Choose;
            }
            else if (At == CtrlCAt.ASecretQuestion)
            {
                Console.Type("2\r");
                Assert.That(Console.WaitFor("Choose a number from 1 to 6: "), Is.True, Console.Out);
                Console.Type("1\r");
                //the email form with a stored password (so its count is not the main menu's eleven): twelve choices, the sixth
                //the plain-text password's since v0.7.1's PR 4 (D204)
                Assert.That(Console.WaitFor("Choose a number from 1 to 12: "), Is.True, Console.Out);
                Console.Type("6\r");
                Assert.That(Console.WaitFor("New plain-text password" + InteractiveWording.SecretSuffix), Is.True, Console.Out);
                Assert.That(Console.Out, Does.Not.Contain("stored-cnry"));
                BackTo = "Choose a number from 1 to 12: ";
            }
            else
            {
                Console.Type("3\r");
                Assert.That(Console.WaitFor(ThreeChoices), Is.True, Console.Out);
                BackTo = Choose;
                switch (At)
                {
                    case CtrlCAt.AMarkedChoice:
                        //since D166 the first choice is marked at once; Down moves the mark (the first written unmarked)
                        Assert.That(Console.WaitFor("\r> 1. General settings"), Is.True, Console.Out);
                        Console.Type(Down);
                        Assert.That(Console.WaitFor("\r  1. General settings"), Is.True, Console.Out);
                        break;
                    case CtrlCAt.AfterADigit:
                        Console.Type("2");
                        //since D166 the first choice's mark is written between the question and the typed digit
                        Assert.That(Console.WaitUntil(O => LastAnswer(O, ThreeChoices).StartsWith("2", StringComparison.Ordinal)), Is.True, Console.Out);
                        break;
                    case CtrlCAt.AfterAWrongNumber:
                        Console.Type("9\r");
                        Assert.That(Console.WaitFor(ThreeChoices, 2), Is.True, "the problem said, the question again: " + Console.Out);
                        break;
                    case CtrlCAt.ATextQuestion:
                    {
                        Console.Type("1\r");
                        Assert.That(Console.WaitFor("Choose a number from 1 to ", 3), Is.True, Console.Out);
                        string Shown = Console.Out;
                        var Item = System.Text.RegularExpressions.Regex.Match(Shown, @"(?m)^\s+(\d+)\. Change Refresh interval \(days\)");
                        Assert.That(Item.Success, Is.True, Shown);
                        BackTo = System.Text.RegularExpressions.Regex.Matches(Shown, @"Choose a number from 1 to (\d+): ").Last().Value;
                        Console.Type(Item.Groups[1].Value + "\r");
                        Assert.That(Console.WaitFor("New value" + InteractiveWording.OptionalSuffix), Is.True, Console.Out);
                        break;
                    }
                    case CtrlCAt.AYesNoQuestion:
                    case CtrlCAt.ALongPromptAsItBegins:
                        Console.Type("2\r");
                        Assert.That(Console.WaitFor(WebForm), Is.True, Console.Out);
                        Console.Type("1\r");
                        //the long prompt: Ctrl+C as soon as its beginning shows (the form's own lines name the field too, never
                        //with the question's mark)
                        Assert.That(Console.WaitFor(At == CtrlCAt.ALongPromptAsItBegins ? "Require a password?" : "Require a password? [Y/n]: "), Is.True, Console.Out);
                        BackTo = WebForm;
                        break;
                }
            }
            int Times = ConsoleProcess.Occurrences(Console.Out, BackTo) + 1;
            Console.Type("\u0003");
            Assert.That(Console.WaitFor(BackTo, Times), Is.True, "the question cancelled, the screen before it again: " + Console.Out);
            Console.Type("\u0004");
            Assert.That(Console.WaitFor("CONSOLE-EXIT="), Is.True, "the console ended: " + Console.Out);
            Assert.That(Console.WaitFor("icanon", 2), Is.True, Console.Out);
            Console.Exit();

            Assert.That(ExitLine(Console.Out), Is.EqualTo("CONSOLE-EXIT=0"), "the end of the input ends it: " + Console.Out);
            Assert.That(Console.Out + Console.Err, Does.Not.Contain("Stopped."), "never the console's end at a question");
            Assert.That(System.Text.RegularExpressions.Regex.Replace(Console.Out, @"\s+", " "), Does.Contain("The input ended, so the interactive console ended."), "wrapped on a narrow terminal");
            string Settings = SettingsBefore(Console.Out);
            Assert.That(HasWord(Settings, "icanon") && HasWord(Settings, "echo") && HasWord(Settings, "isig"), Is.True, "a terminal as a person's starts: " + Settings);
            Assert.That(SettingsAfter(Console.Out), Is.EqualTo(Settings), "the terminal left exactly as the console found it, Ctrl+C its interrupt again");
            Assert.That(Console.ConsolePid(), Is.Null, "no console left");
            Assert.That(ConsoleProcess.Snapshot(Console.Settings), Is.EqualTo(Before), "nothing written");
        }

        //since D166 also the start without arguments
        [TestCase("--interactive")]
        [TestCase("")]
        public void Interactive_OnATerminal_EscAtTheMainMenu_HasNothingToCancel_ThenCtrlDEndsItWith0(string Arguments)
        {
            using ConsoleProcess Console = OnTerminal();

            Console.StartOnTerminal(Split(Arguments));
            Assert.That(Console.WaitFor(Choose), Is.True, Console.Out);
            Console.Type("\u001b");
            Assert.That(Console.WaitFor("There is nothing to cancel here. Choose Exit to leave."), Is.True, Console.Out);
            Assert.That(Console.WaitFor(Choose, 2), Is.True, Console.Out);
            Console.Type("x");
            Assert.That(Console.WaitFor(Choose + "x"), Is.True, Console.Out);
            Console.Type("\u0004");
            Assert.That(Console.WaitFor("The input ended", 1, 2), Is.False, "Ctrl+D on a line with text is ignored");
            Console.Type("\u007f");
            Assert.That(Console.WaitFor(Choose + "x\b \b"), Is.True, Console.Out);
            Console.Type("\u0004");
            int Code = Console.Exit();

            Assert.That(Code, Is.Zero, Console.Out);
            Assert.That(Console.Out.Replace("\r\n", "\n"), Does.EndWith(Choose + "x\b \b\nThe input ended, so the interactive console ended.\n"));
        }

        // ---- v0.4.0's phase 17 (D136): Export and Import on a real pseudo-terminal ----

        // waits for Text (Times times), answering each "Press Enter to continue." that comes before it with Enter, then types Keys
        private static void Answer(ConsoleProcess Console, ref int Pages, string Text, string Keys, int Times = 1, Func<string>? Told = null)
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
                    Assert.Fail("not shown (" + Times + "): " + Text + " | " + (Told?.Invoke() ?? Console.Out));
                }
                Thread.Sleep(25);
            }
            Console.Type(Keys);
        }

        private static void TransferSender(ConsoleProcess Console, string Password, string Topic)
        {
            Directory.CreateDirectory(Console.Settings);
            File.WriteAllText(Path.Join(Console.Settings, "General.yaml"), "# the sender\noutputTo: Console\nrefreshRidbDataDayInterval: 30\nautoRefresh: false\n");
            File.WriteAllText(Path.Join(Console.Settings, "Email.yaml"), "smtpServer: mail.example.invalid\nsmtpPort: 587\nsmtpUsername: there\nsmtpPassword: " + Password + "\nsendFromAddress: from@example.invalid\nsendToAddressList:\n- to@example.invalid\n");
            File.WriteAllText(Path.Join(Console.Settings, "Ntfy.yaml"), "enabled: true\nserver: https://ntfy.example.invalid\ntopic: " + Topic + "\n");
            File.WriteAllText(Path.Join(Console.Settings, "Trip.yaml"), "# a trip\ndisplayName: Trip\nautoRun: false\ncampgroundID: '232447'\n");
        }

        [System.Runtime.Versioning.UnsupportedOSPlatform("windows")]
        private static void TransferReceiver(ConsoleProcess Console, string Password)
        {
            Directory.CreateDirectory(Console.Settings);
            File.WriteAllText(Path.Join(Console.Settings, "General.yaml"), "# the receiver\noutputTo: Console\nrefreshRidbDataDayInterval: 14\nautoRefresh: true\n");
            File.WriteAllText(Path.Join(Console.Settings, "Email.yaml"), "smtpServer: old.example.invalid\nsmtpPort: 25\nsmtpPassword: " + Password + "\n");
            File.SetUnixFileMode(Path.Join(Console.Settings, "Email.yaml"), UnixFileMode.UserRead | UnixFileMode.UserWrite);
            File.WriteAllText(Path.Join(Console.Settings, "Here.yaml"), "displayName: Here\nautoRun: false\n");
        }

        // a plain export of the default choices, then its import into another settings folder, both through the menus' numbers
        // and Enter; TERM=dumb: no escape sequence; no secret of either computer is ever written to the terminal
        [Test]
        [System.Runtime.Versioning.UnsupportedOSPlatform("windows")]
        public void Interactive_OnATerminal_ExportAndImport_APlainPackage_FromOneSettingsFolderToAnother()
        {
            string Password = "PwPlain-pty-" + Guid.NewGuid().ToString("N");
            string Topic = "topicpty" + Guid.NewGuid().ToString("N").Substring(0, 16);
            string Theirs = "PwReceiver-pty-" + Guid.NewGuid().ToString("N");
            using ConsoleProcess Sender = OnTerminal();
            using ConsoleProcess Receiver = OnTerminal();
            TransferSender(Sender, Password, Topic);
            TransferReceiver(Receiver, Theirs);
            string Package = Path.Join(Sender.Work, "settings.package");
            List<string> SenderBefore = ConsoleProcess.Snapshot(Sender.Settings);
            int Pages = 0;

            Sender.StartOnTerminal(new[] { "--interactive" });
            Answer(Sender, ref Pages, Choose, "9\r");
            Answer(Sender, ref Pages, "  2. Import settings", "1\r");
            Answer(Sender, ref Pages, "Choose a number from 1 to 9: ", "8\r");
            Answer(Sender, ref Pages, "Settings package file to write: ", Package + "\r");
            Answer(Sender, ref Pages, "Write the settings package now? [y/N]: ", "y\r");
            Answer(Sender, ref Pages, "  2. Import settings", "5\r", 2);
            Answer(Sender, ref Pages, Choose, "11\r", 2);
            Assert.That(Sender.Exit(60), Is.Zero, Sender.Out);
            string Out = Sender.Out.Replace("\r\n", "\n");
            Assert.That(Out, Does.Contain("Main menu\n  1. Status\n  2. Notifications\n  3. Settings\n  4. Searches\n  5. Campgrounds\n  6. Results\n  7. Monitoring\n  8. Guided setup\n  9. Export and Import\n  10. Help\n  11. Exit\n"));
            //since v0.4.0's phase 22 (D150) Beam's send and receive are its third and fourth choices
            Assert.That(Out, Does.Contain("Export or import\n  1. Export settings\n  2. Import settings\n  3. Send settings by Beam\n  4. Receive settings by Beam\n  5. Back to the main menu\n"));
            Assert.That(Out, Does.Contain("  5. SECRET the SMTP password: left out\n  6. SECRET ntfy's access token: not available\n  7. SECRET ntfy's topic: left out\n"));
            Assert.That(Joined(Out), Does.Contain("Info: The settings package was written and read back: it holds 4 settings and search files, not encrypted."));
            Assert.That(File.Exists(Package) && File.GetUnixFileMode(Package) == (UnixFileMode.UserRead | UnixFileMode.UserWrite), Is.True, "written, owner-only");
            Assert.That(ConsoleProcess.Snapshot(Sender.Settings), Is.EqualTo(SenderBefore), "the export changed no setting");
            Assert.That(Directory.GetFiles(Sender.Work).Select(Path.GetFileName), Is.EqualTo(new[] { "settings.package" }), "no temporary file left");

            Pages = 0;
            Receiver.StartOnTerminal(new[] { "--interactive" });
            Answer(Receiver, ref Pages, Choose, "9\r");
            Answer(Receiver, ref Pages, "  2. Import settings", "2\r");
            Answer(Receiver, ref Pages, "Settings package file to import: ", Package + "\r");
            Answer(Receiver, ref Pages, "  5. Show what the import would change", "5\r");
            Answer(Receiver, ref Pages, "  1. Apply the import", "1\r");
            Answer(Receiver, ref Pages, "Apply this import to the settings folder now? [y/N]: ", "y\r");
            Answer(Receiver, ref Pages, "  2. Import settings", "5\r", 2);
            Answer(Receiver, ref Pages, Choose, "11\r", 2);
            Assert.That(Receiver.Exit(60), Is.Zero, Receiver.Out);
            string In = Receiver.Out.Replace("\r\n", "\n");
            Assert.That(In, Does.Contain("What the import would change\nThe settings package:\n"));
            Assert.That(In, Does.Contain("  Trip.yaml will be created.\n"));
            Assert.That(Joined(In), Does.Contain("This computer's other search files are not changed, and the import deletes nothing."));
            Assert.That(In, Does.Contain("Info: The import was applied.\n"));
            Assert.That(File.ReadAllText(Path.Join(Receiver.Settings, "Trip.yaml")), Does.StartWith("# a trip\n"));
            Assert.That(File.ReadAllText(Path.Join(Receiver.Settings, "Here.yaml")), Is.EqualTo("displayName: Here\nautoRun: false\n"), "never deleted");
            Assert.That(File.ReadAllText(Path.Join(Receiver.Settings, "Email.yaml")), Does.Contain("mail.example.invalid").And.Contain(Theirs), "this computer's password kept");
            Assert.That(Directory.Exists(Path.Join(Receiver.Settings, "Campertron.transfer.backup")), Is.True);
            foreach (string Text in new[] { Sender.Out, Sender.Err, Receiver.Out, Receiver.Err })
            {
                Assert.That(Text.Contains(Password) || Text.Contains(Topic) || Text.Contains(Theirs), Is.False, "no secret on either terminal");
                Assert.That(Text.Contains('\u001b'), Is.False, "TERM=dumb: not one escape sequence (an ordinal check)");
            }
            Assert.That(File.Exists(Path.Join(Receiver.Settings, "Camp.History")) || File.Exists(Path.Join(Receiver.Settings, "Campertron.monitoring.lock")), Is.False, "no monitoring");
        }

        // an encrypted package (the SMTP password chosen): the passphrase typed twice without one character written back, two that
        // differ refused, a wrong one refused at import in one sentence, and the password imported into Campertron's own file;
        // TERM=xterm-256color: each new screen cleared
        [Test]
        [System.Runtime.Versioning.UnsupportedOSPlatform("windows")]
        public void Interactive_OnATerminal_ExportAndImport_AnEncryptedPackage_HidesThePassphrase_AndRefusesAWrongOne()
        {
            string Password = "PwSecret-pty-" + Guid.NewGuid().ToString("N");
            string Topic = "topicpty" + Guid.NewGuid().ToString("N").Substring(0, 16);
            string Passphrase = "Pass-pty-" + Guid.NewGuid().ToString("N");
            string Wrong = "Wrong-pty-" + Guid.NewGuid().ToString("N");
            using ConsoleProcess Sender = OnTerminal();
            using ConsoleProcess Receiver = OnTerminal();
            TransferSender(Sender, Password, Topic);
            TransferReceiver(Receiver, "PwReceiver-pty-" + Guid.NewGuid().ToString("N"));
            string Package = Path.Join(Sender.Work, "encrypted.package");
            string Told(ConsoleProcess C) => C.Out.Replace(Password, "[pw]").Replace(Passphrase, "[pass]").Replace(Wrong, "[wrong]");
            int Pages = 0;

            Sender.StartOnTerminal(new[] { "--interactive" }, ("TERM", "xterm-256color"));
            Answer(Sender, ref Pages, Choose, "9\r");
            Answer(Sender, ref Pages, "  2. Import settings", "1\r");
            Answer(Sender, ref Pages, "Choose a number from 1 to 9: ", "5\r");
            Answer(Sender, ref Pages, "SECRET the SMTP password: included", "8\r");
            Answer(Sender, ref Pages, "Settings package file to write: ", Package + "\r");
            Answer(Sender, ref Pages, "Passphrase for the package (not shown as you type): ", Passphrase + "\r");
            Answer(Sender, ref Pages, "The same passphrase again (not shown as you type): ", Wrong + "\r");
            Answer(Sender, ref Pages, "Passphrase for the package (not shown as you type): ", Passphrase + "\r", 2);
            Answer(Sender, ref Pages, "The same passphrase again (not shown as you type): ", Passphrase + "\r", 2);
            Answer(Sender, ref Pages, "Write the settings package now? [y/N]: ", "y\r");
            Answer(Sender, ref Pages, "  2. Import settings", "5\r", 2);
            Answer(Sender, ref Pages, Choose, "11\r", 2);
            Assert.That(Sender.Exit(60), Is.Zero, Told(Sender));
            string Out = Told(Sender).Replace("\r\n", "\n");
            Assert.That(Joined(Out), Does.Contain("Error: The two passphrases are not the same, so nothing was written. Type the passphrase again."));
            Assert.That(Out, Does.Contain("Passphrase for the package (not shown as you type): \n"), "only the line break is written back");
            Assert.That(Joined(Out), Does.Contain("it holds 4 settings and search files and 1 secret, encrypted with your passphrase."));
            Assert.That(Out, Does.Contain("\u001b[H\u001b[2J"), "xterm: a new screen cleared");

            Pages = 0;
            Receiver.StartOnTerminal(new[] { "--interactive" }, ("TERM", "xterm-256color"));
            Answer(Receiver, ref Pages, Choose, "9\r");
            Answer(Receiver, ref Pages, "  2. Import settings", "2\r");
            Answer(Receiver, ref Pages, "Settings package file to import: ", Package + "\r");
            Answer(Receiver, ref Pages, "Passphrase of the package (not shown as you type): ", Wrong + "\r");
            Answer(Receiver, ref Pages, "Passphrase of the package (not shown as you type): ", Passphrase + "\r", 2);
            Answer(Receiver, ref Pages, "  6. Show what the import would change", "6\r");
            Answer(Receiver, ref Pages, "  1. Apply the import", "1\r");
            Answer(Receiver, ref Pages, "Apply this import to the settings folder now? [y/N]: ", "y\r");
            Answer(Receiver, ref Pages, "  2. Import settings", "5\r", 2);
            Answer(Receiver, ref Pages, Choose, "11\r", 2);
            Assert.That(Receiver.Exit(60), Is.Zero, Told(Receiver));
            string In = Told(Receiver).Replace("\r\n", "\n");
            Assert.That(ConsoleProcess.Occurrences(Joined(In), "Error: The passphrase is wrong, or the package was changed or damaged."), Is.EqualTo(1));
            Assert.That(In, Does.Contain("  5. SECRET the SMTP password: included\n"));
            Assert.That(In, Does.Contain("Info: The import was applied."));
            string PasswordFile = Directory.GetFiles(Receiver.Settings).Single(F => Path.GetFileName(F).StartsWith("Email.password.", StringComparison.Ordinal));
            Assert.That(File.ReadAllText(PasswordFile), Is.EqualTo(Password));
            Assert.That(File.GetUnixFileMode(PasswordFile), Is.EqualTo(UnixFileMode.UserRead | UnixFileMode.UserWrite));
            foreach (string Text in new[] { Sender.Out, Sender.Err, Receiver.Out, Receiver.Err })
            {
                Assert.That(Text.Contains(Password) || Text.Contains(Topic) || Text.Contains(Passphrase) || Text.Contains(Wrong), Is.False, "no secret and no passphrase on a terminal");
            }
            Assert.That(TransferBytesHold(File.ReadAllBytes(Package), Password) || TransferBytesHold(File.ReadAllBytes(Package), Passphrase), Is.False, "the package is encrypted");
        }

        // the terminal's text with the lines it wrapped joined again (a sentence is said whole, the terminal breaks it)
        private static string Joined(string Out) => string.Join(" ", Lines(Out).Select(L => L.Trim()));

        private static bool TransferBytesHold(byte[] Bytes, string Value) => System.Text.Encoding.UTF8.GetString(Bytes).Contains(Value, StringComparison.Ordinal);

        // Esc and Ctrl+C at a question, No at the export's confirmation and the end of the input at the import's write nothing
        [Test]
        public void Interactive_OnATerminal_ExportAndImport_EscCtrlCNoAndCtrlD_WriteNothing()
        {
            using ConsoleProcess Console = OnTerminal();
            TransferSender(Console, "PwCancel-pty-" + Guid.NewGuid().ToString("N"), "topiccancel" + Guid.NewGuid().ToString("N").Substring(0, 12));
            string Package = Path.Join(Console.Work, "settings.package");
            List<string> Before = ConsoleProcess.Snapshot(Console.Root);
            int Pages = 0;

            Console.StartOnTerminal(new[] { "--interactive" });
            Answer(Console, ref Pages, Choose, "9\r");
            Answer(Console, ref Pages, "  2. Import settings", "1\r");
            Answer(Console, ref Pages, "Choose a number from 1 to 9: ", "8\r");
            Answer(Console, ref Pages, "Settings package file to write: ", "\u001b");
            //TD-68: a harmless visible key, echoed back, before Ctrl+C, so Ctrl+C is read as a key
            Answer(Console, ref Pages, "Choose a number from 1 to 9: ", "8\r", 2);
            Answer(Console, ref Pages, "Settings package file to write: ", "x", 2);
            Answer(Console, ref Pages, "Settings package file to write: x", "\u0003");
            Answer(Console, ref Pages, "Choose a number from 1 to 9: ", "8\r", 3);
            Answer(Console, ref Pages, "Settings package file to write: ", Package + "\r", 3);
            Answer(Console, ref Pages, "Write the settings package now? [y/N]: ", "\r");
            Answer(Console, ref Pages, "Choose a number from 1 to 9: ", "9\r", 4);
            Answer(Console, ref Pages, "  2. Import settings", "2\r", 2);
            File.WriteAllText(Path.Join(Console.Work, "other.package"), "not a package");
            Answer(Console, ref Pages, "Settings package file to import: ", Path.Join(Console.Work, "other.package") + "\r");
            Answer(Console, ref Pages, "Settings package file to import: ", "\u0004", 2);
            int Code = Console.Exit(60);

            string Out = Console.Out.Replace("\r\n", "\n");
            Assert.That(Code, Is.Zero, Out);
            Assert.That(ConsoleProcess.Occurrences(Out, "Cancelled.\n"), Is.EqualTo(0), "a question's Esc and Ctrl+C go back to the choices");
            Assert.That(Out, Does.Contain("Info: Nothing was written.\n"));
            Assert.That(Joined(Out), Does.Contain("Error: This file is not a Campertron settings package."));
            Assert.That(Out, Does.Not.Contain("Stopped."));
            Assert.That(Out, Does.EndWith("The input ended, so the interactive console ended.\n"));
            File.Delete(Path.Join(Console.Work, "other.package"));
            Assert.That(ConsoleProcess.Snapshot(Console.Root), Is.EqualTo(Before), "nothing written anywhere");
        }

        // a stale preview refused in the real process (a file changed after the preview), the import applied after a new preview,
        // and an earlier secret file of Campertron's that can't be proven unneeded kept with the core's one warning
        [Test]
        [System.Runtime.Versioning.UnsupportedOSPlatform("windows")]
        public void Interactive_OnATerminal_Import_RefusesAStalePreview_AndSaysItsCleanupWarning()
        {
            string Password = "PwStale-pty-" + Guid.NewGuid().ToString("N");
            string Passphrase = "Pass-stale-" + Guid.NewGuid().ToString("N");
            using ConsoleProcess Sender = OnTerminal();
            using ConsoleProcess Receiver = OnTerminal();
            TransferSender(Sender, Password, "topicstale" + Guid.NewGuid().ToString("N").Substring(0, 12));
            TransferReceiver(Receiver, "PwReceiver-pty-" + Guid.NewGuid().ToString("N"));
            string Package = Path.Join(Sender.Work, "encrypted.package");
            int Pages = 0;
            Sender.StartOnTerminal(new[] { "--interactive" });
            Answer(Sender, ref Pages, Choose, "9\r");
            Answer(Sender, ref Pages, "  2. Import settings", "1\r");
            Answer(Sender, ref Pages, "Choose a number from 1 to 9: ", "5\r");
            Answer(Sender, ref Pages, "SECRET the SMTP password: included", "8\r");
            Answer(Sender, ref Pages, "Settings package file to write: ", Package + "\r");
            Answer(Sender, ref Pages, "Passphrase for the package (not shown as you type): ", Passphrase + "\r");
            Answer(Sender, ref Pages, "The same passphrase again (not shown as you type): ", Passphrase + "\r");
            Answer(Sender, ref Pages, "Write the settings package now? [y/N]: ", "y\r");
            Answer(Sender, ref Pages, "  2. Import settings", "\u0004", 2);
            Assert.That(Sender.Exit(60), Is.Zero);

            Pages = 0;
            Receiver.StartOnTerminal(new[] { "--interactive" });
            Answer(Receiver, ref Pages, Choose, "9\r");
            Answer(Receiver, ref Pages, "  2. Import settings", "2\r");
            Answer(Receiver, ref Pages, "Settings package file to import: ", Package + "\r");
            Answer(Receiver, ref Pages, "Passphrase of the package (not shown as you type): ", Passphrase + "\r");
            Answer(Receiver, ref Pages, "  6. Show what the import would change", "6\r");
            Answer(Receiver, ref Pages, "  1. Apply the import", "1\r");
            Answer(Receiver, ref Pages, "Apply this import to the settings folder now? [y/N]: ", "y\r");
            Answer(Receiver, ref Pages, "  2. Import settings", "2\r", 2);
            string First = Directory.GetFiles(Receiver.Settings).Single(F => Path.GetFileName(F).StartsWith("Email.password.", StringComparison.Ordinal));
            File.SetUnixFileMode(First, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead);
            Answer(Receiver, ref Pages, "Settings package file to import: ", Package + "\r", 2);
            Answer(Receiver, ref Pages, "Passphrase of the package (not shown as you type): ", Passphrase + "\r", 2);
            Answer(Receiver, ref Pages, "  6. Show what the import would change", "6\r", 2);
            Answer(Receiver, ref Pages, "  1. Apply the import", "1\r", 2);
            Answer(Receiver, ref Pages, "Apply this import to the settings folder now? [y/N]: ", string.Empty, 2);
            File.AppendAllText(Path.Join(Receiver.Settings, "General.yaml"), "# changed after the preview\n");
            Receiver.Type("y\r");
            Answer(Receiver, ref Pages, "Error: The settings changed since this preview was made", string.Empty);
            Answer(Receiver, ref Pages, "  6. Show what the import would change", "6\r", 3);
            Answer(Receiver, ref Pages, "  1. Apply the import", "1\r", 3);
            Answer(Receiver, ref Pages, "Apply this import to the settings folder now? [y/N]: ", "y\r", 3);
            Answer(Receiver, ref Pages, "  2. Import settings", "\u0004", 3);
            Assert.That(Receiver.Exit(60), Is.Zero, Receiver.Out);
            string In = Receiver.Out.Replace("\r\n", "\n");
            Assert.That(ConsoleProcess.Occurrences(In, "Info: The import was applied.\n"), Is.EqualTo(2));
            Assert.That(Joined(In), Does.Contain("Warning: An earlier secret file of Campertron's was left in the settings folder"));
            Assert.That(File.Exists(First), Is.True);
            Assert.That(Receiver.Out.Contains(Password) || Receiver.Out.Contains(Passphrase) || Sender.Out.Contains(Password) || Sender.Out.Contains(Passphrase), Is.False);
        }

        // a terminal of 40 columns without TERM: the sentences wrapped at its width, the compact branding, no escape sequence
        [Test]
        public void Interactive_OnANarrowTerminal_WithoutTerm_ExportWrapsItsLines()
        {
            using ConsoleProcess Console = OnTerminal();
            TransferSender(Console, "PwNarrow-pty-" + Guid.NewGuid().ToString("N"), "topicnarrow" + Guid.NewGuid().ToString("N").Substring(0, 12));
            string Package = Path.Join(Console.Work, "p");
            int Pages = 0;

            Console.StartOnTerminal(new[] { "--interactive" }, 40, ("TERM", null));
            Answer(Console, ref Pages, Choose, "9\r");
            Answer(Console, ref Pages, "  2. Import settings", "1\r");
            Answer(Console, ref Pages, "Choose a number from 1 to 9: ", "8\r");
            Answer(Console, ref Pages, "Settings package file to write: ", Package + "\r");
            Answer(Console, ref Pages, "Write the settings package now? [y/N]: ", "y\r");
            Answer(Console, ref Pages, "  2. Import settings", "\u0004", 2);
            Assert.That(Console.Exit(60), Is.Zero, Console.Out);

            string[] Lines = Console.Out.Replace("\r\n", "\n").Split('\n');
            Assert.That(Lines, Does.Contain("== CAMPERTRON =="), "the compact branding at 40 columns");
            List<string> Said = Lines.Where(L => !L.Contains(Console.Root) && !L.Contains(": ") || L.StartsWith("  ", StringComparison.Ordinal) && !L.Contains(Console.Root)).Where(L => !L.Contains("[y/N]")).ToList();
            Assert.That(Said.Where(L => L.Length > 40), Is.Empty, "every sentence wrapped at the terminal's width");
            Assert.That(Lines.Count(L => L.StartsWith("Export writes the saved", StringComparison.Ordinal)), Is.GreaterThanOrEqualTo(1));
            Assert.That(Lines.Any(L => L.StartsWith("Export writes the saved settings files", StringComparison.Ordinal) && L.EndsWith("on this one). Only what is saved is exported: an unsaved change never is.", StringComparison.Ordinal)), Is.False, "the explanation is not on one line");
            Assert.That(Console.Out.Contains('\u001b'), Is.False, "no TERM: no escape sequence");
            Assert.That(File.Exists(Package), Is.True);
        }

        // the terminal closes (script(1) killed, its pseudo-terminal gone) at the export's confirmation: the console ends, no
        // process is left, and nothing was written
        [Test]
        public void Interactive_OnATerminal_ThatCloses_DuringExport_LeavesNoProcessAndWritesNothing()
        {
            using ConsoleProcess Console = OnTerminal();
            TransferSender(Console, "PwClose-pty-" + Guid.NewGuid().ToString("N"), "topicclose" + Guid.NewGuid().ToString("N").Substring(0, 12));
            string Package = Path.Join(Console.Work, "settings.package");
            List<string> Before = ConsoleProcess.Snapshot(Console.Root);
            int Pages = 0;

            Console.StartOnTerminal(new[] { "--interactive" });
            Answer(Console, ref Pages, Choose, "9\r");
            Answer(Console, ref Pages, "  2. Import settings", "1\r");
            Answer(Console, ref Pages, "Choose a number from 1 to 9: ", "8\r");
            Answer(Console, ref Pages, "Settings package file to write: ", Package + "\r");
            Answer(Console, ref Pages, "Write the settings package now? [y/N]: ", string.Empty);
            var Children = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("pgrep", "-P " + Console.Process.Id) { RedirectStandardOutput = true })!;
            string ChildText = Children.StandardOutput.ReadToEnd();
            Children.WaitForExit();
            int Child = int.Parse(ChildText.Trim().Split('\n')[0], System.Globalization.CultureInfo.InvariantCulture);
            Console.Process.Kill();
            Assert.That(SpinWait.SpinUntil(() => !Directory.Exists("/proc/" + Child), TimeSpan.FromSeconds(30)), Is.True, "the console ended when its terminal closed");
            Assert.That(File.Exists(Package), Is.False);
            Assert.That(ConsoleProcess.Snapshot(Console.Root), Is.EqualTo(Before), "nothing written, no temporary file");
        }
    

        // ---- v0.4.0's phase 19a (D141): the console's dual navigation on a real pseudo-terminal ----

        private const string Down = "\u001b[B";
        private const string Up = "\u001b[A";
        // a mark's write: up to the choice's row, the row, down again, back to the answer's column (color, if any, inside)
        private const string MarkWrite = "\u001b\\[\\d+A\r(?:\u001b\\[[0-9;]*m)*(?<row>[^\u001b]*)(?:\u001b\\[[0-9;]*m)*\u001b\\[\\d+B\u001b\\[\\d+G";
        private const string Clear = "\u001b[H\u001b[2J";

        // the console reads keys now: a harmless key echoed back, then rubbed out (TD-68: a key typed before the read begins
        // could reach the terminal's own handling). Since D166 a menu that starts on its first choice writes its mark right
        // after the question, before the key's echo: the output is judged without the marks' writes
        private static void Reading(ConsoleProcess Console, string Question, int Times = 1)
        {
            Assert.That(Console.WaitFor(Question, Times), Is.True, Console.Out);
            Console.Type("x");
            Assert.That(Console.WaitUntil(O => LastAnswer(O, Question).StartsWith("x", StringComparison.Ordinal)), Is.True, "the console reads keys: " + Console.Out);
            Console.Type("\u007f");
            Assert.That(Console.WaitUntil(O => LastAnswer(O, Question).StartsWith("x\b \b", StringComparison.Ordinal)), Is.True, Console.Out);
        }

        // the output without each mark's write (D166: the first choice's mark comes between a question and its answer)
        private static string Unmarked(string Out) => System.Text.RegularExpressions.Regex.Replace(Out, MarkWrite, string.Empty);

        // what follows the question's last showing, the marks' writes taken out
        private static string LastAnswer(string Out, string Question)
        {
            string U = Unmarked(Out);
            int At = U.LastIndexOf(Question, StringComparison.Ordinal);
            return At < 0 ? string.Empty : U.Substring(At + Question.Length);
        }

        // the same on a terminal that starts with its own echo on (StartOnTerminalThenSettings): a key typed in the moment between
        // the prompt and the console's first read (TD-68's moment) is echoed by the terminal as well as by the console, so "x"
        // may show twice before its rub-out (CI #427: "…: xx\b \b"). The console still reads it once; that it reads keys is
        // shown by the arrows' mark after this
        private static void ReadingOnAnEchoingTerminal(ConsoleProcess Console, string Question)
        {
            Assert.That(Console.WaitFor(Question), Is.True, Console.Out);
            Console.Type("x");
            Assert.That(Console.WaitUntil(O => Unmarked(O).Contains(Question + "x", StringComparison.Ordinal)), Is.True, Console.Out);
            Console.Type("\u007f");
            Assert.That(Console.WaitFor("x\b \b"), Is.True, Console.Out);
        }

        // the output as a terminal ends up showing it: .NET's own keypad sequences and each mark's write taken out
        private static string Shown(string Out) => System.Text.RegularExpressions.Regex.Replace(
            Out.Replace("\r\n", "\n").Replace("\u001b[?1h\u001b=", string.Empty).Replace("\u001b[?1l\u001b>", string.Empty), MarkWrite, string.Empty).Replace("x\b \b", string.Empty);

        private static List<string> Marked(string Out) => System.Text.RegularExpressions.Regex.Matches(Out, MarkWrite).Select(M => M.Groups["row"].Value).ToList();

        [Test]
        public void Interactive_OnAnXterm_TheArrowsMarkAChoice_AndEnterTakesIt_AsItsNumberWould_WithoutColor()
        {
            using ConsoleProcess Console = OnTerminal();

            Console.StartOnTerminal(new[] { "--interactive" }, 100, ("TERM", "xterm-256color"), ("NO_COLOR", "1"));
            Reading(Console, Choose);
            //since D166 the main menu shows Status marked at once; Down moves to Notifications
            Assert.That(Console.WaitFor("\r> 1. Status"), Is.True, Console.Out);
            Console.Type(Down);
            Assert.That(Console.WaitFor("\r> 2. Notifications"), Is.True, Console.Out);
            Console.Type("\r");
            Assert.That(Console.WaitFor("Notifications (nothing is saved"), Is.True, Console.Out);
            Console.Type("\u001b");
            Reading(Console, Choose, 2);
            //back at the main menu, Status marked again; Up there stays on it, and ten presses of Down reach Exit
            Assert.That(Console.WaitFor("\r> 1. Status", 2), Is.True, Console.Out);
            Console.Type(Up + string.Concat(Enumerable.Repeat(Down, 10)));
            Assert.That(Console.WaitFor("\r> 11. Exit"), Is.True, Console.Out);
            Console.Type("\r");
            int Code = Console.Exit();

            Assert.That(Code, Is.Zero, Console.Out);
            string Out = Console.Out;
            List<string> Rows = Marked(Out);
            Assert.That(Rows.Take(4), Is.EqualTo(new[] { "> 1. Status", "  1. Status", "> 2. Notifications", "> 1. Status" }), "the rows marked and unmarked, in order");
            Assert.That(Rows.Count, Is.EqualTo(24), "Up at Status wrote nothing; each Down unmarked one row and marked the next");
            Assert.That(Rows.Last(), Is.EqualTo("> 11. Exit"));
            string S = Shown(Out);
            Assert.That(S, Does.Contain(Choose + "2\n"), "the transcript reads as a typed 2");
            Assert.That(S, Does.Contain(Choose + "11\n"));
            Assert.That(System.Text.RegularExpressions.Regex.Replace(S, @"\s+", " "), Does.Contain(InteractiveWording.ArrowsIntroduction));
            Assert.That(S.Replace(Clear, string.Empty).Contains('\u001b'), Is.False, "NO_COLOR: the clear and the marks are the only control sequences");
            Assert.That(Directory.Exists(Console.Settings), Is.False, "nothing created by choosing");
        }

        [Test]
        public void Interactive_OnAnXterm_WithColor_TheMarkedRowIsColored_AndTheMarkerStillShowsIt()
        {
            using ConsoleProcess Console = OnTerminal();

            Console.StartOnTerminal(new[] { "--interactive" }, 100, ("TERM", "xterm-256color"));
            Reading(Console, Choose);
            Console.Type(Down);
            Assert.That(Console.WaitFor("2. Notifications"), Is.True, Console.Out);
            Console.Type(Up);
            Assert.That(Console.WaitUntil(O => System.Text.RegularExpressions.Regex.Matches(O, MarkWrite).Count == 5), Is.True, Console.Out);
            Console.Type("11\r");
            int Code = Console.Exit();

            Assert.That(Code, Is.Zero, Console.Out);
            var Rows = System.Text.RegularExpressions.Regex.Matches(Console.Out, MarkWrite).Select(M => M.Value).ToList();
            Assert.That(Rows.Count, Is.EqualTo(5), "Status marked at once (D166), unmarked, Notifications marked, unmarked, Status marked");
            Assert.That(Rows.Where(R => R.Contains("> ", StringComparison.Ordinal)).All(R => R.Contains("\u001b[3", StringComparison.Ordinal) || R.Contains("\u001b[9", StringComparison.Ordinal)), Is.True,
                "each marked row in the heading color: " + string.Join(" | ", Rows));
            Assert.That(Rows.Where(R => R.Contains("\r  ", StringComparison.Ordinal)).Any(R => R.Contains("m", StringComparison.Ordinal) && R.Contains("\u001b[3", StringComparison.Ordinal)), Is.False, "an unmarked row without color");
        }

        [TestCase("dumb")]
        [TestCase(null)]
        public void Interactive_OnATerminalThatCantShowAMark_TheArrowsDoNothing_NoControlSequence_TheNumbersWork(string? Term)
        {
            using ConsoleProcess Console = OnTerminal();

            Console.StartOnTerminal(new[] { "--interactive" }, 100, ("TERM", Term));
            Reading(Console, Choose);
            Console.Type(Down + Down + "\r");
            Assert.That(Console.WaitFor(InteractiveWording.NoChoice(11)), Is.True, "the arrows chose nothing: " + Console.Out);
            Reading(Console, Choose, 2);
            Console.Type("11\r");
            int Code = Console.Exit();

            Assert.That(Code, Is.Zero, Console.Out);
            Assert.That(Console.Out.Contains('\u001b'), Is.False, "not one escape sequence (an ordinal check)");
            Assert.That(Console.Out, Does.Not.Contain("Up and Down arrows"));
        }

        [TestCase("vt100")]
        [TestCase("screen-256color")]
        [TestCase("xterm")]
        public void Interactive_OnOtherTerminalsThatUnderstandControlSequences_TheArrowsWorkToo(string Term)
        {
            using ConsoleProcess Console = OnTerminal();

            Console.StartOnTerminal(new[] { "--interactive" }, 80, ("TERM", Term), ("NO_COLOR", "1"));
            Reading(Console, Choose);
            //since D166 Status is marked as soon as the menu shows: Enter alone takes it
            Assert.That(Console.WaitFor("\r> 1. Status"), Is.True, Console.Out);
            Console.Type("\r");
            Assert.That(Console.WaitFor("Status (read only"), Is.True, Console.Out);
            Assert.That(Console.WaitFor(PressEnter), Is.True, Console.Out);
            Console.Type("\r");
            Reading(Console, Choose, 2);
            Console.Type("11\r");

            Assert.That(Console.Exit(), Is.Zero, Console.Out);
            Assert.That(Shown(Console.Out), Does.Contain(Choose + "1\n"));
        }

        [Test]
        public void Interactive_OnAFortyColumnTerminal_TheArrowsMarkWithoutBreakingAnyLine()
        {
            using ConsoleProcess Console = OnTerminal();

            Console.StartOnTerminal(new[] { "--interactive" }, 40, ("TERM", "xterm-256color"), ("NO_COLOR", "1"));
            Reading(Console, Choose);
            //since D166 each menu starts on its first choice: eight presses of Down reach the ninth, four the fifth
            Console.Type(string.Concat(Enumerable.Repeat(Down, 8)));
            Assert.That(Console.WaitFor("\r> 9. Export and Import"), Is.True, Console.Out);
            Console.Type("\r");
            Reading(Console, "Choose a number from 1 to 5: ");
            Console.Type(string.Concat(Enumerable.Repeat(Down, 4)));
            Assert.That(Console.WaitFor("\r> 5. Back to the main menu"), Is.True, Console.Out);
            Console.Type("\r");
            Reading(Console, Choose, 2);
            Console.Type("11\r");

            Assert.That(Console.Exit(), Is.Zero, Console.Out);
            string S = Shown(Console.Out).Replace(Clear, string.Empty);
            Assert.That(S.Contains('\u001b'), Is.False);
            Assert.That(Lines(S).Where(L => L.Length > 40), Is.Empty, "no line wider than the terminal");
            Assert.That(S, Does.Contain("Choose a number from 1 to 5: 5\n"));
        }

        // the key by its name, not its character: a case whose arguments hold a control character is left out of every filtered
        // run (dotnet test --filter, NUnit.Where), so it would run only in a run of everything
        [TestCase("Ctrl+C", 130, "Stopped.")]
        [TestCase("Ctrl+D", 0, "The input ended, so the interactive console ended.")]
        public void Interactive_AKeyThatEndsTheConsole_AfterAMark_EndsItAsBefore_AndLeavesTheTerminalAsItFoundIt(string KeyName, int Expected, string Words)
        {
            string Key = KeyName == "Ctrl+C" ? "\u0003" : "\u0004";
            using ConsoleProcess Console = OnTerminal();

            Console.StartOnTerminalThenSettings(new[] { "--interactive" }, 100, 40, ("TERM", "xterm-256color"), ("NO_COLOR", "1"));
            ReadingOnAnEchoingTerminal(Console, Choose);
            Console.Type(Down);
            Assert.That(Console.WaitFor("\r> 2. Notifications"), Is.True, Console.Out);
            Console.Type(Key);
            Assert.That(Console.WaitFor("CONSOLE-EXIT=" + Expected), Is.True, Console.Out);
            Assert.That(Console.WaitFor("icanon", 2), Is.True, Console.Out);
            Console.Exit();

            string Out = Console.Out;
            Assert.That(Out, Does.Contain(Words));
            string Before = SettingsBefore(Out);
            Assert.That(HasWord(Before, "icanon") && HasWord(Before, "echo"), Is.True, "a terminal as a person's starts, line editing and echo on: " + Before);
            Assert.That(SettingsAfter(Out), Is.EqualTo(Before), "the terminal left exactly as the console found it");
            Assert.That(Console.ConsolePid(), Is.Null, "no console left");
        }

        // the terminal's settings the shell wrote before the console started, and after it ended (from "CONSOLE-EXIT=" on, without
        // that line), as words: StartOnTerminalThenSettings' output
        private static string SettingsBefore(string Out)
        {
            string Before = Out.Substring(0, Out.IndexOf(ConsoleProcess.SettingsBeforeEnd, StringComparison.Ordinal));
            return string.Join(" ", Before.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        }

        private static string SettingsAfter(string Out)
        {
            string From = Out.Substring(Out.IndexOf("CONSOLE-EXIT=", StringComparison.Ordinal));
            From = System.Text.RegularExpressions.Regex.Replace(From.Replace("\r", string.Empty), @"^CONSOLE-EXIT=\d+\n", string.Empty);
            return string.Join(" ", From.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        }

        // the shell's line with the console's exit code (128 + the signal's number when a signal ended it)
        private static string ExitLine(string Out) =>
            System.Text.RegularExpressions.Regex.Match(Out, @"CONSOLE-EXIT=\d+").Value;

        private static bool HasWord(string Settings, string Word) => System.Text.RegularExpressions.Regex.IsMatch(Settings, @"(^|\s)" + Word + @"(\s|$)");

        // TD-72 (D142): SIGTERM, and SIGHUP sent while the terminal stays, end the console while it reads a key (the terminal in the
        // read's mode, observed from outside before the signal, WaitUntilReadingAKey), with or without a mark: the process ends by
        // the signal (the shell sees 128 + its number, as before) and leaves the terminal's settings exactly as they were before the
        // console started (on a terminal that starts with its own echo on, as a person's). Before TD-72's correction the kernel
        // ended the process at once and the terminal stayed without line editing and echo. The signal is named, never a raw value
        //since D166 the console's start without arguments on a terminal is the interactive console: the same cases without
        //arguments; Mark: the mark moved from the first choice (marked at once) to the second
        [TestCase("--interactive", "SIGTERM", false, 143)]
        [TestCase("--interactive", "SIGTERM", true, 143)]
        [TestCase("--interactive", "SIGHUP", false, 129)]
        [TestCase("--interactive", "SIGHUP", true, 129)]
        [TestCase("", "SIGTERM", false, 143)]
        [TestCase("", "SIGTERM", true, 143)]
        [TestCase("", "SIGHUP", false, 129)]
        [TestCase("", "SIGHUP", true, 129)]
        public void Interactive_ASignalThatEndsTheConsole_WhileItReadsAKey_LeavesTheTerminalExactlyAsItWas(string Arguments, string SignalName, bool Mark, int Expected)
        {
            using ConsoleProcess Console = OnTerminal();
            Console.StartOnTerminalThenSettings(Split(Arguments), 100, 40, ("TERM", "xterm-256color"), ("NO_COLOR", "1"));
            ReadingOnAnEchoingTerminal(Console, Choose);
            Assert.That(Console.WaitFor("\r> 1. Status"), Is.True, Console.Out);
            if (Mark)
            {
                Console.Type(Down);
                Assert.That(Console.WaitFor("\r> 2. Notifications"), Is.True, Console.Out);
            }
            Assert.That(Console.WaitUntilReadingAKey(), Is.True, "the console reads a key: " + Console.TerminalSettingsNow());

            Console.Signal(SignalName.Substring(3));
            Assert.That(Console.WaitFor("CONSOLE-EXIT="), Is.True, "the console ended: " + Console.Out);
            Assert.That(Console.WaitFor("icanon", 2), Is.True, Console.Out);
            Console.Exit();

            string Before = SettingsBefore(Console.Out);
            Assert.That(HasWord(Before, "icanon") && HasWord(Before, "echo"), Is.True, "a terminal as a person's starts: " + Before);
            Assert.That(SettingsAfter(Console.Out), Is.EqualTo(Before), "the terminal left exactly as the console found it");
            Assert.That(ExitLine(Console.Out), Is.EqualTo("CONSOLE-EXIT=" + Expected), "ended by the signal, as before");
            Assert.That(Console.ConsolePid(), Is.Null, "no console left");
            Assert.That(Directory.Exists(Console.Settings), Is.False, "nothing created");
        }

        // a signal before the console has read anything (its title written, its first read not yet begun or just begun): whatever
        // the moment, the terminal is never left otherwise than it was
        [TestCase("--interactive", "SIGTERM", 143)]
        [TestCase("--interactive", "SIGHUP", 129)]
        [TestCase("", "SIGTERM", 143)]
        [TestCase("", "SIGHUP", 129)]
        public void Interactive_ASignalBeforeTheFirstRead_LeavesTheTerminalAsItWas(string Arguments, string SignalName, int Expected)
        {
            using ConsoleProcess Console = OnTerminal();
            Console.StartOnTerminalThenSettings(Split(Arguments), 100, 40, ("TERM", "xterm-256color"), ("NO_COLOR", "1"));
            Assert.That(Console.WaitFor(InteractiveWording.Title), Is.True, Console.Out);

            Console.Signal(SignalName.Substring(3));
            Assert.That(Console.WaitFor("CONSOLE-EXIT="), Is.True, "the console ended: " + Console.Out);
            Assert.That(Console.WaitFor("icanon", 2), Is.True, Console.Out);
            Console.Exit();

            Assert.That(SettingsAfter(Console.Out), Is.EqualTo(SettingsBefore(Console.Out)));
            Assert.That(ExitLine(Console.Out), Is.EqualTo("CONSOLE-EXIT=" + Expected));
            Assert.That(Console.ConsolePid(), Is.Null, "no console left");
        }

        // TD-72 (D142) in the classic start too (without arguments until D166, --classic since): its menu (ER-21, unchanged) reads
        // keys with the cursor hidden; SIGTERM and SIGHUP at it now leave the terminal's settings as they were and the cursor
        // shown again (its last hide followed by a show), as the menu's own Exit always did. A first start in this test's own
        // data folder (the data prepared there, outputTo Console); the menu's cursor-position queries answered as a terminal
        // answers them
        [TestCase("SIGTERM", 143)]
        [TestCase("SIGHUP", 129)]
        public void Classic_ASignalAtTheMenu_LeavesTheTerminalAsItWas_AndTheCursorShown(string SignalName, int Expected)
        {
            using ConsoleProcess Console = OnTerminal();
            Console.StartOnTerminalThenSettings(new[] { "--classic" }, 100, 40, ("TERM", "xterm-256color"), ("NO_COLOR", "1"));
            const string Query = "\u001b[6n";
            int Answered = 0;
            var Watch = Stopwatch.StartNew();
            while (!Console.Out.Contains("Exit", StringComparison.Ordinal) && Watch.Elapsed < TimeSpan.FromSeconds(120))
            {
                if (Console.WaitFor(Query, Answered + 1, 1))
                {
                    Answered++;
                    Console.Type("\u001b[1;1R");
                }
            }
            Assert.That(Console.WaitFor("Exit", 1, 60), Is.True, Console.Out);
            Assert.That(Console.WaitUntilReadingAKey(60), Is.True, "the menu reads a key");
            Assert.That(Console.Out, Does.Contain("\u001b[?25l"), "the menu hid the cursor");

            Console.Signal(SignalName.Substring(3));
            Assert.That(Console.WaitFor("CONSOLE-EXIT="), Is.True, "the menu ended: " + Console.Out);
            Assert.That(Console.WaitFor("icanon", 2), Is.True, Console.Out);
            Console.Exit();

            string Out = Console.Out;
            Assert.That(SettingsAfter(Out), Is.EqualTo(SettingsBefore(Out)), "the terminal left exactly as the menu found it");
            Assert.That(ExitLine(Out), Is.EqualTo("CONSOLE-EXIT=" + Expected), "ended by the signal, as before");
            Assert.That(Out.LastIndexOf("\u001b[?25h", StringComparison.Ordinal), Is.GreaterThan(Out.LastIndexOf("\u001b[?25l", StringComparison.Ordinal)), "the cursor shown again");
            Assert.That(Console.ConsolePid(), Is.Null, "no console left");
        }

        [Test]
        public void Interactive_AHangUp_AfterAMark_EndsTheConsole_NoProcessIsLeft()
        {
            using ConsoleProcess Console = OnTerminal();

            Console.StartOnTerminal(new[] { "--interactive" }, 100, ("TERM", "xterm-256color"), ("NO_COLOR", "1"));
            Reading(Console, Choose);
            Console.Type(Down);
            Assert.That(Console.WaitFor("\r> 2. Notifications"), Is.True, Console.Out);
            int? Pid = Console.ConsolePid();
            Assert.That(Pid, Is.Not.Null);
            //the terminal goes away: script, the terminal's other end, is killed
            Console.KillTerminal();
            var Watch = System.Diagnostics.Stopwatch.StartNew();
            while (Console.ConsolePid() != null && Watch.Elapsed < TimeSpan.FromSeconds(20))
            {
                Thread.Sleep(100);
            }
            Assert.That(Console.ConsolePid(), Is.Null, "the console ended with its terminal");
            Assert.That(Directory.Exists(Console.Settings), Is.False);
        }
    }
}
