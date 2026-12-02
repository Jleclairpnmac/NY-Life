using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Accumulates boxes and quads into one mesh with several submeshes. UVs are in world meters
    /// divided by <c>uvScale</c>, so a texture covering <c>uvScale</c> meters tiles at true size.
    /// </summary>
    public class MeshBuilder
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<Vector4> data = new List<Vector4>();
        readonly List<Color> colors = new List<Color>();
        bool hasData, hasColor;
        Color color = Color.white;
        readonly List<int>[] indices;

        /// <summary>Vertex colour given to every vertex added from now on.</summary>
        public Color Color
        {
            get => color;
            set { color = value; if (value != Color.white) hasColor = true; }
        }

        public MeshBuilder(int submeshCount)
        {
            indices = new List<int>[submeshCount];
            for (int i = 0; i < submeshCount; i++) indices[i] = new List<int>();
        }

        public int VertexCount => vertices.Count;

        /// <summary>Quad from four corners in clockwise order as seen from the front.</summary>
        public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int submesh, float uvScale)
        {
            Vector3 normal = QuadNormal(a, b, c, d);
            Vector3 uAxis = (b - a).normalized;
            Vector3 vAxis = (d - a).normalized;
            if (vAxis == Vector3.zero) vAxis = Vector3.Cross(normal, uAxis);
            if (uAxis == Vector3.zero) uAxis = Vector3.Cross(vAxis, normal);
            int start = vertices.Count;
            foreach (var p in new[] { a, b, c, d })
            {
                vertices.Add(p);
                normals.Add(normal);
                uvs.Add(new Vector2(Vector3.Dot(p - a, uAxis), Vector3.Dot(p - a, vAxis)) / uvScale);
                data.Add(Vector4.zero);
                colors.Add(color);
            }
            var list = indices[submesh];
            list.Add(start); list.Add(start + 1); list.Add(start + 2);
            list.Add(start); list.Add(start + 2); list.Add(start + 3);
        }

        /// <summary>Quad with explicit UVs: <paramref name="uvA"/> at corner a, <paramref name="uvC"/> at corner c.</summary>
        public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int submesh, Vector2 uvA, Vector2 uvC) =>
            AddQuad(a, b, c, d, submesh, uvA, uvC, Vector4.zero);

        /// <summary>Quad with explicit UVs and a per-quad <paramref name="value"/> stored in UV channel 2 (window data).</summary>
        public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int submesh, Vector2 uvA, Vector2 uvC, Vector4 value)
        {
            Vector3 normal = QuadNormal(a, b, c, d);
            int start = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            for (int i = 0; i < 4; i++) { normals.Add(normal); data.Add(value); colors.Add(color); }
            if (value != Vector4.zero) hasData = true;
            uvs.Add(uvA); uvs.Add(new Vector2(uvC.x, uvA.y)); uvs.Add(uvC); uvs.Add(new Vector2(uvA.x, uvC.y));
            var list = indices[submesh];
            list.Add(start); list.Add(start + 1); list.Add(start + 2);
            list.Add(start); list.Add(start + 2); list.Add(start + 3);
        }

        /// <summary>Appends prebuilt geometry transformed by <paramref name="m"/> (normals by its inverse transpose).</summary>
        public void AddTransformed(Vector3[] v, Vector3[] n, Vector2[] uv, int[] triangles, Matrix4x4 m, int submesh)
        {
            var normalMatrix = m.inverse.transpose;
            int start = vertices.Count;
            for (int i = 0; i < v.Length; i++)
            {
                vertices.Add(m.MultiplyPoint3x4(v[i]));
                normals.Add(normalMatrix.MultiplyVector(n[i]).normalized);
                uvs.Add(uv[i]);
                data.Add(Vector4.zero);
                colors.Add(color);
            }
            var list = indices[submesh];
            bool flip = m.determinant < 0f;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                list.Add(start + triangles[i]);
                list.Add(start + triangles[flip ? i + 2 : i + 1]);
                list.Add(start + triangles[flip ? i + 1 : i + 2]);
            }
        }

        /// <summary>Box with arbitrary orthonormal axes; <paramref name="z"/> must equal Cross(x, y).</summary>
        public void AddOrientedBox(Vector3 center, Vector3 x, Vector3 y, Vector3 z, Vector3 size, int submesh, float uvScale)
        {
            Vector3 hx = x * size.x * 0.5f, hy = y * size.y * 0.5f, hz = z * size.z * 0.5f;
            Vector3 P(int i, int j, int k) => center + (i == 0 ? -hx : hx) + (j == 0 ? -hy : hy) + (k == 0 ? -hz : hz);
            AddQuad(P(1, 0, 0), P(0, 0, 0), P(0, 1, 0), P(1, 1, 0), submesh, uvScale);
            AddQuad(P(0, 0, 1), P(1, 0, 1), P(1, 1, 1), P(0, 1, 1), submesh, uvScale);
            AddQuad(P(0, 0, 0), P(0, 0, 1), P(0, 1, 1), P(0, 1, 0), submesh, uvScale);
            AddQuad(P(1, 0, 1), P(1, 0, 0), P(1, 1, 0), P(1, 1, 1), submesh, uvScale);
            AddQuad(P(0, 1, 0), P(0, 1, 1), P(1, 1, 1), P(1, 1, 0), submesh, uvScale);
            AddQuad(P(0, 0, 0), P(1, 0, 0), P(1, 0, 1), P(0, 0, 1), submesh, uvScale);
        }

        /// <summary>Front normal of a clockwise quad; falls back to the diagonals when two corners coincide (wedges, cone tips).</summary>
        static Vector3 QuadNormal(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Vector3 n = Vector3.Cross(b - a, d - a);
            if (n.sqrMagnitude < 1e-12f) n = Vector3.Cross(c - a, d - b);
            return n.normalized;
        }

        /// <summary>Faceted open cylinder standing on <paramref name="baseCenter"/>, optionally with a cone roof.</summary>
        public void AddCylinder(Vector3 baseCenter, float radius, float height, int segments, int submesh, float uvScale, float coneHeight = 0f)
        {
            Vector3 top = baseCenter + Vector3.up * height;
            for (int i = 0; i < segments; i++)
            {
                float a0 = i * Mathf.PI * 2f / segments, a1 = (i + 1) * Mathf.PI * 2f / segments;
                var p0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * radius;
                var p1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * radius;
                AddQuad(baseCenter + p1, baseCenter + p0, top + p0, top + p1, submesh, uvScale);
                if (coneHeight > 0f)
                {
                    var apex = top + Vector3.up * coneHeight;
                    AddQuad(top + p1 * 1.08f, top + p0 * 1.08f, apex, apex, submesh, uvScale);
                }
            }
        }

        public void AddBox(Vector3 center, Vector3 size, int submesh, float uvScale)
        {
            Vector3 h = size * 0.5f;
            Vector3 p000 = center + new Vector3(-h.x, -h.y, -h.z);
            Vector3 p100 = center + new Vector3(h.x, -h.y, -h.z);
            Vector3 p010 = center + new Vector3(-h.x, h.y, -h.z);
            Vector3 p110 = center + new Vector3(h.x, h.y, -h.z);
            Vector3 p001 = center + new Vector3(-h.x, -h.y, h.z);
            Vector3 p101 = center + new Vector3(h.x, -h.y, h.z);
            Vector3 p011 = center + new Vector3(-h.x, h.y, h.z);
            Vector3 p111 = center + new Vector3(h.x, h.y, h.z);

            AddQuad(p100, p000, p010, p110, submesh, uvScale); // -Z
            AddQuad(p001, p101, p111, p011, submesh, uvScale); // +Z
            AddQuad(p000, p001, p011, p010, submesh, uvScale); // -X
            AddQuad(p101, p100, p110, p111, submesh, uvScale); // +X
            AddQuad(p010, p011, p111, p110, submesh, uvScale); // +Y
            AddQuad(p000, p100, p101, p001, submesh, uvScale); // -Y
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name };
            if (vertices.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            if (hasData) mesh.SetUVs(2, data);
            if (hasColor) mesh.SetColors(colors);
            mesh.subMeshCount = indices.Length;
            for (int i = 0; i < indices.Length; i++) mesh.SetTriangles(indices[i], i);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
