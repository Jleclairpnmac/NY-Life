using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class ShopBuilderTests
    {
        const float Body = 0.3f, Grid = 0.2f;

        static readonly (float width, float depth, float ground)[] Sizes = { (8f, 9f, 4.2f), (12f, 12f, 6f) };

        static IEnumerable<TestCaseData> Shops()
        {
            foreach (ShopType t in System.Enum.GetValues(typeof(ShopType)))
                foreach (var s in Sizes)
                    yield return new TestCaseData(t, s.width, s.depth, s.ground).SetName($"{t}_{s.width}x{s.depth}");
        }

        GameObject parent;

        [TearDown]
        public void TearDown() { if (parent != null) Object.DestroyImmediate(parent); }

        /// <summary>Door at the origin facing -Z, so u runs along -X and w along +Z.</summary>
        GameObject Build(ShopType type, float width, float depth, float ground)
        {
            parent = new GameObject("Shops");
            var site = new ShopSite { type = type, buildingId = -1, s0 = 0f, s1 = width, depth = depth, door = Vector2.zero, outward = Vector2.down };
            return ShopBuilder.Build(site, 0f, ground, null, parent.transform, saveMesh: false);
        }

        static Vector3 World(float u, float y, float w) => new Vector3(-u, y, w);

        static List<Bounds> Solids(GameObject shop) => shop.GetComponentsInChildren<BoxCollider>()
            .Where(b => !b.isTrigger)
            .Select(b => { var c = b.transform.TransformPoint(b.center); return new Bounds(c, b.size); })
            .ToList();

        static bool Blocked(List<Bounds> solids, float u, float w)
        {
            foreach (var b in solids)
            {
                var p = World(u, 0f, w);
                if (b.min.y > 1.7f || b.max.y < 0.05f) continue;
                if (p.x > b.min.x - Body && p.x < b.max.x + Body && p.z > b.min.z - Body && p.z < b.max.z + Body) return true;
            }
            return false;
        }

        [TestCaseSource(nameof(Shops))]
        public void StaysWithinTheTriangleAndLightLimits(ShopType type, float width, float depth, float ground)
        {
            var shop = Build(type, width, depth, ground);
            int tris = shop.GetComponentsInChildren<MeshFilter>().Where(f => f.name == "Mesh").Sum(f => f.sharedMesh.triangles.Length / 3);
            Assert.LessOrEqual(tris, ShopBuilder.MaxTriangles);
            Assert.LessOrEqual(shop.GetComponentsInChildren<Light>().Length, ShopBuilder.MaxLights);
        }

        [TestCaseSource(nameof(Shops))]
        public void CounterIsReachableFromTheDoor_AndTheDoorwayIsClear(ShopType type, float width, float depth, float ground)
        {
            var solids = Solids(Build(type, width, depth, ground));
            float hw = width * 0.5f;
            for (float u = -0.6f; u <= 0.6f; u += Grid)
                for (float w = ShopBuilder.FrontRecess + Body; w < 1.6f; w += Grid)
                    Assert.IsFalse(Blocked(solids, u, w), $"doorway blocked at u {u:F1}, w {w:F1}");

            int nu = Mathf.FloorToInt((2f * hw - 2f * Body) / Grid), nw = Mathf.FloorToInt((depth - ShopBuilder.FrontRecess - 2f * Body) / Grid);
            float U(int i) => -hw + Body + i * Grid;
            float W(int j) => ShopBuilder.FrontRecess + Body + j * Grid;
            var goal = ShopBuilder.CustomerSpot(hw, depth);
            var seen = new bool[nu + 1, nw + 1];
            var queue = new Queue<(int, int)>();
            int si = Mathf.RoundToInt((0f - U(0)) / Grid);
            queue.Enqueue((si, 0));
            seen[si, 0] = true;
            bool reached = false;
            while (queue.Count > 0 && !reached)
            {
                var (i, j) = queue.Dequeue();
                if (Mathf.Abs(U(i) - goal.x) <= Grid && Mathf.Abs(W(j) - goal.y) <= Grid) reached = true;
                foreach (var (di, dj) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int a = i + di, b = j + dj;
                    if (a < 0 || b < 0 || a > nu || b > nw || seen[a, b] || Blocked(solids, U(a), W(b))) continue;
                    seen[a, b] = true;
                    queue.Enqueue((a, b));
                }
            }
            Assert.IsTrue(reached, $"no way from the door to the counter at u {goal.x:F1}, w {goal.y:F1}");
        }

        [TestCaseSource(nameof(Shops))]
        public void OnlyNightGlowLightMaterialsGlow(ShopType type, float width, float depth, float ground)
        {
            var allowed = new HashSet<Material>(MaterialLibrary.Get(DayCycleBuilder.LightEmitters));
            foreach (var r in Build(type, width, depth, ground).GetComponentsInChildren<MeshRenderer>())
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || !m.HasProperty("_EmissionColor") || !m.IsKeywordEnabled("_EMISSION")) continue;
                    if (m.GetColor("_EmissionColor").maxColorComponent <= 0f) continue;
                    Assert.IsTrue(allowed.Contains(m), $"{type}: {m.name} glows but is not a night-glow light emitter");
                }
        }

        [Test]
        public void ShopFinishes_AreUrpLit_AndDoNotGlow()
        {
            foreach (var id in new[] { Mat.SubwayTile, Mat.PaintSage, Mat.PaintBlush, Mat.Chalkboard, Mat.PaintCream, Mat.MirrorSilver })
            {
                var m = MaterialLibrary.Get(id);
                Assert.AreEqual("Universal Render Pipeline/Lit", m.shader.name, id.ToString());
                Assert.IsFalse(m.IsKeywordEnabled("_EMISSION"), id.ToString());
            }
        }
    }
}
