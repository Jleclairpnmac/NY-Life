using UnityEngine;

namespace NycGame.World
{
    /// <summary>Shop clerk: plays the idle clip and turns to face the player when they come close.</summary>
    public class ShopClerk : MonoBehaviour
    {
        public float turnRange = 4f, turnSpeed = 120f;

        Transform player;
        Quaternion rest;

        void OnEnable()
        {
            rest = transform.rotation;
            var animator = GetComponentInChildren<Animator>();
            if (animator != null) animator.Play("Idle", 0, Random.value);
            if (player == null)
            {
                var tracker = FindAnyObjectByType<AreaTracker>();
                if (tracker != null) player = tracker.transform;
            }
        }

        void Update()
        {
            var target = rest;
            if (player != null)
            {
                var to = player.position - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude < turnRange * turnRange && to.sqrMagnitude > 0.01f) target = Quaternion.LookRotation(to);
            }
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);
        }
    }
}
