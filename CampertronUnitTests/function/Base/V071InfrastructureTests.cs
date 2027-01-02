using System.Text.RegularExpressions;
using CampertronLibrary.function.Base;

namespace CampertronUnitTests.function.Base
{
    // v0.7.1's PR 2 (§HV, D202): record §HV against the repository (PR #271's completion, the approval's limits, its controls,
    // the text it moved), the plan's account of what is made and what is only proposed, TD-94, the labels, and that the
    // shared infrastructure brought nothing a user can see and nothing of a later pull request. What the code does is
    // NotificationSenderTests', NotificationHttpTests' and the two characterization classes'. Read-only
    public class V071InfrastructureTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Context(string Name) => Read("docs", "ai-context", Name);
        private static string Current() => Context("current-state.md");
        private static string Record() => PublicationTests.RecordHV();

        // §HV without the text it moved, and without its controls' tables, which name the defects
        private static string Written() => Record()[..Record().IndexOf("**The text moved from the core**", StringComparison.Ordinal)];
        private static string Stated() => Regex.Replace(Written(), @"(?m)^\| N[SV]\d{2} \|[^\n]*\n", string.Empty);

        private static string Paragraph(string Lead)
        {
            string Text = Written();
            int From = Text.IndexOf("\n" + Lead, StringComparison.Ordinal);
            Assert.That(From, Is.GreaterThan(0), Lead);
            int To = Text.IndexOf("\n\n", From, StringComparison.Ordinal);
            return To < 0 ? Text[From..] : Text[From..To];
        }

        private static string Part(string Document, string Heading)
        {
            Match Found = Regex.Match(Document, "\n## " + Regex.Escape(Heading) + "\n(.*?)(?=\n## |$)", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, Heading);
            return Found.Groups[1].Value;
        }

        [Test]
        public void RecordHV_FollowsHU_NamesItsApprovalAndItsLimits_AndHasNoPlaceholderOrPrivateValue()
        {
            string File_ = Read("docs", "ai-context", "history", "validation", "hq_v0.7.0.md");
            Assert.That(Regex.Matches(File_, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value).Take(6), Is.EqualTo(new[] { "HQ", "HR", "HS", "HT", "HU", "HV" }));
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(File_), Is.LessThan(250_000));
            Assert.That(Written().Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            Assert.That(Record(), Does.Not.Match("@[A-Z0-9]+@").And.Not.Contain("/home/").And.Not.Match(@"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").And.Not.Match(@"[\w.+-]+@[\w-]+\.[a-z]{2,}"), "no placeholder, home folder, address or e-mail address");
            string Approval = Paragraph("**The approval** [V]");
            foreach (string Quoted in new[] { "Microsoft 365 Copilot has reviewed and accepted PR 1.", "Shaun authorizes PR 2 by choosing to execute this prompt. Complete PR 2 autonomously. Do not begin PR 3.", "PR 2 must preserve all existing behavior.", "Do not implement Pushover yet. Do not introduce new user-visible functionality." })
            {
                Assert.That(Approval, Does.Contain("\"" + Quoted + "\""));
            }
            Assert.That(Approval, Does.Contain("Not authorized by it: PR 3 and every later pull request, Pushover, `outputTo: Notifications`, email's own switch, transfer format 2,").And.Contain("\"implementation proposals\", not approved product behavior"));
            foreach (string Set in new[] { "NS", "NV" })
            {
                string[] Controls = Regex.Matches(Record(), @"(?m)^\| (" + Set + @"\d{2}) \| [^|\n]+ \| \d+ failed[^|\n]* \|$").Select(M => M.Groups[1].Value).ToArray();
                Assert.That(Controls, Is.EqualTo(Enumerable.Range(1, Controls.Length).Select(I => $"{Set}{I:00}")).And.Length.GreaterThanOrEqualTo(8), "each control seen");
                Assert.That(Context("history/README.md"), Does.Contain($"{Set}01 to {Set}{Controls.Length:00}"), "the index's number of them");
            }
            Assert.That(Context("history/README.md"), Does.Contain("\n| §HV, with the text moved from `../current-state.md` and `../README.md` (the router) on "));
            Assert.That(PublicationTests.RecordHU(), Does.Contain("to the next record (§HV), with PR 2's work and not in a pull request of their own."), "what §HU owed");
        }

        [Test]
        public void PR271sCompletion_IsRecorded()
        {
            Assert.That(Paragraph("**A. PR #271's completion** [V]"), Does.Contain("54 files, 1,117 lines added and 271 removed, its commits `6089825` (the documents) and the head `462bb9a6aeb4400d3601b3acd4b2627c64697503` (the tests)")
                .And.Contain("CI #623 (49802824878, `pull_request`, attempt 1,").And.Contain("as `71a6a8c058eb5a85b9e5e745e8b082b7895dc94f` (parents `7f17ec3` and `462bb9a`), a merge commit whose tree is the head's exactly (`f869b3230080444c853a9bc88d4e1a4213d7f8db`)")
                .And.Contain("CI #624 (49805281036, `push`, on `71a6a8c`, attempt 1,").And.Contain("No Pages run").And.Contain("the branch held no commit `master` lacked and was deleted locally and remotely").And.Contain("Nothing was dispatched or rerun."));
            Assert.That(PublicationTests.MovedHW("§Changes on `master` since `v0.7.0`: the merges"), Does.StartWith("PR #271's merge and its post-merge CI #624 are recorded in §HV; PR #272's merge is owed to the next record."));
        }

        // the record's and the rules' account of the code names what the code has
        [Test]
        public void WhatTheRecordAndTheRulesName_IsTheCodes()
        {
            string Rules = Context("engineering-rules.md"), Architecture = Context("architecture.md"), Settings = Context("business-rules-settings.md");
            foreach (string Name in new[] { "NotificationSender", "Notifications.Senders", "NotificationHttp", "OutputTypes.IsMonitoring", "DeliveredOnceAnnounced" })
            {
                Assert.That(Written(), Does.Contain(Name));
                Assert.That(Rules, Does.Contain(Name));
            }
            Assert.That(Rules, Does.Contain("never register, look up or load a provider at run time.").And.Contain("A provider's HTTP request goes only through `NotificationHttp.Send`:"), "D202 (3): small, no framework");
            Assert.That(Architecture, Does.Contain("Notifications.Senders = [ email, ntfy, Pushover, OpenClaw, webhook ]").And.Contain("`NotificationCounts`").And.Contain("NtfyPublisher.Publish → NotificationHttp.Send"));
            Assert.That(Settings, Does.Contain("the providers are one ordered list, `Notifications.Senders` (email, then ntfy; since PR 3 then Pushover, and since `v0.7.2`'s PR 3 then OpenClaw, §56)").And.Contain("There is one time limit for all of it, from the connection to the answer's last byte,"));
            Assert.That(Notifications.Senders.Select(S => S.Provider), Is.EqualTo(new[] { NotificationProvider.Email, NotificationProvider.Ntfy, NotificationProvider.Pushover, NotificationProvider.OpenClaw, NotificationProvider.Webhook }), "PR 3's is the third, v0.7.2's the fourth and the fifth");
            Assert.That(Notifications.Senders.Select(S => S.DeliveredOnceAnnounced), Is.EqualTo(new[] { true, false, false, false, false }), "§HV's seventh invariant; Pushover by ntfy's rule (D203)");
            Assert.That(NotificationHttp.MaxResponseBytes, Is.EqualTo(64 * 1024));
            Assert.That(Read("CLAUDE.md"), Does.Contain("The providers are one ordered list, `Notifications.Senders` (email, ntfy, Pushover, OpenClaw, webhook),").And.Not.Contain("D202"));
            // (no version in the instructions; since §II ER-25's index line alone names v0.7.1's fragment, D210)
            Assert.That(Read("CLAUDE.md").Split('\n').Where(L => L.Contains("v0.7.1", StringComparison.Ordinal)), Is.EqualTo(new[] { V071CuratedNotesTests.Er25Line }));
        }

        // the two classes that describe v0.7.0's behavior are the branch's first commit's, byte for byte: what they expect was
        // written before the change, and a later edit of them needs a decision. The second was edited once: its two cases of a
        // stalled answer pinned TD-94, and expect its correction since §HX, by the approval that record quotes
        // The first was edited once: the cases of a failed send expect D212's rule since v0.7.2's PR 2, which replaced D76's
        [TestCase("RecDotOrg/monitoring/NotificationProviderCharacterizationTests.cs", "f6a58dcd18dda2ef038f291ba1da5cdd0202b477ed7b601673a6717598266271")]
        [TestCase("Base/NtfyTransportCharacterizationTests.cs", "990ab92fb5f30bbf154e818043d4918e72504c9c76a05503db8ca5b81de26943")]
        public void WhatWasCharacterizedBefore_IsStillExpected(string Name, string Sha256)
        {
            string Text = Read(new[] { "CampertronUnitTests", "function" }.Concat(Name.Split('/')).ToArray());
            Assert.That(System.Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(Text))), Is.EqualTo(Sha256));
        }

        [Test]
        public void ThePlan_SaysWhatPR2Made_AndWhatIsOnlyProposed()
        {
            string Plan = Context("v0.7.1-plan.md"), Stands = Part(Plan, "Where it stands"), Infrastructure = Part(Plan, "The shared infrastructure (PR 2)"), Points = Part(Plan, "Points to confirm before PR 3");
            Assert.That(Stands, Does.Contain("- **PR 2** (§HV, PR #272): the shared infrastructure, with email and ntfy on it; what they do, say, record and refuse is unchanged.")
                .And.Contain("- **PR 3** (§HY, PR #275, D203): Pushover in the shared library and the unattended monitoring:"));
            Assert.That(Infrastructure, Does.Contain("Made by PR 2 (§HV), with email and ntfy only;").And.Contain("What PR 3 found left to do for a third provider, and did (§HY) [V]:"));
            Assert.That(Points, Does.Contain("They are proposals of this plan, not approved product behavior;").And.Contain("\"These are implementation proposals requiring precise compatibility review before the relevant product changes.\"").And.Contain("- **An answer that stalls** (TD-94):"));
            Assert.That(Plan, Does.Contain("It is a proposal, not approved product behavior: the pull request that would implement it reviews its compatibility first."));
        }

        // PR 2 found TD-94 and left it open, and the current state named it as a risk until §HX; corrected since (V071TimeLimitTests)
        [Test]
        public void TD94_WasFoundAndLeftOpen_AndIsResolvedSince()
        {
            string Debt = Context("technical-debt.md"), Row = Debt.Split('\n').Single(L => L.StartsWith("| TD-94 |", StringComparison.Ordinal));
            Assert.That(Row, Does.Contain("found by `v0.7.1`'s PR 2's characterization tests;").And.Contain("| resolved (§HX,").And.EndWith("| [TD-94](history/technical-debt.md#td-94) |"));
            Assert.That(Debt, Does.Contain("\n## Found by `v0.7.1`'s PR 2 (2026-12-16, §HV)\nResolved or closed items of this section: TD-94 (`history/technical-debt.md`).\n").And.Contain("a new item takes TD-103 ("));
            Assert.That(Context("history/technical-debt.md"), Does.Contain("\n## Found by `v0.7.1`'s PR 2 (2026-12-16, §HV)\n\n### TD-94\n"));
            Assert.That(PublicationTests.MovedHX("Open risks: TD-94"), Does.StartWith("- **TD-94, unresolved (§HV; since `v0.2.0`):**"));
        }

        // (as the current state said it from §HV until §HW, which moved each line it rewrote; V071PageFocusTests reads it since)
        [Test]
        public void TheCurrentState_AuthorizedPR2Alone_AndGrantedNoGatedStep()
        {
            string Now = PublicationTests.MovedHW("The top: Last verified") + "\n" + PublicationTests.MovedHW("Repository: `master`") + "\n" + PublicationTests.MovedHW("Repository: the validation baseline");
            string Was = PublicationTests.MovedHW("Roadmap position: authorized now, not authorized and what is next"), Position = Part(Current(), "Roadmap position") + "\n" + Was;
            Assert.That(Now, Does.Contain("Last verified: 2026-12-16 UTC (after `v0.7.1`'s PR 2, its shared notification infrastructure, §HV;").And.Contain("the shared notification infrastructure (§HV), unreleased, which changes nothing a user can see."));
            Assert.That(PublicationTests.ChangesSinceV070UntilIJ(), Does.Contain("- **`v0.7.1`'s PR 2: the shared notification infrastructure (one ordered list of providers, one delivery, one bounded HTTP request; what email and ntfy do is unchanged):** PR #272; §HV.\n"));
            Assert.That(PublicationTests.MovedHY("Roadmap position: `v0.7.1`"), Does.Contain("PR 2 (PR #272, §HV) the shared infrastructure, on which email and ntfy do what they did. Nothing of Pushover is implemented: no setting, value, word or request."));
            Assert.That(Was.Split('\n').Single(L => L.StartsWith("- Authorized now", StringComparison.Ordinal)), Is.EqualTo(
                "- Authorized now (the maintainer's approval, by the instruction of 2026-12-16 UTC, after Microsoft 365 Copilot's review and acceptance of PR 1): `v0.7.1`'s PR 2, the shared notification infrastructure with email's and ntfy's behavior unchanged, its tests and its records (D202, §HV), its pull request and its merge; then stop for Microsoft 365 Copilot's review."));
            string NotAuthorized = Was.Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal));
            foreach (string Closed in new[] { "`v0.7.1`'s PR 3 and every later one", "Pushover", "`outputTo: Notifications`", "email's own switch", "a change of the settings transfer or of its format", "any other product code", "a rerun", "another dispatch", "publication recovery", "a replaced asset",
                "a moved or recreated tag", "a candidate, another version", "a change of published notes", "a workflow change", "a site change", "a change of the container, of `campertron-unraid`, its template or the listing", "a hosted setting or ruleset", "installer work", "any later version's work and an announcement" })
            {
                Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
            }
            Assert.That(Position, Does.Contain("- Next: Microsoft 365 Copilot's review of PR 2's report, with the plan's proposals (`v0.7.1-plan.md` §Points to confirm before PR 3) and TD-94's correction, then the maintainer's approval of PR 3,"));
            Assert.That(Regex.Matches(Position, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap grants no gated step");
            Assert.That(V070PublicationTests.Claims(Current()).Concat(V070PublicationTests.Claims(Stated())), Is.Empty);
            Assert.That(V071PlanTests.Found(Now).Concat(V071PlanTests.Found(Stated())), Is.Empty);
            Match Baseline = Regex.Match(Now, @"- The \.NET validation baseline since §HV: ([\d,]+) tests \(([\d,]+) unit, ([\d,]+) GUI, ([\d,]+) web;");
            Assert.That(Baseline.Success, Is.True);
            Assert.That(Context("test-coverage.md"), Does.Contain("counted the same way: " + Baseline.Groups[2].Value + ", " + Baseline.Groups[3].Value + " and " + Baseline.Groups[4].Value + " cases in 249, 52 and 69 classes; 42 new test methods (79 cases)"), "test-coverage's account of §HV");
        }

        // nothing of a later pull request came with PR 2: no key, value, format or provider. PR 3 added the value, the provider and
        // email's switch (V071PushoverLibraryTests); the transfer's format waits for PR 5
        [Test]
        public void NothingOfALaterPullRequest_IsInTheProduct()
        {
            Assert.That(Enum.GetNames<OutputType>(), Is.EqualTo(new[] { "Console", "Email", "HtmlFile", "UnitTest", "Ntfy", "Notifications" }));
            Assert.That(Enum.GetNames<NotificationProvider>(), Is.EqualTo(new[] { "Email", "Ntfy", "Pushover", "OpenClaw", "Webhook" }), "OpenClaw is v0.7.2's PR 3's, the webhook its PR 5's");
            Assert.That(new EmailConfig().Enabled, Is.False, "email's switch is off when nothing says so (D203)");
            Assert.That(Read("CampertronLibrary", "function", "Transfer", "TransferWording.cs"), Does.Contain("This settings package was made by a newer version of Campertron."));
            Assert.That(Directory.EnumerateFiles(DocumentationTests.Repo("CampertronLibrary", "function", "Transfer"), "*.cs", SearchOption.AllDirectories)
                .Where(F => Regex.IsMatch(File.ReadAllText(F), @"\bNotification(Sender|Http|Counts)\b|Notifications\.Senders")), Is.Empty, "the transfer is as it was");
        }

        [Test]
        public void TheLabelsAndTheRoutes_NameRecordHVAndTD94_AndTheCoreKeepsItsHeadroom()
        {
            Assert.That(Context("README.md"), Does.Contain("decisions D215, technical debt TD-103, open questions #69, validation records §IV, §IW and so on").And.Contain("`technical-debt.md` (TD-01 to TD-102;")
                .And.Contain("\n| `v0.7.1`, the shared notification infrastructure and Pushover (D202 to D206; published; PR 1, its decisions and plan; PR 2, the shared infrastructure; PR 3, Pushover in the library; PR 4, the interfaces; PR 5, Export, Import and Beam; PR 6, the user documentation):"));
            Assert.That(Context("history/README.md"), Does.Contain("§BA to §IU in `validation/`").And.Contain("A new record takes the next free label: §IV, §IW and so on; D215; R9; TD-103; #69; ER-58; business rule §60."));
            Assert.That(Context("task-routing.md").Split('\n').Single(L => L.StartsWith("| `v0.7.1`: the shared notification infrastructure and Pushover", StringComparison.Ordinal)), Does.Contain("records §HU, §HV (").And.Contain("ER-55; business-rules-settings §53 to §55; TD-49, TD-94 |"));
            Assert.That(Context("maintainer-procedures.md"), Does.Contain("with the next free label, §IV or later"));
            Assert.That(Read("CLAUDE.md").Length + Context("README.md").Length + Current().Length, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Match Sizes = Regex.Match(Written(), @"has ([\d,]+) characters, 88,316 before: ([\d,]+) below the tests' cap of 126,000 and ([\d,]+) below the policy's limit of 140,000\.");
            Assert.That(Sizes.Success, Is.True);
            int[] Numbers = Sizes.Groups.Cast<Group>().Skip(1).Select(G => int.Parse(G.Value.Replace(",", ""))).ToArray();
            Assert.That(new[] { Numbers[0] + Numbers[1], Numbers[0] + Numbers[2] }, Is.EqualTo(new[] { 126_000, 140_000 }), "the record's numbers agree");
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record()), Is.EqualTo(10), "§HV holds seven blocks of the current state and three of the router");
            Assert.That(PublicationTests.MovedHV("The router's maintenance: the next labels"), Does.Contain("validation records §HV, §HW and so on (in `history/validation/hq_v0.7.0.md`,"));
        }
    }
}
