# The web UI

`CampertronConsole --web` serves Campertron's own pages to your browser. It uses the same settings folder, checks and words as the desktop app and the consoles, runs the Monitoring for you and is the interface to use on a computer or server that stays on. It is part of every `console` download and of the container image, and the desktop app can run it too.

## Where it runs

The same web UI, with the same pages, password and sign-in, runs in three ways:

| | Starts with | Listens | Stops |
|---|---|---|---|
| **Web mode** | `CampertronConsole --web` | on every network interface, unless `--listen` or `Web.yaml` say otherwise | with Ctrl+C or its service |
| **From the desktop app** | **Start** on its [Web interface card](desktop.md#web-interface) | on this computer only, unless you choose one local network address for that start | with **Stop**, or when you close the desktop app |
| **In a container** | the image with `--web` ([Docker](docker.md)) | on the ports you publish | when the container stops |

This guide describes web mode; a container's web UI is web mode, and needs no desktop app. Where the web UI the desktop app runs differs, the guide says so.

## Start it

```sh
./CampertronConsole --web
```

On Windows: `.\CampertronConsole.exe --web`. Web mode writes a few lines, each with the time, for example:

```text
CampertronConsole <version> | .NET 11.0.0 (X64) | settings /home/you/.local/share/CampertronConfig | web UI
Web UI: listening on http://[::]:8790 (every network interface of this computer); open http://<this computer's address>:8790/ in a browser. A password is required.
```

By default it listens on port 8790 on **every network interface**, so other devices on your network can open `http://<this computer's name or address>:8790/`; on the same computer, open `http://localhost:8790/`.

- `--listen <address>`: where to listen. `--listen 127.0.0.1` (or `--listen localhost`) keeps it to this computer. Write one IP address (IPv4, or IPv6 without brackets) or `localhost`.
- `--port <port>`: the port, 1 to 65535; the default is 8790.
- Both can also be written with an equals sign: `--listen=127.0.0.1`, `--port=8795`.

A command line with `--web`, `--healthcheck`, `--listen` or `--port` is checked as a whole before anything starts: a wrong value, an unknown argument, an argument given twice, or `--web` together with `--healthcheck` writes one error with the usage line and exits with code 1. If web mode can't start (for example, the port is in use or `Web.yaml` has an error), it says why and exits with code 1.

When `General.yaml` says `outputTo: Email`, `Ntfy` or `Notifications` and your settings are complete, web mode also starts the Monitoring. Otherwise it waits for you to set things up; it creates no settings or search file when it starts.

## The password and sessions

The first time web mode starts, no password is set, so it writes a one-time setup code to its output, on a line of its own (in a container, read it with `docker logs`):

```text
Web UI: no password is set yet. Enter this one-time setup code in the browser to set it (valid for 30 minutes, for one use):
Web UI setup code: >>> XXXX-XXXX-XXXX <<<
```

When the desktop app runs the web UI, its **Web interface** card shows the setup code instead, while no password is set.

Every page leads to **Set the password** until it is set. Enter the code (12 letters and digits; hyphens, spaces and letter case don't matter) and the new password twice, then sign in.

- The code is valid for 30 minutes and for one use, and lives only in web mode's memory. If it has expired, choose **Write a new setup code to the console** on the page (from the desktop app, **Show a new setup code in Campertron's window**); a restart of web mode also writes a new one.
- The password has 10 to 128 characters and not only spaces; a long phrase is a good password. Campertron keeps only a protected hash of it in `Web.password` in the settings folder. The password itself is never written, logged or shown.
- **Change password** in the menu asks for the current password and the new one twice, and signs out every browser, including yours.
- **Forgot the password?** Stop web mode, delete `Web.password` and start web mode again: it writes a new setup code. From the desktop app: **Stop** on its card, delete `Web.password` and **Start** again: the card shows a new setup code.

Signing in starts a session that lasts until you choose **Sign out**, change the password, don't use it for 8 hours, or at most 7 days. A restart of web mode, or each start from the desktop app, ends every session. A page left open to follow a running search, refresh, Monitoring or Beam doesn't keep you signed in. Unsaved changes in a settings or search form are kept while you move between pages and end with your session; nothing of them is written to disk.

## Guided setup

When nothing is set up yet, the **Start** page leads you to the **guided setup** once after you sign in: choose email or ntfy, enter its settings and send a test, create a search, and turn the Monitoring on ([Getting started](getting-started.md#guided-setup)). Each step saves the same files as the **Settings** and **Searches** pages. **Skip guided setup** takes you to the full web UI, and the **Start** page offers guided setup again at any time.

<img src="ss14.png" width="640" alt="The web UI's guided setup in the dark theme, step 1 of 4: how do you want to be told about new openings, by email or with ntfy, with a Continue button and a link to skip guided setup">

## The pages

- **Start:** what the web UI does, how far your settings are for the guided setup, the version and whether a password is required.
- **Searches:** your search files, **New search file** (a [blank search](searches.md#a-new-search-starts-blank)), each file's form with the campground picker and the filter lists, and **Save as**. A search file can't be deleted, renamed or run here.
- **Results:** runs the search files you select when you choose **Start**. One search runs at a time for the whole web UI; its progress, **Cancel** and results belong to the browser session that started it. The results stay in the web UI's memory until your next run, until your session ends or until web mode stops, shown 200 openings at a time.
- **Monitoring:** described below.
- **Settings:** `General.yaml`, `Email.yaml`, `Ntfy.yaml`, `Pushover.yaml`, `OpenClaw.yaml`, `Webhook.yaml`, `Web.yaml` and **System**: the theme (**System**, **Light** or **Dark**, kept by each browser), the current configuration without the folders' paths, the campground data with **Refresh campground data…**, and **Export and Import**.
- **Campgrounds:** **By Park**, **By City** and **By State**, then a campground's ID, contact details, description, directions and fees.

The **Results**, **System**, **Monitoring** and Beam pages update by themselves, in place, while their search, refresh, Monitoring or transfer runs. If the updates stop getting through, the page says so and keeps trying; what it shows keeps running. **Show the latest …** reloads the page, and is how a browser without JavaScript follows a run. If a page is out of date when you send it (the settings changed in another tab or on disk, or the page was sent twice), nothing you entered is applied and the page says so.

The web UI never shows a path of the computer it runs on.

### The Monitoring page

The Monitoring belongs to the web UI, not to your browser: it goes on when you sign out or close the page, and every signed-in browser sees and controls the same one. The page shows whether it runs, why it didn't start or why it stopped, when it started, which notifications it sends, how many searches it checks, the last and the next check, what couldn't be sent, a note when the search files changed since it started, and the last check's new openings with their booking links.

- **Start** reads the settings and the search files and starts the Monitoring. **Stop** ends it until you start it again or web mode starts again: a check that is searching ends at its next step and sends nothing; a check that is sending finishes and records its notifications first. **Restart** is **Stop** and then **Start**, to read changed settings or searches.
- Nothing pauses or restarts it by itself, except a refresh of the campground data in the web UI, which pauses it and starts it again afterwards.
- When a notification can't be sent, the Monitoring goes on and tries again; the page shows what failed, since when and the next try. When recreation.gov limits the requests, the Monitoring waits 15 minutes and then checks again; **Restart** and the searches on **Results** wait too.
- When web mode stops, the Monitoring stops too.

When the desktop app runs the web UI, this page shows and controls the desktop app's own Monitoring, the one on its **Monitoring** tab: starting or stopping the web UI doesn't start or stop it, and it stops when you close the desktop app. After a refresh of the campground data in that web UI, close the desktop app and open it again to use the new data.

### The settings pages

- **Check changes** shows what each setting does and any problem, and the preview shows exactly the lines **Save** will write. **Save** changes only those lines, keeps your comments and leaves the previous version as `<name>.yaml.bak` (without a plain-text password, topic, token, user key or webhook address the save replaced or removed).
- Campertron never saves an invalid value, and never saves `outputTo: Email`, `Ntfy` or `Notifications` before the notification settings are ready and at least one search is **Enabled (`autoRun`)** with a campground.
- If a file changed on disk while you were editing it, the page shows the conflict and never writes over a change it hasn't shown you.
- On the **Email.yaml** page the plain-text password is write-only: its box is always empty, the page says only whether one is set, and **Remove the plain-text password** clears it. On the **Pushover.yaml** page the application token and the user key are write-only in the same way: type a new one to replace it, leave the box empty to keep it, or choose **Remove the application token** or **Remove the user key**. The tokens on the **OpenClaw.yaml** and **Webhook.yaml** pages work the same way; the webhook's address stays readable in its own box.
- The pages say whether the environment variables for these secrets (such as `CAMPERTRON_EMAIL_PASSWORD` and `CAMPERTRON_NTFY_TOKEN`) are set where web mode runs, yes or no, never their values.
- **Output** on the **General.yaml** page chooses how you are notified, and the lines under it say which providers are on and which of them this Output uses. With **Notifications**, **Enabled** on the **Email.yaml**, **Ntfy.yaml**, **Pushover.yaml**, **OpenClaw.yaml** and **Webhook.yaml** pages turns each provider on or off ([Several providers](notifications.md#several-providers)).
- **Send a test email** and **Send a test notification** send one message with the saved settings from the computer web mode runs on ([Notifications](notifications.md#test-email-and-test-notification)).
- A setting takes effect when the program that uses it starts: the Monitoring's settings at its next **Start** or **Restart**, `Web.yaml` at web mode's next start.

## Export, Import and Beam

**Settings** > **System** > **Export and Import** opens the transfer page ([Export, Import and Beam](transfer.md) explains every step):

<img src="ss21.png" width="640" alt="The web UI's Export and Import page in the dark theme, before anything is started: Export settings, Import settings, Send settings by Beam and Receive settings by Beam, each with a sentence saying that nothing is made, written or sent until you confirm it">

- **Export settings…** makes the settings package in memory and your browser downloads it; nothing is written on the computer web mode runs on. **Import settings…** reads a package you upload, shows what it would change and changes nothing until you check the confirmation and choose **Apply now**.
- **An upload may be up to 1,114,112 bytes** (a settings package of at most 1,048,576 bytes and its form). Every other request to the web UI is limited to 1 MB.
- **One transfer step runs at a time** for the whole web UI. An uploaded package and its preview are kept in memory only, and discarded 15 minutes after their last use or when your session ends.
- **Beam has a port of its own**, apart from the web UI's. **Receive settings by Beam…** starts a receiver for one transfer, on **This computer only** unless you choose **Local network** and one of this computer's addresses; the recommended port is 8791. **Send settings by Beam…** asks **Where is the receiving Campertron?**: **This computer** (another Campertron program here; not available in Campertron's container) or **Another computer** (type the address and port its receiver shows). A receiver or a send belongs to the browser session that started it: signing out stops it, and another signed-in browser sees only that Beam is in use.
- **The pairing code** is on the receiver's page only while it listens. **Spell the pairing code** shows it character by character for a screen reader; **Copy the pairing code** is offered only where the browser gives the page a clipboard (on this computer's own address, or over HTTPS).
- **A reverse proxy in front of the web UI never forwards Beam,** and the web UI's forwarded headers have nothing to do with where a receiver listens. Campertron publishes no port, changes no firewall and never looks for other computers by itself.

## Keep it safe on your network

The web UI is made for a home network you trust:

- **It speaks plain HTTP.** Whoever can watch your network traffic can read the password, the session and every page. A password doesn't make it safe to open to the Internet: don't forward a port of your router to it.
- **Web mode listens on every network interface by default.** If you use it only on the computer it runs on, start it with `--listen 127.0.0.1` (in Docker, publish the port as `127.0.0.1:8790:8790`). The desktop app's web UI listens on this computer only unless you choose **Local network** and one address of this computer, for that start only.
- **The password is on by default.** If you turn it off (`passwordProtection: false` in `Web.yaml`), everyone who can reach the web UI can change your settings, searches and notifications. The desktop app then asks at each start on the local network.
- **A firewall can keep other devices out.** Your operating system may ask whether to let Campertron accept connections; Campertron changes no firewall rule.
- **For HTTPS, put it behind a reverse proxy you run** (next section). Campertron has no HTTPS server of its own.

The web UI answers only to its own names: an IP address, `localhost`, the computer's own name (also with `.local`) and the names in `allowedHosts`. A request for any other name is refused, which protects against websites that try to reach it through your browser. Every change is a form sent from its own pages. It limits sign-in attempts and other repeated requests, writes failed sign-ins to its output with the client's address and a count, and sends headers that keep browsers from framing it, sniffing its files or loading anything from elsewhere. Apart from the setup code, its output never contains a password, a page's address or anything you entered in a page.

## HTTPS through a reverse proxy

The web UI itself speaks plain HTTP. For HTTPS, put it behind a reverse proxy you run, such as the one many home servers already have, and keep the web UI itself off the network (`--listen 127.0.0.1`, or a Docker network only the proxy shares). Then, in `Web.yaml`:

- list the proxy's address (or its network) in `trustedProxies`, and the name it serves the web UI under in `allowedHosts`;
- let the proxy pass the browser's host name on (as `Host` or `X-Forwarded-Host`) and `X-Forwarded-Proto`, and serve the web UI at the root of that name (`https://campertron.example.net/`, not under a path);
- let the proxy accept request bodies of at least 1,114,112 bytes for the web UI, or an import's upload of a large settings package is refused by the proxy before it reaches Campertron. Many proxies allow 1 MB by default, which is slightly too little.

The web UI reads forwarded headers only from the proxies you list, never from anyone else, also not from this computer itself unless you list it. Without the right settings the browser's HTTPS address isn't the web UI's own, so its forms are refused, with a page that says what to set.

A proxy carries the web UI only. It doesn't carry Beam, and forwarding Beam's port through anything is not supported. No reverse proxy was part of Campertron's own tests.

## Web.yaml

`Web.yaml` in the settings folder holds the web UI's settings. It is optional (without it the defaults apply) and holds no secret. Edit it under **Settings** > **Web.yaml** in any interface, or with a text editor, then restart web mode. It is never exported, imported or sent by Beam: it belongs to one computer.

```yaml
passwordProtection: true
networkListening: true
allowedHosts:
- campertron.example.net
trustedProxies:
- 172.18.0.2
```

| Setting | What it does |
|---|---|
| `passwordProtection` | `true` (the default): the web UI asks for its password. `false`: no sign-in, so everyone who can reach it can change your settings, searches and notifications; saving that while the web UI listens on the network asks you to confirm once. |
| `networkListening` | `true` (the default): listen on every network interface. `false`: this computer only. `--listen` decides first. In a container, leave it `true` and publish the port on `127.0.0.1` instead: `false` would leave the published port unanswered. The desktop app's web UI doesn't use it: its card asks where to listen at each start. |
| `allowedHosts` | More host names the web UI answers to, such as a name on your home network or the one a reverse proxy serves it under: a host name only, without a port, `http://` or a wildcard. IP addresses need no entry. |
| `trustedProxies` | The reverse proxies whose forwarded headers (`X-Forwarded-For`, `X-Forwarded-Proto`, `X-Forwarded-Host`) the web UI reads: an IP address, or a network such as `172.18.0.0/16`. Without one, no forwarded header is read. |

The port is set only with `--port` (in the desktop app, on its card for one start), and the password only in the web UI.

## Health check

`CampertronConsole --healthcheck` asks a running web UI on this computer whether it answers, within 5 seconds. It writes "Campertron's web UI answers." and exits with code 0, or "Campertron's web UI does not answer." and exits with code 1. Give it the same `--listen` and `--port` as web mode if you changed them:

```sh
./CampertronConsole --healthcheck --port 8795
```

It uses the address `/healthz`, which answers `ok` without a password and says nothing else. It only shows that the web UI is up; whether the Monitoring runs is on the **Monitoring** page. [Docker](docker.md#the-web-ui) shows it as a container's health check.

## Stopping

Stop web mode with Ctrl+C in its terminal, or by stopping its service or container. It stops a Beam receiver or send, stops the Monitoring, lets a refresh stop or finish installing and an import finish applying, then writes "Web UI: stopped." and exits with code 0. Every session ends; nothing resumes by itself except the Monitoring, which the next start of web mode starts again when `outputTo` is `Email`, `Ntfy` or `Notifications`.

The desktop app's web UI stops with **Stop** on its card, or when you close the desktop app, which asks first while it is on. Nothing starts it again but **Start**.

## On a phone and without JavaScript

The pages fit a phone's screen and work without JavaScript: every action is a form, and the web UI's one small script only updates the pages that follow something running and offers the copy buttons.

## What was tested

The web UI's automated tests run on Linux, with headless Chrome for the pages that update by themselves. On Windows and macOS, and in both container images, the release checks start web mode, check its answers, its pages behind the password and its stop; they don't sign in and use it there, with one exception: in both container images they set a password, sign in and receive settings by Beam once, through a port published on that computer only. On every desktop download they also start the desktop app's web UI on this computer only, check its answers and stop it. On Windows a person used its Beam with a Linux computer, in both directions. Firefox, Safari, a real reverse proxy and a screen reader were not part of the tests ([Platform support](platforms.md)).
