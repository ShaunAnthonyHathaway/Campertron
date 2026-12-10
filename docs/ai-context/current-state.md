# Current state

Authority: **the only current authority** for the repository and release state, the changes since the latest release, the roadmap position, the work authorized now, the deferred `v0.1.1` requirements, release blockers, open risks and roadmap boundaries. Where another document disagrees on one of these, this file applies and the other document is stale.

Last verified: 2026-12-10 UTC (after `v0.6.1`'s readiness pull request, §GP; earlier ones: §GO back to §DE; former text: §GP). Update this file in the same pull request as any change it describes.

## Repository

- `master` is `v0.6.0`'s source commit `6384b21` (tree `477e8c68…`; the merge of PR #232, D186's records and notes) plus the records, the README's edits and the site's update after its publication and `v0.6.1`'s two product changes, neither published: its library part (§GN) and its adapters, the image's `EXPOSE 8791` and the release smoke test's container Beam receive (§GO); its readiness pull request (§GP) changed no product file (§Changes on `master` since `v0.6.0`). Former text: §FY, §GA to §GD, §GG, §GH, §GJ, §GN, §GO, then §GP.
  Its account of `v0.6.0`'s work since `v0.5.0` and this bullet's former text, with their pointers, moved unchanged to `history/validation/gc_v0.6.0.md` §GG; what changed for users is in the curated notes (`.github/release-notes/v0.6.0.md`).
  The Dockerfile's base is the ASP.NET Core runtime image; it names the web UI's port 8790 (D85) and, since §GO, a container's Beam receive port 8791 (D188), and publishes neither; `global.json` and the embedded database are unchanged since `v0.2.0`.
- The .NET validation baseline since §GP: 7,523 tests (5,709 unit, 876 GUI, 938 web; inside `.github/test-network/run-contained.sh` 49 skipped: 30 Windows-only, nineteen that run only in an isolated network namespace), 0 errors and 43 warnings at 43 sites (32 identities), 958 release-policy cases and 109 documentation-policy tests (in CI 108 and one skipped). Former text: §GN, §GO, then §GP.
  The numbers are in `build-and-test.md` §Current validation baseline, and the per-area checks in its §Recommended verification after changes.

## Latest release

- **`v0.6.0`, Latest and immutable:** the seventh stable version, published 2026-12-08 23:17:55 UTC (D180 to D186's `v0.6.0` work, Parity Sync; §GG in `history/validation/gc_v0.6.0.md`).
- Tag `v0.6.0`: annotated, unsigned, object `977474d17a5f20369d145517d90e351f92ff966f` ("Campertron 0.6.0"), on commit `6384b218df6708f349a3fbeb58f7e8acf59684bf` (tree `477e8c68d062d8f23c0a0b8fc26c7d90f9695a85`), the merge of PR #232; created locally and pushed alone, once.
- Release run #236 (48177454681) published it at its attempt 2, the maintainer's approved failed-job rerun; its first attempt, the pre-tag dry run #235 and candidate #234: §GG. Former text: §GJ.
- GitHub release 474459389: immutable, Latest, not a draft, `prerelease: false`; 17 assets (16 archives and `SHA256SUMS.txt`), each with its attestation; body 13,490 bytes, SHA-256 `ae86ecf48123bed66cd71b4d1f485e67fd7845cedb331bc152d363e54e4728cb`.
- GHCR `ghcr.io/shaunanthonyhathaway/campertronconsole`: `0.6.0`, `0.6` and `latest` at `sha256:5d5dcad211729a990763395a4be3d97fdff3de055fdc3cdf02de4da255e94b58` (D59); `0.5.0` and `0.5` unchanged at `sha256:bd97611a3d33dd7b152e58b2ddbb128c8980ddb4352b482c5743a5965b8efeab`, the older versions' tags too (their digests: §GG). Former text: §GG.
- The earlier releases, `v0.1.0-beta.4` to `v0.5.0`, are immutable and no longer Latest (`history/README.md` §Release index); `v0.5.0` is release 471572897 (tag object `9bad1e75…` on `5945913`, body `7f479764…`, §FY). This section's former text: §GG.
- Published release notes, release bodies, assets and tags are immutable historical records. `v0.6.0` is final, like `v0.1.x` to `v0.5.0`: its tag, release, body, assets, attestations and GHCR tag `0.6.0` are never changed, and a fix is a new version. Never rewrite them, including `.github/release-notes/v0.1.0-preview.2.md`, `v0.1.0.md`, `v0.1.1.md`, `v0.2.0.md`, `v0.3.0.md`, `v0.4.0.md`, `v0.5.0.md` and `v0.6.0.md`, unless a separately approved recovery action explicitly requires it.

## Changes on `master` since `v0.6.0`

The changes between `v0.5.0` and `v0.6.0`: `history/validation/gc_v0.6.0.md` §GG (the list this section kept until the publication, with its paragraphs, moved unchanged).
- **`v0.6.0`'s publication records:** PR #233 (`c77db44`, merged as `9e8483a`); §GG.
- **`v0.6.0`'s README publication-time edits** (the screenshot `ss18` recaptured): PR #234 (`0234d7c`, merged as `88a5246`); §GH.
- **The site's update for `v0.6.0`:** PR #235 (`1e24921`, merged as `f1ba09c`); §GJ.
- **The Unraid Community Applications milestone's read-only audit and scope lock** (D187; `unraid-ca-plan.md`): PR #236 (`bfd43fd`, merged as `b53bd50`); §GL.
- **`v0.6.1`'s records and scope lock: container-aware Beam** (D188; `v0.6.1-plan.md`, ER-49 to ER-51 amended): PR #237 (`dbeda73`, merged as `4572250`); §GM.
- **`v0.6.1`'s library part: container-aware Beam receiving** (D188, no new decision; the library and its tests): PR #238 (`f6f2607`, merged as `8de768f`); §GN.
- **`v0.6.1`'s adapters, container metadata, documentation and release Beam smoke test** (D188, no new decision; the web UI's and the interactive console's container receive, `EXPOSE 8791`, the release smoke test's container Beam receive, the guides): PR #239 (`ac2571c`, merged as `5d9f96a`); §GO.
- **`v0.6.1`'s readiness** (D188, no new decision; the readiness assessment, the release notes' draft, the candidate plan, the contained validation of artifacts built locally and never uploaded, PR #239's completion, the core's headroom; documents and tests, and the web UI guide's two example ports; no product, Dockerfile, README, site, workflow, release-policy or template change): PR #240; §GP.

Each merge is recorded by the pull request after it, in the record after that pull request's own: PR #238's in §GO; PR #239's in §GP; PR #240's is owed to the next record. The earlier ones: §GF to §GN. What each pull request above changed and left unchanged, as this list said it until §GP: §GP.
README and site (D87): the README (§GH) and `site/` (§GJ; deployed and matched live, §GK) name the published `v0.6.0` as the current release, and the site's copy of `ss18` is the README's byte for byte; the guides in `docs/` and the examples page name no version but the published one two of them give as an example (PS-17, §GD). Website sync is met for every published release up to `v0.6.0` (PR #235, §GJ). Former text: §GG, §GH, §GJ, §GL, then §GO.
Kept: unpromoted until the public announcement (no version assigned, D169), no version named but the current published release's (D170's exception to D87's version-free rule), contact through GitHub Issues, the non-affiliation (the README's words, "not affiliated with or endorsed by Recreation.gov"). Former text: §FZ.

## Changes on `master` since `v0.5.0`

Until `v0.6.0`'s publication: this section's list moved unchanged to `history/validation/gc_v0.6.0.md` §GG on 2026-12-08.

## Changes on `master` since `v0.4.0`

Until `v0.5.0`'s publication: this section's list moved unchanged to `history/validation/fv_v0.5.0.md` §FY on 2026-12-06.

## Changes on `master` since `v0.3.0`

Until `v0.4.0`'s publication: this section's list moved unchanged to `history/validation/fk_v0.4.0.md` §FM on 2026-12-05.

## Roadmap position

- Steps 1 to 10 are complete: steps 1 to 8 (`history/decision-log.md` §Roadmap; `history/roadmap-and-status.md`); step 9, the AI-context consolidation (Phase 1 (PR #84), Phase 2 (PR #86), Phase 3 (PR #87), Phase 4 (PR #88) and Phase 5 (PR #89), its follow-up (PR #90) and CI integration (PR #91), closed on 2026-11-18 by PR #92; `history/README.md` §Planned phases; the checker in CI: `.github/docs-policy/README.md` §In CI); step 10, `v0.1.1` (published 2026-11-18, §BI). Former text: §EC, §EE, then §GO.
- **Phase 6 is optional and deferred:** stronger live enforcement, such as a Claude Code hook or deny rule for real user-data paths. It has not begun and is not rejected; it stays available, with its own approval. This line's former text: §FF.
- **`v0.2.0` (2026-11-22, §BV), `v0.3.0` (2026-11-25, §DE), `v0.4.0` (2026-12-05, §FM), `v0.5.0` (2026-12-06, §FY) and `v0.6.0` (2026-12-08, §GG) are published, and the campertron.com landing page (D76) is COMPLETE** (§BZ; served from `site/` on `master` by `pages.yml`, D78: a merged change to `site/**` is a publication). Former texts: `eh_v0.4.0.md` §EH, `eu_v0.4.0.md` §EU, §FF, §FM, §FY, §GG, then §GH (with `v0.4.0`'s and `v0.5.0`'s own bullets).
- **Kept from `v0.4.0`'s phases** (the full text: §GO): open question #65 answered and corrected (D162, §FF); the Windows job's class list without the shared controller's and orchestration's tests and the interactive console's library tests but phase 17's (`test-coverage.md` §Platforms; a separately approved workflow pull request); `--transfer-selftest` an internal exact-match release-validation command; `Email.yaml`'s 0644 on Linux TD-49's; the PT1 folder until its cleanup is approved; the console's six pseudo-terminal tests Linux-only; TD-79 open with its stop rule. Former text: §FC, §FM, then §GO.
- **The roadmap after `v0.4.0` is D169's** (Microsoft 365 Copilot's instruction of 2026-12-05; §Roadmap boundaries, `roadmap-plans.md`). Former text: §FY.
- **The Unraid Community Applications milestone is paused on a proven container Beam defect** (2026-12-09, §GM; D184, D187, D188; `unraid-ca-plan.md`): its template repository `ShaunAnthonyHathaway/campertron-unraid` exists (its `main` at `20b2584`), Phases A to C passed, and the portal's Validate and Scan passed twice, stopped at Review. The combined Phases D and E stopped cleanly: a bridge container's Beam receiver offers only a Docker-internal address, and the template publishes no Beam port. No Community Applications submission occurred; the template still has no Beam port.
  **`v0.6.1` is the active patch release** (D188; `v0.6.1-plan.md`): container-aware Beam. Only in a container a receiver binds a wildcard on the fixed container TCP port 8791 and shows an advertised address and host port, each per receive and never saved; a native wildcard stays refused; the template gains its "Beam receive port". Its library part (§GN) and its adapters, image metadata, guides and release smoke test (§GO) are merged: on `master` the web UI and the interactive console in a container receive through the published port, and the desktop GUI never enters that scope.
  **Its readiness is assessed** (§GP; `v0.6.1-readiness.md`): ready for a separately approved candidate dispatch, on the evidence of one Linux x64 computer: every release artifact built locally and never uploaded, and the image's receive through ports published on loopback only. None of it is published: no candidate exists, `v0.6.0` stays the latest release and keeps the defect, `campertron-unraid` is unchanged and has no Beam port, the private Unraid validation and Phases D and E are pending, and no Community Applications submission occurred. D187's "no product release" and "no Beam port" are superseded. Former text: §GM, §GN, §GO, then §GP.
- Authorized now (the maintainer's approval of 2026-12-10 UTC, after Microsoft 365 Copilot accepted PR #239): `v0.6.1`'s release-readiness preparation and final contained validation alone (the first part of `v0.6.1-plan.md` §The pull requests, in order: step 4), with its documents, tests, record §GP, checks, merge, post-merge check and cleanup; then stop before a candidate's dispatch.
  Not authorized and not begun: a candidate, a manual dispatch, a rerun, a tag, a release, a publication, a GHCR tag's move, a site change or deployment, the README's publication-time edits, a change of `campertron-unraid`, of the Unraid server, of the portal or of the GitHub App, Validate or Scan, a submission, a forum post, a hosted setting or ruleset, `v0.7.0` or later work and an announcement. Former lines: §GM, §GN, §GO, then §GP.
- Next: Microsoft 365 Copilot's review of this pull request's report, then the maintainer's separate approval of the candidate's dispatch, the one next step (`v0.6.1-candidate-testing.md` §The gates, in order: G2; after it the candidate's automated validation, the maintainer's personal tests, its acceptance, the notes' fragment, the pre-tag dry run, the tag, the publication and its verification); each is its own approval. `v0.7.0` stays next after the Unraid milestone completes, and nothing later is pulled forward. The public announcement stays deferred (no version assigned, D169). Later, with its own approval: the containment for `release.yml`'s verify job, if wanted (D153 (6)). Former lines: §GM, §GN, §GO, then §GP.
  Each also needs its own approval: any DNS record or Cloudflare setting, a change of the `github-pages` environment or of Pages' settings, any other repository setting, a site change (its merge publishes it; D87), any dispatch or rerun, tags, releases, GHCR, rulesets and hosted settings, any workflow change, a release candidate, each step of `v0.6.1`'s sequence (D188), each gate of the Unraid milestone, its submission and its publication (D184, D187), any change of the icon's approved design (ER-41), step 9's Phase 6, other notification providers and TD-60's split.

## The `v0.6.0` release

Published on 2026-12-08 23:17:55 UTC by Release run #236 at its attempt 2 (§GG in `history/validation/gc_v0.6.0.md`): its identities are in §Latest release; its tag, run, recovery, release, assets, attestations, image and the verification after the publication in §GG; the readiness assessment and the candidate plan, with their final dispositions, in `v0.6.0-readiness.md` and `v0.6.0-candidate-testing.md`.

## The `v0.5.0` release

Published on 2026-12-06 (§FY). This section's text moved unchanged to `history/validation/gc_v0.6.0.md` §GH on 2026-12-09.

## The `v0.4.0` release

Published on 2026-12-05 (§FM). This section's text moved unchanged to `history/validation/gc_v0.6.0.md` §GH on 2026-12-09.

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

- No release blocker is open: `v0.6.0` is published (§GG). Its candidate #234 (D185, §GE) passed the maintainer's personal tests and was accepted (D186, §GF), not waived; D179's waiver was for candidate #223 only: a later candidate needs the maintainer's personal tests unless they are waived again, explicitly and for it. TD-79 stays open with its stop rule (§Open risks). The blockers `v0.5.0` and `v0.4.0` resolved: §FY, §FM; this section's former text: §GG, then §GJ.

## Open risks

- **The new notification paths met only stand-ins:** loopback stand-ins only, then the maintainer's personal tests of 2026-11-22 (§BV). Its full account moved unchanged to `history/validation/en_v0.4.0.md` §EQ. This line's former text: §FL.
- **TD-49, unresolved:** `Email.yaml` can keep the SMTP password in plain text (a password file or `CAMPERTRON_EMAIL_PASSWORD` keeps it out, D66), `Ntfy.yaml` keeps ntfy's topic, and the README's container recipe makes the settings folder writable by every local user; the choice is the maintainer's (#10, #27, #45). Accepted for `v0.4.0` (D162). Its full account: `eu_v0.4.0.md` §EU; this line's former text: §FF.
- **The monitoring lock's platforms (open question #49):** run on Linux and natively in CI's Windows job. On macOS .NET takes the same advisory lock as on Linux, with another error number; not run. Its full account moved unchanged to `history/validation/eu_v0.4.0.md` §EU.
- **Web mode (D92 to D110; open questions #50 to #52):** HTTP only, for a trusted network or HTTPS through a reverse proxy; run on Linux and in headless Chrome only. Its full account moved unchanged to `history/validation/en_v0.4.0.md` §EP. Its later text: `eu_v0.4.0.md` §EU; this line's: §FL.
- **Seen on Linux only** (the full text: §FL; earlier accounts: §EM, §EN, §EO, §ER, §FK): the desktop GUI's and the interactive console's own workflows (no macOS window or terminal, no screen reader), the re-arming, the no-argument Search, D166's start and D167's order; on Windows a person used only Beam, in all three interfaces.
- **Beam (D143 to D154; §EO to §EW):** the core, listener, sender and flow all three applications use ran on Linux x64, natively on Windows x64 and as the self-test on every release target; between two computers a person used it only with Linux and Windows (§FL); the rest: `v0.4.0-beam.md` §Residual risks. Its former text: §FF, then §FL.
- **CI #461's hang (D155, §EX):** a web test once made no progress for ten minutes; no cause proven, none claimed; watchdogs now keep evidence. This line's former text: §FL.
- **D160, D161 and phases 23c to 25 (§FD to §FH):** Linux x64 only; no person has read a stay's words, the six save-error sentences or the new guides yet; TD-77 open (TD-78 resolved, §GC); the site's update is D170's (§FN; deployed, §FO). The full text: §FK; this line's former text: §FO, then §GC.
- **`v0.6.0` (D181 to D186, §GB to §GG; ER-52, ER-53):** checked on Linux x64 with synthetic input, the headless GUI platform, headless Chrome and scripted terminals, the published programs in the hosted smoke jobs against loopback stand-ins; no screen reader, no real download at a start; PS-16's evidence automated; the maintainer's personal tests the candidate's four required checks, on Linux only (D186). The restart waits for Beam until the user ends it. The full text: §GO; former text: §GG, §GH, §GJ, then §GO.
- **The Unraid milestone and container Beam (D187, D188; §GL to §GP):** proven: in a bridge container the published `v0.6.0` offers a Beam receiver only a Docker-internal address, and the template has no Beam port; corrected on `master` (§GN, §GO), unpublished until `v0.6.1`. The container receive ran in an isolated network namespace, as the release smoke test in both hosted images (`linux/arm64` natively: Release dry run #239) and, on one Linux x64 computer, in a locally built `linux/amd64` image through ports published on loopback only, an IPv6 path included (§GP); untested: a container receiving from another computer, the locally built `linux/arm64` image's start (no emulation there), an advertised address that is wrong (never verified), and the corrected behavior on Unraid.
  Also untested: SQLite and the monitoring lock on the FUSE appdata path (Phase D stopped before judging them; what its first use showed is unclassified); Unraid 7.4.1's own image-update and saved-template behavior (Phase E); the feed's handling of `PostArgs`, `ExtraParams` and `Config`; the 2FA acknowledgement. Proven since §GL: `--user 99:100`, with its folder-ownership condition. The GitHub App "Unraid Community Apps" stays installed for `campertron-unraid` only. Former text: §GM, §GO, then §GP.
- **Hosted macOS arm64 runners (§GG):** the native osx-arm64 smoke test, which a publication needs, was never given a runner three times on 2026-12-08 (Release dry run #235's attempts 1 and 2, Release run #236's attempt 1; earlier #106 and #115, §CO); only the maintainer's approved failed-job reruns completed it. A tag run's artifacts last 7 days.
- **`v0.5.0`'s changes (D171 to D179; §FP to §FX):** synthetic input and loopback stand-ins on Linux x64 only; no supported size stated and no timing promised; no person ran candidate #223's checklist (D179). A run that crosses midnight judges by the clock at each moment (D171 (6) open); a date not beginning with a year and a hyphen is read with the computer's culture; a check whose months fail is bounded but can take minutes, and HTTP 429 ends the monitoring; campsites the campground data lacks are counted and said, not shown (TD-50, #15 open); TD-54 stays open. The full text: §GO; former text: §GC, §GG, then §GO.
- **TD-79 (D165, §FI):** the containment's check can meet a build's worker node that is still ending (once in 60 local builds); open, accepted; an occurrence in required CI stops progress, never rerun unchanged. The audit ran on Linux x64 only.
- **The settings transfer (D133 to D142; §EE to §EN):** the package in memory and temporary folders only, linux-arm only emulated, win-x86 only on 64-bit Windows; the apply on Linux x64 and Windows x64 only (a killed process leaves each file complete, old or new, and nothing repairs it: no journal, D132); the desktop GUI's, the web UI's and the console's adapters on Linux, the console's unit tests also natively on Windows x64; no reverse proxy tried; a Windows console's close during an apply can be cut as a kill (ER-47). The four lines' full text: §GO; former text: §ER, §EQ, §FE, §FL, §GF, then §GO.
- **Open question #43, the refresh's free space:** the refresh checks no free space before it starts; the measured peak (§BD) is in the guides (`docs/troubleshooting.md`). An accepted known limitation; a check is the maintainer's product decision. Former text: §FF, then §FH.
- **The tests and the network (§ET to §EV, §FC):** TD-74 to TD-76 are resolved; what remains is §EV's, Linux only. Its full account: `eu_v0.4.0.md` §EV; this line's former text: §FC, §FF, §FH, then §FL.

## Roadmap boundaries

- The roadmap after `v0.2.0` (D76, 2026-11-22), as D169 (2026-12-05) orders it after `v0.4.0` and D184 (2026-12-08) places the Unraid milestone; each item starts only with its own approval, and previous releases stay as they are:
  Done: the campertron.com landing page after `v0.2.0`, live but not promoted (**COMPLETE**, §CA), and `v0.3.0` to `v0.6.0` (D79, D114, D76, D169, D180), each **PUBLISHED**, immutable and verified (§DE, §FM, §FY, §GG). Former text: §GH, then §GO.
  The Unraid Community Applications milestone (D184, the maintainer's sequencing of 2026-12-08; `roadmap-plans.md`), with no version of its own, immediately after `v0.6.0` and before `v0.7.0`: listing and operating the existing Campertron container through Unraid Community Applications. D187 locks its scope, decisions and gates (`unraid-ca-plan.md`); it is paused since its Phases D and E proved a container Beam defect (§GM). Each gate, the submission and the publication need their own approval, and nothing of `v0.7.0` to `v0.9.0` is pulled forward without evidence that it is a genuine prerequisite. Former text: §GM.
  `v0.6.1` container-aware Beam (D188, 2026-12-09; `v0.6.1-plan.md`): the patch release D184's rule gives that defect, inside the Unraid milestone and before `v0.7.0`. Approved and scope-locked; its library part (§GN) and its adapters, image metadata, guides and release smoke test (§GO) merged, its readiness assessed (§GP), no candidate made and nothing of it published; it renumbers no later version and redefines none. Former text: §GO, then §GP.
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
