using System;
using UnityEngine;
using UnityEngine.UI;

namespace Game4h15.Unity
{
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
        public static readonly Color Ink = new Color(0.180f, 0.141f, 0.125f, 1f);
        public static readonly Color OccultGlow = new Color(0.267f, 0.925f, 0.722f, 1f);
        public static readonly Color OccultDark = new Color(0.047f, 0.110f, 0.118f, 0.96f);
        public static readonly Color DangerRed = new Color(0.918f, 0.267f, 0.243f, 1f);
        public static readonly Color SafeGreen = new Color(0.320f, 0.680f, 0.360f, 1f);
        public static readonly Color UVPurple = new Color(0.659f, 0.361f, 1.000f, 1f);
        public static readonly Color DarkOverlay = new Color(0.06f, 0.04f, 0.05f, 0.88f);
    }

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

        public static Image CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color color, string spritePath = null)
        {
            var rt = CreateRect(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            if (!string.IsNullOrEmpty(spritePath))
            {
                img.sprite = AssetRegistry.LoadSprite(spritePath);
                img.type = Image.Type.Simple;
            }
            return img;
        }

        public static Text CreateText(
            string name, Transform parent, string content, int fontSize, Color color,
            TextAnchor align = TextAnchor.MiddleLeft, bool useTitleFont = false,
            Vector2? anchorMin = null, Vector2? anchorMax = null)
        {
            var rt = CreateRect(name, parent, anchorMin ?? Vector2.zero, anchorMax ?? Vector2.one, new Vector2(8, 4), new Vector2(-8, -4));
            var txt = rt.gameObject.AddComponent<Text>();
            txt.text = content;
            txt.font = useTitleFont ? AssetRegistry.TitleFont : AssetRegistry.BodyFont;
            txt.fontSize = fontSize;
            txt.color = color;
            txt.alignment = align;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.supportRichText = true;
            return txt;
        }

        public static Button CreateButton(
            string name, Transform parent, string label, Color bgColor, Color textColor,
            Action onClick, int fontSize = 18, Vector2? anchorMin = null, Vector2? anchorMax = null)
        {
            var rt = CreateRect(name, parent, anchorMin ?? Vector2.zero, anchorMax ?? Vector2.one, Vector2.zero, Vector2.zero);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = bgColor;

            var outline = rt.gameObject.AddComponent<Outline>();
            outline.effectColor = UIPalette.Gold;
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.highlightedColor = Color.Lerp(bgColor, Color.white, 0.16f);
            colors.pressedColor = Color.Lerp(bgColor, Color.black, 0.22f);
            colors.disabledColor = new Color(0.35f, 0.32f, 0.30f, 0.7f);
            btn.colors = colors;

            if (onClick != null)
                btn.onClick.AddListener(() => onClick());

            var txt = CreateText("Label", rt, label, fontSize, textColor, TextAnchor.MiddleCenter, useTitleFont: true);
            txt.raycastTarget = false;
            return btn;
        }

        public static RectTransform CreateScrollContainer(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, out Transform contentRoot)
        {
            var root = CreateRect(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            var bg = root.gameObject.AddComponent<Image>();
            bg.color = new Color(0.10f, 0.07f, 0.06f, 0.55f);

            var scroll = root.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.scrollSensitivity = 28f;

            var viewport = CreateRect("Viewport", root, Vector2.zero, Vector2.one, new Vector2(4, 4), new Vector2(-4, -4));
            viewport.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.01f);
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            var content = CreateRect("Content", viewport, new Vector2(0, 1), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            content.pivot = new Vector2(0.5f, 1f);
            var vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.padding = new RectOffset(8, 8, 8, 8);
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
