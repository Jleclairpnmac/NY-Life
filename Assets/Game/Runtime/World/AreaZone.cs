using UnityEngine;

namespace NycGame.World
{
    public enum Area { Street, Lobby, Elevator, Penthouse, Terrace }

    /// <summary>Trigger volume naming the area the player is in. Higher priority wins on overlap.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public class AreaZone : MonoBehaviour
    {
        public Area area = Area.Lobby;
        public int priority = 1;

        void Reset() => GetComponent<BoxCollider>().isTrigger = true;
    }
}
