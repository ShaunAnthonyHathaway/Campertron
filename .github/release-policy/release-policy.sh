#!/usr/bin/env bash
# Release policy for .github/workflows/release.yml, sourced by its steps and exercised by
# test-release-policy.sh. See docs/ai-context/build-and-test.md §Release workflow.
#
# Policy:
# - Every published version becomes a normal (non-prerelease) GitHub release and is marked Latest,
#   including SemVer pre-release versions (a hyphen, e.g. 0.1.0-beta.4), so the newest release always
#   appears on the repository page. GitHub does not allow a prerelease to be Latest.
# - SemVer pre-release versions are still treated as pre-releases for Docker and in the release notes:
#   the image gets only the exact version tag; Docker `latest` and the MAJOR.MINOR alias are not updated.
# - Stable versions get the exact tag, MAJOR.MINOR and `latest` in GHCR.
# - The exact version tag is never moved. A stable version's MAJOR.MINOR and `latest` are created, kept, or moved
#   forward from an image whose version label is an older stable version; never backward (publish_oci_archive, D59).

RELEASE_RIDS_DEFAULT="linux-arm linux-arm64 linux-x64 osx-arm64 osx-x64 win-arm64 win-x64 win-x86"
# The platforms whose archives release.yml runs natively before anything is published (R8, S2): linux-x64 and
# linux-arm64 in the smoke job, the others in native-smoke. test-release-policy.sh checks that the workflow runs exactly
# these.
NATIVE_SMOKE_RIDS_DEFAULT="linux-arm64 linux-x64 osx-arm64 osx-x64 win-arm64 win-x64"
# Compatibility execution (S2): the win-x86 archives run as 32-bit processes on the 64-bit Windows runner (WOW64), which
# is how most people run them, but it is not a 32-bit Windows system and is never called native.
COMPAT_SMOKE_RIDS_DEFAULT="win-x86"
NATIVE_SMOKE_TEXT="yes: console clean install and GUI smoke test"
COMPAT_SMOKE_TEXT="on 64-bit Windows: console clean install and GUI smoke test"
NOT_NATIVE_TEXT="no: supported and cross-built, not run natively"
NATIVE_SMOKE_STATEMENT="linux-arm64, linux-x64, osx-arm64, osx-x64, win-arm64 and win-x64 are run natively in CI before publication: the console's clean install and the GUI's built-in smoke test (window, data, clean close). win-x86 runs the same tests as a 32-bit process on 64-bit Windows, not on a 32-bit system. The Linux ARM build is exercised under pinned QEMU user-mode emulation during release validation. This is compatibility evidence, not native-hardware testing."
CONTAINER_SMOKE_STATEMENT="Both images are run in CI before publication."
# The web UI (D92, D113): the console hosts it (CampertronConsole --web, port 8790, every network interface by default, a
# password by default, plain HTTP only). The generated Downloads and Docker sections say how to start and reach it and how to
# keep it off the Internet; the details stay in its guide, linked on master by an absolute address (web_ui_guide_url), as the
# curated notes do, because a release body does not resolve a repository-relative link. validate_notes checks these texts.
WEB_UI_STATEMENT="**The web UI:** run \`CampertronConsole --web\` (on Windows \`CampertronConsole.exe --web\`), then open \`http://<this computer's name or address>:8790/\` in a browser, or \`http://localhost:8790/\` on the same computer. Web mode listens on port 8790 on every network interface; \`--listen 127.0.0.1\` (or \`--listen localhost\`) keeps it to this computer, and \`--port\` chooses another port. A password is on by default: the first start writes a one-time setup code to its output; enter it in the browser, choose the password and continue the setup there."
WEB_HTTP_STATEMENT="**It speaks plain HTTP only.** Campertron has no HTTPS server of its own, and the password protects the pages, not the connection: whoever can watch the network traffic can read the password and the session. Use it on this computer or on a home network you trust, and never forward a router port to it or expose it to the Internet. For access from outside your network, put it behind an HTTPS reverse proxy that you run and set up as the guide describes, and keep the web UI itself off the network."
CONTAINER_MOUNT_STATEMENT="Mount two folders: \`/config\` for your settings, searches, \`Camp.History\` and the campground list (back it up), and \`/cache\`, into which a refresh of the campground data downloads. The container refuses to start without them, and its user, ID 1654, must be able to write to both. Without \`--web\` it runs the monitoring headless, with \`outputTo: Email\`, \`outputTo: Ntfy\` or \`outputTo: Notifications\`. For the web UI, add \`--web\` and publish port 8790:"
CONTAINER_WEB_STATEMENT="Then read the setup code with \`docker logs campertron\` and open \`http://<the computer's name or address>:8790/\`. To keep the web UI to the computer Docker runs on, publish \`127.0.0.1:8790:8790\` instead."

# web_ui_guide_url REPOSITORY -> the web UI guide on master; docker_guide_url REPOSITORY -> the Docker guide on master (until
# D165 the README's Docker section, which since phase 25 only introduces the container and links that guide: the folders'
# preparation, Docker Compose with its health check and the secrets are the guide's)
web_ui_guide_url() { echo "https://github.com/$1/blob/master/docs/web-ui.md"; }
docker_guide_url() { echo "https://github.com/$1/blob/master/docs/docker.md"; }

# docker_tag_args IMAGE VERSION PRERELEASE  -> "--tag IMAGE:VERSION [--tag IMAGE:MAJOR.MINOR --tag IMAGE:latest]"
docker_tag_args() {
  local image="$1" version="$2" prerelease="$3"
  local tags="--tag $image:$version"
  if [ "$prerelease" != "true" ]; then
    tags="$tags --tag $image:${version%.*} --tag $image:latest"
  fi
  echo "$tags"
}

# github_release_flags PRERELEASE -> flags for `gh release create` / `gh release edit`.
# Always a normal release marked Latest; PRERELEASE is accepted only to make the policy explicit.
github_release_flags() {
  echo "--latest"
}

# expected_archives VERSION [RIDS] -> the 16 expected archive names, sorted, one per line
expected_archives() {
  local version="$1" rids="${2:-$RELEASE_RIDS_DEFAULT}" app rid ext
  for app in console gui; do
    for rid in $rids; do
      case "$rid" in win-*) ext=zip ;; *) ext=tar.gz ;; esac
      echo "campertron-$app-$version-$rid.$ext"
    done
  done | sort
}

# render_notes VERSION PRERELEASE IMAGE REPOSITORY [RIDS] -> RELEASE_NOTES.md on stdout
render_notes() {
  local version="$1" prerelease="$2" image="$3" repository="$4" rids="${5:-$RELEASE_RIDS_DEFAULT}" rid ext smoke status
  if [ "$prerelease" = "true" ]; then
    status="**Pre-release version.** \`$version\` is a SemVer pre-release. It is published as a normal GitHub release and marked Latest, so it appears on the repository page. The container image is tagged \`$version\` only: Docker \`latest\` and the stable aliases are not updated."
  else
    status="**Stable release.** Published as a normal GitHub release and marked Latest. The container image is tagged \`$version\`, \`${version%.*}\` and \`latest\`."
  fi
  echo "# Campertron $version"
  echo
  echo "$status"
  echo
  echo "## Downloads"
  echo "Each platform has a **console** archive (search, notifications by email, ntfy, Pushover, OpenClaw or a webhook, the interactive console and the web UI) and a **GUI** archive (campground lookup, settings and search editing, searches on request, and the Monitoring while its window is open). Extract an archive and run \`CampertronConsole\` or \`CampertronGUI\`. No .NET installation is needed."
  echo
  echo "| Platform | Console | GUI | Smoke test in CI |"
  echo "|---|---|---|---|"
  for rid in $rids; do
    case "$rid" in win-*) ext=zip ;; *) ext=tar.gz ;; esac
    case " $NATIVE_SMOKE_RIDS_DEFAULT " in
      *" $rid "*) smoke="$NATIVE_SMOKE_TEXT" ;;
      *) case " $COMPAT_SMOKE_RIDS_DEFAULT " in *" $rid "*) smoke="$COMPAT_SMOKE_TEXT" ;; *) smoke="$NOT_NATIVE_TEXT" ;; esac ;;
    esac
    echo "| \`$rid\` | \`campertron-console-$version-$rid.$ext\` | \`campertron-gui-$version-$rid.$ext\` | $smoke |"
  done
  echo
  echo "$NATIVE_SMOKE_STATEMENT"
  echo
  echo "- **macOS:** the binaries are not signed or notarized. If Gatekeeper blocks them, run \`xattr -dr com.apple.quarantine <extracted folder>\`. The GUI is a plain executable, not an \`.app\` bundle."
  echo "- **Windows:** the binaries are not signed, so SmartScreen may warn on first start."
  echo
  echo "$WEB_UI_STATEMENT"
  echo
  echo "$WEB_HTTP_STATEMENT"
  echo
  echo "The [web UI guide]($(web_ui_guide_url "$repository")) covers the command-line options, the password, \`Web.yaml\`, reverse proxies and the health check."
  echo
  echo "## Compatibility with older versions"
  echo "Do not run versions older than 0.1.0-beta.4 (the 2024 \`v0.1-beta\` downloads, which run on .NET 9 or older) on the same user account as this version. All versions share the \`CampertronConfig\` data folder, and the old versions read the state from a database column that now holds ZIP codes, so their GUI lists ZIP codes such as \`01005\` as states. Delete old copies instead of running them."
  echo
  echo "To identify a copy: \`CampertronConsole --version\` and \`CampertronGUI --version\` print the version and the .NET runtime (added after 0.1.0-beta.4). In any version, the console's View Config shows the .NET version it runs on in its \`Framework =>\` line: .NET 10 or later for 0.1.0-beta.4 and later, and .NET 9 or older for the old versions."
  echo
  echo "## Docker"
  echo "\`docker pull $image:$version\` (linux/amd64 and linux/arm64). $CONTAINER_SMOKE_STATEMENT $CONTAINER_MOUNT_STATEMENT"
  echo
  echo '```sh'
  echo 'docker run -d --name campertron \'
  echo '  --volume ~/campertron/config:/config \'
  echo '  --volume ~/campertron/cache:/cache \'
  echo '  --publish 8790:8790 \'
  echo "  $image:$version --web"
  echo '```'
  echo
  echo "$CONTAINER_WEB_STATEMENT The [Docker guide]($(docker_guide_url "$repository")) shows how to prepare the folders, Docker Compose with a health check, and secrets."
  echo
  echo "## Verify your download"
  echo "- Checksums: \`sha256sum -c SHA256SUMS.txt --ignore-missing\`"
  echo "- Build provenance: \`gh attestation verify <file> --repo $repository\`"
}

# validate_notes NOTES_FILE VERSION PRERELEASE IMAGE EXPECTED_ARCHIVES_FILE
# Prints "::error::Release notes: ..." and returns 1 on the first problem; returns 0 when valid.
validate_notes() {
  local notes="$1" version="$2" prerelease="$3" image="$4" expected="$5" archive
  _vn_fail() { echo "::error::Release notes: $1"; return 1; }
  head -n 1 "$notes" | grep -qxF "# Campertron $version" || { _vn_fail "title does not name version $version"; return 1; }
  grep -qF "marked Latest" "$notes" || { _vn_fail "does not state that the release is marked Latest"; return 1; }
  if grep -qiE "published as a GitHub prerelease|not marked as the latest" "$notes"; then
    _vn_fail "claims the GitHub release is a prerelease or not Latest"; return 1
  fi
  if [ "$prerelease" = "true" ]; then
    grep -qF "**Pre-release version.**" "$notes" || { _vn_fail "pre-release version status missing"; return 1; }
    if grep -qF "**Stable release.**" "$notes"; then _vn_fail "pre-release notes claim a stable release"; return 1; fi
    grep -qF "The container image is tagged \`$version\` only: Docker \`latest\` and the stable aliases are not updated." "$notes" \
      || { _vn_fail "pre-release notes do not say Docker latest and stable aliases are unchanged"; return 1; }
  else
    grep -qF "**Stable release.**" "$notes" || { _vn_fail "stable status missing"; return 1; }
    if grep -qF "**Pre-release version.**" "$notes"; then _vn_fail "stable notes claim a pre-release"; return 1; fi
    grep -qF "The container image is tagged \`$version\`, \`${version%.*}\` and \`latest\`." "$notes" \
      || { _vn_fail "stable notes do not list the exact, MAJOR.MINOR and latest Docker tags"; return 1; }
  fi
  while read -r archive; do
    [ "$(grep -cF "\`$archive\`" "$notes")" -eq 1 ] || { _vn_fail "archive $archive is not listed exactly once"; return 1; }
  done < "$expected"
  [ "$(grep -c '^| `' "$notes")" -eq 8 ] || { _vn_fail "platform table does not have 8 rows"; return 1; }
  local rid native=0 compat=0
  for rid in $NATIVE_SMOKE_RIDS_DEFAULT; do
    grep -F "| \`$rid\` |" "$notes" | grep -qF "$NATIVE_SMOKE_TEXT" || { _vn_fail "$rid smoke-test row is wrong"; return 1; }
    native=$((native + 1))
  done
  for rid in $COMPAT_SMOKE_RIDS_DEFAULT; do
    grep -F "| \`$rid\` |" "$notes" | grep -qF "$COMPAT_SMOKE_TEXT" || { _vn_fail "$rid compatibility smoke-test row is wrong"; return 1; }
    compat=$((compat + 1))
  done
  [ "$(grep -cF "$NATIVE_SMOKE_TEXT" "$notes")" -eq "$native" ] || { _vn_fail "a platform that is not run natively is marked as smoke-tested"; return 1; }
  [ "$(grep -cF "$COMPAT_SMOKE_TEXT" "$notes")" -eq "$compat" ] || { _vn_fail "a platform that is not run on 64-bit Windows is marked as run there"; return 1; }
  [ "$(grep -cF "$NOT_NATIVE_TEXT" "$notes")" -eq $((8 - native - compat)) ] || { _vn_fail "the $((8 - native - compat)) platforms that are not run are not all marked as not run"; return 1; }
  grep -qF "$NATIVE_SMOKE_STATEMENT" "$notes" || { _vn_fail "smoke-test statement (native, 64-bit Windows, linux-arm emulated) missing"; return 1; }
  grep -qF "$CONTAINER_SMOKE_STATEMENT" "$notes" || { _vn_fail "container smoke-test statement missing"; return 1; }
  grep -qxF "## Compatibility with older versions" "$notes" || { _vn_fail "compatibility section missing"; return 1; }
  grep -qF "Do not run versions older than 0.1.0-beta.4" "$notes" || { _vn_fail "warning against running versions older than 0.1.0-beta.4 missing"; return 1; }
  grep -qF "\`CampertronConsole --version\` and \`CampertronGUI --version\`" "$notes" || { _vn_fail "--version instructions missing"; return 1; }
  grep -qF "docker pull $image:$version" "$notes" || { _vn_fail "Docker pull command for $image:$version missing"; return 1; }
  grep -qF "linux/amd64 and linux/arm64" "$notes" || { _vn_fail "Docker platforms missing"; return 1; }
  # The web UI (D113): how to start and reach it natively and in the container, and the plain-HTTP warning, as render_notes
  # writes them; the Docker example's image is this version's, its lines exactly these and in this order.
  grep -qxF "$WEB_UI_STATEMENT" "$notes" || { _vn_fail "web UI statement (CampertronConsole --web, port 8790, --listen 127.0.0.1, the setup code) missing"; return 1; }
  grep -qxF "$WEB_HTTP_STATEMENT" "$notes" || { _vn_fail "web UI plain-HTTP statement (no HTTPS of its own, never exposed to the Internet, an HTTPS reverse proxy) missing"; return 1; }
  grep -qE '^The \[web UI guide\]\(https://github\.com/[^/()]+/[^/()]+/blob/master/docs/web-ui\.md\) covers ' "$notes" || { _vn_fail "absolute link to the web UI guide missing"; return 1; }
  grep -qF "$CONTAINER_MOUNT_STATEMENT" "$notes" || { _vn_fail "Docker statement (/config, /cache, user ID 1654, --web, port 8790) missing"; return 1; }
  local text block
  text="$(cat -- "$notes")"
  block=$'```sh\ndocker run -d --name campertron \\\n  --volume ~/campertron/config:/config \\\n  --volume ~/campertron/cache:/cache \\\n  --publish 8790:8790 \\\n  '"$image:$version"$' --web\n```'
  [[ $'\n'"$text"$'\n' == *$'\n\n'"$block"$'\n\n'* ]] || { _vn_fail "Docker web UI example (docker run with /config, /cache, port 8790 and $image:$version --web) missing or changed"; return 1; }
  { grep -qF "$CONTAINER_WEB_STATEMENT The [Docker guide](https://github.com/" "$notes" \
    && grep -qE '^Then .* The \[Docker guide\]\(https://github\.com/[^/()]+/[^/()]+/blob/master/docs/docker\.md\) shows ' "$notes"; } \
    || { _vn_fail "Docker web UI statement (docker logs, 127.0.0.1:8790:8790) or the absolute link to the Docker guide missing"; return 1; }
  grep -qF "sha256sum -c SHA256SUMS.txt" "$notes" || { _vn_fail "checksum instructions missing"; return 1; }
  grep -qF "gh attestation verify <file> --repo " "$notes" || { _vn_fail "build provenance (attestation) instructions missing"; return 1; }
  return 0
}

# ---------------------------------------------------------------------------------------------------------
# Curated release notes (decision D30, R7). A reviewed, version-specific fragment
# .github/release-notes/v<VERSION>.md is merged to master before the tag. A publishing tag run composes it
# with the generated sections (render_notes) and publishes exactly that body; it never falls back to the
# template. Dry runs (pull requests, workflow_dispatch) use the template for their synthetic version.
# The functions below print "::error::..." on stderr, so their stdout stays usable as file content.
RELEASE_NOTES_DIR_DEFAULT=".github/release-notes"
# GitHub limits a release body to 125,000 characters; counting bytes is stricter (a character is >= 1 byte).
RELEASE_BODY_MAX_BYTES=125000
SEMVER_PATTERN='(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)(-[0-9A-Za-z-]+(\.[0-9A-Za-z-]+)*)?'

# is_semver VERSION -> 0 if VERSION is MAJOR.MINOR.PATCH[-prerelease] (no leading "v", no leading zeros)
is_semver() { [[ "$1" =~ ^${SEMVER_PATTERN}$ ]]; }

# semver_prerelease VERSION -> "true" for a SemVer pre-release (contains a hyphen), otherwise "false"
semver_prerelease() { if [[ "$1" == *-* ]]; then echo true; else echo false; fi; }

# is_stable_semver VERSION -> 0 if VERSION is a stable MAJOR.MINOR.PATCH (SemVer, no pre-release part)
is_stable_semver() { is_semver "$1" && [ "$(semver_prerelease "$1")" = false ]; }

# semver_stable_compare A B -> prints -1, 0 or 1 as the stable version A is older than, equal to or newer than the stable
# version B, comparing MAJOR, MINOR and PATCH as numbers of any length (SemVer has no leading zeros, so a longer number is
# the greater one; equal lengths are compared 15 digits at a time). Returns 1 and prints nothing if either is not stable.
semver_stable_compare() {
  local a="$1" b="$2" i k x y
  local -a pa pb
  { is_stable_semver "$a" && is_stable_semver "$b"; } || return 1
  IFS=. read -r -a pa <<< "$a"; IFS=. read -r -a pb <<< "$b"
  for i in 0 1 2; do
    x="${pa[i]}"; y="${pb[i]}"
    if [ "${#x}" -ne "${#y}" ]; then if [ "${#x}" -lt "${#y}" ]; then echo -1; else echo 1; fi; return 0; fi
    for ((k = 0; k < ${#x}; k += 15)); do
      if ((10#${x:k:15} < 10#${y:k:15})); then echo -1; return 0; fi
      if ((10#${x:k:15} > 10#${y:k:15})); then echo 1; return 0; fi
    done
  done
  echo 0
}

# curated_notes_path VERSION [DIR] -> DIR/vVERSION.md
curated_notes_path() { echo "${2:-$RELEASE_NOTES_DIR_DEFAULT}/v$1.md"; }

_cn_fail() { echo "::error::Curated release notes $1: $2" >&2; return 1; }

# validate_curated_fragment FILE VERSION
# A fragment is the curated part only: it starts with "## What's new in VERSION" and must not contain any
# generated section, status text or release-flag statement. Its bytes are never changed.
validate_curated_fragment() {
  local file="$1" version="$2" first last hit
  is_semver "$version" || { _cn_fail "$file" "version '$version' is not MAJOR.MINOR.PATCH[-prerelease]"; return 1; }
  { [ -f "$file" ] && [ ! -L "$file" ]; } || { _cn_fail "$file" "missing or not a regular file"; return 1; }
  [ "$(basename -- "$file")" = "v$version.md" ] || { _cn_fail "$file" "file name must be v$version.md"; return 1; }
  [ -s "$file" ] || { _cn_fail "$file" "file is empty"; return 1; }
  iconv -f UTF-8 -t UTF-8 -- "$file" > /dev/null 2>&1 || { _cn_fail "$file" "not valid UTF-8"; return 1; }
  [ "$(tr -d '\000' < "$file" | wc -c)" -eq "$(wc -c < "$file")" ] || { _cn_fail "$file" "contains NUL bytes"; return 1; }
  if LC_ALL=C grep -qa $'\r' -- "$file"; then _cn_fail "$file" "contains carriage returns (use LF line endings)"; return 1; fi
  [ "$(tail -c 1 -- "$file" | od -An -tx1 | tr -d ' \n')" = "0a" ] || { _cn_fail "$file" "does not end with a newline"; return 1; }
  last="$(tail -n 1 -- "$file")"
  [[ "$last" =~ [^[:space:]] ]] || { _cn_fail "$file" "ends with a blank line (end with exactly one newline after the last text line)"; return 1; }
  first="$(head -n 1 -- "$file")"
  [ "$first" = "## What's new in $version" ] || { _cn_fail "$file" "first line must be exactly: ## What's new in $version"; return 1; }
  [ "$(grep -caE "^ {0,3}#+[[:space:]]+What's new in " -- "$file")" -eq 1 ] \
    || { _cn_fail "$file" "has more than one \"What's new in\" heading"; return 1; }
  if grep -qaE '^ {0,3}#([[:space:]]|$)' -- "$file"; then _cn_fail "$file" "contains a level-one heading (# ...); the generated title is the only one"; return 1; fi
  if grep -qaE '^ {0,3}=+[[:space:]]*$' -- "$file"; then _cn_fail "$file" "contains a level-one setext heading underline (===)"; return 1; fi
  hit="$(grep -aiE '^ {0,3}##[[:space:]]+(downloads|compatibility with older versions|docker|verify your download)[[:space:]#]*$' -- "$file" | head -n 1 || true)"
  [ -z "$hit" ] || { _cn_fail "$file" "duplicates the generated heading '$hit'"; return 1; }
  if grep -qaF '**Pre-release version.**' -- "$file" || grep -qaF '**Stable release.**' -- "$file"; then
    _cn_fail "$file" "contains a generated status marker (**Pre-release version.** or **Stable release.**)"; return 1
  fi
  # Release-status statements belong to the generated status line only. These patterns match claims about
  # the GitHub release flags, not ordinary prose such as "Upgrading from 0.1.0-beta.8" or "the latest beta".
  hit="$(grep -aioE '\bmarked[[:space:]]+(as[[:space:]]+)?(the[[:space:]]+)?latest\b|\bgithub[[:space:]]+pre-?release|\b(is|as)[[:space:]]+(not[[:space:]]+)?(the[[:space:]]+)?latest[[:space:]]+release\b|\b(published|released)[[:space:]]+as[[:space:]]+(a[[:space:]]+)?(normal|stable|draft|pre-?release)\b' -- "$file" | head -n 1 || true)"
  [ -z "$hit" ] || { _cn_fail "$file" "states the GitHub release status ('$hit'); that is generated, not curated"; return 1; }
  if grep -qaE '^[[:space:]]*\|[[:space:]]*`' -- "$file"; then _cn_fail "$file" "contains a downloads-table row (| \`...); the table is generated"; return 1; fi
  hit="$(expected_archives "$version" | grep -aoFf - -- "$file" | head -n 1 || true)"
  [ -z "$hit" ] || { _cn_fail "$file" "names the archive $hit, which the generated table already lists exactly once"; return 1; }
  return 0
}

# compose_notes VERSION PRERELEASE IMAGE REPOSITORY FRAGMENT -> the complete release body on stdout:
# generated lines 1-4 (title, blank, status, blank), the fragment byte for byte, one blank line, then the
# generated sections from line 5 ("## Downloads") on.
compose_notes() (
  version="$1"; prerelease="$2"; image="$3"; repository="$4"; fragment="$5"
  [ "$prerelease" = "$(semver_prerelease "$version")" ] || { _cn_fail "$fragment" "prerelease=$prerelease does not match version $version"; exit 1; }
  validate_curated_fragment "$fragment" "$version" || exit 1
  tmp="$(mktemp -d)"; trap 'rm -rf "$tmp"' EXIT
  render_notes "$version" "$prerelease" "$image" "$repository" > "$tmp/template.md"
  if [ "$(sed -n 1p "$tmp/template.md")" != "# Campertron $version" ] || [ -n "$(sed -n 2p "$tmp/template.md")" ] \
    || [ -n "$(sed -n 4p "$tmp/template.md")" ] || [ "$(sed -n 5p "$tmp/template.md")" != "## Downloads" ]; then
    _cn_fail "$fragment" "generated template no longer has the expected title/status/Downloads layout"; exit 1
  fi
  { head -n 4 "$tmp/template.md"; cat -- "$fragment"; echo; tail -n +5 "$tmp/template.md"; } > "$tmp/body.md"
  size="$(wc -c < "$tmp/body.md")"
  [ "$size" -le "$RELEASE_BODY_MAX_BYTES" ] || { _cn_fail "$fragment" "composed body is $size bytes, over the $RELEASE_BODY_MAX_BYTES limit"; exit 1; }
  cat "$tmp/body.md"
)

# assemble_release_notes PUBLISH VERSION PRERELEASE IMAGE REPOSITORY [DIR] -> release body on stdout.
# PUBLISH=true: the fragment DIR/vVERSION.md is required and composed; there is no template-only fallback.
# Otherwise (a dry run, which cannot publish): the generated template for the synthetic version.
assemble_release_notes() {
  local publish="$1" version="$2" prerelease="$3" image="$4" repository="$5" dir="${6:-$RELEASE_NOTES_DIR_DEFAULT}" path
  if [ "$publish" = "true" ]; then
    path="$(curated_notes_path "$version" "$dir")"
    { [ -e "$path" ] || [ -L "$path" ]; } \
      || { _cn_fail "$path" "required to publish $version and missing from this commit; template-only notes are never published"; return 1; }
    compose_notes "$version" "$prerelease" "$image" "$repository" "$path"
  else
    render_notes "$version" "$prerelease" "$image" "$repository"
  fi
}

# notes_preview_block TITLE FILE -> a Markdown block with the SHA-256, the size and the body in a code fence
notes_preview_block() {
  local title="$1" file="$2" sha bytes ticks fence
  sha="$(sha256sum < "$file" | cut -d' ' -f1)"; bytes="$(wc -c < "$file" | tr -d ' ')"
  ticks="$( (grep -ao '`\+' -- "$file" || true) | awk '{ if (length($0) > m) m = length($0) } END { print m + 0 }')"
  [ "$ticks" -ge 3 ] || ticks=2
  fence="$(printf '%*s' "$((ticks + 1))" '' | tr ' ' '`')"
  echo "#### $title"
  echo "- Composed release body SHA-256: \`$sha\` ($bytes bytes)"
  echo
  echo "<details><summary>Composed release body</summary>"
  echo
  echo "${fence}markdown"
  cat -- "$file"
  echo "$fence"
  echo
  echo "</details>"
  echo
}

# check_curated_notes_dir DIR IMAGE REPOSITORY -> Markdown preview on stdout, errors on stderr.
# DIR may hold README.md and v<SemVer>.md fragments only. Every fragment must validate, compose for its own
# version (pre-release or stable from its file name) and pass validate_notes. A future version without a
# fragment is not an error here; only a publishing tag run requires its fragment (assemble_release_notes).
check_curated_notes_dir() (
  dir="$1"; image="$2"; repository="$3"; rc=0; count=0
  [ -d "$dir" ] || { _cn_fail "$dir" "directory does not exist"; exit 1; }
  tmp="$(mktemp -d)"; trap 'rm -rf "$tmp"' EXIT
  find "$dir" -mindepth 1 -maxdepth 1 -printf '%f\n' | LC_ALL=C sort > "$tmp/names"
  while read -r dupe; do
    [ -n "$dupe" ] || continue
    _cn_fail "$dir" "file names differ only by case: $(grep -ixF -- "$dupe" "$tmp/names" | tr '\n' ' ')"; rc=1
  done < <(tr '[:upper:]' '[:lower:]' < "$tmp/names" | LC_ALL=C sort | uniq -d)
  echo "### Curated release notes (\`$dir\`)"
  echo
  while read -r name; do
    path="$dir/$name"
    if [ "$name" = "README.md" ]; then
      { [ -f "$path" ] && [ ! -L "$path" ]; } || { _cn_fail "$path" "README.md must be a regular file"; rc=1; }
      continue
    fi
    if ! [[ "$name" =~ ^v${SEMVER_PATTERN}\.md$ ]]; then
      _cn_fail "$path" "unexpected file; the directory holds only README.md and v<MAJOR.MINOR.PATCH[-prerelease]>.md"; rc=1; continue
    fi
    version="${name#v}"; version="${version%.md}"; prerelease="$(semver_prerelease "$version")"
    if ! compose_notes "$version" "$prerelease" "$image" "$repository" "$path" > "$tmp/body.md"; then rc=1; continue; fi
    expected_archives "$version" > "$tmp/expected.txt"
    if ! validate_notes "$tmp/body.md" "$version" "$prerelease" "$image" "$tmp/expected.txt" >&2; then
      _cn_fail "$path" "composed body fails validate_notes"; rc=1; continue
    fi
    if [ "$prerelease" = "true" ]; then kind="pre-release version"; else kind="stable release"; fi
    notes_preview_block "\`$name\`: version \`$version\` ($kind)" "$tmp/body.md"
    count=$((count + 1))
  done < "$tmp/names"
  if [ "$rc" -ne 0 ]; then
    echo "**Curated release notes check failed** (see the errors in the job log)."
  elif [ "$count" -eq 0 ]; then
    echo "No curated release-note fragments are tracked (README.md only). A publishing tag needs \`v<version>.md\`."
  else
    echo "$count curated release-note fragment(s) valid."
  fi
  exit "$rc"
)

# release_body_from_json JSON_FILE -> the release "body" string exactly as stored, with no added newline
# (`gh ... --jq .body` would append one). Fails if the body is missing or not a string.
release_body_from_json() {
  jq -j 'if (.body | type) == "string" then .body else error("release has no body") end' "$1"
}

# compare_release_body EXPECTED_FILE ACTUAL_FILE LABEL -> 0 if byte-identical, else ::error:: with details
compare_release_body() {
  local expected="$1" actual="$2" label="$3"
  if cmp -s -- "$expected" "$actual"; then return 0; fi
  echo "::error::$label differs from the approved release notes: expected $(wc -c < "$expected" | tr -d ' ') bytes, SHA-256 $(sha256sum < "$expected" | cut -d' ' -f1); got $(wc -c < "$actual" | tr -d ' ') bytes, SHA-256 $(sha256sum < "$actual" | cut -d' ' -f1). $(cmp -- "$expected" "$actual" 2>&1 | head -n 1)" >&2
  return 1
}

# check_release_view JSON_FILE NOTES_FILE VERSION EXPECT_DRAFT IMAGE EXPECTED_ARCHIVES_FILE
# JSON_FILE is `gh release view TAG --json body,isDraft,isPrerelease,name,tagName,assets`. Checks that the
# stored body equals NOTES_FILE byte for byte and passes validate_notes, that the release is (EXPECT_DRAFT=true)
# or is not a draft, is not a GitHub prerelease, and has the expected title, tag and 17 assets.
check_release_view() (
  json="$1"; notes="$2"; version="$3"; expect_draft="$4"; image="$5"; expected="$6"
  tmp="$(mktemp -d)"; trap 'rm -rf "$tmp"' EXIT
  release_body_from_json "$json" > "$tmp/body.md" || { echo "::error::Could not read the release body from $json" >&2; exit 1; }
  if [ "$expect_draft" = "true" ]; then label="Draft release body"; else label="Published release body"; fi
  compare_release_body "$notes" "$tmp/body.md" "$label" || exit 1
  validate_notes "$tmp/body.md" "$version" "$(semver_prerelease "$version")" "$image" "$expected" >&2 \
    || { echo "::error::$label fails validate_notes" >&2; exit 1; }
  state="$(jq -r '[.isDraft, .isPrerelease, .name, .tagName, (.assets | length)] | map(tostring) | join("|")' "$json")"
  want="$expect_draft|false|Campertron $version|v$version|17"
  [ "$state" = "$want" ] || { echo "::error::Release state is '$state' (isDraft|isPrerelease|title|tag|assets), expected '$want'" >&2; exit 1; }
)

# ---------------------------------------------------------------------------------------------------------
# .NET 11 platform guards. Every project targets net11.0, the root global.json selects a stable .NET 11 SDK, and every
# release output must be compiled by that SDK and contain and run on .NET 11; any other .NET major anywhere fails the release. Requires jq. Each check prints
# "::error::..." and returns 1 on the first problem, or returns 0.
DOTNET_MAJOR_REQUIRED=11
# A stable SDK of the required major, e.g. 11.0.100 or 11.0.204 (no prerelease suffix, no other major or minor).
SDK_VERSION_PATTERN="^${DOTNET_MAJOR_REQUIRED}\\.0\\.[1-9][0-9]{2}\$"

_rt_fail() { echo "::error::$1"; return 1; }

# check_project_frameworks REPO_ROOT
# Every .csproj (outside bin/ and obj/) sets <TargetFramework>net11.0</TargetFramework> and nothing else;
# no project or Directory.Build.props/.targets sets TargetFrameworks, RuntimeFrameworkVersion or RollForward;
# the root global.json is the approved SDK policy (check_global_json); every .NET base image in CampertronConsole/Dockerfile is 11.0.
check_project_frameworks() {
  local root="$1" f tfms count=0 image
  while IFS= read -r f; do
    count=$((count+1))
    tfms="$(grep -oE '<TargetFramework>[^<]*</TargetFramework>' "$f" | sed -E 's#</?TargetFramework>##g' | sort -u | tr '\n' ' ')"
    [ "$tfms" = "net${DOTNET_MAJOR_REQUIRED}.0 " ] || { _rt_fail "$f: TargetFramework is '${tfms% }', expected net${DOTNET_MAJOR_REQUIRED}.0"; return 1; }
  done < <(find "$root" -name '*.csproj' -not -path '*/bin/*' -not -path '*/obj/*' -not -path '*/.git/*' | sort)
  [ "$count" -gt 0 ] || { _rt_fail "no .csproj files found under $root"; return 1; }
  while IFS= read -r f; do
    if grep -qE '<(TargetFrameworks|RuntimeFrameworkVersion|RollForward)>' "$f"; then
      _rt_fail "$f sets TargetFrameworks, RuntimeFrameworkVersion or RollForward; the release requires plain net${DOTNET_MAJOR_REQUIRED}.0"; return 1
    fi
  done < <(find "$root" \( -name '*.csproj' -o -name 'Directory.Build.props' -o -name 'Directory.Build.targets' -o -name '*.pubxml' \) -not -path '*/bin/*' -not -path '*/obj/*' -not -path '*/.git/*' | sort)
  check_global_json "$root" || return 1
  if [ -f "$root/CampertronConsole/Dockerfile" ]; then
    count=0
    while IFS= read -r image; do
      count=$((count+1))
      case "$image" in *":${DOTNET_MAJOR_REQUIRED}.0"*) ;; *) _rt_fail "Dockerfile base image $image is not .NET ${DOTNET_MAJOR_REQUIRED}.0"; return 1 ;; esac
    done < <(grep -oE 'mcr\.microsoft\.com/dotnet/[a-z]+(:[^ ]+)?' "$root/CampertronConsole/Dockerfile")
    [ "$count" -ge 2 ] || { _rt_fail "Dockerfile: expected .NET SDK and runtime base images, found $count"; return 1; }
  fi
  return 0
}

# corelib_major COREL_DLL -> the distinct major versions found in System.Private.CoreLib's informational
# version strings (e.g. "11.0.0-rtm.26529.118+<commit>"), one per line. This is the version that
# RuntimeInformation.FrameworkDescription reports.
corelib_major() {
  tr -d '\000' < "$1" | grep -aoE '[0-9]+\.[0-9]+\.[0-9]+(-[A-Za-z0-9.]+)?\+[0-9a-f]{40}' | cut -d. -f1 | sort -u
}

# check_publish_runtime DIR PROJECT RID
# A self-contained `dotnet publish` output: <PROJECT>.runtimeconfig.json targets net11.0 and includes only
# Microsoft.NETCore.App 11.x and, optionally, Microsoft.AspNetCore.App 11.x (the web UI's framework, which the console bundles since D80
# and the GUI since v0.7.0's PR C, D197), no other
# framework; <PROJECT>.deps.json targets .NETCoreApp v11.0/<RID> with an 11.x runtime pack;
# System.Private.CoreLib.dll is a .NET 11 build; and no JSON file in the output names another .NET major as a target
# framework ("netN.0"), .NETCoreApp version or runtime pack. Package asset paths such as lib/net8.0/x.dll are allowed.
check_publish_runtime() {
  local dir="$1" project="$2" rid="$3" m="$DOTNET_MAJOR_REQUIRED" rc deps corelib majors hits
  rc="$dir/$project.runtimeconfig.json"; deps="$dir/$project.deps.json"; corelib="$dir/System.Private.CoreLib.dll"
  for f in "$rc" "$deps" "$corelib"; do [ -f "$f" ] || { _rt_fail "$rid $project: $(basename "$f") is missing (not a self-contained .NET output)"; return 1; }; done
  jq -e --arg t "net$m.0" '.runtimeOptions.tfm == $t' "$rc" > /dev/null \
    || { _rt_fail "$rid $project: runtimeconfig tfm is $(jq -c '.runtimeOptions.tfm' "$rc"), expected net$m.0"; return 1; }
  jq -e '(.runtimeOptions.framework // .runtimeOptions.frameworks) == null' "$rc" > /dev/null \
    || { _rt_fail "$rid $project: runtimeconfig references a shared framework; the release must be self-contained"; return 1; }
  jq -e --arg p "$m." '(.runtimeOptions.includedFrameworks // []) as $f | ($f | length) > 0
        and ($f | any(.name == "Microsoft.NETCore.App"))
        and ($f | all(.name == "Microsoft.NETCore.App" or .name == "Microsoft.AspNetCore.App"))
        and ($f | all(.version | startswith($p)))' "$rc" > /dev/null \
    || { _rt_fail "$rid $project: included frameworks are $(jq -c '.runtimeOptions.includedFrameworks' "$rc"), expected Microsoft.NETCore.App $m.x and, optionally, Microsoft.AspNetCore.App $m.x (the web UI's framework, which the console and the GUI bundle), and no other framework"; return 1; }
  jq -e --arg n ".NETCoreApp,Version=v$m.0/$rid" '.runtimeTarget.name == $n' "$deps" > /dev/null \
    || { _rt_fail "$rid $project: deps.json runtime target is $(jq -c '.runtimeTarget.name' "$deps"), expected .NETCoreApp,Version=v$m.0/$rid"; return 1; }
  jq -e --arg p "runtimepack.Microsoft.NETCore.App.Runtime.$rid/" --arg v "$m." \
      '[.libraries | keys[] | select(startswith($p))] as $k | ($k | length) == 1 and ($k[0] | ltrimstr($p) | startswith($v))' "$deps" > /dev/null \
    || { _rt_fail "$rid $project: deps.json runtime pack is $(jq -c '[.libraries | keys[] | select(startswith("runtimepack."))]' "$deps"), expected Microsoft.NETCore.App.Runtime.$rid/$m.x"; return 1; }
  majors="$(corelib_major "$corelib" | tr '\n' ' ')"
  [ "$majors" = "$m " ] || { _rt_fail "$rid $project: System.Private.CoreLib.dll is .NET '${majors% }', expected $m"; return 1; }
  hits="$(grep -ohE '"net[0-9]+\.0|NETCoreApp,Version=v[0-9]+\.|Microsoft\.NETCore\.App\.Runtime\.[^/"]+/[0-9]+\.' "$dir"/*.json 2> /dev/null \
          | grep -oE '[0-9]+\.0?$' | cut -d. -f1 | sort -u | grep -vx "$m" | tr '\n' ' ' || true)"
  [ -z "$hits" ] || { _rt_fail "$rid $project: its JSON files reference .NET ${hits% }, expected only .NET $m"; return 1; }
  return 0
}

# check_framework_dependent_runtimeconfig FILE
# The Docker image's framework-dependent console: tfm net11.0 and the Microsoft.NETCore.App 11.x shared framework, with the
# Microsoft.AspNetCore.App 11.x one of the web UI (D80) and no other.
check_framework_dependent_runtimeconfig() {
  local rc="$1" m="$DOTNET_MAJOR_REQUIRED"
  [ -f "$rc" ] || { _rt_fail "$rc is missing"; return 1; }
  jq -e --arg t "net$m.0" --arg p "$m." '.runtimeOptions.tfm == $t
        and ([.runtimeOptions.framework // empty, (.runtimeOptions.frameworks // [])[]] as $f
             | ($f | length) > 0 and ($f | any(.name == "Microsoft.NETCore.App")) and ($f | all(.version | startswith($p)))
               and ($f | all(.name == "Microsoft.NETCore.App" or .name == "Microsoft.AspNetCore.App")))' "$rc" > /dev/null \
    || { _rt_fail "$(basename "$rc"): expected tfm net$m.0 on the Microsoft.NETCore.App $m.x framework, got $(jq -c '.runtimeOptions' "$rc")"; return 1; }
}

# check_framework_report TEXT [EXACT_RUNTIME_VERSION]
# TEXT is the output of `CampertronConsole --version` or `CampertronGUI --version`: exactly one
# "Framework => .NET 11.x.y (<arch>)" line, i.e. RuntimeInformation.FrameworkDescription of the running process.
# With EXACT_RUNTIME_VERSION (e.g. the includedFrameworks version of a self-contained output), the process must
# report exactly that runtime, which shows it ran on the bundled runtime and not on an installed one.
check_framework_report() {
  local text="$1" exact="${2:-}" lines
  lines="$(grep -c '^Framework => ' <<<"$text" || true)"
  [ "$lines" -eq 1 ] || { _rt_fail "expected one 'Framework => ' line, got $lines: $text"; return 1; }
  grep -qE "^Framework => \.NET ${DOTNET_MAJOR_REQUIRED}\.[0-9]+\.[0-9]+[^ ]* \([A-Za-z0-9]+\)\$" <<<"$text" \
    || { _rt_fail "process does not run on .NET $DOTNET_MAJOR_REQUIRED: $(grep '^Framework => ' <<<"$text")"; return 1; }
  if [ -n "$exact" ]; then
    grep -qE "^Framework => \.NET ${exact//./\\.} \(" <<<"$text" \
      || { _rt_fail "process reports $(grep '^Framework => ' <<<"$text"), expected the bundled runtime .NET $exact"; return 1; }
  fi
  return 0
}

# ---------------------------------------------------------------------------------------------------------
# GUI smoke test (R8): `CampertronGUI --smoke-test` prints one "SMOKE key=value" line per step on standard output
# (CampertronGUI/SmokeTest.cs) and exits 0 only if every step passed. Used by the linux-x64 and the native Windows and
# macOS smoke jobs; written for bash 3.2 and BSD tools (macOS runners). Carriage returns (Windows) are ignored.
GUI_SMOKE_KEYS="startup window-opened native-handle ready config-path rendered-frame navigation parks states window-size render-scaling theme theme-probe settings-probe settings-tab system-tab search-probe searches-tab filter-probe results-tab run-probe monitoring-tab guided-setup web-start web-ready web-health web-stop web-released close-requested closing web-secrets shutdown result"
# the shape of the web UI's one-time setup code (WebSetupCode: three groups of four of its alphabet), and the names of its cookies:
# never in a smoke report or a smoke run's output (v0.7.0's PR E, D199)
GUI_SMOKE_SECRET_SHAPE='[ABCDEFGHJKMNPQRSTVWXYZ23456789]{4}-[ABCDEFGHJKMNPQRSTVWXYZ23456789]{4}-[ABCDEFGHJKMNPQRSTVWXYZ23456789]{4}|campertron-(session|form)-'

# _smoke_redacted FILE -> the file's text with anything of a setup code's shape removed (what a smoke step shows of a run)
_smoke_redacted() {
  tr -d '\r' < "$1" | sed -E "s/[ABCDEFGHJKMNPQRSTVWXYZ23456789]{4}-[ABCDEFGHJKMNPQRSTVWXYZ23456789]{4}-[ABCDEFGHJKMNPQRSTVWXYZ23456789]{4}/[setup code removed]/g"
}

# check_gui_smoke_report REPORT_FILE EXPECTED_CONFIG_PATH [VERSION [RID PROCESS_ARCH]]
# The report has only SMOKE lines, every step exactly once and in order, and the values of a passing run: the window
# opened with a non-zero native handle, the data folder is EXPECTED_CONFIG_PATH, a frame was rendered, the window has the
# five top-level tabs and the Settings and Campgrounds tabs' own rows (D50; the last tab labeled Campgrounds since D55, its
# row still reported under the key campsites; Monitoring between Results and Settings since v0.4.0's phase 4, D118, with its
# own row, Status and Guided setup, since phase 5), shown at the start at Monitoring > Guided setup (phase 5: the release
# workflow's data folder is empty, so nothing of the guided setup is saved and the window leads there once), there are parks
# (in Campgrounds > By Park) and states, the theme probe passed (D50: the preference store in a temporary folder, the default
# System, a saved theme read back, other members kept, a malformed file and an unknown theme giving System, and Light, Dark
# and System applied to the running application), the settings editor's probe passed on this platform (CM5: General.yaml
# and Email.yaml edited and saved in a temporary folder, with the byte-order mark, CRLF, comments, exact backups and
# permissions or access rules kept; since D69 a new Ntfy.yaml created by its save and saved again) and both settings files
# open in Settings > Campertron with Ntfy.yaml's editor a new file (nothing written by showing it), Settings > System showed the three
# themes with System chosen and no preferences file (a clean start) and the current configuration (V011-2, D60: the eight
# View Config items with the startup's settings folder, Copy and Open settings folder bound and neither run) and the
# campground data (V011-1, D61: the last refresh shown, Refresh campground data… bound, its confirmation built but hidden
# with Start refresh and Back bound, and no refresh started), the search
# editor's probe passed and the Searches tab showed the campground data,
# the Results tab was shown with the startup's folders and bound Start and Cancel buttons and its run probe passed (GS2: a
# fixture search through the search service and the tab's view, with a fixture transport and no network: completed with
# bound typed results, canceled promptly during a stalled request, blocked by HTTP 429 without ending the application and
# with Start waiting), the Monitoring tab was shown bound to the application's monitoring, which the start never started (its
# first generation, idle), with Start bound and Stop and Restart bound but unavailable and its timer reading while it is shown
# (v0.4.0's phase 4, D115: no monitoring starts with the GUI), the guided setup was shown bound to the window's guided setup
# after the window's lead, at its first step of an unconfigured setup with both methods offered and Continue bound (phase 5:
# nothing chosen, saved or started), the web interface the application hosts (v0.7.0's PR E, D199) was started by the Web interface
# card's Start on this computer only at a port from 1024 to 65535 (once, on the target RID and PROCESS_ARCH when they are given, else
# of their form), was ready at http://127.0.0.1:<that port>/ with the setup code on the screen and the browser asked once after it
# listened and never opened, answered GET /healthz with 200 "ok" on 127.0.0.1 and ::1, led a page to the setup and refused another host
# name (400) without a session cookie, stopped through the card (its state, address and setup code gone, This computer only again, one
# start), and left the port refused on both loopback addresses with no new start, the process's output held no setup code, key value or
# key path (web-secrets), the close was the smoke test's programmatic request, the shutdown was clean and the result is pass. No
# line may hold anything of a setup code's shape or a cookie's name (GUI_SMOKE_SECRET_SHAPE), and a failure never shows one.
# With
# VERSION, the startup line must name that version. Platform-specific values (handle type, size, scaling, theme) are
# only checked for their form.
check_gui_smoke_report() {
  local report="$1" expected_path="$2" version="${3:-}" rid="${4:-}" arch="${5:-}" text keys port runtime
  [ -f "$report" ] || { _rt_fail "GUI smoke report $report not found"; return 1; }
  if tr -d '\r' < "$report" | grep -qE "$GUI_SMOKE_SECRET_SHAPE"; then
    _rt_fail "GUI smoke report holds something of a setup code's shape or a web UI cookie's name (not shown)"; return 1
  fi
  text="$(tr -d '\r' < "$report")"
  if grep -v '^SMOKE [a-z-]*=' <<<"$text" | grep -q .; then
    _rt_fail "GUI smoke report has a line that is not 'SMOKE key=value': $(grep -v '^SMOKE [a-z-]*=' <<<"$text" | grep -m1 .)"; return 1
  fi
  keys="$(sed -n 's/^SMOKE \([a-z-]*\)=.*/\1/p' <<<"$text" | tr '\n' ' ' | sed 's/ $//')"
  [ "$keys" = "$GUI_SMOKE_KEYS" ] || { _rt_fail "GUI smoke steps are '$keys', expected '$GUI_SMOKE_KEYS'"; return 1; }
  _smoke_value() { sed -n "s/^SMOKE $1=//p" <<<"$text"; }
  _smoke_expect() { # key regex description
    _smoke_value "$1" | grep -qE "$2" || { _rt_fail "GUI smoke $1 is '$(_smoke_value "$1")', expected $3"; return 1; }
  }
  if [ -n "$version" ]; then
    _smoke_expect startup "^CampertronGUI ${version//./\\.}(\+[0-9a-f]+)?\$" "CampertronGUI $version" || return 1
  else
    _smoke_expect startup '^CampertronGUI [0-9]' "CampertronGUI <version>" || return 1
  fi
  _smoke_expect window-opened '^yes$' "yes" || return 1
  _smoke_expect native-handle '^[A-Za-z0-9_]+:0x0*[1-9a-f][0-9a-f]*$' "a non-zero native window handle" || return 1
  _smoke_expect ready '^yes$' "yes" || return 1
  [ "$(_smoke_value config-path)" = "$expected_path" ] \
    || { _rt_fail "GUI smoke config-path is '$(_smoke_value config-path)', expected '$expected_path'"; return 1; }
  _smoke_expect rendered-frame '^yes$' "yes" || return 1
  _smoke_expect navigation '^start=Monitoring/Guided setup tabs=Searches,Results,Monitoring,Settings,Campgrounds monitoring=Status,Guided setup settings=Campertron,System campsites=By Park,By City,By State$' \
    "the five top-level tabs with the Monitoring, Settings and Campgrounds rows, led to Monitoring > Guided setup at the start of a clean data folder" || return 1
  _smoke_expect parks '^[1-9][0-9]*$' "a positive park count" || return 1
  _smoke_expect states '^[1-9][0-9]*$' "a positive state count" || return 1
  _smoke_expect window-size '^[1-9][0-9]*x[1-9][0-9]*$' "<width>x<height>" || return 1
  _smoke_expect render-scaling '^0*[1-9][0-9]*(\.[0-9]+)?$|^0\.[0-9]*[1-9][0-9]*$' "a positive scaling" || return 1
  _smoke_expect theme '^(Light|Dark)$' "Light or Dark" || return 1
  _smoke_expect theme-probe '^pass default=System saved=Dark reloaded=Dark kept-keys=yes malformed=System unknown=System applied=Light,Dark,System$' \
    "the theme probe's pass line" || return 1
  _smoke_expect settings-probe '^pass general=saved email=created,saved ntfy=created,saved backups=exact line-endings=crlf bom=kept comments=kept permissions=(640,600|access-rules-kept)$' \
    "the settings editor probe's pass line" || return 1
  _smoke_expect settings-tab '^yes general=editable email=editable ntfy=new web=new$' "the Settings tab with both files editable and Ntfy.yaml's and Web.yaml's editors new files" || return 1
  _smoke_expect system-tab '^yes choices=System,Light,Dark selected=System preference=missing configuration=8 paths=startup copy=bound open-folder=bound actions=idle campground-data=shown last-refreshed=shown refresh=bound confirmation=ready refresh-state=idle restart=apphost$' \
    "Settings > System with the three themes, System chosen on a clean start, the current configuration's eight items, the startup's folder and its two actions bound but not run, the campground data with its last refresh, Refresh bound, the confirmation ready and no refresh started, and the automatic restart's launcher resolved as the archive's own executable without restarting" || return 1
  _smoke_expect search-probe '^pass created=disabled auto-run=toggled-alone lists=kept comments=kept line-endings=crlf bom=kept save-as=created,no-overwrite campground-id=exact permissions=(640|access-rules-kept)$' \
    "the search editor probe's pass line" || return 1
  _smoke_expect searches-tab '^yes files=[0-9]+ campgrounds=[1-9][0-9]*$' "the Searches tab with the campground data" || return 1
  _smoke_expect filter-probe '^pass campground=[0-9]+ campsites=[1-9][0-9]* equipment=[1-9][0-9]* types=[1-9][0-9]* names=[1-9][0-9]* attributes=[0-9]+ thread=worker index=yes selector=toggled$' \
    "the filter selector probe's pass line (a campground's values read on a worker thread, Campertron's index built by the start)" || return 1
  _smoke_expect results-tab '^yes files=[0-9]+ paths=startup start=bound cancel=bound$' "the Results tab with the startup's folders" || return 1
  _smoke_expect run-probe '^pass planned=1 completed=openings:[1-9][0-9]* results=bound canceled=prompt blocked=no-exit cooldown=on network=none$' \
    "the Results tab probe's pass line" || return 1
  _smoke_expect monitoring-tab '^yes state=idle generation=0 start=bound stop=unavailable restart=unavailable timer=on$' \
    "the Monitoring tab bound to a monitoring the start never started" || return 1
  _smoke_expect guided-setup '^yes led=yes step=method state=unconfigured methods=email,ntfy continue=bound$' \
    "the guided setup led to at the start of a clean data folder, on its first step with both methods and Continue bound" || return 1
  # v0.7.0's PR E (D199): the web interface the application hosts, on the target it ran on
  if [ -n "$rid" ] || [ -n "$arch" ]; then
    runtime="rid=$rid arch=$arch"
  else
    runtime='rid=[a-z]+-[a-z0-9]+ arch=(X64|Arm64|X86|Arm)'
  fi
  _smoke_expect web-start "^running $runtime listen=this-computer port=[1-9][0-9]{3,4} starts=1\$" \
    "the web interface started once by the card on this computer only, as $runtime" || return 1
  port="$(_smoke_value web-start | sed -n 's/.* port=\([0-9]*\) .*/\1/p')"
  { [ "$port" -ge 1024 ] && [ "$port" -le 65535 ]; } || { _rt_fail "GUI smoke web-start port is '$port', expected 1024 to 65535"; return 1; }
  _smoke_expect web-ready "^yes address=http://127\\.0\\.0\\.1:$port/ setup-code=on-screen browser=asked-once-after-ready,not-opened\$" \
    "the web interface ready at http://127.0.0.1:$port/, its setup code on the screen and the browser asked once after it listened, never opened" || return 1
  _smoke_expect web-health '^ok ipv4=200 ipv6=200 body=ok pages=setup host-check=400 session-cookies=none$' \
    "GET /healthz answered 200 \"ok\" on 127.0.0.1 and ::1, a page led to the setup and another host name refused, without a session cookie" || return 1
  _smoke_expect web-stop '^stopped state=Stopped address=none setup-code=cleared listen=this-computer starts=1$' \
    "the web interface stopped by the card, its address and setup code gone, This computer only again and one start" || return 1
  _smoke_expect web-released '^yes ipv4=refused ipv6=refused restart=none$' \
    "the web interface's port refused on 127.0.0.1 and ::1 after the stop, and no new start" || return 1
  _smoke_expect web-secrets '^none setup-code=absent keys=absent paths=absent$' \
    "no setup code, key value or key path in the process's output" || return 1
  _smoke_expect close-requested '^yes$' "yes" || return 1
  _smoke_expect closing '^programmatic=yes reason=WindowClosing$' "the smoke test's programmatic close" || return 1
  _smoke_expect shutdown '^clean exit-code=0$' "a clean shutdown with exit code 0" || return 1
  _smoke_expect result '^pass$' "pass" || return 1
  return 0
}

# check_gui_smoke_run EXIT_CODE STDOUT_FILE STDERR_FILE EXPECTED_CONFIG_PATH [VERSION [RID PROCESS_ARCH]]
# Shows both outputs (anything of a setup code's shape removed), then requires exit code 0, an empty standard error and a valid
# report (check_gui_smoke_report) of that target.
check_gui_smoke_run() {
  local rc="$1" out="$2" err="$3" expected_path="$4" version="${5:-}" rid="${6:-}" arch="${7:-}"
  echo "--- CampertronGUI --smoke-test (exit code $rc)"
  [ -f "$out" ] && _smoke_redacted "$out"
  if [ -s "$err" ]; then echo "--- standard error"; _smoke_redacted "$err"; fi
  [ "$rc" = 0 ] || { _rt_fail "GUI smoke test exited with code $rc: $(_smoke_redacted "$err" 2>/dev/null | grep -m1 .)"; return 1; }
  [ ! -s "$err" ] || { _rt_fail "GUI smoke test wrote to standard error"; return 1; }
  check_gui_smoke_report "$out" "$expected_path" "$version" "$rid" "$arch"
}

# ---------------------------------------------------------------------------------------------------------
# The settings-transfer package's compatibility self-test (TD-69): `CampertronConsole --transfer-selftest` runs it in memory
# (TransferSelfTestCommand) and prints one "transfer-selftest key=value" line per fact: the runtime (identifier and process
# architecture), the operating system's architecture, the package format's version, each check with ok or failed, and the
# result; it exits 0 only if every check passed. Used by the Linux, Windows and macOS smoke jobs, the emulated linux-arm job
# and both container jobs; written for bash 3.2 and BSD tools (macOS runners). Carriage returns (Windows) are ignored.
TRANSFER_SELFTEST_CHECKS="aes-gcm-supported pbkdf2-key-length aes-gcm-round-trip associated-data-enforced ciphertext-tamper-refused tag-tamper-refused secret-package-round-trip secrets-absent-from-envelope wrong-passphrase-refused header-tamper-refused fresh-salt-and-nonce"
TRANSFER_FORMAT_VERSION_REQUIRED=1
# The forms of execution a run may claim: native (the runner's own architecture), compatibility (win-x86 only: a 32-bit
# process on 64-bit Windows, WOW64; not a 32-bit system and not emulated) and emulated (another architecture's process under
# an emulator, such as linux-arm under QEMU user mode on an x64 runner; never called native).
TRANSFER_SELFTEST_EXECUTIONS="native compatibility emulated"

# _runner_arch_of PROCESS_ARCH -> the RUNNER_ARCH name of that architecture (X64, ARM64, X86, ARM)
_runner_arch_of() {
  case "$1" in X64) echo X64 ;; Arm64) echo ARM64 ;; X86) echo X86 ;; Arm) echo ARM ;; *) echo "?" ;; esac
}

# check_transfer_selftest EXIT_CODE STDOUT_FILE STDERR_FILE RID PROCESS_ARCH OS_ARCH EXECUTION RUNNER_ARCH
# Shows the run's lines that have the fixed form (a line of another form is counted, never shown), then requires exit code 0,
# an empty standard error and exactly these lines, in order: "runtime=RID PROCESS_ARCH", "os-architecture=OS_ARCH",
# "format=1", each of TRANSFER_SELFTEST_CHECKS with "=ok", and "result=ok". EXECUTION must agree with the runner: native
# needs RUNNER_ARCH to be the process's own architecture and the operating system's; compatibility is only win-x86's X86
# process on 64-bit Windows (an X64 runner); emulated needs a process of another architecture than the runner's. On success
# it prints one evidence line.
check_transfer_selftest() {
  local rc="$1" out="$2" err="$3" rid="$4" process="$5" os="$6" execution="$7" runner="$8" text expected got n line other
  case " $TRANSFER_SELFTEST_EXECUTIONS " in *" $execution "*) ;; *) _rt_fail "transfer self-test: unknown execution '$execution' (native, compatibility or emulated)"; return 1 ;; esac
  case "$execution" in
    native)
      { [ "$(_runner_arch_of "$process")" = "$runner" ] && [ "$os" = "$process" ]; } \
        || { _rt_fail "transfer self-test: $rid, process $process on OS $os, runner $runner, is not native execution"; return 1; } ;;
    compatibility)
      { [ "$rid" = win-x86 ] && [ "$process" = X86 ] && [ "$os" = X64 ] && [ "$runner" = X64 ]; } \
        || { _rt_fail "transfer self-test: compatibility execution is only win-x86's X86 process on 64-bit Windows, not $rid $process on OS $os, runner $runner"; return 1; } ;;
    emulated)
      { [ "$(_runner_arch_of "$process")" != "$runner" ] && [ "$(_runner_arch_of "$process")" != "?" ]; } \
        || { _rt_fail "transfer self-test: $rid, process $process, runner $runner, is not emulated execution"; return 1; } ;;
  esac
  [ -f "$out" ] || { _rt_fail "transfer self-test: no output file"; return 1; }
  text="$(tr -d '\r' < "$out")"
  echo "--- CampertronConsole --transfer-selftest (exit code $rc, $execution execution)"
  # a line is shown only in one of the fixed forms, with a known key and a value of its own form (never a value of the run)
  local shown="^transfer-selftest (runtime=[a-z0-9-]+ [A-Za-z0-9]+|os-architecture=[A-Za-z0-9]+|format=[0-9]+|unexpected-error=[A-Za-z0-9.]+|($(echo $TRANSFER_SELFTEST_CHECKS encryption-refused-without-aes-gcm result | tr ' ' '|'))=(ok|failed))\$"
  grep -E "$shown" <<<"$text" || true
  other="$(grep -cvE "$shown" <<<"$text" || true)"
  [ -n "$text" ] || other=0
  if [ -s "$err" ]; then echo "--- standard error: $(wc -l < "$err" | tr -d ' ') line(s), not shown"; fi
  [ "$rc" = 0 ] || { _rt_fail "transfer self-test exited with code $rc ($(grep -E '=failed$' <<<"$text" | sed 's/^transfer-selftest //' | tr '\n' ' '))"; return 1; }
  [ ! -s "$err" ] || { _rt_fail "transfer self-test wrote to standard error"; return 1; }
  [ "$other" = 0 ] || { _rt_fail "transfer self-test printed $other line(s) that are not its fixed 'transfer-selftest key=value' facts"; return 1; }
  expected="transfer-selftest runtime=$rid $process
transfer-selftest os-architecture=$os
transfer-selftest format=$TRANSFER_FORMAT_VERSION_REQUIRED"
  for n in $TRANSFER_SELFTEST_CHECKS; do expected="$expected
transfer-selftest $n=ok"; done
  expected="$expected
transfer-selftest result=ok"
  if [ "$text" != "$expected" ]; then
    n=0
    while IFS= read -r line; do
      n=$((n + 1))
      got="$(sed -n "${n}p" <<<"$text")"
      [ "$got" = "$line" ] || { _rt_fail "transfer self-test line $n is not '$line'"; return 1; }
    done <<<"$expected"
    _rt_fail "transfer self-test has $(($(wc -l <<<"$text") - n)) line(s) after its result"; return 1
  fi
  echo "Transfer self-test evidence: rid $rid, process $process, OS $os, $execution execution, runner $runner: $(echo $TRANSFER_SELFTEST_CHECKS | wc -w | tr -d ' ') checks ok, format $TRANSFER_FORMAT_VERSION_REQUIRED, result ok"
}

# ---------------------------------------------------------------------------------------------------------
# Beam's release self-test (Beam's native validation, TD-73): `CampertronConsole --beam-selftest` (BeamSelfTestCommand) runs
# Beam protocol 1's known answers and its exchanges in memory and over loopback TCP (127.0.0.1 and, where the system has it,
# ::1) and prints one "beam-selftest key=value" line per fact: the runtime (identifier and process architecture), the
# operating system's architecture, the protocol's version, each check with ok, failed or (IPv6 loopback only) unavailable,
# and the result; it exits 0 only if every check passed. Used beside the transfer self-test by the same five jobs; bash 3.2
# and BSD tools. Its execution forms are TRANSFER_SELFTEST_EXECUTIONS'.
BEAM_SELFTEST_CHECKS="protocol-constants hello-welcome-vector transcript-vector session-id-vector code-salt-vector code-key-vector public-key-validation key-agreement-vector hkdf-rfc5869 key-schedule-vector sender-proof-vector receiver-proof-vector sender-record-vector receiver-record-vector receipt-vector record-tamper-refused memory-exchange memory-tamper-refused tcp-ipv4-exchange tcp-ipv6-exchange tcp-wrong-code-refused tcp-stop-cleanup ports-released no-task-left output-free-of-secrets"
BEAM_PROTOCOL_VERSION_REQUIRED=1

# check_beam_selftest EXIT_CODE STDOUT_FILE STDERR_FILE RID PROCESS_ARCH OS_ARCH EXECUTION RUNNER_ARCH
# As check_transfer_selftest: shows only the lines of the fixed form, then requires exit code 0, an empty standard error and
# exactly these lines, in order: "runtime=RID PROCESS_ARCH", "os-architecture=OS_ARCH", "protocol=1", each of
# BEAM_SELFTEST_CHECKS with "=ok" (tcp-ipv6-exchange "=ok" or "=unavailable", said in the evidence), and "result=ok"; the
# execution must agree with the runner as there. On success it prints one evidence line.
check_beam_selftest() {
  local rc="$1" out="$2" err="$3" rid="$4" process="$5" os="$6" execution="$7" runner="$8" text expected got n line other ipv6
  case " $TRANSFER_SELFTEST_EXECUTIONS " in *" $execution "*) ;; *) _rt_fail "Beam self-test: unknown execution '$execution' (native, compatibility or emulated)"; return 1 ;; esac
  case "$execution" in
    native)
      { [ "$(_runner_arch_of "$process")" = "$runner" ] && [ "$os" = "$process" ]; } \
        || { _rt_fail "Beam self-test: $rid, process $process on OS $os, runner $runner, is not native execution"; return 1; } ;;
    compatibility)
      { [ "$rid" = win-x86 ] && [ "$process" = X86 ] && [ "$os" = X64 ] && [ "$runner" = X64 ]; } \
        || { _rt_fail "Beam self-test: compatibility execution is only win-x86's X86 process on 64-bit Windows, not $rid $process on OS $os, runner $runner"; return 1; } ;;
    emulated)
      { [ "$(_runner_arch_of "$process")" != "$runner" ] && [ "$(_runner_arch_of "$process")" != "?" ]; } \
        || { _rt_fail "Beam self-test: $rid, process $process, runner $runner, is not emulated execution"; return 1; } ;;
  esac
  [ -f "$out" ] || { _rt_fail "Beam self-test: no output file"; return 1; }
  text="$(tr -d '\r' < "$out")"
  echo "--- CampertronConsole --beam-selftest (exit code $rc, $execution execution)"
  # a line is shown only in one of the fixed forms, with a known key and a value of its own form (never a value of the run)
  local shown="^beam-selftest (runtime=[a-z0-9-]+ [A-Za-z0-9]+|os-architecture=[A-Za-z0-9]+|protocol=[0-9]+|unexpected-error=[A-Za-z0-9.]+|($(echo $BEAM_SELFTEST_CHECKS result | tr ' ' '|'))=(ok|failed|unavailable))\$"
  grep -E "$shown" <<<"$text" || true
  other="$(grep -cvE "$shown" <<<"$text" || true)"
  [ -n "$text" ] || other=0
  if [ -s "$err" ]; then echo "--- standard error: $(wc -l < "$err" | tr -d ' ') line(s), not shown"; fi
  [ "$rc" = 0 ] || { _rt_fail "Beam self-test exited with code $rc ($(grep -E '=failed$' <<<"$text" | sed 's/^beam-selftest //' | tr '\n' ' '))"; return 1; }
  [ ! -s "$err" ] || { _rt_fail "Beam self-test wrote to standard error"; return 1; }
  [ "$other" = 0 ] || { _rt_fail "Beam self-test printed $other line(s) that are not its fixed 'beam-selftest key=value' facts"; return 1; }
  ipv6=ok
  grep -qxF 'beam-selftest tcp-ipv6-exchange=unavailable' <<<"$text" && ipv6=unavailable
  expected="beam-selftest runtime=$rid $process
beam-selftest os-architecture=$os
beam-selftest protocol=$BEAM_PROTOCOL_VERSION_REQUIRED"
  for n in $BEAM_SELFTEST_CHECKS; do
    if [ "$n" = tcp-ipv6-exchange ]; then expected="$expected
beam-selftest $n=$ipv6"; else expected="$expected
beam-selftest $n=ok"; fi
  done
  expected="$expected
beam-selftest result=ok"
  if [ "$text" != "$expected" ]; then
    n=0
    while IFS= read -r line; do
      n=$((n + 1))
      got="$(sed -n "${n}p" <<<"$text")"
      [ "$got" = "$line" ] || { _rt_fail "Beam self-test line $n is not '$line'"; return 1; }
    done <<<"$expected"
    _rt_fail "Beam self-test has $(($(wc -l <<<"$text") - n)) line(s) after its result"; return 1
  fi
  echo "Beam self-test evidence: rid $rid, process $process, OS $os, $execution execution, runner $runner: $(echo $BEAM_SELFTEST_CHECKS | wc -w | tr -d ' ') checks, IPv4 loopback ok, IPv6 loopback $ipv6, protocol $BEAM_PROTOCOL_VERSION_REQUIRED, result ok"
}

# ---------------------------------------------------------------------------------------------------------
# SDK selection, package policy and toolchain provenance (decision D31). global.json makes `dotnet` resolve a stable
# .NET 11 SDK; actions/setup-dotnet only installs one. These checks prove what was actually used.

# check_global_json REPO_ROOT
# The root global.json exists, is strict JSON (no comments) and is exactly the approved policy: sdk.version a stable
# 11.0.Fnn, rollForward "latestFeature" (newest installed 11.0 SDK, never another major), allowPrerelease false and a
# non-empty errorMessage, with no other keys.
check_global_json() {
  local f="$1/global.json"
  [ -f "$f" ] || { _rt_fail "global.json is missing; dotnet would use the newest installed SDK"; return 1; }
  jq -e . "$f" > /dev/null 2>&1 || { _rt_fail "global.json is not strict JSON"; return 1; }
  jq -e --arg p "$SDK_VERSION_PATTERN" '
      (keys == ["sdk"]) and (.sdk | type == "object") and (.sdk | keys == ["allowPrerelease","errorMessage","rollForward","version"])
      and (.sdk.version | type == "string" and test($p))
      and .sdk.rollForward == "latestFeature" and .sdk.allowPrerelease == false
      and (.sdk.errorMessage | type == "string" and length > 0)' "$f" > /dev/null \
    || { _rt_fail "global.json is not the approved .NET $DOTNET_MAJOR_REQUIRED SDK policy: $(jq -c . "$f")"; return 1; }
}

# check_selected_sdk VERSION
# VERSION is the output of `dotnet --version` in the repository: a stable .NET 11.0 SDK.
check_selected_sdk() {
  [[ "$1" =~ $SDK_VERSION_PATTERN ]] || { _rt_fail "selected .NET SDK is '$1', expected a stable ${DOTNET_MAJOR_REQUIRED}.0.x SDK"; return 1; }
}

# check_package_policy ASSETS_JSON...
# Restored obj/project.assets.json files: no prerelease package, and no Microsoft.EntityFrameworkCore*,
# Microsoft.Data.Sqlite* or Microsoft.Extensions.* package of another major (EF Core 9 and 10 and the .NET 9/10
# Microsoft.Extensions packages are out). Other packages may target older compatible frameworks.
check_package_policy() {
  local f found bad
  [ "$#" -gt 0 ] || { _rt_fail "package policy: no project.assets.json files given"; return 1; }
  for f in "$@"; do [ -f "$f" ] || { _rt_fail "package policy: $f does not exist"; return 1; }; done
  found="$(jq -r --arg m "$DOTNET_MAJOR_REQUIRED" '.libraries | to_entries[] | select(.value.type == "package") | .key
           | select(test("-") or (test("^Microsoft\\.(EntityFrameworkCore|Data\\.Sqlite|Extensions)") and (split("/")[1] | split(".")[0] != $m)))' "$@")" \
    || { _rt_fail "package policy: cannot read $*"; return 1; }
  bad="$(sort -u <<<"$found" | tr '\n' ' ' | sed 's/^ *//; s/ *$//')"
  [ -z "$bad" ] || { _rt_fail "package policy violated by: $bad"; return 1; }
}

# pdb_option PDB KEY -> one value of a portable PDB's compilation options (null-separated key/value pairs that
# Roslyn writes for deterministic builds, e.g. compiler-version, runtime-version, language-version).
pdb_option() { LC_ALL=C tr '\000' '\n' < "$1" | grep -m1 -A1 -x "$2" | tail -n 1; }

# check_pdb_provenance DIR PROJECT
# CampertronLibrary.pdb and PROJECT.pdb in DIR were produced by a compiler running on .NET 11, i.e. by an SDK 11
# (official "11.0.0-rtm.<build>+<commit>" and source-built "11.0.0-dev" stamps are both accepted). Only Campertron's
# own PDBs are checked; the native PDBs excluded from Windows GUI packages (TD-35) are not involved. Prints
# "<compiler-version> <runtime-version>" of the library on success.
check_pdb_provenance() {
  local dir="$1" project="$2" pdb rt cv
  for pdb in "$dir/CampertronLibrary.pdb" "$dir/$project.pdb"; do
    [ -f "$pdb" ] || { _rt_fail "$(basename "$pdb") is missing in $dir; compiler provenance cannot be checked"; return 1; }
    rt="$(pdb_option "$pdb" runtime-version)"; cv="$(pdb_option "$pdb" compiler-version)"
    [ -n "$cv" ] && [[ "$rt" =~ ^${DOTNET_MAJOR_REQUIRED}\.[0-9]+\.[0-9]+ ]] \
      || { _rt_fail "$(basename "$pdb"): compiler '$cv' ran on .NET '$rt', expected an SDK $DOTNET_MAJOR_REQUIRED compiler"; return 1; }
  done
  echo "$(pdb_option "$dir/CampertronLibrary.pdb" compiler-version) $(pdb_option "$dir/CampertronLibrary.pdb" runtime-version)"
}

# check_single_toolchain FILE
# FILE has one "<archive> <compiler-version> <runtime-version>" line per release archive. All archives must have been
# compiled by the same toolchain; otherwise every toolchain is listed with its archives.
check_single_toolchain() {
  local n
  [ -s "$1" ] || { _rt_fail "no archive toolchains to compare"; return 1; }
  n="$(awk '{print $2" "$3}' "$1" | sort -u | wc -l)"
  [ "$n" -eq 1 ] || { _rt_fail "release archives were built by $n toolchains: $(awk '{t=$2" on "$3; a[t]=a[t]" "$1} END {for (t in a) printf "[%s:%s] ", t, a[t]}' "$1")"; return 1; }
}

# ---------------------------------------------------------------------------------------------------------
# Container image (decision D32). The docker job builds both platforms once and exports that build as an OCI
# image-layout archive. The functions below check that exact archive without running either image, and docker-publish
# pushes the same bytes unchanged. Errors are "::error::..." lines on stdout, like the .NET 11 guards above; successful
# checks print "key=value" lines for $GITHUB_OUTPUT. Requires jq, tar, gzip, sha256sum and od; publishing needs skopeo.
OCI_IMAGE_ARCHS="amd64 arm64"
OCI_UBUNTU_VERSION_ID="26.04"
OCI_APP_FILES="CampertronConsole.dll CampertronConsole.deps.json CampertronConsole.runtimeconfig.json CampertronConsole.pdb CampertronLibrary.dll CampertronLibrary.pdb CampertronWeb.dll libe_sqlite3.so"
# the web UI's port (decisions D85 and D92): the image documents it with EXPOSE; nothing listens unless the container is started with --web
OCI_WEB_PORT="8790/tcp"
# Beam's container port (decision D188, v0.6.1): the image documents it with EXPOSE too; nothing listens on it unless a person
# starts a receiver in the container, and a sender reaches it only through a host port that is published deliberately
OCI_BEAM_PORT="8791/tcp"
OCI_INDEX_TYPE="application/vnd.oci.image.index.v1+json"
OCI_MANIFEST_TYPE="application/vnd.oci.image.manifest.v1+json"
OCI_CONFIG_TYPE="application/vnd.oci.image.config.v1+json"
OCI_LAYER_TYPE="application/vnd.oci.image.layer.v1.tar+gzip"

_oci_fail() { echo "::error::Container image: $1"; return 1; }
_oci_blob_path() { [[ "$2" =~ ^sha256:[0-9a-f]{64}$ ]] && echo "$1/blobs/sha256/${2#sha256:}"; }

# docker_tag_refs IMAGE VERSION PRERELEASE -> the image references that docker_tag_args tags, one per line
# (pre-release: IMAGE:VERSION only; stable: IMAGE:VERSION, IMAGE:MAJOR.MINOR and IMAGE:latest).
docker_tag_refs() {
  local args i
  read -r -a args <<< "$(docker_tag_args "$1" "$2" "$3")"
  for ((i = 0; i < ${#args[@]}; i += 2)); do
    { [ "${args[i]}" = "--tag" ] && [ -n "${args[i+1]:-}" ]; } || { _oci_fail "unexpected docker_tag_args output: ${args[*]}"; return 1; }
    echo "${args[i+1]}"
  done
}

# oci_unpack ARCHIVE DIR -> extracts an OCI image-layout tar into the new directory DIR. Only regular files and
# directories named oci-layout, index.json, blobs/, blobs/sha256/ and blobs/sha256/<64 hex> are accepted; anything
# else (other names, ../ or absolute paths, links, devices) fails before anything is extracted.
oci_unpack() {
  local archive="$1" dir="$2" bad
  [ -f "$archive" ] || { _oci_fail "archive $archive is missing"; return 1; }
  [ ! -e "$dir" ] || { _oci_fail "$dir already exists"; return 1; }
  tar -tf "$archive" > /dev/null 2>&1 || { _oci_fail "$archive is not a readable tar archive"; return 1; }
  bad="$(tar -tf "$archive" | grep -vxE '(\./)?(oci-layout|index\.json|blobs/?|blobs/sha256/?|blobs/sha256/[0-9a-f]{64})' | head -n 1 || true)"
  [ -z "$bad" ] || { _oci_fail "$archive contains the unexpected member '$bad'"; return 1; }
  bad="$(tar -tvf "$archive" | cut -c1 | grep -v '^[-d]$' | head -n 1 || true)"
  [ -z "$bad" ] || { _oci_fail "$archive contains a member that is neither a regular file nor a directory"; return 1; }
  mkdir -p "$dir" && tar -xf "$archive" -C "$dir" --no-same-owner --no-same-permissions \
    || { _oci_fail "cannot extract $archive"; return 1; }
  jq -e '.imageLayoutVersion == "1.0.0"' "$dir/oci-layout" > /dev/null 2>&1 || { _oci_fail "$archive has no OCI image layout (oci-layout)"; return 1; }
}

# oci_verify_blob DIR DIGEST SIZE -> the blob exists as a regular file with SIZE bytes and the SHA-256 DIGEST
oci_verify_blob() {
  local f
  f="$(_oci_blob_path "$1" "$2")" || { _oci_fail "invalid digest '$2'"; return 1; }
  { [ -f "$f" ] && [ ! -L "$f" ]; } || { _oci_fail "blob $2 is missing"; return 1; }
  [ "$(wc -c < "$f" | tr -d ' ')" = "$3" ] || { _oci_fail "blob $2 does not have the size $3 of its descriptor"; return 1; }
  [ "sha256:$(sha256sum < "$f" | cut -d' ' -f1)" = "$2" ] || { _oci_fail "blob $2 does not match its digest"; return 1; }
}

# oci_index DIR [REF] -> the digest of the image index that DIR/index.json references (the only entry, or the entry
# annotated org.opencontainers.image.ref.name=REF); the index blob is verified.
oci_index() {
  local dir="$1" ref="${2:-}" n mt digest size
  jq -e '.schemaVersion == 2' "$dir/index.json" > /dev/null 2>&1 || { _oci_fail "$dir/index.json is missing or invalid"; return 1; }
  if [ -n "$ref" ]; then
    n="$(jq --arg r "$ref" '[.manifests[] | select(.annotations["org.opencontainers.image.ref.name"] == $r)] | length' "$dir/index.json")"
    [ "$n" = 1 ] || { _oci_fail "$dir/index.json has $n entries named $ref, expected 1"; return 1; }
    read -r mt digest size < <(jq -r --arg r "$ref" '.manifests[] | select(.annotations["org.opencontainers.image.ref.name"] == $r) | "\(.mediaType) \(.digest) \(.size)"' "$dir/index.json")
  else
    n="$(jq '.manifests | length' "$dir/index.json")"
    [ "$n" = 1 ] || { _oci_fail "$dir/index.json references $n entries, expected exactly one image index"; return 1; }
    read -r mt digest size < <(jq -r '.manifests[0] | "\(.mediaType) \(.digest) \(.size)"' "$dir/index.json")
  fi
  [ "$mt" = "$OCI_INDEX_TYPE" ] || { _oci_fail "index.json references a $mt, expected an OCI image index"; return 1; }
  oci_verify_blob "$dir" "$digest" "$size" || return 1
  jq -e --arg t "$OCI_INDEX_TYPE" '.schemaVersion == 2 and .mediaType == $t and (.manifests | type) == "array"' \
    "$(_oci_blob_path "$dir" "$digest")" > /dev/null 2>&1 || { _oci_fail "image index $digest is not a valid OCI image index"; return 1; }
  echo "$digest"
}

# oci_verify_tree DIR INDEX_DIGEST -> every manifest the image index lists (images and attestations) and every config
# and layer blob they reference are present and match their descriptors; prints "manifests=N blobs=M"
oci_verify_tree() {
  local dir="$1" ixf mt m size mf bmt b bsize n=0 nb=1
  ixf="$(_oci_blob_path "$dir" "$2")" || { _oci_fail "invalid index digest '$2'"; return 1; }
  while IFS=$'\t' read -r mt m size; do
    [ "$mt" = "$OCI_MANIFEST_TYPE" ] || { _oci_fail "index entry $m is a $mt, expected an OCI image manifest"; return 1; }
    oci_verify_blob "$dir" "$m" "$size" || return 1
    mf="$(_oci_blob_path "$dir" "$m")"
    jq -e --arg t "$OCI_MANIFEST_TYPE" '.schemaVersion == 2 and .mediaType == $t and (.config | type) == "object" and (.layers | type) == "array"' \
      "$mf" > /dev/null 2>&1 || { _oci_fail "manifest $m is not a valid OCI image manifest"; return 1; }
    while IFS=$'\t' read -r bmt b bsize; do
      oci_verify_blob "$dir" "$b" "$bsize" || return 1
      nb=$((nb + 1))
    done < <(jq -r '(.config, .layers[]) | [.mediaType, .digest, (.size | tostring)] | @tsv' "$mf")
    n=$((n + 1)); nb=$((nb + 1))
  done < <(jq -r '.manifests[] | [.mediaType, .digest, (.size | tostring)] | @tsv' "$ixf")
  [ "$n" -gt 0 ] || { _oci_fail "image index $2 lists no manifests"; return 1; }
  echo "manifests=$n blobs=$nb"
}

# _oci_layer_provider LISTS N PATH -> the index of the layer that provides PATH in the merged filesystem of N layers
# (LISTS/<i> holds layer i's member names), or nothing if PATH is absent or deleted: a later layer replaces it, and a
# whiteout (".wh.<name>" for PATH or a parent directory, or "<dir>/.wh..wh..opq" for a parent) hides lower copies.
_oci_layer_provider() {
  local lists="$1" n="$2" path="$3" i p d found="" hide
  hide="$lists/hide.$RANDOM"; : > "$hide"; p="$path"
  while [ -n "$p" ] && [ "$p" != "." ]; do
    d="$(dirname "$p")"; [ "$d" = "." ] && d=""
    echo "${d:+$d/}.wh.$(basename "$p")" >> "$hide"
    [ -n "$d" ] && echo "$d/.wh..wh..opq" >> "$hide"
    p="$d"
  done
  for ((i = 0; i < n; i++)); do
    if grep -qxFf "$hide" "$lists/$i"; then found=""; fi
    if grep -qxF -- "$path" "$lists/$i"; then found="$i"; fi
  done
  rm -f "$hide"
  echo "$found"
}

# _oci_elf_arch FILE -> x86-64 | aarch64 for a little-endian 64-bit ELF file, otherwise a description
_oci_elf_arch() {
  [ "$(head -c 4 "$1" | od -An -tx1 | tr -d ' \n')" = "7f454c46" ] || { echo "not an ELF file"; return 0; }
  [ "$(od -An -tx1 -j4 -N2 "$1" | tr -d ' \n')" = "0201" ] || { echo "not a little-endian 64-bit ELF file"; return 0; }
  case "$(od -An -tx1 -j18 -N2 "$1" | tr -d ' \n')" in
    3e00) echo x86-64 ;; b700) echo aarch64 ;; *) echo "ELF machine 0x$(od -An -tx1 -j18 -N2 "$1" | tr -d ' \n')" ;;
  esac
}

# check_oci_image DIR VERSION REVISION SOURCE
# DIR is an extracted OCI image layout with one image index. It must hold exactly one linux/amd64 and one linux/arm64
# image (other entries only BuildKit attestation manifests for those two images), every blob must match its descriptor
# and every layer its diff_id, and for each platform: config os/architecture, User app, Entrypoint dotnet
# CampertronConsole.dll, no default command, only the web UI's port exposed (D85), DOTNET_VERSION 11.x, labels
# version/revision/source, Ubuntu 26.04, the /app files (with the web UI's assembly, D80), a .NET 11
# runtimeconfig, native SQLite for the platform and Campertron's PDBs from an SDK 11 compiler. Both platforms must have
# the same DOTNET_VERSION, the same compiler and a byte-identical CampertronLibrary.dll. Nothing is executed.
# Prints image_digest, <arch>_manifest, <arch>_config, <arch>_compiler, dotnet_version and attestation_manifests.
check_oci_image() (
  dir="$1"; version="$2"; revision="$3"; source="$4"
  tmp="$(mktemp -d)"; trap 'rm -rf "$tmp"' EXIT
  index="$(oci_index "$dir")" || { echo "$index"; exit 1; }
  tree="$(oci_verify_tree "$dir" "$index")" || { echo "$tree"; exit 1; }
  ixf="$(_oci_blob_path "$dir" "$index")"
  for arch in $OCI_IMAGE_ARCHS; do
    n="$(jq --arg a "$arch" '[.manifests[] | select(.platform.os == "linux" and .platform.architecture == $a)] | length' "$ixf")"
    [ "$n" = 1 ] || { _oci_fail "expected exactly one linux/$arch image in index $index, found $n"; exit 1; }
  done
  amd="$(jq -r '.manifests[] | select(.platform.os == "linux" and .platform.architecture == "amd64") | .digest' "$ixf")"
  arm="$(jq -r '.manifests[] | select(.platform.os == "linux" and .platform.architecture == "arm64") | .digest' "$ixf")"
  # Every other entry must be one BuildKit attestation manifest for one of the two images; nothing ambiguous remains.
  bad="$(jq -r --arg amd "$amd" --arg arm "$arm" '.manifests[]
    | select(((.platform.os == "linux" and ((.platform.architecture == "amd64" and (.platform.variant // "") == "")
                                         or (.platform.architecture == "arm64" and ((.platform.variant // "") == "" or .platform.variant == "v8"))))
              and (.annotations["vnd.docker.reference.type"] // "") == "")
             or (.platform.os == "unknown" and .platform.architecture == "unknown"
                 and .annotations["vnd.docker.reference.type"] == "attestation-manifest"
                 and (.annotations["vnd.docker.reference.digest"] == $amd or .annotations["vnd.docker.reference.digest"] == $arm))
             | not)
    | "\(.platform.os // "?")/\(.platform.architecture // "?") \(.digest)"' "$ixf" | head -n 1)"
  [ -z "$bad" ] || { _oci_fail "index $index has an unexpected entry: $bad"; exit 1; }
  dup="$(jq -r '[.manifests[] | select(.annotations["vnd.docker.reference.type"] == "attestation-manifest") | .annotations["vnd.docker.reference.digest"]] | group_by(.) | map(select(length > 1)) | length' "$ixf")"
  [ "$dup" = 0 ] || { _oci_fail "index $index has more than one attestation manifest for an image"; exit 1; }
  attestations="$(jq '[.manifests[] | select(.annotations["vnd.docker.reference.type"] == "attestation-manifest")] | length' "$ixf")"
  for arch in $OCI_IMAGE_ARCHS; do
    if [ "$arch" = amd64 ]; then m="$amd"; elf=x86-64; else m="$arm"; elf=aarch64; fi
    mf="$(_oci_blob_path "$dir" "$m")"
    jq -e --arg t "$OCI_CONFIG_TYPE" '.config.mediaType == $t' "$mf" > /dev/null || { _oci_fail "linux/$arch: the config is not an OCI image config"; exit 1; }
    config="$(jq -r .config.digest "$mf")"; cfg="$(_oci_blob_path "$dir" "$config")"
    jq -e --arg a "$arch" '.os == "linux" and .architecture == $a' "$cfg" > /dev/null 2>&1 \
      || { _oci_fail "linux/$arch: the config is for $(jq -r '"\(.os)/\(.architecture)"' "$cfg" 2>/dev/null)"; exit 1; }
    jq -e '.config.User == "app"' "$cfg" > /dev/null || { _oci_fail "linux/$arch: the image user is '$(jq -r '.config.User // ""' "$cfg")', expected app"; exit 1; }
    jq -e '.config.Entrypoint == ["dotnet", "CampertronConsole.dll"]' "$cfg" > /dev/null \
      || { _oci_fail "linux/$arch: the entrypoint is $(jq -c '.config.Entrypoint' "$cfg"), expected dotnet CampertronConsole.dll"; exit 1; }
    # web mode is opt-in (D85): the default command stays empty, so the image's default is the headless monitoring, and
    # the web UI's port and, since D188, Beam's container port are the only ones the image documents
    jq -e '(.config.Cmd // []) == []' "$cfg" > /dev/null \
      || { _oci_fail "linux/$arch: the default command is $(jq -c '.config.Cmd' "$cfg"), expected none (web mode is opt-in)"; exit 1; }
    jq -e --arg w "$OCI_WEB_PORT" --arg b "$OCI_BEAM_PORT" '((.config.ExposedPorts // {}) | keys | sort) == ([$w, $b] | sort)' "$cfg" > /dev/null \
      || { _oci_fail "linux/$arch: the exposed ports are $(jq -c '(.config.ExposedPorts // {}) | keys' "$cfg"), expected only $OCI_WEB_PORT and $OCI_BEAM_PORT"; exit 1; }
    dotnet="$(jq -r '[.config.Env[]? | select(startswith("DOTNET_VERSION="))] | if length == 1 then .[0][15:] else "" end' "$cfg")"
    [[ "$dotnet" =~ ^${DOTNET_MAJOR_REQUIRED}\.[0-9]+\.[0-9]+$ ]] || { _oci_fail "linux/$arch: DOTNET_VERSION is '$dotnet', expected $DOTNET_MAJOR_REQUIRED.x"; exit 1; }
    for label in "version=$version" "revision=$revision" "source=$source"; do
      jq -e --arg k "org.opencontainers.image.${label%%=*}" --arg v "${label#*=}" '.config.Labels[$k] == $v' "$cfg" > /dev/null \
        || { _oci_fail "linux/$arch: label org.opencontainers.image.${label%%=*} is '$(jq -r --arg k "org.opencontainers.image.${label%%=*}" '.config.Labels[$k] // ""' "$cfg")', expected '${label#*=}'"; exit 1; }
    done
    # Layers: gzip tars whose uncompressed digests are the config's diff_ids, with no absolute or ../ member names.
    nl="$(jq '.layers | length' "$mf")"
    [ "$nl" = "$(jq '.rootfs.diff_ids | length' "$cfg")" ] || { _oci_fail "linux/$arch: $nl layers but $(jq '.rootfs.diff_ids | length' "$cfg") diff_ids"; exit 1; }
    mkdir -p "$tmp/$arch/lists" "$tmp/$arch/files"
    for ((i = 0; i < nl; i++)); do
      layer="$(jq -r --argjson i "$i" '.layers[$i].digest' "$mf")"; lf="$(_oci_blob_path "$dir" "$layer")"
      jq -e --argjson i "$i" --arg t "$OCI_LAYER_TYPE" '.layers[$i].mediaType == $t' "$mf" > /dev/null || { _oci_fail "linux/$arch: layer $layer is not $OCI_LAYER_TYPE"; exit 1; }
      [ "sha256:$(gzip -dc "$lf" | sha256sum | cut -d' ' -f1)" = "$(jq -r --argjson i "$i" '.rootfs.diff_ids[$i]' "$cfg")" ] \
        || { _oci_fail "linux/$arch: layer $layer does not match its diff_id"; exit 1; }
      tar -tzf "$lf" > "$tmp/$arch/lists/raw.$i" 2> /dev/null || { _oci_fail "linux/$arch: layer $layer is not a readable tar"; exit 1; }
      if grep -qE '^/|(^|/)\.\.(/|$)' "$tmp/$arch/lists/raw.$i"; then _oci_fail "linux/$arch: layer $layer has an absolute or ../ member"; exit 1; fi
      sed -e 's#^\./##' -e 's#/$##' "$tmp/$arch/lists/raw.$i" > "$tmp/$arch/lists/$i"
    done
    for path in usr/lib/os-release $(for f in $OCI_APP_FILES; do echo "app/$f"; done); do
      i="$(_oci_layer_provider "$tmp/$arch/lists" "$nl" "$path")"
      [ -n "$i" ] || { _oci_fail "linux/$arch: /$path is missing"; exit 1; }
      lf="$(_oci_blob_path "$dir" "$(jq -r --argjson i "$i" '.layers[$i].digest' "$mf")")"
      out="$tmp/$arch/files/$(basename "$path")"
      tar -xzf "$lf" -O -- "$path" > "$out" 2> /dev/null || tar -xzf "$lf" -O -- "./$path" > "$out" 2> /dev/null || true
      [ -s "$out" ] || { _oci_fail "linux/$arch: /$path is empty or not a regular file"; exit 1; }
    done
    grep -qx 'ID=ubuntu' "$tmp/$arch/files/os-release" && grep -qxE "VERSION_ID=\"?${OCI_UBUNTU_VERSION_ID//./\\.}\"?" "$tmp/$arch/files/os-release" \
      || { _oci_fail "linux/$arch: the base is $(grep -E '^(ID|VERSION_ID)=' "$tmp/$arch/files/os-release" | tr '\n' ' '), expected Ubuntu $OCI_UBUNTU_VERSION_ID"; exit 1; }
    check_framework_dependent_runtimeconfig "$tmp/$arch/files/CampertronConsole.runtimeconfig.json" || exit 1
    got="$(_oci_elf_arch "$tmp/$arch/files/libe_sqlite3.so")"
    [ "$got" = "$elf" ] || { _oci_fail "linux/$arch: /app/libe_sqlite3.so is $got, expected $elf"; exit 1; }
    mkdir -p "$tmp/$arch/pdb"; cp "$tmp/$arch/files/CampertronLibrary.pdb" "$tmp/$arch/files/CampertronConsole.pdb" "$tmp/$arch/pdb/"
    if ! compiler="$(check_pdb_provenance "$tmp/$arch/pdb" CampertronConsole)"; then echo "$compiler" | sed "s/^::error::/::error::Container image linux\/$arch: /"; exit 1; fi
    printf '%s\n' "$m" > "$tmp/$arch/manifest"; printf '%s\n' "$config" > "$tmp/$arch/config"
    printf '%s\n' "$compiler" > "$tmp/$arch/compiler"; printf '%s\n' "$dotnet" > "$tmp/$arch/dotnet"
  done
  cmp -s "$tmp/amd64/dotnet" "$tmp/arm64/dotnet" || { _oci_fail "DOTNET_VERSION differs: amd64 $(cat "$tmp/amd64/dotnet"), arm64 $(cat "$tmp/arm64/dotnet")"; exit 1; }
  cmp -s "$tmp/amd64/compiler" "$tmp/arm64/compiler" || { _oci_fail "the platforms were compiled by different compilers: amd64 $(cat "$tmp/amd64/compiler"), arm64 $(cat "$tmp/arm64/compiler")"; exit 1; }
  cmp -s "$tmp/amd64/files/CampertronLibrary.dll" "$tmp/arm64/files/CampertronLibrary.dll" || { _oci_fail "CampertronLibrary.dll differs between linux/amd64 and linux/arm64"; exit 1; }
  echo "image_digest=$index"
  for arch in $OCI_IMAGE_ARCHS; do
    echo "${arch}_manifest=$(cat "$tmp/$arch/manifest")"
    echo "${arch}_config=$(cat "$tmp/$arch/config")"
    echo "${arch}_compiler=$(cat "$tmp/$arch/compiler")"
  done
  echo "dotnet_version=$(cat "$tmp/amd64/dotnet")"
  echo "attestation_manifests=$attestations"
)

# check_oci_archive ARCHIVE DIR VERSION REVISION SOURCE -> oci_unpack ARCHIVE into DIR, then check_oci_image; also
# prints archive_sha256 (the SHA-256 of the archive file itself)
check_oci_archive() {
  local out
  out="$(oci_unpack "$1" "$2")" || { echo "$out"; return 1; }
  out="$(check_oci_image "$2" "$3" "$4" "$5")" || { echo "$out"; return 1; }
  echo "$out"
  echo "archive_sha256=$(sha256sum < "$1" | cut -d' ' -f1)"
}

# check_loaded_image IMAGE_ID LAYERS_JSON DIR MANIFEST_DIGEST CONFIG_DIGEST
# The natively tested amd64 image (docker image inspect: .Id and .RootFS.Layers) must be the validated amd64 image of
# the OCI layout DIR: its ID is the validated manifest digest (containerd image store) or config digest (classic image
# store), the manifest references that config, and the loaded layer diff_ids equal the validated config's.
check_loaded_image() {
  local id="$1" layers="$2" dir="$3" manifest="$4" config="$5" mf cfg want got store
  mf="$(_oci_blob_path "$dir" "$manifest")" && [ -f "$mf" ] || { _oci_fail "validated manifest $manifest not found in $dir"; return 1; }
  cfg="$(_oci_blob_path "$dir" "$config")" && [ -f "$cfg" ] || { _oci_fail "validated config $config not found in $dir"; return 1; }
  [ "$(jq -r .config.digest "$mf")" = "$config" ] || { _oci_fail "manifest $manifest does not reference config $config"; return 1; }
  if [ "$id" = "$manifest" ]; then store="manifest digest (containerd image store)"
  elif [ "$id" = "$config" ]; then store="config digest (classic image store)"
  else _oci_fail "the loaded amd64 image $id is neither the validated manifest $manifest nor its config $config"; return 1; fi
  want="$(jq -c '.rootfs.diff_ids' "$cfg")"
  got="$(jq -c . <<< "$layers" 2> /dev/null)" || { _oci_fail "the loaded image's layer list is not JSON"; return 1; }
  [ "$want" = "$got" ] || { _oci_fail "the loaded amd64 image's layer diff_ids differ from the validated image's"; return 1; }
  echo "Loaded amd64 image $id is the validated image: equal to its $store, $(jq length <<< "$want") identical layer diff_ids"
}

# saved_image_config TARFILE -> the config digest (sha256:<hex>) of the one image in a `docker save` archive, read from
# its manifest.json ("blobs/sha256/<hex>" since Docker 25, "<hex>.json" before). Independent of the image store: the
# config blob is the same whether Docker reports the image by its config (classic store) or by a manifest (containerd).
saved_image_config() {
  local config
  config="$(tar -xOf "$1" manifest.json 2> /dev/null | jq -r 'if (type == "array" and length == 1) then .[0].Config else empty end' 2> /dev/null)" || true
  config="${config##*/}"; config="${config%.json}"
  [[ "$config" =~ ^[0-9a-f]{64}$ ]] || { _oci_fail "the saved image does not name exactly one image config in manifest.json"; return 1; }
  echo "sha256:$config"
}

# check_loaded_platform_image ARCH IMAGE_ARCH SAVED_CONFIG LAYERS_JSON DIR MANIFEST_DIGEST CONFIG_DIGEST
# An image loaded from the validated archive on another runner (the natively run linux/arm64 image, S2) must be the
# validated image of the OCI layout DIR: Docker reports the architecture ARCH, its config (saved_image_config) is the
# validated config blob and its layer diff_ids (docker image inspect .RootFS.Layers) are that config's. The image ID is
# not compared: how the image was loaded decides whether Docker names it by a manifest of its own.
check_loaded_platform_image() {
  local arch="$1" image_arch="$2" saved="$3" layers="$4" dir="$5" manifest="$6" config="$7" mf cfg want got
  mf="$(_oci_blob_path "$dir" "$manifest")" && [ -f "$mf" ] || { _oci_fail "validated manifest $manifest not found in $dir"; return 1; }
  cfg="$(_oci_blob_path "$dir" "$config")" && [ -f "$cfg" ] || { _oci_fail "validated config $config not found in $dir"; return 1; }
  [ "$(jq -r .config.digest "$mf")" = "$config" ] || { _oci_fail "manifest $manifest does not reference config $config"; return 1; }
  [ "$(jq -r '"\(.os)/\(.architecture)"' "$cfg")" = "linux/$arch" ] || { _oci_fail "validated config $config is not a linux/$arch image"; return 1; }
  [ "$image_arch" = "$arch" ] || { _oci_fail "the loaded image is a $image_arch image, expected $arch"; return 1; }
  [ "$saved" = "$config" ] || { _oci_fail "the loaded linux/$arch image has the config $saved, not the validated config $config"; return 1; }
  want="$(jq -c '.rootfs.diff_ids' "$cfg")"
  got="$(jq -c . <<< "$layers" 2> /dev/null)" || { _oci_fail "the loaded image's layer list is not JSON"; return 1; }
  [ "$want" = "$got" ] || { _oci_fail "the loaded linux/$arch image's layer diff_ids differ from the validated image's"; return 1; }
  echo "Loaded linux/$arch image is the validated image: the same config $config, $(jq length <<< "$want") identical layer diff_ids"
}

# check_oci_copy DIR REF INDEX_DIGEST -> a copy of the validated archive into the OCI layout DIR (named REF) kept the
# image index digest, and every manifest (images and attestations) and blob it references is present and unchanged
check_oci_copy() {
  local dir="$1" ref="$2" want="$3" got tree
  got="$(oci_index "$dir" "$ref")" || { echo "$got"; return 1; }
  [ "$got" = "$want" ] || { _oci_fail "the copy's image index is $got, expected $want"; return 1; }
  tree="$(oci_verify_tree "$dir" "$got")" || { echo "$tree"; return 1; }
  echo "Copy preserved image index $got ($tree)"
}

# _oci_registry_label REPO INDEX_FILE AUTHFILE DIR -> the org.opencontainers.image.version label of the image index whose
# raw bytes INDEX_FILE holds, read from REPO (an image reference without a tag). The index must list exactly one linux/amd64
# and one linux/arm64 image (attestation manifests aside). Each platform manifest and its config are read from the registry
# by digest and must hash to the digest that names them, so the label is the one the index digest commits to; both
# platforms must carry the same non-empty label, without a control character or a backslash. Anything else is untrusted
# evidence and fails (an ::error:: line on stdout). DIR is scratch space.
_oci_registry_label() {
  local repo="$1" ix="$2" auth="$3" d="$4" arch n m c label="" first=""
  jq -e '.schemaVersion == 2 and (.manifests | type) == "array"' "$ix" > /dev/null 2>&1 \
    || { _oci_fail "$repo: the existing reference is not an image index, so the version of its image is unknown"; return 1; }
  for arch in $OCI_IMAGE_ARCHS; do
    n="$(jq --arg a "$arch" '[.manifests[] | select(.platform.os == "linux" and .platform.architecture == $a and (.annotations["vnd.docker.reference.type"] // "") == "")] | length' "$ix")"
    [ "$n" = 1 ] || { _oci_fail "$repo: the existing index lists $n linux/$arch images, expected 1, so the version of its image is unknown"; return 1; }
    m="$(jq -r --arg a "$arch" '.manifests[] | select(.platform.os == "linux" and .platform.architecture == $a and (.annotations["vnd.docker.reference.type"] // "") == "") | .digest' "$ix")"
    [[ "$m" =~ ^sha256:[0-9a-f]{64}$ ]] || { _oci_fail "$repo: the existing linux/$arch image has the invalid digest '$m'"; return 1; }
    skopeo inspect --raw --authfile "$auth" "docker://$repo@$m" > "$d/manifest" 2> "$d/err" \
      || { cat "$d/err"; _oci_fail "$repo: cannot read the existing linux/$arch manifest $m"; return 1; }
    [ "sha256:$(sha256sum < "$d/manifest" | cut -d' ' -f1)" = "$m" ] \
      || { _oci_fail "$repo: the existing linux/$arch manifest read from the registry does not match its digest $m"; return 1; }
    c="$(jq -r '.config.digest // empty' "$d/manifest" 2> /dev/null)"
    [[ "$c" =~ ^sha256:[0-9a-f]{64}$ ]] || { _oci_fail "$repo: the existing linux/$arch manifest $m names no valid config"; return 1; }
    skopeo inspect --config --raw --authfile "$auth" "docker://$repo@$m" > "$d/config" 2> "$d/err" \
      || { cat "$d/err"; _oci_fail "$repo: cannot read the config of the existing linux/$arch image $m"; return 1; }
    [ "sha256:$(sha256sum < "$d/config" | cut -d' ' -f1)" = "$c" ] \
      || { _oci_fail "$repo: the existing linux/$arch config read from the registry does not match its digest $c"; return 1; }
    label="$(jq -c '.config.Labels["org.opencontainers.image.version"]' "$d/config" 2> /dev/null)" || label=""
    [[ "$label" =~ ^\"[^\"\\[:cntrl:]]+\"$ ]] \
      || { _oci_fail "$repo: the existing linux/$arch image has no usable version label (org.opencontainers.image.version is ${label:-unreadable})"; return 1; }
    label="${label:1:${#label}-2}"
    if [ -z "$first" ]; then first="$label"
    elif [ "$label" != "$first" ]; then _oci_fail "$repo: the existing images' version labels differ (linux/amd64 $first, linux/arm64 $label)"; return 1; fi
  done
  echo "$first"
}

# publish_oci_archive ARCHIVE INDEX_DIGEST AMD64_MANIFEST ARM64_MANIFEST AUTHFILE VERSION PRERELEASE REF...
# Pushes the validated OCI archive unchanged with `skopeo copy --all --preserve-digests` to REF..., which must be exactly
# docker_tag_refs IMAGE VERSION PRERELEASE: the exact version first, then (stable versions only) MAJOR.MINOR and latest
# (decision D59, TD-57). Only "manifest unknown" counts as absent.
# 1. Preflight, before anything is copied: every REF is read and gets an action, or the run stops with nothing changed.
#    The exact version is created if absent, kept if it is already INDEX_DIGEST, and otherwise refused: it is never moved.
#    A floating reference is created if absent and kept if it is already INDEX_DIGEST. Otherwise it is moved only when the
#    image it points to carries a stable version label (both platforms, read by digest: _oci_registry_label) that is older
#    than VERSION and, for MAJOR.MINOR, of the same MAJOR.MINOR; a newer, equal, pre-release, malformed, missing or
#    unreadable label refuses the move, so a floating reference never goes backward.
# 2. In order, the exact version first: each reference is read again and must still be as the preflight saw it (or already
#    INDEX_DIGEST), then copied if needed and read back: the raw index must be INDEX_DIGEST and list both platform images.
# 3. Every reference is read back again at the end. A re-run of the same validated archive keeps what is already there and
#    completes the rest (idempotent), also after a partial failure.
publish_oci_archive() (
  archive="$1"; digest="$2"; amd="$3"; arm="$4"; authfile="$5"; version="$6"; prerelease="$7"; shift 7
  tmp="$(mktemp -d)"; trap 'rm -rf "$tmp"' EXIT
  is_semver "$version" || { _oci_fail "version '$version' is not MAJOR.MINOR.PATCH[-prerelease]"; exit 1; }
  [ "$prerelease" = "$(semver_prerelease "$version")" ] || { _oci_fail "prerelease=$prerelease does not match version $version"; exit 1; }
  [[ "$digest" =~ ^sha256:[0-9a-f]{64}$ ]] || { _oci_fail "'$digest' is not an image index digest"; exit 1; }
  [ "$#" -gt 0 ] || { _oci_fail "no image reference to publish"; exit 1; }
  [ -f "$archive" ] || { _oci_fail "archive $archive is missing"; exit 1; }
  image="${1%":$version"}"
  [ "$1" = "$image:$version" ] || { _oci_fail "the first reference must be the exact version :$version, got $1"; exit 1; }
  want="$(docker_tag_refs "$image" "$version" "$prerelease")" || { echo "$want"; exit 1; }
  [ "$(printf '%s\n' "$@")" = "$want" ] \
    || { _oci_fail "the references ($*) are not those of version $version ($(echo $want))"; exit 1; }
  for ref in "$@"; do
    [[ "$ref" =~ ^[a-z0-9][a-z0-9.-]*(:[0-9]+)?/[a-z0-9._/-]+:[A-Za-z0-9_][A-Za-z0-9_.-]{0,127}$ ]] \
      || { _oci_fail "'$ref' is not an image reference with an explicit tag"; exit 1; }
    jq -e --arg h "${ref%%/*}" '.auths[$h].auth | type == "string" and length > 0' "$authfile" > /dev/null 2>&1 \
      || { _oci_fail "no credentials for ${ref%%/*} in $authfile"; exit 1; }
  done
  # registry_read REF -> exit 0 and the digest of its raw bytes (kept in $tmp/raw); 2 if absent; 1 on any other error
  registry_read() {
    if skopeo inspect --raw --authfile "$authfile" "docker://$1" > "$tmp/raw" 2> "$tmp/err"; then
      echo "sha256:$(sha256sum < "$tmp/raw" | cut -d' ' -f1)"; return 0
    fi
    if grep -qi 'manifest unknown' "$tmp/err"; then return 2; fi
    return 1
  }
  read_back() { # REF: the registry must now serve the validated index, listing both validated platform images
    local have rc=0
    have="$(registry_read "$1")" || rc=$?
    [ "$rc" = 0 ] || { cat "$tmp/err"; _oci_fail "cannot read $1 back from the registry"; return 1; }
    [ "$have" = "$digest" ] || { _oci_fail "$1 is $have after copying, expected the validated $digest"; return 1; }
    jq -e --arg a "$amd" --arg b "$arm" '[.manifests[].digest] | (index($a) != null) and (index($b) != null)' "$tmp/raw" > /dev/null 2>&1 \
      || { _oci_fail "$1 does not list both validated platform images"; return 1; }
  }
  # 1. Preflight: nothing is copied unless every reference may take the validated image.
  if [ "$prerelease" = true ]; then
    echo "Pre-release version $version: only $1 is published; no floating reference is read or moved."
  fi
  actions=(); befores=(); olds=(); i=0
  for ref in "$@"; do
    old=""; rc=0; have="$(registry_read "$ref")" || rc=$?
    if [ "$rc" = 2 ]; then action=create; have=absent
    elif [ "$rc" != 0 ]; then cat "$tmp/err"; _oci_fail "cannot read $ref from the registry"; exit 1
    elif [ "$have" = "$digest" ]; then action=keep
    elif [ "$i" = 0 ]; then
      _oci_fail "$ref already exists with $have; refusing to move it to $digest: an exact version is never moved"; exit 1
    else
      cp "$tmp/raw" "$tmp/existing"; mkdir -p "$tmp/label"
      if ! old="$(_oci_registry_label "${ref%:*}" "$tmp/existing" "$authfile" "$tmp/label")"; then
        echo "$old"; _oci_fail "$ref exists with $have, and the version of its image cannot be established; refusing to move it"; exit 1
      fi
      is_stable_semver "$old" \
        || { _oci_fail "$ref exists with $have, whose version label '$old' is not a stable version; refusing to move it"; exit 1; }
      if [ "$ref" = "$image:${version%.*}" ] && [ "${old%.*}" != "${version%.*}" ]; then
        _oci_fail "$ref exists with $have, whose version label $old is not a ${version%.*} version; refusing to move it"; exit 1
      fi
      case "$(semver_stable_compare "$old" "$version")" in
        -1) action=move ;;
        0) _oci_fail "$ref exists with $have, which already carries version $old: $version is not newer; refusing to move it"; exit 1 ;;
        *) _oci_fail "$ref carries the newer version $old ($have); refusing to move it backward to $version"; exit 1 ;;
      esac
    fi
    actions+=("$action"); befores+=("$have"); olds+=("$old")
    case "$action" in
      create) echo "Preflight: $ref is absent; it will be created" ;;
      keep) echo "Preflight: $ref already has the validated image index $digest" ;;
      move) echo "Preflight: $ref has version $old ($have); it will move forward to $version" ;;
    esac
    i=$((i + 1))
  done
  # 2. Publish in order, the exact version first; each reference is read again just before its copy and read back after it.
  i=0
  for ref in "$@"; do
    action="${actions[i]}"; before="${befores[i]}"; old="${olds[i]}"; i=$((i + 1))
    rc=0; now="$(registry_read "$ref")" || rc=$?
    if [ "$rc" != 0 ] && [ "$rc" != 2 ]; then cat "$tmp/err"; _oci_fail "cannot read $ref from the registry"; exit 1; fi
    [ "$rc" = 0 ] || now=absent
    if [ "$now" = "$digest" ]; then
      read_back "$ref" || exit 1
      echo "$ref already has the validated image index $digest; not copied again"
      continue
    fi
    [ "$now" = "$before" ] || { _oci_fail "$ref changed after the preflight (now $now, was $before); not overwritten"; exit 1; }
    if ! skopeo copy --all --preserve-digests --authfile "$authfile" "oci-archive:$archive" "docker://$ref" > "$tmp/copy.log" 2>&1; then
      cat "$tmp/copy.log"; _oci_fail "skopeo copy to $ref failed"; exit 1
    fi
    cat "$tmp/copy.log"
    read_back "$ref" || exit 1
    if [ "$action" = move ]; then
      echo "Moved $ref forward from version $old ($before) to $version = $digest (linux/amd64 $amd, linux/arm64 $arm)"
    else
      echo "Published $ref = $digest (linux/amd64 $amd, linux/arm64 $arm)"
    fi
  done
  # 3. Every reference is read back once more.
  for ref in "$@"; do read_back "$ref" || exit 1; done
  echo "Verified: $* each serve the validated image index $digest"
)
