using System.Collections.Generic;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>One building face to lay out. Rects in face space: x = s along the face, y = world height.</summary>
    public struct FaceInput
    {
        public float width, y0, y1, floorHeight, groundHeight;
        public bool hasGround, street, residential;
        public BuildingStyle style;
        public List<NeighborSpan> neighbors;
        /// <summary>s-range kept for an enterable shop, if any.</summary>
        public Vector2? reservedShop;
        /// <summary>Sign cell for the reserved shop.</summary>
        public int reservedSign;
        public int seed;
    }

    /// <summary>A window opening with its interior data: room 0–11, blind 0–1.</summary>
    public struct WindowSlot
    {
        public Rect rect;
        public int room;
        public bool lit, warm;
        public float blind;
        public bool ac;
    }

    /// <summary>A ground-floor shop bay spanning the full ground storey: sign 0–15, gate 0–1.</summary>
    public struct ShopBay
    {
        public Rect rect;
        public bool awning;
        public int awningColor;
        public int sign;
        public float gate;
        public bool enterable;
    }

    /// <summary>A fire escape over face span [s0, s1] from height y0 to y1.</summary>
    public struct FireEscape
    {
        public float s0, s1, y0, y1;
    }

    /// <summary>A faded painted ad on an exposed side wall: variant 0–7.</summary>
    public struct PaintedAd
    {
        public Rect rect;
        public int variant;
    }

    /// <summary>Pure per-face layout: windows, shops, entrance, fire escapes, painted ads and exposed spans.</summary>
    public class FacadeLayout
    {
        public const float MinExposedHeight = 3f;
        const float MinExposedWidth = 2f;
        const float ShopPier = 0.6f, MaxShopBay = 5.5f, MinShopBay = 2.4f;
        const float GroupPier = 0.35f;
        const float EntranceWidth = 1.8f, EntranceHeight = 3f;
        const float FireEscapePad = 0.3f;

        public readonly List<WindowSlot> windows = new List<WindowSlot>();
        public readonly List<ShopBay> shops = new List<ShopBay>();
        public Rect? entrance;
        public readonly List<FireEscape> fireEscapes = new List<FireEscape>();
        public readonly List<PaintedAd> ads = new List<PaintedAd>();
        public readonly List<Rect> exposed = new List<Rect>();
        public readonly List<(float y0, float y1)> rows = new List<(float y0, float y1)>();
        public float corniceY = float.NaN;

        public static FacadeLayout Build(FaceInput f)
        {
            var l = new FacadeLayout();
            if (f.width <= 0f || f.y1 <= f.y0) return l;
            var rng = new System.Random(f.seed);
            bool tower = f.style >= BuildingStyle.StoneTower;

            float groundTop = f.y0;
            if (f.hasGround && f.groundHeight > 0f)
            {
                groundTop = Mathf.Min(f.y1, f.y0 + f.groundHeight);
                l.rows.Add((f.y0, groundTop));
            }
            bool ground = l.rows.Count > 0;
            if (f.floorHeight > 0.5f)
                for (float y = groundTop; y + f.floorHeight <= f.y1 + 0.01f; y += f.floorHeight)
                    l.rows.Add((y, y + f.floorHeight));

            ComputeExposed(f, l.exposed);
            var cols = Columns(f.width, f.style, rng);

            if (f.street && ground) LayoutGround(f, l, cols, groundTop, tower, rng);

            bool fireStyle = f.style == BuildingStyle.Walkup || f.style == BuildingStyle.CastIronLoft;
            if (f.street && fireStyle && cols.Count >= 4 && l.rows.Count >= 2)
                LayoutFireEscapes(f, l, cols, rng);

            if (!f.street && !tower)
                foreach (var r in l.exposed)
                {
                    if (r.height <= MinExposedHeight || rng.NextDouble() >= 0.3) continue;
                    float w = r.width * Mathf.Lerp(0.6f, 0.8f, (float)rng.NextDouble());
                    float h = r.height * Mathf.Lerp(0.6f, 0.8f, (float)rng.NextDouble());
                    float x = r.xMin + (r.width - w) * 0.5f;
                    float y = r.yMax - h - (r.height - h) * 0.25f;
                    l.ads.Add(new PaintedAd { rect = new Rect(x, y, w, h), variant = rng.Next(8) });
                }

            if (f.style != BuildingStyle.GlassTower && (f.street || tower))
                LayoutWindows(f, l, cols, ground ? 1 : 0, tower, rng);

            bool cornice = f.street && (f.style == BuildingStyle.Brownstone || f.style == BuildingStyle.Walkup || f.style == BuildingStyle.CastIronLoft);
            l.corniceY = cornice ? f.y1 : float.NaN;
            return l;
        }

        /// <summary>Face minus each neighbour's [s0, s1] × [y0, top], as columns of equal hidden height.</summary>
        static void ComputeExposed(FaceInput f, List<Rect> result)
        {
            if (f.street || f.neighbors == null || f.neighbors.Count == 0)
            {
                AddExposed(result, 0f, f.width, f.y0, f.y1);
                return;
            }

            var cuts = new List<float> { 0f, f.width };
            foreach (var n in f.neighbors)
            {
                cuts.Add(Mathf.Clamp(n.s0, 0f, f.width));
                cuts.Add(Mathf.Clamp(n.s1, 0f, f.width));
            }
            cuts.Sort();

            float runStart = 0f, runHidden = float.NaN;
            for (int i = 0; i + 1 < cuts.Count; i++)
            {
                float a = cuts[i], b = cuts[i + 1];
                if (b - a < 1e-4f) continue;
                float mid = (a + b) * 0.5f, hidden = f.y0;
                foreach (var n in f.neighbors)
                    if (Mathf.Min(n.s0, n.s1) < mid && mid < Mathf.Max(n.s0, n.s1))
                        hidden = Mathf.Max(hidden, Mathf.Min(n.top, f.y1));
                if (float.IsNaN(runHidden)) { runStart = a; runHidden = hidden; }
                else if (Mathf.Abs(hidden - runHidden) > 1e-4f)
                {
                    AddExposed(result, runStart, a, runHidden, f.y1);
                    runStart = a; runHidden = hidden;
                }
            }
            if (!float.IsNaN(runHidden)) AddExposed(result, runStart, f.width, runHidden, f.y1);
        }

        static void AddExposed(List<Rect> result, float s0, float s1, float y0, float y1)
        {
            if (s1 - s0 >= MinExposedWidth && y1 - y0 >= MinExposedHeight) result.Add(Rect.MinMaxRect(s0, y0, s1, y1));
        }

        static void BayFor(BuildingStyle style, out float bay, out float winW, out float winH)
        {
            switch (style)
            {
                case BuildingStyle.Brownstone: bay = 2.7f; winW = 1.15f; winH = 1.95f; break;
                case BuildingStyle.Walkup: bay = 2.4f; winW = 1.0f; winH = 1.7f; break;
                case BuildingStyle.CastIronLoft: bay = 3.0f; winW = 1.6f; winH = 2.6f; break;
                case BuildingStyle.StoneTower: bay = 2.2f; winW = 1.25f; winH = 1.9f; break;
                case BuildingStyle.ArtDecoTower: bay = 2.0f; winW = 1.1f; winH = 2.2f; break;
                default: bay = 1.9f; winW = 1.45f; winH = 2.1f; break;
            }
        }

        /// <summary>Window column s-ranges, grouped in singles, pairs or triples and centred on the face.</summary>
        static List<(float s0, float s1)> Columns(float width, BuildingStyle style, System.Random rng)
        {
            BayFor(style, out float bay, out float winW, out _);
            double roll = rng.NextDouble();
            int group = roll < 0.5 ? 1 : roll < 0.8 ? 2 : 3;
            float margin = style >= BuildingStyle.StoneTower ? 1.1f : 1.0f;
            float avail = width - 2f * margin;

            var piers = new List<float>();
            float total = winW;
            if (avail >= winW)
                for (int k = 0; ; k++)
                {
                    float pier = (k + 1) % group != 0 ? GroupPier : bay - winW;
                    if (style == BuildingStyle.ArtDecoTower && k % 3 == 2) pier *= 2f;
                    if (total + pier + winW > avail) break;
                    piers.Add(pier);
                    total += pier + winW;
                }

            var cols = new List<(float s0, float s1)>();
            if (avail < winW) return cols;
            float s = (width - total) * 0.5f;
            for (int i = 0; i <= piers.Count; i++)
            {
                cols.Add((s, s + winW));
                if (i < piers.Count) s += winW + piers[i];
            }
            return cols;
        }

        static void LayoutGround(FaceInput f, FacadeLayout l, List<(float s0, float s1)> cols, float groundTop, bool tower, System.Random rng)
        {
            float doorH = Mathf.Min(EntranceHeight, groundTop - f.y0);
            bool wantsEntrance = f.residential || tower;

            bool reserved = false;
            float r0 = 0f, r1 = 0f;
            if (f.reservedShop.HasValue)
            {
                var v = f.reservedShop.Value;
                r0 = Mathf.Clamp(Mathf.Min(v.x, v.y), 0f, f.width);
                r1 = Mathf.Clamp(Mathf.Max(v.x, v.y), 0f, f.width);
                reserved = r1 - r0 >= 1f;
            }

            if (f.width < 7f)
            {
                if (reserved) l.shops.Add(WithSign(MakeShop(r0, r1, f.y0, groundTop, true, rng), f.reservedSign));
                else if (wantsEntrance && rng.NextDouble() < 0.5)
                    l.entrance = PlaceEntrance(f.width, f.width * 0.5f, false, 0f, 0f, f.y0, doorH);
                else if (f.width - 2f * ShopPier >= MinShopBay)
                    l.shops.Add(MakeShop(ShopPier, f.width - ShopPier, f.y0, groundTop, false, rng));
                return;
            }

            if (wantsEntrance)
            {
                float centre = f.width * 0.5f;
                float best = float.MaxValue;
                for (int i = 0; i + 1 < cols.Count; i++)
                {
                    float c = (cols[i].s1 + cols[i + 1].s0) * 0.5f;
                    if (Mathf.Abs(c - f.width * 0.5f) < best) { best = Mathf.Abs(c - f.width * 0.5f); centre = c; }
                }
                l.entrance = PlaceEntrance(f.width, centre, reserved, r0, r1, f.y0, doorH);
            }

            var taken = new List<(float a, float b, bool shop)>();
            if (l.entrance.HasValue) taken.Add((l.entrance.Value.xMin, l.entrance.Value.xMax, false));
            if (reserved) taken.Add((r0, r1, true));
            taken.Sort((p, q) => p.a.CompareTo(q.a));

            float cursor = 0f;
            foreach (var t in taken)
            {
                FillShops(l, cursor, t.a, f.y0, groundTop, rng);
                if (t.shop) l.shops.Add(WithSign(MakeShop(t.a, t.b, f.y0, groundTop, true, rng), f.reservedSign));
                cursor = Mathf.Max(cursor, t.b);
            }
            FillShops(l, cursor, f.width, f.y0, groundTop, rng);
        }

        /// <summary>Entrance centred near centre, moved beside the reserved shop (one pier away) when they would touch.</summary>
        static Rect? PlaceEntrance(float width, float centre, bool reserved, float r0, float r1, float y0, float height)
        {
            const float half = EntranceWidth * 0.5f;
            float edge = Mathf.Min(ShopPier, (width - EntranceWidth) * 0.5f) + half;
            if (width < EntranceWidth || height <= 0f) return null;
            float c = Mathf.Clamp(centre, edge, width - edge);
            if (reserved)
            {
                float k0 = r0 - ShopPier, k1 = r1 + ShopPier;
                if (c + half > k0 && c - half < k1)
                {
                    float right = k1 + half, left = k0 - half;
                    bool fitsRight = right <= width - edge, fitsLeft = left >= edge;
                    if (fitsRight && (!fitsLeft || width - r1 >= r0)) c = right;
                    else if (fitsLeft) c = left;
                    else return null;
                }
            }
            return new Rect(c - half, y0, EntranceWidth, height);
        }

        /// <summary>Splits [a, b] into shop bays of at most 5.5 m separated by 0.6 m piers.</summary>
        static void FillShops(FacadeLayout l, float a, float b, float y0, float y1, System.Random rng)
        {
            float usable = b - a;
            int count = Mathf.CeilToInt((usable - ShopPier) / (MaxShopBay + ShopPier));
            if (count < 1) return;
            float bayW = (usable - ShopPier * (count + 1)) / count;
            if (bayW < MinShopBay) return;
            for (int i = 0; i < count; i++)
            {
                float s0 = a + ShopPier + i * (bayW + ShopPier);
                l.shops.Add(MakeShop(s0, s0 + bayW, y0, y1, false, rng));
            }
        }

        static ShopBay WithSign(ShopBay b, int sign) { b.sign = sign; return b; }

        /// <summary>Painted storefronts never say PIZZA, WINE &amp; LIQUOR, FLORIST or BAR, so the only shops with
        /// those signs are the walk-in ones that sell the evening's gifts. Remaps rather than redraws, so the rest
        /// of the layout keeps its random sequence.</summary>
        internal static int DecoySign(int sign) => sign switch { 1 => 0, 7 => 4, 9 => 10, 13 => 15, _ => sign };

        static ShopBay MakeShop(float s0, float s1, float y0, float y1, bool enterable, System.Random rng) => new ShopBay
        {
            rect = Rect.MinMaxRect(s0, y0, s1, y1),
            awning = rng.NextDouble() < 0.55,
            awningColor = rng.Next(6),
            sign = DecoySign(rng.Next(16)),
            gate = rng.NextDouble() < 0.15 ? 0.3f + 0.6f * (float)rng.NextDouble() : 0f,
            enterable = enterable,
        };

        /// <summary>One or two 2-bay fire escapes from floor 2 to the top, clear of the entrance and each other.</summary>
        static void LayoutFireEscapes(FaceInput f, FacadeLayout l, List<(float s0, float s1)> cols, System.Random rng)
        {
            var candidates = new List<(float s0, float s1)>();
            for (int i = 0; i + 1 < cols.Count; i++)
            {
                float s0 = Mathf.Max(0f, cols[i].s0 - FireEscapePad), s1 = Mathf.Min(f.width, cols[i + 1].s1 + FireEscapePad);
                if (l.entrance.HasValue && s1 > l.entrance.Value.xMin && s0 < l.entrance.Value.xMax) continue;
                candidates.Add((s0, s1));
            }

            float y0 = l.rows[1].y0, y1 = Mathf.Min(f.y1, l.rows[l.rows.Count - 1].y1);
            int count = rng.NextDouble() < 0.4 ? 2 : 1;
            for (int n = 0; n < count && candidates.Count > 0; n++)
            {
                var pick = candidates[rng.Next(candidates.Count)];
                l.fireEscapes.Add(new FireEscape { s0 = pick.s0, s1 = pick.s1, y0 = y0, y1 = y1 });
                candidates.RemoveAll(c => c.s1 > pick.s0 && c.s0 < pick.s1);
            }
        }

        static void LayoutWindows(FaceInput f, FacadeLayout l, List<(float s0, float s1)> cols, int firstRow, bool tower, System.Random rng)
        {
            BayFor(f.style, out _, out _, out float styleWinH);
            float litShare = tower ? 0.17f : 0.2f;
            for (int ri = firstRow; ri < l.rows.Count; ri++)
            {
                var row = l.rows[ri];
                float rowH = row.y1 - row.y0;
                float winH = Mathf.Min(styleWinH, rowH - 0.6f);
                if (winH < 0.8f) continue;
                float sill = row.y0 + (rowH - winH) * 0.55f;
                foreach (var c in cols)
                {
                    var rect = new Rect(c.s0, sill, c.s1 - c.s0, winH);
                    if (!InsideAny(rect, l.exposed) || l.ads.Exists(a => Overlaps(a.rect, rect))) continue;
                    float cx = (c.s0 + c.s1) * 0.5f;
                    bool underFireEscape = l.fireEscapes.Exists(fe => cx > fe.s0 && cx < fe.s1);
                    l.windows.Add(new WindowSlot
                    {
                        rect = rect,
                        room = rng.Next(f.residential ? 8 : 12),
                        lit = rng.NextDouble() < litShare,
                        warm = rng.NextDouble() < 0.65,
                        blind = rng.NextDouble() < 0.4 ? (float)rng.NextDouble() : 0f,
                        ac = f.residential && ri >= 1 && !underFireEscape && rng.NextDouble() < 0.12,
                    });
                }
            }
        }

        static bool InsideAny(Rect r, List<Rect> areas)
        {
            const float eps = 1e-4f;
            foreach (var a in areas)
                if (r.xMin >= a.xMin - eps && r.xMax <= a.xMax + eps && r.yMin >= a.yMin - eps && r.yMax <= a.yMax + eps) return true;
            return false;
        }

        static bool Overlaps(Rect a, Rect b) => a.xMin < b.xMax && b.xMin < a.xMax && a.yMin < b.yMax && b.yMin < a.yMax;
    }
}
