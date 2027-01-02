# Searches and consecutive stays

A search tells Campertron which campground to look at, on which dates, and which campsites you want. Each search is one `.yaml` file in the [settings folder](getting-started.md#the-settings-folder), with any name but a settings file's (`General.yaml`, `Email.yaml`, `Ntfy.yaml`, `Pushover.yaml`, `OpenClaw.yaml`, `Webhook.yaml` and `Web.yaml`). This page explains how to create one, what each part does, how stays of several nights work and what the results show. The [settings reference](../examples/0.1/README.md) lists every key, and [examples/searches](../examples/searches) has files to copy.

## Create a search

Under **Searches** in the desktop app, the web UI or the interactive console:

1. Type a name under **New search file** and choose **Create search**.
2. Choose the campground: type part of its name, city, state or park, or its exact ID.
3. Set the dates, the days of the week, the number of people and any filters.
4. Check **Enabled (autoRun)** if the Monitoring should check it, and save.

### A new search starts blank

A new search is a blank search to fill in. It is **Not enabled** (`autoRun: false`), has no name and no campground, is for 1 person (`totalHumans: 1`: change it to the number in your group), looks 1 day ahead (`searchValue: 1`: change it to how many days ahead to look), shows every day of the week, has no filter and asks for single nights. Nothing is copied from the example or from another search.

- **You may save a blank or unfinished search.** Campertron warns about what is missing, for example that the search has no campground, and saves the file anyway.
- **A search without a campground doesn't run.** Results lists it as one that can't be searched, and its warning says that it is skipped. Enabling it is not enough: choose a campground first.
- **Nothing is searched when you save.** Saving never runs a search and starts no monitoring.

The interfaces never delete or rename a search file. Delete one in your file manager when you no longer need it. **Save as** writes a copy under a new name and never writes over an existing file.

### The example search

`ZionConfig.yaml` (tent sites at Watchman Campground in Zion National Park) is an **example**, not a template for new searches. Only the classic console (`CampertronConsole --classic`) creates it, and only when you choose **Search** there while no search file exists. It is enabled, so that first search shows something. [examples/0.1](../examples/0.1) has the same file to read or copy.

### Enabled (`autoRun`) and Not enabled

- **Enabled (`autoRun: true`):** the Monitoring checks it every minute, and the classic console's **Search** runs it.
- **Not enabled (`autoRun: false`):** nothing runs it by itself. **Results** in the desktop app, the web UI and the interactive console still runs it when you select it.

The Monitoring reads the search files when it starts: restart it after you change a search.

## Dates and people

| Setting | What it does |
|---|---|
| **Dates to search (`searchBy`)** | `DaysOut`: from today, a number of days ahead. `MonthsOut`: from today, a number of months ahead. `SpecificDates`: the dates listed. `Until`: from today until the first date listed. `StartEndDate`: from the first date listed to the second. |
| **Days or months ahead (`searchValue`)** | The number for `DaysOut` and `MonthsOut`. |
| **Dates (`searchValueDates`)** | The dates for `SpecificDates`, `Until` and `StartEndDate`, written `yyyy-MM-dd`, such as `2026-07-04`. Written that way a date is the same day on every computer. A date in another spelling, such as `7/4/2026`, is read with your computer's regional date format, and a warning says so. |
| **People (`totalHumans`)** | How many people the campsite must allow. |
| **Days of the week** | Openings are shown only on the days checked (`showMonday` to `showSunday`). |

## Consecutive stays

**Consecutive nights (`consecutiveDays`)** is the number of nights in a row you want.

- **1** shows single nights: every open campsite on every night of your dates.
- **2 or more** shows only consecutive stays of at least that many nights. A stay may start on any night of your dates; you don't choose an arrival day.
- **A search file without `consecutiveDays`, or with a number below 1,** is searched as 1. A warning says so, and the file is not changed.

What counts as a stay depends on **Stay at one campsite without moving (`stayAtOneCampsite`)**:

| `stayAtOneCampsite` | What Campertron shows |
|---|---|
| not checked (`false`, or the key missing) | A stay when **every night has at least one open campsite** that passes your filters. Different campsites may cover different nights, so the stay is marked **"May require changing campsites between nights."** |
| checked (`true`) | Only stays where **one campsite is open every night**. |

<img src="ss20.png" width="787" alt="The desktop app's search form in the dark theme: Consecutive nights set to 3 with its hint, the unchecked box Stay at one campsite without moving with its explanation, and People set to 2">

For example, with 3 consecutive nights from Friday to Sunday night, where site A003 is open on Friday and Saturday and site A005 on Saturday and Sunday:

- **Not checked:** one stay of 3 nights. You would stay at A003 on Friday, at either on Saturday, and at A005 on Sunday, so you change campsites once.
- **Checked:** no stay, because neither campsite is open all three nights.

Things to know:

- **Each night's campsites are listed.** A stay shows, for each of its nights, every campsite open that night. Campertron doesn't plan an itinerary and doesn't book: you choose a campsite for each night and book each on recreation.gov. When no single campsite covers the whole stay, it says "No one campsite is open every night of this stay: staying every night requires changing campsites between nights."
- **Days of the week apply to each night.** A night on a day you didn't check has no opening, so it ends a stay.
- **A search file without `stayAtOneCampsite`** is read as not checked: with `consecutiveDays` of 2 or more it also finds stays that require changing campsites. Add `stayAtOneCampsite: true`, or check the box, to see only stays at one campsite.
- **With single nights the setting does nothing.**

## Filters

An include list keeps a campsite that matches **any** of its values; an exclude list leaves out a campsite that matches **any** of its values; an empty list filters nothing. The lists are equipment, campsites (by name), campsite types and attributes (written `Name:Value`, such as `Shade:Yes`). The forms offer the chosen campground's own values as check lists.

- **`filterMatching: Exact`** (new searches): a value must equal the campsite's equipment type, name, attribute or campsite type.
- **`filterMatching: Contains`** (a search file without `filterMatching`): a campsite type matches when it contains the value (`GROUP` matches `GROUP STANDARD NONELECTRIC`), and an equipment or attribute value matches when it contains the campsite's (`RV/MOTORHOME` matches a campsite that allows `RV`).

Campsite names always match exactly, and letter case, spaces and punctuation always count.

## Results

**Results** runs the searches you select when you choose **Start**, enabled or not, shows the progress and lets you **Cancel**. In the web UI one search runs at a time for the whole web UI.

<img src="ss19.png" width="787" alt="The desktop app's Results tab in the dark theme (example data): one consecutive stay of at least 3 nights at Watchman Campground, marked May require changing campsites between nights, with the campsites open on each of its three nights: Site A003 on Friday and Saturday, Site A005 on Saturday and Sunday">

- **Single nights** are listed by date, each campsite with its booking link.
- **Consecutive stays** are listed by stay: "Arrive …, leave … · 3 nights", then each night with its campsites. When a campsite is open every night of a stay, the stay names it: "Open every night of this stay: …".
- **Campsites that could not be matched.** When recreation.gov's answers name campsites that Campertron's campground data doesn't have, one warning gives their number and the campground. Their availability is not shown; refreshing the campground data may add them ([Troubleshooting](troubleshooting.md#results)).
- **A month that was not checked** (recreation.gov didn't answer) is listed as not checked. Campertron never reports a night it didn't check as having no availability, and says so when a stay could not be judged: "Some nights were not checked: a consecutive stay that includes them can't be shown."
- **Results sends nothing and records nothing.** It shows everything that matches right now, including openings the Monitoring already told you about, and works while the Monitoring runs. The last run's results stay in memory until the next run or until you close the interface.

The Monitoring uses the same rules: an enabled search with consecutive nights is notified by stay, and a stay is notified whole when any of its openings is new ([Notifications and monitoring](notifications.md#repeat-notifications)).

## Write a search file by hand

Copy a file from [examples/searches](../examples/searches) or [examples/0.1](../examples/0.1) into the settings folder and change it in a text editor. A save in an interface changes only the lines you changed, keeps your comments and leaves the previous version as `<name>.yaml.bak`.

To find a campground's ID, use **Campgrounds**: choose a park, a city or a state, then the campground.
