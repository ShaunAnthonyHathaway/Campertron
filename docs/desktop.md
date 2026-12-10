# The desktop app

`CampertronGUI` is one window with five tabs. It edits the same settings folder as the console and the web UI, with the same checks and words, and runs the Monitoring, the Guided setup and Export, Import and Beam.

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
| **Settings** | **Campertron**: `General.yaml`, `Email.yaml`, `Ntfy.yaml` and `Web.yaml`, with **Send a test email**, **Send a test notification** and **Generate a random topic**. **System**: the theme, the current configuration, the campground data and **Export and Import**. |
| **Campgrounds** | Look up a campground **By Park**, **By City** or **By State**: its ID with **Copy ID**, contact details, description, directions and fees. |

In a wide or maximized window each tab uses the space that helps it; a narrow window shows one column. What you entered and selected stays when you resize.

## Editing settings and searches

- Each setting shows what it does and any problem next to it, and a preview shows exactly the lines **Save** will write. **Save** changes only those lines, keeps your comments and leaves the previous version as `<name>.yaml.bak`.
- An invalid value is never saved, and `outputTo: Email` or `Ntfy` is saved only once the Monitoring could start with it ([Notifications](notifications.md#choose-where-results-go)).
- If a file changed on disk while you were editing it, the form shows the conflict and never writes over a change it hasn't shown you.
- A plain-text SMTP password is masked; **Show password** reveals it while you look. The password file and the token file are judged from the outside only (missing, empty, too large, readable by others): the app never opens them except to send a test.
- The `Email.yaml` and `Ntfy.yaml` forms say whether the environment variables `CAMPERTRON_EMAIL_PASSWORD` and `CAMPERTRON_NTFY_TOKEN` are set where the app runs, yes or no, never their values.
- When a save fails, the form names the file and the kind of problem ([Troubleshooting](troubleshooting.md#a-save-fails)).

## Monitoring

The Monitoring starts only when you choose **Start** on **Monitoring** > **Status**; it never starts by itself when the app starts. It belongs to the app, not to the tab: it goes on while you use the other tabs, until you choose **Stop**, a check fails or you close the app.

- **Closing the app stops the Monitoring.** The app asks first: **Keep Campertron open**, or **Stop the monitoring and close**. A check that is sending finishes its notifications first; if that takes longer than the app waits, the check is cut off, and openings it sent without recording them are notified again later.
- **A refresh of the campground data pauses the Monitoring.** The app restarts itself after a refresh and starts the Monitoring again if the refresh had paused it.
- **Only one Campertron can monitor a settings folder.** If the web UI, a console or a container already monitors it, **Start** says so.

For monitoring around the clock, use the web UI, `CampertronConsole --monitor` or the container: the desktop app monitors only while its window is open.

## Export, Import and Beam

**Settings** > **System** > **Export and Import** has **Export settings…**, **Import settings…**, **Send settings by Beam…** and **Receive settings by Beam…** ([Export, Import and Beam](transfer.md)). **Send settings by Beam…** asks **Where is the receiving Campertron?** (**This computer** or **Another computer**) before the address and port. A pairing code you type is masked; the code your receiver shows is on the screen with **Spell the pairing code** and **Copy the pairing code**. Closing the app while Beam is on asks first, and closing stops it.

## Theme and system

**Settings** > **System** chooses the theme (**System**, **Light** or **Dark**), kept for your user account apart from Campertron's settings files. **Current configuration** shows the version, the folders and the campground data's date, with **Copy** and **Open settings folder**. **Refresh campground data…** downloads the latest campground data (about 570 MB); the app restarts itself afterwards. While Beam is receiving, sending or holding settings that arrived and are not imported yet, the restart waits and the app says so: finish or stop Beam, and import or discard what arrived. Until then no search runs, and a Monitoring the refresh paused stays paused.

## What was tested

The desktop app's automated tests run on Linux without a real window. The release checks start the real app on Windows (x64, ARM64 and, as a 32-bit program, x86), macOS (Intel and Apple silicon) and Linux (x64 and ARM64), open its window, look at its data and close it. On Windows a person used its Beam to send settings to and receive them from a Linux computer; no person used it on macOS, and no screen reader was part of the tests ([Platform support](platforms.md)).
