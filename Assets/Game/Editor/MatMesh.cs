using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Geometry grouped by <see cref="Mat"/>: one <see cref="MeshBuilder"/> per material, merged into a
    /// single mesh with one submesh per material used.
    /// </summary>
    public class MatMesh
    {
        readonly Dictionary<Mat, MeshBuilder> parts = new Dictionary<Mat, MeshBuilder>();

        public MeshBuilder this[Mat mat]
        {
            get
            {
                if (!parts.TryGetValue(mat, out var builder)) parts[mat] = builder = new MeshBuilder(1);
                return builder;
            }
        }

        public bool IsEmpty => parts.Values.All(p => p.VertexCount == 0);
        public int VertexCount => parts.Values.Sum(p => p.VertexCount);

        public void Quad(Mat mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float uvScale) => this[mat].AddQuad(a, b, c, d, 0, uvScale);
        public void Quad(Mat mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 uvA, Vector2 uvC) => this[mat].AddQuad(a, b, c, d, 0, uvA, uvC);
        public void Quad(Mat mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 uvA, Vector2 uvC, Vector4 data) => this[mat].AddQuad(a, b, c, d, 0, uvA, uvC, data);
        public void Box(Mat mat, Vector3 center, Vector3 size, float uvScale) => this[mat].AddBox(center, size, 0, uvScale);

        /// <summary>Box from min/max corners.</summary>
        public void BoxMinMax(Mat mat, Vector3 min, Vector3 max, float uvScale) => Box(mat, (min + max) * 0.5f, max - min, uvScale);

        /// <summary>Axis-aligned box with separate wall and top materials and no bottom face.</summary>
        public void Mass(Mat wall, Mat top, Rect rect, float y0, float y1, float wallUv, float topUv)
        {
            var p00 = new Vector3(rect.xMin, 0f, rect.yMin);
            var p10 = new Vector3(rect.xMax, 0f, rect.yMin);
            var p11 = new Vector3(rect.xMax, 0f, rect.yMax);
            var p01 = new Vector3(rect.xMin, 0f, rect.yMax);
            var lo = Vector3.up * y0;
            var hi = Vector3.up * y1;
            Quad(wall, p10 + lo, p00 + lo, p00 + hi, p10 + hi, wallUv); // -Z
            Quad(wall, p11 + lo, p10 + lo, p10 + hi, p11 + hi, wallUv); // +X
            Quad(wall, p01 + lo, p11 + lo, p11 + hi, p01 + hi, wallUv); // +Z
            Quad(wall, p00 + lo, p01 + lo, p01 + hi, p00 + hi, wallUv); // -X
            Quad(top, p00 + hi, p01 + hi, p11 + hi, p10 + hi, topUv);
        }

        /// <summary><see cref="Mass(Mat, Mat, Rect, float, float, float, float)"/> with vertex colour <paramref name="tint"/>.</summary>
        public void Mass(Mat wall, Mat top, Rect rect, float y0, float y1, float wallUv, float topUv, Color tint)
        {
            Color wallWas = this[wall].Color, topWas = this[top].Color;
            this[wall].Color = tint;
            this[top].Color = tint;
            Mass(wall, top, rect, y0, y1, wallUv, topUv);
            this[wall].Color = wallWas;
            this[top].Color = topWas;
        }

        public (Mesh mesh, Material[] materials) Build(string name)
        {
            var groups = new Dictionary<Mat, List<Mesh>>();
            foreach (var kv in parts)
            {
                if (kv.Value.VertexCount == 0) continue;
                groups[kv.Key] = new List<Mesh> { kv.Value.Build(kv.Key.ToString()) };
            }

            var order = groups.Keys.OrderBy(m => (int)m).ToList();
            var submeshes = new List<CombineInstance>();
            var temp = new List<Mesh>();
            foreach (var mat in order)
            {
                var merged = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                merged.CombineMeshes(groups[mat].Select(m => new CombineInstance { mesh = m, transform = Matrix4x4.identity }).ToArray(), true, false);
                submeshes.Add(new CombineInstance { mesh = merged, transform = Matrix4x4.identity });
                temp.Add(merged);
                temp.AddRange(groups[mat]);
            }

            var result = new Mesh { name = name, indexFormat = PropLibrary.IndexFormatFor(submeshes.Sum(s => s.mesh.vertexCount)) };
            result.CombineMeshes(submeshes.ToArray(), false, false);
            result.RecalculateBounds();
            foreach (var m in temp) Object.DestroyImmediate(m);
            return (result, MaterialLibrary.Get(order));
        }

        /// <summary>Builds the mesh, saves it as an asset (unless the path is null) and attaches it to a new child object.</summary>
        public GameObject CreateObject(string name, Transform parent, string meshAssetPath, bool castShadows = true)
        {
            var (mesh, materials) = Build(name);
            if (meshAssetPath != null) mesh = PropLibrary.SaveMesh(mesh, meshAssetPath);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = materials;
            mr.shadowCastingMode = castShadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            go.isStatic = true;
            return go;
        }
    }
}
