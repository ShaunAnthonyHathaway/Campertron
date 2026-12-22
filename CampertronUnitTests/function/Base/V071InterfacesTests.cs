using System.Security.Cryptography;
using System.Text.RegularExpressions;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;

namespace CampertronUnitTests.function.Base
{
    // Record §HZ and v0.7.1's PR 4, read as files of the repository: PR #275's completion; D204 in the instruction's words, with D202
    // and D203 as they were written; what §54, ER-55, the plan and the guide's marked section say of the interfaces, against the code;
    // the current state as it was until §IA, which authorized PR 4 alone; the labels, the core and the text §HZ moved. What the interfaces do is PushoverFormTests', InteractivePushoverTests', PushoverSettingsEditorTests' and
    // PushoverPageTests'. Read-only, but for a temporary folder that the shared forms read; nothing is run or fetched.
    public class V071InterfacesTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Context(string Name) => Read("docs", "ai-context", Name);
        private static string Current() => Context("current-state.md");
        private static string Plan() => Context("v0.7.1-plan.md");
        private static string Record() => PublicationTests.RecordHZ();
        private static string Section54() => Part(Context("business-rules-settings.md"), "54. Pushover's settings, `outputTo: Notifications` and email's switch in the interfaces (decision D204; `PushoverSettingsViewModel`, `NotificationsStatus`)");
        private static string Er55() => Context("engineering-rules.md")[Context("engineering-rules.md").IndexOf("\n### ER-55 ", StringComparison.Ordinal)..];
        // since PR 6 (§IB) an ordinary section of the guide; until then one marked as not published, "Pushover and several providers at once"
        private static string Guide() => Part(Read("docs", "notifications.md"), "Pushover");

        // §HZ without the text it moved, and without its controls' tables, which name the defects
        private static string Written() => Record()[..Record().IndexOf("**The text moved from the core**", StringComparison.Ordinal)];
        private static string Stated() => Regex.Replace(Written(), @"(?m)^\| (QC|TS)\d{2} \|[^\n]*\n", string.Empty);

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
        public void RecordHZ_FollowsHY_NamesItsApprovalAndItsLimits_AndHasNoPlaceholderOrPrivateValue()
        {
            string File_ = Read("docs", "ai-context", "history", "validation", "hq_v0.7.0.md");
            Assert.That(Regex.Matches(File_, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value).Take(10), Is.EqualTo(new[] { "HQ", "HR", "HS", "HT", "HU", "HV", "HW", "HX", "HY", "HZ" }));
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(File_), Is.LessThan(250_000));
            Assert.That(Written().Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            Assert.That(Record(), Does.Not.Match("@[A-Z0-9]+@").And.Not.Contain("/home/").And.Not.Match(@"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").And.Not.Match(@"[\w.+-]+@[\w-]+\.[a-z]{2,}"), "no placeholder, home folder, address or e-mail address");
            Assert.That(Regex.Matches(Written(), @"\b[A-Za-z0-9]{30}\b").Select(M => M.Value), Is.Empty, "nothing of a credential's form");
            Assert.That(Paragraph("**The approval** [V]"), Does.Contain("\"Shaun authorizes PR 4 by executing this prompt.").And.Contain("Do not begin PR 5.\""));
            foreach ((string Set, int AtLeast) in new[] { ("QC", 40), ("TS", 12) })
            {
                string[] Controls = Regex.Matches(Record(), @"(?m)^\| (" + Set + @"\d{2}) \| [^|\n]+ \| [1-9]\d* failed[^|\n]* \|$").Select(M => M.Groups[1].Value).ToArray();
                Assert.That(Controls, Is.EqualTo(Enumerable.Range(1, Controls.Length).Select(I => $"{Set}{I:00}")).And.Length.GreaterThanOrEqualTo(AtLeast), "each control seen");
                Assert.That(Context("history/README.md"), Does.Contain($"{Set}01 to {Set}{Controls.Length:00}"), "the index's number of them");
            }
            Assert.That(Context("history/README.md"), Does.Contain("\n| §HZ, with the text moved from `../current-state.md` and `../README.md` (the router) on "));
            Assert.That(PublicationTests.RecordHY(), Does.Match(@"this pull request's checks, merge, post-merge CI and cleanup, to the next record \(§HZ\)"), "what §HY owed");
            Assert.That(Paragraph("**Owed** [V]"), Does.Contain("to the next record (§IA)").And.Contain("`v0.7.1`'s PR 5 starts only after Microsoft 365 Copilot's review and with its own approval."));
            Assert.That(Paragraph("**What stays uncertain** [I]"), Does.Contain("Pushover was met by stand-ins only").And.Contain("no screen reader"));
        }

        [Test]
        public void PR275sCompletion_IsRecorded()
        {
            Assert.That(Paragraph("**PR #275's checks and merge** [V]"), Does.Contain("122 files, 4,385 lines added and 703 removed").And.Contain("the head `4ef5c0f9ec4367628a015b8f66b40b59df0b14a7`")
                .And.Contain("the failed CI #632, which was never rerun, and Release dry run #259, are §HY's").And.Contain("CI #633 (49956902371, `pull_request`, attempt 1,").And.Contain("Release dry run #260 (49956902368, `pull_request`, attempt 1,")
                .And.Contain("as `8d168673ef77f1ad522ae3c2953eb28abfaef7b8` (parents `ed67130` and `4ef5c0f`), a merge commit whose tree is the head's exactly (`0dad7852fb817b099d90ab982bb53fda5b74ed83`)")
                .And.Contain("Post-merge CI #634 (49959756439, `push`, on `8d16867`, attempt 1,").And.Contain("No Pages run started").And.Contain("(`06ed0fa7a54985d01b54ce2f51c1926325cc41b6`) was kept")
                .And.Contain("format 1 of the settings transfer is unchanged").And.Contain("`v0.7.0` was read again and is as §HQ has it"));
            Assert.That(PublicationTests.MovedIA("§Changes on `master` since `v0.7.0`: the merges"), Does.StartWith("PR #275's merge and its post-merge CI #634, which passed, are recorded in §HZ; PR #276's merge is owed to the next record."));
        }

        [Test]
        public void D204_QuotesTheInstruction_AndD202AndD203StayAsTheyWereWritten()
        {
            string Text = Decision("D204");
            foreach (string Quoted in new[]
            {
                "Shaun authorizes PR 4 by executing this prompt.", "Users must be able to configure Pushover without manually editing YAML.",
                "Treat the approved v0.7.1 plan as authoritative for PR 4's exact scope. Resolve any differences between this prompt and the approved plan before implementation.",
                "Never expose saved credentials through read-back operations. Use established masked or write-only controls. Support replacement and removal without revealing the existing values.",
                "Email must be explicitly enabled. A complete Email.yaml alone does not enable it.", "Never overwrite, delete, rename or reinterpret an existing search configuration.",
                "Do not implement a separate publisher.", "Preserve practical interface parity. Use existing shared services and validation. Do not create separate business-rule systems for different interfaces."
            })
            {
                Assert.That(Text, Does.Contain("\"" + Quoted + "\""), Quoted);
            }
            Assert.That(Regex.Matches(Text, @"(?m)^\((\d+)\) ").Select(M => int.Parse(M.Groups[1].Value)), Is.EqualTo(Enumerable.Range(1, 10)));
            Assert.That(Text.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            Assert.That((Hash(Decision("D202")), Hash(Decision("D203"))), Is.EqualTo(("4d998fbefbd89dd8eb12c8608add757de31ad5edfad2106eef2d140d3e9287c8", "cc285060d6ce621c0fdb012557f83d11b2b902329708846c3a765e9949697583")), "both records, byte for byte");
            string Index = Context("decisions.md"), Row = Index.Split('\n').Single(L => L.StartsWith("| D204 |", StringComparison.Ordinal));
            Assert.That(Row, Does.Contain("| 2026-12-17 | current (extends D202, D203) | D205 (the transfer) |").And.EndWith("[D204](history/decision-log-d181.md#d204) |"));
            Assert.That(Index, Does.Contain("the current index of the decisions D1 to D210 and").And.Contain("A new decision takes the next free ID, D211").And.Contain("| current (extends D202) | D204 (its interfaces), D205 (the transfer) |"));
        }

        // the sentences §54, the guide and the record give are the shared forms' own
        [Test]
        public void WhatTheRulesAndTheGuideSayOfTheForms_IsTheCodes()
        {
            string Rules = Section54(), Folder = Directory.CreateTempSubdirectory("campertron-v071-interfaces-").FullName;
            try
            {
                File.WriteAllText(Path.Join(Folder, "General.yaml"), "outputTo: Email\nrefreshRidbDataDayInterval: 30\nlastRidbDataRefresh: '2026-01-02T03:04:05.0000000Z'\nautoRefresh: false\n");
                File.WriteAllText(Path.Join(Folder, "Pushover.yaml"), "enabled: true\nappToken: " + new string('a', 30) + "\n");
                var Forms = new SettingsViewModel(Folder);
                PushoverSettingsViewModel Form = Forms.Pushover;
                var Said = new List<string> { Form.AppToken.State, Form.UserKey.State.Replace("user key", "application token"), Form.AppToken.RemoveLabel, Form.AppToken.RemoveFileLabel, Forms.Email.Enabled.AccessibleName };
                Form.AppToken.Plain.Text = new string('b', 30);
                Said.Add(Form.AppToken.State);
                Form.AppToken.RemoveCommand.Execute(null);
                Said.Add(Form.AppToken.State);
                Said.Add(Forms.General.OutputTo.Choices.Single(C => C.Value.Equals(OutputType.Notifications)).Label);
                Assert.That(Said.Where(S => !Rules.Contains("\"" + S + "\"", StringComparison.Ordinal)), Is.Empty, "§54 quotes the form");
                Assert.That(Said.Distinct().Count(), Is.EqualTo(Said.Count));
                Assert.That(Forms.General.ProviderLines.Select(L => L.Text), Has.Some.Contains("Pushover is on, but Output Email does not use it: only Output Notifications sends with Pushover."));
                Assert.That(Rules, Does.Contain("\"Pushover is on, but Output Email does not use it: only Output Notifications sends with Pushover.\"").And.Contain("`PushoverNameTakenMessage`"));
                foreach (PushoverCredentialSettings Each in Form.Credentials)
                {
                    Assert.That(Guide(), Does.Contain("**" + Each.RemoveLabel + "**"));
                }
            }
            finally
            {
                Directory.Delete(Folder, true);
            }
            foreach (string Rule in new[] { "Both credentials are write-only in all three:", "Never let a form turn a provider on, choose Notifications or change another file by itself;", "**In the settings transfer** (PR 5, D205, business-rules-settings §55)." })
            {
                Assert.That(Er55(), Does.Contain(Rule), Rule);
            }
            Assert.That(Er55(), Does.Contain("`PushoverSettingsViewModel`").And.Contain("`NotificationsStatus`").And.Contain("§HZ's QC01 to QC40"));
        }

        // the guide's one section: marked as not published, no version named, the files' own keys, the sources in their order, the limits
        [Test]
        public void TheGuidesSection_SaysTheSourcesInOrder_AndWhatWorksAndWhatDoesNot()
        {
            string Text = Guide();
            Assert.That(Text, Does.Not.Contain("published version").And.Not.Match(@"\bv?0\.\d+\.\d+\b").And.Not.Contain("PR "));
            string Yaml_ = Regex.Match(Text, "```yaml\n(.*?)```", RegexOptions.Singleline).Groups[1].Value;
            Assert.That(Regex.Matches(Yaml_, @"(?m)^(\w+):").Select(M => M.Groups[1].Value), Is.EqualTo(new[] { "enabled", PushoverCredentials.FileKey(PushoverCredential.AppToken), PushoverCredentials.FileKey(PushoverCredential.UserKey) }));
            int[] Sources = { Text.IndexOf("1. **A file** named by `appTokenFile` or `userKeyFile`", StringComparison.Ordinal), Text.IndexOf("2. **The environment variable** `CAMPERTRON_PUSHOVER_TOKEN` or `CAMPERTRON_PUSHOVER_USER`", StringComparison.Ordinal), Text.IndexOf("3. **`appToken` or `userKey`**", StringComparison.Ordinal) };
            Assert.That(Sources, Has.All.GreaterThan(0));
            Assert.That(Sources, Is.Ordered);
            foreach (string Said in new[] { "the Monitoring stops with an error instead of trying the next", "**A saved credential is never shown again**, in any interface.", "It is used only with `outputTo: Notifications`", "If one of your searches already has that name, it stays a search and works as before",
                "A settings package made by an older Campertron with such a search in it can't be imported at all", "(Campertron brings none)" })
            {
                Assert.That(Text, Does.Contain(Said), Said);
            }
            Assert.That(Regex.Matches(Text, @"\b(tested|verified|proven|confirmed)\b", Loose), Is.Empty, "no claim of a real delivery");
            string Whole = Read("docs", "notifications.md");
            Assert.That(Whole, Does.Contain("- **Nothing turns itself on.**").And.Contain("The [guided setup](getting-started.md#guided-setup) sets up email or ntfy step by step.").And.Not.Contain("Not in a published version yet"));
        }

        // one form sends the test. Until §IA this also held that the settings transfer was format 1 alone (V071PortabilityTests since)
        [Test]
        public void TheTestIsSentInOnePlace_AndThePlanKeepsWhatPR4LeftForPR5()
        {
            string[] Senders = new[] { "CampertronLibrary", "CampertronConsole", "CampertronGUI", "CampertronWeb" }.SelectMany(P => Directory.EnumerateFiles(DocumentationTests.Repo(P), "*.cs", SearchOption.AllDirectories))
                .Where(F => !Regex.IsMatch(F, @"[\\/](bin|obj)[\\/]")).Where(F => Regex.IsMatch(File.ReadAllText(F), @"SendPushover\(")).Select(F => Path.GetFileName(F)!).Order(StringComparer.Ordinal).ToArray();
            Assert.That(Senders, Is.EqualTo(new[] { "TestNotification.cs", "TestNotificationForm.cs" }), "the library's test and the shared form: no interface sends by itself");
            Assert.That(Part(Plan(), "Where it stands"), Does.Contain("- **PR 4** (§HZ, PR #276, D204):").And.Not.Contain("review of PR 4, then the approval of PR 5"));
            string Left = Part(Plan(), "What PR 3 leaves for PR 4 and PR 5");
            foreach (string Named in new[] { "**PR 4, the interfaces** (done, §HZ; the list as PR 3 left it):", "`TransferFormat.NotInFormatOne`", "can't be exported, and the three Export screens say so by name.", "`TransferScreenWording`", "`NotificationsStatus`" })
            {
                Assert.That(Left, Does.Contain(Named), Named);
            }
            Assert.That(Paragraph("**The settings transfer until PR 5** [V]"), Does.Contain("refuses, by name, a `General.yaml` with Notifications and an `Email.yaml` with `enabled`").And.Contain("PR 5 has to come before any candidate"));
        }

        // (as the current state said it from §HZ until §IA, which moved each line it rewrote; V071PortabilityTests reads it since)
        [Test]
        public void TheCurrentState_AuthorizedPR4Alone_AndGrantedNoGatedStep()
        {
            string Now = PublicationTests.MovedIA("The top: Last verified") + "\n" + PublicationTests.MovedIA("Repository: `master`") + "\n" + PublicationTests.MovedIA("Repository: the validation baseline");
            string Position = PublicationTests.MovedIA("Roadmap position: authorized now, not authorized and what is next");
            Assert.That(Now, Does.Contain(" UTC (after `v0.7.1`'s PR 4, Pushover, `outputTo: Notifications` and email's switch in the interfaces, §HZ;").And.Contain("unreleased too; no settings package carries them before PR 5."));
            Assert.That(Part(Current(), "Changes on `master` since `v0.7.0`"), Does.Contain("- **`v0.7.1`'s PR 4: Pushover's settings and test, ").And.Contain("what email, ntfy, the older outputs and the monitoring do is unchanged):** PR #276; §HZ.\n"));
            Assert.That(Position.Split('\n').Single(L => L.StartsWith("- Authorized now", StringComparison.Ordinal)), Is.EqualTo(
                "- Authorized now (the maintainer's approval, by the instruction of 2026-12-17 UTC, after Microsoft 365 Copilot's review and acceptance of PR #275): `v0.7.1`'s PR 4, the notification settings and test sends of the interactive console, the desktop GUI and the web UI for Pushover, `outputTo: Notifications` and email's switch, its tests and its records (D204, §HZ), its pull request and its merge; then stop for Microsoft 365 Copilot's review."));
            string NotAuthorized = Position.Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal));
            foreach (string Closed in new[] { "`v0.7.1`'s PR 5 and every later one", "a change of the settings transfer, of its format or of Beam", "another provider", "any other product code", "a rerun", "another dispatch", "publication recovery", "a replaced asset",
                "a moved or recreated tag", "a candidate, another version", "a workflow change", "a site change", "a hosted setting or ruleset", "installer work" })
            {
                Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
            }
            Assert.That(Position, Does.Contain("- Next: Microsoft 365 Copilot's review of PR 4's report; then, with the maintainer's own approval, PR 5, Export, Import and Beam"));
            Assert.That(PublicationTests.MovedIA("Open risks: Pushover"), Does.StartWith("- **Pushover (§HY, §HZ), unreleased:** only its stand-ins were asked, on Linux x64;"));
            Assert.That(Regex.Matches(Position, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap grants no gated step");
            Assert.That(V070PublicationTests.Claims(Current()).Concat(V070PublicationTests.Claims(Stated())), Is.Empty);
            Assert.That(V071PlanTests.Found(Current()).Concat(V071PlanTests.Found(Stated())).Concat(V071PlanTests.Found(Section54())).Concat(V071PlanTests.Found(Er55())).Concat(V071PlanTests.Found(Guide())), Is.Empty);
            Match Baseline = Regex.Match(Now, @"- The \.NET validation baseline since §HZ: ([\d,]+) tests \(([\d,]+) unit, ([\d,]+) GUI, ([\d,]+) web;");
            Assert.That(Baseline.Success, Is.True);
            Assert.That(Context("test-coverage.md"), Does.Contain("counted the same way: " + Baseline.Groups[2].Value + ", " + Baseline.Groups[3].Value + " and " + Baseline.Groups[4].Value + " cases in 262, 53 and 70 classes;"), "test-coverage's account of §HZ");
        }

        [Test]
        public void TheLabelsAndTheRoutes_NameRecordHZ_D204AndSection54_AndTheMovedTextIsKept()
        {
            Assert.That(Context("README.md"), Does.Contain("decisions D211, technical debt TD-101, open questions #69, validation records §IJ, §IK and so on").And.Contain("takes the next global number, §56,"));
            Assert.That(Context("history/README.md"), Does.Contain("§BA to §II in `validation/`").And.Contain("A new record takes the next free label: §IJ, §IK and so on; D211; R9; TD-101; #69; ER-56; business rule §56."));
            string Heading = Context("business-rules-settings.md").Split('\n').Single(L => L.StartsWith("## 54. ", StringComparison.Ordinal))[3..];
            string Anchor = Regex.Replace(Heading.ToLowerInvariant(), @"[^\w\- ]", string.Empty).Replace(' ', '-');
            Assert.That(Context("business-rules.md"), Does.Contain("\n| [§54](business-rules-settings.md#" + Anchor + ") |"), "the index leads to the section");
            Assert.That(Context("task-routing.md").Split('\n').Single(L => L.StartsWith("| ntfy notifications (the monitoring's providers, Pushover too)", StringComparison.Ordinal)), Does.Contain("§54 (their settings in the interfaces)").And.Contain("§HZ (the interfaces)"));
            string Claude = Read("CLAUDE.md"), Line = Claude.Split('\n').Single(L => L.StartsWith("- ER-55 ", StringComparison.Ordinal));
            Assert.That(Line.Length, Is.LessThanOrEqualTo(1_000));
            Assert.That(Line, Does.Contain("both credentials are write-only (§54)"));
            Assert.That(Claude.Length + Context("README.md").Length + Current().Length, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Match Sizes = Regex.Match(Written(), @"has ([\d,]+) characters, 91,537 before: ([\d,]+) below the tests' cap of 126,000 and ([\d,]+) below the policy's limit of 140,000\.");
            Assert.That(Sizes.Success, Is.True);
            int[] Numbers = Sizes.Groups.Cast<Group>().Skip(1).Select(G => int.Parse(G.Value.Replace(",", ""))).ToArray();
            Assert.That(new[] { Numbers[0] + Numbers[1], Numbers[0] + Numbers[2] }, Is.EqualTo(new[] { 126_000, 140_000 }), "the record's numbers agree");
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record()), Is.EqualTo(10), "§HZ holds eight blocks of the current state and two of the router");
            Assert.That(PublicationTests.MovedHZ("The router's maintenance: the next labels"), Does.Contain("validation records §HZ, §IA and so on (in `history/validation/hq_v0.7.0.md`,"));
        }
    }
}
