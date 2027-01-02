using System.Net;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;
using CampertronUnitTests.function.Base;

namespace CampertronUnitTests.function.Forms
{
    // OpenClaw.yaml's form, which the interactive console, the desktop GUI and the web UI share (v0.7.2, D211, D213;
    // business-rules-settings §57): each setting from its box to the file, the write-only hook token, what an emptied box does,
    // the words for the chosen Output, the General form's line, a search under the file's name, and the test. What it shares with
    // Pushover's form (ProviderSettingsViewModel) PushoverFormTests checks too. Temporary folders and made-up tokens only; the
    // test notification meets a handler of the tests, never a gateway.
    [NonParallelizable]
    public class OpenClawFormTests : ConfigEditTestBase
    {
        private const string Notifications = "outputTo: Notifications\nrefreshRidbDataDayInterval: 30\nautoRefresh: false\n";
        private const string SearchText = "displayName: Mine\nautoRun: true\ncampgroundID: '232447'\ntotalHumans: 2\nsearchBy: DaysOut\nsearchValue: 7\nshowMonday: true\nconsecutiveDays: 1\n";
        private string Token = string.Empty;
        private string? Variable;
        private Func<HttpMessageHandler> OriginalHandler = null!;
        private Func<string, string?> OriginalEnvironment = null!;

        private string OpenClaw => Path.Join(Folder, "OpenClaw.yaml");
        private SettingsViewModel Settings() => new SettingsViewModel(Folder, () => Now);
        private OpenClawSettingsViewModel Form() => Settings().OpenClaw;
        private string Stored(string Enabled = "true") => "# mine\nenabled: " + Enabled + " # push\nserver: https://claw.example.invalid\ntoken: " + Token + " # the hook's\n";

        [SetUp]
        public void Seams()
        {
            Token = OpenClawPublishTests.Made();
            Variable = null;
            (OriginalHandler, OriginalEnvironment) = (OpenClawPublisher.CreateHandler, BearerTokens.GetEnvironment);
            OpenClawPublisher.CreateHandler = () => throw new AssertionException("nothing is to be sent");
            BearerTokens.GetEnvironment = Name => Name == "CAMPERTRON_OPENCLAW_TOKEN" ? Variable : null;
        }

        [TearDown]
        public void RestoreSeams() => (OpenClawPublisher.CreateHandler, BearerTokens.GetEnvironment) = (OriginalHandler, OriginalEnvironment);

        private static void NowhereIn(object Root, params string[] Secrets)
        {
            List<string> Shown = PushoverFormTests.Texts(Root);
            Assert.That(Shown, Has.Count.GreaterThan(20), "the walk reaches the form");
            Assert.That(Secrets.Any(S => Shown.Any(T => T.Contains(S, StringComparison.Ordinal))), Is.False, "a token is in a text an interface can show");
        }

        // ---- setting it up ----

        [Test]
        public void EverySetting_GoesFromItsBoxToTheFile_ThatOnlySaveCreates_AndTheStartAcceptsIt()
        {
            Write(General, Notifications);
            SettingsViewModel All = Settings();
            OpenClawSettingsViewModel F = All.OpenClaw;
            Assert.That((F.IsMissing, F.IsNew, F.IsEditable, F.Enabled.IsChecked, F.IsDirty, F.CanSave), Is.EqualTo((false, true, true, false, false, false)));
            Assert.That((F.Server.Text, F.Mode.Selected!.Value, F.AgentId.Text, F.HooksPath.Text, F.TimeoutSeconds.Text), Is.EqualTo(("", (object)OpenClawMode.Agent, "", "", "30")), "the defaults");
            Assert.That(F.HookToken.State, Is.EqualTo("No hook token is stored in OpenClaw.yaml."));
            Assert.That(F.Test.UnavailableReason, Is.EqualTo("OpenClaw.yaml does not exist yet: enter the server and set up the hook token, and save it first."));

            F.Enabled.IsChecked = true;
            F.Server.Text = "http://192.0.2.7:18789";
            F.Mode.Selected = F.Mode.Choices.Single(C => C.Value.Equals(OpenClawMode.Wake));
            F.HookToken.Plain.Text = " " + Token + " ";
            F.AgentId.Text = "camper";
            F.HooksPath.Text = "/my/hooks";
            F.TimeoutSeconds.Text = "45";
            Assert.That(File.Exists(OpenClaw), Is.False, "editing creates nothing");
            Assert.That(F.PreviewText, Does.Not.Contain(Token));
            F.Save();
            Assert.That(F.StatusText, Is.EqualTo("Created OpenClaw.yaml with your settings."));
            OpenClawConfig Saved = Yaml.LoadSettingsFile<OpenClawConfig>(OpenClaw)!;
            Assert.That((Saved.Enabled, Saved.Server, Saved.Mode, Saved.Token == Token, Saved.TokenFileWritten), Is.EqualTo((true, "http://192.0.2.7:18789", OpenClawMode.Wake, true, false)));
            Assert.That((Saved.AgentId, Saved.HooksPath, Saved.TimeoutSeconds), Is.EqualTo(("camper", "/my/hooks", 45)));
            Assert.That(ConfigValidation.MonitoringStartErrors(Folder, OutputType.Notifications, Now), Is.Empty, "the monitoring's start accepts it");
            Assert.That(NotificationsStatus.ProviderReady(Folder, "OpenClaw.yaml", Now), Is.True);
            if (!OperatingSystem.IsWindows())
            {
                Assert.That(File.GetUnixFileMode(OpenClaw), Is.EqualTo(UnixFileMode.UserRead | UnixFileMode.UserWrite), "it can hold a token: the owner's only");
            }
            NowhereIn(All, Token);
        }

        [Test]
        public void OnlyWhatTheUserChanged_IsWritten()
        {
            OpenClawSettingsViewModel F = Form();
            F.Server.Text = "https://claw.example.invalid";
            F.HookToken.File.Text = Path.Join(Folder, "hook.token");
            F.Save();
            Assert.That(Text(OpenClaw).Split('\n').Where(L => L.Length > 0 && L[0] != '#').Select(L => L.Split(':')[0]), Is.EquivalentTo(new[] { "enabled", "server", "tokenFile" }), "no default is written out");
            Assert.That(Yaml.LoadSettingsFile<OpenClawConfig>(OpenClaw)!.Enabled, Is.False, "a complete file turns nothing on");
        }

        // an optional setting's emptied box takes its line out, so OpenClaw's own default counts again; the server's too
        [Test]
        public void AnEmptiedBox_TakesItsLineOut_AndNothingElse()
        {
            Write(OpenClaw, Stored() + "agentId: camper\nhooksPath: /my/hooks\n");
            OpenClawSettingsViewModel F = Form();
            F.AgentId.Text = string.Empty;
            F.HooksPath.Text = string.Empty;
            F.Save();
            Assert.That(Text(OpenClaw), Is.EqualTo(Stored()));
            Assert.That(Yaml.LoadSettingsFile<OpenClawConfig>(OpenClaw)!.EffectiveHooksPath, Is.EqualTo("/hooks"));
            F.Server.Text = string.Empty;
            Assert.That(F.Server.MessageText, Does.Contain("server is empty"));
            F.Revert();
            Assert.That((F.Server.Text, F.IsDirty), Is.EqualTo(("https://claw.example.invalid", false)));
        }

        // ---- what is refused ----

        [TestCase("claw:18789", "server must be the address of OpenClaw's gateway only")]
        [TestCase("https://claw.example.invalid/hooks/agent", "server must be the address of OpenClaw's gateway only")]
        public void AServerThatIsNone_IsSaidAtItsBox_AndNeverSaved(string Entered, string Words)
        {
            Write(OpenClaw, Stored());
            OpenClawSettingsViewModel F = Form();
            F.Server.Text = Entered;
            Assert.That(F.Server.MessageText, Does.StartWith("Error: " + Words));
            F.Save();
            Assert.That((F.StatusIsError, Text(OpenClaw)), Is.EqualTo((true, Stored())));
        }

        [TestCase("0")]
        [TestCase("121")]
        [TestCase("soon")]
        [TestCase("")]
        public void ATimeLimitOutOfRange_IsSaid_AlsoWhileOpenClawIsOff_AndNeverSaved(string Entered)
        {
            Write(OpenClaw, Stored("false"));
            OpenClawSettingsViewModel F = Form();
            F.TimeoutSeconds.Text = Entered;
            Assert.That((F.TimeoutSeconds.MessageText, F.CanSave, F.RevertCommand.CanExecute(null)), Is.EqualTo(("Error: Enter a whole number of seconds from 1 to 120, such as 30.", false, true)));
            F.Save();
            Assert.That(Text(OpenClaw), Is.EqualTo(Stored("false")));
            F.Revert();
            Assert.That(F.TimeoutSeconds.Text, Is.EqualTo("30"));
        }

        [Test]
        public void OtherValuesTheStartWouldRefuse_AreSaidAtTheirFields()
        {
            Write(OpenClaw, Stored());
            OpenClawSettingsViewModel F = Form();
            F.AgentId.Text = "two words";
            F.HooksPath.Text = "hooks";
            F.HookToken.Plain.Text = "two words";
            F.TimeoutSeconds.Text = "10";
            Assert.That(F.AgentId.MessageText, Does.StartWith("Error: agentId must be one line"));
            Assert.That(F.HooksPath.MessageText, Does.StartWith("Error: hooksPath must be OpenClaw's hooks.path"));
            Assert.That(F.HookToken.Plain.MessageText, Does.StartWith("Error: token has a space"));
            Assert.That(F.TimeoutSeconds.MessageText, Does.StartWith("Warning: timeoutSeconds is below 20"));
            Assert.That(F.CanSave, Is.False);
        }

        // a mode the file has as a number nothing knows is kept as it is until the user chooses one
        [Test]
        public void AModeThatIsNone_IsShownAsInvalid_AndReplacedByAChoice()
        {
            Write(OpenClaw, Stored() + "mode: 7\n");
            OpenClawSettingsViewModel F = Form();
            Assert.That((F.Mode.Selected?.Label, F.Mode.IsError), Is.EqualTo(("Not a valid choice (kept as the file has it)", true)));
            F.Mode.Selected = F.Mode.Choices[0];
            F.Save();
            Assert.That(Yaml.LoadSettingsFile<OpenClawConfig>(OpenClaw)!.Mode, Is.EqualTo(OpenClawMode.Agent));
        }

        // ---- the hook token ----

        [Test]
        public void TheToken_IsWriteOnly_ReplacedInPlace_RemovedByItsButton_AndInNoBackup()
        {
            Write(OpenClaw, Stored());
            OpenClawSettingsViewModel F = Form();
            Assert.That((F.HookToken.Plain.Text, F.HookToken.State), Is.EqualTo(("", "The hook token is stored in OpenClaw.yaml. It is never shown here.")));
            string New = OpenClawPublishTests.Made();
            F.HookToken.Plain.Text = New;
            Assert.That(F.PreviewSummary, Is.EqualTo("Changes: token (hidden)"));
            F.Save();
            Assert.That(Text(OpenClaw), Is.EqualTo(Stored().Replace(Token, New)));
            Assert.That(F.StatusText, Is.EqualTo("Saved OpenClaw.yaml. The previous version is in OpenClaw.yaml.bak, without its hook token."));
            Assert.That((F.HookToken.RemoveLabel, F.HookToken.RemoveFileLabel), Is.EqualTo(("Remove the hook token", "Stop using the hook token file")));
            F.HookToken.RemoveCommand.Execute(null);
            Assert.That(F.HookToken.State, Is.EqualTo("The hook token will be removed from OpenClaw.yaml when you save."));
            F.Save();
            Assert.That(Directory.GetFiles(Folder).Any(P => File.ReadAllText(P).Contains(Token) || File.ReadAllText(P).Contains(New)), Is.False, "neither is in any file");
            Assert.That(F.Server.Text, Is.EqualTo("https://claw.example.invalid"), "the other settings stay");
            NowhereIn(F, Token, New);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ATokensFileThatIsNotThere_IsSaid_AnErrorOnlyWhileItIsUsed_AndNeverBlocksSave(bool On)
        {
            Write(General, Notifications);
            Write(OpenClaw, Stored(On ? "true" : "false"));
            OpenClawSettingsViewModel F = Form();
            F.HookToken.File.Text = Path.Join(Folder, "absent");
            Assert.That(F.HookToken.File.MessageText, Does.Contain("tokenFile: absent doesn't exist on this computer, so the monitoring with OpenClaw on " + (On ? "refuses" : "would refuse") + " to start on this computer."));
            Assert.That((F.HookToken.File.Severity, F.CanSave), Is.EqualTo((On ? "Error" : "Warning", true)));
            Assert.That(F.HookToken.Plain.MessageText, Does.Contain("token is not used, because tokenFile is set"));
            F.Save();
            Assert.That(F.HookToken.CanRemoveFile, Is.True);
            F.HookToken.RemoveFileCommand.Execute(null);
            F.Save();
            Assert.That(Text(OpenClaw), Is.EqualTo(Stored(On ? "true" : "false")));
        }

        [Test]
        public void TheSourcesAndTheVariable_AreSaidInOrder_NeverAValue()
        {
            Variable = Token;
            OpenClawSettingsViewModel F = Form();
            string[] Lines = F.Sources.Split('\n');
            Assert.That((Lines[0].Contains("never falls back to the next one", StringComparison.Ordinal), Lines[1][..12], Lines[3]), Is.EqualTo((true, "1. Its file,", "3. The plain text stored in OpenClaw.yaml.")));
            Assert.That(Lines[2], Does.StartWith("2. The environment variable CAMPERTRON_OPENCLAW_TOKEN"));
            CredentialSettings Only = F.Credentials.Single();
            Assert.That(SecretVariableWording.Line(SecretVariableWording.CredentialLabel(Only, SecretVariableWording.Console), Only.VariableIsSet), Is.EqualTo("CAMPERTRON_OPENCLAW_TOKEN set where this console runs: Yes"));
            Assert.That(SecretVariableWording.CredentialNote(Only), Does.EndWith("when no hook token file is set, before the plain-text hook token."));
            NowhereIn(F, Token);
        }

        // ---- the Output, the General form and a search under the name ----

        [TestCase("Notifications", true, "Output is Notifications: the monitoring sends OpenClaw notifications while Enabled is on, with every other provider that is on.", "Info: OpenClaw.yaml: OpenClaw is on. With Output Notifications, Campertron sends new results with it.")]
        [TestCase("Email", true, "OpenClaw is on, but Output Email does not use it: only Output Notifications sends with OpenClaw. Choose it in General.yaml.", "Warning: OpenClaw.yaml: OpenClaw is on, but Output Email does not use it: only Output Notifications sends with OpenClaw.")]
        [TestCase("Ntfy", false, "Output is Ntfy: OpenClaw is used only by the monitoring, with Output Notifications while Enabled is on.", "Info: OpenClaw.yaml: OpenClaw is off.")]
        public void ItsFormAndTheGeneralForm_SayWhatTheChosenOutputDoesWithOpenClaw(string Output, bool On, string Own, string InGeneral)
        {
            Write(General, Notifications.Replace("Notifications", Output));
            Write(OpenClaw, Stored(On ? "true" : "false"));
            SettingsViewModel All = Settings();
            Assert.That(All.OpenClaw.ModeText, Is.EqualTo(Own));
            Assert.That(All.General.ProviderLines[^2].Text, Is.EqualTo(InGeneral));
        }

        // OpenClaw alone carries Output Notifications, chosen in the General form once its file is saved
        [Test]
        public void OutputNotifications_IsSavedOnceOpenClawIsOn_AndTheForms_LeadToEachOther()
        {
            Write(General, Notifications.Replace("Notifications", "Console"));
            Write(Path.Join(Folder, "Mine.yaml"), SearchText);
            SettingsViewModel All = Settings();
            All.OpenClaw.AgentId.Text = "camper";
            Assert.That(All.HasUnsavedChanges, Is.True, "an unsaved OpenClaw.yaml alone counts");
            All.OpenClaw.Revert();
            Assert.That(All.HasUnsavedChanges, Is.False);
            void Choose() => All.General.OutputTo.Selected = All.General.OutputTo.Choices.Single(C => C.Value.Equals(OutputType.Notifications));
            Choose();
            Assert.That((All.General.CanSave, All.General.OutputTo.MessageText!.Contains("Turn Enabled on in Email.yaml, Ntfy.yaml, Pushover.yaml, OpenClaw.yaml or Webhook.yaml", StringComparison.Ordinal)), Is.EqualTo((false, true)));
            All.OpenClaw.Enabled.IsChecked = true;
            All.OpenClaw.Server.Text = "https://claw.example.invalid";
            All.OpenClaw.HookToken.Plain.Text = Token;
            All.OpenClaw.Save();
            Assert.That(All.General.CanSave, Is.True, All.General.OutputTo.MessageText);
            All.General.Save();
            Assert.That((Text(General).StartsWith("outputTo: Notifications\n", StringComparison.Ordinal), All.HasUnsavedChanges), Is.EqualTo((true, false)));
            Assert.That(All.OpenClaw.ModeText, Does.StartWith("Output is Notifications: the monitoring sends OpenClaw notifications"), "told as soon as it is saved");
            All.IsOpenClawSelected = true;
            Assert.That((All.IsOpenClawSelected, All.IsGeneralSelected), Is.EqualTo((true, false)));
            All.OpenClaw.ShowGeneralCommand.Execute(null);
            Assert.That((All.IsOpenClawSelected, All.IsGeneralSelected), Is.EqualTo((false, true)));
        }

        [Test]
        public void ASearchNamedOpenClawYaml_IsNeverShownOrWrittenAsSettings()
        {
            Write(General, Notifications);
            Write(OpenClaw, SearchText);
            SettingsViewModel All = Settings();
            OpenClawSettingsViewModel F = All.OpenClaw;
            Assert.That((F.NameIsTaken, F.IsEditable, F.CanSave, F.StateText), Is.EqualTo((true, false, false, ConfigFiles.NameTakenMessage("OpenClaw.yaml"))));
            Assert.That(F.FieldList.Any(S => S.IsEditable), Is.False);
            F.Enabled.IsChecked = true;
            F.Server.Text = "https://claw.example.invalid";
            F.TimeoutSeconds.Text = "40";
            F.Mode.Selected = F.Mode.Choices[1];
            F.Save();
            F.Create();
            Assert.That(Text(OpenClaw), Is.EqualTo(SearchText));
            Assert.That(F.Test.UnavailableReason, Is.EqualTo("OpenClaw's settings can't be used while a search file has the name OpenClaw.yaml."));
            Assert.That(All.General.ProviderLines[^2].Text, Is.EqualTo("Warning: " + ConfigFiles.NameTakenMessage("OpenClaw.yaml")));
            File.Move(OpenClaw, Path.Join(Folder, "Mine.yaml"));
            All.CheckForExternalChanges();
            Assert.That((F.NameIsTaken, F.IsNew, F.IsEditable), Is.EqualTo((false, true, true)));
        }

        // ---- the test notification ----

        internal sealed class Answering : HttpMessageHandler
        {
            internal readonly List<(string Address, string? Token, string Body)> Seen = new();
            internal HttpStatusCode Status = HttpStatusCode.OK;
            protected override HttpResponseMessage Send(HttpRequestMessage Request, CancellationToken Cancel)
            {
                using var Reader = new StreamReader(Request.Content!.ReadAsStream(Cancel));
                Seen.Add((Request.RequestUri!.AbsoluteUri, Request.Headers.Authorization?.Parameter, Reader.ReadToEnd()));
                return new HttpResponseMessage(Status) { Content = new StringContent(Request.RequestUri!.AbsolutePath.EndsWith("/wake", StringComparison.Ordinal) ? "{\"ok\":true,\"eventOutcome\":\"queued\"}" : "{\"ok\":true,\"runId\":\"cnry\"}") };
            }
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage Request, CancellationToken Cancel) => Task.FromResult(Send(Request, Cancel));
        }

        [Test]
        public void TheTest_SendsTheSavedFile_OnlyWhenNothingIsUnsaved_AndSaysTheResult()
        {
            Write(OpenClaw, Stored("false"));
            var Handler = new Answering();
            OpenClawPublisher.CreateHandler = () => Handler;
            OpenClawSettingsViewModel F = Form();
            TestNotificationResult Send()
            {
                Assert.That(F.Test.TryBegin(), Is.True, F.Test.UnavailableReason);
                Assert.That(F.Test.TryBegin(), Is.False, "one at a time");
                TestNotificationResult Result = F.Test.Send(() => new DateTime(2027, 1, 2, 9, 5, 0), CancellationToken.None);
                F.Test.End(Result);
                NowhereIn(F, Token);
                Assert.That(Result.Text, Does.Not.Contain("cnry"));
                return Result;
            }
            F.AgentId.Text = "camper";
            Assert.That((F.Test.CanSend, F.Test.UnavailableReason), Is.EqualTo((false, "The test uses OpenClaw.yaml as it is saved: save or revert your changes first.")));
            F.Revert();
            Assert.That(Send().Text, Does.StartWith("Info: OpenClaw accepted the test notification at 09:05. Whether its agent tells you about it shows only there"));
            Assert.That((Handler.Seen.Single().Address, Handler.Seen.Single().Token == Token), Is.EqualTo(("https://claw.example.invalid/hooks/agent", true)));
            Assert.That(Handler.Seen.Single().Body, Does.Contain("Tell your user that it arrived."));
            Handler.Status = HttpStatusCode.Unauthorized;
            Assert.That((Send().Text, F.Test.ResultIsError), Is.EqualTo((F.Test.ResultText, true)));
            Assert.That(F.Test.ResultText, Does.StartWith("Error: the test notification could not be sent: OpenClaw refused the hook token (HTTP 401)."));
            Variable = "";
            File.WriteAllText(OpenClaw, Stored("false"));
            Assert.That(Send().Text, Does.Contain("CAMPERTRON_OPENCLAW_TOKEN is set but empty"), "no fallback to the plain-text token");
            Assert.That(Handler.Seen, Has.Count.EqualTo(2));
            Assert.That(Directory.GetFiles(Folder).Select(Path.GetFileName), Is.EqualTo(new[] { "OpenClaw.yaml" }), "nothing written");
        }

        [Test]
        public void EverythingOfTheForm_HasALabelAHintAndAKeyOfTheFile()
        {
            OpenClawSettingsViewModel F = Form();
            Assert.That(F.FieldList.Select(S => S.Key), Is.EqualTo(new[] { "enabled", "server", "mode", "tokenFile", "token", "agentId", "hooksPath", "timeoutSeconds" }));
            Assert.That(F.FieldList.Select(S => S.Key), Is.EquivalentTo(F.Session.Keys));
            Assert.That(F.FieldList.OfType<TextSettingField>().Where(S => S.IsSecret).Select(S => S.Key), Is.EqualTo(new[] { "token" }));
            Assert.That(F.FieldList.Where(S => S.Hint.Length < 20 || S.Label.Count(C => C == '_') != 1).Select(S => S.Key), Is.Empty);
            Assert.That(F.FieldList.Select(S => char.ToUpperInvariant(S.Label[S.Label.IndexOf('_') + 1])), Is.Unique);
            Assert.That(F.Mode.Hint, Does.Contain(OpenClawMessages.MaxWakeChars.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)), "the limit it names is the message's");
        }
    }
}
