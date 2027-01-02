using System.Net;
using System.Security.Cryptography;
using System.Xml.Linq;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;

namespace CampertronWebTests
{
    // Settings > Webhook.yaml in the web UI, on the real host (v0.7.2, D211, D214; business-rules-settings §32, §58): the shared
    // form's fields and words, set up, saved and tested on the page; the address in its own box and in no other text or address;
    // the token write-only, in no page; only the owner, with this page's token; a search file under the name. Made-up secrets in
    // a temporary folder; a handler of the tests answers the test notification, never a receiver.
    public class WebhookPageTests
    {
        private const string Path_ = "/settings/webhook";
        private const string SearchText = "displayName: Mine\nautoRun: true\ncampgroundID: '232447'\ntotalHumans: 2\nsearchBy: DaysOut\nsearchValue: 7\nshowMonday: true\nconsecutiveDays: 1\n";
        private string Token = string.Empty, Key = string.Empty;
        private Func<HttpMessageHandler> OriginalHandler = null!;
        private Func<string, string?> OriginalEnvironment = null!;
        private Answering Handler = null!;

        private string Url => "https://hooks.example.invalid/in/" + Key;
        private static string FileOf(WebTestHost Host) => Path.Join(Host.Folder, "Webhook.yaml");
        private static XElement? Element(WebPage Page, string Id) => SettingsForm.Element(Page, Id);
        private string Stored(string Enabled = "true") => "enabled: " + Enabled + "\nurl: " + Url + "\ntoken: " + Token + "\n";

        [SetUp]
        public void Seams()
        {
            (Token, Key) = ("wh-" + RandomNumberGenerator.GetHexString(40, true), "key-" + RandomNumberGenerator.GetHexString(40, true));
            (OriginalHandler, OriginalEnvironment) = (WebhookPublisher.CreateHandler, BearerTokens.GetEnvironment);
            Handler = new Answering();
            WebhookPublisher.CreateHandler = () => Handler;
            BearerTokens.GetEnvironment = Name => null;
        }

        [TearDown]
        public void RestoreSeams()
        {
            (WebhookPublisher.CreateHandler, BearerTokens.GetEnvironment) = (OriginalHandler, OriginalEnvironment);
            Handler.Dispose();
        }

        private sealed class Answering : HttpMessageHandler
        {
            internal readonly List<(string Address, string? Token)> Seen = new();
            internal HttpStatusCode Status = HttpStatusCode.Accepted;
            protected override HttpResponseMessage Send(HttpRequestMessage Request, CancellationToken Cancel)
            {
                lock (Seen)
                {
                    Seen.Add((Request.RequestUri!.AbsoluteUri, Request.Headers.Authorization?.Parameter));
                }
                return new HttpResponseMessage(Status) { Content = new StringContent("cnry") };
            }
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage Request, CancellationToken Cancel) => Task.FromResult(Send(Request, Cancel));
        }

        // a page without the token, and with the address in its box and in the lines of its own change at most (booleans: a failure's message shows neither)
        private async Task<WebPage> Clean(Task<WebPage> Asked)
        {
            WebPage Page = await Asked;
            Assert.That((Page.Body + Page.Location).Contains(Token, StringComparison.Ordinal), Is.False, "the token is in a page");
            Assert.That(Page.Body, Does.Not.Contain("cnry"));
            int Places = Page.Body.Contains(Key, StringComparison.Ordinal) ? Count(Element(Page, "f-url")?.Attribute("value")?.Value) + Page.Xml().Descendants("pre").Sum(P => Count(P.Value)) : 0;
            Assert.That(Count(Page.Body), Is.EqualTo(Places), "the address is outside its box and its change");
            Assert.That(Page.Location?.Contains(Key, StringComparison.Ordinal) ?? false, Is.False);
            return Page;
        }

        private int Count(string? Text) => (Text ?? string.Empty).Split(Key).Length - 1;

        private Task<WebPage> Act(Browser Owner, WebPage Page, string? Action, params (string, string)[] Changes) =>
            Clean(Owner.Post(Path_ + (Action == null ? "?handler=test" : ""), SettingsForm.Fields(Page, Action, Changes).ToArray()));

        [Test]
        public async Task TheWebhook_IsSetUpOnThePage_Saved_AndTested()
        {
            await using WebTestHost Host = await WebTestHost.Start(WithPassword: true);
            using Browser Owner = await Host.SignedIn();
            WebPage Page = await Clean(Owner.Get(Path_));
            Assert.That(Page.Xml().Descendants("h2").First().Value, Is.EqualTo("Webhook settings (Webhook.yaml)"));
            Assert.That(Page.Xml().Descendants("nav").SelectMany(N => N.Descendants("a")).Single(A => (string?)A.Attribute("href") == Path_).Value, Is.EqualTo("Webhook.yaml"));
            XElement Box = Element(Page, "f-token")!;
            Assert.That((Box.Attribute("type")?.Value, Box.Attribute("value")), Is.EqualTo(("password", (XAttribute?)null)));
            WebhookSettingsViewModel Shared = new SettingsViewModel(Host.Folder).Webhook;
            Assert.That(Page.Xml().Descendants("p").Select(P => P.Value), Does.Contain(Shared.Sources).And.Contain(Shared.ModeText));
            Assert.That(Page.Text(), Does.Contain("Any 2xx answer counts as delivered."));
            Assert.That(string.Join("|", Element(Page, "variable-token")!.Elements().Select(E => E.Value)), Is.EqualTo("CAMPERTRON_WEBHOOK_TOKEN set where this web UI runs|No"));
            Assert.That(File.Exists(FileOf(Host)), Is.False, "looking creates nothing");

            WebPage Created = await Act(Owner, Page, "save", ("f.enabled", "true"), ("f.url", Url), ("secret.token", Token), ("f.timeoutSeconds", "40"));
            Assert.That(Element(Created, "status")!.Value, Does.Contain("Created Webhook.yaml with your settings."));
            WebhookConfig Saved = Yaml.LoadSettingsFile<WebhookConfig>(FileOf(Host))!;
            Assert.That((Saved.Enabled, Saved.Url == Url, Saved.Token == Token, Saved.TimeoutSeconds), Is.EqualTo((true, true, true, 40)));
            Assert.That(Element(Created, "f-url")!.Attribute("value")!.Value == Url, Is.True, "to read and correct it (D214)");
            Assert.That(Element(Created, "f-token-state")!.Value, Is.EqualTo("The webhook token is stored in Webhook.yaml. It is never shown here."));

            Assert.That(Handler.Seen, Is.Empty, "saving sends nothing");
            WebPage Sent = await Act(Owner, Created, null);
            Assert.That(Element(Sent, "test-result")!.Value, Does.StartWith("Info: the webhook answered with success at "));
            Assert.That((Handler.Seen.Single().Address == Url, Handler.Seen.Single().Token == Token), Is.EqualTo((true, true)));
            Handler.Status = HttpStatusCode.Gone;
            Assert.That(Element(await Act(Owner, Sent, null), "test-result")!.Value, Does.StartWith("Error: the test notification could not be sent: the receiver has nothing at that address (HTTP 410)."));
            await Clean(Owner.Get("/")); //led to the guided setup once: this folder has no other file
            Assert.That((await Clean(Owner.Get("/"))).Text(), Does.Contain("Webhook.yaml"));
        }

        [Test]
        public async Task ThePage_NeedsTheOwnerAndItsToken_AndSaysWhatItRefuses()
        {
            await using WebTestHost Host = await WebTestHost.Start(WithPassword: true);
            File.WriteAllText(FileOf(Host), Stored());
            using Browser Visitor = Host.Browser();
            WebPage Asked = await Clean(Visitor.Get(Path_));
            Assert.That((Asked.Status, Asked.Body.Contains(Key)), Is.EqualTo((HttpStatusCode.Redirect, false)), "the address is the owner's only");
            foreach (string Address in new[] { Path_, Path_ + "?handler=test" })
            {
                Assert.That((await Visitor.Post(Address, ("action", "remove-credential.token"))).Status, Is.Not.EqualTo(HttpStatusCode.OK), Address);
            }
            using Browser Owner = await Host.SignedIn();
            WebPage Page = await Clean(Owner.Get(Path_));
            Assert.That((await Owner.Post(Path_, SettingsForm.Fields(Page, "save", ("f.url", "https://other.example.invalid")).Append(("__RequestVerificationToken", "forged")).ToArray())).Status, Is.EqualTo(HttpStatusCode.BadRequest));
            WebPage Refused = await Act(Owner, Page, "save", ("f.url", "hooks"), ("f.timeoutSeconds", "500"));
            Assert.That(Element(Refused, "f-url-msg")!.Value, Does.StartWith("Error: url must be the webhook's whole address"));
            Assert.That(Element(Refused, "error-summary")!.Descendants("a").Select(A => A.Attribute("href")!.Value), Does.Contain("#f-url").And.Contain("#f-timeoutSeconds"));
            Assert.That((File.ReadAllText(FileOf(Host)) == Stored(), Handler.Seen.Count), Is.EqualTo((true, 0)), "nothing changed or sent");
        }

        [Test]
        public async Task ASearchNamedWebhookYaml_IsSaid_WithNothingToChange_AndNeverWritten()
        {
            await using WebTestHost Host = await WebTestHost.Start(WithPassword: true);
            File.WriteAllText(FileOf(Host), SearchText);
            using Browser Owner = await Host.SignedIn();
            WebPage Page = await Clean(Owner.Get(Path_));
            Assert.That(Element(Page, "state")!.Value, Does.Contain(ConfigFiles.NameTakenMessage("Webhook.yaml")));
            Assert.That(Page.Xml().Descendants("input").Where(I => (string?)I.Attribute("type") != "hidden"), Is.Empty, "no setting to edit");
            Page = await Act(Owner, Page, "save", ("f.url", "https://hooks.example.invalid"), ("secret.token", Token));
            Assert.That(Element(await Act(Owner, Page, null), "test-result")!.Value, Does.Contain("The webhook's settings can't be used while a search file has the name Webhook.yaml."));
            Assert.That((File.ReadAllText(FileOf(Host)), Handler.Seen.Count), Is.EqualTo((SearchText, 0)));
        }
    }
}
