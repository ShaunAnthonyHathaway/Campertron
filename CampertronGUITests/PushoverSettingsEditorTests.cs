using System.Net;
using System.Security.Cryptography;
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
using static CampertronGUITests.GuiTestHelpers;

namespace CampertronGUITests
{
    // Pushover.yaml's editor in Settings > Campertron, email's own switch and Output Notifications in the real window on the
    // headless platform (v0.7.1's PR 4, D204; business-rules-settings §54): what a user enters, saves, reverts, removes and
    // tests without a text editor; a credential in no control, name, help text, automation value or message of the window; a
    // search file under the name; every supported size, the keyboard's order and the labels. Made-up credentials in a
    // temporary folder; the test notification meets a handler of the tests, never a server.
    public class PushoverSettingsEditorTests
    {
        private const string GeneralText = "outputTo: Notifications\nrefreshRidbDataDayInterval: 30\nlastRidbDataRefresh: '2020-01-02T03:04:05.0000000Z'\nautoRefresh: false\n";
        private const string EmailText = "smtpServer: mail.example.invalid\nsmtpPort: 587\nsmtpUsername: camper\nsmtpPassword: Secr3t-form\nsendToAddressList:\n- first@example.invalid\nsendFromAddress: camper@example.invalid\n";
        private const string SearchText = "displayName: Mine\nautoRun: true\ncampgroundID: '232447'\ntotalHumans: 2\nsearchBy: DaysOut\nsearchValue: 7\nshowMonday: true\nconsecutiveDays: 1\n";
        private string Folder = string.Empty, Token = string.Empty, User = string.Empty;
        private string Pushover => Path.Join(Folder, "Pushover.yaml");
        private string Stored(string Enabled = "true") => "# mine\nenabled: " + Enabled + "\nappToken: " + Token + "\nuserKey: " + User + "\n";
        private Func<HttpMessageHandler> OriginalHandler = null!;
        private Func<string, string?> OriginalEnvironment = null!;

        private static string Made() => RandomNumberGenerator.GetString("abcdefghijkmnpqrstuvwxyz", 1) + RandomNumberGenerator.GetString("abcdefghijkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789", 29);

        [SetUp]
        public void CreateFolder()
        {
            Folder = Path.Join(GuiTestEnvironment.Root, "pushover-settings-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Folder);
            (Token, User) = (Made(), Made());
            File.WriteAllText(Path.Join(Folder, "General.yaml"), GeneralText);
            OriginalHandler = PushoverPublisher.CreateHandler;
            OriginalEnvironment = PushoverCredentials.GetEnvironment;
            PushoverPublisher.CreateHandler = () => throw new AssertionException("nothing is to be sent");
            PushoverCredentials.GetEnvironment = Name => null;
        }

        [TearDown]
        public void DeleteFolder()
        {
            PushoverPublisher.CreateHandler = OriginalHandler;
            PushoverCredentials.GetEnvironment = OriginalEnvironment;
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
            ViewModel.Settings!.IsPushoverSelected = true;
            Dispatcher.UIThread.RunJobs();
            Window.UpdateLayout();
            Control View = Named<SettingsView>(Window, "SettingsContent");
            return (Window, ViewModel.Settings, View, In<Control>(View, "PushoverEditor"));
        }

        private static T In<T>(Control Root, string Name) where T : Control =>
            Root.GetVisualDescendants().OfType<T>().FirstOrDefault(c => c.Name == Name) ?? throw new AssertionException(Name + " not found in " + Root.Name);
        private static TextBox Box(Control Editor, string Credential) => In<SecretTextBox>(In<Control>(Editor, Credential), "CredentialBox");
        private static TextBox FileBox(Control Editor, string Credential) => In<TextBox>(In<Control>(Editor, Credential), "CredentialFileBox");
        private static string? Said(Control Editor, string Credential) => In<TextBlock>(In<Control>(Editor, Credential), "CredentialState").Text;

        private static void Type(TextBox Into, string Text)
        {
            Into.Text = Text;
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

        private static bool Pump(Func<bool> Done)
        {
            DateTime Until = DateTime.UtcNow.AddSeconds(30);
            while (!Done() && DateTime.UtcNow < Until)
            {
                Dispatcher.UIThread.RunJobs();
                Thread.Sleep(10);
            }
            Dispatcher.UIThread.RunJobs();
            return Done();
        }

        // no credential in any text, name, help text, tip or automation value of the window (boolean: a failure shows none)
        private static void AssertNowhere(MainWindow Window, string When, params string[] Secrets)
        {
            List<string> Texts = SettingsEditorTests.Exposed(Window);
            Assert.That(Texts, Has.Count.GreaterThan(100), "the scan saw the window");
            Assert.That(Texts.Any(T => Secrets.Any(S => T.Contains(S, StringComparison.Ordinal))), Is.False, When + ": a credential is in the window");
        }

        private string[] Files => Directory.GetFiles(Folder).Select(F => Path.GetFileName(F)!).Where(F => !F.StartsWith("RecreationDotOrg.db", StringComparison.Ordinal)).Order(StringComparer.Ordinal).ToArray();

        // ---- setting it up ----

        [AvaloniaTest]
        public void Pushover_IsSetUpInTheWindow_AndSavedOnlyBySave()
        {
            using var Log = new AvaloniaLogCapture();
            var (Window, Settings, View, Editor) = Show();
            Assert.That(In<Border>(View, "SettingsFilesCard").GetVisualDescendants().OfType<RadioButton>().Select(R => R.Content as string),
                Is.EqualTo(new[] { "General.yaml", "Email.yaml", "Ntfy.yaml", "Pushover.yaml", "OpenClaw.yaml", "Webhook.yaml", "Web.yaml" }));
            Assert.That(In<RadioButton>(View, "PushoverFileButton").IsChecked, Is.True);
            Assert.That(Editor.IsEffectivelyVisible, Is.True);
            Assert.That(In<CheckBox>(Editor, "PushoverEnabledCheckBox").IsChecked, Is.False);
            Assert.That(In<Button>(Editor, "SaveButton").IsEffectivelyEnabled, Is.False);
            Assert.That(In<TextBlock>(Editor, "PushoverTestUnavailable").Text, Does.StartWith("Pushover.yaml does not exist yet"));
            Assert.That(Editor.GetVisualDescendants().OfType<Button>().Count(B => B.Name is "RemoveCredentialButton" or "RemoveCredentialFileButton" && B.IsVisible), Is.Zero, "nothing to take out");

            In<CheckBox>(Editor, "PushoverEnabledCheckBox").IsChecked = true;
            Type(Box(Editor, "AppTokenEditor"), Token);
            Type(Box(Editor, "UserKeyEditor"), User);
            Assert.That(Said(Editor, "AppTokenEditor"), Does.StartWith("A new application token was entered: Save writes it"));
            Window.UpdateLayout();
            AssertNowhere(Window, "entered", Token, User);
            Assert.That(Files, Is.EqualTo(new[] { "General.yaml" }), "nothing is written before Save");

            Click(In<Button>(Editor, "SaveButton"));
            PushoverConfig Saved = Yaml.LoadSettingsFile<PushoverConfig>(Pushover)!;
            Assert.That((Saved.Enabled, Saved.AppToken == Token, Saved.UserKey == User), Is.EqualTo((true, true, true)));
            Assert.That(In<TextBlock>(Editor, "StatusText").Text, Is.EqualTo("Created Pushover.yaml with your settings."));
            Assert.That((Box(Editor, "AppTokenEditor").Text ?? "", Box(Editor, "UserKeyEditor").Text ?? ""), Is.EqualTo(("", "")), "the boxes are empty again");
            Assert.That(Said(Editor, "UserKeyEditor"), Is.EqualTo("The user key is stored in Pushover.yaml. It is never shown here."));
            AssertNowhere(Window, "saved", Token, User);
            if (!OperatingSystem.IsWindows())
            {
                Assert.That(File.GetUnixFileMode(Pushover), Is.EqualTo(UnixFileMode.UserRead | UnixFileMode.UserWrite));
            }

            // opened again: the stored ones are said, never shown, and their boxes can't be revealed or copied
            Close(Window);
            var (Again, _, _, Second) = Show();
            Assert.That(Said(Second, "AppTokenEditor"), Is.EqualTo("The application token is stored in Pushover.yaml. It is never shown here."));
            foreach (string Each in new[] { "AppTokenEditor", "UserKeyEditor" })
            {
                TextBox Masked = Box(Second, Each);
                Assert.That((Masked.Text ?? "", Masked.PasswordChar, Masked.RevealPassword), Is.EqualTo(("", '\u2022', false)));
                Assert.That(Second.GetVisualDescendants().OfType<Button>().Select(B => B.Content as string ?? "").Where(C => C.Contains("Show", StringComparison.Ordinal) || C.Contains("Copy", StringComparison.Ordinal)), Is.Empty);
            }
            AssertNowhere(Again, "opened again", Token, User);
            Close(Again);
            Assert.That(Log.Entries, Is.Empty);
        }

        // what was typed is neither read back by a screen reader nor copied (SecretTextBox), as the SMTP password's box
        [AvaloniaTest]
        public void ATypedCredential_IsNotReadBackNorCopied()
        {
            var (Window, _, _, Editor) = Show();
            TextBox Masked = Box(Editor, "AppTokenEditor");
            Type(Masked, Token);
            Assert.That(Masked, Is.TypeOf<SecretTextBox>());
            AutomationPeer Peer = ControlAutomationPeer.CreatePeerForElement(Masked);
            Assert.That((Peer as IValueProvider)?.Value?.Contains(Token, StringComparison.Ordinal) ?? false, Is.False);
            Masked.SelectAll();
            Assert.That(Masked.CanCopy || Masked.CanCut, Is.False);
            Close(Window);
        }

        // ---- replacing and removing ----

        [AvaloniaTest]
        public void AStoredCredential_IsReplacedAndRemoved_InPlace_AndRevertBringsItBack()
        {
            File.WriteAllText(Pushover, Stored());
            string New = Made();
            var (Window, Settings, _, Editor) = Show();
            Type(Box(Editor, "AppTokenEditor"), New);
            Click(In<Button>(Editor, "RevertButton"));
            Assert.That((Box(Editor, "AppTokenEditor").Text ?? "", Settings.Pushover.IsDirty), Is.EqualTo(("", false)));

            Type(Box(Editor, "AppTokenEditor"), New);
            Assert.That(In<SelectableTextBlock>(Editor, "PreviewText").Text!.Contains(New, StringComparison.Ordinal) || In<SelectableTextBlock>(Editor, "PreviewText").Text!.Contains(Token, StringComparison.Ordinal), Is.False);
            Click(In<Button>(Editor, "SaveButton"));
            Assert.That(File.ReadAllText(Pushover), Is.EqualTo(Stored().Replace(Token, New)));
            Assert.That(In<TextBlock>(Editor, "StatusText").Text, Does.Contain("without its application token"));
            AssertNowhere(Window, "replaced", Token, User, New);

            Button Remove = In<Button>(In<Control>(Editor, "UserKeyEditor"), "RemoveCredentialButton");
            Assert.That(Remove.Content, Is.EqualTo("Remove the user key"));
            Click(Remove);
            Assert.That(Said(Editor, "UserKeyEditor"), Is.EqualTo("The user key will be removed from Pushover.yaml when you save."));
            Assert.That(Remove.IsVisible, Is.False);
            Click(In<Button>(Editor, "SaveButton"));
            Assert.That(File.ReadAllText(Pushover), Is.EqualTo("# mine\nenabled: true\nappToken: " + New + "\n"));
            Assert.That(Files.Any(F => File.ReadAllText(Path.Join(Folder, F)).Contains(User) || File.ReadAllText(Path.Join(Folder, F)).Contains(Token)), Is.False, "what was replaced or removed is in no file");
            Close(Window);
        }

        [AvaloniaTest]
        public void ACredentialsFile_IsChosenByItsPath_AndItsButtonTakesItOut()
        {
            File.WriteAllText(Pushover, Stored());
            string Secret = Path.Join(Folder, "user-key"), InFile = Made();
            File.WriteAllText(Secret, InFile);
            var (Window, _, _, Editor) = Show();
            Type(FileBox(Editor, "UserKeyEditor"), Secret);
            Assert.That(In<TextBlock>(In<Control>(Editor, "UserKeyEditor"), "CredentialMessage").Text, Does.StartWith("Warning: userKey is not used, because userKeyFile is set"));
            Click(In<Button>(Editor, "SaveButton"));
            Assert.That(Yaml.LoadSettingsFile<PushoverConfig>(Pushover)!.UserKeyFile, Is.EqualTo(Secret));
            AssertNowhere(Window, "a file chosen", Token, User, InFile);
            Button Stop = In<Button>(In<Control>(Editor, "UserKeyEditor"), "RemoveCredentialFileButton");
            Assert.That(Stop.Content, Is.EqualTo("Stop using the user key file"));
            Click(Stop);
            Click(In<Button>(Editor, "SaveButton"));
            Assert.That(File.ReadAllText(Pushover), Is.EqualTo(Stored()));
            Assert.That(File.ReadAllText(Secret), Is.EqualTo(InFile));
            Close(Window);
        }

        // ---- a search file under the name ----

        // each credential's own variable, Yes or No only (ER-53): never a value, in the window or in what a save writes
        [AvaloniaTest]
        [TestCase(true, false)]
        [TestCase(false, true)]
        public void EachCredentialsVariable_IsSaidAsSetOrNot_NeverItsValue(bool TokenSet, bool UserSet)
        {
            string TokenCanary = Made(), UserCanary = Made();
            PushoverCredentials.GetEnvironment = Name => Name == "CAMPERTRON_PUSHOVER_TOKEN" ? (TokenSet ? TokenCanary : null) : Name == "CAMPERTRON_PUSHOVER_USER" ? (UserSet ? UserCanary : null) : throw new AssertionException(Name);
            File.WriteAllText(Pushover, Stored("false"));
            var (Window, _, _, Editor) = Show();
            TextBlock OfToken = In<TextBlock>(Editor, "AppTokenVariableText"), OfUser = In<TextBlock>(Editor, "UserKeyVariableText");
            Assert.That(OfToken.Text, Is.EqualTo("CAMPERTRON_PUSHOVER_TOKEN set where this desktop app runs: " + (TokenSet ? "Yes" : "No")));
            Assert.That(OfUser.Text, Is.EqualTo("CAMPERTRON_PUSHOVER_USER set where this desktop app runs: " + (UserSet ? "Yes" : "No")));
            Assert.That((OfToken.IsEffectivelyVisible, OfUser.IsEffectivelyVisible), Is.EqualTo((true, true)));
            AssertNowhere(Window, "a variable set", TokenCanary, UserCanary);
            In<CheckBox>(Editor, "PushoverEnabledCheckBox").IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            Click(In<Button>(Editor, "SaveButton"));
            Assert.That(Files.Any(Name => File.ReadAllText(Path.Join(Folder, Name)) is string Text && (Text.Contains(TokenCanary, StringComparison.Ordinal) || Text.Contains(UserCanary, StringComparison.Ordinal))), Is.False, "no value saved");
            Close(Window);
        }

        [AvaloniaTest]
        public void ASearchNamedPushoverYaml_ShowsWhy_AndNoSettingToEdit()
        {
            File.WriteAllText(Pushover, SearchText);
            var (Window, Settings, View, Editor) = Show();
            Assert.That(In<Border>(Editor, "PushoverForm").IsVisible, Is.False);
            Assert.That(Editor.GetVisualDescendants().OfType<TextBlock>().Where(T => T.IsEffectivelyVisible).Select(T => T.Text), Does.Contain(ConfigFiles.NameTakenMessage(ConfigFiles.PushoverFileName)));
            Assert.That(In<Button>(Editor, "SaveButton").IsEffectivelyEnabled, Is.False);
            Assert.That(In<Button>(Editor, "PushoverTestButton").IsEffectivelyEnabled, Is.False);
            Settings.IsGeneralSelected = true;
            Dispatcher.UIThread.RunJobs();
            Assert.That(In<ItemsControl>(View, "ProviderLinesList").GetVisualDescendants().OfType<TextBlock>().Select(T => T.Text), Does.Contain("Warning: " + ConfigFiles.NameTakenMessage(ConfigFiles.PushoverFileName)));
            Close(Window);
            Assert.That(File.ReadAllText(Pushover), Is.EqualTo(SearchText));
            Assert.That(Files, Is.EqualTo(new[] { "General.yaml", "Pushover.yaml" }));
        }

        // ---- Output Notifications and email's switch ----

        [AvaloniaTest]
        public void OutputNotificationsAndEmailsSwitch_AreSetInTheWindow()
        {
            File.WriteAllText(Path.Join(Folder, "General.yaml"), GeneralText.Replace("Notifications", "Email"));
            File.WriteAllText(Path.Join(Folder, "Email.yaml"), EmailText);
            File.WriteAllText(Path.Join(Folder, "Mine.yaml"), SearchText);
            var (Window, Settings, View, _) = Show();
            Settings.IsGeneralSelected = true;
            Dispatcher.UIThread.RunJobs();
            Control General = In<Control>(View, "GeneralEditor");
            ComboBox Output = General.GetVisualDescendants().OfType<ComboBox>().First(C => C.Items.OfType<SettingChoice>().Any(S => S.Value is OutputType));
            Output.SelectedItem = Output.Items.OfType<SettingChoice>().Single(S => S.Value.Equals(OutputType.Notifications));
            Dispatcher.UIThread.RunJobs();
            Assert.That(In<Button>(General, "SaveButton").IsEffectivelyEnabled, Is.False, "nothing is on");
            List<string?> Lines() => In<ItemsControl>(General, "ProviderLinesList").GetVisualDescendants().OfType<TextBlock>().Select(T => T.Text).ToList();
            Assert.That(Lines(), Does.Contain("Info: Email.yaml: email is off."));

            Settings.IsEmailSelected = true;
            Dispatcher.UIThread.RunJobs();
            CheckBox Switch = In<CheckBox>(In<Control>(View, "EmailEditor"), "EmailEnabledCheckBox");
            Assert.That((Switch.IsChecked, Switch.IsEffectivelyVisible, AutomationProperties.GetName(Switch)), Is.EqualTo(((bool?)false, true, "Enabled: send new openings by email with Output Notifications")));
            Switch.IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            Click(In<Button>(In<Control>(View, "EmailEditor"), "SaveButton"));
            Assert.That(Yaml.LoadSettingsFile<EmailConfig>(Path.Join(Folder, "Email.yaml"))!.Enabled, Is.True);
            Assert.That(File.ReadAllText(Path.Join(Folder, "Email.yaml")).Replace("enabled: true\n", ""), Is.EqualTo(EmailText), "nothing else of the file changed");

            Settings.IsGeneralSelected = true;
            Dispatcher.UIThread.RunJobs();
            Assert.That(Lines(), Does.Contain("Info: Email.yaml: email is on. With Output Notifications, Campertron sends new results with it."));
            Click(In<Button>(General, "SaveButton"));
            Assert.That(File.ReadAllText(Path.Join(Folder, "General.yaml")), Is.EqualTo(GeneralText));
            Close(Window);
        }

        // ---- the test notification ----

        private sealed class Answering : HttpMessageHandler
        {
            internal readonly ManualResetEventSlim Release = new(true);
            internal readonly List<(int Thread, string Body)> Seen = new();
            internal HttpStatusCode Status = HttpStatusCode.OK;
            internal string Answer = "{\"status\":1,\"request\":\"cnry\"}";
            protected override HttpResponseMessage Send(HttpRequestMessage Request, CancellationToken Cancel)
            {
                using var Reader = new StreamReader(Request.Content!.ReadAsStream(Cancel));
                string Body = Reader.ReadToEnd();
                lock (Seen)
                {
                    Seen.Add((Environment.CurrentManagedThreadId, Body));
                }
                Release.Wait(TimeSpan.FromSeconds(30), CancellationToken.None);
                return new HttpResponseMessage(Status) { Content = new StringContent(Answer) };
            }
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage Request, CancellationToken Cancel) => Task.FromResult(Send(Request, Cancel));
        }

        [AvaloniaTest]
        public void TheTest_IsSentOnTheClickOnly_OnAWorkerThread_AndItsResultIsSaid()
        {
            File.WriteAllText(Pushover, Stored("false"));
            var Handler = new Answering();
            Handler.Release.Reset();
            PushoverPublisher.CreateHandler = () => Handler;
            var (Window, Settings, _, Editor) = Show();
            Button Test = In<Button>(Editor, "PushoverTestButton");
            Assert.That((Test.Content, Handler.Seen.Count), Is.EqualTo(((object?)"Send a test notification", 0)));
            In<CheckBox>(Editor, "PushoverEnabledCheckBox").IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            Assert.That(Test.IsEffectivelyEnabled, Is.False, "the saved file only");
            Click(In<Button>(Editor, "RevertButton"));

            int UiThread = Environment.CurrentManagedThreadId;
            Click(Test);
            Assert.That(In<TextBlock>(Editor, "PushoverTestBusy").IsVisible, Is.True);
            Assert.That(Test.IsEffectivelyEnabled, Is.False, "one test at a time");
            Settings.IsGeneralSelected = true;
            Dispatcher.UIThread.RunJobs();
            Settings.IsPushoverSelected = true;
            Dispatcher.UIThread.RunJobs();
            Handler.Release.Set();
            Assert.That(Pump(() => Settings.Pushover.Test.HasResult), Is.True);
            TextBlock Result = In<TextBlock>(Editor, "PushoverTestResult");
            Assert.That(Result.Text, Does.StartWith("Info: Pushover accepted the test notification at "));
            Assert.That(Result.FindAncestorOfType<SeverityBlock>()!.Severity, Is.EqualTo("Info"));
            Assert.That(Handler.Seen.Single().Thread, Is.Not.EqualTo(UiThread));
            Assert.That(Handler.Seen.Single().Body, Does.StartWith("token=" + Token + "&user=" + User + "&"));

            Handler.Status = HttpStatusCode.BadRequest;
            Handler.Answer = "{\"status\":0,\"errors\":[\"cnry\"]}";
            Click(Test);
            Assert.That(Pump(() => Settings.Pushover.Test.ResultIsError), Is.True);
            Assert.That(Result.Text, Does.StartWith("Error: the test notification could not be sent: Pushover refused the application token, the user key or the message (HTTP 400).").And.Not.Contain("cnry"));
            Assert.That(Result.FindAncestorOfType<SeverityBlock>()!.Severity, Is.EqualTo("Error"));
            AssertNowhere(Window, "tested", Token, User);
            Assert.That(Files, Is.EqualTo(new[] { "General.yaml", "Pushover.yaml" }), "no history, no lock, no backup");
            Close(Window);
        }

        // ---- the window ----

        [AvaloniaTest]
        public void TheEditor_FitsEverySupportedSize_InLightAndDark([Values(720, 1024, 1600)] int Width, [Values("Light", "Dark")] string Variant)
        {
            using var Log = new AvaloniaLogCapture();
            Application.Current!.RequestedThemeVariant = Variant == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;
            File.WriteAllText(Pushover, Stored() + "appTokenFile: relative/" + string.Concat(Enumerable.Repeat("very-long-folder-name/", 15)) + "token\n");
            var (Window, _, View, Editor) = Show();
            Resize(Window, Width, Width == 720 ? 540 : Width == 1024 ? 768 : 1000);
            Type(Box(Editor, "UserKeyEditor"), User[1..]);
            Window.UpdateLayout();
            ScrollViewer Scroll = In<ScrollViewer>(View, "SettingsScrollViewer");
            Assert.That(Scroll.Extent.Width, Is.LessThanOrEqualTo(Scroll.Viewport.Width + 0.5), "no horizontal overflow");
            List<Control> Seen = Editor.GetVisualDescendants().OfType<Control>().Where(C => C.IsEffectivelyVisible && C is TextBlock or TextBox or Button or CheckBox).ToList();
            Assert.That(Seen, Has.Count.GreaterThan(30));
            foreach (Control C in Seen.Where(C => C.IsEffectivelyVisible))
            {
                Point? Right = C.TranslatePoint(new Point(C.Bounds.Width, 0), Window);
                Assert.That(Right!.Value.X, Is.LessThanOrEqualTo(Window.ClientSize.Width + 0.5), C.Name ?? C.GetType().Name);
            }
            Assert.That(In<TextBlock>(In<Control>(Editor, "UserKeyEditor"), "CredentialMessage").Text, Is.EqualTo("Error: userKey must be 30 letters and digits, as Pushover shows it."));
            Close(Window);
            Assert.That(Log.Entries, Is.Empty);
        }

        [AvaloniaTest]
        public void TheKeyboard_ReachesEverySettingInOrder_AndEachIsLabelled()
        {
            File.WriteAllText(Pushover, Stored());
            var (Window, _, _, Editor) = Show();
            In<CheckBox>(Editor, "PushoverEnabledCheckBox").Focus(NavigationMethod.Tab);
            Dispatcher.UIThread.RunJobs();
            var Visited = new List<string>();
            for (int i = 0; i < 12; i++)
            {
                var Focused = (Control)Window.FocusManager!.GetFocusedElement()!;
                string Part = Focused.GetVisualAncestors().OfType<CredentialView>().FirstOrDefault()?.Name ?? "";
                Visited.Add((Part + " " + Focused.Name).Trim());
                Window.KeyPress(Key.Tab, RawInputModifiers.None, PhysicalKey.Tab, null);
                Dispatcher.UIThread.RunJobs();
                if (Focused.Name == "PushoverTestButton")
                {
                    break;
                }
            }
            Assert.That(Visited.Where(V => V.Contains("Editor") || V.StartsWith("Pushover", StringComparison.Ordinal)), Is.EqualTo(new[]
            {
                "PushoverEnabledCheckBox", "AppTokenEditor CredentialFileBox", "AppTokenEditor CredentialBox", "AppTokenEditor RemoveCredentialButton",
                "UserKeyEditor CredentialFileBox", "UserKeyEditor CredentialBox", "UserKeyEditor RemoveCredentialButton", "PushoverTestButton"
            }));
            foreach ((string Part, string[] Names) in new[]
            {
                ("AppTokenEditor", new[] { "Application token file (recommended)", "Application token (plain text)" }),
                ("UserKeyEditor", new[] { "User key file (recommended)", "User key (plain text)" })
            })
            {
                Control Own = In<Control>(Editor, Part);
                Assert.That(Own.GetVisualDescendants().OfType<Label>().Select(L => (L.Target as Control)?.Name), Is.EqualTo(new[] { "CredentialFileBox", "CredentialBox" }), "a label for each box");
                Assert.That(Own.GetVisualDescendants().OfType<TextBox>().Select(T => AutomationProperties.GetName(T)), Is.EqualTo(Names));
                Assert.That(Own.GetVisualDescendants().OfType<TextBox>().All(T => (AutomationProperties.GetHelpText(T) ?? "").Length > 20), Is.True);
            }
            Close(Window);
        }

        // v0.7.1's readiness corrections: the --smoke-test's check that this editor initialized (SmokeTest.PushoverEditorProblem),
        // which the smoke test runs while General.yaml is chosen: it passes on a new file and on a saved one with both credentials,
        // reads neither, writes nothing and sends nothing; and it names what did not initialize, never a credential
        [AvaloniaTest]
        public void TheSmokeTestsCheck_PassesOnANewOrSavedEditor_AndNamesWhatDidNotInitialize_NeverACredential()
        {
            var (Window, Settings, View, Editor) = Show();
            Settings.IsGeneralSelected = true;
            Dispatcher.UIThread.RunJobs();
            Assert.That((Settings.Pushover.IsNew, SmokeTest.PushoverEditorProblem((SettingsView)View, Settings)), Is.EqualTo((true, (string?)null)), "a new file, while another file is chosen");
            Assert.That(File.Exists(Pushover), Is.False, "showing it writes nothing");

            Type(Box(Editor, "AppTokenEditor"), Token);
            Assert.That(SmokeTest.PushoverEditorProblem((SettingsView)View, Settings), Is.EqualTo("the application token's box is not masked and empty"), "never the credential");
            Type(Box(Editor, "AppTokenEditor"), string.Empty);
            Box(Editor, "UserKeyEditor").PasswordChar = default;
            Assert.That(SmokeTest.PushoverEditorProblem((SettingsView)View, Settings), Is.EqualTo("the user key's box is not masked and empty"));
            Box(Editor, "UserKeyEditor").PasswordChar = '\u2022';
            Assert.That(SmokeTest.PushoverEditorProblem((SettingsView)View, Settings), Is.Null, "masked again");
            File.WriteAllText(Pushover, "enabled: false\n");
            Assert.That(SmokeTest.PushoverEditorProblem((SettingsView)View, Settings), Is.EqualTo("showing it wrote Pushover.yaml"));
            File.Delete(Pushover);
            In<Control>(Editor, "UserKeyEditor").DataContext = Settings.Pushover.AppToken;
            Assert.That(SmokeTest.PushoverEditorProblem((SettingsView)View, Settings), Is.EqualTo("the user key's view is not bound to its form"));
            Editor.DataContext = Settings.Email;
            Assert.That(SmokeTest.PushoverEditorProblem((SettingsView)View, Settings), Is.EqualTo("its view is not bound to its form"));
            Close(Window);

            File.WriteAllText(Pushover, Stored());
            var (Saved, SavedSettings, SavedView, _) = Show();
            SavedSettings.IsGeneralSelected = true;
            Dispatcher.UIThread.RunJobs();
            Assert.That((SavedSettings.Pushover.IsNew, SmokeTest.PushoverEditorProblem((SettingsView)SavedView, SavedSettings)), Is.EqualTo((false, (string?)null)), "a saved file with both credentials");
            Assert.That(File.ReadAllText(Pushover), Is.EqualTo(Stored()), "nothing written");
            Close(Saved);
        }
    }
}
