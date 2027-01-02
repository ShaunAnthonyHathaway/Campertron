# Export, Import and Beam

Three ways to move your settings and searches from one Campertron to another:

- **Export** writes them into one file, a **settings package**.
- **Import** reads a settings package, shows a **preview** of what it would change, and applies it only after you confirm.
- **Beam** sends the same settings straight to another Campertron that is receiving, without a file. What arrives is imported the same way: preview first, then your confirmation at the receiver.

They are in the desktop app (**Settings** > **System** > **Export and Import**), the web UI (**Settings** > **System** > **Export and Import**) and the interactive console (**Export and Import** in the main menu). All three use the same rules and words and read each other's packages.

## What is and is not transferred

| | |
|---|---|
| **Transferred** | `General.yaml`, `Email.yaml`, `Ntfy.yaml`, `Pushover.yaml`, `OpenClaw.yaml`, `Webhook.yaml` and the search files you choose, as they are **saved**. An unsaved change is never included. |
| **Only if you choose each one** | The secrets: the SMTP password, the ntfy access token, the ntfy topic, Pushover's application token and user key, OpenClaw's hook token, and the webhook's address and token. |
| **Never** | `Web.yaml` and the web UI's password, `Camp.History`, the campground data, backups and every other file. |
| **Kept from the receiving computer** | Values that belong to one computer: when its campground data was refreshed, its plain-text SMTP password and, unless you import the secret, its ntfy topic, its Pushover credentials, its OpenClaw and webhook tokens, its webhook address and where its password, token and key come from. |

A secret that comes only from an environment variable can't be exported: Campertron never reads a variable for a transfer. The path of a password, token or key file is never transferred either, because it means nothing on another computer.

### Which Campertron can read a package

Some notification settings can be read only by Campertron 0.7.1 or newer: `outputTo: Notifications`, `enabled` in `Email.yaml` (on or off) and `Pushover.yaml`.

- **A package with one of them** (package format 2, as Import shows it) needs such a Campertron at the receiver. An older one refuses the whole package, as a file or by Beam, and changes nothing. Export and Beam say so, and why, before you confirm.
- **A package with `OpenClaw.yaml` or `Webhook.yaml`** (package format 3) needs Campertron 0.7.2 or newer at the receiver, in the same way: an older one refuses it too.
- **A package without them** (package format 1) is written as before, and every Campertron that has Import can read it. Campertron chooses this by itself from what you include: to send to an older Campertron, leave `Pushover.yaml`, `OpenClaw.yaml` and `Webhook.yaml` out, and leave out a `General.yaml` with `outputTo: Notifications` or an `Email.yaml` with `enabled`.
- **An older package** can be imported, with one exception: a package that holds a **search file named `Pushover.yaml`, `OpenClaw.yaml` or `Webhook.yaml`**. Those are now names of settings files, so none of the package can be read, and nothing is changed. Rename the search file where the package was made, then export or send it again.

## Export

1. Choose **Export settings…**. Save or discard unsaved changes first.
2. Choose the settings files and the search files. Every one is included at first; the secrets are not.
3. Choose where the package is written (the desktop app and the console ask for a file; the web UI's package is a download). The suggested name is `Campertron settings.json`.
4. Review what it will hold and confirm.

- **A package without a secret is not encrypted.** Whoever has the file can read its settings: email addresses, server names and campgrounds, for example. Its checksums detect damage only, not a change someone made on purpose.
- **A package with a secret is encrypted** with a passphrase you choose, of 10 to 128 characters, typed twice. Campertron can't recover a forgotten passphrase, and the package can't be read without it.
- The package is written and read back before Campertron says it is done. It never writes a package into the settings folder.

A settings package holds at most 256 files and secrets together, each file of at most 65,536 bytes, and is at most 1,048,576 bytes.

## Import

1. Choose **Import settings…** and the package (in the web UI, upload it). An encrypted package asks for its passphrase.
2. Choose what to import. Every file and every secret the package carries is included at first.
3. Look at the **preview**: each file that will be created or replaced, what is kept from this computer, what happens to each secret, which notification providers are turned on or off, where a provider would then send, what `outputTo` will be, any warnings, and anything that stops the import.
4. Confirm. **Apply** writes the changes and can't be cancelled once it has started; it takes a moment.

What an import does and doesn't do:

- **It deletes nothing.** A search file the package doesn't hold stays as it is. A search file with the same name is replaced; the preview names it. A search file whose name differs from a file in the settings folder only in upper and lower case stops the import: leave it out to import the rest.
- **It keeps a backup** of every file it replaces in the folder `Campertron.transfer.backup` in the settings folder, without passwords, tokens, keys, topic or webhook address. Nothing reads that folder; it is there for you.
- **An imported password, token or key goes into a new file** that only you can read (`Email.password.<id>`, `Ntfy.token.<id>`, `Pushover.token.<id>`, `Pushover.user.<id>`, `OpenClaw.token.<id>` or `Webhook.token.<id>` in the settings folder), and the setting for that file (such as `smtpPasswordFile`) names it. An import never writes one into `Email.yaml` or `Pushover.yaml`, nor a token into `OpenClaw.yaml` or `Webhook.yaml`. The ntfy topic and the webhook's address have no file of their own: they go into `Ntfy.yaml` and `Webhook.yaml`, and only if other users can't read that file.
- **What you don't import stays yours.** Without a secret in the package, or if you leave it out, this computer's own password, token or key is kept, and the preview says so.
- **A provider is turned on only with a word about it:** the preview says when the package turns email, ntfy, Pushover, OpenClaw or the webhook on or off here, and with `outputTo: Notifications` which providers the Monitoring would then use.
- **Look at where it would send.** A package can name any server. When an import changes the server of email, ntfy, OpenClaw or the webhook, or turns one of them on, the preview names that server. It does so for a provider that is off too, because **Send a test notification** works while it is off. If this computer's own password, token or topic would then be sent there, it says so: import it only if you trust that server. A secret that can come from an environment variable is named with "where it is set on this computer", because an import doesn't read the variable. For the webhook it also says when only the address on the same server changes. For an address such as `127.0.0.1` it adds that this means the receiving computer, not the one the package comes from.
- **`outputTo` changes only if the Monitoring could start with it.** If the imported settings would leave the Monitoring unable to start, the preview says why, and you can import the rest while `outputTo` stays as it was.
- **It starts, stops and restarts nothing.** A Monitoring that is running keeps the settings it started with and reads the new ones when it next starts. The preview's last part says what reads the new files when: with `outputTo: Email`, `Ntfy` or `Notifications`, `CampertronConsole --monitor`, the classic console, a container that starts it so and the web UI monitor by themselves from their next start; the desktop app and the interactive console only after **Start**.
- **A stale preview is refused.** If the settings changed after the preview was made, nothing is imported and you look at the preview again.
- **If something fails, the import puts back what it wrote.** If even that fails, it says **Manual recovery needed** and names the files; the backup folder holds the earlier settings without their passwords, tokens, keys, topic and webhook address.

Only one import runs on a settings folder at a time. An import is refused while you have unsaved changes in the same interface, while the campground data is being refreshed there, or while its Monitoring is just starting.

## Beam

Beam needs a Campertron of version 0.4.0 or newer on both sides, and [some notification settings](#which-campertron-can-read-a-package) a newer one at the receiver: one **receives**, one **sends**. Either can be the desktop app, the web UI or the interactive console, on the same computer or on two computers of your network.

### At the receiver

1. Choose **Receive settings by Beam…**.
2. Choose who may send:
   - **This computer only** (the default): only a Campertron on the same computer can send.
   - **Local network (one of this computer's addresses)**: you choose one address; every device that can reach it can try to pair.
3. Choose the port, from 1024 to 65535. 8791 is recommended; any free port will do.
4. Start the receiver. It shows the **address**, the **port** and a one-use **pairing code** of 12 letters and digits.

The receiver is for one transfer. It stops by itself after one transfer, after 10 minutes without a sender, or after 5 failed pairing attempts, and you can stop it at any time. Give the pairing code only to the person who sends.

### At the sender

1. Choose **Send settings by Beam…** and what to send: the same choices as Export, with no secret unless you choose it.
2. Answer **Where is the receiving Campertron?**
   - **This computer**: another Campertron program on the same computer, receiving with **This computer only**. Type the port it shows; this Campertron connects to `127.0.0.1`. A Campertron can't send to itself, and in Campertron's container this choice is not available: there, this computer's own address reaches only the container.
   - **Another computer**: a Campertron on another computer, or in a container. On the receiving Campertron, open **Receive settings by Beam**, then type the **address** (an IP address, never a name) and the **port** shown there: 8791 unless it shows another.
3. Type the pairing code the receiver shows. The code is not shown as you type.
4. Review and confirm. The review says where the settings go, the receiving Campertron's address and port and what will be sent; this Campertron sends, and nothing is sent until you confirm.

The sender is told only that **the receiver has the settings**. Whether they are imported is decided by the person at the receiver, and the sender is never told. The settings travel encrypted; no passphrase is needed.

### Back at the receiver

What arrived is shown as an import: the same choices, the same preview, the same confirmation. **Nothing is changed until the person at the receiver confirms it there.** What arrived is kept in memory only and is discarded if it isn't used within 15 minutes.

### What Beam is not

- **It doesn't look for other computers.** Nothing is announced on your network, no address is suggested to the sender, and nothing about a receiver is remembered: for another computer you always type the address the receiver shows.
- **It uses no service in between.** There is no account and no relay server: one Campertron connects straight to the other, at the address you type.
- **It changes no firewall, router or container.** A firewall on the receiving computer may have to allow the port; you decide that ([Firewalls](#firewalls)).
- **It can't make another computer import.** A sender only delivers.
- **It is separate from the web UI's port.** A reverse proxy in front of the web UI never forwards Beam, and where a receiver listens has nothing to do with the web UI's `--listen`, `allowedHosts` or `trustedProxies`.
- **In a container, a receiver is reached only through a port you publish.** There the receiver asks for the address and the host port the sender types (the address of the computer that runs the container, and 8791 unless you mapped another host port) and never offers an address of the container itself ([Docker](docker.md#beam-in-a-container)).

### Firewalls

The receiving computer must accept inbound TCP connections on the port its receiver shows, normally 8791. The sending computer needs nothing: a send is an outgoing connection. Campertron never changes a firewall, so the choice is yours:

- **Allow Beam only on a trusted private network,** such as your home network; never on a public or guest network.
- **Don't turn a firewall off** for Beam. Allow the one port, ideally only from the sending computer's address, and only while you need it.
- **Remove a rule you added for a transfer** as soon as the transfer is done.

**Windows.** The first time a Campertron program receives by Beam on a network address, Windows may show its firewall question and wait for your answer. Allow it on **Private networks** only.
The question is about the program file, so Windows may ask separately for `CampertronGUI.exe` and `CampertronConsole.exe`. Web mode runs inside `CampertronConsole.exe`, so its web UI generally uses the console's answer when it is the same file in the same folder, and the web UI the desktop app runs uses `CampertronGUI.exe`'s; a copy in another folder is another program to the firewall.
If the question was answered with **Cancel**, or the network is set to **Public**, Windows can block the program without asking again: look under **Windows Security** > **Firewall & network protection** > **Allow an app through firewall**. A temporary rule for the one port and the one sender, in PowerShell as administrator:

```powershell
New-NetFirewallRule -DisplayName "Campertron Beam (temporary)" -Direction Inbound -Protocol TCP -LocalPort RECEIVER_PORT -RemoteAddress SENDER_ADDRESS -Profile Private -Action Allow
# after the transfer:
Remove-NetFirewallRule -DisplayName "Campertron Beam (temporary)"
```

**Linux.** A firewall that blocks inbound connections doesn't ask: add a rule for the port from the sender's address, and remove it after the transfer. With UFW:

```sh
sudo ufw allow from SENDER_ADDRESS to any port RECEIVER_PORT proto tcp
# after the transfer:
sudo ufw delete allow from SENDER_ADDRESS to any port RECEIVER_PORT proto tcp
```

With firewalld, a rule added without `--permanent` lasts only until the firewall is reloaded or the computer restarts:

```sh
sudo firewall-cmd --add-rich-rule='rule family="ipv4" source address="SENDER_ADDRESS" port port="RECEIVER_PORT" protocol="tcp" accept'
# after the transfer:
sudo firewall-cmd --remove-rich-rule='rule family="ipv4" source address="SENDER_ADDRESS" port port="RECEIVER_PORT" protocol="tcp" accept'
```

In these commands, `SENDER_ADDRESS` is the sending computer's IP address and `RECEIVER_PORT` the port the receiver shows.

### If Beam can't connect

Whatever stops the connection, the sender says the same: "Could not connect to the receiver. Check the address and the port, that the receiver is on, and that a firewall on the receiver's computer allows the port." To find out which it is:

1. **Keep the receiver waiting** while you check: it must still show its address, port and code. It stops after one transfer, after 10 minutes without a sender, after 5 wrong codes and after 20 connections without a pairing; start it again if it stopped.
2. **Compare the address and the port** the sender typed with what the receiver shows. The receiver must be on **Local network**, with its address on the network the sender is on: a computer with Wi-Fi and Ethernet has an address on each.
3. **Look for the listener** on the receiving computer. Linux: `ss -ltnp` lists what listens, each with its address and port, such as `RECEIVER_ADDRESS:RECEIVER_PORT`. Windows, in PowerShell: `Get-NetTCPConnection -State Listen -LocalPort RECEIVER_PORT`.
4. **Test the connection** from the sending computer. Windows, in PowerShell: `Test-NetConnection RECEIVER_ADDRESS -Port RECEIVER_PORT`, where `TcpTestSucceeded : True` means a connection reached the receiver. Linux or macOS, where `nc` is installed: `nc -vz RECEIVER_ADDRESS RECEIVER_PORT`.
   A test is one connection the receiver counts toward its 20, though not a wrong code: test once or twice, not in a loop.

| What you see | What it means | What to do |
|---|---|---|
| Nothing listens on the port | No receiver is waiting: it stopped or never started | Start the receiver again and keep it waiting |
| It listens only on `127.0.0.1` and `::1` (`[::1]` in `ss`) | The receiver is on **This computer only** | Start it again on **Local network**, with its address on the sender's network |
| It listens on its address, but the test fails | A firewall on the receiving computer blocks the port | Allow the port as [Firewalls](#firewalls) says, then test again |
| The test still fails with the port allowed | The computers can't reach each other: different networks, a guest network that keeps devices apart, a VPN, or the address of another adapter | Put both computers on the same trusted network and use the receiver's address on it |
| The test succeeds, but Beam fails | The network is fine, and Beam itself said no | Read both sides' words: a code that was not accepted, a receiver that stopped, or "This Campertron and the receiver's can't beam to each other. Use Export and Import instead." |

A ping proves little either way: many firewalls don't answer one, and a firewall that answers it can still block the port. After a transfer that failed once it had paired, start the receiver again for a new code.

### What was tested

Beam was tested between a Linux computer and a Windows computer, in both directions, with every pairing of the desktop app, the web UI and the interactive console as sender and receiver, on a local network. Each time the settings arrived, the receiver showed the preview, and the settings were applied only after the confirmation there. The sender was told only that they were delivered, and the receiver stopped listening afterwards.

In a container, the release checks receive through a published port on one computer, and by hand settings were received from another computer into a container on an Unraid server. Not tested: macOS with another computer, two Linux or two Windows computers, a router between two networks and a VPN. **Export and Import always work as the fallback.** The settings of Pushover, OpenClaw and the webhook and the other settings that need a newer Campertron were sent by automated tests on one computer only, not yet between two.
