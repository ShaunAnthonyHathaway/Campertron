using System.Net;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.Interactive;
using CampertronLibrary.function.Interactive.Settings;
using CampertronLibrary.function.RecDotOrg.data;
using CampertronUnitTests.function.Base;

namespace CampertronUnitTests.function.Interactive
{
    // The interactive console's Notifications > Pushover (v0.7.1's PR 4, D204; business-rules §43, business-rules-settings
    // §54): Pushover.yaml in the shared form the other two interfaces show, its credentials typed without being shown, the
    // removal of each, a search under its name, its test after a yes, with email's switch and Output Notifications. Driven
    // from the main menu as in InteractiveNotificationsTests; a handler of the tests receives the test notification.
    [NonParallelizable]
    public class InteractivePushoverTests : ConfigEditTestBase
    {
        private const string SearchText = "displayName: Mine\nautoRun: true\ncampgroundID: '232447'\ntotalHumans: 2\nsearchBy: DaysOut\nsearchValue: 7\n" +
            "showMonday: true\nshowTuesday: true\nshowWednesday: true\nshowThursday: true\nshowFriday: true\nshowSaturday: true\nshowSunday: true\nconsecutiveDays: 1\n";
        private string Token = string.Empty, User = string.Empty, NewToken = string.Empty;
        private Func<HttpMessageHandler> OriginalHandler = null!;
        private Func<string, string?> OriginalEnvironment = null!;
        private readonly Dictionary<string, string> Variables = new(StringComparer.Ordinal);
        private Answering Handler = null!;

        private string Pushover => Path.Join(Folder, "Pushover.yaml");
        private string Stored(string Enabled = "true") => "# mine\nenabled: " + Enabled + "\nappToken: " + Token + "\nuserKey: " + User + "\n";

        [SetUp]
        public void Seams()
        {
            (Token, User, NewToken) = (PushoverPublishTests.Made(), PushoverPublishTests.Made(), PushoverPublishTests.Made());
            Variables.Clear();
            OriginalHandler = PushoverPublisher.CreateHandler;
            OriginalEnvironment = PushoverCredentials.GetEnvironment;
            Handler = new Answering();
            PushoverPublisher.CreateHandler = () => Handler;
            PushoverCredentials.GetEnvironment = Name => Variables.TryGetValue(Name, out string? Value) ? Value : null;
            Write(General, "outputTo: Notifications\n");
        }

        [TearDown]
        public void RestoreSeams()
        {
            PushoverPublisher.CreateHandler = OriginalHandler;
            PushoverCredentials.GetEnvironment = OriginalEnvironment;
            Handler.Dispose();
        }

        private sealed class Answering : HttpMessageHandler
        {
            internal int Status = 200;
            internal string Body = "{\"status\":1,\"request\":\"cnry\"}";
            internal readonly List<string> Bodies = new();
            protected override HttpResponseMessage Send(HttpRequestMessage Request, CancellationToken Cancel)
            {
                using var Reader = new StreamReader(Request.Content!.ReadAsStream(Cancel));
                string Sent = Reader.ReadToEnd();
                Bodies.Add(Sent);
                return new HttpResponseMessage((HttpStatusCode)Status) { Content = new StringContent(Body) };
            }
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage Request, CancellationToken Cancel) => Task.FromResult(Send(Request, Cancel));
        }

        private static Pick P(string Label) => new Pick(Label);
        private static TerminalInput L(string Text) => TerminalInput.Line(Text);
        private static readonly TerminalInput Yes = TerminalInput.Line("y");
        private static readonly TerminalInput No = TerminalInput.Line("n");
        private static readonly object[] Into = { P("Notifications"), P("Pushover") };
        private static readonly object[] OutToExit = { P("Back to Notifications"), P("Back to the main menu"), P("Exit") };
        private static object[] Script(params object[][] Parts) => Parts.SelectMany(Part => Part).ToArray();

        private MenuTerminal Run(params object[] Steps)
        {
            var Terminal = new MenuTerminal(Steps);
            int Code = InteractiveConsole.Run(new InteractiveSession(Terminal, typeof(InteractiveConsole).Assembly, () => new DateTime(2026, 12, 17, 9, 5, 0, DateTimeKind.Utc),
                () => new CampertronInternalConfig { ConfigPath = Folder, CachePath = Path.Join(Folder, "cache") }));
            Assert.That(Code, Is.EqualTo(0), string.Join("\n", Terminal.Texts.TakeLast(4)));
            string All = Terminal.AllText + "\n" + Out + "\n" + Err;
            foreach (string Secret in new[] { Token, User, NewToken })
            {
                Assert.That(All.Contains(Secret, StringComparison.Ordinal), Is.False, "a credential was written (it is not repeated here)");
            }
            Assert.That(All, Does.Not.Contain("cnry"));
            return Terminal;
        }

        // ---- setting it up from nothing ----

        [Test]
        public void Pushover_IsSetUpFromNothing_WithoutAnEditor_AndWithoutShowingACredential()
        {
            MenuTerminal Terminal = Run(Script(Into, new object[]
            {
                P("Change Enabled: send new openings with Pushover"), Yes,
                P("Change Application token (plain text)"), L(Token),
                P("Change User key (plain text)"), L(User),
                P("Show the changes Save would write"),
                P("Save"), Yes,
                P("Send a test notification"), Yes
            }, OutToExit));

            Assert.That(Terminal.SecretReads, Is.EqualTo(2), "both credentials typed without being shown");
            Assert.That(Terminal.Texts, Does.Contain("Type the new application token and press Enter. It is not shown as you type, and Esc keeps what is stored."));
            Assert.That(Terminal.Prompts, Does.Contain("New application token (not shown as you type): ").And.Contain("New user key (not shown as you type): "));
            PushoverConfig Saved = Yaml.LoadSettingsFile<PushoverConfig>(Pushover)!;
            Assert.That((Saved.Enabled, Saved.AppToken == Token, Saved.UserKey == User), Is.EqualTo((true, true, true)));
            Assert.That(ConfigValidation.MonitoringStartErrors(Folder, OutputType.Notifications, Now), Is.Empty, "the monitoring's start accepts it");
            Assert.That(Handler.Bodies.Single(), Does.StartWith("token=" + Token + "&user=" + User + "&"), "one test, with the saved file");
            Assert.That(Terminal.Texts.Any(T => T.StartsWith("Test notification: Info: Pushover accepted the test notification at ", StringComparison.Ordinal)), Is.True);

            // the same bytes as the shared form writes, driven as the other two interfaces drive it
            string Other = Path.Join(Folder, "oracle");
            Directory.CreateDirectory(Other);
            PushoverSettingsViewModel Form = new SettingsViewModel(Other, () => Now).Pushover;
            Form.Enabled.IsChecked = true;
            Form.AppToken.Plain.Text = Token;
            Form.UserKey.Plain.Text = User;
            Form.Save();
            Assert.That(File.ReadAllBytes(Pushover), Is.EqualTo(File.ReadAllBytes(Path.Join(Other, "Pushover.yaml"))));
        }

        [Test]
        public void LookingAtPushover_CreatesAndSendsNothing_AndSaysHowItWorks()
        {
            MenuTerminal Terminal = Run(Script(Into, OutToExit));
            Assert.That(Directory.GetFiles(Folder).Select(Path.GetFileName), Is.EqualTo(new[] { "General.yaml" }));
            Assert.That(Handler.Bodies, Is.Empty);
            PushoverSettingsViewModel Shared = new SettingsViewModel(Folder, () => Now).Pushover;
            Assert.That(Terminal.Texts, Does.Contain(Shared.ModeHelp).And.Contain(Shared.ModeText));
            Assert.That(Terminal.Texts, Does.Contain("Test notification: Pushover.yaml does not exist yet: set up the application token and the user key, and save it first."));
            Assert.That(Terminal.Texts.Any(T => T.StartsWith("CAMPERTRON_PUSHOVER_TOKEN set where this console runs: No. Only whether it is set is shown", StringComparison.Ordinal)), Is.True);
            Assert.That(Terminal.Texts.Any(T => T.StartsWith("CAMPERTRON_PUSHOVER_USER set where this console runs: No. ", StringComparison.Ordinal)), Is.True);
        }

        // ---- replacing, removing, leaving ----

        [Test]
        public void ACredential_IsReplacedAndRemoved_OnlyBySave_AndNoStaysNo()
        {
            Write(Pushover, Stored());
            Run(Script(Into, new object[] { P("Change Application token (plain text)"), L(NewToken), P("Save"), No, P("Revert changes"), Yes }, OutToExit));
            Assert.That(Text(Pushover), Is.EqualTo(Stored()), "refused and reverted");

            Run(Script(Into, new object[] { P("Change Application token (plain text)"), TerminalInput.Escape }, OutToExit));
            Assert.That(Text(Pushover), Is.EqualTo(Stored()), "Esc keeps what is stored");

            Run(Script(Into, new object[] { P("Change Application token (plain text)"), L(NewToken), P("Save"), Yes }, OutToExit));
            Assert.That(Text(Pushover), Is.EqualTo(Stored().Replace(Token, NewToken)));
            Assert.That(Directory.GetFiles(Folder).Any(F => File.ReadAllText(F).Contains(Token)), Is.False, "the replaced one is in no file");

            MenuTerminal Removed = Run(Script(Into, new object[] { P("Remove the application token"), P("Save"), Yes }, OutToExit));
            Assert.That(Text(Pushover), Is.EqualTo("# mine\nenabled: true\nuserKey: " + User + "\n"));
            Assert.That(Directory.GetFiles(Folder).Any(F => File.ReadAllText(F).Contains(NewToken)), Is.False);
            Assert.That(Removed.Texts.Any(T => T.Contains("The application token will be removed from Pushover.yaml when you save.", StringComparison.Ordinal)), Is.True);
        }

        [Test]
        public void ACredentialsFile_IsSetAndTakenOut_ByItsPath()
        {
            Write(Pushover, Stored());
            string Secret = Path.Join(Folder, "token-file");
            Write(Secret, NewToken + "\n");
            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(Secret, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            }
            Run(Script(Into, new object[] { P("Change Application token file (recommended)"), L(Secret), P("Save"), Yes, P("Send a test notification"), Yes }, OutToExit));
            Assert.That(Yaml.LoadSettingsFile<PushoverConfig>(Pushover)!.AppTokenFile, Is.EqualTo(Secret));
            Assert.That(Handler.Bodies.Single(), Does.StartWith("token=" + NewToken + "&"), "the file comes first, read at the test only");
            string Label = new SettingsViewModel(Folder, () => Now).Pushover.AppToken.RemoveFileLabel;
            Run(Script(Into, new object[] { P(Label), P("Save"), Yes }, OutToExit));
            Assert.That(Text(Pushover), Is.EqualTo(Stored()));
        }

        [Test]
        public void ARefusedCredential_IsSaidWithoutIt_AndNotSaved()
        {
            Write(Pushover, Stored());
            string Short = NewToken[1..];
            MenuTerminal Terminal = Run(Script(Into, new object[] { P("Change User key (plain text)"), L(Short), P("Revert changes"), Yes }, OutToExit));
            Assert.That(Terminal.Texts.Any(T => T.Contains("userKey must be 30 letters and digits", StringComparison.Ordinal)), Is.True);
            Assert.That(Terminal.AllText.Contains(Short, StringComparison.Ordinal), Is.False);
            Assert.That(Text(Pushover), Is.EqualTo(Stored()));
        }

        // ---- the test notification ----

        [Test]
        public void TheTest_IsSentOnlyAfterAYes_AndAFailureIsSaidInFixedWords()
        {
            Write(Pushover, Stored("false"));
            Run(Script(Into, new object[] { P("Send a test notification"), No }, OutToExit));
            Assert.That(Handler.Bodies, Is.Empty);
            Handler.Status = 400;
            Handler.Body = "{\"status\":0,\"errors\":[\"cnry\"]}";
            MenuTerminal Terminal = Run(Script(Into, new object[] { P("Send a test notification"), Yes }, OutToExit));
            Assert.That(Handler.Bodies, Has.Count.EqualTo(1));
            Assert.That(Terminal.Texts.Any(T => T.Contains("Pushover refused the application token, the user key or the message (HTTP 400).", StringComparison.Ordinal)), Is.True);
            Assert.That(Directory.GetFiles(Folder).Select(Path.GetFileName), Is.EquivalentTo(new[] { "General.yaml", "Pushover.yaml" }), "no history, no lock, no backup");
        }

        // ---- a search under the name ----

        [Test]
        public void ASearchNamedPushoverYaml_IsSaid_AndHasNothingToChange()
        {
            Write(Pushover, SearchText);
            MenuTerminal Terminal = Run(Script(Into, OutToExit));
            Assert.That(Terminal.Texts.Any(T => T.Contains(ConfigFiles.NameTakenMessage(ConfigFiles.PushoverFileName), StringComparison.Ordinal)), Is.True);
            Assert.That(Terminal.Texts.Any(T => T.Contains("campgroundID", StringComparison.Ordinal) || T.Contains("232447", StringComparison.Ordinal)), Is.False);
            foreach (SettingField Field in new SettingsViewModel(Folder, () => Now).Pushover.FieldList)
            {
                Assert.That(Terminal.Texts.Any(T => T.StartsWith("  " + Field.AccessibleName + ": ", StringComparison.Ordinal)), Is.False, Field.Key + ": no setting of a file that has none");
            }
            Assert.That(Terminal.Texts, Does.Contain("  Pushover.yaml: " + InteractiveSettingsWording.ProviderNameTaken("Pushover", "Pushover")));
            Assert.That(Text(Pushover), Is.EqualTo(SearchText));
            var Choices = new MenuTerminal(Script(Into, new object[] { TerminalInput.EndOfInput }));
            InteractiveConsole.Run(new InteractiveSession(Choices, typeof(InteractiveConsole).Assembly, () => Now, () => new CampertronInternalConfig { ConfigPath = Folder, CachePath = Folder }));
            Assert.That(Choices.LastChoices, Is.EqualTo(new[] { "Reload from disk", "Back to Notifications" }), "nothing to change, save, create or send");
        }

        // ---- the summary ----

        [Test]
        public void TheSummary_SaysWhetherPushoverAndEmailAreOn_AndWhetherTheStartWouldAcceptThem()
        {
            string Of(string File_) => InteractiveNotifications.Summary(Folder, Now).Single(F => F.Label == File_).Value;
            Assert.That(Of("Pushover.yaml"), Is.EqualTo("not found"));
            Write(Pushover, Stored("false"));
            Assert.That(Of("Pushover.yaml"), Is.EqualTo("found; Pushover is off"));
            Write(Pushover, Stored());
            Assert.That(Of("Pushover.yaml"), Is.EqualTo("found; Pushover is on, and a start with outputTo: Notifications would accept it as it is saved"));
            Write(Pushover, Stored() + "appTokenFile: '" + Path.Join(Folder, "absent") + "'\n");
            Assert.That(Of("Pushover.yaml"), Is.EqualTo("found; Pushover is on, but a start with outputTo: Notifications would refuse it as it is saved: choose Pushover to see why"));
            string NotReady = Of("Pushover.yaml");
            Write(Pushover, "enabled: true\nappToken: " + Token + "\n");
            Assert.That(Of("Pushover.yaml"), Is.EqualTo(NotReady), "no user key anywhere");
            Variables["CAMPERTRON_PUSHOVER_USER"] = User;
            Assert.That(Of("Pushover.yaml"), Does.Contain("would accept it"), "its variable is set where this console runs");
            Variables.Clear();
            Write(Pushover, SearchText);
            Assert.That(Of("Pushover.yaml"), Is.EqualTo("a search file has this name, so Pushover can't be set up: choose Pushover to see why"));

            const string EmailText = "smtpServer: smtp.example.invalid\nsmtpPort: 587\nsmtpUsername: u\nsmtpPassword: p\nsendFromAddress: from@example.invalid\nsendToAddressList:\n- one@example.invalid\n";
            Write(Email, EmailText);
            Assert.That(Of("Email.yaml"), Is.EqualTo("found; email is off, so outputTo: Notifications sends no emails"), "a complete file alone turns nothing on");
            Write(Email, EmailText + "enabled: true\n");
            Assert.That(Of("Email.yaml"), Is.EqualTo("found; email is on, and the monitoring's start would accept it as it is saved"));
            Write(Email, "enabled: true\n");
            Assert.That(Of("Email.yaml"), Is.EqualTo("found; email is on, but the monitoring's start would refuse it as it is saved: choose Email to see why"));
            Write(General, "outputTo: Email\n");
            Write(Email, EmailText);
            Assert.That(Of("Email.yaml"), Is.EqualTo("found; email mode's start would accept it as it is saved"), "Output Email never needs the switch");
        }

        // ---- email's switch and Output Notifications, all in the console ----

        [Test]
        public void EmailsSwitchAndOutputNotifications_AreSetInTheConsole_TheSwitchFirst()
        {
            Write(General, "outputTo: Email\nrefreshRidbDataDayInterval: 30\nautoRefresh: false\n");
            Write(Email, "smtpServer: smtp.example.invalid\nsmtpPort: 587\nsmtpUsername: u\nsmtpPassword: p\nsendFromAddress: from@example.invalid\nsendToAddressList:\n- one@example.invalid\n");
            Write(Path.Join(Folder, "Mine.yaml"), SearchText);
            string Notifications = new SettingsViewModel(Folder, () => Now).General.OutputTo.Choices.Last().Label;
            object[] ChooseIt = { P("Settings"), P("General settings"), P("Change Output"), P(Notifications), P("Save"), Yes };
            MenuTerminal Refused = Run(Script(ChooseIt, new object[] { P("Back to Settings"), Yes, P("Back to the main menu"), P("Exit") }));
            Assert.That(Text(General), Does.StartWith("outputTo: Email\n"), "nothing is on, so nothing is saved");
            Assert.That(Refused.Texts.Any(T => T.Contains("no notification provider is turned on. Turn Enabled on in Email.yaml, Ntfy.yaml, Pushover.yaml, OpenClaw.yaml or Webhook.yaml", StringComparison.Ordinal)), Is.True);

            MenuTerminal Saved = Run(Script(new object[]
            {
                P("Notifications"), P("Email"), P("Change Enabled: send new openings by email with Output Notifications"), Yes, P("Save"), Yes,
                P("Back to Notifications"), P("Back to the main menu")
            }, ChooseIt, new object[] { P("Back to Settings"), P("Back to the main menu"), P("Status"), P("Exit") }));
            Assert.That(Text(General), Does.StartWith("outputTo: Notifications\n"));
            Assert.That(Yaml.LoadSettingsFile<EmailConfig>(Email)!.Enabled, Is.True);
            Assert.That(ConfigValidation.MonitoringStartErrors(Folder, OutputType.Notifications, Now), Is.Empty);
            Assert.That(Saved.Texts.Any(T => T.Contains("Email.yaml: email is on. With Output Notifications, Campertron sends new results with it.", StringComparison.Ordinal)), Is.True, "General's line");
            Assert.That(Saved.Texts.Any(T => T.Contains("Pushover.yaml: not found", StringComparison.Ordinal)), Is.True, "Status lists it");
        }
    }
}
