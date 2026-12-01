#!/usr/bin/env python3
"""The hang evidence of a failed or cancelled CI test run, kept for upload (CI run 461's investigation, D155).

Only two kinds of file are kept, each checked first:
  - the web suite's watchdog evidence (hang-evidence-<time>-<n>.txt, from --from): words and numbers only;
  - the test runner's sequence of tests (Sequence_<guid>.xml under a project's TestResults, from --sequence-root): rewritten
    as the tests' names, one a line, their cases' arguments dropped and no path kept.
Never a dump: a hang or crash dump holds the process's memory, and so the tests' synthetic secrets and pairing codes; dumps are
counted, never copied. Nothing else is kept.

Exit 0: --out holds what may be uploaded (nothing at all when there was no evidence). Exit 2: something broke the policy (a
value, a path, a size or a count); --out holds nothing and the reason names no content. Exit 1: a usage problem.
"""

import argparse
import os
import re
import sys
import xml.etree.ElementTree as ElementTree

MAX_FILE = 256 * 1024
MAX_TOTAL = 1024 * 1024
MAX_FILES = 32
EVIDENCE_NAME = re.compile(r"^hang-evidence-[0-9]{17}-[0-9]{1,6}\.txt$")
SEQUENCE_NAME = re.compile(r"^Sequence_[0-9a-f]{32}\.xml$")
# the evidence's own alphabet (HangEvidence.cs): no slash, backslash, quote, at sign, tilde, percent or other value-like mark
EVIDENCE_LINE = re.compile(r"^[A-Za-z0-9 _.,:;()+=\-']*$")
TEST_NAME = re.compile(r"^[A-Za-z_][A-Za-z0-9_.+]*$")
CANARY = re.compile(r"cnry-", re.IGNORECASE)
PAIRING_CODE = re.compile(r"[A-Z2-9]{4}-[A-Z2-9]{4}-[A-Z2-9]{4}")
RUN = re.compile(r"[A-Za-z0-9+]{24,}")


class Refused(Exception):
    pass


def looks_encoded(text):
    """A long run of letters and digits with three digits or more and both cases: a key, token or encoded blob, not a word."""
    for run in RUN.findall(text):
        digits = sum(c.isdigit() for c in run)
        if digits >= 3 and any(c.islower() for c in run) and any(c.isupper() for c in run):
            return True
    return False


def check_text(text, what):
    if CANARY.search(text):
        raise Refused(what + " holds a canary of a secret")
    if PAIRING_CODE.search(text):
        raise Refused(what + " holds something like a pairing code")
    if looks_encoded(text):
        raise Refused(what + " holds something like a key or an encoded value")


def read_bounded(path, what):
    size = os.path.getsize(path)
    if size > MAX_FILE:
        raise Refused(what + " is over its size limit")
    with open(path, "rb") as handle:
        data = handle.read(MAX_FILE + 1)
    try:
        text = data.decode("utf-8-sig")
    except UnicodeDecodeError:
        raise Refused(what + " is not plain text") from None
    if not text.isascii():
        raise Refused(what + " is not plain text")
    return text


def evidence_files(folders):
    kept = []
    for folder in folders:
        if not os.path.isdir(folder):
            continue
        for name in sorted(os.listdir(folder)):
            path = os.path.join(folder, name)
            if os.path.islink(path) or not os.path.isfile(path) or not EVIDENCE_NAME.match(name):
                continue
            what = "an evidence file"
            text = read_bounded(path, what)
            for line in text.splitlines():
                if not EVIDENCE_LINE.match(line):
                    raise Refused(what + " holds a mark outside words and numbers")
            check_text(text, what)
            kept.append((name, text))
    return kept


def sequences(root):
    kept, dumps = [], 0
    if root is None:
        return kept, dumps
    for project in sorted(os.listdir(root)):
        results = os.path.join(root, project, "TestResults")
        if os.path.islink(results) or not os.path.isdir(results):
            continue
        for here, folders, files in os.walk(results, followlinks=False):
            folders.sort()
            for name in sorted(files):
                path = os.path.join(here, name)
                if name.lower().endswith(".dmp"):
                    dumps += 1
                    continue
                if os.path.islink(path) or not SEQUENCE_NAME.match(name):
                    continue
                what = "a sequence of tests"
                text = read_bounded(path, what)
                try:
                    tree = ElementTree.fromstring(text)
                except ElementTree.ParseError:
                    raise Refused(what + " is not well-formed") from None
                names = []
                for element in tree.iter():
                    full = element.get("Name")
                    if full is None:
                        continue
                    bare = full.split("(", 1)[0]
                    if not TEST_NAME.match(bare):
                        raise Refused(what + " holds a name that is not a test's")
                    names.append(bare + ("(...)" if "(" in full else ""))
                listing = "".join(n + "\n" for n in names)
                check_text(listing, what)
                kept.append(("sequence-%d.txt" % (len(kept) + 1), listing))
    return kept, dumps


def main(argv):
    parser = argparse.ArgumentParser(description="Keep a failed CI test run's hang evidence, checked, for upload (D155).")
    parser.add_argument("--from", dest="sources", action="append", default=[], help="a folder of watchdog evidence files")
    parser.add_argument("--sequence-root", help="the repository, whose projects' TestResults hold the runner's sequences")
    parser.add_argument("--out", required=True, help="an empty or missing folder for what may be uploaded")
    args = parser.parse_args(argv)
    if os.path.exists(args.out) and (not os.path.isdir(args.out) or os.listdir(args.out)):
        print("hang evidence: the output folder must be missing or empty", file=sys.stderr)
        return 1
    try:
        kept = evidence_files(args.sources)
        listed, dumps = sequences(args.sequence_root)
        kept += listed
        if len(kept) > MAX_FILES:
            raise Refused("more than %d files" % MAX_FILES)
        if sum(len(text) for _, text in kept) > MAX_TOTAL:
            raise Refused("over the total size limit")
    except Refused as reason:
        print("hang evidence refused, nothing kept: %s (D155)" % reason, file=sys.stderr)
        return 2
    if not kept:
        print("hang evidence: none (hang dumps not kept: %d)" % dumps)
        return 0
    os.makedirs(args.out, exist_ok=True)
    for name, text in kept:
        with open(os.path.join(args.out, name), "w", encoding="ascii", newline="\n") as handle:
            handle.write(text)
    manifest = "".join(name + "\n" for name, _ in kept) + "hang dumps not kept: %d (a dump holds the process's memory)\n" % dumps
    with open(os.path.join(args.out, "manifest.txt"), "w", encoding="ascii", newline="\n") as handle:
        handle.write(manifest)
    print("hang evidence kept: %d file(s); hang dumps not kept: %d" % (len(kept), dumps))
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
