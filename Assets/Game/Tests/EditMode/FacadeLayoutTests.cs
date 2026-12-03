using System.Collections.Generic;
using NUnit.Framework;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class FacadeLayoutTests
    {
        static FaceInput Street(BuildingStyle style, float width = 24f, int seed = 1) => new FaceInput
        {
            width = width, y0 = 0.15f, y1 = 0.15f + 4.2f + 6 * 3.1f, floorHeight = 3.1f, groundHeight = 4.2f,
            hasGround = true, street = true, residential = true, style = style, neighbors = new List<NeighborSpan>(), seed = seed,
        };

        static IEnumerable<Rect> Solids(FacadeLayout l)
        {
            foreach (var w in l.windows) yield return w.rect;
            foreach (var s in l.shops) yield return s.rect;
            if (l.entrance.HasValue) yield return l.entrance.Value;
            foreach (var a in l.ads) yield return a.rect;
        }

        static bool Overlap(Rect a, Rect b) => a.xMin < b.xMax - 1e-3f && b.xMin < a.xMax - 1e-3f && a.yMin < b.yMax - 1e-3f && b.yMin < a.yMax - 1e-3f;

        [TestCase(BuildingStyle.Brownstone)] [TestCase(BuildingStyle.Walkup)] [TestCase(BuildingStyle.CastIronLoft)]
        [TestCase(BuildingStyle.StoneTower)] [TestCase(BuildingStyle.ArtDecoTower)] [TestCase(BuildingStyle.ConcreteTower)]
        public void ElementsStayInsideFace_AndNeverOverlap(BuildingStyle style)
        {
            for (int seed = 0; seed < 50; seed++)
            {
                var f = Street(style, 9f + seed % 30, seed);
                var l = FacadeLayout.Build(f);
                var solids = new List<Rect>(Solids(l));
                foreach (var r in solids)
                {
                    Assert.GreaterOrEqual(r.xMin, -1e-3f); Assert.LessOrEqual(r.xMax, f.width + 1e-3f);
                    Assert.GreaterOrEqual(r.yMin, f.y0 - 1e-3f); Assert.LessOrEqual(r.yMax, f.y1 + 1e-3f);
                }
                for (int i = 0; i < solids.Count; i++)
                for (int j = i + 1; j < solids.Count; j++)
                    Assert.IsFalse(Overlap(solids[i], solids[j]), $"{style} seed {seed}: {solids[i]} overlaps {solids[j]}");
            }
        }

        [Test]
        public void FireEscapes_OnWalkups_AboveGround_NotOverEntrance()
        {
            int found = 0;
            for (int seed = 0; seed < 40; seed++)
            {
                var l = FacadeLayout.Build(Street(BuildingStyle.Walkup, 20f, seed));
                foreach (var fe in l.fireEscapes)
                {
                    found++;
                    Assert.GreaterOrEqual(fe.y0, 0.15f + 4.2f - 1e-3f);
                    if (l.entrance.HasValue) Assert.IsTrue(fe.s1 <= l.entrance.Value.xMin + 1e-3f || fe.s0 >= l.entrance.Value.xMax - 1e-3f);
                }
            }
            Assert.Greater(found, 20);
        }

        [Test]
        public void ExposedSideSpans_GetDetail()
        {
            var f = Street(BuildingStyle.StoneTower, 30f);
            f.street = false; f.y1 = 80f;
            f.neighbors = new List<NeighborSpan> { new NeighborSpan { s0 = 0f, s1 = 30f, top = 20f } };
            var l = FacadeLayout.Build(f);
            Assert.AreEqual(1, l.exposed.Count);
            Assert.AreEqual(20f, l.exposed[0].yMin, 1e-3f);
            Assert.IsTrue(l.windows.Exists(w => w.rect.yMin >= 20f), "tower lot-line windows above the neighbour");
            Assert.IsFalse(l.windows.Exists(w => w.rect.yMin < 20f), "no windows behind the neighbour");
        }

        [Test]
        public void LowRiseExposedSpans_SometimesGetAds()
        {
            int ads = 0;
            for (int seed = 0; seed < 60; seed++)
            {
                var f = Street(BuildingStyle.Walkup, 25f, seed);
                f.street = false;
                ads += FacadeLayout.Build(f).ads.Count;
            }
            Assert.That(ads, Is.InRange(8, 35));
        }

        [Test]
        public void DataStaysInRange_AndLitShareIsRight()
        {
            int lit = 0, total = 0;
            for (int seed = 0; seed < 30; seed++)
            {
                var l = FacadeLayout.Build(Street(BuildingStyle.Walkup, 24f, seed));
                foreach (var w in l.windows)
                {
                    Assert.That(w.room, Is.InRange(0, 11)); Assert.That(w.blind, Is.InRange(0f, 1f));
                    total++; if (w.lit) lit++;
                }
                foreach (var s in l.shops)
                {
                    Assert.That(s.sign, Is.InRange(0, 15)); Assert.That(s.gate, Is.InRange(0f, 1f));
                    // PIZZA, WINE & LIQUOR, FLORIST and BAR only hang over the walk-in gift shops.
                    if (!s.enterable) CollectionAssert.DoesNotContain(new[] { 1, 7, 9, 13 }, s.sign);
                }
            }
            Assert.That(lit / (float)total, Is.InRange(0.14f, 0.26f));
        }

        [Test]
        public void ReservedShop_IsEnterableBay()
        {
            var f = Street(BuildingStyle.Walkup, 24f);
            f.reservedShop = new Vector2(4f, 14f);
            var l = FacadeLayout.Build(f);
            var bay = l.shops.Find(s => s.enterable);
            Assert.AreEqual(4f, bay.rect.xMin, 1e-3f); Assert.AreEqual(14f, bay.rect.xMax, 1e-3f);
        }

        [Test]
        public void NarrowFace_DropsExtrasInsteadOfOverlapping()
        {
            var l = FacadeLayout.Build(Street(BuildingStyle.Walkup, 4f));
            Assert.IsFalse(l.entrance.HasValue && l.shops.Count > 0);
            Assert.AreEqual(0, l.fireEscapes.Count);
        }

        [Test]
        public void SameSeed_SameLayout()
        {
            var a = FacadeLayout.Build(Street(BuildingStyle.CastIronLoft, 22f, 9));
            var b = FacadeLayout.Build(Street(BuildingStyle.CastIronLoft, 22f, 9));
            Assert.AreEqual(a.windows.Count, b.windows.Count);
            for (int i = 0; i < a.windows.Count; i++) Assert.AreEqual(a.windows[i].rect, b.windows[i].rect);
        }
    }
}
