# Notifications and monitoring

The Monitoring checks your enabled searches every minute and tells you about new openings by email, as an [ntfy](https://ntfy.sh) push notification, or both. This page explains where it runs, how it is set up, where the email password and the ntfy token come from, and when you are told about an opening again. The [guided setup](getting-started.md#guided-setup) fills in everything here step by step.

## Choose where results go

`outputTo` in `General.yaml` (**Settings** > **General.yaml**) decides:

| `outputTo` | What happens |
|---|---|
| `Console` (default) | No monitoring. The classic console's **Search** shows results in the terminal. |
| `HtmlFile` | No monitoring. The classic console's **Search** opens the results as a web page. |
| `Email` | Monitoring: one email for each search with new openings, and ntfy notifications too while `Ntfy.yaml` has `enabled: true`. |
| `Ntfy` | Monitoring with ntfy notifications only; `Email.yaml` isn't used. |

For example:

```yaml
outputTo: Email
refreshRidbDataDayInterval: 30
lastRidbDataRefresh: 2026-11-01T00:00:00Z
autoRefresh: false
```

Campertron never saves `outputTo: Email` or `Ntfy` in a form before `Email.yaml` (or `Ntfy.yaml`) is ready and at least one search is **Enabled (`autoRun`)** with a campground.

## Where the Monitoring runs

| Interface | It starts | It ends |
|---|---|---|
| `CampertronConsole --monitor`, the classic console (`--classic`, or `CampertronConsole` without a terminal), with `outputTo: Email` or `Ntfy` | at once, without the menu | when you press Ctrl+C, its service stops, or a problem stops it |
| Docker, with `--monitor` (or without an argument) | when the container starts | when the container stops or a problem stops it |
| Web UI (web mode) | by itself whenever web mode starts with `outputTo: Email` or `Ntfy`, and with **Start** on the **Monitoring** page | with **Stop**, or when web mode stops; it goes on when you sign out or close the page |
| Desktop app | only when you choose **Start** on **Monitoring** > **Status** | with **Stop**, or when you close the app, which asks first |
| Interactive console | only when you choose **Start** under **Monitoring** and answer `y` | with **Stop**, or when the console ends; **Exit** asks first |

The web UI the desktop app runs shows and controls the desktop app's Monitoring, and never starts or stops it. The desktop app and the interactive console never start the Monitoring by themselves, so for monitoring around the clock use web mode, the classic console or the container.

- **Each start reads the settings, the password or token and the search files once.** Restart the Monitoring after you change a search or a setting (**Restart** does both steps).
- **It refuses to start**, with one error that says what to fix, when there is no enabled search with a campground, `Email.yaml` is incomplete, `Ntfy.yaml` can't be used, or a password or token source can't be read.
- **Only one Campertron can monitor a settings folder at a time**, so you never get every notification twice: a second one on the same folder refuses to start its monitoring. Results isn't affected.
- **If a notification can't be sent, the Monitoring stops** after that check with an error that says why, and the openings it couldn't deliver are reported again at the next start. The console exits with code 1, so a service or container set to restart on failure starts it again; the other interfaces show the error and wait for **Start**.
- **When recreation.gov limits the requests**, the Monitoring stops, sends nothing for that check and says so; **Start** and **Restart** wait five minutes. The classic console waits five minutes and exits with code 1.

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

Each email shows one search's openings grouped by date, or by stay for consecutive nights, with booking links, and includes a plain-text version. When there are too many to show in one email, it gives a summary and attaches the full results as an HTML file.

### The email password

Campertron takes the SMTP password from the first of these you set up. If it can't use that one, the Monitoring stops with an error instead of trying the next:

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

## Pushover and several providers at once

> **Not in a published version yet.** This section describes what the next version brings. The published versions know only email and ntfy and refuse `outputTo: Notifications`.

`outputTo: Notifications` (**Output** > **Notifications**) sends new openings with every provider you turned on, and with no other:

| Provider | Turned on by | With `outputTo: Email` | With `outputTo: Ntfy` |
|---|---|---|---|
| Email | `enabled: true` in `Email.yaml` | always sends, whatever `enabled` says | not used |
| ntfy | `enabled: true` in `Ntfy.yaml` | sends too while it is on | sends |
| Pushover | `enabled: true` in `Pushover.yaml` | not used | not used |

- **Nothing turns itself on.** A complete `Email.yaml` without `enabled: true` sends no email with `outputTo: Notifications`, and a `Pushover.yaml` alone changes nothing. While no provider is on, the Monitoring refuses to start, and a form doesn't save that Output.
- **The providers don't depend on each other.** An opening counts as delivered once one of them delivered it; when one fails, the Monitoring stops after that check and says which.

### Set up Pushover

Pushover (`pushover.net`) needs two credentials of your own: the API token of an application you register there, and your user key (or a group's key). Campertron brings none. Set them up in:

- the desktop app or the web UI: **Settings** > **Pushover.yaml**;
- the interactive console: **Notifications** > **Pushover**.

Or write `Pushover.yaml` in the settings folder:

```yaml
enabled: true
appTokenFile: /run/secrets/pushover_token
userKeyFile: /run/secrets/pushover_user
```

Each credential comes from the first of these you set up. If Campertron can't use that one, the Monitoring stops with an error instead of trying the next:

1. **A file** named by `appTokenFile` or `userKeyFile` (recommended; for example a Docker secret).
2. **The environment variable** `CAMPERTRON_PUSHOVER_TOKEN` or `CAMPERTRON_PUSHOVER_USER`, where the Monitoring runs.
3. **`appToken` or `userKey`** in `Pushover.yaml`, as plain text.

**A saved credential is never shown again.** The forms say only whether one is stored. Type a new one to replace it, leave the box empty to keep it, or choose **Remove the application token** or **Remove the user key**; each takes effect when you save, and the backup `Pushover.yaml.bak` doesn't keep the old one.

**Send a test notification** works as it does for ntfy: one message with the saved settings, when you ask for it.

### Known limitations

- **Export, Import and Beam** carry these settings only to a Campertron that has them too: an older one refuses them and changes nothing, and each screen says so before you export or send. The two credentials go along only if you choose them, encrypted; one that is set only as an environment variable never does.
- **The guided setup** sets up email or ntfy only.
- **A search file named `Pushover.yaml`** stays a search and works as before, but Pushover can't be set up until you rename it.
- Messages have Pushover's normal priority, and a message that fails isn't sent again by itself. Openings that no provider delivered are reported again at the next start.

## Test email and test notification

**Send a test email** and **Send a test notification**, in the settings forms and the guided setup of the desktop app, the web UI and the interactive console, send one message with the **saved** settings and say whether the server accepted it. They read the password or token only for that message, work whatever `outputTo` is, and record and change nothing.

A test shows whether *that* program can reach the server: the desktop app on your laptop may see other files and variables than a container on your server. Test where the Monitoring will run.

## Ready-made settings

[examples/notifications](../examples/notifications/README.md) has a settings folder for each way to be notified, with placeholders only, and a Docker Compose file with read-only secrets.
