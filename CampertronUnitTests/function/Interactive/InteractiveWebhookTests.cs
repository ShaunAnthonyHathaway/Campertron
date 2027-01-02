using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.Interactive;
using CampertronLibrary.function.Interactive.Settings;
using CampertronUnitTests.function.Base;
using CampertronUnitTests.function.Forms;

namespace CampertronUnitTests.function.Interactive
{
    // The interactive console's Notifications > Webhook (v0.7.2, D211, D214; business-rules §43, business-rules-settings §58):
    // Webhook.yaml in the shared form, set up from nothing, its address shown only when asked, its token typed without being
    // shown, its test after a yes, a search under its name, and the summary. A handler of the tests receives the test.
    [NonParallelizable]
    public class InteractiveWebhookTests : ConfigEditTestBase
    {
        private const string SearchText = "displayName: Mine\nautoRun: true\ncampgroundID: '232447'\ntotalHumans: 2\nsearchBy: DaysOut\nsearchValue: 7\nshowMonday: true\nconsecutiveDays: 1\n";
        private string Token = string.Empty, Key = string.Empty;
        private Func<HttpMessageHandler> OriginalHandler = null!;
        private Func<string, string?> OriginalEnvironment = null!;
        private WebhookFormTests.Answering Handler = null!;

        private string Webhook => Path.Join(Folder, "Webhook.yaml");
        private string Url => "https://hooks.example.invalid/in/" + Key;
        private string Stored(string Enabled = "true") => "enabled: " + Enabled + "\nurl: " + Url + "\n";

        [SetUp]
        public void Seams()
        {
            (Token, Key) = (WebhookPublishTests.Made(), WebhookPublishTests.Made("key-"));
            (OriginalHandler, OriginalEnvironment) = (WebhookPublisher.CreateHandler, BearerTokens.GetEnvironment);
            Handler = new WebhookFormTests.Answering();
            WebhookPublisher.CreateHandler = () => Handler;
            BearerTokens.GetEnvironment = Name => null;
            Write(General, "outputTo: Notifications\n");
        }

        [TearDown]
        public void RestoreSeams()
        {
            (WebhookPublisher.CreateHandler, BearerTokens.GetEnvironment) = (OriginalHandler, OriginalEnvironment);
            Handler.Dispose();
        }

        private static Pick P(string Label) => new Pick(Label);
        private static TerminalInput L(string Text) => TerminalInput.Line(Text);
        private static readonly TerminalInput Yes = TerminalInput.Line("y");

        private MenuTerminal Run(bool AddressShown, params object[] InTheForm)
        {
            var Terminal = new MenuTerminal(new object[] { P("Notifications"), P("Webhook") }.Concat(InTheForm)
                .Concat(new object[] { P("Back to Notifications"), P("Back to the main menu"), P("Status"), P("Exit") }).ToArray());
            int Code = InteractiveConsole.Run(new InteractiveSession(Terminal, typeof(InteractiveConsole).Assembly, () => new DateTime(2027, 1, 2, 9, 5, 0, DateTimeKind.Utc),
                () => new CampertronInternalConfig { ConfigPath = Folder, CachePath = Path.Join(Folder, "cache") }));
            Assert.That(Code, Is.EqualTo(0), string.Join("\n", Terminal.Texts.TakeLast(4)));
            string All = Terminal.AllText + Out + Err;
            Assert.That((All.Contains(Token, StringComparison.Ordinal), All.Contains(Key, StringComparison.Ordinal)), Is.EqualTo((false, AddressShown)), "the token, then the address (neither is repeated here)");
            return Terminal;
        }

        [Test]
        public void TheWebhook_IsSetUpFromNothing_WithoutAnEditor_AndTested()
        {
            MenuTerminal Terminal = Run(false,
                P("Change Enabled: send new openings to the webhook"), Yes,
                P("Change Address"), L(Url),
                P("Change Token (plain text, if it needs one)"), L(Token),
                P("Save"), Yes,
                P("Send a test notification"), Yes);
            Assert.That(Terminal.SecretReads, Is.EqualTo(1), "the token alone is typed without being shown");
            Assert.That(Terminal.Prompts, Does.Contain("New webhook token (not shown as you type): "));
            Assert.That(Terminal.Texts, Does.Contain("  Address: set, not shown (choose Show the address to see it)"));
            WebhookConfig Saved = Yaml.LoadSettingsFile<WebhookConfig>(Webhook)!;
            Assert.That((Saved.Enabled, Saved.Url == Url, Saved.Token == Token), Is.EqualTo((true, true, true)));
            Assert.That(ConfigValidation.MonitoringStartErrors(Folder, OutputType.Notifications, Now), Is.Empty);
            Assert.That((Handler.Seen.Single().Address == Url, Handler.Seen.Single().Token == Token), Is.EqualTo((true, true)), "one test, with the saved file");
            Assert.That(Terminal.Texts.Any(T => T.Trim() == "Webhook.yaml: found"), Is.True, "Status lists it");
        }

        [Test]
        public void LookingAtTheWebhook_CreatesAndSendsNothing_AndSaysHowItWorks()
        {
            MenuTerminal Terminal = Run(false);
            WebhookSettingsViewModel Shared = new SettingsViewModel(Folder, () => Now).Webhook;
            Assert.That(Terminal.Texts, Does.Contain(Shared.ModeHelp).And.Contain(Shared.ModeText).And.Contain("  Address: (empty)"));
            Assert.That(Terminal.Texts.Any(T => T.StartsWith("CAMPERTRON_WEBHOOK_TOKEN set where this console runs: No. Only whether it is set is shown", StringComparison.Ordinal)), Is.True);
            Assert.That(Directory.GetFiles(Folder).Select(Path.GetFileName), Is.EqualTo(new[] { "General.yaml" }));
            Assert.That(Handler.Seen, Is.Empty);
        }

        // D214: others can see a terminal, so the address is shown after a yes only, and so are the lines that hold it
        [Test]
        public void TheAddress_IsShownOnlyAfterAYes()
        {
            Write(Webhook, Stored());
            TerminalInput No = L("n");
            MenuTerminal Hidden = Run(false, P("Show the address"), No, P("Change Address"), TerminalInput.Escape);
            Assert.That(Hidden.Prompts.Any(Q => Q.StartsWith("Show the address on", StringComparison.Ordinal)), Is.True);
            Assert.That(Run(true, P("Show the address"), Yes).Texts, Does.Contain("  Address: " + Url));
            object[] Edit = { P("Change Timeout (seconds)"), L("40"), P("Show the changes Save would write") };
            MenuTerminal Changes = Run(false, Edit.Concat(new object[] { No, P("Revert changes"), Yes }).ToArray());
            Assert.That(Changes.Prompts.Any(Q => Q.StartsWith("The lines can show the address.", StringComparison.Ordinal)), Is.True);
        }

        [Test]
        public void ASearchNamedWebhookYaml_IsSaid_AndHasNothingToChange()
        {
            Write(Webhook, SearchText);
            MenuTerminal Terminal = Run(false);
            Assert.That(Terminal.Texts.Any(T => T.Contains(ConfigFiles.NameTakenMessage("Webhook.yaml"), StringComparison.Ordinal)), Is.True);
            Assert.That(Terminal.Texts.Any(T => T.StartsWith("  Address:", StringComparison.Ordinal) || T.Contains("232447", StringComparison.Ordinal)), Is.False);
            Assert.That(Terminal.Texts.Any(T => T.Trim() == "Webhook.yaml: " + InteractiveWording.FoundSearchFile), Is.True, "Status");
            Assert.That(Text(Webhook), Is.EqualTo(SearchText));
        }

        [Test]
        public void TheSummary_SaysWhetherTheWebhookIsOn_AndWhetherTheStartWouldAcceptIt()
        {
            string Of() => InteractiveNotifications.Summary(Folder, Now).Single(F => F.Label == "Webhook.yaml").Value;
            Assert.That(Of(), Is.EqualTo("not found"));
            Write(Webhook, Stored("false"));
            Assert.That(Of(), Is.EqualTo("found; the webhook is off"));
            Write(Webhook, Stored());
            Assert.That(Of(), Is.EqualTo("found; the webhook is on, and a start with outputTo: Notifications would accept it as it is saved"), "no token is no problem");
            Write(Webhook, Stored() + "tokenFile: '" + Path.Join(Folder, "absent") + "'\n");
            Assert.That(Of(), Is.EqualTo("found; the webhook is on, but a start with outputTo: Notifications would refuse it as it is saved: choose Webhook to see why"));
            Write(Webhook, SearchText);
            Assert.That(Of(), Is.EqualTo("a search file has this name, so the webhook can't be set up: choose Webhook to see why"));
        }
    }
}
