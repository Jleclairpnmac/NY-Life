using System.IO;
using NycGame.Audio;
using NycGame.Fx;
using UnityEditor;
using UnityEditor.Rendering.Universal.ShaderGUI;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Builds the finale's <see cref="Fireworks"/> and <see cref="EveningMusic"/> objects, plus the generated particle
    /// textures and the additive URP particle materials they reference. The materials are what keep the particle
    /// shader in the WebGL build; the particle systems themselves are created by <see cref="Fireworks"/> at runtime.
    /// </summary>
    public static class FireworksBuilder
    {
        const string TextureFolder = MaterialLibrary.GeneratedRoot + "/Textures";
        const string ParticleShader = "Universal Render Pipeline/Particles/Unlit";

        public static Fireworks Build(Transform parent)
        {
            var streak = SaveTexture("FireworkStreak", 16, 32, StreakAlpha);
            var star = GlowMaterial();
            var trail = AdditiveMaterial("FireworkTrail", streak);

            var go = new GameObject("Fireworks");
            go.transform.SetParent(parent, false);
            var fireworks = go.AddComponent<Fireworks>();
            SerializedTools.Set(fireworks, "starMaterial", star);
            SerializedTools.Set(fireworks, "trailMaterial", trail);

            var musicGo = new GameObject("EveningMusic");
            musicGo.transform.SetParent(parent, false);
            musicGo.AddComponent<EveningMusic>();   // RequireComponent adds the AudioSource
            var source = musicGo.GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            return fireworks;
        }

        /// <summary>Soft round glow with a hotter core, white with the shape in alpha.</summary>
        /// <summary>The soft additive glow material, shared by the fireworks' stars and the terrace fire bowl.</summary>
        public static Material GlowMaterial() => AdditiveMaterial("FireworkStar", SaveTexture("FireworkGlow", 64, 64, GlowAlpha));

        static float GlowAlpha(float u, float v)
        {
            float dx = u * 2f - 1f, dy = v * 2f - 1f, r2 = dx * dx + dy * dy;
            float a = Mathf.Exp(-r2 * 7f) * 0.75f + Mathf.Exp(-r2 * 45f) * 0.5f;
            return Mathf.Clamp01(a) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.7f, 1f, r2)));
        }

        /// <summary>Trail ribbon: u runs along the trail (constant), v across it (soft falloff to the edges).</summary>
        static float StreakAlpha(float u, float v)
        {
            float d = Mathf.Abs(v * 2f - 1f);
            return Mathf.Exp(-d * d * 5f) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.8f, 1f, d)));
        }

        static Texture2D SaveTexture(string name, int width, int height, System.Func<float, float, float> alpha)
        {
            string path = $"{TextureFolder}/{name}.png";
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = new Color(1f, 1f, 1f, alpha((x + 0.5f) / width, (y + 0.5f) / height));

            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.SetPixels(pixels);
            tex.Apply();
            Directory.CreateDirectory(TextureFolder);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;   // smooth gradients band when compressed
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>
        /// URP Particles/Unlit, Transparent + Additive (SrcAlpha, One), no depth write, both faces, multiply colour mode,
        /// soft particles and camera fading off. Keywords come from URP's own material setup, as the inspector does:
        /// _SURFACE_TYPE_TRANSPARENT on; _ALPHAPREMULTIPLY_ON, _ALPHAMODULATE_ON, _COLOROVERLAY_ON, _COLORCOLOR_ON,
        /// _COLORADDSUBDIFF_ON, _FLIPBOOKBLENDING_ON, _SOFTPARTICLES_ON, _FADING_ON and _DISTORTION_ON off; queue 3000.
        /// </summary>
        static Material AdditiveMaterial(string name, Texture2D texture)
        {
            string path = $"{MaterialLibrary.MaterialFolder}/{name}.mat";
            var shader = Shader.Find(ParticleShader);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool created = m == null;
            if (created) m = new Material(shader);
            else if (m.shader != shader) m.shader = shader;

            m.SetTexture("_BaseMap", texture);
            m.SetColor("_BaseColor", Color.white);   // HDR gain is set per renderer at runtime
            m.SetFloat("_Surface", (float)BaseShaderGUI.SurfaceType.Transparent);
            m.SetFloat("_Blend", (float)BaseShaderGUI.BlendMode.Additive);
            m.SetFloat("_Cull", (float)BaseShaderGUI.RenderFace.Both);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_AlphaClip", 0f);
            m.SetFloat("_ColorMode", 0f);             // multiply the texture by the particle colour
            m.SetFloat("_FlipbookBlending", 0f);
            m.SetFloat("_SoftParticlesEnabled", 0f);
            m.SetFloat("_CameraFadingEnabled", 0f);
            m.SetFloat("_DistortionEnabled", 0f);
            BaseShaderGUI.SetMaterialKeywords(m, null, ParticleGUI.SetMaterialKeywords);

            if (created)
            {
                Directory.CreateDirectory(MaterialLibrary.MaterialFolder);
                AssetDatabase.CreateAsset(m, path);
            }
            else EditorUtility.SetDirty(m);
            return m;
        }
    }
}
