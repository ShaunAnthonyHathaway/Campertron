# The Unraid Community Applications milestone: its audit, scope, decisions and plan

Authority: current. This file is the current authority for the Unraid Community Applications milestone's scope, decisions, template design, update and persistence model, gates, testing plan, blocker classes and open questions, as D187 locked them after the read-only audit of 2026-12-09 (its evidence: record §GL in `history/validation/gi_v0.6.0.md`). D184 placed the milestone right after `v0.6.0` (`roadmap-plans.md`); `current-state.md` says where it stands and what is authorized now.
A plan, not an implementation: no template repository, template, icon asset, image pull, container run, Unraid change, portal action or submission exists, and none is authorized by this file. Each gate below needs its own approval (§The gates, in order).

## Where it stands

- **The read-only audit is done** (2026-12-09 UTC, §GL) and Microsoft 365 Copilot accepted it, with the investigation of Unraid's native image updates and of installed templates that followed it. D187 locks the scope and the decisions below.
- **Not begun:** the template repository, the template, the icon assets, every test phase (A to G below), the portal's sign-in, Validate and Scan, the submission, a forum topic and the documentation after the listing.
- **The next gate:** the separate approval to create the public repository `ShaunAnthonyHathaway/campertron-unraid` from the official starter.
- **No product release is required** (§The audit's conclusion), unless later contained testing proves a genuine container defect; then D184's rule applies: the smallest product fix or a patch release, never a feature.

## The audit's conclusion

- The published `v0.6.0` image, `ghcr.io/shaunanthonyhathaway/campertronconsole` (its index `sha256:5d5dcad211729a990763395a4be3d97fdff3de055fdc3cdf02de4da255e94b58` under `0.6.0`, `0.6` and `latest`, `linux/amd64` and `linux/arm64`, its build provenance verified), can be listed honestly without a Campertron product release.
- No product change is proven necessary: every finding is solved in the template or the documentation.
- Two facts need contained evidence before the template is final (class B): the container's user on Unraid's appdata, and SQLite and the monitoring lock on Unraid's FUSE share path.
- The submission's own prerequisites are open (class A): the repository, its files, the 2FA acknowledgement, the portal's sign-in, Validate and Scan.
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
- What suits Unraid: the web UI with its settings, searches, results, monitoring, guided setup and Export and Import through the browser; the settings and the campground data persist in `/config`, the refresh's download in `/cache`.
  Not advertised in the first listing: the interactive console through Unraid's Console (untested in a container, a second process on the same `/config`), receiving by Beam (§Beam), `--monitor` alone (documented as an alternative, not a default).

## The milestone's scope (D187)

In scope: the separate template repository; the static template and its validation; the icon's deterministic derivatives of the approved artwork; isolated local container testing; staged testing on Unraid; the native image update's verification; the saved template's behavior verified; Validate and Scan; the submission, separately approved; the documentation corrections after the listing.
Out of scope unless proven a genuine requirement: `v0.7.0`'s desktop-managed web hosting; `v0.8.0`'s installers; `v0.9.0`'s operational resilience; update management inside Campertron; backup and restore; diagnostics; a health history; storage, permission or disk-space preflight; built-in HTTPS; Beam in the first default template; PUID and PGID support in Campertron; a new notification provider; ConsoleCalendarGenerator's work; `v1.0` stabilization; the public announcement.

## The decisions (D187, UCA-D1 to UCA-D8)

- **UCA-D1, the repository:** owner `ShaunAnthonyHathaway`, name `campertron-unraid`: separate, public, narrow in purpose, made from the official starter. Its creation is separately approved and has not happened. The name is meant to be permanent: a renamed or transferred template repository can be blacklisted (the maintainer's policy).
- **UCA-D2, the container's user:** the template may use `--user 99:100` (Unraid's `nobody:users`). **Provisional until Phase B proves it**, never final before:
  web mode starts; `/config` and `/cache` are writable; the database's preparation works; SQLite works; the monitoring lock works; the password and key files work; a restart and a recreation keep a usable ownership; nothing unexpectedly needs `/home/app` to be writable. An installed template is never refreshed later (§Installed templates), so it is not final and not submitted until proven.
- **UCA-D3, the image's tag:** `ghcr.io/shaunanthonyhathaway/campertronconsole:latest`. `latest` moves only to validated stable releases (D59, ER-29); Unraid compares the installed digest with `latest`'s (§Native image updates); it lets later stable images reach installations without editing each saved template; the exact, immutable tags stay for a deliberate pin; and a later change of the template's `Repository` would never reach an existing installation, so the first choice is the one that lasts.
- **UCA-D4, support:** `Support` is the Campertron repository's GitHub Issues and `Project` the Campertron repository. No Unraid forum topic unless Validate, Scan or the moderators prove it required, or the maintainer separately approves it.
- **UCA-D5, Beta:** the first listing is not marked Beta.
- **UCA-D6, the category:** `Tools:Utilities`.
- **UCA-D7, the Overview's meaning** (its final punctuation and incidental prose are fixed by the template's pull request, not here): Campertron watches Recreation.gov for campsites matching searches and can notify by email or ntfy. The container runs the web interface for settings, searches, results and Monitoring.
  The first start uses a one-time setup code from the container log. The web interface uses plain HTTP and must stay on a trusted home network, without forwarding from a router. The settings and the campground data persist in the Settings folder; the refresh's temporary data uses the Cache folder. Receiving by Beam needs a separately added port. Campertron is not affiliated with or endorsed by Recreation.gov.
- **UCA-D8, the icon:** the source is the approved canonical drawing `assets/icon/campertron-icon.svg` (ER-41); planned: `icon.svg` for the repository's profile and `images/campertron.png`, a deterministic 512 by 512 rendering of the SVG with its transparent corners kept, recorded with the source's hash, the tool and its version, the command, the dimensions, the output's hash and its MIT provenance. Not created by D187.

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
| `Shell` | `bash`, pending Phase B's confirmation |
| `Support` | `https://github.com/ShaunAnthonyHathaway/Campertron/issues` (UCA-D4) |
| `Project` | `https://github.com/ShaunAnthonyHathaway/Campertron` |
| `Overview` | UCA-D7's meaning; no `Description` element unless Scan's feedback proves it useful |
| `Category` | `Tools:Utilities` (UCA-D6); not Beta (UCA-D5) |
| `WebUI` | the literal macro below |
| `TemplateURL` | the raw address of `templates/campertron.xml` in `campertron-unraid`, on its `main` branch |
| `Icon` | the raw address of `images/campertron.png` in `campertron-unraid` (UCA-D8) |
| `ExtraParams` | `--user 99:100` (UCA-D2, provisional) |
| `PostArgs` | `--web`: the default mode is the web UI |
| Port | one: TCP 8790 to 8790, "Web UI port" |
| Paths | two sibling folders, read-write: `/mnt/user/appdata/campertron/config` to `/config`, `/mnt/user/appdata/campertron/cache` to `/cache` |
| Variables | none (§Secrets) |

The WebUI macro, literally: `http://[IP]:[PORT:8790]/`. Unraid replaces `[IP]` with the host's address and `[PORT:8790]` with the host port published for the container's 8790 (`getControlURL`); the starter's example has the same form. The instruction that approved this design wrote it without `[IP]:`, which would leave the link no host: the accepted audit's macro is kept (§GL).
Also decided: no Beam port in the first template; no Docker socket; no broad host mount and no Unraid management path; no hard-coded pool path such as `/mnt/cache/…`; no health check for the first listing; the forum support topic deferred and separately approved. The cache folder is a sibling of the settings folder, never inside `/config`.

## Persistence, network, secrets and Beam

- **Persistence and FUSE:** the default stays under `/mnt/user/appdata/campertron/`, never a direct pool path. Phase D tests SQLite and the monitoring lock through this server's FUSE-backed appdata path.
  If that fails: stop, keep the evidence, and recommend a server-specific direct-pool path only with a warning that it does not carry to other servers; a pool's name is never made universal, and no later resilience feature is classed required without evidence.
- **Network:** bridge with one published port. Nothing needs host networking: the web UI needs only its published port, and everything else is outbound HTTPS and SMTP. The web UI is plain HTTP for a trusted home network; its port is never forwarded from a router, and no reverse proxy is assumed.
  Its Host check accepts an IP address and the container's own name, so opening it by the server's name needs that name in `allowedHosts` (Settings > Web), which the documentation will say.
- **Secrets:** the first template has no `CAMPERTRON_EMAIL_PASSWORD`, no `CAMPERTRON_NTFY_TOKEN` and no other optional secret variable. Unraid passes an empty variable (`-e NAME=''`); Campertron takes a set variable, even an empty one, as the chosen source with no fallback (business-rules-settings §27, §28), so an empty field would shadow a password file or the web UI's saved password.
  `Mask` hides a value only on Unraid's page: it stays in Docker's metadata and in the saved user template. A later correction of the source template would never remove or repair such a variable in an existing installation. The documented choices stay the web UI's forms, or a password or token file in `/config`.
- **Beam:** not in the first template, and no Beam port published by default. The documentation will say that sending needs no inbound port; that receiving needs a deliberately added mapping, and testing; that Export and Import through the browser are the reliable default; and that a later addition to the source template never adds a Beam port to an existing installation. Beam is not tested in Phase A or B unless an existing claim needs it.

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
- So, before the submission: `--web` right; `--user 99:100` proven; `/config` and `/cache` right; TCP 8790 and the WebUI macro right; the secret variables left out. Leaving Beam out means an existing installation goes on without a Beam mapping unless its user edits or reinstalls it.
  A later correction never repairs an existing installation silently; a material defect found after the listing may need documentation and an explicit procedure for existing users.
- **The template repository's security:** a compromised template repository can affect new installations and a user's deliberate later use of its material; it would not silently rewrite the containers already installed. A ruleset or branch protection on its `main` stays worthwhile, because new installations trust it; creating one is a separately approved hosted setting.

## The staged testing plan

Phases A to G are this milestone's own, unrelated to `v0.1.1`'s Phases A to D. Each needs its own approval; none is done.
- **Phase A, static:** the XML well formed; the fields against the field reference and the starter; no `<`, `&` or `;` in a value or description; the URLs; the icon's dimensions and hashes; the license.
- **Phase B, isolated local runs:** the `0.6.0` digest pulled and run contained, in temporary folders owned 99:100 at modes 0755 and 0777: `--web` under `--user 99:100` and under the image's own user; the setup code; the sign-in; a save; the database's preparation; the monitoring lock; `--healthcheck`; `bash` present; the stop's timing; a recreation keeps the data; an empty `CAMPERTRON_EMAIL_PASSWORD=` reproduces the shadowing. Loopback and stand-ins only.
- **Phase C, a private template on Unraid:** the XML as a user template, without Developer Mode if possible (its installation is its own approval); the folders' ownership and mode as Unraid creates them, `[IP]`, the Logs.
- **Phase D, one real installation:** named `Campertron-test`, a host port such as 18790, `/mnt/user/appdata/campertron-test/config` and `…/cache`; SQLite and the monitoring lock through the FUSE path; Export and Import through the browser. **No real ntfy send is required:** notifications are judged by automated or loopback evidence.
  The maintainer's own judgment stays short: the first start's setup-code flow, the sign-in to the web UI, the web UI's basic practical use, and one manual search only if a real search is needed to prove the container's normal operation.
- **Phase E, lifecycle, update and the saved template:** restart, update, edit and recreate, removal keeping appdata, reinstallation from Previous Apps; a port conflict's and a permission mismatch's negative controls. And on the installed Unraid 7.4.1:
  the image's update: the installed image's digest; `latest` resolved through Unraid's own check; the decision by digest; the server's manual or scheduled trigger as it is; a safe test tag or controlled evidence only if moving `latest` is impossible or inappropriate; the production `latest` never altered, and no test image published without its own approval.
  The saved template: its fields recorded; a harmless field changed in the private source template; Unraid 7.4.1's normal safe check or refresh used; the existing installation's saved template unchanged; a new installation seeing the changed source where it should; every test object restored and removed; the actual 7.4.1 behavior recorded; stop if it would need a submission, a publication or an unsafe server change.
- **Phase F, Validate and Scan:** the maintainer signs in to the portal; the repository's address; Validate and Scan; every warning recorded.
- **Phase G, the submission:** only with the maintainer's explicit approval.

## The gates, in order

Each is its own approval; none is merged with another.
1. The Campertron records pull request (D187, §GK, §GL).
2. The separate approval to create the public `campertron-unraid` repository from the official starter.
3. The template's implementation pull request and Phase A's static validation.
4. The separate approval of Phase B: the image's pull and the contained runs.
5. A template correction pull request, only if needed.
6. The separate approval of Phase C, the private template.
7. The separate approval of Phases D and E on the real Unraid server.
8. The Campertron evidence-record pull request.
9. The separate approval of the portal's sign-in, Validate and Scan.
10. The separate, explicit approval of the submission.
11. The Campertron documentation pull request after the listing (`docs/docker.md` §Unraid and `docs/troubleshooting.md`, which say today that there is no template; the README's Docker pointer).
12. A separate site pull request, only if the live site needs an Unraid listing's update (D87; its merge publishes it).

## The blocker classes

- **A, the submission's prerequisites:** the template repository; the template's files and the profile; the 2FA acknowledgement; the portal's sign-in; Validate and Scan.
- **B, evidence of safe operation:** `--user 99:100`; SQLite and the monitoring lock on FUSE; the installation-time settings right before the submission, because a template change never reaches an installed container.
- **C, product defects:** none proven.
- **D, template or documentation:** the secret variables left out; the server-name guidance (`allowedHosts`); Beam left out; the sibling folders; `PostArgs` and Scan's verdict; the native image update explained; the installed template's persistence explained; the Unraid documentation after the listing; a note for manual installations whose files UID 1654 owns; `--monitor` as the alternative.
- **E, optional:** a health check; alternative branch entries; a forum topic; screenshots; the image's `created` label (a Dockerfile change, for a release); the unrelated IDE files; the interactive console's documentation in a container.
- **F, deferred, not required:** resilience; backup; diagnostics; preflight; update management in the application; desktop-managed web hosting; installers; HTTPS; a PUID and PGID feature; an integrated rollback.

## Open questions and evidence limits

Gates to settle, not assumptions; no technical-debt item is opened for them.
- Where the 2FA acknowledgement is given after the portal's sign-in, and what follows the sign-in at all.
- The effective permissions and umask when Unraid creates the folders.
- UID 99's compatibility; SQLite and the lock on FUSE.
- Whether Scan accepts `--user 99:100` and `PostArgs` unchanged; whether the moderators ask for a forum topic.
- Whether the host-network container already holds a proposed port.
- The Unraid account's own 2FA state was not checked (the GitHub account's was read as a status only: enabled).
- Receiving by Beam stays untested and out of the first template; the interactive console inside the container stays untested and unadvertised.
- The update check was replayed against the current source and Campertron's live tag; Phase E must confirm the whole behavior on the installed Unraid 7.4.1. `updateUserTemplate()`'s behavior comes from the current source and its history; Phase E must confirm the saved template's result there.
- The server's Docker update notification was seen as Never check and not changed; no controlled change of a digest was made during the read-only audit.
