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
        public readonly List<NeighborSpan>[] neighbors = { new List<NeighborSpan>(), new List<NeighborSpan>(), new List<NeighborSpan>(), new List<NeighborSpan>() };
        public readonly List<MassPlan> masses = new List<MassPlan>();
        public int id;
        public bool waterTower;
        public bool crown;
        public bool skipTopRoof;
        public float litShare = 0.17f;
        public int seed;

        public float Top => masses[masses.Count - 1].y1;
        public float BaseTop => masses[0].y1;
        public bool IsTower => style >= BuildingStyle.StoneTower;
    }

    /// <summary>Generates facade, roof and collider geometry for planned buildings.</summary>
    public static class BuildingBuilder
    {
        internal const float WindowProud = 0.08f;

        // ---------------- geometry ----------------

        internal struct Face
        {
            public Vector3 a, r, n;
            public float width;
            public Vector3 P(float s, float y, float depth = 0f) => new Vector3(a.x, 0f, a.z) + r * s + Vector3.up * y - n * depth;
        }

        internal static Face GetFace(Rect rect, int index)
        {
            switch (index)
            {
                case 0: return new Face { a = new Vector3(rect.xMax, 0, rect.yMin), r = Vector3.left, n = Vector3.back, width = rect.width };
                case 1: return new Face { a = new Vector3(rect.xMax, 0, rect.yMax), r = Vector3.back, n = Vector3.right, width = rect.height };
                case 2: return new Face { a = new Vector3(rect.xMin, 0, rect.yMax), r = Vector3.right, n = Vector3.forward, width = rect.width };
                default: return new Face { a = new Vector3(rect.xMin, 0, rect.yMin), r = Vector3.forward, n = Vector3.left, width = rect.height };
            }
        }

        public static void Build(BuildingPlan p, MatMesh detail, MatMesh props, MatMesh far, Transform colliderParent, ShopSite? shop = null)
        {
            var rng = new System.Random(p.seed);
            for (int m = 0; m < p.masses.Count; m++)
            {
                var mass = p.masses[m];
                bool topMass = m == p.masses.Count - 1;
                for (int f = 0; f < 4; f++)
                    FacadeBuilder.Build(p, mass, f, FacadeLayout.Build(FaceInputFor(p, m, f, shop)), detail, props);
                if (!(topMass && p.skipTopRoof)) RoofBuilder.Build(p, mass, topMass, detail, props, rng);
                far.Mass(BuildingPlanner.FarMaterial(p), Mat.Roof, mass.rect, mass.y0, mass.y1, 1f, 4f);
                if (m == 0 && shop.HasValue) AddShopColliders(colliderParent, p, mass, shop.Value);
                else AddCollider(colliderParent, mass.rect, mass.y0, mass.y1);
            }
        }

        internal static FaceInput FaceInputFor(BuildingPlan p, int m, int f, ShopSite? shop)
        {
            var mass = p.masses[m];
            var face = GetFace(mass.rect, f);
            float offset = Vector3.Dot(face.a - GetFace(p.lot, f).a, face.r);
            var neighbors = new List<NeighborSpan>();
            foreach (var n in p.neighbors[f]) neighbors.Add(new NeighborSpan { s0 = n.s0 - offset, s1 = n.s1 - offset, top = n.top });
            return new FaceInput
            {
                width = face.width, y0 = mass.y0, y1 = mass.y1,
                floorHeight = p.floorHeight, groundHeight = p.groundHeight,
                hasGround = m == 0 && p.groundHeight > 0f,
                street = p.street[f],
                residential = p.style == BuildingStyle.Brownstone || p.style == BuildingStyle.Walkup || p.style == BuildingStyle.CastIronLoft,
                style = p.style,
                neighbors = neighbors,
                reservedShop = m == 0 && shop.HasValue && shop.Value.face == f ? new Vector2(shop.Value.s0 - offset, shop.Value.s1 - offset) : (Vector2?)null,
                reservedSign = shop.HasValue ? ShopBuilder.SignFor(shop.Value.type) : 0,
                seed = p.seed * 31 + m * 4 + f,
            };
        }

        /// <summary>Every street entrance and enterable shop door on the ground mass, in world XZ.</summary>
        public static List<Doorway> Doorways(BuildingPlan p, ShopSite? shop)
        {
            var result = new List<Doorway>();
            if (p.masses.Count == 0) return result;
            var mass = p.masses[0];
            for (int f = 0; f < 4; f++)
            {
                if (!p.street[f]) continue;
                var face = GetFace(mass.rect, f);
                var layout = FacadeLayout.Build(FaceInputFor(p, 0, f, shop));
                var outward = new Vector2(face.n.x, face.n.z);
                Vector2 At(float s) { var w = face.P(s, 0f); return new Vector2(w.x, w.z); }
                if (layout.entrance.HasValue)
                    result.Add(new Doorway { center = At(layout.entrance.Value.center.x), outward = outward, width = layout.entrance.Value.width });
                foreach (var bay in layout.shops)
                    if (bay.enterable) result.Add(new Doorway { center = At(bay.rect.center.x), outward = outward, width = FacadeBuilder.DoorGap });
            }
            return result;
        }

        static void AddCollider(Transform parent, Rect rect, float y0, float y1, string name = "Mass", string layer = null)
        {
            if (parent == null || rect.width < 0.01f || rect.height < 0.01f || y1 - y0 < 0.01f) return;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            if (layer != null) go.layer = LayerMask.NameToLayer(layer);
            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(rect.center.x, (y0 + y1) * 0.5f, rect.center.y);
            box.size = new Vector3(rect.width, y1 - y0, rect.height);
            go.isStatic = true;
        }

        static Rect XZ(Vector3 a, Vector3 b) => Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z));

        /// <summary>Ground mass minus the shop volume (left, right, back, above), plus the glass front with its door gap.</summary>
        static void AddShopColliders(Transform parent, BuildingPlan p, MassPlan mass, ShopSite shop)
        {
            var f = GetFace(p.lot, shop.face);
            var inner = XZ(f.P(shop.s0, 0f), f.P(shop.s1, 0f, shop.depth));
            var o = mass.rect;
            float top = Mathf.Min(mass.y1, mass.y0 + p.groundHeight);
            AddCollider(parent, o, top, mass.y1);
            AddCollider(parent, Rect.MinMaxRect(o.xMin, o.yMin, inner.xMin, o.yMax), mass.y0, top);
            AddCollider(parent, Rect.MinMaxRect(inner.xMax, o.yMin, o.xMax, o.yMax), mass.y0, top);
            AddCollider(parent, Rect.MinMaxRect(inner.xMin, o.yMin, inner.xMax, inner.yMin), mass.y0, top);
            AddCollider(parent, Rect.MinMaxRect(inner.xMin, inner.yMax, inner.xMax, o.yMax), mass.y0, top);

            float c = (shop.s0 + shop.s1) * 0.5f, d = FacadeBuilder.DoorGap * 0.5f, glassTop = top - ShopBuilder.GlassTopBelowRoof;
            float w0 = ShopBuilder.FrontRecess - 0.05f, w1 = ShopBuilder.FrontRecess + 0.05f;
            AddCollider(parent, XZ(f.P(shop.s0, 0f, w0), f.P(c - d, 0f, w1)), mass.y0, glassTop, "ShopGlass", "Glass");
            AddCollider(parent, XZ(f.P(c + d, 0f, w0), f.P(shop.s1, 0f, w1)), mass.y0, glassTop, "ShopGlass", "Glass");
            AddCollider(parent, XZ(f.P(shop.s0, 0f, 0f), f.P(shop.s1, 0f, ShopBuilder.FrontRecess)), glassTop, top);
        }

        internal static void Wall(MatMesh mm, Mat mat, Face f, float s0, float s1, float y0, float y1, float depth = 0f, float uv = 2.5f)
        {
            if (s1 - s0 < 0.001f || y1 - y0 < 0.001f) return;
            mm.Quad(mat, f.P(s0, y0, depth), f.P(s1, y0, depth), f.P(s1, y1, depth), f.P(s0, y1, depth), uv);
        }

        internal static float WallUv(Mat wall) => wall == Mat.Sandstone ? 3f : wall == Mat.ConcreteFacade ? 3f : 2.5f;

        static Vector3 AxisSize(Face f, float alongR, float height, float alongN) =>
            new Vector3(Mathf.Abs(f.r.x) * alongR + Mathf.Abs(f.n.x) * alongN, height, Mathf.Abs(f.r.z) * alongR + Mathf.Abs(f.n.z) * alongN);

        internal static void Band(MatMesh mm, Mat mat, Face f, float s0, float s1, float y0, float y1, float proud)
        {
            var center = f.P((s0 + s1) * 0.5f, (y0 + y1) * 0.5f, -proud * 0.5f);
            mm.Box(mat, center, AxisSize(f, s1 - s0, y1 - y0, proud), 1.5f);
        }
    }
}
