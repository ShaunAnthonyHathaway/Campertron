using System.Net;
using System.Net.Mail;
using System.Reflection;
using System.Text;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Interactive;
using CampertronLibrary.function.Interactive.Transfer;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Apply;
using CampertronLibrary.function.Transfer.Files;
using CampertronLibrary.function.Transfer.Flow;
using CampertronUnitTests.function.Base;
using CampertronUnitTests.function.Transfer;
using F = CampertronLibrary.function.Transfer.Flow.TransferFlowWording;
using W = CampertronLibrary.function.Interactive.Transfer.InteractiveTransferWording;

namespace CampertronUnitTests.function.Interactive
{
    // The interactive console's Export and Import (v0.4.0's phase 17, D136; business-rules §43): an adapter of the transfer core,
    // driven from the main menu by the terminal that answers a choice by its label (MenuTerminal) and judged by the package's
    // bytes (read back by the shared reader), the settings folders' files, and the words written; the core, called directly, is
    // the oracle of the preview. Two settings folders (a sender and a receiver) and a folder outside both, all temporary. The
    // package's and the receiver's secrets, the passphrase and an environment value are canaries searched for in every line
    // written (boolean checks); nothing may be sent (the email's send seam and ntfy's handler seam count every attempt), no
    // monitoring made, no search or refresh run, and nothing reaches the network.
    [NonParallelizable]
    public partial class InteractiveTransferTests
    {
        private const string SmtpCanary = TransferTestBase.SmtpCanary;
        private const string TokenCanary = TransferTestBase.TokenCanary;
        private const string TopicCanary = TransferTestBase.TopicCanary;
        private const string PassphraseCanary = TransferTestBase.PassphraseCanary;
        private const string ReceiverPasswordCanary = TransferApplyTestBase.ReceiverPasswordCanary;
        private const string ReceiverTopicCanary = TransferApplyTestBase.ReceiverTopicCanary;
        private const string EnvironmentCanary = "CANARY-environment-6a0d3e";
        private static readonly string[] Canaries = { SmtpCanary, TokenCanary, TopicCanary, PassphraseCanary, ReceiverPasswordCanary, ReceiverTopicCanary, EnvironmentCanary };

        private string Root = string.Empty;
        private string Sender => Path.Join(Root, "sender");
        private string Receiver => Path.Join(Root, "receiver");
        private string Outside => Path.Join(Root, "outside");
        private string Package_ => Path.Join(Outside, "settings.package");

        private Func<string, string?> OriginalSmtpEnvironment = null!;
        private Func<string, string?> OriginalNtfyEnvironment = null!;
        private InteractiveTransferSeams OriginalSeams = null!;
        private Action<string> OriginalFileStep = null!;
        private Action<string, string?> OriginalApplyStep = null!;
        private Action<EmailConfig, MailMessage> OriginalSend = null!;
        private Func<HttpMessageHandler> OriginalHandler = null!;
        private TextWriter OriginalOut = null!;
        private TextWriter OriginalErr = null!;
        private StringWriter Out = null!;
        private StringWriter Err = null!;
        private Counting Handler = null!;
        private int EmailSends;
        private readonly Dictionary<string, string> Environment_ = new();
        private readonly List<string> EnvironmentReads = new();
        private Action? AskToStop;

        [SetUp]
        public void Folders()
        {
            Root = Path.Join(Path.GetTempPath(), "CampertronInteractiveTransfer-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Sender);
            Directory.CreateDirectory(Receiver);
            Directory.CreateDirectory(Outside);
            OriginalSmtpEnvironment = SmtpPassword.GetEnvironment;
            OriginalNtfyEnvironment = NtfyToken.GetEnvironment;
            OriginalSeams = InteractiveTransfer.Seams;
            OriginalFileStep = TransferPackageFile.Step;
            OriginalApplyStep = TransferApply.Step;
            OriginalSend = CampsiteConfig.SendResultsEmail;
            OriginalHandler = NtfyPublisher.CreateHandler;
            Environment_.Clear();
            EnvironmentReads.Clear();
            SmtpPassword.GetEnvironment = Name => { EnvironmentReads.Add(Name); return Environment_.TryGetValue(Name, out string? V) ? V : null; };
            NtfyToken.GetEnvironment = Name => { EnvironmentReads.Add(Name); return Environment_.TryGetValue(Name, out string? V) ? V : null; };
            AskToStop = null;
            InteractiveTransfer.Seams = new InteractiveTransferSeams { PollInterval = TimeSpan.FromMilliseconds(5), WhenAskedToStop = Ask => { AskToStop = Ask; return new Nothing(); } };
            EmailSends = 0;
            CampsiteConfig.SendResultsEmail = (Settings, Message) => EmailSends++;
            Handler = new Counting();
            NtfyPublisher.CreateHandler = () => Handler;
            OriginalOut = Console.Out;
            OriginalErr = Console.Error;
            Out = new StringWriter();
            Err = new StringWriter();
            Console.SetOut(Out);
            Console.SetError(Err);
        }

        [TearDown]
        public void Restore()
        {
            SmtpPassword.GetEnvironment = OriginalSmtpEnvironment;
            NtfyToken.GetEnvironment = OriginalNtfyEnvironment;
            InteractiveTransfer.Seams = OriginalSeams;
            TransferPackageFile.Step = OriginalFileStep;
            TransferApply.Step = OriginalApplyStep;
            CampsiteConfig.SendResultsEmail = OriginalSend;
            NtfyPublisher.CreateHandler = OriginalHandler;
            Console.SetOut(OriginalOut);
            Console.SetError(OriginalErr);
            try
            {
                Assert.That(Out.ToString() + Err.ToString(), Is.Empty, "the console's Export and Import wrote to standard output or error outside its terminal");
                Assert.That(EmailSends + Handler.Seen, Is.Zero, "nothing was sent");
            }
            finally
            {
                Handler.Dispose();
                Out.Dispose();
                Err.Dispose();
                if (Directory.Exists(Root))
                {
                    if (!OperatingSystem.IsWindows())
                    {
                        foreach (string Folder in Directory.EnumerateDirectories(Root, "*", SearchOption.AllDirectories))
                        {
                            File.SetUnixFileMode(Folder, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
                        }
                    }
                    Directory.Delete(Root, true);
                }
            }
        }

        private sealed class Nothing : IDisposable
        {
            public void Dispose()
            {
            }
        }

        private sealed class Counting : HttpMessageHandler
        {
            internal int Seen;
            protected override HttpResponseMessage Send(HttpRequestMessage Request, CancellationToken Cancel)
            {
                Seen++;
                return new HttpResponseMessage(HttpStatusCode.OK);
            }
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage Request, CancellationToken Cancel) => Task.FromResult(Send(Request, Cancel));
        }

        // ---- the folders, the script and the session ----

        private const string SenderGeneral = "# the sender's settings\noutputTo: Console\nrefreshRidbDataDayInterval: 30\nlastRidbDataRefresh: '2026-10-01T08:00:00.0000000Z'\nautoRefresh: false\n";
        private const string SenderEmail = "smtpServer: mail.example.com\nsmtpPort: 587\nsmtpUsername: there@example.com\nsmtpPassword: " + SmtpCanary + "\nsendToAddressList:\n- there@example.com\nsendFromAddress: there@example.com\n";
        private const string SenderNtfy = "enabled: true\nserver: https://ntfy.example.com\ntopic: " + TopicCanary + "\n";
        private const string Trip = "# a trip\ndisplayName: Trip\nautoRun: true\ncampgroundID: '232447'\nsearchBy: DaysOut\nsearchValue: 7\n";

        private void SenderFiles(bool Email = true, bool Ntfy = true)
        {
            File.WriteAllText(Path.Join(Sender, "General.yaml"), SenderGeneral);
            if (Email)
            {
                File.WriteAllText(Path.Join(Sender, "Email.yaml"), SenderEmail);
            }
            if (Ntfy)
            {
                File.WriteAllText(Path.Join(Sender, "Ntfy.yaml"), SenderNtfy);
            }
            File.WriteAllText(Path.Join(Sender, "Trip.yaml"), Trip);
        }

        private void ReceiverFiles(params string[] Searches)
        {
            File.WriteAllText(Path.Join(Receiver, "General.yaml"), TransferApplyTestBase.ReceiverGeneral);
            File.WriteAllText(Path.Join(Receiver, "Email.yaml"), TransferApplyTestBase.ReceiverEmail);
            File.WriteAllText(Path.Join(Receiver, "Ntfy.yaml"), TransferApplyTestBase.ReceiverNtfy);
            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(Path.Join(Receiver, "Email.yaml"), UnixFileMode.UserRead | UnixFileMode.UserWrite);
                File.SetUnixFileMode(Path.Join(Receiver, "Ntfy.yaml"), UnixFileMode.UserRead | UnixFileMode.UserWrite);
            }
            foreach (string Search in Searches)
            {
                File.WriteAllText(Path.Join(Receiver, Search), TransferApplyTestBase.ReceiverSearch);
            }
        }

        private static (TransferEntryKind, string, string) Entry(TransferEntryKind Kind, string Name, string Text) => (Kind, Name, Text);

        // a package of the other computer's files (as Export leaves this computer's keys out), written to the outside folder
        private void PackageFile(bool Encrypt, params (TransferEntryKind Kind, string Name, string Text)[] Entries)
        {
            TransferPackage Made = TransferTestBase.Package(Entries);
            File.WriteAllBytes(Package_, Encrypt ? TransferTestBase.Encrypted(Made) : TransferTestBase.Plain(Made));
        }

        private static readonly (TransferEntryKind, string, string)[] Usual =
        {
            (TransferEntryKind.General, "General.yaml", TransferApplyTestBase.PackageGeneral),
            (TransferEntryKind.Email, "Email.yaml", TransferApplyTestBase.PackageEmail),
            (TransferEntryKind.Search, "Trip.yaml", TransferApplyTestBase.PackageSearch)
        };

        private static Pick P(string Label) => new Pick(Label);
        private static TerminalInput L(string Text) => TerminalInput.Line(Text);
        private static TerminalInput Esc => TerminalInput.Escape;
        private static TerminalInput CtrlC => TerminalInput.Interrupt;
        private static TerminalInput End => TerminalInput.EndOfInput;
        private static readonly TerminalInput Yes = TerminalInput.Line("y");
        private static readonly TerminalInput No = TerminalInput.Line("n");
        private static Action Do(Action A) => A;

        private static readonly object[] IntoExport = { P(W.ExportAndImport), P(W.Export) };
        private static readonly object[] IntoImport = { P(W.ExportAndImport), P(W.Import) };
        private static readonly object[] OutToExit = { P("Back to the main menu"), P("Exit") };
        private const string Continue = W.ContinueExport;

        private static object[] Script(params object[][] Parts) => Parts.SelectMany(Part => Part).ToArray();

        private InteractiveSession Session(InteractiveTerminal Terminal, string? Settings) =>
            new InteractiveSession(Terminal, typeof(InteractiveConsole).Assembly, () => new DateTime(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc),
                () => new CampertronInternalConfig { ConfigPath = Settings, CachePath = Path.Join(Root, "cache"), ContainerMode = false });

        private int Run(MenuTerminal Terminal, string? Settings, InteractiveSession? Console_ = null) => InteractiveConsole.Run(Console_ ?? Session(Terminal, Settings));

        private Dictionary<string, string> Snapshot(string Folder) => Directory.GetFileSystemEntries(Folder, "*", SearchOption.AllDirectories).ToDictionary(P => Path.GetRelativePath(Folder, P),
            P => File.Exists(P) ? System.Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(P))) + " " + (OperatingSystem.IsWindows() ? "" : File.GetUnixFileMode(P).ToString()) : "folder");

        // no canary in any line the console wrote (boolean checks, so a failure's message never shows one)
        private static void AssertNoCanary(MenuTerminal Terminal)
        {
            foreach (string Canary in Canaries)
            {
                Assert.That(Terminal.AllText.Contains(Canary, StringComparison.Ordinal), Is.False, "a line holds a secret, a passphrase or an environment value (" + Canary.Substring(0, 12) + "…)");
            }
        }

        private static TransferPackage ReadBack(string FullPath, string? Passphrase = null) => TransferTestBase.Read(File.ReadAllBytes(FullPath), Passphrase).Package!;

        // the given lines in this order among the lines written (others between them allowed)
        private static void AssertInOrder(MenuTerminal Terminal, IEnumerable<string> Lines)
        {
            int At = 0;
            List<string> Texts = Terminal.Texts;
            foreach (string Line in Lines)
            {
                int Found = Texts.FindIndex(At, T => T == Line);
                Assert.That(Found, Is.GreaterThanOrEqualTo(0), "not written in its place: " + Line);
                At = Found + 1;
            }
        }

        // a step that can't be cancelled waits until the console looked at the keys this often (so a Press is read meanwhile)
        private void HoldStepUntilPolled(MenuTerminal Terminal, int Polls, string? Only = null, Action? Meanwhile = null) =>
            InteractiveTransfer.Seams = new InteractiveTransferSeams
            {
                PollInterval = TimeSpan.FromMilliseconds(5),
                WhenAskedToStop = Ask => { AskToStop = Ask; return new Nothing(); },
                Begin = Name =>
                {
                    if (Only != null && Name != Only)
                    {
                        return;
                    }
                    Meanwhile?.Invoke();
                    Assert.That(SpinWait.SpinUntil(() => Volatile.Read(ref Terminal.Polls) >= Polls, TimeSpan.FromSeconds(30)), Is.True, "the console looked at the keys while the step ran");
                }
            };

        // ---- the menu ----

        [Test]
        public void TheMainMenu_HasExportAndImport_BeforeHelp()
        {
            Assert.That(InteractiveConsole.MainMenu().Select(Item => Item.Label), Is.EqualTo(new[] { "Status", "Notifications", "Settings", "Searches", "Campgrounds", "Results", "Monitoring", "Guided setup", "Export and Import", "Help", "Exit" }));
        }

        [Test]
        public void OpeningTheMenu_AndLeavingIt_ReadsAndWritesNothing_AndEscCtrlCAndBackGoToTheMainMenu()
        {
            SenderFiles();
            Dictionary<string, string> Before = Snapshot(Sender);
            var Terminal = new MenuTerminal(P(W.ExportAndImport), Esc, P(W.ExportAndImport), CtrlC, P(W.ExportAndImport), P("Back to the main menu"), P("Exit"));
            InteractiveSession Console_ = Session(Terminal, Sender);

            Assert.That(Run(Terminal, Sender, Console_), Is.Zero);
            Assert.That(Terminal.MenusOf(W.Choices), Has.Count.EqualTo(3));
            //since v0.4.0's phase 22 (D150) Beam's send and receive, beside Export and Import
            Assert.That(Terminal.MenusOf(W.Choices)[0], Is.EqualTo(new[] { W.Export, W.Import, CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.Send, CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.Receive, "Back to the main menu" }));
            Assert.That(Terminal.Texts, Does.Contain(W.Note));
            Assert.That(Terminal.Texts, Does.Not.Contain(InteractiveWording.Cancelled), "a menu's Esc goes back one level, as every menu of the console");
            Assert.That(Snapshot(Sender), Is.EqualTo(Before), "nothing written, no lock, no backup");
            Assert.That(Directory.GetFileSystemEntries(Outside), Is.Empty);
            Assert.That(EnvironmentReads, Is.Empty, "no secret source looked at");
            Assert.That(Console_.Monitoring, Is.Null, "no monitoring made");
            Assert.That(Terminal.SecretReads, Is.Zero);
        }

        [Test]
        public void TheEndOfTheInput_AtTheMenu_EndsTheConsoleWithZero()
        {
            var Terminal = new MenuTerminal(P(W.ExportAndImport), End);

            Assert.That(Run(Terminal, Sender), Is.Zero);
            Assert.That(Terminal.Texts.Last(), Is.EqualTo(InteractiveWording.InputEnded));
        }

        [TestCase(true, false, W.FolderMissing)]
        [TestCase(false, true, W.NoFolder)]
        public void WithoutTheSettingsFolder_ExportAndImportSaySo_AndCreateNothing(bool Missing, bool NoFolder, string Words)
        {
            string Gone = Path.Join(Root, "not-there");
            var Terminal = new MenuTerminal(Script(IntoExport, new object[] { P(W.Import) }, OutToExit));

            Assert.That(Run(Terminal, NoFolder ? null : Gone), Is.Zero);
            Assert.That(Terminal.Texts.Count(T => T == Words), Is.EqualTo(2));
            Assert.That(Directory.Exists(Gone), Is.False, "the console never creates the settings folder here");
        }

        // ---- export ----

        [Test]
        public void ADefaultExport_HoldsEveryFileAndSearch_NoSecret_IsPlain_OwnerOnly_ReadBack_AndChangesNoSetting()
        {
            SenderFiles();
            Dictionary<string, string> Before = Snapshot(Sender);
            var Terminal = new MenuTerminal(Script(IntoExport, new object[] { P(Continue), L(Package_), Yes }, OutToExit));

            Assert.That(Run(Terminal, Sender), Is.Zero);
            Assert.That(Terminal.MenusOf(W.ChooseWhatToExport).First(), Is.EqualTo(new[]
            {
                "General.yaml: included", "Email.yaml: included", "Ntfy.yaml: included", "Search files: 1 of 1 included",
                "SECRET the SMTP password: left out", "SECRET ntfy's access token: not available", "SECRET ntfy's topic: left out", Continue, W.BackToExportAndImport
            }));
            TransferPackage Read = ReadBack(Package_);
            Assert.That(Read.Encrypted, Is.False);
            Assert.That(Read.Entries.Select(E => E.Name), Is.EqualTo(new[] { "General.yaml", "Email.yaml", "Ntfy.yaml", "Trip.yaml" }));
            Assert.That(Read.Entries.Single(E => E.Name == "Trip.yaml").Text, Is.EqualTo(Trip), "a search file travels unchanged");
            Assert.That(Read.Entries.Single(E => E.Name == "General.yaml").Text, Does.Not.Contain("lastRidbDataRefresh"));
            Assert.That(TransferSelfTest.Holds(File.ReadAllBytes(Package_), SmtpCanary) || TransferSelfTest.Holds(File.ReadAllBytes(Package_), TopicCanary), Is.False, "no secret in a default export");
            if (!OperatingSystem.IsWindows())
            {
                Assert.That(File.GetUnixFileMode(Package_), Is.EqualTo(UnixFileMode.UserRead | UnixFileMode.UserWrite), "owner-only");
            }
            Assert.That(Directory.GetFileSystemEntries(Outside).Select(Path.GetFileName), Is.EqualTo(new[] { "settings.package" }), "no temporary file left");
            Assert.That(Snapshot(Sender), Is.EqualTo(Before), "no setting changed");
            Assert.That(Terminal.Texts, Does.Contain(F.PlainPackage).And.Contain(W.WillWriteTo(Package_)).And.Contain(F.Writing)
                .And.Contain("Info: The settings package was written and read back: it holds 4 settings and search files, not encrypted."));
            Assert.That(Terminal.SecretReads, Is.Zero, "no passphrase without a secret");
            Assert.That(Terminal.Texts.Any(T => T.Contains("campertronSettingsPackage") || T.Contains("displayName: Trip") || T.Contains("smtpServer:")), Is.False, "no raw JSON or YAML");
            AssertNoCanary(Terminal);
        }

        [Test]
        public void AnExport_NeverOffersOrCarriesWebYaml_CampHistory_TheDatabase_Backups_OrAnyOtherFile()
        {
            SenderFiles();
            foreach (string Other in new[] { "Web.yaml", "Web.password", "Web.keys", "Camp.History", "RecreationDotOrg.db", "Email.yaml.bak", "Trip.yaml.tmp", "notes.txt", "preferences.json" })
            {
                File.WriteAllText(Path.Join(Sender, Other), "CANARY-never-carried " + Other + "\n");
            }
            Directory.CreateDirectory(Path.Join(Sender, "Campertron.transfer.backup"));
            File.WriteAllText(Path.Join(Sender, "Campertron.transfer.backup", "Old.yaml"), "displayName: old\n");
            var Terminal = new MenuTerminal(Script(IntoExport, new object[] { P(Continue), L(Package_), Yes }, OutToExit));

            Assert.That(Run(Terminal, Sender), Is.Zero);
            Assert.That(ReadBack(Package_).Entries.Select(E => E.Name), Is.EqualTo(new[] { "General.yaml", "Email.yaml", "Ntfy.yaml", "Trip.yaml" }));
            Assert.That(TransferSelfTest.Holds(File.ReadAllBytes(Package_), "CANARY-never-carried"), Is.False);
            Assert.That(Terminal.MenusOf(W.ChooseWhatToExport).SelectMany(M => M).Any(C => C.Contains("Web.yaml") || C.Contains("History") || C.Contains(".db") || C.Contains(".bak")), Is.False);
            Assert.That(Terminal.AllText.Contains("CANARY-never-carried"), Is.False);
        }

        [Test]
        public void ASecretChosen_MakesItEncrypted_ThePassphraseTypedTwiceUnseen_AndNoSecretIsEverShown()
        {
            SenderFiles();
            var Terminal = new MenuTerminal(Script(IntoExport, new object[]
            {
                P("SECRET the SMTP password: left out"), P("SECRET ntfy's topic: left out"), P(Continue), L(Package_), L(PassphraseCanary), L(PassphraseCanary), Yes
            }, OutToExit));

            Assert.That(Run(Terminal, Sender), Is.Zero);
            Assert.That(Terminal.SecretReads, Is.EqualTo(2), "asked twice, without echo");
            Assert.That(Terminal.Prompts, Does.Contain(W.PassphraseQuestion + InteractiveWording.SecretSuffix).And.Contain(W.PassphraseAgainQuestion + InteractiveWording.SecretSuffix));
            Assert.That(Terminal.MenusOf(W.ChooseWhatToExport).Last(), Does.Contain("SECRET the SMTP password: included").And.Contain("SECRET ntfy's topic: included"));
            Assert.That(Terminal.Texts, Does.Contain(F.EncryptedPackage).And.Contain(F.WritingEncrypted).And.Contain(W.WillHoldSecrets(new[] { "the SMTP password", "ntfy's topic" }))
                .And.Contain("Info: The settings package was written and read back: it holds 4 settings and search files and 2 secrets, encrypted with your passphrase."));
            byte[] Bytes = File.ReadAllBytes(Package_);
            Assert.That(TransferSelfTest.Holds(Bytes, SmtpCanary) || TransferSelfTest.Holds(Bytes, TopicCanary) || TransferSelfTest.Holds(Bytes, PassphraseCanary), Is.False, "encrypted");
            TransferPackage Read = ReadBack(Package_, PassphraseCanary);
            Assert.That(Read.Encrypted, Is.True);
            Assert.That(Read.Entries.Single(E => E.Kind == TransferEntryKind.SecretSmtpPassword).Text == SmtpCanary
                && Read.Entries.Single(E => E.Kind == TransferEntryKind.SecretNtfyTopic).Text == TopicCanary, Is.True);
            Assert.That(Read.Entries.Any(E => E.Kind == TransferEntryKind.SecretNtfyToken), Is.False);
            AssertNoCanary(Terminal);
        }

        [Test]
        public void TwoPassphrasesThatDiffer_OrOneTheRulesRefuse_AreSaid_AndAskedAgain_WithNothingWrittenMeanwhile()
        {
            SenderFiles();
            bool WrittenEarly = false;
            var Terminal = new MenuTerminal(Script(IntoExport, new object[]
            {
                P("SECRET the SMTP password: left out"), P(Continue), L(Package_), L("short"), L(PassphraseCanary), L("another passphrase 1"),
                Do(() => WrittenEarly = File.Exists(Package_)), L(PassphraseCanary), L(PassphraseCanary), Yes
            }, OutToExit));

            Assert.That(Run(Terminal, Sender), Is.Zero);
            Assert.That(Terminal.Texts.Count(T => T == "Error: " + TransferWording.Passphrase(TransferProblem.PassphraseTooShort).Message), Is.EqualTo(1), "the core's own rule");
            Assert.That(Terminal.Texts.Count(T => T == "Error: " + F.PassphrasesDiffer), Is.EqualTo(1));
            Assert.That(WrittenEarly, Is.False);
            Assert.That(Terminal.SecretReads, Is.EqualTo(5));
            Assert.That(ReadBack(Package_, PassphraseCanary).Encrypted, Is.True);
            Assert.That(Terminal.AllText.Contains("another passphrase") || Terminal.AllText.Contains("short\n"), Is.False);
            AssertNoCanary(Terminal);
        }

        [Test]
        public void APassphrase_IsNeverAskedOnATerminalThatCantHideIt_AndNothingIsWritten()
        {
            SenderFiles();
            var Terminal = new MenuTerminal(Script(IntoExport, new object[] { P("SECRET the SMTP password: left out"), P(Continue), L(Package_), P(W.BackToExportAndImport) }, OutToExit)) { Hides = false };

            Assert.That(Run(Terminal, Sender), Is.Zero);
            Assert.That(Terminal.Texts, Does.Contain(InteractiveWording.SecretNeedsTerminal));
            Assert.That(File.Exists(Package_), Is.False);
        }

        [Test]
        public void AnEnvironmentOnlySecret_IsNotAvailable_WithItsNote_AndItsValueIsNeverRead()
        {
            SenderFiles();
            File.WriteAllText(Path.Join(Sender, "Email.yaml"), SenderEmail.Replace("smtpPassword: " + SmtpCanary + "\n", string.Empty));
            Environment_[SmtpPassword.EnvironmentVariable] = EnvironmentCanary;
            var Terminal = new MenuTerminal(Script(IntoExport, new object[] { P("SECRET the SMTP password: not available"), P(Continue), L(Package_), Yes }, OutToExit));

            Assert.That(Run(Terminal, Sender), Is.Zero);
            string Note = TransferWording.ExportSecret(TransferProblem.ExportSecretFromEnvironment, TransferSecretKind.SmtpPassword).Message;
            Assert.That(Terminal.Texts, Does.Contain("  " + W.Unavailable("the SMTP password", Note)));
            Assert.That(Terminal.Texts, Does.Contain("Info: " + Note), "choosing it says its note and changes nothing");
            Assert.That(ReadBack(Package_).Entries.Any(E => E.IsSecret), Is.False);
            Assert.That(TransferSelfTest.Holds(File.ReadAllBytes(Package_), EnvironmentCanary), Is.False);
            AssertNoCanary(Terminal);
        }

        [Test]
        public void LeavingEmailOut_LeavesItsPasswordOut_AndThePasswordCantBeChosenWithoutIt()
        {
            SenderFiles();
            var Terminal = new MenuTerminal(Script(IntoExport, new object[]
            {
                P("SECRET the SMTP password: left out"), P("Email.yaml: included"), P("SECRET the SMTP password: not available"), P(Continue), L(Package_), Yes
            }, OutToExit));

            Assert.That(Run(Terminal, Sender), Is.Zero);
            Assert.That(Terminal.MenusOf(W.ChooseWhatToExport)[2], Does.Contain("Email.yaml: left out").And.Contain("SECRET the SMTP password: not available"));
            Assert.That(ReadBack(Package_).Entries.Select(E => E.Name), Is.EqualTo(new[] { "General.yaml", "Ntfy.yaml", "Trip.yaml" }));
            Assert.That(Terminal.SecretReads, Is.Zero, "no secret: no passphrase");
        }

        [Test]
        public void ASearchWhoseNameIsRefused_IsSaidAndNeverOffered()
        {
            SenderFiles();
            File.WriteAllText(Path.Join(Sender, "bad!name.yaml"), "displayName: x\n");
            var Terminal = new MenuTerminal(Script(IntoExport, new object[] { P(Continue), L(Package_), Yes }, OutToExit));

            Assert.That(Run(Terminal, Sender), Is.Zero);
            Assert.That(Terminal.Texts, Does.Contain("Warning: " + F.SearchNotOffered("bad!name.yaml")));
            Assert.That(ReadBack(Package_).Entries.Select(E => E.Name), Does.Not.Contain("bad!name.yaml"));
        }

        [Test]
        public void NothingChosen_IsRefusedInTheCoresWords_AndNothingIsWritten()
        {
            SenderFiles(Email: false, Ntfy: false);
            var Terminal = new MenuTerminal(Script(IntoExport, new object[] { P("General.yaml: included"), P("Search files: 1 of 1 included"), P(W.LeaveAllOut), P(W.Done), P(Continue), P(W.BackToExportAndImport) }, OutToExit));

            Assert.That(Run(Terminal, Sender), Is.Zero);
            Assert.That(Terminal.Texts, Does.Contain("Error: " + TransferWording.Export(TransferProblem.ExportNothingChosen).Message));
            Assert.That(Terminal.Prompts, Does.Not.Contain(W.PathQuestion + ": "), "no path asked");
            Assert.That(Directory.GetFileSystemEntries(Outside), Is.Empty);
        }

        [Test]
        public void AnExistingFile_IsKeptAfterNo_AndAnotherPathIsAsked_AndReplacedOnlyAfterYes()
        {
            SenderFiles();
            File.WriteAllText(Package_, "the user's own file");
            string Other = Path.Join(Outside, "other.package");
            var Terminal = new MenuTerminal(Script(IntoExport, new object[] { P(Continue), L(Package_), No, L(Other), Yes }, IntoExport.Skip(1).ToArray(),
                new object[] { P(Continue), L(Package_), Yes, Yes }, OutToExit));

            Assert.That(Run(Terminal, Sender), Is.Zero);
            Assert.That(Terminal.Texts, Does.Contain("Warning: " + TransferFileWording.Failure(TransferFileProblem.Exists).Message).And.Contain(W.TypeAnotherPath));
            Assert.That(Terminal.Prompts.Count(T => T == W.ReplaceQuestion + " [y/N]: "), Is.EqualTo(2), "No by default");
            Assert.That(ReadBack(Other).Entries, Has.Count.EqualTo(4));
            Assert.That(ReadBack(Package_).Entries, Has.Count.EqualTo(4), "replaced after its own y");
        }

        [Test]
        public void ADestinationInTheSettingsFolder_IsRefused_AndAskedAgain()
        {
            SenderFiles();
            Dictionary<string, string> Before = Snapshot(Sender);
            var Terminal = new MenuTerminal(Script(IntoExport, new object[] { P(Continue), L(Path.Join(Sender, "settings.package")), L(Path.Join(Root, "missing", "p")), L(Package_), Yes }, OutToExit));

            Assert.That(Run(Terminal, Sender), Is.Zero);
            Assert.That(Terminal.Texts, Does.Contain(TransferFileWording.Failure(TransferFileProblem.InSettingsFolder).Message).And.Contain(TransferFileWording.Failure(TransferFileProblem.FolderMissing).Message));
            Assert.That(Snapshot(Sender), Is.EqualTo(Before));
            Assert.That(File.Exists(Package_), Is.True);
            Assert.That(Terminal.AllText.Contains(Path.Join(Root, "missing")), Is.False, "a refusal never repeats the path");
        }

        [Test]
        public void NoAtTheConfirmation_EscAtThePath_AndBack_WriteNothing()
        {
            SenderFiles();
            var Terminal = new MenuTerminal(Script(IntoExport, new object[] { P(Continue), L(Package_), No, P(Continue), Esc, P(Continue), L(Package_), CtrlC, P(W.BackToExportAndImport) }, OutToExit));

            Assert.That(Run(Terminal, Sender), Is.Zero);
            Assert.That(Terminal.Texts, Does.Contain("Info: " + F.NothingWritten));
            Assert.That(Terminal.Prompts.Count(T => T == W.WriteQuestion + " [y/N]: "), Is.EqualTo(2), "No by default");
            Assert.That(Directory.GetFileSystemEntries(Outside), Is.Empty);
        }

        [Test]
        public void TheEndOfTheInput_BeforeTheWrite_EndsTheConsole_WithNothingWritten()
        {
            SenderFiles();
            var Terminal = new MenuTerminal(Script(IntoExport, new object[] { P("SECRET the SMTP password: left out"), P(Continue), L(Package_), L(PassphraseCanary), End }));

            Assert.That(Run(Terminal, Sender), Is.Zero);
            Assert.That(Terminal.Texts.Last(), Is.EqualTo(InteractiveWording.InputEnded));
            Assert.That(Directory.GetFileSystemEntries(Outside), Is.Empty);
        }

        [Test]
        public void AWriteThatFails_SaysItsFixedWords_AndLeavesNoFile()
        {
            SenderFiles();
            TransferPackageFile.Step = Name =>
            {
                if (Name == "move")
                {
                    throw new IOException("injected " + Root);
                }
            };
            var Terminal = new MenuTerminal(Script(IntoExport, new object[] { P(Continue), L(Package_), Yes }, OutToExit));

            Assert.That(Run(Terminal, Sender), Is.Zero);
            Assert.That(Terminal.Texts, Does.Contain("Error: " + TransferFileWording.Failure(TransferFileProblem.NotWritten).Message));
            Assert.That(Terminal.AllText.Contains("injected"), Is.False);
            Assert.That(Terminal.Texts.Where(T => T.StartsWith("Error:", StringComparison.Ordinal)).Any(T => T.Contains(Root)), Is.False, "a failure never names a path");
            Assert.That(Directory.GetFileSystemEntries(Outside), Is.Empty);
        }

        [Test]
        public void TheExport_ReadsTheSavedFilesWhenItIsMade()
        {
            SenderFiles();
            var Terminal = new MenuTerminal(Script(IntoExport, new object[] { P(Continue), L(Package_), Do(() => File.WriteAllText(Path.Join(Sender, "Trip.yaml"), Trip + "# saved later\n")), Yes }, OutToExit));

            Assert.That(Run(Terminal, Sender), Is.Zero);
            Assert.That(ReadBack(Package_).Entries.Single(E => E.Name == "Trip.yaml").Text, Does.EndWith("# saved later\n"));
        }

        [Test]
        public void UnsavedChangesOfThisProcess_RefuseTheExport_AndNoFileIsRead()
        {
            SenderFiles();
            InteractiveTransfer.Seams = new InteractiveTransferSeams { HasUnsavedChanges = () => true };
            var Terminal = new MenuTerminal(Script(IntoExport, OutToExit));

            Assert.That(Run(Terminal, Sender), Is.Zero);
            Assert.That(Terminal.Texts, Does.Contain("Error: " + F.ExportUnsaved));
            Assert.That(Terminal.MenusOf(W.ChooseWhatToExport), Is.Empty);
            Assert.That(EnvironmentReads, Is.Empty, "not even a secret's source was looked at");
        }

        [Test]
        public void KeysWhileTheWriteRuns_AreAnsweredThatItCantBeCancelled_AndItFinishes()
        {
            SenderFiles();
            MenuTerminal Terminal = null!;
            Terminal = new MenuTerminal(Script(IntoExport, new object[] { P(Continue), L(Package_), Yes, new Press(TerminalInputKind.Escape), new Press(TerminalInputKind.Interrupt) }, OutToExit));
            HoldStepUntilPolled(Terminal, 3);

            Assert.That(Run(Terminal, Sender), Is.Zero);
            Assert.That(Terminal.Texts.Count(T => T == F.StillWriting), Is.EqualTo(1), "said once");
            Assert.That(Terminal.OperationKeys, Is.EqualTo(1), "the keys were read as they were typed, Ctrl+C a key");
            Assert.That(ReadBack(Package_).Entries, Has.Count.EqualTo(4), "it finished");
        }

        [Test]
        public void TheEndOfTheInput_OrAStopSignal_WhileTheWriteRuns_EndsTheConsoleOnceItFinished()
        {
            SenderFiles();
            MenuTerminal Terminal = null!;
            Terminal = new MenuTerminal(Script(IntoExport, new object[] { P(Continue), L(Package_), Yes, new Press(TerminalInputKind.EndOfInput) }));
            //after the end of the input the keys are no longer looked at
            HoldStepUntilPolled(Terminal, 1);

            Assert.That(Run(Terminal, Sender), Is.Zero);
            Assert.That(Terminal.Texts, Does.Contain(W.InputEndedDuring));
            Assert.That(Terminal.Texts.Last(), Is.EqualTo(InteractiveWording.InputEnded));
            Assert.That(ReadBack(Package_).Entries, Has.Count.EqualTo(4));

            File.Delete(Package_);
            var Signalled = new MenuTerminal(Script(IntoExport, new object[] { P(Continue), L(Package_), Yes }));
            HoldStepUntilPolled(Signalled, 2, Meanwhile: () => AskToStop!());
            Assert.That(Run(Signalled, Sender), Is.Zero);
            Assert.That(Signalled.Texts, Does.Contain(W.AskedToStopDuring));
            Assert.That(Signalled.Texts.Last(), Is.EqualTo(InteractiveWording.AskedToStop));
            Assert.That(ReadBack(Package_).Entries, Has.Count.EqualTo(4), "it finished before the console ended");
        }

        [Test]
        public void ManySearchFiles_AreChosenAPartAtATime()
        {
            SenderFiles();
            for (int N = 1; N <= 30; N++)
            {
                File.WriteAllText(Path.Join(Sender, $"S{N:00}.yaml"), "displayName: S" + N + "\n");
            }
            var Terminal = new MenuTerminal(Script(IntoExport, new object[]
            {
                P("Search files: 31 of 31 included"), P(W.LeaveAllOut), P(W.NextPart), P("S27.yaml: left out"), P(W.PreviousPart), P(W.Done), P(Continue), L(Package_), Yes
            }, OutToExit));

            Assert.That(Run(Terminal, Sender), Is.Zero);
            List<List<string>> Parts = Terminal.MenusOf(W.ChooseSearches);
            Assert.That(Parts[0].Take(25), Has.All.EndsWith(": included"));
            Assert.That(Parts[0].Skip(25), Is.EqualTo(new[] { W.IncludeAll, W.LeaveAllOut, W.NextPart, W.Done }));
            Assert.That(Parts[2], Is.EqualTo(new[] { "S26.yaml: left out", "S27.yaml: left out", "S28.yaml: left out", "S29.yaml: left out", "S30.yaml: left out", "Trip.yaml: left out",
                W.IncludeAll, W.LeaveAllOut, W.PreviousPart, W.Done }), "the second part, after the first was left out");
            Assert.That(Parts[3], Has.Member("S27.yaml: included"));
            Assert.That(Terminal.Texts, Does.Contain(W.Part(1, 25, 31)).And.Contain(W.Part(26, 31, 31)));
            Assert.That(ReadBack(Package_).Entries.Select(E => E.Name), Is.EqualTo(new[] { "General.yaml", "Email.yaml", "Ntfy.yaml", "S27.yaml" }));
        }

        // ---- import ----

        [Test]
        public void APlainImport_ChoosesEverything_ShowsTheCoresPreviewInItsOrder_AppliesAfterYes_AndDeletesNoSearch()
        {
            ReceiverFiles("Here.yaml");
            PackageFile(false, Usual);
            TransferPreview Expected = TransferImport.Preview(Receiver, TransferTestBase.Read(File.ReadAllBytes(Package_)).Package!, TransferImportChoices.Everything, SearchPlace.Menu);
            var Terminal = new MenuTerminal(Script(IntoImport, new object[] { L(Package_), P(W.ShowPreview), P(W.ApplyChoice), Yes }, OutToExit));
            InteractiveSession Console_ = Session(Terminal, Receiver);

            Assert.That(Run(Terminal, Receiver, Console_), Is.Zero);
            Assert.That(Terminal.MenusOf(W.ChooseWhatToImport).First(), Is.EqualTo(new[] { "General.yaml: included", "Email.yaml: included", "Search files: 1 of 1 included", W.ShowPreview, W.BackToExportAndImport }));
            AssertInOrder(Terminal, Expected.Lines().Select(Line => "  " + Line));
            Assert.That(Terminal.Texts, Does.Contain(TransferImportWording.PackageWords(TransferTestBase.Read(File.ReadAllBytes(Package_)).Package!)).And.Contain(F.Holds(2, 1, 0)));
            Assert.That(Terminal.Prompts, Does.Contain(W.ApplyQuestion + " [y/N]: "));
            Assert.That(Terminal.Texts, Does.Contain(F.Applying).And.Contain("Info: " + TransferImportWording.Applied));
            AssertInOrder(Terminal, TransferImportWording.RestartWords);
            Assert.That(File.ReadAllText(Path.Join(Receiver, "Trip.yaml")), Is.EqualTo(TransferApplyTestBase.PackageSearch));
            Assert.That(File.ReadAllText(Path.Join(Receiver, "Here.yaml")), Is.EqualTo(TransferApplyTestBase.ReceiverSearch), "a search the package does not hold is kept");
            string Email = File.ReadAllText(Path.Join(Receiver, "Email.yaml"));
            Assert.That(Email.Contains("mail.example.com") && Email.Contains(ReceiverPasswordCanary), Is.True, "the package's settings, this computer's password kept");
            Assert.That(Directory.Exists(Path.Join(Receiver, TransferBackupSet.FolderName)), Is.True, "the core's backup set");
            Assert.That(Console_.Monitoring, Is.Null, "no monitoring");
            Assert.That(EnvironmentReads, Is.Empty, "a receiver never looks at an environment variable");
            Assert.That(Terminal.AllText.Contains('\u001b'), Is.False);
            Assert.That(Terminal.Texts.Any(T => T.Contains("campertronSettingsPackage") || T.Contains("displayName: Trip") || T.Contains("smtpServer:") || T.Contains("\"entries\"")), Is.False, "no raw JSON or YAML");
            AssertNoCanary(Terminal);
        }

        // D137: the preview's findings are the shared validation's words for this console's place, its Results menu (the core's
        // own preview with SearchPlace.Menu is the oracle), never a rewritten sentence; the desktop GUI's and the web UI's words
        // keep their Results tab, and the decision and the revision are the same
        [Test]
        public void AnImportedSearchThatIsNotEnabled_SaysTheResultsMenuRunsIt_InTheSharedValidationsWords()
        {
            ReceiverFiles();
            PackageFile(false, new[] { Entry(TransferEntryKind.General, "General.yaml", TransferApplyTestBase.PackageGeneral), Entry(TransferEntryKind.Search, "Trip.yaml", Trip.Replace("autoRun: true", "autoRun: false")) });
            TransferPackage Package = TransferTestBase.Read(File.ReadAllBytes(Package_)).Package!;
            TransferPreview Expected = TransferImport.Preview(Receiver, Package, TransferImportChoices.Everything, SearchPlace.Menu);
            TransferPreview Others = TransferImport.Preview(Receiver, Package, TransferImportChoices.Everything);
            var Terminal = new MenuTerminal(Script(IntoImport, new object[] { L(Package_), P(W.ShowPreview), P(W.BackToExportAndImport) }, OutToExit));
            Dictionary<string, string> Before = Snapshot(Receiver);

            Assert.That(Run(Terminal, Receiver), Is.Zero);
            const string Menu = "Trip.yaml: Not enabled (autoRun: false): the monitoring and the classic console's Search skip this search. The Results menu runs it only when you select it, "
                + "and checks it there as an enabled search, so some warnings shown here are errors there.";
            Assert.That(Expected.Lines(), Has.One.EqualTo(Menu));
            Assert.That(Others.Lines(), Has.One.EqualTo(Menu.Replace("The Results menu runs it", "The Results tab runs it")), "the desktop GUI's and the web UI's words");
            Assert.That(Others.Revision, Is.EqualTo(Expected.Revision), "the same candidate and decisions");
            AssertInOrder(Terminal, Expected.Lines().Select(Line => "  " + Line));
            Assert.That(Terminal.Texts.Where(T => T.Contains("Results tab", StringComparison.Ordinal)), Is.Empty);
            Assert.That(Snapshot(Receiver), Is.EqualTo(Before), "nothing applied");
            AssertNoCanary(Terminal);
        }

        [Test]
        public void AnEncryptedImport_AsksThePassphraseUnseen_SaysAWrongOneInOneSentence_AndImportsTheSecretsIntoTheCoresFiles()
        {
            ReceiverFiles();
            PackageFile(true, Usual.Append(Entry(TransferEntryKind.Ntfy, "Ntfy.yaml", TransferApplyTestBase.PackageNtfy)).Append(TransferTestBase.SmtpSecret()).Append(TransferTestBase.TopicSecret()).ToArray());
            var Terminal = new MenuTerminal(Script(IntoImport, new object[] { L(Package_), L("a wrong passphrase"), L(PassphraseCanary), P(W.ShowPreview), P(W.ApplyChoice), Yes }, OutToExit));

            Assert.That(Run(Terminal, Receiver), Is.Zero);
            Assert.That(Terminal.SecretReads, Is.EqualTo(2));
            Assert.That(Terminal.Texts.Count(T => T == "Error: " + TransferWording.Package(TransferProblem.WrongPassphraseOrChanged).Message), Is.EqualTo(1));
            Assert.That(Terminal.Texts, Does.Contain(F.Encrypted).And.Contain(F.Unlocking).And.Contain("Info: " + TransferImportWording.Applied));
            Assert.That(Terminal.MenusOf(W.ChooseWhatToImport).First(), Does.Contain("SECRET the SMTP password: included").And.Contain("SECRET ntfy's topic: included"));
            string? PasswordFile = Directory.GetFiles(Receiver).Select(Path.GetFileName).SingleOrDefault(N => N!.StartsWith("Email.password.", StringComparison.Ordinal));
            Assert.That(PasswordFile, Is.Not.Null, "the core's transaction-named secret file");
            Assert.That(File.ReadAllText(Path.Join(Receiver, PasswordFile!)), Is.EqualTo(SmtpCanary));
            Assert.That(File.ReadAllText(Path.Join(Receiver, "Email.yaml")), Does.Contain("smtpPasswordFile: ").And.Contain(ReceiverPasswordCanary), "smtpPassword is never written; the receiver's own stays");
            Assert.That(File.ReadAllText(Path.Join(Receiver, "Ntfy.yaml")), Does.Contain(TopicCanary));
            if (!OperatingSystem.IsWindows())
            {
                Assert.That(File.GetUnixFileMode(Path.Join(Receiver, PasswordFile!)), Is.EqualTo(UnixFileMode.UserRead | UnixFileMode.UserWrite));
            }
            AssertNoCanary(Terminal);
        }

        [Test]
        public void AChangedPackage_IsTheSameSentenceAsAWrongPassphrase_AndNothingIsWritten()
        {
            ReceiverFiles();
            PackageFile(true, Usual.Append(TransferTestBase.SmtpSecret()).ToArray());
            string Text = File.ReadAllText(Package_);
            // one character of the ciphertext's base64 itself, the sixth or a later one, never one inside a JSON escape: the
            // writer escapes "+" as \u002B, and a change inside an escape makes the file a damaged package, not a changed one
            // (one run in about 64 did so before: CI #416's Windows job, §EI)
            int At = Text.IndexOf("\"ciphertext\": \"", StringComparison.Ordinal) + 15;
            for (int Characters = 0; Characters < 5 || Text[At] == '\\'; Characters++)
            {
                At += Text[At] == '\\' ? 6 : 1;
            }
            File.WriteAllText(Package_, Text.Substring(0, At) + (Text[At] == 'A' ? 'B' : 'A') + Text.Substring(At + 1));
            Assert.That(TransferTestBase.Read(File.ReadAllBytes(Package_)).Locked, Is.Not.Null, "still a package: only its ciphertext changed");
            Dictionary<string, string> Before = Snapshot(Receiver);
            var Terminal = new MenuTerminal(Script(IntoImport, new object[] { L(Package_), L(PassphraseCanary), Esc }, OutToExit));

            Assert.That(Run(Terminal, Receiver), Is.Zero);
            Assert.That(Terminal.Texts, Does.Contain("Error: " + TransferWording.Package(TransferProblem.WrongPassphraseOrChanged).Message));
            Assert.That(Snapshot(Receiver), Is.EqualTo(Before));
        }

        [Test]
        public void AFileThatIsNoPackage_IsMissing_OrIsAFolder_IsSaidInFixedWords_AndThePathAskedAgain()
        {
            ReceiverFiles();
            File.WriteAllText(Path.Join(Outside, "notes.txt"), "hello " + SmtpCanary);
            var Terminal = new MenuTerminal(Script(IntoImport, new object[] { L(Path.Join(Outside, "notes.txt")), L(Path.Join(Outside, "none")), L(Outside), Esc }, OutToExit));

            Assert.That(Run(Terminal, Receiver), Is.Zero);
            Assert.That(Terminal.Texts, Does.Contain("Error: " + TransferWording.Package(TransferProblem.NotAPackage).Message)
                .And.Contain(TransferFileWording.Failure(TransferFileProblem.Missing).Message).And.Contain(TransferFileWording.Failure(TransferFileProblem.NamesAFolder).Message));
            Assert.That(Terminal.AllText.Contains(Outside), Is.False, "no path is repeated");
            AssertNoCanary(Terminal);
        }

        [Test]
        public void LeavingAFileOut_LeavesItsSecretsOut_ASecretCantComeBackWithoutIt_AndASecretOrSearchCanBeLeftOutAlone()
        {
            ReceiverFiles("Here.yaml");
            PackageFile(true, Usual.Append(Entry(TransferEntryKind.Ntfy, "Ntfy.yaml", TransferApplyTestBase.PackageNtfy)).Append(Entry(TransferEntryKind.Search, "Zion.yaml", TransferApplyTestBase.PackageSearch))
                .Append(TransferTestBase.SmtpSecret()).Append(TransferTestBase.TopicSecret()).ToArray());
            string NtfyBefore = File.ReadAllText(Path.Join(Receiver, "Ntfy.yaml"));
            var Terminal = new MenuTerminal(Script(IntoImport, new object[]
            {
                L(Package_), L(PassphraseCanary), P("Email.yaml: included"), P("SECRET the SMTP password: not available"), P("SECRET ntfy's topic: included"),
                P("Search files: 2 of 2 included"), P("Zion.yaml: included"), P(W.Done), P(W.ShowPreview), P(W.ApplyChoice), Yes
            }, OutToExit));

            Assert.That(Run(Terminal, Receiver), Is.Zero);
            Assert.That(Terminal.Texts, Does.Contain("Info: " + F.ImportSecretNeedsItsFile(TransferSecretKind.SmtpPassword)));
            Assert.That(Terminal.MenusOf(W.ChooseWhatToImport).Last(), Is.EqualTo(new[]
            {
                "General.yaml: included", "Email.yaml: left out", "Ntfy.yaml: included", "Search files: 1 of 2 included",
                "SECRET the SMTP password: not available", "SECRET ntfy's topic: left out", W.ShowPreview, W.BackToExportAndImport
            }));
            Assert.That(File.ReadAllText(Path.Join(Receiver, "Email.yaml")), Is.EqualTo(TransferApplyTestBase.ReceiverEmail), "Email.yaml left out");
            Assert.That(Directory.GetFiles(Receiver).Any(F_ => Path.GetFileName(F_).StartsWith("Email.password.", StringComparison.Ordinal)), Is.False, "its password with it");
            Assert.That(File.ReadAllText(Path.Join(Receiver, "Ntfy.yaml")), Does.Contain(ReceiverTopicCanary).And.Not.Contain(TopicCanary), "the topic left out: this computer's kept");
            Assert.That(File.ReadAllText(Path.Join(Receiver, "Ntfy.yaml")), Is.Not.EqualTo(NtfyBefore), "Ntfy.yaml's settings imported");
            Assert.That(File.Exists(Path.Join(Receiver, "Zion.yaml")), Is.False, "the search left out");
            Assert.That(File.Exists(Path.Join(Receiver, "Trip.yaml")) && File.Exists(Path.Join(Receiver, "Here.yaml")), Is.True);
            AssertNoCanary(Terminal);
        }

        [Test]
        public void NoAtTheConfirmation_AndBack_WriteNothing_AndThePreviewCreatesNothing()
        {
            ReceiverFiles();
            PackageFile(false, Usual);
            Dictionary<string, string> Before = Snapshot(Receiver);
            var Terminal = new MenuTerminal(Script(IntoImport, new object[] { L(Package_), P(W.ShowPreview), P(W.ApplyChoice), No, P(W.ShowPreview), Esc, P(W.ShowPreview), P(W.BackToExportAndImport) }, OutToExit));

            Assert.That(Run(Terminal, Receiver), Is.Zero);
            Assert.That(Terminal.Texts, Does.Contain("Info: " + F.NothingImported));
            Assert.That(Terminal.MenusOf(W.PreviewHeading), Has.Count.EqualTo(3));
            Assert.That(Snapshot(Receiver), Is.EqualTo(Before), "no file, backup or lock");
        }

        [Test]
        public void TheEndOfTheInput_AtTheConfirmation_EndsTheConsole_WithNothingWritten()
        {
            ReceiverFiles();
            PackageFile(false, Usual);
            Dictionary<string, string> Before = Snapshot(Receiver);
            var Terminal = new MenuTerminal(Script(IntoImport, new object[] { L(Package_), P(W.ShowPreview), P(W.ApplyChoice), End }));

            Assert.That(Run(Terminal, Receiver), Is.Zero);
            Assert.That(Terminal.Texts.Last(), Is.EqualTo(InteractiveWording.InputEnded));
            Assert.That(Snapshot(Receiver), Is.EqualTo(Before));
        }

        [Test]
        public void AStalePreview_IsRefused_AndTheNextApplyIsOfAPreviewBuiltAgain()
        {
            ReceiverFiles();
            PackageFile(false, Usual);
            var Terminal = new MenuTerminal(Script(IntoImport, new object[]
            {
                L(Package_), P(W.ShowPreview), Do(() => File.AppendAllText(Path.Join(Receiver, "General.yaml"), "# changed meanwhile\n")), P(W.ApplyChoice), Yes, P(W.ShowPreview), P(W.ApplyChoice), Yes
            }, OutToExit));

            Assert.That(Run(Terminal, Receiver), Is.Zero);
            Assert.That(Terminal.Texts, Does.Contain("Error: " + TransferImportWording.Apply(TransferImportProblem.Stale).Message).And.Contain("Info: " + TransferImportWording.Applied));
            Assert.That(File.ReadAllText(Path.Join(Receiver, "Trip.yaml")), Is.EqualTo(TransferApplyTestBase.PackageSearch));
        }

        [Test]
        public void AHeldLock_IsRefused_NothingIsWritten_AndTheNextApplyIsOfANewPreview_NeverAReplay()
        {
            ReceiverFiles();
            PackageFile(false, Usual);
            FileStream? Held = null;
            Dictionary<string, string>? DuringRefusal = null;
            var Terminal = new MenuTerminal(Script(IntoImport, new object[]
            {
                L(Package_), P(W.ShowPreview), P(W.ApplyChoice), Do(() => Held = TransferApplyLock.TryAcquire(Receiver, out _)), Yes,
                Do(() => { Held!.Dispose(); DuringRefusal = Snapshot(Receiver); }), P(W.ShowPreview), P(W.ApplyChoice), Yes
            }, OutToExit));

            Assert.That(Run(Terminal, Receiver), Is.Zero);
            Assert.That(Terminal.Texts, Does.Contain("Error: " + TransferImportWording.Apply(TransferImportProblem.LockHeld).Message));
            Assert.That(Terminal.Texts, Does.Not.Contain("Error: " + TransferImportWording.Apply(TransferImportProblem.AlreadyUsed).Message), "a preview is never applied twice");
            Assert.That(DuringRefusal!.ContainsKey("Trip.yaml"), Is.False, "nothing written while refused");
            Assert.That(Terminal.Texts, Does.Contain("Info: " + TransferImportWording.Applied));
        }

        [TestCase("unsaved")]
        [TestCase("refresh")]
        [TestCase("monitoring")]
        public void ThisConsolesFacts_RefuseTheApply_BeforeItsLock(string Fact)
        {
            ReceiverFiles();
            PackageFile(false, Usual);
            Dictionary<string, string> Before = Snapshot(Receiver);
            InteractiveTransfer.Seams = new InteractiveTransferSeams
            {
                HasUnsavedChanges = () => Fact == "unsaved",
                IsRefreshing = () => Fact == "refresh",
                IsMonitoringStarting = Session => Fact == "monitoring"
            };
            var Terminal = new MenuTerminal(Script(IntoImport, new object[] { L(Package_), P(W.ShowPreview), P(W.ApplyChoice), Yes, P(W.BackToExportAndImport) }, OutToExit));

            Assert.That(Run(Terminal, Receiver), Is.Zero);
            TransferImportProblem Problem = Fact == "unsaved" ? TransferImportProblem.UnsavedChanges : Fact == "refresh" ? TransferImportProblem.RefreshRunning : TransferImportProblem.MonitoringStarting;
            Assert.That(Terminal.Texts, Does.Contain("Error: " + TransferImportWording.Apply(Problem).Message));
            Assert.That(Snapshot(Receiver), Is.EqualTo(Before), "nothing written, not even the lock's file");
        }

        [Test]
        public void TheConsolesFacts_AreItsOwn_NoMonitoringStarting_WithoutAMonitoring_AndAManualSearchsResultsAreNoReason()
        {
            var Terminal = new MenuTerminal();
            InteractiveSession Console_ = Session(Terminal, Receiver);

            TransferApplyHost Host = InteractiveTransfer.Host(Console_, new InteractiveTransferSeams());
            Assert.That(Host.HasUnsavedChanges() || Host.IsRefreshing() || Host.IsMonitoringStarting(), Is.False);
            Assert.That(InteractiveTransfer.MonitoringStarting(Console_), Is.False);
        }

        [Test]
        public void AFailureAfterTheFirstWrite_IsRolledBack_AndSaidInTheCoresWords()
        {
            ReceiverFiles("Here.yaml");
            PackageFile(false, Usual);
            Dictionary<string, string> Before = Snapshot(Receiver);
            TransferApply.Step = (Name, Path_) =>
            {
                if (Name == "verify")
                {
                    throw new IOException("injected");
                }
            };
            var Terminal = new MenuTerminal(Script(IntoImport, new object[] { L(Package_), P(W.ShowPreview), P(W.ApplyChoice), Yes }, OutToExit));

            Assert.That(Run(Terminal, Receiver), Is.Zero);
            Assert.That(Terminal.Texts, Does.Contain("Error: " + TransferImportWording.Apply(TransferImportProblem.FailedNothingChanged).Message));
            Assert.That(Terminal.Texts, Does.Not.Contain("Info: " + TransferImportWording.Applied).And.Not.Contain(F.ManualRecovery));
            Dictionary<string, string> After = Snapshot(Receiver);
            foreach (string Name in new[] { "General.yaml", "Email.yaml", "Ntfy.yaml", "Here.yaml" })
            {
                Assert.That(After[Name], Is.EqualTo(Before[Name]), Name + " is as it was");
            }
            Assert.That(After.ContainsKey("Trip.yaml"), Is.False, "the created search file was removed");
            AssertNoCanary(Terminal);
        }

        [Test]
        public void ARollbackThatFails_IsAManualRecovery_SaidFirst_ByNamesOnly()
        {
            ReceiverFiles();
            PackageFile(false, Usual);
            TransferApply.Step = (Name, Path_) =>
            {
                if (Name == "verify" || Name == "rollback:General.yaml")
                {
                    throw new IOException("injected " + Path_);
                }
            };
            var Terminal = new MenuTerminal(Script(IntoImport, new object[] { L(Package_), P(W.ShowPreview), P(W.ApplyChoice), Yes }, OutToExit));

            Assert.That(Run(Terminal, Receiver), Is.Zero);
            int Heading = Terminal.Written.FindIndex(Line => Line.Kind == "heading" && Line.Text == F.ManualRecovery);
            Assert.That(Heading, Is.GreaterThan(0), "the manual recovery is said first, as a heading");
            Assert.That(Terminal.Written[Heading + 1].Text, Does.StartWith("Error: The import failed, and not everything could be put back.").And.Contain("Not restored: General.yaml"));
            Assert.That(Terminal.AllText.Contains("injected") || Terminal.AllText.Contains(Receiver), Is.False, "no system message and no path");
            Assert.That(Terminal.Texts, Does.Not.Contain("Info: " + TransferImportWording.Applied));
        }

        [Test]
        public void AnApplyWithItsCleanupWarning_IsApplied_AndSaysTheWarning()
        {
            if (OperatingSystem.IsWindows())
            {
                Assert.Ignore("Linux and macOS only: the earlier secret file is made readable by others through its mode");
                return;
            }
            ReceiverFiles();
            PackageFile(true, Usual.Append(TransferTestBase.SmtpSecret()).ToArray());
            var Terminal = new MenuTerminal(Script(IntoImport, new object[] { L(Package_), L(PassphraseCanary), P(W.ShowPreview), P(W.ApplyChoice), Yes }, OutToExit));
            Assert.That(Run(Terminal, Receiver), Is.Zero);
            string First = Directory.GetFiles(Receiver).Single(F_ => Path.GetFileName(F_).StartsWith("Email.password.", StringComparison.Ordinal));
            File.SetUnixFileMode(First, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead);

            var Again = new MenuTerminal(Script(IntoImport, new object[] { L(Package_), L(PassphraseCanary), P(W.ShowPreview), P(W.ApplyChoice), Yes }, OutToExit));
            Assert.That(Run(Again, Receiver), Is.Zero);
            Assert.That(Again.Texts, Does.Contain("Info: " + TransferImportWording.Applied).And.Contain("Warning: " + TransferImportWording.CleanupWarning));
            Assert.That(File.Exists(First), Is.True, "the earlier file stays");
            AssertNoCanary(Again);
        }

        [Test]
        public void KeysAndTheEndOfTheInput_WhileTheApplyRuns_NeverCancelIt_AndTheConsoleEndsOnceItIsApplied()
        {
            ReceiverFiles();
            PackageFile(false, Usual);
            MenuTerminal Terminal = null!;
            Terminal = new MenuTerminal(Script(IntoImport, new object[] { L(Package_), P(W.ShowPreview), P(W.ApplyChoice), Yes, new Press(TerminalInputKind.Interrupt), new Press(TerminalInputKind.EndOfInput) }));
            HoldStepUntilPolled(Terminal, 2, Only: "apply");

            Assert.That(Run(Terminal, Receiver), Is.Zero);
            Assert.That(Terminal.Texts, Does.Contain(F.StillApplying).And.Contain(W.InputEndedDuring).And.Contain("Info: " + TransferImportWording.Applied));
            Assert.That(Terminal.Texts.Last(), Is.EqualTo(InteractiveWording.InputEnded));
            Assert.That(File.ReadAllText(Path.Join(Receiver, "Trip.yaml")), Is.EqualTo(TransferApplyTestBase.PackageSearch), "applied, never cancelled");
        }

        [Test]
        public void AStopSignal_WhileTheApplyRuns_IsAnsweredOnceItIsApplied()
        {
            ReceiverFiles();
            PackageFile(false, Usual);
            var Terminal = new MenuTerminal(Script(IntoImport, new object[] { L(Package_), P(W.ShowPreview), P(W.ApplyChoice), Yes }));
            HoldStepUntilPolled(Terminal, 2, Only: "apply", Meanwhile: () => AskToStop!());

            Assert.That(Run(Terminal, Receiver), Is.Zero);
            Assert.That(Terminal.Texts, Does.Contain(W.AskedToStopDuring).And.Contain("Info: " + TransferImportWording.Applied));
            Assert.That(Terminal.Texts.Last(), Is.EqualTo(InteractiveWording.AskedToStop));
        }

        [Test]
        public void AnOutputToTheGateRefuses_IsShownExcludedInTheCoresWords_AndTheRestIsApplied()
        {
            ReceiverFiles();
            PackageFile(false, Entry(TransferEntryKind.General, "General.yaml", "outputTo: Ntfy\nrefreshRidbDataDayInterval: 30\nautoRefresh: false\n"), Usual[2]);
            var Terminal = new MenuTerminal(Script(IntoImport, new object[] { L(Package_), P(W.ShowPreview), P(W.ApplyChoice), Yes }, OutToExit));

            Assert.That(Run(Terminal, Receiver), Is.Zero);
            Assert.That(Terminal.Texts.Any(T => T.StartsWith("  outputTo's change to Ntfy can't be applied", StringComparison.Ordinal)), Is.True);
            Assert.That(Terminal.Texts, Does.Contain("Info: " + TransferImportWording.Applied));
            Assert.That(File.ReadAllText(Path.Join(Receiver, "General.yaml")), Does.Contain("outputTo: Console"), "this computer's outputTo kept: never another one chosen");
        }

        [Test]
        public void APreviewThatCantBeApplied_OffersNoApply_AndSaysWhy_AndANoOpImportIsOneOfThem()
        {
            ReceiverFiles("trip.yaml");
            PackageFile(false, Usual);
            Dictionary<string, string> Before = Snapshot(Receiver);
            var Terminal = new MenuTerminal(Script(IntoImport, new object[] { L(Package_), P(W.ShowPreview), P(W.BackToExportAndImport) }, OutToExit));

            Assert.That(Run(Terminal, Receiver), Is.Zero);
            Assert.That(Terminal.MenusOf(W.PreviewHeading).Single(), Is.EqualTo(new[] { W.ChangeChoices, W.BackToExportAndImport }), "no Apply is offered");
            Assert.That(Terminal.Texts, Does.Contain(W.RefusalsHeading + ":").And.Contain("  " + TransferImportWording.Preview(TransferImportProblem.CaseOnlyConflict, "Trip.yaml").Message));
            Assert.That(Snapshot(Receiver), Is.EqualTo(Before));

            File.Delete(Path.Join(Receiver, "trip.yaml"));
            File.WriteAllText(Path.Join(Receiver, "Trip.yaml"), TransferApplyTestBase.PackageSearch);
            PackageFile(false, Usual[2]);
            var Same = new MenuTerminal(Script(IntoImport, new object[] { L(Package_), P(W.ShowPreview), P(W.BackToExportAndImport) }, OutToExit));
            Assert.That(Run(Same, Receiver), Is.Zero);
            Assert.That(Same.MenusOf(W.PreviewHeading).Single(), Is.EqualTo(new[] { W.ChangeChoices, W.BackToExportAndImport }));
            Assert.That(Same.Texts, Does.Contain("  " + TransferImportWording.Preview(TransferImportProblem.NothingToChange).Message), "nothing to change: nothing to apply");
        }

        [Test]
        public void AnOutputToChangeTheGateAccepts_IsShownAndApplied()
        {
            ReceiverFiles();
            PackageFile(false, Entry(TransferEntryKind.General, "General.yaml", "outputTo: HtmlFile\nrefreshRidbDataDayInterval: 30\nautoRefresh: false\n"));
            var Terminal = new MenuTerminal(Script(IntoImport, new object[] { L(Package_), P(W.ShowPreview), P(W.ApplyChoice), Yes }, OutToExit));

            Assert.That(Run(Terminal, Receiver), Is.Zero);
            Assert.That(Terminal.Texts, Does.Contain("  " + TransferImportWording.OutputToResult(OutputType.HtmlFile)));
            Assert.That(File.ReadAllText(Path.Join(Receiver, "General.yaml")), Does.Contain("outputTo: HtmlFile"));
        }

        [Test]
        public void ATopicThatOthersCouldRead_IsRefusedAlone_InTheCoresWords_AndTheRestIsApplied()
        {
            if (OperatingSystem.IsWindows())
            {
                Assert.Ignore("Linux and macOS only: the topic's rule is read from Ntfy.yaml's mode here");
                return;
            }
            ReceiverFiles();
            File.SetUnixFileMode(Path.Join(Receiver, "Ntfy.yaml"), UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead);
            PackageFile(true, Usual.Append(Entry(TransferEntryKind.Ntfy, "Ntfy.yaml", TransferApplyTestBase.PackageNtfy)).Append(TransferTestBase.TopicSecret()).ToArray());
            var Terminal = new MenuTerminal(Script(IntoImport, new object[] { L(Package_), L(PassphraseCanary), P(W.ShowPreview), P(W.ApplyChoice), Yes }, OutToExit));

            Assert.That(Run(Terminal, Receiver), Is.Zero);
            Assert.That(Terminal.Texts, Does.Contain("  " + TransferImportWording.SecretNotImported(TransferSecretKind.NtfyTopic, TransferImportSecretDecision.RefusedReadableByOthers)));
            Assert.That(Terminal.Texts, Does.Contain("Info: " + TransferImportWording.Applied));
            Assert.That(File.ReadAllText(Path.Join(Receiver, "Ntfy.yaml")), Does.Contain(ReceiverTopicCanary).And.Not.Contain(TopicCanary));
            AssertNoCanary(Terminal);
        }

        [Test]
        public void ThePreview_IsShownAPartAtATime_ItsControlCharactersReplaced()
        {
            ReceiverFiles();
            var Entries = new List<(TransferEntryKind, string, string)> { Usual[0] };
            for (int N = 1; N <= 30; N++)
            {
                Entries.Add(Entry(TransferEntryKind.Search, $"S{N:00}.yaml", "displayName: S" + N + "\n"));
            }
            PackageFile(false, Entries.ToArray());
            var Terminal = new MenuTerminal(Script(IntoImport, new object[] { L(Package_), P(W.ShowPreview), P(W.BackToExportAndImport) }, OutToExit));

            Assert.That(Run(Terminal, Receiver), Is.Zero);
            int Preview = Terminal.Written.FindIndex(Line => Line.Kind == "heading" && Line.Text == W.PreviewHeading);
            int Menu = Terminal.Written.FindLastIndex(Line => Line.Kind == "heading" && Line.Text == W.PreviewHeading);
            Assert.That(Terminal.Written.Skip(Preview).Take(Menu - Preview).Count(Line => Line.Kind == "continue"), Is.GreaterThanOrEqualTo(1), "Press Enter to continue. between its parts");
            Assert.That(Terminal.Written.Skip(Preview).Take(Menu - Preview).Count(Line => Line.Kind == "out" && System.Text.RegularExpressions.Regex.IsMatch(Line.Text, @"^  S\d\d\.yaml will be created\.$")), Is.EqualTo(30), "every sentence shown");
        }

        [Test]
        public void ANameWithAControlCharacter_IsShownWithItReplaced_AndNeverOffered()
        {
            if (OperatingSystem.IsWindows())
            {
                Assert.Ignore("Linux and macOS only: Windows names can't hold a control character");
                return;
            }
            SenderFiles();
            File.WriteAllText(Path.Join(Sender, "bad\u001b[2Jname.yaml"), "displayName: x\n");
            var Terminal = new MenuTerminal(Script(IntoExport, new object[] { P(W.BackToExportAndImport) }, OutToExit));

            Assert.That(Run(Terminal, Sender), Is.Zero);
            Assert.That(Terminal.AllText.Contains('\u001b'), Is.False, "no escape sequence of a file's name reaches the terminal");
            Assert.That(Terminal.Texts, Does.Contain("Warning: " + F.SearchNotOffered("bad\uFFFD[2Jname.yaml")));
        }

        [Test]
        public void ARoundTrip_ExportOnOneFolder_ImportIntoAnother_CarriesTheSecretsEncrypted_AndNeverShowsOne()
        {
            SenderFiles();
            ReceiverFiles();
            var Out_ = new MenuTerminal(Script(IntoExport, new object[] { P("SECRET the SMTP password: left out"), P(Continue), L(Package_), L(PassphraseCanary), L(PassphraseCanary), Yes }, OutToExit));
            Assert.That(Run(Out_, Sender), Is.Zero);
            var In = new MenuTerminal(Script(IntoImport, new object[] { L(Package_), L(PassphraseCanary), P(W.ShowPreview), P(W.ApplyChoice), Yes }, OutToExit));
            Assert.That(Run(In, Receiver), Is.Zero);

            Assert.That(File.ReadAllText(Path.Join(Receiver, "Trip.yaml")), Is.EqualTo(Trip));
            string PasswordFile = Directory.GetFiles(Receiver).Single(F_ => Path.GetFileName(F_).StartsWith("Email.password.", StringComparison.Ordinal));
            Assert.That(File.ReadAllText(PasswordFile), Is.EqualTo(SmtpCanary));
            Assert.That(File.ReadAllText(Path.Join(Receiver, "General.yaml")), Does.Contain("refreshRidbDataDayInterval: 30").And.Contain("2026-10-01T08:00:00.0000000Z").And.Contain("# the sender's settings"),
                "the sender's settings, this computer's lastRidbDataRefresh kept");
            AssertNoCanary(Out_);
            AssertNoCanary(In);
        }

        // ---- what the adapter reaches ----

        private static List<string> Reached() =>
            TransferIl.Members(typeof(InteractiveTransfer).Assembly.GetTypes().Where(T => T.Namespace == typeof(InteractiveTransfer).Namespace)).Select(TransferIl.Name).Distinct().ToList();

        [Test]
        public void TheAdapter_CallsTheCore_AndHasNoCryptographyYamlValidationWriterSecretFileBackupLockOrRollbackOfItsOwn()
        {
            List<string> Called = Reached();
            string[] Forbidden =
            {
                "System.Security.Cryptography.", "System.IO.", "System.Environment::", "System.Diagnostics.Process", "System.Console::", "System.ConsoleKey",
                "CampertronLibrary.function.Interactive.Monitoring.InteractiveMonitoringHost::.ctor", "CampertronLibrary.function.Forms.MonitoringController::.ctor",
                "CampertronLibrary.function.Transfer.TransferCrypto", "CampertronLibrary.function.Transfer.TransferPackageWriter", "CampertronLibrary.function.Transfer.TransferFormat",
                "CampertronLibrary.function.Transfer.TransferPackage::Create", "CampertronLibrary.function.Transfer.TransferExport::Build",
                "CampertronLibrary.function.Transfer.Apply.TransferApplyLock", "CampertronLibrary.function.Transfer.Apply.TransferBackupSet", "CampertronLibrary.function.Transfer.Apply.TransferProtection",
                "CampertronLibrary.function.Transfer.Apply.TransferImport::Build", "CampertronLibrary.function.Transfer.Apply.TransferPlan", "CampertronLibrary.function.Transfer.Files.TransferPackageFile::Write",
                "CampertronLibrary.function.Base.ConfigFileReplace", "CampertronLibrary.function.Base.ConfigEditSession", "CampertronLibrary.function.Base.YamlDocument",
                "CampertronLibrary.function.Base.Yaml::", "CampertronLibrary.function.Base.ConfigValidation", "CampertronLibrary.function.Base.SecretFile",
                "CampertronLibrary.function.Base.SmtpPassword", "CampertronLibrary.function.Base.NtfyToken", "CampertronLibrary.function.Base.ConfigFiles",
                "CampertronLibrary.function.Base.TestNotification", "CampertronLibrary.function.Base.NtfyPublisher", "CampertronLibrary.function.Base.CampsiteConfig",
                "CampertronLibrary.function.RecDotOrg.", "CampertronLibrary.function.WebAccess.", "CampertronLibrary.function.Forms.MonitoringController::Act",
                "CampertronLibrary.function.Forms.MonitoringController::PauseForRefresh", "CampertronLibrary.function.Forms.MonitoringController::Shutdown",
                "CampertronLibrary.function.Interactive.Monitoring.InteractiveMonitoring::", "CampertronLibrary.function.Interactive.Campgrounds.InteractiveCampgroundRefresh::Run",
                "CampertronLibrary.function.Interactive.Results.", "CampertronLibrary.function.Interactive.Searches.", "CampertronLibrary.function.Interactive.GuidedSetup."
            };
            Assert.That(Called.Where(C => Forbidden.Any(F_ => C.StartsWith(F_, StringComparison.Ordinal))), Is.Empty);
            foreach (string Core in new[]
            {
                "CampertronLibrary.function.Transfer.TransferExport::Offer", "CampertronLibrary.function.Transfer.Flow.TransferExportFlow::Export",
                "CampertronLibrary.function.Transfer.Flow.TransferExportChoices::Selection", "CampertronLibrary.function.Transfer.TransferPassphrase::Check",
                "CampertronLibrary.function.Transfer.Files.TransferPackageFile::CheckDestination", "CampertronLibrary.function.Transfer.Files.TransferPackageFile::CheckSource",
                "CampertronLibrary.function.Transfer.Files.TransferPackageFile::Read", "CampertronLibrary.function.Transfer.TransferPackageReader::Open",
                "CampertronLibrary.function.Transfer.TransferPackageReader::Unlock", "CampertronLibrary.function.Transfer.Flow.TransferImportSelection::Choices",
                "CampertronLibrary.function.Transfer.Apply.TransferImport::Preview", "CampertronLibrary.function.Transfer.Apply.TransferApply::Apply",
                "CampertronLibrary.function.Forms.MonitoringController::View"
            })
            {
                Assert.That(Called, Does.Contain(Core), "the scan sees the core it calls");
            }
        }

        [Test]
        public void TheAdapter_DefinesNoNameKindMemberOrLimitOfThePackage_AndNoEscapeSequence()
        {
            List<string> Literals = TransferIl.Literals(typeof(InteractiveTransfer).Assembly.GetTypes().Where(T => T.Namespace == typeof(InteractiveTransfer).Namespace));
            const BindingFlags Declared = BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            Literals.AddRange(typeof(InteractiveTransferWording).GetFields(Declared).Where(F_ => F_.IsLiteral && F_.FieldType == typeof(string)).Select(F_ => (string)F_.GetRawConstantValue()!));
            Assert.That(Literals, Has.Count.GreaterThan(40), "the scan sees the adapter's words");
            //a const string of another class (the core's shared words) is compiled into the IL where it is used: those are the
            //core's, written once there, and are left out here
            var Elsewhere = new HashSet<string>(typeof(InteractiveTransfer).Assembly.GetTypes().Where(T => T.Namespace != typeof(InteractiveTransfer).Namespace)
                .SelectMany(T => T.GetFields(Declared).Where(F_ => F_.IsLiteral && F_.FieldType == typeof(string)).Select(F_ => (string)F_.GetRawConstantValue()!)), StringComparer.Ordinal);
            Literals = Literals.Where(L_ => !Elsewhere.Contains(L_) || typeof(InteractiveTransferWording).GetFields(Declared).Any(F_ => F_.IsLiteral && (string?)F_.GetRawConstantValue() == L_)).ToList();
            foreach (string Never in new[]
            {
                "General.yaml", "Email.yaml", "Ntfy.yaml", "Web.yaml", "Web.password", "Web.keys", "Camp.History", "RecreationDotOrg", ".bak", ".tmp", "Campertron.transfer",
                "Email.password", "Ntfy.token", "lastRidbDataRefresh", "smtpPassword", "smtpPasswordFile", "tokenFile", "campertronSettingsPackage", "manifestSha256", "pbkdf2",
                "aes-256-gcm", "secret-smtp-password", "secret-ntfy-token", "secret-ntfy-topic", "600000", "600,000", "1048576", "1,048,576", "\u001b"
            })
            {
                Assert.That(Literals.Where(L_ => L_.Contains(Never, StringComparison.OrdinalIgnoreCase)), Is.Empty, Never);
            }
        }

        [Test]
        public void NoCommandLineExportsOrImports_AndTheSelfTestStaysOutOfTheHelpAndTheConsole()
        {
            foreach (string Arguments in new[] { "--export", "--import", "--transfer", "export", "import" })
            {
                Assert.That(ConsoleArguments.Parse(new[] { Arguments }).Command, Is.EqualTo(ConsoleCommand.Start), Arguments + " is not read: the start as it always was");
            }
            Assert.That(string.Join("\n", ConsoleArguments.HelpLines), Does.Not.Contain("export").IgnoreCase.And.Not.Contain("import").IgnoreCase.And.Not.Contain("transfer").IgnoreCase);
            Assert.That(Reached().Where(C => C.Contains("SelfTest", StringComparison.Ordinal)), Is.Empty, "the self-test is the command line's alone");
            Assert.That(InteractiveConsole.MainMenu().Select(Item => Item.Label).Count(L_ => L_.Contains("Export") || L_.Contains("Import")), Is.EqualTo(1));
        }
    }
}
