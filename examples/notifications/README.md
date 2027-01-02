## Notification examples

Ready-made settings for the unattended monitoring (`outputTo: Email`, `Ntfy` or `Notifications`), one folder for each way to be notified. [Notifications and monitoring](../../docs/notifications.md) explains each setting: [Choose where results go](../../docs/notifications.md#choose-where-results-go), [The email password](../../docs/notifications.md#the-email-password), [ntfy](../../docs/notifications.md#ntfy) [Pushover](../../docs/notifications.md#pushover), [OpenClaw](../../docs/notifications.md#openclaw) and [Webhook](../../docs/notifications.md#webhook).

| Folder | How you are notified | Files |
|---|---|---|
| [email](email) | email; the SMTP password as plain text in `Email.yaml` | `General.yaml`, `Email.yaml` |
| [email-password-file](email-password-file) | email; the SMTP password in a file that `smtpPasswordFile` names | `General.yaml`, `Email.yaml` |
| [email-password-variable](email-password-variable) | email; the SMTP password in the environment variable `CAMPERTRON_EMAIL_PASSWORD` | `General.yaml`, `Email.yaml` |
| [ntfy](ntfy) | ntfy only, without an access token | `General.yaml`, `Ntfy.yaml` |
| [ntfy-token-file](ntfy-token-file) | ntfy only, with an access token in a file that `tokenFile` names | `General.yaml`, `Ntfy.yaml` |
| [email-and-ntfy](email-and-ntfy) | email and ntfy; the password and the token in files | `General.yaml`, `Email.yaml`, `Ntfy.yaml` |
| [pushover](pushover) | Pushover only; the application token and the user key in files | `General.yaml`, `Pushover.yaml` |
| [email-ntfy-and-pushover](email-ntfy-and-pushover) | email, ntfy and Pushover, each turned on in its own file; every secret in a file | `General.yaml`, `Email.yaml`, `Ntfy.yaml`, `Pushover.yaml` |
| [openclaw](openclaw) | your OpenClaw agent only; the hook token in a file | `General.yaml`, `OpenClaw.yaml` |
| [webhook](webhook) | a webhook only, without a token | `General.yaml`, `Webhook.yaml` |
| [docker](docker) | the container with the secrets as read-only Docker Compose secrets | `compose.yaml` |

The two folders with Pushover need Campertron 0.7.1 or newer, and `openclaw` and `webhook` 0.7.2 or newer: an older one stops with an error when it finds them.

To use one, copy its files into your settings folder (see [The settings folder](../../docs/getting-started.md#the-settings-folder)), next to your search files, and replace every placeholder:

- `smtp.example.com`, `you@example.com` and `your-app-password`: your email provider's settings. With a password file or the variable, leave `smtpPassword: ''`.
- `campertron-<random>`: your own topic, for example `campertron-` followed by the output of `openssl rand -hex 12`. Campertron refuses the placeholder, so a copied example never publishes to a topic others can read. On a server without access control, anyone who knows the topic can read your notifications.
- `https://ntfy.example.net`: your own ntfy server's address, or `https://ntfy.sh`.
- `http://openclaw.example.net:18789`: your OpenClaw gateway's address.
- `https://automation.example.net/webhook/campsites`: your webhook's own address.
- `<version>` in `compose.yaml`: the image's version, such as `0.6.1`.

The Pushover examples hold nothing to replace but the paths of the two files. You need an application you registered at Pushover for yourself, and your user key; Campertron brings none.

The desktop app, the web UI and the interactive console can also create and edit these files for you in their settings forms, with the same settings, including the paths of the secrets' files, and `General.yaml`, `Email.yaml` and `Ntfy.yaml` in their guided setup too. They read a secret's file or variable only when you choose **Send a test email** or **Send a test notification**, for that one message, and never show or store what they read.

At least one search must be enabled (`autoRun: true`) and have a campground: otherwise the monitoring stops right after it starts with an error and exit code 1. Campertron reads these files and the secrets' files once, when it starts; restart it after you change them. With `outputTo: Ntfy` or `Notifications` Campertron still creates an empty `Email.yaml` when there is none; it doesn't use it.

### The secret files

`/run/secrets/smtp_password`, `/run/secrets/ntfy_token`, `/run/secrets/pushover_token`, `/run/secrets/pushover_user`, `/run/secrets/openclaw_token` and `/run/secrets/webhook_token` are where Docker mounts a secret in the container. Outside a container, write the full path of your own file, such as `/home/you/campertron-secrets/smtp_password`, or on Windows `C:\Users\you\campertron-smtp.txt`; a relative path is refused. A file holds only the password, the token or the key: one line break at its end is allowed, nothing else is removed, and it can be at most 4,096 bytes. Create the ones you need without leaving the secret in your shell history (bash):

```sh
mkdir -p -m 700 ~/campertron-secrets
umask 077
IFS= read -rs -p "SMTP password: " PW && printf '%s' "$PW" > ~/campertron-secrets/smtp_password && unset PW
IFS= read -rs -p "ntfy token: " TK && printf '%s' "$TK" > ~/campertron-secrets/ntfy_token && unset TK
IFS= read -rs -p "Pushover application token: " PT && printf '%s' "$PT" > ~/campertron-secrets/pushover_token && unset PT
IFS= read -rs -p "Pushover user key: " PU && printf '%s' "$PU" > ~/campertron-secrets/pushover_user && unset PU
IFS= read -rs -p "OpenClaw hook token: " OT && printf '%s' "$OT" > ~/campertron-secrets/openclaw_token && unset OT
IFS= read -rs -p "Webhook token: " WT && printf '%s' "$WT" > ~/campertron-secrets/webhook_token && unset WT
```

Let only the user that runs Campertron read them. The container runs as user ID 1654, so for Docker make them readable for that user, for example `setfacl -m u:1654:r ~/campertron-secrets/*` (or `sudo chown 1654` on each file).

### Docker with read-only secret mounts

With `docker run`, mount each file read-only at the path the settings name:

```sh
docker run -d --name campertron --restart on-failure:3 \
  --volume ~/campertron/config:/config \
  --volume ~/campertron/cache:/cache \
  --volume ~/campertron-secrets/smtp_password:/run/secrets/smtp_password:ro \
  --volume ~/campertron-secrets/ntfy_token:/run/secrets/ntfy_token:ro \
  ghcr.io/shaunanthonyhathaway/campertronconsole:<version> --monitor
```

For Pushover, mount `pushover_token` and `pushover_user` the same way, for OpenClaw `openclaw_token` and for a webhook that needs a token `webhook_token`. With Docker Compose, [docker/compose.yaml](docker/compose.yaml) does the same with Compose secrets, those four commented out; Docker Swarm is not needed. Start it with `docker compose -f compose.yaml up -d` and read its log with `docker compose -f compose.yaml logs -f`: if Campertron stops right after it starts, the log says which setting or file to fix.

### Environment variables instead of files

Without `smtpPasswordFile`, Campertron takes the SMTP password from `CAMPERTRON_EMAIL_PASSWORD` if it is set, and without `tokenFile` the ntfy token from `CAMPERTRON_NTFY_TOKEN`. Without `appTokenFile` it takes Pushover's application token from `CAMPERTRON_PUSHOVER_TOKEN`, and without `userKeyFile` the user key from `CAMPERTRON_PUSHOVER_USER`. Without `tokenFile` in their own files, OpenClaw's hook token comes from `CAMPERTRON_OPENCLAW_TOKEN` and the webhook's token from `CAMPERTRON_WEBHOOK_TOKEN`. For a container, `--env CAMPERTRON_EMAIL_PASSWORD`, for example, passes the variable from your shell without writing its value on the command line. Anyone who can inspect the process or the container, for example with `docker inspect`, can read a variable, so prefer the files.

A source you set up that can't be used (a missing or empty file, a variable set but empty) stops Campertron right after it starts; it never falls back to another source or publishes without the token.
