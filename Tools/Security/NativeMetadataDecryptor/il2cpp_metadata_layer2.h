#pragma once
/**
 * 4h15 Native C++ 2-Layer global-metadata.dat Decryptor
 * Exact byte-for-byte inverse of Game4h15.Domain.Security.MetadataTwoLayerCipher.EncryptTwoLayer(raw, buildKey32)
 *
 * Integration Guide (Unity 6.7 LTS IL2CPP):
 *   1. Open <UnityEditor>/Data/il2cpp/libil2cpp/vm/MetadataLoader.cpp
 *   2. Include this header and invoke game4h15::DecryptTwoLayerMetadata(input, len, key32, outRaw)
 *      right after loading global-metadata.dat, BEFORE Unity checks 0xFAB11BAF.
 *   3. Enable "4h15 -> Security -> Toggle 2-Layer global-metadata.dat Encryption" before Release build.
 *
 * Container Format (matches MetadataTwoLayerCipher.cs):
 *   Header (12 bytes):
 *     [0..3]   Magic (uint32 LE) = 0x34483135u
 *     [4..7]   Original payload length (uint32 LE)
 *     [8..11]  FNV-1a 32-bit integrity hash of original unencrypted metadata (uint32 LE)
 *   Body:
 *     Layer 2: SHA-256 CTR stream (SHA256(key32 || uint32 LE counter), counter = 1, 2, ...)
 *     Layer 1: 4KB Fisher-Yates block permutation (xorshift64) + 16-byte header XOR (key32[i] ^ (0xA7 + i*13))
 */

#include <cstdint>
#include <cstring>
#include <utility>
#include <vector>

namespace game4h15 {

static constexpr uint32_t kProtectedMagic = 0x34483135u;
static constexpr uint32_t kHeaderSize = 12;
static constexpr uint32_t kBlockSize = 4096;

static inline uint32_t ReadU32LE(const uint8_t* p) {
    return static_cast<uint32_t>(p[0])
        | (static_cast<uint32_t>(p[1]) << 8)
        | (static_cast<uint32_t>(p[2]) << 16)
        | (static_cast<uint32_t>(p[3]) << 24);
}

static inline uint64_t ReadU64LE(const uint8_t* p) {
    return static_cast<uint64_t>(ReadU32LE(p))
        | (static_cast<uint64_t>(ReadU32LE(p + 4)) << 32);
}

static inline void WriteU32LE(uint8_t* p, uint32_t v) {
    p[0] = static_cast<uint8_t>(v & 0xFFu);
    p[1] = static_cast<uint8_t>((v >> 8) & 0xFFu);
    p[2] = static_cast<uint8_t>((v >> 16) & 0xFFu);
    p[3] = static_cast<uint8_t>((v >> 24) & 0xFFu);
}

static inline uint32_t RotR(uint32_t x, uint32_t n) { return (x >> n) | (x << (32 - n)); }

// Self-contained FIPS 180-4 SHA-256 for 36-byte CTR blocks (zero external OpenSSL/CommonCrypto dependency)
static inline void Sha256_36(const uint8_t msg[36], uint8_t digest[32]) {
    static constexpr uint32_t K[64] = {
        0x428a2f98u,0x71374491u,0xb5c0fbcfu,0xe9b5dba5u,0x3956c25bu,0x59f111f1u,0x923f82a4u,0xab1c5ed5u,
        0xd807aa98u,0x12835b01u,0x243185beu,0x550c7dc3u,0x72be5d74u,0x80deb1feu,0x9bdc06a7u,0xc19bf174u,
        0xe49b69c1u,0xefbe4786u,0x0fc19dc6u,0x240ca1ccu,0x2de92c6fu,0x4a7484aau,0x5cb0a9dcu,0x76f988dau,
        0x983e5152u,0xa831c66du,0xb00327c8u,0xbf597fc7u,0xc6e00bf3u,0xd5a79147u,0x06ca6351u,0x14292967u,
        0x27b70a85u,0x2e1b2138u,0x4d2c6dfcu,0x53380d13u,0x650a7354u,0x766a0abbu,0x81c2c92eu,0x92722c85u,
        0xa2bfe8a1u,0xa81a664bu,0xc24b8b70u,0xc76c51a3u,0xd192e819u,0xd6990624u,0xf40e3585u,0x106aa070u,
        0x19a4c116u,0x1e376c08u,0x2748774cu,0x34b0bcb5u,0x391c0cb3u,0x4ed8aa4au,0x5b9cca4fu,0x682e6ff3u,
        0x748f82eeu,0x78a5636fu,0x84c87814u,0x8cc70208u,0x90beffafu,0xa4506cebu,0xbef9a3f7u,0xc67178f2u
    };
    uint8_t block[64];
    std::memset(block, 0, sizeof(block));
    std::memcpy(block, msg, 36);
    block[36] = 0x80;
    // Bit length = 36 * 8 = 288 = 0x0120 in big-endian at block[62..63]
    block[62] = 0x01;
    block[63] = 0x20;

    uint32_t w[64];
    for (int i = 0; i < 16; ++i) {
        w[i] = (static_cast<uint32_t>(block[i * 4]) << 24)
             | (static_cast<uint32_t>(block[i * 4 + 1]) << 16)
             | (static_cast<uint32_t>(block[i * 4 + 2]) << 8)
             | static_cast<uint32_t>(block[i * 4 + 3]);
    }
    for (int i = 16; i < 64; ++i) {
        uint32_t s0 = RotR(w[i - 15], 7) ^ RotR(w[i - 15], 18) ^ (w[i - 15] >> 3);
        uint32_t s1 = RotR(w[i - 2], 17) ^ RotR(w[i - 2], 19) ^ (w[i - 2] >> 10);
        w[i] = w[i - 16] + s0 + w[i - 7] + s1;
    }

    uint32_t h[8] = {
        0x6a09e667u,0xbb67ae85u,0x3c6ef372u,0xa54ff53au,
        0x510e527fu,0x9b05688cu,0x1f83d9abu,0x5be0cd19u
    };
    uint32_t a = h[0], b = h[1], c = h[2], d = h[3], e = h[4], f = h[5], g = h[6], hh = h[7];
    for (int i = 0; i < 64; ++i) {
        uint32_t S1 = RotR(e, 6) ^ RotR(e, 11) ^ RotR(e, 25);
        uint32_t ch = (e & f) ^ ((~e) & g);
        uint32_t t1 = hh + S1 + ch + K[i] + w[i];
        uint32_t S0 = RotR(a, 2) ^ RotR(a, 13) ^ RotR(a, 22);
        uint32_t maj = (a & b) ^ (a & c) ^ (b & c);
        uint32_t t2 = S0 + maj;
        hh = g; g = f; f = e; e = d + t1;
        d = c; c = b; b = a; a = t1 + t2;
    }
    h[0] += a; h[1] += b; h[2] += c; h[3] += d; h[4] += e; h[5] += f; h[6] += g; h[7] += hh;
    for (int i = 0; i < 8; ++i) {
        digest[i * 4]     = static_cast<uint8_t>((h[i] >> 24) & 0xFFu);
        digest[i * 4 + 1] = static_cast<uint8_t>((h[i] >> 16) & 0xFFu);
        digest[i * 4 + 2] = static_cast<uint8_t>((h[i] >> 8) & 0xFFu);
        digest[i * 4 + 3] = static_cast<uint8_t>(h[i] & 0xFFu);
    }
}

static inline uint32_t Fnv1a32(const uint8_t* data, size_t len) {
    uint32_t h = 2166136261u;
    for (size_t i = 0; i < len; ++i) {
        h ^= data[i];
        h *= 16777619u;
    }
    return h;
}

static inline bool DecryptTwoLayerMetadata(
    const uint8_t* input, size_t inputLen, const uint8_t key32[32], std::vector<uint8_t>& outRaw)
{
    if (!input || !key32 || inputLen < kHeaderSize) return false;
    if (ReadU32LE(input) != kProtectedMagic) return false;

    const uint32_t origLen = ReadU32LE(input + 4);
    const uint32_t expectedHash = ReadU32LE(input + 8);
    if (inputLen != static_cast<size_t>(kHeaderSize) + origLen) return false;

    // Undo Layer 2: SHA-256 CTR rolling keystream XOR
    std::vector<uint8_t> work(input + kHeaderSize, input + kHeaderSize + origLen);
    uint8_t ctrBlock[36];
    std::memcpy(ctrBlock, key32, 32);
    uint32_t counter = 1;
    size_t offset = 0;
    uint8_t ks[32];
    while (offset < origLen) {
        WriteU32LE(ctrBlock + 32, counter++);
        Sha256_36(ctrBlock, ks);
        size_t chunk = (origLen - offset) < 32 ? (origLen - offset) : 32;
        for (size_t i = 0; i < chunk; ++i)
            work[offset + i] ^= ks[i];
        offset += chunk;
    }

    // Undo Layer 1: Reverse 4KB block permutation & restore 16-byte header
    outRaw.assign(work.begin(), work.end());
    const uint32_t fullBlocks = origLen / kBlockSize;
    if (fullBlocks > 1) {
        std::vector<uint32_t> perm(fullBlocks);
        for (uint32_t i = 0; i < fullBlocks; ++i) perm[i] = i;
        uint64_t state = ReadU64LE(key32) ^ ReadU64LE(key32 + 8) ^ 0x9E3779B97F4A7C15ULL;
        for (uint32_t i = fullBlocks - 1; i > 0; --i) {
            state ^= state << 13;
            state ^= state >> 7;
            state ^= state << 17;
            uint32_t j = static_cast<uint32_t>(state % (static_cast<uint64_t>(i) + 1ULL));
            std::swap(perm[i], perm[j]);
        }
        for (uint32_t b = 0; b < fullBlocks; ++b) {
            std::memcpy(
                outRaw.data() + static_cast<size_t>(perm[b]) * kBlockSize,
                work.data() + static_cast<size_t>(b) * kBlockSize,
                kBlockSize);
        }
    }

    size_t hdrLen = origLen < 16 ? origLen : 16;
    for (size_t i = 0; i < hdrLen; ++i) {
        outRaw[i] ^= static_cast<uint8_t>(key32[i] ^ static_cast<uint8_t>(0xA7 + i * 13));
    }

    return Fnv1a32(outRaw.data(), outRaw.size()) == expectedHash;
}

} // namespace game4h15
