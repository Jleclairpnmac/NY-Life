using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>Roof slab, parapet and rooftop clutter placed on a 3 m cell grid so pieces never overlap or overhang.</summary>
    public static class RoofBuilder
    {
        const float Cell = 3f, Parapet = 0.3f;

        public static void Build(BuildingPlan p, MassPlan mass, bool topMass, MatMesh detail, MatMesh props, System.Random rng)
        {
            var r = mass.rect;
            float y = mass.y1;
            detail.Quad(Mat.Roof, new Vector3(r.xMin, y, r.yMin), new Vector3(r.xMin, y, r.yMax), new Vector3(r.xMax, y, r.yMax), new Vector3(r.xMax, y, r.yMin), 4f);

            Mat parapet = p.style == BuildingStyle.GlassTower ? Mat.DarkTrim : p.wall;
            float h = p.style == BuildingStyle.GlassTower ? 1.2f : 1f, t = Parapet;
            detail.BoxMinMax(parapet, new Vector3(r.xMin, y, r.yMin), new Vector3(r.xMax, y + h, r.yMin + t), 2.5f);
            detail.BoxMinMax(parapet, new Vector3(r.xMin, y, r.yMax - t), new Vector3(r.xMax, y + h, r.yMax), 2.5f);
            detail.BoxMinMax(parapet, new Vector3(r.xMin, y, r.yMin + t), new Vector3(r.xMin + t, y + h, r.yMax - t), 2.5f);
            detail.BoxMinMax(parapet, new Vector3(r.xMax - t, y, r.yMin + t), new Vector3(r.xMax, y + h, r.yMax - t), 2.5f);

            if (!topMass) return;

            if (p.crown)
            {
                Crown(detail, p, r, y);
                return;
            }

            var inner = new Rect(r.xMin + t + 0.2f, r.yMin + t + 0.2f, r.width - 2f * t - 0.4f, r.height - 2f * t - 0.4f);
            int nx = Mathf.FloorToInt(inner.width / Cell), nz = Mathf.FloorToInt(inner.height / Cell);
            if (nx < 1 || nz < 1) return;
            var origin = new Vector2(inner.center.x - nx * Cell * 0.5f, inner.center.y - nz * Cell * 0.5f);
            var used = new bool[nx, nz];
            Vector3 CellPos(int i, int k, int span) => new Vector3(origin.x + (i + span * 0.5f) * Cell, y, origin.y + (k + span * 0.5f) * Cell);

            if (p.IsTower && r.width > 12f && r.height > 12f)
            {
                int i0 = nx / 4, k0 = nz / 4, i1 = nx - nx / 4, k1 = nz - nz / 4;
                var core = new Rect(origin.x + i0 * Cell, origin.y + k0 * Cell, (i1 - i0) * Cell, (k1 - k0) * Cell);
                detail.Mass(p.style == BuildingStyle.GlassTower ? Mat.Steel : p.wall, Mat.Roof, core, y, y + 5f, 2.5f, 4f);
                for (int i = i0; i < i1; i++) for (int k = k0; k < k1; k++) used[i, k] = true;
            }
            else if (rng.NextDouble() < 0.5 && TryTake(used, 1, rng, out int bi, out int bk))
            {
                var c = CellPos(bi, bk, 1);
                detail.Mass(p.wall, Mat.Roof, new Rect(c.x - 1.4f, c.z - 1.4f, 2.8f, 2.8f), y, y + 2.8f, 2.5f, 4f);
            }

            if (p.waterTower && TryTake(used, 2, rng, out int wi, out int wk))
                DetailKit.Add(detail, KitPiece.WaterTower, Matrix4x4.Translate(CellPos(wi, wk, 2)), Vector3.one);

            int vents = rng.Next(5);
            for (int v = 0; v < vents && TryTake(used, 1, rng, out int vi, out int vk); v++)
                DetailKit.Add(props, KitPiece.Vent, Matrix4x4.Translate(CellPos(vi, vk, 1)), Vector3.one);
        }

        /// <summary>Marks a random free square of span × span cells as used.</summary>
        static bool TryTake(bool[,] used, int span, System.Random rng, out int ci, out int ck)
        {
            int nx = used.GetLength(0), nz = used.GetLength(1);
            ci = ck = 0;
            if (nx < span || nz < span) return false;
            for (int attempt = 0; attempt < 12; attempt++)
            {
                int i = rng.Next(nx - span + 1), k = rng.Next(nz - span + 1);
                bool free = true;
                for (int a = 0; a < span && free; a++) for (int b = 0; b < span && free; b++) free = !used[i + a, k + b];
                if (!free) continue;
                for (int a = 0; a < span; a++) for (int b = 0; b < span; b++) used[i + a, k + b] = true;
                ci = i; ck = k;
                return true;
            }
            return false;
        }

        /// <summary>Art Deco stepped crown: three shrinking tiers, each topped by a warm lit band.</summary>
        static void Crown(MatMesh mm, BuildingPlan p, Rect r, float y)
        {
            float[] scale = { 0.72f, 0.5f, 0.3f };
            foreach (float s in scale)
            {
                var tier = new Rect(r.center.x - r.width * s * 0.5f, r.center.y - r.height * s * 0.5f, r.width * s, r.height * s);
                mm.Mass(p.wall, Mat.Roof, tier, y, y + 3.4f, 2.5f, 4f);
                mm.Mass(Mat.CrownLight, Mat.Roof, new Rect(tier.x - 0.1f, tier.y - 0.1f, tier.width + 0.2f, tier.height + 0.2f), y + 3.4f, y + 4f, 1f, 4f);
                y += 4f;
            }
        }
    }
}
