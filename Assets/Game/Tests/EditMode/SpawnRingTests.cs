using NUnit.Framework;
using NycGame.City;
using NycGame.Life;
using UnityEngine;

namespace NycGame.Tests
{
    public class SpawnRingTests
    {
        RoadNetwork network;

        [SetUp]
        public void Build() => network = RoadNetwork.Build(new CityGrid(5, 5, 130f, 100f, 30f, 20f), 4.5f);

        static readonly Vector2 Player = new Vector2(415f, 262f);

        static bool NorthCone(Vector2 p)
        {
            var d = p - Player;
            return d.sqrMagnitude > 0.01f && Vector2.Angle(Vector2.up, d) < 45f;
        }

        [Test]
        public void PicksStayInRingAndOutOfView()
        {
            var ring = new SpawnRing(SpawnRing.LanePoints(network, 10f), 1);
            int found = 0;
            for (int i = 0; i < 500; i++)
            {
                if (!ring.TryPick(Player, NorthCone, _ => true, out var p)) continue;
                found++;
                float d = Vector2.Distance(Player, p.position);
                Assert.GreaterOrEqual(d, ring.MinDistance);
                Assert.LessOrEqual(d, ring.MaxDistance);
                Assert.IsFalse(NorthCone(p.position));
            }
            Assert.Greater(found, 400);
        }

        [Test]
        public void WalkPointsAlsoWork()
        {
            var ring = new SpawnRing(SpawnRing.WalkPoints(network, 10f), 2);
            Assert.IsTrue(ring.TryPick(Player, _ => false, _ => true, out var p));
            Assert.AreEqual(network.edges[p.index].PointAt(p.distance, 0f), p.position);
        }

        [Test]
        public void RecyclesBeyondRecycleDistance()
        {
            var ring = new SpawnRing(SpawnRing.LanePoints(network, 10f), 1);
            Assert.IsTrue(ring.ShouldRecycle(Player, Player + new Vector2(201f, 0f)));
            Assert.IsFalse(ring.ShouldRecycle(Player, Player + new Vector2(199f, 0f)));
        }

        [Test]
        public void MinDistanceOverrideAllowsClosePoints()
        {
            var ring = new SpawnRing(SpawnRing.LanePoints(network, 5f), 3);
            bool close = false;
            for (int i = 0; i < 300 && !close; i++)
                if (ring.TryPick(Player, _ => false, _ => true, out var p, 8f))
                    close = Vector2.Distance(Player, p.position) < ring.MinDistance;
            Assert.IsTrue(close);
        }

        [Test]
        public void FailsWhenNothingIsFree()
        {
            var ring = new SpawnRing(SpawnRing.LanePoints(network, 10f), 1);
            Assert.IsFalse(ring.TryPick(Player, _ => false, _ => false, out _));
        }
    }
}
