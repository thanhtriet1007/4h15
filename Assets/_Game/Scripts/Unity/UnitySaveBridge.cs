using System.IO;
using UnityEngine;
using Game4h15.Domain;

namespace Game4h15.Unity
{
    public static class UnitySaveBridge
    {
        private const string WebGlRunKey = "Game4h15_SaveV2";
        private const string WebGlMetaKey = "Game4h15_MetaV1";
        private static string RunFilePath => Path.Combine(Application.persistentDataPath, "save_4h15_v2.json");
        private static string MetaFilePath => Path.Combine(Application.persistentDataPath, "meta_4h15_v1.json");

        public static void Save(GameSessionController session)
        {
            if (session == null) return;
            var payload = SaveSerializer.Capture(session);
            WriteJson(RunFilePath, WebGlRunKey, JsonUtility.ToJson(payload, true));
            SaveMeta(session.Meta);
        }

        public static bool TryLoad(GameSessionController session)
        {
            if (session == null) return false;
            string json = ReadJson(RunFilePath, WebGlRunKey);
            if (string.IsNullOrEmpty(json)) return false;
            try
            {
                var payload = JsonUtility.FromJson<SavePayload>(json);
                if (payload != null && payload.Stats != null)
                {
                    SaveSerializer.RestoreStats(session, payload);
                    return true;
                }
            }
            catch { }
            return false;
        }

        public static void SaveMeta(MetaProfile meta)
        {
            if (meta == null) return;
            WriteJson(MetaFilePath, WebGlMetaKey, JsonUtility.ToJson(meta, true));
        }

        public static MetaProfile LoadMeta()
        {
            string json = ReadJson(MetaFilePath, WebGlMetaKey);
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    var loaded = JsonUtility.FromJson<MetaProfile>(json);
                    if (loaded != null) return loaded;
                }
                catch { }
            }
            return new MetaProfile();
        }

        private static void WriteJson(string path, string prefKey, string json)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            PlayerPrefs.SetString(prefKey, json);
            PlayerPrefs.Save();
#else
            try { File.WriteAllText(path, json); }
            catch
            {
                PlayerPrefs.SetString(prefKey, json);
                PlayerPrefs.Save();
            }
#endif
        }

        private static string ReadJson(string path, string prefKey)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return PlayerPrefs.HasKey(prefKey) ? PlayerPrefs.GetString(prefKey) : null;
#else
            if (File.Exists(path))
            {
                try { return File.ReadAllText(path); } catch { }
            }
            return PlayerPrefs.HasKey(prefKey) ? PlayerPrefs.GetString(prefKey) : null;
#endif
        }
    }
}
