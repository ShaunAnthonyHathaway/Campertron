# Docker

The console is published on the [GitHub Container Registry](https://github.com/ShaunAnthonyHathaway/Campertron/pkgs/container/campertronconsole) as `ghcr.io/shaunanthonyhathaway/campertronconsole`, for `linux/amd64` and `linux/arm64`. In the commands below, replace `<version>` with a published version.

The container has two modes:

- **With `--monitor`** it monitors, as [`CampertronConsole --monitor`](console.md#unattended-monitoring) does with `outputTo: Email` or `Ntfy`, with or without `-t`. With any other `outputTo` it stops with an error. Images before 0.4.0 ignore `--monitor` and monitor the same way.
- **Without arguments** it monitors too, as in earlier versions: the [classic console](console.md#the-classic-console)'s start, which with any other `outputTo` stops with an error, since the console's menu isn't available in a container.
- **With `--web`** it runs the [web UI](web-ui.md), which also runs the Monitoring.

## The folders

The container needs two folders from your computer, and refuses to start without them:

- `/config`, the settings folder: your settings, searches, `Camp.History` and the campground data. Back it up. Everything Campertron remembers is here; the container itself keeps nothing.
- `/cache`, the cache: a refresh of the campground data downloads into it and needs about 1.15 GB free while it runs.

The container runs as user ID 1654, so make the folders writable for it:

```sh
mkdir -p ~/campertron/config ~/campertron/cache
chmod -R a+rwX ~/campertron
```

`chmod a+rwX` lets every user of the computer read and write them, and the settings folder can hold your email password and ntfy topic. On a computer you share, give only user ID 1654 access instead, for example `setfacl -R -m u:1654:rwX ~/campertron` (or `sudo chown -R 1654 ~/campertron`).

A read-only root filesystem works only as far as `/config` and `/cache` stay writable: Campertron writes its settings, its history, its lock files and the campground data there. Running the container that way was not part of the tests.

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

Put `General.yaml` with `outputTo: Email` or `Ntfy`, `Email.yaml` or `Ntfy.yaml`, and at least one enabled search in `~/campertron/config` (any interface can create them, and an [import](transfer.md) can bring them from another computer), then:

```sh
docker run -d --name campertron \
  --volume ~/campertron/config:/config \
  --volume ~/campertron/cache:/cache \
  ghcr.io/shaunanthonyhathaway/campertronconsole:<version> --monitor
```

With Docker Compose, give the same argument as `command: ["--monitor"]` ([an example with secrets](../examples/notifications/docker/compose.yaml)). `docker logs -f campertron` shows one line for every check and notification. If the container stops right after it starts, `docker logs campertron` says why. This mode has no health check.

Don't run this container and a web UI container on the same `/config` at the same time: only one of them can monitor it.

## Secrets and environment variables

- **Files (recommended):** mount the SMTP password file or the ntfy token file read-only, for example `--volume ~/campertron-secrets/smtp_password:/run/secrets/smtp_password:ro`, and write that path in `smtpPasswordFile` (or `tokenFile`). The file must be readable for user ID 1654. [examples/notifications](../examples/notifications/README.md#docker-with-read-only-secret-mounts) shows `docker run` and Docker Compose with both secrets.
- **Variables:** `CAMPERTRON_EMAIL_PASSWORD` and `CAMPERTRON_NTFY_TOKEN` are the only environment variables Campertron reads for its settings. Anyone who can run `docker inspect` can read them, so prefer the files.
- Don't put a password or token in a Compose file or on a command line.
- **A password or token imported inside the container** is written to a new file in `/config` and named by its path there. A Campertron that uses the same folder through another path, for example the desktop app on the host, doesn't find the file under that path.

## Ports

| Port | Used by | Published by default |
|---|---|---|
| 8790 | the web UI, with `--web` | no: you publish it (`--publish`) |
| 8791 (recommended; you choose) | a Beam receiver, only while one is on | no: you publish it deliberately |

Nothing listens in the default Monitoring mode.

### Beam in a container

Sending by Beam from a container needs no port. Receiving from another computer needs three deliberate steps, because inside a container **This computer only** is the container itself:

1. Publish the port when you start the container, for example `--publish 8791:8791` beside the web UI's port.
2. In the web UI, choose **Receive settings by Beam…**, **Local network**, and the container's address.
3. At the sender, type the address of the computer that runs the container, the port and the pairing code.

Campertron publishes no port by itself, and the image doesn't declare one for Beam. A reverse proxy in front of the web UI doesn't carry Beam. Receiving through a published port was not part of the tests; if it doesn't work on your network, [export](transfer.md#export) a settings package and upload it in the web UI instead.

## Stopping, restarting and upgrading

- `docker stop` ends the container in order: the Monitoring stops, a check that is sending finishes its notifications first, and an import that is applying finishes.
- With `restart: on-failure`, a Monitoring that stopped because of a problem (exit code 1) is started again. A problem that needs your attention, such as no enabled search, repeats until it is fixed; `on-failure:3` stops trying after three times.
- To upgrade, pull the new image and start the container again with the same folders. Every web session ends, and a web UI container starts its Monitoring again by itself.

## Image tags

Each version is tagged with its exact number: use it to stay on one version. A stable version is also tagged with its major and minor number and with `latest`; these only ever move forward to a newer stable version.

## Architectures

The image is built for `linux/amd64` and `linux/arm64`; both are started by the release checks. There is no 32-bit ARM image.

## Unraid

There is no Community Applications template. Add the container yourself: the image above, a **Path** for `/config` and one for `/cache`, any secret files as read-only **Path**s, and for the web UI `--web` as **Post Arguments** (advanced view) and the port `8790`; add a port for Beam only if you want to receive by Beam. User ID 1654 must be able to write to both folders and read the secrets.
