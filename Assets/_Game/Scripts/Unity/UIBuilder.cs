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
        Danger = 5,
        Signboard = 6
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
                case PixelBoxStyle.Signboard: path = "Sprites/UI/ui_button_red"; break;
                default: path = "Sprites/UI/ui_panel_wood"; break;
            }
            var rt = CreateRect(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = AssetRegistry.LoadSprite(path);
            img.type = Image.Type.Sliced;
            // Uniform 1:1 crisp 5px 9-slice borders across all panels, plaques & buttons!
            img.pixelsPerUnitMultiplier = 2f;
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

            // 100% Unified Vietnamese Pixel Typography (FusionPixel-12px ONLY at strict integer multiples 12 / 24 / 48):
            // - 48px (4x): Main "4h15" Title Logo
            // - 24px (2x): Signboard title, Modal headings, Calendar day, 6-digit lottery numbers, "?" icon
            // - 12px (1x): All body text, dialogue, sub-headers, buttons, plaques, and tags
            txt.font = AssetRegistry.BodyFont;
            if (fontSize >= 40)
            {
                txt.fontSize = 48;
                txt.lineSpacing = 1f;
            }
            else if ((useTitleFont && fontSize >= 20) || (forceDigitFont && fontSize >= 16))
            {
                txt.fontSize = 24;
                txt.lineSpacing = 1.05f;
            }
            else
            {
                txt.fontSize = 12;
                txt.lineSpacing = 1.12f;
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
        /// Dynamically updates a Text component while applying unified pixel-art rich-text color emphasis.
        /// </summary>
        public static void SetStyledText(Text txt, string content)
        {
            if (txt == null) return;
            txt.text = EnhanceBoldVisibility(content, txt.color);
        }

        /// <summary>
        /// Bitmap pixel fonts lack separate Bold/Italic .ttf faces: Unity's procedural &lt;b&gt; smears 1px strokes into
        /// blotchy double-stamped bricks, and procedural &lt;i&gt; shears pixel glyphs diagonally into jagged stairs.
        /// This converts &lt;b&gt;...&lt;/b&gt; and &lt;i&gt;...&lt;/i&gt; into crisp 16-bit ink color accents while stripping the raw
        /// smear/shear tags so 100% of text stays razor-sharp and consistent on the pixel grid!
        /// </summary>
        public static string EnhanceBoldVisibility(string content, Color baseColor)
        {
            if (string.IsNullOrEmpty(content)) return content ?? "";
            if (content.IndexOf('<') < 0) return content;

            float lum = baseColor.r * 0.299f + baseColor.g * 0.587f + baseColor.b * 0.114f;
            bool darkInkOnLightBg = lum < 0.45f;
            bool alreadyWarmGold = !darkInkOnLightBg && baseColor.r > 0.88f && baseColor.g > 0.72f && baseColor.b < 0.65f;
            string boldHex = darkInkOnLightBg ? "#96141A" : (alreadyWarmGold ? "#FFFFFF" : "#FFE67A");
            string italicHex = darkInkOnLightBg ? "#5C4433" : "#DFD2B2";

            var sb = new System.Text.StringBuilder(content.Length + 48);
            int idx = 0;
            int colorDepth = 0;
            var tagColorInserted = new System.Collections.Generic.Stack<bool>();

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
                        sb.Append("</color>");
                        idx += 8;
                        continue;
                    }
                    else if (string.Compare(content, idx, "<b>", 0, 3, StringComparison.OrdinalIgnoreCase) == 0)
                    {
                        int bEnd = content.IndexOf("</b>", idx + 3, StringComparison.OrdinalIgnoreCase);
                        bool hasInnerColor = bEnd > idx && content.IndexOf("<color=", idx + 3, bEnd - (idx + 3), StringComparison.OrdinalIgnoreCase) >= 0;
                        if (colorDepth == 0 && !hasInnerColor)
                        {
                            sb.Append("<color=").Append(boldHex).Append(">");
                            tagColorInserted.Push(true);
                        }
                        else
                        {
                            tagColorInserted.Push(false);
                        }
                        idx += 3;
                        continue;
                    }
                    else if (string.Compare(content, idx, "</b>", 0, 4, StringComparison.OrdinalIgnoreCase) == 0)
                    {
                        if (tagColorInserted.Count > 0 && tagColorInserted.Pop())
                            sb.Append("</color>");
                        idx += 4;
                        continue;
                    }
                    else if (string.Compare(content, idx, "<i>", 0, 3, StringComparison.OrdinalIgnoreCase) == 0)
                    {
                        int iEnd = content.IndexOf("</i>", idx + 3, StringComparison.OrdinalIgnoreCase);
                        bool hasInnerColor = iEnd > idx && content.IndexOf("<color=", idx + 3, iEnd - (idx + 3), StringComparison.OrdinalIgnoreCase) >= 0;
                        if (colorDepth == 0 && !hasInnerColor)
                        {
                            sb.Append("<color=").Append(italicHex).Append(">");
                            tagColorInserted.Push(true);
                        }
                        else
                        {
                            tagColorInserted.Push(false);
                        }
                        idx += 3;
                        continue;
                    }
                    else if (string.Compare(content, idx, "</i>", 0, 4, StringComparison.OrdinalIgnoreCase) == 0)
                    {
                        if (tagColorInserted.Count > 0 && tagColorInserted.Pop())
                            sb.Append("</color>");
                        idx += 4;
                        continue;
                    }
                }
                sb.Append(content[idx]);
                idx++;
            }
            while (tagColorInserted.Count > 0)
            {
                if (tagColorInserted.Pop()) sb.Append("</color>");
            }
            return sb.ToString();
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
            img.pixelsPerUnitMultiplier = 2f;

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
            bool routeTitleFont = useDigitStamp;
            int btnFont = useDigitStamp ? 24 : 12;
            var txt = CreateText("Label", rt, label, btnFont, textColor, TextAnchor.MiddleCenter,
                useTitleFont: routeTitleFont, pixelShadow: !darkText, padding: new Vector2(6f, 2f), forceDigitFont: useDigitStamp);
            // GUARANTEE: Single-word buttons NEVER wrap onto 2 lines!
            if (!string.IsNullOrEmpty(label) && !label.Contains(" ") && !label.Contains("\n"))
                txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.raycastTarget = false;
            return btn;
        }

        /// <summary>
        /// Tactile diegetic page-turn bar (&lt; Page X/Y &gt;) + debounced Windows mouse-wheel page turner.
        /// Replaces web-style scrollbars across books, ledgers, and catalogs!
        /// </summary>
        public static RectTransform CreatePagerBar(
            string name, Transform hostForHover, Transform barParent,
            int pageIndex, int totalPages, string pageFormat, Color labelColor,
            Vector2 anchorMin, Vector2 anchorMax, Action<int> onStep, bool requireHover = false, bool blockWhenModalOpen = false)
        {
            var bar = CreateRect(name, barParent, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            int safeTotal = Mathf.Max(1, totalPages);
            int safePage = Mathf.Clamp(pageIndex, 0, safeTotal - 1);

            var prevBtn = CreatePixelButton("PrevPageBtn", bar, "<", PixelButtonStyle.Wood, UIPalette.GoldBright,
                () => onStep?.Invoke(-1), 16, new Vector2(0.00f, 0.0f), new Vector2(0.20f, 1.0f));
            prevBtn.interactable = safePage > 0;
            EnsureMinTouchTarget(prevBtn.GetComponent<RectTransform>(), 40f, 32f);

            var lbl = CreateText("PageLbl", bar, string.Format(pageFormat, safePage + 1, safeTotal),
                12, labelColor, TextAnchor.MiddleCenter,
                anchorMin: new Vector2(0.21f, 0.0f), anchorMax: new Vector2(0.79f, 1.0f), padding: Vector2.zero, allowVerticalOverflow: false);
            lbl.horizontalOverflow = HorizontalWrapMode.Overflow;

            var nextBtn = CreatePixelButton("NextPageBtn", bar, ">", PixelButtonStyle.Wood, UIPalette.GoldBright,
                () => onStep?.Invoke(1), 16, new Vector2(0.80f, 0.0f), new Vector2(1.00f, 1.0f));
            nextBtn.interactable = safePage < safeTotal - 1;
            EnsureMinTouchTarget(nextBtn.GetComponent<RectTransform>(), 40f, 32f);

            if (safeTotal > 1 && hostForHover != null)
            {
                var pager = hostForHover.gameObject.GetComponent<MouseWheelPager>();
                if (pager == null) pager = hostForHover.gameObject.AddComponent<MouseWheelPager>();
                pager.RequirePointerHover = requireHover;
                pager.BlockWhenModalOpen = blockWhenModalOpen;
                pager.OnPageStep = step =>
                {
                    int target = safePage + step;
                    if (target >= 0 && target < safeTotal)
                        onStep?.Invoke(step);
                };
            }
            return bar;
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

    /// <summary>
    /// Debounced Windows/Desktop mouse-wheel page flipper (1 wheel gesture = 1 page turn, 0.18s cooldown).
    /// Eliminates hyper-sensitive ScrollRect jumping and removes the need for click-and-drag scrolling!
    /// </summary>
    public class MouseWheelPager : MonoBehaviour
    {
        public Action<int> OnPageStep;
        public bool RequirePointerHover;
        public bool BlockWhenModalOpen;
        private float _cooldown;
        private RectTransform _rt;

        private void Awake() => _rt = GetComponent<RectTransform>();

        private void Update()
        {
            if (_cooldown > 0f)
            {
                _cooldown -= Time.unscaledDeltaTime;
                return;
            }
            if (OnPageStep == null) return;
            if (BlockWhenModalOpen && DrawersAndMiniGamesUI.IsAnyModalOpen) return;

            int dir = GameBootstrap.ReadMouseWheelDirection(out Vector2 screenPos);
            if (dir == 0) return;

            if (RequirePointerHover)
            {
                if (_rt == null) _rt = GetComponent<RectTransform>();
                if (_rt != null && !RectTransformUtility.RectangleContainsScreenPoint(_rt, screenPos, null))
                    return;
            }

            _cooldown = 0.18f;
            OnPageStep.Invoke(dir);
        }
    }
}
