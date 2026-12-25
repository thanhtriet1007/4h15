using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Game4h15.Unity
{
    /// <summary>
    /// Spatial Draggable Magnifier / UV Flashlight over a document on the wooden desk.
    /// Accurately distinguishes real Mobile Touch vs Desktop Mouse (even under Unity 6 InputSystemUIInputModule
    /// where Mouse pointerId is >= 1!), applies ergonomic +26px touch offset only on touch,
    /// positions both the optical spotlight/lens center AND tool handle offset cleanly,
    /// and notifies if tapped while no tool is selected.
    /// </summary>
    public class DraggableInspectLens : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        public RectTransform LensGraphic;
        public RectTransform SpotlightGraphic;
        public RectTransform DocumentArea;
        public Vector2 LensVisualOffset = Vector2.zero;
        public float MobileFingerOffsetY = 26f;
        public Func<bool> IsToolActive;
        public Action OnEmptyToolTap;
        public Action<Vector2> OnLensMovedNormalized;

        public Vector2 LastNormalizedPos { get; private set; } = new Vector2(0.5f, 0.5f);

        public void OnPointerDown(PointerEventData eventData)
        {
            if (IsToolActive != null && !IsToolActive())
            {
                OnEmptyToolTap?.Invoke();
                return;
            }
            MoveLens(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (IsToolActive != null && !IsToolActive()) return;
            MoveLens(eventData);
        }

        public void ForceUpdateAtCurrentPosition()
        {
            if (DocumentArea == null) return;
            var rect = DocumentArea.rect;
            Vector2 localPt = new Vector2(
                Mathf.Lerp(rect.xMin, rect.xMax, LastNormalizedPos.x),
                Mathf.Lerp(rect.yMin, rect.yMax, LastNormalizedPos.y));
            ApplyPosition(localPt, rect);
        }

        private void MoveLens(PointerEventData eventData)
        {
            if (DocumentArea == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(DocumentArea, eventData.position, eventData.pressEventCamera, out var localPt))
            {
                bool isTouch = DetectIsTouchPointer(eventData);
                float offsetY = isTouch ? MobileFingerOffsetY : 0f;
                var rect = DocumentArea.rect;
                localPt.x = Mathf.Clamp(localPt.x, rect.xMin + 8f, rect.xMax - 8f);
                localPt.y = Mathf.Clamp(localPt.y + offsetY, rect.yMin + 8f, rect.yMax - 8f);
                ApplyPosition(localPt, rect);
            }
        }

        private void ApplyPosition(Vector2 localPt, Rect rect)
        {
            if (LensGraphic != null)
                LensGraphic.anchoredPosition = localPt + LensVisualOffset;
            if (SpotlightGraphic != null)
                SpotlightGraphic.anchoredPosition = localPt;

            float nx = rect.width > 1f ? Mathf.Clamp01((localPt.x - rect.xMin) / rect.width) : 0.5f;
            float ny = rect.height > 1f ? Mathf.Clamp01((localPt.y - rect.yMin) / rect.height) : 0.5f;
            LastNormalizedPos = new Vector2(nx, ny);
            OnLensMovedNormalized?.Invoke(LastNormalizedPos);
        }

        private static bool DetectIsTouchPointer(PointerEventData eventData)
        {
            if (eventData == null) return false;
            // Under Unity 6 InputSystemUIInputModule, Mouse has pointerId >= 1 (deviceId), so check pointerType via reflection!
            var prop = eventData.GetType().GetProperty("pointerType");
            if (prop != null)
            {
                object val = prop.GetValue(eventData, null);
                if (val != null)
                    return string.Equals(val.ToString(), "Touch", StringComparison.OrdinalIgnoreCase);
            }
            // Legacy Input Manager fallback
            return Application.isMobilePlatform && eventData.pointerId >= 0;
        }
    }
}
