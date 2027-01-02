# Troubleshooting and known limitations

Campertron's own messages say what happened and what to check, in fixed words: they never repeat a password, a token, a topic, a webhook's address or an operating system's raw error. This page lists the common ones by where you meet them, then the [known limitations](#known-limitations).

## Starting

**The console or container stops right after it starts (exit code 1).** It writes one error that says what to fix: no enabled search with a campground, `outputTo: Notifications` with no provider turned on, an incomplete `Email.yaml`, an `Ntfy.yaml`, `Pushover.yaml`, `OpenClaw.yaml` or `Webhook.yaml` it can't use, a password, token or key source it can't read, another Campertron already monitoring the settings folder, or (in a container) an `outputTo` other than `Email`, `Ntfy` or `Notifications`. A service or container set to always restart repeats the error until it is fixed. The web UI keeps running instead and shows the reason on its **Monitoring** page.

**A mistyped argument starts the wrong thing.** The console starts as without arguments when it doesn't recognize its command line: `CampertronConsole --clasic` opens the interactive console in a terminal, and elsewhere the classic menu or the Monitoring, not an error. Compare with `CampertronConsole --help`. Web mode's arguments are checked strictly.

**The interactive console says it needs a terminal.** Start `CampertronConsole` in a terminal without redirecting its input or output. Started without a terminal, `CampertronConsole` without arguments starts the classic console instead, and `--interactive` writes this error.

**`CampertronConsole` opens the interactive console, but you wanted the classic menu or its Monitoring.** In a terminal, that is what `CampertronConsole` without arguments does. For the Monitoring, start `CampertronConsole --monitor` ([Unattended Monitoring](console.md#unattended-monitoring)); for the classic menu, `CampertronConsole --classic` ([The classic console](console.md#the-classic-console)).

**`--monitor` stops at once with "--monitor needs outputTo: Email, Ntfy or Notifications".** `General.yaml`'s `outputTo` is `Console` or `HtmlFile`, so the Monitoring has nothing to send with. Set it with the Guided setup or **Settings** in any interface, then start `CampertronConsole --monitor` again.

**The desktop app opens with a notice that the automatic refresh of the campground data did not finish or was cancelled.** With `autoRefresh: true` and a refresh due, the app refreshes the campground data while it starts. When that fails or you cancel it, the app opens with the campground data it already had, and its next start tries again. To refresh it yourself, use **Settings** > **System**.

**The program stops with a message about missing instruction sets.** The processor is older than the downloads support ([System requirements](platforms.md#system-requirements)).

**Windows or macOS blocks the program.** See [If your computer blocks the program](../README.md#if-your-computer-blocks-the-program).

## Settings and searches

**A settings file can't be read.** Campertron names the file and where the problem is. The console exits with code 1; the desktop app shows the problem and **Try again**; the other interfaces show it at the file.

### A save fails

When the operating system refuses a save, the form names the file and one of six kinds of problem. Nothing is half-written: the file is the old one or the new one.

| The form says | What to check |
|---|---|
| "The operating system did not allow Campertron to read or write *the file*. Check the permissions of the file and of its folder." | Whether the user that runs Campertron may write the settings folder and the file. Give that user access; don't open the folder to every user, because it can hold your email password. In Docker, the folders must be writable for the user the container runs as: user ID 1654, unless you chose another ([Docker](docker.md#the-folders)). |
| "*The file* or its folder could not be found." | Whether the settings folder still exists, for example a removed drive or an unmounted container folder. |
| "The path of *the file* is too long for the operating system." | A shorter name for the search file. |
| "There is not enough free space, or the disk quota is used up, where *the file* is kept." | Free space where the settings folder is. |
| "*The file* is in use by another program. Try again when that program has finished." | An editor, a sync or a backup program that has the file open; then save again. |
| "The operating system reported a problem while Campertron read or wrote *the file* (for example a read-only or disconnected folder)." | Whether the folder is read-only or on a disconnected drive or share. |

**A save is refused because the file changed on disk.** Another program, or another Campertron, changed the file while you were editing. The form shows the difference and lets you apply your changes to the new file or discard them; it never writes over a change it hasn't shown you.

**"outputTo: Email", "Ntfy" or "Notifications" can't be saved.** Campertron saves them only when the Monitoring could start with them: complete notification settings, for `Notifications` at least one provider that is turned on, and at least one **Enabled (`autoRun`)** search with a campground. The form says which part is missing.

**A new search shows warnings.** A new search starts blank, so it warns until you choose a campground and fill in the rest. You can save it as it is; it is skipped until it has a campground ([Searches](searches.md#a-new-search-starts-blank)).

## Results

**A month is listed as "not checked".** recreation.gov didn't answer for that month. It doesn't mean the campground is full: search again later.

**recreation.gov reports too many requests.** A search you started stops, and **Start** waits five minutes; the classic console's Search waits five minutes and exits with code 1. The Monitoring waits 15 minutes and then checks again by itself.

**A warning says that campsites "could not be matched to Campertron's campground data".** recreation.gov's answers named campsites that Campertron's copy of the campground list doesn't have, usually because the copy is older than the campground's current list. Their availability is not shown, notified or recorded; everything found at the campground's other campsites is. The warning gives the number of campsites and names the campground. Refresh the campground data (**Settings** > **System** in the desktop app and the web UI, **Campgrounds** in the interactive console) and search again. If the warning stays after a refresh, the campsites are not in the data recreation.gov offers for download yet.

**A stay says "May require changing campsites between nights."** No single campsite is necessarily open for the whole stay; each night's campsites are listed. Check **Stay at one campsite without moving** to see only stays at one campsite ([Consecutive stays](searches.md#consecutive-stays)).

**A search I expected results from is listed as one that can't be searched.** It has no campground, or its file has an error; the row says which.

## Monitoring and notifications

**The Monitoring won't start.** The message names the reason: nothing enabled to check, `outputTo` not `Email`, `Ntfy` or `Notifications`, no provider turned on for `Notifications`, incomplete settings, a secret source that can't be used, or another Campertron monitoring this settings folder. Only one can; stop the other first.

**No notification arrives, but the Monitoring runs.** A notification that can't be sent doesn't stop the Monitoring, so a container looks healthy while its email server or provider fails. Look at the **Monitoring** view or the log: they say what failed, since when and when Campertron tries again. After you correct a password, a token or a setting, choose **Restart** or start the console or container again.

**The Monitoring stopped.** A check met a problem it can't go on from, such as a settings folder Campertron can't write to. The status says which. Fix the problem and choose **Start**; a console or container set to restart on failure starts again by itself.

**A check says that months were not checked.** The Monitoring asks recreation.gov for a campground's month at most three times in a check. A month that still has no usable answer is left out of that check: nothing of it is notified or recorded, and it is not taken for a month without openings. The check reports what it did check, the Monitoring keeps running, and the month is asked for again at the next check. While recreation.gov doesn't answer, a check can take a few minutes.

**No notification arrives.** Use **Send a test email** or **Send a test notification** where the Monitoring runs. The test says whether the server accepted the message; it can't see whether the message reached your inbox or phone. For ntfy, check that the app is subscribed to exactly the saved topic.

**A provider is set up, but nothing comes from it.** Look at **Output** in `General.yaml`. Pushover, OpenClaw and a webhook send only with `Notifications`. With `Notifications`, each provider sends only while its own file has `enabled: true`, email too ([Several providers](notifications.md#several-providers)). Restart the Monitoring after a change.

**Pushover, OpenClaw or the webhook can't be set up: a search file has its name.** A search in the settings folder is called `Pushover.yaml`, `OpenClaw.yaml` or `Webhook.yaml`, the name of that provider's settings. Rename that file; Campertron never changes it ([A search file named Pushover.yaml](notifications.md#a-search-file-named-pushoveryaml)).

**"Pushover refused the credentials" or "Pushover refused the application token, the user key or the message".** The application token and the user key are easy to mix up, and Campertron can't tell them apart: both have 30 letters and digits. Enter each one again, or check the file or variable it comes from, then send a test notification.

**"Pushover takes no more messages from your account for now".** Your Pushover account's monthly limit may be used up; Pushover shows it on its dashboard. Fewer enabled searches send fewer messages. Email and ntfy don't depend on it.

**"OpenClaw refused the hook token".** Campertron's token must be the one in `hooks.token` in OpenClaw's own configuration, not the gateway's token or password. Enter it again, or check the file or variable it comes from ([The hook token](notifications.md#the-hook-token)). After many wrong tries OpenClaw refuses for a while: "OpenClaw takes no more requests from Campertron for now".

**"OpenClaw has no hook at that address".** The hooks are off in OpenClaw (`hooks.enabled`), the gateway wasn't restarted after you turned them on, or its `hooks.path` isn't `/hooks`: then enter the same path as **Hooks path**.

**"OpenClaw refused the message".** Usually the agent: the one in **Agent**, or OpenClaw's default agent without it, must be in `hooks.allowedAgentIds`.

**OpenClaw accepted the notification, but nobody told me.** Accepted means only that OpenClaw took it. Look at OpenClaw: whether the agent's run finished, and where its main session writes to you. Campertron doesn't send it again ([OpenClaw](notifications.md#openclaw)).

**"the receiver has nothing at that address", "the receiver refused the request" or "the receiver refused the message".** The webhook's receiver answered so. Compare the address, turn the webhook on where it is received, and check whether it wants a token. A service with a format of its own, such as Slack or Discord, refuses Campertron's message: it needs a program in between ([Webhook](notifications.md#webhook)).

**The webhook answered with success, but nothing happened.** Any answer from 200 to 299 counts as success, also a wrong address's. Look at the program that receives it, and compare what it expects with [what a webhook receives](notifications.md#what-a-webhook-receives).

**Campertron in a container can't reach OpenClaw or a webhook on the same computer.** `127.0.0.1` is the container itself there: enter the computer's own address ([Docker](docker.md#secrets-and-environment-variables)).

**"The ntfy server did not answer within …", "Pushover did not answer within 30 seconds", "OpenClaw did not answer within …" or "the receiver did not answer within …".** The server or the network was too slow. The Monitoring goes on and tries again by itself; if the message did arrive, you can get it twice. For ntfy, OpenClaw and a webhook, `timeoutSeconds` in their files sets the limit; Pushover's can't be changed. OpenClaw may need 15 seconds to accept an agent run, so don't set less than 20.

**I was not told about an opening again.** An opening is notified once while it stays available ([Repeat notifications](notifications.md#repeat-notifications)).

**I changed a search and the Monitoring ignores it.** It reads the search files when it starts: choose **Restart**.

## Export, Import and Beam

**A package can't be opened.** A wrong passphrase and a damaged or changed package give the same sentence, on purpose. Campertron can't recover a forgotten passphrase.

**The import says the settings changed since the preview.** Something changed the settings folder after the preview was made. Look at the preview again and confirm it.

**The import can't change `outputTo`.** The imported settings would leave the Monitoring unable to start; the preview says why. Import the rest, complete the settings, then set `outputTo` yourself.

**"This settings package was made by a newer version of Campertron", or the sender says "The receiver's Campertron is older and can't read these settings."** The settings include `outputTo: Notifications`, `enabled` in `Email.yaml`, `Pushover.yaml`, `OpenClaw.yaml` or `Webhook.yaml`, which an older Campertron can't read. Nothing was changed. Use a newer Campertron at the receiver, or leave those files out ([Which Campertron can read a package](transfer.md#which-campertron-can-read-a-package)).

**"This settings package holds a search file named Pushover.yaml", "OpenClaw.yaml" or "Webhook.yaml".** That is now the name of a provider's settings, so none of the package can be read. Rename the search file where the package was made, then export or send it again.

**"Manual recovery needed."** An import failed and could not put everything back. The message names the files. The folder `Campertron.transfer.backup` in the settings folder holds the earlier settings without their passwords, tokens, keys, topic and webhook address: restore the files you need from it and enter those again.

**Beam can't connect.** Most often the receiver stopped waiting, listens on **This computer only** while the sender chose **Another computer** (or on **Local network** while the sender chose **This computer**), or a firewall on the receiving computer blocks its port. A Campertron in a container can't send to **This computer**: choose **Another computer** and type the host's address. With a receiver in a container, check that the container publishes its Beam port (8791 inside the container), that the address at the sender is the one of the computer that runs the container, not the container's own, and that the port at the sender is the host port you mapped ([Docker](docker.md#beam-in-a-container)). [If Beam can't connect](transfer.md#if-beam-cant-connect) shows how to tell them apart, and [Firewalls](transfer.md#firewalls) how to allow the port narrowly. Export and Import always work as the fallback.

## The web UI

**The web UI refuses forms behind a reverse proxy.** Set `trustedProxies` and `allowedHosts` ([HTTPS through a reverse proxy](web-ui.md#https-through-a-reverse-proxy)).

**An import's upload is refused behind a reverse proxy.** The proxy's limit for a request's body is too low: allow at least 1,114,112 bytes for the web UI.

**I forgot the web UI's password.** Stop web mode, delete `Web.password` in the settings folder and start it again: it writes a new setup code. From the desktop app: select **Stop** on its **Web interface** card, delete `Web.password`, then **Start**: the card shows a new setup code.

**The desktop app's web interface couldn't start: "it can't listen on port …".** Something else already uses that port: web mode, a container's published port or another program. Choose another port on the card, or stop the other program; Campertron never tries another port by itself.

**The browser didn't open.** The card says "Campertron couldn't open your browser.", and the web interface is still on: select **Open in browser** to try again, or **Copy address** and paste the address into a browser yourself.

**"This computer doesn't have that address now".** The address you chose under **Local network** is gone, for example after the computer joined another network: nothing started, and the list was read again. Choose an address, or **This computer only**. If the card says the web interface is on but this computer no longer has the address it listens on, select **Stop**, then **Start** again.

**Other devices can't reach the desktop app's web interface.** The card must say "on the local network": choose **Local network** and an address before **Start**. Open the address the card shows, with `http://`, from a device on the same network. Your operating system may ask whether to let Campertron accept connections, and a firewall may need a rule for the port; Campertron changes no firewall rule.

**The card doesn't show a setup code.** With a password set there is none: sign in with the password. If the card says it couldn't show the setup code, select **Stop**, then **Start**: the card then shows a new code. An expired code: choose **Show a new setup code in Campertron's window** on the setup page.

**The web UI stopped when I closed the desktop app.** The desktop app's web interface runs only while its window is open. For a web UI that stays on, use web mode (`CampertronConsole --web`) or the container.

**A page says it is out of date.** The settings changed in another tab or on disk, or the page was sent twice. Nothing you entered was applied; the page shows the current state.

## Logs

The console writes plain text, with color only in a terminal (set `NO_COLOR` to turn it off); warnings and errors go to the error output. The Monitoring and web mode write one line for each check and notification. There is no log file: redirect the output, or read `docker logs`.

## Known limitations

**What Campertron is**

- It finds openings; it doesn't book them, and an opening can be gone before you book it.
- It relies on recreation.gov's public data, which can change at any time, and on a copy of the campground list that gets older until you refresh it.
- Only a status of exactly `Available` counts, and Campertron doesn't count how many places are left at a site several groups can book.
- For a stay that requires changing campsites, Campertron lists each night's campsites; it doesn't choose an itinerary, and each night is a booking of its own.

**Monitoring and notifications**

- Email, ntfy, Pushover, OpenClaw and a webhook are the only notifications. No test has used a real Pushover account yet: send a test notification before you rely on it. No automated test has used a real OpenClaw gateway or a real webhook receiver either.
- OpenClaw's acceptance and a webhook's success say nothing of what happens afterwards, and an opening they took isn't sent again by another provider.
- Pushover messages always have normal priority, and a notification that fails is tried again after 1, 2 and 5 minutes, then every 15 minutes.
- The guided setup sets up email or ntfy, not Pushover, OpenClaw or a webhook.
- There is one webhook, with one fixed message: no template, no header of your own and no signature.
- While a search file is named `Pushover.yaml`, `OpenClaw.yaml` or `Webhook.yaml`, that provider can't be set up, and a settings package that holds such a search can't be imported.
- The desktop app and the interactive console monitor only while they are open, and stop the Monitoring when they end.
- If the desktop app is closed while a check is still sending, that check can be cut off, and you may be notified about its openings again.
- An opening booked and freed again between two checks isn't notified again.
- An enabled search whose `campgroundID` is empty is skipped by Results and by the Monitoring. A `campgroundID` of letters or digits that is no campground is still asked for at every check, without result. Choose a campground or disable the search.
- Campertron shows availability only for campsites in its copy of the campground list. When recreation.gov's answers name other campsites, a warning gives their number; refreshing the campground data is the way to add them.
- With `outputTo: Console`, an enabled search without a campground hides the notice that no usable search is enabled; the search's own warning still says that it is skipped.

**Security**

- The web UI speaks HTTP only, has one password and is meant for one household on a trusted network ([Security and privacy](security.md)).
- The desktop app's web interface runs only while the app is open. On the local network anyone who can reach the address you choose can open its sign-in page, and Campertron never changes a firewall.
- `Email.yaml` can hold the SMTP password, `Pushover.yaml` your Pushover credentials, `OpenClaw.yaml` and `Webhook.yaml` a token, and `Webhook.yaml` the webhook's address in plain text, and the container guide's simplest folder permissions let every user of the computer read the settings folder. Prefer files for secrets and narrower permissions.
- A pairing code or a booking link you copy stays on the clipboard until something replaces it.
- Deleting or replacing a file doesn't securely erase it from the disk.

**Transfers**

- An import that is interrupted by a crash or a power cut leaves each file complete, old or new, but nothing repairs the set afterwards. The backup folder helps you put it right by hand.
- Between two computers, Beam was tested only with Linux and Windows, and by receiving from another computer into a container on an Unraid server; not with macOS, two Linux or two Windows computers, a router between networks or a VPN.
- `outputTo: Notifications`, `enabled` in `Email.yaml`, `Pushover.yaml`, `OpenClaw.yaml` and `Webhook.yaml` can't be imported by an older Campertron, and they were not yet sent between two computers in a test.
- In a container, Campertron can't see which host port is mapped to its Beam port and doesn't test the address you give a receiver: a wrong one shows only when the sender can't connect.
- The receiving computer's firewall must allow Beam's port; Campertron never changes a firewall.
- Beam needs an IP address you type; it doesn't find receivers and doesn't use names.

**The campground data**

- A refresh needs about 1.15 GB of free disk space while it runs, and Campertron doesn't check the free space first.
- Two Campertrons that search the same campground for the first time at the same moment, or search during another one's refresh, can fail once; searching again works.

**The console**

- The console ignores an argument it doesn't know and starts as without arguments.
- There is no command to search, export or import without a person at the interactive console.

**Platforms and packaging**

- The programs aren't code-signed, the macOS programs aren't notarized, and there are no installers.
- What was run on each platform is uneven: see [Platform support](platforms.md#what-that-leaves-untested). No screen reader was part of the tests.
- The container's Monitoring mode has no health check.
- On Unraid, install Campertron from Community Applications ([Docker guide](docker.md#unraid)). A refresh of the campground data on Unraid's `appdata` share, and an update from one Campertron version to another there, were not tested.
