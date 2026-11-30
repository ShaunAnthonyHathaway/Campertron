#!/usr/bin/env python3
"""Tests for windows-test-summary.py, the Windows CI job's test summary (D137). Standard library only; any platform.

  python3 -I .github/release-policy/test-windows-test-summary.py      (test-release-policy.sh runs it)

Each test writes a small source tree of its own (C# files by the repository's conventions) and a TRX file as `dotnet test`
writes it, in a temporary folder, then runs the summary on them: the transfer test classes it finds, recursively, and the
helpers, Unix-only and other classes it does not require; a class missing from the run, one that ran no test, one skipped as
a whole and one that failed each fail it, a partial skip does not; the Windows ACL tests, the self-test and the job's earlier
checks; the counts by class and their sum. The last test reads the repository itself.
"""

import contextlib
import importlib.util
import io
import os
import shutil
import subprocess
import sys
import tempfile
import unittest

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
SCRIPT = os.path.join(HERE, "windows-test-summary.py")


def load():
    spec = importlib.util.spec_from_file_location("windows_test_summary", SCRIPT)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


summary = load()

FIXTURE = """using NUnit.Framework;

namespace {namespace}
{{
{attributes}    public {modifiers}class {name}{base}
    {{
        private sealed class Helper {{ }}

        [Test]
        public void One() {{ }}

        [TestCase("a")]
        public void Two(string A) {{ }}
    }}
}}
"""

# the job's earlier checks: their classes and tests (REQUIRED_PASSES), here in the Base and monitoring folders
EARLIER = (("CampertronUnitTests.function.Base.ConfigFileReplaceWindowsTests", "AnythingOnWindows"),
           ("CampertronUnitTests.function.Base.ConfigEditEmailTests", "TheAccessRulesOnWindows_AreNeverBroadened"),
           ("CampertronUnitTests.function.Base.SecretFileCheckTests", "OnWindows_TheAccessRulesDecide_AndNoPermissionWarning"),
           ("CampertronUnitTests.function.RecDotOrg.monitoring.MonitoringLockTests",
            "OnWindows_AnotherProcess_IsRefusedWhileTheLockIsHeld_AndHoldsItUntilItEnds_EvenWhenItIsKilled"))

DIRECT = ["TransferApplyBoundaryTests", "TransferApplyTests", "TransferBackupAndPermissionTests", "TransferBoundaryTests", "TransferCandidateTests",
          "TransferEncryptedPackageTests", "TransferExportTests", "TransferFailureInjectionTests", "TransferNamesAndKindsTests", "TransferOutputToGateTests",
          "TransferPlainPackageTests", "TransferPreviewAndLockTests", "TransferReaderSafetyTests", "TransferSecretImportTests", "TransferSelfTestCommandTests",
          "TransferWindowsAclTests"]
FLOW = "CampertronUnitTests.function.Transfer.Flow.TransferFlowTests"
CONSOLE = "CampertronUnitTests.function.Interactive.InteractiveTransferTests"
REQUIRED = sorted(["CampertronUnitTests.function.Transfer." + c for c in DIRECT] + [FLOW, CONSOLE])
# Beam's classes (TD-73): the core's and the self-test's in the Beam folder, the network layer's one deeper, and the one
# documented Linux-only exclusion
BEAM_DIRECT = ["BeamBoundaryTests", "BeamCodeTests", "BeamKeyScheduleTests", "BeamSelfTestTests", "BeamSessionTests", "BeamTranscriptTests", "BeamTransportTests"]
BEAM_NETWORK = ["BeamActivityTests", "BeamAddressTests", "BeamListenerPolicyTests", "BeamListenerTests", "BeamLoopbackTests", "BeamNetworkBoundaryTests",
                "BeamSendTests", "BeamTcpConnectionTests"]
BEAM_LAN = "CampertronUnitTests.function.Beam.Network.BeamLanNamespaceTests"
BEAM_REQUIRED = sorted(["CampertronUnitTests.function.Beam." + c for c in BEAM_DIRECT] + ["CampertronUnitTests.function.Beam.Network." + c for c in BEAM_NETWORK])


class Tree:
    """A repository's root with a CampertronUnitTests tree like the real one, and a TRX file of a run."""

    def __init__(self, folder):
        self.root = folder
        self.results = []

    def write(self, relative, text):
        path = os.path.join(self.root, *relative.split("/"))
        os.makedirs(os.path.dirname(path), exist_ok=True)
        with open(path, "w", encoding="utf-8") as f:
            f.write(text)

    def fixture(self, relative, namespace, name, modifiers="", attributes="", base=""):
        self.write(relative, FIXTURE.format(namespace=namespace, name=name, modifiers=modifiers, base=base,
                                            attributes="".join("    " + a + "\n" for a in attributes)))

    def usual(self):
        """The real layout: the direct transfer classes, the Flow sub-folder, the console's adapter, the helpers, the rest."""
        for cls in DIRECT:
            self.fixture("CampertronUnitTests/function/Transfer/%s.cs" % cls, "CampertronUnitTests.function.Transfer", cls, base=" : TransferTestBase")
        self.fixture("CampertronUnitTests/function/Transfer/Flow/TransferFlowTests.cs", "CampertronUnitTests.function.Transfer.Flow", "TransferFlowTests")
        self.fixture("CampertronUnitTests/function/Interactive/InteractiveTransferTests.cs", "CampertronUnitTests.function.Interactive", "InteractiveTransferTests")
        self.write("CampertronUnitTests/function/Transfer/TransferTestSupport.cs",
                   "namespace CampertronUnitTests.function.Transfer\n{\n    public abstract class TransferTestBase\n    {\n    }\n\n"
                   "    internal static class TransferIl\n    {\n    }\n}\n")
        self.write("CampertronUnitTests/function/Transfer/TransferApplyTestSupport.cs",
                   "namespace CampertronUnitTests.function.Transfer\n{\n    public abstract class TransferApplyTestBase : TransferTestBase\n    {\n"
                   "        // [Test] in a comment is no test of its own\n    }\n}\n")
        self.fixture("CampertronUnitTests/function/Interactive/InteractiveSearchesTests.cs", "CampertronUnitTests.function.Interactive", "InteractiveSearchesTests")
        for cls, _ in EARLIER:
            namespace, name = cls.rsplit(".", 1)
            self.fixture("CampertronUnitTests/" + "/".join(namespace.split(".")[1:]) + "/" + name + ".cs", namespace, name)
        for cls in BEAM_DIRECT:
            self.fixture("CampertronUnitTests/function/Beam/%s.cs" % cls, "CampertronUnitTests.function.Beam", cls)
        for cls in BEAM_NETWORK:
            self.fixture("CampertronUnitTests/function/Beam/Network/%s.cs" % cls, "CampertronUnitTests.function.Beam.Network", cls)
        self.fixture("CampertronUnitTests/function/Beam/Network/BeamLanNamespaceTests.cs", "CampertronUnitTests.function.Beam.Network", "BeamLanNamespaceTests",
                     attributes=['[Platform(Include = "Linux")]'])
        self.write("CampertronUnitTests/function/Beam/Network/BeamNetTestSupport.cs",
                   "namespace CampertronUnitTests.function.Beam.Network\n{\n    [SetUpFixture]\n    public class BeamNetworkTestsGuard\n    {\n    }\n}\n")
        # what the scan never reads: the build's output
        self.fixture("CampertronUnitTests/bin/Release/net11.0/function/Transfer/TransferCopyTests.cs", "CampertronUnitTests.function.Transfer", "TransferCopyTests")
        self.fixture("CampertronUnitTests/obj/TransferGeneratedTests.cs", "CampertronUnitTests.function.Transfer", "TransferGeneratedTests")
        return self

    def passing(self, outcome="Passed"):
        """Every required class with two passed tests, the ACL class's six, the self-test, the earlier checks, another class."""
        for cls in REQUIRED:
            if cls.endswith(".TransferWindowsAclTests"):
                self.results += [(cls, test, outcome, "") for test in summary.ACL_TESTS]
            else:
                self.results += [(cls, "One", outcome, ""), (cls, 'Two("a")', outcome, "")]
        self.results.append(("CampertronUnitTests.function.Transfer.TransferBoundaryTests", summary.SELF_TEST[1], outcome, ""))
        self.results += [(cls, test, outcome, "") for cls, test in EARLIER]
        for cls in BEAM_REQUIRED:
            self.results += [(cls, "One", outcome, ""), (cls, 'Two("a")', outcome, "")]
        self.results.append(("CampertronUnitTests.function.Beam.BeamSelfTestTests", summary.BEAM_SELF_TEST[1], outcome, ""))
        self.results.append((BEAM_LAN, "One", "NotExecuted", "Only supported on Linux"))
        self.results.append(("CampertronUnitTests.function.Base.YamlDocumentTests", "Parses", outcome, ""))
        return self

    def drop(self, cls):
        self.results = [r for r in self.results if r[0] != cls]
        return self

    def set_outcome(self, cls, outcome, reason="", only=None):
        self.results = [(c, t, outcome if c == cls and (only is None or t == only) else o, reason if c == cls and (only is None or t == only) else m)
                        for c, t, o, m in self.results]
        return self

    def trx(self, counters=None):
        folder = os.path.join(self.root, "results", "In")
        os.makedirs(folder, exist_ok=True)
        definitions, results = [], []
        for i, (cls, test, outcome, reason) in enumerate(self.results):
            uid = "00000000-0000-0000-0000-%012d" % i
            definitions.append('<UnitTest name="%s" id="%s"><TestMethod className="%s" name="%s" /></UnitTest>' % (esc(test), uid, cls, esc(test)))
            message = '<Output><ErrorInfo><Message>%s</Message></ErrorInfo></Output>' % esc(reason) if reason else ""
            results.append('<UnitTestResult testId="%s" testName="%s" outcome="%s">%s</UnitTestResult>' % (uid, esc(test), outcome, message))
        passed = sum(1 for r in self.results if r[2] == "Passed")
        executed = sum(1 for r in self.results if r[2] not in summary.SKIPPED_OUTCOMES)
        c = counters or {"total": len(self.results), "executed": executed, "passed": passed, "failed": executed - passed, "notExecuted": 0}
        xml = ('<?xml version="1.0" encoding="utf-8"?>\n<TestRun xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010">'
               '<Results>%s</Results><TestDefinitions>%s</TestDefinitions><ResultSummary outcome="Completed"><Counters %s /></ResultSummary></TestRun>\n'
               % ("".join(results), "".join(definitions), " ".join('%s="%d"' % kv for kv in c.items())))
        with open(os.path.join(folder, "windows-settings-files.trx"), "w", encoding="utf-8") as f:
            f.write(xml)
        return os.path.join(self.root, "results")


def esc(text):
    return text.replace("&", "&amp;").replace('"', "&quot;").replace("<", "&lt;").replace(">", "&gt;")


class SummaryTests(unittest.TestCase):
    def setUp(self):
        self.folder = tempfile.mkdtemp(prefix="campertron-windows-summary-")
        self.tree = Tree(self.folder)

    def tearDown(self):
        shutil.rmtree(self.folder, ignore_errors=True)

    def run_summary(self, results, summary_file=None):
        out = io.StringIO()
        args = ["--root", self.folder, "--results", results] + (["--summary", summary_file] if summary_file else [])
        with contextlib.redirect_stdout(out):
            rc = summary.main(args)
        return rc, out.getvalue()

    def errors(self, text):
        return [line[len("::error::"):] for line in text.splitlines() if line.startswith("::error::")]

    # ---- the discovery ----

    def test_the_scan_finds_every_transfer_class_recursively_with_its_namespace_and_no_helper(self):
        self.tree.usual()
        found = summary.transfer_classes(self.folder)
        self.assertEqual([t.full_name for t in found], REQUIRED)
        self.assertIn(FLOW, [t.full_name for t in found], "the Flow sub-folder's class, below the transfer folder's top level")
        self.assertIn(CONSOLE, [t.full_name for t in found], "the console's adapter, outside the transfer folder, by its name")
        names = " ".join(t.full_name for t in found)
        for helper in ("TransferTestBase", "TransferApplyTestBase", "TransferIl", "InteractiveSearchesTests", "TransferCopyTests", "TransferGeneratedTests"):
            self.assertNotIn(helper, names)
        self.assertEqual({t.path for t in found if t.full_name == FLOW}, {"CampertronUnitTests/function/Transfer/Flow/TransferFlowTests.cs"})

    def test_a_class_deeper_still_a_file_scoped_namespace_and_a_sealed_class_are_found(self):
        self.tree.write("CampertronUnitTests/function/Transfer/Flow/Deeper/TransferDeepTests.cs",
                        "using NUnit.Framework;\n\nnamespace CampertronUnitTests.function.Transfer.Flow.Deeper;\n\npublic sealed class TransferDeepTests\n{\n    [Test]\n    public void One() { }\n}\n")
        self.tree.fixture("CampertronUnitTests/function/Transfer/Files/PackageFileTests.cs", "CampertronUnitTests.function.Transfer.Files", "PackageFileTests")
        self.assertEqual([t.full_name for t in summary.transfer_classes(self.folder)],
                         ["CampertronUnitTests.function.Transfer.Files.PackageFileTests", "CampertronUnitTests.function.Transfer.Flow.Deeper.TransferDeepTests"],
                         "every test class of the transfer tree, whatever its name")

    def test_helpers_internal_abstract_static_and_untested_classes_are_never_required(self):
        t = "CampertronUnitTests/function/Transfer/"
        self.tree.fixture(t + "A.cs", "CampertronUnitTests.function.Transfer", "TransferAbstractTests", modifiers="abstract ")
        self.tree.fixture(t + "B.cs", "CampertronUnitTests.function.Transfer", "TransferStaticTests", modifiers="static ")
        self.tree.write(t + "C.cs", "namespace CampertronUnitTests.function.Transfer\n{\n    internal sealed class TransferInternalTests\n    {\n        [Test]\n        public void One() { }\n    }\n}\n")
        self.tree.write(t + "D.cs", "namespace CampertronUnitTests.function.Transfer\n{\n    public class TransferNoTestTests\n    {\n        public void NotATest() { }\n    }\n}\n")
        self.tree.fixture(t + "E.cs", "CampertronUnitTests.function.Transfer", "TransferFixtureSupport")
        self.tree.write(t + "F.cs", "namespace CampertronUnitTests.function.Transfer\n{\n    // public class TransferCommentedTests\n    public class TransferRealTests\n    {\n        [Test]\n        public void One() { }\n    }\n}\n")
        self.assertEqual([c.full_name for c in summary.transfer_classes(self.folder)], ["CampertronUnitTests.function.Transfer.TransferRealTests"])

    def test_a_unix_only_class_by_its_own_attributes_is_found_but_not_required(self):
        t = "CampertronUnitTests/function/Transfer/"
        self.tree.fixture(t + "A.cs", "CampertronUnitTests.function.Transfer", "TransferLinuxTests", attributes=['[Platform("Linux,MacOsX")]'])
        self.tree.fixture(t + "B.cs", "CampertronUnitTests.function.Transfer", "TransferNotWindowsTests", attributes=['[NonParallelizable]', '[System.Runtime.Versioning.UnsupportedOSPlatform("windows")]'])
        self.tree.fixture(t + "C.cs", "CampertronUnitTests.function.Transfer", "TransferExcludedTests", attributes=['[Platform(Exclude = "Win")]'])
        self.tree.fixture(t + "D.cs", "CampertronUnitTests.function.Transfer", "TransferWindowsTests", attributes=['[Platform("Win")]'])
        self.tree.fixture(t + "E.cs", "CampertronUnitTests.function.Transfer", "TransferEverywhereTests", attributes=['[NonParallelizable]'])
        found = {c.name: c.unix_only for c in summary.transfer_classes(self.folder)}
        self.assertEqual(found, {"TransferLinuxTests": True, "TransferNotWindowsTests": True, "TransferExcludedTests": True,
                                 "TransferWindowsTests": False, "TransferEverywhereTests": False})

    # ---- the run ----

    def test_a_complete_run_passes_and_reports_every_class_with_its_counts(self):
        self.tree.usual().passing()
        written = os.path.join(self.folder, "summary.md")
        rc, out = self.run_summary(self.tree.trx(), written)
        self.assertEqual(self.errors(out), [])
        self.assertEqual(rc, 0)
        self.assertIn("| %s | 2 | 2 | 2 | 0 | 0 |" % FLOW, out)
        self.assertIn("| %s | %s | 2 | 2 | 2 | 0 | 0 |" % (CONSOLE, "CampertronUnitTests/function/Interactive/InteractiveTransferTests.cs"), out)
        self.assertIn("| CampertronUnitTests.function.Transfer.TransferWindowsAclTests | 6 | 6 | 6 | 0 | 0 |", out)
        self.assertIn("Found in the sources (recursively): 18; required on Windows: 18; not required: 0", out)
        self.assertIn("Transfer test classes found in the sources: 18; Windows ACL tests passed: 6 of 6", out)
        with open(written, encoding="utf-8") as f:
            self.assertEqual(f.read(), "\n".join(l for l in out.splitlines() if not l.startswith("::error::")) + "\n", "the job summary holds the same lines")

    def test_a_class_missing_from_the_run_fails(self):
        for missing in (FLOW, CONSOLE, "CampertronUnitTests.function.Transfer.TransferApplyTests"):
            with self.subTest(missing=missing):
                self.tearDown(); self.setUp()
                self.tree.usual().passing().drop(missing)
                rc, out = self.run_summary(self.tree.trx())
                self.assertEqual(rc, 1)
                self.assertIn("the transfer test class %s did not run on Windows (no result: is it in the job's list?)" % summary.short(missing), self.errors(out))

    def test_a_class_skipped_as_a_whole_fails_and_a_partial_skip_is_reported_but_passes(self):
        self.tree.usual().passing().set_outcome(FLOW, "NotExecuted", "Linux and macOS only: a reason")
        rc, out = self.run_summary(self.tree.trx())
        self.assertEqual(rc, 1)
        self.assertEqual(self.errors(out), ["the transfer test class TransferFlowTests ran no test on Windows: all 2 were skipped"])
        self.assertIn("| %s | 2 | 0 | 0 | 0 | 2 |" % FLOW, out)
        self.assertIn("- skipped TransferFlowTests.One: Linux and macOS only: a reason", out)

        self.tearDown(); self.setUp()
        self.tree.usual().passing().set_outcome(CONSOLE, "NotExecuted", "Linux and macOS only: the mode", only='Two("a")')
        rc, out = self.run_summary(self.tree.trx())
        self.assertEqual((rc, self.errors(out)), (0, []))
        self.assertIn("| %s | 2 | 1 | 1 | 0 | 1 |" % CONSOLE, out)
        self.assertIn('- skipped InteractiveTransferTests.Two("a"): Linux and macOS only: the mode', out)

    def test_a_failed_test_fails_its_class(self):
        self.tree.usual().passing().set_outcome(CONSOLE, "Failed", "Expected: x", only="One")
        rc, out = self.run_summary(self.tree.trx())
        self.assertEqual(rc, 1)
        self.assertIn("the transfer test class InteractiveTransferTests failed on Windows (1 of 2 executed)", self.errors(out))
        self.assertIn("| %s | 2 | 2 | 1 | 1 | 0 |" % CONSOLE, out)

    def test_a_documented_unix_only_class_is_not_required_and_an_undocumented_one_fails(self):
        linux = "CampertronUnitTests.function.Transfer.Flow.TransferLinuxTests"
        self.tree.usual().passing()
        self.tree.fixture("CampertronUnitTests/function/Transfer/Flow/TransferLinuxTests.cs", "CampertronUnitTests.function.Transfer.Flow", "TransferLinuxTests",
                          attributes=['[Platform("Linux,MacOsX")]'])
        rc, out = self.run_summary(self.tree.trx())
        self.assertEqual((rc, self.errors(out)), (1, ["the transfer test class TransferLinuxTests is Unix-only by its attributes, but it is not a documented exclusion (EXCLUDED)"]),
                         "an attribute alone never takes a class out of the requirement")
        self.assertIn("| %s (Unix-only by its attributes, not documented) |" % linux, out)
        saved = dict(summary.EXCLUDED)
        try:
            summary.EXCLUDED[linux] = "Linux and macOS only: a test reason"
            rc, out = self.run_summary(self.tree.trx())
            self.assertEqual((rc, self.errors(out)), (0, []), "a documented Unix-only class is not required on Windows")
            self.assertIn("Found in the sources (recursively): 19; required on Windows: 18; not required: 1", out)
            self.assertIn("| %s (not required: Linux and macOS only: a test reason) |" % linux, out)
            done = subprocess.run([sys.executable, "-I", SCRIPT, "--root", self.folder, "--list-transfer-classes"], capture_output=True, text=True, timeout=60)
            self.assertIn(linux, done.stdout.split(), "the module's own EXCLUDED is empty: the list names it")
        finally:
            summary.EXCLUDED.clear()
            summary.EXCLUDED.update(saved)

    def test_a_transfer_class_the_scan_missed_but_that_ran_fails(self):
        self.tree.usual().passing()
        self.tree.results.append(("CampertronUnitTests.function.Transfer.Flow.TransferUnseenTests", "One", "Passed", ""))
        rc, out = self.run_summary(self.tree.trx())
        self.assertEqual(rc, 1)
        self.assertEqual(self.errors(out), ["the test class CampertronUnitTests.function.Transfer.Flow.TransferUnseenTests ran here as a transfer test class, "
                                            "but the scan of the sources did not find it"])

    def test_too_few_classes_found_fails(self):
        self.tree.usual().passing()
        os.remove(os.path.join(self.folder, "CampertronUnitTests", "function", "Transfer", "TransferApplyTests.cs"))
        rc, out = self.run_summary(self.tree.trx())
        self.assertEqual(rc, 1)
        self.assertIn("only 17 transfer test classes were found in the sources (at least 18 expected)", self.errors(out))

    def test_the_acl_class_and_its_tests_are_required_by_name(self):
        acl = "CampertronUnitTests.function.Transfer.TransferWindowsAclTests"
        self.tree.usual().passing().drop(acl)
        rc, out = self.run_summary(self.tree.trx())
        self.assertEqual(rc, 1)
        errors = self.errors(out)
        self.assertIn("the transfer test class TransferWindowsAclTests did not run on Windows (no result: is it in the job's list?)", errors)
        for test in summary.ACL_TESTS:
            self.assertIn("the Windows ACL test %s did not pass on Windows" % test, errors)
        self.assertEqual(len(summary.ACL_TESTS), 6)

        self.tearDown(); self.setUp()
        self.tree.usual().passing().set_outcome(acl, "NotExecuted", "Windows only", only=summary.ACL_TESTS[0])
        rc, out = self.run_summary(self.tree.trx())
        self.assertEqual(rc, 1)
        self.assertEqual(self.errors(out), ["the Windows ACL test %s did not pass on Windows" % summary.ACL_TESTS[0], "a Windows ACL test of the transfer was skipped or failed"])

    def test_the_self_test_and_the_jobs_earlier_checks_are_required(self):
        self.tree.usual().passing()
        self.tree.results = [r for r in self.tree.results if r[1] != summary.SELF_TEST[1]]
        rc, out = self.run_summary(self.tree.trx())
        self.assertEqual((rc, self.errors(out)), (1, [summary.SELF_TEST[2]]))
        for (cls, test), (_, _, problem) in zip(EARLIER, summary.REQUIRED_PASSES):
            with self.subTest(cls=cls):
                self.tearDown(); self.setUp()
                self.tree.usual().passing().set_outcome(cls, "NotExecuted", "skipped")
                rc, out = self.run_summary(self.tree.trx())
                self.assertEqual((rc, self.errors(out)), (1, [problem]))

    def test_counts_that_do_not_match_the_runs_own_counters_fail(self):
        self.tree.usual().passing()
        n = len(self.tree.results)
        # every row passed but the Linux-only Beam class's one, skipped
        e = sum(1 for r in self.tree.results if r[2] not in summary.SKIPPED_OUTCOMES)
        rc, out = self.run_summary(self.tree.trx({"total": n + 1, "executed": e + 1, "passed": e + 1, "failed": 0, "notExecuted": 1}))
        self.assertEqual(rc, 1)
        self.assertEqual(self.errors(out), ["the per-class counts (%d tests, %d executed, %d passed) do not match the run's own counters (%d, %d, %d)" % (n, e, e, n + 1, e + 1, e + 1)])

    def test_no_results_fails(self):
        self.tree.usual()
        os.makedirs(os.path.join(self.folder, "results"))
        rc, out = self.run_summary(os.path.join(self.folder, "results"))
        self.assertEqual((rc, out.strip()), (1, "::error::no test results"))
        rc, out = self.run_summary(os.path.join(self.folder, "missing"))
        self.assertEqual((rc, out.strip()), (1, "::error::no test results"))

    def test_the_script_runs_isolated_as_the_job_runs_it(self):
        self.tree.usual().passing()
        results = self.tree.trx()
        done = subprocess.run([sys.executable, "-I", SCRIPT, "--root", self.folder, "--results", results], capture_output=True, text=True, timeout=60)
        self.assertEqual((done.returncode, done.stderr), (0, ""))
        self.tree.drop(FLOW)
        done = subprocess.run([sys.executable, "-I", SCRIPT, "--root", self.folder, "--results", self.tree.trx()], capture_output=True, text=True, timeout=60)
        self.assertEqual(done.returncode, 1)
        self.assertIn("::error::the transfer test class TransferFlowTests did not run on Windows", done.stdout)

    # ---- the repository ----

    # ---- Beam's classes (TD-73) ----

    def test_every_beam_class_is_found_recursively_and_the_linux_only_one_is_a_documented_exclusion(self):
        self.tree.usual()
        found = summary.beam_classes(self.folder)
        self.assertEqual([t.full_name for t in found], sorted(BEAM_REQUIRED + [BEAM_LAN]))
        self.assertEqual([t.full_name for t in found if t.unix_only], [BEAM_LAN])
        self.assertIn(BEAM_LAN, summary.EXCLUDED_BEAM)
        self.assertNotIn("BeamNetworkTestsGuard", [t.name for t in found], "a set-up fixture is no test class")

    def test_a_complete_run_with_every_beam_class_passes(self):
        rc, out = self.run_summary(self.tree.usual().passing().trx())
        self.assertEqual((rc, self.errors(out)), (0, []), out)
        self.assertIn("### Beam test classes on Windows", out)
        self.assertIn("required on Windows: 15; not required: 1", out)

    def test_a_beam_class_missing_from_the_run_fails(self):
        cls = "CampertronUnitTests.function.Beam.Network.BeamSendTests"
        rc, out = self.run_summary(self.tree.usual().passing().drop(cls).trx())
        self.assertEqual((rc, self.errors(out)), (1, ["the Beam test class BeamSendTests did not run on Windows (no result: is it in the job's list?)"]))

    def test_a_beam_class_skipped_as_a_whole_or_failed_fails(self):
        cls = "CampertronUnitTests.function.Beam.BeamSessionTests"
        rc, out = self.run_summary(self.tree.usual().passing().set_outcome(cls, "NotExecuted", "skipped").trx())
        self.assertEqual((rc, self.errors(out)), (1, ["the Beam test class BeamSessionTests ran no test on Windows: all 2 were skipped"]))
        self.tree.results = []
        rc, out = self.run_summary(self.tree.passing().set_outcome(cls, "Failed", "boom", only="One").trx())
        self.assertEqual((rc, self.errors(out)), (1, ["the Beam test class BeamSessionTests failed on Windows (1 of 2 executed)"]))

    def test_an_undocumented_linux_only_beam_class_fails_and_too_few_classes_fail(self):
        self.tree.usual()
        self.tree.fixture("CampertronUnitTests/function/Beam/Network/BeamUnixTests.cs", "CampertronUnitTests.function.Beam.Network", "BeamUnixTests",
                          attributes=['[Platform(Exclude = "Win")]'])
        rc, out = self.run_summary(self.tree.passing().trx())
        self.assertEqual((rc, self.errors(out)), (1, ["the Beam test class BeamUnixTests is Unix-only by its attributes, but it is not a documented exclusion (EXCLUDED_BEAM)"]))
        os.remove(os.path.join(self.folder, "CampertronUnitTests", "function", "Beam", "Network", "BeamUnixTests.cs"))
        os.remove(os.path.join(self.folder, "CampertronUnitTests", "function", "Beam", "Network", "BeamTcpConnectionTests.cs"))
        rc, out = self.run_summary(self.tree.drop("CampertronUnitTests.function.Beam.Network.BeamTcpConnectionTests").trx())
        self.assertEqual((rc, self.errors(out)), (1, ["only 15 Beam test classes were found in the sources (at least 16 expected)"]))

    def test_a_beam_class_that_ran_but_that_the_scan_missed_fails_and_the_self_test_is_required(self):
        self.tree.usual().passing()
        self.tree.results.append(("CampertronUnitTests.function.Beam.BeamHiddenTests", "One", "Passed", ""))
        rc, out = self.run_summary(self.tree.trx())
        self.assertEqual((rc, self.errors(out)), (1, ["the test class CampertronUnitTests.function.Beam.BeamHiddenTests ran here as a Beam test class, but the scan of the sources did not find it"]))
        self.tree.results = []
        self.tree.passing().set_outcome("CampertronUnitTests.function.Beam.BeamSelfTestTests", "NotExecuted", "skipped", only=summary.BEAM_SELF_TEST[1])
        rc, out = self.run_summary(self.tree.trx())
        self.assertEqual((rc, self.errors(out)), (1, ["Beam's self-test did not pass on Windows"]))

    def test_the_repositorys_own_beam_classes(self):
        found = summary.beam_classes(ROOT)
        self.assertGreaterEqual(len(found), summary.MIN_BEAM_CLASSES)
        self.assertEqual([t.full_name for t in found if t.unix_only], list(summary.EXCLUDED_BEAM))
        done = subprocess.run([sys.executable, "-I", SCRIPT, "--root", ROOT, "--list-beam-classes"], capture_output=True, text=True, check=True)
        self.assertEqual(done.stdout.split(), [t.full_name for t in found if t.full_name not in summary.EXCLUDED_BEAM])

    def test_the_repositorys_own_transfer_classes(self):
        found = summary.transfer_classes(ROOT)
        names = [t.full_name for t in found]
        self.assertGreaterEqual(len(found), summary.MIN_TRANSFER_CLASSES)
        for name in [FLOW, CONSOLE] + ["CampertronUnitTests.function.Transfer." + c for c in DIRECT]:
            self.assertIn(name, names)
        self.assertFalse(any(t.unix_only for t in found), "no transfer class is Unix-only today (one would need a documented exclusion)")
        self.assertEqual(summary.EXCLUDED, {})
        for helper in ("TransferTestBase", "TransferApplyTestBase", "TransferIl"):
            self.assertFalse(any(n.endswith("." + helper) for n in names), helper)


if __name__ == "__main__":
    unittest.main(verbosity=1)
