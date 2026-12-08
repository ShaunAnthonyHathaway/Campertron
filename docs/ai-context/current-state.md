# Current state

Authority: **the only current authority** for the repository and release state, the changes since the latest release, the roadmap position, the work authorized now, the deferred `v0.1.1` requirements, release blockers, open risks and roadmap boundaries. Where another document disagrees on one of these, this file applies and the other document is stale.

Last verified: 2026-12-08 UTC (after PR #229's completion and `v0.6.0`'s PR 4 before its merge, §GD; earlier ones: §GC back to §DE; former text: §GD). Update this file in the same pull request as any change it describes.

## Repository

- `master` is `v0.5.0`'s source commit `5945913` (tree `c060740f…`; the merge of PR #224, D179's records and notes) plus the documents and the site's update after its publication and `v0.6.0`'s four pull requests (§Changes on `master` since `v0.5.0`). Former text: §FY, §GA to §GC, then §GD.
  Its account of `v0.5.0`'s work since `v0.4.0` and this bullet's former text, with their pointers, moved unchanged to `history/validation/fv_v0.5.0.md` §FY; what changed for users is in the curated notes (`.github/release-notes/v0.5.0.md`).
  The Dockerfile's base is the ASP.NET Core runtime image with port 8790 (D85); `global.json` and the embedded database are unchanged since `v0.2.0`.
- The .NET validation baseline since §GD: 7,084 tests (5,347 unit, 873 GUI, 864 web; inside `.github/test-network/run-contained.sh` 34 skipped: 30 Windows-only, four that run only in an isolated network namespace), 0 errors and 43 warnings at 43 sites (32 identities), 941 release-policy cases and 109 documentation-policy tests (in CI 108 and one skipped). Former text: §GD.
  The numbers are in `build-and-test.md` §Current validation baseline, and the per-area checks in its §Recommended verification after changes.

## Latest release

- **`v0.5.0`, Latest and immutable:** the sixth stable version, published 2026-12-06 22:00:04 UTC (D171 to D179's `v0.5.0` work; §FY in `history/validation/fv_v0.5.0.md`).
- Tag `v0.5.0`: annotated, unsigned, object `9bad1e75dda1418681f51726eecd5993272d8d80` ("Campertron 0.5.0"), on commit `59459130ccaba12d5a2fa706d8ed4b12224b85d2` (tree `c060740f87354b61c21061546b02450be0a0fca5`), the merge of PR #224; created locally and pushed alone, once.
- Release run #225 (47705752767): 30/30 jobs, attempt 1, no rerun. Before it: candidate #223 (Release dry run 47684581687 on `818b4d4`, accepted by D179's one-time waiver) and the pre-tag dry run #224 (47700404208) on the release's commit. Former text: §GC.
- GitHub release 471572897: immutable, Latest, not a draft, `prerelease: false`; 17 assets (16 archives and `SHA256SUMS.txt`), each with its attestation; body 12,878 bytes, SHA-256 `7f4797646a83da376c1a3739be9c2983c77a2a506bda15c989486bc682d04f90`.
- GHCR `ghcr.io/shaunanthonyhathaway/campertronconsole`: `0.5.0`, `0.5` and `latest` at `sha256:bd97611a3d33dd7b152e58b2ddbb128c8980ddb4352b482c5743a5965b8efeab` (D59); `0.4.0` and `0.4` unchanged at `sha256:265561475fba9bf6e3dd93a8e0ac29a75e52f3a3f718e8c5cfd5b813e356a397`, the older versions' tags too (their digests: §FY). Former text: §GC.
- The earlier releases, `v0.1.0-beta.4` to `v0.4.0`, are immutable and no longer Latest (`history/README.md` §Release index); `v0.4.0` is release 470360623 (tag object `e10f7a4a…` on `5b501fe`, body `50dd7cdc…`, §FM). This section's former text: §FY.
- Published release notes, release bodies, assets and tags are immutable historical records. `v0.5.0` is final, like `v0.1.x` to `v0.4.0`: its tag, release, body, assets, attestations and GHCR tag `0.5.0` are never changed, and a fix is a new version. Never rewrite them, including `.github/release-notes/v0.1.0-preview.2.md`, `v0.1.0.md`, `v0.1.1.md`, `v0.2.0.md`, `v0.3.0.md`, `v0.4.0.md` and `v0.5.0.md`, unless a separately approved recovery action explicitly requires it.

## Changes on `master` since `v0.5.0`

The changes between `v0.4.0` and `v0.5.0`: `history/validation/fv_v0.5.0.md` §FY (the list this section kept until the publication, with its paragraphs, moved unchanged).
- **`v0.5.0`'s post-publication records and the README's publication-time edits** (no decision; documents and tests only; no product, workflow or site change): PR #225 (`9bcf515`, merged as `9031ba0`); §FY.
- **The site's update for the published `v0.5.0`** (D170; `site/index.html`, tests and records; no product code or workflow): PR #226 (`2d65fec`, merged as `3aea8cd`); §FZ. Its merge deployed the site through `pages.yml` (Pages run #4), and the live site matched the merged tree (§GA).
- **`v0.6.0`'s PR 1: the audit accepted and the scope locked (D180), the characterization and the cross-interface foundation** (tests and records only; no product code, workflow or site change): PR #227 (`533416b`, merged as `ac00254`); §GA.
- **`v0.6.0`'s PR 2: monitoring and lifecycle parity** (D181; PS-01's behavior, PS-02, PS-03 and PS-05; product code, tests and records; no workflow or site change): PR #228 (`31a3f6b`, merged as `3624418`); §GB.
- **`v0.6.0`'s PR 3: settings, wording and interactive-console parity** (D182; PS-04, PS-06, PS-08, PS-09, PS-11, PS-14 and PS-01's words, TD-87's three host tests; product code, tests and records; no workflow or site change): PR #229 (`1e851de`, merged as `d57cedd`); §GC.
- **`v0.6.0`'s PR 4: the final parity evidence, the documents and the readiness assessment** (D183, D184; PS-16's evidence with two small corrections it proved, PS-17's corrections, the parity record, the notes' draft, the candidate's plan and the roadmap's order; product code (three files), tests and records; no workflow or site change): PR #230; §GD.

Each merge is recorded by the pull request after it, in the record after that pull request's own: PR #227's in §GB; PR #228's in §GC; PR #229's in §GD; PR #230's is owed to the next record. The earlier ones and this line's former text: §GD.
README and site (D87): the README names the published `v0.5.0` as the current release (RV17, §FY: its note and its Docker command's tag). Since §FZ `site/` names it the current release too, in the hero's current-release line and the download buttons, which lead to its release page beside the Releases page (D170); Pages run #4 deployed it (§GA). Former text: §GD.
`v0.6.0`'s pull requests change the unreleased programs only. Since PR 4 (PS-17, §GD) the guides in `docs/` and the examples page describe the programs on `master` and name no version. The README's release note, Docker command and screenshots (`ss18` shows a sentence PR 3 changed) and the site still show the published `v0.5.0`; they change only with `v0.6.0`'s publication (the site after it, with its own approval, D87). Former text: §GD.

Website sync (D87): PR 14 (PR #151, §DF) met its obligations (§CR as §CZ and §DE amend it), D170's update (PR #213, §FN) met `v0.4.0`'s, and PR #226 (§FZ) meets `v0.5.0`'s (RF05, RV17). Former text: §FZ.
Kept: unpromoted until the public announcement (no version assigned, D169), no version named but the current published release's (D170's exception to D87's version-free rule), contact through GitHub Issues, the non-affiliation (the README's words, "not affiliated with or endorsed by Recreation.gov"). Former text: §FZ.

## Changes on `master` since `v0.4.0`

Until `v0.5.0`'s publication: this section's list moved unchanged to `history/validation/fv_v0.5.0.md` §FY on 2026-12-06.

## Changes on `master` since `v0.3.0`

Until `v0.4.0`'s publication: this section's list moved unchanged to `history/validation/fk_v0.4.0.md` §FM on 2026-12-05.

## Roadmap position

- Steps 1 to 8 are complete (`history/decision-log.md` §Roadmap; `history/roadmap-and-status.md`).
- **Step 9, the AI-context consolidation, is complete** (closed on 2026-11-18 by the maintainer's decision, PR #92; `history/README.md` §Planned phases). This bullet's account of its phases and the history of the checker's warnings moved unchanged to `history/validation/dz_v0.4.0.md` §EC on 2026-11-28; how the checker runs in CI is `.github/docs-policy/README.md` §In CI.
- Step 9's pull requests: Phase 1 (PR #84), Phase 2 (PR #86), Phase 3 (PR #87), Phase 4 (PR #88) and Phase 5 (PR #89), its follow-up (PR #90) and CI integration (PR #91), and the closure (PR #92); their records are in `history/validation/ba_v0.1.1.md` §BI (the changes between `v0.1.0` and `v0.1.1`) and `history/README.md`.
- **Phase 6 is optional and deferred:** stronger live enforcement, such as a Claude Code hook or deny rule for real user-data paths. It has not begun and is not rejected; it stays available, with its own approval. This line's former text: §FF.
- **Step 10, `v0.1.1`, is complete** (published 2026-11-18; §BI; TD-56, TD-57 and TD-58 resolved). Former text: §EE.
- **`v0.2.0` (2026-11-22, §BV), `v0.3.0` (2026-11-25, §DE), `v0.4.0` (2026-12-05, §FM) and `v0.5.0` (2026-12-06, §FY) are published, and the campertron.com landing page (D76) is COMPLETE** (§BZ; served from `site/` on `master` by `pages.yml`, D78: a merged change to `site/**` is a publication). Former texts: `eh_v0.4.0.md` §EH, `eu_v0.4.0.md` §EU, §FF, §FM, then §FY.
- **`v0.4.0` is published** (2026-12-05, §FM; D114 to D168): application parity and settings mobility (`v0.4.0-plan.md`, `v0.4.0-capability-matrix.md`, `v0.4.0-readiness.md`, `v0.4.0-candidate-testing.md`); Release run #210 published release 470360623. Former text: §FM, §GC, then §GD.
- **Kept from `v0.4.0`'s phases:** open question #65 is answered and corrected (D162, §FF; D118's handling).
  The Windows job's class list names neither the shared controller's and orchestration's tests nor the interactive console's library tests but phase 17's (`test-coverage.md` §Platforms lists them): their native Windows run waits for a separately approved workflow pull request. Since D137 (§EI) the job runs phase 17's `InteractiveTransferTests` and `TransferFlowTests` natively. Former text: §FC.
  `--transfer-selftest` stays an internal exact-match release-validation command: not in `--help`, not a user workflow, not in the interactive console. `Email.yaml`'s 0644 on Linux stays TD-49's. The PT1 folder stays until its cleanup is approved. The console's six pseudo-terminal tests stay Linux-only. TD-79 stays open with its stop rule (`v0.4.0-readiness.md`). Former text: §FM.
- **The roadmap after `v0.4.0` is D169's** (Microsoft 365 Copilot's instruction of 2026-12-05; §Roadmap boundaries, `roadmap-plans.md`). Former text: §FY.
- **`v0.5.0` is published** (2026-12-06, §FY; D171 to D179): Search Correctness and Efficiency (`v0.5.0-plan.md`, `v0.5.0-readiness.md`, `v0.5.0-candidate-testing.md`); Release run #225 published release 471572897; its candidates and their acceptance: §Release blockers. Former text: §FY, §GC, then §GD.
- **`v0.6.0` Parity Sync is in work** (D180, 2026-12-07; `v0.6.0-plan.md`): its read-only audit is accepted (PS-01 to PS-22, no `V060-BLOCKER`), D-A, D-B and D-C are answered, the scope is locked, and its four pull requests, each with its own approval, are done with PR 4. It is not released: no candidate, tag or release of it exists. Former text: §GD.
  PR 1 (PR #227, §GA) is tests and records only: it characterizes PS-01, PS-02, PS-03, PS-05, PS-08, PS-09 and PS-14 as they are and holds the interfaces' shared meaning in tests; no product behavior changed and no production seam was added.
  PR 2 (PR #228, D181, §GB; ER-52) corrects PS-02, PS-03 and PS-05 and keeps PS-01's behavior: the monitoring's warnings reach every host, the desktop GUI shows its start's automatic refresh, which never fails the start, and its restart waits for Beam.
  PR 3 (PR #229, D182, §GC; ER-53) corrects PS-04, PS-06, PS-08 (as D181 decided it), PS-09, PS-11 and PS-14 and makes PS-01's words true (`v0.6.0-plan.md` §What PR 3 changed); TD-78 is resolved with it.
  PR 4 (PR #230, D183, D184, §GD) adds PS-16's evidence (the keyboard, narrow windows and small terminals, by interface; two small defects it proved are corrected), PS-17's corrections, every finding's final disposition, the notes' draft, the candidate's plan and the readiness assessment (`v0.6.0-parity-record.md`, `v0.6.0-readiness.md`), and records the roadmap's order after `v0.6.0` (D184).
- Authorized now (Microsoft 365 Copilot's instruction of 2026-12-08, after its review and acceptance of PR 3's report): `v0.6.0`'s PR 4 only (D183, D184, §GD): §GD's record of PR #229's completion, the core's headroom, PS-16's evidence with the small corrections its tests prove, PS-17's corrections, the parity record, the notes' draft, the candidate's plan, the readiness assessment and the roadmap's order, their checks, merge, post-merge check and cleanup; then stop.
  A candidate, a workflow change, a manual dispatch, a rerun, a tag, a release, a publication, a deployment, a site update, the Unraid milestone's work or submission, Cloudflare or DNS, a hosted setting and an announcement are not authorized and not begun. Former lines: §GD.
- Next: PR #230's merge and post-merge check, then Microsoft 365 Copilot's review of its report. Then, each with its own approval and in `v0.6.0-candidate-testing.md`'s order: `v0.6.0`'s candidate, the maintainer's personal tests of it (required unless waived for that candidate, D179), its notes fragment, the pre-tag dry run, the tag and the publication; after `v0.6.0`, the Unraid Community Applications milestone (D184). The public announcement stays deferred (no version assigned, D169). Later, each with its own approval: Beam's step in the image's smoke test (D154 (9)); the containment for `release.yml`'s verify job, if wanted (D153 (6)). Former lines: §GD.
  Each also needs its own approval: any DNS record or Cloudflare setting, a change of the `github-pages` environment or of Pages' settings, any other repository setting, a site change (its merge publishes it; D87), any dispatch or rerun, tags, releases, GHCR, rulesets and hosted settings, any workflow change, a release candidate, the Unraid milestone's start, submission and publication (D184), any change of the icon's approved design (ER-41), step 9's Phase 6, other notification providers and TD-60's split.

## The `v0.5.0` release

Published on 2026-12-06 22:00:04 UTC by Release run #225 (§FY in `history/validation/fv_v0.5.0.md`): its identities are in §Latest release; its tag, run, release, assets, attestations, image and the verification after the publication in §FY; the readiness review's and the candidate plan's final dispositions in `v0.5.0-readiness.md` §After the review: candidate #217 and `v0.5.0-candidate-testing.md`.

## The `v0.4.0` release

Published on 2026-12-05 13:48:58 UTC by Release run #210 (§FM in `history/validation/fk_v0.4.0.md`): its identities are in §Latest release; its tag, run, release, assets, attestations, image and the verification after the publication in §FM; the readiness audit's and the candidate plan's final dispositions in `v0.4.0-readiness.md` §After the audit and `v0.4.0-candidate-testing.md`.

## The `v0.3.0` release

Published on 2026-11-25 (§DE). This section's text moved unchanged to `history/validation/dz_v0.4.0.md` §EA on 2026-11-28 (this line's former text: §FH).

## The `v0.2.0` release

Published on 2026-11-22 (§BV). This section's text moved unchanged to `history/validation/ds_v0.4.0.md` §DY on 2026-11-27 (this line's former text: §FH).

## Deferred `v0.1.1` requirements

The IDs are permanent. Phases A to C implemented V011-2 (D60), V011-1 (D61, refined by D62) and V011-3 (D63), and all three requirements were released in `v0.1.1` (§BI). The text under each heading moved unchanged to `history/validation/dz_v0.4.0.md` §EC on 2026-11-28; the IDs, headings, status and V011-3's decided wording stay here. Former text: §FX.

### V011-1 Settings > System > Refresh database
Released in `v0.1.1` (§BI): Phase B (D61, D62; `business-rules-gui.md` §25, §26). Its text: `history/validation/dz_v0.4.0.md` §EC; former text: §GC.

### V011-2 Settings > System > View current configuration
Released in `v0.1.1` (§BI): Phase A (PR #94, D60; `business-rules-gui.md` §24). Its text: `history/validation/dz_v0.4.0.md` §EC; former text: §GC.

### V011-3 Coordinated correction of the autoRun and "startup" terminology
**The wording is decided** (the maintainer, 2026-11-18; implemented by Phase C, D63): the canonical term for a search with `autoRun: true` is "Enabled (autoRun)", and its negative is "Not enabled" (instead of "Disabled"). Explanations are specific to their context, following the verified behavior below; no single sentence is forced across the GUI, the interactive console's Search and Email mode. The implementation settles the exact sentences.

Released in `v0.1.1` (§BI): implemented by Phase C (D63, §BE) and Phase D (§BF). The rest of its text (the requirement, the verified behavior the wording describes, the known locations and what was implemented) moved unchanged to `history/validation/dz_v0.4.0.md` §EC on 2026-11-28; the decided wording above stays here.

## Release blockers

- No release blocker is open: `v0.5.0` is published (§FY). Candidates #217 and #219 each failed the maintainer's personal test and are rejected (D177, D178), and Release dry run #221 failed and is no candidate (§FW); TD-84, TD-85 and TD-86 are resolved (§FV, §FW, §FX). Candidate #223 is accepted for release preparation without the personal tests, by the maintainer's one-time waiver (D179, §FX); no candidate blocker is open. The waiver was for #223 only: a later candidate needs the maintainer's personal tests unless they are waived again, explicitly and for it. TD-79 stays open with its stop rule (§Open risks). The blockers `v0.4.0` resolved moved unchanged to §FM; this section's former text: §FY.

## Open risks

- **The new notification paths met only stand-ins:** loopback stand-ins only, then the maintainer's personal tests of 2026-11-22 (§BV). Its full account moved unchanged to `history/validation/en_v0.4.0.md` §EQ. This line's former text: §FL.
- **TD-49, unresolved:** `Email.yaml` can keep the SMTP password in plain text (a password file or `CAMPERTRON_EMAIL_PASSWORD` keeps it out, D66), `Ntfy.yaml` keeps ntfy's topic, and the README's container recipe makes the settings folder writable by every local user; the choice is the maintainer's (#10, #27, #45). Accepted for `v0.4.0` (D162). Its full account: `eu_v0.4.0.md` §EU; this line's former text: §FF.
- **The monitoring lock's platforms (open question #49):** run on Linux and natively in CI's Windows job. On macOS .NET takes the same advisory lock as on Linux, with another error number; not run. Its full account moved unchanged to `history/validation/eu_v0.4.0.md` §EU.
- **Web mode (D92 to D110; open questions #50 to #52):** HTTP only, for a trusted network or HTTPS through a reverse proxy; run on Linux and in headless Chrome only. Its full account moved unchanged to `history/validation/en_v0.4.0.md` §EP. Its later text: `eu_v0.4.0.md` §EU; this line's: §FL.
- **Seen on Linux only** (the full text: §FL; earlier accounts: §EM, §EN, §EO, §ER, §FK): the desktop GUI's and the interactive console's own workflows (no macOS window or terminal, no screen reader), the re-arming, the no-argument Search, D166's start and D167's order; on Windows a person used only Beam, in all three interfaces.
- **Beam (D143 to D154; §EO to §EW):** the core, listener, sender and flow all three applications use ran on Linux x64, natively on Windows x64 and as the self-test on every release target; between two computers a person used it only with Linux and Windows (§FL); the rest: `v0.4.0-beam.md` §Residual risks. Its former text: §FF, then §FL.
- **CI #461's hang (D155, §EX):** a web test once made no progress for ten minutes; no cause proven, none claimed; watchdogs now keep evidence. This line's former text: §FL.
- **D160, D161 and phases 23c to 25 (§FD to §FH):** Linux x64 only; no person has read a stay's words, the six save-error sentences or the new guides yet; TD-77 open (TD-78 resolved, §GC); the site's update is D170's (§FN; deployed, §FO). The full text: §FK; this line's former text: §FO, then §GC.
- **`v0.6.0`'s PR 2 (D181, §GB; ER-52):** PS-02, PS-03 and PS-05 are corrected on Linux x64 with synthetic input, the headless GUI platform and headless Chrome only: no person or screen reader has met the start refresh, its notice, the waiting restart or the new warnings, and no real download ran at a start. The restart waits for Beam until the user ends it, the paused monitoring with it.
- **`v0.6.0`'s PR 3 (D182, §GC; ER-53):** PS-04, PS-06, PS-08, PS-09, PS-11, PS-14 and PS-01's words are corrected on Linux x64 with synthetic input, the headless GUI platform, headless Chrome and scripted terminals only: no person or screen reader has met the new sentences, the two variable lines or a paged list on a real terminal. The interactive console now refuses a padded ntfy server or topic as the other interfaces do. PR 4's findings are as characterized (§GA). Former text: §GC.
- **`v0.6.0`'s PR 4 (D183, §GD):** PS-16's evidence is automated, on Linux x64 only: scripted keys and one pseudo-terminal run for the console, the headless GUI platform (its font is about twice a usual one's width, so two long lines are not judged there) and headless Chrome at 320 pixels. No screen reader ran, and no person used a keyboard, a narrow window or a small terminal for it. Until the publication's edits the README's screenshot `ss18` shows a sentence PR 3 changed.
- **`v0.5.0`'s findings until their pull requests (D171, `v0.5.0-plan.md`):** a run that crosses midnight judges by the clock at each moment (SA-07; no time is captured, D171 (6) open); the others are corrected (§FP to §FS). Former text: §GC.
- **The search's local work (D174, §FR):** measured with synthetic campgrounds and search files in a Debug build on one Linux x64 machine; no supported size is stated and no timing promised. A missing or unreadable campsite file of the search cache fails only a search that needs it (a monitoring's check with one ends the monitoring as failed). A stop does not interrupt a monitoring's local work on a month; TD-54 (the cache's cross-process race) stays open. Its full account: §GC.
- **The campground-data warning (D175, §FS):** synthetic answers on Linux x64 only; how often recreation.gov names campsites the campground data lacks is not known. They are counted and said, still not shown (TD-50, #15 open); no person has read the sentence in a real window. Former text: §GC.
- **A new search's person and day ahead (D177, D178; §FU, §FV, §FX):** Linux x64 only; no person has saved and run a new search with them (D179). An existing file's `totalHumans` and `searchValue` are searched as written and nothing migrates them. Its full account: §GC.
- **Candidate #223 without the personal tests (D179, §FX):** no person ran its checklist (CV01 to CV24); its Windows x64 programs ran only in the hosted smoke jobs; no real recreation.gov answer, refresh, email or ntfy notification met it, and no person has read the new warnings in a real window. The notes claim no person's test.
- **The effective nights and the date reader (D173, §FQ):** synthetic input on Linux x64 with eight cultures only. A date in a spelling that does not begin with a year and a hyphen is still read with the computer's culture (the validation warns). Nights a monitoring recorded as notified without showing them, before D173, stay recorded until they re-arm. Its full account: §GC.
- **The monitoring's bounded requests (D172, §FP):** synthetic answers in memory and on loopback only, Linux x64 only. A check whose months fail is bounded but can take minutes, and says so at every check; HTTP 429 ends the monitoring as the block page does. TD-82 is resolved (D175): the former loop is removed. Its full account: §GC.
- **TD-79 (D165, §FI):** the containment's check can meet a build's worker node that is still ending (once in 60 local builds); open, accepted; an occurrence in required CI stops progress, never rerun unchanged. The audit ran on Linux x64 only.
- **The settings-transfer package (D133, D135; §EE, §EG):** in-memory packages and temporary folders only; linux-arm only emulated (QEMU user mode, Ubuntu 26.04's armhf OpenSSL), win-x86 only on 64-bit Windows and no GUI archive's process. Its full account: §ER; this line's former text: §FE.
- **The settings-transfer apply (D134, §EF):** temporary folders on Linux x64 and Windows x64 only; nothing of it ran on macOS or Windows Arm64; a killed process leaves each file complete, old or new, and nothing repairs it (no journal, D132). Its full account: §EQ; this line's former text: §FE.
- **The desktop GUI's Export and Import (D138, §EJ):** the headless GUI suites on Linux only. Its full account: §ER; this line's former text: §EY.
- **The web UI's Export and Import (D139, §EK):** the web suites on Linux only. Its full account: §ER; this line's former text: §EY.
- **The handler's one identity (D140, §EL):** Linux only, no reverse proxy tried. Its full account: §FL.
- **PT2 (§EM):** passed on Linux x64 only. Its full account moved unchanged to `history/validation/en_v0.4.0.md` §ER.
- **The console's dual navigation (D141, §EM):** Linux only; TD-72 is corrected (D142). Its full account: §ER; this line's former text: §EY.
- **The terminal at a signal's end (D142, §EN):** Linux only; a Windows console's close, logoff or shutdown neither changed nor tested. Its full account: §ER; this line's former text: §EY.
- **The console's Export and Import (D136, §EH):** its unit tests ran on Linux and, since D137 (§EI), natively on Windows x64; the real console on Linux pseudo-terminals only; a Windows console's close during an apply can be cut as a kill (ER-47). Its full account: §EQ; this line's former text: §FE.
- **Open question #43, the refresh's free space:** the refresh checks no free space before it starts; the measured peak (§BD) is in the guides (`docs/troubleshooting.md`). An accepted known limitation; a check is the maintainer's product decision. Former text: §FF, then §FH.
- **The tests and the network (§ET to §EV, §FC):** TD-74 to TD-76 are resolved; what remains is §EV's, Linux only. Its full account: `eu_v0.4.0.md` §EV; this line's former text: §FC, §FF, §FH, then §FL.

## Roadmap boundaries

- The roadmap after `v0.2.0` (D76, 2026-11-22), as D169 (2026-12-05) orders it after `v0.4.0` and D184 (2026-12-08) places the Unraid milestone; each item starts only with its own approval, and previous releases stay as they are:
  a campertron.com landing page after `v0.2.0`, live but not promoted, with no app version (**COMPLETE**, published on 2026-11-23 UTC, §CA: §Roadmap position); `v0.3.0` a self-hosted web UI in the browser with the unified app icon (**PUBLISHED** on 2026-11-25, §DE: §Roadmap position); these two items' former text, with the icon's addition and the maintainer's description of `v0.3.0` of 2026-11-22, moved unchanged to `history/validation/dz_v0.4.0.md` §EC on 2026-11-28;
  `v0.4.0` application parity and settings mobility (D114, the maintainer's approval of 2026-11-25; it extends D76's Beam settings and D95): **PUBLISHED** on 2026-12-05, immutable and verified (§FM); Export and Import and Beam in all three applications (`v0.4.0-capability-matrix.md`). Former text: §EU, then §FM.
  `v0.5.0` Search Correctness and Efficiency (D76, D169): a thorough inspection of the search results' accuracy and efficiency: **PUBLISHED** on 2026-12-06, immutable and verified (§FY); its scope was locked by D171 (`v0.5.0-plan.md`). Former text: §FY.
  `v0.6.0` Parity Sync (D169, D180; `roadmap-plans.md`, `v0.6.0-plan.md`): practical parity of the console, the desktop GUI, the web UI and the shared services, each capability reachable and its shared defaults, persistence, words and checks alike, not a forced visual identity; the classic console without arguments stays distinct where approved.
  The Unraid Community Applications milestone (D184, the maintainer's sequencing of 2026-12-08; `roadmap-plans.md`), with no version of its own, immediately after `v0.6.0` and before `v0.7.0`: listing and operating the existing Campertron container through Unraid Community Applications (an audit of the container and of the requirements, a template, tests of installation, configuration and persistence, networking, updates and normal operation, the submission). It is not begun; its exact scope and prerequisites are defined after `v0.6.0` is complete; its start, its submission and its publication each need their own approval; a container defect it finds gets the smallest product fix or a patch release, and nothing of `v0.7.0` to `v0.9.0` is pulled forward without evidence that it is a genuine prerequisite.
  `v0.7.0` Desktop-managed Web interface (D144's plan, placed by D169; `roadmap-plans.md`): an optional desktop GUI action that starts and manages the local web UI, on this computer only by default, the explicit `--web` start kept.
  `v0.8.0` Installer and distribution foundations (D93, the maintainer's approval of 2026-11-22; `v0.7.0`'s until D169): a console-based installer for `CampertronConsole` and a single-file Avalonia installer for `CampertronGUI`, after a read-only investigation (its scope: D93's record); since D129 its installer offers "Automatically check for Campertron updates", unchecked on a fresh installation with nothing remembered (`roadmap-plans.md`).
  `v0.9.0` Operational resilience (D103, the maintainer's decision of 2026-11-24; `v0.8.0`'s until D169): backup and restore, operational health, diagnostics, an event history, a preflight and polish. Until D184 the Unraid milestone came after it. Former text: §GD.
  `v0.10.0` Stabilization and formal 1.0 readiness (D103; `v0.9.0`'s until D169): contracts, upgrade and rollback, endurance, a compatibility matrix, the final security, usability and accessibility audits and a formal `v1.0` readiness audit. `v1.0.0` the stable milestone: its blockers resolved and its publication.
  The public announcement has no version assigned (D169): it may come with a release after `v1.0.0`, its version chosen from the evidence then, and until it the site stays unpromoted (D87) and names no version but the current published release's (D170); D93's and D103's timings of it no longer apply. This line's former text: §FN. Nothing of D103 is started. After `v1.0.0`, tentative (D129, `roadmap-plans.md`): `v1.1.0` calendar and date selection (ConsoleCalendarGenerator after its verified 2.0, else that part in `v1.2.0`), `v1.2.0` Updates and Distribution Management (checks only with consent).
  Other notification providers (generic webhooks, Gotify, Apprise, Discord, Telegram, Pushover and others; `v0.6.0`'s until D169): no version assigned (D169). Later, with no version assigned (D79): a built-in HTTPS server, several users, an installable web app (the desktop GUI's guided path is `v0.4.0`'s since D114). This list's former text: §EX, then §FM.
- No third preview (no `preview.3`); no website work beyond the landing page above and its updates under the Website sync rule (D87: unpromoted until the public announcement, no version named but the current published release's, D170; a site update for unreleased features merged only after that release). Former text: §FN.
- Campsite providers beyond Recreation.gov: after `v0.1.0`, separately authorized, with no version assigned.
- Signing and notarization are not planned for the versions up to `v0.7.0` (the README says the programs are not code-signed or notarized); `v0.8.0`'s installer investigation looks at Windows and macOS code signing and its costs (D93; `v0.7.0`'s until D169), and decides nothing by itself.
- Standalone single-file packaging is not planned (the archives are self-contained, not single-file or trimmed; D17).
