using NycGame.City;
using NycGame.Look;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Outdoor look for the City scene: fog, bloom tuning and the street-level reflection probes.
    /// Probes are baked later by <see cref="WorldBuilder"/> together with the interior ones.
    /// </summary>
    public static class LookSetup
    {
        public const float FogDensity = 0.0008f;
        public const float BloomThreshold = 1.1f, BloomIntensity = 0.6f, BloomScatter = 0.65f, BloomClamp = 40f;
        public static readonly Vector3 HeroProbeSize = new Vector3(400f, 250f, 400f);
        const float ProbeHeight = 30f, StreetOffset = 7f;

        /// <summary>
        /// Applies fog and bloom and creates the city probes under <paramref name="cityRoot"/>.
        /// Returns the probes ordered hero block first, so Medium quality keeps only that one.
        /// </summary>
        public static ReflectionProbe[] Apply(Transform cityRoot, Palette palette, Color horizon, VolumeProfile profile, CityGrid grid)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = FogDensity;
            RenderSettings.fogColor = Color.Lerp(horizon, palette.sun, 0.5f) * 0.85f;

            if (profile != null && profile.TryGet<Bloom>(out var bloom))
            {
                bloom.threshold.Override(BloomThreshold);
                bloom.intensity.Override(BloomIntensity);
                bloom.scatter.Override(BloomScatter);
                bloom.clamp.Override(BloomClamp);
            }

            var parent = new GameObject("CityProbes").transform;
            parent.SetParent(cityRoot, false);
            var hero = grid.HeroBlock;
            var heroRect = grid.BlockRect(hero.x, hero.y);
            var rowSize = new Vector3(HeroProbeSize.x, HeroProbeSize.y, heroRect.height + 40f);
            return new[]
            {
                Probe(parent, "City_Hero", heroRect, HeroProbeSize),
                Probe(parent, "City_RowNorth", grid.BlockRect(hero.x, hero.y + 1), rowSize),
                Probe(parent, "City_RowSouth", grid.BlockRect(hero.x, hero.y - 1), rowSize),
            };
        }

        /// <summary>Captures from over the block's south-west street corner (not inside a building); the box stays centred on the block.</summary>
        static ReflectionProbe Probe(Transform parent, string name, Rect block, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var capture = new Vector3(block.xMin - StreetOffset, ProbeHeight, block.yMin - StreetOffset);
            go.transform.position = capture;
            var probe = go.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Baked;
            probe.center = new Vector3(block.center.x, size.y * 0.5f, block.center.y) - capture;
            probe.size = size;
            probe.boxProjection = false;
            probe.importance = 1;
            probe.resolution = 128;
            return probe;
        }
    }
}
