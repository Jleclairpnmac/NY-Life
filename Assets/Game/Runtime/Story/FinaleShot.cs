using Unity.Cinemachine;
using UnityEngine;

namespace NycGame.Story
{
    /// <summary>
    /// The crane shot at the west rail: starts low over the player's shoulder on the sunset and rises
    /// slowly while the city lights up and the fireworks start. Values are world space, set for the
    /// terrace spot in <see cref="Evening.terraceSpot"/>.
    /// </summary>
    [RequireComponent(typeof(CinemachineCamera))]
    public class FinaleShot : MonoBehaviour
    {
        // The terrace is under 4 m deep between the glass (x 405) and the rail (x 401.2), so the camera stands beside
        // him on it, looking south-west: he is on the left third facing the sun on the right, rail in the lower third.
        // It then rises clear of the roof and swings to face the sunset and the show.
        public Vector3 startPosition = new Vector3(404.6f, 225.9f, 309.6f);
        public Vector3 endPosition = new Vector3(404.4f, 232.5f, 311.5f);
        public Vector3 startLook = new Vector3(330.9f, 222.6f, 227.7f);
        public Vector3 endLook = new Vector3(190f, 231f, 300f);
        public float craneSeconds = 24f, blendBackSeconds = 2.2f;

        CinemachineCamera cam;
        float t, settleFrom, settleT, settleSeconds;
        bool running, settling;

        void Awake()
        {
            cam = GetComponent<CinemachineCamera>();
            cam.Priority = 30;
            cam.enabled = false;
        }

        public void Begin()
        {
            var brain = Camera.main != null ? Camera.main.GetComponent<CinemachineBrain>() : null;
            if (brain != null) brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);
            t = 0f;
            running = true;
            settling = false;
            Place(0f);
            cam.enabled = true;
        }

        public void End()
        {
            var brain = Camera.main != null ? Camera.main.GetComponent<CinemachineBrain>() : null;
            if (brain != null) brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, blendBackSeconds);
            cam.enabled = false;
            running = false;
        }

        /// <summary>Finishes the crane in <paramref name="seconds"/> from wherever it is, then holds the end pose for the show.</summary>
        public void Settle(float seconds)
        {
            settleFrom = Mathf.Clamp01(t / craneSeconds);
            settleT = 0f;
            settleSeconds = Mathf.Max(0.01f, seconds);
            settling = true;
        }

        void LateUpdate()
        {
            if (!running) return;
            t += Time.deltaTime;
            if (!settling)
            {
                Place(Mathf.Clamp01(t / craneSeconds));
                return;
            }
            settleT += Time.deltaTime;
            Place(Mathf.Lerp(settleFrom, 1f, Mathf.SmoothStep(0f, 1f, settleT / settleSeconds)));
        }

        void Place(float k)
        {
            float e = Mathf.SmoothStep(0f, 1f, k);
            var pos = Vector3.Lerp(startPosition, endPosition, e);
            var look = Vector3.Lerp(startLook, endLook, e);
            transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos));
        }
    }
}
