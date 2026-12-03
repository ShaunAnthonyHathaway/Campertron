# Current state

Authority: **the only current authority** for the repository and release state, the changes since the latest release, the roadmap position, the work authorized now, the deferred `v0.1.1` requirements, release blockers, open risks and roadmap boundaries. Where another document disagrees on one of these, this file applies and the other document is stale.

Last verified: 2026-12-03 UTC (after PR #205's completion, merged as `0922788`, its post-merge CI #482 and D163, phase 24's parity audit, §FG, with the hosted state checked again; each earlier verification is in its record, §FF back to §DE; former text: §FG). Update this file in the same pull request as any change it describes.

## Repository

- `master` is `v0.3.0`'s source commit `a357009` (tree `643e9df1…`; the merge of PR #149, the readiness check) plus the documentation after its publication, PR 14's site update and `v0.4.0`'s work since: its audit and decisions, phases 2 to 16b, the native transfer validation (D135), phase 17, the post-phase-17 validation (D137; §Changes on `master` since `v0.3.0`), and phase 18, Export and Import in the desktop GUI (D138), and phase 19, Export and Import in the web UI (D139), and TD-71's correction (D140), and phase 19a, the console's dual navigation (D141), and TD-72's correction (D142), and phase 20, Beam's design (D143; documents only), and phase 21a, Beam's protocol core (D147), and phase 21b, Beam's listener and sender (D148), and Beam's native validation (D149), and phase 22a, Beam's flow and the console's Beam (D150), and phase 22b, the desktop GUI's Beam (D151), with TD-74's test correction, and TD-75's tests-only correction (D152), and TD-75's and TD-76's in CI (D153).
  And phase 23, the web UI's Beam (D154), D155's investigation of CI #461, D156 to D159, PT3's findings corrected, and CI #468's and #474's tests (§EZ, §FC); PT3 is complete (§FD). Then phase 23a, TD-65 corrected (D160), and phase 23b, TD-66 corrected (D161). Then phase 23c's security checks (D162) and phase 24's parity audit (D163; no product change).
  This bullet's former text and its comparison of `v0.3.0` with `v0.2.0` moved unchanged to `history/validation/eh_v0.4.0.md` §EH, its next to §EK, §EL and §EM, then to `en_v0.4.0.md` §EN.
  The pull requests that made it, formerly listed here and in §Changes on `master` since `v0.2.0`, are in `history/validation/cz_v0.3.0.md` §DE. The Dockerfile's base is the ASP.NET Core runtime image with port 8790 (D85); `global.json` and the embedded database are unchanged since `v0.2.0`.
- The .NET validation baseline since D163, phase 24 (§FG): 5,570 tests (3,971 unit, 806 GUI, 793 web; inside `.github/test-network/run-contained.sh` 34 skipped: 30 Windows-only, four that run only in an isolated network namespace), 0 errors and 46 warnings at 46 sites (35 identities), 908 release-policy cases and 108 documentation-policy tests (in CI 107 and one skipped); from D162 (§FF) until then 5,500. Former text: §FG.
  The earlier baselines this list kept moved unchanged: from the `v0.2.0` release run to D111 to `history/validation/cz_v0.3.0.md` §CZ, from D112 to phase 7 to `history/validation/dj_v0.4.0.md` §DP, §DQ and §DR, phase 7a's to phase 12's to `history/validation/ds_v0.4.0.md` §DS to §DX.
  The numbers are in `build-and-test.md` §Current validation baseline, and the per-area checks in its §Recommended verification after changes.

## Latest release

- **`v0.3.0`, Latest and immutable:** the fourth stable version, published 2026-11-25 23:41:09 UTC (D79 to D114's `v0.3.0` work; §DE in `history/validation/cz_v0.3.0.md`).
- Tag `v0.3.0`: annotated, unsigned, object `5133b6312481dfdc3666b1b5af86d41a3c55db00` ("Campertron 0.3.0"), on commit `a357009c4bd308394a4d29dbc3b27008ec715da1` (tree `643e9df132de567952b5a27eff0fad833bb475fd`), the merge of PR #149.
- Release run #126 (45721452850): 29/29 jobs, attempt 1, no rerun. Before it, on the same commit: the candidate, Release dry run #124 (45712668361), which the maintainer tested personally and approved, and the pre-tag dry run #125 (45716979705).
- GitHub release 458769465: immutable, Latest, not a draft, `prerelease: false`; 17 assets (16 archives and `SHA256SUMS.txt`), all attested; body 20,408 bytes, SHA-256 `a714dabc8a1a9ed02c196f3a4b41b879bfa24c2a518f30a55afdc097546f0b70`.
- GHCR `ghcr.io/shaunanthonyhathaway/campertronconsole`: `0.3.0`, `0.3` and `latest` at `sha256:6979c57eb179fa3ee86246c885431eacd8a8fa012a5816ef5e9f98334abfd7d8` (`0.3` created, `latest` moved forward from `0.2.0`'s image, D59); `0.2.0` and `0.2` unchanged at `sha256:721d9e600b044baec385bfd4fb7d9cf3ad539b8033883fab91030e897c3e3e8f`, `0.1` and `0.1.1` at `f8e16a40…`, `0.1.0` at `38039d81…`.
- The earlier releases, `v0.1.0-beta.4` to `v0.2.0`, are immutable and no longer Latest (`history/README.md` §Release index); `v0.2.0` is release 454750256 (tag object `7f266602…` on `efe86d0`, body `6d40d88d…`, §BV).
- Published release notes, release bodies, assets and tags are immutable historical records. `v0.3.0` is final, like `v0.1.x` and `v0.2.0`: its tag, release, body, assets, attestations and GHCR tag `0.3.0` are never changed, and a fix is a new version. Never rewrite them, including `.github/release-notes/v0.1.0-preview.2.md`, `v0.1.0.md`, `v0.1.1.md`, `v0.2.0.md` and `v0.3.0.md`, unless a separately approved recovery action explicitly requires it.

## Changes on `master` since `v0.3.0`

The changes between `v0.2.0` and `v0.3.0`, formerly this file's section "Changes on `master` since `v0.2.0`", moved unchanged to `history/validation/cz_v0.3.0.md` §DE when `v0.3.0` was published. Since `v0.3.0`, forty product changes, each in an item below: phases 4 to 19, 19a, 21a, 21b, 22a, 22b, 23, 23a, 23b and 23c (Beam's core, network and flow, its three applications; TD-65's and TD-66's corrections, D160, D161; phase 23c's three security corrections, D162) and the native transfer validation (D135) and Beam's (D149), D137's and D138's Results menu in the console, TD-71's correction (D140), TD-72's (D142) the console's Ctrl+C at a question (D155), PT3's findings (D156 to D159); phases 2, 3 and 24 changed no behavior.
The items were shortened by §DT, §DU, §DV, §EC, §EF, §EG, §EI, §EJ and §FB, their former texts kept there; this paragraph's former text is in §FG (its earlier ones in §FF back to §EL):
- **The documentation after the publication of `v0.3.0`**: PR #150 (`36f791d`, merged as `6790e14`); §DE, its completion §DF.
- **PR 14, the site update after the publication** (D87, D101): PR #151 (`2b5589c`, merged as `f8a1471`); §DF, its completion §DG.
- **The `v0.4.0` Phase 0 audit** (D114 point 1; documentation only): PR #152 (`8b9fd93`, merged as `f0df884`); §DG, its completion §DH.
- **`v0.4.0`'s Phase 1 decisions** (D115; documentation only): PR #153 (`71c31b6`, merged as `7415ac2`); §DH, its completion §DI.
- **`v0.4.0`'s phase 2** (D116): PR #154 (`d6fcc7a`, merged as `201daeb`); §DI, its completion §DJ.
- **`v0.4.0`'s phase 3** (D117): PR #155 (`705e2d1`, merged as `47e5ddb`); §DJ, its completion §DK.
- **`v0.4.0`'s phase 4** (D118): PR #156 (`60de19c`, merged as `e71a48e`); §DK, its completion §DL.
- **`v0.4.0`'s phase 5** (D119): PR #157 (`740945c`, merged as `c395278`); §DL, its completion §DM.
- **TD-63's tests-only fix** (TD-63 resolved): PR #158 (`c033619`, merged as `1d12d0a`); §DM, its completion §DN.
- **TD-64's tests-only fix and D120's two `v0.4.0` defect plans** (TD-64 resolved): PR #159 (`6481a2f`, merged as `547ae84`); §DN, its completion §DO.
- **`v0.4.0`'s phase 6** (D121): PR #160 (`8257064`, merged as `be6b434`); §DO, its completion §DP.
- **`v0.4.0`'s phase 7** (D122): PR #161 (`4644150`, merged as `9a7e387`); §DP, its completion §DQ.
- **`v0.4.0`'s phase 7a** (D123): PR #162 (`befd762`, merged as `60792a2`); §DQ, its completion §DR.
- **`v0.4.0`'s phase 8** (D124): PR #163 (`3124593`, merged as `b23a6b9`); §DR, its completion §DS.
- **`v0.4.0`'s phase 9** (D125): PR #164 (`80af991`, merged as `077988f`); §DS, its completion §DT.
- **`v0.4.0`'s phase 10** (D126): PR #165 (`e933e77`, merged as `992f098`); §DT, its completion §DU.
- **`v0.4.0`'s phase 11** (D127): PR #166 (`b1b3fe7`, merged as `ab01beb`); §DU, its completion §DV.
- **`v0.4.0`'s phase 12** (D128): PR #167 (`64b359d`, merged as `724227d`); §DV, its completion §DW.
- **`v0.4.0`'s phase 13, PT1, and its two wording corrections**: PR #168 (`7d62e4f`, merged as `974eb4d`); §DW, its completion §DX.
- **`v0.4.0`'s phase 13, PT1's follow-up**: PR #169 (`6e7cabd`, merged as `83a7546`); §DX, its completion §DY.
- **TD-67's fourth occurrence and D129's plans**: PR #170 (`578b468`, merged as `cae7f30`); §DY, its completion §DZ.
- **PT1's console findings** (D130): PR #171 (`18fc5c8`, merged as `8034831`); §DZ, its completion §EA.
- **TD-68's test correction** (tests only): PR #172 (`c7245dc`, merged as `11a3b82`); §EA, its completion §EB.
- **`v0.4.0`'s phase 14** (D131): PR #173 (`12521b0`, merged as `a91c9c3`); §EB, its completion §EC.
- **The documentation housekeeping before phase 15**: PR #174 (`f19754e`, merged as `5487906`); §EC, its completion §ED.
- **`v0.4.0`'s phase 15, the settings-transfer design** (D132): PR #175 (`2932ccc`, merged as `7d497fe`); §ED, its completion §EE.
- **`v0.4.0`'s phase 16a, the transfer core's package** (the maintainer's approval of 2026-11-28, D133): PR #176 (`66aadff`, merged as `523b4fe`); §EE, its completion §EF.
- **`v0.4.0`'s phase 16b, the transfer core's apply** (D134): PR #177 (`f004ab0`, merged as `dcebfaa`); §EF, its completion §EG.
- **`v0.4.0`'s native transfer validation** (the maintainer's approval of 2026-11-28, D135): PR #178 (`a54324a`, merged as `c0ac067`); §EG, its completion §EH.
- **`v0.4.0`'s phase 17, Export and Import in the interactive console** (the maintainer's approval of 2026-11-28, D136): PR #180 (`86cf0cf`, merged as `315296d`); §EH, its completion §EI.
- **`v0.4.0`'s post-phase-17 validation** (the maintainer's approval of 2026-11-28, D137): PR #181 (`b2106f4`, merged as `98f54c8`); §EI, its completion §EJ.
- **`v0.4.0`'s phase 18, Export and Import in the desktop GUI** (the maintainer's approval of 2026-11-28, D138): PR #183 (`2a8c2f3`, merged as `8183ce2`); §EJ, its completion §EK.
- **`v0.4.0`'s phase 19, Export and Import in the web UI** (the maintainer's approval of 2026-11-29, D139): PR #184 (`096871d`, merged as `0134311`); §EK, its completion §EL.
- **TD-71's correction, the web UI's one identity of a handler** (the maintainer's approval of 2026-11-29, D140): no limit's number changed: PR #185 (`ee04b18`, merged as `7c45f0c`); §EL, its completion §EM.
- **`v0.4.0`'s phase 19a, the console's dual navigation** (the maintainer's approval of 2026-11-29, D141): PR #186 (`85b0cf1`, merged as `4c8578d`); §EM, its completion §EN.
- **TD-72's correction, the terminal at a signal's end** (the maintainer's approval of 2026-11-29, D142): PR #187 (`e00db71`, merged as `ed2ebdc`); §EN, its completion §EO.
- **`v0.4.0`'s phase 20, Beam's protocol and receiver design** (D143 to D146; documents only): PR #188 (`c5cd29b`, merged as `8437414`); §EO, its completion §EP.
- **`v0.4.0`'s phase 21a, Beam's protocol core** (D147): PR #189 (`6f96c51`, merged as `97cec66`); §EP, its completion §EQ.
- **`v0.4.0`'s phase 21b, Beam's listener and sender** (D148): PR #190 (`e2e3790`, merged as `156b5da`); §EQ, its completion §ER.
- **`v0.4.0`'s Beam native validation** (D149): PR #191 (`f54499d`, merged as `cb30af2`); §ER, its completion §ES.
- **`v0.4.0`'s phase 22a, Beam's flow and the interactive console's Beam** (D150): PR #192 (`2b6a03b`, merged as `832107f`); §ES, its completion §ET.
- **`v0.4.0`'s phase 22b, the desktop GUI's Beam, with TD-74's test correction** (D151): PR #193 (`47033f8`, merged as `a95a43a`); §ET, its completion §EU.
- **TD-75's tests-only correction, the web suite's browser and the network** (D152): PR #194 (`64213ff`, merged as `55d672c`); §EU, its completion §EV.
- **TD-75's and TD-76's corrections in CI** (D153): PR #195 (`8a303b1`, merged as `de76d6d`); §EV, its completion §EW.
- **`v0.4.0`'s phase 23, Beam in the web UI** (D154): PR #196 (`7b85386`, merged as `86fb6e4`); §EW, its completion §EX.
- **CI #461's investigation, the web suite's hang evidence and watchdogs, Release dry run #190's three test defects and the console's Ctrl+C at a question** (D155): PR #197 (`8c40ba1`, merged as `0409d2e`); §EX, its completion §EY.
- **PT3's five product findings corrected** (Microsoft 365 Copilot's approval of 2026-12-02, D156): PR #198 (`050c66e`, merged as `3e3725d`); §EY, its completion §EZ.
- **Post-merge CI #468's failing test of phase 22a, the delivery's sentence waited for whole** (tests only): PR #199 (`ccf32d6`, merged as `8043781`); §EZ, its completion §FA.
- **PT3's finding F-06 corrected, the desktop receiver's status after a sender of another version** (D157): PR #200 (`ddfa576`, merged as `32d2bad`); §FA, its completion §FB.
- **PT3's human-review findings HR-01 and HR-02 corrected** (D158, D130 amended): PR #201 (`6ce9524`, merged as `c512261`); §FB, its completion §FC.
- **PT3's HR-02-R1 and post-merge CI #474's containment test corrected** (D159, D158 clarified; the test tests only): PR #202 (`8776e18`, merged as `20d2863`); §FC, its completion §FD.
- **`v0.4.0`'s phase 23a, TD-65 corrected: consecutive stays across campsites by default, Stay at one campsite without moving** (D160): PR #203 (`dc8384d`, merged as `45bb3b0`); §FD, its completion §FE.
- **`v0.4.0`'s phase 23b, TD-66 corrected: New search writes the blank search in every host** (D161): PR #204 (`e487a71`, merged as `39eb500`); §FE, its completion §FF.
- **`v0.4.0`'s phase 23c, the final security checks and the release disposition of the remaining security and operational risks** (D162; #65 answered): PR #205 (`713d4b4`, merged as `0922788`); §FF, its completion §FG.
- **`v0.4.0`'s phase 24, the cross-interface capability and parity audit** (D163; tests and documents only): PR #206; §FG.

Each merge is recorded by the pull request after it, in the record after that pull request's own: PR #151's, with its Pages publication and the live site, in §DG, and so on to PR #205's in §FG; PR #206's is still to be recorded. This line's former list moved unchanged to `history/validation/dz_v0.4.0.md` §EE on 2026-11-28.
README and site (D87): they describe the published `v0.3.0`; their update for `v0.4.0`'s features (the desktop GUI's monitoring, guided setup, Export and Import and Beam; the web UI's Export and Import and Beam; the console's `--interactive`, `--help`, menus, arrows and Beam; D160's stays across campsites; D161's blank New search) is scheduled: the README with `v0.4.0`'s documentation (phase 25), the site after `v0.4.0`'s publication, each with its own approval. This line's former text: §FE, then §FF.

Website sync (D87): PR 14 (PR #151, §DF) met its obligations (§CR as §CZ and §DE amend it); this line's former text: §EX.
Kept: version-free and unpromoted until `v1.0.0`, contact through GitHub Issues, the non-affiliation (now the README's words, "not affiliated with or endorsed by Recreation.gov"). Its merge published it through `pages.yml` (Pages run #2, §DG). To review in a later change of its own scope (not the site): the image's description label, which still describes the headless monitoring only.

## Roadmap position

- Steps 1 to 8 are complete (`history/decision-log.md` §Roadmap; `history/roadmap-and-status.md`).
- **Step 9, the AI-context consolidation, is complete** (closed on 2026-11-18 by the maintainer's decision, PR #92; `history/README.md` §Planned phases). This bullet's account of its phases and the history of the checker's warnings moved unchanged to `history/validation/dz_v0.4.0.md` §EC on 2026-11-28; how the checker runs in CI is `.github/docs-policy/README.md` §In CI.
- Step 9's pull requests: Phase 1 (PR #84), Phase 2 (PR #86), Phase 3 (PR #87), Phase 4 (PR #88) and Phase 5 (PR #89), its follow-up (PR #90) and CI integration (PR #91), and the closure (PR #92); their records are in `history/validation/ba_v0.1.1.md` §BI (the changes between `v0.1.0` and `v0.1.1`) and `history/README.md`.
- **Phase 6 is optional and deferred:** stronger live enforcement, such as a Claude Code hook or deny rule for real user-data paths. It has not begun and is not rejected; it stays available, with its own approval. This line's former text: §FF.
- **Step 10, `v0.1.1`, is complete** (published 2026-11-18; §BI; TD-56, TD-57 and TD-58 resolved). Former text: §EE.
- **`v0.2.0` (2026-11-22, §BV) and `v0.3.0` (2026-11-25, §DE) are published, and the campertron.com landing page (D76) is COMPLETE** (§BZ; served from `site/` on `master` by `pages.yml`, D78: a merged change to `site/**` is a publication). Former texts: `eh_v0.4.0.md` §EH, `eu_v0.4.0.md` §EU, then §FF.
- **`v0.4.0`'s Phase 0 audit and Phase 1 are done** (§DG; D115, §DH): the capability matrix and the plan, its phases bound by `v0.4.0-plan.md` §Phase 1's decisions; Beam last, with a mandatory checkpoint after its design (#64), passed (D145). Former text: §EU.
- **Phases 2 to 12 are done** (D116 to D119, D121 to D128; §DI to §DL, §DO to §DV): the shared monitoring control and guided setup, the desktop GUI's monitoring and guided setup (business-rules-gui §41, §42), the console's `--interactive` and `--help` (every other argument still ignored, open question #66) and its menus, no lead at its start (#67, D130). This bullet's former text moved unchanged to `history/validation/dz_v0.4.0.md` §EE on 2026-11-28, its later text to §EX.
- **Kept from those phases:** open question #65 is answered and corrected (D162, §FF; D118's handling).
  The Windows job's class list names neither the shared controller's and orchestration's tests nor the interactive console's library tests but phase 17's (`test-coverage.md` §Platforms lists them): their native Windows run waits for a separately approved workflow pull request. Since D137 (§EI) the job runs phase 17's `InteractiveTransferTests` and `TransferFlowTests` natively. Former text: §FC.
- **D120** (§DN): both defects are corrected in `v0.4.0`: stays across campsites by default (TD-65: D160, §FD) and a blank New search (TD-66: D161, §FE). What follows them: the security checks (done: D162, §FF), the parity review, the documentation, the personal tests, the readiness and the candidate (`v0.4.0-plan.md` §Defect corrections and the release sequence). This bullet's former text: §FE, then §FF.
- **Phases 13 to 15 are done** (§DW to §EB, D130; D131, §EB; D132, §ED): PT1 passed, the no-argument menu's Search runs on `CampsiteSearch` (`GetWebApiData` stays the monitoring's), and the settings transfer is designed (`v0.4.0-settings-transfer.md`). `Email.yaml`'s 0644 on Linux stays TD-49's. The PT1 folder stays until its cleanup is approved. This bullet's former text: `dz_v0.4.0.md` §EG, then §FF.
- **Phase 16a, the transfer core's package, is done** (D133, §EE; ER-46, business-rules-settings §44); **Phase 16b, the transfer core's apply, is done** (D134, §EF; ER-47, business-rules-settings §45); **The native transfer validation is done** (D135, §EG; ER-28, ER-46); **Phase 17, Export and Import in the interactive console, is done** (D136, §EH; ER-45, business-rules §43); **The post-phase-17 validation is done** (D137, §EI; ER-37, ER-45, ER-46); **Phase 18, Export and Import in the desktop GUI, is done** (D138, §EJ; ER-06, ER-46, ER-47, business-rules-gui §46). These six bullets' former text: `eh_v0.4.0.md` §EK (the 16a bullet's before it: `dz_v0.4.0.md` §EF); this line's: §FF.
  TD-69 and TD-70 are resolved (D135: the self-test on every release target, the apply's Windows tests natively). `--transfer-selftest` stays an internal exact-match release-validation command: not in `--help`, not a user workflow, not in the interactive console. This line's former text: §FF.
  D137 kept the desktop GUI's and the web UI's Results tab unchanged (the console's Results menu). The console's six pseudo-terminal tests stay Linux-only.
- **Phase 19, Export and Import in the web UI, is done** (D139, §EK; ER-38, ER-46, ER-47, business-rules-settings §47): the web UI's Export and Import over the shared core, with the upload's own limit; TD-71 corrected after it (D140, §EL). Former text: §EL.
- **PT2 passed, and phase 19a, the console's dual navigation, is done** (PT2: §EM, Linux x64 only; phase 19a: D141, §EM; ER-45, business-rules §43): Up and Down mark a numbered choice where the terminal can show it, a number works everywhere; TD-72 corrected after it (D142, §EN). Former text: §ET.
- **Phase 20, Beam's protocol and receiver design, is done** (D143, §EO; `v0.4.0-beam.md`; documents only; #61 and #62 answered). Former text: §ET.
- **Open question #64 is answered** (D145, 2026-11-30): Beam stays in `v0.4.0`, Export and Import the fallback. Former text: §ET.
- **Phase 21a, Beam's protocol core, is done** (D147, §EP; ER-48, business-rules-settings §48): protocol 1 in the library (`function/Transfer/Beam`), with known-answer vectors. Former text: §ET.
- **Phase 21b, Beam's listener and sender, is done** (D148, §EQ; ER-49, business-rules-settings §49): `Beam/Network`, loopback by default. This bullet's former text moved unchanged to `history/validation/en_v0.4.0.md` §ES, and then to §ET.
- **Beam's native validation is done** (D149, §ER; ER-28, ER-48): TD-73 resolved. This bullet's former text moved unchanged to `history/validation/en_v0.4.0.md` §ES, and then to §ET.
- **Phase 22a, Beam's flow and the interactive console's Beam, is done** (D150, §ES; ER-50, business-rules-settings §50, business-rules §43). Former text: §EV.
- **Phase 22b, the desktop GUI's Beam, is done** (D151, §ET; ER-50, business-rules-gui §46); TD-74 corrected with it. Former text: §EV.
- **TD-75 and TD-76 are resolved** (D152, §EU; D153, §EV; ER-51): every runtime run, CI's included, contained, nothing beyond loopback counted. Former text: §EW.
- **Phase 23, the web UI's Beam, is done** (D154, §EW; ER-50, business-rules-settings §51): accepted complete on 2026-12-02 UTC (§EY). Former text: §EZ.
- **PT3 is complete** (§FD; D145): 771 of 774 automated checks passed, 3 not applicable (§FB), and the maintainer's fresh human review passed; Microsoft 365 Copilot accepted it on 2026-12-03 UTC.
- **Phase 23a, TD-65's correction, is done** (D160, §FD; ER-01, business-rules §4): stays across campsites by default, `stayAtOneCampsite` the option.
- **Phase 23b, TD-66's correction, is done** (D161, §FE; ER-14, business-rules-gui §18): every New search writes the blank search, at once and create-only.
- **Phase 23c, the final security checks, is done** (D162, §FF; `v0.4.0-security-disposition.md`): each finding, SF-01 to SF-24, has a status; #65 answered (ER-18), the console's control characters replaced (ER-13), a `campgroundID` of path or address characters refused (ER-20); #66, TD-49, TD-54, TD-59, TD-67 and the new TD-77 stay open, none blocking.
- **Phase 24, the cross-interface parity audit, is done** (D163, §FG; `v0.4.0-parity-audit.md`): no blocker, no major defect, no product change; 32 differences classified (PA01 to PA32); TD-78 new (the desktop GUI does not say whether the two environment variables are set: later work); TD-67's evidence collected, not closed.
- Authorized now (D163, Microsoft 365 Copilot's instruction of 2026-12-03, after phase 23c's acceptance): phase 24, the cross-interface parity audit with the corrections its product-fix gate allows (none was needed), in one pull request with §FG's records (PR #206, open), its merge, post-merge check and cleanup; then stop. Phase 25, the readiness audit, a candidate, a tag, a release or a publication are not authorized and not begun. Former lines: §FG.
  The earlier authorizations, from phase 16b's to phase 22's, moved unchanged, each to the record after its own (§EG to §ET); this line's list of them moved unchanged to §FA.
- Next, each with its own approval: phase 25 (`v0.4.0-plan.md`; its documentation obligations: `v0.4.0-parity-audit.md`); Beam's step in the image's smoke test and the port's documentation (D154 (9)); the containment for `release.yml`'s verify job, if wanted (D153 (6)). Former line: §FG. Owed before the `v0.4.0` candidate: phase 25 with the final readiness audit, TD-67 decided there (its evidence: §FG), and a complete Release dry run (Release #186, #188 and #189 were infrastructure-incomplete, §EX; #195's and #197's macOS arm64 smoke test had no runner, §FB, §FD).
  Owed to `v0.4.0`'s release-note phase: the generated notes' "linux-arm … is not run in CI" superseded by the maintainer's sentence, "The Linux ARM build is exercised under pinned QEMU user-mode emulation during release validation. This is compatibility evidence, not native-hardware testing."
  Each also needs its own approval: any DNS record or Cloudflare setting, a change of the `github-pages` environment or of Pages' settings, any other repository setting, a site change (its merge publishes it; D87), any dispatch or rerun, tags, releases, GHCR, rulesets and hosted settings, any workflow change, a release candidate, any change of the icon's approved design (ER-41), step 9's Phase 6, other notification providers and TD-60's split.

## The `v0.3.0` release

Published on 2026-11-25 (§DE). This section's text (its scope, what was not in it and its gates) moved unchanged to `history/validation/dz_v0.4.0.md` §EA on 2026-11-28, to keep the core below its limit.

## The `v0.2.0` release

Published on 2026-11-22 (§BV). This section's text (its scope, what was not in it and its gates) moved unchanged to `history/validation/ds_v0.4.0.md` §DY on 2026-11-27, to keep the core below its limit with D129's roadmap.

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

- No release is being prepared: `v0.3.0` is published. TD-65 and TD-66 (D120), which blocked the next release's readiness and candidate, `v0.4.0`'s, are resolved (D160, §FD; D161, §FE). TD-71, which the maintainer's instruction of 2026-11-29 made block that candidate too, is resolved (D140, §EL). TD-69 and TD-70 are resolved (D135, §EG). TD-73, which blocked that candidate, is resolved (D149, §ER); no other technical-debt item blocks a release. PT3's findings F-01 to F-06 are corrected (D156, D157; §EY, §FA), and its human review's HR-01 and HR-02, which D158 made `v0.4.0` defect corrections blocking its acceptance, by PR #201 (§FB), and HR-02-R1, which D159 made one too, by PR #202 (§FC); PT3, required before the candidate (D145), is complete (§FD). Phase 23c found no candidate blocker (D162, §FF), nor did phase 24 (D163, §FG). Former text: §FG.

## Open risks

- **The new notification paths met only stand-ins:** the SMTP password's sources (D66) and ntfy (D67) were validated against loopback stand-ins only; the maintainer's personal tests of 2026-11-22 passed email, ntfy and the container (§BV). Its full account moved unchanged to `history/validation/en_v0.4.0.md` §EQ.
- **TD-49, unresolved:** `Email.yaml` can keep the SMTP password in plain text (a password file or `CAMPERTRON_EMAIL_PASSWORD` keeps it out, D66), `Ntfy.yaml` keeps ntfy's topic, and the README's container recipe makes the settings folder writable by every local user; the choice is the maintainer's (#10, #27, #45). Accepted for `v0.4.0` (D162). Its full account: `eu_v0.4.0.md` §EU; this line's former text: §FF.
- **The monitoring lock's platforms (open question #49):** run on Linux and natively in CI's Windows job. On macOS .NET takes the same advisory lock as on Linux, with another error number; not run. Its full account moved unchanged to `history/validation/eu_v0.4.0.md` §EU.
- **Web mode (D92 to D110; open questions #50 to #52):** HTTP only, for a trusted home network or HTTPS through a reverse proxy; run on Linux and in headless Chrome only, natively elsewhere only as the release smoke test. Its full account moved unchanged to `history/validation/en_v0.4.0.md` §EP. This bullet's later text moved unchanged to `history/validation/eu_v0.4.0.md` §EU.
- **The notification re-arming (D104; §CO):** synthetic months and recording transports only, on Linux; a reopening of a night not checked stays missed until a check sees it unavailable. Its full account: §EM; this line's former text: §EX.
- **The desktop GUI's monitoring (D118; §DK):** run on Linux only (the headless suites, one real smoke test under KWin); a check still sending after the bounded stop at a close is cut off, its deliveries unrecorded. Its full account: §EM; this line's former text: §EX.
- **The desktop GUI's guided setup (D119; §DL):** Linux only (the headless suites with stand-ins, one smoke test under KWin). Its full account: §EM; this line's former text: §EY.
- **The interactive console (D121 to D128, D130, D158; §DO to §DV, §DZ, §FB):** Linux only (unit tests and pseudo-terminals); no Windows or macOS terminal, screen reader or real server. Its full account: §EO; this line's former text: §FE.
- **Beam (D143 to D154; §EO to §EW):** the core, listener, sender and flow all three applications use ran on Linux x64, natively on Windows x64 and as the self-test on every release target; no real network, other browser, reverse proxy, published port, real window, Windows or macOS terminal or screen reader (`v0.4.0-beam.md` §Residual risks). Its former text: §FC, then §FF.
- **CI #461's hang (D155, §EX):** once a web test made no progress for ten minutes, its dump not kept; no cause proven, none claimed; since D155 watchdogs write evidence within minutes, kept by CI after a failure. This line's former text: §FF.
- **TD-67, intermittent timing symptoms in tests (§DQ to §DY, §EW, §EX, §FF):** six occurrences, each corrected in its test or its test support (tests only), CI #459's by an inferred mechanism; open, blocking nothing, revisited at the `v0.4.0` readiness. Its full account: `en_v0.4.0.md` §EQ; this line's former text: §EW, then §FF.
- **The no-argument Search on the shared search (D131, §EB):** Linux only, never against recreation.gov. Its full account: §ER; this line's former text: §EY.
- **Consecutive stays across campsites (D160, §FD):** synthetic months on Linux x64 only; the GUI headless, the web UI in headless Chrome, the console scripted; no person has read a stay's words yet.
- **The blank New search (D161, §FE):** Linux x64 only (the GUI headless, the web UI's test host, the console scripted); with `outputTo: Console` an enabled blank search clears the folder's notice, its own warning saying that it is skipped (TD-77).
- **Phase 23c (D162, §FF):** its corrections ran on Linux x64 only (the error kinds' Windows numbers by a tested function, on no Windows machine); the six sentences are new words of every form; the accepted residual risks are `v0.4.0-security-disposition.md`'s.
- **Phase 24 (D163, §FG):** Linux x64 only (the GUI headless, the web UI's test host, the console scripted); its accepted differences: `v0.4.0-parity-audit.md` (PA16 to PA32); TD-78 open, not blocking.
- **The settings-transfer package (D133, D135; §EE, §EG):** in-memory packages and temporary folders only; linux-arm only emulated (QEMU user mode, Ubuntu 26.04's armhf OpenSSL), win-x86 only on 64-bit Windows and no GUI archive's process. Its full account: §ER; this line's former text: §FE.
- **The settings-transfer apply (D134, §EF):** temporary folders on Linux x64 and Windows x64 only; nothing of it ran on macOS or Windows Arm64; a killed process leaves each file complete, old or new, and nothing repairs it (no journal, D132). Its full account: §EQ; this line's former text: §FE.
- **The desktop GUI's Export and Import (D138, §EJ):** the headless GUI suites on Linux only. Its full account: §ER; this line's former text: §EY.
- **The web UI's Export and Import (D139, §EK):** the web suites on Linux only. Its full account: §ER; this line's former text: §EY.
- **The handler's one identity (D140, §EL):** tested on Linux only, this build's Razor Pages selector the oracle; no Windows job runs the web suites; no reverse proxy tried (one that merged query keys could make an address a refused one).
- **PT2 (§EM):** passed on Linux x64 only: no native Windows or macOS transfer, no Safari or WebKit, no real reverse proxy, no screen reader. Its full account moved unchanged to `history/validation/en_v0.4.0.md` §ER.
- **The console's dual navigation (D141, §EM):** Linux only; TD-72 is corrected (D142). Its full account: §ER; this line's former text: §EY.
- **The terminal at a signal's end (D142, §EN):** Linux only; a Windows console's close, logoff or shutdown neither changed nor tested. Its full account: §ER; this line's former text: §EY.
- **The console's Export and Import (D136, §EH):** its unit tests ran on Linux and, since D137 (§EI), natively on Windows x64; the real console on Linux pseudo-terminals only; a Windows console's close during an apply can be cut as a kill (ER-47). Its full account: §EQ; this line's former text: §FE.
- **The GUI's responsive layout and page-aware widths (D106, D107, D158, D159; §CS, §CT, §FB, §FC):** Linux only, D158's and D159's on Avalonia's headless platform only; no Windows or macOS window, no screen reader. Its full account: §EN; this line's former text: §FE.
- **The app icon's platforms (D101):** no Windows or macOS machine displayed it; on Linux the window carries one 128 px image. Its full account: §EM; this line's former text: §EX.
- **Open question #43, the refresh's free space:** the refresh checks no free space before it starts; the measured peak (§BD) is in the README. An accepted known limitation; a check is the maintainer's product decision. This line's former text: §FF.
- **The tests and the network (§ET to §EV, §FC):** TD-74 to TD-76 are resolved (D151 to D153); what remains is §EV's: Chrome's four own requests, refused or cancelled; `release.yml`'s verify job without the containment; CI's AppArmor window; Linux only; since D159 the containment's DNS test sends its own probe. Its full account: `eu_v0.4.0.md` §EV; this line's former text: §FC, then §FF.
- **Timing checks and PT1's automation:** no open risk of their own (TD-62 resolved, §DB; PT1 passed, §EB; their bullets: `eh_v0.4.0.md` §EH). An unrelated failure is still a stop for the maintainer's approval of a rerun, never a silent one. This line's former text: §FF.
- **The automatic restart's platforms:** run in a real window only on Linux under KWin (§BD); elsewhere only its launcher resolved by the native smoke tests; a point of the candidate's personal test. Its full account: §EN; this line's former text: §EX.

## Roadmap boundaries

- The roadmap after `v0.2.0` (D76, 2026-11-22), each item started only with its own approval; previous releases stay as they are:
  a campertron.com landing page after `v0.2.0`, live but not promoted, with no app version (**COMPLETE**, published on 2026-11-23 UTC, §CA: §Roadmap position); `v0.3.0` a self-hosted web UI in the browser with the unified app icon (**PUBLISHED** on 2026-11-25, §DE: §Roadmap position); these two items' former text, with the icon's addition and the maintainer's description of `v0.3.0` of 2026-11-22, moved unchanged to `history/validation/dz_v0.4.0.md` §EC on 2026-11-28;
  `v0.4.0` application parity and settings mobility (D114, the maintainer's approval of 2026-11-25; it extends D76's Beam settings and D95): the capability matrix's audit, then reviewed pull requests through shared services; each application exports, imports, sends and receives by itself, secrets left out by default (`v0.4.0-plan.md`, `v0.4.0-settings-transfer.md`, `v0.4.0-beam.md`). Former text: §EU.
  Export and Import (D132, `v0.4.0-settings-transfer.md`: the topic a secret, `Web.yaml` never transferred, outputTo gated, a package with a secret encrypted, no noninteractive command) and Beam (`v0.4.0-beam.md`) are in all three applications (D136, D138, D139; D150, D151, D154). This line's former text: §FF.
  What each application gets is `v0.4.0-capability-matrix.md`'s; the complete record is D114's. Former text: §EU.
  D120 adds two defect corrections of existing behavior, after the feature phases and before the readiness (TD-65: stays across campsites by default; TD-66: a blank New search), `v0.4.0`'s, not `v0.5.0`'s;
  `v0.5.0` a thorough inspection of the search results' accuracy and efficiency; `v0.6.0` other notification providers (generic webhooks, Gotify, Apprise, Discord, Telegram, Pushover and others); in the `v0.6` line, its number not assigned (D144, a plan only, `roadmap-plans.md`): an optional desktop GUI action that starts and manages the local web UI, on this computer only by default.
  `v0.7.0` installers (D93, the maintainer's approval of 2026-11-22): a console-based installer for `CampertronConsole` and a single-file Avalonia installer for `CampertronGUI`, after a read-only investigation (its scope: D93's record); since D129 its installer offers "Automatically check for Campertron updates", unchecked on a fresh installation with nothing remembered (`roadmap-plans.md`). Former text: §EX.
  `v0.8.0` operational resilience (D103, the maintainer's decision of 2026-11-24): backup and restore, operational health, diagnostics, an event history, a preflight and polish; then, with no version of its own, the Unraid Community Applications milestone. Former text: §EX.
  `v0.9.0` stabilization (D103): contracts, upgrade and rollback, endurance, a compatibility matrix, the final security, usability and accessibility audits and a formal `v1.0` readiness audit; `v1.0.0`: its blockers resolved, the publication, Unraid availability and the public announcement. Former text: §EX.
  The public announcement is at `v1.0.0` (D103; D93's "at `v0.6.0` at the earliest, perhaps after `v0.7.0`" and "1.0 is defined only when its planning begins" are superseded); until then the site stays version-free and unpromoted (D87). Nothing of D103 is started. After it, tentative (D129, `roadmap-plans.md`): `v1.1.0` calendar and date selection (ConsoleCalendarGenerator after its verified 2.0, else that part in `v1.2.0`), `v1.2.0` Updates and Distribution Management (checks only with consent). Later, with no version assigned (D79): a built-in HTTPS server, several users, an installable web app (the desktop GUI's guided path is `v0.4.0`'s since D114).
- No third preview (no `preview.3`); no website work beyond the landing page above and its updates under the Website sync rule (D87: version-free and unpromoted until the public announcement; a site update for unreleased features merged only after that release).
- Campsite providers beyond Recreation.gov: after `v0.1.0`, separately authorized, with no version assigned.
- Signing and notarization are not planned for the versions up to `v0.6.0` (the README says the programs are not code-signed or notarized); `v0.7.0`'s investigation looks at Windows and macOS code signing and its costs (D93), and decides nothing by itself.
- Standalone single-file packaging is not planned (the archives are self-contained, not single-file or trimmed; D17).
