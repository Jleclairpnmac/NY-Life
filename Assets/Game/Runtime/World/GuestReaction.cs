using UnityEngine;

namespace NycGame.World
{
    /// <summary>
    /// A rooftop party guest: idles on its own timing, claps on cue a moment after the others, and turns smoothly to
    /// face a point. Expects an Animator with states "Idle" and "Clap".
    /// </summary>
    public class GuestReaction : MonoBehaviour
    {
        [SerializeField] Animator animator;
        [SerializeField] float turnTime = 0.4f;
        [SerializeField] float maxTurnSpeed = 160f;

        bool cheerTarget, cheering, turning;
        float cheerDelay = -1f, targetYaw, yawVelocity;

        /// <summary>Starts (on) or stops clapping after a short random delay, so a group doesn't move in lockstep.</summary>
        public void Cheer(bool on)
        {
            if (on == cheerTarget && (cheerDelay >= 0f || on == cheering)) return;
            cheerTarget = on;
            cheerDelay = Random.Range(0.05f, 0.45f);
        }

        /// <summary>Turns in place (yaw only) to face <paramref name="worldPoint"/>.</summary>
        public void Face(Vector3 worldPoint)
        {
            var to = worldPoint - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude < 1e-4f) return;
            targetYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            turning = true;
        }

        void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
        }

        void Start()
        {
            if (animator == null) return;
            animator.speed = Random.Range(0.92f, 1.08f);
            animator.Play("Idle", 0, Random.value);
        }

        void Update()
        {
            if (cheerDelay >= 0f && (cheerDelay -= Time.deltaTime) < 0f && cheering != cheerTarget)
            {
                cheering = cheerTarget;
                if (animator != null)
                    animator.CrossFadeInFixedTime(cheering ? "Clap" : "Idle", 0.25f, 0, Random.Range(0f, cheering ? 0.4f : 2f));
            }

            if (!turning) return;
            float yaw = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetYaw, ref yawVelocity, turnTime, maxTurnSpeed);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            turning = Mathf.Abs(Mathf.DeltaAngle(yaw, targetYaw)) > 0.5f || Mathf.Abs(yawVelocity) > 1f;
        }
    }
}
