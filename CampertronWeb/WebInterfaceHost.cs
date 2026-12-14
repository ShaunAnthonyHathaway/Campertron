using System.Net;
using System.Net.Sockets;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.WebAccess;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace CampertronWeb
{
    // Where a hosted web UI is in its life (v0.7.0's PR B, D195 M5). Running is ready: the start returns once the web UI listens
    public enum WebInterfaceState
    {
        Stopped,
        Starting,
        Running,
        Stopping,
        Failed
    }

    // What an application starts its web UI with (WebInterfaceHost). Nothing of it is saved, and nothing of it comes from Web.yaml's
    // networkListening, the environment or a command line
    public sealed class WebInterfaceOptions
    {
        // the settings folder (Web.yaml, Web.password, Web.keys and the campground data) and the cache folder, as the application's
        // own start prepared them
        public required string SettingsFolder { get; init; }
        public string? CachePath { get; init; }
        // where it listens: null (the default) is this computer only, its IPv4 and IPv6 loopback addresses; else one unicast address
        // of this computer (never every address at once, a multicast, broadcast, link-local or zoned address, or an IPv4 address
        // written as IPv6), which the start checks the computer has before it binds (WebAddresses). Choosing one is the
        // application's (v0.7.0's PR D, D198: the desktop GUI's card, for one start)
        public IPAddress? Address { get; init; }
        // The application's user confirmed, for this start, WebAccessRule's warning: no password, reachable from the network
        // (D81's confirmation, asked at each such start: D195 M4, D198). Without it a start whose Web.yaml turns the password off
        // and whose address is not this computer's loopback is refused before it binds. Never saved
        public bool NoPasswordConfirmed { get; init; }
        // from 1024 to 65535; never another one tried by itself
        public int Port { get; init; } = WebArguments.DefaultPort;
        // the application's monitoring, which the web UI shows and controls and never owns (BorrowedMonitoring)
        public required BorrowedMonitoring Monitoring { get; init; }
        // Called with each one-time setup code while a password is required and none is set: the start's, and a new one the setup
        // page asks for. The only way a hosted setup code leaves the web UI: never a line, an output, a log, a file, an environment
        // variable, a command line or an address. On the start's thread or a request's; it must not throw and must not wait for the
        // application's UI thread (it only hands the code on)
        public required Action<string> SetupCode { get; init; }
        // Called with each line the running web UI says (D195 M1 point 3): a failed sign-in with the client's address, a request
        // that failed unexpectedly by its type's name, the campground data's first use, a refresh's start and result: the same
        // fixed words web mode writes to its console, never a request's text, a password, a code, a key or an exception's message.
        // Never the setup code (SetupCode alone). Optional: null drops them. On a request's thread; it must not throw or wait
        public Action<string>? Line { get; init; }
        // Called once after each refresh of the campground data that this web UI started has installed new data (v0.7.0's PR C, D197):
        // nothing in the process is reloaded, so the application tells its user that restarting Campertron uses the new data.
        // Optional. On the refresh's thread; it must not throw or wait (it only hands the news on)
        public Action? CampgroundDataRefreshed { get; init; }
        // tests only: the web UI's own seams (WebHostSettings), after the façade set them
        internal Action<WebHostSettings>? Configure { get; init; }
        // tests only: whether this computer has an address now (WebAddresses.IsThisComputers without it)
        internal Func<IPAddress, bool>? HasAddress { get; init; }
    }

    // What only a hosted web UI has (WebHostSettings.Hosted): the monitoring it borrowed and where its setup code goes; since
    // v0.7.0's PR C (D197) the application's hold after a block, lent with the monitoring, and its news of a refresh that installed data
    internal sealed class WebHostedParts
    {
        internal required MonitoringController Monitoring { get; init; }
        internal required Action<string> SetupCode { get; init; }
        internal BlockHold? Hold { get; init; }
        internal Action? HoldBegun { get; init; }
        internal Action? Refreshed { get; init; }
    }

    // The lifetime of a web UI an application hosts in its own process (v0.7.0's PR B, D195 M1 point 2). The empty builder's own,
    // the console's (ConsoleLifetime), takes the process's Ctrl+C, SIGINT, SIGQUIT and SIGTERM (it cancels their default end of the
    // process and stops only the web UI instead) and waits for the web UI at the process's exit. In an application's process that
    // would keep the application running after a SIGTERM; so a hosted web UI takes none of the process's signals and registers
    // nothing at its exit: the application alone stops it (WebInterfaceHost.StopAsync), and the process's signals stay the
    // application's
    internal sealed class WebHostedLifetime : IHostLifetime
    {
        public Task WaitForStartAsync(CancellationToken Cancel) => Task.CompletedTask;
        public Task StopAsync(CancellationToken Cancel) => Task.CompletedTask;
    }

    // An application's own web UI (v0.7.0's PR B; D195 M1, M3 to M5, M7): the web UI CampertronConsole --web runs, in the
    // application's process, started and stopped by the application (the desktop GUI's Web interface card, PR C). The same start as
    // web mode's (WebMode.PrepareHosted, CampertronWebHost.Build, the first key, Kestrel's start) and the same web UI: every page,
    // the password, the setup code, sessions, the antiforgery protection, every request check and the keys (ER-38). What differs:
    //  - where it listens is the application's (WebInterfaceOptions.Address and Port), never Web.yaml's networkListening;
    //  - it takes none of the process's signals (WebHostedLifetime) and writes no line: its state is this object's, and its setup
    //    code goes only to the application's callback (WebInterfaceOptions.SetupCode);
    //  - its monitoring is the application's, borrowed (BorrowedMonitoring): its start never starts it and its stop never stops it;
    //  - its pages name the application's window, not a console (WebHostWords.Desktop).
    // One web UI at a time for this object: a start is taken only while it is Stopped or Failed, and each start builds a new web UI
    // (sessions end with a stop; the keys and the password are kept). Every member is safe from any thread; nothing is static.
    // StateChanged is raised after each change, on the thread that made it, outside any lock: read State then.
    public sealed class WebInterfaceHost : IAsyncDisposable
    {
        public const int MinPort = 1024;
        public const int MaxPort = 65535;

        private readonly WebInterfaceOptions _Options;
        private readonly object _Lock = new object();
        private WebInterfaceState _State = WebInterfaceState.Stopped;
        private IReadOnlyList<string> _Problem = Array.Empty<string>();
        private IReadOnlyList<IPEndPoint> _EndPoints = Array.Empty<IPEndPoint>();
        private WebApplication? _App;
        private WebHostSettings? _Settings;
        private CancellationTokenSource? _StartCancel;
        private Task _Pending = Task.CompletedTask;
        private bool _StopAsked;
        private bool _Disposed;

        // a hosted web UI that ended without the application's stop (nothing restarts it)
        internal static readonly IReadOnlyList<string> EndedByItselfText = new[]
        {
            "The web interface stopped without being asked to. Nothing starts it again by itself: select Start to start it again."
        };

        public WebInterfaceHost(WebInterfaceOptions Options)
        {
            _Options = Options ?? throw new ArgumentNullException(nameof(Options));
        }

        public event EventHandler? StateChanged;

        public WebInterfaceState State
        {
            get
            {
                lock (_Lock)
                {
                    return _State;
                }
            }
        }

        // why the last start failed, or why the web UI ended by itself: fixed words, the problem first (never a path, an address
        // of a request, a value or an exception's message). Empty otherwise
        public IReadOnlyList<string> Problem
        {
            get
            {
                lock (_Lock)
                {
                    return _Problem;
                }
            }
        }

        // where it listens while it runs (empty otherwise): this computer only is 127.0.0.1, which also stands for ::1
        public IReadOnlyList<IPEndPoint> EndPoints
        {
            get
            {
                lock (_Lock)
                {
                    return _EndPoints;
                }
            }
        }

        // the address a browser opens while it runs, built from where it listens (never a token, a code or a path); null otherwise
        public Uri? BrowserAddress
        {
            get
            {
                IReadOnlyList<IPEndPoint> Bound = EndPoints;
                if (Bound.Count == 0)
                {
                    return null;
                }
                IPEndPoint Shown = Bound.FirstOrDefault(E => E.Address.Equals(IPAddress.Loopback)) ?? Bound[0];
                return WebAddresses.BrowserAddress(Shown);
            }
        }

        // while it runs: a password is required and none is set yet, so the setup page waits for the setup code (read from the
        // password file's state, as the web UI reads it)
        public bool AwaitsPassword
        {
            get
            {
                WebHostSettings? Settings;
                lock (_Lock)
                {
                    Settings = _State == WebInterfaceState.Running ? _Settings : null;
                }
                return Settings != null && Settings.Access.PasswordProtection && new WebPasswordFile(Settings.SettingsFolder).State() == WebPasswordState.Missing;
            }
        }

        // the running web UI, for the tests only
        internal WebApplication? App
        {
            get
            {
                lock (_Lock)
                {
                    return _App;
                }
            }
        }

        // Starts a new web UI, on a thread of its own; the task ends once it runs (true) or has not started (false: refused, failed
        // or stopped meanwhile; State and Problem say which). A start is taken only while the web UI is Stopped or Failed: any
        // other time it is refused at once (false) and nothing changes, so there is never a second web UI
        public Task<bool> StartAsync()
        {
            Task<bool> Start;
            lock (_Lock)
            {
                ObjectDisposedException.ThrowIf(_Disposed, this);
                if (_State != WebInterfaceState.Stopped && _State != WebInterfaceState.Failed)
                {
                    return Task.FromResult(false);
                }
                _State = WebInterfaceState.Starting;
                _Problem = Array.Empty<string>();
                _StopAsked = false;
                var Cancel = new CancellationTokenSource();
                _StartCancel = Cancel;
                Start = Task.Run(() => Run(Cancel.Token));
                _Pending = Start;
            }
            Changed();
            return Start;
        }

        // Stops the web UI: a start under way is canceled and what it built disposed of; a running one stops as web mode's stop
        // stops it (no page begins an operation, a transfer's receiver or send ends, a refresh that can still stop stops, a search of
        // the results page ends) and is disposed of, its port closed. A monitoring it borrowed goes on. The task ends when it is
        // Stopped; asked again, the same stop. Bounded by the web UI's own bounds (Kestrel's five seconds, a transfer's ten), except
        // what is never abandoned, as in web mode: a refresh past its cache step finishes its installation, and an import being
        // applied finishes (ER-05, ER-47). An application that must not wait longer waits for the task with its own bound
        public Task StopAsync()
        {
            CancellationTokenSource? Cancel = null;
            Task Pending;
            lock (_Lock)
            {
                switch (_State)
                {
                    case WebInterfaceState.Starting:
                        _StopAsked = true;
                        _State = WebInterfaceState.Stopping;
                        Cancel = _StartCancel;
                        break;
                    case WebInterfaceState.Running:
                        _State = WebInterfaceState.Stopping;
                        WebApplication App = _App!;
                        _Pending = Task.Run(() => StopRunning(App, Array.Empty<string>()));
                        break;
                    case WebInterfaceState.Stopping:
                        return _Pending;
                    default:
                        return Task.CompletedTask;
                }
                Pending = _Pending;
            }
            try
            {
                Cancel?.Cancel();
            }
            catch (AggregateException)
            {
                //a registration of the start's token failed: the start ends anyway and its end is its own
            }
            Changed();
            return Pending;
        }

        // Stops the web UI (StopAsync) and refuses every later start
        public async ValueTask DisposeAsync()
        {
            lock (_Lock)
            {
                _Disposed = true;
            }
            await StopAsync().ConfigureAwait(false);
        }

        // ---- the start, on its own thread ----

        private async Task<bool> Run(CancellationToken Cancel)
        {
            WebApplication? App = null;
            try
            {
                if (Refused() is string[] Invalid)
                {
                    return End(Invalid);
                }
                WebHostSettings Settings = NewSettings();
                if (WebMode.PrepareHosted(Settings, _Options.Address) is string[] Problem)
                {
                    return End(Problem);
                }
                //no password on the network: only with the user's confirmation of this start (D81's warning, D195 M4, D198)
                if (WebAccessRule.IsOpen(Settings.Access, Settings.ListensOnNetwork) && !_Options.NoPasswordConfirmed)
                {
                    return End(NotConfirmedText);
                }
                Cancel.ThrowIfCancellationRequested();
                App = CampertronWebHost.Build(Settings);
                if (WebMode.FirstKey(App, WebStartWords.Desktop) is string[] Keys)
                {
                    await Discard(App).ConfigureAwait(false);
                    App = null;
                    return End(Keys);
                }
                try
                {
                    await App.StartAsync(Cancel).ConfigureAwait(false);
                }
                catch (Exception ex) when (WebMode.IsListenFailure(ex))
                {
                    await Discard(App).ConfigureAwait(false);
                    App = null;
                    return End(WebMode.CantListen(Settings.Port, WebStartWords.Desktop));
                }
                bool StopNow;
                lock (_Lock)
                {
                    StopNow = _StopAsked;
                    if (!StopNow)
                    {
                        _App = App;
                        _Settings = Settings;
                        _EndPoints = CampertronWebHost.EndPoints(App);
                        _State = WebInterfaceState.Running;
                        _StartCancel = null;
                    }
                }
                if (StopNow)
                {
                    await Discard(App).ConfigureAwait(false);
                    App = null;
                    return End(Array.Empty<string>());
                }
                //a web UI that ends without the application's stop is said so (nothing restarts it)
                WebApplication Started = App;
                Started.Lifetime.ApplicationStopping.Register(() => EndedByItself(Started));
                Changed();
                //the setup code while a password is required and none is set, as web mode's start shows it: to the application only
                if (Settings.Access.PasswordProtection && Started.Services.GetRequiredService<WebPasswordFile>().State() == WebPasswordState.Missing)
                {
                    try
                    {
                        Started.Services.GetRequiredService<WebConsoleLines>().SetupCode(Started.Services.GetRequiredService<WebSetupCode>().New());
                    }
                    catch (Exception ex) when (ex is not OutOfMemoryException)
                    {
                        //the application's callback failed: the web UI runs; a new start shows a new code
                    }
                }
                return true;
            }
            catch (OperationCanceledException) when (Cancel.IsCancellationRequested)
            {
                if (App != null)
                {
                    await Discard(App).ConfigureAwait(false);
                }
                return End(Array.Empty<string>());
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                if (App != null)
                {
                    await Discard(App).ConfigureAwait(false);
                }
                return End(new[] { WebStartWords.Desktop.CantStart + "an unexpected problem stopped it (" + ex.GetType().Name + ").", WebStartWords.Desktop.Nothing });
            }
        }

        // the options a start can't use, in fixed words (null: none)
        private string[]? Refused()
        {
            string Nothing = WebStartWords.Desktop.Nothing;
            if (string.IsNullOrEmpty(_Options.SettingsFolder) || !Path.IsPathFullyQualified(_Options.SettingsFolder))
            {
                return new[] { WebStartWords.Desktop.CantStart + "Campertron's settings folder is not known.", Nothing };
            }
            if (_Options.Port < MinPort || _Options.Port > MaxPort)
            {
                return new[] { WebStartWords.Desktop.CantStart + "port " + _Options.Port + " can't be used.", "Choose a port from " + MinPort + " to " + MaxPort + ".", Nothing };
            }
            if (_Options.Address is IPAddress Address && !IsUsableAddress(Address))
            {
                return new[]
                {
                    WebStartWords.Desktop.CantStart + "it listens only on this computer, or on one address of this computer.",
                    "Every address at once, a multicast, broadcast, link-local or zoned address and an IPv4 address written as IPv6 are never used.",
                    Nothing
                };
            }
            //an address this computer has now, checked before anything is prepared or bound (D198): never another one instead
            if (_Options.Address is IPAddress Chosen && !(_Options.HasAddress ?? WebAddresses.IsThisComputers)(Chosen))
            {
                return NotThisComputersText;
            }
            return null;
        }

        // the address is not this computer's now (it never was, or its network connection went away): the address is not repeated
        internal static readonly string[] NotThisComputersText =
        {
            WebStartWords.Desktop.CantStart + "this computer doesn't have the address it was given now.",
            "Its network connection may have changed or ended. Choose an address this computer has, or this computer only. No other address was tried.",
            WebStartWords.Desktop.Nothing
        };

        // no password on the network without the user's confirmation of this start (an application that didn't ask)
        internal static readonly string[] NotConfirmedText =
        {
            WebStartWords.Desktop.CantStart + "its password is turned off, and it starts on the network without a password only when you confirm that at this start.",
            "Start it again and confirm, or turn on Require a password in the web interface's settings.",
            WebStartWords.Desktop.Nothing
        };

        // one unicast address, never every address at once, a multicast, broadcast, link-local, zoned or IPv4-mapped one (D198:
        // the library's host-neutral rule, WebAddresses.IsUsable)
        internal static bool IsUsableAddress(IPAddress Address) => WebAddresses.IsUsable(Address);

        // whether Web.yaml turns the web UI's password off, as a start reads it (false without the file, and when the file can't be
        // used: the start then refuses it in its own words). The application asks this before a start on the network, to ask its
        // user D81's confirmation first (D198)
        public static bool PasswordIsOff(string SettingsFolder)
        {
            var Settings = new WebHostSettings { SettingsFolder = SettingsFolder };
            return WebMode.ReadWebFile(Settings, WebStartWords.Desktop) == null && !Settings.Access.PasswordProtection;
        }

        private WebHostSettings NewSettings()
        {
            var Settings = new WebHostSettings
            {
                SettingsFolder = _Options.SettingsFolder,
                CachePath = _Options.CachePath,
                ContainerMode = false,
                Port = _Options.Port,
                //its lines to the application's sink alone (never an output or a log); its start's problems are this object's
                //(Problem), and its setup code goes to the application's callback alone (D195 M7)
                Line = Say,
                Warning = Say,
                Error = (Text, Details) =>
                {
                    Say(Text);
                    foreach (string Detail in Details)
                    {
                        Say(Detail);
                    }
                },
                Hosted = new WebHostedParts
                {
                    Monitoring = _Options.Monitoring.Controller,
                    SetupCode = _Options.SetupCode,
                    Hold = _Options.Monitoring.Hold,
                    HoldBegun = _Options.Monitoring.HoldBegun,
                    Refreshed = _Options.CampgroundDataRefreshed
                }
            };
            _Options.Configure?.Invoke(Settings);
            return Settings;
        }

        // a line to the application's sink: its failure is the application's, never the request's or the start's
        private void Say(string Text)
        {
            try
            {
                _Options.Line?.Invoke(Text);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                //dropped
            }
        }

        // the start has not started a web UI: Failed with its words, or Stopped (no words, or a stop asked meanwhile)
        private bool End(IReadOnlyList<string> Problem)
        {
            lock (_Lock)
            {
                bool Failed = Problem.Count > 0 && !_StopAsked;
                _State = Failed ? WebInterfaceState.Failed : WebInterfaceState.Stopped;
                _Problem = Failed ? Problem : Array.Empty<string>();
                _EndPoints = Array.Empty<IPEndPoint>();
                _StartCancel = null;
            }
            Changed();
            return false;
        }

        // ---- the stop ----

        // the application's stop, or the web UI's own end: stopped as web mode's stop stops it, then disposed of (its port closed)
        private async Task StopRunning(WebApplication App, IReadOnlyList<string> Said)
        {
            await Discard(App).ConfigureAwait(false);
            lock (_Lock)
            {
                if (ReferenceEquals(_App, App))
                {
                    _App = null;
                    _Settings = null;
                }
                _EndPoints = Array.Empty<IPEndPoint>();
                _State = WebInterfaceState.Stopped;
                _Problem = Said;
            }
            Changed();
        }

        // the web UI began to stop without this object's stop (its application lifetime's StopApplication): Stopped, in fixed words
        private void EndedByItself(WebApplication App)
        {
            lock (_Lock)
            {
                if (_State != WebInterfaceState.Running || !ReferenceEquals(_App, App))
                {
                    return;
                }
                _State = WebInterfaceState.Stopping;
                _Pending = Task.Run(() => StopRunning(App, EndedByItselfText));
            }
            Changed();
        }

        // a web UI built or started, stopped (its stopping order, ApplicationStopping) and disposed of: nothing of it listens after.
        // Never fails: the stop's and the disposal's own ends are theirs
        private static async Task Discard(WebApplication App)
        {
            try
            {
                await App.StopAsync().ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                //what it stopped is stopped; the disposal follows
            }
            try
            {
                await App.DisposeAsync().ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                //nothing more to do
            }
        }

        private void Changed()
        {
            try
            {
                StateChanged?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                //a handler's failure is the application's; the web UI's state is unchanged by it
            }
        }
    }
}
