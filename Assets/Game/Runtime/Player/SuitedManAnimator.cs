using UnityEngine;

namespace NycGame.Player
{
    /// <summary>
    /// Procedural walk/run/idle/jump animation for the placeholder suited character. Swaps out once a
    /// rigged Mixamo model with an Animator replaces the placeholder.
    /// </summary>
    public class SuitedManAnimator : MonoBehaviour
    {
        [SerializeField] PlayerController player;
        [SerializeField] Transform hips;
        [SerializeField] Transform torso;
        [SerializeField] Transform head;
        [SerializeField] Transform thighL, thighR, shinL, shinR;
        [SerializeField] Transform upperArmL, upperArmR, forearmL, forearmR;
        [SerializeField] float strideLength = 1.35f;

        float phase;
        float hipsBaseY;
        float lookTimer;
        float lookYaw;
        float lookYawTarget;

        void Start()
        {
            if (hips != null) hipsBaseY = hips.localPosition.y;
            lookTimer = Random.Range(3f, 7f);
        }

        void LateUpdate()
        {
            if (player == null) return;
            float speed = player.IsRiding ? 0f : player.PlanarSpeed;
            float run01 = Mathf.InverseLerp(1.6f, player.RunSpeed, speed);
            float move01 = Mathf.Clamp01(speed / 1.2f);
            phase += speed / strideLength * Time.deltaTime * Mathf.PI;
            float s = Mathf.Sin(phase);
            float c = Mathf.Cos(phase);

            float legSwing = Mathf.Lerp(24f, 42f, run01) * move01;
            float armSwing = Mathf.Lerp(18f, 50f, run01) * move01;
            float lean = Mathf.Lerp(2f, 12f, run01) * move01;

            bool airborne = !player.IsGrounded && !player.IsRiding;
            if (airborne)
            {
                Set(thighL, -35f); Set(thighR, 10f); Set(shinL, 55f); Set(shinR, 20f);
                Set(upperArmL, -25f, 0f, 12f); Set(upperArmR, -25f, 0f, -12f);
                Set(forearmL, -30f); Set(forearmR, -30f);
            }
            else
            {
                Set(thighL, s * legSwing);
                Set(thighR, -s * legSwing);
                Set(shinL, Mathf.Max(0f, -c) * legSwing * 1.3f + 4f);
                Set(shinR, Mathf.Max(0f, c) * legSwing * 1.3f + 4f);
                Set(upperArmL, -s * armSwing, 0f, 6f);
                Set(upperArmR, s * armSwing, 0f, -6f);
                Set(forearmL, -Mathf.Lerp(8f, 70f, run01));
                Set(forearmR, -Mathf.Lerp(8f, 70f, run01));
            }

            float breathe = Mathf.Sin(Time.time * 0.6f * Mathf.PI * 2f) * 0.006f * (1f - move01);
            float bob = Mathf.Abs(c) * 0.035f * move01;
            if (hips != null) hips.localPosition = new Vector3(hips.localPosition.x, hipsBaseY + bob + breathe, hips.localPosition.z);
            if (torso != null) torso.localRotation = Quaternion.Euler(lean, s * 4f * move01, 0f);

            UpdateIdleLook(move01);
        }

        void UpdateIdleLook(float move01)
        {
            if (head == null) return;
            if (move01 > 0.05f)
            {
                lookYawTarget = 0f;
                lookTimer = Random.Range(3f, 7f);
            }
            else if ((lookTimer -= Time.deltaTime) <= 0f)
            {
                lookYawTarget = Mathf.Approximately(lookYawTarget, 0f) ? Random.Range(-45f, 45f) : 0f;
                lookTimer = Random.Range(2f, 5f);
            }
            lookYaw = Mathf.Lerp(lookYaw, lookYawTarget, 3f * Time.deltaTime);
            head.localRotation = Quaternion.Euler(0f, lookYaw, 0f);
        }

        static void Set(Transform t, float x, float y = 0f, float z = 0f)
        {
            if (t != null) t.localRotation = Quaternion.Euler(x, y, z);
        }
    }
}
