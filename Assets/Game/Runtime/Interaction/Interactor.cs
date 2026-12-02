using NycGame.Player;
using NycGame.UI;
using UnityEngine;

namespace NycGame.Interaction
{
    /// <summary>Finds the nearest usable <see cref="IInteractable"/> in front of the player and fires it on E.</summary>
    public class Interactor : MonoBehaviour
    {
        [SerializeField] float reach = 1.4f;
        [SerializeField] float forwardOffset = 0.7f;
        [SerializeField] float height = 1.2f;

        readonly Collider[] hits = new Collider[16];
        IInteractable current;

        public bool Enabled { get; set; } = true;

        void Update()
        {
            current = Enabled ? FindNearest() : null;
            GameUI.Instance?.SetPrompt(current != null ? current.Prompt : null);
            if (current != null && GameInput.Interact != null && GameInput.Interact.WasPressedThisFrame())
                current.Interact();
        }

        IInteractable FindNearest()
        {
            Vector3 origin = transform.position + Vector3.up * height + transform.forward * forwardOffset;
            int count = Physics.OverlapSphereNonAlloc(origin, reach, hits, ~0, QueryTriggerInteraction.Collide);
            IInteractable best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var interactable = hits[i].GetComponentInParent<IInteractable>();
                if (interactable == null || !interactable.CanInteract) continue;
                float d = (hits[i].ClosestPoint(origin) - origin).sqrMagnitude;
                if (d < bestDist) { bestDist = d; best = interactable; }
            }
            return best;
        }
    }
}
