using UnityEngine;

namespace Week3
{
    /// <summary>
    /// Spikes (and anything else meant to hurt). The hazard tilemap collider is a trigger,
    /// so the player dies on contact instead of standing on the spikes.
    /// </summary>
    public class Hazard : MonoBehaviour
    {
        void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponent<PlayerController>() == null) return;
            if (GameManager.Instance != null) GameManager.Instance.PlayerDied();
        }
    }
}
