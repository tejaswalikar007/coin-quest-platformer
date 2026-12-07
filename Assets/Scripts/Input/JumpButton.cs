using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Week3
{
    /// <summary>
    /// On-screen jump button: a tap presses jump, and holding it also presses once per tap.
    /// The button flashes while held so the player can see the input register on a phone.
    /// </summary>
    public class JumpButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public float pressedScale = 0.92f;

        Vector3 baseScale;
        Image image;

        void Awake()
        {
            baseScale = transform.localScale;
            image = GetComponent<Image>();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            TouchInput.PressJump();
            transform.localScale = baseScale * pressedScale;
            if (image != null) image.color = new Color(1f, 1f, 1f, 1f);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            transform.localScale = baseScale;
            if (image != null) image.color = new Color(1f, 1f, 1f, 0.85f);
        }
    }
}
