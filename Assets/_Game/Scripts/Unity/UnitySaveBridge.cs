using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Game4h15.Domain;
using Game4h15.Domain.Security;

namespace Game4h15.Unity
{
    /// <summary>
    /// Tamper-Evident Encrypted Save Repository:
    /// - Encrypts all Run &amp; Meta saves with AES-256-CBC + HMAC-SHA256 (SaveCryptoCodec) bound to device salt.
    /// - Strictly rejects plaintext JSON placed inside .dat files (prevents trivial encryption bypass!).
    /// - Recovers cleanly from .bak if primary .dat was truncated by an unexpected OS kill.
    /// - Performs one-time migration of legacy .json files, then deletes them cleanly.
    /// - Provides HasSave() so Title Screen only shows "CHƠI TIẾP" when a save actually exists!
    /// </summary>
    public static class UnitySaveBridge
    {
        private const string WebGlRunKey = "Game4h15_SaveV3_Enc";
        private const string WebGlMetaKey = "Game4h15_MetaV2_Enc";
        private const string LegacyWebGlRunKey = "Game4h15_SaveV2";
        private const string LegacyWebGlMetaKey = "Game4h15_MetaV1";

        private static string RunFilePath => Path.Combine(Application.persistentDataPath, "save_4h15_v3.dat");
        private static string LegacyRunFilePath => Path.Combine(Application.persistentDataPath, "save_4h15_v2.json");
        private static string MetaFilePath => Path.Combine(Application.persistentDataPath, "meta_4h15_v2.dat");
        private static string LegacyMetaFilePath => Path.Combine(Application.persistentDataPath, "meta_4h15_v1.json");

        private static string DeviceSalt
        {
            get
            {
                try
                {
                    string id = SystemInfo.deviceUniqueIdentifier;
                    return string.IsNullOrEmpty(id) ? "4h15-default-salt" : id;
                }
                catch { return "4h15-default-salt"; }
            }
        }

        public static bool HasSave()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return PlayerPrefs.HasKey(WebGlRunKey) || PlayerPrefs.HasKey(LegacyWebGlRunKey);
#else
            return File.Exists(RunFilePath) || File.Exists(RunFilePath + ".bak") || File.Exists(LegacyRunFilePath) ||
                   PlayerPrefs.HasKey(WebGlRunKey) || PlayerPrefs.HasKey(LegacyWebGlRunKey);
#endif
        }

        public static void Save(GameSessionController session)
        {
            if (session == null || SecurityTamperBus.IsSessionTainted) return;
            var payload = SaveSerializer.Capture(session);
            string plain = JsonUtility.ToJson(payload, false);
            string sealedEnvelope = SaveCryptoCodec.EncryptAndSign(plain, DeviceSalt);
            WriteAtomic(RunFilePath, WebGlRunKey, sealedEnvelope);
            SaveMeta(session.Meta);
        }

        public static void ClearRunSave()
        {
            try { if (File.Exists(RunFilePath)) File.Delete(RunFilePath); } catch { }
            try { if (File.Exists(RunFilePath + ".bak")) File.Delete(RunFilePath + ".bak"); } catch { }
            try { if (File.Exists(LegacyRunFilePath)) File.Delete(LegacyRunFilePath); } catch { }
            try
            {
                if (PlayerPrefs.HasKey(WebGlRunKey)) PlayerPrefs.DeleteKey(WebGlRunKey);
                if (PlayerPrefs.HasKey(LegacyWebGlRunKey)) PlayerPrefs.DeleteKey(LegacyWebGlRunKey);
                PlayerPrefs.Save();
            }
            catch { }
        }

        public static bool TryLoad(GameSessionController session)
        {
            if (session == null) return false;
            bool sawTamperedPrimary = false;

            foreach (var cand in EnumerateCandidates(RunFilePath, LegacyRunFilePath, WebGlRunKey, LegacyWebGlRunKey))
            {
                if (SaveCryptoCodec.TryDecryptAndVerify(cand.raw, DeviceSalt, out string json, out bool wasTampered,
                    allowLegacyPlaintext: cand.isLegacy, raiseTamperOnFailure: false))
                {
                    try
                    {
                        var payload = JsonUtility.FromJson<SavePayload>(json);
                        if (payload != null && payload.Stats != null)
                        {
                            SaveSerializer.RestoreStats(session, payload);
                            if (cand.isLegacy)
                            {
                                // One-time upgrade: re-encrypt to .dat and remove legacy plaintext file/key!
                                Save(session);
                                CleanupLegacy(LegacyRunFilePath, LegacyWebGlRunKey);
                            }
                            return true;
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"[4h15 Save] Load parse failed: {ex.Message}");
                    }
                }
                else if (wasTampered && !cand.isLegacy)
                {
                    sawTamperedPrimary = true;
                }
            }

            // Only flag tamper if ALL encrypted candidates failed verification (never taint when .bak cleanly recovered!)
            if (sawTamperedPrimary)
                SecurityTamperBus.Raise(TamperReason.SaveSignatureInvalid);
            return false;
        }

        public static void SaveMeta(MetaProfile meta)
        {
            if (meta == null || SecurityTamperBus.IsSessionTainted) return;
            meta.EnsureListsNonNull();
            string plain = JsonUtility.ToJson(meta, false);
            string sealedEnvelope = SaveCryptoCodec.EncryptAndSign(plain, DeviceSalt);
            WriteAtomic(MetaFilePath, WebGlMetaKey, sealedEnvelope);
        }

        public static MetaProfile LoadMeta()
        {
            foreach (var cand in EnumerateCandidates(MetaFilePath, LegacyMetaFilePath, WebGlMetaKey, LegacyWebGlMetaKey))
            {
                if (SaveCryptoCodec.TryDecryptAndVerify(cand.raw, DeviceSalt, out string json, out _,
                    allowLegacyPlaintext: cand.isLegacy, raiseTamperOnFailure: false))
                {
                    try
                    {
                        var loaded = JsonUtility.FromJson<MetaProfile>(json);
                        if (loaded != null)
                        {
                            loaded.EnsureListsNonNull();
                            if (cand.isLegacy)
                            {
                                SaveMeta(loaded);
                                CleanupLegacy(LegacyMetaFilePath, LegacyWebGlMetaKey);
                            }
                            return loaded;
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"[4h15 Meta] Load parse failed: {ex.Message}");
                    }
                }
            }
            return new MetaProfile();
        }

        private static void WriteAtomic(string path, string prefKey, string content)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            PlayerPrefs.SetString(prefKey, content);
            PlayerPrefs.Save();
#else
            try
            {
                string tmp = path + ".tmp";
                string bak = path + ".bak";
                File.WriteAllText(tmp, content);
                if (File.Exists(path))
                    File.Copy(path, bak, overwrite: true);
                if (File.Exists(path))
                    File.Delete(path);
                File.Move(tmp, path);
            }
            catch
            {
                PlayerPrefs.SetString(prefKey, content);
                PlayerPrefs.Save();
            }
#endif
        }

        private static void CleanupLegacy(string legacyPath, string legacyPrefKey)
        {
            try
            {
                if (File.Exists(legacyPath)) File.Delete(legacyPath);
            }
            catch { }
            try
            {
                if (PlayerPrefs.HasKey(legacyPrefKey))
                {
                    PlayerPrefs.DeleteKey(legacyPrefKey);
                    PlayerPrefs.Save();
                }
            }
            catch { }
        }

        private static IEnumerable<(string raw, bool isLegacy)> EnumerateCandidates(
            string primaryPath, string legacyPath, string prefKey, string legacyPrefKey)
        {
            var list = new List<(string raw, bool isLegacy)>();
#if !UNITY_WEBGL || UNITY_EDITOR
            foreach (var p in new[] { (primaryPath, false), (primaryPath + ".bak", false), (legacyPath, true) })
            {
                if (File.Exists(p.Item1))
                {
                    try
                    {
                        string text = File.ReadAllText(p.Item1);
                        if (!string.IsNullOrEmpty(text)) list.Add((text, p.Item2));
                    }
                    catch { }
                }
            }
#endif
            if (PlayerPrefs.HasKey(prefKey))
            {
                string s = PlayerPrefs.GetString(prefKey);
                if (!string.IsNullOrEmpty(s)) list.Add((s, false));
            }
            if (PlayerPrefs.HasKey(legacyPrefKey))
            {
                string s = PlayerPrefs.GetString(legacyPrefKey);
                if (!string.IsNullOrEmpty(s)) list.Add((s, true));
            }
            return list;
        }
    }
}
