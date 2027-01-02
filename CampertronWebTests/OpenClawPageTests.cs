using System.Net;
using System.Security.Cryptography;
using System.Xml.Linq;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;

namespace CampertronWebTests
{
    // Settings > OpenClaw.yaml in the web UI, on the real host (v0.7.2, D211, D213; business-rules-settings §32, §57): the shared
    // form's fields and words, set up, saved and tested on the page; the hook token write-only, in no page or address; only the
    // owner, with this page's token; a search file under the name. A made-up token in a temporary folder; a handler of the tests
    // answers the test notification, never a gateway.
    public class OpenClawPageTests
    {
        private const string Path_ = "/settings/openclaw";
        private const string SearchText = "displayName: Mine\nautoRun: true\ncampgroundID: '232447'\ntotalHumans: 2\nsearchBy: DaysOut\nsearchValue: 7\nshowMonday: true\nconsecutiveDays: 1\n";
        private string Token = string.Empty;
        private Func<HttpMessageHandler> OriginalHandler = null!;
        private Func<string, string?> OriginalEnvironment = null!;
        private Answering Handler = null!;

        private static string FileOf(WebTestHost Host) => Path.Join(Host.Folder, "OpenClaw.yaml");
        private static XElement? Element(WebPage Page, string Id) => SettingsForm.Element(Page, Id);
        private string Stored(string Enabled = "true") => "enabled: " + Enabled + "\nserver: https://claw.example.invalid\ntoken: " + Token + "\n";

        [SetUp]
        public void Seams()
        {
            Token = "oc-" + RandomNumberGenerator.GetHexString(40, true);
            (OriginalHandler, OriginalEnvironment) = (OpenClawPublisher.CreateHandler, BearerTokens.GetEnvironment);
            Handler = new Answering();
            OpenClawPublisher.CreateHandler = () => Handler;
            BearerTokens.GetEnvironment = Name => null;
        }

        [TearDown]
        public void RestoreSeams()
        {
            (OpenClawPublisher.CreateHandler, BearerTokens.GetEnvironment) = (OriginalHandler, OriginalEnvironment);
            Handler.Dispose();
        }

        private sealed class Answering : HttpMessageHandler
        {
            internal readonly List<(string Address, string? Token)> Seen = new();
            internal HttpStatusCode Status = HttpStatusCode.OK;
            protected override HttpResponseMessage Send(HttpRequestMessage Request, CancellationToken Cancel)
            {
                lock (Seen)
                {
                    Seen.Add((Request.RequestUri!.AbsoluteUri, Request.Headers.Authorization?.Parameter));
                }
                return new HttpResponseMessage(Status) { Content = new StringContent(Request.RequestUri!.AbsolutePath.EndsWith("/wake", StringComparison.Ordinal) ? "{\"ok\":true,\"eventOutcome\":\"queued\"}" : "{\"ok\":true,\"runId\":\"cnry\"}") };
            }
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage Request, CancellationToken Cancel) => Task.FromResult(Send(Request, Cancel));
        }

        // a page without the token in it (boolean: a failure's message shows none)
        private async Task<WebPage> Clean(Task<WebPage> Asked)
        {
            WebPage Page = await Asked;
            Assert.That((Page.Body + Page.Location).Contains(Token, StringComparison.Ordinal), Is.False, "the token is in a page");
            Assert.That(Page.Body, Does.Not.Contain("cnry"));
            return Page;
        }

        private Task<WebPage> Act(Browser Owner, WebPage Page, string? Action, params (string, string)[] Changes) =>
            Clean(Owner.Post(Path_ + (Action == null ? "?handler=test" : ""), SettingsForm.Fields(Page, Action, Changes).ToArray()));

        [Test]
        public async Task OpenClaw_IsSetUpOnThePage_Saved_AndTested()
        {
            await using WebTestHost Host = await WebTestHost.Start(WithPassword: true);
            using Browser Owner = await Host.SignedIn();
            WebPage Page = await Clean(Owner.Get(Path_));
            Assert.That(Page.Xml().Descendants("h2").First().Value, Is.EqualTo("OpenClaw settings (OpenClaw.yaml)"));
            Assert.That(Page.Xml().Descendants("nav").SelectMany(N => N.Descendants("a")).Single(A => (string?)A.Attribute("href") == Path_).Value, Is.EqualTo("OpenClaw.yaml"));
            XElement Box = Element(Page, "f-token")!;
            Assert.That((Box.Attribute("type")?.Value, Box.Attribute("value")), Is.EqualTo(("password", (XAttribute?)null)));
            OpenClawSettingsViewModel Shared = new SettingsViewModel(Host.Folder).OpenClaw;
            Assert.That(Page.Xml().Descendants("p").Select(P => P.Value), Does.Contain(Shared.Sources).And.Contain(Shared.ModeText));
            Assert.That(Page.Xml().Descendants("h3").Select(H => H.Value), Does.Contain(Shared.SourcesHeading));
            Assert.That(string.Join("|", Element(Page, "variable-token")!.Elements().Select(E => E.Value)), Is.EqualTo("CAMPERTRON_OPENCLAW_TOKEN set where this web UI runs|No"));
            Assert.That(File.Exists(FileOf(Host)), Is.False, "looking creates nothing");

            WebPage Created = await Act(Owner, Page, "save", ("f.enabled", "true"), ("f.server", "http://192.0.2.7:18789"), ("f.mode", "1"), ("secret.token", Token), ("f.agentId", "camper"), ("f.timeoutSeconds", "40"));
            Assert.That(Element(Created, "status")!.Value, Does.Contain("Created OpenClaw.yaml with your settings."));
            OpenClawConfig Saved = Yaml.LoadSettingsFile<OpenClawConfig>(FileOf(Host))!;
            Assert.That((Saved.Enabled, Saved.Server, Saved.Mode, Saved.Token == Token, Saved.AgentId, Saved.TimeoutSeconds), Is.EqualTo((true, "http://192.0.2.7:18789", OpenClawMode.Wake, true, "camper", 40)));
            Assert.That(Element(Created, "f-token-state")!.Value, Is.EqualTo("The hook token is stored in OpenClaw.yaml. It is never shown here."));

            WebPage Agent = await Act(Owner, Created, "save", ("f.mode", "0"));
            Assert.That(Handler.Seen, Is.Empty, "saving sends nothing");
            WebPage Sent = await Act(Owner, Agent, null);
            Assert.That(Element(Sent, "test-result")!.Value, Does.StartWith("Info: OpenClaw accepted the test notification at "));
            Assert.That((Handler.Seen.Single().Address, Handler.Seen.Single().Token == Token), Is.EqualTo(("http://192.0.2.7:18789/hooks/agent", true)));
            Handler.Status = HttpStatusCode.NotFound;
            Assert.That(Element(await Act(Owner, Sent, null), "test-result")!.Value, Does.StartWith("Error: the test notification could not be sent: OpenClaw has no hook at that address (HTTP 404)."));
            await Clean(Owner.Get("/")); //led to the guided setup once: this folder has no other file
            Assert.That((await Clean(Owner.Get("/"))).Text(), Does.Contain("OpenClaw.yaml"));
        }

        [Test]
        public async Task ThePage_NeedsTheOwnerAndItsToken_AndSaysWhatItRefuses()
        {
            await using WebTestHost Host = await WebTestHost.Start(WithPassword: true);
            File.WriteAllText(FileOf(Host), Stored());
            using Browser Visitor = Host.Browser();
            Assert.That((await Clean(Visitor.Get(Path_))).Status, Is.EqualTo(HttpStatusCode.Redirect));
            foreach (string Address in new[] { Path_, Path_ + "?handler=test" })
            {
                Assert.That((await Visitor.Post(Address, ("action", "remove-credential.token"))).Status, Is.Not.EqualTo(HttpStatusCode.OK), Address);
            }
            using Browser Owner = await Host.SignedIn();
            WebPage Page = await Clean(Owner.Get(Path_));
            Assert.That((await Owner.Post(Path_, SettingsForm.Fields(Page, "save", ("f.server", "https://other.example.invalid")).Append(("__RequestVerificationToken", "forged")).ToArray())).Status, Is.EqualTo(HttpStatusCode.BadRequest));
            WebPage Refused = await Act(Owner, Page, "save", ("f.server", "claw"), ("f.timeoutSeconds", "500"));
            Assert.That(Element(Refused, "f-server-msg")!.Value, Does.StartWith("Error: server must be the address of OpenClaw's gateway only"));
            Assert.That(Element(Refused, "error-summary")!.Descendants("a").Select(A => A.Attribute("href")!.Value), Does.Contain("#f-server").And.Contain("#f-timeoutSeconds"));
            Assert.That((File.ReadAllText(FileOf(Host)), Handler.Seen.Count), Is.EqualTo((Stored(), 0)), "nothing changed or sent");
        }

        [Test]
        public async Task TheToken_IsRemovedByItsButton_AndItsFileTakenOut()
        {
            await using WebTestHost Host = await WebTestHost.Start(WithPassword: true);
            File.WriteAllText(FileOf(Host), Stored());
            using Browser Owner = await Host.SignedIn();
            WebPage Set = await Act(Owner, await Clean(Owner.Get(Path_)), "save", ("f.tokenFile", "/run/secrets/absent-hook-token"));
            Assert.That(Element(Set, "f-tokenFile-msg")!.Value, Does.Contain("absent-hook-token doesn't exist on this computer"));
            WebPage Out = await Act(Owner, await Act(Owner, Set, "remove-credential-file.tokenFile"), "save");
            Assert.That(File.ReadAllText(FileOf(Host)), Is.EqualTo(Stored()));
            WebPage Gone = await Act(Owner, await Act(Owner, Out, "remove-credential.token"), "save");
            Assert.That(Element(Gone, "f-token-state")!.Value, Is.EqualTo("No hook token is stored in OpenClaw.yaml."));
            Assert.That(Directory.GetFiles(Host.Folder).Any(F => File.ReadAllText(F).Contains(Token)), Is.False);
        }

        [Test]
        public async Task ASearchNamedOpenClawYaml_IsSaid_WithNothingToChange_AndNeverWritten()
        {
            await using WebTestHost Host = await WebTestHost.Start(WithPassword: true);
            File.WriteAllText(FileOf(Host), SearchText);
            using Browser Owner = await Host.SignedIn();
            WebPage Page = await Clean(Owner.Get(Path_));
            Assert.That(Element(Page, "state")!.Value, Does.Contain(ConfigFiles.NameTakenMessage("OpenClaw.yaml")));
            Assert.That(Page.Xml().Descendants("input").Where(I => (string?)I.Attribute("type") != "hidden"), Is.Empty, "no setting to edit");
            Page = await Act(Owner, Page, "save", ("f.server", "https://claw.example.invalid"), ("secret.token", Token));
            Assert.That(Element(await Act(Owner, Page, null), "test-result")!.Value, Does.Contain("OpenClaw's settings can't be used while a search file has the name OpenClaw.yaml."));
            Assert.That((File.ReadAllText(FileOf(Host)), Handler.Seen.Count), Is.EqualTo((SearchText, 0)));
        }
    }
}
