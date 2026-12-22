using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace FitneFesat.Game
{
    // Kısa dokunuş ve uzun basma ayrı işler: oyuncu karosunda dokunuş seçer, uzun basış not menüsünü açar.
    public class PressAndHold : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public const float HoldSeconds = 0.5f;

        Action onTap;
        Action onHold;
        float downAt = -1f;
        bool fired;
        PointerEventData pressed;   // Kaydırma başlarsa dokunuş da uzun basış da sayılmaz.

        public void Setup(Action tap, Action hold)
        {
            onTap = tap;
            onHold = hold;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            downAt = Time.unscaledTime;
            fired = false;
            pressed = eventData;
        }

        void Update()
        {
            if (pressed != null && pressed.dragging) downAt = -1f;
            if (downAt >= 0f && !fired && onHold != null && Time.unscaledTime - downAt >= HoldSeconds)
            {
                fired = true;
                downAt = -1f;
                onHold();
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (downAt >= 0f && !fired && !eventData.dragging) onTap?.Invoke();
            downAt = -1f;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            downAt = -1f;
        }
    }
}
