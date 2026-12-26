using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game4h15.Unity
{
#if UNITY_6000_7_OR_NEWER
    [global::Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class AssetRegistry
    {
        private static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, AudioClip> AudioCache = new Dictionary<string, AudioClip>();
        private static Font _bodyFont;
        private static Sprite _fallbackSprite;
        private static Texture2D _fallbackTex;
        private static readonly List<Sprite> OwnedRuntimeSprites = new List<Sprite>();
        private static bool _hookedFontRebuild;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            if (_hookedFontRebuild)
            {
                Font.textureRebuilt -= OnFontTextureRebuilt;
                _hookedFontRebuild = false;
            }
            for (int i = 0; i < OwnedRuntimeSprites.Count; i++)
            {
                if (OwnedRuntimeSprites[i] != null)
                    UnityEngine.Object.Destroy(OwnedRuntimeSprites[i]);
            }
            OwnedRuntimeSprites.Clear();
            if (_fallbackSprite != null) UnityEngine.Object.Destroy(_fallbackSprite);
            if (_fallbackTex != null) UnityEngine.Object.Destroy(_fallbackTex);
            SpriteCache.Clear();
            AudioCache.Clear();
            _bodyFont = null;
            _fallbackSprite = null;
            _fallbackTex = null;
        }

        /// <summary>
        /// Unified Vietnamese 12px Pixel Font (FusionPixel-12px) used at strict integer multiples (12px / 24px / 48px)
        /// across titles, headings, lottery numbers, buttons, and dialogues for 100% visual consistency.
        /// </summary>
        public static Font TitleFont => BodyFont;

        /// <summary>
        /// Unified Vietnamese Heading Pixel Font (FusionPixel-12px @ 24px, exact 2x integer scale).
        /// </summary>
        public static Font HeadingFont => BodyFont;

        /// <summary>
        /// Crisp Vietnamese Body Pixel Font (FusionPixel-12px @ 12px native, 24px heading/digits, 48px logo).
        /// Every stacked Vietnamese diacritic (Ổ/Ồ, Ở/Ờ, Ử/Ừ, Ể/Ề, Ả/À) is 100% distinct and consistent!
        /// </summary>
        public static Font BodyFont
        {
            get
            {
                EnsureFontRebuildHook();
                if (_bodyFont == null)
                {
                    _bodyFont = Resources.Load<Font>("Fonts/FusionPixel-12px");
                    if (_bodyFont == null)
                        _bodyFont = Resources.Load<Font>("Fonts/Silkscreen-Regular");
                    if (_bodyFont == null)
                        _bodyFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    EnforcePointFilter(_bodyFont);
                }
                return _bodyFont;
            }
        }

        private static void EnsureFontRebuildHook()
        {
            if (_hookedFontRebuild) return;
            _hookedFontRebuild = true;
            Font.textureRebuilt += OnFontTextureRebuilt;
            Application.quitting += UnhookOnQuit;
        }

        private static void UnhookOnQuit()
        {
            if (_hookedFontRebuild)
            {
                Font.textureRebuilt -= OnFontTextureRebuilt;
                _hookedFontRebuild = false;
            }
            Application.quitting -= UnhookOnQuit;
        }

        private static void OnFontTextureRebuilt(Font rebuiltFont)
        {
            EnforcePointFilter(rebuiltFont);
        }

        private static void EnforcePointFilter(Font font)
        {
            if (font != null && font.material != null && font.material.mainTexture != null)
            {
                font.material.mainTexture.filterMode = FilterMode.Point;
            }
        }

        public static Sprite LoadSprite(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath)) return GetFallbackSprite();
            if (SpriteCache.TryGetValue(resourcePath, out var cached) && cached != null)
                return cached;

            // Prefer pre-imported Sprite assets (preserves 9-slice borders with zero duplicate runtime allocation!)
            Sprite sprite = Resources.Load<Sprite>(resourcePath);
            if (sprite != null)
            {
                if (sprite.texture != null)
                {
                    sprite.texture.filterMode = FilterMode.Point;
                    sprite.texture.wrapMode = TextureWrapMode.Clamp;
                }
            }
            else
            {
                bool is9Slice = resourcePath.IndexOf("Sprites/UI/ui_", StringComparison.OrdinalIgnoreCase) >= 0;
                var tex = Resources.Load<Texture2D>(resourcePath);
                if (tex != null)
                {
                    tex.filterMode = FilterMode.Point;
                    tex.wrapMode = TextureWrapMode.Clamp;
                    Vector4 border = is9Slice ? new Vector4(8f, 8f, 8f, 8f) : Vector4.zero;
                    sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 16f, 0, SpriteMeshType.FullRect, border);
                    OwnedRuntimeSprites.Add(sprite);
                }
            }

            if (sprite == null) sprite = GetFallbackSprite();
            SpriteCache[resourcePath] = sprite;
            return sprite;
        }

        public static AudioClip LoadAudio(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath)) return null;
            if (AudioCache.TryGetValue(resourcePath, out var cached))
                return cached;

            var clip = Resources.Load<AudioClip>(resourcePath);
            AudioCache[resourcePath] = clip;
            return clip;
        }

        private static Sprite GetFallbackSprite()
        {
            if (_fallbackSprite == null)
            {
                _fallbackTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                _fallbackTex.filterMode = FilterMode.Point;
                var px = new Color32(236, 218, 176, 255);
                _fallbackTex.SetPixels32(new[] { px, px, px, px });
                _fallbackTex.Apply();
                _fallbackSprite = Sprite.Create(_fallbackTex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 16f);
            }
            return _fallbackSprite;
        }
    }
}
