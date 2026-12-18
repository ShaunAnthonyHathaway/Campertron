namespace CampertronLibrary.function.Transfer.Beam.Flow
{
    // The hand-over of an authenticated Beam package to the settings transfer's import (v0.4.0's phase 22, D150;
    // v0.4.0-beam.md §The package in a session, §Preview, confirmation and apply): the receiver's judgment for the receipt and the
    // package it hands on. A Beam package enters the import exactly where an imported file's bytes do, at the shared reader:
    //  - Judge is the listener's judge, called once by the receiver's session after the package's record was authenticated and
    //    before the receipt, with the bytes (at most the package limit, 1,048,576 bytes: the listener's Welcome says it, the
    //    session refuses a longer record before reading it, and the reader checks it again) and the session's package key as text.
    //  - The bytes are read by the shared reader (TransferPackageReader.Open): a plain package completely; an encrypted one is
    //    unlocked with the session's package key as its passphrase (Unlock), so no person is ever asked for a passphrase for a
    //    Beam package, and an encrypted package the key does not open, a plain package with a secret, or anything else the
    //    reader refuses, is refused in one category. Content decides, never a name.
    //  - The receipt says only "received", "could not use" or "newer": the reader's sentence stays here, for the receiver's
    //    screen; nothing of the package, the receiver's settings, a path or a preview goes back.
    //  - Nothing is applied, previewed or written here: the package is held in memory for the receiver's own import (the
    //    adapter's preview of the transfer core and its local confirmation), and only after the listener's end was a delivery.
    // The package key is passed to the reader for the one call as a .NET string, which can't be cleared: as every passphrase of
    // the transfer core, it is held by no field and dropped after the call (no claim beyond what managed memory allows).
    internal sealed class BeamHandoff
    {
        private readonly object Gate = new object();
        private bool Judged;
        private TransferPackage? Opened;
        private TransferFailure? Refusal;

        internal BeamReceiptCode Judge(ReadOnlyMemory<byte> Package, ReadOnlySpan<char> PackageKeyText)
        {
            lock (Gate)
            {
                // a session judges once; a second call is a defect, refused
                if (Judged)
                {
                    return BeamReceiptCode.PackageRefused;
                }
                Judged = true;
            }
            TransferReadResult Read = TransferPackageReader.Open(Package.Span);
            if (Read.Locked != null)
            {
                Read = TransferPackageReader.Unlock(Read.Locked, new string(PackageKeyText));
            }
            lock (Gate)
            {
                if (Read.Package != null)
                {
                    //said as what came by Beam (TD-96): its words never name a passphrase
                    Opened = Read.Package.ArrivedByBeam();
                    return BeamReceiptCode.Received;
                }
                Refusal = Read.Failure;
                return Read.Failure?.Problem == TransferProblem.NewerFormat ? BeamReceiptCode.PackageNewer : BeamReceiptCode.PackageRefused;
            }
        }

        // the package that was read, once; null when none was, or it was taken or discarded
        internal TransferPackage? Take()
        {
            lock (Gate)
            {
                TransferPackage? Taken = Opened;
                Opened = null;
                return Taken;
            }
        }

        internal void Discard()
        {
            lock (Gate)
            {
                Opened = null;
            }
        }

        // the reader's refusal, as the receiver shows it: a newer format and every rule of an entry in the reader's own sentence;
        // a text that is not a package, a damaged one, and an encrypted one the session's key does not open in one sentence of
        // Beam's (the reader's names a file and a passphrase, neither of which a Beam package has); null when nothing was refused
        internal string? RefusalWords
        {
            get
            {
                lock (Gate)
                {
                    return Refusal == null ? null : BeamFlowWording.Refused(Refusal);
                }
            }
        }
    }

    // A package that arrived, held for the receiver's own import (v0.4.0-beam.md §Receiver lifecycle: Preview ready, Awaiting local
    // confirmation; §Limits: a received package unused for 15 minutes is discarded). In memory only: never written anywhere. The
    // adapter calls Use before every preview it builds and before every apply it starts; once 15 minutes passed since its last use,
    // or once it was discarded, Use gives null and the package is gone, so an expired package is never previewed or applied.
    internal sealed class BeamReceivedPackage
    {
        internal static readonly TimeSpan UnusedLimit = TimeSpan.FromMinutes(15);

        private readonly object Gate = new object();
        private readonly TimeProvider Time;
        private TransferPackage? Package;
        private DateTimeOffset LastUse;

        internal BeamReceivedPackage(TransferPackage Package, TimeProvider Time)
        {
            this.Package = Package ?? throw new ArgumentNullException(nameof(Package));
            this.Time = Time ?? throw new ArgumentNullException(nameof(Time));
            LastUse = Time.GetUtcNow();
        }

        // the package, for one more preview or apply; null (and discarded) after 15 minutes without use or a discard
        internal TransferPackage? Use()
        {
            lock (Gate)
            {
                DateTimeOffset Now = Time.GetUtcNow();
                if (Package != null && Now - LastUse >= UnusedLimit)
                {
                    Package = null;
                    Expired = true;
                }
                if (Package != null)
                {
                    LastUse = Now;
                }
                return Package;
            }
        }

        // whether it is gone because it was not used for 15 minutes (not because it was discarded)
        internal bool Expired { get; private set; }

        internal bool Gone
        {
            get
            {
                lock (Gate)
                {
                    return Package == null;
                }
            }
        }

        // for a host that looks without using it (a window's timer): discards it once 15 minutes passed since its last use
        internal bool ExpireIfUnused()
        {
            lock (Gate)
            {
                if (Package != null && Time.GetUtcNow() - LastUse >= UnusedLimit)
                {
                    Package = null;
                    Expired = true;
                }
                return Package == null;
            }
        }

        internal void Discard()
        {
            lock (Gate)
            {
                Package = null;
            }
        }
    }
}
