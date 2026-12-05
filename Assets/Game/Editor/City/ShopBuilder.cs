using NycGame.World;
using UnityEditor;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Furnished interior behind an enterable shopfront. Local frame: u along the face (s direction), y up from
    /// the sidewalk, w inward from the facade plane; the door is at u = 0.
    /// </summary>
    public static class ShopBuilder
    {
        public const float FrontRecess = 0.15f, CeilingDrop = 0.5f, GlassTopBelowRoof = 1.1f;
        const int MaxTriangles = 30000;

        /// <summary>Cell in <see cref="InteriorAtlas.SignNames"/> naming the shop.</summary>
        public static int SignFor(ShopType t)
        {
            switch (t)
            {
                case ShopType.Bodega: return 0;
                case ShopType.Pizza: return 1;
                case ShopType.Pharmacy: return 2;
                case ShopType.Coffee: return 3;
                case ShopType.Flowers: return 9;
                case ShopType.Bakery: return 10;
                case ShopType.Boutique: return 11;
                default: return 7; // the bar sells the wine, so its sign says WINE & LIQUOR
            }
        }

        public static ShopAmbience AmbienceFor(ShopType t)
        {
            switch (t)
            {
                case ShopType.Bodega: return ShopAmbience.Fridge;
                case ShopType.Coffee: case ShopType.Pizza: case ShopType.Bakery: return ShopAmbience.Cafe;
                case ShopType.Boutique: case ShopType.Bar: return ShopAmbience.Music;
                default: return ShopAmbience.Hum;
            }
        }

        class Ctx
        {
            public MatMesh mm;
            public Transform shell;
            public Vector3 origin, r, n, center;
            public Vector3 L(float u, float y, float w) => origin + r * u + Vector3.up * y - n * w - center;
            public Vector3 Size(float su, float sy, float sw) =>
                new Vector3(Mathf.Abs(r.x) * su + Mathf.Abs(n.x) * sw, sy, Mathf.Abs(r.z) * su + Mathf.Abs(n.z) * sw);

            public void Box(Mat mat, float u0, float u1, float y0, float y1, float w0, float w1, bool solid = false, float uv = 1f)
            {
                var c = L((u0 + u1) * 0.5f, (y0 + y1) * 0.5f, (w0 + w1) * 0.5f);
                var size = Size(u1 - u0, y1 - y0, w1 - w0);
                mm.Box(mat, c, size, uv);
                if (!solid) return;
                var box = shell.gameObject.AddComponent<BoxCollider>();
                box.center = c;
                box.size = size;
            }

            public void Cylinder(Mat mat, float u, float y, float w, float radius, float height, int segments = 10, float cone = 0f) =>
                mm[mat].AddCylinder(L(u, y, w), radius, height, segments, 0, 1f, cone);

            /// <summary>Quad flipped as needed to face <paramref name="normal"/>.</summary>
            public void Face(Mat mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, float uv)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, d - a), normal) < 0f) (b, d) = (d, b);
                mm.Quad(mat, a, b, c, d, uv);
            }
        }

        public static GameObject Build(ShopSite site, float floorY, float height, GameObject clerkPrefab, Transform parent)
        {
            var n = new Vector3(site.outward.x, 0f, site.outward.y).normalized;
            var r = new Vector3(n.z, 0f, -n.x);
            float hw = (site.s1 - site.s0) * 0.5f, depth = site.depth, ceiling = height - CeilingDrop, glassTop = height - GlassTopBelowRoof;
            var origin = new Vector3(site.door.x, floorY, site.door.y);
            var center = origin - n * (depth * 0.5f);

            var root = new GameObject($"Shop_{site.type}");
            root.transform.SetParent(parent, false);
            root.transform.position = center;
            var interior = new GameObject("Interior");
            interior.transform.SetParent(root.transform, false);
            var shell = new GameObject("Shell");
            shell.transform.SetParent(root.transform, false);
            shell.isStatic = true;
            var door = new GameObject("Door");
            door.transform.SetParent(root.transform, false);
            door.transform.SetPositionAndRotation(origin, Quaternion.LookRotation(n));

            var x = new Ctx { mm = new MatMesh(), shell = shell.transform, origin = origin, r = r, n = n, center = center };
            Shell(x, site.type, hw, depth, height, ceiling, glassTop);
            Furnish(x, site.type, hw, depth, ceiling, out var clerkSpot);
            for (int i = 0; i < 3; i++)
            {
                float w = depth * (0.25f + 0.25f * i);
                x.Box(Mat.WarmLight, -0.35f, 0.35f, ceiling - 0.06f, ceiling, w - 0.35f, w + 0.35f);
            }

            var go = x.mm.CreateObject("Mesh", interior.transform, $"{CityBuilder.MeshFolder}/Shop_{site.buildingId}.asset");
            go.isStatic = false;
            int tris = go.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3;
            if (tris > MaxTriangles) Debug.LogError($"[NYC] Shop {site.type} has {tris} triangles (max {MaxTriangles})");

            var lightGo = new GameObject("ShopLight");
            lightGo.transform.SetParent(interior.transform, false);
            lightGo.transform.localPosition = x.L(0f, ceiling - 1.1f, depth * 0.5f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 12f;
            light.intensity = 9f;
            light.color = new Color(1f, 0.9f, 0.78f);
            light.shadows = LightShadows.None;

            if (clerkPrefab != null)
            {
                var clerk = (GameObject)PrefabUtility.InstantiatePrefab(clerkPrefab, interior.transform);
                clerk.transform.position = center + x.L(clerkSpot.x, 0f, clerkSpot.y);
                clerk.transform.rotation = Quaternion.LookRotation(r);
                clerk.AddComponent<ShopClerk>();
            }
            AddGiftCounter(site.type, center, x, interior.transform, hw, depth);

            var zoneGo = new GameObject("Zone");
            zoneGo.transform.SetParent(shell.transform, false);
            zoneGo.layer = LayerMask.NameToLayer("Ignore Raycast");
            var trigger = zoneGo.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = x.L(0f, ceiling * 0.5f, (FrontRecess + depth) * 0.5f + 0.3f);
            trigger.size = x.Size(hw * 2f - 0.2f, ceiling, depth - FrontRecess - 0.6f);
            var zone = zoneGo.AddComponent<AreaZone>();
            zone.area = Area.Shop;
            zone.priority = 2;
            zone.ambience = AmbienceFor(site.type);
            return root;
        }

        /// <summary>The florist, the pizzeria and the bar each sell one gift: it sits on the counter in front
        /// of the clerk, with a trigger on the customer side so E picks it up.</summary>
        static void AddGiftCounter(ShopType type, Vector3 center, Ctx x, Transform interior, float hw, float depth)
        {
            NycGame.Story.Gift gift;
            switch (type)
            {
                case ShopType.Flowers: gift = NycGame.Story.Gift.Flowers; break;
                case ShopType.Pizza: gift = NycGame.Story.Gift.Pizza; break;
                case ShopType.Bar: gift = NycGame.Story.Gift.Wine; break;
                default: return;
            }
            // Same counter geometry as Furnish.
            float cu = -hw + 1.5f, w0 = 2.4f, w1 = Mathf.Min(depth - 2f, 6f), wItem = (w0 + w1) * 0.5f - 0.4f;

            var counter = new GameObject("GiftCounter");
            counter.transform.SetParent(interior, false);
            counter.layer = LayerMask.NameToLayer("Ignore Raycast");
            counter.transform.position = center + x.L(cu + 0.9f, 1.0f, wItem);
            var trigger = counter.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = x.Size(1.4f, 2f, 1.8f);

            var item = (GameObject)PrefabUtility.InstantiatePrefab(GiftPropBuilder.Load(gift), interior);
            item.name = $"Gift_{gift}";
            item.transform.SetPositionAndRotation(center + x.L(cu - 0.05f, 1.05f, wItem), Quaternion.LookRotation(-x.r));
            var gc = counter.AddComponent<NycGame.Story.GiftCounter>();
            gc.gift = gift;
            gc.item = item.transform;
        }

        static (Mat floor, Mat wall) Finishes(ShopType t)
        {
            switch (t)
            {
                case ShopType.Bodega: return (Mat.Marble, Mat.SafetyWhite);
                case ShopType.Coffee: return (Mat.Parquet, Mat.Parquet);
                case ShopType.Pizza: return (Mat.MarbleDark, Mat.SafetyWhite);
                case ShopType.Pharmacy: return (Mat.Marble, Mat.SafetyWhite);
                case ShopType.Boutique: return (Mat.Parquet, Mat.SafetyWhite);
                case ShopType.Bar: return (Mat.Parquet, Mat.DarkTrim);
                case ShopType.Bakery: return (Mat.Marble, Mat.SafetyWhite);
                default: return (Mat.Sidewalk, Mat.SafetyWhite);
            }
        }

        static void Shell(Ctx x, ShopType type, float hw, float depth, float height, float ceiling, float glassTop)
        {
            var (floor, wall) = Finishes(type);
            float f = FrontRecess;
            const float floorY = 0.02f;
            x.Face(floor, x.L(-hw, floorY, f), x.L(hw, floorY, f), x.L(hw, floorY, depth), x.L(-hw, floorY, depth), Vector3.up, 2f);
            x.Face(Mat.SafetyWhite, x.L(-hw, ceiling, f), x.L(hw, ceiling, f), x.L(hw, ceiling, depth), x.L(-hw, ceiling, depth), Vector3.down, 2f);
            x.Face(wall, x.L(-hw, 0, f), x.L(-hw, 0, depth), x.L(-hw, ceiling, depth), x.L(-hw, ceiling, f), x.r, 2f);
            x.Face(wall, x.L(hw, 0, f), x.L(hw, 0, depth), x.L(hw, ceiling, depth), x.L(hw, ceiling, f), -x.r, 2f);
            x.Face(wall, x.L(-hw, 0, depth), x.L(hw, 0, depth), x.L(hw, ceiling, depth), x.L(-hw, ceiling, depth), x.n, 2f);
            x.Face(wall, x.L(-hw, glassTop, f), x.L(hw, glassTop, f), x.L(hw, ceiling, f), x.L(-hw, ceiling, f), -x.n, 2f);
            float d = FacadeBuilder.DoorGap * 0.5f;
            x.Face(Mat.DarkTrim, x.L(-hw, 0, f), x.L(-d, 0, f), x.L(-d, 0.5f, f), x.L(-hw, 0.5f, f), -x.n, 1f);
            x.Face(Mat.DarkTrim, x.L(d, 0, f), x.L(hw, 0, f), x.L(hw, 0.5f, f), x.L(d, 0.5f, f), -x.n, 1f);
            // Skirting along the three walls.
            x.Box(Mat.DarkTrim, -hw, -hw + 0.03f, 0f, 0.12f, f, depth);
            x.Box(Mat.DarkTrim, hw - 0.03f, hw, 0f, 0.12f, f, depth);
            x.Box(Mat.DarkTrim, -hw, hw, 0f, 0.12f, depth - 0.03f, depth);
        }

        /// <summary>Counter along the left wall (clerk behind it) plus per-type furniture.</summary>
        static void Furnish(Ctx x, ShopType type, float hw, float depth, float ceiling, out Vector2 clerkSpot)
        {
            float cu = -hw + 1.5f, w0 = 2.4f, w1 = Mathf.Min(depth - 2f, 6f);
            Mat body = type == ShopType.Bar ? Mat.DarkTrim : type == ShopType.Pharmacy ? Mat.SafetyWhite : Mat.Parquet;
            Mat top = type == ShopType.Bar || type == ShopType.Coffee ? Mat.MarbleDark : Mat.Marble;
            x.Box(body, cu - 0.35f, cu + 0.35f, 0f, 1.0f, w0, w1, solid: true);
            x.Box(top, cu - 0.42f, cu + 0.42f, 1.0f, 1.05f, w0 - 0.05f, w1 + 0.05f);
            x.Box(Mat.Black, cu - 0.2f, cu + 0.2f, 1.05f, 1.35f, w0 + 0.4f, w0 + 0.8f);
            clerkSpot = new Vector2(-hw + 0.65f, (w0 + w1) * 0.5f);
            float right = hw - 0.3f;

            switch (type)
            {
                case ShopType.Bodega:
                    for (float w = 2.2f; w < depth - 1.6f; w += 2.3f) Shelf(x, right - 0.25f, right + 0.25f, w, w + 2.1f, 1.9f, Mat.Steel);
                    Shelf(x, 0.2f, 1.0f, 2.8f, depth - 2.4f, 1.4f, Mat.Steel);
                    for (int i = 0; i < 2; i++)
                    {
                        float u = 0.4f + i * 1.3f;
                        x.Box(Mat.BrushedSteel, u - 0.6f, u + 0.6f, 0f, 2.1f, depth - 0.75f, depth - 0.05f, solid: true);
                        x.Box(Mat.LampGlow, u - 0.5f, u + 0.5f, 0.15f, 1.95f, depth - 0.77f, depth - 0.75f);
                    }
                    break;
                case ShopType.Coffee:
                    x.Box(Mat.BrushedSteel, cu - 0.3f, cu + 0.3f, 1.05f, 1.5f, w1 - 1.2f, w1 - 0.4f);
                    for (int i = 0; i < 3; i++) Table(x, hw - 1.4f, 2.6f + i * 2.2f, Mat.Marble, chairs: true);
                    x.Box(Mat.Black, -1.2f, 1.2f, ceiling - 1.5f, ceiling - 0.5f, depth - 0.06f, depth - 0.02f);
                    x.Box(Mat.SafetyWhite, -1.0f, 1.0f, ceiling - 1.3f, ceiling - 1.25f, depth - 0.07f, depth - 0.06f);
                    x.Box(Mat.SafetyWhite, -1.0f, 0.4f, ceiling - 1.0f, ceiling - 0.95f, depth - 0.07f, depth - 0.06f);
                    break;
                case ShopType.Pizza:
                    x.Box(Mat.MarbleDark, -0.9f, 0.9f, 0f, 1.7f, depth - 1.3f, depth - 0.05f, solid: true);
                    x.Box(Mat.WarmLight, -0.4f, 0.4f, 0.8f, 1.15f, depth - 1.32f, depth - 1.3f);
                    x.Box(Mat.ClearGlass, cu - 0.3f, cu + 0.3f, 1.05f, 1.45f, w0 + 1.2f, w1 - 0.3f);
                    for (int i = 0; i < 2; i++) Table(x, hw - 1.4f, 2.8f + i * 2.4f, Mat.SafetyWhite, chairs: true);
                    break;
                case ShopType.Pharmacy:
                    for (int i = 0; i < 3; i++)
                    {
                        float u = -0.4f + i * (hw - 0.2f) / 1.5f;
                        if (u + 0.4f > right) break;
                        Shelf(x, u - 0.35f, u + 0.35f, 2.6f, depth - 1.8f, 1.6f, Mat.SafetyWhite);
                    }
                    x.Box(Mat.SafetyWhite, -hw + 0.3f, hw - 0.3f, 0f, 2.0f, depth - 0.5f, depth - 0.05f, solid: true);
                    break;
                case ShopType.Boutique:
                    for (int i = 0; i < 2; i++) Rack(x, 0.2f + i * 1.9f, 3.0f, 3.0f + 1.8f);
                    x.Box(Mat.BrushedSteel, right - 0.04f, right + 0.25f, 0.3f, 2.2f, depth - 3f, depth - 2.2f);
                    x.Box(Mat.Leather, 0.6f, 2.0f, 0f, 0.45f, depth - 1.6f, depth - 1.1f, solid: true);
                    break;
                case ShopType.Bar:
                    x.Box(Mat.WarmLight, -hw + 0.02f, -hw + 0.05f, 1.2f, 2.6f, w0, w1);
                    for (int s = 0; s < 3; s++)
                    {
                        float y = 1.3f + s * 0.45f;
                        x.Box(Mat.Parquet, -hw + 0.05f, -hw + 0.3f, y, y + 0.03f, w0, w1);
                        for (float w = w0 + 0.2f; w < w1 - 0.1f; w += 0.32f)
                            x.Cylinder((Mat)((int)Mat.Awning0 + (int)(w * 3 + s) % 6), -hw + 0.17f, y + 0.03f, w, 0.05f, 0.28f, 6, 0.08f);
                    }
                    for (int i = 0; i < 6; i++)
                    {
                        float w = w0 + 0.3f + i * (w1 - w0 - 0.6f) / 5f;
                        x.Cylinder(Mat.BrushedSteel, cu + 0.75f, 0f, w, 0.04f, 0.72f, 6);
                        x.Cylinder(Mat.Leather, cu + 0.75f, 0.72f, w, 0.2f, 0.06f, 10);
                    }
                    for (int i = 0; i < 2; i++) Table(x, hw - 1.3f, 3f + i * 2.6f, Mat.Parquet, chairs: false);
                    break;
                case ShopType.Bakery:
                    for (int i = 0; i < 2; i++)
                    {
                        float w = 2.8f + i * 2.2f;
                        x.Box(Mat.Parquet, 0.6f, 2.6f, 0f, 0.8f, w, w + 1.6f, solid: true);
                        x.Box(Mat.ClearGlass, 0.6f, 2.6f, 0.8f, 1.3f, w, w + 1.6f);
                        for (int b = 0; b < 4; b++)
                            x.Box(Mat.WaterTowerWood, 0.8f + b * 0.45f, 1.1f + b * 0.45f, 0.8f, 0.92f, w + 0.4f, w + 1.2f);
                    }
                    for (float w = 2.2f; w < depth - 1.6f; w += 2.3f) Shelf(x, right - 0.25f, right + 0.25f, w, w + 2.1f, 1.8f, Mat.Parquet);
                    break;
                default:
                    for (int row = 0; row < 3; row++)
                    for (int i = 0; i < 6; i++)
                    {
                        float u = right - 0.3f - row * 0.7f, w = 2.0f + i * 0.75f;
                        if (w > depth - 1f) break;
                        x.Cylinder(Mat.Steel, u, 0f, w, 0.22f, 0.45f, 8);
                        x.Cylinder((Mat)((int)Mat.Awning0 + (i + row * 2) % 6), u, 0.45f, w, 0.26f, 0.15f, 8, 0.35f);
                    }
                    x.Box(Mat.WaterTowerWood, -0.5f, 1.2f, 0f, 0.8f, depth - 2.5f, depth - 1.2f, solid: true);
                    break;
            }
        }

        static void Shelf(Ctx x, float u0, float u1, float w0, float w1, float h, Mat body)
        {
            x.Box(body, u0, u1, 0f, h, w0, w1, solid: true);
            int rows = Mathf.FloorToInt(h / 0.45f);
            for (int i = 0; i < rows; i++)
            {
                float y = 0.15f + i * 0.45f;
                var mat = (Mat)((int)Mat.Awning0 + i % 6);
                x.Box(mat, u0 - 0.04f, u1 + 0.04f, y, y + 0.25f, w0 + 0.05f, w1 - 0.05f);
            }
        }

        static void Table(Ctx x, float u, float w, Mat top, bool chairs)
        {
            x.Cylinder(Mat.Black, u, 0f, w, 0.05f, 0.74f, 6);
            x.Cylinder(top, u, 0.74f, w, 0.4f, 0.04f, 12);
            x.Box(Mat.Black, u - 0.04f, u + 0.04f, 0f, 0.74f, w - 0.04f, w + 0.04f, solid: true);
            if (!chairs) return;
            foreach (float s in new[] { -1f, 1f })
            {
                float cw = w + s * 0.65f;
                x.Box(Mat.Black, u - 0.2f, u + 0.2f, 0.44f, 0.48f, cw - 0.2f, cw + 0.2f);
                x.Box(Mat.Black, u - 0.2f, u + 0.2f, 0.48f, 0.9f, cw + s * 0.18f - 0.02f, cw + s * 0.18f + 0.02f);
                x.Box(Mat.Black, u - 0.02f, u + 0.02f, 0f, 0.44f, cw - 0.02f, cw + 0.02f);
            }
        }

        static void Rack(Ctx x, float u, float w0, float w1)
        {
            foreach (float w in new[] { w0, w1 }) x.Box(Mat.BrushedSteel, u - 0.02f, u + 0.02f, 0f, 1.5f, w - 0.02f, w + 0.02f, solid: true);
            x.Box(Mat.BrushedSteel, u - 0.02f, u + 0.02f, 1.48f, 1.52f, w0, w1);
            int i = 0;
            for (float w = w0 + 0.15f; w < w1 - 0.1f; w += 0.12f, i++)
                x.Box((Mat)((int)Mat.Awning0 + i % 6), u - 0.25f, u + 0.25f, 0.55f, 1.45f, w - 0.02f, w + 0.02f);
        }
    }
}
