using System.Security.Cryptography;
using System.Text.RegularExpressions;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Apply;
using CampertronLibrary.function.Transfer.Flow;

namespace CampertronUnitTests.function.Base
{
    // Record §IA and v0.7.1's PR 5, read as files of the repository: PR #276's completion; D205 in the instruction's words, with D202 to
    // D204 as they were written; what §55, the rules, the designs and the plan say of the settings package's format 2, against the code;
    // the Windows and macOS gap, said as open with no workflow changed; the current state, which authorizes PR 5 alone; the labels, the
    // core and the text §IA moved. What Export, Import and Beam do is the transfer's, the console's, the card's and the page's tests'.
    // Read-only; nothing is run or fetched.
    public class V071PortabilityTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Context(string Name) => Read("docs", "ai-context", Name);
        private static string Current() => Context("current-state.md");
        private static string Plan() => Context("v0.7.1-plan.md");
        private static string Record() => PublicationTests.RecordIA();
        private static string Heading55() => Context("business-rules-settings.md").Split('\n').Single(L => L.StartsWith("## 55. ", StringComparison.Ordinal))[3..];
        private static string Section55() => Part(Context("business-rules-settings.md"), Heading55());
        private static string Rule(string Id) => Regex.Match(Context("engineering-rules.md") + "\n### ", "\n### " + Id + " .*?(?=\n### )", RegexOptions.Singleline).Value;

        // §IA without the text it moved, and without its controls' tables, which name the defects
        private static string Written() => Record()[..Record().IndexOf("**The text moved from the core**", StringComparison.Ordinal)];
        private static string Stated() => Regex.Replace(Written(), @"(?m)^\| (NX|TX)\d{2} \|[^\n]*\n", string.Empty);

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
            Match Found = Regex.Match(Document + "\n## ", "\n## " + Regex.Escape(Heading) + "\n(.*?)(?=\n## )", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, Heading);
            return Found.Groups[1].Value;
        }

        private static string Decision(string Id)
        {
            Match Found = Regex.Match(Read("docs", "ai-context", "history", "decision-log-d181.md") + "\n### D", "\n### " + Id + "\n(.*?)(?=\n### D)", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, Id);
            return Found.Groups[1].Value;
        }

        private static string Hash(string Text) => System.Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(Text.TrimEnd('\n'))));

        [Test]
        public void RecordIA_StartsItsFile_NamesItsApprovalAndItsLimits_AndHasNoPlaceholderOrPrivateValue()
        {
            string File_ = Read("docs", "ai-context", "history", "validation", "ia_v0.7.1.md");
            Assert.That(Regex.Matches(File_, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value).First(), Is.EqualTo("IA"));
            Assert.That(File_, Does.Contain("> **Historical record — not current authority.**").And.Contain("§HQ to §HZ stay in `hq_v0.7.0.md`."));
            Assert.That(Regex.Matches(Read("docs", "ai-context", "history", "validation", "hq_v0.7.0.md"), @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value).Last(), Is.EqualTo("HZ"), "nothing was added to the file before it");
            Assert.That(Written().Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            Assert.That(Record(), Does.Not.Match("@[A-Z0-9]+@").And.Not.Contain("/home/").And.Not.Match(@"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").And.Not.Match(@"[\w.+-]+@[\w-]+\.[a-z]{2,}"), "no placeholder, home folder, address or e-mail address");
            Assert.That(Regex.Matches(Written(), @"\b[A-Za-z0-9]{30}\b").Select(M => M.Value), Is.Empty, "nothing of a credential's form");
            Assert.That(Paragraph("**The approval** [V]"), Does.Contain("\"Shaun authorizes PR 5 by executing this prompt.").And.Contain("Do not begin PR 6. Do not begin release readiness.\""));
            foreach ((string Set, int AtLeast) in new[] { ("NX", 30), ("TX", 12) })
            {
                string[] Controls = Regex.Matches(Record(), @"(?m)^\| (" + Set + @"\d{2}) \| [^|\n]+ \| [1-9]\d* failed[^|\n]* \|$").Select(M => M.Groups[1].Value).ToArray();
                Assert.That(Controls, Is.EqualTo(Enumerable.Range(1, Controls.Length).Select(I => $"{Set}{I:00}")).And.Length.GreaterThanOrEqualTo(AtLeast), "each control seen");
                Assert.That(Context("history/README.md"), Does.Contain($"{Set}01 to {Set}{Controls.Length:00}"), "the index's number of them");
            }
            Assert.That(Context("history/README.md"), Does.Contain("\n| §IA, with the text moved from `../current-state.md` and `../README.md` (the router) on ").And.Contain("| §IA and after it | `validation/ia_v0.7.1.md`").And.Contain("| §HQ to §HZ | `validation/hq_v0.7.0.md`"));
            Assert.That(PublicationTests.RecordHZ(), Does.Match(@"this pull request's checks, merge, post-merge CI and cleanup, to the next record \(§IA\)"), "what §HZ owed");
            Assert.That(Paragraph("**Owed** [V]"), Does.Contain("to the next record (§IB)").And.Contain("`v0.7.1`'s PR 6 starts only after Microsoft 365 Copilot's review and with its own approval."));
            Assert.That(Paragraph("**What stays uncertain** [I]"), Does.Contain("Pushover itself was never asked").And.Contain("no screen reader"));
            Assert.That(Paragraph("**Against `v0.7.0`'s own code** [V]"), Does.Contain("It was the tag's source, not a published archive or image, and Linux x64 only."));
        }

        [Test]
        public void PR276sCompletion_IsRecorded()
        {
            Assert.That(Paragraph("**PR #276's checks and merge** [V]"), Does.Contain("132 files, 3,549 lines added and 484 removed").And.Contain("the head `9c47cadfca2790cf85bdcdbb70b3c2c1c8b47009`")
                .And.Contain("CI #635 (49974814497, `pull_request`, attempt 1,").And.Contain("Release dry run #261 (49974814590, `pull_request`, attempt 1,")
                .And.Contain("as `9efabd420d269de1dd265b5db293118f116f7f1a` (parents `8d16867` and `9c47cad`), a merge commit whose tree is the head's exactly (`227402158c40b8d0f129a54415f83633786482e3`)")
                .And.Contain("Post-merge CI #636 (49977490773, `push`, on `9efabd4`, attempt 1,").And.Contain("(`06ed0fa7a54985d01b54ce2f51c1926325cc41b6`) was kept")
                .And.Contain("`v0.7.0` was read again and is as §HQ has it"));
            Assert.That(PublicationTests.MovedIB("§Changes on `master` since `v0.7.0`: the merges"), Does.StartWith("PR #276's merge and its post-merge CI #636, which passed, are recorded in §IA; PR #277's merge is owed to the next record."));
        }

        [Test]
        public void D205_QuotesTheInstruction_AndD202ToD204StayAsTheyWereWritten()
        {
            string Text = Decision("D205");
            foreach (string Quoted in new[]
            {
                "Shaun authorizes PR 5 by executing this prompt.", "Use the approved PR 5 requirements in the plan as the authoritative scope.",
                "Reuse the existing transfer infrastructure. Do not implement a second transfer system.",
                "Preserve transfer format 1 behavior for configurations that do not require format 2. Do not unnecessarily convert existing transfers to format 2. Do not silently downgrade new settings.",
                "Do not assume that a disabled provider's configuration can be discarded. Preserve user intent.", "Preserve credential-source semantics.", "Do not convert one source into another without explicit approved behavior.",
                "Do not silently activate notification providers. Preserve imported enabled states according to the approved transfer rules.", "A search file must never be silently reinterpreted as provider settings.",
                "Never silently overwrite, delete or rename an unrelated search.",
                "Do not silently modify CI workflow selection as part of PR 5. Do not claim that the gap has been resolved. Record the outstanding requirement for the appropriate separately approved follow-up."
            })
            {
                Assert.That(Text, Does.Contain("\"" + Quoted + "\""), Quoted);
            }
            Assert.That(Regex.Matches(Text, @"(?m)^\((\d+)\) ").Select(M => int.Parse(M.Groups[1].Value)), Is.EqualTo(Enumerable.Range(1, 11)));
            Assert.That(Text.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            Assert.That(new[] { "D202", "D203", "D204" }.Select(I => Hash(Decision(I))), Is.EqualTo(new[] { "4d998fbefbd89dd8eb12c8608add757de31ad5edfad2106eef2d140d3e9287c8", "cc285060d6ce621c0fdb012557f83d11b2b902329708846c3a765e9949697583", "a37184a7dbaeedd07f304a62433be41e3b408f409ee3e5c39cacf3631bd40722" }), "the three records, byte for byte");
            string Index = Context("decisions.md"), Row = Index.Split('\n').Single(L => L.StartsWith("| D205 |", StringComparison.Ordinal));
            Assert.That(Row, Does.Contain("| 2026-12-17 | current (extends D132, D133, D134, D202 to D204) |").And.EndWith("[D205](history/decision-log-d181.md#d205) |"));
            Assert.That(Index, Does.Contain("the current index of the decisions D1 to D206 and").And.Contain("A new decision takes the next free ID, D207"));
        }

        // §55's sentences are the code's own, and its table gives the format each content makes
        [Test]
        public void WhatTheRulesSayOfFormat2_IsTheCodes()
        {
            string Rules = Section55();
            Assert.That((TransferFormat.Version, TransferFormat.NotificationsVersion, TransferFormat.NewestVersion, TransferFormat.NotificationsVersionNeeds), Is.EqualTo((1, 2, 2, "0.7.1")));
            string[] New = TransferFormat.Kinds.Where(K => TransferFormat.VersionOf(K.Kind) == TransferFormat.NotificationsVersion).Select(K => K.Text).ToArray();
            Assert.That(New, Is.EqualTo(new[] { "pushover", "secret-pushover-token", "secret-pushover-user" }));
            foreach (string Kind in New)
            {
                Assert.That(Rules, Does.Contain("`" + Kind + "`"), Kind);
                Assert.That(Part(Context("v0.4.0-settings-transfer.md"), "Format 2 (`v0.7.1`'s PR 5, D205)"), Does.Contain("`" + Kind + "`"), Kind);
            }
            foreach (string Sentence in new[]
            {
                TransferFlowWording.NeedsNewer(new[] { "Pushover's settings" }), TransferWording.Package(TransferProblem.SearchNamedPushover).Message,
                TransferImportWording.ProviderTurned("Pushover.yaml", "Pushover", true, true)
            })
            {
                Assert.That(Rules, Does.Contain("\"" + Sentence + "\""), Sentence);
            }
            Assert.That(Rules, Does.Contain("\"Reading it needs Campertron 0.7.1 or later.\"").And.Contain("\"Only Output Notifications looks at that.\""));
            Assert.That(TransferFlowWording.Exported(1, false, 0, TransferFormat.NotificationsVersion), Does.EndWith("Reading it needs Campertron 0.7.1 or later."));
            Assert.That(TransferImportWording.ProviderTurned("Pushover.yaml", "Pushover", true, false), Does.EndWith(" Only Output Notifications looks at that."));
            (string Row, int Says, (TransferEntryKind, string)[] Content)[] Table =
            {
                ("| `outputTo` Console, HtmlFile, Email or Ntfy; `Email.yaml` without `enabled`; `Ntfy.yaml`, on or off; searches |", 1, new[] { (TransferEntryKind.General, "outputTo: Email\n"), (TransferEntryKind.Email, "smtpPort: 25\n"), (TransferEntryKind.Ntfy, "enabled: false\n") }),
                ("| `outputTo: Notifications` |", 2, new[] { (TransferEntryKind.General, "outputTo: Notifications\n") }),
                ("| `Email.yaml` with `enabled`, `true` or `false` |", 2, new[] { (TransferEntryKind.Email, "enabled: false\n") }),
                ("| `Pushover.yaml`, on or off, with or without its credentials |", 2, new[] { (TransferEntryKind.Pushover, "enabled: false\n") })
            };
            foreach ((string Row, int Says, (TransferEntryKind, string)[] Content) in Table)
            {
                Assert.That(Rules, Does.Contain(Row + " " + Says + " |"), Row);
                Assert.That(TransferFormat.VersionFor(Content), Is.EqualTo(Says), Row);
            }
            Assert.That(Rule("ER-46"), Does.Contain("`TransferFormat.VersionFor` alone chooses the format").And.Contain("Keep the version in the associated data."));
            Assert.That(Rule("ER-47"), Does.Contain("`Pushover.token.<id>` or `Pushover.user.<id>`").And.Contain("never take an `enabled` without that"));
            Assert.That(Rule("ER-55"), Does.Contain("never a variable's value, never a credential file's path."));
        }

        // no document still says that the settings transfer waits for PR 5, and the plan and the guide say what it does
        [Test]
        public void ThePlanTheDesignsAndTheGuide_SayWhatIsMade_AndWhatWaitsForPR6()
        {
            foreach (string Name in new[] { "business-rules-settings.md", "business-rules.md", "engineering-rules.md", "feature-inventory.md", "architecture.md", "v0.4.0-settings-transfer.md", "v0.7.1-plan.md" })
            {
                Assert.That(Regex.Matches(Context(Name), @"[^.\n]*\b(until PR 5 a settings package|what waits for PR 5|Export, Import and Beam \(PR 5\), which refuse)[^.\n]*", Loose).Select(M => Name + ": " + M.Value), Is.Empty);
            }
            Assert.That(Part(Plan(), "Where it stands"), Does.Contain("- **PR 5** (§IA, PR #277, D205):").And.Not.Contain("review of PR 5, then the approval of PR 6"));
            Assert.That(Part(Plan(), "What PR 3 leaves for PR 4 and PR 5"), Does.Contain("**PR 5, Export, Import and Beam** (done, §IA; the list as PR 3 and PR 4 left it):").And.Contain("**PR 6** (done, §IB; the list as PR 3 to PR 5 left it): the README, the guides"));
            // until PR 6 (§IB) the notifications guide's marked section said it; since then the transfer guide does
            string Guide = Read("docs", "transfer.md");
            Assert.That(Guide, Does.Contain("An older one refuses the whole package, as a file or by Beam, and changes nothing. Export and Beam say so, and why, before you confirm.").And.Contain("A secret that comes only from an environment variable can't be exported"));
            Assert.That(Context("v0.4.0-beam.md"), Does.Contain("Since `v0.7.1`'s PR 5 (D205) there is a format 2 for the notification settings of `v0.7.1`, in the same protocol 1:"));
        }

        // PR 4's forms never ran on Windows or macOS: said as open, with no workflow changed to make it look otherwise until §IE,
        // whose workflow change, the maintainer's approved correction, names them in the Windows job (V071WindowsSelectionTests)
        [Test]
        public void TheWindowsAndMacOSGap_WasSaidAsOpen_AndOnlySinceIEDoesTheWindowsJobNameTheNewForms()
        {
            string Job = Read(".github", "workflows", "ci.yml");
            foreach (string Class in new[] { "PushoverFormTests", "NotificationsFormsTests", "InteractivePushoverTests" })
            {
                Assert.That(Job, Does.Contain(Class), Class + " (since §IE)");
                Assert.That(Paragraph("**Outstanding, not resolved here** [V]"), Does.Contain("`" + Class + "`"), Class);
            }
            foreach (string Class in new[] { "TransferExportTests", "TransferSecretImportTests", "InteractiveTransferTests" })
            {
                Assert.That(Job, Does.Contain(Class), "PR 5's parts of this class run in the Windows job");
            }
            // (the current state's line as it stood until §IE, which moved it: V071WindowsSelectionTests reads it since)
            Assert.That(PublicationTests.MovedIE("Open risks: the new forms on Windows and macOS"), Does.StartWith("- **The new forms on Windows and macOS, outstanding (§HZ, §IA):** nothing of PR 4's forms ran there,").And.Contain("a release would not have that evidence."));
            Assert.That(Part(Plan(), "Risks and what stays open"), Does.Contain("- **The new forms on Windows and macOS**:"));
        }

        // (as the current state said it from §IA until §IB, which moved each line it rewrote; V071GuidesTests reads it since)
        [Test]
        public void TheCurrentState_AuthorizedPR5Alone_AndGrantedNoGatedStep()
        {
            string Now = PublicationTests.MovedIB("The top: Last verified") + "\n" + PublicationTests.MovedIB("Repository: `master`") + "\n" + PublicationTests.MovedIB("Repository: the validation baseline");
            string Position = PublicationTests.MovedIB("Roadmap position: authorized now, not authorized and what is next");
            Assert.That(Now, Does.Contain(" UTC (after `v0.7.1`'s PR 5, the notification settings in Export, Import and Beam, §IA;").And.Contain("by the settings package's format 2 (D205, §IA), unreleased too."));
            Assert.That(Part(Current(), "Changes on `master` since `v0.7.0`"), Does.Contain("- **`v0.7.1`'s PR 5: Export, Import and Beam carry the notification settings in the settings package's format 2 (D205;").And.Contain("are unchanged):** PR #277; §IA.\n"));
            Assert.That(Position.Split('\n').Single(L => L.StartsWith("- Authorized now", StringComparison.Ordinal)), Is.EqualTo(
                "- Authorized now (the maintainer's approval, by the instruction of 2026-12-17 UTC, after Microsoft 365 Copilot's review and acceptance of PR #276): `v0.7.1`'s PR 5, the portability of the notification settings in Export, Import and Beam, its tests and its records (D205, §IA), its pull request and its merge; then stop for Microsoft 365 Copilot's review."));
            string NotAuthorized = Position.Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal));
            foreach (string Closed in new[] { "`v0.7.1`'s PR 6, its release readiness", "a further change of the settings transfer, of its format or of Beam", "another provider", "any other product code", "a rerun", "another dispatch", "publication recovery", "a replaced asset",
                "a moved or recreated tag", "a candidate, another version", "a workflow change", "a site change", "a hosted setting or ruleset", "installer work" })
            {
                Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
            }
            Assert.That(Position, Does.Contain("- Next: Microsoft 365 Copilot's review of PR 5's report; then, with the maintainer's own approval, PR 6, the user documentation, the examples and the final integration validation"));
            Assert.That(PublicationTests.MovedIB("Open risks: Pushover and the notification settings"), Does.StartWith("- **Pushover and the notification settings (§HY to §IA), unreleased:** only its stand-ins were asked, on Linux x64;"));
            Assert.That(Regex.Matches(Position, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap grants no gated step");
            Assert.That(V070PublicationTests.Claims(Current()).Concat(V070PublicationTests.Claims(Stated())), Is.Empty);
            Assert.That(V071PlanTests.Found(Current()).Concat(V071PlanTests.Found(Stated())).Concat(V071PlanTests.Found(Section55())).Concat(V071PlanTests.Found(Rule("ER-55"))).Concat(V071PlanTests.Found(Plan())), Is.Empty);
            Match Baseline = Regex.Match(Now, @"- The \.NET validation baseline since §IA: ([\d,]+) tests \(([\d,]+) unit, ([\d,]+) GUI, ([\d,]+) web;");
            Assert.That(Baseline.Success, Is.True);
            Assert.That(Context("test-coverage.md"), Does.Contain("counted the same way: " + Baseline.Groups[2].Value + ", " + Baseline.Groups[3].Value + " and " + Baseline.Groups[4].Value + " cases in 263, 53 and 70 classes;"), "test-coverage's account of §IA");
        }

        [Test]
        public void TheLabelsAndTheRoutes_NameRecordIA_D205AndSection55_AndTheMovedTextIsKept()
        {
            Assert.That(Context("README.md"), Does.Contain("decisions D207, technical debt TD-101, open questions #69, validation records §IG, §IH and so on (in `history/validation/ia_v0.7.1.md`,").And.Contain("takes the next global number, §56,"));
            Assert.That(Context("history/README.md"), Does.Contain("§BA to §IF in `validation/`").And.Contain("A new record takes the next free label: §IG, §IH and so on; D207; R9; TD-101; #69; ER-56; business rule §56."));
            string Anchor = Regex.Replace(Heading55().ToLowerInvariant(), @"[^\w\- ]", string.Empty).Replace(' ', '-');
            Assert.That(Context("business-rules.md"), Does.Contain("\n| [§55](business-rules-settings.md#" + Anchor + ") |"), "the index leads to the section");
            string[] Routes = Context("task-routing.md").Split('\n');
            foreach (string Task in new[] { "| `v0.4.0`'s settings transfer: Export and Import", "| The web UI's Export and Import (`/settings/transfer`; D139)", "| `v0.7.1`: the shared notification infrastructure and Pushover" })
            {
                Assert.That(Routes.Single(L => L.StartsWith(Task, StringComparison.Ordinal)), Does.Contain("§55"), Task);
            }
            string Claude = Read("CLAUDE.md");
            Assert.That(Claude.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            Assert.That(Claude.Split('\n').Single(L => L.StartsWith("- ER-46 ", StringComparison.Ordinal)), Does.Contain("format 2 only for §53's notification settings, chosen by the content alone"));
            Assert.That(Claude.Split('\n').Single(L => L.StartsWith("- ER-55 ", StringComparison.Ordinal)), Does.Contain("A settings package carries it in format 2 only (§55)"));
            Assert.That(Claude.Length + Context("README.md").Length + Current().Length, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Match Sizes = Regex.Match(Written(), @"has ([\d,]+) characters, 92,200 before: ([\d,]+) below the tests' cap of 126,000 and ([\d,]+) below the policy's limit of 140,000\.");
            Assert.That(Sizes.Success, Is.True);
            int[] Numbers = Sizes.Groups.Cast<Group>().Skip(1).Select(G => int.Parse(G.Value.Replace(",", ""))).ToArray();
            Assert.That(new[] { Numbers[0] + Numbers[1], Numbers[0] + Numbers[2] }, Is.EqualTo(new[] { 126_000, 140_000 }), "the record's numbers agree");
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record()), Is.EqualTo(10), "§IA holds eight blocks of the current state and two of the router");
            Assert.That(PublicationTests.MovedIA("The router's maintenance: the next labels"), Does.Contain("validation records §IA, §IB and so on (§IA in a new file,"));
        }
    }
}
