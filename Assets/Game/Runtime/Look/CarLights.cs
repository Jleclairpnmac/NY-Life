using System.Collections.Generic;
using NycGame.Life;
using UnityEngine;
using UnityEngine.Rendering;

namespace NycGame.Look
{
    /// <summary>
    /// Head and tail lights for the pooled traffic cars. The first time a car GameObject shows up in the
    /// traffic sim it gets a NightGlow child (headlight halos and beam, tail lights and a red glow on
    /// the road behind), built once per car model from its mesh bounds. Brightness and the ignition
    /// ripple come from the shader globals; this only switches the renderers on with the evening.
    /// </summary>
    public class CarLights : MonoBehaviour
    {
        public Material glow;

        CityLife life;
        float nextSearch;
        bool shown;
        readonly HashSet<GameObject> attached = new HashSet<GameObject>();
        readonly List<Renderer> lights = new List<Renderer>();
        readonly Dictionary<Mesh, Mesh> meshes = new Dictionary<Mesh, Mesh>();

        void LateUpdate()
        {
            if (glow == null) return;
            if (life == null)
            {
                if (Time.unscaledTime < nextSearch) return;
                nextSearch = Time.unscaledTime + 1f;
                life = FindAnyObjectByType<CityLife>();
                if (life == null) return;
            }

            var day = DayCycle.Instance;
            bool on = day != null && day.CarLevel > 0f;
            if (on != shown)
            {
                shown = on;
                foreach (var r in lights) if (r != null) r.enabled = on;
            }
            if (!on || life.Traffic == null) return;
            foreach (var car in life.Traffic.Cars)
                if (car.tag is GameObject go && go != null && attached.Add(go)) Attach(go);
        }

        void Attach(GameObject car)
        {
            var filter = car.GetComponent<MeshFilter>();
            if (filter == null) filter = car.GetComponentInChildren<MeshFilter>();
            if (filter == null || filter.sharedMesh == null) return;
            if (!meshes.TryGetValue(filter.sharedMesh, out var mesh))
                meshes[filter.sharedMesh] = mesh = Build(filter.sharedMesh.bounds, filter.sharedMesh.name);

            var go = new GameObject("NightLights");
            go.transform.SetParent(filter.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = glow;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.enabled = shown;
            lights.Add(r);
        }

        /// <summary>Lights for a car whose mesh faces +Z with its wheels on y = bounds.min.y.</summary>
        public static Mesh Build(Bounds b, string name)
        {
            var m = new NightGlowMesh();
            const NightGlowMesh.Group car = NightGlowMesh.Group.Car;
            float front = b.max.z, rear = b.min.z, halfW = b.extents.x, ground = b.min.y + 0.03f;
            float y = b.min.y + Mathf.Clamp(b.size.y * 0.38f, 0.5f, 0.9f);
            float seed = Mathf.Repeat(b.size.z * 0.37f + b.size.x * 0.71f, 1f);
            var head = new Color(1f, 0.93f, 0.8f);
            var tail = new Color(1f, 0.06f, 0.03f);
            var center = new Vector3(b.center.x, y, b.center.z);

            for (int side = -1; side <= 1; side += 2)
            {
                m.Halo(new Vector3(side * Mathf.Max(halfW - 0.3f, 0.2f), y, front + 0.05f), 0.55f, head, 2.2f, 0.25f, car, seed);
                m.Halo(new Vector3(side * Mathf.Max(halfW - 0.25f, 0.2f), y, rear - 0.05f), 0.38f, tail, 1.6f, 0.2f, car, seed);
            }
            // Headlight beam on the road: narrow at the bumper, 6 m wide 15 m ahead.
            m.Quad(new Vector3(-1.1f, ground, front + 0.3f), new Vector3(1.1f, ground, front + 0.3f),
                new Vector3(3f, ground, front + 15f), new Vector3(-3f, ground, front + 15f),
                new Vector2(-1f, 0f), new Vector2(1f, 1f), NightGlowMesh.Kind.Beam, car, 0f, center, seed, head, 0.32f);
            // Red glow on the road behind.
            m.Quad(new Vector3(-1.6f, ground, rear - 2.8f), new Vector3(1.6f, ground, rear - 2.8f),
                new Vector3(1.6f, ground, rear + 0.4f), new Vector3(-1.6f, ground, rear + 0.4f),
                new Vector2(-1f, -1f), new Vector2(1f, 1f), NightGlowMesh.Kind.Pool, car, 0f, center, seed, tail, 0.12f);

            var mesh = m.Fill(new Mesh());
            mesh.name = $"{name}_NightLights";
            return mesh;
        }

        void OnDestroy()
        {
            foreach (var mesh in meshes.Values) if (mesh != null) Destroy(mesh);
        }
    }
}
