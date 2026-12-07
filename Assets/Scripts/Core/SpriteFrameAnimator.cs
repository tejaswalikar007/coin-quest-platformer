using UnityEngine;

namespace Week3
{
    /// <summary>
    /// Tiny flip-book animator for simple looping sprites (coins, enemies).
    /// The player uses a real Animator Controller instead; this is cheaper for many small objects.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteFrameAnimator : MonoBehaviour
    {
        public Sprite[] frames;
        public float framesPerSecond = 6f;
        [Tooltip("Random start frame so a row of coins does not spin in lockstep.")]
        public bool randomOffset = true;

        SpriteRenderer sr;
        float time;

        void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            if (randomOffset) time = Random.value * 10f;
        }

        void Update()
        {
            if (frames == null || frames.Length == 0) return;
            time += Time.deltaTime * framesPerSecond;
            sr.sprite = frames[(int)time % frames.Length];
        }
    }
}
