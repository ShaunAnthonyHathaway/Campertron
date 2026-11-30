using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace CampertronLibrary.function.Transfer.Beam.Network
{
    // Where a receiver listens (v0.4.0's phase 21b; v0.4.0-beam.md §Listening and binding): chosen at every start, never saved.
    internal enum BeamScope
    {
        // the loopback addresses only, 127.0.0.1 and ::1, each where this computer has it: the default
        ThisComputer,
        // exactly one of this computer's own addresses, chosen by the person: never every interface
        LocalNetwork
    }

    // The network's constants of Beam (policy of the implementation, not of protocol 1).
    internal static class BeamNetwork
    {
        // the recommended port: the number after the web UI's 8790 (D85). A recommendation, not a fixed or reserved port (D145);
        // IANA's registry (updated 2026-11-24) lists 8788 to 8792 as unassigned, and Campertron claims none of them.
        internal const int RecommendedPort = 8791;
        // the ports a person may choose: none needs a privilege
        internal const int LowestPort = 1024;
        internal const int HighestPort = 65535;
        // the listening sockets' backlog: one connection is served at a time and every other is refused at once, so a few
        // connections waiting for their accept are enough (and the one-second pause after a failed proof is the only time
        // none is accepted)
        internal const int Backlog = 4;
        // the sender's connection: one address, one attempt, at most this long
        internal static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(10);
        // the longest address text looked at (an IPv6 address with an IPv4 tail is 45 characters)
        internal const int MaxAddressText = 45;

        internal static bool IsPort(int Port) => Port >= LowestPort && Port <= HighestPort;
    }

    // What a person chose for one receiver start: the scope, the address for "Local network" and the port. Never saved.
    internal sealed class BeamReceiverSettings
    {
        internal BeamScope Scope { get; init; } = BeamScope.ThisComputer;
        // "Local network" only: one of this computer's own addresses (BeamAddresses.LocalNetwork); none for "This computer only"
        internal IPAddress? Address { get; init; }
        internal int Port { get; init; } = BeamNetwork.RecommendedPort;
    }

    // one of this computer's own addresses that a "Local network" receiver may listen on, with its interface's name
    internal sealed record BeamLocalAddress(IPAddress Address, string InterfaceName);

    // The addresses' rules: what may be listened on, what may be sent to, and how an address is typed. No name is ever resolved.
    internal static class BeamAddresses
    {
        // "This computer only": 127.0.0.1 and ::1, in that order, each where the system has the family (the listener skips a
        // family whose loopback address the computer does not have; it never falls back from one family to the other)
        internal static IReadOnlyList<IPAddress> Loopback()
        {
            var Addresses = new List<IPAddress>();
            if (Socket.OSSupportsIPv4)
            {
                Addresses.Add(IPAddress.Loopback);
            }
            if (Socket.OSSupportsIPv6)
            {
                Addresses.Add(IPAddress.IPv6Loopback);
            }
            return Addresses;
        }

        // "Local network": this computer's own usable addresses (IPv4, and IPv6 other than link-local), each with its interface's
        // name, from the interfaces that are up; read when asked, never saved. Empty where the system can't tell.
        internal static IReadOnlyList<BeamLocalAddress> LocalNetwork()
        {
            var Found = new List<BeamLocalAddress>();
            NetworkInterface[] Interfaces;
            try
            {
                Interfaces = NetworkInterface.GetAllNetworkInterfaces();
            }
            catch (NetworkInformationException)
            {
                return Found;
            }
            foreach (NetworkInterface Interface in Interfaces)
            {
                try
                {
                    if (Interface.OperationalStatus != OperationalStatus.Up || Interface.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                    {
                        continue;
                    }
                    foreach (UnicastIPAddressInformation Unicast in Interface.GetIPProperties().UnicastAddresses)
                    {
                        IPAddress Address = WithoutScope(Unicast.Address);
                        if (CheckListenAddress(Address) == BeamProblem.None && !Found.Any(F => F.Address.Equals(Address)))
                        {
                            Found.Add(new BeamLocalAddress(Address, Interface.Name));
                        }
                    }
                }
                catch (NetworkInformationException)
                {
                    // an interface the system can't describe is not offered
                }
            }
            return Found;
        }

        // Whether an address may be a "Local network" receiver's: a unicast IPv4 or IPv6 address of one family, without a zone.
        // Refused: the unspecified addresses (a wildcard: every interface), multicast, broadcast and the reserved IPv4 block,
        // loopback (that is "This computer only"), IPv6 link-local (protocol 1 offers none: it needs a zone), an address mapped
        // or embedded between the families, and the documentation blocks.
        internal static BeamProblem CheckListenAddress(IPAddress Address) =>
            IsUsable(Address) && !IPAddress.IsLoopback(Address) ? BeamProblem.None : BeamProblem.AddressInvalid;

        // Whether an address may be a sender's target: the same, but this computer's loopback addresses are allowed (a receiver
        // of "This computer only").
        internal static BeamProblem CheckSendAddress(IPAddress Address) =>
            IsUsable(Address) || IsLoopbackOfItsFamily(Address) ? BeamProblem.None : BeamProblem.AddressInvalid;

        // An address as a person types it: one IP address, never a name (nothing is resolved). IPv4 only as four decimal numbers
        // without leading zeros (so 127.1, 0x7f.0.0.1 and 010.0.0.1 are refused, never read another way); IPv6 only of hexadecimal
        // digits, colons and an IPv4 tail, without brackets, a zone or a prefix length. Spaces around it are ignored.
        internal static bool TryParse(string? Text, out IPAddress? Address)
        {
            Address = null;
            if (Text == null)
            {
                return false;
            }
            string Trimmed = Text.Trim(' ', '\t');
            if (Trimmed.Length == 0 || Trimmed.Length > BeamNetwork.MaxAddressText)
            {
                return false;
            }
            if (Trimmed.Contains(':'))
            {
                foreach (char C in Trimmed)
                {
                    if (!(C is >= '0' and <= '9' || C is >= 'a' and <= 'f' || C is >= 'A' and <= 'F' || C == ':' || C == '.'))
                    {
                        return false;
                    }
                }
                if (!IPAddress.TryParse(Trimmed, out IPAddress? Parsed) || Parsed.AddressFamily != AddressFamily.InterNetworkV6 || Parsed.ScopeId != 0)
                {
                    return false;
                }
                Address = Parsed;
                return true;
            }
            string[] Parts = Trimmed.Split('.');
            if (Parts.Length != 4)
            {
                return false;
            }
            byte[] Bytes = new byte[4];
            for (int i = 0; i < 4; i++)
            {
                string Part = Parts[i];
                if (Part.Length < 1 || Part.Length > 3 || (Part.Length > 1 && Part[0] == '0'))
                {
                    return false;
                }
                int Value = 0;
                foreach (char C in Part)
                {
                    if (C < '0' || C > '9')
                    {
                        return false;
                    }
                    Value = Value * 10 + (C - '0');
                }
                if (Value > 255)
                {
                    return false;
                }
                Bytes[i] = (byte)Value;
            }
            Address = new IPAddress(Bytes);
            return true;
        }

        // a unicast address of one family that is neither a wildcard, multicast, broadcast, reserved, link-local IPv6, mapped,
        // zoned nor a documentation address (loopback is judged by the callers)
        private static bool IsUsable(IPAddress Address)
        {
            byte[] B = Address.GetAddressBytes();
            if (Address.AddressFamily == AddressFamily.InterNetwork)
            {
                // 0.0.0.0/8 (0.0.0.0 every interface), 224.0.0.0/4 multicast, 240.0.0.0/4 reserved with 255.255.255.255 broadcast
                if (B[0] == 0 || B[0] >= 224)
                {
                    return false;
                }
                // the documentation blocks 192.0.2.0/24, 198.51.100.0/24 and 203.0.113.0/24 (RFC 5737)
                if ((B[0] == 192 && B[1] == 0 && B[2] == 2) || (B[0] == 198 && B[1] == 51 && B[2] == 100) || (B[0] == 203 && B[1] == 0 && B[2] == 113))
                {
                    return false;
                }
                return true;
            }
            if (Address.AddressFamily == AddressFamily.InterNetworkV6)
            {
                if (Address.ScopeId != 0 || Address.IsIPv6Multicast || Address.IsIPv6LinkLocal || Address.IsIPv4MappedToIPv6)
                {
                    return false;
                }
                // the first 80 bits zero: :: (every interface), ::1 (loopback, judged by the callers), the IPv4-compatible and
                // the IPv4-mapped blocks
                bool LeadingZero = true;
                for (int i = 0; i < 10; i++)
                {
                    LeadingZero &= B[i] == 0;
                }
                if (LeadingZero)
                {
                    return false;
                }
                // the documentation blocks 2001:db8::/32 (RFC 3849) and 3fff::/20 (RFC 9637)
                if ((B[0] == 0x20 && B[1] == 0x01 && B[2] == 0x0d && B[3] == 0xb8) || (B[0] == 0x3f && B[1] == 0xff && (B[2] & 0xf0) == 0))
                {
                    return false;
                }
                return true;
            }
            return false;
        }

        // 127.0.0.0/8 or ::1, written plainly (not mapped, not zoned)
        private static bool IsLoopbackOfItsFamily(IPAddress Address) =>
            (Address.AddressFamily == AddressFamily.InterNetwork && Address.GetAddressBytes()[0] == 127)
            || (Address.AddressFamily == AddressFamily.InterNetworkV6 && Address.ScopeId == 0 && Address.Equals(IPAddress.IPv6Loopback));

        // a global or unique-local IPv6 address without the zone the system may attach; any other address unchanged
        private static IPAddress WithoutScope(IPAddress Address) =>
            Address.AddressFamily == AddressFamily.InterNetworkV6 && !Address.IsIPv6LinkLocal && Address.ScopeId != 0 ? new IPAddress(Address.GetAddressBytes()) : Address;
    }

    // The addresses a receiver start binds, from the person's settings (v0.4.0-beam.md §Listening and binding): the loopback
    // addresses for "This computer only", exactly the one chosen address for "Local network". A setting that does not fit its
    // scope is refused, never ignored or replaced.
    internal static class BeamBinding
    {
        internal static BeamProblem Resolve(BeamReceiverSettings Settings, Func<IReadOnlyList<BeamLocalAddress>> LocalAddresses, out IReadOnlyList<IPAddress> Addresses)
        {
            Addresses = Array.Empty<IPAddress>();
            if (!BeamNetwork.IsPort(Settings.Port))
            {
                return BeamProblem.PortInvalid;
            }
            switch (Settings.Scope)
            {
                case BeamScope.ThisComputer:
                    // an address given with this scope is a mistake of the caller: refused, never ignored
                    if (Settings.Address != null)
                    {
                        return BeamProblem.AddressInvalid;
                    }
                    Addresses = BeamAddresses.Loopback();
                    return Addresses.Count == 0 ? BeamProblem.AddressUnavailable : BeamProblem.None;
                case BeamScope.LocalNetwork:
                    if (Settings.Address == null || BeamAddresses.CheckListenAddress(Settings.Address) != BeamProblem.None)
                    {
                        return BeamProblem.AddressInvalid;
                    }
                    // one of this computer's own addresses now (the bind itself is the last word: an address that went away
                    // since is refused by the system)
                    if (!LocalAddresses().Any(A => A.Address.Equals(Settings.Address)))
                    {
                        return BeamProblem.AddressUnavailable;
                    }
                    Addresses = new[] { Settings.Address };
                    return BeamProblem.None;
                default:
                    return BeamProblem.AddressInvalid;
            }
        }

        // a bind's failure as a category: never the system's text
        internal static BeamProblem Problem(SocketError Error) => Error switch
        {
            SocketError.AddressAlreadyInUse => BeamProblem.PortInUse,
            SocketError.AddressNotAvailable => BeamProblem.AddressUnavailable,
            SocketError.AddressFamilyNotSupported => BeamProblem.AddressUnavailable,
            SocketError.ProtocolFamilyNotSupported => BeamProblem.AddressUnavailable,
            SocketError.AccessDenied => BeamProblem.PortNotPermitted,
            _ => BeamProblem.ListenerFailed
        };
    }
}
