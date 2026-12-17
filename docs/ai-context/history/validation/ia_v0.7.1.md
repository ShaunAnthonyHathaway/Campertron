# Validation records from §IA: `v0.7.1`'s PR 5

> **Historical record — not current authority.** Started on 2026-12-17 UTC by `v0.7.1`'s PR 5 (PR #277), because `hq_v0.7.0.md`, the file of the records from §HQ, neared its size recommendation with §HZ (249,692 bytes of about 250 KB, `../../README.md` §Size budgets). Commands and statements here record what was run and found when each record was written; the current rules are the current documents (`../../README.md` §Authority map).

The records from §IA on. A label in these records (§A to §HZ, §Release history, §Release workflow and the other named sections) keeps its meaning; `../README.md` §Label index says where it is now. §HQ to §HZ stay in `hq_v0.7.0.md`.

### IA. `v0.7.1`'s PR 5: the notification settings in Export, Import and Beam (D205); PR #276's completion

2026-12-17 UTC, by the branch `v0.7.1/pr-5-settings-portability` (PR #277), after Microsoft 365 Copilot had reviewed and accepted PR #276. It records what PR #276 could not record of itself, and PR 5's implementation and validation.
The product's changes are in the shared library's settings transfer and in its three adapters, the interactive console, the desktop GUI and the web UI; the rest is tests and documents. No project file, package, workflow, release-policy, Dockerfile, template, README, example, site or release-notes file changed, and one sentence of one guide did. `v0.7.0` is not touched; this is no release.
[V] marks what was read or run; [I] an inference.

**The approval** [V]: one pasted instruction of 2026-12-17 UTC, "PR 5: NOTIFICATION SETTINGS PORTABILITY": "Shaun authorizes PR 5 by executing this prompt. PR 5 completes the approved Export, Import and Beam compatibility work for the new notification configuration. Do not begin PR 6. Do not begin release readiness." The plan's PR 5 decides its scope; no conflict between the two was found. What was decided on the way is D205's.

**PR #276's checks and merge** [V]: PR #276 (branch `v0.7.1/pr-4-notification-interfaces`, base `8d168673ef77f1ad522ae3c2953eb28abfaef7b8`, opened on 2026-12-17 at 04:19:52 UTC; 132 files, 3,549 lines added and 484 removed) had six commits: `4110bc4`, `c9fa7ef`, `63914f1` and `609149f` (the interfaces and their tests), `38c1442` (the documents) and the head `9c47cadfca2790cf85bdcdbb70b3c2c1c8b47009` (the records' tests). It had no review, comment or open conversation.
On the head CI #635 (49974814497, `pull_request`, attempt 1, 04:19:55 to 04:31:29 UTC) passed in both jobs: `Restore, build, test, vulnerability scan` (154041549257) and `Windows settings files (CM1 to CM3, CM5, CM6)` (154041549646; "Total 2019: passed 1956, failed 0"). Release dry run #261 (49974814590, `pull_request`, attempt 1, 04:19:55 to 04:39:49 UTC) passed: 28 jobs, the two that publish skipped.
It was merged on 2026-12-17 at 04:40:07 UTC as `9efabd420d269de1dd265b5db293118f116f7f1a` (parents `8d16867` and `9c47cad`), a merge commit whose tree is the head's exactly (`227402158c40b8d0f129a54415f83633786482e3`).
Post-merge CI #636 (49977490773, `push`, on `9efabd4`, attempt 1, 04:40:10 to 04:53:53 UTC) passed in both jobs (154050376556 and 154050376986): 6,703 unit tests passed and 44 skipped of 6,747, 1,021 web tests passed and 6 skipped of 1,027, the GUI suite passed (its total was not read again); on Windows 2,019 were selected and 1,956 passed, and the default data folders were never created. `site/` did not change.
What it brought is the interfaces' part alone (§HZ, D204): Pushover's settings and test, Output Notifications and email's switch in the interactive console, the desktop GUI and the web UI.
Its branch held no commit `master` lacked and was deleted locally and remotely, and the references pruned; the one stash of 2026-11-28 (`06ed0fa7a54985d01b54ce2f51c1926325cc41b6`) was kept, and is kept by this work. `v0.7.0` was read again and is as §HQ has it: Latest, immutable, 17 assets, the same tag (`e92cb024…` on `d3a5d87`).

**The start** [V]: on 2026-12-17 at 10:35 UTC `master` was `9efabd4` here and on GitHub, the tree clean, no pull request open, CI #636 and Release dry run #261 successes.

**What was made** [V] (the rules: business-rules-settings §55, ER-46, ER-47, ER-55):
- **Format 2** (`TransferFormat`): three kinds, for `Pushover.yaml`, its application token and its user key; the value `Notifications`; the key `enabled` of `Email.yaml`. The envelope, limits, reader order, hashes, derivation and cipher are format 1's, and the version stands in the associated data as before.
- **The choice of the format** (`TransferFormat.VersionFor`): from the package's entries alone. A package that needs none of it is format 1, byte for byte.
- **Export** (`TransferExport`, `TransferExportChoices`): `Pushover.yaml` offered, its four credential keys always taken out; the two credentials chosen one by one, encrypted only, from the one source in use; what the receiver needs said before the write, the download or the send.
- **Import** (`TransferImport`, `TransferApply`, `TransferBackupSet`): `Pushover.yaml` with this computer's own credentials kept; each imported one into a new owner-only file; the preview's sentences on every provider turned on or off and on who then sends with Notifications; the check of `outputTo` with missing credentials; the backup set, the order of the writes, the read-back and the rollback with one file more.
- **Beam**: no code of its protocol, network layer or judge changed but one sentence's names; it carries the Export's package.
- **The three interfaces**: the shared sentences shown where the choices are reviewed. No new page, menu, window or handler.

**Shared services reused** [V]: no second reader, writer, cipher, preview, apply or Beam; no interface holds a rule of format 2. Pushover's credentials are read by `PushoverCredentials` and checked by its own form rule; the start's checks are `NotificationsStatus`' and `ConfigValidation`'s.

**Against `v0.7.0`'s own code** [V]: the library of the tag `v0.7.0` was built here from its source, and it and this build, two processes in one contained namespace, exchanged packages of made-up settings.
- `v0.7.0` reads this build's format 1 packages, plain and encrypted, and this build reads `v0.7.0`'s; for the same content the plain ones are the same 1,145 bytes.
- `v0.7.0` refuses this build's format 2, plain and encrypted: "This settings package was made by a newer version of Campertron. Update Campertron to read it."
- By Beam a format 1 package was delivered to `v0.7.0`'s receiver. A format 2 package was not: the sender said "The receiver's Campertron is older and can't read these settings.", after the sentence beforehand, and the receiver kept nothing.
- It was the tag's source, not a published archive or image, and Linux x64 only.

**Failures and what stays** [V]: the existing machinery, with the new file in it. A failure put before each write of an import with `Pushover.yaml` and both credentials leaves every file as it was, the new credential files removed. A wrong number, a damaged or cut package, an unknown kind, a credential of another form, a missing credential file and a missing provider are refused in fixed words without a value. Beam's cancellations, time limits and cut connections are its own unchanged tests.

**The tests** [V]: no new test class but this record's. 53 new test methods, 80 cases: 74 in `CampertronUnitTests`, 3 in `CampertronGUITests`, 3 in `CampertronWebTests` (`../../test-coverage.md`). Format 1's bytes are pinned by a golden that `9efabd4`'s code also gives. A round trip goes through each interface: two settings folders, Notifications, email's switch and both credentials, each credential looked for in every screen, answer and plain package.
The library's new tests and the console's for Export and Import are parts of classes the Windows job already names (`TransferExportTests`, `TransferSecretImportTests`, `InteractiveTransferTests`), because its summary requires every transfer class and its list is a workflow's; the console's one for Beam is a part of `InteractiveBeamTests`, which the job does not name. Expectations of existing tests changed only where PR 5 changed a sentence or a list on purpose; the fixtures of format 1 were not edited. No test was removed, ignored or made explicit.

**Found on the way** [V]: the new tests first stood in classes of their own, which would have failed the Windows job's summary; they became parts of existing classes. Comparing §55 with the code showed two sentences that were not the program's; both were corrected, and a test compares them now. The whole suites, run on the finished product before the documents changed, failed only in two record tests of PR 3 and PR 4, which held that the settings transfer had nothing of Pushover yet.

**The negative controls** [V] (NX01 on, each a defect put into one file of a copy, never committed, the suite it belongs to rebuilt and its transfer, card, page and Beam classes run; TX01 on, a defect in a document or in a place a later pull request owns, the record classes and `check-docs.sh` run; inside the containment, 0 packets beyond loopback and 0 DNS packets in each).
One of the 36 was not seen at first: a user's search named `Pushover.yaml` that makes an import leave a superseded password or token file in the folder. It got a test and was run again with it; the table has the second result.

| Control | The defect | What failed |
|---|---|---|
| NX01 | format 2 written for every package | 27 failed: `ADefaultExport_HoldsEveryFileAndSearch_NoSecret_IsPlain_OwnerOnly_ReadBack_AndChangesNoSetting` and 13 more |
| NX02 | an email switch that is off not counted as format 2's | 5 failed: `AFormatOnePackage_WithASettingOfLaterFormats_IsRefused_AndNothingIsWritten` and 2 more |
| NX03 | Output Notifications not counted as format 2's | 7 failed: `ARoundTripOfTheNotificationSettings_SaysWhatTheyNeed_ShowsNoCredential_AndTurnsOnWhatWasSaid` and 3 more |
| NX04 | format 2's kinds read in a format 1 package | 3 failed: `AKindOfFormatTwo_InAFormatOnePackage_RefusesItWhole` |
| NX05 | the version not bound into the encrypted form | 6 failed: `ConsoleToConsole_TheNotificationSettings_ArriveAsTheExportsFormatTwo_AndNoCredentialIsShown` and 5 more |
| NX06 | a format 3 package read as format 2 | 2 failed: `TheJudge_RefusesWhatTheSharedReaderRefuses_ANewerFormatAsNewer` and 1 more |
| NX07 | a format 1 package with Notifications or email's switch accepted by the import | 3 failed: `AFormatOnePackage_WithASettingOfLaterFormats_IsRefused_AndNothingIsWritten` |
| NX08 | the taken name's own sentence missing | 3 failed: `ASearchNamedPushoverYaml_RefusesThePackage_WithWhatToDo` |
| NX09 | the user key not tied to `Pushover.yaml` | 18 failed: `ConsoleToConsole_TheNotificationSettings_ArriveAsTheExportsFormatTwo_AndNoCredentialIsShown` and 16 more |
| NX10 | the credentials' file paths exported | 9 failed: `EachCredential_IsExportedOnlyWhenChosen_FromItsOwnSource_InTheEncryptedPackage` and 7 more |
| NX11 | a search named `Pushover.yaml` offered as settings | 2 failed: `WithoutTheNewSettings_NothingIsSaidAboutThem_AndASearchOfTheNameIsSaidNotOffered` and 1 more |
| NX12 | what the receiver needs not said beforehand | 4 failed: `ConsoleToConsole_TheNotificationSettings_ArriveAsTheExportsFormatTwo_AndNoCredentialIsShown` and 3 more |
| NX13 | Pushover's secrets listed without `Pushover.yaml` | 4 failed: `ConsoleToConsole_ThePlainDefault_IsPreviewed_AndAppliedOnlyAfterTheReceiversYes_AsTheCoresOwnImportWould` and 3 more |
| NX14 | the result silent on what reading it needs | 2 failed: `ARoundTripOfTheNotificationSettings_SaysWhatTheyNeed_ShowsNoCredential_AndTurnsOnWhatWasSaid` and 1 more |
| NX15 | the user key's new file named as a token | 9 failed: `ConsoleToConsole_TheNotificationSettings_ArriveAsTheExportsFormatTwo_AndNoCredentialIsShown` and 7 more |
| NX16 | this computer's credential in `Pushover.yaml` dropped by an import | 3 failed: `ACredentialNotInPushoversForm_OrLeftOut_IsNotImported_AndTheRestIs` and 2 more |
| NX17 | a search named `Pushover.yaml` written over by an import | 1 failed: `ASearchNamedPushoverYaml_IsNeverWrittenOver_ByPushoversSettings` |
| NX18 | the providers turned on or off not said | 6 failed: `ConsoleToConsole_TheNotificationSettings_ArriveAsTheExportsFormatTwo_AndNoCredentialIsShown` and 4 more |
| NX19 | the check of `outputTo` without the missing credentials | 3 failed: `OutputNotifications_IsTaken_OnlyWhereTheMonitoringCouldStart` |
| NX20 | this computer's email switch lost by an import | 3 failed: `ThisComputersEmailSwitch_IsKept_WhenItIsOn` and 2 more |
| NX21 | this computer's email switch put over the package's | 2 failed: `AFormatTwoPackagesEmailSwitch_IsTaken_AndAChangeIsSaid` |
| NX22 | the user key kept in a backup | 2 failed: `ACredentialNotInPushoversForm_OrLeftOut_IsNotImported_AndTheRestIs` and 1 more |
| NX23 | a new `Pushover.yaml` not owner-only | 1 failed: `ANewPushoverYaml_IsOwnerOnly_AndNamesANewFileForEachCredential_WithNoValueInIt` |
| NX24 | a credential of another form imported | 1 failed: `ACredentialNotInPushoversForm_OrLeftOut_IsNotImported_AndTheRestIs` |
| NX25 | a name that differs in case only not refused | 1 failed: `AFileWhoseNameDiffersInCaseOnly_IsAConflict_NeverASecondFile` |
| NX26 | a search named `Pushover.yaml` keeps a superseded secret file of Campertron's in the folder | 1 failed: `ASearchNamedPushoverYaml_DoesNotKeepASupersededSecretFile` |
| NX27 | this computer's Pushover switch put over the package's | 12 failed: `ConsoleToConsole_TheNotificationSettings_ArriveAsTheExportsFormatTwo_AndNoCredentialIsShown` and 9 more |
| NX28 | the console's export silent on what the receiver needs | 2 failed: `ADefaultExportOfTheNotificationSettings_HoldsNoCredential_AndSaysWhatItNeeds` and 1 more |
| NX29 | the console's Beam silent on it | 1 failed: `ConsoleToConsole_TheNotificationSettings_ArriveAsTheExportsFormatTwo_AndNoCredentialIsShown` |
| NX30 | the desktop GUI's review silent on it | 1 failed: `TheNotificationSettings_AreExportedWithWhatTheyNeedSaid_AndImportedAsStoredFiles_NeverShown` |
| NX31 | the desktop GUI's Beam silent on it | 1 failed: `DesktopToDesktop_TheNotificationSettings_SayWhatTheyNeedBeforeTheSend_AndArriveWithBothCredentials` |
| NX32 | the desktop GUI's notice not following the choices | 2 failed: `DesktopToDesktop_TheNotificationSettings_SayWhatTheyNeedBeforeTheSend_AndArriveWithBothCredentials` and 1 more |
| NX33 | Pushover's secrets shown in the desktop GUI without `Pushover.yaml` | 2 failed: `ASearchNamedPushoverYaml_IsNeverCarriedOrReplaced_AndTheCardSaysWhy` and 1 more |
| NX34 | the web UI's first notice empty | 1 failed: `TheNotificationSettings_AreDownloadedWithWhatTheyNeedSaid_AndImportedAsStoredFiles_NeverInAPage` |
| NX35 | the web UI's second notice empty | 1 failed: `WebToWeb_TheNotificationSettings_SayWhatTheyNeedBeforeTheSend_AndArriveWithBothCredentials` |
| NX36 | the user key missing from the web UI's choices | 1 failed: `TheNotificationSettings_AreDownloadedWithWhatTheyNeedSaid_AndImportedAsStoredFiles_NeverInAPage` |

| Control | The defect | What failed |
|---|---|---|
| TX01 | a quotation of D205 changed | 1 failed: `D205_QuotesTheInstruction_AndD202ToD204StayAsTheyWereWritten` |
| TX02 | D204's record changed | 2 failed: `D204_QuotesTheInstruction_AndD202AndD203StayAsTheyWereWritten` and 1 more |
| TX03 | the older receiver's sentence wrong in §55 | 1 failed: `WhatTheRulesSayOfFormat2_IsTheCodes` |
| TX04 | the taken name's sentence changed in the code, §55 as it was | 1 failed: `WhatTheRulesSayOfFormat2_IsTheCodes` |
| TX05 | an `enabled` that is off made format 1 in §55 | 1 failed: `WhatTheRulesSayOfFormat2_IsTheCodes` |
| TX06 | PR 6 no longer called not authorized | 2 failed: `TheSite_NamesV070_AndItsEarlierUpdatesAreDeployed_WithOnlyTheUnraidMilestonesRecordsAuthorized`, `check-docs`: `state.marker` |
| TX07 | PR #277 said to be merged | 1 failed: `PR276sCompletion_IsRecorded`, `check-docs`: `state.marker` |
| TX08 | the Windows and macOS gap said to be closed | 1 failed: `TheWindowsAndMacOSGap_IsSaidAsOpen_AndNoWorkflowNamesTheNewForms` |
| TX09 | a new form's class named in the Windows job | 1 failed: `TheWindowsAndMacOSGap_IsSaidAsOpen_AndNoWorkflowNamesTheNewForms` |
| TX10 | Pushover's service said to have been asked | 1 failed: `RecordIA_StartsItsFile_NamesItsApprovalAndItsLimits_AndHasNoPlaceholderOrPrivateValue` |
| TX11 | a published `v0.7.0` program said to have been used | 1 failed: `RecordIA_StartsItsFile_NamesItsApprovalAndItsLimits_AndHasNoPlaceholderOrPrivateValue` |
| TX12 | the next free record label not moved | 9 failed: `TheRoutesAndLabels_NameRecordHB_AndTheNextFreeLabels`, `check-docs`: `id.next-free` |
| TX13 | the guide's section without its mark | 3 failed: `TheGuidesSection_SaysItIsNotPublished_AndWhatWorksAndWhatDoesNot` and 2 more |
| TX14 | the guide says nothing of an older Campertron | 1 failed: `ThePlanTheDesignsAndTheGuide_SayWhatIsMade_AndWhatWaitsForPR6`, `check-docs`: `state.marker` |
| TX15 | a moved line changed | 2 failed: `TheCurrentState_AuthorizedPR4Alone_AndGrantedNoGatedStep` and 1 more |
| TX16 | the plan still waits for PR 5 | 1 failed: `ThePlanTheDesignsAndTheGuide_SayWhatIsMade_AndWhatWaitsForPR6` |
| TX17 | a new test class missing from `test-coverage.md` | 3 failed: `check-docs`: `test.count`, `test.project` |
| TX18 | §55's index row naming the wrong file | 1 failed: `TheLabelsAndTheRoutes_NameRecordIA_D205AndSection55_AndTheMovedTextIsKept`, `check-docs`: `link.anchor` |
| TX19 | a change of `v0.7.1`'s plan in the instructions | 3 failed: `WhatTheRecordAndTheRulesName_IsTheCodes`, `check-docs`: `state.marker` |
| TX20 | ER-46 lets the user choose the format | 1 failed: `WhatTheRulesSayOfFormat2_IsTheCodes` |

**The size** [V]: 622 product lines added and 231 removed, in `CampertronLibrary`, `CampertronGUI` and `CampertronWeb`; with PR 2's 440, PR 3's 1,447 and PR 4's 926 the release has about 3,435, below the plan's warning at 5,000. No new project, package, settings file, port or workflow change.

**The validation** [V] (Linux x64, the .NET SDK 11.0.100, Chrome 158): clean Debug and Release builds with 0 errors and the same 43 warnings; the three suites inside `run-contained.sh` in both configurations: 6,821 unit (6,777 passed, 44 skipped), 975 GUI (all passed) and 1,030 web (1,024 passed, 6 skipped), 8,826 in all, 0 failed; 0 packets beyond loopback and 0 DNS packets in each, no process and no listening socket left.
The Windows job's filter, run here in Release with a fresh data folder: 2,084 selected (2,019 before), 2,045 passed, 39 skipped, and nothing of Campertron's was left in the folder. After that run it held a folder `NuGet`, removed before anyone looked into it; four repeats, with the same numbers, left the folder empty. It is the .NET tools' name, not Campertron's [I]; what made it was not found.
`check-docs.sh` 0 errors, its tests 113 passed; `test-release-policy.sh` 1,034 passed; `run-contained.sh --self-test` passed.
No real credential was read, no real settings file was opened, and no email or notification was sent, to Pushover or anyone.

**The records** [V]: this record, the first of its file; D205 (`../decision-log-d181.md`, `../../decisions.md`), D202 to D204 unchanged; business-rules-settings §55 and what its older sections say of the transfer; ER-46, ER-47 and ER-55; `../../v0.4.0-settings-transfer.md` (its section on format 2 added, the design kept), `../../v0.4.0-beam.md`; `../../architecture.md`, `../../repository-map.md`, `../../feature-inventory.md`, `../../business-rules.md`; `../../v0.7.1-plan.md`; `../../current-state.md`, `../../README.md`, `../../task-routing.md`, `../README.md`, `../../../../CLAUDE.md` (three lines); `../../build-and-test.md`, `../../test-coverage.md`, `../../maintainer-procedures.md`; and one sentence of `../../../notifications.md`, which had become untrue.
The core (`../../../../CLAUDE.md`, the router, `../../current-state.md`) has 93,278 characters, 92,200 before: 32,722 below the tests' cap of 126,000 and 46,722 below the policy's limit of 140,000.

**Outstanding, not resolved here** [V]: on Windows and macOS nothing of the new notification forms has run. The Windows job's list, which only a workflow change can extend, names none of `PushoverFormTests`, `NotificationsFormsTests` and `InteractivePushoverTests`, and the desktop and web suites run on Linux only; macOS runs the release workflow's smoke tests alone. Before a release this needs its own approved step: the job's list extended, or a person's test of a candidate there.

**Owed** [V]: this pull request's checks, merge, post-merge CI and cleanup, to the next record (§IB) and not in a pull request of their own. `v0.7.1`'s PR 6 starts only after Microsoft 365 Copilot's review and with its own approval. TD-79, TD-91 and TD-92 are open.

**What stays uncertain** [I]: Pushover itself was never asked, so no imported credential was ever proven to work there. No two real computers exchanged a format 2 package. The round trips ran in headless windows, over HTTP and at scripted terminals, with no screen reader and no person's hands.

**The text moved from the core** (each block as it stood at `9efabd4`, unchanged):

- **The top: Last verified; `../../current-state.md`** (line 5; 257 bytes, SHA-256 `66e0c5bf260db4efd802a7eac6e735e8d186869b40e7032778d4dc4be3b7b07c`):
  > Last verified: 2026-12-17 UTC (after `v0.7.1`'s PR 4, Pushover, `outputTo: Notifications` and email's switch in the interfaces, §HZ; earlier ones: §HY back to §DE; former text: §HZ). Update this file in the same pull request as any change it describes.
- **Repository: `master`; `../../current-state.md`** (line 9; 902 bytes, SHA-256 `d5cf21149c1dd1a31d9cc4913e14361f7ae5817e5516ce1a227b4abe0ba98876`):
  > - `master` is `v0.7.0`'s source commit `d3a5d87` (tree `6b2ce4db…`; PR #266's merge) plus its publication's records (§HQ), a GUI test's correction (TD-93, §HR), the README's publication-time edits (§HS), the site's update (§HT), `v0.7.1`'s decisions and plan (§HU) and its first product change, the shared notification infrastructure (§HV), unreleased, which changes nothing a user can see. After it a web test's correction (TD-95, §HW) and the first change a user can meet, unreleased too: an ntfy server that stalls in its answer no longer holds a notification past `timeoutSeconds` (TD-94, §HX). Then Pushover in the shared library, `outputTo: Notifications` and email's own switch (D203, §HY), and their settings and test in the interactive console, the desktop GUI and the web UI (D204, §HZ), unreleased too; no settings package carries them before PR 5. Former text: §HY, then §HZ.
- **Repository: the validation baseline; `../../current-state.md`** (line 12; 384 bytes, SHA-256 `005f38a99fbae5a4dd75a9d2129e7b14995d08583fb04e799edff3a37cda5118`):
  > - The .NET validation baseline since §HZ: 8,746 tests (6,747 unit, 972 GUI, 1,027 web; inside `.github/test-network/run-contained.sh` 50 skipped: 30 Windows-only, twenty that run only in an isolated network namespace), 0 errors and 43 warnings at 43 sites (32 identities), 1,034 release-policy cases and 113 documentation-policy tests (in CI 112 and one skipped). Former text: §HZ.
- **§Changes on `master` since `v0.7.0`: the merges; `../../current-state.md`** (line 39; 156 bytes, SHA-256 `58dcf9461dea339fd72189f032adee0edb0ac4fe75b2b88643ec29283e83110a`):
  > PR #275's merge and its post-merge CI #634, which passed, are recorded in §HZ; PR #276's merge is owed to the next record. The earlier ones: §GF to §HY.
- **Roadmap position: `v0.7.1`; `../../current-state.md`** (line 74; 827 bytes, SHA-256 `af740446fe5974a340a74314f2c296b188d433021c4c9af089f78dfd1b1a2bad`):
  > - **`v0.7.1`, the shared notification infrastructure and Pushover, is next** (D202, 2026-12-16, §HU; `v0.7.1-plan.md`): one small shared infrastructure for email, ntfy and Pushover, the only new provider; `outputTo: Notifications`; `Pushover.yaml`; the existing credential rules; every interface and the container; Export, Import and Beam by a versioned format. Six pull requests in order, each with its own approval; PR 1 (PR #271, §HU) is the decisions and the plan; PR 2 (PR #272, §HV) the shared infrastructure; PR 3 (PR #275, §HY, D203) Pushover in the library and the unattended monitoring; PR 4 (PR #276, §HZ, D204) the three interfaces that edit settings. Not made: Export, Import and Beam (PR 5), the user documentation (PR 6). No candidate comes from a `master` between them. Former text: §HV, §HY, then §HZ.
- **Roadmap position: authorized now, not authorized and what is next; `../../current-state.md`** (lines 75 to 77; 1,711 bytes, SHA-256 `6184ea409ba5549c24f01679f6625708b7461de9cfb302ed5ea77cc136a9631f`):
  > - Authorized now (the maintainer's approval, by the instruction of 2026-12-17 UTC, after Microsoft 365 Copilot's review and acceptance of PR #275): `v0.7.1`'s PR 4, the notification settings and test sends of the interactive console, the desktop GUI and the web UI for Pushover, `outputTo: Notifications` and email's switch, its tests and its records (D204, §HZ), its pull request and its merge; then stop for Microsoft 365 Copilot's review.
  >   Not authorized and not begun: `v0.7.1`'s PR 5 and every later one, a change of the settings transfer, of its format or of Beam, another provider, any other product code, a rerun, another dispatch, publication recovery, a replaced asset, a moved or recreated tag, a candidate, another version, a change of published notes, a workflow change, a site change, a manual Pages run, a deployment's recovery, a DNS, Cloudflare or Pages setting, a change of the container, of `campertron-unraid`, its template or the listing, a resubmission, contact with Community Applications, a forum post, a hosted setting or ruleset, installer work, any later version's work and an announcement. Former lines: §HZ.
  > - Next: Microsoft 365 Copilot's review of PR 4's report; then, with the maintainer's own approval, PR 5, Export, Import and Beam (`v0.7.1-plan.md` §What PR 3 leaves for PR 4 and PR 5). If wanted, each with its own approval: the guides' two example versions and TD-91's and TD-92's corrections. What follows `v0.7.1` is §Roadmap boundaries' (D202); nothing later is pulled forward. The public announcement stays deferred (no version assigned, D169). Later, with its own approval: the containment for `release.yml`'s verify job, if wanted (D153 (6)). Former lines: §HZ.
- **Open risks: Pushover; `../../current-state.md`** (line 123; 389 bytes, SHA-256 `168521e409f8dc28b3390e6ebaa4e35adb8588b8e6b817907792c564333949a1`):
  > - **Pushover (§HY, §HZ), unreleased:** only its stand-ins were asked, on Linux x64; its service, a real account's limits and a real message were never tried, and can't be before a candidate. The interfaces for it met headless windows, a headless browser and scripted terminals only. Until PR 5 a settings package refuses what it can't carry, now also what a form set. Former text: §HZ.
- **Roadmap boundaries: `v0.7.1`; `../../current-state.md`** (line 147; 456 bytes, SHA-256 `c3948f36d3e1c929ff5879c4c7e112446dbdb437b39db2fcc9417db2d25a5f65`):
  >   `v0.7.1` Shared notification infrastructure and Pushover (D202, 2026-12-16, §HU; `v0.7.1-plan.md`): email, ntfy and Pushover, the only new provider, on one small shared infrastructure, in every interface, the container, Export, Import and Beam. Its decisions and plan (§HU), its shared infrastructure (§HV), Pushover's library part (§HY) and the interfaces (§HZ) are made; its transfer and documentation are not. Former text: §HV, §HY, then §HZ.
- **The authority map: `v0.7.1`; `../../README.md`, the router** (line 43; 482 bytes, SHA-256 `efcb14dcbdfb78b1e30c153f7a4d8306cb3d5898862bb4bb0715aa2b93f8f3e2`):
  > | `v0.7.1`, the shared notification infrastructure and Pushover (D202 to D204; PR 1, its decisions and plan; PR 2, the shared infrastructure; PR 3, Pushover in the library; PR 4, the interfaces): the approved decisions, the scope, the provider selection's rules, the credentials, the interfaces, the transfer format's extension, the tests, the six pull requests, the risks, the points settled and what PR 5 needs; its evidence: records §HU, §HV, §HX to §HZ | `v0.7.1-plan.md` |
- **The router's maintenance: the next labels; `../../README.md`, the router** (line 84; 454 bytes, SHA-256 `cd76fe066c3441afa1aed2cca360ff4b7ca673a7160a76c4f02a2e6fd06899ff`):
  > - New records take the next free label: decisions D205, technical debt TD-96, open questions #69, validation records §IA, §IB and so on (§IA in a new file, for `history/validation/hq_v0.7.0.md` neared its size recommendation; each file is listed in `history/README.md` §Validation record index; a record is historical once written), engineering rules ER-56 (add its line to `CLAUDE.md` §Invariant index and to the routing table, `task-routing.md`).

### IB. `v0.7.1`'s PR 6: the user documentation, the examples and the integration check (D206); PR #277's completion

2026-12-17 UTC, by the branch `v0.7.1/pr-6-user-docs` (PR #278), after Microsoft 365 Copilot had reviewed and accepted PR #277. It records what PR #277 could not record of itself, and PR 6's documents, checks and limits.
The changes are documents, examples, two screenshots and tests, and one line of metadata: the image's description label. No code of the library, the console, the desktop GUI or the web UI changed, and no project, package, workflow, release-notes, site or template file. `v0.7.0` is not touched; this is no release.
[V] marks what was read or run; [I] an inference.

**The approval** [V]: one pasted instruction of 2026-12-17 UTC, "PR 6: DOCUMENTATION AND APPROVED CLOSEOUT": "Shaun authorizes PR 6 by executing this prompt. PR 6 must follow the exact approved scope in docs/ai-context/v0.7.1-plan.md. Do not begin release candidate creation." What was decided on the way is D206's, with the one point where the plan and the instruction could be read differently, the readiness, which this pull request does not begin.

**PR #277's checks and merge** [V]: PR #277 (branch `v0.7.1/pr-5-settings-portability`, base `9efabd420d269de1dd265b5db293118f116f7f1a`, opened on 2026-12-17 at 12:22:57 UTC; 107 files, 2,805 lines added and 588 removed) had four commits: `a140b12` (the product), `da02545` (its tests), `482391e` (the documents) and the head `05467efe70f75edc1d483dbfee1a5f6d897397ab` (the records' tests). It had no review, comment or open conversation.
On the head CI #637 (50051914048, `pull_request`, attempt 1, 12:23:02 to 12:36:28 UTC) passed in both jobs: `Restore, build, test, vulnerability scan` (154300247276) and `Windows settings files (CM1 to CM3, CM5, CM6)` (154300246570; "Total 2084: passed 2019, failed 0"). Release dry run #262 (50051914258, `pull_request`, attempt 1, 12:23:02 to 12:40:13 UTC) passed: 28 jobs, the two that publish skipped.
It was merged on 2026-12-17 at 12:41:01 UTC as `78cb9f9b21eeccc36dd234df7dace007a430da7c` (parents `9efabd4` and `05467ef`), a merge commit whose tree is the head's exactly (`b3991199fd50de5bb6706fbcacd4ea9bb49e6683`).
Post-merge CI #638 (50055180026, `push`, on `78cb9f9`, attempt 1, 12:41:04 to 12:55:03 UTC) passed in both jobs (154311448849 and 154311448419): 6,777 unit tests passed and 44 skipped of 6,821, 975 GUI tests passed, 1,024 web tests passed and 6 skipped of 1,030, 112 documentation-policy tests passed. `site/` did not change.
What it brought (§IA, D205): the settings package's format 2 for the notification settings, written only when the content needs it, in Export, Import and Beam of the three interfaces; format 1 unchanged; `v0.4.0` to `v0.7.0` refuse format 2 and change nothing. Its limits are §IA's and stay open, as listed below.
Its branch held no commit `master` lacked and was deleted locally and remotely, and the references pruned; the one stash of 2026-11-28 (`06ed0fa7a54985d01b54ce2f51c1926325cc41b6`) was kept, and is kept by this work.

**The start** [V]: on 2026-12-17 at 12:59 UTC `master` was `78cb9f9` here and on GitHub, the tree clean, no pull request open, CI #637, CI #638 and Release dry run #262 successes. `v0.7.0` was read again and is as §HQ has it: Latest, immutable, 17 assets, the same tag (`e92cb024…` on `d3a5d87`).

**The documents** [V]:
- **README:** the three providers and the third output in its summary, its interfaces' table, its notifications and transfer sections, its limitations and its list of files not to post; one line says that it describes the main branch. No YAML; 21,981 bytes, below its budget of 24,000.
- **`docs/notifications.md`:** the section marked "Not in a published version yet" became ordinary text: `### Several providers` (one table of who sends with which output), `## Pushover` with its credentials and the taken name, the time limits, Stop, email's `enabled`, the tests, and `## If an older Campertron uses the same settings`.
- **`docs/transfer.md`:** `### Which Campertron can read a package`; what is transferred, chosen, kept and written for the two credentials; the providers in the preview.
- **`docs/troubleshooting.md`:** seven new answers, five of them by the program's own sentence, and the known limitations.
- **The interfaces' guides** (`console.md`, `desktop.md`, `web-ui.md`): where the providers are chosen and Pushover is set up, write-only credentials, how one is replaced or removed, the tests. The classic console is said to edit nothing, the guided setup to know email and ntfy only (D204).
- **`docs/getting-started.md`, `docs/security.md`, `docs/docker.md`, `docs/platforms.md`, `docs/searches.md`:** the new file, the two credentials and their sources, who can read a notification, what was not tested, the settings files' names a search can't have.
- **The examples:** `examples/0.1/README.md` (`outputTo`'s fifth value, email's `enabled`, `Pushover.yaml`), two new folders, `pushover` and `email-ntfy-and-pushover`, and Pushover's two secrets, commented out, in the Compose file. Every secret is named by a file; there is no value to copy.

**The screenshots** [V] (`../../v0.4.0-documentation.md` §Screenshots): `ss21` recaptured, because the settings' row of the web UI has `Pushover.yaml` now, and `ss23` new, the desktop app's `Pushover.yaml` form. Both show the programs built from `78cb9f9`, isolated and offline, with made-up data. A fresh capture of `ss14`'s page has no differing pixel, so it stays; an optical read of the others found nothing outdated. The site keeps its copy of `ss21` until its own update (D87).

**The image's description label** [V]: "Polls recreation.gov for campsite availability and notifies you of new matches by email, ntfy or Pushover. Without arguments it monitors unattended (outputTo: Email, Ntfy or Notifications); with --web it runs the self-hosted web UI on port 8790, which you publish yourself." (273 characters). Every other instruction of the Dockerfile has the digest approved before. The release policy's tests refuse the former words (one case more).

**With the published `v0.7.0` program** [V]: the linux-x64 console archive of the release (its SHA-256 as `SHA256SUMS.txt` has it) and a console built from `78cb9f9`, in the containment, with made-up settings, no enabled search, a `tmpfs` as home and no network. §IA's runs had used the tag's source.
- It refuses `outputTo: Notifications`, an `Email.yaml` with `enabled` and a `Pushover.yaml`, each alone, with one error and exit code 1, before it checks a search; no settings file changed. For the first it says "Fix the file, or delete it and Campertron creates a new one with the default settings", which is why the guide warns against deleting.
- After each of the guide's steps the next of the three errors came, and after the three steps it read every file and stopped, with exit code 1, only for want of an enabled search.
- **Settings packages,** through both consoles' own menus in a pseudo-terminal: it refused this build's format 2 and changed nothing, and imported its format 1; this build imported `v0.7.0`'s package, and refused whole the one with a search named `Pushover.yaml`, with what to do.
- **Beam,** two consoles on one computer's loopback: format 2 with both credentials went from this build to this build, was previewed and applied, and the two new files held the two credentials. Sent to `v0.7.0` it was refused: "The receiver's Campertron is older and can't read these settings.", and the receiver's files stayed as they were.
- It was Linux x64, one computer and the console alone: no desktop app, web UI, image, Windows or macOS of the published version.

**Found on the way** [V]: TD-96, a sentence that is not quite true since `v0.4.0`: for settings with a secret that came by Beam, the import's screens say "It was encrypted with a passphrase", beside the sentence that they were encrypted for this one transfer; nobody typed a passphrase. Cosmetic, recorded, not corrected here (D206).
TD-97, a race of the web UI's Beam page, since `v0.4.0` too: one of the local full runs failed in a browser test, and the cause was found and shown in a scratch copy: a send that ends between the page's two looks at it leaves the page at "Connecting to the receiver." without its live line. Nothing is lost; **Show the latest state** shows the end, and `docs/troubleshooting.md` says so now. No other defect of the product was found.
Two sentences the program is quoted with in the troubleshooting guide were not the program's when first written; they were corrected, and a test compares the quoted sentences now. The time limit's sentence first read as if it held for email too; Campertron sets none there, and the guide claims none.

**The tests** [V]: the new class `V071GuidesTests` (15 methods, 20 cases) and one test (4 cases) in `DocumentedExamplesTests`: the providers' table and the sources' order against the code, the time limits, the quoted errors, the interfaces' limits, what each format holds, the steps for an older version, no credential's form in a document, and no claim of a test nobody made. No product test was needed, for no product code changed.
Expectations of earlier tests changed only for a sentence, a file or a list PR 6 changed on purpose. Some of them had held that no user document but the marked section named Pushover; the site's part of that stays. `WebsiteTests` names `ss21` as waiting for the site's update. No test was removed, ignored or made explicit.

**The negative controls** [V] (each a defect put into a copy, never committed, then the document and record classes, the documentation's policy or the release policy's tests run, inside the containment; GX the user documents, the examples, the screenshots and the label, UX the records): 42 were tried first, and three were not seen: a time limit claimed for email (GX08), the settings reference without `Notifications` (GX25) and the plan without the two physical computers (UX16); a fourth, a record's label in a guide (GX24), was seen only by a sentence it happened to change. The tests were strengthened for all four, GX27 was added, and each of the five was then seen.

| Control | Defect | Seen by |
|---|---|---|
| GX01 | email said to send with Notifications whatever its switch says | 1 failed: `TheProvidersTable_SaysWhoSends_AsTheCodeDecides` |
| GX02 | Pushover said to send with `outputTo: Email` too | 1 failed: `TheProvidersTable_SaysWhoSends_AsTheCodeDecides` |
| GX03 | the credentials' sources in another order | 2 failed: `TheCredentialsSources_AreInTheOrderTheCodeTakesThem_EverywhereTheyAreListed` and 1 more |
| GX04 | the rule that no other source is tried, gone | 2 failed: `TheCredentialsSources_AreInTheOrderTheCodeTakesThem_EverywhereTheyAreListed`, `check-docs`: `state.marker` and 1 more |
| GX05 | an example with a credential's form in it | 3 failed: `EachExample_WithItsTopicChosen_ValidatesAsTheConsoleUsesIt` and 2 more |
| GX06 | a credential on a command line | 1 failed: `NoUserDocument_HoldsOrAsksForACredentialWhereItWouldShow` |
| GX07 | another time limit for Pushover | 1 failed: `TheMonitoringsWords_AreTheCodes_TheTimeLimitsTheRefusalAndTheQuotedErrors` |
| GX08 | a time limit claimed for email | 1 failed: `TheMonitoringsWords_AreTheCodes_TheTimeLimitsTheRefusalAndTheQuotedErrors` |
| GX09 | the guided setup said to set up Pushover | 1 failed: `TheInterfaces_AreDescribedAsTheyAre_TheClassicConsoleWithoutAnEditor_TheGuidedSetupWithTwoMethods` |
| GX10 | the classic console said to edit the settings | 1 failed: `TheInterfaces_AreDescribedAsTheyAre_TheClassicConsoleWithoutAnEditor_TheGuidedSetupWithTwoMethods` |
| GX11 | an older Campertron said to read every package | 2 failed: `TheTransferGuide_SaysWhichPackageAnOlderCampertronReads_AsTheFormatsAre`, `check-docs`: `state.marker` and 1 more |
| GX12 | the taken name left out of the transfer guide | 1 failed: `TheTransferGuide_SaysWhichPackageAnOlderCampertronReads_AsTheFormatsAre` |
| GX13 | a quoted error that isn't the program's | 1 failed: `TheMonitoringsWords_AreTheCodes_TheTimeLimitsTheRefusalAndTheQuotedErrors` |
| GX14 | the steps for an older version delete `General.yaml` | 1 failed: `TheStepsForAnOlderCampertron_UndoEachNewSetting_AndDeleteNothing` |
| GX15 | a real Pushover account said to have been used | 1 failed: `WhatWasNotTested_IsSaidToTheUser_AndNeverClaimed` |
| GX16 | the new forms said to have run everywhere | 1 failed: `WhatWasNotTested_IsSaidToTheUser_AndNeverClaimed` |
| GX17 | the README silent on the main branch | 2 failed: `TheReadme_SaysTheDesktopAppRunsTheWebUI_OnThisComputerOnly_AndKeepsTheStandaloneStart` and 1 more |
| GX18 | an example that turns no email on | 1 failed: `EachExample_WithItsTopicChosen_ValidatesAsTheConsoleUsesIt` |
| GX19 | the Compose example's secret under another name | 1 failed: `TheComposeExample_WithPushoversLinesActive_MountsTheFilesTheExamplesName` |
| GX20 | the image's former description label | 1 failed: `TheImagesDescription_SaysWhatTheImageDoes_AndNothingElse` |
| GX21 | a screenshot of the desktop guide missing | 2 failed: `EveryLinkAndImage_OfAUserDocument_LeadsSomewhere` and 1 more |
| GX22 | the old picture of the web UI's Export and Import | 4 failed: `TheScreenshotRecords_AreOfTheFilesAsTheyAre` and 3 more |
| GX23 | a link to a site that is not approved | 1 failed: `EveryLinkAndImage_OfAUserDocument_LeadsSomewhere` |
| GX24 | a record's label in a guide | 1 failed: `NoUserDocument_HoldsOrAsksForACredentialWhereItWouldShow_OrNamesARecord` |
| GX25 | the settings reference without `Notifications` | 1 failed: `EveryDocumentThatNamesTheMonitoringsOutputs_NamesAllThree` |
| GX26 | one guide still names two outputs | 1 failed: `EveryDocumentThatNamesTheMonitoringsOutputs_NamesAllThree` |
| GX27 | the guide's table of outputs without `Notifications` | 1 failed: `EveryDocumentThatNamesTheMonitoringsOutputs_NamesAllThree` |

| Control | Defect | Seen by |
|---|---|---|
| UX01 | a quotation of D206 changed | 1 failed: `D206_QuotesTheInstruction_AndD202ToD205StayAsTheyWereWritten` |
| UX02 | D205's record changed | 2 failed: `D206_QuotesTheInstruction_AndD202ToD205StayAsTheyWereWritten` and 1 more |
| UX03 | the release readiness no longer called not authorized | 2 failed: `TheSite_NamesV070_AndItsEarlierUpdatesAreDeployed_WithOnlyTheUnraidMilestonesRecordsAuthorized`, `check-docs`: `state.marker` and 1 more |
| UX04 | the readiness said to be begun | 4 failed: `TheCurrentState_AuthorizesPR6Alone_AndReadinessWaitsForItsOwnApproval` and 3 more |
| UX05 | PR #278 said to be merged | 1 failed: `PR277sCompletion_IsRecorded`, `check-docs`: `state.marker` |
| UX06 | TD-96 said to be resolved | 1 failed: `TheCurrentState_AuthorizesPR6Alone_AndReadinessWaitsForItsOwnApproval` |
| UX07 | a message through Pushover claimed in §IB | 1 failed: `WhatWasNotTested_IsSaidToTheUser_AndNeverClaimed` |
| UX08 | a candidate plan begun | 1 failed: `TheCurrentState_AuthorizesPR6Alone_AndReadinessWaitsForItsOwnApproval`, `check-docs`: `auth.current`, `route.map`, `route.task` |
| UX09 | the next free record label not moved | 34 failed: `D188_IsRecordedIndexedAndRouted_AndAmendsD148D154AndD187WithoutRewritingThem`, `check-docs`: `id.next-free` and 33 more |
| UX10 | a moved line changed | 2 failed: `TheLabelsAndTheRoutes_NameRecordIBAndD206_AndTheMovedTextIsKept` and 1 more |
| UX11 | the plan still waits for PR 6 | 1 failed: `TheCurrentState_AuthorizesPR6Alone_AndReadinessWaitsForItsOwnApproval` |
| UX12 | the new test class missing from `test-coverage.md` | 3 failed: `check-docs`: `test.count`, `test.project` |
| UX13 | a new form's class named in the Windows job | 2 failed: `WhatWasNotTested_IsSaidToTheUser_AndNeverClaimed` and 1 more |
| UX14 | the Windows and macOS gap gone from the open risks | 1 failed: `TheWindowsAndMacOSGap_IsSaidAsOpen_AndNoWorkflowNamesTheNewForms` |
| UX15 | post-merge CI #638's run number wrong | 1 failed: `PR277sCompletion_IsRecorded` |
| UX16 | two physical computers no longer asked for | 1 failed: `TheCurrentState_AuthorizesPR6Alone_AndReadinessWaitsForItsOwnApproval` |

**The validation** [V] (Linux x64, the .NET SDK 11.0.100, Chrome 158): clean Debug and Release builds with 0 errors and the same 43 warnings; the three suites inside `run-contained.sh` in both configurations: 6,845 unit (6,801 passed, 44 skipped), 975 GUI (all passed) and 1,030 web (1,024 passed, 6 skipped), 8,850 in all, 0 failed; 0 packets beyond loopback and 0 DNS packets in each, and no listening socket left. In the Release GUI and web runs the script ended with 3 for one process that was still running after `dotnet test`: its test host, not a build's worker node (TD-98). No test hung, and nothing of the product was left.
That was classified before anything went on: 40 short and 16 further full Release runs of the two suites, contained, 48 of them watched from outside. Two of the 16 showed it again, and one had the browser test's failure of TD-97, whose test then passed 25 times in a row; the other 15 passed whole.
The notification and transfer classes are in those suites, unchanged. `check-docs.sh` 0 errors, its tests 113 passed; `test-release-policy.sh` 1,035 passed; `run-contained.sh --self-test` passed.
No real credential was read, no real settings file was opened, and no email or notification was sent, to Pushover or anyone.

**The records** [V]: this record; D206 (`../decision-log-d181.md`, `../../decisions.md`), D202 to D205 unchanged; TD-96 to TD-98 (`../../technical-debt.md`); `../../v0.7.1-plan.md`; `../../current-state.md`, `../../README.md`, `../../task-routing.md`, `../README.md`; `../../test-coverage.md`, `../../build-and-test.md`, `../../business-rules-settings.md`, `../../feature-inventory.md`, `../../v0.4.0-documentation.md`, `../../maintainer-procedures.md`; the documentation policy's registrations. `../../../../CLAUDE.md` did not change.
The core (`../../../../CLAUDE.md`, the router, `../../current-state.md`) has 94,464 characters, 93,278 before: 31,536 below the tests' cap of 126,000 and 45,536 below the policy's limit of 140,000.

**What PR 6 leaves for the readiness** [V]: the six pull requests are made, and no release step is. Before a release, each with its own approval:
- a candidate's test with a real Pushover account and its service, by the maintainer, and the sentences of the README, `docs/troubleshooting.md` and `docs/platforms.md` that say nobody has done it;
- the new forms on Windows and macOS: the Windows job's list extended, which is a workflow change, or a person's test of a candidate there;
- a format 2 package between two physical computers;
- the curated notes, with the line on the stalled answer (TD-94, §HX), and the generated notes' template in `release-policy.sh`, which still names email and ntfy only;
- after the publication the README's edits and the site's update, which takes over `ss21` (D87).
TD-79, TD-91 and TD-92 are open as before, and TD-79 keeps its stop rule; TD-96, TD-97 and TD-98 are new. None of them was found to block a release here; whether TD-97 is corrected before one is the maintainer's choice.

**Owed** [V]: this pull request's checks, merge, post-merge CI and cleanup, to the next record (§IC) and not in a pull request of their own. The release readiness starts only after Microsoft 365 Copilot's review and with its own approval.

**What stays uncertain** [I]: whether people understand the two ways to say "email", `outputTo: Email` and the switch, is for the maintainer's test of a candidate. The guides were checked against the code and by runs, not by a reader who did not write them, and no screen reader read `ss23`'s form.

**The text moved from the core** (each block as it stood at `78cb9f9`, unchanged):

- **The top: Last verified; `../../current-state.md`** (line 5; 237 bytes, SHA-256 `d285edb78dcc010d1abdf44d42845638fc6506b7c7a7b595089bf9ff78c1684b`):
  > Last verified: 2026-12-17 UTC (after `v0.7.1`'s PR 5, the notification settings in Export, Import and Beam, §IA; earlier ones: §HZ back to §DE; former text: §IA). Update this file in the same pull request as any change it describes.
- **Repository: `master`; `../../current-state.md`** (line 9; 948 bytes, SHA-256 `9182d078ece171058888f603697f928846b6411d268d17b6e0b7faa30e007ae8`):
  > - `master` is `v0.7.0`'s source commit `d3a5d87` (tree `6b2ce4db…`; PR #266's merge) plus its publication's records (§HQ), a GUI test's correction (TD-93, §HR), the README's publication-time edits (§HS), the site's update (§HT), `v0.7.1`'s decisions and plan (§HU) and its first product change, the shared notification infrastructure (§HV), unreleased, which changes nothing a user can see. After it a web test's correction (TD-95, §HW) and the first change a user can meet, unreleased too: an ntfy server that stalls in its answer no longer holds a notification past `timeoutSeconds` (TD-94, §HX). Then Pushover in the shared library, `outputTo: Notifications` and email's own switch (D203, §HY), and their settings and test in the interactive console, the desktop GUI and the web UI (D204, §HZ), and Export, Import and Beam for them by the settings package's format 2 (D205, §IA), unreleased too. Former text: §HY, §HZ, then §IA.
- **Repository: the validation baseline; `../../current-state.md`** (line 12; 384 bytes, SHA-256 `a754a61cffde78a79d051ef7b0618a2477218bb5eb30a09154da5ce78b111252`):
  > - The .NET validation baseline since §IA: 8,826 tests (6,821 unit, 975 GUI, 1,030 web; inside `.github/test-network/run-contained.sh` 50 skipped: 30 Windows-only, twenty that run only in an isolated network namespace), 0 errors and 43 warnings at 43 sites (32 identities), 1,034 release-policy cases and 113 documentation-policy tests (in CI 112 and one skipped). Former text: §IA.
- **§Changes on `master` since `v0.7.0`: the merges; `../../current-state.md`** (line 40; 156 bytes, SHA-256 `d2801d02180b0ba581374b034e92cbf5fa25ce3061438b88147be3bf6376d067`):
  > PR #276's merge and its post-merge CI #636, which passed, are recorded in §IA; PR #277's merge is owed to the next record. The earlier ones: §GF to §HZ.
- **§Changes on `master` since `v0.7.0`: the README and the site; `../../current-state.md`** (line 41; 571 bytes, SHA-256 `bf7d7977a911c22d2f03694cfb625ec3a807bbdcdb6e894172932960be7f9fe5`):
  > README and site (D87): the README names the published `v0.7.0` (§HS); the guides and `ss22` describe its desktop-managed web interface (§HL). `site/` names `v0.7.0` too, in its four places, and says that the desktop app can run the web UI, on this computer only unless its user chooses otherwise, beside the web UI on its own (§HT); its merge deployed it (D87), and the live site was checked against it, file by file (§HU). The guides in `docs/` and the examples page name no version but a published one as an example (PS-17, §GD), still `0.6.1`. Former text: §HU.
- **Roadmap position: `v0.7.1`; `../../current-state.md`** (line 75; 904 bytes, SHA-256 `641a206fe6fae89997a540e8c32bfd1174436d0febda4c93aaee38b81b509086`):
  > - **`v0.7.1`, the shared notification infrastructure and Pushover, is next** (D202, 2026-12-16, §HU; `v0.7.1-plan.md`): one small shared infrastructure for email, ntfy and Pushover, the only new provider; `outputTo: Notifications`; `Pushover.yaml`; the existing credential rules; every interface and the container; Export, Import and Beam by a versioned format. Six pull requests in order, each with its own approval; PR 1 (PR #271, §HU) is the decisions and the plan; PR 2 (PR #272, §HV) the shared infrastructure; PR 3 (PR #275, §HY, D203) Pushover in the library and the unattended monitoring; PR 4 (PR #276, §HZ, D204) the three interfaces that edit settings; PR 5 (PR #277, §IA, D205) Export, Import and Beam. Not made: the user documentation, the examples and the final integration validation (PR 6). No candidate comes from a `master` between them. Former text: §HV, §HY, §HZ, then §IA.
- **Roadmap position: authorized now, not authorized and what is next; `../../current-state.md`** (lines 76 to 78; 1,752 bytes, SHA-256 `83527cc2601d05d255b0d619aa9c3a9f29103543817c8b7db7e348853cd73e5a`):
  > - Authorized now (the maintainer's approval, by the instruction of 2026-12-17 UTC, after Microsoft 365 Copilot's review and acceptance of PR #276): `v0.7.1`'s PR 5, the portability of the notification settings in Export, Import and Beam, its tests and its records (D205, §IA), its pull request and its merge; then stop for Microsoft 365 Copilot's review.
  >   Not authorized and not begun: `v0.7.1`'s PR 6, its release readiness, a further change of the settings transfer, of its format or of Beam, another provider, any other product code, a rerun, another dispatch, publication recovery, a replaced asset, a moved or recreated tag, a candidate, another version, a change of published notes, a workflow change, a site change, a manual Pages run, a deployment's recovery, a DNS, Cloudflare or Pages setting, a change of the container, of `campertron-unraid`, its template or the listing, a resubmission, contact with Community Applications, a forum post, a hosted setting or ruleset, installer work, any later version's work and an announcement. Former lines: §IA.
  > - Next: Microsoft 365 Copilot's review of PR 5's report; then, with the maintainer's own approval, PR 6, the user documentation, the examples and the final integration validation (`v0.7.1-plan.md` §What PR 3 leaves for PR 4 and PR 5). Before a release also the Windows and macOS check of §Open risks. If wanted, each with its own approval: the guides' two example versions and TD-91's and TD-92's corrections. What follows `v0.7.1` is §Roadmap boundaries' (D202); nothing later is pulled forward. The public announcement stays deferred (no version assigned, D169). Later, with its own approval: the containment for `release.yml`'s verify job, if wanted (D153 (6)). Former lines: §IA.
- **Open risks: Pushover and the notification settings; `../../current-state.md`** (line 124; 340 bytes, SHA-256 `c5c58c8b5a5115f9a08b0670d1f11b851ed7ba1e94f55d9b5550f7cfe2e54b7b`):
  > - **Pushover and the notification settings (§HY to §IA), unreleased:** only its stand-ins were asked, on Linux x64; its service, a real account's limits and a real message were never tried, and can't be before a candidate. The interfaces met headless windows, a headless browser and scripted terminals only. Former text: §HZ, then §IA.
- **Open risks: TD-79; `../../current-state.md`** (line 137; 246 bytes, SHA-256 `d2249fc214d37ab83370b16674ce42a6ebf20deafb815f1344b3e96a14c3483b`):
  > - **TD-79 (D165, §FI):** the containment's check can meet a build's worker node that is still ending (once in 60 local builds); open, accepted; an occurrence in required CI stops progress, never rerun unchanged. The audit ran on Linux x64 only.
- **Roadmap boundaries: `v0.7.1`; `../../current-state.md`** (line 149; 478 bytes, SHA-256 `7e10096921baa7bf783e63213f9413c137464f23fae6bbaf7c947f0895750d18`):
  >   `v0.7.1` Shared notification infrastructure and Pushover (D202, 2026-12-16, §HU; `v0.7.1-plan.md`): email, ntfy and Pushover, the only new provider, on one small shared infrastructure, in every interface, the container, Export, Import and Beam. Its decisions and plan (§HU), its shared infrastructure (§HV), Pushover's library part (§HY), the interfaces (§HZ) and the settings transfer (§IA) are made; its documentation is not. Former text: §HV, §HY, §HZ, then §IA.
- **The authority map: `v0.7.1`; `../../README.md`, the router** (line 43; 493 bytes, SHA-256 `099d8e17531b7e66fa995fe2e205b2088273b7bf1ca46397c57a36d8fc037cb0`):
  > | `v0.7.1`, the shared notification infrastructure and Pushover (D202 to D205; PR 1, its decisions and plan; PR 2, the shared infrastructure; PR 3, Pushover in the library; PR 4, the interfaces; PR 5, Export, Import and Beam): the approved decisions, the scope, the provider selection's rules, the credentials, the interfaces, the transfer format's extension, the tests, the six pull requests, the risks, the points settled; its evidence: records §HU, §HV, §HX to §IA | `v0.7.1-plan.md` |
- **The router's maintenance: the next labels; `../../README.md`, the router** (line 84; 462 bytes, SHA-256 `145583ba360160c4d227ea6cae3433adfbf2b5c1cfcf4879a575e34c97d936a0`):
  > - New records take the next free label: decisions D206, technical debt TD-96, open questions #69, validation records §IB, §IC and so on (in `history/validation/ia_v0.7.1.md`, started when `hq_v0.7.0.md` neared its size recommendation; each file is listed in `history/README.md` §Validation record index; a record is historical once written), engineering rules ER-56 (add its line to `CLAUDE.md` §Invariant index and to the routing table, `task-routing.md`).
