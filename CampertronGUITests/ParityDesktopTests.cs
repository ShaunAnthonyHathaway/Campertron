using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Campertron.ViewModels;
using Campertron.Views;
using CampertronLibrary.function.Forms;
using CampertronParity;
using static CampertronGUITests.GuiTestHelpers;

namespace CampertronGUITests
{
    // v0.4.0's phase 24: the pairwise parity suite in the desktop GUI. Every step of ParityScenarios through the real window's
    // own controls (its text boxes, check boxes, combo boxes, list rows and buttons, by their names): the file as another
    // interface left it, the same entries, and the file, its backup and the form's sentence that ParityGolden writes out, which
    // the interactive console and the web UI must leave too (ParityConsoleTests, ParityWebTests). The SMTP password is never
    // given to the window's texts or to accessibility clients. Nothing is sent, searched or started.
    public class ParityDesktopTests
    {
        private string Folder = string.Empty;

        [SetUp]
        public void CreateFolder()
        {
            Folder = Path.Join(GuiTestEnvironment.Root, "parity-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Folder);
        }

        [TearDown]
        public void DeleteFolder()
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            if (Directory.Exists(Folder))
            {
                Directory.Delete(Folder, true);
            }
        }

        private static void Settle(Window Window)
        {
            Dispatcher.UIThread.RunJobs();
            Window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
        }

        private static T In<T>(Control Root, string Name) where T : Control =>
            Root.GetVisualDescendants().OfType<T>().SingleOrDefault(C => C.Name == Name) ?? throw new AssertionException(Name + " not found in " + Root.Name);

        // the window's control of each setting a step enters, by its name in the window
        private static readonly Dictionary<string, string> Controls = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["outputTo"] = "OutputToComboBox", ["autoRefresh"] = "AutoRefreshCheckBox", ["refreshRidbDataDayInterval"] = "RefreshIntervalBox",
            ["smtpServer"] = "SmtpServerBox", ["smtpPort"] = "SmtpPortBox", ["smtpUsername"] = "SmtpUsernameBox", ["smtpPassword"] = "SmtpPasswordBox", ["sendFromAddress"] = "SendFromAddressBox",
            ["enabled"] = "NtfyEnabledCheckBox", ["server"] = "NtfyServerBox", ["topic"] = "NtfyTopicBox", ["priority"] = "NtfyPriorityComboBox", ["timeoutSeconds"] = "NtfyTimeoutBox",
            ["displayName"] = "DisplayNameBox", ["autoRun"] = "AutoRunCheckBox", ["totalHumans"] = "TotalHumansBox", ["searchBy"] = "SearchByComboBox", ["consecutiveDays"] = "ConsecutiveDaysBox",
            ["stayAtOneCampsite"] = "StayAtOneCampsiteCheckBox"
        };
        // a list's Add button and its rows' box (the dates' list is the shared list view)
        private static readonly Dictionary<string, (string Add, string Row)> Lists = new Dictionary<string, (string, string)>(StringComparer.Ordinal)
        {
            ["sendToAddressList"] = ("AddRecipientButton", "RecipientBox"), ["tags"] = ("AddTagButton", "TagBox"), ["searchValueDates"] = ("AddButton", "RowBox")
        };

        // the window on the step's file: its editor and the form it shows
        private (MainWindow Window, Control Editor, SettingsFileViewModel Form) Show(string FileName)
        {
            File.Copy(GuiTestEnvironment.DbFile, Path.Join(Folder, "RecreationDotOrg.db"), overwrite: true);
            var ViewModel = new MainWindowViewModel(() => new CampertronInternalConfig { ConfigPath = Folder });
            var (Window, _) = ShowMainWindow(ViewModel);
            WaitForState(ViewModel, StartupState.Ready);
            if (FileName == ParityScenarios.SearchFile)
            {
                Tabs(Window).SelectedIndex = MainWindow.SearchesTabIndex;
                Settle(Window);
                SearchesViewModel Searches = ViewModel.Searches!;
                Searches.SelectedFile = Searches.Files.Single(F => F.FileName == FileName);
                Settle(Window);
                return (Window, In<Control>(Named<SearchesView>(Window, "SearchesContent"), "SearchEditor"), Searches.SelectedFile);
            }
            Tabs(Window).SelectedIndex = MainWindow.SettingsTabIndex;
            Settle(Window);
            SettingsViewModel Settings = ViewModel.Settings!;
            string EditorName;
            SettingsFileViewModel Form;
            switch (FileName)
            {
                case "Email.yaml":
                    Settings.IsEmailSelected = true;
                    (EditorName, Form) = ("EmailEditor", Settings.Email);
                    break;
                case "Ntfy.yaml":
                    Settings.IsNtfySelected = true;
                    (EditorName, Form) = ("NtfyEditor", Settings.Ntfy);
                    break;
                default:
                    (EditorName, Form) = ("GeneralEditor", Settings.General);
                    break;
            }
            Settle(Window);
            Control Editor = In<Control>(Named<SettingsView>(Window, "SettingsContent"), EditorName);
            Assert.That(Editor.IsEffectivelyVisible, Is.True, EditorName);
            return (Window, Editor, Form);
        }

        private static void Click(Window Window, Button Button)
        {
            Assert.That(Button.IsEffectivelyVisible && Button.IsEffectivelyEnabled, Is.True, Button.Name + " can't be pressed");
            Button.Command!.Execute(Button.CommandParameter);
            Settle(Window);
        }

        // one entry, made in the window's own control
        private static void Enter(Window Window, Control Editor, ParityEdit Edit)
        {
            switch (Edit.Kind)
            {
                case ParityKind.Text:
                case ParityKind.Secret:
                    TextBox Box = In<TextBox>(Editor, Controls[Edit.Key]);
                    Assert.That(Box.IsEffectivelyVisible && Box.IsEffectivelyEnabled, Is.True, Box.Name);
                    Assert.That(Box is SecretTextBox, Is.EqualTo(Edit.Kind == ParityKind.Secret), "only the password's box hides what is typed");
                    Box.Text = Edit.Value;
                    break;
                case ParityKind.Check:
                    CheckBox Check = Edit.Key.StartsWith("show", StringComparison.Ordinal)
                        ? Editor.GetVisualDescendants().OfType<CheckBox>().Single(C => C.Name == "WeekdayCheckBox" && (C.DataContext as BoolSettingField)?.Key == Edit.Key)
                        : In<CheckBox>(Editor, Controls[Edit.Key]);
                    Assert.That(Check.IsEffectivelyVisible && Check.IsEffectivelyEnabled, Is.True, Check.Name);
                    Check.IsChecked = Edit.Value == "true";
                    break;
                case ParityKind.Choice:
                    ComboBox Combo = In<ComboBox>(Editor, Controls[Edit.Key]);
                    Assert.That(Combo.IsEffectivelyVisible && Combo.IsEffectivelyEnabled, Is.True, Combo.Name);
                    Combo.SelectedItem = Combo.Items.Cast<SettingChoice>().Single(C => C.Value.ToString() == Edit.Value);
                    break;
                case ParityKind.AddRow:
                    (string Add, string Row) = Lists[Edit.Key];
                    Control ListRoot = Edit.Key == "searchValueDates"
                        ? Editor.GetVisualDescendants().OfType<ListFieldView>().Single(V => (V.DataContext as ListSettingField)?.Key == Edit.Key)
                        : Editor;
                    Click(Window, In<Button>(ListRoot, Add));
                    ListRoot.GetVisualDescendants().OfType<TextBox>().Last(B => B.Name == Row).Text = Edit.Value;
                    break;
                case ParityKind.Campground:
                    In<TextBox>(Editor, "CampgroundIdBox").Text = Edit.Value;
                    Settle(Window);
                    Click(Window, In<Button>(Editor, "UseCampgroundIdButton"));
                    break;
            }
            Settle(Window);
        }

        private static IEnumerable<string> Steps => ParityScenarios.Steps.Select(S => S.Name);

        [AvaloniaTest]
        [TestCaseSource(nameof(Steps))]
        public void TheDesktopGUI_LeavesTheFileItsBackupAndTheFormsSentence_AsEveryInterfaceDoes(string Name)
        {
            ParityStep Step = ParityScenarios.Steps.Single(S => S.Name == Name);
            string Target = Path.Join(Folder, Step.File);
            File.WriteAllText(Path.Join(Folder, "General.yaml"), ParityScenarios.GeneralBefore);
            if (Step.Before != null)
            {
                File.WriteAllText(Target, Step.Before);
            }
            (MainWindow Window, Control Editor, SettingsFileViewModel Form) = Show(Step.File);
            if (Step.External != null)
            {
                File.WriteAllText(Target, Step.External);
                Click(Window, In<Button>(Editor, "ReloadButton"));
            }
            foreach (ParityEdit Edit in Step.Edits)
            {
                Enter(Window, Editor, Edit);
            }
            string? Shown;
            switch (Step.Action)
            {
                case ParityAction.Create:
                    Click(Window, In<Button>(Editor, "CreateButton"));
                    Shown = In<TextBlock>(Editor, "StatusText").Text;
                    break;
                case ParityAction.Revert:
                    Click(Window, In<Button>(Editor, "RevertButton"));
                    Shown = In<TextBlock>(Editor, "StatusText").Text;
                    break;
                case ParityAction.Refused:
                    //the field's own error: the window shows it at the field and offers no Save
                    Assert.That(In<Button>(Editor, "SaveButton").IsEffectivelyEnabled, Is.False, "no Save while a field refuses its entry");
                    Shown = string.Join("\n", Editor.GetVisualDescendants().OfType<TextBlock>().Where(B => B.IsEffectivelyVisible).Select(B => B.Text));
                    break;
                default:
                    Click(Window, In<Button>(Editor, "SaveButton"));
                    Shown = In<TextBlock>(Editor, "StatusText").Text;
                    break;
            }

            Assert.That(File.ReadAllText(Target), Is.EqualTo(Step.After), "the file");
            Assert.That(File.Exists(Target + ".bak") ? File.ReadAllText(Target + ".bak") : null, Is.EqualTo(Step.Backup), "its backup");
            Assert.That(Shown, Does.Contain(Step.Status), "the form's sentence");
            List<string> Texts = SettingsEditorTests.Exposed(Window);
            Assert.That(Texts.Count, Is.GreaterThan(100), "the scan saw the window");
            Assert.That(Texts.Any(T => T.Contains(ParityScenarios.FirstPassword, StringComparison.Ordinal) || T.Contains(ParityScenarios.SecondPassword, StringComparison.Ordinal)), Is.False,
                "the window showed or announced the SMTP password (not repeated here)");
            Assert.That(File.Exists(Path.Join(Folder, "Camp.History")) || File.Exists(Path.Join(Folder, "Campertron.monitoring.lock")), Is.False, "no monitoring");
            Window.Close();
            Dispatcher.UIThread.RunJobs();
        }

        // a search file with a setting this version does not know: the window lets nothing of it be entered or saved, says why
        // in the form's words, and leaves the file as it is
        [AvaloniaTest]
        public void ASearchFileWithAnUnknownSetting_IsNotEditedByTheDesktopGUI_WhichSaysWhy()
        {
            string Target = Path.Join(Folder, ParityScenarios.SearchFile);
            File.WriteAllText(Path.Join(Folder, "General.yaml"), ParityScenarios.GeneralBefore);
            File.WriteAllText(Target, ParityScenarios.UnknownKeySearch);
            (MainWindow Window, Control Editor, SettingsFileViewModel Form) = Show(ParityScenarios.SearchFile);

            List<string?> Shown = Editor.GetVisualDescendants().OfType<TextBlock>().Where(B => B.IsEffectivelyVisible).Select(B => B.Text).ToList();
            Assert.That(Shown, Has.Some.Contains(ParityGolden.UnknownKeyState), "the form's state");
            Assert.That(Shown, Has.Some.Contains(ParityGolden.UnknownKeyNotice.Substring("Error: ".Length)), "the file's problem");
            Assert.That(In<TextBox>(Editor, "TotalHumansBox").IsEffectivelyEnabled, Is.False, "nothing can be entered");
            Assert.That(In<Button>(Editor, "SaveButton").IsEffectivelyEnabled, Is.False, "nothing can be saved");
            Assert.That(File.ReadAllText(Target), Is.EqualTo(ParityScenarios.UnknownKeySearch));
            Assert.That(File.Exists(Target + ".bak"), Is.False);
            Window.Close();
            Dispatcher.UIThread.RunJobs();
        }
    }
}
