# The Unraid Community Applications milestone: its audit, scope, decisions and plan

Authority: current. This file is the current authority for the Unraid Community Applications milestone's scope, decisions, template design, update and persistence model, gates, testing plan, blocker classes and open questions, as D187 locked them after the read-only audit of 2026-12-09 (its evidence: record §GL in `history/validation/gi_v0.6.0.md`) and as D188 corrected them the same day, after Phases D and E stopped on a proven container Beam defect (its evidence: record §GM there; the correction's own plan: `v0.6.1-plan.md`). D184 placed the milestone right after `v0.6.0` (`roadmap-plans.md`); `current-state.md` says where it stands and what is authorized now.
A plan and a status, not an authorization: the template repository, its template and Phases A to C exist as §GM records them; nothing is submitted or listed, the template has no Beam port yet, and nothing further is authorized by this file. Each gate below needs its own approval (§The gates, in order).

## Where it stands

- **The read-only audit is done** (2026-12-09 UTC, §GL), and D187 locked the scope and the decisions below. D188 (2026-12-09, §GM) corrects them where a proven defect requires it.
- **Done since, each with its own approval** (§GM): the public repository `ShaunAnthonyHathaway/campertron-unraid`, created from the official starter; its template with Phase A's static validation; Phase B's contained local runs and the template wording they corrected; Phase C, the private template on the Unraid 7.4.1 server; the portal's sign-in, Validate and Scan, run twice and stopped at Review. The template repository's `main` is `20b2584e34c19a72a210c14c7816bdd2e62558e4`, the merge of its pull request #4.
- **Phases D and E stopped** on 2026-12-09, on a proven container Beam defect (§The proven defect and its correction). They stopped cleanly: the test installation, its image, its templates and its folders were removed, and the server's recorded state equalled its start.
- **The milestone is paused** until the patch release `v0.6.1` corrects the defect and the template carries the Beam receive port.
- **A product release is required** (D188): a genuine container defect is proven, so D184's rule applies, and `v0.6.1` is its patch release. D187's "No product release is required" is superseded; it held only until contained testing proved a defect.
- **Not done:** a Community Applications submission or listing; a forum topic; the documentation after the listing; the template's Beam port; `v0.6.1`'s candidate and release (its library part is merged since §GN, its adapters, container metadata, documentation and release smoke test since §GO, and its readiness is assessed since §GP, on `master` only: the published image is unchanged, and `campertron-unraid` is untouched). Its candidate #240 is superseded by D189's Send correction (§GQ); since §GT its candidate #242 is accepted (D190), and since §GU superseded for the release by the interactive console's defect (D191), a new candidate needed; nothing of it published. Since §HB `v0.6.1` is released and its corrected image published (its candidate #245, D193); the rest of this line stands.
- **A pre-publication look on Unraid, not a phase** (2026-12-11, §GT): with the maintainer's approval candidate #242 ran once on the Unraid server in a temporary container started with `docker run` (`--user 99:100`, a test folder of its own), no template; the maintainer reported its Beam receive from another computer passed, not itemized. It is not Phase D or E. Unraid's `docker load` refused the pure OCI archive until a `manifest.json` from its own linux/amd64 manifest was added (an environment finding; a template pulls from GHCR, which the later validation checks). Everything was removed, and the server's recorded state equalled its start.
- **The next gate:** a new candidate of `v0.6.1` with the console's correction, its dispatch with the maintainer's separate approval, after Microsoft 365 Copilot's review of that correction (D191, §GU; `v0.6.1-candidate-testing.md` G2). Until §GU it was the pre-tag dry run after candidate #242's records (§GT); until §GT it was the review of the Send correction (D189, §GQ), the readiness's revalidation and a new candidate's dispatch. The template's change, the portal, the private validation and the combined Phases D and E come only after the corrected image is published. Since §GV the review is also of the wording correction (D192), whose notes say that Campertron is not yet listed in Community Applications. Since §GW the dispatch also waits for TD-89's tests-only correction (PR #247) and its post-merge CI. Since §GX the new candidate exists, #245, its automated validation passed; its personal tests and acceptance come next.
  Since §GY a Beam test's timing gap (TD-90, tests only) holds the pre-tag dry run until its correction's post-merge CI passes.
  Since §GZ it no longer does: TD-90 is resolved (PR #249's post-merge CI #578 passed), and the pre-tag dry run waits for candidate #245's acceptance and its own approval.
  Since §HA (D193) candidate #245 is accepted and the pre-tag dry run authorized; the tag and the publication need their own approvals, and no gate of this milestone changed.
  Since §HB `v0.6.1` is published (2026-12-12): `latest` and `0.6` serve the corrected image (`sha256:61f32d4a…`), so the template's Beam receive port (G11) is the milestone's next gate, with its own approval; no gate of this milestone was begun, and `campertron-unraid` is unchanged at `20b2584`.

## The audit's conclusion

As the audit concluded on 2026-12-09 (§GL). Its first two points held until Phases D and E: D188 supersedes them, because a container product defect is proven and `v0.6.1` is required.
- The audit concluded that the published `v0.6.0` image, `ghcr.io/shaunanthonyhathaway/campertronconsole` (its index `sha256:5d5dcad211729a990763395a4be3d97fdff3de055fdc3cdf02de4da255e94b58` under `0.6.0`, `0.6` and `latest`, `linux/amd64` and `linux/arm64`, its build provenance verified), could be listed honestly without a Campertron product release. Superseded by D188.
- It found no product change proven necessary, every finding solved in the template or the documentation. Superseded by D188: receiving by Beam in a bridge container needs a product change.
- Two facts needed contained evidence before the template is final (class B): the container's user on Unraid's appdata (since proven, with a condition: UCA-D2), and SQLite and the monitoring lock on Unraid's FUSE share path (Phase D's, not judged yet).
- The submission's own prerequisites were open (class A): the repository and its files (since done), the 2FA acknowledgement, the portal's sign-in, Validate and Scan (since run, §The portal, the GitHub App and the submission's boundary).
- The audit changed nothing: no repository file, branch, commit, pull request, issue, tag, release, image, template, forum post or submission; nothing on GitHub, GHCR, Cloudflare, DNS, Pages or the Unraid server (§GL).

## Sources, by kind

Retrieved on 2026-12-09 UTC (about 11:20 to 11:42, and the webgui source after it). Each kind is kept apart: what the portal requires is not what a feed shows or what the source does.
- **Official portal requirements:** `https://ca.unraid.net/submit/help` (a public, active repository; an OSI-approved `LICENSE` at its root; a `ca_profile.xml` with a non-empty `<Profile>`; valid template XML; Validate and Scan after each meaningful change), `https://ca.unraid.net/submit/help/repository-xml` (one XML file per application; a Docker entry needs `<Repository>`; a readable `<Name>` and `<Overview>`), `https://ca.unraid.net/submit/help/repository-info-xml` (`ca_profile.xml` at the root with a non-empty `<Profile>`, else submission is blocked; `<Icon>`, `<WebPage>` and `<Forum>` recommended),
  `https://ca.unraid.net/submit/help/xml-field-reference` (generated from the parser: `Name` and `Repository` the minimum; `Category`, `Icon`, `Overview`, `Project`, `Support` and `TemplateURL` recommended; `Description` legacy, dropped when `Overview` exists; `ExtraParams` may be rewritten or rejected by security checks; `PostArgs` not listed), `https://ca.unraid.net/submit/help/builders` (start from the starter; its placeholder icon is rejected; submit once every scan check passes).
- **The official starter:** `https://github.com/unraid/unraid-community-apps-starter` at `01398ff8bd728ce92dd9595e33d8577299e0e971` (2026-06-05), with `https://github.com/unraid/unraid-community-apps-starter/blob/main/templates/example-app.xml` and `https://github.com/unraid/unraid-community-apps-starter/blob/main/ca_profile.xml`: `ca_profile.xml` at the root, one XML per application under `templates/`, `TemplateURL` the raw address of that exact file, "Either Support or Project is REQUIRED", its example's WebUI `http://[IP]:[PORT:8080]`, the WebUI's port always the container's.
- **Official Unraid documentation:** `https://docs.unraid.net/community-applications/` (the portal is the source of truth; maintainers update for new Unraid releases, answer support requests, label beta versions and tell the moderators when they stop supporting an application) and Unraid's guide to managing containers (bridge the safest default; host networking only when needed; application data in the appdata share; no health check is normal).
- **The Community Applications maintainer's policy:** `https://forums.unraid.net/topic/87144-ca-application-policies-privacy-policy/` (2020 to 2025, locked): the maintainer's applications open source; two-factor authentication on the GitHub and Docker Hub accounts of the repositories, with an acknowledgement to the moderators; no two listings of one image; no extra commands after `docker run` and no HTML-like text in a Config description (automatic blacklisting); no conversions of the Docker Hub search; a renamed or transferred template repository or user name can be blacklisted.
- **Live-feed observations:** `https://assets.ca.unraid.net/feed/applicationFeed.json` (built 2026-12-09 03:11 UTC): 6,298 listings; the category `Tools:Utilities` is used (written `Tools-Utilities` in the feed, 2,753 listings); 246 keep `PostArgs`; 174 give the user 99:100 in `ExtraParams` (`--user 99:100`, `--user=99:100` or `-u 99:100`); 1,927 use `ghcr.io`; icons mostly PNG (4,747), SVG accepted (171); no listing uses Campertron's image or name (each counted again from the same copy of the feed for record §GL).
- **Unraid's webgui source:** `https://github.com/unraid/webgui` at `61000cd2f40d49c406c15102116e88c1bc834fa9` (2026-12-08): `DockerUpdate::getRemoteVersionV2` (the registry check), `inspectLocalVersion`, `reloadUpdateStatus`, `getUpdateStatus`, `getControlURL` (the WebUI macros), `scripts/dockerupdate` (the scheduled notification) and `scripts/update_container` (an update rebuilt from the saved user template). `updateUserTemplate()` returns at once.
  Its history: commit `357b0bb92ade7d6f48d9fabbe96022ede424dc46` (2016-03-20) added the merge of the author's template into the saved one; commit `0e50d4eb634399e28ba0469c19aecbe4898edbfe` (2022-01-16, "Don't update templates"), merged by pull request #1004 (`https://github.com/unraid/webgui/pull/1004`, "Docker: Don't update installed user templates", 2022-01-17), turned it off.
  The current issue `https://github.com/unraid/webgui/issues/2765` (open since 2026-09-21): "When a template author adds a new variable to an app, existing installs never see it."
- **The audited server** (read-only, through the maintainer's signed-in browser): §Server facts.
- **Replayed against Campertron's tag:** Unraid's registry check, request by request, against `latest` (§Native image updates).
- **Unresolved portal behavior:** what follows the portal's sign-in (where the 2FA acknowledgement is given, any draft state) was not seen. Two of the portal's links answered 404 (its "Compose package contract" page and its "CA Readme" link) and are not relied on; the walkthrough video was not watched. The older submission form (a 2025 post of the policy thread) is history, not a current requirement.

## Server facts

Read-only through the Unraid web interface on 2026-12-09; no control was used and nothing changed. Only what the template needs is kept: no address, name, serial, key, user, share content, other container or other application.
- Unraid 7.4.1 on x86-64 (`linux/amd64`); Docker 29.8.2 enabled, its stop timeout 10 seconds; the default appdata location `/mnt/user/appdata/`.
- The `appdata` share: on a cache pool only, not exported, "Exclusive access" No (and exclusive shares not permitted), so `/mnt/user/appdata` passes through Unraid's FUSE layer.
- The Community Applications plugin 2026.11.22 and Fix Common Problems installed; no Developer Mode plugin; no Campertron container.
- No container publishes host port 8790 or 8791; one container uses host networking, whose ports cannot be seen, so a conflict is excluded only by a test installation.
- Settings > Notification Settings > "Docker update notification": **Never check** (read, not changed).

## The container as it is

- Identity: index `sha256:5d5dcad211729a990763395a4be3d97fdff3de055fdc3cdf02de4da255e94b58`; `linux/amd64` manifest `sha256:b2fe33009c22dc675e9a2a29439595bbeccc0a309426a33b10f74ab4230204fc`; `linux/arm64` manifest `sha256:0fc70d45547459998a01ebd45d7e99a723c99e2824dc0fded305b6ecb28fd420`; `0.5.0` and `0.5` unchanged at `sha256:bd97611a…`.
  Build provenance: `gh attestation verify` on the index passed (`release.yml` at `refs/tags/v0.6.0`, commit `6384b218`). Labels: version `0.6.0`, revision `6384b218…`, licenses `MIT`, the source repository; `org.opencontainers.image.created` is the base image's (2026-11-23), not Campertron's (class E).
- Runtime (the Dockerfile, `Load.ResolveFolders`, `ConsoleArguments`, `CampertronWebHost`, `docs/docker.md`, `business-rules-settings.md` §31 and §49): `dotnet CampertronConsole.dll` with no default argument, user `app` (UID and GID 1654), no `VOLUME`, `HEALTHCHECK` or `STOPSIGNAL`, so Docker's SIGTERM.
  In a container (`DOTNET_RUNNING_IN_CONTAINER`) the folders are `/config` and `/cache`, which must exist, and the automatic refresh is off. `--web` serves the web UI on TCP 8790 on every interface, password-protected, its first start printing a one-time setup code in the log; it starts the monitoring itself when `outputTo` is Email or Ntfy (D98). `--monitor` only monitors; with no argument the classic start runs.
  The web host stops within 5 seconds; a check that is sending finishes. Logs go to standard output. `--healthcheck` exists; the image declares no health check. Nothing listens for UDP, broadcast or discovery; Beam's receiver uses one chosen TCP port only while it runs (§49).
- What suits Unraid: the web UI with its settings, searches, results, monitoring, guided setup and Export and Import through the browser; the settings and the campground data persist in `/config`.
  `/cache` is required and must be writable: every search and the monitoring write the campground and campsite answers they cache there, and a refresh stages its temporary data there too. It is not a refresh-only folder (Phase B; the audit's wording said only the refresh).
  Not advertised in the first listing: the interactive console through Unraid's Console (untested in a container, a second process on the same `/config`), `--monitor` alone (documented as an alternative, not a default). Receiving by Beam is advertised only once `v0.6.1` and the corrected template exist (§The proven defect and its correction).
- The container's user, two separate cases: the Unraid template runs as 99:100 (`--user 99:100`), proven on the fresh folders Unraid 7.4.1 creates (Phase C); the image's own user is `app` (1654), which `docs/docker.md`'s guidance for a manually started container is about. Neither is the other's identity: folders one of them owns are refused by the other (exit 1, a sentence without a value), and `chown -R 99:100 /mnt/user/appdata/campertron` repairs an installation that was first written as 1654.
- A read-only root filesystem (not the template's): without a writable `/tmp` the campground database is prepared without Campertron's SQLite index, because SQLite's temporary files need `/tmp`, and Campertron goes on safely without it; with a writable tmpfs `/tmp` the index is built (Phase B). This is neither corruption nor a failure.

## The milestone's scope (D187)

In scope: the separate template repository; the static template and its validation; the icon's deterministic derivatives of the approved artwork; isolated local container testing; staged testing on Unraid; the native image update's verification; the saved template's behavior verified; Validate and Scan; the submission, separately approved; the documentation corrections after the listing. Since D188 also: the template's Beam receive port, and the container-aware Beam correction that `v0.6.1` brings (`v0.6.1-plan.md`).
Out of scope unless proven a genuine requirement: `v0.7.0`'s desktop-managed web hosting; `v0.8.0`'s installers; `v0.9.0`'s operational resilience; update management inside Campertron; backup and restore; diagnostics; a health history; storage, permission or disk-space preflight; built-in HTTPS; PUID and PGID support in Campertron; a new notification provider; ConsoleCalendarGenerator's work; `v1.0` stabilization; the public announcement. Until D188 "Beam in the first default template" was in this list; D188 moved it into the scope.

## The decisions (D187, UCA-D1 to UCA-D8)

- **UCA-D1, the repository:** owner `ShaunAnthonyHathaway`, name `campertron-unraid`: separate, public, narrow in purpose, made from the official starter. Created on 2026-12-09 with its own approval (§GM). The name is meant to be permanent: a renamed or transferred template repository can be blacklisted (the maintainer's policy).
- **UCA-D2, the container's user:** the template uses `--user 99:100` (Unraid's `nobody:users`). **Proven by Phases B and C, with one condition** (§GM): the two folders and everything already in them must be writable by UID 99 and GID 100.
  Phase B proved each thing D187 asked for: web mode starts; `/config` and `/cache` are writable; the database's preparation works; SQLite works; the monitoring lock works; the password and key files work; a restart and a recreation keep a usable ownership; nothing needs `/home/app` to be writable. Phase C proved the folders as Unraid 7.4.1 creates them (the leaves 99:100 at 0755). Folders owned by root or by 1654 are refused; that is the condition, and the template and its README say it. An installed template is never refreshed later (§Installed templates).
- **UCA-D3, the image's tag:** `ghcr.io/shaunanthonyhathaway/campertronconsole:latest`. `latest` moves only to validated stable releases (D59, ER-29); Unraid compares the installed digest with `latest`'s (§Native image updates); it lets later stable images reach installations without editing each saved template; the exact, immutable tags stay for a deliberate pin; and a later change of the template's `Repository` would never reach an existing installation, so the first choice is the one that lasts.
- **UCA-D4, support:** `Support` is the Campertron repository's GitHub Issues and `Project` the Campertron repository. No Unraid forum topic unless Validate, Scan or the moderators prove it required, or the maintainer separately approves it.
- **UCA-D5, Beta:** the first listing is not marked Beta.
- **UCA-D6, the category:** `Tools:Utilities`.
- **UCA-D7, the Overview's meaning** (its final punctuation and incidental prose are fixed by the template's pull request, not here): Campertron watches Recreation.gov for campsites matching searches and can notify by email or ntfy. The container runs the web interface for settings, searches, results and Monitoring.
  The first start uses a one-time setup code from the container log. The web interface uses plain HTTP and must stay on a trusted home network, without forwarding from a router. The settings and the campground data persist in the Settings folder; searches and Monitoring keep their cached answers in the Cache folder, where a refresh also stages its temporary data. Receiving by Beam uses the template's Beam receive port (D188; D187's sentence was "Receiving by Beam needs a separately added port"). Campertron is not affiliated with or endorsed by Recreation.gov.
  The merged Overview is the maintainer's approved shorter text of five sentences, which names neither Beam nor a port (the template repository's pull request #3); the operational guidance is in the template's descriptions and its README. Whether the Overview changes with the Beam port is decided with that pull request.
- **UCA-D8, the icon:** the source is the approved canonical drawing `assets/icon/campertron-icon.svg` (ER-41); planned: `icon.svg` for the repository's profile and `images/campertron.png`, a deterministic 512 by 512 rendering of the SVG with its transparent corners kept, recorded with the source's hash, the tool and its version, the command, the dimensions, the output's hash and its MIT provenance. Not created by D187. Created by the template repository's pull request #1 (§GM).

## The template's design

Installation-time defaults: an existing installation keeps its saved template (§Installed templates), so every value below must be proven before the submission; a later correction repairs nothing already installed.

| Field | Value |
|---|---|
| File | `templates/campertron.xml`; the profile `ca_profile.xml` at the root; `LICENSE` MIT in the template repository |
| `Name` | `Campertron` |
| `Repository` | `ghcr.io/shaunanthonyhathaway/campertronconsole:latest` (UCA-D3) |
| `Registry` | `https://github.com/ShaunAnthonyHathaway/Campertron/pkgs/container/campertronconsole` |
| `Network` | `bridge`; no host networking |
| `Privileged` | `false` |
| `Shell` | `bash` (Phase C's Console ran it) |
| `Support` | `https://github.com/ShaunAnthonyHathaway/Campertron/issues` (UCA-D4) |
| `Project` | `https://github.com/ShaunAnthonyHathaway/Campertron` |
| `Overview` | UCA-D7's meaning; no `Description` element unless Scan's feedback proves it useful |
| `Category` | `Tools:Utilities` (UCA-D6); not Beta (UCA-D5) |
| `WebUI` | the literal macro below |
| `TemplateURL` | the raw address of `templates/campertron.xml` in `campertron-unraid`, on its `main` branch |
| `Icon` | the raw address of `images/campertron.png` in `campertron-unraid` (UCA-D8) |
| `ExtraParams` | `--user 99:100` (UCA-D2) |
| `PostArgs` | `--web`: the default mode is the web UI |
| Ports | two: TCP 8790 to 8790, "Web UI port"; TCP 8791 to 8791, "Beam receive port" (D188; not in the merged template until `v0.6.1` is published) |
| Paths | two sibling folders, read-write: `/mnt/user/appdata/campertron/config` to `/config`, `/mnt/user/appdata/campertron/cache` to `/cache` |
| Variables | none (§Secrets) |

The WebUI macro, literally: `http://[IP]:[PORT:8790]/`. Unraid replaces `[IP]` with the host's address and `[PORT:8790]` with the host port published for the container's 8790 (`getControlURL`); the starter's example has the same form. The instruction that approved this design wrote it without `[IP]:`, which would leave the link no host: the accepted audit's macro is kept (§GL).
The Beam receive port (D188 (12)): a `Config` named "Beam receive port" with `Type` `Port`, `Target` 8791, `Default` 8791, `Mode` `tcp`, `Display` `always`, `Required` `true`, `Mask` `false` and the text 8791.
Its description means: it is used only while Campertron receives settings by Beam; the sending Campertron connects to the Unraid server's LAN address and this mapped host port; if the host port is changed, the same mapped port must be entered on Campertron's Receive settings by Beam page; the accepted range is 1024 to 65535; keep it on a trusted home network; never forward it from the router.
Also decided: bridge networking stays, never host networking; no advertised-host variable and no advertised-port variable; no broad Export or Import mapping (the browser's Export and Import are separate from Beam and need no host path); no Docker socket; no broad host mount and no Unraid management path; no hard-coded pool path such as `/mnt/cache/…`; no health check for the first listing; the forum support topic deferred and separately approved. The cache folder is a sibling of the settings folder, never inside `/config`.
Until D188 the design had no Beam port ("no Beam port in the first template", D187 (5)): superseded.

## Persistence, network, secrets and Beam

- **Persistence and FUSE:** the default stays under `/mnt/user/appdata/campertron/`, never a direct pool path. Both folders must be writable by 99:100, with what they already hold (UCA-D2); `/cache` is used by every search and by the monitoring, not only by a refresh. Phase D tests SQLite and the monitoring lock through this server's FUSE-backed appdata path.
  If that fails: stop, keep the evidence, and recommend a server-specific direct-pool path only with a warning that it does not carry to other servers; a pool's name is never made universal, and no later resilience feature is classed required without evidence.
- **Network:** bridge with two published ports, the web UI's and, since D188, Beam's receive port. Nothing needs host networking: the web UI and a Beam receiver need only their published ports, and everything else is outbound (HTTPS, SMTP, and a Beam send's one connection). The web UI is plain HTTP for a trusted home network; neither port is ever forwarded from a router, and no reverse proxy is assumed.
  Its Host check accepts an IP address and the container's own name, so opening it by the server's name needs that name in `allowedHosts` (Settings > Web), which the documentation will say.
- **Secrets:** the first template has no `CAMPERTRON_EMAIL_PASSWORD`, no `CAMPERTRON_NTFY_TOKEN` and no other optional secret variable. Unraid passes an empty variable (`-e NAME=''`).
  The precedence, as the code has it and Phase B proved it (business-rules-settings §27, §28): a configured `smtpPasswordFile` or `tokenFile` is read before the environment variable, so an empty environment variable does not shadow a configured secret file. Without a configured file, an empty `CAMPERTRON_EMAIL_PASSWORD` is the chosen source and prevents the fallback to `smtpPassword`; without a configured file, an empty `CAMPERTRON_NTFY_TOKEN` replaces the ordinary no-token state. Both empty-variable cases refuse the test and prevent the monitoring's start.
  D187's text said that an empty field "would shadow a password file": wrong for a configured file, corrected here. The reason to leave the variables out stands: an empty field would still break a password saved in the web UI's form or an ntfy server that needs no token.
  `Mask` hides a value only on Unraid's page: it stays in Docker's metadata and in the saved user template. A later correction of the source template would never remove or repair such a variable in an existing installation. The documented choices stay the web UI's forms, or a password or token file in `/config`.
- **Beam:** the template publishes a Beam receive port, TCP 8791, by default (D188; §The template's design). Sending needs no inbound port. Receiving in a bridge container works only with `v0.6.1`'s container-aware Beam (§The proven defect and its correction): the port is added to the template only after that image is `latest`, because the published `v0.6.0` would still offer only the container's address. Export and Import through the browser are separate from Beam, need no port and no host path, and are no substitute for it.
  A later addition to the source template never adds a Beam port to an existing installation (§Installed templates), which is why it is added before the submission. Until D188 the decision was "not in the first template, and no Beam port published by default": superseded.

## The proven defect and its correction (D188)

- **The defect** (class C; 2026-12-09, §GM): the published `v0.6.0` image in bridge mode offered, for a Beam receiver, only the container's own address on Docker's default bridge (172.17.x.x, `eth0`); the template published no Beam port; another computer on the network could reach neither that address nor port 8791 on the server. Cause: Beam binds the one chosen interface address and shows that bound address to the sender, and refuses a wildcard (ER-49, D148), so behind Docker's address translation it can only show an address nobody else can reach.
- **The approved container behavior** (D188; the complete rules: `v0.6.1-plan.md`): the bound endpoint and the advertised endpoint are separate; only in a container, a receiver binds a wildcard on the fixed container TCP port 8791, and a native host's wildcard stays refused; one published-port receive flow, with no scope choice, no interface list and no Docker-internal address shown, listed, copied or recommended by Campertron itself.
  The address the sender types is an editable value of one receive, filled by itself only from the owner's validated request when it is a private-use IP literal outside the container's own subnets, else typed; the host port is an editable value of one receive, 8791 by default; nothing is saved, no environment variable or template variable exists, nothing is probed. A typed address inside a container-attached subnet proceeds only with a fixed warning. The native interfaces are unchanged.
- **The image:** `v0.6.1` declares 8791/tcp beside 8790/tcp (`EXPOSE`); that publishes nothing: this template does.
- **The restart:** Phases D and E restart only after `v0.6.1` is published and verified with `latest` at its digest, the template's Beam port is merged and its validation is green, the portal's Validate and Scan have run again on it, the corrected private template installs with both ports, and the restart has its own approval. It begins from a fresh installation and includes a Beam receive and a Beam send, a changed host port and everything the stopped run never reached.

## Native image updates

Verified on 2026-12-09 from Unraid's source and by replaying its check against Campertron's tag; Phase E must confirm the whole behavior on the installed Unraid 7.4.1.
- The template's image is `ghcr.io/shaunanthonyhathaway/campertronconsole:latest`, and `latest` is an OCI image index.
- Unraid's check (`getRemoteVersionV2`) asks the registry with an `Accept` list that includes the OCI index type; GHCR answers an unauthenticated request with its challenge and gives an anonymous pull token; with it, the request for `latest` returned `200`, the OCI index type and the digest `sha256:5d5dcad211729a990763395a4be3d97fdff3de055fdc3cdf02de4da255e94b58`, Campertron's current index.
- Unraid compares the digest the installed image was pulled by (`inspectLocalVersion`) with the tag's remote digest. When a later stable release moves `latest` to another index digest, Unraid can show an image update.
- Applying it pulls the new image and recreates the container from the installation's own saved user template, with its mapped persistent data (`update_container`).
- The project's release policy never moves `latest` to a pre-release. An exact tag such as `0.6.0` is immutable and shows no later update; a minor tag such as `0.6` follows only the images later published to that same tag. The planned default stays `latest`.
- **What starts a check:** the user's Check for Updates in Unraid's Docker page, or Unraid's scheduled "Docker update notification". On the audited server that schedule is **Never check** (observed, not changed): an update is found there only when the maintainer checks by hand, unless the maintainer later changes that schedule. There is no automatic background check on that server, and installing a Community Applications entry does not change the schedule.

## Installed templates

An installation keeps its saved user template (commonly `my-*.xml` on Unraid's boot device); Unraid rebuilds the container from it, never from the author's template.
- `updateUserTemplate()` returns at once in the current source and has since 2022 (§Sources, by kind); a later change of the template repository does not alter an existing installation's `Repository`, `PostArgs`, `ExtraParams`, ports, paths, variables, descriptions, defaults or any other saved value.
- An existing installation can receive a new image when `latest` moves, but recreated with its own saved configuration. The image's update and the template's source are two separate mechanisms.
- A template change governs new installations; an existing user gets changed template values only by a deliberate action (an edit, or removal and reinstallation, or a workflow that replaces the saved template).
- So, before the submission: `--web` right; `--user 99:100` proven; `/config` and `/cache` right; TCP 8790 and the WebUI macro right; the secret variables left out; and, since D188, the Beam receive port in. An installation made from a template without it would go on without a Beam mapping unless its user edits or reinstalls it, so the port is added before the submission.
  A later correction never repairs an existing installation silently; a material defect found after the listing may need documentation and an explicit procedure for existing users.
- **The template repository's security:** a compromised template repository can affect new installations and a user's deliberate later use of its material; it would not silently rewrite the containers already installed. A ruleset or branch protection on its `main` stays worthwhile, because new installations trust it; creating one is a separately approved hosted setting.

## The staged testing plan

Phases A to G are this milestone's own, unrelated to `v0.1.1`'s Phases A to D. Each needs its own approval. Their state on 2026-12-09 (§GM): A, B and C passed; D and E were stopped and are not judged; F's Validate and Scan ran before any submission and must run again; G has not happened.
- **Phase A, static:** the XML well formed; the fields against the field reference and the starter; no `<`, `&` or `;` in a value or description; the URLs; the icon's dimensions and hashes; the license. **Passed** (the template repository's pull request #1: its validator, 74 checks then, 128 at its `main` now).
- **Phase B, isolated local runs:** the `0.6.0` digest pulled and run contained, in temporary folders owned 99:100 at modes 0755 and 0777: `--web` under `--user 99:100` and under the image's own user; the setup code; the sign-in; a save; the database's preparation; the monitoring lock; `--healthcheck`; `bash` present; the stop's timing; a recreation keeps the data; an empty secret variable's effect (§Persistence, network, secrets and Beam). Loopback and stand-ins only.
  **Passed, with the ownership condition** (UCA-D2); no product defect was found at that point. Its findings corrected the template's wording (the template repository's pull request #2).
- **Phase C, a private template on Unraid:** the XML as a user template, without Developer Mode; the folders' ownership and mode as Unraid creates them, `[IP]`, the Logs. **Passed** on the Unraid 7.4.1 server, everything removed afterwards; the setup and the sign-in were not part of it.
- **Phase D, one real installation:** named `Campertron-test`, a host port such as 18790, `/mnt/user/appdata/campertron-test/config` and `…/cache`; SQLite and the monitoring lock through the FUSE path; Export and Import through the browser; since D188 a Beam receive and a Beam send through the template's Beam port. **No real ntfy send is required:** notifications are judged by automated or loopback evidence.
  The maintainer's own judgment stays short: the first start's setup-code flow, the sign-in to the web UI, the web UI's basic practical use, one manual search only if a real search is needed to prove the container's normal operation, and, since D188, one transfer by Beam from another computer on the network.
  **Stopped** on 2026-12-09 after the installation and the maintainer's own setup and sign-in, on the Beam defect; nothing of it is judged, and it restarts from a fresh installation (§The proven defect and its correction).
- **Phase E, lifecycle, update and the saved template:** restart, update, edit and recreate, removal keeping appdata, reinstallation from Previous Apps; a port conflict's and a permission mismatch's negative controls. And on the installed Unraid 7.4.1:
  the image's update: the installed image's digest; `latest` resolved through Unraid's own check; the decision by digest; the server's manual or scheduled trigger as it is; a safe test tag or controlled evidence only if moving `latest` is impossible or inappropriate; the production `latest` never altered, and no test image published without its own approval.
  The saved template: its fields recorded; a harmless field changed in the private source template; Unraid 7.4.1's normal safe check or refresh used; the existing installation's saved template unchanged; a new installation seeing the changed source where it should; every test object restored and removed; the actual 7.4.1 behavior recorded; stop if it would need a submission, a publication or an unsafe server change.
  **Stopped** with Phase D, before any of it ran.
- **Phase F, Validate and Scan:** the maintainer signs in to the portal; the repository's address; Validate and Scan; every warning recorded. **Run twice** before any submission, at the maintainer's choice ahead of Phases D and E, each time stopped at Review (§The portal, the GitHub App and the submission's boundary); to run again after the template changes.
- **Phase G, the submission:** only with the maintainer's explicit approval. Not happened.

## The gates, in order

Each is its own approval; none is merged with another. D187 set twelve gates; this is what became of them, and then the sequence D188 sets from here.
- D187's gates 1 to 6 are passed: the records pull request (PR #236), the repository's creation, the template's pull request with Phase A, Phase B, the correction pull request (the template repository's #2) and Phase C.
- D187's gate 9 (the portal's sign-in, Validate and Scan) ran ahead of gate 7 by the maintainer's choice, twice, with the template repository's pull requests #3 and #4 after them; it must run again.
- D187's gate 7 (Phases D and E) stopped on the proven defect; gates 8 and 10 to 12 (the evidence record, the submission, the documentation after the listing, a site pull request only if needed) are not reached. Record §GM holds the evidence so far.

The sequence from here (D188 (17)):
1. This Campertron records pull request (D188, §GM).
2. The Campertron library pull request.
3. The Campertron pull request for the adapters, the container metadata and the documentation.
4. `v0.6.1`'s readiness and release sequence (its candidate, its personal tests, its pre-tag dry run and its tag, each separately approved).
5. The corrected `v0.6.1` image published and verified.
6. The `campertron-unraid` pull request that adds the Beam port and updates its validation.
7. The portal's Validate and Scan after the template change.
8. The corrected private template's validation on the Unraid server.
9. The combined Phases D and E, restarted.
10. The final Campertron evidence records.
11. The final portal re-scan.
12. The separate, explicit approval of the submission.

After a listing, as D187 had it: the Campertron documentation pull request (`docs/docker.md` §Unraid and `docs/troubleshooting.md`, which say today that there is no template; the README's Docker pointer), and a separate site pull request only if the live site needs an Unraid listing's update (D87; its merge publishes it).

## The portal, the GitHub App and the submission's boundary

As seen on 2026-12-09 (§GM); the maintainer signed in himself, and no credential, account detail or identifier is recorded.
- **The GitHub App, a prerequisite the audit did not know:** the portal requires the GitHub App "Unraid Community Apps", published by the GitHub organization `unraid`, before Validate. It is installed for the one repository `ShaunAnthonyHathaway/campertron-unraid` only, with Contents read and Issues write. It has created no issue so far. Its repository selection and its permissions are not widened without the maintainer's approval, and it stays installed until it is removed in GitHub's settings.
- **Validate:** four checks passed (public, active, the MIT license, the App's access). **Scan:** seven checks passed, with no warning, no error and no duplicate, and the image pullable. Both ran again after the shorter Overview, with the same result.
- **Stopped at Review** (step 3 of 5) both times: "Continue to Submit" was never pressed, nothing was submitted, and the portal showed no stored draft.
- **The 2FA acknowledgement** did not appear before Review; where it is given remains a later gate.
- **The install fields:** the scan's answer and the Review page show only the name, the image, the category, the icon and the Overview's first 300 characters. How the feed handles `PostArgs`, `ExtraParams` and the `Config` entries stays unconfirmed until a listing exists.
- **Re-scan requirements:** Validate and Scan run again after the template gains the Beam port, and once more after the last template commit before the submission; each run is its own approval.
- **The submission's boundary:** nothing is submitted until `v0.6.1` is published and verified, the corrected template is merged and validated privately, Phases D and E have passed, the final Campertron evidence records are merged, the final re-scan has passed and the maintainer has approved the submission separately and explicitly.

## The blocker classes

- **A, the submission's prerequisites:** the template repository, the template's files and the profile (done); the GitHub App (installed for the one repository); the portal's sign-in, Validate and Scan (passed twice, to repeat after the template change); the 2FA acknowledgement (not shown before Review, a later gate).
- **B, evidence of safe operation:** `--user 99:100` (proven, with the ownership condition); SQLite and the monitoring lock on FUSE (Phase D's, not judged); receiving and sending by Beam through the template's port (Phase D's, after `v0.6.1`); the installation-time settings right before the submission, because a template change never reaches an installed container.
- **C, product defects:** one proven (2026-12-09, D188): in a bridge container a Beam receiver can bind and show only a Docker-internal address, so receiving by Beam from another computer does not work as the product presents it. Its correction is the patch release `v0.6.1` (§The proven defect and its correction). Until Phases D and E this class read "none proven".
- **D, template or documentation:** the secret variables left out; the server-name guidance (`allowedHosts`); the Beam receive port, added after `v0.6.1`; the folders' ownership condition and the repair of a 1654-owned installation; `/cache`'s use by searches and Monitoring; the sibling folders; `PostArgs` and Scan's verdict; the native image update explained; the installed template's persistence explained; the Unraid documentation after the listing; a note for manual installations whose files UID 1654 owns; `--monitor` as the alternative.
- **E, optional:** a health check; alternative branch entries; a forum topic; screenshots; the image's `created` label (a Dockerfile change, for a release); the unrelated IDE files; the interactive console's documentation in a container.
- **F, deferred, not required:** resilience; backup; diagnostics; preflight; update management in the application; desktop-managed web hosting; installers; HTTPS; a PUID and PGID feature; an integrated rollback.

## Open questions and evidence limits

Gates to settle, not assumptions; no technical-debt item is opened for them.
- Where the 2FA acknowledgement is given: it did not appear before the portal's Review, and remains a later gate.
- How the feed handles `PostArgs`, `ExtraParams` and the `Config` entries: unconfirmed, because Scan's answer does not show them; Unraid 7.4.1 itself ran `--web` and `--user 99:100` from the private template (Phase C).
- Settled: the permissions when Unraid creates the folders (the leaves 99:100 at 0755, their parent root's; Phase C) and UID 99's compatibility (UCA-D2).
- SQLite and the lock on FUSE: Phase D's, not judged. What the stopped run happened to show of the first-use preparation on the FUSE path is recorded in §GM as unclassified.
- Whether the moderators ask for a forum topic.
- Whether the host-network container already holds a proposed port; since D188 that includes 8791.
- The Unraid account's own 2FA state was not checked (the GitHub account's was read as a status only: enabled).
- Receiving by Beam in a container is implemented as D188 approves it, in the library (§GN) and in the web UI and the interactive console (§GO), on `master` only; it ran in a locally built image on one computer, through a port published on loopback (the release smoke test), and never from another computer; the IPv6 wildcard bind ran only in an isolated network namespace and remains to be tested in a container; the corrected behavior on Unraid remains to be tested after `v0.6.1`. The interactive console inside the container stays untested there (its container receive ran in the test suites only), and the template does not offer it.
- Scan's verdict on a second `Port` entry is unknown until the template changes.
- The update check was replayed against the current source and Campertron's live tag; Phase E must confirm the whole behavior on the installed Unraid 7.4.1. `updateUserTemplate()`'s behavior comes from the current source and its history; Phase E must confirm the saved template's result there.
- The server's Docker update notification was seen as Never check and not changed; no controlled change of a digest was made during the read-only audit.
- No Community Applications submission has occurred.
