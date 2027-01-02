using System.Net;
using System.Text.Json;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;
using CampertronUnitTests.function.Base;

namespace CampertronUnitTests.function.Forms
{
    // Webhook.yaml's form, which the interactive console, the desktop GUI and the web UI share (v0.7.2, D211, D214;
    // business-rules-settings §58): each setting from its box to the file, the address shown in its own box and nowhere else, the
    // write-only and optional token, the words for the chosen Output, the General form's line, a search under the file's name,
    // and the test. What it shares with the other providers' forms PushoverFormTests and OpenClawFormTests check too. Temporary
    // folders and made-up secrets only; the test notification meets a handler of the tests, never a receiver.
    [NonParallelizable]
    public class WebhookFormTests : ConfigEditTestBase
    {
        private const string Notifications = "outputTo: Notifications\nrefreshRidbDataDayInterval: 30\nautoRefresh: false\n";
        private const string SearchText = "displayName: Mine\nautoRun: true\ncampgroundID: '232447'\ntotalHumans: 2\nsearchBy: DaysOut\nsearchValue: 7\nshowMonday: true\nconsecutiveDays: 1\n";
        private string Token = string.Empty, Key = string.Empty;
        private string? Variable;
        private Func<HttpMessageHandler> OriginalHandler = null!;
        private Func<string, string?> OriginalEnvironment = null!;

        private string Webhook => Path.Join(Folder, "Webhook.yaml");
        private string Url => "https://hooks.example.invalid/in/" + Key;
        private SettingsViewModel Settings() => new SettingsViewModel(Folder, () => Now);
        private WebhookSettingsViewModel Form() => Settings().Webhook;
        private string Stored(string Enabled = "true") => "# mine\nenabled: " + Enabled + " # push\nurl: " + Url + "\ntoken: " + Token + " # its token\n";

        [SetUp]
        public void Seams()
        {
            (Token, Key) = (WebhookPublishTests.Made(), WebhookPublishTests.Made("key-"));
            Variable = null;
            (OriginalHandler, OriginalEnvironment) = (WebhookPublisher.CreateHandler, BearerTokens.GetEnvironment);
            WebhookPublisher.CreateHandler = () => throw new AssertionException("nothing is to be sent");
            BearerTokens.GetEnvironment = Name => Name == "CAMPERTRON_WEBHOOK_TOKEN" ? Variable : null;
        }

        [TearDown]
        public void RestoreSeams() => (WebhookPublisher.CreateHandler, BearerTokens.GetEnvironment) = (OriginalHandler, OriginalEnvironment);

        private static List<string> Holding(object Root, string Secret)
        {
            List<string> Shown = PushoverFormTests.Texts(Root);
            Assert.That(Shown, Has.Count.GreaterThan(20), "the walk reaches the form");
            return Shown.Where(T => T.Contains(Secret, StringComparison.Ordinal)).ToList();
        }

        // the token in no text an interface can show; the address in its own box only, and in the lines of its own change
        private void AssertSecrets(WebhookSettingsViewModel F)
        {
            Assert.That(Holding(F, Token), Is.Empty);
            Assert.That(Holding(F, Key).Where(T => T != F.Url.Text && T != F.PreviewText), Is.Empty);
        }

        // ---- setting it up ----

        [Test]
        public void EverySetting_GoesFromItsBoxToTheFile_ThatOnlySaveCreates_AndTheStartAcceptsIt()
        {
            Write(General, Notifications);
            WebhookSettingsViewModel F = Form();
            Assert.That((F.IsMissing, F.IsNew, F.IsEditable, F.Enabled.IsChecked, F.IsDirty, F.CanSave), Is.EqualTo((false, true, true, false, false, false)));
            Assert.That((F.Url.Text, F.TimeoutSeconds.Text, F.Token.State), Is.EqualTo(("", "30", "No webhook token is stored in Webhook.yaml.")), "the defaults");
            Assert.That(F.Test.UnavailableReason, Is.EqualTo("Webhook.yaml does not exist yet: enter the webhook's address, and save it first."));
            F.Enabled.IsChecked = true;
            F.Url.Text = Url;
            F.Token.Plain.Text = " " + Token + " ";
            F.TimeoutSeconds.Text = "45";
            Assert.That(File.Exists(Webhook), Is.False, "editing creates nothing");
            Assert.That(F.PreviewText, Does.Not.Contain(Token));
            F.Save();
            Assert.That(F.StatusText, Is.EqualTo("Created Webhook.yaml with your settings."));
            WebhookConfig Saved = Yaml.LoadSettingsFile<WebhookConfig>(Webhook)!;
            Assert.That((Saved.Enabled, Saved.Url == Url, Saved.Token == Token, Saved.TokenFileWritten, Saved.TimeoutSeconds), Is.EqualTo((true, true, true, false, 45)));
            Assert.That(ConfigValidation.MonitoringStartErrors(Folder, OutputType.Notifications, Now), Is.Empty, "the monitoring's start accepts it");
            if (!OperatingSystem.IsWindows())
            {
                Assert.That(File.GetUnixFileMode(Webhook), Is.EqualTo(UnixFileMode.UserRead | UnixFileMode.UserWrite), "it holds secrets: the owner's only");
            }
            AssertSecrets(F);
        }

        // the address alone is enough
        [Test]
        public void WithoutAToken_ItIsReady_AndNothingAsksForOne()
        {
            Write(General, Notifications);
            Write(Path.Join(Folder, "Mine.yaml"), SearchText);
            WebhookSettingsViewModel F = Form();
            F.Enabled.IsChecked = true;
            F.Url.Text = Url;
            F.Save();
            Assert.That(Text(Webhook).Split('\n').Where(L => L.Length > 0 && L[0] != '#').Select(L => L.Split(':')[0]), Is.EqualTo(new[] { "enabled", "url" }), "no default is written out");
            Assert.That(F.FieldList.Where(S => S.HasMessage).Select(S => S.Key), Is.Empty);
            Assert.That((F.StatusIsError, NotificationsStatus.ProviderReady(Folder, "Webhook.yaml", Now)), Is.EqualTo((false, true)));
            Assert.That(Settings().General.OutputTo.HasMessage, Is.False, Settings().General.OutputTo.MessageText);
        }

        // ---- what is refused ----

        [TestCase("hooks.example.invalid/in", "Error: url must be the webhook's whole address")]
        [TestCase("https://u:p@hooks.example.invalid", "Error: url must be the webhook's whole address")]
        [TestCase("http://192.0.2.7:5678/in", "Warning: url uses http")]
        [TestCase("", "Error: url is empty")]
        public void AnAddress_IsJudgedAtItsBox(string Entered, string Words)
        {
            Write(Webhook, Stored());
            WebhookSettingsViewModel F = Form();
            F.Url.Text = Entered;
            Assert.That((F.Url.MessageText!.StartsWith(Words, StringComparison.Ordinal), F.CanSave), Is.EqualTo((true, Words[0] == 'W')), F.Url.MessageText);
            F.Revert();
            Assert.That((F.Url.Text == Url, F.IsDirty), Is.EqualTo((true, false)));
        }

        [TestCase("0")]
        [TestCase("121")]
        [TestCase("")]
        public void ATimeLimitOutOfRange_IsSaid_AlsoWhileTheWebhookIsOff_AndNeverSaved(string Entered)
        {
            Write(Webhook, Stored("false"));
            WebhookSettingsViewModel F = Form();
            F.TimeoutSeconds.Text = Entered;
            Assert.That((F.TimeoutSeconds.MessageText, F.CanSave), Is.EqualTo(("Error: Enter a whole number of seconds from 1 to 120, such as 30.", false)));
            F.Save();
            Assert.That(Text(Webhook), Is.EqualTo(Stored("false")));
        }

        // ---- the secrets ----

        [Test]
        public void TheToken_IsWriteOnly_TheAddressIsNot_AndNeitherStaysInABackup()
        {
            Write(Webhook, Stored());
            WebhookSettingsViewModel F = Form();
            Assert.That((F.Token.Plain.Text, F.Token.State, F.Url.Text == Url), Is.EqualTo(("", "The webhook token is stored in Webhook.yaml. It is never shown here.", true)));
            string NewToken = WebhookPublishTests.Made(), NewUrl = Url.Replace(Key, WebhookPublishTests.Made("key-"));
            F.Token.Plain.Text = NewToken;
            F.Save();
            Assert.That(F.StatusText, Is.EqualTo("Saved Webhook.yaml. The previous version is in Webhook.yaml.bak, without its webhook token."));
            F.Url.Text = NewUrl;
            F.Save();
            Assert.That(F.StatusText, Is.EqualTo("Saved Webhook.yaml. The previous version is in Webhook.yaml.bak, without its address."));
            Assert.That(Text(Webhook), Is.EqualTo(Stored().Replace(Token, NewToken).Replace(Url, NewUrl)));
            Assert.That((F.Token.RemoveLabel, F.Token.RemoveFileLabel), Is.EqualTo(("Remove the webhook token", "Stop using the webhook token file")));
            F.Token.RemoveCommand.Execute(null);
            Assert.That(F.Token.State, Is.EqualTo("The webhook token will be removed from Webhook.yaml when you save."));
            F.Save();
            Assert.That(Directory.GetFiles(Folder).Any(P => new[] { Token, NewToken, Key }.Any(File.ReadAllText(P).Contains)), Is.False, "no old secret is in any file");
            AssertSecrets(F);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ATokensFileThatIsNotThere_IsSaid_AnErrorOnlyWhileItIsUsed(bool On)
        {
            Write(General, Notifications);
            Write(Webhook, Stored(On ? "true" : "false"));
            WebhookSettingsViewModel F = Form();
            F.Token.File.Text = Path.Join(Folder, "absent");
            Assert.That(F.Token.File.MessageText, Does.Contain("tokenFile: absent doesn't exist on this computer, so the monitoring with the webhook on " + (On ? "refuses" : "would refuse") + " to start on this computer."));
            Assert.That((F.Token.File.Severity, F.CanSave), Is.EqualTo((On ? "Error" : "Warning", true)));
        }

        [Test]
        public void TheSourcesAndTheVariable_AreSaidInOrder_NeverAValue()
        {
            Variable = Token;
            WebhookSettingsViewModel F = Form();
            string[] Lines = F.Sources.Split('\n');
            Assert.That(Lines[0], Does.StartWith("The token is optional: when none of these is set up, the webhook is called without one.").And.Contain("never falls back to the next one, or sends without it, when that one can't be used"));
            Assert.That((Lines[1][..12], Lines[3]), Is.EqualTo(("1. Its file,", "3. The plain text stored in Webhook.yaml.")));
            Assert.That(Lines[2], Does.StartWith("2. The environment variable CAMPERTRON_WEBHOOK_TOKEN"));
            CredentialSettings Only = F.Credentials.Single();
            Assert.That(SecretVariableWording.Line(SecretVariableWording.CredentialLabel(Only, SecretVariableWording.Console), Only.VariableIsSet), Is.EqualTo("CAMPERTRON_WEBHOOK_TOKEN set where this console runs: Yes"));
            Assert.That(SecretVariableWording.CredentialNote(Only), Does.EndWith("when no webhook token file is set, before the plain-text webhook token."));
            Assert.That(Holding(F, Token), Is.Empty);
        }

        // ---- the Output, the General form and a search under the name ----

        [TestCase("Notifications", true, "Output is Notifications: the monitoring sends webhook notifications while Enabled is on, with every other provider that is on.", "Info: Webhook.yaml: the webhook is on. With Output Notifications, Campertron sends new results with it.")]
        [TestCase("Email", true, "The webhook is on, but Output Email does not use it: only Output Notifications sends with the webhook. Choose it in General.yaml.", "Warning: Webhook.yaml: the webhook is on, but Output Email does not use it: only Output Notifications sends with the webhook.")]
        [TestCase("Ntfy", false, "Output is Ntfy: the webhook is used only by the monitoring, with Output Notifications while Enabled is on.", "Info: Webhook.yaml: the webhook is off.")]
        public void ItsFormAndTheGeneralForm_SayWhatTheChosenOutputDoesWithTheWebhook(string Output, bool On, string Own, string InGeneral)
        {
            Write(General, Notifications.Replace("Notifications", Output));
            Write(Webhook, Stored(On ? "true" : "false"));
            SettingsViewModel All = Settings();
            Assert.That(All.Webhook.ModeText, Is.EqualTo(Own));
            Assert.That(All.General.ProviderLines.Last().Text, Is.EqualTo(InGeneral));
        }

        // the webhook alone carries Output Notifications, chosen in the General form once its file is saved
        [Test]
        public void OutputNotifications_IsSavedOnceTheWebhookIsOn_AndTheForms_LeadToEachOther()
        {
            Write(General, Notifications.Replace("Notifications", "Console"));
            Write(Path.Join(Folder, "Mine.yaml"), SearchText);
            SettingsViewModel All = Settings();
            All.Webhook.TimeoutSeconds.Text = "50";
            Assert.That(All.HasUnsavedChanges, Is.True, "an unsaved Webhook.yaml alone counts");
            All.Webhook.Revert();
            Assert.That(All.HasUnsavedChanges, Is.False);
            All.General.OutputTo.Selected = All.General.OutputTo.Choices.Single(C => C.Value.Equals(OutputType.Notifications));
            Assert.That(All.General.CanSave, Is.False);
            All.Webhook.Enabled.IsChecked = true;
            All.Webhook.Url.Text = Url;
            All.Webhook.Save();
            Assert.That(All.General.CanSave, Is.True, All.General.OutputTo.MessageText);
            All.General.Save();
            Assert.That((Text(General).StartsWith("outputTo: Notifications\n", StringComparison.Ordinal), All.HasUnsavedChanges), Is.EqualTo((true, false)));
            Assert.That(All.Webhook.ModeText, Does.StartWith("Output is Notifications: the monitoring sends webhook notifications"), "told as soon as it is saved");
            All.IsWebhookSelected = true;
            Assert.That((All.IsWebhookSelected, All.IsOpenClawSelected, All.IsGeneralSelected), Is.EqualTo((true, false, false)));
            All.Webhook.ShowGeneralCommand.Execute(null);
            Assert.That((All.IsWebhookSelected, All.IsGeneralSelected), Is.EqualTo((false, true)));
        }

        [Test]
        public void ASearchNamedWebhookYaml_IsNeverShownOrWrittenAsSettings()
        {
            Write(General, Notifications);
            Write(Webhook, SearchText);
            SettingsViewModel All = Settings();
            WebhookSettingsViewModel F = All.Webhook;
            Assert.That((F.NameIsTaken, F.IsEditable, F.CanSave, F.StateText), Is.EqualTo((true, false, false, ConfigFiles.NameTakenMessage("Webhook.yaml"))));
            F.Enabled.IsChecked = true;
            F.Url.Text = Url;
            F.TimeoutSeconds.Text = "40";
            F.Save();
            F.Create();
            Assert.That(Text(Webhook), Is.EqualTo(SearchText));
            Assert.That(F.Test.UnavailableReason, Is.EqualTo("The webhook's settings can't be used while a search file has the name Webhook.yaml."));
            Assert.That(All.General.ProviderLines.Last().Text, Is.EqualTo("Warning: " + ConfigFiles.NameTakenMessage("Webhook.yaml")));
            File.Move(Webhook, Path.Join(Folder, "Mine.yaml"));
            All.CheckForExternalChanges();
            Assert.That((F.NameIsTaken, F.IsNew, F.IsEditable), Is.EqualTo((false, true, true)));
        }

        // ---- the test notification ----

        internal sealed class Answering : HttpMessageHandler
        {
            internal readonly List<(string Address, string? Token, string Body)> Seen = new();
            internal HttpStatusCode Status = HttpStatusCode.NoContent;
            protected override HttpResponseMessage Send(HttpRequestMessage Request, CancellationToken Cancel)
            {
                using var Reader = new StreamReader(Request.Content!.ReadAsStream(Cancel));
                Seen.Add((Request.RequestUri!.AbsoluteUri, Request.Headers.Authorization?.Parameter, Reader.ReadToEnd()));
                return new HttpResponseMessage(Status) { Content = new StringContent("cnry") };
            }
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage Request, CancellationToken Cancel) => Task.FromResult(Send(Request, Cancel));
        }

        [Test]
        public void TheTest_SendsTheSavedFile_OnlyWhenNothingIsUnsaved_AndSaysTheResult()
        {
            Write(Webhook, Stored("false"));
            var Handler = new Answering();
            WebhookPublisher.CreateHandler = () => Handler;
            WebhookSettingsViewModel F = Form();
            TestNotificationResult Send()
            {
                Assert.That(F.Test.TryBegin(), Is.True, F.Test.UnavailableReason);
                TestNotificationResult Result = F.Test.Send(() => new DateTime(2027, 1, 2, 9, 5, 0), CancellationToken.None);
                F.Test.End(Result);
                AssertSecrets(F);
                Assert.That(Result.Text, Does.Not.Contain("cnry"));
                return Result;
            }
            F.TimeoutSeconds.Text = "40";
            Assert.That((F.Test.CanSend, F.Test.UnavailableReason), Is.EqualTo((false, "The test uses Webhook.yaml as it is saved: save or revert your changes first.")));
            F.Revert();
            Assert.That(Send().Text, Does.StartWith("Info: the webhook answered with success at 09:05. What its receiver does with the notification shows only there"));
            Assert.That((Handler.Seen.Single().Address == Url, Handler.Seen.Single().Token == Token), Is.EqualTo((true, true)));
            Assert.That(JsonDocument.Parse(Handler.Seen.Single().Body).RootElement.GetProperty("event").GetString(), Is.EqualTo("test"));
            Handler.Status = HttpStatusCode.Forbidden;
            Assert.That((Send().Text, F.Test.ResultIsError), Is.EqualTo((F.Test.ResultText, true)));
            Assert.That(F.Test.ResultText, Does.StartWith("Error: the test notification could not be sent: the receiver refused the request (HTTP 403)."));
            Variable = "";
            Assert.That(Send().Text, Does.Contain("CAMPERTRON_WEBHOOK_TOKEN is set but empty"), "no fallback to the plain-text token, nor to none");
            Assert.That(Handler.Seen, Has.Count.EqualTo(2));
            Assert.That(Directory.GetFiles(Folder).Select(Path.GetFileName), Is.EqualTo(new[] { "Webhook.yaml" }), "nothing written");
        }

        [Test]
        public void EverythingOfTheForm_HasALabelAHintAndAKeyOfTheFile_AndNamesEveryFieldOfTheJson()
        {
            WebhookSettingsViewModel F = Form();
            Assert.That(F.FieldList.Select(S => S.Key), Is.EqualTo(new[] { "enabled", "url", "tokenFile", "token", "timeoutSeconds" }));
            Assert.That(F.FieldList.Select(S => S.Key), Is.EquivalentTo(F.Session.Keys));
            Assert.That(F.FieldList.OfType<TextSettingField>().Where(S => S.IsSecret).Select(S => S.Key), Is.EqualTo(new[] { "token" }));
            Assert.That(F.FieldList.Where(S => S.Hint.Length < 20 || S.Label.Count(C => C == '_') != 1).Select(S => S.Key), Is.Empty);
            Assert.That(F.FieldList.Select(S => char.ToUpperInvariant(S.Label[S.Label.IndexOf('_') + 1])), Is.Unique);
            foreach (JsonProperty Field in JsonDocument.Parse(WebhookPublisher.Json(WebhookMessages.Test("id"))).RootElement.EnumerateObject())
            {
                Assert.That(F.ModeHelp, Does.Match("\\b" + Field.Name + "\\b"));
            }
            SettingsViewModel All = Settings();
            Assert.That(new SettingsFileViewModel[] { All.General, All.Email, All.Ntfy, All.Pushover, All.OpenClaw, All.Webhook, All.Web }.Where(Each => Each.OnRequest != null)
                .Select(Each => (Each.OnRequest!.Key, Each.OnRequestNoun)), Is.EqualTo(new[] { ("topic", "topic"), ("url", "address") }), "what a terminal shows only when asked");
        }
    }
}
