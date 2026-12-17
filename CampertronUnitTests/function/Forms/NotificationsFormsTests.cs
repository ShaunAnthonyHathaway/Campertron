using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.Interactive.Settings;
using CampertronLibrary.function.RecDotOrg.search;
using CampertronUnitTests.function.Base;

namespace CampertronUnitTests.function.Forms
{
    // What the forms that exist say and keep when the files use v0.7.1's PR 3 (D202, business-rules-settings §53): outputTo:
    // Notifications, email's own switch and a search named Pushover.yaml. No form offers, shows or changes them before PR 4;
    // until then each keeps them as the file has them, says what is so and never that nothing is sent. Temporary folders only.
    public class NotificationsFormsTests : ConfigEditTestBase
    {
        private const string GeneralText = "outputTo: Notifications # mine\nrefreshRidbDataDayInterval: 30\nlastRidbDataRefresh: '2026-01-02T03:04:05.0000000Z'\nautoRefresh: false\n";
        private const string EmailText = "smtpServer: smtp.example.invalid\nsmtpPort: 587\nsmtpUsername: form-user\nsmtpPassword: F0rm-S3cret\n" +
            "sendToAddressList:\n- to@example.invalid\nsendFromAddress: from@example.invalid\n";
        private const string NtfyText = "server: https://ntfy.example.invalid\ntopic: formLayerTopic0123456789ab\n";
        private const string SearchText = "displayName: Mine\nautoRun: true\ncampgroundID: '232447'\ntotalHumans: 2\nsearchBy: DaysOut\nsearchValue: 7\n" +
            "showMonday: true\nshowTuesday: true\nshowWednesday: true\nshowThursday: true\nshowFriday: true\nshowSaturday: true\nshowSunday: true\nconsecutiveDays: 1\n";

        private string Ntfy => Path.Join(Folder, "Ntfy.yaml");
        private string Pushover => Path.Join(Folder, "Pushover.yaml");
        private SettingsViewModel Settings() => new SettingsViewModel(Folder, () => Now);

        [Test]
        public void TheGeneralForm_ShowsASavedNotifications_KeepsIt_AndOffersItToNoOneElse()
        {
            Write(General, GeneralText);
            Write(Email, EmailText + "enabled: true\n");
            Write(Path.Join(Folder, "Mine.yaml"), SearchText);
            GeneralSettingsViewModel Form = Settings().General;
            Assert.That(Form.IsEditable, Is.True, Form.StatusText);
            Assert.That(Form.OutputTo.Selected!.Label, Is.EqualTo("Notifications: check every minute and send new results with every provider whose file turns it on (Email.yaml, Ntfy.yaml, Pushover.yaml)"));
            Assert.That(Form.IsEmailOutput, Is.False);

            // another setting is saved, and the line of outputTo stays as it is written
            Form.RefreshInterval.Text = "14";
            Assert.That(Form.CanSave, Is.True, Form.OutputTo.MessageText);
            Form.Save();
            Assert.That(Text(General), Is.EqualTo(GeneralText.Replace("Interval: 30", "Interval: 14")));

            // with another outputTo it is no choice: what turns it on and edits its files is PR 4's
            Write(General, GeneralText.Replace("Notifications # mine", "Console"));
            Assert.That(Settings().General.OutputTo.Choices.Select(C => C.Value), Does.Not.Contain(OutputType.Notifications).And.Contain(OutputType.Email).And.Contain(OutputType.Ntfy));
        }

        // what the start would refuse is said at outputTo, as for the other two
        [Test]
        public void TheGeneralForm_SaysWhatTheStartWouldRefuse_InItsWords()
        {
            Write(General, GeneralText);
            Write(Path.Join(Folder, "Mine.yaml"), SearchText);
            GeneralSettingsViewModel Form = Settings().General;
            Assert.That(Form.OutputTo.MessageText, Does.Contain(ConfigValidation.NoProviderMessage));
        }

        [Test]
        public void TheNtfyForm_SaysWhetherNtfyIsPartOfNotifications()
        {
            Write(General, GeneralText);
            Write(Ntfy, "enabled: true\n" + NtfyText);
            Assert.That(Settings().Ntfy.ModeText, Is.EqualTo("Output is Notifications: the monitoring sends ntfy notifications while Enabled is on, with every other provider that is on."));
            Write(Ntfy, "enabled: false\n" + NtfyText);
            Assert.That(Settings().Ntfy.ModeText, Is.EqualTo("Output is Notifications: the monitoring sends no ntfy notification, because Enabled is off."));
        }

        [Test]
        public void TheEmailForm_KeepsItsSwitch_AndSaysWhyItsSettingsAreNeeded()
        {
            Write(General, GeneralText);
            Write(Email, EmailText + "enabled: true # on\n");
            EmailSettingsViewModel Form = Settings().Email;
            Assert.That(Form.OutputExplanation, Is.EqualTo("Email is turned on here for Output Notifications, so these settings are needed: problems block saving."));
            Form.SmtpServer.Text = string.Empty;
            Assert.That(Form.CanSave, Is.False, "an incomplete Email.yaml that is on would stop the start");
            Form.SmtpServer.Text = "mail.example.invalid";
            Form.Save();
            Assert.That(Text(Email), Is.EqualTo((EmailText + "enabled: true # on\n").Replace("smtp.example.invalid", "mail.example.invalid")));

            Write(Email, EmailText);
            Assert.That(Settings().Email.OutputExplanation, Does.StartWith("These settings are used only when Output is Email;"), "without the switch, as before");
        }

        // the guided setup keeps its two methods (D202) and does not say that Notifications is no monitoring
        [Test]
        public void TheGuidedSetup_IsNotSaidToBeUnfinished_WhenNotificationsIsOn()
        {
            Write(General, GeneralText);
            Write(Ntfy, "enabled: true\n" + NtfyText);
            Write(Path.Join(Folder, "Mine.yaml"), SearchText);
            GuidedSetupStatus Status = GuidedSetupStatus.Read(Folder, Now);
            Assert.That((Status.SavedOutput, Status.IsUnconfigured), Is.EqualTo(((OutputType?)OutputType.Notifications, false)));
            Assert.That(GuidedSetupWording.StartState(Status), Is.EqualTo(GuidedSetupWording.StartNotifications));
            Assert.That(GuidedSetupWording.StartAction(Status), Is.EqualTo(GuidedSetupWording.ReopenLink));
            Assert.That(GuidedSetupWording.StartNotifications, Is.EqualTo("Output in General.yaml is Notifications: the monitoring notifies you with every provider that is turned on. Guided setup sets up email or ntfy as the only Output instead."));
        }

        // the interactive console's line names the value; it judges it with PR 4
        [Test]
        public void TheInteractiveSummary_NamesNotifications() =>
            Assert.That(SummaryOf(GeneralText), Is.EqualTo(InteractiveSettingsWording.GeneralFound("Notifications")));

        private string SummaryOf(string Text)
        {
            Write(General, Text);
            return InteractiveSettings.Summary(Folder, Now).Single(F => F.Label == "General.yaml").Value;
        }

        // ---- a search named Pushover.yaml ----

        [Test]
        public void ASearchNamedPushoverYaml_IsListedEditedAndRunAsBefore()
        {
            Write(Pushover, SearchText);
            var Searches = new SearchesViewModel(Folder, () => Now, () => new List<CampgroundPickerEntry>(),
                () => new FilterChoiceSource(Id => CampgroundFilterChoices.None(Id), () => "db", Job => Job(), Job => { Job(); return Task.CompletedTask; }));
            Searches.Show();
            Assert.That(Searches.SelectedFile!.FileName, Is.EqualTo("Pushover.yaml"));
            Assert.That(Searches.SelectedFile.IsEditable, Is.True);
            SearchPlanEntry Entry = CampsiteSearch.LoadEntry(Folder, "Pushover.yaml", Now);
            Assert.That((Entry.State, Entry.Issues.Count), Is.EqualTo((SearchPlanState.Ready, 0)));
            Assert.That(Text(Pushover), Is.EqualTo(SearchText));

            // Pushover's own settings are no search, for the same two
            Write(Pushover, "enabled: true\nappToken: " + PushoverPublishTests.Made() + "\n");
            Assert.That(CampsiteSearch.LoadEntry(Folder, "Pushover.yaml", Now).Issues.Single().Code, Is.EqualTo(SearchIssueCode.NotASearchFile));
            Assert.That(ConfigFiles.SearchFiles(Folder), Is.Empty);
        }
    }
}
