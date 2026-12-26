#pragma warning disable UAL0010, UAL0013 // Pure C# Domain assembly (noEngineReferences: true); SecurityTamperBus is reset via GameBootstrap.SubsystemRegistration.
using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Game4h15.Domain.Security
{
    public enum TamperReason
    {
        None = 0,
        MemoryValueMismatch = 1,
        SaveSignatureInvalid = 2,
        DebuggerOrFridaDetected = 3,
        SpeedHackDetected = 4,
        FairPlayOrSigningMismatch = 5,
        HoneypotTriggered = 6
    }

    /// <summary>
    /// Centralized, zero-Unity-dependency security event bus.
    /// Flags tainted runs cleanly (disqualifying Daily Challenge & blocking tampered save persistence)
    /// without hard-crashing inside Awake (which would make Frida bypassing trivial).
    /// </summary>
    public static class SecurityTamperBus
    {
        public static bool IsSessionTainted { get; private set; }
        public static TamperReason LastReason { get; private set; } = TamperReason.None;
        public static event Action<TamperReason> OnTamperDetected;

        public static void Raise(TamperReason reason)
        {
            if (reason == TamperReason.None) return;
            IsSessionTainted = true;
            LastReason = reason;
            OnTamperDetected?.Invoke(reason);
        }

#if UNITY_EDITOR || UNITY_INCLUDE_TESTS || NET
        public static void ResetForTests()
        {
            IsSessionTainted = false;
            LastReason = TamperReason.None;
        }
#endif
    }

    /// <summary>
    /// Memory-obscured 64-bit integer with per-write rotating XOR mask &amp; prime checksum.
    /// Defeats Cheat Engine / GameGuardian / iGameGod exact-value RAM scanning.
    /// </summary>
    public struct ProtectedLong
    {
        private const long PrimeSalt = 0x517CC1B727220A95L;
        private long _encoded;
        private long _mask;
        private long _checksum;
        private bool _initialized;

        private static long _rotState = 0x415B1E9C7D3A2F11L;

        public ProtectedLong(long initialValue)
        {
            _encoded = 0;
            _mask = 0;
            _checksum = 0;
            _initialized = false;
            Set(initialValue);
        }

        public long Get()
        {
            if (!_initialized) return 0L;
            long val = _encoded ^ _mask;
            long expected = ComputeChecksum(val, _mask);
            if (expected != _checksum)
            {
                SecurityTamperBus.Raise(TamperReason.MemoryValueMismatch);
            }
            return val;
        }

        public void Set(long value)
        {
            _mask = NextMask();
            _encoded = value ^ _mask;
            _checksum = ComputeChecksum(value, _mask);
            _initialized = true;
        }

        private static long ComputeChecksum(long val, long mask)
        {
            unchecked
            {
                return ((val * (long)11400714819323198485UL) ^ (mask * 6364136223846793005L)) ^ PrimeSalt;
            }
        }

        private static long NextMask()
        {
            unchecked
            {
                long x = _rotState ^ Environment.TickCount;
                x ^= x << 13;
                x ^= (long)((ulong)x >> 7);
                x ^= x << 17;
                _rotState = x == 0 ? 0x2545F4914F6CDD1DL : x;
                return _rotState;
            }
        }
    }

    /// <summary>
    /// Memory-obscured 32-bit integer with rotating XOR mask &amp; checksum verification.
    /// </summary>
    public struct ProtectedInt
    {
        private const int PrimeSalt = 0x2C1B3C6D;
        private int _encoded;
        private int _mask;
        private int _checksum;
        private bool _initialized;

        private static uint _rotState = 0x41509E37u;

        public ProtectedInt(int initialValue)
        {
            _encoded = 0;
            _mask = 0;
            _checksum = 0;
            _initialized = false;
            Set(initialValue);
        }

        public int Get()
        {
            if (!_initialized) return 0;
            int val = _encoded ^ _mask;
            if (ComputeChecksum(val, _mask) != _checksum)
                SecurityTamperBus.Raise(TamperReason.MemoryValueMismatch);
            return val;
        }

        public void Set(int value)
        {
            _mask = NextMask();
            _encoded = value ^ _mask;
            _checksum = ComputeChecksum(value, _mask);
            _initialized = true;
        }

        private static int ComputeChecksum(int val, int mask)
        {
            unchecked { return (val * 73856093) ^ (mask * 19349663) ^ PrimeSalt; }
        }

        private static int NextMask()
        {
            unchecked
            {
                uint x = _rotState ^ (uint)Environment.TickCount;
                x ^= x << 13;
                x ^= x >> 17;
                x ^= x << 5;
                _rotState = x == 0 ? 0x9E3779B9u : x;
                return (int)_rotState;
            }
        }
    }

    /// <summary>
    /// Authenticated Save Encryption Codec (Encrypt-then-MAC: AES-256-CBC + HMAC-SHA256).
    /// Envelope format: "4H15SEC1:" + Base64( [16-byte IV][Ciphertext][32-byte HMAC-SHA256] ).
    /// Prevents Notepad/PlayerPrefs save editing while gracefully reading legacy plaintext JSON once for migration.
    /// </summary>
    public static class SaveCryptoCodec
    {
        private const string EnvelopePrefix = "4H15SEC1:";

        // Split key shards obfuscated with XOR to avoid contiguous plaintext keys in binary strings!
        private static readonly byte[] ShardA = { 0x71, 0xA4, 0x3C, 0x9E, 0x55, 0x18, 0xE2, 0x4F, 0x8B, 0x62, 0x09, 0xD7, 0x41, 0xF3, 0x26, 0xB8 };
        private static readonly byte[] ShardB = { 0xC9, 0x31, 0x84, 0x5A, 0xE7, 0x20, 0x6D, 0xF1, 0x14, 0xA8, 0x7E, 0x33, 0x95, 0x0C, 0xB2, 0x66 };

        public static string EncryptAndSign(string plaintextJson, string deviceSalt)
        {
            if (string.IsNullOrEmpty(plaintextJson)) return "";
            DeriveKeys(deviceSalt, out byte[] encKey, out byte[] macKey);

            byte[] plainBytes = Encoding.UTF8.GetBytes(plaintextJson);
            byte[] iv = new byte[16];
            using (var rng = RandomNumberGenerator.Create())
                rng.GetBytes(iv);

            byte[] cipherBytes;
            using (var aes = Aes.Create())
            {
                aes.KeySize = 256;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                aes.Key = encKey;
                aes.IV = iv;
                using (var enc = aes.CreateEncryptor())
                    cipherBytes = enc.TransformFinalBlock(plainBytes, 0, plainBytes.Length);
            }

            byte[] payload = new byte[16 + cipherBytes.Length + 32];
            Buffer.BlockCopy(iv, 0, payload, 0, 16);
            Buffer.BlockCopy(cipherBytes, 0, payload, 16, cipherBytes.Length);

            using (var hmac = new HMACSHA256(macKey))
            {
                byte[] tag = hmac.ComputeHash(payload, 0, 16 + cipherBytes.Length);
                Buffer.BlockCopy(tag, 0, payload, 16 + cipherBytes.Length, 32);
            }

            return EnvelopePrefix + Convert.ToBase64String(payload);
        }

        public static bool TryDecryptAndVerify(
            string stored, string deviceSalt, out string plaintextJson, out bool wasTampered,
            bool allowLegacyPlaintext = false, bool raiseTamperOnFailure = true)
        {
            plaintextJson = null;
            wasTampered = false;
            if (string.IsNullOrEmpty(stored)) return false;

            // Legacy plaintext JSON is ONLY allowed during explicit one-time migration of old .json paths!
            string trimmed = stored.TrimStart();
            if (trimmed.StartsWith("{"))
            {
                if (allowLegacyPlaintext)
                {
                    plaintextJson = stored;
                    return true;
                }
                wasTampered = true;
                if (raiseTamperOnFailure) SecurityTamperBus.Raise(TamperReason.SaveSignatureInvalid);
                return false;
            }

            if (!stored.StartsWith(EnvelopePrefix, StringComparison.Ordinal))
            {
                wasTampered = true;
                if (raiseTamperOnFailure) SecurityTamperBus.Raise(TamperReason.SaveSignatureInvalid);
                return false;
            }

            try
            {
                byte[] payload = Convert.FromBase64String(stored.Substring(EnvelopePrefix.Length));
                if (payload.Length < 16 + 16 + 32)
                {
                    wasTampered = true;
                    if (raiseTamperOnFailure) SecurityTamperBus.Raise(TamperReason.SaveSignatureInvalid);
                    return false;
                }

                DeriveKeys(deviceSalt, out byte[] encKey, out byte[] macKey);
                int dataLen = payload.Length - 32;

                using (var hmac = new HMACSHA256(macKey))
                {
                    byte[] computed = hmac.ComputeHash(payload, 0, dataLen);
                    if (!ConstantTimeEquals(computed, 0, payload, dataLen, 32))
                    {
                        wasTampered = true;
                        if (raiseTamperOnFailure) SecurityTamperBus.Raise(TamperReason.SaveSignatureInvalid);
                        return false;
                    }
                }

                byte[] iv = new byte[16];
                Buffer.BlockCopy(payload, 0, iv, 0, 16);
                using (var aes = Aes.Create())
                {
                    aes.KeySize = 256;
                    aes.Mode = CipherMode.CBC;
                    aes.Padding = PaddingMode.PKCS7;
                    aes.Key = encKey;
                    aes.IV = iv;
                    using (var dec = aes.CreateDecryptor())
                    {
                        byte[] plain = dec.TransformFinalBlock(payload, 16, dataLen - 16);
                        plaintextJson = Encoding.UTF8.GetString(plain);
                        return true;
                    }
                }
            }
            catch
            {
                wasTampered = true;
                if (raiseTamperOnFailure) SecurityTamperBus.Raise(TamperReason.SaveSignatureInvalid);
                return false;
            }
        }

        private static void DeriveKeys(string deviceSalt, out byte[] encKey, out byte[] macKey)
        {
            byte[] saltBytes = Encoding.UTF8.GetBytes("4h15-Mekong-Kiosk-Vault|" + (deviceSalt ?? "fallback"));
            byte[] combined = new byte[ShardA.Length + ShardB.Length + saltBytes.Length];
            for (int i = 0; i < ShardA.Length; i++) combined[i] = (byte)(ShardA[i] ^ 0x5A);
            for (int i = 0; i < ShardB.Length; i++) combined[ShardA.Length + i] = (byte)(ShardB[i] ^ 0xA5);
            Buffer.BlockCopy(saltBytes, 0, combined, ShardA.Length + ShardB.Length, saltBytes.Length);

            using (var sha = SHA256.Create())
            {
                encKey = sha.ComputeHash(combined);
                // Domain-separated MAC key
                byte[] macInput = new byte[encKey.Length + 4];
                Buffer.BlockCopy(encKey, 0, macInput, 0, encKey.Length);
                macInput[encKey.Length] = 0x4D; macInput[encKey.Length + 1] = 0x41;
                macInput[encKey.Length + 2] = 0x43; macInput[encKey.Length + 3] = 0x31;
                macKey = sha.ComputeHash(macInput);
            }
        }

        private static bool ConstantTimeEquals(byte[] a, int aOff, byte[] b, int bOff, int len)
        {
            int diff = 0;
            for (int i = 0; i < len; i++)
                diff |= a[aOff + i] ^ b[bOff + i];
            return diff == 0;
        }
    }

    /// <summary>
    /// 2-Layer IL2CPP global-metadata.dat Protection Cipher (used by ReleaseSecurityBuildPipeline
    /// and mirrored byte-for-byte in Tools/Security/NativeMetadataDecryptor/il2cpp_metadata_layer2.h!).
    /// - Layer 1: 16-byte header scramble (destroys AF 1B B1 FA Il2CppDumper signature) + deterministic 4KB block permutation.
    /// - Layer 2: Split-key SHA-256 CTR rolling keystream encryption + 12-byte container header (Magic + Length + FNV-1a).
    /// </summary>
    public static class MetadataTwoLayerCipher
    {
        public const uint ProtectedMagic = 0x34483135u; // "4H15"
        private const int BlockSize = 4096;

        public static byte[] EncryptTwoLayer(byte[] rawMetadata, byte[] buildKey32)
        {
            if (rawMetadata == null || rawMetadata.Length == 0)
                throw new ArgumentException("Metadata cannot be empty");
            if (buildKey32 == null || buildKey32.Length != 32)
                throw new ArgumentException("Build key must be 32 bytes");

            // Layer 1: Clone, scramble first 16 bytes (header magic/version), and permute full 4KB blocks
            byte[] buf = new byte[rawMetadata.Length];
            Buffer.BlockCopy(rawMetadata, 0, buf, 0, rawMetadata.Length);

            int headerLen = Math.Min(16, buf.Length);
            for (int i = 0; i < headerLen; i++)
                buf[i] ^= (byte)(buildKey32[i] ^ (0xA7 + i * 13));

            int fullBlocks = buf.Length / BlockSize;
            int[] perm = BuildBlockPermutation(fullBlocks, buildKey32);
            byte[] layer1 = new byte[buf.Length];
            for (int b = 0; b < fullBlocks; b++)
                Buffer.BlockCopy(buf, perm[b] * BlockSize, layer1, b * BlockSize, BlockSize);
            int remOffset = fullBlocks * BlockSize;
            if (remOffset < buf.Length)
                Buffer.BlockCopy(buf, remOffset, layer1, remOffset, buf.Length - remOffset);

            // Layer 2: Rolling SHA-256 CTR keystream XOR
            ApplyLayer2StreamInPlace(layer1, buildKey32);

            // Wrap with 12-byte custom container header (Magic + OriginalLen + Checksum)
            byte[] output = new byte[12 + layer1.Length];
            WriteUInt32(output, 0, ProtectedMagic);
            WriteUInt32(output, 4, (uint)rawMetadata.Length);
            WriteUInt32(output, 8, ComputeFnv1a(rawMetadata));
            Buffer.BlockCopy(layer1, 0, output, 12, layer1.Length);
            return output;
        }

        public static byte[] DecryptTwoLayer(byte[] protectedBytes, byte[] buildKey32)
        {
            if (protectedBytes == null || protectedBytes.Length < 12)
                throw new InvalidDataException("Invalid protected metadata container");
            uint magic = ReadUInt32(protectedBytes, 0);
            if (magic != ProtectedMagic)
                throw new InvalidDataException("Invalid metadata magic");

            int origLen = (int)ReadUInt32(protectedBytes, 4);
            uint expectedHash = ReadUInt32(protectedBytes, 8);
            if (origLen != protectedBytes.Length - 12)
                throw new InvalidDataException("Corrupted metadata length");

            byte[] work = new byte[origLen];
            Buffer.BlockCopy(protectedBytes, 12, work, 0, origLen);

            // Undo Layer 2: SHA-256 CTR stream
            ApplyLayer2StreamInPlace(work, buildKey32);

            // Undo Layer 1: Reverse 4KB block permutation & restore header magic
            int fullBlocks = origLen / BlockSize;
            int[] perm = BuildBlockPermutation(fullBlocks, buildKey32);
            byte[] restored = new byte[origLen];
            for (int b = 0; b < fullBlocks; b++)
                Buffer.BlockCopy(work, b * BlockSize, restored, perm[b] * BlockSize, BlockSize);
            int remOffset = fullBlocks * BlockSize;
            if (remOffset < origLen)
                Buffer.BlockCopy(work, remOffset, restored, remOffset, origLen - remOffset);

            int headerLen = Math.Min(16, restored.Length);
            for (int i = 0; i < headerLen; i++)
                restored[i] ^= (byte)(buildKey32[i] ^ (0xA7 + i * 13));

            if (ComputeFnv1a(restored) != expectedHash)
                throw new CryptographicException("Metadata integrity hash mismatch!");

            return restored;
        }

        private static int[] BuildBlockPermutation(int count, byte[] key)
        {
            int[] perm = new int[count];
            for (int i = 0; i < count; i++) perm[i] = i;
            ulong state = BitConverter.ToUInt64(key, 0) ^ BitConverter.ToUInt64(key, 8) ^ 0x9E3779B97F4A7C15UL;
            for (int i = count - 1; i > 0; i--)
            {
                state ^= state << 13;
                state ^= state >> 7;
                state ^= state << 17;
                int j = (int)(state % (ulong)(i + 1));
                int tmp = perm[i]; perm[i] = perm[j]; perm[j] = tmp;
            }
            return perm;
        }

        private static void ApplyLayer2StreamInPlace(byte[] data, byte[] key32)
        {
            byte[] ctrBlock = new byte[36];
            Buffer.BlockCopy(key32, 0, ctrBlock, 0, 32);
            using (var sha = SHA256.Create())
            {
                uint counter = 1;
                int offset = 0;
                while (offset < data.Length)
                {
                    WriteUInt32(ctrBlock, 32, counter++);
                    byte[] ks = sha.ComputeHash(ctrBlock);
                    int chunk = Math.Min(32, data.Length - offset);
                    for (int i = 0; i < chunk; i++)
                        data[offset + i] ^= ks[i];
                    offset += chunk;
                }
            }
        }

        private static uint ComputeFnv1a(byte[] data)
        {
            unchecked
            {
                uint h = 2166136261u;
                for (int i = 0; i < data.Length; i++)
                    h = (h ^ data[i]) * 16777619u;
                return h;
            }
        }

        private static void WriteUInt32(byte[] buf, int off, uint v)
        {
            buf[off] = (byte)(v & 0xFF);
            buf[off + 1] = (byte)((v >> 8) & 0xFF);
            buf[off + 2] = (byte)((v >> 16) & 0xFF);
            buf[off + 3] = (byte)((v >> 24) & 0xFF);
        }

        private static uint ReadUInt32(byte[] buf, int off)
        {
            return (uint)(buf[off] | (buf[off + 1] << 8) | (buf[off + 2] << 16) | (buf[off + 3] << 24));
        }
    }
}
