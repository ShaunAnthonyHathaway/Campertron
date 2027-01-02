using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Apply;
using CampertronLibrary.function.Transfer.Flow;
using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // v0.7.2's decisions, its plan and the roadmap (D211, D212, record §IN), and the documents of its PR 2 (§IO), PR 3 (§IP), PR 4
    // (§IQ, D213), PR 5 (§IR, D214), PR 6 (§IS) and PR 7 (§IT), read as files of the repository. OpenClaw and the webhook are in the library and the
    // interfaces' settings and, since PR 6, in a settings package and, since PR 7, in the guides (V072GuidesTests), with no release yet: no current document may say otherwise. Since PR 2 a failed
    // send and a block never stop the monitoring, and the documents say so. What the rules say of both providers is held against the
    // code. Read-only; nothing is run, fetched or written. The release ends the pins that say so here.
    public class V072PlanTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Context(string Name) => Read("docs", "ai-context", Name);
        private static string Current() => Context("current-state.md");
        private static string Plan() => Context("v0.7.2-plan.md");
        private static string Record() => PublicationTests.RecordIN();
        private static string Invariant(int N) => N.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);

        // §IN without the blocks it moved out of the core, which keep the former text as it was
        private static string Written() => Record()[..Record().IndexOf("**The text moved out of the core**", StringComparison.Ordinal)];

        private static string Part(string Document, string Heading)
        {
            Match Found = Regex.Match(Document + "\n## ", "\n## " + Regex.Escape(Heading) + "\n(.*?)(?=\n## )", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, "the section \"" + Heading + "\" exists");
            return Found.Groups[1].Value;
        }

        // a decision's complete record, to the next one's heading
        private static string Decision(string Id)
        {
            Match Found = Regex.Match(Read("docs", "ai-context", "history", "decision-log-d181.md"), @"\n### " + Id + @"\n(.*?)(?=\n### D\d+\n|\z)", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, Id);
            return Found.Groups[1].Value;
        }
        private static string D211() => Decision("D211");

        // what no current document may say before the pull requests that make it true
        private const string Not = @"(?<!\b(not|no|nothing|never|until|before|once|neither|nor|none|if|when)\b[^.\n]{0,80})";
        private static readonly (string What, string Pattern)[] NotSo =
        {
            ("the webhook is for users already", Not + @"\b(generic webhook|webhook notifications?)\b[^.\n]{0,20}\b(is|are|was|were|has been|have been) (now )?(supported|available|released|published)\b"),
            ("OpenClaw is for users already", Not + @"\bOpenClaw( notifications?)?\b[^.\n]{0,20}\b(is|are|was|were|has been|have been) (now )?(supported|available|released|published)\b"),
            ("v0.7.2 is made", Not + @"`?v?0\.7\.2`? (is|was|has been) (now )?(implemented|released|published|tagged|complete|completed|done)\b"),
            ("a failed send still ends the monitoring", Not + @"\b(a|one) (failed send|block) (ends|stops) (the|a|its) (monitoring|run)\b(?!')"),
            ("a real gateway was tried", Not + @"\b(real|live) (OpenClaw )?(gateway|receiver|webhook) (was|were|has been) (called|tested|tried|used|verified)\b"),
        };

        private static List<string> Found(string Text) => NotSo.Where(C => Regex.IsMatch(Text, C.Pattern, Loose)).Select(C => C.What).ToList();

        [TestCase("OpenClaw notifications are now supported.", "OpenClaw is for users already")]
        [TestCase("The generic webhook is now supported.", "the webhook is for users already")]
        [TestCase("`v0.7.2` is published.", "v0.7.2 is made")]
        [TestCase("In every host a failed send stops the monitoring.", "a failed send still ends the monitoring")]
        [TestCase("A real gateway was tested.", "a real gateway was tried")]
        public void TheRule_SeesWhatIsNotSo(string Sentence, string Expected) => Assert.That(Found(Sentence), Is.EqualTo(new[] { Expected }));

        [TestCase("The generic webhook is implemented in the library and the interfaces.")]
        [TestCase("OpenClaw is implemented in the library.")]
        [TestCase("No failed send stops the monitoring.")]
        public void TheRule_LeavesWhatIsSo(string Sentence) => Assert.That(Found(Sentence), Is.Empty);

        [Test]
        public void NoCurrentDocument_SaysThatAPlannedProviderWorks_OrThatV072IsMade()
        {
            foreach (string Name in new[] { "current-state.md", "README.md", "task-routing.md", "roadmap-plans.md", "decisions.md", "business-rules.md", "business-rules-settings.md", "business-rules-gui.md", "engineering-rules.md", "architecture.md", "feature-inventory.md", "v0.7.2-plan.md", "build-and-test.md" })
            {
                Assert.That(Found(Context(Name)), Is.Empty, Name);
            }
            Assert.That(Found(Written()), Is.Empty, "§IN");
            // the README and the site describe the published version, so they stay as they are until the release (V072GuidesTests: the
            // guides, which PR 7 wrote)
            Assert.That(Read("README.md") + Read("site", "index.html"), Does.Not.Contain("OpenClaw").IgnoreCase.And.Not.Contain("Webhook.yaml").IgnoreCase);
        }

        [Test]
        public void D211_IsInTheMaintainersWords_Indexed_AndD202StaysAsItWasWritten()
        {
            foreach (string Words in new[] { "\"new feature we need to put under 0.7.2, we need to add a new notifications that can go to openclaw\"", "\"Both, user picks\"", "\"Main session only\"", "\"When accepted\"", "\"Plan PR first\"",
                "\"continue with openclaw, add generic webhook as well so we're adding 2 new providers in this release\"" })
            {
                Assert.That(D211(), Does.Contain(Words), Words);
                Assert.That(Written(), Does.Contain(Words), "§IN: " + Words);
            }
            Assert.That(D211(), Does.Contain("are the plan's proposals, not the maintainer's words.").And.Contain("the merge of PR 1 before the maintainer's review; PR 2 or any later pull request; any product code;"));
            string Index = Context("decisions.md");
            Assert.That(Index, Does.Contain("\n| D211 | `v0.7.2`, notifications to OpenClaw and to a generic webhook").And.Contain("[D211](history/decision-log-d181.md#d211) |").And.Contain("D211 (providers) |"));
            Assert.That(Read("docs", "ai-context", "history", "decision-log-d181.md"), Does.Contain("\n### D202\n").And.Contain("\n### D210\n"));
        }

        [Test]
        public void D212_IsInTheMaintainersWords_Indexed_AndTheProductRuleSaysIt()
        {
            foreach (string Words in new[] { "\"It 100% must not stop monitoring if it fails.\"", "\"all providers, a failed send should never stop monitoring\"", "\"keep refusing to start if a provider's settings are unusable\"", "\"1. yes 2. yes 3. yes 4. yes.\"",
                "\"yes, update the PR and have fable review it again\"",
                "\"1. no 2. a. no it should wait for 15 minutes b. it should have never been able to start as we established c.yes it should stop\"" })
            {
                Assert.That(Decision("D212"), Does.Contain(Words), Words);
                Assert.That(Written(), Does.Contain(Words), "§IN: " + Words);
            }
            string Index = Context("decisions.md");
            Assert.That(Index, Does.Contain("\n| D212 | A failed send never stops the monitoring, for every provider").And.Contain("[D212](history/decision-log-d181.md#d212) |").And.Contain("D195 (M2's exception); D212 | `CLAUDE.md` §Product rules;"));
            // the product rule describes the code, which PR 2 changed with it (§IO)
            string Rule = Read("CLAUDE.md").Split('\n').Single(L => L.StartsWith("- The send-failure behavior is the maintainer's approved behavior", StringComparison.Ordinal));
            Assert.That(Rule, Does.Contain("(D212, which replaced D76's stop)").And.Contain("never stops the monitoring, whichever provider fails; the provider is tried again after 1, 2 and 5 minutes, then every 15;")
                .And.Contain("a failed delivery's openings are not recorded in `Camp.History`.").And.Contain("A provider whose settings can't be used still refuses the start."));
            Assert.That(PublicationTests.MovedIO("Roadmap position: `v0.7.2`, authorized now, not authorized and what is next"), Does.Contain("until it is merged the code and `CLAUDE.md` §Product rules keep D76's rule."), "from §IN until §IO");
            Assert.That(Part(Current(), "Roadmap position"), Does.Contain("a failed send never stops the monitoring, and a provider whose settings can't be used still refuses the start."));
        }

        [Test]
        public void D213_IsInTheMaintainersWords_Indexed_AndMovesOnlyTheOrder()
        {
            foreach (string Text in new[] { Decision("D213"), PublicationTests.RecordIQ(), Context("decisions.md") })
            {
                Assert.That(Text, Does.Contain("\"I'm not doing that, build settings first\""));
            }
            Assert.That(Decision("D213"), Does.Contain("\"I said that backwards\"").And.Contain("\"no leave them as is\""));
            Assert.That(Decision("D213"), Does.Contain("**Proposed with it, not decided:** the webhook's pull request, now PR 5, brings its own settings too").And.Contain("It starts only with its own approval."));
            Assert.That(Context("decisions.md"), Does.Contain("\n| D213 | OpenClaw's settings before the webhook").And.Contain("[D213](history/decision-log-d181.md#d213) |").And.Contain("D213 (the order), D214"));
            string Section = Part(Plan(), "The pull requests, in order");
            Assert.That(Section, Does.Contain("\n| PR 4 | OpenClaw's settings and its test in the interactive console, the desktop GUI and the web UI (D213) |").And.Contain("\n| PR 5 | `Webhook.yaml`,").And.Contain("(one pull request, D214, so that it too is tested by its screens)"));
        }

        [Test]
        public void D214_IsInTheMaintainersWords_Indexed_AndSaysWhatTheCodeDoes()
        {
            foreach (string Words in new[] { "\"passed testing, merge both and start the webhook\"", "\"Each campsite too\"", "\"Visible in its box\"" })
            {
                Assert.That(Decision("D214"), Does.Contain(Words), Words);
                Assert.That(PublicationTests.RecordIR(), Does.Contain(Words), "§IR: " + Words);
            }
            Assert.That(PublicationTests.MovedIS("Roadmap position: `v0.7.2`, authorized now, not authorized and what is next"), Does.Contain("\"passed testing, merge both and start the webhook\""));
            Assert.That(Decision("D214"), Does.Contain("**Proposed with it, not decided:** the names of the JSON fields").And.Contain("PR 5's merge before the maintainer's review; PR 6 and every later one;"));
            Assert.That(Context("decisions.md"), Does.Contain("\n| D214 | The webhook: every open campsite in its message,").And.Contain("[D214](history/decision-log-d181.md#d214) |").And.Contain("D214 (the webhook's campsites and its address) |"));
        }

        [Test]
        public void ThePlan_SaysWhatAFailedSendDoes_ForEveryProvider_AndLosesNoOpeningSilently()
        {
            string Failed = Part(Plan(), "What a failed send does (PR 2)");
            Assert.That(Failed, Does.Contain("Since PR 2 (§IO; `NotificationDelivery`), for every provider:").And.Contain("- **The monitoring goes on** [D].").And.Contain("a marker only once some provider delivered the search.")
                .And.Contain("runs only when no search that has an opening without a marker was left undelivered").And.Contain("for 1, 2 and 5 minutes, then for 15 each time").And.Contain("- **A retry sends only searches with an undelivered opening** [P]")
                .And.Contain("- **A refused message is not a provider that fails** [P].").And.Contain("hourly while it lasts, and one line when it works again").And.Contain("keeps running and looks healthy"));
            Assert.That(Part(Plan(), "Scope"), Does.Not.Contain("of what a failed send does,"), "no longer outside the scope");
            Assert.That(Part(Plan(), "Who sends: `outputTo: Notifications`"), Does.Contain("a provider that is on and can't be used stops the start, never skipped."));
            Assert.That(Part(Plan(), "The two modes"), Does.Contain("- **A wake event carries no name from recreation.gov** [D]").And.Contain("the header `Idempotency-Key`. It belongs to one delivery [P]"));
        }

        [Test]
        public void ThePlan_WaitsAfterABlock_AndEndsOnlyForAHistoryItCantWrite()
        {
            string Block = Part(Plan(), "A block by recreation.gov (PR 2)");
            Assert.That(Block, Does.Contain("- **The monitoring waits 15 minutes and then checks again** [D], in every host, and the same after each further block.").And.Contain("the console doesn't exit.")
                .And.Contain("nothing of it is sent or marked").And.Contain("A Stop ends the monitoring at once."));
            string Failed = Part(Plan(), "What a failed send does (PR 2)");
            Assert.That(Failed, Does.Contain("- **What still ends it** [D]: a `Camp.History` that can't be written,").And.Contain("- **A search file never ends it** [D]: one that can't be used refuses the start.")
                .And.Contain("- **A message refused for ever is never given up** [D]"));
        }

        [Test]
        public void ThePlan_HoldsTheDecisions_AndMarksItsOwnRulesAsProposals()
        {
            string Decisions = Part(Plan(), "The approved decisions (D211 to D214)");
            List<string> Items = Regex.Matches(Decisions, @"(?m)^\d+\. [^\n]*").Select(M => M.Value).ToList();
            Assert.That(Items, Has.Count.EqualTo(19).And.All.Contain(" [D]"));
            Assert.That(Decisions, Does.Contain("two new providers in `v0.7.2`, OpenClaw and a generic webhook.").And.Contain("The agent run is the default.").And.Contain("Campertron has no setting for a chat channel or a recipient.")
                .And.Contain("a notification counts as delivered once OpenClaw accepts it.").And.Contain("any 2xx counts as delivered for it."));
            Assert.That(Part(Plan(), "The generic webhook and `Webhook.yaml`"), Does.StartWith("\nMade by PR 5 (business-rules-settings §58). The fixed body, any 2xx and the token in the file are [D] (decision 12), the status alone too (13), each campsite (18) and the address as a secret its user can read (19); everything else here is [P].\n"));
            Assert.That(Part(Plan(), "Where it stands"), Does.Contain("the generic webhook in the library, the unattended monitoring and the three interfaces.").And.Not.Contain("not implemented"));
            Assert.That(Regex.Matches(Part(Plan(), "Points to confirm"), @"(?m)^(\d)\. ").Select(M => M.Groups[1].Value), Is.EqualTo(Enumerable.Range(1, 9).Select(I => I.ToString())));
        }

        [Test]
        public void ThePlan_KeepsTheScope_AndTheSecretsRules()
        {
            Assert.That(Part(Plan(), "Scope"), Does.Contain("- a change of `Camp.History`'s format or of the rule that one delivery settles an opening;"));
            Assert.That(Part(Plan(), "Who sends: `outputTo: Notifications`"), Does.Contain("`outputTo: Email` and `Ntfy` never use them.").And.Contain("email, ntfy, Pushover, OpenClaw, webhook.").And.Contain("no branch in the monitoring (ER-34, ER-55)"));
            Assert.That(Part(Plan(), "What counts as delivered"), Does.Contain("by its status alone").And.Contain("Never the receiver's own text, the address or a token."));
            Assert.That(Part(Plan(), "The secrets"), Does.Contain("`tokenFile`, then `CAMPERTRON_OPENCLAW_TOKEN` or `CAMPERTRON_WEBHOOK_TOKEN`, then `token`.").And.Contain("sent only in the `Authorization` header").And.Contain("never kept in a `.bak`"));
            Assert.That(Part(Plan(), "The generic webhook and `Webhook.yaml`"), Does.Contain("- **The address is a secret.**").And.Contain("no redirect, no cookie, one attempt"));
            Assert.That(Part(Plan(), "Export, Import and Beam (PR 6)"), Does.Contain("formats 1 and 2 stay byte for byte what they are."));
        }

        [Test]
        public void ThePullRequests_AreSeven_InOrder_EachWithItsOwnApproval()
        {
            string Section = Part(Plan(), "The pull requests, in order");
            Assert.That(Regex.Matches(Section, @"(?m)^\| (PR \d) \|").Select(M => M.Groups[1].Value), Is.EqualTo(Enumerable.Range(1, 7).Select(I => "PR " + I)));
            Assert.That(Section, Does.Contain("| PR 2 | What a failed send does, for email, ntfy and Pushover:").And.Contain("None is combined with another without an explicit approval. Each ends in a stop for the maintainer's review.").And.Contain("No candidate is made before PR 7;"));
        }

        [Test]
        public void TheCurrentState_AuthorizesTheNotesAlone_AndNoMergeBeforeTheReview()
        {
            string Position = Part(Current(), "Roadmap position");
            Assert.That(Position, Does.Contain("- **`v0.7.2`, notifications to OpenClaw and to a generic webhook, is in work** (D211 to D214, 2027-01-01; `v0.7.2-plan.md`)").And.Contain("is the generic webhook with its settings and its test in the three interfaces (D214), merged.")
                .And.Contain("is format 3 of the settings package, by which Export, Import and Beam carry both providers' settings, merged.").And.Contain("is the guides, the examples and the integration check, the last of the seven, merged. Then its readiness (PR #297, §IU)").And.Contain("then stop for the maintainer's review, before its merge.").And.Contain("Not authorized and not begun: that merge before the review, the pre-tag dry run (G7), the tag and every later step of `v0.7.2`, a site change,"));
            Assert.That(Regex.Matches(Position, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap grants no gated step");
            Assert.That(PublicationTests.MovedIV("Roadmap position: `v0.7.2`, authorized now, not authorized and what is next"), Does.Contain("`v0.7.2`'s readiness review, its corrections inside the scope,").And.Contain("Not authorized and not begun: that merge before the review, every later step of `v0.7.2`,"), "from §IU until §IV");
            Assert.That(PublicationTests.MovedIU("Roadmap position: `v0.7.2`, authorized now, not authorized and what is next"), Does.Contain("PR #295's merge, done, and `v0.7.2`'s PR 7,").And.Contain("Not authorized and not begun: that merge before the review,"), "from §IT until §IU");
            Assert.That(PublicationTests.MovedIT("Roadmap position: `v0.7.2`, authorized now, not authorized and what is next"), Does.StartWith("  PR 3 (PR #292, §IP) is OpenClaw in the library").And.Contain("Not authorized and not begun: PR 7's merge before its review, every later step of `v0.7.2`,"), "from §IS until §IT");
            Assert.That(PublicationTests.MovedIS("Roadmap position: `v0.7.2`, authorized now, not authorized and what is next"), Does.Contain("No settings package carries either provider before PR 6.").And.Contain("that merge before the review, `v0.7.2`'s PR 6 and every later one,"), "from §IR until §IS");
            Assert.That(PublicationTests.MovedIR("Roadmap position: `v0.7.2`, authorized now, not authorized and what is next"), Does.Contain("The webhook is not implemented; PR 5 is the webhook with its settings,").And.Contain("either merge before the review, `v0.7.2`'s PR 5 and every later one,"), "from §IQ until §IR");
            string Until = PublicationTests.MovedIO("Roadmap position: `v0.7.2`, authorized now, not authorized and what is next");
            Assert.That(Until, Does.StartWith("- **`v0.7.2`, notifications to OpenClaw and to a generic webhook, is next** (D211, 2027-01-01, §IN; `v0.7.2-plan.md`)").And.Contain("Not authorized and not begun: that merge before the review, `v0.7.2`'s PR 2 and every later one,"), "from §IN until §IO");
            string Former = PublicationTests.MovedIP("Roadmap position: `v0.7.2`, authorized now, not authorized and what is next");
            Assert.That(Former, Does.StartWith("- **`v0.7.2`, notifications to OpenClaw and to a generic webhook, is in work** (D211, D212, 2027-01-01; `v0.7.2-plan.md`)").And.Contain("Neither new provider is implemented;").And.Contain("`v0.7.2`'s PR 3 and every later one,"), "from §IO until §IP");
            Assert.That(PublicationTests.MovedIQ("Roadmap position: `v0.7.2`, authorized now, not authorized and what is next"), Does.Contain("The webhook is not implemented; PR 4 is the webhook in the library.").And.Contain("that merge before the review, `v0.7.2`'s PR 4 and every later one,"), "from §IP until §IQ");
            foreach ((string Text, string Since, string Counted) in new[]
            {
                (PublicationTests.MovedIP("Repository: the validation baseline"), "§IO", "`v0.7.2`'s PR 2 (§IO, with PR #290's completion; the branch `v0.7.2/pr-2-failed-send`) counted the same way: "),
                (Current(), "§IV", "`v0.7.2`'s candidate and notes (§IV, with PR #297's completion; the branch `v0.7.2/acceptance-and-notes`) counted the same way: "),
                (PublicationTests.MovedIV("Repository: the validation baseline"), "§IU", "`v0.7.2`'s readiness (§IU, with PR #296's completion; the branch `v0.7.2/readiness`) counted the same way: "),
                (PublicationTests.MovedIU("Repository: the validation baseline"), "§IT", "`v0.7.2`'s PR 7 (§IT, with PR #295's completion; the branch `v0.7.2/guides`) counted the same way: "),
                (PublicationTests.MovedIT("Repository: the validation baseline"), "§IS", "`v0.7.2`'s PR 6 (§IS, with PR #294's completion; the branch `v0.7.2/transfer`) counted the same way: "),
                (PublicationTests.MovedIS("Repository: the validation baseline"), "§IR", "`v0.7.2`'s PR 5 (§IR, with PR #292's and PR #293's completion; the branch `v0.7.2/webhook`) counted the same way: "),
                (PublicationTests.MovedIR("Repository: the validation baseline"), "§IQ", "`v0.7.2`'s PR 4 (§IQ, with PR #292's checks; the branch `v0.7.2/openclaw-settings`) counted the same way: "),
                (PublicationTests.MovedIQ("Repository: the validation baseline"), "§IP", "`v0.7.2`'s PR 3 (§IP, with PR #291's completion; the branch `v0.7.2/pr-3-openclaw`) counted the same way: ")
            })
            {
                Match Baseline = Regex.Match(Text, @"- The \.NET validation baseline since " + Since + @": ([\d,]+) tests \(([\d,]+) unit, ([\d,]+) GUI, ([\d,]+) web;");
                Assert.That(Baseline.Success, Is.True, Since);
                Assert.That(Context("test-coverage.md"), Does.Contain(Counted + Baseline.Groups[2].Value + ", " + Baseline.Groups[3].Value + " and " + Baseline.Groups[4].Value + " cases"), Since);
            }
        }

        [Test]
        public void TheRules_SayWhatAFailedSendAndABlockDo_AndTheGuidesSayFirstThatNothingStops()
        {
            string Settings = Context("business-rules-settings.md");
            Assert.That(Settings, Does.Contain("- [V] **A send that fails** (D212,").And.Contain("it is left out for 1, 2 and 5 minutes, then for 15 each time").And.Contain("An unusable provider still refuses the start, an automatic one too. A container whose provider fails keeps running and looks healthy.")
                .And.Contain("- [V] **A block by recreation.gov** (D212;").And.Contain("the next one starts 15 minutes later (`MonitoringService.BlockWait`)."));
            string Rules = Context("engineering-rules.md");
            Assert.That(Rules, Does.Contain("**Since D212 (`v0.7.2`'s PR 2) a failed send never ends the monitoring.**").And.Contain("a block never ends the monitoring, in any host"));
            string Guide = Read("docs", "notifications.md");
            Assert.That(Guide, Does.Contain("- **If a notification can't be sent, the Monitoring goes on.** So nothing stops to get your attention: a container whose email server or provider fails keeps running and looks healthy.")
                .And.Contain("after 1, 2 and 5 minutes, then every 15 minutes").And.Contain("waits 15 minutes and checks again").And.Not.Contain("the Monitoring stops**"));
            foreach (string Name in new[] { "troubleshooting.md", "docker.md", "web-ui.md", "console.md" })
            {
                Assert.That(Read("docs", Name), Does.Not.Match(@"notification can't be sent, the Monitoring stops|The Monitoring stops after that check"), Name);
            }
            // the README and the site describe the published version until the next one is
            Assert.That(Read("README.md") + Read("site", "index.html"), Does.Not.Contain("looks healthy"));
        }

        // §56 and ER-56 against the code
        [Test]
        public void TheRules_SayWhatOpenClawsCodeDoes()
        {
            string Settings = Context("business-rules-settings.md"), Rules = Settings[Settings.IndexOf("\n## 56. OpenClaw ", StringComparison.Ordinal)..Settings.IndexOf("\n## 57. ", StringComparison.Ordinal)];
            foreach (string Key in new[] { "enabled", "server", "hooksPath", "mode", "agentId", BearerTokens.FileKey, BearerTokens.Key, "timeoutSeconds" })
            {
                Assert.That(Rules, Does.Contain("\n| `" + Key + "` |"), Key);
            }
            Assert.That(YamlDocument.ModelKeys(typeof(OpenClawConfig)).Keys, Is.EquivalentTo(Regex.Matches(Rules, @"(?m)^\| `(\w+)` \|").Select(M => M.Groups[1].Value)), "every key and no other");
            OpenClawConfig Defaults = new();
            Assert.That(Rules, Does.Contain("| `hooksPath` | OpenClaw's `hooks.path` | `" + Defaults.EffectiveHooksPath + "` |").And.Contain("| `" + Defaults.Mode + "` |")
                .And.Contain($"{OpenClawEndpoint.MinTimeoutSeconds} to {OpenClawEndpoint.MaxTimeoutSeconds}, with a warning below {OpenClawEndpoint.ShortTimeoutSeconds} | {Defaults.TimeoutSeconds} |"));
            Assert.That(Rules, Does.Contain("`" + OpenClawPublisher.EnvironmentVariable + "`").And.Contain("`" + OpenClawPublisher.IdempotencyHeader + "`").And.Contain("\"" + OpenClawMessages.Request + "\"").And.Contain("\"" + OpenClawMessages.TestRequest + "\"")
                .And.Contain("at most " + Invariant(OpenClawMessages.MaxAgentBytes) + " bytes").And.Contain("at most " + Invariant(OpenClawMessages.MaxWakeChars) + " characters").And.Contain("at most " + OpenClawMessages.MaxNameChars + " characters"));
            foreach (string Failure in Enum.GetNames<OpenClawFailure>())
            {
                Assert.That(Rules, Does.Contain("`" + Failure + "`"), Failure);
            }
            Assert.That(Rules, Does.Contain(TransferFlowWording.SearchNotOffered(ConfigFiles.OpenClawFileName)).And.Contain(TransferWording.Package(TransferProblem.SearchNamedOpenClaw).Message).And.Contain(ConfigFiles.NameTakenMessage(ConfigFiles.OpenClawFileName)));
            string Er = Context("engineering-rules.md"), Er56 = Er[Er.IndexOf("\n### ER-56 ", StringComparison.Ordinal)..];
            Assert.That(Er56, Does.Contain("Never turn link-local refusal into").And.Contain("`BearerTokens`").And.Contain("No test contacts an OpenClaw gateway"));
            Assert.That(Read("CLAUDE.md"), Does.Contain("\n- ER-56 OpenClaw "));
            Assert.That(Part(Plan(), "Points to confirm"), Does.Contain("Made by PR 3 to the plan's defaults; its review can still change them:"));
        }

        // §57 against the form's own words
        [Test]
        public void TheRules_SayWhatOpenClawsFormShows()
        {
            string Settings = Context("business-rules-settings.md"), Rules = Settings[Settings.IndexOf("\n## 57. OpenClaw's settings in the interfaces ", StringComparison.Ordinal)..Settings.IndexOf("\n## 58. ", StringComparison.Ordinal)];
            OpenClawSettingsViewModel Form = new SettingsViewModel(Path.Combine(Path.GetTempPath(), "Campertron-none-" + Guid.NewGuid().ToString("N"))).OpenClaw;
            List<(string Label, string Key)> Rows = Regex.Matches(Rules, @"(?m)^\| ""([^""]+)"" \| `(\w+)` \|").Select(M => (M.Groups[1].Value, M.Groups[2].Value)).ToList();
            Assert.That(Rows, Is.EqualTo(Form.FieldList.Select(F => (F.Label.Replace("_", string.Empty), F.Key))), "each field of the form, in its order");
            foreach (SettingChoice Option in Form.Mode.Choices)
            {
                Assert.That(Rules, Does.Contain("\"" + Option.Label + "\""), Option.Label);
            }
        }

        // §58 and ER-57 against the code and the form's own words
        [Test]
        public void TheRules_SayWhatTheWebhooksCodeAndFormDo()
        {
            string Settings = Context("business-rules-settings.md"), Rules = Settings[Settings.IndexOf("\n## 58. The generic webhook ", StringComparison.Ordinal)..Settings.IndexOf("\n## 59. ", StringComparison.Ordinal)];
            WebhookSettingsViewModel Form = new SettingsViewModel(Path.Combine(Path.GetTempPath(), "Campertron-none-" + Guid.NewGuid().ToString("N"))).Webhook;
            List<(string Label, string Key)> Rows = Regex.Matches(Rules, @"(?m)^\| ""([^""]+)"" \| `(\w+)` \|").Select(M => (M.Groups[1].Value, M.Groups[2].Value)).ToList();
            Assert.That(Rows, Is.EqualTo(Form.FieldList.Select(F => (F.Label.Replace("_", string.Empty), F.Key))), "each field of the form, in its order");
            Assert.That(YamlDocument.ModelKeys(typeof(WebhookConfig)).Keys, Is.EquivalentTo(Rows.Select(R => R.Key)), "every key and no other");
            Assert.That(Rules, Does.Contain($"how long one send may take, {WebhookEndpoint.MinTimeoutSeconds} to {WebhookEndpoint.MaxTimeoutSeconds} | {new WebhookConfig().TimeoutSeconds} |"));

            // the JSON object's fields, in the order they are sent
            var Campsite = new WebhookCampsite("A1", new[] { new DateTime(2027, 7, 4) }, null);
            using System.Text.Json.JsonDocument Sent = System.Text.Json.JsonDocument.Parse(WebhookPublisher.Json(new WebhookMessage(WebhookMessages.OpeningsEvent, "t", "b", null, "s", 1, new[] { Campsite }, "id")));
            string Table = Rules[Rules.IndexOf("\n| Field | What |\n", StringComparison.Ordinal)..Rules.IndexOf("\n  The list (the maintainer's decision, D214)", StringComparison.Ordinal)];
            Assert.That(Regex.Matches(Table, @"(?m)^\| (`\w+`(?:, `\w+`)*) \|").SelectMany(M => Regex.Matches(M.Groups[1].Value, @"\w+").Select(W => W.Value)), Is.EqualTo(Sent.RootElement.EnumerateObject().Select(P => P.Name)));
            Assert.That(Sent.RootElement.GetProperty("campsites")[0].EnumerateObject().Select(P => P.Name), Is.EqualTo(new[] { "name", "dates", "link" }));
            Assert.That(Table, Does.Contain("`name`, `dates` (each open night, `yyyy-MM-dd`) and `link`").And.Contain("`" + WebhookPublisher.Source + "`").And.Contain("`" + WebhookMessages.OpeningsEvent + "`, or `" + WebhookMessages.TestEvent + "`")
                .And.Contain("at most " + WebhookMessages.MaxTitleChars + " characters and " + Invariant(WebhookMessages.MaxBodyBytes) + " bytes"));
            Assert.That(Rules, Does.Contain("has at most " + WebhookMessages.MaxNameChars + " characters").And.Contain("`" + WebhookPublisher.EnvironmentVariable + "`"));
            foreach (string Failure in Enum.GetNames<WebhookFailure>())
            {
                Assert.That(Rules, Does.Contain("`" + Failure + "`"), Failure);
            }
            Assert.That(Rules, Does.Contain(TransferFlowWording.SearchNotOffered(ConfigFiles.WebhookFileName)).And.Contain(TransferWording.Package(TransferProblem.SearchNamedWebhook).Message).And.Contain(ConfigFiles.NameTakenMessage(ConfigFiles.WebhookFileName)));
            foreach (string Code in Enum.GetNames<ConfigCode>().Where(N => N.StartsWith("Webhook", StringComparison.Ordinal)))
            {
                Assert.That(Settings, Does.Match(@"(?m)^\| [^|\n]*`" + Code + "`"), "§15's table: " + Code);
            }
            string Er = Context("engineering-rules.md"), Er57 = Er[Er.IndexOf("\n### ER-57 ", StringComparison.Ordinal)..];
            Assert.That(Er57, Does.Contain("it is a contract").And.Contain("Never read the answer's body").And.Contain("Never send without it then.").And.Contain("No test contacts a real receiver"));
            Assert.That(Read("CLAUDE.md"), Does.Contain("\n- ER-57 The webhook ").And.Contain("`OpenClaw.yaml`, `Webhook.yaml`, password and token files,"));
        }

        // §59, ER-46 and ER-47 against the transfer's own kinds, names and sentences
        [Test]
        public void TheRules_SayWhatASettingsPackageCarriesOfBothProviders()
        {
            string Settings = Context("business-rules-settings.md"), Rules = Settings[Settings.IndexOf("\n## 59. OpenClaw's and the webhook's settings in a settings package", StringComparison.Ordinal)..];
            TransferEntryKind[] Kinds = Enum.GetValues<TransferEntryKind>().Where(K => TransferFormat.VersionOf(K) == TransferFormat.WebhooksVersion).ToArray();
            Assert.That(Regex.Matches(Rules, @"(?m)^  \| `([a-z-]+)`(?: \(`\w+`\))? \|").Select(M => M.Groups[1].Value), Is.EqualTo(Kinds.Select(TransferFormat.KindText)), "format 3's kinds, each once");
            TransferSecretKind[] Secrets = { TransferSecretKind.OpenClawToken, TransferSecretKind.WebhookUrl, TransferSecretKind.WebhookToken };
            foreach (TransferSecretKind Secret in Secrets)
            {
                Assert.That(Rules, Does.Contain("(`" + TransferFormat.FixedName(TransferFormat.EntryKindOf(Secret)) + "`)"), Secret.ToString());
            }
            foreach (string Sentence in new[]
            {
                TransferFlowWording.NeedsNewer(TransferFormat.WebhooksVersion, new[] { "OpenClaw's settings", "the webhook's settings" }),
                TransferWording.ExportFile(TransferProblem.ExportFileHoldsSecret, ConfigFiles.WebhookFileName).Message,
                TransferImportWording.Destination("OpenClaw", TransferImportWording.ServerOf(new Uri("https://gateway.example:18789/hooks/agent")), Loopback: false),
                TransferImportWording.Destination("x", "y", Loopback: true)["X then sends to y.".Length..],
                TransferImportWording.OwnSecretsSent(TransferSecretKind.OpenClawToken),
                TransferImportWording.WebhookIncomplete,
                TransferImportWording.MailDestination(new Uri("smtp://mail.example.com"), 587), TransferImportWording.MailDestination(null, 587),
                TransferImportWording.Destination("ntfy", "https://ntfy.example.com", Loopback: false), TransferImportWording.OwnSecretsSent(TransferSecretKind.SmtpPassword),
                TransferImportWording.OwnSecretsSent(TransferSecretKind.NtfyTopic, TransferSecretKind.NtfyToken), TransferImportWording.OwnVariableSent(TransferSecretKind.NtfyToken)
            })
            {
                Assert.That(Rules, Does.Contain("\"" + Sentence + "\""), Sentence);
            }
            Assert.That(Rules, Does.Contain("needs Campertron " + TransferFormat.Needs(TransferFormat.WebhooksVersion) + " or later.").And.Contain("the searches, `Webhook.yaml`, `OpenClaw.yaml`, `Pushover.yaml`, `Ntfy.yaml`, `Email.yaml`, `General.yaml`"));
            string Er = Context("engineering-rules.md");
            Assert.That(Er, Does.Contain("  **Format 3** (`v0.7.2`'s PR 6, D211; business-rules-settings §59) is format 2 with OpenClaw's and the webhook's settings").And.Contain("Never drop that, and never take a token along without it."));
            Assert.That(Context("v0.4.0-settings-transfer.md"), Does.Contain("\n## Format 3 (`v0.7.2`'s PR 6, D211)\n"));
            string Index = Read("CLAUDE.md");
            Assert.That(Index, Does.Contain("format 3 only for OpenClaw's and the webhook's (§59), else format 1 byte for byte"));
            Assert.That(Regex.Matches(Index, @"A settings package carries it in format 3 only \(§59\)").Count, Is.EqualTo(2), "ER-56 and ER-57");
        }

        [Test]
        public void RecordIS_CompletesPr294_SaysThatItsPostMergeCiFailed_AndHoldsNoPlaceholderOrPrivateValue()
        {
            string Whole = PublicationTests.RecordIS();
            string Text = Whole[..Whole.IndexOf("**The text moved out of the core**", StringComparison.Ordinal)];
            foreach (string Fact in new[] { "the maintainer's \"approved\" of 2027-01-02 UTC", "on 2027-01-02 at 11:42:54 UTC as `09cb4d5ae6b5410a5d88e184b98c76725bb7ee25`", "CI #679 (53258012745)", "#283 (53258012727;", "**Post-merge CI #680 (53292508763, attempt 1) failed**", "It was not rerun.",
                "CI #681 (53295633531)", "#284 (53295633462)", "answered \"approved, yes add it\" (2027-01-02)",
                "so no record says what the maintainer tried of it,", "`2358c431b408b517094b07ed623701d86a1669a493285280f9efe1a85130c501`", "No real gateway or receiver was called, and no real token was used." })
            {
                Assert.That(Text, Does.Contain(Fact), Fact);
            }
            Assert.That(Whole, Does.Not.Match(@"TODO|TBD|XXX|@[A-Z]+@|\(to fill\)|pending|to come|/home/|[\w.]+@[\w-]+\.[a-z]{2,}|\b\d{1,3}(\.\d{1,3}){3}\b"));
            Assert.That(Found(Regex.Replace(Text, @"(?m)^\| YU\d\d \|.*$", string.Empty)), Is.Empty, "§IS, but for the defects its controls name");
            Assert.That(Regex.Matches(Text, @"(?m)^\| YU\d\d \|").Count, Is.EqualTo(38));
            Assert.That(Context("history/README.md"), Does.Contain("the negative controls YU01 to YU38 | `validation/in_v0.7.2.md` |"));
            string Debt = Context("history/technical-debt.md"), Td101 = Debt[Debt.IndexOf("\n### TD-101\n", StringComparison.Ordinal)..];
            Assert.That(Td101, Does.Contain("CI #680 (53292508763,").And.Contain("**Disposition:** resolved (§IS, 2027-01-02;").And.Contain("CI #680 was not rerun."));
            Assert.That(Context("technical-debt.md"), Does.Contain("\n| TD-101 | A desktop GUI test's helper").And.Contain("a new item takes TD-103 ("));
        }

        // the README's and the site's texts wait in the plan: each former text is the README's own, and the new one is not there yet
        [Test]
        public void TheReadmesTexts_WaitInThePlan_ForThePublication()
        {
            string Part_ = Part(Plan(), "The README's and the site's texts for the publication"), Readme = Read("README.md");
            string[][] Rows = Part_.Split('\n').Where(L => L.StartsWith("| ", StringComparison.Ordinal)).Skip(1).Select(L => L.Trim('|', ' ').Split(" | ")).ToArray();
            Assert.That(Rows, Has.Length.EqualTo(9).And.All.Length.EqualTo(2));
            string After = Readme;
            foreach (string[] Row in Rows)
            {
                Assert.That(Regex.Matches(Readme, Regex.Escape(Row[0])).Count, Is.EqualTo(1), Row[0]);
                Assert.That(Readme, Does.Not.Contain(Row[1]), Row[1]);
                After = After.Replace(Row[0], Row[1]);
            }
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(After), Is.EqualTo(22_093).And.LessThan(24_000), "the README's budget");
            Assert.That(Part_, Does.Contain("(22,093 bytes on 2027-01-02)").And.Contain("takes the web UI's recaptured `ss21`"));
        }

        [Test]
        public void RecordIU_CompletesPr296_SaysWhatTheReviewFound_AndHoldsNoPlaceholderOrPrivateValue()
        {
            string Whole = PublicationTests.RecordIU();
            string Text = Whole[..Whole.IndexOf("**The text moved out of the core**", StringComparison.Ordinal)];
            foreach (string Fact in new[] { "\"start the release steps once #296 is merged\"", "CI #684 (53305129800)", "CI #685 (53306830861, attempt 1) was a success", "Not authorized: this pull request's merge before the maintainer's review",
                "They found no blocker and no secret in a log, a message or an error.", "No step, permission, action or trigger changed.", "Not run: a real gateway or receiver, a real proxy, two physical computers," })
            {
                Assert.That(Text, Does.Contain(Fact), Fact);
            }
            Assert.That(Whole, Does.Not.Match(@"TODO|TBD|XXX|@[A-Z0-9]+@|\(to fill\)|pending|to come|/home/|[\w.]+@[\w-]+\.[a-z]{2,}|\b\d{1,3}(\.\d{1,3}){3}\b"));
            Assert.That(Regex.Matches(Text, @"(?m)^\| ZN\d\d \|").Count, Is.EqualTo(8));
            Assert.That(Context("history/README.md"), Does.Contain("the negative controls ZN01 to ZN08 | `validation/in_v0.7.2.md` |"));
        }

        [Test]
        public void RecordIT_CompletesPr295_SaysWhatTheIntegrationCheckWas_AndHoldsNoPlaceholderOrPrivateValue()
        {
            string Whole = PublicationTests.RecordIT();
            string Text = Whole[..Whole.IndexOf("**The text moved out of the core**", StringComparison.Ordinal)];
            foreach (string Fact in new[] { "the maintainer's \"approved, yes add it\" of 2027-01-02 UTC", "CI #682 (53298954065)", "#285 (53298954053;", "\"yes, rerun it until it passes, wait 5 minutes in between failures\" (2027-01-02)", "on 2027-01-02 at 13:24:45 UTC as `7dfe56cd15554030fffc9a5ceb34e8cd84372897`", "CI #683 (53303510878, attempt 1) was a success", "`0a0b1b3facfba20839f1915e20b5f0e815c87a1d`", "No product, project, workflow, container, README or site file changed;",
                "with \"output OpenClaw and webhook\"", "**The published `v0.7.1` in the same settings folder**", "no automated test used a real gateway or receiver", "Not run: a real gateway or receiver, two physical computers," })
            {
                Assert.That(Text, Does.Contain(Fact), Fact);
            }
            Assert.That(Whole, Does.Not.Match(@"TODO|TBD|XXX|@[A-Z0-9]+@|\(to fill\)|pending|to come|/home/|[\w.]+@[\w-]+\.[a-z]{2,}"));
            // the one address a guide must name; no other
            Assert.That(Regex.Matches(Whole, @"\b\d{1,3}(\.\d{1,3}){3}\b").Select(M => M.Value).Distinct(), Is.EqualTo(new[] { "127.0.0.1" }));
            Assert.That(Found(Regex.Replace(Text, @"(?m)^\| YV\d\d \|.*$", string.Empty)), Is.Empty, "§IT, but for the defects its controls name");
            Assert.That(Regex.Matches(Text, @"(?m)^\| YV\d\d \|").Count, Is.EqualTo(22));
            Assert.That(Context("history/README.md"), Does.Contain("the negative controls YV01 to YV22 | `validation/in_v0.7.2.md` |"));
            string Shots = Context("v0.4.0-documentation.md");
            foreach (string Hash in new[] { "e88a9e4c38529a5e2f01a034c428a05590c36761e15b6aec55937d63e6c89690", "90d3ab8c837ed38b09a4d51a3a6686e1082e75ee0bf7539ef9137d88900b7f64" })
            {
                Assert.That(Text, Does.Contain("`" + Hash + "`"));
                Assert.That(Shots, Does.Contain("`" + Hash + "`"));
            }
        }

        [Test]
        public void RecordIR_CompletesPr292AndPr293_AndHoldsNoPlaceholderOrPrivateValue()
        {
            string Whole = PublicationTests.RecordIR();
            string Text = Whole[..Whole.IndexOf("**The text moved out of the core**", StringComparison.Ordinal)];
            foreach (string Fact in new[] { "on 2027-01-02 at 05:03:23 UTC as `5a8705b6ea5dac85ea7f5279e334324378405066`", "CI #676 (53251708320,", "on 2027-01-02 at 05:27:46 UTC as `2923d56ade09b2af75a48cec74b5d93e86131a3b`", "CI #677 (53251773426)", "#282 (53251773417;", "CI #678 (53254188782,",
                "It is not itemized, so no record says that a real OpenClaw gateway was used.", "No real receiver was called" })
            {
                Assert.That(Text, Does.Contain(Fact), Fact);
            }
            Assert.That(Whole, Does.Not.Match(@"TODO|TBD|XXX|@[A-Z]+@|\(to fill\)|pending|/home/|[\w.]+@[\w-]+\.[a-z]{2,}|\b\d{1,3}(\.\d{1,3}){3}\b"));
            Assert.That(Found(Regex.Replace(Text, @"(?m)^\| YT\d\d \|.*$", string.Empty)), Is.Empty, "§IR, but for the defects its controls name");
            Assert.That(Regex.Matches(Text, @"(?m)^\| YT\d\d \|").Count, Is.EqualTo(19));
            Assert.That(Context("history/README.md"), Does.Contain("the negative controls YT01 to YT19 | `validation/in_v0.7.2.md` |"));
        }

        [Test]
        public void RecordIQ_HoldsPr292sChecks_AndNoPlaceholderOrPrivateValue()
        {
            string Whole = PublicationTests.RecordIQ();
            string Text = Whole[..Whole.IndexOf("**The text moved out of the core**", StringComparison.Ordinal)];
            foreach (string Fact in new[] { "`f87c7596f82f9b465dc002e58214397c8a9ae284`", "CI #673 (53223757116)", "#279 (53223757309)", "Its merge, and its post-merge CI, are owed to the next record.", "No OpenClaw gateway was called" })
            {
                Assert.That(Text, Does.Contain(Fact), Fact);
            }
            Assert.That(Whole, Does.Not.Match(@"TODO|TBD|XXX|@[A-Z]+@|\(to fill\)|pending|/home/|[\w.]+@[\w-]+\.[a-z]{2,}|\b\d{1,3}(\.\d{1,3}){3}\b"));
            Assert.That(Found(Regex.Replace(Text, @"(?m)^\| YS\d\d \|.*$", string.Empty)), Is.Empty, "§IQ, but for the defects its controls name");
            Assert.That(Regex.Matches(Text, @"(?m)^\| YS\d\d \|").Count, Is.EqualTo(16));
            Assert.That(Context("history/README.md"), Does.Contain("the negative controls YS01 to YS16 | `validation/in_v0.7.2.md` |"));
        }

        [Test]
        public void RecordIP_CompletesPr291_AndHoldsNoPlaceholderOrPrivateValue()
        {
            string Whole = PublicationTests.RecordIP();
            string Text = Whole[..Whole.IndexOf("**The text moved out of the core**", StringComparison.Ordinal)];
            foreach (string Fact in new[] { "on 2027-01-02 at 00:01:00 UTC as `8b3cf37e5de979e81780b2f2e86c166c806df99d` (parents `7ce47b1` and `e8d23cd`, tree `2bfd612f39c09b5188924ff458197262ad67e317`, the tested head's)", "`e8d23cdd86652ab4c22206a35b8e737f0f131b5d`",
                "CI #671 (53215610058)", "CI #672 (53219972131,", "\"passed testing, merge it and start PR 3\"", "no OpenClaw gateway was called" })
            {
                Assert.That(Text, Does.Contain(Fact), Fact);
            }
            Assert.That(Whole, Does.Not.Match(@"TODO|TBD|XXX|@[A-Z]+@|\(to fill\)|pending|/home/|[\w.]+@[\w-]+\.[a-z]{2,}|\b\d{1,3}(\.\d{1,3}){3}\b"));
            Assert.That(Found(Regex.Replace(Text, @"(?m)^\| YR\d\d \|.*$", string.Empty)), Is.Empty, "§IP, but for the defects its controls name");
            Assert.That(Regex.Matches(Text, @"(?m)^\| YR\d\d \|").Count, Is.EqualTo(30));
            Assert.That(Context("history/README.md"), Does.Contain("the negative controls YR01 to YR30 | `validation/in_v0.7.2.md` |"));
        }

        [Test]
        public void RecordIO_CompletesPr290_AndHoldsNoPlaceholderOrPrivateValue()
        {
            string Whole = PublicationTests.RecordIO();
            string Text = Whole[..Whole.IndexOf("**The text moved out of the core**", StringComparison.Ordinal)];
            foreach (string Fact in new[] { "on 2027-01-01 at 22:00:47 UTC as `7ce47b18d87b60958f88f6535ae9a99c6d20c26e` (parents `e8d60a2` and `6dde5bf`, tree `e645f82f11f06354a99047f2eca780120f0d8e22`, the tested head's)", "`6dde5bf1dc005917ae32891a2cb2c7051d8b8149`", "CI #668 (53203420504)", "CI #669 (53206124753,",
                "no real block by recreation.gov was met" })
            {
                Assert.That(Text, Does.Contain(Fact), Fact);
            }
            Assert.That(Whole, Does.Not.Match(@"TODO|TBD|XXX|@[A-Z]+@|\(to fill\)|pending|/home/|[\w.]+@[\w-]+\.[a-z]{2,}|\b\d{1,3}(\.\d{1,3}){3}\b"));
            Assert.That(Found(Regex.Replace(Text, @"(?m)^\| YQ\d\d \|.*$", string.Empty)), Is.Empty, "§IO, but for the defects its controls name");
            int Controls = Regex.Matches(Text, @"(?m)^\| YQ\d\d \|").Count;
            Assert.That(Controls, Is.EqualTo(19));
            Assert.That(Context("history/README.md"), Does.Contain("the negative controls YQ01 to YQ19 | `validation/in_v0.7.2.md` |"));
        }

        [Test]
        public void RecordIN_StartsItsFile_CompletesPr289_AndHoldsNoPlaceholderOrPrivateValue()
        {
            string File_ = Read("docs", "ai-context", "history", "validation", "in_v0.7.2.md");
            Assert.That(Regex.Matches(File_, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value).First(), Is.EqualTo("IN"));
            foreach (string Fact in new[] { "on 2026-12-23 at 13:42:25 UTC as `e8d60a2084be1db6a05a1c6ef6634031b4516fff` (parents `c9af0dc` and `b09e5ac`, tree `438917aed899c911f451613a9fcad03bce334c81`)", "`0bd165f0841284cd02c16ab0a46643a5d7df848f`", "`b09e5ac4f75ce637866bf9d4254fb69d917d2c9d`", "CI #664 (51343953678,", "CI #665 (51346742398,", "no gateway was called" })
            {
                Assert.That(Written(), Does.Contain(Fact), Fact);
            }
            Assert.That(Record(), Does.Not.Match(@"TODO|TBD|XXX|@[A-Z]+@|pending|/home/|[\w.]+@[\w-]+\.[a-z]{2,}|\b\d{1,3}(\.\d{1,3}){3}\b"));
            int Controls = Regex.Matches(Written(), @"(?m)^\| YP\d\d \|").Count;
            Assert.That(Controls, Is.GreaterThan(0));
            Assert.That(Context("history/README.md"), Does.Contain($"the negative controls YP01 to YP{Controls:00} | `validation/in_v0.7.2.md` |"));
        }

        [Test]
        public void TheLabelsAndTheCore_NameTheRecords_AndTheMovedBlocksAreVerified()
        {
            Assert.That(Context("README.md"), Does.Contain("decisions D217, technical debt TD-103, open questions #69, validation records §IW, §IX and so on (in `history/validation/in_v0.7.2.md`,").And.Contain("its evidence: records §IN to §IV | `v0.7.2-plan.md`; `v0.7.2-readiness.md`;"));
            Assert.That(Context("history/README.md"), Does.Contain("| §IN and after it | `validation/in_v0.7.2.md` (§Validation record index) |").And.Contain("§IH to §IM stay there. Two new labels, D211 and D212;"));
            Assert.That(Context("task-routing.md"), Does.Contain("\n| `v0.7.2`: notifications to OpenClaw and to a generic webhook (D211 to D214; its seven pull requests) | `v0.7.2-plan.md` (complete);"));
            Assert.That(Read("CLAUDE.md"), Does.Not.Contain("§IN").And.Not.Contain("§IO").And.Not.Contain("§IP").And.Not.Contain("§IQ").And.Not.Contain("§IR").And.Not.Contain("§IS").And.Not.Contain("§IT").And.Not.Contain("§IU").And.Not.Contain("§IV"), "the instructions name no record of this version");
            string[] Core = { Read("CLAUDE.md"), Context("README.md"), Current() };
            int Total = Core.Sum(T => T.Length);
            Assert.That(Total, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Assert.That(Core.Concat(new[] { Plan() }).SelectMany(T => T.Split('\n')).Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            Assert.That(PublicationTests.RecordIV(), Does.Contain(" to " + Invariant(Total) + " characters, " + Invariant(140_000 - Total) + " below its limit."));
            Assert.That(PublicationTests.VerifiedMovedBlocks(PublicationTests.RecordIV()), Is.EqualTo(9), "§IV holds seven blocks of the current state and two of the router");
            Assert.That(PublicationTests.MovedIV("The router's maintenance: the next labels"), Does.Contain("decisions D215,").And.Contain("validation records §IV, §IW and so on"));
            Assert.That(PublicationTests.VerifiedMovedBlocks(PublicationTests.RecordIU()), Is.EqualTo(9), "§IU holds seven blocks of the current state and two of the router");
            Assert.That(PublicationTests.MovedIU("The router's maintenance: the next labels"), Does.Contain("technical debt TD-102,").And.Contain("validation records §IU, §IV and so on"));
            Assert.That(PublicationTests.VerifiedMovedBlocks(PublicationTests.RecordIT()), Is.EqualTo(10), "§IT holds eight blocks of the current state and two of the router");
            Assert.That(PublicationTests.MovedIT("The router's maintenance: the next labels"), Does.Contain("technical debt TD-102,").And.Contain("validation records §IT, §IU and so on"));
            Assert.That(PublicationTests.VerifiedMovedBlocks(PublicationTests.RecordIS()), Is.EqualTo(10), "§IS holds eight blocks of the current state and two of the router");
            Assert.That(PublicationTests.MovedIS("The router's maintenance: the next labels"), Does.Contain("technical debt TD-101,").And.Contain("validation records §IS, §IT and so on"));
            Assert.That(PublicationTests.VerifiedMovedBlocks(PublicationTests.RecordIR()), Is.EqualTo(9), "§IR holds seven blocks of the current state and two of the router");
            Assert.That(PublicationTests.MovedIR("The router's maintenance: the next labels"), Does.Contain("decisions D214,").And.Contain("validation records §IR, §IS and so on"));
            Assert.That(PublicationTests.VerifiedMovedBlocks(PublicationTests.RecordIQ()), Is.EqualTo(8), "§IQ holds six blocks of the current state and two of the router");
            Assert.That(PublicationTests.MovedIQ("The router's maintenance: the next labels"), Does.Contain("decisions D213,").And.Contain("validation records §IQ, §IR and so on"));
            Assert.That(PublicationTests.VerifiedMovedBlocks(PublicationTests.RecordIP()), Is.EqualTo(8), "§IP holds six blocks of the current state and two of the router");
            Assert.That(PublicationTests.MovedIP("The router's maintenance: the next labels"), Does.Contain("decisions D213,").And.Contain("validation records §IP, §IQ and so on"));
            Assert.That(PublicationTests.VerifiedMovedBlocks(PublicationTests.RecordIO()), Is.EqualTo(9), "§IO holds seven blocks of the current state and two of the router");
            Assert.That(PublicationTests.MovedIO("The router's maintenance: the next labels"), Does.Contain("decisions D213,").And.Contain("validation records §IO, §IP and so on"));
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record()), Is.EqualTo(8), "§IN holds six blocks of the current state and two of the router");
            Assert.That(PublicationTests.MovedIN("The router's maintenance: the next labels"), Does.Contain("decisions D211,").And.Contain("validation records §IN, §IO and so on"));
        }
    }
}
