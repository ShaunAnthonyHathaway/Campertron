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

### IO. PR #290's completion, and `v0.7.2`'s PR 2: a failed send and a block by recreation.gov never stop the monitoring (D212)

2027-01-01 UTC, by the branch `v0.7.2/pr-2-failed-send` (PR #291). It implements what D212 decided for every provider and for a block, as `../../v0.7.2-plan.md` §What a failed send does (PR 2) and §A block by recreation.gov (PR 2) say, and completes PR #290 (§IN), which could not record its own merge.
Product code in the library, the desktop GUI and the web UI, their tests, `CLAUDE.md`'s product rule, the rules, five guides and the records. No new provider, setting, file, package, workflow, container, example, README or site change.
[V] marks what was read or run; [I] an inference.

**The approval** [V]: the maintainer's "yes" of 2027-01-01, in the working session, to the question whether to merge PR #290 and to start building PR 2, the change that keeps monitoring running when a notification fails or recreation.gov blocks requests. It settles no open point by itself, so no decision is recorded; the plan's three points about PR 2 stay for its review. Not authorized: this pull request's merge before that review, PR 3 and every later one, and each action `CLAUDE.md` §Approval boundaries names.

**A. PR #290's completion** [V] (§IN's records; branch `v0.7.2/pr-1-decisions-and-plan`, base `e8d60a2084be1db6a05a1c6ef6634031b4516fff`; 67 files, 916 lines added and 250 removed): six commits, `8d1d80dbba539f81534fed211b3810f7822f569c`, `bd5ecbe1d92c1c80a74c6e12a87a89b852342008`, `28365cdb34eeb9b6b3e024221b57b7adec802008`, `c8693e9d0b76c9fc43a4192cdeb4bc88595880af`, `1a6d41a68b21c5b79530e0db35419bb7cec788dc` and the head `6dde5bf1dc005917ae32891a2cb2c7051d8b8149`.
- **Its checks:** CI #666 (53197868350) on `bd5ecbe`, CI #667 (53201607553) on `c8693e9` and CI #668 (53203420504) on the head, each `pull_request`, attempt 1, passed in both jobs. CI #668 (21:37:29 to 21:51:26 UTC; jobs 164755546721 and 164755546348): 7,024 passed and 44 skipped of 7,068, 978 of 978, 1,075 passed and 6 skipped of 1,081; "Total 2326: passed 2261, failed 0, not executed 0" on Windows; `check-docs.sh` 0 errors and 222 warnings; no vulnerable package in the seven projects; its suites 0 packets beyond loopback, the containment's self-test with its own six deliberate ones.
- **The merge:** on 2027-01-01 at 22:00:47 UTC as `7ce47b18d87b60958f88f6535ae9a99c6d20c26e` (parents `e8d60a2` and `6dde5bf`, tree `e645f82f11f06354a99047f2eca780120f0d8e22`, the tested head's).
- **Its post-merge CI:** CI #669 (53206124753, `push`, attempt 1, 22:00:49 to 22:13:10 UTC) passed in both jobs (164764125335 and 164764125608) with CI #668's totals. It changed no file of `site/` and started no Pages run: Pages' last run is still #8, Release's last run #276.
- **The cleanup:** its branch is deleted on GitHub; `master` is the only one there.

**B. A failed send** [V] (`../../business-rules-settings.md` §28): `NotificationDelivery`, one object for a run of the monitoring, replaces `Notifications.Deliver`, which threw after the check.
- It plans what a check sends, sends it, records what any provider delivered, and decides the next try: 1, 2 and 5 minutes, then 15 each time, for a provider or, for a refused message, for that search alone. A retry takes only searches with an opening nobody delivered, those the last try did not reach first.
- A check's other hits are recorded only when nothing was left undelivered: otherwise openings nobody was told of would have been marked.
- Each provider's failure words, refused answers and partly delivered send are its entry's in `Notifications.Senders`; the two lists of them in `ConsoleUi` and `MonitoringWording` are gone, and `NotificationException` with them.
- A failure of an announcement (a console that can't be written) is no failed send and still ends the run, after the check's deliveries are recorded.

**C. A block** [V] (§29): `MonitoringService.BlockWait`, 15 minutes. The blocked check is abandoned as a stop abandons one, the service waits and checks again, and a run started meanwhile by the same service waits for the rest. `MonitoringOptions.Blocked`, each host's own answer, and `MonitoringBlockedException` are gone. The applications' shared hold lasts as long (`BlockHold.AfterMonitoring`), so Restart and the Results searches wait too; a search the user starts keeps its five minutes.

**D. What PR 2 settled itself** [V], each for the maintainer's review:
- An email that only some recipients' servers accepted counts as delivered, since a second one would reach the others twice; the refused part is said, and nothing waits.
- A refused message is HTTP 400, 413 or 422 from ntfy, only 413 from Pushover (its 400 can't be told from a wrong credential), and 552 or 554 from a mail server. Everything else is the provider's failure.
- A failed email is said in fixed words everywhere. Until now the console printed the mail library's own text.
- The plan wanted the block's wait in commits of its own. Both changes meet in the same lines of the service, the events, the controller and the words, so an intermediate commit would have been written only for the history; they are one commit, and reverting PR 2 reverts both.

**E. The documents** [V]: the product rule in `CLAUDE.md` and its lines of ER-02 and ER-34; `engineering-rules.md` ER-02, ER-03, ER-34 and ER-36; business rules §5 to §7, §28, §29 and the interfaces' sections; the architecture, the maps, the inventory, the plan, the roadmap and the current state; the guides `docs/notifications.md`, `troubleshooting.md`, `docker.md`, `web-ui.md` and `console.md`.
The guides say first that a container whose provider fails keeps running and looks healthy, and what a long outage costs. They describe an unreleased version, as `docs/` always does between two releases; the README and the site say nothing of a failed send, and the site's update waits for the publication and its own approval (D87).

**The tests** [V]: `CampertronUnitTests` has two new classes, `NotificationRetryTests` (14 tests, 15 cases) and `MonitoringBlockTests` (6 tests, 7 cases), and two more tests in `V072PlanTests` (16 tests, 22 cases).
Changed for D212's rule, each test that expected the monitoring's end now expecting that it goes on: in `CampertronUnitTests` the monitoring's, the notifications' and the providers' classes, `EmailDeliveryHistoryTests`, `ConsoleFailureTests`, `ResultsFormsTests`, `TestNotificationTests` and the interactive console's; in `CampertronGUITests` `MonitoringTabTests` and `MonitoringLifetimeTests`; in `CampertronWebTests` the monitoring page's four classes and `WebInterfaceHostTests`.
TD-81's tests, which need a run that ends at its first check, now use a `Camp.History` that can't be written. `NotificationProviderCharacterizationTests`, written before `v0.7.1`'s PR 2 and not edited since, changed for the first time, its pinned SHA-256 with it. The 50 record classes follow the new labels and the text §IO moved. Tests of behavior that is gone were rewritten or removed: `NtfyPublishTests` has two fewer, `MonitoringServiceTests` and `MonitoringWordingTests` one fewer each; `NotificationProviderCharacterizationTests` has two more, `MonitoringConsoleTests`, `MonitoringControllerTests`, `ResultsFormsTests` and `MonitoringWordsContractTests` one more each. None was ignored or made explicit.

**The negative controls** [V] (each a defect put into a copy of the library, never committed, its assembly put beside a copy of the built tests, then the nine classes of the delivery, the service, the controller and the interactive console's monitoring run inside `.github/test-network/run-contained.sh`, 224 cases, all passed in the clean copy; YQ19, after CI #670, with the two cases it added, 226):

| Control | The defect | Seen |
|---|---|---|
| YQ01 | each wait after a failure is one minute | 8 tests failed (`AClockSetBack_MakesNoWaitLonger`, `AFailingProvider_IsTriedAfter1_2_5_Then15Minutes_AndTheChecksBetweenSayWhatWaits` and 6 more) |
| YQ02 | a provider that failed is tried again in the same check, for each further search | 20 tests failed (`AClockSetBack_MakesNoWaitLonger`, `AFailedEmail_StillPublishesNtfy_RecordsWhatNtfyDelivered_AndWarns` and 18 more) |
| YQ03 | a refused message counts as a provider that fails | 3 tests failed (`AMessageThatCantBeComposed_OrIsRefused_HoldsBackItsSearchAlone`, `ARefusedMessage_DelaysNoOtherSearch_AndIsNeverGivenUpNorMarked` and 1 more) |
| YQ04 | the check's other hits are recorded also when an opening was left undelivered | 18 tests failed (`AClockSetBack_MakesNoWaitLonger`, `AFailedNtfyOnly_RecordsNothing_AndTheNextCheckTriesAgain` and 16 more); the run ended at its time limit |
| YQ05 | a retry sends every search of the check again | 2 tests failed (`ARetry_TakesWhatTheLastTryDidNotReachFirst`, `AnNtfyServerThatStalls_IsAFailedSend_WithNothingRecorded_AndALaterCheckDelivers`) |
| YQ06 | a retry doesn't put the searches the last try did not reach first | 2 tests failed (`ARetry_TakesWhatTheLastTryDidNotReachFirst`, `AnNtfyServerThatStalls_IsAFailedSend_WithNothingRecorded_AndALaterCheckDelivers`) |
| YQ07 | a failure is said at every try | 4 tests failed (`AFailureOfAnotherKind_IsSaidAtOnce`, `AMessageThatCantBeComposed_OrIsRefused_HoldsBackItsSearchAlone` and 2 more) |
| YQ08 | nothing says that a provider works again | 3 tests failed (`AFailedSend_IsAWarning_RecordsNothing_AndTheMonitoringGoesOnAndSendsLater`, `OneDelivery_EndsTheWaits_AndAnOpeningIsSentOnce` and 1 more) |
| YQ09 | an opening is recorded although nobody delivered it | 29 tests failed (`AClockSetBack_MakesNoWaitLonger`, `AFailedNtfyOnly_RecordsNothing_AndTheNextCheckTriesAgain` and 27 more) |
| YQ10 | a failed send ends the monitoring | 1 test failed (`AFailedSend_IsShownAndSaid_InTheHostsWords_RecordsNothing_AndTheMonitoringGoesOn`); the run ended at its time limit |
| YQ11 | an email that some recipients got counts as not delivered | 2 tests failed (`AnEmailThatSomeRecipientsGot_IsDelivered_AndOneThatNobodyGotIsNot`, `AnEmailThatSomeRecipientsGot_IsDelivered_SaidAndNotRepeated`) |
| YQ12 | a clock set back makes a wait longer | 1 test failed (`AClockSetBack_MakesNoWaitLonger`) |
| YQ13 | a block waits five minutes | 10 tests failed (`ABlockedCheck_LeavesItRunning_HoldsTheHostsSearches_AndRestartWaitsForTheHold`, `ABlockedCheck_LeavesItRunning_ShowsTheWaitAndTheHold_AndResultsWaitsToo` and 8 more) |
| YQ14 | a blocked check is reported as if it were complete | 6 tests failed (`ALongBlock_IsSaidAtMostHourly`, `ARefreshDuringABlocksWait_StartsTheMonitoringAgain_ButItWaitsTheRest` and 4 more) |
| YQ15 | a block ends the monitoring | 1 test failed (`ABlockedCheck_LeavesItRunning_HoldsTheHostsSearches_AndRestartWaitsForTheHold`); the run ended at its time limit |
| YQ16 | a new start doesn't wait for the rest of a block | 3 tests failed (`ARefreshDuringABlocksWait_StartsTheMonitoringAgain_ButItWaitsTheRest`, `AStopDuringTheWait_EndsItAtOnce_AndAStartDuringItWaitsTheRest` and 1 more) |
| YQ17 | the applications hold Restart and Results for five minutes after the monitoring's block | 1 test failed (`ABlockedCheck_LeavesItRunning_ShowsTheWaitAndTheHold_AndResultsWaitsToo`) |
| YQ18 | a block is said in words at every further block | 2 tests failed (`ALongBlock_IsSaidAtMostHourly`, `EachBlock_MeansFifteenMinutes_AndACheckThatIsAnsweredEndsIt`) |
| YQ19 | a check's line can be said before its start's | 1 test failed in both its cases (`AFirstCheckThatIsBlockedOrCantSend_IsSaidAfterTheStart_NeverBeforeIt`) |

The first run did not see YQ17: its tests are `InteractiveMonitoringTests`', which were not among the classes it ran; with them it is seen. Where a run ended at its time limit, a test waited for a monitoring the defect had stopped; the failures named had come before.

**The validation** [V]:
- **Builds** (the SDK 11.0.101, `Campertron.sln`, not incremental): Debug and Release, each 0 errors and 43 warnings, as before.
- **Suites** (Debug, each part inside `.github/test-network/run-contained.sh` with a data folder of its own, 0 packets beyond loopback): `CampertronUnitTests` 7,057 passed and 44 skipped of 7,101, `CampertronGUITests` 978 of 978, `CampertronWebTests` 1,075 passed and 6 skipped of 1,081.
- **Policies:** the documentation policy's 118 tests, `check-docs.sh` 0 errors and 223 warnings, the release policy's 1,045 cases; no vulnerable package in the seven projects.

**Its first CI, and the defect it found** [V]: CI #670 (53212377079, `pull_request`, attempt 1, on `03a944c`) failed in the required job, with one failed test of 7,099, `ABlockedCheck_LeavesItRunning_HoldsTheHostsSearches_AndRestartWaitsForTheHold`; the GUI's and the web UI's suites and the Windows job ("Total 2332: passed 2267, failed 0, not executed 0") passed, and so did the Release dry run #277 (53212377077).
A defect of this change, not of the test: two threads write a host's lines, and a first check that was blocked, or whose send failed, at once could be said before "started". The controller now keeps what a run says until its start's line is written, then says it in its order, as TD-81 does for a run's end (D167); neither thread waits for the other. A new test holds the start's line until the check is over, so it meets the order every time (YQ19). Nothing was rerun; the local runs had never met it.

**The size:** the always-loaded core went from 98,747 to 99,982 characters, 40,018 below its limit.

**What was not done and is owed** [V]: the CI of this pull request's last head and its merge, to the next record. No real email, ntfy or Pushover message was sent, no provider's real outage and no real block by recreation.gov was met, and no person used the changed interfaces: the tests used recorded sends, loopback stand-ins and a test clock, on Linux x64.
A process that ends, such as a restarted container, forgets a wait: it tries a provider at once and may ask recreation.gov again within the 15 minutes.

**Regression checks for later changes:** after a change of the deliveries, the monitoring service's checks or their words, run the nine classes above and the GUI's and the web UI's monitoring tests, then YQ01 to YQ19.

**The text moved out of the core** (9 blocks, each unchanged, its lines as they stood at `7ce47b1`; the SHA-256 is of the text with its last line break):
- **The top: Last verified; `../../current-state.md`** (line 5; 207 bytes, SHA-256 `ddb750e224d779f5bb4f5f4545779150413d2ab42bb96c99a2c4c7cb03a16f09`):
  > Last verified: 2027-01-01 UTC (after `v0.7.2`'s PR 1, its decisions and plan, §IN; earlier ones: §IM back to §DE; former text: §IN). Update this file in the same pull request as any change it describes.

- **Repository: `master`; `../../current-state.md`** (line 9; 355 bytes, SHA-256 `ca7e6a873568a40da907345c1f54f4a7282285f1fa8d49fe746231114eea8b79`):
  > - `master` is `v0.7.1`'s source commit `5594ee5` (tree `4edda0e8…`; PR #285's merge) plus its publication's records (§IJ), the README's publication-time edits (§IK), the site's update (§IL), its deployment's record with `v0.7.1`'s closeout (§IM) and `v0.7.2`'s decisions and plan (§IN): documents, the site and their tests only. Former text: §IN.

- **Repository: the validation baseline; `../../current-state.md`** (line 12; 384 bytes, SHA-256 `7d6f626a72914f68d6c1e4ad1c8e5746045aa31fc0de9d078fa20b4732da7c14`):
  > - The .NET validation baseline since §IN: 9,127 tests (7,068 unit, 978 GUI, 1,081 web; inside `.github/test-network/run-contained.sh` 50 skipped: 30 Windows-only, twenty that run only in an isolated network namespace), 0 errors and 43 warnings at 43 sites (32 identities), 1,045 release-policy cases and 118 documentation-policy tests (in CI 117 and one skipped). Former text: §IN.

- **§Changes on `master` since `v0.7.1`: the merges; `../../current-state.md`** (line 34; 182 bytes, SHA-256 `e9a8b269ce3d88e042e3cd165bcd84733067804d58db194f03efdedddac9a1b0`):
  > PR #289's merge and its post-merge CI #665, a success, are recorded in §IN; PR #290's merge, which changes no site file, is owed to the next record. The earlier ones: §GF to §IM.

- **§Changes on `master` since `v0.7.1`: the README and the site; `../../current-state.md`** (line 35; 496 bytes, SHA-256 `91a075fead1821f24a4683f80b59821334976beb51d98cfc37a7039135566994`):
  > README and site (D87): the README names the published `v0.7.1` (§IK), and since §IL `site/` does too, in its four places, with email, ntfy and Pushover in its notifications and its copy of the web UI's recaptured `ss21`; deployed and matched live, file by file (§IM). The guides in `docs/` and the examples page name no version but a published one as an example (PS-17, §GD), still `0.6.1`, but for the first version that reads the new notification settings, 0.7.1 (D206). Former text: §IM.

- **Roadmap position: `v0.7.2`, authorized now, not authorized and what is next; `../../current-state.md`** (lines 77 to 80; 2,625 bytes, SHA-256 `ea092f2601c13e9370357a4af5ceadfda99905886d3197f0f61e4af0c6dbe226`):
  > - **`v0.7.2`, notifications to OpenClaw and to a generic webhook, is next** (D211, 2027-01-01, §IN; `v0.7.2-plan.md`), after a change for every provider (D212): a failed send never stops the monitoring, and a provider whose settings can't be used still refuses the start. A block by recreation.gov means a wait of 15 minutes instead of the end. Two new providers beside email, ntfy and Pushover, each with its own settings file, used with `outputTo: Notifications`. OpenClaw by an agent run or a wake event, as its user picks, delivered once OpenClaw accepts it; then every interface, the container, and Export, Import and Beam by a further format. Seven pull requests in order, each with its own approval; PR 1, the decisions, the plan and the records, is PR #290; PR 2 is the failed send's change, and until it is merged the code and `CLAUDE.md` §Product rules keep D76's rule. Nothing of it is implemented.
  > - Authorized now (the maintainer's request and answers of 2027-01-01, D211, D212): `v0.7.2`'s PR 1, its decisions, its plan, the roadmap's line and their records (§IN), with PR #289's completion, and its pull request; then stop for the maintainer's review, before its merge.
  >   Not authorized and not begun: that merge before the review, `v0.7.2`'s PR 2 and every later one, a site change, another deployment or a deployment's recovery, a change of the guides, the examples or the documentation policy's checks, a rerun, another dispatch, publication recovery, a replaced asset, a moved or recreated tag, a change of published notes, of the published release or of its images, another candidate or version, any dependency change, any product code, any workflow or release-policy change, a manual Pages run, a DNS, Cloudflare or Pages setting, a change of the container, of `campertron-unraid`, its template or the listing, a resubmission, contact with Community Applications, a forum post, a hosted setting or ruleset, installer work, any later version's work and an announcement. Former lines: §IN.
  > - Next: the maintainer's review of PR #290, with the plan's points to confirm; its merge is owed to the next record. `v0.7.1`'s ten gates are done and recorded (§IM). The maintainer's tests of #274 are not itemized, so no record says that a real Pushover account, the forms on Windows or two physical computers were used (§Open risks); the published notes say only what the automated tests did of them, and the maintainer's testing in the report's words (D210), and since §IK the README's limitation and since §IL the site's say it in the notes' words. macOS only by the release's own starts, no Mac needed.

- **Roadmap boundaries: `v0.7.2`; `../../current-state.md`** (line 156; 222 bytes, SHA-256 `ef69a1951500194890e20771b1e6896d659619ce7c017028be318868300306be`):
  >   `v0.7.2` Notifications to OpenClaw and to a generic webhook (D211, D212, 2027-01-01, §IN; `v0.7.2-plan.md`), and a monitoring no failed send stops: its scope locked by its plan. PR 1 only; nothing of it is implemented.

- **The router: `v0.7.2`'s row; `../../README.md`, the router** (line 44; 450 bytes, SHA-256 `99390ce58f8aaf2fea69726e4fb23b24136e7af01c0f398367400954290cd443`):
  > | `v0.7.2`, notifications to OpenClaw and to a generic webhook (D211, D212; PR 1, records only): the approved decisions, the scope, what a failed send does, what OpenClaw accepts, its two modes, the webhook's request, the two settings files, the secrets, what counts as delivered, the interfaces, the transfer format's extension, the tests, the seven pull requests, the risks and the points to confirm; its evidence: record §IN | `v0.7.2-plan.md` |

- **The router's maintenance: the next labels; `../../README.md`, the router** (line 85; 463 bytes, SHA-256 `6c3338ba2bb7e12dda154cfd3fec8cc26c27c76e3120eeaea45a102e3aeb2f50`):
  > - New records take the next free label: decisions D213, technical debt TD-101, open questions #69, validation records §IO, §IP and so on (in `history/validation/in_v0.7.2.md`, started when `ih_v0.7.1.md` neared its size recommendation; each file is listed in `history/README.md` §Validation record index; a record is historical once written), engineering rules ER-56 (add its line to `CLAUDE.md` §Invariant index and to the routing table, `task-routing.md`).

### IP. PR #291's completion, and `v0.7.2`'s PR 3: OpenClaw in the library and the unattended monitoring (D211)

2027-01-02 UTC, by the branch `v0.7.2/pr-3-openclaw` (PR #292). It implements the plan's row PR 3 (`../../v0.7.2-plan.md` §The pull requests, in order): `OpenClaw.yaml`, its hook token, validation, publisher and delivery, the parts a webhook will use too, and the test send. It completes PR #291 (§IO), which could not record its own merge.
Product code in the library, its tests, the rules and the records. No interface, package, workflow, container, guide, example, README or site change; no dependency.
[V] marks what was read or run; [I] an inference.

**The approval** [V]: the maintainer's "passed testing, merge it and start PR 3" of 2027-01-02 UTC, in the working session, after their own test of PR 2's builds. It settles no open point by itself, so no decision is recorded; the plan's three points before PR 3 are built to its defaults and stay for this review. Not authorized: this pull request's merge before that review, PR 4 and every later one, and each action `CLAUDE.md` §Approval boundaries names.

**A. PR #291's completion** [V] (§IO's records; branch `v0.7.2/pr-2-failed-send`, base `7ce47b18d87b60958f88f6535ae9a99c6d20c26e`; 134 files, 2,513 lines added and 1,391 removed): five commits, `54cb8ee21ec2eb3944cadd413fdb64eeb9b97204`, `49a0e7bd4d42ceffe554383128a665b93294d8f3`, `03a944c90c2a16b8689b86d88510ac157b049197`, `e50987efb81f116e00d50bf77c7e74e9022ad06e` and the head `e8d23cdd86652ab4c22206a35b8e737f0f131b5d`.
- **Its checks:** CI #670, which failed on `03a944c` and found a defect, is §IO's. CI #671 (53215610058) on the head, `pull_request`, attempt 1, passed in both jobs (164794210668 and 164794210374; 2027-01-01, 23:21:52 to 23:32:19 UTC): 7,057 passed and 44 skipped of 7,101, 978 of 978, 1,075 passed and 6 skipped of 1,081; "Total 2334: passed 2269, failed 0, not executed 0" on Windows. The Release dry run #278 (53215610128) on the head passed, its publication jobs skipped.
- **The maintainer's test:** of dry run #278's builds, reported as "passed testing"; not itemized, so no record says what was tried.
- **The merge:** on 2027-01-02 at 00:01:00 UTC as `8b3cf37e5de979e81780b2f2e86c166c806df99d` (parents `7ce47b1` and `e8d23cd`, tree `2bfd612f39c09b5188924ff458197262ad67e317`, the tested head's).
- **Its post-merge CI:** CI #672 (53219972131, `push`, attempt 1, 00:01:02 to 00:10:58 UTC) passed in both jobs (164807988895 and 164807989280) with CI #671's totals. It changed no file of `site/` and started no Pages run: Pages' last run is still #8.
- **The cleanup:** its branch is deleted on GitHub; `master` was the only one there.

**B. OpenClaw's documentation, read again** [V] (the plan's two pages, 2027-01-02): nothing differs from what the plan wrote. Beyond it they say:
- an `Idempotency-Key` has up to 256 characters, and a retry gets the first answer only with the same token, path, message and routing;
- a request's body must arrive within 30 seconds; a refused agent run's answer is JSON with `ok` false and an `error`, and other errors can be plain text;
- a wake event's 503 can also mean that the only waiting reminder is still running; 405 is a wrong method, 408 a slow body, 500 a mapping that failed;
- with `hooks.allowedAgentIds` set, the agent asked for, or the default one, must be in it.

**C. What was built** [V] (`../../business-rules-settings.md` §56, `../../engineering-rules.md` ER-56):
- **The provider** is the fourth entry of `Notifications.Senders`, last, with no branch elsewhere in the monitoring. An agent run or a wake event, by `mode`; accepted only by HTTP 200 and OpenClaw's own answer.
- **The delivery ID**, which an agent run sends as its `Idempotency-Key`, is `NotificationDelivery`'s: the same for a delivery's retries, new for the next one.
- **The shared parts:** `BearerTokens` (the three sources, for any provider with a token), `NotificationHttp.JsonPost` (ntfy's request uses it too, its bytes unchanged) and `NewGuardedHandler` (no link-local address), and one rule for a settings file whose name was free before (`ConfigFiles.LaterNames`), which replaces `Pushover.yaml`'s own functions.
- **The transfer:** formats 1 and 2 are unchanged; an export names `OpenClaw.yaml` as a file it can't carry.

**D. What PR 3 settled itself** [V], each for the maintainer's review:
- The plan's points 4 to 6 as their defaults: `hooksPath` is a key of its own; 30 seconds with a warning below 20; a wake event of at most 1,024 characters.
- The fixed opening sentence stands in a wake event too, not only in an agent run.
- Names are cleaned of invisible formatting characters as well, and cut at 100 characters.
- `hooksPath` is stricter than the plan: also no `//`, backslash, at sign or form .NET would send differently. `agentId` has at most 200 characters.
- A link-local address is refused on the addresses a connection uses. Behind a proxy a name is resolved by the proxy, so only an address written as one is refused there.
- A settings package made by an older version that holds a search named `OpenClaw.yaml` is refused whole, with what to do, as D205 does for `Pushover.yaml`.

**E. The documents** [V]: ER-56 with its line in `CLAUDE.md`, and ER-17's, ER-34's, ER-39's and ER-55's sentences; business-rules-settings §56, with §15, §28 and §53; the architecture, the maps, the inventory, the routing table, the plan, the roadmap and the current state. `CLAUDE.md` §Data safety names `OpenClaw.yaml` among the files never opened. The guides and examples are PR 7's and say nothing of OpenClaw yet.

**The tests** [V]: `CampertronUnitTests` has three new classes, `OpenClawPublishTests` (20 tests, 71 cases), `OpenClawSettingsTests` (16 tests, 32 cases) and `OpenClawMonitoringTests` (10 tests, 11 cases), one more test in `TransferExportTests` (2 cases) and two more in `V072PlanTests`: 118 more cases.
  Changed for a fourth provider: `NotificationSenderTests`, `NotificationsModeTests`, `V071InfrastructureTests`, `ConfigValidationTests`, `ConfigEditWebTests` and the web UI's `SearchesPageTests`, for the files a message names. Changed for the one rule of a taken name: the classes that called `Pushover.yaml`'s own functions. ntfy's and Pushover's characterization classes are not edited and pass.
  The 51 record classes follow the new labels and the text §IP moved. The rows of `MonitoringBlockTests` and `NotificationSenderTests` are corrected: 6 and 32 cases, which §IO had as 7 and 31; its total was right. No test was removed, ignored or made explicit.

**The negative controls** [V] (each a defect put into a copy of the library, never committed, its assembly put beside a copy of the built tests, then `OpenClawPublishTests`, `OpenClawSettingsTests`, `OpenClawMonitoringTests` and `TransferExportTests` run inside `.github/test-network/run-contained.sh`; 164 cases, all passed in the clean copy, 166 for YR06 and YR17):

| Control | The defect | Seen |
|---|---|---|
| YR01 | any 200 counts as accepted | 13 cases failed (`A200_IsAccepted_OnlyWithOpenClawsOwnAnswer`) |
| YR02 | any 2xx counts as accepted | 3 cases failed (`EveryOtherStatus_IsAFailureOfItsKind_EvenWithAnAnswerThatSaysOk`) |
| YR03 | an agent run needs no runId | 5 cases failed (`A200_IsAccepted_OnlyWithOpenClawsOwnAnswer`) |
| YR04 | any outcome of a wake event counts | 1 case failed (`A200_IsAccepted_OnlyWithOpenClawsOwnAnswer`) |
| YR05 | the delivery ID is new at every try | 2 cases failed (`AFailedSend_IsAWarning_AndItsRetriesAreTheSameDelivery`, `AReopenedNight_IsAnotherDelivery_DeliveredBeforeOrNot`) |
| YR06 | the delivery ID outlives its delivery | 1 case failed (`AnOpeningFoundRightAfterADelivery_IsAnotherDelivery`) |
| YR07 | the delivery ID outlives an opening that closed | 1 case failed (`AReopenedNight_IsAnotherDelivery_DeliveredBeforeOrNot`) |
| YR08 | an agent run has no Idempotency-Key | 3 cases failed (`ADelivery_OverTheProductsHandler_IsOneRequest`, `ATest_IsOneAcceptedRequest_OnOrOff_WithANewKeyEachTime_AndSaysWhatItCantKnow` and 1 more) |
| YR09 | a link-local address is connected to | 1 case failed (`ALinkLocalAddress_IsNeverConnectedTo_WrittenOrByAName`) |
| YR10 | an IPv4 link-local address written as IPv6 passes | 1 case failed (`ALinkLocalAddress_IsNeverConnectedTo_WrittenOrByAName`) |
| YR11 | a link-local address behind a proxy passes | 1 case failed (`ALinkLocalAddress_IsNeverConnectedTo_WrittenOrByAName`) |
| YR12 | a redirect is followed | 2 cases failed (`ARedirect_IsRefused_AndItsTargetIsNeverAsked`, `TheProductsHandler_FollowsNothing_KeepsNoCookie_AndChecksCertificatesAsTheSystemDoes`) |
| YR13 | a configured token file falls back to the next source | 1 case failed (`TheToken_ComesFromItsFile_ThenItsVariable_ThenOpenClawYaml_AndNeverFromAnotherThen`) |
| YR14 | an empty variable falls back to the file | 1 case failed (`TheToken_ComesFromItsFile_ThenItsVariable_ThenOpenClawYaml_AndNeverFromAnotherThen`) |
| YR15 | a token with a space is accepted | 2 cases failed (`TheToken_ComesFromItsFile_ThenItsVariable_ThenOpenClawYaml_AndNeverFromAnotherThen`, `TheToken_IsJudgedByItsOwnKeys_WithoutOpeningItsFileOrAVariable`) |
| YR16 | the token stays after the run's end | 2 cases failed (`AStart_ResolvesItOnce_AndForgetsItAfterwards`, `ATest_RefusesWhatTheStartWould_AndSaysAServersFailure`) |
| YR17 | a token is not hidden in a report | 1 case failed (`TheToken_IsASecretOfTheRun_AndForgottenWithIt`) |
| YR18 | a search named OpenClaw.yaml is read as settings | 3 cases failed (`AFileThatCantBeUsed_IsSaidWithoutAnyOfItsText`, `ATest_RefusesWhatTheStartWould_AndSaysAServersFailure` and 1 more) |
| YR19 | outputTo: Email uses OpenClaw too | 1 case failed (`TheOlderOutputs_NeverUseOpenClaw`) |
| YR20 | the backup keeps a replaced token | 1 case failed (`ASaveThatTakesTheToken_LeavesItInNoBackup`) |
| YR21 | names are not cleaned | 2 cases failed (`ALongText_StaysInItsLimit_AndKeepsThePage`, `ANameWithLineBreaksOrHiddenCharacters_IsOneShortLine`) |
| YR22 | a hidden character stays in a name | 1 case failed (`ANameWithLineBreaksOrHiddenCharacters_IsOneShortLine`) |
| YR23 | an Export says nothing of OpenClaw.yaml | 1 case failed (`AnExport_SaysThatOpenClawsSettingsAreNotInIt_AsSettingsAndAsASearch`) |
| YR24 | a wake event's text has the campground's name | 2 cases failed (`ALongText_StaysInItsLimit_AndKeepsThePage`, `TheWakeText_HasNoNameFromRecreationGov`) |
| YR25 | the agent text has no limit | 1 case failed (`ALongText_StaysInItsLimit_AndKeepsThePage`) |
| YR26 | a missing token is not known before the start | 1 case failed (`AMissingToken_IsKnownBeforeAStart_UnlessItsVariableIsSet`) |
| YR27 | a refused message counts as a provider that fails | 4 cases failed (`ARefusedMessage_HoldsBackItsSearchAlone`, `EveryOtherStatus_IsAFailureOfItsKind_EvenWithAnAnswerThatSaysOk`) |
| YR28 | every test has the same key | 1 case failed (`ATest_IsOneAcceptedRequest_OnOrOff_WithANewKeyEachTime_AndSaysWhatItCantKnow`) |
| YR29 | http to the gateway is not warned about | 1 case failed (`EachValue_IsJudgedByItsOwnRule`) |
| YR30 | a path .NET would send differently is accepted | 5 cases failed (`AHooksPath_IsAPathThatIsSentAsItIsWritten`) |

The first run did not see YR06 and YR17. Each got a test of its own, `AnOpeningFoundRightAfterADelivery_IsAnotherDelivery` and `TheToken_IsASecretOfTheRun_AndForgottenWithIt`, and both are seen with them.

**The validation** [V]:
- **Builds** (the SDK 11.0.101, `Campertron.sln`, not incremental): Debug and Release, each 0 errors and 43 warnings, as before.
- **Suites** (Debug, each part inside `.github/test-network/run-contained.sh` with a data folder of its own, 0 packets beyond loopback): `CampertronUnitTests` 7,175 passed and 44 skipped of 7,219, `CampertronGUITests` 978 of 978, `CampertronWebTests` 1,075 passed and 6 skipped of 1,081.
- **Policies:** the documentation policy's 118 tests, `check-docs.sh` 0 errors and 241 warnings, the release policy's 1,045 cases; no vulnerable package in the seven projects.

**The size:** the always-loaded core went from 99,982 to 101,434 characters, 38,566 below its limit.

**What was not done and is owed** [V]: the CI of this pull request's last head and its merge, to the next record. In all of this work no OpenClaw gateway was called: the tests used a recording handler, recorded sends, stand-ins on loopback and a test clock, on Linux x64. Whether a real gateway accepts both requests, and whether its agent then tells its user, is the maintainer's test, in both modes, before PR 5 builds the forms on it.
The Windows CI job does not run the three new classes: its list is in the workflow, which this approval does not cover.

**Regression checks for later changes:** after a change of OpenClaw's request, texts, settings or token, of the delivery ID, the guarded connection or the rule for a taken name, run the classes ER-56 names, then YR01 to YR30.

**The text moved out of the core** (8 blocks, each unchanged, its lines as they stood at `8b3cf37`; the SHA-256 is of the text with its last line break):
- **The top: Last verified; `../../current-state.md`** (line 5; 241 bytes, SHA-256 `d08e9c043ee8ba56ebeb7453556154ad34dfd3b3a8251645611bc6d21a453539`):
  > Last verified: 2027-01-01 UTC (after `v0.7.2`'s PR 2, a failed send and a block that never stop the monitoring, §IO; earlier ones: §IN back to §DE; former text: §IO). Update this file in the same pull request as any change it describes.

- **Repository: `master`; `../../current-state.md`** (line 9; 405 bytes, SHA-256 `0513405a21b7aa9fdeb69e90b24fd35b30b87d781bdd1049a43834d7c5de3c2b`):
  > - `master` is `v0.7.1`'s source commit `5594ee5` (tree `4edda0e8…`; PR #285's merge) plus its publication's records (§IJ), the README's publication-time edits (§IK), the site's update (§IL), its deployment's record with `v0.7.1`'s closeout (§IM), `v0.7.2`'s decisions and plan (§IN), and its first product change, a failed send and a block that never stop the monitoring (§IO). Former text: §IO.

- **Repository: the validation baseline; `../../current-state.md`** (line 12; 384 bytes, SHA-256 `d14970dcb95bd71f3ac814afd518b711006cf6bebd89d5707555d19f31fce2a8`):
  > - The .NET validation baseline since §IO: 9,160 tests (7,101 unit, 978 GUI, 1,081 web; inside `.github/test-network/run-contained.sh` 50 skipped: 30 Windows-only, twenty that run only in an isolated network namespace), 0 errors and 43 warnings at 43 sites (32 identities), 1,045 release-policy cases and 118 documentation-policy tests (in CI 117 and one skipped). Former text: §IO.

- **§Changes on `master` since `v0.7.1`: the merges; `../../current-state.md`** (line 35; 182 bytes, SHA-256 `e2aaa0faac123507bd86fa1fe914160cbbccdc2c121a26d97d893a9ad6e26e0d`):
  > PR #290's merge and its post-merge CI #669, a success, are recorded in §IO; PR #291's merge, which changes no site file, is owed to the next record. The earlier ones: §GF to §IN.

- **Roadmap position: `v0.7.2`, authorized now, not authorized and what is next; `../../current-state.md`** (lines 78 to 81; 2,470 bytes, SHA-256 `eb172b92ad4f80b80a6c6efbf3431ea0c4a9f2804a96e4fba8936dc7e34ffb4b`):
  > - **`v0.7.2`, notifications to OpenClaw and to a generic webhook, is in work** (D211, D212, 2027-01-01; `v0.7.2-plan.md`): two new providers beside email, ntfy and Pushover, after a change for every provider, a failed send never stops the monitoring, and a provider whose settings can't be used still refuses the start. A block by recreation.gov means a wait of 15 minutes instead of the end. Seven pull requests in order, each with its own approval. PR 1 (PR #290, §IN) is the decisions, the plan and the records, merged; PR 2 (PR #291, §IO) is the change for every provider, in the library, every host, `CLAUDE.md` §Product rules, the rules and the guides. Neither new provider is implemented; PR 3 is OpenClaw in the library. Former text: §IO.
  > - Authorized now (the maintainer's "yes" of 2027-01-01 to merging PR #290 and building PR 2): `v0.7.2`'s PR 2, its tests, its documents and its records (§IO), with PR #290's completion, and its pull request; then stop for the maintainer's review, before its merge.
  >   Not authorized and not begun: that merge before the review, `v0.7.2`'s PR 3 and every later one, a site change, another deployment or a deployment's recovery, a change of the examples or of the documentation policy's checks, a rerun, another dispatch, publication recovery, a replaced asset, a moved or recreated tag, a change of published notes, of the published release or of its images, another candidate or version, any dependency change, any product code beyond PR 2's, any workflow or release-policy change, a manual Pages run, a DNS, Cloudflare or Pages setting, a change of the container, of `campertron-unraid`, its template or the listing, a resubmission, contact with Community Applications, a forum post, a hosted setting or ruleset, installer work, any later version's work and an announcement. Former lines: §IN, then §IO.
  > - Next: the maintainer's review of PR #291, with the plan's points to confirm; its merge is owed to the next record. `v0.7.1`'s ten gates are done and recorded (§IM). The maintainer's tests of #274 are not itemized, so no record says that a real Pushover account, the forms on Windows or two physical computers were used (§Open risks); the published notes say only what the automated tests did of them, and the maintainer's testing in the report's words (D210), and since §IK the README's limitation and since §IL the site's say it in the notes' words. macOS only by the release's own starts, no Mac needed.

- **Roadmap boundaries: `v0.7.2`; `../../current-state.md`** (line 158; 294 bytes, SHA-256 `0e81db25b8dd09923137c1b8af22085037f92d48845f1e8c80bcccfb6c1ac4ea`):
  >   `v0.7.2` Notifications to OpenClaw and to a generic webhook (D211, D212, 2027-01-01, §IN; `v0.7.2-plan.md`), and a monitoring no failed send stops: its scope locked by its plan. PR 1 (§IN) and PR 2, the change for every provider (§IO), alone are made; neither new provider is implemented.

- **The router: `v0.7.2`'s row; `../../README.md`, the router** (line 44; 531 bytes, SHA-256 `02f8575edfe3a6af21ba6f55ceb3aec1d722e03e61686026587984cac10051e0`):
  > | `v0.7.2`, notifications to OpenClaw and to a generic webhook (D211, D212; PR 1, its decisions and plan; PR 2, a failed send and a block that never stop the monitoring): the approved decisions, the scope, what a failed send does, what OpenClaw accepts, its two modes, the webhook's request, the two settings files, the secrets, what counts as delivered, the interfaces, the transfer format's extension, the tests, the seven pull requests, the risks and the points to confirm; its evidence: records §IN, §IO | `v0.7.2-plan.md` |

- **The router's maintenance: the next labels; `../../README.md`, the router** (line 85; 463 bytes, SHA-256 `8135522ec946c235eff63b66169fbecf8d07271c8ac73a5f51e70c2859c6398f`):
  > - New records take the next free label: decisions D213, technical debt TD-101, open questions #69, validation records §IP, §IQ and so on (in `history/validation/in_v0.7.2.md`, started when `ih_v0.7.1.md` neared its size recommendation; each file is listed in `history/README.md` §Validation record index; a record is historical once written), engineering rules ER-56 (add its line to `CLAUDE.md` §Invariant index and to the routing table, `task-routing.md`).

### IQ. PR #292's checks, and `v0.7.2`'s PR 4: OpenClaw's settings in the interactive console, the desktop GUI and the web UI (D211, D213)

2027-01-02 UTC, by the branch `v0.7.2/openclaw-settings` (PR #293), which starts at PR #292's head and holds its commits: PR #292 merges first. It implements the plan's new row PR 4 (`../../v0.7.2-plan.md` §The pull requests, in order): `OpenClaw.yaml`'s form, its test notification, and what the General form and the summaries say of it.
Product code in the library and the two graphical applications, its tests, the rules and the records. OpenClaw's message links to each campsite since the maintainer's answer to the first build; nothing else of what is sent changes. No change of a package, a workflow, the container, a guide, an example, the README or the site; no dependency.
[V] marks what was read or run; [I] an inference.

**The approval** [V]: the maintainer's "I'm not doing that, build settings first" of 2027-01-02 UTC, in the working session, when they were told that PR #292 is tested by writing `OpenClaw.yaml` by hand. D213 records it. Then, after they were given the build of this branch's first head `e22356dc`: "it needs to link to the campground, not the campsite.  Why is it setup that way?", corrected at once with "I said that backwards"; D213 (5). Not authorized: the merge of PR #292 or of this pull request before that review, PR 5 and every later one, and each action `CLAUDE.md` §Approval boundaries names.

**A. PR #292's checks** [V] (§IP's records; branch `v0.7.2/pr-3-openclaw`, base `8b3cf37e5de979e81780b2f2e86c166c806df99d`): three commits, `619d8450`, `5cd40a9f` and the head `f87c7596f82f9b465dc002e58214397c8a9ae284`.
- CI #673 (53223757116) on the head, `pull_request`, attempt 1, passed in both jobs: 7,175 passed and 44 skipped of 7,219, 978 of 978, 1,075 passed and 6 skipped of 1,081; on Windows 2,336 in all, 2,271 passed and none failed.
- The Release dry run #279 (53223757309) on the head passed at its attempt 1, 28 jobs a success and its two publication jobs skipped.
- It is open when this is written. Its merge, and its post-merge CI, are owed to the next record.

**B. What was built** [V] (`../../business-rules-settings.md` §57, `../../engineering-rules.md` ER-37, ER-56):
- **One base for a provider's form,** `ProviderSettingsViewModel<T>`: the switch, the write-only secrets (`CredentialSettings`), the test, the words for the chosen Output, a taken name. Pushover's form stands on it with its words, fields and order unchanged; OpenClaw's adds its own settings.
- **No branch for a provider in a host.** The console, the desktop GUI and the web UI ask the base form for its secrets, their sources, its mode text and its taken name; before, they asked whether the form was Pushover's.
- **`OpenClaw.yaml`'s form** in the three interfaces: Enabled, Server, What OpenClaw does, the hook token's file and text, Agent, Hooks path and Timeout, with the test notification.
- **The General form** says OpenClaw's state and names its file; the console's Status and Notifications menu, the web UI's navigation and the desktop GUI's file list have it after Pushover.
- **Sentences:** the monitoring's introductions and the two refusals of a start that would reach nobody say "by email, ntfy, Pushover or OpenClaw".
- **OpenClaw's links** (D213 (5)): each campsite's own page, in both modes, instead of the campground's. ntfy's and Pushover's messages are unchanged, byte for byte.
- **The release's smoke test** of the desktop GUI checks that the new editor initialized, as Pushover's; its lines have no new word.

**C. What PR 4 settled itself** [V], each for the maintainer's review: the labels and hints of OpenClaw's fields; the two choices' words ("Agent: start an agent run with the openings, and ask it to tell you", "Wake: put a short note into the agent's main session"); the General form's line for OpenClaw, shown with every Output as Pushover's is; the webhook's place after it, with its own settings in the same pull request.

**D. The documents** [V]: D213; business-rules-settings §57, with §54's and §56's sentences; ER-37's, ER-39's and ER-56's; the architecture, the maps, the inventory, the routing table, the plan, the roadmap and the current state. The guides, which still name three providers in the sentences above, are PR 7's.

**The tests** [V]: `OpenClawFormTests` (15 tests, 22 cases), `InteractiveOpenClawTests` (5 tests, 5 cases), `OpenClawPageTests` (4 tests, 4 cases) and `OpenClawSettingsEditorTests` (6 tests, 12 cases) are new, and `V072PlanTests` has three more and `OpenClawPublishTests` one: 47 more cases.
  Changed for a fifth file in the lists, and for the sentences that name the providers: the classes that hold those lists, menus, keyboard orders and words. Changed for the shared base: Pushover's four classes, by the names of the moved types only, and the two guards of the desktop GUI's code, which now also cover the base and OpenClaw's types. The record classes follow the new labels. No test was removed, ignored or made explicit.

**The negative controls** [V] (each a defect put into a copy, never committed, then the named classes run inside `.github/test-network/run-contained.sh`):

| Control | The defect | Seen |
|---|---|---|
| YS01 | a mode the file has as an unknown number is dropped from the choices | `AModeThatIsNone_IsShownAsInvalid_AndReplacedByAChoice` |
| YS02 | the time limit has no upper bound in the form | `ATimeLimitOutOfRange_IsSaid_AlsoWhileOpenClawIsOff_AndNeverSaved` |
| YS03 | the console's summary judges a provider by any provider's problems | `TheSummary_SaysWhetherOpenClawIsOn_AndWhetherTheStartWouldAcceptIt` |
| YS04 | OpenClaw's form isn't told the chosen Output | 3 tests, `ItsFormAndTheGeneralForm_SayWhatTheChosenOutputDoesWithOpenClaw` among them |
| YS05 | an unsaved change of OpenClaw alone is not counted as one | `OutputNotifications_IsSavedOnceOpenClawIsOn_AndTheForms_LeadToEachOther` |
| YS06 | a change of the file on disk is not noticed | `ASearchNamedOpenClawYaml_IsNeverShownOrWrittenAsSettings` |
| YS07 | the General form doesn't say that a search has the name | `ASearchNamedOpenClawYaml_IsNeverShownOrWrittenAsSettings` |
| YS08 | the test is offered over a search of that name | `ASearchNamedOpenClawYaml_IsNeverShownOrWrittenAsSettings` |
| YS09 | the hook token's field is not a secret one | `EverySetting_GoesFromItsBoxToTheFile_ThatOnlySaveCreates_AndTheStartAcceptsIt` and three more |
| YS10 | a host doesn't find the secret of the token's field | `OpenClaw_IsSetUpFromNothing_WithoutAnEditor_AndTested`, `TheSources_AreSaidAtTheTokenOnly` |
| YS11 | the console explains the token's sources at every setting | `TheSources_AreSaidAtTheTokenOnly` |
| YS12 | the console's Status doesn't say that a search has the name | `ASearchNamedOpenClawYaml_IsSaid_AndHasNothingToChange` |
| YS13 | the web page's Remove buttons find no secret | `TheToken_IsRemovedByItsButton_AndItsFileTakenOut` |
| YS14 | the desktop GUI's editor is bound to another form | `TheSmokeTestsCheck_PassesOnANewOrSavedEditor_AndNamesWhatDidNotInitialize`, `TheKeyboard_ReachesEverySettingInOrder_AndEachIsLabelled` |
| YS15 | a campsite's link is the campground's address | `TheAgentsText_IsTheRequest_ThenWhatTheOtherNotificationsSay_ThenEachCampsitesPage` and three more |
| YS16 | any campsite ID makes a link | `TheLinks_AreEachCampsitesOwn_TheEarliestFirst_AndAnIdThatIsNoneMakesNone` |

The first run did not see YS03 and YS05: `TheSummary_SaysWhetherOpenClawIsOn_AndWhetherTheStartWouldAcceptIt` and `OutputNotifications_IsSavedOnceOpenClawIsOn_AndTheForms_LeadToEachOther` check them since.

**The validation** [V]:
- Clean Debug and Release builds of the code: 0 errors and 43 warnings each, as before.
- The first head `e22356dc` passed CI #674 (53229275673) and the Release dry run #280 (53229275648), both at attempt 1, 28 jobs of the latter a success and its two publication jobs skipped.
- The suites, each inside `.github/test-network/run-contained.sh`, no packet beyond loopback: 7,206 passed and 44 skipped of 7,250 unit, 990 of 990 GUI, 1,079 passed and 6 skipped of 1,085 web.
  One web part was first started under `nohup`, whose children ignore SIGHUP: its four SIGHUP cases failed. Without `nohup` the part passed whole; with it a case fails again. A test run keeps the signals at their defaults.
- The documentation policy's 118 tests and the release policy's 1,045 cases passed; the vulnerability scan found nothing in the seven projects.
- The desktop GUI's editor was drawn headless in Light and Dark at 720 and 1300 pixels and looked at: nothing cut, every message beside its field.

**The size:** the always-loaded core went from 101,434 to 102,061 characters, 37,939 below its limit.

**What was not done and is owed** [V]: the CI of this pull request's last head, its merge and PR #292's, to the next record. No OpenClaw gateway was called: the tests used a handler of their own, on Linux x64, with headless windows, scripted terminals and the web host's pages read as text. Whether a real gateway accepts both requests, and whether its agent then tells its user, is the maintainer's test, with these forms.
The Windows CI job runs none of OpenClaw's classes: its list is in the workflow, which this approval does not cover.

**Regression checks for later changes:** after a change of a provider's form, of the write-only secrets or of how a host shows them, run the classes ER-56 names for the forms with Pushover's (ER-55), then YS01 to YS16.

**The text moved out of the core** (8 blocks, each unchanged, its lines as they stood at `f87c7596`; the SHA-256 is of the text with its last line break):
- **The top: Last verified; `../../current-state.md`** (line 5; 238 bytes, SHA-256 `e370a66c923243b2e784ee90dd344cce4096cd7ef3d220ef2e33e5f7c5831849`):
  > Last verified: 2027-01-02 UTC (after `v0.7.2`'s PR 3, OpenClaw in the library and the unattended monitoring, §IP; earlier ones: §IO back to §DE; former text: §IP). Update this file in the same pull request as any change it describes.

- **Repository: `master`; `../../current-state.md`** (line 9; 437 bytes, SHA-256 `bf8f07a6a021f0a1e61ab9a5c7bfe2744c4afb1743ccc99e483b06b0226d65b9`):
  > - `master` is `v0.7.1`'s source commit `5594ee5` (tree `4edda0e8…`; PR #285's merge) plus its publication's records (§IJ), the README's publication-time edits (§IK), the site's update (§IL), its deployment's record with `v0.7.1`'s closeout (§IM), `v0.7.2`'s decisions and plan (§IN), its first product change, a failed send and a block that never stop the monitoring (§IO), and OpenClaw in the library (§IP). Former text: §IP.

- **Repository: the validation baseline; `../../current-state.md`** (line 12; 384 bytes, SHA-256 `df3947111ac55ec496d44d9f881ac8e044212448412893df18fc1a81a87db17e`):
  > - The .NET validation baseline since §IP: 9,278 tests (7,219 unit, 978 GUI, 1,081 web; inside `.github/test-network/run-contained.sh` 50 skipped: 30 Windows-only, twenty that run only in an isolated network namespace), 0 errors and 43 warnings at 43 sites (32 identities), 1,045 release-policy cases and 118 documentation-policy tests (in CI 117 and one skipped). Former text: §IP.

- **§Changes on `master` since `v0.7.1`: the merges; `../../current-state.md`** (line 36; 182 bytes, SHA-256 `55f863ab1d74d74fb91fd9071bedc585efa69d54b5fdaea036424e1ce3c96a09`):
  > PR #291's merge and its post-merge CI #672, a success, are recorded in §IP; PR #292's merge, which changes no site file, is owed to the next record. The earlier ones: §GF to §IO.

- **Roadmap position: `v0.7.2`, authorized now, not authorized and what is next; `../../current-state.md`** (lines 79 to 82; 2,658 bytes, SHA-256 `47a9203e504497bbecc2c09dc8b2c6163e368565d4ab096cc367c1627130f8a1`):
  > - **`v0.7.2`, notifications to OpenClaw and to a generic webhook, is in work** (D211, D212, 2027-01-01; `v0.7.2-plan.md`): two new providers beside email, ntfy and Pushover, after a change for every provider, a failed send never stops the monitoring, and a provider whose settings can't be used still refuses the start. A block by recreation.gov means a wait of 15 minutes instead of the end. Seven pull requests in order, each with its own approval. PR 1 (PR #290, §IN) is the decisions, the plan and the records, and PR 2 (PR #291, §IO) the change for every provider; both are merged. PR 3 (PR #292, §IP) is OpenClaw in the library and the unattended monitoring, set up by hand in `OpenClaw.yaml`: no editor before PR 5, no settings package before PR 6. The webhook is not implemented; PR 4 is the webhook in the library. Former text: §IP.
  > - Authorized now (the maintainer's "passed testing, merge it and start PR 3" of 2027-01-02 UTC): `v0.7.2`'s PR 3, its tests, its documents and its records (§IP), with PR #291's completion, and its pull request; then stop for the maintainer's review, before its merge.
  >   Not authorized and not begun: that merge before the review, `v0.7.2`'s PR 4 and every later one, a site change, another deployment or a deployment's recovery, a change of the examples or of the documentation policy's checks, a rerun, another dispatch, publication recovery, a replaced asset, a moved or recreated tag, a change of published notes, of the published release or of its images, another candidate or version, any dependency change, any product code beyond PR 3's, any workflow or release-policy change, a manual Pages run, a DNS, Cloudflare or Pages setting, a change of the container, of `campertron-unraid`, its template or the listing, a resubmission, contact with Community Applications, a forum post, a hosted setting or ruleset, installer work, any later version's work and an announcement. Former lines: §IN to §IP.
  > - Next: the maintainer's review of PR #292, with the plan's points to confirm, and their test with a real OpenClaw gateway in both modes, before the forms are built on it; its merge is owed to the next record. `v0.7.1`'s ten gates are done and recorded (§IM). The maintainer's tests of #274 are not itemized, so no record says that a real Pushover account, the forms on Windows or two physical computers were used (§Open risks); the published notes say only what the automated tests did of them, and the maintainer's testing in the report's words (D210), and since §IK the README's limitation and since §IL the site's say it in the notes' words. macOS only by the release's own starts, no Mac needed.

- **Roadmap boundaries: `v0.7.2`; `../../current-state.md`** (line 160; 328 bytes, SHA-256 `03a375bac0013dc7c9416d241a42ecbd39f91ef02558990c54f3574b28040278`):
  >   `v0.7.2` Notifications to OpenClaw and to a generic webhook (D211, D212, 2027-01-01, §IN; `v0.7.2-plan.md`), and a monitoring no failed send stops: its scope locked by its plan. PR 1 (§IN), PR 2, the change for every provider (§IO), and PR 3, OpenClaw in the library (§IP), alone are made; the webhook is not implemented.

- **The router: `v0.7.2`'s row; `../../README.md`, the router** (line 44; 564 bytes, SHA-256 `c048dc4f20cdd628120b9a074ee304d0209b06ea30153c819f570f4a01cf75f4`):
  > | `v0.7.2`, notifications to OpenClaw and to a generic webhook (D211, D212; PR 1, its decisions and plan; PR 2, a failed send and a block that never stop the monitoring; PR 3, OpenClaw in the library): the approved decisions, the scope, what a failed send does, what OpenClaw accepts, its two modes, the webhook's request, the two settings files, the secrets, what counts as delivered, the interfaces, the transfer format's extension, the tests, the seven pull requests, the risks and the points to confirm; its evidence: records §IN to §IP | `v0.7.2-plan.md` |

- **The router's maintenance: the next labels; `../../README.md`, the router** (line 85; 463 bytes, SHA-256 `34119e4d0cc6e81b5b66c0a8d54479c41650387700e33f9c8d0b5edd91a4709d`):
  > - New records take the next free label: decisions D213, technical debt TD-101, open questions #69, validation records §IQ, §IR and so on (in `history/validation/in_v0.7.2.md`, started when `ih_v0.7.1.md` neared its size recommendation; each file is listed in `history/README.md` §Validation record index; a record is historical once written), engineering rules ER-57 (add its line to `CLAUDE.md` §Invariant index and to the routing table, `task-routing.md`).

### IR. PR #292's and PR #293's completion, and `v0.7.2`'s PR 5: the generic webhook, with its settings in the three interfaces (D211, D214)

2027-01-02 UTC, by the branch `v0.7.2/webhook` (PR #294), from `master` at `2923d56ade09b2af75a48cec74b5d93e86131a3b`. It implements the plan's row PR 5 (`../../v0.7.2-plan.md` §The pull requests, in order): `Webhook.yaml`, its address and token, its validation, publisher and delivery, its form and its test notification.
Product code in the library and the two graphical applications, its tests, the rules and the records. No change of a package, a workflow, the container, a guide, an example, the README or the site; no dependency.
[V] marks what was read or run; [I] an inference.

**The approval** [V]: the maintainer's "passed testing, merge both and start the webhook" of 2027-01-02 UTC, in the working session. Then their answers to the two points the plan marked "Before PR 5": "Each campsite too" and "Visible in its box"; D214 records them. Not authorized: this pull request's merge before the maintainer's review, PR 6 and every later one, and each action `CLAUDE.md` §Approval boundaries names.
"passed testing" is all they said of their test of PR #292 and PR #293. It is not itemized, so no record says that a real OpenClaw gateway was used.

**A. PR #292's completion** [V] (owed by §IQ): merged on 2027-01-02 at 05:03:23 UTC as `5a8705b6ea5dac85ea7f5279e334324378405066` (parents `8b3cf37` and `f87c759`, tree `dee822e17a961243ae711d04b41df8006d73dd30`, the tested head's). Post-merge CI #676 (53251708320, attempt 1), a success.

**B. PR #293's completion** [V] (owed by §IQ; branch `v0.7.2/openclaw-settings`):
- Its head `2290e17678e6b945a5a9b8ef3f25ceef3334958d` passed CI #675 (53234979314) and the Release dry run #281 (53234979391), both at attempt 1.
- After PR #292's merge the branch took `master` in, as the protection asks: the head `d94e5818df7cb54cfd3098fc40c917d4afb29ca5` passed CI #677 (53251773426) and the Release dry run #282 (53251773417; 28 jobs a success, its two publication jobs skipped), both at attempt 1.
- It merged on 2027-01-02 at 05:27:46 UTC as `2923d56ade09b2af75a48cec74b5d93e86131a3b` (parents `5a8705b` and `d94e581`, tree `e65bf425bf22c343f5c91aa66ab093e742add944`, the tested head's).
- Post-merge CI #678 (53254188782, attempt 1), a success: 7,206 passed and 44 skipped of 7,250, 990 of 990, 1,079 passed and 6 skipped of 1,085; on Windows 2,315 in all, none failed.
- Both branches held no commit of their own and were deleted, locally and on GitHub.

**C. What was built** [V] (`../../business-rules-settings.md` §58, `../../engineering-rules.md` ER-57):
- **The fifth provider,** one entry of `Notifications.Senders` with its settings, its publisher and its words; no branch for it in the monitoring, the console's adapter or the controller.
- **One fixed JSON object,** with every open campsite, its dates and its booking link (D214), and the campground's page as `link`.
- **Any 2xx is delivered, by its status alone:** `NotificationHttp` gained `SendForStatus`, which never reads the answer's body.
- **An optional token:** `BearerTokens` knows a provider that needs none. Without a source no header is sent; a configured one that can't be used stops the start and the send.
- **The address as a secret its user can read** (D214). What the forms and the console did for ntfy's topic alone is the base form's now (`OnRequest`), for both.
- **The form and its test** in the interactive console, the desktop GUI and the web UI, on PR 4's shared base.
- **Sentences** that name the providers say "by email, ntfy, Pushover, OpenClaw or a webhook"; lists of the files have `Webhook.yaml` after `OpenClaw.yaml`.
- **The release's smoke test** of the desktop GUI checks that the new editor initialized; its lines have no new word.

**D. What PR 5 settled itself** [V], each for the maintainer's review: the names of the JSON fields; that the list of campsites is never cut, while `message` keeps ntfy's limit; the kinds and words of a failure; the form's labels and hints.
One thing beside the webhook: with seven files the desktop GUI's file list wraps to a second row at some widths, and "Open settings folder" then came before the last file on the screen but after it by the Tab key. The button stands at the list's last row since.

**E. The documents** [V]: D214; business-rules-settings §58, with the sentences of §13, §15, §28, §31, §53 and §54 that name the files; ER-57, with ER-34's, ER-37's and ER-39's sentences; the architecture, the maps, the inventory, the routing table, the plan, the roadmap and the current state. The guides are PR 7's.

**The tests** [V]: `WebhookPublishTests` (16 tests, 57 cases), `WebhookSettingsTests` (14 tests, 23 cases), `WebhookMonitoringTests` (10 tests, 11 cases), `WebhookFormTests` (12 tests, 20 cases), `InteractiveWebhookTests` (5 tests, 5 cases), `WebhookSettingsEditorTests` (6 tests, 12 cases) and `WebhookPageTests` (3 tests, 3 cases) are new; `TransferExportTests` has one more test (2 cases) and `V072PlanTests` three more and one fewer: 135 more cases.
  Changed for a seventh file in the lists and a fifth provider, and for the sentences that name them: the classes that hold those lists, menus, keyboard orders and words. The record classes follow the new labels. One test of `V072PlanTests` is removed, because its subject ended: it held that no product file names the webhook's settings yet. None was ignored or made explicit.

**The negative controls** [V] (each a defect put into a copy, never committed, then the webhook's library, form and console classes run inside `.github/test-network/run-contained.sh`):

| Control | The defect | Seen |
|---|---|---|
| YT01 | a configured token that can't be used is no token | `WithoutAToken_NoHeaderIsSent_AndAConfiguredOneThatCantBeUsed_StopsTheSend`, `TheToken_ComesFromItsFile_ThenItsVariable_ThenWebhookYaml_OrIsNone` and 1 more |
| YT02 | the answer's body is read | `ADelivery_IsOnePost_OfOneFixedObject_WithTheTokenInItsHeaderOnly` |
| YT03 | a 3xx is delivered | `ARedirect_IsRefused_AndItsTargetIsNeverAsked`, `EveryOtherStatus_IsAFailureOfItsKind` |
| YT04 | only 200 is delivered | `ADelivery_OverTheProductsHandler_IsOneRequest_AndWaitsForNoBody`, `AnySuccess_IsDelivered_ByItsStatusAlone` and 3 more |
| YT05 | an empty user name is accepted | `AnAddress_IsHttpOrHttps_WithItsPathAndQuery_AndNothingElse` |
| YT06 | the address is no known secret | `TheAddress_IsASecret_WholeAndInItsParts`, `TheTokenAndTheAddress_AreSecretsOfTheRun_AndForgottenWithIt` |
| YT07 | the address outlives the run | `TheAddress_IsASecret_WholeAndInItsParts`, `TheTokenAndTheAddress_AreSecretsOfTheRun_AndForgottenWithIt` |
| YT08 | the older outputs use the webhook | `TheOlderOutputs_NeverUseTheWebhook` |
| YT09 | a refused message is the provider's failure | `EveryOtherStatus_IsAFailureOfItsKind`, `ARefusedMessage_HoldsBackItsSearchAlone` |
| YT10 | a campsite without its dates | `EveryCampsiteIsInTheList_HoweverMany_AndItsNameIsCleaned`, `TheMessage_IsNtfysTexts_TheCampgroundsPage_AndEveryCampsiteWithItsDates` and 1 more |
| YT11 | the message links the campsite, not the campground | `TheMessage_IsNtfysTexts_TheCampgroundsPage_AndEveryCampsiteWithItsDates` |
| YT12 | the old address stays in the backup | `ASaveThatTakesTheAddressOrTheToken_LeavesItInNoBackup`, `TheToken_IsWriteOnly_TheAddressIsNot_AndNeitherStaysInABackup` |
| YT13 | the address is shown at the terminal | `EverythingOfTheForm_HasALabelAHintAndAKeyOfTheFile_AndNamesEveryFieldOfTheJson`, `TheAddress_IsShownOnlyAfterAYes` and 1 more |
| YT14 | the changes' lines are shown without asking | `TheAddress_IsShownOnlyAfterAYes` |
| YT15 | the start never checks the webhook's settings | `AStartThatCantUseIt_IsRefused_BeforeAnySearch` |
| YT16 | the test keeps the address | `ATest_RefusesWhatTheStartWould_AndSaysAReceiversFailure` |
| YT17 | the readable-by-others notice only for a token | `AMissingFile_IsANewOne_ThatOnlyASaveCreates_ForItsOwnerOnly` |
| YT18 | the general form never judges the webhook | `EachValue_IsJudgedByItsOwnRule`, `OnlyNotifications_UsesTheWebhook_AndAMissingTokenIsNoProblem` and 4 more |
| YT19 | a missing token is warned about | `AFileThatIsOff_SaysSo_AndNeedsNoAddressYet`, `EachValue_IsJudgedByItsOwnRule` and 2 more |

A twentieth, without the check of a user name in the address, was seen by no test: the check of an at sign before the path already refuses every such address, so the first was redundant and is removed.

**The validation** [V]:
- Clean Debug and Release builds of a copy: 0 errors and 43 warnings each, as before.
- The suites, each inside `.github/test-network/run-contained.sh`, no packet beyond loopback: 7,326 passed and 44 skipped of 7,370 unit, 1,002 of 1,002 GUI, 1,082 passed and 6 skipped of 1,088 web.
- The documentation policy's 118 tests and the release policy's 1,045 cases passed; the vulnerability scan found nothing in the seven projects.
- The desktop GUI's editor was drawn headless in Light at 720 pixels and in Dark at 1300 and looked at: nothing cut, the message beside its field.

**The size:** the always-loaded core went from 102,061 to 103,144 characters, 36,856 below its limit.

**What was not done and is owed** [V]: this pull request's checks and its merge, to the next record. No real receiver was called: the tests used a handler of their own and stand-ins on loopback, on Linux x64, with headless windows, scripted terminals and the web host's pages read as text. Whether a real receiver takes the object is the maintainer's test, with these forms.
The Windows CI job runs none of OpenClaw's or the webhook's classes: its list is in the workflow, which this approval does not cover.

**Regression checks for later changes:** after a change of the webhook's request, its settings, its form or what a report hides, run the classes ER-57 names, then YT01 to YT19.

**The text moved out of the core** (9 blocks, each unchanged, its lines as they stood at `2923d56a`; the SHA-256 is of the text with its last line break):
- **The top: Last verified; `../../current-state.md`** (line 5; 222 bytes, SHA-256 `b3821d64ba7224a593fd0a699472b18ba797c9eb9e8c8570e6754fa097e9457d`):
  > Last verified: 2027-01-02 UTC (after `v0.7.2`'s PR 4, OpenClaw's settings in the interfaces, §IQ; earlier ones: §IP back to §DE; former text: §IQ). Update this file in the same pull request as any change it describes.

- **Repository: `master`; `../../current-state.md`** (line 9; 475 bytes, SHA-256 `204db6e1137969b295892a3bd50265470eede45865856dc4c4190df25463b8dd`):
  > - `master` is `v0.7.1`'s source commit `5594ee5` (tree `4edda0e8…`; PR #285's merge) plus its publication's records (§IJ), the README's publication-time edits (§IK), the site's update (§IL), its deployment's record with `v0.7.1`'s closeout (§IM), `v0.7.2`'s decisions and plan (§IN), its first product change, a failed send and a block that never stop the monitoring (§IO), OpenClaw in the library (§IP) and its settings in the interfaces (§IQ). Former text: §IQ.

- **Repository: the validation baseline; `../../current-state.md`** (line 12; 384 bytes, SHA-256 `32d351f97383462ccda9ca5c9ad8640ebda8a3072b3bddfae6fa6c6b0ed25965`):
  > - The .NET validation baseline since §IQ: 9,325 tests (7,250 unit, 990 GUI, 1,085 web; inside `.github/test-network/run-contained.sh` 50 skipped: 30 Windows-only, twenty that run only in an isolated network namespace), 0 errors and 43 warnings at 43 sites (32 identities), 1,045 release-policy cases and 118 documentation-policy tests (in CI 117 and one skipped). Former text: §IQ.

- **§Changes on `master` since `v0.7.1`: the merges; `../../current-state.md`** (line 37; 226 bytes, SHA-256 `c39f67eaff13f43b3515e566c855ff9a5721b51949041801fbe95f632c4b1797`):
  > PR #291's merge and its post-merge CI #672, a success, are recorded in §IP, and PR #292's checks in §IQ; PR #292's merge and PR #293's, which change no site file, are owed to the next record. The earlier ones: §GF to §IO.

- **Roadmap position: `v0.7.2`, authorized now, not authorized and what is next; `../../current-state.md`** (lines 80 to 83; 2,781 bytes, SHA-256 `d7deac5153e95a654c55b2a30a6577ba2e4e7009aefb8f7bc641dd04924f9a4c`):
  > - **`v0.7.2`, notifications to OpenClaw and to a generic webhook, is in work** (D211 to D213, 2027-01-01; `v0.7.2-plan.md`): two new providers beside email, ntfy and Pushover, after a change for every provider, a failed send never stops the monitoring, and a provider whose settings can't be used still refuses the start. A block by recreation.gov means a wait of 15 minutes instead of the end. Seven pull requests in order, each with its own approval. PR 1 (PR #290, §IN) is the decisions, the plan and the records, and PR 2 (PR #291, §IO) the change for every provider; both are merged. PR 3 (PR #292, §IP) is OpenClaw in the library and the unattended monitoring. PR 4 (PR #293, §IQ) is its settings and its test in the three interfaces, before the webhook (D213); it holds PR #292's commits, which merge first. The webhook is not implemented; PR 5 is the webhook with its settings, and no settings package carries either provider before PR 6. Former text: §IQ.
  > - Authorized now (the maintainer's "I'm not doing that, build settings first" of 2027-01-02 UTC): `v0.7.2`'s PR 4, its tests, its documents and its records (§IQ), and its pull request; then stop for the maintainer's review of it and of PR #292, before either merge.
  >   Not authorized and not begun: either merge before the review, `v0.7.2`'s PR 5 and every later one, a site change, another deployment or a deployment's recovery, a change of the examples or of the documentation policy's checks, a rerun, another dispatch, publication recovery, a replaced asset, a moved or recreated tag, a change of published notes, of the published release or of its images, another candidate or version, any dependency change, any product code beyond PR 4's, any workflow or release-policy change, a manual Pages run, a DNS, Cloudflare or Pages setting, a change of the container, of `campertron-unraid`, its template or the listing, a resubmission, contact with Community Applications, a forum post, a hosted setting or ruleset, installer work, any later version's work and an announcement. Former lines: §IN to §IQ.
  > - Next: the maintainer's review of PR #292 and PR #293, with the plan's points to confirm, and their test with a real OpenClaw gateway in both modes, by the new forms; both merges are owed to the next record. `v0.7.1`'s ten gates are done and recorded (§IM). The maintainer's tests of #274 are not itemized, so no record says that a real Pushover account, the forms on Windows or two physical computers were used (§Open risks); the published notes say only what the automated tests did of them, and the maintainer's testing in the report's words (D210), and since §IK the README's limitation and since §IL the site's say it in the notes' words. macOS only by the release's own starts, no Mac needed.

- **Roadmap boundaries: `v0.7.2`; `../../current-state.md`** (line 161; 375 bytes, SHA-256 `c26cfb0f5a391c08e96f9402452a3741f023b6bc4138e6a15edcd09f64d3ae0b`):
  >   `v0.7.2` Notifications to OpenClaw and to a generic webhook (D211 to D213, 2027-01-01, §IN; `v0.7.2-plan.md`), and a monitoring no failed send stops: its scope locked by its plan. PR 1 (§IN), PR 2, the change for every provider (§IO), PR 3, OpenClaw in the library (§IP), and PR 4, its settings in the interfaces (§IQ), alone are made; the webhook is not implemented.

- **Open risks: OpenClaw; `../../current-state.md`** (line 135; 526 bytes, SHA-256 `138875e911eb9c25f43c9621f1c07711667833271a2009d95be6151c7b563c30`):
  > - **OpenClaw met only stand-ins (§IP, §IQ):** no request went to a real gateway, and its forms met headless windows, scripted terminals and pages read as text only. Accepted says neither that its agent finished nor that it told anybody, and its hooks are another project's interface, read on two days. Its hook token can start agent runs, so whoever reads it can use the agent's tools; `OpenClaw.yaml` can keep it in plain text. Linux x64 only: its classes are not in the Windows job's list yet, which is a workflow change.

- **The router: `v0.7.2`'s row; `../../README.md`, the router** (line 44; 604 bytes, SHA-256 `3f71af00bcf3b189c733d1df1e79f0ccf1e72080f2c6a1ef7a2560d34a4161f2`):
  > | `v0.7.2`, notifications to OpenClaw and to a generic webhook (D211 to D213; PR 1, its decisions and plan; PR 2, a failed send and a block that never stop the monitoring; PR 3, OpenClaw in the library; PR 4, its settings in the interfaces): the approved decisions, the scope, what a failed send does, what OpenClaw accepts, its two modes, the webhook's request, the two settings files, the secrets, what counts as delivered, the interfaces, the transfer format's extension, the tests, the seven pull requests, the risks and the points to confirm; its evidence: records §IN to §IQ | `v0.7.2-plan.md` |

- **The router's maintenance: the next labels; `../../README.md`, the router** (line 85; 463 bytes, SHA-256 `5406fcd8bafbe36c4410ea2232f382cb4603ea5a4523d6caa677fa9820046c6c`):
  > - New records take the next free label: decisions D214, technical debt TD-101, open questions #69, validation records §IR, §IS and so on (in `history/validation/in_v0.7.2.md`, started when `ih_v0.7.1.md` neared its size recommendation; each file is listed in `history/README.md` §Validation record index; a record is historical once written), engineering rules ER-57 (add its line to `CLAUDE.md` §Invariant index and to the routing table, `task-routing.md`).

### IS. PR #294's completion, and `v0.7.2`'s PR 6: OpenClaw's and the webhook's settings in Export, Import and Beam, format 3 (D211)

2027-01-02 UTC, by the branch `v0.7.2/transfer` (PR #295), from `master` at `09cb4d5ae6b5410a5d88e184b98c76725bb7ee25`. It implements the plan's row PR 6 (`../../v0.7.2-plan.md` §The pull requests, in order): a settings package carries `OpenClaw.yaml` and `Webhook.yaml`, and each of their three secrets when its user chose it.
Product code of `CampertronLibrary/function/Transfer` with one sentence of the interactive console's help, its tests, one correction of a test helper (TD-101), the rules and the records. No change of a package, a workflow, the container, a guide, an example, the README or the site; no dependency; no new product decision.
[V] marks what was read or run; [I] an inference.

**The approval** [V]: the maintainer's "approved" of 2027-01-02 UTC, in the working session, in answer to whether to merge pull request #294 and start PR 6, which adds both providers' settings to Export, Import and Beam. Not authorized: this pull request's merge before the maintainer's review, PR 7, and each action `CLAUDE.md` §Approval boundaries names.
Nothing more was said of PR #294, so no record says what the maintainer tried of it, or that a real receiver was used.

**A. PR #294's completion** [V] (owed by §IR; branch `v0.7.2/webhook`):
- Its head `6ea11b7620d8cbf2f5f11ebfb3509ba2729fa7ea` passed CI #679 (53258012745) and the Release dry run #283 (53258012727; 28 jobs a success, its two publication jobs skipped), both at attempt 1.
- It merged on 2027-01-02 at 11:42:54 UTC as `09cb4d5ae6b5410a5d88e184b98c76725bb7ee25` (parents `2923d56` and `6ea11b7`, tree `0fa55953e0295ec7bb3842eb40207c51f03cac17`, the tested head's).
- **Post-merge CI #680 (53292508763, attempt 1) failed** in its required job: 7,326 passed and 44 skipped of 7,370, 1,001 passed and **one failed** of 1,002 desktop GUI tests, 1,082 passed and 6 skipped of 1,088; the Windows job a success. It was not rerun.
- The failed test is `ParitySyncKeyboardTests.TheMonitoringsCloseQuestion_EnterTakesKeepOpen_EscapeToo_AndStopAndCloseOnlyByItsOwnKey`: a race in its own helper, and no defect of the product or of PR #294 (TD-101, point E). The same tree had passed CI #679.
- The branch held no commit of its own.

**B. What was built** [V] (`../../business-rules-settings.md` §59, `../../engineering-rules.md` ER-46, ER-47, ER-56, ER-57):
- **Format 3:** format 2 with the kinds `openclaw`, `webhook`, `secret-openclaw-token`, `secret-webhook-url` and `secret-webhook-token`. The entries alone choose it, so a package without either provider is format 1 or 2, byte for byte what it was. An older Campertron refuses it whole as made by a newer one.
- **Export:** each file without its secrets and paths; each secret only when chosen, and only encrypted. A file that repeats its token, or the webhook's address or a long part of it, outside its setting is not exported.
- **Import:** each token into a new owner-only file, the webhook's address into an owner-only `Webhook.yaml`; this computer's own values kept; both files in the backup set, the read-back, the rollback and the removal of a superseded file; never over a search of either name.
- **Where it sends:** the preview names the scheme, host and port of a provider the import turns on or points elsewhere, says when that is this computer itself, and says when this computer's own token would go there.
- **The three interfaces and Beam** needed no code of their own for it: they take the files, the secrets and the sentences from the core, and Beam's protocol 1 is unchanged.

**C. Formats 1 and 2 are unchanged** [V]: `v0.7.1`'s own source (`5594ee5`, built in a temporary worktree) and this branch wrote the same five-entry format 2 package to the same 1,364 bytes, SHA-256 `2358c431b408b517094b07ed623701d86a1669a493285280f9efe1a85130c501`. That value is a test now, beside format 1's.
The other way round, `v0.7.1`'s own reader was given two format 3 packages of this branch, a plain one and an encrypted one: it refused both before any entry, as `NewerFormat`, "This settings package was made by a newer version of Campertron. Update Campertron to read it." Beam's receiver there judges with that same reader.

**D. What PR 6 settled itself** [V], each for the maintainer's review:
- The preview's sentences on where a provider sends, and that they show the host. Some services put a key into the host's name; such a key would then be in the preview.
- A part of the webhook's address of at least 8 characters, found elsewhere in the file, stops its export; a shorter one is a word like another.
- A webhook that arrives on and without its address is imported and said to be incomplete, as ntfy without a topic is.
- Found beside it: a package's `Email.yaml` or `Ntfy.yaml` can name another server too, and this computer's own password or token would then go there. The preview says that the file is replaced and that the secret is kept, but not where it will be sent (seen in a run of this branch with made-up servers). That is so since `v0.4.0`, and whether those two get the same sentence was left to the maintainer (point G).
- A search under a provider's name can't be exported under it, and the sentence says so: "Rename it to export it."

**E. TD-101** [V] (`../technical-debt.md`, tests only, in a commit of its own): the headless window's key release runs the waiting jobs before it uses the window, and one of them was the close the test had asked for. Its helper now accepts a disposed window at the release when that window is really closed, and nothing else. A new test forces that order: without the correction it fails with CI #680's own error, with it it passes.

**F. The documents** [V]: business-rules-settings §59, with the sentences of §55, §56 and §58 that said what a package doesn't carry; ER-46, ER-47, ER-56 and ER-57; the design's §Format 3; the architecture, the maps, the inventory, the routing table, the plan, the roadmap and the current state; TD-101. The guides are PR 7's: `docs/transfer.md` and `docs/notifications.md` still speak of version 0.7.1's settings alone.

**G. The review, and email's and ntfy's servers** [V]: the pull request's first head, `929f2202`, passed CI #681 (53295633531) and the Release dry run #284 (53295633462), each at its attempt 1, with the Windows job's 6 of 6 tests of the transfer's access rules. The maintainer was asked whether an imported `Email.yaml` or `Ntfy.yaml` should get the same warning and whether to merge, and answered "approved, yes add it" (2027-01-02).
- So the preview now says where email and ntfy then send, in a package of any format, and when this computer's own password, topic or token goes there. Email's server is said whenever it changes, on or off, for `outputTo: Email` ignores `enabled`.
- An import still never reads `CAMPERTRON_EMAIL_PASSWORD` or `CAMPERTRON_NTFY_TOKEN`: where only the variable can hold the secret, the sentence names it "where it is set on this computer", also for a user who set none.
- The files an import writes are what they were; only the preview says more. Neither `v0.7.1` nor an older version says it.

**The tests** [V]: 84 more cases, all in existing classes: `TransferSecretImportTests` 23 tests (43 cases), `TransferExportTests` 14 (31), `InteractiveTransferTests` and `V072PlanTests` 2 each, `InteractiveBeamTests`, `TransferCardTests`, `BeamCardTests`, `TransferPageTests`, `BeamPageTests` and `ParitySyncKeyboardTests` (TD-101) 1 each.
  Changed for format 3, the seventh settings file or a sentence that names them: `TransferNamesAndKindsTests`, `TransferReaderSafetyTests`, `TransferBoundaryTests`, `TransferWindowsAclTests` (also the two token files and the webhook address's rule), `OpenClawSettingsTests`, `WebhookSettingsTests`, `BeamFlowTests`, `InteractiveConsoleTests`, `V071PortabilityTests`, `V071GuidesTests`, and the transfer's other classes that hold those words. The record classes follow the new labels. None was removed, ignored or made explicit.

**The negative controls** [V] (each a defect put into a copy, never committed, then the export's, the secrets' import's and the failures' classes run inside `.github/test-network/run-contained.sh`):

| Control | The defect | Seen |
|---|---|---|
| YU01 | format 3 is written as format 2 | `AKindOfFormatThree_InAnOlderFormatsPackage_RefusesItWhole`, `EachSecret_IsExportedOnlyWhenChosen_FromItsOwnSource_InTheEncryptedPackage` and 3 more |
| YU02 | the receiver is told 0.7.1 | `WhatNeedsFormatThree_IsSaidBeforeTheExport_AndInItsResult` |
| YU03 | a variable's token is exported | by none alone: a second check, behind the one YU25 removes |
| YU04 | the address stays in the exported text | `AShortPath_DoesNotStopTheExport`, `EachSecret_IsExportedOnlyWhenChosen_FromItsOwnSource_InTheEncryptedPackage` and 6 more |
| YU05 | a token file's path is exported | `EachSecret_IsExportedOnlyWhenChosen_FromItsOwnSource_InTheEncryptedPackage`, `TheirSettings_AreExported_WithoutThisComputersKeys_ByTextEdits` |
| YU06 | a part of the address in a comment is exported | `ASecretOutsideItsSetting_KeepsTheFileOut_ByName` |
| YU07 | an address that can't be used is exported | `TheAddress_IsOfferedWhereItCouldBeUsed_AndNeverRepeated` |
| YU08 | the destination is not said | `ALoopbackGateway_IsSaidToBeThisComputer`, `AnotherGateway_WithThisComputersToken_IsSaid_ByItsServerOnly` and 2 more |
| YU09 | the whole address is said | `ACarriedSecret_InTheSettingsTextItself_RefusesThatFile`, `AFailureAtEveryStep_LeavesBothFilesAsTheyWere_OrStaysApplied_AfterTheCommit` and 6 more |
| YU10 | loopback is not explained | `ALoopbackGateway_IsSaidToBeThisComputer` |
| YU11 | this computer's token sent elsewhere is not said | `AnotherGateway_WithThisComputersToken_IsSaid_ByItsServerOnly`, `AnotherWebhookAddress_WithThisComputersToken_IsSaid_ByItsServerOnly` and 1 more |
| YU12 | a variable's token is not counted as this computer's | `AnotherGateway_WithThisComputersToken_IsSaid_ByItsServerOnly` |
| YU13 | the address goes into a file others read | `TheAddress_IsNotImported_IntoAFileOthersCanRead_AndAChangeOfThatRefusesTheApply` |
| YU14 | the address's protection is not in the revision | by none alone: its effect is on Windows only |
| YU15 | an address that can't be used is imported | `ASecretThatCanNotBeUsed_OrIsLeftOut_IsNotImported_AndTheRestIs` |
| YU16 | a token no header carries is imported | `ASecretThatCanNotBeUsed_OrIsLeftOut_IsNotImported_AndTheRestIs` |
| YU17 | the backup keeps the address | `AFailureAtEveryStep_LeavesBothFilesAsTheyWere_OrStaysApplied_AfterTheCommit`, `ARollbackThatFailsToo_NamesTheProvidersFiles` and 3 more |
| YU18 | a search of the name is written over | `ACreatedFileThatChangedSince_IsNotRemoved`, `AFailureAtEveryStep_EndsWithNothingChanged_OrStaysApplied_AfterTheCommit` and 56 more |
| YU19 | a webhook without an address refuses the package | `ASearchOfTheName_IsNeverWrittenOver_BeforeOrAfterThePreview`, `AWebhookOnWithoutAnAddress_IsImported_AndSaidToBeIncomplete` and 1 more |
| YU20 | this computer's address is lost | `AnotherWebhookAddress_WithThisComputersToken_IsSaid_ByItsServerOnly`, `ASecretThatCanNotBeUsed_OrIsLeftOut_IsNotImported_AndTheRestIs` and 2 more |
| YU21 | a superseded token's file is kept | `AFailureAtEveryStep_LeavesBothFilesAsTheyWere_OrStaysApplied_AfterTheCommit`, `ASecondImport_GetsNewTokenFiles_AndRemovesOnlyTheOnesItSuperseded` |
| YU22 | a file another provider names is removed | `ARollbackThatFailsToo_NamesTheProvidersFiles`, `ASecondImport_GetsNewTokenFiles_AndRemovesOnlyTheOnesItSuperseded` |
| YU23 | a search of the name keeps a superseded file | `ASearchOfTheName_DoesNotKeepASupersededSecretFile` |
| YU24 | the preview shows the address's change | `AFailureAtEveryStep_LeavesBothFilesAsTheyWere_OrStaysApplied_AfterTheCommit`, `ARollbackThatFailsToo_NamesTheProvidersFiles` and 3 more |
| YU25 | a variable's token is offered (the check before YU03's) | `TheTokens_AreOfferedByTheirSource_NeverAVariablesValue` |
| YU26 | YU03 and YU25 together | `TheTokens_AreOfferedByTheirSource_NeverAVariablesValue` |
| YU27 | email's server is not said | `AMailServer_IsSaid_OnlyWhereItIsAnother_AndAsItIsAskedFor`, `AnotherMailServer_WithThisComputersPassword_IsSaid_WhetherEmailIsOnOrNot` and 1 more |
| YU28 | this computer's SMTP password sent elsewhere is not said | `AMailServer_IsSaid_OnlyWhereItIsAnother_AndAsItIsAskedFor`, `AnotherMailServer_WithThisComputersPassword_IsSaid_WhetherEmailIsOnOrNot` |
| YU29 | email's server is said only when email is on | `AMailServer_IsSaid_OnlyWhereItIsAnother_AndAsItIsAskedFor`, `AnotherMailServer_WithThisComputersPassword_IsSaid_WhetherEmailIsOnOrNot` |
| YU30 | another mail port is taken for the same server | `AMailServer_IsSaid_OnlyWhereItIsAnother_AndAsItIsAskedFor` |
| YU31 | a mail server's name is shown as written | `AMailServer_IsSaid_OnlyWhereItIsAnother_AndAsItIsAskedFor` |
| YU32 | a name that is no host name is not said | `AMailServer_IsSaid_OnlyWhereItIsAnother_AndAsItIsAskedFor` |
| YU33 | ntfy's server is not said | `AnotherNtfyServer_WithThisComputersTopicOrToken_IsSaid`, `TheProvidersThatThenSend_AreNamed_AndWhatTheImportTurnsOnOrOff` |
| YU34 | this computer's topic sent elsewhere is not said | `AnotherNtfyServer_WithThisComputersTopicOrToken_IsSaid`, `TheProvidersThatThenSend_AreNamed_AndWhatTheImportTurnsOnOrOff` |
| YU35 | this computer's token file is not counted | `AnotherNtfyServer_WithThisComputersTopicOrToken_IsSaid` |
| YU36 | ntfy's variable is not named | `AnotherNtfyServer_WithThisComputersTopicOrToken_IsSaid`, `TheProvidersThatThenSend_AreNamed_AndWhatTheImportTurnsOnOrOff` |
| YU37 | a secret that stays with its server is warned about | `AnotherNtfyServer_WithThisComputersTopicOrToken_IsSaid`, `AnotherWebhookAddress_WithThisComputersToken_IsSaid_ByItsServerOnly` and 1 more |
| YU38 | OpenClaw's or the webhook's own token sent elsewhere is not said | `AnotherGateway_WithThisComputersToken_IsSaid_ByItsServerOnly`, `AnotherWebhookAddress_WithThisComputersToken_IsSaid_ByItsServerOnly` and 1 more |

YU27 to YU38 are of point G; YU38 repeats YU11 in the rule that replaced YU11's line.

YU03 alone changed nothing that can be seen: the offer's check stands before it, and YU25 and YU26 show that the test sees the defect once that check is gone. YU14 alone changed nothing on Linux, where the file's mode is in the revision anyway; the fact matters for Windows' access rules, which `TransferWindowsAclTests` covers in the Windows CI job.

**The validation** [V]:
- Clean Debug and Release builds of a copy: 0 errors and 43 warnings each, as before.
- The suites, each inside `.github/test-network/run-contained.sh`, no packet beyond loopback: 7,405 passed and 44 skipped of 7,449 unit, 1,005 of 1,005 GUI, 1,084 passed and 6 skipped of 1,090 web.
- The documentation policy's 118 tests and the release policy's 1,045 cases passed; the vulnerability scan found nothing in the seven projects.

**The size:** the always-loaded core went from 103,144 to 104,160 characters, 35,840 below its limit.

**What was not done and is owed** [V]: this pull request's last checks and its merge, to the next record. No package went between two physical computers, and none was given to a published program, only to `v0.7.1`'s source built here: the tests used temporary folders, loopback, headless windows, scripted terminals and pages read as text, on Linux x64. The Windows rules for the two token files and the webhook's address run only in this pull request's Windows CI job. No real gateway or receiver was called, and no real token was used.
The Windows CI job's list still has none of OpenClaw's or the webhook's own classes: a workflow change, which this approval does not cover.

**Regression checks for later changes:** after a change of what a package carries of either provider, run the classes ER-46 and ER-47 name, then YU01 to YU38.

**The text moved out of the core** (10 blocks, each unchanged, its lines as they stood at `09cb4d5a`; the SHA-256 is of the text with its last line break):
- **The top: Last verified; `../../current-state.md`** (line 5; 204 bytes, SHA-256 `848e30ad5e26034d2f2d34f66efa4a26d1d27fcc3010f7b63ea42cac7b46212b`):
  > Last verified: 2027-01-02 UTC (after `v0.7.2`'s PR 5, the generic webhook, §IR; earlier ones: §IQ back to §DE; former text: §IR). Update this file in the same pull request as any change it describes.

- **Repository: `master`; `../../current-state.md`** (line 9; 507 bytes, SHA-256 `ce2a1f92216b29aaf154c39219fd64742821d267ea8186c58a1c3672286c7537`):
  > - `master` is `v0.7.1`'s source commit `5594ee5` (tree `4edda0e8…`; PR #285's merge) plus its publication's records (§IJ), the README's publication-time edits (§IK), the site's update (§IL), its deployment's record with `v0.7.1`'s closeout (§IM), `v0.7.2`'s decisions and plan (§IN), its first product change, a failed send and a block that never stop the monitoring (§IO), OpenClaw in the library (§IP) and its settings in the interfaces (§IQ), and the generic webhook (§IR). Former text: §IR.

- **Repository: the validation baseline; `../../current-state.md`** (line 12; 386 bytes, SHA-256 `5eea1ecab8f76ab79810be6df669e463801bec661483b68e73468de385baaf85`):
  > - The .NET validation baseline since §IR: 9,460 tests (7,370 unit, 1,002 GUI, 1,088 web; inside `.github/test-network/run-contained.sh` 50 skipped: 30 Windows-only, twenty that run only in an isolated network namespace), 0 errors and 43 warnings at 43 sites (32 identities), 1,045 release-policy cases and 118 documentation-policy tests (in CI 117 and one skipped). Former text: §IR.

- **§Changes on `master` since `v0.7.1`: the merges; `../../current-state.md`** (line 38; 213 bytes, SHA-256 `4338da3ac63dc6af13276ed7f0172d8c29b27b122b0a0f0e494bfc597b12f258`):
  > PR #292's and PR #293's merges and their post-merge CI #676 and #678, both a success, are recorded in §IR; PR #294's merge, which changes no site file, is owed to the next record. The earlier ones: §GF to §IP.

- **Roadmap position: `v0.7.2`, authorized now, not authorized and what is next; `../../current-state.md`** (lines 81 to 84; 2,719 bytes, SHA-256 `58bdec3328587d2be8a1431ea6dda1bda88cd9ac872c85ad08d0a6303c8a3e99`):
  > - **`v0.7.2`, notifications to OpenClaw and to a generic webhook, is in work** (D211 to D214, 2027-01-01; `v0.7.2-plan.md`): two new providers beside email, ntfy and Pushover, after a change for every provider, a failed send never stops the monitoring, and a provider whose settings can't be used still refuses the start. A block by recreation.gov means a wait of 15 minutes instead of the end. Seven pull requests in order, each with its own approval. PR 1 (PR #290, §IN) is the decisions, the plan and the records, and PR 2 (PR #291, §IO) the change for every provider; both are merged. PR 3 (PR #292, §IP) is OpenClaw in the library and the unattended monitoring. PR 4 (PR #293, §IQ) is its settings and its test in the three interfaces, before the webhook (D213); both are merged. PR 5 (PR #294, §IR) is the generic webhook with its settings and its test in the three interfaces (D214). No settings package carries either provider before PR 6. Former text: §IR.
  > - Authorized now (the maintainer's "passed testing, merge both and start the webhook" of 2027-01-02 UTC): the merges of PR #292 and PR #293, done, and `v0.7.2`'s PR 5, its tests, its documents and its records (§IR), and its pull request; then stop for the maintainer's review, before its merge.
  >   Not authorized and not begun: that merge before the review, `v0.7.2`'s PR 6 and every later one, a site change, another deployment or a deployment's recovery, a change of the examples or of the documentation policy's checks, a rerun, another dispatch, publication recovery, a replaced asset, a moved or recreated tag, a change of published notes, of the published release or of its images, another candidate or version, any dependency change, any product code beyond PR 5's, any workflow or release-policy change, a manual Pages run, a DNS, Cloudflare or Pages setting, a change of the container, of `campertron-unraid`, its template or the listing, a resubmission, contact with Community Applications, a forum post, a hosted setting or ruleset, installer work, any later version's work and an announcement. Former lines: §IN to §IR.
  > - Next: the maintainer's review and test of PR #294, the webhook, by its forms; its merge is owed to the next record. `v0.7.1`'s ten gates are done and recorded (§IM). The maintainer's tests of #274 are not itemized, so no record says that a real Pushover account, the forms on Windows or two physical computers were used (§Open risks); the published notes say only what the automated tests did of them, and the maintainer's testing in the report's words (D210), and since §IK the README's limitation and since §IL the site's say it in the notes' words. macOS only by the release's own starts, no Mac needed.

- **Roadmap boundaries: `v0.7.2`; `../../current-state.md`** (line 162; 369 bytes, SHA-256 `6f48a9239515d60dbc42569835e1b1963c18b05527b9184989ef87e87cbdaef9`):
  >   `v0.7.2` Notifications to OpenClaw and to a generic webhook (D211 to D214, 2027-01-01, §IN; `v0.7.2-plan.md`), and a monitoring no failed send stops: its scope locked by its plan. PR 1 (§IN), PR 2, the change for every provider (§IO), PR 3, OpenClaw in the library (§IP), PR 4, its settings in the interfaces (§IQ), and PR 5, the webhook (§IR), alone are made.

- **Open risks: OpenClaw and the webhook; `../../current-state.md`** (line 136; 839 bytes, SHA-256 `f1f92754a097b6323455f30d1ce151338c123cd01685765c869ebe2437bb6362`):
  > - **OpenClaw and the webhook met only stand-ins in the tests (§IP to §IR):** no test sent a request to a real gateway or receiver, and their forms met headless windows, scripted terminals and pages read as text only. The maintainer's tests of PR #292 and PR #293 passed, as they reported it, not itemized: no record says that a real gateway was used. Accepted says neither that its agent finished nor that it told anybody, and its hooks are another project's interface, read on two days. A webhook's 2xx proves less, and its address often holds a key, which `Webhook.yaml` keeps in plain text. Its hook token can start agent runs, so whoever reads it can use the agent's tools; `OpenClaw.yaml` can keep it in plain text. Linux x64 only: their classes are not in the Windows job's list yet, which is a workflow change. Former text: §IR.

- **Open risks: TD-79; `../../current-state.md`** (line 149; 717 bytes, SHA-256 `9fa930fd4ee8390e20ee98776dd4b979eba7ba7a906c23ca406440f28a16ae0b`):
  > - **TD-79 (D165, §FI):** the containment's check can meet a build's worker node that is still ending (once in 60 local builds); open, accepted; an occurrence in required CI stops progress, never rerun unchanged. The audit ran on Linux x64 only. Since §IB more can stop a required check without a defect of the change it checks: a test host that is still ending (TD-98), classified first and never rerun without approval; a desktop GUI test that looked at the window's Beam before its end was published (TD-99, §IC) is corrected since §ID. One that counted the hosted web UI's browser openings before a start had ended (TD-100, PR #281's CI #647) is corrected since §IE. Former text: §IB, §IC, §ID, then §IE.

- **The router: `v0.7.2`'s row; `../../README.md`, the router** (line 44; 641 bytes, SHA-256 `aa0b3550f76e5eb39afc79621707f5518a3d07edecb47b45c276df6c3d2b57ce`):
  > | `v0.7.2`, notifications to OpenClaw and to a generic webhook (D211 to D214; PR 1, its decisions and plan; PR 2, a failed send and a block that never stop the monitoring; PR 3, OpenClaw in the library; PR 4, its settings in the interfaces; PR 5, the webhook with its settings): the approved decisions, the scope, what a failed send does, what OpenClaw accepts, its two modes, the webhook's request, the two settings files, the secrets, what counts as delivered, the interfaces, the transfer format's extension, the tests, the seven pull requests, the risks and the points to confirm; its evidence: records §IN to §IR | `v0.7.2-plan.md` |

- **The router's maintenance: the next labels; `../../README.md`, the router** (line 85; 463 bytes, SHA-256 `f1c9f8dcf47072b805bb8cfbdd367c0cf3a2298f72576342764990b73b094cdc`):
  > - New records take the next free label: decisions D215, technical debt TD-101, open questions #69, validation records §IS, §IT and so on (in `history/validation/in_v0.7.2.md`, started when `ih_v0.7.1.md` neared its size recommendation; each file is listed in `history/README.md` §Validation record index; a record is historical once written), engineering rules ER-58 (add its line to `CLAUDE.md` §Invariant index and to the routing table, `task-routing.md`).

### IT. PR #295's completion, and `v0.7.2`'s PR 7: the guides, the examples and the integration check for OpenClaw and the webhook (D211)

2027-01-02 UTC, by the branch `v0.7.2/guides` (PR #296), from `master` at `7dfe56cd15554030fffc9a5ceb34e8cd84372897`. It implements the plan's row PR 7 (`../../v0.7.2-plan.md` §The pull requests, in order), the last of `v0.7.2`'s seven.
Guides, examples, two screenshots, their tests and the records. No product, project, workflow, container, README or site file changed; no dependency; no new product decision.
[V] marks what was read or run; [I] an inference.

**The approval** [V]: the maintainer's "approved, yes add it" of 2027-01-02 UTC, in the working session, in answer to whether the preview should say where email and ntfy send too, and whether to merge pull request #295 and start PR 7, which writes the guides and examples for OpenClaw and the webhook. Not authorized: this pull request's merge before the maintainer's review, and each action `CLAUDE.md` §Approval boundaries names.

**A. PR #295's completion** [V] (owed by §IS; branch `v0.7.2/transfer`):
- Its head `0a0b1b3facfba20839f1915e20b5f0e815c87a1d` passed CI #682 (53298954065) at attempt 1, both jobs: 7,405 passed and 44 skipped of 7,449 unit, 1,005 of 1,005 GUI, 1,084 passed and 6 skipped of 1,090 web tests; in the Windows job 2,414 tests, none failed, the transfer's file-permission tests 6 of 6.
- **Its Release dry run #285 (53298954053; `pull_request`) failed at attempt 1:** 27 jobs a success, the two publication jobs skipped, and "Smoke test osx-arm64 (native)" (165066705214) cancelled after 15 minutes, 13:02:17 to 13:17:19 UTC, with no runner (`runner_id` 0) and no step: "The job was not acquired by Runner of type hosted even after multiple attempts".
  Asked whether to merge without it or to rerun that job first, the maintainer answered "absolutely not", then, asked about the rerun, "yes, rerun it until it passes, wait 5 minutes in between failures" (2027-01-02). One rerun of that job alone, at 13:23:07 UTC, was enough: attempt 2 had a runner at once and passed (165073885023, 13 steps), and with it the run, 28 jobs a success and the two publication jobs skipped.
- The dry run #284 of its first head `929f220` had passed that job at attempt 1.
- It merged on 2027-01-02 at 13:24:45 UTC as `7dfe56cd15554030fffc9a5ceb34e8cd84372897` (parents `09cb4d5` and `0a0b1b3`, tree `be774f2165fa0ad916dcb9e94618eecf18ee684e`, the tested head's).
- Post-merge CI #683 (53303510878, attempt 1) was a success, both jobs.
- The branch held no commit of its own and was deleted locally and remotely. Nothing more was said of PR #295's program, so no record says what the maintainer tried of it.

**B. The guides** [V] (checked against the code by `V072GuidesTests`):
- `docs/notifications.md`: OpenClaw (how its hooks are turned on, where the hook token comes from, Agent or Wake, what accepted means), the webhook (its address, its token, the JSON a receiver gets), both in the table of who sends, the time limits, the retries, a search file of either name, and what an older Campertron needs.
- `docs/transfer.md`: both files and their three secrets, format 3 with the version that reads it, the new owner-only files, and that the preview says where a provider then sends, email and ntfy too.
- `docs/troubleshooting.md`: the providers' own failure sentences, quoted, each with what to check; that an accepted notification can still reach nobody; `127.0.0.1` in a container; the limitations.
- The console's, the desktop app's, the web UI's, the container's, the first steps', the searches', the security and the platforms' guides name both where they list the settings files, the secrets or the providers.
- `examples/0.1/README.md` has every setting of both files. `examples/notifications/` has `openclaw` and `webhook`, and the Compose file their two secrets, commented out.
- **The hook token** is explained as the user's own choice in OpenClaw's configuration: the maintainer had asked where these tokens are (2027-01-02). OpenClaw's two pages were read again on that day and agree with the guide. The form's words are unchanged.

**C. What was not tested is said** [V]: no automated test used a real gateway or receiver (`docs/troubleshooting.md`, `docs/platforms.md`); both providers' own tests ran on Linux only, for the Windows job names none of them; accepted is not told. The maintainer's own tests are not itemized, so no document says that a real gateway was or wasn't used by a person.

**D. The README and the site wait for the publication** [V]: both describe the published `v0.7.1`, and a reader who downloads it has neither provider. The README's nine sentences are written and kept in the plan (§The README's and the site's texts for the publication); the site's follow with its own approval (D87). So a test fails when the README or the site names OpenClaw before that.

**E. The screenshots** [V] (`../../v0.4.0-documentation.md` §Screenshots): `ss21` (the web UI's Export and Import page) and `ss23` (the desktop app's `Pushover.yaml` form) showed the list of settings files without the two new ones. Both were captured again from programs built from `0a0b1b3f`, which is this branch's product code, with made-up settings:
- `ss21` contained, in headless Chrome: 1280 × 1535, 231,705 bytes, SHA-256 `e88a9e4c38529a5e2f01a034c428a05590c36761e15b6aec55937d63e6c89690`.
- `ss23` from a real window in a nested session without network, the home folder hidden: 1574 × 1424, 280,598 bytes, SHA-256 `90d3ab8c837ed38b09a4d51a3a6686e1082e75ee0bf7539ef9137d88900b7f64`.
- ImageMagick is no longer on this computer: `ffmpeg` took the window's picture and Pillow cut it, without resampling. Each file holds its picture only; an optical read found no name, address, code or version, and no path but the made-up user's.
- The site's copy of `ss21` stays the former file until the site's update; `WebsiteTests` names it as waiting. The other screenshots show no list of the settings files.

**F. The integration check** [V]:
- **This version, with the examples as they are documented** (a console built from `0a0b1b3f`, contained, both examples' files with only the two addresses and the token file's path changed to made-up ones on this computer): `--monitor` starts with "output OpenClaw and webhook" and, with no enabled search, ends with exit code 1 and says why; with the token file gone it refuses the start with exit code 1, names `tokenFile` and sends nothing.
  At a terminal, Notifications says that a start would accept each file. A test notification of each was sent to a stand-in: to `/hooks/agent` with the file's token as the bearer token and an `Idempotency-Key`, and to the webhook's address with the seven fields of a test that has no search and `campsites` empty. The screens never showed the token, nor the webhook's address.
- **The published `v0.7.1` in the same settings folder** (its linux-x64 console, its checksum checked, contained): with `OpenClaw.yaml` or `Webhook.yaml` there it stops with exit code 1, and its error names the file, for it takes each for a search file it can't read. Without the two it starts as before. So the guide's steps for an older Campertron say to move both.
- A package of format 3 was given to `v0.7.1`'s reader in §IS.

**The tests** [V]: 17 more cases: the new class `V072GuidesTests` with 11 tests (13 cases), two more examples in `DocumentedExamplesTests` and two more tests in `V072PlanTests` (the README's waiting texts, §IT).
  Changed for the guides' new text, the two examples or the recaptured screenshots: `V070GuidesTests`, `V071GuidesTests`, `V071ReadinessTests`, `V060ReadinessTests`, `DocumentedExamplesTests` (the Compose file's four commented secrets), `DocumentationTests` (OpenClaw's two addresses among the approved links), and `WebsiteTests` with the three classes that compare the site's `ss21` (it waits). `V072PlanTests` no longer says that the guides name neither provider; the README and the site still may not. The record classes follow the new labels. None was removed, ignored or made explicit.

**The negative controls** [V] (each a defect put into a copy, never committed, then the document classes run inside `.github/test-network/run-contained.sh`), all seen:

| Control | The defect | Seen |
|---|---|---|
| YV01 | the guide says that OpenClaw sends with Output Email | `TheProvidersTable_SaysWhoSends_AsTheCodeDecides` |
| YV02 | the hook token's variable is misspelled | `TheDocumentedEnvironmentVariables_AreTheOnesCampertronReads`, `TheTokensSources_AreInTheOrderTheCodeTakesThem` |
| YV03 | the webhook's JSON has another name for a field | `TheWebhooksSample_IsWhatTheProgramSends` |
| YV04 | the JSON sample's count of openings is wrong | `TheWebhooksSample_IsWhatTheProgramSends` |
| YV05 | the sample's campsite link is the campground's | `TheWebhooksSample_IsWhatTheProgramSends` |
| YV06 | the guide's Wake limit is another | `AgentAndWake_AreDescribedWithTheCodesLimits` |
| YV07 | the guide promises that the agent tells the user | `WhatWasNotTested_IsSaidToTheUser_AndNeverClaimed` |
| YV08 | the steps for an older version leave Webhook.yaml | `TheStepsForAnOlderCampertron_UndoEachNewSetting_AndDeleteNothing`, `TheCompatibilityAndSecurityGuides_StateTheLimits_AndClaimNoUniversalCompatibility` |
| YV09 | a hook token to copy in the guide | `TheUserDocumentsAndExamples_NameNoPersonsPathAddressOrSecret`, `NoUserDocument_HoldsATokenToCopy` and 1 more |
| YV10 | the settings reference lacks a setting | `TheReference_HasEverySettingOfTheTwoFiles_WithTheirLimits` |
| YV11 | the settings reference's time limit is another | `TheReference_HasEverySettingOfTheTwoFiles_WithTheirLimits` |
| YV12 | a quoted error is not the program's | `TheErrorsTheTroubleshootingPageQuotes_AreThePrograms` |
| YV13 | the transfer guide gives format 3 an older version | `TheTransferGuide_SaysTheFormatTheFilesAndTheWarnings_AsTheCodeHasThem` |
| YV14 | a token file's name after an import is wrong | `TheTransferGuide_SaysTheFormatTheFilesAndTheWarnings_AsTheCodeHasThem` |
| YV15 | the openclaw example is off | `EachExample_WithItsTopicChosen_ValidatesAsTheConsoleUsesIt` |
| YV16 | the webhook example's address is none | `EachExample_WithItsTopicChosen_ValidatesAsTheConsoleUsesIt` |
| YV17 | the Compose file mounts another name | `TheComposeExample_WithEveryProvidersLinesActive_MountsTheFilesTheExamplesName` |
| YV18 | a real gateway is claimed | `WhatWasNotTested_IsSaidToTheUser_AndNeverClaimed` |
| YV19 | the security guide shows a token | `TheTokensSources_AreInTheOrderTheCodeTakesThem` |
| YV20 | the README names OpenClaw before the release | `TheReadme_KeepsTheProviders_TheirSettings_TheInterfaces_AndTheContainer`, `TheReadme_NamesV071_OnlyAsThePublishedRelease_AndCallsNothingUnreleased` and 3 more |
| YV21 | the guide's ss23 is the former one | `TheScreenshotRecords_AreOfTheFilesAsTheyAre` |
| YV22 | the site's ss21 follows before the release | `TheThreeCopies_AreTheReadmesRecaptures_ByteForByte_AndTheirRowsMatch`, `TheLiveSite_ServedEachFileOfTheMergedSite_ByteForByte_ThreeTimes_AsTheRecordsTableHasThem` and 4 more |

**The validation** [V]:
- Clean Debug and Release builds of a copy: 0 errors and 43 warnings each, as before.
- The suites, each inside `.github/test-network/run-contained.sh`, no packet beyond loopback: 7,422 passed and 44 skipped of 7,466 unit, 1,005 of 1,005 GUI, 1,084 passed and 6 skipped of 1,090 web.
- The documentation policy's 118 tests and the release policy's 1,045 cases passed; the vulnerability scan found nothing in the seven projects.

**The size:** the always-loaded core went from 104,160 to 105,084 characters, 34,916 below its limit.

**What was not done and is owed** [V]: this pull request's checks and its merge, to the next record. Not run: a real gateway or receiver, two physical computers, a person's use of the guides, Windows or macOS with either provider. Before a candidate, each with its own approval: the Windows CI job's list, which names none of both providers' own classes, and the readiness documents.

**Regression checks for later changes:** after a change of either provider's settings, sentences, JSON or limits, run `V072GuidesTests` and `DocumentedExamplesTests`; after a change of a guide or an example, also YV01 to YV22's classes.

**The text moved out of the core** (10 blocks, each unchanged, its lines as they stood at `7dfe56cd`; the SHA-256 is of the text with its last line break):
- **The top: Last verified; `../../current-state.md`** (line 5; 236 bytes, SHA-256 `ec5ab29645e8867b08055245a9d2b56c88021422188a4241da6e7c00e5a2ba70`):
  > Last verified: 2027-01-02 UTC (after `v0.7.2`'s PR 6, both providers' settings in Export, Import and Beam, §IS; earlier ones: §IR back to §DE; former text: §IS). Update this file in the same pull request as any change it describes.

- **Repository: `master`; `../../current-state.md`** (line 9; 566 bytes, SHA-256 `c21033848a4681990769908e90640c0897f655e3fb0af0147438c6c8ade73bb8`):
  > - `master` is `v0.7.1`'s source commit `5594ee5` (tree `4edda0e8…`; PR #285's merge) plus its publication's records (§IJ), the README's publication-time edits (§IK), the site's update (§IL), its deployment's record with `v0.7.1`'s closeout (§IM), `v0.7.2`'s decisions and plan (§IN), its first product change, a failed send and a block that never stop the monitoring (§IO), OpenClaw in the library (§IP) and its settings in the interfaces (§IQ), the generic webhook (§IR) and both providers' settings in Export, Import and Beam (§IS). Former text: §IS.

- **Repository: the validation baseline; `../../current-state.md`** (line 12; 386 bytes, SHA-256 `364eeaa60ea8283b38f5e02324930c8e9ecbf86658472b92badcc05c86f4dc6c`):
  > - The .NET validation baseline since §IS: 9,544 tests (7,449 unit, 1,005 GUI, 1,090 web; inside `.github/test-network/run-contained.sh` 50 skipped: 30 Windows-only, twenty that run only in an isolated network namespace), 0 errors and 43 warnings at 43 sites (32 identities), 1,045 release-policy cases and 118 documentation-policy tests (in CI 117 and one skipped). Former text: §IS.

- **§Changes on `master` since `v0.7.1`: the merges; `../../current-state.md`** (line 39; 283 bytes, SHA-256 `caace6bbc5654b49cc4630b2e219bb2e98d2ae8bd3d156b4f0f1fc3ca244cf19`):
  > PR #294's merge is recorded in §IS, with its post-merge CI #680, which failed in one desktop GUI test by a race in that test's helper (TD-101, corrected by PR #295; not rerun). PR #295's merge, which changes no site file, is owed to the next record. The earlier ones: §GF to §IR.

- **§Changes on `master` since `v0.7.1`: README and site; `../../current-state.md`** (line 40; 713 bytes, SHA-256 `0f03f64d35ac7f132bc312145a2a23e23314f7a5ada6d152ff8d9269a114048a`):
  > README and site (D87): the README names the published `v0.7.1` (§IK), and since §IL `site/` does too, in its four places, with email, ntfy and Pushover in its notifications and its copy of the web UI's recaptured `ss21`; deployed and matched live, file by file (§IM). The guides in `docs/` and the examples page name no version but a published one as an example (PS-17, §GD), still `0.6.1`, but for the first version that reads the new notification settings, 0.7.1 (D206). Since §IO `docs/` describes the unreleased rule of a failed send and a block; the README says nothing of either, and the site's update is scheduled for after `v0.7.2`'s publication, with its own approval. Former text: §IM, then §IO.

- **Roadmap position: `v0.7.2`, authorized now, not authorized and what is next; `../../current-state.md`** (lines 83 to 86; 2,220 bytes, SHA-256 `0de78a35bd0d8fa947e715538d2204cd9f5ca9f89a58e868ce8c3237c26d8767`):
  >   PR 3 (PR #292, §IP) is OpenClaw in the library and the unattended monitoring. PR 4 (PR #293, §IQ) is its settings and its test in the three interfaces, before the webhook (D213); both are merged. PR 5 (PR #294, §IR) is the generic webhook with its settings and its test in the three interfaces (D214), merged. PR 6 (PR #295, §IS) is format 3 of the settings package, by which Export, Import and Beam carry both providers' settings. Former text: §IS.
  > - Authorized now (the maintainer's "approved, yes add it" of 2027-01-02 UTC): the same preview sentences for email's and ntfy's servers, in `v0.7.2`'s PR 6 (§IS); PR #295's merge once its checks pass; then PR 7, the guides, the examples and the integration check, and its pull request; then stop for the maintainer's review, before its merge.
  >   Not authorized and not begun: PR 7's merge before its review, every later step of `v0.7.2`, a site change, another deployment or a deployment's recovery, a change of the documentation policy's checks, a rerun, another dispatch, publication recovery, a replaced asset, a moved or recreated tag, a change of published notes, of the published release or of its images, another candidate or version, any dependency change, any product code beyond PR 6's, any workflow or release-policy change, a manual Pages run, a DNS, Cloudflare or Pages setting, a change of the container, of `campertron-unraid`, its template or the listing, a resubmission, contact with Community Applications, a forum post, a hosted setting or ruleset, installer work, any later version's work and an announcement. Former lines: §IN to §IS.
  > - Next: PR #295's checks and its merge, owed to the next record, then PR 7 and the maintainer's review of it. `v0.7.1`'s ten gates are done and recorded (§IM). The maintainer's tests of #274 are not itemized, so no record says that a real Pushover account, the forms on Windows or two physical computers were used (§Open risks); the published notes say only what the automated tests did of them, and the maintainer's testing in the report's words (D210), and since §IK the README's limitation and since §IL the site's say it in the notes' words. macOS only by the release's own starts, no Mac needed.

- **§Open risks: the hosted macOS runners; `../../current-state.md`** (line 150; 387 bytes, SHA-256 `ff04fa6a73325ae2cd63676e8a1e71b07a55c855a8b66862cceb665ccab7c247`):
  >   Release dry run #275 had one after about 10 minutes; the tag's run #276 had none at its attempts 1 to 5 (2026-12-22, queued from 15:16 to 17:41 UTC; one approved rerun, then repeated ones the maintainer approved for this cause alone) and one at its attempt 6, at 18:03 UTC (§IJ). A tag run's artifacts last 7 days. The full text: §HK; former text: §HQ, §IE, §IG, §IH, then §IJ.

- **Roadmap boundaries: `v0.7.2`; `../../current-state.md`** (line 165; 415 bytes, SHA-256 `fc97dfe6f99e43dbb4b957c538576fd39e89d4f3f6d5099fc5e978649a86fe7e`):
  >   `v0.7.2` Notifications to OpenClaw and to a generic webhook (D211 to D214, 2027-01-01, §IN; `v0.7.2-plan.md`), and a monitoring no failed send stops: its scope locked by its plan. PR 1 (§IN), PR 2, the change for every provider (§IO), PR 3, OpenClaw in the library (§IP), PR 4, its settings in the interfaces (§IQ), PR 5, the webhook (§IR), and PR 6, both in Export, Import and Beam (§IS), alone are made.

- **The router: `v0.7.2`'s row; `../../README.md`, the router** (line 44; 680 bytes, SHA-256 `9856f9496ac8f70cac386a83150424c15fab1cbf1296354a6c617e94101bc298`):
  > | `v0.7.2`, notifications to OpenClaw and to a generic webhook (D211 to D214; PR 1, its decisions and plan; PR 2, a failed send and a block that never stop the monitoring; PR 3, OpenClaw in the library; PR 4, its settings in the interfaces; PR 5, the webhook with its settings; PR 6, both in Export, Import and Beam): the approved decisions, the scope, what a failed send does, what OpenClaw accepts, its two modes, the webhook's request, the two settings files, the secrets, what counts as delivered, the interfaces, the transfer format's extension, the tests, the seven pull requests, the risks and the points to confirm; its evidence: records §IN to §IS | `v0.7.2-plan.md` |

- **The router's maintenance: the next labels; `../../README.md`, the router** (line 85; 463 bytes, SHA-256 `054bc86264cab876486eaea330ce3c3e376221d4d949510591f32bd64dfdef55`):
  > - New records take the next free label: decisions D215, technical debt TD-102, open questions #69, validation records §IT, §IU and so on (in `history/validation/in_v0.7.2.md`, started when `ih_v0.7.1.md` neared its size recommendation; each file is listed in `history/README.md` §Validation record index; a record is historical once written), engineering rules ER-58 (add its line to `CLAUDE.md` §Invariant index and to the routing table, `task-routing.md`).

### IU. PR #296's completion, and `v0.7.2`'s readiness: the review, its corrections, the release's own texts and the readiness documents (D211, D212)

2027-01-02 UTC, by the branch `v0.7.2/readiness` (PR #297), from `master` at `f6b7db17b104303ba6ab6b0cc1b9b0c5a5fceac9`. It is gate G1 of `../../v0.7.2-candidate-testing.md`.
[V] marks what was read or run; [I] an inference.

**The approval** [V]: the maintainer's "approved, merge it once the checks pass" (PR #296) and "start the release steps once #296 is merged", both of 2027-01-02 UTC, in the working session. What the second covers was told to them: the review with corrections inside the scope, the readiness documents, and the Windows CI job's list, a workflow change they see before it is merged. Not authorized: this pull request's merge before the maintainer's review, and each action `CLAUDE.md` §Approval boundaries names, a candidate's dispatch among them.

**A. PR #296's completion** [V] (owed by §IT; branch `v0.7.2/guides`):
- Its head `22117cecb0244dc7b10553e88abc61a7332cbd56` passed CI #684 (53305129800) at attempt 1, both jobs: 7,422 passed and 44 skipped of 7,466 unit, 1,005 of 1,005 GUI, 1,084 passed and 6 skipped of 1,090 web tests; in the Windows job 2,414 tests, none failed, the transfer's file-permission tests 6 of 6. It changed no program code, so no Release dry run was started.
- It merged on 2027-01-02 at 13:55:12 UTC as `f6b7db17b104303ba6ab6b0cc1b9b0c5a5fceac9` (parents `7dfe56cd` and `22117cec`, tree `d40ad6f4f27ca69d12a12549cd7a311566ac5909`).
- Post-merge CI #685 (53306830861, attempt 1) was a success, both jobs. The branch held no commit of its own and was deleted locally and remotely.

**B. The review** [V]: everything since `v0.7.1`, read by two independent read-only reviewers (one the monitoring and the providers, one Export, Import and Beam), who ran throwaway tests in contained copies. Each finding was then checked in the code before anything was changed. They found no blocker and no secret in a log, a message or an error. The fifteen findings with their classes: `../../v0.7.2-readiness.md` §The review.
Not examined by them: the web UI's and the desktop app's suites, Windows and macOS, a real service, two computers. That a real gateway's answer to a wake event has the `eventOutcome` Campertron asks for rests on OpenClaw's documentation (§IP).

**C. The corrections of the program** [V]:
- **An email's recipients are its addresses** (`Notifications.Recipients`). One entry of `sendToAddressList` can hold several, separated by commas, which the settings' check accepts. With one of them refused, the email counted as not sent and the others got it again at each try, every 15 minutes in the end. `v0.7.1` stopped at the first failure, so this was new. The test email's count of recipients follows.
- **A retry with other openings is another delivery** (`NotificationDelivery.DeliveryIdOf`). The `id` and the `Idempotency-Key` were kept for a search while anything of it was undelivered. A receiver that had processed the first message but answered too late would then have dropped another opening as a repeat, and Campertron would have recorded it as notified.
- **A link-local address is refused before anything is sent** (`NotificationHttp.RefuseLinkLocal`). With https through a proxy the connection's own check saw the tunnel, not the address.
- **A block's end is said only after an answer.** A check whose every month failed, without a network, said "recreation.gov answers again".
- **An import's preview** (`TransferImport`, business-rules-settings §59) names a changed server for a provider that is off too, because its test notification goes there; names the variables of OpenClaw and the webhook for where they are set, as it did ntfy's and email's; says when only the webhook's address on one server changes; and says a server's name that is none instead of failing. No format changed.
- **An export refuses a settings file in which a secret is commented out with its value**, for all five files that have one. A token that had moved to its file could leave the computer in an unencrypted package.
- No setting, default, file or format changed; the sentences that are new are quoted in §59.

**D. The release's own texts** [V]: the generated release notes (`release-policy.sh`) and the image's description (`CampertronConsole/Dockerfile`) named email, ntfy and Pushover only; both name OpenClaw and a webhook now, with four release-policy cases more (1,049).

**E. The Windows job's list** [V] (`.github/workflows/ci.yml`, `windows-test-summary.py`): 12 classes more, 49 by name: the two providers' publishing, settings, forms, console menus and monitoring, `NotificationRetryTests` and `MonitoringBlockTests`. The job then selects 92 classes; here the same filter ran 2,713 tests, none failed. They need no window, browser or Linux terminal, and their Unix-only parts are guarded.
No step, permission, action or trigger changed.
**Their first run on Windows failed** [V]: this pull request's first head `44a60c14`, CI #686 (53310130947, attempt 1), not rerun; its required job passed, and so did Release dry run #286 (53310130936, 28 jobs, the two publication jobs skipped). Two causes, neither in the program:
- Two tests, `WebhookSettingsTests.ATest_RefusesWhatTheStartWould_AndSaysAReceiversFailure` and `WebhookMonitoringTests.AStartThatCantUseIt_IsRefused_BeforeAnySearch`, named a token file by a path that is absolute on Linux only. Campertron refused it there with the sentence for a path that is not absolute, as it should; the tests now name one that is absolute on both.
- The job's last step found `CampertronConfig` and `CampertronCache` in the runner's own data folder. A thirteenth class, `NotificationDeliveryTests`, reads the installed settings, which the suite isolates on Linux only. `../../test-coverage.md` had left it out since §IE, and naming it was this pull request's mistake; it is off the list, and `V072ReadinessTests` refuses a class of the list's new ones that reads them.
The corrected list's run on Windows is owed to the next record; `docs/platforms.md` describes the version as it will be released, with that run.

**F. The documents** [V]: `v0.7.2-readiness.md` (the findings, the checklist, the notes' claims), `v0.7.2-candidate-testing.md` (the gates G1 to G10, a plan) and `v0.7.2-release-notes-draft.md` (a draft; the release policy's own functions accept its fragment and the whole body composed for `0.7.2`). They begin with the changed behavior of a failed send. `v0.7.2`'s fragment is not written: it follows the candidate's acceptance (ER-25).

**What stays open** [V]: TD-102, five minor findings, two of them older than this version; none loses an opening or shows a secret.

**The tests** [V]: The unit tests rose by 27 cases and 17 tests: 20 cases for the corrections, in `NotificationRetryTests`, `OpenClawPublishTests`, `WebhookPublishTests`, `WebhookMonitoringTests`, `MonitoringBlockTests`, `TransferExportTests` and `TransferSecretImportTests`, and the new class `V072ReadinessTests` (6), with one of `V072PlanTests` for this record. Changed for the corrections' sentences: two tests of `TransferSecretImportTests`; for Windows' paths: one test each of `WebhookSettingsTests` and `WebhookMonitoringTests`; for the release's texts and the Windows job's list: `ReadinessTests`, `V071ReadinessTests`, `V071WindowsSelectionTests`, `V072GuidesTests`; for the records: `V072PlanTests`, `PublicationTests` and the label pins. The GUI and web tests are unchanged.

**The negative controls** [V]: the new and changed cases of section C ran against the former program code in a copy: 16 of 21 failed, at least one for each correction, and the five others check what was right before. For the documents, each a defect put into a copy, all seen:

| Control | The defect | Seen |
|---|---|---|
| ZN01 | the notes' draft names another wait after a failed send | `TheDraft_SaysTheProgramsOwnNumbersAndNames` |
| ZN02 | the notes' draft says a real gateway was used | `TheDraft_ClaimsNoPersonsTest_NoRealService_AndNamesNothingInternal` |
| ZN03 | a finding that had to be corrected is marked open | `EveryFinding_HasItsClass_AndOnlyMinorOnesAreOpen` |
| ZN04 | the candidate plan says that the candidate is done | `TheAssessment_AndThePlan_AuthorizeNothing` |
| ZN05 | the Windows job's list loses one of its new classes | `TheClassOutsideTheSelection_IsSelectedByNoEntry_InAnyCase_AndTheSummaryNamesIt`, `TheReleasesOwnTexts_AndTheWindowsJob_NameBothProviders`, `TheWindowsJob_NamesTheThirteenClasses_AndTheSummaryIntendsEachOfThem` |
| ZN06 | the current state authorizes the merge without the maintainer's review | `TheCurrentState_AuthorizesTheReadinessAlone_AndNoMergeBeforeTheReview`, `TheLabelsAndTheCore_NameTheRecords_AndTheMovedBlocksAreVerified`, `TheSite_NamesV071_AndItsEarlierUpdatesAreDeployed_WithOnlyTheUnraidMilestonesRecordsAuthorized`; `check-docs.sh` (`state.marker`) |
| ZN07 | one character of a block moved into §IU changed | `TheLabelsAndTheCore_NameTheRecords_AndTheMovedBlocksAreVerified` |
| ZN08 | TD-102's record is missing | `EveryFinding_HasItsClass_AndOnlyMinorOnesAreOpen`; `check-docs.sh` (`id.index`, `link.anchor`) |

**The validation** [V]:
- Clean Debug and Release builds of a copy: 0 errors and 43 warnings each, as before.
- Every suite contained, in disjoint parallel parts: 7,493 unit tests (7,449 passed, 44 skipped), 1,005 GUI tests, all passed, and 1,090 web tests (1,084 passed, 6 skipped). In the whole run one of the 7,493 failed, this record's own check, because this paragraph was not written yet; with it the record tests ran again and passed.
- The release policy's 1,049 cases and the documentation policy's 118 tests passed; `check-docs.sh` reports no error; the vulnerability scan found nothing in the seven projects.
- The Windows job's filter, run on Linux on the corrected list: 2,713 tests, 2,674 passed, 39 skipped (Windows-only or needing an isolated namespace), none failed, and the run's empty data folder stayed empty. `NotificationDeliveryTests` alone, run the same way, left there the two folders CI #686 reported.
- The notes' draft: its fragment (7,725 bytes) and the whole body composed for `0.7.2` (13,662 bytes) were accepted by the release policy's own functions.
- The whole run was made before CI #686; after its two corrections, which change no program code, the corrected list (2,713), the record tests and the release policy's 1,049 cases ran again and passed.

**The size:** the always-loaded core went from 105,084 to 105,943 characters, 34,057 below its limit.

**What was not done and is owed** [V]: the corrected head's checks, with the 12 classes' run on Windows, and the merge, to the next record. Not run: a real gateway or receiver, a real proxy, two physical computers, a person's use of the corrected preview.

**Regression checks for later changes:** after a change of a delivery's ID, its recipients or a block's end run `NotificationRetryTests`, `WebhookMonitoringTests`, `OpenClawMonitoringTests` and `MonitoringBlockTests`; after a change of the import's preview or an export's checks `TransferSecretImportTests` and `TransferExportTests`; after a change of the readiness documents `V072ReadinessTests`.

**The text moved out of the core** (9 blocks, each unchanged, its lines as they stood at `f6b7db17`; the SHA-256 is of the text with its last line break):
- **The top: Last verified; `../../current-state.md`** (line 5; 227 bytes, SHA-256 `ecb0d8685d42ad6ef60ecdb53ff08ff0dd86d449898d02701993f5e0ed3037e6`):
  > Last verified: 2027-01-02 UTC (after `v0.7.2`'s PR 7, the guides and examples for both providers, §IT; earlier ones: §IS back to §DE; former text: §IT). Update this file in the same pull request as any change it describes.

- **Repository: `master`; `../../current-state.md`** (line 9; 600 bytes, SHA-256 `f0e136e541f4dd95db3425bae94ad499f97eaf92ee0a93072bd194b9ab8979fb`):
  > - `master` is `v0.7.1`'s source commit `5594ee5` (tree `4edda0e8…`; PR #285's merge) plus its publication's records (§IJ), the README's publication-time edits (§IK), the site's update (§IL), its deployment's record with `v0.7.1`'s closeout (§IM), `v0.7.2`'s decisions and plan (§IN), its first product change, a failed send and a block that never stop the monitoring (§IO), OpenClaw in the library (§IP) and its settings in the interfaces (§IQ), the generic webhook (§IR), both providers' settings in Export, Import and Beam (§IS) and their guides and examples (§IT). Former text: §IT.

- **Repository: the validation baseline; `../../current-state.md`** (line 12; 386 bytes, SHA-256 `8a4e192f552656c53da5a405c673d9a87c4e9face0eba1ca1fbe9b9221521c93`):
  > - The .NET validation baseline since §IT: 9,561 tests (7,466 unit, 1,005 GUI, 1,090 web; inside `.github/test-network/run-contained.sh` 50 skipped: 30 Windows-only, twenty that run only in an isolated network namespace), 0 errors and 43 warnings at 43 sites (32 identities), 1,045 release-policy cases and 118 documentation-policy tests (in CI 117 and one skipped). Former text: §IT.

- **§Changes on `master` since `v0.7.1`: the merges; `../../current-state.md`** (line 40; 182 bytes, SHA-256 `48f0d4590a693a6d1bd788719ce5d942427c73d45f5fc9ee60f9d9d13a78bc90`):
  > PR #295's merge is recorded in §IT, with its post-merge CI #683, a success. PR #296's merge, which changes no site file, is owed to the next record. The earlier ones: §GF to §IS.

- **Roadmap position: `v0.7.2`, authorized now, not authorized and what is next; `../../current-state.md`** (lines 85 to 88; 2,536 bytes, SHA-256 `880e1685fc80143feb069aa3090d9f921b4b298b80fe88f12005059a826ec97a`):
  >   PR 3 (PR #292, §IP) is OpenClaw in the library and the unattended monitoring. PR 4 (PR #293, §IQ) is its settings and its test in the three interfaces, before the webhook (D213); both are merged. PR 5 (PR #294, §IR) is the generic webhook with its settings and its test in the three interfaces (D214), merged. PR 6 (PR #295, §IS) is format 3 of the settings package, by which Export, Import and Beam carry both providers' settings, merged. PR 7 (PR #296, §IT) is the guides, the examples and the integration check, the last of the seven. Former text: §IT.
  > - Authorized now (the maintainer's "approved, yes add it" of 2027-01-02 UTC): PR #295's merge, done, and `v0.7.2`'s PR 7, its guides, its examples, its integration check and its records (§IT), and its pull request; then stop for the maintainer's review, before its merge.
  >   Not authorized and not begun: that merge before the review, every later step of `v0.7.2`, a site change, another deployment or a deployment's recovery, a change of the documentation policy's checks, a rerun, another dispatch, publication recovery, a replaced asset, a moved or recreated tag, a change of published notes, of the published release or of its images, another candidate or version, any dependency change, any product code, any workflow or release-policy change, a manual Pages run, a DNS, Cloudflare or Pages setting, a change of the container, of `campertron-unraid`, its template or the listing, a resubmission, contact with Community Applications, a forum post, a hosted setting or ruleset, installer work, any later version's work and an announcement. Former lines: §IN to §IT.
  > - Next: the maintainer's review of PR #296, the guides and examples; its merge is owed to the next record. After it, each with its own approval, as for `v0.7.1`: a readiness review and its documents, the Windows CI job's list, which names none of both providers' own classes, a candidate and the maintainer's test of it, the curated notes, the tag, the publication, then the README's and the site's texts. `v0.7.1`'s ten gates are done and recorded (§IM). The maintainer's tests of #274 are not itemized, so no record says that a real Pushover account, the forms on Windows or two physical computers were used (§Open risks); the published notes say only what the automated tests did of them, and the maintainer's testing in the report's words (D210), and since §IK the README's limitation and since §IL the site's say it in the notes' words. macOS only by the release's own starts, no Mac needed.

- **§Open risks: OpenClaw and the webhook; `../../current-state.md`** (lines 140 to 141; 1,018 bytes, SHA-256 `b05780971c554df7494b3f8fe3ca27c12f537860a2409362f17b7b71834afd78`):
  > - **OpenClaw and the webhook met only stand-ins in the tests (§IP to §IS):** no test sent a request to a real gateway or receiver, and their forms met headless windows, scripted terminals and pages read as text only. The maintainer's tests of PR #292 and PR #293 passed, as they reported it, not itemized: no record says that a real gateway was used. Accepted says neither that its agent finished nor that it told anybody, and its hooks are another project's interface, read on two days.
  >   A webhook's 2xx proves less, and its address often holds a key, which `Webhook.yaml` keeps in plain text. Its hook token can start agent runs, so whoever reads it can use the agent's tools; `OpenClaw.yaml` can keep it in plain text. Linux x64 only: their classes are not in the Windows job's list yet, which is a workflow change. A settings package with them (format 3) met no second computer and no published program. An import's preview shows the host they send to, also when a service keeps a key in it. Former text: §IS.

- **Roadmap boundaries: `v0.7.2`; `../../current-state.md`** (line 167; 490 bytes, SHA-256 `1702d54b44960fdb2ae0d8c10d4cdb914155a5bcaab269441528c54b7b8ed2fd`):
  >   `v0.7.2` Notifications to OpenClaw and to a generic webhook (D211 to D214, 2027-01-01, §IN; `v0.7.2-plan.md`), and a monitoring no failed send stops: its scope locked by its plan. PR 1 (§IN), PR 2, the change for every provider (§IO), PR 3, OpenClaw in the library (§IP), PR 4, its settings in the interfaces (§IQ), PR 5, the webhook (§IR), PR 6, both in Export, Import and Beam (§IS), and PR 7, the guides and examples (§IT), are made: its seven pull requests; no candidate yet.

- **The router: `v0.7.2`'s row; `../../README.md`, the router** (line 44; 766 bytes, SHA-256 `4f8d6628d363468f488170512de89e1e06c84d167d6583ea2ce4c8c1b5e4c983`):
  > | `v0.7.2`, notifications to OpenClaw and to a generic webhook (D211 to D214; PR 1, its decisions and plan; PR 2, a failed send and a block that never stop the monitoring; PR 3, OpenClaw in the library; PR 4, its settings in the interfaces; PR 5, the webhook with its settings; PR 6, both in Export, Import and Beam; PR 7, the guides and examples): the approved decisions, the scope, what a failed send does, what OpenClaw accepts, its two modes, the webhook's request, the two settings files, the secrets, what counts as delivered, the interfaces, the transfer format's extension, the tests, the seven pull requests, the risks, the points to confirm and the README's and the site's texts for the publication; its evidence: records §IN to §IT | `v0.7.2-plan.md` |

- **The router's maintenance: the next labels; `../../README.md`, the router** (line 85; 463 bytes, SHA-256 `870ce7b6687e36754c2bea1e5d2fcc0972cbf6c5c0c4dfa24abe2e0b96c3378f`):
  > - New records take the next free label: decisions D215, technical debt TD-102, open questions #69, validation records §IU, §IV and so on (in `history/validation/in_v0.7.2.md`, started when `ih_v0.7.1.md` neared its size recommendation; each file is listed in `history/README.md` §Validation record index; a record is historical once written), engineering rules ER-58 (add its line to `CLAUDE.md` §Invariant index and to the routing table, `task-routing.md`).

### IV. PR #297's completion, candidate #288 with its acceptance (G5, D215), and `v0.7.2`'s curated notes (G6, D216)

2027-01-02 UTC, by the branch `v0.7.2/acceptance-and-notes` (PR #298), from `master` at `692da0c7da07d3070ac885c1855508dfa839e412`. It closes the gates G1 to G5 of `../../v0.7.2-candidate-testing.md` and writes G6's fragment. No product, test host, project, workflow, release-policy, Dockerfile, template, README, guide, example or site file changed.
[V] marks what was read or run; [I] an inference.

**The approvals** [V], each of 2027-01-02 UTC, in the working session:
- "yes keep it moving", to the question whether to merge PR #297, its workflow change included;
- "yes move it along", to the question whether to start the release candidate's build from `master` and to repeat the Mac test if it failed only because GitHub had no machine free; the repetition was not needed, and its approval ended with that run;
- "looks good approved", to the message that named the candidate's builds and their folders, listed the steps left (their test, the final notes for their approval, the pre-tag dry run, the tag, the README and the website), said that each later one is asked about, and asked how the candidate did in their testing.
Not authorized: this pull request's merge before the maintainer's review, and each action `CLAUDE.md` §Approval boundaries names, the pre-tag dry run and the tag among them.

**A. PR #297's completion** [V] (owed by §IU; branch `v0.7.2/readiness`):
- Its first head `44a60c14` failed CI #686 (§IU). Its corrected head `f4c735e4e36808890091516f5a73f6fdffa88b23` passed CI #687 (53314420640) at attempt 1, both jobs: 7,449 passed and 44 skipped of 7,493 unit, 1,005 of 1,005 GUI, 1,084 passed and 6 skipped of 1,090 web tests.
- In its Windows job 2,692 tests: 2,645 passed, 47 skipped, none failed. All 49 classes the job names ran, the 12 of both providers among them: their first native Windows run that passed. 92 classes had results, the transfer's file-permission tests passed 6 of 6, and the runner's own data folders were never created.
- Release dry run #287 (53314420663) was a success at attempt 1: 28 jobs, the two publication jobs skipped.
- It merged on 2027-01-02 at 15:27:05 UTC as `692da0c7da07d3070ac885c1855508dfa839e412` (parents `f6b7db17` and `f4c735e4`, tree `c6c3f5353442be669e98643e70a501a2652b3e31`, the tested head's). Post-merge CI #688 (53317454691, attempt 1) was a success, both jobs. The branch held no commit of its own and was deleted locally and remotely. No Pages run started.

**B. Candidate #288** [V]: Release run #288 (53322484224), one manual dispatch on `master` at `692da0c7`, started at 16:09:49 UTC and finished at 16:28:12 UTC: a success at attempt 1, 28 jobs, the two publication jobs skipped, nothing rerun. Its version is `0.0.0-dryrun.288+692da0c7da07d3070ac885c1855508dfa839e412`.

| # | What was seen | Result |
|---|---|---|
| ZW01 | The candidate's commit is `master`'s; its tree is the one CI #687 and CI #688 ran on | passed |
| ZW02 | CI #687 and CI #688: both jobs green, every class the Windows job intends ran | passed |
| ZW03 | 28 jobs a success at attempt 1, the two publication jobs skipped | passed |
| ZW04 | The 18 downloaded artifacts have GitHub's digests, and all 16 archives match `SHA256SUMS.txt` (SHA-256 `cd571600af3d6a61662646f4dbd9beacb9fea45bcadc439bc2da2f5009bd596e`), checked before one was opened | passed |
| ZW05 | The GUI smoke test on its seven targets (six native, win-x86 by compatibility), 33 lines each: the OpenClaw and webhook editors ready, the hosted web UI answering and released, no secret shown, a clean end | passed |
| ZW06 | Web mode's smoke test; the transfer self-test (11 checks) and Beam's (25) on the eight targets, linux-arm only emulated, and in both images; the container's Beam receive in both | passed |
| ZW07 | The image (archive SHA-256 `c0c173249cd18e24f851503ab6e5479da3d21e2288672da23e7eba0eea3d366c`, index `sha256:aba216f1a2935cf794f2a64b72365df5dea984fecfd469a89e800ffd76369f52`): amd64 and arm64, user `app`, ports 8790 and 8791 only, its description naming OpenClaw and a webhook | passed |
| ZW08 | Each of the 16 archives holds its one folder, its architecture, the candidate's version and commit, and .NET 11.0.1; no link, no unsafe path | passed |
| ZW09 | `RELEASE_NOTES.md` (6,290 bytes, SHA-256 `07b1b67dde413bbbd0ba52e0b857970d44e489786b5d10df727a6cbaab886753`) is the release policy's own rendering and names both providers | passed |
| ZW10 | Tags, releases, GHCR's tags with their digests, the Pages run and `campertron-unraid`, read before and after: the same | passed |
| ZW11 | The prepared builds are the run's own, file by file; both Linux programs, run contained, say the candidate's version and wrote nothing | passed |

The Windows x64 and Linux x64 programs of both applications were prepared for the maintainer as `../../v0.7.2-candidate-testing.md` §The maintainer's builds says. The container image was offered and not asked for.

**C. The maintainer's test and the acceptance** (G4, G5, D215) [V]: their report is "looks good approved", on the builds of candidate #288. It is recorded as given. It is not itemized: no record says that a real OpenClaw gateway, a real webhook receiver, a computer with Windows, a container or a second computer was used. No defect was reported. The candidate is accepted; its source is `692da0c7`.

**D. The curated notes** (G6, D216) [V]: `.github/release-notes/v0.7.2.md`, 7,874 bytes, SHA-256 `0f73357e5023eedcbda83fb2ab0c2d9ea1c8b6f99f8ecc1e6e7e0b487e6e171b`. It is the draft's text (7,725 bytes, SHA-256 `c319b80d477e6ffb2e3f6b03e7d8ac46ebe387e4c054d4d31bbd58bfbb1c4856`) with one point added, the first under "How this version was checked":
  > - The release candidate passed its automated checks, and the project maintainer reported that it looks good after their own testing and approved it.

Every other byte is the draft's. Its sentence on the Windows tests, true only with a passed run, rests on CI #687. Its known limitation that the automated tests used no real OpenClaw gateway and no real webhook receiver stays.
The release policy's own functions accept the fragment and the whole folder (14 fragments), and compose the body for `0.7.2`: 13,811 bytes, SHA-256 `4da73b573a1f70ba52246e1a6b43aecc9e06dc04a0061737126a68909e9999f6`. Its generated sections are candidate #288's but for the version. This is a local composition; the tag's run makes its own.
The fragment comes with these records instead of in a pull request of its own: ER-25's seventh recorded exception. The merge approves its bytes; the tag's push stays the separate approval to publish.

**The tests** [V]: The unit tests rose by 7 cases, the new class `V072CandidateTests`. Changed for the fragment, the two decisions and the gates: `V072ReadinessTests`, `V072PlanTests`, `PublicationTests`, `DocumentedExamplesTests` (`v0.7.2`'s notes name OpenClaw's variable), `V070CuratedNotesTests`, `V071CuratedNotesTests`, `V061CandidateAcceptanceTests`, `V070Candidate253Tests`, `V071Candidate272Tests`, `V071Candidate274Tests`, and the label pins of the other record classes. The GUI and web tests are unchanged.

**The negative controls** [V], each a defect put into a copy, all seen:

| Control | The defect | Seen |
|---|---|---|
| ZR01 | the fragment names another wait after a failed send | `TheFragment_IsTheDraftsText_WithTheMaintainersReportAlone`, `TheFragmentsBytes_AreTheOnesTheRecordsName` |
| ZR02 | the fragment says the maintainer used a real gateway | `TheFragment_IsTheDraftsText_WithTheMaintainersReportAlone`, `TheFragmentsBytes_AreTheOnesTheRecordsName` |
| ZR03 | the record itemizes the maintainer's report | `TheMaintainersReport_StandsAsTheyGaveIt_NotItemized` |
| ZR04 | the candidate plan says that the pre-tag dry run is done | `TheAssessment_AndThePlan_AuthorizeNothing_AndTheLaterGatesAreOwed` |
| ZR05 | the current state authorizes the merge and the tag | `NothingCalls240AReceiveFailure_PT02APass_OrItReleaseReady`, `TheCurrentStateUntilGY_SaidCandidate245_NoBlockerOpen_AndAuthorizedNoLaterGate` and 30 more; `check-docs.sh` (`state.marker`) |
| ZR06 | one character of a block moved into §IV changed | `TheLabelsAndTheCore_NameTheRecords_AndTheMovedBlocksAreVerified` |
| ZR07 | D216's complete record is missing | `D201_IsIndexedAndRecorded_AndAuthorizesNoLaterGate`, `D207AndD208_AreIndexedAndRecorded_AndD208SupersedesTheCandidate` and 5 more; `check-docs.sh` (`id.index`, `link.anchor`) |
| ZR08 | a check of the candidate that failed | `Candidate288_ItsRunAndChecks_AreRecorded` |

**The validation** [V]:
- Every suite contained, in disjoint parallel parts: 7,500 unit tests (7,456 passed, 44 skipped), 1,005 GUI tests, all passed, and 1,090 web tests (1,084 passed, 6 skipped); none failed.
- A clean Debug build of a copy: 0 errors and 43 warnings, as before.
- The release policy's 1,049 cases and the documentation policy's 118 tests passed; `check-docs.sh` reports no error; the vulnerability scan found nothing in the seven projects.
- After this paragraph and the controls' table were filled, the record classes ran again and passed.

**The size:** the always-loaded core went from 105,943 to 106,604 characters, 33,396 below its limit. `CLAUDE.md`'s line of ER-25 gained `v0.7.2`'s part and lost nothing.

**What was not done and is owed** [V]: this pull request's checks and merge, to the next record. Then, each with its own approval: the pre-tag dry run (G7), the tag (G8), the publication's verification (G9), the README's texts and the site's (G10).

**Regression checks for later changes:** after a change of the fragment, the candidate plan or this record run `V072CandidateTests` and `V072ReadinessTests`, and the release policy's `check_curated_notes_dir`.

**The text moved out of the core** (9 blocks, each unchanged, its lines as they stood at `692da0c7`; the SHA-256 is of the text with its last line break):
- **The top: Last verified; `../../current-state.md`** (line 5; 230 bytes, SHA-256 `3690e036b680c97e1ebbc2ce817d0fc74a922a13736103b79ab5fdec1d835f55`):
  > Last verified: 2027-01-02 UTC (after `v0.7.2`'s readiness review, its corrections and its documents, §IU; earlier ones: §IT back to §DE; former text: §IU). Update this file in the same pull request as any change it describes.

- **Repository: `master`; `../../current-state.md`** (line 9; 657 bytes, SHA-256 `9f69ed6852f865c0db29f263b7e29008c460a7b98aa2fc497b234180465b081e`):
  > - `master` is `v0.7.1`'s source commit `5594ee5` (tree `4edda0e8…`; PR #285's merge) plus its publication's records (§IJ), the README's publication-time edits (§IK), the site's update (§IL), its deployment's record with `v0.7.1`'s closeout (§IM), `v0.7.2`'s decisions and plan (§IN), its first product change, a failed send and a block that never stop the monitoring (§IO), OpenClaw in the library (§IP) and its settings in the interfaces (§IQ), the generic webhook (§IR), both providers' settings in Export, Import and Beam (§IS), their guides and examples (§IT) and the readiness review's corrections and documents (§IU). Former text: §IU.

- **Repository: the validation baseline; `../../current-state.md`** (line 12; 386 bytes, SHA-256 `64ff8ad7041dd93b77dd151decd58cc6b011e3df118c3d16329b89ddeecc8898`):
  > - The .NET validation baseline since §IU: 9,588 tests (7,493 unit, 1,005 GUI, 1,090 web; inside `.github/test-network/run-contained.sh` 50 skipped: 30 Windows-only, twenty that run only in an isolated network namespace), 0 errors and 43 warnings at 43 sites (32 identities), 1,049 release-policy cases and 118 documentation-policy tests (in CI 117 and one skipped). Former text: §IU.

- **§Changes on `master` since `v0.7.1`: the merges; `../../current-state.md`** (line 41; 182 bytes, SHA-256 `3755340683086fc47f21921d3ce32e6c92ca6696c0a8bccbc3eccee4c59c52ba`):
  > PR #296's merge is recorded in §IU, with its post-merge CI #685, a success. PR #297's merge, which changes no site file, is owed to the next record. The earlier ones: §GF to §IT.

- **Roadmap position: `v0.7.2`, authorized now, not authorized and what is next; `../../current-state.md`** (lines 86 to 89; 2,779 bytes, SHA-256 `fb328455b2a86a68e3c74051f9248e9544482a28c8df59cebc9c8dd93fdee4eb`):
  >   PR 3 (PR #292, §IP) is OpenClaw in the library and the unattended monitoring. PR 4 (PR #293, §IQ) is its settings and its test in the three interfaces, before the webhook (D213); both are merged. PR 5 (PR #294, §IR) is the generic webhook with its settings and its test in the three interfaces (D214), merged. PR 6 (PR #295, §IS) is format 3 of the settings package, by which Export, Import and Beam carry both providers' settings, merged. PR 7 (PR #296, §IT) is the guides, the examples and the integration check, the last of the seven, merged. Then its readiness (PR #297, §IU): the review of everything since `v0.7.1`, its corrections and the readiness documents (`v0.7.2-readiness.md`, `v0.7.2-candidate-testing.md`, `v0.7.2-release-notes-draft.md`). Former text: §IU.
  > - Authorized now (the maintainer's "start the release steps once #296 is merged" of 2027-01-02 UTC): `v0.7.2`'s readiness review, its corrections inside the scope, the Windows CI job's list, the readiness documents and their records (§IU), and their pull request; then stop for the maintainer's review, before its merge.
  >   Not authorized and not begun: that merge before the review, every later step of `v0.7.2`, a site change, another deployment or a deployment's recovery, a change of the documentation policy's checks, a rerun, another dispatch, publication recovery, a replaced asset, a moved or recreated tag, a change of published notes, of the published release or of its images, another candidate or version, any dependency change, any product code beyond the review's corrections, any workflow or release-policy change beyond §IU's, a manual Pages run, a DNS, Cloudflare or Pages setting, a change of the container, of `campertron-unraid`, its template or the listing, a resubmission, contact with Community Applications, a forum post, a hosted setting or ruleset, installer work, any later version's work and an announcement. Former lines: §IN to §IU.
  > - Next: the maintainer's review of PR #297, `v0.7.2`'s readiness; its merge is owed to the next record. After it, each with its own approval (`v0.7.2-candidate-testing.md`, G2 to G10): a candidate and the maintainer's test of it, the curated notes, the pre-tag dry run, the tag, the publication, then the README's and the site's texts. `v0.7.1`'s ten gates are done and recorded (§IM). The maintainer's tests of #274 are not itemized, so no record says that a real Pushover account, the forms on Windows or two physical computers were used (§Open risks); the published notes say only what the automated tests did of them, and the maintainer's testing in the report's words (D210), and since §IK the README's limitation and since §IL the site's say it in the notes' words. macOS only by the release's own starts, no Mac needed.

- **§Open risks: OpenClaw and the webhook; `../../current-state.md`** (lines 141 to 142; 1,115 bytes, SHA-256 `4d574ba2d15147f547c3bc3a4476eb1129437136722f37a7ba486ad30f5a733b`):
  > - **OpenClaw and the webhook met only stand-ins in the tests (§IP to §IU):** no test sent a request to a real gateway or receiver, and their forms met headless windows, scripted terminals and pages read as text only. The maintainer's tests of PR #292 and PR #293 passed, as they reported it, not itemized: no record says that a real gateway was used. Accepted says neither that its agent finished nor that it told anybody, and its hooks are another project's interface, read on two days.
  >   A webhook's 2xx proves less, and its address often holds a key, which `Webhook.yaml` keeps in plain text. Its hook token can start agent runs, so whoever reads it can use the agent's tools; `OpenClaw.yaml` can keep it in plain text. Linux x64 only so far: since §IU the Windows job's list names their library, form and console classes, whose first run there is owed. A settings package with them (format 3) met no second computer and no published program. An import's preview shows the host they send to, also when a service keeps a key in it. TD-102 holds five minor findings of the review. Former text: §IS, then §IU.

- **Roadmap boundaries: `v0.7.2`; `../../current-state.md`** (line 168; 512 bytes, SHA-256 `fe60595a3a3b508746e34879c86be9575e9316f6f0d7e3ebe7a40143da153d5a`):
  >   `v0.7.2` Notifications to OpenClaw and to a generic webhook (D211 to D214, 2027-01-01, §IN; `v0.7.2-plan.md`), and a monitoring no failed send stops: its scope locked by its plan. PR 1 (§IN), PR 2, the change for every provider (§IO), PR 3, OpenClaw in the library (§IP), PR 4, its settings in the interfaces (§IQ), PR 5, the webhook (§IR), PR 6, both in Export, Import and Beam (§IS), and PR 7, the guides and examples (§IT), are made: its seven pull requests; its readiness (§IU); no candidate yet.

- **The router: `v0.7.2`'s row; `../../README.md`, the router** (line 44; 939 bytes, SHA-256 `05b9ea6b4da556e05a508517ca3b3c114ebbcac33a9e9260785deb4bf8e3db22`):
  > | `v0.7.2`, notifications to OpenClaw and to a generic webhook (D211 to D214; PR 1, its decisions and plan; PR 2, a failed send and a block that never stop the monitoring; PR 3, OpenClaw in the library; PR 4, its settings in the interfaces; PR 5, the webhook with its settings; PR 6, both in Export, Import and Beam; PR 7, the guides and examples; since §IU its readiness, the notes' draft and the candidate plan): the approved decisions, the scope, what a failed send does, what OpenClaw accepts, its two modes, the webhook's request, the two settings files, the secrets, what counts as delivered, the interfaces, the transfer format's extension, the tests, the seven pull requests, the risks, the points to confirm and the README's and the site's texts for the publication; its evidence: records §IN to §IU | `v0.7.2-plan.md`; `v0.7.2-readiness.md`; `v0.7.2-release-notes-draft.md` (a draft); `v0.7.2-candidate-testing.md` (a plan) |

- **The router's maintenance: the next labels; `../../README.md`, the router** (line 85; 463 bytes, SHA-256 `3edefca57278c4427b7b48327e9b2ac41c950a28f2ff706a81aaee4838bb3010`):
  > - New records take the next free label: decisions D215, technical debt TD-103, open questions #69, validation records §IV, §IW and so on (in `history/validation/in_v0.7.2.md`, started when `ih_v0.7.1.md` neared its size recommendation; each file is listed in `history/README.md` §Validation record index; a record is historical once written), engineering rules ER-58 (add its line to `CLAUDE.md` §Invariant index and to the routing table, `task-routing.md`).
