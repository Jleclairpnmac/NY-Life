using NycGame.Interaction;
using UnityEngine;

namespace NycGame.Story
{
    /// <summary>A shop counter with one gift on it. Interacting pops the gift into the player's hand.</summary>
    public class GiftCounter : MonoBehaviour, IInteractable
    {
        public Gift gift;
        public Transform item;

        public string Prompt => gift switch
        {
            Gift.Flowers => "Buy flowers",
            Gift.Pizza => "Grab a pizza",
            _ => "Pick up a bottle of wine",
        };

        public bool CanInteract => Evening.Instance != null && !Evening.Instance.Arrived && !Evening.Instance.Has(gift)
            && Evening.Instance.State != EveningState.Opening;

        public void Interact()
        {
            if (!CanInteract) return;
            Evening.Instance.Collect(gift, item);
            item = null;
        }
    }
}
