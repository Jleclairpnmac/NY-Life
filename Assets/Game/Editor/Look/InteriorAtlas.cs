using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Generated textures for the interior-mapped windows (room back walls and colours), shop signs and painted
    /// wall ads. Room cells 0–7 are apartments, 8–11 offices, 12–15 shops.
    /// </summary>
    public static class InteriorAtlas
    {
        public const int Cells = 16;
        public static readonly string[] SignNames =
        {
            "DELI", "PIZZA", "PHARMACY", "COFFEE", "BAGELS", "DRY CLEANERS", "NAIL SALON", "WINE & LIQUOR",
            "HARDWARE", "FLORIST", "BAKERY", "BOUTIQUE", "OPTICAL", "BAR", "LAUNDROMAT", "THAI FOOD",
        };

        static string Folder => ProceduralTextures.Folder;

        static readonly Color[] Walls =
        {
            new Color(0.78f, 0.72f, 0.62f), new Color(0.62f, 0.66f, 0.70f), new Color(0.80f, 0.76f, 0.70f), new Color(0.55f, 0.42f, 0.34f),
            new Color(0.70f, 0.74f, 0.66f), new Color(0.86f, 0.82f, 0.74f), new Color(0.48f, 0.52f, 0.58f), new Color(0.74f, 0.60f, 0.50f),
            new Color(0.82f, 0.82f, 0.80f), new Color(0.72f, 0.74f, 0.76f), new Color(0.80f, 0.78f, 0.72f), new Color(0.66f, 0.68f, 0.70f),
            new Color(0.90f, 0.88f, 0.84f), new Color(0.84f, 0.80f, 0.70f), new Color(0.40f, 0.30f, 0.24f), new Color(0.88f, 0.86f, 0.82f),
        };

        static readonly Color[] Floors =
        {
            new Color(0.42f, 0.28f, 0.18f), new Color(0.50f, 0.36f, 0.24f), new Color(0.36f, 0.24f, 0.16f), new Color(0.30f, 0.22f, 0.18f),
            new Color(0.46f, 0.34f, 0.22f), new Color(0.52f, 0.40f, 0.28f), new Color(0.34f, 0.30f, 0.28f), new Color(0.44f, 0.30f, 0.20f),
            new Color(0.32f, 0.33f, 0.36f), new Color(0.28f, 0.30f, 0.34f), new Color(0.36f, 0.36f, 0.38f), new Color(0.30f, 0.32f, 0.30f),
            new Color(0.70f, 0.70f, 0.68f), new Color(0.62f, 0.56f, 0.48f), new Color(0.24f, 0.18f, 0.14f), new Color(0.66f, 0.64f, 0.60f),
        };

        /// <summary>1024² atlas of 4×4 room back walls; alpha marks the mid-room furniture silhouette layer.</summary>
        public static Texture2D Rooms()
        {
            const int cell = 256, size = cell * 4;
            var px = new Color[size * size];
            for (int i = 0; i < Cells; i++)
            {
                var rng = new System.Random(1000 + i * 17);
                int ox = (i % 4) * cell, oy = (i / 4) * cell;
                var wall = Walls[i];
                bool office = i >= 8 && i < 12, shop = i >= 12;

                for (int y = 0; y < cell; y++)
                for (int x = 0; x < cell; x++)
                {
                    float u = x / (float)cell, v = y / (float)cell;
                    var c = wall * Mathf.Lerp(0.8f, 1.05f, v);
                    if (v < 0.08f) c = wall * 0.55f;
                    px[(oy + y) * size + ox + x] = new Color(c.r, c.g, c.b, 0f);
                }

                void Rect(float u0, float v0, float u1, float v1, Color c, bool mid)
                {
                    for (int y = (int)(v0 * cell); y < (int)(v1 * cell); y++)
                    for (int x = (int)(u0 * cell); x < (int)(u1 * cell); x++)
                    {
                        if (x < 0 || y < 0 || x >= cell || y >= cell) continue;
                        int k = (oy + y) * size + ox + x;
                        if (mid) px[k].a = 1f;
                        else px[k] = new Color(c.r, c.g, c.b, px[k].a);
                    }
                }

                float R(float a, float b) => a + (b - a) * (float)rng.NextDouble();

                if (shop)
                {
                    for (int s = 0; s < 4; s++) Rect(0.05f, 0.18f + s * 0.18f, 0.95f, 0.2f + s * 0.18f, wall * 0.5f, false);
                    for (int s = 0; s < 3; s++)
                    for (int b = 0; b < 12; b++)
                    {
                        var goods = Color.HSVToRGB((float)rng.NextDouble(), 0.6f, 0.8f);
                        float u0 = 0.06f + b * 0.075f;
                        Rect(u0, 0.2f + s * 0.18f, u0 + 0.06f, 0.2f + s * 0.18f + R(0.06f, 0.12f), goods, false);
                    }
                    Rect(0.1f, 0f, 0.9f, 0.32f, Color.black, true);
                    continue;
                }

                if (office)
                {
                    Rect(0.08f, 0.55f, 0.92f, 0.62f, wall * 0.9f, false);
                    for (int k = 0; k < 3; k++) { float u0 = 0.08f + k * 0.3f; Rect(u0, 0f, u0 + 0.22f, 0.3f, Color.black, true); Rect(u0 + 0.05f, 0.3f, u0 + 0.17f, 0.42f, Color.black, true); }
                    Rect(0.1f, 0.85f, 0.9f, 0.88f, new Color(1f, 1f, 0.95f), false);
                    continue;
                }

                float frameU = R(0.15f, 0.6f);
                Rect(frameU, 0.5f, frameU + R(0.15f, 0.28f), 0.75f, Color.HSVToRGB((float)rng.NextDouble(), 0.4f, 0.5f), false);
                if (rng.NextDouble() < 0.5) Rect(R(0.7f, 0.82f), 0.08f, 0.95f, 0.7f, wall * 0.6f, false);
                float sofa = R(0.05f, 0.4f);
                Rect(sofa, 0f, sofa + 0.45f, 0.22f, Color.black, true);
                Rect(sofa, 0.22f, sofa + 0.08f, 0.32f, Color.black, true);
                Rect(sofa + 0.37f, 0.22f, sofa + 0.45f, 0.32f, Color.black, true);
                if (rng.NextDouble() < 0.6) { float lamp = R(0.7f, 0.9f); Rect(lamp, 0f, lamp + 0.02f, 0.5f, Color.black, true); Rect(lamp - 0.04f, 0.5f, lamp + 0.06f, 0.6f, Color.black, true); }
                if (rng.NextDouble() < 0.5) { float plant = R(0.0f, 0.1f); Rect(plant, 0f, plant + 0.08f, 0.35f, Color.black, true); }
            }
            return TextureTools.Save(px, size, size, $"{Folder}/InteriorRooms.png", TextureTools.Kind.Color, 1024, 1024);
        }

        /// <summary>16×4 colours per room: wall, floor, ceiling, light tint.</summary>
        public static Texture2D Palette()
        {
            var px = new Color[Cells * 4];
            for (int i = 0; i < Cells; i++)
            {
                px[i] = Walls[i];
                px[Cells + i] = Floors[i];
                px[Cells * 2 + i] = Color.Lerp(Walls[i], Color.white, 0.6f);
                bool office = i >= 8 && i < 12;
                px[Cells * 3 + i] = office ? new Color(0.92f, 0.96f, 1f) : i >= 12 ? new Color(1f, 0.93f, 0.8f) : new Color(1f, 0.8f, 0.55f);
            }
            var tex = TextureTools.Save(px, Cells, 4, $"{Folder}/InteriorPalette.png", TextureTools.Kind.Color, 16, 16);
            var importer = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath($"{Folder}/InteriorPalette.png");
            if (importer.filterMode != FilterMode.Point || importer.mipmapEnabled || importer.textureCompression != UnityEditor.TextureImporterCompression.Uncompressed)
            {
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.textureCompression = UnityEditor.TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>($"{Folder}/InteriorPalette.png");
        }

        /// <summary>1024×512 atlas of 4×4 shop sign boards (256×128 each) with light lettering and a coloured border.</summary>
        public static Texture2D Signs()
        {
            const int cw = 256, ch = 128, w = cw * 4, h = ch * 4;
            var px = new Color[w * h];
            for (int i = 0; i < Cells; i++)
            {
                int ox = (i % 4) * cw, oy = (i / 4) * ch;
                var board = Color.HSVToRGB(i * 0.137f % 1f, 0.55f, 0.22f);
                var border = Color.HSVToRGB(i * 0.137f % 1f, 0.7f, 0.85f);
                for (int y = 0; y < ch; y++)
                for (int x = 0; x < cw; x++)
                {
                    bool edge = x < 6 || y < 6 || x >= cw - 6 || y >= ch - 6;
                    px[(oy + y) * w + ox + x] = edge ? border : board;
                }
                string name = SignNames[i];
                int scale = name.Length <= 10 ? 4 : 3;
                int textW = name.Length * 6 * scale - scale;
                int tx = ox + (cw - textW) / 2, ty = oy + (ch - 7 * scale) / 2;
                for (int c = 0; c < name.Length; c++)
                {
                    var glyph = Glyph(name[c]);
                    for (int row = 0; row < 7; row++)
                    for (int col = 0; col < 5; col++)
                    {
                        if ((glyph[row] >> (4 - col) & 1) == 0) continue;
                        for (int sy = 0; sy < scale; sy++)
                        for (int sx = 0; sx < scale; sx++)
                            px[(ty + (6 - row) * scale + sy) * w + tx + c * 6 * scale + col * scale + sx] = new Color(1f, 0.96f, 0.88f);
                    }
                }
            }
            return TextureTools.Save(px, w, h, $"{Folder}/ShopSigns.png", TextureTools.Kind.Color, 1024, 1024);
        }

        /// <summary>1024×512 atlas of 4×2 faded painted wall ads (256² each).</summary>
        public static Texture2D Murals()
        {
            const int cell = 256, w = cell * 4, h = cell * 2;
            var px = new Color[w * h];
            for (int i = 0; i < 8; i++)
            {
                var rng = new System.Random(500 + i * 31);
                int ox = (i % 4) * cell, oy = (i / 4) * cell;
                var bg = Color.HSVToRGB((float)rng.NextDouble(), 0.45f, 0.55f);
                var ink = (float)rng.NextDouble() < 0.5f ? new Color(0.92f, 0.88f, 0.78f) : Color.HSVToRGB((float)rng.NextDouble(), 0.6f, 0.35f);
                int bars = rng.Next(2, 5);
                for (int y = 0; y < cell; y++)
                for (int x = 0; x < cell; x++)
                {
                    float u = x / (float)cell, v = y / (float)cell;
                    var c = bg;
                    float band = v * bars;
                    float inBand = band - Mathf.Floor(band);
                    if (inBand > 0.3f && inBand < 0.7f && u > 0.08f && u < 0.92f && Mathf.Repeat(u * (6 + i), 1f) < 0.82f) c = ink;
                    float wear = Mathf.PerlinNoise((ox + x) * 0.03f, (oy + y) * 0.03f);
                    c = Color.Lerp(c, new Color(0.45f, 0.32f, 0.26f), Mathf.Clamp01(wear * 0.9f - 0.2f));
                    px[(oy + y) * w + ox + x] = new Color(c.r, c.g, c.b, 0.1f);
                }
            }
            return TextureTools.Save(px, w, h, $"{Folder}/WallMurals.png", TextureTools.Kind.Color, 1024, 1024);
        }

        static int[] Glyph(char c)
        {
            switch (c)
            {
                case 'A': return new[] { 0b01110, 0b10001, 0b10001, 0b11111, 0b10001, 0b10001, 0b10001 };
                case 'B': return new[] { 0b11110, 0b10001, 0b10001, 0b11110, 0b10001, 0b10001, 0b11110 };
                case 'C': return new[] { 0b01110, 0b10001, 0b10000, 0b10000, 0b10000, 0b10001, 0b01110 };
                case 'D': return new[] { 0b11110, 0b10001, 0b10001, 0b10001, 0b10001, 0b10001, 0b11110 };
                case 'E': return new[] { 0b11111, 0b10000, 0b10000, 0b11110, 0b10000, 0b10000, 0b11111 };
                case 'F': return new[] { 0b11111, 0b10000, 0b10000, 0b11110, 0b10000, 0b10000, 0b10000 };
                case 'G': return new[] { 0b01110, 0b10001, 0b10000, 0b10111, 0b10001, 0b10001, 0b01111 };
                case 'H': return new[] { 0b10001, 0b10001, 0b10001, 0b11111, 0b10001, 0b10001, 0b10001 };
                case 'I': return new[] { 0b01110, 0b00100, 0b00100, 0b00100, 0b00100, 0b00100, 0b01110 };
                case 'K': return new[] { 0b10001, 0b10010, 0b10100, 0b11000, 0b10100, 0b10010, 0b10001 };
                case 'L': return new[] { 0b10000, 0b10000, 0b10000, 0b10000, 0b10000, 0b10000, 0b11111 };
                case 'M': return new[] { 0b10001, 0b11011, 0b10101, 0b10101, 0b10001, 0b10001, 0b10001 };
                case 'N': return new[] { 0b10001, 0b11001, 0b10101, 0b10011, 0b10001, 0b10001, 0b10001 };
                case 'O': return new[] { 0b01110, 0b10001, 0b10001, 0b10001, 0b10001, 0b10001, 0b01110 };
                case 'P': return new[] { 0b11110, 0b10001, 0b10001, 0b11110, 0b10000, 0b10000, 0b10000 };
                case 'Q': return new[] { 0b01110, 0b10001, 0b10001, 0b10001, 0b10101, 0b10010, 0b01101 };
                case 'R': return new[] { 0b11110, 0b10001, 0b10001, 0b11110, 0b10100, 0b10010, 0b10001 };
                case 'S': return new[] { 0b01111, 0b10000, 0b10000, 0b01110, 0b00001, 0b00001, 0b11110 };
                case 'T': return new[] { 0b11111, 0b00100, 0b00100, 0b00100, 0b00100, 0b00100, 0b00100 };
                case 'U': return new[] { 0b10001, 0b10001, 0b10001, 0b10001, 0b10001, 0b10001, 0b01110 };
                case 'W': return new[] { 0b10001, 0b10001, 0b10001, 0b10101, 0b10101, 0b10101, 0b01010 };
                case 'Y': return new[] { 0b10001, 0b10001, 0b01010, 0b00100, 0b00100, 0b00100, 0b00100 };
                case 'Z': return new[] { 0b11111, 0b00001, 0b00010, 0b00100, 0b01000, 0b10000, 0b11111 };
                case '&': return new[] { 0b01100, 0b10010, 0b10100, 0b01000, 0b10101, 0b10010, 0b01101 };
                default: return new int[7];
            }
        }
    }
}
