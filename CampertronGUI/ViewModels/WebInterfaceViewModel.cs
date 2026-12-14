using CampertronLibrary.function.WebAccess;
using CampertronWeb;
using ReactiveUI.Reactive;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Threading.Tasks;

namespace Campertron.ViewModels
{
    // What the Web interface card learns from the window (v0.7.0's PR C): whether the automatic restart after a refresh is under way
    // (D62; a web interface started then would end with this process) and the window's launcher (MainWindow gives it)
    internal sealed class WebInterfaceFacts
    {
        internal Func<bool> IsRestarting { get; init; } = () => false;
        internal Func<Func<Uri, Task<bool>>?> WindowLauncher { get; init; } = () => null;
    }

    // Settings > System > Web interface (v0.7.0's PR C; D195 M2, M4, M5, M7; D197; business-rules-gui §52): the desktop-only card of the
    // web interface the application hosts (DesktopWebHost). The port of this start (8790 unless the user types another, from 1024 to
    // 65535, kept in memory only), Start, Stop, the state in words (announced when it changes, AnnouncedText), the address with Open
    // in browser and Copy address while it runs, the hosted web UI's own fixed words when a start failed or it ended without Stop, and
    // the one-time setup code while a password is required and none is set: on the screen only (ScreenOnlyText), copied only by Copy
    // the setup code and spelled only by Spell the setup code, as Beam's pairing code (ER-50, D151). The browser opens once after each
    // start that succeeded, never before the web interface listens; a launch that fails is a warning with the address, the web interface
    // keeps running, and Open in browser tries again. Nothing here starts, stops or reads the monitoring.
    // Since PR D (D195 M4, D198): where it listens, for one start: This computer only (each start begins there) or Local network, with
    // one address of this computer from the list read when the user chooses it (or Refresh the list), never every address. The
    // address is checked again at Start; one this computer no longer has is said, the list read again, and nothing starts or falls
    // back. With the local network and Web.yaml's password off, Start first asks D81's confirmation (WebAccessRule's warning), each
    // time; a change of the choice, the address or the port takes a question back. When a start has ended (stopped or failed) the
    // choice is This computer only again; nothing of it is saved. While it runs on the local network, the card's look on its timer
    // says when this computer no longer has the address (the state's words), and nothing stops or moves it.
    public sealed class WebInterfaceViewModel : ViewModelBase
    {
        internal static readonly TimeSpan PasswordCheckInterval = TimeSpan.FromSeconds(2);

        private readonly DesktopWebHost _Host;
        private readonly WebInterfaceFacts _Facts;
        private IDisposable? _Ticker;
        private bool _Detached;

        internal WebInterfaceViewModel(DesktopWebHost Host, WebInterfaceFacts Facts)
        {
            _Host = Host;
            _Facts = Facts;
            StartCommand = new RelayCommand(Start, () => CanStart);
            StopCommand = new RelayCommand(Stop, () => CanStop);
            OpenCommand = new RelayCommand(() => _ = OpenAsync(), () => IsRunning);
            CopyAddressCommand = new RelayCommand(() => _ = CopyAsync(false), () => IsRunning);
            CopyCodeCommand = new RelayCommand(() => _ = CopyAsync(true), () => HasShownCode);
            SpellCodeCommand = new RelayCommand(SpellCode, () => HasShownCode);
            RefreshAddressesCommand = new RelayCommand(RefreshAddresses, () => CanChooseAddress);
            ConfirmNoPasswordCommand = new RelayCommand(ConfirmNoPassword, () => IsConfirmingNoPassword && CanStart);
            CancelNoPasswordCommand = new RelayCommand(CancelNoPassword, () => IsConfirmingNoPassword);
            Host.Changed += HostChanged;
            Host.Ready += HostReady;
            Read();
        }

        internal DesktopWebHost Host => _Host;

        // set by the view: the clipboard (a deliberate copy, never by itself)
        internal Func<string, Task<bool>>? CopyText { get; set; }
        // where the view puts the focus (the spelled code)
        internal event Action<string>? FocusField;

        public RelayCommand StartCommand { get; }
        public RelayCommand StopCommand { get; }
        public RelayCommand OpenCommand { get; }
        public RelayCommand CopyAddressCommand { get; }
        public RelayCommand CopyCodeCommand { get; }
        public RelayCommand SpellCodeCommand { get; }
        public RelayCommand RefreshAddressesCommand { get; }
        public RelayCommand ConfirmNoPasswordCommand { get; }
        public RelayCommand CancelNoPasswordCommand { get; }

        // ---- where it listens, for this start only (D198) ----

        private bool _OnNetwork;
        // This computer only: the start of every start (and of every window), and the choice again once a start has ended
        public bool ThisComputerOnly
        {
            get => !_OnNetwork;
            set
            {
                if (value)
                {
                    SetNetwork(false);
                }
            }
        }

        // Local network: the user's deliberate choice, for one start; this computer's addresses are read when it is chosen
        public bool LocalNetwork
        {
            get => _OnNetwork;
            set
            {
                if (value)
                {
                    SetNetwork(true);
                }
            }
        }

        private IReadOnlyList<WebAddressChoice> _Addresses = Array.Empty<WebAddressChoice>();
        // this computer's addresses on its local network, as read last (empty until Local network is chosen)
        public IReadOnlyList<WebAddressChoice> Addresses
        {
            get => _Addresses;
            private set
            {
                this.RaiseAndSetIfChanged(ref _Addresses, value);
                this.RaisePropertyChanged(nameof(HasNoAddresses));
            }
        }

        // the list was read and holds no address the web interface can use
        public bool HasNoAddresses => _OnNetwork && _Addresses.Count == 0;

        private WebAddressChoice? _SelectedAddress;
        // the address the user chose; none until they choose one (never one chosen for them)
        public WebAddressChoice? SelectedAddress
        {
            get => _SelectedAddress;
            set
            {
                if (ReferenceEquals(_SelectedAddress, value))
                {
                    return;
                }
                this.RaiseAndSetIfChanged(ref _SelectedAddress, value);
                if (value != null)
                {
                    AddressError = null;
                }
                CancelNoPassword();
            }
        }

        public bool CanChooseAddress => _OnNetwork && CanEditPort && !_Detached;

        private string? _AddressError;
        public string? AddressError
        {
            get => _AddressError;
            private set
            {
                this.RaiseAndSetIfChanged(ref _AddressError, value);
                this.RaisePropertyChanged(nameof(HasAddressError));
            }
        }
        public bool HasAddressError => AddressError != null;

        private void SetNetwork(bool On)
        {
            if (_OnNetwork != On && CanEditPort && !_Detached)
            {
                _OnNetwork = On;
                AddressError = null;
                CancelNoPassword();
                if (On)
                {
                    ReadAddresses();
                }
                else
                {
                    _SelectedAddress = null;
                    Addresses = Array.Empty<WebAddressChoice>();
                }
            }
            RaiseNetwork();
        }

        // this computer's addresses now; the chosen one stays chosen while the computer still has it
        private void ReadAddresses()
        {
            IReadOnlyList<WebLocalAddress> Read;
            try
            {
                Read = _Host.LocalAddresses();
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                // the system couldn't say: no address offered
                Read = Array.Empty<WebLocalAddress>();
            }
            List<WebAddressChoice> Choices = Read.Select(A => new WebAddressChoice(A)).ToList();
            WebAddressChoice? Kept = _SelectedAddress == null ? null : Choices.FirstOrDefault(C => C.Address.Equals(_SelectedAddress.Address));
            Addresses = Choices;
            _SelectedAddress = Kept;
            this.RaisePropertyChanged(nameof(SelectedAddress));
        }

        // Refresh the list
        public void RefreshAddresses()
        {
            if (!CanChooseAddress)
            {
                return;
            }
            AddressError = null;
            CancelNoPassword();
            ReadAddresses();
            RaiseNetwork();
        }

        private void RaiseNetwork()
        {
            foreach (string Name in new[] { nameof(ThisComputerOnly), nameof(LocalNetwork), nameof(HasNoAddresses), nameof(CanChooseAddress), nameof(SelectedAddress) })
            {
                this.RaisePropertyChanged(Name);
            }
            RefreshAddressesCommand?.Refresh();
        }

        // a start has ended: the next one begins on this computer only (D198: the choice is for one start)
        private void ResetNetwork()
        {
            _OnNetwork = false;
            _SelectedAddress = null;
            Addresses = Array.Empty<WebAddressChoice>();
            AddressError = null;
            CancelNoPassword();
            RaiseNetwork();
        }

        // ---- the confirmation without a password on the local network (D81's, at each such start) ----

        private (int Port, IPAddress Address)? _Asked;
        public bool IsConfirmingNoPassword => _Asked != null;

        // where the view puts the focus when the question opens or closes
        internal event Action<bool>? ConfirmationChanged;

        public void ConfirmNoPassword()
        {
            if (_Asked is not (int Port, IPAddress Address) || !CanStart)
            {
                return;
            }
            StartNow(Port, Address, true);
        }

        // Don't start (Escape), or a change of what was asked about: nothing starts
        public void CancelNoPassword()
        {
            if (_Asked == null)
            {
                return;
            }
            SetAsked(null);
        }

        private void SetAsked((int Port, IPAddress Address)? Asked)
        {
            bool Was = _Asked != null;
            _Asked = Asked;
            // the view hears it before the question is hidden, while the focus is still in it
            if (Was != (_Asked != null))
            {
                ConfirmationChanged?.Invoke(_Asked != null);
            }
            this.RaisePropertyChanged(nameof(IsConfirmingNoPassword));
            ConfirmNoPasswordCommand?.Refresh();
            CancelNoPasswordCommand?.Refresh();
        }

        // ---- the port, for this start only ----

        private string _PortText = WebInterfaceHostDefaults.Port.ToString(CultureInfo.InvariantCulture);
        public string PortText
        {
            get => _PortText;
            set
            {
                string Before = _PortText;
                this.RaiseAndSetIfChanged(ref _PortText, value ?? string.Empty);
                // a correction clears the error the last Start showed
                if (PortError != null && ParsePort(_PortText) != null)
                {
                    PortError = null;
                }
                // the question was about the port as it was
                if (!string.Equals(Before, _PortText, StringComparison.Ordinal))
                {
                    CancelNoPassword();
                }
            }
        }

        private string? _PortError;
        public string? PortError
        {
            get => _PortError;
            private set
            {
                this.RaiseAndSetIfChanged(ref _PortError, value);
                this.RaisePropertyChanged(nameof(HasPortError));
            }
        }
        public bool HasPortError => PortError != null;

        // digits only, from 1024 to 65535 (no sign, space or other numbering), else null
        internal static int? ParsePort(string? Text)
        {
            string Trimmed = (Text ?? string.Empty).Trim();
            if (Trimmed.Length == 0 || Trimmed.Length > 5)
            {
                return null;
            }
            foreach (char C in Trimmed)
            {
                if (C < '0' || C > '9')
                {
                    return null;
                }
            }
            int Port = int.Parse(Trimmed, NumberStyles.None, CultureInfo.InvariantCulture);
            return Port >= WebInterfaceHost.MinPort && Port <= WebInterfaceHost.MaxPort ? Port : null;
        }

        // ---- the state ----

        public WebInterfaceState State => _Host.State;
        public bool IsRunning => State == WebInterfaceState.Running;
        public bool IsOn => _Host.IsOn;
        public bool CanEditPort => State is WebInterfaceState.Stopped or WebInterfaceState.Failed;
        public bool CanStart => !_Detached && CanEditPort && UnavailableReason == null;
        public bool CanStop => !_Detached && State is WebInterfaceState.Starting or WebInterfaceState.Running;

        // why Start can't be used now, or null
        public string? UnavailableReason => CanEditPort && _Facts.IsRestarting() ? DesktopWebWording.RestartingUnavailable : null;
        public bool HasUnavailableReason => UnavailableReason != null;

        public string StateText => DesktopWebWording.StateText(State, AddressText, _Host.OnNetwork, _Host.AddressGone);
        // what a screen reader is told of: the state, not each word (AnnouncedText); on the local network, also that this computer
        // no longer has the address, or has it again
        public string Announcement => State == WebInterfaceState.Running && _Host.OnNetwork && _Host.AddressGone ? "RunningAddressGone" : State.ToString();
        // the last start listens on the local network (D198)
        public bool OnNetwork => _Host.OnNetwork;
        public string? AddressText => _Host.Address?.AbsoluteUri;
        public string? ProblemText => DesktopWebWording.ProblemText(_Host.Problem);
        public bool HasProblem => ProblemText != null;
        // a failed start is an error; an end without Stop is a warning
        public string ProblemSeverity => State == WebInterfaceState.Failed ? MessageSeverity.Error : MessageSeverity.Warning;

        // ---- the setup code ----

        public string? ShownCode => _Host.SetupCode;
        public bool HasShownCode => ShownCode != null;
        // a password is required and none is set, but no code reached this card: the way back (D195 M7)
        public bool CodeIsMissing => IsRunning && ShownCode == null && _CodeMissing;
        private bool _CodeMissing;

        private string? _SpelledCode;
        public string? SpelledCode
        {
            get => _SpelledCode;
            private set
            {
                this.RaiseAndSetIfChanged(ref _SpelledCode, value);
                this.RaisePropertyChanged(nameof(HasSpelledCode));
            }
        }
        public bool HasSpelledCode => SpelledCode != null;

        // ---- the browser and the copies ----

        private string? _BrowserWarning;
        public string? BrowserWarning
        {
            get => _BrowserWarning;
            private set
            {
                this.RaiseAndSetIfChanged(ref _BrowserWarning, value);
                this.RaisePropertyChanged(nameof(HasBrowserWarning));
            }
        }
        public bool HasBrowserWarning => BrowserWarning != null;

        private string? _CopyStatus;
        public string? CopyStatus
        {
            get => _CopyStatus;
            private set
            {
                this.RaiseAndSetIfChanged(ref _CopyStatus, value);
                this.RaisePropertyChanged(nameof(HasCopyStatus));
            }
        }
        public bool HasCopyStatus => CopyStatus != null;

        // how often the browser was asked to open the address (tests)
        internal int BrowserOpenings { get; private set; }

        // ---- the actions ----

        // Start: the port is checked; on the local network the chosen address too (this computer has it now) and, with the password
        // off, the confirmation is asked first; then the application's web interface starts (on its own thread); the card follows its
        // state
        public void Start()
        {
            if (!CanStart)
            {
                return;
            }
            if (ParsePort(PortText) is not int Port)
            {
                PortError = DesktopWebWording.PortError;
                return;
            }
            PortError = null;
            IPAddress? Address = null;
            if (_OnNetwork)
            {
                if (_SelectedAddress is not WebAddressChoice Chosen)
                {
                    CancelNoPassword();
                    AddressError = _Addresses.Count == 0 ? DesktopWebWording.NoAddresses : DesktopWebWording.ChooseAddress;
                    return;
                }
                if (!HasNow(Chosen.Address))
                {
                    CancelNoPassword();
                    ReadAddresses();
                    RaiseNetwork();
                    AddressError = DesktopWebWording.AddressNoLonger;
                    return;
                }
                Address = Chosen.Address;
                if (_Host.PasswordIsOff())
                {
                    AddressError = null;
                    SetAsked((Port, Address));
                    return;
                }
            }
            StartNow(Port, Address, false);
        }

        private bool HasNow(IPAddress Address)
        {
            try
            {
                return _Host.HasAddress(Address);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                // the system couldn't say: the start's own check before its bind decides
                return true;
            }
        }

        private void StartNow(int Port, IPAddress? Address, bool NoPasswordConfirmed)
        {
            SetAsked(null);
            AddressError = null;
            BrowserWarning = null;
            CopyStatus = null;
            SpelledCode = null;
            _CodeMissing = false;
            _StartTaken |= _Host.Start(Port, Address, NoPasswordConfirmed);
            Read();
        }

        // a start was taken and hasn't ended yet (the choice of where it listens is for it)
        private bool _StartTaken;

        // Stop: a start under way is canceled; a running web interface stops (on its own thread)
        public void Stop()
        {
            if (!CanStop)
            {
                return;
            }
            _ = _Host.Stop();
            Read();
        }

        // Open in browser: the address again in the default browser, on request
        public Task OpenAsync() => Open(_Host.Address);

        private async Task Open(Uri? Address)
        {
            if (_Detached || Address == null)
            {
                return;
            }
            BrowserOpenings++;
            bool Opened;
            try
            {
                Func<Uri, Task<bool>>? Launcher = _Host.Seams.OpenBrowser ?? _Facts.WindowLauncher();
                Opened = Launcher != null && await Launcher(Address);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                // the platform's launcher failed: said in fixed words (its message is never shown)
                Opened = false;
            }
            if (_Detached || !ReferenceEquals(Address, _Host.Address))
            {
                // the web interface stopped or started again meanwhile: nothing to say of this address
                return;
            }
            BrowserWarning = Opened ? null : DesktopWebWording.BrowserFailed(Address.AbsoluteUri);
        }

        private async Task CopyAsync(bool Code)
        {
            string? Text = Code ? ShownCode : AddressText;
            if (Text == null)
            {
                return;
            }
            bool Copied = CopyText != null && await CopyText(Text);
            if (_Detached)
            {
                return;
            }
            CopyStatus = Code ? (Copied ? DesktopWebWording.CodeCopied : DesktopWebWording.CodeNotCopied)
                : (Copied ? DesktopWebWording.AddressCopied : DesktopWebWording.AddressNotCopied);
        }

        // Spell the setup code: shown once more, one character at a time, where the focus goes next (never a live region)
        public void SpellCode()
        {
            if (ShownCode is not string Code)
            {
                return;
            }
            SpelledCode = DesktopWebWording.Spelled(Code);
            FocusField?.Invoke("SpelledSetupCodeText");
        }

        // ---- the web interface's news, on the UI thread ----

        private void HostChanged()
        {
            if (_Detached)
            {
                return;
            }
            Read();
        }

        // a start succeeded: the browser opens once, after the web interface listens
        private void HostReady(Uri Address)
        {
            if (_Detached)
            {
                return;
            }
            _ = Open(Address);
        }

        // each few seconds while it runs: a code no longer needed goes, a code that never came is said
        internal void CheckPassword()
        {
            if (_Detached || !IsRunning)
            {
                return;
            }
            _Host.PasswordChecked();
            _Host.LookAtAddress();
            bool Missing = ShownCode == null && _Host.AwaitsPassword;
            if (Missing != _CodeMissing)
            {
                _CodeMissing = Missing;
                this.RaisePropertyChanged(nameof(CodeIsMissing));
            }
        }

        private string? _ShownCodeBefore;

        private void Read()
        {
            if (_StartTaken && State is WebInterfaceState.Stopped or WebInterfaceState.Failed)
            {
                _StartTaken = false;
                ResetNetwork();
            }
            if (!IsRunning)
            {
                _CodeMissing = false;
                BrowserWarning = null;
                StopTicker();
            }
            else
            {
                StartTicker();
            }
            if (!string.Equals(_ShownCodeBefore, ShownCode, StringComparison.Ordinal))
            {
                // a new code (or none): its spelling and its copy's status were the old one's
                _ShownCodeBefore = ShownCode;
                SpelledCode = null;
                if (CopyStatus == DesktopWebWording.CodeCopied || CopyStatus == DesktopWebWording.CodeNotCopied)
                {
                    CopyStatus = null;
                }
            }
            foreach (string Name in new[] { nameof(State), nameof(IsRunning), nameof(IsOn), nameof(CanEditPort), nameof(CanStart), nameof(CanStop), nameof(UnavailableReason),
                nameof(HasUnavailableReason), nameof(StateText), nameof(Announcement), nameof(AddressText), nameof(ProblemText), nameof(HasProblem), nameof(ProblemSeverity),
                nameof(ShownCode), nameof(HasShownCode), nameof(CodeIsMissing), nameof(OnNetwork), nameof(CanChooseAddress) })
            {
                this.RaisePropertyChanged(Name);
            }
            RefreshCommands();
        }

        // the automatic restart began or ended (the campground data card), or the window's close asks
        internal void FactsChanged() => Read();

        private void RefreshCommands()
        {
            StartCommand.Refresh();
            StopCommand.Refresh();
            OpenCommand.Refresh();
            CopyAddressCommand.Refresh();
            CopyCodeCommand.Refresh();
            SpellCodeCommand.Refresh();
            RefreshAddressesCommand.Refresh();
            ConfirmNoPasswordCommand.Refresh();
            CancelNoPasswordCommand.Refresh();
        }

        private void StartTicker()
        {
            // its first look a tick after the start: the start's code is on its way to this thread (never a missing code's flash)
            if (_Ticker == null && !_Detached)
            {
                _Ticker = _Host.Seams.Ticker(PasswordCheckInterval, CheckPassword);
            }
        }

        private void StopTicker()
        {
            _Ticker?.Dispose();
            _Ticker = null;
        }

        // The window closed: nothing the web interface says later changes this card (the application stops it: DesktopWebHost)
        internal void Detach()
        {
            _Detached = true;
            _Host.Changed -= HostChanged;
            _Host.Ready -= HostReady;
            StopTicker();
            RefreshCommands();
        }
    }

    // One address of this computer on the card's list (D198): the address and its network connection's name, as the list shows it
    public sealed class WebAddressChoice
    {
        internal WebAddressChoice(WebLocalAddress Found)
        {
            Address = Found.Address;
            Text = Found.ToString();
        }

        internal IPAddress Address { get; }
        public string Text { get; }
        public override string ToString() => Text;
    }

    // the default port, as web mode's (8790, D85)
    internal static class WebInterfaceHostDefaults
    {
        internal const int Port = CampertronLibrary.function.WebAccess.WebArguments.DefaultPort;
    }
}
