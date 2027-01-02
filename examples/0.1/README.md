## Settings reference

Every setting of every file in Campertron's [settings folder](../../docs/getting-started.md#the-settings-folder). The files are YAML; the desktop app, the web UI and the interactive console edit them for you, check each value and keep your comments. The guides explain what the settings are for: [Searches and consecutive stays](../../docs/searches.md), [Notifications and monitoring](../../docs/notifications.md) and [the web UI](../../docs/web-ui.md).

### Example searches in this folder

| File | What it searches |
|---|---|
| [ZionConfig.yaml](ZionConfig.yaml) | Watchman Campground in Zion National Park, 30 days ahead, 2 people, any day of the week, single nights; only campsites that allow a tent and have shade or allow a campfire; no group sites. Enabled (`autoRun: true`). |
| [SouthRimConfig.yaml](SouthRimConfig.yaml) | Mather Campground at the Grand Canyon's South Rim, 30 days ahead, 2 people, Friday and Saturday nights only, stays of at least 2 nights. Enabled (`autoRun: true`). It has no `stayAtOneCampsite`, so a stay may require changing campsites between the two nights. |

Both are enabled, so copying one into your settings folder makes the Monitoring check it. More examples, none of them enabled: [../searches](../searches). Ready-made notification settings: [../notifications](../notifications). The web UI: [../web](../web).

### General.yaml

| Setting | Type | Meaning |
|---|---|---|
| `outputTo` | `Console`, `HtmlFile`, `Email`, `Ntfy` or `Notifications` | Where results go. `Email`, `Ntfy` and `Notifications` turn the Monitoring on; `Notifications` uses every provider whose own file has `enabled: true` ([Notifications](../../docs/notifications.md#choose-where-results-go)). |
| `refreshRidbDataDayInterval` | number | With `autoRefresh: true`, how many days pass before the campground data is refreshed automatically. A fraction such as `7.5` is allowed; with `0` or less it is refreshed at every start that refreshes automatically. |
| `lastRidbDataRefresh` | date and time | When the campground data was last refreshed. Campertron writes it. |
| `autoRefresh` | `true` or `false` | `true` refreshes the campground data at a start of the desktop app, the classic console or `CampertronConsole --monitor`, also in a container, once `refreshRidbDataDayInterval` days have passed since the last refresh. The interactive console and the web UI never refresh it at their start. You can also refresh it yourself in the desktop app, the web UI and both consoles. |

### Email.yaml

| Setting | Type | Meaning |
|---|---|---|
| `enabled` (optional) | `true` or `false` | Whether emails are sent with `outputTo: Notifications`; `false` without it. `outputTo: Email` always sends emails and doesn't look at it. |
| `smtpServer` | text | Your email provider's SMTP server. |
| `smtpPort` | whole number | Its port, usually 587. |
| `smtpUsername` | text | The user name to sign in with. |
| `smtpPassword` | text | The password as plain text. Leave it `''` when the password comes from a file or the variable. |
| `smtpPasswordFile` (optional) | text | The full path of a file that holds only the SMTP password. When it is set, `smtpPassword` is not used. Without it, the environment variable `CAMPERTRON_EMAIL_PASSWORD` is used if it is set, else `smtpPassword`. |
| `sendToAddressList` | list of text | Who gets the emails. |
| `sendFromAddress` | text | The sender's address. |

### Ntfy.yaml (optional)

With `outputTo: Ntfy` ntfy notifications are the only notifications; with `outputTo: Email` they are sent besides the emails, and with `outputTo: Notifications` besides the other providers', while `enabled` is `true`.

| Setting | Type | Meaning |
|---|---|---|
| `enabled` | `true` or `false` | Whether ntfy notifications are sent. |
| `server` | text | The ntfy server's address only, such as `https://ntfy.sh`: `http` or `https`, a host and an optional port; no path, topic, user name or password. |
| `topic` | text | Letters, digits, `-` and `_`, up to 64 characters. Keep it private, like a password. |
| `tokenFile` (optional) | text | The full path of a file that holds an ntfy access token. Without it Campertron uses the environment variable `CAMPERTRON_NTFY_TOKEN`, else no token. There is no setting for the token itself. |
| `priority` (optional) | `Min`, `Low`, `Default`, `High` or `Max` | ntfy's priority 1 to 5; `Default` (3) without it. |
| `tags` (optional) | list of text | Each 1 to 64 letters, digits, `_`, `+` or `-`; an emoji short code such as `tent` shows as the emoji. Without tags: `tent`. |
| `timeoutSeconds` (optional) | whole number | How long one notification may take, the server's answer included: 1 to 120; 30 without it. |

### Pushover.yaml (optional)

Used only with `outputTo: Notifications` ([Pushover](../../docs/notifications.md#pushover)). Each of the two credentials needs one source: its file, its environment variable or its plain text, in that order; a source that is set up and can't be used is an error, never skipped. Both are 30 letters and digits.

| Setting | Type | Meaning |
|---|---|---|
| `enabled` | `true` or `false` | Whether Pushover notifications are sent. |
| `appTokenFile` (optional) | text | The full path of a file that holds only the API token of the application you registered at Pushover. Without it the environment variable `CAMPERTRON_PUSHOVER_TOKEN` is used if it is set, else `appToken`. |
| `userKeyFile` (optional) | text | The full path of a file that holds only your user key, or a group's key. Without it the environment variable `CAMPERTRON_PUSHOVER_USER` is used if it is set, else `userKey`. |
| `appToken` (optional) | text | The application's API token as plain text. Not used when `appTokenFile` or its variable is set. |
| `userKey` (optional) | text | The user key as plain text. Not used when `userKeyFile` or its variable is set. |

There is no setting for a priority, a sound, a device or a time limit. A search file can't be called `Pushover.yaml` if you want to use Pushover.

### OpenClaw.yaml (optional)

Used only with `outputTo: Notifications` ([OpenClaw](../../docs/notifications.md#openclaw)). The hook token needs one source: its file, its environment variable or its plain text, in that order; a source that is set up and can't be used is an error, never skipped.

| Setting | Type | Meaning |
|---|---|---|
| `enabled` | `true` or `false` | Whether notifications are sent to OpenClaw. |
| `server` | text | The gateway's address only, such as `http://127.0.0.1:18789`: `http` or `https`, a host and an optional port; no path, user name or password. |
| `mode` (optional) | `Agent` or `Wake` | `Agent` starts an agent run with the openings; `Wake` puts a short note into the agent's main session. `Agent` without it. |
| `tokenFile` (optional) | text | The full path of a file that holds only the hook token (`hooks.token` in OpenClaw). Without it the environment variable `CAMPERTRON_OPENCLAW_TOKEN` is used if it is set, else `token`. |
| `token` (optional) | text | The hook token as plain text. Not used when `tokenFile` or its variable is set. |
| `agentId` (optional) | text | The OpenClaw agent that gets the notifications; OpenClaw's default agent without it. |
| `hooksPath` (optional) | text | The same path as `hooks.path` in OpenClaw; `/hooks` without it. |
| `timeoutSeconds` (optional) | whole number | How long one notification may take: 1 to 120; 30 without it. OpenClaw may need 15 seconds, so below 20 there is a warning. |

### Webhook.yaml (optional)

Used only with `outputTo: Notifications` ([Webhook](../../docs/notifications.md#webhook)).

| Setting | Type | Meaning |
|---|---|---|
| `enabled` | `true` or `false` | Whether notifications are sent to the webhook. |
| `url` | text | The webhook's whole address: `http` or `https`, with its path and query; no user name or password. Treat it like a password if it holds a key. |
| `tokenFile` (optional) | text | The full path of a file that holds only a bearer token. Without it the environment variable `CAMPERTRON_WEBHOOK_TOKEN` is used if it is set, else `token`, else no token. |
| `token` (optional) | text | The bearer token as plain text. Not used when `tokenFile` or its variable is set. |
| `timeoutSeconds` (optional) | whole number | How long one notification may take: 1 to 120; 30 without it. |

A search file can't be called `OpenClaw.yaml` or `Webhook.yaml` if you want to use that provider.

### Web.yaml (optional)

The web UI's settings; web mode reads the file when it starts ([the web UI guide](../../docs/web-ui.md#webyaml)). It holds no secret and is never exported, imported or sent by Beam.

| Setting | Type | Meaning |
|---|---|---|
| `passwordProtection` (optional) | `true` or `false` | `true` (the default) asks for the web UI's password; `false` lets everyone who can reach the web UI use it. |
| `networkListening` (optional) | `true` or `false` | `true` (the default) listens on every network interface; `false` on this computer only. `--listen` on the command line decides first. In a container leave it `true` and publish the port on `127.0.0.1` instead. |
| `allowedHosts` (optional) | list of text | Host names the web UI answers to besides IP addresses, `localhost` and the computer's own name, such as the name a reverse proxy serves it under; no port, scheme or wildcard. |
| `trustedProxies` (optional) | list of text | The IP addresses or networks (such as `172.18.0.0/16`) of reverse proxies whose forwarded headers the web UI reads; without one no forwarded header is read. |

### Search files (any other name ending in .yaml)

| Setting | Type | Meaning |
|---|---|---|
| `displayName` | text | The search's name in the results. |
| `autoRun` | `true` or `false` | `true`: Enabled, so the Monitoring checks it and the classic console's Search runs it. `false`: Not enabled; Results runs it when you select it. |
| `campgroundID` | text | The campground's ID, as **Campgrounds** shows it. A search without one is skipped. |
| `totalHumans` | whole number | How many people the campsite must allow. |
| `searchBy` | `DaysOut`, `MonthsOut`, `SpecificDates`, `Until` or `StartEndDate` | Which dates the search looks at ([Searches](../../docs/searches.md#dates-and-people)). |
| `searchValue` | whole number | For `DaysOut` and `MonthsOut`: how many days or months from today. |
| `searchValueDates` | list of dates | For `SpecificDates`, `Until` and `StartEndDate`. Write each date as `yyyy-MM-dd`, for example `2026-11-20`: written that way a date is the same day on every computer. A date in another spelling, such as `11/20/2026` or `11/5/2026`, is read with your computer's regional settings and so differently from country to country. A time of day in a date is not used. |
| `showMonday` to `showSunday` | `true` or `false` | Openings are shown only on the days set to `true`. |
| `filterMatching` | `Exact` or `Contains` | How the include and exclude lists match. `Exact`: a value must equal the campsite's value. `Contains`: an equipment or attribute value matches when it contains the campsite's (so `RV/MOTORHOME` matches a campsite that permits `RV`), and a campsite type matches when it contains the value (so `GROUP` matches `GROUP STANDARD NONELECTRIC`). A search file without `filterMatching` uses `Contains`; a new search is written with `Exact`. |
| `includeEquipment`, `excludeEquipment` | list of text | Equipment names as the campground data writes them, such as `Tent` or `RV`. |
| `includeSites`, `excludeSites` | list of text | Campsite names, such as `A012`, always matched exactly. |
| `includeAttributes`, `excludeAttributes` | list of text | Attributes written `Name:Value`, such as `Shade:Yes`. |
| `includeCampsiteType`, `excludeCampsiteType` | list of text | Campsite types, such as `STANDARD NONELECTRIC`. |
| `consecutiveDays` | whole number | Consecutive nights. `1` shows single nights; `2` or more shows only consecutive stays of at least that many nights ([Searches](../../docs/searches.md#consecutive-stays)). A file without it, or with a number below `1`, is searched as `1`. |
| `stayAtOneCampsite` (optional) | `true` or `false` | Stay at one campsite without moving. `true` shows only stays where one campsite is open every night. `false`, or a file without the key, shows stays that may require changing campsites between nights. It applies when `consecutiveDays` is 2 or more. |

An include list keeps a campsite when any of its values matches; an exclude list leaves a campsite out when any of its values matches. An empty or missing list does not filter. Case, spaces and punctuation count.
