using System.Collections.Generic;
using NycGame.City;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Low-cost distant city: the street grid continues for several blocks past the playable area,
    /// filled with textured boxes and the landmark towers from <see cref="LandmarkBuilder"/>. No colliders.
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
            var landmarks = LandmarkBuilder.Placements(grid);
            var landmarkBlocks = new HashSet<Vector2Int>();
            var landmarkMesh = new MatMesh();
            foreach (var p in landmarks)
            {
                if (p.kind != Landmark.OneWorldTrade) landmarkBlocks.Add(LandmarkBuilder.BlockOf(p, grid));
                LandmarkBuilder.Build(p, landmarkMesh);
            }
            landmarkMesh.CreateObject("Landmarks", parent, $"{CityBuilder.MeshFolder}/Landmarks.asset");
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

                if (landmarkBlocks.Contains(new Vector2Int(ix, iz))) continue;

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
    }
}
