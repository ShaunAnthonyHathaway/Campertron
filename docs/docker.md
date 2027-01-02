# Docker

The console is published on the [GitHub Container Registry](https://github.com/ShaunAnthonyHathaway/Campertron/pkgs/container/campertronconsole) as `ghcr.io/shaunanthonyhathaway/campertronconsole`, for `linux/amd64` and `linux/arm64`. In the commands below, replace `<version>` with a published version, such as `0.6.1`.

The container has two modes:

- **With `--monitor`** it monitors, as [`CampertronConsole --monitor`](console.md#unattended-monitoring) does with `outputTo: Email`, `Ntfy` or `Notifications`, with or without `-t`. With any other `outputTo` it stops with an error.
- **Without arguments** it monitors too: the [classic console](console.md#the-classic-console)'s start, which with any other `outputTo` stops with an error, since the console's menu isn't available in a container.
- **With `--web`** it runs the [web UI](web-ui.md), which also runs the Monitoring.

## The folders

The container needs two folders from your computer, and refuses to start without them:

- `/config`, the settings folder: your settings, searches, `Camp.History` and the campground data. Back it up. Everything Campertron remembers is here; the container itself keeps nothing.
- `/cache`, the cache: every search and every check of the Monitoring keep what they read about a campground here, and a refresh of the campground data downloads into it and needs about 1.15 GB free while it runs. It is used all the time, not only during a refresh.

A container you start yourself runs as user ID 1654 (the image's own user), so make the folders writable for it:

```sh
mkdir -p ~/campertron/config ~/campertron/cache
chmod -R a+rwX ~/campertron
```

`chmod a+rwX` lets every user of the computer read and write them, and the settings folder can hold your email password, Pushover credentials, ntfy topic, OpenClaw and webhook tokens and the webhook's address. On a computer you share, give only user ID 1654 access instead, for example `setfacl -R -m u:1654:rwX ~/campertron` (or `sudo chown -R 1654 ~/campertron`).

Another user works too, when both folders and everything already in them are writable for it: `--user 99:100`, for example, fits the folders Unraid creates ([Unraid](#unraid)). The two are not interchangeable. Folders written by one user are refused by the other, with one error at the start, until you change their owner.

A read-only root filesystem works only as far as `/config` and `/cache` stay writable: Campertron writes its settings, its history, its lock files and the campground data there. Give it a writable `/tmp` too, for example `--tmpfs /tmp`: without one the campground data is prepared without Campertron's index, because the database's temporary files need `/tmp`. Campertron goes on without the index; nothing is damaged. Running the container that way is not part of the automated tests.

## The web UI

```sh
docker run -d --name campertron \
  --volume ~/campertron/config:/config \
  --volume ~/campertron/cache:/cache \
  --publish 8790:8790 \
  ghcr.io/shaunanthonyhathaway/campertronconsole:<version> --web
```

Read the setup code with `docker logs campertron`, then open `http://<the computer's name or address>:8790/`. To keep the web UI to the computer Docker runs on, publish `127.0.0.1:8790:8790` instead. With Docker Compose ([examples/web/compose.yaml](../examples/web/compose.yaml); `docker compose up -d`, then `docker compose logs` for the code):

```yaml
services:
  campertron:
    image: ghcr.io/shaunanthonyhathaway/campertronconsole:<version>
    command: ["--web"]
    restart: on-failure:3
    ports:
      - "8790:8790"
    volumes:
      - ~/campertron/config:/config
      - ~/campertron/cache:/cache
    healthcheck:
      test: ["CMD", "dotnet", "CampertronConsole.dll", "--healthcheck"]
```

The health check shows only that the web UI answers, not whether the Monitoring runs. The image itself has no health check, because its default mode serves no web page.

The web UI speaks plain HTTP: keep it on a network you trust, or put a reverse proxy you run in front of it ([web UI guide](web-ui.md#https-through-a-reverse-proxy)). Leave `networkListening` in `Web.yaml` at `true` in a container and restrict the published port instead.

## The Monitoring without a web UI

Put `General.yaml` with `outputTo: Email`, `Ntfy` or `Notifications`, the files of the providers you use (`Email.yaml`, `Ntfy.yaml`, `Pushover.yaml`, `OpenClaw.yaml`, `Webhook.yaml`) and at least one enabled search in `~/campertron/config` (any interface can create them, and an [import](transfer.md) can bring them from another computer), then:

```sh
docker run -d --name campertron \
  --volume ~/campertron/config:/config \
  --volume ~/campertron/cache:/cache \
  ghcr.io/shaunanthonyhathaway/campertronconsole:<version> --monitor
```

With Docker Compose, give the same argument as `command: ["--monitor"]` ([an example with secrets](../examples/notifications/docker/compose.yaml)). `docker logs -f campertron` shows one line for every check and notification. If the container stops right after it starts, `docker logs campertron` says why. This mode has no health check.

Don't run this container and a web UI container on the same `/config` at the same time: only one of them can monitor it.

## Secrets and environment variables

- **Files (recommended):** mount the SMTP password file, the ntfy, OpenClaw or webhook token file, or the files of Pushover's application token and user key read-only, for example `--volume ~/campertron-secrets/smtp_password:/run/secrets/smtp_password:ro`, and write that path in `smtpPasswordFile` (or `tokenFile`, `appTokenFile` or `userKeyFile`). The file must be readable for user ID 1654. [examples/notifications](../examples/notifications/README.md#docker-with-read-only-secret-mounts) shows `docker run` and Docker Compose with them.
- **Variables:** `CAMPERTRON_EMAIL_PASSWORD`, `CAMPERTRON_NTFY_TOKEN`, `CAMPERTRON_PUSHOVER_TOKEN`, `CAMPERTRON_PUSHOVER_USER`, `CAMPERTRON_OPENCLAW_TOKEN` and `CAMPERTRON_WEBHOOK_TOKEN` are the only environment variables Campertron reads for its settings. Anyone who can run `docker inspect` can read them, so prefer the files.
- Don't put a password, token or key in a Compose file or on a command line.
- **A password, token or key imported inside the container** is written to a new file in `/config` and named by its path there. A Campertron that uses the same folder through another path, for example the desktop app on the host, doesn't find the file under that path.
- **In the container, `127.0.0.1` is the container itself.** For an OpenClaw gateway or a webhook on the same computer, enter that computer's address on your network in `OpenClaw.yaml` or `Webhook.yaml`; the program there must listen on that address ([OpenClaw](notifications.md#openclaw)).

## Ports

| Port | Used by | Published by default |
|---|---|---|
| 8790 | the web UI, with `--web` | no: you publish it (`--publish`) |
| 8791 | a Beam receiver, only while one is on | no: you publish it deliberately |

The image names both ports, which publishes neither. Nothing listens in the default Monitoring mode, and nothing listens on 8791 unless you started a receiver.

### Beam in a container

Sending by Beam from a container needs no port: choose **Another computer** and type the address and port the receiver shows (**This computer** is not available there, because this computer's own address reaches only the container). Receiving needs a port you publish, because a sender on another computer can't reach the container itself:

1. Publish the Beam port when you start the container, for example `--publish 8791:8791` beside the web UI's port. Inside the container a receiver always listens on port 8791. The number before the colon is the host port, the one a sender uses; you can map another one, for example `--publish 9000:8791`.
2. In the web UI, choose **Receive settings by Beam…**. In a container it asks two things:
   - **The address the sender types:** the address, on your network, of the computer that runs the container. On Unraid that is the Unraid server's address. It is never an address of the container itself. When you opened the web UI by that address, Campertron proposes it; otherwise the field is empty and you type it.
   - **The host port the sender types:** 8791, unless you mapped another host port. Then type that one: Campertron can't see the mapping.
3. At the sender, choose **Another computer** under **Where is the receiving Campertron?**, then type that address, that port and the pairing code.

The receiver shows, and copies, only the address and the port you gave it. It never offers an address of the container, such as one that begins with `172.17.`: a sender on another computer can't reach it. If you type one, Campertron warns you; for an address it can't check, it says so. Either way you decide whether to go on. Campertron doesn't test the address or the port, and it saves neither: you give them each time you receive.

The rest is Beam as everywhere: one transfer, a pairing code, at most ten minutes, and nothing is changed until you look at what arrived and confirm it. The interactive console in a container (started with `--interactive` and a terminal, `docker run -it`) asks for the same address and port.

Keep the Beam port on your trusted home network, and never forward it from your router. Campertron publishes no port by itself and changes no firewall, router or container. A reverse proxy in front of the web UI doesn't carry Beam. The release checks receive by Beam through a published port on one computer only; by hand, settings were received from another computer into a container on an Unraid server. If it doesn't work on your network, [export](transfer.md#export) a settings package and upload it in the web UI instead.

## Stopping and restarting

- `docker stop` ends the container in order: the Monitoring stops, a check that is sending finishes its notifications first, and an import that is applying finishes.
- A notification that can't be sent doesn't stop the container: it keeps running and looks healthy, and only its log says what failed ([Notifications](notifications.md#where-the-monitoring-runs)).
- With `restart: on-failure`, a Monitoring that stopped because of a problem (exit code 1) is started again. A problem that needs your attention, such as no enabled search, repeats until it is fixed; `on-failure:3` stops trying after three times.
- When the container starts again, every web session ends, and a web UI container starts its Monitoring again by itself.

## Image tags

Each version is tagged with its exact number: use it to stay on one version. A stable version is also tagged with its major and minor number and with `latest`; these only ever move forward to a newer stable version.

## Architectures

The image is built for `linux/amd64` and `linux/arm64`; both are started by the release checks. There is no 32-bit ARM image.

## Unraid

Campertron is in Unraid's Community Applications ([its listing](https://ca.unraid.net/apps/campertron-0z9097h0yswtsh)): in Unraid's **Apps** tab, search for Campertron and install it. Its template runs the web UI (`--web`) with bridge networking, as Unraid's own `nobody:users` (`--user 99:100` as **Extra Parameters**), and sets:

- **Web UI port** `8790`, required. After the first start, read the setup code in the container's log.
- **Beam receiving** `8791`, optional: only to receive settings by Beam from another computer ([Beam in a container](#beam-in-a-container)). Campertron listens on it only while a receiver is on, and needs it for nothing else. To leave it out, choose **Remove** beside it before you apply; a field left empty still maps `8791`. If you map another host port, type that one when you receive.
- **Settings folder** `/mnt/user/appdata/campertron/config` for `/config`, and **Cache folder** `/mnt/user/appdata/campertron/cache` for `/cache`.

The template sets no password or token variable: use a password or token file ([Secrets and environment variables](#secrets-and-environment-variables)), or enter the SMTP password, Pushover's credentials or a token for OpenClaw or the webhook in the web UI, which keeps them in plain text in the provider's file. Keep both ports on your trusted home network, and never forward them from your router. [The template's guide](https://github.com/ShaunAnthonyHathaway/campertron-unraid#readme) has the rest, such as updates.

Both folders, and everything already in them, must be writable for user 99 and group 100, which fits the folders Unraid creates under `appdata`. Folders written as the image's own user, 1654, are refused until you change their owner, for example `chown -R 99:100` on Campertron's own `appdata` folder, never on `appdata` itself. To add the container yourself instead, use the image above with the same folders and ports, `--web` as **Post Arguments** (advanced view) and `--user 99:100` as **Extra Parameters**.
