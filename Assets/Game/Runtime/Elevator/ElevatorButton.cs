using NycGame.Interaction;
using UnityEngine;

namespace NycGame.Elevators
{
    /// <summary>Call button on a landing, or the panel inside the car.</summary>
    public class ElevatorButton : MonoBehaviour, IInteractable
    {
        public enum Kind { Call, Panel }

        [SerializeField] Elevator elevator;
        [SerializeField] Kind kind = Kind.Call;
        [SerializeField] int floor;
        [SerializeField] Renderer lamp;
        [SerializeField] Color lampOn = new Color(1f, 0.75f, 0.35f);

        MaterialPropertyBlock block;
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        void Awake()
        {
            if (elevator == null) elevator = FindAnyObjectByType<Elevator>();
        }

        public string Prompt => kind == Kind.Panel ? elevator.PanelPrompt : "Call the elevator";

        public bool CanInteract => elevator != null && !elevator.IsBusy &&
            (kind == Kind.Panel || !elevator.IsAt(floor) || elevator.Machine.DoorOpen01 < 1f);

        public void Interact()
        {
            if (kind == Kind.Panel) elevator.SelectOther();
            else elevator.Call(floor);
        }

        void Update()
        {
            if (lamp == null || elevator == null) return;
            block ??= new MaterialPropertyBlock();
            bool lit = elevator.IsBusy && (kind == Kind.Panel || elevator.Machine.TargetFloor == floor);
            block.SetColor(EmissionColor, lit ? lampOn * 4f : lampOn * 0.3f);
            lamp.SetPropertyBlock(block);
        }
    }
}
