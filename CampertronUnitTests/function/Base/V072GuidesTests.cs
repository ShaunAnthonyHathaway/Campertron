using System.Text.Json;
using System.Text.RegularExpressions;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Apply;
using static ConsoleConfig;

namespace CampertronUnitTests.function.Base
{
    // v0.7.2's PR 7: the guides, the settings reference and the examples on OpenClaw and the webhook, compared with the code: the
    // settings and their limits, the tokens' sources in their order, the JSON object a receiver gets, the quoted errors, the package
    // formats, an import's warnings; and what no test has shown, said and never claimed.
    // The examples as settings folders are DocumentedExamplesTests', who sends V071GuidesTests'. Read-only; nothing is sent.
    public class V072GuidesTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        private static string Guide(string Name) => DocumentationTests.Read("docs", Name);
        private static string Reference() => DocumentationTests.Read("examples", "0.1", "README.md");

        private static string Part(string Document, string Heading, string Level = "## ")
        {
            Match Found = Regex.Match(Document + "\n## ", "\n" + Level + Regex.Escape(Heading) + "\n(.*?)(?=\n##" + (Level.Length > 3 ? "#? )" : " )"), RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, Heading);
            return Found.Groups[1].Value;
        }

        private static IEnumerable<(string Name, string Text)> UserDocuments() =>
            Directory.GetFiles(DocumentationTests.Repo("docs"), "*.md").Concat(Directory.GetFiles(DocumentationTests.Repo("examples"), "*", SearchOption.AllDirectories)).Append(DocumentationTests.Repo("README.md"))
                .Select(F => (Path.GetFileName(F), File.ReadAllText(F).Replace("\r\n", "\n")));

        private static string OpenClaw(OpenClawFailure Failure) => OpenClawPublisher.Describe(Failure, null, 30, null)[0];
        private static string Webhook(WebhookFailure Failure) => WebhookPublisher.Describe(Failure, null, 30, null)[0];

        // ---- the settings ----

        // every setting of the two files is in the reference, and nothing else
        [Test]
        public void TheReference_HasEverySettingOfTheTwoFiles_WithTheirLimits()
        {
            foreach ((string File_, Type Model) in new[] { (ConfigFiles.OpenClawFileName, typeof(OpenClawConfig)), (ConfigFiles.WebhookFileName, typeof(WebhookConfig)) })
            {
                string[] Keys = Model.GetProperties().Select(P => char.ToLowerInvariant(P.Name[0]) + P.Name[1..]).ToArray();
                string Table = Part(Reference(), File_ + " (optional)", "### ");
                Assert.That(Regex.Matches(Table, @"(?m)^\| `(\w+)`").Select(M => M.Groups[1].Value), Is.EquivalentTo(Keys), File_);
                Assert.That(Table, Does.Contain("How long one notification may take: 1 to 120; 30 without it."), File_);
            }
            Assert.That((new OpenClawConfig().TimeoutSeconds, new WebhookConfig().TimeoutSeconds, OpenClawEndpoint.MinTimeoutSeconds, OpenClawEndpoint.MaxTimeoutSeconds, WebhookEndpoint.MinTimeoutSeconds, WebhookEndpoint.MaxTimeoutSeconds),
                Is.EqualTo((30, 30, 1, 120, 1, 120)));
            Assert.That(Reference(), Does.Contain("so below " + OpenClawEndpoint.ShortTimeoutSeconds + " there is a warning.").And.Contain("`" + OpenClawEndpoint.DefaultHooksPath + "` without it.").And.Contain("`Agent` without it."));
            Assert.That(new OpenClawConfig().Mode, Is.EqualTo(OpenClawMode.Agent));
            Assert.That(Guide("troubleshooting.md"), Does.Contain("so don't set less than " + OpenClawEndpoint.ShortTimeoutSeconds + "."));
        }

        // the guide's own snippets are files the program takes
        [Test]
        public void TheGuidesSnippets_AreSettingsTheProgramReads()
        {
            string Notifications_ = Guide("notifications.md");
            string First(string Heading) => Regex.Match(Part(Notifications_, Heading), "```yaml\n(.*?)```", RegexOptions.Singleline).Groups[1].Value;
            OpenClawConfig Gateway = Yaml.LoadSettingsText<OpenClawConfig>(First("OpenClaw"));
            Assert.That((Gateway.Enabled, Gateway.Token, Gateway.TokenFile, OpenClawEndpoint.TryAddress(Gateway, out Uri? _)), Is.EqualTo((true, (string?)null, "/run/secrets/openclaw_token", true)));
            WebhookConfig Receiver = Yaml.LoadSettingsText<WebhookConfig>(First("Webhook"));
            Assert.That((Receiver.Enabled, Receiver.Token, WebhookEndpoint.TryAddress(Receiver.Url, out Uri? _)), Is.EqualTo((true, (string?)null, true)));
        }

        [Test]
        public void TheTokensSources_AreInTheOrderTheCodeTakesThem()
        {
            Assert.That(Enum.GetNames<BearerTokenSource>().Take(3), Is.EqualTo(new[] { "File", "Environment", "Settings" }), "the order of precedence");
            string[] Lines = Part(Guide("notifications.md"), "The hook token", "### ").Split('\n').Where(L => Regex.IsMatch(L, @"^\d\. ")).ToArray();
            Assert.That(Lines, Has.Length.EqualTo(3));
            foreach ((string Line, string Named) in Lines.Zip(new[] { "`tokenFile`", "`" + OpenClawPublisher.EnvironmentVariable + "`", "**`token`**" }))
            {
                Assert.That(Line, Does.Contain(Named));
            }
            Assert.That(Part(Guide("notifications.md"), "Webhook"), Does.Contain("a file named by `tokenFile`, the environment variable `" + WebhookPublisher.EnvironmentVariable + "`, or `token` in `Webhook.yaml`."));
            foreach ((string Row, string Variable) in new[] { ("| OpenClaw hook token |", OpenClawPublisher.EnvironmentVariable), ("| Webhook token |", WebhookPublisher.EnvironmentVariable) })
            {
                Assert.That(Guide("security.md").Split('\n').Single(L => L.StartsWith(Row, StringComparison.Ordinal)), Does.Contain("`tokenFile`").And.Contain("`" + Variable + "`").And.EndWith("| never |"));
            }
        }

        [Test]
        public void NoUserDocument_HoldsATokenToCopy()
        {
            foreach ((string Name, string Text) in UserDocuments())
            {
                Assert.That(Regex.Matches(Text, @"(?m)^\s*token: *[^\s'#""][^\n]*").Select(M => M.Value), Is.Empty, Name);
            }
            Assert.That(Guide("notifications.md"), Does.Contain("token: \"<long-random-hook-token>\"").And.Contain("It is **not** the gateway's token or password."));
        }

        // every list of the settings files names the two, and the screenshots' descriptions count them
        [Test]
        public void TheLists_OfTheSettingsFiles_NameTheTwo()
        {
            foreach (string Name in new[] { "console.md", "desktop.md", "docker.md", "getting-started.md", "notifications.md", "searches.md", "security.md", "transfer.md", "troubleshooting.md", "web-ui.md" })
            {
                Assert.That(Guide(Name), Does.Contain("`OpenClaw.yaml`").And.Contain("`Webhook.yaml`"), Name);
            }
            Assert.That(Enum.GetValues<ConfigFileKind>().Count(K => K != ConfigFileKind.Search), Is.EqualTo(7));
            Assert.That(Guide("desktop.md"), Does.Contain("Pushover.yaml chosen among the seven settings files"));
            Assert.That(Guide("security.md"), Does.Contain("An import that changes where email, ntfy, OpenClaw or the webhook sends names the new server first"));
            // OpenClaw's own settings, as its guide named them when this one was written
            string Hooks = Regex.Match(Guide("notifications.md"), "```json5\n(.*?)```", RegexOptions.Singleline).Groups[1].Value;
            Assert.That(Regex.Matches(Hooks, @"(?m)^ +(\w+):").Select(M => M.Groups[1].Value), Is.EqualTo(new[] { "hooks", "enabled", "token", "path", "allowedAgentIds" }));
            Assert.That(Hooks, Does.Contain("path: \"" + OpenClawEndpoint.DefaultHooksPath + "\""));
        }

        // ---- what is sent ----

        // the guide's JSON is exactly what the program makes of that search
        [Test]
        public void TheWebhooksSample_IsWhatTheProgramSends()
        {
            string Shown = Regex.Match(Part(Guide("notifications.md"), "What a webhook receives", "### "), "```json\n(.*?)```", RegexOptions.Singleline).Groups[1].Value;
            using JsonDocument Sample = JsonDocument.Parse(Shown);
            string Id = Sample.RootElement.GetProperty("id").GetString()!;
            Assert.That(Id, Has.Length.EqualTo(NotificationDelivery.NewDeliveryId().Length).And.Match("^[0-9a-f]+$"), "the form of an id");
            var First = new DateTime(2027, 4, 9);
            ConsoleConfigItem Search = OutputStreams.Search("Zion in spring", OutputStreams.Header("Zion in spring", Campground: "WATCHMAN CAMPGROUND", CampgroundId: "232445"),
                OutputStreams.Month(new DateTime(2027, 4, 1), new[] { OutputStreams.Hit("1234", "A012", First), OutputStreams.Hit("1234", "A012", First.AddDays(1)) }));
            using JsonDocument Made = JsonDocument.Parse(WebhookPublisher.Json(WebhookMessages.Build(Search, Id)!));
            string Plain(JsonDocument Of) => JsonSerializer.Serialize(Of.RootElement);
            Assert.That(Plain(Sample), Is.EqualTo(Plain(Made)));
            using JsonDocument Test_ = JsonDocument.Parse(WebhookPublisher.Json(WebhookMessages.Test(Id)));
            Assert.That((Test_.RootElement.GetProperty("event").GetString(), Test_.RootElement.GetProperty("campsites").GetArrayLength(), Test_.RootElement.GetProperty("search").ValueKind), Is.EqualTo(("test", 0, JsonValueKind.Null)));
            Assert.That(Guide("notifications.md"), Does.Contain("- `event` is `openings`, or `test` for a test notification, whose `campsites` is empty and whose `search` is `null`."));
        }

        [Test]
        public void AgentAndWake_AreDescribedWithTheCodesLimits()
        {
            string Table = Part(Guide("notifications.md"), "Agent or Wake", "### ");
            Assert.That(Regex.Matches(Table, @"(?m)^\| `([A-Z]\w+)`").Select(M => M.Groups[1].Value), Is.EqualTo(Enum.GetNames<OpenClawMode>()));
            Assert.That(Table, Does.Contain("(at most " + OpenClawMessages.MaxAgentLinks + ")").And.Contain("at most " + OpenClawMessages.MaxWakeChars.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " characters")
                .And.Contain("links to at most " + OpenClawMessages.MaxWakeLinks + " campsites"));
        }

        // ---- the quoted errors ----

        [Test]
        public void TheErrorsTheTroubleshootingPageQuotes_AreThePrograms()
        {
            string Trouble = Guide("troubleshooting.md");
            foreach ((string Quoted, string Said) in new[]
            {
                ("OpenClaw refused the hook token", OpenClaw(OpenClawFailure.Unauthorized)), ("OpenClaw takes no more requests from Campertron for now", OpenClaw(OpenClawFailure.RateLimited)),
                ("OpenClaw has no hook at that address", OpenClaw(OpenClawFailure.HooksNotFound)), ("OpenClaw refused the message", OpenClaw(OpenClawFailure.Refused)),
                ("OpenClaw did not answer within ", OpenClaw(OpenClawFailure.Timeout)), ("the receiver has nothing at that address", Webhook(WebhookFailure.NotFound)),
                ("the receiver refused the request", Webhook(WebhookFailure.Unauthorized)), ("the receiver refused the message", Webhook(WebhookFailure.Refused)),
                ("the receiver did not answer within ", Webhook(WebhookFailure.Timeout))
            })
            {
                Assert.That(Trouble, Does.Contain("\"" + Quoted), Quoted);
                Assert.That(Said, Does.Contain(" notification could not be sent: " + Quoted), Quoted);
            }
        }

        // ---- the settings package ----

        [Test]
        public void TheTransferGuide_SaysTheFormatTheFilesAndTheWarnings_AsTheCodeHasThem()
        {
            string Transfer_ = Guide("transfer.md");
            foreach ((TransferEntryKind Kind, string Text) in new[] { (TransferEntryKind.OpenClaw, "enabled: false\n"), (TransferEntryKind.Webhook, "enabled: false\n") })
            {
                int Format = TransferFormat.VersionFor(new[] { (Kind, Text) });
                Assert.That(Transfer_, Does.Contain("- **A package with `OpenClaw.yaml` or `Webhook.yaml`** (package format " + Format + ") needs Campertron " + TransferFormat.Needs(Format) + " or newer at the receiver"), Kind.ToString());
            }
            foreach (string Prefix in new[] { TransferImport.OpenClawTokenFilePrefix, TransferImport.WebhookTokenFilePrefix })
            {
                Assert.That(Transfer_, Does.Contain("`" + Prefix + "<id>`"), Prefix);
            }
            foreach ((TransferProblem Problem, string Name) in new[] { (TransferProblem.SearchNamedOpenClaw, "OpenClaw.yaml"), (TransferProblem.SearchNamedWebhook, "Webhook.yaml") })
            {
                Assert.That(TransferWording.Package(Problem).Message, Does.StartWith("This settings package holds a search file named " + Name));
            }
        }

        // ---- what no test has shown ----

        // a claim no document may make before somebody has done it
        private const string Claim = @"\b(OpenClaw|webhook)\b[^.\n]{0,80}\b(was|were|has been|have been|is) (successfully )?(tested|verified|confirmed|proven) (with|against|on|through) (a real|the real|real)\b";

        [TestCase("OpenClaw was tested with a real gateway.", true)]
        [TestCase("The webhook has been verified against a real receiver.", true)]
        [TestCase("No automated test has used a real OpenClaw gateway.", false)]
        public void TheRule_SeesAClaimNoTestSupports(string Sentence, bool Expected) => Assert.That(Regex.IsMatch(Sentence, Claim, Loose), Is.EqualTo(Expected));

        [Test]
        public void WhatWasNotTested_IsSaidToTheUser_AndNeverClaimed()
        {
            Assert.That(UserDocuments().SelectMany(D => Regex.Matches(D.Text, Claim, Loose).Select(M => D.Name + ": " + M.Value)), Is.Empty);
            Assert.That(Guide("troubleshooting.md"), Does.Contain("No automated test has used a real OpenClaw gateway or a real webhook receiver either."));
            Assert.That(Guide("platforms.md"), Does.Contain("No automated test has sent one to a real OpenClaw gateway or a real webhook receiver either.").And.Contain("The same holds for OpenClaw's and the webhook's forms there."));
            Assert.That(Guide("notifications.md"), Does.Contain("- **Accepted is not told.**").And.Contain("if you must not miss an opening, turn on email, ntfy or Pushover too.").And.Contain("It doesn't say what the receiver does with it"));
            // the Windows job runs both providers' own classes since §IU, so the guide no longer says that only Linux ran them
            string Job = DocumentationTests.Read(".github", "workflows", "ci.yml");
            foreach (string Class in new[] { "Base.OpenClawPublishTests", "Base.WebhookPublishTests", "Interactive.InteractiveOpenClawTests", "Interactive.InteractiveWebhookTests", "RecDotOrg.monitoring.NotificationRetryTests", "RecDotOrg.monitoring.MonitoringBlockTests" })
            {
                Assert.That(Job, Does.Contain("'FullyQualifiedName~CampertronUnitTests.function." + Class + "'"), Class);
            }
        }
    }
}
