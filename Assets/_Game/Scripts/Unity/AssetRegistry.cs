using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game4h15.Unity
{
    public static class AssetRegistry
    {
        private static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, AudioClip> AudioCache = new Dictionary<string, AudioClip>();
        private static Font _bodyFont;
        private static Font _headingFont;
        private static Font _titleFont;
        private static Sprite _fallbackSprite;
        private static bool _hookedFontRebuild;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            if (_hookedFontRebuild)
            {
                Font.textureRebuilt -= OnFontTextureRebuilt;
                _hookedFontRebuild = false;
            }
            SpriteCache.Clear();
            AudioCache.Clear();
            _bodyFont = null;
            _headingFont = null;
            _titleFont = null;
            _fallbackSprite = null;
        }

        /// <summary>
        /// Pure ASCII / Lottery Digit Stamp font (Silkscreen-Regular, exact 8px multiples: 16/24/32/48).
        /// </summary>
        public static Font TitleFont
        {
            get
            {
                EnsureFontRebuildHook();
                if (_titleFont == null)
                {
                    _titleFont = Resources.Load<Font>("Fonts/Silkscreen-Regular");
                    if (_titleFont == null)
                        _titleFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    EnforcePointFilter(_titleFont);
                }
                return _titleFont;
            }
        }

        /// <summary>
        /// Crisp Vietnamese Heading Pixel Font (FusionPixel-10px @ 20px, exact 2x).
        /// Distinct Vietnamese tone marks (hỏi vs huyền) and strong visual hierarchy over body text.
        /// </summary>
        public static Font HeadingFont
        {
            get
            {
                EnsureFontRebuildHook();
                if (_headingFont == null)
                {
                    _headingFont = Resources.Load<Font>("Fonts/FusionPixel-10px");
                    if (_headingFont == null)
                        _headingFont = BodyFont;
                    EnforcePointFilter(_headingFont);
                }
                return _headingFont;
            }
        }

        /// <summary>
        /// Crisp Vietnamese Body Pixel Font (FusionPixel-12px @ 12px native, 48px for logo).
        /// Every stacked Vietnamese diacritic (Ổ/Ồ, Ở/Ờ, Ử/Ừ, Ể/Ề, Ả/À) is 100% distinct!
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
                        _bodyFont = TitleFont;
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

            bool is9Slice = resourcePath.IndexOf("Sprites/UI/ui_", StringComparison.OrdinalIgnoreCase) >= 0;
            var tex = Resources.Load<Texture2D>(resourcePath);
            Sprite sprite = null;

            if (tex != null)
            {
                tex.filterMode = FilterMode.Point;
                tex.wrapMode = TextureWrapMode.Clamp;
                Vector4 border = is9Slice ? new Vector4(8f, 8f, 8f, 8f) : Vector4.zero;
                sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 16f, 0, SpriteMeshType.FullRect, border);
            }
            else
            {
                sprite = Resources.Load<Sprite>(resourcePath);
                if (sprite != null && sprite.texture != null)
                    sprite.texture.filterMode = FilterMode.Point;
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
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Point;
                var px = new Color32(236, 218, 176, 255);
                tex.SetPixels32(new[] { px, px, px, px });
                tex.Apply();
                _fallbackSprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 16f);
            }
            return _fallbackSprite;
        }
    }
}
