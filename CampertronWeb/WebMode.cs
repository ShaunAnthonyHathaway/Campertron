using System.Net;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.RecDotOrg.data;
using CampertronLibrary.function.WebAccess;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace CampertronWeb
{
    // CampertronConsole's web mode (decisions D80, D85 and D92; business-rules-settings §31): the console is the web UI's
    // host. Program.Main comes here only when the command line has one of web mode's arguments (WebArguments), so every
    // other start is unchanged.
    //
    // The start, in this order, each refusal one error on standard error and exit code 1 (the code of every handled
    // failure), with nothing started:
    //  1. the command line (WebArguments: fixed words and the usage line);
    //  2. the settings folder (Load.GetFolders: in a container /config and /cache must exist), with no settings file read
    //     or created and no database extracted by the web UI's own start (the monitoring's start, after it, reads General.yaml
    //     and, for a monitoring, its other settings and the campground data, and creates none of them);
    //  3. Web.yaml, if it exists: an error of its validation refuses the start (a name or a proxy that is silently left
    //     out would change who can reach the web UI); without the file the defaults apply (D81) and nothing is created;
    //  4. the password file: one that exists but can't be used refuses the start while a password is required (the web UI
    //     never runs open because its password got lost, and never writes over the file);
    //  5. the keys folder (WebKeyRepository.Prepare) and a first key;
    //  6. the listening itself (an address or port that can't be used).
    // Then the web UI says where it listens and, while a password is required and none is set, the one-time setup code;
    // since v0.3.0's PR 8 its monitoring starts by itself when General.yaml's outputTo is Email or Ntfy (D83 point 2,
    // WebMonitoring: a start the monitoring's checks refuse leaves the web UI running, waiting to be configured, and is
    // said on the monitoring page); it runs until the process is told to stop (Ctrl+C, SIGTERM, a container's stop), stops
    // the monitoring, and returns 0.
    public static class WebMode
    {
        public static bool IsRequested(string[]? Args) => WebArguments.IsRequested(Args);

        public static int Run(string[] Args)
        {
            WebArguments Arguments = WebArguments.Parse(Args);
            if (Arguments.Error != null)
            {
                ConsoleUi.Error(Arguments.Error, WebArguments.Usage);
                return 1;
            }
            if (Arguments.Command == WebCommand.HealthCheck)
            {
                return WebHealthCheck.Run(Arguments.HealthCheckAddress(), Arguments.Port, WebHealthCheck.Timeout, System.Console.Out);
            }
            try
            {
                CampertronInternalConfig Folders = Load.GetFolders();
                var Settings = new WebHostSettings { SettingsFolder = Folders.ConfigPath!, CachePath = Folders.CachePath, ContainerMode = Folders.ContainerMode, Port = Arguments.Port };
                return Run(Settings, Arguments, CancellationToken.None);
            }
            catch (Exception ex)
            {
                return ConsoleUi.ReportFailure(ex, (string?)null);
            }
        }

        // the same for given settings (the tests' settings folder and console); Stop ends it as a signal does
        internal static int Run(WebHostSettings Settings, WebArguments Arguments, CancellationToken Stop, Action<WebApplication>? Started = null)
        {
            var Lines = new WebConsoleLines(Settings);
            ConsoleUi.UseUtf8Output();
            Lines.Started(Settings.SettingsFolder);
            if (Prepare(Settings, Arguments) is string[] Problem)
            {
                Settings.Error(Problem[0], Problem.Skip(1).ToArray());
                return 1;
            }
            WebApplication App = CampertronWebHost.Build(Settings);
            try
            {
                if (FirstKey(App, WebStartWords.Console) is string[] Keys)
                {
                    Settings.Error(Keys[0], Keys.Skip(1).ToArray());
                    return 1;
                }
                try
                {
                    App.StartAsync(Stop).GetAwaiter().GetResult();
                }
                catch (Exception ex) when (IsListenFailure(ex))
                {
                    string[] Refused = CantListen(Settings.Port, WebStartWords.Console);
                    Settings.Error(Refused[0], Refused.Skip(1).ToArray());
                    return 1;
                }
                Lines.Listening(CampertronWebHost.EndPoints(App), Settings.Access.PasswordProtection);
                if (Settings.Access.PasswordProtection && App.Services.GetRequiredService<WebPasswordFile>().State() == WebPasswordState.Missing)
                {
                    Lines.SetupCode(App.Services.GetRequiredService<WebSetupCode>().New());
                }
                //the monitoring starts by itself when General.yaml's outputTo is Email or Ntfy and its start's checks pass
                //(D83 point 2), on a thread of its own: the web UI answers meanwhile
                App.Services.GetRequiredService<WebMonitoring>().Controller.StartWithHost();
                Started?.Invoke(App);
                App.WaitForShutdownAsync(Stop).GetAwaiter().GetResult();
                Lines.Stopped();
                return 0;
            }
            finally
            {
                App.DisposeAsync().AsTask().GetAwaiter().GetResult();
            }
        }

        private const string KeysHelp = "The web UI keeps the keys of its sign-in there, for its owner only. Let the user that runs Campertron write to the settings folder.";

        // Steps 3 to 5 of the start: reads Web.yaml into Settings and decides where to listen. Null when the web UI can
        // start, else the error's lines (the problem first). Fixed words, the settings' names and numbers only: no value of
        // a file
        internal static string[]? Prepare(WebHostSettings Settings, WebArguments Arguments)
        {
            if (ReadWebFile(Settings, WebStartWords.Console) is string[] Problem)
            {
                return Problem;
            }
            //--listen decides for this process; without it Web.yaml's networkListening does
            Settings.Listen = Arguments.Listen;
            Settings.ListensOnNetwork = ListensOnNetwork(Arguments);
            Settings.ListenLocalhost = Arguments.ListenLocalhost || (!Arguments.ListenGiven && !Settings.Access.NetworkListening);
            return CheckSignIn(Settings, WebStartWords.Console);
        }

        // The same steps for a web UI an application hosts in its own process (v0.7.0's PR B, D195 M4; WebInterfaceHost): the
        // application decides where it listens, Address (null: this computer only, its IPv4 and IPv6 loopback addresses), and
        // Web.yaml's networkListening never does. Web.yaml's other settings, the password file and the keys folder as web mode
        // checks them, in the hosted words (WebStartWords.Desktop: no path)
        internal static string[]? PrepareHosted(WebHostSettings Settings, IPAddress? Address)
        {
            if (ReadWebFile(Settings, WebStartWords.Desktop) is string[] Problem)
            {
                return Problem;
            }
            Settings.Listen = Address;
            Settings.ListenLocalhost = Address == null;
            Settings.ListensOnNetwork = Address != null && !IPAddress.IsLoopback(Address);
            return CheckSignIn(Settings, WebStartWords.Desktop);
        }

        // step 3: Web.yaml, if it exists, into Settings.Access (its defaults without it)
        internal static string[]? ReadWebFile(WebHostSettings Settings, WebStartWords Words)
        {
            string WebFile = Path.Join(Settings.SettingsFolder, ConfigFiles.WebFileName);
            if (File.Exists(WebFile) || new FileInfo(WebFile).LinkTarget != null)
            {
                List<ConfigDiagnostic> Errors = ConfigValidation.ValidateFile(WebFile, DateTime.Now).Where(D => D.Severity == ConfigSeverity.Error).ToList();
                if (Errors.Count > 0)
                {
                    var Problem = new List<string> { Words.CantStart + ConfigFiles.WebFileName + " can't be used." };
                    Problem.AddRange(Errors.Select(D => D.Line > 0 ? D.Message + " (line " + D.Line + ")" : D.Message));
                    if (Words.NamesFile)
                    {
                        Problem.Add("File: " + WebFile);
                    }
                    Problem.Add(Words.WebFileFix);
                    Problem.Add(Words.Nothing);
                    return Problem.ToArray();
                }
                Settings.Access = Yaml.WebConfigGetConfig(Settings.SettingsFolder) ?? new WebConfig();
            }
            else
            {
                Settings.Access = new WebConfig();
            }
            return null;
        }

        // steps 4 and 5: the password file while a password is required, and the keys folder
        private static string[]? CheckSignIn(WebHostSettings Settings, WebStartWords Words)
        {
            if (Settings.Access.PasswordProtection && new WebPasswordFile(Settings.SettingsFolder).State() == WebPasswordState.Unusable)
            {
                return new[]
                {
                    Words.CantStart + "the web UI's password file can't be used.",
                    WebPasswordFile.FileName + " in the settings folder is not a password record that Campertron wrote, or it can't be read, or it can't be kept from other users.",
                    Words.NewPassword,
                    Words.Nothing
                };
            }
            if (new WebKeyRepository(Settings.SettingsFolder).Prepare() is string Keys)
            {
                return new[] { Words.CantStart + Keys, KeysHelp, Words.Nothing };
            }
            return null;
        }

        // a first key now, so that keys that can't be written stop the start and not the first sign-in. Null when it was made
        internal static string[]? FirstKey(WebApplication App, WebStartWords Words)
        {
            try
            {
                App.Services.GetRequiredService<IDataProtectionProvider>().CreateProtector("Campertron.Start").Protect(new byte[] { 1 });
                return null;
            }
            catch (Exception)
            {
                return new[] { Words.CantStart + "the web UI's keys can't be created in " + WebKeyRepository.FolderName + " in the settings folder.", KeysHelp, Words.Nothing };
            }
        }

        // a port in use (Kestrel's IOException), an address this computer does not have or a port it may not take (the
        // socket's own error): the same fixed words, never the exception's
        internal static bool IsListenFailure(Exception ex) => ex is IOException || ex is System.Net.Sockets.SocketException;

        internal static string[] CantListen(int Port, WebStartWords Words) =>
            new[] { Words.CantStart + "it can't listen on port " + Port + " at the address it was given.", Words.PortFix, Words.Nothing };

        // whether this process listens beyond this computer because of --listen (WebAccessRule: then the file's
        // networkListening does not decide); null when --listen was not given
        internal static bool? ListensOnNetwork(WebArguments Arguments) =>
            Arguments.ListenLocalhost ? false : Arguments.Listen == null ? null : !IPAddress.IsLoopback(Arguments.Listen);
    }

    // The words of a refused start (v0.7.0's PR B): web mode's on its console (Console: every line as before), or those of a web UI
    // an application hosts, which its application shows (Desktop: no path, no command line, the web interface). The same refusals
    // in the same order; fixed words, the settings' names and numbers only
    internal sealed class WebStartWords
    {
        // the start of a refusal's first line
        internal required string CantStart { get; init; }
        // its last line
        internal required string Nothing { get; init; }
        // whether a refusal of Web.yaml names the file's path (web mode's console does; an application's screen never shows one)
        internal required bool NamesFile { get; init; }
        internal required string WebFileFix { get; init; }
        internal required string NewPassword { get; init; }
        internal required string PortFix { get; init; }

        internal static readonly WebStartWords Console = new WebStartWords
        {
            CantStart = "web mode can't start: ",
            Nothing = "The web UI was not started.",
            NamesFile = true,
            WebFileFix = "Fix the file in a text editor, or move it out of the settings folder: the web UI then uses its defaults (a password required, reachable from the network).",
            NewPassword = "To set a new password, delete the file and start web mode again: it then shows a one-time setup code.",
            PortFix = "Another program may be using the port, this computer may have no such address, or the port needs more rights (a port below 1024). Choose another with --port or --listen."
        };

        internal static readonly WebStartWords Desktop = new WebStartWords
        {
            CantStart = "The web interface can't start: ",
            Nothing = "The web interface was not started.",
            NamesFile = false,
            WebFileFix = "Fix the file in a text editor, or move it out of the settings folder: the web interface then uses its defaults (a password required).",
            NewPassword = "To set a new password, delete the file and start the web interface again: Campertron's window then shows a one-time setup code.",
            PortFix = "Another program may be using the port, or this computer may have no such address. Choose another port."
        };
    }
}
