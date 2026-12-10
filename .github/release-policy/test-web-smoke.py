#!/usr/bin/env python3
"""Tests for web-smoke.py, web mode's release smoke test (v0.3.0's PR 12, D102). Linux only; standard library only.

  python3 -I .github/release-policy/test-web-smoke.py            (test-release-policy.sh runs it)
  python3 -I .github/release-policy/test-web-smoke.py --write-fake-app <folder>     (a fake release folder and a stub docker
  python3 -I .github/release-policy/test-web-smoke.py --write-fake-docker <folder>   for the step tests of test-release-policy.sh)

The smoke test runs against a fake CampertronConsole: a small Python program that behaves as web mode does (its lines, its
answers, SIGTERM) unless FAKE_WEB names faults, one per test. Container mode runs against a stub docker that starts the same
fake. Nothing here leaves this computer: every listener is on 127.0.0.1.
"""

import contextlib
import hashlib
import importlib.util
import io
import json
import math
import os
import shutil
import signal
import socket
import stat
import subprocess
import sys
import tempfile
import textwrap
import time
import unittest
from unittest import mock

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
ICON = os.path.join(ROOT, "assets", "icon", "campertron.ico")
CODE = "WXYZ-2345-6789"
VERSION = "0.0.0-dryrun.7"


def load_harness():
    spec = importlib.util.spec_from_file_location("web_smoke", os.path.join(HERE, "web-smoke.py"))
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


smoke = load_harness()

FAKE_APP = r'''
import hashlib, http.server, json, os, secrets, signal, socket, subprocess, sys, threading, time, urllib.parse, urllib.request

faults = set(filter(None, os.environ.get("FAKE_WEB", "").split(",")))
state = os.environ.get("FAKE_STATE", "")
icon = open(os.environ["FAKE_ICON"], "rb").read()
css = b"body { color: black; }\n"
container = os.environ.get("FAKE_CONTAINER") == "1"
version = "9.9.9" if "wrong-version" in faults else os.environ.get("FAKE_VERSION", "0.0.0")
CSP = "default-src 'none'; script-src 'self'; style-src 'self'; img-src 'self'; font-src 'self'; connect-src 'self'; form-action 'self'; base-uri 'none'; frame-ancestors 'none'"
LISTEN_PROBLEM = "Error: --listen needs one IP address, such as 127.0.0.1 (this computer only) or 0.0.0.0 (every network interface), or the word localhost."
USAGE = "Usage: CampertronConsole --web [--listen <address>] [--port <port>]   (the web UI; --healthcheck with the same options asks a running one)"

def note(name, value):
    if state:
        with open(os.path.join(state, name), "w") as f:
            f.write(str(value))

def line(text):
    sys.stdout.write(time.strftime("%Y-%m-%d %H:%M:%S") + "  " + text + "\n")
    sys.stdout.flush()

args = sys.argv[1:]
def value(name):
    return args[args.index(name) + 1] if name in args else None

listen, port = value("--listen"), int(value("--port") or 8790)
if listen is not None and listen not in ("127.0.0.1", "::1", "0.0.0.0"):
    if "create-on-refusal" in faults:
        os.makedirs(os.path.join(os.environ["XDG_DATA_HOME"], "CampertronConfig"))
    if "accept-bad-listen" in faults:
        sys.exit(0)
    sys.stderr.write(LISTEN_PROBLEM + "\n  " + USAGE + "\n")
    sys.exit(1)
if "--healthcheck" in args:
    try:
        host = "[%s]" % listen if listen and ":" in listen else (listen or "127.0.0.1")
        with urllib.request.build_opener(urllib.request.ProxyHandler({})).open("http://%s:%d/healthz" % (host, port), timeout=5) as r:
            ok = r.status == 200 and r.read() == b"ok" and "healthcheck-broken" not in faults
    except Exception:
        ok = False
    print("Campertron's web UI answers." if ok else "Campertron's web UI does not answer.")
    sys.exit(0 if ok else 1)

note("pid", os.getpid())
config = os.environ["FAKE_CONFIG"] if container else os.path.join(os.environ["XDG_DATA_HOME"], "CampertronConfig")
cache = os.environ["FAKE_CACHE"] if container else os.path.join(os.environ["XDG_DATA_HOME"], "CampertronCache")
os.makedirs(config, exist_ok=True)
os.makedirs(cache, exist_ok=True)
shown = "/config" if container else ("/elsewhere/CampertronConfig" if "other-settings" in faults else config)
line("CampertronConsole %s+abc123 | .NET 11.0.0 (X64) | settings %s | web UI" % (version, shown))
if "exit-early" in faults:
    sys.exit(3)
if "bind-fail" in faults or ("bind-fail-once" in faults and not os.path.exists(os.path.join(state, "bound-once"))):
    note("bound-once", 1)
    sys.stderr.write("Error: web mode can't start: it can't listen on port %d at the address it was given.\n" % port)
    sys.exit(1)
keys = os.path.join(config, "Web.keys")
os.makedirs(keys, mode=0o700, exist_ok=True)
for name in ("instance", "key-1.xml"):
    with open(os.path.join(keys, name), "w") as f:
        f.write("x")
    os.chmod(os.path.join(keys, name), 0o600)
if "extra-file" in faults:
    open(os.path.join(config, "General.yaml"), "w").close()
if "home-file" in faults:
    os.makedirs(os.path.join(os.environ["HOME"], ".aspnet"))
if "never-ready" in faults:
    signal.signal(signal.SIGTERM, lambda *a: sys.exit(0))
    time.sleep(600)

version_of = lambda data: hashlib.sha256(data).hexdigest()[:16]
served_icon = b"\x00\x00\x01\x00\x01\x00other" if "favicon-other" in faults else (b"" if "favicon-empty" in faults else icon)
page = ('<!DOCTYPE html>\n<html lang="en">\n<head>\n<title>%s</title>\n<link rel="stylesheet" href="/assets/site.css?v=%s" />\n'
        '%s<link rel="icon" href="/assets/campertron.ico?v=%s" />\n</head>\n<body><a href="#main">Skip</a>\n'
        '<p>12 letters and digits, such as ABCD-EFGH-JKMN.</p>%s\n<form method="post" action="/setup"></form>\n</body>\n</html>\n') % (
    "Something else" if "not-compiled" in faults else "Set the password – Campertron", version_of(css),
    '<script src="https://cdn.example.net/x.js"></script>\n' if "external-asset" in faults else "",
    version_of(icon), ("<p>" + os.environ["FAKE_CODE"] + "</p>") if "page-shows-code" in faults else "")

# ---- the password, the sign-in and the transfer page's Beam steps, as far as the container smoke test walks them (v0.6.1) ----
TOKEN_VALUE = "tok" + secrets.token_hex(12)
TOKEN = '<input name="__RequestVerificationToken" type="hidden" value="%s" />' % TOKEN_VALUE
page = page.replace('<form method="post" action="/setup"></form>', '<form method="post" action="/setup">' + TOKEN + '</form>')
web = {"password": None, "sessions": set(), "stage": "start", "state": 1, "code": None, "address": "", "port": "", "arrived": "", "result": "",
       "listener": None, "target": None, "sending": ""}
beam_port = os.environ.get("FAKE_BEAM_PORT")

def beam_note(on):
    # what the stub docker shows as the container's listening sockets (/proc/net/tcp)
    if os.environ.get("FAKE_BEAM_STATE"):
        with open(os.environ["FAKE_BEAM_STATE"], "w") as f:
            f.write("on" if on else "off")

def close_listener():
    listener, web["listener"] = web["listener"], None
    if listener is not None:
        try:
            listener.shutdown(socket.SHUT_RDWR)
        except OSError:
            pass
        listener.close()
    beam_note(False)

def listen_for_beam():
    listener = socket.socket()
    listener.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
    listener.bind(("127.0.0.1", int(beam_port)))
    listener.listen(4)
    web["listener"] = listener
    beam_note(True)
    def serve():
        taken = None
        while True:
            try:
                connection, _ = listener.accept()
            except OSError:
                return
            with connection:
                connection.settimeout(5)
                try:
                    code, _, payload = connection.makefile("r").readline().strip().partition(" ")
                    again = taken is not None and code == taken and "beam-two-transfers" in faults
                    if (web["stage"] == "listening" and code == web["code"]) or again:
                        taken, web["arrived"], web["stage"] = code, payload, "arrived"
                        if "beam-keeps-code" not in faults:
                            web["code"] = None
                        if "beam-early-write" in faults:
                            open(os.path.join(config, "General.yaml"), "w").close()
                        if "beam-logs-marker" in faults:
                            line("Beam: " + payload)
                        connection.sendall(b"ok\n")
                        if "beam-two-transfers" in faults:
                            beam_note(False)
                        elif "beam-listens-on" not in faults:
                            close_listener()
                            return
                    else:
                        connection.sendall(b"no\n")
                except OSError:
                    pass
    threading.Thread(target=serve, daemon=True).start()

def transfer_form(handler, inner="", more=""):
    return ('<form method="post" action="/settings/transfer?handler=%s" novalidate="novalidate">\n%s\n<input type="hidden" name="state" value="%d" />\n%s'
            '<div class="actions">\n<button type="submit"%s>Go</button>\n</div>\n</form>\n') % (handler, TOKEN, web["state"], inner, more)

def transfer_page():
    stage, cancel = web["stage"], transfer_form("cancel")
    if stage == "start":
        return transfer_form("beamsend") + transfer_form("beamreceive")
    if stage == "receive-setup":
        if "beam-native-form" in faults:
            inner = ('<input type="radio" id="beam-where-computer" name="where" value="computer" /><label for="beam-where-computer">This computer only</label>\n'
                     '<input type="radio" id="beam-where-network" name="where" value="network" /><label for="beam-where-network">Local network</label>\n'
                     '<select id="beam-receive-address" name="address"><option value="172.17.0.2">172.17.0.2</option></select>\n')
        else:
            inner = '<input type="text" id="beam-receive-address" name="address" value="%s" maxlength="64" />\n' % ("172.17.0.2" if "beam-internal-address" in faults else "")
        inner += '<input type="text" id="beam-receive-port" name="port" value="%s" maxlength="64" />\n' % ("8790" if "beam-other-default" in faults else "8791")
        return transfer_form("beamstart", inner) + cancel
    if stage == "listening":
        address, port = ("172.17.0.2", "8791") if "beam-shows-bound" in faults else (web["address"], web["port"])
        copied = ("172.17.0.2", "8791") if "beam-copies-bound" in faults else (web["address"], web["port"])
        return ('<p class="status" id="status" tabindex="-1">Waiting for a sender.</p>\n<ul class="beam-where">\n<li id="beam-where">Address: %s</li>\n'
                '<li id="beam-port-shown">Port: %s</li>\n</ul>\n%s<div class="actions">\n'
                '<button type="button" class="secondary" id="beam-copy-address" data-copy-text="%s" hidden="hidden">Copy</button>\n'
                '<button type="button" class="secondary" id="beam-copy-port" data-copy-text="%s" hidden="hidden">Copy</button>\n</div>\n'
                '<p class="beam-code-text" id="beam-code" aria-hidden="true">%s</p>\n%s') % (
            address, port, "<p>It listens on 0.0.0.0.</p>\n" if "beam-shows-wildcard" in faults else "", copied[0], copied[1], web["code"],
            "" if "beam-no-time-limit" in faults else '<p id="beam-time-left">The receiver stops by itself in 10 minutes if no sender pairs.</p>\n') + transfer_form("beamstop")
    if stage == "arrived":
        return ('<div class="message info" id="status" role="status"><p>Info: The settings arrived.</p>\n<p id="came-by-beam">They came by Beam.</p>\n</div>\n'
                '<p id="package-holds">%s</p>\n%s') % (web["arrived"], "<p>%s</p>\n" % web["code"] if web["code"] else "") + transfer_form("select") + cancel
    if stage in ("receive-result", "send-result"):
        return '<div class="message info" id="status" role="status" tabindex="-1">\n<p>%s</p>\n</div>\n' % web["result"] + cancel
    if stage == "send-choices":
        searches = sorted(n[:-5] for n in os.listdir(config) if n.endswith(".yaml") and n not in ("General.yaml", "Email.yaml", "Ntfy.yaml", "Web.yaml"))
        inner = '<input type="checkbox" id="file-General" name="file" value="General.yaml" checked="checked" /><label for="file-General">General.yaml</label>\n'
        inner += "".join('<input type="checkbox" id="search-%d" name="search" value="%s" checked="checked" /><label for="search-%d">%s</label>\n' % (i, n, i, n) for i, n in enumerate(searches))
        inner += '<input type="checkbox" id="secret-0" name="secret" value="SmtpPassword" checked="checked" disabled="disabled" />\n'
        return transfer_form("choose", inner, ' name="action" value="continue"') + cancel
    if stage == "send-destination":
        inner = ('<p>%s</p>\n<input type="radio" id="beam-destination-this" name="destination" value="this"%s />\n'
                 '<input type="radio" id="beam-destination-another" name="destination" value="another" />\n') % (
            "Where is the receiving Campertron?", "" if "beam-this-offered" in faults else ' disabled="disabled"')
        return transfer_form("beamdestination", inner) + cancel
    if stage == "send-target":
        return transfer_form("beamtarget", '<input type="text" id="beam-address" name="address" value="" />\n<input type="text" id="beam-port" name="port" value="" />\n') + cancel
    if stage == "send-review":
        return transfer_form("beamsendnow", '<input type="password" id="beam-code" name="code" />\n<input type="checkbox" id="confirm-send" name="confirm" value="yes" />\n') + cancel
    return cancel

def transfer_action(handler, first, every):
    stage = web["stage"]
    if handler == "cancel":
        close_listener()
        web.update(stage="start", code=None, arrived="", result="")
    elif handler == "beamreceive" and stage == "start":
        web["stage"] = "receive-setup"
    elif handler == "beamstart" and stage == "receive-setup" and first("address") and first("port").isdigit():
        alphabet = "ABCDEFGHJKMNPQRSTVWXYZ23456789"
        web.update(stage="listening", address=first("address"), port=first("port"),
                   code="-".join("".join(secrets.choice(alphabet) for _ in range(4)) for _ in range(3)))
        note("beam-code", web["code"])
        if "beam-logs-code" in faults:
            line("Beam: " + web["code"])
        if "beam-no-listener" not in faults:
            listen_for_beam()
    elif handler == "beamstop" and stage == "listening":
        if "beam-survives-stop" not in faults:
            close_listener()
        web.update(stage="receive-result", code=None, result="Info: Stopped. Nothing was changed.")
    elif handler == "beamsend" and stage == "start":
        web["stage"] = "send-choices"
    elif handler == "choose" and stage == "send-choices" and first("action") == "continue":
        web.update(stage="send-target" if "beam-no-destination" in faults else "send-destination", sending=",".join(every("file") + every("search")))
    elif handler == "beamdestination" and stage == "send-destination" and first("destination") == "another":
        web["stage"] = "send-target"
    elif handler == "beamtarget" and stage == "send-target" and first("address") == "127.0.0.1" and first("port").isdigit():
        web.update(stage="send-review", target=int(first("port")))
    elif handler == "beamsendnow" and stage == "send-review" and first("confirm") == "yes":
        try:
            with socket.create_connection(("127.0.0.1", web["target"]), timeout=5) as connection:
                connection.sendall((first("code") + " " + web["sending"] + "\n").encode())
                delivered = connection.makefile("r").readline().strip() == "ok"
        except OSError:
            delivered = False
        web.update(stage="send-result", result="Success: The receiver has the settings." if delivered else "Error: No receiver answered with that code.")

class Handler(http.server.BaseHTTPRequestHandler):
    protocol_version = "HTTP/1.1"
    def signed_in(self):
        cookies = [part.strip() for part in self.headers.get("Cookie", "").split(";")]
        return any("campertron-session-fake=" + session in cookies for session in web["sessions"])
    def html(self, body):
        return self.answer(200, ('<!DOCTYPE html>\n<html lang="en">\n<head>\n<title>Fake</title>\n</head>\n<body>\n' + body + "</body>\n</html>\n").encode(),
                           "text/html; charset=utf-8", cache="no-cache, no-store")
    def pages(self, path):
        if web["password"] is None:
            return self.answer(302, headers=[("Location", "/setup")])
        if path.startswith("/signin"):
            return self.html('<form method="post" action="/signin" novalidate="novalidate">\n' + TOKEN + '\n<input type="password" id="password" name="Password" />\n</form>\n')
        if not self.signed_in():
            return self.answer(302, headers=[("Location", "/signin")])
        return self.html(transfer_page() if path == "/settings/transfer" else "<h1>Start</h1>\n")
    def post(self, path):
        fields = urllib.parse.parse_qs(self.rfile.read(int(self.headers.get("Content-Length") or 0)).decode("utf-8", "replace"), keep_blank_values=True)
        every = lambda name: fields.get(name) or []
        first = lambda name: (every(name) or [""])[0]
        if web["password"] is None:
            if (path == "/setup" and first("__RequestVerificationToken") == TOKEN_VALUE and first("Code") == os.environ["FAKE_CODE"]
                    and first("Password") == first("Repeat") and len(first("Password")) >= 12):
                web["password"] = first("Password")
                return self.answer(302, headers=[("Location", "/signin?notice=password-set")])
            return self.answer(302, headers=[("Location", "/setup")])
        if first("__RequestVerificationToken") != TOKEN_VALUE:
            return self.answer(400, b"<p>token</p>", "text/html; charset=utf-8")
        if path.startswith("/signin"):
            if first("Password") != web["password"]:
                return self.answer(302, headers=[("Location", "/signin")])
            session = secrets.token_hex(16)
            web["sessions"].add(session)
            return self.answer(302, headers=[("Location", "/"), ("Set-Cookie", "campertron-session-fake=%s; path=/; samesite=strict; httponly" % session)])
        if not self.signed_in():
            return self.answer(302, headers=[("Location", "/signin")])
        if path.startswith("/settings/transfer?handler="):
            if first("state") != str(web["state"]):
                return self.answer(400, b"<p>state</p>", "text/html; charset=utf-8")
            transfer_action(path.split("=", 1)[1], first, every)
            web["state"] += 1
            return self.answer(302, headers=[("Location", "/settings/transfer")])
        return self.answer(302, headers=[("Location", "/")])
    def log_message(self, *a):
        pass
    def send_response(self, code, message=None):
        self.send_response_only(code, message)
        self.send_header("Date", self.date_time_string())
        if "server-header" in faults:
            self.send_header("Server", "Kestrel")
    def answer(self, code, body=b"", kind=None, headers=(), cache="no-store"):
        self.send_response(code)
        if "no-csp" not in faults:
            self.send_header("Content-Security-Policy", CSP.replace("'none'", "*", 1) if "weak-csp" in faults else CSP)
        if "no-nosniff" not in faults:
            self.send_header("X-Content-Type-Options", "nosniff")
        self.send_header("X-Frame-Options", "DENY")
        self.send_header("Referrer-Policy", "same-origin")
        if cache:
            self.send_header("Cache-Control", cache)
        if kind:
            self.send_header("Content-Type", kind)
        for k, v in headers:
            self.send_header(k, v)
        self.send_header("Content-Length", str(len(body)))
        self.send_header("Connection", "close")
        self.end_headers()
        if self.command != "HEAD":
            self.wfile.write(body)
    def route(self):
        host = self.headers.get("Host", "")
        if "no-host-check" not in faults and not (host.startswith("127.0.0.1:") or host.startswith("[::1]:")):
            return self.answer(400, b"<p>host</p>", "text/html; charset=utf-8")
        path = self.path
        if self.command == "POST":
            if self.headers.get("Origin") != "http://" + host:
                return self.answer(403, b"<p>origin</p>", "text/html; charset=utf-8")
            if "post-exposed" in faults:
                return self.answer(200, b"<p>started</p>", "text/html; charset=utf-8")
            return self.post(path)
        if path == "/healthz":
            if "health-hang" in faults:
                time.sleep(30)
            return self.answer(200, b"nope" if "health-wrong" in faults else b"ok", "text/html" if "health-type" in faults else "text/plain; charset=utf-8")
        if path == "/favicon.ico" or path == "/assets/campertron.ico?v=" + version_of(icon):
            if "no-favicon" in faults and path == "/favicon.ico":
                return self.answer(404, b"<p>no</p>", "text/html; charset=utf-8")
            kind = "image/png" if "favicon-type" in faults else "image/x-icon"
            return self.answer(200, served_icon, kind, cache="no-cache" if path == "/favicon.ico" else "public, max-age=31536000, immutable")
        if path == "/assets/site.css?v=" + version_of(css):
            return self.answer(200, css, "text/css; charset=utf-8", cache="public, max-age=31536000, immutable")
        if path.startswith("/assets/"):
            if "file-served" in faults and path == "/assets/Web.password":
                return self.answer(200, b"$pbkdf2", "application/octet-stream")
            return self.answer(404, b"<p>no</p>", "text/html; charset=utf-8")
        if path == "/setup" and web["password"] is None:
            if "page-hang" in faults:
                time.sleep(30)
            if "dies-during-checks" in faults:
                os._exit(5)
            return self.answer(200, page.encode(), "text/html; charset=utf-8", cache="no-cache, no-store")
        if path == "/" and "exposed" in faults:
            return self.answer(200, b"<h1>Start</h1>", "text/html; charset=utf-8")
        return self.pages(path)
    do_GET = do_HEAD = do_POST = route
    def do_PUT(self):
        self.answer(405, b"<p>method</p>", "text/html; charset=utf-8", headers=[("Allow", "GET, HEAD, POST")])
    do_DELETE = do_PUT

class Server(http.server.ThreadingHTTPServer):
    address_family = socket.AF_INET6 if listen == "::1" else socket.AF_INET
    daemon_threads = True

bind = os.environ.get("FAKE_BIND_PORT")
server = Server((listen or "127.0.0.1", int(bind) if bind else port), Handler)
threading.Thread(target=server.serve_forever, daemon=True).start()
if "listen-any" in faults:
    line("Web UI: listening on http://0.0.0.0:%d (every network interface of this computer); open http://<this computer's address>:%d/ in a browser. A password is required." % (port, port))
elif container and listen is None:
    line("Web UI: listening on http://[::]:8790 (every network interface of this computer); open http://<this computer's address>:8790/ in a browser. A password is required.")
else:
    shown_listen = "[::1]" if listen == "::1" else listen
    line("Web UI: listening on http://%s:%d (this computer only); open http://%s:%d/ in a browser. A password is required." % (shown_listen, port, shown_listen, port))
if "aspnet-log" in faults:
    sys.stdout.write("info: Microsoft.Hosting.Lifetime[14]\n      Now listening on: http://127.0.0.1:%d\n" % port)
if "stderr-warning" in faults:
    sys.stderr.write("Warning: something\n")
if "stack-trace" in faults:
    sys.stderr.write("Unhandled exception. System.InvalidOperationException: x\n   at Campertron.Web.Run()\n")
if "chatty" in faults:
    for i in range(200000):
        sys.stdout.write("chatter %d ..........................\n" % i)
if "no-setup-code" not in faults:
    line("Web UI: no password is set yet. Enter this one-time setup code in the browser to set it (valid for 30 minutes, for one use):")
    line("Web UI setup code: >>> %s <<<" % os.environ["FAKE_CODE"])
if "child" in faults:
    child = subprocess.Popen([sys.executable, "-c", "import signal,time; signal.signal(signal.SIGTERM, signal.SIG_IGN); time.sleep(120)"])
    note("child", child.pid)

stopping = threading.Event()
def stop(*_):
    stopping.set()
if "ignore-term" in faults:
    signal.signal(signal.SIGTERM, signal.SIG_IGN)
else:
    signal.signal(signal.SIGTERM, stop)
while not stopping.wait(0.1):
    pass
if "child-holds-port" in faults or "detached-holds-port" in faults:
    holder = subprocess.Popen([sys.executable, "-c", "import time; time.sleep(120)"], pass_fds=[server.socket.fileno()],
                              start_new_session="detached-holds-port" in faults)
    note("child" if "child-holds-port" in faults else "detached", holder.pid)
server.shutdown()
if "extra-stop-line" in faults:
    line("Web UI: something else.")
if "no-stopped-line" not in faults:
    line("Web UI: stopped.")
sys.exit(3 if "stop-exit-3" in faults else 0)
'''

FAKE_DOCKER = r'''
import json, os, signal, socket, subprocess, sys, time
state = os.environ["FAKE_DOCKER_STATE"]
faults = set(filter(None, os.environ.get("FAKE_DOCKER", "").split(",")))
with open(os.path.join(state, "calls.jsonl"), "a") as log:
    log.write(json.dumps(sys.argv[1:]) + "\n")
args = sys.argv[1:]
def path(name):
    return os.path.join(state, name + ".json")
def load(name):
    try:
        return json.load(open(path(name)))
    except FileNotFoundError:
        return None
def alive(pid):
    try:
        os.kill(pid, 0)
        return subprocess.run(["ps", "-o", "stat=", "-p", str(pid)], capture_output=True, text=True).stdout.strip()[:1] not in ("Z", "")
    except ProcessLookupError:
        return False
def free():
    with socket.socket() as s:
        s.bind(("127.0.0.1", 0))
        return s.getsockname()[1]
if args[:2] == ["image", "inspect"]:
    if args[-1] != os.environ.get("FAKE_DOCKER_IMAGE", "campertron-smoke:local"):
        sys.exit(1)
    if "--format" in args and ".Config" in args[args.index("--format") + 1]:
        exposed = {"8790/tcp": {}, "8791/tcp": {}}
        if "no-beam-expose" in faults:
            del exposed["8791/tcp"]
        if "extra-expose" in faults:
            exposed["8080/tcp"] = {}
        print(json.dumps({"ExposedPorts": exposed, "Entrypoint": ["sh", "-c", "x"] if "other-entrypoint" in faults else ["dotnet", "CampertronConsole.dll"],
                          "User": "root" if "other-user" in faults else "app"}))
    else:
        print("sha256:" + "0" * 64)
elif args[0] == "run" and "--detach" in args:
    name = args[args.index("--name") + 1]
    mounts = [args[i + 1] for i, a in enumerate(args) if a == "--mount"]
    source = {m.split(",")[2].split("=")[1]: m.split(",")[1].split("=")[1] for m in mounts}
    publish = [args[i + 1] for i, a in enumerate(args) if a == "--publish"]
    host = "--network" in args and args[args.index("--network") + 1] == "host"
    # the container's ports as the host sees them: each published one on a free port of this computer's loopback address; with
    # the host's network (the Beam smoke test's sender) the web UI listens where its own arguments say
    ports = {p.rsplit(":", 1)[1]: free() for p in publish}
    out, err = os.path.join(state, name + ".out"), os.path.join(state, name + ".err")
    env = dict(os.environ, FAKE_CONTAINER="1", FAKE_CONFIG=source["/config"], FAKE_CACHE=source["/cache"])
    app = ["--web"]
    if host:
        app = args[args.index(os.environ.get("FAKE_DOCKER_IMAGE", "campertron-smoke:local")) + 1:]
        port = int(app[app.index("--port") + 1])
    else:
        port = ports["8790"]
        env["FAKE_BIND_PORT"] = str(port)
    if "8791" in ports:
        env.update(FAKE_BEAM_PORT=str(ports["8791"]), FAKE_BEAM_STATE=os.path.join(state, name + ".beam"))
    with open(out, "wb") as o, open(err, "wb") as e:
        p = subprocess.Popen([os.environ["FAKE_APP"], *app], stdout=o, stderr=e, env=env, start_new_session=True)
    json.dump({"pid": p.pid, "port": port, "ports": ports, "host": host, "out": out, "err": err, "exit": None, "publish": publish[0] if publish else None}, open(path(name), "w"))
    print("f" * 64)
elif args[0] == "run" and "--rm" in args:
    mounts = [args[i + 1] for i, a in enumerate(args) if a == "--mount"]
    for m in mounts:
        source = m.split(",")[1].split("=")[1]
        for entry in os.listdir(source):
            full = os.path.join(source, entry)
            subprocess.run(["rm", "-rf", "--", full])
elif args[0] == "port":
    c = load(args[1])
    inner = args[2].split("/")[0]
    everywhere = "publish-all" in faults or ("beam-publish-all" in faults and inner == "8791")
    print(("0.0.0.0:%d\n[::]:%d" if everywhere else "127.0.0.1:%d") % ((c["ports"][inner],) * (2 if everywhere else 1)))
elif args[:2] == ["container", "inspect"]:
    c = load(args[-1])
    if c is None:
        sys.exit(1)
    fmt = args[args.index("--format") + 1] if "--format" in args else None
    running = alive(c["pid"])
    if fmt is None:
        print("[{}]")
    elif "PortBindings" in fmt:
        bound = {inner + "/tcp": [{"HostIp": "0.0.0.0" if "publish-all" in faults or ("beam-publish-all" in faults and inner == "8791") else "127.0.0.1",
                                   "HostPort": str(outer)}] for inner, outer in c["ports"].items()}
        if "extra-publish" in faults and "8791" in c["ports"]:
            bound["9000/tcp"] = [{"HostIp": "127.0.0.1", "HostPort": "9000"}]
        print(json.dumps(bound))
    elif "Networks" in fmt:
        print("172.17.0.2 172.17.0.1 ")
    elif "ExitCode" in fmt:
        print("%s %s false" % ("true" if running else "false", c["exit"] if c["exit"] is not None else 0))
    else:
        print("true" if running else "false")
elif args[0] == "logs":
    c = load(args[1])
    sys.stdout.write(open(c["out"]).read())
    sys.stderr.write(open(c["err"]).read())
elif args[0] == "exec" and args[2] == "cat":
    # the container's own /proc/net: its listening sockets (the web UI's, and the Beam port while the fake says so) and its counters
    if "/proc/net/tcp" in args:
        beam = os.path.join(state, args[1] + ".beam")
        print("  sl  local_address rem_address   st tx_queue rx_queue tr tm->when retrnsmt   uid  timeout inode")
        print("  sl  local_address                         remote_address                        st tx_queue rx_queue tr tm->when retrnsmt   uid  timeout inode")
        print("   0: 00000000000000000000000000000000:2256 00000000000000000000000000000000:0000 0A 00000000:00000000 00:00000000 00000000  1654        0 1 1 0000000000000000 100 0 0 10 0")
        if os.path.exists(beam) and open(beam).read() == "on":
            address = "0100007F" if "beam-binds-one-address" in faults else "00000000000000000000000000000000"
            print("   1: %s:2257 %s:0000 0A 00000000:00000000 00:00000000 00000000  1654        0 2 1 0000000000000000 100 0 0 10 0" % (address, "0" * len(address)))
    else:
        print("Tcp: RtoAlgorithm RtoMin RtoMax MaxConn ActiveOpens PassiveOpens AttemptFails")
        print("Tcp: 1 200 120000 -1 %d 9 0" % (1 if "opened-connection" in faults else 0))
        print("Udp: InDatagrams NoPorts InErrors OutDatagrams RcvbufErrors")
        print("Udp: 0 0 0 %d 0" % (1 if "sent-datagram" in faults else 0))
        print("Udp6InDatagrams                 \t0")
        print("Udp6OutDatagrams                \t%d" % (1 if "sent-datagram6" in faults else 0))
elif args[0] == "exec":
    c = load(args[1])
    if "health-broken" in faults:
        print("Campertron's web UI does not answer.")
        sys.exit(1)
    sys.exit(subprocess.run([os.environ["FAKE_APP"], "--healthcheck", "--listen", "127.0.0.1", "--port", str(c["port"])]).returncode)
elif args[0] == "stop":
    name = args[-1]
    c = load(name)
    os.kill(c["pid"], signal.SIGTERM)
    deadline = time.time() + int(args[args.index("--time") + 1])
    while time.time() < deadline and alive(c["pid"]):
        time.sleep(0.05)
    if alive(c["pid"]):
        os.killpg(c["pid"], signal.SIGKILL)
        c["exit"] = 137
    else:
        try:
            c["exit"] = os.waitpid(c["pid"], 0)[1] >> 8
        except ChildProcessError:
            c["exit"] = 3 if "stop-exit-3" in os.environ.get("FAKE_WEB", "") else 0
    json.dump(c, open(path(name), "w"))
elif args[0] == "rm":
    name = args[-1]
    c = load(name)
    if c is not None:
        try:
            os.killpg(c["pid"], signal.SIGKILL)
        except ProcessLookupError:
            pass
        os.remove(path(name))
        if os.path.exists(os.path.join(state, name + ".beam")):
            os.remove(os.path.join(state, name + ".beam"))
else:
    sys.exit(99)
'''


def write_executable(path, source):
    with open(path, "w") as file:
        file.write("#!" + sys.executable + " -I\n" + source)
    os.chmod(path, 0o755)


def write_fake_release(folder):
    """A folder like an extracted console archive: CampertronConsole (the fake) and the files the smoke test looks for."""
    os.makedirs(folder, exist_ok=True)
    app = os.path.join(folder, "CampertronConsole")
    write_executable(app, FAKE_APP)
    for name in ("CampertronWeb.dll", "CampertronLibrary.dll"):
        open(os.path.join(folder, name), "wb").close()
    return app


def alive(pid):
    try:
        os.kill(pid, 0)
    except ProcessLookupError:
        return False
    status = subprocess.run(["ps", "-o", "stat=", "-p", str(pid)], capture_output=True, text=True).stdout.strip()
    return bool(status) and not status.startswith("Z")


class Base(unittest.TestCase):
    def setUp(self):
        self.root = tempfile.mkdtemp(prefix="test-web-smoke-")
        self.addCleanup(shutil.rmtree, self.root, ignore_errors=True)
        self.temp = os.path.join(self.root, "tmp")
        self.state = os.path.join(self.root, "state")
        os.makedirs(self.temp)
        os.makedirs(self.state)
        self.app = write_fake_release(os.path.join(self.root, "release folder; touch INJECTED $(touch INJECTED2)"))
        patcher = mock.patch.object(tempfile, "tempdir", self.temp)
        patcher.start()
        self.addCleanup(patcher.stop)
        self.env = {"FAKE_ICON": ICON, "FAKE_STATE": self.state, "FAKE_CODE": CODE, "FAKE_VERSION": VERSION, "FAKE_WEB": ""}

    def run_smoke(self, *argv, faults="", env=None, start_timeout="20", stop_timeout="5"):
        """The smoke test in this process: its exit code and output."""
        variables = dict(self.env, FAKE_WEB=faults, **(env or {}))
        if argv and argv[0] in ("native", "container"):
            for option, value in (("--start-timeout", start_timeout), ("--stop-timeout", stop_timeout)):
                if option not in argv:
                    argv = argv + (option, value)
        out, err = io.StringIO(), io.StringIO()
        with mock.patch.dict(os.environ, variables), contextlib.redirect_stdout(out), contextlib.redirect_stderr(err):
            code = smoke.main(list(argv), signals=False)
        self.output = out.getvalue() + err.getvalue()
        return code

    def native(self, faults="", **options):
        return self.run_smoke("native", "--app", self.app, "--version", VERSION, "--icon", ICON, faults=faults, **options)

    def assertFailsWith(self, faults, text, **options):
        code = self.native(faults, **options)
        self.assertEqual(code, smoke.EXIT_FAILED, self.output)
        self.assertIn(text, self.output)
        self.assertCleanedUp()

    def pid(self, name="pid"):
        with open(os.path.join(self.state, name)) as file:
            return int(file.read())

    def assertCleanedUp(self):
        """No process of the fake left, no temporary folder left, the setup code nowhere in the output."""
        for name in ("pid", "child"):
            if os.path.exists(os.path.join(self.state, name)):
                self.assertFalse(alive(self.pid(name)), name + " is still running")
        self.assertEqual(os.listdir(self.temp), [], "the smoke test left a temporary folder")
        self.assertNotIn(CODE, self.output)
        self.assertFalse(os.path.exists(os.path.join(self.root, "INJECTED")))
        self.assertFalse(os.path.exists("INJECTED2"))


class InputSafety(Base):
    def refused(self, *argv):
        code = self.run_smoke(*argv)
        self.assertEqual(code, smoke.EXIT_REFUSED, self.output)
        self.assertEqual(os.listdir(self.temp), [])
        self.assertFalse(os.path.exists(os.path.join(self.state, "pid")), "the program was started")

    def test_a_missing_app_is_refused(self):
        self.refused("native", "--app", os.path.join(self.root, "nothing", "CampertronConsole"), "--version", VERSION, "--icon", ICON)

    def test_a_relative_app_is_refused(self):
        self.refused("native", "--app", "CampertronConsole", "--version", VERSION, "--icon", ICON)

    def test_another_program_is_refused(self):
        other = os.path.join(os.path.dirname(self.app), "CampertronGUI")
        shutil.copy(self.app, other)
        self.refused("native", "--app", other, "--version", VERSION, "--icon", ICON)

    def test_a_windows_executable_is_not_run_on_linux(self):
        exe = self.app + ".exe"
        shutil.copy(self.app, exe)
        self.refused("native", "--app", exe, "--version", VERSION, "--icon", ICON)

    def test_an_app_that_cant_be_executed_is_refused(self):
        os.chmod(self.app, 0o644)
        self.refused("native", "--app", self.app, "--version", VERSION, "--icon", ICON)

    def test_a_folder_without_the_web_ui_is_refused(self):
        os.remove(os.path.join(os.path.dirname(self.app), "CampertronWeb.dll"))
        self.refused("native", "--app", self.app, "--version", VERSION, "--icon", ICON)

    def test_an_address_beyond_loopback_is_refused(self):
        for address in ("0.0.0.0", "::", "localhost", "192.168.1.2", "example.com", "127.0.0.1 --listen 0.0.0.0"):
            with self.subTest(address=address):
                self.refused("native", "--app", self.app, "--version", VERSION, "--icon", ICON, "--listen", address)

    def test_an_invalid_port_is_refused(self):
        for port in ("-1", "80", "1023", "65536", "x", "8790;id"):
            with self.subTest(port=port):
                self.refused("native", "--app", self.app, "--version", VERSION, "--icon", ICON, "--port", port)

    def test_extra_or_injected_arguments_are_refused(self):
        self.refused("native", "--app", self.app, "--version", VERSION, "--icon", ICON, "--", "--listen", "0.0.0.0")
        self.refused("native", "--app", self.app, "--version", VERSION, "--icon", ICON, "--extra")
        self.refused("native", "--app", self.app, "--version", VERSION, "--icon", ICON, "--lis", "0.0.0.0")
        self.refused("native", "--app", self.app, "--version", "1.0; rm -rf /", "--icon", ICON)
        self.refused("native", "--app", "--web", "--version", VERSION, "--icon", ICON)

    def test_unbounded_timeouts_are_refused(self):
        for value in ("0", "-5", "601", "inf", "nan"):
            with self.subTest(value=value):
                self.refused("native", "--app", self.app, "--version", VERSION, "--icon", ICON, "--start-timeout", value)
                self.refused("native", "--app", self.app, "--version", VERSION, "--icon", ICON, "--stop-timeout", value)

    def test_an_icon_that_is_not_an_icon_is_refused(self):
        other = os.path.join(self.root, "x.ico")
        with open(other, "wb") as file:
            file.write(b"\x89PNG....")
        self.refused("native", "--app", self.app, "--version", VERSION, "--icon", other)

    def test_an_unsupported_platform_is_refused(self):
        with mock.patch.object(smoke, "PLATFORM", "freebsd14"):
            self.refused("native", "--app", self.app, "--version", VERSION, "--icon", ICON)

    def test_windows_and_macos_run_only_on_a_fresh_hosted_runner(self):
        home = os.path.join(self.root, "home")
        support = os.path.join(home, "Library", "Application Support")
        os.makedirs(support)
        with mock.patch.object(smoke, "PLATFORM", "darwin"), mock.patch.dict(os.environ, {"HOME": home}):
            with mock.patch.dict(os.environ, {"GITHUB_ACTIONS": "", "RUNNER_ENVIRONMENT": ""}):
                self.refused("native", "--app", self.app, "--version", VERSION, "--icon", ICON)
            with mock.patch.dict(os.environ, {"GITHUB_ACTIONS": "true", "RUNNER_ENVIRONMENT": "self-hosted"}):
                self.refused("native", "--app", self.app, "--version", VERSION, "--icon", ICON)
            os.makedirs(os.path.join(support, "CampertronConfig"))
            with mock.patch.dict(os.environ, {"GITHUB_ACTIONS": "true", "RUNNER_ENVIRONMENT": "github-hosted"}):
                self.refused("native", "--app", self.app, "--version", VERSION, "--icon", ICON)
            self.assertEqual(os.listdir(support), ["CampertronConfig"], "a folder that existed before was touched")

    def test_container_mode_refuses_an_image_name_that_is_an_option(self):
        self.refused("container", "--image", "--privileged", "--version", VERSION, "--icon", ICON)
        self.refused("container", "--image", "Image With Spaces", "--version", VERSION, "--icon", ICON)


class Startup(Base):
    def test_a_good_web_mode_passes_and_leaves_nothing_behind(self):
        unrelated_file = os.path.join(self.temp, "..", "unrelated.txt")
        with open(unrelated_file, "w") as file:
            file.write("keep")
        unrelated = subprocess.Popen([sys.executable, "-c", "import time; time.sleep(60)"])
        self.addCleanup(unrelated.kill)
        code = self.native()
        self.assertEqual(code, smoke.EXIT_PASSED, self.output)
        for check in ("command line: ok", "start: ok", "--healthcheck: ok", "health answer: ok", "request checks: ok",
                      "password boundary: ok", "setup page: ok", "icon: ok", "stop: ok", "passed"):
            self.assertIn("web-smoke: " + check, self.output)
        self.assertCleanedUp()
        self.assertTrue(os.path.exists(unrelated_file))
        self.assertIsNone(unrelated.poll(), "an unrelated process was stopped")

    def test_the_ipv6_loopback_address_works_too(self):
        if not socket.has_ipv6:
            self.skipTest("no IPv6")
        code = self.run_smoke("native", "--app", self.app, "--version", VERSION, "--icon", ICON, "--listen", "::1")
        self.assertEqual(code, smoke.EXIT_PASSED, self.output)

    def test_a_program_that_ends_before_it_listens_fails(self):
        self.assertFailsWith("exit-early", "ended with exit code 3 before it listened")

    def test_a_taken_port_given_by_the_caller_fails_as_a_bind_failure(self):
        code = self.run_smoke("native", "--app", self.app, "--version", VERSION, "--icon", ICON, "--port", str(smoke.free_port("127.0.0.1")), faults="bind-fail")
        self.assertEqual(code, smoke.EXIT_FAILED, self.output)
        self.assertIn("bind failed", self.output)
        self.assertNotIn("trying another", self.output)
        self.assertCleanedUp()

    def test_a_port_taken_between_choice_and_start_is_chosen_again(self):
        code = self.native("bind-fail-once")
        self.assertEqual(code, smoke.EXIT_PASSED, self.output)
        self.assertIn("trying another", self.output)

    def test_a_port_that_stays_taken_fails_after_three_attempts(self):
        code = self.native("bind-fail")
        self.assertEqual(code, smoke.EXIT_FAILED, self.output)
        self.assertEqual(self.output.count("trying another"), 2)
        self.assertIn("bind failed", self.output)

    def test_a_start_that_never_says_where_it_listens_times_out(self):
        began = time.monotonic()
        self.assertFailsWith("never-ready", "did not say where it listens within 2 seconds", start_timeout="2")
        self.assertLess(time.monotonic() - began, 20)
        self.assertNotIn("stopped by force", self.output, "the cleanup stops a program that obeys SIGTERM without force")

    def test_no_setup_code_times_out(self):
        self.assertFailsWith("no-setup-code", "did not say where it listens within 2 seconds", start_timeout="2")

    def test_another_version_fails(self):
        self.assertFailsWith("wrong-version", "is not web mode's start line for CampertronConsole " + VERSION)

    def test_another_settings_folder_fails(self):
        self.assertFailsWith("other-settings", "did not use the smoke test's own settings folder")

    def test_listening_on_every_interface_fails(self):
        self.assertFailsWith("listen-any", "does not say that it listens where it was told to")

    def test_aspnet_core_logging_fails(self):
        self.assertFailsWith("aspnet-log", "ASP.NET Core wrote to the console")

    def test_standard_error_fails(self):
        self.assertFailsWith("stderr-warning", "wrote to standard error")

    def test_a_stack_trace_fails(self):
        self.assertFailsWith("stack-trace", "exception or a stack trace")

    def test_much_output_does_not_block_and_fails_at_once(self):
        began = time.monotonic()
        self.assertFailsWith("chatty", "wrote more than 256 KB to its console")
        self.assertLess(time.monotonic() - began, 15)

    def test_a_wrong_listen_that_is_accepted_fails(self):
        self.assertFailsWith("accept-bad-listen", "a wrong --listen was not refused")

    def test_a_refusal_that_creates_folders_fails(self):
        self.assertFailsWith("create-on-refusal", "created Campertron's folders")

    def test_the_setup_code_is_never_shown(self):
        code = self.native("no-favicon")
        self.assertEqual(code, smoke.EXIT_FAILED)
        self.assertIn(">>> [setup code removed] <<<", self.output)
        self.assertNotIn(CODE, self.output)
        self.assertNotIn(self.temp, self.output, "a temporary folder's path was shown")

    def test_redact_removes_codes_paths_and_control_characters(self):
        text = smoke.redact("a >>> ABCD-EFGH-JKMN <<< b QRST-VWXY-Z234 /tmp/x/y \x1b[31m", ["/tmp/x"])
        self.assertEqual(text, "a >>> [setup code removed] <<< b [setup code removed] <smoke folder>/y \\x1b[31m")


class HttpChecks(Base):
    def test_a_wrong_health_answer_fails(self):
        self.assertFailsWith("health-wrong", "--healthcheck against the running web UI did not succeed")

    def test_a_health_answer_of_another_type_fails(self):
        self.assertFailsWith("health-type", "GET /healthz is not text/plain")

    def test_a_health_check_that_fails_against_a_running_web_ui_fails(self):
        self.assertFailsWith("healthcheck-broken", "--healthcheck against the running web UI did not succeed")

    def test_a_health_answer_that_hangs_fails_the_health_check(self):
        self.assertFailsWith("health-hang", "--healthcheck against the running web UI did not succeed")

    def test_a_request_that_hangs_times_out(self):
        with mock.patch.object(smoke, "REQUEST_TIMEOUT", 1.0):
            self.assertFailsWith("page-hang", "GET /setup got no answer")

    def test_a_missing_favicon_fails(self):
        self.assertFailsWith("no-favicon", "GET /favicon.ico did not answer 200")

    def test_a_favicon_of_another_type_fails(self):
        self.assertFailsWith("favicon-type", "is not image/x-icon")

    def test_an_empty_favicon_fails(self):
        self.assertFailsWith("favicon-empty", "is empty")

    def test_another_icon_fails(self):
        self.assertFailsWith("favicon-other", "is not the approved campertron.ico")

    def test_a_missing_content_security_policy_fails(self):
        self.assertFailsWith("no-csp", "lacks the web UI's Content-Security-Policy")

    def test_a_weaker_content_security_policy_fails(self):
        self.assertFailsWith("weak-csp", "lacks the web UI's Content-Security-Policy")

    def test_a_missing_nosniff_fails(self):
        self.assertFailsWith("no-nosniff", "lacks X-Content-Type-Options")

    def test_a_server_header_fails(self):
        self.assertFailsWith("server-header", "names its server")

    def test_a_page_without_a_password_fails(self):
        self.assertFailsWith("exposed", "GET / without a password did not lead to the setup")

    def test_a_post_without_a_password_that_succeeds_fails(self):
        self.assertFailsWith("post-exposed", "a POST without a password was not led to the setup")

    def test_a_missing_host_check_fails(self):
        self.assertFailsWith("no-host-check", "another host name was not refused")

    def test_a_served_settings_file_fails(self):
        self.assertFailsWith("file-served", "GET /assets/Web.password was not refused")

    def test_an_external_address_fails(self):
        self.assertFailsWith("external-asset", "names an address outside the web UI")

    def test_a_page_that_is_not_the_compiled_page_fails(self):
        self.assertFailsWith("not-compiled", "is not the web UI's compiled page")

    def test_a_page_that_shows_the_setup_code_fails(self):
        self.assertFailsWith("page-shows-code", "the setup page shows the setup code")

    def test_a_program_that_dies_during_the_checks_fails(self):
        self.assertFailsWith("dies-during-checks", "got no answer")


class Cleanup(Base):
    def test_a_program_that_ignores_sigterm_is_stopped_by_force_and_fails(self):
        self.assertFailsWith("ignore-term", "did not stop within 2 seconds of SIGTERM", stop_timeout="2")
        self.assertIn("stopped by force", self.output)

    def test_a_remaining_child_process_fails_and_is_stopped(self):
        self.assertFailsWith("child", "a process of the web UI remained")

    def test_a_port_kept_open_by_a_child_fails_and_is_closed(self):
        self.assertFailsWith("child-holds-port", "a process of the web UI remained")

    def test_a_port_left_listening_by_another_process_fails(self):
        # a process outside the web UI's process group keeps its socket: the port check, not the process check, finds it
        try:
            self.assertFailsWith("detached-holds-port", "still listens after the web UI stopped")
        finally:
            os.kill(self.pid("detached"), signal.SIGKILL)

    def test_the_smoke_test_asks_no_other_computer(self):
        for address in ("192.0.2.1", "example.com", "0.0.0.0"):
            with self.subTest(address=address):
                with self.assertRaises(smoke.Failed):
                    smoke.request(address, 80, "GET", "/")
                with self.assertRaises(smoke.Failed):
                    smoke.port_open(address, 80)

    def test_another_exit_code_fails(self):
        self.assertFailsWith("stop-exit-3", "stopped with exit code 3, not 0")

    def test_a_missing_stopped_line_fails(self):
        self.assertFailsWith("no-stopped-line", "did not end with exactly one more line")

    def test_another_line_at_the_stop_fails(self):
        self.assertFailsWith("extra-stop-line", "did not end with exactly one more line")

    def test_a_settings_file_written_by_web_mode_fails(self):
        self.assertFailsWith("extra-file", "holds other files than the web UI's keys")

    def test_a_file_in_the_home_folder_fails(self):
        self.assertFailsWith("home-file", "wrote into its home folder")

    def test_a_cleanup_that_fails_fails_the_smoke_test(self):
        real = smoke.remove_tree

        def removes_then_fails(path):
            real(path)
            raise smoke.Failed("could not remove")
        with mock.patch.object(smoke, "remove_tree", removes_then_fails):
            code = self.native()
        self.assertEqual(code, smoke.EXIT_FAILED, self.output)
        self.assertIn("the cleanup failed", self.output)

    def test_a_canceled_smoke_test_stops_the_web_ui_and_removes_its_folders(self):
        env = dict(os.environ, TMPDIR=self.temp, **dict(self.env, FAKE_WEB="page-hang"))
        smoke_test = subprocess.Popen([sys.executable, "-I", os.path.join(HERE, "web-smoke.py"), "native", "--app", self.app,
                                       "--version", VERSION, "--icon", ICON], stdout=subprocess.PIPE, stderr=subprocess.STDOUT, env=env, text=True)
        lines = []
        for line in smoke_test.stdout:
            lines.append(line)
            if "password boundary: ok" in line:
                break
        smoke_test.send_signal(signal.SIGTERM)
        rest, _ = smoke_test.communicate(timeout=60)
        self.output = "".join(lines) + rest
        self.assertEqual(smoke_test.returncode, smoke.EXIT_FAILED, self.output)
        self.assertIn("was interrupted", self.output)
        self.assertCleanedUp()


class PlatformWrappers(Base):
    def test_windows_starts_a_process_group_and_sends_ctrl_break(self):
        started = {}

        class FakeProcess:
            pid, _handle, returncode = 4242, 77, None

            def poll(self):
                return self.returncode

        def popen(argv, **options):
            started.update(argv=argv, **options)
            return FakeProcess()
        folder = tempfile.mkdtemp(dir=self.root)
        with mock.patch.object(smoke, "WINDOWS", True), mock.patch.object(smoke, "PLATFORM", "win32"), \
                mock.patch.object(smoke.subprocess, "CREATE_NEW_PROCESS_GROUP", 0x200, create=True), \
                mock.patch.object(smoke.signal, "CTRL_BREAK_EVENT", 1, create=True), \
                mock.patch.object(smoke.subprocess, "Popen", popen), mock.patch.object(smoke, "WindowsJob") as job, \
                mock.patch.object(smoke.os, "kill") as kill:
            program = smoke.Program(["C:\\a b\\CampertronConsole.exe", "--web", "--listen", "127.0.0.1", "--port", "5000"], {}, folder)
            program.stop_gracefully()
        self.assertEqual(started["argv"], ["C:\\a b\\CampertronConsole.exe", "--web", "--listen", "127.0.0.1", "--port", "5000"])
        self.assertEqual(started["creationflags"], 0x200)
        self.assertNotIn("shell", started)
        self.assertNotIn("start_new_session", started)
        job.assert_called_once()
        kill.assert_called_once_with(4242, 1)

    def test_unix_starts_a_session_of_its_own_without_a_shell(self):
        started = {}

        class FakeProcess:
            pid, returncode = 4242, None

            def poll(self):
                return None

            def send_signal(self, number):
                started["signal"] = number

        def popen(argv, **options):
            started.update(argv=argv, **options)
            return FakeProcess()
        folder = tempfile.mkdtemp(dir=self.root)
        with mock.patch.object(smoke.subprocess, "Popen", popen):
            program = smoke.Program(["/a b/CampertronConsole", "--web"], {}, folder)
            program.stop_gracefully()
        self.assertTrue(started["start_new_session"])
        self.assertNotIn("shell", started)
        self.assertEqual(started["stdin"], subprocess.DEVNULL)
        self.assertEqual(started["signal"], signal.SIGTERM)

    def test_the_web_ui_gets_the_isolated_folders_and_no_container_variable(self):
        with mock.patch.dict(os.environ, {"DOTNET_RUNNING_IN_CONTAINER": "true", "XDG_DATA_HOME": "/real", "HOME": "/real-home"}):
            isolation = smoke.Isolation(tempfile.mkdtemp(dir=self.root))
            env = isolation.environment()
        self.assertNotIn("DOTNET_RUNNING_IN_CONTAINER", env)
        self.assertEqual(env["XDG_DATA_HOME"], isolation.data)
        self.assertEqual(env["HOME"], isolation.home)
        self.assertTrue(isolation.data.startswith(self.root))



# ---- Windows: the job object after the stop (TD-86). Windows' job objects can't run here: a fake job, a fake monotonic
# clock and a fake sleep stand in for them, so the wait, the names and the cleanup are judged exactly; the real job object
# runs only in the release workflow's Windows jobs.

class FakeClock:
    """The monotonic clock and the sleep of the smoke test: a sleep moves the clock by its seconds times stretch."""

    def __init__(self, stretch=1.0):
        self.now, self.stretch, self.sleeps = 1000.0, stretch, []

    def monotonic(self):
        return self.now

    def sleep(self, seconds):
        assert seconds >= 0, "a negative sleep"
        self.sleeps.append(seconds)
        self.now += seconds * self.stretch


def wall_clock(*_):
    raise AssertionError("the wall clock was read: the wait must keep its deadline by the monotonic clock")


class FakeJob:
    """A job object as the smoke test asks it. Each process ends at its time on the fake clock (None: never by itself);
    terminate() ends those that can be ended kill_delay seconds later. Every question and act is kept in events."""

    def __init__(self, clock, processes, fail_at=None, kill_delay=0.19):
        self.clock, self.processes, self.fail_at, self.kill_delay = clock, processes, fail_at, kill_delay
        self.events, self.asked, self.terminated, self.closed = [], 0, 0, False

    def running(self):
        return [p for p in self.processes if p["end"] is None or p["end"] > self.clock.now]

    def active(self):
        self.asked += 1
        if self.fail_at is not None and self.asked >= self.fail_at:
            self.events.append("failed")
            raise smoke.Failed("the smoke test can't read its job object (error 6)")
        count = len(self.running())
        self.events.append("active %d" % count)
        return count

    def totals(self):
        return len(self.processes), self.active()

    def describe(self, paths=()):
        running = self.running()
        self.events.append("describe " + " ".join(str(p["pid"]) for p in running))
        names = {p["pid"]: (p["image"].rsplit("\\", 1)[-1], p["parent"]) for p in self.processes}
        names[7000] = ("python.exe", 1)
        facts = {p["pid"]: {"image": p["image"], "state": "running", "age": 1.5, "command": p.get("command", p["image"])} for p in self.processes}
        return smoke.describe_processes([p["pid"] for p in running], len(running), facts.__getitem__, names, paths)

    def terminate(self):
        self.terminated += 1
        self.events.append("terminate")
        for p in self.running():
            if not p.get("unkillable"):
                p["end"] = self.clock.now + self.kill_delay

    def close(self):
        self.closed = True


def process(pid, end, image="C:\\Windows\\System32\\conhost.exe", parent=4242, **more):
    return dict(pid=pid, end=end, image=image, parent=parent, **more)


class WindowsJobSettle(Base):
    def setUp(self):
        super().setUp()
        self.clock = FakeClock()

    def timed(self):
        """The fake clock and sleep in place of the real ones, and the wall clock forbidden."""
        stack = contextlib.ExitStack()
        stack.enter_context(mock.patch.object(smoke.time, "monotonic", self.clock.monotonic))
        stack.enter_context(mock.patch.object(smoke.time, "sleep", self.clock.sleep))
        stack.enter_context(mock.patch.object(smoke.time, "time", wall_clock))
        return stack

    def settle(self, job, moment="after the web UI ended"):
        out = io.StringIO()
        with self.timed(), contextlib.redirect_stdout(out):
            left = smoke.settle_job(job, [self.root], moment)
        self.output = out.getvalue()
        return left

    def test_the_bound_is_short_fixed_and_below_the_stop_timeout(self):
        self.assertEqual((smoke.JOB_SETTLE_TIMEOUT, smoke.JOB_SETTLE_POLL), (2.0, 0.05))
        self.assertLess(smoke.JOB_SETTLE_TIMEOUT, smoke.STOP_TIMEOUT_DEFAULT)

    def test_an_empty_job_passes_at_once_without_a_wait(self):
        job = FakeJob(self.clock, [process(4242, end=999.0, image="C:\\apps\\CampertronConsole.exe", parent=7000)])
        self.assertEqual(self.settle(job), 0)
        self.assertEqual(self.clock.sleeps, [])
        self.assertEqual(job.asked, 1)
        self.assertEqual(self.clock.now, 1000.0)
        self.assertIn("job object after the web UI ended: empty (1 process in all)", self.output)

    def test_the_wait_asks_at_once_and_never_sleeps_when_nothing_runs(self):
        asked = []
        with self.timed():
            left, waited, questions = smoke.wait_until_empty(lambda: asked.append(1) or 0)
        self.assertEqual((left, waited, questions, len(asked), self.clock.sleeps), (0, 0.0, 1, 1, []))

    def test_a_process_that_ends_during_the_wait_passes_and_is_named_first(self):
        job = FakeJob(self.clock, [process(4243, end=1000.29)])  # just before the question at 0.3 s
        self.assertEqual(self.settle(job), 0)
        self.assertIn("1 of 1 process still running; it may take up to 2.0 s to end by itself", self.output)
        self.assertIn("process 4243, C:\\Windows\\System32\\conhost.exe, parent 4242, running, started 1.500 s ago", self.output)
        self.assertLess(self.output.index("process 4243"), self.output.index("empty after"))
        self.assertIn("empty after 0.300 s", self.output)
        self.assertTrue(all(0 < s <= smoke.JOB_SETTLE_POLL for s in self.clock.sleeps), self.clock.sleeps)
        self.assertLess(self.clock.now, 1000.0 + smoke.JOB_SETTLE_TIMEOUT)

    def test_a_process_that_stays_past_the_deadline_fails_and_is_named_again(self):
        job = FakeJob(self.clock, [process(4243, end=None)])
        self.assertEqual(self.settle(job), 1)
        self.assertAlmostEqual(self.clock.now, 1000.0 + smoke.JOB_SETTLE_TIMEOUT, places=9)
        self.assertIn("1 process still running after 2.000 s", self.output)
        self.assertEqual(self.output.count("process 4243, C:\\Windows\\System32\\conhost.exe"), 2)
        self.assertEqual(job.events[-2:], ["active 1", "describe 4243"])

    def test_processes_that_end_at_different_times_pass(self):
        job = FakeJob(self.clock, [process(4243, end=1000.09), process(4244, end=1000.69), process(4245, end=1001.89)])
        self.assertEqual(self.settle(job), 0)
        self.assertIn("3 of 3 processes still running", self.output)
        self.assertIn("empty after 1.900 s", self.output)

    def test_one_process_that_stays_among_several_fails_and_only_it_is_named_at_the_end(self):
        job = FakeJob(self.clock, [process(4243, end=1000.1), process(4244, end=None, image="C:\\x\\helper.exe"), process(4245, end=1000.5)])
        self.assertEqual(self.settle(job), 1)
        end = self.output[self.output.index("still running after"):]
        self.assertIn("process 4244, C:\\x\\helper.exe", end)
        self.assertNotIn("process 4243", end)
        self.assertNotIn("process 4245", end)

    def test_a_process_that_ends_just_before_the_deadline_passes(self):
        job = FakeJob(self.clock, [process(4243, end=1000.0 + smoke.JOB_SETTLE_TIMEOUT - 0.001)])
        self.assertEqual(self.settle(job), 0)
        self.assertAlmostEqual(self.clock.now, 1000.0 + smoke.JOB_SETTLE_TIMEOUT, places=9)

    def test_a_process_that_ends_just_after_the_deadline_fails(self):
        job = FakeJob(self.clock, [process(4243, end=1000.0 + smoke.JOB_SETTLE_TIMEOUT + 0.001)])
        self.assertEqual(self.settle(job), 1)
        self.assertAlmostEqual(self.clock.now, 1000.0 + smoke.JOB_SETTLE_TIMEOUT, places=9)

    def test_the_questions_are_bounded_and_at_most_a_poll_apart(self):
        job = FakeJob(self.clock, [process(4243, end=None)])
        self.settle(job)
        limit = math.ceil(smoke.JOB_SETTLE_TIMEOUT / smoke.JOB_SETTLE_POLL) + 2
        self.assertLessEqual(job.asked, limit + 1)  # the totals' question, then the wait's
        self.assertTrue(all(0 < s <= smoke.JOB_SETTLE_POLL + 1e-12 for s in self.clock.sleeps), self.clock.sleeps)
        self.assertAlmostEqual(sum(self.clock.sleeps), smoke.JOB_SETTLE_TIMEOUT, places=9)

    def test_the_deadline_is_the_clocks_not_a_count_of_questions(self):
        # each sleep takes ten times as long as asked (a busy runner): the deadline still ends the wait in 2 seconds
        self.clock.stretch = 10.0
        job = FakeJob(self.clock, [process(4243, end=None)])
        self.assertEqual(self.settle(job), 1)
        self.assertEqual(job.asked, 1 + 5)  # the totals' question, then at 0, 0.5, 1.0, 1.5 and 2.0 seconds
        self.assertAlmostEqual(self.clock.now, 1002.0, places=9)

    def test_a_sleep_that_returns_at_once_cannot_make_the_wait_endless(self):
        self.clock.stretch = 0.0  # the clock never moves: only the bound on the questions ends it, and it fails
        job = FakeJob(self.clock, [process(4243, end=None)])
        self.assertEqual(self.settle(job), 1)
        self.assertEqual(job.asked, 1 + math.ceil(smoke.JOB_SETTLE_TIMEOUT / smoke.JOB_SETTLE_POLL) + 2)

    def test_a_failed_question_fails(self):
        for fail_at in (1, 2, 3):
            with self.subTest(fail_at=fail_at):
                clock = self.clock = FakeClock()
                job = FakeJob(clock, [process(4243, end=None)], fail_at=fail_at)
                with self.assertRaisesRegex(smoke.Failed, r"can't read its job object \(error 6\)"):
                    self.settle(job)

    def test_descriptions_are_bounded_and_show_no_secret(self):
        long_command = "C:\\x\\a.exe " + "--web " * 2000 + ">>> WXYZ-2345-6789 <<< " + self.root + "\\Web.keys \x1b[31m"
        pids = list(range(5000, 5030))
        facts = {pid: {"image": "C:\\x\\a.exe", "state": "running", "command": long_command} for pid in pids}
        lines = smoke.describe_processes(pids, 30, facts.__getitem__, {}, [self.root])
        self.assertEqual(len(lines), smoke.JOB_DESCRIBE_LIMIT + 1)
        self.assertEqual(lines[-1], "and 14 more not named")
        self.assertTrue(all(len(line) <= smoke.JOB_LINE_LIMIT for line in lines))
        short = smoke.describe_processes([5000], 1, {5000: {"command": "a " + CODE + " " + self.root + " \x1b"}}.__getitem__, {}, [self.root])
        self.assertNotIn(CODE, short[0])
        self.assertNotIn(self.root, short[0])
        self.assertNotIn("\x1b", short[0])
        self.assertIn("<smoke folder>", short[0])

    def test_a_command_line_is_redacted_before_it_is_cut(self):
        # the setup code and the smoke folder across the command line's cut: no part of either is ever shown
        for pad in range(180, smoke.JOB_COMMAND_LIMIT):
            with self.subTest(pad=pad):
                command = "a" * pad + " " + CODE + " " + self.root + "\\Web.keys"
                line = smoke.describe_processes([5000], 1, {5000: {"command": command}}.__getitem__, {}, [self.root])[0]
                shown = line.split("command line: ", 1)[1]
                self.assertEqual(shown, ("a" * pad + " [setup code removed] <smoke folder>\\Web.keys")[:smoke.JOB_COMMAND_LIMIT])

    def test_a_process_that_cant_be_read_is_still_named_by_what_is_known(self):
        def facts(pid):
            raise OSError("gone")
        lines = smoke.describe_processes([5000, 5001], 3, facts, {5000: ("conhost.exe", 4242), 4242: ("CampertronConsole.exe", 7000)})
        self.assertEqual(lines[0], "process 5000, conhost.exe, parent 4242 (CampertronConsole.exe), state unknown, not readable (OSError), command line: unknown")
        self.assertEqual(lines[1], "process 5001, image unknown, parent unknown, state unknown, not readable (OSError), command line: unknown")
        self.assertEqual(lines[2], "and 1 more not named")

    def test_the_job_is_named_after_the_start(self):
        job = FakeJob(self.clock, [process(4242, end=None, image="C:\\apps\\CampertronConsole.exe", parent=7000, command="CampertronConsole.exe --web")])
        out = io.StringIO()
        with contextlib.redirect_stdout(out):
            smoke.report_job(job, [], "after the start")
        self.assertEqual(out.getvalue().splitlines(), [
            "web-smoke: job object after the start: 1 process running, 1 process in all",
            "web-smoke:   process 4242, C:\\apps\\CampertronConsole.exe, parent 7000 (python.exe), running, started 1.500 s ago, command line: CampertronConsole.exe --web"])

    # ---- the program and its cleanup, as on Windows

    def windows_program(self, job):
        """A Program as on Windows (its process already ended with exit code 0, its job the fake), and what it was given."""
        class Ended:
            pid, _handle, returncode = 4242, 77, 0

            def poll(self):
                return 0

            def wait(self, timeout=None):
                return 0

            def kill(self):
                raise AssertionError("an ended process was killed")
        folder = tempfile.mkdtemp(dir=self.temp)
        with mock.patch.object(smoke, "WINDOWS", True), mock.patch.object(smoke, "PLATFORM", "win32"), \
                mock.patch.object(smoke.subprocess, "CREATE_NEW_PROCESS_GROUP", 0x200, create=True), \
                mock.patch.object(smoke.subprocess, "Popen", lambda argv, **options: Ended()), \
                mock.patch.object(smoke, "WindowsJob", lambda process: job):
            program = smoke.Program(["C:\\a\\CampertronConsole.exe", "--web"], {}, folder)
        return program, folder

    def finish(self, program, folder, failure=None):
        out = io.StringIO()
        with self.timed(), mock.patch.object(smoke, "WINDOWS", True), contextlib.redirect_stdout(out):
            result = smoke.finish_native(program, folder, None, [folder], failure, 5.0)
        self.output += out.getvalue()
        return result

    def test_after_a_clean_stop_an_empty_job_passes_and_the_cleanup_forces_nothing(self):
        job = FakeJob(self.clock, [process(4242, end=999.0, image="C:\\apps\\CampertronConsole.exe")])
        program, folder = self.windows_program(job)
        out = io.StringIO()
        with self.timed(), mock.patch.object(smoke, "WINDOWS", True), contextlib.redirect_stdout(out):
            self.assertFalse(program.remaining_after_stop([folder]))
        self.output = out.getvalue()
        self.assertIsNone(self.finish(program, folder))
        self.assertEqual((job.terminated, self.clock.sleeps), (0, []))
        self.assertTrue(job.closed)
        self.assertEqual(self.output.count("job object after the web UI ended: empty"), 1)
        self.assertEqual(os.listdir(self.temp), [])

    def test_a_process_that_stays_is_named_then_stopped_by_force_and_the_stop_is_checked(self):
        job = FakeJob(self.clock, [process(4242, end=999.0, image="C:\\apps\\CampertronConsole.exe"), process(4243, end=None)])
        program, folder = self.windows_program(job)
        out = io.StringIO()
        with self.timed(), mock.patch.object(smoke, "WINDOWS", True), contextlib.redirect_stdout(out):
            self.assertTrue(program.remaining_after_stop([folder]))
            self.assertTrue(program.remaining_after_stop([folder]))  # a job that did not empty in time stays a failure
        self.output = out.getvalue()
        failure = self.finish(program, folder, smoke.Failed("a process of the web UI remained after it stopped"))
        self.assertIn("a process of the web UI remained; it was stopped by force", str(failure))
        self.assertNotIn("could not be stopped", str(failure))
        self.assertEqual(job.terminated, 1)
        named = [i for i, e in enumerate(job.events) if e == "describe 4243"]
        self.assertTrue(named and named[0] < job.events.index("terminate"), job.events)
        self.assertTrue(any(e == "active 0" for e in job.events[job.events.index("terminate"):]), job.events)
        self.assertIn("job object after the stop by force: 1 of 2 processes still running", self.output)
        self.assertIn("job object after the stop by force: empty after 0.200 s", self.output)
        self.assertTrue(job.closed)
        self.assertEqual(os.listdir(self.temp), [])

    def test_a_job_that_empties_too_late_still_fails_and_is_still_stopped_by_force(self):
        job = FakeJob(self.clock, [process(4243, end=1000.0 + smoke.JOB_SETTLE_TIMEOUT + 0.5)])
        program, folder = self.windows_program(job)
        out = io.StringIO()
        with self.timed(), mock.patch.object(smoke, "WINDOWS", True), contextlib.redirect_stdout(out):
            self.assertTrue(program.remaining_after_stop([folder]))
        self.output = out.getvalue()
        self.clock.now += 1.0  # it ends by itself before the cleanup asks: the deadline was missed all the same
        failure = self.finish(program, folder, smoke.Failed("a process of the web UI remained after it stopped"))
        self.assertIn("a process of the web UI remained; it was stopped by force", str(failure))
        self.assertEqual(job.terminated, 1)
        self.assertTrue(job.closed)

    def test_a_process_that_survives_the_stop_by_force_is_named_and_fails_the_cleanup(self):
        job = FakeJob(self.clock, [process(4243, end=None, unkillable=True)])
        program, folder = self.windows_program(job)
        self.output = ""
        failure = self.finish(program, folder)
        self.assertIn("a process of the web UI remained; it was stopped by force", str(failure))
        self.assertIn("a process of the web UI could not be stopped", str(failure))
        self.assertEqual(job.terminated, 1)
        self.assertIn("job object after the stop by force: 1 process still running after 2.000 s", self.output)
        self.assertEqual(self.output.count("process 4243, C:\\Windows\\System32\\conhost.exe"), 4)
        self.assertTrue(job.closed)

    def test_a_job_that_cant_be_read_fails_and_its_processes_are_still_ended(self):
        job = FakeJob(self.clock, [process(4243, end=None)], fail_at=1)
        program, folder = self.windows_program(job)
        self.output = ""
        failure = self.finish(program, folder)
        self.assertIn("stopping the web UI failed (the smoke test can't read its job object (error 6))", str(failure))
        self.assertEqual(job.terminated, 1)
        self.assertTrue(job.closed)
        self.assertEqual(os.listdir(self.temp), [])

    def test_unix_asks_its_process_group_once_and_never_waits(self):
        for job in (None, FakeJob(self.clock, [process(4243, end=None)])):
            with self.subTest(job=job is not None):
                program = smoke.Program.__new__(smoke.Program)
                program.process, program.job, program.settled = mock.Mock(pid=4242), job, None
                with self.timed(), mock.patch.object(smoke.os, "killpg", side_effect=ProcessLookupError) as killpg:
                    self.assertFalse(program.remaining_after_stop())
                    self.assertFalse(program.remaining_after_force())
                self.assertEqual(killpg.call_args_list, [mock.call(4242, 0), mock.call(4242, 0)])
                self.assertEqual(self.clock.sleeps, [])
                if job is not None:
                    self.assertEqual(job.asked, 0)

    # ---- the smoke test as a whole: a clean stop alone never passes

    def native_with_job(self, job):
        """The whole native smoke test against the fake web mode, its stop judged as on Windows by the fake job."""
        real = smoke.Program.remaining_after_stop

        def as_on_windows(program, paths=()):
            program.job = job
            with self.timed(), mock.patch.object(smoke, "WINDOWS", True):
                return real(program, paths)
        with mock.patch.object(smoke.Program, "remaining_after_stop", as_on_windows):
            return self.native()

    def test_a_clean_stop_with_exit_code_0_fails_while_a_process_of_its_job_stays(self):
        job = FakeJob(self.clock, [process(4243, end=None)])
        self.assertEqual(self.native_with_job(job), smoke.EXIT_FAILED, self.output)
        self.assertIn("a process of the web UI remained after it stopped", self.output)
        self.assertIn("process 4243, C:\\Windows\\System32\\conhost.exe", self.output)
        self.assertNotIn("stop: ok", self.output)
        self.assertNotIn("stopped with exit code", self.output)
        self.assertNotIn("did not end with exactly one more line", self.output)
        self.assertCleanedUp()

    def test_a_clean_stop_passes_once_its_job_empties_within_the_bound(self):
        job = FakeJob(self.clock, [process(4243, end=1000.39)])
        self.assertEqual(self.native_with_job(job), smoke.EXIT_PASSED, self.output)
        self.assertIn("job object after the web UI ended: empty after 0.400 s", self.output)
        self.assertIn("stop: ok", self.output)
        self.assertCleanedUp()


class ContainerBase(Base):
    def setUp(self):
        super().setUp()
        self.bin = os.path.join(self.root, "bin")
        self.docker_state = os.path.join(self.root, "docker")
        os.makedirs(self.bin)
        os.makedirs(self.docker_state)
        write_executable(os.path.join(self.bin, "docker"), FAKE_DOCKER)
        self.env.update(PATH=self.bin + os.pathsep + os.environ["PATH"], FAKE_DOCKER_STATE=self.docker_state, FAKE_APP=self.app)

    def container(self, faults="", docker_faults="", image="campertron-smoke:local", **options):
        return self.run_smoke("container", "--image", image, "--version", VERSION, "--icon", ICON, faults=faults,
                              env={"FAKE_DOCKER": docker_faults}, **options)

    def calls(self):
        with open(os.path.join(self.docker_state, "calls.jsonl")) as log:
            return [json.loads(line) for line in log]

    def assertContainerCleanedUp(self):
        self.assertEqual([f for f in os.listdir(self.docker_state) if f.endswith(".json")], [], "a container remained")
        self.assertEqual(os.listdir(self.temp), [], "the smoke test left a temporary folder")
        self.assertNotIn(CODE, self.output)
        for call in self.calls():
            self.assertNotIn(call[0], ("push", "pull", "login", "logout", "tag", "rmi", "commit", "save", "load", "build", "buildx", "system", "network", "volume"), call)
            if call[0] == "image":
                self.assertEqual(call[:2], ["image", "inspect"], call)
            if call[0] in ("rm", "stop", "exec", "logs", "port"):
                self.assertTrue(call[-1].startswith("campertron-web-smoke-") or call[1].startswith("campertron-web-smoke-"), call)


class Container(ContainerBase):
    def test_a_good_container_passes(self):
        code = self.container()
        self.assertEqual(code, smoke.EXIT_PASSED, self.output)
        run = next(c for c in self.calls() if c[0] == "run" and "--detach" in c)
        self.assertEqual(run[run.index("--pull") + 1], "never")
        self.assertEqual(run[run.index("--publish") + 1], "127.0.0.1::8790")
        self.assertEqual(run[-2:], ["campertron-smoke:local", "--web"])
        mounts = [run[i + 1] for i, a in enumerate(run) if a == "--mount"]
        self.assertEqual([m.split(",")[2] for m in mounts], ["target=/config", "target=/cache"])
        for mount in mounts:
            self.assertTrue(mount.split(",")[1].startswith("source=" + self.temp), mount)
        cleanup = next(c for c in self.calls() if c[0] == "run" and "--rm" in c)
        self.assertEqual(cleanup[cleanup.index("--network") + 1], "none")
        self.assertIn(["stop", "--time", "5", run[run.index("--name") + 1]], self.calls())
        self.assertTrue(any(c[0] == "rm" for c in self.calls()))
        self.assertContainerCleanedUp()

    def test_an_image_that_is_not_local_is_refused_and_never_pulled(self):
        code = self.container(image="campertron-other:local")
        self.assertEqual(code, smoke.EXIT_REFUSED, self.output)
        self.assertEqual([c[0] for c in self.calls()], ["image"])

    def test_a_port_published_on_every_interface_fails(self):
        code = self.container(docker_faults="publish-all")
        self.assertEqual(code, smoke.EXIT_FAILED, self.output)
        self.assertIn("published beyond this computer's loopback address", self.output)
        self.assertContainerCleanedUp()

    def test_a_health_check_that_fails_in_the_container_fails(self):
        code = self.container(docker_faults="health-broken")
        self.assertEqual(code, smoke.EXIT_FAILED, self.output)
        self.assertIn("--healthcheck in the container did not succeed", self.output)
        self.assertContainerCleanedUp()

    def test_a_missing_favicon_in_the_container_fails(self):
        code = self.container("no-favicon")
        self.assertEqual(code, smoke.EXIT_FAILED, self.output)
        self.assertIn("GET /favicon.ico did not answer 200", self.output)
        self.assertContainerCleanedUp()

    def test_a_container_that_does_not_stop_cleanly_fails(self):
        code = self.container("ignore-term", stop_timeout="2")
        self.assertEqual(code, smoke.EXIT_FAILED, self.output)
        self.assertIn("did not stop with exit code 0", self.output)
        self.assertContainerCleanedUp()

    def test_logging_in_the_container_fails(self):
        code = self.container("aspnet-log")
        self.assertEqual(code, smoke.EXIT_FAILED, self.output)
        self.assertIn("ASP.NET Core wrote to the console", self.output)
        self.assertContainerCleanedUp()


class ContainerBeam(ContainerBase):
    """A container's Beam receive (v0.6.1, D188), which container mode always runs after web mode's own checks: against the
    fake web UI's Beam steps and the stub docker's two containers."""

    BEAM_LINES = ("image: ok", "Beam start: ok", "Beam receive form: ok", "Beam receiver: ok", "Beam transfer: ok", "Beam stop: ok", "Beam end: ok")

    def beam_code(self):
        with open(os.path.join(self.state, "beam-code")) as file:
            return file.read()

    def assertNothingSecretShown(self):
        self.assertNotIn(CODE, self.output)
        if os.path.exists(os.path.join(self.state, "beam-code")):
            self.assertNotIn(self.beam_code(), self.output)
        self.assertNotRegex(self.output, smoke.PAIRING_CODE)
        self.assertNotRegex(self.output, r"smoke[0-9a-f]{16}|tok[0-9a-f]{24}|campertron-session-fake=|__RequestVerificationToken")

    def beam_fails(self, text, faults="", docker_faults="", **options):
        code = self.container(faults, docker_faults, **options)
        self.assertEqual(code, smoke.EXIT_FAILED, self.output)
        self.assertIn(text, self.output)
        self.assertNotIn("web-smoke: passed", self.output)
        self.assertContainerCleanedUp()
        self.assertNothingSecretShown()

    def test_a_good_container_receives_by_beam_through_its_published_port(self):
        code = self.container()
        self.assertEqual(code, smoke.EXIT_PASSED, self.output)
        for line in self.BEAM_LINES:
            self.assertEqual(self.output.count("web-smoke: " + line), 1, line)
        self.assertLess(self.output.index("web-smoke: stop: ok (docker stop"), self.output.index("web-smoke: image: ok"))
        self.assertTrue(self.output.rstrip().endswith("web-smoke: passed"))
        runs = [c for c in self.calls() if c[0] == "run" and "--detach" in c]
        self.assertEqual(len(runs), 3, runs)
        receiver, sender = runs[1], runs[2]
        self.assertEqual([receiver[i + 1] for i, a in enumerate(receiver) if a == "--publish"], ["127.0.0.1::8790", "127.0.0.1::8791"])
        self.assertNotIn("--network", receiver)
        self.assertEqual(receiver[-2:], ["campertron-smoke:local", "--web"])
        self.assertNotIn("--publish", sender)
        self.assertEqual(sender[sender.index("--network") + 1], "host")
        self.assertEqual(sender[sender.index("campertron-smoke:local") + 1:-1], ["--web", "--listen", "127.0.0.1", "--port"])
        for run in runs:
            self.assertEqual(run[run.index("--pull") + 1], "never")
            self.assertNotIn("--env", run)
            self.assertNotIn("-e", run)
            self.assertNotIn("--privileged", run)
            for mount in (run[i + 1] for i, a in enumerate(run) if a == "--mount"):
                self.assertTrue(mount.split(",")[1].startswith("source=" + self.temp), mount)
        cleanups = [c for c in self.calls() if c[0] == "run" and "--rm" in c]
        self.assertEqual(len(cleanups), 3, cleanups)
        for cleanup in cleanups:
            self.assertEqual(cleanup[cleanup.index("--network") + 1], "none")
        self.assertEqual(len([c for c in self.calls() if c[0] == "stop"]), 3)
        self.assertContainerCleanedUp()
        self.assertNothingSecretShown()

    def test_no_option_leaves_the_beam_receive_out(self):
        for option in ("--no-beam", "--skip-beam", "--web-only", "--beam=0"):
            with self.subTest(option=option):
                code = self.run_smoke("container", "--image", "campertron-smoke:local", "--version", VERSION, "--icon", ICON, option)
                self.assertEqual(code, smoke.EXIT_REFUSED, self.output)
        with open(os.path.join(HERE, "web-smoke.py"), encoding="utf-8") as file:
            source = file.read()
        body = source[source.index("def container(args):"):source.index("# ---- a container's Beam receive (v0.6.1, decision D188) ----\n\nclass Visitor")]
        self.assertRegex(body, r"\n    if failure is not None:\n        raise failure\n(    #[^\n]*\n)*    container_beam\(args\)\n    say\(\"passed\"\)\n")
        self.assertNotIn("environ", source[source.index("def container_beam(args):"):source.index("def main(")])

    def test_an_image_that_does_not_expose_the_beam_port_fails(self):
        self.beam_fails("the image does not expose exactly 8790/tcp and 8791/tcp", docker_faults="no-beam-expose")

    def test_an_image_that_exposes_another_port_fails(self):
        self.beam_fails("the image does not expose exactly 8790/tcp and 8791/tcp", docker_faults="extra-expose")

    def test_an_image_with_another_user_or_entrypoint_fails(self):
        self.beam_fails("the image's user changed", docker_faults="other-user")
        self.beam_fails("the image's entrypoint changed", docker_faults="other-entrypoint")

    def test_a_beam_port_published_beyond_loopback_fails(self):
        self.beam_fails("port 8791 is published beyond this computer's loopback address", docker_faults="beam-publish-all")

    def test_another_published_port_fails(self):
        self.beam_fails("publishes other ports than its two", docker_faults="extra-publish")

    def test_a_receive_form_with_the_native_choices_fails(self):
        self.beam_fails("the container's receive", faults="beam-native-form")

    def test_a_sender_that_does_not_ask_where_the_receiver_is_fails(self):
        self.beam_fails("the sender does not ask where the receiving Campertron is", faults="beam-no-destination")

    def test_a_container_sender_that_offers_this_computer_fails(self):
        self.beam_fails("the container's sender offers This computer", faults="beam-this-offered")

    def test_an_internal_address_offered_by_itself_fails(self):
        self.beam_fails("does not start with an empty address and the host port 8791", faults="beam-internal-address")

    def test_another_port_to_start_with_fails(self):
        self.beam_fails("does not start with an empty address and the host port 8791", faults="beam-other-default")

    def test_a_receiver_that_shows_its_bound_endpoint_fails(self):
        self.beam_fails("the receiver does not show the advertised address and host port", faults="beam-shows-bound")

    def test_a_receiver_that_copies_its_bound_endpoint_fails(self):
        self.beam_fails("Copy does not copy the advertised address and host port", faults="beam-copies-bound")

    def test_a_receiver_that_shows_a_wildcard_fails(self):
        self.beam_fails("the listening receiver shows what it must not", faults="beam-shows-wildcard")

    def test_a_receiver_without_its_time_limit_fails(self):
        self.beam_fails("does not say that it stops by itself after 10 minutes", faults="beam-no-time-limit")

    def test_a_receiver_that_does_not_listen_in_the_container_fails(self):
        self.beam_fails("the receiver does not listen on port 8791 inside the container", faults="beam-no-listener")
        self.beam_fails("the receiver does not listen on port 8791 inside the container", docker_faults="beam-binds-one-address")

    def test_a_listener_that_stays_after_the_transfer_fails(self):
        self.beam_fails("the Beam port still listens after the one transfer", faults="beam-listens-on")

    def test_a_second_transfer_that_is_delivered_fails(self):
        self.beam_fails("a second transfer was delivered to a receiver that takes one", faults="beam-two-transfers")

    def test_a_pairing_code_shown_after_its_use_fails(self):
        self.beam_fails("the pairing code is still shown after it was used", faults="beam-keeps-code")

    def test_a_delivery_that_writes_before_a_confirmation_fails(self):
        self.beam_fails("a delivery wrote to the receiver's settings folder before any confirmation", faults="beam-early-write")

    def test_a_listener_that_survives_the_stop_fails(self):
        self.beam_fails("the Beam port still listens after Stop the receiver", faults="beam-survives-stop")

    def test_a_receiver_that_opens_a_connection_or_sends_a_datagram_fails(self):
        for fault in ("opened-connection", "sent-datagram", "sent-datagram6"):
            with self.subTest(fault=fault):
                self.beam_fails("opened a connection or sent a datagram of its own", docker_faults=fault)

    def test_a_pairing_code_in_the_console_output_fails_and_is_never_shown(self):
        self.beam_fails("did not end with exactly one more line", faults="beam-logs-code")
        self.assertIn("  Beam: [setup code removed]", self.output)

    def test_a_transferred_value_in_the_console_output_fails_and_is_never_shown(self):
        self.beam_fails("did not end with exactly one more line", faults="beam-logs-marker")
        self.assertIn("  Beam: General.yaml,[removed]", self.output)

    def test_a_web_ui_that_does_not_stop_after_the_beam_receive_fails_and_is_removed(self):
        self.beam_fails("did not stop with exit code 0", faults="ignore-term", stop_timeout="2")

    def test_the_beam_receive_asks_no_other_computer(self):
        seen = []
        real = socket.socket.connect

        def connect(sock, address):
            seen.append(address[0])
            return real(sock, address)
        with mock.patch.object(socket.socket, "connect", connect):
            self.assertEqual(self.container(), smoke.EXIT_PASSED, self.output)
        self.assertTrue(seen)
        self.assertEqual(set(seen), {"127.0.0.1"})

    def test_what_is_shown_never_holds_a_secret(self):
        smoke.SECRETS[:] = []
        for value in ("ABCD-EFGH-2345", "pass word of the run", "cookie=value", "smoke0123456789abcdef"):
            smoke.secret(value)
        shown = smoke.redact("code ABCD-EFGH-2345 and WXYZ-2345-6789, pass word of the run; cookie=value; smoke0123456789abcdef.yaml")
        self.assertEqual(shown, "code [setup code removed] and [setup code removed], [removed]; [removed]; [removed].yaml")
        self.assertEqual(smoke.main(["container"], signals=False), smoke.EXIT_REFUSED)
        self.assertEqual(smoke.SECRETS, [], "a run starts without the last run's secrets")


if __name__ == "__main__":
    if sys.argv[1:2] == ["--write-fake-app"]:
        print(write_fake_release(sys.argv[2]))
        sys.exit(0)
    if sys.argv[1:2] == ["--write-fake-docker"]:
        os.makedirs(sys.argv[2], exist_ok=True)
        write_executable(os.path.join(sys.argv[2], "docker"), FAKE_DOCKER)
        print(os.path.join(sys.argv[2], "docker"))
        sys.exit(0)
    if not sys.platform.startswith("linux"):
        print("test-web-smoke.py runs on Linux only")
        sys.exit(1)
    unittest.main(verbosity=2)
