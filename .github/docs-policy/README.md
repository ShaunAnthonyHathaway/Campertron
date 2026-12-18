# Documentation-policy checks

`check-docs.sh` checks Campertron's AI-context documents (`CLAUDE.md`, `docs/ai-context/` and `docs/ai-context/history/`) against the documentation policy those documents state: the router `docs/ai-context/README.md` (§Maintaining these documents, §Size budgets, §Authority map, §Task routing), `docs/ai-context/history/README.md` (§Label policy) and `docs/ai-context/current-state.md`. It is deterministic: it reads repository files and local Git metadata only, never the network, GitHub or GHCR, and never a user-data folder.

It was added by roadmap step 9, Phase 5 (PR #89). Since PR #91 the required CI job runs it and its tests on every pull request and every push to `master` (§In CI); run them locally before you push.

## Running it

From anywhere in the repository (Bash, Git, and GNU or POSIX awk, grep, sed, sort and `sha256sum`; tested with GNU awk 5.4, mawk 1.3.4 and Bash 5.3 on Linux):

```bash
bash .github/docs-policy/check-docs.sh                 # check the documents
bash .github/docs-policy/check-docs.sh --verbose       # also the allowed exceptions and an inventory of what was checked
bash .github/docs-policy/check-docs.sh --list-checks   # the checks
bash .github/docs-policy/test-check-docs.sh            # the checker's own tests
```

Options: `--root DIR` checks another work tree; `--trx-dir DIR` also compares `test-coverage.md`'s case counts with `.trx` results (from `dotnet test --logger trx --results-directory DIR`, run with an isolated `XDG_DATA_HOME`); `--policy-log FILE` also compares the release-policy count with a saved run of `.github/release-policy/test-release-policy.sh`.

**Exit codes:** 0 no finding; 3 warnings only; 1 at least one error; 2 a usage or environment problem (an unknown option, not inside a repository, no `CLAUDE.md` and `docs/ai-context/`, a missing `docs-policy.conf`). A caller that accepts warnings treats 0 and 3 as success.

**Output:** one line per finding, `SEVERITY [check] file:line: message`, errors first, then warnings, sorted by file and line, then a summary line. The output depends only on the repository's contents: no time, no temporary path, the same in every locale and from every directory.

## In CI

Since PR #91 `.github/workflows/ci.yml` runs three steps in its required job, `Restore, build, test, vulnerability scan` (ruleset 26990088), after the curated-notes check and before the .NET setup and the build. They run on every pull request to `master` and every push to it:

1. **Show the documentation-policy environment:** prints the awk the checker uses (path, target and version), Bash, Git, and the number of tags and commits. A shallow checkout or one without tags stops the job with exit 2. That job checks out the full history and the tags (`fetch-depth: 0`) because the checker compares the documents with the local tags and the recorded pull-request merges: without tags the release-index checks fail, and in a shallow clone the pull-request checks would be skipped.
2. **Test the documentation-policy checker:** `bash .github/docs-policy/test-check-docs.sh`; its exit code decides.
3. **Check the documentation policy:** `bash .github/docs-policy/check-docs.sh`, with its full output in the log and in the job summary. Exit 0 passes. Exit 3, warnings only, passes with a notice; the warnings stay in the log and the summary. Exit 1 (errors), 2 (a usage or environment problem) and any other code fail the job with that code. No step uses `continue-on-error`.

So an error fails the required check like a failing test: correct the document, or register an exception in `docs-policy.conf` with its reason where the policy allows one. The warnings, such as the size budgets, stay recommendations and never fail the job. `release.yml` does not run these checks.

**The awk on the runner:** the checker prefers GNU awk and otherwise uses `awk`. On 2026-11-18 `ubuntu-latest` was Ubuntu 26.04 (image 20261111.196.1), and the first step found `/usr/bin/gawk`, GNU Awk 5.3.2, although the image's published package list does not name it; the checker and its tests pass with it, so the job uses the runner's awk and installs nothing. The fallback is tested too: with the `awk` of a plain Ubuntu 26.04 image, mawk 1.3.4 20260129, the checker's output on this repository is byte-identical to GNU awk's and every test passes. The first step prints the awk it found, so a change of the runner image shows in the log. On the runner `unshare -rn` is not available, so the network-namespace test prints `SKIP`: 107 tests pass and one skips (105 and one before the two tests of the always-loaded core's headroom, `history/validation/dz_v0.4.0.md` §EC; earlier 97 and one before PR #120 added two tests of later decision logs, and 99 and one before the two tests of the always-loaded limit).

**Tests of the CI steps:** nine tests of `test-check-docs.sh` read the steps from `ci.yml` by their names. They run the checker step with a stub checker that exits 0, 3, 1, 2 and 7, and check the step's exit code and that the output reaches the log and the job summary. They check that the required job checks out the full history and runs the checker's tests and the checker before the build, without `continue-on-error`. They run the environment step on a full, a shallow and a tagless clone of the fixture. Renaming these steps or the job, or changing the checkout, needs the tests changed with it.

**Reproduce it locally:** run the commands of §Running it in a full clone with its tags (`git fetch --tags`). To check the fallback, run them with a `PATH` on which `gawk` is not found and `awk` is mawk.

## Severity

- **ERROR**: a mandatory invariant is broken (a broken link, a duplicate or undefined ID, a missing Authority statement, a line over 1,000 characters in a file that must keep the limit, a missing blocker in `current-state.md`).
- **WARN**: a recommendation is not met (a size budget, a duplicate heading in a current file), a registered exception matches nothing any more, or a registered known defect (below) is still there.
- **ALLOWED** (with `--verbose`): a finding a registered exception allows, with its reason.
- **INFO** (with `--verbose`): what was checked: the ID families and their ranges, the test classes found, the local tags, the numbers of headings, links and citations.

## The checks

| Check | What it enforces |
|---|---|
| `file.core` | The core files exist; `CLAUDE.md` imports exactly the router and `current-state.md` (no history). |
| `file.budget` | The size budgets of the router's §Size budgets (warnings). |
| `file.core-limit` | The always-loaded instructions, `CLAUDE.md` and its imports (the core files), stay below the registered character limit (an error; the router's §Size budgets). Characters are UTF-8 code points, so every locale counts the same; with `--verbose` the count is shown. |
| `file.core-headroom` | The recommended headroom below that limit: a warning when fewer characters than the registered headroom remain below it, a line with `--verbose` otherwise; nothing without the record or at the limit (`file.core-limit`'s error). |
| `file.line-length` | No line over 1,000 characters in the core and the files created since Phase 1; the registered legacy files and moved table rows are allowed. |
| `file.exception` | Each registered exception still matches something. |
| `link.target`, `link.anchor` | Relative links resolve; fragments match a heading by GitHub's anchor rules (lower case, punctuation dropped, spaces to hyphens, `-1`, `-2` for repeats). |
| `link.path` | Markdown paths named in current files (also outside links) exist. |
| `label.section` | Each `§` label in a current file resolves: to a heading, a bold label or a stub of the file named before it, of the citing file, or to a global label (the lettered records, the business-rules sections, `build-and-test.md`'s stubs and the validation records). A citation may shorten a heading to its first words. A file is named with its `.md`, or by its bare name when it is a document of `docs/ai-context` (the router's convention): a bare word never names a file elsewhere, such as a user guide `docs/console.md` (since `v0.4.0`'s phase 25). |
| `md.fence`, `md.table`, `md.heading` | Code fences close; no table row outside a table (a blank line inside a table) and no row with more cells than its table (an unescaped `\|`, also inside a code span); duplicate headings in current files (warning). |
| `id.sequence`, `id.index` | D, R, TD, questions, ER, F, V011, the lettered records and the business-rules sections run from their first ID without a gap and are defined once; TD-17 to TD-19 stay unassigned; index rows, their record links and their records agree (decisions, technical debt, open questions); a decision's link names the decision log that holds its record (`history/decision-log.md`, or since D79 a later log `history/decision-log-<suffix>.md`). |
| `id.undefined` | No reference beyond a family's last ID; no malformed ID (`TD-7`, `TD-007`); TD-17 to TD-19 only as never assigned. |
| `id.range`, `id.next-free` | "First to last" range statements (`D1 to D58`) end at the last ID, in current files and the history index's label sections; each next-free declaration names the next ID. Families extend monotonically: there is no hard-coded maximum. |
| `route.map`, `route.task`, `route.mandatory`, `route.rules` | Every current file is in the authority map and in a task route (the routes are `task-routing.md`'s, a file that must exist while the router names it; a router that names none keeps the table itself); each subject has one row; no history file in the mandatory reading; every engineering rule has one line in `CLAUDE.md`'s invariant index and is routed. |
| `auth.current`, `auth.history` | Current files start with an Authority statement (`current-state.md`: the only current authority); history files carry "Historical record — not current authority" and claim no authority. |
| `state.release` | `current-state.md` §Latest release names the latest stable tag in local Git, its tag object, its commit and a release ID that equals the history index's §Release index. |
| `state.blocker` | Each technical-debt item marked blocking is in §Release blockers with what it blocks (as TD-57 was until D59); each item whose evidence cites §Release blockers or §Open risks is there (TD-49, TD-56). |
| `state.marker` | The facts registered as markers: the roadmap boundaries, the deferred `v0.1.1` requirements, V011-3's undecided wording; since the documentation housekeeping before `v0.4.0`'s phase 15 (`history/validation/dz_v0.4.0.md` §EC) also the active obligations of `current-state.md`, the pointers of text moved from it, the open questions and blockers that stay open, the decision log after D131 and PR #173's record; since `v0.4.0`'s phase 15 (§ED) D132 and its record, the three questions it closed and the ones that stay open, the settings-transfer design's routing and each of its binding decisions, and PR #174's record; since `v0.4.0`'s phase 16a (§EE) D133 and its record, the transfer package's rules (ER-46, business rules §44) and where its cipher ran (TD-69), phase 19a's plan and PR #175's record; since `v0.4.0`'s phase 16b (§EF) D134 and its secret-replacement policy, the apply's rules (ER-47, business rules §45, ER-14's one exception), its Windows gap (TD-70), the design's and the plan's records of it and PR #176's record. |
| `state.correction` | A claim a later record corrected (a registered `correction`) is repeated in `CLAUDE.md`, a current document or the history index only on a line that also says its correction; the other history files keep the claim as their record made it, its correction a dated note beside it. |
| `state.phase` | The history index's planned phases are numbered in order; each done phase's pull request is recorded in `current-state.md`. |
| `test.project`, `test.count`, `test.inventory` | Every test project and every test class of the source is in `test-coverage.md` once, with an existing file; the test counts equal the test attributes in the source; the totals add up; no other current file lists test counts. |
| `test.trx`, `test.policy` | With `--trx-dir` or `--policy-log`: the case counts and the release-policy count equal a test run. |
| `rel.index`, `rel.routing` | §Release index lists every local SemVer tag once, oldest first, with the tag objects and commits Git has; every other tag is mentioned; `releases.md` has the same versions in the same order; the release-operation route names `release-process.md` and `maintainer-procedures.md`, and a release route names each blocking item. |
| `mig.stub`, `mig.pr`, `mig.authority` | A stub ("Moved to …") keeps its destination's heading text; each recorded "PR #N (`head`, merged as `merge`)" is that pull request's merge in local Git (skipped in a shallow clone); migration-map rows carry an authority classification. |
| `safe.command` | No command in a current file (a code span or a fenced block) reads a real user-data folder (`~/.local/share/Campertron…`, `%LOCALAPPDATA%\Campertron…`, `~/Library/Application Support/Campertron…`), unless the line isolates it (`mktemp`, `XDG_DATA_HOME=`, `unshare`, a tmpfs) or states a prohibition. |

## Registered values and exceptions (`docs-policy.conf`)

`docs-policy.conf` records, in a form the checker reads, the values and exceptions the policy documents name; the documents stay the authority. One record per line, fields separated by ` | `:

| Record | Meaning |
|---|---|
| `core \| path` | A core file (the router's §Mandatory reading order). |
| `budget-core-total`, `budget-file`, `budget-current`, `budget-business-rules`, `budget-history` | The size budgets in bytes (1 KB = 1,000 bytes) and, for a file, its line budget. |
| `core-chars-limit \| 140000` | The required limit, in characters, of the always-loaded instructions (`file.core-limit`); without the record the check does not run. |
| `core-chars-headroom \| 10000` | The recommended headroom, in characters, below the always-loaded limit (`file.core-headroom`, a warning); without the record the check does not run. |
| `line-limit \| 1000` | The line limit in characters. |
| `legacy-long-lines \| path \| reason` | A current file older than Phase 1 that keeps its long lines. |
| `allow-long-line \| path \| sha256 \| reason` | One long line allowed, by the SHA-256 of the line without its line break (`sed -n 'Np' FILE \| tr -d '\n' \| sha256sum`); an edited line needs a new record. |
| `legacy-no-authority \| path \| reason` | A current file older than Phase 1 without an Authority statement. |
| `id-gap \| TD \| 17 \| 19 \| reason` | IDs never assigned. |
| `marker \| path \| section \| text \| reason` | A section (by its heading text) of a file that must contain the text. |
| `correction \| regex \| text \| reason` | A corrected claim, as an extended regular expression, and the text a line that repeats it must also contain (`state.correction`). |
| `not-a-path \| name \| reason` | A name that looks like a Markdown path but is not a repository file. |
| `known-defect \| check \| path \| sha256 or - \| reason` | A known error in a file the change that found it could not correct: reported as a labeled warning until it is fixed. |
| `safe-path \| prefix \| reason` | A path prefix that is an isolated location (for `safe.command`). |

Register an exception only where the policy allows it (for example a table row moved unchanged, which Markdown cannot break; `history/README.md` lists each) and give the reason. A stale record warns.

## Keeping it current

The checker extends each family by itself; these changes need only the document edits the router already asks for:

- **A new decision, technical-debt item, open question or engineering rule:** add its index row and record (or rule, and its `CLAUDE.md` line and route) as the router says, and update every "first to last" range and next-free declaration the checker names (`D1 to D58` → `D1 to D59`, "takes the next free ID, D59" → D60; also in `history/README.md` §Label policy and §Label index).
- **A new decision log:** `history/decision-log.md` holds D1 to D78 and is closed; `history/decision-log-d79.md` holds D79 to D131 and is closed too, near its size recommendation; the records after D131 go into `history/decision-log-d132.md`, started on 2026-11-28 without a record (`history/validation/dz_v0.4.0.md` §EC); D132 is its first (§ED), and its marker now names that record; it holds D132 to D180 and is closed, near its size recommendation, and the records after D180 go into `history/decision-log-d181.md`, started on 2026-12-08 with D181 (`history/validation/fv_v0.5.0.md` §GB). A further log, when that one reaches its size recommendation, is `history/decision-log-<suffix>.md` (lower-case letters and digits) with the historical banner; each index row of `decisions.md` links to the log that holds its record, and the checker compares them (since PR #120).
- **A new business-rule section:** its heading `## N. Title` in the file of its area, its row in `business-rules.md` §Section index, and the next-free number in the router.
- **A new task route or current document:** a row in the router's §Authority map and a route that names the document; the checker fails otherwise.
- **A new history record (a validation record §BA, …):** its heading `### BA. Title` in a `history/validation/` file that starts with the historical banner, its row in `history/README.md` §Validation record index, and the next-free labels (§BB).
- **A release:** its row in `history/README.md` §Release index (oldest first, with the tag object and commit prefixes), its entry in `history/releases.md`, and `current-state.md` §Latest release with the tag object, commit and release ID. The checker compares them with the local tags (fetch the tags first).
- **A new test class or test:** its row in `test-coverage.md` §Test classes and the totals; the checker counts the test attributes in the source.
- **A changed roadmap fact registered as a marker:** change the marker in the same pull request as the decision that changes the fact.

After changing the checker or the documentation-policy steps of `ci.yml`, run `test-check-docs.sh`, which builds a small fixture repository (documents, a test project, a Git history with tags and a merged pull request) in a temporary directory, checks that it passes, applies one violation per negative control and checks the expected finding, runs the steps of `ci.yml` with a stub checker (§In CI), and finally runs the checker on this repository.

## Limitations and manual review

- **Anchors:** GitHub's anchor rules are reproduced for ASCII headings. A heading with a non-ASCII letter (not punctuation such as —, → or §) gets a warning, because the checker drops all non-ASCII text.
- **Section labels:** a citation resolves if any matching label exists in the candidate files; a label that exists but was meant for another file is not found. History files are not checked: they name sections as they were then, and the old names resolve through the stubs.
- **Identifiers:** references are found by pattern (`D`, `R` and `F` followed by a number without a leading zero, `TD-` and `ER-` with at least two digits and no other leading zero (`TD-07`, `TD-100`), `#N` after "question"); a `#N` without that word is not checked. Next-free declarations are recognized by "next free" and "take(s) the next" or "takes" followed by an ID. An index row of `technical-debt.md` defines its ID with two digits or three (`| TD-07 |`, `| TD-100 |`; three since §IE, when TD-100 became the first).
- **Tests:** a test is a method with `[Test]`, `[TestCase]`, `[TestCaseSource]`, `[AvaloniaTest]` or `[Theory]`, and its class is the class declared one indentation level above the attribute (four spaces); unusual formatting needs a manual check. Case counts need `--trx-dir`.
- **Data safety:** only commands in code spans and fenced blocks are checked; prose instructions, commands on files named without a path (`sqlite3 RecreationDotOrg.db` in an isolated account) and running the programs without an isolated `XDG_DATA_HOME` need a manual review.
- **Release history:** the checker compares the documents with local tags and commits only. Published releases, assets, attestations, release bodies and container images are not checked (they need GitHub and GHCR, which the checker never contacts); `maintainer-procedures.md` §Release verification after publication describes those checks.
- **Not checked at all:** whether a statement is true, whether a route is the right one, the content of history records, and anything outside `CLAUDE.md` and `docs/ai-context/` except the links of this file.
