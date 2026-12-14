using System.Globalization;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace CampertronLibrary.function.WebAccess
{
    // one address of this computer that a hosted web UI may listen on, with the name of the network connection that has it
    internal sealed record WebLocalAddress(IPAddress Address, string InterfaceName)
    {
        // as the desktop GUI's list shows it: the address, then its connection's name
        public override string ToString() => Address + " (" + InterfaceName + ")";
    }

    // What the system says of one of its network connections (an interface): its name, whether it is up, whether it is the
    // loopback connection, and its unicast addresses. Read by WebAddresses.Interfaces, or given by a test
    internal sealed record WebInterfaceFacts(string Name, bool IsUp, bool IsLoopback, IReadOnlyList<IPAddress> Addresses);

    // Where a hosted web UI may listen (v0.7.0's PR D, D198; D195 M4; ER-54): host-neutral, the web UI's own and not Beam's (D144:
    // not Beam; ER-49 keeps Beam's network layer to Beam, which has rules of its own for its own reasons). Nothing here listens,
    // sends, resolves a name or saves anything; the list is read when it is asked for, from the system's own description of its
    // network connections (.NET's NetworkInterface, on every platform), and never kept.
    //  - Usable: one unicast address of one family, never every address at once (0.0.0.0, ::), a multicast, broadcast or reserved
    //    one, a link-local one (169.254.0.0/16, fe80::/10: it needs a zone, which a browser's address can't carry), a zoned one, an
    //    IPv4 address written as IPv6 (mapped or compatible) or a deprecated site-local IPv6 one.
    //  - The local network's: usable and not loopback (loopback is "this computer only", where no address is chosen).
    //  - This computer's: a loopback address always (127.0.0.0/8, ::1); else an address one of its connections that are up has now.
    //    Checked before the bind, so an address the computer no longer has is said in fixed words, never the socket's error.
    internal static class WebAddresses
    {
        // the system's network connections, as it describes them now (empty where it can't tell)
        internal static IReadOnlyList<WebInterfaceFacts> Interfaces()
        {
            var Found = new List<WebInterfaceFacts>();
            NetworkInterface[] All;
            try
            {
                All = NetworkInterface.GetAllNetworkInterfaces();
            }
            catch (NetworkInformationException)
            {
                return Found;
            }
            foreach (NetworkInterface Interface in All)
            {
                try
                {
                    Found.Add(new WebInterfaceFacts(Interface.Name, Interface.OperationalStatus == OperationalStatus.Up,
                        Interface.NetworkInterfaceType == NetworkInterfaceType.Loopback,
                        Interface.GetIPProperties().UnicastAddresses.Select(U => U.Address).ToList()));
                }
                catch (NetworkInformationException)
                {
                    // a connection the system can't describe is not offered
                }
            }
            return Found;
        }

        // The local network's addresses of this computer: those of its connections that are up, other than loopback, each usable
        // and listed once, with its connection's name; IPv4 before IPv6, otherwise in the system's order
        internal static IReadOnlyList<WebLocalAddress> LocalNetwork() => LocalNetwork(Interfaces());

        internal static IReadOnlyList<WebLocalAddress> LocalNetwork(IEnumerable<WebInterfaceFacts> Interfaces)
        {
            var Found = new List<WebLocalAddress>();
            foreach (WebInterfaceFacts Interface in Interfaces)
            {
                if (!Interface.IsUp || Interface.IsLoopback)
                {
                    continue;
                }
                foreach (IPAddress Given in Interface.Addresses)
                {
                    IPAddress Address = WithoutScope(Given);
                    if (IsLocalNetwork(Address) && !Found.Any(F => F.Address.Equals(Address)))
                    {
                        Found.Add(new WebLocalAddress(Address, Interface.Name));
                    }
                }
            }
            return Found.Where(F => F.Address.AddressFamily == AddressFamily.InterNetwork).Concat(Found.Where(F => F.Address.AddressFamily == AddressFamily.InterNetworkV6)).ToList();
        }

        // Whether this computer has the address now: a usable loopback address always; else a usable address of one of its
        // connections that are up
        internal static bool IsThisComputers(IPAddress Address) => IsThisComputers(Address, Interfaces);

        internal static bool IsThisComputers(IPAddress Address, Func<IEnumerable<WebInterfaceFacts>> Interfaces)
        {
            if (!IsUsable(Address))
            {
                return false;
            }
            if (IPAddress.IsLoopback(Address))
            {
                return true;
            }
            return Interfaces().Any(I => I.IsUp && I.Addresses.Any(A => WithoutScope(A).Equals(Address)));
        }

        // usable, and not loopback
        internal static bool IsLocalNetwork(IPAddress Address) => IsUsable(Address) && !IPAddress.IsLoopback(Address);

        // one unicast address of one family that a browser's address can name (see the class)
        internal static bool IsUsable(IPAddress Address)
        {
            byte[] B = Address.GetAddressBytes();
            if (Address.AddressFamily == AddressFamily.InterNetwork)
            {
                // 0.0.0.0/8 (0.0.0.0 every address), 224.0.0.0/4 multicast, 240.0.0.0/4 reserved with 255.255.255.255 broadcast,
                // 169.254.0.0/16 link-local
                return B[0] != 0 && B[0] < 224 && !(B[0] == 169 && B[1] == 254);
            }
            if (Address.AddressFamily != AddressFamily.InterNetworkV6)
            {
                return false;
            }
            if (Address.ScopeId != 0 || Address.IsIPv6Multicast || Address.IsIPv6LinkLocal || Address.IsIPv6SiteLocal || Address.IsIPv4MappedToIPv6)
            {
                return false;
            }
            // the first 96 bits zero: :: (every address), the IPv4-compatible block and ::1, which alone of them is usable
            // (this computer's loopback address)
            bool LeadingZero = true;
            for (int i = 0; i < 12; i++)
            {
                LeadingZero &= B[i] == 0;
            }
            return !LeadingZero || Address.Equals(IPAddress.IPv6Loopback);
        }

        // where a browser opens a web UI that listens at this address and port: http://address:port/, an IPv6 address in brackets
        // (never a name, a token, a code or a path)
        internal static Uri BrowserAddress(IPEndPoint Bound)
        {
            IPAddress Address = WithoutScope(Bound.Address);
            string Host = Address.AddressFamily == AddressFamily.InterNetworkV6 ? "[" + Address + "]" : Address.ToString();
            return new Uri("http://" + Host + ":" + Bound.Port.ToString(CultureInfo.InvariantCulture) + "/");
        }

        // a global or unique-local IPv6 address without the zone a system may attach (Windows names the connection); a link-local
        // one keeps it, so it stays unusable; any other address unchanged
        private static IPAddress WithoutScope(IPAddress Address) =>
            Address.AddressFamily == AddressFamily.InterNetworkV6 && !Address.IsIPv6LinkLocal && Address.ScopeId != 0 ? new IPAddress(Address.GetAddressBytes()) : Address;
    }
}
