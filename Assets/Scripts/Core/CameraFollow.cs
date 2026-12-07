using UnityEngine;

namespace Week3
{
    /// <summary>
    /// Smoothly follows the target and never shows anything outside the level bounds.
    /// Works for any aspect ratio: the visible height is fixed (orthographic size),
    /// the visible width follows the screen, and the clamp is recomputed every frame.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] Transform target;
        [SerializeField] Vector2 offset = new Vector2(2f, 1.5f);
        [SerializeField] float smoothTime = 0.15f;
        [Tooltip("World-space rectangle the camera must stay inside (x, y, width, height).")]
        [SerializeField] Rect levelBounds = new Rect(-1, 0, 102, 21);

        Camera cam;
        Vector3 velocity;

        public void Setup(Transform followTarget, Rect bounds)
        {
            target = followTarget;
            levelBounds = bounds;
        }

        void Awake() { cam = GetComponent<Camera>(); }

        void Start()
        {
            if (target != null) transform.position = Clamp(Desired());
        }

        void LateUpdate()
        {
            if (target == null) return;
            Vector3 next = Vector3.SmoothDamp(transform.position, Desired(), ref velocity, smoothTime);
            transform.position = Clamp(next);
        }

        Vector3 Desired()
        {
            return new Vector3(target.position.x + offset.x, target.position.y + offset.y, transform.position.z);
        }

        Vector3 Clamp(Vector3 p)
        {
            float halfH = cam.orthographicSize;
            float halfW = halfH * cam.aspect;
            p.x = levelBounds.width > halfW * 2
                ? Mathf.Clamp(p.x, levelBounds.xMin + halfW, levelBounds.xMax - halfW)
                : levelBounds.center.x;
            p.y = levelBounds.height > halfH * 2
                ? Mathf.Clamp(p.y, levelBounds.yMin + halfH, levelBounds.yMax - halfH)
                : levelBounds.center.y;
            return p;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(levelBounds.center, levelBounds.size);
        }
    }
}
