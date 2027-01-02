# AI context: router and rules

Authority: current. This file says what to read first, where each task's reading list is, which document is the authority for each subject, how history is kept and how these documents are maintained. `CLAUDE.md` imports it together with `current-state.md`.

## Mandatory reading order

1. The mandatory core: `CLAUDE.md` (loaded automatically), this file and `current-state.md` (imported by `CLAUDE.md`; if either is not in your context, read it completely first).
2. The task's row of the routing table (§Task routing: `task-routing.md`), then the documents and sections it requires, and only those.
3. The code. Code wins over the documentation; record any difference you find.
4. History only when the route, an investigation or a discrepancy requires it (§History policy).

## Authority map

| Subject | Current authority |
|---|---|
| Instructions, approval boundaries, product rules (D76), autonomous work, data safety, conventions | `CLAUDE.md` |
| Repository and release state, changes since the latest release, roadmap position, authorized work, `v0.1.1` requirements (V011-1 to V011-3), blockers, risks, boundaries | `current-state.md` |
| What to read for each task | `task-routing.md` |
| The reading order, the authorities; how the documents are kept | this file |
| Rules for changing each area, and the checks to run afterwards | `engineering-rules.md` (ER-01 to ER-57) |
| Behavior, edge cases, rules of each feature | `business-rules.md` §1 to §12 and §43 (the interactive console and the console's own arguments, D121), the shared rules, and its §Section index; `business-rules-settings.md` §13 to §15, §27 to §37, §39, §40, §44, §45, §47 to §51, §53 to §59, the settings files, the SMTP password's sources, ntfy and Pushover, the monitoring service with its lock, the shared form layer, web mode (the web host and its security), the settings pages with the test notification, the searches pages, the results page, the monitoring page, the system and campgrounds pages with the web UI's refresh, the guided setup, the live pages' rule, the web UI's theme, the settings-transfer package and its apply, the web UI's Export and Import, Beam's core, network and flow; `business-rules-gui.md` §16 to §26, §38, §41, §42 and §46, the GUI and the services it uses, its responsive layout, its monitoring, its guided setup and its Export and Import (section numbers are global) |
| Components, data flow, configuration, persistence, integrations | `architecture.md` |
| Projects, directories, classes and files; the test projects' packages and helper files (not the test classes or their counts) | `repository-map.md` |
| Console features (F1 to F14) and the library and GUI features (not their tests) | `feature-inventory.md` |
| Tests: the test projects, every test class with its counts, what skips on which platform, coverage by feature, what each test checks; unit, GUI, release-policy and platform validation | `test-coverage.md` |
| GUI parity with the console | `console-to-gui-map.md` |
| Environment, commands, test warnings, CI, the current validation baseline, per-area validation | `build-and-test.md` §Required environment, §Commands, §Current validation baseline, §Test warnings, §Continuous integration, §Recommended verification after changes |
| Release policy and procedure: the workflow, gates, permissions, versions, tags, candidates, failure and recovery policy, container tags, platforms, protections, verification after a release | `release-process.md`; curated-notes format: `.github/release-notes/README.md` |
| Maintainer procedures: README screenshots, the landing page's source and checks, the app icon's generation and checks, the embedded database, candidates, release verification commands, manual platform checks, validation harnesses, tooling problems | `maintainer-procedures.md` |
| Decisions and recommendations: each one's status, what changed it and its current rule | `decisions.md` (the index of D1 to D216 and R1 to R8; the complete records are historical, in `history/decision-log.md` up to D78, `history/decision-log-d79.md` from D79 to D131, `history/decision-log-d132.md` from D132 to D180 and, after them, `history/decision-log-d181.md`) |
| Technical debt: one effective disposition per item, the records of the open items | `technical-debt.md` (TD-01 to TD-102; the resolved items and the earlier disposition layers are historical, in `history/technical-debt.md`) |
| Open questions: one effective status per question, the records of the open ones | `open-questions.md` (#1 to #68; the closed ones are historical, in `history/open-questions.md`) |
| `v0.4.0` (D114, D115): what each application does now, capability by capability (the matrix); the plan: the architecture inventory, the console, desktop GUI and web audits, the threat model, the test plan, the phases, the risks and the release fit | `v0.4.0-capability-matrix.md` (the matrix), `v0.4.0-plan.md` (the plan; its phases accepted and its early decisions taken by D115: `v0.4.0-plan.md` §Phase 1's decisions); each phase still starts only with its own approval |
| The settings transfer's design (D132 to D139): Export and Import's package, the receiver's apply, the adapters' boundaries, its threat model and tests (the behavior: business-rules-settings §44, §45, §47, business-rules §43, business-rules-gui §46); this row's former text: record §GD | `v0.4.0-settings-transfer.md` |
| Beam's design (D143 to D154): what it is and is not, its transport, pairing code, protocol, states, limits, each application's workflow, its threat model and validation (the behavior: business-rules-settings §48 to §51, business-rules-gui §46); this row's former text: record §GD | `v0.4.0-beam.md` |
| `v0.4.0`'s closing audits and documents (D162 to D165; this row's former text: record §GO) | `v0.4.0-security-disposition.md` (SF-01 to SF-24, §FF); `v0.4.0-parity-audit.md` (PA01 to PA32, §FG); `v0.4.0-documentation.md`; `v0.4.0-release-notes-draft.md` (a draft); `v0.4.0-candidate-testing.md` (a plan); `v0.4.0-readiness.md` (RL01 to RL19, §FI) |
| `v0.5.0` Search Correctness and Efficiency (D171 to D179; this row's former text: record §GO) | `v0.5.0-plan.md` (SA-01 to SA-20, V050-D1 to V050-D8; records §FO to §FS); `v0.5.0-readiness.md` (RV01 to RV18, RF01 to RF22; records §FS to §FY); `v0.5.0-release-notes-draft.md` (a draft); `v0.5.0-candidate-testing.md` (a plan) |
| `v0.6.0` Parity Sync (D180 to D186; this row's former text: record §GO) | `v0.6.0-plan.md` (PS-01 to PS-22, D-A to D-C; records §GA to §GJ); `v0.6.0-parity-record.md`; `v0.6.0-readiness.md`; `v0.6.0-release-notes-draft.md` (a draft); `v0.6.0-candidate-testing.md` (a plan) |
| The approved later plans and the order after `v0.7.0` (D202): `v0.6.0` Parity Sync's scope as D169 gave it (its plan: `v0.6.0-plan.md`); the Unraid Community Applications milestone, without a version, right after `v0.6.0` (D184); `v0.7.0`'s desktop-managed web interface (D144, placed by D169); `v0.7.1`'s place (its plan: `v0.7.1-plan.md`); `v0.8.0`'s installer update-check preference, `v1.1.0` unassigned, `v1.2.0`'s date pickers and `v1.3.0`'s Updates and Distribution Management (D129, D202); this row's former text: record §HU | `roadmap-plans.md` |
| The Unraid Community Applications milestone (D184, D187): the read-only audit's conclusion, its sources by kind, the server's facts, the container as it is, the scope, the decisions UCA-D1 to UCA-D8, the template's design, persistence, network, secrets and Beam, native image updates, installed templates, the staged testing plan (its Phases A to G), the gates, the blocker classes, the open questions; since D188 the proven defect, the phases' state, the portal and the GitHub App; since D194 the optional Beam port, the phases passed, the submission, the listing and the completion; its evidence: records §GL, §GM, §HF | `unraid-ca-plan.md` |
| `v0.6.1`, container-aware Beam (D188 to D193; published; this row's former text: record §HO) | `v0.6.1-plan.md` (records §GM to §HE); `v0.6.1-readiness.md`; `v0.6.1-release-notes-draft.md` (a draft); `v0.6.1-candidate-testing.md` (a plan); `.github/release-notes/v0.6.1.md` (the fragment) |
| `v0.7.0`, the desktop-managed web interface (D195; published): the decisions M1 to M7, the architecture, the invariants, the pull requests A to F, the scope, the risks; its readiness, the notes' draft and the candidate plan (§HM); candidate #253, accepted (D200, §HN); its curated notes (D201, §HO); its pre-tag dry run, its tag and its publication (§HQ); its evidence: records §HG to §HQ (PR B to PR F: D196 to D199) | `v0.7.0-plan.md`; `v0.7.0-readiness.md`; `v0.7.0-release-notes-draft.md` (a draft); `v0.7.0-candidate-testing.md` (a plan); `.github/release-notes/v0.7.0.md` (the fragment) |
| `v0.7.1`, the shared notification infrastructure and Pushover (D202 to D206; published; PR 1, its decisions and plan; PR 2, the shared infrastructure; PR 3, Pushover in the library; PR 4, the interfaces; PR 5, Export, Import and Beam; PR 6, the user documentation): the approved decisions, the scope, the provider selection's rules, the credentials, the interfaces, the transfer format's extension, the tests, the six pull requests, the risks, the points settled; since §IF its readiness, the notes' draft and the candidate plan; since §IG candidate #272, accepted (D207), and YamlDotNet 18.1.2, which supersedes it (D208); since §IH candidate #274 on the fix's merge, accepted (D209); since §II its curated notes (D210); since §IJ its pre-tag dry run, tag and publication; its evidence: records §HU, §HV, §HX to §IJ | `v0.7.1-plan.md`; `v0.7.1-readiness.md`; `v0.7.1-release-notes-draft.md` (a draft); `v0.7.1-candidate-testing.md` (a plan); `.github/release-notes/v0.7.1.md` (the fragment) |
| `v0.7.2`, notifications to OpenClaw and to a generic webhook (D211 to D214; PR 1, its decisions and plan; PR 2, a failed send and a block that never stop the monitoring; PR 3, OpenClaw in the library; PR 4, its settings in the interfaces; PR 5, the webhook with its settings; PR 6, both in Export, Import and Beam; PR 7, the guides and examples; since §IU its readiness, the notes' draft and the candidate plan; since §IV candidate #288, accepted (D215), and its curated notes (D216)): the approved decisions, the scope, what a failed send does, what OpenClaw accepts, its two modes, the webhook's request, the two settings files, the secrets, what counts as delivered, the interfaces, the tests, the risks, the points to confirm and the README's and the site's texts for the publication; its evidence: records §IN to §IV | `v0.7.2-plan.md`; `v0.7.2-readiness.md`; `v0.7.2-release-notes-draft.md` (a draft); `v0.7.2-candidate-testing.md` (a plan); `.github/release-notes/v0.7.2.md` (the fragment) |
| History and its labels; the validation records §A to §EW (`history/validation/`), the release history (`history/releases.md`), the decision log, and the historical technical-debt and open-question records | `history/README.md` |

Roadmap step 9, now complete, moved content in Phases 2 to 4 (`history/README.md` §Planned phases); each move left a pointer at the old place, and a later move must do the same (§Maintaining these documents).

## Task routing

The table of tasks, with what each one reads, is in `task-routing.md`, which is not loaded by itself (until 2026-12-15 it was here). Before a task:
1. List the tasks: `grep -n '^| ' docs/ai-context/task-routing.md | cut -c1-110`.
2. Read the rows that fit yours, whole, and once the paragraph above the table, which explains its abbreviations.
3. Read what the row's "Read" column names, "When needed" as the task needs it, and nothing it lists as "Not normally". Read a named section, not the whole file, unless the row says complete.

## Release and audit reading policy

Before a tag or release operation, read completely:
- the mandatory core;
- every current document the release-operation route requires;
- the complete history index (`history/README.md`);
- the applicable current release records (the version's curated notes fragment, `current-state.md` §Latest release and the last release's record);
- any historical record that route selects;
- any further historical record needed to resolve a discrepancy or to verify a material release claim.

Also run every applicable deterministic documentation check available at that time (since roadmap step 9, Phase 5: `bash .github/docs-policy/check-docs.sh`, `.github/docs-policy/README.md`). This policy authorizes no tag, dispatch, publication, rerun or recovery (`CLAUDE.md` §Approval boundaries).

A complete read of all historical AI-context documentation is required only for: a complete AI-context or documentation audit; relevant incident or release forensics; a cross-release historical investigation; an unresolved repository, publication, authority or documentation discrepancy; any task whose route explicitly requires the complete historical corpus.

## History policy

- History is not loaded routinely. Load a historical record only when the route names it, an investigation needs it or a discrepancy must be resolved, and then only that record.
- Historical records are kept, never rewritten or deleted. A correction is a dated note beside the record.
- History is never current authority. When history and a current document differ, the current document applies; when a current document and the code differ, the code applies and the difference is recorded.
- Phase 2 moved the historical records of `build-and-test.md` into `history/validation/` and `history/releases.md`. Phase 3 moved the decision records and the roadmap text into `history/decision-log.md`, the resolved technical-debt items and the earlier disposition layers into `history/technical-debt.md` and the closed questions into `history/open-questions.md`. A current record can still quote its own earlier text (for example "Original entry, kept for history"). Phase 4 moved no history: it split `business-rules.md` and moved the test inventory into `test-coverage.md`; the test counts the current files gave before are historical, in their validation records.
- A validation record's "Regression checks for later changes" paragraph, or a check it describes, is applied as written where an engineering rule or `build-and-test.md` §Recommended verification after changes cites it; the record itself stays historical. `maintainer-procedures.md` §Validation harnesses is the current description of the reusable methods.
- Labels are permanent (`history/README.md` §Label policy).

## Maintaining these documents

- After a task, update the documents whenever architecture, behavior, commands or feature status changes (`CLAUDE.md` §Required workflow).
- Write each current fact once, in its authority (§Authority map), and point to it elsewhere.
- Update `current-state.md` in the same pull request as any change of the release state, roadmap position, authorization, requirements, blockers, risks or boundaries. After a release, the "Changes on `master` since" list starts again; its old items belong to that release's record.
- That list keeps one concise line for each completed pull request (its subject, decisions, head and merge commits, record; `check-docs.sh` checks the commits). Its CI and Release dry runs, merge, tree match, cleanup and other evidence go into that pull request's validation record. `current-state.md` keeps what every session needs: the current decisions, approval boundaries, open risks, roadmap state, active work and future obligations. History is never imported into the core: moved text goes to a file `CLAUDE.md` does not import (the maintainer's decision of 2026-11-24; record §CP).
- New records take the next free label: decisions D217, technical debt TD-103, open questions #69, validation records §IW, §IX and so on (in `history/validation/in_v0.7.2.md`, started when `ih_v0.7.1.md` neared its size recommendation; each file is listed in `history/README.md` §Validation record index; a record is historical once written), engineering rules ER-58 (add its line to `CLAUDE.md` §Invariant index and to the routing table, `task-routing.md`).
- A new decision gets a row in the `decisions.md` index and its complete record at the end of `history/decision-log-d181.md` (started on 2026-12-08, §GB, for the decisions after D180; `history/decision-log.md` holds the decisions up to D78, `history/decision-log-d79.md` those from D79 to D131 and `history/decision-log-d132.md` those from D132 to D180, each closed at or near its size recommendation); the row links to the log that holds the record. A new technical-debt item or open question gets an index row and its record in `technical-debt.md` or `open-questions.md`; once it is resolved or closed, its record moves to the history file and its index row keeps the effective disposition.
- A new business-rule section takes the next global number, §60, in the file of its area, and a row in `business-rules.md` §Section index. A change that adds or removes tests updates the counts in `test-coverage.md` in the same pull request.
- When content moves, keep its label and leave a pointer with the same heading at the old place; record the move in `history/README.md` with its proof.
- In the core and in files created since Phase 1, keep every line at or under 1,000 characters; break long paragraphs at sentence boundaries. Markdown cannot break a table row, so a row moved unchanged from an older file may be longer (`history/README.md` lists each).
- In the core, do not start a word with an at sign followed by a path except in the import lines of `CLAUDE.md`: Claude Code would import that file.
- Never write a procedure that lists, hashes, copies or opens real user data (`CLAUDE.md` §Data safety).
- Check the documents with `bash .github/docs-policy/check-docs.sh`: it must report no error (its warnings are recommendations, such as §Size budgets, and registered known defects). CI's required job runs it and its tests, so an error blocks the merge; run them locally before pushing (`.github/docs-policy/README.md` §In CI). A new exception, marker or known defect goes into `.github/docs-policy/docs-policy.conf` with its reason; the checks, their limits and how to keep them current: `.github/docs-policy/README.md`.

## Size budgets

Recommendations, not limits: never drop required information to meet one.
- Mandatory core at most about 36 KB: `CLAUDE.md` about 16 KB and 150 lines, `current-state.md` about 8 KB, this file about 12 KB.
- Other current documents at most about 60 KB each, and each part of `business-rules` about 100 KB; history files at most about 250 KB each.
- No line over 1,000 characters in the core (required) and in the files created since Phase 1, except a moved table row (§Maintaining these documents).
- Required, not a recommendation: the core, which Claude Code loads into every session (`CLAUDE.md` and its two imports), stays comfortably below 140,000 characters; Claude Code warns above 150,000. `check-docs.sh` fails at the limit (`file.core-limit`) and warns when less than 10,000 characters remain below it (`file.core-headroom`, a recommendation).
