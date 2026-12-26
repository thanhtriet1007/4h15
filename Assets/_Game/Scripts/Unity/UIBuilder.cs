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
        public static readonly Color MutedGold = new Color(0.780f, 0.720f, 0.620f, 0.94f);
        public static readonly Color OccultGlow = new Color(0.267f, 0.925f, 0.722f, 1f);
        public static readonly Color OccultDark = new Color(0.047f, 0.110f, 0.118f, 0.96f);
        public static readonly Color DangerRed = new Color(0.918f, 0.267f, 0.243f, 1f);
        public static readonly Color SafeGreen = new Color(0.320f, 0.680f, 0.360f, 1f);
        public static readonly Color UVPurple = new Color(0.659f, 0.361f, 1.000f, 1f);
        public static readonly Color DarkOverlay = new Color(0.05f, 0.035f, 0.04f, 0.86f);
    }

    /// <summary>
    /// Pixel-aligned 9-slice UI factory designed for a 960x540 (2x integer of 480x270) Canvas.
    /// Strictly snaps pixel fonts to exact integer multiples:
    /// - Silkscreen (8px grid): 8 / 16 / 24 / 32 / 48 for lottery numbers & uppercase stamps
    /// - FusionPixel-12px (12px grid): 12 for all Vietnamese body text & buttons, 48 for the logo
    /// - FusionPixel-10px (10px grid): 20 for modal titles
    /// Automatically enhances inline &lt;b&gt;...&lt;/b&gt; spans with high-contrast crimson/gold ink so bold text pops!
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
            img.pixelsPerUnitMultiplier = 1f; // CanvasScaler.referencePixelsPerUnit=32 / 16 PPU = exact 2x integer 9-slice borders!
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
            Vector2? anchorMin = null, Vector2? anchorMax = null, bool pixelShadow = false, Vector2? padding = null,
            bool allowVerticalOverflow = true, bool forceDigitFont = false)
        {
            Vector2 pad = padding ?? new Vector2(8f, 4f);
            var rt = CreateRect(name, parent, anchorMin ?? Vector2.zero, anchorMax ?? Vector2.one, pad, -pad);
            var txt = rt.gameObject.AddComponent<Text>();
            txt.text = EnhanceBoldVisibility(content, color);

            // Exact integer pixel font routing (960x540 canvas):
            // 1. Uppercase/digit stamps (ticket 6-digits, calendar day, station codes, "?"): Silkscreen @ 8/16/24/32/48
            // 2. Big logo (useTitleFont && >= 40): FusionPixel-12px @ 48 (4x)
            // 3. Modal titles (useTitleFont && >= 20): FusionPixel-10px @ 20 (2x)
            // 4. Everything else (body, dialogue, buttons): FusionPixel-12px @ 12 (1x native, same footprint as old VT323 16-18)
            bool useDigitFont = forceDigitFont || (useTitleFont && IsDigitStamp(content));

            if (useDigitFont)
            {
                txt.font = AssetRegistry.TitleFont;
                txt.fontSize = SnapDigitFontSize(fontSize);
                txt.lineSpacing = 1.05f;
            }
            else if (useTitleFont && fontSize >= 40)
            {
                txt.font = AssetRegistry.BodyFont;
                txt.fontSize = 48;
                txt.lineSpacing = 1f;
            }
            else if (useTitleFont && fontSize >= 20)
            {
                txt.font = AssetRegistry.HeadingFont;
                txt.fontSize = 20;
                txt.lineSpacing = 1f;
            }
            else
            {
                txt.font = AssetRegistry.BodyFont;
                txt.fontSize = 12;
                txt.lineSpacing = 1.05f;
            }

            txt.color = color;
            txt.alignment = align;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = allowVerticalOverflow ? VerticalWrapMode.Overflow : VerticalWrapMode.Truncate;
            txt.supportRichText = true;

            if (pixelShadow)
            {
                var sh = rt.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0.06f, 0.04f, 0.04f, 0.88f);
                float d = txt.fontSize >= 36 ? 2f : 1f;
                sh.effectDistance = new Vector2(d, -d);
            }
            return txt;
        }

        /// <summary>
        /// Dynamically updates a Text component while applying automatic high-contrast bold highlighting.
        /// </summary>
        public static void SetStyledText(Text txt, string content)
        {
            if (txt == null) return;
            txt.text = EnhanceBoldVisibility(content, txt.color);
        }

        /// <summary>
        /// Pixel bitmap fonts have no separate heavy Bold face, so raw Unity faux-bold barely shifts 1px.
        /// This wraps uncolored &lt;b&gt;...&lt;/b&gt; spans in high-contrast ink (crimson on parchment, bright gold on dark wood,
        /// or crisp white when base ink is already bright gold) so emphasized numbers, names, and warnings pop instantly!
        /// </summary>
        public static string EnhanceBoldVisibility(string content, Color baseColor)
        {
            if (string.IsNullOrEmpty(content) || content.IndexOf("<b>", StringComparison.Ordinal) < 0)
                return content;

            float lum = baseColor.r * 0.299f + baseColor.g * 0.587f + baseColor.b * 0.114f;
            bool darkInkOnLightBg = lum < 0.45f;
            bool alreadyWarmGold = !darkInkOnLightBg && baseColor.r > 0.88f && baseColor.g > 0.72f && baseColor.b < 0.65f;
            string accentHex = darkInkOnLightBg ? "#96141A" : (alreadyWarmGold ? "#FFFFFF" : "#FFE67A");

            var sb = new System.Text.StringBuilder(content.Length + 48);
            int idx = 0;
            int colorDepth = 0;
            while (idx < content.Length)
            {
                if (content[idx] == '<')
                {
                    if (string.Compare(content, idx, "<color=", 0, 7, StringComparison.OrdinalIgnoreCase) == 0)
                    {
                        int close = content.IndexOf('>', idx);
                        if (close > idx)
                        {
                            colorDepth++;
                            sb.Append(content, idx, close - idx + 1);
                            idx = close + 1;
                            continue;
                        }
                    }
                    else if (string.Compare(content, idx, "</color>", 0, 8, StringComparison.OrdinalIgnoreCase) == 0)
                    {
                        if (colorDepth > 0) colorDepth--;
                        sb.Append(content, idx, 8);
                        idx += 8;
                        continue;
                    }
                    else if (string.Compare(content, idx, "<b>", 0, 3, StringComparison.Ordinal) == 0)
                    {
                        int bEnd = content.IndexOf("</b>", idx + 3, StringComparison.Ordinal);
                        if (bEnd > idx)
                        {
                            string inner = content.Substring(idx + 3, bEnd - (idx + 3));
                            bool hasInnerColor = inner.IndexOf("<color=", StringComparison.OrdinalIgnoreCase) >= 0;
                            if (colorDepth > 0 || hasInnerColor)
                                sb.Append("<b>").Append(inner).Append("</b>");
                            else
                                sb.Append("<color=").Append(accentHex).Append("><b>").Append(inner).Append("</b></color>");
                            idx = bEnd + 4;
                            continue;
                        }
                    }
                }
                sb.Append(content[idx]);
                idx++;
            }
            return sb.ToString();
        }

        private static int SnapDigitFontSize(int requested)
        {
            if (requested >= 40) return 48;
            if (requested >= 28) return 32;
            if (requested >= 20) return 24;
            if (requested <= 10) return 8;
            return 16;
        }

        /// <summary>
        /// Route ONLY compact numeric / ticket-code / symbol stamps ("793868", "TD", "15", "?", "TD [OK]")
        /// to Silkscreen-Regular so multi-word English uppercase headings ("NIGHT LEDGER", "TROPHY CABINET")
        /// cleanly use HeadingFont (FusionPixel-10px @ 20px) with identical width &amp; rhythm as Vietnamese!
        /// </summary>
        private static bool IsDigitStamp(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            string t = s.Trim();
            if (t == "?") return true;
            if (t.Length > 8) return false;
            bool hasDigitOrCode = false;
            for (int i = 0; i < t.Length; i++)
            {
                char c = t[i];
                if (c > 127) return false;
                if (c >= 'a' && c <= 'z') return false;
                if (c >= '0' && c <= '9') hasDigitOrCode = true;
            }
            // Pure short station code like "TD", "XD", "TD [OK]", "TD [*]" or any 1..8 char number
            if (hasDigitOrCode) return true;
            return t.Length <= 2 || t.EndsWith("[OK]") || t.EndsWith("[*]");
        }

        public static Button CreatePixelButton(
            string name, Transform parent, string label, PixelButtonStyle style, Color textColor,
            Action onClick, int fontSize = 16, Vector2? anchorMin = null, Vector2? anchorMax = null, bool useBodyFont = false, bool useDigitStamp = false)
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
            img.pixelsPerUnitMultiplier = 1f;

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
            // Default to crisp Vietnamese pixel body font (12px FusionPixel-12px) so pure-ASCII labels
            // like "MENU" or "XÓA" never jump to oversized Silkscreen or wrap unexpectedly!
            // Pass useDigitStamp: true explicitly only for icon/digit stamps like "?".
            bool routeTitleFont = useDigitStamp || (!useBodyFont && fontSize >= 24 && IsDigitStamp(label));
            int btnFont = useDigitStamp ? fontSize : (fontSize >= 24 ? fontSize : 16);
            var txt = CreateText("Label", rt, label, btnFont, textColor, TextAnchor.MiddleCenter,
                useTitleFont: routeTitleFont, pixelShadow: !darkText, padding: new Vector2(6f, 2f));
            // GUARANTEE: Single-word buttons NEVER wrap onto 2 lines!
            if (!string.IsNullOrEmpty(label) && !label.Contains(" ") && !label.Contains("\n"))
                txt.horizontalOverflow = HorizontalWrapMode.Overflow;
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
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.inertia = true;
            scroll.decelerationRate = 0.135f;

            // Reserve 10px right lane for slim diegetic vertical scrollbar
            var viewport = CreateRect("Viewport", root, Vector2.zero, Vector2.one, new Vector2(4, 4), new Vector2(-12, -4));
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

            // Slim pixel-art scrollbar track & gold thumb (gives clear mobile + desktop scroll cue!)
            var sbRt = CreateRect("VScrollbar", root, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-9f, 4f), new Vector2(-2f, -4f));
            var trackImg = sbRt.gameObject.AddComponent<Image>();
            trackImg.color = new Color(0.14f, 0.09f, 0.07f, 0.32f);

            var slideArea = CreateRect("SlidingArea", sbRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var handleRt = CreateRect("Handle", slideArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var handleImg = handleRt.gameObject.AddComponent<Image>();
            handleImg.color = new Color(0.84f, 0.64f, 0.24f, 0.85f);

            var sb = sbRt.gameObject.AddComponent<Scrollbar>();
            sb.direction = Scrollbar.Direction.BottomToTop;
            sb.handleRect = handleRt;
            sb.targetGraphic = handleImg;

            scroll.viewport = viewport;
            scroll.content = content;
            scroll.verticalScrollbar = sb;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            contentRoot = content;
            return root;
        }

        /// <summary>
        /// Ensures compact buttons still meet Apple/Android ergonomic hit-target minimums
        /// via an invisible raycast pad child without distorting crisp pixel art visuals.
        /// Use separate minWidth / minHeight on vertically stacked rows so hit pads never steal adjacent button taps!
        /// </summary>
        public static void EnsureMinTouchTarget(RectTransform rt, float minCanvasSize = 44f)
        {
            EnsureMinTouchTarget(rt, minCanvasSize, minCanvasSize);
        }

        public static void EnsureMinTouchTarget(RectTransform rt, float minWidth, float minHeight)
        {
            if (rt == null) return;
            var padRt = CreateRect("TouchHitPad", rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-minWidth * 0.5f, -minHeight * 0.5f),
                new Vector2(minWidth * 0.5f, minHeight * 0.5f));
            var img = padRt.gameObject.AddComponent<Image>();
            img.color = Color.clear;
            img.raycastTarget = true;
            padRt.SetAsFirstSibling();
        }
    }

    /// <summary>
    /// Automatically computes crisp GridLayoutGroup.cellSize from live RectTransform dimensions
    /// so ticket racks NEVER clip on iPhone 15 Pro (19.5:9), Desktop (16:9), or iPad (4:3).
    /// </summary>
    [RequireComponent(typeof(GridLayoutGroup))]
    public class ResponsiveGridFitter : MonoBehaviour
    {
        public int Columns = 2;
        public int Rows = 3;
        public float MaxCellHeight = 44f;

        private GridLayoutGroup _grid;
        private RectTransform _rt;

        private void Awake()
        {
            _grid = GetComponent<GridLayoutGroup>();
            _rt = GetComponent<RectTransform>();
        }

        private void Start() => Refit();
        private void OnRectTransformDimensionsChange() => Refit();

        public void Refit()
        {
            if (_grid == null) _grid = GetComponent<GridLayoutGroup>();
            if (_rt == null) _rt = GetComponent<RectTransform>();
            if (_grid == null || _rt == null) return;

            float w = _rt.rect.width;
            float h = _rt.rect.height;
            if (w <= 10f || h <= 10f) return;

            int cols = Mathf.Max(1, Columns);
            int rows = Mathf.Max(1, Rows);
            float cw = Mathf.Floor((w - _grid.spacing.x * (cols - 1) - _grid.padding.left - _grid.padding.right) / cols);
            float ch = Mathf.Floor((h - _grid.spacing.y * (rows - 1) - _grid.padding.top - _grid.padding.bottom) / rows);
            if (MaxCellHeight > 0f) ch = Mathf.Min(ch, MaxCellHeight);
            _grid.cellSize = new Vector2(Mathf.Max(40f, cw), Mathf.Max(26f, ch));
        }
    }

    /// <summary>
    /// Hardened Safe-Area fitter for iPhone Notch / Dynamic Island / Home Indicator & Android cutouts.
    /// Tracks safeArea, screen size, and orientation flips (LandscapeLeft <-> LandscapeRight),
    /// applying balanced horizontal insets so the wooden kiosk stays centered and unobstructed.
    /// </summary>
    public class MobileSafeAreaFitter : MonoBehaviour
    {
        public bool SymmetricHorizontal = true;

        private RectTransform _rt;
        private Rect _lastSafeArea;
        private int _lastW;
        private int _lastH;
        private ScreenOrientation _lastOrientation;

        private void Awake()
        {
            _rt = GetComponent<RectTransform>();
            Apply();
        }

        private void Update()
        {
            if (_lastSafeArea != Screen.safeArea || _lastW != Screen.width || _lastH != Screen.height || _lastOrientation != Screen.orientation)
                Apply();
        }

        private void Apply()
        {
            if (_rt == null || Screen.width <= 0 || Screen.height <= 0) return;
            Rect safe = Screen.safeArea;
            if (safe.width <= 0f || safe.height <= 0f)
                safe = new Rect(0f, 0f, Screen.width, Screen.height);

            _lastSafeArea = safe;
            _lastW = Screen.width;
            _lastH = Screen.height;
            _lastOrientation = Screen.orientation;

            float leftInset = Mathf.Max(0f, safe.xMin);
            float rightInset = Mathf.Max(0f, Screen.width - safe.xMax);
            if (SymmetricHorizontal)
            {
                float maxSide = Mathf.Max(leftInset, rightInset);
                leftInset = maxSide;
                rightInset = maxSide;
            }

            Vector2 min = new Vector2(leftInset / Screen.width, Mathf.Clamp01(safe.yMin / Screen.height));
            Vector2 max = new Vector2(1f - rightInset / Screen.width, Mathf.Clamp01(safe.yMax / Screen.height));
            _rt.anchorMin = min;
            _rt.anchorMax = max;
            _rt.offsetMin = Vector2.zero;
            _rt.offsetMax = Vector2.zero;
        }
    }
}
