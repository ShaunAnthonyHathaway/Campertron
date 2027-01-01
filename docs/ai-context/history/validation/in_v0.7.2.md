# Validation records from §IN: `v0.7.2`

> **Historical record — not current authority.** Started on 2027-01-01 UTC by the records of `v0.7.2`'s PR 1 (PR #290), because `ih_v0.7.1.md`, the file of the records from §IH, nears its size recommendation (238,196 bytes of about 250 KB, `../../README.md` §Size budgets). Commands and statements here record what was run and found when each record was written; the current rules are the current documents (`../../README.md` §Authority map).

The records from §IN on. A label in these records (§A to §IM, §Release history, §Release workflow and the other named sections) keeps its meaning; `../README.md` §Label index says where it is now. §IH to §IM stay in `ih_v0.7.1.md`.

### IN. PR #289's completion, and `v0.7.2`'s decisions and plan: notifications to OpenClaw and to a generic webhook, and a monitoring no failed send stops (D211, D212)

2027-01-01 UTC, by the branch `v0.7.2/pr-1-decisions-and-plan` (PR #290). It records the maintainer's decisions for `v0.7.2` (D211, D212), writes its plan (`../../v0.7.2-plan.md`) and its place in the roadmap, and completes PR #289 (§IM), which could not record its own merge.
Documents and their tests only: no product, project, workflow, release-policy, Dockerfile, template, README, guide, example, release-notes or site file changed. Nothing of `v0.7.2` is implemented.
[V] marks what was read or run; [I] an inference.

**The approval** [V]: the maintainer, directly in a working session on 2027-01-01. The request: "new feature we need to put under 0.7.2, we need to add a new notifications that can go to openclaw". Four questions were asked with options; the answers: the hook type "Both, user picks"; the destination "Main session only"; delivered "When accepted"; the work's order "Plan PR first".
Then the maintainer asked whether OpenClaw differs from a generic webhook; the answer explained how, with the advice to keep OpenClaw a provider of its own. The maintainer's decision: "continue with openclaw, add generic webhook as well so we're adding 2 new providers in this release".
The pull request was opened with the plan as D211 left it (head `bd5ecbe1d92c1c80a74c6e12a87a89b852342008`), four questions and a stop. The maintainer's answers (D212): "1. yes 2. yes 3. yes 4. yes.", "It 100% must not stop monitoring if it fails." and the request to have the plan reviewed by Fable, another Claude model; then "all providers, a failed send should never stop monitoring" and "keep refusing to start if a provider's settings are unusable"; then, to the review's report with four suggestions, "yes, update the PR and have fable review it again"; and to the two questions left after the second review "1. no 2. a. no it should wait for 15 minutes b. it should have never been able to start as we established c.yes it should stop" (D212 (8)).
What neither decision settles is the plan's proposal, marked so and listed in its §Points to confirm. Not authorized: this pull request's merge before the maintainer's review, PR 2 and every later one, and each action `CLAUDE.md` §Approval boundaries names.

**The starting state** [V] (2027-01-01, before any change): GitHub's `master` = `origin/master` = the local `master` = `e8d60a2084be1db6a05a1c6ef6634031b4516fff`, PR #289's merge; no open pull request; GitHub has only the branch `master`; Latest release `v0.7.1`. The labels D211, D212 and §IN and the controls' prefix YP were free. The branch was made from GitHub's `master` in a worktree of its own.

**A. PR #289's completion** [V] (§IM's records; branch `v0.7.1/g10-closeout-records`, base `c9af0dc7536c5eb0813c4386fba0e959b8fccd1a`; 62 files, 692 lines added and 184 removed): two commits, `0bd165f0841284cd02c16ab0a46643a5d7df848f` (the records) and the head `b09e5ac4f75ce637866bf9d4254fb69d917d2c9d` (the tests).
- **Its checks:** CI #664 (51343953678, `pull_request`, attempt 1, 2026-12-23, 13:28:37 to 13:41:33 UTC) passed in both jobs: `Restore, build, test, vulnerability scan` (158622113176) and `Windows settings files (CM1 to CM3, CM5, CM6)` (158622112584; "Total 2326: passed 2261, failed 0, not executed 0").
  Its required job: `CampertronUnitTests` 7,005 passed and 44 skipped of 7,049, `CampertronGUITests` 978 of 978, `CampertronWebTests` 1,075 passed and 6 skipped of 1,081; `check-docs.sh` 0 errors and 216 warnings; no vulnerable package in the seven projects; its suites 0 packets beyond loopback, the containment's self-test with its own six deliberate ones.
- **The merge:** on 2026-12-23 at 13:42:25 UTC as `e8d60a2084be1db6a05a1c6ef6634031b4516fff` (parents `c9af0dc` and `b09e5ac`, tree `438917aed899c911f451613a9fcad03bce334c81`).
- **Its post-merge CI:** CI #665 (51346742398, `push`, attempt 1, 13:42:28 to 13:56:26 UTC) passed in both jobs (158631652925 and 158631653627) with CI #664's totals. It changed no file of `site/` and started no Pages run: Pages' last run is still #8, Release's last run #276.
- **The cleanup:** its branch is deleted on GitHub. §IM owed these checks, this merge and its post-merge CI to the next record; they are here, and nothing in §IM needed a correction.

**B. OpenClaw's documentation** [V] (read on 2027-01-01; no gateway was called, and none was available): https://docs.openclaw.ai/gateway/config-hooks and https://docs.openclaw.ai/automation/cron-jobs/webhooks. What the plan uses of it is in its §What OpenClaw accepts.
Two findings shaped the plan. An agent run's text is marked as external content and a wake event's is not, so a wake event gets a shorter text and cleaned names. Accepting a run may take up to 15 seconds, so a shorter time limit can end in a second announcement of the same opening.

**C. The code the plan builds on** [V] (read at `e8d60a2`, nothing changed): the one ordered list of providers, `Notifications.Senders`, and its one delivery; the bounded request, `NotificationHttp.Send`; the shared text, `OpeningsMessages`; ntfy's server rule and time limit (`NtfyEndpoint`: 1 to 120 seconds, 30 by default, http with a warning); Pushover's name rule (`ConfigFiles.KindOf`); the settings package's formats 1 and 2 (`TransferFormat`), whose reader refuses a kind it does not know. No file named OpenClaw or a webhook before this record.

**D. The plan's reviews** [V] (Fable, read only; its reports are not kept in the repository). The first read the plan as first pushed, with the maintainer's words above. Its main findings were checked in the code at `e8d60a2` and in OpenClaw's documentation before they were used:
- `MonitoringService.ReportCheck` records the check's other hits after `Notifications.Deliver` returned, so a delivery that only stopped throwing would mark openings nobody was told of. The plan's rule for `Camp.History` comes from it.
- `NotificationHttp.Send` reads each 2xx answer's body and refuses more than 64 KiB; the webhook's status alone decides instead.
- OpenClaw asks for a wake text the sender controls, and offers an idempotency key for agent runs; the first plan followed neither.
- `Prepare` runs outside `Deliver`'s guard.

The second read the revised plan. It found the first review's findings handled, no opening lost without a word by the monitoring's own rules, and two rules to change:
- A wait for the provider alone let one message that is always refused delay good ones. The plan now treats a refused message apart from a provider that fails.
- A key and an `id` made from the openings would let a receiver drop a night that closed and opened again, and a second test. They now belong to one delivery.

Its wording findings are in the plan too: when the hourly warning is due, when the check's other hits are recorded, what a check says while openings wait, when an opening is judged undelivered, and the order of a retry. Its own points for the maintainer are in §Points to confirm.
The revision had claimed that a retry would send delivered openings again. Read again in the code, that was wrong: a search's openings leave out the notified ones (`AvailabilityApi.FilterData`), and only email's messages without openings (D57) would repeat. The plan says so now. After it came the maintainer's last answers (D212 (8)): the wait after a block is the plan's newest section. In the code, the search files are read once, at the start, and only their dates are made again (`Load.RegenerateSearchDates`), so the question about an unusable search file named a case a running monitoring can't meet. The plan as it stands after these corrections and answers was not reviewed a third time.

**E. The documents** [V]: D211 and D212 with their index rows, the "Changed by" of D76, D83 and D202, and the plan; the roadmap's order, its boundaries and the current state's position; the router's row, the task route, the settings rules' sentence about other providers, `v0.7.1`'s plan's next step, the history index with this new file, the counts.
`CLAUDE.md` is unchanged: its product rule about a failed send describes the code until the plan's PR 2, which changes both.
The README, the guides and the site keep saying that email, ntfy and Pushover are the only notifications: it is true until the release, and the plan's PR 7 and the site's own approval change it.

**The tests** [V]: `CampertronUnitTests`' new class `V072PlanTests`, 14 tests, 19 cases (read-only, `function/Base`): no current document says that either provider works or that `v0.7.2` is made; D211 and D212 in the maintainer's words and their index; the plan's decisions, scope, failed send, requests, secrets and pull requests, its own rules marked as proposals; no provider of either name in the code; PR #289's completion; the current state; the labels, the core and the 8 moved blocks by their SHA-256.
51 record classes changed without a change of their number (`PublicationTests`, which gains `RecordIN` and `MovedIN`, and the others): the labels later records take, the decisions' range, the new file, and the text this record moved, read from its blocks. No test was removed, ignored or made explicit.

**The negative controls** [V] (each a defect put into a copy of this branch's working tree, never committed, then the record classes run inside `.github/test-network/run-contained.sh` and `check-docs.sh` in the same copy, each against the clean copy's run):

| Control | The defect | Seen |
|---|---|---|
| YP01 | the plan marks the separate handling of a refused message as the maintainer's decision | 1 record test failed (`ThePlan_SaysWhatAFailedSendDoes_ForEveryProvider_AndLosesNoOpeningSilently`); `check-docs.sh` 0 errors |
| YP02 | the settings rules claim support for OpenClaw already | 1 record test failed (`NoCurrentDocument_SaysThatAPlannedProviderWorks_OrThatV072IsMade`); `check-docs.sh` 0 errors |
| YP03 | the current state authorizes PR 1's merge without the review | 3 record tests failed (`TheCurrentState_AuthorizesPr1Alone_AndNoMergeBeforeTheReview`, `TheLabelsAndTheCore_NameRecordIN_AndTheMovedBlocksAreVerified` and 1 more); `check-docs.sh` 1 error (`state.marker`) |
| YP04 | `v0.7.2` stands after `v0.8.0` in the roadmap's order | 1 record test failed (`TheRoadmap_IsTheSameOrder_InThePlansFile_TheCurrentState_TheDecisionAndTheAnswer`); `check-docs.sh` 0 errors |
| YP05 | D211 without the maintainer's words for the second provider | 1 record test failed (`D211_IsInTheMaintainersWords_Indexed_AndD202StaysAsItWasWritten`); `check-docs.sh` 0 errors |
| YP06 | one character of a moved block changed in §IN | 2 record tests failed (`TheCurrentState_SaysG10Done_AuthorizesTheseRecordsAlone_AndNothingAfterThem`, `TheLabelsAndTheCore_NameRecordIN_AndTheMovedBlocksAreVerified`); `check-docs.sh` 0 errors |
| YP07 | PR #289's merge commit written wrongly in §IN | 1 record test failed (`RecordIN_StartsItsFile_CompletesPr289_AndHoldsNoPlaceholderOrPrivateValue`); `check-docs.sh` 0 errors |
| YP08 | a product file names `OpenClaw.yaml` | 1 record test failed (`NoProductFile_NamesThePlannedProviders`); `check-docs.sh` 0 errors |
| YP09 | the router still gives D212 as the next decision | 42 record tests failed (`D188_IsRecordedIndexedAndRouted_AndAmendsD148D154AndD187WithoutRewritingThem`, `D189_IsRecordedIndexedAndRouted_AndRefinesTheSendStepOnly` and 40 more); `check-docs.sh` 1 error (`id.next-free`) |
| YP10 | the plan drops the address of a webhook as a secret | 1 record test failed (`ThePlan_KeepsTheScope_AndTheSecretsRules`); `check-docs.sh` 0 errors |
| YP11 | D212 without the maintainer's words for every provider | 1 record test failed (`D212_IsInTheMaintainersWords_Indexed_AndTheCodesRuleStaysUntilPr2`); `check-docs.sh` 0 errors |
| YP12 | the plan records a check's other hits also when an opening was left undelivered | 1 record test failed (`ThePlan_SaysWhatAFailedSendDoes_ForEveryProvider_AndLosesNoOpeningSilently`); `check-docs.sh` 0 errors |
| YP13 | the plan lets a provider that can't be used be skipped at the start | 1 record test failed (`ThePlan_SaysWhatAFailedSendDoes_ForEveryProvider_AndLosesNoOpeningSilently`); `check-docs.sh` 0 errors |
| YP14 | the current state no longer says that the code keeps D76's rule until PR 2 | 2 record tests failed (`D212_IsInTheMaintainersWords_Indexed_AndTheCodesRuleStaysUntilPr2`, `TheLabelsAndTheCore_NameRecordIN_AndTheMovedBlocksAreVerified`); `check-docs.sh` 0 errors |
| YP15 | the plan ends the monitoring after a block | 1 record test failed (`ThePlan_WaitsAfterABlock_AndEndsOnlyForAHistoryItCantWrite`); `check-docs.sh` 0 errors |

YP07 was seen by no test at first: the merge's commit stands twice in this record, and the test looked for it anywhere. The test now reads the merge's whole sentence. All fifteen were run on the revised plan, with the maintainer's last answers. The clean copy: 993 record tests passed, `check-docs.sh` 0 errors.

**The validation** [V]:
- **Builds** (the SDK 11.0.101, `Campertron.sln`, not incremental): Debug and Release, each 0 errors and 43 warnings, as before.
- **The suites**, on the revised plan (Debug, each inside `.github/test-network/run-contained.sh`, its counters 0 packets beyond loopback and 0 DNS packets): `CampertronUnitTests` 7,024 passed and 44 skipped of 7,068; `CampertronGUITests` 978 of 978; `CampertronWebTests` 1,075 passed and 6 skipped of 1,081.
  Before the pull request was opened, a first run had one web test fail by the run's own doing: `TheWindow_OpensForTheCommandOnly_VerifiedFirst_AndClosesVerified` asserts that a command has SIGINT and SIGQUIT at their defaults, and the suites were background jobs of a script, for which the shell ignores both. This run set both to their defaults.
- **The policies:** `check-docs.sh` 0 errors and 222 warnings (recommendations; 216 before), its tests 118 of 118; the release policy's 1,045 of 1,045. No vulnerable package in the seven projects.
- **After the suites** only this record's text changed (the controls, this validation); the 993 record tests and `check-docs.sh` were run again and passed.
- **CI** passed in both jobs (run 53197868350) on the pull request's first head, `bd5ecbe`, before the revision (D212).

**What this record owes to the next:** PR #290's checks, its merge, its post-merge CI and its cleanup.

**The core** [V]: `CLAUDE.md` with its two imports, 97,153 characters before this record and 98,747 after it: 41,253 below the limit of 140,000, 27,253 below the records' own 126,000.

**The text moved out of the core** (each block unchanged, its lines as they stood at `e8d60a2`; the SHA-256 is of the text with its last line break):
- **The top: Last verified; `../../current-state.md`** (line 5; 255 bytes, SHA-256 `4f9b49dd7124e0a2e4c0b22007aec53d5f3f7cb99258ecd4d4fe00a9bd5adb28`):
  > Last verified: 2026-12-23 UTC (after the site's deployment for the published `v0.7.1`, checked live, and `v0.7.1`'s closeout, §IM; earlier ones: §IL back to §DE; former text: §IM). Update this file in the same pull request as any change it describes.

- **Repository: `master`; `../../current-state.md`** (line 9; 317 bytes, SHA-256 `fd90ed094b895ad127b260af74bd735efee0582c672923befbbcf6963094111d`):
  > - `master` is `v0.7.1`'s source commit `5594ee5` (tree `4edda0e8…`; PR #285's merge) plus its publication's records (§IJ), the README's publication-time edits (§IK), the site's update (§IL) and its deployment's record with `v0.7.1`'s closeout (§IM): documents, the site and their tests only. Former text: §IM.

- **Repository: the validation baseline; `../../current-state.md`** (line 12; 384 bytes, SHA-256 `b4f1926637e4c067f69ac8647cb96d858991c245842d36281eb40a425307d7cd`):
  > - The .NET validation baseline since §IM: 9,108 tests (7,049 unit, 978 GUI, 1,081 web; inside `.github/test-network/run-contained.sh` 50 skipped: 30 Windows-only, twenty that run only in an isolated network namespace), 0 errors and 43 warnings at 43 sites (32 identities), 1,045 release-policy cases and 118 documentation-policy tests (in CI 117 and one skipped). Former text: §IM.

- **§Changes on `master` since `v0.7.1`: the merges; `../../current-state.md`** (line 33; 227 bytes, SHA-256 `51ac99180e4785aa12d3a643129be9219feb5ce45550b2dea0ff01d311d32895`):
  > PR #288's merge, its post-merge CI #663 and the Pages deployment its merge started, each a success, are recorded in §IM; PR #289's merge, which changes no site file, is owed to the next record. The earlier ones: §GF to §IL.

- **Roadmap position: authorized now, not authorized and what is next; `../../current-state.md`** (lines 76 to 78; 1,870 bytes, SHA-256 `2adaff8da10a41010606f63ebe5727942557a0eecb8b632fcd4bc3e342853a46`):
  > - Authorized now (the maintainer's instruction of 2026-12-23 UTC for G10's final records, after Microsoft 365 Copilot's review of §IL's report): the record of PR #288's completion, its Pages deployment and the live site's check, and `v0.7.1`'s closeout (§IM), with the current state and the record tests, their pull request and its merge, which changes no site file and starts no deployment; then stop for Microsoft 365 Copilot's review.
  >   Not authorized and not begun: a site change, another deployment or a deployment's recovery, a change of the guides, the examples or the documentation policy's checks, a rerun, another dispatch, publication recovery, a replaced asset, a moved or recreated tag, a change of published notes, of the published release or of its images, another candidate or version, any dependency change, any product code, any workflow or release-policy change, a manual Pages run, a DNS, Cloudflare or Pages setting, a change of the container, of `campertron-unraid`, its template or the listing, a resubmission, contact with Community Applications, a forum post, a hosted setting or ruleset, installer work, any later version's work and an announcement. Former lines: §IM.
  > - Next: Microsoft 365 Copilot's review of this pull request's report. `v0.7.1`'s ten gates are done and recorded; only this pull request's own checks and merge are owed, to the next record, and nothing after them is authorized. The maintainer's tests of #274 are not itemized, so no record says that a real Pushover account, the forms on Windows or two physical computers were used (§Open risks); the published notes say only what the automated tests did of them, and the maintainer's testing in the report's words (D210), and since §IK the README's limitation and since §IL the site's say it in the notes' words. macOS only by the release's own starts, no Mac needed.

- **Roadmap boundaries: the other notification providers; `../../current-state.md`** (line 159; 337 bytes, SHA-256 `b66391deb570d8f4bd138ea5da2bfde561bf9dc73527d74e6818620a6229b63f`):
  >   No other notification provider is planned (D202): none unless users request it or the maintainer explicitly approves it. Later, with no version assigned (D79): a built-in HTTPS server, several users, an installable web app (the desktop GUI's guided path is `v0.4.0`'s since D114). This list's former text: §EX, §FM, §FN, then §HU.

- **The router: the decisions' row; `../../README.md`, the router** (line 30; 370 bytes, SHA-256 `aaef4a91fb6c2c8e64b82559aa7aaa8c052e42c5b0a97ca1a95af15f1467fc72`):
  > | Decisions and recommendations: each one's status, what changed it and its current rule | `decisions.md` (the index of D1 to D210 and R1 to R8; the complete records are historical, in `history/decision-log.md` up to D78, `history/decision-log-d79.md` from D79 to D131, `history/decision-log-d132.md` from D132 to D180 and, after them, `history/decision-log-d181.md`) |

- **The router's maintenance: the next labels; `../../README.md`, the router** (line 84; 463 bytes, SHA-256 `00465e707caebe985b71905c8cc7224eef6fe2008b9fe33c0d533a17190f845a`):
  > - New records take the next free label: decisions D211, technical debt TD-101, open questions #69, validation records §IN, §IO and so on (in `history/validation/ih_v0.7.1.md`, started when `ia_v0.7.1.md` passed its size recommendation; each file is listed in `history/README.md` §Validation record index; a record is historical once written), engineering rules ER-56 (add its line to `CLAUDE.md` §Invariant index and to the routing table, `task-routing.md`).
