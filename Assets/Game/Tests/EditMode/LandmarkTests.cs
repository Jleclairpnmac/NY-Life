using NUnit.Framework;
using NycGame.City;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class LandmarkTests
    {
        static CityGrid Grid() => AssetDatabaseGrid();
        static CityGrid AssetDatabaseGrid() =>
            UnityEditor.AssetDatabase.LoadAssetAtPath<CityLayout>("Assets/Game/Settings/CityLayout.asset").CreateGrid();

        [Test]
        public void AllSixArePlaced_WithRealHeights()
        {
            var p = LandmarkBuilder.Placements(Grid());
            Assert.AreEqual(6, p.Count);
            var esb = p.Find(x => x.kind == Landmark.EmpireState);
            Assert.AreEqual(381f, esb.roof, 1f); Assert.AreEqual(443f, esb.tip, 1f);
            Assert.AreEqual(319f, p.Find(x => x.kind == Landmark.Chrysler).tip, 1f);
            var wtc = p.Find(x => x.kind == Landmark.OneWorldTrade);
            Assert.AreEqual(417f, wtc.roof, 1f); Assert.AreEqual(541f, wtc.tip, 1f);
            foreach (var x in p) if (x.kind >= Landmark.PencilA && x.kind <= Landmark.PencilC) Assert.That(x.tip, Is.InRange(426f, 472f));
        }

        [Test]
        public void OutsideGrid_FarFromMeridian_InsideFarPlane()
        {
            var g = Grid();
            var size = g.TotalSize;
            var hero = new Vector2(415f, 310f);
            foreach (var x in LandmarkBuilder.Placements(g))
            {
                var r = new Rect(x.center - x.footprint / 2, x.footprint);
                Assert.IsFalse(r.Overlaps(new Rect(0, 0, size.x, size.y)), $"{x.kind} overlaps the grid");
                Assert.GreaterOrEqual(Vector2.Distance(x.center, hero), 450f, $"{x.kind} too close");
                Assert.Less(Vector2.Distance(x.center, hero), 2900f, $"{x.kind} beyond the far plane");
            }
        }

        [Test]
        public void Directions_MatchManhattan()
        {
            var p = LandmarkBuilder.Placements(Grid());
            var hero = new Vector2(415f, 310f);
            Assert.Less(p.Find(x => x.kind == Landmark.EmpireState).center.y, hero.y);
            Assert.Greater(p.Find(x => x.kind == Landmark.Chrysler).center.x, hero.x);
            Assert.Greater(p.Find(x => x.kind == Landmark.PencilA).center.y, hero.y);
            Assert.Less(p.Find(x => x.kind == Landmark.OneWorldTrade).center.y, hero.y - 2000f);
        }

        [Test]
        public void MeshesBuild_WithValidNormals()
        {
            foreach (var x in LandmarkBuilder.Placements(Grid()))
            {
                var mm = new MatMesh();
                LandmarkBuilder.Build(x, mm);
                var (mesh, _) = mm.Build(x.kind.ToString());
                Assert.Greater(mesh.vertexCount, 0);
                foreach (var n in mesh.normals) Assert.AreEqual(1f, n.magnitude, 1e-3f);
                Assert.AreEqual(x.tip, mesh.bounds.max.y, 2f);
                Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void EmpireStateCrown_IsFloodlit()
        {
            var esb = LandmarkBuilder.Placements(Grid()).Find(x => x.kind == Landmark.EmpireState);
            var mm = new MatMesh();
            LandmarkBuilder.Build(esb, mm);
            Assert.Greater(mm[Mat.LimestoneFlood].VertexCount, 0);
        }
    }
}
