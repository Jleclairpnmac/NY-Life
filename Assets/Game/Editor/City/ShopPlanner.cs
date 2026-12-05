using System.Collections.Generic;
using UnityEngine;

namespace NycGame.EditorTools
{
    public enum ShopType { Bodega, Coffee, Pizza, Pharmacy, Boutique, Bar, Bakery, Flowers }

    /// <summary>A street-facing ground face that could host an enterable shop. faceStart is world XZ of s = 0,
    /// faceDir is the unit direction of s, outward the unit direction toward the street.</summary>
    public struct ShopCandidate
    {
        public int buildingId;
        public int face;
        public Vector2 faceStart;
        public Vector2 faceDir;
        public Vector2 outward;
        public float faceWidth;
        public float lotDepth;
        public float groundHeight;
        public Vector2Int block;
    }

    /// <summary>A chosen shop: face-space span [s0, s1], depth into the lot, door centre on the face (world XZ).</summary>
    public struct ShopSite
    {
        public ShopType type;
        public int buildingId;
        public int face;
        public float s0, s1, depth;
        public Vector2 door;
        public Vector2 outward;
    }

    /// <summary>Picks the enterable shop sites around the hero block and gives each a distinct type.</summary>
    public static class ShopPlanner
    {
        public const float MinWidth = 8f, MaxWidth = 12f, MinDepth = 9f, MaxDepth = 12f, DoorWidth = 1.4f, PropClearance = 1.5f, MinGround = 4.2f;

        const int ShopCount = 8;
        static readonly int[] GiftSides = { 2, 3, 1 };

        /// <summary>Shops that sell one of the evening's gifts: the florist, the pizzeria and the wine bar.</summary>
        public static bool IsGiftShop(ShopType t) => t == ShopType.Flowers || t == ShopType.Pizza || t == ShopType.Bar;
        const float Step = 0.5f;

        struct Placed
        {
            public ShopSite site;
            public int side;
        }

        public static List<ShopSite> Pick(IList<ShopCandidate> candidates, Vector2Int heroBlock, Vector2 heroCenter, IList<Vector2> props, int seed)
        {
            var rng = new System.Random(seed);
            var placed = new List<Placed>();
            if (candidates != null)
            {
                foreach (var c in candidates)
                {
                    if (!IsValid(c, heroBlock)) continue;
                    if (!TryPlace(c, props, out var site)) continue;
                    placed.Add(new Placed { site = site, side = SideOf(site.door, heroCenter) });
                }
            }

            for (int i = placed.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (placed[i], placed[j]) = (placed[j], placed[i]);
            }

            var chosen = new List<ShopSite>();
            var usedBuildings = new HashSet<int>();
            var taken = new bool[placed.Count];
            // One shop per side of the Meridian first, the nearest one: the evening is five minutes long.
            var firstSide = new List<int>();
            for (int side = 0; side < 4 && chosen.Count < ShopCount; side++)
            {
                int best = -1;
                for (int i = 0; i < placed.Count; i++)
                {
                    if (taken[i] || placed[i].side != side || usedBuildings.Contains(placed[i].site.buildingId)) continue;
                    if (best < 0 || Vector2.Distance(placed[i].site.door, heroCenter) < Vector2.Distance(placed[best].site.door, heroCenter)) best = i;
                }
                if (best < 0) continue;
                taken[best] = true;
                usedBuildings.Add(placed[best].site.buildingId);
                chosen.Add(placed[best].site);
                firstSide.Add(side);
            }
            for (int i = 0; i < placed.Count && chosen.Count < ShopCount; i++)
            {
                if (taken[i] || usedBuildings.Contains(placed[i].site.buildingId)) continue;
                taken[i] = true;
                usedBuildings.Add(placed[i].site.buildingId);
                chosen.Add(placed[i].site);
            }

            var types = (ShopType[])System.Enum.GetValues(typeof(ShopType));
            for (int i = types.Length - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (types[i], types[j]) = (types[j], types[i]);
            }
            // The evening's three gift shops take the near shops south (where the player lands), west and east of
            // the Meridian, so each is a short walk in a different direction; the other types fill the rest.
            var gifts = new List<ShopType>();
            var rest = new List<ShopType>();
            foreach (var t in types) (IsGiftShop(t) ? gifts : rest).Add(t);
            var assigned = new ShopType?[chosen.Count];
            foreach (int side in GiftSides)
            {
                int i = firstSide.IndexOf(side);
                if (i >= 0 && gifts.Count > 0) { assigned[i] = gifts[0]; gifts.RemoveAt(0); }
            }
            rest.InsertRange(0, gifts); // a side with no shop: its gift goes to the next free site
            for (int i = 0, k = 0; i < chosen.Count; i++)
            {
                var s = chosen[i];
                s.type = assigned[i] ?? rest[k++ % rest.Count];
                chosen[i] = s;
            }
            return chosen;
        }

        static bool IsValid(ShopCandidate c, Vector2Int heroBlock)
        {
            int dist = Mathf.Max(Mathf.Abs(c.block.x - heroBlock.x), Mathf.Abs(c.block.y - heroBlock.y));
            return dist == 1
                && c.groundHeight >= MinGround
                && c.faceWidth >= MinWidth
                && c.lotDepth - 1f >= MinDepth;
        }

        /// <summary>Widest allowed span, slid from the face centre in 0.5 m steps until the point 1 m outside the door clears every prop.</summary>
        static bool TryPlace(ShopCandidate c, IList<Vector2> props, out ShopSite site)
        {
            site = default;
            float width = Mathf.Floor(Mathf.Min(MaxWidth, c.faceWidth) / Step) * Step;
            if (width < MinWidth) return false;

            float slack = Mathf.Max(0f, c.faceWidth - width);
            float center = slack * 0.5f;
            bool found = false;
            float s0 = 0f;
            for (int i = 0; !found && i * Step <= center + 1e-4f; i++)
            {
                float off = i * Step;
                if (DoorClear(c, center + off, width, props)) { s0 = center + off; found = true; }
                else if (i > 0 && DoorClear(c, center - off, width, props)) { s0 = center - off; found = true; }
            }
            if (!found && DoorClear(c, slack, width, props)) { s0 = slack; found = true; }
            if (!found && DoorClear(c, 0f, width, props)) { s0 = 0f; found = true; }
            if (!found) return false;

            s0 = Mathf.Clamp(s0, 0f, slack);
            float s1 = s0 + width;
            site = new ShopSite
            {
                buildingId = c.buildingId,
                face = c.face,
                s0 = s0,
                s1 = s1,
                depth = Mathf.Clamp(c.lotDepth - 1f, MinDepth, MaxDepth),
                door = DoorPoint(c, s0, width),
                outward = c.outward,
            };
            return true;
        }

        static Vector2 DoorPoint(ShopCandidate c, float s0, float width) => c.faceStart + c.faceDir * (s0 + width * 0.5f);

        static bool DoorClear(ShopCandidate c, float s0, float width, IList<Vector2> props)
        {
            if (s0 < -1e-4f || s0 + width > c.faceWidth + 1e-4f) return false;
            if (props == null) return true;
            var p = DoorPoint(c, s0, width) + c.outward;
            float min = PropClearance * PropClearance;
            foreach (var prop in props)
                if ((prop - p).sqrMagnitude < min) return false;
            return true;
        }

        /// <summary>Side of the Meridian by dominant axis: 0 = +Z, 1 = +X, 2 = -Z, 3 = -X.</summary>
        static int SideOf(Vector2 door, Vector2 heroCenter)
        {
            var d = door - heroCenter;
            if (Mathf.Abs(d.x) > Mathf.Abs(d.y)) return d.x > 0f ? 1 : 3;
            return d.y > 0f ? 0 : 2;
        }
    }
}
