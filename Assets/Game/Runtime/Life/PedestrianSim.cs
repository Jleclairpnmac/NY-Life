using System.Collections.Generic;
using UnityEngine;

namespace NycGame.Life
{
    public enum PedState { Walking, Waiting, Idle }

    public class Pedestrian
    {
        public int id;
        public int model;
        public int edge;
        public float distance, baseSpeed, speed, lateral, lateralTarget, timer, stuckTime;
        public PedState state;
        public Vector2 position, forward;
        public object tag;

        internal float laneBias;
    }

    /// <summary>
    /// People walking the sidewalk graph: corner choices, waiting at the curb for the walk signal, never stopping
    /// in the roadway, keeping their spacing and stepping around the player.
    /// </summary>
    public class PedestrianSim : IPedestrianQuery
    {
        public const float Spacing = 1f;
        public const float AvoidRadius = 1.2f;
        public const float MaxSidestep = 1f;
        public const float CrosswalkSidestep = 1.5f;
        public const float StuckSeconds = 20f;
        public const float MinClearance = 0.6f;

        const float CurbWait = 0.3f;
        const float Accel = 3f;
        const float LateralSpeed = 1.2f;
        const float RoadwayMinSpeed = 0.4f;
        const float FlashingHurry = 1.25f;
        const float LookAhead = 4f;
        const float SameLine = 0.7f;

        readonly RoadNetwork net;
        readonly SignalController signals;
        readonly System.Random rng;
        readonly List<Pedestrian>[] byEdge;
        readonly int[] crosswalkCount;
        int nextId;

        public readonly List<Pedestrian> People = new List<Pedestrian>();
        public readonly List<Pedestrian> Stuck = new List<Pedestrian>();
        public Vector2 PlayerPosition;
        public bool PlayerPresent;
        public float IdleChancePerMeter = 1f / 150f;
        public float CrossChance = 0.5f;

        public PedestrianSim(RoadNetwork network, SignalController signals, int seed)
        {
            net = network;
            this.signals = signals;
            rng = new System.Random(seed);
            byEdge = new List<Pedestrian>[network.edges.Count];
            for (int i = 0; i < byEdge.Length; i++) byEdge[i] = new List<Pedestrian>();
            crosswalkCount = new int[network.crosswalks.Count];
        }

        public Pedestrian Spawn(int edge, float distance, int model, float speed)
        {
            var p = new Pedestrian
            {
                id = nextId++,
                model = model,
                edge = edge,
                distance = distance,
                baseSpeed = speed,
                speed = speed,
            };
            People.Add(p);
            byEdge[edge].Add(p);
            UpdatePose(p);
            return p;
        }

        public void Despawn(Pedestrian p)
        {
            if (People.Remove(p)) byEdge[p.edge].Remove(p);
        }

        public bool AnyOnCrosswalk(int crosswalk) => crosswalkCount[crosswalk] > 0;

        public int CountWithin(Vector2 point, float radius)
        {
            float r2 = radius * radius;
            int count = 0;
            foreach (var p in People)
                if ((p.position - point).sqrMagnitude <= r2) count++;
            return count;
        }

        public void Tick(float dt)
        {
            Stuck.Clear();
            if (dt > 0f)
                foreach (var p in People) Step(p, dt);

            System.Array.Clear(crosswalkCount, 0, crosswalkCount.Length);
            float curb = net.CurbDistance;
            foreach (var p in People)
            {
                var e = net.edges[p.edge];
                if (!e.IsCrosswalk || p.state == PedState.Waiting) continue;
                // About to step off counts too, so a turning car doesn't start across someone's path.
                if (p.distance > curb - 1.5f && p.distance < e.length - curb + 0.3f) crosswalkCount[e.crosswalk]++;
            }
        }

        void Step(Pedestrian p, float dt)
        {
            var e = net.edges[p.edge];
            float curb = net.CurbDistance;
            bool inRoadway = e.IsCrosswalk && p.distance > curb - CurbWait + 0.01f && p.distance < e.length - curb;

            if (p.state == PedState.Idle)
            {
                p.timer -= dt;
                p.speed = 0f;
                if (p.timer > 0f) return;
                p.state = PedState.Walking;
            }

            float desired = p.baseSpeed;
            float limit = float.MaxValue;
            bool curbHeld = false;

            if (e.IsCrosswalk)
            {
                var cw = net.crosswalks[e.crosswalk];
                var walk = signals.Walk(cw.intersection, cw.parallelTo);
                if (!inRoadway && p.distance <= curb - CurbWait + 0.01f && walk != WalkSignal.Walk)
                {
                    limit = curb - CurbWait;
                    curbHeld = true;
                }
                if (inRoadway && walk != WalkSignal.Walk) desired *= FlashingHurry;
            }

            // Leader on the same walking line.
            foreach (var other in byEdge[p.edge])
            {
                if (other == p || other.distance <= p.distance) continue;
                if (Mathf.Abs(other.lateral - p.lateral) >= SameLine) continue;
                limit = Mathf.Min(limit, other.distance - Spacing);
            }

            p.lateralTarget = p.laneBias;
            if (PlayerPresent) AvoidPlayer(p, e, inRoadway, ref limit);

            p.lateral = Mathf.MoveTowards(p.lateral, p.lateralTarget, LateralSpeed * dt);

            p.speed = Mathf.MoveTowards(p.speed, desired, Accel * dt);
            float step = p.speed * dt;
            if (p.distance + step > limit)
            {
                step = Mathf.Max(0f, limit - p.distance);
                p.speed = step / dt;
            }
            if (inRoadway && p.speed < RoadwayMinSpeed)
            {
                p.speed = RoadwayMinSpeed;
                step = p.speed * dt;
            }

            p.state = curbHeld && p.speed < 0.05f ? PedState.Waiting : PedState.Walking;

            if (p.state == PedState.Walking && p.speed < 0.05f) p.stuckTime += dt;
            else p.stuckTime = 0f;
            if (p.stuckTime > StuckSeconds) Stuck.Add(p);

            if (!e.IsCrosswalk && IdleChancePerMeter > 0f && rng.NextDouble() < step * IdleChancePerMeter)
            {
                p.state = PedState.Idle;
                p.timer = 2f + (float)rng.NextDouble() * 3f;
                p.speed = 0f;
                step = 0f;
            }

            p.distance += step;
            while (p.distance >= net.edges[p.edge].length)
            {
                float over = p.distance - net.edges[p.edge].length;
                int next = ChooseNext(net.edges[p.edge]);
                byEdge[p.edge].Remove(p);
                p.edge = next;
                p.distance = over;
                // Crossers fan out across the crosswalk so a waiting crowd doesn't form a single file.
                p.laneBias = ((float)rng.NextDouble() * 2f - 1f) * (net.edges[next].IsCrosswalk ? 1.1f : 0.4f);
                byEdge[p.edge].Add(p);
            }
            float range = net.edges[p.edge].IsCrosswalk ? CrosswalkSidestep : MaxSidestep;
            p.lateral = Mathf.Clamp(p.lateral, -range, range);
            UpdatePose(p);
        }

        void AvoidPlayer(Pedestrian p, WalkEdge e, bool inRoadway, ref float limit)
        {
            var rel = PlayerPosition - e.a;
            float along = Vector2.Dot(rel, e.dir) - p.distance;
            float playerLat = Vector2.Dot(rel, e.right);
            if (along < -0.5f || along > LookAhead || Mathf.Abs(playerLat - p.lateral) > AvoidRadius + 0.3f) return;

            float range = e.IsCrosswalk ? CrosswalkSidestep : MaxSidestep;
            float c1 = Mathf.Clamp(playerLat + AvoidRadius, -range, range);
            float c2 = Mathf.Clamp(playerLat - AvoidRadius, -range, range);
            float clear1 = Mathf.Abs(c1 - playerLat), clear2 = Mathf.Abs(c2 - playerLat);
            float best = Mathf.Abs(clear1 - clear2) < 0.05f
                ? (Mathf.Abs(c1 - p.lateral) <= Mathf.Abs(c2 - p.lateral) ? c1 : c2)
                : (clear1 > clear2 ? c1 : c2);
            p.lateralTarget = best;

            if (inRoadway) return;
            float clearance = Mathf.Abs(best - playerLat);
            if (clearance < MinClearance && along < 1.2f)
            {
                limit = Mathf.Min(limit, p.distance);
                return;
            }
            // Not aside yet: hold back until the sidestep opens enough room.
            if (Mathf.Abs(p.lateral - playerLat) < MinClearance && along > 0f)
                limit = Mathf.Min(limit, p.distance + Mathf.Max(0f, along - 0.7f));
        }

        int ChooseNext(WalkEdge arrived)
        {
            var node = net.nodes[arrived.to];
            int sidewalkAhead = -1;
            var sidewalks = new List<int>(2);
            var crossings = new List<int>(2);
            foreach (int id in node.edges)
            {
                if (id == arrived.reverse) continue;
                var e = net.edges[id];
                if (e.IsCrosswalk) crossings.Add(id);
                else
                {
                    sidewalks.Add(id);
                    if (!arrived.IsCrosswalk) sidewalkAhead = id;
                }
            }

            if (!arrived.IsCrosswalk)
            {
                if (crossings.Count > 0 && (sidewalkAhead < 0 || rng.NextDouble() < CrossChance))
                    return crossings[rng.Next(crossings.Count)];
                if (sidewalkAhead >= 0) return sidewalkAhead;
            }
            else if (sidewalks.Count > 0)
            {
                return sidewalks[rng.Next(sidewalks.Count)];
            }
            if (crossings.Count > 0) return crossings[rng.Next(crossings.Count)];
            return arrived.reverse;
        }

        void UpdatePose(Pedestrian p)
        {
            var e = net.edges[p.edge];
            p.position = e.PointAt(p.distance, p.lateral);
            p.forward = e.dir;
        }
    }
}
