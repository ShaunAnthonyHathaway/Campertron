#!/usr/bin/env bash
# CI only (TD-75, D153): opens, for one command and no longer, what the GitHub-hosted Linux runner's AppArmor otherwise forbids,
# an unprivileged user namespace, which .github/test-network/run-contained.sh needs; then closes it again, whatever happened.
# The runner's kernel.apparmor_restrict_unprivileged_userns is 1 (Ubuntu's default since 24.04): unshare cannot write the new
# namespace's uid_map ("Operation not permitted", CI run 451). The approved strategy (the maintainer's approval of 2026-12-01):
# on the ephemeral runner only, the sysctl is set to 0 for the containment's self-check and the contained build and tests, and
# put back. AppArmor itself stays on, its service untouched, no profile is loaded, and Chrome keeps its sandbox.
#
# 1. reads and records the starting value (unprivileged); 1 is relaxed; 0 or no such sysctl needs nothing (recorded); any
#    other value is refused;
# 2. sudo for the sysctl's two writes only (sudo -n sysctl -q -w, to 0 and back), never for the command or anything else;
# 3. verifies the value is 0 before the command starts, else the command never starts;
# 4. runs the command as the runner's own user, in a process group of its own, its SIGINT and SIGQUIT not ignored;
# 5. on every end (the command's, a failure, SIGINT, SIGTERM or SIGHUP, as GitHub sends a cancelled or timed-out step), first
#    restores the starting value and verifies it, then stops what is left of the command;
# 6. fails when the value could not be restored or verified, whatever the command's result.
# With --check-restored RECORD (a later step, if: always()): the value must equal the record's starting value; if it does
# not (the window's step was killed outright), it is restored and the step fails.
#
# Usage: ci-userns-window.sh --record FILE -- COMMAND [ARGUMENT...]
#        ci-userns-window.sh --check-restored FILE
# Exit: the command's own exit code once the value is restored and verified; 4 when the window could not be opened (the
# command did not start); 6 when the value could not be restored or verified; 128 + the signal's number after a signal.
set -euo pipefail

Key=kernel.apparmor_restrict_unprivileged_userns
Record=""
Check=""
while [ $# -gt 0 ]; do
    case "$1" in
        --record) Record=$2; shift 2 ;;
        --check-restored) Check=$2; shift 2 ;;
        --) shift; break ;;
        *) break ;;
    esac
done

say() { echo "ci-userns-window.sh: $*" >&2; }
# the current value, read unprivileged ("absent" where the kernel has no such sysctl)
current() { sysctl -n "$Key" 2> /dev/null || echo absent; }
# the one privileged command: the sysctl's write
write() { sudo -n sysctl -q -w "$Key=$1"; }

if [ "$(id -u)" -eq 0 ]; then
    say "run as root; it runs as the runner's own user and uses sudo for the sysctl only"
    exit 4
fi

# the later step's check: the value is the starting value again
if [ -n "$Check" ]; then
    if [ ! -s "$Check" ]; then
        say "no window was opened (no record): nothing to check"
        exit 0
    fi
    Original=$(sed -n 's/^starting value: //p' "$Check")
    Now=$(current)
    if [ "$Now" = "$Original" ]; then
        say "$Key is $Now, its starting value (verified)"
        exit 0
    fi
    say "$Key is $Now, not its starting value $Original: restoring it"
    if [ "$Original" = 0 ] || [ "$Original" = 1 ]; then
        write "$Original" || true
    fi
    say "$Key is now $(current)"
    exit 6
fi

if [ -z "$Record" ] || [ $# -eq 0 ]; then
    say "usage: ci-userns-window.sh --record FILE -- COMMAND [ARGUMENT...]"
    exit 4
fi

Original=$(current)
echo "starting value: $Original" > "$Record"
say "$Key starts at $Original"
case "$Original" in
    1) ;;
    0 | absent) say "unprivileged user namespaces are not restricted here: nothing to relax" ;;
    *) say "unexpected starting value '$Original'; nothing was changed or run"; exit 4 ;;
esac

Child=""
Failed=0
Restored=0
# puts the starting value back (only where it changed) and verifies it; idempotent
restore() {
    [ $Restored -eq 0 ] || return 0
    Restored=1
    if [ "$Original" = absent ]; then
        return 0
    fi
    local Now
    Now=$(current)
    if [ "$Now" != "$Original" ]; then
        write "$Original" || say "the write back to $Original failed"
        Now=$(current)
    fi
    if [ "$Now" = "$Original" ]; then
        echo "restored value: $Now (verified)" >> "$Record"
        say "$Key restored to $Now (verified)"
    else
        echo "restored value: FAILED ($Now, expected $Original)" >> "$Record"
        echo "::error title=Containment::$Key is $Now after the window, not its starting value $Original"
        Failed=1
    fi
}
# what is left of the command: its process group, asked, then made to stop
stop_child() {
    [ -n "$Child" ] || return 0
    kill -0 -- "-$Child" 2> /dev/null || return 0
    kill -TERM -- "-$Child" 2> /dev/null || true
    for _ in 1 2 3 4 5 6 7 8 9 10; do
        kill -0 -- "-$Child" 2> /dev/null || return 0
        sleep 0.5
    done
    kill -KILL -- "-$Child" 2> /dev/null || true
}
on_exit() {
    local Code=$?
    set +e
    restore
    stop_child
    if [ $Failed -ne 0 ]; then
        exit 6
    fi
    exit $Code
}
on_signal() {
    set +e
    say "received SIG$1: restoring $Key first"
    restore
    stop_child
    exit $((128 + $2))
}
trap on_exit EXIT
trap 'on_signal INT 2' INT
trap 'on_signal TERM 15' TERM
trap 'on_signal HUP 1' HUP

if [ "$Original" = 1 ]; then
    write 0 || { say "the sysctl could not be set to 0; nothing was run"; exit 4; }
    Now=$(current)
    if [ "$Now" != 0 ]; then
        say "$Key is $Now after it was set to 0; nothing was run"
        exit 4
    fi
    echo "relaxed value: 0 (verified)" >> "$Record"
    say "$Key relaxed to 0 (verified) for the contained command only"
fi

# the command, in a process group of its own (setsid), as this user, with SIGINT and SIGQUIT at their defaults (bash ignores both
# in what it starts with &, and the command's own tests and consoles would inherit that); wait is interrupted by a signal, so
# the traps run at once
( trap - INT QUIT; exec setsid "$@" ) &
Child=$!
set +e
wait "$Child"
Code=$?
set -e
exit $Code
