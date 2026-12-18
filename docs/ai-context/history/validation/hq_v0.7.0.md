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

### HV. PR #271's completion, and `v0.7.1`'s PR 2: the shared notification infrastructure

2026-12-16 UTC, by the branch `v0.7.1/pr-2-shared-notification-infrastructure` (PR #272), after Microsoft 365 Copilot had reviewed and accepted PR 1. It records what PR #271 could not record of itself (its checks, its merge and the cleanup), and PR 2: the two notification providers, which the code named one by one, are one ordered list with one delivery and one bounded HTTP request.
It changes no behavior of email or ntfy and nothing a user can see, and adds nothing of Pushover's. Product code changed in `CampertronLibrary` only: no project, package, workflow, release-policy, Dockerfile, template, README, guide, example, release-notes or site file.
[V] marks what was read or run; [I] an inference.

**The approval** [V]: one pasted instruction, received on 2026-12-16 UTC, "CAMPERTRON v0.7.1 / PR 2: SHARED NOTIFICATION INFRASTRUCTURE": "Microsoft 365 Copilot has reviewed and accepted PR 1." "Shaun authorizes PR 2 by choosing to execute this prompt. Complete PR 2 autonomously. Do not begin PR 3." "PR 2 must preserve all existing behavior." "Do not implement Pushover yet. Do not introduce new user-visible functionality."
Not authorized by it: PR 3 and every later pull request, Pushover, `outputTo: Notifications`, email's own switch, transfer format 2, a change of Guided setup or of any interface, a website, installer or update change, a dispatch or rerun, a candidate, a tag, a release, a publication or its recovery, and a hosted setting. It also says that the plan's own rules are "implementation proposals", not approved product behavior; the plan says so since (`../../v0.7.1-plan.md` §Points to confirm before PR 3).

**The starting state** [V] (2026-12-16, 13:45 UTC, before any change): `master` = `origin/master` = `71a6a8c058eb5a85b9e5e745e8b082b7895dc94f`, its tree `f869b3230080444c853a9bc88d4e1a4213d7f8db`, the working tree clean, no other branch, no open pull request, one worktree, the one stash of 2026-11-28 (`06ed0fa7a54985d01b54ce2f51c1926325cc41b6`); no branch, pull request or commit of PR 2.
Release 483757107 (`v0.7.0`): Latest, immutable, not a draft, `prerelease: false`, 17 assets, its body `667ff33d0f3cdc7aded9b8e56dd687b34fa6d6d6d49859a3573321d8594d8a99`; its tag object `e92cb0244078c26965a369cc22856ed8c0f94c6b` on `d3a5d872d368756e251253c6e960bdc53133fffb`.

**A. PR #271's completion** [V]:
- **The pull request:** PR #271 (`v0.7.1/pr-1-decisions-and-plan`, base `7f17ec3`): 54 files, 1,117 lines added and 271 removed, its commits `6089825` (the documents) and the head `462bb9a6aeb4400d3601b3acd4b2627c64697503` (the tests).
- **Its checks:** CI #623 (49802824878, `pull_request`, attempt 1, 2026-12-16, 13:02:13 to 13:14:16 UTC) passed in both jobs: `Restore, build, test, vulnerability scan` (153439135288) and `Windows settings files (CM1 to CM3, CM5, CM6)` (153439134645; "Total 1986: passed 1923, failed 0").
  Its required job: `CampertronUnitTests` 6,373 passed and 44 skipped of 6,417, `CampertronGUITests` 956 of 956, `CampertronWebTests` 1,005 passed and 6 skipped of 1,011; `check-docs.sh` 0 errors, its tests 112 passed; no vulnerable package in the seven projects; its build and its suites 0 packets beyond loopback.
- **The merge:** on 2026-12-16 at 13:15:02 UTC as `71a6a8c058eb5a85b9e5e745e8b082b7895dc94f` (parents `7f17ec3` and `462bb9a`), a merge commit whose tree is the head's exactly (`f869b3230080444c853a9bc88d4e1a4213d7f8db`).
- **After the merge:** CI #624 (49805281036, `push`, on `71a6a8c`, attempt 1, 13:15:05 to 13:26:06 UTC) passed in both jobs (153447662692, the required one; 153447663711, Windows) with CI #623's numbers. No Pages run: no file of `site/` changed.
- **The cleanup:** the branch held no commit `master` lacked and was deleted locally and remotely, the references pruned; `master`, the one worktree and the stash were kept. Nothing was dispatched or rerun.

**B. The shared provider architecture** [V] (`CampertronLibrary`; `../../architecture.md` §Notification providers, ER-34):
- **`NotificationSender`** (new): one provider as the start, a check, its events and a failure's report need it, and nothing more: its names in words; whether the settings turn it on and whether `outputTo` requires it; its start's check and its secret; whether a search has something for it, its notification ready to send; the event and the line that announce it; the secrets to hide in a report and to drop after a run. Functions and words, as the code's other seams: no interface, registration, discovery, reflection or package.
- **`Notifications.Senders`**: the ordered list, email, then ntfy. Whatever was written out for each of the two goes through it now: the start's settings checks and secrets (`MonitoringService.StartRun`), what a check will send (`Planned`), the delivery (`Deliver`), a sent notification's event and its line or count (`MonitoringConsole`, `MonitoringController`), the words of a check (`Load.CheckText`, `MonitoringWording`), a report's names and the secrets it hides (`ConsoleUi`).
- **`NotificationCounts`** (new): how many notifications each provider has or has sent, never changed in place. `MonitoringEvent` and the hosts' `MonitoringControlCheck` carry it; their `Emails`, `NtfyMessages`, `EmailsSent` and `NtfySent` read it, so their readers are as they were.
- **`OutputTypes.IsMonitoring`** (new, beside the enum): whether an `outputTo` is the monitoring, which six files each compared for themselves. The plan had it in `Notifications`; the GUI suite's guard, that a settings form reaches nothing that can send, failed at once when two forms asked it there, so the question stands beside the enum and the guard stands as it was.
- **`NotificationHttp`** (new): section D.
- **Not changed:** `outputTo`'s values and their parsing, every settings file and its keys, the validation's rules and words, `MonitoringEventKind`, `NotificationProvider`, `MonitoringStartProblem`, and the settings transfer with its format 1, whose two files keep their own comparison of the two values until PR 5. Nothing is serialized that was not, and nothing differently.

**C. What stays as it was, and what shows it** [V]: no existing test of email, ntfy, the monitoring, the console, the forms, the hosts or the transfer was edited. Before any product change, 25 cases were written against `v0.7.0`'s code and committed on their own (`80650a0`, the branch's first commit); they pass unedited on the new code:

| What | What shows it |
|---|---|
| The order | `NotificationProviderCharacterizationTests`: inside a check each search's email, its announcement, its ntfy message, its announcement, then its record; the start's checks, Email.yaml, Ntfy.yaml, the password, the token, each once |
| The wire | `NtfyTransportCharacterizationTests`: ntfy's whole request byte for byte over a loopback connection, with and without a token; `NtfyPublishTests`, unchanged |
| The email | `EmailDeliveryHistoryTests`, `ResultsEmailTests`, `ResultsEmailDeliveryTests`, `SmtpPasswordEmailModeTests`, unchanged; email's own code (`CampsiteConfig`, SMTP) was not touched |
| The console, byte for byte | `ConsoleOutputGoldenTests`, `MonitoringConsoleTests`, `EmailStartTests`, `NtfyStartTests`, `ConsoleFailureTests`, unchanged; a failure's whole report, also in a host's words |
| The history | `NotificationDeliveryTests`, `NotificationHistoryTests`, `NotificationHistoryRearmTests`, `NotificationReopeningTests`, unchanged |
| The test notifications | `TestNotificationTests`, unchanged: the same transports and words |
| The interfaces | the GUI suite (956) and the web suite (1,011), unchanged |

**D. The HTTP request** [V] (`NotificationHttp.Send`): the part of `NtfyPublisher` that is not ntfy's, moved, not rewritten: a client and a handler of its own for each request, let go with it; no redirect followed, so a credential never reaches another address; no cookies; the system's certificate check; the time limit and the cancellation; a 2xx answer read up to 64 KiB and any other never read; one attempt; a failure as its kind, with the status or the exception's type name and never an address, a header, a body or an exception's message.
What is ntfy's stays in `NtfyPublisher`: the server's rule (`http` only as written), the JSON, the `Authorization` header, what each status and a body mean, and every word of its failures. Email is SMTP and has no part in it.

**E. The delivery's and the history's invariants** [V] (ER-03, ER-34, ER-36), now written once for every provider of the list:
1. One check, one search run, one result set; each search goes to each enabled provider, in the list's order.
2. One attempt: nothing is retried, and a provider that failed is not tried again in that check.
3. Providers are independent: one's failure keeps none of the others from a search.
4. A search's openings are recorded in `Camp.History` once any provider delivered them, and never when none did.
5. After the check one failure is rethrown as the same exception; several are one `NotificationException` in the list's order, whichever failed first. The run ends as before (D76's approved behavior).
6. A stop never interrupts a check that sends; every provider finishes it.
7. An email counts as delivered once its announcement went through too, an ntfy message as soon as it is sent. They differ only when the announcement itself fails, a log that can't be written for example; so since D67, kept on purpose (`DeliveredOnceAnnounced`) and pinned.

**F. The security boundaries** [V], each as it was: a secret's sources, their order and no fallback (`SmtpPassword`, `NtfyToken`, untouched); each enabled provider's secret resolved once, at the start, and never one of a provider that is off; a host's run forgets them at its end; the topic and the token only in the request, never in an address, a line or a failure; a report hides every provider's secrets; the settings forms reach nothing that sends. No new credential source, no new address, no package.

**G. Found on the way** [V]:
- **TD-94:** an ntfy server that sends its answer's head and then stalls holds a publish past `timeoutSeconds`, and a cancellation does not end it. Not a regression: the read is D67's, in every version since `v0.2.0`. PR 2 keeps it, because it changes no behavior, pins it and names it in the code; its correction is one place now and needs its own approval, best before a second provider uses the request.
- **A provider's secrets when it is off:** the start asks only an enabled provider for its secret, as before; control NS19 shows what breaks otherwise.

**H. What PR 3 finds** [V]: `NotificationSenderTests` puts a synthetic third provider in the list and runs it through the service, the console's adapter, the controller, a host's view, the report and the history without a change of any of them. What a real one still needs is in the plan (§The shared infrastructure (PR 2)). Its words for three providers ("a, b and c"; a report without "both") exist, and no user can see them until then.

**The negative controls** [V] (two sets, each a change of one file in a copy of the repository, never committed; both inside the containment, 0 packets beyond loopback and 0 DNS packets in each). NS01 to NS28 change the product; each copy was built again and ran seventeen classes (354 cases, all passed in the copy without a defect but one: the plan's line count, which this pull request corrects and the numbers below leave out). NS10 and NS19 were run again with every test named, because their failing tests each use up a wait's whole minute; NS19's second run was ended at its limit of 230 seconds:

| Control | The defect | What failed |
|---|---|---|
| NS01 | ntfy is sent before the email | 15 failed: `ACheck_SendsSearchBySearch_EmailThenNtfy_AnnouncesEachAtOnce_AndRecordsASearchAfterBoth`, `BothFailures_AreGivenEmailFirst_WhicheverFailedFirst_AndWhatWasDeliveredBeforeIsRecorded` and 4 more, in `MonitoringConsoleTests`, `NotificationDeliveryTests`, `NotificationProviderCharacterizationTests`, `NotificationSenderTests` |
| NS02 | A provider that failed is tried again for the check's next search | 19 failed: `ANtfyMessageWhoseAnnouncementFails_StaysDelivered_AndIsRecorded_ThoughNtfyFailed`, `AnEmailWhoseAnnouncementFails_IsAFailedEmail_NotRecordedAndNotTriedAgainInTheCheck` and 9 more, in `EmailDeliveryHistoryTests`, `NotificationDeliveryTests`, `NotificationProviderCharacterizationTests`, `NotificationSenderTests` |
| NS03 | One provider's failure keeps the others from a search | 16 failed: `BothFailures_AreGivenEmailFirst_WhicheverFailedFirst_AndWhatWasDeliveredBeforeIsRecorded`, `OneFailure_IsThrownAsItIs_AndTheOtherProviderFinishesTheCheck` and 2 more, in `NotificationDeliveryTests`, `NotificationProviderCharacterizationTests`, `NotificationSenderTests` |
| NS04 | A search nothing delivered is recorded | 15 failed: `ANtfyMessageWhoseAnnouncementFails_StaysDelivered_AndIsRecorded_ThoughNtfyFailed`, `AnEmailWhoseAnnouncementFails_IsAFailedEmail_NotRecordedAndNotTriedAgainInTheCheck` and 10 more, in `EmailDeliveryHistoryTests`, `MonitoringConsoleTests`, `MonitoringControllerTests`, `NotificationDeliveryTests`, `NotificationProviderCharacterizationTests`, `NotificationSenderTests` |
| NS05 | A search one provider delivered and another did not is not recorded | 19 failed: `ANtfyMessageWhoseAnnouncementFails_StaysDelivered_AndIsRecorded_ThoughNtfyFailed`, `BothFailures_AreGivenEmailFirst_WhicheverFailedFirst_AndWhatWasDeliveredBeforeIsRecorded` and 4 more, in `NotificationDeliveryTests`, `NotificationProviderCharacterizationTests`, `NotificationSenderTests` |
| NS06 | An ntfy message counts only once announced | 1 failed: `ANtfyMessageWhoseAnnouncementFails_StaysDelivered_AndIsRecorded_ThoughNtfyFailed` |
| NS07 | An email counts before it is announced | 2 failed: `AnEmailWhoseAnnouncementFails_IsAFailedEmail_NotRecordedAndNotTriedAgainInTheCheck`, `TheProviders_AreEmailThenNtfy_EachOnce_AndNoOther`, in `NotificationProviderCharacterizationTests`, `NotificationSenderTests` |
| NS08 | One provider's failure is wrapped | 23 failed: `ANtfyMessageWhoseAnnouncementFails_StaysDelivered_AndIsRecorded_ThoughNtfyFailed`, `AnEmailWhoseAnnouncementFails_IsAFailedEmail_NotRecordedAndNotTriedAgainInTheCheck` and 15 more, in `EmailDeliveryHistoryTests`, `MonitoringConsoleTests`, `MonitoringControllerTests`, `NotificationDeliveryTests`, `NotificationProviderCharacterizationTests`, `NotificationSenderTests` |
| NS09 | Two failures are reported in the other order | 12 failed: `BothFailures_AreGivenEmailFirst_WhicheverFailedFirst_AndWhatWasDeliveredBeforeIsRecorded`, `EveryCombinationOfFailures_OfThreeProviders_IsReportedInTheirOrder_AndOnlyWhatWasDeliveredIsRecorded` and 1 more, in `NotificationDeliveryTests`, `NotificationProviderCharacterizationTests`, `NotificationSenderTests` |
| NS10 | A failed notification is sent again at once | 28 failed: `ANtfyMessageWhoseAnnouncementFails_StaysDelivered_AndIsRecorded_ThoughNtfyFailed`, `AnEmailWhoseAnnouncementFails_IsAFailedEmail_NotRecordedAndNotTriedAgainInTheCheck` and 10 more, in `EmailDeliveryHistoryTests`, `MonitoringControllerTests`, `NotificationDeliveryTests`, `NotificationProviderCharacterizationTests`, `NotificationSenderTests` |
| NS11 | ntfy's token and topic are not removed from a failure's report | 4 failed: `BothFailures_AreReportedWhole_InTheConsolesWordsAndAHosts_WithoutASecret`, `AReport_NamesEachFailure_AndHidesEveryProvidersSecrets` and 2 more, in `NotificationProviderCharacterizationTests`, `NotificationSenderTests`, `NtfyStartTests` |
| NS12 | A redirect is followed | 3 failed: `TheHandler_FollowsNoRedirect_KeepsNoCookie_AndLeavesTheCertificateCheckToTheSystem` and 2 more, in `NotificationHttpTests`, `NtfyPublishTests` |
| NS13 | Cookies are kept | 2 failed: `TheHandler_FollowsNoRedirect_KeepsNoCookie_AndLeavesTheCertificateCheckToTheSystem` and 1 more, in `NotificationHttpTests`, `NtfyPublishTests` |
| NS14 | The body of a refusal is read | 26 failed: `AnAnswerThatIsNoSuccess_IsNeverRead`, `AnAnswer_IsItsStatus_AndItsBodyOnlyForA2xx` and 4 more, in `NotificationHttpTests`, `NtfyPublishTests`, `NtfyTransportCharacterizationTests`, `TestNotificationTests` |
| NS15 | An answer over the limit is cut instead of refused | 2 failed: `AnAnswerOf64KiB_IsRead_AndOneByteMoreIsRefused_WithItsStatus`, `AnAnswerOverTheLimit_IsRefused_WithItsStatus`, in `NotificationHttpTests`, `NtfyTransportCharacterizationTests` |
| NS16 | The time limit is not the one given | 2 failed: `ATimeout_EndsThePublish_WithinTimeoutSeconds`, `OverRealHttp_ARefusedConnectionAndASilentServer_AreBounded` |
| NS17 | A cancellation does not reach the request | 2 failed: `TheTimeLimit_AndACancellation_EndARequestWithoutAnAnswer_AndAreToldApart` and 1 more, in `NotificationHttpTests`, `NtfyPublishTests` |
| NS18 | A failure carries the exception's own message | 3 failed: `ABodyThatBreaksOff_IsAFailureOfItsKind_AndEverythingIsLetGo`, `EveryFailure_IsItsKindAlone` and 1 more, in `NotificationHttpTests`, `NtfyPublishTests`, `NtfyTransportCharacterizationTests` |
| NS19 | The start resolves the secret of a provider that is off | 28 failed of the 217 that ran before the run was ended at its limit: `ABackupThatHoldsAReplacedTopic_IsNeverReadByTheMonitoringsStart`, `ABlockedCheck_EndsTheRun_HoldsTheHostsSearches_AndStartWaitsForTheHold` and 19 more, in `EmailStartTests`, `MonitoringControllerTests`, `NtfyStartTests` |
| NS20 | OutputTo: Ntfy starts with ntfy off | 3 failed: `NtfyModeWithoutNtfy_HasNoProvider_AndStops` |
| NS21 | The console does not say what was sent | 7 failed: `AThirdProvider_HasItsTurnLast_AndIsAnnouncedCountedAndRecorded_ByTheListAlone` and 6 more, in `EmailDeliveryHistoryTests`, `MonitoringConsoleTests`, `NotificationDeliveryTests`, `NotificationSenderTests` |
| NS22 | The check's line lists the providers with a comma | 25 failed: `BothFailures_AreReportedWhole_InTheConsolesWordsAndAHosts_WithoutASecret`, `EachOutput_SendsWithItsProvidersOnly_AndSaysWhich` and 15 more, in `MonitoringConsoleTests`, `NotificationDeliveryTests`, `NotificationProviderCharacterizationTests`, `NotificationSenderTests`, `NtfyStartTests` |
| NS23 | Three failures are said as "both" | 3 failed: `AReport_NamesEachFailure_AndHidesEveryProvidersSecrets`, `EveryCombinationOfFailures_OfThreeProviders_IsReportedInTheirOrder_AndOnlyWhatWasDeliveredIsRecorded` |
| NS24 | A host keeps the secrets after the run | 1 failed: `TheController_CountsWhatEachProviderSent_AndForgetsEachOnesSecretsAtTheEnd` |
| NS25 | A form has its own copy of the monitoring question | 1 failed: `OnePlace_SaysWhichOutputsMonitor` |
| NS26 | `OutputType` gains `Notifications` | 3 failed: `TheProviders_AreEmailThenNtfy_EachOnce_AndNoOther` and 2 more, in `?`, `NotificationHistoryTests`, `NotificationSenderTests` |
| NS27 | Every sent notification is announced as an email | 9 failed: `ACheck_SendsSearchBySearch_EmailThenNtfy_AnnouncesEachAtOnce_AndRecordsASearchAfterBoth`, `ANtfyMessageWhoseAnnouncementFails_StaysDelivered_AndIsRecorded_ThoughNtfyFailed` and 6 more, in `MonitoringConsoleTests`, `NotificationDeliveryTests`, `NotificationProviderCharacterizationTests`, `NotificationSenderTests` |
| NS28 | A host's view knows only email's and ntfy's planned notifications | 1 failed: `AThirdProvider_IsOnTheHostsView_PlannedAndSent` |

The GUI suite's guard was seen on the way to this code, not in a copy: with two settings forms asking `Notifications`, `SettingsEditorTests.EditingSettings_StartsNoSearchRefreshOrEmail_AndTouchesNoOtherFile` failed; nothing else of the 956 did.
NV01 to NV12 change a document; each ran the classes of `CampertronUnitTests`' `function/Base` that read the repository's documents (757 cases) and `check-docs.sh`. NV01 to NV10 ran before this table was written, so its own check failed in each of them; that failure is left out below:

| Control | The defect | What failed |
|---|---|---|
| NV01 | The current state authorizes PR 3 | 1 failed: `TheCurrentState_AuthorizesPR2Alone_AndGrantsNoGatedStep`; `check-docs.sh` 1 error (`state.marker`) |
| NV02 | The current state claims Pushover | 2 failed: `TheCurrentState_AuthorizesPR2Alone_AndGrantsNoGatedStep`, `TheRoadmap_IsTheSameOrder_InThePlansFile_TheCurrentState_TheDecisionAndTheAnswer`; `check-docs.sh` 1 error (`state.marker`) |
| NV03 | The plan calls its proposals approved | 1 failed: `ThePlan_SaysWhatPR2Made_AndWhatIsOnlyProposed`; `check-docs.sh` 1 error (`state.marker`) |
| NV04 | The plan puts Pushover on PR 2's infrastructure | 1 failed: `ThePlan_SaysWhatPR2Made_AndWhatIsOnlyProposed` |
| NV05 | TD-94 is called resolved | 1 failed: `TD94_IsOpen_IndexedAndRecorded_AndNamedWhereItIs` |
| NV06 | §HV gives another run for PR #271's post-merge CI | 1 failed: `PR271sCompletion_IsRecorded` |
| NV07 | A block moved to §HV is brought up to date | 2 failed: `TheLabelsAndTheRoutes_NameRecordHVAndTD94_AndTheCoreKeepsItsHeadroom`, `TheCurrentState_NamedV071_AuthorizedPR1Alone_AndGrantedNoGatedStep` |
| NV08 | A characterization test is edited after the change | 1 failed: `WhatWasCharacterizedBefore_IsStillExpected` |
| NV09 | The router offers TD-94 again | 27 failed: `D188_IsRecordedIndexedAndRouted_AndAmendsD148D154AndD187WithoutRewritingThem`, `TheCurrentState_AuthorizedTheMaintenanceAlone_NamedG7Next_UntilHQ_AndTheMovedTextIsKept` and 25 more; `check-docs.sh` 1 error (`id.next-free`) |
| NV10 | The architecture names a third provider | 1 failed: `WhatTheRecordAndTheRulesName_IsTheCodes` |
| NV11 | ER-34 allows a provider registered at run time | 1 failed: `WhatTheRecordAndTheRulesName_IsTheCodes`; `check-docs.sh` 1 error (`state.marker`) |
| NV12 | §HV calls the plan's proposals approved | 1 failed: `RecordHV_FollowsHU_NamesItsApprovalAndItsLimits_AndHasNoPlaceholderOrPrivateValue` |

**The validation** [V] (Linux x64, the .NET SDK 11.0.100; every runtime run inside `.github/test-network/run-contained.sh`, each with a data folder of its own): clean Debug and Release builds with 0 errors and the same 43 warnings as a build of `71a6a8c` (32 identities, compared one by one; none in a new file); `CampertronUnitTests` 6,496 (6,452 passed, 44 skipped), `CampertronGUITests` 956 of 956, `CampertronWebTests` 1,011 (1,005 passed, 6 skipped), 0 failed, in both configurations; 0 packets beyond loopback and 0 DNS packets, nothing left running.
The baseline is 8,463. `check-docs.sh` 0 errors, its tests 113 passed; `test-release-policy.sh` 1,034 passed. No email and no notification was sent: each send of the tests is a recorder's, a loopback SMTP stand-in's or a loopback HTTP server's.
New tests: `NotificationProviderCharacterizationTests` (9 tests, 14 cases), `NtfyTransportCharacterizationTests` (6, 11), `NotificationSenderTests` (13, 31), `NotificationHttpTests` (5, 13), and `V071InfrastructureTests` (9 tests, 10 cases; this record, the plan, the labels and what the code must not have). The only existing tests edited are those that read the records: `V071PlanTests` (the plan's facts, the current state in §HV's moved text) and the classes that name the next free labels. No test was removed, ignored or made explicit.

**The size** [V]: 440 product lines added and 236 removed, in 17 files of `CampertronLibrary`, two of them new; far below the plan's warning (2,000 for a pull request).

**Unchanged and not done** [V]: `CampertronConsole`, `CampertronGUI` and `CampertronWeb`; every project and package file; the workflows, the release policy, the Dockerfiles and the container; `campertron-unraid`, its template and the listing; the settings transfer and Beam; the README, the guides, the examples, the release notes and the site; the tag, the release and GHCR; every hosted setting. Nothing was dispatched, rerun or announced, no real settings or credentials were read, and no outside notification service was contacted.

**The records** [V]: this record; `../../v0.7.1-plan.md` (PR 2 made; its proposals named as such; what PR 3 finds); `../../current-state.md`, `../../README.md`, `../../task-routing.md`, `../README.md`; `../../../CLAUDE.md` (ER-34's line) and `../../engineering-rules.md` (ER-34, ER-36); `../../business-rules-settings.md` §28, `../../architecture.md`, `../../repository-map.md`, `../../feature-inventory.md`; `../../technical-debt.md` (TD-94); `../../decisions.md` (D202's status; its record unchanged); `../../build-and-test.md`, `../../test-coverage.md`; `../../maintainer-procedures.md`; the policy's registrations. No decision was made and no rule number taken. §HU and every earlier record stay as they were written.
The core (`../../../CLAUDE.md`, the router, `../../current-state.md`) has 89,503 characters, 88,316 before: 36,497 below the tests' cap of 126,000 and 50,497 below the policy's limit of 140,000.

**Owed** [V]: this pull request's checks, merge, post-merge CI and cleanup, to the next record (§HW), with PR 3's work and not in a pull request of their own. PR 3 starts only after Microsoft 365 Copilot's review and with its own approval. TD-79, TD-91, TD-92 and TD-94 are open.

**Limitations:** Linux x64 only, synthetic settings and openings, recorders and loopback stand-ins; the Windows job runs the monitoring's, ntfy's settings' and the password's classes natively, and not the four new ones. No real server, account or person's test was part of it. That every caller is unchanged rests on the suites and the byte comparisons above, not on a run of the published binaries.

**The text moved from the core** (each block as it stood at `71a6a8c`, unchanged):

- **The top: Last verified; ``../../current-state.md``** (line 5; 207 bytes, SHA-256 `647b115c27f24c11e2a5a5d761a7e40634f34462fa897dda2a5ba2bb190a6529`):
  > Last verified: 2026-12-16 UTC (after `v0.7.1`'s PR 1, its decisions and plan, §HU; earlier ones: §HT back to §DE; former text: §HU). Update this file in the same pull request as any change it describes.
- **Repository: `master`; ``../../current-state.md``** (line 9; 331 bytes, SHA-256 `87ce73cba5530320871965ec2302f5448fea7284c236567c5b844728e5f5b1b7`):
  > - `master` is `v0.7.0`'s source commit `d3a5d87` (tree `6b2ce4db…`; PR #266's merge) plus its publication's records (§HQ), a GUI test's correction (TD-93, §HR), the README's publication-time edits (§HS), the site's update (§HT) and `v0.7.1`'s decisions and plan (§HU): documents, tests and the site only. Former text: §HU.
- **Repository: the validation baseline; ``../../current-state.md``** (line 12; 384 bytes, SHA-256 `ab1b56ba197ee410ef2c8f07b28f88102af16ffdec4e99e6d11d6cbdfe3a10ed`):
  > - The .NET validation baseline since §HU: 8,384 tests (6,417 unit, 956 GUI, 1,011 web; inside `.github/test-network/run-contained.sh` 50 skipped: 30 Windows-only, twenty that run only in an isolated network namespace), 0 errors and 43 warnings at 43 sites (32 identities), 1,034 release-policy cases and 113 documentation-policy tests (in CI 112 and one skipped). Former text: §HU.
- **§Changes on `master` since `v0.7.0`: the merges; ``../../current-state.md``** (line 34; 164 bytes, SHA-256 `ee2611e5179088cc6a0c94dcb4fac3d78d23dfc4b32b6043246be8e1209bd77f`):
  > PR #270's merge, its post-merge CI #622 and the site's deployment are recorded in §HU; PR #271's merge is owed to the next record. The earlier ones: §GF to §HT.
- **Roadmap position: `v0.7.1`; ``../../current-state.md``** (line 69; 508 bytes, SHA-256 `652106715c06a9586fbc149d9efcd7c65684578e57b25fc83a49da33b3c7e7a2`):
  > - **`v0.7.1`, the shared notification infrastructure and Pushover, is next** (D202, 2026-12-16, §HU; `v0.7.1-plan.md`): one small shared infrastructure for email, ntfy and Pushover, the only new provider; `outputTo: Notifications`; `Pushover.yaml`; the existing credential rules; every interface and the container; Export, Import and Beam by a versioned format. Six pull requests in order, each with its own approval; PR 1, the decisions, the plan and the records, is PR #271. Nothing of it is implemented.
- **Roadmap position: authorized now, not authorized and what is next; ``../../current-state.md``** (lines 70 to 72; 1,514 bytes, SHA-256 `b2e7fa6ca6144dbe68259691515ce87bcf8f98227915eacfbfdab8699bc165cb`):
  > - Authorized now (the maintainer's approval, by the instruction of 2026-12-16 UTC, after Microsoft 365 Copilot's review of the read-only audit): `v0.7.1`'s PR 1, its decisions, the roadmap's reconciliation, its plan and their records (D202, §HU), its pull request and its merge; then stop for Microsoft 365 Copilot's review.
  >   Not authorized and not begun: `v0.7.1`'s PR 2 and every later one, any product code, a rerun, another dispatch, publication recovery, a replaced asset, a moved or recreated tag, a candidate, another version, a change of published notes, a workflow change, a site change, a manual Pages run, a deployment's recovery, a DNS, Cloudflare or Pages setting, a change of the container, of `campertron-unraid`, its template or the listing, a resubmission, contact with Community Applications, a forum post, a hosted setting or ruleset, installer work, any later version's work and an announcement. Former lines: §HU.
  > - Next: Microsoft 365 Copilot's review of PR 1's report and of the plan (`v0.7.1-plan.md` §Points to confirm before PR 3), then the maintainer's approval of PR 2, the shared infrastructure. If wanted, each with its own approval: the guides' two example versions and TD-91's and TD-92's corrections. What follows `v0.7.1` is §Roadmap boundaries' (D202); nothing later is pulled forward. The public announcement stays deferred (no version assigned, D169). Later, with its own approval: the containment for `release.yml`'s verify job, if wanted (D153 (6)). Former lines: §HU.
- **Roadmap boundaries: `v0.7.1`; ``../../current-state.md``** (line 141; 326 bytes, SHA-256 `38eb6764d91ae775533bcd36348762d071ec82207020c00b6c8c028d5b131dd4`):
  >   `v0.7.1` Shared notification infrastructure and Pushover (D202, 2026-12-16, §HU; `v0.7.1-plan.md`): email, ntfy and Pushover, the only new provider, on one small shared infrastructure, in every interface, the container, Export, Import and Beam. Its decisions are made and its plan is written; nothing of it is implemented.
- **The authority map: the technical debt; ``../../README.md`, the router`** (line 31; 227 bytes, SHA-256 `4fb9267bb4635a0d586aa0450ef293d3296facca131bcee90f37345fd8fde3d8`):
  > | Technical debt: one effective disposition per item, the records of the open items | `technical-debt.md` (TD-01 to TD-93; the resolved items and the earlier disposition layers are historical, in `history/technical-debt.md`) |
- **The authority map: `v0.7.1`; ``../../README.md`, the router`** (line 43; 343 bytes, SHA-256 `a23e2f5899963a43a8b680f0570cb01042029b58736e8fb547d55d947d6a2ccb`):
  > | `v0.7.1`, the shared notification infrastructure and Pushover (D202; PR 1, records only): the approved decisions, the scope, the provider selection's rules, the credentials, the interfaces, the transfer format's extension, the tests, the six pull requests, the risks and the points to confirm; its evidence: record §HU | `v0.7.1-plan.md` |
- **The router's maintenance: the next labels; ``../../README.md`, the router`** (line 84; 462 bytes, SHA-256 `b98fd20f47e5330e7e8f817e810c48f409e6c9b31b0dbbd82328b3f82beae2aa`):
  > - New records take the next free label: decisions D203, technical debt TD-94, open questions #69, validation records §HV, §HW and so on (in `history/validation/hq_v0.7.0.md`, started when `hi_v0.7.0.md` neared its size recommendation; each file is listed in `history/README.md` §Validation record index; a record is historical once written), engineering rules ER-55 (add its line to `CLAUDE.md` §Invariant index and to the routing table, `task-routing.md`).

### HW. PR #272's completion, its failed post-merge CI #626, and the correction of the web test that failed (TD-95)

2026-12-16 UTC, by the branch `tests/td95-transfer-focus-wait` (PR #273), after Microsoft 365 Copilot had reviewed and accepted PR #272. It records what PR #272 could not record of itself (its checks, its merge and cleanup), the failure of `master`'s CI after it, its cause and its correction.
A web test, its regression test, documents and their tests only: no product, project, workflow, release-policy, Dockerfile, template, README, guide, site or release-notes file changed, so no Release dry run and no Pages run starts for it. `v0.7.0` is not touched; this is no release.
[V] marks what was read or run; [I] an inference.

**The approval** [V]: one pasted instruction of 2026-12-16 UTC, "POST-PR-2 WEB TEST RELIABILITY CORRECTION": "The shared notification infrastructure is accepted." "Shaun authorizes this focused correction by choosing to execute this prompt." "Implement the smallest deterministic test fix." "Do not begin PR 3." "Do not fix TD-94 in this PR."

**PR #272's checks and merge** [V]: PR #272 (branch `v0.7.1/pr-2-shared-notification-infrastructure`, base `71a6a8c058eb5a85b9e5e745e8b082b7895dc94f`, opened on 2026-12-16 at 15:35:32 UTC; 72 files, 2,116 lines added and 434 removed) had four commits: `80650a0` (the characterization tests), `0285102` (the library), `6f13a8f` (the documents) and the head `afcd4b14274b8c0989f45670132d92e13579e7d4` (the records' tests).
CI #625 (49834693960, `pull_request`, attempt 1, 15:35:37 to 15:47:09 UTC) passed in both jobs: `Restore, build, test, vulnerability scan` (153551781756) and `Windows settings files (CM1 to CM3, CM5, CM6)` (153551782521; "Total 1986: passed 1923, failed 0").
Its required job: `CampertronUnitTests` 6,452 passed and 44 skipped of 6,496, `CampertronGUITests` 956 of 956, `CampertronWebTests` 1,005 passed and 6 skipped of 1,011; `check-docs.sh` 0 errors, its tests 112 passed; no vulnerable package. Its build and its suites made 0 packets beyond loopback and 0 DNS packets.
Release dry run #256 (49834693801, `pull_request`, attempt 1, 15:35:37 to 16:00:51 UTC), which the library's change started by itself, passed: 28 jobs, the native smoke tests among them, its two publishing jobs skipped. Nothing was dispatched or rerun.
It was merged on 2026-12-16 at 16:01:26 UTC as `782fc5d2616964a887d3f3415554706b734fa4a8` (parents `71a6a8c` and `afcd4b1`), a merge commit whose tree is the head's exactly (`091c8c26c01ba62404e12c22c3d9960a2245e319`). No Pages run followed.
Its branch held no commit `master` lacked and was deleted locally and remotely, and the references pruned; the one stash of 2026-11-28 (`06ed0fa7a54985d01b54ce2f51c1926325cc41b6`) was kept.

**Post-merge CI #626 failed** [V]: run 49840402984 (`push`, on `782fc5d`, attempt 1, 16:01:30 to 16:12:15 UTC). Its Windows job (153572149745) passed; its required job (153572150405) failed in one of the 1,011 web tests: `TransferBrowserTests.TheTransferPage_FitsNarrowAndWide_AndALongListAndPreviewScroll(1280,800)`: "Apply is reached by scrolling, never cut off", "Expected: True", "But was: False".
Everything else passed: the unit suite (6,452 of 6,496, 44 skipped), the GUI suite (956 of 956), the other web tests (1,004 passed, 6 skipped), `check-docs.sh`, the containment (0 packets beyond loopback, 0 DNS packets). The vulnerability scan, the job's last step, did not run after the failure; CI #625 had run it on the same tree. CI #626 stays a failure: it was never rerun.
The same case had failed once before, in Release dry run #184 (`eu_v0.4.0.md` §EV), which recorded it as an intermittent failure and asked that a recurrence stop the work before a rerun or a change. It did.

**The cause** [V by the source and by the controlled runs]: the test's own order. Each step of the transfer page marks its heading with `autofocus`. Chrome applies that after the load, on a task of its own, and brings the focused heading into view. The test waited for the load only, then scrolled to Apply and looked; a focus that came after the scroll took the page back to its top, with Apply far below the window.
The class's other steps have waited for that focus since `c57a725` (CI #421, §EK); this step scrolled without it. [I] That this order is what CI #626 met is an inference: its message is the controlled runs', but the moment itself was not observed there. For Release dry run #184 it is likely too, and not proven.
No product defect: the page puts its focus where it should, and a person scrolls after that. PR #272 changed neither the page nor the test. Not TD-79 (no build node was involved), nor TD-93's cause.

**The correction** [V] (TD-95): the test waits until the page's heading has the focus, with the class's own `Focused` (bounded, as every wait of the class), and then scrolls: one line. No assertion is gone or weaker, no limit is wider, and nothing sleeps, tries again or is skipped; no product file changed.
The browser tests of the live pages also scroll, but each gives an element the focus in the same step, and by HTML's own rule a page whose focus is already placed skips a pending `autofocus`; `ParitySyncNarrowBrowserTests` moves by Tab only. No other web test scrolls (searched in the source), so none has this fault.

**The regression test** [V] (`CampertronWebTests/TransferBrowserTests.cs`: one new test, two cases): `TheTransferPage_ReachesApply_HoweverLateThePagesOwnFocusComes` runs the layout test's own steps at both widths with the preview's focus held back. The heading gets it only when the test asks where the focus is, or right after a scroll that did not ask.
So the former order fails every time and the corrected one passes every time; the hold ends by an event, never by a time. The test also checks that it was held, and by what it was released.

**A scroll a person can't make** [V]: while the controls were run, the layout test passed on a page whose scrolling was turned off for people (`overflow: clip`, TF05), because a script can still scroll such a page. The test had that gap from its beginning. It now also asks that neither the page nor its body hides what overflows; with it TF05 and TF11 fail.

**The controlled reproduction** [V] (a copy of the repository at `782fc5d`, outside it; each run inside `.github/test-network/run-contained.sh`; ten runs of both widths each):
- Chrome's own focus, nothing held: with the test's scroll made at the page's load, before that focus, 20 of 20 cases failed with CI #626's message; with the same scroll made once the focus was there, 20 of 20 passed.
- The focus held back as in the regression test: with the former order 20 of 20 cases failed with the same message; with the corrected one 40 of 40 passed, the layout test's and the regression test's.
- Nothing forced: the test as it stood at `782fc5d` passed 25 of 25 runs on two processors, 50 cases; the race did not show itself there. The corrected class passed 25 of 25 runs under the same limit, 150 cases. A number of passing runs proves nothing here; the order and the held test do.

**The negative controls** [V] (TF01 to TF12 and TG01 to TG11; each a change of one file in a copy, never committed; the TF controls ran the class `TransferBrowserTests`, six cases, rebuilt each time; the TG controls `CampertronUnitTests`' record classes, and `check-docs.sh`; inside the containment, 0 packets beyond loopback and 0 DNS packets in each):

| Control | The defect | What failed |
|---|---|---|
| TF01 | the former order: the scroll without the wait | 2 failed: the regression test, both widths ("Apply is reached by scrolling, never cut off") |
| TF02 | a sleep of one second in place of the wait | 2 failed: the regression test, both widths, with the same message |
| TF03 | the preview's heading doesn't take the focus | 6 failed: every case ("the focus where the page puts it: step-heading") |
| TF04 | another element of the preview takes it, the confirmation's box | 6 failed: every case, with the same message |
| TF05 | the page's scrolling turned off for people (`html`: `overflow: clip`) | 4 failed: the layout and regression tests ("a person can scroll it too"); none before the assertion was added |
| TF06 | Apply placed above the window, where no scroll reaches it | 4 failed: both tests, both widths ("Apply is reached by scrolling, never cut off") |
| TF07 | Apply taller than the window, so cut off | 4 failed: the same, with the same message |
| TF08 | the page wider than a narrow window | 2 failed: both tests at 320 pixels ("the start: nothing sideways") |
| TF09 | the page wider than a wide window | 4 failed: both tests, both widths ("the start: nothing sideways") |
| TF10 | the regression test's hold broken, so nothing is held | 2 failed: the regression test, both widths ("a held focus came before the scroll, because the test asked for it") |
| TF11 | the body as high as the window and its overflow hidden | 4 failed: both tests, both widths ("a person can scroll it too") |
| TF12 | the page's content cut off after the first part | 4 failed: both tests, both widths ("the long preview scrolls with the page") |
| TG01 | CI #626's failure told as green in the current state | 1 failed: `PR272sCompletion_IsRecorded_WithCI626_AFailureNeverRerun`; `check-docs.sh` 1 error (`state.marker`) |
| TG02 | CI #626 told as rerun and passed in the debt index | 1 failed: `TD95_IsResolved_IndexedAndRecorded_AndTD94StaysOpen` |
| TG03 | TD-94 called resolved in the debt index | 2 failed: the test of TG02 and `V071InfrastructureTests.TD94_IsOpen_IndexedAndRecorded_AndNamedWhereItIs` |
| TG04 | the inference about CI #626 told as a fact in this record | 1 failed: `TheCause_IsProvenInACopy_AndCI626sOwnMomentIsCalledAnInference` |
| TG05 | `v0.7.1`'s PR 3 no longer named as not authorized | 2 failed: `TheCurrentState_AuthorizesTheCorrectionAlone_AndGrantsNoGatedStep` and one of `PublicationTests`; `check-docs.sh` 1 error (`state.marker`) |
| TG06 | the router offers §HW and TD-95 again | 29 failed: the tests of the labels in the record classes; `check-docs.sh` 2 errors (`id.next-free`) |
| TG07 | one number of a moved block changed | 2 failed: `TheLabelsAndTheRoutes_NameRecordHWAndTD95_AndTheMovedTextIsKept` (the block's SHA-256) and one of `V071InfrastructureTests` |
| TG08 | the wait taken out of the web test's source | 1 failed: `TheLayoutTest_WaitsForThePagesFocus_AndOnlyThenScrolls_AndNothingSleepsRetriesOrIsSkipped` |
| TG09 | a sleep of one second in its place | 1 failed: the same test |
| TG10 | the assertion that Apply is in view weakened | 1 failed: `TheLayoutTest_KeepsItsAssertions`, that assertion's case |
| TG11 | the layout test tried up to three times (`Retry`) | 1 failed: the test of TG08 |

**The validation** [V] (Linux x64, the .NET SDK 11.0.100, Chrome 158): clean Debug and Release builds with 0 errors and the same 43 warnings; the three suites inside `run-contained.sh` in both configurations: 6,510 unit (6,466 passed, 44 skipped), 956 GUI (all passed) and 1,013 web (1,007 passed, 6 skipped), 8,479 in all, 0 failed; 0 packets beyond loopback and 0 DNS packets in each, nothing left running.
`check-docs.sh` 0 errors, its tests 113 passed; `test-release-policy.sh` 1,034 passed; `run-contained.sh --self-test` passed. The release policy's first full run failed in one case: the new record class had "Transfer" in its name, and the policy asks that every such class be in the Windows job's list. The class, which tests no transfer, was renamed; the policy and the workflow stayed as they are, and the policy's suite and the unit suite were run again, with the results above. No live service was contacted and no email or notification was sent.
The new class `V071PageFocusTests` (8 tests, 14 cases; `CampertronUnitTests`, `function/Base`, read-only) checks this record, TD-95 and, in the test's source, the order, the hold and the assertions. The earlier record classes read the next labels and the moved lines where they are now; no test was removed, ignored or made explicit.

**TD-94, outside this correction** [V]: an ntfy answer that stalls after its head still holds a publish past `timeoutSeconds`, and a cancellation does not end it. The instruction keeps it out of this pull request: `NotificationHttp`, ntfy's delivery and its tests are as they were, and TD-94 stays open, waiting for its own investigation and approval.

**`v0.7.0`** [V]: read again on 2026-12-16 before this work: release 483757107 is Latest, immutable and not a draft, with its 17 assets; the tag object is `e92cb0244078c26965a369cc22856ed8c0f94c6b` on `d3a5d87`. As §HQ records them.

**The records** [V]: this record; `../README.md` (the label and the index); `../technical-debt.md` (TD-95's record) and `../../technical-debt.md` (its index row); `../../current-state.md`, `../../README.md`, `../../task-routing.md`; `../../v0.7.1-plan.md` (where it stands); `../../build-and-test.md` and `../../test-coverage.md` (the counts); `../../maintainer-procedures.md`; the policy's registrations. §HV and every earlier record stay as they were written. No decision, rule or open question was added or closed.
The core (`../../../CLAUDE.md`, the router, `../../current-state.md`) has 89,719 characters, 89,503 before.

**Owed** [V]: this pull request's checks, merge, post-merge CI and cleanup, to the next record (§HX) and not in a pull request of their own. TD-94's investigation and `v0.7.1`'s PR 3 start only after Microsoft 365 Copilot's review and each with its own approval. TD-79, TD-91, TD-92 and TD-94 are open.

**What stays uncertain** [I]: one passing CI run is no proof for a fault that came twice in many runs. The runs were Linux x64 with Chrome 158 only, as CI's are.

**The text moved from the core** (each block as it stood at `782fc5d`, unchanged):

- **The top: Last verified; `../../current-state.md`** (line 5; 223 bytes, SHA-256 `5c5e662575fcabe1da981b22c26408af53618fb3b74217ab8ca51629cc26e041`):
  > Last verified: 2026-12-16 UTC (after `v0.7.1`'s PR 2, its shared notification infrastructure, §HV; earlier ones: §HU back to §DE; former text: §HV). Update this file in the same pull request as any change it describes.
- **Repository: `master`; `../../current-state.md`** (line 9; 418 bytes, SHA-256 `62206473c31f3146c387b38d732d1cc59d56a2ea30a25beb4f7ca482a13f1fd9`):
  > - `master` is `v0.7.0`'s source commit `d3a5d87` (tree `6b2ce4db…`; PR #266's merge) plus its publication's records (§HQ), a GUI test's correction (TD-93, §HR), the README's publication-time edits (§HS), the site's update (§HT), `v0.7.1`'s decisions and plan (§HU) and its first product change, the shared notification infrastructure (§HV), unreleased, which changes nothing a user can see. Former text: §HV.
- **Repository: the validation baseline; `../../current-state.md`** (line 12; 384 bytes, SHA-256 `19f15ec6b03c176822b1f32b42d566076db5d8f768b427bfcc7e4a917a243423`):
  > - The .NET validation baseline since §HV: 8,463 tests (6,496 unit, 956 GUI, 1,011 web; inside `.github/test-network/run-contained.sh` 50 skipped: 30 Windows-only, twenty that run only in an isolated network namespace), 0 errors and 43 warnings at 43 sites (32 identities), 1,034 release-policy cases and 113 documentation-policy tests (in CI 112 and one skipped). Former text: §HV.
- **§Changes on `master` since `v0.7.0`: the merges; `../../current-state.md`** (line 35; 141 bytes, SHA-256 `66ceacd2843ec79ea7408b715cefad3476644e9ed2d15fa52b9bdf5becd960cc`):
  > PR #271's merge and its post-merge CI #624 are recorded in §HV; PR #272's merge is owed to the next record. The earlier ones: §GF to §HU.
- **Roadmap position: authorized now, not authorized and what is next; `../../current-state.md`** (lines 71 to 73; 1,707 bytes, SHA-256 `7a60f5f7234037ce4d58498b1b222c3aecf0dc40c1d1c85c839b0c0aaf0c0de7`):
  > - Authorized now (the maintainer's approval, by the instruction of 2026-12-16 UTC, after Microsoft 365 Copilot's review and acceptance of PR 1): `v0.7.1`'s PR 2, the shared notification infrastructure with email's and ntfy's behavior unchanged, its tests and its records (D202, §HV), its pull request and its merge; then stop for Microsoft 365 Copilot's review.
  >   Not authorized and not begun: `v0.7.1`'s PR 3 and every later one, Pushover, `outputTo: Notifications`, email's own switch, a change of the settings transfer or of its format, any other product code, a rerun, another dispatch, publication recovery, a replaced asset, a moved or recreated tag, a candidate, another version, a change of published notes, a workflow change, a site change, a manual Pages run, a deployment's recovery, a DNS, Cloudflare or Pages setting, a change of the container, of `campertron-unraid`, its template or the listing, a resubmission, contact with Community Applications, a forum post, a hosted setting or ruleset, installer work, any later version's work and an announcement. Former lines: §HV.
  > - Next: Microsoft 365 Copilot's review of PR 2's report, with the plan's proposals (`v0.7.1-plan.md` §Points to confirm before PR 3) and TD-94's correction, then the maintainer's approval of PR 3, Pushover's settings and delivery. If wanted, each with its own approval: the guides' two example versions and TD-91's and TD-92's corrections. What follows `v0.7.1` is §Roadmap boundaries' (D202); nothing later is pulled forward. The public announcement stays deferred (no version assigned, D169). Later, with its own approval: the containment for `release.yml`'s verify job, if wanted (D153 (6)). Former lines: §HV.
- **The authority map: the technical debt; `../../README.md`, the router** (line 31; 227 bytes, SHA-256 `0063cd6835c69f6edf5b4e4af65654b9718d59cf40992978312de330adfaaeb5`):
  > | Technical debt: one effective disposition per item, the records of the open items | `technical-debt.md` (TD-01 to TD-94; the resolved items and the earlier disposition layers are historical, in `history/technical-debt.md`) |
- **The router's maintenance: the next labels; `../../README.md`, the router** (line 84; 462 bytes, SHA-256 `06c2e5f7c5786192301427bd5bfee55694fe1f69410a56bcc3129e79f8730e3e`):
  > - New records take the next free label: decisions D203, technical debt TD-95, open questions #69, validation records §HW, §HX and so on (in `history/validation/hq_v0.7.0.md`, started when `hi_v0.7.0.md` neared its size recommendation; each file is listed in `history/README.md` §Validation record index; a record is historical once written), engineering rules ER-55 (add its line to `CLAUDE.md` §Invariant index and to the routing table, `task-routing.md`).

### HX. TD-94 corrected: one time limit and a cancellation for a notification's whole request; PR #273's completion

2026-12-16 UTC, by the branch `fixes/td94-notification-time-limit` (PR #274), after Microsoft 365 Copilot had reviewed and accepted PR #273. It records what PR #273 could not record of itself (its checks, its merge and cleanup, the check of `master` after it), and TD-94's investigation, correction and validation.
One product file changed, `CampertronLibrary/function/Base/NotificationHttp.cs`; the rest is tests and documents. No project, package, workflow, release-policy, Dockerfile, template, README, guide, site or release-notes file changed. `v0.7.0` is not touched; this is no release.
[V] marks what was read or run; [I] an inference.

**The approval** [V]: one pasted instruction of 2026-12-16 UTC, "TD-94: HTTP NOTIFICATION TIMEOUT AND CANCELLATION": "Shaun authorizes this correction by choosing to execute this prompt." "Do not begin PR 3." "Ensure that the timeout applies to the complete HTTP notification operation". "Do not introduce arbitrary new timeout values." "Do not introduce automatic retries." "Do not implement Pushover."

**PR #273's checks and merge** [V]: PR #273 (branch `tests/td95-transfer-focus-wait`, base `782fc5d2616964a887d3f3415554706b734fa4a8`, opened on 2026-12-16 at 18:49:25 UTC; 47 files, 484 lines added and 161 removed) had three commits: `f079b88` (the web test's correction, TD-95), `6c4006f` (the documents) and the head `2efe8950a1a53005a324ea35f7e7b3864ee6405d` (the records' tests).
CI #627 (49876578688, `pull_request`, attempt 1, 18:49:29 to 19:02:31 UTC) passed in both jobs: `Restore, build, test, vulnerability scan` (153700704992) and `Windows settings files (CM1 to CM3, CM5, CM6)` (153700705610; "Total 1986: passed 1923, failed 0"). No Release dry run and no Pages run started, as no product or site file changed.
It was merged on 2026-12-16 at 19:03:29 UTC as `09a186df2e5c29a2ae6ec06f101e0a8e856ee8bb` (parents `782fc5d` and `2efe895`), a merge commit whose tree is the head's exactly (`1090903a546680094484bf557b4eb18f9c7fcf82`).
Its branch held no commit `master` lacked and was deleted locally and remotely, and the references pruned; the one stash of 2026-11-28 (`06ed0fa7a54985d01b54ce2f51c1926325cc41b6`) was kept, and is kept by this work.

**`master`'s check is green again** [V]: post-merge CI #628 (49879538310, `push`, on `09a186d`, attempt 1, 19:03:32 to 19:13:17 UTC) passed in both jobs (153711106094 and 153711105329): `CampertronUnitTests` 6,466 passed and 44 skipped of 6,510, `CampertronGUITests` 956 of 956, `CampertronWebTests` 1,007 passed and 6 skipped of 1,013, the corrected test among them; no vulnerable package. CI #626 stays a failure, never rerun (§HW).

**TD-94's cause** [V by the source and by the runs below]: `NotificationHttp.Send` sent the request with `HttpCompletionOption.ResponseHeadersRead`, so that an answer's body is read only when it is a success and only up to 64 KiB. With that option `HttpClient`'s send, its `Timeout` and its use of the caller's token end when the answer's head has come. The body was then read with the stream's synchronous `Read`, which takes no token and has no time limit.
So from the head on nothing but the server could end the publish. A server that stalled there held the monitoring's check (no further check, and a Stop that waited with it) and a test notification. The code is D67's, so every version from `v0.2.0` to `v0.7.0` has it; email is SMTP and never used it.

**Each phase, measured** [V] (a program outside the repository that compiles the product's file as it stood at `09a186d`, then as corrected; the product's own handler; a server on loopback that stops at each point; a limit of 1 second, or a cancellation after 0.3; inside `.github/test-network/run-contained.sh`, 0 packets beyond loopback and 0 DNS packets in both runs):

| Where the server stops | Before the correction | After it |
|---|---|---|
| the connection; the TLS handshake; the request not read; no answer; half a head | ended at the limit or the cancellation | the same |
| after the head; half a body; chunks without the last; no length and no end; a byte every 0.1 s | still waiting after 8 seconds, at both | ended at 1.00 s (`Timeout`) and 0.30 s (`Canceled`), the server seeing the connection end in the same moment |
| a 403 whose body stalls; a body over 64 KiB that then stalls | its answer at once | the same |

**The correction** [V] (`NotificationHttp.Send`): one token, linked to the caller's and ended after `timeoutSeconds`, goes to the send and to every read of the body, which is read with `ReadAsync`. `HttpClient`'s own `Timeout` is off, so there is one limit and not two. The same pattern already bounds the requests to recreation.gov (`HttpSearchTransport`, D172) and the download of the campground data (`Web.Download`); no new construct, setting, value or package.
- **It ends the operation, not only the wait:** .NET closes the connection when the token ends a read. The read, the body, the handler, the limit's timer and its place on the caller's token are let go before the send returns.
- **The failure** is `Timeout` ("the ntfy server did not answer within N seconds (timeoutSeconds).") or `Canceled` ("the publish was canceled."), words that existed; when both came, `Canceled`, as before the head.
- **For every HTTP provider:** it is in the shared request, so Pushover's (PR 3) will have it without anything of its own. Nothing of Pushover is implemented.

**What a user can meet** [V]: an ntfy server that stalls in its answer now ends a check or a test after `timeoutSeconds` (30 without the setting), with the words above. The monitoring then stops as after any failed send, and the openings are not recorded (the approved behavior, unchanged).
A server that begins its answer in time but doesn't finish it within `timeoutSeconds` was a delivery before and is a failure now: that is the approved contract, and what the setting's own help always said ("How long one notification may take, from 1 to 120 seconds; 30 when it is not set.").
- [I] Such a server may have passed the notification on before it stalled; Campertron can't know, so the next monitoring may notify the same openings again. That holds for every time limit, and did before.

**What stays as it was** [V]: the request byte for byte, the 64 KiB to the byte, a body read for a 2xx only, no redirect, no cookie, the system's certificate check, one attempt, every other failure's kind and words, no address, header, body or server's text in a failure, `Camp.History`, the exit codes, the console's output, the forms' and pages' words, and email's transport.
The monitoring's Stop still never interrupts a check that sends (ER-36): no cancellation was added to the monitoring's publish, and the Stop waits for it, at most its time limit. Of the three applications only the web UI's stop cancels a test notification, as before; the desktop GUI's and the console's test ends at its time limit.

**Two ends that .NET makes itself** [V, seen in both runs; unchanged, not TD-94]: a connection attempt that a limit or a cancellation left is ended by .NET about 5 seconds later (the send has returned by then, and no request goes out on it); and the connection of an answer whose body Campertron doesn't read is closed after at most 2 seconds. Both are bounded and belong to .NET's handler, so nothing was added for them.
- [I] A name's lookup that does not end is in the first group: the wait for a connection is apart from the attempt, as the held connection shows. No lookup was made to prove it.

**The tests** [V]: `NotificationHttpTimeLimitTests` (9 tests, 23 cases) with the helper `StandInHttpServer`: a cancellation and the limit in each of ten places, what is left afterwards, one limit for all of it, which failure goes first, no connection after an early cancellation, whole answers in four forms, the size limit, refusals and a redirect, and requests after a stall. The server, the request and the handler say where the request is, so a cancellation comes there and not after a pause.
`MonitoringServiceTests` has two more, with the real publish against the stand-in: the monitoring ends as failed with nothing recorded, its lock released, and the next start delivers; and a Stop asked for before the publish waits for its limit and cancels nothing. The Windows job runs that class, so it runs them natively there. `TestNotificationTests` has one more (two cases).
`NtfyTransportCharacterizationTests` pinned TD-94 as it was; its two cases now expect the correction. It is the one expectation of that class that changed, with this approval; the other tests of ntfy, email, the monitoring, the console and the forms were not edited, and pass.

**The controlled reproduction in the tests** [V] (TL01 below): with the request's file as it stood at `09a186d`, the new tests fail in each of the five places in the body and nowhere before it; with the corrected file all pass.
The first run of TL01 found one case too weak: `NtfyTransportCharacterizationTests`' cancellation could come before the answer's head and then passed with the former code too. It waits for the head now, and fails with the former code; TL01, TL04 and TL06 were run again with it.

**The first push's Release dry run failed in a test's helper** [V]: on the head `e4216b9` CI #629 (49911704808, `pull_request`, attempt 1) passed in both jobs, and Release dry run #257 (49911704862, `pull_request`, attempt 1, 21:40:42 to 21:55:31 UTC) failed its verify job (153826397448) in one of the 6,545 unit tests, the new `AfterAStall_TheNextRequestsAreTheirOwn`: "Not listening. You must call the Start() method before calling this method." No package, image or smoke job ran.
The cause is the new helper's, not the product's: `StandInHttpServer.Dispose` stopped its listener before its accept loop had ended, so a loop between two accepts asked a stopped listener for the next. Outside the suites, contained, 309 of 20,000 shutdowns with that order threw, 308 of them with this message, and 0 of 20,000 with the corrected one, which ends the accepts first.
The helper also says now when a client ended a connection that it was still answering. No assertion, limit or product line changed for it. Neither run was rerun: the corrected head has runs of its own.

**The negative controls** [V] (TL01 to TL20 and TH01 on; each a change of one file in a copy, never committed; the TL controls rebuilt `CampertronUnitTests` and ran its notification classes, 98 cases; the TH controls ran the record classes and `check-docs.sh`; inside the containment, 0 packets beyond loopback and 0 DNS packets in each):

| Control | The defect | What failed |
|---|---|---|
| TL01 | the request's code as it stood at `09a186d` | 15 failed: `ACancellation_EndsTheRequest_WhereverItIs_AndItsConnectionWithIt`, `ACancellation_GoesBeforeTheTimeLimit_WhenBothCame`, `AfterAStall_TheNextRequestsAreTheirOwn` and 6 more |
| TL02 | the limit begins again when the head has come | 1 failed: `TheTimeLimit_IsOneForTheWholeRequest_NotOneForEachPart` |
| TL03 | a limit of its own for each read | 2 failed: `TheTimeLimit_EndsTheRequest_WhereverItIs_AndItsConnectionWithIt`, `TheTimeLimit_IsOneForTheWholeRequest_NotOneForEachPart` |
| TL04 | the wait for a read ends, the read goes on | 8 failed: `ACancellation_EndsTheRequest_WhereverItIs_AndItsConnectionWithIt`, `ACancellation_GoesBeforeTheTimeLimit_WhenBothCame`, `TheTimeLimit_EndsTheRequest_WhereverItIs_AndItsConnectionWithIt` and 1 more |
| TL05 | the body read with the caller's cancellation only | 13 failed: `ACancellation_EndsTheRequest_WhereverItIs_AndItsConnectionWithIt`, `ACancellation_GoesBeforeTheTimeLimit_WhenBothCame`, `AfterAStall_TheNextRequestsAreTheirOwn` and 6 more |
| TL06 | the body read with the limit only | 8 failed: `ACancellation_EndsTheRequest_WhereverItIs_AndItsConnectionWithIt`, `TheTimeLimit_IsOneForTheWholeRequest_NotOneForEachPart`, `AnAnswerThatStallsAfterItsHead_EndsThePublish_AtTheTimeLimitOrACancellation` and 1 more |
| TL07 | a cancellation told as a time limit | 16 failed: `TheTimeLimit_AndACancellation_EndARequestWithoutAnAnswer_AndAreToldApart`, `ACancellation_BeforeTheConnection_MakesNone`, `ACancellation_EndsTheRequest_WhereverItIs_AndItsConnectionWithIt` and 4 more |
| TL08 | the limit's timer and link not let go | 6 failed: `ACancellation_EndsTheRequest_WhereverItIs_AndItsConnectionWithIt`, `TheTimeLimit_EndsTheRequest_WhereverItIs_AndItsConnectionWithIt` |
| TL09 | a refusal's body read | 7 failed: `AnAnswerThatIsNoSuccess_NeedsNoBody_AndARedirectIsNotFollowed`, `AnAnswerThatIsNoSuccess_IsNeverRead` |
| TL10 | the body read whole before its size is checked | 1 failed: `TheSizeLimit_IsToTheByte_AndIsFoundWithoutWaitingForTheRest` |
| TL11 | redirects followed | 4 failed: `TheHandler_FollowsNoRedirect_KeepsNoCookie_AndLeavesTheCertificateCheckToTheSystem`, `AnAnswerThatIsNoSuccess_NeedsNoBody_AndARedirectIsNotFollowed`, `OverRealHttp_AuthenticatedPublishSucceeds_AndARedirectIsNeverFollowedWithTheToken` and 1 more |
| TL12 | the request sent twice | 50 failed: `AnAnswer_IsItsStatus_AndItsBodyOnlyForA2xx`, `AnAnswerOverTheLimit_IsRefused_WithItsStatus`, `ACancellation_EndsTheRequest_WhereverItIs_AndItsConnectionWithIt` and 14 more |
| TL13 | the limit doubled | 1 failed: `TheTimeLimit_EndsTheRequest_WhereverItIs_AndItsConnectionWithIt` |
| TL14 | a limit of 2 seconds instead of `timeoutSeconds` | 1 failed: `TheTimeLimit_EndsTheRequest_WhereverItIs_AndItsConnectionWithIt` |
| TL15 | the answer not let go | 7 failed: `AnAnswerThatIsNoSuccess_NeedsNoBody_AndARedirectIsNotFollowed`, `AnAnswerThatIsNoSuccess_IsNeverRead` |
| TL16 | the handler not let go | 38 failed: `AnAnswer_IsItsStatus_AndItsBodyOnlyForA2xx`, `AnAnswerOverTheLimit_IsRefused_WithItsStatus`, `EveryFailure_IsItsKindAlone` and 10 more |
| TL17 | an ended request told as a broken connection | 27 failed: `EveryFailure_IsItsKindAlone`, `TheTimeLimit_AndACancellation_EndARequestWithoutAnAnswer_AndAreToldApart`, `ACancellation_BeforeTheConnection_MakesNone` and 13 more |
| TL18 | no limit at all | 11 failed: `TheTimeLimit_AndACancellation_EndARequestWithoutAnAnswer_AndAreToldApart`, `ACancellation_GoesBeforeTheTimeLimit_WhenBothCame`, `AfterAStall_TheNextRequestsAreTheirOwn` and 8 more |
| TL19 | cookies kept | 2 failed: `TheHandler_FollowsNoRedirect_KeepsNoCookie_AndLeavesTheCertificateCheckToTheSystem`, `TheProductionHandler_FollowsNoRedirect_AndTheTimeoutIsBounded` |
| TL20 | 128 KiB instead of 64 | 3 failed: `AnAnswerOverTheLimit_IsRefused_WithItsStatus`, `TheSizeLimit_IsToTheByte_AndIsFoundWithoutWaitingForTheRest`, `AnAnswerOf64KiB_IsRead_AndOneByteMoreIsRefused_WithItsStatus` |
| TH01 | the limit given back to `HttpClient.Timeout` | 1 failed: `TheRequest_HasOneTimeLimitAndTheCallersCancellation_ForItsSendAndEveryRead` |
| TH02 | a second limit for the body | 1 failed: `TheRequest_HasOneTimeLimitAndTheCallersCancellation_ForItsSendAndEveryRead` |
| TH03 | the monitoring's publish given a token of its own | 1 failed: `TheMonitoringsPublish_GetsNoCancellation_AsBefore` |
| TH04 | the stalled answer's expectation changed again | 1 failed: `WhatWasCharacterizedBefore_IsStillExpected` |
| TH05 | TD-94 open in the index | 2 failed: `TD94_WasFoundAndLeftOpen_AndIsResolvedSince`, `TD94_IsResolved_IndexedAndRecorded_WithTheRulesTheArchitectureAndThePlan` |
| TH06 | TD-94 an open risk of the current state | 1 failed: `TD94_IsResolved_IndexedAndRecorded_WithTheRulesTheArchitectureAndThePlan` |
| TH07 | released versions said to have the correction | 1 failed: `TD94_IsResolved_IndexedAndRecorded_WithTheRulesTheArchitectureAndThePlan` |
| TH08 | the rule as it was, until the answer's head | 2 failed: `WhatTheRecordAndTheRulesName_IsTheCodes`, `TD94_IsResolved_IndexedAndRecorded_WithTheRulesTheArchitectureAndThePlan` |
| TH09 | CI #626 said to have passed when run again | 1 failed: `PR273sCompletion_IsRecorded_WithMastersGreenCheck_AndCI626StaysAFailure` |
| TH10 | an inference written as verified | 1 failed: `TheCause_IsReadAndMeasured_AndWhatIsOnlyLikelyIsCalledAnInference` |
| TH11 | the approval misquoted | 1 failed: `RecordHX_FollowsHW_NamesItsApprovalAndItsLimits_AndHasNoPlaceholderOrPrivateValue` |
| TH12 | PR 3 and Pushover no longer called not authorized | 2 failed: `TheSite_NamesV070_AndItsEarlierUpdatesAreDeployed_WithOnlyTheUnraidMilestonesRecordsAuthorized`, `TheCurrentState_AuthorizesTheCorrectionAlone_AndGrantsNoGatedStep`; `check-docs.sh` too (`state.marker`) |
| TH13 | PR #274 said to be merged | 1 failed: `PR273sCompletion_IsRecorded_WithMastersGreenCheck_AndCI626StaysAFailure`; `check-docs.sh` too (`state.marker`) |
| TH14 | a wrong number of unit tests | 1 failed: `TheCurrentState_AuthorizesTheCorrectionAlone_AndGrantsNoGatedStep` |
| TH15 | a moved line changed | 1 failed: `TheLabelsAndTheRoutes_NameRecordHX_AndTheMovedTextIsKept` |
| TH16 | the next free record label not moved | 6 failed: `TheRoutesAndLabels_NameRecordHB_AndTheNextFreeLabels`, `TheRoutesAndLabels_NameRecordHQ_AndTheNextFreeLabels`, `TheLabelsAndTheRoutes_NameRecordHVAndTD94_AndTheCoreKeepsItsHeadroom` and 3 more; `check-docs.sh` too (`id.next-free`) |
| TH17 | Pushover said to be implemented | 4 failed: `ThePlan_SaysWhatPR2Made_AndWhatIsOnlyProposed`, `ThePlan_SaysWhoseEachStatementIs_AndQuotesOnlyTheInstruction`, `ThePlansSixPullRequests_AreInOrder_EachLocked_AndNoneCombined` and 1 more; `check-docs.sh` too (`state.marker`) |
| TH18 | the new test class missing from `test-coverage.md` | 3 failed: `check-docs.sh` alone (`test.project`, `test.count`) |

**The validation** [V] (Linux x64, the .NET SDK 11.0.100, Chrome 158): clean Debug and Release builds with 0 errors and the same 43 warnings; the three suites inside `run-contained.sh` in both configurations: 6,546 unit (6,502 passed, 44 skipped), 956 GUI (all passed) and 1,013 web (1,007 passed, 6 skipped), 8,515 in all, 0 failed; 0 packets beyond loopback and 0 DNS packets in each, no process and no listening socket left.
`check-docs.sh` 0 errors, its tests 113 passed; `test-release-policy.sh` 1,034 passed; `run-contained.sh --self-test` passed. After the helper's correction both builds, the unit suite in both configurations and the documents' checks ran again with the numbers above; and the notification classes (99 cases) passed 12 times in a row on two cores that four other processes kept busy.
No live service was contacted, no real credential was read, and no email or notification was sent.
The new class `V071TimeLimitTests` (9 tests, 9 cases; `CampertronUnitTests`, `function/Base`, read-only) checks this record, TD-94 and the order of the request's source. No test was removed, ignored or made explicit.

**`v0.7.0`** [V]: read again on 2026-12-16 before this work: release 483757107 is Latest, immutable and not a draft, with its 17 assets; the tag object is `e92cb0244078c26965a369cc22856ed8c0f94c6b` on `d3a5d87`. As §HQ records them.

**The records** [V]: this record; `../README.md` (the label and the index); `../technical-debt.md` (TD-94's record, moved, with its disposition) and `../../technical-debt.md` (its index row); `../../business-rules-settings.md` §28, `../../engineering-rules.md` ER-34 and `../../architecture.md` (the request's one limit); `../../current-state.md`, `../../README.md`, `../../task-routing.md`; `../../v0.7.1-plan.md`; `../../build-and-test.md`, `../../test-coverage.md`, `../../repository-map.md`, `../../maintainer-procedures.md`; the policy's registrations. §HW and every earlier record stay as they were written. No label was added but this record's.
The core (`../../../CLAUDE.md`, the router, `../../current-state.md`) has 89,751 characters, 89,719 before.

**Owed** [V]: this pull request's checks, merge, post-merge CI and cleanup, to the next record (§HY) and not in a pull request of their own; a line about the stalled answer in `v0.7.1`'s release notes, when they are written. `v0.7.1`'s PR 3 starts only after Microsoft 365 Copilot's review and with its own approval. TD-79, TD-91 and TD-92 are open.

**What stays uncertain** [I]: the servers were stand-ins on Linux x64, plain HTTP but for the silent TLS handshake; no real ntfy server was asked, and a stall inside an encrypted answer was not run. The reads go through the same .NET stream contract there, so the same end is expected, not shown.

**The text moved from the core** (each block as it stood at `09a186d`, unchanged):

- **The top: Last verified; `../../current-state.md`** (line 5; 202 bytes, SHA-256 `85650e0ebef10e9c7058ed2746267e8c5c95f1321bb54e225699f7a7922f079c`):
  > Last verified: 2026-12-16 UTC (after a web test's race corrected, TD-95, §HW; earlier ones: §HV back to §DE; former text: §HW). Update this file in the same pull request as any change it describes.
- **Repository: `master`; `../../current-state.md`** (line 9; 466 bytes, SHA-256 `9e3cacc4bd6601bb11f5ec14753d6a207cec48ce5f24d113e9dade6df296a84e`):
  > - `master` is `v0.7.0`'s source commit `d3a5d87` (tree `6b2ce4db…`; PR #266's merge) plus its publication's records (§HQ), a GUI test's correction (TD-93, §HR), the README's publication-time edits (§HS), the site's update (§HT), `v0.7.1`'s decisions and plan (§HU) and its first product change, the shared notification infrastructure (§HV), unreleased, which changes nothing a user can see. After it a web test's correction (TD-95, §HW). Former text: §HW.
- **Repository: the validation baseline; `../../current-state.md`** (line 12; 384 bytes, SHA-256 `189b6e48b9abd26e9ac2b9df1cf1f583d5498069629a797880f643bca4e1518b`):
  > - The .NET validation baseline since §HW: 8,479 tests (6,510 unit, 956 GUI, 1,013 web; inside `.github/test-network/run-contained.sh` 50 skipped: 30 Windows-only, twenty that run only in an isolated network namespace), 0 errors and 43 warnings at 43 sites (32 identities), 1,034 release-policy cases and 113 documentation-policy tests (in CI 112 and one skipped). Former text: §HW.
- **§Changes on `master` since `v0.7.0`: the merges; `../../current-state.md`** (line 36; 162 bytes, SHA-256 `52b92036cd8ca5df36fa120bd3b10048d2751b3c12898c364ad7ad55f2110eea`):
  > PR #272's merge and its failed post-merge CI #626, never rerun, are recorded in §HW; PR #273's merge is owed to the next record. The earlier ones: §GF to §HV.
- **Roadmap position: authorized now, not authorized and what is next; `../../current-state.md`** (lines 72 to 74; 1,754 bytes, SHA-256 `1cbf1d46a93f217072ac10ffa016ea88558b7d4516d02197780b2a692815a679`):
  > - Authorized now (the maintainer's approval, by the instruction of 2026-12-16 UTC, after Microsoft 365 Copilot's review and acceptance of PR 2): the correction of the web test's race that failed post-merge CI #626 (TD-95, a test alone), its regression test and its records (§HW), its pull request and its merge; then stop for Microsoft 365 Copilot's review.
  >   Not authorized and not begun: `v0.7.1`'s PR 3 and every later one, Pushover, `outputTo: Notifications`, email's own switch, TD-94's correction, a change of the settings transfer or of its format, any product code, a rerun, another dispatch, publication recovery, a replaced asset, a moved or recreated tag, a candidate, another version, a change of published notes, a workflow change, a site change, a manual Pages run, a deployment's recovery, a DNS, Cloudflare or Pages setting, a change of the container, of `campertron-unraid`, its template or the listing, a resubmission, contact with Community Applications, a forum post, a hosted setting or ruleset, installer work, any later version's work and an announcement. Former lines: §HW.
  > - Next: Microsoft 365 Copilot's review of this correction's report; then, each with the maintainer's own approval, TD-94's investigation and correction, the plan's proposals (`v0.7.1-plan.md` §Points to confirm before PR 3) and PR 3, Pushover's settings and delivery. If wanted, each with its own approval: the guides' two example versions and TD-91's and TD-92's corrections. What follows `v0.7.1` is §Roadmap boundaries' (D202); nothing later is pulled forward. The public announcement stays deferred (no version assigned, D169). Later, with its own approval: the containment for `release.yml`'s verify job, if wanted (D153 (6)). Former lines: §HW.
- **Open risks: TD-94; `../../current-state.md`** (line 120; 317 bytes, SHA-256 `e1487840a88be5d7a58dd016b39a302e6e84667b75f5ca77fab2a45789f6f591`):
  > - **TD-94, unresolved (§HV; since `v0.2.0`):** an ntfy server that sends its answer's head and then stalls holds a publish past `timeoutSeconds`, and a cancellation does not end it. PR 2's tests found it and pin it as it is; its correction needs its own approval, best before another provider uses the same request.
- **The authority map: `v0.7.1`; `../../README.md`, the router** (line 43; 393 bytes, SHA-256 `2dc2e1e107f7483fdfdf415bb4c13b8ac5633e58b6bc3fe8b676f4f82a1dabfc`):
  > | `v0.7.1`, the shared notification infrastructure and Pushover (D202; PR 1, its decisions and plan; PR 2, the shared infrastructure): the approved decisions, the scope, the provider selection's rules, the credentials, the interfaces, the transfer format's extension, the tests, the six pull requests, the risks and the points to confirm; its evidence: records §HU, §HV | `v0.7.1-plan.md` |
- **The router's maintenance: the next labels; `../../README.md`, the router** (line 84; 462 bytes, SHA-256 `6cc2b4d8fc13fce45004c1914e2850299eef4e5f5782f4994b920474c4b55593`):
  > - New records take the next free label: decisions D203, technical debt TD-96, open questions #69, validation records §HX, §HY and so on (in `history/validation/hq_v0.7.0.md`, started when `hi_v0.7.0.md` neared its size recommendation; each file is listed in `history/README.md` §Validation record index; a record is historical once written), engineering rules ER-55 (add its line to `CLAUDE.md` §Invariant index and to the routing table, `task-routing.md`).

### HY. `v0.7.1`'s PR 3: Pushover in the shared library, `outputTo: Notifications` and email's own switch (D203); PR #274's completion

2026-12-17 UTC, by the branch `v0.7.1/pr-3-pushover-library` (PR #275), after Microsoft 365 Copilot had reviewed and accepted PR #274. It records what PR #274 could not record of itself, and PR 3's implementation and validation.
The product's changes are all in `CampertronLibrary`; the rest is tests and documents. `CampertronUnitTests`' project got a run setting (CI #632, below); no other project, and no package, workflow, release-policy, Dockerfile, template, README, guide, example, site or release-notes file changed. `v0.7.0` is not touched; this is no release.
[V] marks what was read or run; [I] an inference.

**The approval** [V]: one pasted instruction of 2026-12-16 UTC, "PR 3: PUSHOVER LIBRARY INTEGRATION": "Shaun has approved the remaining Email enablement decision and the Pushover integration direction." "You are authorized to complete PR 3 autonomously. PR 3 implements Pushover's shared-library configuration, validation, delivery and test-send infrastructure. Do not begin PR 4 or PR 5." Its decisions are D203's.

**PR #274's checks and merge** [V]: PR #274 (branch `fixes/td94-notification-time-limit`, base `09a186df2e5c29a2ae6ec06f101e0a8e856ee8bb`, opened on 2026-12-16 at 21:40:37 UTC; 57 files, 1,272 lines added and 183 removed) had five commits: `a805a09` (the library and its tests), `a5373ad` (the documents), `e4216b9` (the records' tests), `7751457` (the stand-in server's shutdown) and the head `737f460fee1ad63189bbf272f0a0e96ef1265ea2` (the documents). Its first push's runs, CI #629 and the failed Release dry run #257, which was never rerun, are §HX's.
On the head CI #630 (49920050732, `pull_request`, attempt 1, 22:23:15 to 22:36:56 UTC) passed in both jobs: `Restore, build, test, vulnerability scan` (153855932692) and `Windows settings files (CM1 to CM3, CM5, CM6)` (153855932324; "Total 1988: passed 1925, failed 0"). Release dry run #258 (49920050838, `pull_request`, attempt 1, 22:23:15 to 22:40:42 UTC) passed: 28 jobs, the two that publish skipped.
It was merged on 2026-12-16 at 22:41:48 UTC as `ed6713079fc07de6a04b599b2cb83a8971bae2fa` (parents `09a186d` and `737f460`), a merge commit whose tree is the head's exactly (`a018dcfc0c3814a1396132241682c2bbe3e9c68a`).
Post-merge CI #631 (49923528472, `push`, on `ed67130`, attempt 1, 22:41:51 to 22:52:52 UTC) passed in both jobs (153868193342 and 153868193910): 6,502 unit tests passed and 44 skipped of 6,546, 956 GUI tests of 956, 1,007 web tests passed and 6 skipped of 1,013. No Pages run started.
Its branch held no commit `master` lacked and was deleted locally and remotely, and the references pruned; the one stash of 2026-11-28 (`06ed0fa7a54985d01b54ce2f51c1926325cc41b6`) was kept, and is kept by this work.

**Pushover's API, read again** [V] (https://pushover.net/api and three pages of its support site, 2026-12-16, read as public pages; no account, no request to the API):
- One `POST` over HTTPS to `https://api.pushover.net/1/messages.json`, its parameters in the body as key and value pairs. Required: `token`, the application's API token; `user`, a user's or a group's key, which can't be told apart; `message`. Both credentials are 30 letters and digits, upper and lower case told apart.
- Limits: a message of 1,024 characters, a title of 250, a URL of 512. Without a priority a message has priority 0, the normal one.
- Success is HTTP 200 with a JSON `status` of 1. A refused request is a 4xx with another `status` and `errors`; sending the same request again will not work. Over the account's limit: 429. 5xx: a problem of Pushover's, to be tried again no sooner than 5 seconds later. Many refused requests can block an address for a while.
- Each user of a distributed program is to register an application of their own; a free account's application has 10,000 messages a month.
- **Against the audit and the plan:** nothing differed. The page documents form encoding, which the plan had left open and PR 3 uses. It shows no answer with 401 or 403; PR 3 takes both for refused credentials [I: HTTP's meaning of them].

**What was made** [V] (the rules: business-rules-settings §53, ER-55):
- **`outputTo: Notifications`**, the last value of the enum, and one predicate for it everywhere (`OutputTypes.IsMonitoring`): the history, the lock, the gate, `--monitor`, the container, web mode, the desktop GUI's and the interactive console's monitoring. Nothing turned on is a refused start, exit code 1, before anything is searched.
- **Email's own switch:** `Email.yaml`'s optional `enabled`, false when missing, read for that value only.
- **`Pushover.yaml`:** its model, loader, validation, start check, editing session (a new file only by Save and for its owner only, both credentials masked in the preview and kept out of a backup), in the existing classes.
- **The credentials:** `PushoverCredentials`, the SMTP password's rule for each of the two.
- **The send:** `PushoverPublisher` on `NotificationHttp.Send`, its text from the builder ntfy's comes from since now (`OpeningsMessages`, ntfy's bytes unchanged), the third entry of `Notifications.Senders`. The delivery, the events, the counts, the history and the report needed no change for it, as §HV foresaw.
- **The test send:** `TestNotification.SendPushover`, which no interface calls yet.
- **The words** that named the values for an operator now name the new one: `--monitor`'s refusal and `--help`, the container's and the menu's refusals, "the monitoring is not turned on", the names a search can't have.

**A file named `Pushover.yaml` that is a search** [V]: it is told from Pushover's settings by its content, a top-level key that only a search has (`ConfigFiles.KindOf`). It is listed, edited, run and monitored as before in every `outputTo`, byte for byte, and never read, shown, written, renamed or deleted as Pushover's settings. Only Pushover is unavailable, and one sentence says why where Pushover is to be used.
The plan had proposed to refuse the monitoring's start in every mode; the instruction decided otherwise (D203 (5)). A file that can't be read at all counts as a search: what loads the searches then says what is wrong, instead of a search left out silently.

**The settings transfer** [V]: format 1 is unchanged, its bytes, reader and limits. What it can't carry is refused by name and never left out silently: an export of a `General.yaml` with the new value or an `Email.yaml` with `enabled`, `Pushover.yaml` listed as not offered, an import of a package that has either. An import keeps this computer's `enabled: true`. Two guards and their sentences were needed for that in `function/Transfer`; they are no part of format 2, which is PR 5's.

**What stays as it was** [V]: `outputTo: Email` and `Ntfy`: which providers they use, email's messages, ntfy's request byte for byte, their lines, refusals, events, exit codes and history, whatever `Pushover.yaml` or email's switch says. Every existing settings file loads as before and keeps its bytes; the sample `Email.yaml` too. The two classes that pin `v0.7.0`'s behavior (§HV) were not edited and pass.
The container's build, ports and arguments, the Unraid template and the dependencies are unchanged; nothing needs another runtime.

**Not in PR 3** [V]: no editor, page, menu, window or test button for Pushover, no choice of the new value in a form, no transfer of it. `../../v0.7.1-plan.md` §What PR 3 leaves for PR 4 and PR 5 lists what the code needs there.

**The tests** [V]: seven new classes and more cases in five others, 93 test methods and 152 cases, all in `CampertronUnitTests` (`../../test-coverage.md`): the request over the product's own handler against a stand-in on loopback, the answers and failures, the time limit and a cancellation, an untrusted certificate, the credentials' sources, the settings and the session, the name, who sends for every output and every state of the three files, one and two failing providers with what is recorded, a whole start, the forms, the transfer's refusals, and this record. The credentials in them are made up for the test.
Expectations of existing tests changed only where PR 3 changed a sentence, a list or a type on purpose; `../../test-coverage.md` names each class. No test was removed, ignored or made explicit.

**The negative controls** [V] (PC01 on, each a defect put into one file of a copy, never committed, `CampertronUnitTests` rebuilt and its notification, settings, form and transfer classes run; TR01 on, a defect in a document or in a place a later pull request owns, the record classes and `check-docs.sh` run; inside the containment, 0 packets beyond loopback and 0 DNS packets in each):

| Control | The defect | What failed |
|---|---|---|
| PC01 | a credential in the address | 8 failed: `ACertificateTheSystemDoesNotTrust_EndsTheSend_BeforeTheCredentialsAreSent`, `ADelivery_OverTheProductsHandler_IsOneRequest_AndItsBytesAreTheForm`, `AnAnswerOverTheLimit_IsNotPushovers` and 4 more |
| PC02 | a priority sent | 3 failed: `ASend_IsOneFormPostToPushoversAddress_WithTheCredentialsInItsBodyOnly`, `ATestNotification_IsOneMessageToPushover_AndSaysSo_OnOrOff` |
| PC03 | a 200 taken as sent whatever its `status` | 2 failed: `A200_IsADeliveryOnlyWithPushoversStatusOne` |
| PC04 | an answer that is not Pushover's taken as sent | 6 failed: `A200_IsADeliveryOnlyWithPushoversStatusOne`, `AFailedTest_IsSaidInFixedWords_AndNotRepeated` |
| PC05 | a second attempt after a 5xx | 4 failed: `EveryOtherStatus_IsAFailureOfItsKind_EvenWithAnAnswerThatSaysOne`, `AFailedTest_IsSaidInFixedWords_AndNotRepeated` |
| PC06 | the caller's cancellation not passed on | 3 failed: `AStalledAnswer_EndsAtTheTimeLimit_OrWithTheCancellation`, `ACanceledTest_Ends_WithoutASecondAttempt` |
| PC07 | redirects followed | 2 failed: `ARedirect_IsRefused_AndItsTargetIsNeverAsked`, `TheProductsHandler_IsTheSharedOne_ItsTimeLimitTheWholeRequests` |
| PC08 | any certificate accepted | 2 failed: `ACertificateTheSystemDoesNotTrust_EndsTheSend_BeforeTheCredentialsAreSent`, `TheProductsHandler_IsTheSharedOne_ItsTimeLimitTheWholeRequests` |
| PC09 | the answer's text in the failure | 4 failed: `A200_IsADeliveryOnlyWithPushoversStatusOne` |
| PC10 | a body of up to 4,096 characters | 1 failed: `TheMessage_StaysWithinPushoversLimits_WhateverTheSearchIs` |
| PC11 | a link over 512 characters sent | 1 failed: `ACampgroundWithoutAPage_SendsNoUrl_NorAnAddressOverPushoversLimit` |
| PC12 | a file that can't be used: the next source used | 3 failed: `ASourceThatCantBeUsed_IsItsOwnProblem_NeverAnotherSource`, `WhatTheStartWouldRefuse_IsRefusedBeforeAnyRequest`, `ACredentialThatCantBeUsed_RefusesTheStart_AndIsNotShown` |
| PC13 | an empty variable: the next source used | 1 failed: `ASourceThatCantBeUsed_IsItsOwnProblem_NeverAnotherSource` |
| PC14 | the variable before the file | 2 failed: `ASourceThatCantBeUsed_IsItsOwnProblem_NeverAnotherSource`, `EachCredential_ComesFromItsFile_ThenItsVariable_ThenPushoverYaml` |
| PC15 | a credential's form not checked | 9 failed: `AProblem_IsNotKept_AndTheTokenIsSaidFirst`, `ASourceThatCantBeUsed_IsItsOwnProblem_NeverAnotherSource`, `TheForm_IsThirtyLettersAndDigits` and 6 more |
| PC16 | the value in the problem's words | 1 failed: `ASourceThatCantBeUsed_IsItsOwnProblem_NeverAnotherSource` |
| PC17 | the known secrets empty, so a report hides nothing | 1 failed: `TheKnownSecrets_AreWhatWasResolvedAndWhatTheFileHolds_AndAreForgotten` |
| PC18 | the plain-text credentials not dropped | 2 failed: `TheKnownSecrets_AreWhatWasResolvedAndWhatTheFileHolds_AndAreForgotten`, `TheCredentials_EndWithTheTest_HoweverItEnds` |
| PC19 | Pushover used by every monitoring output | 2 failed: `EveryOutput_AndEveryStateOfTheThreeFiles_HasItsProviders`, `TheOlderOutputs_NeverUsePushover_AndIgnoreEmailsSwitch` |
| PC20 | email used by `Notifications` without its switch | 9 failed: `AFailedPushoverSend_EndsTheMonitoring_AndWhatNoOneDeliveredIsNotRecorded`, `ASearchNamedPushoverYaml_IsMonitoredAsBefore_AndNeverChanged`, `EveryOutput_AndEveryStateOfTheThreeFiles_HasItsProviders` and 5 more |
| PC21 | Pushover used without its switch | 2 failed: `EveryOutput_AndEveryStateOfTheThreeFiles_HasItsProviders`, `NothingTurnedOn_RefusesTheStart_BeforeAnythingIsSearched` |
| PC22 | a start without a provider not refused | 2 failed: `NothingTurnedOn_RefusesTheStart_BeforeAnythingIsSearched`, `NothingTurnedOn_SaysWhenASearchHasPushoversName` |
| PC23 | Pushover's failure not counted | 3 failed: `AFailedPushoverSend_EndsTheMonitoring_AndWhatNoOneDeliveredIsNotRecorded`, `TheSavedFiles_AreWhatTheControllerAndTheStartRead`, `WhatAnotherProviderDelivered_IsRecorded_AndTheMonitoringEndsAllTheSame` |
| PC24 | `Pushover.yaml` loaded for the older outputs too | 2 failed: `PushoverYaml_IsReadForNotificationsOnly` |
| PC25 | `Pushover.yaml` not loaded by the controller | 1 failed: `TheSavedFiles_AreWhatTheControllerAndTheStartRead` |
| PC26 | a file named `Pushover.yaml` always settings | 11 failed: `AFileNamedPushoverYaml_IsWhatItsContentSays`, `ASearchWithTheNameInAnotherCase_StaysASearch`, `ASearchNamedPushoverYaml_IsNeverShownOrWrittenAsPushoversSettings` and 4 more |
| PC27 | a file that can't be read not taken for a search | 1 failed: `APushoverYamlThatCantBeRead_StaysASearch_AndAMissingOneIsNone` |
| PC28 | the editing session opens a search as settings | 10 failed: `TheBackupSecret_IsEachFilesOwn_AndTheOtherFilesKeepTheirExactBackups`, `AnExistingWebYaml_IsChangedInPlace_KeepingItsCommentsAndOrder_WithABackup`, `TheStateOfThePasswordFileAndTheKeys_NeverKeepsASaveFromGoingThrough` and 7 more |
| PC29 | a broken text with a key of neither kind not taken for a search | 1 failed: `AFileNamedPushoverYaml_IsWhatItsContentSays` |
| PC30 | email's `enabled` written while it is off | 3 failed: `ACreatedEmailYaml_IsOwnerOnly_AndBackupsKeepTheFilesMode`, `AnEmailYamlOfAnEarlierVersion_LoadsAndIsOffForNotifications_AndTheSampleKeepsItsBytes`, `ModelKeys_AreTheKeysCampertronsWriterWrites` |
| PC31 | email's switch on when nothing says so | 18 failed: `ACreatedEmailYaml_IsOwnerOnly_AndBackupsKeepTheFilesMode`, `TheValidation_MapsToFields_AndBlocksOnlyInTheEmailOutput`, `AnEmailYamlOfAnEarlierVersion_LoadsAndIsOffForNotifications_AndTheSampleKeepsItsBytes` and 15 more |
| PC32 | only the first credential cleared from a backup | 2 failed: `ASaveThatTakesACredential_LeavesItInNoBackup`, `BothCredentials_AreSecretsOfTheSession` |
| PC33 | the two credentials not masked in the session | 2 failed: `AMissingFile_IsANewOne_ThatOnlyASaveCreates_ForItsOwnerOnly`, `BothCredentials_AreSecretsOfTheSession` |
| PC34 | the YAML reader's words shown for `Pushover.yaml` | 2 failed: `AFileThatCantBeUsed_IsSaidWithoutAnyOfItsText`, `SettingsThatCantBeUsed_RefuseTheStart_NamingPushoverYaml` |
| PC35 | a run of such a search refused | 1 failed: `ASearchNamedPushoverYaml_IsListedEditedAndRunAsBefore` |
| PC36 | `Notifications` let into a format 1 package | 3 failed: `AFormatOnePackage_WithASettingOfLaterFormats_IsRefused_AndNothingIsWritten`, `ASettingThatFormatOneDoesNotCarry_StopsTheExportOfItsFile_AndSaysSo` |
| PC37 | email's `enabled` let into a format 1 package | 4 failed: `AFormatOnePackage_WithASettingOfLaterFormats_IsRefused_AndNothingIsWritten`, `ASettingThatFormatOneDoesNotCarry_StopsTheExportOfItsFile_AndSaysSo` |
| PC38 | `Pushover.yaml` left out of an export without a word | 1 failed: `PushoversSettings_AreNamedAsNotExported_AndNeverInAPackage` |
| PC39 | an import takes this computer's `enabled: true` away | 2 failed: `ThisComputersEmailSwitch_IsKept_WhenItIsOn`, `AnOutputToThatStaysNotifications_GetsItsOwnChecksFindings_AsWarnings` |
| PC40 | the test's credentials not dropped | 1 failed: `TheCredentials_EndWithTheTest_HoweverItEnds` |
| PC41 | the test sends with a search under the name | 1 failed: `WhatTheStartWouldRefuse_IsRefusedBeforeAnyRequest` |
| PC42 | the General form doesn't keep a saved `Notifications` | 1 failed: `TheGeneralForm_ShowsASavedNotifications_KeepsIt_AndOffersItToNoOneElse` |
| TR01 | a quotation of D203 changed | 1 failed: `D203_QuotesTheInstruction_SettlesThePlansPoints_AndD202StaysAsItWasWritten` |
| TR02 | D202's record changed | 2 failed: `D202_RecordsEachApprovedDecision_InTheInstructionsWords_AndIsIndexed`, `D203_QuotesTheInstruction_SettlesThePlansPoints_AndD202StaysAsItWasWritten` |
| TR03 | a credential's source missing from §53 | 1 failed: `WhatTheRulesSayOfPushover_IsTheCodes` |
| TR04 | a wrong time limit in §53 | 1 failed: `WhatTheRulesSayOfPushover_IsTheCodes` |
| TR05 | the code's time limit doubled, the rules as they were | 1 failed: `WhatTheRulesSayOfPushover_IsTheCodes` |
| TR06 | PR 4 and Pushover's editors no longer called not authorized | 2 failed: `TheSite_NamesV070_AndItsEarlierUpdatesAreDeployed_WithOnlyTheUnraidMilestonesRecordsAuthorized`, `TheCurrentState_AuthorizesPR3Alone_AndGrantsNoGatedStep`, `check-docs`: `state.marker` |
| TR07 | PR #275 said to be merged | 1 failed: `PR274sCompletion_IsRecorded`, `check-docs`: `state.marker` |
| TR08 | Pushover said to be supported | 2 failed: `TheRoadmap_IsTheSameOrder_InThePlansFile_TheCurrentState_TheDecisionAndTheAnswer`, `TheCurrentState_AuthorizesPR3Alone_AndGrantsNoGatedStep`, `check-docs`: `state.marker` |
| TR09 | dry run #257 said to have passed when run again | 1 failed: `PR274sCompletion_IsRecorded` |
| TR10 | Pushover's service said to have been asked | 1 failed: `NothingOfPR4OrPR5_IsInTheProduct` |
| TR11 | the next free record label not moved | 7 failed: `TheRoutesAndLabels_NameRecordHB_AndTheNextFreeLabels`, `TheRoutesAndLabels_NameRecordHQ_AndTheNextFreeLabels`, `TheLabelsAndTheRoutes_NameRecordHVAndTD94_AndTheCoreKeepsItsHeadroom` and 4 more, `check-docs`: `id.next-free` |
| TR12 | `Pushover.yaml` missing from the data that is never opened | 1 failed: `TheLabelsAndTheRoutes_NameRecordHY_D203AndER55_AndTheMovedTextIsKept` |
| TR13 | the word Pushover in the desktop GUI's code | 1 failed: `NothingOfPushover_IsInTheInterfacesTheImageTheGuidesTheExamplesOrTheSite` |
| TR14 | the package's format raised to 2 | 4 failed: `NothingOfPR4OrPR5_IsInTheProduct`, `ACheckThatFails_FailsTheRun_AndNamesOnlyTheChecks`, `ItPrintsOnlyItsFixedFacts_InOrder_AndExitsZero_WhenEveryCheckPassed` and 1 more |
| TR15 | a moved line changed | 1 failed: `TheLabelsAndTheRoutes_NameRecordHY_D203AndER55_AndTheMovedTextIsKept` |
| TR16 | the interfaces said to be made | 2 failed: `ThePlansSixPullRequests_AreInOrder_EachLocked_AndNoneCombined`, `NothingOfPR4OrPR5_IsInTheProduct` |
| TR17 | a new test class missing from `test-coverage.md` | 3 failed: `check-docs`: `test.count`, `test.project` |
| TR18 | §53's index row naming the wrong file | 1 failed: `TheLabelsAndTheRoutes_NameRecordHY_D203AndER55_AndTheMovedTextIsKept`, `check-docs`: `link.anchor` |

The controls' first run showed three faults of the new tests, corrected before the run above. PC24 and PC40 survived it: no test loaded a broken `Pushover.yaml` with the older outputs, and none saw that a test send lets its credentials go; both have one now (`SendPushover` was split for the second). PC04's defect did not compile and was written anew.
One new test failed now and then by itself: its random token could start with a digit, which a save writes in quotes. The test's tokens start with a letter since, and a test of its own proves that a credential that looks like a number is read as it is, written by hand or by a save. No product fault was behind any of the three. TR03 survived its first run too: no test read the sources' order in §53; one does now.
While the records' tests were first run, a script's copy was missing and its clean-up ran in the working tree, which undid the uncommitted work there. It was restored from a copy taken before, compared file by file, and the script now ends without its copy. Nothing committed, pushed or of anyone else's was touched.

**The validation** [V] (Linux x64, the .NET SDK 11.0.100, Chrome 158): clean Debug and Release builds with 0 errors and the same 43 warnings; the three suites inside `run-contained.sh` in both configurations: 6,698 unit (6,654 passed, 44 skipped), 956 GUI (all passed) and 1,013 web (1,007 passed, 6 skipped), 8,667 in all, 0 failed; 0 packets beyond loopback and 0 DNS packets in each, no process and no listening socket left.
The classes that send (128 cases) ran twelve times more on two busy cores: 0 failed.
The unit suites ran once more after the next paragraph's correction, with the same result.
`check-docs.sh` 0 errors, its tests 113 passed; `test-release-policy.sh` 1,034 passed; `run-contained.sh --self-test` passed.
No real credential was read, no real settings file was opened, and no email or notification was sent, to Pushover or anyone.

**The first push: CI #632 failed, and why** [V]: on `beedeef` CI #632 (49947985558, `pull_request`, attempt 1, 01:09:09 to 01:22:40 UTC on 2026-12-17) passed in its required job (153952430483) and failed in the Windows job (153952430900) at its last step, "Check that no real data folder was used": "CampertronConfig was created", "CampertronCache was created". Every test it reported had passed (2019, 1956 passed, 0 failed). It was not rerun. Release dry run #259 (49947984046, attempt 1, 01:09:08 to 01:29:52 UTC) passed: 28 jobs, the two that publish skipped.
The cause: NUnit's adapter drops a run's filter once it selects more than `AssemblySelectLimit` tests, 2,000 by default, then runs the whole assembly and reports only the selected tests. The job's filter selected 1,988 until PR 3, whose 31 new cases in four of its classes made it 2,019. So all 6,697 tests ran there, also those that use Campertron's default folders, which `XDG_DATA_HOME` moves on Linux only; the step took 11 minutes 44 seconds instead of 3 minutes 53. No test of PR 3 and no product code opens those folders.
Reproduced here both ways, contained: the job's filter left both folders in a fresh data folder, and none with the limit raised; `ConfigFilesTests`' 39 tests alone took 1 second and left nothing, and with the limit lowered to 10 took 274 seconds and left both.
The correction is the test project's: `CampertronUnitTests.runsettings`, which the project names (`RunSettingsFilePath`), sets the limit to 1,000,000, so a filter always applies, in CI without a change of the workflow and locally. The job's check is as it was; it found the fault. `AFilteredRunOfTheUnitTests_StaysFiltered_HoweverManyTestsItSelects` keeps the setting. It fails without the project's line, and with the limit at 2,000. The job's own command, run here with the setting: 2,019 tests, 1,980 passed, and an empty data folder.

**The size** [V]: 1,447 product lines added and 289 removed, all in `CampertronLibrary`; with PR 2's 440 the release stays well below the plan's warning of 5,000.

**`v0.7.0`** [V]: read again on 2026-12-17: release 483757107 is Latest, immutable and not a draft, with its 17 assets; the tag object is `e92cb0244078c26965a369cc22856ed8c0f94c6b` on `d3a5d87`. As §HQ records them.

**The records** [V]: this record; D203 (`../decision-log-d181.md`, `../../decisions.md`), D202 unchanged; business-rules-settings §53 and what its older sections say of the values; ER-55 and the rules that point to it; `../../architecture.md`, `../../repository-map.md`, `../../feature-inventory.md`, `../../console-to-gui-map.md`, `../../business-rules.md`; `../../v0.7.1-plan.md`; `../../current-state.md`, `../../README.md`, `../../task-routing.md`, `../README.md`, `../../../../CLAUDE.md` (ER-55's line and five words elsewhere); `../../build-and-test.md`, `../../test-coverage.md`, `../../maintainer-procedures.md`; the policy's registrations. The guides and screenshots are PR 6's. Every earlier record stays as it was written.
The core (`../../../../CLAUDE.md`, the router, `../../current-state.md`) has 91,537 characters, 89,751 before: 34,463 below the tests' cap of 126,000 and 48,463 below the policy's limit of 140,000.

**Owed** [V]: this pull request's checks, merge, post-merge CI and cleanup, to the next record (§HZ) and not in a pull request of their own. `v0.7.1`'s PR 4 starts only after Microsoft 365 Copilot's review and with its own approval. TD-79, TD-91 and TD-92 are open.

**What stays uncertain** [I]: Pushover was met by stand-ins only, on Linux x64. Whether its service takes exactly this request, what it answers at an account's limit, and how the message looks on a device are for the maintainer's own test of a candidate. The Windows job runs the settings', the name's and the transfer's tests natively; on macOS nothing of it ran.

**The text moved from the core** (each block as it stood at `ed67130`, unchanged):

- **The top: Last verified; `../../current-state.md`** (line 5; 237 bytes, SHA-256 `b74ebbe3c9d628423909e67324472f8bc95d0d6c5b262f74290904c0a0f23d73`):
  > Last verified: 2026-12-16 UTC (after TD-94's correction, one time limit for a notification's whole request, §HX; earlier ones: §HW back to §DE; former text: §HX). Update this file in the same pull request as any change it describes.
- **Repository: `master`; `../../current-state.md`** (line 9; 628 bytes, SHA-256 `b07f3efc46068c2d5b1ca3bcbd1954379a6f6f4a9d0782a148825f109380e561`):
  > - `master` is `v0.7.0`'s source commit `d3a5d87` (tree `6b2ce4db…`; PR #266's merge) plus its publication's records (§HQ), a GUI test's correction (TD-93, §HR), the README's publication-time edits (§HS), the site's update (§HT), `v0.7.1`'s decisions and plan (§HU) and its first product change, the shared notification infrastructure (§HV), unreleased, which changes nothing a user can see. After it a web test's correction (TD-95, §HW) and the first change a user can meet, unreleased too: an ntfy server that stalls in its answer no longer holds a notification past `timeoutSeconds` (TD-94, §HX). Former text: §HX.
- **Repository: the validation baseline; `../../current-state.md`** (line 12; 384 bytes, SHA-256 `0aef395863f1e22d5f84b10bfe10232e58a5e3f39cfdd000756de92ca25af4cc`):
  > - The .NET validation baseline since §HX: 8,515 tests (6,546 unit, 956 GUI, 1,013 web; inside `.github/test-network/run-contained.sh` 50 skipped: 30 Windows-only, twenty that run only in an isolated network namespace), 0 errors and 43 warnings at 43 sites (32 identities), 1,034 release-policy cases and 113 documentation-policy tests (in CI 112 and one skipped). Former text: §HX.
- **§Changes on `master` since `v0.7.0`: the merges; `../../current-state.md`** (line 37; 156 bytes, SHA-256 `51f5e7d1610b7e60496644ea6bd7f44942ff953b7d1c7c45395b440cbb3b76b6`):
  > PR #273's merge and its post-merge CI #628, which passed, are recorded in §HX; PR #274's merge is owed to the next record. The earlier ones: §GF to §HW.
- **Roadmap position: `v0.7.1`; `../../current-state.md`** (line 72; 652 bytes, SHA-256 `b8de16ea2e0aaf78a630c643cf7d278aac1eb7dbdf1dd9c4e4e70a7c0630a6a3`):
  > - **`v0.7.1`, the shared notification infrastructure and Pushover, is next** (D202, 2026-12-16, §HU; `v0.7.1-plan.md`): one small shared infrastructure for email, ntfy and Pushover, the only new provider; `outputTo: Notifications`; `Pushover.yaml`; the existing credential rules; every interface and the container; Export, Import and Beam by a versioned format. Six pull requests in order, each with its own approval; PR 1 (PR #271, §HU) is the decisions and the plan; PR 2 (PR #272, §HV) the shared infrastructure, on which email and ntfy do what they did. Nothing of Pushover is implemented: no setting, value, word or request. Former text: §HV.
- **Roadmap position: authorized now, not authorized and what is next; `../../current-state.md`** (lines 73 to 75; 1,698 bytes, SHA-256 `000c2b4d306ea0a2da168f64f4a005d83c9a8e96ad405c8f7e0187a211e8a7e1`):
  > - Authorized now (the maintainer's approval, by the instruction of 2026-12-16 UTC, after Microsoft 365 Copilot's review and acceptance of PR #273): TD-94's correction, one time limit and a cancellation for a notification's whole HTTP request, its tests and its records (§HX), its pull request and its merge; then stop for Microsoft 365 Copilot's review.
  >   Not authorized and not begun: `v0.7.1`'s PR 3 and every later one, Pushover, `outputTo: Notifications`, email's own switch, a change of the settings transfer or of its format, any other product code, a rerun, another dispatch, publication recovery, a replaced asset, a moved or recreated tag, a candidate, another version, a change of published notes, a workflow change, a site change, a manual Pages run, a deployment's recovery, a DNS, Cloudflare or Pages setting, a change of the container, of `campertron-unraid`, its template or the listing, a resubmission, contact with Community Applications, a forum post, a hosted setting or ruleset, installer work, any later version's work and an announcement. Former lines: §HX.
  > - Next: Microsoft 365 Copilot's review of this correction's report; then, each with the maintainer's own approval, the plan's proposals (`v0.7.1-plan.md` §Points to confirm before PR 3) and PR 3, Pushover's settings and delivery. If wanted, each with its own approval: the guides' two example versions and TD-91's and TD-92's corrections. What follows `v0.7.1` is §Roadmap boundaries' (D202); nothing later is pulled forward. The public announcement stays deferred (no version assigned, D169). Later, with its own approval: the containment for `release.yml`'s verify job, if wanted (D153 (6)). Former lines: §HX.
- **Open risks: TD-49; `../../current-state.md`** (line 121; 294 bytes, SHA-256 `be0ddd94c0cbb52874c7d85a5b063aea3a79e2b0bff45beaecdabf8d5935f4c3`):
  > - **TD-49, unresolved:** `Email.yaml` can keep the SMTP password in plain text, `Ntfy.yaml` keeps ntfy's topic, and the README's container recipe makes the settings folder writable by every local user; the maintainer's choice (#10, #27, #45), accepted for `v0.4.0` (D162). The full text: §HJ.
- **Roadmap boundaries: `v0.7.1`; `../../current-state.md`** (line 144; 380 bytes, SHA-256 `523bdc4a1d1c8bbd190af634b07c546818e9709195129a1d4b0343a1c095ef08`):
  >   `v0.7.1` Shared notification infrastructure and Pushover (D202, 2026-12-16, §HU; `v0.7.1-plan.md`): email, ntfy and Pushover, the only new provider, on one small shared infrastructure, in every interface, the container, Export, Import and Beam. Its decisions and plan (§HU) and its shared infrastructure (§HV) are made; nothing of Pushover is implemented. Former text: §HV.
- **The authority map: `v0.7.1`; `../../README.md`, the router** (line 43; 399 bytes, SHA-256 `cef66a855815cf8785c0057987ad283739f7949ff7933ea534bad8786eb86fc3`):
  > | `v0.7.1`, the shared notification infrastructure and Pushover (D202; PR 1, its decisions and plan; PR 2, the shared infrastructure): the approved decisions, the scope, the provider selection's rules, the credentials, the interfaces, the transfer format's extension, the tests, the six pull requests, the risks and the points to confirm; its evidence: records §HU, §HV, §HX | `v0.7.1-plan.md` |
- **The router's maintenance: the next labels; `../../README.md`, the router** (line 84; 462 bytes, SHA-256 `e580b4b50fdd601bface1c4db21bfd30b59f4519fd2376c125e31df7c1e44411`):
  > - New records take the next free label: decisions D203, technical debt TD-96, open questions #69, validation records §HY, §HZ and so on (in `history/validation/hq_v0.7.0.md`, started when `hi_v0.7.0.md` neared its size recommendation; each file is listed in `history/README.md` §Validation record index; a record is historical once written), engineering rules ER-55 (add its line to `CLAUDE.md` §Invariant index and to the routing table, `task-routing.md`).

**Correction, 2026-12-18 UTC (recorded by PR #281, §IE; the record above is unchanged):** the Windows job ran none of PR 3's own classes; its list named them only since §IE, which says what it ran.

### HZ. `v0.7.1`'s PR 4: Pushover, `outputTo: Notifications` and email's switch in the interfaces (D204); PR #275's completion

2026-12-17 UTC, by the branch `v0.7.1/pr-4-notification-interfaces` (PR #276), after Microsoft 365 Copilot had reviewed and accepted PR #275. It records what PR #275 could not record of itself, and PR 4's implementation and validation.
The product's changes are in the shared library's forms and interactive console, the desktop GUI and the web UI; the rest is tests and documents. No project file, package, workflow, release-policy, Dockerfile, template, README, example, site or release-notes file changed, and one guide gained a marked section. `v0.7.0` is not touched; this is no release.
[V] marks what was read or run; [I] an inference.

**The approval** [V]: one pasted instruction of 2026-12-17 UTC, "PR 4: NOTIFICATION INTERFACE INTEGRATION": "Shaun authorizes PR 4 by executing this prompt. PR 4 must complete the approved notification configuration and test-send workflows across Campertron's user interfaces. Do not begin PR 5." Its decisions, and how its differences from the plan were settled, are D204's.

**PR #275's checks and merge** [V]: PR #275 (branch `v0.7.1/pr-3-pushover-library`, base `ed6713079fc07de6a04b599b2cb83a8971bae2fa`, opened on 2026-12-17 at 01:09:05 UTC; 122 files, 4,385 lines added and 703 removed) had five commits: `c549307` (the library and its tests), `3d8d540` (the documents), `beedeef` (the records' tests), `49d4c16` (the unit test project's run setting) and the head `4ef5c0f9ec4367628a015b8f66b40b59df0b14a7` (the documents). Its first push's runs, the failed CI #632, which was never rerun, and Release dry run #259, are §HY's.
On the head CI #633 (49956902371, `pull_request`, attempt 1, 02:09:52 to 02:23:20 UTC) passed in both jobs: `Restore, build, test, vulnerability scan` (153982254385) and `Windows settings files (CM1 to CM3, CM5, CM6)` (153982253809; "Total 2019: passed 1956, failed 0"). Release dry run #260 (49956902368, `pull_request`, attempt 1, 02:09:52 to 02:29:17 UTC) passed: 28 jobs, the two that publish skipped.
It was merged on 2026-12-17 at 02:29:48 UTC as `8d168673ef77f1ad522ae3c2953eb28abfaef7b8` (parents `ed67130` and `4ef5c0f`), a merge commit whose tree is the head's exactly (`0dad7852fb817b099d90ab982bb53fda5b74ed83`).
Post-merge CI #634 (49959756439, `push`, on `8d16867`, attempt 1, 02:29:51 to 02:43:09 UTC) passed in both jobs (153991843288 and 153991843685): 6,654 unit tests passed and 44 skipped of 6,698, 956 GUI tests of 956, 1,007 web tests passed and 6 skipped of 1,013; on Windows the default data folders were never created. No Pages run started.
What it brought is the library's part alone (§HY), with the compatibility it records: `Email` and `Ntfy` never use Pushover, a search named `Pushover.yaml` stays a search, format 1 of the settings transfer is unchanged.
Its branch held no commit `master` lacked and was deleted locally and remotely, and the references pruned; the one stash of 2026-11-28 (`06ed0fa7a54985d01b54ce2f51c1926325cc41b6`) was kept, and is kept by this work. `v0.7.0` was read again and is as §HQ has it: Latest, immutable, 17 assets, the same body and tag.

**What was made** [V] (the rules: business-rules-settings §54, ER-55):
- **The shared form** (`PushoverSettingsViewModel`, with `PushoverCredentialSettings` for each credential): Enabled, the two files, the two credentials, the order of the sources, the variables' Yes or No, the removals, the test. Its session, validation, writer, backup and file check are PR 3's and the older files'.
- **Write-only credentials**: the form never puts a saved one into a field, so no interface has one to show; it says one of four states instead.
- **Output Notifications** in the General form, refused at the field while the start would refuse it, with a line for each provider and the one sentence for a Pushover that is on and unused.
- **Email's switch** in the Email form; not in the guided setup's email step, which keeps it as it is.
- **The interactive console**: Notifications > Pushover, its summary, Status's list and answers for Notifications (`NotificationsStatus`, the start's own checks), the credentials typed unseen, the test after a yes.
- **The desktop GUI**: Settings > `Pushover.yaml` (`PushoverSettingsView`, `PushoverCredentialView`), masked boxes that are never filled from the file, the providers' lines under Output.
- **The web UI**: `/settings/pushover` on the settings pages' one handler, so behind the same sign-in, antiforgery, revision, rate limits and session; two actions more, the removal of a credential and of its file, each only for a key the form has.
- **The words** that named only email and ntfy: the introductions of the three monitoring screens and the lock's refusal.

**Shared services reused** [V]: no interface has a validation, a writer, a credential reader, a publisher or a monitoring of its own for this. The console's and the GUI's contract tests, which read the compiled code, hold it: their settings code calls no secret's reader and no sender, and the test reaches the library in one method of the shared form.

**What stays as it is** [V]: what email and ntfy send and their test sends; ntfy's form but one sentence that now names Notifications too; the monitoring, its history, failures and cancellation; the classic console; the guided setup's two methods; the settings transfer's code, format 1, and Beam: no file of `function/Transfer` changed. In `function/Base` and `function/RecDotOrg` four files did, none in what it does: the lock's sentence, the password file check's ("the monitoring with email on" for "email mode") and two comments. The container and the Unraid template are unchanged: Pushover is set up there in the web UI or by files.

**The settings transfer until PR 5** [V]: an export lists `Pushover.yaml` as what it can't offer and refuses, by name, a `General.yaml` with Notifications and an `Email.yaml` with `enabled`. Since a user can now set both in a form, that refusal will be met by people who never wrote a file by hand: PR 5 has to come before any candidate, as the plan has it. `../../v0.7.1-plan.md` §What PR 3 leaves for PR 4 and PR 5 names what the interfaces add to its list.

**Two defects of this work, found by its own tests before the first push** [V]: the interactive console first said that a start would accept a Pushover without credentials, for the validation only warns of a missing one (its variable may be elsewhere); `NotificationsStatus` asks for the sources too. Email's new switch, whose label is long, went over the edge of a 720 pixel wide window; its text wraps now.

**The tests** [V]: five new classes, 59 new test methods and 79 cases: 49 in `CampertronUnitTests`, 16 in `CampertronGUITests`, 14 in `CampertronWebTests` (`../../test-coverage.md`). The shared form, the console's way, the desktop editor (its keyboard order, names, narrow window, Light and Dark, what the accessibility tree gives) and the web pages (the owner, the token, a foreign origin, a GET, two sessions, what no page holds). Every send is answered in memory; the credentials are made up for the test.
Expectations of existing tests changed only where PR 4 changed a sentence, a list, a menu's numbers or a tab order on purpose; `../../test-coverage.md` names each class. No test was removed, ignored or made explicit.
The first full run of the suites found one expectation more: `DocumentedExamplesTests` knew two variables, and the guide's new section names Pushover's two. It now also accepts those two, in that guide only; a misspelled one there, and one named in another guide, each failed it on a copy.

**The negative controls** [V]. Five of the first forty were not seen at first: email's password file said as an error with email off, email's switch in two guided setups, a search's file shown with settings in the console, one variable asked for both credentials. Each got a test and was run again with it; the table has the second result. (QC01 on, each a defect put into one file of a copy, never committed, the suite it belongs to rebuilt and its settings, form, console and page classes run; TS01 on, a defect in a document or in a place a later pull request owns, the record classes and `check-docs.sh` run; inside the containment, 0 packets beyond loopback and 0 DNS packets in each):

| Control | The defect | What failed |
|---|---|---|
| QC01 | a saved credential put into its field | 7 failed: `AChangeOnDisk_IsShownByACleanForm_AndAConflictForAnEditedOne` and 6 more |
| QC02 | a saved credential in the sentence that says it is stored | 14 failed: `AChangeOnDisk_IsShownByACleanForm_AndAConflictForAnEditedOne` and 12 more |
| QC03 | one removal takes both credentials out | 2 failed: `Remove_TakesTheCredentialOut_WithSave_AndNothingElse` and 1 more |
| QC04 | an empty box takes the stored credential out | 2 failed: `AnEmptiedBox_KeepsTheStoredCredential` |
| QC05 | a credential entered turns Pushover on | 1 failed: `TheSwitch_IsTheUsersOnly` |
| QC06 | a search under the name not recognized by the form | 3 failed: `ASearchNamedPushoverYaml_IsNeverShownOrWrittenAsSettings_AndStopsNothingElse` and 2 more |
| QC07 | a Pushover that is on and not used not said in its form | 4 failed: `TheForm_FollowsTheOutputTheGeneralFormShows_AndTheSavedOne` and 1 more |
| QC08 | the file's problem an error with Pushover off | 1 failed: `ACredentialsFileThatIsNotThere_IsSaid_AnErrorOnlyWhileItIsUsed_AndNeverBlocksSave` |
| QC09 | the file's removal leaves an empty path | 2 failed: `ACredentialsFile_IsSetByItsPathOnly_TakenOutWithItsButton_AndNeverOpened` and 1 more |
| QC10 | a credential kept with the spaces around it | 2 failed: `AnEmptiedBox_KeepsTheStoredCredential` and 1 more |
| QC11 | Pushover's button sends ntfy's test | 5 failed: `AFailedTest_IsSaidByItsKind` and 4 more |
| QC12 | a test offered for a search under the name | 1 failed: `ASearchNamedPushoverYaml_IsNeverShownOrWrittenAsSettings_AndStopsNothingElse` |
| QC13 | a test offered with unsaved changes | 1 failed: `TheTest_SendsTheSavedFile_OnlyWhenNothingIsUnsaved_AndSaysTheResult` |
| QC14 | a cancellation not passed on to the test | 1 failed: `AFailedTest_IsSaidByItsKind` |
| QC15 | Notifications not offered | 6 failed: `ChangingOutput_ChangesNoProvidersFile` and 5 more |
| QC16 | email's line shown for every Output | 2 failed: `TheProvidersLines_SayEachOnesState_EmailsOnlyWhereItsSwitchDecides` and 1 more |
| QC17 | a Pushover that is on and not used not said under Output | 1 failed: `TheProvidersLines_SayEachOnesState_EmailsOnlyWhereItsSwitchDecides` |
| QC18 | email's password file an error under Notifications with email off | 1 failed: `ThePasswordFilesProblem_IsAnErrorOnlyWhereTheMonitoringReadsIt` |
| QC19 | email's switch shown on always | 4 failed: `Notifications_CanBeSaved_OnlyOnceAProviderIsOn` and 3 more |
| QC20 | email's switch never written | 2 failed: `Notifications_CanBeSaved_OnlyOnceAProviderIsOn` and 1 more |
| QC21 | the console's summary accepts a Pushover without credentials | 2 failed: `TheInteractiveSummary_SaysWhetherTheStartWouldAcceptNotifications` and 1 more |
| QC22 | a credential written to the terminal | 6 failed: `TheNotificationsCode_ReachesTheSharedEmailAndNtfyForms_AndNothingThatParsesWritesSendsOrMonitorsByItself` and 5 more |
| QC23 | email's switch in the console's guided setup | 1 failed: `TheEmailStep_IsTheNotificationsForm_ItsSaveAndContinueSavesThroughTheFlow_AfterAy_ThenTheSearchIsNext` |
| QC24 | the console's test without a question | 5 failed: `TheTestEmail_IsTheFormsOwn_SentOnceAfterAy_WritingNothing_AndStartingNoMonitoring` and 4 more |
| QC25 | the console shows settings for a search under the name | 1 failed: `ASearchNamedPushoverYaml_IsSaid_AndHasNothingToChange` |
| QC26 | a variable's value in its line | 1 failed: `TheSourcesAndTheVariables_AreSaidInOrder_NeverAValue` |
| QC27 | email's switch in the desktop GUI's guided setup | 1 failed: `Step2_IsTheSettingsTabsEditor_AndSaveAndContinueSavesThroughTheForm_Once` |
| QC28 | a credential's box in the desktop GUI not masked | 2 failed: `ATypedCredential_IsNotReadBackNorCopied` and 1 more |
| QC29 | the token's variable asked for both credentials in the desktop GUI | 2 failed: `EachCredentialsVariable_IsSaidAsSetOrNot_NeverItsValue` |
| QC30 | the desktop GUI's settings card shown for a search under the name | 1 failed: `ASearchNamedPushoverYaml_ShowsWhy_AndNoSettingToEdit` |
| QC31 | the providers' lines missing in the desktop GUI | 2 failed: `ASearchNamedPushoverYaml_ShowsWhy_AndNoSettingToEdit` and 1 more |
| QC32 | the desktop GUI's test only while Pushover is on | 1 failed: `TheTest_IsSentOnTheClickOnly_OnAWorkerThread_AndItsResultIsSaid` |
| QC33 | a saved credential in an attribute of the page | 13 failed: `ACredentialsFile_IsSetByItsPath_AndItsButtonTakesItOut` and 8 more |
| QC34 | the page's removal takes any key | 1 failed: `AnActionThePageDoesNotOffer_ChangesNothing` |
| QC35 | the page shows settings for a search under the name | 1 failed: `ASearchNamedPushoverYaml_IsSaid_WithNothingToChange_AndNeverWritten` |
| QC36 | email's switch in the web UI's guided setup | 1 failed: `EmailsSwitchAndOutputNotifications_AreSetOnThePages_AndTheGuidedSetupKeepsTheSwitchAsItIs` |
| QC37 | the web UI without Pushover's page | 15 failed: `ACredentialsFile_IsSetByItsPath_AndItsButtonTakesItOut` and 10 more |
| QC38 | the settings pages without their antiforgery token | 2 failed: `ThePage_NeedsTheOwner_AndEveryChangeItsToken` and 1 more |
| QC39 | the token's variable asked for both credentials in the web UI | 1 failed: `ThePage_SaysItsSourcesInOrder_AndOnlyWhetherTheVariablesAreSet` |
| QC40 | the providers' lines missing in the web UI | 1 failed: `ThePage_SaysItsSourcesInOrder_AndOnlyWhetherTheVariablesAreSet` |

| Control | The defect | What failed |
|---|---|---|
| TS01 | a quotation of D204 changed | 1 failed: `D204_QuotesTheInstruction_AndD202AndD203StayAsTheyWereWritten` |
| TS02 | D203's record changed | 2 failed: `D204_QuotesTheInstruction_AndD202AndD203StayAsTheyWereWritten` and 1 more |
| TS03 | the stored credential's sentence wrong in §54 | 1 failed: `WhatTheRulesAndTheGuideSayOfTheForms_IsTheCodes` |
| TS04 | the form's sentence changed, §54 as it was | 1 failed: `WhatTheRulesAndTheGuideSayOfTheForms_IsTheCodes` |
| TS05 | PR 5 no longer called not authorized | 2 failed: `TheSite_NamesV070_AndItsEarlierUpdatesAreDeployed_WithOnlyTheUnraidMilestonesRecordsAuthorized`, `check-docs`: `state.marker` |
| TS06 | PR #276 said to be merged | 1 failed: `PR275sCompletion_IsRecorded`, `check-docs`: `state.marker` |
| TS07 | Pushover said to be supported | 3 failed: `TheCurrentState_AuthorizesPR4Alone_AndGrantsNoGatedStep`, `check-docs`: `state.marker` |
| TS08 | CI #632 said to have been run again | 1 failed: `PR275sCompletion_IsRecorded` |
| TS09 | Pushover's service said to have been asked | 1 failed: `RecordHZ_FollowsHY_NamesItsApprovalAndItsLimits_AndHasNoPlaceholderOrPrivateValue` |
| TS10 | the next free record label not moved | 8 failed: `TheRoutesAndLabels_NameRecordHB_AndTheNextFreeLabels`, `check-docs`: `id.next-free` |
| TS11 | the guide's section without its mark | 2 failed: `TheGuidesSection_SaysItIsNotPublished_AndWhatWorksAndWhatDoesNot` and 1 more |
| TS12 | a version named in the guide | 1 failed: `TheGuidesSection_SaysItIsNotPublished_AndWhatWorksAndWhatDoesNot` |
| TS13 | the guide's transfer limit left out | 1 failed: `TheGuidesSection_SaysItIsNotPublished_AndWhatWorksAndWhatDoesNot`, `check-docs`: `state.marker` |
| TS14 | the package's format raised to 2 | 5 failed: `TheSettingsTransfer_IsFormat1Still_AndTheTestIsSentInOnePlace` and 4 more |
| TS15 | a moved line changed | 2 failed: `TheLabelsAndTheRoutes_NameRecordHZ_D204AndSection54_AndTheMovedTextIsKept` and 1 more |
| TS16 | a sender named in the web UI's own code | 2 failed: `TheSettingsTransfer_IsFormat1Still_AndTheTestIsSentInOnePlace` and 1 more |
| TS17 | a new test class missing from `test-coverage.md` | 2 failed: `check-docs`: `test.count`, `test.project` |
| TS18 | §54's index row naming the wrong file | 1 failed: `TheLabelsAndTheRoutes_NameRecordHZ_D204AndSection54_AndTheMovedTextIsKept`, `check-docs`: `link.anchor` |
| TS19 | the word Pushover in an example | 1 failed: `NothingOfPushover_IsInTheImageTheExamplesTheSiteTheReadmeOrAnotherGuide` |

**The size** [V]: 926 product lines added and 133 removed, in `CampertronLibrary`, `CampertronGUI` and `CampertronWeb`; with PR 2's 440 and PR 3's 1,447 the release has about 2,813, below the plan's warning at 5,000, and this pull request is below 2,000. No new project, package, settings file, port or workflow change.

**The validation** [V] (Linux x64, the .NET SDK 11.0.100, Chrome 158): clean Debug and Release builds with 0 errors and the same 43 warnings; the three suites inside `run-contained.sh` in both configurations: 6,747 unit (6,703 passed, 44 skipped), 972 GUI (all passed) and 1,027 web (1,021 passed, 6 skipped), 8,746 in all, 0 failed; 0 packets beyond loopback and 0 DNS packets in each, no process and no listening socket left.
The Windows job's filter, run here in Release with a fresh data folder: 2,019 selected as before, 1,980 passed, 39 skipped, and the folder stayed empty.
`check-docs.sh` 0 errors, its tests 113 passed; `test-release-policy.sh` 1,034 passed; `run-contained.sh --self-test` passed.
No real credential was read, no real settings file was opened, and no email or notification was sent, to Pushover or anyone.

**The records** [V]: this record; D204 (`../decision-log-d181.md`, `../../decisions.md`), D202 and D203 unchanged; business-rules-settings §54 and what its older sections say of the interfaces; ER-55 and ER-39; `../../architecture.md`, `../../repository-map.md`, `../../feature-inventory.md`, `../../console-to-gui-map.md`, `../../business-rules.md`, `../../business-rules-gui.md`; `../../v0.7.1-plan.md`; `../../current-state.md`, `../../README.md`, `../../task-routing.md`, `../README.md`, `../../../../CLAUDE.md` (two lines); `../../build-and-test.md`, `../../test-coverage.md`, `../../maintainer-procedures.md`; and one marked section of `../../../notifications.md`, which says that no published version has this yet.
The core (`../../../../CLAUDE.md`, the router, `../../current-state.md`) has 92,200 characters, 91,537 before: 33,800 below the tests' cap of 126,000 and 47,800 below the policy's limit of 140,000.

**Owed** [V]: this pull request's checks, merge, post-merge CI and cleanup, to the next record (§IA) and not in a pull request of their own. `v0.7.1`'s PR 5 starts only after Microsoft 365 Copilot's review and with its own approval. TD-79, TD-91 and TD-92 are open.

**What stays uncertain** [I]: Pushover was met by stand-ins only, on Linux x64, and the interfaces by headless windows, a headless browser and scripted terminals: no screen reader, no macOS or Windows window, no person's hands. Whether the forms' sentences make the two ways to say "email" understandable, the plan's own risk, is for the maintainer's test of a candidate. The Windows job's class list, which only a workflow change can extend, names none of the new classes: on Windows and macOS nothing of the new forms ran.

**The text moved from the core** (each block as it stood at `8d16867`, unchanged):

- **The top: Last verified; `../../current-state.md`** (line 5; 238 bytes, SHA-256 `4536901c759e77b2439683dbd241d7feca7d2905b25a9e8728471e03dfeb8f9a`):
  > Last verified: 2026-12-17 UTC (after `v0.7.1`'s PR 3, Pushover in the library and `outputTo: Notifications`, §HY; earlier ones: §HX back to §DE; former text: §HY). Update this file in the same pull request as any change it describes.
- **Repository: `master`; `../../current-state.md`** (line 9; 813 bytes, SHA-256 `a98c458c39de4fdd17e16ac0b903f9ccfa8de289111deb9c7d53ce353b6118ea`):
  > - `master` is `v0.7.0`'s source commit `d3a5d87` (tree `6b2ce4db…`; PR #266's merge) plus its publication's records (§HQ), a GUI test's correction (TD-93, §HR), the README's publication-time edits (§HS), the site's update (§HT), `v0.7.1`'s decisions and plan (§HU) and its first product change, the shared notification infrastructure (§HV), unreleased, which changes nothing a user can see. After it a web test's correction (TD-95, §HW) and the first change a user can meet, unreleased too: an ntfy server that stalls in its answer no longer holds a notification past `timeoutSeconds` (TD-94, §HX). Then Pushover in the shared library, `outputTo: Notifications` and email's own switch (D203, §HY), unreleased too and by hand-written files only: no interface offers them before PR 4. Former text: §HY.
- **Repository: the validation baseline; `../../current-state.md`** (line 12; 384 bytes, SHA-256 `dbf985ef301c47732c6099aa882520796fb2a0c4351d74cef156e32efe0cf031`):
  > - The .NET validation baseline since §HY: 8,667 tests (6,698 unit, 956 GUI, 1,013 web; inside `.github/test-network/run-contained.sh` 50 skipped: 30 Windows-only, twenty that run only in an isolated network namespace), 0 errors and 43 warnings at 43 sites (32 identities), 1,034 release-policy cases and 113 documentation-policy tests (in CI 112 and one skipped). Former text: §HY.
- **§Changes on `master` since `v0.7.0`: the merges; `../../current-state.md`** (line 38; 156 bytes, SHA-256 `33a65f1f170dea71f7ec3cb220c09ec6e07449c7d94df4333fa25cc197bb540b`):
  > PR #274's merge and its post-merge CI #631, which passed, are recorded in §HY; PR #275's merge is owed to the next record. The earlier ones: §GF to §HX.
- **Roadmap position: `v0.7.1`; `../../current-state.md`** (line 73; 784 bytes, SHA-256 `d05d731d8d1ef98922f998cbf5dc0b90dfb3f8fa120254d01e1d503c6bff64a7`):
  > - **`v0.7.1`, the shared notification infrastructure and Pushover, is next** (D202, 2026-12-16, §HU; `v0.7.1-plan.md`): one small shared infrastructure for email, ntfy and Pushover, the only new provider; `outputTo: Notifications`; `Pushover.yaml`; the existing credential rules; every interface and the container; Export, Import and Beam by a versioned format. Six pull requests in order, each with its own approval; PR 1 (PR #271, §HU) is the decisions and the plan; PR 2 (PR #272, §HV) the shared infrastructure; PR 3 (PR #275, §HY, D203) Pushover in the library and the unattended monitoring. Not made: every interface for it (PR 4), Export, Import and Beam (PR 5), the user documentation (PR 6). No candidate comes from a `master` between them. Former text: §HV, then §HY.
- **Roadmap position: authorized now, not authorized and what is next; `../../current-state.md`** (lines 74 to 76; 1,717 bytes, SHA-256 `864502093b6ca9c5177040d08ae5070860fc9addfad1be75ded0d346223b583a`):
  > - Authorized now (the maintainer's approval, by the instruction of 2026-12-16 UTC, after Microsoft 365 Copilot's review and acceptance of PR #274): `v0.7.1`'s PR 3, Pushover's shared-library configuration, validation, delivery and test-send infrastructure with `outputTo: Notifications` and email's own switch, its tests and its records (D203, §HY), its pull request and its merge; then stop for Microsoft 365 Copilot's review.
  >   Not authorized and not begun: `v0.7.1`'s PR 4 and every later one, an editor, page or menu for Pushover, a change of the settings transfer or of its format, another provider, any other product code, a rerun, another dispatch, publication recovery, a replaced asset, a moved or recreated tag, a candidate, another version, a change of published notes, a workflow change, a site change, a manual Pages run, a deployment's recovery, a DNS, Cloudflare or Pages setting, a change of the container, of `campertron-unraid`, its template or the listing, a resubmission, contact with Community Applications, a forum post, a hosted setting or ruleset, installer work, any later version's work and an announcement. Former lines: §HY.
  > - Next: Microsoft 365 Copilot's review of PR 3's report; then, with the maintainer's own approval, PR 4, the interfaces (`v0.7.1-plan.md` §What PR 3 leaves for PR 4 and PR 5). If wanted, each with its own approval: the guides' two example versions and TD-91's and TD-92's corrections. What follows `v0.7.1` is §Roadmap boundaries' (D202); nothing later is pulled forward. The public announcement stays deferred (no version assigned, D169). Later, with its own approval: the containment for `release.yml`'s verify job, if wanted (D153 (6)). Former lines: §HY.
- **Open risks: Pushover; `../../current-state.md`** (line 122; 300 bytes, SHA-256 `2978ccdc58bfd0488e4df72889a365944f7c480152d796b5133e10497b17f44f`):
  > - **Pushover (§HY), unreleased:** only its stand-ins were asked, on Linux x64; its service, a real account's limits and a real message were never tried, and can't be before a candidate. Until PR 4 and PR 5 it is usable by hand-written files only, and a settings package refuses what it can't carry.
- **Roadmap boundaries: `v0.7.1`; `../../current-state.md`** (line 146; 439 bytes, SHA-256 `e98c9b2cde6bf003697a89c9dc939bcca8d408b143daeefa461aae3afb7cf8a2`):
  >   `v0.7.1` Shared notification infrastructure and Pushover (D202, 2026-12-16, §HU; `v0.7.1-plan.md`): email, ntfy and Pushover, the only new provider, on one small shared infrastructure, in every interface, the container, Export, Import and Beam. Its decisions and plan (§HU), its shared infrastructure (§HV) and Pushover's library part (§HY) are made; its interfaces, transfer and documentation are not. Former text: §HV, then §HY.
- **The authority map: `v0.7.1`; `../../README.md`, the router** (line 43; 464 bytes, SHA-256 `638f0dfbdfc72c8312b431aa0723a8c2b3e0859a27c57bfad98a8fad61e8c903`):
  > | `v0.7.1`, the shared notification infrastructure and Pushover (D202, D203; PR 1, its decisions and plan; PR 2, the shared infrastructure; PR 3, Pushover in the library): the approved decisions, the scope, the provider selection's rules, the credentials, the interfaces, the transfer format's extension, the tests, the six pull requests, the risks, the points settled and what PR 4 and PR 5 need; its evidence: records §HU, §HV, §HX, §HY | `v0.7.1-plan.md` |
- **The router's maintenance: the next labels; `../../README.md`, the router** (line 84; 462 bytes, SHA-256 `79ae662306ded80ab48abc57160848ab8bd76daea7715c3bdc8fe3b19820beab`):
  > - New records take the next free label: decisions D204, technical debt TD-96, open questions #69, validation records §HZ, §IA and so on (in `history/validation/hq_v0.7.0.md`, started when `hi_v0.7.0.md` neared its size recommendation; each file is listed in `history/README.md` §Validation record index; a record is historical once written), engineering rules ER-56 (add its line to `CLAUDE.md` §Invariant index and to the routing table, `task-routing.md`).
