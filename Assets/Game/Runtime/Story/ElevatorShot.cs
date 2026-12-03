using System.Collections;
using NycGame.Elevators;
using NycGame.Player;
using NycGame.UI;
using NycGame.World;
using Unity.Cinemachine;
using UnityEngine;

namespace NycGame.Story
{
    /// <summary>
    /// During the ride the view cuts outside: a camera off the southwest corner of the Meridian rises
    /// with the car, looking up the facade at the bottom and out over the skyline at the top.
    /// </summary>
    [RequireComponent(typeof(CinemachineCamera))]
    public class ElevatorShot : MonoBehaviour
    {
        public Elevator elevator;
        public PlayerController player;
        public Vector2 offset = new Vector2(372f, 262f);
        public float heightAbove = 2f, yaw = -12f, pitchBottom = -14f, pitchTop = 9f, topHeight = 226f;

        CinemachineCamera cam;
        bool riding;

        void Awake()
        {
            cam = GetComponent<CinemachineCamera>();
            cam.Priority = 25;
            cam.enabled = false;
        }

        void Start()
        {
            if (elevator == null) return;
            elevator.Machine.Departed += OnDeparted;
            elevator.Machine.Arrived += OnArrived;
        }

        void OnDestroy()
        {
            if (elevator == null || elevator.Machine == null) return;
            elevator.Machine.Departed -= OnDeparted;
            elevator.Machine.Arrived -= OnArrived;
        }

        void OnDeparted(int target)
        {
            var tracker = player != null ? player.GetComponent<AreaTracker>() : null;
            if (tracker == null || tracker.Current != Area.Elevator) return;
            riding = true;
            SetBlend(CinemachineBlendDefinition.Styles.Cut, 0f);
            Place();
            cam.enabled = true;
        }

        void OnArrived(int floor)
        {
            if (!riding) return;
            riding = false;
            StartCoroutine(CutBack());
        }

        IEnumerator CutBack()
        {
            var ui = GameUI.Instance;
            if (ui != null) yield return ui.Fade(1f, 0.2f);
            SetBlend(CinemachineBlendDefinition.Styles.Cut, 0f);
            cam.enabled = false;
            yield return null;
            if (ui != null) yield return ui.Fade(0f, 0.35f);
        }

        void LateUpdate()
        {
            if (riding) Place();
        }

        void Place()
        {
            float y = player != null ? player.transform.position.y : 0f;
            float k = Mathf.Clamp01(y / topHeight);
            var pos = new Vector3(offset.x, y + heightAbove + 6f * k, offset.y - 10f * k);
            transform.SetPositionAndRotation(pos, Quaternion.Euler(Mathf.Lerp(pitchBottom, pitchTop, Mathf.SmoothStep(0f, 1f, k)), yaw - 25f * k, 0f));
        }

        static void SetBlend(CinemachineBlendDefinition.Styles style, float seconds)
        {
            var brain = Camera.main != null ? Camera.main.GetComponent<CinemachineBrain>() : null;
            if (brain != null) brain.DefaultBlend = new CinemachineBlendDefinition(style, seconds);
        }
    }
}
