using System.Collections.Generic;
using UnityEngine;

namespace NycGame.EditorTools
{
    public enum BuildingStyle { Brownstone, Walkup, CastIronLoft, StoneTower, ArtDecoTower, ConcreteTower, GlassTower }

    /// <summary>Part of a face hidden by a touching neighbour: face-space span [s0, s1] up to world height top.</summary>
    public struct NeighborSpan
    {
        public float s0, s1, top;
    }

    public struct MassPlan
    {
        public Rect rect;
        public float y0, y1;
        public MassPlan(Rect rect, float y0, float y1) { this.rect = rect; this.y0 = y0; this.y1 = y1; }
    }

    public class BuildingPlan
    {
        public Rect lot;
        public float baseY;
        public BuildingStyle style;
        public float floorHeight, groundHeight;
        public Mat wall, trim, curtain;
        public readonly bool[] street = new bool[4];        // faces: 0 = -Z, 1 = +X, 2 = +Z, 3 = -X
        public readonly float[] neighborTop = new float[4];  // world height hidden by the neighbor on each face
        public readonly List<MassPlan> masses = new List<MassPlan>();
        public bool waterTower;
        public bool skipTopRoof;
        public float litShare = 0.17f;
        public int seed;

        public float Top => masses[masses.Count - 1].y1;
        public float BaseTop => masses[0].y1;
        public bool IsTower => style >= BuildingStyle.StoneTower;
    }

    /// <summary>Plans NYC-style buildings for lots and generates their facade geometry.</summary>
    public static class BuildingBuilder
    {
        const float WindowProud = 0.08f;

        // ---------------- planning ----------------

        public static BuildingPlan Plan(Rect lot, float baseY, bool[] street, bool avenue, float maxHeight, System.Random rng)
        {
            var p = new BuildingPlan { lot = lot, baseY = baseY, seed = rng.Next() };
            for (int i = 0; i < 4; i++) p.street[i] = street[i];

            float roll = (float)rng.NextDouble();
            bool narrow = lot.width < 16f;
            if (narrow) p.style = roll < 0.5f ? BuildingStyle.Brownstone : BuildingStyle.Walkup;
            else if (avenue) p.style = roll < 0.22f ? BuildingStyle.Walkup : roll < 0.52f ? BuildingStyle.StoneTower : roll < 0.75f ? BuildingStyle.GlassTower : BuildingStyle.ConcreteTower;
            else p.style = roll < 0.32f ? BuildingStyle.Brownstone : roll < 0.66f ? BuildingStyle.Walkup : roll < 0.84f ? BuildingStyle.StoneTower : roll < 0.93f ? BuildingStyle.ConcreteTower : BuildingStyle.GlassTower;

            int floors;
            switch (p.style)
            {
                case BuildingStyle.Brownstone:
                    p.wall = Mat.BrickBrown; p.trim = Mat.DarkTrim;
                    p.floorHeight = 3.3f; p.groundHeight = 3.4f;
                    floors = rng.Next(4, 6);
                    break;
                case BuildingStyle.Walkup:
                    p.wall = rng.NextDouble() < 0.6 ? Mat.BrickRed : Mat.BrickBrown; p.trim = Mat.StoneTrim;
                    p.floorHeight = 3.1f; p.groundHeight = 4.2f;
                    floors = rng.Next(5, 9);
                    p.waterTower = rng.NextDouble() < 0.45;
                    break;
                case BuildingStyle.StoneTower:
                    p.wall = rng.NextDouble() < 0.6 ? Mat.Sandstone : Mat.BrickRed; p.trim = Mat.StoneTrim;
                    p.floorHeight = 3.5f; p.groundHeight = 4.8f;
                    floors = rng.Next(14, 34);
                    break;
                case BuildingStyle.ConcreteTower:
                    p.wall = Mat.ConcreteFacade; p.trim = Mat.DarkTrim;
                    p.floorHeight = 3.5f; p.groundHeight = 4.8f;
                    floors = rng.Next(12, 26);
                    break;
                default:
                    p.wall = Mat.Steel; p.trim = Mat.DarkTrim;
                    p.curtain = rng.NextDouble() < 0.65 ? Mat.CurtainBlue : Mat.CurtainBronze;
                    p.floorHeight = 3.6f; p.groundHeight = 6f;
                    floors = rng.Next(18, 44);
                    break;
            }
            int maxFloors = Mathf.Max(4, Mathf.FloorToInt((maxHeight - p.groundHeight) / p.floorHeight));
            floors = Mathf.Min(floors, maxFloors);

            float FloorTop(int f) => baseY + p.groundHeight + (f - 1) * p.floorHeight;
            float top = FloorTop(floors);

            switch (p.style)
            {
                case BuildingStyle.StoneTower when floors >= 18 && lot.width >= 20f:
                {
                    int f1 = Mathf.RoundToInt(floors * 0.45f), f2 = Mathf.RoundToInt(floors * 0.75f);
                    var r1 = Inset(lot, 2.5f);
                    var r2 = Inset(lot, 5f);
                    p.masses.Add(new MassPlan(lot, baseY, FloorTop(f1)));
                    p.masses.Add(new MassPlan(r1, FloorTop(f1), FloorTop(f2)));
                    p.masses.Add(new MassPlan(r2, FloorTop(f2), top));
                    break;
                }
                case BuildingStyle.ConcreteTower when lot.width >= 20f && rng.NextDouble() < 0.6:
                case BuildingStyle.GlassTower when lot.width >= 18f:
                {
                    int podium = p.style == BuildingStyle.GlassTower ? 3 : 6;
                    p.masses.Add(new MassPlan(lot, baseY, FloorTop(podium)));
                    p.masses.Add(new MassPlan(Inset(lot, 3f), FloorTop(podium), top));
                    break;
                }
                default:
                    p.masses.Add(new MassPlan(lot, baseY, top));
                    break;
            }
            return p;
        }

        static Rect Inset(Rect r, float d) => new Rect(r.xMin + d, r.yMin + d, Mathf.Max(4f, r.width - 2 * d), Mathf.Max(4f, r.height - 2 * d));

        public static Mat FarMaterial(BuildingPlan p)
        {
            if (p.style == BuildingStyle.GlassTower) return Mat.FarGlass;
            if (p.wall == Mat.Sandstone) return Mat.FarStone;
            if (p.wall == Mat.ConcreteFacade) return Mat.FarGrey;
            return Mat.FarBrick;
        }

        // ---------------- geometry ----------------

        struct Face
        {
            public Vector3 a, r, n;
            public float width;
            public Vector3 P(float s, float y, float depth = 0f) => new Vector3(a.x, 0f, a.z) + r * s + Vector3.up * y - n * depth;
        }

        static Face GetFace(Rect rect, int index)
        {
            switch (index)
            {
                case 0: return new Face { a = new Vector3(rect.xMax, 0, rect.yMin), r = Vector3.left, n = Vector3.back, width = rect.width };
                case 1: return new Face { a = new Vector3(rect.xMax, 0, rect.yMax), r = Vector3.back, n = Vector3.right, width = rect.height };
                case 2: return new Face { a = new Vector3(rect.xMin, 0, rect.yMax), r = Vector3.right, n = Vector3.forward, width = rect.width };
                default: return new Face { a = new Vector3(rect.xMin, 0, rect.yMin), r = Vector3.forward, n = Vector3.left, width = rect.height };
            }
        }

        public static void Build(BuildingPlan p, MatMesh detail, MatMesh far, Transform colliderParent)
        {
            var rng = new System.Random(p.seed);
            for (int m = 0; m < p.masses.Count; m++)
            {
                var mass = p.masses[m];
                bool topMass = m == p.masses.Count - 1;
                for (int f = 0; f < 4; f++)
                {
                    var face = GetFace(mass.rect, f);
                    bool exposedStreet = p.street[f];
                    float hiddenBelow = m == 0 ? p.neighborTop[f] : Mathf.Min(p.neighborTop[f], mass.y0);
                    BuildFace(p, detail, face, mass, m == 0, exposedStreet, hiddenBelow, rng);
                }
                if (!(topMass && p.skipTopRoof)) BuildRoof(p, detail, mass, topMass, rng);
                far.Mass(FarMaterial(p), Mat.Roof, mass.rect, mass.y0, mass.y1, 1f, 4f);
                AddCollider(colliderParent, mass);
            }
        }

        static void AddCollider(Transform parent, MassPlan mass)
        {
            if (parent == null) return;
            var go = new GameObject("Mass");
            go.transform.SetParent(parent, false);
            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(mass.rect.center.x, (mass.y0 + mass.y1) * 0.5f, mass.rect.center.y);
            box.size = new Vector3(mass.rect.width, mass.y1 - mass.y0, mass.rect.height);
            go.isStatic = true;
        }

        static void Wall(MatMesh mm, Mat mat, Face f, float s0, float s1, float y0, float y1, float depth = 0f, float uv = 2.5f)
        {
            if (s1 - s0 < 0.001f || y1 - y0 < 0.001f) return;
            mm.Quad(mat, f.P(s0, y0, depth), f.P(s1, y0, depth), f.P(s1, y1, depth), f.P(s0, y1, depth), uv);
        }

        static float WallUv(Mat wall) => wall == Mat.Sandstone ? 3f : wall == Mat.ConcreteFacade ? 3f : 2.5f;

        static Vector3 AxisSize(Face f, float alongR, float height, float alongN) =>
            new Vector3(Mathf.Abs(f.r.x) * alongR + Mathf.Abs(f.n.x) * alongN, height, Mathf.Abs(f.r.z) * alongR + Mathf.Abs(f.n.z) * alongN);

        static void Band(MatMesh mm, Mat mat, Face f, float s0, float s1, float y0, float y1, float proud)
        {
            var center = f.P((s0 + s1) * 0.5f, (y0 + y1) * 0.5f, -proud * 0.5f);
            mm.Box(mat, center, AxisSize(f, s1 - s0, y1 - y0, proud), 1.5f);
        }

        static Mat PickWindow(System.Random rng, float litShare)
        {
            double roll = rng.NextDouble();
            if (roll < litShare * 0.65) return Mat.WindowLitWarm;
            if (roll < litShare) return Mat.WindowLitCool;
            return Mat.Window;
        }

        static void BuildFace(BuildingPlan p, MatMesh mm, Face f, MassPlan mass, bool groundMass, bool street, float hiddenBelow, System.Random rng)
        {
            float wallUv = WallUv(p.wall);
            float rowStart = mass.y0;
            bool hasGround = groundMass && p.groundHeight > 0f;
            bool lowRise = !p.IsTower;

            // Rows: ground floor first (if this mass owns it), then regular floors.
            var rows = new List<(float y0, float y1, bool ground)>();
            float y = rowStart;
            if (hasGround) { rows.Add((y, y + p.groundHeight, true)); y += p.groundHeight; }
            while (y + p.floorHeight <= mass.y1 + 0.01f) { rows.Add((y, y + p.floorHeight, false)); y += p.floorHeight; }

            if (p.style == BuildingStyle.GlassTower)
            {
                float curtainFrom = hasGround ? mass.y0 + p.groundHeight : mass.y0;
                if (hasGround) GroundFloor(p, mm, f, mass.y0, curtainFrom, street, rng, flat: true);
                Wall(mm, p.curtain, f, 0f, f.width, curtainFrom, mass.y1, 0f, 1f);
                for (float band = curtainFrom; band < mass.y1 - 1f; band += p.floorHeight * 10f)
                    Band(mm, Mat.DarkTrim, f, 0f, f.width, band - 0.15f, band + 0.15f, 0.12f);
                return;
            }

            bool windowsOnFace = street || p.IsTower;
            if (lowRise)
            {
                foreach (var row in rows)
                {
                    if (row.ground && street && p.style == BuildingStyle.Walkup) { GroundFloor(p, mm, f, row.y0, row.y1, true, rng, flat: false); continue; }
                    bool windows = windowsOnFace && row.y0 + 0.5f >= hiddenBelow;
                    if (windows) InsetRow(p, mm, f, row.y0, row.y1, row.ground, rng);
                    else Wall(mm, p.wall, f, 0f, f.width, row.y0, row.y1, 0f, wallUv);
                }
                float remainder = mass.y1 - y;
                if (remainder > 0.01f) Wall(mm, p.wall, f, 0f, f.width, y, mass.y1, 0f, wallUv);
                if (street) Band(mm, p.trim, f, -0.3f, f.width + 0.3f, mass.y1 - 0.75f, mass.y1, 0.45f);
                return;
            }

            // Towers: continuous wall, proud glazing, floor bands.
            float wallFrom = mass.y0;
            if (hasGround)
            {
                GroundFloor(p, mm, f, mass.y0, mass.y0 + p.groundHeight, street, rng, flat: true);
                wallFrom = mass.y0 + p.groundHeight;
            }
            Wall(mm, p.wall, f, 0f, f.width, wallFrom, mass.y1, 0f, wallUv);

            float bay = p.style == BuildingStyle.StoneTower ? 2.2f : 1.9f;
            float winW = p.style == BuildingStyle.StoneTower ? 1.25f : 1.45f;
            float winH = p.style == BuildingStyle.StoneTower ? 1.9f : 2.1f;
            float margin = 1.1f;
            int bays = Mathf.FloorToInt((f.width - 2 * margin) / bay);
            if (bays < 1) return;
            float bayW = (f.width - 2 * margin) / bays;

            foreach (var row in rows)
            {
                if (row.ground || row.y0 + 0.5f < hiddenBelow) continue;
                float sill = row.y0 + (p.floorHeight - winH) * 0.55f;
                for (int i = 0; i < bays; i++)
                {
                    float c = margin + bayW * (i + 0.5f);
                    var mat = PickWindow(rng, p.litShare);
                    mm.Quad(mat, f.P(c - winW / 2, sill, -WindowProud), f.P(c + winW / 2, sill, -WindowProud),
                        f.P(c + winW / 2, sill + winH, -WindowProud), f.P(c - winW / 2, sill + winH, -WindowProud), Vector2.zero, Vector2.one);
                }
                if (p.style == BuildingStyle.StoneTower)
                    Band(mm, p.trim, f, 0f, f.width, row.y0 - 0.12f, row.y0 + 0.18f, 0.14f);
            }
        }

        /// <summary>Punched windows recessed into the wall with reveals, stone sills and (brownstones) lintels.</summary>
        static void InsetRow(BuildingPlan p, MatMesh mm, Face f, float y0, float y1, bool ground, System.Random rng)
        {
            float wallUv = WallUv(p.wall);
            bool brown = p.style == BuildingStyle.Brownstone;
            float bay = brown ? 2.7f : 2.4f;
            float winW = brown ? 1.15f : 1.0f;
            float winH = Mathf.Min(brown ? 1.95f : 1.7f, y1 - y0 - 1.2f);
            float margin = 1.0f;
            const float depth = 0.2f;

            int bays = Mathf.FloorToInt((f.width - 2 * margin) / bay);
            if (bays < 1 || winH < 0.8f) { Wall(mm, p.wall, f, 0f, f.width, y0, y1, 0f, wallUv); return; }
            float bayW = (f.width - 2 * margin) / bays;
            float sill = y0 + (ground ? 1.1f : 0.85f);
            float head = sill + winH;

            Wall(mm, p.wall, f, 0f, f.width, y0, sill, 0f, wallUv);
            Wall(mm, p.wall, f, 0f, f.width, head, y1, 0f, wallUv);
            float prev = 0f;
            for (int i = 0; i < bays; i++)
            {
                float c = margin + bayW * (i + 0.5f);
                float wl = c - winW / 2, wr = c + winW / 2;
                Wall(mm, p.wall, f, prev, wl, sill, head, 0f, wallUv);
                prev = wr;

                mm.Quad(PickWindow(rng, 0.2f), f.P(wl, sill, depth), f.P(wr, sill, depth), f.P(wr, head, depth), f.P(wl, head, depth), Vector2.zero, Vector2.one);
                mm.Quad(p.wall, f.P(wl, sill, 0), f.P(wl, sill, depth), f.P(wl, head, depth), f.P(wl, head, 0), wallUv);
                mm.Quad(p.wall, f.P(wr, sill, depth), f.P(wr, sill, 0), f.P(wr, head, 0), f.P(wr, head, depth), wallUv);
                mm.Quad(p.wall, f.P(wr, head, 0), f.P(wl, head, 0), f.P(wl, head, depth), f.P(wr, head, depth), wallUv);
                Band(mm, Mat.StoneTrim, f, wl - 0.12f, wr + 0.12f, sill - 0.09f, sill, 0.1f);
                if (brown) Band(mm, Mat.StoneTrim, f, wl - 0.15f, wr + 0.15f, head, head + 0.3f, 0.06f);
            }
            Wall(mm, p.wall, f, prev, f.width, sill, head, 0f, wallUv);
        }

        /// <summary>Street-level shops: dark kick plate, lit display windows between piers, sign band.</summary>
        static void GroundFloor(BuildingPlan p, MatMesh mm, Face f, float y0, float y1, bool street, System.Random rng, bool flat)
        {
            float wallUv = WallUv(p.wall);
            Mat pier = p.style == BuildingStyle.GlassTower ? Mat.Steel : p.wall;
            if (!street)
            {
                Wall(mm, pier, f, 0f, f.width, y0, y1, 0f, p.style == BuildingStyle.GlassTower ? 2f : wallUv);
                return;
            }

            float kick = y0 + 0.5f, signLo = y1 - 1.1f;
            Wall(mm, Mat.DarkTrim, f, 0f, f.width, y0, kick, 0f, 1f);
            Wall(mm, pier, f, 0f, f.width, signLo, y1, 0f, wallUv);
            Band(mm, Mat.DarkTrim, f, 0.2f, f.width - 0.2f, signLo + 0.1f, y1 - 0.15f, 0.18f);

            int bays = Mathf.Max(1, Mathf.RoundToInt((f.width - 1.2f) / 4.5f));
            float pierW = 0.6f;
            float bayW = (f.width - pierW) / bays;
            float depth = flat ? -WindowProud : 0.15f;
            float prev = 0f;
            if (flat) Wall(mm, pier, f, 0f, f.width, kick, signLo, 0f, wallUv);
            for (int i = 0; i < bays; i++)
            {
                float gl = pierW + i * bayW, gr = gl + bayW - pierW;
                mm.Quad(Mat.Storefront, f.P(gl, kick, depth), f.P(gr, kick, depth), f.P(gr, signLo, depth), f.P(gl, signLo, depth), Vector2.zero, Vector2.one);
                if (flat) continue;
                Wall(mm, pier, f, prev, gl, kick, signLo, 0f, wallUv);
                prev = gr;
                mm.Quad(Mat.DarkTrim, f.P(gl, kick, 0), f.P(gl, kick, depth), f.P(gl, signLo, depth), f.P(gl, signLo, 0), 1f);
                mm.Quad(Mat.DarkTrim, f.P(gr, kick, depth), f.P(gr, kick, 0), f.P(gr, signLo, 0), f.P(gr, signLo, depth), 1f);
                mm.Quad(Mat.DarkTrim, f.P(gr, signLo, 0), f.P(gl, signLo, 0), f.P(gl, signLo, depth), f.P(gr, signLo, depth), 1f);
            }
            if (!flat) Wall(mm, pier, f, prev, f.width, kick, signLo, 0f, wallUv);
        }

        static void BuildRoof(BuildingPlan p, MatMesh mm, MassPlan mass, bool topMass, System.Random rng)
        {
            var r = mass.rect;
            float y = mass.y1;
            mm.Quad(Mat.Roof, new Vector3(r.xMin, y, r.yMin), new Vector3(r.xMin, y, r.yMax), new Vector3(r.xMax, y, r.yMax), new Vector3(r.xMax, y, r.yMin), 4f);

            Mat parapet = p.style == BuildingStyle.GlassTower ? Mat.DarkTrim : p.wall;
            float h = p.style == BuildingStyle.GlassTower ? 1.2f : 1f, t = 0.3f;
            mm.BoxMinMax(parapet, new Vector3(r.xMin, y, r.yMin), new Vector3(r.xMax, y + h, r.yMin + t), 2.5f);
            mm.BoxMinMax(parapet, new Vector3(r.xMin, y, r.yMax - t), new Vector3(r.xMax, y + h, r.yMax), 2.5f);
            mm.BoxMinMax(parapet, new Vector3(r.xMin, y, r.yMin + t), new Vector3(r.xMin + t, y + h, r.yMax - t), 2.5f);
            mm.BoxMinMax(parapet, new Vector3(r.xMax - t, y, r.yMin + t), new Vector3(r.xMax, y + h, r.yMax - t), 2.5f);

            if (!topMass) return;

            if (p.IsTower && r.width > 12f && r.height > 12f)
            {
                // Mechanical penthouse.
                var core = new Rect(r.center.x - r.width * 0.25f, r.center.y - r.height * 0.25f, r.width * 0.5f, r.height * 0.5f);
                mm.Mass(p.style == BuildingStyle.GlassTower ? Mat.Steel : p.wall, Mat.Roof, core, y, y + 5f, 2.5f, 4f);
            }
            else if (rng.NextDouble() < 0.5)
            {
                var bulk = new Rect(r.xMin + r.width * 0.6f, r.center.y - 1.5f, 3f, 3f);
                mm.Mass(p.wall, Mat.Roof, bulk, y, y + 2.8f, 2.5f, 4f);
            }

            if (p.waterTower)
            {
                float tx = Mathf.Lerp(r.xMin + 3.5f, r.xMax - 3.5f, (float)rng.NextDouble());
                float tz = Mathf.Lerp(r.yMin + 3.5f, r.yMax - 3.5f, (float)rng.NextDouble());
                var baseC = new Vector3(tx, y, tz);
                const float legH = 3.2f, radius = 2.1f;
                for (int i = 0; i < 4; i++)
                {
                    float ang = (i + 0.5f) * Mathf.PI / 2f;
                    var leg = baseC + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * radius * 0.75f;
                    mm.Box(Mat.Steel, leg + Vector3.up * legH * 0.5f, new Vector3(0.18f, legH, 0.18f), 1f);
                }
                mm.Box(Mat.Steel, baseC + Vector3.up * legH, new Vector3(radius * 2f, 0.15f, radius * 2f), 1f);
                mm[Mat.WaterTowerWood].AddCylinder(baseC + Vector3.up * legH, radius, 3.6f, 14, 0, 1f, 1.4f);
                for (int i = 0; i < 3; i++)
                    mm[Mat.Steel].AddCylinder(baseC + Vector3.up * (legH + 0.5f + i * 1.2f), radius + 0.03f, 0.06f, 14, 0, 1f);
            }
        }
    }
}
