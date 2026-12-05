using NUnit.Framework;
using NycGame.EditorTools;
using NycGame.Look;
using UnityEngine;

namespace NycGame.Tests
{
    public class SkylineRingTests
    {
        [Test]
        public void Pick_FavoursMidRiseNearGrid_AndTowersFurtherOut()
        {
            int NearBrick(float outward)
            {
                var rng = new System.Random(5);
                int count = 0;
                for (int i = 0; i < 2000; i++) if (SkylineRing.Pick(rng, outward) == SkylineRing.Archetype.BrickSlab) count++;
                return count;
            }
            Assert.Greater(NearBrick(0f), NearBrick(1f) * 2);
        }

        [Test]
        public void TallTowers_GetAtMostFourBeacons_ShortOnesNone()
        {
            var palette = ScriptableObject.CreateInstance<Palette>();
            var lot = new Rect(0f, 0f, 30f, 30f);
            for (int seed = 0; seed < 200; seed++)
            {
                var mm = new MatMesh();
                var type = (SkylineRing.Archetype)(seed % 5);
                var rng = new System.Random(seed);
                SkylineRing.BuildLot(mm, lot, type, rng, palette);
                int beacons = mm[Mat.AviationLight].VertexCount / 24;
                Assert.LessOrEqual(beacons, 4);
                if (type == SkylineRing.Archetype.BrickSlab) Assert.AreEqual(0, beacons);
            }
            Object.DestroyImmediate(palette);
        }

        [Test]
        public void CrownedTowers_HaveMatteRoofs_NotStainless()
        {
            var palette = ScriptableObject.CreateInstance<Palette>();
            int slate = 0, copper = 0;
            for (int seed = 0; seed < 60; seed++)
            {
                var mm = new MatMesh();
                SkylineRing.BuildLot(mm, new Rect(seed * 37f, seed * 11f, 30f, 30f), SkylineRing.Archetype.CrownedTower, new System.Random(seed), palette);
                Assert.AreEqual(0, mm[Mat.StainlessCrown].VertexCount);
                if (mm[Mat.FarSlate].VertexCount > 0) slate++;
                if (mm[Mat.FarCopper].VertexCount > 0) copper++;
            }
            Assert.AreEqual(60, slate + copper);
            Assert.Greater(slate, 0);
            Assert.Greater(copper, 0);
            Object.DestroyImmediate(palette);
        }

        [Test]
        public void VertexColour_IsStoredOnlyWhenSet()
        {
            var plain = new MeshBuilder(1);
            plain.AddBox(Vector3.zero, Vector3.one, 0, 1f);
            var plainMesh = plain.Build("plain");
            Assert.AreEqual(0, plainMesh.colors.Length);

            var tinted = new MeshBuilder(1);
            tinted.AddBox(Vector3.zero, Vector3.one, 0, 1f);
            tinted.Color = new Color(0.2f, 0.4f, 0.6f, 0.5f);
            tinted.AddBox(Vector3.one * 3f, Vector3.one, 0, 1f);
            var tintedMesh = tinted.Build("tinted");
            Assert.AreEqual(tintedMesh.vertexCount, tintedMesh.colors.Length);
            Assert.AreEqual(Color.white, tintedMesh.colors[0]);
            Assert.AreEqual(0.5f, tintedMesh.colors[tintedMesh.vertexCount - 1].a, 1e-4f);

            Object.DestroyImmediate(plainMesh);
            Object.DestroyImmediate(tintedMesh);
        }
    }
}
