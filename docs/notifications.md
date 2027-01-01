# Notifications and monitoring

The Monitoring checks your enabled searches every minute and tells you about new openings by email, as an [ntfy](https://ntfy.sh) or Pushover push notification, or with several of them. This page explains where it runs, how it is set up, where passwords and tokens come from, and when you are told about an opening again. The [guided setup](getting-started.md#guided-setup) sets up email or ntfy step by step.

## Choose where results go

`outputTo` in `General.yaml` (**Output** under **Settings** > **General.yaml**) decides:

| `outputTo` | What happens |
|---|---|
| `Console` (default) | No monitoring. The classic console's **Search** shows results in the terminal. |
| `HtmlFile` | No monitoring. The classic console's **Search** opens the results as a web page. |
| `Email` | Monitoring: one email for each search with new openings, and ntfy notifications too while `Ntfy.yaml` has `enabled: true`. |
| `Ntfy` | Monitoring with ntfy notifications only; `Email.yaml` isn't used. |
| `Notifications` | Monitoring with every provider you turned on, and no other ([Several providers](#several-providers)). |

For example:

```yaml
outputTo: Email
refreshRidbDataDayInterval: 30
lastRidbDataRefresh: 2026-11-01T00:00:00Z
autoRefresh: false
```

Campertron never saves `outputTo: Email`, `Ntfy` or `Notifications` in a form before what it needs is ready: the settings of the providers it uses, and at least one search that is **Enabled (`autoRun`)** with a campground.

### Several providers

With `outputTo: Notifications`, each provider's own file turns it on:

| Provider | `outputTo: Notifications` | `outputTo: Email` | `outputTo: Ntfy` |
|---|---|---|---|
| Email | sends with `enabled: true` in `Email.yaml` | always sends, whatever `enabled` says | not used |
| ntfy | sends with `enabled: true` in `Ntfy.yaml` | sends too, with `enabled: true` in `Ntfy.yaml` | always sends; `Ntfy.yaml` needs `enabled: true` |
| Pushover | sends with `enabled: true` in `Pushover.yaml` | not used | not used |

- **Nothing turns itself on.** A complete `Email.yaml` without `enabled: true` sends no email with `outputTo: Notifications`, and `Pushover.yaml` alone changes nothing. While no provider is on, the Monitoring refuses to start, and the forms don't save that Output.
- **`Email` and `Ntfy` mean what they always did.** You need `Notifications` only for Pushover, or to turn each provider on and off by itself.
- **The providers don't depend on each other.** Each one that is on sends, also when another one fails. An opening counts as notified once one of them delivered it, so the one that failed doesn't send it later.

## Where the Monitoring runs

| Interface | It starts | It ends |
|---|---|---|
| `CampertronConsole --monitor`, the classic console (`--classic`, or `CampertronConsole` without a terminal), with `outputTo: Email`, `Ntfy` or `Notifications` | at once, without the menu | when you press Ctrl+C or its service stops, or after a problem it can't go on from |
| Docker, with `--monitor` (or without an argument) | when the container starts | when the container stops, or after a problem it can't go on from |
| Web UI (web mode) | by itself whenever web mode starts with `outputTo: Email`, `Ntfy` or `Notifications`, and with **Start** on the **Monitoring** page | with **Stop**, or when web mode stops; it goes on when you sign out or close the page |
| Desktop app | only when you choose **Start** on **Monitoring** > **Status** | with **Stop**, or when you close the app, which asks first |
| Interactive console | only when you choose **Start** under **Monitoring** and answer `y` | with **Stop**, or when the console ends; **Exit** asks first |

The web UI the desktop app runs shows and controls the desktop app's Monitoring, and never starts or stops it. The desktop app and the interactive console never start the Monitoring by themselves, so for monitoring around the clock use web mode, the classic console or the container.

- **Each start reads the settings, the passwords and tokens and the search files once.** Restart the Monitoring after you change a search or a setting (**Restart** does both steps).
- **It refuses to start**, with one error that says what to fix, when there is no enabled search with a campground, no provider is turned on for `outputTo: Notifications`, the settings of a provider it uses are incomplete or can't be used, or a password or token source can't be read. A provider that is on is never left out quietly.
- **Only one Campertron can monitor a settings folder at a time**, so you never get every notification twice: a second one on the same folder refuses to start its monitoring. Results isn't affected.
- **If a notification can't be sent, the Monitoring goes on.** So nothing stops to get your attention: a container whose email server or provider fails keeps running and looks healthy. Only its log and the **Monitoring** view say what is wrong. Campertron writes a warning at once, again at most every hour while it lasts, and one line when it works again. If you must not miss an opening, turn on a second provider.
- **It tries again by itself,** after 1, 2 and 5 minutes, then every 15 minutes. An opening that nobody could deliver is sent once a provider works again, if it is still free then. After a long outage that can be up to 15 minutes late, and what another provider delivered in the meantime isn't sent again. When a provider was only too slow to answer, the same notification can reach you twice.
- **A wrong password or token isn't corrected by waiting.** Campertron reads the settings when the Monitoring starts: fix them, then choose **Restart** or start the console or container again. A provider whose settings or password file can't be used still stops a start with an error, also after a restart.
- **An ntfy or Pushover server that doesn't answer can't hold a notification for long.** Campertron gives up after a time limit for the whole exchange, the server's answer included: for ntfy `timeoutSeconds` (30 seconds without it), for Pushover always 30 seconds. That counts as a failed notification.
- **Stop waits for a notification that is being sent:** a check that is sending finishes and records what it sent; a check that is still searching ends and sends nothing.
- **When recreation.gov limits the requests**, the Monitoring says so, waits 15 minutes and checks again. **Restart** and searches in **Results** wait for the same time.

Every interface shows the same status: whether it runs, why it stopped, the last and the next check, and the last check's new openings with their booking links. It also shows warnings: a start's notes about a search's dates (for example a written date that is no date and is ignored), a notice while a request to recreation.gov is tried again during a check, and a warning when a record in `Camp.History` could not be removed, so its opening is not notified again until a later check removes it.

## Repeat notifications

The Monitoring records each campsite and night it has told you about in the folder `Camp.History` in the settings folder:

- An opening is reported once and not again while it stays available, also after a restart.
- Once a completed check has seen that night booked or otherwise unavailable, Campertron forgets it, so you are notified again if it opens up again, for example after another cancellation.
- A night that was booked and freed again between two checks, or whose month wasn't checked, looks continuously available and isn't reported again. Only a status of exactly `Available` counts, and Campertron doesn't count how many places are left at a site several groups can book.
- A consecutive stay is reported whole when any of its openings is new, and not again once you were told about every one of them.
- An opening is recorded only after a notification about it was delivered.

A check asks recreation.gov for each campground's month at most three times. A month without a usable answer is left out of that check and asked for again at the next one; the check still notifies what it found in the months it checked, and its status line says how many months were not checked ([Troubleshooting](troubleshooting.md#monitoring-and-notifications)).

To be told about everything that is open now, stop the Monitoring and delete the `Camp.History` folder.

## Email

`Email.yaml` holds your email provider's SMTP settings; the connection is always encrypted, and many providers require an app password instead of your normal one:

```yaml
smtpServer: smtp.example.com
smtpPort: 587
smtpUsername: you@example.com
smtpPassword: your-password-or-app-password
sendToAddressList:
- you@example.com
sendFromAddress: you@example.com
```

`enabled: true` in `Email.yaml` (**Enabled: send new openings by email with Output Notifications**) turns email on for `outputTo: Notifications`, and only there. You can leave it out: `outputTo: Email` sends emails with and without it.

Each email shows one search's openings grouped by date, or by stay for consecutive nights, with booking links, and includes a plain-text version. When there are too many to show in one email, it gives a summary and attaches the full results as an HTML file.

### The email password

Campertron takes the SMTP password from the first of these you set up. If it can't use that one, the Monitoring doesn't start and says why, instead of trying the next:

1. **A password file** named by `smtpPasswordFile` (recommended; for example a Docker secret). The whole file is the password.
2. **The environment variable `CAMPERTRON_EMAIL_PASSWORD`**, where the Monitoring runs.
3. **`smtpPassword`** in `Email.yaml`, as plain text.

```yaml
smtpServer: smtp.example.com
smtpPort: 587
smtpUsername: you@example.com
smtpPassword: ''
smtpPasswordFile: /run/secrets/smtp_password
sendToAddressList:
- you@example.com
sendFromAddress: you@example.com
```

Write the file's full path, and let only the user that runs Campertron read it (for example `chmod 600`). [The notification examples](../examples/notifications/README.md#the-secret-files) show how to create it without leaving the password in your shell history. Anyone who can inspect the process or the container can read an environment variable, so prefer the file. Campertron reads the password when the Monitoring starts, never shows or logs it, and doesn't encrypt it.

The desktop app, the web UI and the interactive console say whether `CAMPERTRON_EMAIL_PASSWORD` is set where they run, yes or no, never its value.

## ntfy

[ntfy](https://ntfy.sh) shows push notifications on your phone or computer: Campertron publishes to a *topic* on an ntfy server, and the ntfy app, subscribed to that topic, shows them. Use the public server `https://ntfy.sh` or your own. Set it up under **Settings** > **Ntfy.yaml**, or create `Ntfy.yaml` in the settings folder:

```yaml
enabled: true
server: https://ntfy.sh
topic: campertron-<random>
```

- **Keep the topic secret.** On a server without access control, such as `ntfy.sh` without an account, anyone who knows the topic can read your notifications and send to it. **Generate a random topic** gives you a long random one; Campertron refuses the placeholder `campertron-<random>`. Subscribe to the new topic in the ntfy app after you save it.
- **Use `https://`.** With `http://`, the topic, the token and every message cross the network unencrypted; Campertron accepts it for a network you trust, with a warning.
- **An access token**, for a server or topic that needs one, comes from a file named by `tokenFile` or from the environment variable `CAMPERTRON_NTFY_TOKEN`, never from `Ntfy.yaml` itself. A user name and password aren't supported.
- **Optional settings** (`priority`, `tags`, `timeoutSeconds`) are in the [settings reference](../examples/0.1/README.md).

Each check sends one notification for each search with new openings; tapping it opens the campground on recreation.gov. The public `ntfy.sh` keeps messages for some hours and, to reach Android phones, passes them through Google's Firebase service ([ntfy's FAQ](https://docs.ntfy.sh/faq/)).

## Pushover

Pushover (`pushover.net`) shows push notifications in its own app on your phone or computer. It is used only with `outputTo: Notifications`, and it needs two credentials of your own:

- the **application token**: the API token of an application you register at Pushover for yourself (Campertron brings none);
- the **user key** that Pushover shows on its dashboard, or a group's key.

Set it up under **Settings** > **Pushover.yaml** in the desktop app or the web UI, under **Notifications** > **Pushover** in the interactive console, or create `Pushover.yaml` in the settings folder:

```yaml
enabled: true
appTokenFile: /run/secrets/pushover_token
userKeyFile: /run/secrets/pushover_user
```

Then choose **Output** > **Notifications** in `General.yaml`.

Each check sends one notification for each search with new openings, with Pushover's normal priority and a link to the campground on recreation.gov. When there are too many dates for one message, it says how many more there are. Pushover limits how many messages you can send in a month; while it takes no more, Campertron says so and keeps trying.

### The application token and the user key

Campertron takes each of the two from the first of these you set up for it. If it can't use that one, the Monitoring doesn't start and says why, instead of trying the next:

1. **A file** named by `appTokenFile` or `userKeyFile` (recommended; for example a Docker secret). The whole file is the credential.
2. **The environment variable** `CAMPERTRON_PUSHOVER_TOKEN` or `CAMPERTRON_PUSHOVER_USER`, where the Monitoring runs.
3. **`appToken` or `userKey`** in `Pushover.yaml`, as plain text.

**A saved credential is never shown again**, in any interface. The forms say only whether one is stored in `Pushover.yaml`, and whether each variable is set where they run, yes or no. Type a new one to replace it, leave the box empty to keep it, or choose **Remove the application token** or **Remove the user key**. Each takes effect when you save, and the backup `Pushover.yaml.bak` doesn't keep the old one.

### A search file named Pushover.yaml

`Pushover.yaml` is the name of Pushover's settings. If one of your searches already has that name, it stays a search and works as before, but Pushover can't be set up, and the search can't be exported or sent by Beam, until you rename the file. A settings package made by an older Campertron with such a search in it can't be imported at all: rename the search where the package was made, then export it again ([Export, Import and Beam](transfer.md#which-campertron-can-read-a-package)).

## Test email and test notification

**Send a test email** and **Send a test notification** (for ntfy and for Pushover), in the settings forms of the desktop app, the web UI and the interactive console, send one message with the **saved** settings and say whether the server accepted it. The guided setup has them for email and ntfy. They read the password, token or key only for that message, work whatever `outputTo` and `enabled` say, and record and change nothing.

A test shows whether *that* program can reach the server: the desktop app on your laptop may see other files and variables than a container on your server. Test where the Monitoring will run.

## If an older Campertron uses the same settings

A Campertron that doesn't know `outputTo: Notifications`, `enabled` in `Email.yaml` or Pushover's settings can't read them. It reports an error instead of searching or sending anything, and leaves these files as they are. Before you let such a Campertron use the settings folder:

1. Set `outputTo` in `General.yaml` to `Email`, `Ntfy`, `Console` or `HtmlFile`.
2. Take the `enabled` line out of `Email.yaml`.
3. Move `Pushover.yaml` to another folder.

Its error may suggest that you delete `General.yaml`. Don't: you would lose your settings.

## Ready-made settings

[examples/notifications](../examples/notifications/README.md) has a settings folder for each way to be notified, with placeholders only, and a Docker Compose file with read-only secrets.
