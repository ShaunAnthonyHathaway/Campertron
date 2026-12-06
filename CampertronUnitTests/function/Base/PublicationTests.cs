using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // v0.4.0's publication and the documents after it (D169, record §FM): the README names the published release with its
    // stable links and the published image; nothing a user reads claims a signature, a notarization or a person's test on macOS;
    // MX18b's deleted and reconstructed evidence stays internal history; the roadmap after v0.4.0 is D169's, in order, with the
    // public announcement given no version; the current state, the release index, the release history and the record give one
    // published identity; the site stays version-free and its update separately gated.
    // Read-only on the repository; nothing is run, fetched or written.
    public class PublicationTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        private const string Repository = "https://github.com/ShaunAnthonyHathaway/Campertron";

        // the published identity, as the hosted state gave it after Release run #210 (record §FM)
        private const string TagObject = "e10f7a4ab0bfd51e704573657265748923567d48";
        private const string Commit = "5b501fefc2034246df3c53c0d1c34416a358330f";
        private const string Tree = "a945701cc865eec35c7de2540d62d6c700a06519";
        private const string ReleaseId = "470360623";
        private const string RunId = "47525616394";
        private const string Body = "50dd7cdc17809bbb69ff8f650a6b5e451c5c88b70c83a43012791b7be6625000";
        private const string Image = "sha256:265561475fba9bf6e3dd93a8e0ac29a75e52f3a3f718e8c5cfd5b813e356a397";

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Current() => Read("docs", "ai-context", "current-state.md");

        // the text of a second-level section of a document, without its heading
        private static string Section(string Document, string Heading)
        {
            Match Found = Regex.Match(Document + "\n## ", "\n## " + Regex.Escape(Heading) + "\n(.*?)(?=\n## )", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, "the section \"" + Heading + "\" exists");
            return Found.Groups[1].Value;
        }

        // the record of the publication: from its heading to the next record's, or to the end of its file
        private static string Record()
        {
            string File_ = Read("docs", "ai-context", "history", "validation", "fk_v0.4.0.md");
            Match Found = Regex.Match(File_, @"\n### FM\. [^\n]*\n(.*?)(?=\n### [A-Z]{2}\. |$)", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, "the record §FM exists");
            return Found.Groups[1].Value;
        }

        // v0.4.0's entry in the release history (the entries before it are older records, not this change's)
        private static string ReleaseEntry()
        {
            string History = Read("docs", "ai-context", "history", "releases.md");
            Match Entry = Regex.Match(History, @"\n\*\*`v0\.4\.0`, published 2026-12-05 13:48:58 UTC\*\*[^\n]*\n(.*?)(?=\n\*\*`v|$)", RegexOptions.Singleline);
            Assert.That(Entry.Success, Is.True, "the release history has v0.4.0's entry");
            return Entry.Groups[1].Value;
        }

        // what a user reads: the README, the guides, the examples (every text file), the published notes' fragment and, since
        // D179 (§FX), the next release's curated fragment
        private static List<(string Name, string Text)> UserTexts()
        {
            string Root = DocumentationTests.RepositoryRoot();
            var Files = new List<string> { DocumentationTests.Repo("README.md"), DocumentationTests.Repo(".github", "release-notes", "v0.4.0.md"),
                DocumentationTests.Repo(".github", "release-notes", "v0.5.0.md") };
            Files.AddRange(Directory.GetFiles(DocumentationTests.Repo("docs"), "*.md", SearchOption.TopDirectoryOnly));
            Files.AddRange(Directory.GetFiles(DocumentationTests.Repo("examples"), "*", SearchOption.AllDirectories).Where(F => !F.EndsWith(".png", StringComparison.Ordinal)));
            return Files.OrderBy(F => F, StringComparer.Ordinal)
                .Select(F => (Path.GetRelativePath(Root, F).Replace('\\', '/'), File.ReadAllText(F).Replace("\r\n", "\n"))).ToList();
        }

        // the site's text files, as they are on master (its deployment is separately approved, D87, D170)
        private static List<(string Name, string Text)> SiteTexts()
        {
            string Root = DocumentationTests.RepositoryRoot();
            string[] Kinds = { ".html", ".css", ".js", ".md", ".txt", ".xml", ".json", ".svg", ".webmanifest" };
            return Directory.GetFiles(DocumentationTests.Repo("site"), "*", SearchOption.AllDirectories)
                .Where(F => Kinds.Contains(Path.GetExtension(F)) || Path.GetFileName(F) == "CNAME").OrderBy(F => F, StringComparer.Ordinal)
                .Select(F => (Path.GetRelativePath(Root, F).Replace('\\', '/'), File.ReadAllText(F))).ToList();
        }

        private static List<string> Matches(IEnumerable<(string Name, string Text)> Texts, string Pattern, RegexOptions Options = Loose) =>
            Texts.SelectMany(T => Regex.Matches(T.Text, Pattern, Options).Select(M => T.Name + ": " + M.Value)).ToList();

        // ---- the README and the guides ----

        [Test]
        public void TheReadme_NamesThePublishedReleaseAsCurrent_WithStableLinks()
        {
            string Readme = Read("README.md");
            Assert.That(Readme, Does.Contain("[Campertron 0.4.0](" + Repository + "/releases/tag/v0.4.0)"), "the current release, by its tag's release page");
            Assert.That(Readme, Does.Contain("[latest release](" + Repository + "/releases/latest)"), "the download goes to the Releases page's latest release");
            // the note of the time before the publication is gone, and no earlier version is named as current or as the latest
            Assert.That(Regex.Matches(Readme, @"being prepared as version|Until 0\.4\.0 is released|\bis 0\.3\.0\b|/(blob|tree)/v0\.[0-3]\.\d|releases/tag/v0\.[0-3]\.\d|(?<![\d.])v?0\.[0-3]\.\d\b(?!\.\d)", Loose)
                .Select(M => M.Value), Is.Empty, "the README names no earlier version");
            Assert.That(Regex.IsMatch("the latest release is 0.3.0", @"(?<![\d.])v?0\.[0-3]\.\d\b(?!\.\d)"), Is.True);
            Assert.That(Regex.IsMatch("http://127.0.0.1:8790", @"(?<![\d.])v?0\.[0-3]\.\d\b(?!\.\d)"), Is.False, "an address is no version");
            // every link to a release is a stable one: the latest release or the published version's own page, never an asset's
            // download address, a workflow run, an artifact or a dry run's version
            List<string> Unstable = Matches(UserTexts(), @"releases/download/|/actions/runs/|/artifacts/\d|0\.0\.0-dryrun|\bdryrun\b");
            Assert.That(Unstable, Is.Empty, string.Join("\n", Unstable));
            List<string> Releases = Matches(UserTexts(), Regex.Escape(Repository) + @"/releases[^)\s`""]*");
            Assert.That(Releases.Select(R => R.Substring(R.IndexOf(": ", StringComparison.Ordinal) + 2)).Distinct(),
                Is.SubsetOf(new[] { Repository + "/releases/latest", Repository + "/releases/tag/v0.4.0" }), string.Join("\n", Releases));
        }

        [Test]
        public void TheContainerReferences_AreThePublishedPackage_WithThePublishedTagOrThePlaceholder()
        {
            List<string> References = Matches(UserTexts(), @"ghcr\.io/[^\s`""')]+");
            Assert.That(References, Is.Not.Empty);
            List<string> Other = References.Where(R => !Regex.IsMatch(R, @": ghcr\.io/shaunanthonyhathaway/campertronconsole(:(0\.4\.0|<version>))?$")).ToList();
            Assert.That(Other, Is.Empty, "only the supported package, with the published version or the placeholder:\n" + string.Join("\n", Other));
            Assert.That(Read("README.md"), Does.Contain("ghcr.io/shaunanthonyhathaway/campertronconsole:0.4.0 --web"), "the README's command uses the published tag");
            Assert.That(Read("docs", "docker.md"), Does.Contain("replace `<version>` with a published version, such as `0.4.0`"));
        }

        // claims of a signature, a notarization or a person's test on macOS; a sentence that denies one is no claim
        internal static readonly (string Claim, string Pattern)[] Unearned =
        {
            ("a program is signed", @"\b(is|are|was|were|been) (code-)?signed\b|\bsigned (by|with) (a|an|the|our)\b|\bAuthenticode\b"),
            ("a program is notarized", @"\bnotari[sz]ed\b"),
            ("a person tested on macOS", @"\bmacOS\b[^.]*\b(tested|tried|checked|used) (by (a person|hand|the maintainer|us)|personally|in person)\b|\b(personally|by hand|in person)\b[^.]*\bmacOS\b|\bmacOS\b[^.]*\bpersonal(ly)? test"),
        };

        [Test]
        public void NothingAUserReads_ClaimsASignatureANotarizationOrAPersonsMacOSTest()
        {
            var Found = new List<string>();
            foreach ((string Name, string Text) in UserTexts().Concat(SiteTexts()))
            {
                foreach ((string Claim, string Pattern) in Unearned)
                {
                    Found.AddRange(DocumentationTests.Claims(Text, Pattern).Select(S => Name + ": " + Claim + ": " + S));
                }
            }
            Assert.That(Found, Is.Empty, string.Join("\n", Found));
            // the limitation itself is said
            Assert.That(Read("README.md"), Does.Contain("aren't code-signed").And.Contain("aren't notarized"));
            // the checks see each claim when it is made
            (string Sentence, int Claim)[] Tampered = { ("The programs are code-signed.", 0), ("The macOS programs are notarized.", 1), ("Beam was tested by hand on macOS.", 2) };
            foreach ((string Sentence, int Claim) in Tampered)
            {
                Assert.That(DocumentationTests.Claims(Sentence, Unearned[Claim].Pattern), Is.Not.Empty, "seen: " + Sentence);
            }
        }

        private const string InternalEvidenceHistory = @"\bMX\d{2}[a-z]?\b|\bdeleted in error\b|\breconstruct\w*|\braw evidence\b|\bevidence (was|were) (deleted|lost|removed)\b";

        [Test]
        public void TheInternalEvidenceHistory_StaysOutOfWhatUsersRead()
        {
            List<string> Found = Matches(UserTexts().Concat(SiteTexts()), InternalEvidenceHistory);
            Found.AddRange(Matches(new[] { ("docs/ai-context/v0.4.0-documentation.md §Website", Section(Read("docs", "ai-context", "v0.4.0-documentation.md"), "Website")) }, InternalEvidenceHistory));
            Assert.That(Found, Is.Empty, string.Join("\n", Found));
            // the internal record keeps the accurate disclosure
            Assert.That(Read("docs", "ai-context", "history", "validation", "fk_v0.4.0.md"), Does.Contain("MX18b"));
            Assert.That(Regex.IsMatch("MX18b's raw evidence was deleted in error.", InternalEvidenceHistory, Loose), Is.True);
        }

        // ---- the roadmap after v0.4.0 (D169) ----

        private static readonly string[] Roadmap =
        {
            "`v0.5.0` Search Correctness and Efficiency", "`v0.6.0` Parity Sync", "`v0.7.0` Desktop-managed Web interface",
            "`v0.8.0` Installer and distribution foundations", "`v0.9.0` Operational resilience", "Unraid Community Applications",
            "`v0.10.0` Stabilization and formal 1.0 readiness", "`v1.0.0` the stable milestone",
        };

        [Test]
        public void TheRoadmapAfter0_4_0_IsD169s_InOrder_WithTheAnnouncementUnassigned()
        {
            string Boundaries = Section(Current(), "Roadmap boundaries");
            int Last = -1;
            foreach (string Item in Roadmap)
            {
                int At = Boundaries.IndexOf(Item, Last + 1, StringComparison.Ordinal);
                Assert.That(At, Is.GreaterThan(Last), Item + " follows the item before it");
                Last = At;
            }
            Assert.That(Boundaries, Does.Contain("`v0.4.0` application parity and settings mobility").And.Contain("**PUBLISHED**"));
            // the versions the earlier roadmap gave these items are not kept beside the new ones
            Assert.That(Regex.Matches(Boundaries, @"`v0\.6\.0` other notification providers|`v0\.7\.0` installers|`v0\.8\.0` operational resilience|`v0\.9\.0` stabilization|`v0\.6` line")
                .Select(M => M.Value), Is.Empty);
            // nothing dropped silently: the providers the earlier v0.6.0 held have no version, and the public announcement
            // none either; each in its own sentence (a later sentence on the same line is not its)
            foreach (string Subject in new[] { "other notification providers", "public announcement" })
            {
                List<string> Said = DocumentationTests.Sentences(Boundaries).Where(S => S.Contains(Subject, StringComparison.OrdinalIgnoreCase)).ToList();
                Assert.That(Said.Any(S => Regex.IsMatch(S, @"\bno version assigned\b", Loose)), Is.True, Subject + ": its own sentence says it has no version:\n" + string.Join("\n", Said));
            }
            Assert.That(DocumentationTests.Sentences("Other notification providers (Gotify): `v0.6.0`. Later, with no version assigned: HTTPS.")
                .Where(S => S.Contains("other notification providers", StringComparison.OrdinalIgnoreCase)).Any(S => Regex.IsMatch(S, @"\bno version assigned\b", Loose)), Is.False, "a later sentence is not the providers'");
            // and the announcement is v1.0.0's by no sentence
            string Announced = @"\bannouncement\b[^.]*\b(at|in|with|for) `?v1\.0\.0\b|`?v1\.0\.0`?[^.]*\b(with|and|includes?) the (public )?announcement\b";
            foreach ((string Name, string Text) in new[] { ("current-state.md §Roadmap boundaries", Boundaries), ("roadmap-plans.md", Read("docs", "ai-context", "roadmap-plans.md")) })
            {
                Assert.That(DocumentationTests.Claims(Text, Announced), Is.Empty, Name + " gives the announcement to v1.0.0");
            }
            Assert.That(DocumentationTests.Claims("The public announcement is at `v1.0.0`.", Announced), Is.Not.Empty);
            // the plans' file holds the two new versions' scopes
            string Plans = Read("docs", "ai-context", "roadmap-plans.md");
            foreach (string Heading in new[] { "## `v0.6.0` Parity Sync", "## `v0.7.0` Desktop-managed Web interface", "## `v0.8.0` installer design: the update-check preference" })
            {
                Assert.That(Plans, Does.Contain("\n" + Heading + "\n"), Heading);
            }
            Assert.That(Section(Plans, "`v0.7.0` Desktop-managed Web interface"), Does.Contain("`--web`"), "the explicit web start is kept");
        }

        // ---- the published identity, in every record ----

        [Test]
        public void ThePublishedIdentity_IsTheSameInTheCurrentStateTheIndexTheHistoryAndTheRecord()
        {
            string Latest = Section(Current(), "Latest release");
            foreach (string Value in new[] { "`v0.4.0`, Latest and immutable", TagObject, Commit, Tree, "GitHub release " + ReleaseId, RunId, Body, Image })
            {
                Assert.That(Latest, Does.Contain(Value), "current-state.md §Latest release gives " + Value);
            }
            Assert.That(Current(), Does.Not.Contain("`v0.3.0`, Latest"), "v0.3.0 is no longer Latest");
            string Index = Section(Read("docs", "ai-context", "history", "README.md"), "Release index");
            Match Row = Regex.Match(Index, @"^\| `v0\.4\.0` \|[^\n]*$", RegexOptions.Multiline);
            Assert.That(Row.Success, Is.True, "the release index has v0.4.0's row");
            foreach (string Value in new[] { "2026-12-05 13:48:58", "`" + TagObject[..8] + "` → `" + Commit[..7] + "`", "| " + RunId + " |", "| " + ReleaseId + " |", "§FM" })
            {
                Assert.That(Row.Value, Does.Contain(Value), "the release index's row gives " + Value);
            }
            string Entry = ReleaseEntry();
            string Record_ = Record();
            foreach (string Value in new[] { TagObject, Commit, Tree, ReleaseId, RunId, Body, Image })
            {
                Assert.That(Entry, Does.Contain(Value), "the release history gives " + Value);
                Assert.That(Record_, Does.Contain(Value), "§FM gives " + Value);
            }
            // the record says what did not happen
            Assert.That(Record_, Does.Contain("no rerun").And.Contain("MX18b"));
        }

        // ---- the website ----

        [Test]
        public void TheSite_NamesOnlyThePublishedRelease_AndNoSiteWorkIsAuthorizedNow()
        {
            // D170: the site names the current published release and no other version (an address such as 127.0.0.1 is none);
            // WebsiteTests reads where it names it
            List<string> Versions = Matches(SiteTexts().Select(T => (T.Name, Regex.Replace(T.Text, @"\b\d{1,3}(\.\d{1,3}){3}\b", " "))), @"\bv?\d+\.\d+\.\d+\b|\bversion \d", Loose);
            Assert.That(Versions.Where(V => !V.EndsWith(": 0.4.0", StringComparison.Ordinal) && !V.EndsWith(": v0.4.0", StringComparison.Ordinal)), Is.Empty,
                "the site names no version but 0.4.0 (D170):\n" + string.Join("\n", Versions));
            Assert.That(Versions, Is.Not.Empty, "the site names the current release");
            string Position = Section(Current(), "Roadmap position");
            //(its continuation lines too: since D178 the bullet is two lines, each under the core's 1,000 characters)
            Match Authorized = Regex.Match(Position, @"^- Authorized now \([^\n]*(?:\n  [^\n]*)*", RegexOptions.Multiline);
            Assert.That(Authorized.Success, Is.True);
            // since §FX the one thing authorized is D179's records and notes pull request (before it TD-86's correction and one new
            // candidate, §FW; D178's, TD-85's, §FV; D177's, TD-84's, §FU); candidates #217 (D176, §FT) and #219 (§FV) are rejected,
            // Release dry run #221 is no candidate (§FW) and candidate #223 is accepted without the personal tests (D179, §FX); PR 1
            // to PR 5 are complete, the site's update and its one deployment done (§FO)
            Assert.That(Authorized.Value, Does.Contain("D179's records and notes only (§FX): PR #224, with its checks, merge, post-merge check and cleanup")
                .And.Contain("#217 and #219 are never tagged or published, and #221 is never rerun").And.Not.Contain("Pages deployment").And.Not.Contain("PR 5 only")
                .And.Not.Contain("replacement candidate"), "the records and the notes only; no candidate, no site work, no deployment");
            // a final tag, a final release, a publication, GHCR's tags, Latest, a rerun, a deployment, a site change, an announcement
            // and what is deferred are not
            string Refused = DocumentationTests.Sentences(Authorized.Value).Single(S => S.StartsWith("A pre-tag dry run, a final tag, a final release", StringComparison.Ordinal));
            Assert.That(Refused, Does.StartWith("A pre-tag dry run, a final tag, a final release").And.Contain("a publication or its recovery").And.Contain("GHCR's `0.5.0`, `0.5` or `latest`").And.Contain("a change of Latest").And.Contain("a rerun")
                .And.Contain("a deployment").And.Contain("Pages, Cloudflare or DNS").And.Contain("an announcement").And.Contain("a site change")
                .And.Contain("the deferred V050-D3 to V050-D5").And.Contain("one time captured for a run (D171 (6))").And.Contain("a product change").And.Contain("a cache recovery").And.Contain("`v0.6.0`'s work")
                .And.EndWith("are not authorized and not begun."));
            Assert.That(Position, Does.Contain("Next: PR #224's merge and post-merge check (§FX), then Microsoft 365 Copilot's review of its report. Then, each only with its own approval: the pre-tag dry run on the merge with the notes' fragment (ER-25), the tag and the publication")
                .And.Contain("Nothing for `v0.4.0` unless a site correction is needed; the public announcement stays deferred"));
        }

        // ---- v0.5.0's PR 2, bounded monitoring requests (D172, record §FP) ----

        // the cells of the one table row that begins with First
        private static string[] Cells(string Table, string First) =>
            Table.Split('\n').Single(L => L.StartsWith("| " + First + " |", StringComparison.Ordinal)).Split('|').Skip(1).Select(C => C.Trim()).ToArray();

        [Test]
        public void V050sPr2_IsRecordedAsWhatItCorrected_AndTheDeferredDecisionsStayDeferred()
        {
            string Plan = Read("docs", "ai-context", "v0.5.0-plan.md");
            string Findings = Section(Plan, "Findings");
            foreach (string Id in new[] { "SA-01", "SA-02", "SA-03", "SA-12" })
            {
                Assert.That(Cells(Findings, Id)[4], Does.StartWith("**Corrected by PR 2** (D172, §FP"), Id + " is PR 2's and corrected");
            }
            foreach (string Id in new[] { "SA-04", "SA-05", "SA-13" })
            {
                Assert.That(Cells(Findings, Id)[4], Does.StartWith("**Deferred.**"), Id + " stays deferred");
            }
            // (SA-06 and SA-08 were PR 3's and are corrected since D173, SA-10 and SA-11 PR 4's since D174: the tests below)
            // (SA-09 was PR 5's and is corrected since D175: the last test of this group)
            string Points = Section(Plan, "Decision points");
            foreach (string Point in new[] { "V050-D1", "V050-D2" })
            {
                Assert.That(Cells(Points, Point)[2], Does.StartWith("**Approved** for PR 2").And.EndWith("**Implemented** (D172, §FP)"), Point + " is implemented");
            }
            foreach (string Point in new[] { "V050-D3", "V050-D4", "V050-D5" })
            {
                Assert.That(Cells(Points, Point)[2], Does.StartWith("**Deferred:**").And.Not.Contain("Implemented").And.Not.Contain("Approved"), Point + " stays deferred");
            }
            // (V050-D6 and V050-D7 are implemented since D173: the test below)
            // (V050-D8 is implemented since D175: the last test of this group)
            // no time is captured for a run or a check: D171 (6) stays open, and PR 2 says so of itself
            Assert.That(Section(Plan, "The clock (PR 1)"), Does.Contain("**No time is captured once for a run.**"));
            Assert.That(Section(Plan, "Bounded monitoring requests (PR 2)"), Does.Contain("no time is captured for a check (D171 (6) stays open and not implemented)")
                .And.Contain("V050-D3, V050-D4 and V050-D5 stay deferred").And.Contain("`Retry-After` is not read").And.Contain("none says what recreation.gov sends"));

            // the debt: the loops' and the blank ID's items resolved, their records in the history; the parser's open; what
            // is left of the loop a new, open item
            string Debt = Read("docs", "ai-context", "technical-debt.md");
            string DebtHistory = Read("docs", "ai-context", "history", "technical-debt.md");
            foreach (string Item in new[] { "TD-09", "TD-59" })
            {
                string[] Row = Cells(Debt, Item);
                Assert.That((Row[2].StartsWith("resolved (§FP, D172", StringComparison.Ordinal), Row[3], Row[8]),
                    Is.EqualTo((true, "resolved", "[" + Item + "](history/technical-debt.md#" + Item.ToLowerInvariant() + ")")), Item + " is resolved in the index");
                Assert.That(Debt, Does.Not.Contain("\n### " + Item + "\n"), Item + "'s record moved to the history");
                Assert.That(Regex.Matches(DebtHistory, "\n### " + Item + "\n").Count, Is.EqualTo(1), Item + "'s record is in the history, once");
            }
            Assert.That(Cells(Debt, "TD-55")[3], Does.StartWith("open"), "the parser is unchanged");
            // (what PR 2 left of the loop, TD-82, was removed by PR 5: the last test of this group)

            // the record: PR #214's completion with its identities, and nothing of this pull request's own checks or merge
            string Records = Read("docs", "ai-context", "history", "validation", "fp_v0.5.0.md");
            Match Record_ = Regex.Match(Records, @"\n### FP\. [^\n]*\n(.*?)(?=\n### [A-Z]{2}\. |$)", RegexOptions.Singleline);
            Assert.That(Record_.Success, Is.True, "the record §FP exists");
            string[] Lines = Record_.Groups[1].Value.Split('\n');
            string Completion = Lines.Single(L => L.StartsWith("**PR #214's completion** [V]", StringComparison.Ordinal));
            Assert.That(Completion, Does.Contain("e5b05b504bd13a863c29ae72e6f560c46ab3371c").And.Contain("bf0f8fbac9301de29ddbf61bf4da19d6b19710a9")
                .And.Contain("855eae9bf74f04534aa3188a0b837df2bcd614bc").And.Contain("c3a807bb74eee6600d4937de4dcf97d00096bdcf")
                .And.Contain("CI #500 (47557225205").And.Contain("Release dry run #211 (47557225186").And.Contain("CI #501 (47559345241")
                .And.Contain("attempt 1").And.Contain("nothing published"));
            // (a row of the table of negative controls quotes a mutation and is no statement of the record)
            string Stated = string.Join("\n", Lines.Where(L => !L.StartsWith("| ", StringComparison.Ordinal)));
            Assert.That(Regex.IsMatch(Stated, @"PR #215\b[^.\n]*\b(was merged|merged as|passed CI|passed its checks)\b"), Is.False, "§FP cannot know its own pull request's checks or merge");
            Assert.That(Lines.Single(L => L.StartsWith("**Owed**", StringComparison.Ordinal)), Does.Contain("this pull request's checks, merge, post-merge check and cleanup").And.Contain("§FQ"));
            Assert.That(Stated, Does.Contain("No request went to recreation.gov").And.Contain("D171 (6)"));

            // the current state: PR #214 and, since §FQ, PR #215 complete with their commits
            string Changes = Section(Current(), "Changes on `master` since `v0.4.0`");
            Assert.That(Changes, Does.Contain("PR #214 (`e5b05b5`, merged as `855eae9`); §FO.").And.Contain("PR #215 (`1a56a84`, merged as `e15e1ba`); §FP."));
        }

        // ---- v0.5.0's PR 3, configuration and date normalization (D173, record §FQ) ----

        [Test]
        public void V050sPr3_IsRecordedAsWhatItCorrected_AndTheDeferredDecisionsStayDeferred()
        {
            string Plan = Read("docs", "ai-context", "v0.5.0-plan.md");
            string Findings = Section(Plan, "Findings");
            Assert.That(Cells(Findings, "SA-06")[4], Does.StartWith("**Corrected by PR 3** (D173, §FQ): a missing value or one below 1 is searched as 1"));
            // of SA-08 only what V050-D7 approved: the culture's reading stays for the other spellings, and the record says so
            Assert.That(Cells(Findings, "SA-08")[4], Does.StartWith("**Corrected by PR 3** (D173, §FQ), the approved part:").And.Contain("keeps the culture's reading (the compatibility fallback)"));
            foreach (string Id in new[] { "SA-04", "SA-05", "SA-13" })
            {
                Assert.That(Cells(Findings, Id)[4], Does.StartWith("**Deferred.**"), Id + " stays deferred");
            }
            string Points = Section(Plan, "Decision points");
            foreach (string Point in new[] { "V050-D6", "V050-D7" })
            {
                Assert.That(Cells(Points, Point)[2], Does.StartWith("**Approved** for PR 3").And.EndWith("**Implemented** (D173, §FQ)"), Point + " is implemented");
            }
            foreach (string Point in new[] { "V050-D3", "V050-D4", "V050-D5" })
            {
                Assert.That(Cells(Points, Point)[2], Does.StartWith("**Deferred:**").And.Not.Contain("Implemented").And.Not.Contain("Approved"), Point + " stays deferred");
            }
            // what PR 3 says of itself: no file rewritten, an ISO date never handed on, no time captured, nothing deferred taken
            // up, the fallback not promised, TD-82 left alone
            string Section3 = Section(Plan, "Configuration and date normalization (PR 3)");
            Assert.That(Section3, Does.Contain("No file is rewritten, nothing is migrated and no other setting's default changed")
                .And.Contain("is no date and is never handed to another reading")
                .And.Contain("no time is captured for a run or a check (D171 (6) stays open and not implemented)")
                .And.Contain("V050-D3, V050-D4 and V050-D5 stay deferred").And.Contain("none is promised").And.Contain("TD-82 is untouched"));
            Assert.That(Section(Plan, "The clock (PR 1)"), Does.Contain("**No time is captured once for a run.**"));
            // the validation's sentence is written once in the code, and the records quote it as it is
            Assert.That(Section3, Does.Contain("\"" + CampertronLibrary.function.Base.ConfigValidation.ConsecutiveDaysBelowOneMessage + "\""));
            Assert.That(Read("docs", "ai-context", "business-rules-settings.md"), Does.Contain("\"" + CampertronLibrary.function.Base.ConfigValidation.ConsecutiveDaysBelowOneMessage + "\"")
                .And.Not.Contain("`DateNotIso`, `DateCultureDependent`"), "the settings rules say the sentence and list no code that no longer exists");

            // the debt: nothing closed or opened by PR 3 (TD-82, open then, is PR 5's: the last test of this group)
            string Debt = Read("docs", "ai-context", "technical-debt.md");
            Assert.That(Cells(Debt, "TD-55")[3], Does.StartWith("open"));
            // (TD-83 is no item of PR 3: a web test's own race, found by CI #506 on PR 4's pull request and corrected by its own)
            Assert.That(Cells(Debt, "TD-83")[1], Does.Contain("`BrowserGuardTests`").And.Contain("CI #506"), "TD-83 is the web suite's test, no item of PR 3");

            // the record: PR #215's completion with its full identities, and nothing of this pull request's own checks or merge
            string Records = Read("docs", "ai-context", "history", "validation", "fp_v0.5.0.md");
            Match Record_ = Regex.Match(Records, @"\n### FQ\. [^\n]*\n(.*?)(?=\n### [A-Z]{2}\. |$)", RegexOptions.Singleline);
            Assert.That(Record_.Success, Is.True, "the record §FQ exists");
            string[] Lines = Record_.Groups[1].Value.Split('\n');
            string Completion = Lines.Single(L => L.StartsWith("**PR #215's completion** [V]", StringComparison.Ordinal));
            Assert.That(Completion, Does.Contain("1a56a84fae19e398c01d5f029cf9f33f86d0ea18").And.Contain("08c72148176be737dffde7343549f71f98e49269")
                .And.Contain("e15e1bab29b19b5f14d140830ea2b22a11b06590").And.Contain("c2d1f93e84a29bf5fd5be14bcbcdd4852749a691")
                .And.Contain("CI #502 (47572877934").And.Contain("Release dry run #212 (47572877888").And.Contain("CI #503 (47574536130")
                .And.Contain("attempt 1").And.Contain("nothing published"));
            // (a row of the table of negative controls quotes a mutation and is no statement of the record)
            string Stated = string.Join("\n", Lines.Where(L => !L.StartsWith("| ", StringComparison.Ordinal)));
            Assert.That(Regex.IsMatch(Stated, @"PR #216\b[^.\n]*\b(was merged|merged as|passed CI|passed its checks)\b"), Is.False, "§FQ cannot know its own pull request's checks or merge");
            Assert.That(Lines.Single(L => L.StartsWith("**Owed**", StringComparison.Ordinal)), Does.Contain("this pull request's checks, merge, post-merge check and cleanup").And.Contain("§FR"));
            Assert.That(Stated, Does.Contain("No request went to recreation.gov").And.Contain("D171 (6)").And.Contain("no native Windows or macOS run"));

            // the current state: PR #215 and, since §FR, PR #216 complete with their commits
            string Changes = Section(Current(), "Changes on `master` since `v0.4.0`");
            Assert.That(Changes, Does.Contain("PR #215 (`1a56a84`, merged as `e15e1ba`); §FP.").And.Contain("PR #216 (`0fd8c79`, merged as `9d61158`); §FQ."));

            // the two user documents say the behavior in a user's words, name no unpublished version and no internal name
            // (DocumentationTests reads every guide for those)
            string Searches = Read("docs", "searches.md"), Examples = Read("examples", "0.1", "README.md");
            Assert.That(Searches, Does.Contain("Written that way a date is the same day on every computer.").And.Contain("is searched as 1. A warning says so, and the file is not changed."));
            Assert.That(Examples, Does.Contain("written that way a date is the same day on every computer").And.Contain("A file without it, or with a number below `1`, is searched as `1`.")
                .And.Not.Contain("Campertron reads these dates with your computer's regional settings"), "the examples page no longer says every date follows the regional settings");
        }

        // ---- v0.5.0's PR 4, local search-processing efficiency (D174, record §FR) ----

        [Test]
        public void V050sPr4_IsRecordedAsWhatItCorrected_AndNothingElseIsTakenUp()
        {
            string Plan = Read("docs", "ai-context", "v0.5.0-plan.md");
            string Findings = Section(Plan, "Findings");
            Assert.That(Cells(Findings, "SA-10")[4], Does.StartWith("**Corrected by PR 4** (D174, §FR): a campsite's two files are read at most once for a run or a check"));
            Assert.That(Cells(Findings, "SA-11")[4], Does.StartWith("**Corrected by PR 4** (D174, §FR): a campsite's hits are indexed by night once"));
            // (the warning for campsites the campground data lacks was PR 5's: the next test); what is deferred stays deferred
            foreach (string Id in new[] { "SA-04", "SA-05", "SA-13" })
            {
                Assert.That(Cells(Findings, Id)[4], Does.StartWith("**Deferred.**"), Id + " stays deferred");
            }
            string Points = Section(Plan, "Decision points");
            foreach (string Point in new[] { "V050-D3", "V050-D4", "V050-D5" })
            {
                Assert.That(Cells(Points, Point)[2], Does.StartWith("**Deferred:**").And.Not.Contain("Implemented").And.Not.Contain("Approved"), Point + " stays deferred");
            }
            // what PR 4 says of itself: the behavior preserved, nothing kept between checks, no time captured, nothing
            // deferred taken up, the cache's race and the unbounded loop left alone, no size promised
            string Section4 = Section(Plan, "Local search-processing efficiency (PR 4)");
            Assert.That(Section4, Does.Contain("nothing it finds, shows, sends or records").And.Contain("no cache across checks")
                .And.Contain("no time is captured for a run or a check (D171 (6) stays open and not implemented)")
                .And.Contain("V050-D3, V050-D4 and V050-D5 stay deferred").And.Contain("TD-54 and TD-82 are untouched").And.Contain("no supported size is stated"));
            Assert.That(Section(Plan, "The clock (PR 1)"), Does.Contain("**No time is captured once for a run.**"));
            // the harness gained lines and lost none
            Assert.That(Section(Plan, "The output-equivalence harness (PR 1, for PR 4)"), Does.Contain("(24 lines)").And.Contain("and replaced none"));

            // the debt: nothing closed or opened by PR 4 (TD-82, open then, is PR 5's: the next test)
            string Debt = Read("docs", "ai-context", "technical-debt.md");
            Assert.That(Cells(Debt, "TD-54")[3], Does.StartWith("open"));
            // (TD-83 is no item of PR 4: a web test's own race that CI #506 met on this pull request's first head, corrected by
            // its own tests-only pull request and resolved; its record is in the history)
            Assert.That((Cells(Debt, "TD-83")[3], Debt.Contains("\n### TD-83\n", StringComparison.Ordinal)), Is.EqualTo(("resolved", false)));
            Assert.That(Read("docs", "ai-context", "history", "technical-debt.md"), Does.Contain("\n### TD-83\n").And.Contain("**Not TD-79:**").And.Contain("CI #506 was never rerun"));
            // (nor is TD-84: D177's, the new search's number of people, found later by the personal test of candidate #217)
            Assert.That(Cells(Debt, "TD-84")[7], Does.Contain("D177"), "PR 4 records no new item");
            // (nor TD-85: D178's, the new search's window, found later by the personal test of candidate #219)
            Assert.That(Cells(Debt, "TD-85")[7], Does.Contain("D178"), "PR 4 records no new item");
            // (nor TD-86: §FW's, the Windows web smoke test's job object, found by Release dry run #221)
            Assert.That(Cells(Debt, "TD-86")[7], Does.Contain("§FW"), "PR 4 records no new item");
            Assert.That(Debt, Does.Not.Contain("| TD-87 |"), "PR 4 records no new item");

            // the record: PR #216's completion with its full identities, and nothing of this pull request's own checks or merge
            string Records = Read("docs", "ai-context", "history", "validation", "fp_v0.5.0.md");
            Match Record_ = Regex.Match(Records, @"\n### FR\. [^\n]*\n(.*?)(?=\n### [A-Z]{2}\. |$)", RegexOptions.Singleline);
            Assert.That(Record_.Success, Is.True, "the record §FR exists");
            string[] Lines = Record_.Groups[1].Value.Split('\n');
            string Completion = Lines.Single(L => L.StartsWith("**PR #216's completion** [V]", StringComparison.Ordinal));
            Assert.That(Completion, Does.Contain("0fd8c798c38a9d5cf71bd4b83152663734ba2094").And.Contain("008520b136ec328df4299e9edda01c64572be981")
                .And.Contain("9d61158808cc3c298cb2975b60adb7a71d163b4c").And.Contain("a8817d81d6c03be071495f7670459d1715790491")
                .And.Contain("CI #504 (47583404930").And.Contain("Release dry run #213 (47583404972").And.Contain("CI #505 (47584849850")
                .And.Contain("attempt 1").And.Contain("nothing published"));
            // (a row of the table of negative controls quotes a mutation and is no statement of the record)
            string Stated = string.Join("\n", Lines.Where(L => !L.StartsWith("| ", StringComparison.Ordinal)));
            Assert.That(Regex.IsMatch(Stated, @"PR #217\b[^.\n]*\b(was merged|merged as|passed CI|passed its checks)\b"), Is.False, "§FR cannot know its own pull request's checks or merge");
            Assert.That(Lines.Single(L => L.StartsWith("**Owed**", StringComparison.Ordinal)), Does.Contain("this pull request's checks, merge, post-merge check and cleanup").And.Contain("§FS"));
            Assert.That(Stated, Does.Contain("No request went to recreation.gov").And.Contain("D171 (6)").And.Contain("no native Windows or macOS run")
                .And.Contain("no supported size is stated"));

            // the stop at CI #506 and what followed: the failed run never rerun, the tests-only correction's completion with
            // its full identities, the branch brought up to date by a merge, the search's evidence reconfirmed
            Assert.That(Stated, Does.Contain("CI #506 (47593741020, `pull_request`, attempt 1) failed").And.Contain("CI #506 was never rerun").And.Contain("no occurrence of TD-79"));
            int Corrected = Array.FindIndex(Lines, L => L.StartsWith("**TD-83 and PR #218's completion** [V]", StringComparison.Ordinal));
            Assert.That(Corrected, Is.GreaterThan(0), "PR #218's completion is recorded");
            string Corrective = string.Join("\n", Lines.Skip(Corrected).TakeWhile((L, Index) => Index == 0 || !L.StartsWith("**", StringComparison.Ordinal)));
            Assert.That(Corrective, Does.Contain("2dc0bde47f6698d4e68618169b4edfd7b98a2a6a").And.Contain("c50d010be5f31e6f3c2ed7e82b800cd331055e0c")
                .And.Contain("18b21e2b7aab34d686ab8bec195299d474cacee2").And.Contain("b253b196fa803164e821834d8974ec3b2e8849b3")
                .And.Contain("f7231b29d64d0b3cbd937a5967c4f0a9c1e9eab6").And.Contain("CI #507 (47602249980").And.Contain("CI #508 (47603155712")
                .And.Contain("attempt 1").And.Contain("nothing published").And.Contain("**TD-83 is resolved**"));
            Assert.That(Stated, Does.Contain("no rebase, no force push").And.Contain("No code file conflicted").And.Contain("the 18 of PR 1 are in the file exactly as PR #214 wrote them"));

            // the correction of §FQ's sentence on the Windows job: a dated note in §FR that quotes the sentence, says what ran
            // where, takes nothing from the product's testing between two computers and claims no macOS; §FQ keeps its text
            // (DocumentationTests pins every record before §FR)
            const string Sentence = "Both new tests therefore also run natively on Windows in CI.";
            int At = Array.FindIndex(Lines, L => L.StartsWith("**A correction of §FQ** (2026-12-06 UTC; §FQ is a historical record and is not rewritten)", StringComparison.Ordinal));
            Assert.That(At, Is.GreaterThan(0), "the correction is dated and says §FQ is not rewritten");
            string Correction = string.Join("\n", Lines.Skip(At).TakeWhile((L, Index) => Index == 0 || !L.StartsWith("**", StringComparison.Ordinal)));
            Assert.That(Correction, Does.Contain("\"" + Sentence + "\"").And.Contain("the two new transfer and Beam tests among them")
                .And.Contain("ran and passed natively on Windows in CI #504's Windows job")
                .And.Contain("PR 3's new automated Beam search-text test ran on Linux only")
                .And.Contain("It takes nothing from the separately established testing of Beam as a product between a Linux and a Windows computer")
                .And.Contain("no macOS coverage is claimed"));
            Match Earlier = Regex.Match(Records, @"\n### FQ\. [^\n]*\n(.*?)(?=\n### FR\. )", RegexOptions.Singleline);
            Assert.That(Earlier.Success && Earlier.Groups[1].Value.Contains(Sentence, StringComparison.Ordinal), Is.True, "§FQ still says what it said");

            // the current state: PR #216 and PR #218 complete with their commits (PR #217's own completion is §FS's: the next test)
            string Changes = Section(Current(), "Changes on `master` since `v0.4.0`");
            Assert.That(Changes, Does.Contain("PR #216 (`0fd8c79`, merged as `9d61158`); §FQ.").And.Contain("PR #218 (`c50d010`, merged as `f7231b2`); TD-83, §FR."));
            Assert.That(Section(Current(), "Open risks"), Does.Contain("**The search's local work (D174, §FR):**").And.Contain("no supported size is stated and no timing promised"));
        }

        // ---- v0.5.0's PR 5: the drift signal, scale validation, TD-82 and the readiness review (D175, record §FS) ----

        [Test]
        public void V050sPr5_IsRecordedAsWhatItCorrected_AndTheDeferredDecisionsStayDeferred()
        {
            string Plan = Read("docs", "ai-context", "v0.5.0-plan.md");
            string Findings = Section(Plan, "Findings");
            Assert.That(Cells(Findings, "SA-09")[4], Does.StartWith("**Corrected by PR 5** (D175, §FS): they are counted, each campsite once").And.Contain("they are still not shown"));
            foreach (string Id in new[] { "SA-04", "SA-05", "SA-13" })
            {
                Assert.That(Cells(Findings, Id)[4], Does.StartWith("**Deferred.**"), Id + " stays deferred");
            }
            string Points = Section(Plan, "Decision points");
            Assert.That(Cells(Points, "V050-D8")[2], Does.StartWith("**Approved** for PR 5: a bounded counted warning.").And.EndWith("**Implemented** (D175, §FS)"));
            foreach (string Point in new[] { "V050-D3", "V050-D4", "V050-D5" })
            {
                Assert.That(Cells(Points, Point)[2], Does.StartWith("**Deferred:**").And.Not.Contain("Implemented").And.Not.Contain("Approved"), Point + " stays deferred");
            }
            // what PR 5 says of itself: one sentence, nothing found, sent or recorded changed, nothing deferred taken up,
            // no size promised, no candidate
            string Section5 = Section(Plan, "Drift signal, scale validation and readiness (PR 5)");
            Assert.That(Section5, Does.Contain("Never a campsite's ID or other text of an answer").And.Contain("Never a `SearchIssue`, a search's state or the run's status")
                .And.Contain("no reference line replaced").And.Contain("Nothing refreshes by itself")
                .And.Contain("V050-D3, V050-D4 and V050-D5 stay deferred and D171 (6) stays open and not implemented").And.Contain("TD-54 is untouched")
                .And.Contain("no generalized cache recovery").And.Contain("No supported size is stated").And.Contain("No candidate was created").And.Contain("nothing of `v0.6.0`"));
            Assert.That(Section(Plan, "The clock (PR 1)"), Does.Contain("**No time is captured once for a run.**"));

            // the sentence is written once in the code, and the records quote it as it is
            string Three = CampertronLibrary.function.RecDotOrg.data.UnmatchedCampsiteWording.Text(new[] { new CampertronLibrary.function.RecDotOrg.data.UnmatchedCampground("0", 3) })!;
            Assert.That(Three, Is.EqualTo("3 campsites in recreation.gov's answers for campground 0 could not be matched to Campertron's campground data, so their availability is not shown. " +
                "Refreshing the campground data may add them."));
            string Fixed = Three.Substring(Three.IndexOf(" could not be matched", StringComparison.Ordinal));
            Assert.That(Section5, Does.Contain(Fixed));
            Assert.That(Read("docs", "ai-context", "business-rules.md"), Does.Contain(Fixed));
            // the guide says the words a user sees, and what to do
            string Trouble = Read("docs", "troubleshooting.md");
            Assert.That(Trouble, Does.Contain("could not be matched to Campertron's campground data").And.Contain("months were not checked"));

            // the debt: the request loop without bounds is removed and TD-82 resolved, its record in the history, once;
            // the cache's race, the parser and the campsites that are not shown stay open
            string Debt = Read("docs", "ai-context", "technical-debt.md");
            string DebtHistory = Read("docs", "ai-context", "history", "technical-debt.md");
            string[] Row = Cells(Debt, "TD-82");
            Assert.That((Row[2].StartsWith("resolved (§FS, D175", StringComparison.Ordinal), Row[3], Row[8]), Is.EqualTo((true, "resolved", "[TD-82](history/technical-debt.md#td-82)")));
            Assert.That(Debt, Does.Not.Contain("\n### TD-82\n"), "TD-82's record moved to the history");
            Assert.That(Regex.Matches(DebtHistory, "\n### TD-82\n").Count, Is.EqualTo(1), "TD-82's record is in the history, once");
            foreach (string Open in new[] { "TD-50", "TD-54", "TD-55", "TD-79" })
            {
                Assert.That(Cells(Debt, Open)[3], Does.StartWith("open"), Open + " stays open");
            }
            // and the code agrees: nothing of the loop is left to call
            string Api = Read("CampertronLibrary", "function", "RecDotOrg", "api", "AvailabilityApi.cs");
            string Code = string.Join("\n", Api.Split('\n').Where(L => !L.TrimStart().StartsWith("//", StringComparison.Ordinal)));
            Assert.That(Regex.Matches(Code, @"\b(GetWebApiData|DownloadText|ProductionDownload|HttpClient)\b|\bGetData\(").Select(M => M.Value), Is.Empty,
                "the loop's members and its HttpClient are gone from the code (a comment says what was there)");
            Assert.That(typeof(CampertronLibrary.function.RecDotOrg.api.AvailabilityApi).GetMethods(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).Select(M => M.Name),
                Has.None.EqualTo("GetData").And.None.EqualTo("GetWebApiData").And.None.EqualTo("DownloadText"));

            // the record: PR #217's completion with its full identities, PR #218's as they were recorded, and nothing of
            // this pull request's own checks or merge
            string Records = Read("docs", "ai-context", "history", "validation", "fp_v0.5.0.md");
            Match Record_ = Regex.Match(Records, @"\n### FS\. [^\n]*\n(.*?)(?=\n### [A-Z]{2}\. |$)", RegexOptions.Singleline);
            Assert.That(Record_.Success, Is.True, "the record §FS exists");
            string[] Lines = Record_.Groups[1].Value.Split('\n');
            string Completion = Lines.Single(L => L.StartsWith("**PR #217's completion** [V]", StringComparison.Ordinal));
            Assert.That(Completion, Does.Contain("28775b5b06c0eedde2bd4d0d4ebd4395ad5440eb").And.Contain("05e913da241869335541d4a751c2ba99491bf9ce")
                .And.Contain("31d6fe4437485ce820b07035d7f654eee8264c11").And.Contain("4d66d1d949d6cb4a0646464ae00b8e54bd383520")
                .And.Contain("CI #509 (47605575860").And.Contain("Release dry run #215 (47605575906").And.Contain("CI #510 (47606724109")
                .And.Contain("attempt 1").And.Contain("nothing published"));
            string Other = Lines.Single(L => L.StartsWith("**PR #218's identities** [V]", StringComparison.Ordinal));
            Assert.That(Other, Does.Contain("c50d010be5f31e6f3c2ed7e82b800cd331055e0c").And.Contain("18b21e2b7aab34d686ab8bec195299d474cacee2")
                .And.Contain("f7231b29d64d0b3cbd937a5967c4f0a9c1e9eab6").And.Contain("b253b196fa803164e821834d8974ec3b2e8849b3")
                .And.Contain("CI #507 (47602249980").And.Contain("CI #508 (47603155712").And.Contain("no lettered record of its own"));
            // (a row of the table of negative controls quotes a mutation and is no statement of the record)
            string Stated = string.Join("\n", Lines.Where(L => !L.StartsWith("| ", StringComparison.Ordinal)));
            Assert.That(Regex.IsMatch(Stated, @"PR #219\b[^.\n]*\b(was merged|merged as|passed CI|passed its checks)\b"), Is.False, "§FS cannot know its own pull request's checks or merge");
            Assert.That(Lines.Single(L => L.StartsWith("**Owed**", StringComparison.Ordinal)), Does.Contain("this pull request's checks, merge, post-merge check and cleanup").And.Contain("§FT"));
            Assert.That(Stated, Does.Contain("No request went to recreation.gov").And.Contain("D171 (6)").And.Contain("no native Windows or macOS run")
                .And.Contain("no supported size is stated").And.Contain("No candidate was created").And.Contain("CI #506 was never rerun"));

            // the current state: PR #217 complete with its commits, PR #219 this state's, its merge owed to the next record
            string Changes = Section(Current(), "Changes on `master` since `v0.4.0`");
            // (since D176 PR #219 is complete with its commits, recorded in §FT; since D177 PR #220 too, recorded in §FU; since
            // D178 PR #221 too, recorded in §FV; since §FW PR #222 too; since §FX PR #223 too, and PR #224's merge is owed to the next record)
            Assert.That(Changes, Does.Contain("PR #217 (`28775b5`, merged as `31d6fe4`); §FR.").And.Contain("PR #219 (`a6e1223`, merged as `85c9be4`); §FS.")
                .And.Contain("PR #220 (`c1fb060`, merged as `5d66fcc`); §FT.").And.Contain("PR #221 (`79097f6`, merged as `3f4b910`); §FU.")
                .And.Contain("PR #222 (`da0ef10`, merged as `bc64bde`); §FV.").And.Contain("PR #223 (`adcd62c`, merged as `818b4d4`); TD-86, §FW.")
                .And.Contain("PR #223's in §FX; PR #224's is owed to the next record."));
            Assert.That(Section(Current(), "Open risks"), Does.Contain("**The campground-data warning (D175, §FS):**").And.Contain("still not shown (TD-50, #15 open)")
                .And.Contain("TD-82 is resolved (D175): the former loop is removed."));

            // since D176 the next record, §FT: PR #219's completion with its full identities, and the candidate, Release dry run
            // #217, created once and validated, its personal tests pending, nothing tagged, released or published
            Match Next = Regex.Match(Records, @"\n### FT\. [^\n]*\n(.*?)(?=\n### [A-Z]{2}\. |$)", RegexOptions.Singleline);
            Assert.That(Next.Success, Is.True, "the record §FT exists");
            string[] NextLines = Next.Groups[1].Value.Split('\n');
            string Pr219 = NextLines.Single(L => L.StartsWith("**PR #219's completion** [V]", StringComparison.Ordinal));
            Assert.That(Pr219, Does.Contain("a6e1223f274c4e93b0eee457d49e20fcf7d4a998").And.Contain("55731c269f7cba8e80b90e5c116a9409fc16cfbd")
                .And.Contain("85c9be4fc7dd82b29e6612a411ac86be29b5bee9").And.Contain("1c96a023e3d391257ca3b0c0c7216b1283f68b5f")
                .And.Contain("CI #511 (47640573509").And.Contain("Release dry run #216 (47640573572").And.Contain("CI #512 (47641991320")
                .And.Contain("attempt 1").And.Contain("nothing published").And.Contain("no Pages run"));
            string NextStated = string.Join("\n", NextLines.Where(L => !L.StartsWith("| ", StringComparison.Ordinal)));
            Assert.That(NextStated, Does.Contain("Release dry run #217").And.Contain("47643867595").And.Contain("`0.0.0-dryrun.217`")
                .And.Contain("The maintainer's personal tests are pending").And.Contain("No final tag, release or publication of `v0.5.0` exists"));
            Assert.That(Regex.IsMatch(NextStated, @"PR #220\b[^.\n]*\b(was merged|merged as|passed CI|passed its checks)\b"), Is.False, "§FT cannot know its own pull request's checks or merge");
            Assert.That(NextLines.Single(L => L.StartsWith("**Owed**", StringComparison.Ordinal)), Does.Contain("this pull request's checks, merge, post-merge check and cleanup").And.Contain("§FU"));
        }

        // ---- v0.5.0's candidate #217 rejected and TD-84 corrected (D177, record §FU) ----

        // the maintainer's personal test of candidate #217 found TD-84: the records say the candidate was created and its
        // automated validation passed, that only that test was performed, that #217 is rejected and never tagged or published,
        // and that a replacement follows the correction's merge; §FU has PR #220's completion and claims nothing of PR #221's
        // own checks or merge; nothing of v0.5.0 is published
        [Test]
        public void V050sCandidate217_IsRejected_AndTd84sCorrection_IsRecordedAsWhatItChanged()
        {
            string Decisions = Read("docs", "ai-context", "decisions.md");
            string Row = Decisions.Split('\n').Single(L => L.StartsWith("| D177 |", StringComparison.Ordinal));
            Assert.That(Row, Does.Contain("gives every new blank search `totalHumans: 1`").And.Contain("read and searched as written, never rewritten")
                .And.Contain("Candidate #217 rejected for publication, its artifacts kept as evidence").And.Contain("[D177](history/decision-log-d132.md#d177)"));
            //(since D179 also D179, which refines D176 (5) for candidate #223)
            Assert.That(Decisions.Split('\n').Single(L => L.StartsWith("| D176 |", StringComparison.Ordinal)).Split('|')[5].Trim(), Does.StartWith("D177"));
            string Debt = Read("docs", "ai-context", "technical-debt.md");
            //(open until PR #221's required checks passed; resolved since §FV, D178's record)
            Assert.That(Debt.Split('\n').Single(L => L.StartsWith("| TD-84 |", StringComparison.Ordinal)).Split('|')[4].Trim(), Is.EqualTo("resolved"), "resolved once PR #221's required checks passed (§FV)");

            string Current_ = Current();
            Assert.That(Section(Current_, "Changes on `master` since `v0.4.0`"), Does.Contain("**TD-84's correction: a new search is for one person; candidate #217 rejected** (D177;")
                .And.Contain("nothing tagged or published): PR #221 (`79097f6`, merged as `3f4b910`); §FU."));
            //(since D178 TD-84 is resolved, since §FW TD-85 too, since §FX TD-86 too: V050sCandidate223_IsAccepted_WithoutThePersonalTests_AndTd86IsResolved)
            Assert.That(Section(Current_, "Release blockers"), Does.Contain("Candidates #217 and #219 each failed the maintainer's personal test and are rejected (D177, D178)")
                .And.Contain("TD-84, TD-85 and TD-86 are resolved (§FV, §FW, §FX)."));
            Assert.That(Regex.Matches(Current_, @"personal tests? (of (candidate )?#217 )?(were |was |are |is )?(passed|accepted)", Loose).Select(M => M.Value), Is.Empty, "no personal test of #217 is claimed passed");

            string Records = Read("docs", "ai-context", "history", "validation", "fp_v0.5.0.md");
            Match Record_ = Regex.Match(Records, @"\n### FU\. [^\n]*\n(.*?)(?=\n### [A-Z]{2}\. |$)", RegexOptions.Singleline);
            Assert.That(Record_.Success, Is.True, "the record §FU exists");
            string[] Lines = Record_.Groups[1].Value.Split('\n');
            string Pr220 = Lines.Single(L => L.StartsWith("**PR #220's completion** [V]", StringComparison.Ordinal));
            Assert.That(Pr220, Does.Contain("c1fb06096d1d3a1fdb5c2f8bddd00ab14481b3d7").And.Contain("7793bfea1403404dfa16f6bcdd64cc62c37eba39")
                .And.Contain("5d66fccff3c93e3a438f49dfebfdc4ae4780e545").And.Contain("3fa58e50ac78ec454b516a29c4551ecbf4e4f243")
                .And.Contain("CI #513 (47648327911").And.Contain("CI #514 (47649197493").And.Contain("attempt 1").And.Contain("no Release dry run").And.Contain("no Pages run"));
            string Personal = Lines.Single(L => L.StartsWith("**Candidate #217's personal test**", StringComparison.Ordinal));
            Assert.That(Personal, Does.Contain("its automated validation and local inspection passed").And.Contain("in the desktop GUI (the report names no platform)")
                .And.Contain("the search returned results only after People was set to 1 by hand"));
            string Stated = string.Join("\n", Lines.Where(L => !L.StartsWith("| ", StringComparison.Ordinal) && !L.StartsWith("  > ", StringComparison.Ordinal)));
            Assert.That(Stated, Does.Contain("Only that test was performed and recorded; no item of CV01 to CV18 is claimed passed or failed."));
            Assert.That(Regex.IsMatch(Stated, @"PR #221\b[^.\n]*\b(was merged|merged as|passed CI|passed its checks)\b"), Is.False, "§FU cannot know its own pull request's checks or merge");
            Assert.That(Regex.IsMatch(Stated, @"\bv0\.5\.0\b[^.\n]*\b(is|was) (published|released|tagged)\b", Loose), Is.False, "nothing of v0.5.0 is published");
            Assert.That(Lines.Single(L => L.StartsWith("**Owed**", StringComparison.Ordinal)), Does.Contain("this pull request's checks, merge, post-merge check and cleanup").And.Contain("§FV"));
        }

        // ---- v0.5.0's candidate #219 rejected and TD-85 corrected (D178, record §FV) ----

        // the maintainer's personal test of candidate #219 found TD-85: the records say the candidate was created and its
        // automated validation passed, that only that test was performed, that #219 is rejected and never tagged or published,
        // and that another replacement follows the correction's merge; TD-84 is resolved by PR #221's checks; §FV starts a file
        // of its own, has PR #221's completion and claims nothing of PR #222's own checks or merge; nothing of v0.5.0 is published
        [Test]
        public void V050sCandidate219_IsRejected_AndTd85sCorrection_IsRecordedAsWhatItChanged()
        {
            string Decisions = Read("docs", "ai-context", "decisions.md");
            string Row = Decisions.Split('\n').Single(L => L.StartsWith("| D178 |", StringComparison.Ordinal));
            Assert.That(Row, Does.Contain("gives every new blank search `searchBy: DaysOut` with `searchValue: 1`").And.Contain("keeping `totalHumans: 1`")
                .And.Contain("read and searched as written under every `searchBy`, never rewritten").And.Contain("Candidate #219 rejected for publication, its artifacts kept as evidence")
                .And.Contain("[D178](history/decision-log-d132.md#d178)"));
            Assert.That(Decisions.Split('\n').Single(L => L.StartsWith("| D177 |", StringComparison.Ordinal)).Split('|')[5].Trim(), Is.EqualTo("D178"));
            Assert.That(Read("docs", "ai-context", "history", "decision-log-d132.md"), Does.Contain("\n### D178\n"));
            string Debt = Read("docs", "ai-context", "technical-debt.md");
            //(open until PR #222's required checks passed; resolved since §FW, with its record moved to the history)
            Assert.That(Cells(Debt, "TD-85")[3].Trim(), Is.EqualTo("resolved"), "resolved once PR #222's required checks passed (§FW)");
            Assert.That(Cells(Debt, "TD-85")[5].Trim(), Is.EqualTo("no"));
            Assert.That(Debt, Does.Contain("Resolved or closed items of this section: TD-84 (`history/technical-debt.md`).").And.Not.Contain("\n### TD-84\n"));
            Assert.That(Read("docs", "ai-context", "history", "technical-debt.md"), Does.Contain("\n### TD-84\n"));

            string Current_ = Current();
            Assert.That(Section(Current_, "Changes on `master` since `v0.4.0`"), Does.Contain("**TD-85's correction: a new search looks 1 day ahead; candidate #219 rejected** (D178;")
                .And.Contain("nothing tagged or published): PR #222 (`da0ef10`, merged as `bc64bde`); §FV."));
            //(since §FW TD-85 is resolved and TD-86 blocked the next candidate; since §FX TD-86 is resolved and candidate #223 is
            // accepted without the personal tests, D179: V050sCandidate223_IsAccepted_WithoutThePersonalTests_AndTd86IsResolved)
            Assert.That(Section(Current_, "Release blockers"), Does.Contain("Candidates #217 and #219 each failed the maintainer's personal test and are rejected (D177, D178)")
                .And.Contain("TD-84, TD-85 and TD-86 are resolved (§FV, §FW, §FX)."));
            Assert.That(Regex.Matches(Current_, @"personal tests? (of (candidate )?#21[79] )?(were |was |are |is )?(passed|accepted)", Loose).Select(M => M.Value), Is.Empty, "no personal test of #217 or #219 is claimed passed");

            //§FV starts fv_v0.5.0.md: fp_v0.5.0.md neared its size recommendation with §FU
            Assert.That(Read("docs", "ai-context", "history", "validation", "fp_v0.5.0.md"), Does.Not.Contain("\n### FV. "));
            string Records = Read("docs", "ai-context", "history", "validation", "fv_v0.5.0.md");
            Match Record_ = Regex.Match(Records, @"\n### FV\. [^\n]*\n(.*?)(?=\n### [A-Z]{2}\. |$)", RegexOptions.Singleline);
            Assert.That(Record_.Success, Is.True, "the record §FV exists");
            string[] Lines = Record_.Groups[1].Value.Split('\n');
            string Pr221 = Lines.Single(L => L.StartsWith("**PR #221's completion** [V]", StringComparison.Ordinal));
            Assert.That(Pr221, Does.Contain("79097f61a9696c700f999b8c3872303f2f1923d9").And.Contain("fbd798ff456fd86a0f29092d861da699367777b8")
                .And.Contain("3f4b91000e38a0ec8b76aec6b8fbe833fce18e5c").And.Contain("d224a2acc7e69a1d1dcea913dd028c59bfb7cb95")
                .And.Contain("CI #515 (47657423613").And.Contain("Release dry run #218 (47657423586").And.Contain("CI #516 (47659710342")
                .And.Contain("attempt 1").And.Contain("nothing published").And.Contain("no Pages run"));
            string Candidate = Lines.Single(L => L.StartsWith("**Candidate #219** [V]", StringComparison.Ordinal));
            Assert.That(Candidate, Does.Contain("47660654293").And.Contain("`0.0.0-dryrun.219`").And.Contain("28 succeeded").And.Contain("the two publication jobs were skipped"));
            string Personal = Lines.Single(L => L.StartsWith("**Candidate #219's personal test**", StringComparison.Ordinal));
            Assert.That(Personal, Does.Contain("automated validation and local inspection passed").And.Contain("in the desktop GUI")
                .And.Contain("`searchValue` 0").And.Contain("today is never matched"));
            string Stated = string.Join("\n", Lines.Where(L => !L.StartsWith("| ", StringComparison.Ordinal) && !L.StartsWith("  > ", StringComparison.Ordinal)));
            Assert.That(Stated, Does.Contain("Only that test was performed and recorded; no item of CV01 to CV21 is claimed passed or failed."));
            Assert.That(Regex.IsMatch(Stated, @"automated validation[^.\n]*\bfailed\b", Loose), Is.False, "#219's automated validation is never said to have failed");
            Assert.That(Regex.IsMatch(Stated, @"PR #222\b[^.\n]*\b(was merged|merged as|passed CI|passed its checks)\b"), Is.False, "§FV cannot know its own pull request's checks or merge");
            Assert.That(Regex.IsMatch(Stated, @"\bv0\.5\.0\b[^.\n]*\b(is|was) (published|released|tagged)\b", Loose), Is.False, "nothing of v0.5.0 is published");
            Assert.That(Lines.Single(L => L.StartsWith("**Owed**", StringComparison.Ordinal)), Does.Contain("this pull request's checks, merge, post-merge check and cleanup").And.Contain("§FW"));
        }

        // ---- v0.5.0's Release dry run #221 failed and TD-86 corrected (record §FW) ----

        // D178 (4)'s one dispatch, Release dry run #221, failed in its win-x64 web smoke test: the records say what was seen and
        // what is not known (the process is not named and no cause is claimed), that #221 is no candidate and is never rerun,
        // that TD-85 is resolved by PR #222's checks and TD-86 blocks the next candidate; the harness waits, bounded, for a
        // process still ending and only on Windows; §FW has PR #222's completion and claims nothing of PR #223's own checks or
        // merge; nothing of v0.5.0 is published
        [Test]
        public void V050sRelease221_IsNoCandidate_AndTd86sCorrection_IsRecordedAsWhatItChanged()
        {
            string Debt = Read("docs", "ai-context", "technical-debt.md");
            //(open until its checks and the next authorized Release dry run's win-x64 web smoke test passed; resolved since §FX,
            // with its record moved to the history: V050sCandidate223_IsAccepted_WithoutThePersonalTests_AndTd86IsResolved)
            Assert.That(Cells(Debt, "TD-86")[2], Does.Contain("not TD-79").And.Contain("only an empty job passes"));
            Assert.That(Debt, Does.Contain("Resolved or closed items of this section: TD-85 (`history/technical-debt.md`).").And.Not.Contain("\n### TD-85\n"));
            Assert.That(Read("docs", "ai-context", "history", "technical-debt.md"), Does.Contain("\n### TD-85\n").And.Contain("resolved by §FW (2026-12-06 UTC; PR #222, D178)"));

            string Current_ = Current();
            Assert.That(Section(Current_, "Changes on `master` since `v0.4.0`"), Does.Contain("**TD-86's correction: the Windows web smoke test's job object after a clean stop** (no decision;")
                .And.Contain("no candidate, nothing tagged or published): PR #223 (`adcd62c`, merged as `818b4d4`); TD-86, §FW."));
            Assert.That(Section(Current_, "Release blockers"), Does.Contain("Release dry run #221 failed and is no candidate (§FW)"));
            Assert.That(Section(Current_, "Open risks"), Does.Contain("**TD-86 (resolved, §FX):** which process Release dry run #221's win-x64 job found after the web UI's clean stop is not known"));
            Assert.That(Regex.Matches(Current_, @"#221\b[^.\n]*\b(rerun|re-run)\b", Loose).Select(M => M.Value).Where(V => !V.Contains("never rerun", StringComparison.Ordinal)), Is.Empty, "#221 is never rerun");

            //the harness: a bounded wait by the monotonic clock, on Windows only, a stop by force after a failure
            string Harness = Read(".github", "release-policy", "web-smoke.py");
            Assert.That(Harness, Does.Contain("JOB_SETTLE_TIMEOUT, JOB_SETTLE_POLL = 2.0, 0.05\n").And.Contain("    clock = clock or time.monotonic\n")
                .And.Contain("        expect(not program.remaining_after_stop(paths), \"a process of the web UI remained after it stopped\")\n")
                .And.Contain("        if not WINDOWS or self.job is None:\n            return self.remaining()\n"));

            string Records = Read("docs", "ai-context", "history", "validation", "fv_v0.5.0.md");
            Match Record_ = Regex.Match(Records, @"\n### FW\. [^\n]*\n(.*?)(?=\n### [A-Z]{2}\. |$)", RegexOptions.Singleline);
            Assert.That(Record_.Success, Is.True, "the record §FW exists");
            string[] Lines = Record_.Groups[1].Value.Split('\n');
            string Pr222 = Lines.Single(L => L.StartsWith("**PR #222's completion** [V]", StringComparison.Ordinal));
            Assert.That(Pr222, Does.Contain("da0ef1019f9f40844156697322d0762b38f0ff80").And.Contain("504e9c79a58b55fd2b1b542bcfae48bac06caaa5")
                .And.Contain("bc64bde803dc991dea63b4c23f233d1ae2ac1539").And.Contain("3fba55ff58c84a211d41dce310a57f64bcd7e2d6")
                .And.Contain("CI #517 (47671182322").And.Contain("Release dry run #220 (47671182365").And.Contain("CI #518 (47672969652")
                .And.Contain("attempt 1").And.Contain("nothing published").And.Contain("no Pages run"));
            string Run221 = Lines.Single(L => L.StartsWith("**Release dry run #221** [V]", StringComparison.Ordinal));
            Assert.That(Run221, Does.Contain("47674108109").And.Contain("`0.0.0-dryrun.221`").And.Contain("27 succeeded, 1 failed and the two publication jobs were skipped")
                .And.Contain("\"Smoke test win-x64 (native)\" (146163975201)"));
            string Stated = string.Join("\n", Lines.Where(L => !L.StartsWith("| ", StringComparison.Ordinal) && !L.StartsWith("  > ", StringComparison.Ordinal)));
            Assert.That(Stated, Does.Contain("It was not rerun and no second dispatch was made").And.Contain("no package `~/campertron-v050-candidate-221` exists")
                .And.Contain("- The process: not known [I].").And.Contain("is neither proven nor claimed").And.Contain("No product defect is proven"));
            Assert.That(Regex.IsMatch(Stated, @"\bthe process (was|is) (a |the )?(console host|conhost|helper)", Loose), Is.False, "no cause is claimed");
            Assert.That(Regex.IsMatch(Stated, @"PR #223\b[^.\n]*\b(was merged|merged as|passed CI|passed its checks)\b"), Is.False, "§FW cannot know its own pull request's checks or merge");
            Assert.That(Regex.IsMatch(Stated, @"\bv0\.5\.0\b[^.\n]*\b(is|was) (published|released|tagged)\b", Loose), Is.False, "nothing of v0.5.0 is published");
            Assert.That(Lines.Single(L => L.StartsWith("**Owed**", StringComparison.Ordinal)), Does.Contain("this pull request's checks, merge, post-merge check and cleanup").And.Contain("§FX")
                .And.Contain("whose native win-x64 web smoke test must pass before TD-86 is resolved"));
        }

        // ---- v0.5.0's candidate #223 accepted without the personal tests, TD-86 resolved (D179, record §FX) ----

        // the maintainer accepted candidate #223 for release preparation without running the personal tests, a one-time waiver:
        // the records say so and claim no item of the plan; the rule stays for later candidates; TD-86 is resolved by #223's
        // native win-x64 web smoke test; §FX has PR #223's completion and claims nothing of PR #224's own checks or merge;
        // nothing of v0.5.0 is tagged or published
        [Test]
        public void V050sCandidate223_IsAccepted_WithoutThePersonalTests_AndTd86IsResolved()
        {
            string Decisions = Read("docs", "ai-context", "decisions.md");
            string Row = Decisions.Split('\n').Single(L => L.StartsWith("| D179 |", StringComparison.Ordinal));
            Assert.That(Row, Does.Contain("Candidate #223 accepted for `v0.5.0`'s release preparation without the personal tests, a one-time maintainer waiver")
                .And.Contain("its personal checklist not run, no item passed or claimed").And.Contain("for #223 only, later candidates still need the personal tests")
                .And.Contain("nothing tagged or published").And.Contain("[D179](history/decision-log-d132.md#d179)"));
            Assert.That(Cells(Decisions, "D178")[4], Is.EqualTo("D179"));
            Assert.That(Cells(Decisions, "D176")[4], Is.EqualTo("D177, D179"));
            string Log = Read("docs", "ai-context", "history", "decision-log-d132.md");
            Assert.That(Log, Does.Contain("\n### D179\n").And.Contain("a one-time explicit maintainer waiver for candidate #223 only, not a path the repository already permitted")
                .And.Contain("no item of it is passed, failed or run, and none is claimed, implied or marked"));

            string Debt = Read("docs", "ai-context", "technical-debt.md");
            Assert.That(Cells(Debt, "TD-86")[3], Is.EqualTo("resolved"));
            Assert.That(Cells(Debt, "TD-86")[5], Is.EqualTo("no"));
            Assert.That(Cells(Debt, "TD-86")[2], Does.StartWith("resolved (§FX, 2026-12-06; PR #223").And.Contain("the process #221 found stays unknown"));
            Assert.That(Debt, Does.Contain("Resolved or closed items of this section: TD-86 (`history/technical-debt.md`).").And.Not.Contain("\n### TD-86\n"));
            string History = Read("docs", "ai-context", "history", "technical-debt.md");
            Assert.That(History, Does.Contain("\n### TD-86\n").And.Contain("resolved by §FX (2026-12-06 UTC; PR #223)"));
            Assert.That(Regex.Matches(History, @"Added by §FX \(2026-12-06 UTC\)").Count, Is.EqualTo(2), "TD-84's and TD-85's records get a dated note each");

            string Current_ = Current();
            Assert.That(Section(Current_, "Changes on `master` since `v0.4.0`"), Does.Contain("**Candidate #223 accepted without the personal tests, TD-86 resolved and `v0.5.0`'s curated notes** (D179, a one-time waiver:")
                .And.Contain("no item of the personal checklist was run or is claimed").And.Contain("nothing tagged or published): PR #224; §FX.")
                .And.Contain("PR #223's in §FX; PR #224's is owed to the next record."));
            Assert.That(Section(Current_, "Release blockers"), Does.Contain("Candidate #223 is accepted for release preparation without the personal tests, by the maintainer's one-time waiver (D179, §FX); no candidate blocker is open.")
                .And.Contain("The publication waits for the separately approved pre-tag dry run, the tag and the publication"));
            Assert.That(Section(Current_, "Open risks"), Does.Contain("**Candidate #223 without the personal tests (D179, §FX):** no person ran its checklist (CV01 to CV24)")
                .And.Contain("The notes claim no person's test."));
            Assert.That(Regex.Matches(Current_, @"personal tests? (of (candidate )?#2\d\d )?(were |was |are |is )?(passed|accepted)|#223[^.\n]*\bpassed (its|the) (maintainer's )?personal", Loose).Select(M => M.Value), Is.Empty,
                "no personal test is claimed passed");

            string Records = Read("docs", "ai-context", "history", "validation", "fv_v0.5.0.md");
            Match Record_ = Regex.Match(Records, @"\n### FX\. [^\n]*\n(.*?)(?=\n### [A-Z]{2}\. |$)", RegexOptions.Singleline);
            Assert.That(Record_.Success, Is.True, "the record §FX exists");
            string[] Lines = Record_.Groups[1].Value.Split('\n');
            string Pr223 = Lines.Single(L => L.StartsWith("**PR #223's completion** [V]", StringComparison.Ordinal));
            Assert.That(Pr223, Does.Contain("adcd62ce83b4e307524dae3d9b1948b4b09fd60c").And.Contain("bc64bde803dc991dea63b4c23f233d1ae2ac1539")
                .And.Contain("722d566ea7645d940d36a74271ceb868ca13b8e3").And.Contain("818b4d482b2caddb2d0de5e6ad8b30b02aa0f6b6").And.Contain("70d9c29def422586a5172155b6ef153b22d6213a")
                .And.Contain("CI #519 (47681768796").And.Contain("Release dry run #222 (47681768701").And.Contain("CI #520 (47683544957")
                .And.Contain("attempt 1").And.Contain("nothing published").And.Contain("no Pages run"));
            string Candidate = Lines.Single(L => L.StartsWith("**Candidate #223** [V]", StringComparison.Ordinal));
            Assert.That(Candidate, Does.Contain("47684581687").And.Contain("`workflow_dispatch` without inputs").And.Contain("`0.0.0-dryrun.223`")
                .And.Contain("28 succeeded and the two publication jobs were skipped"));
            Assert.That(Lines.Single(L => L.StartsWith("The native win-x64 smoke test (146197579635", StringComparison.Ordinal)), Does.Contain("\"job object after the web UI ended: empty (1 process in all)\""));
            string Personal = Lines.Single(L => L.StartsWith("**Candidate #223's personal tests** [V]", StringComparison.Ordinal));
            Assert.That(Personal, Does.Contain("not run").And.Contain("no item of it is passed, failed or run, and none is claimed, implied or marked"));
            string Stated = string.Join("\n", Lines.Where(L => !L.StartsWith("| ", StringComparison.Ordinal) && !L.StartsWith("  > ", StringComparison.Ordinal)));
            Assert.That(Stated, Does.Contain("**a one-time explicit maintainer waiver for candidate #223 only**").And.Contain("Kept as a limitation: which process Release dry run #221 found is still not known")
                .And.Contain("No final tag, release or publication of `v0.5.0` exists"));
            Assert.That(Regex.IsMatch(Stated, @"PR #224\b[^.\n]*\b(was merged|merged as|passed CI|passed its checks)\b"), Is.False, "§FX cannot know its own pull request's checks or merge");
            Assert.That(Regex.IsMatch(Stated, @"\bv0\.5\.0\b[^.\n]*\b(is|was) (published|released|tagged)\b", Loose), Is.False, "nothing of v0.5.0 is published");
            Assert.That(Lines.Single(L => L.StartsWith("**Owed**", StringComparison.Ordinal)), Does.Contain("this pull request's checks, merge, post-merge check and cleanup").And.Contain("§FY"));
        }

        // ---- the records' links and what they name ----

        [Test]
        public void ThePublicationRecords_LinkOnlyToFilesThatExist_AndNameNoAddressSecretOrUserFolder()
        {
            string AiContext = DocumentationTests.Repo("docs", "ai-context");
            var Texts = new List<(string Name, string Folder, string Text)>
            {
                ("current-state.md", AiContext, Current()),
                ("roadmap-plans.md", AiContext, Read("docs", "ai-context", "roadmap-plans.md")),
                ("history/releases.md (v0.4.0)", Path.Join(AiContext, "history"), ReleaseEntry()),
                ("§FM", Path.Join(AiContext, "history", "validation"), Record()),
            };
            var Found = new List<string>();
            foreach ((string Name, string Folder, string Text) in Texts)
            {
                foreach (Match Link in Regex.Matches(Text, @"\]\(([^)\s#]+)(#[^)\s]*)?\)"))
                {
                    string Target = Link.Groups[1].Value;
                    if (Regex.IsMatch(Target, "^[a-z]+:", RegexOptions.IgnoreCase)) { continue; }
                    if (!File.Exists(Path.GetFullPath(Path.Join(Folder, Target))) && !Directory.Exists(Path.GetFullPath(Path.Join(Folder, Target)))) { Found.Add(Name + ": a link to nothing: " + Target); }
                }
                Found.AddRange(Regex.Matches(Text, @"\b[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}\b").Select(M => Name + ": an address: " + M.Value));
                Found.AddRange(Regex.Matches(Text, @"\b(ghp|gho|ghs|github_pat)_[A-Za-z0-9_]{10,}|\bBearer [A-Za-z0-9._-]{10,}|-----BEGIN").Select(M => Name + ": a secret: " + M.Value));
                Found.AddRange(Regex.Matches(Text, @"/home/[a-z]+/|[A-Z]:\\Users\\|\.local/share/Campertron|CampertronConfig/[A-Za-z]").Select(M => Name + ": a user's folder: " + M.Value));
            }
            Assert.That(Found, Is.Empty, string.Join("\n", Found));
        }
    }
}
