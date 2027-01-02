using System.Net;
using System.Security.Cryptography;
using Avalonia;
using Avalonia.Automation;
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
using static CampertronGUITests.GuiTestHelpers;

namespace CampertronGUITests
{
    // OpenClaw.yaml's editor in Settings > Campertron, in the real window on the headless platform (v0.7.2, D211, D213;
    // business-rules-settings §57): what a user enters, saves and tests without a text editor; the hook token in no control, name,
    // help text or message of the window; a search file under the name; every supported size, the keyboard's order, the labels and
    // the smoke test's check. A made-up token in a temporary folder; the test notification meets a handler of the tests.
    public class OpenClawSettingsEditorTests
    {
        private const string GeneralText = "outputTo: Notifications\nrefreshRidbDataDayInterval: 30\nlastRidbDataRefresh: '2020-01-02T03:04:05.0000000Z'\nautoRefresh: false\n";
        private const string SearchText = "displayName: Mine\nautoRun: true\ncampgroundID: '232447'\ntotalHumans: 2\nsearchBy: DaysOut\nsearchValue: 7\nshowMonday: true\nconsecutiveDays: 1\n";
        private string Folder = string.Empty, Token = string.Empty;
        private bool VariableSet;
        private string OpenClaw => Path.Join(Folder, "OpenClaw.yaml");
        private string Stored(string Enabled = "true") => "enabled: " + Enabled + "\nserver: https://claw.example.invalid\ntoken: " + Token + "\n";
        private Func<HttpMessageHandler> OriginalHandler = null!;
        private Func<string, string?> OriginalEnvironment = null!;

        [SetUp]
        public void CreateFolder()
        {
            Folder = Path.Join(GuiTestEnvironment.Root, "openclaw-settings-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Folder);
            Token = "oc-" + RandomNumberGenerator.GetHexString(40, true);
            VariableSet = false;
            File.WriteAllText(Path.Join(Folder, "General.yaml"), GeneralText);
            (OriginalHandler, OriginalEnvironment) = (OpenClawPublisher.CreateHandler, BearerTokens.GetEnvironment);
            OpenClawPublisher.CreateHandler = () => throw new AssertionException("nothing is to be sent");
            BearerTokens.GetEnvironment = Name => VariableSet ? Token : null;
        }

        [TearDown]
        public void DeleteFolder()
        {
            (OpenClawPublisher.CreateHandler, BearerTokens.GetEnvironment) = (OriginalHandler, OriginalEnvironment);
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
            if (Directory.Exists(Folder))
            {
                Directory.Delete(Folder, true);
            }
        }

        private (MainWindow Window, SettingsViewModel Settings, Control View, Control Editor) Show()
        {
            File.Copy(GuiTestEnvironment.DbFile, Path.Join(Folder, "RecreationDotOrg.db"), overwrite: true);
            var ViewModel = new MainWindowViewModel(() => new CampertronInternalConfig { ConfigPath = Folder });
            var (Window, _) = ShowMainWindow(ViewModel);
            WaitForState(ViewModel, StartupState.Ready);
            Tabs(Window).SelectedIndex = MainWindow.SettingsTabIndex;
            Dispatcher.UIThread.RunJobs();
            Control View = Named<SettingsView>(Window, "SettingsContent");
            In<RadioButton>(View, "OpenClawFileButton").IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            Window.UpdateLayout();
            return (Window, ViewModel.Settings!, View, In<Control>(View, "OpenClawEditor"));
        }

        private static T In<T>(Control Root, string Name) where T : Control =>
            Root.GetVisualDescendants().OfType<T>().FirstOrDefault(c => c.Name == Name) ?? throw new AssertionException(Name + " not found in " + Root.Name);

        private static void Type(Control Editor, string Name, string Text)
        {
            In<TextBox>(Editor, Name).Text = Text;
            Dispatcher.UIThread.RunJobs();
        }

        private static void Click(Button Button)
        {
            Assert.That(Button.IsEffectivelyEnabled && Button.IsEffectivelyVisible, Is.True, Button.Name + " can't be used");
            Button.Command!.Execute(null);
            Dispatcher.UIThread.RunJobs();
        }

        private static void Close(MainWindow Window)
        {
            Window.Close();
            Dispatcher.UIThread.RunJobs();
        }

        private void AssertNowhere(MainWindow Window, string When)
        {
            List<string> Texts = SettingsEditorTests.Exposed(Window);
            Assert.That(Texts, Has.Count.GreaterThan(100), "the scan saw the window");
            Assert.That(Texts.Any(T => T.Contains(Token, StringComparison.Ordinal)), Is.False, When + ": the token is in the window");
        }

        private sealed class Answering : HttpMessageHandler
        {
            internal readonly List<(int Thread, string Address, string? Token)> Seen = new();
            protected override HttpResponseMessage Send(HttpRequestMessage Request, CancellationToken Cancel)
            {
                lock (Seen)
                {
                    Seen.Add((Environment.CurrentManagedThreadId, Request.RequestUri!.AbsoluteUri, Request.Headers.Authorization?.Parameter));
                }
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(Request.RequestUri!.AbsolutePath.EndsWith("/wake", StringComparison.Ordinal) ? "{\"ok\":true,\"eventOutcome\":\"queued\"}" : "{\"ok\":true,\"runId\":\"cnry\"}") };
            }
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage Request, CancellationToken Cancel) => Task.FromResult(Send(Request, Cancel));
        }

        [AvaloniaTest]
        public void OpenClaw_IsSetUpInTheWindow_SavedOnlyBySave_AndTestedOnAWorkerThread()
        {
            using var Log = new AvaloniaLogCapture();
            var Handler = new Answering();
            OpenClawPublisher.CreateHandler = () => Handler;
            var (Window, Settings, _, Editor) = Show();
            Assert.That((Settings.IsOpenClawSelected, Editor.IsEffectivelyVisible, In<CheckBox>(Editor, "OpenClawEnabledCheckBox").IsChecked), Is.EqualTo((true, true, (bool?)false)));
            Assert.That(In<TextBlock>(Editor, "OpenClawTestUnavailable").Text, Does.StartWith("OpenClaw.yaml does not exist yet"));
            In<CheckBox>(Editor, "OpenClawEnabledCheckBox").IsChecked = true;
            Type(Editor, "OpenClawServerBox", "http://192.0.2.7:18789");
            ComboBox Mode = In<ComboBox>(Editor, "OpenClawModeComboBox");
            Mode.SelectedItem = Mode.Items.OfType<SettingChoice>().Single(C => C.Value.Equals(OpenClawMode.Wake));
            Type(Editor, "CredentialBox", Token);
            Type(Editor, "OpenClawAgentBox", "camper");
            Type(Editor, "OpenClawHooksPathBox", "/my/hooks");
            Type(Editor, "OpenClawTimeoutBox", "500");
            Assert.That(In<TextBlock>(Editor, "OpenClawTimeoutMessage").Text, Is.EqualTo("Error: Enter a whole number of seconds from 1 to 120, such as 30."));
            Assert.That(In<Button>(Editor, "SaveButton").IsEffectivelyEnabled, Is.False);
            Type(Editor, "OpenClawTimeoutBox", "40");
            Window.UpdateLayout();
            AssertNowhere(Window, "entered");
            Assert.That(File.Exists(OpenClaw), Is.False, "nothing is written before Save");
            Click(In<Button>(Editor, "SaveButton"));
            OpenClawConfig Saved = Yaml.LoadSettingsFile<OpenClawConfig>(OpenClaw)!;
            Assert.That((Saved.Enabled, Saved.Server, Saved.Mode, Saved.Token == Token), Is.EqualTo((true, "http://192.0.2.7:18789", OpenClawMode.Wake, true)));
            Assert.That((Saved.AgentId, Saved.HooksPath, Saved.TimeoutSeconds), Is.EqualTo(("camper", "/my/hooks", 40)));
            Assert.That((In<TextBox>(Editor, "CredentialBox").Text ?? "", In<TextBlock>(Editor, "CredentialState").Text), Is.EqualTo(("", "The hook token is stored in OpenClaw.yaml. It is never shown here.")));

            Assert.That(Handler.Seen, Is.Empty);
            Click(In<Button>(Editor, "OpenClawTestButton"));
            DateTime Until = DateTime.UtcNow.AddSeconds(30);
            while (!Settings.OpenClaw.Test.HasResult && DateTime.UtcNow < Until)
            {
                Dispatcher.UIThread.RunJobs();
                Thread.Sleep(10);
            }
            Dispatcher.UIThread.RunJobs();
            Assert.That(In<TextBlock>(Editor, "OpenClawTestResult").Text, Does.StartWith("Info: OpenClaw accepted the test notification at "));
            Assert.That((Handler.Seen.Single().Address, Handler.Seen.Single().Token == Token, Handler.Seen.Single().Thread == Environment.CurrentManagedThreadId), Is.EqualTo(("http://192.0.2.7:18789/my/hooks/wake", true, false)));
            AssertNowhere(Window, "saved and tested");
            Close(Window);
            Assert.That(Log.Entries, Is.Empty);
        }

        [AvaloniaTest]
        [TestCase(true)]
        [TestCase(false)]
        public void TheVariable_IsSaidAsSetOrNot_AndTheTokensButtonsNameItsFile(bool Set)
        {
            VariableSet = Set;
            File.WriteAllText(OpenClaw, Stored() + "tokenFile: /run/secrets/absent\n");
            var (Window, _, _, Editor) = Show();
            Assert.That(In<TextBlock>(Editor, "HookTokenVariableText").Text, Is.EqualTo("CAMPERTRON_OPENCLAW_TOKEN set where this desktop app runs: " + (Set ? "Yes" : "No")));
            Assert.That(In<TextBlock>(Editor, "OpenClawSourcesText").Text, Does.Contain("3. The plain text stored in OpenClaw.yaml."));
            Button Remove = In<Button>(Editor, "RemoveCredentialButton"), Stop = In<Button>(Editor, "RemoveCredentialFileButton");
            Assert.That((Remove.Content, ToolTip.GetTip(Remove)), Is.EqualTo(((object)"Remove the hook token", (object)"Takes the stored value out of OpenClaw.yaml when you save")));
            Assert.That(ToolTip.GetTip(Stop), Is.EqualTo("Takes the file out of OpenClaw.yaml when you save (the file itself is not deleted): the monitoring then uses the next source above"));
            AssertNowhere(Window, "shown");
            Click(Stop);
            Click(Remove);
            Click(In<Button>(Editor, "SaveButton"));
            Assert.That(File.ReadAllText(OpenClaw), Is.EqualTo("enabled: true\nserver: https://claw.example.invalid\n"));
            Close(Window);
        }

        [AvaloniaTest]
        public void ASearchNamedOpenClawYaml_ShowsWhy_AndNoSettingToEdit()
        {
            File.WriteAllText(OpenClaw, SearchText);
            var (Window, _, _, Editor) = Show();
            Assert.That(In<Border>(Editor, "OpenClawForm").IsVisible, Is.False);
            Assert.That(Editor.GetVisualDescendants().OfType<TextBlock>().Where(T => T.IsEffectivelyVisible).Select(T => T.Text), Does.Contain(ConfigFiles.NameTakenMessage("OpenClaw.yaml")).Or.Contain("Warning: " + ConfigFiles.NameTakenMessage("OpenClaw.yaml")));
            Assert.That(In<Button>(Editor, "OpenClawTestButton").IsEffectivelyEnabled, Is.False);
            Close(Window);
            Assert.That(File.ReadAllText(OpenClaw), Is.EqualTo(SearchText));
        }

        [AvaloniaTest]
        public void TheEditor_FitsEverySupportedSize_InLightAndDark([Values(720, 1024, 1600)] int Width, [Values("Light", "Dark")] string Variant)
        {
            Application.Current!.RequestedThemeVariant = Variant == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;
            File.WriteAllText(OpenClaw, Stored() + "agentId: two words\ntokenFile: relative/" + string.Concat(Enumerable.Repeat("very-long-folder-name/", 15)) + "token\n");
            var (Window, _, View, Editor) = Show();
            Resize(Window, Width, Width == 720 ? 540 : Width == 1024 ? 768 : 1000);
            Window.UpdateLayout();
            ScrollViewer Scroll = In<ScrollViewer>(View, "SettingsScrollViewer");
            Assert.That(Scroll.Extent.Width, Is.LessThanOrEqualTo(Scroll.Viewport.Width + 0.5), "no horizontal overflow");
            List<Control> Seen = Editor.GetVisualDescendants().OfType<Control>().Where(C => C.IsEffectivelyVisible && C is TextBlock or TextBox or Button or CheckBox or ComboBox).Where(C => C.IsEffectivelyVisible).ToList();
            Assert.That(Seen, Has.Count.GreaterThan(35));
            foreach (Control C in Seen)
            {
                Assert.That(C.TranslatePoint(new Point(C.Bounds.Width, 0), Window)!.Value.X, Is.LessThanOrEqualTo(Window.ClientSize.Width + 0.5), C.Name ?? C.GetType().Name);
            }
            Close(Window);
        }

        [AvaloniaTest]
        public void TheKeyboard_ReachesEverySettingInOrder_AndEachIsLabelled()
        {
            File.WriteAllText(OpenClaw, Stored());
            var (Window, _, _, Editor) = Show();
            In<CheckBox>(Editor, "OpenClawEnabledCheckBox").Focus(NavigationMethod.Tab);
            Dispatcher.UIThread.RunJobs();
            var Visited = new List<string>();
            for (int i = 0; i < 16; i++)
            {
                var Focused = (Control)Window.FocusManager!.GetFocusedElement()!;
                Visited.Add(Focused.Name ?? "");
                Window.KeyPress(Key.Tab, RawInputModifiers.None, PhysicalKey.Tab, null);
                Dispatcher.UIThread.RunJobs();
                if (Focused.Name == "OpenClawTestButton")
                {
                    break;
                }
            }
            Assert.That(Visited.Where(V => V.StartsWith("OpenClaw", StringComparison.Ordinal) || V.Contains("Credential", StringComparison.Ordinal)), Is.EqualTo(new[]
            {
                "OpenClawEnabledCheckBox", "OpenClawServerBox", "OpenClawModeComboBox", "CredentialFileBox", "CredentialBox", "RemoveCredentialButton", "OpenClawAgentBox", "OpenClawHooksPathBox",
                "OpenClawTimeoutBox", "OpenClawTestButton"
            }));
            Assert.That(In<Border>(Editor, "OpenClawForm").GetVisualDescendants().OfType<Label>().Select(L => (L.Target as Control)?.Name),
                Is.EqualTo(new[] { "OpenClawServerBox", "OpenClawModeComboBox", "CredentialFileBox", "CredentialBox", "OpenClawAgentBox", "OpenClawHooksPathBox", "OpenClawTimeoutBox" }));
            Assert.That(In<Border>(Editor, "OpenClawForm").GetVisualDescendants().OfType<TextBox>().Where(T => !T.Name!.StartsWith("PART_", StringComparison.Ordinal))
                .Where(T => (AutomationProperties.GetName(T) ?? "").Length < 6 || (AutomationProperties.GetHelpText(T) ?? "").Length < 20).Select(T => T.Name), Is.Empty);
            Close(Window);
        }

        // --smoke-test's check that this editor initialized, by the rules PushoverSettingsEditorTests proves for both
        [AvaloniaTest]
        public void TheSmokeTestsCheck_PassesOnANewOrSavedEditor_AndNamesWhatDidNotInitialize()
        {
            var (Window, Settings, View, Editor) = Show();
            string? Problem() => SmokeTest.OpenClawEditorProblem((SettingsView)View, Settings);
            Assert.That(Problem(), Is.Null, "a new file");
            Type(Editor, "CredentialBox", Token);
            Assert.That(Problem(), Is.EqualTo("the hook token's box is not masked and empty"), "never the token");
            Type(Editor, "CredentialBox", string.Empty);
            File.WriteAllText(OpenClaw, "enabled: false\n");
            Assert.That(Problem(), Is.EqualTo("showing it wrote OpenClaw.yaml"));
            Editor.DataContext = Settings.Email;
            Assert.That(Problem(), Is.EqualTo("its view is not bound to its form"));
            Close(Window);
        }
    }
}
