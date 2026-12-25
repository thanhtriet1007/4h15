#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

namespace Game4h15.Editor
{
    [InitializeOnLoad]
    public static class ProjectSetupTool
    {
        private const string SetupDoneKey = "Game4h15_AutoSetupV3_PixelFonts";

        static ProjectSetupTool()
        {
            if (!SessionState.GetBool(SetupDoneKey, false))
            {
                SessionState.SetBool(SetupDoneKey, true);
                EditorApplication.delayCall += () =>
                {
                    ConfigureProjectDefaults();
                    ConfigurePixelFonts();
                    ConfigureAllPixelArtSprites();
                };
            }
        }

        [MenuItem("4h15/1. Configure Project Settings (Mobile + WebGL + IL2CPP)")]
        public static void ConfigureProjectDefaults()
        {
            PlayerSettings.companyName = "4h15 Studio";
            PlayerSettings.productName = "4h15";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.studio4h15.mekonglottery");
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS, "com.studio4h15.mekonglottery");
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "com.studio4h15.mekonglottery");
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.Android, ManagedStrippingLevel.High);
            PlayerSettings.SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.iOS, ManagedStrippingLevel.High);
            PlayerSettings.SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.Standalone, ManagedStrippingLevel.High);
            PlayerSettings.SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.WebGL, ManagedStrippingLevel.High);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.statusBarHidden = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.iOS.deferSystemGesturesMode = UnityEngine.iOS.SystemGestureDeferMode.BottomEdge | UnityEngine.iOS.SystemGestureDeferMode.TopEdge;
            PlayerSettings.Android.renderOutsideSafeArea = true;
        }

        [MenuItem("4h15/2. Configure Pixel Fonts (HintedRaster Crisp)")]
        public static void ConfigurePixelFonts()
        {
            string[] guids = AssetDatabase.FindAssets("t:Font", new[] { "Assets/Resources/Fonts" });
            int updated = 0;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TrueTypeFontImporter;
                if (importer == null) continue;

                if (importer.fontRenderingMode != FontRenderingMode.HintedRaster)
                {
                    importer.fontRenderingMode = FontRenderingMode.HintedRaster;
                    importer.SaveAndReimport();
                    updated++;
                }
            }
            Debug.Log($"[4h15] Configured {updated}/{guids.Length} Pixel Fonts to HintedRaster (no blur).");
        }

        [MenuItem("4h15/3. Configure All Pixel Art Sprites & 9-Slice Borders")]
        public static void ConfigureAllPixelArtSprites()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/Sprites" });
            int updated = 0;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                bool is9Slice = path.IndexOf("Sprites/UI/ui_", StringComparison.OrdinalIgnoreCase) >= 0;
                Vector4 targetBorder = is9Slice ? new Vector4(8, 8, 8, 8) : Vector4.zero;

                bool changed = false;
                if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; changed = true; }
                if (importer.filterMode != FilterMode.Point) { importer.filterMode = FilterMode.Point; changed = true; }
                if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
                if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
                if (Mathf.Abs(importer.spritePixelsPerUnit - 16f) > 0.01f) { importer.spritePixelsPerUnit = 16f; changed = true; }
                if (importer.spriteBorder != targetBorder) { importer.spriteBorder = targetBorder; changed = true; }

                if (changed)
                {
                    importer.SaveAndReimport();
                    updated++;
                }
            }
            Debug.Log($"[4h15] Pixel Art & 9-Slice Sprite check complete: updated {updated}/{guids.Length} sprites.");
        }
    }
}
#endif
