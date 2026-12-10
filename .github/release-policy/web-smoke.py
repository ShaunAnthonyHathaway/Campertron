#!/usr/bin/env python3
"""Web mode's release smoke test (v0.3.0's PR 12, decision D102; docs/ai-context/release-process.md §Release workflow).

Starts a released CampertronConsole in web mode (--web, D92) and checks what only a release artifact can show: that the
published program contains the web UI (CampertronWeb, its compiled pages and embedded files) and starts it on this computer
only, answers its health check, keeps its pages behind the password, serves the approved icon, writes only its own fixed
lines and stops cleanly. It is a smoke test: CampertronWebTests tests the web UI itself.

  python3 -I web-smoke.py native --app <the archive's CampertronConsole executable> --version <version> --icon <campertron.ico>
  python3 -I web-smoke.py container --image <a local image> --version <version> --icon <campertron.ico>

native runs the executable of an extracted release archive. On Linux its data folder is a new temporary XDG_DATA_HOME (and
an empty HOME that must stay empty). On Windows and macOS Campertron's data folder can't be redirected, so it runs only on a
fresh GitHub-hosted runner, as the release workflow's other native smoke tests do, where CampertronConfig and
CampertronCache must not exist before it starts; it removes the two folders afterwards. container runs a local image with
new temporary /config and /cache folders and its port published on 127.0.0.1 only; it never pulls or pushes an image.

Since v0.6.1 (decision D188) container always goes on to a container's Beam receive (container_beam; no option leaves it
out): the image's metadata (it exposes 8790/tcp and 8791/tcp and no other port; its entrypoint and user are unchanged), then
two more containers of the same image with new temporary folders: a receiver on Docker's bridge, its web UI's port and its
Beam port each published on 127.0.0.1 only, and a sender whose web UI listens on 127.0.0.1 only in this computer's network
namespace (the one place from which a port published on loopback can be reached). Each gets a password through its one-time
setup code; the receiver's "Receive settings by Beam…" must offer a container's two fields and nothing of the native choices
or of the container's own addresses, listen inside the container on port 8791, and show and copy only the address and host
port it was given (127.0.0.1 and the published port); the sender's web UI then pairs and delivers through that published
port; the receiver must take one transfer, close its listener, write nothing without a confirmation, and close a second
listener at Stop the receiver; its own network namespace must have opened no connection and sent no datagram (so it looked
up no name). Every setup code, password, cookie, form token, pairing code and transferred value stays in memory: none is
kept or shown, and each is removed from every diagnostic.

The web UI listens on a loopback address only (127.0.0.1 unless --listen names ::1; never another address) on a free port
this script picks. Nothing contacts another computer: no search, refresh or monitoring runs, and in web mode's own checks
no password is set (there the one-time setup code is never used, kept or shown: it is removed from every diagnostic). The program is stopped as a user's
service manager stops it (SIGTERM on Linux and macOS, CTRL_BREAK to its own process group on Windows; docker stop), and it
must end with exit code 0 and "Web UI: stopped.". Then its port must be closed, no process of it may remain and the
temporary folders are removed. A program that does not stop is stopped by force, and the smoke test fails. On Windows (TD-86)
its job object is asked at once and passes at once when it is empty; a process still in it is named and gets at most
JOB_SETTLE_TIMEOUT seconds to end by itself (the job asked every JOB_SETTLE_POLL seconds, by the monotonic clock): only an
empty job passes, and a process still there at the deadline is named again, fails the smoke test and is stopped by force.

Python 3.9 or later, the standard library only. Exit code 0 when every check passed, 1 when one failed (or the cleanup
failed), 2 when the command line was refused. The output names each check; a failure adds a GitHub error annotation and the
program's last lines with the setup code and the temporary folders' paths removed. No log or file is left behind.
"""

import argparse
import html
import http.client
import json
import math
import os
import re
import secrets
import shutil
import signal
import socket
import stat
import subprocess
import sys
import tempfile
import time
import urllib.parse

EXIT_PASSED, EXIT_FAILED, EXIT_REFUSED = 0, 1, 2

# ---- what the released program says and serves (CampertronWeb). WebSmokeContractTests (CampertronWebTests) checks these
# against the code, so a change of the web UI that this smoke test would refuse fails the normal CI first.
HEALTH_PATH = "/healthz"
HEALTH_TEXT = "ok"
HEALTHY_LINE = "Campertron's web UI answers."
UNHEALTHY_LINE = "Campertron's web UI does not answer."
CONTENT_SECURITY_POLICY = "default-src 'none'; script-src 'self'; style-src 'self'; img-src 'self'; font-src 'self'; connect-src 'self'; form-action 'self'; base-uri 'none'; frame-ancestors 'none'"
LISTENING_LOOPBACK = "Web UI: listening on http://{address}:{port} (this computer only); open http://{address}:{port}/ in a browser. A password is required."
LISTENING_EVERY_INTERFACE = "Web UI: listening on http://{address}:{port} (every network interface of this computer); open http://<this computer's address>:{port}/ in a browser. A password is required."
SETUP_CODE_INTRO = "Web UI: no password is set yet. Enter this one-time setup code in the browser to set it (valid for 30 minutes, for one use):"
SETUP_CODE_LINE = "Web UI setup code: >>> {code} <<<"
SETUP_CODE_ALPHABET = "ABCDEFGHJKMNPQRSTVWXYZ23456789"
STOPPED_LINE = "Web UI: stopped."
LISTEN_PROBLEM = "Error: --listen needs one IP address, such as 127.0.0.1 (this computer only) or 0.0.0.0 (every network interface), or the word localhost."
USAGE_LINE = "Usage: CampertronConsole --web [--listen <address>] [--port <port>]"
SETUP_PAGE_TITLE = "<title>Set the password – Campertron</title>"
CONTAINER_PORT = 8790
# ---- a container's Beam receive (v0.6.1, decision D188; WebSmokeContractTests checks these against the code too) ----
BEAM_CONTAINER_PORT = 8791
IMAGE_EXPOSED_PORTS = ("8790/tcp", "8791/tcp")
IMAGE_ENTRYPOINT = ("dotnet", "CampertronConsole.dll")
IMAGE_USER = "app"
TRANSFER_PATH = "/settings/transfer"
PAIRING_CODE = "[A-Z2-9]{4}-[A-Z2-9]{4}-[A-Z2-9]{4}"
CONFIRM_VALUE = "yes"
BEAM_ADDRESS_LINE = "Address: {address}"
BEAM_PORT_LINE = "Port: {port}"
BEAM_TIME_LEFT_LINE = "The receiver stops by itself in 10 minutes if no sender pairs."
BEAM_DELIVERED = "The receiver has the settings."
BEAM_STOPPED = "Stopped. Nothing was changed."
BEAM_CAME_BY_BEAM_ID = "came-by-beam"
BEAM_NATIVE_WORDS = ("This computer only", "Local network")
BEAM_DESTINATION_QUESTION = "Where is the receiving Campertron?"
BEAM_DESTINATION_FIELD = "destination"
BEAM_DESTINATION_ANOTHER = "another"
BEAM_DESTINATION_THIS_DISABLED = r'<input type="radio" id="beam-destination-this" name="destination" value="this"[^>]* disabled="disabled"'
BEAM_SETTLE_TIMEOUT = 60.0
SMOKE_SEARCH = ("displayName: %s\nautoRun: false\ncampgroundID: '232447'\ntotalHumans: 2\nsearchBy: DaysOut\nsearchValue: 10\nsearchValueDates: []\n"
                "showMonday: true\nshowTuesday: true\nshowWednesday: true\nshowThursday: true\nshowFriday: true\nshowSaturday: true\nshowSunday: true\n"
                "includeEquipment: []\nexcludeEquipment: []\nincludeSites: []\nexcludeSites: []\nincludeAttributes: []\nexcludeAttributes: []\n"
                "includeCampsiteType: []\nexcludeCampsiteType: []\nconsecutiveDays: 1\n")
# what the smoke test's own lines and diagnostics must never hold: each setup code, password, cookie, form token, pairing code
# and transferred value is registered here when it is first known, and is removed from everything that is shown
SECRETS = []
SHOWN = []
# the files web mode itself may create in a new settings folder: its keys (WebKeyRepository), nothing else (no settings
# file, no password, no campground data, no Camp.History, no monitoring lock)
OWN_FILES = ("Web.keys",)

LOOPBACK_ADDRESSES = ("127.0.0.1", "::1")
TIMESTAMP = r"\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}  "
CODE = "[" + SETUP_CODE_ALPHABET + "]{4}-[" + SETUP_CODE_ALPHABET + "]{4}-[" + SETUP_CODE_ALPHABET + "]{4}"
VERSION_PATTERN = re.compile(r"^[0-9A-Za-z][0-9A-Za-z.+-]{0,63}$")
IMAGE_PATTERN = re.compile(r"^[a-z0-9][a-z0-9._/-]{0,127}(:[A-Za-z0-9_][A-Za-z0-9._-]{0,127})?$")
# ASP.NET Core's console logger and its host's status messages, which web mode turns off (D81)
FRAMEWORK_LOG = re.compile(r"^(info|warn|fail|crit|dbug|trce): |Microsoft\.(AspNetCore|Hosting|Extensions)|Now listening on|Application started|Hosting environment|Content root path|Application is shutting down")
STACK_TRACE = re.compile(r"^\s+at \S|Exception\b|^Unhandled ")

START_TIMEOUT_DEFAULT, STOP_TIMEOUT_DEFAULT, REQUEST_TIMEOUT = 90.0, 30.0, 10.0
TIMEOUT_LIMIT = 600.0
POLL = 0.1
# Windows (TD-86): after the web UI ended, how long a process of its job object that is still ending may take to end by
# itself, and how often the job is asked meanwhile. Only an empty job passes, never the time: the wait ends at once when
# the job is empty, and a process still there at the deadline fails. A process's own end takes milliseconds; 2 seconds is
# far more than that and far less than the step's 5 minutes and the stop's 30 seconds.
JOB_SETTLE_TIMEOUT, JOB_SETTLE_POLL = 2.0, 0.05
# the job's process IDs read at most, the processes one description names at most, and the length of each line
JOB_ID_SLOTS, JOB_DESCRIBE_LIMIT, JOB_LINE_LIMIT, JOB_COMMAND_LIMIT = 64, 16, 400, 200
MAX_BODY = 1024 * 1024
# web mode writes about 500 bytes when it starts; far more is a logger that was turned on
OUTPUT_LIMIT = 256 * 1024
# the platform this runs on (the tests replace it to check the refusals of the platforms they can't run)
PLATFORM = sys.platform
WINDOWS = PLATFORM == "win32"


class Refused(Exception):
    """The command line or the environment can't be used: nothing was started (exit code 2)."""


class Failed(Exception):
    """A check failed (exit code 1)."""


def say(text):
    SHOWN.append(text)
    print("web-smoke: " + text, flush=True)


def secret(value):
    """Registers a value that must never be shown (a code, a password, a cookie, a token, a transferred value)."""
    if value and value not in SECRETS:
        SECRETS.append(value)
    return value


# ---- what may be shown ----

def redact(text, paths=()):
    """The text without the setup code and without the temporary folders' paths, with control characters escaped."""
    text = re.sub(r">>>.*?<<<", ">>> [setup code removed] <<<", text)
    text = re.sub(CODE, "[setup code removed]", text)
    text = re.sub(PAIRING_CODE, "[code removed]", text)
    for value in sorted(SECRETS, key=len, reverse=True):
        text = text.replace(value, "[removed]")
    for path in sorted((p for p in paths if p), key=len, reverse=True):
        text = text.replace(path, "<smoke folder>")
    return "".join(c if c == "\n" or (c.isprintable() and c != "\x1b") else "\\x%02x" % ord(c) for c in text)


def tail(text, paths, lines=40, width=300):
    shown = [line[:width] for line in redact(text, paths).splitlines()[-lines:]]
    return "\n".join("    | " + line for line in shown) if shown else "    | (nothing)"


# ---- the command line ----

def parse(argv):
    parser = argparse.ArgumentParser(prog="web-smoke.py", description="Web mode's release smoke test.", allow_abbrev=False)
    modes = parser.add_subparsers(dest="mode", required=True)
    for name in ("native", "container"):
        mode = modes.add_parser(name, allow_abbrev=False)
        if name == "native":
            mode.add_argument("--app", required=True, help="the extracted release archive's CampertronConsole executable")
            mode.add_argument("--listen", default="127.0.0.1", help="127.0.0.1 (the default) or ::1; never another address")
            mode.add_argument("--port", type=int, default=0, help="a free port from 1024 to 65535; by default one is picked")
        else:
            mode.add_argument("--image", required=True, help="a local image (never pulled)")
        mode.add_argument("--version", required=True, help="the version the program must report")
        mode.add_argument("--icon", required=True, help="the approved campertron.ico the web UI must serve")
        mode.add_argument("--start-timeout", type=float, default=START_TIMEOUT_DEFAULT)
        mode.add_argument("--stop-timeout", type=float, default=STOP_TIMEOUT_DEFAULT)
    try:
        return parser.parse_args(argv)
    except SystemExit as exit_:
        raise Refused("the command line was refused (see above)") from exit_


def check_inputs(args):
    if sys.version_info < (3, 9):
        raise Refused("Python 3.9 or later is needed")
    if not VERSION_PATTERN.match(args.version):
        raise Refused("--version is not a version")
    for name in ("start_timeout", "stop_timeout"):
        value = getattr(args, name)
        if not (0 < value <= TIMEOUT_LIMIT):
            raise Refused("--%s must be more than 0 and at most %d seconds" % (name.replace("_", "-"), TIMEOUT_LIMIT))
    if not os.path.isfile(args.icon) or os.path.getsize(args.icon) == 0:
        raise Refused("--icon is not a file")
    if args.mode == "native":
        if args.listen not in LOOPBACK_ADDRESSES:
            raise Refused("--listen must be a loopback address (127.0.0.1 or ::1): the smoke test never listens beyond this computer")
        if args.port != 0 and not (1024 <= args.port <= 65535):
            raise Refused("--port must be from 1024 to 65535")
        app = args.app
        if not app or app.startswith("-") or not os.path.isabs(app):
            raise Refused("--app must be the absolute path of the extracted archive's CampertronConsole executable")
        if os.path.basename(app) != ("CampertronConsole.exe" if WINDOWS else "CampertronConsole"):
            raise Refused("--app must name the release archive's CampertronConsole executable")
        if not os.path.isfile(app):
            raise Refused("--app does not exist")
        if not WINDOWS and not os.access(app, os.X_OK):
            raise Refused("--app is not executable")
        for neighbor in ("CampertronWeb.dll", "CampertronLibrary.dll"):
            if not os.path.isfile(os.path.join(os.path.dirname(app), neighbor)):
                raise Refused("--app's folder has no " + neighbor + ": it is not an extracted release archive")
    else:
        if not PLATFORM.startswith("linux"):
            raise Refused("container runs only on Linux")
        if not IMAGE_PATTERN.match(args.image):
            raise Refused("--image is not a local image name")
        if shutil.which("docker") is None:
            raise Refused("docker is not available")


# ---- processes ----

class WindowsJob:
    """A job object for the web UI's process on Windows: it shows whether a process of it remains, and it ends them all
    when the smoke test ends in any way (JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE)."""

    def __init__(self, process):
        import ctypes
        from ctypes import wintypes
        self.ctypes = ctypes
        kernel32 = ctypes.WinDLL("kernel32", use_last_error=True)
        kernel32.CreateJobObjectW.argtypes = [ctypes.c_void_p, wintypes.LPCWSTR]
        kernel32.CreateJobObjectW.restype = wintypes.HANDLE
        kernel32.SetInformationJobObject.argtypes = [wintypes.HANDLE, ctypes.c_int, ctypes.c_void_p, wintypes.DWORD]
        kernel32.SetInformationJobObject.restype = wintypes.BOOL
        kernel32.AssignProcessToJobObject.argtypes = [wintypes.HANDLE, wintypes.HANDLE]
        kernel32.AssignProcessToJobObject.restype = wintypes.BOOL
        kernel32.QueryInformationJobObject.argtypes = [wintypes.HANDLE, ctypes.c_int, ctypes.c_void_p, wintypes.DWORD, ctypes.c_void_p]
        kernel32.QueryInformationJobObject.restype = wintypes.BOOL
        kernel32.TerminateJobObject.argtypes = [wintypes.HANDLE, wintypes.UINT]
        kernel32.TerminateJobObject.restype = wintypes.BOOL
        kernel32.CloseHandle.argtypes = [wintypes.HANDLE]
        kernel32.CloseHandle.restype = wintypes.BOOL
        # what names a process of the job (TD-86's diagnostics): read only, never a change of a process
        kernel32.OpenProcess.argtypes = [wintypes.DWORD, wintypes.BOOL, wintypes.DWORD]
        kernel32.OpenProcess.restype = wintypes.HANDLE
        kernel32.QueryFullProcessImageNameW.argtypes = [wintypes.HANDLE, wintypes.DWORD, wintypes.LPWSTR, ctypes.POINTER(wintypes.DWORD)]
        kernel32.QueryFullProcessImageNameW.restype = wintypes.BOOL
        kernel32.WaitForSingleObject.argtypes = [wintypes.HANDLE, wintypes.DWORD]
        kernel32.WaitForSingleObject.restype = wintypes.DWORD
        kernel32.GetExitCodeProcess.argtypes = [wintypes.HANDLE, ctypes.POINTER(wintypes.DWORD)]
        kernel32.GetExitCodeProcess.restype = wintypes.BOOL
        kernel32.GetProcessTimes.argtypes = [wintypes.HANDLE] + [ctypes.POINTER(wintypes.FILETIME)] * 4
        kernel32.GetProcessTimes.restype = wintypes.BOOL
        kernel32.GetSystemTimeAsFileTime.argtypes = [ctypes.POINTER(wintypes.FILETIME)]
        kernel32.GetSystemTimeAsFileTime.restype = None
        kernel32.CreateToolhelp32Snapshot.argtypes = [wintypes.DWORD, wintypes.DWORD]
        kernel32.CreateToolhelp32Snapshot.restype = wintypes.HANDLE
        kernel32.Process32FirstW.argtypes = [wintypes.HANDLE, ctypes.c_void_p]
        kernel32.Process32FirstW.restype = wintypes.BOOL
        kernel32.Process32NextW.argtypes = [wintypes.HANDLE, ctypes.c_void_p]
        kernel32.Process32NextW.restype = wintypes.BOOL
        ntdll = ctypes.WinDLL("ntdll")
        ntdll.NtQueryInformationProcess.argtypes = [wintypes.HANDLE, ctypes.c_int, ctypes.c_void_p, wintypes.ULONG, ctypes.POINTER(wintypes.ULONG)]
        ntdll.NtQueryInformationProcess.restype = ctypes.c_long
        self.kernel32, self.ntdll, self.wintypes = kernel32, ntdll, wintypes

        class Basic(ctypes.Structure):
            _fields_ = [("PerProcessUserTimeLimit", ctypes.c_int64), ("PerJobUserTimeLimit", ctypes.c_int64),
                        ("LimitFlags", wintypes.DWORD), ("MinimumWorkingSetSize", ctypes.c_size_t),
                        ("MaximumWorkingSetSize", ctypes.c_size_t), ("ActiveProcessLimit", wintypes.DWORD),
                        ("Affinity", ctypes.c_size_t), ("PriorityClass", wintypes.DWORD), ("SchedulingClass", wintypes.DWORD)]

        class Io(ctypes.Structure):
            _fields_ = [(n, ctypes.c_uint64) for n in ("ReadOperationCount", "WriteOperationCount", "OtherOperationCount",
                                                         "ReadTransferCount", "WriteTransferCount", "OtherTransferCount")]

        class Extended(ctypes.Structure):
            _fields_ = [("BasicLimitInformation", Basic), ("IoInfo", Io), ("ProcessMemoryLimit", ctypes.c_size_t),
                        ("JobMemoryLimit", ctypes.c_size_t), ("PeakProcessMemoryUsed", ctypes.c_size_t),
                        ("PeakJobMemoryUsed", ctypes.c_size_t)]

        class Accounting(ctypes.Structure):
            _fields_ = [("TotalUserTime", ctypes.c_int64), ("TotalKernelTime", ctypes.c_int64),
                        ("ThisPeriodTotalUserTime", ctypes.c_int64), ("ThisPeriodTotalKernelTime", ctypes.c_int64),
                        ("TotalPageFaultCount", wintypes.DWORD), ("TotalProcesses", wintypes.DWORD),
                        ("ActiveProcesses", wintypes.DWORD), ("TotalTerminatedProcesses", wintypes.DWORD)]

        class IdList(ctypes.Structure):
            _fields_ = [("NumberOfAssignedProcesses", wintypes.DWORD), ("NumberOfProcessIdsInList", wintypes.DWORD),
                        ("ProcessIdList", ctypes.c_size_t * JOB_ID_SLOTS)]

        class Entry(ctypes.Structure):
            _fields_ = [("dwSize", wintypes.DWORD), ("cntUsage", wintypes.DWORD), ("th32ProcessID", wintypes.DWORD),
                        ("th32DefaultHeapID", ctypes.c_size_t), ("th32ModuleID", wintypes.DWORD), ("cntThreads", wintypes.DWORD),
                        ("th32ParentProcessID", wintypes.DWORD), ("pcPriClassBase", ctypes.c_long), ("dwFlags", wintypes.DWORD),
                        ("szExeFile", ctypes.c_wchar * 260)]

        class UnicodeString(ctypes.Structure):
            _fields_ = [("Length", wintypes.USHORT), ("MaximumLength", wintypes.USHORT), ("Buffer", ctypes.c_void_p)]

        self.Accounting, self.IdList, self.Entry, self.UnicodeString = Accounting, IdList, Entry, UnicodeString
        self.handle = kernel32.CreateJobObjectW(None, None)
        if not self.handle:
            raise Failed("the smoke test can't create a job object for the web UI's process (error %d)" % ctypes.get_last_error())
        limits = Extended()
        limits.BasicLimitInformation.LimitFlags = 0x2000  # JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE
        if not kernel32.SetInformationJobObject(self.handle, 9, ctypes.byref(limits), ctypes.sizeof(limits)):
            raise Failed("the smoke test can't set its job object's limits (error %d)" % ctypes.get_last_error())
        if not kernel32.AssignProcessToJobObject(self.handle, int(process._handle)):
            raise Failed("the smoke test can't put the web UI's process in its job object (error %d)" % ctypes.get_last_error())

    def accounting(self):
        info = self.Accounting()
        if not self.kernel32.QueryInformationJobObject(self.handle, 1, self.ctypes.byref(info), self.ctypes.sizeof(info), None):
            raise Failed("the smoke test can't read its job object (error %d)" % self.ctypes.get_last_error())
        return info

    def active(self):
        return int(self.accounting().ActiveProcesses)

    def totals(self):
        """(the processes the job has held in all, those still running in it)"""
        info = self.accounting()
        return int(info.TotalProcesses), int(info.ActiveProcesses)

    def process_ids(self):
        """(the IDs of the job's processes, at most JOB_ID_SLOTS of them; how many it holds)"""
        ids = self.IdList()
        if not self.kernel32.QueryInformationJobObject(self.handle, 3, self.ctypes.byref(ids), self.ctypes.sizeof(ids), None):
            error = self.ctypes.get_last_error()
            if error != 234:  # ERROR_MORE_DATA: more processes than slots; the first ones are listed
                raise Failed("the smoke test can't list its job object's processes (error %d)" % error)
        listed = min(int(ids.NumberOfProcessIdsInList), JOB_ID_SLOTS)
        return [int(ids.ProcessIdList[i]) for i in range(listed)], int(ids.NumberOfAssignedProcesses)

    def snapshot(self):
        """This computer's processes as Windows lists them: {ID: (executable's name, parent's ID)}; {} if unreadable."""
        ctypes, k, names = self.ctypes, self.kernel32, {}
        handle = k.CreateToolhelp32Snapshot(2, 0)  # TH32CS_SNAPPROCESS
        if not handle or handle == ctypes.c_void_p(-1).value:
            return names
        try:
            entry = self.Entry()
            entry.dwSize = ctypes.sizeof(entry)
            more = k.Process32FirstW(handle, ctypes.byref(entry))
            while more and len(names) < 65536:
                names[int(entry.th32ProcessID)] = (entry.szExeFile, int(entry.th32ParentProcessID))
                more = k.Process32NextW(handle, ctypes.byref(entry))
        finally:
            k.CloseHandle(handle)
        return names

    def facts(self, pid):
        """What Windows says of one process, read only: its image, whether it still runs (else its exit code), how long
        ago it started and its command line; what can't be read is left out."""
        ctypes, k, w = self.ctypes, self.kernel32, self.wintypes
        handle = k.OpenProcess(0x1000 | 0x100000, False, pid)  # PROCESS_QUERY_LIMITED_INFORMATION | SYNCHRONIZE
        if not handle:
            return {"error": "can't be opened (error %d)" % ctypes.get_last_error()}
        facts = {}
        try:
            size = w.DWORD(1024)
            image = ctypes.create_unicode_buffer(1024)
            if k.QueryFullProcessImageNameW(handle, 0, image, ctypes.byref(size)):
                facts["image"] = image.value
            if k.WaitForSingleObject(handle, 0) == 0:  # WAIT_OBJECT_0: it has ended
                code = w.DWORD()
                facts["state"] = "ended with exit code %d" % code.value if k.GetExitCodeProcess(handle, ctypes.byref(code)) else "ended"
            else:
                facts["state"] = "running"
            times = [w.FILETIME() for _ in range(4)]
            if k.GetProcessTimes(handle, *[ctypes.byref(t) for t in times]):
                now = w.FILETIME()
                k.GetSystemTimeAsFileTime(ctypes.byref(now))
                ticks = lambda t: (t.dwHighDateTime << 32) | t.dwLowDateTime
                facts["age"] = (ticks(now) - ticks(times[0])) / 1e7
            facts["command"] = self.command_line(handle)
        finally:
            k.CloseHandle(handle)
        return facts

    def command_line(self, handle):
        ctypes = self.ctypes
        buffer = ctypes.create_string_buffer(8192)
        length = self.wintypes.ULONG(0)
        if self.ntdll.NtQueryInformationProcess(handle, 60, buffer, ctypes.sizeof(buffer), ctypes.byref(length)) != 0:
            return None  # ProcessCommandLineInformation could not be read
        text = self.UnicodeString.from_buffer(buffer)
        start, end = ctypes.addressof(buffer), ctypes.addressof(buffer) + ctypes.sizeof(buffer)
        if not text.Buffer or text.Length == 0:
            return ""
        if not (start <= text.Buffer and text.Buffer + text.Length <= end):
            return None  # never read memory outside the buffer
        return ctypes.wstring_at(text.Buffer, text.Length // 2)

    def describe(self, paths=()):
        try:
            pids, assigned = self.process_ids()
        except Failed:
            raise
        except Exception as error:  # a job that can't be listed fails as one that can't be read
            raise Failed("the smoke test can't list its job object's processes (%s)" % type(error).__name__)
        try:
            names = self.snapshot()
        except Exception:  # the names are evidence only: without them the processes are named by their IDs
            names = {}
        return describe_processes(pids, assigned, self.facts, names, paths)

    def terminate(self):
        if not self.kernel32.TerminateJobObject(self.handle, 1):
            say("the job object's processes could not be ended (error %d)" % self.ctypes.get_last_error())

    def close(self):
        if self.handle:
            self.kernel32.CloseHandle(self.handle)
            self.handle = None


def wait_until_empty(count, timeout=JOB_SETTLE_TIMEOUT, poll=JOB_SETTLE_POLL, clock=None, sleep=None):
    """Asks count() (how many processes still run) until it says 0 or the deadline, timeout seconds after the first
    question by the monotonic clock, has passed: (its last answer, the seconds waited, the questions asked). The first
    question is asked at once, and nothing waits when it says 0; then one at least every poll seconds and one at the
    deadline, never more than timeout / poll + 2 in all (a sleep that returns early ends it sooner, never later). Only a 0
    ends it before the deadline, and only a 0 passes. A question that fails raises (Failed)."""
    clock = clock or time.monotonic
    sleep = sleep or time.sleep
    start = clock()
    deadline = start + timeout
    limit = int(math.ceil(timeout / poll)) + 2
    left, asked = count(), 1
    while left > 0 and asked < limit:
        now = clock()
        if now >= deadline:
            break
        sleep(min(poll, deadline - now))
        left, asked = count(), asked + 1
    return left, clock() - start, asked


def describe_processes(pids, assigned, facts, names, paths=()):
    """The lines that name a job object's processes: each one's ID, image, parent (its ID and name), whether it still
    runs or how it ended, how long ago it started and its command line, from facts(pid) (a dict; what can't be read is
    left out) and names ({ID: (executable's name, parent's ID)}, this computer's processes). At most JOB_DESCRIBE_LIMIT
    lines of at most JOB_LINE_LIMIT characters, then how many more there are; no setup code or smoke folder in them."""
    lines = []
    for pid in pids[:JOB_DESCRIBE_LIMIT]:
        try:
            known = facts(pid)
        except Exception as error:  # a description never fails the cleanup
            known = {"error": "not readable (%s)" % type(error).__name__}
        name, parent = names.get(pid, (None, None))
        parts = ["process %d" % pid, known.get("image") or name or "image unknown"]
        if parent is None:
            parts.append("parent unknown")
        else:
            parent_name = names.get(parent, (None, None))[0]
            parts.append("parent %d%s" % (parent, " (%s)" % parent_name if parent_name else ""))
        parts.append(known.get("state") or "state unknown")
        if known.get("age") is not None:
            parts.append("started %.3f s ago" % known["age"])
        if known.get("error"):
            parts.append(known["error"])
        command = known.get("command")  # redacted before it is cut: a cut never leaves part of a code or a folder
        parts.append("command line: " + ("unknown" if command is None else redact(command, paths)[:JOB_COMMAND_LIMIT]))
        lines.append(redact(", ".join(parts), paths)[:JOB_LINE_LIMIT])
    more = max(len(pids), assigned) - len(lines)
    if more > 0:
        lines.append("and %d more not named" % more)
    return lines


def processes(count):
    return "%d process%s" % (count, "" if count == 1 else "es")


def report_job(job, paths, moment):
    """Windows: what the web UI's job object holds at a moment, its processes named (evidence only, TD-86)."""
    total, active = job.totals()
    say("job object %s: %s running, %s in all" % (moment, processes(active), processes(total)))
    for line in job.describe(paths):
        say("  " + line)


def settle_job(job, paths, moment, timeout=JOB_SETTLE_TIMEOUT, poll=JOB_SETTLE_POLL):
    """Windows (TD-86): how many processes of the web UI's job object still run `moment`. Empty, 0 at once, without a
    wait. Else they are named, the job is asked until it is empty or the deadline has passed (wait_until_empty), and those
    still running then are named again. Only 0 passes; a failed question raises (Failed)."""
    total, active = job.totals()
    if active == 0:
        say("job object %s: empty (%s in all)" % (moment, processes(total)))
        return 0
    say("job object %s: %s of %s still running; it may take up to %.1f s to end by itself:" % (moment, active, processes(total), timeout))
    for line in job.describe(paths):
        say("  " + line)
    left, waited, asked = wait_until_empty(job.active, timeout, poll)
    if left == 0:
        say("job object %s: empty after %.3f s (%d questions)" % (moment, waited, asked))
        return 0
    say("job object %s: %s still running after %.3f s (%d questions):" % (moment, processes(left), waited, asked))
    for line in job.describe(paths):
        say("  " + line)
    return left


def linux_parent_death_signal():
    """In the child before exec (Linux): SIGTERM when the smoke test's process ends, so a killed smoke test leaves no web UI."""
    import ctypes
    libc = ctypes.CDLL(None, use_errno=True)
    libc.prctl(1, int(signal.SIGTERM), 0, 0, 0)  # PR_SET_PDEATHSIG


class Program:
    """The released program in web mode, started from an argument list (never a shell), its output in files of the smoke
    test's private folder (no pipe that could fill), in a process group of its own."""

    def __init__(self, argv, env, folder):
        self.out_path = os.path.join(folder, "stdout.txt")
        self.err_path = os.path.join(folder, "stderr.txt")
        self.job = None
        self.settled = None
        with open(self.out_path, "wb") as out, open(self.err_path, "wb") as err:
            options = dict(stdin=subprocess.DEVNULL, stdout=out, stderr=err, env=env, close_fds=True)
            if WINDOWS:
                options["creationflags"] = subprocess.CREATE_NEW_PROCESS_GROUP
            else:
                options["start_new_session"] = True
                if PLATFORM.startswith("linux"):
                    options["preexec_fn"] = linux_parent_death_signal
            self.process = subprocess.Popen(argv, **options)
        if WINDOWS:
            try:
                self.job = WindowsJob(self.process)
            except Failed:
                self.process.kill()
                self.process.wait(30)
                raise

    def output(self):
        return read_text(self.out_path), read_text(self.err_path)

    def running(self):
        return self.process.poll() is None

    def stop_gracefully(self):
        """What a service manager sends: SIGTERM (Linux, macOS) or CTRL_BREAK to its process group (Windows)."""
        if not self.running():
            return
        if WINDOWS:
            os.kill(self.process.pid, signal.CTRL_BREAK_EVENT)
        else:
            self.process.send_signal(signal.SIGTERM)

    def wait(self, timeout):
        try:
            return self.process.wait(timeout)
        except subprocess.TimeoutExpired:
            return None

    def remaining(self):
        """Whether a process of the web UI's process group (Unix) or job object (Windows) still runs after it ended."""
        if WINDOWS:
            return self.job is not None and self.job.active() > 0
        try:
            os.killpg(self.process.pid, 0)
            return True
        except ProcessLookupError:
            return False
        except PermissionError:
            return True

    def remaining_after_stop(self, paths=()):
        """After the web UI ended: whether a process of it still runs. Unix: remaining(), its process group asked once,
        as before. Windows (TD-86): its job object, through settle_job once; later questions ask at once, and a job that
        did not become empty in time stays a failure."""
        if not WINDOWS or self.job is None:
            return self.remaining()
        if self.settled is None:
            self.settled = settle_job(self.job, paths, "after the web UI ended") == 0
            return not self.settled
        return not self.settled or self.remaining()

    def remaining_after_force(self, paths=()):
        """After a stop by force: whether a process of it still runs. Unix: remaining(), as before. Windows: its job
        object through settle_job (a process that was ended by force can take a moment to go), naming what stays."""
        if not WINDOWS or self.job is None:
            return self.remaining()
        return settle_job(self.job, paths, "after the stop by force") > 0

    def force(self):
        """The last resort: every process of it, at once."""
        if WINDOWS:
            if self.job is not None:
                self.job.terminate()
            if self.running():
                self.process.kill()
        else:
            try:
                os.killpg(self.process.pid, signal.SIGKILL)
            except ProcessLookupError:
                pass
        self.wait(30)

    def close(self):
        if self.job is not None:
            self.job.close()


def read_text(path):
    try:
        with open(path, "rb") as file:
            # without a byte order mark, in case a console writes one before its first line
            return file.read(OUTPUT_LIMIT + 1).decode("utf-8", "replace").lstrip("\ufeff")
    except FileNotFoundError:
        return ""


def run_briefly(argv, env, timeout=60.0):
    """A short run of the program (a refused command line, --healthcheck): its exit code and output."""
    try:
        done = subprocess.run(argv, stdin=subprocess.DEVNULL, capture_output=True, env=env, timeout=timeout)
    except subprocess.TimeoutExpired:
        raise Failed("%s did not end within %d seconds" % (" ".join(argv[1:]), timeout))
    return done.returncode, done.stdout.decode("utf-8", "replace").replace("\r\n", "\n"), done.stderr.decode("utf-8", "replace").replace("\r\n", "\n")


# ---- the network ----

def family(address):
    return socket.AF_INET6 if ":" in address else socket.AF_INET


def free_port(address):
    with socket.socket(family(address), socket.SOCK_STREAM) as probe:
        probe.bind((address, 0))
        return probe.getsockname()[1]


def port_open(address, port, timeout=10.0):
    if address not in LOOPBACK_ADDRESSES:
        raise Failed("the smoke test asks only this computer's loopback address")
    with socket.socket(family(address), socket.SOCK_STREAM) as probe:
        probe.settimeout(timeout)
        try:
            probe.connect((address, port))
            return True
        except (ConnectionRefusedError, ConnectionResetError):
            return False
        except socket.timeout:
            raise Failed("port %d did not answer or refuse within %d seconds" % (port, timeout))
        except OSError as error:
            if error.errno in (111, 61, 10061):
                return False
            raise


class Response:
    def __init__(self, status, headers, body):
        self.status, self.headers, self.body = status, headers, body

    def header(self, name):
        values = [v for (k, v) in self.headers if k.lower() == name.lower()]
        return values[0] if values else None

    def all(self, name):
        return [v for (k, v) in self.headers if k.lower() == name.lower()]


def request(address, port, method, path, headers=None, body=None):
    """One HTTP/1.1 request to the web UI, directly (no proxy, no redirect followed, no cookie kept), and only on this
    computer: the smoke test never talks to another."""
    if address not in LOOPBACK_ADDRESSES:
        raise Failed("the smoke test asks only this computer's loopback address")
    connection = http.client.HTTPConnection(address, port, timeout=REQUEST_TIMEOUT)
    try:
        connection.request(method, path, body=body, headers=headers or {})
        answer = connection.getresponse()
        data = answer.read(MAX_BODY + 1)
        if len(data) > MAX_BODY:
            raise Failed("%s %s answered with more than %d bytes" % (method, path, MAX_BODY))
        return Response(answer.status, answer.getheaders(), data)
    except (OSError, http.client.HTTPException) as error:
        raise Failed("%s %s got no answer (%s)" % (method, path, type(error).__name__))
    finally:
        connection.close()


# ---- the checks ----

def expect(condition, message):
    if not condition:
        raise Failed(message)


def check_lines(stdout, stderr, version, settings, listening):
    """The start's lines: exactly web mode's own (its identity and settings folder, where it listens, the setup code's
    two lines), nothing on standard error, no ASP.NET Core log line, no exception."""
    lines = stdout.replace("\r\n", "\n").splitlines()
    for line in lines + stderr.splitlines():
        expect(not FRAMEWORK_LOG.search(line), "ASP.NET Core wrote to the console (its logging must be off)")
        expect(not STACK_TRACE.search(line), "the output has an exception or a stack trace")
    expect(stderr.strip() == "", "the web UI wrote to standard error")
    expect(len(lines) >= 4, "the web UI did not write its four start lines")
    identity = re.match("^" + TIMESTAMP + r"CampertronConsole " + re.escape(version) + r"(\+[0-9a-f]+)? \| .+ \| settings (?P<settings>.+) \| web UI$", lines[0])
    expect(identity is not None, "the first line is not web mode's start line for CampertronConsole " + version)
    shown = identity.group("settings")
    same = shown == settings or (WINDOWS and os.path.normcase(os.path.normpath(shown)) == os.path.normcase(os.path.normpath(settings)))
    expect(same, "the web UI did not use the smoke test's own settings folder")
    expect(re.match("^" + TIMESTAMP + re.escape(listening) + "$", lines[1]) is not None,
           "the web UI does not say that it listens where it was told to (exactly: " + listening + ")")
    expect(re.match("^" + TIMESTAMP + re.escape(SETUP_CODE_INTRO) + "$", lines[2]) is not None, "the setup code's first line is missing")
    code = re.match("^" + TIMESTAMP + re.escape(SETUP_CODE_LINE.split("{code}")[0]) + "(" + CODE + ")" + re.escape(SETUP_CODE_LINE.split("{code}")[1]) + "$", lines[3])
    expect(code is not None, "the setup code's line does not have its shape (XXXX-XXXX-XXXX between >>> and <<<)")
    # the code itself stays in memory: it is compared with what the web UI serves, and never shown
    return lines, code.group(1)


def check_stopped(stdout, stderr, started_lines):
    lines = stdout.replace("\r\n", "\n").splitlines()
    for line in lines + stderr.splitlines():
        expect(not FRAMEWORK_LOG.search(line), "ASP.NET Core wrote to the console while the web UI stopped")
        expect(not STACK_TRACE.search(line), "the output has an exception or a stack trace")
    expect(stderr.strip() == "", "the web UI wrote to standard error")
    expect(lines[:len(started_lines)] == started_lines, "the start lines changed")
    rest = lines[len(started_lines):]
    expect(len(rest) == 1 and re.match("^" + TIMESTAMP + re.escape(STOPPED_LINE) + "$", rest[0]) is not None,
           "the web UI did not end with exactly one more line, \"" + STOPPED_LINE + "\"")


def check_headers(answer, what, cache="no-store"):
    """The security headers of every answer (WebSecurity.Headers). cache: a directive Cache-Control must have, or its
    whole value for an embedded file, or None."""
    expect(answer.header("Content-Security-Policy") == CONTENT_SECURITY_POLICY, what + " lacks the web UI's Content-Security-Policy")
    expect(answer.header("X-Content-Type-Options") == "nosniff", what + " lacks X-Content-Type-Options: nosniff")
    expect(answer.header("X-Frame-Options") == "DENY", what + " lacks X-Frame-Options: DENY")
    expect(answer.header("Referrer-Policy") == "same-origin", what + " lacks Referrer-Policy: same-origin")
    expect(answer.header("Server") is None, what + " names its server")
    if cache == "no-store":
        directives = [d.strip() for d in (answer.header("Cache-Control") or "").split(",")]
        expect("no-store" in directives, what + " may be stored (Cache-Control has no no-store)")
    elif cache is not None:
        expect(answer.header("Cache-Control") == cache, what + " lacks Cache-Control: " + cache)


def check_http(address, port, icon, setup_code):
    """The web UI as a browser and a stranger see it: the health answer, the request checks, the password's boundary, the
    setup page with only its own files, and the approved icon. Nothing is signed in, set or changed."""
    host = "[%s]:%d" % (address, port) if ":" in address else "%s:%d" % (address, port)
    origin = "http://" + host

    health = request(address, port, "GET", HEALTH_PATH)
    expect(health.status == 200 and health.body == HEALTH_TEXT.encode(), "GET /healthz did not answer 200 with \"ok\"")
    expect(health.header("Content-Type") == "text/plain; charset=utf-8", "GET /healthz is not text/plain; charset=utf-8")
    check_headers(health, "GET /healthz")
    head = request(address, port, "HEAD", HEALTH_PATH)
    expect(head.status == 200 and head.body == b"", "HEAD /healthz did not answer 200 without a body")
    say("health answer: ok (GET and HEAD /healthz, only \"ok\", the security headers)")

    expect(request(address, port, "GET", HEALTH_PATH, {"Host": "smoke.invalid"}).status == 400, "a request for another host name was not refused (400)")
    wrong = request(address, port, "PUT", HEALTH_PATH)
    expect(wrong.status == 405 and wrong.header("Allow") == "GET, HEAD, POST", "PUT was not refused (405, Allow: GET, HEAD, POST)")
    expect(request(address, port, "POST", "/monitoring", {"Content-Type": "application/x-www-form-urlencoded"}, b"x=1").status == 403,
           "a POST without the web UI's Origin was not refused (403)")
    say("request checks: ok (another host name 400, PUT 405, a POST from elsewhere 403)")

    for path in ("/", "/settings/general", "/searches", "/results", "/monitoring", "/settings/system", "/campgrounds/park",
                 "/guided-setup", "/Web.password", "/Web.keys/instance", "/General.yaml", "/CampertronConsole.dll"):
        answer = request(address, port, "GET", path)
        expect(answer.status == 302 and answer.header("Location") == "/setup",
               "GET " + path + " without a password did not lead to the setup (302 to /setup): its content may be exposed")
        expect(not any("campertron-session-" in c for c in answer.all("Set-Cookie")), "GET " + path + " set a session cookie without a sign-in")
    posted = request(address, port, "POST", "/monitoring?handler=start", {"Origin": origin, "Content-Type": "application/x-www-form-urlencoded"}, b"x=1")
    expect(posted.status == 302 and posted.header("Location") == "/setup", "a POST without a password was not led to the setup (302 to /setup)")
    for path in ("/assets/Web.password", "/assets/..%2FWeb.password", "/assets/CampertronConsole.dll", "/assets/General.yaml"):
        expect(request(address, port, "GET", path).status == 404, "GET " + path + " was not refused (404)")
    say("password boundary: ok (every page and file without a password leads to the setup; no other file is served)")

    setup = request(address, port, "GET", "/setup")
    expect(setup.status == 200 and setup.header("Content-Type") == "text/html; charset=utf-8", "GET /setup is not the setup page (200 text/html)")
    check_headers(setup, "GET /setup")
    page = setup.body.decode("utf-8", "replace")
    expect(SETUP_PAGE_TITLE in page, "the setup page is not the web UI's compiled page")
    expect(setup_code not in page, "the setup page shows the setup code (only the console may)")
    addresses = re.findall(r'\s(?:src|href|action|srcset|poster|data)="([^"]*)"', page)
    external = [a for a in addresses if not (a.startswith("#") or (a.startswith("/") and not a.startswith("//")))]
    expect(addresses and not external, "the setup page names an address outside the web UI")
    expect(re.search(r"(?i)(https?:)?//[a-z0-9\[]", page) is None, "the setup page names another site")
    style = re.search(r'<link rel="stylesheet" href="(/assets/site\.css\?v=[0-9a-f]{16})" />', page)
    linked_icon = re.search(r'<link rel="icon" href="(/assets/campertron\.ico\?v=[0-9a-f]{16})" />', page)
    expect(style is not None and linked_icon is not None, "the setup page does not link the embedded stylesheet and icon")
    css = request(address, port, "GET", style.group(1))
    expect(css.status == 200 and css.header("Content-Type") == "text/css; charset=utf-8" and len(css.body) > 0, "the embedded stylesheet is not served")
    expect(re.search(rb"(?i)@import|url\(\s*['\"]?\s*(https?:)?//", css.body) is None, "the stylesheet loads something from another site")
    check_headers(css, "the stylesheet", cache="public, max-age=31536000, immutable")
    say("setup page: ok (the compiled page, its own stylesheet and icon only)")

    expected = icon_bytes(icon)
    for path in (linked_icon.group(1), "/favicon.ico"):
        answer = request(address, port, "GET", path)
        expect(answer.status == 200, "GET " + path + " did not answer 200")
        expect(answer.header("Content-Type") == "image/x-icon", "GET " + path + " is not image/x-icon")
        expect(len(answer.body) > 0, "GET " + path + " is empty")
        expect(answer.body[:4] == b"\x00\x00\x01\x00", "GET " + path + " is not an icon file")
        expect(answer.body == expected, "GET " + path + " is not the approved campertron.ico")
        check_headers(answer, "GET " + path, cache=None)
    favicon_head = request(address, port, "HEAD", "/favicon.ico")
    expect(favicon_head.status == 200 and favicon_head.body == b"" and favicon_head.header("Content-Length") == str(len(expected)),
           "HEAD /favicon.ico did not answer 200 with the icon's length and no body")
    say("icon: ok (/favicon.ico and the page's icon are the approved campertron.ico, %d bytes)" % len(expected))


def icon_bytes(path):
    with open(path, "rb") as file:
        data = file.read()
    if data[:4] != b"\x00\x00\x01\x00" or int.from_bytes(data[4:6], "little") == 0:
        raise Refused("--icon is not an icon file")
    return data


# ---- the folders ----

def remove_tree(path):
    """Removes a folder the smoke test made; a read-only file is made writable first (Windows)."""
    def writable_then_again(function, name, _error):
        os.chmod(name, stat.S_IWRITE | stat.S_IREAD | stat.S_IEXEC)
        function(name)
    if os.path.lexists(path):
        if sys.version_info >= (3, 12):
            shutil.rmtree(path, onexc=writable_then_again)
        else:
            shutil.rmtree(path, onerror=writable_then_again)
    if os.path.lexists(path):
        raise Failed("the smoke test could not remove its folder")


def runner_data_folder():
    """On Windows and macOS: the hosted runner's own LocalApplicationData, which Campertron uses and nothing redirects."""
    if os.environ.get("GITHUB_ACTIONS") != "true" or os.environ.get("RUNNER_ENVIRONMENT") != "github-hosted":
        raise Refused("on Windows and macOS Campertron's data folder can't be redirected, so this smoke test runs only on a "
                      "fresh GitHub-hosted runner (it never runs in a user's own data folder)")
    if WINDOWS:
        folder = os.environ.get("LOCALAPPDATA", "")
    else:
        folder = os.path.join(os.path.expanduser("~"), "Library", "Application Support")
    if not folder or not os.path.isabs(folder) or not os.path.isdir(folder):
        raise Refused("the runner's local application data folder was not found")
    return folder


class Isolation:
    """Where the program keeps its data during the smoke test, and its removal afterwards."""

    def __init__(self, work):
        self.work = work
        self.home = None
        if PLATFORM.startswith("linux"):
            self.data = os.path.join(work, "data")
            self.home = os.path.join(work, "home")
            os.mkdir(self.data, 0o700)
            os.mkdir(self.home, 0o700)
            self.made_here = True
        elif WINDOWS or PLATFORM == "darwin":
            self.data = runner_data_folder()
            self.made_here = False
        else:
            raise Refused("this platform is not one the release workflow runs (Linux, Windows or macOS)")
        self.settings = os.path.join(self.data, "CampertronConfig")
        self.cache = os.path.join(self.data, "CampertronCache")
        if os.path.lexists(self.settings) or os.path.lexists(self.cache):
            raise Refused("CampertronConfig or CampertronCache exists before the smoke test: it runs only in a new data folder")

    def environment(self):
        env = {k: v for (k, v) in os.environ.items() if k not in ("DOTNET_RUNNING_IN_CONTAINER", "DOTNET_RUNNING_IN_CONTAINERS")}
        if self.home is not None:
            env["XDG_DATA_HOME"] = self.data
            env["HOME"] = self.home
        return env

    def paths(self):
        return [p for p in (self.work, self.data, self.settings) if p]

    def check_untouched_before_start(self):
        expect(not os.path.lexists(self.settings) and not os.path.lexists(self.cache),
               "a refused command line or the health check created Campertron's folders")

    def check_files(self):
        expect(os.path.isdir(self.settings), "the web UI did not use its settings folder")
        found = sorted(os.listdir(self.settings))
        expect(found == list(OWN_FILES), "the settings folder holds other files than the web UI's keys (Web.keys): " + ", ".join(found))
        keys = os.path.join(self.settings, "Web.keys")
        expect(os.path.isdir(keys) and len(os.listdir(keys)) >= 2, "Web.keys has no key")
        if not WINDOWS:
            expect(stat.S_IMODE(os.stat(keys).st_mode) == 0o700, "Web.keys is not for its owner only (0700)")
            for name in os.listdir(keys):
                expect(stat.S_IMODE(os.stat(os.path.join(keys, name)).st_mode) == 0o600, "a file in Web.keys is not for its owner only (0600)")
        expect(not os.path.isdir(self.cache) or os.listdir(self.cache) == [], "the cache folder is not empty")
        if self.home is not None:
            expect(os.listdir(self.home) == [], "the web UI wrote into its home folder (it may write only in its data folder)")

    def remove(self):
        if not self.made_here:
            for path in (self.settings, self.cache):
                remove_tree(path)


# ---- the two modes ----

def native(args):
    check_inputs(args)
    icon_bytes(args.icon)
    say("native: %s (Python %s, %s)" % (os.path.basename(args.app), sys.version.split()[0], PLATFORM))
    work = tempfile.mkdtemp(prefix="campertron-web-smoke-")
    paths = [work]
    program = None
    isolation = None
    failure = None
    try:
        isolation = Isolation(work)
        paths = isolation.paths()
        env = isolation.environment()

        code, out, err = run_briefly([args.app, "--web", "--listen", "smoke.invalid"], env)
        expect(code == 1 and out == "" and err.splitlines()[:1] == [LISTEN_PROBLEM] and USAGE_LINE in err,
               "a wrong --listen was not refused with web mode's fixed words and exit code 1")
        port = args.port or free_port(args.listen)
        code, out, err = run_briefly([args.app, "--healthcheck", "--listen", args.listen, "--port", str(port)], env)
        expect(code == 1 and out.strip() == UNHEALTHY_LINE and err == "", "--healthcheck with nothing listening did not say so with exit code 1")
        isolation.check_untouched_before_start()
        say("command line: ok (a wrong --listen refused, --healthcheck says nothing answers, nothing created)")

        listening = LISTENING_LOOPBACK.format(address="[%s]" % args.listen if ":" in args.listen else args.listen, port=port)
        attempts = 1 if args.port else 3
        for attempt in range(1, attempts + 1):
            program = Program([args.app, "--web", "--listen", args.listen, "--port", str(port)], env, work)
            state = wait_ready(lambda: program.output(), program.running, args.start_timeout)
            if state == "ready":
                break
            out, err = program.output()
            program.wait(10)
            if state == "exited" and "it can't listen on port" in err and attempt < attempts:
                say("port %d was taken before the web UI could listen; trying another (%d of %d)" % (port, attempt + 1, attempts))
                program.close()
                program = None
                port = free_port(args.listen)
                listening = LISTENING_LOOPBACK.format(address="[%s]" % args.listen if ":" in args.listen else args.listen, port=port)
                continue
            if state == "noisy":
                raise Failed("the web UI wrote more than %d KB to its console before it listened (its logging must be off)" % (OUTPUT_LIMIT // 1024))
            if state == "exited":
                if "it can't listen on port" in err:
                    raise Failed("the web UI could not listen on port %d (bind failed)" % port)
                raise Failed("the web UI ended with exit code %s before it listened" % program.process.returncode)
            raise Failed("the web UI did not say where it listens within %d seconds" % args.start_timeout)
        out, err = program.output()
        started, setup_code = check_lines(out, err, args.version, isolation.settings, listening)
        say("start: ok (web mode's four lines only, on %s port %d, this computer only)" % (args.listen, port))
        if program.job is not None:
            report_job(program.job, paths, "after the start")

        code, out, err = run_briefly([args.app, "--healthcheck", "--listen", args.listen, "--port", str(port)], env)
        expect(code == 0 and out.strip() == HEALTHY_LINE and err == "", "--healthcheck against the running web UI did not succeed")
        say("--healthcheck: ok")
        check_http(args.listen, port, args.icon, setup_code)
        expect(program.running(), "the web UI ended while it was checked")

        program.stop_gracefully()
        code = program.wait(args.stop_timeout)
        expect(code is not None, "the web UI did not stop within %d seconds of %s" % (args.stop_timeout, "CTRL_BREAK" if WINDOWS else "SIGTERM"))
        expect(code == 0, "the web UI stopped with exit code %s, not 0" % code)
        out, err = program.output()
        check_stopped(out, err, started)
        expect(not program.remaining_after_stop(paths), "a process of the web UI remained after it stopped")
        expect(not port_open(args.listen, port), "port %d still listens after the web UI stopped" % port)
        code, out, err = run_briefly([args.app, "--healthcheck", "--listen", args.listen, "--port", str(port)], env)
        expect(code == 1 and out.strip() == UNHEALTHY_LINE, "--healthcheck still succeeds after the web UI stopped")
        isolation.check_files()
        say("stop: ok (%s, exit code 0, \"%s\", the port closed, no process left, only Web.keys written)" % ("CTRL_BREAK" if WINDOWS else "SIGTERM", STOPPED_LINE))
    except Failed as error:
        failure = error
    finally:
        failure = finish_native(program, work, isolation, paths, failure, args.stop_timeout)
    if failure is not None:
        raise failure
    say("passed")


def wait_ready(output, running, timeout, poll=POLL):
    """Polls the start until web mode said where it listens and gave the setup code: "ready", "exited", "noisy" (far
    more output than web mode's lines) or "timeout"."""
    deadline = time.monotonic() + timeout
    while time.monotonic() < deadline:
        out, err = output()
        if len(out) + len(err) > OUTPUT_LIMIT:
            return "noisy"
        if re.search(re.escape(SETUP_CODE_LINE.split("{code}")[0]), out) and out.endswith("\n"):
            return "ready"
        if not running():
            out, _ = output()
            return "ready" if re.search(re.escape(SETUP_CODE_LINE.split("{code}")[0]), out) else "exited"
        time.sleep(poll)
    return "timeout"


def finish_native(program, work, isolation, paths, failure, stop_timeout=10.0):
    """Every way out: the program is stopped (gracefully, then by force), its output shown without secrets if a check
    failed, and the smoke test's folders removed. A failure here fails the smoke test too."""
    problems = []
    if program is not None:
        try:
            forced = False
            if program.running():
                program.stop_gracefully()
                if program.wait(min(10.0, stop_timeout)) is None:
                    problems.append("the web UI was stopped by force")
                    program.force()
                    forced = True
            if program.remaining_after_stop(paths):
                problems.append("a process of the web UI remained; it was stopped by force")
                program.force()
                forced = True
            if program.running() or (program.remaining_after_force(paths) if forced else program.remaining()):
                problems.append("a process of the web UI could not be stopped")
        except Exception as error:  # the cleanup goes on
            problems.append("stopping the web UI failed (%s)" % (error if isinstance(error, Failed) else type(error).__name__))
            if WINDOWS and program.job is not None:
                try:  # what the job holds is ended by force too (closing the job ends it as well)
                    program.force()
                except Exception as again:
                    problems.append("stopping it by force failed (%s)" % type(again).__name__)
        if failure is not None or problems:
            out, err = program.output()
            print("web-smoke: the web UI's standard output (setup code and folders removed):\n" + tail(out, paths), flush=True)
            print("web-smoke: its standard error:\n" + tail(err, paths), flush=True)
        program.close()
    try:
        if isolation is not None:
            isolation.remove()
        remove_tree(work)
    except (Failed, OSError) as error:
        problems.append("the cleanup failed (%s)" % (error if isinstance(error, Failed) else type(error).__name__))
    if problems and failure is None:
        failure = Failed("; ".join(problems))
    elif problems:
        failure = Failed(str(failure) + "; and " + "; ".join(problems))
    return failure


def docker(*argv, timeout=120.0, check=True):
    try:
        done = subprocess.run(["docker", *argv], stdin=subprocess.DEVNULL, capture_output=True, timeout=timeout)
    except subprocess.TimeoutExpired:
        raise Failed("docker %s did not end within %d seconds" % (argv[0], timeout))
    out = done.stdout.decode("utf-8", "replace")
    err = done.stderr.decode("utf-8", "replace")
    if check and done.returncode != 0:
        raise Failed("docker %s failed with exit code %d" % (argv[0], done.returncode))
    return done.returncode, out, err


def container(args):
    check_inputs(args)
    icon_bytes(args.icon)
    code, out, _ = docker("image", "inspect", "--format", "{{.Id}}", args.image, check=False)
    if code != 0:
        raise Refused("--image is not a local image (the smoke test never pulls one)")
    say("container: %s (Python %s)" % (args.image, sys.version.split()[0]))
    work = tempfile.mkdtemp(prefix="campertron-web-smoke-")
    config, cache = os.path.join(work, "config"), os.path.join(work, "cache")
    for folder in (config, cache):
        if "," in folder or ":" in folder:
            raise Refused("the temporary folder's path can't be mounted")
        os.mkdir(folder)
        os.chmod(folder, 0o777)  # for the image's user app (uid 1654), as the other container smoke tests do
    os.chmod(work, 0o755)
    name = "campertron-web-smoke-" + secrets.token_hex(6)
    mounts = ["--mount", "type=bind,source=%s,target=/config" % config, "--mount", "type=bind,source=%s,target=/cache" % cache]
    paths = [work]
    failure = None
    try:
        # the name may exist from here on, even if docker run fails after creating the container
        docker("run", "--detach", "--pull", "never", "--name", name, "--label", "campertron.web-smoke=1", *mounts,
               "--publish", "127.0.0.1::%d" % CONTAINER_PORT, args.image, "--web")
        _, published, _ = docker("port", name, "%d/tcp" % CONTAINER_PORT)
        bindings = [b.strip() for b in published.splitlines() if b.strip()]
        expect(len(bindings) == 1 and re.match(r"^127\.0\.0\.1:\d+$", bindings[0]) is not None,
               "the web UI's port is published beyond this computer's loopback address")
        port = int(bindings[0].split(":")[1])
        _, inspected, _ = docker("container", "inspect", "--format", "{{json .HostConfig.PortBindings}}", name)
        for binding in json.loads(inspected or "{}").get("%d/tcp" % CONTAINER_PORT, []):
            expect(binding.get("HostIp") == "127.0.0.1", "the web UI's port is published beyond this computer's loopback address")

        def logs():
            _, out, err = docker("logs", name, check=False)
            return out, err

        def running():
            _, state, _ = docker("container", "inspect", "--format", "{{.State.Running}}", name, check=False)
            return state.strip() == "true"

        state = wait_ready(logs, running, args.start_timeout, poll=0.5)
        if state != "ready":
            raise Failed("the containerized web UI %s" % {
                "exited": "ended before it listened",
                "noisy": "wrote more than %d KB to its console before it listened (its logging must be off)" % (OUTPUT_LIMIT // 1024),
            }.get(state, "did not say where it listens within %d seconds" % args.start_timeout))
        out, err = logs()
        lines = out.splitlines()
        address = "[::]" if len(lines) > 1 and "http://[::]:" in lines[1] else "0.0.0.0"
        started, setup_code = check_lines(out, err, args.version, "/config", LISTENING_EVERY_INTERFACE.format(address=address, port=CONTAINER_PORT))
        say("start: ok (web mode's four lines only, in the container on port %d, published on 127.0.0.1:%d only)" % (CONTAINER_PORT, port))
        code, out, err = docker("exec", name, "dotnet", "CampertronConsole.dll", "--healthcheck", check=False)
        expect(code == 0 and out.strip() == HEALTHY_LINE, "--healthcheck in the container did not succeed")
        say("--healthcheck in the container: ok")
        check_http("127.0.0.1", port, args.icon, setup_code)
        expect(running(), "the containerized web UI ended while it was checked")

        docker("stop", "--time", str(int(args.stop_timeout)), name, timeout=args.stop_timeout + 60)
        _, ended, _ = docker("container", "inspect", "--format", "{{.State.Running}} {{.State.ExitCode}} {{.State.OOMKilled}}", name)
        expect(ended.split() == ["false", "0", "false"], "the containerized web UI did not stop with exit code 0 (docker stop sends SIGTERM)")
        out, err = logs()
        check_stopped(out, err, started)
        expect(not port_open("127.0.0.1", port), "port %d still listens after the container stopped" % port)
        expect(sorted(os.listdir(config)) == list(OWN_FILES), "/config holds other files than the web UI's keys (Web.keys)")
        expect(os.listdir(cache) == [], "/cache is not empty")
        say("stop: ok (docker stop, exit code 0, \"%s\", the port closed, only Web.keys written)" % STOPPED_LINE)
    except Failed as error:
        failure = error
    finally:
        problems = []
        if docker("container", "inspect", name, check=False)[0] == 0:
            if failure is not None:
                out, err = docker("logs", name, check=False)[1:]
                print("web-smoke: the container's standard output (setup code and folders removed):\n" + tail(out, paths), flush=True)
                print("web-smoke: its standard error:\n" + tail(err, paths), flush=True)
            try:
                docker("rm", "--force", name, check=False)
                if docker("container", "inspect", name, check=False)[0] == 0:
                    problems.append("the smoke test's container could not be removed")
            except Failed as error:
                problems.append(str(error))
        try:
            # the files the container's user wrote, removed by that user (the host's user may not)
            docker("run", "--rm", "--pull", "never", "--network", "none", *mounts, "--entrypoint", "find", args.image,
                   "/config", "/cache", "-mindepth", "1", "-delete", check=False)
            remove_tree(work)
        except (Failed, OSError) as error:
            problems.append("the cleanup failed (%s)" % (error if isinstance(error, Failed) else type(error).__name__))
        if problems:
            failure = Failed(("%s; and " % failure if failure else "") + "; ".join(problems))
    if failure is not None:
        raise failure
    # since v0.6.1 (decision D188) container mode always goes on to a container's Beam receive: no option leaves it out
    container_beam(args)
    say("passed")


# ---- a container's Beam receive (v0.6.1, decision D188) ----

class Visitor:
    """A signed-in browser's part, for one web UI on this computer's loopback address: its cookies, its forms' tokens and
    the transfer page's actions. Nothing of it is shown: every cookie, token, password and code it meets is registered as
    a secret."""

    def __init__(self, port, what):
        self.port, self.what, self.cookies = port, what, {}

    def send(self, method, path, fields=None):
        headers = {"Host": "127.0.0.1:%d" % self.port}
        if self.cookies:
            headers["Cookie"] = "; ".join("%s=%s" % pair for pair in self.cookies.items())
        body = None
        if fields is not None:
            body = urllib.parse.urlencode(fields).encode("utf-8")
            headers["Content-Type"] = "application/x-www-form-urlencoded"
            headers["Origin"] = "http://127.0.0.1:%d" % self.port
        answer = request("127.0.0.1", self.port, method, path, headers, body)
        for cookie in answer.all("Set-Cookie"):
            name, _, value = cookie.split(";", 1)[0].partition("=")
            if value and "01 Jan 1970" not in cookie:
                self.cookies[name.strip()] = secret(value.strip())
            else:
                self.cookies.pop(name.strip(), None)
        answer.text = answer.body.decode("utf-8", "replace")
        for name, value in hidden_fields(answer.text):
            if name != "state":
                secret(value)
        return answer

    def page(self, path=TRANSFER_PATH):
        answer = self.send("GET", path)
        expect(answer.status == 200, "%s: GET %s answered %d" % (self.what, path, answer.status))
        return answer.text

    def post(self, page, action, fields, exact=True):
        """A form of the page shown, sent as a browser sends it: its token, its hidden state and the fields given. The
        answer must be a redirect; where it leads."""
        found = form_of(page, action, exact)
        expect(found is not None, "%s: the page has no form for %s" % (self.what, action))
        answer = self.send("POST", found[0], hidden_fields(found[1]) + list(fields))
        expect(answer.status == 302, "%s: %s was not accepted (HTTP %d)" % (self.what, action, answer.status))
        return answer.header("Location") or ""

    def act(self, handler, *fields):
        """An action of the transfer page as it is shown now, then the page its redirect leads to."""
        where = self.post(self.page(), TRANSFER_PATH + "?handler=" + handler, fields)
        expect(where == TRANSFER_PATH, "%s: %s led elsewhere" % (self.what, handler))
        return self.page()

    def set_password_and_sign_in(self, setup_code):
        """The web UI's own first steps: the one-time setup code sets a password made here, which then signs in."""
        password = secret(secrets.token_urlsafe(24))
        where = self.post(self.page("/setup"), "/setup", [("Code", setup_code), ("Password", password), ("Repeat", password)])
        expect(where.startswith("/signin"), "%s: the setup code did not set the password" % self.what)
        where = self.post(self.page(where), "/signin", [("Password", password)], exact=False)
        expect(not where.startswith("/signin") and not where.startswith("/setup"), "%s: the new password did not sign in" % self.what)


def form_of(page, action, exact=True):
    """The page's POST form for this action (or, not exact, the first whose action begins with it): its action and content."""
    for found in re.finditer(r'<form method="post" action="([^"]*)"[^>]*>(.*?)</form>', page, re.S):
        target = html.unescape(found.group(1))
        if target == action or (not exact and target.startswith(action)):
            return target, found.group(2)
    return None


def hidden_fields(form):
    """The antiforgery token and the page's state of a form, as a browser sends them back."""
    return [(html.unescape(name), html.unescape(value)) for (name, value) in
            re.findall(r'<input (?:type="hidden" )?name="([^"]+)" (?:type="hidden" )?value="([^"]*)"', form)
            if name in ("__RequestVerificationToken", "state")]


def checked_boxes(form):
    """The check boxes a browser would send: every checked one that is not disabled."""
    boxes = []
    for box in re.findall(r'<input type="checkbox"[^>]*>', form):
        name, value = re.search(r'\bname="([^"]*)"', box), re.search(r'\bvalue="([^"]*)"', box)
        if 'checked="checked"' in box and "disabled=" not in box and name and value:
            boxes.append((html.unescape(name.group(1)), html.unescape(value.group(1))))
    return boxes


def element(page, id_):
    """The text of the page's element with this id (its tags removed), or None."""
    found = re.search(r'<([a-z0-9]+)\b[^>]*\bid="' + re.escape(id_) + r'"[^>]*>(.*?)</\1>', page, re.S)
    return None if found is None else html.unescape(re.sub(r"<[^>]+>", "", found.group(2))).strip()


def attribute(page, id_, name):
    found = re.search(r'<[a-z0-9]+\b[^>]*\bid="' + re.escape(id_) + r'"[^>]*>', page)
    value = None if found is None else re.search(r'\b' + re.escape(name) + r'="([^"]*)"', found.group(0))
    return None if value is None else html.unescape(value.group(1))


def visible_text(page):
    """What a person reads on the page: its text without its tags, scripts and styles."""
    return html.unescape(re.sub(r"<[^>]+>", " ", re.sub(r"<(script|style)\b.*?</\1>", " ", page, flags=re.S)))


def listeners(name, port):
    """The addresses on which something listens on this TCP port inside the container (its own /proc/net/tcp and tcp6)."""
    code, out, _ = docker("exec", name, "cat", "/proc/net/tcp", "/proc/net/tcp6", check=False)
    expect(code == 0, "the container's listening sockets could not be read")
    found = []
    for line in out.splitlines():
        parts = line.split()
        if len(parts) > 3 and parts[3] == "0A" and ":" in parts[1] and int(parts[1].rsplit(":", 1)[1], 16) == port:
            found.append(parts[1].rsplit(":", 1)[0])
    return found


def counters(name):
    """What the container's own network namespace counted: the TCP connections it opened itself and the UDP datagrams it
    sent, IPv4 and IPv6 (a name lookup is one or the other)."""
    code, out, _ = docker("exec", name, "cat", "/proc/net/snmp", "/proc/net/snmp6", check=False)
    expect(code == 0, "the container's network counters could not be read")
    rows = [line.split() for line in out.splitlines() if line.strip()]
    values = {row[0]: int(row[1]) for row in rows if len(row) == 2 and row[1].isdigit()}
    paired = [row for row in rows if len(row) > 2]
    for head, row in zip(paired[::2], paired[1::2]):
        if head[0] == row[0]:
            values.update({head[0] + key: int(value) for key, value in zip(head[1:], row[1:]) if value.lstrip("-").isdigit()})
    for key in ("Tcp:ActiveOpens", "Udp:OutDatagrams", "Udp6OutDatagrams"):
        expect(key in values, "the container's network counters have another form")
    return values["Tcp:ActiveOpens"], values["Udp:OutDatagrams"] + values["Udp6OutDatagrams"]


def published(name, container_port):
    """The one host port a container's port is published on, which must be on 127.0.0.1 only."""
    _, shown, _ = docker("port", name, "%d/tcp" % container_port)
    bindings = [b.strip() for b in shown.splitlines() if b.strip()]
    expect(len(bindings) == 1 and re.match(r"^127\.0\.0\.1:\d+$", bindings[0]) is not None,
           "port %d is published beyond this computer's loopback address" % container_port)
    _, inspected, _ = docker("container", "inspect", "--format", "{{json .HostConfig.PortBindings}}", name)
    bound = json.loads(inspected or "{}")
    expect(sorted(bound.keys()) == sorted("%d/tcp" % p for p in (CONTAINER_PORT, BEAM_CONTAINER_PORT)), "the receiver's container publishes other ports than its two")
    for binding in bound.get("%d/tcp" % container_port, []):
        expect(binding.get("HostIp") == "127.0.0.1", "port %d is published beyond this computer's loopback address" % container_port)
    return int(bindings[0].split(":")[1])


def check_image(image):
    """The image's metadata: it documents the web UI's port and the Beam port and no other, and starts as before."""
    _, inspected, _ = docker("image", "inspect", "--format", "{{json .Config}}", image)
    config = json.loads(inspected or "{}")
    expect(sorted((config.get("ExposedPorts") or {}).keys()) == sorted(IMAGE_EXPOSED_PORTS),
           "the image does not expose exactly %s" % " and ".join(IMAGE_EXPOSED_PORTS))
    expect(tuple(config.get("Entrypoint") or ()) == IMAGE_ENTRYPOINT, "the image's entrypoint changed")
    expect(config.get("User") == IMAGE_USER, "the image's user changed")
    say("image: ok (it exposes %s and no other port; its entrypoint and user are unchanged)" % " and ".join(IMAGE_EXPOSED_PORTS))


def settle(visitor, done, what):
    """The page once the web UI's Beam step ended (bounded)."""
    deadline = time.monotonic() + BEAM_SETTLE_TIMEOUT
    while True:
        page = visitor.page()
        if done(page):
            return page
        expect(time.monotonic() < deadline, "%s within %d seconds" % (what, BEAM_SETTLE_TIMEOUT))
        time.sleep(0.25)


def has_form(page, handler):
    return form_of(page, TRANSFER_PATH + "?handler=" + handler) is not None


def send_by_beam(sender, port, code):
    """Send settings by Beam… in the sender's web UI, to 127.0.0.1 and this host port with this code: the result's words. Since
    v0.6.1's Send correction (decision D189) the sender is asked where the receiving Campertron is; in Campertron's container
    This computer is shown but can't be taken, so the sender, which shares this computer's network namespace, gives Another
    computer and the address and port the receiver's port is published on."""
    if not has_form(sender.page(), "beamsend"):
        sender.act("cancel")
    page = sender.act("beamsend")
    choices = form_of(page, TRANSFER_PATH + "?handler=choose")
    expect(choices is not None, "the sender does not offer what to send")
    page = sender.act("choose", *checked_boxes(choices[1]), ("action", "continue"))
    expect(has_form(page, "beamdestination") and BEAM_DESTINATION_QUESTION in page, "the sender does not ask where the receiving Campertron is")
    expect(re.search(BEAM_DESTINATION_THIS_DISABLED, page) is not None, "the container's sender offers This computer, which reaches only the container")
    page = sender.act("beamdestination", (BEAM_DESTINATION_FIELD, BEAM_DESTINATION_ANOTHER))
    expect(has_form(page, "beamtarget"), "the sender refused Another computer")
    page = sender.act("beamtarget", ("address", "127.0.0.1"), ("port", str(port)))
    expect(has_form(page, "beamsendnow"), "the sender refused 127.0.0.1 and the published host port")
    sender.act("beamsendnow", ("code", code), ("confirm", CONFIRM_VALUE))
    page = settle(sender, lambda p: not has_form(p, "beamcancel"), "the send did not end")
    return element(page, "status") or ""


def container_beam(args):
    """A container's Beam receive, end to end, with two containers of the image and nothing else: the receiver on Docker's
    bridge with the web UI's port and the Beam port each published on 127.0.0.1 only, and a sender whose web UI listens on
    127.0.0.1 only. The sender shares this computer's network namespace, the one place from which a port published on
    loopback can be reached, and is given 127.0.0.1 alone; the receiver's own namespace is measured: it opens no
    connection and sends no datagram."""
    check_image(args.image)
    work = tempfile.mkdtemp(prefix="campertron-web-smoke-")
    os.chmod(work, 0o755)
    folders = {}
    for name in ("receiver-config", "receiver-cache", "sender-config", "sender-cache"):
        folders[name] = os.path.join(work, name)
        if "," in folders[name] or ":" in folders[name]:
            raise Refused("the temporary folder's path can't be mounted")
        os.mkdir(folders[name])
        os.chmod(folders[name], 0o777)

    def mounts(role):
        return ["--mount", "type=bind,source=%s,target=/config" % folders[role + "-config"],
                "--mount", "type=bind,source=%s,target=/cache" % folders[role + "-cache"]]

    # what the sender has to send: a settings file and one search, each with this run's own value, which is looked for
    # afterwards in everything that is kept or shown
    marker = secret("smoke" + secrets.token_hex(8))
    with open(os.path.join(folders["sender-config"], "General.yaml"), "w") as file:
        file.write("# %s\noutputTo: Console\nrefreshRidbDataDayInterval: 30\nautoRefresh: false\n" % marker)
    with open(os.path.join(folders["sender-config"], marker + ".yaml"), "w") as file:
        file.write(SMOKE_SEARCH % marker)
    for name in os.listdir(folders["sender-config"]):
        os.chmod(os.path.join(folders["sender-config"], name), 0o666)
    receiver_name = "campertron-web-smoke-" + secrets.token_hex(6)
    sender_name = "campertron-web-smoke-" + secrets.token_hex(6)
    sender_port = free_port("127.0.0.1")
    paths = [work]
    failure = None

    def logs(name):
        _, out, err = docker("logs", name, check=False)
        return out, err

    def running(name):
        _, state, _ = docker("container", "inspect", "--format", "{{.State.Running}}", name, check=False)
        return state.strip() == "true"

    def started(name, what, listening):
        state = wait_ready(lambda: logs(name), lambda: running(name), args.start_timeout, poll=0.5)
        expect(state == "ready", "%s did not say where it listens within %d seconds" % (what, args.start_timeout))
        out, err = logs(name)
        return check_lines(out, err, args.version, "/config", listening(out))

    try:
        docker("run", "--detach", "--pull", "never", "--name", receiver_name, "--label", "campertron.web-smoke=1", *mounts("receiver"),
               "--publish", "127.0.0.1::%d" % CONTAINER_PORT, "--publish", "127.0.0.1::%d" % BEAM_CONTAINER_PORT, args.image, "--web")
        web_port, beam_port = published(receiver_name, CONTAINER_PORT), published(receiver_name, BEAM_CONTAINER_PORT)
        receiver_lines, receiver_code = started(receiver_name, "the receiver's web UI", lambda out: LISTENING_EVERY_INTERFACE.format(
            address="[::]" if len(out.splitlines()) > 1 and "http://[::]:" in out.splitlines()[1] else "0.0.0.0", port=CONTAINER_PORT))
        secret(receiver_code)
        docker("run", "--detach", "--pull", "never", "--name", sender_name, "--label", "campertron.web-smoke=1", "--network", "host", *mounts("sender"),
               args.image, "--web", "--listen", "127.0.0.1", "--port", str(sender_port))
        sender_lines, sender_code = started(sender_name, "the sender's web UI", lambda out: LISTENING_LOOPBACK.format(address="127.0.0.1", port=sender_port))
        secret(sender_code)
        _, inspected, _ = docker("container", "inspect", "--format", "{{range .NetworkSettings.Networks}}{{.IPAddress}} {{.Gateway}} {{end}}", receiver_name)
        internal = tuple(a for a in inspected.split() if a)
        expect(len(internal) >= 1, "the receiver's container has no address of its own")
        hidden = BEAM_NATIVE_WORDS + internal + ("0.0.0.0", "[::]")
        expect(listeners(receiver_name, BEAM_CONTAINER_PORT) == [], "something listens on the Beam port before a receiver was started")
        say("Beam start: ok (the receiver on Docker's bridge, its web UI and its Beam port each published on 127.0.0.1 only; the sender's web UI on 127.0.0.1 only; nothing listens on port %d yet)" % BEAM_CONTAINER_PORT)

        receiver, sender = Visitor(web_port, "the receiver"), Visitor(sender_port, "the sender")
        receiver.set_password_and_sign_in(receiver_code)
        sender.set_password_and_sign_in(sender_code)

        # the receiver's form: a container's, with nothing of the native one and no address of the container
        setup = receiver.act("beamreceive")
        form = form_of(setup, TRANSFER_PATH + "?handler=beamstart")
        expect(form is not None, "Receive settings by Beam… did not open the receiver's fields")
        expect(attribute(setup, "beam-receive-address", "value") == "" and attribute(setup, "beam-receive-port", "value") == str(BEAM_CONTAINER_PORT),
               "the container's receive does not start with an empty address and the host port %d" % BEAM_CONTAINER_PORT)
        expect('type="radio"' not in form[1] and "<select" not in form[1], "the container's receive offers the native choices")
        shown = visible_text(setup)
        expect(not any(word in shown for word in hidden), "the container's receive shows what it must not (a native choice, a bound or an internal address)")
        say("Beam receive form: ok (the address and the host port only, %d to start with; no native choice, no address of the container)" % BEAM_CONTAINER_PORT)

        listening = receiver.act("beamstart", ("address", "127.0.0.1"), ("port", str(beam_port)))
        code = element(listening, "beam-code")
        expect(code is not None and re.match("^" + PAIRING_CODE + "$", code) is not None, "the receiver did not start (no pairing code is shown)")
        secret(code)
        expect(element(listening, "beam-where") == BEAM_ADDRESS_LINE.format(address="127.0.0.1")
               and element(listening, "beam-port-shown") == BEAM_PORT_LINE.format(port=beam_port), "the receiver does not show the advertised address and host port")
        expect(attribute(listening, "beam-copy-address", "data-copy-text") == "127.0.0.1"
               and attribute(listening, "beam-copy-port", "data-copy-text") == str(beam_port), "Copy does not copy the advertised address and host port")
        expect(element(listening, "beam-time-left") == BEAM_TIME_LEFT_LINE, "the receiver does not say that it stops by itself after 10 minutes")
        shown = visible_text(listening)
        expect(not any(word in shown for word in hidden), "the listening receiver shows what it must not (a native choice, a bound or an internal address)")
        expect(str(BEAM_CONTAINER_PORT) in str(beam_port) or str(BEAM_CONTAINER_PORT) not in shown, "the listening receiver shows the container's own port, not the host port")
        bound = listeners(receiver_name, BEAM_CONTAINER_PORT)
        expect(len(bound) >= 1 and all(set(address) == {"0"} for address in bound), "the receiver does not listen on port %d inside the container" % BEAM_CONTAINER_PORT)
        expect(beam_port == BEAM_CONTAINER_PORT or listeners(receiver_name, beam_port) == [], "the receiver listens on the host port, which is not the container's")
        say("Beam receiver: ok (it listens inside the container on port %d; it shows and copies only 127.0.0.1 and the published host port; it stops by itself after 10 minutes)" % BEAM_CONTAINER_PORT)

        before = sorted(os.listdir(folders["receiver-config"]))
        expect(BEAM_DELIVERED in send_by_beam(sender, beam_port, code), "the transfer through the published host port was not delivered")
        arrived = settle(receiver, lambda p: not has_form(p, "beamstop"), "the receiver did not end after the transfer")
        expect(element(arrived, BEAM_CAME_BY_BEAM_ID) is not None and has_form(arrived, "select"), "what arrived is not offered for the receiver's own import")
        expect(marker in arrived, "what arrived is not what the sender sent")
        expect(code not in arrived, "the pairing code is still shown after it was used")
        expect(sorted(os.listdir(folders["receiver-config"])) == before, "a delivery wrote to the receiver's settings folder before any confirmation")
        expect(listeners(receiver_name, BEAM_CONTAINER_PORT) == [], "the Beam port still listens after the one transfer")
        expect(BEAM_DELIVERED not in send_by_beam(sender, beam_port, code), "a second transfer was delivered to a receiver that takes one")
        receiver.act("cancel")
        expect(sorted(os.listdir(folders["receiver-config"])) == before, "what arrived was written without a confirmation")
        say("Beam transfer: ok (paired and delivered through the published host port; one transfer only, then the listener closed; nothing written without the receiver's confirmation)")

        # a second receiver, stopped by its person: the listener closes
        receiver.act("beamreceive")
        listening = receiver.act("beamstart", ("address", "127.0.0.1"), ("port", str(beam_port)))
        second = element(listening, "beam-code")
        expect(second is not None and re.match("^" + PAIRING_CODE + "$", second) is not None and second != code, "a second receiver did not start with a code of its own")
        secret(second)
        expect(listeners(receiver_name, BEAM_CONTAINER_PORT) != [], "the second receiver does not listen")
        receiver.act("beamstop")
        stopped = settle(receiver, lambda p: not has_form(p, "beamstop"), "the receiver did not stop")
        expect(BEAM_STOPPED in (element(stopped, "status") or ""), "the stopped receiver does not say that it stopped and that nothing was changed")
        expect(listeners(receiver_name, BEAM_CONTAINER_PORT) == [], "the Beam port still listens after Stop the receiver")
        opened, datagrams = counters(receiver_name)
        expect(opened == 0 and datagrams == 0, "the receiver's container opened a connection or sent a datagram of its own (nothing may leave it)")
        say("Beam stop: ok (Stop the receiver closed the listener; the receiver's container opened no connection and sent no datagram, so it looked up no name)")

        for name, what, lines in ((receiver_name, "the receiver's", receiver_lines), (sender_name, "the sender's", sender_lines)):
            docker("stop", "--time", str(int(args.stop_timeout)), name, timeout=args.stop_timeout + 60)
            _, ended, _ = docker("container", "inspect", "--format", "{{.State.Running}} {{.State.ExitCode}} {{.State.OOMKilled}}", name)
            expect(ended.split() == ["false", "0", "false"], "%s web UI did not stop with exit code 0 (docker stop sends SIGTERM)" % what)
            out, err = logs(name)
            check_stopped(out, err, lines)
            expect(not any(value in out or value in err for value in (code, second, marker)), "%s console output holds a pairing code or a transferred value" % what)
        for port in (web_port, beam_port, sender_port):
            expect(not port_open("127.0.0.1", port), "port %d still listens after the containers stopped" % port)
        expect(sorted(os.listdir(folders["receiver-config"])) == before, "the receiver's settings folder changed")
        expect(os.listdir(folders["receiver-cache"]) == [] and os.listdir(folders["sender-cache"]) == [], "a cache folder is not empty")
        expect(not any(value in line for value in SECRETS for line in SHOWN), "the smoke test's own lines hold a code, a password, a cookie or a transferred value")
        say("Beam end: ok (both web UIs stopped with exit code 0 and nothing but \"%s\" more; every port closed; no code, password, cookie or transferred value in any line)" % STOPPED_LINE)
    except Failed as error:
        failure = error
    finally:
        problems = []
        for name in (receiver_name, sender_name):
            if docker("container", "inspect", name, check=False)[0] == 0:
                if failure is not None:
                    out, err = docker("logs", name, check=False)[1:]
                    print("web-smoke: a container's standard output (codes and folders removed):\n" + tail(out, paths), flush=True)
                    print("web-smoke: its standard error:\n" + tail(err, paths), flush=True)
                try:
                    docker("rm", "--force", name, check=False)
                    if docker("container", "inspect", name, check=False)[0] == 0:
                        problems.append("a container of the smoke test could not be removed")
                except Failed as error:
                    problems.append(str(error))
        try:
            # the files a container's user wrote, removed by that user (the host's user may not)
            for role in ("receiver", "sender"):
                docker("run", "--rm", "--pull", "never", "--network", "none", *mounts(role), "--entrypoint", "find", args.image,
                       "/config", "/cache", "-mindepth", "1", "-delete", check=False)
            remove_tree(work)
        except (Failed, OSError) as error:
            problems.append("the cleanup failed (%s)" % (error if isinstance(error, Failed) else type(error).__name__))
        if problems:
            failure = Failed(("%s; and " % failure if failure else "") + "; ".join(problems))
    if failure is not None:
        raise failure


def main(argv=None, signals=True):
    """signals: a SIGTERM or SIGHUP to the smoke test (a canceled job) stops the web UI and removes its folders first."""
    def interrupted(_number, _frame):
        raise KeyboardInterrupt
    for name in ("SIGTERM", "SIGHUP"):
        if signals and hasattr(signal, name):
            signal.signal(getattr(signal, name), interrupted)
    del SECRETS[:], SHOWN[:]
    try:
        args = parse(sys.argv[1:] if argv is None else argv)
        (native if args.mode == "native" else container)(args)
        return EXIT_PASSED
    except Refused as error:
        print("::error::Web mode smoke test refused: %s" % error, flush=True)
        return EXIT_REFUSED
    except Failed as error:
        print("::error::Web mode smoke test failed: %s" % redact(str(error)), flush=True)
        return EXIT_FAILED
    except KeyboardInterrupt:
        print("::error::Web mode smoke test was interrupted; the web UI was stopped and its folders removed", flush=True)
        return EXIT_FAILED


if __name__ == "__main__":
    sys.exit(main())
