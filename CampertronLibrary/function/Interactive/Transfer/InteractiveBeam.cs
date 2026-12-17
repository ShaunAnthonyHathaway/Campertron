using CampertronLibrary.function.Forms;
using CampertronLibrary.function.Interactive.Settings;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Apply;
using CampertronLibrary.function.Transfer.Beam.Flow;
using CampertronLibrary.function.Transfer.Flow;
using BF = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording;
using W = CampertronLibrary.function.Interactive.Transfer.InteractiveTransferWording;

namespace CampertronLibrary.function.Interactive.Transfer
{
    // The interactive console's Beam (v0.4.0's phase 22, D150; business-rules §43; v0.4.0-beam.md §Interface workflows): an adapter
    // of Beam's shared flow (Beam/Flow) and of the transfer core, and nothing more. Every rule is theirs: the address, the port and
    // the code (BeamFlowRules), the receiver's and the send's states, limits and sentences (BeamReceiveFlow, BeamSendFlow,
    // BeamFlowWording and the core's own sentences they carry), the choices and the package (TransferExportChoices, TransferExportFlow.Package), and what
    // arrives goes through the same import as a package file (InteractiveTransferImport.ImportPackage: the core's preview, the
    // local confirmation, No by default, and the core's apply). No socket, protocol, cryptography, package or apply of its own.
    //  - Send: the Export's numbered choices of files and secrets (each secret only by its own choice); since v0.6.1 (D189) where
    //    the receiving Campertron is (This computer or Another computer, the shared question and selector; in the container This
    //    computer is listed with its reason and can't be taken), then for Another computer the address it shows and for either
    //    its port (Enter keeps 8791); the pairing code typed without echo; a summary that names the destination's kind, the
    //    address, the port, the files' count and each secret's kind; a y (No by default); then one line for each step and the
    //    receipt's sentence, which says only that the receiver has the settings. Esc, Ctrl+C, the input's end and SIGTERM or
    //    SIGHUP stop the send. This computer's own addresses are never offered as a destination.
    //  - Receive: "This computer only" (first) or "Local network" and then one of this computer's addresses; the port (Enter
    //    keeps 8791); a y before it listens. While it listens the screen shows the addresses, the port, the code on a line of its
    //    own and the time left, and a line for each change (a sender connecting, a failed attempt with the attempts left, the
    //    last minute); Esc, Ctrl+C, the input's end and SIGTERM or SIGHUP stop it. When settings arrived, a new screen (the code
    //    is gone from it, where the terminal can clear) goes on exactly as an Import after its file was read.
    //  - The receiver and the send live only while their screen is shown: every way out stops them first and waits for their end,
    //    so no listener, connection or task is left; the console's every end disposes this console's Beam too.
    //  - Nothing is written before the local confirmation, and nothing of the receiver goes back to a sender but the receipt.
    //  - Since v0.6.1 (D188; ER-45, ER-50), in Campertron's container (the console's Beam says so, InteractiveSession.BeamFor)
    //    Receive is the flow's container receive: no "This computer only" or "Local network", no list of this computer's
    //    addresses and no address of the container. It asks for the address the sender types (the flow's rule judges it; an
    //    address accepted only with a warning needs a y, No by default) and the host port the sender types (Enter keeps 8791),
    //    says what the sender will type, and asks its y before it listens. While it listens the screen shows only that
    //    advertised address and host port, never where the container's listener is bound. Nothing is saved.
    internal static class InteractiveBeam
    {
        // ---- send ----

        // a send's title and explanations, at the top of its screen
        private static void IntroduceSend(InteractivePrompts Prompts)
        {
            Prompts.Heading(BF.SendTitle);
            Prompts.Say(BF.SendExplanation);
            Prompts.Say(BF.NeverSent);
        }

        internal static InteractiveStep Send(InteractiveSession Session, string Settings, InteractiveTransferSeams Seams)
        {
            InteractivePrompts Prompts = Session.Prompts;
            InteractiveScreen Here = Prompts.Screen();
            Here.Show();
            IntroduceSend(Prompts);
            if (Seams.HasUnsavedChanges())
            {
                InteractiveTransfer.Result(Prompts, BF.SendUnsaved, MessageSeverity.Error);
                return InteractiveStep.Done;
            }
            if (!Prompts.Terminal.CanHideInput)
            {
                InteractiveTransfer.Result(Prompts, W.CodeNeedsTerminal, MessageSeverity.Error);
                return InteractiveStep.Done;
            }
            //what the saved folder offers, read now: no secret and no value of a file is read for it
            var Choices = new TransferExportChoices(TransferExport.Offer(Settings));
            if (!Choices.HasAnything)
            {
                InteractiveTransfer.Result(Prompts, BF.NothingToSend, MessageSeverity.Info);
                return InteractiveStep.Done;
            }
            InteractiveTransferExport.Offered(Prompts, Choices, BF.SecretsExplanation);
            //since D158 (PT3's HR-01): the screen's top, written again when a choice draws the screen again
            Action Top = () =>
            {
                IntroduceSend(Prompts);
                InteractiveTransferExport.Offered(Prompts, Choices, BF.SecretsExplanation);
            };
            while (true)
            {
                InteractiveTransferExport.ExportChoice Chosen = InteractiveTransferExport.ChooseToSend(Prompts, Here, Choices, W.ChooseWhatToSend, Top);
                if (Chosen == InteractiveTransferExport.ExportChoice.EndOfInput)
                {
                    return InteractiveStep.EndOfInput;
                }
                if (Chosen == InteractiveTransferExport.ExportChoice.Back)
                {
                    return InteractiveStep.Done;
                }
                if (Choices.Problem is TransferFailure Nothing)
                {
                    InteractiveTransfer.Result(Prompts, Nothing.Message, MessageSeverity.Error);
                    continue;
                }
                //since D189: where the receiving Campertron is, then what that choice needs; never this computer's own addresses
                (bool InputEnded, BeamSendDestination? Destination) = AskDestination(Prompts, Session.BeamFor(Seams));
                if (InputEnded)
                {
                    return InteractiveStep.EndOfInput;
                }
                if (Destination == null)
                {
                    continue;
                }
                PromptResult<SecretText> Code = AskCode(Prompts);
                if (Code.End == PromptEnd.EndOfInput)
                {
                    return InteractiveStep.EndOfInput;
                }
                if (!Code.IsAnswered)
                {
                    continue;
                }
                //the summary: the destination's kind, the address and the port, the files' count and each secret's kind; never a value
                Prompts.Heading(W.SendSummaryHeading);
                Prompts.Say(Destination.Review);
                Prompts.Say(BF.SendSummary(Destination.Address, Destination.Port, Choices.FilesChosenCount));
                if (Choices.Encrypted)
                {
                    Prompts.Say(BF.SendSecrets(Choices.SecretsListed.Where(Choices.IsChosen).Select(TransferWording.SecretWords).ToList()));
                }
                else
                {
                    Prompts.Say(BF.SendNoSecret);
                }
                InteractiveTransferExport.SayNeedsNewer(Prompts, Choices);
                Prompts.Say(BF.DeliveryOnly);
                Prompts.Say(BF.SendRoles);
                PromptResult<bool> Go = Prompts.Confirm(BF.SendQuestion, false);
                if (Go.End == PromptEnd.EndOfInput || Go.End == PromptEnd.Unavailable)
                {
                    return InteractiveStep.EndOfInput;
                }
                if (!Go.IsAnswered || !Go.Value)
                {
                    InteractiveTransfer.Result(Prompts, BF.NothingSent, MessageSeverity.Info);
                    continue;
                }
                return RunSend(Session, Settings, Seams, Choices.Selection(), Destination, Code.Value!);
            }
        }

        // the send, its lines and its keys, until it has ended; then its sentences. PT3's F-01: the keys are read as they are typed,
        // and SIGTERM and SIGHUP stop the send, from before it starts and before its first line until it has ended (a request that
        // comes before the flow exists stops it as it starts); only then do they end the console as anywhere else
        private static InteractiveStep RunSend(InteractiveSession Session, string Settings, InteractiveTransferSeams Seams, TransferExportSelection Selection, BeamSendDestination Destination, SecretText Code)
        {
            InteractivePrompts Prompts = Session.Prompts;
            BeamApplication App = Session.BeamFor(Seams);
            var Lines = new BeamLines(Prompts);
            int StopAsked = 0;
            bool InputEnded = false;
            BeamSendFlow? Flow = null;
            string? Refusal = null;
            using (Prompts.Terminal.ReadKeysAsTheyAreTyped())
            using (Seams.WhenAskedToStop(() =>
            {
                Interlocked.Exchange(ref StopAsked, 1);
                Volatile.Read(ref Flow)?.Cancel();
            }))
            {
                (BeamSendFlow? Started, Refusal) = BeamSendFlow.Start(App, Settings, Selection, Destination, Code.Reveal());
                if (Started != null)
                {
                    Volatile.Write(ref Flow, Started);
                    if (Volatile.Read(ref StopAsked) != 0)
                    {
                        Started.Cancel();
                    }
                    try
                    {
                        Lines.Say(W.StopSendHow);
                        bool SaidStop = false;
                        BeamSendStep? Last = null;
                        bool Stopping = false;
                        while (true)
                        {
                            BeamSendView View = Started.View();
                            if (View.Step != Last && !View.Ended)
                            {
                                Lines.Say(View.Words);
                                Last = View.Step;
                            }
                            if (Started.Completion.Wait(Seams.PollInterval))
                            {
                                break;
                            }
                            if (Volatile.Read(ref StopAsked) != 0 && !SaidStop)
                            {
                                SaidStop = true;
                                Lines.Say(W.SendAskedToStop);
                            }
                            while (!InputEnded && Prompts.Terminal.NextKeyTyped() is TerminalInputKind Key)
                            {
                                if (Key == TerminalInputKind.EndOfInput)
                                {
                                    InputEnded = true;
                                    Lines.Say(W.SendInputEnded);
                                    Started.Cancel();
                                }
                                else if ((Key == TerminalInputKind.Escape || Key == TerminalInputKind.Interrupt) && !Stopping)
                                {
                                    Stopping = true;
                                    Lines.Say(BF.StoppingSend);
                                    Started.Cancel();
                                }
                            }
                            if (Lines.TerminalGone)
                            {
                                Started.Cancel();
                            }
                        }
                        if (Volatile.Read(ref StopAsked) != 0 && !SaidStop)
                        {
                            Lines.Say(W.SendAskedToStop);
                        }
                        BeamSendOutcome Outcome = Started.Completion.GetAwaiter().GetResult();
                        for (int At = 0; At < Outcome.Words.Count; At++)
                        {
                            Lines.Result(Outcome.Words[At], Outcome.Delivered ? MessageSeverity.Info : At == 0 ? MessageSeverity.Error : MessageSeverity.Info);
                        }
                        if (Outcome.Delivered)
                        {
                            Lines.Say(BF.DeliveryOnly);
                        }
                    }
                    finally
                    {
                        Started.Dispose();
                    }
                }
            }
            if (Refusal != null)
            {
                InteractiveTransfer.Result(Prompts, Refusal, MessageSeverity.Error);
            }
            //decided only once the keys and the signals are the console's again: a signal from here on ends it as anywhere else
            return InputEnded || Lines.TerminalGone ? InteractiveStep.EndOfInput : Volatile.Read(ref StopAsked) != 0 ? InteractiveStep.Stopped : InteractiveStep.Done;
        }

        // the pairing code, typed without being shown; the shared rules judge it before anything connects. Back: Esc, Ctrl+C or
        // no usable answer
        private static PromptResult<SecretText> AskCode(InteractivePrompts Prompts)
        {
            //since D191: the code asked again draws the screen again where the terminal can (nothing typed is shown), never one
            //more question below
            InteractivePrompts.ScreenPlace Asking = Prompts.Place();
            for (int Tries = 0; Tries < InteractivePrompts.DefaultAttempts; Tries++)
            {
                Prompts.Again(Asking);
                PromptResult<SecretText> Typed = Prompts.Secret(BF.CodeQuestion);
                if (!Typed.IsAnswered)
                {
                    return Typed;
                }
                if (BeamFlowRules.CheckCode(Typed.Value!.Reveal()) is string Problem)
                {
                    InteractiveTransfer.Result(Prompts, Problem, MessageSeverity.Error);
                    continue;
                }
                return Typed;
            }
            Prompts.Say(InteractiveWording.TooManyAttempts);
            return new PromptResult<SecretText>(PromptEnd.Cancelled);
        }

        // Where the receiving Campertron is (D189; BeamSendDestination): the two choices' words, then the shared question by the
        // shared selector, This computer first and marked (D166: it asks a question next); in Campertron's container This computer
        // is listed with its reason, nothing is marked, and taking it says why and asks again. Then what the choice needs: for
        // Another computer the address and the port the receiving Campertron shows, for This computer the port; each judged by the
        // shared rules, Enter keeping 8791 for the port. Esc in a field asks where again; Back, Esc or Ctrl+C at the question goes
        // back to what to send (no destination). InputEnded: the input ended or the terminal is gone
        private static (bool InputEnded, BeamSendDestination? Destination) AskDestination(InteractivePrompts Prompts, BeamApplication App)
        {
            bool ThisOffered = BeamSendDestinations.Offers(App, BeamDestinationKind.ThisComputer);
            //since D191: where the receiver is, asked again, draws the screen again where the terminal can, never one more copy
            //of the question below
            InteractivePrompts.ScreenPlace Asking = Prompts.Place();
            while (true)
            {
                Prompts.Again(Asking);
                Prompts.Say(BF.DestinationThisComputer + ": " + (ThisOffered ? BF.DestinationThisComputerHelp : BF.DestinationThisComputerUnavailable));
                Prompts.Say(BF.DestinationAnotherComputer + ": " + BF.DestinationAnotherComputerHelp);
                PromptResult<int> Where = Prompts.Choose(BF.DestinationQuestion,
                    new[] { ThisOffered ? BF.DestinationThisComputer : BF.DestinationThisComputerInContainer, BF.DestinationAnotherComputer, W.BackToWhatToSend },
                    ThisOffered ? ChoiceStart.FirstMarked : ChoiceStart.NothingMarked);
                if (Where.End == PromptEnd.EndOfInput || Where.End == PromptEnd.Unavailable)
                {
                    return (true, null);
                }
                if (!Where.IsAnswered || Where.Value == 2)
                {
                    return (false, null);
                }
                BeamDestinationKind Kind = BeamSendDestinations.Kinds[Where.Value];
                if (BeamSendDestinations.Unavailable(App, Kind) is string Unavailable)
                {
                    InteractiveTransfer.Result(Prompts, Unavailable, MessageSeverity.Warning);
                    continue;
                }
                string? Address = null;
                if (Kind == BeamDestinationKind.AnotherComputer)
                {
                    Prompts.Say(BF.AnotherComputerInstruction);
                    PromptResult<string> Typed = Prompts.Text(BF.ShownAddressField, true, BeamFlowRules.CheckSendAddress);
                    if (Typed.End == PromptEnd.EndOfInput || Typed.End == PromptEnd.Unavailable)
                    {
                        return (true, null);
                    }
                    if (!Typed.IsAnswered)
                    {
                        continue;
                    }
                    Address = Typed.Value;
                }
                else
                {
                    Prompts.Say(BF.ThisComputerInstruction);
                }
                (PromptEnd PortEnd, int Port) = AskPort(Prompts, true);
                if (PortEnd == PromptEnd.EndOfInput || PortEnd == PromptEnd.Unavailable)
                {
                    return (true, null);
                }
                if (PortEnd != PromptEnd.Answered)
                {
                    continue;
                }
                (BeamSendDestination? Destination, BeamDestinationProblems Problems) = BeamSendDestination.Check(App, Kind, Address,
                    Port.ToString(System.Globalization.CultureInfo.InvariantCulture));
                if (Destination != null)
                {
                    return (false, Destination);
                }
                InteractiveTransfer.Result(Prompts, Problems.Kind ?? Problems.Address ?? Problems.Port!, MessageSeverity.Error);
            }
        }

        // a port: Enter keeps the recommended one; the shared rules judge any other answer
        private static (PromptEnd End, int Port) AskPort(InteractivePrompts Prompts, bool Sender)
        {
            PromptResult<string> Typed = Prompts.Text(Sender ? BF.ShownPortField : W.PortQuestion, false, Answer => BeamFlowRules.CheckPort(Answer, Sender, out _),
                EnterKeeps: BeamFlowRules.RecommendedPort.ToString(System.Globalization.CultureInfo.InvariantCulture));
            if (!Typed.IsAnswered)
            {
                return (Typed.End, 0);
            }
            if (Typed.Value!.Length == 0)
            {
                return (PromptEnd.Answered, BeamFlowRules.RecommendedPort);
            }
            BeamFlowRules.CheckPort(Typed.Value, Sender, out int Port);
            return (PromptEnd.Answered, Port);
        }

        // ---- receive ----

        internal static InteractiveStep Receive(InteractiveSession Session, string Settings, InteractiveTransferSeams Seams)
        {
            InteractivePrompts Prompts = Session.Prompts;
            InteractiveScreen Here = Prompts.Screen();
            BeamApplication App = Session.BeamFor(Seams);
            while (true)
            {
                Here.Show();
                Prompts.Heading(BF.ReceiveTitle);
                Prompts.Say(BF.ReceiveExplanation);
                if (App.InContainer)
                {
                    //Campertron's container (D188): the one published-port receive; no scope and no address of the container
                    (InteractiveStep? Ended, BeamAdvertisedHost? Host, int HostPort) = AskAdvertisedEndpoint(Prompts, App);
                    if (Ended is InteractiveStep Out)
                    {
                        return Out;
                    }
                    if (Host == null)
                    {
                        continue;
                    }
                    (InteractiveStep AfterContainer, BeamReceivedPackage? Arrived_, string? Refused) = Listen(Prompts, Seams, () => BeamReceiveFlow.StartInContainer(App, Host.Text, HostPort));
                    if (Refused != null)
                    {
                        InteractiveTransfer.Result(Prompts, Refused, MessageSeverity.Error);
                        if (AfterContainer == InteractiveStep.Done)
                        {
                            continue;
                        }
                        return AfterContainer;
                    }
                    return Arrived_ == null ? AfterContainer : ImportReceived(Session, Settings, Seams, Arrived_);
                }
                PromptResult<int> Scope = Prompts.Choose(BF.ScopeQuestion, new[] { BF.ThisComputerOnly, BF.LocalNetwork, W.BackToExportAndImport }, ChoiceStart.FirstMarked);
                if (Scope.End == PromptEnd.EndOfInput || Scope.End == PromptEnd.Unavailable)
                {
                    return InteractiveStep.EndOfInput;
                }
                if (!Scope.IsAnswered || Scope.Value == 2)
                {
                    return InteractiveStep.Done;
                }
                bool LocalNetwork = Scope.Value == 1;
                BeamReceiveAddress? Address = null;
                if (LocalNetwork)
                {
                    //this computer's own addresses now, never saved
                    IReadOnlyList<BeamReceiveAddress> Addresses = App.LocalNetworkAddresses();
                    if (Addresses.Count == 0)
                    {
                        InteractiveTransfer.Result(Prompts, BF.NoLocalAddress, MessageSeverity.Warning);
                        continue;
                    }
                    Prompts.Say(BF.LocalNetworkNote);
                    var Options = Addresses.Select(A => InteractiveSettingsForm.Visible(BF.AddressChoice(A.Text, A.InterfaceName))).ToList();
                    Options.Add(W.BackToScope);
                    //the address Beam listens on is the user's own choice, none a default: nothing is marked (D166)
                    PromptResult<int> Picked = Prompts.Choose(BF.AddressQuestion, Options, ChoiceStart.NothingMarked);
                    if (Picked.End == PromptEnd.EndOfInput || Picked.End == PromptEnd.Unavailable)
                    {
                        return InteractiveStep.EndOfInput;
                    }
                    if (!Picked.IsAnswered || Picked.Value == Addresses.Count)
                    {
                        continue;
                    }
                    Address = Addresses[Picked.Value];
                }
                Prompts.Say(BF.PortHelp);
                (PromptEnd PortEnd, int Port) = AskPort(Prompts, false);
                if (PortEnd == PromptEnd.EndOfInput || PortEnd == PromptEnd.Unavailable)
                {
                    return InteractiveStep.EndOfInput;
                }
                if (PortEnd != PromptEnd.Answered)
                {
                    continue;
                }
                PromptResult<bool> Start = Prompts.Confirm(BF.StartQuestion, false);
                if (Start.End == PromptEnd.EndOfInput || Start.End == PromptEnd.Unavailable)
                {
                    return InteractiveStep.EndOfInput;
                }
                if (!Start.IsAnswered || !Start.Value)
                {
                    InteractiveTransfer.Result(Prompts, BF.NotStarted, MessageSeverity.Info);
                    continue;
                }
                (InteractiveStep After, BeamReceivedPackage? Received, string? Refusal) = Listen(Prompts, Seams, () => BeamReceiveFlow.Start(App, LocalNetwork, Address, Port));
                if (Refusal != null)
                {
                    //the port in use, an address gone, no encryption: said, and the choices again (unless the console was asked to end)
                    InteractiveTransfer.Result(Prompts, Refusal, MessageSeverity.Error);
                    if (After == InteractiveStep.Done)
                    {
                        continue;
                    }
                    return After;
                }
                if (Received == null)
                {
                    return After;
                }
                return ImportReceived(Session, Settings, Seams, Received);
            }
        }

        // settings arrived: a new screen without the code, then the same import as a package file's
        private static InteractiveStep ImportReceived(InteractiveSession Session, string Settings, InteractiveTransferSeams Seams, BeamReceivedPackage Received)
        {
            InteractivePrompts Prompts = Session.Prompts;
            InteractiveScreen Import = Prompts.Screen();
            Import.Show();
            Prompts.Heading(W.ReceivedTitle);
            TransferPackage? Package = Received.Use();
            if (Package == null)
            {
                InteractiveTransfer.Result(Prompts, BF.PackageExpired, MessageSeverity.Warning);
                return InteractiveStep.Done;
            }
            Prompts.Heading(W.PackageHeading);
            Prompts.Say(BF.CameByBeam);
            Prompts.Say(TransferImportWording.PackageWords(Package));
            //since D158 (PT3's HR-01): the screen's top, written again when a choice draws the screen again
            TransferPackage Arrived = Package;
            Action Top = () =>
            {
                Prompts.Heading(W.ReceivedTitle);
                Prompts.Heading(W.PackageHeading);
                Prompts.Say(BF.CameByBeam);
                Prompts.Say(TransferImportWording.PackageWords(Arrived));
            };
            try
            {
                return InteractiveTransferImport.ImportPackage(Session, Settings, Seams, Import, Package, Top, Received.Use, BF.PackageExpired);
            }
            finally
            {
                //whatever the import's end: the package is discarded
                Received.Discard();
            }
        }

        // A container's receive (D188): what the sender types. The address (the flow's rule, its words; an address accepted only
        // with a warning is said and needs a y, No by default, else the address is asked again), the host port (Enter keeps the
        // default; the flow's rule), then what the sender will type and the y before it listens. Ended: the console's step when
        // the person went back or the input ended; else Host is null when the choices are asked again. No address of the
        // container is listed, read for a choice or shown, and nothing is saved
        private static (InteractiveStep? Ended, BeamAdvertisedHost? Host, int HostPort) AskAdvertisedEndpoint(InteractivePrompts Prompts, BeamApplication App)
        {
            Prompts.Say(BF.ContainerListens);
            Prompts.Say(BF.ContainerSenderConnects);
            Prompts.Say(BF.ContainerTrustedNetwork);
            Prompts.Say(BF.ContainerAddressHelp);
            BeamAdvertisedHost? Host = null;
            //since D191: the address asked again draws the screen again where the terminal can, never one more question below
            InteractivePrompts.ScreenPlace Asking = Prompts.Place();
            for (int Tries = 0; Host == null; Tries++)
            {
                Prompts.Again(Asking);
                if (Tries >= InteractivePrompts.DefaultAttempts)
                {
                    Prompts.Say(InteractiveWording.TooManyAttempts);
                    return (InteractiveStep.Done, null, 0);
                }
                PromptResult<string> Typed = Prompts.Text(BF.ContainerAddressField, true, Answer => BeamContainerRules.CheckHost(App, Answer) is { Usable: false } Refused ? Refused.Words : null);
                if (Typed.End == PromptEnd.EndOfInput || Typed.End == PromptEnd.Unavailable)
                {
                    return (InteractiveStep.EndOfInput, null, 0);
                }
                if (!Typed.IsAnswered)
                {
                    return (InteractiveStep.Done, null, 0);
                }
                BeamAdvertisedHost Judged = BeamContainerRules.CheckHost(App, Typed.Value);
                if (!Judged.Usable)
                {
                    continue;
                }
                if (Judged.Warns)
                {
                    InteractiveTransfer.Result(Prompts, Judged.Words!, MessageSeverity.Warning);
                    PromptResult<bool> Anyway = Prompts.Confirm(BF.ContainerUseAddressQuestion, false);
                    if (Anyway.End == PromptEnd.EndOfInput || Anyway.End == PromptEnd.Unavailable)
                    {
                        return (InteractiveStep.EndOfInput, null, 0);
                    }
                    if (!Anyway.IsAnswered || !Anyway.Value)
                    {
                        continue;
                    }
                }
                Host = Judged;
            }
            Prompts.Say(BF.ContainerPortHelp);
            string Default = BeamContainerRules.DefaultHostPort.ToString(System.Globalization.CultureInfo.InvariantCulture);
            PromptResult<string> PortTyped = Prompts.Text(BF.ContainerPortField, false, Answer => BeamContainerRules.CheckHostPort(Answer, out _), EnterKeeps: Default);
            if (PortTyped.End == PromptEnd.EndOfInput || PortTyped.End == PromptEnd.Unavailable)
            {
                return (InteractiveStep.EndOfInput, null, 0);
            }
            if (!PortTyped.IsAnswered)
            {
                return (null, null, 0);
            }
            int HostPort = BeamContainerRules.DefaultHostPort;
            if (PortTyped.Value!.Length > 0)
            {
                BeamContainerRules.CheckHostPort(PortTyped.Value, out HostPort);
            }
            Prompts.Say(BF.ContainerEndpoint(Host.Text, HostPort));
            PromptResult<bool> Start = Prompts.Confirm(BF.StartQuestion, false);
            if (Start.End == PromptEnd.EndOfInput || Start.End == PromptEnd.Unavailable)
            {
                return (InteractiveStep.EndOfInput, null, 0);
            }
            if (!Start.IsAnswered || !Start.Value)
            {
                InteractiveTransfer.Result(Prompts, BF.NotStarted, MessageSeverity.Info);
                return (null, null, 0);
            }
            return (null, Host, HostPort);
        }

        // The receiver, started here (Start: the flow, or the refusal's sentence for the caller to say), and its screen while it is
        // on, until it ended: its place, its port, its code and time, a line for each change and Esc, Ctrl+C, the input's end, a
        // terminal that is gone, SIGTERM and SIGHUP, each of which stops it. Its end is said; when settings arrived, the package for
        // the import. The flow is always stopped and disposed here: nothing of it is left
        private static (InteractiveStep After, BeamReceivedPackage? Received, string? Refusal) Listen(InteractivePrompts Prompts, InteractiveTransferSeams Seams, Func<(BeamReceiveFlow? Flow, string? Refusal)> Start)
        {
            var Lines = new BeamLines(Prompts);
            int StopAsked = 0;
            bool InputEnded = false;
            BeamReceiveFlow? Flow = null;
            string? Refusal = null;
            BeamReceivedPackage? Received = null;
            //PT3's F-01: the keys are read as they are typed, and SIGTERM and SIGHUP stop the receiver, from before it starts and
            //before its first line until it has ended, so that whenever its screen says how to stop it every way already does (a
            //request that comes before the flow exists stops it as it starts); only then do they end the console as anywhere else
            using (Prompts.Terminal.ReadKeysAsTheyAreTyped())
            using (Seams.WhenAskedToStop(() =>
            {
                Interlocked.Exchange(ref StopAsked, 1);
                Volatile.Read(ref Flow)?.Stop();
            }))
            {
                (BeamReceiveFlow? Started, Refusal) = Start();
                if (Started != null)
                {
                    Volatile.Write(ref Flow, Started);
                    if (Volatile.Read(ref StopAsked) != 0)
                    {
                        Started.Stop();
                    }
                    try
                    {
                        BeamReceiveView First = Started.View();
                        Prompts.Heading(W.ReceiverHeading);
                        Lines.Say(BF.ReceiverOn);
                        //a container's receiver: its view holds the advertised address and host port only (D188)
                        Lines.Say(BF.Where(First));
                        Lines.Say(BF.Port(First.Port));
                        ShowCode(Lines, Started);
                        Lines.Say(BF.CodeNote);
                        Lines.Say(BF.TimeLeft(First.TimeLeft));
                        if (First.LocalNetwork)
                        {
                            Lines.Say(BF.LocalNetworkNote);
                        }
                        if (First.Container)
                        {
                            if (BF.AdvertisedHostWarning(First.AdvertisedHost) is string HostWarning)
                            {
                                Lines.Say(HostWarning);
                            }
                            Lines.Say(BF.ContainerSenderConnects);
                            Lines.Say(BF.ContainerTrustedNetwork);
                        }
                        Lines.Say(W.StopReceiverHow);
                        bool SaidStop = false;
                        BeamReceiveState Last = First.State;
                        int FailedSaid = First.FailedAttempts;
                        int OtherVersionSaid = First.OtherVersionAttempts;
                        bool SaidLastMinute = First.TimeLeft <= TimeSpan.FromMinutes(1);
                        bool Stopping = false;
                        while (!Started.Completion.Wait(Seams.PollInterval))
                        {
                            if (Volatile.Read(ref StopAsked) != 0 && !SaidStop)
                            {
                                SaidStop = true;
                                Lines.Say(W.ReceiverAskedToStop);
                            }
                            while (!InputEnded && Prompts.Terminal.NextKeyTyped() is TerminalInputKind Key)
                            {
                                if (Key == TerminalInputKind.EndOfInput)
                                {
                                    InputEnded = true;
                                    Lines.Say(W.ReceiverInputEnded);
                                    Started.Stop();
                                }
                                else if ((Key == TerminalInputKind.Escape || Key == TerminalInputKind.Interrupt) && !Stopping)
                                {
                                    Stopping = true;
                                    Lines.Say(BF.StoppingReceiver);
                                    Started.Stop();
                                }
                            }
                            if (Lines.TerminalGone)
                            {
                                Started.Stop();
                            }
                            BeamReceiveView View = Started.View();
                            if (View.FailedAttempts > FailedSaid)
                            {
                                FailedSaid = View.FailedAttempts;
                                Lines.Say(BF.AttemptFailed(View.AttemptsLeft));
                            }
                            //a sender of another version tried (PT3's F-03): said once for each
                            if (View.OtherVersionAttempts > OtherVersionSaid)
                            {
                                OtherVersionSaid = View.OtherVersionAttempts;
                                Lines.Say(BF.OtherVersionTried);
                            }
                            if (View.State != Last)
                            {
                                //a sender connecting, pairing, the package checked; Listening again after an attempt says nothing more
                                if (View.State is BeamReceiveState.Pairing or BeamReceiveState.Receiving or BeamReceiveState.Checking)
                                {
                                    Lines.Say(View.Words);
                                }
                                Last = View.State;
                            }
                            if (!SaidLastMinute && View.State == BeamReceiveState.Listening && View.TimeLeft <= TimeSpan.FromMinutes(1))
                            {
                                SaidLastMinute = true;
                                Lines.Say(BF.TimeLeft(View.TimeLeft));
                            }
                        }
                        //a request to stop that came with the end is said too
                        if (Volatile.Read(ref StopAsked) != 0 && !SaidStop)
                        {
                            Lines.Say(W.ReceiverAskedToStop);
                        }
                        BeamReceiveView End = Started.View();
                        if (End.State == BeamReceiveState.Arrived)
                        {
                            Received = Started.TakePackage();
                        }
                        for (int At = 0; At < End.EndWords.Count; At++)
                        {
                            Lines.Result(End.EndWords[At], End.State == BeamReceiveState.Arrived ? MessageSeverity.Info
                                : End.State is BeamReceiveState.Stopped or BeamReceiveState.Expired ? MessageSeverity.Info : MessageSeverity.Error);
                        }
                    }
                    finally
                    {
                        //stopped, its end published, and disposed: no listener, connection or task is left
                        Started.Stop();
                        Started.Completion.Wait(TimeSpan.FromSeconds(30));
                        Started.Dispose();
                    }
                }
            }
            //decided only once the keys and the signals are the console's again: a signal from here on ends it as anywhere else
            InteractiveStep After = InputEnded || Lines.TerminalGone ? InteractiveStep.EndOfInput : Volatile.Read(ref StopAsked) != 0 ? InteractiveStep.Stopped : InteractiveStep.Done;
            if (After != InteractiveStep.Done)
            {
                Received?.Discard();
                return (After, null, Refusal);
            }
            return (After, Received, Refusal);
        }

        // the code on a line of its own, while it is live: copied from the receiver for this one line and cleared at once
        private static void ShowCode(BeamLines Lines, BeamReceiveFlow Flow)
        {
            char[]? Code = Flow.CopyCode();
            if (Code == null)
            {
                return;
            }
            try
            {
                Lines.Say(BF.CodeLabel + ":");
                Lines.Say("    " + new string(Code), "    ");
            }
            finally
            {
                Array.Clear(Code);
            }
        }

        // lines while a receiver or a send runs: a terminal that is gone (a write's IOException) is remembered, and nothing more
        // is written to it
        private sealed class BeamLines
        {
            private readonly InteractivePrompts Prompts;
            internal BeamLines(InteractivePrompts Prompts) => this.Prompts = Prompts;
            internal bool TerminalGone { get; private set; }

            internal void Say(string Text, string Indent = "  ")
            {
                if (TerminalGone)
                {
                    return;
                }
                try
                {
                    Prompts.Say(Text, Indent);
                }
                catch (IOException)
                {
                    TerminalGone = true;
                }
            }

            internal void Result(string Text, string Severity)
            {
                if (TerminalGone)
                {
                    return;
                }
                try
                {
                    InteractiveTransfer.Result(Prompts, Text, Severity);
                }
                catch (IOException)
                {
                    TerminalGone = true;
                }
            }
        }
    }
}
