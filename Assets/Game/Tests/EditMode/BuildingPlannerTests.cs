using System.Collections.Generic;
using NUnit.Framework;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class BuildingPlannerTests
    {
        static BuildingPlan Make(int seed, float width = 24f, bool avenue = true) =>
            BuildingPlanner.Plan(new Rect(0, 0, width, 30f), 0.15f, new[] { true, false, false, false }, avenue, 190f, new System.Random(seed));

        [Test]
        public void SameSeed_SamePlan()
        {
            var a = Make(7); var b = Make(7);
            Assert.AreEqual(a.style, b.style);
            Assert.AreEqual(a.Top, b.Top, 1e-4f);
            Assert.AreEqual(a.masses.Count, b.masses.Count);
        }

        [Test]
        public void NewStylesAppear()
        {
            var seen = new List<BuildingStyle>();
            for (int s = 0; s < 400; s++) { seen.Add(Make(s).style); seen.Add(Make(s, 14f, false).style); }
            Assert.Contains(BuildingStyle.CastIronLoft, seen);
            Assert.Contains(BuildingStyle.ArtDecoTower, seen);
        }

        [Test]
        public void ArtDeco_HasSetbacks_CastIron_HasTallFloors()
        {
            for (int s = 0; s < 400; s++)
            {
                var p = Make(s, 30f);
                if (p.style == BuildingStyle.ArtDecoTower && p.Top > 60f)
                {
                    Assert.GreaterOrEqual(p.masses.Count, 3);
                    Assert.IsTrue(p.crown);
                }
                if (p.style == BuildingStyle.CastIronLoft) Assert.AreEqual(3.6f, p.floorHeight, 1e-4f);
            }
        }

        [Test]
        public void Neighbors_ArePerSpan()
        {
            var low = Make(1); low.lot = new Rect(0, 0, 10, 30); low.masses.Clear(); low.masses.Add(new MassPlan(low.lot, 0.15f, 12f));
            var tall = Make(2); tall.lot = new Rect(10, 0, 20, 30); tall.masses.Clear(); tall.masses.Add(new MassPlan(tall.lot, 0.15f, 80f));
            for (int i = 0; i < 4; i++) { low.street[i] = false; tall.street[i] = false; }
            BuildingPlanner.ComputeNeighbors(new List<BuildingPlan> { low, tall });
            var spans = tall.neighbors[3];
            Assert.AreEqual(1, spans.Count);
            Assert.AreEqual(12f, spans[0].top, 1e-3f);
            Assert.AreEqual(30f, spans[0].s1 - spans[0].s0, 1e-3f);
            Assert.AreEqual(0, low.neighbors[3].Count);
        }

        [Test]
        public void PartialNeighbor_LeavesRestOfFaceExposed()
        {
            var a = Make(1); a.lot = new Rect(0, 0, 20, 30); a.masses.Clear(); a.masses.Add(new MassPlan(a.lot, 0.15f, 50f));
            var b = Make(2); b.lot = new Rect(20, 0, 15, 10); b.masses.Clear(); b.masses.Add(new MassPlan(b.lot, 0.15f, 20f));
            for (int i = 0; i < 4; i++) { a.street[i] = false; b.street[i] = false; }
            BuildingPlanner.ComputeNeighbors(new List<BuildingPlan> { a, b });
            var spans = a.neighbors[1];
            Assert.AreEqual(1, spans.Count);
            Assert.AreEqual(10f, spans[0].s1 - spans[0].s0, 1e-3f);
        }
    }
}
