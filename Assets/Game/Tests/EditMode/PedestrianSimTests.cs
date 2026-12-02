using System.Linq;
using NUnit.Framework;
using NycGame.City;
using NycGame.Life;
using UnityEngine;

namespace NycGame.Tests
{
    public class PedestrianSimTests
    {
        RoadNetwork network;
        SignalController signals;
        PedestrianSim sim;

        void Setup()
        {
            network = RoadNetwork.Build(new CityGrid(5, 5, 130f, 100f, 30f, 20f), 4.5f);
            signals = new SignalController(new SignalTiming(), new float[network.IntersectionCount]);
            sim = new PedestrianSim(network, signals, 11) { IdleChancePerMeter = 0f };
        }

        void Run(float seconds, System.Action each = null)
        {
            for (float t = 0f; t < seconds; t += 0.05f)
            {
                signals.Tick(0.05f);
                sim.Tick(0.05f);
                each?.Invoke();
            }
        }

        WalkEdge CrosswalkEdge(Approach parallelTo) =>
            network.edges.First(e => e.IsCrosswalk && network.crosswalks[e.crosswalk].parallelTo == parallelTo);

        WalkEdge SidewalkEdge() => network.edges.First(e => !e.IsCrosswalk && e.length > 50f);

        bool InRoadway(Pedestrian p)
        {
            var e = network.edges[p.edge];
            return e.IsCrosswalk && p.distance > network.CurbDistance && p.distance < e.length - network.CurbDistance;
        }

        [Test]
        public void WaitsAtCurbForWalk()
        {
            Setup();
            var edge = CrosswalkEdge(Approach.Street);
            var p = sim.Spawn(edge.id, 0f, 0, 1.4f);
            Run(10f);
            Assert.AreEqual(edge.id, p.edge);
            Assert.Less(p.distance, network.CurbDistance);
            Assert.AreEqual(PedState.Waiting, p.state);

            signals.Tick(signals.Timing.StreetGreenStart + 1f - signals.Time);
            Run(5f);
            Assert.IsTrue(p.edge != edge.id || p.distance > network.CurbDistance);
        }

        [Test]
        public void FinishesCrossingWhenHandFlashes()
        {
            Setup();
            var edge = CrosswalkEdge(Approach.Avenue);
            signals.Tick(signals.Timing.avenueGreen - signals.Timing.flashSeconds + 1f);
            Assert.AreEqual(WalkSignal.Flashing, signals.Walk(network.crosswalks[edge.crosswalk].intersection, Approach.Avenue));
            var p = sim.Spawn(edge.id, edge.length * 0.5f, 0, 1.4f);
            float time = 0f;
            while (p.edge == edge.id && time < 30f)
            {
                signals.Tick(0.05f);
                sim.Tick(0.05f);
                time += 0.05f;
                if (p.edge == edge.id && InRoadway(p)) Assert.Greater(p.speed, 0f);
            }
            Assert.AreNotEqual(edge.id, p.edge);
        }

        [Test]
        public void KeepsSpacing()
        {
            Setup();
            var edge = SidewalkEdge();
            var slow = sim.Spawn(edge.id, 12f, 0, 1.2f);
            var fast = sim.Spawn(edge.id, 10f, 0, 1.6f);
            Run(20f, () =>
            {
                if (slow.edge == edge.id && fast.edge == edge.id)
                    Assert.GreaterOrEqual(slow.distance - fast.distance, 0.95f);
            });
        }

        [Test]
        public void StepsAroundPlayer()
        {
            Setup();
            var edge = SidewalkEdge();
            var p = sim.Spawn(edge.id, 10f, 0, 1.4f);
            sim.PlayerPosition = edge.PointAt(14f, 0f);
            sim.PlayerPresent = true;
            float closest = float.MaxValue, time = 0f;
            bool passed = false;
            while (!passed && time < 15f)
            {
                signals.Tick(0.05f);
                sim.Tick(0.05f);
                time += 0.05f;
                closest = Mathf.Min(closest, Vector2.Distance(p.position, sim.PlayerPosition));
                passed = p.edge != edge.id || p.distance > 15f;
            }
            Assert.IsTrue(passed, "walker never got past the player");
            Assert.GreaterOrEqual(closest, 0.6f);
        }

        [Test]
        public void CrossesOrContinues_RoughlyHalfAndHalf()
        {
            Setup();
            var arriving = network.edges.First(e => !e.IsCrosswalk && network.nodes[e.to].edges.Any(x => network.edges[x].IsCrosswalk));
            int crossings = 0;
            for (int i = 0; i < 400; i++)
            {
                var p = sim.Spawn(arriving.id, arriving.length - 0.01f, 0, 1.4f);
                sim.Tick(0.05f);
                Assert.AreNotEqual(arriving.id, p.edge);
                Assert.AreNotEqual(arriving.reverse, p.edge);
                if (network.edges[p.edge].IsCrosswalk) crossings++;
                sim.Despawn(p);
            }
            Assert.That(crossings, Is.InRange(140, 260));
        }

        [Test]
        public void ReportsCrosswalkOccupancy()
        {
            Setup();
            var edge = CrosswalkEdge(Approach.Avenue);
            Assert.IsFalse(sim.AnyOnCrosswalk(edge.crosswalk));
            var p = sim.Spawn(edge.id, edge.length * 0.5f, 0, 1.4f);
            sim.Tick(0.05f);
            Assert.IsTrue(InRoadway(p));
            Assert.IsTrue(sim.AnyOnCrosswalk(edge.crosswalk));
            sim.Despawn(p);
            sim.Tick(0.05f);
            Assert.IsFalse(sim.AnyOnCrosswalk(edge.crosswalk));
        }

        [Test]
        public void SoakKeepsPeopleMoving()
        {
            Setup();
            sim.IdleChancePerMeter = 1f / 150f;
            var rng = new System.Random(5);
            for (int i = 0; i < 80; i++)
            {
                var e = network.edges[rng.Next(network.edges.Count)];
                sim.Spawn(e.id, (float)rng.NextDouble() * e.length * 0.9f, 0, 1.2f + (float)rng.NextDouble() * 0.4f);
            }
            int stuck = 0;
            var start = sim.People.ToDictionary(p => p, p => p.position);
            Run(300f, () => stuck += sim.Stuck.Count);
            Assert.AreEqual(0, stuck);
            Assert.Greater(sim.People.Count(p => Vector2.Distance(start[p], p.position) > 20f), 60);
        }

        [Test]
        public void CountWithinCountsNearbyPeople()
        {
            Setup();
            var edge = SidewalkEdge();
            sim.Spawn(edge.id, 10f, 0, 1.4f);
            sim.Spawn(edge.id, 14f, 0, 1.4f);
            sim.Spawn(edge.id, 40f, 0, 1.4f);
            Assert.AreEqual(2, sim.CountWithin(edge.PointAt(12f, 0f), 5f));
        }
    }
}
