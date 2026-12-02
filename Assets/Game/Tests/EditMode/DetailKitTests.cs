using NUnit.Framework;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class DetailKitTests
    {
        [TestCase(KitPiece.FireEscapeFloor, 300)] [TestCase(KitPiece.FireEscapeStair, 200)] [TestCase(KitPiece.AcUnit, 60)]
        [TestCase(KitPiece.Awning, 80)] [TestCase(KitPiece.Canopy, 120)] [TestCase(KitPiece.Gate, 40)]
        [TestCase(KitPiece.WaterTower, 600)] [TestCase(KitPiece.Vent, 80)] [TestCase(KitPiece.CorniceBracket, 40)]
        public void PieceIsValid_AndWithinBudget(KitPiece piece, int maxTriangles)
        {
            var mm = new MatMesh();
            DetailKit.Add(mm, piece, Matrix4x4.identity, Vector3.one);
            var (mesh, _) = mm.Build(piece.ToString());
            Assert.Greater(mesh.triangles.Length, 0);
            Assert.LessOrEqual(mesh.triangles.Length / 3, maxTriangles);
            Assert.AreEqual(mesh.triangles.Length / 3, DetailKit.Triangles(piece));
            foreach (var n in mesh.normals) Assert.AreEqual(1f, n.magnitude, 1e-3f);
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void Transform_MovesAndScalesPiece()
        {
            var mm = new MatMesh();
            var at = new Vector3(100f, 20f, -50f);
            DetailKit.Add(mm, KitPiece.Gate, Matrix4x4.TRS(at, Quaternion.Euler(0f, 90f, 0f), Vector3.one), new Vector3(3f, 2.5f, 1f));
            var (mesh, _) = mm.Build("gate");
            var b = mesh.bounds;
            Assert.AreEqual(at.y + 1.25f, b.center.y, 0.05f);
            Assert.AreEqual(3f, b.size.z, 0.05f);
            Assert.AreEqual(2.5f, b.size.y, 0.05f);
            Object.DestroyImmediate(mesh);
        }
    }
}
