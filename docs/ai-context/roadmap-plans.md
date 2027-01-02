# Later roadmap plans and the order after `v0.7.0`: `v0.6.0` Parity Sync, the Unraid Community Applications milestone, `v0.7.0`'s desktop-managed web interface, `v0.8.0`'s update-check preference, `v1.2.0`'s date pickers, `v1.3.0`'s updates

Authority: current. This file is the current authority for the order after `v0.7.0` (D202) and for three plans the maintainer approved and D129 records: the installer's update-check preference (`v0.8.0`'s since D169, `v0.7.0`'s before), the calendar and date selection (`v1.2.0`'s since D202, `v1.1.0`'s before), and Updates and Distribution Management (`v1.3.0`'s since D202, `v1.2.0`'s before). It holds their scope, defaults and boundaries. Since D144 (2026-11-29) it also holds the maintainer's plan for a desktop-started web UI, which D169 (2026-12-05) places in `v0.7.0`, and since D169 the scope of `v0.6.0`, Parity Sync. Since D184 (2026-12-08) it also holds the place and the boundaries of the Unraid Community Applications milestone, which has no version; since D187 (2026-12-09) that milestone's scope, decisions and plan are `unraid-ca-plan.md`'s, and since D188 (2026-12-09) the patch release `v0.6.1` that the milestone's proven container Beam defect requires is `v0.6.1-plan.md`'s.
`current-state.md` §Roadmap boundaries places them in the roadmap. But for `v0.6.0`'s merged pull requests, nothing of them is implemented or authorized: each version and the milestone start only with their own approval, and a plan here is not a decision about anything it leaves to its investigation.

## The order after `v0.7.0`

The maintainer's decision of 2026-12-16 (D202), which answers open question #68. Each version starts only with its own approval, and nothing later is pulled forward.

| Version | What | Its scope |
|---|---|---|
| `v0.7.1` | Shared notification infrastructure and Pushover | `v0.7.1-plan.md` (D202); **published** on 2026-12-22 (§IJ) |
| `v0.7.2` | Notifications to OpenClaw and to a generic webhook | `v0.7.2-plan.md` (D211, 2027-01-01), after a change for every provider, a failed send that never stops the monitoring (D212); PR 1, PR 2, that change, PR 3, OpenClaw in the library, PR 4, its settings in the interfaces (D213), PR 5, the webhook (D214), PR 6, both in Export, Import and Beam, PR 7, the guides and examples, its readiness, candidate #288, accepted (D215), and its curated notes (D216) are made |
| `v0.8.0` | Installer and distribution foundations | D93, D169; §`v0.8.0` installer design: the update-check preference |
| `v0.9.0` | Operational resilience | D103; `current-state.md` §Roadmap boundaries |
| `v0.10.0` | Stabilization and formal 1.0 readiness | D103; `current-state.md` §Roadmap boundaries |
| `v1.0.0` | The stable milestone | D103; `current-state.md` §Roadmap boundaries |
| `v1.1.0` | Unassigned | None; no work is invented for it |
| `v1.2.0` | Date-picker controls and, potentially, ConsoleCalendarGenerator's integration | §`v1.2.0` calendar and date-selection improvements (tentative) |
| `v1.3.0` | Updates and Distribution Management | §`v1.3.0` Updates and Distribution Management (tentative) |

- **What changed:** the numbers of D129's two last plans, and `v0.7.1`'s place. Their scope, defaults, consent rules and dependencies are D129's and D169's, unchanged.
- **Other notification providers** are not planned: none unless users request it or the maintainer explicitly approves it. No list of them is kept, and none has a version. The maintainer approved two on 2027-01-01, OpenClaw and a generic webhook, for `v0.7.2` (D211), between `v0.7.1` and `v0.8.0`.
- **Without a version:** the public announcement (D169).

## `v0.6.0` Parity Sync

D169 (Microsoft 365 Copilot's instruction of 2026-12-05) gave this scope. Since D180 (2026-12-07) its audit is accepted and its plan, with the findings, the decisions and the scope lock, is `v0.6.0-plan.md`, the current authority for it. Its four pull requests are merged (D180 to D183; what each changed: `v0.6.0-plan.md`; every finding's final disposition: `v0.6.0-parity-record.md`); it is not released: its candidate, its tag and its publication each need their own approval (`v0.6.0-readiness.md`, `v0.6.0-candidate-testing.md`).
- **What:** practical parity across the console, the desktop GUI, the web UI and the shared services: each capability reachable in every interface that offers it.
- **The files' work:** create, edit, validate, save, reload and revert alike.
- **Shared:** the same defaults and the same persistence.
- **Consistent:** Search, Monitoring, Results, the notifications, Export, Import and Beam.
- **Alike too:** lifecycle, cancellation, accessibility, responsive behavior, wording, security and tests.
- **Practical, not visual:** parity of what a person can do, not a forced visual identity.
- **Kept:** the traditional console without arguments stays distinct where it is approved so (`--classic`, D166).

## The Unraid Community Applications milestone

The maintainer's sequencing decision of 2026-12-08 (D184): the milestone comes immediately after `v0.6.0` and before `v0.7.0`. Until D184 it followed `v0.9.0` (D103, D169). It has no version of its own. Its read-only audit is done (2026-12-09, record §GL), and D187 locks its scope, decisions and gates in `unraid-ca-plan.md`, the authority of its plan. Since then (record §GM) its template repository exists and its Phases A to C passed; its Phases D and E stopped on a proven container Beam defect, so the milestone is paused until the patch release `v0.6.1` corrects it (D188; §`v0.6.1`: container-aware Beam, below). Nothing is submitted, and each later gate needs its own approval.
**Complete** since 2026-12-13 (record §HF): after `v0.6.1`'s publication the template gained its optional Beam receiving port (D194), Phases D and E passed on Unraid 7.4.1, and the one submission (1133, `auto_approved`) was listed by the next catalog build, each with its own approval. `v0.7.0` is next.
- **Why here:** the work planned for `v0.7.0`, `v0.8.0` and `v0.9.0` does not appear to add value that listing and operating the existing Campertron container through Unraid Community Applications requires.
- **What, at a high level only:** an audit of the current container's suitability and of Community Applications' current requirements; the template; tests of the installation, of the configuration and its persistence, of the networking, of the update behavior and of normal operation; the application's preparation and its submission.
- **Unversioned:** it is not a Campertron version, and no application version is invented for it.
- **Not during `v0.6.0`:** nothing of it began while `v0.6.0` was in work; its exact scope and its prerequisites were defined after `v0.6.0` was complete, by D187 (`unraid-ca-plan.md`).
- **Separately approved:** its submission and its publication each need their own explicit approval.
- **A container defect it finds:** the smallest appropriate product fix or a patch release, never a feature. One is proven: receiving by Beam in a bridge container; its patch release is `v0.6.1` (D188).
- **Nothing pulled forward:** `v0.7.0`'s, the installers', operational resilience's or a later version's features join it only with evidence that they are genuine prerequisites.
- **The order after it** (unchanged by its completion): `v0.7.0` Desktop-managed Web interface, `v0.8.0` Installer and distribution foundations, `v0.9.0` Operational resilience, `v0.10.0` Stabilization and formal 1.0 readiness, `v1.0.0`; the public announcement stays without a version and may come after `v1.0.0` (D169).

## `v0.6.1`: container-aware Beam

The maintainer's approval of 2026-12-09 (D188), after Microsoft 365 Copilot's review of the read-only design report: a focused patch release for the container Beam defect the Unraid milestone's Phases D and E proved. Its scope lock, its approved design, its pull requests and their locks, its test plan, its release validation and its gates are `v0.6.1-plan.md`'s. Its library part is merged since §GN and its adapters, container metadata, documentation and release smoke test since §GO; its readiness is assessed since §GP (`v0.6.1-readiness.md`); its candidate #240 is superseded by D189's Send settings by Beam correction (§GQ), a new candidate is required, and it does not exist as a release.
- **Why a patch release:** D184's rule for a container defect the milestone finds. It is inside the Unraid milestone, before `v0.7.0`, and it is not `v0.7.0` work.
- **What:** in a container only, a Beam receiver binds a wildcard on the fixed container TCP port 8791 and shows an advertised address and host port instead of a Docker-internal address; the image declares 8791/tcp; the Unraid template publishes a "Beam receive port" (since D194, §HF, "Beam receiving", optional). The native interfaces are unchanged.
- **Nothing renumbered or redefined:** `v0.7.0` stays the desktop-managed web interface, next after the Unraid milestone completes (since §HF complete, so `v0.7.0` is next); `v0.8.0` and later stay as they are; nothing of them is pulled forward.
- **Separately approved:** each step of its sequence, from the library pull request to the publication, and after it the template's change, the tests on Unraid and the submission.

## `v0.7.0` Desktop-managed Web interface

The maintainer's roadmap item of 2026-11-29 (D144), placed in `v0.7.0` by D169 (2026-12-05; before it in the `v0.6` line without a number); since D184 it follows the Unraid Community Applications milestone. A plan only: nothing of it is implemented, and it starts only with its own approval and its own investigation.
Since D195 (2026-12-13, §HG) its investigation is done and its scope locked: its seven decisions, its architecture (the web UI in the desktop GUI's own process), its invariants and its six pull requests, each with its own approval, are `v0.7.0-plan.md`'s, which keeps every requirement below. Nothing of it is implemented yet.
**Published** as `v0.7.0` on 2026-12-15 (§HQ): every requirement below was met (`v0.7.0-readiness.md` §D144's requirements on `master`). The two lines above stay as they were written.
- **What:** an optional action of the desktop GUI that starts the local Campertron web UI and manages it.
- **Where it listens:** on this computer only by default; listening on the network requires a deliberate configuration first.
- **The browser:** the default browser is opened once the web UI is ready.
- **Its state:** the desktop GUI shows starting, running, stopping and failure.
- **One host:** it prevents duplicate hosts and port conflicts.
- **The end:** its shutdown is coordinated with the desktop GUI's.
- **Protection:** credentials, tokens, paths and secrets are protected.
- **Kept:** web mode started by itself and the container work as they do; the explicit `--web` start keeps its behavior.
- **Not Beam:** managing the web host is separate from managing a Beam receiver (`v0.4.0-beam.md` §Standalone and hosted behavior); neither is built on the other.

## `v0.8.0` installer design: the update-check preference

Part of `v0.8.0`'s installers, Installer and distribution foundations (D93; `v0.7.0`'s until D169; `current-state.md` §Roadmap boundaries); approved by the maintainer and recorded by D129. Not implemented.
- **The option:** the installer includes "Automatically check for Campertron updates".
- **The default:** on a genuinely fresh installation with no remembered preference, it is unchecked. Installing Campertron does not imply consent to background network checks.
- **Three states, kept apart:** no preference recorded; explicitly disabled; explicitly enabled.
- **Remembered:** enabled during an installation or later inside Campertron, a future upgrade, repair or reinstall remembers it and preselects it. Explicitly disabling it is remembered too.
- **Where it is kept:** outside the replaceable program files, so an upgrade or repair never loses it. It is kept after an uninstall unless the user explicitly removes Campertron's settings and data.
- **Changed later:** the same setting can be changed inside Campertron.
- **Separate choices:** automatic downloading and automatic installation are separate choices; enabling the check enables neither.
- **The installer investigation** (`v0.8.0`'s read-only first step) evaluates what this means for: the updater framework, signing, packaging, the update feed, portable builds, package managers, Docker, Unraid, upgrades and rollback.
- **Not now:** no updating is implemented by this plan; the updates themselves are `v1.3.0`'s (below; `v1.2.0`'s until D202).
- **Also the installer design's** (D132, not part of the update-check preference): whether a background service's or an installer's account needs access to the secret files a settings transfer creates. `v0.4.0`'s design grants them to the current user alone (`v0.4.0-settings-transfer.md` §Binding Windows owner-only ACL rule); nothing more is granted before that design.

## `v1.1.0`: unassigned

D202 gives this version no work, and none is invented for it. Until D202 it held the calendar and date selection, `v1.2.0`'s below.

## `v1.2.0` calendar and date-selection improvements

Tentative scope, approved by the maintainer and recorded by D129 as `v1.1.0`'s; `v1.2.0`'s since D202 (2026-12-16): date-picker controls and, potentially, ConsoleCalendarGenerator's integration. Not implemented.
- **The desktop GUI:** clickable calendar and date-picker controls.
- **The web UI:** clickable calendar and date-picker controls.
- **The console:** its current calendar implementation (the custom live `Calendar.Lines`, `CampertronLibrary/function/Base/Calendar.cs`) replaced with the separately developed ConsoleCalendarGenerator package.
- **Shared rules:** one date and range validation for every interface.
- **Each interface's own behavior:** keyboard and accessibility appropriate to the interface.
- **Tests:** compatibility and cross-platform tests.
- **The package's review:** its API, version, licensing, dependencies and security.
- **The console's fallback:** for redirected output, narrow terminals and terminal capabilities it does not support.
- **When ConsoleCalendarGenerator is integrated:** only after its 2.0 package is published and verified, as a separate reviewed phase: add the package; replace the custom live `Calendar.Lines` implementation; run parity and side-by-side validation; remove the superseded custom code safely.
- **If it is not ready:** when ConsoleCalendarGenerator is not integration-ready as `v1.2.0` begins, its integration moves to `v1.3.0`; the desktop GUI's and the web UI's calendar work does not move with it (D129's rule, by D202's numbers).
- **Not from here:** the separate ConsoleCalendarGenerator project is never modified by Campertron's work.

## `v1.3.0` Updates and Distribution Management

Tentative scope, approved by the maintainer and recorded by D129 as `v1.2.0`'s; `v1.3.0`'s since D202 (2026-12-16). Not implemented.
- **Checking:** a manual Check for updates; optional automatic checking.
- **Consent:** automatic checking is disabled unless the user explicitly enabled it or a remembered opt-in exists (the `v0.8.0` installer's preference, above). No background network check without consent.
- **What it shows:** release notes and the available version.
- **Downloading:** with its progress.
- **Installing:** only after the user approves the installation and the restart.
- **Stopping safely first:** the monitoring, searches and refreshes.
- **Verification:** signed packages and verified updates.
- **Recovery:** a failed update's recovery and rollback.
- **Channels:** the stable channel at first.
- **Interfaces:** the desktop GUI and practical console workflows.
- **Distribution awareness:** installed and portable builds; package-manager-aware behavior on Linux.
- **Containers:** Docker and Unraid get update guidance; the container never updates itself.
- **Separate opt-ins:** automatic downloading and automatic installation stay separate explicit opt-ins, each offered only once it is supported.
- **Depends on:** its final scope depends on the `v0.8.0` installer investigation and on `v0.10.0`'s upgrade and rollback validation (D103; `v0.9.0`'s until D169).
