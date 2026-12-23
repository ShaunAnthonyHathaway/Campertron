using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // The AI context's routing table, a file of its own since 2026-12-15 (docs/ai-context/task-routing.md; record §HP), so that it
    // is not loaded into every session, read as files of the repository: every task the table had is there once, with its four
    // cells and only destinations that exist; CLAUDE.md and the router, which every session loads, lead to it and do not import
    // it; the router's command lists every task; the approval boundaries and the release route stand as they were; and record §HP
    // with PR #265's completion. Each rule is also run on broken copies, which it must see. Section labels, rule IDs and repository
    // paths are check-docs.sh's. Read-only; nothing is run, fetched or written.
    public class TaskRoutingTests
    {
        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Table() => Read("docs", "ai-context", "task-routing.md");
        private static string RouterAlone() => Read("docs", "ai-context", "README.md");
        private static string Claude() => Read("CLAUDE.md");
        private static string Current() => Read("docs", "ai-context", "current-state.md");

        // the tasks the table had when it left the router (1fff98e), by their names up to the first " (": a task can be added, none dropped
        private static readonly string[] Tasks =
        {
            "Repository navigation and code-location lookup", "Build work", "GUI work", "Console work", "The interactive console and the console's own arguments",
            "Configuration and YAML", "Database: refresh, repair, index", "Embedded-database maintenance", "Search behavior", "autoRun behavior and wording",
            "Landing page work", "The unified app icon", "README and user documentation work", "Email behavior", "The monitoring service and the monitoring lock",
            "The desktop GUI's monitoring", "The desktop GUI's guided setup", "ntfy notifications", "The shared form layer", "Web mode: the web host and its security",
            "The settings pages and the test notification", "The searches pages", "The results page", "The monitoring page", "The system and campgrounds pages and the refresh",
            "The web UI's theme", "The guided setup", "The test suites and the network", "Testing", "CI", "Release engineering", "Release notes", "Release operation",
            "Candidate artifact inspection", "Release verification", "Documentation", "Decision lookup", "Historical decision investigation", "Technical-debt work",
            "Historical debt investigation", "Open-question work", "Historical question investigation", "Roadmap planning", "Later roadmap plans", "Release blocking",
            "`v0.4.0`'s settings transfer: Export and Import", "Beam: the protocol's design", "The web UI's Export and Import",
            "A completed version's planning and implementation routes", "The Unraid Community Applications milestone", "`v0.7.0`: the desktop-managed web interface",
            "Historical investigation", "Security and privacy", "Platform support", "Container work"
        };

        // CLAUDE.md's section, whole: what always needs the maintainer's separate approval
        private static readonly string[] Boundaries =
        {
            "Each of these always needs separate explicit approval from the user, also inside an approved task:",
            "- tags;",
            "- releases, drafts or publication;",
            "- changes to release assets or published release bodies;",
            "- manual workflow dispatches;",
            "- workflow or job reruns;",
            "- publication recovery;",
            "- repository ruleset or hosted-repository setting changes;",
            "- genuinely material product decisions, including unresolved behavior, defaults or final user-facing terminology.",
            "",
            "Approval for one separately controlled action never carries over to another. Published release notes and published tags are immutable historical records unless a separately approved recovery action explicitly requires otherwise. "
                + "Editing a workflow file as part of an explicitly approved non-publication implementation is not automatically prohibited; a documentation-only task does not authorize it."
        };

        // ---- the rules, each a list of what is wrong ----

        private static string Part(string Document, string Heading)
        {
            Match Found = Regex.Match(Document, "(?ms)^## " + Regex.Escape(Heading) + @"\n(.*?)(?=^## |\z)");
            return Found.Success ? Found.Groups[1].Value : string.Empty;
        }

        private static List<string[]> Rows(string Text) => Part(Text, "Task routing").Split('\n')
            .Where(L => L.StartsWith("| ", StringComparison.Ordinal) && !L.StartsWith("| Task |", StringComparison.Ordinal))
            .Select(L => L.Trim().Trim('|').Split('|').Select(C => C.Trim()).ToArray()).ToList();

        private static string Name(string[] Row) => Row[0].Split(" (")[0];

        // the words an item of a cell can begin with besides a document, a rule, an item or a path
        private static readonly HashSet<string> Words = new() { "open", "record", "records", "since", "the", "then", "anything", "—", "B&T", "RP", "MP" };

        private static HashSet<string> Documents()
        {
            string Folder = DocumentationTests.Repo("docs", "ai-context");
            var Found = Directory.GetFiles(Folder, "*.md").Select(F => Path.GetFileNameWithoutExtension(F)).ToHashSet();
            Found.UnionWith(Directory.GetFiles(Path.Join(Folder, "history"), "*.md").Select(F => "history/" + Path.GetFileNameWithoutExtension(F)));
            return Found;
        }

        // the items of a cell, separated by semicolons outside parentheses
        private static IEnumerable<string> Items(string Cell)
        {
            int Depth = 0, From = 0;
            for (int At = 0; At <= Cell.Length; At++)
            {
                if (At == Cell.Length || (Cell[At] == ';' && Depth == 0))
                {
                    string Item = Cell[From..At].Trim();
                    From = At + 1;
                    if (Item.Length > 0)
                    {
                        yield return Item;
                    }
                }
                else if (Cell[At] == '(')
                {
                    Depth++;
                }
                else if (Cell[At] == ')')
                {
                    Depth--;
                }
            }
        }

        private static bool Exists(string Word, HashSet<string> Known)
        {
            string Bare = Word.Trim('`');
            string AsDocument = Bare.EndsWith(".md", StringComparison.Ordinal) ? Bare[..^3] : Bare;
            return Words.Contains(Bare) || Known.Contains(AsDocument) || Regex.IsMatch(Bare, @"^(ER-\d\d|TD-\d\d|#\d+|D\d+|v\d+\.\d+\.\d+)$")
                || (Bare.Contains('.') && File.Exists(DocumentationTests.Repo(Bare.Split('/'))));
        }

        internal static List<string> TableProblems(string Text)
        {
            var Wrong = new List<string>();
            HashSet<string> Known = Documents();
            List<string[]> All = Rows(Text);
            foreach (string Task in Tasks.Where(T => All.Count(R => Name(R) == T) != 1))
            {
                Wrong.Add("the task \"" + Task + "\" is there " + All.Count(R => Name(R) == Task) + " times");
            }
            foreach (string[] Row in All)
            {
                if (Row.Length != 4 || Row.Any(C => C.Length == 0))
                {
                    Wrong.Add(Name(Row) + ": not four filled cells");
                    continue;
                }
                foreach (string Cell in Row.Skip(1))
                {
                    // each item's first word, and each hyphenated name before a section label
                    IEnumerable<string> Named = Items(Cell).Select(I => Regex.Match(I, @"^(`[^`]+`|[^\s,']+)").Value)
                        .Concat(Regex.Matches(Cell, @"(?<![\w`./-])([a-z]+(?:-[a-z]+)+) §").Select(M => M.Groups[1].Value));
                    Wrong.AddRange(Named.Where(W => !Exists(W, Known)).Select(W => Name(Row) + ": no such destination: " + W));
                }
            }
            return Wrong;
        }

        internal static List<string> PointerProblems(string Instructions, string Router)
        {
            var Wrong = new List<string>();
            if (!Part(Instructions, "Reading order").Contains("- Then find the task's row in the routing table, `docs/ai-context/task-routing.md` (the router's §Task routing says how), and read only what it names."))
            {
                Wrong.Add("CLAUDE.md's reading order does not lead to the table");
            }
            string Section = Part(Router, "Task routing");
            if (!Section.Contains("is in `task-routing.md`, which is not loaded by itself") || !Section.Contains(Command))
            {
                Wrong.Add("the router does not say where the table is and how its tasks are listed");
            }
            if (!Part(Router, "Authority map").Contains("\n| What to read for each task | `task-routing.md` |\n"))
            {
                Wrong.Add("the router's authority map does not name the table");
            }
            List<string> Imports = Regex.Matches(Instructions, @"(?m)^@(\S+)$").Select(M => M.Groups[1].Value).ToList();
            if (!Imports.SequenceEqual(new[] { "docs/ai-context/README.md", "docs/ai-context/current-state.md" }))
            {
                Wrong.Add("CLAUDE.md imports " + string.Join(", ", Imports));
            }
            if (Regex.IsMatch(Instructions + Router, @"(?<![\w`])@(docs/ai-context/)?task-routing\.md"))
            {
                Wrong.Add("the table is imported into every session");
            }
            return Wrong;
        }

        private const string Command = "`grep -n '^| ' docs/ai-context/task-routing.md | cut -c1-110`";

        internal static List<string> BoundaryProblems(string Instructions, string Router)
        {
            string[] Lines = Part(Instructions, "Approval boundaries").Trim('\n').Split('\n');
            List<string> Wrong = Boundaries.Except(Lines).Select(L => "missing: " + L).Concat(Lines.Except(Boundaries).Select(L => "new: " + L)).ToList();
            if (!Part(Instructions, "Autonomous non-publication work").Contains("\n- an action outside the authorization;\n- any action that separately requires explicit approval (§Approval boundaries)."))
            {
                Wrong.Add("the autonomous work no longer stops at an action that needs approval");
            }
            if (!Part(Router, "Release and audit reading policy").Contains("This policy authorizes no tag, dispatch, publication, rerun or recovery (`CLAUDE.md` §Approval boundaries)."))
            {
                Wrong.Add("the release reading policy no longer says that it authorizes nothing");
            }
            return Wrong;
        }

        // ---- the table ----

        [Test]
        public void TheTable_HasEveryTaskOnce_WithFourCells_AndOnlyDestinationsThatExist()
        {
            Assert.That(Tasks.Distinct().Count(), Is.EqualTo(55), "the tasks the table had");
            Assert.That(TableProblems(Table()), Is.Empty);
            // the abbreviations the cells use are explained above the table, and the table is current authority
            Assert.That(Table(), Does.StartWith("# AI context: the task routing table\n\nAuthority: current. This file says what to read for each task."));
            Assert.That(Part(Table(), "Task routing"), Does.Contain("Read the core first.").And.Contain("\"B&T\" is `build-and-test`, \"RP\" `release-process` and \"MP\" `maintainer-procedures`.").And.Contain("\n| Task | Read | When needed | Not normally |\n"));
        }

        private static string Drop(string Text, string Start) => Regex.Replace(Text, "(?m)^" + Regex.Escape(Start) + @"[^\n]*\n", string.Empty);

        [TestCase("a route removed", "the task \"Email behavior\" is there 0 times")]
        [TestCase("the release route removed", "the task \"Release operation\" is there 0 times")]
        [TestCase("a route twice", "the task \"CI\" is there 2 times")]
        [TestCase("a document that does not exist", "Email behavior: no such destination: business-rules-setings")]
        [TestCase("a file that does not exist", "Release notes: no such destination: `.github/release-notes/v0.7.9.md`")]
        [TestCase("an emptied cell", "Platform support: not four filled cells")]
        [TestCase("no table", "the task \"Build work\" is there 0 times")]
        public void ABrokenTable_IsSeen(string What, string Expected)
        {
            string Good = Table();
            string Broken = What switch
            {
                "a route removed" => Drop(Good, "| Email behavior "),
                "the release route removed" => Drop(Good, "| Release operation "),
                "a route twice" => Good.Replace("\n| CI |", "\n| CI | `CLAUDE.md` | — | — |\n| CI |"),
                "a document that does not exist" => Regex.Replace(Good, @"(?m)^(\| Email behavior [^\n]*?)business-rules-settings", "$1business-rules-setings"),
                "a file that does not exist" => Regex.Replace(Good, @"(?m)^(\| Release notes [^\n]*?)`\.github/release-notes/v0\.7\.0\.md`", "$1`.github/release-notes/v0.7.9.md`"),
                "an emptied cell" => Regex.Replace(Good, @"(?m)^(\| Platform support \|)[^|\n]*\|", "$1 |"),
                _ => RouterAlone()
            };
            Assert.That(Broken, Is.Not.EqualTo(Good), "the broken copy differs");
            Assert.That(TableProblems(Broken), Does.Contain(Expected));
        }

        // ---- the way to it, from what every session loads ----

        [Test]
        public void ClaudeMdAndTheRouter_LeadToTheTable_WithoutLoadingIt_AndTheCommandListsEveryTask()
        {
            Assert.That(PointerProblems(Claude(), RouterAlone()), Is.Empty);
            Assert.That(Rows(RouterAlone()), Is.Empty, "the router keeps the pointer and no route");
            // what the router's command prints: one line for each task, cut at 110 characters, each still telling its task
            string[] Listed = Table().Split('\n').Where(L => L.StartsWith("| ", StringComparison.Ordinal)).Select(L => L[..Math.Min(L.Length, 105)]).ToArray();
            Assert.That(Listed, Has.Length.EqualTo(Rows(Table()).Count + 1), "the table's heading and its tasks");
            Assert.That(Listed, Is.Unique);
            Assert.That(Tasks.Where(T => !Listed.Any(L => L.StartsWith("| " + T, StringComparison.Ordinal))), Is.Empty);
        }

        [TestCase("CLAUDE.md names no table", "CLAUDE.md's reading order does not lead to the table")]
        [TestCase("the router names no table", "the router does not say where the table is and how its tasks are listed")]
        [TestCase("the authority map names no table", "the router's authority map does not name the table")]
        [TestCase("CLAUDE.md imports the table", "the table is imported into every session")]
        [TestCase("CLAUDE.md imports no router", "CLAUDE.md imports docs/ai-context/current-state.md")]
        public void ALostPointer_IsSeen(string What, string Expected)
        {
            (string Instructions, string Router) = What switch
            {
                "CLAUDE.md names no table" => (Claude().Replace("`docs/ai-context/task-routing.md`", "the router"), RouterAlone()),
                "the router names no table" => (Claude(), RouterAlone().Replace("is in `task-routing.md`", "is elsewhere")),
                "the authority map names no table" => (Claude(), Drop(RouterAlone(), "| What to read for each task ")),
                "CLAUDE.md imports the table" => (Claude().Replace("\n@docs/ai-context/current-state.md\n", "\n@docs/ai-context/current-state.md\n@docs/ai-context/task-routing.md\n"), RouterAlone()),
                _ => (Claude().Replace("\n@docs/ai-context/README.md\n", "\n"), RouterAlone())
            };
            Assert.That(PointerProblems(Instructions, Router), Does.Contain(Expected));
        }

        // ---- the approvals and the release route ----

        [Test]
        public void TheApprovalBoundaries_AndTheReleaseRoute_StandAsTheyWere()
        {
            Assert.That(BoundaryProblems(Claude(), RouterAlone()), Is.Empty);
            string[] Release = Rows(Table()).Single(R => Name(R) == "Release operation");
            foreach (string Named in new[] { "the router's (`README.md`) §Release and audit reading policy;", "RP (complete);", "history/README (complete);", "ER-25, ER-26, ER-28, ER-29;", "`v0.7.1-candidate-testing.md` (`v0.7.1`'s gates" }) // `v0.7.0`'s until §IJ
            {
                Assert.That(Release[1], Does.Contain(Named), Named);
            }
            Assert.That(Release[2], Does.Contain("MP §Candidate download and inspection, §Release verification after publication"));
        }

        [TestCase("- tags;\n", "", "missing: - tags;")]
        [TestCase("- manual workflow dispatches;\n", "", "missing: - manual workflow dispatches;")]
        [TestCase("- workflow or job reruns;\n", "", "missing: - workflow or job reruns;")]
        [TestCase("- releases, drafts or publication;\n", "- publication;\n", "missing: - releases, drafts or publication;")]
        [TestCase("always needs separate explicit approval from the user, also inside an approved task:", "needs approval:", "new: Each of these needs approval:")]
        [TestCase("- any action that separately requires explicit approval (§Approval boundaries).\n", "", "the autonomous work no longer stops at an action that needs approval")]
        [TestCase("This policy authorizes no tag, dispatch, publication, rerun or recovery (`CLAUDE.md` §Approval boundaries).", "", "the release reading policy no longer says that it authorizes nothing")]
        public void AWeakenedBoundary_IsSeen(string Text, string Instead, string Expected)
        {
            Assert.That(Claude() + RouterAlone(), Does.Contain(Text));
            Assert.That(BoundaryProblems(Claude().Replace(Text, Instead), RouterAlone().Replace(Text, Instead)), Does.Contain(Expected));
        }

        // ---- record §HP ----

        private static string Record() => PublicationTests.RecordHP();

        // §HP without the blocks it moved out of the core, which keep the former text as it was
        private static string Written() => Record()[..Record().IndexOf("**The text moved from the core**", StringComparison.Ordinal)];

        private static string Paragraph(string Lead)
        {
            int Start = Written().IndexOf("\n" + Lead, StringComparison.Ordinal);
            Assert.That(Start, Is.GreaterThan(0), Lead);
            string From = Written()[(Start + 1)..];
            Match Next = Regex.Match(From, @"\n\*\*[^\n]*\*\*");
            return Next.Success ? From[..Next.Index] : From;
        }

        [Test]
        public void RecordHP_FollowsHO_InItsFile_HasNoPlaceholderOrPrivateValue_AndClaimsNoLaterStep()
        {
            string File = Read("docs", "ai-context", "history", "validation", "hi_v0.7.0.md");
            Assert.That(Regex.Matches(File, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value), Is.EqualTo(new[] { "HI", "HJ", "HK", "HL", "HM", "HN", "HO", "HP" }));
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(File), Is.LessThan(250_000));
            Assert.That(Written().Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            Assert.That(Record(), Does.Not.Contain("TBM-").And.Not.Match("@[A-Z]+@").And.Not.Contain("/home/"), "every placeholder filled, no home folder");
            Assert.That(Regex.Matches(Record(), @"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").Select(M => M.Value), Is.Empty, "no address");
            Assert.That(Regex.IsMatch(Record(), @"[\w.+-]+@[\w-]+\.[a-z]{2,}"), Is.False, "no e-mail address");
            int Controls = Regex.Matches(Record(), @"(?m)^\| WP\d{2} \| [^|\n]+ \| [^|\n]+ \|$").Count;
            Assert.That(Controls, Is.GreaterThanOrEqualTo(10));
            Assert.That(Paragraph("**The negative controls** [V]"), Does.Contain($"(WP01 to WP{Controls:00};"));
            Assert.That(Read("docs", "ai-context", "history", "README.md"), Does.Contain($"the negative controls WP01 to WP{Controls:00};").And.Contain("\n| §HP, with the text moved from "));
            Assert.That(V070PlanTests.Claims(Written()).Concat(V070CuratedNotesTests.GateClaims(Written())), Is.Empty);
            Assert.That(Paragraph("**The approvals** [V]"), Does.Contain("\"G7 has NOT been authorized.\"").And.Contain("Not authorized by it, and not done: the pre-tag dry run (G7), a dispatch, a rerun, another candidate, the tag, a release, a publication,"));
        }

        [Test]
        public void RecordHP_HasPR265sCompletion_TheReviewsFindings_AndThePublishedStateUnchanged()
        {
            Assert.That(Paragraph("**PR #265's checks and merge** [V]"), Does.Contain("the head `8797e5c4c685ec0d8c295b378c021dec2c14bb8f`")
                .And.Contain("CI #611 (49534706780, `pull_request`, attempt 1, 11:58:31 to 12:08:01 UTC)").And.Contain("It was merged on 2026-12-15 at 12:08:47 UTC as `1fff98e6c3d9d4b413dd36860b4a12a6073f71db` (parents `9740232` and `8797e5c`)")
                .And.Contain("Post-merge CI #612 (49536535213, `push`, attempt 1, 12:08:51 to 12:18:04 UTC) passed in both jobs").And.Contain("With it `v0.7.0`'s curated notes (D201, G6) are complete."));
            Assert.That(Paragraph("**The cleanup** [V]"), Does.Contain("the branch `v0.7.0/g6-curated-notes`, which held no commit `master` lacked").And.Contain("the one stash of 2026-11-28 was kept"));
            Assert.That(Paragraph("**What the review found** [V]"), Does.Contain("a route removed whose documents another route also names").And.Contain("a misspelled document name in a route").And.Contain("`CLAUDE.md`'s pointer lost").And.Contain("an approval boundary removed or weakened"));
            Assert.That(Paragraph("**The packet seen once** [V]"), Does.Contain("its cause is not established").And.Contain("It is not classified as a defect of Campertron."));
            Assert.That(Paragraph("**The published state** [V]"), Does.Contain("19 tags, none `v0.7`; 17 releases, no draft; `v0.6.1` Latest (release 479468453, immutable, 17 assets,")
                .And.Contain("`latest`, `0.6` and `0.6.1` at `sha256:61f32d4afc3219bc905baef44dc281a03917ba872637655d2c87f8544274fff8`").And.Contain("Unchanged since §HO."));
        }

        [Test]
        public void TheSizes_AreMeasured_AndTheCoreStaysBelowItsLimits_WithoutTheTable()
        {
            string[] Core = { Claude(), RouterAlone(), Current() };
            int Total = Core.Sum(T => T.Length);
            Assert.That(Total, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Assert.That(126_000 - Total, Is.GreaterThanOrEqualTo(3_850), "at least the margin §GS left (3,850)");
            Assert.That(Core.SelectMany(T => T.Split('\n')).Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no core line over 1,000 characters");
            Assert.That(RouterAlone().Length, Is.LessThan(Table().Length), "the table, the larger part, is not loaded by itself");
            // the record's own numbers agree with one another: before, after, the difference
            string Sizes = Paragraph("**The measured sizes** [V]");
            int[] Row(string Name) => Regex.Match(Sizes, @"(?m)^\| " + Name + @" \| ([\d,]+) \| ([\d,]+) \| ([\d,]+) (?:less|more) \|$").Groups.Cast<Group>().Skip(1).Select(G => int.Parse(G.Value.Replace(",", ""))).ToArray();
            int[][] Parts = { Row("`CLAUDE.md`"), Row("the router"), Row("`current-state.md`") };
            int[] Sum = Row("the core, loaded into every session");
            Assert.That(Sum[0], Is.EqualTo(121_120).And.EqualTo(Parts.Sum(P => P[0])), "as §HO left it");
            Assert.That(Sum[1], Is.EqualTo(Parts.Sum(P => P[1])));
            Assert.That(Sum[2], Is.EqualTo(Sum[0] - Sum[1]).And.GreaterThan(30_000));
            Assert.That(Parts.Select(P => P[2]), Is.EqualTo(Parts.Select(P => Math.Abs(P[0] - P[1]))));
        }

        [Test]
        public void TheCurrentState_AuthorizedTheMaintenanceAlone_NamedG7Next_UntilHQ_AndTheMovedTextIsKept()
        {
            string Now = Current();
            string Position = PublicationTests.MovedHQ("Roadmap position: authorized now, not authorized and what is next");
            // (as the current state said it from §HP until §HQ, which moved each place it rewrote; V070PublicationTests reads it since)
            Assert.That(PublicationTests.MovedHQ("The top: Last verified"), Does.Contain("Last verified: 2026-12-15 UTC (after the routing table's move, §HP; earlier ones: §HO back to §DE; former text: §HP)."));
            Assert.That(PublicationTests.ChangesSinceV061UntilHQ(), Does.Contain("- **The routing table a file of its own, `task-routing.md` (documentation maintenance before G7):** PR #266; §HP.\n")
                .And.Contain("PR #265's merge is recorded in §HP; PR #266's is owed to the next record. The earlier ones: §GF to §HO."));
            Assert.That(Position.Split('\n').Single(L => L.StartsWith("- Authorized now", StringComparison.Ordinal)), Is.EqualTo(
                "- Authorized now (the maintainer's approval, by the instruction of 2026-12-15 UTC, after Microsoft 365 Copilot's review of G6's report): the routing table's move out of the core, its checks, tests and records (§HP), their pull request and its merge; then stop for Microsoft 365 Copilot's review."));
            Assert.That(Position, Does.Contain("  Not authorized and not begun: the pre-tag dry run (G7), the tag (G8), a rerun, another dispatch, publication recovery,")
                .And.Contain("- Next: Microsoft 365 Copilot's review of this report, then the pre-tag dry run (G7, one manual dispatch on this pull request's merge: `v0.7.0-candidate-testing.md`), with its own approval;"));
            Assert.That(V070PlanTests.Claims(PublicationTests.StateUntilHQ()).Concat(V070CuratedNotesTests.GateClaims(PublicationTests.StateUntilHQ())), Is.Empty);
            Assert.That(V070PublicationTests.Claims(Now), Is.Empty);
            Match Baseline = Regex.Match(PublicationTests.MovedHQ("Repository: the validation baseline"), @"- The \.NET validation baseline since §HP: ([\d,]+) tests \(([\d,]+) unit, ([\d,]+) GUI, ([\d,]+) web;");
            Assert.That(Baseline.Success, Is.True);
            string Totals = Read("docs", "ai-context", "test-coverage.md");
            Assert.That(Totals, Does.Contain("counted the same way: " + Baseline.Groups[2].Value + ", " + Baseline.Groups[3].Value + " and " + Baseline.Groups[4].Value + " cases in 239, 52 and 69 classes; 10 new test methods (26 cases)"), "test-coverage's account of §HP");
            Assert.That(Baseline.Groups[1].Value, Is.EqualTo("8,278"));
            // the labels, and the seven blocks §HP moved, each verified by its SHA-256
            Assert.That(RouterAlone(), Does.Contain("decisions D211, technical debt TD-101, open questions #69, validation records §IN, §IO and so on"));
            Assert.That(Read("docs", "ai-context", "history", "README.md"), Does.Contain("A new record takes the next free label: §IN, §IO and so on; D211; R9; TD-101; #69; ER-56; business rule §56."));
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record()), Is.EqualTo(7), "§HP holds four blocks of the current state, one of the router and two of CLAUDE.md");
            Assert.That(PublicationTests.MovedHP("Reading order: the routing table"), Does.StartWith("- Then read only what the router's routing table names for the task."));
        }
    }
}
