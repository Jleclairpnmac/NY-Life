using Unity.Cinemachine;
using UnityEngine;

namespace NycGame.Player
{
    /// <summary>
    /// Player-camera feel: the lens widens while sprinting and a hard landing gives a small shake
    /// through a Cinemachine impulse.
    /// </summary>
    [RequireComponent(typeof(CinemachineCamera))]
    public class CameraFeel : MonoBehaviour
    {
        public PlayerController player;
        public CinemachineImpulseSource impulse;
        public float baseFov = 60f, sprintFov = 67f, fovSeconds = 0.25f;
        public float hardLandingSpeed = 6.5f, landingForce = 0.35f;

        CinemachineCamera cam;
        float fovVelocity, lastY, fallSpeed;
        bool wasGrounded = true;

        void Awake() => cam = GetComponent<CinemachineCamera>();

        void Start()
        {
            if (player != null) lastY = player.transform.position.y;
        }

        void LateUpdate()
        {
            if (player == null || Time.deltaTime <= 0f) return;

            float sprint = player.RunSpeed > 0f ? Mathf.InverseLerp(0.55f, 0.95f, player.PlanarSpeed / player.RunSpeed) : 0f;
            var lens = cam.Lens;
            lens.FieldOfView = Mathf.SmoothDamp(lens.FieldOfView, Mathf.Lerp(baseFov, sprintFov, sprint), ref fovVelocity, fovSeconds);
            cam.Lens = lens;

            float y = player.transform.position.y;
            if (!player.IsRiding)
            {
                float vy = (y - lastY) / Time.deltaTime;
                if (!player.IsGrounded) fallSpeed = Mathf.Max(fallSpeed, -vy);
                if (player.IsGrounded && !wasGrounded && fallSpeed > hardLandingSpeed && impulse != null)
                    impulse.GenerateImpulseWithForce(landingForce * Mathf.Clamp(fallSpeed / hardLandingSpeed, 1f, 2f));
                if (player.IsGrounded) fallSpeed = 0f;
                wasGrounded = player.IsGrounded;
            }
            lastY = y;
        }
    }
}
