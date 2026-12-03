using System.Net.Mail;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.Interactive;
using CampertronLibrary.function.Interactive.Searches;
using CampertronParity;
using CampertronUnitTests.function.Base;
using CampertronUnitTests.function.Parity;

namespace CampertronUnitTests.function.Interactive
{
    // v0.4.0's phase 24: the pairwise parity suite in the interactive console. Every step of ParityScenarios through the real
    // console's menus and questions at a scripted terminal (CampertronConsole --interactive's own code, InteractiveConsole.Run):
    // the file as another interface left it, the same entries, and the file, its backup and the form's sentence that
    // ParityGolden writes out, which the desktop GUI and the web UI must leave too. A choice is taken by its label exactly, a
    // field by the form's own name for it; nothing is sent, searched or started, and no secret is written to the terminal.
    public class ParityConsoleTests : ConfigEditTestBase
    {
        private string Scratch = string.Empty;
        private Action<EmailConfig, MailMessage> OriginalSend = null!;
        private Func<HttpMessageHandler> OriginalHandler = null!;
        private Func<string, bool> OriginalPrepared = null!;
        private Func<string, List<CampgroundPickerEntry>> OriginalCampgrounds = null!;
        private Func<string, string, CampgroundFilterChoices> OriginalChoices = null!;
        private Func<string, string> OriginalState = null!;
        private int Sends;

        [SetUp]
        public void Seams()
        {
            Scratch = Path.Join(Path.GetTempPath(), "CampertronParityConsole-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Scratch);
            OriginalSend = CampsiteConfig.SendResultsEmail;
            OriginalHandler = NtfyPublisher.CreateHandler;
            OriginalPrepared = InteractiveSearches.DataPrepared;
            OriginalCampgrounds = InteractiveSearches.ReadCampgrounds;
            OriginalChoices = InteractiveSearches.ReadFilterChoices;
            OriginalState = InteractiveSearches.DatabaseState;
            Sends = 0;
            CampsiteConfig.SendResultsEmail = (Settings, Message) => Sends++;
            NtfyPublisher.CreateHandler = () => throw new InvalidOperationException("no notification is published by a parity step");
            InteractiveSearches.DataPrepared = Folder_ => true;
            InteractiveSearches.ReadCampgrounds = Folder_ => ParityForms.Campgrounds;
            InteractiveSearches.ReadFilterChoices = (Folder_, Id) => ParityForms.Choices(Id);
            InteractiveSearches.DatabaseState = Folder_ => "db";
        }

        [TearDown]
        public void RestoreSeams()
        {
            CampsiteConfig.SendResultsEmail = OriginalSend;
            NtfyPublisher.CreateHandler = OriginalHandler;
            InteractiveSearches.DataPrepared = OriginalPrepared;
            InteractiveSearches.ReadCampgrounds = OriginalCampgrounds;
            InteractiveSearches.ReadFilterChoices = OriginalChoices;
            InteractiveSearches.DatabaseState = OriginalState;
            if (Directory.Exists(Scratch))
            {
                Directory.Delete(Scratch, true);
            }
        }

        private static Pick P(string Label) => new Pick(Label);
        private static TerminalInput L(string Text) => TerminalInput.Line(Text);
        private static readonly TerminalInput Yes = TerminalInput.Line("y");
        private static readonly TerminalInput No = TerminalInput.Line("n");

        private int Run(MenuTerminal Terminal) => InteractiveConsole.Run(new InteractiveSession(Terminal, typeof(InteractiveConsole).Assembly, () => ParityForms.Now,
            () => new CampertronInternalConfig { ConfigPath = Folder, CachePath = Path.Join(Scratch, "cache") }));

        // the way into the file's form from the main menu, and the way out to Exit
        private (object[] Into, object[] Out, string Back) Ways(string FileName)
        {
            switch (FileName)
            {
                case "General.yaml":
                    return (new object[] { P("Settings"), P("General settings") }, new object[] { P("Back to Settings"), P("Back to the main menu"), P("Exit") }, "Back to Settings");
                case "Email.yaml":
                    return (new object[] { P("Notifications"), P("Email") }, new object[] { P("Back to Notifications"), P("Back to the main menu"), P("Exit") }, "Back to Notifications");
                case "Ntfy.yaml":
                    return (new object[] { P("Notifications"), P("ntfy") }, new object[] { P("Back to Notifications"), P("Back to the main menu"), P("Exit") }, "Back to Notifications");
                default:
                    SearchFileViewModel Listed = ParityForms.Searches(Folder).Files.Single(F => F.FileName == FileName);
                    return (new object[] { P("Searches"), P(InteractiveSearchesWording.File(Listed.FileName, Listed.ListDetails, Listed.ListStatus)) },
                        new object[] { P("Back to Searches"), P("Back to the main menu"), P("Exit") }, "Back to Searches");
            }
        }

        // one entry, as the console asks for it: the field by the form's own name, a choice by its own label
        private static IEnumerable<object> Entries(SettingsFileViewModel Form, ParityEdit Edit)
        {
            SettingField Field = Form.FieldList.Single(F => F.Key == Edit.Key);
            string Change = "Change " + Field.AccessibleName;
            switch (Edit.Kind)
            {
                case ParityKind.Text:
                case ParityKind.Secret:
                    return new object[] { P(Change), L(Edit.Value) };
                case ParityKind.Check when Edit.Key.StartsWith("show", StringComparison.Ordinal):
                    //a day of the week: its line toggles it
                    return new object[] { P("Change Days of the week"), P(Field.AccessibleName + ": " + (((BoolSettingField)Field).IsChecked ? "checked" : "not checked")), P("Done") };
                case ParityKind.Check:
                    return new object[] { P(Change), Edit.Value == "true" ? Yes : No };
                case ParityKind.Choice:
                    return new object[] { P(Change), P(((ChoiceSettingField)Field).Choices.Single(C => C.Value.ToString() == Edit.Value).Label) };
                case ParityKind.AddRow:
                    return new object[] { P(Change), P(((ListSettingField)Field).AddLabel), L(Edit.Value), P("Done") };
                case ParityKind.Campground:
                    return new object[] { P(Change), P("Or enter a campground ID"), L(Edit.Value), P("Done") };
                default:
                    throw new InvalidOperationException(Edit.Kind.ToString());
            }
        }

        private static IEnumerable<string> Steps => ParityScenarios.Steps.Select(S => S.Name);

        [TestCaseSource(nameof(Steps))]
        public void TheInteractiveConsole_LeavesTheFileItsBackupAndTheFormsSentence_AsEveryInterfaceDoes(string Name)
        {
            ParityStep Step = ParityScenarios.Steps.Single(S => S.Name == Name);
            string Target = Path.Join(Folder, Step.File);
            Write(General, ParityScenarios.GeneralBefore);
            if (Step.Before != null)
            {
                Write(Target, Step.Before);
            }
            (object[] Into, object[] Out, _) = Ways(Step.File);
            SettingsFileViewModel Labels = ParityForms.Open(Folder, Step.File);
            var Script = new List<object>(Into);
            if (Step.External != null)
            {
                Script.AddRange(new object[] { new Action(() => Write(Target, Step.External)), P("Reload from disk") });
            }
            foreach (ParityEdit Edit in Step.Edits)
            {
                Script.AddRange(Entries(Labels, Edit));
            }
            switch (Step.Action)
            {
                case ParityAction.Create:
                    Script.AddRange(new object[] { P("Create " + Step.File), Yes });
                    Script.AddRange(Out);
                    break;
                case ParityAction.Save:
                    Script.AddRange(new object[] { P("Save"), Yes });
                    Script.AddRange(Out);
                    break;
                case ParityAction.Refused:
                    //the field's own error: the console offers Revert and no Save
                    Script.AddRange(new object[] { new Action(() => AtTheError = Seen!.LastChoices), P("Revert changes"), Yes });
                    Script.AddRange(Out);
                    break;
                case ParityAction.Revert:
                    Script.AddRange(new object[] { P("Revert changes"), Yes });
                    Script.AddRange(Out);
                    break;
            }
            var Terminal = new MenuTerminal(Script.ToArray());
            Seen = Terminal;

            Assert.That(Run(Terminal), Is.EqualTo(0));

            if (Step.Action == ParityAction.Refused)
            {
                Assert.That(AtTheError, Does.Not.Contain("Save").And.Contain("Revert changes"), "no Save while a field refuses its entry");
            }
            Assert.That(Text(Target), Is.EqualTo(Step.After), "the file");
            Assert.That(File.Exists(Target + ".bak") ? Text(Target + ".bak") : null, Is.EqualTo(Step.Backup), "its backup");
            Assert.That(Terminal.Texts.Any(T => T.Contains(Step.Status, StringComparison.Ordinal)), Is.True, "the form's sentence: " + Step.Status);
            string All = Terminal.AllText + "\n" + Out_() + "\n" + Err;
            foreach (string Secret in new[] { ParityScenarios.FirstPassword, ParityScenarios.SecondPassword, ParityScenarios.FirstTopic, ParityScenarios.SecondTopic })
            {
                Assert.That(All.Contains(Secret, StringComparison.Ordinal), Is.False, "a password or a topic was written to the terminal (not repeated here)");
            }
            Assert.That(Sends, Is.Zero, "no email");
            Assert.That(File.Exists(Path.Join(Folder, "Camp.History")) || File.Exists(Path.Join(Folder, "Campertron.monitoring.lock")), Is.False, "no monitoring");
        }

        private string Out_() => Out.ToString();
        private MenuTerminal? Seen;
        private List<string> AtTheError = new List<string>();

        // a search file with a setting this version does not know: the console offers no change of it, says why in the form's
        // words, and leaves it as it is
        [Test]
        public void ASearchFileWithAnUnknownSetting_IsNotEditedByTheConsole_WhichSaysWhy()
        {
            string Target = Path.Join(Folder, ParityScenarios.SearchFile);
            Write(General, ParityScenarios.GeneralBefore);
            Write(Target, ParityScenarios.UnknownKeySearch);
            (object[] Into, object[] Out, _) = Ways(ParityScenarios.SearchFile);
            var Terminal = new MenuTerminal(Into.Concat(Out).ToArray());

            Assert.That(Run(Terminal), Is.EqualTo(0));

            Assert.That(Terminal.Texts.Any(T => T.Contains(ParityGolden.UnknownKeyState, StringComparison.Ordinal)), Is.True, "the form's state");
            Assert.That(Terminal.Texts.Any(T => T.Contains(ParityGolden.UnknownKeyNotice.Substring("Error: ".Length), StringComparison.Ordinal)), Is.True, "the file's problem");
            Assert.That(Terminal.Menus.SelectMany(M => M.Choices).Where(C => C.StartsWith("Change ", StringComparison.Ordinal) || C == "Save"), Is.Empty, "nothing to change or save");
            Assert.That(Text(Target), Is.EqualTo(ParityScenarios.UnknownKeySearch));
            Assert.That(File.Exists(Target + ".bak"), Is.False);
        }
    }
}
