#!/usr/bin/env python3
"""The Windows CI job's test summary (ci.yml, windows-settings-files; standard library only).

  python -I .github/release-policy/windows-test-summary.py --root . --results <folder with the run's TRX> [--summary <file>]
  python -I .github/release-policy/windows-test-summary.py --root . --list-transfer-classes
  python -I .github/release-policy/windows-test-summary.py --root . --list-beam-classes

Reads the TRX file the job's `dotnet test` wrote and prints, to standard output and to the job summary, the run's totals and,
class by class, its tests, executed, passed, failed and skipped results, with every skipped test and its reason. Then it checks
what must have run natively on Windows and prints one ::error:: line for each problem before it exits 1 (0 when there is none):

  - the Windows-only settings-file tests, the settings editor's and the secret file check's Windows access rules, and the
    monitoring lock with a second process (each by its class and test, as the job has required since CM2, D75 and D90);
  - every transfer test class (v0.4.0's native transfer validation, D135, and since D137 recursively): each test class the
    sources hold under CampertronUnitTests/function/Transfer at any depth, and each one anywhere in CampertronUnitTests whose
    name holds "Transfer" (the interactive console's InteractiveTransferTests), found by the repository's convention (a
    public class named ...Tests, neither abstract nor static, in a file with an NUnit test attribute; its namespace gives
    its full name). Each must have results here, at least one executed and none failed: a class missing from the job's list,
    one that ran no test and one skipped as a whole each fail. Only a documented exclusion (EXCLUDED, with its reason) is not
    required; a class whose own attributes make it Unix-only ([Platform] without Windows, [UnsupportedOSPlatform("windows")])
    must be one, so no class leaves the requirement by an attribute alone;
  - a transfer class that ran here but that the scan of the sources did not find (the scan is checked by the run itself);
  - every Beam test class (Beam's native validation, TD-73): each test class the sources hold under
    CampertronUnitTests/function/Beam at any depth (the protocol core's, the network layer's and the release self-test's), by
    the same rules: results here, at least one executed, none failed, a Beam class that ran but that the scan did not find, at
    least MIN_BEAM_CLASSES found, a Unix-only one only as a documented exclusion (EXCLUDED_BEAM); and Beam's self-test passed;
  - at least MIN_TRANSFER_CLASSES transfer classes found, so a scan that finds too few can't pass;
  - each of TransferWindowsAclTests' tests passed exactly once and none of that class skipped or failed (TD-70);
  - the transfer self-test (AES-GCM) passed (TD-69);
  - the per-class counts add up to the run's own counters (its tests, executed and passed).

It reads the sources and the TRX file only: it runs, writes and sends nothing else (the summary file is appended to).
"""

import argparse
import os
import re
import sys
import xml.etree.ElementTree as ET

TRX_NS = "{http://microsoft.com/schemas/VisualStudio/TeamTest/2010}"
TEST_ROOT = "CampertronUnitTests"
TRANSFER_TREE = ("CampertronUnitTests", "function", "Transfer")
TRANSFER_NAMESPACE = "CampertronUnitTests.function.Transfer"
SKIPPED_FOLDERS = {"bin", "obj", "TestResults"}
# 16 since D135 (phases 16a and 16b and the self-test's entry) and, since D137, phase 17's shared steps and console adapter
MIN_TRANSFER_CLASSES = 18
# Documented platform exclusions: a transfer test class's full name and why it does not run on Windows. None today: every
# transfer test class runs there (a test that can't is skipped by itself, and a class skipped as a whole fails the job).
EXCLUDED = {}

# Beam's test classes (Beam's native validation, TD-73): the protocol core's six, the network layer's nine and the release
# self-test's one, at any depth of the tests' Beam folder; each must run here as a transfer class must.
BEAM_TREE = ("CampertronUnitTests", "function", "Beam")
BEAM_NAMESPACE = "CampertronUnitTests.function.Beam"
MIN_BEAM_CLASSES = 16
# The documented exclusions: the "Local network" case binds a real address, and (since v0.6.1, D188) a container's receiver
# binds the wildcards, only in an isolated Linux network namespace.
EXCLUDED_BEAM = {
    "CampertronUnitTests.function.Beam.Network.BeamContainerNamespaceTests":
        "Linux only: a container's wildcard binds run only in an isolated Linux network namespace (unshare) and are ignored elsewhere (maintainer-procedures.md, Beam's network tests in a namespace)",
    "CampertronUnitTests.function.Beam.Network.BeamLanNamespaceTests":
        "Linux only: it runs only in an isolated Linux network namespace (unshare) and is ignored elsewhere (maintainer-procedures.md, Beam's network tests in a namespace)",
}
BEAM_SELF_TEST = ("BeamSelfTestTests", "EveryCheck_PassesHere_InItsFixedOrder_AndEachLineIsAFixedFact", "Beam's self-test did not pass on Windows")

ACL_CLASS = "TransferWindowsAclTests"
ACL_TESTS = (
    "ANewSecretFile_HasOneProtectedEntry_ForTheCurrentUser_WhoOwnsIt",
    "TheBackupSetsFolder_HasThatEntry_AndItsFilesInheritOnlyIt",
    "AListThatDoesNotReadBackOwnerOnly_IsNeverUsed_AndTheApplyChangesNothing",
    "TheSettingsFiles_GetNoRulesOfTheirOwn_AndKeepTheFoldersRules",
    "TheTopic_IsImportedOnlyWhereTheInheritedRules_AllowNobodyButTheUserTheSystemAndAdministrators",
    "AReparsePointAtTheBackupSetsName_RefusesTheApply",
)
SELF_TEST = ("TransferBoundaryTests", "TheSelfTest_Passes_HoldsNoValue_AndSaysOnlyWhereItRan", "the transfer self-test (AES-GCM) did not pass on Windows")
# (class, test or None for any of its tests, the problem when none passed): the job's checks since CM2, D75 and D90
REQUIRED_PASSES = (
    ("ConfigFileReplaceWindowsTests", None, "the Windows-only tests did not run"),
    ("ConfigEditEmailTests", "TheAccessRulesOnWindows_AreNeverBroadened", "the settings editor test of the Windows access rules did not run"),
    ("SecretFileCheckTests", "OnWindows_TheAccessRulesDecide_AndNoPermissionWarning", "the secret file check of the Windows access rules (D75) did not run"),
    ("MonitoringLockTests", "OnWindows_AnotherProcess_IsRefusedWhileTheLockIsHeld_AndHoldsItUntilItEnds_EvenWhenItIsKilled",
     "the monitoring lock test with a second process on Windows (D90) did not run"),
)

PASSED = "Passed"
SKIPPED_OUTCOMES = {"NotExecuted", "Inconclusive", "NotRunnable", "Pending"}

NAMESPACE_RE = re.compile(r"^[ \t]*namespace[ \t]+([A-Za-z_][\w.]*)", re.M)
CLASS_RE = re.compile(r"^(?P<indent>[ \t]*)(?P<mods>(?:(?:public|internal|private|protected|sealed|static|abstract|partial|unsafe)[ \t]+)*)"
                      r"class[ \t]+(?P<name>[A-Za-z_]\w*)", re.M)
TEST_ATTRIBUTE_RE = re.compile(r"\[[ \t]*(?:NUnit\.Framework\.)?(?:Test|TestCase|TestCaseSource)(?:Attribute)?[ \t]*[\](,]")
ATTRIBUTE_LINE_RE = re.compile(r"^[ \t]*\[.*\][ \t]*$")
UNSUPPORTED_WINDOWS_RE = re.compile(r"UnsupportedOSPlatform[ \t]*\([ \t]*\"windows\"", re.I)
PLATFORM_RE = re.compile(r"\bPlatform[ \t]*\((?P<args>[^)]*)\)")


class TestClass:
    def __init__(self, full_name, path, unix_only):
        self.full_name = full_name
        self.path = path
        self.unix_only = unix_only

    @property
    def name(self):
        return short(self.full_name)


def short(full_name):
    return full_name.split(".")[-1]


def relative(root, path):
    return os.path.relpath(path, root).replace(os.sep, "/")


def is_unix_only(attributes):
    """Whether the attributes written on a class's own lines keep it off Windows."""
    for line in attributes:
        if UNSUPPORTED_WINDOWS_RE.search(line):
            return True
        for match in PLATFORM_RE.finditer(line):
            args = match.group("args")
            exclude = re.search(r"Exclude[ \t]*=[ \t]*\"([^\"]*)\"", args)
            include = re.search(r"Include[ \t]*=[ \t]*\"([^\"]*)\"", args)
            positional = re.match(r"[ \t]*\"([^\"]*)\"", args)
            if exclude and "win" in exclude.group(1).lower():
                return True
            named = include.group(1) if include else positional.group(1) if positional else None
            if named is not None and "win" not in named.lower():
                return True
    return False


def classes_in(text):
    """The test classes of one file by the repository's convention: (full name, Unix-only)."""
    if not TEST_ATTRIBUTE_RE.search(text):
        return []
    namespaces = [(m.start(), m.group(1)) for m in NAMESPACE_RE.finditer(text)]
    lines = text.split("\n")
    found = []
    for match in CLASS_RE.finditer(text):
        modifiers = match.group("mods").split()
        name = match.group("name")
        if "public" not in modifiers or "abstract" in modifiers or "static" in modifiers or not name.endswith("Tests"):
            continue
        namespace = ""
        for position, declared in namespaces:
            if position < match.start():
                namespace = declared
        line = text.count("\n", 0, match.start())
        attributes = []
        at = line - 1
        while at >= 0 and ATTRIBUTE_LINE_RE.match(lines[at]):
            attributes.append(lines[at])
            at -= 1
        found.append(((namespace + "." if namespace else "") + name, is_unix_only(attributes)))
    return found


def transfer_classes(root):
    """Every transfer test class of the sources, recursively, in the order of their full names."""
    tests = os.path.join(root, TEST_ROOT)
    tree = os.path.join(root, *TRANSFER_TREE)
    if not os.path.isdir(tests):
        raise SystemExit("windows-test-summary: no " + TEST_ROOT + " folder under --root")
    found = {}
    for folder, subfolders, files in os.walk(tests):
        subfolders[:] = sorted(f for f in subfolders if f not in SKIPPED_FOLDERS and not f.startswith("."))
        in_tree = os.path.commonpath([os.path.abspath(folder), os.path.abspath(tree)]) == os.path.abspath(tree) if os.path.isdir(tree) else False
        for file in sorted(files):
            if not file.endswith(".cs"):
                continue
            path = os.path.join(folder, file)
            with open(path, encoding="utf-8-sig") as source:
                text = source.read()
            for full_name, unix_only in classes_in(text):
                if in_tree or "Transfer" in short(full_name):
                    found.setdefault(full_name, TestClass(full_name, relative(root, path), unix_only))
    return [found[name] for name in sorted(found)]


def beam_classes(root):
    """Every Beam test class of the sources, recursively, in the order of their full names."""
    tree = os.path.join(root, *BEAM_TREE)
    found = {}
    if not os.path.isdir(tree):
        return []
    for folder, subfolders, files in os.walk(tree):
        subfolders[:] = sorted(f for f in subfolders if f not in SKIPPED_FOLDERS and not f.startswith("."))
        for file in sorted(files):
            if not file.endswith(".cs"):
                continue
            path = os.path.join(folder, file)
            with open(path, encoding="utf-8-sig") as source:
                text = source.read()
            for full_name, unix_only in classes_in(text):
                found.setdefault(full_name, TestClass(full_name, relative(root, path), unix_only))
    return [found[name] for name in sorted(found)]


def beam_like(full_name):
    return full_name == BEAM_NAMESPACE or full_name.startswith(BEAM_NAMESPACE + ".")


def transfer_like(full_name):
    return full_name.startswith(TRANSFER_NAMESPACE + ".") or "Transfer" in short(full_name)


class Results:
    def __init__(self, path):
        document = ET.parse(path).getroot()
        classes = {}
        for definition in document.iter(TRX_NS + "UnitTest"):
            method = definition.find(TRX_NS + "TestMethod")
            classes[definition.get("id")] = method.get("className") if method is not None else ""
        self.rows = []
        for result in document.iter(TRX_NS + "UnitTestResult"):
            message = result.find(TRX_NS + "Output/" + TRX_NS + "ErrorInfo/" + TRX_NS + "Message")
            self.rows.append((classes.get(result.get("testId"), ""), result.get("testName") or "", result.get("outcome") or "",
                              " ".join((message.text or "").split()) if message is not None else ""))
        counters = document.find(TRX_NS + "ResultSummary/" + TRX_NS + "Counters")
        self.counters = {key: int(value) for key, value in (counters.attrib.items() if counters is not None else []) if value.isdigit()}

    def of(self, full_name):
        return [row for row in self.rows if row[0] == full_name]

    def of_short(self, name):
        return [row for row in self.rows if short(row[0]) == name]


def counts(rows):
    passed = sum(1 for row in rows if row[2] == PASSED)
    skipped = sum(1 for row in rows if row[2] in SKIPPED_OUTCOMES)
    failed = len(rows) - passed - skipped
    return {"tests": len(rows), "executed": passed + failed, "passed": passed, "failed": failed, "skipped": skipped}


def find_trx(folder):
    found = []
    for current, subfolders, files in os.walk(folder):
        subfolders.sort()
        found.extend(os.path.join(current, f) for f in sorted(files) if f.lower().endswith(".trx"))
    return found[0] if found else None


def summarize(root, trx):
    """The summary's lines and the problems, from the sources under root and the TRX file."""
    results = Results(trx)
    lines, problems = [], []
    c = results.counters
    lines += ["### Windows settings-file tests", "",
              "Total %d: passed %d, failed %d, not executed %d" % (c.get("total", 0), c.get("passed", 0), c.get("failed", 0), c.get("notExecuted", 0)), "",
              "| Class | Tests | Executed | Passed | Failed | Skipped |", "|---|---|---|---|---|---|"]
    names = sorted({row[0] for row in results.rows})
    for name in names:
        n = counts(results.of(name))
        lines.append("| %s | %d | %d | %d | %d | %d |" % (name, n["tests"], n["executed"], n["passed"], n["failed"], n["skipped"]))
    for row in results.rows:
        if row[2] in SKIPPED_OUTCOMES:
            lines.append("- skipped %s.%s: %s" % (short(row[0]), row[1], row[3]))

    everything = counts(results.rows)
    if (everything["tests"], everything["executed"], everything["passed"]) != (c.get("total", -1), c.get("executed", -1), c.get("passed", -1)):
        problems.append("the per-class counts (%d tests, %d executed, %d passed) do not match the run's own counters (%d, %d, %d)"
                        % (everything["tests"], everything["executed"], everything["passed"], c.get("total", 0), c.get("executed", 0), c.get("passed", 0)))

    for cls, test, problem in REQUIRED_PASSES:
        if not any(row[2] == PASSED and (test is None or row[1] == test) for row in results.of_short(cls)):
            problems.append(problem)

    transfer = transfer_classes(root)
    required = [t for t in transfer if t.full_name not in EXCLUDED]
    for t in required:
        if t.unix_only:
            problems.append("the transfer test class %s is Unix-only by its attributes, but it is not a documented exclusion (EXCLUDED)" % t.name)
    required = [t for t in required if not t.unix_only]
    if len(transfer) < MIN_TRANSFER_CLASSES:
        problems.append("only %d transfer test classes were found in the sources (at least %d expected)" % (len(transfer), MIN_TRANSFER_CLASSES))
    lines += ["", "### Transfer test classes on Windows", "",
              "Found in the sources (recursively): %d; required on Windows: %d; not required: %d" % (len(transfer), len(required), len(transfer) - len(required)), "",
              "| Class | Source | Tests | Executed | Passed | Failed | Skipped |", "|---|---|---|---|---|---|---|"]
    for t in transfer:
        n = counts(results.of(t.full_name))
        why = "" if t in required else " (not required: " + EXCLUDED[t.full_name] + ")" if t.full_name in EXCLUDED else " (Unix-only by its attributes, not documented)"
        lines.append("| %s%s | %s | %d | %d | %d | %d | %d |" % (t.full_name, why, t.path, n["tests"], n["executed"], n["passed"], n["failed"], n["skipped"]))
        if t not in required:
            continue
        if n["tests"] == 0:
            problems.append("the transfer test class %s did not run on Windows (no result: is it in the job's list?)" % t.name)
        elif n["executed"] == 0:
            problems.append("the transfer test class %s ran no test on Windows: all %d were skipped" % (t.name, n["tests"]))
        if n["failed"] > 0:
            problems.append("the transfer test class %s failed on Windows (%d of %d executed)" % (t.name, n["failed"], n["executed"]))
    known = {t.full_name for t in transfer}
    for name in names:
        if transfer_like(name) and name not in known:
            problems.append("the test class %s ran here as a transfer test class, but the scan of the sources did not find it" % name)

    acl = results.of_short(ACL_CLASS)
    for test in ACL_TESTS:
        if sum(1 for row in acl if row[1] == test and row[2] == PASSED) != 1:
            problems.append("the Windows ACL test %s did not pass on Windows" % test)
    if any(row[2] != PASSED for row in acl):
        problems.append("a Windows ACL test of the transfer was skipped or failed")
    if sum(1 for row in results.of_short(SELF_TEST[0]) if row[1] == SELF_TEST[1] and row[2] == PASSED) != 1:
        problems.append(SELF_TEST[2])
    lines += ["", "Transfer test classes found in the sources: %d; Windows ACL tests passed: %d of %d"
              % (len(transfer), sum(1 for row in acl if row[2] == PASSED), len(acl))]

    beam = beam_classes(root)
    required = [t for t in beam if t.full_name not in EXCLUDED_BEAM]
    for t in required:
        if t.unix_only:
            problems.append("the Beam test class %s is Unix-only by its attributes, but it is not a documented exclusion (EXCLUDED_BEAM)" % t.name)
    required = [t for t in required if not t.unix_only]
    if len(beam) < MIN_BEAM_CLASSES:
        problems.append("only %d Beam test classes were found in the sources (at least %d expected)" % (len(beam), MIN_BEAM_CLASSES))
    lines += ["", "### Beam test classes on Windows", "",
              "Found in the sources (recursively): %d; required on Windows: %d; not required: %d" % (len(beam), len(required), len(beam) - len(required)), "",
              "| Class | Source | Tests | Executed | Passed | Failed | Skipped |", "|---|---|---|---|---|---|---|"]
    for t in beam:
        n = counts(results.of(t.full_name))
        why = "" if t in required else " (not required: " + EXCLUDED_BEAM[t.full_name] + ")" if t.full_name in EXCLUDED_BEAM else " (Unix-only by its attributes, not documented)"
        lines.append("| %s%s | %s | %d | %d | %d | %d | %d |" % (t.full_name, why, t.path, n["tests"], n["executed"], n["passed"], n["failed"], n["skipped"]))
        if t not in required:
            continue
        if n["tests"] == 0:
            problems.append("the Beam test class %s did not run on Windows (no result: is it in the job's list?)" % t.name)
        elif n["executed"] == 0:
            problems.append("the Beam test class %s ran no test on Windows: all %d were skipped" % (t.name, n["tests"]))
        if n["failed"] > 0:
            problems.append("the Beam test class %s failed on Windows (%d of %d executed)" % (t.name, n["failed"], n["executed"]))
    known_beam = {t.full_name for t in beam}
    for name in names:
        if beam_like(name) and name not in known_beam:
            problems.append("the test class %s ran here as a Beam test class, but the scan of the sources did not find it" % name)
    if sum(1 for row in results.of_short(BEAM_SELF_TEST[0]) if row[1] == BEAM_SELF_TEST[1] and row[2] == PASSED) != 1:
        problems.append(BEAM_SELF_TEST[2])
    lines += ["", "Beam test classes found in the sources: %d; required and run: %d" % (len(beam), sum(1 for t in required if counts(results.of(t.full_name))["executed"] > 0))]
    return lines, problems


def main(argv):
    parser = argparse.ArgumentParser(description="The Windows CI job's test summary.")
    parser.add_argument("--root", required=True, help="the repository's root")
    parser.add_argument("--results", help="the folder that holds the run's TRX file")
    parser.add_argument("--summary", help="a file the summary is appended to (the job summary)")
    parser.add_argument("--list-transfer-classes", action="store_true", help="print the full name of each transfer test class required on Windows")
    parser.add_argument("--list-beam-classes", action="store_true", help="print the full name of each Beam test class required on Windows")
    args = parser.parse_args(argv)
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    if args.list_transfer_classes:
        for t in transfer_classes(args.root):
            if t.full_name not in EXCLUDED:
                print(t.full_name)
        return 0
    if args.list_beam_classes:
        for t in beam_classes(args.root):
            if t.full_name not in EXCLUDED_BEAM:
                print(t.full_name)
        return 0
    trx = find_trx(args.results) if args.results and os.path.isdir(args.results) else None
    if trx is None:
        print("::error::no test results")
        return 1
    lines, problems = summarize(args.root, trx)
    for line in lines:
        print(line)
    if args.summary:
        with open(args.summary, "a", encoding="utf-8") as summary:
            summary.write("\n".join(lines) + "\n")
    for problem in problems:
        print("::error::" + problem)
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
