using NycGame.Elevators;
using NycGame.Player;
using NycGame.Story;
using NycGame.World;
using Unity.Cinemachine;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Adds the evening to the City scene: the run owner, the three directed cameras (opening,
    /// elevator, finale) and the player camera's feel (sprint FOV, landing shake).
    /// </summary>
    public static class StorySetup
    {
        public static Evening Build(GameObject player, GameObject mainCamera, Elevator elevator)
        {
            var controller = player.GetComponent<PlayerController>();
            var brain = mainCamera.GetComponent<CinemachineBrain>();
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 1.5f);

            var rig = new GameObject("Story").transform;

            var opening = Cam("OpeningCamera", rig, 48f).gameObject.AddComponent<OpeningShot>();
            var elevatorShot = Cam("ElevatorCamera", rig, 55f).gameObject.AddComponent<ElevatorShot>();
            elevatorShot.elevator = elevator;
            elevatorShot.player = controller;
            var finale = Cam("FinaleCamera", rig, 52f).gameObject.AddComponent<FinaleShot>();

            var evening = new GameObject("Evening").AddComponent<Evening>();
            evening.transform.SetParent(rig, false);
            evening.player = controller;
            evening.areaTracker = player.GetComponent<AreaTracker>();
            evening.opening = opening;
            evening.finale = finale;

            // Player camera feel.
            var playerCam = GameObject.Find("PlayerCamera").GetComponent<CinemachineCamera>();
            var source = player.AddComponent<CinemachineImpulseSource>();
            source.DefaultVelocity = Vector3.down * 0.4f;
            source.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
            source.ImpulseDefinition.ImpulseDuration = 0.22f;
            playerCam.gameObject.AddComponent<CinemachineImpulseListener>();
            var feel = playerCam.gameObject.AddComponent<CameraFeel>();
            feel.player = controller;
            feel.impulse = source;
            return evening;
        }

        static CinemachineCamera Cam(string name, Transform parent, float fov)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var cam = go.AddComponent<CinemachineCamera>();
            cam.Lens.FieldOfView = fov;
            cam.Lens.NearClipPlane = 0.2f;
            cam.Lens.FarClipPlane = 4000f;
            return cam;
        }
    }
}
