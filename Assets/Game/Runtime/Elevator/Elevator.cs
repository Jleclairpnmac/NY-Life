using NycGame.Audio;
using NycGame.Player;
using NycGame.UI;
using NycGame.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NycGame.Elevators
{
    /// <summary>
    /// Drives the hero tower's elevator car between the lobby (floor 0) and the penthouse (floor 1).
    /// Loads the penthouse scene additively before going up and never leaves the player stranded.
    /// </summary>
    public class Elevator : MonoBehaviour
    {
        [SerializeField] Transform car;
        [SerializeField] BoxCollider carInterior;
        [SerializeField] Transform carDoorLeft, carDoorRight;
        [SerializeField] Transform[] landingDoorLeft = new Transform[2];
        [SerializeField] Transform[] landingDoorRight = new Transform[2];
        [SerializeField] float[] stopHeights = { 0f, 224f };
        [SerializeField] int topFloorNumber = 57;
        [SerializeField] float doorTravel = 0.55f;
        [SerializeField] float doorSeconds = 1.1f;
        [SerializeField] float travelSeconds = 8f;
        [SerializeField] string penthouseScene = "Penthouse";
        [SerializeField] AudioSource carAudio;

        ElevatorStateMachine machine;
        PlayerController rider;
        Camera view;
        int viewMask;
        Vector3 carDoorLeftClosed, carDoorRightClosed;
        readonly Vector3[] landingLeftClosed = new Vector3[2];
        readonly Vector3[] landingRightClosed = new Vector3[2];

        public ElevatorStateMachine Machine => machine;

        void Awake()
        {
            machine = new ElevatorStateMachine(doorSeconds, travelSeconds);
            machine.DestinationRequested += OnDestinationRequested;
            machine.Departed += OnDeparted;
            machine.Arrived += OnArrived;
            machine.DepartureFailed += () => GameUI.Instance?.ShowMessage("The elevator is unavailable right now. Please try again.");

            carDoorLeftClosed = carDoorLeft.localPosition;
            carDoorRightClosed = carDoorRight.localPosition;
            for (int i = 0; i < 2; i++)
            {
                landingLeftClosed[i] = landingDoorLeft[i].localPosition;
                landingRightClosed[i] = landingDoorRight[i].localPosition;
            }
            SetCarHeight(stopHeights[0]);
        }

        public void Call(int floor) => machine.Call(floor);
        public void SelectOther() => machine.SelectOther();

        public string PanelPrompt => machine.CurrentFloor == 0 ? "Go to the penthouse" : "Go down to the lobby";
        public bool IsBusy => machine.State == ElevatorState.Moving || machine.State == ElevatorState.AwaitingDestination;
        public bool IsAt(int floor) => machine.CurrentFloor == floor && !IsBusy;

        void Update()
        {
            machine.Tick(Time.deltaTime);
            ApplyDoors();

            if (machine.State == ElevatorState.Moving)
            {
                float from = stopHeights[machine.CurrentFloor];
                float to = stopHeights[machine.TargetFloor];
                float t = Mathf.SmoothStep(0f, 1f, machine.Travel01);
                SetCarHeight(Mathf.Lerp(from, to, t));
                // The camera's wall check runs in LateUpdate; without this it tests the car where physics last left it.
                Physics.SyncTransforms();
                if (rider != null)
                {
                    float floorF = Mathf.Lerp(machine.CurrentFloor == 0 ? 1 : topFloorNumber, machine.TargetFloor == 0 ? 1 : topFloorNumber, t);
                    GameUI.Instance?.ShowFloor(Mathf.RoundToInt(floorF), machine.TargetFloor > machine.CurrentFloor);
                }
            }
        }

        void ApplyDoors()
        {
            float open = machine.DoorOpen01;
            float eased = Mathf.SmoothStep(0f, 1f, open) * doorTravel;
            carDoorLeft.localPosition = carDoorLeftClosed + Vector3.left * eased;
            carDoorRight.localPosition = carDoorRightClosed + Vector3.right * eased;

            for (int i = 0; i < 2; i++)
            {
                bool here = machine.CurrentFloor == i && machine.State != ElevatorState.Moving;
                float landing = here ? eased : 0f;
                landingDoorLeft[i].localPosition = landingLeftClosed[i] + Vector3.left * landing;
                landingDoorRight[i].localPosition = landingRightClosed[i] + Vector3.right * landing;
            }
        }

        void OnDestinationRequested(int floor)
        {
            if (floor == 1 && !SceneManager.GetSceneByName(penthouseScene).isLoaded)
            {
                AsyncOperation op = null;
                try { op = SceneManager.LoadSceneAsync(penthouseScene, LoadSceneMode.Additive); }
                catch (System.Exception e) { Debug.LogException(e); }

                if (op == null) { machine.NotifyDestinationReady(false); return; }
                op.completed += _ => machine.NotifyDestinationReady(SceneManager.GetSceneByName(penthouseScene).isLoaded);
                return;
            }
            machine.NotifyDestinationReady(true);
        }

        void OnDeparted(int target)
        {
            var player = FindAnyObjectByType<PlayerController>();
            if (player != null && carInterior.bounds.Contains(player.transform.position + Vector3.up * 0.5f))
            {
                rider = player;
                rider.BeginRide(car);
                rider.GetComponent<AreaTracker>()?.SetOverride(Area.Elevator);
                ShowOnlyCar(true);
            }
            if (carAudio != null) carAudio.Play();
        }

        void OnArrived(int floor)
        {
            SetCarHeight(stopHeights[floor]);   // the last moving frame stops short of 1.0, a few centimetres below the landing
            if (carAudio != null) carAudio.Stop();
            AmbientAudio.Instance?.PlayDing(car.position + Vector3.up * 2.5f);
            if (rider != null)
            {
                ShowOnlyCar(false);
                rider.EndRide();
                rider.GetComponent<AreaTracker>()?.SetOverride(null);
                rider = null;
                GameUI.Instance?.HideFloor();
            }
            if (floor == 0 && SceneManager.GetSceneByName(penthouseScene).isLoaded)
                SceneManager.UnloadSceneAsync(penthouseScene);
        }

        /// <summary>
        /// With the doors shut nothing outside the car can be seen, but the tower's floor slabs cross the shaft. Drawing
        /// only the car and its rider for the ride keeps them from sweeping through the cabin.
        /// </summary>
        void ShowOnlyCar(bool only)
        {
            if (only)
            {
                view = Camera.main;
                if (view == null) return;
                viewMask = view.cullingMask;
                view.cullingMask = (1 << car.gameObject.layer) | (1 << rider.gameObject.layer);
            }
            else if (view != null)
            {
                view.cullingMask = viewMask;
                view = null;
            }
        }

        void SetCarHeight(float y)
        {
            var p = car.position;
            car.position = new Vector3(p.x, y, p.z);
        }
    }
}
