# Current state

Authority: **the only current authority** for the repository and release state, the changes since the latest release, the roadmap position, the work authorized now, the deferred `v0.1.1` requirements, release blockers, open risks and roadmap boundaries. Where another document disagrees on one of these, this file applies and the other document is stale.

Last verified: 2026-12-05 UTC (after PR #215's completion and `v0.5.0`'s PR 3, D173, §FQ; earlier ones: §FP back to §DE; former text: §FQ). Update this file in the same pull request as any change it describes.

## Repository

- `master` is `v0.4.0`'s source commit `5b501fe` (tree `a945701c…`; the merge of PR #211, D168's documentation) plus the documentation after its publication, the site's update for it and `v0.5.0`'s work so far (§Changes on `master` since `v0.4.0`). Former text: §FO.
  Its account of `v0.4.0`'s work since `v0.3.0` and this bullet's former text, with their pointers, moved unchanged to `history/validation/fk_v0.4.0.md` §FM; what changed for users is in the curated notes (`.github/release-notes/v0.4.0.md`).
  The Dockerfile's base is the ASP.NET Core runtime image with port 8790 (D85); `global.json` and the embedded database are unchanged since `v0.2.0`.
- The .NET validation baseline since §FQ: 6,668 tests (5,031 unit, 807 GUI, 830 web; inside `.github/test-network/run-contained.sh` 34 skipped: 30 Windows-only, four that run only in an isolated network namespace), 0 errors and 46 warnings at 46 sites (35 identities), 941 release-policy cases and 109 documentation-policy tests (in CI 108 and one skipped). Former text: §FQ.
  The earlier baselines this list kept moved unchanged: from the `v0.2.0` release run to D111 to `history/validation/cz_v0.3.0.md` §CZ, from D112 to phase 7 to `history/validation/dj_v0.4.0.md` §DP, §DQ and §DR, phase 7a's to phase 12's to `history/validation/ds_v0.4.0.md` §DS to §DX.
  The numbers are in `build-and-test.md` §Current validation baseline, and the per-area checks in its §Recommended verification after changes.

## Latest release

- **`v0.4.0`, Latest and immutable:** the fifth stable version, published 2026-12-05 13:48:58 UTC (D114 to D168's `v0.4.0` work; §FM in `history/validation/fk_v0.4.0.md`).
- Tag `v0.4.0`: annotated, unsigned, object `e10f7a4ab0bfd51e704573657265748923567d48` ("Campertron 0.4.0"), on commit `5b501fefc2034246df3c53c0d1c34416a358330f` (tree `a945701cc865eec35c7de2540d62d6c700a06519`), the merge of PR #211; created locally and pushed alone, once.
- Release run #210 (47525616394): 30/30 jobs, attempt 1, no rerun. Before it: the candidate, Release dry run #208 (47389731069) on `bf41abc`, which the maintainer tested personally and accepted (D168; PR #211 after it changed documents and tests only), and the pre-tag dry run #209 (47521919409) on the release's commit.
- GitHub release 470360623: immutable, Latest, not a draft, `prerelease: false`; 17 assets (16 archives and `SHA256SUMS.txt`), each with its attestation; body 19,100 bytes, SHA-256 `50dd7cdc17809bbb69ff8f650a6b5e451c5c88b70c83a43012791b7be6625000`.
- GHCR `ghcr.io/shaunanthonyhathaway/campertronconsole`: `0.4.0`, `0.4` and `latest` at `sha256:265561475fba9bf6e3dd93a8e0ac29a75e52f3a3f718e8c5cfd5b813e356a397` (`0.4` created, `latest` moved forward from `0.3.0`'s image, D59); `0.3.0` and `0.3` unchanged at `sha256:6979c57e…`, `0.2.0` and `0.2` at `721d9e60…`, `0.1` and `0.1.1` at `f8e16a40…`, `0.1.0` at `38039d81…`.
- The earlier releases, `v0.1.0-beta.4` to `v0.3.0`, are immutable and no longer Latest (`history/README.md` §Release index); `v0.3.0` is release 458769465 (tag object `5133b631…` on `a357009`, body `a714dabc…`, §DE). This section's former text: §FM.
- Published release notes, release bodies, assets and tags are immutable historical records. `v0.4.0` is final, like `v0.1.x`, `v0.2.0` and `v0.3.0`: its tag, release, body, assets, attestations and GHCR tag `0.4.0` are never changed, and a fix is a new version. Never rewrite them, including `.github/release-notes/v0.1.0-preview.2.md`, `v0.1.0.md`, `v0.1.1.md`, `v0.2.0.md`, `v0.3.0.md` and `v0.4.0.md`, unless a separately approved recovery action explicitly requires it.

## Changes on `master` since `v0.4.0`

The changes between `v0.3.0` and `v0.4.0`: `history/validation/fk_v0.4.0.md` §FM (the list this section kept until the publication, with its paragraphs, moved unchanged).
- **`v0.4.0`'s post-publication records, the README's publication-time edits and the roadmap after `v0.4.0`** (D169; documents and tests only): PR #212 (`60a987c`, merged as `8b9bca9`); §FM.
- **The site's update for the published `v0.4.0`** (D170; `site/`, tests and records; no product code or workflow): PR #213 (`b85fe77`, merged as `331df33`); §FN. Its merge deployed the site through `pages.yml` (Pages run #3) and the live site was checked against the merged tree: §FO.
- **`v0.5.0`'s PR 1: the characterization tests, the search clock's seam and the output-equivalence harness** (D171; a seam in the library, tests and records; no intended change of behavior): PR #214 (`e5b05b5`, merged as `855eae9`); §FO.
- **`v0.5.0`'s PR 2: bounded monitoring requests** (D172; V050-D1, V050-D2: a monitoring's check on the manual search's bounded fetch, a check completing with months not checked, a missing, empty or blank `campgroundID` skipped; the library, tests and records; no workflow, project or user-facing document): PR #215 (`1a56a84`, merged as `e15e1ba`); §FP.
- **`v0.5.0`'s PR 3: configuration and date normalization** (D173; V050-D6, V050-D7: a `consecutiveDays` that is missing or below 1 searched as 1, one reader of a written date with exactly `yyyy-MM-dd` read without the culture and the culture's reading kept as the compatibility fallback; the library, tests, records and two user documents; no workflow, project or site change): PR #216; §FQ.

Each merge is recorded by the pull request after it, in the record after that pull request's own: PR #215's in §FQ; PR #216's is owed to the next record. Former text: §FQ.
README and site (D87): the README and the guides in `docs/` describe the published `v0.4.0` (`v0.4.0-documentation.md`; since §FM the README's note names it the current release and its Docker command the published tag, RL11). Since D170 (§FN) `site/` describes it too, with the README's current screenshots, and names it the current release; Pages run #3 published it (§FO). Since D173 (§FQ) `docs/searches.md` and the examples page also say what `master` does with a date written `yyyy-MM-dd` and with a `consecutiveDays` that is missing or below 1, ahead of `v0.5.0`'s release (the instruction's; `site/` says nothing of either and is unchanged). Former text: §FQ.

Website sync (D87): PR 14 (PR #151, §DF) met its obligations (§CR as §CZ and §DE amend it), and D170's update (PR #213, §FN) meets `v0.4.0`'s; this line's former text: §FN.
Kept: unpromoted until the public announcement (no version assigned, D169), no version named but the current published release's (D170's exception to D87's version-free rule), contact through GitHub Issues, the non-affiliation (the README's words, "not affiliated with or endorsed by Recreation.gov"). The image's description label, which described the headless monitoring only, was corrected by the readiness audit (D165, §FI). Former text: §FN.

## Changes on `master` since `v0.3.0`

Until `v0.4.0`'s publication: this section's list moved unchanged to `history/validation/fk_v0.4.0.md` §FM on 2026-12-05.

## Roadmap position

- Steps 1 to 8 are complete (`history/decision-log.md` §Roadmap; `history/roadmap-and-status.md`).
- **Step 9, the AI-context consolidation, is complete** (closed on 2026-11-18 by the maintainer's decision, PR #92; `history/README.md` §Planned phases). This bullet's account of its phases and the history of the checker's warnings moved unchanged to `history/validation/dz_v0.4.0.md` §EC on 2026-11-28; how the checker runs in CI is `.github/docs-policy/README.md` §In CI.
- Step 9's pull requests: Phase 1 (PR #84), Phase 2 (PR #86), Phase 3 (PR #87), Phase 4 (PR #88) and Phase 5 (PR #89), its follow-up (PR #90) and CI integration (PR #91), and the closure (PR #92); their records are in `history/validation/ba_v0.1.1.md` §BI (the changes between `v0.1.0` and `v0.1.1`) and `history/README.md`.
- **Phase 6 is optional and deferred:** stronger live enforcement, such as a Claude Code hook or deny rule for real user-data paths. It has not begun and is not rejected; it stays available, with its own approval. This line's former text: §FF.
- **Step 10, `v0.1.1`, is complete** (published 2026-11-18; §BI; TD-56, TD-57 and TD-58 resolved). Former text: §EE.
- **`v0.2.0` (2026-11-22, §BV), `v0.3.0` (2026-11-25, §DE) and `v0.4.0` (2026-12-05, §FM) are published, and the campertron.com landing page (D76) is COMPLETE** (§BZ; served from `site/` on `master` by `pages.yml`, D78: a merged change to `site/**` is a publication). Former texts: `eh_v0.4.0.md` §EH, `eu_v0.4.0.md` §EU, §FF, then §FM.
- **`v0.4.0` is published** (2026-12-05, §FM; D114 to D168): application parity and settings mobility (`v0.4.0-plan.md`, `v0.4.0-capability-matrix.md`); its readiness audit (`v0.4.0-readiness.md`) and candidate plan (`v0.4.0-candidate-testing.md`) carry their final dispositions. The reviewed tag was pushed once; Release run #210 passed its 30 jobs at attempt 1 and published release 470360623, Latest, and GHCR's `0.4.0`, `0.4` and `latest`; no rerun, second dispatch, recovery or manual publication.
  This section's bullets of `v0.4.0`'s phases, from the Phase 0 audit to candidate #208, and the authorization and next steps before this one moved unchanged to `history/validation/fk_v0.4.0.md` §FM.
- **Kept from `v0.4.0`'s phases:** open question #65 is answered and corrected (D162, §FF; D118's handling).
  The Windows job's class list names neither the shared controller's and orchestration's tests nor the interactive console's library tests but phase 17's (`test-coverage.md` §Platforms lists them): their native Windows run waits for a separately approved workflow pull request. Since D137 (§EI) the job runs phase 17's `InteractiveTransferTests` and `TransferFlowTests` natively. Former text: §FC.
  `--transfer-selftest` stays an internal exact-match release-validation command: not in `--help`, not a user workflow, not in the interactive console. `Email.yaml`'s 0644 on Linux stays TD-49's. The PT1 folder stays until its cleanup is approved. The console's six pseudo-terminal tests stay Linux-only. TD-79 stays open with its stop rule (`v0.4.0-readiness.md`). Former text: §FM.
- **The roadmap after `v0.4.0` is D169's** (Microsoft 365 Copilot's instruction of 2026-12-05; §Roadmap boundaries, `roadmap-plans.md`): `v0.5.0`, Search Correctness and Efficiency, is in work. Its audit is accepted, its decisions are taken and its scope is locked (D171, `v0.5.0-plan.md`: no `V050-BLOCKER`, five pull requests); PR 1 and PR 2 are complete (§FO, §FP, §FQ), PR 3 is this state's (D173, §FQ), PR 4 and PR 5 are not begun. Former text: §FQ.
- Authorized now (Microsoft 365 Copilot's instruction of 2026-12-05, after accepting PR 2's report): `v0.5.0`'s PR 3 only, PR #216 (D173, §FQ: a `consecutiveDays` that is missing or below 1 searched as 1, V050-D6; a date written `yyyy-MM-dd` read without the culture first, the culture's reading the compatibility fallback, V050-D7; §FQ with PR #215's completion, the records and two user documents' sentences), its checks, merge, post-merge check and cleanup; then stop for Microsoft 365 Copilot's review of its report. A manual dispatch, a rerun, a deployment's recovery, Cloudflare or DNS, an announcement, a site change, `v0.5.0`'s PR 4 and PR 5, the deferred V050-D3 to V050-D5, one time captured for a run (D171 (6)), `v0.6.0`'s work, a candidate, another tag, a change of the release or of GHCR are not authorized and not begun. Former lines: §FQ.
- Next: `v0.5.0`'s PR 4 (local search-processing efficiency), only after that review and with its own approval, then PR 5 likewise (`v0.5.0-plan.md`); nothing for `v0.4.0` unless a site correction is needed, with its own approval; the public announcement stays deferred (no version assigned, D169). Later, each with its own approval: Beam's step in the image's smoke test (D154 (9)); the containment for `release.yml`'s verify job, if wanted (D153 (6)). Former lines: §FQ.
  Each also needs its own approval: any DNS record or Cloudflare setting, a change of the `github-pages` environment or of Pages' settings, any other repository setting, a site change (its merge publishes it; D87), any dispatch or rerun, tags, releases, GHCR, rulesets and hosted settings, any workflow change, a release candidate, any change of the icon's approved design (ER-41), step 9's Phase 6, other notification providers and TD-60's split.

## The `v0.4.0` release

Published on 2026-12-05 13:48:58 UTC by Release run #210 (§FM in `history/validation/fk_v0.4.0.md`): its identities are in §Latest release; its tag, run, release, assets, attestations, image and the verification after the publication in §FM; the readiness audit's and the candidate plan's final dispositions in `v0.4.0-readiness.md` §After the audit and `v0.4.0-candidate-testing.md`.

## The `v0.3.0` release

Published on 2026-11-25 (§DE). This section's text moved unchanged to `history/validation/dz_v0.4.0.md` §EA on 2026-11-28 (this line's former text: §FH).

## The `v0.2.0` release

Published on 2026-11-22 (§BV). This section's text moved unchanged to `history/validation/ds_v0.4.0.md` §DY on 2026-11-27 (this line's former text: §FH).

## Deferred `v0.1.1` requirements

The IDs are permanent. The design decisions the maintainer approved on 2026-11-18, after the investigation (`history/validation/ba_v0.1.1.md` §BA), are recorded under each requirement. Phase A implemented V011-2 (D60), Phase B V011-1 (D61, refined by D62) and Phase C V011-3 (D63); Phase D brought the README and its screenshots up to date (§BF), the curated notes (§BG) and the readiness check (§BH) followed, and all three requirements were released in `v0.1.1` (§BI). The text under each heading moved unchanged to `history/validation/dz_v0.4.0.md` §EC on 2026-11-28, for the always-loaded core's headroom; the IDs, headings, status and V011-3's decided wording stay here.

### V011-1 Settings > System > Refresh database
Released in `v0.1.1` (§BI): implemented by Phase B (D61, refined by D62; `business-rules-gui.md` §25 and §26). Its text (the context, the approved design of 2026-11-18 and what was implemented) moved unchanged to `history/validation/dz_v0.4.0.md` §EC on 2026-11-28.

### V011-2 Settings > System > View current configuration
Released in `v0.1.1` (§BI): implemented by Phase A (PR #94, D60; `business-rules-gui.md` §24). Its text (the context, the approved design of 2026-11-18 and what was implemented) moved unchanged to `history/validation/dz_v0.4.0.md` §EC on 2026-11-28.

### V011-3 Coordinated correction of the autoRun and "startup" terminology
**The wording is decided** (the maintainer, 2026-11-18; implemented by Phase C, D63): the canonical term for a search with `autoRun: true` is "Enabled (autoRun)", and its negative is "Not enabled" (instead of "Disabled"). Explanations are specific to their context, following the verified behavior below; no single sentence is forced across the GUI, the interactive console's Search and Email mode. The implementation settles the exact sentences.

Released in `v0.1.1` (§BI): implemented by Phase C (D63, §BE) and Phase D (§BF). The rest of its text (the requirement, the verified behavior the wording describes, the known locations and what was implemented) moved unchanged to `history/validation/dz_v0.4.0.md` §EC on 2026-11-28; the decided wording above stays here.

## Release blockers

- No release is being prepared: `v0.4.0` is published (§FM). No technical-debt item blocks a release; TD-79 stays open with its stop rule (an occurrence in required CI stops progress, never rerun unchanged). The blockers `v0.4.0` resolved before its candidate and tag (TD-65, TD-66, TD-69 to TD-71, TD-73, PT3's findings, the rejected and stopped candidates) and this section's former text moved unchanged to §FM.

## Open risks

- **The new notification paths met only stand-ins:** loopback stand-ins only, then the maintainer's personal tests of 2026-11-22 (§BV). Its full account moved unchanged to `history/validation/en_v0.4.0.md` §EQ. This line's former text: §FL.
- **TD-49, unresolved:** `Email.yaml` can keep the SMTP password in plain text (a password file or `CAMPERTRON_EMAIL_PASSWORD` keeps it out, D66), `Ntfy.yaml` keeps ntfy's topic, and the README's container recipe makes the settings folder writable by every local user; the choice is the maintainer's (#10, #27, #45). Accepted for `v0.4.0` (D162). Its full account: `eu_v0.4.0.md` §EU; this line's former text: §FF.
- **The monitoring lock's platforms (open question #49):** run on Linux and natively in CI's Windows job. On macOS .NET takes the same advisory lock as on Linux, with another error number; not run. Its full account moved unchanged to `history/validation/eu_v0.4.0.md` §EU.
- **Web mode (D92 to D110; open questions #50 to #52):** HTTP only, for a trusted network or HTTPS through a reverse proxy; run on Linux and in headless Chrome only. Its full account moved unchanged to `history/validation/en_v0.4.0.md` §EP. Its later text: `eu_v0.4.0.md` §EU; this line's: §FL.
- **Seen on Linux only** (the full text: §FL; earlier accounts: §EM, §EN, §EO, §ER, §FK): the desktop GUI's and the interactive console's own workflows (no macOS window or terminal, no screen reader), the re-arming, the no-argument Search, D166's start and D167's order; on Windows a person used only Beam, in all three interfaces.
- **Beam (D143 to D154; §EO to §EW):** the core, listener, sender and flow all three applications use ran on Linux x64, natively on Windows x64 and as the self-test on every release target; between two computers a person used it only with Linux and Windows (§FL); the rest: `v0.4.0-beam.md` §Residual risks. Its former text: §FF, then §FL.
- **CI #461's hang (D155, §EX):** a web test once made no progress for ten minutes; no cause proven, none claimed; watchdogs now keep evidence. This line's former text: §FL.
- **D160, D161 and phases 23c to 25 (§FD to §FH):** Linux x64 only; no person has read a stay's words, the six save-error sentences or the new guides yet; TD-77 and TD-78 open; the site's update is D170's (§FN; deployed, §FO). The full text: §FK; this line's former text: §FO.
- **`v0.5.0`'s findings until their pull requests (D171, `v0.5.0-plan.md`):** a run that crosses midnight judges by the clock at each moment (SA-07; no time is captured, D171 (6) open). PR 2 (D172, §FP) corrected SA-01 to SA-03 and SA-12, PR 3 (D173, §FQ) SA-06 and the approved part of SA-08. Former text: §FQ.
- **The effective nights and the date reader (D173, §FQ):** synthetic input on Linux x64 only; the cultures tried are en-US, de-DE, en-GB, ja-JP, th-TH, fa-IR, ar-SA and the invariant culture, and no wider culture support is claimed. A date in a spelling that does not begin with a year and a hyphen is still read with the computer's culture, differently from country to country (the validation warns). Nights a monitoring recorded as notified without showing them, before D173, stay recorded until they re-arm.
- **The monitoring's bounded requests (D172, §FP):** synthetic answers in memory and on loopback only, Linux x64 only; what recreation.gov sends for a failing month, a 429 or a block is not known from them. A check whose months fail is bounded but can take minutes (each such month up to three 30-second timeouts and two 30-second waits), and says so at every check; HTTP 429 ends the monitoring as the block page does (the console: its error, 5-minute wait and exit code 1). TD-82: the former loop stays in the library for tests only.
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
- **Timing checks and PT1's automation:** no open risk of their own (their bullets: `eh_v0.4.0.md` §EH); an unrelated failure is a stop for the maintainer's approval of a rerun. This line's former text: §FL.

## Roadmap boundaries

- The roadmap after `v0.2.0` (D76, 2026-11-22), as D169 (2026-12-05) orders it after `v0.4.0`; each item starts only with its own approval, and previous releases stay as they are:
  a campertron.com landing page after `v0.2.0`, live but not promoted, with no app version (**COMPLETE**, published on 2026-11-23 UTC, §CA: §Roadmap position); `v0.3.0` a self-hosted web UI in the browser with the unified app icon (**PUBLISHED** on 2026-11-25, §DE: §Roadmap position); these two items' former text, with the icon's addition and the maintainer's description of `v0.3.0` of 2026-11-22, moved unchanged to `history/validation/dz_v0.4.0.md` §EC on 2026-11-28;
  `v0.4.0` application parity and settings mobility (D114, the maintainer's approval of 2026-11-25; it extends D76's Beam settings and D95): **PUBLISHED** on 2026-12-05, immutable and verified (§FM); Export and Import and Beam in all three applications (`v0.4.0-capability-matrix.md`). Former text: §EU, then §FM.
  `v0.5.0` Search Correctness and Efficiency (D76, D169): a thorough inspection of the search results' accuracy and efficiency; in work, its scope locked by D171 (`v0.5.0-plan.md`). Former text: §FO.
  `v0.6.0` Parity Sync (D169; `roadmap-plans.md`): practical parity of the console, the desktop GUI, the web UI and the shared services, each capability reachable and its shared defaults, persistence, words and checks alike, not a forced visual identity; the classic console without arguments stays distinct where approved.
  `v0.7.0` Desktop-managed Web interface (D144's plan, placed by D169; `roadmap-plans.md`): an optional desktop GUI action that starts and manages the local web UI, on this computer only by default, the explicit `--web` start kept.
  `v0.8.0` Installer and distribution foundations (D93, the maintainer's approval of 2026-11-22; `v0.7.0`'s until D169): a console-based installer for `CampertronConsole` and a single-file Avalonia installer for `CampertronGUI`, after a read-only investigation (its scope: D93's record); since D129 its installer offers "Automatically check for Campertron updates", unchecked on a fresh installation with nothing remembered (`roadmap-plans.md`).
  `v0.9.0` Operational resilience (D103, the maintainer's decision of 2026-11-24; `v0.8.0`'s until D169): backup and restore, operational health, diagnostics, an event history, a preflight and polish. After it, with no version of its own: the Unraid Community Applications milestone (its template, testing, submission and availability).
  `v0.10.0` Stabilization and formal 1.0 readiness (D103; `v0.9.0`'s until D169): contracts, upgrade and rollback, endurance, a compatibility matrix, the final security, usability and accessibility audits and a formal `v1.0` readiness audit. `v1.0.0` the stable milestone: its blockers resolved and its publication.
  The public announcement has no version assigned (D169): it may come with a release after `v1.0.0`, its version chosen from the evidence then, and until it the site stays unpromoted (D87) and names no version but the current published release's (D170); D93's and D103's timings of it no longer apply. This line's former text: §FN. Nothing of D103 is started. After `v1.0.0`, tentative (D129, `roadmap-plans.md`): `v1.1.0` calendar and date selection (ConsoleCalendarGenerator after its verified 2.0, else that part in `v1.2.0`), `v1.2.0` Updates and Distribution Management (checks only with consent).
  Other notification providers (generic webhooks, Gotify, Apprise, Discord, Telegram, Pushover and others; `v0.6.0`'s until D169): no version assigned (D169). Later, with no version assigned (D79): a built-in HTTPS server, several users, an installable web app (the desktop GUI's guided path is `v0.4.0`'s since D114). This list's former text: §EX, then §FM.
- No third preview (no `preview.3`); no website work beyond the landing page above and its updates under the Website sync rule (D87: unpromoted until the public announcement, no version named but the current published release's, D170; a site update for unreleased features merged only after that release). Former text: §FN.
- Campsite providers beyond Recreation.gov: after `v0.1.0`, separately authorized, with no version assigned.
- Signing and notarization are not planned for the versions up to `v0.7.0` (the README says the programs are not code-signed or notarized); `v0.8.0`'s installer investigation looks at Windows and macOS code signing and its costs (D93; `v0.7.0`'s until D169), and decides nothing by itself.
- Standalone single-file packaging is not planned (the archives are self-contained, not single-file or trimmed; D17).
