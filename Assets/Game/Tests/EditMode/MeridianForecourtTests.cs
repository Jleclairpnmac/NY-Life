using NUnit.Framework;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class MeridianForecourtTests
    {
        static readonly Rect[] Pools = { HeroTowerBuilder.WestPool, HeroTowerBuilder.EastPool };

        [Test]
        public void Pools_LeaveTheAisleToTheDoorClear()
        {
            foreach (var pool in Pools)
                Assert.IsTrue(pool.xMax <= HeroTowerBuilder.AisleMinX - 2f || pool.xMin >= HeroTowerBuilder.AisleMaxX + 2f, $"{pool} crowds the aisle");
            Assert.LessOrEqual(HeroTowerBuilder.AisleMinX, 413f, "aisle covers the door");
            Assert.GreaterOrEqual(HeroTowerBuilder.AisleMaxX, 417f, "aisle covers the door");
        }

        [Test]
        public void Pools_SitInsideTheForecourt_ClearOfTheFlagsAndSpawn()
        {
            foreach (var pool in Pools)
            {
                Assert.GreaterOrEqual(pool.xMin, HeroTowerBuilder.ForecourtMinX + 3f);
                Assert.LessOrEqual(pool.xMax, HeroTowerBuilder.ForecourtMaxX - 3f);
                Assert.GreaterOrEqual(pool.yMin, HeroTowerBuilder.ForecourtMinZ + 2f, "room to walk in from the sidewalk");
                Assert.LessOrEqual(pool.yMax, HeroLayout.PodiumFront - 3f, "room to walk along the podium");
                foreach (var flag in StreetFurnitureBuilder.FlagSpots)
                    Assert.IsFalse(pool.Contains(flag), $"flag at {flag} stands in a pool");
                Assert.IsFalse(pool.Contains(new Vector2(415f, 262f)), "spawn");
            }
        }

        [Test]
        public void ForecourtTrees_StandBetweenTheWallsAndThePools()
        {
            foreach (float x in new[] { HeroTowerBuilder.WestTreeX, HeroTowerBuilder.EastTreeX })
                foreach (float z in HeroTowerBuilder.ForecourtTreeZ)
                {
                    var planter = new Rect(x - 0.7f, z - 0.7f, 1.4f, 1.4f);
                    foreach (var pool in Pools) Assert.IsFalse(planter.Overlaps(pool), $"planter at {x},{z} hits a pool");
                    Assert.Greater(planter.xMin, HeroTowerBuilder.ForecourtMinX + 0.7f, "clear of the west living wall");
                    Assert.Less(planter.xMax, HeroTowerBuilder.ForecourtMaxX - 0.7f, "clear of the east living wall");
                    Assert.Less(planter.yMax, HeroLayout.PodiumFront);
                }
        }
    }
}
