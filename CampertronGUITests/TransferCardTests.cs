using System.Reflection;
using System.Text;
using Avalonia;
using Avalonia.Automation;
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
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.RecDotOrg.api;
using CampertronLibrary.function.RecDotOrg.search;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Apply;
using CampertronLibrary.function.Transfer.Files;
using CampertronLibrary.function.Transfer.Flow;
using static CampertronGUITests.GuiTestHelpers;
using F = CampertronLibrary.function.Transfer.Flow.TransferFlowWording;
using W = Campertron.DesktopTransferWording;

namespace CampertronGUITests
{
    // Settings > System > Export and Import (v0.4.0's phase 18, D138; business-rules-gui §46) in the real window on the headless
    // platform: the desktop GUI's adapter of the shared transfer core. The file dialogs are the test's (the view's StorageProvider
    // dialogs are replaced after the card is shown; one test keeps the headless platform's own), the packages go to a folder
    // beside the settings folder, never into it. Every scenario carries canaries (the settings folder's plain-text SMTP password,
    // an ntfy topic, a passphrase) and searches the window for them. Recreation.gov, email and ntfy are the monitoring tests'
    // in-memory stand-ins (DesktopMonitoringTestBase): nothing reaches the network, and nothing may start a search or a send.
    public partial class TransferCardTests : DesktopMonitoringTestBase
    {
        private const string Topic = "cnryTopic18desktop";
        private const string Passphrase = "cnry-passphrase-18-desktop";
        private const string NtfyText = "enabled: true\nserver: https://ntfy.example.invalid\ntopic: " + Topic + "\n";
        private string Packages = null!;

        [SetUp]
        public void TransferSetUp()
        {
            Packages = Path.Join(Folders.Root, "Packages");
            Directory.CreateDirectory(Packages);
            Asked = 0;
            // the core's own no-op: a failed headless test skips this fixture's TearDown, so each test starts from it
            TransferApply.Step = (Name, Path_) => { };
        }

        [TearDown]
        public void TransferTearDown()
        {
            TransferApply.Step = (Name, Path_) => { };
        }

        // the settings and search files by content only (a rollback writes the earlier bytes back, with new times, and the safe
        // writer's rolling .bak and the backup set stay, by design)
        private Dictionary<string, string> Contents() => Directory.GetFiles(Folders.Config)
            .Where(F_ => !F_.EndsWith(".bak", StringComparison.Ordinal) && !Path.GetFileName(F_).StartsWith("RecreationDotOrg", StringComparison.Ordinal)
                && Path.GetFileName(F_) != TransferApplyLock.FileName)
            .ToDictionary(F_ => Path.GetFileName(F_), F_ => System.Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(F_))));

        // ---- the window and the card ----

        private (MainWindow Window, MainWindowViewModel ViewModel, TransferViewModel Card) Open(TransferSeams? Seams = null, RefreshSeams? Refresh = null, ResultsSeams? Results = null)
        {
            var (Window, ViewModel) = ShowWindow(Results, Refresh, Transfer: Seams);
            ShowSettingsTab(Window, MainWindow.SystemSettingsTabIndex);
            Settle(Window);
            return (Window, ViewModel, ViewModel.SystemSettings.Transfer!);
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

        private static void Ended(MainWindow Window, TransferViewModel Card)
        {
            WaitUntil(() => !Card.IsBusy, () => "the card's step ended: " + Card);
            Settle(Window);
        }

        // the test's file dialogs: a chosen file, or what the dialog gave instead; Asked counts them
        private int Asked;
        private void SaveTo(TransferViewModel Card, string FullPath) => Card.PickSave = () => { Asked++; return Task.FromResult(new TransferPick(TransferPickKind.Chosen, FullPath)); };
        private void SaveGives(TransferViewModel Card, TransferPickKind Kind) => Card.PickSave = () => { Asked++; return Task.FromResult(new TransferPick(Kind)); };
        private void OpenFrom(TransferViewModel Card, string FullPath) => Card.PickOpen = () => { Asked++; return Task.FromResult(new TransferPick(TransferPickKind.Chosen, FullPath)); };
        private void OpenGives(TransferViewModel Card, TransferPickKind Kind) => Card.PickOpen = () => { Asked++; return Task.FromResult(new TransferPick(Kind)); };

        private string Package(string Name = "Campertron settings.json") => Path.Join(Packages, Name);

        // every word the window shows or gives screen readers: texts, names, help texts, tool tips and editable texts but the
        // password boxes' (which hold what is typed only until it is used)
        private static List<string> Shown(Visual Root)
        {
            var Out = new List<string>();
            foreach (Visual V in Root.GetVisualDescendants())
            {
                switch (V)
                {
                    case TextBlock T:
                        Out.Add(T.Text ?? string.Empty);
                        break;
                    case TextBox Box when Box is not SecretTextBox:
                        Out.Add(Box.Text ?? string.Empty);
                        break;
                }
                if (V is Control C)
                {
                    Out.Add(AutomationProperties.GetName(C) ?? string.Empty);
                    Out.Add(AutomationProperties.GetHelpText(C) ?? string.Empty);
                    Out.Add(ToolTip.GetTip(C) as string ?? string.Empty);
                    if (C is ContentControl { Content: string Content })
                    {
                        Out.Add(Content);
                    }
                }
            }
            return Out;
        }

        private void AssertNothingSecretShown(MainWindow Window, TransferViewModel Card, params string[] More)
        {
            // the whole window: no canary anywhere (the password boxes' own text aside)
            string Everywhere = string.Join("\n", Shown(Window)) + "\n" + Card + "\n" + string.Join("\n", Card.Files.Concat(Card.Searches).Concat(Card.Secrets).Select(C => C.ToString()));
            foreach (string Canary in new[] { ResultsFolders.Sentinel, Topic, Passphrase }.Concat(More))
            {
                Assert.That(Everywhere, Does.Not.Contain(Canary), "a canary is shown");
            }
            // the card: no path (the window's other cards show the settings folder, as before), no raw package or YAML, no exception
            string All = string.Join("\n", Shown(CardView(Window)));
            Assert.That(All, Does.Not.Contain(Folders.Root).And.Not.Contain("campertronSettingsPackage").And.Not.Contain("smtpServer:").And.Not.Contain("Exception:")
                .And.Not.Contain("   at "));
        }

        private void WriteNtfy(string Text = NtfyText)
        {
            Folders.Write("Ntfy.yaml", Text);
            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(Folders.In("Ntfy.yaml"), UnixFileMode.UserRead | UnixFileMode.UserWrite);
            }
        }

        // the settings and search files of the settings folder, byte for byte (the database, the cache and the GUI's own files
        // are fingerprinted apart)
        private Dictionary<string, string> Settings() => Fingerprint(Folders.Config).Where(P => !P.Key.StartsWith("RecreationDotOrg", StringComparison.Ordinal))
            .ToDictionary(P => P.Key, P => P.Value);

        // a package the shared writer makes (plain, or encrypted with the passphrase)
        private static byte[] Made(bool Encrypted, params (TransferEntryKind Kind, string Name, string Text)[] Entries)
        {
            TransferPackage? Package_ = TransferPackage.Create("0.4.0-test", Entries, out TransferFailure? Failure);
            Assert.That(Failure, Is.Null, "the test's package");
            TransferWriteResult Written = Encrypted ? TransferPackageWriter.WriteEncrypted(Package_!, Passphrase) : TransferPackageWriter.WritePlain(Package_!);
            Assert.That(Written.Failure, Is.Null);
            return Written.Bytes!;
        }

        private const string GeneralConsole = "outputTo: Console\nrefreshRidbDataDayInterval: 30\nautoRefresh: false\n";
        private static (TransferEntryKind, string, string) General(string Text = GeneralConsole) => (TransferEntryKind.General, "General.yaml", Text);
        private static (TransferEntryKind, string, string) Email(string Text = "smtpServer: mail.example.invalid\nsmtpPort: 587\nsmtpUsername: camper\nsendToAddressList:\n  - camper@example.invalid\nsendFromAddress: camper@example.invalid\n") =>
            (TransferEntryKind.Email, "Email.yaml", Text);
        private static (TransferEntryKind, string, string) Search(string Name, string Text) => (TransferEntryKind.Search, Name, Text);
        private static (TransferEntryKind, string, string) SmtpSecret(string Value) => (TransferEntryKind.SecretSmtpPassword, "smtpPassword", Value);

        private string WritePackage(byte[] Bytes, string Name = "In.json")
        {
            string Path_ = Package(Name);
            File.WriteAllBytes(Path_, Bytes);
            return Path_;
        }

        // ---- the place and the boundaries ----

        // Settings > System holds the card after the campground data; no tab of its own (the top-level and Settings' rows are
        // unchanged); showing it reads and writes nothing, asks for no file dialog and reads no environment variable
        [AvaloniaTest]
        public void TheCard_IsInSettingsSystem_WithoutATabOfItsOwn_AndShowingItChangesNothing()
        {
            WriteNtfy();
            Dictionary<string, string> Before = Settings();
            var (Window, ViewModel, Card) = Open();

            Assert.That(Headers(Tabs(Window)), Is.EqualTo(AllTabs), "no top-level tab for the transfer");
            Assert.That(Headers(SettingsTabs(Window)), Is.EqualTo(SettingsTabHeaders));
            StackPanel Column = Named<SystemSettingsView>(Window, "SystemSettingsContent").FindControl<StackPanel>("SystemColumn")!;
            // (since v0.7.0's PR C, D197, the web interface's card follows it)
            Assert.That(Column.Children.OfType<Panel>().Select(P => P.Children.Single().Name), Is.EqualTo(new[] { "CurrentConfigurationContent", "CampgroundDataContent", "TransferContent", "WebInterfaceContent" }));
            Assert.That(CardView(Window).IsEffectivelyVisible, Is.True);
            Assert.That(InCard<TextBlock>(Window, "TransferHeading").Text, Is.EqualTo(W.Heading));
            Assert.That(InCard<TextBlock>(Window, "TransferDescription").Text, Is.EqualTo(W.Description));
            Assert.That((InCard<Button>(Window, "ExportSettingsButton").Content, InCard<Button>(Window, "ImportSettingsButton").Content), Is.EqualTo((W.ExportLabel, W.ImportLabel)));
            Assert.That(Card.Stage, Is.EqualTo(TransferStage.Start));
            // shown again, the window activated and left: nothing
            ShowSettingsTab(Window, MainWindow.CampertronSettingsTabIndex);
            ShowSettingsTab(Window, MainWindow.SystemSettingsTabIndex);
            Settle(Window);
            Assert.That(Asked, Is.Zero, "no file dialog opened by itself");
            Assert.That(Settings(), Is.EqualTo(Before), "nothing written");
            Assert.That(Directory.GetFileSystemEntries(Folders.Config).Select(Path.GetFileName), Has.None.StartWith("Campertron.transfer").And.None.StartWith("Email.password")
                .And.None.StartWith("Ntfy.token"), "no lock, backup or secret file");
            Assert.That(Directory.GetFileSystemEntries(Packages), Is.Empty);
            Assert.That(ViewModel.Monitoring!.Controller.View().Generation, Is.Zero, "nothing started");
            AssertNothingSecretShown(Window, Card);
            Window.Close();
        }

        // The card's code is an adapter of the shared transfer core: it calls the core's steps, and reaches no file, cryptography,
        // YAML editor, safe writer, lock, backup set, secret writer, environment variable, monitoring control, search, refresh,
        // test notification or web UI type itself (v0.4.0-settings-transfer.md §Interface parity)
        [Test]
        public void TheCardsCode_IsAnAdapterOfTheSharedCore_AndOwnsNoTransferRule()
        {
            Type[] Card = { typeof(TransferViewModel), typeof(TransferChoice), typeof(TransferPreviewPart), typeof(TransferPreviewLine), typeof(TransferView), typeof(DesktopTransferWording),
                typeof(TransferHostFacts), typeof(TransferSeams) };
            List<(Assembly? Assembly, string Member)> Called = ReferencedMembers(Card).ToList();
            List<string> Members = Called.Select(C => C.Member).Distinct().ToList();
            foreach (string Uses in new[]
            {
                "CampertronLibrary.function.Transfer.TransferExport::Offer",
                "CampertronLibrary.function.Transfer.Flow.TransferExportChoices::Selection",
                "CampertronLibrary.function.Transfer.Flow.TransferExportFlow::Export",
                "CampertronLibrary.function.Transfer.Files.TransferPackageFile::CheckDestination",
                "CampertronLibrary.function.Transfer.Files.TransferPackageFile::CheckSource",
                "CampertronLibrary.function.Transfer.Files.TransferPackageFile::Read",
                "CampertronLibrary.function.Transfer.TransferPackageReader::Open",
                "CampertronLibrary.function.Transfer.TransferPackageReader::Unlock",
                "CampertronLibrary.function.Transfer.TransferPassphrase::Check",
                "CampertronLibrary.function.Transfer.Flow.TransferImportSelection::Choices",
                "CampertronLibrary.function.Transfer.Apply.TransferImport::Preview",
                "CampertronLibrary.function.Transfer.Apply.TransferApply::Apply",
                "Avalonia.Platform.Storage.IStorageProvider::SaveFilePickerAsync",
                "Avalonia.Platform.Storage.IStorageProvider::OpenFilePickerAsync",
                "Avalonia.Platform.Storage.StorageProviderExtensions::TryGetLocalPath",
            })
            {
                Assert.That(Members, Does.Contain(Uses));
            }
            string[] Owns = { "System.IO.File::", "System.IO.FileStream", "System.IO.FileInfo", "System.IO.Directory::", "System.IO.StreamWriter", "System.Security.Cryptography.",
                "System.Text.Json.", "CampertronLibrary.function.Base.YamlDocument", "CampertronLibrary.function.Base.ConfigFileReplace", "CampertronLibrary.function.Base.SecretFile",
                "CampertronLibrary.function.Base.SmtpPassword", "CampertronLibrary.function.Base.NtfyToken", "System.Environment::GetEnvironmentVariable",
                "CampertronLibrary.function.Transfer.TransferPackageWriter", "CampertronLibrary.function.Transfer.TransferCrypto", "CampertronLibrary.function.Transfer.TransferFormat",
                "CampertronLibrary.function.Transfer.TransferExport::Build", "CampertronLibrary.function.Transfer.Apply.TransferApplyLock",
                "CampertronLibrary.function.Transfer.Apply.TransferBackupSet", "CampertronLibrary.function.Transfer.Apply.TransferProtection",
                "CampertronLibrary.function.Transfer.Apply.TransferApply::Step", "CampertronLibrary.function.Transfer.Files.TransferPackageFile::Write",
                "CampertronLibrary.function.Forms.MonitoringController", "CampertronLibrary.function.RecDotOrg", "CampertronLibrary.function.Base.TestNotification",
                "CampertronLibrary.function.Interactive", "Campertron.DesktopMonitoring", "Campertron.ViewModels.ResultsViewModel", "Campertron.ViewModels.CampgroundDataViewModel" };
            Assert.That(Members.Where(M => Owns.Any(M.StartsWith)), Is.Empty, "a rule, write, secret or operation of its own");
            Assert.That(Called.Select(C => C.Assembly?.GetName().Name).Distinct(), Has.None.EqualTo("CampertronWeb"), "no web adapter (phase 19)");
            // made and shown, it reads nothing: its constructor and the view's attach reach no step of the core
            const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            foreach (MethodBase Attach in typeof(TransferViewModel).GetConstructors(Any).Cast<MethodBase>().Concat(typeof(TransferView).GetConstructors(Any))
                .Append(typeof(TransferView).GetMethod("OnDataContextChanged", Any)!))
            {
                Assert.That(ReferencedMembers(Attach).Where(M => M.StartsWith("CampertronLibrary.function.Transfer", StringComparison.Ordinal)), Is.Empty, Attach.Name);
            }
            // since v0.4.0's phase 22b (D151) the card's Beam, an adapter of Beam's flow only: one type of its own (the address list's
            // row), and no member of the protocol core or the network layer reached (BeamBoundaryTests: by name, in every source)
            Assert.That(typeof(TransferViewModel).Assembly.GetTypes().Where(T => T.Name.Contains("Beam", StringComparison.OrdinalIgnoreCase)).Select(T => T.Name),
                Is.EqualTo(new[] { "BeamAddressOption" }), "the card's Beam is the flow's adapter");
            Assert.That(Members.Where(M => M.StartsWith("CampertronLibrary.function.Transfer.Beam.", StringComparison.Ordinal) && !M.StartsWith("CampertronLibrary.function.Transfer.Beam.Flow.", StringComparison.Ordinal)),
                Is.Empty, "the card reaches Beam only through its flow");

            // its own words name no allow-list, kind, file, key, limit or cipher, and no other host's place (the transfer core's and the
            // form layer's word constants it shows are theirs: the C# compiler copies them into its code; no other library constant,
            // such as a settings file's name, is exempt)
            var Shared = typeof(TransferFlowWording).Assembly.GetTypes()
                .Where(T => (T.Namespace ?? string.Empty).StartsWith("CampertronLibrary.function.Transfer", StringComparison.Ordinal) || T.Namespace == "CampertronLibrary.function.Forms")
                .SelectMany(T => T.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                .Where(F_ => F_.IsLiteral && F_.FieldType == typeof(string)).Select(F_ => (string)F_.GetRawConstantValue()!).ToHashSet(StringComparer.Ordinal);
            List<string> Own = CardLiterals(Card).Where(L => !Shared.Contains(L)).ToList();
            Assert.That(Own.Count, Is.GreaterThan(20), "the scan sees the card's words");
            foreach (string Rule in new[] { "General.yaml", "Email.yaml", "Ntfy.yaml", "Web.yaml", "Camp.History", "smtpPassword", "tokenFile", "topic:", "ntfyTopic", "secret-", "pbkdf2", "aes-",
                "600000", "600,000", "1048576", "65536", ".bak", "Campertron.transfer", "Results menu", "Results tab", "outputTo:" })
            {
                Assert.That(Own.Where(L => L.Contains(Rule, StringComparison.OrdinalIgnoreCase)), Is.Empty, Rule);
            }
        }

        // D139: the save dialog suggests the transfer core's shared name (TransferPackageFile.SuggestedFileName) through the card's
        // view model, and no type of the card holds a copy of the text
        [Test]
        public void TheSaveDialogsSuggestedName_IsTheSharedOne_NeverACopy()
        {
            Assert.That(TransferViewModel.SuggestedFileName, Is.EqualTo("Campertron settings.json"));
            Type[] Card = { typeof(TransferViewModel), typeof(TransferChoice), typeof(TransferPreviewPart), typeof(TransferPreviewLine), typeof(TransferView), typeof(DesktopTransferWording),
                typeof(TransferHostFacts), typeof(TransferSeams) };
            List<string> Members = ReferencedMembers(typeof(TransferViewModel)).Select(C => C.Member).ToList();
            Assert.That(Members, Does.Contain("CampertronLibrary.function.Transfer.Files.TransferPackageFile::SuggestedFileName"));
            Assert.That(ReferencedMembers(typeof(TransferView)).Select(C => C.Member), Does.Contain("Campertron.ViewModels.TransferViewModel::get_SuggestedFileName"), "the save dialog's name");
            Assert.That(CardLiterals(Card).Where(L => L.Contains("Campertron settings.json", StringComparison.Ordinal)), Is.Empty, "no copy of the shared name");
            Assert.That(typeof(DesktopTransferWording).GetField("SuggestedFileName"), Is.Null, "the desktop GUI's own suggested name is gone");
        }

        // ---- export ----

        // Export settings…: the saved folder's offer in the core's choices: every settings file and every offered search file
        // checked, every secret unchecked and apart; the topic is a secret; a secret only from an environment variable disabled
        // with the core's note, its value never read; a search file the name rules refuse said by name and not offered; a
        // settings file left out takes its secrets with it; nothing chosen is the core's refusal and opens no dialog
        [AvaloniaTest]
        public void Export_OffersTheSavedFiles_WithEverySecretLeftOut_AndTheCoresDependencies()
        {
            WriteNtfy();
            Folders.Write("Alpha.yaml", ResultsFolders.Search("First trip", true));
            Folders.Write("Bravo.yaml", ResultsFolders.Search("Second trip", false));
            Folders.Write("bad~name.yaml", ResultsFolders.Search("By hand", false));
            //the SMTP password only from the environment: Email.yaml without smtpPassword or smtpPasswordFile
            Folders.Write("Email.yaml", "smtpServer: smtp.example.com\nsmtpPort: 587\nsmtpUsername: someone\nsendToAddressList:\n  - someone@example.com\nsendFromAddress: someone@example.com\n");
            SmtpPassword.GetEnvironment = Name => Name == SmtpPassword.EnvironmentVariable ? "cnry-environment-value" : null;
            var (Window, _, Card) = Open();

            Press(Window, Card.ExportCommand);

            Assert.That(Card.Stage, Is.EqualTo(TransferStage.ExportChoices));
            Assert.That(Card.Files.Select(C => (C.Label, C.IsChecked)), Is.EqualTo(new[] { ("General.yaml", true), ("Email.yaml", true), ("Ntfy.yaml", true) }));
            Assert.That(Card.Searches.Select(C => (C.Label, C.IsChecked)), Is.EqualTo(new[] { ("Alpha.yaml", true), ("Bravo.yaml", true) }));
            Assert.That(Card.NotOffered, Is.EqualTo(new[] { F.SearchNotOffered("bad~name.yaml") }));
            Assert.That(Card.Secrets.Select(C => (C.Label, C.IsChecked, C.IsSecret)), Is.EqualTo(new[] { ("The SMTP password", false, true), ("Ntfy's access token", false, true), ("Ntfy's topic", false, true) }));
            TransferChoice Password = Card.Secrets[0];
            Assert.That(Password.IsEnabled, Is.False, "only an environment variable: not offered");
            Assert.That(Password.Note, Does.Contain("comes only from the environment variable CAMPERTRON_EMAIL_PASSWORD"));
            Assert.That(Password.HelpText, Is.EqualTo(Password.Note), "a disabled choice says why");
            Assert.That(Card.Secrets[1].IsEnabled, Is.False, "no token configured");
            Assert.That(Card.Secrets[2].IsEnabled, Is.True, "the topic is a secret, offered by its own choice");
            Assert.That(Card.PackageKindText, Is.EqualTo(F.PlainPackage));
            Assert.That(InCard<TextBlock>(Window, "ExportExplanationText").Text, Is.EqualTo(F.ExportExplanation));
            Assert.That(InCard<TextBlock>(Window, "NeverExportedText").Text, Is.EqualTo(F.NeverExported));
            Assert.That(AutomationProperties.GetName(CardView(Window).GetVisualDescendants().OfType<CheckBox>().First(B => B.Name == "TransferSecretBox")), Is.EqualTo("Secret: The SMTP password"));
            Assert.That(InCard<TextBlock>(Window, "TransferSecretsHeading").Text, Is.EqualTo(W.SecretsHeading));

            // the topic, then its file left out: the topic goes with it, and can't be chosen again until the file is
            Card.Secrets[2].IsChecked = true;
            Settle(Window);
            Assert.That((Card.IsEncrypted, Card.PackageKindText), Is.EqualTo((true, F.EncryptedPackage)));
            Card.Files[2].IsChecked = false;
            Settle(Window);
            Assert.That((Card.Secrets[2].IsChecked, Card.Secrets[2].IsEnabled, Card.IsEncrypted), Is.EqualTo((false, false, false)));
            Assert.That(Card.Secrets[2].Note, Is.EqualTo(TransferWording.ExportSecret(TransferProblem.ExportSecretWithoutFile, TransferSecretKind.NtfyTopic).Message));
            Card.Files[2].IsChecked = true;
            Settle(Window);
            Assert.That((Card.Secrets[2].IsChecked, Card.Secrets[2].IsEnabled), Is.EqualTo((false, true)), "chosen again only by its own choice");

            // nothing chosen: the core's sentence, and no dialog
            Press(Window, Card.LeaveAllSearchesOutCommand);
            foreach (TransferChoice File_ in Card.Files)
            {
                File_.IsChecked = false;
            }
            Settle(Window);
            Assert.That(Card.ChoicesProblem, Is.EqualTo(TransferWording.Export(TransferProblem.ExportNothingChosen).Message));
            SaveTo(Card, Package());
            Press(Window, Card.ChooseFileCommand);
            Assert.That((Asked, Card.Stage), Is.EqualTo((0, TransferStage.ExportChoices)));
            Press(Window, Card.IncludeAllSearchesCommand);
            Assert.That(Card.Searches.All(C => C.IsChecked), Is.True);
            Card.Files[0].IsChecked = true;
            Card.Files[1].IsChecked = true;
            Settle(Window);
            Press(Window, Card.ChooseFileCommand);
            Press(Window, Card.WriteCommand);
            Ended(Window, Card);
            Assert.That(Encoding.UTF8.GetString(File.ReadAllBytes(Package())), Does.Not.Contain("cnry-environment-value").And.Not.Contain("smtpPassword"),
                "the environment variable's value is never exported");
            AssertNothingSecretShown(Window, Card, "cnry-environment-value");
            Window.Close();
        }

        // A plain package: the dialog's file, the review (what it will hold, the core's words that it is readable), Write, and the
        // core's result; the package is the core's, read back by the shared reader; no secret in it; the settings folder untouched
        [AvaloniaTest]
        public void Export_APlainPackage_IsTheCoresVerifiedFile_WithoutASecret_AndTheFolderIsUnchanged()
        {
            WriteNtfy();
            Folders.Write("Alpha.yaml", ResultsFolders.Search("First trip", true));
            Dictionary<string, string> Before = Settings();
            var (Window, ViewModel, Card) = Open();
            Press(Window, Card.ExportCommand);
            SaveTo(Card, Package());
            Press(Window, Card.ChooseFileCommand);

            Assert.That(Card.Stage, Is.EqualTo(TransferStage.ExportReview));
            Assert.That(Card.ReviewNames, Is.EqualTo(new[] { "General.yaml", "Email.yaml", "Ntfy.yaml", "Alpha.yaml" }));
            Assert.That(Card.HasReviewSecrets, Is.False);
            Assert.That(Card.DestinationText, Is.EqualTo(W.WillWriteTo("Campertron settings.json")));
            Assert.That(InCard<StackPanel>(Window, "PassphrasePanel").IsEffectivelyVisible, Is.False, "no passphrase for a plain package");
            Assert.That(File.Exists(Package()), Is.False, "nothing written before Write");
            Press(Window, Card.WriteCommand);
            Ended(Window, Card);

            Assert.That(Card.Stage, Is.EqualTo(TransferStage.ExportResult));
            Assert.That((Card.ResultText, Card.ResultSeverity), Is.EqualTo((F.Exported(4, false, 0), MessageSeverity.Info)));
            Assert.That(InCard<TextBlock>(Window, "TransferResultText").Text, Is.EqualTo(F.Exported(4, false, 0)));
            byte[] Bytes = File.ReadAllBytes(Package());
            TransferReadResult Read = TransferPackageReader.Open(Bytes);
            Assert.That(Read.Package!.Encrypted, Is.False);
            Assert.That(Read.Package.Entries.Select(E => E.Name), Is.EqualTo(new[] { "General.yaml", "Email.yaml", "Ntfy.yaml", "Alpha.yaml" }));
            string Text = Encoding.UTF8.GetString(Bytes);
            Assert.That(Text, Does.Not.Contain(ResultsFolders.Sentinel).And.Not.Contain(Topic).And.Not.Contain("Web.yaml").And.Not.Contain("Camp.History"));
            if (!OperatingSystem.IsWindows())
            {
                Assert.That(File.GetUnixFileMode(Package()), Is.EqualTo(UnixFileMode.UserRead | UnixFileMode.UserWrite), "the core's owner-only package");
            }
            Assert.That(Settings(), Is.EqualTo(Before), "the settings folder is not written");
            Assert.That(Directory.GetFiles(Packages).Select(Path.GetFileName), Is.EqualTo(new[] { "Campertron settings.json" }), "no temporary file left");
            Assert.That(ViewModel.Monitoring!.Controller.View().Generation, Is.Zero);
            Assert.That((Requested.Count, Emails.Count, Published.Count), Is.EqualTo((0, 0, 0)), "no search and no send");
            AssertNothingSecretShown(Window, Card);
            Press(Window, Card.DoneCommand);
            Assert.That(Card.Stage, Is.EqualTo(TransferStage.Start));
            Window.Close();
        }

        // An encrypted package: a chosen secret asks for the passphrase twice in masked password boxes (their value never given to
        // screen readers); two that differ, or one the core's rules refuse, keep the user on the review with the core's sentence
        // and both boxes empty; the package then holds the secret, and only the passphrase opens it; the passphrase is never shown
        // or kept, and the secret's value is in no word of the window
        [AvaloniaTest]
        public void Export_AnEncryptedPackage_AsksThePassphraseTwice_AndKeepsTheSecretOutOfEveryWord()
        {
            WriteNtfy();
            var (Window, _, Card) = Open();
            Press(Window, Card.ExportCommand);
            Card.Secrets[0].IsChecked = true;
            Card.Secrets[2].IsChecked = true;
            Settle(Window);
            SaveTo(Card, Package("Secret.json"));
            Press(Window, Card.ChooseFileCommand);
            Assert.That(Card.ReviewSecrets, Is.EqualTo(new[] { "The SMTP password", "Ntfy's topic" }));
            SecretTextBox First = InCard<SecretTextBox>(Window, "PassphraseBox");
            SecretTextBox Again = InCard<SecretTextBox>(Window, "PassphraseAgainBox");
            Assert.That((First.IsEffectivelyVisible, Again.IsEffectivelyVisible), Is.EqualTo((true, true)));
            Assert.That((First.PasswordChar, Again.PasswordChar), Is.EqualTo(('\u2022', '\u2022')));
            Assert.That((First.MaxLength, Again.MaxLength), Is.EqualTo((0, 0)), "no limit of the view's own: the core's passphrase rules judge what is typed");
            Assert.That((First.RevealPassword, First.ContextMenu), Is.EqualTo((false, (ContextMenu?)null)), "no reveal and no menu of its own");
            Assert.That((AutomationProperties.GetName(First), AutomationProperties.GetName(Again)), Is.EqualTo((W.PassphraseLabel, W.PassphraseAgainLabel)));

            First.Text = Passphrase;
            Again.Text = Passphrase + "x";
            Settle(Window);
            Assert.That(((IValueProvider)ControlAutomationPeer.CreatePeerForElement(First)).Value, Is.EqualTo(new string('•', Passphrase.Length)), "only the mask");
            First.SelectAll();
            Assert.That((First.CanCopy, First.CanCut), Is.EqualTo((false, false)), "a masked box gives nothing to the clipboard");
            Press(Window, Card.WriteCommand);
            Assert.That((Card.Stage, Card.Problem), Is.EqualTo((TransferStage.ExportReview, F.PassphrasesDiffer)));
            Assert.That((First.Text, Again.Text, Card.Passphrase, Card.PassphraseAgain), Is.EqualTo((string.Empty, string.Empty, string.Empty, string.Empty)));
            Assert.That(File.Exists(Package("Secret.json")), Is.False);
            First.Text = "short";
            Again.Text = "short";
            Settle(Window);
            Press(Window, Card.WriteCommand);
            Assert.That(Card.Problem, Is.EqualTo(TransferPassphrase.Check("short")!.Message));
            Assert.That(File.Exists(Package("Secret.json")), Is.False);

            First.Text = Passphrase;
            Again.Text = Passphrase;
            Settle(Window);
            Press(Window, Card.WriteCommand);
            Ended(Window, Card);
            Assert.That(Card.ResultText, Is.EqualTo(F.Exported(3, true, 2)));
            Assert.That((First.Text, Card.Passphrase, Card.PassphraseAgain), Is.EqualTo((string.Empty, string.Empty, string.Empty)), "nothing of the passphrase is kept");
            byte[] Bytes = File.ReadAllBytes(Package("Secret.json"));
            Assert.That(Encoding.UTF8.GetString(Bytes), Does.Not.Contain(ResultsFolders.Sentinel).And.Not.Contain(Topic).And.Not.Contain(Passphrase));
            TransferReadResult Opened = TransferPackageReader.Open(Bytes);
            Assert.That(TransferPackageReader.Unlock(Opened.Locked!, Passphrase + "?").Failure!.Problem, Is.EqualTo(TransferProblem.WrongPassphraseOrChanged));
            TransferPackage Unlocked = TransferPackageReader.Unlock(Opened.Locked!, Passphrase).Package!;
            Assert.That(Unlocked.Entries.Where(E => E.IsSecret).Select(E => (E.Kind, E.Text)),
                Is.EqualTo(new[] { (TransferEntryKind.SecretSmtpPassword, ResultsFolders.Sentinel), (TransferEntryKind.SecretNtfyTopic, Topic) }));
            AssertNothingSecretShown(Window, Card);
            Window.Close();
        }

        // An existing file at the dialog's choice: the core's sentence that a file is there, Replace unchecked (No by default) and
        // Write unavailable with its reason; nothing is replaced until Replace is checked
        [AvaloniaTest]
        public void Export_AnExistingFile_IsReplacedOnlyAfterReplaceIsChecked()
        {
            File.WriteAllText(Package(), "the user's own file");
            var (Window, _, Card) = Open();
            Press(Window, Card.ExportCommand);
            SaveTo(Card, Package());
            Press(Window, Card.ChooseFileCommand);

            Assert.That((Card.DestinationExists, Card.ReplaceConfirmed, Card.ShowsReplaceNeeded), Is.EqualTo((true, false, true)));
            Assert.That(InCard<TextBlock>(Window, "ExistsText").Text, Is.EqualTo(TransferFileWording.Failure(TransferFileProblem.Exists).Message));
            Assert.That(SeverityOf(InCard<TextBlock>(Window, "ExistsText")), Is.EqualTo("Warning"));
            Assert.That(InCard<CheckBox>(Window, "ReplaceExistingBox").IsChecked, Is.False);
            Assert.That(Card.WriteCommand.CanExecute(null), Is.False);
            Assert.That(InCard<Button>(Window, "WriteButton").IsEffectivelyEnabled, Is.False);
            Assert.That(InCard<TextBlock>(Window, "ReplaceNeededText").IsEffectivelyVisible, Is.True, "the disabled Write says why");
            Card.WriteCommand.Execute(null);
            Assert.That(File.ReadAllText(Package()), Is.EqualTo("the user's own file"));

            InCard<CheckBox>(Window, "ReplaceExistingBox").IsChecked = true;
            Settle(Window);
            Press(Window, Card.WriteCommand);
            Ended(Window, Card);
            Assert.That(Card.ResultSeverity, Is.EqualTo(MessageSeverity.Info));
            Assert.That(TransferPackageReader.Open(File.ReadAllBytes(Package())).Package, Is.Not.Null, "replaced by the package");
            Window.Close();
        }

        // The core's refusals of the dialog's file (the settings folder; a link) and a dialog cancelled, not available or of a file
        // not on this computer: each in fixed words, and nothing written
        [AvaloniaTest]
        public void Export_TheDialogsFile_IsJudgedByTheCore_AndACancelledOrMissingDialogChangesNothing()
        {
            Dictionary<string, string> Before = Settings();
            var (Window, _, Card) = Open();
            Press(Window, Card.ExportCommand);

            SaveGives(Card, TransferPickKind.Cancelled);
            Press(Window, Card.ChooseFileCommand);
            Assert.That((Card.Stage, Card.Problem), Is.EqualTo((TransferStage.ExportChoices, (string?)null)), "a cancelled dialog changes nothing");
            SaveGives(Card, TransferPickKind.Unavailable);
            Press(Window, Card.ChooseFileCommand);
            Assert.That(Card.Problem, Is.EqualTo(W.PickerUnavailable));
            SaveGives(Card, TransferPickKind.NotLocal);
            Press(Window, Card.ChooseFileCommand);
            Assert.That(Card.Problem, Is.EqualTo(W.NotLocal));
            SaveTo(Card, Folders.In("Inside.json"));
            Press(Window, Card.ChooseFileCommand);
            Assert.That(Card.Problem, Is.EqualTo(TransferFileWording.Failure(TransferFileProblem.InSettingsFolder).Message));
            Assert.That(SeverityOf(InCard<TextBlock>(Window, "TransferProblemText")), Is.EqualTo("Error"));
            if (!OperatingSystem.IsWindows())
            {
                File.WriteAllText(Package("Target.json"), "target");
                File.CreateSymbolicLink(Package("Link.json"), Package("Target.json"));
                SaveTo(Card, Package("Link.json"));
                Press(Window, Card.ChooseFileCommand);
                Assert.That(Card.Problem, Is.EqualTo(TransferFileWording.Failure(TransferFileProblem.NotARegularFile).Message));
                Assert.That(File.ReadAllText(Package("Target.json")), Is.EqualTo("target"));
            }
            Assert.That(Card.Stage, Is.EqualTo(TransferStage.ExportChoices));
            // no dialog of the view's own for this test: the headless platform's StorageProvider, which can't save
            Card.PickSave = null;
            Press(Window, Card.ChooseFileCommand);
            Assert.That(Card.Problem, Is.EqualTo(W.PickerUnavailable));
            Assert.That(Settings(), Is.EqualTo(Before));
            Assert.That(Directory.GetFiles(Folders.Config, "*.json"), Is.Empty);
            AssertNothingSecretShown(Window, Card);
            Window.Close();
        }

        // the headless platform's own StorageProvider through the view: no save or open dialog there, said in fixed words
        [AvaloniaTest]
        public void TheViewsOwnDialogs_WhereThePlatformGivesNone_AreSaidSafely()
        {
            var (Window, _, Card) = Open();
            Assert.That(Card.PickSave, Is.Not.Null, "the view gives its dialogs");
            TransferPick Save = Card.PickSave!().GetAwaiter().GetResult();
            TransferPick Opened = Card.PickOpen!().GetAwaiter().GetResult();
            IStorageProviderFacts(Window, out bool CanSave, out bool CanOpen);
            Assert.That(Save.Kind, Is.EqualTo(CanSave ? TransferPickKind.Cancelled : TransferPickKind.Unavailable).Or.EqualTo(TransferPickKind.Unavailable));
            Assert.That(Opened.Kind, Is.EqualTo(CanOpen ? TransferPickKind.Cancelled : TransferPickKind.Unavailable).Or.EqualTo(TransferPickKind.Unavailable));
            Press(Window, Card.ImportCommand);
            Assert.That(Card.Stage, Is.EqualTo(TransferStage.Start));
            Assert.That(Card.Notice, Is.Null.Or.EqualTo(W.PickerUnavailable));
            Window.Close();
        }

        private static void IStorageProviderFacts(MainWindow Window, out bool CanSave, out bool CanOpen)
        {
            Avalonia.Platform.Storage.IStorageProvider? Provider = TopLevel.GetTopLevel(Window)?.StorageProvider;
            CanSave = Provider?.CanSave ?? false;
            CanOpen = Provider?.CanOpen ?? false;
        }

        // Cancel (and Escape) before the write: nothing is written, and nothing of the workflow is kept; an unsaved change of an
        // editor refuses the export at its start and again at the write, in the core's words
        [AvaloniaTest]
        public void Export_CancelWritesNothing_AndAnUnsavedChangeRefusesIt()
        {
            WriteNtfy();
            var (Window, ViewModel, Card) = Open();
            Press(Window, Card.ExportCommand);
            Card.Secrets[2].IsChecked = true;
            SaveTo(Card, Package());
            Press(Window, Card.ChooseFileCommand);
            InCard<SecretTextBox>(Window, "PassphraseBox").Text = Passphrase;
            Settle(Window);
            InCard<TextBlock>(Window, "TransferStepHeading").Focus();
            Window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            Settle(Window);
            Assert.That((Card.Stage, Card.Passphrase, Card.Files.Count), Is.EqualTo((TransferStage.Start, string.Empty, 0)), "Escape cancels and keeps nothing");
            Assert.That(File.Exists(Package()), Is.False);

            // an unsaved change in Settings > Campertron
            ViewModel.Settings!.General.RefreshInterval.Text = "12";
            Settle(Window);
            Press(Window, Card.ExportCommand);
            Assert.That((Card.Stage, Card.Notice), Is.EqualTo((TransferStage.Start, F.ExportUnsaved)));
            Assert.That(SeverityOf(InCard<TextBlock>(Window, "TransferNoticeText")), Is.EqualTo("Error"));
            ViewModel.Settings.General.RevertCommand.Execute(null);
            Settle(Window);
            // and one made after the choices, before the write
            Press(Window, Card.ExportCommand);
            Press(Window, Card.ChooseFileCommand);
            ViewModel.Settings.General.RefreshInterval.Text = "13";
            Settle(Window);
            Press(Window, Card.WriteCommand);
            Assert.That((Card.Stage, Card.Problem), Is.EqualTo((TransferStage.ExportReview, F.ExportUnsaved)));
            Assert.That(File.Exists(Package()), Is.False, "the unsaved change is never exported");
            Press(Window, Card.CancelCommand);
            Assert.That(Card.Stage, Is.EqualTo(TransferStage.Start));
            Window.Close();
        }

        // ---- import ----

        private const string ImportedSearch = "displayName: Imported trip\ncampgroundID: '" + RunProbe.CampgroundId + "'\nautoRun: false\nsearchBy: DaysOut\nsearchValue: 10\n";

        // the card at the import's choices, from a package file the test wrote (a passphrase opens an encrypted one)
        private void ImportFrom(MainWindow Window, TransferViewModel Card, byte[] Bytes, string? Typed = null)
        {
            OpenFrom(Card, WritePackage(Bytes));
            Press(Window, Card.ImportCommand);
            Ended(Window, Card);
            if (Typed != null)
            {
                Assert.That(Card.Stage, Is.EqualTo(TransferStage.ImportPassphrase));
                InCard<SecretTextBox>(Window, "ImportPassphraseBox").Text = Typed;
                Settle(Window);
                Press(Window, Card.UnlockCommand);
                Ended(Window, Card);
            }
        }

        private static void Preview(MainWindow Window, TransferViewModel Card)
        {
            Press(Window, Card.ShowPreviewCommand);
            Ended(Window, Card);
            Assert.That(Card.Stage, Is.EqualTo(TransferStage.ImportPreview));
        }

        private static void Apply(MainWindow Window, TransferViewModel Card)
        {
            Press(Window, Card.ApplyCommand);
            Assert.That(Card.IsConfirmingApply, Is.True);
            Press(Window, Card.ApplyNowCommand);
            Ended(Window, Card);
        }

        private static IReadOnlyList<string> Part(TransferViewModel Card, string Heading) => Card.PreviewParts.SingleOrDefault(P => P.Heading == Heading)?.Lines ?? Array.Empty<string>();

        // A plain package: every entry chosen at first; the core's preview, part by part; Apply the import… asks first (Don't apply
        // has the focus), Apply now applies the preview shown; the result in the core's words; this computer's other search
        // files and its own password stay; nothing starts
        [AvaloniaTest]
        public void Import_APlainPackage_IsPreviewedAppliedOnConfirmation_AndKeepsWhatItDoesNotHold()
        {
            Folders.Write("Alpha.yaml", ResultsFolders.Search("First trip", true));
            string Alpha = File.ReadAllText(Folders.In("Alpha.yaml"));
            // Camp.History, the campground data and the cache are never read, written or re-armed by an import
            Directory.CreateDirectory(Folders.In("Camp.History"));
            File.WriteAllText(Path.Join(Folders.In("Camp.History"), "marker"), "kept");
            var (Window, ViewModel, Card) = Open();
            Dictionary<string, string> History = Fingerprint(Folders.In("Camp.History"));
            Dictionary<string, string> Cache = Fingerprint(Folders.Cache);
            string Database = System.Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(Folders.In("RecreationDotOrg.db"))));
            int Reads = ViewModel.SystemSettings.CampgroundData!.Reads;
            ImportFrom(Window, Card, Made(false, General(), Email(), Search("Imported.yaml", ImportedSearch)));

            Assert.That(Card.Stage, Is.EqualTo(TransferStage.ImportChoices));
            Assert.That(Card.PackageText, Does.StartWith("This settings package was made by Campertron 0.4.0-test (package format 1).").And.Contain("It is not encrypted"));
            Assert.That(Card.HoldsText, Is.EqualTo(F.Holds(2, 1, 0)));
            Assert.That(Card.Files.Select(C => (C.Label, C.IsChecked)), Is.EqualTo(new[] { ("General.yaml", true), ("Email.yaml", true) }));
            Assert.That(Card.Searches.Select(C => (C.Label, C.IsChecked)), Is.EqualTo(new[] { ("Imported.yaml", true) }));
            Assert.That(Card.HasSecrets, Is.False);
            Preview(Window, Card);
            Assert.That(Part(Card, W.FilesPart), Does.Contain(TransferImportWording.Replaced("General.yaml")).And.Contain(TransferImportWording.Created("Imported.yaml"))
                .And.Contain(TransferImportWording.OthersNotTouched));
            Assert.That(Part(Card, W.KeptPart), Does.Contain(TransferImportWording.Kept("Email.yaml", "smtpPassword")));
            Assert.That(Part(Card, W.OutputToPart), Does.Contain(TransferImportWording.OutputToResult(OutputType.Console)));
            Assert.That(Part(Card, W.BackupPart), Is.EqualTo(new[] { TransferImportWording.BackupWords }));
            Assert.That(Part(Card, W.AfterPart), Is.EqualTo(TransferImportWording.RestartWords));
            Assert.That(Card.PreviewParts.Select(P => P.Heading), Is.EqualTo(Card.PreviewParts.Select(P => P.Heading).OrderBy(H => Array.IndexOf(new[]
                { W.PackageHeading, W.FilesPart, W.KeptPart, W.SecretsPart, W.OutputToPart, W.WarningsPart, W.RefusalsPart, W.BackupPart, W.AfterPart }, H))), "the core's order");
            Assert.That(Card.CanApply, Is.True);
            Dictionary<string, string> Before = Settings();

            Press(Window, Card.ApplyCommand);
            Assert.That(Card.IsConfirmingApply, Is.True);
            Assert.That((Window.FocusManager?.GetFocusedElement() as Control)?.Name, Is.EqualTo("DontApplyButton"), "No first");
            Assert.That(Settings(), Is.EqualTo(Before), "nothing written by the question");
            Press(Window, Card.DontApplyCommand);
            Assert.That((Card.IsConfirmingApply, Card.Stage), Is.EqualTo((false, TransferStage.ImportPreview)));
            Assert.That(Settings(), Is.EqualTo(Before));
            Apply(Window, Card);

            Assert.That(Card.Stage, Is.EqualTo(TransferStage.ImportResult));
            Assert.That(Card.LastApply!.Outcome, Is.EqualTo(TransferApplyOutcome.Applied), Card.LastApply.Failure?.ToString());
            Assert.That((Card.ResultText, Card.ResultSeverity, Card.IsManualRecovery), Is.EqualTo((TransferImportWording.Applied, MessageSeverity.Info, false)));
            Assert.That(Card.ResultNotes, Is.EqualTo(TransferImportWording.RestartWords));
            Assert.That(File.ReadAllText(Folders.In("Imported.yaml")), Is.EqualTo(ImportedSearch));
            Assert.That(File.ReadAllText(Folders.In("Alpha.yaml")), Is.EqualTo(Alpha), "this computer's other search file stays");
            Assert.That(File.ReadAllText(Folders.In("General.yaml")), Does.Contain("outputTo: Console"));
            Assert.That(File.ReadAllText(Folders.In("Email.yaml")), Does.Contain("smtpPassword: " + ResultsFolders.Sentinel), "this computer's own password is kept");
            Assert.That(File.Exists(Folders.In("Web.yaml")), Is.False);
            Assert.That((Fingerprint(Folders.In("Camp.History")), Fingerprint(Folders.Cache)), Is.EqualTo((History, Cache)), "Camp.History and the cache untouched");
            Assert.That(System.Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(Folders.In("RecreationDotOrg.db")))), Is.EqualTo(Database), "the campground data untouched");
            Assert.That(ViewModel.SystemSettings.CampgroundData!.Reads, Is.GreaterThan(Reads), "Settings > System shows the files as they are now");
            Assert.That(ViewModel.Monitoring!.Controller.View().Generation, Is.Zero, "no monitoring started");
            Assert.That((Requested.Count, Emails.Count, Published.Count), Is.EqualTo((0, 0, 0)), "no search, no send");
            Assert.That((ViewModel.Results!.IsRunning, ViewModel.SystemSettings.CampgroundData!.IsRunning), Is.EqualTo((false, false)), "no search or refresh started");
            Assert.That(Card.ApplyNowCommand.CanExecute(null), Is.False, "the preview was applied once");
            AssertNothingSecretShown(Window, Card);
            Window.Close();
        }

        // An encrypted package: the passphrase in a password box; a wrong one and a changed package are the core's one sentence;
        // every carried secret is chosen at first, and leaving its settings file out takes it out too (disabled, with the core's
        // note); imported, the password goes to Campertron's new owner-only file and nothing of it is shown
        [AvaloniaTest]
        public void Import_AnEncryptedPackage_OneSentenceForAWrongPassphraseOrAChange_AndItsSecretFollowsItsFile()
        {
            const string Imported = "cnry-imported-password-18";
            byte[] Bytes = Made(true, General(), Email(), SmtpSecret(Imported));
            var (Window, _, Card) = Open();
            ImportFrom(Window, Card, Bytes, Passphrase + "?");
            string WrongOrChanged = TransferWording.Package(TransferProblem.WrongPassphraseOrChanged).Message;
            Assert.That((Card.Stage, Card.Problem), Is.EqualTo((TransferStage.ImportPassphrase, WrongOrChanged)));
            Assert.That(Card.ImportPassphrase, Is.Empty, "not kept");
            Assert.That(InCard<TextBlock>(Window, "EncryptedPackageText").Text, Is.EqualTo(F.Encrypted));
            Press(Window, Card.CancelCommand);

            // a changed ciphertext, with the right passphrase: the same sentence
            var Changed = System.Text.Json.Nodes.JsonNode.Parse(Bytes)!.AsObject();
            string Cipher = (string)Changed["ciphertext"]!;
            Changed["ciphertext"] = (Cipher[0] == 'A' ? "B" : "A") + Cipher.Substring(1);
            ImportFrom(Window, Card, Encoding.UTF8.GetBytes(Changed.ToJsonString()), Passphrase);
            Assert.That((Card.Stage, Card.Problem), Is.EqualTo((TransferStage.ImportPassphrase, WrongOrChanged)));
            Press(Window, Card.CancelCommand);

            ImportFrom(Window, Card, Bytes, Passphrase);
            Assert.That(Card.Stage, Is.EqualTo(TransferStage.ImportChoices));
            Assert.That(Card.PackageText, Does.EndWith("It was encrypted with a passphrase."));
            Assert.That(Card.Secrets.Select(C => (C.Label, C.IsChecked, C.IsEnabled)), Is.EqualTo(new[] { ("The SMTP password", true, true) }), "carried secrets chosen at first");
            Card.Files[1].IsChecked = false;
            Settle(Window);
            Assert.That((Card.Secrets[0].IsChecked, Card.Secrets[0].IsEnabled, Card.Secrets[0].Note), Is.EqualTo((false, false, F.ImportSecretNeedsItsFile(TransferSecretKind.SmtpPassword))));
            Assert.That(SeverityOf(CardView(Window).GetVisualDescendants().OfType<TextBlock>().First(T => T.Name == "TransferSecretNote" && T.IsEffectivelyVisible)), Is.EqualTo("Info"));
            Card.Files[1].IsChecked = true;
            Settle(Window);
            Assert.That((Card.Secrets[0].IsChecked, Card.Secrets[0].IsEnabled), Is.EqualTo((false, true)), "chosen again only by its own choice");
            // the secret left out by its own choice: the preview says so, and its file is imported without it
            Preview(Window, Card);
            Assert.That(Part(Card, W.SecretsPart), Does.Contain(TransferImportWording.SecretNotImported(TransferSecretKind.SmtpPassword, TransferImportSecretDecision.LeftOut)));
            Press(Window, Card.ChangeChoicesCommand);
            Card.Secrets[0].IsChecked = true;
            Settle(Window);
            Preview(Window, Card);
            Assert.That(Part(Card, W.SecretsPart), Does.Contain(TransferImportWording.SecretImported(TransferSecretKind.SmtpPassword)));
            Apply(Window, Card);
            Assert.That(Card.ResultText, Is.EqualTo(TransferImportWording.Applied));
            string[] Secret = Directory.GetFiles(Folders.Config, "Email.password.*");
            Assert.That(Secret, Has.Length.EqualTo(1));
            Assert.That(File.ReadAllText(Secret[0]), Is.EqualTo(Imported));
            if (!OperatingSystem.IsWindows())
            {
                Assert.That(File.GetUnixFileMode(Secret[0]), Is.EqualTo(UnixFileMode.UserRead | UnixFileMode.UserWrite));
            }
            Assert.That(File.ReadAllText(Folders.In("Email.yaml")), Does.Not.Contain(Imported), "never written to smtpPassword");
            AssertNothingSecretShown(Window, Card, Imported);
            Window.Close();
        }

        // Leaving files, searches and secrets out: the next preview is built again from the choices, and the apply writes only what
        // is chosen; Change what is imported keeps the package
        [AvaloniaTest]
        public void Import_WhatIsLeftOut_IsNotWritten_AndEveryChangeBuildsThePreviewAgain()
        {
            var (Window, _, Card) = Open();
            ImportFrom(Window, Card, Made(false, General(), Email(), Search("First.yaml", ImportedSearch), Search("Second.yaml", ImportedSearch.Replace("Imported trip", "Second trip"))));
            Card.Files[1].IsChecked = false;
            Card.Searches[1].IsChecked = false;
            Settle(Window);
            Preview(Window, Card);
            Assert.That(Part(Card, W.FilesPart), Does.Contain(TransferImportWording.LeftOut("Email.yaml")).And.Contain(TransferImportWording.LeftOut("Second.yaml"))
                .And.Contain(TransferImportWording.Created("First.yaml")));
            Press(Window, Card.ChangeChoicesCommand);
            Assert.That((Card.Stage, Card.Searches[1].IsChecked, Card.Files[1].IsChecked), Is.EqualTo((TransferStage.ImportChoices, false, false)), "the choices kept");
            Card.Searches[1].IsChecked = true;
            Settle(Window);
            Preview(Window, Card);
            Assert.That(Part(Card, W.FilesPart), Does.Contain(TransferImportWording.Created("Second.yaml")).And.Contain(TransferImportWording.LeftOut("Email.yaml")));
            string EmailBefore = File.ReadAllText(Folders.In("Email.yaml"));
            Apply(Window, Card);
            Assert.That(File.Exists(Folders.In("Second.yaml")), Is.True);
            Assert.That(File.ReadAllText(Folders.In("Email.yaml")), Is.EqualTo(EmailBefore), "left out: not written");
            Window.Close();
        }

        // A preview the core can't apply (a search file that differs from this computer's in case only): its refusal in an Error
        // block, the card's reason, and Apply the import… unavailable; nothing written
        [AvaloniaTest]
        public void Import_APreviewTheCoreRefuses_CanNotBeApplied_AndSaysWhy()
        {
            Folders.Write("Alpha.yaml", ResultsFolders.Search("First trip", true));
            Dictionary<string, string> Before = Settings();
            var (Window, _, Card) = Open();
            ImportFrom(Window, Card, Made(false, Search("alpha.yaml", ImportedSearch)));
            Preview(Window, Card);
            Assert.That(Card.CanApply, Is.False);
            Assert.That(Part(Card, W.RefusalsPart), Is.Not.Empty);
            Assert.That(Card.PreviewParts.Single(P => P.Heading == W.RefusalsPart).Severity, Is.EqualTo(MessageSeverity.Error));
            TextBlock Refusal = CardView(Window).GetVisualDescendants().OfType<TextBlock>().First(T => T.Text == Part(Card, W.RefusalsPart)[0]);
            Assert.That(SeverityOf(Refusal), Is.EqualTo("Error"));
            Assert.That(Card.ApplyCommand.CanExecute(null), Is.False);
            Assert.That(InCard<Button>(Window, "ApplyButton").IsEffectivelyEnabled, Is.False);
            Assert.That(InCard<TextBlock>(Window, "CantApplyText").IsEffectivelyVisible, Is.True, "the disabled Apply says why");
            Assert.That(Settings(), Is.EqualTo(Before));
            Window.Close();
        }

        // outputTo: a change to Console is applied and said; a change to Ntfy the monitoring start's own checks refuse is left out
        // in the core's words, this computer's kept, and the rest applied
        [AvaloniaTest]
        public void Import_OutputTo_IsAppliedOnlyWhenTheGatePasses_InTheCoresWords()
        {
            var (Window, _, Card) = Open();
            ImportFrom(Window, Card, Made(false, General(GeneralConsole.Replace("outputTo: Console", "outputTo: Ntfy")), Search("Imported.yaml", ImportedSearch)));
            Preview(Window, Card);
            IReadOnlyList<string> OutputTo = Part(Card, W.OutputToPart);
            Assert.That(OutputTo.Any(L => L.StartsWith("Output's change to Ntfy can't be applied, because the monitoring would refuse to start with it: ", StringComparison.Ordinal)
                && L.EndsWith("Output stays Email.", StringComparison.Ordinal)), Is.True, string.Join("\n", OutputTo));
            Assert.That(OutputTo, Does.Contain(TransferImportWording.OutputToResult(OutputType.Email)), "this computer's outputTo kept");
            Assert.That(Card.CanApply, Is.True, "the rest can be applied");
            Apply(Window, Card);
            Assert.That(File.ReadAllText(Folders.In("General.yaml")), Does.Contain("outputTo: Email"));
            Assert.That(File.Exists(Folders.In("Imported.yaml")), Is.True);
            Window.Close();
        }

        // ntfy's topic: imported into an owner-only Ntfy.yaml; refused alone (this computer's kept) where others can read it; an
        // enabled Ntfy.yaml without any topic said to stay incomplete
        [AvaloniaTest]
        public void Import_TheTopic_IsImportedOnlyWhereNtfyYamlIsOwnerOnly_AndAMissingOneIsSaid()
        {
            if (OperatingSystem.IsWindows())
            {
                Assert.Ignore("the Unix modes of the topic's rule (the Windows rule runs in the core's native tests)");
                return;
            }
            const string Carried = "cnryCarriedTopic18";
            byte[] Bytes = Made(true, (TransferEntryKind.Ntfy, "Ntfy.yaml", "enabled: true\nserver: https://ntfy.other.invalid\n"), (TransferEntryKind.SecretNtfyTopic, "ntfyTopic", Carried));
            WriteNtfy();
            File.SetUnixFileMode(Folders.In("Ntfy.yaml"), UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead);
            var (Window, _, Card) = Open();
            ImportFrom(Window, Card, Bytes, Passphrase);
            Preview(Window, Card);
            Assert.That(Card.CanApply, Is.True, string.Join("\n", Part(Card, W.RefusalsPart)));
            Assert.That(Part(Card, W.SecretsPart), Does.Contain(TransferImportWording.SecretNotImported(TransferSecretKind.NtfyTopic, TransferImportSecretDecision.RefusedReadableByOthers)));
            Apply(Window, Card);
            Assert.That(File.ReadAllText(Folders.In("Ntfy.yaml")), Does.Contain("topic: " + Topic).And.Not.Contain(Carried), "this computer's kept");
            Press(Window, Card.DoneCommand);

            File.SetUnixFileMode(Folders.In("Ntfy.yaml"), UnixFileMode.UserRead | UnixFileMode.UserWrite);
            ImportFrom(Window, Card, Bytes, Passphrase);
            Preview(Window, Card);
            Assert.That(Part(Card, W.SecretsPart), Does.Contain(TransferImportWording.SecretImported(TransferSecretKind.NtfyTopic)));
            Apply(Window, Card);
            Assert.That(File.ReadAllText(Folders.In("Ntfy.yaml")), Does.Contain("topic: " + Carried));
            Press(Window, Card.DoneCommand);

            File.Delete(Folders.In("Ntfy.yaml"));
            ImportFrom(Window, Card, Made(false, (TransferEntryKind.Ntfy, "Ntfy.yaml", "enabled: true\nserver: https://ntfy.example.invalid\n")));
            Preview(Window, Card);
            Assert.That(Part(Card, W.WarningsPart), Does.Contain(TransferImportWording.NtfyIncomplete));
            Assert.That(Card.PreviewParts.Single(P => P.Heading == W.WarningsPart).Severity, Is.EqualTo(MessageSeverity.Warning));
            AssertNothingSecretShown(Window, Card, Carried);
            Window.Close();
        }

        // A preview whose files changed since it was built is refused as stale, with nothing written; Show the preview again builds
        // a new one, which applies; a preview is applied once (a second Apply now while it runs does nothing)
        [AvaloniaTest]
        public void Import_AStalePreview_IsRefused_ThenBuiltAgain_AndAPreviewIsAppliedOnce()
        {
            int Applies = 0;
            var Hold = new ManualResetEventSlim(false);
            var (Window, _, Card) = Open(new TransferSeams { Begin = Name => { if (Name == "apply") { Interlocked.Increment(ref Applies); Hold.Wait(Long); } } });
            ImportFrom(Window, Card, Made(false, General(), Search("Imported.yaml", ImportedSearch)));
            Preview(Window, Card);
            File.AppendAllText(Folders.In("General.yaml"), "# changed by another program\n");
            Hold.Set();
            Apply(Window, Card);
            Assert.That((Card.Stage, Card.ResultSeverity, Card.CanShowPreviewAgain), Is.EqualTo((TransferStage.ImportResult, MessageSeverity.Error, true)));
            Assert.That(Card.ResultText, Is.EqualTo(TransferImportWording.Apply(TransferImportProblem.Stale).Message));
            Assert.That(File.Exists(Folders.In("Imported.yaml")), Is.False, "nothing written");
            Press(Window, Card.ShowPreviewAgainCommand);
            Ended(Window, Card);
            Assert.That(Card.Stage, Is.EqualTo(TransferStage.ImportPreview));
            Hold.Reset();
            Press(Window, Card.ApplyCommand);
            Card.ApplyNowCommand.Execute(null);
            Card.ApplyNowCommand.Execute(null);
            Settle(Window);
            Hold.Set();
            Ended(Window, Card);
            Assert.That(Applies, Is.EqualTo(2), "one apply of each preview");
            Assert.That(Card.ResultText, Is.EqualTo(TransferImportWording.Applied));
            Window.Close();
        }

        // A failure after the first write is the core's rollback: everything as before, said in its words; one the rollback can't
        // undo is a manual recovery, under its own heading in an Error block that takes the focus, naming files only
        [AvaloniaTest]
        public void Import_AFailedApply_RollsBack_AndOneNotRestored_IsAManualRecoveryAboveAll()
        {
            var (Window, _, Card) = Open();
            byte[] Bytes = Made(false, General(), Email(), Search("Imported.yaml", ImportedSearch));
            Dictionary<string, string> Before = Contents();
            TransferApply.Step = (Name, Path_) =>
            {
                if (Name == "commit")
                {
                    throw new IOException("injected at " + Name);
                }
            };
            ImportFrom(Window, Card, Bytes);
            Preview(Window, Card);
            Apply(Window, Card);
            Assert.That((Card.ResultSeverity, Card.IsManualRecovery, Card.CanShowPreviewAgain), Is.EqualTo((MessageSeverity.Error, false, false)));
            Assert.That(Card.ResultText, Does.StartWith("The import failed, and nothing was changed"));
            Assert.That(Contents(), Is.EqualTo(Before), "every settings and search file as before, byte for byte");
            Press(Window, Card.DoneCommand);

            int Seen = 0;
            TransferApply.Step = (Name, Path_) =>
            {
                if (Name == "commit" || (Name == "rollback:General.yaml" && ++Seen == 1))
                {
                    throw new IOException("injected at " + Name);
                }
            };
            ImportFrom(Window, Card, Bytes);
            Preview(Window, Card);
            Apply(Window, Card);
            Assert.That((Card.IsManualRecovery, Card.ResultHeading, Card.ResultSeverity), Is.EqualTo((true, F.ManualRecovery, MessageSeverity.Error)));
            Assert.That(Card.ResultText, Does.StartWith("The import failed, and not everything could be put back.").And.Contain("General.yaml"));
            SeverityBlock Recovery = InCard<SeverityBlock>(Window, "ManualRecoveryBlock");
            TextBlock Heading = InCard<TextBlock>(Window, "ManualRecoveryHeading");
            Assert.That((Recovery.IsEffectivelyVisible, Recovery.EffectiveSeverity, Heading.Text, Heading.Classes.Contains("title")), Is.EqualTo((true, "Error", F.ManualRecovery, true)));
            Assert.That(Recovery.TranslatePoint(new Point(0, 0), CardView(Window))!.Value.Y, Is.LessThan(InCard<SeverityBlock>(Window, "TransferResultBlock").TranslatePoint(new Point(0, 0), CardView(Window))!.Value.Y),
                "the heading above the result");
            Assert.That((Window.FocusManager?.GetFocusedElement() as Control)?.Name, Is.EqualTo("ManualRecoveryBlock"), "the manual recovery has the focus");
            AssertNothingSecretShown(Window, Card);
            Window.Close();
        }

        // an applied import that leaves an earlier secret file of Campertron's (it can't be proven unneeded) says the core's one
        // warning in a Warning block; the import stays applied
        [AvaloniaTest]
        public void Import_AppliedWithACleanupWarning_SaysItAsAWarning()
        {
            byte[] Bytes = Made(true, General(), Email(), SmtpSecret("cnry-first-password-18"));
            var (Window, _, Card) = Open();
            ImportFrom(Window, Card, Bytes, Passphrase);
            Preview(Window, Card);
            Apply(Window, Card);
            Press(Window, Card.DoneCommand);
            string First = Directory.GetFiles(Folders.Config, "Email.password.*").Single();
            TransferApply.Step = (Name, Path_) =>
            {
                if (Name == "commit")
                {
                    File.AppendAllText(First, "x");
                }
            };
            ImportFrom(Window, Card, Bytes, Passphrase);
            Preview(Window, Card);
            Apply(Window, Card);
            Assert.That((Card.ResultText, Card.ResultWarnings), Is.EqualTo((TransferImportWording.Applied, new[] { TransferImportWording.CleanupWarning })));
            TextBlock Warning = CardView(Window).GetVisualDescendants().OfType<TextBlock>().First(T => T.Text == TransferImportWording.CleanupWarning);
            Assert.That(SeverityOf(Warning), Is.EqualTo("Warning"));
            Assert.That(File.Exists(First), Is.True);
            AssertNothingSecretShown(Window, Card, "cnry-first-password-18");
            Window.Close();
        }

        // the open dialog cancelled, not available or of a file not on this computer, and a file that is no package: fixed words
        // at the card's start, and nothing written
        [AvaloniaTest]
        public void Import_ADialogThatGivesNoPackage_AndAFileThatIsNone_ChangeNothing()
        {
            Dictionary<string, string> Before = Settings();
            var (Window, _, Card) = Open();
            OpenGives(Card, TransferPickKind.Cancelled);
            Press(Window, Card.ImportCommand);
            Assert.That((Card.Stage, Card.Notice), Is.EqualTo((TransferStage.Start, (string?)null)));
            OpenGives(Card, TransferPickKind.Unavailable);
            Press(Window, Card.ImportCommand);
            Assert.That(Card.Notice, Is.EqualTo(W.PickerUnavailable));
            OpenGives(Card, TransferPickKind.NotLocal);
            Press(Window, Card.ImportCommand);
            Assert.That(Card.Notice, Is.EqualTo(W.NotLocal));
            OpenFrom(Card, WritePackage(Encoding.UTF8.GetBytes("smtpServer: not a package\n"), "Notes.yaml"));
            Press(Window, Card.ImportCommand);
            Ended(Window, Card);
            Assert.That((Card.Stage, Card.Notice), Is.EqualTo((TransferStage.Start, TransferWording.Package(TransferProblem.NotAPackage).Message)));
            Assert.That(SeverityOf(InCard<TextBlock>(Window, "TransferNoticeText")), Is.EqualTo("Error"));
            OpenFrom(Card, Package("Missing.json"));
            Press(Window, Card.ImportCommand);
            Ended(Window, Card);
            Assert.That(Card.Notice, Is.EqualTo(TransferFileWording.Failure(TransferFileProblem.Missing).Message));
            Assert.That(Settings(), Is.EqualTo(Before));
            AssertNothingSecretShown(Window, Card);
            Window.Close();
        }

        // ---- the window's other work ----

        // This window's facts refuse the apply before its lock, with nothing written, in the core's words: an unsaved change in an
        // editor, a refresh that runs, the monitoring while it starts; a running monitoring and a manual search are no reason, and
        // neither is stopped, restarted or started by the import
        [AvaloniaTest]
        public void Import_IsRefusedByAnUnsavedChange_ARefresh_AndAStartingMonitoring_NotByARunningOneOrASearch()
        {
            var RefreshHold = new ManualResetEventSlim(false);
            int Refreshes = 0;
            var Refresh = new RefreshSeams
            {
                Run = (Request, Progress, Token) =>
                {
                    Interlocked.Increment(ref Refreshes);
                    RefreshHold.Wait(Long);
                    return new RidbRefreshResult(RidbRefreshOutcome.Canceled, RidbRefreshStage.Downloading, false, null, TimeSpan.FromSeconds(1), RidbRefreshResult.NoProblems, null, null, false);
                },
                Restart = (Handoff, StillWanted) => throw new AssertionException("no restart")
            };
            WriteSearch();
            var (Window, ViewModel, Card) = Open(Refresh: Refresh);
            byte[] Bytes = Made(false, General(), Search("Imported.yaml", ImportedSearch));
            string Refused(TransferImportProblem Problem) => TransferImportWording.Apply(Problem).Message;

            // an unsaved change
            ViewModel.Settings!.General.RefreshInterval.Text = "12";
            Settle(Window);
            ImportFrom(Window, Card, Bytes);
            Preview(Window, Card);
            Apply(Window, Card);
            Assert.That(Card.ResultText, Is.EqualTo(Refused(TransferImportProblem.UnsavedChanges)));
            Assert.That(File.Exists(Folders.In("Imported.yaml")), Is.False);
            ViewModel.Settings.General.RevertCommand.Execute(null);
            Press(Window, Card.DoneCommand);

            // a refresh that runs
            CampgroundDataViewModel Data = ViewModel.SystemSettings.CampgroundData!;
            Data.RequestRefresh();
            Data.Start();
            Settle(Window);
            Assert.That(Data.IsRunning, Is.True);
            ImportFrom(Window, Card, Bytes);
            Preview(Window, Card);
            Apply(Window, Card);
            Assert.That(Card.ResultText, Is.EqualTo(Refused(TransferImportProblem.RefreshRunning)));
            RefreshHold.Set();
            WaitUntil(() => !Data.IsRunning, () => "the refresh ended");
            Press(Window, Card.DoneCommand);

            // the monitoring while it starts, then while it runs
            HoldStart = new ManualResetEventSlim(false);
            ShowMonitoringTab(Window);
            Press(Window, ViewModel.MonitoringTab!.StartCommand);
            WaitUntil(() => ViewModel.Monitoring!.Controller.View().Busy == MonitoringControlBusy.Starting, () => "the monitoring is starting");
            ShowSettingsTab(Window, MainWindow.SystemSettingsTabIndex);
            ImportFrom(Window, Card, Bytes);
            Preview(Window, Card);
            Apply(Window, Card);
            Assert.That(Card.ResultText, Is.EqualTo(Refused(TransferImportProblem.MonitoringStarting)));
            HoldStart.Set();
            Waited.Await();
            //TD-67 (the readiness audit's sweep): the service's first wait begins a moment before the controller's own start task
            //ends and clears its Starting, and an import is refused while it starts. Waited for, bounded and on that condition only
            WaitUntil(() => ViewModel.Monitoring!.Controller.View().Busy != MonitoringControlBusy.Starting, () => "the monitoring left its Starting");
            Assert.That(ViewModel.Monitoring!.Controller.View().Busy, Is.EqualTo(MonitoringControlBusy.None), "running, no action under way");
            long Generation = ViewModel.Monitoring!.Controller.View().Generation;
            Press(Window, Card.DoneCommand);
            ImportFrom(Window, Card, Bytes);
            Preview(Window, Card);
            Apply(Window, Card);
            Assert.That(Card.ResultText, Is.EqualTo(TransferImportWording.Applied), "a running monitoring is no reason");
            Assert.That(ViewModel.Monitoring.Controller.View().Generation, Is.EqualTo(Generation), "not stopped, restarted or started again");
            Assert.That(ViewModel.Monitoring.Controller.View().IsActive, Is.True);
            Assert.That(Refreshes, Is.EqualTo(1), "the import started no refresh");
            Window.Close();
        }

        // While an import applies, a refresh of the campground data is not started (its card says why), no second Export or Import
        // begins, and the window stays usable; then everything is available again
        [AvaloniaTest]
        public void WhileAnImportApplies_NoRefreshOrSecondTransferBegins()
        {
            var Hold = new ManualResetEventSlim(false);
            var (Window, ViewModel, Card) = Open(new TransferSeams { Begin = Name => { if (Name == "apply") { Hold.Wait(Long); } } });
            ImportFrom(Window, Card, Made(false, General()));
            Preview(Window, Card);
            Press(Window, Card.ApplyCommand);
            Press(Window, Card.ApplyNowCommand);
            CampgroundDataViewModel Data = ViewModel.SystemSettings.CampgroundData!;
            Assert.That((Card.IsBusy, Card.IsApplying), Is.EqualTo((true, true)));
            Assert.That(Data.CanRequest, Is.False);
            Assert.That(Data.UnavailableReason, Is.EqualTo(W.RefreshWhileImporting));
            Assert.That(new[] { Card.ExportCommand, Card.ImportCommand, Card.CancelCommand, Card.ApplyNowCommand, Card.ChangeChoicesCommand }.Select(C => C.CanExecute(null)), Has.All.False);
            Assert.That(InCard<StackPanel>(Window, "TransferBusyPanel").IsEffectivelyVisible, Is.True);
            Assert.That(InCard<TextBlock>(Window, "TransferBusyText").Text, Is.EqualTo(F.Applying));
            Tabs(Window).SelectedIndex = MainWindow.SearchesTabIndex;
            Settle(Window);
            Assert.That(Tabs(Window).SelectedIndex, Is.EqualTo(MainWindow.SearchesTabIndex), "the window stays usable");
            Hold.Set();
            Ended(Window, Card);
            Assert.That((Data.CanRequest, Data.UnavailableReason), Is.EqualTo((true, (string?)null)));
            Assert.That(Card.ResultText, Is.EqualTo(TransferImportWording.Applied));
            Window.Close();
        }

        // A manual search of the Results tab that runs is no reason to refuse an apply
        [AvaloniaTest]
        public void AManualSearch_DoesNotRefuseAnApply()
        {
            var SearchHold = new ManualResetEventSlim(false);
            WriteSearch();
            var Results = new ResultsSeams
            {
                Delay = Timers.Once,
                Ticker = Timers.Every,
                Time = Time,
                Run = (Plan, Progress, Token, Options) =>
                {
                    SearchHold.Wait(Long);
                    return CampsiteSearch.Run(Plan, Progress, Token, Options);
                },
                // recreation.gov answered in memory, an empty month (TD-74: without it the search asked recreation.gov itself)
                Options = new SearchHostOptions { Transport = (Request, Token) => new SearchResponse(200, "{\"campsites\":{},\"count\":0}") }
            };
            var (Window, ViewModel, Card) = Open(Results: Results);
            Tabs(Window).SelectedIndex = MainWindow.ResultsTabIndex;
            Settle(Window);
            Press(Window, ViewModel.Results!.StartCommand);
            Assert.That(ViewModel.Results.IsRunning, Is.True);
            ShowSettingsTab(Window, MainWindow.SystemSettingsTabIndex);
            ImportFrom(Window, Card, Made(false, General(), Search("Imported.yaml", ImportedSearch)));
            Preview(Window, Card);
            Apply(Window, Card);
            Assert.That(Card.ResultText, Is.EqualTo(TransferImportWording.Applied));
            SearchHold.Set();
            WaitUntil(() => !ViewModel.Results.IsRunning, () => "the search ended");
            Window.Close();
        }

        // The window's close: before a write it goes on (nothing written); while a package is written or an import applies the
        // user's close is held, the card says that it can't be cancelled now, and once it ended the close goes on; a close
        // Campertron or the system makes is not held, and Program.Main waits for the step (PendingTransfer)
        [AvaloniaTest]
        public void TheWindowsClose_WaitsForAWriteOrAnApply_AndNeverAbandonsIt()
        {
            var Hold = new ManualResetEventSlim(false);
            var Seams = new TransferSeams { Begin = Name => { if (Name is "apply" or "export") { Hold.Wait(Long); } } };
            byte[] Bytes = Made(false, General(), Search("Imported.yaml", ImportedSearch));

            // before the write: the close goes on
            var (Before, _, Card) = Open(Seams);
            ImportFrom(Before, Card, Bytes);
            Preview(Before, Card);
            Assert.That(UserClose(Before), Is.False);
            Assert.That(Before.IsVisible, Is.False);
            Assert.That(File.Exists(Folders.In("Imported.yaml")), Is.False, "nothing written");

            // during an apply: held, said, and closed after
            var (Window, ViewModel, Applying) = Open(Seams);
            ImportFrom(Window, Applying, Bytes);
            Preview(Window, Applying);
            Press(Window, Applying.ApplyCommand);
            Press(Window, Applying.ApplyNowCommand);
            Assert.That(UserClose(Window), Is.True, "the close waits for the apply");
            Settle(Window);
            Assert.That(Window.IsVisible, Is.True);
            Assert.That(Applying.StillText, Is.EqualTo(F.StillApplying));
            Assert.That(InCard<TextBlock>(Window, "TransferStillText").IsEffectivelyVisible, Is.True);
            Assert.That(ViewModel.PendingTransfer.IsCompleted, Is.False);
            Hold.Set();
            Ended(Window, Applying);
            Assert.That(ViewModel.PendingTransfer.IsCompleted, Is.True);
            Assert.That(File.Exists(Folders.In("Imported.yaml")), Is.True, "applied, not abandoned");
            Assert.That(UserClose(Window), Is.False, "afterwards the close goes on");

            // during an export's write: held too; Campertron's own close is not, and the step still ends
            Hold.Reset();
            var (Third, ThirdModel, Exporting) = Open(Seams);
            Press(Third, Exporting.ExportCommand);
            SaveTo(Exporting, Package());
            Press(Third, Exporting.ChooseFileCommand);
            Press(Third, Exporting.WriteCommand);
            Assert.That(UserClose(Third), Is.True);
            Assert.That(Exporting.StillText, Is.EqualTo(F.StillWriting));
            Third.Close();
            Dispatcher.UIThread.RunJobs();
            Assert.That(Third.IsVisible, Is.False, "a programmatic close is not held");
            Task Pending = ThirdModel.PendingTransfer;
            Assert.That(Pending.IsCompleted, Is.False);
            Hold.Set();
            Assert.That(Pending.Wait(Long), Is.True, "Program.Main's wait ends when the write has");
            Assert.That(TransferPackageReader.Open(File.ReadAllBytes(Package())).Package, Is.Not.Null, "written and verified, not abandoned");

            // Program.Main waits for the step after the window closed, after the monitoring's stop (ER-06); since v0.7.0's PR C in Program.Run,
            // which Main calls (the GUI tests' SIGTERM probe runs it on the headless platform)
            Assert.That(ReferencedMembers(typeof(Program).GetMethod("Main", BindingFlags.Static | BindingFlags.Public)!), Does.Contain("Campertron.Program::Run"));
            List<string> Main = ReferencedMembers(typeof(Program).GetMethod("Run", BindingFlags.Static | BindingFlags.NonPublic)!);
            int Stop = Main.IndexOf("Campertron.App::StopMonitoring");
            int Wait = Main.IndexOf("Campertron.App::WaitForPendingTransfer");
            Assert.That((Stop >= 0, Wait > Stop), Is.EqualTo((true, true)), string.Join(", ", Main));
            Assert.That(ReferencedMembers(typeof(App).GetMethod("WaitForPendingTransfer", BindingFlags.Instance | BindingFlags.NonPublic)!),
                Does.Contain("Campertron.ViewModels.MainWindowViewModel::get_PendingTransfer").And.Contain("System.Threading.Tasks.Task::Wait"));
        }

        private static bool UserClose(MainWindow Window, WindowCloseReason Reason = WindowCloseReason.WindowClosing)
        {
            MethodInfo Handle = typeof(Window).GetMethod("HandleClosing", BindingFlags.Instance | BindingFlags.NonPublic, new[] { typeof(WindowCloseReason) })
                ?? throw new AssertionException("Avalonia's Window.HandleClosing(WindowCloseReason) was not found");
            bool Held = (bool)Handle.Invoke(Window, new object[] { Reason })!;
            Dispatcher.UIThread.RunJobs();
            return Held;
        }

        // ---- the window's look and use ----

        // The card in Light, Dark and System, narrow and wide: one centered column below the wide width, beside the theme from it
        // up; nothing of it outside its card or the window; each message in its severity's colors; no binding error
        [AvaloniaTest]
        public void TheCard_FitsNarrowAndWide_InEveryTheme_WithTheSeverityColors([Values(720, 1920)] int Width, [Values("Light", "Dark", "System")] string Variant)
        {
            using var Log = new AvaloniaLogCapture();
            Application.Current!.RequestedThemeVariant = Variant switch { "Dark" => ThemeVariant.Dark, "Light" => ThemeVariant.Light, _ => ThemeVariant.Default };
            Folders.Write("Alpha.yaml", ResultsFolders.Search("First trip", true));
            Folders.Write("bad~name.yaml", ResultsFolders.Search("By hand", false));
            var (Window, _, Card) = Open();
            Resize(Window, Width, Width == 720 ? 540 : 1080);
            ThemeVariant Actual = Window.ActualThemeVariant;
            Assert.That(Actual, Is.EqualTo(Variant == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light), "System follows the platform's (Light here)");
            // the export's choices: a search file not offered (Warning), the package's kind and a disabled secret's note (Info)
            Press(Window, Card.ExportCommand);
            Settle(Window);
            AssertFits(Window, Width, new[] { "Warning", "Info" });
            Press(Window, Card.CancelCommand);
            // the import's preview the core refuses (Error)
            ImportFrom(Window, Card, Made(false, General(), Search("alpha.yaml", ImportedSearch)));
            Preview(Window, Card);
            Settle(Window);
            AssertFits(Window, Width, new[] { "Error" });
            Window.Close();
            Dispatcher.UIThread.RunJobs();
            Assert.That(Log.Entries, Is.Empty, "no binding or layout error");
        }

        private static void AssertFits(MainWindow Window, int Width, string[] Severities)
        {
            ThemeVariant Actual = Window.ActualThemeVariant;
            TransferView View = CardView(Window);
            Border CardBorder = InCard<Border>(Window, "TransferCard");
            double Right = CardBorder.TranslatePoint(new Point(CardBorder.Bounds.Width, 0), Window)!.Value.X;
            Assert.That(Right, Is.LessThanOrEqualTo(Window.ClientSize.Width + 0.5), "the card fits the window");
            foreach (Button Action in View.GetVisualDescendants().OfType<Button>().Where(B => B.IsEffectivelyVisible))
            {
                double Edge = Action.TranslatePoint(new Point(Action.Bounds.Width, 0), CardBorder)!.Value.X;
                Assert.That(Edge, Is.LessThanOrEqualTo(CardBorder.Bounds.Width + 0.5), (Action.Name ?? "a button") + " is not clipped");
            }
            Control Theme = Named<SystemSettingsView>(Window, "SystemSettingsContent").FindControl<Border>("ThemeCard")!;
            double CardTop = CardBorder.TranslatePoint(new Point(0, 0), Window)!.Value.Y;
            double CardLeft = CardBorder.TranslatePoint(new Point(0, 0), Window)!.Value.X;
            double ThemeLeft = Theme.TranslatePoint(new Point(0, 0), Window)!.Value.X;
            Assert.That(CardLeft > ThemeLeft + 100, Is.EqualTo(Width >= 1136), "beside the theme from the wide width up, below it otherwise");
            Assert.That(CardTop, Is.GreaterThan(0));
            var Blocks = View.GetVisualDescendants().OfType<SeverityBlock>().Where(B => B.IsEffectivelyVisible).ToList();
            Assert.That(Blocks.Select(B => B.EffectiveSeverity).Distinct(), Is.SupersetOf(Severities));
            foreach (SeverityBlock Block in Blocks)
            {
                Assert.That(Application.Current!.TryGetResource("Severity" + Block.EffectiveSeverity + "BackgroundBrush", Actual, out object? Tint), Is.True);
                Assert.That(((Avalonia.Media.ISolidColorBrush)Block.Frame.Background!).Color, Is.EqualTo(((Avalonia.Media.ISolidColorBrush)Tint!).Color), Block.EffectiveSeverity);
                Assert.That(Block.Icon.Data, Is.Not.Null, "an icon, not color alone");
            }
            ScrollViewer Scroll = Named<SystemSettingsView>(Window, "SystemSettingsContent").FindControl<ScrollViewer>("SystemScrollViewer")!;
            Assert.That(Scroll.Extent.Width, Is.LessThanOrEqualTo(Scroll.Viewport.Width + 0.5), "no horizontal overflow");
        }

        // The keyboard: the actions are tab stops with names; a step's heading takes the focus when it opens, Escape ends the
        // workflow and gives the focus back to Export settings…; no button is the default (Enter never writes or applies); every
        // control a screen reader meets has a name, the password box its label
        [AvaloniaTest]
        public void TheCard_IsUsableByKeyboard_AndEveryControlHasAName()
        {
            WriteNtfy();
            var (Window, _, Card) = Open();
            Button Export = InCard<Button>(Window, "ExportSettingsButton");
            Assert.That((Export.IsTabStop, Export.Focusable, InCard<Button>(Window, "ImportSettingsButton").IsTabStop), Is.EqualTo((true, true, true)));
            Export.Focus(NavigationMethod.Tab);
            Settle(Window);
            Assert.That(Export.IsKeyboardFocusWithin, Is.True);
            Assert.That(Export.Classes.Contains(":focus-visible"), Is.True, "the focus is visible");
            Window.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.None);
            Window.KeyReleaseQwerty(PhysicalKey.Space, RawInputModifiers.None);
            Settle(Window);
            Assert.That(Card.Stage, Is.EqualTo(TransferStage.ExportChoices), "Space presses it");
            Assert.That((Window.FocusManager?.GetFocusedElement() as Control)?.Name, Is.EqualTo("TransferStepHeading"));
            foreach (Control Named_ in CardView(Window).GetVisualDescendants().OfType<Control>().Where(C => C.IsEffectivelyVisible && (C is Button || C is CheckBox || C is TextBox)))
            {
                string? Name = AutomationProperties.GetName(Named_);
                string? Content = (Named_ as ContentControl)?.Content as string ?? ((Named_ as ContentControl)?.Content as TextBlock)?.Text;
                Assert.That(Name ?? Content, Is.Not.Null.And.Not.Empty, Named_.Name ?? Named_.GetType().Name);
            }
            Assert.That(CardView(Window).GetVisualDescendants().OfType<Button>().Where(B => B.IsDefault), Is.Empty, "no default button");
            Card.Secrets[2].IsChecked = true;
            SaveTo(Card, Package());
            Press(Window, Card.ChooseFileCommand);
            SecretTextBox Box = InCard<SecretTextBox>(Window, "PassphraseBox");
            Label For = CardView(Window).GetVisualDescendants().OfType<Label>().First(L => ReferenceEquals(L.Target, Box));
            Assert.That(For.Content, Is.EqualTo(W.PassphraseLabel));
            Box.Focus(NavigationMethod.Tab);
            Window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            Settle(Window);
            Assert.That((Card.Stage, File.Exists(Package())), Is.EqualTo((TransferStage.ExportReview, false)), "Enter writes nothing");
            Window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            Settle(Window);
            Assert.That(Card.Stage, Is.EqualTo(TransferStage.Start));
            Assert.That((Window.FocusManager?.GetFocusedElement() as Control)?.Name, Is.EqualTo("ExportSettingsButton"), "the focus back at the start");
            Window.Close();
        }

        // A long preview and a long list of search files scroll: the list in its own bounded area, the preview with the page
        [AvaloniaTest]
        public void ALongListAndALongPreview_Scroll()
        {
            var Entries = new List<(TransferEntryKind, string, string)> { General() };
            for (int At = 0; At < 60; At++)
            {
                Entries.Add(Search("Trip " + At.ToString("00", System.Globalization.CultureInfo.InvariantCulture) + ".yaml", ImportedSearch));
            }
            var (Window, _, Card) = Open();
            Resize(Window, 1024, 768);
            ImportFrom(Window, Card, Made(false, Entries.ToArray()));
            Settle(Window);
            ScrollViewer List = InCard<ScrollViewer>(Window, "TransferSearchesScroll");
            Assert.That((List.Bounds.Height, List.Extent.Height > List.Viewport.Height), Is.EqualTo((320.0, true)), "a bounded list that scrolls");
            Preview(Window, Card);
            Settle(Window);
            ScrollViewer Page = Named<SystemSettingsView>(Window, "SystemSettingsContent").FindControl<ScrollViewer>("SystemScrollViewer")!;
            Assert.That(Page.Extent.Height, Is.GreaterThan(Page.Viewport.Height), "the page scrolls the preview");
            Assert.That(Part(Card, W.FilesPart).Count, Is.EqualTo(62));
            Window.Close();
        }

        // ---- v0.6.0's PR 1 (Parity Sync): across the interfaces ----

        private sealed class NoStopSignal : IDisposable
        {
            public void Dispose()
            {
            }
        }

        // a settings or search file by its meaning: each top-level key with its value (a list as its items)
        private static Dictionary<string, string> Meaning(string Path_)
        {
            static string Say(object? Value) => Value switch
            {
                null => string.Empty,
                string Text => Text,
                System.Collections.IEnumerable Items => "[" + string.Join(", ", Items.Cast<object?>().Select(Say)) + "]",
                _ => System.Convert.ToString(Value, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty,
            };
            Dictionary<string, object?> Keys = new YamlDotNet.Serialization.DeserializerBuilder().Build().Deserialize<Dictionary<string, object?>>(File.ReadAllText(Path_)) ?? new();
            return Keys.ToDictionary(K => K.Key, K => Say(K.Value));
        }

        // v0.6.0's PR 1 (Parity Sync): settings exported in one interface are imported in another. The desktop GUI's card
        // writes an encrypted package (its saved settings files, a search file, the SMTP password and ntfy's topic) with its
        // own passphrase to a folder outside the settings folder; a real interactive console session in this process, on a
        // second settings folder, imports that file after its own preview and a y. The receiver's files then mean what the
        // sender's do, but for what is this computer's: the campground data's refresh time stays the receiver's, and the
        // password is in a new owner-only file of the receiver's that Email.yaml names, never in Email.yaml. Neither secret
        // nor the passphrase is in a word of the window or a line of the terminal; nothing is searched, sent or started
        [AvaloniaTest]
        public void SettingsExportedByTheDesktopGui_AreImportedByTheInteractiveConsole_AndMeanTheSame_WithoutASecretOnEitherScreen()
        {
            WriteNtfy();
            WriteSearch();
            var (Window, ViewModel, Card) = Open();
            Press(Window, Card.ExportCommand);
            Card.Secrets[0].IsChecked = true;
            Card.Secrets[2].IsChecked = true;
            Settle(Window);
            string PackageFile = Package("For the console.json");
            SaveTo(Card, PackageFile);
            Press(Window, Card.ChooseFileCommand);
            InCard<SecretTextBox>(Window, "PassphraseBox").Text = Passphrase;
            InCard<SecretTextBox>(Window, "PassphraseAgainBox").Text = Passphrase;
            Settle(Window);
            Press(Window, Card.WriteCommand);
            Ended(Window, Card);
            Assert.That(Card.ResultText, Is.EqualTo(F.Exported(4, true, 2)), "General.yaml, Email.yaml, Ntfy.yaml and the search file, encrypted, with two secrets");
            Assert.That(Path.GetDirectoryName(PackageFile), Is.Not.EqualTo(Folders.Config), "the package is outside the settings folder");
            AssertNothingSecretShown(Window, Card);

            // the receiver: another settings folder, with a General.yaml of its own
            string Receiver = Path.Join(Folders.Root, "console");
            Directory.CreateDirectory(Receiver);
            const string ReceiverRefreshed = "2025-05-05T05:05:05.0000000Z";
            File.WriteAllText(Path.Join(Receiver, "General.yaml"), "# the receiver\noutputTo: Console\nrefreshRidbDataDayInterval: 14\nlastRidbDataRefresh: " + ReceiverRefreshed + "\nautoRefresh: true\n");
            var Terminal = new ConsoleScript(new ConsolePick("Export and Import"), new ConsolePick("Import settings"), CampertronLibrary.function.Interactive.TerminalInput.Line(PackageFile),
                CampertronLibrary.function.Interactive.TerminalInput.Line(Passphrase), new ConsolePick("Show what the import would change"), new ConsolePick("Apply the import"),
                CampertronLibrary.function.Interactive.TerminalInput.Line("y"), new ConsolePick("Back to the main menu"), new ConsolePick("Exit"));
            var Session = new CampertronLibrary.function.Interactive.InteractiveSession(Terminal, typeof(CampertronLibrary.function.Interactive.InteractiveConsole).Assembly,
                () => new DateTime(2026, 12, 7, 12, 0, 0, DateTimeKind.Utc),
                () => new CampertronInternalConfig { ConfigPath = Receiver, CachePath = Path.Join(Folders.Root, "console-cache"), ContainerMode = false });
            var Seams = CampertronLibrary.function.Interactive.Transfer.InteractiveTransfer.Seams;
            int Exit;
            try
            {
                CampertronLibrary.function.Interactive.Transfer.InteractiveTransfer.Seams = new CampertronLibrary.function.Interactive.Transfer.InteractiveTransferSeams
                {
                    PollInterval = TimeSpan.FromMilliseconds(5), WhenAskedToStop = Ask => new NoStopSignal()
                };
                Task<int> Console_ = Task.Run(() => CampertronLibrary.function.Interactive.InteractiveConsole.Run(Session));
                Assert.That(Console_.Wait(Long), Is.True, Terminal.AllText);
                Exit = Console_.Result;
            }
            finally
            {
                CampertronLibrary.function.Interactive.Transfer.InteractiveTransfer.Seams = Seams;
            }

            Assert.That(Exit, Is.Zero, Terminal.AllText);
            Assert.That(Terminal.Texts, Does.Contain("Info: " + TransferImportWording.Applied), Terminal.AllText);
            Assert.That(Terminal.SecretReads, Is.EqualTo(1), "the passphrase was typed unseen, once");
            Assert.That(Terminal.AllText, Does.Not.Contain(ResultsFolders.Sentinel).And.Not.Contain(Topic).And.Not.Contain(Passphrase), "no secret in a line of the terminal");

            // the search file and Ntfy.yaml: the same meaning, key by key (the topic went into the receiver's Ntfy.yaml)
            Assert.That(Meaning(Path.Join(Receiver, "Alpha.yaml")), Is.EqualTo(Meaning(Folders.In("Alpha.yaml"))));
            Assert.That(Meaning(Path.Join(Receiver, "Ntfy.yaml")), Is.EqualTo(Meaning(Folders.In("Ntfy.yaml"))));
            // General.yaml: the sender's, but for this computer's refresh time, which stays the receiver's
            Dictionary<string, string> SentGeneral = Meaning(Folders.In("General.yaml"));
            Dictionary<string, string> GotGeneral = Meaning(Path.Join(Receiver, "General.yaml"));
            Assert.That(GotGeneral.Where(K => K.Key != "lastRidbDataRefresh"), Is.EquivalentTo(SentGeneral.Where(K => K.Key != "lastRidbDataRefresh")));
            Assert.That(File.ReadAllText(Path.Join(Receiver, "General.yaml")), Does.Contain(ReceiverRefreshed), "this computer's own value is kept");
            Assert.That(GotGeneral["outputTo"], Is.EqualTo("Email"), "outputTo is the sender's: the receiver's files pass the monitoring start's checks with it");
            // Email.yaml: the sender's, but the password: a new owner-only file of the receiver's that Email.yaml names
            Dictionary<string, string> SentEmail = Meaning(Folders.In("Email.yaml"));
            Dictionary<string, string> GotEmail = Meaning(Path.Join(Receiver, "Email.yaml"));
            Assert.That(SentEmail["smtpPassword"], Is.EqualTo(ResultsFolders.Sentinel), "the sender keeps its password in plain text (the fixture's canary)");
            Assert.That(GotEmail.Where(K => K.Key != "smtpPassword" && K.Key != "smtpPasswordFile"), Is.EquivalentTo(SentEmail.Where(K => K.Key != "smtpPassword" && K.Key != "smtpPasswordFile")));
            Assert.That(File.ReadAllText(Path.Join(Receiver, "Email.yaml")), Does.Not.Contain(ResultsFolders.Sentinel), "never in the receiver's Email.yaml");
            string PasswordFile = Directory.GetFiles(Receiver, "Email.password.*").Single();
            Assert.That(GotEmail["smtpPasswordFile"], Is.EqualTo(PasswordFile).Or.EqualTo(Path.GetFileName(PasswordFile)));
            Assert.That(File.ReadAllText(PasswordFile).TrimEnd('\r', '\n'), Is.EqualTo(ResultsFolders.Sentinel), "the same password, in the receiver's own file");
            if (!OperatingSystem.IsWindows())
            {
                Assert.That(File.GetUnixFileMode(PasswordFile), Is.EqualTo(UnixFileMode.UserRead | UnixFileMode.UserWrite), "owner-only");
            }

            Assert.That((Requested.Count, Emails.Count, Published.Count), Is.EqualTo((0, 0, 0)), "no search, no send");
            Assert.That(ViewModel.Monitoring!.Controller.View().Generation, Is.Zero, "no monitoring started");
            Assert.That(Directory.Exists(Path.Join(Receiver, "Camp.History")), Is.False);
            Window.Close();
        }

        // v0.6.0's PR 1 (Parity Sync), PS-12: an import's preview has the same parts under the same headings in the desktop GUI
        // as in the interactive console, though the card and the console each write their headings and build their parts
        // for themselves (only the web UI's page takes them from the shared TransferPreviewParts). The card's headings are
        // the console's, word for word and in the core's order, and for one package the card's parts are exactly the parts
        // the shared layer gives for the core's own preview of it: the same kinds, sentences and severities
        [AvaloniaTest]
        public void AnImportsPreview_HasTheConsolesHeadings_AndExactlyTheSharedLayersParts()
        {
            (string Desktop, string Console_, TransferPreviewPartKind Kind)[] Headings =
            {
                (W.PackageHeading, CampertronLibrary.function.Interactive.Transfer.InteractiveTransferWording.PackageHeading, TransferPreviewPartKind.Package),
                (W.FilesPart, CampertronLibrary.function.Interactive.Transfer.InteractiveTransferWording.FilesHeading, TransferPreviewPartKind.Files),
                (W.KeptPart, CampertronLibrary.function.Interactive.Transfer.InteractiveTransferWording.KeptHeading, TransferPreviewPartKind.Kept),
                (W.SecretsPart, CampertronLibrary.function.Interactive.Transfer.InteractiveTransferWording.SecretsPreviewHeading, TransferPreviewPartKind.Secrets),
                (W.OutputToPart, CampertronLibrary.function.Interactive.Transfer.InteractiveTransferWording.OutputToHeading, TransferPreviewPartKind.OutputTo),
                (W.WarningsPart, CampertronLibrary.function.Interactive.Transfer.InteractiveTransferWording.WarningsHeading, TransferPreviewPartKind.Warnings),
                (W.RefusalsPart, CampertronLibrary.function.Interactive.Transfer.InteractiveTransferWording.RefusalsHeading, TransferPreviewPartKind.Refusals),
                (W.BackupPart, CampertronLibrary.function.Interactive.Transfer.InteractiveTransferWording.BackupHeading, TransferPreviewPartKind.Backup),
                (W.AfterPart, CampertronLibrary.function.Interactive.Transfer.InteractiveTransferWording.AfterHeading, TransferPreviewPartKind.After),
            };
            Assert.That(Headings.Select(H => H.Desktop), Is.EqualTo(Headings.Select(H => H.Console_)), "one name for each part in both interfaces");
            Assert.That(Headings.Select(H => H.Kind), Is.EqualTo(Enum.GetValues<TransferPreviewPartKind>()), "every part of the shared layer, in its order");
            Assert.That(W.PreviewHeading, Is.EqualTo(CampertronLibrary.function.Interactive.Transfer.InteractiveTransferWording.PreviewHeading));

            // one package with a secret, previewed by the card, and the core's own preview of it by the shared layer's parts
            const string Imported = "cnry-imported-password-parity";
            byte[] Bytes = Made(true, General(), Email(), Search("Imported.yaml", ImportedSearch), SmtpSecret(Imported));
            var (Window, _, Card) = Open();
            ImportFrom(Window, Card, Bytes, Passphrase);
            Preview(Window, Card);
            TransferPackage Package_ = TransferPackageReader.Unlock(TransferPackageReader.Open(Bytes).Locked!, Passphrase).Package!;
            IReadOnlyList<TransferPreviewSection> Shared = TransferPreviewParts.Of(TransferImport.Preview(Folders.Config, Package_, null, SearchPlace.Tab));

            Assert.That(Card.PreviewParts.Select(P => P.Heading), Is.EqualTo(Shared.Select(S => Headings.Single(H => H.Kind == S.Kind).Desktop)), "the same parts, in the same order");
            Assert.That(Card.PreviewParts.Select(P => string.Join("\n", P.Lines)), Is.EqualTo(Shared.Select(S => string.Join("\n", S.Lines))), "the same sentences in each");
            Assert.That(Card.PreviewParts.Select(P => P.Severity), Is.EqualTo(Shared.Select(S => S.Severity)), "the same severities");
            Assert.That(Shared.Select(S => S.Kind), Does.Contain(TransferPreviewPartKind.Files).And.Contain(TransferPreviewPartKind.Secrets).And.Contain(TransferPreviewPartKind.OutputTo)
                .And.Contain(TransferPreviewPartKind.Backup).And.Contain(TransferPreviewPartKind.After), "this package's preview has these parts at least");
            AssertNothingSecretShown(Window, Card, Imported);
            Window.Close();
        }

        // the string literals of the types' methods (their IL's ldstr) and their own constants
        private static List<string> CardLiterals(IEnumerable<Type> Types)
        {
            var Out = new List<string>();
            const BindingFlags Declared = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            var All = new List<Type>();
            void Add(Type T)
            {
                All.Add(T);
                foreach (Type Nested in T.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic))
                {
                    Add(Nested);
                }
            }
            foreach (Type T in Types)
            {
                Add(T);
            }
            foreach (Type T in All)
            {
                Out.AddRange(T.GetFields(Declared).Where(F_ => F_.IsLiteral && F_.FieldType == typeof(string)).Select(F_ => (string)F_.GetRawConstantValue()!));
                foreach (MethodBase Method in T.GetMethods(Declared).Cast<MethodBase>().Concat(T.GetConstructors(Declared)))
                {
                    Out.AddRange(StringLiterals(Method));
                }
            }
            return Out;
        }
    }
}
