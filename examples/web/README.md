## Web UI examples

| File | What it is |
|---|---|
| [Web.yaml](Web.yaml) | The web UI's settings with their defaults, each explained. Copy it into the settings folder only if you want to change one; without the file the same defaults apply. |
| [compose.yaml](compose.yaml) | The web UI in a container with Docker Compose, with the health check and, commented out, a Beam receiver's port. |

[The web UI guide](../../docs/web-ui.md) and [the Docker guide](../../docs/docker.md) explain both. Neither file holds a secret: the web UI's password is set in the browser with the one-time setup code.
