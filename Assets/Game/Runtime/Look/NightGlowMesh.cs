using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NycGame.Look
{
    /// <summary>
    /// Builds meshes in the vertex layout the NycGame/NightGlow shader reads: colour = tint,
    /// UV0 = (corner x, corner y, billboard radius, kind + 4 * group), UV1 = (anchor, seed),
    /// UV2 = (intensity, pull toward the camera). Positions and anchors are in the renderer's local space.
    /// </summary>
    public sealed class NightGlowMesh
    {
        public enum Kind { Pool = 0, Halo = 1, Wash = 2, Beam = 3 }
        public enum Group { Lamp = 0, Car = 1, Crown = 2 }

        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Color> colors = new List<Color>();
        readonly List<Vector4> shape = new List<Vector4>();
        readonly List<Vector4> anchors = new List<Vector4>();
        readonly List<Vector2> extra = new List<Vector2>();
        readonly List<int> triangles = new List<int>();
        float maxRadius;

        public int VertexCount => vertices.Count;

        /// <summary>Camera-facing glow of <paramref name="radius"/> metres around <paramref name="center"/>, which is also its ignition anchor.</summary>
        public void Halo(Vector3 center, float radius, Color color, float intensity, float pull, Group group, float seed)
        {
            maxRadius = Mathf.Max(maxRadius, radius + pull);
            Quad(center, center, center, center, new Vector2(-1f, -1f), new Vector2(1f, 1f), Kind.Halo, group, radius, center, seed, color, intensity, pull);
        }

        /// <summary>
        /// A flat quad p00, p10, p11, p01. Its falloff coordinates run from <paramref name="c00"/> at p00 to
        /// <paramref name="c11"/> at p11 (pool: radial, wash and beam: x across, y 0 at the light to 1 at the far end).
        /// </summary>
        public void Quad(Vector3 p00, Vector3 p10, Vector3 p11, Vector3 p01, Vector2 c00, Vector2 c11, Kind kind, Group group,
            float radius, Vector3 anchor, float seed, Color color, float intensity, float pull = 0f)
        {
            int start = vertices.Count;
            vertices.Add(p00); vertices.Add(p10); vertices.Add(p11); vertices.Add(p01);
            float code = (int)kind + 4 * (int)group;
            shape.Add(new Vector4(c00.x, c00.y, radius, code));
            shape.Add(new Vector4(c11.x, c00.y, radius, code));
            shape.Add(new Vector4(c11.x, c11.y, radius, code));
            shape.Add(new Vector4(c00.x, c11.y, radius, code));
            for (int i = 0; i < 4; i++)
            {
                colors.Add(color);
                anchors.Add(new Vector4(anchor.x, anchor.y, anchor.z, seed));
                extra.Add(new Vector2(intensity, pull));
            }
            triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
            triangles.Add(start); triangles.Add(start + 2); triangles.Add(start + 3);
        }

        /// <summary>Writes the quads into <paramref name="mesh"/> (cleared first), with bounds padded for billboards.</summary>
        public Mesh Fill(Mesh mesh)
        {
            mesh.Clear();
            mesh.indexFormat = vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetUVs(0, shape);
            mesh.SetUVs(1, anchors);
            mesh.SetUVs(2, extra);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            var bounds = mesh.bounds;
            bounds.Expand(maxRadius * 2f + 1f);
            mesh.bounds = bounds;
            return mesh;
        }
    }
}
