using System.Collections.Generic;
using NUnit.Framework;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class ShopPlannerTests
    {
        static readonly Vector2Int Hero = new Vector2Int(2, 2);
        static readonly Vector2 HeroCenter = new Vector2(415f, 310f);

        static List<ShopCandidate> Ring()
        {
            var list = new List<ShopCandidate>();
            int id = 0;
            for (int bx = 1; bx <= 3; bx++)
            for (int bz = 1; bz <= 3; bz++)
            {
                if (bx == 2 && bz == 2) continue;
                for (int k = 0; k < 4; k++)
                {
                    var start = new Vector2(100f + bx * 160f + k * 25f, 60f + bz * 120f);
                    list.Add(new ShopCandidate { buildingId = id++, face = 0, faceStart = start, faceDir = Vector2.right, outward = Vector2.down,
                        faceWidth = 10f + k * 3f, lotDepth = 14f + k, groundHeight = k == 0 ? 3.4f : 4.8f, block = new Vector2Int(bx, bz) });
                }
            }
            list.Add(new ShopCandidate { buildingId = id++, face = 0, faceStart = new Vector2(400f, 280f), faceDir = Vector2.right, outward = Vector2.down,
                faceWidth = 20f, lotDepth = 20f, groundHeight = 5f, block = Hero });
            return list;
        }

        [Test]
        public void PicksEightDistinctTypes_OnValidSites()
        {
            var c = Ring();
            var sites = ShopPlanner.Pick(c, Hero, HeroCenter, new List<Vector2>(), 3);
            Assert.AreEqual(8, sites.Count);
            Assert.AreEqual(8, new HashSet<ShopType>(sites.ConvertAll(s => s.type)).Count);
            foreach (var s in sites)
            {
                var cand = c.Find(x => x.buildingId == s.buildingId);
                Assert.AreNotEqual(Hero, cand.block);
                Assert.GreaterOrEqual(cand.groundHeight, ShopPlanner.MinGround);
                Assert.That(s.s1 - s.s0, Is.InRange(ShopPlanner.MinWidth, ShopPlanner.MaxWidth));
                Assert.GreaterOrEqual(s.s0, 0f); Assert.LessOrEqual(s.s1, cand.faceWidth);
                Assert.That(s.depth, Is.InRange(ShopPlanner.MinDepth, ShopPlanner.MaxDepth));
                Assert.LessOrEqual(s.depth, cand.lotDepth - 1f);
                Assert.AreEqual(cand.outward, s.outward);
            }
        }

        [Test]
        public void AtLeastOneShopOnEachSideOfTheMeridian()
        {
            var sites = ShopPlanner.Pick(Ring(), Hero, HeroCenter, new List<Vector2>(), 5);
            var sides = new HashSet<int>();
            foreach (var s in sites)
            {
                var d = s.door - HeroCenter;
                sides.Add(Mathf.Abs(d.x) > Mathf.Abs(d.y) ? (d.x > 0 ? 1 : 3) : (d.y > 0 ? 0 : 2));
            }
            Assert.AreEqual(4, sides.Count);
        }

        [Test]
        public void GiftShops_AreTheNearestShopsSouthWestAndEast()
        {
            for (int seed = 0; seed < 10; seed++)
            {
                var sites = ShopPlanner.Pick(Ring(), Hero, HeroCenter, new List<Vector2>(), seed);
                var giftSides = new HashSet<int>();
                foreach (var s in sites)
                {
                    if (!ShopPlanner.IsGiftShop(s.type)) continue;
                    int side = Side(s.door);
                    giftSides.Add(side);
                    foreach (var other in sites)
                        if (Side(other.door) == side)
                            Assert.LessOrEqual(Vector2.Distance(s.door, HeroCenter), Vector2.Distance(other.door, HeroCenter) + 1e-3f);
                }
                CollectionAssert.AreEquivalent(new[] { 1, 2, 3 }, giftSides);
            }
        }

        static int Side(Vector2 door)
        {
            var d = door - HeroCenter;
            return Mathf.Abs(d.x) > Mathf.Abs(d.y) ? (d.x > 0 ? 1 : 3) : (d.y > 0 ? 0 : 2);
        }

        [Test]
        public void DoorsKeepClearOfProps()
        {
            var c = Ring();
            var props = new List<Vector2>();
            foreach (var cand in c) props.Add(cand.faceStart + cand.faceDir * (cand.faceWidth * 0.5f) + cand.outward * 1f);
            var sites = ShopPlanner.Pick(c, Hero, HeroCenter, props, 7);
            foreach (var s in sites)
            foreach (var p in props)
                Assert.Greater(Vector2.Distance(s.door + s.outward * 1f, p), ShopPlanner.PropClearance - 1e-3f);
        }

        [Test]
        public void SameSeed_SameSites()
        {
            var a = ShopPlanner.Pick(Ring(), Hero, HeroCenter, new List<Vector2>(), 11);
            var b = ShopPlanner.Pick(Ring(), Hero, HeroCenter, new List<Vector2>(), 11);
            for (int i = 0; i < a.Count; i++) { Assert.AreEqual(a[i].buildingId, b[i].buildingId); Assert.AreEqual(a[i].type, b[i].type); }
        }
    }
}
