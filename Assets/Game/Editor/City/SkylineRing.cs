using System.Collections.Generic;
using NycGame.City;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Low-cost distant city: the street grid continues for several blocks past the playable area,
    /// filled with textured boxes and two landmark silhouettes. No colliders.
    /// </summary>
    public static class SkylineRing
    {
        public const int Rings = 4;

        public static void Build(CityGrid grid, int seed, Transform root)
        {
            var rng = new System.Random(seed * 7 + 3);
            var parent = new GameObject("SkylineRing").transform;
            parent.SetParent(root, false);

            var chunks = new Dictionary<int, MatMesh>();
            var landmarkA = new Vector2Int(-2, grid.BlocksZ + 1);
            var landmarkB = new Vector2Int(grid.BlocksX + 1, -2);
            Mat[] farMats = { Mat.FarBrick, Mat.FarBrick, Mat.FarStone, Mat.FarGrey, Mat.FarGlass };

            for (int iz = -Rings; iz < grid.BlocksZ + Rings; iz++)
            for (int ix = -Rings; ix < grid.BlocksX + Rings; ix++)
            {
                if (ix >= 0 && ix < grid.BlocksX && iz >= 0 && iz < grid.BlocksZ) continue;
                var rect = grid.BlockRect(ix, iz);
                var center = grid.BlockRect(grid.HeroBlock.x, grid.HeroBlock.y).center;
                int chunkKey = Mathf.RoundToInt((Mathf.Atan2(rect.center.y - center.y, rect.center.x - center.x) + Mathf.PI) / (Mathf.PI / 4f)) % 8;
                if (!chunks.TryGetValue(chunkKey, out var mm)) chunks[chunkKey] = mm = new MatMesh();

                mm.Mass(Mat.Curb, Mat.Sidewalk, rect, 0f, HeroLayout.SidewalkTop, 1.5f, 3f);
                var inner = new Rect(rect.xMin + 4.5f, rect.yMin + 4.5f, rect.width - 9f, rect.height - 9f);

                if (new Vector2Int(ix, iz) == landmarkA) { DecoLandmark(mm, inner.center); continue; }
                if (new Vector2Int(ix, iz) == landmarkB) { SpireLandmark(mm, inner.center); continue; }

                foreach (var lot in CityGrid.SubdivideBlock(inner, rng, 22f, 48f))
                {
                    double roll = rng.NextDouble();
                    float height = roll < 0.35 ? Mathf.Lerp(18f, 40f, (float)rng.NextDouble())
                        : roll < 0.85 ? Mathf.Lerp(40f, 130f, (float)rng.NextDouble())
                        : Mathf.Lerp(140f, 250f, (float)rng.NextDouble());
                    var mat = farMats[rng.Next(farMats.Length)];
                    float y0 = HeroLayout.SidewalkTop;
                    mm.Mass(mat, Mat.Roof, lot, y0, y0 + height, 1f, 4f);
                    if (height > 60f && rng.NextDouble() < 0.4)
                    {
                        var top = new Rect(lot.xMin + 4f, lot.yMin + 4f, lot.width - 8f, lot.height - 8f);
                        if (top.width > 6f && top.height > 6f)
                            mm.Mass(mat, Mat.Roof, top, y0 + height, y0 + height + Mathf.Lerp(15f, 60f, (float)rng.NextDouble()), 1f, 4f);
                    }
                }
            }

            foreach (var kv in chunks)
                kv.Value.CreateObject($"Ring_{kv.Key}", parent, $"{CityBuilder.MeshFolder}/Ring_{kv.Key}.asset");
        }

        /// <summary>Stepped Art Deco tower with a mast, Empire State style.</summary>
        static void DecoLandmark(MatMesh mm, Vector2 c)
        {
            float y = HeroLayout.SidewalkTop;
            (float w, float d, float top)[] tiers = { (70f, 55f, 25f), (44f, 34f, 320f), (32f, 24f, 345f), (20f, 16f, 372f) };
            foreach (var t in tiers)
            {
                var r = new Rect(c.x - t.w / 2, c.y - t.d / 2, t.w, t.d);
                mm.Mass(Mat.FarStone, Mat.Roof, r, y, t.top, 1f, 4f);
                y = t.top;
            }
            mm[Mat.FarStone].AddCylinder(new Vector3(c.x, y, c.y), 4f, 30f, 12, 0, 2f, 4f);
            mm[Mat.Steel].AddCylinder(new Vector3(c.x, y + 34f, c.y), 0.7f, 60f, 6, 0, 1f);
        }

        /// <summary>Tapering glass supertall with a spire, One World Trade style.</summary>
        static void SpireLandmark(MatMesh mm, Vector2 c)
        {
            float y = HeroLayout.SidewalkTop;
            mm.Mass(Mat.FarGrey, Mat.Roof, new Rect(c.x - 32f, c.y - 32f, 64f, 64f), y, 55f, 1f, 4f);
            const int steps = 14;
            for (int i = 0; i < steps; i++)
            {
                float t = i / (float)steps;
                float s = Mathf.Lerp(60f, 26f, t);
                float y0 = Mathf.Lerp(55f, 415f, t), y1 = Mathf.Lerp(55f, 415f, (i + 1) / (float)steps);
                mm.Mass(Mat.FarGlass, Mat.Roof, new Rect(c.x - s / 2, c.y - s / 2, s, s), y0, y1, 1f, 4f);
            }
            mm[Mat.Steel].AddCylinder(new Vector3(c.x, 415f, c.y), 1.2f, 125f, 8, 0, 1f);
        }
    }
}
