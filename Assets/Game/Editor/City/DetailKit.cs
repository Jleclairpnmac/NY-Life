using System.Collections.Generic;
using UnityEngine;

namespace NycGame.EditorTools
{
    public enum KitPiece { FireEscapeFloor, FireEscapeStair, AcUnit, Awning, Canopy, Gate, WaterTower, Vent, CorniceBracket }

    /// <summary>
    /// Small facade and roof pieces built once and copied onto buildings. Local space: the wall is the plane
    /// z = 0 with +z pointing out of the wall, x along the wall, y up; roof pieces stand on y = 0.
    /// </summary>
    public static class DetailKit
    {
        /// <summary>Unit sizes: fire escape floors are 4.8 m wide; stairs run 2.2 m and rise 1 (scale y by the floor
        /// height); awnings and gates are 1 × 1 (scale to the bay).</summary>
        public const float FireEscapeWidth = 4.8f, FireEscapeDepth = 1.2f, StairRun = 2.2f;

        struct Part
        {
            public Mat mat;
            public Vector3[] v, n;
            public Vector2[] uv;
            public int[] t;
        }

        static readonly Dictionary<KitPiece, List<Part>> cache = new Dictionary<KitPiece, List<Part>>();

        public static void Add(MatMesh target, KitPiece piece, Matrix4x4 transform, Vector3 size) =>
            Append(target, piece, transform * Matrix4x4.Scale(size), Mat.Awning0);

        public static void AddAwning(MatMesh target, Matrix4x4 transform, float width, int color) =>
            Append(target, KitPiece.Awning, transform * Matrix4x4.Scale(new Vector3(width, 1f, 1f)), (Mat)((int)Mat.Awning0 + Mathf.Clamp(color, 0, 5)));

        public static int Triangles(KitPiece piece)
        {
            int total = 0;
            foreach (var p in Parts(piece)) total += p.t.Length / 3;
            return total;
        }

        static void Append(MatMesh target, KitPiece piece, Matrix4x4 m, Mat fabric)
        {
            foreach (var p in Parts(piece))
                target[p.mat == Mat.Awning0 ? fabric : p.mat].AddTransformed(p.v, p.n, p.uv, p.t, m, 0);
        }

        static List<Part> Parts(KitPiece piece)
        {
            if (cache.TryGetValue(piece, out var parts)) return parts;
            var builders = new Dictionary<Mat, MeshBuilder>();
            MeshBuilder B(Mat mat) => builders.TryGetValue(mat, out var b) ? b : builders[mat] = new MeshBuilder(1);
            Build(piece, B);
            parts = new List<Part>();
            foreach (var kv in builders)
            {
                var mesh = kv.Value.Build(piece.ToString());
                parts.Add(new Part { mat = kv.Key, v = mesh.vertices, n = mesh.normals, uv = mesh.uv, t = mesh.triangles });
                Object.DestroyImmediate(mesh);
            }
            cache[piece] = parts;
            return parts;
        }

        static void Build(KitPiece piece, System.Func<Mat, MeshBuilder> b)
        {
            const Mat iron = Mat.DarkTrim;
            switch (piece)
            {
                case KitPiece.FireEscapeFloor:
                {
                    float w = FireEscapeWidth, d = FireEscapeDepth, half = w * 0.5f;
                    for (int i = 0; i < 5; i++) b(iron).AddBox(new Vector3(0f, 0f, 0.12f + i * 0.24f), new Vector3(w, 0.04f, 0.16f), 0, 1f);
                    b(iron).AddBox(new Vector3(0f, -0.08f, d), new Vector3(w, 0.16f, 0.04f), 0, 1f);
                    b(iron).AddBox(new Vector3(0f, 1.0f, d), new Vector3(w, 0.05f, 0.05f), 0, 1f);
                    b(iron).AddBox(new Vector3(0f, 0.5f, d), new Vector3(w, 0.03f, 0.03f), 0, 1f);
                    for (int s = -1; s <= 1; s += 2) b(iron).AddBox(new Vector3(s * half, 1.0f, d * 0.5f), new Vector3(0.05f, 0.05f, d), 0, 1f);
                    for (int i = 0; i < 5; i++) b(iron).AddBox(new Vector3(-half + i * w / 4f, 0.5f, d), new Vector3(0.04f, 1f, 0.04f), 0, 1f);
                    break;
                }
                case KitPiece.FireEscapeStair:
                {
                    var dir = new Vector3(StairRun, 1f, 0f);
                    float len = dir.magnitude;
                    var x = dir / len;
                    var y = Vector3.Cross(Vector3.forward, x);
                    var z = Vector3.Cross(x, y);
                    var mid = dir * 0.5f;
                    for (int s = -1; s <= 1; s += 2)
                        b(iron).AddOrientedBox(mid + new Vector3(0f, 0f, 0.6f + s * 0.33f), x, y, z, new Vector3(len, 0.12f, 0.04f), 0, 1f);
                    b(iron).AddOrientedBox(mid + new Vector3(0f, 0.9f, 0.95f), x, y, z, new Vector3(len, 0.04f, 0.04f), 0, 1f);
                    for (int i = 0; i < 8; i++)
                    {
                        float t = (i + 0.5f) / 8f;
                        b(iron).AddBox(new Vector3(StairRun * t, t, 0.6f), new Vector3(0.22f, 0.03f, 0.66f), 0, 1f);
                    }
                    break;
                }
                case KitPiece.AcUnit:
                    b(Mat.SafetyWhite).AddBox(new Vector3(0f, 0.22f, 0.22f), new Vector3(0.65f, 0.45f, 0.5f), 0, 1f);
                    b(iron).AddBox(new Vector3(0f, 0.22f, 0.475f), new Vector3(0.55f, 0.3f, 0.02f), 0, 1f);
                    b(iron).AddBox(new Vector3(0f, -0.03f, 0.25f), new Vector3(0.7f, 0.05f, 0.55f), 0, 1f);
                    break;
                case KitPiece.Awning:
                {
                    // Unit width centred on x = 0; slopes down and out from the wall at y = 0 to the valance.
                    const float depth = 1.1f, drop = 0.55f, valance = 0.28f;
                    Vector3 wl = new Vector3(-0.5f, 0f, 0f), wr = new Vector3(0.5f, 0f, 0f);
                    Vector3 fl = new Vector3(-0.5f, -drop, depth), fr = new Vector3(0.5f, -drop, depth);
                    var fabric = b(Mat.Awning0);
                    fabric.AddQuad(fl, fr, wr, wl, 0, 1f);
                    fabric.AddQuad(wl, wr, fr, fl, 0, 1f);
                    var vl = fl + Vector3.down * valance; var vr = fr + Vector3.down * valance;
                    fabric.AddQuad(vr, vl, fl, fr, 0, 1f);
                    fabric.AddQuad(vl, vr, fr, fl, 0, 1f);
                    fabric.AddQuad(wl, fl, vl, wl + Vector3.down * 0.01f, 0, 1f);
                    fabric.AddQuad(wl + Vector3.down * 0.01f, vl, fl, wl, 0, 1f);
                    fabric.AddQuad(wr + Vector3.down * 0.01f, vr, fr, wr, 0, 1f);
                    fabric.AddQuad(wr, fr, vr, wr + Vector3.down * 0.01f, 0, 1f);
                    break;
                }
                case KitPiece.Canopy:
                    b(iron).AddBox(new Vector3(0f, 0f, 1.0f), new Vector3(2.4f, 0.25f, 2.0f), 0, 1f);
                    b(Mat.WarmLight).AddQuad(new Vector3(-1.1f, -0.13f, 0.1f), new Vector3(1.1f, -0.13f, 0.1f), new Vector3(1.1f, -0.13f, 1.9f), new Vector3(-1.1f, -0.13f, 1.9f), 0, 1f);
                    for (int s = -1; s <= 1; s += 2) b(Mat.Bronze).AddBox(new Vector3(s * 1.1f, -1.55f, 1.9f), new Vector3(0.07f, 2.9f, 0.07f), 0, 1f);
                    break;
                case KitPiece.Gate:
                    b(Mat.Gate).AddQuad(new Vector3(0.5f, 0f, 0.02f), new Vector3(-0.5f, 0f, 0.02f), new Vector3(-0.5f, 1f, 0.02f), new Vector3(0.5f, 1f, 0.02f), 0, 0.4f);
                    b(Mat.Gate).AddQuad(new Vector3(-0.5f, 0f, 0.01f), new Vector3(0.5f, 0f, 0.01f), new Vector3(0.5f, 1f, 0.01f), new Vector3(-0.5f, 1f, 0.01f), 0, 0.4f);
                    b(iron).AddBox(new Vector3(0f, 0.03f, 0.04f), new Vector3(1f, 0.06f, 0.06f), 0, 1f);
                    break;
                case KitPiece.WaterTower:
                {
                    const float legH = 3.2f, radius = 2.1f;
                    for (int i = 0; i < 4; i++)
                    {
                        float ang = (i + 0.5f) * Mathf.PI / 2f;
                        var leg = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * radius * 0.75f;
                        b(Mat.Steel).AddBox(leg + Vector3.up * legH * 0.5f, new Vector3(0.18f, legH, 0.18f), 0, 1f);
                    }
                    b(Mat.Steel).AddBox(Vector3.up * legH, new Vector3(radius * 2f, 0.15f, radius * 2f), 0, 1f);
                    b(Mat.WaterTowerWood).AddCylinder(Vector3.up * legH, radius, 3.6f, 14, 0, 1f, 1.4f);
                    for (int i = 0; i < 3; i++) b(Mat.Steel).AddCylinder(Vector3.up * (legH + 0.5f + i * 1.2f), radius + 0.03f, 0.06f, 14, 0, 1f);
                    break;
                }
                case KitPiece.Vent:
                    b(Mat.Steel).AddCylinder(Vector3.zero, 0.3f, 0.9f, 8, 0, 1f);
                    b(Mat.Steel).AddCylinder(Vector3.up * 0.9f, 0.42f, 0.08f, 8, 0, 1f, 0.25f);
                    break;
                case KitPiece.CorniceBracket:
                    b(Mat.StoneTrim).AddBox(new Vector3(0f, -0.35f, 0.28f), new Vector3(0.22f, 0.7f, 0.56f), 0, 1f);
                    break;
            }
        }
    }
}
