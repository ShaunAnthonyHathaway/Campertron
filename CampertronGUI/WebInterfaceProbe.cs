using Avalonia.Controls;
using Campertron.ViewModels;
using Campertron.Views;
using CampertronWeb;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace Campertron
{
    // The web interface's part of `CampertronGUI --smoke-test` (v0.7.0's PR E, D199): on the platform the release runs on, the
    // application's own web interface (DesktopWebHost, the hosted web UI CampertronConsole --web runs) started and stopped through the
    // Web interface card in Settings > System, as its user does, on this computer only and a free port of its loopback addresses:
    //  - web-start: the card's Start taken, this computer only, the start running, on the runtime this process is (its RID and
    //    architecture, so a report names the target it ran on);
    //  - web-ready: the address built from where it listens, the setup code on the screen (a clean folder has no password), the browser
    //    asked once, after it listens, through the window's launcher, which the probe replaces: no browser is ever opened;
    //  - web-health: GET /healthz answered "ok" on 127.0.0.1 and ::1, a page led to the setup (nothing open without the password) and a
    //    request for another host name refused (the Host check), with no session cookie;
    //  - web-stop and web-released: the card's Stop, the state, address and setup code gone, the choice This computer only again, one
    //    start only, and nothing listening at the port on either loopback address afterwards.
    // The secrets it saw (the setup code, the web UI's key values, the paths of its keys and password file) stay in memory, only to be
    // looked for in the process's output at its end (Secrets): never shown, written or kept. Loopback only: no name is resolved, no
    // proxy is used, and nothing leaves this computer; the web interface writes only its keys (Web.keys) into the settings folder, as
    // every start of it does. A probe that fails stops the web interface before it returns, so the window can close.
    internal sealed class WebInterfaceProbe
    {
        // each request's and each connection's own bound (the smoke test's timeout bounds the whole run)
        internal static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(10);
        internal const string HealthPath = "/healthz";
        internal const string ForeignHost = "smoke.invalid";
        // the shape of a setup code (CampertronLibrary's WebSetupCode): three groups of four of its alphabet
        internal static readonly Regex CodeShape = new Regex("^[ABCDEFGHJKMNPQRSTVWXYZ23456789]{4}-[ABCDEFGHJKMNPQRSTVWXYZ23456789]{4}-[ABCDEFGHJKMNPQRSTVWXYZ23456789]{4}$", RegexOptions.CultureInvariant);

        private readonly MainWindow _Window;
        private readonly MainWindowViewModel _ViewModel;
        private readonly Func<int> _Port;
        private readonly Action<string> _Waiting;
        private readonly List<(string Key, string Value)> _Lines = new List<(string Key, string Value)>();
        // in memory only, for Secrets
        private string? _Code;
        private readonly List<string> _KeyValues = new List<string>();
        private readonly List<string> _Paths = new List<string>();
        private bool _KeysRead;
        private int _Launches;
        private WebInterfaceState _LaunchState;
        private Uri? _Launched;
        private TaskCompletionSource<Uri?>? _Ready;

        // Port: the port of the start (FreeLoopbackPort; a test may give one in use); Waiting: what the smoke test says it waits for
        internal WebInterfaceProbe(MainWindow Window, MainWindowViewModel ViewModel, Func<int> Port, Action<string> Waiting)
        {
            _Window = Window;
            _ViewModel = ViewModel;
            _Port = Port;
            _Waiting = Waiting;
        }

        // the lines of the steps that ran, in order (the last one failed when Failure is not null)
        internal IReadOnlyList<(string Key, string Value)> Lines => _Lines;

        // On the UI thread. Null when every step passed, else why it failed (fixed words: no setup code, key or path)
        internal async Task<string?> RunAsync()
        {
            DesktopWebHost? Host = _ViewModel.WebHost;
            WebInterfaceViewModel? Card = _ViewModel.SystemSettings.WebInterface;
            try
            {
                return await Steps(Host, Card);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                return "the web interface probe stopped (" + ex.GetType().Name + ")";
            }
            finally
            {
                // never left running: a failed step's web interface stops before the window's close (which would ask about it)
                if (Host is { IsOn: true })
                {
                    _Waiting("the web interface to stop after a failed step");
                    await Host.Stop();
                }
                TabControl? Tabs = _Window.FindControl<TabControl>("MainTabControl");
                if (Tabs != null)
                {
                    // the Results tab again, as the run probe left the window (the close follows)
                    Tabs.SelectedIndex = MainWindow.ResultsTabIndex;
                    _Window.UpdateLayout();
                }
            }
        }

        private async Task<string?> Steps(DesktopWebHost? Host, WebInterfaceViewModel? Card)
        {
            string Runtime = "rid=" + RuntimeInformation.RuntimeIdentifier + " arch=" + RuntimeInformation.ProcessArchitecture;
            // Settings > System: the card with its Start, This computer only chosen, and nothing started by the GUI's start
            TabControl? Tabs = _Window.FindControl<TabControl>("MainTabControl");
            TabControl? SettingsRow = _Window.FindControl<TabControl>("SettingsTabControl");
            if (Tabs == null || SettingsRow == null || Host == null || Card == null)
            {
                return Failed("web-start", "no " + Runtime, "the Web interface card is missing");
            }
            Tabs.SelectedIndex = MainWindow.SettingsTabIndex;
            SettingsRow.SelectedIndex = MainWindow.SystemSettingsTabIndex;
            _Window.UpdateLayout();
            WebInterfaceView? View = _Window.FindControl<SystemSettingsView>("SystemSettingsContent")?.FindControl<WebInterfaceView>("WebInterfaceContent");
            Button? StartButton = View?.FindControl<Button>("StartWebInterfaceButton");
            Button? StopButton = View?.FindControl<Button>("StopWebInterfaceButton");
            RadioButton? ThisComputer = View?.FindControl<RadioButton>("WebThisComputerRadio");
            if (View is not { IsEffectivelyVisible: true } || !ReferenceEquals(View.DataContext, Card) || StartButton is not { IsEffectivelyVisible: true, IsEffectivelyEnabled: true }
                || !ReferenceEquals(StartButton.Command, Card.StartCommand) || StopButton == null || !ReferenceEquals(StopButton.Command, Card.StopCommand)
                || ThisComputer is not { IsChecked: true } || Host.State != WebInterfaceState.Stopped || Host.Starts != 0)
            {
                return Failed("web-start", "no " + Runtime, "the Web interface card was not shown stopped, with This computer only and a bound Start");
            }
            // the browser: the card asks the window's launcher, replaced here (nothing is opened); the window's own launcher refuses too
            if (Host.Seams.OpenBrowser != null)
            {
                return Failed("web-start", "no " + Runtime, "the web interface opens the browser through a launcher of its own");
            }
            DesktopWebHost.LaunchForbidden = true;
            _ViewModel.WindowLauncher = Launch;
            _Paths.Add(Path.Join(_ViewModel.ConfigPath, "Web.keys"));
            _Paths.Add(Path.Join(_ViewModel.ConfigPath, "Web.password"));

            // web-start: the card's Start at a free port of this computer's loopback addresses, and the web interface listening
            _Waiting("a free port for the web interface");
            int Port = _Port();
            string PortText = Port.ToString(CultureInfo.InvariantCulture);
            Card.PortText = PortText;
            _Waiting("the web interface to start");
            var Ready = new TaskCompletionSource<Uri?>(TaskCreationOptions.RunContinuationsAsynchronously);
            _Ready = Ready;
            void StartChanged()
            {
                if (Host.State == WebInterfaceState.Failed)
                {
                    Ready.TrySetResult(null);
                }
            }
            Host.Changed += StartChanged;
            Uri? Address;
            try
            {
                StartButton.Command!.Execute(null);
                if (Host.Starts != 1)
                {
                    return Failed("web-start", "not-taken " + Runtime + " port=" + PortText, "the card's Start was not taken");
                }
                Address = await Ready.Task;
            }
            finally
            {
                Host.Changed -= StartChanged;
            }
            if (Address == null || Host.State != WebInterfaceState.Running)
            {
                return Failed("web-start", "failed " + Runtime + " port=" + PortText,
                    "the web interface did not start: " + (Card.ProblemText ?? "no reason was given"));
            }
            string Listen = Host.OnNetwork || Host.ListenAddress != null ? "network" : "this-computer";
            _Lines.Add(("web-start", "running " + Runtime + " listen=" + Listen + " port=" + PortText + " starts=" + Host.Starts.ToString(CultureInfo.InvariantCulture)));
            if (Listen != "this-computer" || Host.Starts != 1)
            {
                return "the web interface did not start once on this computer only";
            }

            // web-ready: where a browser opens it, the setup code on the screen, the browser asked once after it listened
            _Window.UpdateLayout();
            _Code = Host.SetupCode;
            ScreenOnlyText? CodeText = View.FindControl<ScreenOnlyText>("ShownSetupCodeText");
            string Code = _Code == null ? "missing" : !CodeShape.IsMatch(_Code) ? "malformed"
                : CodeText is { IsEffectivelyVisible: true } && CodeText.Text == _Code && Card.ShownCode == _Code ? "on-screen" : "not-shown";
            string Browser = _Launches == 1 && _LaunchState == WebInterfaceState.Running && Equals(_Launched, Address) && Card.BrowserWarning == null
                ? "asked-once-after-ready,not-opened" : "asked-" + _Launches.ToString(CultureInfo.InvariantCulture) + "-times";
            string Expected = "http://127.0.0.1:" + PortText + "/";
            _Lines.Add(("web-ready", (Address.AbsoluteUri == Expected && Code == "on-screen" && Browser.StartsWith("asked-once", StringComparison.Ordinal) ? "yes" : "no")
                + " address=" + Address.AbsoluteUri + " setup-code=" + Code + " browser=" + Browser));
            if (Address.AbsoluteUri != Expected || Code != "on-screen" || !Browser.StartsWith("asked-once", StringComparison.Ordinal))
            {
                return "the web interface was not ready as expected (its address, its setup code on the screen and the browser asked once)";
            }

            // web-health: the web UI as a browser on this computer and a stranger see it, on a worker thread
            _Waiting("the web interface to answer");
            string ConfigPath = _ViewModel.ConfigPath;
            (bool Healthy, string Health) = await Task.Run(() => Answers(Port));
            _KeysRead = await Task.Run(() => ReadKeys(Path.Join(ConfigPath, "Web.keys"), _KeyValues));
            _Lines.Add(("web-health", Health));
            if (!Healthy)
            {
                return "the web interface did not answer as expected: " + Health;
            }

            // web-stop: the card's Stop, and the card as a new start finds it
            _Waiting("the web interface to stop");
            var Stopped = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            void StopChanged()
            {
                if (Host.State is WebInterfaceState.Stopped or WebInterfaceState.Failed)
                {
                    Stopped.TrySetResult(Host.State == WebInterfaceState.Stopped);
                }
            }
            Host.Changed += StopChanged;
            try
            {
                if (StopButton is not { IsEffectivelyVisible: true, IsEffectivelyEnabled: true })
                {
                    return Failed("web-stop", "no state=" + Host.State, "the card's Stop was not available while the web interface ran");
                }
                StopButton.Command!.Execute(null);
                await Stopped.Task;
            }
            finally
            {
                Host.Changed -= StopChanged;
            }
            _Window.UpdateLayout();
            bool Cleared = Host.SetupCode == null && Card.ShownCode == null && View.FindControl<StackPanel>("SetupCodePanel") is { IsVisible: false };
            string StopLine = (Host.State == WebInterfaceState.Stopped && !Host.IsOn && Host.Address == null && Cleared && ThisComputer.IsChecked == true && Host.Starts == 1 ? "stopped" : "failed")
                + " state=" + Host.State + " address=" + (Host.Address == null ? "none" : "kept") + " setup-code=" + (Cleared ? "cleared" : "kept")
                + " listen=" + (ThisComputer.IsChecked == true ? "this-computer" : "network") + " starts=" + Host.Starts.ToString(CultureInfo.InvariantCulture);
            _Lines.Add(("web-stop", StopLine));
            if (!StopLine.StartsWith("stopped ", StringComparison.Ordinal))
            {
                return "the web interface did not stop as expected: " + StopLine;
            }

            // web-released: nothing listens at the port on either loopback address, and nothing started it again
            _Waiting("the web interface's port to be released");
            (string V4, string V6) = await Task.Run(() => (Connect(IPAddress.Loopback, Port), Connect(IPAddress.IPv6Loopback, Port)));
            string Again = Host.State == WebInterfaceState.Stopped && Host.Starts == 1 && !Host.IsOn ? "none" : "started";
            bool Released = V4 == "refused" && V6 == "refused" && Again == "none";
            _Lines.Add(("web-released", (Released ? "yes" : "no") + " ipv4=" + V4 + " ipv6=" + V6 + " restart=" + Again));
            if (!Released)
            {
                return "the web interface's port was not released, or it started again";
            }
            return null;
        }

        private string Failed(string Key, string Value, string Reason)
        {
            _Lines.Add((Key, Value));
            return Reason;
        }

        // the window's launcher while the probe runs: records the card's request and opens nothing
        private Task<bool> Launch(Uri Address)
        {
            _Launches++;
            _LaunchState = _ViewModel.WebHost?.State ?? WebInterfaceState.Stopped;
            _Launched ??= Address;
            _Ready?.TrySetResult(Address);
            return Task.FromResult(true);
        }

        // The health answer on both loopback addresses, a page without the password, and a request for another host name; no proxy, no
        // redirect followed, no cookie kept, every address an IP address (no name is resolved)
        internal static (bool Passed, string Line) Answers(int Port)
        {
            using var Handler = new SocketsHttpHandler { UseProxy = false, AllowAutoRedirect = false, UseCookies = false, ConnectTimeout = RequestTimeout };
            using var Client = new HttpClient(Handler) { Timeout = RequestTimeout };
            string At = Port.ToString(CultureInfo.InvariantCulture);
            bool Session = false;
            (string Status, string Body, string? Location) Ask(string Url, string? Host = null)
            {
                try
                {
                    using var Request = new HttpRequestMessage(HttpMethod.Get, Url);
                    if (Host != null)
                    {
                        Request.Headers.Host = Host;
                    }
                    using HttpResponseMessage Response = Client.Send(Request);
                    if (Response.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? Cookies) && Cookies.Any(C => C.Contains("campertron-session-", StringComparison.Ordinal)))
                    {
                        Session = true;
                    }
                    using var Reader = new StreamReader(Response.Content.ReadAsStream());
                    string Body = Reader.ReadToEnd();
                    return (((int)Response.StatusCode).ToString(CultureInfo.InvariantCulture), Body, Response.Headers.Location?.OriginalString);
                }
                catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException)
                {
                    return ("unreachable", string.Empty, null);
                }
            }
            (string V4, string V4Body, _) = Ask("http://127.0.0.1:" + At + HealthPath);
            (string V6, string V6Body, _) = Ask("http://[::1]:" + At + HealthPath);
            (string Page, _, string? Location) = Ask("http://127.0.0.1:" + At + "/");
            (string Foreign, _, _) = Ask("http://127.0.0.1:" + At + HealthPath, ForeignHost);
            string Body = V4Body == "ok" && V6Body == "ok" ? "ok" : "other";
            string Pages = Page == "302" && Location == "/setup" ? "setup" : "open-" + Page;
            bool Passed = V4 == "200" && V6 == "200" && Body == "ok" && Pages == "setup" && Foreign == "400" && !Session;
            return (Passed, (Passed ? "ok" : "failed") + " ipv4=" + V4 + " ipv6=" + V6 + " body=" + Body + " pages=" + Pages + " host-check=" + Foreign
                + " session-cookies=" + (Session ? "set" : "none"));
        }

        // A connection to the port: refused (nothing listens), open, or another outcome, within RequestTimeout
        internal static string Connect(IPAddress Address, int Port)
        {
            using var Socket = new Socket(Address.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
            using var Cancel = new CancellationTokenSource(RequestTimeout);
            try
            {
                Socket.ConnectAsync(new IPEndPoint(Address, Port), Cancel.Token).AsTask().GetAwaiter().GetResult();
                return "open";
            }
            catch (SocketException ex) when (ex.SocketErrorCode == SocketError.ConnectionRefused)
            {
                return "refused";
            }
            catch (OperationCanceledException)
            {
                return "timeout";
            }
            catch (SocketException)
            {
                return "unreachable";
            }
        }

        // The web UI's key values (each key file's <value>), to be looked for in the output; true when at least one was read
        private static bool ReadKeys(string Folder, List<string> Values)
        {
            try
            {
                foreach (string File in Directory.GetFiles(Folder, "*.xml"))
                {
                    foreach (XElement Value in XDocument.Load(File).Descendants("value"))
                    {
                        if (!string.IsNullOrWhiteSpace(Value.Value))
                        {
                            Values.Add(Value.Value.Trim());
                        }
                    }
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Xml.XmlException)
            {
                return false;
            }
            return Values.Count > 0;
        }

        // A free port of this computer's loopback addresses (127.0.0.1 and ::1), from 1024 up: the system's choice on 127.0.0.1, also
        // free on ::1, then released for the start; never a wildcard address
        internal static int FreeLoopbackPort()
        {
            for (int Attempt = 0; Attempt < 20; Attempt++)
            {
                var V4 = new TcpListener(IPAddress.Loopback, 0);
                V4.Start();
                try
                {
                    int Port = ((IPEndPoint)V4.LocalEndpoint).Port;
                    if (Port < CampertronWeb.WebInterfaceHost.MinPort)
                    {
                        continue;
                    }
                    var V6 = new TcpListener(IPAddress.IPv6Loopback, Port);
                    try
                    {
                        V6.Start();
                    }
                    catch (SocketException)
                    {
                        continue;
                    }
                    V6.Stop();
                    return Port;
                }
                finally
                {
                    V4.Stop();
                }
            }
            throw new InvalidOperationException("no free port of this computer's loopback addresses was found");
        }

        // At the process's end: whether the output (standard output and standard error) holds the setup code, a key's value or the path
        // of the keys or the password file. The line names which, never the value
        internal (bool Clean, string Line) Secrets(string Written)
        {
            bool Code = _Code != null && Written.Contains(_Code, StringComparison.Ordinal);
            bool Keys = _KeyValues.Any(V => Written.Contains(V, StringComparison.Ordinal));
            bool Paths = _Paths.Any(P => Written.Contains(P, StringComparison.Ordinal));
            bool Checked = _Code != null && _KeysRead;
            bool Clean = Checked && !Code && !Keys && !Paths;
            return (Clean, (Clean ? "none" : Checked ? "found" : "unchecked") + " setup-code=" + (Code ? "present" : "absent") + " keys=" + (!_KeysRead ? "unread" : Keys ? "present" : "absent")
                + " paths=" + (Paths ? "present" : "absent"));
        }
    }
}
