using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Code-built street decor, each standing on <c>pos</c> turned by <c>yaw</c> with its front facing local +Z.
    /// Most pieces are built once at the origin and shared by every instance (see <see cref="DecorBuilder"/>).
    /// </summary>
    public static class StreetPieces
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
            public Vector3 D(Vector3 local) => turn * local;

            public void Box(MatMesh mm, Mat mat, float x, float y, float z, float sx, float sy, float sz) =>
                mm[mat].AddOrientedBox(P(x, y, z), turn * Vector3.right, Vector3.up, turn * Vector3.forward, new Vector3(sx, sy, sz), 0, 1f);

            /// <summary>Box centred at local (x, y, z) whose local X axis is tilted by <paramref name="roll"/> degrees about local Z.</summary>
            public void Tilted(MatMesh mm, Mat mat, Vector3 c, float roll, float pitch, Vector3 size)
            {
                var q = turn * Quaternion.Euler(pitch, 0f, roll);
                mm[mat].AddOrientedBox(P(c.x, c.y, c.z), q * Vector3.right, q * Vector3.up, q * Vector3.forward, size, 0, 1f);
            }
        }

        public const float TreeHeight = 5.6f;

        /// <summary>Street tree in a cast-iron pit grate: trunk, three-blob canopy and warm string lights (lit at night).</summary>
        public static void Tree(MatMesh mm, Vector3 pos, int seed)
        {
            var rng = new System.Random(seed);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            Grate(mm, pos);
            mm[Mat.Bark].AddCylinder(pos, 0.11f, 2.7f, 6, 0, 1f, 0.6f);
            var f = new Frame(pos, R(0f, 360f));
            f.Tilted(mm, Mat.Bark, new Vector3(0.25f, 2.7f, 0f), -40f, 0f, new Vector3(0.07f, 0.9f, 0.07f));
            f.Tilted(mm, Mat.Bark, new Vector3(-0.22f, 2.8f, 0.1f), 38f, 0f, new Vector3(0.07f, 0.8f, 0.07f));

            var blobs = new[]
            {
                (f.P(0f, R(3.9f, 4.3f), 0f), R(1.45f, 1.7f), Mat.Foliage),
                (f.P(R(0.6f, 0.9f), R(3.4f, 3.7f), R(-0.3f, 0.3f)), R(1.05f, 1.25f), Mat.FoliageDark),
                (f.P(R(-0.9f, -0.6f), R(3.5f, 3.9f), R(-0.4f, 0.4f)), R(1.1f, 1.3f), Mat.Foliage),
            };
            foreach (var (c, r, mat) in blobs) DecoPieces.Sphere(mm, mat, c, r, 4, 7);
            for (int i = 0; i < 48; i++)
            {
                var (c, r, _) = blobs[i % 3];
                float theta = R(0.3f, 2.0f), phi = R(0f, Mathf.PI * 2f);
                var dir = new Vector3(Mathf.Sin(theta) * Mathf.Cos(phi), Mathf.Cos(theta), Mathf.Sin(theta) * Mathf.Sin(phi));
                mm.Box(Mat.FairyLight, c + dir * (r * 1.0f), Vector3.one * 0.09f, 1f);
            }
        }

        /// <summary>The distant version of <see cref="Tree"/>: trunk, one canopy blob and a few large bulbs so lit
        /// avenues still sparkle from afar.</summary>
        public static void TreeFar(MatMesh mm, Vector3 pos)
        {
            mm.Box(Mat.Bark, pos + Vector3.up * 1.35f, new Vector3(0.2f, 2.7f, 0.2f), 1f);
            var c = pos + Vector3.up * 3.9f;
            DecoPieces.Sphere(mm, Mat.Foliage, c, 1.75f, 3, 5);
            for (int i = 0; i < 10; i++)
            {
                float theta = 0.5f + (i % 3) * 0.45f, phi = i * 2.4f;
                var dir = new Vector3(Mathf.Sin(theta) * Mathf.Cos(phi), Mathf.Cos(theta), Mathf.Sin(theta) * Mathf.Sin(phi));
                mm.Box(Mat.FairyLight, c + dir * 1.78f, Vector3.one * 0.2f, 1f);
            }
        }

        static void Grate(MatMesh mm, Vector3 pos)
        {
            const float h = 0.03f, half = 0.5f, rim = 0.06f;
            var y = pos + Vector3.up * (h * 0.5f);
            mm.Box(Mat.CastIron, y + new Vector3(0f, 0f, -half + rim * 0.5f), new Vector3(half * 2f, h, rim), 1f);
            mm.Box(Mat.CastIron, y + new Vector3(0f, 0f, half - rim * 0.5f), new Vector3(half * 2f, h, rim), 1f);
            mm.Box(Mat.CastIron, y + new Vector3(-half + rim * 0.5f, 0f, 0f), new Vector3(rim, h, half * 2f - rim * 2f), 1f);
            mm.Box(Mat.CastIron, y + new Vector3(half - rim * 0.5f, 0f, 0f), new Vector3(rim, h, half * 2f - rim * 2f), 1f);
            for (int i = 1; i < 6; i++)
                mm.Box(Mat.CastIron, y + new Vector3(-half + i * (half * 2f / 6f), -0.005f, 0f), new Vector3(0.025f, h * 0.7f, half * 2f - rim * 2f), 1f);
            mm.Box(Mat.Black, pos + Vector3.up * 0.005f, new Vector3(half * 2f - rim * 2f, 0.01f, half * 2f - rim * 2f), 1f);
        }

        /// <summary>Park bench 1.8 m long: cast-iron ends, wooden seat and back slats; sits facing +Z.</summary>
        public static void Bench(MatMesh mm, Vector3 pos, float yaw)
        {
            var f = new Frame(pos, yaw);
            foreach (float x in new[] { -0.82f, 0.82f })
            {
                f.Box(mm, Mat.CastIron, x, 0.22f, 0.18f, 0.05f, 0.44f, 0.05f);
                f.Box(mm, Mat.CastIron, x, 0.22f, -0.18f, 0.05f, 0.44f, 0.05f);
                f.Box(mm, Mat.CastIron, x, 0.44f, 0f, 0.06f, 0.04f, 0.5f);
                f.Tilted(mm, Mat.CastIron, new Vector3(x, 0.66f, -0.2f), 0f, -12f, new Vector3(0.05f, 0.5f, 0.05f));
                f.Box(mm, Mat.CastIron, x, 0.64f, 0.02f, 0.06f, 0.04f, 0.42f);
            }
            for (int i = 0; i < 4; i++) f.Box(mm, Mat.WaterTowerWood, 0f, 0.47f, 0.2f - i * 0.12f, 1.78f, 0.035f, 0.09f);
            for (int i = 0; i < 3; i++)
                f.Tilted(mm, Mat.WaterTowerWood, new Vector3(0f, 0.6f + i * 0.13f, -0.2f - 0.025f * i), 0f, -12f, new Vector3(1.78f, 0.09f, 0.03f));
        }

        /// <summary>Inverted-U bike rack spanning local X ±0.35 m.</summary>
        public static void BikeRack(MatMesh mm, Vector3 pos, float yaw)
        {
            var f = new Frame(pos, yaw);
            foreach (float x in new[] { -0.35f, 0.35f }) f.Box(mm, Mat.BrushedSteel, x, 0.4f, 0f, 0.05f, 0.8f, 0.05f);
            f.Box(mm, Mat.BrushedSteel, 0f, 0.8f, 0f, 0.75f, 0.05f, 0.05f);
        }

        /// <summary>Green newsstand 2.4 × 1.1 m, open counter and magazine racks on its front (+Z).</summary>
        public static void Newsstand(MatMesh mm, Vector3 pos, float yaw)
        {
            var f = new Frame(pos, yaw);
            f.Box(mm, Mat.KioskGreen, 0f, 0.5f, 0f, 2.4f, 1f, 1.1f);
            f.Box(mm, Mat.KioskGreen, 0f, 1.65f, -0.35f, 2.4f, 1.3f, 0.4f);
            foreach (float x in new[] { -1.16f, 1.16f }) f.Box(mm, Mat.KioskGreen, x, 1.65f, 0.1f, 0.08f, 1.3f, 0.9f);
            f.Box(mm, Mat.KioskGreen, 0f, 2.4f, 0.05f, 2.6f, 0.2f, 1.35f);
            f.Box(mm, Mat.Brass, 0f, 2.29f, 0.05f, 2.62f, 0.03f, 1.37f);
            f.Box(mm, Mat.WalnutPanel, 0f, 1.02f, 0.1f, 2.3f, 0.04f, 0.9f);
            f.Box(mm, Mat.WarmLight, 0f, 2.28f, 0.1f, 2f, 0.02f, 0.5f);
            var covers = new[] { Mat.Awning1, Mat.SafetyWhite, Mat.Awning2, Mat.Awning4, Mat.Awning0, Mat.SafetyWhite, Mat.Awning5 };
            int k = 0;
            for (int row = 0; row < 3; row++)
            for (float x = -1f; x <= 1.01f; x += 0.29f, k++)
                f.Tilted(mm, covers[k % covers.Length], new Vector3(x, 1.25f + row * 0.32f, -0.12f), 0f, -10f, new Vector3(0.22f, 0.28f, 0.02f));
            for (float x = -1f; x <= 1.01f; x += 0.4f, k++)
                f.Box(mm, covers[k % covers.Length], x, 0.6f, 0.56f, 0.3f, 0.36f, 0.02f);
        }

        /// <summary>Steel hot-dog cart with a striped umbrella (its edge 2.25 m up); the vendor side faces -Z.</summary>
        public static void HotDogCart(MatMesh mm, Vector3 pos, float yaw)
        {
            var f = new Frame(pos, yaw);
            f.Box(mm, Mat.BrushedSteel, 0f, 0.65f, 0f, 1.5f, 0.7f, 0.75f);
            f.Box(mm, Mat.Awning4, 0f, 0.62f, 0.38f, 1.4f, 0.4f, 0.01f);
            f.Box(mm, Mat.BrushedSteel, 0f, 1.04f, 0f, 1.56f, 0.06f, 0.8f);
            f.Box(mm, Mat.ClearGlass, 0.3f, 1.2f, 0f, 0.7f, 0.26f, 0.5f);
            foreach (float x in new[] { -0.55f, 0.55f })
            foreach (float z in new[] { -0.3f, 0.3f })
                f.Box(mm, Mat.Black, x, 0.18f, z, 0.32f, 0.32f, 0.08f);
            f.Box(mm, Mat.BrushedSteel, -0.9f, 0.9f, 0f, 0.3f, 0.03f, 0.03f);
            mm[Mat.BrushedSteel].AddCylinder(f.P(-0.5f, 1.07f, 0f), 0.025f, 1.25f, 6, 0, 1f);
            Umbrella(mm, f.P(-0.5f, 2.25f, 0f), 1.1f, 0.4f);
        }

        static void Umbrella(MatMesh mm, Vector3 rim, float radius, float rise)
        {
            const int n = 10;
            for (int i = 0; i < n; i++)
            {
                float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
                var p0 = rim + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * radius;
                var p1 = rim + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * radius;
                var top = rim + Vector3.up * rise;
                var mat = i % 2 == 0 ? Mat.Awning4 : Mat.SafetyWhite;
                Facing(mm, mat, p0, p1, top, top, Vector3.up);
                Facing(mm, mat, p0, p1, top, top, Vector3.down);
            }
        }

        /// <summary>Marble bistro table with a cast-iron chair either side along local X.</summary>
        public static void CafeTable(MatMesh mm, Vector3 pos, float yaw)
        {
            var f = new Frame(pos, yaw);
            Disc(mm, Mat.Brass, pos + Vector3.up * 0.01f, 0.2f, 10, 0.02f);
            mm[Mat.Brass].AddCylinder(pos, 0.03f, 0.72f, 6, 0, 1f);
            Disc(mm, Mat.MarbleWhite, pos + Vector3.up * 0.72f, 0.3f, 12, 0.03f);
            foreach (float s in new[] { -1f, 1f })
            {
                var seat = f.P(s * 0.45f, 0f, 0f);
                Disc(mm, Mat.CastIron, seat + Vector3.up * 0.44f, 0.19f, 10, 0.03f);
                foreach (var (dx, dz) in new[] { (-0.12f, -0.12f), (0.12f, -0.12f), (-0.12f, 0.12f), (0.12f, 0.12f) })
                    f.Box(mm, Mat.CastIron, s * 0.45f + dx, 0.22f, dz, 0.025f, 0.44f, 0.025f);
                f.Box(mm, Mat.CastIron, s * 0.62f, 0.68f, 0f, 0.025f, 0.46f, 0.3f);
                f.Box(mm, Mat.CastIron, s * 0.62f, 0.9f, 0f, 0.03f, 0.03f, 0.34f);
            }
        }

        /// <summary>Wall sconce: brass bracket off the wall (the wall is behind, the piece faces +Z) and a glowing lantern.</summary>
        public static void Sconce(MatMesh mm, Vector3 pos, float yaw)
        {
            var f = new Frame(pos, yaw);
            f.Box(mm, Mat.Brass, 0f, 0f, 0.02f, 0.12f, 0.22f, 0.04f);
            f.Box(mm, Mat.Brass, 0f, 0.05f, 0.15f, 0.03f, 0.03f, 0.26f);
            DecoPieces.Lantern(mm, f.P(0f, -0.28f, 0.27f));
        }

        /// <summary>Evergreen wreath 0.75 m across in the wall plane (facing +Z) with a red bow and a few lights.</summary>
        public static void Wreath(MatMesh mm, Vector3 pos, float yaw, float radius = 0.3f)
        {
            var f = new Frame(pos, yaw);
            const int n = 12;
            for (int i = 0; i < n; i++)
            {
                float a = (i + 0.5f) * 360f / n;
                float rad = a * Mathf.Deg2Rad;
                var c = new Vector3(Mathf.Cos(rad) * radius, Mathf.Sin(rad) * radius, 0.05f);
                f.Tilted(mm, i % 2 == 0 ? Mat.Conifer : Mat.Boxwood, c, a + 90f, 0f, new Vector3(radius * 0.62f, 0.13f, 0.09f));
                if (i % 3 == 0) f.Box(mm, Mat.FairyLight, c.x * 1.1f, c.y * 1.1f, 0.1f, 0.04f, 0.04f, 0.04f);
            }
            f.Box(mm, Mat.Awning1, 0f, -radius, 0.12f, 0.1f, 0.1f, 0.06f);
            f.Tilted(mm, Mat.Awning1, new Vector3(-0.1f, -radius, 0.11f), 25f, 0f, new Vector3(0.16f, 0.08f, 0.03f));
            f.Tilted(mm, Mat.Awning1, new Vector3(0.1f, -radius, 0.11f), -25f, 0f, new Vector3(0.16f, 0.08f, 0.03f));
            f.Tilted(mm, Mat.Awning1, new Vector3(-0.06f, -radius - 0.15f, 0.11f), 10f, 0f, new Vector3(0.04f, 0.22f, 0.02f));
            f.Tilted(mm, Mat.Awning1, new Vector3(0.06f, -radius - 0.15f, 0.11f), -10f, 0f, new Vector3(0.04f, 0.22f, 0.02f));
        }

        /// <summary>Evergreen garland swagged along local X over <paramref name="length"/>, hung from height 0 with lights.</summary>
        public static void Garland(MatMesh mm, Vector3 pos, float yaw, float length, int swags)
        {
            var f = new Frame(pos, yaw);
            float span = length / swags;
            const int steps = 8;
            for (int s = 0; s < swags; s++)
            for (int i = 0; i < steps; i++)
            {
                float t0 = (float)i / steps, t1 = (float)(i + 1) / steps;
                float x0 = -length * 0.5f + span * (s + t0), x1 = -length * 0.5f + span * (s + t1);
                float y0 = -0.4f * 4f * t0 * (1f - t0), y1 = -0.4f * 4f * t1 * (1f - t1);
                var mid = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, 0.08f);
                float len = Mathf.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0));
                float roll = Mathf.Atan2(y1 - y0, x1 - x0) * Mathf.Rad2Deg;
                f.Tilted(mm, i % 2 == 0 ? Mat.Conifer : Mat.Boxwood, mid, roll, 0f, new Vector3(len + 0.04f, 0.16f, 0.14f));
                f.Box(mm, Mat.FairyLight, mid.x, mid.y - 0.09f, 0.16f, 0.05f, 0.05f, 0.05f);
            }
            for (int s = 0; s <= swags; s++) Wreath(mm, f.P(-length * 0.5f + span * s, -0.12f, 0.12f), yaw, 0.16f);
        }

        public const float FountainRadius = 2.6f, FountainWaterY = 0.4f, BowlY = 1.15f, TopBowlY = 2.0f;

        /// <summary>Three-tier granite and marble fountain with a lit rim. Water surfaces are built separately by
        /// <see cref="FountainWater"/> so they can scroll.</summary>
        public static void Fountain(MatMesh mm, Vector3 pos)
        {
            const int n = 16;
            float outer = FountainRadius, inner = FountainRadius - 0.3f;
            Ring(mm, Mat.Curb, pos, outer, 0f, 0.5f, n, true);
            Ring(mm, Mat.Curb, pos, inner, 0.2f, 0.5f, n, false);
            Annulus(mm, Mat.MarbleWhite, pos + Vector3.up * 0.5f, inner, outer + 0.05f, n);
            Ring(mm, Mat.PoolLight, pos, inner - 0.01f, FountainWaterY + 0.02f, FountainWaterY + 0.06f, n, false);
            // Middle tier: column, bowl and its lit underside.
            mm[Mat.MarbleWhite].AddCylinder(pos, 0.35f, BowlY - 0.15f, 10, 0, 1f);
            Ring(mm, Mat.MarbleWhite, pos, 1.25f, BowlY - 0.15f, BowlY + 0.05f, n, true);
            Disc(mm, Mat.MarbleWhite, pos + Vector3.up * (BowlY - 0.15f), 1.25f, n, 0f, down: true);
            Annulus(mm, Mat.Brass, pos + Vector3.up * (BowlY + 0.05f), 1.12f, 1.28f, n);
            Ring(mm, Mat.PoolLight, pos, 0.5f, BowlY - 0.35f, BowlY - 0.3f, 10, true);
            // Top tier and finial.
            mm[Mat.MarbleWhite].AddCylinder(pos + Vector3.up * BowlY, 0.18f, TopBowlY - BowlY - 0.1f, 8, 0, 1f);
            Ring(mm, Mat.MarbleWhite, pos, 0.62f, TopBowlY - 0.1f, TopBowlY + 0.04f, 12, true);
            Disc(mm, Mat.MarbleWhite, pos + Vector3.up * (TopBowlY - 0.1f), 0.62f, 12, 0f, down: true);
            Annulus(mm, Mat.Brass, pos + Vector3.up * (TopBowlY + 0.04f), 0.52f, 0.64f, 12);
            mm[Mat.Brass].AddCylinder(pos + Vector3.up * TopBowlY, 0.08f, 0.25f, 8, 0, 1f, 0.2f);
        }

        public static void FountainWater(MatMesh mm, Vector3 pos)
        {
            Disc(mm, Mat.FountainWater, pos + Vector3.up * FountainWaterY, FountainRadius - 0.3f, 16, 0f);
            Disc(mm, Mat.FountainWater, pos + Vector3.up * (BowlY + 0.02f), 1.13f, 16, 0f);
            Disc(mm, Mat.FountainWater, pos + Vector3.up * (TopBowlY + 0.01f), 0.53f, 12, 0f);
        }

        /// <summary>Five-metre lit Christmas tree in a marble planter with wrapped gifts and a gold star.</summary>
        public static void HolidayTree(MatMesh mm, Vector3 pos, int seed)
        {
            var rng = new System.Random(seed);
            mm.Box(Mat.MarbleWhite, pos + Vector3.up * 0.3f, new Vector3(1.6f, 0.6f, 1.6f), 1f);
            mm.Box(Mat.Brass, pos + Vector3.up * 0.61f, new Vector3(1.64f, 0.03f, 1.64f), 1f);
            mm[Mat.Bark].AddCylinder(pos + Vector3.up * 0.6f, 0.14f, 0.8f, 6, 0, 1f);
            var tiers = new[] { (1.3f, 1.55f, 1.6f), (2.2f, 1.25f, 1.5f), (3.1f, 0.95f, 1.35f), (3.9f, 0.62f, 1.25f) };
            foreach (var (y, r, h) in tiers)
            {
                mm[Mat.Conifer].AddCylinder(pos + Vector3.up * y, r, 0.02f, 12, 0, 1f, h);
                Disc(mm, Mat.Conifer, pos + Vector3.up * y, r, 12, 0f, down: true);
            }
            for (int i = 0; i < 70; i++)
            {
                float t = i / 70f, y = 1.4f + t * 3.5f;
                float r = Mathf.Lerp(1.45f, 0.15f, t) * 0.98f, a = i * 2.4f;
                mm.Box(Mat.FairyLight, pos + new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), Vector3.one * 0.07f, 1f);
            }
            var star = pos + Vector3.up * 5.3f;
            mm[Mat.Gold].AddOrientedBox(star, Vector3.right, Vector3.up, Vector3.forward, new Vector3(0.3f, 0.3f, 0.08f), 0, 1f);
            mm[Mat.Gold].AddOrientedBox(star, new Vector3(1f, 1f, 0f).normalized, new Vector3(-1f, 1f, 0f).normalized, Vector3.forward, new Vector3(0.3f, 0.3f, 0.08f), 0, 1f);
            mm.Box(Mat.FairyLight, star, Vector3.one * 0.12f, 1f);
            var wraps = new[] { Mat.Awning1, Mat.Awning2, Mat.Gold, Mat.Awning0, Mat.SafetyWhite };
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.05f + (float)rng.NextDouble() * 0.3f, s = 0.25f + (float)rng.NextDouble() * 0.2f;
                var c = pos + new Vector3(Mathf.Cos(a) * 1.15f, s * 0.5f, Mathf.Sin(a) * 1.15f);
                mm.Box(wraps[i % wraps.Length], c, new Vector3(s, s, s), 1f);
                mm.Box(Mat.Gold, c + Vector3.up * (s * 0.5f), new Vector3(s + 0.01f, 0.02f, 0.04f), 1f);
            }
        }

        /// <summary>Granite paving over a rect (in the piece's local frame) with a marble border and a ring round the fountain.</summary>
        public static void PlazaPaving(MatMesh mm, Vector2 center, float yaw, Vector2 half, Vector2? fountain)
        {
            var f = new Frame(new Vector3(center.x, HeroLayout.SidewalkTop + 0.01f, center.y), yaw);
            Vector3 P(float x, float z) => f.P(x, 0f, z);
            void Slab(Mat mat, float x0, float z0, float x1, float z1, float lift, float uv)
            {
                var a = P(x0, z0) + Vector3.up * lift; var b = P(x0, z1) + Vector3.up * lift;
                var c = P(x1, z1) + Vector3.up * lift; var d = P(x1, z0) + Vector3.up * lift;
                Facing(mm, mat, a, b, c, d, Vector3.up, uv);
            }
            Slab(Mat.Sidewalk, -half.x, -half.y, half.x, half.y, 0f, 3f);
            const float inset = 1f, band = 0.5f;
            Slab(Mat.MarbleWhite, -half.x + inset, -half.y + inset, half.x - inset, -half.y + inset + band, 0.003f, 1f);
            Slab(Mat.MarbleWhite, -half.x + inset, half.y - inset - band, half.x - inset, half.y - inset, 0.003f, 1f);
            Slab(Mat.MarbleWhite, -half.x + inset, -half.y + inset, -half.x + inset + band, half.y - inset, 0.003f, 1f);
            Slab(Mat.MarbleWhite, half.x - inset - band, -half.y + inset, half.x - inset, half.y - inset, 0.003f, 1f);
            if (fountain.HasValue)
                Annulus(mm, Mat.MarbleWhite, new Vector3(fountain.Value.x, HeroLayout.SidewalkTop + 0.015f, fountain.Value.y), FountainRadius + 0.6f, FountainRadius + 1.2f, 24);
        }

        // ---------------- helpers ----------------

        /// <summary>Vertical cylinder wall from y0 to y1 at <paramref name="radius"/>, facing out or in.</summary>
        internal static void Ring(MatMesh mm, Mat mat, Vector3 c, float radius, float y0, float y1, int n, bool outward)
        {
            for (int i = 0; i < n; i++)
            {
                float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
                var d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)); var d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                var p0 = c + d0 * radius; var p1 = c + d1 * radius;
                var n0 = (d0 + d1) * (outward ? 1f : -1f);
                Facing(mm, mat, p0 + Vector3.up * y0, p1 + Vector3.up * y0, p1 + Vector3.up * y1, p0 + Vector3.up * y1, n0);
            }
        }

        internal static void Annulus(MatMesh mm, Mat mat, Vector3 c, float r0, float r1, int n)
        {
            for (int i = 0; i < n; i++)
            {
                float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
                var d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)); var d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                Facing(mm, mat, c + d0 * r0, c + d1 * r0, c + d1 * r1, c + d0 * r1, Vector3.up);
            }
        }

        /// <summary>Flat disc (or a thin puck when <paramref name="thickness"/> &gt; 0) centred on <paramref name="c"/>.</summary>
        internal static void Disc(MatMesh mm, Mat mat, Vector3 c, float radius, int n, float thickness, bool down = false)
        {
            var top = c + Vector3.up * thickness;
            for (int i = 0; i < n; i++)
            {
                float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
                var d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * radius; var d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * radius;
                Facing(mm, mat, top, top + d1, top + d0, top, down ? Vector3.down : Vector3.up);
            }
            if (thickness > 0f) Ring(mm, mat, c, radius, 0f, thickness, n, true);
        }

        static void Facing(MatMesh mm, Mat mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, float uv = 1f)
        {
            var n = Vector3.Cross(b - a, d - a);
            if (n.sqrMagnitude < 1e-12f) n = Vector3.Cross(c - a, d - b);
            if (Vector3.Dot(n, outward) < 0f) mm.Quad(mat, d, c, b, a, uv);
            else mm.Quad(mat, a, b, c, d, uv);
        }
    }
}
