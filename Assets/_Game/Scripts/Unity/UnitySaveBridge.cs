using System.IO;
using UnityEngine;
using Game4h15.Domain;

namespace Game4h15.Unity
{
    public static class UnitySaveBridge
    {
        private const string WebGlKey = "Game4h15_SaveV1";
        private static string SaveFilePath => Path.Combine(Application.persistentDataPath, "save_4h15.json");

        public static void Save(GameSessionController session)
        {
            if (session == null) return;
            var payload = SaveSerializer.Capture(session);
            string json = JsonUtility.ToJson(payload, true);

#if UNITY_WEBGL && !UNITY_EDITOR
            PlayerPrefs.SetString(WebGlKey, json);
            PlayerPrefs.Save();
#else
            try
            {
                File.WriteAllText(SaveFilePath, json);
            }
            catch
            {
                PlayerPrefs.SetString(WebGlKey, json);
                PlayerPrefs.Save();
            }
#endif
        }

        public static bool TryLoad(GameSessionController session)
        {
            if (session == null) return false;
            string json = null;

#if UNITY_WEBGL && !UNITY_EDITOR
            if (PlayerPrefs.HasKey(WebGlKey))
                json = PlayerPrefs.GetString(WebGlKey);
#else
            if (File.Exists(SaveFilePath))
            {
                try { json = File.ReadAllText(SaveFilePath); } catch { }
            }
            if (string.IsNullOrEmpty(json) && PlayerPrefs.HasKey(WebGlKey))
                json = PlayerPrefs.GetString(WebGlKey);
#endif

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
    }
}
