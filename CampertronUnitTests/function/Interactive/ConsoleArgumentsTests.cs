using CampertronLibrary.function.Base;
using CampertronLibrary.function.Interactive;

namespace CampertronUnitTests.function.Interactive
{
    // CampertronConsole's own arguments (ConsoleArguments; v0.4.0's phase 6, D115, D121; since D166 --classic, --monitor and
    // the start's route): --interactive, --classic, --monitor and --help, each a whole command line; every other argument is still ignored, so the
    // start is the one without arguments. Parse decides from the arguments alone; Route then decides a start from two facts
    // Program.Main gives it (a terminal, a container), and nothing else: no file or folder takes part in either.
    [NonParallelizable]
    public class ConsoleArgumentsTests
    {
        private ConsoleUi.Capabilities OriginalCapabilities = null!;
        private TextWriter OriginalOut = null!;
        private TextWriter OriginalError = null!;
        private StringWriter Out = null!;
        private StringWriter Err = null!;

        [SetUp]
        public void Setup()
        {
            OriginalCapabilities = ConsoleUi.Current;
            OriginalOut = Console.Out;
            OriginalError = Console.Error;
            Out = new StringWriter();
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
        }

        [Test]
        public void NoArguments_IsTheStart()
        {
            Assert.That(ConsoleArguments.Parse(Array.Empty<string>()).Command, Is.EqualTo(ConsoleCommand.Start));
            Assert.That(ConsoleArguments.Parse(null).Command, Is.EqualTo(ConsoleCommand.Start));
            Assert.That(ConsoleArguments.Parse(Array.Empty<string>()).Error, Is.Null);
        }

        [TestCase("anything")]
        [TestCase("-h")]
        [TestCase("/?")]
        [TestCase("-interactive")]
        [TestCase("--Interactive")]
        [TestCase("--INTERACTIVE")]
        [TestCase("--HELP")]
        [TestCase("interactive")]
        [TestCase("--interactiveX")]
        [TestCase("--Classic")]
        [TestCase("-classic")]
        [TestCase("classic")]
        [TestCase("--classicX")]
        [TestCase("--Monitor")]
        [TestCase("-monitor")]
        [TestCase("monitor")]
        [TestCase("--monitorX")]
        [TestCase("--monitoring")]
        [TestCase("--version", "extra")]
        [TestCase("one", "two", "three")]
        [TestCase("")]
        public void ArgumentsTheConsoleDoesNotRead_AreStillIgnored(params string[] Arguments)
        {
            ConsoleArguments Parsed = ConsoleArguments.Parse(Arguments);

            Assert.That(Parsed.Command, Is.EqualTo(ConsoleCommand.Start), "the start without arguments (D115; its route D166's)");
            Assert.That(Parsed.Error, Is.Null);
        }

        [Test]
        public void Interactive_AloneOpensTheInteractiveConsole()
        {
            ConsoleArguments Parsed = ConsoleArguments.Parse(new[] { "--interactive" });

            Assert.That(Parsed.Command, Is.EqualTo(ConsoleCommand.Interactive));
            Assert.That(Parsed.Error, Is.Null);
        }

        [Test]
        public void Classic_AloneStartsTheClassicConsole()
        {
            ConsoleArguments Parsed = ConsoleArguments.Parse(new[] { "--classic" });

            Assert.That(Parsed.Command, Is.EqualTo(ConsoleCommand.Classic));
            Assert.That(Parsed.Error, Is.Null);
        }

        [Test]
        public void Monitor_AloneStartsTheMonitoring()
        {
            ConsoleArguments Parsed = ConsoleArguments.Parse(new[] { "--monitor" });

            Assert.That(Parsed.Command, Is.EqualTo(ConsoleCommand.Monitor));
            Assert.That(Parsed.Error, Is.Null);
        }

        [Test]
        public void Help_AloneShowsTheHelp()
        {
            ConsoleArguments Parsed = ConsoleArguments.Parse(new[] { "--help" });

            Assert.That(Parsed.Command, Is.EqualTo(ConsoleCommand.Help));
            Assert.That(Parsed.Error, Is.Null);
        }

        [TestCase("--interactive", "--interactive")]
        [TestCase("--interactive", "extra")]
        [TestCase("extra", "--interactive")]
        [TestCase("--interactive", "--version")]
        [TestCase("--version", "--interactive")]
        [TestCase("--interactive", "--help")]
        [TestCase("--help", "--interactive")]
        [TestCase("--interactive=yes")]
        [TestCase("--interactive=")]
        [TestCase("--interactive", "--classic")]
        [TestCase("--classic", "--interactive")]
        [TestCase("--interactive", "--monitor")]
        [TestCase("--monitor", "--interactive")]
        public void Interactive_WithAValueOrAnotherArgument_IsRefused(params string[] Arguments)
        {
            ConsoleArguments Parsed = ConsoleArguments.Parse(Arguments);

            Assert.That(Parsed.Command, Is.EqualTo(ConsoleCommand.Refused));
            Assert.That(Parsed.Error, Is.EqualTo("--interactive opens the interactive console and takes no value and no other argument."));
        }

        [TestCase("--classic", "--classic")]
        [TestCase("--classic", "extra")]
        [TestCase("extra", "--classic")]
        [TestCase("--classic", "--version")]
        [TestCase("--classic", "--help")]
        [TestCase("--help", "--classic")]
        [TestCase("--classic=yes")]
        [TestCase("--classic=")]
        [TestCase("--classic", "--monitor")]
        [TestCase("--monitor", "--classic")]
        public void Classic_WithAValueOrAnotherArgument_IsRefused(params string[] Arguments)
        {
            ConsoleArguments Parsed = ConsoleArguments.Parse(Arguments);

            Assert.That(Parsed.Command, Is.EqualTo(ConsoleCommand.Refused));
            Assert.That(Parsed.Error, Is.EqualTo("--classic starts the classic console and takes no value and no other argument."));
        }

        [TestCase("--monitor", "--monitor")]
        [TestCase("--monitor", "extra")]
        [TestCase("extra", "--monitor")]
        [TestCase("--monitor", "--version")]
        [TestCase("--monitor", "--help")]
        [TestCase("--help", "--monitor")]
        [TestCase("--monitor=yes")]
        [TestCase("--monitor=")]
        public void Monitor_WithAValueOrAnotherArgument_IsRefused(params string[] Arguments)
        {
            ConsoleArguments Parsed = ConsoleArguments.Parse(Arguments);

            Assert.That(Parsed.Command, Is.EqualTo(ConsoleCommand.Refused));
            Assert.That(Parsed.Error, Is.EqualTo("--monitor starts the monitoring and takes no value and no other argument."));
        }

        // D166: a start without arguments opens the interactive console only where a person is at a terminal outside a
        // container; --interactive always, --classic never; --monitor always the monitoring alone, whatever the terminal or
        // the container; a refusal or the help has no route
        [TestCase(ConsoleCommand.Start, true, false, ConsoleRoute.Interactive)]
        [TestCase(ConsoleCommand.Start, false, false, ConsoleRoute.Classic)]
        [TestCase(ConsoleCommand.Start, true, true, ConsoleRoute.Classic)]
        [TestCase(ConsoleCommand.Start, false, true, ConsoleRoute.Classic)]
        [TestCase(ConsoleCommand.Interactive, true, false, ConsoleRoute.Interactive)]
        [TestCase(ConsoleCommand.Interactive, false, false, ConsoleRoute.Interactive)]
        [TestCase(ConsoleCommand.Interactive, true, true, ConsoleRoute.Interactive)]
        [TestCase(ConsoleCommand.Interactive, false, true, ConsoleRoute.Interactive)]
        [TestCase(ConsoleCommand.Classic, true, false, ConsoleRoute.Classic)]
        [TestCase(ConsoleCommand.Classic, false, false, ConsoleRoute.Classic)]
        [TestCase(ConsoleCommand.Classic, true, true, ConsoleRoute.Classic)]
        [TestCase(ConsoleCommand.Classic, false, true, ConsoleRoute.Classic)]
        [TestCase(ConsoleCommand.Monitor, true, false, ConsoleRoute.Monitor)]
        [TestCase(ConsoleCommand.Monitor, false, false, ConsoleRoute.Monitor)]
        [TestCase(ConsoleCommand.Monitor, true, true, ConsoleRoute.Monitor)]
        [TestCase(ConsoleCommand.Monitor, false, true, ConsoleRoute.Monitor)]
        public void TheRoute_OfEachStart_InEveryCase(ConsoleCommand Command, bool Interactive, bool Container, ConsoleRoute Expected)
        {
            Assert.That(ConsoleArguments.Route(Command, Interactive, Container), Is.EqualTo(Expected));
        }

        [TestCase(ConsoleCommand.Help)]
        [TestCase(ConsoleCommand.Refused)]
        public void OnlyAStart_HasARoute(ConsoleCommand Command)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => ConsoleArguments.Route(Command, true, false));
        }

        [TestCase("--help", "--help")]
        [TestCase("--help", "extra")]
        [TestCase("-h", "--help")]
        [TestCase("--help", "--version")]
        [TestCase("--help=all")]
        public void Help_WithAValueOrAnotherArgument_IsRefused(params string[] Arguments)
        {
            ConsoleArguments Parsed = ConsoleArguments.Parse(Arguments);

            Assert.That(Parsed.Command, Is.EqualTo(ConsoleCommand.Refused));
            Assert.That(Parsed.Error, Is.EqualTo("--help shows how to start CampertronConsole and takes no value and no other argument."));
        }

        [Test]
        public void ARefusal_NeverRepeatsAnArgumentsValue()
        {
            ConsoleArguments Parsed = ConsoleArguments.Parse(new[] { "--interactive=MARKER-SECRET", "MARKER-OTHER" });

            Assert.That(Parsed.Error, Does.Not.Contain("MARKER"));
            Assert.That(ConsoleArguments.Usage, Does.Not.Contain("MARKER"));
        }

        [Test]
        public void TheUsageLine_NamesEveryWayToStart()
        {
            string Usage = ConsoleArguments.Usage;
            foreach (string Start in new[] { "--web", "--healthcheck", "--monitor", "--classic", "--interactive", "--version", "--help" })
            {
                Assert.That(Usage, Does.Contain(Start));
            }
            Assert.That(Usage, Does.StartWith("Usage: CampertronConsole ["));
            Assert.That(Usage, Does.Contain("without an argument it opens the interactive console in a terminal"));
            Assert.That(Usage, Does.Not.Contain("as before"));
        }

        [Test]
        public void TheHelp_DescribesEveryStart_TheNoArgumentStartFirst()
        {
            string Help = string.Join("\n", ConsoleArguments.HelpLines);

            Assert.That(ConsoleArguments.HelpLines[0], Is.EqualTo("Usage:"));
            Assert.That(ConsoleArguments.HelpLines[1], Is.EqualTo("  CampertronConsole"));
            //D166: the start without arguments is the interactive console in a terminal, the classic start elsewhere
            Assert.That(ConsoleArguments.HelpLines[2], Does.StartWith("      In a terminal, opens the interactive console: numbered choices and questions. It starts nothing by itself."));
            Assert.That(ConsoleArguments.HelpLines[2], Does.Contain("in a container, it starts the classic way, as --classic does, as earlier versions did."));
            Assert.That(Help, Does.Not.Contain("as it always has"));
            //--classic is listed after the web UI's starts, as the classic console, never as the normal way
            int Classic = ConsoleArguments.HelpLines.ToList().IndexOf("  CampertronConsole --classic");
            Assert.That(Classic, Is.GreaterThan(ConsoleArguments.HelpLines.ToList().IndexOf("  CampertronConsole --healthcheck [--listen <address>] [--port <port>]")));
            Assert.That(ConsoleArguments.HelpLines[Classic + 1], Does.StartWith("      Starts the classic console of earlier versions: General.yaml's outputTo decides."));
            //--monitor (the clarification of 2026-12-04): the unattended monitoring alone, listed before --classic, named for a
            //service and a container, and never the menu
            List<string> All = ConsoleArguments.HelpLines.ToList();
            int Monitor = All.IndexOf("  CampertronConsole --monitor");
            Assert.That(Monitor, Is.GreaterThan(All.IndexOf("  CampertronConsole --healthcheck [--listen <address>] [--port <port>]")));
            Assert.That(Monitor, Is.LessThan(Classic));
            Assert.That(All[Monitor + 1], Does.StartWith("      Starts the monitoring without a menu, for a service, a scheduled start or a container:"));
            Assert.That(All[Monitor + 1], Does.EndWith("It needs outputTo: Email, Ntfy or Notifications in General.yaml."));
            //--interactive is kept, as the same as the start without arguments in a terminal
            Assert.That(ConsoleArguments.HelpLines, Does.Contain("  CampertronConsole --interactive"));
            Assert.That(Help, Does.Contain("The same as CampertronConsole in a terminal; kept for scripts that use it."));
            Assert.That(ConsoleArguments.HelpLines, Does.Contain("  CampertronConsole --web [--listen <address>] [--port <port>]"));
            Assert.That(ConsoleArguments.HelpLines, Does.Contain("  CampertronConsole --healthcheck [--listen <address>] [--port <port>]"));
            Assert.That(ConsoleArguments.HelpLines, Does.Contain("  CampertronConsole --version"));
            Assert.That(ConsoleArguments.HelpLines, Does.Contain("  CampertronConsole --help"));
            //nothing that a later phase has not built yet is offered
            foreach (string Later in new[] { "Beam", "Export", "Import", "guided", "Guided", "search files", "refresh" })
            {
                Assert.That(Help, Does.Not.Contain(Later));
            }
        }

        [Test]
        public void TheHelp_IsWrappedAtATerminalsWidth_KeepingEachDescriptionsIndentation_AndNeverWhenRedirected()
        {
            ConsoleUi.Current = new ConsoleUi.Capabilities { OutputIsTerminal = true, InputIsTerminal = true, ErrorIsTerminal = true, Width = 40 };
            ConsoleArguments.WriteHelp();
            string[] Narrow = Out.ToString().Replace(Environment.NewLine, "\n").TrimEnd('\n').Split('\n');

            Assert.That(Narrow.Where(L => L.Length > 40 && L.Trim().Contains(' ')), Is.Empty, "only a single long word can pass the width");
            Assert.That(Narrow.Where(L => L.StartsWith("      ", StringComparison.Ordinal)).Count(), Is.GreaterThan(ConsoleArguments.HelpLines.Count / 2));
            Assert.That(string.Join(" ", Narrow.Select(L => L.Trim())), Is.EqualTo(string.Join(" ", ConsoleArguments.HelpLines.Select(L => L.Trim()))), "the same words");
            Assert.That(Err.ToString(), Is.Empty);

            Out.GetStringBuilder().Clear();
            ConsoleUi.Current = new ConsoleUi.Capabilities();
            ConsoleArguments.WriteHelp();
            Assert.That(Out.ToString().Replace(Environment.NewLine, "\n"), Is.EqualTo(string.Join("\n", ConsoleArguments.HelpLines) + "\n"), "redirected: the lines as they are");
            Assert.That(Out.ToString().Contains('\u001b'), Is.False, "no escape character (an ordinal check)");
        }
    }
}
