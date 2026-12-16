# Validation records from §HQ: `v0.7.0`'s publication

> **Historical record — not current authority.** Started on 2026-12-15 UTC by `v0.7.0`'s publication records (PR #267), because `hi_v0.7.0.md`, the file of the records from §HI, neared its size recommendation with §HP (245,117 bytes of about 250 KB, `../../README.md` §Size budgets). Commands and statements here record what was run and found when each record was written; the current rules are the current documents (`../../README.md` §Authority map).

The records from §HQ on. A label in these records (§A to §HP, §Release history, §Release workflow and the other named sections) keeps its meaning; `../README.md` §Label index says where it is now. §HI to §HP stay in `hi_v0.7.0.md`.

### HQ. PR #266's completion, and `v0.7.0`'s publication: its pre-tag dry run, its tag and Release run #255 at its attempt 4

2026-12-15 UTC, by the branch `v0.7.0/publication-records` (PR #267), after `v0.7.0` was published and Microsoft 365 Copilot had reviewed the report. It records what PR #266 could not record of itself (its checks, its merge and cleanup), the pre-tag dry run (G7), the tag and the publication (G8), and the verification after it (G9).
It is the first record of this file: `hi_v0.7.0.md` holds 245,117 bytes after §HP, near its size recommendation of about 250 KB (`../../README.md` §Size budgets). Documents and their tests only: no product, project, workflow, release-policy, Dockerfile, template, README, guide, site or release-notes file changed, so no Release dry run and no Pages run starts for it.
[V] marks what was read or run; [I] an inference.

**The approvals** [V]: six pasted instructions of 2026-12-15 UTC, each for its own step:
- "G7: FINAL PRE-TAG RELEASE DRY RUN": "Shaun has explicitly approved G7." One dispatch on `d3a5d87`.
- "G7: AUTHORIZED FAILED-JOB RECOVERY": "one targeted rerun of the failed G7 Release workflow job".
- "G8: IMMUTABLE RELEASE TAG AND AUTOMATED PUBLICATION": "Shaun has explicitly approved G8. This approval includes creating and pushing the v0.7.0 release tag and allowing the existing" release workflow to publish; "Do not dispatch another Release workflow manually."
- "G8: AUTHORIZED PUBLICATION RECOVERY": "up to THREE targeted recovery reruns of Release workflow #255", restricted to the verified missing macOS arm64 runner.
- "EXECUTE FINAL APPROVED PUBLICATION RECOVERY NOW": to stop waiting until 02:30 UTC and make the last approved attempt at once.
- "POST-PUBLICATION RECORDS AND VERIFICATION": these records. "Do not begin the README or website update."

**PR #266's checks and merge** [V]: PR #266 (branch `maintenance/task-routing-file`, base `1fff98e6c3d9d4b413dd36860b4a12a6073f71db`, opened on 2026-12-15 at 14:14:32 UTC; 48 files, 767 lines added and 228 removed) had three commits: `667fb9f7ec34d4f833786201ee9c3750d903d7f5` (the documents), `39214e47a60e371d71baf285dae7257e9a6cad7e` (the tests) and the head `465c970bccf1ce5340d402497a1f6670a771e465` (the record).
CI #613 (49560355292, `pull_request`, attempt 1, 14:14:38 to 14:24:29 UTC) ran on the tested merge `239d24f` and passed in both jobs: `Restore, build, test, vulnerability scan` (152598082217, 14:14:42 to 14:24:28 UTC) and `Windows settings files (CM1 to CM3, CM5, CM6)` (152598081775, 14:14:42 to 14:20:24 UTC; "Total 1986: passed 1923, failed 0").
Its required job: `CampertronUnitTests` 6,277 passed and 44 skipped of 6,321, `CampertronGUITests` 946 of 946, `CampertronWebTests` 1,005 passed and 6 skipped of 1,011; `check-docs.sh` 0 errors, its tests 112 passed; no vulnerable package in the seven projects. No Release dry run ran for it; nothing was dispatched or rerun.
It was merged on 2026-12-15 at 14:25:00 UTC as `d3a5d872d368756e251253c6e960bdc53133fffb` (parents `1fff98e` and `465c970`), a merge commit whose tree is the head's exactly (`6b2ce4db72fc13da1ad8f22333e08c1eac52883f`).
Post-merge CI #614 (49562534936, `push`, attempt 1, 14:25:03 to 14:36:39 UTC) passed in both jobs (152605889279, 14:25:07 to 14:36:38 UTC; 152605888293, 14:25:06 to 14:29:45 UTC) with the same totals.
Its branch, which held no commit `master` lacked, was deleted locally and on GitHub, and the stale references were pruned. Only `master` remained, with one worktree; the one stash of 2026-11-28 (`06ed0fa7a54985d01b54ce2f51c1926325cc41b6`) was kept.

**G7, the pre-tag dry run #254** [V]: run 49570145845, dispatched once on 2026-12-15 at 15:00:41 UTC from `master`, on `d3a5d87`, the commit the tag names.
- **Attempt 1** (15:00:43 to 15:30:41 UTC): 27 jobs succeeded; `Smoke test osx-arm64 (native)` (152644930070) was never given a runner and was cancelled after 15 minutes with no step; the two publication jobs were skipped, as in every dry run.
- **Attempt 2**, the one approved rerun of the failed job (15:46:22 to 15:52:09 UTC): success, 28 succeeded and 2 skipped. The osx-arm64 job (152669604975) started at 15:51:32 UTC on runner 1000007351 and passed.
- **Its artifacts:** 16 archives and the image, all `0.0.0-dryrun.254+d3a5d87`; `SHA256SUMS.txt` `9614225e4d74dbd17e89c57da4c87a38e4c161f0d2b87776656d0a9a7ab3380c`; the image's index `sha256:ce8d8160ccdf3809867b3af14b6e99985f6d9375dfa8bf0c0559817779a7928d`. Against the accepted candidate #253 the same members and modes in every archive; only Campertron's own version-stamped files and the image's labels differ. 20 of its 20 checks passed.

**Before the tag** [V] (16:12:14 UTC): `master`, `origin/master` and GitHub at `d3a5d87`, a clean tree, no open pull request, no run in flight; dry run #254 and CI #614 green on that commit; no file that ships or builds changed since candidate #253; no `v0.7` tag, release, draft or image tag; `v0.6.1` Latest and unchanged; the rulesets active, immutable releases on.
The notes: `.github/release-notes/v0.7.0.md`, 5,935 bytes, SHA-256 `29c3f1832d5a60b386800338521642512106d0293e333ce3d6ab4cc227da1604` (D201), composing the accepted body of 11,814 bytes, `667ff33d0f3cdc7aded9b8e56dd687b34fa6d6d6d49859a3573321d8594d8a99`.

**The tag** [V]: `v0.7.0`, annotated, unsigned, as every earlier one, with the message "Campertron 0.7.0": object `e92cb0244078c26965a369cc22856ed8c0f94c6b` on `d3a5d872d368756e251253c6e960bdc53133fffb` (tree `6b2ce4db72fc13da1ad8f22333e08c1eac52883f`). Created locally at 16:12:29 UTC, checked, and pushed alone, once, with `git push origin refs/tags/v0.7.0` at 16:12:37 UTC, without force. It was never moved, deleted or recreated.

**Release run #255** [V] (49586168137, `push` of `v0.7.0`, on `d3a5d87`):

| Attempt | UTC | The osx-arm64 smoke test | The publication jobs | Result |
|---|---|---|---|---|
| 1 | 16:12:42 to 16:44:05 | 152703639767: no runner, cancelled, no step | 152715541487, 152715543400: skipped | 27 jobs passed, nothing published |
| 2, approved rerun | 16:59:34 to 17:14:42 | 152727838417: no runner, cancelled, no step | 152739678267, 152739679434: skipped | nothing published |
| 3, approved rerun | 18:01:12 to 18:16:20 | 152775149777: no runner, cancelled, no step | 152786370736, 152786374346: skipped | nothing published |
| 4, approved rerun | 19:15:41 to 19:19:08 | 152830307939: passed, 13 steps | 152830772887, 152832228514: passed | **30 of 30, published** |

- GitHub's own annotation at each miss: "The job was not acquired by Runner of type hosted even after multiple attempts", with its notice of capacity constraints for macOS arm64. No product, test or workflow failure occurred in any attempt, and nothing in the repository changed between them.
- Each rerun was `gh run rerun 49586168137 --failed`, after 14 checks that the tag, the commit, the run, the cause and the published state were as approved. All three approved reruns were used. Attempt 4 carried the 27 jobs attempt 1 had passed and ran three: the smoke test and the two publication jobs.
- **osx-arm64, natively** (19:15:56 to 19:16:25 UTC, runner 1000007388, image `macos-26-arm64` 20261207.0551.1): the GUI `0.7.0+d3a5d87` opened its window, started its web interface on this computer only, answered on both loopback addresses, refused another host name, stopped with its setup code cleared and its ports refused, left no secret in its output and closed cleanly; the console's `--web`, transfer and Beam self-tests passed.
- **The other targets**, in attempt 1: native on linux-x64, linux-arm64, osx-x64, win-x64 and win-arm64; win-x86 as compatibility execution on 64-bit Windows; linux-arm emulated (the transfer and Beam self-tests only); both container images, with a container's Beam receive.
- **Its verification job:** release policy 1,034 passed; tests 6,277, 945 and 1,001 passed, 44, 1 and 10 skipped, 0 failed (8,278 in all); no vulnerable package in seven projects; builds with 0 errors and the same 43 warnings. No setup code appears in the jobs' logs.
- **When macOS arm64 runners were missing** [V]: of 61 such jobs queued in Release runs since 2026-12-02 (up to attempt 3), 9 never got one, all on weekdays between 14:49 and 23:07 UTC (from 14:00 to 24:00 UTC on weekdays 17 others did); the 22 queued between 00:00 and 14:00 UTC each got one within a minute. [I] That a run started in those hours is safer is an inference from this small sample; the cause is GitHub's and not known here.

**The GitHub release** [V]: 483757107, "Campertron 0.7.0", https://github.com/ShaunAnthonyHathaway/Campertron/releases/tag/v0.7.0, made by the workflow, published 2026-12-15 19:19:04 UTC: **immutable, Latest**, not a draft, `prerelease: false`. Its body is the accepted one byte for byte: 11,814 bytes, SHA-256 `667ff33d0f3cdc7aded9b8e56dd687b34fa6d6d6d49859a3573321d8594d8a99`. One `v0.7.0` release, no draft. Its 17 assets:

| Asset | Name | Bytes | SHA-256 |
|---|---|---|---|
| 886730891 | `SHA256SUMS.txt` | 1,670 | `e77da441e62c9a032c95e534b287db5962ab2e6d2bd8e75f98e7bd5aad83600a` |
| 886730895 | `campertron-console-0.7.0-linux-arm.tar.gz` | 77,490,472 | `8124cf9e446b4d6b5280456360696f98754a8fb3fb9a32f749d8d15a8cf05a65` |
| 886730892 | `campertron-console-0.7.0-linux-arm64.tar.gz` | 77,089,006 | `e3aba0bef2f56afb38b18489708f6229fe98229b3ac1fc06be0a0ad6baeae565` |
| 886730888 | `campertron-console-0.7.0-linux-x64.tar.gz` | 79,654,835 | `9d084a42f03ef8ed30d86f7418c5be2ab68d5cf42d17558c01f98fbd2d86a05b` |
| 886730889 | `campertron-console-0.7.0-osx-arm64.tar.gz` | 76,216,817 | `5442ee12412e153001a0473c0a77f040f2b8fff6a146c33183f7029b858b2f70` |
| 886730949 | `campertron-console-0.7.0-osx-x64.tar.gz` | 79,216,822 | `fdb7295e6d11328463b8df2bb4782701292031bb1a2f177748b4a17a371213bd` |
| 886731218 | `campertron-console-0.7.0-win-arm64.zip` | 80,304,367 | `23da58745cfc610f60510965cfe7bd915c3b0f75af86587fc433573b0aa23cc5` |
| 886731259 | `campertron-console-0.7.0-win-x64.zip` | 82,437,164 | `40b6bef07647624791a1134e5ace32223a4a60b435cb2fdc16ee72847b634959` |
| 886731298 | `campertron-console-0.7.0-win-x86.zip` | 78,585,083 | `68f63c1e1530866bb73cbc5a2f347176791ee659d8ea2dd5131a0e250ec2272d` |
| 886731373 | `campertron-gui-0.7.0-linux-arm.tar.gz` | 87,748,643 | `a9c84e978421ff8499fb9faad512fae26f6b5ded8c4819e47877f9bdbdbadd07` |
| 886731411 | `campertron-gui-0.7.0-linux-arm64.tar.gz` | 87,921,649 | `0bb032de01d5ac03fd463337a6407f6ce3f8d433f651ec2556c535e63211daf5` |
| 886731574 | `campertron-gui-0.7.0-linux-x64.tar.gz` | 90,787,380 | `22e504a2b6a659f5218fe39ef4e1aed4436a6fcc8e4990645d70e0db0739c991` |
| 886731586 | `campertron-gui-0.7.0-osx-arm64.tar.gz` | 90,210,244 | `f9f1cefa91bdf565492507fd829127228dcfa91bfc661b8e9459b035bfe6169d` |
| 886731601 | `campertron-gui-0.7.0-osx-x64.tar.gz` | 93,198,116 | `18f66325734cf1a9aa52c4b3744664ec9b30587101a8cbac0a45989f1092ddc1` |
| 886731706 | `campertron-gui-0.7.0-win-arm64.zip` | 92,896,442 | `0e1075f7e1ee28b93bb29c5b33245c0990f068f5a67a84adf10542a574fff7d3` |
| 886731750 | `campertron-gui-0.7.0-win-x64.zip` | 95,578,695 | `5b561c500977c0e2441ae1aa8daf8de18f70f11b114cab5dbaf0dfc0e0685406` |
| 886731944 | `campertron-gui-0.7.0-win-x86.zip` | 91,067,986 | `771f1e7e393c97eac5e3c8bed92133961974b4f220aacdfadcf02e405dbff87f` |

Each downloaded asset has GitHub's size and digest; `SHA256SUMS.txt` lists the 16 archives, and all 16 match; the archives are byte for byte the artifacts run #255 had built, inspected and started.

**The attestations** [V]: `gh attestation verify` passed for 17 of 17 files (attestation 81811224, one statement with the 17 subjects) and for the image's three tags (81810959), each naming `refs/tags/v0.7.0`, `d3a5d87` and run 49586168137, attempt 4 (SLSA provenance v1).

**GHCR** [V] (`ghcr.io/shaunanthonyhathaway/campertronconsole`, read anonymously; D59): `0.7.0`, `0.7` and `latest` at the index `sha256:83a52c568ad840819a3ac30d4a1f6e89dd0d30b3a32af76481f7fa8299274949`.
- linux/amd64 `sha256:ca3f0b8f4d8ba262b4a08a8dd4586fdf9c7ddd73896bd41cadfb4cc97fb4e9fa`, linux/arm64 `sha256:001a53a88ad27c1f2fd598105acf2a009b42d6bc269d0e61c5739d3a0a72df33`, each with its provenance manifest (`sha256:7bb5dfd478db106f45a7772fcf7efc0ccf5a1c795590fc4e1a0da6a8bef6e321`, `sha256:0e2734ae5eac8c167f17d6f05c748ab76885f7478570c7f4931e20d2d28012a6`); labels version `0.7.0` and revision `d3a5d87…`; it is the OCI archive the run had validated (ER-29).
- 41 tags became 44: `0.7.0`, `0.7` and the attestation's `sha256-83a52c56…` were created and `latest` moved forward from `sha256:61f32d4a…`. No other tag moved or went: `0.6.1` and `0.6` at `sha256:61f32d4afc3219bc905baef44dc281a03917ba872637655d2c87f8544274fff8`, `0.6.0` at `sha256:5d5dcad211729a990763395a4be3d97fdff3de055fdc3cdf02de4da255e94b58`.

**The toolchain** [V]: SDK 11.0.101, runtime 11.0.1; one compiler, Roslyn `5.12.0-1.26569.104`, in every Campertron assembly, and only `0.7.0+d3a5d87` as their version (ER-27).

**The published files, run** [V] (Linux x64, contained, isolated folders): the console and GUI archives' `--version`, the transfer and Beam self-tests, a clean first start that installs the campground data, and the web UI's smoke test passed, with 0 packets beyond loopback, 0 DNS packets and nothing left running. The image, pulled by its digest and run without a network, passed its container checks; it exposes exactly 8790/tcp and 8791/tcp.
Not done: the published GUI's window was not opened on this computer (the release run opened it on seven targets), and no person has tested the published files. The maintainer's personal tests were candidate #253's (§HN, D200).

**`v0.6.1` and the rest, unchanged** [V]: `v0.6.1` (release 479468453, tag object `6376b3cb…` on `72b4f3d`, 17 assets, body `f924961cd31d716e5c082fa614b7e86be909957a65e32c1ba85a2a36bee5361b`) changed only in no longer being Latest. The 16 releases before it, their tags and images, the rulesets, the repository's settings, Pages (its latest run #6) and `campertron-unraid` (`8544b86`) are as before.

**The starting state of these records** [V] (19:27:14 UTC): `master`, `origin/master` and GitHub at `d3a5d87`, a clean tree, no other branch, no open pull request, one worktree, the stash kept. The release, its assets, GHCR, the tags, the rulesets and Pages were read again and matched the publication's check.

**The records** [V]: this record and its file; `../README.md` (the label, the file, the indexes) and `../releases.md` (the entry); `../../current-state.md`, `../../README.md` and `../../task-routing.md` (four routes; the 55 tasks stay, in their own file); `v0.7.0`'s plan, readiness, candidate plan and notes draft; `../../release-process.md`; `../../technical-debt.md` (TD-79's note); `../../open-questions.md` (#68's note); `../../roadmap-plans.md`; `../../build-and-test.md` and `../../test-coverage.md` (the counts); `../../maintainer-procedures.md`; the policy's registrations. No decision, debt or question was added, and none was closed.
Two corrections. §HP's validation names the .NET SDK 11.0.101; its builds and suites ran with 11.0.100, the only SDK installed on that computer (11.0.101 was the GitHub runners'): its results stand, and a dated note after §HP says so. And `../../release-process.md` still called `v0.6.1`'s README and site edits owed; they were done by PR #253 (§HC) and PR #254 (§HD).

**The roadmap** [V]: unchanged. The maintainer's instruction names `v0.7.1`, expanded notification providers, as the next proposed release, its scope still needing its own read-only audit and approval, and repeats the newer order of the later versions; D169's and D129's recorded order differs, and open question #68 stays open for that. No decision was rewritten, and nothing of `v0.7.1` has begun.

**The tests** [V]: the new class `V070PublicationTests`, 13 tests (25 cases; read-only, `function/Base`): this record, the indexes, the current state, the gates, what is owed and not claimed, and the moved text; its rule for false claims is tried on nine false sentences and five true ones. 31 earlier test classes were adapted: they read what moved from its block here, and the claims that `v0.7.0` is published, false until this record, are no longer refused in the current documents, where the new class's list of what stays false replaces them. No test was removed, ignored or made explicit.

**The negative controls** [V] (WQ01 to WQ18; each a change of one file in one of four copies of this branch's tree, never committed, the file restored byte for byte after each; `CampertronUnitTests`' `function.Base` run inside `.github/test-network/run-contained.sh`, and `check-docs.sh`). The baseline, an unchanged copy: 2,641 passed, 23 skipped, 0 failed, and `check-docs.sh` 0 errors. What each control added:

| Control | The defect | What failed |
|---|---|---|
| WQ01 | `hq_v0.7.0.md`: the file removed | 37 tests failed, in 22 classes, `V070PublicationTests` one of them; `check-docs.sh`: 77 errors (`id.next-free`, `label.section`, `link.path`) |
| WQ02 | `current-state.md`: one digit of the published body's digest | 1 test failed, `V070PublicationTests` |
| WQ03 | `current-state.md`: the README's edits (G10) added to the work authorized now | 2 tests failed, `PublicationTests`, `V070PublicationTests`; `check-docs.sh`: 1 error (`state.marker`) |
| WQ04 | `current-state.md`: the README's and the site's edits said to be done | 1 test failed, `V070PublicationTests`; `check-docs.sh`: 1 error (`state.marker`) |
| WQ05 | `current-state.md`: `v0.6.1` Latest beside `v0.7.0` | 2 tests failed, `ReadinessTests`, `V061PublicationTests` |
| WQ06 | `current-state.md`: `v0.7.1`'s audit said to have begun | 10 tests failed, in 10 classes, `V070PublicationTests` one of them |
| WQ07 | `v0.7.0-candidate-testing.md`: G10 approved | 3 tests failed, `V070CuratedNotesTests`, `V070PublicationTests`, `V070ReadinessTests` |
| WQ08 | `history/README.md`: two digits of the release's ID exchanged in the release index | 1 test failed, `V070PublicationTests`; `check-docs.sh`: 1 error (`state.release`) |
| WQ09 | `.github/release-notes/v0.7.0.md`: one space added to the published notes' fragment | 3 tests failed, `V070CuratedNotesTests`, `V070PublicationTests` |
| WQ10 | this record: attempt 3 of run #255 said to have published | 1 test failed, `V070PublicationTests` |
| WQ11 | this record: one of the seventeen assets missing | 1 test failed, `V070PublicationTests` |
| WQ12 | this record: the tag said to have been recreated | 1 test failed, `V070PublicationTests` |
| WQ13 | this record: one word of a block it moved changed | 1 test failed, `V070PublicationTests` |
| WQ14 | `open-questions.md`: #68 closed | 2 tests failed, `V070PublicationTests`, `V070ReadinessTests` |
| WQ15 | `task-routing.md`: one of the 55 routes removed | 4 tests failed, `TaskRoutingTests` |
| WQ16 | `v0.7.0-readiness.md`: the publication no longer said to be verified | 2 tests failed, `V070PublicationTests`, `V070ReadinessTests`; `check-docs.sh`: 1 error (`state.marker`) |
| WQ17 | the README: `v0.7.0` named as the current release, G10's edit, in this pull request | 7 tests failed, in 5 classes, `V070PublicationTests` one of them |
| WQ18 | `site/index.html`: `v0.7.0` named, G10's other edit | 9 tests failed, in 6 classes, `V070PublicationTests` one of them |

**The validation** [V] (Linux x64, the .NET SDK 11.0.100): Release and Debug builds with 0 errors and the same 43 warnings; the three suites inside `run-contained.sh`: 6,346 unit (6,302 passed, 44 skipped), 946 GUI (all passed) and 1,011 web (1,005 passed, 6 skipped), 8,303 in all, 0 failed; 0 packets beyond loopback and 0 DNS packets in each, nothing left running.
`check-docs.sh` 0 errors, its tests 113 passed; `test-release-policy.sh` 1,034 passed; `run-contained.sh --self-test` passed. The release's own validation was not repeated: nothing that ships changed.
The core (`../../../CLAUDE.md`, the router, `../../current-state.md`) has 86,193 characters, 87,646 before: 39,807 below the tests' cap of 126,000 and 53,807 below the policy's limit of 140,000.

**Owed** [V], each with its own approval and none begun:
- G10, the README: its note that it describes the main branch, "which is being prepared as 0.7.0", its current release and its Docker command still name the state before the publication.
- G10, campertron.com (`site/`), after the README: it names `v0.6.1` as the current release; a merge there publishes it (D87, D170).
- This pull request's checks, merge and cleanup, to the next record (§HR). TD-79, TD-91, TD-92 and open question #68 stay open. Run #255's artifacts expire from 2026-12-22 16:28 UTC; the release's files don't.

**The evidence** (outside the repository, on the maintainer's computer): the checks before the tag and before each rerun, the jobs' logs, the artifacts' inspection, the downloaded assets with their attestations, GHCR's answers, the local runs, and the snapshots of the hosted state before and after.

**The text moved from the core** (each block as it stood at `d3a5d87`, unchanged):

- **The top: Last verified; `../../current-state.md`** (line 5; 192 bytes, SHA-256 `6134200a6a7b2845d81a12b112e0787c13c99b86563fffc9498bde5093ae45b0`):
  > Last verified: 2026-12-15 UTC (after the routing table's move, §HP; earlier ones: §HO back to §DE; former text: §HP). Update this file in the same pull request as any change it describes.
- **Repository: `master` and its account; `../../current-state.md`** (lines 9 to 10; 767 bytes, SHA-256 `bd027c44c61204c71559f8fb056bb2257f19d9e6de5aff0ca34f850a8eb1eccd`):
  > - `master` is `v0.6.1`'s source commit `72b4f3d` (tree `e62ca886…`; PR #251's merge) plus the records, README, guides and site since its publication (§HB to §HG) and `v0.7.0`'s PR B to PR F (§HH to §HL; D196 to D199): the desktop GUI hosts the web UI, on this computer only unless its user chooses one address of the local network for a start, and the guides say so; since §HM its readiness's documents, since §HO its curated notes; since §HP the AI context's routing table is a file of its own. Former text: §HO.
  >   Its account of `v0.6.1`'s work since `v0.6.0` and this bullet's former text, with their pointers, moved unchanged to `history/validation/hb_v0.6.1.md` §HB; what changed for users is in the curated notes (`.github/release-notes/v0.6.1.md`).
- **Repository: the validation baseline; `../../current-state.md`** (line 12; 384 bytes, SHA-256 `4eea7daed83ca2a2ef2ea8b7591b4b3b73249ee0acf847290a8e4afd743fb777`):
  > - The .NET validation baseline since §HP: 8,278 tests (6,321 unit, 946 GUI, 1,011 web; inside `.github/test-network/run-contained.sh` 50 skipped: 30 Windows-only, twenty that run only in an isolated network namespace), 0 errors and 43 warnings at 43 sites (32 identities), 1,034 release-policy cases and 113 documentation-policy tests (in CI 112 and one skipped). Former text: §HP.
- **Latest release: `v0.6.1`; `../../current-state.md`** (lines 17 to 23; 1,943 bytes, SHA-256 `b904187383d368870a2ca1b4ebff4abd5f5c75188dc0bc80918b8b858b51b351`):
  > - **`v0.6.1`, Latest and immutable:** the eighth stable version, a patch release, published 2026-12-12 12:48:22 UTC (D188 to D193's `v0.6.1` work, container-aware Beam; §HB in `history/validation/hb_v0.6.1.md`).
  > - Tag `v0.6.1`: annotated, unsigned, object `6376b3cb0b1806cefb890b53c3c372dbaefa92be` ("Campertron 0.6.1"), on commit `72b4f3d6842d369ffdcd3ca5c4ce86cb5c614c1e` (tree `e62ca886aaa9efbfa40a5f48b2213f16ae3c50a7`), the merge of PR #251; created locally and pushed alone, once.
  > - Release run #247 (48973885777) published it at its attempt 1, all 30 jobs; the pre-tag dry run #246 and candidate #245: §HB, §GX.
  > - GitHub release 479468453: immutable, Latest, not a draft, `prerelease: false`; 17 assets (16 archives and `SHA256SUMS.txt`), each with its attestation; body 13,934 bytes, SHA-256 `f924961cd31d716e5c082fa614b7e86be909957a65e32c1ba85a2a36bee5361b`.
  > - GHCR `ghcr.io/shaunanthonyhathaway/campertronconsole`: `0.6.1`, `0.6` and `latest` at `sha256:61f32d4afc3219bc905baef44dc281a03917ba872637655d2c87f8544274fff8` (D59); `0.6.0` unchanged at `sha256:5d5dcad2…`, `0.5.0` and `0.5` at `sha256:bd97611a…`, the older versions' tags too (§HB). Former text: §HB.
  > - The earlier releases, `v0.1.0-beta.4` to `v0.6.0`, are immutable and no longer Latest (`history/README.md` §Release index); `v0.6.0` is release 474459389 (tag object `977474d1…` on `6384b21`, body `ae86ecf4…`, §GG). This section's former text: §HB.
  > - Published release notes, release bodies, assets and tags are immutable historical records. `v0.6.1` is final, like `v0.1.x` to `v0.6.0`: its tag, release, body, assets, attestations and GHCR tag `0.6.1` are never changed, and a fix is a new version. Never rewrite them, including `.github/release-notes/v0.1.0-preview.2.md`, `v0.1.0.md`, `v0.1.1.md`, `v0.2.0.md`, `v0.3.0.md`, `v0.4.0.md`, `v0.5.0.md`, `v0.6.0.md` and `v0.6.1.md`, unless a separately approved recovery action explicitly requires it.
- **§Changes on `master` since `v0.6.1`, whole; `../../current-state.md`** (lines 25 to 45; 2,425 bytes, SHA-256 `5bbef601bb9829c709fd783478b997bcbbd352802d3cb92e6cbb1e7847c493d2`):
  > ## Changes on `master` since `v0.6.1`
  >
  > The changes between `v0.6.0` and `v0.6.1`: `history/validation/hb_v0.6.1.md` §HB (the list this section kept until the publication, with its paragraphs, moved unchanged).
  > - **`v0.6.1`'s publication records:** PR #252; §HB.
  > - **`v0.6.1`'s README publication-time edits (G10's README part, with the guides, the examples page and four screenshots it needed):** PR #253; §HC.
  > - **The site's update for `v0.6.1` (G10's site part, with three screenshots copied from the README):** PR #254; §HD.
  > - **The site's deployment for `v0.6.1`, checked live (G10 done):** PR #255; §HE.
  > - **The Unraid Community Applications milestone complete: its records, D194 (the template's Beam port optional) and the Docker guide's Unraid section:** PR #256; §HF.
  > - **`v0.7.0`'s decisions and plan: D195, its scope locked (PR A of six):** PR #257; §HG.
  > - **`v0.7.0`'s PR B, the hosted web infrastructure: D196, ER-54 (nothing uses it yet):** PR #258; §HH.
  > - **`v0.7.0`'s PR C, the desktop GUI's web interface: D197, ER-54 amended:** PR #259; §HI.
  > - **`v0.7.0`'s PR D, the local network's choice: D198, ER-54 amended:** PR #260; §HJ.
  > - **`v0.7.0`'s PR E, the native smoke test and package checks: D199:** PR #261; §HK.
  > - **`v0.7.0`'s PR F, the user guides and the card's screenshot `ss22`:** PR #262; §HL.
  > - **`v0.7.0`'s readiness: the assessment, the notes' draft and the candidate plan:** PR #263; §HM.
  > - **`v0.7.0`'s candidate #253 and its acceptance: D200:** PR #264; §HN.
  > - **`v0.7.0`'s curated notes (G6): D201:** PR #265; §HO.
  > - **The routing table a file of its own, `task-routing.md` (documentation maintenance before G7):** PR #266; §HP.
  >
  > PR #265's merge is recorded in §HP; PR #266's is owed to the next record. The earlier ones: §GF to §HO.
  > README and site (D87): since §HC the README names the published `v0.6.1` as the current release (its note, its Docker command), since §HD `site/` too, deployed and matched live (§HE); since §HF the guides name the Unraid listing. Since §HL the README and the guides describe `master`'s desktop-managed web interface, with `ss22`; its note names the main branch, being prepared as 0.7.0, until the publication's edits; the site waits for the publication (D87). The guides in `docs/` and the examples page name no version but a published one as an example (PS-17, §GD). Former text: §GG, §GH, §GJ, §GL, §GO, §HB to §HF, then §HL.
- **Roadmap position: the published versions; `../../current-state.md`** (line 68; 501 bytes, SHA-256 `8e6bc3214dcafd7abe1e47e3ad40dd003b17054ae10db16e4e8d3c5288cebc72`):
  > - **`v0.2.0` (2026-11-22, §BV), `v0.3.0` (2026-11-25, §DE), `v0.4.0` (2026-12-05, §FM), `v0.5.0` (2026-12-06, §FY), `v0.6.0` (2026-12-08, §GG) and `v0.6.1` (2026-12-12, §HB) are published, and the campertron.com landing page (D76) is COMPLETE** (§BZ; served from `site/` on `master` by `pages.yml`, D78: a merged change to `site/**` is a publication). Former texts: `eh_v0.4.0.md` §EH, `eu_v0.4.0.md` §EU, §FF, §FM, §FY, §GG, §GH, then §HB (with `v0.4.0`'s and `v0.5.0`'s own bullets).
- **Roadmap position: `v0.7.0`, its readiness, candidate and notes; `../../current-state.md`** (lines 73 to 74; 923 bytes, SHA-256 `6687ef723556dd8e254c173813a77dc5f34b38a1112021fca401a6b33977947f`):
  > - **`v0.7.0`, the desktop-managed web interface, is planned and its scope locked** (2026-12-13, D195, §HG; `v0.7.0-plan.md`): the web UI hosted in the desktop GUI's own process, on this computer only by default; six pull requests, A to F, each with its own approval. PR B to PR F (D196 to D199, §HH to §HL) added the hosted web infrastructure, the Web interface card, its choice of one local address for a start, the release's smoke test of it on loopback and the user guides with the card's screenshot; TD-91 is open.
  >   **Its readiness** (§HM; `v0.7.0-readiness.md`): no release blocker; the notes' draft is written; TD-92 and open question #68 are open. **Candidate #253** (Release dry run #253 on `8f87d80`, §HN) passed its automated validation and the maintainer's personal tests and is accepted (D200, G5). **Its curated notes** (`.github/release-notes/v0.7.0.md`, §HO) are merged (D201, G6). Former text: §HO.
- **Roadmap position: authorized now, not authorized and what is next; `../../current-state.md`** (lines 75 to 77; 1,410 bytes, SHA-256 `c7e45ef5ee07b5389cca63c744bb40db147b2ac946570d9983a469696fb64293`):
  > - Authorized now (the maintainer's approval, by the instruction of 2026-12-15 UTC, after Microsoft 365 Copilot's review of G6's report): the routing table's move out of the core, its checks, tests and records (§HP), their pull request and its merge; then stop for Microsoft 365 Copilot's review.
  >   Not authorized and not begun: the pre-tag dry run (G7), the tag (G8), a rerun, another dispatch, publication recovery, a replaced asset, a moved or recreated tag, another candidate or version, a change of the notes or the product, a site change, a manual Pages run, a deployment, a DNS, Cloudflare or Pages setting, a change of `campertron-unraid`, its template or the listing, a resubmission, contact with Community Applications, a forum post, a hosted setting or ruleset, `v0.7.1`'s audit and an announcement. Former lines: §HP.
  > - Next: Microsoft 365 Copilot's review of this report, then the pre-tag dry run (G7, one manual dispatch on this pull request's merge: `v0.7.0-candidate-testing.md`), with its own approval; TD-91's and TD-92's corrections, if wanted, each with its own. `v0.7.0`, the desktop-managed web interface (D144, D169, D195), is the next release; nothing later is pulled forward (open question #68). The public announcement stays deferred (no version assigned, D169). Later, with its own approval: the containment for `release.yml`'s verify job, if wanted (D153 (6)). Former lines: §HP.
- **Release blockers: none open; `../../current-state.md`** (line 117; 503 bytes, SHA-256 `601788c7115a864a6a4f50df525db97726c4d3b890c1cc442cc3bb6ce04d646e`):
  > - No release blocker is open: `v0.6.1` is published (§HB); `v0.7.0`'s candidate #253 (§HN) passed the maintainer's personal tests and was accepted (D200), not waived; D179's waiver was for candidate #223 only: a later candidate needs the maintainer's personal tests unless they are waived again, explicitly and for it. TD-79 stays open with its stop rule (§Open risks). The blockers `v0.6.0`, `v0.5.0` and `v0.4.0` resolved: §GG, §FY, §FM; this section's former text: §GG, §GJ, §HB, then §HN.
- **Open risks: the hosted macOS arm64 runners; `../../current-state.md`** (line 132; 331 bytes, SHA-256 `791f39f41c10ff1b368bce797d8129a0cbd519d6cdd08df86a5dc96d4447420c`):
  > - **Hosted macOS arm64 runners (§GG):** the native osx-arm64 smoke test, which a publication needs, was at times never given a runner (§GG, §GV); only reruns the maintainer approved completed it. Release dry run #246 and Release run #247 each got one at attempt 1 (§HB). A tag run's artifacts last 7 days. The full text: §HK.
- **Roadmap boundaries: done; `../../current-state.md`** (line 142; 272 bytes, SHA-256 `cf665eaa00c12c5ef61de16f8e1e395d722bbb37ce8fe62973cae790ba11ce3e`):
  >   Done: the campertron.com landing page after `v0.2.0`, live but not promoted (**COMPLETE**, §CA), and `v0.3.0` to `v0.6.1` (D79, D114, D76, D169, D180, D188), each **PUBLISHED**, immutable and verified (§DE, §FM, §FY, §GG, §HB). Former text: §GH, §GO, then §HB.
- **Roadmap boundaries: `v0.7.0`; `../../current-state.md`** (line 145; 281 bytes, SHA-256 `10ac84c0b50785272f732130bdefe8a5697b0a4f3dad6c10b20a1df2bc9de695`):
  >   `v0.7.0` Desktop-managed Web interface (D144's plan, placed by D169; its scope locked by D195, §HG; `v0.7.0-plan.md`): an optional desktop GUI action that starts and manages the local web UI, on this computer only by default, the explicit `--web` start kept. Former text: §HG.
- **The router's maintenance: the next labels; `../../README.md`, the router** (line 83; 462 bytes, SHA-256 `049b320423842842bef702f1a50afe65eb3bffca257c3cae9b3e395b9c8ff63e`):
  > - New records take the next free label: decisions D202, technical debt TD-93, open questions #69, validation records §HQ, §HR and so on (in `history/validation/hi_v0.7.0.md`, started when `hb_v0.6.1.md` neared its size recommendation; each file is listed in `history/README.md` §Validation record index; a record is historical once written), engineering rules ER-55 (add its line to `CLAUDE.md` §Invariant index and to the routing table, `task-routing.md`).

### HR. PR #267's completion, its failed post-merge CI #616, and the correction of the GUI test that failed (TD-93)

2026-12-15 UTC, by the branch `tests/td93-stand-in-answer-count` (PR #268), after Microsoft 365 Copilot had reviewed PR #267's report. It records what PR #267 could not record of itself (its checks, its merge and cleanup), the failure of `master`'s CI after it, its cause and its correction.
A GUI test, its regression tests, documents and their tests only: no product, project, workflow, release-policy, Dockerfile, template, README, guide, site or release-notes file changed, so no Release dry run and no Pages run starts for it. `v0.7.0` is not touched; this is no release.
[V] marks what was read or run; [I] an inference.

**The approval** [V]: one pasted instruction of 2026-12-15 UTC, "POST-PUBLICATION TEST RELIABILITY CORRECTION": "Shaun authorizes this focused correction by choosing to execute this prompt." "Implement the smallest safe synchronization correction." "Do not rerun CI #616." "Do not begin the README update."

**PR #267's checks and merge** [V]: PR #267 (branch `v0.7.0/publication-records`, base `d3a5d872d368756e251253c6e960bdc53133fffb`, opened on 2026-12-15 at 20:50:12 UTC; 51 files, 892 lines added and 307 removed) had three commits: `50fd3cefeb5860632ec61e97a15a898dea3b9f00` (the documents), `f5aecf8dbacd064a1e30e7e549ee2093e4457a32` (the tests) and the head `676f4f1dbb24a201750513a05b639be063cbd8ad` (the record).
CI #615 (49644215989, `pull_request`, attempt 1, 20:50:16 to 21:00:39 UTC) ran on the tested merge `74d5e0c` and passed in both jobs: `Restore, build, test, vulnerability scan` (152899069311) and `Windows settings files (CM1 to CM3, CM5, CM6)` (152899068435; "Total 1986: passed 1923, failed 0").
Its required job: `CampertronUnitTests` 6,302 passed and 44 skipped of 6,346, `CampertronGUITests` 946 of 946, `CampertronWebTests` 1,005 passed and 6 skipped of 1,011; `check-docs.sh` 0 errors, its tests 112 passed; no vulnerable package in the seven projects. Its build and its suites made 0 packets beyond loopback. No Release dry run ran for it; nothing was dispatched or rerun.
The containment's self-test, which tries forbidden addresses on purpose, counted 7 packets and 3 DNS packets there instead of the usual 6 and 4, ten in all as always, and passed; no suite is concerned.
It was merged on 2026-12-15 at 21:01:20 UTC as `02491f80e1cca8a11d58a938cd894913a87c41f2` (parents `d3a5d87` and `676f4f1`), a merge commit whose tree is the head's exactly (`842a2322edcc09a8783edeb25e5846f17ce5cc21`).
Its branch had no commit of its own left and was deleted locally and remotely, and the references pruned; the one stash of 2026-11-28 (`06ed0fa7a54985d01b54ce2f51c1926325cc41b6`) was kept. After the merge the published releases, their tags, GHCR's tags and all seventeen assets of `v0.7.0` were read again: as §HQ records them.

**Post-merge CI #616 failed** [V]: run 49646399982 (`push`, on `02491f8`, attempt 1, 21:01:24 to 21:12:19 UTC). Its Windows job (152906940254) passed; its required job (152906940683) failed in one of the 946 GUI tests: `SmokeTestTests.Answers_AskEachLoopbackAddressOnItsOwn_AndSayASessionCookie`, its IPv4 case, after 18 ms: "the stand-in answered only the requests for its own address", "Expected: 3", "But was: 2".
Everything else passed: the unit suite (6,302 of 6,346, 44 skipped), the web suite (1,005 of 1,011, 6 skipped), `check-docs.sh`, the containment. The vulnerability scan, the job's last step, was skipped; CI #615 had run it on the same tree. CI #616 stays a failure: it was never rerun.

**The cause** [V by the source and by the controlled runs]: the test's own stand-in web server. For each of the probe's requests it sent its answer and only then added one to its count. `WebInterfaceProbe.Answers` returns once it has read its last answer, and the test then read the count: nothing made the stand-in's last addition come first. The assertion just before it, the whole line with the three answers of 200, had passed.
The test came with `v0.7.0`'s PR E (`56aadad`, PR #261, D199); the runs the records name between PR E and CI #616 had passed it, and PR #267 changed no GUI file. [I] CI #616 met that moment by chance: its two numbers are the controlled runs', but the moment itself was not observed there.
No product defect: the code under test, the desktop GUI's smoke test and its hosted web UI did what the test asks. Not TD-79 (no build node was involved), nor TD-88's, TD-89's or TD-90's cause.

**The correction** [V] (TD-93): the stand-in counts an answer before it sends it, two lines exchanged, so whoever has the answer finds it counted. No assertion, expected line or expected count changed (3 requests at the IPv4 address, 1 at the IPv6 address); no wait, sleep, retry or skip was added; no product file changed.
So that the regression tests run the same stand-in, it is now a small class inside `SmokeTestTests` (`StandInServer`), its code otherwise as it was; how it sends an answer can be replaced by a test.
An extra request is counted before its answer too, so a fourth one can no longer be missed either.

**The regression tests** [V] (`CampertronGUITests/SmokeTestTests.cs`: three new tests, ten cases):
- `TheStandInsCount_IsCertain_AsSoonAsItsLastAnswerArrived` (both addresses): the stand-in is held from the moment its last answer is sent until the count was read. With the former order it fails every time with CI #616's numbers; the hold is an event, not a time.
- `AnAnswerCutShort_IsSaidInTheLine` (each of the three requests at the IPv4 address, the one at the IPv6 address): an answer one byte short is "unreachable" in the line, at its own place.
- `AnAnswerThatNeverCame_IsSeenInTheLineOrInTheCount` (the same four): .NET's HTTP client sends a request again by itself when its connection closed without a byte of an answer, so the line can be whole; then the count is one too many, and the test fails as it must.
  This was found while the tests were written: the first version expected the line to say it, and failed. The count is therefore no ornament of the test, which is why it stays exact.

**The controlled reproduction** [V] (a copy of the repository outside it, each run inside `.github/test-network/run-contained.sh`):
- Before the correction, the test as it stood at `02491f8`: 3 of 3 runs passed; with a 200 ms delay put between its send and its count, 3 of 3 failed ("Expected: 3", "But was: 2"; "Expected: 1", "But was: 0"); with the count before the send and the same delay kept, 3 of 3 passed.
- After it, the corrected class: 3 of 3 runs passed, 27 of 27 cases each; with the former order of the two lines alone put back: 3 of 3 failed, the held test in both its cases each time ("Expected: 3", "But was: 2"; "Expected: 1", "But was: 0"), while the original test passed in all three, so that only a held moment shows the fault for certain.

**The negative controls** [V] (TR01 to TR13; each a change of one file in a copy, never committed; TR01 to TR05 ran the class `SmokeTestTests`, the others `CampertronUnitTests`' `function.Base` and `check-docs.sh`; inside the containment, 0 packets beyond loopback and 0 DNS packets in each):

| Control | The defect | What failed |
|---|---|---|
| TR01 | the former order: the answer sent, then counted (3 runs) | 3 of 3 runs: `TheStandInsCount_IsCertain_AsSoonAsItsLastAnswerArrived`, both cases |
| TR02 | the probe asks nothing with a foreign Host and says 200 | the original test, both cases (the count is 2, not 3; the line says 200 where nothing answered), and nine more |
| TR03 | the probe asks the IPv4 address instead of the IPv6 one | the original test, both cases (the line), and four regression cases |
| TR04 | the probe never sees a session cookie | the original test, both cases (the line), and three regression cases |
| TR05 | the probe asks the IPv4 address once more than it should | the original test, by its count alone ("Expected: 3", "But was: 4") |
| TR06 | the former order again, read in the source | `V070StandInCountTests.TheStandIn_CountsAnAnswer_BeforeItSendsIt_AndNothingWaitsRetriesOrIsSkipped` |
| TR07 | the count weakened: a missing answer accepted | `V070StandInCountTests.TheTest_KeepsItsLinesAndItsCounts_OfThreeAndOne` |
| TR08 | a wait of 200 ms put before the count is read | the test of TR06 |
| TR09 | CI #616's failure replaced by a pass in the current state | two tests of `V070StandInCountTests`; `check-docs.sh` (`state.marker`) |
| TR10 | CI #616's "never rerun" replaced by a rerun in the debt index | two tests of `V070StandInCountTests` |
| TR11 | the README's edits no longer named as not authorized | three tests, of `PublicationTests`, `V070PublicationTests` and `V070StandInCountTests`; `check-docs.sh` (`state.marker`) |
| TR12 | the router offers §HR and TD-93 again | 24 tests of the record classes; `check-docs.sh` twice (`id.next-free`) |
| TR13 | one word of a moved block changed | three tests, of `V070PublicationTests` and `V070StandInCountTests` (the block's text and its SHA-256) |

**The validation** [V] (Linux x64, the .NET SDK 11.0.100): Release and Debug builds with 0 errors and the same 43 warnings; the three suites inside `run-contained.sh`: 6,360 unit (6,316 passed, 44 skipped), 956 GUI (all passed) and 1,011 web (1,005 passed, 6 skipped), 8,327 in all, 0 failed; 0 packets beyond loopback and 0 DNS packets in each, nothing left running.
The corrected class was also run 20 more times in a row, inside the containment: 20 of 20 passed.
The unit suite's first full run failed in one case of the new record class: two rows of the table above quoted the false sentences its rule forbids. The rows were reworded, the rule kept, and the whole suite run again, with the result above.
`check-docs.sh` 0 errors, its tests 113 passed; `test-release-policy.sh` 1,034 passed; `run-contained.sh --self-test` passed.
The new class `V070StandInCountTests` (9 tests, 14 cases; `CampertronUnitTests`, `function/Base`, read-only) checks this record, TD-93 and, in the test's source, the order and that nothing waits. The earlier record classes read the next labels and the moved lines where they are now; no test was removed, ignored or made explicit.

**The records** [V]: this record; `../README.md` (the label and the index); `../technical-debt.md` (TD-93's record) and `../../technical-debt.md` (its index row); `../../current-state.md`, `../../README.md`; `../../v0.7.0-plan.md` (the next step) and `../../v0.7.0-candidate-testing.md` (G1); `../../build-and-test.md` and `../../test-coverage.md` (the counts); `../../maintainer-procedures.md`; the policy's registrations. §HQ and every earlier record stay as they were written. No decision or open question was added or closed.
The core (`../../../CLAUDE.md`, the router, `../../current-state.md`) has 86,477 characters, 86,193 before.

**Owed** [V], each with its own approval and none begun: G10, the README's edits and then the site's update, as §HQ lists them. To the next record (§HS): this pull request's checks, merge, post-merge CI and cleanup. TD-79, TD-91, TD-92 and open question #68 stay open.

**What stays uncertain** [I]: one passing CI run is no proof for a fault that came once in many runs; the proof is the order itself and the held test. Another test could still have a race of its own: no other stand-in of the three test projects counts after it answers (searched in the source), which is all that was looked for.

**The text moved from the core** (each block as it stood at `02491f8`, unchanged):

- **The top: Last verified; `../../current-state.md`** (line 5; 190 bytes, SHA-256 `7a9546d1e5e6e378f0bb49f933aedb6cf4fcbadcbfc5da6efb6584f2266b6a1c`):
  > Last verified: 2026-12-15 UTC (after `v0.7.0`'s publication, §HQ; earlier ones: §HP back to §DE; former text: §HQ). Update this file in the same pull request as any change it describes.
- **Repository: `master`; `../../current-state.md`** (line 9; 177 bytes, SHA-256 `1ef118677ab570959351af115c8f307a61e98dfb81e71e09afdfca329bc890b8`):
  > - `master` is `v0.7.0`'s source commit `d3a5d87` (tree `6b2ce4db…`; PR #266's merge) plus its publication's records (§HQ): documents and their tests only. Former text: §HQ.
- **Repository: the validation baseline; `../../current-state.md`** (line 12; 384 bytes, SHA-256 `a8484013c5ffb8146f461cc2999d93550a147f01a1ff54babe75b0a71d4ec237`):
  > - The .NET validation baseline since §HQ: 8,303 tests (6,346 unit, 946 GUI, 1,011 web; inside `.github/test-network/run-contained.sh` 50 skipped: 30 Windows-only, twenty that run only in an isolated network namespace), 0 errors and 43 warnings at 43 sites (32 identities), 1,034 release-policy cases and 113 documentation-policy tests (in CI 112 and one skipped). Former text: §HQ.
- **§Changes on `master` since `v0.7.0`: the merges; `../../current-state.md`** (line 30; 107 bytes, SHA-256 `8822726b2a5fcbcd12e44e4de5deb97f94551af2f4bc778c1cefe86657271c37`):
  > PR #266's merge is recorded in §HQ; PR #267's is owed to the next record. The earlier ones: §GF to §HP.
- **Roadmap position: authorized now; `../../current-state.md`** (line 65; 263 bytes, SHA-256 `2d20edcf550b964299582c4d304ef41002a2b9244770cce76bfacbe4e94170e9`):
  > - Authorized now (the maintainer's approval, by the instruction of 2026-12-15 UTC, after Microsoft 365 Copilot's review of the completed `v0.7.0` report): these records alone (§HQ), their pull request and its merge; then stop for Microsoft 365 Copilot's review.
- **The router's authority map: technical debt; `../../README.md`, the router** (line 31; 227 bytes, SHA-256 `ccdb72331b812a96b90e22a383860f6bf6a4e1d5140204dffd2b52615738dc79`):
  > | Technical debt: one effective disposition per item, the records of the open items | `technical-debt.md` (TD-01 to TD-92; the resolved items and the earlier disposition layers are historical, in `history/technical-debt.md`) |
- **The router's maintenance: the next labels; `../../README.md`, the router** (line 83; 462 bytes, SHA-256 `0ddafab78177b8ed08e449378ac1690b89c5d520daa1ed70d4af92026d220dea`):
  > - New records take the next free label: decisions D202, technical debt TD-93, open questions #69, validation records §HR, §HS and so on (in `history/validation/hq_v0.7.0.md`, started when `hi_v0.7.0.md` neared its size recommendation; each file is listed in `history/README.md` §Validation record index; a record is historical once written), engineering rules ER-55 (add its line to `CLAUDE.md` §Invariant index and to the routing table, `task-routing.md`).

### HS. PR #268's completion, `master` green again, and the README's publication-time edits for `v0.7.0` (G10's README part)

2026-12-15 and 2026-12-16 UTC, by the branch `v0.7.0/readme-closeout` (PR #269), after Microsoft 365 Copilot had reviewed TD-93's correction. It records what PR #268 could not record of itself (its checks, its merge and cleanup) and the README's edits that `v0.7.0`'s publication left owed (§HQ).
The README, records and their tests only: no product, project, workflow, release-policy, Dockerfile, template, guide, example, screenshot, site or release-notes file changed, so no Release dry run and no Pages run starts for it. `v0.7.0` is not touched; this is no release.
[V] marks what was read or run; [I] an inference.

**The approval** [V]: one pasted instruction, received on 2026-12-15 UTC, "POST-PUBLICATION README CLOSEOUT": "Shaun authorizes this focused README closeout by choosing to execute this prompt." "Do not begin the website update." "This is a README and records-only PR."

**The starting state** [V] (2026-12-15, 23:12 UTC, before any change): `master` = `origin/master` = `8eff86b3264e4c06447f01b87f270e005a54fc8e`, the working tree clean, no open pull request, one worktree, the one stash of 2026-11-28 (`06ed0fa7a54985d01b54ce2f51c1926325cc41b6`).
The published `v0.7.0`, read live: release 483757107, Latest, immutable, not a draft, `prerelease: false`, its body 11,814 bytes (`667ff33d0f3cdc7aded9b8e56dd687b34fa6d6d6d49859a3573321d8594d8a99`), its 17 assets equal to §HQ's table by ID and digest; its tag object `e92cb0244078c26965a369cc22856ed8c0f94c6b` on `d3a5d872d368756e251253c6e960bdc53133fffb`.
GHCR's `0.7.0`, `0.7` and `latest` at `sha256:83a52c568ad840819a3ac30d4a1f6e89dd0d30b3a32af76481f7fa8299274949`, for `linux/amd64` and `linux/arm64`; `0.6.1` and `0.6` at `sha256:61f32d4a…`, `0.6.0` at `sha256:5d5dcad2…`; `v0.6.1` (release 479468453, body `f924961c…`, tag object `6376b3cb…`) unchanged; 18 releases, no draft, 20 tags; Release's last run #255, Pages' #6.

**A. PR #268's completion** [V] (TD-93's correction, §HR; branch `tests/td93-stand-in-answer-count`, base `02491f80e1cca8a11d58a938cd894913a87c41f2`, opened on 2026-12-15 at 22:43:02 UTC; 44 files, 531 lines added and 153 removed): three commits, `bc4ead4a545dc771b607b4d44c6cef60c46fe139` (the GUI test), `2c2b3d8fc02119799ec0db47cd5290ce90d6b2d7` (the documents) and the head `150c367374dc6c0f0073f904daba87401057608a` (the record's tests).
- **Its checks:** CI #617 (49666133734, `pull_request`, attempt 1, 22:43:06 to 22:56:17 UTC) ran on the tested merge `84c87ca` and passed in both jobs: `Restore, build, test, vulnerability scan` (152977581994) and `Windows settings files (CM1 to CM3, CM5, CM6)` (152977581591; "Total 1986: passed 1923, failed 0").
  Its required job: `CampertronUnitTests` 6,316 passed and 44 skipped of 6,360, `CampertronGUITests` 956 of 956, `CampertronWebTests` 1,005 passed and 6 skipped of 1,011; `check-docs.sh` 0 errors, its tests 112 passed; no vulnerable package in the seven projects; its build and its suites 0 packets beyond loopback. Only CI ran for it: no Release and no Pages run.
- **The merge:** on 2026-12-15 at 22:56:55 UTC as `8eff86b3264e4c06447f01b87f270e005a54fc8e` (parents `02491f8` and `150c367`), a merge commit whose tree is the head's exactly (`33af6aa4627196df39964cd90a9bc1457f47424c`).
- **After the merge, `master` is green again:** CI #618 (49668606637, `push`, on `8eff86b`, attempt 1, 22:56:58 to 23:09:38 UTC) passed in both jobs (152986353967, the required one; 152986354627, Windows) with CI #617's numbers, the vulnerability scan that CI #616 had skipped included. TD-93's test passed in both runs. CI #616 stays a failure at its attempt 1; nothing was dispatched or rerun.
- **The cleanup:** the branch held no commit `master` lacked and was deleted locally and remotely, the references pruned; `master`, the one worktree and the stash were kept. The published `v0.7.0`, read again after the merge, was as §HQ records it.

**B. The README's audit** [V] (against the published `v0.7.0`): no file of the product, the workflows, the guides, the examples or the site differs between the release's commit `d3a5d87` and `8eff86b`, so what the README and the guides say of the main branch is what `v0.7.0` is. What was stale, three places and no other:
- the note's release, `0.6.1`;
- the note's second sentence, "This README describes the main branch, which is being prepared as 0.7.0: the desktop app's web interface comes with that release." (PR F's, §HL, for the time before the publication);
- the Docker command's tag, `0.6.1`.
Checked and kept, as PR F wrote it or before: the web UI started from the desktop app (**Settings** > **System** > **Web interface**, **Start**, the default browser opened), on this computer only unless **Local network** and one address are chosen for that start, the setup code and the password; the web UI on its own (`CampertronConsole --web`); the interactive, the unattended and the classic console; the container, with the Docker guide's Unraid section, whose link leads to the Community Applications listing; the limitations.
No other sentence of the README, the guides or the examples' pages calls `v0.7.0` unreleased or in preparation.

**C. The edits** [V] (`README.md` alone: 2 lines added and 3 removed; 21,229 bytes, SHA-256 `24c7846c4dc788aaad6d76e7871c4a8171f16d2052795142dc6415faa2a2891d`, before; 21,097 bytes, `fb5a955b6ef4237c16edcf76deb92a3096a32bc5636da52bc1d1d30998b66808`, after):
- the note is one line: "**Current release:** Campertron 0.7.0, the latest release.", the version's link the immutable `…/releases/tag/v0.7.0`, the other `…/releases/latest`, kept;
- the Docker command runs `ghcr.io/shaunanthonyhathaway/campertronconsole:0.7.0 --web`, otherwise unchanged.
GitHub's Markdown API rendered both versions: the two differ in these places only, with the same three tables and four images. The README's 25 distinct links to files and headings of the repository exist; its six addresses outside it answered (200; `…/releases/latest` leads to `…/releases/tag/v0.7.0`), and so did the Docker guide's Community Applications listing and package page.
No screenshot changed. The README shows the logo and three screenshots, `ss18` and `ss19` (the desktop app's Searches and Results) and `ss14` (the web UI's guided setup, its first step); `v0.7.0` changed the words of none of these views, read in the changes from `72b4f3d` to `d3a5d87`. `ss22`, the Web interface card's, is the desktop guide's.

**D. Left as it is, and why** [V]: `docs/docker.md` and `examples/notifications/README.md` give `0.6.1` as their example of a published version for `<version>`. That is true, `0.6.1` is published and unchanged, and the instruction's scope is the README and records alone; naming `0.7.0` there, as §HC did for `0.6.1`, is owed as a one-word edit of each.
The site (`site/`) still names `v0.6.1`, one release behind since §HQ: the release procedure puts it after the README (steps 7 and 8; D87, D170).

**The negative controls** [V] (RZ01 to RZ12; each a change of one file in a copy of the repository, never committed; each ran `CampertronUnitTests`' `function.Base` and `check-docs.sh`, inside the containment, 0 packets beyond loopback and 0 DNS packets in each):

| Control | The defect | What failed |
|---|---|---|
| RZ01 | The README's removed sentence on the main branch put back | 3 failed, among them `V070ReadmeTests.TheReadme_NamesV070_OnlyAsThePublishedRelease_AndCallsNothingUnreleased` and `PublicationTests.TheReadme_NamesThePublishedReleaseAsCurrent_WithStableLinks` |
| RZ02 | The note names `0.6.1` as the current release again | 6 failed, among them `V070ReadmeTests.TheReadme_NamesV070_OnlyAsThePublishedRelease_AndCallsNothingUnreleased` and `DocumentationTests.EveryLinkAndImage_OfAUserDocument_LeadsSomewhere` |
| RZ03 | The Docker command's tag back at `0.6.1` | 5 failed, among them `V070ReadmeTests.TheReadme_NamesV070_OnlyAsThePublishedRelease_AndCallsNothingUnreleased` and `PublicationTests.TheContainerReferences_AreThePublishedPackage_WithThePublishedTagOrThePlaceholder` |
| RZ04 | The Docker command names `0.7.1`, which does not exist | 4 failed, among them `V070ReadmeTests.TheReadme_NamesV070_OnlyAsThePublishedRelease_AndCallsNothingUnreleased` and `DocumentationTests.NoUserDocument_LinksAnUnpublishedVersionsAssets` |
| RZ05 | The README says that the desktop app's web interface listens on the local network | 2 failed: `V070ReadmeTests.TheReadme_KeepsWhatPrFWrote_OfTheWebInterface_TheConsoles_TheContainerAndUnraid` and `V070GuidesTests.TheReadme_SaysTheDesktopAppRunsTheWebUI_OnThisComputerOnly_AndKeepsTheStandaloneStart` |
| RZ06 | A guide calls the web interface not yet released | 1 failed: `V070ReadmeTests.TheReadme_NamesV070_OnlyAsThePublishedRelease_AndCallsNothingUnreleased` |
| RZ07 | The current state without its statement that `site/` is one release behind and its update owed | 13 failed, among them `V070ReadmeTests.TheCurrentState_AuthorizesTheReadmesEditsAlone_AndKeepsTheSitesUpdateItsOwnApproval`; `check-docs.sh`: 1 error (`state.marker`) |
| RZ08 | The site's update no longer named as not authorized | 3 failed, among them `V070ReadmeTests.TheCurrentState_AuthorizesTheReadmesEditsAlone_AndKeepsTheSitesUpdateItsOwnApproval`; `check-docs.sh`: 1 error (`state.marker`) |
| RZ09 | The gates call the site's part done | 4 failed, among them `V070ReadmeTests.G10_IsHalfDone_InTheGates_ThePlan_TheReadinessAndTheReleaseProcedure_AsTheSiteShows` and `V070ReadinessTests.TheCandidatePlan_IsAPlan_ItsGatesTheMaintainers_ItsProcedureExact_AndAsksNoChecklist` |
| RZ10 | This record without what it says of CI #616 | 1 failed: `V070ReadmeTests.PR268sCompletion_IsRecorded_WithMasterGreenAgain_AndCI616StillAFailure` |
| RZ11 | The router offers §HS again | 25 failed, among them `V070ReadmeTests.TheLabelsAndTheRoutes_NameRecordHS_AndTheCoreKeepsItsHeadroom`; `check-docs.sh`: 1 error (`id.next-free`) |
| RZ12 | One word of a moved block changed | 2 failed: `V070ReadmeTests.TheLabelsAndTheRoutes_NameRecordHS_AndTheCoreKeepsItsHeadroom` and `V070StandInCountTests.TheCurrentState_AuthorizesTheCorrectionAlone_AndNamesTheReadmeNext` |

**The validation** [V] (Linux x64, the .NET SDK 11.0.100; tests and documents only since §HR, so the GUI and web suites, whose files and product are §HR's, were not repeated here: the pull request's CI runs them): a full Debug build of the solution with 0 errors and the 43 known warnings; `CampertronUnitTests` inside `run-contained.sh` 6,375 (6,331 passed, 44 skipped), 0 failed, 0 packets beyond loopback and 0 DNS packets, nothing left running.
With the unchanged 956 GUI and 1,011 web tests the baseline is 8,342. `check-docs.sh` 0 errors, its tests 113 passed; `test-release-policy.sh` 1,034 passed.
The new class `V070ReadmeTests` (8 tests, 15 cases; `CampertronUnitTests`, `function/Base`, read-only) checks this record, the README and the places that say what is owed. The earlier classes read the README's current release, the labels and the moved lines where they are now; the false claims `V070PublicationTests` looks for keep the site's edits and drop the README's, which are made. No test was removed, ignored or made explicit, and no pattern sees less of what is still false.

**The records** [V]: this record; `../README.md` (the label and the index); `../../current-state.md`, `../../README.md`, `../../task-routing.md`; `../../technical-debt.md` (TD-93's row: its checks); `../../v0.7.0-plan.md`, `../../v0.7.0-readiness.md`, `../../v0.7.0-candidate-testing.md` (G1 and G10) and `../../release-process.md` (step 7); `../../build-and-test.md` and `../../test-coverage.md` (the counts); `../../maintainer-procedures.md`; the policy's registrations. §HR and every earlier record stay as they were written. No decision, debt item or open question was added or closed.
The core (`../../../CLAUDE.md`, the router, `../../current-state.md`) has 86,712 characters, 86,477 before: 39,288 below the tests' cap of 126,000 and 53,288 below the policy's limit of 140,000.

**Owed** [V], each with its own approval and none begun: G10's site part, campertron.com's update for `v0.7.0` (a merge there publishes it; D87, D170); the two example versions of D. To the next record (§HT): this pull request's checks, merge, post-merge CI and cleanup. TD-79, TD-91, TD-92 and open question #68 stay open.

**The text moved from the core** (each block as it stood at `8eff86b`, unchanged):

- **The top: Last verified; `../../current-state.md`** (line 5; 203 bytes, SHA-256 `a3f1de6c6b4e57d75c78331992b836edbeb3e24b179ea08c8f05d091b9071f03`):
  > Last verified: 2026-12-15 UTC (after the correction of a GUI test, TD-93, §HR; earlier ones: §HQ back to §DE; former text: §HR). Update this file in the same pull request as any change it describes.
- **Repository: `master`; `../../current-state.md`** (line 9; 213 bytes, SHA-256 `113e1e58ab0120bffa6199e5ac1fe1abda66af19f88626ed4ad14bbae4005f55`):
  > - `master` is `v0.7.0`'s source commit `d3a5d87` (tree `6b2ce4db…`; PR #266's merge) plus its publication's records (§HQ) and a GUI test's correction (TD-93, §HR): documents and tests only. Former text: §HR.
- **Repository: the validation baseline; `../../current-state.md`** (line 12; 384 bytes, SHA-256 `f788b0cfc12c1f94521a894ba96c07d30bee9d54ffd01b73883ebd816e56f2d1`):
  > - The .NET validation baseline since §HR: 8,327 tests (6,360 unit, 956 GUI, 1,011 web; inside `.github/test-network/run-contained.sh` 50 skipped: 30 Windows-only, twenty that run only in an isolated network namespace), 0 errors and 43 warnings at 43 sites (32 identities), 1,034 release-policy cases and 113 documentation-policy tests (in CI 112 and one skipped). Former text: §HR.
- **§Changes on `master` since `v0.7.0`: the merges, README and site; `../../current-state.md`** (lines 31 to 32; 718 bytes, SHA-256 `db170acdf22cbeee66149ab39f4508ac21fd1356d985c049a85863a2d828f367`):
  > PR #267's merge and its post-merge CI #616, a failure and never rerun, are recorded in §HR; PR #268's merge is owed to the next record. The earlier ones: §GF to §HQ.
  > README and site (D87): the README, the guides and `ss22` describe `v0.7.0`'s desktop-managed web interface (§HL), but the README's note still says that it is being prepared, and the README (its current release, its Docker command) and `site/` still name `v0.6.1`, one release behind since §HQ: their edits for `v0.7.0` are owed (G10; `v0.7.0-readiness.md` §Left for after the publication), each with its own approval. The guides in `docs/` and the examples page name no version but a published one as an example (PS-17, §GD). Former text: §HQ.
- **Roadmap position: `v0.7.0`'s gates; `../../current-state.md`** (line 65; 374 bytes, SHA-256 `3c1988ffbbd811feb3b7b46322f97a5f96635f39e5393ff5ca8bf3ed7cf1a5a3`):
  >   **Its gates G1 to G9 are done** (`v0.7.0-candidate-testing.md`): its readiness (§HM), candidate #253 accepted (D200, §HN), its curated notes (D201, §HO), the pre-tag dry run #254, the tag and Release run #255, verified (§HQ). G10, the README's publication-time edits and then the site's update, is owed. TD-91, TD-92 and open question #68 are open. Former text: §HQ.
- **Roadmap position: authorized now, not authorized and what is next; `../../current-state.md`** (lines 66 to 68; 1,562 bytes, SHA-256 `0490ac859574d12b11e51b677255b952a346f0db3f03fd9fce6a53a63ca0e926`):
  > - Authorized now (the maintainer's approval, by the instruction of 2026-12-15 UTC, after Microsoft 365 Copilot's review of PR #267's report and of CI #616): TD-93's correction alone, a GUI test with its regression tests and records (§HR), its pull request and its merge; then stop for Microsoft 365 Copilot's review.
  >   Not authorized and not begun: the README's or the site's edits or a deployment (G10), a rerun, another dispatch, publication recovery, a replaced asset, a moved or recreated tag, another candidate or version, a change of the notes or the product, a workflow change, a manual Pages run, a DNS, Cloudflare or Pages setting, a change of `campertron-unraid`, its template or the listing, a resubmission, contact with Community Applications, a forum post, a hosted setting or ruleset, `v0.7.1`'s audit and an announcement. Former lines: §HQ.
  > - Next: Microsoft 365 Copilot's review of this report; then the README's publication-time edits and, after them, the site's update (G10), each with its own approval (a site merge publishes it); TD-91's and TD-92's corrections, if wanted, each with its own. The next proposed release is `v0.7.1`, more notification providers, by the maintainer's instructions: its exact scope needs its own read-only audit and the maintainer's approval, and the order after it is open question #68's; nothing later is pulled forward. The public announcement stays deferred (no version assigned, D169). Later, with its own approval: the containment for `release.yml`'s verify job, if wanted (D153 (6)). Former lines: §HQ.
- **The router's maintenance: the next labels; `../../README.md`, the router** (line 83; 462 bytes, SHA-256 `1c8013a29d48021d6aa83e0f8939a246e3db6efbd0f13fc1ccc5c0cb95e5b302`):
  > - New records take the next free label: decisions D202, technical debt TD-94, open questions #69, validation records §HS, §HT and so on (in `history/validation/hq_v0.7.0.md`, started when `hi_v0.7.0.md` neared its size recommendation; each file is listed in `history/README.md` §Validation record index; a record is historical once written), engineering rules ER-55 (add its line to `CLAUDE.md` §Invariant index and to the routing table, `task-routing.md`).

### HT. PR #269's completion, and the site's update for the published `v0.7.0` (G10's site part)

2026-12-16 UTC, by the branch `v0.7.0/website-update` (PR #270), after Microsoft 365 Copilot had reviewed and accepted the README's closeout. It records what PR #269 could not record of itself (its checks, its merge and cleanup) and the last update that `v0.7.0`'s publication left owed (§HQ): campertron.com's.
`site/index.html`, records and their tests only: no product, project, workflow, release-policy, Dockerfile, template, README, guide, example or release-notes file changed, and no image, stylesheet or other file of `site/`. `v0.7.0` is not touched; this is no release.
[V] marks what was read or run; [I] an inference.

**The approval** [V]: one pasted instruction, received on 2026-12-16 UTC, "FINAL POST-PUBLICATION WEBSITE CLOSEOUT": "Shaun authorizes this focused website update and its normal deployment by choosing to execute this prompt." "This authorization includes the existing GitHub Pages deployment triggered by the approved website changes."
Not authorized by it: a manual dispatch or a rerun, a tag, a release, a recovery, a published artifact's change, a Cloudflare, DNS, Pages or other hosted setting, Docker or Unraid work, `v0.7.1` and any later version's work.

**The starting state** [V] (2026-12-16, 01:02 UTC, before any change): `master` = `origin/master` = `614ea6d1afc50f43d78cfc9f35dde42adeb69e58`, the working tree clean, no open pull request, one worktree, the one stash of 2026-11-28 (`06ed0fa7a54985d01b54ce2f51c1926325cc41b6`).
The published `v0.7.0`, read live: release 483757107, Latest, immutable, not a draft, `prerelease: false`, its body 11,814 bytes (`667ff33d0f3cdc7aded9b8e56dd687b34fa6d6d6d49859a3573321d8594d8a99`), its 17 assets equal to §HQ's table; its tag object `e92cb0244078c26965a369cc22856ed8c0f94c6b` on `d3a5d872d368756e251253c6e960bdc53133fffb`.
GHCR's `0.7.0`, `0.7` and `latest` at `sha256:83a52c568ad840819a3ac30d4a1f6e89dd0d30b3a32af76481f7fa8299274949`, `0.6.1` and `0.6` at `sha256:61f32d4a…`, `0.6.0` at `sha256:5d5dcad2…`; 18 releases, no draft, 20 tags; `v0.6.1` (479468453) unchanged; `campertron-unraid`'s `main` at `8544b86`.

**The site before** [V] (live, the same minute; `site/` at `614ea6d`: tree `8b6b6e109f65539a2e965dbf0b276933d9a2d94b`): `https://campertron.com/` served each of the 12 files byte for byte, `index.html` 26,293 bytes, SHA-256 `df25d7212c27eed3f582b920e017fbc95ba44760551eb59adaeb2347ce853993`, naming `0.6.1` in its four places; the `http` and `www` addresses and the GitHub Pages address lead (301) to it; a missing page answers 404 with `404.html`; no cookie. The last Pages run was still #6 (49009367379, on `d0d910f`, §HE).

**A. PR #269's completion** [V]:
- **The pull request:** PR #269 (`v0.7.0/readme-closeout`, base `8eff86b`), opened on 2026-12-16 at 00:03:06 UTC: 48 files, 452 lines added and 183 removed, its commits `947646b` (the README), `06fa2a7` (the records) and the head `1b15603bfa8301994091d6e1ca9c05c76489fa25` (the tests).
- **Its checks:** CI #619 (49679687105, `pull_request`, attempt 1, 00:03:09 to 00:12:58 UTC) ran on the tested merge `fdeb854` and passed in both jobs: `Restore, build, test, vulnerability scan` (153025335393) and `Windows settings files (CM1 to CM3, CM5, CM6)` (153025335779; "Total 1986: passed 1923, failed 0").
  Its required job: `CampertronUnitTests` 6,331 passed and 44 skipped of 6,375, `CampertronGUITests` 956 of 956, `CampertronWebTests` 1,005 passed and 6 skipped of 1,011; `check-docs.sh` 0 errors, its tests 112 passed; no vulnerable package in the seven projects; its build and its suites 0 packets beyond loopback. Only CI ran for it: no Release and no Pages run.
- **The merge:** on 2026-12-16 at 00:13:33 UTC as `614ea6d1afc50f43d78cfc9f35dde42adeb69e58` (parents `8eff86b` and `1b15603`), a merge commit whose tree is the head's exactly (`e0a988af764a861c070adfa4bb2be9e76e1af734`).
- **After the merge:** CI #620 (49681352237, `push`, on `614ea6d`, attempt 1, 00:13:36 to 00:23:08 UTC) passed in both jobs (153031210527, the required one; 153031210988, Windows) with CI #619's numbers. Nothing was dispatched or rerun.
- **The cleanup:** the branch held no commit `master` lacked and was deleted locally and remotely, the references pruned; `master`, the one worktree and the stash were kept. The published `v0.7.0`, read again after the merge, was as §HQ records it: the README's closeout changed no published artifact. G10's README part is complete.

**B. The site's audit** [V] (each sentence of `site/index.html` against the published `v0.7.0`, its notes, the README and the guides). What was stale:
- the current release, `0.6.1`, in the four places D170 allows (lines 55, 57, 218 and 221);
- what `v0.7.0` made incomplete, because the desktop app can run the web UI itself (D195 to D198): the Desktop app's and the Web UI's cards (lines 89 and 94), the firewall note's sentence on the program the web UI runs in (192), the web UI's setup code and listening (206 and 207) and what monitors only while it is open (237).
Checked and kept: the title and the metadata (no version), the steps, the features, the interactive console's and Docker's cards, Beam and its evidence, the release checks' sentence (since D199 the desktop app's check also starts its web interface, checks its answers and stops it; a sign-in is still the container images' alone), the platforms, the guides' list, `404.html`, and the rules of `../../maintainer-procedures.md` §The landing page: no announcement wording, no script, no name of Unraid.
The page never links the Community Applications listing, by those rules; its Docker guide, which it links, does. Nothing was added for it.

**C. The corrections** [V] (commit `0e5588f139016636ba286f8934389681ade3b813`, `site/index.html` alone, 11 lines added and 10 removed; `site/` then tree `2e6f2912bd1fd9b4c8d6fbdbff421c3ade23d458`):
- **The current release:** the four places lead to `https://github.com/ShaunAnthonyHathaway/Campertron/releases/tag/v0.7.0`; "Campertron 0.7.0" in the hero's line, "Download Campertron 0.7.0" on both buttons; "All releases" is kept, never `/releases/latest`.
- **The Desktop app's card:** "It can run the web UI too: under Settings > System > Web interface, select Start, and your default browser opens it."
- **The Web UI's card:** "Campertron in your browser. Start it from the desktop app: it shares the app's Monitoring, and closing the app stops it. Or run it on its own, without the desktop app: CampertronConsole with --web on a computer or server that stays on, used from your home network."
- **The firewall note:** "Started on its own, the web UI runs inside CampertronConsole.exe, …; started from the desktop app, it uses CampertronGUI.exe's."
- **The web UI on your network:** "The first start gives you a one-time setup code, in its output or in the desktop app; …", "Started from the desktop app, it listens on this computer only, unless you deliberately choose Local network and one address of this computer for that start." and "Started on its own, it listens on every network interface by default, …", the password, plain HTTP and the Internet's warning as they were.
- **Good to know:** "The desktop app and the interactive console monitor only while they are open, and the web UI the desktop app runs stops with it. For monitoring around the clock, use the web UI on its own, …"
`site/index.html` is 27,016 bytes, SHA-256 `d31bf0ba5339591dac29ecc01820f9a8ea23648e35c6ad827c17572e989e84a3`, blob `b6abc8831028f50d3ddc3fb2a586e107885dae6b`. With the version and these sentences put back it is `v0.6.1`'s page byte for byte (`df25d721…`), which `WebsiteTests` checks; the 11 other files are unchanged.

**D. The links** [V]: the page's 26 addresses outside it (the two pages' 25 links and the canonical address) each answer 200 without a redirect, the seven anchors exist on GitHub's pages, and the nine links inside the page lead to its sections. The release's page is the immutable `v0.7.0`'s; the source, the issues, the license, the README and the guides, the Docker guide among them, are where they were. No address was added but the release's.

**E. The screenshots** [V]: none changed and none added. The five the page shows (`ss14`, `ss17`, `ss18`, `ss19`, `ss21`) are the README's and the guides' files byte for byte, and `v0.7.0` changed none of the views they show (§HS). `ss22`, the Web interface card's, stays the desktop guide's: the page says in one sentence what it shows.

**F. The site in a browser** [V] (the committed `site/`, served on loopback only inside `.github/test-network/run-contained.sh`; headless Chrome 158, the same driver as §HD's):
- At 320, 390, 768, 1024, 1280 and 1920 pixels in light and dark: no horizontal scrolling, nothing cut off, the seven images loaded and in proportion, no request to another host, no cookie, no console message. At 200 % zoom and with the text alone at 200 % the same.
- Each of the 173 text elements against its background at least 7:1 (the lowest 7.50 in light and 9.68 in dark). One `h1`.
- The keyboard: the skip link first, then 37 stops in the document's order, each visible when it has the focus, each with a 3-pixel ring, at 1280 and 320.
- axe-core 4.14.1 (from the npm registry, its archive's `sha512` the registry's and the earlier records'), with the tags `wcag2a` to `wcag2aaa` and `best-practice`, on both pages at 1280 and 320 in both schemes: no violation and nothing incomplete.
- The page under a project path, `/Campertron/`, loads every file; a missing page answers 404 with `404.html`.
- The containment: 0 packets beyond loopback, 0 DNS packets, no process or listening socket left. Claude looked at the changed cards and the security section at 1280 and 320: the layout, the typography and the navigation are the former ones.

**The negative controls** [V] (SW01 to SW17; each a change of one file in a copy of the repository, never committed; each ran `CampertronUnitTests`' `function.Base` and `check-docs.sh`, inside the containment, 0 packets beyond loopback and 0 DNS packets in each):

| Control | The defect | What failed |
|---|---|---|
| SW01 | The hero's current release back at `0.6.1` | 8 failed, among them `V070WebsiteTests.ThePage_KeepsTheWebUIOnItsOwn_TheConsoleAndTheContainer_AndClaimsNothingTheProductDoesNot` and `WebsiteTests.TheSite_NamesThePublishedReleaseAsCurrent_WithStableLinks` |
| SW02 | A download button leads to the moving latest release | 13 failed, among them `WebsiteTests.TheSite_NamesThePublishedReleaseAsCurrent_WithStableLinks` |
| SW03 | The version in the page's title | 11 failed, among them `WebsiteTests.TheSite_NamesTheVersionOnlyInItsCurrentReleaseLineAndDownloadButtons_AndTheUpdateChangedOnlySixSentences` |
| SW04 | The Desktop app's card without the web UI it can run | 10 failed, among them `V070WebsiteTests.ThePage_SaysTheDesktopAppRunsTheWebUI_AsTheReadmeTheGuidesAndTheNotesDo` and `WebsiteTests.TheSite_DescribesTheInteractiveConsoleTheDesktopAppTheWebUIAndDocker` |
| SW05 | The Web UI's card says that the web UI needs the desktop app | 10 failed, among them `V070WebsiteTests.ThePage_KeepsTheWebUIOnItsOwn_TheConsoleAndTheContainer_AndClaimsNothingTheProductDoesNot` and `WebsiteTests.TheSite_DescribesTheInteractiveConsoleTheDesktopAppTheWebUIAndDocker` |
| SW06 | The desktop app's web UI said to listen on the local network by itself | 11 failed, among them `V070WebsiteTests.ThePage_SaysTheDesktopAppRunsTheWebUI_AsTheReadmeTheGuidesAndTheNotesDo` and `WebsiteTests.TheSite_DescribesTheWebUIsSignInListeningAndHttpAsTheProductHasThem` |
| SW07 | The web UI on its own said to listen on this computer only by default | 10 failed, among them `V070WebsiteTests.ThePage_KeepsTheWebUIOnItsOwn_TheConsoleAndTheContainer_AndClaimsNothingTheProductDoesNot` and `WebsiteTests.TheSite_DescribesTheWebUIsSignInListeningAndHttpAsTheProductHasThem` |
| SW08 | The web UI said to ask for no password from the desktop app | 11 failed, among them `V070WebsiteTests.ThePage_SaysTheDesktopAppRunsTheWebUI_AsTheReadmeTheGuidesAndTheNotesDo` and `WebsiteTests.TheSite_DescribesTheWebUIsSignInListeningAndHttpAsTheProductHasThem` |
| SW09 | The desktop app guide's link leads to a file that does not exist | 11 failed, among them `WebsiteTests.EveryLinkOfTheSite_LeadsSomewhereApproved` |
| SW10 | A screenshot without its description | 9 failed, among them `WebsiteTests.TheSite_ShowsTheReadmesCurrentScreenshots_ByteForByte_WithTheirSizesAndDescriptions` |
| SW11 | The page announces the release and names Unraid | 13 failed, among them `WebsiteTests.TheSite_ClaimsNoSignatureNotarizationUnraidAvailabilityAnnouncementAutomaticUpdateOrInstaller` |
| SW12 | A change of the stylesheet | 2 failed, among them `WebsiteTests.TheSite_NamesTheVersionOnlyInItsCurrentReleaseLineAndDownloadButtons_AndTheUpdateChangedOnlySixSentences` |
| SW13 | The current state calls the update live before its merge | 14 failed, among them `V070WebsiteTests.TheCurrentState_NamesTheSitesUpdate_ItsDeploymentOwed_AndAuthorizesNothingElse` |
| SW14 | The gates call G10 done before the deployment | 8 failed, among them `V070WebsiteTests.G10sSitePart_IsApprovedAndMade_ItsDeploymentOwed_InTheGatesThePlanTheReadinessAndTheProcedures` |
| SW15 | This record without PR #269's branch check and the kept stash | 1 failed: `V070WebsiteTests.PR269sCompletion_IsRecorded_AndTheReadmesCloseoutChangedNoPublishedArtifact` |
| SW16 | The router offers §HT again | 26 failed, among them `V070WebsiteTests.TheLabelsAndTheRoutes_NameRecordHT_AndTheCoreKeepsItsHeadroom`; `check-docs.sh`: 1 error (`id.next-free`) |
| SW17 | One word of a moved block changed | 2 failed, among them `V070WebsiteTests.TheLabelsAndTheRoutes_NameRecordHT_AndTheCoreKeepsItsHeadroom` |

**The validation** [V] (Linux x64, the .NET SDK 11.0.100; `site/`, tests and documents only since §HS, so the GUI and web suites, whose files and product are §HR's, were not repeated here: the pull request's CI runs them): a full Debug build of the solution with 0 errors and the 43 known warnings; `CampertronUnitTests` inside `run-contained.sh` 6,391 (6,347 passed, 44 skipped), 0 failed, 0 packets beyond loopback and 0 DNS packets, nothing left running.
With the unchanged 956 GUI and 1,011 web tests the baseline is 8,358. `check-docs.sh` 0 errors, its tests 113 passed; `test-release-policy.sh` 1,034 passed.
The new class `V070WebsiteTests` (9 tests, 16 cases; `CampertronUnitTests`, `function/Base`, read-only) checks this record, the page's new sentences against the README, the guides and the published notes, and the places that say what is done and owed. `WebsiteTests` reads the page as it is now and rebuilds `v0.6.1`'s and `v0.6.0`'s from it; the classes of §HD and §HE read `v0.6.1`'s page there.
The false claims `V070PublicationTests` looks for keep the deployment, which the merge starts, and drop the page's version, which is made. No test was removed, ignored or made explicit, and no pattern sees less of what is still false.

**Unchanged and not done** [V]: the tag, the release, its notes, assets, attestations and GHCR's tags; the product, the workflows (`pages.yml` among them, its bytes pinned), the README and the guides; Cloudflare, DNS, Pages' settings and every other hosted setting; `campertron-unraid`, its template and the listing. Before this pull request's merge nothing of the site's deployment ran. Nothing was dispatched or rerun, and nothing was announced.

**The records** [V]: this record; `../README.md` (the label and the index); `../../current-state.md`, `../../README.md`, `../../task-routing.md`; `../../v0.7.0-plan.md`, `../../v0.7.0-readiness.md`, `../../v0.7.0-candidate-testing.md` (G1 and G10) and `../../release-process.md` (step 8); `../../maintainer-procedures.md` (Website sync); `../../build-and-test.md` and `../../test-coverage.md` (the counts); the policy's registrations. §HS and every earlier record stay as they were written. No decision, debt item or open question was added or closed.
The core (`../../../CLAUDE.md`, the router, `../../current-state.md`) has 86,769 characters, 86,712 before: 39,231 below the tests' cap of 126,000 and 53,231 below the policy's limit of 140,000.

**Owed** [V]: this pull request's checks, merge, post-merge CI and cleanup, with its one Pages deployment (`pages.yml`, started by the merge, never by a dispatch), its artifact's check against the merged `site/` and the live site's check against the merged tree, to the next record (§HU), with the next work and not in a pull request of their own.
Left, each only if wanted and with its own approval: the two example versions in `docs/docker.md` and `examples/notifications/README.md`, still `0.6.1`, a published version (§HS, D). TD-79, TD-91, TD-92 and open question #68 stay open.

**Limitations:** the page was checked in headless Chrome on Linux only, with no screen reader and no other browser; no person has looked at the updated page yet, as far as the records show.

**The text moved from the core** (each block as it stood at `614ea6d`, unchanged):

- **The top: Last verified; `../../current-state.md`** (line 5; 213 bytes, SHA-256 `38c5076e4bfaf0e13227b7f5ccb6c3a1eeebe1f52e21ec48669830e50af00081`):
  > Last verified: 2026-12-15 UTC (after the README's edits for the published `v0.7.0`, §HS; earlier ones: §HR back to §DE; former text: §HS). Update this file in the same pull request as any change it describes.
- **Repository: `master`; `../../current-state.md`** (line 9; 257 bytes, SHA-256 `f5272f654c8806b02ad3c7f1372c94d89dab5ccff3d20c5b45638e3aefd0cfa2`):
  > - `master` is `v0.7.0`'s source commit `d3a5d87` (tree `6b2ce4db…`; PR #266's merge) plus its publication's records (§HQ), a GUI test's correction (TD-93, §HR) and the README's publication-time edits (§HS): documents and tests only. Former text: §HS.
- **Repository: the validation baseline; `../../current-state.md`** (line 12; 384 bytes, SHA-256 `5631a670612c6bc13a5fca02f1affc2adf0b4e529b530746d0e938ab9d947e84`):
  > - The .NET validation baseline since §HS: 8,342 tests (6,375 unit, 956 GUI, 1,011 web; inside `.github/test-network/run-contained.sh` 50 skipped: 30 Windows-only, twenty that run only in an isolated network namespace), 0 errors and 43 warnings at 43 sites (32 identities), 1,034 release-policy cases and 113 documentation-policy tests (in CI 112 and one skipped). Former text: §HS.
- **§Changes on `master` since `v0.7.0`: the merges, README and site; `../../current-state.md`** (lines 32 to 33; 780 bytes, SHA-256 `c7f940b5cc0876a36ee9d52f2c3dfe47d15bbfed1235ee31c81b795dd2895245`):
  > PR #268's merge and its post-merge CI #618, with which `master` is green again, are recorded in §HS; PR #269's merge is owed to the next record. The earlier ones: §GF to §HR.
  > README and site (D87): the README, the guides and `ss22` describe `v0.7.0`'s desktop-managed web interface (§HL), and since §HS the README names the published `v0.7.0` as the current release, in its note and its Docker command, its sentence on the main branch gone. `site/` still names `v0.6.1`, one release behind since §HQ: its update for `v0.7.0` is owed (G10's site part; `v0.7.0-readiness.md` §Left for after the publication), with its own approval. The guides in `docs/` and the examples page name no version but a published one as an example (PS-17, §GD), still `0.6.1`. Former text: §HS.
- **Roadmap position: `v0.7.0`'s gates; `../../current-state.md`** (line 66; 383 bytes, SHA-256 `5d9153a5e532071fcf8c30363e6ff6f86d89719d57d45edcec50bd72fb0af31b`):
  >   **Its gates G1 to G9 are done** (`v0.7.0-candidate-testing.md`): its readiness (§HM), candidate #253 accepted (D200, §HN), its curated notes (D201, §HO), the pre-tag dry run #254, the tag and Release run #255, verified (§HQ). Of G10 the README's publication-time edits are made (§HS); the site's update is owed. TD-91, TD-92 and open question #68 are open. Former text: §HS.
- **Roadmap position: authorized now, not authorized and what is next; `../../current-state.md`** (lines 67 to 69; 1,577 bytes, SHA-256 `08ddbb829465772432a5c24f42fc3a8f6fa83e5831aaeb2e9dee169494108873`):
  > - Authorized now (the maintainer's approval, by the instruction of 2026-12-15 UTC, after Microsoft 365 Copilot's review of TD-93's correction): the README's publication-time edits for `v0.7.0` and their records alone (G10's README part, §HS), their pull request and its merge; then stop for Microsoft 365 Copilot's review.
  >   Not authorized and not begun: the site's update or a deployment (G10's site part), a rerun, another dispatch, publication recovery, a replaced asset, a moved or recreated tag, another candidate or version, a change of the notes or the product, a workflow change, a manual Pages run, a DNS, Cloudflare or Pages setting, a change of `campertron-unraid`, its template or the listing, a resubmission, contact with Community Applications, a forum post, a hosted setting or ruleset, `v0.7.1`'s audit and an announcement. Former lines: §HS.
  > - Next: Microsoft 365 Copilot's review of this report; then the site's update (G10's site part), with its own approval (a site merge publishes it), and, if wanted with it, the guides' two example versions; TD-91's and TD-92's corrections, if wanted, each with its own. The next proposed release is `v0.7.1`, more notification providers, by the maintainer's instructions: its exact scope needs its own read-only audit and the maintainer's approval, and the order after it is open question #68's; nothing later is pulled forward. The public announcement stays deferred (no version assigned, D169). Later, with its own approval: the containment for `release.yml`'s verify job, if wanted (D153 (6)). Former lines: §HS.
- **The router's maintenance: the next labels; `../../README.md`, the router** (line 83; 462 bytes, SHA-256 `48d5e774d3be4d355110f97ed972658abcacc67bae8d43d98b35ba977629d3e3`):
  > - New records take the next free label: decisions D202, technical debt TD-94, open questions #69, validation records §HT, §HU and so on (in `history/validation/hq_v0.7.0.md`, started when `hi_v0.7.0.md` neared its size recommendation; each file is listed in `history/README.md` §Validation record index; a record is historical once written), engineering rules ER-55 (add its line to `CLAUDE.md` §Invariant index and to the routing table, `task-routing.md`).

### HU. PR #270's completion, and `v0.7.1`'s decisions and plan (PR 1, D202)

2026-12-16 UTC, by the branch `v0.7.1/pr-1-decisions-and-plan` (PR #271), after Microsoft 365 Copilot had reviewed the read-only roadmap and notification audit of the same day. It records what PR #270 could not record of itself (its checks, its merge, its one Pages deployment and the cleanup), which closes `v0.7.0`, and the maintainer's decisions for `v0.7.1` with the roadmap after `v0.7.0`.
Documents and their tests only: no product, project, workflow, release-policy, Dockerfile, template, README, guide, example, release-notes or site file changed. Nothing of `v0.7.1` is implemented by it, and `v0.7.0` is not touched.
[V] marks what was read or run; [I] an inference.

**The approval** [V]: one pasted instruction, received on 2026-12-16 UTC, "CAMPERTRON v0.7.1 / PR 1: APPROVED DECISIONS AND IMPLEMENTATION PLAN": "Microsoft 365 Copilot has reviewed the completed v0.7.1 roadmap and notification architecture audit." "Shaun has approved the v0.7.1 direction and resolved the material product decisions." "You are authorized to complete PR 1 autonomously if Shaun chooses to execute this prompt." "PR 1 is documentation, decisions and tests only." "Do not begin application implementation."
Not authorized by it: PR 2 and every later pull request, any provider, delivery or application code, a workflow, Docker or Unraid change, a change of a published release, a tag, a dispatch or rerun, a candidate, a publication or its recovery, a site change, installer work or a later version's, and a hosted setting. The audit before it changed nothing in the repository; its report was given in the conversation and is not a file here.

**The starting state** [V] (2026-12-16, 11:57 UTC, before any change): `master` = `origin/master` = `7f17ec33ff226ce15f3bd56ac9182a5e531a2365`, the working tree clean, no other branch, no open pull request, one worktree, the one stash of 2026-11-28 (`06ed0fa7a54985d01b54ce2f51c1926325cc41b6`); no branch, pull request or commit of `v0.7.1`. D202 and §HU were the next free decision and record.

**A. PR #270's completion** [V]:
- **The pull request:** PR #270 (`v0.7.0/website-update`, base `614ea6d`), opened on 2026-12-16 at 02:05:42 UTC: 47 files, 631 lines added and 219 removed, its commits `0e5588f` (the site), `82f80a2` (the records) and the head `c898ea296917e53c26707048c6dd59ee2af2647a` (the tests).
- **Its checks:** CI #621 (49698453483, `pull_request`, attempt 1, 02:05:45 to 02:15:27 UTC) passed in both jobs: `Restore, build, test, vulnerability scan` (153089500484) and `Windows settings files (CM1 to CM3, CM5, CM6)` (153089500812; "Total 1986: passed 1923, failed 0").
  Its required job: `CampertronUnitTests` 6,347 passed and 44 skipped of 6,391, `CampertronGUITests` 956 of 956, `CampertronWebTests` 1,005 passed and 6 skipped of 1,011; `check-docs.sh` 0 errors, its tests 112 passed; no vulnerable package in the seven projects; its build and its suites 0 packets beyond loopback.
- **The merge:** on 2026-12-16 at 02:15:53 UTC as `7f17ec33ff226ce15f3bd56ac9182a5e531a2365` (parents `614ea6d` and `c898ea2`), a merge commit whose tree is the head's exactly (`249b921ded7abbc97828fbad3ff964558ac739ad`).
- **After the merge:** CI #622 (49699956384, `push`, on `7f17ec3`, attempt 1, 02:15:56 to 02:27:26 UTC) passed in both jobs (153094563615, the required one; 153094563211, Windows) with CI #621's numbers.
- **Its one deployment:** Pages run #7 (49699956357, `push`, attempt 1, 02:15:56 to 02:16:18 UTC), started by the merge, both jobs a success (153094563242, "Package site/"; 153094626354, "Deploy to GitHub Pages"). Its artifact, `github-pages`, 1,065,768 bytes, `sha256:842770bc8f9b0365aa78abdf1ef2b00b30333229299e7cf6ee2904d64f5ac09b`, holds the merged `site/`, its 12 files byte for byte (tree `2e6f2912bd1fd9b4c8d6fbdbff421c3ade23d458`); deployment 8587384771, 02:16:05 UTC.
- **The live site** (after the deployment): `https://campertron.com/` serves the 12 files byte for byte, `index.html` 27,016 bytes, SHA-256 `d31bf0ba5339591dac29ecc01820f9a8ea23648e35c6ad827c17572e989e84a3`; it names `0.7.0` and no other version; the `http`, `www` and GitHub Pages addresses lead (301) to it; a missing page answers 404 with `404.html`; no cookie; its 26 addresses answer; axe-core 4.14.1 in eight states (two pages, two widths, two schemes): no violation, nothing incomplete. Read again on 2026-12-16 at 12:00 UTC: `index.html`, `404.html` and `style.css` the repository's bytes.
- **The cleanup:** the branch held no commit `master` lacked and was deleted locally and remotely, the references pruned; `master`, the one worktree and the stash were kept. Nothing was dispatched or rerun.
- **The published artifacts, preserved** (read again on 2026-12-16, 11:57 to 12:00 UTC): release 483757107, Latest, immutable, not a draft, `prerelease: false`, 17 assets, its body `667ff33d0f3cdc7aded9b8e56dd687b34fa6d6d6d49859a3573321d8594d8a99`; the tag object `e92cb0244078c26965a369cc22856ed8c0f94c6b` on `d3a5d872d368756e251253c6e960bdc53133fffb`; GHCR's `0.7.0`, `0.7` and `latest` at `sha256:83a52c568ad840819a3ac30d4a1f6e89dd0d30b3a32af76481f7fa8299274949`, `0.6.1` and `0.6` at `sha256:61f32d4a…`, `0.6.0` at `sha256:5d5dcad2…`; 18 releases.
- **`v0.7.0` is closed:** its gates G1 to G10 are done, the README's and the site's publication-time edits included. The bytes of the 17 assets were not downloaded again here; §HQ compared them.

**B. The decisions** [V] (D202, its complete record in `../decision-log-d181.md`): `v0.7.1` is the shared notification infrastructure and Pushover, the only new provider; no other provider is planned; `outputTo: Notifications`; normal Pushover notifications only; the existing credential rules; `Pushover.yaml` with its name's protection; every interface, the container and Unraid; Export, Import and Beam by a versioned format; six pull requests, each with its own approval.
D202 quotes the instruction where a word decides something, and says where the plan derives a rule of its own.

**C. The roadmap, reconciled** [V] (D202; `../../roadmap-plans.md` §The order after `v0.7.0`): `v0.7.1`, `v0.8.0`, `v0.9.0`, `v0.10.0`, `v1.0.0`, `v1.1.0` unassigned, `v1.2.0` date-picker controls and potentially ConsoleCalendarGenerator, `v1.3.0` Updates and Distribution Management.
- Open question #68 is answered: its record moved unchanged to `../open-questions.md` below its answer (1,712 bytes without its heading, SHA-256 `b10edda153c58b12ab9ccdb3447b1377ca14cf14da52191dcdff32a62fa1c99e`, the same before and after).
- D129's two plans keep their scope, defaults, consent rules and dependencies; only their versions changed, and with them the version its fallback names. The policy's markers of those rules follow their sections.
- The complete records of D129 and D169 are byte for byte as they were; their index rows say what D202 changed.

**D. The plan** [V] (`../../v0.7.1-plan.md`): the decisions, the scope and its limits, what exists, the infrastructure, the provider selection's rules, Pushover, the credentials, the file and its name's protection, the interfaces, the container, the transfer format's extension, the compatibility, the tests, the six pull requests with their locks, the size and its warning, the risks, the rejected alternatives.
It marks each statement as the maintainer's decision, as verified or as a rule of its own; five of its own rules are listed for Microsoft 365 Copilot's review before PR 3.
What it corrects of the audit's report: the new value's rule. Email has no switch of its own, so the plan gives `Email.yaml` an optional `enabled` that only `outputTo: Notifications` reads, instead of letting Pushover join `outputTo: Email` and `Ntfy`: the instruction keeps the existing values' behavior, and the settings form says of `Ntfy` "with ntfy only".

**E. What an older Campertron does with the new settings** [V] (a Debug build of `7f17ec3`, whose product code equals the tag's; `CampertronConsole --monitor`, with synthetic settings in a temporary folder, inside `.github/test-network/run-contained.sh`; 0 packets beyond loopback and 0 DNS packets in each):

| The settings found | Exit code | What it said | The files it found |
|---|---|---|---|
| `General.yaml` with `outputTo: Notifications` | 1 | "General.yaml could not be read: … Requested value 'Notifications' was not found" | unchanged |
| `Email.yaml` with `enabled: true`, `outputTo: Email` | 1 | "Email.yaml could not be read: Property 'enabled' not found on type 'EmailConfig'" | unchanged |
| `Pushover.yaml`, `outputTo: Ntfy` | 1 | "Pushover.yaml could not be read: Property 'enabled' not found on type 'CampertronConfig'" (it reads the file as a search) | unchanged |

So going back to an older version is refused loudly and loses nothing, and the plan's three rollback steps are the ones those errors need. The published binaries were not run here; that they behave the same is an inference from the equal product code [I].

**The negative controls** [V] (NP01 to NP18; each a change of one file in a copy of the repository, never committed; each ran the 43 classes of `CampertronUnitTests`' `function/Base` that read the repository's documents (747 cases, all passed in the copy without a defect) and `check-docs.sh`, inside the containment, 0 packets beyond loopback and 0 DNS packets in each):

| Control | The defect | What failed |
|---|---|---|
| NP01 | D202's index row says PR 2 is begun | 1 failed, `D202_RecordsEachApprovedDecision_InTheInstructionsWords_AndIsIndexed`; `check-docs.sh` 0 errors |
| NP02 | D202 drops the instruction's "Do not introduce a new security model." | 2 failed, `D202_RecordsEachApprovedDecision_InTheInstructionsWords_AndIsIndexed`, `ThePlan_SaysWhoseEachStatementIs_AndQuotesOnlyTheInstruction`; `check-docs.sh` 0 errors |
| NP03 | The plan lets Pushover join the existing `outputTo: Email` | 1 failed, `ThePlansSelection_KeepsTheExistingValues_AndNeverMonitorsWithoutADestination`; `check-docs.sh` 0 errors |
| NP04 | The plan lets a monitoring run without a destination | 1 failed, `ThePlansSelection_KeepsTheExistingValues_AndNeverMonitorsWithoutADestination`; `check-docs.sh` 1 error (`state.marker`) |
| NP05 | The plan lets a credential fall back to the next source | 1 failed, `ThePlansCredentialsFileAndTransfer_KeepTheEstablishedRules`; `check-docs.sh` 1 error (`state.marker`) |
| NP06 | The plan replaces a search named `Pushover.yaml` | 1 failed, `ThePlansCredentialsFileAndTransfer_KeepTheEstablishedRules`; `check-docs.sh` 1 error (`state.marker`) |
| NP07 | The plan combines two pull requests | 1 failed, `ThePlansSixPullRequests_AreInOrder_EachLocked_AndNoneCombined`; `check-docs.sh` 1 error (`state.marker`) |
| NP08 | The roadmap gives `v1.1.0` work | 1 failed, `TheRoadmap_IsTheSameOrder_InThePlansFile_TheCurrentState_TheDecisionAndTheAnswer`; `check-docs.sh` 1 error (`state.marker`) |
| NP09 | The current state authorizes PR 2 | 2 failed, `TheSite_NamesV070_AndItsEarlierUpdatesAreDeployed_WithOnlyTheUnraidMilestonesRecordsAuthorized`, `TheCurrentState_NamesV071_AuthorizesPR1Alone_AndGrantsNoGatedStep`; `check-docs.sh` 1 error (`state.marker`) |
| NP10 | #68's moved record is reworded | 3 failed, `TheRoadmap_WasUnchangedByThePublication_AndQuestion68StayedOpenUntilD202`, `TD92_AndQuestion68_AreIndexedAndRecorded_AndTheScriptIsAsTD92Says`, `OpenQuestion68_IsAnswered_ItsRecordMovedUnchanged`; `check-docs.sh` 0 errors |
| NP11 | D129's historical record gets the new version numbers | 2 failed, `TheHistoricalRecords_AreNotRewritten`, `TheHistoricalDecisions_AreAsTheyWereWritten`; `check-docs.sh` 0 errors |
| NP12 | The updates' consent rule is dropped with the new number | 1 failed, `D129sRules_FollowTheirSectionsToTheNewNumbers_Unchanged`; `check-docs.sh` 1 error (`state.marker`) |
| NP13 | The product's `OutputType` gains `Notifications` | 1 failed, `NothingOfV071_IsInTheProductTheImageTheGuidesTheExamplesOrTheSite`; `check-docs.sh` 0 errors |
| NP14 | The current state plans another provider | 2 failed, `TheRoadmapAfter0_4_0_IsD169s_InOrder_WithTheAnnouncementUnassigned`, `TheRoadmap_IsTheSameOrder_InThePlansFile_TheCurrentState_TheDecisionAndTheAnswer`; `check-docs.sh` 1 error (`state.marker`) |
| NP15 | §HU gives another run for PR #270's post-merge CI | 1 failed, `PR270sCompletion_IsRecorded_WithItsOneDeployment_AndV070IsClosed`; `check-docs.sh` 0 errors |
| NP16 | A block moved to §HU is brought up to date | 1 failed, `TheLabelsAndTheRoutes_NameRecordHUAndD202_AndTheCoreKeepsItsHeadroom`; `check-docs.sh` 0 errors |
| NP17 | The router offers D202 again | 25 failed, `TheLabelsAndTheRoutes_NameRecordHUAndD202_AndTheCoreKeepsItsHeadroom` and 24 of the earlier records' tests that read the next free labels; `check-docs.sh` 1 error (`id.next-free`) |
| NP18 | `v0.7.0`'s plan calls the site's deployment owed again | 2 failed, `G10sSitePart_IsApprovedAndMade_InTheGatesThePlanTheReadinessAndTheProcedures`, `PR270sCompletion_IsRecorded_WithItsOneDeployment_AndV070IsClosed`; `check-docs.sh` 0 errors |

**The validation** [V] (Linux x64, the .NET SDK 11.0.100; documents and tests only since §HT, so the GUI and web suites, whose files and product are §HT's, were not repeated here: the pull request's CI runs them): a full Debug build of the solution with 0 errors and the 43 known warnings; `CampertronUnitTests` inside `run-contained.sh` 6,417 (6,373 passed, 44 skipped), 0 failed, 0 packets beyond loopback and 0 DNS packets, nothing left running.
With the unchanged 956 GUI and 1,011 web tests the baseline is 8,384. `check-docs.sh` 0 errors, its tests 113 passed; `test-release-policy.sh` 1,034 passed.
The new class `V071PlanTests` (17 tests, 26 cases; `CampertronUnitTests`, `function/Base`, read-only) checks this record, D202 against the instruction's words, the plan's marks, rules and locks, the roadmap's order in each place that gives it, #68's answer, the historical records' bytes, the current state, and that nothing of `v0.7.1` is in the product.
The classes that read the former state (§HQ's, §HM's, §HT's) read it in the moved text now, or say what changed; the false claims `V070PublicationTests` looks for drop the site's deployment, which happened, and gain `v0.7.1`'s implementation, which did not. No test was removed, ignored or made explicit.
Seen on the way: the checker reads a marker's text only up to the first ` | ` inside it, so a marker that quotes several cells of a table row checks the first alone. This pull request's markers are written without one; the earlier ones stay as they are.

**Unchanged and not done** [V]: every product, test-host, project, workflow, release-policy, Docker, README, guide, example, release-notes and site file; `CLAUDE.md`; the tag, the release and GHCR; `campertron-unraid`, its template and the listing; every hosted setting. No provider, setting or word of Pushover's exists in the product. Nothing was dispatched, rerun or announced, and no notification or email was sent.

**The records** [V]: this record; D202 (`../../decisions.md`, `../decision-log-d181.md`); `../../v0.7.1-plan.md` (new); `../../roadmap-plans.md`; `../../open-questions.md` and `../open-questions.md`; `../../current-state.md`, `../../README.md`, `../../task-routing.md`; `../README.md` (the labels and the indexes); `../../v0.7.0-plan.md`, `../../v0.7.0-readiness.md`, `../../v0.7.0-candidate-testing.md` (G1 and G10) and `../../release-process.md` (step 8); `../../maintainer-procedures.md`; `../../business-rules-settings.md` §28 (the providers); `../../build-and-test.md` and `../../test-coverage.md` (the counts); the policy's registrations. §HT and every earlier record stay as they were written.
The core (`../../../CLAUDE.md`, the router, `../../current-state.md`) has 88,316 characters, 86,769 before: 37,684 below the tests' cap of 126,000 and 51,684 below the policy's limit of 140,000.

**Owed** [V]: this pull request's checks, merge, post-merge CI and cleanup, to the next record (§HV), with PR 2's work and not in a pull request of their own. PR 2 starts only after Microsoft 365 Copilot's review and with its own approval.
TD-79, TD-91 and TD-92 stay open.

**Limitations:** the plan rests on the code as it is and on Pushover's public documentation as the audit read it on 2026-12-16; nothing was sent to Pushover, and no account, token or key was used. The size is an estimate. No person has reviewed the plan yet, as far as the records show.

**The text moved from the core** (each block as it stood at `7f17ec3`, unchanged):

- **The top: Last verified; ``../../current-state.md``** (line 5; 212 bytes, SHA-256 `9e6ac2ef5fba2ec9beb99bb4b47488dd0b0da54da8281921e509d732872cf440`):
  > Last verified: 2026-12-16 UTC (after the site's update for the published `v0.7.0`, §HT; earlier ones: §HS back to §DE; former text: §HT). Update this file in the same pull request as any change it describes.
- **Repository: `master`; ``../../current-state.md``** (line 9; 293 bytes, SHA-256 `3714387938101eb5a608fbd747c2ee67ba5a0541198174c2f22b0ad82eb2a1bc`):
  > - `master` is `v0.7.0`'s source commit `d3a5d87` (tree `6b2ce4db…`; PR #266's merge) plus its publication's records (§HQ), a GUI test's correction (TD-93, §HR), the README's publication-time edits (§HS) and the site's update (§HT): documents, tests and the site only. Former text: §HT.
- **Repository: the validation baseline; ``../../current-state.md``** (line 12; 384 bytes, SHA-256 `722c19d8cab9fc86d053b062390a6440d168f4e9f29946ce21dbf260f20eb044`):
  > - The .NET validation baseline since §HT: 8,358 tests (6,391 unit, 956 GUI, 1,011 web; inside `.github/test-network/run-contained.sh` 50 skipped: 30 Windows-only, twenty that run only in an isolated network namespace), 0 errors and 43 warnings at 43 sites (32 identities), 1,034 release-policy cases and 113 documentation-policy tests (in CI 112 and one skipped). Former text: §HT.
- **§Changes on `master` since `v0.7.0`: the merges, README and site; ``../../current-state.md``** (lines 33 to 34; 732 bytes, SHA-256 `c43265550ccbea6003a5d8275bf4cf665eca107497db57e5a53dfa6017708c42`):
  > PR #269's merge and its post-merge CI #620 are recorded in §HT; PR #270's merge, with its Pages deployment, is owed to the next record. The earlier ones: §GF to §HS.
  > README and site (D87): the README names the published `v0.7.0` (§HS); the guides and `ss22` describe its desktop-managed web interface (§HL). Since §HT `site/` names `v0.7.0` too, in its four places, and says that the desktop app can run the web UI, on this computer only unless its user chooses otherwise, beside the web UI on its own. Its merge deploys it (D87); the deployment's record is owed to the next record. The guides in `docs/` and the examples page name no version but a published one as an example (PS-17, §GD), still `0.6.1`. Former text: §HT.
- **Roadmap position: `v0.7.0`'s gates; ``../../current-state.md``** (line 67; 400 bytes, SHA-256 `af43c444e90ea6cc4714b1c400e22d6abdcd374584ec050f9216545a66614198`):
  >   **Its gates G1 to G9 are done** (`v0.7.0-candidate-testing.md`): its readiness (§HM), candidate #253 accepted (D200, §HN), its curated notes (D201, §HO), the pre-tag dry run #254, the tag and Release run #255, verified (§HQ). Of G10 the README's part is done (§HS); the site's is in PR #270 (§HT), its deployment's record owed. TD-91, TD-92 and open question #68 are open. Former text: §HT.
- **Roadmap position: authorized now, not authorized and what is next; ``../../current-state.md``** (lines 68 to 70; 1,544 bytes, SHA-256 `8ae0d990f3842f34a1c09bfd35345128ea2661e2c5ad21fee3b3586d1aec9543`):
  > - Authorized now (the maintainer's approval, by the instruction of 2026-12-16 UTC, after Microsoft 365 Copilot's review of the README's closeout): the site's update for the published `v0.7.0` with its records (G10's site part, §HT), its pull request and its merge, whose push deploys the site through `pages.yml`, and that deployment's check; then stop for Microsoft 365 Copilot's review.
  >   Not authorized and not begun: a rerun, another dispatch, publication recovery, a replaced asset, a moved or recreated tag, another candidate or version, a change of the notes or the product, a workflow change, a manual Pages run, another deployment or a deployment's recovery, a DNS, Cloudflare or Pages setting, a change of `campertron-unraid`, its template or the listing, a resubmission, contact with Community Applications, a forum post, a hosted setting or ruleset, `v0.7.1`'s audit and an announcement. Former lines: §HT.
  > - Next: Microsoft 365 Copilot's review of the site's report; then, if wanted, each with its own approval, the guides' two example versions and TD-91's and TD-92's corrections. The next proposed release is `v0.7.1`, more notification providers, by the maintainer's instructions: its exact scope needs its own read-only audit and the maintainer's approval, and the order after it is open question #68's; nothing later is pulled forward. The public announcement stays deferred (no version assigned, D169). Later, with its own approval: the containment for `release.yml`'s verify job, if wanted (D153 (6)). Former lines: §HT.
- **Roadmap boundaries: the order; ``../../current-state.md``** (line 134; 230 bytes, SHA-256 `b5474ba53888ca9689f377276dac5e01fb677ba8cf15996851064afafbc0743e`):
  > - The roadmap after `v0.2.0` (D76, 2026-11-22), as D169 (2026-12-05) orders it after `v0.4.0` and D184 (2026-12-08) places the Unraid milestone; each item starts only with its own approval, and previous releases stay as they are:
- **Roadmap boundaries: the announcement, after `v1.0.0` and the other notification providers; ``../../current-state.md``** (lines 142 to 143; 965 bytes, SHA-256 `9dfb8a54d55c4b77cf0d2164ab59b35ade2e07b5762ffdeff6dce332d2ae6c51`):
  >   The public announcement has no version assigned (D169): it may come with a release after `v1.0.0`, its version chosen from the evidence then, and until it the site stays unpromoted (D87) and names no version but the current published release's (D170); D93's and D103's timings of it no longer apply. This line's former text: §FN. Nothing of D103 is started. After `v1.0.0`, tentative (D129, `roadmap-plans.md`): `v1.1.0` calendar and date selection (ConsoleCalendarGenerator after its verified 2.0, else that part in `v1.2.0`), `v1.2.0` Updates and Distribution Management (checks only with consent).
  >   Other notification providers (generic webhooks, Gotify, Apprise, Discord, Telegram, Pushover and others; `v0.6.0`'s until D169): no version assigned (D169). Later, with no version assigned (D79): a built-in HTTPS server, several users, an installable web app (the desktop GUI's guided path is `v0.4.0`'s since D114). This list's former text: §EX, then §FM.
- **Roadmap boundaries: signing and notarization; ``../../current-state.md``** (line 146; 290 bytes, SHA-256 `a0fb5f3a70cc208648183cec473653eab53b9db399413ad3f9ff9da2efde15fb`):
  > - Signing and notarization are not planned for the versions up to `v0.7.0` (the README says the programs are not code-signed or notarized); `v0.8.0`'s installer investigation looks at Windows and macOS code signing and its costs (D93; `v0.7.0`'s until D169), and decides nothing by itself.
- **The authority map: the decisions; ``../../README.md`, the router`** (line 30; 370 bytes, SHA-256 `455a0701c68837c3e2072661035850ffccd6a065306052a3a964dd36ae50e99b`):
  > | Decisions and recommendations: each one's status, what changed it and its current rule | `decisions.md` (the index of D1 to D201 and R1 to R8; the complete records are historical, in `history/decision-log.md` up to D78, `history/decision-log-d79.md` from D79 to D131, `history/decision-log-d132.md` from D132 to D180 and, after them, `history/decision-log-d181.md`) |
- **The authority map: the approved later plans; ``../../README.md`, the router`** (line 39; 424 bytes, SHA-256 `b3b35ac45b7dadff26b0fe240083f068c8911a1ccfc93642c76ded70346c7ff8`):
  > | The approved later plans: `v0.6.0` Parity Sync's scope as D169 gave it (its plan: `v0.6.0-plan.md`); the Unraid Community Applications milestone, without a version, right after `v0.6.0` (D184); `v0.7.0`'s desktop-managed web interface (D144, placed by D169); `v0.8.0`'s installer update-check preference, `v1.1.0`'s calendar and date selection, `v1.2.0`'s Updates and Distribution Management (D129) | `roadmap-plans.md` |
- **The router's maintenance: the next labels; ``../../README.md`, the router`** (line 83; 462 bytes, SHA-256 `2310082e49ea2470fba5bad4aea141d0f860a6888e78f320864b111659d5d5ac`):
  > - New records take the next free label: decisions D202, technical debt TD-94, open questions #69, validation records §HU, §HV and so on (in `history/validation/hq_v0.7.0.md`, started when `hi_v0.7.0.md` neared its size recommendation; each file is listed in `history/README.md` §Validation record index; a record is historical once written), engineering rules ER-55 (add its line to `CLAUDE.md` §Invariant index and to the routing table, `task-routing.md`).
