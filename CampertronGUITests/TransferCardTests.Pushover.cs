using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Campertron.ViewModels;
using Campertron.Views;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Apply;
using static CampertronGUITests.GuiTestHelpers;
using F = CampertronLibrary.function.Transfer.Flow.TransferFlowWording;
using W = Campertron.DesktopTransferWording;

namespace CampertronGUITests
{
    // v0.7.1's notification settings through the desktop card (its PR 5, D205): what a package of format 2 needs is said in the
    // choices, the review and the result, in a severity block; Pushover's two credentials are secrets of their own, never in a
    // word of the window; the import says what it turns on before Apply, and Settings then shows the credentials as stored
    // files. Without Pushover.yaml the card offers what it always did (Export_OffersTheSavedFiles_… pins it)
    public partial class TransferCardTests
    {
        internal static readonly string[] Pushover = { "CANARYpushovertokendesktop5a1b", "CANARYpushoveruserdesktop93c7d" };
        private static readonly string PushoverText = "enabled: true\nappToken: " + Pushover[0] + "\nuserKey: " + Pushover[1] + "\n";
        private static readonly string NeedsPushover = F.NeedsNewer(2, new[] { "Pushover's settings" });
        private Func<string, string?> OriginalPushoverEnvironment = null!;

        [SetUp]
        public void GiveNoPushoverVariable()
        {
            OriginalPushoverEnvironment = PushoverCredentials.GetEnvironment;
            PushoverCredentials.GetEnvironment = Name => null;
        }

        [TearDown]
        public void RestorePushoverVariables() => PushoverCredentials.GetEnvironment = OriginalPushoverEnvironment;

        [AvaloniaTest]
        public void TheNotificationSettings_AreExportedWithWhatTheyNeedSaid_AndImportedAsStoredFiles_NeverShown()
        {
            Folders.Write("Pushover.yaml", PushoverText);
            var (Window, ViewModel, Card) = Open();
            Press(Window, Card.ExportCommand);
            Assert.That(Card.Files.Select(C => C.Label), Is.EqualTo(new[] { "General.yaml", "Email.yaml", "Pushover.yaml" }));
            Assert.That(Card.Secrets.Select(C => (C.Label, C.IsChecked)), Is.EqualTo(new[] { ("The SMTP password", false), ("Ntfy's access token", false), ("Ntfy's topic", false),
                ("The Pushover application token", false), ("The Pushover user key", false) }));
            Assert.That((InCard<TextBlock>(Window, "NeedsNewerText").Text, InCard<SeverityBlock>(Window, "NeedsNewerBlock").EffectiveSeverity), Is.EqualTo((NeedsPushover, "Info")));
            Resize(Window, 720, 540);
            AssertFits(Window, 720, new[] { "Info" });
            // it follows the choices: gone with Pushover.yaml, and its two secrets with it; back with the file alone
            Card.Secrets[3].IsChecked = true;
            Settle(Window);
            Card.Files[2].IsChecked = false;
            Settle(Window);
            Assert.That((InCard<TextBlock>(Window, "NeedsNewerText").IsEffectivelyVisible, Card.Secrets[3].IsChecked, Card.Secrets[3].IsEnabled), Is.EqualTo((false, false, false)));
            Card.Files[2].IsChecked = true;
            Card.Secrets[3].IsChecked = true;
            Card.Secrets[4].IsChecked = true;
            Settle(Window);
            string File_ = Package("Pushover.json");
            SaveTo(Card, File_);
            Press(Window, Card.ChooseFileCommand);
            Assert.That(Card.ReviewSecrets, Is.EqualTo(new[] { "The Pushover application token", "The Pushover user key" }));
            Assert.That((InCard<TextBlock>(Window, "ReviewNeedsNewerText").Text, InCard<TextBlock>(Window, "ReviewNeedsNewerText").IsEffectivelyVisible), Is.EqualTo((NeedsPushover, true)), "before Write");
            InCard<SecretTextBox>(Window, "PassphraseBox").Text = Passphrase;
            InCard<SecretTextBox>(Window, "PassphraseAgainBox").Text = Passphrase;
            Settle(Window);
            Press(Window, Card.WriteCommand);
            Ended(Window, Card);
            Assert.That(Card.ResultText, Is.EqualTo(F.Exported(3, true, 2, 2)).And.EndWith("Reading it needs Campertron 0.7.1 or later."));
            AssertNothingSecretShown(Window, Card, Pushover);
            Press(Window, Card.DoneCommand);

            // imported where Pushover.yaml is missing: what it turns on is said before Apply; then Settings shows it as it is stored
            File.Delete(Folders.In("Pushover.yaml"));
            ViewModel.Settings!.CheckForExternalChanges();
            ImportFrom(Window, Card, File.ReadAllBytes(File_), Passphrase);
            Assert.That(Card.Secrets.Select(C => (C.Label, C.IsChecked)), Is.EqualTo(new[] { ("The Pushover application token", true), ("The Pushover user key", true) }));
            Preview(Window, Card);
            Assert.That(Part(Card, W.OutputToPart), Does.Contain("Pushover.yaml turns Pushover on for this computer. Only Output Notifications looks at that."));
            AssertNothingSecretShown(Window, Card, Pushover);
            Assert.That(File.Exists(Folders.In("Pushover.yaml")), Is.False, "nothing written by the preview");
            Apply(Window, Card);
            Assert.That(Card.LastApply!.Outcome, Is.EqualTo(TransferApplyOutcome.Applied), Card.LastApply.Failure?.ToString());
            PushoverConfig Saved = Yaml.LoadSettingsFile<PushoverConfig>(Folders.In("Pushover.yaml"))!;
            Assert.That((Saved.Enabled, Saved.AppToken, Saved.UserKey), Is.EqualTo((true, (string?)null, (string?)null)));
            Assert.That(PushoverCredentials.All.Select(C => PushoverCredentials.Resolve(Saved, C).Value), Is.EqualTo(Pushover));
            ViewModel.Settings.CheckForExternalChanges();
            ShowSettingsTab(Window, MainWindow.CampertronSettingsTabIndex);
            ViewModel.Settings.IsPushoverSelected = true;
            Settle(Window);
            Assert.That((ViewModel.Settings.Pushover.IsDirty, ViewModel.Settings.Pushover.AppToken.State), Is.EqualTo((false, "No application token is stored in Pushover.yaml.")));
            Assert.That(ViewModel.Settings.Pushover.AppToken.File.Text, Is.EqualTo(Saved.AppTokenFile), "the new file, by its path, as ntfy's is");
            AssertNothingSecretShownInTheWindow(Window);
            Assert.That((Requested.Count, Emails.Count, Published.Count), Is.EqualTo((0, 0, 0)), "nothing was sent");
            Window.Close();
        }

        private static void AssertNothingSecretShownInTheWindow(MainWindow Window) =>
            Assert.That(Shown(Window).Any(T => Pushover.Any(T.Contains)), Is.False, "a credential is in the window");

        // a package whose search takes Pushover.yaml's name is refused whole, in the core's sentence, and a search of this
        // computer under the name is neither offered by an export nor touched by an import of Pushover's settings
        [AvaloniaTest]
        public void ASearchNamedPushoverYaml_IsNeverCarriedOrReplaced_AndTheCardSaysWhy()
        {
            string Search_ = ResultsFolders.Search("Mine", true);
            Folders.Write("Pushover.yaml", Search_);
            var (Window, _, Card) = Open();
            Press(Window, Card.ExportCommand);
            Assert.That(Card.Files.Concat(Card.Searches).Select(C => C.Label), Has.None.EqualTo("Pushover.yaml"));
            Assert.That(Card.NotOffered, Is.EqualTo(new[] { F.SearchNotOffered("Pushover.yaml") }));
            Assert.That((Card.Secrets.Count, Card.HasNeedsNewer), Is.EqualTo((3, false)));
            Press(Window, Card.CancelCommand);
            ImportFrom(Window, Card, Made(false, General(), (TransferEntryKind.Pushover, "Pushover.yaml", "enabled: true\n")));
            Preview(Window, Card);
            Assert.That(Card.CanApply, Is.False);
            Assert.That(Part(Card, W.RefusalsPart).Any(L => L.StartsWith("Pushover.yaml", StringComparison.Ordinal)), Is.True, "said by name");
            Assert.That(File.ReadAllText(Folders.In("Pushover.yaml")), Is.EqualTo(Search_));
            Window.Close();
        }
    }
}
