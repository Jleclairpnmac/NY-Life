using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Generates the textures no free asset provides well: windows, storefronts, curtain walls and the
    /// distant-skyline facades. Color textures carry smoothness in alpha.
    /// </summary>
    public static class ProceduralTextures
    {
        public const string Folder = "Assets/Game/Generated/Textures";

        static readonly Color Frame = new Color(0.82f, 0.8f, 0.75f, 0.35f);
        static readonly Color DarkFrame = new Color(0.07f, 0.07f, 0.075f, 0.55f);

        /// <summary>Double-hung window: painted frame, central meeting rail, dark reflective glass.</summary>
        public static Texture2D Window(string name, Color glassTop, Color glassBottom, bool lit, out Texture2D emission)
        {
            const int w = 128, h = 256;
            var color = new Color[w * h];
            var emit = new Color[w * h];
            var rng = new System.Random(name.GetHashCode());
            float blinds = lit ? (float)rng.NextDouble() * 0.35f : 0f;

            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w, v = (y + 0.5f) / h;
                bool frame = u < 0.07f || u > 0.93f || v < 0.05f || v > 0.95f || Mathf.Abs(v - 0.53f) < 0.025f || Mathf.Abs(u - 0.5f) < 0.012f;
                Color c, e = Color.black;
                if (frame) c = Frame;
                else
                {
                    c = Color.Lerp(glassBottom, glassTop, v);
                    if (lit && v > 1f - blinds)
                    {
                        float slat = Mathf.Repeat(v * 60f, 1f) < 0.25f ? 0.85f : 1f;
                        c = new Color(0.95f, 0.88f, 0.74f) * slat;
                    }
                    c.a = 0.93f;
                    if (lit) e = c;
                }
                color[y * w + x] = c;
                emit[y * w + x] = new Color(e.r, e.g, e.b, 1f);
            }

            var tex = TextureTools.Save(color, w, h, $"{Folder}/{name}.png", TextureTools.Kind.Color, 256, 256);
            emission = lit ? TextureTools.Save(emit, w, h, $"{Folder}/{name}_e.png", TextureTools.Kind.Color, 256, 256) : null;
            return tex;
        }

        /// <summary>Shop window: dark metal frame, transom, warmly lit interior with shelves.</summary>
        public static Texture2D Storefront(out Texture2D emission)
        {
            const int s = 256;
            var color = new Color[s * s];
            var emit = new Color[s * s];
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float u = (x + 0.5f) / s, v = (y + 0.5f) / s;
                bool frame = u < 0.035f || u > 0.965f || v < 0.12f || v > 0.97f || Mathf.Abs(v - 0.78f) < 0.015f || Mathf.Abs(u - 0.5f) < 0.01f;
                Color c, e = Color.black;
                if (frame) c = DarkFrame;
                else if (v > 0.78f)
                {
                    c = new Color(0.9f, 0.82f, 0.66f, 0.9f);
                    e = c * 0.8f;
                }
                else
                {
                    float shelf = Mathf.Repeat(v * 6f, 1f) < 0.06f ? 0.55f : 1f;
                    float vignette = 1f - Mathf.Pow(Mathf.Abs(u - 0.5f) * 2f, 3f) * 0.4f;
                    var interior = Color.Lerp(new Color(0.55f, 0.36f, 0.22f), new Color(1f, 0.82f, 0.58f), v) * shelf * vignette;
                    c = new Color(interior.r, interior.g, interior.b, 0.93f);
                    e = c;
                }
                color[y * s + x] = c;
                emit[y * s + x] = new Color(e.r, e.g, e.b, 1f);
            }
            var tex = TextureTools.Save(color, s, s, $"{Folder}/storefront.png", TextureTools.Kind.Color, 256, 256);
            emission = TextureTools.Save(emit, s, s, $"{Folder}/storefront_e.png", TextureTools.Kind.Color, 256, 256);
            return tex;
        }

        /// <summary>
        /// Curtain wall atlas of 8 bays x 8 floors. Each cell is glass with a spandrel panel at its base;
        /// a random share of cells glow as lit offices.
        /// </summary>
        public static Texture2D CurtainWall(string name, Color glass, Color spandrel, float litShare, int seed, out Texture2D emission)
        {
            const int s = 1024, cells = 8, cell = s / cells;
            var color = new Color[s * s];
            var emit = new Color[s * s];
            var rng = new System.Random(seed);
            var lit = new bool[cells, cells];
            var warm = new bool[cells, cells];
            for (int cy = 0; cy < cells; cy++)
            for (int cx = 0; cx < cells; cx++)
            {
                lit[cx, cy] = rng.NextDouble() < litShare;
                warm[cx, cy] = rng.NextDouble() < 0.6;
            }

            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                int cx = x / cell, cy = y / cell;
                float u = (x % cell + 0.5f) / cell, v = (y % cell + 0.5f) / cell;
                bool mullion = u < 0.03f || u > 0.97f;
                bool transom = v < 0.02f || Mathf.Abs(v - 0.28f) < 0.012f;
                Color c, e = Color.black;
                if (mullion || transom) c = new Color(0.16f, 0.17f, 0.18f, 0.6f);
                else if (v < 0.28f) c = new Color(spandrel.r, spandrel.g, spandrel.b, 0.75f);
                else
                {
                    float streak = Mathf.PerlinNoise(x * 0.004f + seed, y * 0.02f) * 0.12f;
                    c = Color.Lerp(glass * 0.75f, glass * 1.15f, (v - 0.28f) / 0.72f) + new Color(streak, streak, streak) * 0.3f;
                    c.a = 0.96f;
                    if (lit[cx, cy])
                    {
                        var interior = warm[cx, cy] ? new Color(1f, 0.82f, 0.56f) : new Color(0.85f, 0.92f, 1f);
                        float ceiling = Mathf.Lerp(0.55f, 1f, (v - 0.28f) / 0.72f);
                        e = interior * ceiling;
                        c = Color.Lerp(c, e, 0.6f);
                        c.a = 0.9f;
                    }
                }
                color[y * s + x] = c;
                emit[y * s + x] = new Color(e.r, e.g, e.b, 1f);
            }
            var tex = TextureTools.Save(color, s, s, $"{Folder}/{name}.png", TextureTools.Kind.Color, 1024, 1024);
            emission = TextureTools.Save(emit, s, s, $"{Folder}/{name}_e.png", TextureTools.Kind.Color, 1024, 512);
            return tex;
        }

        /// <summary>Distant-building facade atlas, 8 bays x 8 floors: tinted wall, punched windows, some lit.</summary>
        public static Texture2D FarFacade(string name, Color wall, float windowWidth, float litShare, int seed, out Texture2D emission)
        {
            const int s = 512, cells = 8, cell = s / cells;
            var color = new Color[s * s];
            var emit = new Color[s * s];
            var rng = new System.Random(seed);
            var lit = new float[cells, cells];
            for (int cy = 0; cy < cells; cy++)
            for (int cx = 0; cx < cells; cx++)
                lit[cx, cy] = rng.NextDouble() < litShare ? 0.6f + 0.4f * (float)rng.NextDouble() : 0f;

            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                int cx = x / cell, cy = y / cell;
                float u = (x % cell + 0.5f) / cell, v = (y % cell + 0.5f) / cell;
                float noise = (Mathf.PerlinNoise(x * 0.05f + seed, y * 0.05f) - 0.5f) * 0.12f;
                bool window = Mathf.Abs(u - 0.5f) < windowWidth * 0.5f && v > 0.25f && v < 0.85f;
                Color c, e = Color.black;
                if (window)
                {
                    c = new Color(0.07f, 0.085f, 0.1f, 0.9f);
                    if (lit[cx, cy] > 0f)
                    {
                        e = new Color(1f, 0.8f, 0.55f) * lit[cx, cy];
                        c = new Color(e.r, e.g, e.b, 0.8f);
                    }
                }
                else c = new Color(wall.r + noise, wall.g + noise, wall.b + noise, 0.15f);
                color[y * s + x] = c;
                emit[y * s + x] = new Color(e.r, e.g, e.b, 1f);
            }
            var tex = TextureTools.Save(color, s, s, $"{Folder}/{name}.png", TextureTools.Kind.Color, 512, 512);
            emission = TextureTools.Save(emit, s, s, $"{Folder}/{name}_e.png", TextureTools.Kind.Color, 512, 256);
            return tex;
        }
    }
}
