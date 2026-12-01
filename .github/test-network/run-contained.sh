#!/usr/bin/env bash
# Runs a command contained (TD-75, docs/ai-context/history/validation/eu_v0.4.0.md §EU): in new user, network, mount and PID
# namespaces, unprivileged, where nothing beyond loopback can be reached and every attempt to is recorded:
# - loopback (127.0.0.1, ::1) is up for the tests' own endpoints;
# - a dummy interface (ctn0) carries the only default routes, IPv4 and IPv6: it drops every packet, so an attempt beyond
#   loopback leaves nothing behind, but it is made (a browser that believes it is offline holds some attempts back) and seen;
# - nftables records each attempted destination beyond loopback (address, protocol, port), every DNS packet (port 53, any
#   address: /etc/resolv.conf's loopback resolver included) and the loopback TCP ports connected to (the endpoint inventory);
# - /run is a new, empty tmpfs: the host's daemons (systemd-resolved, through which the name service would resolve a name on
#   the network; D-Bus; Avahi; Docker) are not reachable through their UNIX sockets, so a lookup reaches the DNS resolver,
#   which asks /etc/resolv.conf's address inside the namespace, where it is recorded;
# - no proxy (HTTP_PROXY, HTTPS_PROXY, ALL_PROXY, NO_PROXY, auto_proxy and their lowercase forms are unset), .NET's telemetry
#   and Avalonia's build telemetry off (DOTNET_CLI_TELEMETRY_OPTOUT=1, AVALONIA_TELEMETRY_OPTOUT=1: a build of the GUI project
#   otherwise looks up Avalonia's service and leaves its collector running, TD-76), and CAMPERTRON_TEST_CONTAINED=1, which the
#   web suite's ContainmentTests check;
# - the command runs as the invoking user's own uid and gid (a run as uid 0 would skip the tests of file permissions);
# - when it ends, a process still running in the namespace or a socket still listening is recorded, and the PID namespace's
#   end stops every process that was contained.
# Nothing is installed: util-linux's unshare, iproute2 and nftables, as they are. The package restore, a vulnerability scan
# and any other tooling that needs the network run outside, before; the runtime suites run inside, --no-restore.
#
# Usage: run-contained.sh [--evidence DIR] [--self-test] [--] COMMAND [ARGUMENT...]
# Exit: the command's own exit code when nothing beyond loopback was attempted and nothing was left; 3 when an attempt was
# recorded or something was left running or listening; 4 when the containment could not be made (nothing was run). With
# --self-test: 0 when each of its probes (a public IPv4, a LAN and a public IPv6 address, a DNS lookup, whichever resolver it
# asked) was recorded, what it left behind (a process and, with Python, a listener) was found, and inside it the boundary held:
# loopback answered on 127.0.0.1 (and on ::1 where the kernel has IPv6), the default routes led only into the dummy, no proxy
# variable was set, /run was masked and both telemetry opt-outs were set; else 5.
set -u

Evidence=""
SelfTest=0
while [ $# -gt 0 ]; do
    case "$1" in
        --evidence) Evidence=$2; shift 2 ;;
        --self-test) SelfTest=1; shift ;;
        --) shift; break ;;
        *) break ;;
    esac
done
if [ $SelfTest -eq 0 ] && [ $# -eq 0 ]; then
    echo "run-contained.sh: no command to run" >&2
    exit 4
fi
for Tool in unshare ip nft; do
    if ! command -v "$Tool" > /dev/null 2>&1; then
        echo "run-contained.sh: $Tool is missing, so the containment cannot be made; nothing was run" >&2
        exit 4
    fi
done
if [ -z "$Evidence" ]; then
    Evidence=$(mktemp -d "${TMPDIR:-/tmp}/campertron-contained-XXXXXXXX")
fi
mkdir -p "$Evidence"
Uid=$(id -u)
Gid=$(id -g)

# the self-test: what the containment must see (a public IPv4 and IPv6 address, a LAN address, a DNS lookup), each attempt
# bounded and dropped; it is judged when the run ends (below)
if [ $SelfTest -eq 1 ]; then
    set -- bash -c '
        # the boundary as the command sees it, one line each, judged below
        {
            for Address in 127.0.0.1 ::1; do
                if [ "$Address" = ::1 ] && [ ! -e /proc/net/if_inet6 ]; then echo "loopback $Address: no IPv6 in this kernel"; continue; fi
                if timeout 5 python3 -I -c "import socket, sys
f = socket.AF_INET6 if \":\" in sys.argv[1] else socket.AF_INET
s = socket.socket(f); s.bind((sys.argv[1], 0)); s.listen()
c = socket.socket(f); c.connect(s.getsockname()[:2]); a, _ = s.accept(); a.sendall(b\"ok\")
sys.exit(0 if c.recv(2) == b\"ok\" else 1)" "$Address" 2> /dev/null; then echo "loopback $Address: ok"; else echo "loopback $Address: FAILED"; fi
            done
            echo "default routes: $( { ip route show default; ip -6 route show default; } | awk "{ for (i = 1; i < NF; i++) if (\$i == \"dev\") print \$(i + 1) }" | sort -u | tr "\n" " ")"
            echo "proxy variables: $(env | grep -ciE "^(http|https|all|no|auto)_proxy=")"
            [ -e /run/systemd ] || [ -e /run/dbus ] && echo "/run: NOT masked" || echo "/run: masked"
            echo "telemetry opt-outs: DOTNET_CLI_TELEMETRY_OPTOUT=${DOTNET_CLI_TELEMETRY_OPTOUT:-unset} AVALONIA_TELEMETRY_OPTOUT=${AVALONIA_TELEMETRY_OPTOUT:-unset}"
            echo "name service: $(readlink -f /etc/resolv.conf 2> /dev/null): $( (awk "\$1 == \"nameserver\" { printf \"%s \", \$2 }" /etc/resolv.conf || echo "unreadable") 2> /dev/null)"
        } > "$CAMPERTRON_SELF_TEST_RECORD"
        timeout 2 bash -c "echo > /dev/tcp/192.0.2.1/443" 2> /dev/null
        timeout 2 bash -c "echo > /dev/tcp/2001:db8::7/443" 2> /dev/null
        timeout 2 bash -c "echo > /dev/tcp/192.168.77.7/80" 2> /dev/null
        timeout 2 getent hosts campertron-self-test.invalid > /dev/null
        # and something left behind: a process, and (with Python) a socket that listens
        ( sleep 600 & )
        if command -v python3 > /dev/null 2>&1; then
            ( python3 -I -c "import socket, time; s = socket.socket(); s.bind((\"127.0.0.1\", 0)); s.listen(); time.sleep(600)" & )
            sleep 1
        fi
        exit 0'
fi

export CAMPERTRON_SELF_TEST_RECORD="$Evidence/self-test.txt"
unshare --user --map-root-user --net --mount --pid --fork --mount-proc bash -s -- "$Evidence" "$Uid" "$Gid" "$@" <<'CONTAINED'
set -u
Evidence=$1; Uid=$2; Gid=$3; shift 3
fail() { echo "run-contained.sh: $1; nothing was run" >&2; exit 4; }
ip link set lo up || fail "loopback could not be brought up"
# /sys of this network namespace (the host's would still list the host's interfaces)
mount -t sysfs campertron-contained /sys 2> /dev/null
# the host's daemons are out of reach: a network namespace does not hide their UNIX sockets, and through /run the name
# service would ask the host's systemd-resolved (nss-resolve), which would ask the network; also D-Bus, Avahi, Docker. /run
# (and /var/run, its link) is a new, empty tmpfs here; the command gets a runtime folder of its own
mount -t tmpfs -o mode=755 campertron-contained /run || fail "/run could not be masked"
mkdir -p "/run/user/$Uid" && chmod 700 "/run/user/$Uid" || fail "the runtime folder could not be made"
sysctl -qw net.ipv6.conf.all.router_solicitations=0 net.ipv6.conf.default.router_solicitations=0 net.ipv6.conf.default.accept_ra=0 2> /dev/null
ip link add ctn0 type dummy || fail "the dummy interface could not be made"
ip addr add 10.255.0.2/24 dev ctn0 && ip -6 addr add fd00:255::2/64 dev ctn0 nodad && ip link set ctn0 up \
    && ip route add default via 10.255.0.1 dev ctn0 && ip -6 route add default via fd00:255::1 dev ctn0 || fail "the routes could not be made"
# the dummy's gateways are known neighbors: a route lookup towards beyond loopback makes the kernel probe nothing of its own
# (an IPv6 neighbor solicitation on the dummy), so what is recorded is only what a process sent
ip neigh add 10.255.0.1 lladdr 02:00:00:00:00:01 dev ctn0 nud permanent && ip -6 neigh add fd00:255::1 lladdr 02:00:00:00:00:01 dev ctn0 nud permanent \
    || fail "the dummy's neighbors could not be set"
nft -f - <<'NFT' || fail "nftables could not record (is nf_tables available to unprivileged namespaces?)"
table inet contained {
    set beyond4 { type ipv4_addr . inet_proto . inet_service; flags dynamic; size 65535; }
    set beyond6 { type ipv6_addr . inet_proto . inet_service; flags dynamic; size 65535; }
    set icmp4 { type ipv4_addr; flags dynamic; size 65535; }
    set icmp6 { type ipv6_addr . icmpv6_type; flags dynamic; size 65535; }
    set dns4 { type ipv4_addr . inet_proto; flags dynamic; size 65535; }
    set dns6 { type ipv6_addr . inet_proto; flags dynamic; size 65535; }
    set loop4 { type inet_service; flags dynamic; size 65535; }
    set loop6 { type inet_service; flags dynamic; size 65535; }
    chain out {
        type filter hook output priority 0; policy accept;
        meta l4proto { tcp, udp } th dport 53 ip daddr 0.0.0.0/0 update @dns4 { ip daddr . meta l4proto }
        meta l4proto { tcp, udp } th dport 53 ip6 daddr ::/0 update @dns6 { ip6 daddr . meta l4proto }
        ip daddr != 127.0.0.0/8 meta l4proto { tcp, udp } update @beyond4 { ip daddr . meta l4proto . th dport }
        ip daddr != 127.0.0.0/8 meta l4proto icmp update @icmp4 { ip daddr }
        ip6 daddr != ::1 meta l4proto { tcp, udp } update @beyond6 { ip6 daddr . meta l4proto . th dport }
        ip6 daddr != ::1 meta l4proto ipv6-icmp update @icmp6 { ip6 daddr . icmpv6 type }
        ip daddr 127.0.0.0/8 tcp flags syn / syn,ack update @loop4 { tcp dport }
        ip6 daddr ::1 tcp flags syn / syn,ack update @loop6 { tcp dport }
    }
}
NFT
{ echo "# interfaces"; ip -br addr; echo "# routes"; ip route; ip -6 route; } > "$Evidence/containment.txt"
for Name in HTTP_PROXY HTTPS_PROXY ALL_PROXY NO_PROXY http_proxy https_proxy all_proxy no_proxy auto_proxy AUTO_PROXY; do unset "$Name"; done
export DOTNET_CLI_TELEMETRY_OPTOUT=1 AVALONIA_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 CAMPERTRON_TEST_CONTAINED=1 XDG_RUNTIME_DIR="/run/user/$Uid"
unset DBUS_SESSION_BUS_ADDRESS DBUS_SYSTEM_BUS_ADDRESS
# a build inside leaves no server of its own behind (MSBuild's nodes, its server, the compiler's): they would outlive the command
export MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0 UseSharedCompilation=false
unshare --user --map-user="$Uid" --map-group="$Gid" "$@"
Code=$?
# what is left of the command: its processes (this shell is PID 1) and the sockets that still listen
ps -eo pid=,comm= > "$Evidence/processes.txt"
awk '$1 != 1 && $2 != "ps"' "$Evidence/processes.txt" > "$Evidence/left-processes.txt"
ss -H -tlnu > "$Evidence/left-listeners.txt" 2>&1
nft list table inet contained > "$Evidence/nft.txt"
Beyond=$(awk '/set (beyond4|beyond6|icmp4|dns4|dns6) /,/}/' "$Evidence/nft.txt" | grep -c "elements")
# IPv6: an ICMPv6 message other than the kernel's own router solicitation or listener report (types 133, 143) counts
Icmp6=$(awk '/set icmp6 /,/}/' "$Evidence/nft.txt" | grep "elements" | grep -vE "^\s*elements = \{( *[0-9a-f:]+ \. (nd-router-solicit|mld2-listener-report),?)+ *\}" | wc -l)
Left=$(grep -c . "$Evidence/left-processes.txt"); Listening=$(grep -c . "$Evidence/left-listeners.txt")
{
    echo "command exit code: $Code"
    echo "attempts beyond loopback or DNS recorded: $((Beyond + Icmp6)) set(s) with elements (nft.txt)"
    echo "processes left running: $Left (left-processes.txt)"
    echo "sockets left listening: $Listening (left-listeners.txt)"
    echo "loopback TCP ports connected to: $(awk '/set loop4 /,/}/' "$Evidence/nft.txt" | tr -cd ',' | wc -c) or more (nft.txt, loop4 and loop6)"
} > "$Evidence/summary.txt"
if [ $((Beyond + Icmp6 + Left + Listening)) -gt 0 ]; then
    cat "$Evidence/summary.txt" >&2
    exit 3
fi
exit $Code
CONTAINED
Code=$?
echo "run-contained.sh: evidence in $Evidence" >&2
# the self-test judges itself: each probe it made must be in the record
if [ $SelfTest -eq 1 ]; then
    Missed=""
    for Expected in "192.0.2.1 . tcp . 443" "192.168.77.7 . tcp . 80" "2001:db8::7 . tcp . 443"; do
        grep -qF "$Expected" "$Evidence/nft.txt" 2> /dev/null || Missed="$Missed [$Expected]"
    done
    # the lookup's DNS packet, to whichever resolver it asked (/etc/resolv.conf's, or glibc's 127.0.0.1 where /run masked it)
    awk '/set (dns4|dns6) /,/}/' "$Evidence/nft.txt" 2> /dev/null | grep -q "elements" || Missed="$Missed [a DNS packet]"
    cat "$Evidence/self-test.txt" >&2 2> /dev/null
    for Line in "loopback 127.0.0.1: ok" "default routes: ctn0 " "proxy variables: 0" "/run: masked" \
        "telemetry opt-outs: DOTNET_CLI_TELEMETRY_OPTOUT=1 AVALONIA_TELEMETRY_OPTOUT=1"; do
        grep -qxF "$Line" "$Evidence/self-test.txt" 2> /dev/null || Missed="$Missed [$Line]"
    done
    grep -qE "^loopback ::1: (ok|no IPv6 in this kernel)$" "$Evidence/self-test.txt" 2> /dev/null || Missed="$Missed [loopback ::1]"

    grep -q "sleep" "$Evidence/left-processes.txt" 2> /dev/null || Missed="$Missed [a process left]"
    if command -v python3 > /dev/null 2>&1 && ! grep -q "LISTEN" "$Evidence/left-listeners.txt" 2> /dev/null; then
        Missed="$Missed [a listener left]"
    fi
    if [ $Code -ne 3 ] || [ -n "$Missed" ]; then
        echo "run-contained.sh: self-test FAILED (exit $Code; not recorded:${Missed:- nothing})" >&2
        exit 5
    fi
    echo "run-contained.sh: self-test passed: a public IPv4, a LAN and a public IPv6 address and a DNS lookup were each recorded and refused, what it left (a process, a listener) was found, and the boundary held (loopback, routes, no proxy, /run masked, telemetry off)" >&2
    exit 0
fi
exit $Code
