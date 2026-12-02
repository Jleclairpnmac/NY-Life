using NUnit.Framework;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class MeshBuilderTests
    {
        [Test]
        public void Box_Has24VerticesAnd36Indices()
        {
            var mb = new MeshBuilder(1);
            mb.AddBox(Vector3.zero, Vector3.one, 0, 1f);
            var mesh = mb.Build("box");
            Assert.AreEqual(24, mesh.vertexCount);
            Assert.AreEqual(36, mesh.GetIndices(0).Length);
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void BoxUVs_ScaleWithWorldSize()
        {
            var mb = new MeshBuilder(1);
            mb.AddBox(Vector3.zero, new Vector3(4f, 2f, 4f), 0, 2f);
            var mesh = mb.Build("box");
            float maxU = 0f, maxV = 0f;
            foreach (var uv in mesh.uv)
            {
                maxU = Mathf.Max(maxU, Mathf.Abs(uv.x));
                maxV = Mathf.Max(maxV, Mathf.Abs(uv.y));
            }
            Assert.AreEqual(2f, maxU, 0.01f);
            Assert.AreEqual(2f, maxV, 0.01f);
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void Submeshes_StaySeparate()
        {
            var mb = new MeshBuilder(2);
            mb.AddBox(Vector3.zero, Vector3.one, 0, 1f);
            mb.AddQuad(Vector3.zero, Vector3.right, Vector3.right + Vector3.up, Vector3.up, 1, 1f);
            var mesh = mb.Build("mixed");
            Assert.AreEqual(2, mesh.subMeshCount);
            Assert.AreEqual(36, mesh.GetIndices(0).Length);
            Assert.AreEqual(6, mesh.GetIndices(1).Length);
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void TriangleFrontFaces_MatchVertexNormals()
        {
            var mb = new MeshBuilder(1);
            mb.AddBox(new Vector3(3f, 1f, 2f), new Vector3(2f, 4f, 6f), 0, 1f);
            mb.AddQuad(Vector3.zero, Vector3.forward, new Vector3(1f, 0f, 1f), Vector3.right, 0, Vector2.zero, Vector2.one);
            var mesh = mb.Build("winding");
            var v = mesh.vertices;
            var n = mesh.normals;
            var t = mesh.GetTriangles(0);
            for (int i = 0; i < t.Length; i += 3)
            {
                // Unity treats clockwise triangles as front-facing, so the front normal is Cross(v1 - v0, v2 - v0).
                var front = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                Assert.Greater(Vector3.Dot(front, n[t[i]]), 0f, $"triangle {i / 3} faces away from its normal");
            }
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void QuadData_IsStoredInUv2_AndDefaultsToZero()
        {
            var mb = new MeshBuilder(1);
            mb.AddQuad(Vector3.zero, Vector3.right, Vector3.right + Vector3.up, Vector3.up, 0, 1f);
            mb.AddQuad(Vector3.zero, Vector3.right, Vector3.right + Vector3.up, Vector3.up, 0, Vector2.zero, Vector2.one, new Vector4(3f, 1f, 0.5f, 2f));
            var mesh = mb.Build("data");
            var data = new System.Collections.Generic.List<Vector4>();
            mesh.GetUVs(2, data);
            Assert.AreEqual(8, data.Count);
            Assert.AreEqual(Vector4.zero, data[0]);
            Assert.AreEqual(new Vector4(3f, 1f, 0.5f, 2f), data[7]);
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void MatMeshBuild_KeepsUv2()
        {
            var mm = new MatMesh();
            mm.Quad(Mat.Steel, Vector3.zero, Vector3.right, Vector3.right + Vector3.up, Vector3.up, 1f);
            mm.Quad(Mat.Window, Vector3.zero, Vector3.right, Vector3.right + Vector3.up, Vector3.up, Vector2.zero, Vector2.one, new Vector4(5f, 0f, 0f, 1f));
            var (mesh, _) = mm.Build("mm");
            var data = new System.Collections.Generic.List<Vector4>();
            mesh.GetUVs(2, data);
            Assert.AreEqual(mesh.vertexCount, data.Count);
            Assert.IsTrue(data.Exists(d => d.x == 5f), "window data survives the merge");
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void WedgeQuadsWithRepeatedCorner_HaveValidNormalsAndUVs()
        {
            var mb = new MeshBuilder(1);
            var c = new Vector3(2f, 0f, 3f);
            mb.AddQuad(c, c + new Vector3(0f, 0f, 1f), c + new Vector3(1f, 0f, 0f), c, 0, 1f);
            mb.AddQuad(Vector3.zero, Vector3.right, Vector3.up, Vector3.up, 0, 1f);
            var mesh = mb.Build("wedges");
            foreach (var n in mesh.normals)
            {
                Assert.IsFalse(float.IsNaN(n.x) || float.IsNaN(n.y) || float.IsNaN(n.z), "normal is NaN");
                Assert.AreEqual(1f, n.magnitude, 0.001f);
            }
            Assert.Greater(mesh.normals[0].y, 0.99f, "manhole-style wedge should face up");
            foreach (var uv in mesh.uv) Assert.IsFalse(float.IsNaN(uv.x) || float.IsNaN(uv.y), "uv is NaN");
            Object.DestroyImmediate(mesh);
        }
    }
}
