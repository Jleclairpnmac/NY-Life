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
    }
}
