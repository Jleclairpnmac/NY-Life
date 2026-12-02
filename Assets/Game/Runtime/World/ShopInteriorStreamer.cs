using UnityEngine;

namespace NycGame.World
{
    /// <summary>Enables shop interiors (meshes, lights, clerk) only when the player is near; shells stay on.</summary>
    public class ShopInteriorStreamer : MonoBehaviour
    {
        public Transform player;
        public GameObject[] interiors;
        public float enableDistance = 40f, disableDistance = 50f;

        float timer;

        void Start() => Refresh();

        void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = 0.25f;
            Refresh();
        }

        void Refresh()
        {
            if (player == null || interiors == null) return;
            var p = player.position;
            foreach (var interior in interiors)
            {
                if (interior == null) continue;
                float d = Vector3.Distance(p, interior.transform.position);
                if (interior.activeSelf && d > disableDistance) interior.SetActive(false);
                else if (!interior.activeSelf && d < enableDistance) interior.SetActive(true);
            }
        }
    }
}
