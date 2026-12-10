using System.Net;
using System.Net.NetworkInformation;

namespace CampertronLibrary.function.Transfer.Beam.Network
{
    // One subnet attached to an interface of the container: an address of that interface and its prefix length (D188). Read when
    // asked and never saved; never shown to a person (the flow keeps it out of every view).
    internal sealed class BeamSubnet
    {
        private readonly byte[] Bytes;

        internal BeamSubnet(IPAddress Address, int PrefixLength)
        {
            ArgumentNullException.ThrowIfNull(Address);
            Bytes = Address.GetAddressBytes();
            if (PrefixLength < 0 || PrefixLength > Bytes.Length * 8)
            {
                throw new ArgumentOutOfRangeException(nameof(PrefixLength));
            }
            this.PrefixLength = PrefixLength;
        }

        internal int PrefixLength { get; }

        // whether an address of the same family has this subnet's first PrefixLength bits (a zone is not looked at: the bits are
        // the address's). Length 0 holds every address of the family; the full length holds the one address
        internal bool Contains(IPAddress Address)
        {
            // the same family: four bytes of IPv4 or sixteen of IPv6 (this file names no socket type)
            byte[]? Other = Address?.GetAddressBytes();
            if (Other == null || Other.Length != Bytes.Length)
            {
                return false;
            }
            int Whole = PrefixLength / 8;
            for (int i = 0; i < Whole; i++)
            {
                if (Other[i] != Bytes[i])
                {
                    return false;
                }
            }
            int Rest = PrefixLength % 8;
            if (Rest == 0)
            {
                return true;
            }
            int Mask = 0xFF << (8 - Rest) & 0xFF;
            return (Other[Whole] & Mask) == (Bytes[Whole] & Mask);
        }
    }

    // The address rules of the container receive scope's advertised host (D188, ER-50): what the container's own interfaces
    // hold, and the classes an address a sender is to type may or may not be of. Nothing is resolved and nothing is looked for
    // on the network: the interfaces are read from the system, an address is judged by its bits.
    internal static class BeamContainerAddresses
    {
        // The subnets attached to the container's interfaces, loopback's left out: every address of every other interface with
        // its prefix length, whatever the interface's state (an address of a subnet the container is attached to is never the
        // address of the computer that runs it). Null when the system can't tell all of them: then nothing is assumed.
        internal static IReadOnlyList<BeamSubnet>? AttachedSubnets()
        {
            var Found = new List<BeamSubnet>();
            try
            {
                foreach (NetworkInterface Interface in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (Interface.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                    {
                        continue;
                    }
                    foreach (UnicastIPAddressInformation Unicast in Interface.GetIPProperties().UnicastAddresses)
                    {
                        if (!IsOfOneFamily(Unicast.Address))
                        {
                            continue;
                        }
                        int Length = Unicast.PrefixLength;
                        if (Length < 0 || Length > Unicast.Address.GetAddressBytes().Length * 8)
                        {
                            // a length that can't be one: the interfaces were not read
                            return null;
                        }
                        Found.Add(new BeamSubnet(Unicast.Address, Length));
                    }
                }
            }
            catch (Exception ex) when (ex is NetworkInformationException or PlatformNotSupportedException or NotImplementedException or InvalidOperationException)
            {
                // an interface the system can't describe: the interfaces were not read
                return null;
            }
            return Found;
        }

        // whether an address is inside one of the subnets
        internal static bool InAny(IReadOnlyList<BeamSubnet> Subnets, IPAddress Address) => Subnets.Any(S => S.Contains(Address));

        // An address a person may type as the advertised host: an address a sender may type (BeamAddresses.CheckSendAddress), so
        // one unicast IP address of one family, without a zone, that is neither a wildcard, multicast, broadcast, reserved,
        // IPv6 link-local, mapped nor a documentation address. Loopback is allowed: a sender on the computer that runs the
        // container types it when the port is published there only.
        internal static BeamProblem CheckAdvertised(IPAddress Address) => BeamAddresses.CheckSendAddress(Address);

        // Whether an address may be offered by Campertron itself as the advertised host, before the container's subnets are
        // looked at: usable as above, not loopback, not link-local, and private-use (never an address of the public Internet)
        internal static bool MayBeOffered(IPAddress Address) =>
            BeamAddresses.IsUsable(Address) && !IPAddress.IsLoopback(Address) && !IsLinkLocal(Address) && IsPrivateUse(Address);

        // the private-use IPv4 blocks 10.0.0.0/8, 172.16.0.0/12 and 192.168.0.0/16 (RFC 1918) and the unique-local IPv6 block
        // fc00::/7 (RFC 4193)
        internal static bool IsPrivateUse(IPAddress Address)
        {
            byte[] B = Address.GetAddressBytes();
            if (B.Length == IPv4Bytes)
            {
                return B[0] == 10 || (B[0] == 172 && (B[1] & 0xF0) == 16) || (B[0] == 192 && B[1] == 168);
            }
            return B.Length == IPv6Bytes && (B[0] & 0xFE) == 0xFC;
        }

        // the link-local blocks 169.254.0.0/16 (RFC 3927) and fe80::/10 (RFC 4291)
        internal static bool IsLinkLocal(IPAddress Address)
        {
            byte[] B = Address.GetAddressBytes();
            if (B.Length == IPv4Bytes)
            {
                return B[0] == 169 && B[1] == 254;
            }
            return B.Length == IPv6Bytes && B[0] == 0xFE && (B[1] & 0xC0) == 0x80;
        }

        private const int IPv4Bytes = 4;
        private const int IPv6Bytes = 16;

        private static bool IsOfOneFamily(IPAddress Address) => Address.GetAddressBytes().Length is IPv4Bytes or IPv6Bytes;
    }
}
