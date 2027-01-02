# Platform support

Which platforms Campertron is built for, what was actually run on each before a release, and how to check a download. The words are chosen carefully: *built* is not *started*, *started* is not *tested*, and *emulated* is not *native*.

## What each word means

- **Built:** the release workflow produces the download for this platform from the same source.
- **Started natively:** before publishing, the release workflow runs the download on a machine of that platform: the version, a clean first start that prepares the campground data, the web UI on this computer only (its answers, its pages behind the password, its health check and its stop), and two self-tests of the settings package's encryption and of Beam on this computer only. The desktop app opens its real window, looks at its data, starts its web interface on this computer only, checks its answers, stops it and closes. It also checks that its Pushover settings are ready to edit, with both credential boxes masked and empty. These checks don't search, monitor or send anything, and they sign in only in the container images, to receive by Beam.
- **Compatibility run:** started the same way, but not on a machine of that platform.
- **Emulated:** run under an emulator, not on the processor it is built for.
- **Automated tests:** Campertron's full test suites, which exercise the features themselves.

## The table

| Platform | Download | Built | Console and web UI | Desktop app | Automated tests |
|---|---|---|---|---|---|
| Linux, 64-bit Intel or AMD | `linux-x64` | yes | started natively | started natively | all suites: the consoles in terminals, the desktop app without a real window, the web UI in headless Chrome |
| Linux, 64-bit ARM | `linux-arm64` | yes | started natively | started natively | none of its own |
| Linux, 32-bit ARM | `linux-arm` | yes | emulated: the two self-tests only | not started | none of its own |
| Windows, 64-bit Intel or AMD | `win-x64` | yes | started natively | started natively | a selection: the settings-file, notification, settings-transfer and Beam tests ([The tests on Windows](#the-tests-on-windows)); not the desktop, web or terminal tests |
| Windows on ARM | `win-arm64` | yes | started natively | started natively | none of its own |
| Windows, 32-bit | `win-x86` | yes | compatibility run as a 32-bit program on 64-bit Windows | compatibility run the same way | none of its own |
| macOS, Apple silicon | `osx-arm64` | yes | started natively | started natively | none of its own |
| macOS, Intel | `osx-x64` | yes | started natively | started natively | none of its own |
| Container image, `linux/amd64` | image | yes | started natively: the Monitoring's start conditions, the web UI and one Beam receive through a published port on that computer | not applicable | none of its own |
| Container image, `linux/arm64` | image | yes | started natively: the same | not applicable | none of its own |

The Linux ARM build is exercised under pinned QEMU user-mode emulation during release validation. This is compatibility evidence, not native-hardware testing.

## The tests on Windows

Each change runs a selection of the automated tests natively on 64-bit Windows: for this version 80 test classes with 2,326 tests. Among them are the 241 tests this version added for its notifications that need no window, browser or Linux terminal: Pushover's settings, credentials, sending and test message against local stand-ins, the sending that email, ntfy and Pushover share, ntfy's time limit, `outputTo: Notifications`, the rules the settings forms share, and the interactive console's Pushover form. One of them has a server whose certificate Windows doesn't trust: the send stops before Pushover's credentials are sent, and the error says that the certificate is not trusted. The selection also checks that an imported password, token or Pushover credential file can be read only by your user account.

The desktop app's own release check, on the seven GUI downloads it starts (`win-x86` as a compatibility run), sees Pushover's settings form initialize. Neither is the use of the desktop app or the web UI in a window or a browser: their own tests run on Linux only.

## What that leaves untested

- **macOS beyond the starts.** No workflow of the desktop app, the web UI or the interactive console was run on macOS by a person or by automation for this version: only the starts above, which don't show appearance, the terminal's keys, the automatic restart after a refresh or the window's icon. On Windows, a person used Beam in all three (next point).
- **A screen reader**, on any platform.
- **Browsers other than Chrome.** The web UI's pages are plain forms that also work without JavaScript, but Firefox and Safari were not part of the tests.
- **The desktop app's web interface beyond this computer.** Its local network choice was tested on Linux only, in an isolated network; no test let the app open a real browser or answer a firewall's question.
- **Beam beyond Linux and Windows.** Beam was tested between a Linux computer and a Windows computer, in both directions, with every pairing of the desktop app, the web UI and the interactive console, and its self-test runs on every platform above. By hand, settings were also received from another computer into a container on an Unraid server. Not tested: macOS with another computer, two Linux or two Windows computers, a router between two networks and a VPN ([What was tested](transfer.md#what-was-tested)). The newer notification settings, such as Pushover's, were sent by automated tests on one computer only, not yet between two ([Which Campertron can read a package](transfer.md#which-campertron-can-read-a-package)).
- **Real email, ntfy, Pushover, OpenClaw, webhook and recreation.gov servers.** The automated tests use local stand-ins and never reach the network. No message has been sent through the real Pushover service yet. No automated test has sent one to a real OpenClaw gateway or a real webhook receiver either.
- **OpenClaw and the webhook on Windows and macOS.** Their own automated tests ran on Linux only, for their settings, what they send and their forms. On Windows only the tests of the settings package include them.
- **The desktop app's and the web UI's settings forms for Pushover, for several providers and for email's Enabled setting on Windows and macOS.** Their own automated tests ran on Linux only. On Windows the rules they share and the interactive console's Pushover form are tested ([above](#the-tests-on-windows)), and on every platform it starts the desktop app's release check sees Pushover's form initialize.
- **32-bit systems.** `win-x86` was not run on 32-bit Windows, and `linux-arm` was not run on 32-bit ARM hardware. Avalonia, the desktop app's UI framework, supports 32-bit Windows commercially only and doesn't list 32-bit ARM Linux desktops.

If something doesn't work on your platform, please [open an issue](https://github.com/ShaunAnthonyHathaway/Campertron/issues) with the output of `CampertronConsole --version`.

## System requirements

- **Intel and AMD processors** (`win-x64`, `win-x86`, `linux-x64`, `osx-x64` and the `linux/amd64` image) need the x86-64-v2 instruction set (SSE4.2 and POPCNT), which practically every PC from the last decade has. On an older processor the program stops at startup with a message about missing instruction sets.
- **ARM processors** have no such requirement. Raspberry Pi 3 and 4 may start a little more slowly.
- **The desktop app** needs a graphical desktop.
- **The web UI** needs a current web browser.
- **The interactive console** needs a terminal; the arrow keys are offered only where the terminal can show their mark, and numbers always work.
- The downloads are self-contained: you don't need to install .NET.

## Verify your download

Each release has `SHA256SUMS.txt`. Download it next to your archive and run `sha256sum -c SHA256SUMS.txt --ignore-missing` (on macOS `shasum -a 256 <file>`, on Windows `Get-FileHash <file>` in PowerShell, then compare with the file's line). Each file also has a GitHub build attestation; with the [GitHub CLI](https://cli.github.com/):

```sh
gh attestation verify <the archive> --repo ShaunAnthonyHathaway/Campertron
```

The programs are not code-signed, and the macOS programs are not notarized ([what to do when your computer blocks one](../README.md#if-your-computer-blocks-the-program)).
