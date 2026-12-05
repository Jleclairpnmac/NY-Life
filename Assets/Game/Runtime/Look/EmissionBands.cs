using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NycGame.Look
{
    /// <summary>
    /// The ignition ripple for URP Lit materials whose lit windows are baked into an emission map
    /// (curtain walls, distant blocks) and for light fittings. Each such material gets one runtime
    /// copy per distance band from the ignition origin; renderers in the scene are pointed at their
    /// band's copy, and each band's emission follows the ripple the way NycNight.hlsl does.
    /// The shared material assets are never touched. Facades are dark until the ripple passes; light
    /// fittings glow from the start; lamps and floodlights follow the lamp level until the ripple passes.
    /// </summary>
    public sealed class EmissionBands
    {
        public const int BandCount = 12;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        enum Kind { Facade, Light, Lamp }

        sealed class Source
        {
            public Kind kind;
            public Color baseLinear;
            public readonly Material[] bands = new Material[BandCount];
            public readonly float[] applied = new float[BandCount];
        }

        readonly Dictionary<Material, Source> sources = new Dictionary<Material, Source>();
        readonly List<(Renderer renderer, Material[] original)> touched = new List<(Renderer, Material[])>();
        float maxRadius = 1f;

        public EmissionBands(Material[] facade, Material[] lights, Material[] lamps)
        {
            Add(facade, Kind.Facade);
            Add(lights, Kind.Light);
            Add(lamps, Kind.Lamp);
        }

        void Add(Material[] list, Kind kind)
        {
            if (list == null) return;
            foreach (var m in list)
            {
                if (m == null || sources.ContainsKey(m) || !m.HasProperty(EmissionId)) continue;
                var source = new Source { kind = kind, baseLinear = m.GetColor(EmissionId).linear };
                for (int b = 0; b < BandCount; b++)
                {
                    source.bands[b] = new Material(m) { name = $"{m.name} (night band {b})" };
                    source.applied[b] = -1f;
                }
                sources[m] = source;
            }
        }

        /// <summary>Finds every renderer in <paramref name="scene"/> using a source material and bands it by distance from <paramref name="origin"/>.</summary>
        public void Bind(Scene scene, Vector3 origin, float radius)
        {
            maxRadius = Mathf.Max(radius, 1f);
            if (sources.Count == 0) return;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var shared = r.sharedMaterials;
                    foreach (var m in shared)
                        if (m != null && sources.ContainsKey(m)) { touched.Add((r, shared)); break; }
                }
            Rebind(origin);
        }

        /// <summary>Re-bands every renderer around a new origin.</summary>
        public void Rebind(Vector3 origin)
        {
            foreach (var (r, original) in touched)
            {
                if (r == null) continue;
                var bounds = r.bounds;
                int band = Band(bounds.size == Vector3.zero ? r.transform.position : bounds.center, origin);
                var mats = (Material[])original.Clone();
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] != null && sources.TryGetValue(mats[i], out var source)) mats[i] = source.bands[band];
                r.sharedMaterials = mats;
            }
            foreach (var source in sources.Values)
                for (int b = 0; b < BandCount; b++) source.applied[b] = -1f;
        }

        int Band(Vector3 p, Vector3 origin)
        {
            float d = new Vector2(p.x - origin.x, p.z - origin.z).magnitude;
            return Mathf.Clamp((int)(Mathf.Sqrt(d / maxRadius) * BandCount), 0, BandCount - 1);
        }

        /// <summary>Sets each band's emission for this moment; only colours that changed are written.</summary>
        public void Apply(in DaySample s, float radius, float edge, float time)
        {
            for (int b = 0; b < BandCount; b++)
            {
                float t = (b + 0.5f) / BandCount;
                float level = IgniteLevel(radius, edge, maxRadius * t * t, Mathf.Repeat(b * 0.618f, 1f), time);
                bool passed = level >= 0f;
                foreach (var source in sources.Values)
                {
                    float v;
                    switch (source.kind)
                    {
                        case Kind.Facade: v = passed ? level * (1f + s.windowBoost) : 0f; break;
                        case Kind.Light: v = passed ? level * (1f + s.windowBoost) : 1f; break;
                        default: v = passed ? level : s.lampLevel; break;
                    }
                    if (Mathf.Abs(v - source.applied[b]) < 1e-3f) continue;
                    source.applied[b] = v;
                    // Colour properties are gamma-converted on upload in a linear project: scale in linear.
                    source.bands[b].SetColor(EmissionId, (source.baseLinear * v).gamma);
                }
            }
        }

        /// <summary>The runtime copy of <paramref name="source"/> used for <paramref name="band"/>, or null.</summary>
        public Material BandMaterial(Material source, int band) =>
            source != null && sources.TryGetValue(source, out var s) ? s.bands[band] : null;

        /// <summary>
        /// C# twin of NycIgnite in NycNight.hlsl: -1 before the ripple reaches <paramref name="distance"/>,
        /// otherwise the brightness (stutter at the edge, overshoot, then 1).
        /// </summary>
        public static float IgniteLevel(float radius, float edge, float distance, float seed, float time)
        {
            float behind = radius - distance - seed * edge * 0.5f;
            if (behind <= 0f) return -1f;
            float k = Mathf.Clamp01(behind / Mathf.Max(edge, 1f));
            float flick = Hash(new Vector3(seed * 97f, Mathf.Floor(time * 24f), 3f)) >= 0.4f ? 1f : 0f;
            return Mathf.Lerp(flick, 1f, k * k) * (1f + 1.5f * (1f - k) * (1f - k));
        }

        static float Hash(Vector3 p)
        {
            p = new Vector3(Frac(p.x * 0.1031f), Frac(p.y * 0.1031f), Frac(p.z * 0.1031f));
            float d = Vector3.Dot(p, new Vector3(p.y + 33.33f, p.z + 33.33f, p.x + 33.33f));
            p += new Vector3(d, d, d);
            return Frac((p.x + p.y) * p.z);
        }

        static float Frac(float x) => x - Mathf.Floor(x);

        /// <summary>Points renderers back at the shared materials and destroys the copies.</summary>
        public void Restore()
        {
            foreach (var (r, original) in touched) if (r != null) r.sharedMaterials = original;
            touched.Clear();
            foreach (var source in sources.Values)
                foreach (var m in source.bands) if (m != null) Object.Destroy(m);
            sources.Clear();
        }
    }
}
