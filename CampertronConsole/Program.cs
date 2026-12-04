using CampertronLibrary.function.Base;
using CampertronLibrary.function.Interactive;
using CampertronLibrary.function.RecDotOrg.data;
using CampertronLibrary.function.Transfer.SelfTest;

class Program
{
    static int Main(string[] args)
    {
        //--version comes first and touches nothing else: its output is a stable contract (RuntimeInfo)
        if (RuntimeInfo.IsVersionRequest(args))
        {
            System.Console.WriteLine(RuntimeInfo.Describe(typeof(Program).Assembly));
            return 0;
        }
        //--transfer-selftest, also only the whole command line, is the release smoke tests' run of the transfer package's
        //compatibility self-test (TD-69): in memory, its fixed lines only; it reads, creates and starts nothing else
        if (TransferSelfTestCommand.IsRequest(args))
        {
            return TransferSelfTestCommand.Run(System.Console.Out);
        }
        //--beam-selftest, also only the whole command line, is the release smoke tests' run of Beam's self-test (TD-73): protocol
        //1's known answers and its exchanges in memory and over loopback TCP, its fixed lines only; it reads, creates and starts
        //nothing else, and takes no address, port, code or package
        if (BeamSelfTestCommand.IsRequest(args))
        {
            return BeamSelfTestCommand.Run(System.Console.Out);
        }
        //web mode (--web, with --listen and --port) and its health check (--healthcheck): only when the command line has
        //one of these arguments (D80, D85, D92). Every other start is unchanged: it never looked at its arguments
        if (CampertronWeb.WebMode.IsRequested(args))
        {
            return CampertronWeb.WebMode.Run(args);
        }
        //the console's own arguments (v0.4.0's phase 6; D115, D121) and, since D166, the start's route: without arguments (or
        //with arguments the console does not read, which it still ignores) a person at a terminal outside a container gets the
        //interactive console; a start without one (a service, a pipe, cron, a container) starts the classic way, as it always
        //did, and so does --classic everywhere. --monitor starts the unattended monitoring alone, --interactive opens the
        //interactive console and --help says how to start it. Each of the four is the whole command line (else refused, exit
        //code 1, nothing read or created)
        ConsoleArguments Arguments = ConsoleArguments.Parse(args);
        switch (Arguments.Command)
        {
            case ConsoleCommand.Help:
                ConsoleArguments.WriteHelp();
                return 0;
            case ConsoleCommand.Refused:
                ConsoleUi.Error(Arguments.Error!, ConsoleArguments.Usage);
                return 1;
        }
        ConsoleRoute Route = ConsoleArguments.Route(Arguments.Command, ConsoleUi.Current.Interactive, Load.InContainer());
        if (Route == ConsoleRoute.Interactive)
        {
            return InteractiveConsole.RunInTerminal(typeof(Program).Assembly);
        }
        //the classic start: General.yaml's outputTo decides (the older menu, or the monitoring); --monitor: the same first
        //start's preparation, then the monitoring alone (refused unless outputTo is Email or Ntfy)
        CampertronInternalConfig? Config = null;
        Load.FirstStartNotice = () => ConsoleUi.Line("Preparing campground data (first start)...");
        try
        {
            Config = Load.GetConfig();
            //the menu and email mode run until the process ends; a run that ends by itself gives the exit code: 0, or 1
            //when email mode had no search to check and has said why (D64)
            return Route == ConsoleRoute.Monitor ? Load.RunMonitoring(Config) : Load.RunConsole(Config);
        }
        catch (Exception ex)
        {
            //a failure ends the program with a message on standard error and exit code 1, not as an unhandled exception;
            //every SMTP password the run knows (from smtpPasswordFile, CAMPERTRON_EMAIL_PASSWORD or smtpPassword, D66) and
            //ntfy's token and topic (D67) are removed from it
            return ConsoleUi.ReportFailure(ex, Config);
        }
    }
}
