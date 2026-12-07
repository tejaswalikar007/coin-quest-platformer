using UnityEngine;

namespace Week3
{
    /// <summary>
    /// Chase enemy (red beetle): patrols until the player comes inside the detection radius,
    /// then chases; if the player escapes or the chase runs long it returns to its patrol spot
    /// and goes back to patrolling. It refuses to step off a ledge, so it cannot fall out of the level.
    /// </summary>
    public class ChaseEnemy : EnemyBase
    {
        [Header("Detection")]
        public float detectRadius = 5.5f;
        public float verticalReach = 3f;

        [Header("Chase")]
        public float chaseSpeed = 3.4f;
        public float loseDistance = 1.5f;
        public float chaseTimeout = 6f;
        public float patrolRange = 3.5f;

        enum State { Patrol, Chase, Return }

        State state = State.Patrol;
        float direction = 1f;
        float pauseTimer;
        float lostTimer;
        float chaseTimer;
        float returnTimer;
        float homeX;

        protected override void Start()
        {
            base.Start();
            homeX = transform.position.x;
        }

        void FixedUpdate()
        {
            if (dead) return;

            if (player == null)
            {
                player = FindObjectOfType<PlayerController>();
                return;
            }

            float dx = player.transform.position.x - transform.position.x;
            float dy = player.transform.position.y - transform.position.y;
            float distance = Mathf.Sqrt(dx * dx + dy * dy);

            switch (state)
            {
                case State.Patrol: PatrolStep(distance, dy); break;
                case State.Chase: ChaseStep(distance, dx); break;
                default: ReturnStep(); break;
            }

            if (sr != null)
            {
                sr.color = state == State.Chase
                    ? new Color(1f, 0.55f, 0.55f, 1f)
                    : Color.white;
            }
        }

        void PatrolStep(float distance, float dy)
        {
            if (distance < detectRadius && Mathf.Abs(dy) < verticalReach)
            {
                state = State.Chase;
                chaseTimer = 0f;
                lostTimer = 0f;
                return;
            }

            if (pauseTimer > 0f)
            {
                pauseTimer -= Time.fixedDeltaTime;
                StopHorizontal();
                return;
            }

            if (ReachedLaneEdge(homeX, patrolRange, direction))
            {
                direction = -direction;
                pauseTimer = 0.4f;
                StopHorizontal();
                return;
            }

            MoveHorizontal(direction, moveSpeed);
        }

        void ChaseStep(float distance, float dx)
        {
            chaseTimer += Time.fixedDeltaTime;

            if (distance > detectRadius * loseDistance || chaseTimer > chaseTimeout)
            {
                lostTimer += Time.fixedDeltaTime;
                if (lostTimer > 0.8f)
                {
                    state = State.Return;
                    returnTimer = 0f;
                    StopHorizontal();
                    return;
                }
            }
            else
            {
                lostTimer = 0f;
            }

            if (Mathf.Abs(dx) < 0.15f)
            {
                StopHorizontal();
                return;
            }

            float dir = Mathf.Sign(dx);

            // Do not run off the platform edge or into a wall; keep the spot and wait.
            float chaseLeash = patrolRange + 2.5f;
            bool atLeash = Mathf.Abs(transform.position.x - homeX) >= chaseLeash
                           && Mathf.Sign(dx) == Mathf.Sign(transform.position.x - homeX);
            if (atLeash)
            {
                // Keep the chaser on its safe, flat section instead of entering a gap.
                state = State.Return;
                returnTimer = 0f;
                StopHorizontal();
                return;
            }

            MoveHorizontal(dir, chaseSpeed);
        }

        void ReturnStep()
        {
            returnTimer += Time.fixedDeltaTime;

            if (Mathf.Abs(transform.position.x - homeX) < 0.25f || returnTimer > 4f)
            {
                state = State.Patrol;
                pauseTimer = 0.2f;
                StopHorizontal();
                return;
            }

            float dir = Mathf.Sign(homeX - transform.position.x);

            MoveHorizontal(dir, moveSpeed);
        }
    }
}
