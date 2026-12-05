using System.Linq;
using NUnit.Framework;
using NycGame.EditorTools;
using NycGame.Story;
using UnityEngine;

namespace NycGame.Tests
{
    public class PenthousePlanTests
    {
        static float Distance(Vector2 p, Rect r)
        {
            float dx = Mathf.Max(r.xMin - p.x, 0f, p.x - r.xMax);
            float dz = Mathf.Max(r.yMin - p.y, 0f, p.y - r.yMax);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        static Rect[] Obstacles() =>
            PenthousePlan.Items.Where(i => i.Solid).Select(i => i.Footprint)
                .Concat(PenthousePlan.BarBlocks).Concat(PenthousePlan.GlassWalls).Append(PenthousePlan.Core).ToArray();

        [Test]
        public void GiftAndGuestSpots_AreUnchanged()
        {
            var gifts = PenthousePlan.GiftSpots;
            Assert.AreEqual((Gift.Flowers, new Vector3(416.5f, 1.1f, 316.65f), 20f), gifts[0]);
            Assert.AreEqual((Gift.Pizza, new Vector3(407.5f, 0.4f, 312f), 12f), gifts[1]);
            Assert.AreEqual((Gift.Wine, new Vector3(411.6f, 1.1f, 316.6f), 0f), gifts[2]);
            CollectionAssert.AreEqual(new[]
            {
                (402.4f, 300.6f, -70f), (403.6f, 299.4f, -40f), (404.2f, 301.4f, -100f),
                (402.6f, 314.2f, -110f), (403.9f, 315.6f, -150f), (402.5f, 316.4f, -80f),
                (411.2f, 314.4f, 20f), (413.0f, 314.2f, -20f),
            }, PenthousePlan.GuestSpots);
        }

        [Test]
        public void PizzaSitsOnTheSunsetTable()
        {
            var pizza = PenthousePlan.GiftSpots[1].position;
            var table = PenthousePlan.Items.Single(i => i.kind == PieceKind.CoffeeTable && i.Footprint.Contains(new Vector2(pizza.x, pizza.z)));
            Assert.AreEqual(pizza.y, table.height, 0.01f);
        }

        [Test]
        public void TerraceSpot_MatchesTheStory_AndIsClear()
        {
            var go = new GameObject("Evening");
            var spot = go.AddComponent<Evening>().terraceSpot;
            Object.DestroyImmediate(go);
            Assert.AreEqual(new Vector3(403.4f, 224f, 307.2f), spot);
            foreach (var r in Obstacles()) Assert.GreaterOrEqual(Distance(new Vector2(spot.x, spot.z), r), 0.6f, r.ToString());
        }

        [Test]
        public void SolidPieces_StayInsideTheRoomOrOnTheTerrace_AndNeverOverlap()
        {
            var room = PenthousePlan.Room;
            var t = PenthousePlan.Terrace;
            var deck = Rect.MinMaxRect(t.xMin + 0.2f, t.yMin + 0.2f, t.xMax - 0.2f, t.yMax - 0.2f);
            var solid = PenthousePlan.Items.Where(i => i.Solid).ToList();
            foreach (var item in solid)
            {
                var f = item.Footprint;
                bool inside = f.xMin >= room.xMin && f.xMax <= room.xMax && f.yMin >= room.yMin && f.yMax <= room.yMax;
                bool outside = !f.Overlaps(room);
                Assert.IsTrue(inside || outside, $"{item.kind} {item.prop} straddles the glass at {f}");
                Assert.IsTrue(f.xMin >= deck.xMin && f.xMax <= deck.xMax && f.yMin >= deck.yMin && f.yMax <= deck.yMax, $"{item.kind} {item.prop} off the deck at {f}");
                Assert.IsFalse(f.Overlaps(PenthousePlan.Core), $"{item.kind} {item.prop} inside the core");
                foreach (var bar in PenthousePlan.BarBlocks) Assert.IsFalse(f.Overlaps(bar), $"{item.kind} {item.prop} inside the bar");
            }
            for (int a = 0; a < solid.Count; a++)
                for (int b = a + 1; b < solid.Count; b++)
                    Assert.IsFalse(solid[a].Footprint.Overlaps(solid[b].Footprint),
                        $"{solid[a].kind} {solid[a].prop} at {solid[a].Footprint} overlaps {solid[b].kind} {solid[b].prop} at {solid[b].Footprint}");
        }

        [Test]
        public void Walks_FromTheLift_KeepHalfAMetreClear()
        {
            var obstacles = Obstacles();
            foreach (var walk in PenthousePlan.Walks)
            {
                Assert.AreEqual(PenthousePlan.LiftDoor, walk[0]);
                for (int s = 0; s + 1 < walk.Length; s++)
                {
                    float length = Vector2.Distance(walk[s], walk[s + 1]);
                    for (float d = 0f; d <= length; d += 0.1f)
                    {
                        var p = Vector2.Lerp(walk[s], walk[s + 1], d / length);
                        foreach (var r in obstacles) Assert.GreaterOrEqual(Distance(p, r), 0.45f, $"walk to {walk[walk.Length - 1]} blocked at {p} by {r}");
                    }
                }
            }
        }

        [Test]
        public void Walks_ReachTheBarAndAllFourTerraces()
        {
            var ends = PenthousePlan.Walks.Select(w => w[w.Length - 1]).ToList();
            Assert.IsTrue(ends.Any(e => e.y > 313f && e.y < 316f), "bar");
            Assert.IsTrue(ends.Any(e => e.x < PenthousePlan.Room.xMin), "west terrace");
            Assert.IsTrue(ends.Any(e => e.x > PenthousePlan.Room.xMax), "east terrace");
            Assert.IsTrue(ends.Any(e => e.y < PenthousePlan.Room.yMin), "south terrace");
        }

        [Test]
        public void WestTerrace_StaysClear()
        {
            var west = Rect.MinMaxRect(PenthousePlan.Terrace.xMin, PenthousePlan.Terrace.yMin, PenthousePlan.Room.xMin, PenthousePlan.Terrace.yMax);
            foreach (var item in PenthousePlan.Items)
                Assert.IsFalse(item.Footprint.Overlaps(west), $"{item.kind} {item.prop} on the west terrace");
        }

        [Test]
        public void AtMostEightRealTimeLights() => Assert.LessOrEqual(PenthousePlan.Lights.Length + 1, 8);

        [Test]
        public void EveryZoneIsFurnished()
        {
            int Count(PieceKind k, Prop p = Prop.StreetLamp) =>
                PenthousePlan.Items.Count(i => i.kind == k && (k != PieceKind.Prop || i.prop == p));
            Assert.AreEqual(2, Count(PieceKind.Chandelier));
            Assert.AreEqual(1, Count(PieceKind.Piano));
            Assert.AreEqual(2, Count(PieceKind.Bookcase));
            Assert.AreEqual(1, Count(PieceKind.BackBar));
            Assert.AreEqual(2, Count(PieceKind.Prop, Prop.SofaVelvet));
            Assert.AreEqual(1, Count(PieceKind.Prop, Prop.SofaWine));
            Assert.AreEqual(8, Count(PieceKind.Prop, Prop.DiningChair));
            Assert.AreEqual(5, Count(PieceKind.Prop, Prop.BarStool));
            Assert.AreEqual(2, Count(PieceKind.Prop, Prop.Daybed));
            Assert.AreEqual(1, Count(PieceKind.Prop, Prop.FirePit));
            Assert.AreEqual(3, PenthousePlan.Items.Count(i => i.prop == Prop.ArtFancy || i.prop == Prop.ArtTall || i.prop == Prop.ArtWide));
            Assert.GreaterOrEqual(Count(PieceKind.Topiary), 4);
            Assert.GreaterOrEqual(Count(PieceKind.Lantern), 8);
        }
    }
}
