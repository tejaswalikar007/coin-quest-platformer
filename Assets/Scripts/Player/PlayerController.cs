using UnityEngine;

namespace Week3
{
    /// <summary>
    /// Rigidbody2D platformer controller.
    /// Editor / desktop: A-D or arrow keys, Space / W / Up to jump.
    /// Device: the virtual joystick and the jump button both feed the same values,
    /// so touch and keyboard work in the same build.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        public float moveSpeed = 6.5f;
        public float jumpVelocity = 14f;
        public float gravityScale = 2.5f;
        [Tooltip("Falling is heavier than rising; it makes the jump feel snappier.")]
        public float fallGravityScale = 3.3f;

        [Header("Forgiveness")]
        public float coyoteTime = 0.12f;
        public float jumpBufferTime = 0.15f;

        [Header("Ground check")]
        public Vector2 groundCheckSize = new Vector2(0.62f, 0.2f);
        public Vector2 groundCheckOffset = new Vector2(0f, 0.05f);

        Rigidbody2D rb;
        Collider2D body;
        readonly Collider2D[] groundHits = new Collider2D[8];
        bool frozen;
        bool grounded;
        float coyoteTimer;
        float bufferTimer;
        float horizontal;
        GameObject victoryTrophy;
        static Sprite cachedTrophySprite;

        public bool IsGrounded { get { return grounded; } }
        public bool IsFrozen { get { return frozen; } }
        public Vector2 Velocity { get { return rb != null ? rb.velocity : Vector2.zero; } }

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            body = GetComponent<Collider2D>();

            rb.gravityScale = gravityScale;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
        }

        void Update()
        {
            if (frozen)
            {
                horizontal = 0f;
                TouchInput.ClearJump();
                return;
            }

            float keyboard = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) keyboard -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) keyboard += 1f;

            float stick = VirtualJoystick.Value.x;
            horizontal = Mathf.Abs(stick) > 0.15f ? Mathf.Clamp(stick, -1f, 1f) : keyboard;

            bool jumpPressed = Input.GetKeyDown(KeyCode.Space)
                               || Input.GetKeyDown(KeyCode.W)
                               || Input.GetKeyDown(KeyCode.UpArrow)
                               || TouchInput.ConsumeJump();

            if (jumpPressed) bufferTimer = jumpBufferTime;
            else bufferTimer -= Time.deltaTime;

            coyoteTimer = grounded ? coyoteTime : coyoteTimer - Time.deltaTime;
        }

        void FixedUpdate()
        {
            if (frozen)
            {
                rb.velocity = Vector2.zero;
                return;
            }

            grounded = CheckGround();

            rb.velocity = new Vector2(horizontal * moveSpeed, rb.velocity.y);

            if (bufferTimer > 0f && (grounded || coyoteTimer > 0f))
            {
                rb.velocity = new Vector2(rb.velocity.x, jumpVelocity);
                bufferTimer = 0f;
                coyoteTimer = 0f;
                grounded = false;
                if (AudioManager.Instance != null) AudioManager.Instance.Play(Sfx.Jump);
            }

            rb.gravityScale = rb.velocity.y < -0.1f ? fallGravityScale : gravityScale;
        }

        bool CheckGround()
        {
            Vector2 origin = (Vector2)transform.position + groundCheckOffset;
            int hitCount = Physics2D.OverlapBoxNonAlloc(origin, groundCheckSize, 0f, groundHits);
            for (int i = 0; i < hitCount; i++)
            {
                Collider2D c = groundHits[i];
                if (c == null || c == body) continue;
                if (c.isTrigger) continue;
                if (c.GetComponent<LevelGeometry>() != null) return true;
            }
            return false;
        }

        /// <summary>Places the player without momentum (start of level, respawn).</summary>
        public void Teleport(Vector3 position)
        {
            if (rb == null) return;
            rb.velocity = Vector2.zero;
            rb.position = new Vector2(position.x, position.y);
            transform.position = position;
        }

        /// <summary>Brings the player back after a death.</summary>
        public void Respawn(Vector3 position)
        {
            gameObject.SetActive(true);
            frozen = false;
            bufferTimer = 0f;
            coyoteTimer = 0f;
            horizontal = 0f;
            TouchInput.ClearJump();
            rb.simulated = true;
            rb.gravityScale = gravityScale;
            Teleport(position);
        }

        /// <summary>Stops input and motion (level complete).</summary>
        public void Freeze()
        {
            frozen = true;
            horizontal = 0f;
            if (rb != null) rb.velocity = Vector2.zero;
        }

        /// <summary>Shows a small pixel-art cup in front of the runner after winning.</summary>
        public void CelebrateWithTrophy()
        {
            Freeze();
            if (victoryTrophy != null) return;

            victoryTrophy = new GameObject("Victory Trophy");
            victoryTrophy.transform.SetParent(transform, false);
            SpriteRenderer playerSprite = GetComponent<SpriteRenderer>();
            bool facingLeft = playerSprite != null && playerSprite.flipX;
            victoryTrophy.transform.localPosition = new Vector3(facingLeft ? -0.28f : 0.28f, 0.58f, -0.05f);

            SpriteRenderer trophyRenderer = victoryTrophy.AddComponent<SpriteRenderer>();
            trophyRenderer.sprite = TrophySprite();
            trophyRenderer.sortingOrder = playerSprite != null ? playerSprite.sortingOrder + 1 : 11;
        }

        static Sprite TrophySprite()
        {
            if (cachedTrophySprite != null) return cachedTrophySprite;

            const int size = 16;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.SetPixels(new Color[size * size]);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.hideFlags = HideFlags.HideAndDontSave;

            Color32 gold = new Color32(247, 180, 38, 255);
            Color32 lightGold = new Color32(255, 222, 91, 255);
            Color32 shadow = new Color32(171, 91, 24, 255);

            DrawTrophyPixels(texture, 5, 12, 6, 1, lightGold);
            DrawTrophyPixels(texture, 5, 11, 6, 1, gold);
            DrawTrophyPixels(texture, 4, 9, 8, 2, gold);
            DrawTrophyPixels(texture, 5, 8, 6, 1, gold);
            DrawTrophyPixels(texture, 6, 7, 4, 1, gold);
            DrawTrophyPixels(texture, 7, 5, 2, 2, shadow);
            DrawTrophyPixels(texture, 6, 4, 4, 1, gold);
            DrawTrophyPixels(texture, 4, 3, 8, 1, lightGold);
            DrawTrophyPixels(texture, 3, 2, 10, 1, shadow);

            // Handles on both sides of the cup.
            texture.SetPixel(3, 10, gold); texture.SetPixel(2, 9, gold); texture.SetPixel(2, 8, gold);
            texture.SetPixel(3, 7, gold); texture.SetPixel(4, 7, gold);
            texture.SetPixel(12, 10, gold); texture.SetPixel(13, 9, gold); texture.SetPixel(13, 8, gold);
            texture.SetPixel(12, 7, gold); texture.SetPixel(11, 7, gold);

            // A bright edge gives the tiny cup a readable pixel-art highlight.
            texture.SetPixel(5, 10, lightGold); texture.SetPixel(6, 9, lightGold);
            texture.SetPixel(7, 8, lightGold); texture.SetPixel(7, 7, lightGold);
            texture.Apply();
            cachedTrophySprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
            cachedTrophySprite.hideFlags = HideFlags.HideAndDontSave;
            return cachedTrophySprite;
        }

        static void DrawTrophyPixels(Texture2D texture, int x, int y, int width, int height, Color color)
        {
            for (int px = x; px < x + width; px++)
                for (int py = y; py < y + height; py++)
                    texture.SetPixel(px, py, color);
        }

        /// <summary>Bounce after stomping an enemy.</summary>
        public void Bounce()
        {
            if (rb != null) rb.velocity = new Vector2(rb.velocity.x, 10.5f);
        }
    }
}
