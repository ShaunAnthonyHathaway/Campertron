using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // Record §HU and v0.7.1's PR 1, read as files of the repository: PR #270's completion with its one Pages deployment, which closes
    // v0.7.0; D202, the maintainer's decisions for the shared notification infrastructure and Pushover, in the instruction's words; the
    // plan, which says of each statement whether it is the maintainer's, verified or a rule of its own; the roadmap after v0.7.0 in each
    // place that gives it, open question #68 answered, and D129's and D169's records as they were written; the current state as it was
    // until §HV, which authorized PR 1 alone (until §HW PR 2: V071InfrastructureTests); nothing of Pushover on the site, which waits for the publication; the labels, the core and the text §HU moved out of it. Read-only; nothing
    // is run, fetched or written.
    public class V071PlanTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Context(string Name) => Read("docs", "ai-context", Name);
        private static string Current() => Context("current-state.md");
        private static string Plan() => Context("v0.7.1-plan.md");
        private static string Record() => PublicationTests.RecordHU();

        // §HU without the blocks it moved out of the core, which keep the former text as it was
        private static string Written() => Record()[..Record().IndexOf("**The text moved from the core**", StringComparison.Ordinal)];

        // §HU without its negative controls' rows too: a row names the defect that was put in, which is no statement of the record
        private static string Stated() => Regex.Replace(Written(), @"(?m)^\| NP\d{2} \|[^\n]*\n", string.Empty);

        // a paragraph of §HU from its bold lead to the next bold lead at a line's start
        private static string Paragraph(string Lead)
        {
            int Start = Written().IndexOf("\n" + Lead, StringComparison.Ordinal);
            Assert.That(Start, Is.GreaterThan(0), Lead);
            string From = Written()[(Start + 1)..];
            Match Next = Regex.Match(From, @"\n\*\*[^\n]*\*\*");
            return Next.Success ? From[..Next.Index] : From;
        }

        private static string Part(string Document, string Heading)
        {
            Match Found = Regex.Match(Document + "\n## ", "\n## " + Regex.Escape(Heading) + "\n(.*?)(?=\n## )", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, "the section \"" + Heading + "\" exists");
            return Found.Groups[1].Value;
        }

        // a decision's complete record in its log, from its heading to the next decision's
        private static string Decision(string Log, string Id)
        {
            Match Found = Regex.Match(Read("docs", "ai-context", "history", Log) + "\n### D", "\n### " + Id + "\n(.*?)(?=\n### D)", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, Id);
            return Found.Groups[1].Value;
        }

        private static string D202() => Decision("decision-log-d181.md", "D202");
        private static string Hash(string Text) => Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(Text)));

        private static List<string[]> Table(string Section) => Section.Split('\n').Where(L => L.StartsWith("| ", StringComparison.Ordinal))
            .Select(L => L.Trim().Trim('|').Split('|').Select(C => C.Trim()).ToArray()).Skip(1).ToList();

        // what no current document may say before a release: that Pushover is there for a user, that the release's readiness is begun (until
        // §IB a later pull request), that another provider is planned, that one of the plan's own rules is the maintainer's word, or that the existing values change
        private const string Not = @"(?<!\b(not|no|nothing|never|until|before|once|neither|nor|none|if|when)\b[^.\n]{0,80})";
        private static readonly (string What, string Pattern)[] NotSo =
        {
            ("Pushover works today", Not + @"\b(Campertron|The monitoring|It) (now )?(supports|sends with|notifies with|sends through) Pushover\b|" + Not + @"\bPushover (is|was|has been) (now )?(implemented|supported|available|added|shipped|released)\b"),
            ("v0.7.1 is made", Not + @"`v0\.7\.1` (is|was|has been) (now )?(implemented|released|published|tagged|complete|completed|done)\b"),
            ("the release's readiness is begun", Not + @"(`v0\.7\.1`'s|\bthe release's) (release )?readiness (is|was|has been|has) (now )?(begun|started|merged|done|approved|authorized)\b"),
            ("another provider is planned", Not + @"\b(Gotify|Apprise|Discord|Telegram|webhooks?|other (notification )?providers?) (is|are|will be|follows?|comes?) (planned|next|added|assigned|in `?v)"),
            ("v1.1.0 has work", Not + @"`v1\.1\.0` (is|holds|brings|adds|gets) (the |its )?(calendar|date|updates|a )"),
        };

        internal static List<string> Found(string Text) => Text.Split('\n').SelectMany(DocumentationTests.Sentences)
            .SelectMany(S => NotSo.Where(N => Regex.IsMatch(S, N.Pattern, Loose)).Select(N => N.What + ": " + S)).ToList();

        [TestCase("Campertron supports Pushover.", "Pushover works today")]
        [TestCase("Pushover is implemented.", "Pushover works today")]
        [TestCase("`v0.7.1` is released.", "v0.7.1 is made")]
        [TestCase("`v0.7.1`'s release readiness has begun.", "the release's readiness is begun")]
        [TestCase("Discord is planned.", "another provider is planned")]
        [TestCase("Other notification providers are next.", "another provider is planned")]
        [TestCase("`v1.1.0` brings the calendar.", "v1.1.0 has work")]
        public void TheRule_SeesWhatIsNotSo(string Sentence, string Expected) => Assert.That(Found(Sentence), Is.EqualTo(new[] { Expected + ": " + Sentence }));

        [TestCase("Nothing of `v0.7.1` is implemented.")]
        [TestCase("Pushover is not implemented: it is `v0.7.1`'s.")]
        [TestCase("No other notification provider is planned (D202).")]
        [TestCase("`v0.7.1`'s readiness is not begun.")]
        public void ADenial_IsSeenAsNone(string Sentence) => Assert.That(Found(Sentence), Is.Empty);

        // ---- the record ----

        [Test]
        public void RecordHU_FollowsHT_NamesItsApproval_AndHasNoPlaceholderOrPrivateValue()
        {
            string File_ = Read("docs", "ai-context", "history", "validation", "hq_v0.7.0.md");
            Assert.That(Regex.Matches(File_, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value).Take(5), Is.EqualTo(new[] { "HQ", "HR", "HS", "HT", "HU" }));
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(File_), Is.LessThan(250_000));
            Assert.That(Written().Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            Assert.That(Record(), Does.Not.Match("@[A-Z0-9]+@").And.Not.Contain("/home/").And.Not.Match(@"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").And.Not.Match(@"[\w.+-]+@[\w-]+\.[a-z]{2,}"), "no placeholder, home folder, address or e-mail address");
            Assert.That(Paragraph("**The approval** [V]"), Does.Contain("\"Shaun has approved the v0.7.1 direction and resolved the material product decisions.\"").And.Contain("\"PR 1 is documentation, decisions and tests only.\"")
                .And.Contain("\"Do not begin application implementation.\"").And.Contain("Not authorized by it: PR 2 and every later pull request, any provider, delivery or application code, a workflow, Docker or Unraid change,"));
            Assert.That(Paragraph("**The starting state** [V]"), Does.Contain("`master` = `origin/master` = `7f17ec33ff226ce15f3bd56ac9182a5e531a2365`").And.Contain("(`06ed0fa7a54985d01b54ce2f51c1926325cc41b6`)")
                .And.Contain("D202 and §HU were the next free decision and record."));
            string[] Controls = Regex.Matches(Record(), @"(?m)^\| (NP\d{2}) \| [^|\n]+ \| \d+ failed[^|\n]* \|$").Select(M => M.Groups[1].Value).ToArray();
            Assert.That(Controls, Is.EqualTo(Enumerable.Range(1, Controls.Length).Select(I => $"NP{I:00}")).And.Length.GreaterThanOrEqualTo(12), "each control seen");
            Assert.That(Context("history/README.md"), Does.Contain("\n| §HU, with the text moved from `../current-state.md` and `../README.md` (the router) on ").And.Contain($"the negative controls NP01 to NP{Controls.Length:00} | `validation/hq_v0.7.0.md` |"));
        }

        [Test]
        public void PR270sCompletion_IsRecorded_WithItsOneDeployment_AndV070IsClosed()
        {
            string Completion = Paragraph("**A. PR #270's completion** [V]");
            Assert.That(Completion, Does.Contain("47 files, 631 lines added and 219 removed, its commits `0e5588f` (the site), `82f80a2` (the records) and the head `c898ea296917e53c26707048c6dd59ee2af2647a` (the tests)")
                .And.Contain("CI #621 (49698453483, `pull_request`, attempt 1,").And.Contain("as `7f17ec33ff226ce15f3bd56ac9182a5e531a2365` (parents `614ea6d` and `c898ea2`), a merge commit whose tree is the head's exactly (`249b921ded7abbc97828fbad3ff964558ac739ad`)")
                .And.Contain("CI #622 (49699956384, `push`, on `7f17ec3`, attempt 1,").And.Contain("Pages run #7 (49699956357, `push`, attempt 1,").And.Contain("`sha256:842770bc8f9b0365aa78abdf1ef2b00b30333229299e7cf6ee2904d64f5ac09b`")
                .And.Contain("the branch held no commit `master` lacked and was deleted locally and remotely").And.Contain("`master`, the one worktree and the stash were kept. Nothing was dispatched or rerun.")
                .And.Contain("release 483757107, Latest, immutable").And.Contain("on `d3a5d872d368756e251253c6e960bdc53133fffb`").And.Contain("`sha256:83a52c568ad840819a3ac30d4a1f6e89dd0d30b3a32af76481f7fa8299274949`"));
            // the live page it names is the repository's (until §IL the present page, since §IL v0.7.0's, which WebsiteTests rebuilds from it)
            byte[] Page = System.Text.Encoding.UTF8.GetBytes(WebsiteTests.PageOfV070());
            Assert.That(Completion, Does.Contain("`index.html` " + Page.Length.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " bytes, SHA-256 `" + Convert.ToHexStringLower(SHA256.HashData(Page)) + "`"));
            Assert.That(PublicationTests.RecordHT(), Does.Contain("to the next record (§HU), with the next work and not in a pull request of their own."), "what §HT owed");
            // every place that called the deployment owed says it is done
            Assert.That(Context("v0.7.0-plan.md"), Does.Contain("Its merge deployed it, and the live site was checked against the merged `site/`, file by file (§HU).").And.Contain("- **Closed:** nothing of G1 to G10 is left (§HU, 2026-12-16)."));
            Assert.That(Context("v0.7.0-candidate-testing.md"), Does.Contain("**the site's part done**: PR #270, approved by the maintainer's instruction of 2026-12-16 (record §HT), deployed by its merge and checked live (record §HU) |").And.Contain("so every gate is closed."));
            Assert.That(Part(Context("v0.7.0-readiness.md"), "The publication"), Does.Contain("its merge deployed it, and the live site was checked (§HU). Nothing of §Left for after the publication is left."));
            // (since §IL the current state and the release procedure call v0.7.1's site deployment owed, to the record after §IL:
            // V071WebsiteTests; what they say of v0.7.0's is read in the lines that name it alone)
            foreach (string Name in new[] { "current-state.md", "v0.7.0-plan.md", "v0.7.0-readiness.md", "v0.7.0-candidate-testing.md", "release-process.md" })
            {
                string Text = Name.StartsWith("v0.7.0", StringComparison.Ordinal) ? Context(Name)
                    : string.Join("\n", Context(Name).Split('\n').Where(L => L.Contains("`v0.7.0`", StringComparison.Ordinal) && !L.Contains("`v0.7.1`", StringComparison.Ordinal)));
                Assert.That(Regex.Matches(Text, @"\bdeployment('s record)?\b[^.;|\n]{0,60}\b(owed|the next record)", Loose).Select(M => M.Value), Is.Empty, Name + " calls the site's deployment owed");
            }
        }

        // ---- the decisions ----

        [Test]
        public void D202_RecordsEachApprovedDecision_InTheInstructionsWords_AndIsIndexed()
        {
            string Text = D202();
            foreach (string Quoted in new[]
            {
                "Shaun has approved the v0.7.1 direction and resolved the material product decisions.",
                "v0.7.1 is the notification infrastructure and Pushover integration release.",
                "Do not implement additional providers. Do not maintain a deferred-provider roadmap. Other notification providers are not planned unless requested by users or explicitly approved by Shaun.",
                "Do not build a large general-purpose framework. Design only what the three supported providers actually require. Future providers should be possible without another substantial monitoring-core rewrite.",
                "Shaun approves a neutral outputTo value: Notifications. Its meaning: Use the notification providers enabled in Campertron's configuration. Preserve existing outputTo values and their current behavior. Do not silently change Email or ntfy delivery. Investigate and document the exact compatibility rules needed for the new value. Monitoring must not silently run with no notification destination.",
                "Shaun explicitly requires reuse of Campertron's existing credential-handling architecture. Do not introduce a new security model.",
                "Do not ask Shaun to reconsider already established credential rules.",
                "Never silently overwrite or reinterpret an existing search configuration.",
                "Do not ship a provider that can only be configured through YAML files. Guided setup remains unchanged.",
                "Do not invent work for v1.1.0.",
                "Each implementation PR must include its own essential regression and security tests. Do not postpone fundamental correctness testing until PR 6.",
                "Keep the release substantially smaller than v0.4.0. Warn if implementation scope grows materially.",
            })
            {
                Assert.That(Text, Does.Contain("\"" + Quoted + "\""), Quoted);
            }
            Assert.That(Regex.Matches(Text, @"(?m)^\((\d+)\) ").Select(M => int.Parse(M.Groups[1].Value)), Is.EqualTo(Enumerable.Range(1, 15)), "its numbered points");
            Assert.That(Text, Does.Contain("Not implemented: configurable priority, emergency priority, repeated emergency alerts, acknowledgment tracking and unrelated Pushover features.").And.Contain("no automated test sends a live notification")
                .And.Contain("**The settings file:** `Pushover.yaml`").And.Contain("Open question #68 is answered.").And.Contain("they are not the maintainer's words").And.Contain("\n**Evidence:**").And.Contain("\n**Stated rationale:**"));
            Assert.That(Text.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            string Index = Context("decisions.md");
            Assert.That(Index, Does.Contain("the current index of the decisions D1 to D212 and").And.Contain("A new decision takes the next free ID, D213").And.Not.Contain("| D213 |"));
            string Row = Index.Split('\n').Single(L => L.StartsWith("| D202 |", StringComparison.Ordinal));
            Assert.That(Row, Does.Contain("| 2026-12-16 | current (PR 2 to PR 6 made, §HV, §HY, §HZ, §IA, §IB; the readiness not begun; amends D129's numbers, D169's order and other providers) |").And.EndWith("[D202](history/decision-log-d181.md#d202) |"));
            foreach (string Amended in new[] { "D68", "D76", "D129", "D169" })
            {
                Assert.That(Index.Split('\n').Single(L => L.StartsWith("| " + Amended + " |", StringComparison.Ordinal)), Does.Contain("D202 ("), Amended + " names what changed it");
            }
        }

        [Test]
        public void TheHistoricalDecisions_AreAsTheyWereWritten()
        {
            // D129 and D169 whole, by their SHA-256 at 7f17ec3: the roadmap's change is D202's and the current documents', never theirs
            Assert.That(Hash(Decision("decision-log-d79.md", "D129")), Is.EqualTo("db9d5a20c5939e7aacee667e9abff6b2ddb1ed5534ca88448c9aad1245769a59"));
            Assert.That(Hash(Decision("decision-log-d132.md", "D169")), Is.EqualTo("18bd9e790f71942b24a915202376e5f01b125da4491e534c8abe9c8799c7b2ca"));
            Assert.That(Hash(Decision("decision-log-d181.md", "D195")), Is.EqualTo("c2e06d41d4e170c8dc5cb08c4cac070329247579e12900ff393e22fb4b152472"));
        }

        // ---- the plan ----

        [Test]
        public void ThePlan_SaysWhoseEachStatementIs_AndQuotesOnlyTheInstruction()
        {
            string Text = Plan();
            Assert.That(Text, Does.StartWith("# `v0.7.1`: the shared notification infrastructure and Pushover, its decisions and its plan (D202)\n\nAuthority: current."));
            Assert.That(Text, Does.Contain("A plan and a scope lock, not an implementation: PR 1, which wrote it, changes no product, test host, project, workflow, Dockerfile, guide, example, README or site file."));
            Assert.That(Text, Does.Contain("- **[D]**: the maintainer's decision, D202,").And.Contain("- **[V]**: verified in the code or by a contained run on `7f17ec3`").And.Contain("- **[P]**: a rule this plan derives from the two."));
            Assert.That(Text.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(Text), Is.LessThan(60_000), "the recommendation for a current document");
            string[] Headings = Regex.Matches(Text, @"(?m)^## (.+)$").Select(M => M.Groups[1].Value).ToArray();
            Assert.That(Headings, Is.EqualTo(new[] { "Where it stands", "The approved decisions (D202)", "Scope", "What exists today", "The shared infrastructure (PR 2)", "Choosing the providers: `outputTo: Notifications` (PR 3)", "Pushover (PR 3)",
                "The credentials", "`Pushover.yaml` and the searches' names", "The interfaces (PR 4)", "Docker and Unraid", "Export, Import and Beam (PR 5)", "What PR 3 leaves for PR 4 and PR 5", "What PR 6 leaves for the readiness", "Compatibility with `v0.7.0` and older", "Tests", "The pull requests, in order", "The release's size",
                "Risks and what stays open", "Rejected alternatives", "Points to confirm before PR 3" }));
            // every approved decision of D202 has its place among the plan's eleven, each the maintainer's
            string[] Decisions = Part(Text, "The approved decisions (D202)").Split('\n').Where(L => Regex.IsMatch(L, @"^\d+\. ")).ToArray();
            Assert.That(Decisions, Has.Length.EqualTo(11).And.All.Contains(" [D]"));
            // what it quotes of the approved decisions is in D202's words
            string Words = D202();
            Assert.That(Decisions.SelectMany(L => Regex.Matches(L, "\"([^\"]+)\"").Select(M => M.Groups[1].Value.TrimEnd('.'))).Where(Q => !Words.Contains(Q, StringComparison.Ordinal)), Is.Empty, "a quotation D202 doesn't have");
            Assert.That(Found(Text), Is.Empty);
            // the points to confirm are rules of the plan's own, each in its section
            string Points = Part(Text, "Points to confirm before PR 3");
            Assert.That(Regex.Matches(Points, @"(?m)^\d\. ").Count, Is.EqualTo(5));
            Assert.That(Part(Text, "Choosing the providers: `outputTo: Notifications` (PR 3)"), Does.Contain("- **Email's own switch** [P]:").And.Contain("- **Never silent** [D]:").And.Contain("- **The existing values don't change** [D]:"));
        }

        [Test]
        public void ThePlansFacts_AreTheCodes()
        {
            string Today = Part(Plan(), "What exists today");
            // (what exists today is what was there before PR 3: the plan says so since §HY) email had no switch of its own; PR 3's is
            // left out of the file while it is off
            Assert.That(Today, Does.StartWith("\nAll [V], as it stood before PR 3 (which changed it as business-rules-settings §53 says)."));
            string Config = Read("CampertronLibrary", "class", "Base", "Config.cs");
            string Email = Regex.Match(Config, @"public class EmailConfig\b.*?\n}", RegexOptions.Singleline).Value, Ntfy = Regex.Match(Config, @"public class NtfyConfig\b.*?\n}", RegexOptions.Singleline).Value;
            Assert.That(Email, Does.Contain("OmitDefaults)]\n    public bool Enabled { get; set; }").And.Contain("OmitNull"), "the plan's precedent, smtpPasswordFile, is left out when it isn't set");
            Assert.That(Ntfy, Does.Contain("public bool Enabled { get; set; }"));
            Assert.That(Today, Does.Contain("for `Email.yaml` has no on or off key"));
            // the files that say for themselves which values of outputTo are the monitoring: until PR 2 (§HV) six more did; since it the one
            // predicate beside the enum, the guided setup's choice between the two methods, and, until PR 3 (§HY), two of the settings transfer
            List<string> Asking = new[] { "CampertronLibrary", "CampertronConsole", "CampertronGUI", "CampertronWeb" }
                .SelectMany(P => Directory.EnumerateFiles(DocumentationTests.Repo(P), "*.cs", SearchOption.AllDirectories)).Where(F => !Regex.IsMatch(F, @"[\\/](bin|obj)[\\/]"))
                .Where(F => File.ReadLines(F).Any(L => Regex.IsMatch(L, @"OutputType\.Email\b.*OutputType\.Ntfy\b"))).Select(F => Path.GetFileName(F)).Order(StringComparer.Ordinal).ToList();
            Assert.That(Asking, Is.EqualTo(new[] { "Config.cs", "GuidedSetup.cs" }));
            Assert.That(Today, Does.Contain("has one answer, `OutputTypes.IsMonitoring`, beside the enum. Until PR 2 six files of `CampertronLibrary` compared the two values for it, each for itself; the settings transfer's two files did until PR 3 (§HY). The GUI's, the web UI's and the console's own code compare them nowhere."));
            Assert.That(Read("CampertronLibrary", "function", "Forms", "GeneralSettingsViewModel.cs"), Does.Contain("send new results with ntfy only (Ntfy.yaml)"));
            Assert.That(Read("CampertronLibrary", "function", "Transfer", "TransferWording.cs"), Does.Contain("This settings package was made by a newer version of Campertron. Update Campertron to read it."));
            Assert.That(Plan(), Does.Contain("\"This settings package was made by a newer version of Campertron. Update Campertron to read it.\""));
            Assert.That(Read("CampertronLibrary", "function", "Forms", "GuidedSetup.cs"), Does.Contain("OutputType.Email => GuidedSetupMethod.Email,").And.Contain("OutputType.Ntfy => GuidedSetupMethod.Ntfy,"), "why the guided setup's reading must learn the new value");
        }

        [Test]
        public void ThePlansSelection_KeepsTheExistingValues_AndNeverMonitorsWithoutADestination()
        {
            string Section = Part(Plan(), "Choosing the providers: `outputTo: Notifications` (PR 3)");
            Dictionary<string, string[]> Rows = Table(Section).ToDictionary(R => R[0], R => R);
            Assert.That(Rows.Keys, Is.EqualTo(new[] { "`Console`, `HtmlFile`", "`Email`", "`Ntfy`", "`Notifications` (new)" }));
            Assert.That(Rows["`Email`"][1..], Is.EqualTo(new[] { "always, required", "when `Ntfy.yaml` is on", "not used", "as today" }));
            Assert.That(Rows["`Ntfy`"][1..], Is.EqualTo(new[] { "not used", "always, required", "not used", "as today" }));
            Assert.That(Rows["`Notifications` (new)"][1..4], Has.All.Contains("has `enabled: true`"));
            Assert.That(Rows["`Notifications` (new)"][4], Is.EqualTo("when none is on; when one that is on can't be used"));
            Assert.That(Section, Does.Contain("the start stops with one error and exit code 1 before any search").And.Contain("It is never written by itself, so every existing `Email.yaml` and the sample keep their bytes").And.Contain("- **Guided setup** [D] keeps its two methods, steps and words."));
        }

        [Test]
        public void ThePlansCredentialsFileAndTransfer_KeepTheEstablishedRules()
        {
            string Credentials = Part(Plan(), "The credentials"), File_ = Part(Plan(), "`Pushover.yaml` and the searches' names"), Transfer = Part(Plan(), "Export, Import and Beam (PR 5)"), Api = Part(Plan(), "Pushover (PR 3)");
            Assert.That(Credentials, Does.Contain("- **No fallback** [D]:").And.Contain("- **Masked** [D] in every interface;").And.Contain("is said as Yes or No only (ER-53)").And.Contain("- **Redacted** [D]:").And.Contain("nothing new is invented [D]"));
            Assert.That(Table(Credentials).Select(R => R[0]), Is.EqualTo(new[] { "1. A file", "2. A variable", "3. `Pushover.yaml`" }), "the SMTP password's order (ER-33)");
            Assert.That(Api, Does.Contain("- **Not sent** [D]: a priority, a retry, an expiry, a sound, a device, a callback or a receipt.").And.Contain("never `api.pushover.net`").And.Contain("each verified again during PR 3 [D]"));
            Assert.That(File_, Does.Contain("Campertron renames, moves and changes nothing by itself").And.Contain("It is never opened, edited, saved, replaced or imported over as Pushover's settings").And.Contain("| The monitoring's start | Goes on, the search searched as before, in every `outputTo` (D203,"));
            Assert.That(Transfer, Does.Contain("- **Format 1 stays what it is** [D]:").And.Contain("- **Older versions refuse format 2 safely** [V]:").And.Contain("- **Nothing left out silently** [D]:").And.Contain("encrypted only, read once").And.Contain("Beam's protocol 1 stays"));
            Assert.That(Part(Plan(), "Docker and Unraid"), Does.Contain("- **No change of the image's build, ports, arguments or volumes, and none of the Unraid template** [D]:"));
        }

        [Test]
        public void ThePlansSixPullRequests_AreInOrder_EachLocked_AndNoneCombined()
        {
            string Section = Part(Plan(), "The pull requests, in order");
            List<string[]> Rows = Table(Section);
            Assert.That(Rows.Select(R => R[0]), Is.EqualTo(Enumerable.Range(1, 6).Select(I => "PR " + I)));
            Assert.That(Rows.Select(R => R[2]), Has.All.Not.Empty);
            foreach ((int At, string Says) in new[] { (0, "Documents and tests only"), (1, "No behavior a user can see;"), (2, "no editor yet"), (3, "Guided setup unchanged; no transfer change"), (4, "format 1, the cryptography and Beam's protocol unchanged"), (5, "Documents, examples, screenshots, tests;") })
            {
                Assert.That(Rows[At][2], Does.Contain(Says), Rows[At][0]);
            }
            Assert.That(Section, Does.Contain("None is combined with another without an explicit approval [D], and each ends in a stop for Microsoft 365 Copilot's review.").And.Contain("No candidate is made from such a `master`"));
            // (until §IF "the release's readiness, which is a step of its own (D206)"; since §IF the readiness documents are made, and
            // the final review, the candidate and every later gate are not; from §IG, which records candidate #272 and the YamlDotNet fix that
            // supersedes it, a new candidate and every later gate are not; since §IH, which records candidate #274's acceptance, the curated notes' fragment
            // and every later gate were not until §II; since §II, which records the notes (D210), the pre-tag dry run and every later gate are not)
            // (from §II until §IJ "Not made: the pre-tag dry run, the tag and the publication, and every later gate"; from §IJ until §IK the publication made and G10 not begun, its next step the README's edits; since §IK the README's edits made and the site's update not begun: V071ReadmeTests; since §IL the site's update in PR #288: V071WebsiteTests)
            Assert.That(Part(Plan(), "Where it stands"), Does.Contain("- **The publication** (§IJ): the pre-tag dry run #275 on `5594ee5`").And.Contain("- **The site** (§IL, PR #288): its update (G10's site part), with its own approval:"));
        }

        // ---- the roadmap ----

        // D202's order; since D211 (§IN) `v0.7.2` stands after `v0.7.1` in the current documents, and D202's record and #68's answer stay as written
        private static readonly string[] Order = { "`v0.7.1`", "`v0.8.0`", "`v0.9.0`", "`v0.10.0`", "`v1.0.0`", "`v1.1.0`", "`v1.2.0`", "`v1.3.0`" };

        [Test]
        public void TheRoadmap_IsTheSameOrder_InThePlansFile_TheCurrentState_TheDecisionAndTheAnswer()
        {
            string Plans = Context("roadmap-plans.md"), Section = Part(Plans, "The order after `v0.7.0`"), Boundaries = Part(Current(), "Roadmap boundaries");
            List<string[]> Rows = Table(Section);
            Assert.That(Rows.Select(R => R[0]), Is.EqualTo(new[] { Order[0], "`v0.7.2`" }.Concat(Order.Skip(1))));
            Assert.That(Rows.Select(R => R[1]), Is.EqualTo(new[] { "Shared notification infrastructure and Pushover", "Notifications to OpenClaw and to a generic webhook", "Installer and distribution foundations", "Operational resilience", "Stabilization and formal 1.0 readiness", "The stable milestone", "Unassigned",
                "Date-picker controls and, potentially, ConsoleCalendarGenerator's integration", "Updates and Distribution Management" }));
            foreach (string[] Places in new[]
            {
                new[] { "  `v0.7.0` Desktop-managed Web interface", "  `v0.7.1` Shared notification infrastructure and Pushover", "  `v0.7.2` Notifications to OpenClaw and to a generic webhook", "  `v0.8.0` Installer and distribution foundations", "  `v0.9.0` Operational resilience", "  `v0.10.0` Stabilization and formal 1.0 readiness",
                    "`v1.0.0` the stable milestone", "`v1.1.0` unassigned, and no work is invented for it", "`v1.2.0` date-picker controls", "`v1.3.0` Updates and Distribution Management (checks only with consent)" },
            })
            {
                Assert.That(Places.Select(P => Boundaries.IndexOf(P, StringComparison.Ordinal)), Is.Ordered.And.All.GreaterThan(0), "the current state's order");
            }
            foreach ((string Name, string Text) in new[] { ("D202", Regex.Match(D202(), @"(?m)^\(11\) [^\n]*").Value), ("#68's answer", Regex.Match(Context("history/open-questions.md"), @"\n### #68\n([^\n]*)").Groups[1].Value) })
            {
                Assert.That(Order.Select(V => Text.IndexOf(V, StringComparison.Ordinal)), Is.Ordered.And.All.GreaterThan(0), Name);
            }
            Assert.That(Part(Plans, "`v1.1.0`: unassigned"), Does.Contain("D202 gives this version no work, and none is invented for it."));
            foreach ((string Name, string Text) in new[] { ("the current state", Current()), ("the plans", Plans), ("the router", Context("README.md")), ("the routes", Context("task-routing.md")), ("the settings' rules", Context("business-rules-settings.md")), ("§HU", Stated()) })
            {
                Assert.That(Found(Text), Is.Empty, Name);
            }
        }

        [Test]
        public void D129sRules_FollowTheirSectionsToTheNewNumbers_Unchanged()
        {
            string Plans = Context("roadmap-plans.md"), Calendar = Part(Plans, "`v1.2.0` calendar and date-selection improvements"), Updates = Part(Plans, "`v1.3.0` Updates and Distribution Management");
            Assert.That(Calendar, Does.Contain("only after its 2.0 package is published and verified").And.Contain("for redirected output, narrow terminals and terminal capabilities it does not support").And.Contain("never modified by Campertron's work")
                .And.Contain("when ConsoleCalendarGenerator is not integration-ready as `v1.2.0` begins, its integration moves to `v1.3.0`; the desktop GUI's and the web UI's calendar work does not move with it"));
            Assert.That(Updates, Does.Contain("automatic checking is disabled unless the user explicitly enabled it or a remembered opt-in exists (the `v0.8.0` installer's preference, above). No background network check without consent.")
                .And.Contain("the container never updates itself").And.Contain("automatic downloading and automatic installation stay separate explicit opt-ins").And.Contain("`v0.10.0`'s upgrade and rollback validation"));
            Assert.That(Part(Plans, "`v0.8.0` installer design: the update-check preference"), Does.Contain("the updates themselves are `v1.3.0`'s (below; `v1.2.0`'s until D202)."));
            Assert.That(Plans, Does.Not.Contain("\n## `v1.1.0` calendar").And.Not.Contain("\n## `v1.2.0` Updates"));
        }

        [Test]
        public void OpenQuestion68_IsAnswered_ItsRecordMovedUnchanged()
        {
            string Open = Context("open-questions.md"), Closed = Context("history/open-questions.md");
            Assert.That(Open.Split('\n').Single(L => L.StartsWith("| #68 |", StringComparison.Ordinal)), Does.Contain("| answered by D202 (2026-12-16, §HU):").And.Contain(" | no | D129, D169, D202 | [#68](history/open-questions.md#68) |"));
            Assert.That(Open, Does.Not.Contain("\n### #68\n").And.Contain("## Recorded by `v0.7.0`'s readiness (2026-12-14, §HM)\n\nClosed or answered questions of this group: #68 (`history/open-questions.md`)."));
            string Entry = Closed[Closed.IndexOf("\n### #68\n", StringComparison.Ordinal)..];
            Assert.That(Entry, Does.Contain("**Answered by D202 (2026-12-16 UTC,").And.Contain("Pushover is the only new provider, and no other is planned unless users request it or the maintainer explicitly approves it."));
            string Original = Entry[Entry.IndexOf("Which roadmap after `v0.7.0` is current? **Open;", StringComparison.Ordinal)..];
            Assert.That(Hash(Original.TrimEnd('\n') + "\n"), Is.EqualTo("b10edda153c58b12ab9ccdb3447b1377ca14cf14da52191dcdff32a62fa1c99e"), "the original record, byte for byte");
            Assert.That(Context("history/README.md"), Does.Contain("| Open question #68, answered by D202 |").And.Contain("`b10edda153c58b12ab9ccdb3447b1377ca14cf14da52191dcdff32a62fa1c99e`"));
            Assert.That(Part(Context("v0.7.0-readiness.md"), "The publication"), Does.Contain("- **Since answered** (D202, §HU, 2026-12-16): open question #68"));
        }

        // ---- the current state ----

        [Test]
        public void TheCurrentState_NamedV071_AuthorizedPR1Alone_AndGrantedNoGatedStep()
        {
            // (as the current state said it from §HU until §HV, which moved each line it rewrote; V071InfrastructureTests reads it since)
            string Now = PublicationTests.MovedHV("The top: Last verified") + "\n" + PublicationTests.MovedHV("Repository: `master`") + "\n" + PublicationTests.MovedHV("Repository: the validation baseline");
            string Position = Part(Current(), "Roadmap position") + "\n" + PublicationTests.MovedHV("Roadmap position: `v0.7.1`") + "\n" + PublicationTests.MovedHV("Roadmap position: authorized now, not authorized and what is next");
            string Was = PublicationTests.MovedHV("Roadmap position: authorized now, not authorized and what is next");
            Assert.That(Now, Does.Contain("Last verified: 2026-12-16 UTC (after `v0.7.1`'s PR 1, its decisions and plan, §HU;").And.Contain("the site's update (§HT) and `v0.7.1`'s decisions and plan (§HU): documents, tests and the site only."));
            Assert.That(PublicationTests.ChangesSinceV070UntilIJ() + PublicationTests.MovedHV("§Changes on `master` since `v0.7.0`: the merges"), Does.Contain("- **`v0.7.1`'s PR 1: its decisions, the roadmap after `v0.7.0` and its plan (D202; no product code):** PR #271; §HU.\n")
                .And.Contain("PR #270's merge, its post-merge CI #622 and the site's deployment are recorded in §HU; PR #271's merge is owed to the next record."));
            Assert.That(Position, Does.Contain("**Its gates G1 to G10 are done**").And.Contain("PR 1, the decisions, the plan and the records, is PR #271. Nothing of it is implemented."));
            Assert.That(Was.Split('\n').Single(L => L.StartsWith("- Authorized now", StringComparison.Ordinal)), Is.EqualTo(
                "- Authorized now (the maintainer's approval, by the instruction of 2026-12-16 UTC, after Microsoft 365 Copilot's review of the read-only audit): `v0.7.1`'s PR 1, its decisions, the roadmap's reconciliation, its plan and their records (D202, §HU), its pull request and its merge; then stop for Microsoft 365 Copilot's review."));
            string NotAuthorized = Was.Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal));
            foreach (string Closed in new[] { "`v0.7.1`'s PR 2 and every later one", "any product code", "a rerun", "another dispatch", "publication recovery", "a replaced asset", "a moved or recreated tag", "a candidate, another version", "a change of published notes",
                "a workflow change", "a site change", "a change of the container, of `campertron-unraid`, its template or the listing", "a hosted setting or ruleset", "installer work", "any later version's work and an announcement" })
            {
                Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
            }
            Assert.That(Position, Does.Contain("- Next: Microsoft 365 Copilot's review of PR 1's report and of the plan (`v0.7.1-plan.md` §Points to confirm before PR 3), then the maintainer's approval of PR 2, the shared infrastructure."));
            Assert.That(Regex.Matches(Position, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap grants no gated step");
            Assert.That(V070PublicationTests.Claims(Current()).Concat(V070PublicationTests.Claims(Stated())).Concat(V070PublicationTests.Claims(Plan())), Is.Empty);
            Match Baseline = Regex.Match(Now, @"- The \.NET validation baseline since §HU: ([\d,]+) tests \(([\d,]+) unit, ([\d,]+) GUI, ([\d,]+) web;");
            Assert.That(Baseline.Success, Is.True);
            Assert.That(Context("test-coverage.md"), Does.Contain("counted the same way: " + Baseline.Groups[2].Value + ", " + Baseline.Groups[3].Value + " and " + Baseline.Groups[4].Value + " cases in 244, 52 and 69 classes; 17 new test methods (26 cases)"), "test-coverage's account of §HU");
        }

        [Test]
        public void NothingOfPushover_IsOnTheSite_OrInTheNotesOfAVersion_UntilThePublication()
        {
            // until PR 3 (§HY) the word was in no file of the library either, until PR 4 (§HZ) in no interface and no guide, until PR 6
            // (§IB) in no container, example, README or other guide; the site names it only once v0.7.1 is published (D87): until §IL,
            // the site's update for the published v0.7.1, in no file of site/, since §IL in its page alone (V071WebsiteTests), whose
            // former text WebsiteTests rebuilds and which named neither
            string[] Roots = { "site" };
            var Files = Roots.SelectMany(R => Directory.EnumerateFiles(DocumentationTests.Repo(R), "*", SearchOption.AllDirectories)).Where(F => !Regex.IsMatch(F, @"[\\/](bin|obj)[\\/]"))
                .Where(F => Regex.IsMatch(Path.GetExtension(F), @"^\.(cs|csproj|axaml|cshtml|css|js|html|md|yaml|yml|txt|json|xml)$") || Path.GetFileName(F) == "Dockerfile")
                .ToList();
            List<string> Texts = Files.Where(F => Path.GetFileName(F) != "index.html").Select(File.ReadAllText).Append(WebsiteTests.PageOfV070()).ToList();
            // (the published notes of v0.2.0 and v0.3.0 name it as not available, and stay as they are)
            Assert.That(Files, Has.Count.GreaterThan(1));
            Assert.That(Texts.Where(T => T.Contains("pushover", StringComparison.OrdinalIgnoreCase)), Is.Empty);
            Assert.That(Texts.Where(T => Regex.IsMatch(T, @"outputTo: Notifications|\b0\.7\.1\b")), Is.Empty);
            // no notes of a version that isn't made: until §II none; since §II its curated fragment alone, before its publication (D210)
            V071CuratedNotesTests.OnlyItsFragment();
        }

        // ---- the labels and the core ----

        [Test]
        public void TheLabelsAndTheRoutes_NameRecordHUAndD202_AndTheCoreKeepsItsHeadroom()
        {
            Assert.That(Context("README.md"), Does.Contain("decisions D213, technical debt TD-101, open questions #69, validation records §IQ, §IR and so on").And.Contain("(the index of D1 to D212 and R1 to R8;")
                .And.Contain("\n| `v0.7.1`, the shared notification infrastructure and Pushover (D202 to D206; published; PR 1, its decisions and plan; PR 2, the shared infrastructure; PR 3, Pushover in the library; PR 4, the interfaces; PR 5, Export, Import and Beam; PR 6, the user documentation):"));
            Assert.That(Context("history/README.md"), Does.Contain("§BA to §IP in `validation/`").And.Contain("A new record takes the next free label: §IQ, §IR and so on; D213; R9; TD-101; #69; ER-57; business rule §57."));
            string Route = Context("task-routing.md").Split('\n').Single(L => L.StartsWith("| `v0.7.1`: the shared notification infrastructure and Pushover", StringComparison.Ordinal));
            // (current-state's §Roadmap position alone until §IJ; since §IJ §Latest release too)
            Assert.That(Route, Does.Contain("| `v0.7.1-plan.md` (complete); current-state (§Latest release, §Roadmap position);").And.Contain("ER-33, ER-34,").And.Contain("ER-46, ER-47,"));
            Assert.That(Context("maintainer-procedures.md"), Does.Contain("with the next free label, §IQ or later"));
            // the instructions gain nothing from a plan; since §II ER-25's index line names the fragment's exception (D210), and only it
            Assert.That(Read("CLAUDE.md").Split('\n').Where(L => L.Contains("v0.7.1", StringComparison.Ordinal)), Is.EqualTo(new[] { V071CuratedNotesTests.Er25Line }));
            Assert.That(Read("CLAUDE.md"), Does.Not.Contain("D202"));
            int Core = Read("CLAUDE.md").Length + Context("README.md").Length + Current().Length;
            Assert.That(Core, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Match Sizes = Regex.Match(Written(), @"has ([\d,]+) characters, ([\d,]+) before: ([\d,]+) below the tests' cap of 126,000 and ([\d,]+) below the policy's limit of 140,000\.");
            Assert.That(Sizes.Success, Is.True);
            int[] Numbers = Sizes.Groups.Cast<Group>().Skip(1).Select(G => int.Parse(G.Value.Replace(",", ""))).ToArray();
            Assert.That(new[] { Numbers[0] + Numbers[2], Numbers[0] + Numbers[3] }, Is.EqualTo(new[] { 126_000, 140_000 }), "the record's numbers agree");
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record()), Is.EqualTo(12), "§HU holds nine blocks of the current state and three of the router");
            Assert.That(PublicationTests.MovedHU("The router's maintenance: the next labels"), Does.Contain("validation records §HU, §HV and so on (in `history/validation/hq_v0.7.0.md`,"));
        }
    }
}
