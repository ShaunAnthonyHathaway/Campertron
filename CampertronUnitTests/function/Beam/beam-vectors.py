#!/usr/bin/env python3
"""The known-answer vectors of Beam protocol 1 (v0.4.0's phase 21a; docs/ai-context/v0.4.0-beam.md).

An independent reference calculation: Python's standard library only (hashlib, hmac), with P-256 and AES-256-GCM written out
here from their specifications (FIPS 186-4, FIPS 197, NIST SP 800-38D), sharing no code with Campertron. It prints
BeamVectors.cs, the constants the unit tests compare the product's bytes with:

    python3 -I CampertronUnitTests/function/Beam/beam-vectors.py > CampertronUnitTests/function/Beam/BeamVectors.cs

Every input is fixed and stated below; nothing is random, a real secret or a real setting. The script checks itself against
published values (the curve's base point, FIPS 197's AES-256 example, the GCM specification's test cases 13 and 14, RFC 5869's
first HKDF test case) before it prints anything.
"""
import hashlib
import hmac
import struct
import sys

# ---- P-256 (FIPS 186-4, D.1.2.3)
P = 0xFFFFFFFF00000001000000000000000000000000FFFFFFFFFFFFFFFFFFFFFFFF
N = 0xFFFFFFFF00000000FFFFFFFFFFFFFFFFBCE6FAADA7179E84F3B9CAC2FC632551
B = 0x5AC635D8AA3A93E7B3EBBD55769886BC651D06B0CC53B0F63BCE3C3E27D2604B
G = (0x6B17D1F2E12C4247F8BCE6E563A440F277037D812DEB33A0F4A13945D898C296,
     0x4FE342E2FE1A7F9B8EE7EB4A7C0F9E162BCE33576B315ECECBB6406837BF51F5)


def on_curve(pt):
    x, y = pt
    return (y * y - (x * x * x - 3 * x + B)) % P == 0


def add(a, b):
    if a is None:
        return b
    if b is None:
        return a
    (x1, y1), (x2, y2) = a, b
    if x1 == x2 and (y1 + y2) % P == 0:
        return None
    if a == b:
        m = (3 * x1 * x1 - 3) * pow(2 * y1, -1, P) % P
    else:
        m = (y2 - y1) * pow(x2 - x1, -1, P) % P
    x3 = (m * m - x1 - x2) % P
    return (x3, (m * (x1 - x3) - y1) % P)


def mul(k, pt):
    result = None
    while k:
        if k & 1:
            result = add(result, pt)
        pt = add(pt, pt)
        k >>= 1
    return result


def b32(n):
    return n.to_bytes(32, "big")


def encode(pt):
    return b"\x04" + b32(pt[0]) + b32(pt[1])


# ---- AES-256 (FIPS 197) and GCM (NIST SP 800-38D)
SBOX = []


def _sbox():
    p = q = 1
    box = [0] * 256
    while True:
        p = p ^ ((p << 1) & 0xFF) ^ (0x1B if p & 0x80 else 0)
        q ^= q << 1
        q ^= q << 2
        q ^= q << 4
        q &= 0xFF
        if q & 0x80:
            q ^= 0x09
        x = q ^ ((q << 1 | q >> 7) & 0xFF) ^ ((q << 2 | q >> 6) & 0xFF) ^ ((q << 3 | q >> 5) & 0xFF) ^ ((q << 4 | q >> 4) & 0xFF)
        box[p] = (x ^ 0x63) & 0xFF
        if p == 1:
            break
    box[0] = 0x63
    return box


SBOX = _sbox()


def xtime(a):
    return ((a << 1) ^ 0x1B) & 0xFF if a & 0x80 else a << 1


def expand_key(key):
    words = [list(key[i:i + 4]) for i in range(0, 32, 4)]
    rcon = 1
    for i in range(8, 60):
        t = list(words[i - 1])
        if i % 8 == 0:
            t = [SBOX[t[1]] ^ rcon, SBOX[t[2]], SBOX[t[3]], SBOX[t[0]]]
            rcon = xtime(rcon)
        elif i % 8 == 4:
            t = [SBOX[b] for b in t]
        words.append([a ^ b for a, b in zip(words[i - 8], t)])
    return [sum(words[r * 4:r * 4 + 4], []) for r in range(15)]


def aes_block(round_keys, block):
    s = [a ^ b for a, b in zip(block, round_keys[0])]
    for r in range(1, 15):
        s = [SBOX[b] for b in s]
        s = [s[(i + 4 * (i % 4)) % 16] for i in range(16)]  # ShiftRows (column-major state)
        if r != 14:
            out = []
            for c in range(4):
                a = s[4 * c:4 * c + 4]
                t = a[0] ^ a[1] ^ a[2] ^ a[3]
                out += [a[i] ^ t ^ xtime(a[i] ^ a[(i + 1) % 4]) for i in range(4)]
            s = out
        s = [a ^ b for a, b in zip(s, round_keys[r])]
    return bytes(s)


def gf_mult(x, y):
    z, v = 0, x
    for i in range(127, -1, -1):
        if (y >> i) & 1:
            z ^= v
        v = (v >> 1) ^ (0xE1 << 120) if v & 1 else v >> 1
    return z


def gcm_seal(key, nonce, plaintext, aad):
    rk = expand_key(key)
    h = int.from_bytes(aes_block(rk, bytes(16)), "big")
    j0 = nonce + b"\x00\x00\x00\x01"
    out = bytearray()
    for i in range(0, len(plaintext), 16):
        counter = nonce + struct.pack(">I", 2 + i // 16)
        stream = aes_block(rk, counter)
        out += bytes(a ^ b for a, b in zip(plaintext[i:i + 16], stream))
    ciphertext = bytes(out)

    def pad(data):
        return data + bytes(-len(data) % 16)

    blocks = pad(aad) + pad(ciphertext) + struct.pack(">QQ", 8 * len(aad), 8 * len(ciphertext))
    y = 0
    for i in range(0, len(blocks), 16):
        y = gf_mult(y ^ int.from_bytes(blocks[i:i + 16], "big"), h)
    tag = bytes(a ^ b for a, b in zip(y.to_bytes(16, "big"), aes_block(rk, j0)))
    return ciphertext, tag


# ---- HKDF (RFC 5869) with HMAC-SHA-256
def hmac256(key, data):
    return hmac.new(key, data, hashlib.sha256).digest()


def hkdf_extract(salt, ikm):
    return hmac256(salt, ikm)


def hkdf_expand(prk, info, length):
    okm, t, i = b"", b"", 1
    while len(okm) < length:
        t = hmac256(prk, t + info + bytes([i]))
        okm += t
        i += 1
    return okm[:length]


def sha(data):
    return hashlib.sha256(data).digest()


def self_checks():
    assert on_curve(G) and mul(N, G) is None and mul(1, G) == G
    key = bytes(range(32))
    assert aes_block(expand_key(key), bytes.fromhex("00112233445566778899aabbccddeeff")).hex() == "8ea2b7ca516745bfeafc49904b496089"
    c, t = gcm_seal(bytes(32), bytes(12), b"", b"")
    assert c == b"" and t.hex() == "530f8afbc74536b9a963b4f1c4cb738b"
    c, t = gcm_seal(bytes(32), bytes(12), bytes(16), b"")
    assert c.hex() == "cea7403d4d606b6e074ec5d3baf39d18" and t.hex() == "d0d1c8a799996bf0265b98b5d48ab919"
    prk = hkdf_extract(bytes.fromhex("000102030405060708090a0b0c"), bytes.fromhex("0b" * 22))
    assert prk.hex() == "077709362c2e32df0ddc3f0dc47bba6390b6c73bb50f9c3122ec844ad7c2b3e5"
    okm = hkdf_expand(prk, bytes.fromhex("f0f1f2f3f4f5f6f7f8f9"), 42)
    assert okm.hex() == "3cb25f25faacd57a90434f64d0362f2a2d2d0a90cf1a5a4c5db02d56ecc4c5bf34007208d5b887185865"


# ---- the fixed inputs (all synthetic)
ENTERED_CODE = "test-cde2 3456"            # as a person might type it
CODE = b"TESTCDE23456"                     # after the normalization
SENDER_D = int.from_bytes(sha(b"Campertron Beam test vector: sender private key"), "big") % (N - 1) + 1
RECEIVER_D = int.from_bytes(sha(b"Campertron Beam test vector: receiver private key"), "big") % (N - 1) + 1
SENDER_NONCE = sha(b"Campertron Beam test vector: sender nonce")
RECEIVER_NONCE = sha(b"Campertron Beam test vector: receiver nonce")
VERSIONS = [1]
PACKAGE_LIMIT = 1048576
PACKAGE = b"Campertron Beam test vector: a synthetic package, not a settings package.\n"
RECEIPT_CODE = 1
MARK = b"CAMPERTRON-BEAM\x00"


def frame(kind, body):
    return bytes([kind]) + struct.pack(">I", len(body)) + body


def transcript(versions, selected, s_nonce, s_key, r_nonce, r_key, limit):
    t = b"Campertron Beam 1 transcript" + struct.pack(">H", selected) + bytes([len(versions)])
    t += b"".join(struct.pack(">H", v) for v in versions)
    t += b"sender" + s_nonce + s_key + b"receiver" + r_nonce + r_key + struct.pack(">I", limit)
    assert len(t) == 243 + 2 * len(versions)
    return t


def labeled(label, sid):
    return label + b"\x00" + sid


def record(key, counter, kind, sid, plaintext):
    body_length = len(plaintext) + 16
    aad = labeled(b"Campertron Beam 1 record", sid) + bytes([kind]) + struct.pack(">I", body_length)
    c, tag = gcm_seal(key, bytes(4) + struct.pack(">Q", counter), plaintext, aad)
    return c + tag


def main():
    self_checks()
    s_pub, r_pub = mul(SENDER_D, G), mul(RECEIVER_D, G)
    assert on_curve(s_pub) and on_curve(r_pub)
    shared = mul(SENDER_D, r_pub)
    assert shared == mul(RECEIVER_D, s_pub)
    s_key, r_key = encode(s_pub), encode(r_pub)
    hello = MARK + bytes([len(VERSIONS)]) + b"".join(struct.pack(">H", v) for v in VERSIONS) + SENDER_NONCE + s_key
    welcome = struct.pack(">H", 1) + RECEIVER_NONCE + r_key + struct.pack(">I", PACKAGE_LIMIT)
    assert len(hello) == 114 + 2 * len(VERSIONS) and len(welcome) == 103
    t = transcript(VERSIONS, 1, SENDER_NONCE, s_key, RECEIVER_NONCE, r_key, PACKAGE_LIMIT)
    sid = sha(t)
    salt = sha(b"Campertron Beam 1 code salt" + t)
    code_key = hashlib.pbkdf2_hmac("sha256", CODE, salt, 600000, 32)
    x = b32(shared[0])
    z = sha(x)
    prk = hkdf_extract(code_key, z)
    names = ["sender proof key", "receiver proof key", "sender record key", "receiver record key", "package key"]
    keys = [hkdf_expand(prk, labeled(b"Campertron Beam 1 " + n.encode(), sid), 32) for n in names]
    sender_proof = hmac256(keys[0], labeled(b"Campertron Beam 1 sender proof", sid))
    receiver_proof = hmac256(keys[1], labeled(b"Campertron Beam 1 receiver proof", sid) + sender_proof)
    package_record = record(keys[2], 0, 5, sid, PACKAGE)
    package_hash = sha(PACKAGE)
    receipt = bytes([RECEIPT_CODE]) + package_hash
    receipt_record = record(keys[3], 0, 6, sid, receipt)
    to_receiver = frame(1, hello) + frame(3, sender_proof) + frame(5, package_record)
    to_sender = frame(2, welcome) + frame(4, receiver_proof) + frame(6, receipt_record)
    # a point whose x is small enough for x + p to fit in 32 bytes: the same point under an encoding that is not canonical
    small = next(x for x in range(1, 1000) if pow((x * x * x - 3 * x + B) % P, (P - 1) // 2, P) == 1)
    small_point = (small, pow((small * small * small - 3 * small + B) % P, (P + 1) // 4, P))
    assert on_curve(small_point) and small + P < 2 ** 256
    aliased = b"\x04" + b32(small + P) + b32(small_point[1])
    # a second transcript: eight offered versions, the greatest size
    eight = list(range(1, 9))
    t8 = transcript(eight, 1, SENDER_NONCE, s_key, RECEIVER_NONCE, r_key, 1)
    values = [
        ("EnteredCode", ENTERED_CODE), ("Code", CODE.decode()),
        ("SenderPrivateKey", b32(SENDER_D)), ("SenderPublicKey", s_key), ("ReceiverPrivateKey", b32(RECEIVER_D)), ("ReceiverPublicKey", r_key),
        ("SenderNonce", SENDER_NONCE), ("ReceiverNonce", RECEIVER_NONCE), ("Package", PACKAGE),
        ("Hello", hello), ("Welcome", welcome), ("Transcript", t), ("SessionId", sid), ("CodeSalt", salt), ("CodeKey", code_key),
        ("SharedX", x), ("Z", z), ("Prk", prk),
        ("SenderProofKey", keys[0]), ("ReceiverProofKey", keys[1]), ("SenderRecordKey", keys[2]), ("ReceiverRecordKey", keys[3]), ("PackageKey", keys[4]),
        ("SenderProof", sender_proof), ("ReceiverProof", receiver_proof),
        ("PackageRecord", package_record), ("PackageHash", package_hash), ("Receipt", receipt), ("ReceiptRecord", receipt_record),
        ("ToReceiver", to_receiver), ("ToSender", to_sender),
        ("SmallXPoint", encode(small_point)), ("SmallXPointAliased", aliased),
        ("TranscriptOfEightVersions", t8), ("SessionIdOfEightVersions", sha(t8)), ("CodeSaltOfEightVersions", sha(b"Campertron Beam 1 code salt" + t8)),
    ]
    out = ["// Generated by beam-vectors.py (an independent reference calculation, Python's standard library only); do not edit by hand.",
           "// Regenerate: python3 -I CampertronUnitTests/function/Beam/beam-vectors.py > CampertronUnitTests/function/Beam/BeamVectors.cs",
           "// Every input is fixed and synthetic (the script states each one); nothing is a real secret or a real setting.",
           "namespace CampertronUnitTests.function.Beam",
           "{",
           "    internal static class BeamVectors",
           "    {",
           "        internal const int PackageLimit = %d;" % PACKAGE_LIMIT,
           "        internal const byte ReceiptCode = %d;" % RECEIPT_CODE]
    for name, value in values:
        if isinstance(value, str):
            out.append('        internal const string %s = "%s";' % (name, value))
        else:
            out.append('        internal static byte[] %s => Convert.FromHexString("%s");' % (name, value.hex()))
    out += ["    }", "}"]
    sys.stdout.write("\n".join(out) + "\n")


if __name__ == "__main__":
    main()
