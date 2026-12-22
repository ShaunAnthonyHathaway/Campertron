using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // Record §HX and TD-94, read as files of the repository: PR #273's completion and the green check of master after it; the cause,
    // an answer's body read without the time limit and the cancellation; and the correction, in NotificationHttp's source: one token
    // for the send and every read. The requests themselves run in NotificationHttpTimeLimitTests. Read-only; nothing is run or fetched.
    public class V071TimeLimitTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Context(string Name) => Read("docs", "ai-context", Name);
        private static string Current() => Context("current-state.md");
        private static string Record() => PublicationTests.RecordHX();
        private static string Source() => Read("CampertronLibrary", "function", "Base", "NotificationHttp.cs").Replace("\r\n", "\n");

        // §HX without the text it moved, and without its controls' tables, which name the defects
        private static string Written() => Record()[..Record().IndexOf("**The text moved from the core**", StringComparison.Ordinal)];
        private static string Stated() => Regex.Replace(Written(), @"(?m)^\| T[LH]\d{2} \|[^\n]*\n", string.Empty);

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
        public void RecordHX_FollowsHW_NamesItsApprovalAndItsLimits_AndHasNoPlaceholderOrPrivateValue()
        {
            string File_ = Read("docs", "ai-context", "history", "validation", "hq_v0.7.0.md");
            Assert.That(Regex.Matches(File_, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value).Take(8), Is.EqualTo(new[] { "HQ", "HR", "HS", "HT", "HU", "HV", "HW", "HX" }));
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(File_), Is.LessThan(250_000));
            Assert.That(Written().Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            Assert.That(Record(), Does.Not.Match("@[A-Z0-9]+@").And.Not.Contain("/home/").And.Not.Match(@"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").And.Not.Match(@"[\w.+-]+@[\w-]+\.[a-z]{2,}"), "no placeholder, home folder, address or e-mail address");
            string Approval = Paragraph("**The approval** [V]");
            foreach (string Quoted in new[] { "Shaun authorizes this correction by choosing to execute this prompt.", "Do not begin PR 3.", "Ensure that the timeout applies to the complete HTTP notification operation", "Do not introduce arbitrary new timeout values.",
                "Do not introduce automatic retries.", "Do not implement Pushover." })
            {
                Assert.That(Approval, Does.Contain("\"" + Quoted + "\""));
            }
            foreach (string Set in new[] { "TL", "TH" })
            {
                string[] Controls = Regex.Matches(Record(), @"(?m)^\| (" + Set + @"\d{2}) \| [^|\n]+ \| \d+ failed[^|\n]* \|$").Select(M => M.Groups[1].Value).ToArray();
                Assert.That(Controls, Is.EqualTo(Enumerable.Range(1, Controls.Length).Select(I => $"{Set}{I:00}")).And.Length.GreaterThanOrEqualTo(8), "each control seen");
                Assert.That(Context("history/README.md"), Does.Contain($"{Set}01 to {Set}{Controls.Length:00}"), "the index's number of them");
            }
            Assert.That(Context("history/README.md"), Does.Contain("\n| §HX, with the text moved from `../current-state.md` and `../README.md` (the router) on "));
            Assert.That(PublicationTests.RecordHW(), Does.Match(@"this pull request's checks, merge, post-merge CI and cleanup, to the next record \(§HX\)"), "what §HW owed");
        }

        [Test]
        public void PR273sCompletion_IsRecorded_WithMastersGreenCheck_AndCI626StaysAFailure()
        {
            Assert.That(Paragraph("**PR #273's checks and merge** [V]"), Does.Contain("47 files, 484 lines added and 161 removed").And.Contain("the head `2efe8950a1a53005a324ea35f7e7b3864ee6405d`")
                .And.Contain("CI #627 (49876578688, `pull_request`, attempt 1,").And.Contain("No Release dry run and no Pages run started")
                .And.Contain("as `09a186df2e5c29a2ae6ec06f101e0a8e856ee8bb` (parents `782fc5d` and `2efe895`), a merge commit whose tree is the head's exactly (`1090903a546680094484bf557b4eb18f9c7fcf82`)")
                .And.Contain("(`06ed0fa7a54985d01b54ce2f51c1926325cc41b6`) was kept"));
            Assert.That(Paragraph("**`master`'s check is green again** [V]"), Does.Contain("post-merge CI #628 (49879538310, `push`, on `09a186d`, attempt 1,").And.Contain("passed in both jobs (153711106094 and 153711105329)").And.Contain("CI #626 stays a failure, never rerun (§HW)."));
            Assert.That(PublicationTests.MovedHY("§Changes on `master` since `v0.7.0`: the merges"), Does.StartWith("PR #273's merge and its post-merge CI #628, which passed, are recorded in §HX; PR #274's merge is owed to the next record."));
            Assert.That(Regex.Matches(Current() + Stated(), @"CI #626 (passed|succeeded|was green|is green)", Loose).Select(M => M.Value), Is.Empty);
        }

        // what was read or measured and what is only likely are kept apart
        [Test]
        public void TheCause_IsReadAndMeasured_AndWhatIsOnlyLikelyIsCalledAnInference()
        {
            Assert.That(Paragraph("**TD-94's cause** ["), Does.Contain("`HttpCompletionOption.ResponseHeadersRead`").And.Contain("which takes no token and has no time limit").And.Contain("every version from `v0.2.0` to `v0.7.0` has it"));
            Assert.That(Paragraph("| Where the server stops |"), Does.Contain("| still waiting after 8 seconds, at both | ended at 1.00 s (`Timeout`) and 0.30 s (`Canceled`)"));
            Assert.That(Paragraph("**What a user can meet** [V]"), Does.Contain("- [I] Such a server may have passed the notification on before it stalled;").And.Contain("was a delivery before and is a failure now"));
            Assert.That(Paragraph("**Two ends that .NET makes itself** ["), Does.Contain("- [I] A name's lookup that does not end is in the first group").And.Contain("No lookup was made to prove it."));
            Assert.That(Paragraph("**What stays uncertain** [I]"), Does.Contain("no real ntfy server was asked"));
        }

        // one token for all of the request: the send has it, the body is read with it, and nothing else limits or ends a request
        [Test]
        public void TheRequest_HasOneTimeLimitAndTheCallersCancellation_ForItsSendAndEveryRead()
        {
            string Text = Source(), Code = Regex.Replace(Text, @"(?m)^\s*//[^\n]*\n", string.Empty);
            Assert.That(Code, Does.Contain("{ Timeout = Timeout.InfiniteTimeSpan };").And.Contain("using var Limit = CancellationTokenSource.CreateLinkedTokenSource(Cancel);").And.Contain("Limit.CancelAfter(TimeSpan.FromSeconds(TimeoutSeconds));"));
            Assert.That(Regex.Matches(Code, @"CancelAfter\(|new CancellationTokenSource\("), Has.Count.EqualTo(1), "one limit, and no second one");
            Assert.That(Regex.Matches(Code, @"Client\.Send(Async)?\("), Has.Count.EqualTo(1), "one attempt");
            Assert.That(Code, Does.Contain("HttpCompletionOption.ResponseHeadersRead, Limit.Token)").And.Contain("ReadBounded(Response, Status, Limit.Token)").And.Contain(".ReadAsync(Buffer.AsMemory(Count), Limit)"));
            Assert.That(Code, Does.Not.Match(@"\.Read\(|\.WaitAsync\(|\.Wait\(|Thread\.Sleep|Task\.Run|Task\.Delay"), "no read without the token, no wait that leaves the read behind, no pause");
            Assert.That(Text, Does.Not.Contain("holds the send"), "the source names no open defect");
        }

        // a monitoring's Stop interrupts no publish (ER-36): the delivery hands none of its cancellation on, as before
        [Test]
        public void TheMonitoringsPublish_GetsNoCancellation_AsBefore()
        {
            string Text = Read("CampertronLibrary", "function", "Base", "Notifications.cs");
            Assert.That(Text, Does.Contain(" = (Ntfy, Message) => NtfyPublisher.Publish(Ntfy, Message);").And.Contain("PublishNtfy(Config.NtfyConfig!, Message);"));
            Assert.That(Regex.Matches(Text, @"\bPublishNtfy\("), Has.Count.EqualTo(1), "one call");
            Assert.That(Paragraph("**What stays as it was** [V]"), Does.Contain("The monitoring's Stop still never interrupts a check that sends (ER-36): no cancellation was added to the monitoring's publish"));
            Assert.That(Context("engineering-rules.md"), Does.Contain("or pass a monitoring's Stop to a publish (ER-36)."));
        }

        // Release dry run #257's failure was the stand-in server's: its accepts end before its listener does, or a loop between two
        // accepts asks a stopped listener for the next one, which throws
        [Test]
        public void TheStandInServer_EndsItsAcceptsBeforeItsListener_AsDryRun257Showed()
        {
            string Text = Read("CampertronUnitTests", "function", "Base", "StandInHttpServer.cs").Replace("\r\n", "\n"), Ending = Text[Text.IndexOf("        public void Dispose()\n", StringComparison.Ordinal)..];
            Assert.That(Ending[..Ending.IndexOf("\n        }\n", StringComparison.Ordinal)].Split('\n').Select(L => L.Trim()).Where(L => L.EndsWith(';')), Is.EqualTo(new[]
            {
                "Quit.Cancel();", "Accepting.Wait(TimeSpan.FromSeconds(30));", "Listener.Stop();", "Task.WhenAll(Connections_).Wait(TimeSpan.FromSeconds(30));"
            }));
            Assert.That(Paragraph("**The first push's Release dry run failed in a test's helper** [V]"), Does.Contain("Release dry run #257 (49911704862, `pull_request`, attempt 1,").And.Contain("309 of 20,000 shutdowns with that order threw").And.Contain("0 of 20,000 with the corrected one").And.Contain("Neither run was rerun"));
        }

        [Test]
        public void TD94_IsResolved_IndexedAndRecorded_WithTheRulesTheArchitectureAndThePlan()
        {
            string Debt = Context("technical-debt.md"), Row = Debt.Split('\n').Single(L => L.StartsWith("| TD-94 |", StringComparison.Ordinal)), Kept = Context("history/technical-debt.md");
            Assert.That(Row, Does.Contain("| resolved (§HX, 2026-12-16, PR #274; unreleased): one time limit and a cancellation for the whole request,").And.Contain("| resolved | — | no | — |").And.EndWith("| [TD-94](history/technical-debt.md#td-94) |"));
            Assert.That(Debt, Does.Contain("\nResolved or closed items of this section: TD-94 (`history/technical-debt.md`).\n").And.Not.Contain("\n### TD-94\n"));
            Assert.That(Kept, Does.Contain("\n### TD-94\n**Issue:** **An answer that stalls after its head holds an ntfy publish.**").And.Contain("**Disposition:** resolved (§HX, 2026-12-16; PR #274,").And.Contain("Released versions, `v0.2.0` to `v0.7.0`, keep the defect."));
            Assert.That(Part(Current(), "Open risks"), Does.Not.Contain("TD-94"));
            Assert.That(Context("business-rules-settings.md"), Does.Contain("There is one time limit for all of it, from the connection to the answer's last byte, and a cancellation ends it wherever it is:").And.Not.Contain("TD-94, open").And.Not.Contain("`HttpClient.Timeout` is `timeoutSeconds`"));
            Assert.That(Context("engineering-rules.md"), Does.Contain("One time limit and a cancellation hold for all of it, the answer's body too, and end the operation, not only the wait for it (TD-94, §HX)").And.Not.Contain("TD-94, open"));
            Assert.That(Context("architecture.md"), Does.Contain("one token (timeoutSeconds, the caller's cancellation) to the answer's last byte").And.Not.Contain("Timeout = timeoutSeconds"));
            string Plan = Context("v0.7.1-plan.md");
            Assert.That(Part(Plan, "Points to confirm before PR 3"), Does.Contain("- **An answer that stalls** (TD-94): corrected before PR 3 (§HX), in `NotificationHttp.Send` alone.").And.Contain("**Settled by D203 (2026-12-16) and PR 3:**"));
            Assert.That(Part(Plan, "Where it stands"), Does.Contain("PR #274 (§HX) TD-94, so the shared request PR 3 uses has one time limit for all of it."));
        }

        // (as the current state said it from §HX until §HY, which moved each line it rewrote; V071PushoverLibraryTests reads it since)
        [Test]
        public void TheCurrentState_AuthorizedTheCorrectionAlone_AndGrantedNoGatedStep()
        {
            string Now = PublicationTests.MovedHY("The top: Last verified") + "\n" + PublicationTests.MovedHY("Repository: `master`") + "\n" + PublicationTests.MovedHY("Repository: the validation baseline");
            string Position = PublicationTests.MovedHY("Roadmap position: authorized now, not authorized and what is next");
            Assert.That(Now, Does.Contain("Last verified: 2026-12-16 UTC (after TD-94's correction, one time limit for a notification's whole request, §HX;").And.Contain("an ntfy server that stalls in its answer no longer holds a notification past `timeoutSeconds` (TD-94, §HX)."));
            Assert.That(Part(Current(), "Changes on `master` since `v0.7.0`"), Does.Contain("- **TD-94 corrected: one time limit, and a cancellation, for a notification's whole HTTP request, its answer's body too (`NotificationHttp`; email and everything else ntfy does are unchanged):** PR #274; §HX.\n"));
            Assert.That(Position.Split('\n').Single(L => L.StartsWith("- Authorized now", StringComparison.Ordinal)), Is.EqualTo(
                "- Authorized now (the maintainer's approval, by the instruction of 2026-12-16 UTC, after Microsoft 365 Copilot's review and acceptance of PR #273): TD-94's correction, one time limit and a cancellation for a notification's whole HTTP request, its tests and its records (§HX), its pull request and its merge; then stop for Microsoft 365 Copilot's review."));
            string NotAuthorized = Position.Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal));
            foreach (string Closed in new[] { "`v0.7.1`'s PR 3 and every later one", "Pushover", "`outputTo: Notifications`", "email's own switch", "a change of the settings transfer or of its format", "any other product code", "a rerun", "another dispatch", "publication recovery", "a replaced asset",
                "a moved or recreated tag", "a candidate, another version", "a workflow change", "a site change", "a hosted setting or ruleset", "installer work" })
            {
                Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
            }
            Assert.That(Position, Does.Contain("- Next: Microsoft 365 Copilot's review of this correction's report; then, each with the maintainer's own approval, the plan's proposals (`v0.7.1-plan.md` §Points to confirm before PR 3) and PR 3,"));
            Assert.That(Regex.Matches(Position, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap grants no gated step");
            Assert.That(V070PublicationTests.Claims(Current()).Concat(V070PublicationTests.Claims(Stated())), Is.Empty);
            Assert.That(V071PlanTests.Found(Now).Concat(V071PlanTests.Found(Stated())), Is.Empty);
            Match Baseline = Regex.Match(Now, @"- The \.NET validation baseline since §HX: ([\d,]+) tests \(([\d,]+) unit, ([\d,]+) GUI, ([\d,]+) web;");
            Assert.That(Baseline.Success, Is.True);
            Assert.That(Context("test-coverage.md"), Does.Contain("counted the same way: " + Baseline.Groups[2].Value + ", " + Baseline.Groups[3].Value + " and " + Baseline.Groups[4].Value + " cases in 252, 52 and 69 classes;"), "test-coverage's account of §HX");
        }

        [Test]
        public void TheLabelsAndTheRoutes_NameRecordHX_AndTheMovedTextIsKept()
        {
            Assert.That(Context("README.md"), Does.Contain("decisions D211, technical debt TD-101, open questions #69, validation records §IJ, §IK and so on").And.Contain("its evidence: records §HU, §HV, §HX to §II | `v0.7.1-plan.md`; `v0.7.1-readiness.md`; `v0.7.1-release-notes-draft.md` (a draft); `v0.7.1-candidate-testing.md` (a plan); `.github/release-notes/v0.7.1.md` (the fragment) |"));
            Assert.That(Context("history/README.md"), Does.Contain("§BA to §II in `validation/`").And.Contain("A new record takes the next free label: §IJ, §IK and so on; D211; R9; TD-101; #69; ER-56; business rule §56."));
            Assert.That(Context("task-routing.md").Split('\n').Single(L => L.StartsWith("| ntfy notifications", StringComparison.Ordinal)), Does.Contain("§HX (the request's one time limit, TD-94)"));
            Assert.That(Context("maintainer-procedures.md"), Does.Contain("with the next free label, §IJ or later"));
            Assert.That(Read("CLAUDE.md").Length + Context("README.md").Length + Current().Length, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record()), Is.EqualTo(8), "§HX holds six blocks of the current state and two of the router");
            Assert.That(PublicationTests.MovedHX("The router's maintenance: the next labels"), Does.Contain("validation records §HX, §HY and so on (in `history/validation/hq_v0.7.0.md`,"));
        }
    }
}
