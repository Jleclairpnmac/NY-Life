using System.Collections.Generic;
using UnityEngine;

namespace NycGame.Life
{
    /// <summary>A candidate spawn location: a lane (segment id) or walking edge id, and a distance along it.</summary>
    public struct SpawnPoint
    {
        public int index;
        public float distance;
        public Vector2 position;
    }

    /// <summary>Picks spawn points in a ring around the player, out of view, so agents never pop in on screen.</summary>
    public class SpawnRing
    {
        public float MinDistance = 60f;
        public float MaxDistance = 180f;
        public float RecycleDistance = 200f;

        const int Attempts = 32;

        readonly List<SpawnPoint> points;
        readonly System.Random rng;

        public SpawnRing(List<SpawnPoint> points, int seed)
        {
            this.points = points;
            rng = new System.Random(seed);
        }

        public static List<SpawnPoint> LanePoints(RoadNetwork n, float spacing)
        {
            var list = new List<SpawnPoint>();
            for (int id = 0; id < n.LaneCount; id++)
            {
                var seg = n.segments[id];
                for (float d = spacing * 0.5f; d < seg.length - 6f; d += spacing)
                    list.Add(new SpawnPoint { index = id, distance = d, position = seg.PointAt(d, out _) });
            }
            return list;
        }

        public static List<SpawnPoint> WalkPoints(RoadNetwork n, float spacing)
        {
            var list = new List<SpawnPoint>();
            foreach (var e in n.edges)
            {
                if (e.IsCrosswalk) continue;
                for (float d = spacing * 0.5f; d < e.length; d += spacing)
                    list.Add(new SpawnPoint { index = e.id, distance = d, position = e.PointAt(d, 0f) });
            }
            return list;
        }

        public bool TryPick(Vector2 player, System.Func<Vector2, bool> visible, System.Func<SpawnPoint, bool> free,
            out SpawnPoint p, float minDistanceOverride = -1f)
        {
            float min = minDistanceOverride >= 0f ? minDistanceOverride : MinDistance;
            float min2 = min * min, max2 = MaxDistance * MaxDistance;
            for (int i = 0; i < Attempts && points.Count > 0; i++)
            {
                var c = points[rng.Next(points.Count)];
                float d2 = (c.position - player).sqrMagnitude;
                if (d2 < min2 || d2 > max2) continue;
                if (visible(c.position) || !free(c)) continue;
                p = c;
                return true;
            }
            p = default;
            return false;
        }

        public bool ShouldRecycle(Vector2 player, Vector2 agent) =>
            (agent - player).sqrMagnitude > RecycleDistance * RecycleDistance;
    }
}
