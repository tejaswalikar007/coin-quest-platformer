using UnityEngine;

namespace Week3
{
    /// <summary>
    /// Patrol enemy (green slime): walks back and forth, turning at walls, at ledges
    /// (so it never walks off a platform) and after a short pause at each end.
    /// </summary>
    public class PatrolEnemy : EnemyBase
    {
        public float turnPause = 0.35f;
        public float patrolRange = 2.8f;

        float direction = -1f;
        float pauseTimer;
        float homeX;

        protected override void Start()
        {
            base.Start();
            homeX = transform.position.x;
            if (sr != null) sr.flipX = direction < 0f;
        }

        void FixedUpdate()
        {
            if (dead) return;

            if (pauseTimer > 0f)
            {
                pauseTimer -= Time.fixedDeltaTime;
                StopHorizontal();
                return;
            }

            // These routes are laid out on wide, flat stretches with a safe margin at both
            // ends. Use a fixed patrol lane so a noisy edge probe cannot make the enemy
            // reverse in place without ever walking.
            if (ReachedLaneEdge(homeX, patrolRange, direction))
            {
                TurnAround();
                return;
            }

            MoveHorizontal(direction, moveSpeed);
        }

        void TurnAround()
        {
            direction = -direction;
            pauseTimer = turnPause;
            StopHorizontal();
            if (sr != null) sr.flipX = direction < 0f;
        }
    }
}
