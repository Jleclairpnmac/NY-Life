using UnityEngine;

namespace NycGame.UI
{
    /// <summary>
    /// The three gift icons for the tray (bouquet, pizza slice, wine bottle), drawn once at runtime
    /// from signed-distance shapes so they stay crisp and need no image assets.
    /// </summary>
    public static class StoryIcons
    {
        const int Size = 128;
        static readonly Sprite[] cache = new Sprite[3];

        public static Sprite Get(int gift)
        {
            gift = Mathf.Clamp(gift, 0, 2);
            if (cache[gift] != null) return cache[gift];
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { name = $"GiftIcon{gift}", wrapMode = TextureWrapMode.Clamp };
            var px = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                var p = new Vector2((x + 0.5f) / Size, (y + 0.5f) / Size);
                px[y * Size + x] = gift == 0 ? Bouquet(p) : gift == 1 ? Pizza(p) : Wine(p);
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            cache[gift] = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f);
            return cache[gift];
        }

        // Each painter layers shapes back to front; Cover() turns a distance into antialiased coverage.
        static Color Bouquet(Vector2 p)
        {
            var c = Color.clear;
            var stem = new Color(0.36f, 0.62f, 0.33f);
            c = Over(c, stem, Cover(Segment(p, new Vector2(0.5f, 0.12f), new Vector2(0.42f, 0.5f)) - 0.025f));
            c = Over(c, stem, Cover(Segment(p, new Vector2(0.5f, 0.12f), new Vector2(0.58f, 0.5f)) - 0.025f));
            c = Over(c, stem, Cover(Segment(p, new Vector2(0.5f, 0.12f), new Vector2(0.5f, 0.55f)) - 0.025f));
            // Paper wrap: a cone.
            float wrap = Triangle(p, new Vector2(0.5f, 0.06f), new Vector2(0.28f, 0.5f), new Vector2(0.72f, 0.5f));
            c = Over(c, new Color(0.96f, 0.9f, 0.8f), Cover(wrap));
            var petals = new[] { new Color(0.93f, 0.38f, 0.45f), new Color(0.98f, 0.62f, 0.55f), new Color(0.86f, 0.3f, 0.42f) };
            var centres = new[] { new Vector2(0.36f, 0.62f), new Vector2(0.64f, 0.62f), new Vector2(0.5f, 0.74f) };
            for (int i = 0; i < 3; i++)
            {
                c = Over(c, petals[i], Cover((p - centres[i]).magnitude - 0.15f));
                c = Over(c, new Color(0.99f, 0.82f, 0.4f), Cover((p - centres[i]).magnitude - 0.045f));
            }
            return c;
        }

        static Color Pizza(Vector2 p)
        {
            var c = Color.clear;
            var a = new Vector2(0.5f, 0.1f);
            var b = new Vector2(0.16f, 0.78f);
            var d = new Vector2(0.84f, 0.78f);
            c = Over(c, new Color(0.98f, 0.8f, 0.4f), Cover(Triangle(p, a, b, d)));
            // Crust along the top edge.
            c = Over(c, new Color(0.82f, 0.52f, 0.24f), Cover(Segment(p, b + new Vector2(0.02f, 0.02f), d + new Vector2(-0.02f, 0.02f)) - 0.06f));
            var pepperoni = new Color(0.78f, 0.18f, 0.14f);
            foreach (var q in new[] { new Vector2(0.4f, 0.55f), new Vector2(0.6f, 0.58f), new Vector2(0.5f, 0.36f) })
                c = Over(c, pepperoni, Cover((p - q).magnitude - 0.065f) * Cover(Triangle(p, a, b, d)));
            return c;
        }

        static Color Wine(Vector2 p)
        {
            var c = Color.clear;
            var glass = new Color(0.42f, 0.08f, 0.16f);
            float body = RoundBox(p - new Vector2(0.5f, 0.33f), new Vector2(0.15f, 0.25f), 0.08f);
            float neck = RoundBox(p - new Vector2(0.5f, 0.72f), new Vector2(0.05f, 0.18f), 0.03f);
            float shoulder = (p - new Vector2(0.5f, 0.56f)).magnitude - 0.12f;
            float bottle = Mathf.Min(Mathf.Min(body, neck), shoulder);
            c = Over(c, glass, Cover(bottle));
            c = Over(c, new Color(0.95f, 0.87f, 0.68f), Cover(RoundBox(p - new Vector2(0.5f, 0.3f), new Vector2(0.11f, 0.09f), 0.01f)));
            c = Over(c, new Color(0.86f, 0.69f, 0.38f), Cover(RoundBox(p - new Vector2(0.5f, 0.86f), new Vector2(0.055f, 0.045f), 0.01f)));
            // Highlight down the left of the glass.
            c = Over(c, new Color(1f, 1f, 1f, 0.35f), Cover(RoundBox(p - new Vector2(0.4f, 0.4f), new Vector2(0.018f, 0.12f), 0.015f)));
            return c;
        }

        static float Cover(float distance) => Mathf.Clamp01(0.5f - distance * Size);

        static Color Over(Color under, Color over, float coverage)
        {
            float a = over.a * coverage;
            float outA = a + under.a * (1f - a);
            if (outA <= 0f) return Color.clear;
            var rgb = ((Vector4)over * a + (Vector4)under * under.a * (1f - a)) / outA;
            return new Color(rgb.x, rgb.y, rgb.z, outA);
        }

        static float Segment(Vector2 p, Vector2 a, Vector2 b)
        {
            var pa = p - a;
            var ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude;
        }

        static float RoundBox(Vector2 p, Vector2 half, float r)
        {
            var q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - half + Vector2.one * r;
            return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
        }

        /// <summary>Signed distance to a triangle (negative inside).</summary>
        static float Triangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d = Mathf.Min(Segment(p, a, b), Mathf.Min(Segment(p, b, c), Segment(p, c, a)));
            float s1 = Cross(b - a, p - a), s2 = Cross(c - b, p - b), s3 = Cross(a - c, p - c);
            bool inside = (s1 >= 0f && s2 >= 0f && s3 >= 0f) || (s1 <= 0f && s2 <= 0f && s3 <= 0f);
            return inside ? -d : d;
        }

        static float Cross(Vector2 u, Vector2 v) => u.x * v.y - u.y * v.x;
    }
}
