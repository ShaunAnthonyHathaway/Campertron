<div align="center">
  <img src="docs/campertron.png" width="300" height="300" alt="Campertron: a giant robot keeps watch over a camper sitting by a campfire in front of a tent in a forest">
</div>

# Campertron

Website: [campertron.com](https://campertron.com/)

Campertron watches [recreation.gov](https://www.recreation.gov) for campsites that open up at the campgrounds you choose, and tells you by email or with a push notification ([ntfy](https://ntfy.sh) or Pushover).

Popular campgrounds are booked months ahead, but people cancel, and those openings are usually gone within minutes. Campertron checks your searches every minute and tells you about each new opening once; if a site is booked and then free again, you hear about it again. You can also search whenever you like and see what is open right now.

It runs on Windows, macOS and Linux as a desktop app, in a terminal, in your web browser or as a Docker container. Campertron is free and open source (MIT license). It is not affiliated with Recreation.gov, and it doesn't book anything: you book on recreation.gov.

> **Current release:** [Campertron 0.7.0](https://github.com/ShaunAnthonyHathaway/Campertron/releases/tag/v0.7.0), the [latest release](https://github.com/ShaunAnthonyHathaway/Campertron/releases/latest).
> This README describes the main branch, which is being prepared as 0.7.1: Pushover, and choosing several notification providers at once, come with that release.

## What it does

- **Searches** one or many campgrounds. Each search is a small settings file: the campground, the dates, the days of the week, the group size, optional filters, and how many nights in a row you want.
- **Results:** search now and see every open campsite that matches, each with a link to book it on recreation.gov.
- **Monitoring:** checks your enabled searches every minute and sends new openings by email, ntfy or Pushover, or with several of them.
- **Consecutive stays:** ask for two or more nights in a row and Campertron finds stays that cover every night, also when that means changing campsites between nights; or ask to stay at one campsite without moving.
- **Campgrounds:** look up a campground by park, city or state: its ID, contact details, description, directions and fees.
- **Guided setup:** four steps from nothing to a running monitoring.
- **Export, Import and Beam:** move your settings and searches to another computer as a file, or send them straight to another Campertron on your network.

## Choose an interface

Campertron has two downloads, `gui` and `console`, and a container image. They all use the same settings folder, the same checks and the same words, so you can mix them.

<table>
<thead>
<tr><th scope="col">Interface</th><th scope="col" width="35%">Start it</th><th scope="col">Best for</th></tr>
</thead>
<tbody>
<tr><td><strong>Desktop app</strong></td><td><code>CampertronGUI</code></td><td>Setting everything up and monitoring on a computer with a desktop, while its window is open. <a href="docs/desktop.md">Guide</a></td></tr>
<tr><td><strong>Web UI</strong></td><td><code>CampertronConsole --web</code></td><td>A computer or server that stays on, managed from a browser on your home network. <a href="docs/web-ui.md">Guide</a></td></tr>
<tr><td><strong>Interactive console</strong></td><td><code>CampertronConsole</code> in a terminal</td><td>Everything in a terminal, with numbered menus: for a computer without a desktop, or over SSH. <a href="docs/console.md">Guide</a></td></tr>
<tr><td><strong>Unattended Monitoring</strong></td><td><code>CampertronConsole --monitor</code></td><td>The Monitoring alone, without a menu: for a service, a scheduled task or a container. It needs <code>outputTo: Email</code>, <code>Ntfy</code> or <code>Notifications</code>. <a href="docs/console.md#unattended-monitoring">Guide</a></td></tr>
<tr><td><strong>Classic console</strong></td><td><code>CampertronConsole --classic</code></td><td>A small menu to search now, or with the same <code>outputTo</code> the Monitoring (also <code>CampertronConsole</code> without a terminal). <a href="docs/console.md#the-classic-console">Guide</a></td></tr>
<tr><td><strong>Docker</strong></td><td>the <code>campertronconsole</code> image</td><td>Unattended monitoring or the web UI on a server. <a href="docs/docker.md">Guide</a></td></tr>
</tbody>
</table>

Every interface can edit your settings and searches, show Results, run the Monitoring, run the Guided setup and Export, Import and Beam your settings, except the classic console, which only searches, refreshes the campground data, shows its configuration and monitors. [What differs between them](docs/getting-started.md#what-differs-between-the-interfaces) is listed in the getting-started guide.

<img src="docs/ss18.png" width="787" alt="The desktop app in the dark theme with its five tabs, Searches, Results, Monitoring, Settings and Campgrounds: three search files, each marked Enabled (autoRun) or Not enabled with its campground and No problems, the New search file box with the note that a new search starts blank and is not enabled, and the start of the selected search's settings">

## Download and run

1. Open the [latest release](https://github.com/ShaunAnthonyHathaway/Campertron/releases/latest) and download the archive for your computer.
2. Extract it. You get one folder with everything inside; you don't need to install .NET or anything else.
3. Start a program from that folder:
   - **Windows:** double-click `CampertronGUI.exe`, or run `.\CampertronConsole.exe` in a terminal.
   - **macOS and Linux:** in a terminal in that folder, run `./CampertronGUI` or `./CampertronConsole`. On macOS they are plain programs, not app bundles.
   - In a terminal `CampertronConsole` opens the interactive console (`--interactive` does the same); add `--web` for the web UI. `CampertronConsole --help` lists every way to start it.

### Which file do I need?

Archive names follow `campertron-<program>-<version>-<platform>`. Choose `console` (both consoles and the web UI) or `gui` (the desktop app), then your platform:

| Your computer | Platform | File type |
|---|---|---|
| Windows, most PCs (64-bit Intel or AMD) | `win-x64` | `.zip` |
| Windows on ARM (for example Snapdragon laptops) | `win-arm64` | `.zip` |
| Windows, 32-bit | `win-x86` | `.zip` |
| Mac with Apple silicon (M1 or newer) | `osx-arm64` | `.tar.gz` |
| Mac with an Intel processor | `osx-x64` | `.tar.gz` |
| Linux, 64-bit Intel or AMD | `linux-x64` | `.tar.gz` |
| Linux, 64-bit ARM (for example Raspberry Pi with a 64-bit OS) | `linux-arm64` | `.tar.gz` |
| Linux, 32-bit ARM (for example Raspberry Pi with a 32-bit OS) | `linux-arm` | `.tar.gz` |

On Windows, extract a `.zip` in File Explorer (right-click, **Extract All**). On macOS and Linux, extract a `.tar.gz` with `tar -xzf <file>`. Intel and AMD processors need the x86-64-v2 instruction set, which practically every PC from the last decade has. [Platform support](docs/platforms.md) says what was run on each platform before a release, and how to verify a download.

### If your computer blocks the program

The programs are not code-signed, so your system may warn you the first time:

- **Windows:** SmartScreen may show a warning. Choose **More info**, then **Run anyway**.
- **macOS:** if Gatekeeper refuses to open a program, remove the download quarantine from the extracted folder and try again: `xattr -dr com.apple.quarantine <the extracted folder>`.

## Quick start

1. Start the interface you chose and open its **Guided setup**: the desktop app (**Monitoring** > **Guided setup**) and the web UI lead you there while nothing is set up yet; in the interactive console, choose **Guided setup** in the main menu.
2. Choose email or ntfy, enter its settings and send a test. (Pushover is set up under **Settings**; in the interactive console, under **Notifications**.)
3. Create a search and choose its campground.
4. Review, turn the monitoring on, and start it.

Each step saves the same files as the full **Settings** and **Searches** screens, so you can leave at any time and come back. [Getting started](docs/getting-started.md) walks through the first start, the settings folder and each interface's guided setup.

## Set up your searches

A search is one `.yaml` file in the settings folder. Create and edit searches under **Searches** in the desktop app, the web UI or the interactive console:

- **A new search starts blank** and is **Not enabled**: no campground, no name and no dates are filled in for you. You may save it unfinished; Campertron warns about what is missing and doesn't run a search without a campground.
- **Enabled (`autoRun`)** searches are the ones the Monitoring checks. **Results** runs any search you select, enabled or not.
- **Consecutive nights (`consecutiveDays`)** is the number of nights in a row you want. With 2 or more, Campertron shows consecutive stays of at least that many nights, starting on any night of your dates. Different campsites may cover different nights, and such a stay is marked "May require changing campsites between nights."
- **Stay at one campsite without moving (`stayAtOneCampsite`)** shows only stays where one campsite is open every night.

<img src="docs/ss19.png" width="787" alt="The desktop app's Results tab in the dark theme (example data): one consecutive stay of at least 3 nights at Watchman Campground, marked May require changing campsites between nights, with the campsites open on each of its three nights: Site A003 on Friday and Saturday, Site A005 on Saturday and Sunday">

[Searches and consecutive stays](docs/searches.md) explains every part of a search, the filters and what Results show. The [settings reference](examples/0.1/README.md) lists every setting of every file, and [examples/searches](examples/searches) has search files to copy.

## Results and Monitoring

- **Results** runs the searches you select when you choose **Start** and shows what is open right now. It sends no notification and changes nothing the Monitoring has recorded. A month recreation.gov didn't answer is listed as not checked, never as fully booked.
- **Monitoring** checks the enabled searches every minute and notifies you of new openings, once each; an opening that was booked and is free again is notified again. It needs `outputTo: Email`, `Ntfy` or `Notifications` in `General.yaml`; the Guided setup saves one of the first two for you.
- **Where it runs:** with `CampertronConsole --monitor` (for a service or a scheduled task), in the classic console (`--classic`, or the console started without a terminal) and in the container it starts right away; in the web UI it starts with web mode; in the desktop app and the interactive console it runs only after you choose **Start**, and stops when you close them. Only one Campertron can monitor a settings folder at a time.

Email needs your provider's SMTP settings in `Email.yaml`; the password comes from a password file (recommended), the environment variable `CAMPERTRON_EMAIL_PASSWORD`, or `Email.yaml` itself. ntfy needs a server and a secret topic in `Ntfy.yaml`, and takes an access token from a file or `CAMPERTRON_NTFY_TOKEN`. Pushover needs an application token and your user key, each from a file (recommended), an environment variable or `Pushover.yaml`, and `outputTo: Notifications`, which sends with every provider you turned on (`enabled: true`) and no other. **Send a test email** and **Send a test notification** check your saved settings in every interface. [Notifications and monitoring](docs/notifications.md) has the settings, where passwords and tokens come from and how repeat notifications work.

## Export, Import and Beam

Under **Settings** > **System** in the desktop app, **Settings** > **System** > **Export and Import** in the web UI, and **Export and Import** in the interactive console:

- **Export** writes your saved settings files and the search files you choose into one settings package file.
- **Import** reads a settings package, shows a preview of what it would change on this computer, and changes nothing until you confirm. It keeps a backup of every file it replaces and deletes nothing.
- **Beam** sends the same settings straight to another Campertron that is receiving, on this computer or on your local network. You say whether the receiving Campertron is on this computer or another, type the address and port it shows (on this computer, only the port) and its one-use pairing code; what arrives is imported only after the person at the receiver sees its preview and confirms it there.

Secrets (the SMTP password, the ntfy access token and topic, Pushover's application token and user key) are left out unless you choose each one, and a package that holds one is encrypted with a passphrase you choose. Settings for Pushover or for several providers need a Campertron that has them at the receiver: an older one refuses them and changes nothing. A receiver listens on this computer only unless you choose a local network address; Campertron changes no firewall and never looks for other computers by itself.

**Beam between two computers** was tested between a Linux computer and a Windows computer, in both directions, with every pairing of the desktop app, the web UI and the interactive console. It was not tested on macOS. The receiving computer's firewall must allow inbound TCP connections on the port the receiver shows, normally 8791: Windows may ask once for each program, and Linux may need a rule. Allow Beam only on a trusted private network, and remove a rule you added just for a transfer. [Export, Import and Beam](docs/transfer.md) explains each step, the firewall, what to check when Beam can't connect, what is never transferred and how to recover.

## The web UI

**From the desktop app:** under **Settings** > **System** > **Web interface**, select **Start**, and your default browser opens the web UI. It listens on this computer only, unless you deliberately choose **Local network** and one address of this computer for that start. While no password is set, the card shows the one-time **setup code**. Closing the desktop app stops the web UI. [The desktop app guide](docs/desktop.md#web-interface) shows the card.

**On its own,** for a computer or server that stays on:

```sh
./CampertronConsole --web
```

Web mode listens on port 8790 on **every network interface**, so other devices on your network can open `http://<this computer's name or address>:8790/`; add `--listen 127.0.0.1` to keep it to this computer. The first start writes a one-time **setup code** to its output: enter it in the browser and choose a password of 10 to 128 characters.

<img src="docs/ss14.png" width="640" alt="The web UI's guided setup in the dark theme, step 1 of 4: how do you want to be told about new openings, by email or with ntfy, with a Continue button and a link to skip guided setup">

The web UI is made for a home network you trust:

- **It speaks plain HTTP.** Whoever can watch your network traffic can read the password and the session. A password doesn't make it safe to open to the Internet: don't forward a port of your router to it.
- **For HTTPS, put it behind a reverse proxy you run.** Campertron has no HTTPS server of its own.
- **Beam is separate from the web UI's port.** A reverse proxy in front of the web UI never forwards Beam.

[The web UI guide](docs/web-ui.md) covers the options, the password and sessions, every page, reverse proxies, `Web.yaml` and the health check.

## Run it with Docker

The console is published as `ghcr.io/shaunanthonyhathaway/campertronconsole` for `linux/amd64` and `linux/arm64`. It needs two folders from your computer, `/config` (your settings) and `/cache`, writable for user ID 1654. With `--monitor` the container monitors (without an argument it does too); with `--web` it runs the web UI:

```sh
docker run -d --name campertron \
  --volume ~/campertron/config:/config \
  --volume ~/campertron/cache:/cache \
  --publish 8790:8790 \
  ghcr.io/shaunanthonyhathaway/campertronconsole:0.7.0 --web
```

Read the setup code with `docker logs campertron`. To receive settings by Beam in the container, also publish its Beam port, for example `--publish 8791:8791`, and keep it on your home network: the sender types this computer's address and that host port. [The Docker guide](docs/docker.md) covers the folders and their permissions, Docker Compose, secrets, the health check, image tags, [Beam in a container](docs/docker.md#beam-in-a-container) and Unraid.

## Platform support

| Platform | Console and web UI | Desktop app |
|---|---|---|
| Linux x64 | every automated test; started natively | automated tests without a real window; started natively |
| Windows x64 | started natively; the settings, transfer and Beam tests run natively | started natively |
| Windows ARM64, macOS (Intel and Apple silicon), Linux ARM64 | started natively | started natively |
| Windows x86 (32-bit) | started as a 32-bit program on 64-bit Windows | started the same way |
| Linux ARM (32-bit) | emulated only | built, not started |
| Container images (`linux/amd64`, `linux/arm64`) | started; the web UI answers and receives settings by Beam once | not applicable |

The Linux ARM build is exercised under pinned QEMU user-mode emulation during release validation. This is compatibility evidence, not native-hardware testing.

"Started" means the release checks start the program, check its answers and stop it; they don't search or send notifications there, and they sign in only in the container images, to receive by Beam. [Platform support](docs/platforms.md) has the details.

## Important limitations

- Campertron finds openings; it doesn't book them, and an opening can be gone before you book it.
- It relies on recreation.gov's public data, which can change at any time, and on a copy of the campground list that gets older until you refresh it.
- The web UI has one password and no HTTPS of its own.
- The desktop app and the interactive console monitor only while they are open, and the web UI the desktop app runs stops with it; for monitoring around the clock use web mode, the classic console or the container.
- Beam needs an IP address you type and a firewall that lets the receiver accept its port; in a container, a published port. Between two computers it was tested with Linux and Windows, and by receiving from another computer into a container on an Unraid server: not with macOS or across a router or VPN.
- Email, ntfy and Pushover are the only notifications. Pushover was tested with a local stand-in only, not yet with the real service.
- The programs aren't code-signed, the macOS programs aren't notarized, and there are no installers.

[Troubleshooting and known limitations](docs/troubleshooting.md#known-limitations) has the full list.

## Troubleshooting

- **The console or container stops right after it starts (exit code 1):** its error says what to fix, for example no enabled search with a campground, no notification provider turned on, a password or token source it can't use, or another Campertron already monitoring the settings folder.
- **A save fails:** Campertron names the file and the kind of problem (permissions, a missing folder, a full disk, a file in use) and never leaves the file half-written.
- **A search shows "not checked":** recreation.gov didn't answer for that month; search again later.

[Troubleshooting](docs/troubleshooting.md) covers these and more: the settings folder, the monitoring lock, Beam, imports and the web UI behind a proxy.

## Documentation

- [Getting started](docs/getting-started.md): the first start, the settings folder, the guided setup, the interfaces compared
- [Searches and consecutive stays](docs/searches.md) and the [settings reference](examples/0.1/README.md)
- [Notifications and monitoring](docs/notifications.md), with [ready-made notification settings](examples/notifications/README.md)
- [The console](docs/console.md), [the desktop app](docs/desktop.md), [the web UI](docs/web-ui.md), [Docker](docs/docker.md)
- [Export, Import and Beam](docs/transfer.md)
- [Security and privacy](docs/security.md)
- [Platform support](docs/platforms.md), [Troubleshooting and known limitations](docs/troubleshooting.md)

## Quality and release process

Campertron was originally created and remains maintained by Shaun Hathaway. AI coding tools, including Claude Code, have been used extensively in its recent modernization and feature development, under the maintainer's direction; since November 2026, commits made with Claude Code name it as a co-author. The maintainer remains responsible for the project's scope and for release decisions.

Every change is merged only after an automated check has built Campertron, run all of its tests and found no known vulnerable package. Every release is built from a version tag by the repository's release workflow, which starts the downloads and the container images as [Platform support](docs/platforms.md) describes. Release tags can't be moved, and each published file has a checksum and a build attestation.

## Questions and problems

Found a bug, or something doesn't work as described? Please [open an issue](https://github.com/ShaunAnthonyHathaway/Campertron/issues) with:

- the output of `CampertronConsole --version` (in the desktop app, **Copy** under **Settings** > **System** > **Current configuration**);
- your operating system and processor, and which interface you used;
- what you did, what you expected and what happened instead, with any error message.

Don't post your `Email.yaml`, `Ntfy.yaml`, `Pushover.yaml` or their `.bak` backups, a settings package, your password or token files, `Web.password`, the `Web.keys` folder, a setup code or a pairing code, and remove passwords, tokens, keys, topics and email addresses from anything you share.

Campertron is not affiliated with or endorsed by Recreation.gov.

## License

Campertron is released under the [MIT License](LICENSE).
