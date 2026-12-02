using System.IO;
using UnityEditor;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>Texture import configuration and PNG generation helpers for the world builders.</summary>
    public static class TextureTools
    {
        public enum Kind { Color, Linear, Normal }

        public static void Configure(string assetPath, Kind kind, int maxSize, int webMaxSize, bool readable = false)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            bool dirty = false;
            void Set<T>(T current, T wanted, System.Action<T> apply)
            {
                if (Equals(current, wanted)) return;
                apply(wanted);
                dirty = true;
            }

            var type = kind == Kind.Normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            Set(importer.textureType, type, v => importer.textureType = v);
            Set(importer.sRGBTexture, kind == Kind.Color, v => importer.sRGBTexture = v);
            Set(importer.maxTextureSize, maxSize, v => importer.maxTextureSize = v);
            Set(importer.isReadable, readable, v => importer.isReadable = v);
            Set(importer.mipmapEnabled, true, v => importer.mipmapEnabled = v);
            Set(importer.anisoLevel, 4, v => importer.anisoLevel = v);
            Set(importer.wrapMode, TextureWrapMode.Repeat, v => importer.wrapMode = v);
            Set(importer.textureCompression, readable ? TextureImporterCompression.Uncompressed : TextureImporterCompression.Compressed,
                v => importer.textureCompression = v);

            var web = importer.GetPlatformTextureSettings("WebGL");
            if (!web.overridden || web.maxTextureSize != webMaxSize)
            {
                web.overridden = true;
                web.maxTextureSize = webMaxSize;
                web.format = TextureImporterFormat.Automatic;
                importer.SetPlatformTextureSettings(web);
                dirty = true;
            }
            if (dirty) importer.SaveAndReimport();
        }

        /// <summary>Reads any image asset's pixels, making the source temporarily readable when needed.</summary>
        public static Color[] ReadPixels(string assetPath, out int width, out int height)
        {
            string ext = Path.GetExtension(assetPath).ToLowerInvariant();
            if (ext == ".png" || ext == ".jpg" || ext == ".jpeg")
            {
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                tex.LoadImage(File.ReadAllBytes(assetPath));
                width = tex.width;
                height = tex.height;
                var pixels = tex.GetPixels();
                Object.DestroyImmediate(tex);
                return pixels;
            }

            Configure(assetPath, Kind.Linear, 1024, 1024, readable: true);
            var asset = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            width = asset.width;
            height = asset.height;
            return asset.GetPixels();
        }

        public static Color Sample(Color[] pixels, int w, int h, float u, float v)
        {
            int x = Mathf.Clamp((int)(u * w), 0, w - 1);
            int y = Mathf.Clamp((int)(v * h), 0, h - 1);
            return pixels[y * w + x];
        }

        public static Texture2D Save(Color[] pixels, int width, int height, string assetPath, Kind kind, int maxSize, int webMaxSize)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false, kind != Kind.Color);
            tex.SetPixels(pixels);
            tex.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(assetPath));
            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            Configure(assetPath, kind, maxSize, webMaxSize);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        /// <summary>URP metallic/smoothness map: R = metallic, A = 1 - roughness.</summary>
        public static Texture2D BuildMetalSmoothness(string roughPath, string metalPath, string outPath, int size, float metalDefault = 0f)
        {
            var rough = ReadPixels(roughPath, out int rw, out int rh);
            Color[] metal = null;
            int mw = 0, mh = 0;
            if (!string.IsNullOrEmpty(metalPath) && File.Exists(metalPath)) metal = ReadPixels(metalPath, out mw, out mh);

            var result = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size, v = (y + 0.5f) / size;
                float r = Sample(rough, rw, rh, u, v).r;
                float m = metal != null ? Sample(metal, mw, mh, u, v).r : metalDefault;
                result[y * size + x] = new Color(m, m, m, 1f - r);
            }
            return Save(result, size, size, outPath, Kind.Linear, size, Mathf.Min(size, 1024));
        }

        /// <summary>Copies an opacity mask into the alpha channel of a color texture.</summary>
        public static Texture2D BuildColorWithAlpha(string colorPath, string alphaPath, string outPath, int size)
        {
            var color = ReadPixels(colorPath, out int cw, out int ch);
            var alpha = ReadPixels(alphaPath, out int aw, out int ah);
            var result = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size, v = (y + 0.5f) / size;
                var c = Sample(color, cw, ch, u, v);
                c.a = Sample(alpha, aw, ah, u, v).r;
                result[y * size + x] = c;
            }
            return Save(result, size, size, outPath, Kind.Color, size, Mathf.Min(size, 1024));
        }
    }
}
