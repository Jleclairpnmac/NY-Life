using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Code-built Art Deco pieces for things no CC0 model provides under the triangle limit. Each piece
    /// stands on <c>pos</c>, turned by <c>yaw</c> degrees about Y, with its front facing local +Z like the
    /// Poly Haven props.
    /// </summary>
    public static class DecoPieces
    {
        readonly struct Frame
        {
            readonly Vector3 origin;
            readonly Quaternion turn;

            public Frame(Vector3 origin, float yaw)
            {
                this.origin = origin;
                turn = Quaternion.Euler(0f, yaw, 0f);
            }

            public Vector3 P(float x, float y, float z) => origin + turn * new Vector3(x, y, z);

            public void Box(MatMesh mm, Mat mat, float x, float y, float z, float sx, float sy, float sz) =>
                mm[mat].AddOrientedBox(P(x, y, z), turn * Vector3.right, Vector3.up, turn * Vector3.forward, new Vector3(sx, sy, sz), 0, 1f);
        }

        /// <summary>Crystal chandelier hanging from <paramref name="ceiling"/>: brass stem and rings, three tiers of glowing drops.</summary>
        public static void Chandelier(MatMesh mm, Vector3 ceiling, float radius)
        {
            const int drops = 16;
            mm[Mat.Brass].AddCylinder(ceiling + Vector3.down * 0.06f, 0.12f, 0.06f, 12, 0, 1f);
            mm[Mat.Brass].AddCylinder(ceiling + Vector3.down * 0.7f, 0.015f, 0.64f, 6, 0, 1f);
            mm[Mat.CrystalGlow].AddCylinder(ceiling + Vector3.down * 1.25f, 0.09f, 0.55f, 10, 0, 1f, 0.12f);
            for (int tier = 0; tier < 3; tier++)
            {
                float r = radius * (1f - tier * 0.3f);
                var centre = ceiling + Vector3.down * (0.95f + tier * 0.22f);
                for (int i = 0; i < drops; i++)
                {
                    float a0 = (i + 0.5f * tier) * Mathf.PI * 2f / drops, a1 = (i + 1 + 0.5f * tier) * Mathf.PI * 2f / drops;
                    var p = centre + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * r;
                    var q = centre + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * r;
                    var along = (q - p).normalized;
                    mm[Mat.Brass].AddOrientedBox((p + q) * 0.5f, along, Vector3.up, Vector3.Cross(along, Vector3.up),
                        new Vector3((q - p).magnitude, 0.025f, 0.025f), 0, 1f);
                    mm[Mat.CrystalGlow].AddCylinder(p + Vector3.down * 0.2f, 0.022f, 0.17f, 5, 0, 1f, 0.03f);
                }
            }
        }

        // Grand piano case seen from above (x right, z back to front); the keyboard edge is z = 0.5.
        static readonly Vector2[] PianoOutline =
        {
            new Vector2(-0.75f, 0.5f), new Vector2(0.75f, 0.5f), new Vector2(0.75f, -0.1f), new Vector2(0.55f, -0.5f),
            new Vector2(0.2f, -0.8f), new Vector2(0.05f, -1.1f), new Vector2(-0.05f, -1.3f), new Vector2(-0.3f, -1.4f),
            new Vector2(-0.6f, -1.4f), new Vector2(-0.75f, -1.25f),
        };

        static readonly float[] BlackKeySlots = { 0.025f, 0.051f, 0.102f, 0.127f, 0.152f };

        /// <summary>Black lacquer grand piano with keyboard, music desk and bench; footprint 1.5 m x 2.8 m centred on <paramref name="pos"/>.</summary>
        public static void GrandPiano(MatMesh mm, Vector3 pos, float yaw)
        {
            var f = new Frame(pos, yaw);
            Prism(mm, Mat.Lacquer, Mat.Lacquer, f, PianoOutline, 0.62f, 0.98f);
            foreach (var (x, z) in new[] { (-0.62f, 0.38f), (0.62f, 0.38f), (-0.45f, -1.2f) })
                mm[Mat.Lacquer].AddCylinder(f.P(x, 0f, z), 0.055f, 0.62f, 8, 0, 1f);
            f.Box(mm, Mat.Lacquer, 0f, 0.68f, 0.585f, 1.5f, 0.12f, 0.17f);
            f.Box(mm, Mat.MarbleWhite, 0f, 0.755f, 0.6f, 1.32f, 0.03f, 0.15f);
            for (int octave = 0; octave < 7; octave++)
                foreach (float slot in BlackKeySlots)
                    f.Box(mm, Mat.Black, -0.61f + octave * 0.178f + slot, 0.78f, 0.57f, 0.014f, 0.02f, 0.09f);
            f.Box(mm, Mat.Lacquer, 0f, 1.13f, 0.44f, 0.7f, 0.3f, 0.02f);
            f.Box(mm, Mat.Lacquer, 0f, 0.47f, 1.15f, 0.9f, 0.06f, 0.4f);
            foreach (var (x, z) in new[] { (-0.4f, 1f), (0.4f, 1f), (-0.4f, 1.3f), (0.4f, 1.3f) })
                f.Box(mm, Mat.Lacquer, x, 0.22f, z, 0.04f, 0.44f, 0.04f);
        }

        /// <summary>Brass floor lamp with a glowing drum shade, 1.6 m tall.</summary>
        public static void FloorLamp(MatMesh mm, Vector3 pos)
        {
            mm[Mat.Brass].AddCylinder(pos, 0.17f, 0.03f, 12, 0, 1f, 0.03f);
            mm[Mat.Brass].AddCylinder(pos + Vector3.up * 0.05f, 0.014f, 1.2f, 6, 0, 1f);
            mm[Mat.LampShade].AddCylinder(pos + Vector3.up * 1.25f, 0.2f, 0.32f, 14, 0, 1f);
            mm[Mat.Brass].AddCylinder(pos + Vector3.up * 1.57f, 0.205f, 0.015f, 14, 0, 1f);
        }

        /// <summary>Black lacquer table on a brass frame; <paramref name="width"/> runs along local X.</summary>
        public static void CoffeeTable(MatMesh mm, Vector3 pos, float yaw, float width, float depth, float height)
        {
            var f = new Frame(pos, yaw);
            f.Box(mm, Mat.Lacquer, 0f, height - 0.03f, 0f, width, 0.06f, depth);
            f.Box(mm, Mat.Brass, 0f, height - 0.065f, 0f, width - 0.08f, 0.01f, depth - 0.08f);
            foreach (var (x, z) in new[] { (-1f, -1f), (1f, -1f), (-1f, 1f), (1f, 1f) })
                f.Box(mm, Mat.Brass, x * (width * 0.5f - 0.06f), (height - 0.06f) * 0.5f, z * (depth * 0.5f - 0.06f), 0.03f, height - 0.06f, 0.03f);
            f.Box(mm, Mat.Brass, 0f, 0.06f, 0f, width - 0.12f, 0.02f, depth - 0.12f);
        }

        static readonly Mat[] Spines = { Mat.VelvetWine, Mat.VelvetEmerald, Mat.Leather, Mat.Lacquer, Mat.Limestone };

        /// <summary>Walnut bookcase, five shelves of books with an occasional gap; the same books for the same <paramref name="seed"/>.</summary>
        public static void Bookcase(MatMesh mm, Vector3 pos, float yaw, float width, float height, int seed)
        {
            const float depth = 0.45f, board = 0.03f;
            const int shelves = 5;
            var f = new Frame(pos, yaw);
            var rng = new System.Random(seed);
            f.Box(mm, Mat.WalnutPanel, 0f, height * 0.5f, -depth * 0.5f + board * 0.5f, width, height, board);
            foreach (float x in new[] { -width * 0.5f + board * 0.5f, width * 0.5f - board * 0.5f })
                f.Box(mm, Mat.WalnutPanel, x, height * 0.5f, 0f, board, height, depth);
            float bay = (height - 0.12f) / shelves;
            for (int s = 0; s <= shelves; s++)
            {
                float y = 0.1f + s * bay;
                f.Box(mm, Mat.WalnutPanel, 0f, y, 0f, width - 2f * board, board, depth - board);
                if (s == shelves) break;
                float x = -width * 0.5f + board + 0.02f;
                while (true)
                {
                    float w = 0.025f + (float)rng.NextDouble() * 0.03f;
                    if (x + w > width * 0.5f - board - 0.02f) break;
                    float h = bay * (0.6f + (float)rng.NextDouble() * 0.28f);
                    var spine = Spines[rng.Next(Spines.Length)];
                    if (rng.NextDouble() < 0.06) { x += 0.12f; continue; }
                    f.Box(mm, spine, x + w * 0.5f, y + board * 0.5f + h * 0.5f, 0.02f, w, h, 0.26f);
                    x += w + 0.003f;
                }
            }
            f.Box(mm, Mat.Brass, 0f, height - 0.02f, depth * 0.5f, width, 0.02f, 0.01f);
        }

        /// <summary>Mirrored back-bar shelving: smoked mirror back, lacquer sides and top, three lit glass shelves of bottles.</summary>
        public static void BackBar(MatMesh mm, Vector3 pos, float yaw, float width, float height, int seed)
        {
            const float depth = 0.32f;
            var f = new Frame(pos, yaw);
            var rng = new System.Random(seed);
            f.Box(mm, Mat.SmokedMirror, 0f, height * 0.5f, -depth * 0.5f + 0.01f, width, height, 0.02f);
            foreach (float x in new[] { -width * 0.5f + 0.03f, width * 0.5f - 0.03f })
                f.Box(mm, Mat.Lacquer, x, height * 0.5f, 0f, 0.06f, height, depth);
            f.Box(mm, Mat.Lacquer, 0f, height - 0.04f, 0f, width, 0.08f, depth);
            for (int s = 0; s < 3; s++)
            {
                float y = 0.15f + s * (height - 0.3f) / 3f;
                f.Box(mm, Mat.GlassShelfLight, 0f, y, 0f, width - 0.12f, 0.025f, depth - 0.04f);
                for (float x = -width * 0.5f + 0.14f; x < width * 0.5f - 0.14f; x += 0.11f + (float)rng.NextDouble() * 0.05f)
                {
                    var mat = rng.NextDouble() < 0.5 ? Mat.BottleGlass : Mat.Bronze;
                    float h = 0.24f + (float)rng.NextDouble() * 0.1f;
                    var b = f.P(x, y + 0.0125f, 0.02f);
                    mm[mat].AddCylinder(b, 0.035f, h * 0.7f, 6, 0, 1f, h * 0.12f);
                    mm[mat].AddCylinder(b + Vector3.up * (h * 0.78f), 0.012f, h * 0.2f, 6, 0, 1f);
                }
            }
        }

        /// <summary>Brass lantern 0.45 m tall with a glowing core.</summary>
        public static void Lantern(MatMesh mm, Vector3 pos)
        {
            mm.Box(Mat.Brass, pos + Vector3.up * 0.015f, new Vector3(0.2f, 0.03f, 0.2f), 1f);
            mm.Box(Mat.LanternGlow, pos + Vector3.up * 0.18f, new Vector3(0.13f, 0.27f, 0.13f), 1f);
            foreach (var (x, z) in new[] { (-1f, -1f), (1f, -1f), (-1f, 1f), (1f, 1f) })
                mm.Box(Mat.Brass, pos + new Vector3(x * 0.08f, 0.18f, z * 0.08f), new Vector3(0.02f, 0.3f, 0.02f), 1f);
            mm[Mat.Brass].AddCylinder(pos + Vector3.up * 0.33f, 0.12f, 0.02f, 4, 0, 1f, 0.1f);
        }

        /// <summary>Clipped boxwood ball on a stem in a white marble planter with a brass rim, 1.3 m tall.</summary>
        public static void Topiary(MatMesh mm, Vector3 pos)
        {
            mm.Box(Mat.MarbleWhite, pos + Vector3.up * 0.25f, new Vector3(0.55f, 0.5f, 0.55f), 1f);
            mm.Box(Mat.Brass, pos + Vector3.up * 0.51f, new Vector3(0.58f, 0.03f, 0.58f), 1f);
            mm[Mat.WaterTowerWood].AddCylinder(pos + Vector3.up * 0.52f, 0.025f, 0.12f, 6, 0, 1f);
            Sphere(mm, Mat.Boxwood, pos + Vector3.up * 0.96f, 0.34f, 6, 12);
        }

        /// <summary>Patterned rug just above the floor, the pattern stretched once over <paramref name="rect"/>.</summary>
        public static void Rug(MatMesh mm, Rect rect, float y) =>
            mm.Quad(Mat.DecoRug, new Vector3(rect.xMin, y, rect.yMin), new Vector3(rect.xMin, y, rect.yMax),
                new Vector3(rect.xMax, y, rect.yMax), new Vector3(rect.xMax, y, rect.yMin), Vector2.zero, Vector2.one);

        /// <summary>Upright prism over a star-shaped local outline (either winding): walls and a top cap, no bottom.</summary>
        static void Prism(MatMesh mm, Mat wall, Mat top, Frame f, Vector2[] outline, float y0, float y1)
        {
            var mid = Vector2.zero;
            foreach (var p in outline) mid += p;
            mid /= outline.Length;
            Vector3 low = f.P(mid.x, y0, mid.y), high = f.P(mid.x, y1, mid.y);
            for (int i = 0; i < outline.Length; i++)
            {
                Vector2 a = outline[i], b = outline[(i + 1) % outline.Length];
                Vector3 a0 = f.P(a.x, y0, a.y), b0 = f.P(b.x, y0, b.y), a1 = f.P(a.x, y1, a.y), b1 = f.P(b.x, y1, b.y);
                Facing(mm, wall, b0, a0, a1, b1, (a0 + b0) * 0.5f - low);
                Facing(mm, top, high, a1, b1, b1, Vector3.up);
            }
        }

        /// <summary>Faceted sphere; <paramref name="cover"/> below 1 keeps only the top part (0.5 is a dome).</summary>
        public static void Sphere(MatMesh mm, Mat mat, Vector3 centre, float radius, int rings, int segments, float cover = 1f)
        {
            Vector3 V(float t, float p) => centre + new Vector3(Mathf.Sin(t) * Mathf.Cos(p), Mathf.Cos(t), Mathf.Sin(t) * Mathf.Sin(p)) * radius;
            for (int r = 0; r < rings; r++)
            {
                float t0 = Mathf.PI * cover * r / rings, t1 = Mathf.PI * cover * (r + 1) / rings;
                for (int s = 0; s < segments; s++)
                {
                    float p0 = 2f * Mathf.PI * s / segments, p1 = 2f * Mathf.PI * (s + 1) / segments;
                    Vector3 a = V(t0, p0), b = V(t0, p1), c = V(t1, p1), d = V(t1, p0);
                    Facing(mm, mat, a, b, c, d, (a + b + c + d) * 0.25f - centre);
                }
            }
        }

        /// <summary>Adds a quad whose front faces <paramref name="outward"/>, flipping the winding if needed.</summary>
        static void Facing(MatMesh mm, Mat mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
        {
            var n = Vector3.Cross(b - a, d - a);
            if (n.sqrMagnitude < 1e-12f) n = Vector3.Cross(c - a, d - b);
            if (Vector3.Dot(n, outward) < 0f) mm.Quad(mat, d, c, b, a, 1f);
            else mm.Quad(mat, a, b, c, d, 1f);
        }
    }
}
