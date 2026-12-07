using UnityEngine;

namespace Week3
{
    /// <summary>
    /// Finish flag at the end of the level. Touching it wins: the player freezes,
    /// the win sound plays and the level-complete panel is shown by GameManager.
    /// </summary>
    public class FinishFlag : MonoBehaviour
    {
        bool reached;

        void OnTriggerEnter2D(Collider2D other)
        {
            if (reached) return;
            if (other.GetComponent<PlayerController>() == null) return;

            reached = true;
            ParticleBurst.Spawn(transform.position + Vector3.up * 1.5f, new Color(0.55f, 0.9f, 1f), 30);
            if (GameManager.Instance != null) GameManager.Instance.ReachFinish();
        }
    }
}
