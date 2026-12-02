using System.Collections.Generic;
using NycGame.City;
using UnityEditor;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>Generates streets, sidewalks, building blocks, road markings, street props and boundaries.</summary>
    public static class CityBuilder
    {
        public const string MeshFolder = MaterialLibrary.GeneratedRoot + "/Meshes/City";
        const float LodDetail = 0.25f;

        public static void Build(CityLayout layout, Transform root)
        {
            var grid = layout.CreateGrid();
            var rng = new System.Random(layout.seed);

            BuildGround(grid, root);
            var blocksRoot = new GameObject("Blocks").transform;
            blocksRoot.SetParent(root, false);
            var propsRoot = new GameObject("StreetProps").transform;
            propsRoot.SetParent(root, false);

            for (int iz = 0; iz < grid.BlocksZ; iz++)
            for (int ix = 0; ix < grid.BlocksX; ix++)
                BuildBlock(layout, grid, ix, iz, blocksRoot, propsRoot, rng);

            BuildMarkings(grid, root);
            BuildBoundary(grid, root);
        }

        // ---------------- ground ----------------

        static void BuildGround(CityGrid grid, Transform root)
        {
            var size = grid.TotalSize;
            const float extent = 3500f;
            var mm = new MatMesh();
            var c = new Vector3(size.x / 2f, 0f, size.y / 2f);
            mm.Quad(Mat.Asphalt, c + new Vector3(-extent, 0, -extent), c + new Vector3(-extent, 0, extent),
                c + new Vector3(extent, 0, extent), c + new Vector3(extent, 0, -extent), 5f);
            var go = mm.CreateObject("Asphalt", root, $"{MeshFolder}/Asphalt.asset", castShadows: false);
            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(c.x, -0.5f, c.z);
            box.size = new Vector3(size.x + 400f, 1f, size.y + 400f);
        }

        // ---------------- blocks ----------------

        static void BuildBlock(CityLayout layout, CityGrid grid, int ix, int iz, Transform blocksRoot, Transform propsRoot, System.Random rng)
        {
            var rect = grid.BlockRect(ix, iz);
            bool hero = new Vector2Int(ix, iz) == grid.HeroBlock;
            var block = new GameObject($"Block_{ix}_{iz}");
            block.transform.SetParent(blocksRoot, false);
            block.isStatic = true;

            BuildSidewalk(rect, block.transform, $"{MeshFolder}/Sidewalk_{ix}_{iz}.asset");

            float sw = layout.sidewalkWidth;
            var inner = new Rect(rect.xMin + sw, rect.yMin + sw, rect.width - 2 * sw, rect.height - 2 * sw);
            var lots = hero ? HeroLots(inner) : CityGrid.SubdivideBlock(inner, rng, layout.minLotWidth, layout.maxLotWidth);

            var hx = grid.HeroBlock;
            bool nearHero = Mathf.Abs(ix - hx.x) <= 1 && Mathf.Abs(iz - hx.y) <= 1;
            float maxHeight = hero ? 70f : nearHero ? 135f : 190f;

            var plans = new List<BuildingPlan>();
            foreach (var lot in lots)
            {
                var street = new bool[4];
                street[0] = Mathf.Abs(lot.yMin - inner.yMin) < 0.01f;
                street[1] = Mathf.Abs(lot.xMax - inner.xMax) < 0.01f;
                street[2] = Mathf.Abs(lot.yMax - inner.yMax) < 0.01f;
                street[3] = Mathf.Abs(lot.xMin - inner.xMin) < 0.01f;
                plans.Add(BuildingBuilder.Plan(lot, HeroLayout.SidewalkTop, street, street[1] || street[3], maxHeight, rng));
            }
            ComputeNeighbors(plans);

            var detail = new MatMesh();
            var far = new MatMesh();
            var colliders = new GameObject("Colliders").transform;
            colliders.SetParent(block.transform, false);
            foreach (var plan in plans) BuildingBuilder.Build(plan, detail, far, colliders);

            var detailGo = detail.CreateObject("Detail", block.transform, $"{MeshFolder}/Block_{ix}_{iz}_detail.asset");
            var farGo = far.CreateObject("Far", block.transform, $"{MeshFolder}/Block_{ix}_{iz}_far.asset");
            var lod = block.AddComponent<LODGroup>();
            lod.SetLODs(new[]
            {
                new LOD(LodDetail, new Renderer[] { detailGo.GetComponent<MeshRenderer>() }),
                new LOD(0f, new Renderer[] { farGo.GetComponent<MeshRenderer>() }),
            });
            lod.RecalculateBounds();

            PlaceStreetProps(rect, propsRoot, rng, hero);
        }

        /// <summary>Lots around the hero tower: two per side strip and one behind; the front stays a plaza.</summary>
        static List<Rect> HeroLots(Rect inner)
        {
            var podium = HeroLayout.PodiumRect;
            const float gap = 4f;
            float westR = podium.xMin - gap, eastL = podium.xMax + gap;
            float midZ = inner.center.y;
            return new List<Rect>
            {
                Rect.MinMaxRect(inner.xMin, inner.yMin, westR, midZ),
                Rect.MinMaxRect(inner.xMin, midZ, westR, inner.yMax),
                Rect.MinMaxRect(eastL, inner.yMin, inner.xMax, midZ),
                Rect.MinMaxRect(eastL, midZ, inner.xMax, inner.yMax),
                Rect.MinMaxRect(westR, podium.yMax + gap, eastL, inner.yMax),
            };
        }

        /// <summary>For each face, the height a touching neighbor hides (only when it covers almost all of the face).</summary>
        static void ComputeNeighbors(List<BuildingPlan> plans)
        {
            foreach (var a in plans)
            for (int f = 0; f < 4; f++)
            {
                if (a.street[f]) continue;
                var r = a.lot;
                float covered = 0f, minTop = float.MaxValue;
                float faceLen = f % 2 == 0 ? r.width : r.height;
                foreach (var b in plans)
                {
                    if (b == a) continue;
                    var o = b.lot;
                    float overlap;
                    bool touching;
                    switch (f)
                    {
                        case 0: touching = Mathf.Abs(o.yMax - r.yMin) < 0.05f; overlap = Mathf.Min(o.xMax, r.xMax) - Mathf.Max(o.xMin, r.xMin); break;
                        case 1: touching = Mathf.Abs(o.xMin - r.xMax) < 0.05f; overlap = Mathf.Min(o.yMax, r.yMax) - Mathf.Max(o.yMin, r.yMin); break;
                        case 2: touching = Mathf.Abs(o.yMin - r.yMax) < 0.05f; overlap = Mathf.Min(o.xMax, r.xMax) - Mathf.Max(o.xMin, r.xMin); break;
                        default: touching = Mathf.Abs(o.xMax - r.xMin) < 0.05f; overlap = Mathf.Min(o.yMax, r.yMax) - Mathf.Max(o.yMin, r.yMin); break;
                    }
                    if (!touching || overlap <= 0.01f) continue;
                    covered += overlap;
                    minTop = Mathf.Min(minTop, b.BaseTop);
                }
                a.neighborTop[f] = covered >= faceLen * 0.9f ? minTop : 0f;
            }
        }

        static void BuildSidewalk(Rect rect, Transform parent, string meshPath)
        {
            const float h = HeroLayout.SidewalkTop, curb = 0.35f;
            var mm = new MatMesh();
            var inner = new Rect(rect.xMin + curb, rect.yMin + curb, rect.width - 2 * curb, rect.height - 2 * curb);
            mm.Quad(Mat.Sidewalk, new Vector3(inner.xMin, h, inner.yMin), new Vector3(inner.xMin, h, inner.yMax),
                new Vector3(inner.xMax, h, inner.yMax), new Vector3(inner.xMax, h, inner.yMin), 3f);
            // Granite curb: top strips plus the vertical faces.
            void Top(float x0, float z0, float x1, float z1) =>
                mm.Quad(Mat.Curb, new Vector3(x0, h, z0), new Vector3(x0, h, z1), new Vector3(x1, h, z1), new Vector3(x1, h, z0), 1.5f);
            Top(rect.xMin, rect.yMin, rect.xMax, inner.yMin);
            Top(rect.xMin, inner.yMax, rect.xMax, rect.yMax);
            Top(rect.xMin, inner.yMin, inner.xMin, inner.yMax);
            Top(inner.xMax, inner.yMin, rect.xMax, inner.yMax);
            mm[Mat.Curb].AddQuad(new Vector3(rect.xMax, 0, rect.yMin), new Vector3(rect.xMin, 0, rect.yMin), new Vector3(rect.xMin, h, rect.yMin), new Vector3(rect.xMax, h, rect.yMin), 0, 1.5f);
            mm[Mat.Curb].AddQuad(new Vector3(rect.xMax, 0, rect.yMax), new Vector3(rect.xMax, 0, rect.yMin), new Vector3(rect.xMax, h, rect.yMin), new Vector3(rect.xMax, h, rect.yMax), 0, 1.5f);
            mm[Mat.Curb].AddQuad(new Vector3(rect.xMin, 0, rect.yMax), new Vector3(rect.xMax, 0, rect.yMax), new Vector3(rect.xMax, h, rect.yMax), new Vector3(rect.xMin, h, rect.yMax), 0, 1.5f);
            mm[Mat.Curb].AddQuad(new Vector3(rect.xMin, 0, rect.yMin), new Vector3(rect.xMin, 0, rect.yMax), new Vector3(rect.xMin, h, rect.yMax), new Vector3(rect.xMin, h, rect.yMin), 0, 1.5f);

            var go = mm.CreateObject("Sidewalk", parent, meshPath, castShadows: false);
            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(rect.center.x, h / 2f, rect.center.y);
            box.size = new Vector3(rect.width, h, rect.height);
        }

        // ---------------- props ----------------

        static void PlaceStreetProps(Rect rect, Transform parent, System.Random rng, bool hero)
        {
            const float y = HeroLayout.SidewalkTop;
            var spawn = HeroLayout.PlayerSpawn;
            var group = new GameObject($"Props_{rect.center.x:0}_{rect.center.y:0}").transform;
            group.SetParent(parent, false);

            bool Clear(Vector3 p) => new Vector2(p.x - spawn.x, p.z - spawn.z).magnitude > 6f;

            // Street lamps along every curb, arm toward the street.
            const float spacing = 32f, inset = 0.7f;
            for (int edge = 0; edge < 4; edge++)
            {
                float len = edge % 2 == 0 ? rect.width : rect.height;
                for (float s = 9f; s < len - 8f; s += spacing)
                {
                    Vector3 pos; float yaw;
                    switch (edge)
                    {
                        case 0: pos = new Vector3(rect.xMin + s, y, rect.yMin + inset); yaw = 90f; break;
                        case 1: pos = new Vector3(rect.xMax - inset, y, rect.yMin + s); yaw = 0f; break;
                        case 2: pos = new Vector3(rect.xMax - s, y, rect.yMax - inset); yaw = -90f; break;
                        default: pos = new Vector3(rect.xMin + inset, y, rect.yMax - s); yaw = 180f; break;
                    }
                    if (Clear(pos)) Place(Prop.StreetLamp, pos, yaw, group);
                }
            }

            // Hydrants and trash cans near corners.
            Place(Prop.Hydrant, new Vector3(rect.xMin + 7f, y, rect.yMin + 0.6f), (float)rng.NextDouble() * 360f, group);
            Place(Prop.Hydrant, new Vector3(rect.xMax - 0.6f, y, rect.yMax - 9f), (float)rng.NextDouble() * 360f, group);
            Place(Prop.TrashCan, new Vector3(rect.xMax - 2.2f, y, rect.yMin + 1.2f), (float)rng.NextDouble() * 360f, group);
            Place(Prop.TrashCan, new Vector3(rect.xMin + 1.2f, y, rect.yMax - 2.2f), (float)rng.NextDouble() * 360f, group);

            if (hero)
            {
                // Planters framing the plaza in front of the tower.
                var podium = HeroLayout.PodiumRect;
                for (int i = 0; i < 4; i++)
                {
                    float x = podium.xMin + 3f + i * (podium.width - 6f) / 3f;
                    if (Mathf.Abs(x - HeroLayout.Center.x) < 4f) continue;
                    Place(Prop.Planter, new Vector3(x, y, rect.yMin + 12f), 0f, group);
                }
            }
        }

        static void Place(Prop prop, Vector3 pos, float yaw, Transform parent)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(PropLibrary.Get(prop), parent);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        }

        // ---------------- markings ----------------

        static void BuildMarkings(CityGrid grid, Transform root)
        {
            const float y = 0.025f;
            float pitchX = grid.BlockX + grid.AvenueWidth, pitchZ = grid.BlockZ + grid.StreetWidth;
            var chunks = new Dictionary<Vector2Int, MatMesh>();

            void Paint(float x0, float z0, float x1, float z1)
            {
                var key = new Vector2Int(Mathf.FloorToInt((x0 + x1) * 0.5f / pitchX), Mathf.FloorToInt((z0 + z1) * 0.5f / pitchZ));
                if (!chunks.TryGetValue(key, out var mm)) chunks[key] = mm = new MatMesh();
                mm.Quad(Mat.RoadPaint, new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0), 2f);
            }

            var size = grid.TotalSize;
            // Avenues: crosswalks at each block corner, stop lines, dashed lane lines.
            for (int i = 0; i <= grid.BlocksX; i++)
            {
                float ax0 = i * pitchX, ax1 = ax0 + grid.AvenueWidth, axc = (ax0 + ax1) / 2f;
                for (int j = 0; j < grid.BlocksZ; j++)
                {
                    float z0 = j * pitchZ + grid.StreetWidth, z1 = (j + 1) * pitchZ;
                    for (float x = ax0 + 0.9f; x < ax1 - 0.9f; x += 1.2f)
                    {
                        Paint(x, z0 + 0.3f, x + 0.6f, z0 + 4.2f);
                        Paint(x, z1 - 4.2f, x + 0.6f, z1 - 0.3f);
                    }
                    Paint(ax0 + 0.5f, z0 + 5f, ax1 - 0.5f, z0 + 5.4f);
                    Paint(ax0 + 0.5f, z1 - 5.4f, ax1 - 0.5f, z1 - 5f);
                    foreach (float lx in new[] { axc - 9f, axc - 3f, axc + 3f, axc + 9f })
                        for (float z = z0 + 8f; z < z1 - 11f; z += 9f)
                            Paint(lx - 0.075f, z, lx + 0.075f, z + 3f);
                }
            }
            // Cross streets: crosswalks at each block corner and a dashed center line.
            for (int j = 0; j <= grid.BlocksZ; j++)
            {
                float sz0 = j * pitchZ, sz1 = sz0 + grid.StreetWidth, szc = (sz0 + sz1) / 2f;
                for (int i = 0; i < grid.BlocksX; i++)
                {
                    float x0 = i * pitchX + grid.AvenueWidth, x1 = (i + 1) * pitchX;
                    for (float z = sz0 + 0.9f; z < sz1 - 0.9f; z += 1.2f)
                    {
                        Paint(x0 + 0.3f, z, x0 + 4.2f, z + 0.6f);
                        Paint(x1 - 4.2f, z, x1 - 0.3f, z + 0.6f);
                    }
                    for (float x = x0 + 8f; x < x1 - 11f; x += 9f)
                        Paint(x, szc - 0.075f, x + 3f, szc + 0.075f);
                }
            }

            var markingsRoot = new GameObject("RoadMarkings").transform;
            markingsRoot.SetParent(root, false);
            foreach (var kv in chunks)
            {
                var go = kv.Value.CreateObject($"Markings_{kv.Key.x}_{kv.Key.y}", markingsRoot, $"{MeshFolder}/Markings_{kv.Key.x}_{kv.Key.y}.asset", castShadows: false);
                go.GetComponent<MeshRenderer>().receiveShadows = true;
                var lod = go.AddComponent<LODGroup>();
                lod.SetLODs(new[] { new LOD(0.12f, new Renderer[] { go.GetComponent<MeshRenderer>() }) });
                lod.RecalculateBounds();
            }
        }

        // ---------------- boundary ----------------

        static void BuildBoundary(CityGrid grid, Transform root)
        {
            var size = grid.TotalSize;
            var go = new GameObject("Boundary");
            go.transform.SetParent(root, false);
            void Wall(Vector3 center, Vector3 extents)
            {
                var box = go.AddComponent<BoxCollider>();
                box.center = center;
                box.size = extents;
            }
            const float h = 80f;
            Wall(new Vector3(-0.5f, h / 2, size.y / 2), new Vector3(1f, h, size.y));
            Wall(new Vector3(size.x + 0.5f, h / 2, size.y / 2), new Vector3(1f, h, size.y));
            Wall(new Vector3(size.x / 2, h / 2, -0.5f), new Vector3(size.x, h, 1f));
            Wall(new Vector3(size.x / 2, h / 2, size.y + 0.5f), new Vector3(size.x, h, 1f));
        }
    }
}
