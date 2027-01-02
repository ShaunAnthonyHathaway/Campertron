# Getting started

How Campertron starts for the first time, where it keeps its files, how the guided setup works in each interface and what differs between the interfaces. The [README](../README.md) has the downloads; this page starts after you have extracted one.

## Start an interface

| Interface | Command | Guide |
|---|---|---|
| Desktop app | `CampertronGUI` (on Windows `CampertronGUI.exe`) | [The desktop app](desktop.md) |
| Web UI | `CampertronConsole --web`, or **Start** on the desktop app's **Web interface** card, then a browser | [The web UI](web-ui.md) |
| Interactive console | `CampertronConsole` in a terminal (or `CampertronConsole --interactive`) | [The console](console.md#the-interactive-console) |
| Unattended Monitoring | `CampertronConsole --monitor` (a service, a scheduled task) | [The console](console.md#unattended-monitoring) |
| Classic console | `CampertronConsole --classic` (or `CampertronConsole` without a terminal) | [The console](console.md#the-classic-console) |
| Docker | the `campertronconsole` image, with `--monitor` or `--web` | [Docker](docker.md) |

`CampertronConsole --help` lists these starts, and `CampertronConsole --version` shows the version. Neither reads or creates a file.

## The settings folder

Every interface uses one settings folder, `CampertronConfig`, and one cache folder, `CampertronCache`, in:

- **Windows:** `C:\Users\<you>\AppData\Local`
- **macOS:** `~/Library/Application Support`
- **Linux:** `~/.local/share`, or `$XDG_DATA_HOME` if you set it
- **Docker:** `/config` and `/cache`, the folders you mount

The desktop app's **Settings** > **System**, the interactive console's **Status** and the console's **View Config** show the exact place. The web UI never shows a path of the computer it runs on.

The settings folder holds:

- `General.yaml` (where results go), `Email.yaml`, `Ntfy.yaml`, `Pushover.yaml`, `OpenClaw.yaml` and `Webhook.yaml` if you use them and, for the web UI, `Web.yaml`;
- your searches, one `.yaml` file each, with any other name;
- `RecreationDotOrg.db` (the campground data), the folder `Camp.History` (what the monitoring has notified) and `Campertron.monitoring.lock`;
- for the web UI, `Web.password` (a protected hash of its password) and the folder `Web.keys`;
- after an import, the folder `Campertron.transfer.backup`, `Campertron.transfer.lock` and, if you imported a password, token or key, a file such as `Email.password.<id>` or `Ntfy.token.<id>` that only you can read.

Keep the folder private: it can hold your email password, your Pushover credentials, your ntfy topic, your OpenClaw and webhook tokens and your webhook's address ([Security and privacy](security.md)).

The desktop app and the classic console create the folder and `General.yaml` at their first start and prepare the campground data that comes with Campertron. The interactive console creates nothing by itself: its **Guided setup** offers to create the folder. The web UI creates no settings or search file when it starts.

## Guided setup

The guided setup takes you from nothing to a monitoring that checks one search, in four steps:

1. **How you are notified:** by email or with ntfy.
2. **Email or ntfy settings:** the same form as under Settings, with a test email or a test notification.
3. **A search to check:** create a search, choose its campground and enable it.
4. **Review and turn on:** saves `outputTo` in `General.yaml` once everything else is ready.

It sets up email or ntfy. For Pushover, OpenClaw or a webhook, or for several providers at once, use the settings forms instead ([Notifications](notifications.md#several-providers)).

It keeps no record of its own. Each step saves the same files as the full Settings and Searches screens, and the guided setup starts where your saved files say, so you can leave at any time and come back. It never starts the monitoring by itself.

The steps, checks and words are the same in every interface; how you move through them is each interface's own:

- **Desktop app:** **Monitoring** > **Guided setup**. A start while nothing is set up yet opens there once; at the end, **Start** on **Monitoring** > **Status** starts the monitoring.
- **Web UI:** the **Start** page leads there once after you sign in while nothing is set up yet, and offers it again at any time. Web mode monitors by itself from its next start; **Start** on the **Monitoring** page starts it now.
- **Interactive console:** **Guided setup** in the main menu, never by itself. It asks before each save and offers **Start the monitoring** at the end.

The classic console has no guided setup.

## What differs between the interfaces

The desktop app, the web UI and the interactive console edit the same files with the same checks and words. What differs is deliberate:

| | Desktop app | Web UI | Interactive console | Classic console |
|---|---|---|---|---|
| Edits settings and searches | yes | yes | yes | no |
| Campgrounds lookup | yes | yes | yes | no |
| Results | the searches you select | the searches you select | the searches you select | every enabled search |
| Monitoring starts | when you choose **Start** | with web mode, and with **Start** | when you choose **Start** | at once, with `outputTo: Email`, `Ntfy` or `Notifications` |
| Monitoring ends | with **Stop**, or when you close the app | with **Stop**, or when web mode stops | with **Stop**, or when the console ends | when you stop the program |
| Guided setup | yes | yes | yes | no |
| Export, Import and Beam | yes | yes | yes | no |
| The SMTP password | masked, with **Show password** | write-only: never shown | typed without being shown | not edited |
| The ntfy topic | shown in its form | shown in its form | shown only when you ask | not edited |
| Pushover's application token and user key, OpenClaw's and the webhook's tokens | write-only: never shown | write-only: never shown | typed without being shown | not edited |
| The webhook's address | shown in its own box | shown in its own box | shown when you ask | not edited |
| Says whether the variables for secrets, such as `CAMPERTRON_EMAIL_PASSWORD`, are set | yes or no, never the value | yes or no, never the value | yes or no, never the value | no |
| A booking link | **Open booking page** and **Copy booking link** | a link | text to copy | text |
| After a refresh of the campground data | restarts itself, unless its web interface is on | restart web mode yourself | reads the new data | reads the new data |
| Theme | System, Light, Dark | System, Light, Dark (kept by each browser) | none | none |
| Shows the computer's paths | yes | never | yes | yes |

The web UI's column is web mode's. When the desktop app runs the web UI, its Monitoring is the desktop app's, as in the desktop app's column, and after a refresh of the campground data you close the desktop app and open it again ([The web UI](web-ui.md#where-it-runs)).

The classic console does a few things only: it searches every enabled search, refreshes the campground data, shows its configuration and, with `outputTo: Email`, `Ntfy` or `Notifications`, monitors. Only it creates the example search, and only when it searches while no search file exists ([Searches](searches.md#the-example-search)).

## Next

- [Searches and consecutive stays](searches.md)
- [Notifications and monitoring](notifications.md)
- [Export, Import and Beam](transfer.md)
- [Troubleshooting and known limitations](troubleshooting.md)
