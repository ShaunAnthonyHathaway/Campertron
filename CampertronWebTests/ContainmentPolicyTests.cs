using System.Text.RegularExpressions;
using YamlDotNet.RepresentationModel;

namespace CampertronWebTests
{
    // TD-75 and TD-76 (D153): the workflows as the containment needs them, read from the repository's own files. ci.yml's
    // required job runs the build and the three suites only inside .github/test-network/run-contained.sh, after its self-check,
    // in the one step whose AppArmor window ci-userns-window.sh opens and closes (sudo for that sysctl only), with a backstop
    // after it; the restore and the deliberate vulnerability scan stay outside, the scan enabled, never given the SDK's
    // opt-out; Avalonia's build telemetry is off in every job that builds Avalonia and only there; nothing is uploaded; the
    // triggers, permissions, actions and the required job's name are unchanged; no product file names an opt-out.
    public class ContainmentPolicyTests
    {
        private static string Root()
        {
            string Root_ = AppContext.BaseDirectory;
            while (!File.Exists(Path.Join(Root_, "Campertron.sln")))
            {
                Root_ = Path.GetDirectoryName(Root_) ?? throw new InvalidOperationException("The repository was not found.");
            }
            return Root_;
        }

        private static string Text(params string[] Parts) => File.ReadAllText(Path.Join(new[] { Root() }.Concat(Parts).ToArray()));

        private static YamlMappingNode Workflow(string Name)
        {
            var Stream = new YamlStream();
            Stream.Load(new StringReader(Text(".github", "workflows", Name)));
            return (YamlMappingNode)Stream.Documents[0].RootNode;
        }

        private static YamlNode? Get(YamlNode Node, string Key) =>
            Node is YamlMappingNode Map && Map.Children.TryGetValue(new YamlScalarNode(Key), out YamlNode? Value) ? Value : null;

        private static string Scalar(YamlNode Node, string Key) => (Get(Node, Key) as YamlScalarNode)?.Value ?? string.Empty;

        private static List<string> Keys(YamlNode? Node) => Node is YamlMappingNode Map ? Map.Children.Keys.Select(K => ((YamlScalarNode)K).Value!).ToList() : new List<string>();

        private static YamlMappingNode Job(YamlMappingNode Workflow_, string Name) => (YamlMappingNode)Get(Get(Workflow_, "jobs")!, Name)!;

        private static List<YamlMappingNode> Steps(YamlMappingNode Job_) => ((YamlSequenceNode)Get(Job_, "steps")!).Children.Cast<YamlMappingNode>().ToList();

        private static int Index(List<YamlMappingNode> Steps_, string Name)
        {
            int At = Steps_.FindIndex(S => Scalar(S, "name") == Name);
            Assert.That(At, Is.GreaterThanOrEqualTo(0), "the step \"" + Name + "\"");
            return At;
        }

        // the one upload of ci.yml (D155): the checked hang evidence, after a failure only, with the action release.yml pins
        internal const string UploadAction = "actions/upload-artifact@cf430e030ddbb5b0abf93d22962f4752f3646cd9";

        [Test]
        public void TheRequiredJob_KeepsItsNameTriggersPermissionsAndActions_AndAddsNoSecretOrUploadButTheHangEvidences()
        {
            YamlMappingNode Ci = Workflow("ci.yml");
            Assert.That(Keys(Get(Ci, "on")), Is.EqualTo(new[] { "pull_request", "push" }), "no trigger added");
            Assert.That(Keys(Get(Ci, "permissions")), Is.EqualTo(new[] { "contents" }));
            Assert.That(Scalar(Get(Ci, "permissions")!, "contents"), Is.EqualTo("read"));
            Assert.That(Keys(Get(Ci, "jobs")), Is.EqualTo(new[] { "build-test", "windows-settings-files" }));
            Assert.That(Scalar(Job(Ci, "build-test"), "name"), Is.EqualTo("Restore, build, test, vulnerability scan"), "the required check's name");
            Assert.That(Scalar(Job(Ci, "windows-settings-files"), "name"), Is.EqualTo("Windows settings files (CM1 to CM3, CM5, CM6)"));
            foreach (string JobName in Keys(Get(Ci, "jobs")))
            {
                Assert.That(Get(Job(Ci, JobName), "permissions"), Is.Null, JobName + " grants itself nothing");
                foreach (YamlMappingNode Step in Steps(Job(Ci, JobName)))
                {
                    string Uses = Scalar(Step, "uses");
                    if (Scalar(Step, "name") == "Upload the hang evidence" && JobName == "build-test")
                    {
                        Assert.That(Uses, Is.EqualTo(UploadAction), "the hang evidence's upload, the action release.yml pins");
                        continue;
                    }
                    Assert.That(Uses, Is.Empty.Or.EqualTo("actions/checkout@3d3c42e5aac5ba805825da76410c181273ba90b1").Or.EqualTo("actions/setup-dotnet@a98b56852c35b8e3190ac28c8c2271da59106c68"),
                        "no action added");
                }
            }
            string Raw = Text(".github", "workflows", "ci.yml");
            Assert.That(Raw, Does.Not.Contain("secrets.").And.Not.Contain("workflow_dispatch").And.Not.Contain("continue-on-error"));
            Assert.That(System.Text.RegularExpressions.Regex.Matches(Raw, "upload-artifact").Count, Is.EqualTo(1), "one upload: the checked hang evidence");
            Assert.That(Text(".github", "workflows", "release.yml"), Does.Contain("uses: " + UploadAction + " # v7.0.2"), "the same pinned action as release.yml's");
        }

        // CI run 461's investigation (D155): the web suite's watchdogs write their evidence where the window step says; after a failure
        // or a cancel only, it is checked first (words and numbers, bounded, never a dump) and uploaded only when the check kept it;
        // nothing of it can make the failed job pass, and nothing else of the run is uploaded
        [Test]
        public void TheHangEvidence_IsKeptOnlyAfterAFailure_CheckedFirst_AndNeverChangesTheJobsResult()
        {
            List<YamlMappingNode> All = Steps(Job(Workflow("ci.yml"), "build-test"));
            int Window = Index(All, "Build and test (Release), contained"), Record = Index(All, "Show the containment's record");
            int Keep = Index(All, "Keep the hang evidence"), Upload = Index(All, "Upload the hang evidence"), Scan = Index(All, "Vulnerability scan");
            Assert.That(new[] { Window, Record, Keep, Upload, Scan }, Is.Ordered);
            Assert.That(Upload, Is.EqualTo(Keep + 1));
            Assert.That(Scalar(Get(All[Window], "env")!, "CAMPERTRON_HANG_EVIDENCE"), Is.EqualTo("${{ runner.temp }}/hang-evidence"), "where the watchdogs write");
            Assert.That(Scalar(All[Keep], "id"), Is.EqualTo("hang-evidence"));
            Assert.That(Scalar(All[Keep], "if"), Is.EqualTo("failure() || cancelled()"), "after a failure or a cancel only");
            Assert.That(Scalar(All[Keep], "timeout-minutes"), Is.EqualTo("5"));
            Assert.That(Scalar(All[Keep], "run"), Is.EqualTo("python3 -I .github/test-network/hang-evidence.py --from \"$RUNNER_TEMP/hang-evidence\" --sequence-root . --out \"$RUNNER_TEMP/hang-evidence-upload\""));
            Assert.That(Scalar(All[Upload], "if"), Is.EqualTo("(failure() || cancelled()) && steps.hang-evidence.outcome == 'success'"), "only what the check kept");
            Assert.That(Scalar(All[Upload], "timeout-minutes"), Is.EqualTo("5"));
            Assert.That(Scalar(All[Upload], "uses"), Is.EqualTo(UploadAction));
            YamlNode With = Get(All[Upload], "with")!;
            Assert.That(Keys(With), Is.EquivalentTo(new[] { "name", "path", "if-no-files-found", "retention-days" }));
            Assert.That(Scalar(With, "path"), Is.EqualTo("${{ runner.temp }}/hang-evidence-upload"), "the checked folder only, never TestResults or a dump");
            Assert.That(Scalar(With, "name"), Is.EqualTo("hang-evidence-${{ github.run_id }}-${{ github.run_attempt }}"));
            Assert.That(Scalar(With, "if-no-files-found"), Is.EqualTo("ignore"));
            Assert.That(int.Parse(Scalar(With, "retention-days"), System.Globalization.CultureInfo.InvariantCulture), Is.InRange(1, 14));
            foreach (YamlMappingNode Step in All)
            {
                Assert.That(Get(Step, "continue-on-error"), Is.Null, Scalar(Step, "name") + ": nothing makes a failed step pass");
            }
            Assert.That(Text(".github", "workflows", "ci.yml"), Does.Not.Contain(".dmp").And.Not.Contain("TestResults/"), "no dump or results folder named for upload");
        }

        [Test]
        public void TheBuildAndTheSuites_RunOnlyContained_AfterTheSelfCheck_InTheOneAppArmorWindow()
        {
            YamlMappingNode BuildTest = Job(Workflow("ci.yml"), "build-test");
            List<YamlMappingNode> All = Steps(BuildTest);
            int Restore = Index(All, "Restore"), Packages = Index(All, "Check package policy"), Window = Index(All, "Build and test (Release), contained");
            int Backstop = Index(All, "Check that the AppArmor restriction was restored"), Record = Index(All, "Show the containment's record");
            int Scan = Index(All, "Vulnerability scan"), Prerequisites = Index(All, "Show the containment's prerequisites");
            Assert.That(new[] { Prerequisites, Restore, Packages, Window, Backstop, Record, Scan }, Is.Ordered, "the restore before, the window, its backstop and record, the scan after");
            Assert.That(Backstop, Is.EqualTo(Window + 1));

            YamlMappingNode Step = All[Window];
            Assert.That(Get(Step, "if"), Is.Null, "the window step is never skipped");
            Assert.That(Scalar(Get(Step, "env")!, "CAMPERTRON_REQUIRE_CONTAINMENT"), Is.EqualTo("1"), "a suite outside the containment fails, not skips");
            Assert.That(Scalar(Get(Step, "env")!, "XDG_DATA_HOME"), Is.EqualTo("${{ runner.temp }}/campertron-data"));
            string[] Lines = Scalar(Step, "run").Split('\n').Select(L => L.Trim()).Where(L => L.Length > 0).ToArray();
            Assert.That(Lines[0], Is.EqualTo("mkdir -p \"$XDG_DATA_HOME\""));
            // exec: the wrapper is the step's own process, which GitHub signals at a cancel or a timeout
            Assert.That(Lines[1], Is.EqualTo("exec bash .github/test-network/ci-userns-window.sh --record \"$RUNNER_TEMP/userns-window.txt\" -- bash -c '"));
            Assert.That(Lines[2..], Is.EqualTo(new[]
            {
                "set -euo pipefail",
                "bash .github/test-network/run-contained.sh --evidence \"$RUNNER_TEMP/containment-self-test\" --self-test",
                "bash .github/test-network/run-contained.sh --evidence \"$RUNNER_TEMP/contained-build\" -- dotnet build Campertron.sln --configuration Release --no-restore",
                "bash .github/test-network/run-contained.sh --evidence \"$RUNNER_TEMP/contained-test\" -- dotnet test Campertron.sln --configuration Release --no-build --blame-hang-timeout 10m'"
            }), "the self-check first, then the build and the tests, each contained, offline, nothing else in the window");

            YamlMappingNode Check = All[Backstop];
            Assert.That(Scalar(Check, "if"), Is.EqualTo("always()"));
            Assert.That(Scalar(Check, "run"), Is.EqualTo("bash .github/test-network/ci-userns-window.sh --check-restored \"$RUNNER_TEMP/userns-window.txt\""));
            Assert.That(Scalar(All[Record], "if"), Is.EqualTo("always()"));
            Assert.That(Scalar(All[Record], "run"), Does.Contain("rm -rf \"$RUNNER_TEMP/containment-self-test\" \"$RUNNER_TEMP/contained-build\" \"$RUNNER_TEMP/contained-test\" \"$RUNNER_TEMP/userns-window.txt\""),
                "the records removed");
            Assert.That(Scalar(All[Record], "run"), Does.Contain("Avalonia.BuildServices.Collector").And.Contain("CampertronChrome-*"), "nothing left: no collector, no browser folder");
            Assert.That(Scalar(All[Restore], "run"), Is.EqualTo("dotnet restore Campertron.sln -p:Configuration=Release"), "the restore outside, before");

            // nothing else of the job builds, tests, contains, or holds a privilege
            for (int At = 0; At < All.Count; At++)
            {
                string Run = Scalar(All[At], "run");
                if (At != Window)
                {
                    Assert.That(Run, Does.Not.Contain("run-contained.sh").And.Not.Contain("dotnet build").And.Not.Contain("dotnet test"), Scalar(All[At], "name"));
                }
                if (At != Window && At != Backstop)
                {
                    Assert.That(Run, Does.Not.Contain("ci-userns-window.sh"), Scalar(All[At], "name"));
                }
                Assert.That(Regex.IsMatch(Run, @"\b(sudo|nsenter|setcap|apparmor_parser|aa-[a-z]+|systemctl)\b") || Run.Contains("sysctl -w", StringComparison.Ordinal), Is.False,
                    Scalar(All[At], "name") + ": no privilege in the workflow itself (ci-userns-window.sh holds the one sysctl write)");
            }
            Assert.That(Text(".github", "workflows", "release.yml"), Does.Not.Contain("sudo sysctl").And.Not.Contain("ci-userns-window.sh"), "the window is CI's only");
        }

        [Test]
        public void TheWindowsSudo_IsTheSysctlsWriteOnly_AndTheCommandRunsAsTheRunner()
        {
            string Wrapper = Text(".github", "test-network", "ci-userns-window.sh");
            string[] Code = Wrapper.Split('\n').Where(L => !L.TrimStart().StartsWith('#')).ToArray();
            Assert.That(Code.Where(L => Regex.IsMatch(L, @"(^|[;{|&(]\s*)sudo\b")).Select(L => L.Trim()),
                Is.EqualTo(new[] { "write() { sudo -n sysctl -q -w \"$Key=$1\"; }" }), "one privileged command: the sysctl's write");
            Assert.That(Wrapper, Does.Contain("Key=kernel.apparmor_restrict_unprivileged_userns"));
            Assert.That(Code.Count(L => Regex.IsMatch(L, @"\bwrite \S")), Is.EqualTo(3), "to 0, back to the starting value, and the backstop's");
            Assert.That(Wrapper, Does.Contain("( trap - INT QUIT; exec setsid \"$@\" ) &"), "the command as this user, in a group of its own, SIGINT not ignored");
            Assert.That(Wrapper, Does.Contain("trap on_exit EXIT").And.Contain("trap 'on_signal INT 2' INT").And.Contain("trap 'on_signal TERM 15' TERM").And.Contain("trap 'on_signal HUP 1' HUP"));
            Assert.That(Wrapper, Does.Contain("set -euo pipefail"));
        }

        [Test]
        public void TheVulnerabilityScan_StaysOutsideTheContainment_EnabledAndUntouchedByTheSdksOptOut()
        {
            foreach ((string File_, string JobName) in new[] { ("ci.yml", "build-test"), ("release.yml", "verify") })
            {
                YamlMappingNode Workflow_ = Workflow(File_);
                YamlMappingNode Job_ = Job(Workflow_, JobName);
                YamlMappingNode Scan = Steps(Job_).Single(S => Scalar(S, "name") == "Vulnerability scan");
                Assert.That(Get(Scan, "if"), Is.Null, File_ + ": the scan always runs");
                Assert.That(Get(Scan, "env"), Is.Null, File_ + ": the scan's environment is the job's");
                string Run = Scalar(Scan, "run");
                Assert.That(Run, Does.Contain("dotnet list \"$project\" package --vulnerable --include-transitive --format json"), File_);
                Assert.That(Run, Does.Contain("exit 1"), File_ + ": a vulnerable package fails it");
                Assert.That(Run, Does.Not.Contain("run-contained.sh").And.Not.Contain("DOTNET_SDK_VULNERABILITY_CHECK_DISABLE").And.Not.Contain("NuGetAudit"), File_ + ": outside, as tooling");
                Assert.That(Keys(Get(Workflow_, "env")).Concat(Keys(Get(Job_, "env"))), Has.None.EqualTo("DOTNET_SDK_VULNERABILITY_CHECK_DISABLE"), File_ + ": the scan's job is not given the SDK's opt-out");
                Assert.That(Text(".github", "workflows", File_), Does.Not.Contain("DOTNET_SDK_VULNERABILITY_CHECK_DISABLE"), File_);
            }
            // the SDK's opt-out is the containment's, literally "true" (the SDK ignores "1")
            string Contained = Text(".github", "test-network", "run-contained.sh");
            Assert.That(Contained, Does.Contain("DOTNET_SDK_VULNERABILITY_CHECK_DISABLE=true \\\n    DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE=true DOTNET_NOLOGO=1"));
            Assert.That(Contained, Does.Not.Contain("DOTNET_SDK_VULNERABILITY_CHECK_DISABLE=1"));
            Assert.That(Contained, Does.Contain("\"SDK vulnerability check: DOTNET_SDK_VULNERABILITY_CHECK_DISABLE=true\""), "the self-check requires it");
            // and the SDK's background check for workload updates, which asks api.nuget.org from a build (CI run 453)
            Assert.That(Contained, Does.Contain("\"SDK workload check: DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE=true\""), "the self-check requires it");
            foreach (string File_ in new[] { "ci.yml", "release.yml" })
            {
                Assert.That(Text(".github", "workflows", File_), Does.Not.Contain("DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE"), File_ + ": the containment's, not a job's");
            }
        }

        [Test]
        public void AvaloniasOptOut_IsInEveryJobThatBuildsAvalonia_AndOnlyThere_AndInNoProductFile()
        {
            YamlMappingNode Ci = Workflow("ci.yml"), Release = Workflow("release.yml");
            Assert.That(Keys(Get(Ci, "env")).Concat(Keys(Get(Release, "env"))), Has.None.EqualTo("AVALONIA_TELEMETRY_OPTOUT"), "a job's, not every job's");
            var Expected = new[] { ("ci.yml", "build-test"), ("release.yml", "verify"), ("release.yml", "binaries") };
            foreach ((string File_, YamlMappingNode Workflow_) in new[] { ("ci.yml", Ci), ("release.yml", Release) })
            {
                foreach (string JobName in Keys(Get(Workflow_, "jobs")))
                {
                    YamlMappingNode Job_ = Job(Workflow_, JobName);
                    string Runs = string.Join("\n", Steps(Job_).Select(S => Scalar(S, "run")));
                    // what loads Avalonia's build tooling: a build, test or publish of the solution or of the GUI
                    bool BuildsAvalonia = Regex.IsMatch(Runs, @"dotnet (build|test|publish) (Campertron\.sln|""\$PROJECT/\$PROJECT\.csproj""|CampertronGUI)");
                    bool Has_ = Scalar(Get(Job_, "env") ?? new YamlMappingNode(), "AVALONIA_TELEMETRY_OPTOUT") == "1";
                    Assert.That(Has_, Is.EqualTo(Expected.Contains((File_, JobName))), File_ + " " + JobName);
                    Assert.That(BuildsAvalonia, Is.EqualTo(Expected.Contains((File_, JobName))), File_ + " " + JobName + ": the jobs that build Avalonia");
                }
            }
            // the other builds load none: the release check's project and the container's console
            Assert.That(Text(".github", "release-policy", "ReleaseCheck", "ReleaseCheck.csproj"), Does.Not.Contain("Avalonia").And.Not.Contain("CampertronGUI"));
            Assert.That(Text("CampertronConsole", "Dockerfile"), Does.Not.Contain("CampertronGUI"));
            foreach (string Project in new[] { "CampertronConsole", "CampertronLibrary", "CampertronWeb" })
            {
                Assert.That(Text(Project, Project + ".csproj"), Does.Not.Contain("Avalonia"), Project);
            }
            // the containment sets it for every contained child; no product file sets or reads either opt-out
            Assert.That(Text(".github", "test-network", "run-contained.sh"), Does.Contain("export DOTNET_CLI_TELEMETRY_OPTOUT=1 AVALONIA_TELEMETRY_OPTOUT=1"));
            foreach (string Project in new[] { "CampertronGUI", "CampertronConsole", "CampertronLibrary", "CampertronWeb" })
            {
                foreach (string File_ in Directory.EnumerateFiles(Path.Join(Root(), Project), "*", SearchOption.AllDirectories)
                    .Where(F => !F.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar, StringComparison.Ordinal)
                        && !F.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
                    .Where(F => Path.GetExtension(F) is ".cs" or ".csproj" or ".json" or ".yaml" or ".yml" or ".axaml" or ".props" or ".targets" or ".config"))
                {
                    string Content = File.ReadAllText(File_);
                    Assert.That(Content, Does.Not.Contain("AVALONIA_TELEMETRY_OPTOUT").And.Not.Contain("DOTNET_SDK_VULNERABILITY_CHECK_DISABLE"), File_ + ": no product setting");
                }
            }
        }
    }
}
