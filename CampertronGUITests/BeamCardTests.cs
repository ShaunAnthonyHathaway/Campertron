using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Campertron;
using Campertron.ViewModels;
using Campertron.Views;
using CampertronLibrary.function.Interactive;
using CampertronLibrary.function.Interactive.Transfer;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Apply;
using CampertronLibrary.function.Transfer.Beam.Flow;
using CampertronLibrary.function.Transfer.Flow;
using static CampertronGUITests.GuiTestHelpers;
using BF = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording;
using F = CampertronLibrary.function.Transfer.Flow.TransferFlowWording;
using W = Campertron.DesktopTransferWording;

namespace CampertronGUITests
{
    // Settings > System > Export and Import's Beam (v0.4.0's phase 22b, D151; business-rules-gui §46; business-rules-settings §50) in the
    // real window on the headless platform: the desktop GUI's adapter of Beam's shared flow, its receiver's import the card's own.
    // Beams on loopback only, with the shared flow's sender and receiver, a second card (desktop to desktop) and a real interactive
    // console session in this process (console to desktop, desktop to console). The receiver's saved files are compared with the
    // transfer core's own import of the same choices into a copy (the oracle, also the console's tests'). The settings folder's
    // plain-text SMTP password (the fixture's canary), a topic and the pairing code are searched for in the window's texts and its
    // accessibility tree; nothing reaches the network, and nothing may start a search or a send of a notification.
    [NonParallelizable]
    public partial class BeamCardTests : DesktopMonitoringTestBase
    {
        private const string Topic = "cnryTopic22bdesktop";
        private readonly List<BeamApplication> Apps = new();
        private BeamClock? Clock_;
        private Func<IReadOnlyList<BeamReceiveAddress>>? Addresses;
        private readonly List<string> Copied = new();
        private string Sender = null!;
        private string Copy = null!;
        private InteractiveTransferSeams OriginalSeams = null!;

        [SetUp]
        public void BeamSetUp()
        {
            Apps.Clear();
            Copied.Clear();
            Clock_ = null;
            Addresses = null;
            TransferApply.Step = (Name, Path_) => { };
            Sender = Path.Join(Folders.Root, "sender");
            Copy = Path.Join(Folders.Root, "copy");
            Directory.CreateDirectory(Sender);
            File.WriteAllText(Path.Join(Sender, "General.yaml"), "# the sender\noutputTo: Console\nrefreshRidbDataDayInterval: 30\nautoRefresh: false\n");
            File.WriteAllText(Path.Join(Sender, "Ntfy.yaml"), "enabled: true\nserver: https://ntfy.example.invalid\ntopic: " + Topic + "\n");
            File.WriteAllText(Path.Join(Sender, "Trip.yaml"), "# a trip\ndisplayName: Trip\nautoRun: false\ncampgroundID: '232447'\n");
            OriginalSeams = InteractiveTransfer.Seams;
            InteractiveTransfer.Seams = new InteractiveTransferSeams { PollInterval = TimeSpan.FromMilliseconds(5), WhenAskedToStop = Ask => new NoSignalWatch(), NewBeam = NewBeam };
        }

        [TearDown]
        public void BeamTearDown()
        {
            InteractiveTransfer.Seams = OriginalSeams;
            TransferApply.Step = (Name, Path_) => { };
            try
            {
                Assert.That(Apps.Any(A => A.Busy), Is.False, "a receiver or a send outlived its test");
            }
            finally
            {
                foreach (BeamApplication App in Apps)
                {
                    App.Dispose();
                }
            }
        }

        private sealed class NoSignalWatch : IDisposable
        {
            public void Dispose()
            {
            }
        }

        private BeamApplication NewBeam()
        {
            var App = new BeamApplication(Clock_, Addresses);
            lock (Apps)
            {
                Apps.Add(App);
            }
            return App;
        }

        // ---- the window and the card ----

        private (MainWindow Window, MainWindowViewModel ViewModel, TransferViewModel Card) Open()
        {
            var (Window, ViewModel) = ShowWindow(Transfer: new TransferSeams { NewBeam = NewBeam });
            ShowSettingsTab(Window, MainWindow.SystemSettingsTabIndex);
            Settle(Window);
            TransferViewModel Card = ViewModel.SystemSettings.Transfer!;
            Card.CopyText = Text => { Copied.Add(Text); return Task.FromResult(true); };
            return (Window, ViewModel, Card);
        }

        private static TransferView CardView(MainWindow Window) =>
            Named<SystemSettingsView>(Window, "SystemSettingsContent").FindControl<TransferView>("TransferContent") ?? throw new AssertionException("the card");

        private static T InCard<T>(MainWindow Window, string Name) where T : Control =>
            CardView(Window).FindControl<T>(Name) ?? CardView(Window).GetVisualDescendants().OfType<T>().FirstOrDefault(C => C.Name == Name)
            ?? throw new AssertionException(Name + " not found in the card");

        private static void Press(MainWindow Window, System.Windows.Input.ICommand Command)
        {
            Assert.That(Command.CanExecute(null), Is.True, "the action is available");
            Command.Execute(null);
            Settle(Window);
        }

        // the window's own tab and card, a receiver started on a free port, its code as the screen shows it
        private (int Port, string Code) Listen(MainWindow Window, TransferViewModel Card)
        {
            Press(Window, Card.ReceiveBeamCommand);
            int Port = BeamPorts.Free();
            Card.ReceivePort = Port.ToString(System.Globalization.CultureInfo.InvariantCulture);
            Press(Window, Card.StartReceiverCommand);
            Assert.That(Card.IsBeamListening, Is.True, Card.ReceivePortError ?? Card.ToString());
            string Code = InCard<TextBlock>(Window, "ShownCodeText").Text!;
            Assert.That(BeamPorts.Code.IsMatch(Code), Is.True, "the code on screen");
            return (Port, Code);
        }

        // every name, help text and value of the window's accessibility tree (the automation peers, as a screen reader reads them)
        private static List<string> AccessibilityTree(Control Root)
        {
            var Out = new List<string>();
            void Walk(AutomationPeer Peer)
            {
                Out.Add(Peer.GetName() ?? string.Empty);
                Out.Add(Peer.GetHelpText() ?? string.Empty);
                if (Peer.GetProvider<IValueProvider>() is IValueProvider Value)
                {
                    Out.Add(Value.Value ?? string.Empty);
                }
                foreach (AutomationPeer Child in Peer.GetChildren())
                {
                    Walk(Child);
                }
            }
            Walk(ControlAutomationPeer.CreatePeerForElement(Root));
            return Out;
        }

        private static string Normalized(string Code) => Code.Replace("-", "");

        private static bool HoldsCode(IEnumerable<string> Texts, string Code) =>
            Texts.Any(T => T.Contains(Code, StringComparison.Ordinal) || T.Replace("-", "").Replace(" ", "").Replace(",", "").Contains(Normalized(Code), StringComparison.Ordinal));

        private static Dictionary<string, string> Saved(string Folder) => Directory.GetFiles(Folder).Select(Path.GetFileName).Where(N => N!.EndsWith(".yaml", StringComparison.Ordinal))
            .ToDictionary(N => N!, N => Regex.Replace(File.ReadAllText(Path.Join(Folder, N)).Replace(Folder, "<folder>"), @"(Email\.password|Ntfy\.token)\.[0-9a-f]+", "$1.<id>"));

        private void CopyReceiver()
        {
            Directory.CreateDirectory(Copy);
            foreach (string File_ in Directory.GetFiles(Folders.Config).Where(F_ => F_.EndsWith(".yaml", StringComparison.Ordinal)))
            {
                File.Copy(File_, Path.Join(Copy, Path.GetFileName(File_)));
                if (!OperatingSystem.IsWindows())
                {
                    File.SetUnixFileMode(Path.Join(Copy, Path.GetFileName(File_)), File.GetUnixFileMode(File_));
                }
            }
        }

        // the transfer core's own import of the same choices into the copy (the oracle)
        private void ImportIntoCopy(string From, TransferExportSelection Selection)
        {
            string Key = System.Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
            bool Encrypted = Selection.Secrets.Any();
            TransferExportPackage Made = TransferExportFlow.Package(From, Selection, Encrypted ? Key : null);
            TransferReadResult Read = TransferPackageReader.Open(Made.Bytes!);
            TransferPackage Package = Read.Package ?? TransferPackageReader.Unlock(Read.Locked!, Key).Package!;
            TransferPreview Preview = TransferImport.Preview(Copy, Package);
            Assert.That(TransferApply.Apply(Preview, Preview.Revision, new TransferApplyHost(() => false, () => false, () => false)).Applied, Is.True);
        }

        // the card's own import of what arrived: the preview, Apply the import…, Apply now
        private static void ImportWhatArrived(MainWindow Window, TransferViewModel Card)
        {
            WaitUntil(() => Card.IsImportChoices, () => "settings arrived: " + Card);
            Assert.That(Card.CameByBeam, Is.True);
            Assert.That(InCard<TextBlock>(Window, "CameByBeamText").IsEffectivelyVisible, Is.True);
            Press(Window, Card.ShowPreviewCommand);
            WaitUntil(() => Card.IsImportPreview, () => "the preview: " + Card);
            Press(Window, Card.ApplyCommand);
            Press(Window, Card.ApplyNowCommand);
            WaitUntil(() => Card.IsImportResult && !Card.IsBusy, () => "the apply's end: " + Card);
            Settle(Window);
        }

        private TransferExportSelection Default(string Folder) => new TransferExportChoices(TransferExport.Offer(Folder)).Selection();

        // ---- the place, the defaults, nothing by itself ----

        [AvaloniaTest]
        public void TheCard_OffersSendAndReceiveByBeam_AfterImport_AndStartsNothingByItself()
        {
            var (Window, _, Card) = Open();
            Assert.That(InCard<Button>(Window, "SendBeamButton").Content, Is.EqualTo(W.SendBeamLabel));
            Assert.That(InCard<Button>(Window, "ReceiveBeamButton").Content, Is.EqualTo(W.ReceiveBeamLabel));
            var Start = InCard<WrapPanel>(Window, "TransferStartActions").Children.OfType<Button>().Select(B => B.Name).ToList();
            Assert.That(Start, Is.EqualTo(new[] { "ExportSettingsButton", "ImportSettingsButton", "SendBeamButton", "ReceiveBeamButton" }));
            Assert.That(Apps, Is.Empty, "no Beam made by showing the card");

            Press(Window, Card.ReceiveBeamCommand);
            Assert.That(Card.IsBeamReceiveSetup && Card.ReceiveThisComputerOnly && !Card.ReceiveOnLocalNetwork, Is.True, "This computer only by default");
            Assert.That(Card.ReceivePort, Is.EqualTo("8791"));
            Assert.That(Apps.Any(A => A.Busy), Is.False, "nothing listens before Start");
            Press(Window, Card.CancelCommand);
            Assert.That(Card.IsStart, Is.True);
        }

        // a send refused before anything is sent, in Beam's shared words (the console's too): an unsaved change at the start and
        // after the question, then a settings folder with nothing to send; the card's description ends with Beam's shared sentence
        [AvaloniaTest]
        public void ASend_IsRefusedByAnUnsavedChange_AndWhenThereIsNothingToSend_InBeamsSharedWords()
        {
            var (Window, ViewModel, Card) = Open();
            Assert.That(InCard<TextBlock>(Window, "TransferDescription").Text, Does.EndWith(" " + BF.Note), "Beam's sentence");
            Assert.That(InteractiveTransferWording.BeamNote, Is.EqualTo(BF.Note), "the console's menu shows the same one");

            ViewModel.Settings!.General.RefreshInterval.Text = "12";
            Settle(Window);
            Press(Window, Card.SendBeamCommand);
            Assert.That((Card.Stage, Card.Notice), Is.EqualTo((TransferStage.Start, BF.SendUnsaved)));
            Assert.That(SeverityOf(InCard<TextBlock>(Window, "TransferNoticeText")), Is.EqualTo("Error"));
            ViewModel.Settings.General.RevertCommand.Execute(null);
            Settle(Window);
            // and one made after the question was asked, before the send
            Press(Window, Card.SendBeamCommand);
            Press(Window, Card.ContinueToReceiverCommand);
            Card.SendToAnotherComputer = true;
            Card.BeamAddress = "127.0.0.1";
            Card.BeamPort = "8791";
            Card.PairingCode = "ABCD-EFGH-JKMN";
            Press(Window, Card.AskToSendCommand);
            Assert.That(Card.IsConfirmingSend, Is.True);
            ViewModel.Settings.General.RefreshInterval.Text = "13";
            Settle(Window);
            Press(Window, Card.SendNowCommand);
            Assert.That((Card.IsBeamSendTarget, Card.Problem), Is.EqualTo((true, BF.SendUnsaved)));
            Assert.That(Apps.Any(A => A.Busy), Is.False, "nothing was sent");
            Press(Window, Card.CancelCommand);
            ViewModel.Settings.General.RevertCommand.Execute(null);
            Settle(Window);

            // nothing to send: no settings file and no search file
            foreach (string Yaml in Directory.GetFiles(Card.ConfigPath, "*.yaml"))
            {
                File.Delete(Yaml);
            }
            Press(Window, Card.SendBeamCommand);
            Assert.That((Card.Stage, Card.Notice), Is.EqualTo((TransferStage.Start, BF.NothingToSend)));
            Assert.That(SeverityOf(InCard<TextBlock>(Window, "TransferNoticeText")), Is.Not.EqualTo("Error"));
            Window.Close();
        }

        // ---- the code: on screen, deliberately copied or spelled, never in the accessibility tree by itself ----

        [AvaloniaTest]
        public void TheReceiversCode_IsOnScreen_NotInTheAccessibilityTree_UntilSpelled_AndCopiedOnlyOnRequest()
        {
            var (Window, _, Card) = Open();
            (int Port, string Code) = Listen(Window, Card);

            Assert.That(Card.ListenWhere, Is.EqualTo(BF.Where(false, new[] { "127.0.0.1", "::1" })));
            Assert.That(Card.ListenPortText, Is.EqualTo(BF.Port(Port)));
            Assert.That(Card.TimeLeftText, Is.EqualTo(BF.TimeLeft(TimeSpan.FromMinutes(10))));
            Assert.That(Card.ListenStatus, Is.EqualTo(BF.ReceiveState(BeamReceiveState.Listening)));
            Assert.That(HoldsCode(AccessibilityTree(Window), Code), Is.False, "the code is not in the accessibility tree");
            Assert.That(Avalonia.Automation.AutomationProperties.GetLiveSetting(InCard<TextBlock>(Window, "ListenStatusText")), Is.EqualTo(Avalonia.Automation.AutomationLiveSetting.Polite));
            Assert.That(Copied, Is.Empty, "nothing copied by itself");

            Press(Window, Card.SpellCodeCommand);
            Settle(Window);
            TextBlock Spelled = InCard<TextBlock>(Window, "SpelledCodeText");
            Assert.That(Spelled.IsEffectivelyVisible && Spelled.IsFocused, Is.True, "the spelled code shown, the focus on it");
            Assert.That(Spelled.Text, Is.EqualTo(W.Spelled(Code)));
            Assert.That(HoldsCode(AccessibilityTree(Window), Code), Is.True, "now, on request, a screen reader reads it");
            Assert.That(Avalonia.Automation.AutomationProperties.GetLiveSetting(Spelled), Is.EqualTo(Avalonia.Automation.AutomationLiveSetting.Off), "never announced by a live region");

            Press(Window, Card.CopyCodeCommand);
            Assert.That(Copied, Is.EqualTo(new[] { Code }));
            Assert.That(Card.CopyStatus, Is.EqualTo(W.Copied(W.CodeName)), "said without the code");
            Press(Window, Card.CopyAddressCommand);
            Press(Window, Card.CopyPortCommand);
            Assert.That(Copied.Skip(1), Is.EqualTo(new[] { "127.0.0.1", Port.ToString(System.Globalization.CultureInfo.InvariantCulture) }));

            Press(Window, Card.StopReceiverCommand);
            WaitUntil(() => Card.IsBeamReceiveResult, () => "stopped: " + Card);
            Assert.That(Card.ResultText, Is.EqualTo("Stopped. Nothing was changed."));
            Assert.That(Card.ShownCode, Is.Null);
            Assert.That(HoldsCode(AccessibilityTree(Window), Code) || HoldsCode(InCard<StackPanel>(Window, "BeamListeningPanel").GetVisualDescendants().OfType<TextBlock>().Select(T => T.Text ?? ""), Code), Is.False, "the code is gone");
            Assert.That(BeamPorts.CanBind(IPAddress.Loopback, Port) && BeamPorts.CanBind(IPAddress.IPv6Loopback, Port), Is.True, "no listener left");
        }

        // ---- beams: the shared flow, another card, a real console ----

        [AvaloniaTest]
        public void TheSharedSender_ToTheDesktopReceiver_IsImportedAfterTheLocalYes_AsTheCoresOwnImportWould()
        {
            CopyReceiver();
            var (Window, _, Card) = Open();
            (int Port, string Code) = Listen(Window, Card);
            using var Tx = new BeamApplication();
            (BeamSendFlow? Send, _) = BeamSendFlow.Start(Tx, Sender, Default(Sender), "127.0.0.1", Port, Code);
            using (Send)
            {
                ImportWhatArrived(Window, Card);
                Assert.That(Send!.Completion.Wait(Long), Is.True);
                Assert.That(Send.Completion.Result.Delivered, Is.True);
            }
            Assert.That(Card.LastApply!.Applied, Is.True, Card.LastApply.ToString());
            ImportIntoCopy(Sender, Default(Sender));
            Assert.That(Saved(Folders.Config), Is.EqualTo(Saved(Copy)), "the same as the core's own import");
            Assert.That(File.ReadAllText(Folders.In("Trip.yaml")), Does.Contain("displayName: Trip"));
            Assert.That(File.ReadAllText(Folders.In("Email.yaml")), Does.Contain(ResultsFolders.Sentinel), "a file the package does not hold is never touched");
            Assert.That(Card.BeamHoldsClose, Is.False, "nothing of Beam waits after the apply");
            Assert.That(string.Join("\n", AccessibilityTree(Window)), Does.Not.Contain(Topic).And.Not.Contain(ResultsFolders.Sentinel));
        }

        [AvaloniaTest]
        public void TheDesktopSender_ToTheSharedReceiver_SendsTheExportsPackage_WithOneSecret_AndClaimsDeliveryOnly()
        {
            WriteNtfy();
            var (Window, _, Card) = Open();
            using var Rx = new BeamApplication();
            int Port = BeamPorts.Free();
            (BeamReceiveFlow? R, _) = BeamReceiveFlow.Start(Rx, false, null, Port);
            using (R)
            {
                string Code = new string(R!.CopyCode()!);
                Press(Window, Card.SendBeamCommand);
                Assert.That(Card.IsBeamSendChoices, Is.True);
                Assert.That(Card.Secrets.All(S => !S.IsChecked), Is.True, "no secret by default");
                Card.Secrets.Single(S => S.Label == "Ntfy's topic").IsChecked = true;
                Press(Window, Card.ContinueToReceiverCommand);
                Card.SendToAnotherComputer = true;
                Card.BeamAddress = "::1";
                Card.BeamPort = Port.ToString(System.Globalization.CultureInfo.InvariantCulture);
                Card.PairingCode = Code.ToLowerInvariant();
                Press(Window, Card.AskToSendCommand);
                Assert.That(Card.IsConfirmingSend, Is.True);
                Assert.That(Card.BeamSummarySecrets, Is.EqualTo(BF.SendSecrets(new[] { "ntfy's topic" })));
                Assert.That(InCard<Button>(Window, "DontSendButton").IsFocused, Is.True, "Don't send first");
                Press(Window, Card.SendNowCommand);
                Assert.That(Card.PairingCode, Is.Empty, "the code cleared from its box");
                WaitUntil(() => Card.IsBeamSendResult, () => "the send's end: " + Card);
                Assert.That(R.Completion.Wait(Long), Is.True);
                TransferPackage Package = R.TakePackage()!.Use()!;
                Assert.That(Package.Encrypted, Is.True);
                Assert.That(Package.Entries.Where(E => E.IsSecret).Select(E => E.Text), Is.EqualTo(new[] { Topic }));
            }
            Assert.That(Card.ResultText, Is.EqualTo("The receiver has the settings. They are applied only if the person at the receiver confirms them there."));
            Assert.That(Card.ResultNotes, Does.Contain(BF.DeliveryOnly));
            Assert.That(Card.ResultSeverity, Is.EqualTo("Info"));
            Assert.That(string.Join("\n", AccessibilityTree(Window)), Does.Not.Contain(Topic));
        }

        private void WriteNtfy()
        {
            Folders.Write("Ntfy.yaml", "enabled: true\nserver: https://ntfy.example.invalid\ntopic: " + Topic + "\n");
            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(Folders.In("Ntfy.yaml"), UnixFileMode.UserRead | UnixFileMode.UserWrite);
            }
        }

        // a second card (no window of its own) sends the sender folder's settings to the window's card
        [AvaloniaTest]
        public void DesktopToDesktop_TwoCards_TheReceiversImport_IsTheCoresOwn()
        {
            CopyReceiver();
            var (Window, _, Card) = Open();
            (int Port, string Code) = Listen(Window, Card);
            var Other = new TransferViewModel(Sender, new TransferHostFacts(), new TransferSeams { NewBeam = NewBeam, Post = Job => Dispatcher.UIThread.Post(Job) });
            Other.SendBeamCommand.Execute(null);
            Other.ContinueToReceiverCommand.Execute(null);
            Other.SendToAnotherComputer = true;
            Other.BeamAddress = "127.0.0.1";
            Other.BeamPort = Port.ToString(System.Globalization.CultureInfo.InvariantCulture);
            Other.PairingCode = Code;
            Other.AskToSendCommand.Execute(null);
            Other.SendNowCommand.Execute(null);
            ImportWhatArrived(Window, Card);
            WaitUntil(() => Other.IsBeamSendResult, () => "the other card's send: " + Other);
            Assert.That(Other.ResultText, Does.StartWith("The receiver has the settings."));
            ImportIntoCopy(Sender, Default(Sender));
            Assert.That(Saved(Folders.Config), Is.EqualTo(Saved(Copy)));
            Other.Detach();
        }

        // a real interactive console session in this process sends to the window's receiver
        [AvaloniaTest]
        public void ConsoleToDesktop_TheConsoleSends_TheWindowImportsAfterItsOwnYes()
        {
            CopyReceiver();
            var (Window, _, Card) = Open();
            (int Port, string Code) = Listen(Window, Card);
            var Terminal = new ConsoleScript(new ConsolePick("Export and Import"), new ConsolePick(BF.Send), new ConsolePick("Continue with these choices"), new ConsolePick(BF.DestinationThisComputer),
                TerminalInput.Line(Port.ToString(System.Globalization.CultureInfo.InvariantCulture)), TerminalInput.Line(Code), TerminalInput.Line("y"),
                new ConsolePick("Back to the main menu"), new ConsolePick("Exit"));
            Task<int> Console_ = Task.Run(() => InteractiveConsole.Run(Session(Terminal, Sender)));
            ImportWhatArrived(Window, Card);
            Assert.That(Console_.Wait(Long), Is.True);
            Assert.That(Console_.Result, Is.Zero);
            Assert.That(Terminal.Texts, Does.Contain("Info: The receiver has the settings. They are applied only if the person at the receiver confirms them there."));
            Assert.That(Terminal.SecretReads, Is.EqualTo(1));
            Assert.That(Terminal.AllText.Contains(Code, StringComparison.Ordinal), Is.False, "the code never at the sender");
            ImportIntoCopy(Sender, Default(Sender));
            Assert.That(Saved(Folders.Config), Is.EqualTo(Saved(Copy)));
        }

        // the window sends its own saved settings to a real interactive console's receiver, which applies after its own y
        [AvaloniaTest]
        public void DesktopToConsole_TheWindowSends_TheConsoleImportsAfterItsOwnYes()
        {
            Directory.CreateDirectory(Copy);
            File.WriteAllText(Path.Join(Copy, "General.yaml"), "# the receiver\noutputTo: Console\nrefreshRidbDataDayInterval: 14\nautoRefresh: true\n");
            string ConsoleFolder = Path.Join(Folders.Root, "console");
            Directory.CreateDirectory(ConsoleFolder);
            File.Copy(Path.Join(Copy, "General.yaml"), Path.Join(ConsoleFolder, "General.yaml"));
            var (Window, _, Card) = Open();
            int Port = BeamPorts.Free();
            ConsoleScript Terminal = null!;
            bool Started = false;
            Terminal = new ConsoleScript(new ConsolePick("Export and Import"), new ConsolePick(BF.Receive), new ConsolePick(BF.ThisComputerOnly),
                TerminalInput.Line(Port.ToString(System.Globalization.CultureInfo.InvariantCulture)), TerminalInput.Line("y"),
                (Action)(() => Volatile.Write(ref Started, true)),
                new ConsolePick("Show what the import would change"), new ConsolePick("Apply the import"), TerminalInput.Line("y"),
                new ConsolePick("Back to the main menu"), new ConsolePick("Exit"));
            Task<int> Console_ = Task.Run(() => InteractiveConsole.Run(Session(Terminal, ConsoleFolder)));
            WaitUntil(() => Volatile.Read(ref Started) && Terminal.ShownCode() != null, () => "the console listens: " + Terminal.AllText);
            Press(Window, Card.SendBeamCommand);
            Press(Window, Card.ContinueToReceiverCommand);
            Card.SendToAnotherComputer = true;
            Card.BeamAddress = "127.0.0.1";
            Card.BeamPort = Port.ToString(System.Globalization.CultureInfo.InvariantCulture);
            Card.PairingCode = Terminal.ShownCode()!;
            Press(Window, Card.AskToSendCommand);
            Press(Window, Card.SendNowCommand);
            WaitUntil(() => Card.IsBeamSendResult, () => "the send's end: " + Card);
            Assert.That(Console_.Wait(Long), Is.True, Terminal.AllText);
            Assert.That(Console_.Result, Is.Zero);
            Assert.That(Terminal.Texts, Does.Contain("Info: " + TransferImportWording.Applied));
            ImportIntoCopy(Folders.Config, Default(Folders.Config));
            Assert.That(Saved(ConsoleFolder), Is.EqualTo(Saved(Copy).ToDictionary(P => P.Key, P => P.Value)), "the console's import is the core's own");
        }

        private InteractiveSession Session(InteractiveTerminal Terminal, string Settings) =>
            new InteractiveSession(Terminal, typeof(InteractiveConsole).Assembly, () => new DateTime(2026, 11, 30, 12, 0, 0, DateTimeKind.Utc),
                () => new CampertronInternalConfig { ConfigPath = Settings, CachePath = Path.Join(Folders.Root, "console-cache"), ContainerMode = false });

        // ---- refusals and their words at their fields ----

        [AvaloniaTest]
        public void TheSendersFields_AreJudgedByTheSharedRules_AtTheirFields_TheFirstTakesTheFocus_AndTheCodeIsNeverShown()
        {
            var (Window, _, Card) = Open();
            Press(Window, Card.SendBeamCommand);
            Press(Window, Card.ContinueToReceiverCommand);
            Card.SendToAnotherComputer = true;
            Card.BeamAddress = "receiver.local";
            Card.BeamPort = "80";
            Card.PairingCode = "ABCD-EFGH-JKM0";
            Press(Window, Card.AskToSendCommand);
            Settle(Window);
            Assert.That(Card.BeamAddressError, Is.EqualTo("That is not an address to send to. Type the IP address the receiver shows."));
            Assert.That(Card.BeamPortError, Is.EqualTo("That is not a port to send to. Type the port the receiver shows."));
            Assert.That(Card.BeamCodeError, Is.EqualTo("That is not a pairing code: a code has 12 letters and digits, as the receiver shows it."));
            Assert.That(InCard<TextBox>(Window, "BeamAddressBox").IsFocused, Is.True, "the first field with a problem has the focus");
            Assert.That(Card.PairingCode, Is.Empty, "a refused code is cleared");
            Assert.That(Card.IsConfirmingSend, Is.False);
            Assert.That(Apps.Any(A => A.Busy), Is.False, "nothing connected");
            // the masked box: its accessibility value is the mask
            Card.PairingCode = "QFE6QP3J8WF9";
            Settle(Window);
            TextBox Box = InCard<TextBox>(Window, "BeamCodeBox");
            Assert.That(Box.PasswordChar, Is.Not.EqualTo(default(char)), "masked");
            Assert.That(Box, Is.InstanceOf<SecretTextBox>(), "its accessibility value is the mask, also if revealed");
            Assert.That(ControlAutomationPeer.CreatePeerForElement(Box).GetProvider<IValueProvider>()!.Value, Is.EqualTo(new string('•', 12)));
            Assert.That(HoldsCode(AccessibilityTree(Window), "QFE6-QP3J-8WF9"), Is.False);
        }

        [AvaloniaTest]
        public void AWrongCode_IsNotAccepted_TheReceiverSaysTheAttemptsLeft_AndThePortInUse_IsSaidAtThePort()
        {
            var (Window, _, Card) = Open();
            (int Port, string Code) = Listen(Window, Card);
            using var Tx = new BeamApplication();
            string Wrong = (Code[0] == 'A' ? "B" : "A") + Code.Substring(1);
            (BeamSendFlow? Send, _) = BeamSendFlow.Start(Tx, Sender, Default(Sender), "127.0.0.1", Port, Wrong);
            using (Send)
            {
                Assert.That(Send!.Completion.Wait(Long), Is.True);
                Assert.That(Send.Completion.Result.Words[0], Is.EqualTo("The pairing code was not accepted. Check the code the receiver shows, then send again."));
            }
            WaitUntil(() => Card.ListenStatus == BF.AttemptFailed(4), () => "the attempt said: " + Card.ListenStatus);
            Assert.That(Card.IsBeamListening && Card.ShownCode == Code, Is.True, "it keeps listening, the same code");
            Press(Window, Card.StopReceiverCommand);
            WaitUntil(() => Card.IsBeamReceiveResult, () => Card.ToString());
            Press(Window, Card.DoneCommand);

            // a port in use: said at the port, the focus there, nothing listens
            using var Holder = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            int Busy = BeamPorts.Free();
            Holder.Bind(new IPEndPoint(IPAddress.Loopback, Busy));
            Holder.Listen();
            Press(Window, Card.ReceiveBeamCommand);
            Card.ReceivePort = Busy.ToString(System.Globalization.CultureInfo.InvariantCulture);
            Press(Window, Card.StartReceiverCommand);
            Settle(Window);
            Assert.That(Card.ReceivePortError, Is.EqualTo("That port is already in use on this computer. Choose another port."));
            Assert.That(InCard<TextBox>(Window, "ReceivePortBox").IsFocused, Is.True);
            Assert.That(Card.IsBeamReceiveSetup, Is.True);
            Press(Window, Card.CancelCommand);
        }

        [AvaloniaTest]
        public void LocalNetwork_ListsThisComputersAddresses_SaysWhenThereIsNone_AndNeverListensOnEvery()
        {
            int Calls = 0;
            var Fake = new BeamReceiveAddress(IPAddress.Parse("192.0.2.10"), "test0");
            Addresses = () => Calls++ == 0 ? Array.Empty<BeamReceiveAddress>() : new[] { Fake };
            var (Window, _, Card) = Open();
            Press(Window, Card.ReceiveBeamCommand);
            Card.ReceiveOnLocalNetwork = true;
            Settle(Window);
            Assert.That(Card.NoLocalAddress, Is.True);
            Assert.That(InCard<TextBlock>(Window, "NoLocalAddressText").IsEffectivelyVisible, Is.True);
            Card.ReceiveOnLocalNetwork = false;
            Card.ReceiveOnLocalNetwork = true;
            Settle(Window);
            Assert.That(Card.LocalAddresses.Select(A => A.Label), Is.EqualTo(new[] { "192.0.2.10 (test0)" }));
            Assert.That(Card.SelectedLocalAddress!.Label, Is.EqualTo("192.0.2.10 (test0)"));
            Card.ReceivePort = BeamPorts.Free().ToString(System.Globalization.CultureInfo.InvariantCulture);
            Press(Window, Card.StartReceiverCommand);
            Assert.That(Card.ReceivePortError, Is.EqualTo("That address can't be used for receiving. Choose one of this computer's own addresses."));
            Assert.That(Card.IsBeamListening, Is.False);
            Press(Window, Card.CancelCommand);
        }

        // ---- time ----

        [AvaloniaTest]
        public void TenMinutes_StopTheReceiver_InItsWords_WarnedInTheLastMinute()
        {
            Clock_ = new BeamClock();
            var (Window, _, Card) = Open();
            Listen(Window, Card);
            WaitUntil(() => Clock_.HasTimerDueIn(TimeSpan.FromMinutes(10)), () => "the 10 minutes armed");
            Clock_.Advance(TimeSpan.FromMinutes(9) + TimeSpan.FromSeconds(30));
            Card.Tick();
            Settle(Window);
            Assert.That(Card.IsLastMinute, Is.True);
            Assert.That(InCard<Control>(Window, "LastMinuteBlock").IsEffectivelyVisible, Is.True);
            // never color alone: the warning is its words, in a Warning block (its icon and label)
            Assert.That(InCard<TextBlock>(Window, "LastMinuteText").Text, Is.EqualTo("Less than a minute is left before the receiver stops by itself."));
            Assert.That(InCard<SeverityBlock>(Window, "LastMinuteBlock").Severity, Is.EqualTo("Warning"));
            Assert.That(InCard<TextBlock>(Window, "ListenStatusText").Text, Is.Not.Empty, "the state in words");
            Clock_.Advance(TimeSpan.FromMinutes(1));
            WaitUntil(() => Card.IsBeamReceiveResult, () => Card.ToString());
            Assert.That(Card.ResultText, Is.EqualTo("The receiver stopped by itself after 10 minutes without a sender. Start it again for a new pairing code. Nothing was changed."));
        }

        [AvaloniaTest]
        public void SettingsThatArrived_AndWereNotUsedFor15Minutes_AreDiscarded_AndNothingIsApplied()
        {
            Clock_ = new BeamClock();
            var (Window, _, Card) = Open();
            Dictionary<string, string> Before = Saved(Folders.Config);
            (int Port, string Code) = Listen(Window, Card);
            using var Tx = new BeamApplication();
            (BeamSendFlow? Send, _) = BeamSendFlow.Start(Tx, Sender, Default(Sender), "127.0.0.1", Port, Code);
            using (Send)
            {
                WaitUntil(() => Card.IsImportChoices, () => Card.ToString());
                Assert.That(Card.BeamHoldsClose, Is.True, "what arrived waits");
                Clock_.Advance(BeamReceivedPackage.UnusedLimit);
                Card.Tick();
                Settle(Window);
            }
            Assert.That(Card.IsImportResult, Is.True);
            Assert.That(Card.ResultText, Is.EqualTo(BF.PackageExpired));
            Assert.That(Card.BeamHoldsClose, Is.False);
            Assert.That(Saved(Folders.Config), Is.EqualTo(Before));
        }

        // ---- the window's close ----

        [AvaloniaTest]
        public void TheWindowsClose_WhileTheReceiverListens_AsksFirst_KeepOpenKeepsIt_StopAndCloseFreesThePort()
        {
            var (Window, ViewModel, Card) = Open();
            (int Port, _) = Listen(Window, Card);
            Assert.That(ViewModel.HoldsClose(true), Is.True);
            Settle(Window);
            Assert.That(ViewModel.IsConfirmingBeamClose && ViewModel.IsAskingAboutClose, Is.True);
            Assert.That(Named<Button>(Window, "KeepBeamOpenButton").IsFocused, Is.True, "Keep Campertron open first");
            Assert.That(Named<TabControl>(Window, "MainTabControl").IsEnabled, Is.False);
            ViewModel.KeepBeamOpen();
            Settle(Window);
            Assert.That(Card.IsBeamListening, Is.True, "kept on");
            Assert.That(ViewModel.HoldsClose(false), Is.False, "never asked for a close that is not the person's");
            bool Allowed = false;
            ViewModel.CloseAllowed += () => Allowed = true;
            ViewModel.HoldsClose(true);
            ViewModel.StopBeamAndClose();
            Assert.That(Allowed, Is.True);
            Assert.That(BeamPorts.CanBind(IPAddress.Loopback, Port), Is.True, "the listener closed before the window");
            Assert.That(Card.BeamHoldsClose, Is.False);
        }

        // with the monitoring on, Stop Beam and close stops Beam before the monitoring's own question: kept open there, the
        // monitoring runs on and no receiver is left (the window's end, which disposes Beam too, has not come)
        [AvaloniaTest]
        public void TheWindowsClose_WithTheMonitoringOn_StopsBeamBeforeTheMonitoringsQuestion()
        {
            WriteSearch();
            var (Window, ViewModel, Card) = Open();
            ShowMonitoringTab(Window);
            Press(ViewModel.MonitoringTab!.StartCommand);
            Waited.Await();
            Waiting(ViewModel);
            ViewModel.MonitoringTab.Update();
            ShowSettingsTab(Window, MainWindow.SystemSettingsTabIndex);
            Settle(Window);
            (int Port, _) = Listen(Window, Card);
            bool Allowed = false;
            ViewModel.CloseAllowed += () => Allowed = true;
            Assert.That(ViewModel.HoldsClose(true), Is.True);
            Settle(Window);
            Assert.That((ViewModel.IsConfirmingBeamClose, ViewModel.IsConfirmingClose), Is.EqualTo((true, false)), "Beam's question first");
            ViewModel.StopBeamAndClose();
            Settle(Window);
            Assert.That((ViewModel.IsConfirmingBeamClose, ViewModel.IsConfirmingClose, Allowed, Window.IsVisible), Is.EqualTo((false, true, false, true)), "then the monitoring's");
            WaitUntil(() => BeamPorts.CanBind(IPAddress.Loopback, Port) && BeamPorts.CanBind(IPAddress.IPv6Loopback, Port), () => "the receiver stopped before the monitoring's question");
            Assert.That((Card.IsBeamListening, Card.BeamHoldsClose), Is.EqualTo((false, false)));
            Press(Window, ViewModel.KeepOpenCommand);
            Assert.That((ViewModel.IsConfirmingClose, Window.IsVisible, Card.IsBeamListening), Is.EqualTo((false, true, false)), "kept open: Beam stays off");
            Assert.That(ViewModel.Monitoring!.Controller.View().Phase, Is.EqualTo(MonitoringControlPhase.Running), "the monitoring runs on");
            Window.Close();
        }

        // a send that waits for a receiver's answer: the close asks, then stops it
        [AvaloniaTest]
        public void TheWindowsClose_DuringASend_AsksFirst_AndStopAndCloseStopsTheSend()
        {
            var (Window, ViewModel, Card) = Open();
            using var Silent = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            Silent.Bind(new IPEndPoint(IPAddress.Loopback, 0));
            Silent.Listen();
            int Port = ((IPEndPoint)Silent.LocalEndPoint!).Port;
            Press(Window, Card.SendBeamCommand);
            Press(Window, Card.ContinueToReceiverCommand);
            Card.SendToAnotherComputer = true;
            Card.BeamAddress = "127.0.0.1";
            Card.BeamPort = Port.ToString(System.Globalization.CultureInfo.InvariantCulture);
            Card.PairingCode = "ABCD-EFGH-JKMN";
            Press(Window, Card.AskToSendCommand);
            Press(Window, Card.SendNowCommand);
            Assert.That(Card.IsBeamSending, Is.True);
            Assert.That(ViewModel.HoldsClose(true), Is.True);
            Assert.That(ViewModel.IsConfirmingBeamClose, Is.True);
            ViewModel.StopBeamAndClose();
            WaitUntil(() => !Apps.Any(A => A.Busy), () => "the send stopped");
        }

        // the apply of what arrived can't be cancelled: the close waits for it, then asks nothing more of Beam
        [AvaloniaTest]
        public void TheWindowsClose_DuringTheApplyOfWhatArrived_WaitsForIt()
        {
            var (Window, ViewModel, Card) = Open();
            (int Port, string Code) = Listen(Window, Card);
            using var Hold = new ManualResetEventSlim(false);
            TransferApply.Step = (Name, Path_) =>
            {
                if (Name == "lock")
                {
                    Hold.Wait(Long);
                }
            };
            using var Tx = new BeamApplication();
            (BeamSendFlow? Send, _) = BeamSendFlow.Start(Tx, Sender, Default(Sender), "127.0.0.1", Port, Code);
            using (Send)
            {
                WaitUntil(() => Card.IsImportChoices, () => Card.ToString());
                Press(Window, Card.ShowPreviewCommand);
                WaitUntil(() => Card.IsImportPreview, () => Card.ToString());
                Press(Window, Card.ApplyCommand);
                Press(Window, Card.ApplyNowCommand);
                Assert.That(Card.IsBusy, Is.True);
                Assert.That(ViewModel.HoldsClose(true), Is.True, "held while the apply runs");
                Assert.That(ViewModel.IsConfirmingBeamClose, Is.False, "the apply is waited for first, not asked about");
                Hold.Set();
                WaitUntil(() => !Card.IsBusy, () => Card.ToString());
            }
            Assert.That(Card.LastApply!.Applied, Is.True);
            Assert.That(ViewModel.HoldsClose(true), Is.False, "nothing of Beam is left to ask about");
        }

        // ---- the layout: both themes, the minimum width and a wide window, every critical control within the card ----

        [AvaloniaTest]
        public void AtTheMinimumWidthAndWide_InLightAndDark_TheReceiversAndTheSendersControls_AreInsideTheCard()
        {
            foreach (ThemeVariant Theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
            {
                foreach (double Width in new[] { 720.0, 1400.0 })
                {
                    var (Window, _, Card) = Open();
                    Application.Current!.RequestedThemeVariant = Theme;
                    Window.Width = Width;
                    Settle(Window);
                    Listen(Window, Card);
                    Settle(Window);
                    AssertInsideCard(Window, "StopReceiverButton", "CopyCodeButton", "SpellCodeButton", "CopyAddressButton", "CopyPortButton", "ShownCodeText", "TimeLeftTextBlock", "ListenStatusText");
                    Press(Window, Card.StopReceiverCommand);
                    WaitUntil(() => Card.IsBeamReceiveResult, () => Card.ToString());
                    Press(Window, Card.DoneCommand);
                    Press(Window, Card.SendBeamCommand);
                    Press(Window, Card.ContinueToReceiverCommand);
                    Settle(Window);
                    AssertInsideCard(Window, "BeamDestinationHeading", "SendToThisComputerRadio", "SendToThisComputerHelpText", "SendToAnotherComputerRadio", "SendToAnotherComputerHelpText");
                    Card.SendToAnotherComputer = true;
                    Settle(Window);
                    AssertInsideCard(Window, "BeamDestinationInstructionText", "BeamAddressBox", "BeamPortBox", "BeamCodeBox", "SendButton", "BackToSendChoicesButton", "TransferCancelButton");
                    Press(Window, Card.CancelCommand);
                    Window.Close();
                }
            }
            Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
        }

        private static void AssertInsideCard(MainWindow Window, params string[] Names)
        {
            Border Card = InCard<Border>(Window, "TransferCard");
            foreach (string Name in Names)
            {
                Control C = InCard<Control>(Window, Name);
                Assert.That(C.IsEffectivelyVisible, Is.True, Name + " is shown");
                Point? TopLeft = C.TranslatePoint(new Point(0, 0), Card);
                Assert.That(TopLeft, Is.Not.Null, Name);
                Assert.That(TopLeft!.Value.X >= 0 && TopLeft.Value.X + C.Bounds.Width <= Card.Bounds.Width + 0.5, Is.True,
                    Name + " fits the card's width (" + TopLeft.Value.X + " + " + C.Bounds.Width + " of " + Card.Bounds.Width + ")");
                Assert.That(C.Bounds.Width > 0 && C.Bounds.Height > 0, Is.True, Name + " is not clipped to nothing");
            }
        }

        // ---- the keyboard: every control of the receiver and the sender is reached by Tab, in the order shown ----

        [AvaloniaTest]
        public void ByTheKeyboardAlone_EveryCriticalControl_IsReachedInTheOrderShown_AndEscapeStopsTheReceiver()
        {
            var (Window, _, Card) = Open();
            (int Port, _) = Listen(Window, Card);
            List<string> Order = TabOrder(Window);
            AssertInOrder(Order, "CopyAddressButton", "CopyPortButton", "CopyCodeButton", "SpellCodeButton", "StopReceiverButton");
            Window.Focus();
            InCard<Button>(Window, "StopReceiverButton").Focus();
            KeyPress(Window, Key.Escape);
            WaitUntil(() => Card.IsBeamReceiveResult, () => "Escape stopped it: " + Card);
            Assert.That(BeamPorts.CanBind(IPAddress.Loopback, Port), Is.True);
            Press(Window, Card.DoneCommand);
            Press(Window, Card.SendBeamCommand);
            Press(Window, Card.ContinueToReceiverCommand);
            // where the receiving Campertron is (D189): its choices first, then what the choice needs
            AssertInOrder(TabOrder(Window), "SendToThisComputerRadio", "SendButton", "BackToSendChoicesButton", "TransferCancelButton");
            Card.SendToAnotherComputer = true;
            Settle(Window);
            AssertInOrder(TabOrder(Window), "SendToAnotherComputerRadio", "BeamAddressBox", "BeamPortBox", "BeamCodeBox", "SendButton", "BackToSendChoicesButton", "TransferCancelButton");
            Press(Window, Card.CancelCommand);
        }

        // the card's controls Tab reaches from the step's heading, in order (real Tab presses through the window's own handling)
        private static List<string> TabOrder(MainWindow Window)
        {
            InCard<Control>(Window, "TransferStepHeading").Focus();
            Dispatcher.UIThread.RunJobs();
            var Seen = new List<string>();
            for (int i = 0; i < 60; i++)
            {
                Window.KeyPress(Key.Tab, RawInputModifiers.None, PhysicalKey.Tab, null);
                Dispatcher.UIThread.RunJobs();
                if (TopLevel.GetTopLevel(Window)?.FocusManager?.GetFocusedElement() is Control C && C.Name != null && !Seen.Contains(C.Name))
                {
                    Seen.Add(C.Name);
                }
            }
            return Seen;
        }

        private static void AssertInOrder(List<string> Order, params string[] Names)
        {
            int At = -1;
            foreach (string Name in Names)
            {
                int Found = Order.IndexOf(Name);
                Assert.That(Found, Is.GreaterThan(At), Name + " reached by Tab after the one before it; the order: " + string.Join(", ", Order));
                At = Found;
            }
        }

        private static void KeyPress(MainWindow Window, Key Key)
        {
            Window.KeyPress(Key, RawInputModifiers.None, PhysicalKey.Escape, null);
            Settle(Window);
        }
    }
}
