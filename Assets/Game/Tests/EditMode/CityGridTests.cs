using System.Linq;
using NUnit.Framework;
using NycGame.City;
using UnityEngine;

namespace NycGame.Tests
{
    public class CityGridTests
    {
        static CityGrid MakeGrid() => new CityGrid(5, 5, 130f, 100f, 30f, 20f);

        [Test]
        public void TotalSize_IncludesBlocksAndAllStreets()
        {
            var grid = MakeGrid();
            Assert.AreEqual(5 * 130f + 6 * 30f, grid.TotalSize.x, 0.001f);
            Assert.AreEqual(5 * 100f + 6 * 20f, grid.TotalSize.y, 0.001f);
        }

        [Test]
        public void FirstBlock_StartsAfterFirstStreet()
        {
            var block = MakeGrid().BlockRect(0, 0);
            Assert.AreEqual(30f, block.xMin, 0.001f);
            Assert.AreEqual(20f, block.yMin, 0.001f);
            Assert.AreEqual(130f, block.width, 0.001f);
            Assert.AreEqual(100f, block.height, 0.001f);
        }

        [Test]
        public void HeroBlock_IsCenter()
        {
            Assert.AreEqual(new Vector2Int(2, 2), MakeGrid().HeroBlock);
        }

        [Test]
        public void StreetRects_CoverAvenuesAndCrossStreets()
        {
            var streets = MakeGrid().StreetRects().ToList();
            Assert.AreEqual(12, streets.Count);
        }

        [Test]
        public void SubdivideBlock_LotsCoverInnerRectWithoutGaps()
        {
            var inner = new Rect(0f, 0f, 121f, 91f);
            var lots = CityGrid.SubdivideBlock(inner, new System.Random(7), 14f, 32f);

            float area = lots.Sum(l => l.width * l.height);
            Assert.AreEqual(inner.width * inner.height, area, 0.01f);

            foreach (var row in lots.GroupBy(l => l.yMin))
            {
                var ordered = row.OrderBy(l => l.xMin).ToList();
                Assert.AreEqual(inner.xMin, ordered[0].xMin, 0.001f);
                Assert.AreEqual(inner.xMax, ordered[ordered.Count - 1].xMax, 0.001f);
                for (int i = 1; i < ordered.Count; i++)
                    Assert.AreEqual(ordered[i - 1].xMax, ordered[i].xMin, 0.001f);
            }
        }

        [Test]
        public void SubdivideBlock_RespectsMinimumLotWidth()
        {
            var inner = new Rect(0f, 0f, 121f, 91f);
            var lots = CityGrid.SubdivideBlock(inner, new System.Random(3), 14f, 32f);
            Assert.That(lots.All(l => l.width >= 14f - 0.001f));
        }

        [Test]
        public void SubdivideBlock_IsDeterministicForSeed()
        {
            var inner = new Rect(0f, 0f, 121f, 91f);
            var a = CityGrid.SubdivideBlock(inner, new System.Random(42), 14f, 32f);
            var b = CityGrid.SubdivideBlock(inner, new System.Random(42), 14f, 32f);
            CollectionAssert.AreEqual(a, b);
        }
    }
}
