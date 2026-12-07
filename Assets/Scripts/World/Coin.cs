using UnityEngine;

namespace Week3
{
    /// <summary>
    /// Collectible coin: trigger contact, adds to the HUD counter, plays the coin sound,
    /// spawns a gold particle burst and removes itself.
    /// </summary>
    public class Coin : MonoBehaviour
    {
        public int value = 1;
        bool taken;

        void OnTriggerEnter2D(Collider2D other)
        {
            if (taken) return;
            if (other.GetComponent<PlayerController>() == null) return;

            taken = true;
            if (GameManager.Instance != null) GameManager.Instance.AddCoin(value);
            if (AudioManager.Instance != null) AudioManager.Instance.Play(Sfx.Coin);
            ParticleBurst.Spawn(transform.position, new Color(1f, 0.87f, 0.2f), 18);
            Destroy(gameObject);
        }
    }
}
