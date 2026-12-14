using Avalonia.Threading;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.WebAccess;
using CampertronWeb;
using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace Campertron
{
    // What the desktop GUI's web interface uses (v0.7.0's PR C, D197). Production: CampertronWeb's WebInterfaceHost for each start, the
    // window's launcher (Avalonia's ILauncher: the operating system's default browser, never a shell), a timer of the UI thread's
    // dispatcher and, since PR D (D198), the library's list of this computer's addresses on its local network and its check that the
    // computer has one now (WebAddresses). Tests replace them: no test opens a real browser (ER-51), and none listens beyond loopback.
    internal sealed class DesktopWebHostSeams
    {
        // the hosted web UI of one start, with the options the application gives it (a test may change them)
        internal Func<WebInterfaceOptions, WebInterfaceHost> NewHost { get; init; } = Options => new WebInterfaceHost(Options);
        // opens an address in the default browser; null: the window's launcher (MainWindow gives it)
        internal Func<Uri, Task<bool>>? OpenBrowser { get; init; }
        // a repeating timer on the UI thread (the card looks again whether a setup code is still needed while the web interface runs)
        internal Func<TimeSpan, Action, IDisposable> Ticker { get; init; } = (Interval, Job) => DispatcherTimer.Run(() => { Job(); return true; }, Interval, DispatcherPriority.Background);
        // this computer's addresses on its local network, read when the card asks (D198)
        internal Func<IReadOnlyList<WebLocalAddress>> LocalAddresses { get; init; } = WebAddresses.LocalNetwork;
        // whether this computer has an address now (before a start, and the card's look while it runs on the local network)
        internal Func<IPAddress, bool> HasAddress { get; init; } = WebAddresses.IsThisComputers;
    }

    // The web interface the desktop GUI hosts in its own process (v0.7.0's PR C; D195 M1 to M5, M7; D197; business-rules-gui §52): the
    // web UI CampertronConsole --web runs, through CampertronWeb's WebInterfaceHost, owned by this application and by no view, as
    // DesktopMonitoring is: MainWindowViewModel holds the one of this process, made when the startup has prepared the settings and cache
    // folders. A new WebInterfaceHost for each start (its port is that start's), never two at once and never a child process.
    //  - Where it listens: this computer only (the façade's loopback default), at the port of the start; never Web.yaml's
    //    networkListening, never another port by itself, nothing saved (D195 M4). Since PR D (D198) a start may instead name one
    //    address of this computer on its local network, which the card's user chose for that start, and the user's confirmation of
    //    that start without a password (asked by the card; the façade refuses such a start without it); the address is checked
    //    before the bind, and while it runs the card looks on its own timer whether the computer still has it (no watcher).
    //  - Its state is the current host's (Stopped, Starting, Running, Stopping, Failed), read on the UI thread when the host says it
    //    changed; an event of an earlier start's host changes nothing here (each callback names its host).
    //  - Its setup code goes only to this object, on the UI thread, and from it to the card (D195 M7); its lines are dropped (the card
    //    shows its state); its news of a refresh that installed data is handed on (Refreshed).
    //  - Its monitoring is the application's, lent with its hold after a block (DesktopMonitoring.Lent): its start and stop never start
    //    or stop the monitoring (D195 M3).
    //  - The application's end stops it once (BeginShutdown, on any thread, never faulting); Program.Main waits for that before the
    //    monitoring's stop. Nothing restarts it: not a failure, not the automatic restart (whose handoff carries nothing of it).
    // Every member but BeginShutdown and Stopping is the UI thread's.
    internal sealed class DesktopWebHost
    {
        // Set by the GUI tests' fixture and, since v0.7.0's PR E, by the smoke test's web interface probe: the window's launcher then throws
        // instead of opening a browser (no test may open one)
        internal static volatile bool LaunchForbidden;

        private readonly string _ConfigPath;
        private readonly string? _CachePath;
        private readonly BorrowedMonitoring _Monitoring;
        private readonly Action<Action> _Post;
        private readonly DesktopWebHostSeams _Seams;
        private readonly object _Lock = new object();
        private WebInterfaceHost? _Current;
        private bool _ShuttingDown;
        private Task? _Stopping;

        // Post: queues a job for the UI thread and never blocks (the dispatcher captured on the UI thread)
        internal DesktopWebHost(string ConfigPath, string? CachePath, BorrowedMonitoring Monitoring, Action<Action> Post, DesktopWebHostSeams Seams)
        {
            _ConfigPath = ConfigPath;
            _CachePath = CachePath;
            _Monitoring = Monitoring;
            _Post = Post;
            _Seams = Seams;
        }

        internal DesktopWebHostSeams Seams => _Seams;

        // ---- what the card shows (the UI thread's) ----

        internal WebInterfaceState State { get; private set; } = WebInterfaceState.Stopped;
        // why the last start failed, or why the web interface ended without Stop: the hosted web UI's own fixed words
        internal IReadOnlyList<string> Problem { get; private set; } = Array.Empty<string>();
        // where a browser opens it while it runs, built from where it listens; null otherwise
        internal Uri? Address { get; private set; }
        // the one-time setup code of this start (or the newer one the setup page asked for), while it runs; null otherwise
        internal string? SetupCode { get; private set; }
        // starting, running or stopping: the close asks, the automatic restart after a refresh does not happen (D195 M5)
        internal bool IsOn => State is WebInterfaceState.Starting or WebInterfaceState.Running or WebInterfaceState.Stopping;
        // while it runs: a password is required and none is set yet (read from the password file's state, as the web UI reads it)
        internal bool AwaitsPassword => State == WebInterfaceState.Running && _Current?.AwaitsPassword == true;
        // how many hosts this application has made (tests: one for each accepted start)
        internal int Starts { get; private set; }
        // the address of this computer the last start was given (D198): null for this computer only
        internal IPAddress? ListenAddress { get; private set; }
        // the last start listens on the local network, at one address of this computer
        internal bool OnNetwork => ListenAddress != null;
        // while it runs on the local network: the card's last look found that this computer no longer has its address (so browsers
        // can't reach it there; it still listens, and nothing stops or moves it)
        internal bool AddressGone { get; private set; }
        private bool _AddressLookPending;

        // the state, the problem, the address or the setup code changed
        internal event Action? Changed;
        // a start has succeeded: the web interface runs at this address (once for each start; the card then opens the browser)
        internal event Action<Uri>? Ready;
        // a refresh of the campground data that the web interface started has installed new data (of this start or an earlier one)
        internal event Action? Refreshed;

        // Start, with the port of this start: taken only while it is Stopped or Failed and the application is not ending; false and
        // nothing changed otherwise. The start runs on the hosted web UI's own thread; the card hears how it goes (Changed, Ready).
        // Address (D198): null for this computer only, else the one address of this computer the user chose for this start;
        // NoPasswordConfirmed: the user confirmed this start on the network without a password (asked at each start)
        internal bool Start(int Port, IPAddress? Address = null, bool NoPasswordConfirmed = false)
        {
            WebInterfaceHost? Earlier;
            WebInterfaceHost Host;
            lock (_Lock)
            {
                if (_ShuttingDown || !(State is WebInterfaceState.Stopped or WebInterfaceState.Failed)
                    || (_Current != null && !(_Current.State is WebInterfaceState.Stopped or WebInterfaceState.Failed)))
                {
                    return false;
                }
                Earlier = _Current;
                WebInterfaceHost? Made = null;
                Made = _Seams.NewHost(new WebInterfaceOptions
                {
                    SettingsFolder = _ConfigPath,
                    CachePath = _CachePath,
                    //this computer only, or the one address the user chose for this start (D195 M4, D198): never Web.yaml's networkListening
                    Address = Address,
                    NoPasswordConfirmed = NoPasswordConfirmed,
                    Port = Port,
                    Monitoring = _Monitoring,
                    //each callback names its host: an earlier start's never changes this start's card
                    SetupCode = Code => _Post(() => CodeArrived(Made!, Code)),
                    Line = null,
                    CampgroundDataRefreshed = () => _Post(RefreshedByWeb)
                });
                Host = Made;
                Host.StateChanged += (_, _) => _Post(() => HostChanged(Host));
                _Current = Host;
                Starts++;
            }
            State = WebInterfaceState.Starting;
            Problem = Array.Empty<string>();
            this.Address = null;
            SetupCode = null;
            ListenAddress = Address;
            AddressGone = false;
            Task<bool> Started = Host.StartAsync();
            Started.ContinueWith(Done => _Post(() => StartEnded(Host, Done.Status == TaskStatus.RanToCompletion && Done.Result)), CancellationToken.None,
                TaskContinuationOptions.None, TaskScheduler.Default);
            // the earlier start's host is stopped or failed: disposed of (it refuses a start; its port is long closed)
            if (Earlier != null)
            {
                _ = Discard(Earlier);
            }
            RaiseChanged();
            return true;
        }

        // Stop: a start under way is canceled, a running web interface stops; the task ends once it has stopped (never faults)
        internal Task Stop()
        {
            WebInterfaceHost? Host;
            lock (_Lock)
            {
                Host = _Current;
            }
            return Host == null ? Task.CompletedTask : Quietly(Host.StopAsync());
        }

        // The application ends (the window's close, Program.Main): no start is taken any more and the web interface stops, as Stop stops
        // it (bounded by the hosted web UI's own bounds, but a refresh's installation or an import's apply it runs finishes first).
        // Once, on any thread; the task never faults
        internal Task BeginShutdown()
        {
            lock (_Lock)
            {
                _ShuttingDown = true;
                return _Stopping ??= _Current == null ? Task.CompletedTask : Discard(_Current);
            }
        }

        // the stop the application's end began, or null
        internal Task? Stopping
        {
            get
            {
                lock (_Lock)
                {
                    return _Stopping;
                }
            }
        }

        // ---- on the UI thread, from the hosted web UI's callbacks ----

        private bool IsCurrent(WebInterfaceHost Host)
        {
            lock (_Lock)
            {
                return ReferenceEquals(Host, _Current);
            }
        }

        private void HostChanged(WebInterfaceHost Host)
        {
            if (!IsCurrent(Host))
            {
                return;
            }
            Read(Host);
            RaiseChanged();
        }

        private void StartEnded(WebInterfaceHost Host, bool Started)
        {
            if (!IsCurrent(Host))
            {
                return;
            }
            Read(Host);
            RaiseChanged();
            // ready once it runs: the start returned true and the host still runs (a Stop may have come meanwhile)
            if (Started && State == WebInterfaceState.Running && this.Address is Uri Shown)
            {
                Ready?.Invoke(Shown);
            }
        }

        private void CodeArrived(WebInterfaceHost Host, string Code)
        {
            if (!IsCurrent(Host) || Host.State != WebInterfaceState.Running)
            {
                return;
            }
            SetupCode = Code;
            RaiseChanged();
        }

        private void RefreshedByWeb()
        {
            Refreshed?.Invoke();
        }

        private void Read(WebInterfaceHost Host)
        {
            State = Host.State;
            Problem = Host.Problem;
            Address = State == WebInterfaceState.Running ? Host.BrowserAddress : null;
            if (State != WebInterfaceState.Running)
            {
                SetupCode = null;
                AddressGone = false;
            }
        }

        // ---- the local network (D198) ----

        // this computer's addresses on its local network now (read when the card asks; never kept here)
        internal IReadOnlyList<WebLocalAddress> LocalAddresses() => _Seams.LocalAddresses();

        // whether this computer has the address now
        internal bool HasAddress(IPAddress Address) => _Seams.HasAddress(Address);

        // whether Web.yaml turns the web interface's password off, as a start reads it (the card then asks D81's confirmation)
        internal bool PasswordIsOff() => WebInterfaceHost.PasswordIsOff(_ConfigPath);

        // The card's look, on its timer while it runs on the local network: whether this computer still has the address, read off the
        // UI thread. Its answer changes nothing unless it is about the current start and that still runs; an answer that couldn't be
        // read changes nothing. Never a watcher of its own: nothing looks while the card doesn't (D195 M4)
        internal void LookAtAddress()
        {
            WebInterfaceHost? Host;
            lock (_Lock)
            {
                Host = _Current;
            }
            if (Host == null || ListenAddress is not IPAddress Looked || State != WebInterfaceState.Running || _AddressLookPending)
            {
                return;
            }
            _AddressLookPending = true;
            Func<IPAddress, bool> Has = _Seams.HasAddress;
            Task.Run(() => Has(Looked)).ContinueWith(Done => _Post(() => AddressLooked(Host, Done.Status == TaskStatus.RanToCompletion ? Done.Result : (bool?)null)),
                CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
        }

        private void AddressLooked(WebInterfaceHost Host, bool? Has)
        {
            _AddressLookPending = false;
            if (!IsCurrent(Host) || State != WebInterfaceState.Running || Has is not bool Still || AddressGone == !Still)
            {
                return;
            }
            AddressGone = !Still;
            RaiseChanged();
        }

        // the card looks again (each few seconds while it runs): a password set meanwhile ends the code's need
        internal void PasswordChecked()
        {
            if (SetupCode != null && !AwaitsPassword)
            {
                SetupCode = null;
                RaiseChanged();
            }
        }

        private void RaiseChanged()
        {
            Changed?.Invoke();
        }

        // a host stopped and disposed of; never faults
        private static Task Discard(WebInterfaceHost Host) => Quietly(Host.DisposeAsync().AsTask());

        private static async Task Quietly(Task Work)
        {
            try
            {
                await Work.ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                //the hosted web UI's own end is its own; it ends either way
            }
        }
    }
}
