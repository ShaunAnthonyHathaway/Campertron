# Current state

Authority: **the only current authority** for the repository and release state, the changes since the latest release, the roadmap position, the work authorized now, the deferred `v0.1.1` requirements, release blockers, open risks and roadmap boundaries. Where another document disagrees on one of these, this file applies and the other document is stale.

Last verified: 2026-12-18 UTC (after the release-readiness corrections' second pull request: the Windows CI job's test selection, §IE; earlier ones: §ID back to §DE; former text: §IE). Update this file in the same pull request as any change it describes.

## Repository

- `master` is `v0.7.0`'s source commit `d3a5d87` (tree `6b2ce4db…`; PR #266's merge) plus its publication's records (§HQ), a GUI test's correction (TD-93, §HR), the README's publication-time edits (§HS), the site's update (§HT), `v0.7.1`'s decisions and plan (§HU) and its first product change, the shared notification infrastructure (§HV), unreleased, which changes nothing a user can see. After it a web test's correction (TD-95, §HW) and the first change a user can meet, unreleased too: an ntfy server that stalls in its answer no longer holds a notification past `timeoutSeconds` (TD-94, §HX).
  Then Pushover in the shared library, `outputTo: Notifications` and email's own switch (D203, §HY), and their settings and test in the interactive console, the desktop GUI and the web UI (D204, §HZ), and Export, Import and Beam for them by the settings package's format 2 (D205, §IA), unreleased too, and the user documentation and examples for all of it (D206, §IB), and the web UI's Beam page, which always reaches the end of a send or a receive by itself now (TD-97, §IC), and a package that came by Beam said to be encrypted for this one transfer, never with a passphrase (TD-96, §ID), and the Windows CI job's selection, which runs the notification settings' library tests too and fails the job when its filter omits a class it intends, selects another or did not apply (§IE; no product code). Former text: §HY to §IE.
  The account of `v0.7.0`'s work since `v0.6.1` moved unchanged to `history/validation/hq_v0.7.0.md` §HQ; what changed for users is in the curated notes (`.github/release-notes/v0.7.0.md`).
  The Dockerfile's base is the ASP.NET Core runtime image; it names the web UI's port 8790 (D85) and, since §GO, a container's Beam receive port 8791 (D188), and publishes neither; `global.json` and the embedded database are unchanged since `v0.2.0`.
- The .NET validation baseline since §IE: 8,934 tests (6,875 unit, 978 GUI, 1,081 web; inside `.github/test-network/run-contained.sh` 50 skipped: 30 Windows-only, twenty that run only in an isolated network namespace), 0 errors and 43 warnings at 43 sites (32 identities), 1,038 release-policy cases and 118 documentation-policy tests (in CI 117 and one skipped). Former text: §IE.
  The numbers are in `build-and-test.md` §Current validation baseline, and the per-area checks in its §Recommended verification after changes.

## Latest release

- **`v0.7.0`, Latest and immutable:** the ninth stable version, published 2026-12-15 19:19:04 UTC (D195 to D201's `v0.7.0` work, the desktop-managed web interface; §HQ in `history/validation/hq_v0.7.0.md`).
- Tag `v0.7.0`: annotated, unsigned, object `e92cb0244078c26965a369cc22856ed8c0f94c6b` ("Campertron 0.7.0"), on commit `d3a5d872d368756e251253c6e960bdc53133fffb` (tree `6b2ce4db72fc13da1ad8f22333e08c1eac52883f`), the merge of PR #266; created locally and pushed alone, once.
- Release run #255 (49586168137) published it at its attempt 4, all 30 jobs: its attempts 1 to 3 were never given a macOS arm64 runner, and the maintainer approved up to three failed-job reruns; the pre-tag dry run #254 and candidate #253: §HQ, §HN.
- GitHub release 483757107: immutable, Latest, not a draft, `prerelease: false`; 17 assets (16 archives and `SHA256SUMS.txt`), each with its attestation; body 11,814 bytes, SHA-256 `667ff33d0f3cdc7aded9b8e56dd687b34fa6d6d6d49859a3573321d8594d8a99`.
- GHCR `ghcr.io/shaunanthonyhathaway/campertronconsole`: `0.7.0`, `0.7` and `latest` at `sha256:83a52c568ad840819a3ac30d4a1f6e89dd0d30b3a32af76481f7fa8299274949` (D59); `0.6.1` and `0.6` unchanged at `sha256:61f32d4a…`, `0.6.0` at `sha256:5d5dcad2…`, the older versions' tags too (§HQ). Former text: §HQ.
- The earlier releases, `v0.1.0-beta.4` to `v0.6.1`, are immutable and no longer Latest (`history/README.md` §Release index); `v0.6.1` is release 479468453 (tag object `6376b3cb…` on `72b4f3d`, body `f924961c…`, §HB). This section's former text: §HQ.
- Published release notes, release bodies, assets and tags are immutable historical records. `v0.7.0` is final, like `v0.1.x` to `v0.6.1`: its tag, release, body, assets, attestations and GHCR tag `0.7.0` are never changed, and a fix is a new version. Never rewrite them, including `.github/release-notes/v0.1.0-preview.2.md`, `v0.1.0.md`, `v0.1.1.md`, `v0.2.0.md`, `v0.3.0.md`, `v0.4.0.md`, `v0.5.0.md`, `v0.6.0.md`, `v0.6.1.md` and `v0.7.0.md`, unless a separately approved recovery action explicitly requires it.

## Changes on `master` since `v0.7.0`

The changes between `v0.6.1` and `v0.7.0`: `history/validation/hq_v0.7.0.md` §HQ (the list this section kept until the publication, with its paragraphs, moved unchanged).
- **`v0.7.0`'s publication records:** PR #267; §HQ.
- **A GUI test's race, which failed post-merge CI #616, corrected: TD-93 (a test alone, no product code):** PR #268; §HR.
- **The README names the published `v0.7.0` (G10's README part; no product code):** PR #269; §HS.
- **The site's update for `v0.7.0` (G10's site part; no product code):** PR #270; §HT.
- **`v0.7.1`'s PR 1: its decisions, the roadmap after `v0.7.0` and its plan (D202; no product code):** PR #271; §HU.
- **`v0.7.1`'s PR 2: the shared notification infrastructure (one ordered list of providers, one delivery, one bounded HTTP request; what email and ntfy do is unchanged):** PR #272; §HV.
- **A web test's race, which failed post-merge CI #626, corrected: TD-95 (a test alone, no product code):** PR #273; §HW.
- **TD-94 corrected: one time limit, and a cancellation, for a notification's whole HTTP request, its answer's body too (`NotificationHttp`; email and everything else ntfy does are unchanged):** PR #274; §HX.
- **`v0.7.1`'s PR 3: Pushover in the shared library (`Pushover.yaml`, its two credentials, its send and its test), `outputTo: Notifications` and email's own switch (D203; no interface offers them yet, no settings package carries them; email, ntfy and the older outputs are unchanged):** PR #275; §HY.
- **`v0.7.1`'s PR 4: Pushover's settings and test, `outputTo: Notifications` and email's switch in the interactive console, the desktop GUI and the web UI (D204; both credentials write-only; no settings package carries them yet; what email, ntfy, the older outputs and the monitoring do is unchanged):** PR #276; §HZ.
- **`v0.7.1`'s PR 5: Export, Import and Beam carry the notification settings in the settings package's format 2 (D205; format 1 still written, unchanged, for everything else; `v0.4.0` to `v0.7.0` refuse format 2 and change nothing; the cryptography and Beam's protocol are unchanged):** PR #277; §IA.
- **`v0.7.1`'s PR 6: the README, the guides, the examples, two screenshots and the image's description label for email, ntfy, Pushover and `outputTo: Notifications`, and the check against the published `v0.7.0` program (D206; no product code):** PR #278; §IB.
- **TD-97 corrected: the web UI's page of a Beam send or receive is written from one look and always reaches the end by itself (`WebBeam`, the transfer page; Beam, the settings package and every other page are unchanged):** PR #279; §IC.
- **`v0.7.1`'s release-readiness corrections, their first pull request: TD-99 corrected (a GUI test waits for the window's receiver's end), TD-96 corrected (a package that came by Beam is said to be encrypted for this one transfer), Pushover's two credential files in the Windows owner-only test and Pushover's editor in the GUI's release smoke test (no workflow, release-policy or notes change):** PR #280; §ID.
- **`v0.7.1`'s release-readiness corrections, their second pull request: the Windows CI job runs the notification settings' library tests too (13 classes), and its summary fails the job when the filter omits a class it intends, selects another or did not apply (the workflow change the maintainer's instruction approved; no product code, permission, trigger, action or notes change), and TD-100 corrected (a desktop GUI test's helper waits for each start's browser opening; a test alone):** PR #281; §IE.

PR #280's merge and its post-merge CI #645, which passed, are recorded in §IE; PR #281's merge is owed to the next record. The earlier ones: §GF to §ID.
README and site (D87): the README names the published `v0.7.0` (§HS) and, since §IB, says that it describes the main branch, with Pushover, being prepared as 0.7.1: its publication-time edits remove that line; the guides and `ss22` describe its desktop-managed web interface (§HL). `site/` names `v0.7.0` too, in its four places, and says that the desktop app can run the web UI, on this computer only unless its user chooses otherwise, beside the web UI on its own (§HT); its merge deployed it (D87), and the live site was checked against it, file by file (§HU). Its update for `v0.7.1`, with the web UI's recaptured `ss21`, is scheduled for after that version's publication. The guides in `docs/` and the examples page name no version but a published one as an example (PS-17, §GD), still `0.6.1`, but for the first version that reads the new notification settings, 0.7.1 (D206). Former text: §HU, then §IB.
Kept: unpromoted until the public announcement (no version assigned, D169), no version named but the current published release's (D170's exception to D87's version-free rule), contact through GitHub Issues, the non-affiliation (the README's words, "not affiliated with or endorsed by Recreation.gov"). Former text: §FZ.

## Changes on `master` since `v0.6.1`

Until `v0.7.0`'s publication: this section's list moved unchanged to `history/validation/hq_v0.7.0.md` §HQ on 2026-12-15.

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
- **`v0.2.0` (2026-11-22, §BV), `v0.3.0` (2026-11-25, §DE), `v0.4.0` (2026-12-05, §FM), `v0.5.0` (2026-12-06, §FY), `v0.6.0` (2026-12-08, §GG), `v0.6.1` (2026-12-12, §HB) and `v0.7.0` (2026-12-15, §HQ) are published, and the campertron.com landing page (D76) is COMPLETE** (§BZ; served from `site/` on `master` by `pages.yml`, D78: a merged change to `site/**` is a publication). Former texts: `eh_v0.4.0.md` §EH, `eu_v0.4.0.md` §EU, §FF, §FM, §FY, §GG, §GH, §HB, then §HQ (with `v0.4.0`'s and `v0.5.0`'s own bullets).
- **Kept from `v0.4.0`'s phases** (the full text: §GO; this line's former text: §GV): open question #65; the Windows job's class list; `--transfer-selftest`, internal; `Email.yaml`'s 0644 (TD-49); the PT1 folder; six Linux-only pseudo-terminal tests; TD-79 open with its stop rule.
- **The roadmap after `v0.4.0` is D169's** (Microsoft 365 Copilot's instruction of 2026-12-05; §Roadmap boundaries, `roadmap-plans.md`). Former text: §FY.
- **The Unraid Community Applications milestone is complete** (2026-12-13, §HF; D184, D187, D188, D194; `unraid-ca-plan.md`): Campertron is listed in Community Applications (submission 1133, `auto_approved`; `https://ca.unraid.net/apps/campertron-0z9097h0yswtsh`), its template's Beam receiving port optional (D194); `campertron-unraid`'s `main` is `8544b86`. Phases D and E passed on Unraid 7.4.1, with their limits (§Open risks). The Official Container designation, not needed for a listing, is requested (#210) and pending. The full text: §HF; former text: §HF.
  **`v0.6.1` is published** (D188, §HB): container-aware Beam, by candidate #245 (D193, §HA), the pre-tag dry run #246 and Release run #247 at its attempt 1. The full text: §HM; former text: §GU, §HB, §HF, §HH.
- **`v0.7.0`, the desktop-managed web interface, is published** (2026-12-15, D195 to D201, §HQ; `v0.7.0-plan.md`): the desktop GUI hosts the web UI in its own process, on this computer only unless its user chooses one address of the local network for a start. Its six pull requests, A to F (PR #257 to PR #262, §HG to §HL), are complete.
  **Its gates G1 to G10 are done** (`v0.7.0-candidate-testing.md`): its readiness (§HM), candidate #253 accepted (D200, §HN), its curated notes (D201, §HO), the pre-tag dry run #254, the tag and Release run #255, verified (§HQ), the README's edits (§HS) and the site's update, deployed and checked live (§HT, §HU). TD-91 and TD-92 are open; open question #68 is answered (D202). Former text: §HU.
- **`v0.7.1`, the shared notification infrastructure and Pushover, is next** (D202, 2026-12-16, §HU; `v0.7.1-plan.md`): one small shared infrastructure for email, ntfy and Pushover, the only new provider; `outputTo: Notifications`; `Pushover.yaml`; the existing credential rules; every interface and the container; Export, Import and Beam by a versioned format. Six pull requests in order, each with its own approval; PR 1 (PR #271, §HU) is the decisions and the plan; PR 2 (PR #272, §HV) the shared infrastructure; PR 3 (PR #275, §HY, D203) Pushover in the library and the unattended monitoring; PR 4 (PR #276, §HZ, D204) the three interfaces that edit settings; PR 5 (PR #277, §IA, D205) Export, Import and Beam; PR 6 (PR #278, §IB, D206) the user documentation, the examples and the integration check. All six are merged.
  After them PR #279 (§IC) corrected TD-97, PR #280 (§ID), the first pull request of the read-only readiness audit's corrections, TD-99 and TD-96 and two checks of Pushover, and PR #281 (§IE), the second, the Windows CI job's test selection. Not made: its release readiness, a candidate or any release step. Former text: §HV, §HY to §IE.
- Authorized now (the maintainer's approval, by the instruction of 2026-12-18 UTC, after the review of the first corrections' report): the readiness corrections' second pull request, the Windows CI job's test selection (the focused workflow change that instruction approved), its regression checks, its tests and its records (§IE), its pull request and its merge, and, by the instruction of the same day after this pull request's progress report, TD-100's correction in it (tests only); then stop.
  Not authorized and not begun: the readiness corrections' third pull request, the separate final release-readiness review, `v0.7.1`'s release readiness, a further change of the settings transfer, of its format or of Beam, another provider, any product code, a rerun, another dispatch, publication recovery, a replaced asset, a moved or recreated tag, a candidate, another version, a change of published notes, any other workflow change, a site change, a manual Pages run, a deployment's recovery, a DNS, Cloudflare or Pages setting, a change of the container, of `campertron-unraid`, its template or the listing, a resubmission, contact with Community Applications, a forum post, a hosted setting or ruleset, installer work, any later version's work and an announcement. Former lines: §IE.
- Next: the maintainer's review of this pull request's report; then, each with the maintainer's own approval, the readiness corrections' third pull request (the readiness documents and the release notes' template), a separate final release-readiness review and `v0.7.1`'s release readiness (`v0.7.1-plan.md` §What PR 6 leaves for the readiness). Before a release also the Windows and macOS check, a real Pushover account's and two physical computers' (§Open risks). If wanted, each with its own approval: the guides' two example versions and TD-91's, TD-92's and TD-98's corrections. What follows `v0.7.1` is §Roadmap boundaries' (D202); nothing later is pulled forward. The public announcement stays deferred (no version assigned, D169). Later, with its own approval: the containment for `release.yml`'s verify job, if wanted (D153 (6)). Former lines: §IE.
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

- No release blocker is open: `v0.7.0` is published (§HQ), with no blocker open at its tag; its candidate #253 (§HN) passed the maintainer's personal tests and was accepted (D200), not waived; D179's waiver was for candidate #223 only: a later candidate needs the maintainer's personal tests unless they are waived again, explicitly and for it. TD-79 stays open with its stop rule (§Open risks). The blockers `v0.6.0`, `v0.5.0` and `v0.4.0` resolved: §GG, §FY, §FM; this section's former text: §GG, §GJ, §HB, §HN, then §HQ.
- `v0.6.1` was published with no blocker open at its tag (§HB). Former text: §GQ, §GS to §GU, §GW to §HA, then §HB.

## Open risks

- **The new notification paths met only stand-ins:** loopback stand-ins only, then the maintainer's personal tests of 2026-11-22 (§BV). Its full account moved unchanged to `history/validation/en_v0.4.0.md` §EQ. This line's former text: §FL.
- **Pushover and the notification settings (§HY to §IB), unreleased:** only its stand-ins were asked, on Linux x64; its service, a real account's limits and a real message were never tried, and can't be before a candidate. The interfaces met headless windows, a headless browser and scripted terminals only; format 2 was never exchanged between two physical computers. The published `v0.7.0`'s console met all of it as the guides say (§IB). Former text: §HZ, §IA, then §IB.
- **The new forms on Windows and macOS, in part (§HZ, §IA, §IE):** since §IE the Windows job runs the notification settings' library classes and the console's Pushover form by name (13; their first native run, PR #281's CI #646, found one test's stand-in unusable there, corrected in §IE; with it CI #647 ran all 13 there, their 241 cases passed), beside PR 5's library tests and the console's for Export and Import. The console's Beam tests and the desktop GUI's and the web UI's own tests run on Linux only, and macOS runs no unit test.
  PR #280's checks ran the owner-only test with Pushover's two credential files natively on Windows, and the GUI's release smoke test, Pushover's editor in it, on each native target (§IE): an editor that initialized, not a person's use of it. Until a person tests a candidate there, a release would not have that evidence. Former text: §IE.
- **TD-49, unresolved:** `Email.yaml` can keep the SMTP password in plain text, `Ntfy.yaml` keeps ntfy's topic, `Pushover.yaml` can keep its two credentials (§HY), and the README's container recipe makes the settings folder writable by every local user; the maintainer's choice (#10, #27, #45), accepted for `v0.4.0` (D162). The full text: §HJ. Former text: §HY.
- **The monitoring lock's platforms (open question #49):** run on Linux and natively in CI's Windows job. On macOS .NET takes the same advisory lock as on Linux, with another error number; not run. Its full account moved unchanged to `history/validation/eu_v0.4.0.md` §EU.
- **Web mode (D92 to D110; open questions #50 to #52):** HTTP only, for a trusted network or HTTPS through a reverse proxy; run on Linux and in headless Chrome only. Its full account moved unchanged to `history/validation/en_v0.4.0.md` §EP. Its later text: `eu_v0.4.0.md` §EU; this line's: §FL.
- **Seen on Linux only** (the full text: §FL; former text: §HK): the desktop GUI's and the interactive console's own workflows (no macOS window or terminal, no screen reader), the re-arming, the no-argument Search, D166's start, D167's order, D191's one current screen, D192's words and D197's and D198's web interface (elsewhere D199's smoke test only); on Windows a person used only Beam, in all three interfaces.
- **Beam (D143 to D154; §EO to §EW):** the core, listener, sender and flow all three applications use ran on Linux x64, natively on Windows x64 and as the self-test on every release target; between two computers a person used it only with Linux and Windows (§FL); the rest: `v0.4.0-beam.md` §Residual risks. Its former text: §FF, then §FL.
- **CI #461's hang (D155, §EX):** a web test once made no progress for ten minutes; no cause proven, none claimed; watchdogs now keep evidence. This line's former text: §FL.
- **D160, D161 and phases 23c to 25 (§FD to §FH):** Linux x64 only; TD-77 open. The full text: §HI.
- **`v0.6.0` (D181 to D186, §GB to §GG; ER-52, ER-53):** Linux x64, synthetic input and stand-ins; no screen reader, no real download at a start. The full text: §HI.
- **The Unraid milestone and container Beam (D187 to D194; §GL to §HF):** `v0.6.0`'s container Beam defect, proven and corrected in the published `v0.6.1` (§HB); on Unraid only what §HF reports, from one Unraid 7.4.1 server and the maintainer's own tests; untested there: a refresh of the campground data on its FUSE path, an update between two versions and a real notification. The full text: §HM; former text: §HA, §HB, §HF.
- **Hosted macOS runners (§GG):** the native osx-arm64 smoke test, which a publication needs, was at times never given a runner (§GG, §GV); only reruns the maintainer approved completed it. Release dry run #254 needed one rerun and Release run #255 three (§HQ, with the hours at which it happened). In PR #281's dry run #267 the native osx-x64 smoke test (`macos-26-intel`) was never given one either (§IE); not rerun; its dry run #268 had one. A tag run's artifacts last 7 days. The full text: §HK; former text: §HQ, then §IE.
- **`v0.5.0`'s changes (D171 to D179; §FP to §FX):** synthetic input and loopback stand-ins on Linux x64 only; no supported size stated and no timing promised; no person ran candidate #223's checklist (D179); TD-50, #15 and TD-54 open. The full text: §HJ.
- **TD-79 (D165, §FI):** the containment's check can meet a build's worker node that is still ending (once in 60 local builds); open, accepted; an occurrence in required CI stops progress, never rerun unchanged. The audit ran on Linux x64 only. Since §IB more can stop a required check without a defect of the change it checks: a test host that is still ending (TD-98), classified first and never rerun without approval; a desktop GUI test that looked at the window's Beam before its end was published (TD-99, §IC) is corrected since §ID. One that counted the hosted web UI's browser openings before a start had ended (TD-100, PR #281's CI #647) is corrected since §IE. Former text: §IB, §IC, §ID, then §IE.
- **The settings transfer (D133 to D142; §EE to §EN):** the apply ran on Linux x64 and Windows x64 only, the three adapters on Linux; a killed apply leaves each file complete, old or new, and nothing repairs it: no journal, D132. The full text: §GS; former text: §GO, then §GS.
- **Open question #43, the refresh's free space:** the refresh checks no free space before it starts; the measured peak (§BD) is in the guides (`docs/troubleshooting.md`). An accepted known limitation; a check is the maintainer's product decision. Former text: §FF, then §FH.
- **The tests and the network (§ET to §EV, §FC):** TD-74 to TD-76 are resolved; what remains is §EV's, Linux only. TD-89 resolved (§GX). Its full account: `eu_v0.4.0.md` §EV; this line's former text: §FC, §FF, §FH, §FL, §GW, §GX, then §GY.

## Roadmap boundaries

- The roadmap after `v0.2.0` (D76, 2026-11-22), as D169 (2026-12-05) orders it after `v0.4.0`, D184 (2026-12-08) places the Unraid milestone and D202 (2026-12-16) reconciles it after `v0.7.0`; each item starts only with its own approval, and previous releases stay as they are. Former text: §HU.
  Done: the campertron.com landing page after `v0.2.0`, live but not promoted (**COMPLETE**, §CA), and `v0.3.0` to `v0.7.0` (D79, D114, D76, D169, D180, D188, D195), each **PUBLISHED**, immutable and verified (§DE, §FM, §FY, §GG, §HB, §HQ). Former text: §GH, §GO, §HB, then §HQ.
  The Unraid Community Applications milestone (D184, the maintainer's sequencing of 2026-12-08; `roadmap-plans.md`), with no version of its own, immediately after `v0.6.0` and before `v0.7.0`: listing and operating the existing Campertron container through Unraid Community Applications. D187 locks its scope, decisions and gates (`unraid-ca-plan.md`); paused while its Phases D and E proved a container Beam defect (§GM), it is **COMPLETE** since 2026-12-13 (§HF): Campertron is listed. Each gate, the submission and the publication had their own approval, and nothing of `v0.7.0` to `v0.9.0` is pulled forward without evidence that it is a genuine prerequisite. Former text: §GM, then §HF.
  `v0.6.1` container-aware Beam (D188, 2026-12-09; `v0.6.1-plan.md`): the patch release D184's rule gives that defect, inside the Unraid milestone and before `v0.7.0`. **PUBLISHED** on 2026-12-12 (§HB); the template's change and the milestone's later gates followed, each with its own approval, and completed the milestone (§HF); it renumbers no later version and redefines none. Former text: §GO to §GV, §GY, §HB, then §HF.
  `v0.7.0` Desktop-managed Web interface (D144's plan, placed by D169; its scope locked by D195, §HG; `v0.7.0-plan.md`): an optional desktop GUI action that starts and manages the local web UI, on this computer only by default, the explicit `--web` start kept. **PUBLISHED** on 2026-12-15 (§HQ). Former text: §HG, then §HQ.
  `v0.7.1` Shared notification infrastructure and Pushover (D202, 2026-12-16, §HU; `v0.7.1-plan.md`): email, ntfy and Pushover, the only new provider, on one small shared infrastructure, in every interface, the container, Export, Import and Beam. Its decisions and plan (§HU), its shared infrastructure (§HV), Pushover's library part (§HY), the interfaces (§HZ), the settings transfer (§IA) and its documentation (§IB) are made; its readiness is not begun. Former text: §HV, §HY to §IB.
  `v0.8.0` Installer and distribution foundations (D93, the maintainer's approval of 2026-11-22; `v0.7.0`'s until D169): a console-based installer for `CampertronConsole` and a single-file Avalonia installer for `CampertronGUI`, after a read-only investigation (its scope: D93's record); since D129 its installer offers "Automatically check for Campertron updates", unchecked on a fresh installation with nothing remembered (`roadmap-plans.md`).
  `v0.9.0` Operational resilience (D103, the maintainer's decision of 2026-11-24; `v0.8.0`'s until D169): backup and restore, operational health, diagnostics, an event history, a preflight and polish. Until D184 the Unraid milestone came after it. Former text: §GD.
  `v0.10.0` Stabilization and formal 1.0 readiness (D103; `v0.9.0`'s until D169): contracts, upgrade and rollback, endurance, a compatibility matrix, the final security, usability and accessibility audits and a formal `v1.0` readiness audit. `v1.0.0` the stable milestone: its blockers resolved and its publication.
  The public announcement has no version assigned (D169): it may come with a release after `v1.0.0`, its version chosen from the evidence then, and until it the site stays unpromoted (D87) and names no version but the current published release's (D170); D93's and D103's timings of it no longer apply. Nothing of D103 is started.
  After `v1.0.0`, tentative (D129's plans by D202's numbers, `roadmap-plans.md`): `v1.1.0` unassigned, and no work is invented for it; `v1.2.0` date-picker controls (ConsoleCalendarGenerator's integration after its verified 2.0, else that part in `v1.3.0`); `v1.3.0` Updates and Distribution Management (checks only with consent).
  No other notification provider is planned (D202): none unless users request it or the maintainer explicitly approves it. Later, with no version assigned (D79): a built-in HTTPS server, several users, an installable web app (the desktop GUI's guided path is `v0.4.0`'s since D114). This list's former text: §EX, §FM, §FN, then §HU.
- No third preview (no `preview.3`); no website work beyond the landing page above and its updates under the Website sync rule (D87: unpromoted until the public announcement, no version named but the current published release's, D170; a site update for unreleased features merged only after that release). Former text: §FN.
- Campsite providers beyond Recreation.gov: after `v0.1.0`, separately authorized, with no version assigned.
- Signing and notarization are not planned for the versions up to `v0.7.1` (the README says the programs are not code-signed or notarized); `v0.8.0`'s installer investigation looks at Windows and macOS code signing and its costs (D93; `v0.7.0`'s until D169), and decides nothing by itself. Former text: §HU.
- Standalone single-file packaging is not planned (the archives are self-contained, not single-file or trimmed; D17).
