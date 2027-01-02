# The console

`CampertronConsole` is one program with several ways to start:

| Command | What it does |
|---|---|
| `CampertronConsole` | In a terminal, opens the interactive console: numbered choices and questions for everything Campertron does. Without a terminal (a service, a script, its input or output redirected) and in a container, it starts the classic way, as `--classic` does. |
| `CampertronConsole --web` | Starts the [web UI](web-ui.md). |
| `CampertronConsole --healthcheck` | Asks a running web UI whether it answers ([web UI guide](web-ui.md#health-check)). |
| `CampertronConsole --monitor` | Starts the [Monitoring alone](#unattended-monitoring), without a menu: for a service, a scheduled task or a container. It needs `outputTo: Email`, `Ntfy` or `Notifications`; with any other `outputTo` it stops with an error. |
| `CampertronConsole --classic` | Starts the [classic console](#the-classic-console): `General.yaml`'s `outputTo` decides. `Console` or `HtmlFile` opens its menu; `Email`, `Ntfy` or `Notifications` starts the Monitoring. |
| `CampertronConsole --interactive` | The same as `CampertronConsole` in a terminal; kept for scripts that use it. |
| `CampertronConsole --version` | Shows the version and the .NET runtime. |
| `CampertronConsole --help` | Shows these starts. |

On Windows the program is `CampertronConsole.exe`. `--monitor`, `--classic`, `--interactive`, `--version` and `--help` take no value and no other argument.

**A mistyped argument is not an error.** A command line the console doesn't recognize starts it as without arguments: the interactive console in a terminal; elsewhere the classic start (its menu, or the Monitoring when `outputTo` is `Email`, `Ntfy` or `Notifications`). Web mode's own arguments are the exception: they are checked strictly, so a mistyped `--web` line opens no web UI. Check your spelling against `--help`.

## The interactive console

```sh
./CampertronConsole
```

The interactive console does everything the desktop app and the web UI do, in a terminal, with the same files, checks and words. It opens where its input and its output are both a terminal's. Without one, `CampertronConsole` starts the [classic console](#the-classic-console) instead, and `CampertronConsole --interactive` writes one error and exits with code 1.

<img src="ss17.png" width="560" alt="The interactive console in a terminal: the Campertron logo, a sentence on how to choose and cancel, a sentence on the Up and Down arrows, and the main menu's eleven numbered choices from Status to Exit, with choice 3, Settings, marked by a greater-than sign">

### Choosing and answering

- **Numbers always work:** type the number of a choice and press Enter.
- **Arrows work where the terminal can show them:** Up and Down mark a choice with `>` at its start, and Enter takes the marked choice as if you had typed its number. A menu opens with its first choice marked, so Enter alone takes it and Down moves to the second; the mark stops at the first and the last choice.
- **Where Enter alone would change something at once, nothing is marked** until you press an arrow, and Enter alone asks for a number: a list whose choices you check and uncheck (the search files to run, Export's and Import's choices, a search's days and filter values), the value of a setting, a row or a value to remove or move, the Monitoring's choices while **Stop** is the first, a settings form whose file changed on disk, `Web.yaml`'s save with the password off, and the network address Beam listens on.
- **Where the arrows are not offered,** no choice shows the `>` mark and the numbers are the only way: a dumb terminal, one without `TERM`, a terminal whose size is not known, a list taller than the screen, and a list whose entries hold characters the console does not mark, such as the dash `—` in each entry of a list of campgrounds. The lists of campgrounds (a lookup's campgrounds, by name or in a state, and a campground for a search) are chosen by number.
- **A long list is shown a part at a time** (results, the states, the files of an export or import, the campgrounds). Where its choices can be marked, each part is short enough for the terminal's height, so the arrows work on a short terminal too; a list of campgrounds is shown 25 at a time.
- **Questions:** type the answer and press Enter. Where a question has a default, its letter is a capital, as in `[y/N]`, and Enter alone chooses it.
- **Esc or Ctrl+C cancels** the question you are answering and returns to the main menu. A running search or refresh is cancelled the same way; a save or an import that has started finishes first.
- **Leaving:** choose **Exit**. Ctrl+C at the main menu also ends the console (exit code 130), and so does the end of the input: Ctrl+D, or on Windows Ctrl+Z, on an empty line (exit code 0).

The console is line-oriented: it draws no full-screen interface. Each screen starts on a cleared terminal where the terminal can clear it. Where the terminal also reports its size, a screen you stay on is drawn again in place after each answer, with what the answer did (a result or an error) just above its question, instead of one more copy below; a message too long for that waits for Enter first. Elsewhere, and when the output is not a terminal's own, everything is written below what came before, so such a terminal simply scrolls. Long lines wrap at the terminal's width; on a narrow terminal the logo is replaced by a short heading. Color is used only on a color terminal and never carries meaning by itself; set `NO_COLOR` to turn it off. When Campertron is asked to stop on Linux or macOS (for example by a service manager), it stops a running Monitoring first and leaves the terminal as it found it.

**Nothing happens by itself.** Nothing is searched, saved, sent, refreshed or started until you choose it, and a save, a send, a refresh, an import and a start of the Monitoring each ask for a `y` first.

### The main menu

| Choice | What it does |
|---|---|
| **Status** | Shows the version, the settings folder, the cache folder, which settings files exist, the search files, whether the campground data is prepared, the operating system and the .NET runtime. It changes nothing. |
| **Notifications** | `Email.yaml`, `Ntfy.yaml`, `Pushover.yaml`, `OpenClaw.yaml` and `Webhook.yaml`, with a test email, test notifications and a random ntfy topic ([Notifications](notifications.md)). Which of them the Monitoring uses is **Output** in `General.yaml`, under **Settings**. |
| **Settings** | `General.yaml` (where results go, the campground data's automatic update) and `Web.yaml` (the web UI's settings). The web UI's password is set in the web UI only. |
| **Searches** | Lists the search files; **New search**, every setting of a search, save, save under a new name, revert and reload ([Searches](searches.md)). Nothing here runs a search, and no search file is deleted or renamed. |
| **Campgrounds** | Looks up a campground by name, city, state, park or exact ID; shows the campground data's status; refreshes the campground data from Recreation.gov (about 570 MB). |
| **Results** | Runs the search files you choose now and shows what they found, a part at a time, with each campsite's booking link as text to copy. It sends nothing and records nothing. |
| **Monitoring** | **Start**, **Stop** and **Restart** the Monitoring, its status and its last check's new openings. |
| **Guided setup** | The [four steps](getting-started.md#guided-setup) to a running Monitoring. It also offers to create the settings folder when there is none. |
| **Export and Import** | Export, Import and Beam ([Export, Import and Beam](transfer.md)). |
| **Help** | Explains all of the above in the terminal. |
| **Exit** | Ends the console; asks first while the Monitoring runs. |

### Secrets in a terminal

- **Passwords, Pushover's application token and user key, OpenClaw's and the webhook's tokens, passphrases and pairing codes you type are not shown** as you type, and Campertron never writes them back; it says only whether one is stored. On a terminal that can't hide what you type, Campertron reads nothing and says so.
- **The ntfy topic and the webhook's address are shown only when you ask** for them in their forms.
- **A pairing code that this console's receiver made** is shown on the screen, because the person who sends has to read it. Give it only to that person.
- The forms say whether the environment variables for these secrets (such as `CAMPERTRON_EMAIL_PASSWORD` and `CAMPERTRON_NTFY_TOKEN`) are set, yes or no, never their values.

### The Monitoring in the interactive console

The Monitoring belongs to the console's session, not to a menu: it goes on while you use the other menus, and every end of the console stops it first. It never starts by itself, also not at the console's next start. A refresh of the campground data pauses it and starts it again afterwards. For monitoring that doesn't depend on an open terminal, use `CampertronConsole --monitor`, the web UI or the container.

## Unattended Monitoring

```sh
./CampertronConsole --monitor
```

`--monitor` starts the Monitoring alone. It never opens a menu or the interactive console, in a terminal or without one, so use it for a service, a scheduled task, a container, or a `tmux` or `screen` session (a terminal, where `CampertronConsole` alone opens the interactive console). It needs `outputTo: Email`, `Ntfy` or `Notifications` in `General.yaml` (the Guided setup saves one of the first two); with `Console` or `HtmlFile` it stops at once with an error and exit code 1. Like the classic console, its first start prepares the settings folder and the campground data. It writes one line for each check and notification and runs until you press Ctrl+C, stop its service, or a problem stops it (exit code 1, with one error that says what to fix).

`CampertronConsole` without arguments starts the same Monitoring where there is no terminal and in a container, when `outputTo` is `Email`, `Ntfy` or `Notifications`.

## The classic console

```sh
./CampertronConsole --classic
```

The classic console is a small menu, or the Monitoring. `CampertronConsole --classic` starts it everywhere; `CampertronConsole` without arguments starts it where there is no terminal (a service, a script, its input or output redirected) and in a container. What it does depends on `outputTo` in `General.yaml`:

- **`Console` or `HtmlFile`:** a menu you move through with the Up and Down arrows and Enter:
  - **Search** runs every enabled search once and lists the open sites, each with its booking link, followed by a calendar. With `outputTo: HtmlFile` it opens the results as a web page instead. The first time it finds no search file at all, it creates the example search `ZionConfig.yaml`.
  - **Refresh Ridb Data (slow)** downloads the latest campground data.
  - **View Config** shows the version, the folders, where results go, the number of search files and the campground data's date. It shows nothing of `Email.yaml`, `Ntfy.yaml`, `Pushover.yaml`, `OpenClaw.yaml` or `Webhook.yaml`.
  - **Exit.**
- **`Email`, `Ntfy` or `Notifications`:** it starts the Monitoring right away, without the menu, writes one line for each check and notification, and runs until you press Ctrl+C or it meets a problem it can't go on from (exit code 1, with one error that says what to fix). A notification that can't be sent is only a warning: Campertron goes on and tries again.

It edits no settings or search file, so it can't set up email, ntfy, Pushover, OpenClaw or a webhook, and has no campground lookup, guided setup, Export, Import or Beam: use the interactive console, the desktop app or the web UI for those. Its menu needs a terminal; for a service or a log file, use [`--monitor`](#unattended-monitoring) or the web UI.

## Output and exit codes

- The console writes plain text, with color only in a terminal; warnings and errors go to the error output.
- Exit code 0: a normal end. Exit code 1: an error that stopped it, written once with what to fix. Exit code 130: Ctrl+C at the interactive console's main menu.
- Its output never contains a password, a token, a user key or an ntfy topic.
