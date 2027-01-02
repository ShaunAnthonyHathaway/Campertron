using CampertronLibrary.function.Base;

namespace CampertronLibrary.function.Interactive
{
    // which start CampertronConsole's own arguments ask for
    public enum ConsoleCommand
    {
        // no argument, or only arguments the console does not read (open question #66: they are ignored): since D166 the
        // interactive console on a terminal, else the classic start (ConsoleArguments.Route)
        Start,
        // --interactive (D115): the interactive console; since D166 the same as a start without arguments on a terminal, kept
        // so that a script or a habit that names it goes on working
        Interactive,
        // --classic (D166): the console's start before v0.4.0 exactly, also on a terminal (General.yaml's outputTo decides: the
        // older menu for Console or HtmlFile, the monitoring for Email or Ntfy)
        Classic,
        // --monitor (D166, Microsoft 365 Copilot's clarification of 2026-12-04): the unattended monitoring alone, without a
        // menu, wherever it starts (a service, a container, a terminal); refused when General.yaml's outputTo is not Email or
        // Ntfy. Never inferred: only this argument asks for it
        Monitor,
        // --help: how to start CampertronConsole
        Help,
        // a command line with --interactive, --classic, --monitor or --help that can't be used: refused, with nothing read or
        // created
        Refused
    }

    // where a start goes (D166): the interactive console, the classic start (General.yaml's outputTo decides) or the
    // monitoring alone (--monitor)
    public enum ConsoleRoute
    {
        Interactive,
        Classic,
        Monitor
    }

    // CampertronConsole's own arguments (v0.4.0's phase 6; D115, D121; since D166 the start's route; business-rules §11, §43):
    //
    //   CampertronConsole                  on a terminal the interactive console (InteractiveConsole); without one, or in a
    //                                      container, the classic start
    //   CampertronConsole --interactive    the interactive console (the same, kept for scripts and habits that name it)
    //   CampertronConsole --classic        the classic start: the console's start before v0.4.0, also on a terminal
    //   CampertronConsole --monitor        the unattended monitoring alone (outputTo: Email or Ntfy), for a service or a
    //                                      container
    //   CampertronConsole --help           how to start CampertronConsole
    //
    // Program.Main reads --version (exactly one argument, RuntimeInfo), --transfer-selftest and --beam-selftest (exactly one
    // argument each, the release smoke tests' self-tests) and web mode's arguments (WebArguments: a command line with --web,
    // --healthcheck, --listen or --port is web mode's, its refusals its own) first, all unchanged; only a command line that is
    // none of them comes here. Each of the four arguments is a whole command line: given with another argument, twice or
    // with a value ("--interactive=yes"), it is refused with fixed words and the usage line, before anything is read or
    // created. Every other argument is still ignored, as it always was (open question #66), and the console starts as
    // without arguments.
    //
    // D166 (the maintainer's decision of 2026-12-04, after candidate #204's personal test) replaced D115's rule that a
    // terminal never chooses the interactive console: a start without arguments opens it where a person is at a terminal
    // (standard input and output both a terminal) outside a container, whatever outputTo says; everywhere else (a service, a
    // pipe or a file, cron, a container, Docker without -t) it starts as it always did, so a script, a service and the
    // container's headless monitoring never meet a question they can't answer. --classic gives that classic start on a
    // terminal too: the older menu (Search, Refresh, View Config, Exit), its HtmlFile page and calendar, or the monitoring.
    // --monitor (the clarification of 2026-12-04) is the explicit, documented command for the unattended monitoring: the
    // monitoring alone, never the menu or the interactive console, so outputTo never chooses between the interactive console
    // and the monitoring. The start without arguments and without a terminal keeps its classic start for compatibility: the
    // image's entrypoint passes no argument, and the published guides and the release workflow's container smoke test start
    // it so.
    public sealed class ConsoleArguments
    {
        public const string InteractiveArgument = "--interactive";
        public const string ClassicArgument = "--classic";
        public const string MonitorArgument = "--monitor";
        public const string HelpArgument = "--help";
        public const string Usage = "Usage: CampertronConsole [--web | --healthcheck | --monitor | --classic | --interactive | --version | --help]   (--help says what each one does; without an argument it opens the interactive console in a terminal)";
        // --monitor's refusal when General.yaml's outputTo can't notify (Console, HtmlFile): its words and what to do. The
        // file's values are never repeated (ER-13)
        public const string MonitorNeedsNotifications = "--monitor needs outputTo: Email, Ntfy or Notifications in General.yaml; the monitoring notifies you by email, ntfy, Pushover, OpenClaw or a webhook and has nothing to send with another output.";
        public const string MonitorNeedsNotificationsFix = "Set outputTo with Guided setup or Settings (CampertronConsole in a terminal, the desktop app or the web UI), then start CampertronConsole --monitor again.";

        public ConsoleCommand Command { get; private set; } = ConsoleCommand.Start;
        // the problem of a refused command line, in fixed words (an argument's value is never repeated); null otherwise
        public string? Error { get; private set; }

        public static ConsoleArguments Parse(string[]? Args)
        {
            var Result = new ConsoleArguments();
            List<string> Given = (Args ?? Array.Empty<string>()).Select(A => A ?? string.Empty).ToList();
            bool Interactive = Given.Any(A => Is(A, InteractiveArgument));
            bool Classic = Given.Any(A => Is(A, ClassicArgument));
            bool Monitor = Given.Any(A => Is(A, MonitorArgument));
            bool Help = Given.Any(A => Is(A, HelpArgument));
            if (!Interactive && !Classic && !Monitor && !Help)
            {
                return Result;
            }
            if (Given.Count == 1 && Given[0] == InteractiveArgument)
            {
                Result.Command = ConsoleCommand.Interactive;
            }
            else if (Given.Count == 1 && Given[0] == ClassicArgument)
            {
                Result.Command = ConsoleCommand.Classic;
            }
            else if (Given.Count == 1 && Given[0] == MonitorArgument)
            {
                Result.Command = ConsoleCommand.Monitor;
            }
            else if (Given.Count == 1 && Given[0] == HelpArgument)
            {
                Result.Command = ConsoleCommand.Help;
            }
            else
            {
                Result.Command = ConsoleCommand.Refused;
                Result.Error = Interactive
                    ? "--interactive opens the interactive console and takes no value and no other argument."
                    : Classic
                        ? "--classic starts the classic console and takes no value and no other argument."
                        : Monitor
                            ? "--monitor starts the monitoring and takes no value and no other argument."
                            : "--help shows how to start CampertronConsole and takes no value and no other argument.";
            }
            return Result;
        }

        // Where a start goes (D166): Start (no argument, or only ignored ones) opens the interactive console where a person is
        // at a terminal (Interactive: standard input and output both a terminal, ConsoleUi's own judgment) outside a container
        // (Container: Load.InContainer, the folders' own rule),
        // else the classic start; Interactive always the interactive console (which says it needs a terminal where there is
        // none, as before); Classic always the classic start; Monitor always the monitoring alone, terminal or not, container
        // or not. Only Start, Interactive, Classic and Monitor have a route
        public static ConsoleRoute Route(ConsoleCommand Command, bool Interactive, bool Container) => Command switch
        {
            ConsoleCommand.Interactive => ConsoleRoute.Interactive,
            ConsoleCommand.Classic => ConsoleRoute.Classic,
            ConsoleCommand.Monitor => ConsoleRoute.Monitor,
            ConsoleCommand.Start => Interactive && !Container ? ConsoleRoute.Interactive : ConsoleRoute.Classic,
            _ => throw new ArgumentOutOfRangeException(nameof(Command), "Only a start has a route.")
        };

        // the argument itself, or the argument with a value after an equals sign
        private static bool Is(string Arg, string Name) => Arg == Name || Arg.StartsWith(Name + "=", StringComparison.Ordinal);

        // --help's text: each start and what it does. The lines are written as they are; a description (indented by six
        // spaces) is wrapped at the terminal's width with its own indentation
        public static readonly IReadOnlyList<string> HelpLines = Array.AsReadOnly(new[]
        {
            "Usage:",
            "  CampertronConsole",
            "      In a terminal, opens the interactive console: numbered choices and questions. It starts nothing by itself. Without a terminal (a service, a pipe, a redirected input or output), and in a container, it starts the classic way, as --classic does, as earlier versions did.",
            "  CampertronConsole --web [--listen <address>] [--port <port>]",
            "      Starts the web UI, on port 8790 unless --port names another.",
            "  CampertronConsole --healthcheck [--listen <address>] [--port <port>]",
            "      Asks a running web UI whether it answers.",
            "  CampertronConsole --monitor",
            "      Starts the monitoring without a menu, for a service, a scheduled start or a container: it checks your enabled searches every minute and notifies you of new openings by email, ntfy, Pushover, OpenClaw or a webhook. It needs outputTo: Email, Ntfy or Notifications in General.yaml.",
            "  CampertronConsole --classic",
            "      Starts the classic console of earlier versions: General.yaml's outputTo decides. Console or HtmlFile opens its menu; Email, Ntfy or Notifications starts the monitoring, which notifies you of new openings.",
            "  CampertronConsole --interactive",
            "      The same as CampertronConsole in a terminal; kept for scripts that use it.",
            "  CampertronConsole --version",
            "      Shows the version and the .NET runtime.",
            "  CampertronConsole --help",
            "      Shows this help."
        });

        // writes the help on standard output (ConsoleUi, ER-13), wrapped at the terminal's width (never when redirected);
        // like --version it reads, creates and starts nothing
        public static void WriteHelp()
        {
            int Width = ConsoleUi.Current.Width;
            foreach (string Line in HelpLines)
            {
                string Indent = new string(' ', Line.Length - Line.TrimStart(' ').Length);
                foreach (string Wrapped in ConsoleUi.Wrap(Line, Width, Indent))
                {
                    ConsoleUi.Line(Wrapped);
                }
            }
        }
    }
}
