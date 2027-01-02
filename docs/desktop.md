# The desktop app

`CampertronGUI` is one window with five tabs. It edits the same settings folder as the console and the web UI, with the same checks and words, and runs the Monitoring, the Guided setup and Export, Import and Beam. It can also run the [web UI](#web-interface) while its window is open, so that you can use Campertron in a browser too.

<img src="ss18.png" width="787" alt="The desktop app in the dark theme with its five tabs, Searches, Results, Monitoring, Settings and Campgrounds: three search files, each marked Enabled (autoRun) or Not enabled with its campground and No problems, the New search file box with the note that a new search starts blank and is not enabled, and the start of the selected search's settings">

## Start it

- **Windows:** double-click `CampertronGUI.exe`.
- **macOS and Linux:** run `./CampertronGUI` in a terminal in the extracted folder. It needs a graphical desktop. On macOS it is a plain program, not an app bundle.

The first start creates the [settings folder](getting-started.md#the-settings-folder) and prepares the campground data that comes with Campertron. While nothing is set up yet, a start opens at **Monitoring** > **Guided setup** once; otherwise it opens at **Searches**.

With `autoRefresh: true` in `General.yaml` and a refresh due, a start first shows that the campground data is being refreshed automatically, with **Cancel** until the new data is being installed. If the refresh fails or you cancel it, the app opens with the campground data it has and a notice you can dismiss.

## The tabs

| Tab | What it does |
|---|---|
| **Searches** | Your search files, **New search file**, each search's form with the campground picker and the filter lists, and **Save as** ([Searches](searches.md)). |
| **Results** | Runs the searches you select when you choose **Start**, with progress and **Cancel**, and shows the openings or consecutive stays with **Open booking page**, **Copy campsite ID** and **Copy booking link**. |
| **Monitoring** | **Status**: **Start**, **Stop** and **Restart**, whether the Monitoring runs, and the last check's new openings. **Guided setup**: the [four steps](getting-started.md#guided-setup). |
| **Settings** | **Campertron**: `General.yaml`, `Email.yaml`, `Ntfy.yaml`, `Pushover.yaml`, `OpenClaw.yaml`, `Webhook.yaml` and `Web.yaml`, with **Send a test email**, **Send a test notification** and **Generate a random topic**. **System**: the theme, the current configuration, the campground data, **Export and Import** and the **Web interface**. |
| **Campgrounds** | Look up a campground **By Park**, **By City** or **By State**: its ID with **Copy ID**, contact details, description, directions and fees. |

In a wide or maximized window each tab uses the space that helps it; a narrow window shows one column. What you entered and selected stays when you resize.

## Editing settings and searches

- Each setting shows what it does and any problem next to it, and a preview shows exactly the lines **Save** will write. **Save** changes only those lines, keeps your comments and leaves the previous version as `<name>.yaml.bak`.
- An invalid value is never saved, and `outputTo: Email`, `Ntfy` or `Notifications` is saved only once the Monitoring could start with it ([Notifications](notifications.md#choose-where-results-go)).
- If a file changed on disk while you were editing it, the form shows the conflict and never writes over a change it hasn't shown you.
- **Which providers notify you** is **Output** in `General.yaml`. The lines under it say which providers are on and which of them this Output uses; with **Notifications**, **Enabled** in `Email.yaml`, `Ntfy.yaml`, `Pushover.yaml`, `OpenClaw.yaml` and `Webhook.yaml` turns each one on or off ([Several providers](notifications.md#several-providers)).
- A plain-text SMTP password is masked; **Show password** reveals it while you look. Pushover's application token and user key are never shown again once they are saved: type a new one to replace it, or choose **Remove the application token** or **Remove the user key**. OpenClaw's hook token and the webhook's token work the same way. The webhook's address stays readable in its own box.
- Password, token and key files are judged from the outside only (missing, empty, too large, readable by others): the app never opens them except to send a test.
- The forms say whether the environment variables for these secrets (such as `CAMPERTRON_EMAIL_PASSWORD` and `CAMPERTRON_NTFY_TOKEN`) are set where the app runs, yes or no, never their values.
- When a save fails, the form names the file and the kind of problem ([Troubleshooting](troubleshooting.md#a-save-fails)).

<img src="ss23.png" width="787" alt="The desktop app's Settings tab in the dark theme with Pushover.yaml chosen among the seven settings files (example data): Output is Notifications, Enabled: send new openings with Pushover is checked, then where the application token and the user key come from, a file, an environment variable or plain text, and that neither variable is set">

## Monitoring

The Monitoring starts only when you choose **Start** on **Monitoring** > **Status**; it never starts by itself when the app starts. It belongs to the app, not to the tab: it goes on while you use the other tabs, until you choose **Stop**, a check fails or you close the app.

- **Closing the app stops the Monitoring.** The app asks first: **Keep Campertron open**, or **Stop the monitoring and close**. A check that is sending finishes its notifications first; if that takes longer than the app waits, the check is cut off, and openings it sent without recording them are notified again later.
- **A refresh of the campground data pauses the Monitoring.** The app restarts itself after a refresh and starts the Monitoring again if the refresh had paused it; while its web interface is on it doesn't restart, and starts the Monitoring again without restarting.
- **Only one Campertron can monitor a settings folder.** If the web UI, a console or a container already monitors it, **Start** says so.

For monitoring around the clock, use the web UI, `CampertronConsole --monitor` or the container: the desktop app monitors only while its window is open.

## Export, Import and Beam

**Settings** > **System** > **Export and Import** has **Export settings…**, **Import settings…**, **Send settings by Beam…** and **Receive settings by Beam…** ([Export, Import and Beam](transfer.md)). **Send settings by Beam…** asks **Where is the receiving Campertron?** (**This computer** or **Another computer**) before the address and port. A pairing code you type is masked; the code your receiver shows is on the screen with **Spell the pairing code** and **Copy the pairing code**. Closing the app while Beam is on asks first, and closing stops it.

## Web interface

**Settings** > **System** > **Web interface** runs Campertron's [web UI](web-ui.md) inside the desktop app, so that you can use it in a browser too: on this computer or, if you choose, from another device on your network. It runs only while the app's window is open, and starts only when you select **Start**: never by itself, not even after a restart.

<img src="ss22.png" width="787" alt="The desktop app's Web interface card in the dark theme, on: the web interface is on at http://127.0.0.1:8790/, on this computer only; Where it listens with This computer only chosen and Local network; the port 8790 with its help; Start, Stop; the address with Open in browser and Copy address">

- **Start** starts it, and your default browser opens it. **Open in browser** opens it again, **Copy address** copies its address, and **Stop** stops it. The card says whether it is off, starting, on (with its address) or couldn't start, and why.
- **Where it listens:** **This computer only**, the default, means only browsers on this computer can reach it, at an address such as `http://127.0.0.1:8790/`. **Local network** lets browsers on other devices reach it at one address of this computer that you choose in **Address of this computer** (**Refresh the list** reads the list again); it never listens on every address. Either choice is for one start: the next start is on this computer only again, and nothing is saved.
- **Port:** 8790 unless you type another, from 1024 to 65535, for this start only. If another program already uses the port, the web interface doesn't start and the card says so: choose another port. Campertron never tries another port by itself.
- **The password:** the browser asks for the web UI's password, wherever the web UI runs ([The password and sessions](web-ui.md#the-password-and-sessions)). While no password is set, the card shows a **One-time setup code**, with **Copy the setup code** and **Spell the setup code**: enter it in the browser and choose a password. The code is shown only on the card and works once, within 30 minutes; the setup page can ask for a new one.
- **On the local network,** anyone who can reach the address can open the sign-in page: keep the password on, and use a network you trust. The web UI speaks plain HTTP. Your operating system may ask whether to let Campertron accept connections; Campertron changes no firewall rule, so a firewall can keep other devices out. If the web UI's password is turned off, each start on the local network first asks **Start without a password?**, and starts only after **Start without a password, reachable from the network**.
- **An address that goes away:** if this computer no longer has the address you chose when you select **Start**, nothing starts and the list is read again: choose an address. If the computer loses the address while the web interface is on, the card says so: stop it and start it again.
- **Closing the app stops the web interface.** While it is on, the app asks first: **Keep Campertron open**, or **Stop the web interface and close**. For a web UI that stays on, use `CampertronConsole --web` or the container ([The web UI](web-ui.md)).
- **One Monitoring:** the web UI's **Monitoring** page shows and controls the app's own Monitoring, the one on **Monitoring** > **Status**. Starting or stopping the web interface doesn't start or stop it.
- **Beam:** the window's Beam and the web UI's Beam are separate, each with its own port and pairing code.

## Theme and system

**Settings** > **System** chooses the theme (**System**, **Light** or **Dark**), kept for your user account apart from Campertron's settings files. **Current configuration** shows the version, the folders and the campground data's date, with **Copy** and **Open settings folder**. **Refresh campground data…** downloads the latest campground data (about 570 MB); the app restarts itself afterwards, unless its web interface is on: then close the app and open it again to use the new data. While Beam is receiving, sending or holding settings that arrived and are not imported yet, the restart waits and the app says so: finish or stop Beam, and import or discard what arrived. Until then no search runs, and a Monitoring the refresh paused stays paused.

## What was tested

The desktop app's automated tests run on Linux without a real window. The release checks start the real app on Windows (x64, ARM64 and, as a 32-bit program, x86), macOS (Intel and Apple silicon) and Linux (x64 and ARM64), open its window, look at its data, start its web interface on this computer only, check its answers, stop it and close. Its web interface on the local network was tested on Linux only, in an isolated network, and no test let the app open a real browser. On Windows a person used its Beam to send settings to and receive them from a Linux computer; no person used it on macOS, and no screen reader was part of the tests ([Platform support](platforms.md)).
