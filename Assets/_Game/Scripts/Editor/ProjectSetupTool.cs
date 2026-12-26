#if UNITY_EDITOR
using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game4h15.Editor
{
    [InitializeOnLoad]
    public static class ProjectSetupTool
    {
        private const string SetupDoneKey = "Game4h15_AutoSetupV4_URP2D";
        private const string UrpSettingsDir = "Assets/_Game/Settings";
        private const string UrpAssetPath = "Assets/_Game/Settings/URP2D_4h15.asset";
        private const string UrpRendererPath = "Assets/_Game/Settings/URP2D_4h15_Renderer.asset";

        static ProjectSetupTool()
        {
            if (!SessionState.GetBool(SetupDoneKey, false))
            {
                SessionState.SetBool(SetupDoneKey, true);
                EditorApplication.delayCall += () =>
                {
                    ConfigureURP2DPipeline();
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

        [MenuItem("4h15/5. Enable URP 2D Render Pipeline (Fix Built-In Deprecation)")]
        public static void ConfigureURP2DPipeline()
        {
            if (GraphicsSettings.defaultRenderPipeline != null)
                return;

            try
            {
                if (!AssetDatabase.IsValidFolder(UrpSettingsDir))
                    AssetDatabase.CreateFolder("Assets/_Game", "Settings");

                var urpAsset = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(UrpAssetPath);
                if (urpAsset == null)
                {
                    Type renderer2DType = FindTypeAcrossAssemblies("UnityEngine.Rendering.Universal.Renderer2DData");
                    Type urpAssetType = FindTypeAcrossAssemblies("UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset");
                    Type scriptableRendererDataType = FindTypeAcrossAssemblies("UnityEngine.Rendering.Universal.ScriptableRendererData");
                    if (renderer2DType == null || urpAssetType == null || scriptableRendererDataType == null)
                    {
                        Debug.LogWarning("[4h15] URP 2D package types not loaded yet; skipping URP asset creation.");
                        return;
                    }

                    UnityEngine.Object rendererData = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(UrpRendererPath);
                    if (rendererData == null)
                    {
                        rendererData = ScriptableObject.CreateInstance(renderer2DType);
                        Type ppType = FindTypeAcrossAssemblies("UnityEngine.Rendering.Universal.PostProcessData");
                        MethodInfo getDefaultPp = ppType?.GetMethod("GetDefaultPostProcessData", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                        if (getDefaultPp != null)
                        {
                            object ppData = getDefaultPp.Invoke(null, null);
                            FieldInfo ppField = renderer2DType.GetField("postProcessData", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                            PropertyInfo ppProp = renderer2DType.GetProperty("postProcessData", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                            if (ppProp != null && ppProp.CanWrite) ppProp.SetValue(rendererData, ppData, null);
                            else ppField?.SetValue(rendererData, ppData);
                        }

                        AssetDatabase.CreateAsset(rendererData, UrpRendererPath);

                        Type reloaderType = FindTypeAcrossAssemblies("UnityEngine.Rendering.ResourceReloader");
                        MethodInfo reloadMethod = reloaderType?.GetMethod("ReloadAllNullIn", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(UnityEngine.Object), typeof(string) }, null);
                        reloadMethod?.Invoke(null, new object[] { rendererData, "Packages/com.unity.render-pipelines.universal" });
                    }

                    MethodInfo createMethod = urpAssetType.GetMethod("Create", BindingFlags.Static | BindingFlags.Public, null, new[] { scriptableRendererDataType }, null);
                    if (createMethod != null)
                    {
                        urpAsset = createMethod.Invoke(null, new object[] { rendererData }) as RenderPipelineAsset;
                        if (urpAsset != null)
                            AssetDatabase.CreateAsset(urpAsset, UrpAssetPath);
                    }
                }

                if (urpAsset != null)
                {
                    GraphicsSettings.defaultRenderPipeline = urpAsset;
                    AssetDatabase.SaveAssets();
                    Debug.Log($"[4h15] Assigned URP 2D Render Pipeline ({UrpAssetPath}) to GraphicsSettings.defaultRenderPipeline.");
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[4h15] Could not auto-configure URP 2D pipeline: {ex.Message}");
            }
        }

        private static Type FindTypeAcrossAssemblies(string fullTypeName)
        {
            // Use Unity TypeCache & explicit assembly names instead of AppDomain.GetAssemblies() (fixes Unity 6.7 UAC0005!)
            foreach (var t in TypeCache.GetTypesDerivedFrom<ScriptableObject>())
            {
                if (t.FullName == fullTypeName) return t;
            }
            return Type.GetType($"{fullTypeName}, Unity.RenderPipelines.Core.Runtime", throwOnError: false)
                ?? Type.GetType($"{fullTypeName}, Unity.RenderPipelines.Universal.Runtime", throwOnError: false)
                ?? Type.GetType($"{fullTypeName}, Unity.RenderPipelines.Universal.2D.Runtime", throwOnError: false)
                ?? Type.GetType(fullTypeName, throwOnError: false);
        }
    }
}
#endif
