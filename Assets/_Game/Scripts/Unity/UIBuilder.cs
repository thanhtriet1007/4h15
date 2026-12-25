using System;
using UnityEngine;
using UnityEngine.UI;

namespace Game4h15.Unity
{
    public enum PixelBoxStyle
    {
        Wood = 0,
        DeskMat = 1,
        Paper = 2,
        SpeechBubble = 3,
        DarkLedger = 4,
        Danger = 5
    }

    public enum PixelButtonStyle
    {
        Wood = 0,
        RedLacquer = 1,
        Gold = 2,
        LeafGreen = 3,
        PaperTag = 4
    }

    public static class UIPalette
    {
        public static readonly Color WoodDark = new Color(0.168f, 0.102f, 0.078f, 1f);
        public static readonly Color WoodMid = new Color(0.306f, 0.184f, 0.133f, 1f);
        public static readonly Color WoodLight = new Color(0.478f, 0.306f, 0.212f, 1f);
        public static readonly Color LacquerRed = new Color(0.690f, 0.125f, 0.149f, 1f);
        public static readonly Color LacquerDark = new Color(0.361f, 0.063f, 0.086f, 1f);
        public static readonly Color Gold = new Color(0.878f, 0.659f, 0.188f, 1f);
        public static readonly Color GoldBright = new Color(1.000f, 0.894f, 0.478f, 1f);
        public static readonly Color Paper = new Color(0.925f, 0.855f, 0.690f, 1f);
        public static readonly Color PaperLight = new Color(0.980f, 0.941f, 0.839f, 1f);
        public static readonly Color Ink = new Color(0.165f, 0.118f, 0.102f, 1f);
        public static readonly Color InkSoft = new Color(0.340f, 0.250f, 0.200f, 1f);
        public static readonly Color OccultGlow = new Color(0.267f, 0.925f, 0.722f, 1f);
        public static readonly Color OccultDark = new Color(0.047f, 0.110f, 0.118f, 0.96f);
        public static readonly Color DangerRed = new Color(0.918f, 0.267f, 0.243f, 1f);
        public static readonly Color SafeGreen = new Color(0.320f, 0.680f, 0.360f, 1f);
        public static readonly Color UVPurple = new Color(0.659f, 0.361f, 1.000f, 1f);
        public static readonly Color DarkOverlay = new Color(0.05f, 0.035f, 0.04f, 0.86f);
    }

    /// <summary>
    /// Pixel-aligned 9-slice UI factory designed for a 960x540 (2x integer of 480x270) Canvas.
    /// Strictly uses integer pixel font multiples (Tiny5: 16/24/32, VT323: 18/20/24/28) and crisp 1px pixel shadows.
    /// </summary>
    public static class UIBuilder
    {
        public static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return rt;
        }

        public static Image CreateSprite(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, string spritePath, bool preserveAspect = true, Color? tint = null)
        {
            var rt = CreateRect(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = AssetRegistry.LoadSprite(spritePath);
            img.type = Image.Type.Simple;
            img.preserveAspect = preserveAspect;
            img.color = tint ?? Color.white;
            return img;
        }

        public static Image CreatePixelBox(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, PixelBoxStyle style, Color? tint = null)
        {
            string path;
            switch (style)
            {
                case PixelBoxStyle.DeskMat: path = "Sprites/UI/ui_panel_deskmat"; break;
                case PixelBoxStyle.Paper: path = "Sprites/UI/ui_panel_paper"; break;
                case PixelBoxStyle.SpeechBubble: path = "Sprites/UI/ui_panel_bubble"; break;
                case PixelBoxStyle.DarkLedger: path = "Sprites/UI/ui_panel_dark"; break;
                case PixelBoxStyle.Danger: path = "Sprites/UI/ui_panel_danger"; break;
                default: path = "Sprites/UI/ui_panel_wood"; break;
            }
            var rt = CreateRect(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = AssetRegistry.LoadSprite(path);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 8f; // 16 PPU / 8 = 2 canvas units per art pixel on 960x540!
            img.color = tint ?? Color.white;
            return img;
        }

        public static Image CreateDimmer(string name, Transform parent, Color color)
        {
            var rt = CreateRect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        public static Text CreateText(
            string name, Transform parent, string content, int fontSize, Color color,
            TextAnchor align = TextAnchor.MiddleLeft, bool useTitleFont = false,
            Vector2? anchorMin = null, Vector2? anchorMax = null, bool pixelShadow = false, Vector2? padding = null)
        {
            Vector2 pad = padding ?? new Vector2(8f, 4f);
            var rt = CreateRect(name, parent, anchorMin ?? Vector2.zero, anchorMax ?? Vector2.one, pad, -pad);
            var txt = rt.gameObject.AddComponent<Text>();
            txt.text = content;
            // Use VT323 for ALL Vietnamese text so stacked accents (Ổ, Ồ, Ứ, Ệ) NEVER crush or clip!
            // Tiny5 is reserved strictly for pure numeric/ASCII stamps (logo "4h15", ticket digits, calendar numbers).
            bool useTiny5 = useTitleFont && IsPureAsciiOrNumeric(content);
            txt.font = useTiny5 ? AssetRegistry.TitleFont : AssetRegistry.BodyFont;
            // Only boost VT323 slightly when acting as a title/button replacement for Tiny5; keep body sizes accurate so cards never overflow!
            int resolvedSize = useTiny5
                ? SnapFontSize(fontSize, true)
                : SnapFontSize(useTitleFont ? fontSize + 2 : fontSize, false);
            txt.fontSize = resolvedSize;
            txt.lineSpacing = useTiny5 ? 1.04f : 0.92f;
            txt.color = color;
            txt.alignment = align;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.supportRichText = true;

            if (pixelShadow)
            {
                var sh = rt.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0.06f, 0.04f, 0.04f, 0.85f);
                float d = resolvedSize >= 36 ? 2f : 1f;
                sh.effectDistance = new Vector2(d, -d);
            }
            return txt;
        }

        private static bool IsPureAsciiOrNumeric(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            for (int i = 0; i < s.Length; i++)
                if (s[i] > 127) return false;
            return true;
        }

        public static Button CreatePixelButton(
            string name, Transform parent, string label, PixelButtonStyle style, Color textColor,
            Action onClick, int fontSize = 16, Vector2? anchorMin = null, Vector2? anchorMax = null, bool useBodyFont = false)
        {
            string path;
            switch (style)
            {
                case PixelButtonStyle.RedLacquer: path = "Sprites/UI/ui_button_red"; break;
                case PixelButtonStyle.Gold: path = "Sprites/UI/ui_button_gold"; break;
                case PixelButtonStyle.LeafGreen: path = "Sprites/UI/ui_button_green"; break;
                case PixelButtonStyle.PaperTag: path = "Sprites/UI/ui_button_paper"; break;
                default: path = "Sprites/UI/ui_button"; break;
            }

            var rt = CreateRect(name, parent, anchorMin ?? Vector2.zero, anchorMax ?? Vector2.one, Vector2.zero, Vector2.zero);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = AssetRegistry.LoadSprite(path);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 8f;

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.10f, 1.05f, 1f);
            colors.pressedColor = new Color(0.78f, 0.75f, 0.72f, 1f);
            colors.disabledColor = new Color(0.50f, 0.48f, 0.46f, 0.65f);
            btn.colors = colors;

            if (onClick != null)
                btn.onClick.AddListener(() => onClick());

            bool darkText = (textColor.r + textColor.g + textColor.b) < 1.1f;
            var txt = CreateText("Label", rt, label, fontSize, textColor, TextAnchor.MiddleCenter,
                useTitleFont: !useBodyFont, pixelShadow: !darkText, padding: new Vector2(4f, 2f));
            txt.raycastTarget = false;
            return btn;
        }

        public static RectTransform CreateScrollContainer(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, out Transform contentRoot, bool transparentBg = false)
        {
            var root = CreateRect(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            var bg = root.gameObject.AddComponent<Image>();
            bg.color = transparentBg ? new Color(0f, 0f, 0f, 0f) : new Color(0.08f, 0.05f, 0.04f, 0.22f);

            var scroll = root.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.scrollSensitivity = 24f;

            var viewport = CreateRect("Viewport", root, Vector2.zero, Vector2.one, new Vector2(4, 4), new Vector2(-4, -4));
            viewport.gameObject.AddComponent<RectMask2D>();

            var content = CreateRect("Content", viewport, new Vector2(0, 1), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            content.pivot = new Vector2(0.5f, 1f);
            var vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.padding = new RectOffset(6, 6, 6, 6);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = content.gameObject.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewport;
            scroll.content = content;
            contentRoot = content;
            return root;
        }

        private static int SnapFontSize(int requested, bool isTiny5)
        {
            if (isTiny5)
            {
                if (requested >= 40) return 48;
                if (requested >= 28) return 32;
                if (requested >= 20) return 24;
                return 16;
            }
            // VT323 crisp pixel tiers (16, 18, 20, 22, 24, 28, 32)
            if (requested >= 30) return 32;
            if (requested >= 26) return 28;
            if (requested >= 23) return 24;
            if (requested >= 21) return 22;
            if (requested >= 19) return 20;
            if (requested >= 17) return 18;
            return 16;
        }
    }

    public class MobileSafeAreaFitter : MonoBehaviour
    {
        private RectTransform _rt;
        private Rect _lastSafeArea;

        private void Awake()
        {
            _rt = GetComponent<RectTransform>();
            Apply();
        }

        private void Update()
        {
            if (_lastSafeArea != Screen.safeArea)
                Apply();
        }

        private void Apply()
        {
            if (_rt == null || Screen.width <= 0 || Screen.height <= 0) return;
            _lastSafeArea = Screen.safeArea;
            Vector2 min = _lastSafeArea.position;
            Vector2 max = _lastSafeArea.position + _lastSafeArea.size;
            min.x /= Screen.width;
            min.y /= Screen.height;
            max.x /= Screen.width;
            max.y /= Screen.height;
            _rt.anchorMin = min;
            _rt.anchorMax = max;
        }
    }
}
