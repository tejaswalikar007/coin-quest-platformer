using UnityEngine;

namespace Week3
{
    /// <summary>
    /// Swaps the player between the idle, run and jump flip-books and mirrors the sprite
    /// when the player walks left. Code-driven so the project needs no Animator Controller asset.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class PlayerAnimator : MonoBehaviour
    {
        public Sprite[] idle;
        public Sprite[] run;
        public Sprite[] jump;
        public float framesPerSecond = 10f;

        SpriteRenderer sr;
        PlayerController controller;
        int state = -1;
        float frameTime;

        void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            controller = GetComponent<PlayerController>();
        }

        void Update()
        {
            if (sr == null) return;

            Vector2 velocity = controller != null ? controller.Velocity : Vector2.zero;
            bool grounded = controller == null || controller.IsGrounded;

            int next = !grounded ? 2 : (Mathf.Abs(velocity.x) > 0.2f ? 1 : 0);
            if (next != state)
            {
                state = next;
                frameTime = 0f;
            }

            Sprite[] set = state == 0 ? idle : (state == 1 ? run : jump);
            if (set != null && set.Length > 0)
            {
                frameTime += Time.deltaTime * framesPerSecond;
                sr.sprite = set[(int)frameTime % set.Length];
            }

            if (Mathf.Abs(velocity.x) > 0.2f) sr.flipX = velocity.x < 0f;
        }
    }
}
