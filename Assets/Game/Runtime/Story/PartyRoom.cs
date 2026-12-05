using NycGame.World;
using UnityEngine;

namespace NycGame.Story
{
    /// <summary>
    /// The party in the additive Penthouse scene: the guests, and a spot for each gift that shows up
    /// once the player has brought it (bouquet on the bar, pizza on the table, bottle by the stools).
    /// </summary>
    public class PartyRoom : MonoBehaviour
    {
        public static PartyRoom Instance { get; private set; }

        [Tooltip("Indexed by Gift: Flowers, Pizza, Wine.")]
        public GameObject[] giftSpots = new GameObject[3];
        public GuestReaction[] guests = new GuestReaction[0];

        void Awake()
        {
            Instance = this;
            foreach (var spot in giftSpots) if (spot != null) spot.SetActive(false);
        }

        void Start()
        {
            // The scene loads during the ride up, so the gifts the player carries already show.
            if (Evening.Instance != null && Evening.Instance.Arrived) ShowGifts(Evening.Instance.Gifts);
            if (Evening.Instance != null && Evening.Instance.State == EveningState.Night) Cheer(false);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void ShowGifts(int mask)
        {
            for (int i = 0; i < giftSpots.Length; i++)
                if (giftSpots[i] != null) giftSpots[i].SetActive((mask & (1 << i)) != 0);
        }

        public void Cheer(bool on)
        {
            foreach (var guest in guests) if (guest != null) guest.Cheer(on);
        }
    }
}
