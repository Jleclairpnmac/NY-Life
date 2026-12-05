using UnityEngine;

namespace NycGame.Look
{
    /// <summary>
    /// The terrace fire bowl: a small additive particle flame made at start-up and a point light that
    /// flickers, dim by day and full once the street lamps are on.
    /// </summary>
    public class FireBowl : MonoBehaviour
    {
        [SerializeField] Material flameMaterial;
        [SerializeField] Light fireLight;
        [SerializeField] float baseIntensity = 2.2f;
        float seed;

        void Start()
        {
            seed = Random.value * 100f;
            if (flameMaterial != null) MakeFlames();
        }

        void Update()
        {
            if (fireLight == null) return;
            float night = DayCycle.Instance != null ? DayCycle.Instance.LampLevel : 1f;
            fireLight.intensity = baseIntensity * Flicker(Time.time, seed) * Mathf.Lerp(0.3f, 1f, night);
        }

        /// <summary>Light flicker multiplier, always within 0.75 to 1.25.</summary>
        public static float Flicker(float time, float seed) =>
            1f + 0.17f * Mathf.Sin(time * 11.3f + seed) + 0.08f * Mathf.Sin(time * 23.7f + seed * 2.1f);

        void MakeFlames()
        {
            var go = new GameObject("Flames");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.up * 0.1f;
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.7f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(2.5f, 1.3f, 0.45f), new Color(2.5f, 1.8f, 0.7f));   // HDR so the flame blooms
            main.maxParticles = 60;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 45f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 8f;
            shape.radius = 0.32f;
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.4f, 0.1f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.15f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = flameMaterial;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            ps.Play();
        }
    }
}
