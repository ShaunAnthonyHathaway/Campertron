using System.Security.Cryptography;
using System.Text.RegularExpressions;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Transfer;

namespace CampertronUnitTests.function.Base
{
    // Record §HY and v0.7.1's PR 3, read as files of the repository: PR #274's completion; D203 in the instruction's words, and D202 as
    // it was written; what §53, ER-55, the plan and the record say of Pushover, against the code; what no package or image has yet;
    // the current state as it was until §HZ, which authorized PR 3 alone; the labels, the core and the text §HY moved. What the code does is
    // the Pushover*Tests', NotificationsModeTests' and NotificationsFormsTests'. Read-only; nothing is run, fetched or written.
    public class V071PushoverLibraryTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Context(string Name) => Read("docs", "ai-context", Name);
        private static string Current() => Context("current-state.md");
        private static string Plan() => Context("v0.7.1-plan.md");
        private static string Record() => PublicationTests.RecordHY();
        private static string Section53() => Part(Context("business-rules-settings.md"), "53. Pushover and `outputTo: Notifications` (decisions D202 and D203; `PushoverConfig`, `PushoverCredentials`, `PushoverPublisher`, `ConfigFiles.KindOf`)");
        private static string Er55() => Context("engineering-rules.md")[Context("engineering-rules.md").IndexOf("\n### ER-55 ", StringComparison.Ordinal)..];

        // §HY without the text it moved, and without its controls' tables, which name the defects
        private static string Written() => Record()[..Record().IndexOf("**The text moved from the core**", StringComparison.Ordinal)];
        private static string Stated() => Regex.Replace(Written(), @"(?m)^\| (PC|TR)\d{2} \|[^\n]*\n", string.Empty);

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

        [Test]
        public void RecordHY_FollowsHX_NamesItsApprovalAndItsLimits_AndHasNoPlaceholderOrPrivateValue()
        {
            string File_ = Read("docs", "ai-context", "history", "validation", "hq_v0.7.0.md");
            Assert.That(Regex.Matches(File_, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value).Take(9), Is.EqualTo(new[] { "HQ", "HR", "HS", "HT", "HU", "HV", "HW", "HX", "HY" }));
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(File_), Is.LessThan(250_000));
            Assert.That(Written().Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            Assert.That(Record(), Does.Not.Match("@[A-Z0-9]+@").And.Not.Contain("/home/").And.Not.Match(@"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").And.Not.Match(@"[\w.+-]+@[\w-]+\.[a-z]{2,}"), "no placeholder, home folder, address or e-mail address");
            Assert.That(Regex.Matches(Written(), @"\b[A-Za-z0-9]{30}\b").Select(M => M.Value), Is.Empty, "nothing of a credential's form");
            Assert.That(Paragraph("**The approval** [V]"), Does.Contain("\"Shaun has approved the remaining Email enablement decision and the Pushover integration direction.\"").And.Contain("Do not begin PR 4 or PR 5.\""));
            foreach ((string Set, int AtLeast) in new[] { ("PC", 42), ("TR", 8) })
            {
                string[] Controls = Regex.Matches(Record(), @"(?m)^\| (" + Set + @"\d{2}) \| [^|\n]+ \| [1-9]\d* failed[^|\n]* \|$").Select(M => M.Groups[1].Value).ToArray();
                Assert.That(Controls, Is.EqualTo(Enumerable.Range(1, Controls.Length).Select(I => $"{Set}{I:00}")).And.Length.GreaterThanOrEqualTo(AtLeast), "each control seen");
                Assert.That(Context("history/README.md"), Does.Contain($"{Set}01 to {Set}{Controls.Length:00}"), "the index's number of them");
            }
            Assert.That(Context("history/README.md"), Does.Contain("\n| §HY, with the text moved from `../current-state.md` and `../README.md` (the router) on "));
            Assert.That(PublicationTests.RecordHX(), Does.Match(@"this pull request's checks, merge, post-merge CI and cleanup, to the next record \(§HY\)"), "what §HX owed");
        }

        [Test]
        public void PR274sCompletion_IsRecorded()
        {
            Assert.That(Paragraph("**PR #274's checks and merge** [V]"), Does.Contain("57 files, 1,272 lines added and 183 removed").And.Contain("the head `737f460fee1ad63189bbf272f0a0e96ef1265ea2`")
                .And.Contain("the failed Release dry run #257, which was never rerun").And.Contain("CI #630 (49920050732, `pull_request`, attempt 1,").And.Contain("Release dry run #258 (49920050838, `pull_request`, attempt 1,")
                .And.Contain("as `ed6713079fc07de6a04b599b2cb83a8971bae2fa` (parents `09a186d` and `737f460`), a merge commit whose tree is the head's exactly (`a018dcfc0c3814a1396132241682c2bbe3e9c68a`)")
                .And.Contain("Post-merge CI #631 (49923528472, `push`, on `ed67130`, attempt 1,").And.Contain("No Pages run started").And.Contain("(`06ed0fa7a54985d01b54ce2f51c1926325cc41b6`) was kept"));
            Assert.That(PublicationTests.MovedHZ("§Changes on `master` since `v0.7.0`: the merges"), Does.StartWith("PR #274's merge and its post-merge CI #631, which passed, are recorded in §HY; PR #275's merge is owed to the next record."));
        }

        [Test]
        public void D203_QuotesTheInstruction_SettlesThePlansPoints_AndD202StaysAsItWasWritten()
        {
            string Text = Decision("D203");
            foreach (string Quoted in new[]
            {
                "Shaun has approved the remaining Email enablement decision and the Pushover integration direction.",
                "Shaun explicitly approves an optional Email enabled setting for the new Notifications mode.",
                "Email must be explicitly enabled. Do not infer Email enablement merely because Email configuration exists.",
                "Neither legacy mode may unexpectedly enable Pushover.", "Preserve the existing no-fallback rule.",
                "Do not embed a shared Campertron application token in the distributed software. Each user must configure their own credentials.",
                "An existing search must not unnecessarily prevent unrelated Email or ntfy monitoring. When a genuine filename collision prevents Pushover configuration, report it using clear, sanitized wording."
            })
            {
                Assert.That(Text, Does.Contain("\"" + Quoted + "\""), Quoted);
            }
            Assert.That(Regex.Matches(Text, @"(?m)^\((\d+)\) ").Select(M => int.Parse(M.Groups[1].Value)), Is.EqualTo(Enumerable.Range(1, 9)));
            Assert.That(Text.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            Assert.That(System.Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(Decision("D202").TrimEnd('\n')))), Is.EqualTo("4d998fbefbd89dd8eb12c8608add757de31ad5edfad2106eef2d140d3e9287c8"), "D202's record, byte for byte");
            string Index = Context("decisions.md"), Row = Index.Split('\n').Single(L => L.StartsWith("| D203 |", StringComparison.Ordinal));
            Assert.That(Row, Does.Contain("| 2026-12-16 | current (extends D202) | D204 (its interfaces), D205 (the transfer) |").And.EndWith("[D203](history/decision-log-d181.md#d203) |"));
            Assert.That(Index, Does.Contain("the current index of the decisions D1 to D214 and").And.Contain("A new decision takes the next free ID, D215"));
            Assert.That(Part(Plan(), "Points to confirm before PR 3"), Does.Contain("**Settled by D203 (2026-12-16) and PR 3:** 1, 2 and 3 as proposed (the sentence of 2 with PR 4's forms); 4 the other way:").And.Contain("5 stays PR 5's."));
        }

        // the rules' and the record's account of the send, the credentials and the files is the code's
        [Test]
        public void WhatTheRulesSayOfPushover_IsTheCodes()
        {
            string Rules = Section53();
            Assert.That(PushoverPublisher.Address, Is.EqualTo("https://api.pushover.net/1/messages.json"));
            Assert.That(Rules, Does.Contain("one `POST` to `" + PushoverPublisher.Address + "`").And.Contain("one time limit of " + PushoverPublisher.TimeoutSeconds + " seconds for all of it"));
            Assert.That((PushoverMessages.MaxBodyChars, PushoverMessages.MaxTitleChars, PushoverMessages.MaxLineChars, PushoverMessages.MaxUrlChars), Is.EqualTo((1024, 200, 200, 512)));
            Assert.That(Rules, Does.Contain("a title of at most 200 characters, a body of at most 1,024 and a line of at most 200").And.Contain("one of at most 512 characters, `url`"));
            Assert.That(Paragraph("**Pushover's API, read again** [V]"), Does.Contain("`" + PushoverPublisher.Address + "`").And.Contain("a message of 1,024 characters, a title of 250, a URL of 512").And.Contain("Success is HTTP 200 with a JSON `status` of 1.")
                .And.Contain("nothing differed").And.Contain("PR 3 takes both for refused credentials [I:").And.Contain("no account, no request to the API"));
            foreach (PushoverCredential Credential in PushoverCredentials.All)
            {
                foreach (string Name in new[] { PushoverCredentials.Key(Credential), PushoverCredentials.FileKey(Credential), PushoverCredentials.Variable(Credential) })
                {
                    Assert.That(Rules, Does.Contain("`" + Name + "`"), Name);
                }
                Assert.That(Er55(), Does.Contain("`" + PushoverCredentials.Variable(Credential) + "`"));
            }
            Assert.That(Enum.GetNames<PushoverCredentialSource>(), Is.EqualTo(new[] { "File", "Environment", "PushoverYaml" }), "the order of precedence");
            Assert.That(new[] { "(1) the file `appTokenFile` or `userKeyFile` names", "(2) `CAMPERTRON_PUSHOVER_TOKEN` or `CAMPERTRON_PUSHOVER_USER`, when it is set, even to nothing; (3) `appToken` or `userKey`.", "The first configured source is the only one used:" }
                .Where(S => !Rules.Contains(S, StringComparison.Ordinal)), Is.Empty, "§53 gives the sources in that order");
            Assert.That(PushoverCredentials.Length, Is.EqualTo(30));
            foreach (string Name in Enum.GetNames<PushoverFailure>())
            {
                Assert.That(Rules, Does.Contain("`" + Name + "`"), Name);
            }
            string[] Codes = { "PushoverDisabled", "PushoverCredentialMissing", "PushoverCredentialInvalid", "PushoverCredentialFilePathEmpty", "PushoverCredentialFilePathNotAbsolute", "PushoverCredentialFileSet", "PushoverCredentialNotUsed", "NoProviderEnabled" };
            Assert.That(Enum.GetNames<ConfigCode>().Where(N => N.StartsWith("Pushover", StringComparison.Ordinal) || N == "NoProviderEnabled"), Is.EquivalentTo(Codes));
            Assert.That(Codes.Where(N => !Regex.IsMatch(Context("business-rules-settings.md"), @"(?m)^\| [^|\n]*`" + N + "`")), Is.Empty, "§15's table has each code");
            foreach (string Sentence in new[] { ConfigFiles.NameTakenMessage(ConfigFiles.PushoverFileName), ConfigValidation.NoProviderMessage, ConfigValidation.NoProviderFix })
            {
                Assert.That(Rules, Does.Contain(Sentence));
            }
        }

        // one fixed address, one form, no second way to send, no token of Campertron's own
        [Test]
        public void ThePublisher_HasOneAddress_OneAttempt_AndNoCredentialOfItsOwn()
        {
            string Code = Regex.Replace(Read("CampertronLibrary", "function", "Base", "PushoverPublisher.cs").Replace("\r\n", "\n"), @"(?m)^\s*//[^\n]*\n", string.Empty);
            Assert.That(Regex.Matches(Code, "https?://"), Has.Count.EqualTo(1));
            Assert.That(Regex.Matches(Code, @"NotificationHttp\.Send\("), Has.Count.EqualTo(1));
            Assert.That(Code, Does.Not.Match(@"HttpClient\b|Thread\.Sleep|Task\.Delay|GetEnvironmentVariable|\?token=|""(priority|retry|expire|sound|device|callback)"""));
            string Library = string.Join("\n", Directory.EnumerateFiles(DocumentationTests.Repo("CampertronLibrary"), "*.cs", SearchOption.AllDirectories).Where(F => !Regex.IsMatch(F, @"[\\/](bin|obj)[\\/]"))
                .Where(F => Path.GetFileName(F).Contains("ushover", StringComparison.Ordinal)).Select(File.ReadAllText));
            Assert.That(Regex.Matches(Library, "\"[A-Za-z0-9]{30}\""), Is.Empty, "no shared application token");
        }

        // PR 4's interfaces (§HZ) reach the library through the shared form only: until it no file but the library's own test named
        // either. Until §IA this also held that the settings transfer had nothing of Pushover: V071PortabilityTests has what it has
        [Test]
        public void TheInterfacesUseTheSharedForm_AndThePlanKeepsWhatPR3Left()
        {
            string[] Callers = new[] { "CampertronLibrary", "CampertronConsole", "CampertronGUI", "CampertronWeb" }.SelectMany(P => Directory.EnumerateFiles(DocumentationTests.Repo(P), "*.cs", SearchOption.AllDirectories))
                .Where(F => !Regex.IsMatch(F, @"[\\/](bin|obj)[\\/]")).Where(F => Regex.IsMatch(File.ReadAllText(F), @"SendPushover\(|ConfigEditSession<PushoverConfig>")).Select(F => Path.GetFileName(F)!).Order(StringComparer.Ordinal).ToArray();
            Assert.That(Callers, Is.EqualTo(new[] { "PushoverSettingsViewModel.cs", "SettingsViewModel.cs", "TestNotification.cs", "TestNotificationForm.cs" }));
            Assert.That(TransferFormat.Version, Is.EqualTo(1));
            Assert.That(TransferFormat.Kinds.Where(K => TransferFormat.VersionOf(K.Kind) == TransferFormat.Version).Select(K => K.Text), Has.None.Contains("ushover"), "format 1 has nothing of Pushover");
            Assert.That(Part(Plan(), "Where it stands"), Does.Contain("- **PR 3** (§HY, PR #275, D203):").And.Not.Contain("Nothing of Pushover is implemented"));
            string Left = Part(Plan(), "What PR 3 leaves for PR 4 and PR 5");
            foreach (string Named in new[] { "**PR 4, the interfaces** (done, §HZ;", "**PR 5, Export, Import and Beam** (done, §IA;", "`TestNotification.SendPushover`", "`PushoverCredentials.VariableIsSet`", "`TransferFormat.NotInFormatOne`", "Nothing of it is authorized by PR 3." })
            {
                Assert.That(Left, Does.Contain(Named), Named);
            }
            Assert.That(Section53(), Does.Contain("since PR 4 the interfaces' part is §54. Since PR 5 a settings package carries it in format 2: §55."));
            Assert.That(Paragraph("**What stays uncertain** [I]"), Does.Contain("Pushover was met by stand-ins only"));
        }

        // (as the current state said it from §HY until §HZ, which moved each line it rewrote; V071InterfacesTests reads it since)
        [Test]
        public void TheCurrentState_AuthorizedPR3Alone_AndGrantedNoGatedStep()
        {
            string Now = PublicationTests.MovedHZ("The top: Last verified") + "\n" + PublicationTests.MovedHZ("Repository: `master`") + "\n" + PublicationTests.MovedHZ("Repository: the validation baseline");
            string Position = PublicationTests.MovedHZ("Roadmap position: authorized now, not authorized and what is next");
            Assert.That(Now, Does.Contain(" UTC (after `v0.7.1`'s PR 3, Pushover in the library and `outputTo: Notifications`, §HY;").And.Contain("unreleased too and by hand-written files only: no interface offers them before PR 4."));
            Assert.That(PublicationTests.ChangesSinceV070UntilIJ(), Does.Contain("- **`v0.7.1`'s PR 3: Pushover in the shared library (").And.Contain("(D203; no interface offers them yet, no settings package carries them; email, ntfy and the older outputs are unchanged):** PR #275; §HY.\n"));
            Assert.That(Position.Split('\n').Single(L => L.StartsWith("- Authorized now", StringComparison.Ordinal)), Is.EqualTo(
                "- Authorized now (the maintainer's approval, by the instruction of 2026-12-16 UTC, after Microsoft 365 Copilot's review and acceptance of PR #274): `v0.7.1`'s PR 3, Pushover's shared-library configuration, validation, delivery and test-send infrastructure with `outputTo: Notifications` and email's own switch, its tests and its records (D203, §HY), its pull request and its merge; then stop for Microsoft 365 Copilot's review."));
            string NotAuthorized = Position.Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal));
            foreach (string Closed in new[] { "`v0.7.1`'s PR 4 and every later one", "an editor, page or menu for Pushover", "a change of the settings transfer or of its format", "another provider", "any other product code", "a rerun", "another dispatch", "publication recovery", "a replaced asset",
                "a moved or recreated tag", "a candidate, another version", "a workflow change", "a site change", "a hosted setting or ruleset", "installer work" })
            {
                Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
            }
            Assert.That(Position, Does.Contain("- Next: Microsoft 365 Copilot's review of PR 3's report; then, with the maintainer's own approval, PR 4, the interfaces"));
            Assert.That(PublicationTests.MovedHZ("Open risks: Pushover"), Does.StartWith("- **Pushover (§HY), unreleased:** only its stand-ins were asked, on Linux x64;"));
            Assert.That(Regex.Matches(Position, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap grants no gated step");
            Assert.That(V070PublicationTests.Claims(Current()).Concat(V070PublicationTests.Claims(Stated())), Is.Empty);
            Assert.That(V071PlanTests.Found(Current()).Concat(V071PlanTests.Found(Stated())).Concat(V071PlanTests.Found(Section53())).Concat(V071PlanTests.Found(Er55())), Is.Empty);
            Match Baseline = Regex.Match(Now, @"- The \.NET validation baseline since §HY: ([\d,]+) tests \(([\d,]+) unit, ([\d,]+) GUI, ([\d,]+) web;");
            Assert.That(Baseline.Success, Is.True);
            Assert.That(Context("test-coverage.md"), Does.Contain("counted the same way: " + Baseline.Groups[2].Value + ", " + Baseline.Groups[3].Value + " and " + Baseline.Groups[4].Value + " cases in 259, 52 and 69 classes;"), "test-coverage's account of §HY");
        }

        // CI #632: NUnit's adapter drops a run's filter above its limit (2,000 tests without a setting) and runs the whole assembly, so
        // the Windows job ran the tests of the default folders too. The project names a setting far above the assembly's number of tests
        [Test]
        public void AFilteredRunOfTheUnitTests_StaysFiltered_HoweverManyTestsItSelects()
        {
            System.Xml.Linq.XDocument Project = System.Xml.Linq.XDocument.Parse(Read("CampertronUnitTests", "CampertronUnitTests.csproj").TrimStart('\uFEFF'));
            Assert.That(Project.Descendants("RunSettingsFilePath").Select(P => P.Value), Is.EqualTo(new[] { "$(MSBuildProjectDirectory)/CampertronUnitTests.runsettings" }));
            System.Xml.Linq.XElement Settings = System.Xml.Linq.XDocument.Parse(Read("CampertronUnitTests", "CampertronUnitTests.runsettings")).Root!;
            Assert.That(Settings.Descendants().Select(S => S.Name.LocalName), Is.EqualTo(new[] { "NUnit", "AssemblySelectLimit" }), "nothing else of a run is changed");
            int Cases = typeof(V071PushoverLibraryTests).Assembly.GetTypes().SelectMany(T => T.GetMethods())
                .Sum(M => M.GetCustomAttributes(false).Count(A => A is TestAttribute or TestCaseAttribute or TestCaseSourceAttribute));
            Assert.That(Cases, Is.GreaterThan(5000));
            Assert.That(int.Parse(Settings.Descendants("AssemblySelectLimit").Single().Value, System.Globalization.CultureInfo.InvariantCulture), Is.GreaterThan(Cases * 20));
        }

        [Test]
        public void TheLabelsAndTheRoutes_NameRecordHY_D203AndER55_AndTheMovedTextIsKept()
        {
            Assert.That(Context("README.md"), Does.Contain("decisions D215, technical debt TD-102, open questions #69, validation records §IT, §IU and so on").And.Contain("`engineering-rules.md` (ER-01 to ER-57)").And.Contain("takes the next global number, §60,"));
            Assert.That(Context("history/README.md"), Does.Contain("§BA to §IS in `validation/`").And.Contain("A new record takes the next free label: §IT, §IU and so on; D215; R9; TD-102; #69; ER-58; business rule §60."));
            Assert.That(Context("business-rules.md"), Does.Contain("\n| [§53](business-rules-settings.md#53-"));
            Assert.That(Context("task-routing.md").Split('\n').Single(L => L.StartsWith("| ntfy notifications (the monitoring's providers, Pushover too)", StringComparison.Ordinal)), Does.Contain("ER-55").And.Contain("§53 (Pushover, `outputTo: Notifications`)").And.Contain("§HY (Pushover, its API, `PC01` to `PC42`)"));
            string Claude = Read("CLAUDE.md"), Line = Claude.Split('\n').Single(L => L.StartsWith("- ER-55 ", StringComparison.Ordinal));
            Assert.That(Line.Length, Is.LessThanOrEqualTo(1_000));
            Assert.That(Claude, Does.Contain("`Ntfy.yaml`, `Pushover.yaml`, `OpenClaw.yaml`, `Webhook.yaml`, password and token files,"), "the data that is never opened");
            Assert.That(Claude.Length + Context("README.md").Length + Current().Length, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Match Sizes = Regex.Match(Written(), @"has ([\d,]+) characters, 89,751 before: ([\d,]+) below the tests' cap of 126,000 and ([\d,]+) below the policy's limit of 140,000\.");
            Assert.That(Sizes.Success, Is.True);
            int[] Numbers = Sizes.Groups.Cast<Group>().Skip(1).Select(G => int.Parse(G.Value.Replace(",", ""))).ToArray();
            Assert.That(new[] { Numbers[0] + Numbers[1], Numbers[0] + Numbers[2] }, Is.EqualTo(new[] { 126_000, 140_000 }), "the record's numbers agree");
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record()), Is.EqualTo(10), "§HY holds eight blocks of the current state and two of the router");
            Assert.That(PublicationTests.MovedHY("The router's maintenance: the next labels"), Does.Contain("validation records §HY, §HZ and so on (in `history/validation/hq_v0.7.0.md`,"));
        }
    }
}
