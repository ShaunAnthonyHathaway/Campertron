# Upgrading from 0.3.0 to 0.4.0

Version 0.4.0 is being prepared; until it is published, the [latest release](https://github.com/ShaunAnthonyHathaway/Campertron/releases/latest) is the one to download. This page says what changes for a 0.3.0 installation, what to do before and after the upgrade, and how to go back.

## Before you upgrade

1. **Back up your settings folder** (`CampertronConfig`, or the folder you mount as `/config`).
2. **Stop Campertron:** the desktop app, the console, web mode or the container.
3. **Look at your searches of consecutive nights** (next section) and decide which of them should stay at one campsite.

## What changes without your doing

### Searches of consecutive nights find more

In 0.3.0 a search with **Consecutive nights** (`consecutiveDays`) of 2 or more showed only stays at **one** campsite. In 0.4.0 the same search shows every stay of at least that many nights in which each night has an open campsite, so different campsites may cover different nights. Such a stay says "May require changing campsites between nights." and lists each night's campsites.

This applies to **every existing search file** with `consecutiveDays` of 2 or more: a file without the new setting `stayAtOneCampsite` searches the new way. Nothing rewrites your files.

- **To keep what 0.3.0 did**, open the search and check **Stay at one campsite without moving**, or add the line `stayAtOneCampsite: true` to its file.
- **To use the new search**, change nothing.
- **A Monitoring that checks such a search** will tell you about stays 0.3.0 didn't show, including stays that are open now. Expect those notifications at its first checks.

Searches of single nights (`consecutiveDays: 1`) are unchanged.

### A new search starts blank

**New search** no longer copies the Zion example. It writes a search that is not enabled, without a name, a campground or a number of people; the form warns until you fill it in, and a search without a campground is skipped. The example search is still created by the classic console, and only when it searches while you have no search file at all.

### `CampertronConsole` in a terminal opens the interactive console

In 0.3.0, `CampertronConsole` without arguments started the classic console: `General.yaml`'s `outputTo` decided between its four-choice menu and the Monitoring. In 0.4.0 the same command in a terminal opens the interactive console, with its first choice, **Status**, marked: Enter takes it, the arrows move the mark, and a number always works. It starts nothing by itself, also with `outputTo: Email` or `Ntfy`.

- **For the Monitoring in a terminal** (also in `tmux` or `screen`), start `CampertronConsole --monitor`: the Monitoring alone, as before with `outputTo: Email` or `Ntfy`.
- **For the classic console in a terminal**, start `CampertronConsole --classic`: the same menu (**Search**, **Refresh Ridb Data (slow)**, **View Config**, **Exit**), or the Monitoring with `outputTo: Email` or `Ntfy`.
- **Without a terminal nothing changes:** a service, a script, a scheduled task or a start with its input or output redirected still gets the classic start, so an unattended Monitoring with `outputTo: Email` or `Ntfy` starts as before. So does the container, with or without `-t`. To say it explicitly, start the service or the container with `--monitor`: 0.4.0 starts the Monitoring alone with it, and earlier versions ignore it.
- **`CampertronConsole --interactive`** still opens the interactive console, as `CampertronConsole` now does in a terminal.

### Other things you may notice

- **The desktop app has a fifth tab, Monitoring,** between Results and Settings, with the guided setup. The app still never monitors by itself.
- **`CampertronConsole --interactive`, `--classic`, `--monitor` and `--help` are new.** In 0.3.0 these arguments were ignored and started the console as without arguments.
- **The console's Search gives up on a month after three tries** and lists it as not checked, where 0.3.0 could keep trying a busy recreation.gov without limit. The Monitoring's own checks are unchanged.
- **A save that the operating system refuses** now says what kind of problem it was and names the file, without the folder's path.
- **A search whose `campgroundID` has a character other than a letter, a digit or a hyphen** is no longer sent to recreation.gov. Its warning says that the campground ID is not a number.

## What does not change

- **Your settings files, search files, campground data and `Camp.History` work as they are.** The upgrade converts nothing and needs no refresh of the campground data.
- **Openings 0.3.0 reported count as reported.**
- **The web UI keeps its password, its `Web.yaml` and its port (8790).** Every browser signs in again after the restart.
- **The container keeps its image name, its two folders and its modes.** No new port is published; a Beam receiver's port is published only if you add it ([Docker](docker.md#beam-in-a-container)).
- **The download names and platforms** are the same.

## After you upgrade

- **Desktop and console:** extract the new archives and use them instead of the old folders. **Docker:** use the new image tag and start the container again with the same `/config` and `/cache`.
- **New files can appear in the settings folder,** only once you use the new features: after an import, the folder `Campertron.transfer.backup`, the file `Campertron.transfer.lock` and, if you imported a password or token, `Email.password.<id>` or `Ntfy.token.<id>`. Keep the folder private.
- **Export, Import and Beam** work between 0.4.0 installations. 0.3.0 has none of them.

## Going back to 0.3.0

- **Remove the line `stayAtOneCampsite` from your search files first.** 0.3.0 doesn't know the setting and can't read a search file that has it. Files that have it: every search made with **New search** in 0.4.0, every search in which you changed **Stay at one campsite without moving**, and an example search 0.4.0 created.
- If you imported a password or token, `Email.yaml` or `Ntfy.yaml` names its new file (`smtpPasswordFile` or `tokenFile`). 0.3.0 reads that file too, so leave it in place.
- The other new files can stay; 0.3.0 ignores them.
- With Docker, use the image tag `0.3.0` or `0.3`, not `latest`.
- 0.3.0 reads what 0.4.0 recorded in `Camp.History`.

## Upgrading from an earlier version

Follow the steps above and read the upgrade notes of the versions in between, starting with the [0.3.0 notes](https://github.com/ShaunAnthonyHathaway/Campertron/releases/tag/v0.3.0).
