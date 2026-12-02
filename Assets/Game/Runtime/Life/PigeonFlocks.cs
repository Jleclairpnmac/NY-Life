using System.Collections.Generic;
using UnityEngine;

namespace NycGame.Life
{
    /// <summary>Small pigeon flocks on the sidewalks near the player that scatter when approached.</summary>
    public class PigeonFlocks : MonoBehaviour
    {
        [SerializeField] CityLife life;
        [SerializeField] Transform player;
        [SerializeField] GameObject pigeonPrefab;
        [SerializeField] int flockCount = 3;

        const float SidewalkTop = 0.15f;
        const float FleeRadius = 3f;
        const float FleeSpeed = 7f;
        const float FleeSeconds = 2.5f;
        const float RespawnSeconds = 6f;
        const float WanderRadius = 1.6f;

        enum Mode { Idle, Peck, Walk }

        class Bird
        {
            public GameObject go;
            public Animator animator;
            public Vector3 home, target, velocity;
            public Mode mode;
            public float timer;
        }

        class Flock
        {
            public readonly List<Bird> birds = new List<Bird>();
            public Vector3 center;
            public bool fleeing, hidden;
            public float timer;
        }

        readonly List<Flock> flocks = new List<Flock>();
        SpawnRing ring;
        System.Random rng;
        Camera cam;

        void Update()
        {
            if (pigeonPrefab == null || life == null || life.Network == null) return;
            if (ring == null) Init();

            var p = player != null ? player.position : Vector3.zero;
            var flat = new Vector2(p.x, p.z);
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            foreach (var flock in flocks) Step(flock, p, flat, dt);
        }

        void Init()
        {
            rng = new System.Random(7331);
            ring = new SpawnRing(SpawnRing.WalkPoints(life.Network, 4f), 7332) { MinDistance = 12f, MaxDistance = 40f, RecycleDistance = 70f };
            for (int f = 0; f < flockCount; f++)
            {
                var flock = new Flock();
                int count = 5 + rng.Next(4);
                for (int i = 0; i < count; i++)
                {
                    var go = Instantiate(pigeonPrefab, transform);
                    flock.birds.Add(new Bird { go = go, animator = go.GetComponentInChildren<Animator>() });
                }
                flocks.Add(flock);
                Hide(flock);
                flock.timer = 0f;
            }
        }

        void Step(Flock flock, Vector3 player, Vector2 flat, float dt)
        {
            if (flock.hidden)
            {
                flock.timer -= dt;
                if (flock.timer <= 0f) TryPlace(flock, flat);
                return;
            }

            if (flock.fleeing)
            {
                flock.timer -= dt;
                foreach (var b in flock.birds)
                {
                    b.go.transform.position += b.velocity * dt;
                    b.go.transform.rotation = Quaternion.LookRotation(new Vector3(b.velocity.x, 0f, b.velocity.z));
                }
                if (flock.timer <= 0f) Hide(flock);
                return;
            }

            if (ring.ShouldRecycle(flat, new Vector2(flock.center.x, flock.center.z)))
            {
                Hide(flock);
                flock.timer = 0f;
                return;
            }

            foreach (var b in flock.birds)
            {
                var pos = b.go.transform.position;
                if ((new Vector2(pos.x, pos.z) - flat).sqrMagnitude < FleeRadius * FleeRadius && Mathf.Abs(player.y - pos.y) < 2f)
                {
                    Flee(flock, player);
                    return;
                }
            }

            foreach (var b in flock.birds)
            {
                b.timer -= dt;
                if (b.timer <= 0f) Choose(b);
                if (b.mode != Mode.Walk) continue;
                var t = b.go.transform;
                var to = b.target - t.position;
                to.y = 0f;
                if (to.magnitude < 0.05f)
                {
                    b.timer = 0f;
                    continue;
                }
                t.position += to.normalized * Mathf.Min(0.35f * dt, to.magnitude);
                t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(to), 1f - Mathf.Exp(-8f * dt));
            }
        }

        void Choose(Bird b)
        {
            double roll = rng.NextDouble();
            b.mode = roll < 0.35 ? Mode.Peck : roll < 0.7 ? Mode.Walk : Mode.Idle;
            b.timer = 1.5f + (float)rng.NextDouble() * 2.5f;
            if (b.mode == Mode.Walk)
            {
                var offset = Random2(WanderRadius);
                b.target = b.home + new Vector3(offset.x, 0f, offset.y);
            }
            Play(b, b.mode == Mode.Peck ? "Peck" : b.mode == Mode.Walk ? "Walk" : "Idle");
        }

        void Flee(Flock flock, Vector3 player)
        {
            flock.fleeing = true;
            flock.timer = FleeSeconds;
            foreach (var b in flock.birds)
            {
                var away = b.go.transform.position - player;
                away.y = 0f;
                if (away.sqrMagnitude < 0.01f) away = Vector3.forward;
                var jitter = Random2(0.6f);
                var dir = (away.normalized + new Vector3(jitter.x, 0f, jitter.y)).normalized;
                b.velocity = dir * FleeSpeed + Vector3.up * (2.5f + (float)rng.NextDouble() * 1.5f);
                Play(b, "Fly");
            }
        }

        void Hide(Flock flock)
        {
            flock.hidden = true;
            flock.fleeing = false;
            flock.timer = RespawnSeconds;
            foreach (var b in flock.birds) b.go.SetActive(false);
        }

        void TryPlace(Flock flock, Vector2 player)
        {
            if (!ring.TryPick(player, IsVisible, _ => true, out var point))
            {
                flock.timer = 1f;
                return;
            }
            var edge = life.Network.edges[point.index];
            flock.center = new Vector3(point.position.x, SidewalkTop, point.position.y);
            flock.hidden = false;
            foreach (var b in flock.birds)
            {
                // Spread along the sidewalk, within its width.
                float along = ((float)rng.NextDouble() * 2f - 1f) * 1.8f;
                float lateral = ((float)rng.NextDouble() * 2f - 1f) * 0.9f;
                var p = point.position + edge.dir * along + edge.right * lateral;
                b.home = new Vector3(p.x, SidewalkTop, p.y);
                b.go.transform.SetPositionAndRotation(b.home, Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f));
                b.go.SetActive(true);
                b.timer = 0f;
            }
        }

        void Play(Bird b, string state)
        {
            if (b.animator != null && b.animator.isActiveAndEnabled) b.animator.CrossFade(state, 0.15f, 0, (float)rng.NextDouble());
        }

        bool IsVisible(Vector2 p)
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return false;
            var v = cam.WorldToViewportPoint(new Vector3(p.x, 0.5f, p.y));
            return v.z > 0f && v.x > -0.1f && v.x < 1.1f && v.y > -0.2f && v.y < 1.2f;
        }

        Vector2 Random2(float radius)
        {
            float a = (float)rng.NextDouble() * Mathf.PI * 2f;
            float r = Mathf.Sqrt((float)rng.NextDouble()) * radius;
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
        }
    }
}
