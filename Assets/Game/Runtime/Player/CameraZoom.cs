using NycGame.UI;
using NycGame.World;
using Unity.Cinemachine;
using UnityEngine;

namespace NycGame.Player
{
    /// <summary>Mouse-wheel zoom on the third-person camera, limited per area (tight indoors, wide on the terrace).</summary>
    public class CameraZoom : MonoBehaviour
    {
        [SerializeField] CinemachineThirdPersonFollow follow;
        [SerializeField] AreaTracker areaTracker;
        [SerializeField] float minDistance = 2f;
        [SerializeField] float maxDistance = 6f;
        [SerializeField] float defaultDistance = 3.5f;
        [SerializeField] float wheelStep = 0.5f;
        [SerializeField] float smoothing = 6f;

        float chosen;

        void Start() => chosen = defaultDistance;

        void Update()
        {
            if (follow == null) return;
            if (GameUI.Instance == null || GameUI.Instance.IsPlaying)
            {
                float wheel = GameInput.Zoom?.ReadValue<float>() ?? 0f;
                if (Mathf.Abs(wheel) > 0.01f) chosen = Mathf.Clamp(chosen - Mathf.Sign(wheel) * wheelStep, minDistance, maxDistance);
            }

            float target = chosen;
            switch (areaTracker != null ? areaTracker.Current : Area.Street)
            {
                case Area.Elevator: target = Mathf.Min(target, 1.9f); break;
                case Area.Lobby:
                case Area.Penthouse: target = Mathf.Min(target, 3f); break;
                case Area.Terrace: target = Mathf.Max(target, 4.5f); break;
            }
            follow.CameraDistance = Mathf.Lerp(follow.CameraDistance, target, 1f - Mathf.Exp(-smoothing * Time.deltaTime));
        }
    }
}
