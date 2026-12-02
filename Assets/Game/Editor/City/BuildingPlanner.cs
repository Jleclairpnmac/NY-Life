using System.Collections.Generic;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>Chooses style, floors, setback masses and materials for each lot, and which face spans neighbours hide.</summary>
    public static class BuildingPlanner
    {
        public static BuildingPlan Plan(Rect lot, float baseY, bool[] street, bool avenue, float maxHeight, System.Random rng)
        {
            var p = new BuildingPlan { lot = lot, baseY = baseY, seed = rng.Next() };
            for (int i = 0; i < 4; i++) p.street[i] = street[i];

            p.style = PickStyle((float)rng.NextDouble(), lot.width < 16f, avenue);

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
                case BuildingStyle.CastIronLoft:
                    p.wall = rng.NextDouble() < 0.5 ? Mat.Sandstone : Mat.ConcreteFacade; p.trim = Mat.DarkTrim;
                    p.floorHeight = 3.6f; p.groundHeight = 4.8f;
                    floors = rng.Next(5, 8);
                    p.waterTower = rng.NextDouble() < 0.45;
                    break;
                case BuildingStyle.StoneTower:
                    p.wall = rng.NextDouble() < 0.6 ? Mat.Sandstone : Mat.BrickRed; p.trim = Mat.StoneTrim;
                    p.floorHeight = 3.5f; p.groundHeight = 4.8f;
                    floors = rng.Next(14, 34);
                    break;
                case BuildingStyle.ArtDecoTower:
                    p.wall = rng.NextDouble() < 0.6 ? Mat.Sandstone : Mat.BrickBrown; p.trim = Mat.StoneTrim;
                    p.floorHeight = 3.5f; p.groundHeight = 5.2f;
                    floors = rng.Next(20, 41);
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
                    p.masses.Add(new MassPlan(lot, baseY, FloorTop(f1)));
                    p.masses.Add(new MassPlan(Inset(lot, 2.5f), FloorTop(f1), FloorTop(f2)));
                    p.masses.Add(new MassPlan(Inset(lot, 5f), FloorTop(f2), top));
                    break;
                }
                case BuildingStyle.ArtDecoTower:
                {
                    var rect = lot;
                    int floor = 0;
                    float y0 = baseY;
                    while (true)
                    {
                        int next = floor + rng.Next(8, 13);
                        bool last = next >= floors || rect.width - 5f < 10f || rect.height - 5f < 10f;
                        if (last) next = floors;
                        float y1 = FloorTop(next);
                        p.masses.Add(new MassPlan(rect, y0, y1));
                        if (last) break;
                        rect = Inset(rect, 2.5f);
                        floor = next;
                        y0 = y1;
                    }
                    if (p.masses.Count < 3 && p.Top - baseY > 60f) SplitForSetbacks(p);
                    p.crown = true;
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

        static BuildingStyle PickStyle(float roll, bool narrow, bool avenue)
        {
            if (narrow)
                return roll < 0.45f ? BuildingStyle.Brownstone : roll < 0.85f ? BuildingStyle.Walkup : BuildingStyle.CastIronLoft;
            if (avenue)
                return roll < 0.18f ? BuildingStyle.Walkup : roll < 0.28f ? BuildingStyle.CastIronLoft : roll < 0.50f ? BuildingStyle.StoneTower
                    : roll < 0.65f ? BuildingStyle.ArtDecoTower : roll < 0.85f ? BuildingStyle.GlassTower : BuildingStyle.ConcreteTower;
            return roll < 0.28f ? BuildingStyle.Brownstone : roll < 0.58f ? BuildingStyle.Walkup : roll < 0.70f ? BuildingStyle.CastIronLoft
                : roll < 0.84f ? BuildingStyle.StoneTower : roll < 0.90f ? BuildingStyle.ArtDecoTower : roll < 0.95f ? BuildingStyle.ConcreteTower : BuildingStyle.GlassTower;
        }

        /// <summary>Narrow Art Deco lots cannot inset every 8–12 floors; give them a shallow stepped top instead.</summary>
        static void SplitForSetbacks(BuildingPlan p)
        {
            var last = p.masses[p.masses.Count - 1];
            p.masses.RemoveAt(p.masses.Count - 1);
            float h = last.y1 - last.y0;
            float a = last.y0 + h * 0.8f, b = last.y0 + h * 0.92f;
            p.masses.Add(new MassPlan(last.rect, last.y0, a));
            p.masses.Add(new MassPlan(Inset(last.rect, 1.2f), a, b));
            p.masses.Add(new MassPlan(Inset(last.rect, 2.4f), b, last.y1));
        }

        public static Rect Inset(Rect r, float d) => new Rect(r.xMin + d, r.yMin + d, Mathf.Max(4f, r.width - 2 * d), Mathf.Max(4f, r.height - 2 * d));

        public static Mat FarMaterial(BuildingPlan p)
        {
            if (p.style == BuildingStyle.GlassTower) return Mat.FarGlass;
            if (p.wall == Mat.Sandstone) return Mat.FarStone;
            if (p.wall == Mat.ConcreteFacade) return Mat.FarGrey;
            return Mat.FarBrick;
        }

        /// <summary>For each non-street face, every span a touching neighbour covers, up to the neighbour's base-mass top.</summary>
        public static void ComputeNeighbors(List<BuildingPlan> plans)
        {
            foreach (var a in plans)
            for (int f = 0; f < 4; f++)
            {
                a.neighbors[f].Clear();
                if (a.street[f]) continue;
                var r = a.lot;
                var face = BuildingBuilder.GetFace(r, f);
                foreach (var b in plans)
                {
                    if (b == a) continue;
                    var o = b.lot;
                    bool touching;
                    float lo, hi;
                    switch (f)
                    {
                        case 0: touching = Mathf.Abs(o.yMax - r.yMin) < 0.05f; lo = Mathf.Max(o.xMin, r.xMin); hi = Mathf.Min(o.xMax, r.xMax); break;
                        case 1: touching = Mathf.Abs(o.xMin - r.xMax) < 0.05f; lo = Mathf.Max(o.yMin, r.yMin); hi = Mathf.Min(o.yMax, r.yMax); break;
                        case 2: touching = Mathf.Abs(o.yMin - r.yMax) < 0.05f; lo = Mathf.Max(o.xMin, r.xMin); hi = Mathf.Min(o.xMax, r.xMax); break;
                        default: touching = Mathf.Abs(o.xMax - r.xMin) < 0.05f; lo = Mathf.Max(o.yMin, r.yMin); hi = Mathf.Min(o.yMax, r.yMax); break;
                    }
                    if (!touching || hi - lo <= 0.01f) continue;
                    float s0 = FaceS(face, f, lo), s1 = FaceS(face, f, hi);
                    a.neighbors[f].Add(new NeighborSpan { s0 = Mathf.Min(s0, s1), s1 = Mathf.Max(s0, s1), top = b.BaseTop });
                }
            }
        }

        /// <summary>Face-space s of a world coordinate along the face (x for faces 0/2, z for faces 1/3).</summary>
        static float FaceS(BuildingBuilder.Face face, int f, float coord)
        {
            var p = f % 2 == 0 ? new Vector3(coord, 0f, face.a.z) : new Vector3(face.a.x, 0f, coord);
            return Vector3.Dot(p - new Vector3(face.a.x, 0f, face.a.z), face.r);
        }
    }
}
