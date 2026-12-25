using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Game4h15.Unity
{
    /// <summary>
    /// Spatial Draggable Magnifier / UV Flashlight over a document on the wooden desk.
    /// Reports normalized UV position (0..1, 0..1) inside the document so hidden flaws,
    /// scrapes, watermarks, or fake-bill security strips ONLY reveal when physically under the lens!
    /// Includes +60px vertical finger offset on Mobile touch.
    /// </summary>
    public class DraggableInspectLens : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        public RectTransform LensGraphic;
        public RectTransform DocumentArea;
        public float MobileFingerOffsetY = 60f;
        public Action<Vector2> OnLensMovedNormalized;

        public void OnPointerDown(PointerEventData eventData)
        {
            MoveLens(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            MoveLens(eventData);
        }

        private void MoveLens(PointerEventData eventData)
        {
            if (LensGraphic == null || DocumentArea == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(DocumentArea, eventData.position, eventData.pressEventCamera, out var localPt))
            {
                bool isTouch = eventData.pointerId >= 0;
                float offsetY = isTouch ? MobileFingerOffsetY : 0f;
                var rect = DocumentArea.rect;
                localPt.x = Mathf.Clamp(localPt.x, rect.xMin + 16f, rect.xMax - 16f);
                localPt.y = Mathf.Clamp(localPt.y + offsetY, rect.yMin + 16f, rect.yMax - 16f);
                LensGraphic.anchoredPosition = localPt;

                float nx = rect.width > 1f ? Mathf.Clamp01((localPt.x - rect.xMin) / rect.width) : 0.5f;
                float ny = rect.height > 1f ? Mathf.Clamp01((localPt.y - rect.yMin) / rect.height) : 0.5f;
                OnLensMovedNormalized?.Invoke(new Vector2(nx, ny));
            }
        }
    }
}
