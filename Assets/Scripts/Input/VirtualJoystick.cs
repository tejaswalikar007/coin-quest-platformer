using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Week3
{
    /// <summary>
    /// Floating touch joystick. Drag anywhere on the base: the knob follows the finger (clamped to
    /// the base radius) and Value carries the direction to PlayerController. Releasing resets it.
    /// Uses the UI event system, so it works for mouse in the Editor and for touch on device.
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform background;
        public RectTransform knob;
        public float radius = 90f;

        /// <summary>Direction and strength of the stick, -1..1 on each axis.</summary>
        public static Vector2 Value { get; private set; }

        Vector2 center;
        bool held;

        void Awake()
        {
            if (background == null) background = transform as RectTransform;
            if (knob == null && transform.childCount > 0) knob = transform.GetChild(0) as RectTransform;
            Value = Vector2.zero;
        }

        void OnDisable()
        {
            held = false;
            Value = Vector2.zero;
            if (knob != null) knob.anchoredPosition = Vector2.zero;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            held = true;
            center = RectTransformUtility.WorldToScreenPoint(eventData.pressEventCamera, background.position);
            Apply(eventData.position);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!held) return;
            Apply(eventData.position);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            held = false;
            Value = Vector2.zero;
            if (knob != null) knob.anchoredPosition = Vector2.zero;
        }

        void Apply(Vector2 screenPosition)
        {
            Vector2 delta = screenPosition - center;
            Vector2 clamped = Vector2.ClampMagnitude(delta, radius);
            if (knob != null) knob.anchoredPosition = clamped;
            Value = new Vector2(clamped.x / radius, clamped.y / radius);
        }
    }
}
