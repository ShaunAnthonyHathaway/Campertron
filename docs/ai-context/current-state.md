# Current state

Authority: **the only current authority** for the repository and release state, the changes since the latest release, the roadmap position, the work authorized now, the deferred `v0.1.1` requirements, release blockers, open risks and roadmap boundaries. Where another document disagrees on one of these, this file applies and the other document is stale.

Last verified: 2026-12-13 UTC (after `v0.7.0`'s decisions and plan, §HG; earlier ones: §HF back to §DE; former text: §HF, then §HG). Update this file in the same pull request as any change it describes.

## Repository

- `master` is `v0.6.1`'s source commit `72b4f3d` (tree `e62ca886…`; the merge of PR #251, D193's records) plus its publication's records (§HB), the README's publication-time edits (§HC), the site's update (§HD), its deployment's record (§HE), the Unraid milestone's closing records with the Docker guide's Unraid section (§HF) and `v0.7.0`'s decisions and plan (§HG); no product file changed. Former text: §FY, §GA to §GD, §GG, §GH, §GJ, §GN to §GV, §HB to §HF, then §HG.
  Its account of `v0.6.1`'s work since `v0.6.0` and this bullet's former text, with their pointers, moved unchanged to `history/validation/hb_v0.6.1.md` §HB; what changed for users is in the curated notes (`.github/release-notes/v0.6.1.md`).
  The Dockerfile's base is the ASP.NET Core runtime image; it names the web UI's port 8790 (D85) and, since §GO, a container's Beam receive port 8791 (D188), and publishes neither; `global.json` and the embedded database are unchanged since `v0.2.0`.
- The .NET validation baseline since §HG: 7,984 tests (6,144 unit, 880 GUI, 960 web; inside `.github/test-network/run-contained.sh` 49 skipped: 30 Windows-only, nineteen that run only in an isolated network namespace), 0 errors and 43 warnings at 43 sites (32 identities), 958 release-policy cases and 109 documentation-policy tests (in CI 108 and one skipped). Former text: §GN to §HF, then §HG.
  The numbers are in `build-and-test.md` §Current validation baseline, and the per-area checks in its §Recommended verification after changes.

## Latest release

- **`v0.6.1`, Latest and immutable:** the eighth stable version, a patch release, published 2026-12-12 12:48:22 UTC (D188 to D193's `v0.6.1` work, container-aware Beam; §HB in `history/validation/hb_v0.6.1.md`).
- Tag `v0.6.1`: annotated, unsigned, object `6376b3cb0b1806cefb890b53c3c372dbaefa92be` ("Campertron 0.6.1"), on commit `72b4f3d6842d369ffdcd3ca5c4ce86cb5c614c1e` (tree `e62ca886aaa9efbfa40a5f48b2213f16ae3c50a7`), the merge of PR #251; created locally and pushed alone, once.
- Release run #247 (48973885777) published it at its attempt 1, all 30 jobs; the pre-tag dry run #246 and candidate #245: §HB, §GX.
- GitHub release 479468453: immutable, Latest, not a draft, `prerelease: false`; 17 assets (16 archives and `SHA256SUMS.txt`), each with its attestation; body 13,934 bytes, SHA-256 `f924961cd31d716e5c082fa614b7e86be909957a65e32c1ba85a2a36bee5361b`.
- GHCR `ghcr.io/shaunanthonyhathaway/campertronconsole`: `0.6.1`, `0.6` and `latest` at `sha256:61f32d4afc3219bc905baef44dc281a03917ba872637655d2c87f8544274fff8` (D59); `0.6.0` unchanged at `sha256:5d5dcad2…`, `0.5.0` and `0.5` at `sha256:bd97611a…`, the older versions' tags too (§HB). Former text: §HB.
- The earlier releases, `v0.1.0-beta.4` to `v0.6.0`, are immutable and no longer Latest (`history/README.md` §Release index); `v0.6.0` is release 474459389 (tag object `977474d1…` on `6384b21`, body `ae86ecf4…`, §GG). This section's former text: §HB.
- Published release notes, release bodies, assets and tags are immutable historical records. `v0.6.1` is final, like `v0.1.x` to `v0.6.0`: its tag, release, body, assets, attestations and GHCR tag `0.6.1` are never changed, and a fix is a new version. Never rewrite them, including `.github/release-notes/v0.1.0-preview.2.md`, `v0.1.0.md`, `v0.1.1.md`, `v0.2.0.md`, `v0.3.0.md`, `v0.4.0.md`, `v0.5.0.md`, `v0.6.0.md` and `v0.6.1.md`, unless a separately approved recovery action explicitly requires it.

## Changes on `master` since `v0.6.1`

The changes between `v0.6.0` and `v0.6.1`: `history/validation/hb_v0.6.1.md` §HB (the list this section kept until the publication, with its paragraphs, moved unchanged).
- **`v0.6.1`'s publication records:** PR #252; §HB.
- **`v0.6.1`'s README publication-time edits (G10's README part, with the guides, the examples page and four screenshots it needed):** PR #253; §HC.
- **The site's update for `v0.6.1` (G10's site part, with three screenshots copied from the README):** PR #254; §HD.
- **The site's deployment for `v0.6.1`, checked live (G10 done):** PR #255; §HE.
- **The Unraid Community Applications milestone complete: its records, D194 (the template's Beam port optional) and the Docker guide's Unraid section:** PR #256; §HF.
- **`v0.7.0`'s decisions and plan: D195, its scope locked (PR A of six):** PR #257; §HG.

PR #256's merge is recorded in §HG; PR #257's is owed to the next record. The earlier ones: §GF to §HF.
README and site (D87): since §HC the README names the published `v0.6.1` as the current release, in its note and its Docker command, with `ss14`, `ss18`, `ss20` and `ss21` recaptured. Since §HD `site/` names it too, in its four places, with the Docker card's ports and its copies of `ss14`, `ss18` and `ss21` the README's again; deployed and matched live (§HE). Since §HF the Docker and troubleshooting guides name the Unraid listing; the README leads there, and the site names no Unraid, so neither changed. The guides in `docs/` and the examples page name no version but a published one as an example (PS-17, §GD). Former text: §GG, §GH, §GJ, §GL, §GO, §HB to §HE, then §HF.
Kept: unpromoted until the public announcement (no version assigned, D169), no version named but the current published release's (D170's exception to D87's version-free rule), contact through GitHub Issues, the non-affiliation (the README's words, "not affiliated with or endorsed by Recreation.gov"). Former text: §FZ.

## Changes on `master` since `v0.6.0`

Until `v0.6.1`'s publication: this section's list moved unchanged to `history/validation/hb_v0.6.1.md` §HB on 2026-12-12.

## Changes on `master` since `v0.5.0`

Until `v0.6.0`'s publication: this section's list moved unchanged to `history/validation/gc_v0.6.0.md` §GG on 2026-12-08.

## Changes on `master` since `v0.4.0`

Until `v0.5.0`'s publication: this section's list moved unchanged to `history/validation/fv_v0.5.0.md` §FY on 2026-12-06.

## Changes on `master` since `v0.3.0`

Until `v0.4.0`'s publication: this section's list moved unchanged to `history/validation/fk_v0.4.0.md` §FM on 2026-12-05.

## Roadmap position

- Steps 1 to 10 are complete: steps 1 to 8 (`history/decision-log.md` §Roadmap); step 9, the AI-context consolidation (Phase 1 (PR #84), Phase 2 (PR #86), Phase 3 (PR #87), Phase 4 (PR #88) and Phase 5 (PR #89), closed on 2026-11-18 by PR #92; `history/README.md` §Planned phases); step 10, `v0.1.1` (§BI). The full text: §GR; former text: §EC, §EE, §GO.
- **Phase 6 is optional and deferred:** stronger live enforcement, such as a Claude Code hook or deny rule for real user-data paths. It has not begun and is not rejected; it stays available, with its own approval. This line's former text: §FF.
- **`v0.2.0` (2026-11-22, §BV), `v0.3.0` (2026-11-25, §DE), `v0.4.0` (2026-12-05, §FM), `v0.5.0` (2026-12-06, §FY), `v0.6.0` (2026-12-08, §GG) and `v0.6.1` (2026-12-12, §HB) are published, and the campertron.com landing page (D76) is COMPLETE** (§BZ; served from `site/` on `master` by `pages.yml`, D78: a merged change to `site/**` is a publication). Former texts: `eh_v0.4.0.md` §EH, `eu_v0.4.0.md` §EU, §FF, §FM, §FY, §GG, §GH, then §HB (with `v0.4.0`'s and `v0.5.0`'s own bullets).
- **Kept from `v0.4.0`'s phases** (the full text: §GO; this line's former text: §GV): open question #65; the Windows job's class list; `--transfer-selftest`, internal; `Email.yaml`'s 0644 (TD-49); the PT1 folder; six Linux-only pseudo-terminal tests; TD-79 open with its stop rule.
- **The roadmap after `v0.4.0` is D169's** (Microsoft 365 Copilot's instruction of 2026-12-05; §Roadmap boundaries, `roadmap-plans.md`). Former text: §FY.
- **The Unraid Community Applications milestone is complete** (2026-12-13, §HF; D184, D187, D188, D194; `unraid-ca-plan.md`): Campertron is listed in Community Applications (submission 1133, `auto_approved`; `https://ca.unraid.net/apps/campertron-0z9097h0yswtsh`), its template's Beam receiving port optional (D194); `campertron-unraid`'s `main` is `8544b86`. Phases D and E passed on Unraid 7.4.1, with their limits (§Open risks). The Official Container designation, not needed for a listing, is requested (#210) and pending. The full text: §HF; former text: §HF.
  **`v0.6.1` is published** (D188; `v0.6.1-plan.md`; §HB): container-aware Beam. Only in a container a receiver binds a wildcard on the container's TCP port 8791 and shows the address and host port given for each receive, never saved; a native wildcard stays refused; the template gained its "Beam receiving" port, optional (D194, §HF). Merged (§GN, §GO): in a container the web UI and the interactive console receive through the published port; the desktop GUI never enters that scope. Former text: §GU, §HB, then §HF.
  **Candidate #245 was accepted** (D193, §HA), and the pre-tag dry run #246 passed on `72b4f3d`; Release run #247 published the tag at its attempt 1, and `latest` serves the corrected image (§HB). Candidate #242 is superseded (D191). The private Unraid validation and Phases D and E passed afterwards (§HF). D187's "no product release" and "no Beam port" are superseded. Former text: §GM to §GV, §GX, §HA, §HB, then §HF.
- **`v0.7.0`, the desktop-managed web interface, is planned and its scope locked** (2026-12-13, D195, §HG; `v0.7.0-plan.md`): the web UI hosted in the desktop GUI's own process, on this computer only by default; six pull requests, A to F, each with its own approval; PR A, these records, changes no product file. Nothing of it is implemented.
- Authorized now (the maintainer's instruction of 2026-12-13 UTC, after Microsoft 365 Copilot's review of the read-only audit: `v0.7.0`'s PR A): its records (D195, §HG, `v0.7.0-plan.md`), their pull request and its merge; then stop for Microsoft 365 Copilot's review.
  Not authorized and not begun: a rerun, another dispatch, publication recovery, a replaced asset, a moved or recreated tag, another candidate or version, a change of the notes or the product, a manual Pages run, another deployment or a deployment's recovery, a DNS, Cloudflare or Pages setting, a change of `campertron-unraid`, its template or the listing, a resubmission, a comment on #210 or other contact with Community Applications, a forum post, a hosted setting or ruleset, `v0.7.0`'s PR B or later work and an announcement. Former lines: §GM to §GV, §GX, §GY, §HA to §HD, §HF, then §HG.
- Next: Microsoft 365 Copilot's review of this report, then `v0.7.0`'s PR B, the hosted web infrastructure, with its own approval. `v0.7.0`, the desktop-managed web interface (D144, D169, D195), is the next release; each of its pull requests starts only with its own approval, and nothing later is pulled forward. The public announcement stays deferred (no version assigned, D169). Later, with its own approval: the containment for `release.yml`'s verify job, if wanted (D153 (6)). Former lines: §GM to §GV, §GX, §GY, §HA to §HD, §HF, then §HG.
  Each also needs its own approval: any DNS record or Cloudflare setting, a change of the `github-pages` environment or of Pages' settings, any other repository setting, a site change (its merge publishes it; D87), any dispatch or rerun, tags, releases, GHCR, rulesets and hosted settings, any workflow change, a release candidate, each step of `v0.6.1`'s sequence (D188), any change of the Unraid template or listing, a resubmission and any contact about the Official designation (D184, D187), any change of the icon's approved design (ER-41), step 9's Phase 6, other notification providers and TD-60's split.

## The `v0.6.0` release

Published on 2026-12-08 23:17:55 UTC by Release run #236 at its attempt 2 (§GG). This section's text moved unchanged to `history/validation/gp_v0.6.1.md` §GQ on 2026-12-10.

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

- No release blocker is open: `v0.6.1` is published (§HB). Its candidate #245 (§GX) passed the maintainer's personal tests and was accepted (D193, §HA), not waived; D179's waiver was for candidate #223 only: a later candidate needs the maintainer's personal tests unless they are waived again, explicitly and for it. TD-79 stays open with its stop rule (§Open risks). The blockers `v0.6.0`, `v0.5.0` and `v0.4.0` resolved: §GG, §FY, §FM; this section's former text: §GG, §GJ, then §HB.
- `v0.6.1` was published with no blocker open at its tag (§HB). Former text: §GQ, §GS to §GU, §GW to §HA, then §HB.

## Open risks

- **The new notification paths met only stand-ins:** loopback stand-ins only, then the maintainer's personal tests of 2026-11-22 (§BV). Its full account moved unchanged to `history/validation/en_v0.4.0.md` §EQ. This line's former text: §FL.
- **TD-49, unresolved:** `Email.yaml` can keep the SMTP password in plain text (a password file or `CAMPERTRON_EMAIL_PASSWORD` keeps it out, D66), `Ntfy.yaml` keeps ntfy's topic, and the README's container recipe makes the settings folder writable by every local user; the choice is the maintainer's (#10, #27, #45). Accepted for `v0.4.0` (D162). Its full account: `eu_v0.4.0.md` §EU; this line's former text: §FF.
- **The monitoring lock's platforms (open question #49):** run on Linux and natively in CI's Windows job. On macOS .NET takes the same advisory lock as on Linux, with another error number; not run. Its full account moved unchanged to `history/validation/eu_v0.4.0.md` §EU.
- **Web mode (D92 to D110; open questions #50 to #52):** HTTP only, for a trusted network or HTTPS through a reverse proxy; run on Linux and in headless Chrome only. Its full account moved unchanged to `history/validation/en_v0.4.0.md` §EP. Its later text: `eu_v0.4.0.md` §EU; this line's: §FL.
- **Seen on Linux only** (the full text: §FL; earlier accounts: §EM, §EN, §EO, §ER, §FK; former text: §GV): the desktop GUI's and the interactive console's own workflows (no macOS window or terminal, no screen reader), the re-arming, the no-argument Search, D166's start, D167's order, D191's one current screen and D192's words; on Windows a person used only Beam, in all three interfaces.
- **Beam (D143 to D154; §EO to §EW):** the core, listener, sender and flow all three applications use ran on Linux x64, natively on Windows x64 and as the self-test on every release target; between two computers a person used it only with Linux and Windows (§FL); the rest: `v0.4.0-beam.md` §Residual risks. Its former text: §FF, then §FL.
- **CI #461's hang (D155, §EX):** a web test once made no progress for ten minutes; no cause proven, none claimed; watchdogs now keep evidence. This line's former text: §FL.
- **D160, D161 and phases 23c to 25 (§FD to §FH):** Linux x64 only; no person has read a stay's words, the six save-error sentences or the new guides yet; TD-77 open (TD-78 resolved, §GC); the site's update is D170's (§FN; deployed, §FO). The full text: §FK; this line's former text: §FO, then §GC.
- **`v0.6.0` (D181 to D186, §GB to §GG; ER-52, ER-53):** checked on Linux x64 with synthetic input, headless platforms and loopback stand-ins; no screen reader, no real download at a start; the maintainer's personal tests on Linux only (D186). The full text: §GR; former text: §GG, §GH, §GJ, §GO, then §GR.
- **The Unraid milestone and container Beam (D187 to D194; §GL to §HF):** the published `v0.6.0`'s container Beam defect is proven, and corrected in the published `v0.6.1` (§HB). Automated on one Linux x64 computer and the release runs' hosted jobs; by hand the Send step in a container's web UI and, reported without detail, a receive on Unraid (§GT) and candidate #245's tests (§HA); a wrong advertised address never verified. Since §HF on one Unraid 7.4.1 server the G11 template and Phases D and E, with the maintainer's own tests against their Linux and Windows computers, as they reported them. Untested on Unraid: a refresh of the campground data on its FUSE path, an update between two versions and a real notification; the rest: the full text. Proven since §GL: `--user 99:100`, with its folder-ownership condition. The full text: §HF; former text: §HA, §HB, then §HF.
- **Hosted macOS arm64 runners (§GG):** the native osx-arm64 smoke test, which a publication needs, was three times never given a runner on 2026-12-08, and again in PR #245's dry run #243 (§GV); only the maintainer's approved failed-job reruns completed it. Release dry run #246 and Release run #247 each got one at attempt 1 (§HB). A tag run's artifacts last 7 days. The full text: §GS; former text: §HB.
- **`v0.5.0`'s changes (D171 to D179; §FP to §FX):** synthetic input and loopback stand-ins on Linux x64 only; no supported size stated and no timing promised; no person ran candidate #223's checklist (D179). A run that crosses midnight judges by the clock at each moment (D171 (6) open); a date not beginning with a year and a hyphen is read with the computer's culture; a check whose months fail is bounded but can take minutes, and HTTP 429 ends the monitoring; campsites the campground data lacks are counted and said, not shown (TD-50, #15 open); TD-54 stays open. The full text: §GO; former text: §GC, §GG, then §GO.
- **TD-79 (D165, §FI):** the containment's check can meet a build's worker node that is still ending (once in 60 local builds); open, accepted; an occurrence in required CI stops progress, never rerun unchanged. The audit ran on Linux x64 only.
- **The settings transfer (D133 to D142; §EE to §EN):** the apply ran on Linux x64 and Windows x64 only, the three adapters on Linux; a killed apply leaves each file complete, old or new, and nothing repairs it: no journal, D132. The full text: §GS; former text: §GO, then §GS.
- **Open question #43, the refresh's free space:** the refresh checks no free space before it starts; the measured peak (§BD) is in the guides (`docs/troubleshooting.md`). An accepted known limitation; a check is the maintainer's product decision. Former text: §FF, then §FH.
- **The tests and the network (§ET to §EV, §FC):** TD-74 to TD-76 are resolved; what remains is §EV's, Linux only. TD-89 resolved (§GX). Its full account: `eu_v0.4.0.md` §EV; this line's former text: §FC, §FF, §FH, §FL, §GW, §GX, then §GY.

## Roadmap boundaries

- The roadmap after `v0.2.0` (D76, 2026-11-22), as D169 (2026-12-05) orders it after `v0.4.0` and D184 (2026-12-08) places the Unraid milestone; each item starts only with its own approval, and previous releases stay as they are:
  Done: the campertron.com landing page after `v0.2.0`, live but not promoted (**COMPLETE**, §CA), and `v0.3.0` to `v0.6.1` (D79, D114, D76, D169, D180, D188), each **PUBLISHED**, immutable and verified (§DE, §FM, §FY, §GG, §HB). Former text: §GH, §GO, then §HB.
  The Unraid Community Applications milestone (D184, the maintainer's sequencing of 2026-12-08; `roadmap-plans.md`), with no version of its own, immediately after `v0.6.0` and before `v0.7.0`: listing and operating the existing Campertron container through Unraid Community Applications. D187 locks its scope, decisions and gates (`unraid-ca-plan.md`); paused while its Phases D and E proved a container Beam defect (§GM), it is **COMPLETE** since 2026-12-13 (§HF): Campertron is listed. Each gate, the submission and the publication had their own approval, and nothing of `v0.7.0` to `v0.9.0` is pulled forward without evidence that it is a genuine prerequisite. Former text: §GM, then §HF.
  `v0.6.1` container-aware Beam (D188, 2026-12-09; `v0.6.1-plan.md`): the patch release D184's rule gives that defect, inside the Unraid milestone and before `v0.7.0`. **PUBLISHED** on 2026-12-12 (§HB); the template's change and the milestone's later gates followed, each with its own approval, and completed the milestone (§HF); it renumbers no later version and redefines none. Former text: §GO to §GV, §GY, §HB, then §HF.
  `v0.7.0` Desktop-managed Web interface (D144's plan, placed by D169; its scope locked by D195, §HG; `v0.7.0-plan.md`): an optional desktop GUI action that starts and manages the local web UI, on this computer only by default, the explicit `--web` start kept. Former text: §HG.
  `v0.8.0` Installer and distribution foundations (D93, the maintainer's approval of 2026-11-22; `v0.7.0`'s until D169): a console-based installer for `CampertronConsole` and a single-file Avalonia installer for `CampertronGUI`, after a read-only investigation (its scope: D93's record); since D129 its installer offers "Automatically check for Campertron updates", unchecked on a fresh installation with nothing remembered (`roadmap-plans.md`).
  `v0.9.0` Operational resilience (D103, the maintainer's decision of 2026-11-24; `v0.8.0`'s until D169): backup and restore, operational health, diagnostics, an event history, a preflight and polish. Until D184 the Unraid milestone came after it. Former text: §GD.
  `v0.10.0` Stabilization and formal 1.0 readiness (D103; `v0.9.0`'s until D169): contracts, upgrade and rollback, endurance, a compatibility matrix, the final security, usability and accessibility audits and a formal `v1.0` readiness audit. `v1.0.0` the stable milestone: its blockers resolved and its publication.
  The public announcement has no version assigned (D169): it may come with a release after `v1.0.0`, its version chosen from the evidence then, and until it the site stays unpromoted (D87) and names no version but the current published release's (D170); D93's and D103's timings of it no longer apply. This line's former text: §FN. Nothing of D103 is started. After `v1.0.0`, tentative (D129, `roadmap-plans.md`): `v1.1.0` calendar and date selection (ConsoleCalendarGenerator after its verified 2.0, else that part in `v1.2.0`), `v1.2.0` Updates and Distribution Management (checks only with consent).
  Other notification providers (generic webhooks, Gotify, Apprise, Discord, Telegram, Pushover and others; `v0.6.0`'s until D169): no version assigned (D169). Later, with no version assigned (D79): a built-in HTTPS server, several users, an installable web app (the desktop GUI's guided path is `v0.4.0`'s since D114). This list's former text: §EX, then §FM.
- No third preview (no `preview.3`); no website work beyond the landing page above and its updates under the Website sync rule (D87: unpromoted until the public announcement, no version named but the current published release's, D170; a site update for unreleased features merged only after that release). Former text: §FN.
- Campsite providers beyond Recreation.gov: after `v0.1.0`, separately authorized, with no version assigned.
- Signing and notarization are not planned for the versions up to `v0.7.0` (the README says the programs are not code-signed or notarized); `v0.8.0`'s installer investigation looks at Windows and macOS code signing and its costs (D93; `v0.7.0`'s until D169), and decides nothing by itself.
- Standalone single-file packaging is not planned (the archives are self-contained, not single-file or trimmed; D17).
