using CampertronLibrary.function.Base;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Apply;
using CampertronUnitTests.function.Transfer;
using F = CampertronLibrary.function.Transfer.Flow.TransferFlowWording;
using W = CampertronLibrary.function.Interactive.Transfer.InteractiveTransferWording;

namespace CampertronUnitTests.function.Interactive
{
    // v0.7.1's notification settings through the console's Export and Import (its PR 5, D205): Pushover.yaml, email's own switch
    // and Output Notifications in a package of format 2, what it needs said before the y and in the result, both credentials
    // only when each is chosen, and the import's preview saying what it turns on. A folder without them sees what it always saw
    public partial class InteractiveTransferTests
    {
        private static readonly string[] PushoverCanaries = { TransferTestBase.PushoverTokenCanary, TransferTestBase.PushoverUserCanary };
        private Func<string, string?> OriginalPushoverEnvironment = null!;

        [SetUp]
        public void GiveNoPushoverVariable()
        {
            OriginalPushoverEnvironment = PushoverCredentials.GetEnvironment;
            PushoverCredentials.GetEnvironment = Name => null;
        }

        [TearDown]
        public void RestorePushoverVariables() => PushoverCredentials.GetEnvironment = OriginalPushoverEnvironment;

        // the sender's folder with every new setting: Notifications, email on, both credentials as text
        private void NotificationsSender()
        {
            SenderFiles();
            File.WriteAllText(Path.Join(Sender, "General.yaml"), SenderGeneral.Replace("outputTo: Console", "outputTo: Notifications"));
            File.WriteAllText(Path.Join(Sender, "Email.yaml"), SenderEmail + "enabled: true\n");
            File.WriteAllText(Path.Join(Sender, "Pushover.yaml"), "# to the phone\nenabled: true\nappToken: " + PushoverCanaries[0] + "\nuserKey: " + PushoverCanaries[1] + "\n");
        }

        private static void AssertNoPushoverCanary(MenuTerminal Terminal)
        {
            AssertNoCanary(Terminal);
            Assert.That(PushoverCanaries.Any(Terminal.AllText.Contains), Is.False, "a line holds a Pushover credential");
        }

        [Test]
        public void ARoundTripOfTheNotificationSettings_SaysWhatTheyNeed_ShowsNoCredential_AndTurnsOnWhatWasSaid()
        {
            NotificationsSender();
            ReceiverFiles();
            string Needs = F.NeedsNewer(2, new[] { "the Output Notifications", "email's own Enabled setting", "Pushover's settings" });
            var Out_ = new MenuTerminal(Script(IntoExport, new object[]
            {
                P("SECRET the SMTP password: left out"), P("SECRET ntfy's topic: left out"), P("SECRET the Pushover application token: left out"), P("SECRET the Pushover user key: left out"),
                P(Continue), L(Package_), L(PassphraseCanary), L(PassphraseCanary), Yes
            }, OutToExit));
            Assert.That(Run(Out_, Sender), Is.Zero);
            Assert.That(Out_.MenusOf(W.ChooseWhatToExport).First(), Is.EqualTo(new[]
            {
                "General.yaml: included", "Email.yaml: included", "Ntfy.yaml: included", "Pushover.yaml: included", "Search files: 1 of 1 included", "SECRET the SMTP password: left out",
                "SECRET ntfy's access token: not available", "SECRET ntfy's topic: left out", "SECRET the Pushover application token: left out", "SECRET the Pushover user key: left out",
                Continue, W.BackToExportAndImport
            }));
            string Result = "Info: " + F.Exported(5, true, 4, 2);
            Assert.That(Result, Does.EndWith("Reading it needs Campertron 0.7.1 or later."));
            AssertInOrder(Out_, new[] { F.EncryptedPackage, Needs, Result });
            byte[] Bytes = File.ReadAllBytes(Package_);
            Assert.That(PushoverCanaries.Any(C => TransferSelfTest.Holds(Bytes, C)), Is.False, "encrypted");
            AssertNoPushoverCanary(Out_);

            TransferPreview Expected = TransferImport.Preview(Receiver, ReadBack(Package_, PassphraseCanary), TransferImportChoices.Everything, SearchPlace.Menu);
            var In = new MenuTerminal(Script(IntoImport, new object[] { L(Package_), L(PassphraseCanary), P(W.ShowPreview), P(W.ApplyChoice), Yes }, OutToExit));
            Assert.That(Run(In, Receiver), Is.Zero);
            Assert.That(In.MenusOf(W.ChooseWhatToImport).First(), Does.Contain("Pushover.yaml: included").And.Contain("SECRET the Pushover application token: included").And.Contain("SECRET the Pushover user key: included"));
            AssertInOrder(In, Expected.OutputTo.Words.Select(Line => "  " + Line));
            foreach (string Said in new[]
            {
                "Email.yaml turns email on for this computer.", "Ntfy.yaml turns ntfy on for this computer.", "Pushover.yaml turns Pushover on for this computer.",
                "With Output Notifications, the monitoring of this computer then sends with email, ntfy and Pushover."
            })
            {
                Assert.That(In.Texts, Does.Contain("  " + Said));
            }
            Assert.That(In.Texts, Does.Contain("Info: " + TransferImportWording.Applied));
            AssertNoPushoverCanary(In);

            // the receiver's monitoring would send as the sender's does, from files of its own
            Assert.That(Yaml.LoadSettingsText<GeneralConfig>(File.ReadAllText(Path.Join(Receiver, "General.yaml")))!.OutputTo, Is.EqualTo(OutputType.Notifications));
            Assert.That(Yaml.LoadSettingsText<EmailConfig>(File.ReadAllText(Path.Join(Receiver, "Email.yaml")))!.Enabled, Is.True);
            string PushoverText = File.ReadAllText(Path.Join(Receiver, "Pushover.yaml"));
            PushoverConfig Got = Yaml.LoadSettingsText<PushoverConfig>(PushoverText)!;
            Assert.That(PushoverText, Does.StartWith("# to the phone\nenabled: true\n"));
            Assert.That(PushoverCanaries.Any(PushoverText.Contains), Is.False, "never in the receiver's Pushover.yaml");
            Assert.That(PushoverCredentials.All.Select(C => PushoverCredentials.Resolve(Got, C).Value), Is.EqualTo(PushoverCanaries));
            Assert.That(ConfigValidation.MonitoringStartErrors(Receiver, OutputType.Notifications, DateTime.Now), Is.Empty);
        }

        // no credential chosen: a readable package without one, its file named and the newer version said; the folder as it was
        [Test]
        public void ADefaultExportOfTheNotificationSettings_HoldsNoCredential_AndSaysWhatItNeeds()
        {
            NotificationsSender();
            Dictionary<string, string> Before = Snapshot(Sender);
            var Terminal = new MenuTerminal(Script(IntoExport, new object[] { P("General.yaml: included"), P("Email.yaml: included"), P(Continue), L(Package_), Yes }, OutToExit));
            Assert.That(Run(Terminal, Sender), Is.Zero);
            AssertInOrder(Terminal, new[] { F.PlainPackage, F.NeedsNewer(2, new[] { "Pushover's settings" }), "Info: " + F.Exported(3, false, 0, 2) });
            TransferPackage Read = ReadBack(Package_);
            Assert.That((Read.FormatVersion, Read.Entries.Single(E => E.Name == "Pushover.yaml").Text), Is.EqualTo((2, "# to the phone\nenabled: true\n")));
            Assert.That(Snapshot(Sender), Is.EqualTo(Before));
            AssertNoPushoverCanary(Terminal);
        }

        // without Pushover.yaml the choices, and what is said, are what they were (ADefaultExport_… pins the menu's first lines)
        [Test]
        public void WithoutTheNewSettings_NothingIsSaidAboutThem_AndASearchOfTheNameIsSaidNotOffered()
        {
            SenderFiles();
            File.WriteAllText(Path.Join(Sender, "Pushover.yaml"), Trip);
            var Terminal = new MenuTerminal(Script(IntoExport, new object[] { P(Continue), L(Package_), Yes }, OutToExit));
            Assert.That(Run(Terminal, Sender), Is.Zero);
            Assert.That(Terminal.MenusOf(W.ChooseWhatToExport).SelectMany(M => M).Where(T => T.Contains("Pushover")), Is.Empty);
            Assert.That(Terminal.Texts, Does.Contain("Warning: " + F.SearchNotOffered("Pushover.yaml")));
            Assert.That(Terminal.AllText, Does.Not.Contain("0.7.1"));
            Assert.That(ReadBack(Package_).FormatVersion, Is.EqualTo(1));
        }
    }
}
