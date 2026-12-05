using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

namespace NycGame.Story
{
    /// <summary>Catmull-Rom helpers for the directed camera paths. Pure, so it is unit tested.</summary>
    public static class CameraPath
    {
        public static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        /// <summary>Point at <paramref name="t"/> (0..1) along an open spline through every point; the ends are mirrored.</summary>
        public static Vector3 Evaluate(Vector3[] points, float t)
        {
            int n = points.Length;
            if (n == 1) return points[0];
            float f = Mathf.Clamp01(t) * (n - 1);
            int i = Mathf.Min(Mathf.FloorToInt(f), n - 2);
            float u = f - i;
            Vector3 p1 = points[i], p2 = points[i + 1];
            Vector3 p0 = i > 0 ? points[i - 1] : 2f * p1 - p2;
            Vector3 p3 = i + 2 < n ? points[i + 2] : 2f * p2 - p1;
            return CatmullRom(p0, p1, p2, p3, u);
        }
    }

    /// <summary>
    /// The title flyover and the dive to the player. While the title is up the camera drifts on a slow
    /// arc southwest of the Meridian with the sun behind it; on the first click it dives down the
    /// avenue, turns into the street and hands over to the player camera.
    /// </summary>
    [RequireComponent(typeof(CinemachineCamera))]
    public class OpeningShot : MonoBehaviour
    {
        public Vector3 crown = new Vector3(415f, 215f, 310f);
        public float orbitRadius = 285f, orbitHeight = 175f, orbitDegrees = 30f, orbitCenterDegrees = 225f, orbitPeriod = 70f;
        public Vector3[] dive =
        {
            new Vector3(335f, 120f, 165f),
            new Vector3(335f, 55f, 220f),
            new Vector3(362f, 18f, 250f),
            new Vector3(415f, 5.5f, 251f),
        };
        public Vector3 diveLookEnd = new Vector3(415f, 3.2f, 300f);
        public float diveSeconds = 5.5f, handoverSeconds = 1.6f;

        CinemachineCamera cam;
        float attractTime;
        bool attracting;

        void Awake()
        {
            cam = GetComponent<CinemachineCamera>();
            cam.Priority = 20;
        }

        public void StartAttract()
        {
            attracting = true;
            attractTime = orbitPeriod * 0.25f;
            cam.enabled = true;
            PlaceAttract();
        }

        void LateUpdate()
        {
            if (!attracting) return;
            attractTime += Time.unscaledDeltaTime;
            PlaceAttract();
        }

        void PlaceAttract()
        {
            float phase = attractTime / orbitPeriod * Mathf.PI * 2f;
            float a = (orbitCenterDegrees + orbitDegrees * Mathf.Sin(phase)) * Mathf.Deg2Rad;
            var pos = new Vector3(crown.x + Mathf.Cos(a) * orbitRadius, orbitHeight + 12f * Mathf.Sin(phase * 0.5f), crown.z + Mathf.Sin(a) * orbitRadius);
            transform.SetPositionAndRotation(pos, Quaternion.LookRotation(crown + Vector3.up * 8f - pos));
        }

        /// <summary>Flies the dive, then hands the view to the player camera. Yields until the player can move.</summary>
        public IEnumerator Dive()
        {
            attracting = false;
            var points = new Vector3[dive.Length + 1];
            points[0] = transform.position;
            dive.CopyTo(points, 1);
            Quaternion startRot = transform.rotation;

            for (float t = 0f; t < diveSeconds; t += Time.deltaTime)
            {
                float k = Ease(t / diveSeconds);
                var pos = CameraPath.Evaluate(points, k);
                var ahead = CameraPath.Evaluate(points, Mathf.Min(1f, k + 0.04f));
                // Look along the path at first, then settle on the tower door where the player stands.
                var along = Quaternion.LookRotation((ahead - pos).sqrMagnitude > 1e-4f ? ahead - pos : transform.forward);
                var atDoor = Quaternion.LookRotation(diveLookEnd - pos);
                var look = Quaternion.Slerp(along, atDoor, Mathf.SmoothStep(0f, 1f, (k - 0.55f) / 0.45f));
                transform.SetPositionAndRotation(pos, Quaternion.Slerp(startRot, look, Mathf.SmoothStep(0f, 1f, k / 0.2f)));
                yield return null;
            }

            var brain = Camera.main != null ? Camera.main.GetComponent<CinemachineBrain>() : null;
            if (brain != null) brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, handoverSeconds);
            cam.enabled = false;
            yield return new WaitForSeconds(handoverSeconds * 0.6f);
        }

        static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
        }
    }
}
