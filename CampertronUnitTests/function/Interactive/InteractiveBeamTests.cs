using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Interactive;
using CampertronLibrary.function.Interactive.Transfer;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Apply;
using CampertronLibrary.function.Transfer.Beam.Flow;
using CampertronLibrary.function.Transfer.Flow;
using CampertronUnitTests.function.Beam;
using CampertronUnitTests.function.Beam.Network;
using CampertronUnitTests.function.Transfer;
using BF = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording;
using F = CampertronLibrary.function.Transfer.Flow.TransferFlowWording;
using W = CampertronLibrary.function.Interactive.Transfer.InteractiveTransferWording;

namespace CampertronUnitTests.function.Interactive
{
    // The interactive console's Beam (v0.4.0's phase 22, D150; business-rules §43; groups BM-A, BM-I, BM-L, BM-S): the console's
    // send and receive, driven by the terminal that answers a choice by its label (MenuTerminal), on loopback only. A console sends
    // to another console in this process (each on its own thread, each with its own session, terminal and settings folder), to the
    // shared flow's receiver, and receives from the shared flow's sender. Judged by the settings folders' files (the receiver's
    // compared with the transfer core's own import of the same choices into a copy), the words written, the activities and the
    // ports. The secrets of both computers and the pairing code are canaries: the code only on the receiver's own screen, never at
    // the sender; no secret in any line. Nothing is sent by email or ntfy, no monitoring is made, and nothing reaches the network.
    [NonParallelizable]
    public partial class InteractiveBeamTests
    {
        private string Root = string.Empty;
        private string Sender => Path.Join(Root, "sender");
        private string Receiver => Path.Join(Root, "receiver");
        private string Copy => Path.Join(Root, "copy");

        private InteractiveTransferSeams OriginalSeams = null!;
        private Action<string, string?> OriginalApplyStep = null!;
        private TextWriter OriginalOut = null!;
        private TextWriter OriginalErr = null!;
        private StringWriter Out = null!;
        private StringWriter Err = null!;
        private readonly List<BeamApplication> Apps = new();
        private ManualTime? Clock;
        private Func<IReadOnlyList<BeamReceiveAddress>>? Addresses;
        // since v0.6.1 (D188): whether the console's Beam is told that Campertron runs in its container, and the container's own
        // networks as a test gives them (InteractiveBeamTests.Container.cs)
        private bool InContainer;
        private Func<IReadOnlyList<BeamAttachedSubnet>?>? Subnets;
        private Action? AskToStop;
        private int Registered;

        [SetUp]
        public void Folders()
        {
            Root = Path.Join(Path.GetTempPath(), "CampertronInteractiveBeam-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Sender);
            Directory.CreateDirectory(Receiver);
            OriginalSeams = InteractiveTransfer.Seams;
            OriginalApplyStep = TransferApply.Step;
            Apps.Clear();
            Clock = null;
            Addresses = null;
            InContainer = false;
            Subnets = null;
            AskToStop = null;
            Registered = 0;
            InteractiveTransfer.Seams = Seams();
            OriginalOut = Console.Out;
            OriginalErr = Console.Error;
            Out = new StringWriter();
            Err = new StringWriter();
            Console.SetOut(Out);
            Console.SetError(Err);
            SenderFiles();
            ReceiverFiles();
        }

        [TearDown]
        public void Restore()
        {
            InteractiveTransfer.Seams = OriginalSeams;
            TransferApply.Step = OriginalApplyStep;
            Console.SetOut(OriginalOut);
            Console.SetError(OriginalErr);
            try
            {
                Assert.That(Out.ToString() + Err.ToString(), Is.Empty, "the console's Beam wrote to standard output or error outside its terminal");
                // every console's Beam ended with it: no receiver or send left
                Assert.That(Apps.Any(A => A.Busy), Is.False, "a receiver or a send outlived its console");
            }
            finally
            {
                foreach (BeamApplication App in Apps)
                {
                    App.Dispose();
                }
                Out.Dispose();
                Err.Dispose();
                if (Directory.Exists(Root))
                {
                    Directory.Delete(Root, true);
                }
            }
        }

        private InteractiveTransferSeams Seams(Func<bool>? Unsaved = null, TimeSpan? Poll = null) => new InteractiveTransferSeams
        {
            PollInterval = Poll ?? TimeSpan.FromMilliseconds(5),
            HasUnsavedChanges = Unsaved ?? (() => false),
            // the console's SIGTERM and SIGHUP as this seam gives them; Registered counts the registrations held (PT3's F-01)
            WhenAskedToStop = Ask =>
            {
                Volatile.Write(ref AskToStop, Ask);
                Interlocked.Increment(ref Registered);
                return new Released(() => Interlocked.Decrement(ref Registered));
            },
            NewBeam = () =>
            {
                var App = new BeamApplication(Clock, Addresses, InContainer, Subnets);
                lock (Apps)
                {
                    Apps.Add(App);
                }
                return App;
            }
        };

        private sealed class Released : IDisposable
        {
            private Action? Do;
            internal Released(Action Do) => this.Do = Do;
            public void Dispose() => Interlocked.Exchange(ref Do, null)?.Invoke();
        }

        // ---- the folders, the scripts and the sessions ----

        private const string SenderGeneral = "# the sender's settings\noutputTo: Console\nrefreshRidbDataDayInterval: 30\nlastRidbDataRefresh: '2026-10-01T08:00:00.0000000Z'\nautoRefresh: false\n";
        private const string SenderEmail = "smtpServer: mail.example.com\nsmtpPort: 587\nsmtpUsername: there@example.com\nsmtpPassword: " + TransferTestBase.SmtpCanary + "\nsendToAddressList:\n- there@example.com\nsendFromAddress: there@example.com\n";
        private const string SenderNtfy = "enabled: true\nserver: https://ntfy.example.com\ntopic: " + TransferTestBase.TopicCanary + "\n";

        private void SenderFiles()
        {
            File.WriteAllText(Path.Join(Sender, "General.yaml"), SenderGeneral);
            File.WriteAllText(Path.Join(Sender, "Email.yaml"), SenderEmail);
            File.WriteAllText(Path.Join(Sender, "Ntfy.yaml"), SenderNtfy);
            File.WriteAllText(Path.Join(Sender, "Trip.yaml"), TransferApplyTestBase.PackageSearch);
        }

        private void ReceiverFiles()
        {
            File.WriteAllText(Path.Join(Receiver, "General.yaml"), TransferApplyTestBase.ReceiverGeneral);
            File.WriteAllText(Path.Join(Receiver, "Email.yaml"), TransferApplyTestBase.ReceiverEmail);
            File.WriteAllText(Path.Join(Receiver, "Ntfy.yaml"), TransferApplyTestBase.ReceiverNtfy);
            File.WriteAllText(Path.Join(Receiver, "Here.yaml"), TransferApplyTestBase.ReceiverSearch);
            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(Path.Join(Receiver, "Email.yaml"), UnixFileMode.UserRead | UnixFileMode.UserWrite);
                File.SetUnixFileMode(Path.Join(Receiver, "Ntfy.yaml"), UnixFileMode.UserRead | UnixFileMode.UserWrite);
            }
        }

        private static Pick P(string Label) => new Pick(Label);
        private static TerminalInput L(string Text) => TerminalInput.Line(Text);
        private static TerminalInput L(int Number) => TerminalInput.Line(Number.ToString(System.Globalization.CultureInfo.InvariantCulture));
        private static readonly TerminalInput Yes = TerminalInput.Line("y");
        private static readonly TerminalInput No = TerminalInput.Line("n");
        private static Action Do(Action A) => A;
        private static object[] Script(params object[][] Parts) => Parts.SelectMany(Part => Part).ToArray();

        private static readonly object[] IntoSend = { P(W.ExportAndImport), P(BF.Send) };

        // the send's step lines in the flow's order, its ends left out. The console says the step the flow has reached each time it
        // looks (D150): Connecting's when it first looks before the connection was made, else a later one's first, or none once the
        // send has ended (a slower machine: CI #465 and #466, Release dry run #192), so a test never waits for one step's line
        private static readonly List<string> SendStepLines = new[] { BeamSendStep.Connecting, BeamSendStep.Pairing, BeamSendStep.Proving, BeamSendStep.Preparing, BeamSendStep.Sending, BeamSendStep.Waiting }.Select(BF.SendStep).ToList();
        private static readonly object[] IntoReceive = { P(W.ExportAndImport), P(BF.Receive) };
        private static readonly object[] OutToExit = { P("Back to the main menu"), P("Exit") };
        private const string SmtpChoice = "SECRET the SMTP password: left out";
        private const string TopicChoice = "SECRET ntfy's topic: left out";

        private InteractiveSession Session(InteractiveTerminal Terminal, string Settings) =>
            new InteractiveSession(Terminal, typeof(InteractiveConsole).Assembly, () => new DateTime(2026, 11, 30, 12, 0, 0, DateTimeKind.Utc),
                () => new CampertronInternalConfig { ConfigPath = Settings, CachePath = Path.Join(Root, "cache"), ContainerMode = false });

        // a console on a thread of its own, bounded by the guard
        private Task<int> Console_(MenuTerminal Terminal, string Settings) => Task.Run(() => InteractiveConsole.Run(Session(Terminal, Settings)));

        private static readonly Regex ShownCode = new Regex(@"^\s+([A-Z2-9]{4}-[A-Z2-9]{4}-[A-Z2-9]{4})$", RegexOptions.CultureInvariant);

        // the code the receiver showed: read on the receiver's own thread (an action of its script), from its own lines
        private static string CodeOf(MenuTerminal Receiving) => Receiving.Written.Select(W_ => ShownCode.Match(W_.Text)).Last(M => M.Success).Groups[1].Value;

        private static string Other(string Code) => (Code[0] == 'A' ? "B" : "A") + Code.Substring(1);

        private static Dictionary<string, string> Snapshot(string Folder) => Directory.GetFileSystemEntries(Folder, "*", SearchOption.AllDirectories).ToDictionary(P_ => Path.GetRelativePath(Folder, P_),
            P_ => File.Exists(P_) ? System.Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(P_))) : "folder");

        // the settings and search files' texts (the backups, the lock and a secret file's name, which holds a new id, apart)
        private static Dictionary<string, string> Saved(string Folder) => Directory.GetFiles(Folder).Select(Path.GetFileName).Where(N => N!.EndsWith(".yaml", StringComparison.Ordinal))
            .ToDictionary(N => N!, N => Regex.Replace(File.ReadAllText(Path.Join(Folder, N)).Replace(Folder, "<folder>"), @"(Email\.password|Ntfy\.token)\.[0-9a-f]+", "$1.<id>"));

        private static string? SecretFileText(string Folder, string Prefix) =>
            Directory.GetFiles(Folder).Where(F_ => Path.GetFileName(F_).StartsWith(Prefix, StringComparison.Ordinal)).Select(File.ReadAllText).SingleOrDefault();

        // a copy of the receiver's folder as it is before a beam
        private void CopyReceiver()
        {
            Directory.CreateDirectory(Copy);
            foreach (string File_ in Directory.GetFiles(Receiver))
            {
                File.Copy(File_, Path.Join(Copy, Path.GetFileName(File_)));
                if (!OperatingSystem.IsWindows())
                {
                    File.SetUnixFileMode(Path.Join(Copy, Path.GetFileName(File_)), File.GetUnixFileMode(File_));
                }
            }
        }

        // what the transfer core's own import of the same choices makes of that copy (the oracle)
        private void ImportIntoCopy(TransferExportSelection Selection)
        {
            string Key = System.Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
            bool Encrypted = Selection.Secrets.Any();
            TransferExportPackage Made = TransferExportFlow.Package(Sender, Selection, Encrypted ? Key : null);
            TransferPackage Package = TransferTestBase.Read(Made.Bytes!, Encrypted ? Key : null).Package!;
            TransferPreview Preview = TransferImport.Preview(Copy, Package);
            Assert.That(TransferApply.Apply(Preview, Preview.Revision, TransferApplyTestBase.Idle).Applied, Is.True);
        }

        private static void AssertNoCanary(params MenuTerminal[] Terminals)
        {
            foreach (MenuTerminal Terminal in Terminals)
            {
                foreach (string Canary in TransferApplyTestBase.AllCanaries)
                {
                    Assert.That(Terminal.AllText.Contains(Canary, StringComparison.Ordinal), Is.False, "a line holds a secret (" + Canary.Substring(0, 10) + "…)");
                }
            }
        }

        private static int Free() => BeamNet.FreePortOfBoth();

        // ---- console to console ----

        // the receiver's console listens; once it showed its code an action of its script starts the sender's console, which
        // types it; the receiver then previews what arrived and applies it after its own y
        private (MenuTerminal Receiving, Func<MenuTerminal> Sending, Func<Task<int>> SenderRun) ConsoleToConsole(int Port, object[] SenderChoices, object[] ReceiverImport, Func<string, string>? Typed = null)
        {
            MenuTerminal Receiving = null!;
            MenuTerminal? Sending = null;
            Task<int>? SenderRun = null;
            Receiving = new MenuTerminal(Script(IntoReceive, new object[]
            {
                P(BF.ThisComputerOnly), L(Port), Yes,
                Do(() =>
                {
                    string Code = (Typed ?? (C => C))(CodeOf(Receiving));
                    // where the receiving Campertron is (D189): This computer, a separate console receiving with This computer only
                    Sending = new MenuTerminal(Script(IntoSend, SenderChoices, new object[] { P(BF.DestinationThisComputer), L(Port), L(Code), Yes }, OutToExit));
                    SenderRun = Console_(Sending, Sender);
                })
            }, ReceiverImport, OutToExit));
            return (Receiving, () => Sending!, () => SenderRun!);
        }

        [Test]
        public async Task ConsoleToConsole_ThePlainDefault_IsPreviewed_AndAppliedOnlyAfterTheReceiversYes_AsTheCoresOwnImportWould()
        {
            CopyReceiver();
            int Port = Free();
            Dictionary<string, string> SenderBefore = Snapshot(Sender);
            (MenuTerminal Receiving, Func<MenuTerminal> Sending, Func<Task<int>> SenderRun) = ConsoleToConsole(Port,
                new object[] { P(W.ContinueSend) },
                new object[] { P(W.ShowPreview), P(W.ApplyChoice), Yes });

            Assert.That(await Console_(Receiving, Receiver).WaitAsync(BeamTesting.Guard), Is.Zero);
            Assert.That(await SenderRun().WaitAsync(BeamTesting.Guard), Is.Zero);
            MenuTerminal Sent = Sending();

            // the receiver: the same import as a package file's, applied after its own y
            ImportIntoCopy(new TransferExportChoices(TransferExport.Offer(Sender)).Selection());
            Assert.That(Saved(Receiver), Is.EqualTo(Saved(Copy)));
            Assert.That(File.ReadAllText(Path.Join(Receiver, "Trip.yaml")), Is.EqualTo(TransferApplyTestBase.PackageSearch));
            Assert.That(File.Exists(Path.Join(Receiver, "Here.yaml")), Is.True, "a search the package does not hold is never deleted");
            Assert.That(File.ReadAllText(Path.Join(Receiver, "General.yaml")), Does.Contain("lastRidbDataRefresh: 2026-10-01T08:00:00.0000000Z").And.Contain("# the sender's settings"), "a receiver-kept value in the sender's file");
            Assert.That(Receiving.Texts, Does.Contain(BF.CameByBeam).And.Contain("Info: " + TransferImportWording.Applied));
            Assert.That(Receiving.MenusOf(BF.ScopeQuestion).First(), Is.EqualTo(new[] { BF.ThisComputerOnly, BF.LocalNetwork, W.BackToExportAndImport }));
            Assert.That(Receiving.Texts, Does.Contain(BF.CodeLabel + ":").And.Contain(BF.ReceiverOn).And.Contain(W.StopReceiverHow).And.Contain(BF.Port(Port)));
            Assert.That(Receiving.Texts.Count(T => ShownCode.IsMatch(T)), Is.EqualTo(1), "the code is shown once, on a line of its own");
            Assert.That(Receiving.Clears, Is.GreaterThan(1), "what arrived is shown on a new screen, without the code");
            int ClearAfterCode = Receiving.Written.FindIndex(Receiving.Written.FindIndex(W_ => ShownCode.IsMatch(W_.Text)), W_ => W_.Kind == "clear");
            Assert.That(ClearAfterCode, Is.LessThan(Receiving.Written.FindIndex(W_ => W_.Text == BF.CameByBeam)), "the screen is cleared before the import");

            // the sender: its choices, its summary, the code typed without echo, and a receipt that claims delivery only
            Assert.That(Sent.SecretReads, Is.EqualTo(1));
            Assert.That(Sent.Texts, Does.Contain(BF.SendSummary("127.0.0.1", Port, 4)).And.Contain(BF.SendNoSecret).And.Contain(BF.DeliveryOnly)
                .And.Contain("Info: The receiver has the settings. They are applied only if the person at the receiver confirms them there."));
            // where the receiving Campertron is (D189): the shared question, This computer first; no address asked for it; the
            // summary names the destination and the roles
            Assert.That(Sent.MenusOf(BF.DestinationQuestion).Single(), Is.EqualTo(new[] { BF.DestinationThisComputer, BF.DestinationAnotherComputer, W.BackToWhatToSend }));
            Assert.That(Sent.Texts, Does.Contain(BF.DestinationThisComputer + ": " + BF.DestinationThisComputerHelp).And.Contain(BF.DestinationAnotherComputer + ": " + BF.DestinationAnotherComputerHelp)
                .And.Contain(BF.ThisComputerInstruction).And.Contain("Destination: This computer. The receiving Campertron's address 127.0.0.1, port " + Port + ".").And.Contain(BF.SendRoles));
            Assert.That(Sent.AllText, Does.Not.Contain(BF.ShownAddressField).And.Not.Contain(BF.AnotherComputerInstruction), "This computer asks for no address");
            Assert.That(Sent.Texts.Any(T => T.Contains(TransferImportWording.Applied) || T.Contains("What the import would change") || T.Contains("Restart")), Is.False, "the sender learns nothing of the receiver's import");
            // "applied" only in the fixed sentences that say a delivery applies nothing
            Assert.That(Sent.Texts.Where(T => T.Replace("Pushover's application token", string.Empty).Contains("appl", StringComparison.OrdinalIgnoreCase)), Is.EqualTo(new[]
            {
                BF.DeliveryOnly, "Info: The receiver has the settings. They are applied only if the person at the receiver confirms them there.", BF.DeliveryOnly
            }));
            Assert.That(Sent.AllText.Contains(Receiver) || Sent.AllText.Contains(CodeOf(Receiving)), Is.False, "no receiver path and no code at the sender");
            Assert.That(Snapshot(Sender), Is.EqualTo(SenderBefore), "a send writes nothing");
            AssertNoCanary(Receiving, Sent);
        }

        // v0.5.0's PR 3 (V050-D6, V050-D7, D173): Beam carries a search file as its text. A file without consecutiveDays
        // (the other tests' Trip.yaml has none either), with one below 1, and with dates in older spellings arrives byte
        // for byte: nothing normalizes it at the sender, on the way or at the receiver's import, the sender's file is as it
        // was, and what arrived is the same search of single nights there
        [TestCase("", 0)]
        [TestCase("consecutiveDays: 0\n", 0)]
        [TestCase("consecutiveDays: -2\n", -2)]
        [TestCase("consecutiveDays: 1\n", 1)]
        public async Task ConsoleToConsole_ASearchFile_IsCarriedAsItsText_WithTheNightsAndTheDatesItHas(string Nights, int Read)
        {
            string Text = "# a trip\ndisplayName: Trip\nautoRun: true\ncampgroundID: '232447'\ntotalHumans: 2\nsearchBy: SpecificDates\nsearchValue: 0\nsearchValueDates:\n" +
                "- 2027-06-05\n- '2027-6-7'\n- 6/11/2027\n- 2027-02-30\n" + Nights;
            File.WriteAllText(Path.Join(Sender, "Trip.yaml"), Text);
            int Port = Free();
            (MenuTerminal Receiving, Func<MenuTerminal> Sending, Func<Task<int>> SenderRun) = ConsoleToConsole(Port,
                new object[] { P(W.ContinueSend) },
                new object[] { P(W.ShowPreview), P(W.ApplyChoice), Yes });

            Assert.That(await Console_(Receiving, Receiver).WaitAsync(BeamTesting.Guard), Is.Zero);
            Assert.That(await SenderRun().WaitAsync(BeamTesting.Guard), Is.Zero);

            Assert.That(Receiving.Texts, Does.Contain("Info: " + TransferImportWording.Applied));
            Assert.That(File.ReadAllText(Path.Join(Receiver, "Trip.yaml")), Is.EqualTo(Text), "what arrived is the sender's text");
            Assert.That(File.ReadAllText(Path.Join(Sender, "Trip.yaml")), Is.EqualTo(Text), "a send rewrites no search file");
            CampertronConfig Arrived = Yaml.LoadSettingsText<CampertronConfig>(File.ReadAllText(Path.Join(Receiver, "Trip.yaml")))!;
            Assert.That((Arrived.ConsecutiveDays, Arrived.EffectiveConsecutiveDays), Is.EqualTo((Read, 1)));
            Assert.That(Arrived.SearchValueDates, Is.EqualTo(new[] { "2027-06-05", "2027-6-7", "6/11/2027", "2027-02-30" }), "the dates as written");
            AssertNoCanary(Receiving, Sending());
        }

        [Test]
        public async Task ConsoleToConsole_APartialSelection_WithOneSecret_IsEncryptedForTheTransfer_AndTheSecretGoesIntoAProtectedFile()
        {
            CopyReceiver();
            int Port = Free();
            (MenuTerminal Receiving, Func<MenuTerminal> Sending, Func<Task<int>> SenderRun) = ConsoleToConsole(Port,
                new object[] { P("Ntfy.yaml: included"), P(SmtpChoice), P(W.ContinueSend) },
                new object[] { P(W.ShowPreview), P(W.ApplyChoice), Yes });

            Assert.That(await Console_(Receiving, Receiver).WaitAsync(BeamTesting.Guard), Is.Zero);
            Assert.That(await SenderRun().WaitAsync(BeamTesting.Guard), Is.Zero);
            MenuTerminal Sent = Sending();

            Assert.That(Sent.Texts, Does.Contain(BF.SendSecrets(new[] { "the SMTP password" })).And.Contain(BF.SendSummary("127.0.0.1", Port, 3)));
            Assert.That(Sent.Texts, Does.Not.Contain(BF.SendNoSecret));
            Assert.That(Sent.Prompts.Count(P_ => P_.StartsWith(W.PassphraseQuestion, StringComparison.Ordinal)), Is.Zero, "no passphrase is typed for a beam");
            Assert.That(Receiving.Prompts.Count(P_ => P_.StartsWith(W.PassphraseImportQuestion, StringComparison.Ordinal)), Is.Zero);
            //TD-96: encrypted for this one transfer, never with a passphrase nobody typed
            Assert.That(Receiving.Texts.Any(T => T.StartsWith("This settings package was made by Campertron ", StringComparison.Ordinal) && T.EndsWith(" It was encrypted for this one transfer.", StringComparison.Ordinal)), Is.True);
            Assert.That(Receiving.Texts.Any(T => T.EndsWith(" It was encrypted with a passphrase.", StringComparison.Ordinal)), Is.False);
            // the receiver's Ntfy.yaml and its topic stay; the SMTP password is in a new owner-only file
            Assert.That(File.ReadAllText(Path.Join(Receiver, "Ntfy.yaml")), Is.EqualTo(TransferApplyTestBase.ReceiverNtfy));
            Assert.That(SecretFileText(Receiver, "Email.password."), Is.EqualTo(TransferTestBase.SmtpCanary));
            if (!OperatingSystem.IsWindows())
            {
                string Secret = Directory.GetFiles(Receiver).Single(F_ => Path.GetFileName(F_).StartsWith("Email.password.", StringComparison.Ordinal));
                Assert.That(File.GetUnixFileMode(Secret), Is.EqualTo(UnixFileMode.UserRead | UnixFileMode.UserWrite));
            }
            var Choices = new TransferExportChoices(TransferExport.Offer(Sender));
            Choices.Choose(TransferEntryKind.Ntfy, false);
            Choices.Choose(TransferSecretKind.SmtpPassword, true);
            ImportIntoCopy(Choices.Selection());
            Assert.That(Saved(Receiver), Is.EqualTo(Saved(Copy)));
            AssertNoCanary(Receiving, Sent);
        }

        [Test]
        public async Task ConsoleToConsole_TheReceiverDeclines_NothingIsWritten_AndTheSenderWasToldDeliveryOnly()
        {
            int Port = Free();
            Dictionary<string, string> Before = Snapshot(Receiver);
            (MenuTerminal Receiving, Func<MenuTerminal> Sending, Func<Task<int>> SenderRun) = ConsoleToConsole(Port,
                new object[] { P(W.ContinueSend) },
                new object[] { P(W.ShowPreview), P(W.ApplyChoice), No, P(W.BackToExportAndImport) });

            Assert.That(await Console_(Receiving, Receiver).WaitAsync(BeamTesting.Guard), Is.Zero);
            Assert.That(await SenderRun().WaitAsync(BeamTesting.Guard), Is.Zero);
            Assert.That(Snapshot(Receiver), Is.EqualTo(Before), "no local yes, nothing written");
            Assert.That(Receiving.Texts, Does.Contain("Info: " + F.NothingImported));
            Assert.That(Sending().Texts, Does.Contain("Info: The receiver has the settings. They are applied only if the person at the receiver confirms them there."));
        }

        [Test]
        public async Task ConsoleToConsole_AWrongCode_IsNotAccepted_TheSenderSaysSo_AndTheReceiverSaysTheAttemptsLeft()
        {
            int Port = Free();
            MenuTerminal? Receiving_ = null;
            (MenuTerminal Receiving, Func<MenuTerminal> Sending, Func<Task<int>> SenderRun) = ConsoleToConsole(Port,
                new object[] { P(W.ContinueSend) },
                // stopped by Esc once the failed attempt was said (looked at on the receiver's own thread)
                new object[] { new Press(TerminalInputKind.Escape, () => Receiving_!.Texts.Contains(BF.AttemptFailed(4))) },
                Other);
            Receiving_ = Receiving;
            Assert.That(await Console_(Receiving, Receiver).WaitAsync(BeamTesting.Guard), Is.Zero);
            Assert.That(await SenderRun().WaitAsync(BeamTesting.Guard), Is.Zero);
            MenuTerminal Sent = Sending();
            Assert.That(Sent.Texts, Does.Contain("Error: The pairing code was not accepted. Check the code the receiver shows, then send again."));
            Assert.That(Sent.Texts, Does.Not.Contain(BF.DeliveryOnly + "x"));
            Assert.That(Receiving.Texts, Does.Contain(BF.AttemptFailed(4)).And.Contain("Info: Stopped. Nothing was changed."));
        }

        // PT3's F-03: a sender of another version is refused (protocol 1's refusal 1) and the console's receiver says so once, in the
        // shared sentence, and keeps listening with its code; a probe that leaves says nothing; a wrong code after it is said too
        [Test]
        public async Task TheConsolesReceiver_SaysASenderOfAnotherVersionTried_Once_AndKeepsListening()
        {
            int Port = Free();
            MenuTerminal Receiving = null!;
            Receiving = new MenuTerminal(Script(IntoReceive, new object[]
            {
                P(BF.ThisComputerOnly), L(Port), Yes,
                Do(() =>
                {
                    Assert.That(BeamRawAttempts.Run(Port, BeamRawAttempts.Kind.ConnectAndLeave).GetAwaiter().GetResult(), Is.Null);
                    //the probe's session may still be ending: until it has, another connection is refused busy (2), bounded
                    byte? Refusal = 2;
                    for (var Waited = System.Diagnostics.Stopwatch.StartNew(); Refusal == 2 && Waited.Elapsed < BeamTesting.Guard; Thread.Sleep(10))
                    {
                        Refusal = BeamRawAttempts.Run(Port, BeamRawAttempts.Kind.OtherVersion).GetAwaiter().GetResult();
                    }
                    Assert.That(Refusal, Is.EqualTo((byte)1));
                }),
                new Press(TerminalInputKind.Escape, () => Receiving.Texts.Contains(BF.OtherVersionTried))
            }, OutToExit));
            Assert.That(await Console_(Receiving, Receiver).WaitAsync(BeamTesting.Guard), Is.Zero);
            Assert.That(Receiving.Texts.Count(T => T == BF.OtherVersionTried), Is.EqualTo(1), "said once");
            Assert.That(Receiving.Texts, Does.Not.Contain(BF.AttemptFailed(4)), "not a failed proof");
            Assert.That(Receiving.Texts, Does.Contain("Info: Stopped. Nothing was changed."));
            Assert.That(Receiving.AllText, Does.Not.Contain("version 2").And.Not.Contain("protocol"), "no version or protocol detail");
        }

        // ---- the console with the shared flow ----

        [Test]
        public async Task TheConsolesSend_ToTheSharedReceiver_IsTheExportsPackage_AndTheConsoleClaimsDeliveryOnly()
        {
            using var Rx = new BeamApplication();
            int Port = Free();
            (BeamReceiveFlow? R, _) = BeamReceiveFlow.Start(Rx, false, null, Port);
            using (R)
            {
                string Code = new string(R!.CopyCode()!);
                var Sending = new MenuTerminal(Script(IntoSend, new object[] { P(TopicChoice), P(W.ContinueSend), P(BF.DestinationAnotherComputer), L("::1"), L(Port), L(Code.ToLowerInvariant()), Yes }, OutToExit));
                Assert.That(await Console_(Sending, Sender).WaitAsync(BeamTesting.Guard), Is.Zero);
                await R.Completion.WaitAsync(BeamTesting.Guard);
                TransferPackage Package = R.TakePackage()!.Use()!;
                Assert.That(Package.Encrypted, Is.True);
                Assert.That(Package.Entries.Where(E => E.IsSecret).Select(E => E.Text), Is.EqualTo(new[] { TransferTestBase.TopicCanary }));
                Assert.That(Sending.Texts, Does.Contain(BF.SendSecrets(new[] { "ntfy's topic" })).And.Contain(BF.DeliveryOnly));
                Assert.That(Sending.Texts, Does.Contain(W.StopSendHow));
                List<int> Steps = Sending.Texts.Where(SendStepLines.Contains).Select(T => SendStepLines.IndexOf(T)).ToList();
                // none when the delivery was over before the console first looked; that it says them is the stop-window cases' (a
                // receiver that never answers keeps the send at its first step)
                Assert.That(Steps, Is.Ordered.And.Unique, "the steps it said, in their order: " + string.Join(", ", Steps));
                AssertNoCanary(Sending);
            }
        }

        [Test]
        public async Task TheSharedSender_ToTheConsolesReceiver_AStalePreviewIsRefused_AndTheNextApplyIsOfAPreviewBuiltAgain()
        {
            int Port = Free();
            using var Tx = new BeamApplication();
            MenuTerminal Receiving = null!;
            Task<BeamSendOutcome>? Sent = null;
            Receiving = new MenuTerminal(Script(IntoReceive, new object[]
            {
                P(BF.ThisComputerOnly), L(Port), Yes,
                Do(() => Sent = BeamSendFlow.Start(Tx, Sender, new TransferExportChoices(TransferExport.Offer(Sender)).Selection(), "127.0.0.1", Port, CodeOf(Receiving)).Flow!.Completion),
                P(W.ShowPreview), Do(() => File.AppendAllText(Path.Join(Receiver, "General.yaml"), "# changed meanwhile\n")), P(W.ApplyChoice), Yes,
                P(W.ShowPreview), P(W.ApplyChoice), Yes
            }, OutToExit));

            Assert.That(await Console_(Receiving, Receiver).WaitAsync(BeamTesting.Guard), Is.Zero);
            Assert.That((await Sent!.WaitAsync(BeamTesting.Guard)).Delivered, Is.True);
            Assert.That(Receiving.Texts, Does.Contain("Error: " + TransferImportWording.Apply(TransferImportProblem.Stale).Message).And.Contain("Info: " + TransferImportWording.Applied));
            Assert.That(File.ReadAllText(Path.Join(Receiver, "Trip.yaml")), Is.EqualTo(TransferApplyTestBase.PackageSearch));
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task AtTheReceiver_ARollback_AndAManualRecovery_AreSaidInTheCoresWords_AndNeverReachTheSender(bool RollbackFails)
        {
            int Port = Free();
            using var Tx = new BeamApplication();
            TransferApply.Step = (Name, Path_) =>
            {
                if (Name == "verify" || (RollbackFails && Name == "rollback:General.yaml"))
                {
                    throw new IOException("injected " + Path_);
                }
            };
            MenuTerminal Receiving = null!;
            Task<BeamSendOutcome>? Sent = null;
            Receiving = new MenuTerminal(Script(IntoReceive, new object[]
            {
                P(BF.ThisComputerOnly), L(Port), Yes,
                Do(() => Sent = BeamSendFlow.Start(Tx, Sender, new TransferExportChoices(TransferExport.Offer(Sender)).Selection(), "127.0.0.1", Port, CodeOf(Receiving)).Flow!.Completion),
                P(W.ShowPreview), P(W.ApplyChoice), Yes
            }, OutToExit));

            Assert.That(await Console_(Receiving, Receiver).WaitAsync(BeamTesting.Guard), Is.Zero);
            BeamSendOutcome Outcome = await Sent!.WaitAsync(BeamTesting.Guard);
            Assert.That(Outcome.Words, Is.EqualTo(new[] { "The receiver has the settings. They are applied only if the person at the receiver confirms them there." }), "the sender learns no apply, rollback or recovery");
            if (RollbackFails)
            {
                int Heading = Receiving.Written.FindIndex(Line => Line.Kind == "heading" && Line.Text == F.ManualRecovery);
                Assert.That(Heading, Is.GreaterThan(0));
                Assert.That(Receiving.Written[Heading + 1].Text, Does.StartWith("Error: The import failed, and not everything could be put back.").And.Contain("Not restored: General.yaml"));
            }
            else
            {
                Assert.That(Receiving.Texts, Does.Contain("Error: " + TransferImportWording.Apply(TransferImportProblem.FailedNothingChanged).Message));
                Assert.That(File.Exists(Path.Join(Receiver, "Trip.yaml")), Is.False, "rolled back");
            }
            Assert.That(Receiving.AllText.Contains("injected") || Receiving.AllText.Contains(Receiver), Is.False, "no system message and no path");
        }

        // the apply of what arrived takes the transfer core's lock and this console's facts, as an Import's does
        [TestCase("lock")]
        [TestCase("unsaved")]
        public async Task TheApplyOfWhatArrived_IsRefused_WhileTheLockIsHeldOrAnEditorIsUnsaved_AndWritesNothing(string Why)
        {
            int Port = Free();
            using var Tx = new BeamApplication();
            if (Why == "unsaved")
            {
                InteractiveTransfer.Seams = Seams(() => true);
            }
            Dictionary<string, string> Before = Snapshot(Receiver);
            FileStream? Held = null;
            Dictionary<string, string>? During = null;
            MenuTerminal Receiving = null!;
            Task<BeamSendOutcome>? Sent = null;
            Receiving = new MenuTerminal(Script(IntoReceive, new object[]
            {
                P(BF.ThisComputerOnly), L(Port), Yes, Do(SendFromTheSharedFlow(Tx, () => Receiving, Port, T => Sent = T)),
                P(W.ShowPreview), P(W.ApplyChoice), Do(() => { if (Why == "lock") { Held = TransferApplyLock.TryAcquire(Receiver, out _); } }), Yes,
                Do(() => { Held?.Dispose(); During = Snapshot(Receiver); }), P(W.BackToExportAndImport)
            }, OutToExit));

            Assert.That(await Console_(Receiving, Receiver).WaitAsync(BeamTesting.Guard), Is.Zero);
            Assert.That((await Sent!.WaitAsync(BeamTesting.Guard)).Delivered, Is.True);
            TransferImportProblem Problem = Why == "lock" ? TransferImportProblem.LockHeld : TransferImportProblem.UnsavedChanges;
            Assert.That(Receiving.Texts, Does.Contain("Error: " + TransferImportWording.Apply(Problem).Message));
            Assert.That(During!.ContainsKey("Trip.yaml"), Is.False, "nothing written while refused");
            Assert.That(Snapshot(Receiver).Keys.Where(K => !K.StartsWith("Campertron.transfer", StringComparison.Ordinal)), Is.EquivalentTo(Before.Keys));
            Assert.That(File.Exists(Path.Join(Receiver, "Trip.yaml")), Is.False);
        }

        [Test]
        public async Task SettingsThatArrived_AndWereNotUsedFor15Minutes_AreDiscarded_AndNothingIsApplied()
        {
            Clock = new ManualTime();
            InteractiveTransfer.Seams = Seams();
            int Port = Free();
            using var Tx = new BeamApplication();
            Dictionary<string, string> Before = Snapshot(Receiver);
            MenuTerminal Receiving = null!;
            Task<BeamSendOutcome>? Sent = null;
            Receiving = new MenuTerminal(Script(IntoReceive, new object[]
            {
                P(BF.ThisComputerOnly), L(Port), Yes,
                Do(() => Sent = BeamSendFlow.Start(Tx, Sender, new TransferExportChoices(TransferExport.Offer(Sender)).Selection(), "127.0.0.1", Port, CodeOf(Receiving)).Flow!.Completion),
                P(W.ShowPreview), P(W.ApplyChoice), Do(() => Clock.Advance(BeamReceivedPackage.UnusedLimit)), Yes
            }, OutToExit));

            Assert.That(await Console_(Receiving, Receiver).WaitAsync(BeamTesting.Guard), Is.Zero);
            Assert.That((await Sent!.WaitAsync(BeamTesting.Guard)).Delivered, Is.True);
            Assert.That(Receiving.Texts, Does.Contain("Warning: " + BF.PackageExpired));
            Assert.That(Snapshot(Receiver), Is.EqualTo(Before));
        }

        // the shared flow's sender, started on the receiver's own thread once the console showed its code
        private Action SendFromTheSharedFlow(BeamApplication Tx, Func<MenuTerminal> Receiving, int Port, Action<Task<BeamSendOutcome>> Sent, TransferExportSelection? Selection = null) => () =>
            Sent(BeamSendFlow.Start(Tx, Sender, Selection ?? new TransferExportChoices(TransferExport.Offer(Sender)).Selection(), "127.0.0.1", Port, CodeOf(Receiving())).Flow!.Completion);

        // the topic: sent only when chosen (then the receiver's is replaced, in an owner-only file); else the receiver's own is kept
        // (protected) even though the package's Ntfy.yaml replaces the receiver's. outputTo: a change the receiver's monitoring would
        // refuse is not applied, and the rest is
        [TestCase(true)]
        [TestCase(false)]
        public async Task TheTopicAndOutputTo_ThroughBeam_AreTheTransferCoresRules_AsAnImportsWould(bool TopicChosen)
        {
            File.WriteAllText(Path.Join(Sender, "General.yaml"), "# the sender's settings\noutputTo: Email\nrefreshRidbDataDayInterval: 30\nautoRefresh: false\n");
            File.WriteAllText(Path.Join(Sender, "Email.yaml"), "smtpServer: mail.example.com\nsmtpPort: 587\n");
            CopyReceiver();
            int Port = Free();
            using var Tx = new BeamApplication();
            var Choices = new TransferExportChoices(TransferExport.Offer(Sender));
            if (TopicChosen)
            {
                Assert.That(Choices.Choose(TransferSecretKind.NtfyTopic, true), Is.Null);
            }
            MenuTerminal Receiving = null!;
            Task<BeamSendOutcome>? Sent = null;
            Receiving = new MenuTerminal(Script(IntoReceive, new object[]
            {
                P(BF.ThisComputerOnly), L(Port), Yes, Do(SendFromTheSharedFlow(Tx, () => Receiving, Port, T => Sent = T, Choices.Selection())),
                P(W.ShowPreview), P(W.ApplyChoice), Yes
            }, OutToExit));

            Assert.That(await Console_(Receiving, Receiver).WaitAsync(BeamTesting.Guard), Is.Zero);
            Assert.That((await Sent!.WaitAsync(BeamTesting.Guard)).Delivered, Is.True);
            ImportIntoCopy(Choices.Selection());
            Assert.That(Saved(Receiver), Is.EqualTo(Saved(Copy)), "the same as the core's own import");
            Assert.That(Receiving.Texts.Any(T => T.Contains("Output's change to Email can't be applied", StringComparison.Ordinal)), Is.True);
            Assert.That(File.ReadAllText(Path.Join(Receiver, "General.yaml")), Does.Contain("outputTo: Console"), "Output stays the receiver's");
            string Ntfy = File.ReadAllText(Path.Join(Receiver, "Ntfy.yaml"));
            Assert.That(Ntfy.Contains(TopicChosen ? TransferTestBase.TopicCanary : TransferApplyTestBase.ReceiverTopicCanary, StringComparison.Ordinal), Is.True);
            Assert.That(Ntfy.Contains(TopicChosen ? TransferApplyTestBase.ReceiverTopicCanary : TransferTestBase.TopicCanary, StringComparison.Ordinal), Is.False);
            if (!OperatingSystem.IsWindows())
            {
                Assert.That(File.GetUnixFileMode(Path.Join(Receiver, "Ntfy.yaml")), Is.EqualTo(UnixFileMode.UserRead | UnixFileMode.UserWrite), "the topic's file owner-only");
            }
            AssertNoCanary(Receiving);
        }

        [Test]
        public async Task AnEmptyReceiver_GetsEveryFileThatArrived_AsTheCoresOwnImportWould()
        {
            foreach (string File_ in Directory.GetFiles(Receiver))
            {
                File.Delete(File_);
            }
            CopyReceiver();
            int Port = Free();
            using var Tx = new BeamApplication();
            MenuTerminal Receiving = null!;
            Task<BeamSendOutcome>? Sent = null;
            Receiving = new MenuTerminal(Script(IntoReceive, new object[]
            {
                P(BF.ThisComputerOnly), L(Port), Yes, Do(SendFromTheSharedFlow(Tx, () => Receiving, Port, T => Sent = T)),
                P(W.ShowPreview), P(W.ApplyChoice), Yes
            }, OutToExit));

            Assert.That(await Console_(Receiving, Receiver).WaitAsync(BeamTesting.Guard), Is.Zero);
            Assert.That((await Sent!.WaitAsync(BeamTesting.Guard)).Delivered, Is.True);
            ImportIntoCopy(new TransferExportChoices(TransferExport.Offer(Sender)).Selection());
            Assert.That(Saved(Receiver).Keys, Is.EquivalentTo(new[] { "General.yaml", "Email.yaml", "Ntfy.yaml", "Trip.yaml" }));
            Assert.That(Saved(Receiver), Is.EqualTo(Saved(Copy)));
        }

        // a request to stop during the apply: the apply can't be cancelled once it began; it ends applied, then the console ends
        [Test]
        public async Task ARequestToStop_DuringTheApplyOfWhatArrived_WaitsForTheApply_ThenEndsTheConsoleInOrder()
        {
            int Port = Free();
            using var Tx = new BeamApplication();
            MenuTerminal Receiving = null!;
            Task<BeamSendOutcome>? Sent = null;
            InteractiveTransferSeams Usual = Seams();
            InteractiveTransfer.Seams = new InteractiveTransferSeams
            {
                PollInterval = Usual.PollInterval,
                WhenAskedToStop = Usual.WhenAskedToStop,
                NewBeam = Usual.NewBeam,
                Begin = Name =>
                {
                    if (Name == "apply")
                    {
                        // held until the operation looked at the keys three more times (the listening screen's polls came before),
                        // so its loop has seen the request while the apply runs
                        int Before = Volatile.Read(ref Receiving.Polls);
                        AskToStop!();
                        Assert.That(SpinWait.SpinUntil(() => Volatile.Read(ref Receiving.Polls) >= Before + 3, TimeSpan.FromSeconds(30)), Is.True);
                    }
                }
            };
            Receiving = new MenuTerminal(Script(IntoReceive, new object[]
            {
                P(BF.ThisComputerOnly), L(Port), Yes, Do(SendFromTheSharedFlow(Tx, () => Receiving, Port, T => Sent = T)),
                P(W.ShowPreview), P(W.ApplyChoice), Yes
            }));

            Assert.That(await Console_(Receiving, Receiver).WaitAsync(BeamTesting.Guard), Is.Zero);
            Assert.That((await Sent!.WaitAsync(BeamTesting.Guard)).Delivered, Is.True);
            Assert.That(Receiving.Texts, Does.Contain(W.AskedToStopDuring).And.Contain("Info: " + TransferImportWording.Applied));
            Assert.That(Receiving.Texts.Last(), Is.EqualTo(InteractiveWording.AskedToStop));
            Assert.That(File.ReadAllText(Path.Join(Receiver, "Trip.yaml")), Is.EqualTo(TransferApplyTestBase.PackageSearch), "the apply ended whole");
        }

        // ---- every way out of a listening receiver: nothing left ----

        [TestCase("Esc")]
        [TestCase("CtrlC")]
        [TestCase("EndOfInput")]
        [TestCase("Signal")]
        public async Task AListeningReceiver_IsStoppedByEscCtrlCTheInputsEndOrASignal_ItsPortFreed_AndNothingIsLeft(string How)
        {
            int Port = Free();
            Dictionary<string, string> Before = Snapshot(Receiver);
            object Stop = How switch
            {
                "Esc" => new Press(TerminalInputKind.Escape),
                "CtrlC" => new Press(TerminalInputKind.Interrupt),
                "EndOfInput" => new Press(TerminalInputKind.EndOfInput),
                _ => Do(() => AskToStop!())
            };
            var Receiving = new MenuTerminal(Script(IntoReceive, new object[] { P(BF.ThisComputerOnly), L(Port), Yes, Stop }, How is "Esc" or "CtrlC" ? OutToExit : Array.Empty<object>()));

            Assert.That(await Console_(Receiving, Receiver).WaitAsync(BeamTesting.Guard), Is.Zero);
            Assert.That(Receiving.Texts, Does.Contain(How switch
            {
                "Esc" or "CtrlC" => BF.StoppingReceiver,
                "EndOfInput" => W.ReceiverInputEnded,
                _ => W.ReceiverAskedToStop
            }));
            Assert.That(Receiving.Texts, Does.Contain("Info: Stopped. Nothing was changed."));
            if (How is "EndOfInput" or "Signal")
            {
                // the console ends as it does at the input's end and at a signal
                Assert.That(Receiving.Texts.Last(), Is.EqualTo(How == "EndOfInput" ? InteractiveWording.InputEnded : InteractiveWording.AskedToStop));
            }
            Assert.That(BeamNet.CanBind(new IPEndPoint(IPAddress.Loopback, Port)) && BeamNet.CanBind(new IPEndPoint(IPAddress.IPv6Loopback, Port)), Is.True, "no listener is left");
            Assert.That(Apps.Single().Busy, Is.False);
            Assert.That(Snapshot(Receiver), Is.EqualTo(Before));
        }

        [Test]
        public async Task TenMinutesWithoutASender_EndTheConsolesReceiver_InItsWords_WarnedInTheLastMinute()
        {
            Clock = new ManualTime();
            InteractiveTransfer.Seams = Seams();
            ManualTime Time = Clock;
            int Port = Free();
            MenuTerminal? Receiving_ = null;
            // nine and a half minutes; once the last minute's warning was said, the last minute (a key nobody acts on carries it)
            var Receiving = new MenuTerminal(Script(IntoReceive, new object[]
            {
                P(BF.ThisComputerOnly), L(Port), Yes, Do(() => Time.Advance(TimeSpan.FromMinutes(9) + TimeSpan.FromSeconds(30))),
                new Press(TerminalInputKind.Unavailable, () =>
                {
                    if (!Receiving_!.Texts.Contains("Less than a minute is left before the receiver stops by itself."))
                    {
                        return false;
                    }
                    Time.Advance(TimeSpan.FromMinutes(1));
                    return true;
                })
            }, OutToExit));
            Receiving_ = Receiving;

            Assert.That(await Console_(Receiving, Receiver).WaitAsync(BeamTesting.Guard), Is.Zero);
            Assert.That(Receiving.Texts, Does.Contain(BF.TimeLeft(TimeSpan.FromMinutes(10))));
            Assert.That(Receiving.Texts, Does.Contain("Info: The receiver stopped by itself after 10 minutes without a sender. Start it again for a new pairing code. Nothing was changed."));
            Assert.That(BeamNet.CanBind(new IPEndPoint(IPAddress.Loopback, Port)), Is.True);
        }

        // ---- the choices' refusals ----

        [Test]
        public void APortInUse_IsSaid_AndTheChoicesComeAgain_NothingListens()
        {
            int Port = Free();
            using var Holder = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            Holder.Bind(new IPEndPoint(IPAddress.Loopback, Port));
            Holder.Listen();
            var Receiving = new MenuTerminal(Script(IntoReceive, new object[] { P(BF.ThisComputerOnly), L(Port), Yes, P(W.BackToExportAndImport) }, OutToExit));

            Assert.That(InteractiveConsole.Run(Session(Receiving, Receiver)), Is.Zero);
            Assert.That(Receiving.Texts, Does.Contain("Error: That port is already in use on this computer. Choose another port."));
            Assert.That(Receiving.MenusOf(BF.ScopeQuestion), Has.Count.EqualTo(2), "the choices again");
            Assert.That(Receiving.Texts.Any(T => ShownCode.IsMatch(T)), Is.False, "no code without a receiver");
        }

        [Test]
        public void LocalNetwork_OffersThisComputersAddresses_SaysWhenThereIsNone_AndNeverListensOnEvery()
        {
            int Port = Free();
            var Fake = new BeamReceiveAddress(IPAddress.Parse("192.0.2.10"), "test0");
            int Calls = 0;
            Addresses = () => Calls++ == 0 ? Array.Empty<BeamReceiveAddress>() : new[] { Fake };
            InteractiveTransfer.Seams = Seams();
            var Receiving = new MenuTerminal(Script(IntoReceive, new object[]
            {
                P(BF.LocalNetwork), P(BF.LocalNetwork), P(BF.AddressChoice("192.0.2.10", "test0")), L(Port), Yes, P(W.BackToExportAndImport)
            }, OutToExit));

            Assert.That(InteractiveConsole.Run(Session(Receiving, Receiver)), Is.Zero);
            Assert.That(Receiving.Texts, Does.Contain("Warning: " + BF.NoLocalAddress).And.Contain(BF.LocalNetworkNote));
            Assert.That(Receiving.MenusOf(BF.AddressQuestion).Single(), Is.EqualTo(new[] { "192.0.2.10 (test0)", W.BackToScope }));
            // an address that is not this computer's own: refused, nothing listens
            Assert.That(Receiving.Texts, Does.Contain("Error: That address can't be used for receiving. Choose one of this computer's own addresses."));
            Assert.That(Receiving.Texts.Any(T => ShownCode.IsMatch(T)), Is.False);
        }

        // "Local network" on a real address that is not loopback: only in an isolated network namespace whose only interfaces are
        // loopback and the one holding CAMPERTRON_BEAM_LAN_TEST's address, without a gateway (maintainer-procedures.md §Beam's network
        // tests in a namespace); ignored everywhere else, and refused before it binds anything where the namespace is not isolated
        [Test]
        [Platform(Include = "Linux")]
        public async Task LocalNetwork_InAnIsolatedNamespace_TheConsoleListsTheAddress_ListensThereOnly_AndReceives()
        {
            string? Named = Environment.GetEnvironmentVariable("CAMPERTRON_BEAM_LAN_TEST");
            if (string.IsNullOrEmpty(Named))
            {
                Assert.Ignore("runs only in an isolated network namespace (CAMPERTRON_BEAM_LAN_TEST)");
            }
            IPAddress Lan = IPAddress.Parse(Named!);
            System.Net.NetworkInformation.NetworkInterface[] Interfaces = System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces();
            System.Net.NetworkInformation.NetworkInterface[] Others = Interfaces.Where(I => I.NetworkInterfaceType != System.Net.NetworkInformation.NetworkInterfaceType.Loopback).ToArray();
            Assert.That(Others, Has.Length.EqualTo(1), "refused: the namespace has interfaces other than loopback and the test's");
            Assert.That(Others[0].GetIPProperties().UnicastAddresses.Select(U => U.Address), Does.Contain(Lan), "refused: the test's interface does not hold the address");
            Assert.That(Interfaces.SelectMany(I => I.GetIPProperties().GatewayAddresses), Is.Empty, "refused: the namespace has a gateway");

            int Port = BeamNet.FreePortOfBoth();
            using var Tx = new BeamApplication();
            MenuTerminal Receiving = null!;
            Task<BeamSendOutcome>? Sent = null;
            string Choice = BF.AddressChoice(Lan.ToString(), Others[0].Name);
            Receiving = new MenuTerminal(Script(IntoReceive, new object[]
            {
                P(BF.LocalNetwork), P(Choice), L(Port), Yes,
                Do(() =>
                {
                    // nothing listens on loopback on that port: the one chosen address only
                    Assert.That(BeamNet.CanBind(new IPEndPoint(IPAddress.Loopback, Port)), Is.True);
                    Sent = BeamSendFlow.Start(Tx, Sender, new TransferExportChoices(TransferExport.Offer(Sender)).Selection(), Lan.ToString(), Port, CodeOf(Receiving)).Flow!.Completion;
                }),
                P(W.ShowPreview), P(W.ApplyChoice), Yes
            }, OutToExit));

            Assert.That(await Console_(Receiving, Receiver).WaitAsync(BeamTesting.Guard), Is.Zero);
            Assert.That((await Sent!.WaitAsync(BeamTesting.Guard)).Delivered, Is.True);
            Assert.That(Receiving.MenusOf(BF.AddressQuestion).Single(), Does.Contain(Choice));
            Assert.That(Receiving.Texts, Does.Contain(BF.Where(true, new[] { Lan.ToString() })).And.Contain(BF.LocalNetworkNote));
            Assert.That(Receiving.Texts, Does.Contain("Info: " + TransferImportWording.Applied));
        }

        [Test]
        public void ASend_NeedsATerminalThatHidesTheCode_AndAskesNothingWithoutOne()
        {
            var Sending = new MenuTerminal(Script(IntoSend, OutToExit)) { Hides = false };
            Assert.That(InteractiveConsole.Run(Session(Sending, Sender)), Is.Zero);
            Assert.That(Sending.Texts, Does.Contain("Error: " + W.CodeNeedsTerminal));
            Assert.That(Sending.SecretReads, Is.Zero);
        }

        [Test]
        public void TheSendersFields_AreJudgedByTheSharedRules_InTheirWords_BeforeAnythingConnects()
        {
            var Sending = new MenuTerminal(Script(IntoSend, new object[]
            {
                P(W.ContinueSend), P(BF.DestinationAnotherComputer), L("receiver.local"), L("127.0.0.1"), L("80"), L(""), L("ABCD-EFGH-JKM0"), TerminalInput.Escape, P(W.BackToExportAndImport)
            }, OutToExit));

            Assert.That(InteractiveConsole.Run(Session(Sending, Sender)), Is.Zero);
            Assert.That(Sending.Texts, Does.Contain("That is not an address to send to. Type the IP address the receiver shows."));
            Assert.That(Sending.Texts, Does.Contain("That is not a port to send to. Type the port the receiver shows."));
            Assert.That(Sending.Texts, Does.Contain("Error: That is not a pairing code: a code has 12 letters and digits, as the receiver shows it."));
            Assert.That(Sending.AllText.Contains("ABCD-EFGH-JKM0"), Is.False, "the code typed is never written back");
            Assert.That(Sending.Texts, Does.Contain(BF.AnotherComputerInstruction));
            // since D189 the console's Beam is made to ask where the receiving Campertron is (whether This computer can be offered),
            // and nothing of it is started: no receiver, no send, nothing connected
            Assert.That(Apps, Has.Count.AtMost(1));
            Assert.That(Apps.All(A => !A.Busy), Is.True, "nothing started");
        }

        [Test]
        public void ASendDeclined_SendsNothing_AndAReceiverStartDeclined_ListensNowhere()
        {
            int Port = Free();
            var Sending = new MenuTerminal(Script(IntoSend, new object[] { P(W.ContinueSend), P(BF.DestinationAnotherComputer), L("127.0.0.1"), L(Port), L("ABCD-EFGH-JKMN"), No, P(W.BackToExportAndImport) }, OutToExit));
            Assert.That(InteractiveConsole.Run(Session(Sending, Sender)), Is.Zero);
            Assert.That(Sending.Texts, Does.Contain("Info: " + BF.NothingSent));
            var Receiving = new MenuTerminal(Script(IntoReceive, new object[] { P(BF.ThisComputerOnly), L(""), No, P(W.BackToExportAndImport) }, OutToExit));
            Assert.That(InteractiveConsole.Run(Session(Receiving, Receiver)), Is.Zero);
            Assert.That(Receiving.Texts, Does.Contain("Info: " + BF.NotStarted).And.Contain(BF.PortHelp));
            Assert.That(Apps.All(A => !A.Busy), Is.True);
        }
    }
}
