using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.Interactive.Settings;
using CampertronLibrary.function.RecDotOrg.search;
using CampertronUnitTests.function.Base;

namespace CampertronUnitTests.function.Forms
{
    // outputTo: Notifications, email's own switch and a search named Pushover.yaml in the shared forms (v0.7.1's PR 3 kept and
    // named them, business-rules-settings §53; since its PR 4, D204, §54, the forms offer and edit them): the General form
    // offers Notifications, says what the start would refuse and each provider's state, the Email form shows its switch, and
    // Output Email and Ntfy stay as they were. Pushover.yaml's own form: PushoverFormTests. Temporary folders only.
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
        public void TheGeneralForm_ShowsASavedNotifications_KeepsIt_AndOffersItLast()
        {
            Write(General, GeneralText);
            Write(Email, EmailText + "enabled: true\n");
            Write(Path.Join(Folder, "Mine.yaml"), SearchText);
            GeneralSettingsViewModel Form = Settings().General;
            Assert.That(Form.IsEditable, Is.True, Form.StatusText);
            Assert.That(Form.OutputTo.Selected!.Label, Is.EqualTo("Notifications: check every minute and send new results with every provider whose file turns it on (Email.yaml, Ntfy.yaml, Pushover.yaml, OpenClaw.yaml, Webhook.yaml)"));
            Assert.That(Form.IsEmailOutput, Is.False);

            // another setting is saved, and the line of outputTo stays as it is written
            Form.RefreshInterval.Text = "14";
            Assert.That(Form.CanSave, Is.True, Form.OutputTo.MessageText);
            Form.Save();
            Assert.That(Text(General), Is.EqualTo(GeneralText.Replace("Interval: 30", "Interval: 14")));

            // with another outputTo the choices are the same, each once; UnitTest is still no choice
            Write(General, GeneralText.Replace("Notifications # mine", "Console"));
            Assert.That(Settings().General.OutputTo.Choices.Select(C => C.Value), Is.EqualTo(new object[] { OutputType.Console, OutputType.Email, OutputType.HtmlFile, OutputType.Ntfy, OutputType.Notifications }));
            Assert.That(Settings().General.OutputTo.Hint, Does.Contain("(Email, Ntfy or Notifications)"));
        }

        // Output Notifications can be chosen and saved once a provider is on; until then the start's refusal is said in the
        // form's words and nothing is saved (D71's rule, D203's refusal)
        [Test]
        public void Notifications_CanBeSaved_OnlyOnceAProviderIsOn()
        {
            string Saved = GeneralText.Replace("Notifications # mine", "Email # mine");
            Write(General, Saved);
            Write(Email, EmailText);
            Write(Ntfy, "enabled: false\n" + NtfyText);
            Write(Pushover, "enabled: false\n");
            Write(Path.Join(Folder, "Mine.yaml"), SearchText);
            SettingsViewModel All = Settings();
            GeneralSettingsViewModel Form = All.General;
            Form.OutputTo.Selected = Form.OutputTo.Choices.Single(C => C.Value.Equals(OutputType.Notifications));
            Assert.That(Form.OutputTo.IsError, Is.True);
            Assert.That(Form.OutputTo.MessageText, Is.EqualTo("Error: With Output Notifications, Campertron would refuse to start, because no notification provider is turned on. "
                + "Turn Enabled on in Email.yaml, Ntfy.yaml, Pushover.yaml, OpenClaw.yaml or Webhook.yaml for each one you want and save it first, then save General.yaml."));
            Form.Save();
            Assert.That(Text(General), Is.EqualTo(Saved), "nothing saved that the start would refuse");

            All.Email.Enabled.IsChecked = true;
            Assert.That(Form.CanSave, Is.False, "the saved file counts, not the edit");
            All.Email.Save();
            Assert.That(All.Email.StatusIsError, Is.False, All.Email.StatusText);
            Assert.That(Text(Email), Is.EqualTo("enabled: true\n" + EmailText).Or.EqualTo(EmailText + "enabled: true\n"));
            Assert.That(Form.CanSave, Is.True, Form.OutputTo.MessageText);
            Form.Save();
            Assert.That(Text(General), Is.EqualTo(GeneralText));
            Assert.That(ConfigValidation.MonitoringStartErrors(Folder, OutputType.Notifications, Now), Is.Empty, "the start accepts what the forms saved");
        }

        // choosing Notifications turns nothing on, and leaving it turns nothing off
        [Test]
        public void ChangingOutput_ChangesNoProvidersFile()
        {
            Write(General, GeneralText.Replace("Notifications # mine", "Ntfy"));
            Write(Email, EmailText);
            Write(Ntfy, "enabled: true\n" + NtfyText);
            Write(Pushover, "enabled: false\n");
            Write(Path.Join(Folder, "Mine.yaml"), SearchText);
            string[] Providers = { Email, Ntfy, Pushover };
            string[] Before = Providers.Select(Text).ToArray();
            foreach (OutputType Next in new[] { OutputType.Notifications, OutputType.Ntfy, OutputType.Email, OutputType.Notifications, OutputType.Console })
            {
                GeneralSettingsViewModel Form = Settings().General;
                Form.OutputTo.Selected = Form.OutputTo.Choices.Single(C => C.Value.Equals(Next));
                Form.Save();
                Assert.That(Form.StatusIsError, Is.False, Form.StatusText);
                Assert.That(Text(General), Does.StartWith("outputTo: " + Next + "\n"));
            }
            Assert.That(Providers.Select(Text), Is.EqualTo(Before));
            Assert.That(Providers.Where(P => File.Exists(P + ".bak")), Is.Empty);
        }

        // ---- the providers' lines under Output ----

        private string[] Lines(string Output)
        {
            Write(General, GeneralText.Replace("Notifications # mine", Output));
            GeneralSettingsViewModel Form = Settings().General;
            Assert.That(Form.ProviderLines.All(L => L.Text.StartsWith(L.Severity + ": ", StringComparison.Ordinal)), Is.True, "each line says its severity");
            return Form.ProviderLines.Select(L => L.Text).ToArray();
        }

        [Test]
        public void TheProvidersLines_SayEachOnesState_EmailsOnlyWhereItsSwitchDecides()
        {
            const string NoEmail = "Info: Email.yaml does not exist, so email is off. To add email notifications, choose Email.yaml above.";
            const string NoPushover = "Info: Pushover.yaml does not exist, so Pushover is off. To add Pushover notifications, choose Pushover.yaml above.";
            const string NoOpenClaw = "Info: OpenClaw.yaml does not exist, so OpenClaw is off. To add OpenClaw notifications, choose OpenClaw.yaml above.";
            const string NoWebhook = "Info: Webhook.yaml does not exist, so the webhook is off. To add webhook notifications, choose Webhook.yaml above.";
            Assert.That(Lines("Notifications"), Is.EqualTo(new[] { NoEmail, NoPushover, NoOpenClaw, NoWebhook }));
            foreach (string Other in new[] { "Email", "Ntfy", "Console", "HtmlFile" })
            {
                Assert.That(Lines(Other), Is.EqualTo(new[] { NoPushover, NoOpenClaw, NoWebhook }), Other + ": email's switch decides nothing there");
            }
            Assert.That(Directory.GetFiles(Folder).Select(Path.GetFileName), Is.EqualTo(new[] { "General.yaml" }), "a look creates nothing");

            (string Token, string User) = (PushoverPublishTests.Made(), PushoverPublishTests.Made());
            Write(Email, EmailText + "enabled: true\n");
            Write(Pushover, "enabled: true\nappToken: " + Token + "\nuserKey: " + User + "\n");
            Assert.That(Lines("Notifications"), Is.EqualTo(new[]
            {
                "Info: Email.yaml: email is on. With Output Notifications, Campertron sends new results with it.",
                "Info: Pushover.yaml: Pushover is on. With Output Notifications, Campertron sends new results with it.", NoOpenClaw, NoWebhook
            }));
            Assert.That(Lines("Email"), Is.EqualTo(new[] { "Warning: Pushover.yaml: Pushover is on, but Output Email does not use it: only Output Notifications sends with Pushover.", NoOpenClaw, NoWebhook }));

            Write(Email, EmailText);
            Write(Pushover, "enabled: false\nappToken: " + Token + "\n");
            Assert.That(Lines("Notifications"), Is.EqualTo(new[] { "Info: Email.yaml: email is off.", "Info: Pushover.yaml: Pushover is off.", NoOpenClaw, NoWebhook }));

            string Wrong = Token[1..];
            Write(Pushover, "enabled: true\nappToken: " + Wrong + "\n");
            string Refused = Lines("Notifications")[1];
            Assert.That(Refused, Does.StartWith("Error: Pushover.yaml: appToken must be 30 letters and digits"));
            Assert.That(Refused.Contains(Wrong, StringComparison.Ordinal), Is.False);
        }

        // what the start would refuse is said at outputTo, as for the other two
        [Test]
        public void TheGeneralForm_SaysWhatTheStartWouldRefuse_InItsWords()
        {
            Write(General, GeneralText);
            Write(Path.Join(Folder, "Mine.yaml"), SearchText);
            GeneralSettingsViewModel Form = Settings().General;
            Assert.That(Form.OutputTo.MessageText, Is.EqualTo("Warning: With Output Notifications, Campertron refuses to start, because no notification provider is turned on. "
                + "Turn Enabled on in Email.yaml, Ntfy.yaml, Pushover.yaml, OpenClaw.yaml or Webhook.yaml for each one you want and save it, or choose Output Email or Ntfy."));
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
            Assert.That(Settings().Email.OutputExplanation, Is.EqualTo("Output is Notifications, and Enabled is off here: the monitoring sends no email. Until you turn it on a missing setting is a warning, but a value that is not valid still blocks saving."));
        }

        // email's switch in its form: off unless the file says on, changed only by the user, and nothing to Output Email
        [Test]
        public void TheEmailForm_ShowsItsSwitch_OffUnlessTheFileSaysOn_AndOutputEmailNeverNeedsIt()
        {
            Write(General, GeneralText.Replace("Notifications # mine", "Email"));
            Write(Email, EmailText);
            Write(Path.Join(Folder, "Mine.yaml"), SearchText);
            SettingsViewModel All = Settings();
            Assert.That((All.Email.Enabled.Key, All.Email.Enabled.IsChecked, All.Email.IsDirty), Is.EqualTo(("enabled", false, false)));
            Assert.That(All.Email.FieldList.First(), Is.SameAs(All.Email.Enabled));
            Assert.That(All.Email.OutputExplanation, Is.EqualTo("Output is Email, so these settings are needed: problems block saving."), "complete and not on: in use all the same");
            Assert.That(All.General.OutputTo.IsError, Is.False, All.General.OutputTo.MessageText);

            // any other setting saved leaves the switch out of the file, as it was
            All.Email.SmtpPort.Text = "465";
            All.Email.Save();
            Assert.That(Text(Email), Is.EqualTo(EmailText.Replace("587", "465")));

            All.Email.Enabled.IsChecked = true;
            All.Email.Enabled.IsChecked = false;
            Assert.That(All.Email.IsDirty, Is.False, "back to what the file means");
            Assert.That(All.Email.PreviewText, Does.Not.Contain("F0rm-S3cret"));
        }

        // the guided setup keeps its two methods (D202) and does not say that Notifications is no monitoring
        // the password file's problem is an error only where the monitoring would read it: with Output Email always, with Output
        // Notifications while email is on there (shown or saved), else a warning (D75's rule)
        [TestCase("Email", "", "Error")]
        [TestCase("Notifications", "", "Warning")]
        [TestCase("Notifications", "enabled: true\n", "Error")]
        [TestCase("Ntfy", "enabled: true\n", "Warning")]
        public void ThePasswordFilesProblem_IsAnErrorOnlyWhereTheMonitoringReadsIt(string Output, string Switch, string Severity)
        {
            Write(General, GeneralText.Replace("Notifications", Output));
            Write(Email, Switch + EmailText + "smtpPasswordFile: " + Path.Join(Path.GetFullPath(Folder), "absent_password") + "\n");
            EmailSettingsViewModel Form = Settings().Email;
            Assert.That(Form.SmtpPasswordFile.MessageText, Does.StartWith(Severity + ": ").And.Contain("absent_password doesn't exist on this computer"));
            if (Output == "Notifications" && Switch.Length == 0)
            {
                Form.Enabled.IsChecked = true;
                Assert.That(Form.SmtpPasswordFile.MessageText, Does.StartWith("Error: "), "turned on in the form, before a save");
            }
        }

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

        // the interactive console's line judges it by the start's own checks: a provider that is on, its files and a search
        [Test]
        public void TheInteractiveSummary_SaysWhetherTheStartWouldAcceptNotifications()
        {
            string Refuses = InteractiveSettingsWording.MonitoringRefuses("Notifications"), Accepts = InteractiveSettingsWording.MonitoringAccepts("Notifications");
            Assert.That(SummaryOf(GeneralText), Is.EqualTo(Refuses), "nothing is on");
            Write(Ntfy, "enabled: true\n" + NtfyText);
            Assert.That(SummaryOf(GeneralText), Is.EqualTo(Refuses), "no search to check");
            Write(Path.Join(Folder, "Mine.yaml"), SearchText);
            Assert.That(SummaryOf(GeneralText), Is.EqualTo(Accepts));
            Write(Pushover, "enabled: true\n");
            Assert.That(SummaryOf(GeneralText), Is.EqualTo(Refuses), "a provider that is on without its credentials");
        }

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
