using System.Net;
using System.Security.Cryptography;
using System.Xml.Linq;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;

namespace CampertronWebTests
{
    // Settings > Pushover.yaml, email's own switch and Output Notifications in the web UI, on the real host (v0.7.1's PR 4,
    // D204; business-rules-settings §32, §54): the shared form's fields and words; both credentials write-only, in no page,
    // address or file but Pushover.yaml; each change a POST with the owner's session and this page's token; a search file
    // under the name; the test notification with the saved file, one at a time, rate-limited. Made-up credentials in a
    // temporary folder; a handler of the tests answers the test notification, never a server.
    public class PushoverPageTests
    {
        private const string EmailText = "smtpServer: smtp.example.invalid\nsmtpPort: 587\nsmtpUsername: web-user\nsendToAddressList:\n- one@example.invalid\nsendFromAddress: from@example.invalid\n";
        private const string SearchText = "displayName: Mine\nautoRun: true\ncampgroundID: '232447'\ntotalHumans: 2\nsearchBy: DaysOut\nsearchValue: 7\nshowMonday: true\nconsecutiveDays: 1\n";
        private string Token = string.Empty, User = string.Empty;
        private Func<HttpMessageHandler> OriginalHandler = null!;
        private Func<string, string?> OriginalEnvironment = null!;
        private readonly Dictionary<string, string> Variables = new(StringComparer.Ordinal);
        private Answering Handler = null!;

        private static string Made() => RandomNumberGenerator.GetString("abcdefghijkmnpqrstuvwxyz", 1) + RandomNumberGenerator.GetString("abcdefghijkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789", 29);
        private string Stored(string Enabled = "true") => "# mine\nenabled: " + Enabled + "\nappToken: " + Token + "\nuserKey: " + User + "\n";
        private static string FileOf(WebTestHost Host, string Name) => Path.Join(Host.Folder, Name);
        private static XElement? Element(WebPage Page, string Id) => SettingsForm.Element(Page, Id);

        [SetUp]
        public void Seams()
        {
            (Token, User) = (Made(), Made());
            Variables.Clear();
            OriginalHandler = PushoverPublisher.CreateHandler;
            OriginalEnvironment = PushoverCredentials.GetEnvironment;
            Handler = new Answering();
            PushoverPublisher.CreateHandler = () => Handler;
            PushoverCredentials.GetEnvironment = Name => { lock (Variables) { return Variables.TryGetValue(Name, out string? Value) ? Value : null; } };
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
            internal readonly List<string> Bodies = new();
            internal HttpStatusCode Status = HttpStatusCode.OK;
            internal string Answer = "{\"status\":1,\"request\":\"cnry\"}";
            internal Exception? Failure;
            protected override HttpResponseMessage Send(HttpRequestMessage Request, CancellationToken Cancel)
            {
                string Body = Request.Content!.ReadAsStringAsync(Cancel).GetAwaiter().GetResult();
                lock (Bodies)
                {
                    Bodies.Add(Body);
                }
                return Failure == null ? new HttpResponseMessage(Status) { Content = new StringContent(Answer) } : throw Failure;
            }
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage Request, CancellationToken Cancel) => Task.FromResult(Send(Request, Cancel));
        }

        // a page the owner asked for or an action's, with neither credential in it (boolean: a failure's message shows none)
        private async Task<WebPage> Clean(Task<WebPage> Asked, params string[] Also)
        {
            WebPage Page = await Asked;
            string Whole = Page.Body + string.Join("\n", Page.Location ?? string.Empty);
            Assert.That(Also.Append(Token).Append(User).Any(S => Whole.Contains(S, StringComparison.Ordinal)), Is.False, "a credential is in a page");
            Assert.That(Page.Body, Does.Not.Contain("cnry"));
            return Page;
        }

        private Task<WebPage> Act(Browser Owner, WebPage Page, string? Action, params (string, string)[] Changes) =>
            Clean(Owner.Post("/settings/pushover" + (Action == null ? "?handler=test" : ""), SettingsForm.Fields(Page, Action, Changes).ToArray()));

        // ---- who may use it ----

        [Test]
        public async Task ThePage_NeedsTheOwner_AndEveryChangeItsToken()
        {
            await using WebTestHost Host = await WebTestHost.Start(WithPassword: true);
            File.WriteAllText(FileOf(Host, "Pushover.yaml"), Stored());
            using Browser Visitor = Host.Browser();
            WebPage Refused = await Clean(Visitor.Get("/settings/pushover"));
            Assert.That((Refused.Status, Refused.Location), Is.EqualTo((HttpStatusCode.Redirect, "/signin?returnUrl=%2Fsettings%2Fpushover")));
            foreach (string Address in new[] { "/settings/pushover", "/settings/pushover?handler=test" })
            {
                Assert.That((await Visitor.Post(Address, ("action", "remove-credential.appToken"))).Status, Is.Not.EqualTo(HttpStatusCode.OK), Address);
            }

            using Browser Owner = await Host.SignedIn();
            WebPage Page = await Clean(Owner.Get("/settings/pushover"));
            List<(string, string)> Fields = SettingsForm.Fields(Page, "save", ("secret.appToken", Made()));
            Assert.That((await Owner.Post("/settings/pushover", Fields.Append(("__RequestVerificationToken", "forged")).ToArray())).Status, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That((await Owner.Post("/settings/pushover?handler=test", SettingsForm.Fields(Page, null).Append(("__RequestVerificationToken", "forged")).ToArray())).Status, Is.EqualTo(HttpStatusCode.BadRequest));
            Owner.Origin = "http://evil.example";
            Assert.That((await Owner.Post("/settings/pushover", Fields.ToArray())).Status, Is.EqualTo(HttpStatusCode.Forbidden));
            Owner.Origin = Host.Root.GetLeftPart(UriPartial.Authority);
            Assert.That((await Clean(Owner.Get("/settings/pushover?action=save&secret.appToken=" + new string('b', 30)))).Status, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(File.ReadAllText(FileOf(Host, "Pushover.yaml")), Is.EqualTo(Stored()), "nothing changed");
            Assert.That(Handler.Bodies, Is.Empty, "nothing sent");
        }

        // ---- setting it up, replacing, removing ----

        [Test]
        public async Task Pushover_IsSetUpOnThePage_WriteOnly_ReplacedAndRemovedButNeverShown()
        {
            await using WebTestHost Host = await WebTestHost.Start(WithPassword: true);
            string Saved = FileOf(Host, "Pushover.yaml");
            using Browser Owner = await Host.SignedIn();
            WebPage Page = await Clean(Owner.Get("/settings/pushover"));
            Assert.That(Page.Xml().Descendants("h2").First().Value, Is.EqualTo("Pushover settings (Pushover.yaml)"));
            Assert.That(Element(Page, "f-appToken-state")!.Value, Is.EqualTo("No application token is stored in Pushover.yaml."));
            foreach (string Id in new[] { "f-appToken", "f-userKey" })
            {
                XElement Box = Element(Page, Id)!;
                Assert.That((Box.Attribute("type")?.Value, Box.Attribute("value"), Box.Attribute("autocomplete")?.Value), Is.EqualTo(("password", (XAttribute?)null, "new-password")), Id);
            }
            Assert.That(File.Exists(Saved), Is.False, "looking creates nothing");

            WebPage Checked = await Act(Owner, Page, "check", ("f.enabled", "true"), ("secret.appToken", Token), ("secret.userKey", User));
            Assert.That(Element(Checked, "f-appToken-state")!.Value, Does.StartWith("A new application token was entered: Save writes it"));
            Assert.That(Element(Checked, "f-appToken")!.Attribute("value"), Is.Null, "never put back into the page");
            Assert.That(File.Exists(Saved), Is.False);
            WebPage Created = await Act(Owner, Checked, "save");
            Assert.That(Element(Created, "status")!.Value, Does.Contain("Created Pushover.yaml with your settings."));
            PushoverConfig Written = Yaml.LoadSettingsFile<PushoverConfig>(Saved)!;
            Assert.That((Written.Enabled, Written.AppToken == Token, Written.UserKey == User), Is.EqualTo((true, true, true)), "an empty box kept what was entered");

            string New = Made();
            WebPage Replaced = await Act(Owner, Created, "save", ("secret.appToken", New));
            Assert.That(Element(Replaced, "status")!.Value, Does.Contain("without its application token"));
            Assert.That(Directory.GetFiles(Host.Folder).Any(F => File.ReadAllText(F).Contains(Token)), Is.False, "the replaced token is in no file");
            WebPage Removed = await Act(Owner, Replaced, "remove-credential.appToken");
            Assert.That(Element(Removed, "f-appToken-state")!.Value, Is.EqualTo("The application token will be removed from Pushover.yaml when you save."));
            Assert.That(Element(Removed, "f-appToken")!.Attribute("autofocus")?.Value, Is.EqualTo("autofocus"));
            WebPage Gone = await Act(Owner, Removed, "save");
            Assert.That(Element(Gone, "f-appToken-state")!.Value, Is.EqualTo("No application token is stored in Pushover.yaml."));
            Assert.That(Directory.GetFiles(Host.Folder).Any(F => File.ReadAllText(F).Contains(New)), Is.False);
            Assert.That(Yaml.LoadSettingsFile<PushoverConfig>(Saved)!.UserKey == User, Is.True, "the other one stays");
            Assert.That(Gone.Xml().Descendants("button").Select(B => (string?)B.Attribute("value")), Does.Not.Contain("remove-credential.appToken").And.Contain("remove-credential.userKey"));
        }

        [Test]
        public async Task ACredentialsFile_IsSetByItsPath_AndItsButtonTakesItOut()
        {
            await using WebTestHost Host = await WebTestHost.Start(WithPassword: true);
            File.WriteAllText(FileOf(Host, "Pushover.yaml"), Stored());
            using Browser Owner = await Host.SignedIn();
            WebPage Page = await Clean(Owner.Get("/settings/pushover"));
            WebPage Set = await Act(Owner, Page, "save", ("f.userKeyFile", "/run/secrets/absent-user-key"));
            Assert.That(Yaml.LoadSettingsFile<PushoverConfig>(FileOf(Host, "Pushover.yaml"))!.UserKeyFile, Is.EqualTo("/run/secrets/absent-user-key"), "saved: it may exist only where the monitoring runs");
            Assert.That(Element(Set, "f-userKeyFile-msg")!.Value, Does.Contain("absent-user-key doesn't exist on this computer"));
            WebPage Out = await Act(Owner, Set, "remove-credential-file.userKeyFile");
            Assert.That(Element(Out, "f-userKeyFile")!.Attribute("autofocus")?.Value, Is.EqualTo("autofocus"));
            await Act(Owner, Out, "save");
            Assert.That(File.ReadAllText(FileOf(Host, "Pushover.yaml")), Is.EqualTo(Stored()));
        }

        // a button's value the page never offered does nothing (a credential's removal under the other's or another key)
        [TestCase("remove-credential.appTokenFile")]
        [TestCase("remove-credential-file.appToken")]
        [TestCase("remove-credential.enabled")]
        [TestCase("remove-credential.")]
        [TestCase("remove-password")]
        public async Task AnActionThePageDoesNotOffer_ChangesNothing(string Action)
        {
            await using WebTestHost Host = await WebTestHost.Start(WithPassword: true);
            File.WriteAllText(FileOf(Host, "Pushover.yaml"), Stored());
            using Browser Owner = await Host.SignedIn();
            WebPage After = await Act(Owner, await Clean(Owner.Get("/settings/pushover")), Action);
            Assert.That(After.Status, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(Element(After, "f-appToken-state")!.Value + Element(After, "f-userKey-state")!.Value, Is.EqualTo(
                "The application token is stored in Pushover.yaml. It is never shown here.The user key is stored in Pushover.yaml. It is never shown here."));
            Assert.That(Element(After, "preview"), Is.Null);
        }

        [Test]
        public async Task ARefusedCredential_IsSaidAtItsBox_WithoutIt_AndNeverSaved()
        {
            await using WebTestHost Host = await WebTestHost.Start(WithPassword: true);
            File.WriteAllText(FileOf(Host, "Pushover.yaml"), Stored());
            using Browser Owner = await Host.SignedIn();
            string Short = Made()[1..];
            WebPage Refused = await Act(Owner, await Clean(Owner.Get("/settings/pushover")), "save", ("secret.userKey", Short));
            Assert.That(Refused.Body.Contains(Short, StringComparison.Ordinal), Is.False);
            Assert.That(Element(Refused, "f-userKey-msg")!.Value, Is.EqualTo("Error: userKey must be 30 letters and digits, as Pushover shows it."));
            Assert.That(Element(Refused, "f-userKey")!.Attribute("aria-invalid")?.Value, Is.EqualTo("true"));
            Assert.That(Element(Refused, "error-summary")!.Descendants("a").Any(A => A.Attribute("href")?.Value == "#f-userKey"), Is.True);
            Assert.That(File.ReadAllText(FileOf(Host, "Pushover.yaml")), Is.EqualTo(Stored()));
            WebPage Reverted = await Act(Owner, Refused, "revert");
            Assert.That(Element(Reverted, "error-summary"), Is.Null);
        }

        // ---- what the page says ----

        [Test]
        public async Task ThePage_SaysItsSourcesInOrder_AndOnlyWhetherTheVariablesAreSet()
        {
            lock (Variables)
            {
                Variables["CAMPERTRON_PUSHOVER_USER"] = User;
            }
            await using WebTestHost Host = await WebTestHost.Start(WithPassword: true);
            File.WriteAllText(FileOf(Host, "General.yaml"), "outputTo: Email\nrefreshRidbDataDayInterval: 30\nautoRefresh: false\n");
            File.WriteAllText(FileOf(Host, "Pushover.yaml"), Stored());
            using Browser Owner = await Host.SignedIn();
            WebPage Page = await Clean(Owner.Get("/settings/pushover"));
            string Text = Page.Text();
            PushoverSettingsViewModel Shared = new SettingsViewModel(Host.Folder).Pushover;
            Assert.That(Text, Does.Contain("Pushover is on, but Output Email does not use it: only Output Notifications sends with Pushover. Choose it in General.yaml."));
            Assert.That(Page.Xml().Descendants("p").Select(P => P.Value), Does.Contain(Shared.Sources));
            string Facts(string Credential) => string.Join("|", Element(Page, "variable-" + Credential)!.Elements().Select(E => E.Value));
            Assert.That((Facts("appToken"), Facts("userKey")), Is.EqualTo(("CAMPERTRON_PUSHOVER_TOKEN set where this web UI runs|No", "CAMPERTRON_PUSHOVER_USER set where this web UI runs|Yes")));

            WebPage General = await Clean(Owner.Get("/settings/general"));
            Assert.That(General.Xml().Descendants("p").Where(P => ((string?)P.Attribute("class") ?? "").Contains("provider-line", StringComparison.Ordinal)).Select(P => P.Value),
                Is.EqualTo(new[] { "Warning: Pushover.yaml: Pushover is on, but Output Email does not use it: only Output Notifications sends with Pushover.", "Info: OpenClaw.yaml does not exist, so OpenClaw is off. To add OpenClaw notifications, choose OpenClaw.yaml above.", "Info: Webhook.yaml does not exist, so the webhook is off. To add webhook notifications, choose Webhook.yaml above." }));
            Assert.That((await Clean(Owner.Get("/"))).Text(), Does.Contain("Pushover.yaml"));
        }

        [Test]
        public async Task ASearchNamedPushoverYaml_IsSaid_WithNothingToChange_AndNeverWritten()
        {
            await using WebTestHost Host = await WebTestHost.Start(WithPassword: true);
            File.WriteAllText(FileOf(Host, "Pushover.yaml"), SearchText);
            using Browser Owner = await Host.SignedIn();
            WebPage Page = await Clean(Owner.Get("/settings/pushover"));
            Assert.That(Element(Page, "state")!.Value, Does.Contain(ConfigFiles.NameTakenMessage(ConfigFiles.PushoverFileName)));
            Assert.That(Page.Body, Does.Not.Contain("232447"));
            Assert.That(Page.Xml().Descendants("input").Where(I => (string?)I.Attribute("type") != "hidden").Select(I => (string?)I.Attribute("id")), Is.Empty, "no setting to edit");
            foreach (string Action in new[] { "save", "create", "recreate", "revert", "remove-credential.appToken" })
            {
                Page = await Act(Owner, Page, Action, ("f.enabled", "true"), ("present.enabled", "1"), ("secret.appToken", Token));
                Assert.That(Page.Status, Is.EqualTo(HttpStatusCode.OK), Action);
            }
            WebPage Tested = await Act(Owner, Page, null);
            Assert.That(Element(Tested, "test-result")!.Value, Does.Contain("Pushover's settings can't be used while a search file has the name Pushover.yaml."));
            Assert.That(Handler.Bodies, Is.Empty);
            Assert.That(File.ReadAllText(FileOf(Host, "Pushover.yaml")), Is.EqualTo(SearchText));
            Assert.That((await Owner.Get("/searches")).Text(), Does.Contain("Pushover.yaml"), "a search as any other");
        }

        // ---- email's switch and Output Notifications ----

        [Test]
        public async Task EmailsSwitchAndOutputNotifications_AreSetOnThePages_AndTheGuidedSetupKeepsTheSwitchAsItIs()
        {
            await using WebTestHost Host = await WebTestHost.Start(WithPassword: true);
            File.WriteAllText(FileOf(Host, "General.yaml"), "outputTo: Email\nrefreshRidbDataDayInterval: 30\nautoRefresh: false\n");
            File.WriteAllText(FileOf(Host, "Email.yaml"), EmailText);
            File.WriteAllText(FileOf(Host, "Mine.yaml"), SearchText);
            using Browser Owner = await Host.SignedIn();
            WebPage General = await Owner.Get("/settings/general");
            string Notifications = General.Xml().Descendants("label").Single(L => L.Value.StartsWith("Notifications: ", StringComparison.Ordinal)).Attribute("for")!.Value;
            string Value = Element(General, Notifications)!.Attribute("value")!.Value;
            WebPage Refused = await Owner.Post("/settings/general", SettingsForm.Fields(General, "save", ("f.outputTo", Value)).ToArray());
            Assert.That(Element(Refused, "f-outputTo-msg")!.Value, Does.Contain("because no notification provider is turned on."));
            Assert.That(File.ReadAllText(FileOf(Host, "General.yaml")), Does.StartWith("outputTo: Email\n"));

            WebPage Email = await Owner.Get("/settings/email");
            Assert.That(Element(Email, "f-enabled")!.Attribute("checked"), Is.Null, "a complete file alone turns nothing on");
            WebPage On = await Owner.Post("/settings/email", SettingsForm.Fields(Email, "save", ("f.enabled", "true")).ToArray());
            Assert.That(Element(On, "f-enabled")!.Attribute("checked")?.Value, Is.EqualTo("checked"));
            Assert.That(File.ReadAllText(FileOf(Host, "Email.yaml")).Replace("enabled: true\n", ""), Is.EqualTo(EmailText));
            WebPage Again = await Owner.Post("/settings/general", SettingsForm.Fields(await Owner.Get("/settings/general"), "save", ("f.outputTo", Value)).ToArray());
            Assert.That(File.ReadAllText(FileOf(Host, "General.yaml")), Does.StartWith("outputTo: Notifications\n"), Again.Text());

            // the guided setup's email step (D202: its two methods) shows no such switch and leaves it as it is
            WebPage Step = await Owner.Get("/guided-setup/email/notifications");
            Assert.That(Step.Status, Is.EqualTo(HttpStatusCode.OK));
            Assert.That((Element(Step, "f-enabled"), Element(Step, "f-smtpServer") != null), Is.EqualTo(((XElement?)null, true)));
            XElement Form = Step.Xml().Descendants("form").Single(F => F.Descendants("input").Any(I => (string?)I.Attribute("id") == "f-smtpServer"));
            var Fields = Form.Descendants("input").Where(I => (string?)I.Attribute("name") is not (null or "__RequestVerificationToken") && (string?)I.Attribute("type") is not ("checkbox" or "radio"))
                .Select(I => ((string)I.Attribute("name")!, (string?)I.Attribute("value") ?? "")).Where(F => F.Item1 != "f.smtpPort").Append(("f.smtpPort", "465")).Append(("action", "save")).ToArray();
            WebPage Edited = await Owner.Post((string)Form.Attribute("action")!, Fields);
            Assert.That(Edited.Status, Is.EqualTo(HttpStatusCode.OK));
            EmailConfig After = Yaml.LoadSettingsFile<EmailConfig>(FileOf(Host, "Email.yaml"))!;
            Assert.That((After.Enabled, After.SmtpPort), Is.EqualTo((true, (int?)465)), "the step saved its field and left the switch on");
        }

        // ---- the test notification ----

        [Test]
        public async Task TheTest_UsesTheSavedFile_AndEachFailureIsSaidInFixedWords()
        {
            await using WebTestHost Host = await WebTestHost.Start(WithPassword: true);
            File.WriteAllText(FileOf(Host, "Pushover.yaml"), Stored("false"));
            using Browser Owner = await Host.SignedIn();
            WebPage Page = await Clean(Owner.Get("/settings/pushover"));
            Assert.That(Handler.Bodies, Is.Empty, "showing the page sends nothing");
            string[] Before = Directory.GetFiles(Host.Folder).Select(F => F + File.GetLastWriteTimeUtc(F).Ticks).Order(StringComparer.Ordinal).ToArray();

            WebPage Sent = await Act(Owner, Page, null);
            Assert.That(Element(Sent, "test-result")!.Value, Does.StartWith("Info: Pushover accepted the test notification at "));
            Assert.That(Handler.Bodies.Single(), Does.StartWith("token=" + Token + "&user=" + User + "&"), "off or on: the test needs no Enabled");

            Handler.Status = HttpStatusCode.BadRequest;
            Handler.Answer = "{\"status\":0,\"errors\":[\"cnry\"]}";
            WebPage Rejected = await Act(Owner, Sent, null);
            Assert.That(Element(Rejected, "test-result")!.Value, Does.StartWith("Error: the test notification could not be sent: Pushover refused the application token, the user key or the message (HTTP 400)."));
            Handler.Failure = new HttpRequestException(HttpRequestError.ConnectionError, "cnry");
            WebPage Unreachable = await Act(Owner, Rejected, null);
            Assert.That(Element(Unreachable, "test-result")!.Value, Does.StartWith("Error: the test notification could not be sent: the network failed while sending."));

            WebPage Unsaved = await Act(Owner, Unreachable, null, ("f.enabled", "true"));
            Assert.That(Element(Unsaved, "test-result")!.Value, Is.EqualTo("Warning: The test uses Pushover.yaml as it is saved: save or revert your changes first."));
            Assert.That(Handler.Bodies, Has.Count.EqualTo(3));
            Assert.That(Directory.GetFiles(Host.Folder).Select(F => F + File.GetLastWriteTimeUtc(F).Ticks).Order(StringComparer.Ordinal), Is.EqualTo(Before), "nothing written");

            // the same limits as the other two tests: one at a time, five requests a minute
            WebSettingsWorkspaces Workspaces = Host.Service<WebSettingsWorkspaces>();
            Assert.That(Workspaces.TryBeginTest(), Is.True);
            WebPage Busy = await Act(Owner, await Act(Owner, Unsaved, "revert"), null);
            Assert.That(Element(Busy, "test-result")!.Value, Is.EqualTo("Warning: another test is being sent from this web UI. Wait for its result, then try again."));
            Workspaces.EndTest();
            Assert.That((await Owner.Post("/settings/pushover?handler=test", SettingsForm.Fields(Busy, null).ToArray())).Status, Is.EqualTo(HttpStatusCode.TooManyRequests));
            Assert.That(Handler.Bodies, Has.Count.EqualTo(3));
        }

        // ---- a session's entries ----

        [Test]
        public async Task AnEnteredCredential_EndsWithItsSession_AndNoOtherSessionSeesIt()
        {
            await using WebTestHost Host = await WebTestHost.Start(WithPassword: true);
            using Browser One = await Host.SignedIn();
            using Browser Two = await Host.SignedIn();
            await Act(One, await Clean(One.Get("/settings/pushover")), "check", ("secret.appToken", Token));
            Assert.That(Element(await Clean(Two.Get("/settings/pushover")), "f-appToken-state")!.Value, Is.EqualTo("No application token is stored in Pushover.yaml."));
            Assert.That(Element(await Clean(One.Get("/settings/pushover")), "f-appToken-state")!.Value, Does.StartWith("A new application token was entered"));
            await One.Post("/signout");
            using Browser Later = await Host.SignedIn();
            Assert.That(Element(await Clean(Later.Get("/settings/pushover")), "f-appToken-state")!.Value, Is.EqualTo("No application token is stored in Pushover.yaml."));
            Assert.That(File.Exists(FileOf(Host, "Pushover.yaml")), Is.False);
        }
    }
}
