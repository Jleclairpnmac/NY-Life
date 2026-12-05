using NycGame.Look;
using UnityEditor;
using UnityEngine;
using L = NycGame.EditorTools.HeroLayout;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The Meridian's grand arrival: a coffered, chandeliered lobby and a forecourt of reflecting pools,
    /// planted trees and living walls in front of the podium. The aisle x 412-418 from the door to the
    /// elevators stays clear inside and out.
    /// </summary>
    public static partial class HeroTowerBuilder
    {
        public const float AisleMinX = 412f, AisleMaxX = 418f;
        public const float ForecourtMinX = 389f, ForecourtMaxX = 441f, ForecourtMinZ = 264.5f;
        public static readonly Rect WestPool = Rect.MinMaxRect(394.5f, 267.5f, 409f, 283.5f);
        public static readonly Rect EastPool = Rect.MinMaxRect(421f, 267.5f, 435.5f, 283.5f);
        public static readonly float[] ForecourtTreeZ = { 267f, 271.5f, 276f, 280.5f, 285f };
        public const float WestTreeX = 391.3f, EastTreeX = 438.7f;

        const float PoolRimTop = 0.5f, PoolWater = 0.4f;

        // ---------------- lobby ----------------

        static void BuildLobbyGrandeur(MatMesh mm, float floorY, float ceil)
        {
            var r = L.LobbyRect;
            float x0 = r.xMin, x1 = r.xMax, z0 = r.yMin, zb = BackWallZ;

            // Coffered ceiling: cross beams resting on the columns, nave beams either side of the aisle, a cornice.
            const float beam = 0.5f;
            foreach (float bz in new[] { 293.5f, 297.5f, 301.5f })
                CeilingBeam(mm, new Vector3(x0, ceil - beam, bz - 0.3f), new Vector3(x1, ceil, bz + 0.3f));
            foreach (float bx in new[] { AisleMinX, AisleMaxX })
                CeilingBeam(mm, new Vector3(bx - 0.25f, ceil - beam, z0), new Vector3(bx + 0.25f, ceil, zb));
            CeilingBeam(mm, new Vector3(x0, ceil - 0.45f, z0), new Vector3(x0 + 0.4f, ceil, zb));
            CeilingBeam(mm, new Vector3(x1 - 0.4f, ceil - 0.45f, z0), new Vector3(x1, ceil, zb));
            CeilingBeam(mm, new Vector3(x0, ceil - 0.45f, zb - 0.4f), new Vector3(x1, ceil, zb));
            CeilingBeam(mm, new Vector3(x0, ceil - 0.45f, z0), new Vector3(x1, ceil, z0 + 0.4f));

            // Crystal chandeliers down the nave, the two in the middle bays grander.
            foreach (var (cz, radius) in new[] { (290.6f, 0.8f), (295.5f, 1.15f), (299.5f, 1.15f), (304.6f, 0.8f) })
            {
                DecoPieces.Chandelier(mm, new Vector3(L.Center.x, ceil, cz), radius);
                if (radius > 1f) DecoPieces.Chandelier(mm, new Vector3(L.Center.x, ceil - 0.5f, cz), radius * 0.55f);
            }

            // Brass and black marble compass medallion on the runner.
            var mid = new Vector3(L.Center.x, floorY + 0.006f, (z0 + zb) / 2f);
            StreetPieces.Annulus(mm, Mat.Lacquer, mid, 1.35f, 2f, 40);
            StreetPieces.Annulus(mm, Mat.Brass, mid + Vector3.up * 0.001f, 2f, 2.08f, 40);
            StreetPieces.Annulus(mm, Mat.Brass, mid + Vector3.up * 0.001f, 1.27f, 1.35f, 40);
            StreetPieces.Annulus(mm, Mat.MarbleWhite, mid, 0.3f, 1.27f, 32);
            StreetPieces.Annulus(mm, Mat.Gold, mid + Vector3.up * 0.002f, 0f, 0.3f, 16);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f, len = i % 2 == 0 ? 1.9f : 1.2f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                mm[Mat.Brass].AddOrientedBox(mid + dir * (len * 0.5f) + Vector3.up * 0.003f, dir, Vector3.up, Vector3.Cross(dir, Vector3.up), new Vector3(len, 0.004f, 0.07f), 0, 1f);
            }

            // Gilded sunburst reliefs behind the desk, behind the lounge, and over each elevator.
            foreach (var (za, zc) in new[] { (293.3f, 297.4f), (297.6f, 301.7f) })
            {
                FanPanelX(mm, x0 + 0.02f, za, zc, Y0 + 1.8f, Y0 + 6.2f, true);
                FanPanelX(mm, x1 - 0.02f, za, zc, Y0 + 1.8f, Y0 + 6.2f, false);
            }
            float doorTop = Y0 + L.DoorHeight;
            foreach (float dx in new[] { L.Center.x, L.Center.x + L.DecorativeCarOffset })
                FanPanelZ(mm, dx - 1f, dx + 1f, doorTop + 0.6f, Y0 + 4.15f, zb - 0.02f);

            // Dark marble pilasters with lantern sconces on the side walls.
            foreach (float pz in new[] { 290.2f, 305.2f })
            {
                Pilaster(mm, x0, pz, 1f, floorY, ceil - 0.45f);
                Pilaster(mm, x1, pz, -1f, floorY, ceil - 0.45f);
                StreetPieces.Sconce(mm, new Vector3(x0 + 0.22f, Y0 + 3.4f, pz), 90f);
                StreetPieces.Sconce(mm, new Vector3(x1 - 0.22f, Y0 + 3.4f, pz), -90f);
            }

            // Floral urns on lacquer plinths welcoming guests either side of the aisle.
            foreach (float ux in new[] { AisleMinX - 2f, AisleMaxX + 2f })
                FloralUrn(mm, new Vector3(ux, floorY, 291f), (int)ux);

            // Reception desk: brass kick, lanterns and an orchid on top.
            mm.BoxMinMax(Mat.Brass, new Vector3(404f, floorY, 296.96f), new Vector3(410f, Y0 + 0.12f, 297f), 1f);
            foreach (float lx in new[] { 404.5f, 409.5f })
                DecoPieces.Lantern(mm, new Vector3(lx, Y0 + 1.16f, 297.6f));
            Bouquet(mm, new Vector3(406.2f, Y0 + 1.16f, 297.7f), 0.5f, 7);

            // Lounge rug and floor lamps.
            DecoPieces.Rug(mm, new Rect(421f, 294.5f, 7.4f, 6f), floorY + 0.006f);
            foreach (float lz in new[] { 295.2f, 299.8f })
                DecoPieces.FloorLamp(mm, new Vector3(428.6f, floorY, lz));

            if (DecorBuilder.HolidayDecor)
            {
                var tree = new Vector3(403.4f, floorY, 304.6f);
                StreetPieces.HolidayTree(mm, tree, 1929);
                Col(tree + new Vector3(-0.8f, 0f, -0.8f), tree + new Vector3(0.8f, 0.6f, 0.8f));
            }
        }

        static void CeilingBeam(MatMesh mm, Vector3 min, Vector3 max)
        {
            mm.BoxMinMax(Mat.PaintCream, min, max, 2f);
            float d = 0.04f;
            if (max.x - min.x > max.z - min.z)
            {
                mm.BoxMinMax(Mat.Gold, new Vector3(min.x, min.y - d, min.z - 0.01f), new Vector3(max.x, min.y + 0.02f, min.z + 0.05f), 1f);
                mm.BoxMinMax(Mat.Gold, new Vector3(min.x, min.y - d, max.z - 0.05f), new Vector3(max.x, min.y + 0.02f, max.z + 0.01f), 1f);
            }
            else
            {
                mm.BoxMinMax(Mat.Gold, new Vector3(min.x - 0.01f, min.y - d, min.z), new Vector3(min.x + 0.05f, min.y + 0.02f, max.z), 1f);
                mm.BoxMinMax(Mat.Gold, new Vector3(max.x - 0.05f, min.y - d, min.z), new Vector3(max.x + 0.01f, min.y + 0.02f, max.z), 1f);
            }
        }

        /// <summary>DecoFan relief stretched once over a wall running along Z, framed in gold.</summary>
        static void FanPanelX(MatMesh mm, float x, float z0, float z1, float y0, float y1, bool facingPosX)
        {
            if (facingPosX) mm.Quad(Mat.DecoFan, new Vector3(x, y0, z1), new Vector3(x, y0, z0), new Vector3(x, y1, z0), new Vector3(x, y1, z1), Vector2.zero, Vector2.one);
            else mm.Quad(Mat.DecoFan, new Vector3(x, y0, z0), new Vector3(x, y0, z1), new Vector3(x, y1, z1), new Vector3(x, y1, z0), Vector2.zero, Vector2.one);
            float a = facingPosX ? x - 0.02f : x - 0.06f, b = a + 0.08f;
            mm.BoxMinMax(Mat.Gold, new Vector3(a, y0 - 0.1f, z0 - 0.1f), new Vector3(b, y0, z1 + 0.1f), 1f);
            mm.BoxMinMax(Mat.Gold, new Vector3(a, y1, z0 - 0.1f), new Vector3(b, y1 + 0.1f, z1 + 0.1f), 1f);
            mm.BoxMinMax(Mat.Gold, new Vector3(a, y0, z0 - 0.1f), new Vector3(b, y1, z0), 1f);
            mm.BoxMinMax(Mat.Gold, new Vector3(a, y0, z1), new Vector3(b, y1, z1 + 0.1f), 1f);
        }

        /// <summary>DecoFan relief on a wall running along X, seen from -Z, framed in gold.</summary>
        static void FanPanelZ(MatMesh mm, float x0, float x1, float y0, float y1, float z)
        {
            mm.Quad(Mat.DecoFan, new Vector3(x1, y0, z), new Vector3(x0, y0, z), new Vector3(x0, y1, z), new Vector3(x1, y1, z), Vector2.zero, Vector2.one);
            mm.BoxMinMax(Mat.Gold, new Vector3(x0 - 0.08f, y0 - 0.08f, z - 0.05f), new Vector3(x1 + 0.08f, y0, z + 0.02f), 1f);
            mm.BoxMinMax(Mat.Gold, new Vector3(x0 - 0.08f, y1, z - 0.05f), new Vector3(x1 + 0.08f, y1 + 0.08f, z + 0.02f), 1f);
            mm.BoxMinMax(Mat.Gold, new Vector3(x0 - 0.08f, y0, z - 0.05f), new Vector3(x0, y1, z + 0.02f), 1f);
            mm.BoxMinMax(Mat.Gold, new Vector3(x1, y0, z - 0.05f), new Vector3(x1 + 0.08f, y1, z + 0.02f), 1f);
        }

        static void Pilaster(MatMesh mm, float wallX, float z, float inward, float y0, float y1)
        {
            float a = wallX, b = wallX + inward * 0.22f;
            mm.BoxMinMax(Mat.MarbleDark, new Vector3(Mathf.Min(a, b), y0, z - 0.45f), new Vector3(Mathf.Max(a, b), y1, z + 0.45f), 2f);
            float g = wallX + inward * 0.27f;
            mm.BoxMinMax(Mat.Gold, new Vector3(Mathf.Min(a, g), y0, z - 0.5f), new Vector3(Mathf.Max(a, g), Y0 + 0.3f, z + 0.5f), 1f);
            mm.BoxMinMax(Mat.Gold, new Vector3(Mathf.Min(a, g), y1 - 0.35f, z - 0.5f), new Vector3(Mathf.Max(a, g), y1, z + 0.5f), 1f);
            Col(new Vector3(Mathf.Min(a, b), Y0, z - 0.45f), new Vector3(Mathf.Max(a, b), LobbyTop, z + 0.45f));
        }

        static readonly Mat[] Blooms = { Mat.SafetyWhite, Mat.PaintBlush, Mat.VelvetWine, Mat.SafetyWhite, Mat.Awning4 };

        static void Bouquet(MatMesh mm, Vector3 basePos, float size, int seed)
        {
            var rng = new System.Random(seed);
            mm[Mat.Brass].AddCylinder(basePos, size * 0.22f, size * 0.35f, 10, 0, 1f);
            var head = basePos + Vector3.up * (size * 0.75f);
            DecoPieces.Sphere(mm, Mat.Foliage, head, size * 0.42f, 4, 8);
            for (int i = 0; i < 24; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, up = (float)rng.NextDouble() * 0.9f;
                var dir = new Vector3(Mathf.Cos(a) * (1f - up * 0.6f), up, Mathf.Sin(a) * (1f - up * 0.6f)).normalized;
                DecoPieces.Sphere(mm, Blooms[i % Blooms.Length], head + dir * size * 0.42f, size * (0.1f + (float)rng.NextDouble() * 0.06f), 3, 6);
            }
        }

        static void FloralUrn(MatMesh mm, Vector3 pos, int seed)
        {
            mm.Box(Mat.Lacquer, pos + Vector3.up * 0.5f, new Vector3(0.8f, 1f, 0.8f), 1f);
            mm.Box(Mat.Gold, pos + Vector3.up * 1.02f, new Vector3(0.86f, 0.04f, 0.86f), 1f);
            mm.Box(Mat.Gold, pos + Vector3.up * 0.06f, new Vector3(0.86f, 0.12f, 0.86f), 1f);
            mm[Mat.Brass].AddCylinder(pos + Vector3.up * 1.04f, 0.12f, 0.12f, 10, 0, 1f);
            mm[Mat.Brass].AddCylinder(pos + Vector3.up * 1.16f, 0.3f, 0.3f, 14, 0, 1f);
            Bouquet(mm, pos + Vector3.up * 1.3f, 1f, seed);
            Col(pos + new Vector3(-0.43f, -pos.y + Y0, -0.43f), pos + new Vector3(0.43f, 1.2f, 0.43f));
        }

        // ---------------- forecourt ----------------

        static void BuildForecourt(Transform tower)
        {
            var root = new GameObject("Forecourt").transform;
            root.SetParent(tower, false);
            var mm = new MatMesh();
            float front = L.PodiumFront;

            // Limestone paving with a red carpet to the doors.
            Horizontal(mm, Mat.Limestone, ForecourtMinX, ForecourtMinZ, ForecourtMaxX, front, Y0 + 0.004f, true, 3f);
            Horizontal(mm, Mat.Awning1, 413.6f, ForecourtMinZ + 0.2f, 416.4f, front, Y0 + 0.012f, true, 2f);
            foreach (float ex in new[] { 413.6f, 416.4f })
                mm.BoxMinMax(Mat.Brass, new Vector3(ex - 0.03f, Y0, ForecourtMinZ + 0.2f), new Vector3(ex + 0.03f, Y0 + 0.02f, front), 1f);

            var water = new MatMesh();
            foreach (var pool in new[] { WestPool, EastPool }) BuildPool(mm, water, root, pool);
            var surface = water.CreateObject("PoolWater", root, $"{MeshFolder}/ForecourtWater.asset", castShadows: false);
            surface.AddComponent<TextureScroller>().tiling = MaterialLibrary.Get(Mat.FountainWater).GetTextureScale("_BaseMap");

            // Trees in marble planters along both sides, benches facing the pools.
            foreach (float tx in new[] { WestTreeX, EastTreeX })
            {
                foreach (float tz in ForecourtTreeZ)
                {
                    var p = new Vector3(tx, Y0, tz);
                    mm.Box(Mat.MarbleWhite, p + Vector3.up * 0.3f, new Vector3(1.4f, 0.6f, 1.4f), 1f);
                    mm.Box(Mat.Brass, p + Vector3.up * 0.61f, new Vector3(1.44f, 0.03f, 1.44f), 1f);
                    Horizontal(mm, Mat.Bark, tx - 0.62f, tz - 0.62f, tx + 0.62f, tz + 0.62f, Y0 + 0.58f, true, 1f);
                    Col(p + new Vector3(-0.7f, 0f, -0.7f), p + new Vector3(0.7f, 0.6f, 0.7f));
                    DecorBuilder.PlaceTree(root, p + Vector3.up * 0.58f, tz * 37f);
                }
                bool west = tx < L.Center.x;
                foreach (float bz in new[] { 273.75f, 278.25f })
                    DecorBuilder.PlaceBench(root, new Vector3(west ? 393.2f : 436.8f, Y0, bz), west ? 90f : -90f);
            }

            LivingWall(mm, ForecourtMinX, 1f);
            LivingWall(mm, ForecourtMaxX, -1f);

            foreach (var (lx, yaw) in new[] { (411.4f, 0f), (418.6f, 180f) })
            {
                var lamp = (GameObject)PrefabUtility.InstantiatePrefab(PropLibrary.Get(Prop.StreetLamp), root);
                lamp.transform.SetPositionAndRotation(new Vector3(lx, Y0, 266f), Quaternion.Euler(0f, yaw, 0f));
            }

            mm.CreateObject("ForecourtStatic", root, $"{MeshFolder}/ForecourtStatic.asset");
        }

        /// <summary>Reflecting pool: granite rim with marble coping, lit inner edge, a tiered fountain and arcing jets.</summary>
        static void BuildPool(MatMesh mm, MatMesh water, Transform root, Rect pool)
        {
            const float rim = 0.45f;
            float top = Y0 + PoolRimTop;
            mm.BoxMinMax(Mat.Curb, new Vector3(pool.xMin, Y0, pool.yMin), new Vector3(pool.xMax, top, pool.yMin + rim), 1.5f);
            mm.BoxMinMax(Mat.Curb, new Vector3(pool.xMin, Y0, pool.yMax - rim), new Vector3(pool.xMax, top, pool.yMax), 1.5f);
            mm.BoxMinMax(Mat.Curb, new Vector3(pool.xMin, Y0, pool.yMin + rim), new Vector3(pool.xMin + rim, top, pool.yMax - rim), 1.5f);
            mm.BoxMinMax(Mat.Curb, new Vector3(pool.xMax - rim, Y0, pool.yMin + rim), new Vector3(pool.xMax, top, pool.yMax - rim), 1.5f);
            const float lip = 0.05f;
            mm.BoxMinMax(Mat.MarbleWhite, new Vector3(pool.xMin - lip, top, pool.yMin - lip), new Vector3(pool.xMax + lip, top + 0.05f, pool.yMin + rim + lip), 1f);
            mm.BoxMinMax(Mat.MarbleWhite, new Vector3(pool.xMin - lip, top, pool.yMax - rim - lip), new Vector3(pool.xMax + lip, top + 0.05f, pool.yMax + lip), 1f);
            mm.BoxMinMax(Mat.MarbleWhite, new Vector3(pool.xMin - lip, top, pool.yMin + rim), new Vector3(pool.xMin + rim + lip, top + 0.05f, pool.yMax - rim), 1f);
            mm.BoxMinMax(Mat.MarbleWhite, new Vector3(pool.xMax - rim - lip, top, pool.yMin + rim), new Vector3(pool.xMax + lip, top + 0.05f, pool.yMax - rim), 1f);

            float ix0 = pool.xMin + rim, ix1 = pool.xMax - rim, iz0 = pool.yMin + rim, iz1 = pool.yMax - rim, wy = Y0 + PoolWater;
            water.Quad(Mat.FountainWater, new Vector3(ix0, wy, iz0), new Vector3(ix0, wy, iz1), new Vector3(ix1, wy, iz1), new Vector3(ix1, wy, iz0),
                Vector2.zero, new Vector2((ix1 - ix0) / 3f, (iz1 - iz0) / 3f));
            const float s = 0.04f;
            float ly0 = wy + 0.02f, ly1 = wy + 0.06f;
            mm.BoxMinMax(Mat.PoolLight, new Vector3(ix0, ly0, iz0), new Vector3(ix1, ly1, iz0 + s), 1f);
            mm.BoxMinMax(Mat.PoolLight, new Vector3(ix0, ly0, iz1 - s), new Vector3(ix1, ly1, iz1), 1f);
            mm.BoxMinMax(Mat.PoolLight, new Vector3(ix0, ly0, iz0), new Vector3(ix0 + s, ly1, iz1), 1f);
            mm.BoxMinMax(Mat.PoolLight, new Vector3(ix1 - s, ly0, iz0), new Vector3(ix1, ly1, iz1), 1f);

            Col(new Vector3(pool.xMin, Y0, pool.yMin), new Vector3(pool.xMax, top + 0.05f, pool.yMax));

            var centre = new Vector3(pool.center.x, Y0, pool.center.y);
            DecorBuilder.BuildFountain(root, centre);
            int n = 0;
            foreach (float jz in new[] { iz0 + 2.5f, pool.center.y, iz1 - 2.5f })
                foreach (float side in new[] { -1f, 1f })
                {
                    var from = new Vector3(side < 0 ? ix0 + 0.15f : ix1 - 0.15f, wy + 0.05f, jz);
                    var dir = new Vector3(-side * 0.62f, 0.78f, 0f);
                    mm[Mat.Brass].AddCylinder(from + Vector3.down * 0.05f, 0.06f, 0.08f, 8, 0, 1f);
                    DecorBuilder.ArcJet(root, $"Jet{n++}", from, dir);
                }
        }

        /// <summary>Planted green wall in a bronze trellis over a blank side wall, with a trough and night fairy lights.</summary>
        static void LivingWall(MatMesh mm, float wallX, float inward)
        {
            float z0 = ForecourtMinZ + 0.5f, z1 = L.PodiumFront - 0.5f, y0 = Y0 + 0.5f, y1 = Y0 + 6.5f;
            float x = wallX + inward * 0.12f;
            if (inward > 0) mm.Quad(Mat.Foliage, new Vector3(x, y0, z1), new Vector3(x, y0, z0), new Vector3(x, y1, z0), new Vector3(x, y1, z1), 2f);
            else mm.Quad(Mat.Foliage, new Vector3(x, y0, z0), new Vector3(x, y0, z1), new Vector3(x, y1, z1), new Vector3(x, y1, z0), 2f);

            float Off(float d) => wallX + inward * d;
            Vector3 Min(float d0, float d1, float y, float z) => new Vector3(Mathf.Min(Off(d0), Off(d1)), y, z);
            Vector3 Max(float d0, float d1, float y, float z) => new Vector3(Mathf.Max(Off(d0), Off(d1)), y, z);

            mm.BoxMinMax(Mat.Bronze, Min(0f, 0.7f, Y0, z0 - 0.1f), Max(0f, 0.7f, y0, z1 + 0.1f), 1f);
            mm.BoxMinMax(Mat.Bronze, Min(0f, 0.4f, y1, z0 - 0.1f), Max(0f, 0.4f, y1 + 0.15f, z1 + 0.1f), 1f);
            for (float z = z0; z <= z1 + 0.01f; z += 1.5f)
                mm.BoxMinMax(Mat.Bronze, Min(0.1f, 0.3f, y0, z - 0.04f), Max(0.1f, 0.3f, y1, z + 0.04f), 1f);
            for (float y = y0 + 1.5f; y < y1 - 0.1f; y += 1.5f)
                mm.BoxMinMax(Mat.Bronze, Min(0.1f, 0.3f, y - 0.03f, z0), Max(0.1f, 0.3f, y + 0.03f, z1), 1f);

            var rng = new System.Random(wallX > 400f ? 41 : 17);
            float R() => (float)rng.NextDouble();
            var leaves = new[] { Mat.FoliageLight, Mat.Foliage, Mat.FoliageLight, Mat.FoliageDark };
            for (int i = 0; i < 160; i++)
            {
                var c = new Vector3(Off(0.2f + R() * 0.15f), y0 + R() * (y1 - y0), z0 + R() * (z1 - z0));
                DecoPieces.Sphere(mm, leaves[i % leaves.Length], c, 0.25f + R() * 0.2f, 3, 6);
            }
            for (int i = 0; i < 40; i++)
            {
                var c = new Vector3(Off(0.42f + R() * 0.08f), y0 + 0.3f + R() * (y1 - y0 - 0.6f), z0 + R() * (z1 - z0));
                DecoPieces.Sphere(mm, Blooms[i % Blooms.Length], c, 0.07f + R() * 0.04f, 2, 5);
            }
            for (int i = 0; i < 26; i++)
                DecoPieces.Sphere(mm, Mat.FoliageLight, new Vector3(Off(0.45f), Y0 + 0.6f, z0 + (i + 0.5f) * (z1 - z0) / 26f), 0.3f, 3, 6);
            for (int i = 0; i < 70; i++)
                mm.Box(Mat.FairyLight, new Vector3(Off(0.5f + R() * 0.1f), y0 + R() * (y1 - y0), z0 + R() * (z1 - z0)), Vector3.one * 0.08f, 1f);
        }
    }
}
