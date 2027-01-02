# Security and privacy

What Campertron keeps, shows and sends, what protects it, and what it doesn't protect. Campertron is made for one person or household on computers and a network they trust.

## What Campertron contacts

- **recreation.gov**, for availability and, when you refresh it or an automatic refresh is due (`autoRefresh`), the campground data.
- **Your email provider's SMTP server**, **your ntfy server**, **Pushover** (`api.pushover.net`), **your OpenClaw gateway** and **your webhook's address**, each only if you set it up, for the Monitoring's notifications and the tests you send. A notification names your search, the campsites and their dates, so the service that delivers it can read them.
- **Another Campertron**, only when you send by Beam to an address you typed.

There is no account, no telemetry and no update check. The web UI loads nothing from another site.

## The settings folder

Everything Campertron knows is in the [settings folder](getting-started.md#the-settings-folder), protected only by the folder's permissions:

- Your searches, `Camp.History` and the cache say where and when you want to camp.
- `Email.yaml` can hold the SMTP password in plain text, `Pushover.yaml` can hold your application token and user key in plain text, `OpenClaw.yaml` and `Webhook.yaml` can hold a token in plain text, `Ntfy.yaml` holds the ntfy topic, and `Webhook.yaml` the webhook's address, which often holds a key.
- Nothing is encrypted at rest except a settings package that carries a secret.

Keep the folder readable by your own user account only. The container guide's simplest recipe (`chmod a+rwX`) makes it readable for every user of the computer; on a shared computer use the narrower one ([Docker](docker.md#the-folders)).

## Secrets

| Secret | Where it is kept | Where it is shown |
|---|---|---|
| SMTP password | a file you name (`smtpPasswordFile`), the variable `CAMPERTRON_EMAIL_PASSWORD`, or `Email.yaml` in plain text | masked in the desktop app until you choose **Show password**; never in the web UI or a console |
| ntfy access token | a file you name (`tokenFile`) or the variable `CAMPERTRON_NTFY_TOKEN` | never |
| ntfy topic | `Ntfy.yaml` | in the `Ntfy.yaml` forms; in the interactive console only when you ask |
| Pushover application token | a file you name (`appTokenFile`), the variable `CAMPERTRON_PUSHOVER_TOKEN`, or `Pushover.yaml` in plain text | never |
| Pushover user key | a file you name (`userKeyFile`), the variable `CAMPERTRON_PUSHOVER_USER`, or `Pushover.yaml` in plain text | never |
| OpenClaw hook token | a file you name (`tokenFile`), the variable `CAMPERTRON_OPENCLAW_TOKEN`, or `OpenClaw.yaml` in plain text | never |
| Webhook token | a file you name (`tokenFile`), the variable `CAMPERTRON_WEBHOOK_TOKEN`, or `Webhook.yaml` in plain text | never |
| Webhook address | `Webhook.yaml`, in plain text | in its own box; in the interactive console only when you ask |
| Web UI password | `Web.password`, as a protected hash | never |
| Web UI setup code | memory | once, in web mode's output (from the desktop app, on its **Web interface** card), while no password is set |
| A settings package's passphrase | nowhere | never; masked as you type |
| Beam pairing code | the receiver's memory, until a sender pairs or the receiver stops | on the receiver's screen while it waits for a sender |

- **Prefer a file to plain text in a settings file,** and a file to an environment variable: anyone who can inspect the process or the container can read a variable.
- **A save keeps a backup** of the previous file as `<name>.yaml.bak`. When a save replaces or removes a plain-text password, the ntfy topic, one of Pushover's credentials, an OpenClaw or webhook token or the webhook's address, the backup is written without it. Backups made by versions before 0.3.0 can still hold an old password or topic: delete them if you changed one.
- **An imported password, token or user key** is written to a new file only your user account can read, never into the settings file itself. An import that changes where email, ntfy, OpenClaw or the webhook sends names the new server first, and says when this computer's own password, token or topic would go there ([Import](transfer.md#import)).
- **OpenClaw's hook token lets whoever has it start agent runs.** Use one for nothing else, and an agent with few tools ([The hook token](notifications.md#the-hook-token)).
- **Campertron never sends to a link-local address** (where cloud computers offer their own credentials) for OpenClaw or the webhook. Through a proxy it can see that only when the address itself is written so.
- **Campertron's output never contains** a password, a token, a user key, a topic or a pairing code that was typed. A message about a failed save names the file, not its folder, and never repeats the operating system's own text.
- **Deleting a file doesn't erase it from the disk,** and Campertron doesn't clear a secret from memory or from the clipboard. If a secret may have leaked, change it at its provider.

## The web UI

- **HTTP only.** The password, the session and every page cross your network unencrypted. Use it on a network you trust or behind a reverse proxy you run that serves HTTPS ([the web UI guide](web-ui.md#https-through-a-reverse-proxy)); never forward a router's port to it.
- **One password, no user accounts.** Everyone who signs in can change every setting and sees the same Monitoring.
- **Password protection is on by default.** Turning it off while the web UI listens on the network asks you to confirm once, and web mode's first line then says that no password is required. In the container, web mode is off unless you add `--web`.
- **The desktop app's web interface listens on this computer only** unless you choose **Local network** and one address of this computer, for one start; it never listens on every address, and nothing of the choice is saved. With the password off, each start on the local network asks you to confirm first. Campertron changes no firewall rule.
- It refuses requests under names it doesn't know, accepts changes only from its own pages, limits repeated requests and shows no path of the computer it runs on.

## Settings packages and Beam

- **A package without a secret is not encrypted** and can be read and changed by whoever has it. A package with a secret is encrypted with your passphrase; choose a long one and tell it to the receiver another way than the file.
- **An import always shows its preview first** and changes nothing before you confirm. Read the preview of a package you didn't make yourself: its search files decide what your Monitoring checks.
- **A Beam receiver is open for one transfer, for at most 10 minutes,** on this computer only unless you choose one of its network addresses. On a network address, every device that can reach it can try to pair; five wrong tries close it. The pairing code is the protection: give it only to the person who sends.
- **Beam never changes a firewall, a router or a container, and never looks for other computers.** A sender goes only to the address and port you typed from the receiving Campertron's screen (or, for one on this computer, its port), and nothing about a receiver is remembered. A sender can't make a receiver import.
- **In a container, a Beam receiver listens on the container's port 8791 on every address of the container,** because only a published port can reach it; outside a container Campertron never listens that way for Beam. Who can reach it is decided by how you publish that port. Keep it on your trusted home network, and never forward it from your router. Nothing listens on it unless a receiver is on ([Docker](docker.md#beam-in-a-container)).
- **A copied pairing code stays on the clipboard** until something replaces it. It works once.

## What is not protected

- Another user of your computer who can read your settings folder, your process or your clipboard.
- Someone who can watch a network the web UI is used on without HTTPS.
- A crash or power cut during an import: each file stays complete, old or new, but the set isn't repaired by itself.
- The programs aren't code-signed, so your operating system can't confirm who made them; [verify your download](platforms.md#verify-your-download) instead.

## Reporting a problem

Please report a security problem through [GitHub Issues](https://github.com/ShaunAnthonyHathaway/Campertron/issues) without including a password, a token, a user key, a topic or your settings folder's contents.
