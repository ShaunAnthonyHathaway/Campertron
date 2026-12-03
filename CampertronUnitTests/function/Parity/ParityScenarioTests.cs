using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;
using CampertronParity;

namespace CampertronUnitTests.function.Parity
{
    // v0.4.0's phase 24: the pairwise parity suite's anchor. Every step of ParityScenarios through the shared form itself, with
    // no interface: the file, its backup and the form's sentence are the ones written out in ParityGolden, which the interactive
    // console, the desktop GUI and the web UI must each leave too (ParityConsoleTests, ParityDesktopTests, ParityWebTests). The
    // steps chain: one step's After is the next one's Before. What each saved file means to the loader is asserted here once.
    public class ParityScenarioTests
    {
        private string Folder = string.Empty;

        [SetUp]
        public void CreateFolder()
        {
            Folder = Path.Join(Path.GetTempPath(), "CampertronParity-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Folder);
        }

        [TearDown]
        public void DeleteFolder()
        {
            if (Directory.Exists(Folder))
            {
                Directory.Delete(Folder, true);
            }
        }

        private SettingsFileViewModel FormOf(ParityStep Step) => ParityForms.Open(Folder, Step.File);

        internal static void Apply(SettingsFileViewModel Form, ParityEdit Edit)
        {
            SettingField Field = Form.FieldList.Single(F => F.Key == Edit.Key);
            switch (Edit.Kind)
            {
                case ParityKind.Text:
                case ParityKind.Secret:
                    ((TextSettingField)Field).Text = Edit.Value;
                    break;
                case ParityKind.Check:
                    ((BoolSettingField)Field).IsChecked = Edit.Value == "true";
                    break;
                case ParityKind.Choice:
                    var Choice = (ChoiceSettingField)Field;
                    Choice.Selected = Choice.Choices.Single(C => C.Value.ToString() == Edit.Value);
                    break;
                case ParityKind.AddRow:
                    var List = (ListSettingField)Field;
                    List.AddCommand.Execute(null);
                    List.Rows[^1].Text = Edit.Value;
                    break;
                case ParityKind.Campground:
                    var Picker = (CampgroundSettingField)Field;
                    Picker.TypedId = Edit.Value;
                    Picker.UseTypedId();
                    break;
            }
        }

        private (string? After, string? Backup, string? Status) Run(ParityStep Step, string? Before)
        {
            File.WriteAllText(Path.Join(Folder, "General.yaml"), ParityScenarios.GeneralBefore);
            string Target = Path.Join(Folder, Step.File);
            if (Before != null)
            {
                File.WriteAllText(Target, Before);
            }
            SettingsFileViewModel Form = FormOf(Step);
            if (Step.External != null)
            {
                File.WriteAllText(Target, Step.External);
                Form.ReloadCommand.Execute(null);
            }
            foreach (ParityEdit Edit in Step.Edits)
            {
                Apply(Form, Edit);
            }
            switch (Step.Action)
            {
                case ParityAction.Create:
                    Form.CreateCommand.Execute(null);
                    break;
                case ParityAction.Revert:
                    Form.Revert();
                    break;
                default:
                    Form.Save();
                    break;
            }
            string? Sentence = Form.StatusText;
            if (Step.Action == ParityAction.Refused)
            {
                //the field's own error is what every interface shows; the form's answer to a Save is the web UI's
                Assert.That(Sentence, Is.EqualTo(ParityGolden.Refused), "the form's answer to Save");
                Sentence = Form.FieldList.OfType<TextSettingField>().Single(F => F.InputError != null).InputError;
            }
            return (File.Exists(Target) ? File.ReadAllText(Target) : null, File.Exists(Target + ".bak") ? File.ReadAllText(Target + ".bak") : null, Sentence);
        }

        private static IEnumerable<string> Steps => ParityScenarios.Steps.Select(S => S.Name);

        [TestCaseSource(nameof(Steps))]
        public void TheSharedForm_LeavesTheFileItsBackupAndItsSentence_AsWrittenOut(string Name)
        {
            ParityStep Step = ParityScenarios.Steps.Single(S => S.Name == Name);
            (string? After, string? Backup, string? Status) = Run(Step, Step.Before);
            Assert.That(After, Is.EqualTo(Step.After), "the file");
            Assert.That(Backup, Is.EqualTo(Step.Backup), "its backup");
            Assert.That(Status, Is.EqualTo(Step.Status), "the form's sentence");
        }

        // what the saved files mean to the loader every start uses (Yaml.LoadSettingsText): the state the bytes stand for
        [Test]
        public void TheSavedFiles_MeanTheSameToTheLoader()
        {
            GeneralConfig General = Yaml.LoadSettingsText<GeneralConfig>(ParityGolden.GeneralEdit);
            Assert.That((General.OutputTo, General.AutoRefresh, General.RefreshRidbDataDayInterval), Is.EqualTo((OutputType.HtmlFile, true, 7.5)));
            EmailConfig Email = Yaml.LoadSettingsText<EmailConfig>(ParityGolden.EmailReplacePassword);
            Assert.That((Email.SmtpServer, Email.SmtpPort, Email.SmtpUsername, Email.SmtpPassword == ParityScenarios.SecondPassword, Email.SendFromAddress),
                Is.EqualTo(("mail.example.invalid", 465, "parity-user", true, "from@example.invalid")));
            Assert.That(Email.SendToAddressList, Is.EqualTo(new[] { "one@example.invalid" }));
            Assert.That(Yaml.LoadSettingsText<EmailConfig>(ParityGolden.EmailReplacePasswordBackup).SmtpPassword, Is.Empty, "the backup holds no password (D111)");
            NtfyConfig Ntfy = Yaml.LoadSettingsText<NtfyConfig>(ParityGolden.NtfyReplaceTopic);
            Assert.That((Ntfy.Enabled, Ntfy.Server, Ntfy.Topic == ParityScenarios.SecondTopic, Ntfy.Priority, Ntfy.TimeoutSeconds), Is.EqualTo((true, "https://ntfy.example.invalid", true, NtfyPriority.High, 45)));
            Assert.That(Ntfy.Tags, Is.EqualTo(new[] { "tent" }));
            Assert.That(Yaml.LoadSettingsText<NtfyConfig>(ParityGolden.NtfyReplaceTopicBackup).Topic, Is.Empty, "the backup holds no topic (D112)");
            CampertronConfig Fixed = Yaml.LoadSettingsText<CampertronConfig>(ParityGolden.SearchFixedStay), Moving = Yaml.LoadSettingsText<CampertronConfig>(ParityGolden.SearchMovingStay);
            Assert.That((Fixed.DisplayName, Fixed.AutoRun, Fixed.CampgroundID == ParityScenarios.CampgroundId, Fixed.TotalHumans, Fixed.SearchBy, Fixed.ConsecutiveDays, Fixed.ShowMonday, Fixed.ShowTuesday, Fixed.StayAtOneCampsite),
                Is.EqualTo(("Parity trip", true, true, (int?)4, SearchTypes.SpecificDates, 2, false, true, true)));
            Assert.That(Fixed.SearchValueDates, Is.EqualTo(new[] { "2099-07-04" }));
            Assert.That(Moving.StayAtOneCampsite, Is.False, "across campsites (D160)");
            CampertronConfig Old = Yaml.LoadSettingsText<CampertronConfig>(ParityGolden.OldSearchEdit);
            Assert.That((Old.TotalHumans, Old.StayAtOneCampsite, Old.IncludeSites), Is.EqualTo(((int?)3, false, (List<string>?)null)), "an older file: across campsites, its missing lists not written");
            Assert.That(ParityGolden.OldSearchEdit, Does.Not.Contain("stayAtOneCampsite").And.Not.Contain("filterMatching").And.Not.Contain("includeSites"), "no newer setting was added to it");
            CampertronConfig Blank = Yaml.LoadSettingsText<CampertronConfig>(ParityScenarios.Blank);
            Assert.That((Blank.DisplayName, Blank.AutoRun, Blank.CampgroundID, Blank.TotalHumans, Blank.StayAtOneCampsite), Is.EqualTo(((string?)null, false, (string?)null, (int?)null, false)), "the blank search (D161)");
        }

        // a file with a setting this version does not know: the form does not edit it, says why, and leaves it as it is
        [Test]
        public void ASearchFileWithAnUnknownSetting_IsNotEditable_AndIsLeftAsItIs()
        {
            File.WriteAllText(Path.Join(Folder, "General.yaml"), ParityScenarios.GeneralBefore);
            string Target = Path.Join(Folder, ParityScenarios.SearchFile);
            File.WriteAllText(Target, ParityScenarios.UnknownKeySearch);
            SettingsFileViewModel Form = FormOf(ParityScenarios.Steps.First(S => S.IsSearch));
            Assert.That((Form.IsEditable, Form.StateText), Is.EqualTo((false, ParityGolden.UnknownKeyState)));
            Assert.That(string.Join(" | ", Form.FileNotices.Select(N => N.Severity + ": " + N.Message)), Is.EqualTo(ParityGolden.UnknownKeyNotice));
            Form.Save();
            Assert.That(File.ReadAllText(Target), Is.EqualTo(ParityScenarios.UnknownKeySearch));
            Assert.That(File.Exists(Target + ".bak"), Is.False);
        }

        // the scenarios found: each step from the file the one before it left, written out for ParityGolden (run by hand only)
        [Test, Explicit("writes the scenarios' outcomes into CAMPERTRON_PARITY_DUMP")]
        public void Discover()
        {
            string? Dump = Environment.GetEnvironmentVariable("CAMPERTRON_PARITY_DUMP");
            Assume.That(Dump, Is.Not.Null.And.Not.Empty);
            var Last = new Dictionary<string, string?>();
            var Lines = new List<string>();
            foreach (ParityStep Step in ParityScenarios.Steps)
            {
                DeleteFolder();
                CreateFolder();
                string? Before = Step.Before == "?" ? Last[Step.File] : Step.Before;
                (string? After, string? Backup, string? Status) = Run(Step, Before);
                Last[Step.File] = After;
                Lines.Add(Step.Name + "\tAFTER\t" + System.Text.Json.JsonSerializer.Serialize(After));
                Lines.Add(Step.Name + "\tBACKUP\t" + System.Text.Json.JsonSerializer.Serialize(Backup));
                Lines.Add(Step.Name + "\tSTATUS\t" + System.Text.Json.JsonSerializer.Serialize(Status));
            }
            DeleteFolder();
            CreateFolder();
            File.WriteAllText(Path.Join(Folder, "General.yaml"), ParityScenarios.GeneralBefore);
            File.WriteAllText(Path.Join(Folder, ParityScenarios.SearchFile), ParityScenarios.UnknownKeySearch);
            SettingsFileViewModel Unknown = FormOf(ParityScenarios.Steps.First(S => S.IsSearch));
            Lines.Add("Unknown\tSTATE\t" + System.Text.Json.JsonSerializer.Serialize(Unknown.StateText) + "\t" + Unknown.IsEditable + "\t" + System.Text.Json.JsonSerializer.Serialize(string.Join(" | ", Unknown.FileNotices.Select(N => N.Severity + ": " + N.Message))));
            File.WriteAllLines(Dump!, Lines);
        }
    }
    // the shared forms over a folder, with the tests' own campground list (no database)
    internal static class ParityForms
    {
        internal static readonly DateTime Now = new DateTime(2026, 12, 3, 12, 0, 0, DateTimeKind.Utc);

        internal static readonly List<CampgroundPickerEntry> Campgrounds = new List<CampgroundPickerEntry>
        {
            new CampgroundPickerEntry(new CampgroundChoice(ParityScenarios.CampgroundId, ParityScenarios.CampgroundName, "ALPHAVILLE", "UT"), "Fixture Recreation Area One"),
            new CampgroundPickerEntry(new CampgroundChoice("232447", "UPPER PINES", "YOSEMITE VALLEY", "CA"), "Yosemite National Park"),
            new CampgroundPickerEntry(new CampgroundChoice("232450", "LOWER PINES", "YOSEMITE VALLEY", "CA"), "Yosemite National Park")
        };

        internal static CampgroundFilterChoices Choices(string Id) => new CampgroundFilterChoices(Id, 3,
            new[] { new FilterChoice("Tent", 3) }, new[] { new FilterChoice("STANDARD NONELECTRIC", 3) }, new[] { new FilterChoice("001", 1) }, new[] { new FilterChoice("Shade:Yes", 2, "Shade", "Yes") });

        internal static SearchesViewModel Searches(string Folder)
        {
            var Form = new SearchesViewModel(Folder, () => Now, () => Campgrounds,
                () => new FilterChoiceSource(Choices, () => "db", Job => Job(), Job => { Job(); return Task.CompletedTask; }));
            Form.Show();
            return Form;
        }

        // the shared form of one file of the folder
        internal static SettingsFileViewModel Open(string Folder, string FileName)
        {
            if (FileName != ParityScenarios.SearchFile)
            {
                var Settings = new SettingsViewModel(Folder, () => Now);
                return FileName switch { "General.yaml" => Settings.General, "Email.yaml" => Settings.Email, "Ntfy.yaml" => Settings.Ntfy, _ => throw new InvalidOperationException(FileName) };
            }
            SearchesViewModel Form = Searches(Folder);
            Form.SelectedFile = Form.Files.Single(F => F.FileName == FileName);
            return Form.SelectedFile;
        }
    }
}
