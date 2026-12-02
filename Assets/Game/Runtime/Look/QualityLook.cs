using NycGame.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NycGame.Look
{
    /// <summary>
    /// Per-quality look toggles on top of the URP tier: interior-mapped windows, bloom, LOD bias,
    /// reflection probes and shop lights. Applied on start and whenever the settings change.
    /// </summary>
    public class QualityLook : MonoBehaviour
    {
        public const string InteriorOffKeyword = "_INTERIOR_OFF";
        public static readonly float[] LodBias = { 0.45f, 1f, 1.7f };

        public Volume volume;
        public ReflectionProbe[] cityProbes;
        public Light[] shopLights;
        public ReflectionProbe[] shopProbes;

        void Start()
        {
            GameServices.Settings.Changed += OnChanged;
            OnChanged();
        }

        void OnDestroy()
        {
            GameServices.Settings.Changed -= OnChanged;
            Shader.DisableKeyword(InteriorOffKeyword);
        }

        void OnChanged() => Apply(GameServices.Settings.Quality, volume != null ? volume.profile : null, cityProbes, shopLights, shopProbes);

        /// <summary>Level 0 = Low, 1 = Medium, 2 = High. <paramref name="profile"/> should be a runtime copy, not the asset.</summary>
        public static void Apply(int level, VolumeProfile profile, ReflectionProbe[] cityProbes, Light[] shopLights, ReflectionProbe[] shopProbes)
        {
            level = Mathf.Clamp(level, 0, LodBias.Length - 1);
            if (level == 0) Shader.EnableKeyword(InteriorOffKeyword);
            else Shader.DisableKeyword(InteriorOffKeyword);

            if (profile != null && profile.TryGet<Bloom>(out var bloom)) bloom.active = level > 0;
            QualitySettings.lodBias = LodBias[level];

            if (cityProbes != null)
            {
                int enabled = level == 0 ? 0 : level == 1 ? 1 : cityProbes.Length;
                for (int i = 0; i < cityProbes.Length; i++)
                    if (cityProbes[i] != null) cityProbes[i].enabled = i < enabled;
            }
            if (shopLights != null)
                foreach (var light in shopLights) if (light != null) light.enabled = level > 0;
            if (shopProbes != null)
                foreach (var probe in shopProbes) if (probe != null) probe.enabled = level == 2;
        }
    }
}
