#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Game4h15.Editor
{
    [InitializeOnLoad]
    public static class ProjectSetupTool
    {
        private const string SetupDoneKey = "Game4h15_AutoSetupV1";

        static ProjectSetupTool()
        {
            if (!SessionState.GetBool(SetupDoneKey, false))
            {
                SessionState.SetBool(SetupDoneKey, true);
                EditorApplication.delayCall += ConfigureProjectDefaults;
            }
        }

        [MenuItem("4h15/1. Configure Project Settings (Mobile + WebGL)")]
        public static void ConfigureProjectDefaults()
        {
            PlayerSettings.companyName = "4h15 Studio";
            PlayerSettings.productName = "4h15";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.runInBackground = true;
            Debug.Log("[4h15] Configured PlayerSettings for Mobile Landscape & itch.io WebGL.");
        }

        [MenuItem("4h15/2. Configure All Pixel Art Sprites (Point Filter)")]
        public static void ConfigureAllPixelArtSprites()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/Sprites" });
            int updated = 0;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                bool changed = false;
                if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; changed = true; }
                if (importer.filterMode != FilterMode.Point) { importer.filterMode = FilterMode.Point; changed = true; }
                if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
                if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
                if (Mathf.Abs(importer.spritePixelsPerUnit - 16f) > 0.01f) { importer.spritePixelsPerUnit = 16f; changed = true; }

                if (changed)
                {
                    importer.SaveAndReimport();
                    updated++;
                }
            }
            Debug.Log($"[4h15] Pixel Art Sprite check complete: updated {updated}/{guids.Length} sprites.");
        }

        [MenuItem("4h15/3. Verify All Resources Assets")]
        public static void VerifyResources()
        {
            string[] requiredSprites =
            {
                "Sprites/Backgrounds/bg_morning", "Sprites/Backgrounds/bg_noon",
                "Sprites/Backgrounds/bg_sunset_415", "Sprites/Backgrounds/bg_night_occult",
                "Sprites/Props/altar_normal", "Sprites/Props/altar_blessed",
                "Sprites/Props/altar_warning", "Sprites/Props/altar_cursed",
                "Sprites/Props/radio_idle", "Sprites/Props/radio_broadcast",
                "Sprites/Props/ticket_TD", "Sprites/Props/ticket_SH",
                "Sprites/NPC/npc_coba", "Sprites/NPC/npc_ghema", "Sprites/NPC/npc_trunguy"
            };
            int missing = 0;
            foreach (var p in requiredSprites)
            {
                if (Resources.Load<Texture2D>(p) == null)
                {
                    Debug.LogError($"[4h15] Missing sprite in Resources: {p}");
                    missing++;
                }
            }
            Debug.Log(missing == 0 ? "[4h15] All core Resources verified OK!" : $"[4h15] Found {missing} missing assets!");
        }
    }
}
#endif
