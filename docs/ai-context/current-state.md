# Current state

Authority: **the only current authority** for the repository and release state, the changes since the latest release, the roadmap position, the work authorized now, the deferred `v0.1.1` requirements, release blockers, open risks and roadmap boundaries. Where another document disagrees on one of these, this file applies and the other document is stale.

Last verified: 2026-12-08 UTC (after `v0.6.0`'s publication by Release run #236 at its attempt 2 and its records, §GG; earlier ones: §GF back to §DE; former text: §GG). Update this file in the same pull request as any change it describes.

## Repository

- `master` is `v0.6.0`'s source commit `6384b21` (tree `477e8c68…`; the merge of PR #232, D186's records and notes) plus the records after its publication (§Changes on `master` since `v0.6.0`). Former text: §FY, §GA to §GD, then §GG.
  Its account of `v0.6.0`'s work since `v0.5.0` and this bullet's former text, with their pointers, moved unchanged to `history/validation/gc_v0.6.0.md` §GG; what changed for users is in the curated notes (`.github/release-notes/v0.6.0.md`).
  The Dockerfile's base is the ASP.NET Core runtime image with port 8790 (D85); `global.json` and the embedded database are unchanged since `v0.2.0`.
- The .NET validation baseline since §GG: 7,088 tests (5,351 unit, 873 GUI, 864 web; inside `.github/test-network/run-contained.sh` 34 skipped: 30 Windows-only, four that run only in an isolated network namespace), 0 errors and 43 warnings at 43 sites (32 identities), 941 release-policy cases and 109 documentation-policy tests (in CI 108 and one skipped). Former text: §GG.
  The numbers are in `build-and-test.md` §Current validation baseline, and the per-area checks in its §Recommended verification after changes.

## Latest release

- **`v0.6.0`, Latest and immutable:** the seventh stable version, published 2026-12-08 23:17:55 UTC (D180 to D186's `v0.6.0` work, Parity Sync; §GG in `history/validation/gc_v0.6.0.md`).
- Tag `v0.6.0`: annotated, unsigned, object `977474d17a5f20369d145517d90e351f92ff966f` ("Campertron 0.6.0"), on commit `6384b218df6708f349a3fbeb58f7e8acf59684bf` (tree `477e8c68d062d8f23c0a0b8fc26c7d90f9695a85`), the merge of PR #232; created locally and pushed alone, once.
- Release run #236 (48177454681): attempt 1 published nothing, its native osx-arm64 smoke test never given a hosted runner; attempt 2, the maintainer's approved failed-job rerun, ran it and the publication: 30/30 jobs. Before it: candidate #234 (Release dry run 48116028351 on `456a23f`, D186) and the pre-tag dry run #235 (48151191452, success at its attempt 3) on the release's commit.
- GitHub release 474459389: immutable, Latest, not a draft, `prerelease: false`; 17 assets (16 archives and `SHA256SUMS.txt`), each with its attestation; body 13,490 bytes, SHA-256 `ae86ecf48123bed66cd71b4d1f485e67fd7845cedb331bc152d363e54e4728cb`.
- GHCR `ghcr.io/shaunanthonyhathaway/campertronconsole`: `0.6.0`, `0.6` and `latest` at `sha256:5d5dcad211729a990763395a4be3d97fdff3de055fdc3cdf02de4da255e94b58` (D59); `0.5.0` and `0.5` unchanged at `sha256:bd97611a3d33dd7b152e58b2ddbb128c8980ddb4352b482c5743a5965b8efeab`, the older versions' tags too (their digests: §GG). Former text: §GG.
- The earlier releases, `v0.1.0-beta.4` to `v0.5.0`, are immutable and no longer Latest (`history/README.md` §Release index); `v0.5.0` is release 471572897 (tag object `9bad1e75…` on `5945913`, body `7f479764…`, §FY). This section's former text: §GG.
- Published release notes, release bodies, assets and tags are immutable historical records. `v0.6.0` is final, like `v0.1.x` to `v0.5.0`: its tag, release, body, assets, attestations and GHCR tag `0.6.0` are never changed, and a fix is a new version. Never rewrite them, including `.github/release-notes/v0.1.0-preview.2.md`, `v0.1.0.md`, `v0.1.1.md`, `v0.2.0.md`, `v0.3.0.md`, `v0.4.0.md`, `v0.5.0.md` and `v0.6.0.md`, unless a separately approved recovery action explicitly requires it.

## Changes on `master` since `v0.6.0`

The changes between `v0.5.0` and `v0.6.0`: `history/validation/gc_v0.6.0.md` §GG (the list this section kept until the publication, with its paragraphs, moved unchanged).
- **`v0.6.0`'s publication records** (no decision; documents and tests only; no product, README, workflow or site change): PR #233; §GG.

Each merge is recorded by the pull request after it, in the record after that pull request's own: PR #232's in §GG; PR #233's is owed to the next record. The earlier ones: §GF, §GG.
README and site (D87): the README still names `v0.5.0` as the current release (its note and its Docker command's tag, RV17, §FY), and its screenshot `ss18` shows a sentence `v0.6.0`'s PR 3 changed; its publication-time edits for `v0.6.0` are owed, with their own approval. `site/` still names `v0.5.0` (§FZ; Pages run #4, §GA); its update for `v0.6.0` is owed after them, with its own approval, and its merge publishes it (D170). Since PR 4 (PS-17, §GD) the guides in `docs/` and the examples page name no version. Former text: §GG.

Website sync (D87): PR 14 (PR #151, §DF) met its obligations (§CR as §CZ and §DE amend it), D170's update (PR #213, §FN) met `v0.4.0`'s and PR #226 (§FZ) `v0.5.0`'s; `v0.6.0`'s is owed. Former text: §GG.
Kept: unpromoted until the public announcement (no version assigned, D169), no version named but the current published release's (D170's exception to D87's version-free rule), contact through GitHub Issues, the non-affiliation (the README's words, "not affiliated with or endorsed by Recreation.gov"). Former text: §FZ.

## Changes on `master` since `v0.5.0`

Until `v0.6.0`'s publication: this section's list moved unchanged to `history/validation/gc_v0.6.0.md` §GG on 2026-12-08.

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
- **`v0.2.0` (2026-11-22, §BV), `v0.3.0` (2026-11-25, §DE), `v0.4.0` (2026-12-05, §FM), `v0.5.0` (2026-12-06, §FY) and `v0.6.0` (2026-12-08, §GG) are published, and the campertron.com landing page (D76) is COMPLETE** (§BZ; served from `site/` on `master` by `pages.yml`, D78: a merged change to `site/**` is a publication). Former texts: `eh_v0.4.0.md` §EH, `eu_v0.4.0.md` §EU, §FF, §FM, §FY, then §GG.
- **`v0.4.0` is published** (2026-12-05, §FM; D114 to D168): application parity and settings mobility (`v0.4.0-plan.md`, `v0.4.0-capability-matrix.md`, `v0.4.0-readiness.md`, `v0.4.0-candidate-testing.md`); Release run #210 published release 470360623. Former text: §FM, §GC, then §GD.
- **Kept from `v0.4.0`'s phases:** open question #65 is answered and corrected (D162, §FF; D118's handling).
  The Windows job's class list names neither the shared controller's and orchestration's tests nor the interactive console's library tests but phase 17's (`test-coverage.md` §Platforms lists them): their native Windows run waits for a separately approved workflow pull request. Since D137 (§EI) the job runs phase 17's `InteractiveTransferTests` and `TransferFlowTests` natively. Former text: §FC.
  `--transfer-selftest` stays an internal exact-match release-validation command: not in `--help`, not a user workflow, not in the interactive console. `Email.yaml`'s 0644 on Linux stays TD-49's. The PT1 folder stays until its cleanup is approved. The console's six pseudo-terminal tests stay Linux-only. TD-79 stays open with its stop rule (`v0.4.0-readiness.md`). Former text: §FM.
- **The roadmap after `v0.4.0` is D169's** (Microsoft 365 Copilot's instruction of 2026-12-05; §Roadmap boundaries, `roadmap-plans.md`). Former text: §FY.
- **`v0.5.0` is published** (2026-12-06, §FY; D171 to D179): Search Correctness and Efficiency (`v0.5.0-plan.md`, `v0.5.0-readiness.md`, `v0.5.0-candidate-testing.md`); Release run #225 published release 471572897; its candidates and their acceptance: §Release blockers. Former text: §FY, §GC, then §GD.
- **`v0.6.0` is published** (2026-12-08, §GG; D180 to D186): Parity Sync (`v0.6.0-plan.md`, `v0.6.0-parity-record.md`, `v0.6.0-readiness.md`, `v0.6.0-candidate-testing.md`); Release run #236 published release 474459389 at its attempt 2, after its first attempt's native osx-arm64 smoke test was never given a hosted runner (nothing was published then). Its four pull requests, its candidate and its notes: §GA to §GF. Former text: §GG.
- Authorized now (the maintainer's instruction of 2026-12-08, after Release run #236's attempt 1): `v0.6.0`'s publication recovery by sequential failed-job reruns of Release run #236 until the first success (one used, attempt 2), its verification and this records pull request with its checks, merge, post-merge check and cleanup (§GG); then stop.
  A dispatch, a further rerun, a workflow change, a tag, a release, an asset, GHCR or a package's change by hand, the README's publication-time edits, a site or Pages update, the Unraid milestone's work or submission, Cloudflare or DNS, a hosted setting and an announcement are not authorized and not begun. Former lines: §GG.
- Next: Microsoft 365 Copilot's review of this pull request's report. Then, each with its own approval and in `v0.6.0-candidate-testing.md`'s order: the README's publication-time edits, then the site's update (D87, D170). Then the Unraid Community Applications milestone (D184): it starts only once `v0.6.0`'s records and the README's edits are complete and the site's update is done or explicitly deferred. The public announcement stays deferred (no version assigned, D169). Later, each with its own approval: Beam's step in the image's smoke test (D154 (9)); the containment for `release.yml`'s verify job, if wanted (D153 (6)). Former lines: §GG.
  Each also needs its own approval: any DNS record or Cloudflare setting, a change of the `github-pages` environment or of Pages' settings, any other repository setting, a site change (its merge publishes it; D87), any dispatch or rerun, tags, releases, GHCR, rulesets and hosted settings, any workflow change, a release candidate, the Unraid milestone's start, submission and publication (D184), any change of the icon's approved design (ER-41), step 9's Phase 6, other notification providers and TD-60's split.

## The `v0.6.0` release

Published on 2026-12-08 23:17:55 UTC by Release run #236 at its attempt 2 (§GG in `history/validation/gc_v0.6.0.md`): its identities are in §Latest release; its tag, run, recovery, release, assets, attestations, image and the verification after the publication in §GG; the readiness assessment and the candidate plan, with their final dispositions, in `v0.6.0-readiness.md` and `v0.6.0-candidate-testing.md`.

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

- No release blocker is open: `v0.6.0` is published (§GG). Its candidate #234 (D185, §GE) passed the maintainer's personal tests and was accepted (D186, §GF), not waived; D179's waiver was for candidate #223 only: a later candidate needs the maintainer's personal tests unless they are waived again, explicitly and for it. The pre-tag dry run #235 and the tag's Release run #236 each waited for a hosted macOS arm64 runner, an infrastructure failure and no defect, completed by approved failed-job reruns (§GG). TD-79 stays open with its stop rule (§Open risks). The blockers `v0.5.0` and `v0.4.0` resolved: §FY, §FM; this section's former text: §GG.

## Open risks

- **The new notification paths met only stand-ins:** loopback stand-ins only, then the maintainer's personal tests of 2026-11-22 (§BV). Its full account moved unchanged to `history/validation/en_v0.4.0.md` §EQ. This line's former text: §FL.
- **TD-49, unresolved:** `Email.yaml` can keep the SMTP password in plain text (a password file or `CAMPERTRON_EMAIL_PASSWORD` keeps it out, D66), `Ntfy.yaml` keeps ntfy's topic, and the README's container recipe makes the settings folder writable by every local user; the choice is the maintainer's (#10, #27, #45). Accepted for `v0.4.0` (D162). Its full account: `eu_v0.4.0.md` §EU; this line's former text: §FF.
- **The monitoring lock's platforms (open question #49):** run on Linux and natively in CI's Windows job. On macOS .NET takes the same advisory lock as on Linux, with another error number; not run. Its full account moved unchanged to `history/validation/eu_v0.4.0.md` §EU.
- **Web mode (D92 to D110; open questions #50 to #52):** HTTP only, for a trusted network or HTTPS through a reverse proxy; run on Linux and in headless Chrome only. Its full account moved unchanged to `history/validation/en_v0.4.0.md` §EP. Its later text: `eu_v0.4.0.md` §EU; this line's: §FL.
- **Seen on Linux only** (the full text: §FL; earlier accounts: §EM, §EN, §EO, §ER, §FK): the desktop GUI's and the interactive console's own workflows (no macOS window or terminal, no screen reader), the re-arming, the no-argument Search, D166's start and D167's order; on Windows a person used only Beam, in all three interfaces.
- **Beam (D143 to D154; §EO to §EW):** the core, listener, sender and flow all three applications use ran on Linux x64, natively on Windows x64 and as the self-test on every release target; between two computers a person used it only with Linux and Windows (§FL); the rest: `v0.4.0-beam.md` §Residual risks. Its former text: §FF, then §FL.
- **CI #461's hang (D155, §EX):** a web test once made no progress for ten minutes; no cause proven, none claimed; watchdogs now keep evidence. This line's former text: §FL.
- **D160, D161 and phases 23c to 25 (§FD to §FH):** Linux x64 only; no person has read a stay's words, the six save-error sentences or the new guides yet; TD-77 open (TD-78 resolved, §GC); the site's update is D170's (§FN; deployed, §FO). The full text: §FK; this line's former text: §FO, then §GC.
- **`v0.6.0` (D181 to D186, §GB to §GG; ER-52, ER-53):** corrected and checked on Linux x64 with synthetic input, the headless GUI platform (whose wide font leaves two long lines unjudged), headless Chrome at 320 pixels and scripted terminals; the published programs in the hosted smoke jobs and on Linux x64, against loopback stand-ins. No screen reader ran, and no real download ran at a start. PS-16's evidence is automated: no person used a keyboard, a narrow window or a small terminal for it; the maintainer's personal tests were the candidate's four required checks by hand, on Linux only (D186). The restart waits for Beam until the user ends it, the paused monitoring with it. The interactive console now refuses a padded ntfy server or topic as the other interfaces do. Its lists of campgrounds are chosen by number (`docs/console.md`, D186). Until the README's publication-time edits its screenshot `ss18` shows a sentence PR 3 changed. Former text: §GG.
- **Hosted macOS arm64 runners (§GG):** the native osx-arm64 smoke test, which a publication needs, was never given a runner three times on 2026-12-08 (Release dry run #235's attempts 1 and 2, Release run #236's attempt 1; earlier #106 and #115, §CO); only the maintainer's approved failed-job reruns completed it. A tag run's artifacts last 7 days.
- **`v0.5.0`'s changes (D171 to D179; §FP to §FX):** synthetic input and loopback stand-ins on Linux x64 only (dates under eight cultures; the search's local work in a Debug build on one machine: no supported size is stated and no timing promised); no person has read the new warnings in a real window or saved and run a new search with its person and day ahead, and no person ran candidate #223's checklist (CV01 to CV24, D179). A run that crosses midnight judges by the clock at each moment (SA-07; no time is captured, D171 (6) open). A date not beginning with a year and a hyphen is read with the computer's culture. A check whose months fail is bounded but can take minutes; HTTP 429 ends the monitoring. Campsites the campground data lacks are counted and said, still not shown (TD-50, #15 open). TD-54 (the cache's cross-process race) stays open; TD-82 is resolved (D175): the former loop is removed. Their full accounts: §GC, §GG; these lines' former text: §GG.
- **TD-79 (D165, §FI):** the containment's check can meet a build's worker node that is still ending (once in 60 local builds); open, accepted; an occurrence in required CI stops progress, never rerun unchanged. The audit ran on Linux x64 only.
- **The settings-transfer package (D133, D135; §EE, §EG):** in-memory packages and temporary folders only; linux-arm only emulated (QEMU user mode, Ubuntu 26.04's armhf OpenSSL), win-x86 only on 64-bit Windows and no GUI archive's process. Its full account: §ER; this line's former text: §FE.
- **The settings-transfer apply (D134, §EF):** temporary folders on Linux x64 and Windows x64 only; nothing of it ran on macOS or Windows Arm64; a killed process leaves each file complete, old or new, and nothing repairs it (no journal, D132). Its full account: §EQ; this line's former text: §FE.
- **`v0.4.0`'s phases 18 to 19a: the desktop GUI's Export and Import (D138, §EJ), the web UI's (D139, §EK), the handler's one identity (D140, §EL), PT2 (§EM), the console's dual navigation (D141, §EM) and the terminal at a signal's end (D142, §EN):** Linux only (PT2 on Linux x64), no reverse proxy tried; TD-72 is corrected (D142); a Windows console's close, logoff or shutdown neither changed nor tested. Their full accounts: §ER, §FL; these lines' former text: §GF.
- **The console's Export and Import (D136, §EH):** its unit tests ran on Linux and, since D137 (§EI), natively on Windows x64; the real console on Linux pseudo-terminals only; a Windows console's close during an apply can be cut as a kill (ER-47). Its full account: §EQ; this line's former text: §FE.
- **Open question #43, the refresh's free space:** the refresh checks no free space before it starts; the measured peak (§BD) is in the guides (`docs/troubleshooting.md`). An accepted known limitation; a check is the maintainer's product decision. Former text: §FF, then §FH.
- **The tests and the network (§ET to §EV, §FC):** TD-74 to TD-76 are resolved; what remains is §EV's, Linux only. Its full account: `eu_v0.4.0.md` §EV; this line's former text: §FC, §FF, §FH, then §FL.

## Roadmap boundaries

- The roadmap after `v0.2.0` (D76, 2026-11-22), as D169 (2026-12-05) orders it after `v0.4.0` and D184 (2026-12-08) places the Unraid milestone; each item starts only with its own approval, and previous releases stay as they are:
  a campertron.com landing page after `v0.2.0`, live but not promoted, with no app version (**COMPLETE**, published on 2026-11-23 UTC, §CA: §Roadmap position); `v0.3.0` a self-hosted web UI in the browser with the unified app icon (**PUBLISHED** on 2026-11-25, §DE: §Roadmap position); these two items' former text, with the icon's addition and the maintainer's description of `v0.3.0` of 2026-11-22, moved unchanged to `history/validation/dz_v0.4.0.md` §EC on 2026-11-28;
  `v0.4.0` application parity and settings mobility (D114, the maintainer's approval of 2026-11-25; it extends D76's Beam settings and D95): **PUBLISHED** on 2026-12-05, immutable and verified (§FM); Export and Import and Beam in all three applications (`v0.4.0-capability-matrix.md`). Former text: §EU, then §FM.
  `v0.5.0` Search Correctness and Efficiency (D76, D169): a thorough inspection of the search results' accuracy and efficiency: **PUBLISHED** on 2026-12-06, immutable and verified (§FY); its scope was locked by D171 (`v0.5.0-plan.md`). Former text: §FY.
  `v0.6.0` Parity Sync (D169, D180; `roadmap-plans.md`, `v0.6.0-plan.md`): practical parity of the console, the desktop GUI, the web UI and the shared services: **PUBLISHED** on 2026-12-08, immutable and verified (§GG); its scope was locked by D180. Former text: §GG.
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
