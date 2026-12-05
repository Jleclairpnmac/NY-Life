using NUnit.Framework;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class DecoPiecesTests
    {
        static Mesh Build(System.Action<MatMesh> piece, out MatMesh mm)
        {
            mm = new MatMesh();
            piece(mm);
            return mm.Build("piece").mesh;
        }

        static void Check(string name, System.Action<MatMesh> piece, int maxTriangles)
        {
            var mesh = Build(piece, out _);
            int tris = mesh.triangles.Length / 3;
            Assert.Greater(tris, 0, name);
            Assert.LessOrEqual(tris, maxTriangles, name);
            foreach (var n in mesh.normals)
                Assert.That(Mathf.Abs(n.magnitude - 1f) < 0.01f, $"{name} has a bad normal {n}");
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void Pieces_BuildValidMeshes_WithinTriangleBudgets()
        {
            Check("chandelier", mm => DecoPieces.Chandelier(mm, new Vector3(0f, 5f, 0f), 0.6f), 3000);
            Check("piano", mm => DecoPieces.GrandPiano(mm, Vector3.zero, 30f), 2500);
            Check("floor lamp", mm => DecoPieces.FloorLamp(mm, Vector3.zero), 400);
            Check("coffee table", mm => DecoPieces.CoffeeTable(mm, Vector3.zero, 0f, 1.2f, 0.7f, 0.4f), 200);
            Check("bookcase", mm => DecoPieces.Bookcase(mm, Vector3.zero, 90f, 3.6f, 2.6f, 7), 9000);
            Check("back bar", mm => DecoPieces.BackBar(mm, Vector3.zero, 180f, 8f, 1.6f, 3), 9000);
            Check("lantern", mm => DecoPieces.Lantern(mm, Vector3.zero), 300);
            Check("topiary", mm => DecoPieces.Topiary(mm, Vector3.zero), 800);
            Check("rug", mm => DecoPieces.Rug(mm, new Rect(0f, 0f, 3f, 2f), 0.01f), 2);
        }

        [Test]
        public void Piano_FitsItsFootprint_AndStandsOnTheFloor()
        {
            var mesh = Build(mm => DecoPieces.GrandPiano(mm, Vector3.zero, 0f), out _);
            var b = mesh.bounds;
            Assert.AreEqual(0f, b.min.y, 0.01f);
            Assert.LessOrEqual(b.size.x, 1.51f);
            Assert.LessOrEqual(b.size.z, 2.81f);
            Assert.Greater(b.max.z, 1.2f, "bench and keyboard are on the +Z side");
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void Lights_UseTheGlowingKitMaterials()
        {
            Build(mm => DecoPieces.Chandelier(mm, Vector3.up * 5f, 0.6f), out var a);
            Assert.Greater(a[Mat.CrystalGlow].VertexCount, 0);
            Build(mm => DecoPieces.BackBar(mm, Vector3.zero, 0f, 4f, 1.6f, 1), out var b);
            Assert.Greater(b[Mat.GlassShelfLight].VertexCount, 0);
            Build(mm => DecoPieces.Lantern(mm, Vector3.zero), out var c);
            Assert.Greater(c[Mat.LanternGlow].VertexCount, 0);
            Build(mm => DecoPieces.FloorLamp(mm, Vector3.zero), out var d);
            Assert.Greater(d[Mat.LampShade].VertexCount, 0);
        }

        [Test]
        public void Bookcase_IsTheSameForTheSameSeed()
        {
            var a = Build(mm => DecoPieces.Bookcase(mm, Vector3.zero, 0f, 2f, 2.6f, 42), out _);
            var b = Build(mm => DecoPieces.Bookcase(mm, Vector3.zero, 0f, 2f, 2.6f, 42), out _);
            CollectionAssert.AreEqual(a.vertices, b.vertices);
            Object.DestroyImmediate(a);
            Object.DestroyImmediate(b);
        }
    }
}
