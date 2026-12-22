using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // The records and scope lock of `v0.6.1`, container-aware Beam (D188, record §GM), read as files of the repository: D188 is
    // recorded, indexed and routed and amends D148, D154 and D187 without rewriting them; the one approved exception to "never a
    // wildcard" is a container's receiver on the fixed TCP port 8791, a native wildcard still refused; the bound and the
    // advertised endpoint are separate and no request chooses the bind; the safe host candidate has every approved condition;
    // the host and the port are values of one receive, never saved; the native interfaces and Beam's limits are unchanged; the
    // template gains its Beam receive port on bridge, not done yet, and the image `EXPOSE 8791`, done since §GO; `v0.6.1` is the
    // patch release, its twelve steps in order, its readiness next, every gate separate; since §GN the library part and since
    // §GO the adapters, the image's metadata, the guides and the release smoke test are implemented, on master only, nothing
    // published; the Unraid milestone is paused with Phases D and E stopped and nothing submitted; the plan's corrected facts
    // (secret precedence, the cache folder, the two users, a read-only root); §GM's evidence A to K, its redaction and its
    // moved text; §GN's and §GO's moved and replaced text; the core's headroom. Read-only; nothing is run, fetched or written.
    // (What the guides say of a container's Beam, and §GO's own evidence: BeamContainerDocumentsTests.)
    public class BeamContainerScopeTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Plan() => Read("docs", "ai-context", "v0.6.1-plan.md");
        private static string UnraidPlan() => Read("docs", "ai-context", "unraid-ca-plan.md");
        private static string Current() => Read("docs", "ai-context", "current-state.md");
        private static string Roadmap() => Read("docs", "ai-context", "roadmap-plans.md");
        private static string Gm() => PublicationTests.RecordGM();
        private static string Gn() => PublicationTests.RecordGN();
        // the stated text of a record: its own lines, without the blocks it quotes as moved and without the rows of its negative
        // controls' table, each of which names a false statement on purpose
        internal static string Stated(string Record_) => string.Join("\n", Record_.Split('\n').Where(L => !L.StartsWith("  >", StringComparison.Ordinal) && !Regex.IsMatch(L, @"^\| (BC|LC|AC)\d+[a-z]? \|")));

        private static string D188()
        {
            Match Found = Regex.Match(Read("docs", "ai-context", "history", "decision-log-d181.md"), @"\n### D188\n(.*?)(?=\n### D\d+\n|$)", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, "D188's record exists");
            return Found.Groups[1].Value;
        }

        // a numbered point of D188, with its continuation lines
        private static string Point(int Number)
        {
            Match Found = Regex.Match(D188(), @"(?<=\n)\(" + Number + @"\) [^\n]*(\n  [^\n]*)*");
            Assert.That(Found.Success, Is.True, "D188 (" + Number + ")");
            return Found.Value;
        }

        // an engineering rule's text
        private static string Rule(int Number)
        {
            Match Found = Regex.Match(Read("docs", "ai-context", "engineering-rules.md") + "\n### ER-", @"\n### ER-" + Number + @" [^\n]*\n(.*?)(?=\n### ER-)", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, "ER-" + Number);
            return Found.Groups[1].Value;
        }

        // the paragraph D188 added to a rule: from its "Since D188" to the rule's "After changing it" line or its next bullet
        private static string Amendment(int Number)
        {
            Match Found = Regex.Match(Rule(Number), @"(?<=\n)(  |- )Since D188 [^\n]*(\n  [^\n]*)*");
            Assert.That(Found.Success, Is.True, "ER-" + Number + "'s D188 paragraph");
            return Found.Value;
        }

        // the text of a second-level section of a document, without its heading
        private static string Part(string Document, string Heading)
        {
            Match Found = Regex.Match(Document + "\n## ", "\n## " + Regex.Escape(Heading) + "\n(.*?)(?=\n## )", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, "the section \"" + Heading + "\" exists");
            return Found.Groups[1].Value;
        }

        // every text that states the correction, its scope or the milestone's state
        internal static IEnumerable<(string Name, string Text)> Statements() => new[]
        {
            ("v0.6.1-plan.md", Plan()), ("unraid-ca-plan.md", UnraidPlan()), ("D188", D188()), ("§GM", Stated(Gm())), ("§GN", Stated(Gn())), ("§GO", Stated(PublicationTests.RecordGO())), ("current-state.md", Current()), ("roadmap-plans.md", Roadmap()),
            ("ER-49", Amendment(49)), ("ER-50", Amendment(50)), ("ER-51", Amendment(51)),
        };

        // a claim: a match whose own sentence, from its start to the match's end, neither denies it nor makes it a condition
        internal static List<string> Claims(IEnumerable<(string Name, string Text)> Texts, string Pattern)
        {
            var Found = new List<string>();
            foreach ((string Name, string Text) in Texts)
            {
                foreach (Match Claim in Regex.Matches(Text, Pattern, Loose))
                {
                    Match? Break = Regex.Matches(Text.Substring(0, Claim.Index), @"[.;:] |\n").LastOrDefault();
                    int Start = Break == null ? 0 : Break.Index + Break.Length;
                    string Sentence = Text.Substring(Start, Claim.Index + Claim.Length - Start);
                    if (!Regex.IsMatch(Sentence, @"\b(no|not|never|nothing|none|neither|nor|without|until|after|once|when|unless|before|if|only|whether|stays?|remains?)\b", Loose)) { Found.Add(Name + ": " + Sentence); }
                }
            }
            return Found;
        }

        internal static bool IsClaim(string Sentence, string Pattern) => Claims(new[] { ("a sentence", Sentence) }, Pattern).Count == 1;

        [Test]
        public void D188_IsRecordedIndexedAndRouted_AndAmendsD148D154AndD187WithoutRewritingThem()
        {
            string Record_ = D188();
            Assert.That(Record_, Does.StartWith("**Decision:** **Container-aware Beam is approved as the patch release `v0.6.1`, and its scope is locked:")
                .And.Contain("A records and scope-lock decision only: it changes no product file, and nothing of it is implemented.")
                .And.Contain("\"This is a records-and-scope-lock task only.\"").And.Contain("\"Do not implement the Beam correction.\"").And.Contain("**Evidence:**").And.Contain("**Stated rationale:**"));
            Assert.That(Regex.Matches(Record_, @"(?<=\n)\((\d+)\) ").Select(M => int.Parse(M.Groups[1].Value)), Is.EqualTo(Enumerable.Range(1, 21)), "D188's points, 1 to 21 in order");
            // the amendment names each record it changes, its prior state and the exact scope, and rewrites none
            string Amends = Point(20);
            Assert.That(Amends, Does.StartWith("(20) **What it amends, each record kept as it was written:** D148 (2), which fixed a receiver's binding to loopback or one chosen address and so assumed that the bound endpoint is the advertised one: narrowed by the container scope of (5), unchanged on a native host.")
                .And.Contain("D154 (and D150, D151 for the flow they share), whose receiver shows the listener's bound endpoints and whose page takes \"no address of the web host\": amended for the container scope by (4) and (7), its rule that no request field is the listener's bind authority kept.")
                .And.Contain("D187 (2), \"No product release\": superseded, a container product defect is proven and `v0.6.1` is required.")
                .And.Contain("D187 (3) and (5), \"Beam in the first template\" out of scope and \"no Beam port\": superseded by (12).")
                .And.Contain("ER-49, ER-50 and ER-51 carry the amendment as rules that take effect with the implementation."));
            string Log132 = Read("docs", "ai-context", "history", "decision-log-d132.md"), Log181 = Read("docs", "ai-context", "history", "decision-log-d181.md");
            Assert.That(Log132, Does.Not.Contain("D188"), "D148's and D154's records are as they were written");
            Assert.That(Regex.Match(Log181, @"\n### D187\n(.*?)(?=\n### D188\n)", RegexOptions.Singleline).Groups[1].Value, Does.Not.Contain("D188").And.Contain("(2) **No product release:**").And.Contain("no secret variable; no Beam port;"),
                "D187's record is as it was written");
            // the index: D188's row, and the three rows it changes
            string Index = Read("docs", "ai-context", "decisions.md");
            // (the index's range and next free ID since §GV: V061WordingTests)
            // (its status until §HF "current (approved; on `master` since §GN and §GO, readiness §GP, unpublished; amends D148, D154
            // and D187)", changed by D194, record §HF: UnraidMilestoneCompleteTests)
            Assert.That(Index, Does.Contain("| D188 | Container-aware Beam approved as the patch release `v0.6.1`, its scope locked").And.Contain("twelve steps; §GM to §GP | 2026-12-09 |")
                .And.Contain("| 2026-12-09 | current (published, §HB; amends D148, D154, D187; (12) superseded by D194) | D189 (the Send step); D194 (the port optional) | `v0.6.1-plan.md`; `unraid-ca-plan.md`; ER-49, ER-50, ER-51; `current-state.md` §Roadmap position | [D188](history/decision-log-d181.md#d188) |"));
            Assert.That(PublicationTests.RecordHF(), Does.Contain("its status until §HF \"current (approved; on `master` since §GN and §GO, readiness §GP, unpublished; amends D148, D154 and D187)\""));
            foreach ((string Id, string Status) in new[] { ("D148", "narrowed"), ("D154", "refined"), ("D187", "narrowed") })
            {
                string Row = Index.Split('\n').Single(L => L.StartsWith("| " + Id + " |", StringComparison.Ordinal));
                string[] Cells = Row.Split(" | ");
                Assert.That(Cells[^4], Does.StartWith(Status + " ("), Id + "'s status");
                Assert.That(Cells[^3], Does.Contain("D188"), Id + " is changed by D188");
            }
            Assert.That(Index.Split('\n').Single(L => L.StartsWith("| D187 |", StringComparison.Ordinal)), Does.Contain("| narrowed (D188 supersedes \"no product release\" and \"no Beam port\") | D188 |"));
            // the router, the history index and the plan's own authority
            string Router = DocumentationTests.Router();
            // (the authority row as it was until §GT, moved unchanged there; since §GT the fragment beside the documents)
            Assert.That(PublicationTests.MovedGT("The router's authority map: `v0.6.1`"), Does.Contain("its readiness assessment, release notes' draft and candidate plan; its evidence: records §GM to §GS | `v0.6.1-plan.md`; `v0.6.1-readiness.md`; `v0.6.1-release-notes-draft.md` (a draft); `v0.6.1-candidate-testing.md` (a plan) |"));
            Assert.That(PublicationTests.MovedGU("The router's authority map: `v0.6.1`"), Does.Contain("candidate #242's acceptance and its curated notes (D190); its evidence: records §GM to §GT |"), "until §GU");
            Assert.That(PublicationTests.MovedGV("The router's authority map: `v0.6.1`"), Does.Contain("candidate #242's acceptance and its curated notes (D190), D191; its evidence: records §GM to §GU |"), "until §GV");
            Assert.That(PublicationTests.MovedGW("The router's authority map: `v0.6.1`"), Does.Contain("candidate #242's acceptance and its curated notes (D190), D191, D192; its evidence: records §GM to §GV |"), "until §GW");
            Assert.That(PublicationTests.MovedGX("The router's authority map: `v0.6.1`"), Does.Contain("candidate #242's acceptance and its curated notes (D190), D191, D192, TD-89; its evidence: records §GM to §GW |"), "until §GX");
            Assert.That(PublicationTests.MovedGY("The router's authority map: `v0.6.1`"), Does.Contain("candidate #242's acceptance and its curated notes (D190), D191, D192, TD-89, candidate #245; its evidence: records §GM to §GX |"), "until §GY");
            Assert.That(PublicationTests.MovedGZ("The router's authority map: `v0.6.1`"), Does.Contain("candidate #242's acceptance and its curated notes (D190), D191, D192, TD-89, candidate #245, TD-90; its evidence: records §GM to §GY |"), "until §GZ");
            Assert.That(PublicationTests.MovedHA("The router's authority map: `v0.6.1`"), Does.Contain("candidate #242's acceptance and its curated notes (D190), D191, D192, TD-89, candidate #245, TD-90; its evidence: records §GM to §GZ |"), "until §HA");
            Assert.That(Router, Does.Contain("`decisions.md` (the index of D1 to D210 and R1 to R8;")
                .And.Contain("| `v0.6.1`, container-aware Beam (D188 to D193; published; this row's former text: record §HO) | `v0.6.1-plan.md` (records §GM to §HE); `v0.6.1-readiness.md`; `v0.6.1-release-notes-draft.md` (a draft); `v0.6.1-candidate-testing.md` (a plan); `.github/release-notes/v0.6.1.md` (the fragment) |")
                .And.Contain("New records take the next free label: decisions D211, technical debt TD-101, open questions #69, validation records §IJ, §IK and so on (in `history/validation/ih_v0.7.1.md`, started when `ia_v0.7.1.md` passed"));
            // (the two rows as they stood until §HO, which moved them at v0.6.1's completion; its route is the completed versions' since)
            Assert.That(PublicationTests.MovedHO("The router's authority map: `v0.6.1`"), Does.StartWith("| `v0.6.1`, container-aware Beam (D188): the proven container Beam defect, the approved design").And.Contain("candidate #242's acceptance and its curated notes (D190), D191, D192, TD-89, candidate #245, TD-90, D193, the pre-tag dry run #246, the tag and the publication, the README's and the site's edits after it and the site's deployment; its evidence: records §GM to §HE | `v0.6.1-plan.md`; `v0.6.1-readiness.md`; `v0.6.1-release-notes-draft.md` (a draft); `v0.6.1-candidate-testing.md` (a plan); `.github/release-notes/v0.6.1.md` (the fragment) |"));
            Assert.That(PublicationTests.MovedHO("The router's route: `v0.6.1`"), Does.StartWith("| `v0.6.1`: container-aware Beam (D188; the container receive scope, the advertised endpoint, the image's port 8791, the template's Beam receive port;").And.Contain("| `v0.6.1-plan.md` (complete); `v0.6.1-readiness.md`; ER-49 to ER-51 (their D188, D189 paragraphs);"));
            string History = Read("docs", "ai-context", "history", "README.md");
            Assert.That(History, Does.Contain("§BA to §II in `validation/`").And.Contain("decisions D1 to D210 and recommendations R1 to R8").And.Contain("A new record takes the next free label: §IJ, §IK and so on; D211;")
                .And.Contain("| §GM, with the text moved from `../current-state.md` on 2026-12-09 UTC at its end (each block with its bytes and SHA-256) | `v0.6.1`'s records and scope lock, container-aware Beam (D188, PR #237):"));
            Assert.That(Read("docs", "ai-context", "history", "validation", "gi_v0.6.0.md"), Does.Contain("\n### GM. `v0.6.1`'s records and scope lock: container-aware Beam (D188), with PR #236's completion and the Unraid milestone's evidence since it\n").And.Contain("\n### GN. `v0.6.1`'s library pull request: container-aware Beam receiving (D188), with PR #237's completion\n")
                .And.Contain("\n### GO. `v0.6.1`'s adapters, container metadata, documentation and release Beam smoke test (D188), with PR #238's completion\n").And.Not.Contain("\n### GP."));
            Assert.That(Plan(), Does.StartWith("# `v0.6.1`: container-aware Beam, its scope lock and its plan (D188)\n\nAuthority: current.")
                .And.Contain("A plan and a scope lock, not an implementation:").And.Contain("and `v0.6.1` does not exist."));
        }

        [Test]
        public void TheWildcardException_IsOnlyAContainersReceiverOn8791_AndANativeWildcardStaysRefused()
        {
            string Bind = Point(5);
            Assert.That(Bind, Does.StartWith("(5) **The container-only wildcard binding:** only when Campertron's authoritative container detection is true (`Load.InContainer()`, handed to Beam by its host, never read by the network layer), a receiver may bind the IPv4 wildcard and, where the system has IPv6, the IPv6 wildcard, each on the fixed container TCP port 8791, an IPv6 socket staying IPv6-only.")
                .And.Contain("On a native host a wildcard stays refused, whoever asks.")
                .And.Contain("The exception is narrow and explicit: the container's runtime and the deliberate publication of the port decide who can reach it; no general wildcard listener and no network behavior driven by an arbitrary environment value is permitted;")
                .And.Contain("its pairing code, its connection and failed-proof limits, its pause, its timeout, its cancellation and its one transfer are unchanged."));
            // ER-49: the rule as it was, and the one exception after it
            string Rule49 = Rule(49), Since = Amendment(49);
            Assert.That(Rule49, Does.Contain("never a wildcard, multicast, broadcast, mapped, zoned or link-local IPv6 address, whoever asks; IPv6 sockets IPv6-only; no address-reuse option; ports 1024 to 65535, 8791 only recommended"), "the rule's own words are kept");
            Assert.That(Since, Does.StartWith("  Since D188 (approved on 2026-12-09 for `v0.6.1`, record §GM; **in the library since §GN**: `BeamScope.Container`, the host's word in `BeamBinding.Resolve` and `BeamListenerOptions.InContainer`, `BeamAddresses.Wildcards`; **in the applications since §GO**: the web UI and the interactive console hand their `BeamApplication` `Load.InContainer()`'s word, the desktop GUI a fixed false, and the image's `EXPOSE` names 8791 beside 8790, publishing neither) one exception to \"never a wildcard\" is approved, explicit and narrow: the **container receive scope**.")
                .And.Contain("It exists only when Campertron's authoritative container detection is true (`Load.InContainer()`, handed to Beam by its host as a value; the network layer still names no environment).")
                .And.Contain("each on the fixed container TCP port 8791, an IPv6 socket IPv6-only as before")
                .And.Contain("on a native host a wildcard stays refused, whoever asks, and the two native scopes stay exactly as above")
                .And.Contain("no general wildcard listener, and no network behavior driven by an arbitrary environment value, a request, a header or a setting")
                .And.Contain("who can reach the port is decided by the container runtime's deliberate publication of it (the Unraid template's \"Beam receive port\"), never by Campertron, which publishes, probes and infers nothing")
                .And.Contain("the bound endpoints are internal and are never the advertised endpoint (ER-50)")
                .And.Contain("every limit above is unchanged (one session, 20 connections, 5 failed proofs, the second's pause, the 10 minutes, the port closed and the code cleared at the first right proof, one transfer, Stop and disposal releasing the port)."));
            Assert.That(Read("CLAUDE.md").Split('\n').Single(L => L.StartsWith("- ER-49 ", StringComparison.Ordinal)),
                Does.Contain("never a wildcard, multicast, broadcast, mapped or zoned one").And.EndWith("D188 (§GN, §GO): only in a container a receiver may bind a wildcard on the fixed TCP port 8791; a native wildcard stays refused."));
            // (the index line as it was until the adapters' pull request is in §GO)
            Assert.That(PublicationTests.MovedGO("The invariant index: ER-49"), Does.EndWith("D188 (library: §GN; no application yet): only in a container a receiver may bind a wildcard on the fixed TCP port 8791; a native wildcard stays refused."));
            Assert.That(Part(Plan(), "The approved design (D188)"), Does.Contain("- **The container-only wildcard bind (5):** only when `Load.InContainer()` is true,").And.Contain("A native wildcard stays refused, whoever asks. No general wildcard listener; no network behavior from an arbitrary environment value."));
            // no text allows a wildcard on a native host or in general
            const string Native = @"\b(a |the )?(native (host|computer)|every host|any host)s?\b[^.\n;]{0,30}\b(may|can|is allowed to) bind (a|the|any) wildcard\b|\b(a |the )?wildcard\b[^.\n;]{0,20}\b(is|are) (allowed|permitted|accepted)\b[^.\n;]{0,30}\b(on a native host|on every host|in general|everywhere)\b|\b(a )?general wildcard listeners? (is|are) (allowed|permitted)\b";
            Assert.That(Claims(Statements(), Native), Is.Empty);
            Assert.That(IsClaim("On a native host a wildcard is permitted everywhere.", Native), Is.True);
            Assert.That(IsClaim("A native host may bind a wildcard.", Native), Is.True);
            Assert.That(IsClaim("No general wildcard listener is permitted.", Native), Is.False, "a denial is no claim");
        }

        [Test]
        public void TheBoundAndTheAdvertisedEndpoint_AreSeparate_AndNoRequestChoosesTheBind()
        {
            Assert.That(Point(4), Is.EqualTo("(4) **Bound and advertised endpoints are separate.** The bound endpoint is where the listener's sockets are: internal, an implementation detail. The advertised endpoint is the externally reachable host address and the externally mapped port: it alone is the displayed endpoint, the copied endpoint and the endpoint a sender is told to use. In the container scope a bound address is never shown as the address another computer should use."));
            Assert.That(Point(3), Does.Contain("Beam's model has one endpoint.").And.Contain("Behind a network address translation the two differ: the only address a bridge container can bind is its own, which no other computer can reach.")
                .And.Contain("Neither the template alone (it cannot make the page show another address) nor the product alone (nothing reaches an unpublished port) corrects it."));
            Assert.That(Point(6), Is.EqualTo("(6) **One container receive mode:** in a container Beam offers neither \"This computer only\" nor \"Local network\", no list of the container's interfaces and no Docker bridge address: one published-port receive flow. Campertron never lists, recommends, copies or advertises a Docker-internal address by itself."));
            // ER-50: the five endpoints told apart, native unchanged, and D154's protection kept
            string Since = Amendment(50);
            Assert.That(Since, Does.StartWith("  Since D188 (approved on 2026-12-09 for `v0.6.1`, record §GM; **in the library since §GN**: `BeamReceiveFlow.StartInContainer` and `Shown`, `BeamContainerRules`, the container part of `BeamFlowWording`; **in the applications since §GO**, which settled those words: the web UI's page and the interactive console start the container receive in a container and the native one everywhere else, and show and copy only what the flow's view gives) five endpoints are told apart.")
                .And.Contain("The **bound endpoint** is where the listener's sockets are, internal. The **advertised endpoint** is the externally reachable host address and the externally mapped port.")
                .And.Contain("In the container receive scope (ER-49) the **displayed endpoint**, the **copied endpoint** and the **sender endpoint** (what a person is told to type at the sender) are the advertised endpoint, never a bound one; on a native host all five stay the one chosen address and port, as above.")
                .And.Contain("in a container no Docker-internal address (the container's own, its bridge's or any address inside a subnet attached to the container's interfaces) is listed, recommended, shown, copied or advertised by Campertron itself, and no scope question or interface list is shown: one published-port receive flow.")
                .And.Contain("A request never chooses the bind address (D154, kept)."));
            Assert.That(Rule(50), Does.Contain("A Local network address only from the list read on the person's action, by its exact text, never from a request.").And.Contain("No address of the web host for Beam (the web suite's endpoint test)"), "the rule's own words are kept");
            Assert.That(Read("CLAUDE.md").Split('\n').Single(L => L.StartsWith("- ER-50 ", StringComparison.Ordinal)),
                Does.EndWith("no address of the host. D188: a container shows and copies only the advertised endpoint, never a Docker-internal one. D189 (§GQ): Send asks where the receiver is; nothing listed or saved."));
            Assert.That(PublicationTests.MovedGQ("The invariant index: ER-50"), Does.EndWith("no address of the host. D188 (§GN, §GO): a container shows and copies only the advertised endpoint, never a Docker-internal one."), "as the index said it from §GO until §GQ");
            Assert.That(PublicationTests.MovedGO("The invariant index: ER-50"), Does.EndWith("no address of the host. D188 (library: §GN): a container shows and copies only the advertised endpoint, never a Docker-internal one."));
            string Design = Part(Plan(), "The approved design (D188)");
            Assert.That(Design, Does.Contain("- **Bound and advertised endpoints (4):** the bound endpoint is internal; the advertised endpoint (the externally reachable host address and the externally mapped port) alone is displayed, copied and given to the sender. In the container scope a bound address is never shown as the address to use.")
                .And.Contain("- **One container receive mode (6):** no \"This computer only\", no \"Local network\", no list of the container's interfaces, no Docker bridge address: one published-port receive flow. No Docker-internal address is listed, recommended, copied or advertised by Campertron itself.")
                .And.Contain("It fills an editable field and is never authority to bind; a request never chooses the bind address."));
            // no text makes a request the bind authority, or has Campertron show a Docker-internal address by itself
            const string FromRequest = @"\b(a |the )?(request|Host header|request's Host|Origin|forwarded (Host|header|address))\b[^.\n;]{0,30}\b(chooses|decides|selects|gives|supplies|is) the bind (address|authority)\b|\bbinds? (to )?the (request's|Host header's) (address|host)\b";
            Assert.That(Claims(Statements(), FromRequest), Is.Empty);
            Assert.That(IsClaim("The request's Host chooses the bind address.", FromRequest), Is.True);
            Assert.That(IsClaim("A request never chooses the bind address.", FromRequest), Is.False);
            const string Internal = @"\b(Campertron|the page|the web UI|the console|it)\b[^.\n;]{0,20}\b(shows?|lists?|offers?|recommends?|copies|advertises?|displays?|pre-?fills?)\b[^.\n;]{0,40}\bDocker-internal address(es)?\b[^.\n;]{0,20}\b(automatically|by itself|by default)\b";
            Assert.That(Claims(Statements(), Internal), Is.Empty);
            Assert.That(IsClaim("In a container Campertron shows the Docker-internal address automatically.", Internal), Is.True);
            Assert.That(IsClaim("Campertron never lists, recommends, copies or advertises a Docker-internal address by itself.", Internal), Is.False);
        }

        [Test]
        public void TheSafeHostCandidate_HasEveryApprovedCondition_AndNothingIsResolvedOrProbed()
        {
            string Candidate = Point(7);
            Assert.That(Candidate, Does.StartWith("(7) **The advertised host's default, the web UI in a container only:** a candidate is taken only from the signed-in owner's POST that opens the receiver's choices, after the Host check, the Origin check, the sign-in and the antiforgery check; a forwarded Host counts only when the existing trusted-proxy processing accepted it."));
            foreach (string Condition in new[] { "It must be an IP literal, never a name;", "not a wildcard, loopback, multicast, broadcast, documentation or reserved address;", "not IPv4 or IPv6 link-local;", "not mapped or zoned;", "private-use;",
                "and outside every subnet attached to the container's own interfaces.", "If the interfaces cannot be read, no candidate is offered.",
                "The candidate is a convenience that fills an editable field: it is never authority to bind, and a request never chooses the bind address (D154's protection, kept).",
                "A name, `localhost`, an unsuitable address or an untrusted value gives no candidate.", "No name is resolved, the network is not probed, and no address is inferred from an arbitrary header." })
            {
                Assert.That(Candidate, Does.Contain(Condition), Condition);
            }
            Assert.That(Amendment(50), Does.Contain("Only the web UI in a container may fill the advertised host by itself, and only from the signed-in owner's POST that opens the receiver's choices, after the Host, Origin, sign-in and antiforgery checks (a forwarded Host only as the trusted-proxy processing accepted it), when it is an IP literal that is usable, private-use, neither loopback nor link-local nor mapped nor zoned, and outside every subnet attached to the container's interfaces; else, or when the interfaces cannot be read, the field is empty.")
                .And.Contain("No name is resolved and nothing is probed."));
            Assert.That(Part(Plan(), "The approved design (D188)"), Does.Contain("- **The safe host candidate (7), the web UI in a container only:** from the signed-in owner's POST that opens the receiver's choices, after the Host, Origin, sign-in and antiforgery checks; a forwarded Host only as the trusted-proxy processing accepted it; an IP literal, never a name; not a wildcard, loopback, multicast, broadcast, documentation or reserved address; not IPv4 or IPv6 link-local; not mapped or zoned; private-use; outside every subnet attached to the container's interfaces; none when the interfaces cannot be read.")
                .And.Contain("No name is resolved, nothing is probed, and no arbitrary header is read."));
            const string Probing = @"\b(Campertron|it|the receiver|the page)\b[^.\n;]{0,20}\b(probes|scans|resolves|looks up|discovers|guesses|infers)\b[^.\n;]{0,40}\b(the network|the mapping|the host port|a name|the name|the host name|the server's address)\b";
            Assert.That(Claims(Statements(), Probing), Is.Empty);
            Assert.That(IsClaim("Campertron probes the network for the mapping.", Probing), Is.True);
            Assert.That(IsClaim("Campertron neither probes nor guesses the mapping.", Probing), Is.False);
        }

        [Test]
        public void TheHostAndThePort_AreValuesOfOneReceive_NeverSaved_WithNoSettingOrVariable()
        {
            Assert.That(Point(8), Is.EqualTo("(8) **The per-receive host:** the advertised host is an editable value of one receive, never saved: no `General.yaml` or `Web.yaml` setting, no schema change or migration, no environment variable, no command-line option and no Unraid template variable. Without a safe candidate the person types the externally reachable IP address. A typed address inside a subnet attached to the container may proceed only with a clear fixed warning, because a macvlan, ipvlan or host-network arrangement can make it valid; Campertron never recommends it."));
            Assert.That(Point(9), Is.EqualTo("(9) **The per-receive port:** the container listens on the fixed TCP port 8791; the advertised host port is an editable field of one receive, 8791 by default, in the shared range 1024 to 65535. A bridge container is not told which host port maps to it: Campertron neither probes nor guesses the mapping. The Unraid default needs no entry; a changed host port must be entered on the receive page before the receiver starts. No port setting is saved."));
            Assert.That(Amendment(50), Does.Contain("The advertised host and the advertised host port (8791 by default, 1024 to 65535) are editable values of one receive, never saved: no setting, schema, environment variable, command-line option or template variable.")
                .And.Contain("A typed address inside such a subnet proceeds only with a fixed warning and is never recommended."));
            string Design = Part(Plan(), "The approved design (D188)");
            Assert.That(Design, Does.Contain("- **The per-receive host (8):** editable, never saved. No `General.yaml` or `Web.yaml` setting, no schema change or migration, no environment variable, no command-line option, no template variable.")
                .And.Contain("A typed address inside a container-attached subnet proceeds only with a clear fixed warning (a macvlan, ipvlan or host-network arrangement can make it valid) and is never recommended.")
                .And.Contain("- **The per-receive port (9):** the container listens on 8791; the advertised host port is an editable field, 8791 by default, 1024 to 65535. The mapping is neither probed nor guessed; a changed host port must be entered before the receiver starts. No port setting is saved."));
            string Scope = Part(Plan(), "The release's scope");
            Assert.That(Scope, Does.Contain("- **Out of scope:** a general redesign of Beam; discovery; a saved advertised address; a saved advertised port; configuration by environment variable; name resolution; broad reverse-proxy management; HTTPS; PUID and PGID; `v0.7.0`'s work; installer work; resilience work; update management; new notification providers; the public announcement."));
            // no text invents a setting, a key or a variable for it; the only variables named are the ones that exist
            List<string> Variables = Statements().SelectMany(T => Regex.Matches(T.Text, @"\bCAMPERTRON_[A-Z_]+\b").Select(M => M.Value)).Distinct().OrderBy(V => V, StringComparer.Ordinal).ToList();
            Assert.That(Variables, Is.SubsetOf(new[] { "CAMPERTRON_BEAM_LAN_TEST", "CAMPERTRON_BEAM_LAN_TEST6", "CAMPERTRON_EMAIL_PASSWORD", "CAMPERTRON_NTFY_TOKEN" }), "no new environment variable");
            const string Saved = @"\b(the )?advertised (host|address|port|host port)\b[^.\n;]{0,30}\b(is|are) (saved|stored|kept|remembered|written) (in|to) (`?(General|Web)\.yaml`?|a setting|the settings|a file)\b|\bnew (`?(General|Web)\.yaml`? )?(setting|key)s? `?(beamAdvertised|advertised)[A-Za-z]*`?";
            Assert.That(Claims(Statements(), Saved), Is.Empty);
            Assert.That(IsClaim("The advertised host is saved in `Web.yaml`.", Saved), Is.True);
            Assert.That(IsClaim("The advertised host is never saved.", Saved), Is.False);
        }

        [Test]
        public void NativeBehavior_IsPreserved_TheDesktopGuiGetsAGuardOnly_AndBeamsLimitsAreUnchanged()
        {
            Assert.That(Point(10), Is.EqualTo("(10) **Native behavior is preserved:** the native web UI, the desktop GUI and the native interactive console keep their scope question, their list of this computer's addresses and their chosen port. The classic console and the monitoring are unchanged. The desktop GUI gets only a defensive library-level guard against entering the container-only behavior and no new field, because it is not deployed in the published container: a narrower interface, approved by the maintainer as an exception to the Full UI rule (D76)."));
            Assert.That(Point(11), Does.Contain("the web UI shows no scope choice, no list of interfaces and no Docker-internal address; an editable address the sender types (filled only under (7)) and an editable host port (8791); that Campertron listens through the published Beam port; the trusted-network warning and the warning never to forward the Beam port from the router;")
                .And.Contain("the pairing code, the countdown, the cancellation, the one transfer, the preview and the confirmation before an apply as they are.")
                .And.Contain("The interactive console asks for the externally reachable IP address and for the mapped host port (Enter keeps 8791) and confirms the advertised endpoint before it listens."));
            Assert.That(Point(14), Is.EqualTo("(14) **Security, unchanged:** the pairing code's entropy and one use, the one transfer, the receiver's timeout, the failed-proof and connection limits, the confirmation before settings are applied, the trusted-proxy configuration, the Host and Origin checks, the sign-in and the antiforgery protection. No new throttling unless the implementation's evidence proves a limit ineffective. The advertised address's derivation weakens no Host-header or proxy protection."));
            Assert.That(Point(15), Does.Contain("protocol 1, its vectors and `--beam-selftest` are unchanged (the transcript holds no address or port); no settings file, key or schema changes."));
            Assert.That(Amendment(50), Does.Contain("the desktop GUI gets only a library-level guard and no field (the maintainer's approved narrower interface, D188 (10))")
                .And.Contain("the pairing code's places, the countdown, the cancellation, the one transfer, the preview and the confirmation before an apply are unchanged."));
            string Design = Part(Plan(), "The approved design (D188)");
            Assert.That(Design, Does.Contain("- **Native behavior (10):** the native web UI, the desktop GUI and the native interactive console are unchanged; so are the classic console and the monitoring. The desktop GUI gets a defensive library-level guard only and no new field: the maintainer's approved narrower interface.")
                .And.Contain("- **Security, unchanged (14):** the pairing code's entropy and one use, the one transfer, the timeout, the failed-proof and connection limits, the confirmation before an apply, the trusted-proxy configuration, the Host and Origin checks, the sign-in and the antiforgery protection."));
            // the limits the rule keeps are the rule's own, word for word
            Assert.That(Rule(49), Does.Contain("every connection counted once toward 20 and a wrong proof once toward 5; no accept for a second after a wrong proof; the port closed and the code cleared at the first right proof, never a way back to listening; the 10 minutes ending a listening start or a handshake"));
            const string Weakened = @"\b(the )?(pairing code|failed-proof limit|connection limit|timeout|one-transfer limit|confirmation before (an apply|settings are applied))\b[^.\n;]{0,30}\b(is|are) (removed|dropped|relaxed|raised|lengthened|optional|skipped)\b";
            Assert.That(Claims(Statements(), Weakened), Is.Empty);
            Assert.That(IsClaim("In a container the failed-proof limit is removed.", Weakened), Is.True);
        }

        [Test]
        public void TheTemplate_GainsItsBeamReceivePortOnBridge_NotDoneYet_AndTheImageExposes8791SinceGo()
        {
            string Template = Point(12);
            Assert.That(Template, Does.StartWith("(12) **The Unraid template:** one more `Config`, named \"Beam receive port\": `Type` `Port`, `Target` 8791, `Default` 8791, `Mode` `tcp`, `Display` `always`, `Required` `true`, `Mask` `false`, its text 8791.")
                .And.Contain("used only while Campertron receives settings by Beam; the sending Campertron connects to the Unraid server's LAN address and this mapped host port; a changed host port must be entered on Campertron's Receive settings by Beam page; the range is 1024 to 65535; keep it on a trusted home network; never forward it from the router.")
                .And.Contain("Bridge networking stays, never host networking; no advertised-host or advertised-port variable; no broad Export or Import mapping (the browser's Export and Import are separate from Beam and need no host path)."));
            Assert.That(Point(13), Is.EqualTo("(13) **The image's metadata:** the corrected image declares both container ports, 8790/tcp for the web UI and 8791/tcp for Beam's receiver: the Dockerfile gains `EXPOSE 8791`. `EXPOSE` publishes nothing; the template publishes the port."));
            // the Unraid plan's design: two ports, bridge, the port's fields, and D187's "no Beam port" kept as its former text
            string Design = Part(UnraidPlan(), "The template's design");
            // (the Ports row until §HF, which record §HF keeps; since §HF "Beam receiving", optional, D194: UnraidMilestoneCompleteTests;
            // D188 (12)'s entry kept below as the section's former text)
            Assert.That(PublicationTests.RecordHF(), Does.Contain("\"two: TCP 8790 to 8790, \"Web UI port\"; TCP 8791 to 8791, \"Beam receive port\" (D188; not in the merged template until `v0.6.1` is published)\""));
            Assert.That(Design, Does.Contain("| `Network` | `bridge`; no host networking |")
                .And.Contain("The Beam receive port (D188 (12)): a `Config` named \"Beam receive port\" with `Type` `Port`, `Target` 8791, `Default` 8791, `Mode` `tcp`, `Display` `always`, `Required` `true`, `Mask` `false` and the text 8791.")
                .And.Contain("if the host port is changed, the same mapped port must be entered on Campertron's Receive settings by Beam page; the accepted range is 1024 to 65535; keep it on a trusted home network; never forward it from the router.")
                .And.Contain("Also decided: bridge networking stays, never host networking; no advertised-host variable and no advertised-port variable; no broad Export or Import mapping")
                .And.Contain("Until D188 the design had no Beam port (\"no Beam port in the first template\", D187 (5)): superseded."));
            Assert.That(Regex.Matches(Design, @"--net(work)?[= ]host|--privileged|docker\.sock|CAMPERTRON_[A-Z_]+").Select(M => M.Value), Is.Empty, "no host network, privilege, socket or variable in the design");
            string Beam = Part(UnraidPlan(), "Persistence, network, secrets and Beam");
            Assert.That(Beam, Does.Contain("- **Beam:** the template publishes a Beam receive port, TCP 8791, by default (D188; §The template's design). Sending needs no inbound port.")
                .And.Contain("the port is added to the template only after that image is `latest`, because the published `v0.6.0` would still offer only the container's address.")
                .And.Contain("Export and Import through the browser are separate from Beam, need no port and no host path, and are no substitute for it.")
                .And.Contain("Until D188 the decision was \"not in the first template, and no Beam port published by default\": superseded.")
                .And.Contain("- **Network:** bridge with two published ports, the web UI's and, since D188, Beam's receive port. Nothing needs host networking:"));
            Assert.That(Part(UnraidPlan(), "The milestone's scope (D187)"), Does.Contain("Since D188 also: the template's Beam receive port, and the container-aware Beam correction that `v0.6.1` brings (`v0.6.1-plan.md`).")
                .And.Contain("Until D188 \"Beam in the first default template\" was in this list; D188 moved it into the scope."));
            Assert.That(Part(Plan(), "The approved design (D188)"), Does.Contain("- **The image's metadata (13):** the Dockerfile declares 8790/tcp and 8791/tcp (`EXPOSE 8791` added). `EXPOSE` publishes nothing.")
                .And.Contain("- **The template (12):** the `Config` \"Beam receive port\" (`Port`, `Target` 8791, `Default` 8791, `tcp`, `Display` `always`, `Required` `true`, `Mask` `false`, text 8791); bridge kept; no advertised-host or advertised-port variable; no broad Export or Import mapping"));
            // since §GO the Dockerfile names both ports and publishes neither (until then it named 8790 only, §GN); the template's
            // port does not exist yet, and no text says the template has it
            string Dockerfile = Read("CampertronConsole", "Dockerfile");
            string[] Exposed = Regex.Matches(Dockerfile, @"^EXPOSE\s+(.+)$", RegexOptions.Multiline).Select(M => M.Groups[1].Value.Trim()).ToArray();
            Assert.That(Exposed, Is.EqualTo(new[] { "8790", "8791" }), "`EXPOSE 8791` beside `EXPOSE 8790`, and no other port");
            Assert.That(Regex.IsMatch(Dockerfile, @"(?m)^\s*(CMD|VOLUME|HEALTHCHECK)\b"), Is.False, "nothing else was added to the image");
            Assert.That(Dockerfile, Does.Contain("ENTRYPOINT [\"dotnet\", \"CampertronConsole.dll\"]").And.Contain("\nUSER app\n"), "the entrypoint and the user are unchanged");
            Assert.That(Stated(PublicationTests.RecordGO()), Does.Contain("the Dockerfile gained one instruction, `EXPOSE 8791`, with its comment, after `EXPOSE 8790`.").And.Contain("An `EXPOSE` publishes nothing."));
            Assert.That(Stated(Gm()), Does.Contain("its template still without a Beam port, its README and its validator still saying that receiving by Beam is not configured. No change of it is authorized yet, and this pull request made none."));
            const string HasPort = @"\b(the|its) (merged |published |current )?template (now )?(has|publishes|carries|includes) (a|the|its) Beam (receive )?port\b|\bthe Beam (receive )?port (was|has been|is) (added|merged)\b";
            List<string> Has = Claims(Statements().Where(T => T.Name != "unraid-ca-plan.md"), HasPort);
            Assert.That(Has, Is.Empty, string.Join("\n", Has));
            Assert.That(IsClaim("The merged template has a Beam port.", HasPort), Is.True);
            // (until §HF; since §HF the template has its optional port, D194, and the line moved unchanged to §HF)
            Assert.That(PublicationTests.MovedHF("Roadmap position: the Unraid milestone, `v0.6.1` and candidate #245"), Does.Contain("No Community Applications submission occurred; the template still has no Beam port."));
        }

        [Test]
        public void V061_IsThePatchRelease_WithItsScope_ItsTwelveStepsInOrder_AndItsCandidateNext()
        {
            Assert.That(Point(16), Does.StartWith("(16) **The release boundary:** `v0.6.1`, a focused patch release for this proven container defect (D184's rule), not `v0.7.0` work; nothing of a later version is pulled in.")
                .And.Contain("Required: the container-aware receive, the advertised endpoint, no Docker-internal address shown by itself, the image's 8791 metadata, tests, documentation, the contained container validation, the real Unraid private-template validation, a short cross-computer Beam test, the release notes, the publication, the stable GHCR tags' move, and the site's correction where D87 requires it."));
            string Sequence = Point(17);
            Assert.That(Sequence, Does.StartWith("(17) **The sequence, each step its own approval:** 1 this records pull request; 2 the Campertron library pull request; 3 the Campertron pull request for the adapters, the container metadata and the documentation; 4 `v0.6.1`'s readiness and release sequence; 5 the corrected image published and verified; 6 the `campertron-unraid` pull request that adds the Beam port and updates its validation; 7 the portal's Validate and Scan after the template change; 8 the corrected private template's validation; 9 the combined Phases D and E restarted; 10 the final Campertron evidence records; 11 the final portal re-scan; 12 the separate approval of the submission.")
                .And.Contain("The library pull request is locked to: the container scope, the container-only wildcard bind, the bound and advertised endpoint model, the safe host candidate, the per-receive host and port, their validation, the shared words, and the network and flow tests, with no adapter change beyond the shared contracts that compiling and testing need.")
                .And.Contain("It does not silently take in the web UI, the console's presentation, the Dockerfile, user documentation, a release workflow or `campertron-unraid`; if the architecture proves one must be included, the work stops and reports.")
                .And.Contain("The next pull request is locked to: the web UI's and the interactive console's container receive flows, the desktop guard, `EXPOSE 8791`, the release smoke validation, the user and architecture documentation, `v0.4.0-beam.md`'s correction, the examples and the release-facing words."));
            // the plan's twelve steps, in order, and the two locks
            string Steps = Part(Plan(), "The pull requests, in order");
            string[] Numbered = Regex.Matches(Steps, @"^(\d+)\. ([^\n]*)$", RegexOptions.Multiline).Select(M => M.Groups[1].Value + ". " + M.Groups[2].Value).ToArray();
            string[] Starts =
            {
                "1. **The records and scope lock** (this pull request:", "2. **The Campertron library pull request** (done: §GN). Locked to: the container Beam scope; the container-only wildcard bind; the bound and advertised endpoint model; the safe host candidate; the per-receive host field and port field as the flow's values; their validation; the shared words; the network and flow tests.",
                "3. **The Campertron pull request for the adapters, the container metadata and the documentation** (done: §GO). Locked to: the web UI's container receive flow; the interactive console's container receive flow; the desktop guard; `EXPOSE 8791`; the release smoke validation; the user documentation; the architecture documentation; `v0.4.0-beam.md`'s correction; the examples where they apply; the release-facing words. As done: the release smoke validation is `web-smoke.py`'s container mode, which the release workflow's two container steps already run, so no workflow file changed; the README and the site were not changed (they follow the publication, D87).",
                "4. **`v0.6.1`'s readiness and release sequence:** the readiness preparation with the local test from the merged `master` (done: §GP, `v0.6.1-readiness.md`); then, each with its own approval (`release-process.md`, `v0.6.1-candidate-testing.md`), the candidate, the next one,", "5. **The corrected image published and verified:**", "6. **The `campertron-unraid` pull request:** the Beam port and its updated validation, only after `latest` is the corrected image.",
                "7. **The portal's Validate and Scan** after the template change.", "8. **The corrected private template's validation** on the Unraid server.", "9. **The combined Phases D and E, restarted**", "10. **The final Campertron evidence records.**",
                "11. **The final portal re-scan.**", "12. **The separate approval of the submission.**",
            };
            Assert.That(Numbered, Has.Length.EqualTo(12));
            for (int I = 0; I < 12; I++)
            {
                Assert.That(Numbered[I], Does.StartWith(Starts[I]), "step " + (I + 1));
            }
            Assert.That(Steps, Does.StartWith("\nEach is its own approval; none is merged with another.")
                .And.Contain("It does not silently take in the web UI's implementation, the interactive console's presentation, the Dockerfile, user documentation, a release workflow or `campertron-unraid`. If the architecture proves that one of those must be included atomically, the work stops after its investigation and reports, and the pull request is not broadened."));
            // the Unraid plan's sequence from here is the same twelve
            string[] Gates = Regex.Matches(Part(UnraidPlan(), "The gates, in order"), @"^(\d+)\. ([^\n]*)$", RegexOptions.Multiline).Select(M => M.Groups[2].Value).ToArray();
            Assert.That(Gates, Has.Length.EqualTo(12));
            Assert.That(Gates[1], Is.EqualTo("The Campertron library pull request."));
            Assert.That(Gates[11], Is.EqualTo("The separate, explicit approval of the submission."));
            // the scope, the version and what stays next
            string Scope = Part(Plan(), "The release's scope");
            Assert.That(Scope, Does.Contain("A focused patch release for a proven container defect (D184's rule; the scope lock of `CLAUDE.md` §Product rules applies to it). It is not `v0.7.0` work, and nothing of a later version is pulled in.")
                .And.Contain("- **Required:** the container-aware Beam receive; the advertised endpoint's behavior; no Docker-internal address displayed by itself; the image's container TCP 8791 metadata; the tests; the documentation; the contained container validation; the real Unraid private-template validation; a short cross-computer Beam test; the release notes; the publication; the stable GHCR tags' move (D59); the site's correction where the Website sync rule requires it (D87)."));
            // since §GT (D190) the next step was the pre-tag dry run, and since §GU (D191) it is a new candidate's dispatch; what the
            // current state said from §GS until §GT is in §GT
            // (since §GV the review of the wording correction's report first, then a dispatch after PR #246)
            Assert.That(Part(Plan(), "Where it stands"), Does.Contain("- **The next step:** Microsoft 365 Copilot's review of the wording correction's report (§GV), then a new candidate's dispatch on `master` after PR #246, with the maintainer's separate approval (`v0.6.1-candidate-testing.md` §After candidate #242, §The gates, in order: G2). Nothing else is next. Until §GV it was the review of the console correction's report (§GU) and a dispatch after PR #245; until §GU the pre-tag dry run after candidate #242's records (§GT)."));
            // (until §HB the active patch release, the line moved unchanged there; since §HB published)
            Assert.That(PublicationTests.MovedHB("Roadmap position: the Unraid milestone, `v0.6.1` and its candidate"), Does.Contain("**`v0.6.1` is the active patch release** (D188; `v0.6.1-plan.md`): container-aware Beam."));
            // (from §HB until §HM, moved unchanged to §HM; since §HM with its candidate and its runs in one line)
            Assert.That(PublicationTests.MovedHM("Roadmap position: `v0.6.1` published, its candidate and publication"), Does.Contain("**`v0.6.1` is published** (D188; `v0.6.1-plan.md`; §HB): container-aware Beam."));
            Assert.That(Current(), Does.Contain("**`v0.6.1` is published** (D188, §HB): container-aware Beam, by candidate #245 (D193, §HA), the pre-tag dry run #246 and Release run #247 at its attempt 1."));
            Assert.That(PublicationTests.MovedGT("Roadmap position: next") + "\n" + PublicationTests.MovedGT("Roadmap boundaries: `v0.6.1`"), Does.Contain("- Next: this pull request's post-merge CI passed in both jobs at attempt 1 (TD-88, CB02) and Microsoft 365 Copilot's review of its report; then the maintainer's separate approval of a new candidate's dispatch, the one next step (`v0.6.1-candidate-testing.md` §The gates, in order: G2; after it the candidate's automated validation, the maintainer's personal tests, its acceptance, the notes' fragment, the pre-tag dry run, the tag, the publication and its verification); each is its own approval. `v0.7.0` stays next after the Unraid milestone completes, and nothing later is pulled forward. The public announcement stays deferred (no version assigned, D169).")
                .And.Contain("  `v0.6.1` container-aware Beam (D188, 2026-12-09; `v0.6.1-plan.md`): the patch release D184's rule gives that defect, inside the Unraid milestone and before `v0.7.0`. Approved and scope-locked; its library part (§GN), its adapters, image metadata, guides and release smoke test (§GO) and D189's Send correction (§GQ) merged, its readiness assessed (§GP) and revalidated (§GR), its candidate #240 superseded, nothing of it published; it renumbers no later version and redefines none."));
            // (until §HG D144's plan alone, the line moved unchanged to §HG; since §HG its scope locked by D195)
            Assert.That(PublicationTests.MovedHG("Roadmap boundaries: `v0.7.0`"), Does.Contain("  `v0.7.0` Desktop-managed Web interface (D144's plan, placed by D169; `roadmap-plans.md`): an optional desktop GUI action that starts and manages the local web UI"));
            Assert.That(Current(), Does.Contain("  `v0.7.0` Desktop-managed Web interface (D144's plan, placed by D169; its scope locked by D195, §HG; `v0.7.0-plan.md`): an optional desktop GUI action that starts and manages the local web UI"));
            // the next step and the boundary as §GQ left them, kept in §GR's moved blocks
            Assert.That(PublicationTests.MovedGR("Roadmap position: next"), Does.StartWith("- Next: Microsoft 365 Copilot's review of this pull request's report; then the readiness revalidated and the maintainer's separate approval of a new candidate's dispatch (`v0.6.1-candidate-testing.md` §The gates, in order: G1, G2;"));
            Assert.That(PublicationTests.MovedGR("Roadmap boundaries: `v0.6.1`"), Does.Contain("and D189's Send correction (§GQ) merged, its readiness assessed (§GP), its candidate #240 superseded, nothing of it published;"));
            string Later = Part(Roadmap(), "`v0.6.1`: container-aware Beam");
            Assert.That(Later, Does.Contain("Its library part is merged since §GN and its adapters, container metadata, documentation and release smoke test since §GO; its readiness is assessed since §GP (`v0.6.1-readiness.md`); its candidate #240 is superseded by D189's Send settings by Beam correction (§GQ), a new candidate is required, and it does not exist as a release.")
                .And.Contain("- **Why a patch release:** D184's rule for a container defect the milestone finds. It is inside the Unraid milestone, before `v0.7.0`, and it is not `v0.7.0` work.")
                .And.Contain("- **Nothing renumbered or redefined:** `v0.7.0` stays the desktop-managed web interface, next after the Unraid milestone completes (since §HF complete, so `v0.7.0` is next); `v0.8.0` and later stay as they are; nothing of them is pulled forward."), "since §HF; until it without the parenthesis");
            // the correction is never given another version
            List<string> Other = Statements().SelectMany(T => Regex.Matches(T.Text, @"\b(container-aware Beam|the container Beam (defect|correction)|the patch release)\b[^.\n;]{0,40}`v0\.(7|8|9|10)\.\d+`").Select(M => T.Name + ": " + M.Value)).ToList();
            Assert.That(Other, Is.Empty, string.Join("\n", Other));
            Assert.That(Regex.IsMatch("container-aware Beam belongs to `v0.7.0`", @"\b(container-aware Beam|the container Beam (defect|correction)|the patch release)\b[^.\n;]{0,40}`v0\.(7|8|9|10)\.\d+`"), Is.True);
        }

        [Test]
        public void ReleaseValidation_HasTheContainerBeamSmokeTest_AndEveryGateStaysItsOwnApproval()
        {
            string Smoke = Point(18);
            Assert.That(Smoke, Does.StartWith("(18) **Release validation:** `v0.6.1`'s validation includes a focused container Beam smoke test that proves at least:"));
            foreach (string Proof in new[] { "the image's metadata exposes 8791/tcp;", "a container's receiver binds 8791;", "a deliberately published host port reaches it;", "the advertised endpoint holds no Docker-internal address;", "the pairing protocol succeeds;",
                "the timeout, the one transfer and the cancellation remain;", "no Beam or test listener remains afterwards;", "no secret, pairing code or transferred setting is kept.", "The real Unraid and cross-computer test stays separately required." })
            {
                Assert.That(Smoke, Does.Contain(Proof), Proof);
            }
            string Validation = Part(Plan(), "Release validation");
            Assert.That(Regex.Matches(Validation, @"^- ", RegexOptions.Multiline).Count, Is.EqualTo(8), "the eight proofs");
            Assert.That(Validation, Does.StartWith("\n`v0.6.1`'s release validation includes a focused container Beam smoke test (implemented since §GO: `web-smoke.py`'s container mode, ER-28, run by the release workflow's `docker` and `container-smoke` jobs on the validated image; locally it ran on a `linux/amd64` image built from the branch, and the `linux/arm64` image's run is a release run's). It proves at least:\n- the image's metadata exposes 8791/tcp;\n- a container's Beam receiver binds internally on port 8791;\n- a deliberately published host port reaches the receiver;\n- the advertised endpoint contains no Docker-internal address;\n- the pairing protocol still succeeds;\n- the timeout remains; the one transfer remains; the cancellation remains;\n- neither a Beam listener nor a test listener remains after the test;\n- no secret, pairing code or transferred setting is kept.\n")
                .And.Contain("It runs on loopback only, like web mode's smoke test (ER-28, ER-51). The real Unraid and cross-computer test stays separately required:"));
            Assert.That(Amendment(51), Does.StartWith("- Since D188 (approved on 2026-12-09 for `v0.6.1`, record §GM; since §GN `BeamContainerNamespaceTests`, by the Local-network case's own variable and isolation check; since §GO also the web suite's and the console's container receives that really listen, three and four cases, gated the same way) the container receive scope's wildcard binds are tested like the Local-network cases: a test binds a wildcard only in an isolated network namespace")
                .And.Contain("is a release or maintainer check, never a test of the three suites: its published host port is on loopback only (`127.0.0.1`), its sender on the same computer, and nothing of it reaches beyond that computer."));
            // the gates: each its own approval, none granted here
            string Gates = Part(Plan(), "The approval gates");
            foreach (string Gate in new[] { "a material design change outside D188;", "a candidate's workflow dispatch;", "a candidate's acceptance;", "the tag;", "the release;", "the publication;", "a publication recovery;", "a site change or a hosted setting of the site;",
                "a pre-publication test of a candidate image on the Unraid server;", "`campertron-unraid`'s implementation;", "the portal's Validate and Scan after the template change;", "the Community Applications submission." })
            {
                Assert.That(Gates, Does.Contain(Gate), Gate);
            }
            Assert.That(Gates, Does.StartWith("\nEach needs the maintainer's separate, explicit approval, and none is merged with another:").And.Contain("`CLAUDE.md` §Approval boundaries applies unchanged; this plan grants none of them."));
            Assert.That(Point(19), Is.EqualTo("(19) **The Unraid milestone and the submission:** Phases D and E restart only after `v0.6.1` is published and verified and the corrected template is merged, validated and installed privately; the template's change is followed by Validate and Scan again; nothing is submitted to Community Applications until those pass and the maintainer approves the submission separately and explicitly."));
            // (the line as it stood until §HA, moved unchanged there; since §HA one dispatch is authorized, V061Candidate245AcceptanceTests)
            string Authorized = PublicationTests.MovedHA("Roadmap position: authorized now").Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal));
            // ("a candidate" until §GT; since it "another candidate", beside candidate #242 accepted)
            foreach (string Closed in new[] { "a manual dispatch", "a GHCR tag's move", "a site change or deployment", "the README's publication-time edits", "Validate or Scan", "another candidate", "a rerun", "a tag", "a release", "a publication", "a change of `campertron-unraid`", "of the Unraid server", "of the portal or of the GitHub App",
                "a submission", "a forum post", "`v0.7.0` or later work and an announcement" })
            {
                Assert.That(Authorized, Does.Contain(Closed), Closed);
            }
            // (until §HF each gate of the Unraid milestone needed its own approval, the line moved unchanged to §HF; since §HF the
            // milestone is complete, and a change of its template or listing needs its own approval)
            Assert.That(PublicationTests.MovedHF("Roadmap position: what is next, and what needs its own approval"), Does.Contain("a release candidate, each step of `v0.6.1`'s sequence (D188), each gate of the Unraid milestone, its submission and its publication (D184, D187)"));
            Assert.That(Current(), Does.Contain("a release candidate, each step of `v0.6.1`'s sequence (D188), any change of the Unraid template or listing, a resubmission and any contact about the Official designation (D184, D187)"));
            const string Granted = @"\b(the )?(candidate|dispatch|tag|release|publication|submission|library pull request|pre-publication Unraid test)\b[^.\n;,]{0,20}\b(is|are|was|has been) (hereby |now |also )?(approved|authorized|granted)\b";
            Assert.That(Claims(Statements(), Granted), Is.Empty);
            Assert.That(IsClaim("The candidate is approved.", Granted), Is.True);
            Assert.That(IsClaim("The tag is now authorized.", Granted), Is.True);
        }

        [Test]
        public void TheLibraryPartAndTheAdaptersAreImplemented_OnMasterOnly_TheReadmeAndTheSiteFollowThePublication_AndNothingIsCalledPublished()
        {
            // as D188 and §GM said it then: nothing implemented, the library pull request to be approved
            Assert.That(Point(21), Does.StartWith("(21) **Not authorized and not done:** no product, test-host, Dockerfile, workflow, README, guide, example or site change; no image built or published; no candidate, dispatch, tag or release;")
                .And.Contain("The implementation has not begun, and the library pull request needs its own approval after Microsoft 365 Copilot's review."));
            Assert.That(Stated(Gm()), Does.Contain("A records pull request only: no product, test-host, Dockerfile, workflow, README, guide, example, site, release-note or template file changes, nothing is implemented, no image is built").And.Contain("**The implementation has not started.**"));
            // since §GO: the library part (§GN) and the adapters, the image's metadata, the guides and the release smoke test, on
            // master only; since §GP the readiness assessed; nothing published, no candidate made or claimed
            string Stands = Part(Plan(), "Where it stands");
            Assert.That(Stands, Does.Contain("- **The library part is implemented** (2026-12-10, §GN; §The pull requests, in order: step 2): the container receive scope, the container-only wildcard bind, the bound and the advertised endpoint, the advertised host's and port's rules, the safe host candidate and the shared words, with their tests. By itself it changed nothing a user sees: no application said container until step 3.")
                .And.Contain("- **The adapters, the image's metadata, the documentation and the release smoke test are implemented** (2026-12-10, §GO; §The pull requests, in order: step 3): in a container the web UI and the interactive console receive through the published port and show only the advertised address and host port; the desktop GUI is told that it is not in a container and has no new field; the image names 8791 beside 8790;")
                .And.Contain("On `master` only: no candidate existed then, and nothing of `v0.6.1` is published, so the published `v0.6.0` image still has the defect.")
                .And.Contain("- **The readiness is assessed** (2026-12-10, §GP; the first part of §The pull requests, in order: step 4): `v0.6.1-readiness.md` classifies `v0.6.1` as ready for a separately approved candidate dispatch, on every release artifact built locally and never uploaded and on the image's receive through ports published on loopback only, the IPv6 path included;")
                .And.Contain("(`v0.6.1-release-notes-draft.md`, `v0.6.1-candidate-testing.md`). No candidate existed then.")
                .And.Contain("- **Candidate #240 is superseded** (2026-12-10, §GQ): Release dry run #240 on `fcb4e91` passed its automated validation and the maintainer accepted it, then the personal test stopped at its first review. PT01: the container's receive form passed; the Send settings by Beam step failed the maintainer's usability review; PT02 onward were not run. It is not published and will not be.")
                .And.Contain("- **The readiness is revalidated after D189** (2026-12-10, §GR; inside step 4): `v0.6.1-readiness.md` §The revalidation after D189 classifies `v0.6.1` as ready for a separately approved new candidate dispatch,").And.Contain("No new candidate exists.")
                .And.Contain("- **Candidate #242 is accepted and its personal-test gate closed with its limits** (2026-12-11, D190, §GT; inside step 4)")
                // (until §GU step 4's rest began with the pre-tag dry run, and the next step was it; since §GU a new candidate first)
                .And.Contain("- **The interactive console's one current screen is corrected, and candidate #242 is superseded for the release** (2026-12-11, D191, §GU; inside step 4)")
                // (until §GX step 4's rest began with a new candidate and its gates; since §GX candidate #245's later gates)
                // (since §HB `v0.6.1` is published, and the template's change is first; the line says what it named until §HB)
                .And.Contain("- **Not begun:** the template's change (step 6) and everything after it; the README's publication-time edits and the site's correction, which follow the publication (§The documents and the site to correct later; G10).")
                .And.Contain("`campertron-unraid` is unchanged and has no Beam port; the private Unraid validation and the combined Phases D and E are pending; nothing is submitted to Community Applications. Until §HB this line also named step 4's later gates and step 5, and said that nothing of `v0.6.1` was tagged or published.")
                .And.Contain("- **The next step:** Microsoft 365 Copilot's review of the wording correction's report (§GV), then a new candidate's dispatch on `master` after PR #246, with the maintainer's separate approval"));
            // (as §GN said it then: a library pull request only, no application yet)
            Assert.That(Stated(Gn()), Does.Contain("**A library pull request only** [V]:").And.Contain("No application hands Beam the container's word yet, so no shipped program can enter the container scope: the web UI, the interactive console, the classic console and the desktop GUI behave exactly as `v0.6.0`'s, and the defect a person meets on Unraid is not corrected by this pull request."));
            // the library: the third scope, the advertised endpoint's files, and no other Beam file that knows them
            string Network = Read("CampertronLibrary", "function", "Transfer", "Beam", "Network", "BeamNetwork.cs");
            Assert.That(Regex.Replace(Regex.Match(Network, @"enum BeamScope\s*\{([^}]*)\}").Groups[1].Value, @"//[^\n]*", string.Empty).Split(',').Select(V => V.Trim()).Where(V => V.Length > 0), Is.EqualTo(new[] { "ThisComputer", "LocalNetwork", "Container" }), "Beam's three scopes");
            Assert.That(Directory.GetFiles(DocumentationTests.Repo("CampertronLibrary", "function", "Transfer", "Beam"), "*.cs", SearchOption.AllDirectories).Where(F => Regex.IsMatch(File.ReadAllText(F), @"\bAdvertised|InContainer|BeamScope\.Container\b")).Select(Path.GetFileName).OrderBy(N => N, StringComparer.Ordinal),
                Is.EqualTo(new[] { "BeamActivity.cs", "BeamAdvertised.cs", "BeamApplication.cs", "BeamFlowWording.cs", "BeamListener.cs", "BeamNetwork.cs", "BeamReceiveFlow.cs", "BeamSendDestination.cs" }),
                "the network layer's three files and the flow's four, and since v0.6.1's Send correction (D189) Send's destination, which offers no This computer in the container; the protocol core knows nothing of it");
            // the applications: the web UI's Beam and its transfer page, and the interactive console's Beam, name the container
            // receive; nothing of the desktop GUI or of the console's own project does; the web UI's former container note, which
            // sent a person to the container's address, is gone
            const string Uses = @"StartInContainer|BeamContainerRules|BeamAdvertised|BeamHostCandidate|BeamScope\.Container|BeamFlowWording\.Container|BF\.Container|AdvertisedHost";
            var Applications = new List<string>();
            foreach (string[] Folder in new[] { new[] { "CampertronWeb" }, new[] { "CampertronGUI" }, new[] { "CampertronConsole" }, new[] { "CampertronLibrary", "function", "Interactive" } })
            {
                Applications.AddRange(Directory.GetFiles(DocumentationTests.Repo(Folder), "*", SearchOption.AllDirectories).Where(F => !Regex.IsMatch(F.Replace('\\', '/'), "/(bin|obj)/") && Regex.IsMatch(F, @"\.(cs|cshtml|axaml|js|css)$")));
            }
            Assert.That(Applications, Has.Count.GreaterThan(100));
            Assert.That(Applications.Where(F => Regex.IsMatch(File.ReadAllText(F), Uses)).Select(F => Path.GetRelativePath(DocumentationTests.RepositoryRoot(), F).Replace('\\', '/')).OrderBy(N => N, StringComparer.Ordinal),
                Is.EqualTo(new[] { "CampertronLibrary/function/Interactive/Transfer/InteractiveBeam.cs", "CampertronWeb/Pages/Transfer.cshtml", "CampertronWeb/Pages/Transfer.cshtml.cs", "CampertronWeb/WebBeam.cs" }),
                "the web UI's and the interactive console's adapters use the container receive, and no other application file does");
            Assert.That(Regex.IsMatch("BeamReceiveFlow.StartInContainer(App, Host, Port)", Uses), Is.True);
            Assert.That(Read("CampertronWeb", "WebTransferWording.cs"), Does.Not.Contain("choose the container's address").And.Not.Contain("ContainerNote"), "the note that sent a person to the container's address is removed");
            Assert.That(Read("CampertronGUI", "ViewModels", "TransferViewModel.Beam.cs"), Does.Contain("new BeamApplication(InContainer: false)"), "the desktop guard");
            // the image names the port; there is no version, fragment or candidate of v0.6.1
            Assert.That(Read("CampertronConsole", "Dockerfile"), Does.Contain("\nEXPOSE 8790\nEXPOSE 8791\n"), "the image's metadata");
            Assert.That(File.Exists(DocumentationTests.Repo(".github", "release-notes", "v0.6.1.md")), Is.True, "the notes fragment is the release sequence's (ER-25): since D190 (§GT) merged with the records");
            foreach (string Project in Directory.GetFiles(DocumentationTests.RepositoryRoot(), "*.csproj", SearchOption.AllDirectories).Where(F => !Regex.IsMatch(F.Replace('\\', '/'), "/(bin|obj)/")))
            {
                Assert.That(File.ReadAllText(Project), Does.Not.Contain("0.6.1"), Path.GetFileName(Project));
            }
            // the guides describe master and name no version but a published one as an example (BeamContainerDocumentsTests reads
            // what they say); no user document names an internal term; until §HB 0.6.1 was unpublished and no user document named
            // it, and since the README's edits for the published 0.6.1 (§HC) the README names it only as the published release, the
            // Docker guide and the examples page only as the example of a published version, and since the site's update (§HD) the
            // site only as the published release in its four places (V061ReadinessTests and WebsiteTests read those lines)
            var User = new List<string> { DocumentationTests.Repo("README.md"), DocumentationTests.Repo("site", "index.html") };
            User.AddRange(Directory.GetFiles(DocumentationTests.Repo("docs"), "*.md", SearchOption.TopDirectoryOnly));
            User.AddRange(Directory.GetFiles(DocumentationTests.Repo("examples"), "*", SearchOption.AllDirectories).Where(F => !F.EndsWith(".png", StringComparison.Ordinal)));
            string[] NamesThePublished = { "README.md", "docs/docker.md", "examples/notifications/README.md", "site/index.html" };
            foreach (string Document in User)
            {
                Assert.That(Regex.Matches(File.ReadAllText(Document), @"EXPOSE 8791|advertised (endpoint|host)", Loose).Select(M => M.Value), Is.Empty, Path.GetFileName(Document) + " names no internal term");
                if (!NamesThePublished.Contains(Path.GetRelativePath(DocumentationTests.RepositoryRoot(), Document).Replace('\\', '/')))
                {
                    Assert.That(Regex.Matches(File.ReadAllText(Document), @"0\.6\.1", Loose).Select(M => M.Value), Is.Empty, Path.GetFileName(Document) + " names no version 0.6.1");
                }
            }
            // the site followed the publication with its own approval (§HD; until §HC the README too): its Docker card names the Beam
            // port to publish only to receive, on the home network, in a sentence, with no command or internal word
            Assert.That(Regex.Matches(Read("site", "index.html"), @"host port the sender types|address the sender types|Beam receive port|--publish 8791", Loose).Select(M => M.Value), Is.Empty, "index.html gives no command or internal word for it");
            Assert.That(Read("site", "index.html"), Does.Contain("To receive settings by Beam in the container, also publish its Beam port, normally 8791, and keep it on your home network."));
            // since §HC the README's Docker section publishes the Beam port only to receive, on the home network, and leads to the guide
            Assert.That(Read("README.md"), Does.Contain("To receive settings by Beam in the container, also publish its Beam port, for example `--publish 8791:8791`, and keep it on your home network: the sender types this computer's address and that host port.")
                .And.Contain("[Beam in a container](docs/docker.md#beam-in-a-container)").And.Not.Contain("a Beam port (never published unless you publish it)"));
            Assert.That(Regex.Matches(Read("README.md"), @"--publish 8791").Count, Is.EqualTo(1), "the README's run example publishes only the web UI's port");
            // (until §HC the Docker guide said that between a container and another computer Beam was not part of the tests; since
            // §HC, as the published notes do, that by hand settings were received from another computer into a container on Unraid)
            Assert.That(Read("docs", "docker.md"), Does.Contain("--publish 8791:8791")
                .And.Contain("The release checks receive by Beam through a published port on one computer only; by hand, settings were received from another computer into a container on an Unraid server."), "the Docker guide is corrected, and says what was tried by hand");
            Assert.That(Read("site", "index.html"), Does.Contain("no Beam port is published unless you publish it yourself"), "the site is unchanged, its correction owed");
            Assert.That(Part(Plan(), "The documents and the site to correct later"), Does.Contain("none is changed by the records pull request, and none may describe the behavior as available before it is implemented and released.")
                .And.Contain("Since §GO the guides, the web example, `v0.4.0-beam.md`, the business rules and the architecture are corrected (the guides describe `master` and name no version, as always); still owed, after the publication and each with its own approval: the README's publication-time edits (its Docker section's words hold for `v0.6.0` and were left), the Unraid listing's mention once it exists, and the site.")
                .And.Contain("the manual container's UID 1654 guidance beside the Unraid template's 99:100; `/cache` used by every search and by Monitoring, not only a refresh; the container Beam flow; the published port 8791; that a Docker-internal address is never shown; the changed mapped host port's entry; a read-only root and a writable `/tmp`; the Unraid template's availability once it is listed; and the stale wording that Beam \"was not part of the tests\" in a container.")
                .And.Contain("- **The site** (`site/`): it says today that no Beam port is published unless the user publishes it. It is corrected after `v0.6.1` is published, under its own approval (D87; its merge publishes it)."));
            // no text calls the release out or ready, the correction released, the published defect corrected or the template ready
            // (since §GO the adapters are implemented, which the documents say; that is no claim of a release)
            const string Begun = @"`v0\.6\.1` (is|was|has been) (published|released|tagged|out|ready)\b|\bcontainer-aware Beam (is|was|has been) (released|shipped|published|available)\b|\bthe (container Beam |Beam )?defect (is|was|has been) (corrected|fixed|resolved|closed)\b|\bthe template (now )?(supports|has|carries|publishes) (Beam|the Beam (receive )?port)\b";
            // (since §HB `v0.6.1` is published, tagged and released, which the documents say: V061PublicationTests)
            List<string> Claimed = Claims(Statements(), Begun).Where(C => !Regex.IsMatch(C, @"`v0\.6\.1` (is|was|has been) (published|released|tagged)$")).ToList();
            Assert.That(Claimed, Is.Empty, string.Join("\n", Claimed));
            Assert.That(IsClaim("Container-aware Beam is released.", Begun), Is.True);
            Assert.That(IsClaim("`v0.6.1` is published.", Begun), Is.True);
            Assert.That(IsClaim("`v0.6.1` is ready.", Begun), Is.True);
            Assert.That(IsClaim("The defect is corrected.", Begun), Is.True);
            Assert.That(IsClaim("The template supports Beam.", Begun), Is.True);
            Assert.That(IsClaim("Phases D and E restart only after `v0.6.1` is published and verified.", Begun), Is.False, "a condition is no claim");
            Assert.That(IsClaim("Every shipped interface behaves as before, and the defect is uncorrected.", Begun), Is.False);
        }

        [Test]
        public void TheUnraidMilestone_IsPaused_WithPhasesDAndEStopped_AndNothingSubmitted()
        {
            string Stands = Part(UnraidPlan(), "Where it stands");
            Assert.That(Stands, Does.Contain("- **Phases D and E stopped** on 2026-12-09, on a proven container Beam defect (§The proven defect and its correction). They stopped cleanly:")
                .And.Contain("- **The milestone is paused** until the patch release `v0.6.1` corrects the defect and the template carries the Beam receive port.")
                .And.Contain("- **A product release is required** (D188): a genuine container defect is proven, so D184's rule applies, and `v0.6.1` is its patch release. D187's \"No product release is required\" is superseded; it held only until contained testing proved a defect.")
                .And.Contain("- **Not done:** a Community Applications submission or listing; a forum topic; the documentation after the listing; the template's Beam port; `v0.6.1`'s candidate and release (its library part is merged since §GN, its adapters, container metadata, documentation and release smoke test since §GO, and its readiness is assessed since §GP, on `master` only: the published image is unchanged, and `campertron-unraid` is untouched)."));
            Assert.That(Part(UnraidPlan(), "The audit's conclusion"), Does.StartWith("\nAs the audit concluded on 2026-12-09 (§GL). Its first two points held until Phases D and E: D188 supersedes them, because a container product defect is proven and `v0.6.1` is required.")
                .And.Contain("could be listed honestly without a Campertron product release. Superseded by D188.")
                .And.Contain("It found no product change proven necessary, every finding solved in the template or the documentation. Superseded by D188: receiving by Beam in a bridge container needs a product change."));
            Assert.That(Part(UnraidPlan(), "The blocker classes"), Does.Contain("- **C, product defects:** one proven (2026-12-09, D188): in a bridge container a Beam receiver can bind and show only a Docker-internal address, so receiving by Beam from another computer does not work as the product presents it. Its correction is the patch release `v0.6.1` (§The proven defect and its correction). Until Phases D and E this class read \"none proven\"."));
            string Defect = Part(UnraidPlan(), "The proven defect and its correction (D188)");
            Assert.That(Defect, Does.Contain("- **The defect** (class C; 2026-12-09, §GM):").And.Contain("- **The approved container behavior** (D188; the complete rules: `v0.6.1-plan.md`):")
                .And.Contain("- **The restart:** Phases D and E restart only after `v0.6.1` is published and verified with `latest` at its digest, the template's Beam port is merged and its validation is green, the portal's Validate and Scan have run again on it, the corrected private template installs with both ports, and the restart has its own approval."));
            string Testing = Part(UnraidPlan(), "The staged testing plan");
            Assert.That(Testing, Does.Contain("Their state on 2026-12-09 (§GM): A, B and C passed; D and E were stopped and are not judged; F's Validate and Scan ran before any submission and must run again; G has not happened.")
                .And.Contain("**Stopped** on 2026-12-09 after the installation and the maintainer's own setup and sign-in, on the Beam defect; nothing of it is judged, and it restarts from a fresh installation").And.Contain("**Stopped** with Phase D, before any of it ran.")
                .And.Contain("- **Phase G, the submission:** only with the maintainer's explicit approval."), "until §HF \"Not happened.\" after it; since §HF done, UnraidMilestoneCompleteTests");
            string Portal = Part(UnraidPlan(), "The portal, the GitHub App and the submission's boundary");
            Assert.That(Portal, Does.Contain("- **The GitHub App, a prerequisite the audit did not know:** the portal requires the GitHub App \"Unraid Community Apps\", published by the GitHub organization `unraid`, before Validate. It is installed for the one repository `ShaunAnthonyHathaway/campertron-unraid` only, with Contents read and Issues write. It has created no issue so far. Its repository selection and its permissions are not widened without the maintainer's approval")
                .And.Contain("- **Stopped at Review** (step 3 of 5) both times: \"Continue to Submit\" was never pressed, nothing was submitted, and the portal showed no stored draft.")
                .And.Contain("- **The 2FA acknowledgement** did not appear before Review; where it is given remains a later gate.")
                .And.Contain("- **Re-scan requirements:** Validate and Scan run again after the template gains the Beam port, and once more after the last template commit before the submission; each run is its own approval.")
                .And.Contain("- **The submission's boundary:** nothing is submitted until `v0.6.1` is published and verified, the corrected template is merged and validated privately, Phases D and E have passed, the final Campertron evidence records are merged, the final re-scan has passed and the maintainer has approved the submission separately and explicitly."));
            // (until §HF the current state's line; since §HF the milestone is complete, the line moved unchanged to §HF)
            Assert.That(PublicationTests.MovedHF("Roadmap position: the Unraid milestone, `v0.6.1` and candidate #245"), Does.Contain("- **The Unraid Community Applications milestone is paused on a proven container Beam defect** (2026-12-09, §GM; D184, D187, D188; `unraid-ca-plan.md`)")
                .And.Contain("Phases D and E stopped on the defect, which the published `v0.6.1` corrects (§HB).").And.Contain("D187's \"no product release\" and \"no Beam port\" are superseded."));
            // (until §HB the sentence ended at the defect; the line as it was is in §HB)
            Assert.That(PublicationTests.MovedHB("Roadmap position: the Unraid milestone, `v0.6.1` and its candidate"), Does.Contain("Phases D and E stopped on the defect."));
            // (the line as it said the stop until §GV)
            Assert.That(PublicationTests.MovedGV("Roadmap position: the Unraid milestone"), Does.Contain("The combined Phases D and E stopped cleanly: a bridge container's Beam receiver offers only a Docker-internal address, and the template publishes no Beam port."));
            Assert.That(Part(Roadmap(), "The Unraid Community Applications milestone"), Does.Contain("its Phases D and E stopped on a proven container Beam defect, so the milestone is paused until the patch release `v0.6.1` corrects it (D188;").And.Contain("Nothing is submitted, and each later gate needs its own approval."));
            // until §HF no text called Phase D or E, the submission or the listing done; since §HF they are (record §HF), so only the
            // pattern is checked, and what stays untrue is UnraidMilestoneCompleteTests'
            const string Done = @"\bPhases? (D|E|D and E|D or E)\b[^.\n;]{0,40}\b(passed|completed|succeeded|(is|are|was|were) (complete|done|finished))\b|\b(was|is|has been|have been) (submitted|listed) (to|in) (Unraid )?Community Applications\b|\b(the|a) (Community Applications )?(submission|listing) (occurred|was made|was sent|is done|is complete|exists)\b";
            Assert.That(PublicationTests.RecordHF(), Does.Contain("**Phase D** [V]").And.Contain("**The submission** [V]").And.Contain("**The listing** [V]"));
            Assert.That(IsClaim("Phase D passed on the server.", Done), Is.True);
            Assert.That(IsClaim("Phases D and E are complete.", Done), Is.True);
            Assert.That(IsClaim("Campertron was submitted to Community Applications.", Done), Is.True);
            Assert.That(IsClaim("No Community Applications submission occurred.", Done), Is.False);
            Assert.That(Read("docs", "troubleshooting.md"), Does.Contain("- On Unraid, install Campertron from Community Applications ([Docker guide](docker.md#unraid))."), "until §HF \"not yet listed\"");
        }

        [Test]
        public void TheUnraidPlan_CorrectsTheSecretPrecedence_TheCacheFolder_TheTwoUsers_AndTheReadOnlyRoot()
        {
            string Secrets = Part(UnraidPlan(), "Persistence, network, secrets and Beam");
            Assert.That(Secrets, Does.Contain("a configured `smtpPasswordFile` or `tokenFile` is read before the environment variable, so an empty environment variable does not shadow a configured secret file.")
                .And.Contain("Without a configured file, an empty `CAMPERTRON_EMAIL_PASSWORD` is the chosen source and prevents the fallback to `smtpPassword`; without a configured file, an empty `CAMPERTRON_NTFY_TOKEN` replaces the ordinary no-token state. Both empty-variable cases refuse the test and prevent the monitoring's start.")
                .And.Contain("D187's text said that an empty field \"would shadow a password file\": wrong for a configured file, corrected here."));
            Assert.That(Part(UnraidPlan(), "The staged testing plan"), Does.Contain("an empty secret variable's effect (§Persistence, network, secrets and Beam)").And.Not.Contain("reproduces the shadowing"));
            const string Shadow = @"\b(an |the )?empty (field|variable|environment variable)\b[^.\n;]{0,30}\b(shadows?|overrides?|replaces?|hides?|wins over)\b[^.\n;]{0,20}\b(a |the )?(configured )?(password|token|secret) file\b";
            Assert.That(Claims(new[] { ("unraid-ca-plan.md", UnraidPlan().Replace("D187's text said that an empty field \"would shadow a password file\"", "D187's text said otherwise")), ("v0.6.1-plan.md", Plan()), ("current-state.md", Current()), ("§GM", Stated(Gm()).Replace("the plan's sentence that an empty field \"would shadow a password file\"", "the plan's sentence")) }, Shadow), Is.Empty);
            Assert.That(IsClaim("An empty field would shadow a password file.", Shadow), Is.True);
            Assert.That(IsClaim("An empty environment variable does not shadow a configured secret file.", Shadow), Is.False);
            // the cache folder: required, written by every search and the monitoring, never refresh-only
            string Container = Part(UnraidPlan(), "The container as it is");
            Assert.That(Container, Does.Contain("`/cache` is required and must be writable: every search and the monitoring write the campground and campsite answers they cache there, and a refresh stages its temporary data there too. It is not a refresh-only folder"));
            Assert.That(Secrets, Does.Contain("`/cache` is used by every search and by the monitoring, not only by a refresh."));
            const string RefreshOnly = @"`?/cache`?[^.\n;]{0,40}\b(is|holds|serves|is used by|is for) (only )?(the |a )?refresh('s)?( download| data)?( only| alone)?(?=[.;,)])|\bthe Cache folder (is|serves) (only )?(for )?(the |a )?refresh( only| alone)?(?=[.;,)])|\brefresh-only folder\b";
            Assert.That(Claims(Statements(), RefreshOnly), Is.Empty);
            Assert.That(IsClaim("The Cache folder is for the refresh.", RefreshOnly), Is.True);
            Assert.That(IsClaim("`/cache` holds the refresh's download.", RefreshOnly), Is.True);
            Assert.That(IsClaim("It is not a refresh-only folder.", RefreshOnly), Is.False);
            // the two users: 99:100 the template's, 1654 the manual container's
            Assert.That(Container, Does.Contain("- The container's user, two separate cases: the Unraid template runs as 99:100 (`--user 99:100`), proven on the fresh folders Unraid 7.4.1 creates (Phase C); the image's own user is `app` (1654), which `docs/docker.md`'s guidance for a manually started container is about. Neither is the other's identity:")
                .And.Contain("`chown -R 99:100 /mnt/user/appdata/campertron` repairs an installation that was first written as 1654."));
            Assert.That(Part(UnraidPlan(), "The decisions (D187, UCA-D1 to UCA-D8)"), Does.Contain("**Proven by Phases B and C, with one condition** (§GM): the two folders and everything already in them must be writable by UID 99 and GID 100."));
            Assert.That(Regex.IsMatch(Part(UnraidPlan(), "The template's design"), @"1654"), Is.False, "the template's design names no 1654");
            const string Wrong = @"\b(the )?(Unraid )?template\b[^.\n;]{0,30}\b(runs as|uses|is) (UID )?1654\b|\b1654\b[^.\n;]{0,20}\b(is|as) the (Unraid )?template's (user|identity|UID)\b";
            Assert.That(Claims(Statements(), Wrong), Is.Empty);
            Assert.That(IsClaim("The Unraid template runs as 1654.", Wrong), Is.True);
            // a read-only root: the index left out, never a corruption or a failure
            Assert.That(Container, Does.Contain("- A read-only root filesystem (not the template's): without a writable `/tmp` the campground database is prepared without Campertron's SQLite index, because SQLite's temporary files need `/tmp`, and Campertron goes on safely without it; with a writable tmpfs `/tmp` the index is built (Phase B). This is neither corruption nor a failure."));
            Assert.That(Stated(Gm()), Does.Contain("but without Campertron's index `IX_CampsiteAttributesEntries_EntityID`, because SQLite's temporary files need `/tmp`; Campertron went on. In RT the index was built (261,906,432 bytes). Not corruption and not a failure of the application."));
            const string Corrupt = @"\b(the )?(database|SQLite|index|read-only root)\b[^.\n;]{0,40}\b(is|was|gets|becomes|leaves the database) (corrupt|corrupted|broken|damaged)\b|\b(corrupts|breaks|damages) the (campground )?database\b|\bCampertron (fails|crashes|stops) without (a writable )?`?/tmp`?";
            Assert.That(Claims(Statements(), Corrupt), Is.Empty);
            Assert.That(IsClaim("A missing `/tmp` corrupts the database.", Corrupt), Is.True);
            Assert.That(IsClaim("This is neither corruption nor a failure.", Corrupt), Is.False);
        }

        [Test]
        public void Gm_RecordsPr236_TheTemplateRepositorysCreation_ItsFirstTwoPullRequests_AndPhasesAToC()
        {
            string Record_ = Stated(Gm());
            Assert.That(Record_, Does.Contain("2026-12-09 UTC, by the branch `v0.6.1/beam-container-scope-lock` (PR #237).")
                .And.Contain("**The approval** [V]: one pasted instruction of 2026-12-09").And.Contain("\"Do not implement anything. Do not begin the library PR.\"")
                .And.Contain("**The starting state** [V] (read before any edit; the instruction's twenty points, no mismatch): `master` and `origin/master` at `b53bd50a5f893cd22b916dd956e0f3e53953b282` (tree `229f13ce95257aa0caf025a5a05480d0933f97e8`), PR #236's merge;")
                .And.Contain("release 474459389, Latest, immutable").And.Contain("`ae86ecf48123bed66cd71b4d1f485e67fd7845cedb331bc152d363e54e4728cb`").And.Contain("`sha256:5d5dcad211729a990763395a4be3d97fdff3de055fdc3cdf02de4da255e94b58`"));
            // A: PR #236, each identity in full
            string A = Paragraph(Record_, "**A. PR #236's completion** [V]");
            foreach (string Identity in new[] { "`unraid/audit-scope-records`", "`f1ba09c1d77ef570199dbc79c632e7896dfdf947`", "`c129621f0d0d6416b0a128466e4381152efb2455`", "`bfd43fd7c47554087418e883e2f8545b93a35862`", "CI #549 (run 48307805871, `pull_request`",
                "the tested merge `f2a72618aaa64f2f2ba49bf6323371a23ef9102a`", "tree `229f13ce95257aa0caf025a5a05480d0933f97e8`", "Merged on 2026-12-09 at 13:14:04 UTC as the merge commit `b53bd50a5f893cd22b916dd956e0f3e53953b282`", "Post-merge CI #550 (run 48310029517, `push`",
                "The branch was deleted locally and remotely, with no unique commit", "no Pages run followed", "the release, its assets, the tag, GHCR and the live site were unchanged after it." })
            {
                Assert.That(A, Does.Contain(Identity), "A: " + Identity);
            }
            // B: the repository's creation, byte for byte the starter, nothing implemented, no ruleset
            string B = Paragraph(Record_, "**B. The template repository's creation** [V]");
            foreach (string Fact in new[] { "`unraid/unraid-community-apps-starter` (repository 1189162262, a template repository) at `01398ff8bd728ce92dd9595e33d8577299e0e971`, tree `80ed5d2ba3975c0b2de36dafefd257bc85636446`", "The created repository: 1489981912, public, default branch `main`",
                "Its initial commit `c68ef2b4da7728259231afd4f57919be30c355b6`", "the starter's tree itself, so every file is the starter's byte for byte", "Nothing was implemented at the creation", "no ruleset or branch protection was made" })
            {
                Assert.That(B, Does.Contain(Fact), "B: " + Fact);
            }
            // C: PR #1 and Phase A
            string C = Paragraph(Record_, "**C. The template repository's pull request #1 and Phase A** [V]");
            foreach (string Fact in new[] { "`21f376cc9888d48a756c6ab37330572d2914e170`", "`1ca9651f2eee084780f6965bb637427ae8827ffe`", "`f79ff1ba0d261081476d45b3a206b9a809e2716c`", "Run #1 (48325031166, `pull_request`) passed", "as `8eefaa4f1870351df78fb3ecb3fa4f85177220ee`",
                "tree `dfb6011804274170eb5027ba20759931b739c240`, the branch head's tree", "run #2 (48325158373, `push`) passed", "74 checks with 542 assertions, 0 failed", "UA01 to UA50 all detected", "blob `d8131d75e41f1bbee904004e9a1b29a0702152ed`", "`rsvg-convert` 2.63.4, 24,999 bytes",
                "one port, TCP 8790", "No runtime action: no image was pulled and nothing ran." })
            {
                Assert.That(C, Does.Contain(Fact), "C: " + Fact);
            }
            // D: Phase B
            string D = Paragraph(Record_, "**D. Phase B** [V]");
            foreach (string Fact in new[] { "index `sha256:5d5dcad211729a990763395a4be3d97fdff3de055fdc3cdf02de4da255e94b58`", "`linux/amd64` manifest `sha256:b2fe33009c22dc675e9a2a29439595bbeccc0a309426a33b10f74ab4230204fc`", "B1, `--user 99:100` on folders 99:100 at 0755: 53 of 53", "RO, a read-only root without a writable `/tmp`: 52 of 53",
                "**The classification of `--user 99:100`:** suitable, with one documented condition: both folders and what they hold must be writable by UID 99 and GID 100.", "the campground database's preparation and its SQLite integrity; the monitoring lock; the password and key files;", "a restart and a recreation keeping the data and a usable ownership",
                "**Secret precedence:** 57 of 57 checks.", "**No external traffic:** every application run counted 0 packets beyond loopback and 0 DNS packets.", "removed afterwards, the workstation's images, containers, networks and volumes as before", "**No product defect was found at that point.**" })
            {
                Assert.That(D, Does.Contain(Fact), "D: " + Fact);
            }
            // E: PR #2
            string E = Paragraph(Record_, "**E. The template repository's pull request #2** [V]");
            foreach (string Fact in new[] { "`bc11ce894b013f253976bd9ca06f99bb70d0af0f`", "run #3 (48370610060, `pull_request`) passed", "as `d98bf44ceca84d70804c055d1c8076d6e537b6dc`", "run #4 (48370736984, `push`) passed", "Wording only, every functional field as at `8eefaa4`",
                "the Cache folder serves searches and Monitoring as well as a refresh", "95 checks (713 assertions), 0 failed" })
            {
                Assert.That(E, Does.Contain(Fact), "E: " + Fact);
            }
            // F: Phase C
            string F = Paragraph(Record_, "**F. Phase C** [V]");
            foreach (string Fact in new[] { "the private-template route", "SHA-256 `158fe6127479e8ee097b5f87f15f8140d0a3e0042f1f9a54b2b05ec2d8d70e2c`", "**No Developer Mode** was needed or installed.", "**The fields rendered** as merged", "**`ExtraParams` and `PostArgs`:** Unraid's own command put `--user 99:100` before the image and `--web` after it",
                "**Fresh ownership:** Unraid created the missing folders at Apply, before the container existed: the parent root's at 0755, `config` and `cache` 99:100 at 0755", "**The WebUI substitution:**", "**The setup code** was in Unraid's Logs view, one line; it was never recorded, and **no setup and no sign-in was performed** in this phase.",
                "**The migration's refusal and repair:**", "`chown -R 99:100 /mnt/user/appdata/campertron-test` repaired it", "**Cleanup:** the container, its image, both template files and the test folder were removed, and the server's recorded state equalled its start." })
            {
                Assert.That(F, Does.Contain(Fact), "F: " + Fact);
            }
        }

        // a lettered part of the record: from its bold label to the next blank line
        private static string Paragraph(string Record_, string Label)
        {
            int Start = Record_.IndexOf("\n" + Label, StringComparison.Ordinal);
            Assert.That(Start, Is.GreaterThanOrEqualTo(0), "the record has " + Label);
            int End = Record_.IndexOf("\n\n", Start + 1, StringComparison.Ordinal);
            return Record_.Substring(Start + 1, (End < 0 ? Record_.Length : End) - Start - 1);
        }

        [Test]
        public void Gm_RecordsThePortal_TheGitHubApp_TheLaterPullRequests_TheStoppedPhases_TheInvestigationAndItsLimits()
        {
            string Record_ = Stated(Gm());
            // G: the portal and the GitHub App
            string G = Paragraph(Record_, "**G. The portal's pre-submission review** [V]");
            foreach (string Fact in new[] { "the maintainer signed in himself through Unraid's own sign-in; no credential, code, cookie, account name, account or installation identifier or e-mail address is in any record.",
                "before Validate the portal requires the GitHub App \"Unraid Community Apps\", published by the GitHub organization `unraid`, with Contents read and Issues write", "it is installed for the one repository `ShaunAnthonyHathaway/campertron-unraid` only.", "It has created no issue",
                "no permission or repository is added to it without approval.", "**Validate:** four checks passed", "**Scan:** seven checks passed", "No warning, no error, no duplicate application", "**Stopped at Review** (step 3 of 5): \"Continue to Submit\" was never pressed; nothing was submitted;",
                "so there is no stored draft. No 2FA acknowledgement appeared up to that step.", "**The install fields' visibility, unresolved:**" })
            {
                Assert.That(G, Does.Contain(Fact), "G: " + Fact);
            }
            // H: PRs #3 and #4
            string H = Paragraph(Record_, "**H. The template repository's pull requests #3 and #4** [V]");
            foreach (string Fact in new[] { "the shorter Overview the maintainer approved (five sentences, 498 characters)", "`bc0eca7153b77b8044a0c7ee2a2fdaefa86d6451`", "as `cad9d754d0cbf48663131df7805ca8a7cabde48b`", "run #5 (48398143128) passed", "run #6 (48398275234) passed", "the validator 107 checks (709 assertions)",
                "The portal's Validate and Scan were run again on it, with the same result", "#4, the status corrections:", "`d0f6289354107067f167cd8fb8da41ff30a91bcc`", "as `20b2584e34c19a72a210c14c7816bdd2e62558e4`", "run #7 (48405557631) passed", "run #8 (48405666266) passed", "(128 checks, 668 assertions)",
                "**No functional template change:**", "SHA-256 `84f6106b4808f0178b71e4b35c217a01e564b7abc3f67b508f610e2bf4d68c04`" })
            {
                Assert.That(H, Does.Contain(Fact), "H: " + Fact);
            }
            // I: the stopped phases and the blocker
            string I = Paragraph(Record_, "**I. The stopped Phases D and E** [V]");
            foreach (string Fact in new[] { "**the installation:**", "only 8790 was published.", "**The setup and the sign-in occurred before the blocker was found:** the maintainer completed the setup code and the sign-in himself; the code and the password were never seen or recorded.",
                "**offered exactly one internal address**: the container's own on Docker's default bridge (172.17.x.x, `eth0`)", "**The host Beam mapping was missing:**", "**Reachability from another computer on the network failed:**", "**The root cause**", "`BeamAddresses.CheckListenAddress` refuses a wildcard by design (ER-49, D148)",
                "**No Beam receiver was started**", "**The stop** was the maintainer's instruction", "**Incidental first-use observations on the FUSE path, unclassified**", "not a result of Phase D, and no integrity check was run", "**The complete cleanup:**", "**No server drift:**", "**No repository or publication change:**" })
            {
                Assert.That(I, Does.Contain(Fact), "I: " + Fact);
            }
            // J: the investigation, the decisions and the sequence
            string J = Paragraph(Record_, "**J. The design investigation** [V]");
            foreach (string Fact in new[] { "read-only): it changed neither repository, made no branch, commit, push or pull request, built and published nothing, and touched neither Unraid nor the portal.", "One slip, corrected at once:", "names Campertron nowhere: not listed.",
                "**The approved decisions** are D188's", "**`v0.6.1`**, a patch release.", "**The exact next sequence** (D188 (17)): 1 this records pull request; 2 the Campertron library pull request;", "12 the separate approval of the submission. **The implementation has not started.**" })
            {
                Assert.That(J, Does.Contain(Fact), "J: " + Fact);
            }
            // the accepted state of the other repository, and K: the limits
            Assert.That(Record_, Does.Contain("**The template repository's accepted state** [V]: `main` at `20b2584e34c19a72a210c14c7816bdd2e62558e4`, the merge of its pull request #4; public; not submitted and not listed; the GitHub App installed for it only; no ruleset; its eight runs successful"));
            string K = Paragraph(Record_, "**K. The evidence's limits** [V]");
            foreach (string Limit in new[] { "the feed's handling of `PostArgs` remains unconfirmed;", "the feed's handling of `ExtraParams` remains unconfirmed;", "the feed's handling of the `Config` entries remains unconfirmed", "No Community Applications submission has occurred.", "The 2FA acknowledgement remains unresolved.",
                "The IPv6 wildcard bind in a container remains to be implemented and tested.", "The corrected behavior on Unraid remains to be tested after `v0.6.1`.", "Kept out of every record (the instruction's redaction): the server's address and name, the setup code, passwords, cookies, the account's e-mail address, tokens" })
            {
                Assert.That(K, Does.Contain(Limit), "K: " + Limit);
            }
            // the redaction, over every text of this pull request: no private address, MAC, code, credential, time zone or other path
            const string Sensitive = @"\b(10\.\d{1,3}|172\.(1[6-9]|2\d|3[01])|192\.168)\.\d{1,3}\.\d{1,3}\b|\b([0-9a-f]{2}:){5}[0-9a-f]{2}\b|>>>\s*\S+\s*<<<|\b(setup code|code|password|token|cookie)\s*(is|was|[:=])\s*[`""']?[A-Za-z0-9+/_-]{6,}[`""']?(?=[\s.,;)]|$)|\bAsia/|\bAmerica/|\bEurope/|\bAustralia/|\b[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}\b";
            List<(string Name, string Text)> All = Statements().Concat(new (string Name, string Text)[] { ("§GM (moved)", Gm()) }).ToList();
            List<string> Found = All.SelectMany(T => Regex.Matches(T.Text, Sensitive, Loose).Select(M => T.Name + ": " + M.Value)).ToList();
            Assert.That(Found, Is.Empty, "no private address, MAC, code, credential, time zone or e-mail address:\n" + string.Join("\n", Found));
            Assert.That(Regex.IsMatch("the container's address 172.17.0.7 on eth0", Sensitive, Loose), Is.True);
            Assert.That(Regex.IsMatch("the setup code was Xk29fQ7b", Sensitive, Loose), Is.True);
            Assert.That(Regex.IsMatch("the log line >>> AB12-CD34 <<<", Sensitive, Loose), Is.True);
            Assert.That(Regex.IsMatch("Docker's default bridge (172.17.x.x, `eth0`)", Sensitive, Loose), Is.False, "the range's name is no address");
            List<string> Paths = All.Where(T => T.Name != "current-state.md" && T.Name != "roadmap-plans.md").SelectMany(T => Regex.Matches(T.Text, @"/(mnt|boot|var|home|root)/[^\s`)]*").Select(M => T.Name + ": " + M.Value))
                .Where(P => !Regex.IsMatch(P, @": (/mnt/(user/appdata(/(campertron(-test)?/?(config|cache)?)?)?|cache/…)|/home/app)$")).ToList();
            Assert.That(Paths, Is.Empty, "no server path but the appdata defaults:\n" + string.Join("\n", Paths));
            Assert.That(Regex.IsMatch(": /boot/config/plugins/x", @": (/mnt/(user/appdata(/(campertron(-test)?/?(config|cache)?)?)?|cache/…)|/home/app)$"), Is.False);
        }

        [Test]
        public void Gm_HoldsTheTextItReplaced_AndTheCoresHeadroomAsItWasThen()
        {
            // the text §GM moved is the text it says; the state before D188 is read there
            string Record_ = Gm();
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record_), Is.EqualTo(8), "§GM moved eight blocks of the current state");
            Assert.That(Record_, Does.Contain("  > - **The Unraid Community Applications milestone is under way with its read-only audit** (2026-12-09, §GL; D184, D187; `unraid-ca-plan.md`): the published `v0.6.0` image can be listed without a product release unless contained testing proves a genuine container defect;")
                .And.Contain("  >   Unraid finds a new image by comparing the installed image's digest with `latest`'s").And.Contain("  > - **The Unraid milestone (D187, §GL):** its audit read the portal without signing in"));
            string Headroom = Stated(Record_).Split('\n').Single(L => L.StartsWith("**The core's headroom** [V]:", StringComparison.Ordinal));
            Assert.That(Headroom, Is.EqualTo("**The core's headroom** [V]: the always-loaded core was 121,757 characters before this pull request (`CLAUDE.md` 44,366, the router 49,397, `current-state.md` 27,994) and is 124,612 after it (44,690, 50,736 and 29,186). That adds 2,855 and leaves the core 1,388 below the tests' cap of 126,000, 5,388 below the policy's warning at 130,000 and 15,388 below its limit of 140,000."));
            Assert.That(PublicationTests.RecordGL(), Does.Contain("121,757 after it"), "§GL's after is §GM's before");
            Assert.That(Stated(Record_), Does.Contain("**Owed** (each with its own approval where it needs one): this pull request's checks, merge, post-merge check and cleanup, to the next record (§GN);"));
        }

        [Test]
        public void TheCurrentState_SaysWhatIsAuthorized_AndGoHoldsTheTextItReplacedAndMoved_WithTheCoresHeadroom()
        {
            string Now = Current();
            // since §GU: candidate #242 superseded for the release (D191), what the current state said from §GT until it read in §GU's
            // moved blocks; from §GS until §GT in §GT's, from §GR until §GS in §GS's and from §GQ until §GR in §GR's
            Assert.That(PublicationTests.MovedGU("The top: Last verified"), Is.EqualTo("Last verified: 2026-12-11 UTC (after candidate #242's acceptance and `v0.6.1`'s notes, D190, §GT; earlier ones: §GS back to §DE; former text: §GT). Update this file in the same pull request as any change it describes."));
            Assert.That(PublicationTests.MovedGU("Repository: `master`"), Does.Contain("D189's Send destination (§GQ) and, since §GT, its curated notes (§Changes on `master` since `v0.6.0`)."));
            Assert.That(PublicationTests.MovedGU("§Changes on `master` since `v0.6.0`: the merges line"), Does.Contain("PR #242's in §GS; PR #243's in §GT; PR #244's is owed to the next record."));
            Assert.That(PublicationTests.MovedGU("Roadmap position: the active patch release"), Does.Contain("on `master` the web UI and the interactive console in a container receive through the published port, and the desktop GUI never enters that scope."));
            Assert.That(PublicationTests.MovedGU("Roadmap position: authorized now"), Does.StartWith("- Authorized now (Microsoft 365 Copilot's and the maintainer's instruction of 2026-12-11 UTC, D190): this records pull request alone (record §GT,"));
            Assert.That(PublicationTests.MovedGT("The top: Last verified"), Does.StartWith("Last verified: 2026-12-11 UTC (after TD-88's tests-only correction, §GS; earlier ones: §GR back to §DE; former text: §GS)."));
            Assert.That(PublicationTests.MovedGT("Repository: `master`"), Does.Contain("and `v0.6.1`'s product changes, none published: its library part (§GN), its adapters, the image's `EXPOSE 8791` and the release smoke test's container Beam receive (§GO), and D189's Send destination (§GQ); since §GR the README's table of interfaces keeps each command on one line (§Changes on `master` since `v0.6.0`)."));
            Assert.That(PublicationTests.MovedGT("§Changes on `master` since `v0.6.0`: the merges line"), Does.Contain("PR #241's in §GR; PR #242's in §GS; PR #243's is owed to the next record."));
            Assert.That(PublicationTests.MovedGT("Roadmap position: authorized now"), Does.StartWith("- Authorized now (the maintainer's instruction of 2026-12-10 UTC, after Microsoft 365 Copilot reviewed PR #242): TD-88's tests-only correction alone, with its regression tests, documents, record §GS, checks, merge, post-merge check and cleanup; then stop before a new candidate's dispatch."));
            Assert.That(PublicationTests.MovedGT("Open risks: the Unraid milestone and container Beam"), Does.StartWith("- **The Unraid milestone and container Beam (D187 to D189; §GL to §GR):** proven: in a bridge container the published `v0.6.0` offers a Beam receiver only a Docker-internal address, and the template has no Beam port; corrected on `master` (§GN, §GO), unpublished until `v0.6.1`.")
                .And.Contain("untested: a container receiving from or sending to another computer, an advertised address that is wrong (never verified), the corrected behavior on Unraid."));
            // (since §GV the current state's own lines are V061WordingTests'; as it said them from §GU until §GV: §GV's moved blocks below)
            Assert.That(Now, Does.Contain("it names the web UI's port 8790 (D85) and, since §GO, a container's Beam receive port 8791 (D188), and publishes neither;"));
            // (until §HB, which moved these lines at `v0.6.1`'s publication)
            Assert.That(PublicationTests.StateUntilHB(), Does.Contain("- **`v0.6.1`'s records and scope lock: container-aware Beam** (D188;").And.Contain("PR #237 (`dbeda73`, merged as `4572250`); §GM.").And.Contain("PR #236 (`bfd43fd`, merged as `b53bd50`); §GL.")
                .And.Contain("- **`v0.6.1`'s library part: container-aware Beam receiving** (D188, no new decision; the library and its tests): PR #238 (`f6f2607`, merged as `8de768f`); §GN.")
                .And.Contain("- **`v0.6.1`'s adapters, container metadata, documentation and release Beam smoke test** (D188, no new decision;").And.Contain("the guides): PR #239 (`ac2571c`, merged as `5d9f96a`); §GO.")
                .And.Contain("- **`v0.6.1`'s readiness** (D188, no new decision; documents and tests): PR #240 (`0278f13`, merged as `fcb4e91`); §GP.")
                .And.Contain("- **`v0.6.1`'s Send settings by Beam correction** (D189;").And.Contain("PR #241 (`facffbb`, merged as `1ab5632`); §GQ.")
                .And.Contain("Merged (§GN, §GO): in a container the web UI and the interactive console receive through the published port; the desktop GUI never enters that scope.")
                .And.Contain("None of it is published: `v0.6.0` stays the latest release and keeps the defect; the private Unraid validation and Phases D and E are pending. D187's \"no product release\" and \"no Beam port\" are superseded.")
                .And.Contain("the published `v0.6.0`'s container Beam defect is proven, and corrected on `master` (§GN, §GO), unpublished until `v0.6.1`."));
            // (the Unraid risk as the current state said it from §GT until §GW, which keeps it)
            Assert.That(PublicationTests.MovedGW("Open risks: the Unraid milestone and container Beam"), Does.StartWith("- **The Unraid milestone and container Beam (D187 to D190; §GL to §GT):** proven: in a bridge container the published `v0.6.0` offers a Beam receiver only a Docker-internal address, and the template has no Beam port; corrected on `master` (§GN, §GO), unpublished until `v0.6.1`."));
            // as the current state said it from §GU until §GV, which keeps each replaced block
            Assert.That(PublicationTests.MovedGV("The top: Last verified"), Does.StartWith("Last verified: 2026-12-11 UTC (after D191's console correction, §GU; earlier ones: §GT back to §DE; former text: §GU)."));
            Assert.That(PublicationTests.MovedGV("Repository: `master`"), Does.Contain("D189's Send destination (§GQ), its curated notes (§GT) and D191's console correction (§GU)."));
            Assert.That(PublicationTests.MovedGV("§Changes on `master` since `v0.6.0`: the merges line"), Does.Contain("PR #243's in §GT; PR #244's in §GU; PR #245's is owed to the next record."));
            Assert.That(PublicationTests.MovedGV("Roadmap position: candidate #242"), Does.Contain("None of it is published: `v0.6.0` stays the latest release and keeps the defect, `campertron-unraid` is unchanged and has no Beam port, the private Unraid validation and Phases D and E are pending, and no Community Applications submission occurred. D187's \"no product release\" and \"no Beam port\" are superseded."));
            Assert.That(PublicationTests.MovedGV("Roadmap position: authorized now"), Does.StartWith("- Authorized now (the maintainer's instruction of 2026-12-11 UTC, D191): this correction's pull request alone ("));
            // as the current state said it from §GR until §GS, which keeps each replaced block
            Assert.That(PublicationTests.MovedGS("The top: Last verified"), Does.StartWith("Last verified: 2026-12-10 UTC (after `v0.6.1`'s readiness revalidation after D189, §GR; earlier ones: §GQ back to §DE; former text: §GR)."));
            Assert.That(PublicationTests.MovedGS("§Changes on `master` since `v0.6.0`: the merges line"), Does.Contain("PR #240's in §GQ; PR #241's in §GR; PR #242's is owed to the next record."));
            Assert.That(PublicationTests.MovedGS("Roadmap position: authorized now"), Does.StartWith("- Authorized now (the maintainer's instruction of 2026-12-10 UTC, after Microsoft 365 Copilot accepted PR #241): the README's table of interfaces and `v0.6.1`'s readiness revalidation alone"));
            // as the current state said it from §GQ until §GR, which keeps each replaced block
            Assert.That(PublicationTests.MovedGR("The top: Last verified"), Does.StartWith("Last verified: 2026-12-10 UTC (after `v0.6.1`'s Send settings by Beam correction, §GQ; earlier ones: §GP back to §DE; former text: §GQ)."));
            Assert.That(PublicationTests.MovedGR("Repository: `master`"), Does.Contain("and `v0.6.1`'s product changes, none published: its library part (§GN), its adapters, the image's `EXPOSE 8791` and the release smoke test's container Beam receive (§GO), and D189's Send destination (§GQ) (§Changes on `master` since `v0.6.0`)."));
            Assert.That(PublicationTests.MovedGR("§Changes on `master` since `v0.6.0`: the line of PR #241"), Does.Contain("- **`v0.6.1`'s Send settings by Beam correction** (D189;").And.Contain("PR #241; §GQ."));
            Assert.That(PublicationTests.MovedGR("§Changes on `master` since `v0.6.0`: the merges line"), Does.Contain("PR #239's in §GP; PR #240's in §GQ; PR #241's is owed to the next record."));
            Assert.That(PublicationTests.MovedGR("Roadmap position: authorized now"), Does.StartWith("- Authorized now (the maintainer's instruction of 2026-12-10 UTC, after candidate #240's personal test): `v0.6.1`'s Send settings by Beam correction alone (D189), with its tests, documents, record §GQ, checks, merge, post-merge check and cleanup; then stop."));
            Assert.That(PublicationTests.MovedGR("Open risks: the Unraid milestone and container Beam"), Does.StartWith("- **The Unraid milestone and container Beam (D187 to D189; §GL to §GQ):**")
                .And.Contain("untested: a container receiving from another computer, an advertised address that is wrong (never verified), the corrected behavior on Unraid."));
            // as the current state said it from §GP until §GQ, which keeps each replaced block
            Assert.That(PublicationTests.MovedGQ("The top: Last verified"), Does.StartWith("Last verified: 2026-12-10 UTC (after `v0.6.1`'s readiness pull request, §GP; earlier ones: §GO back to §DE; former text: §GP)."));
            Assert.That(PublicationTests.MovedGQ("Repository: `master`"), Does.Contain("and `v0.6.1`'s two product changes, neither published: its library part (§GN) and its adapters, the image's `EXPOSE 8791` and the release smoke test's container Beam receive (§GO); its readiness pull request (§GP) changed no product file (§Changes on `master` since `v0.6.0`)."));
            Assert.That(PublicationTests.MovedGQ("§Changes on `master` since `v0.6.0`: the line of PR #240"), Does.Contain("no product, Dockerfile, README, site, workflow, release-policy or template change): PR #240; §GP."));
            Assert.That(PublicationTests.MovedGQ("Roadmap position: authorized now"), Does.StartWith("- Authorized now (the maintainer's approval of 2026-12-10 UTC, after Microsoft 365 Copilot accepted PR #239): `v0.6.1`'s release-readiness preparation and final contained validation alone (the first part of `v0.6.1-plan.md` §The pull requests, in order: step 4), with its documents, tests, record §GP, checks, merge, post-merge check and cleanup; then stop before a candidate's dispatch."));
            Assert.That(PublicationTests.MovedGQ("Open risks: the Unraid milestone and container Beam"), Does.StartWith("- **The Unraid milestone and container Beam (D187, D188; §GL to §GP):**")
                .And.Contain("untested: a container receiving from another computer, the locally built `linux/arm64` image's start (no emulation there), an advertised address that is wrong (never verified), and the corrected behavior on Unraid."));
            // as the current state said it from §GO until §GP, which keeps each replaced block
            Assert.That(PublicationTests.MovedGP("The top: Last verified"), Does.StartWith("Last verified: 2026-12-10 UTC (after `v0.6.1`'s pull request for the adapters, the container metadata, the documentation and the release Beam smoke test, §GO; earlier ones: §GN back to §DE; former text: §GO)."));
            Assert.That(PublicationTests.MovedGP("Repository: `master`"), Does.Contain("and `v0.6.1`'s two product changes, neither published: its library part (§GN) and, since §GO, the adapters, the image's `EXPOSE 8791` and the release smoke test's container Beam receive (§Changes on `master` since `v0.6.0`)."));
            Assert.That(PublicationTests.MovedGP("§Changes on `master` since `v0.6.0`: the lines of PR #233 to PR #239"), Does.Contain("no adapter, presentation, Dockerfile, workflow, README, site or template change): PR #238 (`f6f2607`, merged as `8de768f`); §GN.")
                .And.Contain("no README, site, workflow or template change): PR #239; §GO."));
            Assert.That(PublicationTests.MovedGP("§Changes on `master` since `v0.6.0`: the merges line"), Does.Contain("PR #237's in §GN; PR #238's in §GO; PR #239's is owed to the next record."));
            Assert.That(PublicationTests.MovedGP("Roadmap position: `v0.6.1`, none of it published"), Does.Contain("None of it is published: no candidate exists, `v0.6.0` stays the latest release and keeps the defect, `campertron-unraid` is unchanged and has no Beam port, the private Unraid validation and Phases D and E are pending, and no Community Applications submission occurred. Readiness is not claimed."));
            Assert.That(PublicationTests.MovedGP("Roadmap position: authorized now"), Does.StartWith("- Authorized now (the maintainer's approval of 2026-12-10 UTC, after Microsoft 365 Copilot accepted PR #238): `v0.6.1`'s pull request for the adapters, the container metadata, the documentation and the release Beam smoke test alone (`v0.6.1-plan.md` §The pull requests, in order: step 3), with its tests, record §GO, checks, merge, post-merge check and cleanup; then stop."));
            Assert.That(PublicationTests.MovedGP("Open risks: the Unraid milestone and container Beam"), Does.StartWith("- **The Unraid milestone and container Beam (D187, D188; §GL to §GO):**")
                .And.Contain("untested: a container receiving from another computer, the `linux/arm64` image's receive before a release run, the IPv6 wildcard in a real container, an advertised address that is wrong (never verified), and the corrected behavior on Unraid."));
            // (since §GR a place may name a range that holds §GO, such as "§GM to §GQ")
            // (since §HH a place it rewrote names §HH alone, and §HH keeps the line it replaced, with the records that line named)
            // (since §HI likewise: §HI keeps the lines it replaced; since §HJ, §HJ too)
            Assert.That(Regex.Matches(Now + "\n" + PublicationTests.StateUntilHH() + "\n" + PublicationTests.StateUntilHI() + "\n" + PublicationTests.StateUntilHJ() + "\n" + PublicationTests.StateUntilHL(), @"(Former (text|lines|line)|former text|full text): [^\n]*(§GO\b|§G[A-N] to §G[O-Z]\b)", Loose).Count, Is.GreaterThanOrEqualTo(12), "each rewritten or shortened place names §GO");
            // the text §GN moved is the text it says, and §GN's headroom is as it wrote it (the state it describes is read in §GO's
            // replaced lines below)
            string RecordGn = Gn();
            Assert.That(PublicationTests.VerifiedMovedBlocks(RecordGn), Is.EqualTo(9), "§GN moved nine blocks of the current state");
            Assert.That(RecordGn, Does.Contain("  > Last verified: 2026-12-09 UTC (after D188's scope lock of `v0.6.1`, the container-aware Beam correction, and the Unraid milestone's evidence so far, §GM;")
                .And.Contain("no product file among them. Former text: §FY, §GA to §GD, §GG, §GH, then §GJ.").And.Contain("The design is approved and the scope locked; the implementation has not begun.")
                .And.Contain("  > - Authorized now (the maintainer's approval of 2026-12-09 UTC, after Microsoft 365 Copilot reviewed the read-only design report of the container-aware Beam correction): D188, record §GM,")
                .And.Contain("Untested: the approved container scope (nothing of it exists), its IPv6 wildcard bind and the corrected behavior on Unraid;").And.Contain("Approved and scope-locked, not implemented; it renumbers no later version and redefines none."));
            Assert.That(Stated(RecordGn).Split('\n').Single(L => L.StartsWith("**The core's headroom** [V]:", StringComparison.Ordinal)),
                Does.StartWith("**The core's headroom** [V]: the always-loaded core was 124,612 characters before this pull request (`CLAUDE.md` 44,690, the router 50,736, `current-state.md` 29,186) and is 125,427 after it (44,681, 50,736 and 30,010). That adds 815 and leaves the core 573 below the tests' cap of 126,000, 4,573 below the policy's warning at 130,000 and 14,573 below its limit of 140,000."));
            Assert.That(Gm(), Does.Contain("124,612 after it"), "§GM's after is §GN's before");
            // §GO: the thirteen blocks it moved out of the core before adding anything, and the seventeen lines it replaced, each
            // the text it says; the state before the adapters' pull request is read there
            string Record_ = PublicationTests.RecordGO();
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record_), Is.EqualTo(30), "§GO holds thirteen moved blocks and seventeen replaced lines");
            Assert.That(Record_, Does.Contain("\n**The text moved from the core** (2026-12-10 UTC, by this pull request, before it added anything to the core;").And.Contain("\n**The lines this pull request replaced** (in the core, each as it stood at `8de768f`"));
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./current-state\.md`\*\* \(").Count, Is.EqualTo(8 + 11), "eight moved blocks and eleven replaced lines of the current state");
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./README\.md`, the router\*\* \(").Count, Is.EqualTo(5 + 3), "five moved rows and three replaced lines of the router");
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./\.\./\.\./CLAUDE\.md`\*\* \(").Count, Is.EqualTo(3), "three replaced index lines of CLAUDE.md");
            Assert.That(PublicationTests.MovedGO("The top: Last verified"), Does.StartWith("Last verified: 2026-12-10 UTC (after `v0.6.1`'s library pull request for container-aware Beam receiving, §GN; earlier ones: §GM back to §DE; former text: §GN)."));
            Assert.That(PublicationTests.MovedGO("Repository: `master`"), Does.Contain("and, since §GN, one product change: `v0.6.1`'s library part, Beam's container receive scope, which no application uses yet (§Changes on `master` since `v0.6.0`)."));
            Assert.That(PublicationTests.MovedGO("Roadmap position: `v0.6.1`"), Does.Contain("Its library part is merged (§GN) and no application uses it yet: every shipped interface behaves as before, and the defect is uncorrected; the adapters are not begun."));
            Assert.That(PublicationTests.MovedGO("Roadmap position: authorized now"), Does.StartWith("- Authorized now (the maintainer's approval of 2026-12-09 UTC, after Microsoft 365 Copilot accepted PR #237): `v0.6.1`'s library pull request alone (`v0.6.1-plan.md` §The pull requests, in order: step 2), with its tests, record §GN, checks, merge, post-merge check and cleanup; then stop."));
            Assert.That(PublicationTests.MovedGO("Open risks: the Unraid milestone and container Beam"), Does.StartWith("- **The Unraid milestone and container Beam (D187, D188; §GL, §GM):** proven: in a bridge container the published `v0.6.0` offers a Beam receiver only a Docker-internal address, and the template has no Beam port; uncorrected until `v0.6.1`. The library's container scope (§GN) ran only in an isolated network namespace on Linux x64, through no application;"));
            Assert.That(PublicationTests.MovedGO("Roadmap boundaries: `v0.6.1`"), Does.Contain("Approved and scope-locked; its library part merged (§GN), its adapters not begun; it renumbers no later version and redefines none."));
            // the core's headroom, as §GO says it: moved first, then added to, and well below where it was (the core since then is
            // V061ReadinessTests' and §GP's)
            string[] Core = { Read("CLAUDE.md"), Read("docs", "ai-context", "README.md"), Read("docs", "ai-context", "current-state.md") };
            int Total = Core.Sum(T => T.Length);
            Assert.That(Total, Is.LessThan(126_000), "the core stays below the tests' cap");
            Assert.That(Core.SelectMany(T => T.Split('\n')).Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no core line over 1,000 characters");
            Assert.That(Stated(Record_), Does.Contain("**The core's headroom, first** [V]: §GN left the always-loaded core 573 characters below the tests' cap, so this pull request moved text before it added any. At `8de768f` the core was 125,427 characters (`CLAUDE.md` 44,681, the router 50,736, `current-state.md` 30,010).")
                .And.Contain("That left 120,885 (44,681, 49,566 and 26,638): 4,542 fewer, 5,115 below the cap."));
            string Headroom = Stated(Record_).Split('\n').Single(L => L.StartsWith("**The core's headroom, after** [V]:", StringComparison.Ordinal));
            Assert.That(Headroom, Does.Contain("125,427 characters before this pull request (`CLAUDE.md` 44,681, the router 50,736, `current-state.md` 30,010), 120,885 after its move, and")
                .And.Contain("is 122,824 after it (44,789, 49,731 and 28,304)")
                .And.Contain("That is 2,603 fewer than before").And.Contain("3,176 below the tests' cap of 126,000, 7,176 below the policy's warning at 130,000 and 17,176 below its limit of 140,000"));
            Assert.That(PublicationTests.RecordGP(), Does.Contain("At `5d9f96a` the core was 122,824 characters (`CLAUDE.md` 44,789, the router 49,731, `current-state.md` 28,304)"), "§GO's after is §GP's before");
            Assert.That(126_000 - Total, Is.GreaterThanOrEqualTo(3_000), "a real margin below the cap for this pull request and the readiness work after it (573 before it)");
            // the plans are not in the core, and stay within their budgets
            Assert.That(Read("CLAUDE.md"), Does.Not.Contain("v0.6.1-plan.md").And.Not.Contain("unraid-ca-plan.md"), "the plans are routed, not imported");
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(Plan()), Is.LessThan(60_000));
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(UnraidPlan()), Is.LessThan(60_000));
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(Read("docs", "ai-context", "history", "validation", "gi_v0.6.0.md")), Is.LessThan(250_000));
        }

        [Test]
        public void Gn_RecordsPr237sCompletion_TheLibraryPullRequest_ItsFortyControls_AndTheNamespacesCounters()
        {
            string Record_ = Stated(Gn());
            // PR #237's completion, each identity in full
            Assert.That(Record_, Does.Contain("**A. PR #237's completion** [V]").And.Contain("`a2993141c26e664c3dd83b87194858703d77e031`").And.Contain("`c8665ff6e8caa46c28c3149e98ab4bcad14ae985`").And.Contain("`dbeda732bb9879d9fac482a2e7eb5a753e5403d4`")
                .And.Contain("CI #551 (48427729004").And.Contain("`e885c81e152ddb30631289e5d0b7d2257ba98b25`").And.Contain("merged on 2026-12-09 at 23:22:08 UTC as `45722502ef045ffce3133226888382ee456a6b70`").And.Contain("tree `e72aee45e6feba7e9663b9d06c23d7c0c76074c4`")
                .And.Contain("CI #552 (48429777205"));
            // what the pull request is, and what it leaves
            Assert.That(Record_, Does.Contain("the branch `v0.6.1/beam-container-library`").And.Contain("**The root cause, confirmed in the source** [V]").And.Contain("**The container's word** [V]").And.Contain("**The container scope and its listeners** [V]")
                .And.Contain("**The advertised endpoint** [V]").And.Contain("**The words** [V]").And.Contain("**Native behavior and the limits** [V]").And.Contain("**What was decided inside D188, and what is left to the adapters** [I]")
                .And.Contain("**The one file outside the library, its tests and the records** [V]: `.github/release-policy/windows-test-summary.py`")
                .And.Contain("No new decision: D188 holds every rule above."));
            // the controls: forty, each detected, restored and uncommitted
            string[] Rows = Gn().Split('\n').Where(L => Regex.IsMatch(L, @"^\| LC\d+[a-z]? \|")).ToArray();
            Assert.That(Rows, Has.Length.EqualTo(40));
            Assert.That(Rows.Select(R => Regex.Match(R, @"^\| LC(\d+)").Groups[1].Value).Distinct().Select(int.Parse), Is.EqualTo(Enumerable.Range(1, 35)), "the instruction's thirty-five, in order");
            Assert.That(Rows.Where(R => !Regex.IsMatch(R, @"\| [1-9]\d* failed \((contained|the namespace)\) \| `")), Is.Empty, "each was seen by at least one named test");
            Assert.That(Record_, Does.Contain("**The negative controls** [V] LC01 to LC35").And.Contain("Each mutation was put back from the bytes read before it and none was committed"));
            // the namespace's counters: nothing left it, nothing was looked up, nothing remained
            Assert.That(Record_, Does.Contain("**The contained network tests** [V]").And.Contain("no default route, IPv4 or IPv6").And.Contain("UDP datagrams sent: 0 before and 0 after, for IPv4 and for IPv6")
                .And.Contain("listening sockets afterwards: none, TCP or UDP").And.Contain("Nothing of them ran against the workstation's network, the Unraid server or the published image."));
            Assert.That(Record_, Does.Contain("**Owed** (each with its own approval where it needs one): this pull request's checks, merge, post-merge check and cleanup, to the next record (§GO);"));
        }
    }
}
