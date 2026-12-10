using Avalonia.Threading;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Beam.Flow;
using CampertronLibrary.function.Transfer.Flow;
using ReactiveUI.Reactive;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using BF = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording;
using F = CampertronLibrary.function.Transfer.Flow.TransferFlowWording;
using W = Campertron.DesktopTransferWording;

namespace Campertron.ViewModels
{
    // one of this computer's own addresses a "Local network" receiver may listen on, as the list shows it
    public sealed class BeamAddressOption
    {
        internal BeamAddressOption(BeamReceiveAddress Address)
        {
            this.Address = Address;
            Label = TransferViewModel.Visible(BF.AddressChoice(Address.Text, Address.InterfaceName));
        }

        internal BeamReceiveAddress Address { get; }
        public string Label { get; }
        public override string ToString() => Label;
    }

    // Settings > System > Export and Import's Beam (v0.4.0's phase 22b, D151; business-rules-gui §46; business-rules-settings §50): the
    // desktop GUI's adapter of Beam's shared flow (Beam/Flow) and, for what arrives, of the card's own import, and nothing more. Every
    // rule is the flow's or the transfer core's: the address, the port and the code (BeamFlowRules), the receiver's and the send's
    // states, limits and sentences (BeamReceiveFlow, BeamSendFlow, BeamFlowWording), the choices and the package (TransferExportChoices,
    // TransferExportFlow.Package), and the import of what arrived (the card's ImportChoices, ImportPreview and apply: the core's preview,
    // the local confirmation, the core's apply with this window's facts). No socket, protocol, package, reader, preview or apply of its own.
    //  - The application owns Beam (one BeamApplication for the card, which lives as long as the window): leaving the tab stops
    //    nothing; the window's close asks first while a receiver is on, a send runs or settings that arrived wait (the window's
    //    Beam question, MainWindowViewModel), then stops it and discards what arrived; an apply is waited for as an Import's is.
    //  - Send: the Export's check boxes (a secret only by its own box); since v0.6.1 (D189) where the receiving Campertron is
    //    (This computer or Another computer, two radio buttons, neither checked until chosen; the shared question, words and
    //    rules), then that choice's instruction and fields: for Another computer the address it shows, for either its port (8791
    //    to start with); the code in a masked box; Send… and its question (Don't send first); the steps' words and Cancel; the
    //    receipt, delivery only. This computer's own addresses are never offered as a destination.
    //  - Receive: This computer only (checked) or Local network and one of this computer's addresses; the port; Start the receiver.
    //    While it listens: where, the port, the code (shown on screen; to assistive technology only through Spell the pairing code;
    //    copied only by Copy), the time left with the last minute's warning, a line for each change, Stop the receiver (Escape).
    //  - Nothing starts by itself: no receiver or send without the person's button; nothing is saved.
    public sealed partial class TransferViewModel
    {
        private BeamApplication? _Beam;
        private BeamSendFlow? _Sending;
        private BeamReceiveFlow? _Receiving;
        private BeamReceivedPackage? _Received;
        private DispatcherTimer? _BeamTimer;
        private BeamReceiveState? _LastReceiveState;
        private int _FailedSaid;
        private int _OtherVersionSaid;
        private bool _CancelAsked;

        // this card's Beam: made at its first use, disposed at the window's end. The desktop GUI is a native application: since
        // v0.6.1 (D188, ER-50) its Beam is told so in so many words, whatever the environment says, so this card never takes a
        // container's receive, for which it has no field. Were its Beam a container's all the same, the flow refuses its receiver
        // in fixed words before anything is bound (BeamReceiveFlow.Start), and the card says so at the port, as any refusal
        private BeamApplication BeamApp => _Beam ??= (_Seams.NewBeam ?? (() => new BeamApplication(InContainer: false)))();

        // the view's clipboard (set by the view; tests give theirs): a deliberate copy of a text, true when it was copied
        internal Func<string, Task<bool>>? CopyText { get; set; }

        // a field the view gives the focus (a field with a problem), by its name
        internal event Action<string>? FocusField;

        public RelayCommand SendBeamCommand { get; private set; } = null!;
        public RelayCommand ReceiveBeamCommand { get; private set; } = null!;
        public RelayCommand ContinueToReceiverCommand { get; private set; } = null!;
        public RelayCommand AskToSendCommand { get; private set; } = null!;
        public RelayCommand SendNowCommand { get; private set; } = null!;
        public RelayCommand DontSendCommand { get; private set; } = null!;
        public RelayCommand BackToSendChoicesCommand { get; private set; } = null!;
        public RelayCommand StartReceiverCommand { get; private set; } = null!;
        public RelayCommand StopReceiverCommand { get; private set; } = null!;
        public RelayCommand CopyCodeCommand { get; private set; } = null!;
        public RelayCommand CopyAddressCommand { get; private set; } = null!;
        public RelayCommand CopyPortCommand { get; private set; } = null!;
        public RelayCommand SpellCodeCommand { get; private set; } = null!;

        // the flow's words the view binds (x:Static needs public constants; the words stay BeamFlowWording's)
        public const string BeamSendExplanation = BF.SendExplanation;
        public const string BeamNeverSent = BF.NeverSent;
        public const string BeamSecretsExplanation = BF.SecretsExplanation;
        public const string BeamDeliveryOnly = BF.DeliveryOnly;
        public const string BeamReceiveExplanation = BF.ReceiveExplanation;
        public const string BeamLocalNetworkNote = BF.LocalNetworkNote;
        public const string BeamCodeNote = BF.CodeNote;
        public const string BeamCameByBeam = BF.CameByBeam;
        public static string BeamPortHelp => BF.PortHelp;

        private void InitBeamCommands()
        {
            SendBeamCommand = new RelayCommand(BeginBeamSend, () => IsStart && CanAct);
            ReceiveBeamCommand = new RelayCommand(BeginBeamReceive, () => IsStart && CanAct);
            ContinueToReceiverCommand = new RelayCommand(ContinueToReceiver, () => IsBeamSendChoices && CanAct);
            AskToSendCommand = new RelayCommand(AskToSend, () => IsBeamSendTarget && CanAct && !IsConfirmingSend);
            SendNowCommand = new RelayCommand(SendNow, () => IsBeamSendTarget && CanAct && IsConfirmingSend);
            DontSendCommand = new RelayCommand(DontSend, () => IsConfirmingSend);
            BackToSendChoicesCommand = new RelayCommand(BackToSendChoices, () => IsBeamSendTarget && CanAct);
            StartReceiverCommand = new RelayCommand(StartReceiver, () => IsBeamReceiveSetup && CanAct);
            StopReceiverCommand = new RelayCommand(StopReceiver, () => IsBeamListening && !_CancelAsked);
            CopyCodeCommand = new RelayCommand(() => Copy(CopyWhat.Code), () => IsBeamListening && ShownCode != null);
            CopyAddressCommand = new RelayCommand(() => Copy(CopyWhat.Address), () => IsBeamListening && ListenAddresses.Count > 0);
            CopyPortCommand = new RelayCommand(() => Copy(CopyWhat.Port), () => IsBeamListening && ListenPort != null);
            SpellCodeCommand = new RelayCommand(SpellCode, () => IsBeamListening && ShownCode != null);
        }

        private void RefreshBeamCommands()
        {
            SendBeamCommand?.Refresh();
            ReceiveBeamCommand?.Refresh();
            ContinueToReceiverCommand?.Refresh();
            AskToSendCommand?.Refresh();
            SendNowCommand?.Refresh();
            DontSendCommand?.Refresh();
            BackToSendChoicesCommand?.Refresh();
            StartReceiverCommand?.Refresh();
            StopReceiverCommand?.Refresh();
            CopyCodeCommand?.Refresh();
            CopyAddressCommand?.Refresh();
            CopyPortCommand?.Refresh();
            SpellCodeCommand?.Refresh();
        }

        public bool IsBeamSendChoices => Stage == TransferStage.BeamSendChoices;
        public bool IsBeamSendTarget => Stage == TransferStage.BeamSendTarget;
        public bool IsBeamSending => Stage == TransferStage.BeamSending;
        public bool IsBeamSendResult => Stage == TransferStage.BeamSendResult;
        public bool IsBeamReceiveSetup => Stage == TransferStage.BeamReceiveSetup;
        public bool IsBeamListening => Stage == TransferStage.BeamListening;
        public bool IsBeamReceiveResult => Stage == TransferStage.BeamReceiveResult;
        // the import of what arrived by Beam (the card's import stages, with the line that says where it came from)
        public bool CameByBeam => _Received != null;

        private void RaiseBeamStages()
        {
            this.RaisePropertyChanged(nameof(IsBeamSendChoices));
            this.RaisePropertyChanged(nameof(IsBeamSendTarget));
            this.RaisePropertyChanged(nameof(IsBeamSending));
            this.RaisePropertyChanged(nameof(IsBeamSendResult));
            this.RaisePropertyChanged(nameof(IsBeamReceiveSetup));
            this.RaisePropertyChanged(nameof(IsBeamListening));
            this.RaisePropertyChanged(nameof(IsBeamReceiveResult));
            this.RaisePropertyChanged(nameof(CameByBeam));
            this.RaisePropertyChanged(nameof(ShowsCancel));
        }

        // ---- the window's close ----

        // a receiver is on, a send runs, or settings that arrived wait for their import (the window asks before its close)
        internal bool BeamHoldsClose =>
            (_Receiving != null && !_Receiving.View().Ended) || (_Sending != null && !_Sending.View().Ended) || (_Received != null && !_Received.Gone);

        // the window's close chosen by the person: a receiver or a send stopped, what arrived discarded, the card at its start
        internal void StopBeamForClose()
        {
            EndBeam();
            if (!IsBusy)
            {
                ResetCard();
            }
        }

        // every end of the window: a receiver or a send stops (the port closes before this returns) and what arrived is discarded
        private void EndBeam()
        {
            StopBeamTimer();
            _Sending?.Cancel();
            _Receiving?.Dispose();
            _Receiving = null;
            _Received?.Discard();
            _Received = null;
            ShownCode = null;
            SpelledCode = null;
            PairingCode = string.Empty;
            _Beam?.Dispose();
            _Beam = null;
        }

        // Cancel during a send or while a receiver listens stops it first (its end is shown, then Done); true when it did
        private bool CancelBeamFirst()
        {
            if (IsBeamSending && _Sending != null)
            {
                CancelSend();
                return true;
            }
            if (IsBeamListening && _Receiving != null)
            {
                StopReceiver();
                return true;
            }
            return false;
        }

        // the workflow ends: what Beam held is discarded (the application's Beam stays for the next one)
        private void DiscardBeam()
        {
            StopBeamTimer();
            _Sending?.Dispose();
            _Sending = null;
            _Receiving?.Dispose();
            _Receiving = null;
            _Received?.Discard();
            _Received = null;
            _CancelAsked = false;
            IsConfirmingSend = false;
            PairingCode = string.Empty;
            SendDestination = null;
            BeamAddress = string.Empty;
            BeamPort = BeamFlowRules.RecommendedPort.ToString(System.Globalization.CultureInfo.InvariantCulture);
            ClearSendErrors();
            BeamStepText = null;
            ShownCode = null;
            SpelledCode = null;
            ListenStatus = null;
            ListenAddresses = Array.Empty<string>();
            ListenPort = null;
            TimeLeftText = null;
            IsLastMinute = false;
            CopyStatus = null;
            ReceivePortError = null;
            ReceiveOnLocalNetwork = false;
            LocalAddresses.Clear();
            SelectedLocalAddress = null;
            NoLocalAddress = false;
            ReceivePort = BeamFlowRules.RecommendedPort.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        private void ResetCard() => Cancel();

        // ---- send ----

        // Send settings by Beam…: refused while an editor holds an unsaved change; else what the saved folder offers, read now, and
        // the Export's own choices (every file and offered search, no secret)
        public void BeginBeamSend()
        {
            if (!IsStart || !CanAct)
            {
                return;
            }
            Notice = null;
            if (_Facts.HasUnsavedChanges())
            {
                Say(BF.SendUnsaved, MessageSeverity.Error);
                return;
            }
            TransferExportChoices Choices = new TransferExportChoices(TransferExport.Offer(ConfigPath));
            if (!Choices.HasAnything)
            {
                Say(BF.NothingToSend, MessageSeverity.Info);
                return;
            }
            _Choices = Choices;
            NotOffered = Choices.SearchesNotOffered.Select(Name => F.SearchNotOffered(Visible(Name))).ToList();
            FillExportChoices(Choices);
            SetProblem(null);
            Stage = TransferStage.BeamSendChoices;
            RaiseExportFacts();
        }

        // Continue: the choices' problem first; then where the receiving Campertron is (D189), what that choice needs and the code
        public void ContinueToReceiver()
        {
            if (!IsBeamSendChoices || !CanAct || _Choices == null)
            {
                return;
            }
            if (_Choices.Problem is TransferFailure Nothing)
            {
                SetProblem(Nothing.Message);
                return;
            }
            SetProblem(null);
            ClearSendErrors();
            IsConfirmingSend = false;
            Stage = TransferStage.BeamSendTarget;
            RaiseSendSummary();
        }

        // Back to the choices from the receiver's fields: nothing is sent; the code typed is cleared
        public void BackToSendChoices()
        {
            if (!IsBeamSendTarget || !CanAct)
            {
                return;
            }
            PairingCode = string.Empty;
            IsConfirmingSend = false;
            ClearSendErrors();
            Stage = TransferStage.BeamSendChoices;
            ChoicesChanged(null);
        }

        // ---- where the receiving Campertron is (D189) ----

        // the words the view binds for the question and its choices (x:Static needs public constants; the words are the flow's)
        public const string DestinationQuestion = BF.DestinationQuestion;
        public const string DestinationThisComputer = BF.DestinationThisComputer;
        public const string DestinationAnotherComputer = BF.DestinationAnotherComputer;
        public const string DestinationAnotherComputerHelp = BF.DestinationAnotherComputerHelp;
        public const string ShownAddressField = BF.ShownAddressField;
        public const string ShownAddressHelp = BF.ShownAddressHelp;
        public const string ShownPortField = BF.ShownPortField;
        public static string ShownPortHelp => BF.ShownPortHelp;
        public const string SendRoles = BF.SendRoles;

        private BeamDestinationKind? _SendDestination;
        // the person's choice, none until made (never saved); the two radio buttons are its two views
        private BeamDestinationKind? SendDestination
        {
            get => _SendDestination;
            set
            {
                if (_SendDestination == value)
                {
                    return;
                }
                _SendDestination = value;
                this.RaisePropertyChanged(nameof(SendToThisComputer));
                this.RaisePropertyChanged(nameof(SendToAnotherComputer));
                this.RaisePropertyChanged(nameof(HasDestination));
                this.RaisePropertyChanged(nameof(DestinationInstruction));
                BeamDestinationError = null;
                RaiseSendSummary();
            }
        }
        // a radio button's check sets the choice; its uncheck (the other one was checked) changes nothing
        public bool SendToThisComputer
        {
            get => _SendDestination == BeamDestinationKind.ThisComputer;
            set
            {
                if (value && IsThisComputerOffered)
                {
                    SendDestination = BeamDestinationKind.ThisComputer;
                }
            }
        }
        public bool SendToAnotherComputer
        {
            get => _SendDestination == BeamDestinationKind.AnotherComputer;
            set
            {
                if (value)
                {
                    SendDestination = BeamDestinationKind.AnotherComputer;
                }
            }
        }
        public bool HasDestination => _SendDestination != null;
        // whether this card may send to This computer: always, the desktop GUI being native (D188 (10): its Beam is told it is
        // not in a container), by the flow's rule all the same; nothing of Beam is made to ask it (the card's Beam is made at its
        // first use), and the flow refuses This computer again at the send were a Beam a container's
        public bool IsThisComputerOffered => ThisComputerUnavailable == null;
        public string ThisComputerHelpText => ThisComputerUnavailable ?? BF.DestinationThisComputerHelp;
        private static string? ThisComputerUnavailable => BeamSendDestinations.Unavailable(InContainer: false, BeamDestinationKind.ThisComputer);
        // what the chosen destination needs, in the flow's words
        public string? DestinationInstruction => _SendDestination switch
        {
            BeamDestinationKind.ThisComputer => BF.ThisComputerInstruction,
            BeamDestinationKind.AnotherComputer => BF.AnotherComputerInstruction,
            _ => null
        };

        private string? _BeamDestinationError;
        public string? BeamDestinationError
        {
            get => _BeamDestinationError;
            private set
            {
                this.RaiseAndSetIfChanged(ref _BeamDestinationError, value);
                this.RaisePropertyChanged(nameof(HasBeamDestinationError));
            }
        }
        public bool HasBeamDestinationError => BeamDestinationError != null;

        // the destination as the shared rules judge the fields now (the address only for Another computer)
        private (BeamSendDestination? Destination, BeamDestinationProblems Problems) CheckDestination() =>
            BeamSendDestination.Check(InContainer: false, _SendDestination, _SendDestination == BeamDestinationKind.AnotherComputer ? BeamAddress : null, BeamPort);

        private string _BeamAddress = string.Empty;
        private string _BeamPort = BeamFlowRules.RecommendedPort.ToString(System.Globalization.CultureInfo.InvariantCulture);
        private string _PairingCode = string.Empty;
        // the receiving Campertron's IP address as the person types it, for Another computer (never a name: nothing is resolved)
        public string BeamAddress
        {
            get => _BeamAddress;
            set
            {
                this.RaiseAndSetIfChanged(ref _BeamAddress, value ?? string.Empty);
                RaiseSendSummary();
            }
        }
        public string BeamPort
        {
            get => _BeamPort;
            set
            {
                this.RaiseAndSetIfChanged(ref _BeamPort, value ?? string.Empty);
                RaiseSendSummary();
            }
        }
        // the pairing code, typed into a masked box; never shown, cleared when the send starts and at every end
        public string PairingCode
        {
            get => _PairingCode;
            set => this.RaiseAndSetIfChanged(ref _PairingCode, value ?? string.Empty);
        }

        private string? _BeamAddressError;
        private string? _BeamPortError;
        private string? _BeamCodeError;
        public string? BeamAddressError
        {
            get => _BeamAddressError;
            private set
            {
                this.RaiseAndSetIfChanged(ref _BeamAddressError, value);
                this.RaisePropertyChanged(nameof(HasBeamAddressError));
            }
        }
        public bool HasBeamAddressError => BeamAddressError != null;
        public string? BeamPortError
        {
            get => _BeamPortError;
            private set
            {
                this.RaiseAndSetIfChanged(ref _BeamPortError, value);
                this.RaisePropertyChanged(nameof(HasBeamPortError));
            }
        }
        public bool HasBeamPortError => BeamPortError != null;
        public string? BeamCodeError
        {
            get => _BeamCodeError;
            private set
            {
                this.RaiseAndSetIfChanged(ref _BeamCodeError, value);
                this.RaisePropertyChanged(nameof(HasBeamCodeError));
            }
        }
        public bool HasBeamCodeError => BeamCodeError != null;

        private void ClearSendErrors()
        {
            BeamDestinationError = null;
            BeamAddressError = null;
            BeamPortError = null;
            BeamCodeError = null;
        }

        // the send's summary: the destination's kind, address and port (when the rules accept them), the files' count, the secrets'
        // words
        public string BeamSummary
        {
            get
            {
                int Files = _Choices?.FilesChosenCount ?? 0;
                return CheckDestination().Destination is BeamSendDestination Usable
                    ? Usable.Review + " " + BF.SendSummary(Usable.Address, Usable.Port, Files)
                    : W.BeamSummaryWithoutDestination(Files);
            }
        }
        public string BeamSummarySecrets => _Choices != null && _Choices.Encrypted
            ? BF.SendSecrets(TransferExportChoices.Secrets.Where(_Choices.IsChosen).Select(TransferWording.SecretWords).ToList())
            : BF.SendNoSecret;

        private void RaiseSendSummary()
        {
            this.RaisePropertyChanged(nameof(BeamSummary));
            this.RaisePropertyChanged(nameof(BeamSummarySecrets));
        }

        private bool _IsConfirmingSend;
        // the question before the send is shown (Don't send is its first choice)
        public bool IsConfirmingSend
        {
            get => _IsConfirmingSend;
            private set
            {
                this.RaiseAndSetIfChanged(ref _IsConfirmingSend, value);
                RefreshCommands();
            }
        }

        // Send…: each field judged by the shared rules (their words at the field, the first with a problem given the focus, the code
        // never repeated); then the question
        public void AskToSend()
        {
            if (!IsBeamSendTarget || !CanAct || IsConfirmingSend)
            {
                return;
            }
            BeamDestinationProblems Problems = CheckDestination().Problems;
            BeamDestinationError = Problems.Kind;
            BeamAddressError = Problems.Address;
            BeamPortError = Problems.Port;
            BeamCodeError = HasBeamDestinationError ? null : BeamFlowRules.CheckCode(PairingCode);
            string? First = HasBeamDestinationError ? (IsThisComputerOffered ? "SendToThisComputerRadio" : "SendToAnotherComputerRadio")
                : HasBeamAddressError ? "BeamAddressBox" : HasBeamPortError ? "BeamPortBox" : HasBeamCodeError ? "BeamCodeBox" : null;
            if (First != null)
            {
                if (HasBeamCodeError)
                {
                    PairingCode = string.Empty;
                }
                FocusField?.Invoke(First);
                return;
            }
            RaiseSendSummary();
            IsConfirmingSend = true;
        }

        // Don't send (or Escape): the question closes, nothing is sent
        public void DontSend()
        {
            IsConfirmingSend = false;
        }

        // Send now: an editor's unsaved change refuses still; then the flow's send of the Export's package of these choices, the code
        // cleared from the box as the send takes it
        public void SendNow()
        {
            if (!IsBeamSendTarget || !CanAct || !IsConfirmingSend || _Choices == null)
            {
                return;
            }
            IsConfirmingSend = false;
            if (_Facts.HasUnsavedChanges())
            {
                SetProblem(BF.SendUnsaved);
                return;
            }
            if (CheckDestination().Destination is not BeamSendDestination Target || BeamFlowRules.CheckCode(PairingCode) != null)
            {
                AskToSend();
                return;
            }
            Action<Action> Post = _Seams.Post ?? UiPost();
            string Code = PairingCode;
            PairingCode = string.Empty;
            (BeamSendFlow? Flow, string? Refusal) = BeamSendFlow.Start(BeamApp, ConfigPath, _Choices.Selection(), Target, Code, () => Post(RefreshSend));
            if (Flow == null)
            {
                SetProblem(Refusal);
                return;
            }
            _Sending = Flow;
            _CancelAsked = false;
            SetProblem(null);
            BeamStepText = Flow.View().Words;
            Stage = TransferStage.BeamSending;
            Flow.Completion.ContinueWith(Ended => Post(() => SendEnded(Flow, Ended.Result)), TaskScheduler.Default);
        }

        private string? _BeamStepText;
        // the send's or the receiver's step, in the flow's words (a polite live region)
        public string? BeamStepText
        {
            get => _BeamStepText;
            private set => this.RaiseAndSetIfChanged(ref _BeamStepText, value);
        }

        private void RefreshSend()
        {
            if (_Detached || _Sending == null || !IsBeamSending)
            {
                return;
            }
            BeamSendView View = _Sending.View();
            if (!View.Ended)
            {
                BeamStepText = View.Words;
            }
        }

        // Cancel (Escape) during the send: it stops, its end is shown
        private void CancelSend()
        {
            if (_Sending == null || _CancelAsked)
            {
                return;
            }
            _CancelAsked = true;
            BeamStepText = BF.StoppingSend;
            _Sending.Cancel();
            RefreshCommands();
        }

        private void SendEnded(BeamSendFlow Flow, BeamSendOutcome Outcome)
        {
            if (_Detached || !ReferenceEquals(Flow, _Sending))
            {
                return;
            }
            Flow.Dispose();
            _Sending = null;
            _CancelAsked = false;
            BeamStepText = null;
            SetResult(null, Outcome.Words[0], Outcome.Delivered ? MessageSeverity.Info : MessageSeverity.Error, Array.Empty<string>(),
                Outcome.Words.Skip(1).Concat(Outcome.Delivered ? new[] { BF.DeliveryOnly } : Array.Empty<string>()).ToList());
            Stage = TransferStage.BeamSendResult;
        }

        // ---- receive ----

        // Receive settings by Beam…: the receiver's choices, This computer only checked; nothing listens yet
        public void BeginBeamReceive()
        {
            if (!IsStart || !CanAct)
            {
                return;
            }
            Notice = null;
            ReceiveOnLocalNetwork = false;
            ReceivePort = BeamFlowRules.RecommendedPort.ToString(System.Globalization.CultureInfo.InvariantCulture);
            ReceivePortError = null;
            SetProblem(null);
            Stage = TransferStage.BeamReceiveSetup;
        }

        private bool _ReceiveOnLocalNetwork;
        // Local network (else This computer only, the default): the list of this computer's own addresses is read now
        public bool ReceiveOnLocalNetwork
        {
            get => _ReceiveOnLocalNetwork;
            set
            {
                if (_ReceiveOnLocalNetwork == value)
                {
                    return;
                }
                this.RaiseAndSetIfChanged(ref _ReceiveOnLocalNetwork, value);
                this.RaisePropertyChanged(nameof(ReceiveThisComputerOnly));
                if (value && IsBeamReceiveSetup)
                {
                    LocalAddresses.Clear();
                    foreach (BeamReceiveAddress Address in BeamApp.LocalNetworkAddresses())
                    {
                        LocalAddresses.Add(new BeamAddressOption(Address));
                    }
                    SelectedLocalAddress = LocalAddresses.FirstOrDefault();
                    NoLocalAddress = LocalAddresses.Count == 0;
                }
                else
                {
                    NoLocalAddress = false;
                }
            }
        }
        public bool ReceiveThisComputerOnly
        {
            get => !ReceiveOnLocalNetwork;
            set => ReceiveOnLocalNetwork = !value;
        }

        public ObservableCollection<BeamAddressOption> LocalAddresses { get; } = new();

        private BeamAddressOption? _SelectedLocalAddress;
        public BeamAddressOption? SelectedLocalAddress
        {
            get => _SelectedLocalAddress;
            set => this.RaiseAndSetIfChanged(ref _SelectedLocalAddress, value);
        }

        private bool _NoLocalAddress;
        // Local network was chosen, but this computer has no usable address of it now
        public bool NoLocalAddress
        {
            get => _NoLocalAddress;
            private set => this.RaiseAndSetIfChanged(ref _NoLocalAddress, value);
        }
        public const string NoLocalAddressText = BF.NoLocalAddress;

        private string _ReceivePort = BeamFlowRules.RecommendedPort.ToString(System.Globalization.CultureInfo.InvariantCulture);
        public string ReceivePort
        {
            get => _ReceivePort;
            set => this.RaiseAndSetIfChanged(ref _ReceivePort, value ?? string.Empty);
        }

        private string? _ReceivePortError;
        public string? ReceivePortError
        {
            get => _ReceivePortError;
            private set
            {
                this.RaiseAndSetIfChanged(ref _ReceivePortError, value);
                this.RaisePropertyChanged(nameof(HasReceivePortError));
            }
        }
        public bool HasReceivePortError => ReceivePortError != null;

        // Start the receiver: the port judged by the shared rules; then the flow's receiver from these choices (a refusal said at
        // the port, the place it most often concerns); it listens until a sender delivers, 10 minutes pass, or Stop
        public void StartReceiver()
        {
            if (!IsBeamReceiveSetup || !CanAct)
            {
                return;
            }
            SetProblem(null);
            ReceivePortError = BeamFlowRules.CheckPort(ReceivePort, false, out int Port);
            if (HasReceivePortError)
            {
                FocusField?.Invoke("ReceivePortBox");
                return;
            }
            if (ReceiveOnLocalNetwork && SelectedLocalAddress == null)
            {
                SetProblem(BF.NoLocalAddress, MessageSeverity.Warning);
                return;
            }
            Action<Action> Post = _Seams.Post ?? UiPost();
            (BeamReceiveFlow? Flow, string? Refusal) = BeamReceiveFlow.Start(BeamApp, ReceiveOnLocalNetwork, SelectedLocalAddress?.Address, Port, () => Post(RefreshReceiver));
            if (Flow == null)
            {
                ReceivePortError = Refusal;
                FocusField?.Invoke("ReceivePortBox");
                return;
            }
            _Receiving = Flow;
            _CancelAsked = false;
            _LastReceiveState = null;
            _FailedSaid = 0;
            _OtherVersionSaid = 0;
            BeamReceiveView View = Flow.View();
            ListenAddresses = View.Addresses;
            ListenLocalNetwork = View.LocalNetwork;
            ListenPort = View.Port.ToString(System.Globalization.CultureInfo.InvariantCulture);
            ShowCodeWhileLive();
            SpelledCode = null;
            CopyStatus = null;
            ListenStatus = View.Words;
            Stage = TransferStage.BeamListening;
            StartBeamTimer();
            RefreshReceiver();
            Flow.Completion.ContinueWith(_ => Post(RefreshReceiver), TaskScheduler.Default);
        }

        // the code as the receiver's own screen shows it, while it is live; gone after the pairing or the end
        private void ShowCodeWhileLive()
        {
            char[]? Code = _Receiving?.CopyCode();
            if (Code == null)
            {
                ShownCode = null;
                SpelledCode = null;
                return;
            }
            try
            {
                if (ShownCode == null)
                {
                    ShownCode = new string(Code);
                }
            }
            finally
            {
                Array.Clear(Code);
            }
        }

        private IReadOnlyList<string> _ListenAddresses = Array.Empty<string>();
        public IReadOnlyList<string> ListenAddresses
        {
            get => _ListenAddresses;
            private set
            {
                this.RaiseAndSetIfChanged(ref _ListenAddresses, value);
                this.RaisePropertyChanged(nameof(ListenWhere));
            }
        }
        private bool _ListenLocalNetwork;
        private bool ListenLocalNetwork
        {
            get => _ListenLocalNetwork;
            set
            {
                _ListenLocalNetwork = value;
                this.RaisePropertyChanged(nameof(ListenWhere));
            }
        }
        // where it listens, in the flow's words: both loopback addresses, or the one chosen
        public string ListenWhere => ListenAddresses.Count == 0 ? string.Empty : BF.Where(ListenLocalNetwork, ListenAddresses);

        private string? _ListenPort;
        public string? ListenPort
        {
            get => _ListenPort;
            private set
            {
                this.RaiseAndSetIfChanged(ref _ListenPort, value);
                this.RaisePropertyChanged(nameof(ListenPortText));
            }
        }
        public string ListenPortText => ListenPort == null ? string.Empty : BF.Port(int.Parse(ListenPort, System.Globalization.CultureInfo.InvariantCulture));

        private string? _ShownCode;
        // the pairing code (XXXX-XXXX-XXXX) for the screen, while it is live; the view keeps it out of the accessibility tree
        public string? ShownCode
        {
            get => _ShownCode;
            private set
            {
                this.RaiseAndSetIfChanged(ref _ShownCode, value);
                this.RaisePropertyChanged(nameof(HasShownCode));
                CopyCodeCommand?.Refresh();
                SpellCodeCommand?.Refresh();
            }
        }
        public bool HasShownCode => ShownCode != null;

        private string? _SpelledCode;
        // the code spelled out character by character, only after Spell the pairing code: the explicit way for assistive technology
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

        // Spell the pairing code: shown once more, its characters one by one, where the focus goes next (never a live region)
        public void SpellCode()
        {
            if (!IsBeamListening || ShownCode == null)
            {
                return;
            }
            SpelledCode = W.Spelled(ShownCode);
            FocusField?.Invoke("SpelledCodeText");
        }

        private enum CopyWhat
        {
            Code,
            Address,
            Port
        }

        // a deliberate copy of the code, the address or the port; its own result said without the value
        private async void Copy(CopyWhat What)
        {
            string? Text = What switch
            {
                CopyWhat.Code => ShownCode,
                CopyWhat.Address => ListenAddresses.FirstOrDefault(),
                _ => ListenPort
            };
            if (Text == null || !IsBeamListening)
            {
                return;
            }
            bool Copied = CopyText != null && await CopyText(Text);
            CopyStatus = Copied ? W.Copied(What switch { CopyWhat.Code => W.CodeName, CopyWhat.Address => W.AddressName, _ => W.PortName }) : W.CopyFailed;
        }

        private string? _CopyStatus;
        public string? CopyStatus
        {
            get => _CopyStatus;
            private set => this.RaiseAndSetIfChanged(ref _CopyStatus, value);
        }

        private string? _ListenStatus;
        // the receiver's state and its changes, in the flow's words (a polite live region; never the code)
        public string? ListenStatus
        {
            get => _ListenStatus;
            private set => this.RaiseAndSetIfChanged(ref _ListenStatus, value);
        }

        private string? _TimeLeftText;
        public string? TimeLeftText
        {
            get => _TimeLeftText;
            private set => this.RaiseAndSetIfChanged(ref _TimeLeftText, value);
        }
        private bool _IsLastMinute;
        // the last minute before the receiver stops by itself (its warning)
        public bool IsLastMinute
        {
            get => _IsLastMinute;
            private set => this.RaiseAndSetIfChanged(ref _IsLastMinute, value);
        }

        // Stop the receiver (Escape): its port closes now; its end is shown
        public void StopReceiver()
        {
            if (_Receiving == null || !IsBeamListening || _CancelAsked)
            {
                return;
            }
            _CancelAsked = true;
            ListenStatus = BF.StoppingReceiver;
            _Receiving.Stop();
            RefreshCommands();
        }

        // the receiver's view, at each change and each second: the state, a failed attempt, the time left, its end
        internal void RefreshReceiver()
        {
            if (_Detached || _Receiving == null || !IsBeamListening)
            {
                return;
            }
            BeamReceiveView View = _Receiving.View();
            if (!View.CodeLive)
            {
                ShownCode = null;
                SpelledCode = null;
            }
            //a failed attempt, and since PT3's F-03 a sender of another version, each said once
            bool NewFailure = View.FailedAttempts > _FailedSaid;
            bool NewOtherVersion = View.OtherVersionAttempts > _OtherVersionSaid;
            _FailedSaid = Math.Max(_FailedSaid, View.FailedAttempts);
            _OtherVersionSaid = Math.Max(_OtherVersionSaid, View.OtherVersionAttempts);
            ListenStatus = ListenStatusAfter(ListenStatus, View, _LastReceiveState, NewFailure, NewOtherVersion, _CancelAsked);
            _LastReceiveState = View.State;
            if (View.State is BeamReceiveState.Listening or BeamReceiveState.Pairing)
            {
                TimeLeftText = BF.TimeLeft(View.TimeLeft);
                IsLastMinute = View.TimeLeft <= TimeSpan.FromMinutes(1);
            }
            if (View.Ended)
            {
                ReceiverEnded(View);
            }
        }

        // The receiver's status after one look at its view, or Current as it is (business-rules-gui §46): Last is the state the look
        // before saw, NewFailure and NewOtherVersion an attempt this look is the first to see, CancelAsked the person's Stop.
        // A sender of another version is an event, not the receiver's state (PT3's F-06): while the receiver is still on and not
        // stopping, it is said with the status the receiver is in after it, the shared ReceiveStatus the web UI shows ("Waiting for
        // a sender." and the core's sentence, the failed attempts kept), in one change of the polite status, never in its place.
        // A failed attempt is said with the attempts left; a sender's new state (connecting, receiving, checking) is said; a sender
        // that left before it paired brings back waiting (PT3's F-04). Nothing says waiting after Stop or at an end (the end is the
        // result's), and an unchanged look changes nothing, so nothing is announced again.
        internal static string? ListenStatusAfter(string? Current, BeamReceiveView View, BeamReceiveState? Last, bool NewFailure, bool NewOtherVersion, bool CancelAsked)
        {
            if (NewOtherVersion && !CancelAsked && View.State is BeamReceiveState.Listening or BeamReceiveState.Pairing)
            {
                return BF.ReceiveStatus(View);
            }
            if (NewFailure || NewOtherVersion)
            {
                return NewFailure && NewOtherVersion ? BF.AttemptFailed(View.AttemptsLeft) + " " + BF.OtherVersionTried
                    : NewFailure ? BF.AttemptFailed(View.AttemptsLeft) : BF.OtherVersionTried;
            }
            if (View.State != Last && View.State is BeamReceiveState.Pairing or BeamReceiveState.Receiving or BeamReceiveState.Checking)
            {
                return View.Words;
            }
            if (View.State == BeamReceiveState.Listening && Last is BeamReceiveState.Pairing && !CancelAsked)
            {
                //a sender that left without pairing (PT3's F-04): waiting again, in the web UI's words (the same receiver, code,
                //port and time; the failed attempts still counted and said)
                return BF.ReceiveStatus(View);
            }
            return Current;
        }

        private void ReceiverEnded(BeamReceiveView End)
        {
            BeamReceiveFlow Flow = _Receiving!;
            BeamReceivedPackage? Received = End.State == BeamReceiveState.Arrived ? Flow.TakePackage() : null;
            Flow.Dispose();
            _Receiving = null;
            _CancelAsked = false;
            ShownCode = null;
            SpelledCode = null;
            TimeLeftText = null;
            IsLastMinute = false;
            CopyStatus = null;
            TransferPackage? Package = Received?.Use();
            if (Received == null || Package == null)
            {
                StopBeamTimer();
                ListenStatus = null;
                IReadOnlyList<string> Words = End.EndWords.Count > 0 ? End.EndWords : new[] { End.Words };
                SetResult(null, Words[0], End.State is BeamReceiveState.Stopped or BeamReceiveState.Expired or BeamReceiveState.Arrived ? MessageSeverity.Info : MessageSeverity.Error,
                    Array.Empty<string>(), Words.Skip(1).ToList());
                Stage = TransferStage.BeamReceiveResult;
                return;
            }
            //settings arrived: the code is gone; the card's own import of them, exactly as an Import's file
            _Received = Received;
            ListenStatus = null;
            Notice = null;
            Say(End.EndWords.FirstOrDefault() ?? BF.ReceiveState(BeamReceiveState.Arrived), MessageSeverity.Info);
            ChooseImport(Package);
        }

        // what arrived by Beam, for one more preview or apply; false (and the card says so) once it was not used for 15 minutes
        private bool ReceivedStillUsable()
        {
            if (_Received == null)
            {
                return true;
            }
            if (_Received.Use() != null)
            {
                return true;
            }
            BeamExpired();
            return false;
        }

        private void BeamExpired()
        {
            StopBeamTimer();
            _Received?.Discard();
            _Received = null;
            _Preview = null;
            PreviewParts.Clear();
            IsConfirmingApply = false;
            SetResult(null, BF.PackageExpired, MessageSeverity.Warning, Array.Empty<string>(), Array.Empty<string>());
            Stage = TransferStage.ImportResult;
        }

        // ---- the second's look ----

        private void StartBeamTimer()
        {
            if (_BeamTimer != null)
            {
                return;
            }
            _BeamTimer = new DispatcherTimer(TimeSpan.FromSeconds(1), DispatcherPriority.Background, (_, _) => Tick());
            _BeamTimer.Start();
        }

        private void StopBeamTimer()
        {
            _BeamTimer?.Stop();
            _BeamTimer = null;
        }

        // each second: the receiver's time left, and what arrived discarded once it was not used for 15 minutes (never while a step runs)
        internal void Tick()
        {
            if (_Detached)
            {
                return;
            }
            if (_Receiving != null)
            {
                RefreshReceiver();
                return;
            }
            if (_Received != null && !IsBusy && _Received.ExpireIfUnused())
            {
                BeamExpired();
                return;
            }
            if (_Received == null)
            {
                StopBeamTimer();
            }
        }

        // the export choices' check boxes (Export's and a Beam send's)
        private void FillExportChoices(TransferExportChoices Choices)
        {
            FillChoices(
                Choices.Files.Select(Kind => new TransferChoice(TransferExportChoices.FileName(Kind), TransferExportChoices.FileName(Kind), false,
                    () => Choices.IsChosen(Kind), Chosen => { Choices.Choose(Kind, Chosen); return null; }, () => true, () => null, ChoicesChanged)),
                Choices.Searches.Select(Name => new TransferChoice(Visible(Name), Visible(Name), false,
                    () => Choices.IsChosen(Name), Chosen => { Choices.Choose(Name, Chosen); return null; }, () => true, () => null, ChoicesChanged)),
                TransferExportChoices.Secrets.Select(Secret => new TransferChoice(SecretLabel(Secret), W.SecretName(SecretLabel(Secret)), true,
                    () => Choices.IsChosen(Secret), Chosen => Choices.Choose(Secret, Chosen)?.Message,
                    () => Choices.IsChosen(Secret) || Choices.SecretNote(Secret) == null,
                    () => Choices.IsChosen(Secret) ? null : Choices.SecretNote(Secret)?.Message, ChoicesChanged)));
        }
    }
}
