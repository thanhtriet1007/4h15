using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game4h15.Unity
{
    /// <summary>
    /// Draggable Magnifier / UV Flashlight overlay for ticket inspection.
    /// Applies a +70px vertical finger offset on Mobile touch so the player's thumb never hides the digits.
    /// </summary>
    public class DraggableInspectLens : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        public RectTransform LensGraphic;
        public RectTransform TicketArea;
        public float MobileFingerOffsetY = 70f;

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
            if (LensGraphic == null || TicketArea == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(TicketArea, eventData.position, eventData.pressEventCamera, out var localPt))
            {
                // In Unity EventSystems, mouse pointerId is negative (-1, -2, -3) while touch fingerId is >= 0.
                // Works identically under Legacy Input, New Input System, and Both without touching UnityEngine.Input!
                bool isTouch = eventData.pointerId >= 0;
                float offsetY = isTouch ? MobileFingerOffsetY : 0f;
                var rect = TicketArea.rect;
                localPt.x = Mathf.Clamp(localPt.x, rect.xMin + 24f, rect.xMax - 24f);
                localPt.y = Mathf.Clamp(localPt.y + offsetY, rect.yMin + 24f, rect.yMax - 24f);
                LensGraphic.anchoredPosition = localPt;
            }
        }
    }
}
