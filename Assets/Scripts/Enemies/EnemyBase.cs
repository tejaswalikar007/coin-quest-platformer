using UnityEngine;

namespace Week3
{
    /// <summary>
    /// Shared enemy behaviour: wall / ledge probes, horizontal movement, and contact rules
    /// (landing on an enemy stomps it, touching its side hurts the player).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public abstract class EnemyBase : MonoBehaviour
    {
        public float moveSpeed = 2f;

        protected Rigidbody2D rb;
        protected SpriteRenderer sr;
        protected Collider2D body;
        protected PlayerController player;
        protected bool dead;
        readonly RaycastHit2D[] probeHits = new RaycastHit2D[8];
        readonly Collider2D[] groundHits = new Collider2D[8];

        protected virtual void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            sr = GetComponent<SpriteRenderer>();
            body = GetComponent<Collider2D>();
            rb.freezeRotation = true;
            rb.gravityScale = 3f;
            rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }

        protected virtual void Start()
        {
            player = FindObjectOfType<PlayerController>();

            // Enemies should not physically block one another while walking their routes.
            EnemyBase[] enemies = FindObjectsOfType<EnemyBase>();
            for (int i = 0; i < enemies.Length; i++)
            {
                EnemyBase other = enemies[i];
                if (other != null && other != this && body != null && other.body != null)
                    Physics2D.IgnoreCollision(body, other.body, true);
            }
        }

        /// <summary>True when there is a solid level collider just below the probe point ahead.</summary>
        protected bool GroundAhead(float direction)
        {
            if (body == null) return false;

            // Probe just beyond the leading foot and slightly below it. The old ray started
            // inside the enemy's collider on some sprite pivots, so it could miss the floor
            // and make the patrol reverse in place every few frames.
            Bounds bounds = body.bounds;
            float lead = bounds.extents.x + 0.18f;
            Vector2 origin = new Vector2(bounds.center.x + Mathf.Sign(direction) * lead, bounds.min.y - 0.04f);
            int hitCount = Physics2D.OverlapBoxNonAlloc(origin, new Vector2(0.14f, 0.24f), 0f, groundHits);
            for (int i = 0; i < hitCount; i++)
            {
                Collider2D hit = groundHits[i];
                if (hit == null || hit == body) continue;
                if (hit.isTrigger) continue;
                if (hit.GetComponent<LevelGeometry>() != null) return true;
            }
            return false;
        }

        /// <summary>True when a wall is directly ahead.</summary>
        protected bool WallAhead(float direction)
        {
            if (body == null) return false;

            Bounds bounds = body.bounds;
            Vector2 origin = new Vector2(bounds.center.x + Mathf.Sign(direction) * (bounds.extents.x + 0.04f), bounds.center.y);
            int hitCount = Physics2D.RaycastNonAlloc(origin, new Vector2(Mathf.Sign(direction), 0f), probeHits, 0.22f);
            for (int i = 0; i < hitCount; i++)
            {
                Collider2D hit = probeHits[i].collider;
                if (hit == null || hit == body) continue;
                if (hit.isTrigger) continue;
                if (hit.GetComponent<LevelGeometry>() != null) return true;
            }
            return false;
        }

        protected void MoveHorizontal(float direction, float speed)
        {
            rb.velocity = new Vector2(direction * speed, rb.velocity.y);
            if (sr != null && Mathf.Abs(direction) > 0.01f) sr.flipX = direction < 0f;
        }

        protected void StopHorizontal()
        {
            rb.velocity = new Vector2(0f, rb.velocity.y);
        }

        protected bool ReachedLaneEdge(float homeX, float range, float direction)
        {
            float offset = transform.position.x - homeX;
            return direction > 0f ? offset >= range : offset <= -range;
        }

        void OnCollisionEnter2D(Collision2D collision)
        {
            if (dead) return;

            PlayerController touching = collision.collider.GetComponent<PlayerController>();
            if (touching == null) return;

            bool fromAbove = touching.Velocity.y < 0.5f
                             && touching.transform.position.y > transform.position.y + 0.6f;

            if (fromAbove)
            {
                touching.Bounce();
                Die();
            }
            else if (GameManager.Instance != null)
            {
                GameManager.Instance.PlayerDied();
            }
        }

        protected void Die()
        {
            if (dead) return;
            dead = true;
            if (AudioManager.Instance != null) AudioManager.Instance.Play(Sfx.Stomp);
            ParticleBurst.Spawn(transform.position + Vector3.up * 0.5f, new Color(0.78f, 0.45f, 0.9f), 18);
            Destroy(gameObject);
        }
    }
}
