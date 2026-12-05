using System.Collections.Generic;
using NycGame.Look;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Turns a <see cref="DecorPlan"/> into objects. Repeated pieces share one mesh asset per piece (and variant),
    /// so hundreds of trees cost one small mesh in the build; one-off pieces (garland, plaza, fountain) get their own.
    /// </summary>
    public static class DecorBuilder
    {
        /// <summary>Wreaths, the canopy garland and the plaza tree.</summary>
        public static bool HolidayDecor = true;

        public const string Folder = CityBuilder.MeshFolder + "/Decor";
        public const int TreeVariants = 4;

        struct Piece
        {
            public Mesh mesh;
            public Material[] materials;
        }

        static readonly Dictionary<string, Piece> pieces = new Dictionary<string, Piece>();

        static Piece Shared(string name, System.Action<MatMesh> build)
        {
            if (pieces.TryGetValue(name, out var piece) && piece.mesh != null) return piece;
            var mm = new MatMesh();
            build(mm);
            var (mesh, materials) = mm.Build(name);
            piece = new Piece { mesh = PropLibrary.SaveMesh(mesh, $"{Folder}/{name}.asset"), materials = materials };
            pieces[name] = piece;
            return piece;
        }

        static GameObject Place(Piece piece, string name, Transform parent, Vector3 pos, float yaw, bool shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            go.AddComponent<MeshFilter>().sharedMesh = piece.mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = piece.materials;
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        static void Cull(GameObject go, float screen, params Renderer[] renderers)
        {
            var lod = go.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(screen, renderers.Length > 0 ? renderers : new Renderer[] { go.GetComponent<MeshRenderer>() }) });
            lod.RecalculateBounds();
        }

        static void Box(GameObject go, Vector3 center, Vector3 size)
        {
            var box = go.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
        }

        public static void Build(DecorPlan plan, Transform root, int seed)
        {
            pieces.Clear();
            System.IO.Directory.CreateDirectory(Folder);
            var decor = new GameObject("Decor").transform;
            decor.SetParent(root, false);
            Transform Group(string name) { var t = new GameObject(name).transform; t.SetParent(decor, false); return t; }
            var trees = Group("Trees");
            var furniture = Group("Furniture");
            var storefronts = Group("Storefronts");
            var plaza = Group("Plaza");

            treeSeed = seed;

            Vector2? fountain = null;
            foreach (var it in plan.items) if (it.kind == DecorKind.Fountain) fountain = it.pos;

            int index = 0;
            foreach (var it in plan.items)
            {
                index++;
                var pos = new Vector3(it.pos.x, it.y, it.pos.y);
                switch (it.kind)
                {
                    case DecorKind.Tree:
                        PlaceTree(trees, pos, (index * 47) % 360);
                        break;
                    case DecorKind.Bench:
                        PlaceBench(furniture, pos, it.yaw);
                        break;
                    case DecorKind.BikeRack:
                        Cull(Place(Shared("BikeRack", mm => StreetPieces.BikeRack(mm, Vector3.zero, 0f)), "BikeRack", furniture, pos, it.yaw, false), 0.015f);
                        break;
                    case DecorKind.Newsstand:
                    {
                        var go = Place(Shared("Newsstand", mm => StreetPieces.Newsstand(mm, Vector3.zero, 0f)), "Newsstand", furniture, pos, it.yaw, true);
                        Box(go, new Vector3(0f, 1.25f, 0f), new Vector3(2.4f, 2.5f, 1.1f));
                        Cull(go, 0.02f);
                        break;
                    }
                    case DecorKind.HotDogCart:
                    {
                        var go = Place(Shared("HotDogCart", mm => StreetPieces.HotDogCart(mm, Vector3.zero, 0f)), "HotDogCart", furniture, pos, it.yaw, true);
                        Box(go, new Vector3(0f, 0.55f, 0f), new Vector3(1.6f, 1.1f, 0.8f));
                        Cull(go, 0.02f);
                        break;
                    }
                    case DecorKind.CafeTable:
                        Cull(Place(Shared("CafeTable", mm => StreetPieces.CafeTable(mm, Vector3.zero, 0f)), "CafeTable", storefronts, pos, it.yaw, true), 0.015f);
                        break;
                    case DecorKind.Topiary:
                    {
                        var go = Place(Shared("Topiary", mm => DecoPieces.Topiary(mm, Vector3.zero)), "Topiary", storefronts, pos, it.yaw, true);
                        Box(go, new Vector3(0f, 0.25f, 0f), new Vector3(0.55f, 0.5f, 0.55f));
                        Cull(go, 0.012f);
                        break;
                    }
                    case DecorKind.Sconce:
                        Cull(Place(Shared("Sconce", mm => StreetPieces.Sconce(mm, Vector3.zero, 0f)), "Sconce", storefronts, pos, it.yaw, false), 0.01f);
                        break;
                    case DecorKind.Wreath:
                        if (HolidayDecor) Cull(Place(Shared("Wreath", mm => StreetPieces.Wreath(mm, Vector3.zero, 0f)), "Wreath", storefronts, pos, it.yaw, false), 0.01f);
                        break;
                    case DecorKind.Garland:
                        if (HolidayDecor) Place(Shared("Garland", mm => StreetPieces.Garland(mm, Vector3.zero, 0f, 13.2f, 4)), "Garland", storefronts, pos, it.yaw, false);
                        break;
                    case DecorKind.PlazaPaving:
                    {
                        var mm = new MatMesh();
                        StreetPieces.PlazaPaving(mm, it.pos, it.yaw, it.half, fountain);
                        mm.CreateObject("Paving", plaza, $"{Folder}/PlazaPaving.asset", castShadows: false);
                        break;
                    }
                    case DecorKind.Fountain:
                        BuildFountain(plaza, pos);
                        break;
                    case DecorKind.Lamp:
                    {
                        var go = (GameObject)PrefabUtility.InstantiatePrefab(PropLibrary.Get(Prop.StreetLamp), plaza);
                        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, it.yaw, 0f));
                        break;
                    }
                    case DecorKind.HolidayTree:
                        if (HolidayDecor)
                        {
                            var go = Place(Shared("HolidayTree", mm => StreetPieces.HolidayTree(mm, Vector3.zero, seed)), "HolidayTree", plaza, pos, it.yaw, true);
                            Box(go, new Vector3(0f, 0.3f, 0f), new Vector3(1.6f, 0.6f, 1.6f));
                        }
                        break;
                }
            }
            if (plan.skipped > 0) Debug.Log($"[NYC] Decor: {plan.items.Count} pieces placed, {plan.skipped} skipped where no legal spot was found");
        }

        static int treeSeed;

        /// <summary>Street tree with string lights, a far LOD and a trunk collider, sharing the city's tree meshes.</summary>
        public static GameObject PlaceTree(Transform parent, Vector3 pos, float yaw)
        {
            int v = Mathf.Abs(Mathf.RoundToInt(pos.x * 7f + pos.z * 13f)) % TreeVariants;
            int s = treeSeed * 7 + v;
            var go = new GameObject("Tree");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            var near = Place(Shared($"Tree_{v}", mm => StreetPieces.Tree(mm, Vector3.zero, s)), "Near", go.transform, pos, yaw, true);
            var far = Place(Shared("TreeFar", mm => StreetPieces.TreeFar(mm, Vector3.zero)), "Far", go.transform, pos, yaw, false);
            var lod = go.AddComponent<LODGroup>();
            lod.SetLODs(new[]
            {
                new LOD(0.05f, new Renderer[] { near.GetComponent<MeshRenderer>() }),
                new LOD(0.006f, new Renderer[] { far.GetComponent<MeshRenderer>() }),
            });
            lod.RecalculateBounds();
            var trunk = go.AddComponent<CapsuleCollider>();
            trunk.center = new Vector3(0f, 1.35f, 0f);
            trunk.radius = 0.15f;
            trunk.height = 2.7f;
            return go;
        }

        public static GameObject PlaceBench(Transform parent, Vector3 pos, float yaw)
        {
            var go = Place(Shared("Bench", mm => StreetPieces.Bench(mm, Vector3.zero, 0f)), "Bench", parent, pos, yaw, false);
            Box(go, new Vector3(0f, 0.45f, 0f), new Vector3(1.8f, 0.9f, 0.6f));
            Cull(go, 0.015f);
            return go;
        }

        /// <summary>Jet thrown from <paramref name="position"/> along <paramref name="direction"/>, arcing down under gravity.</summary>
        public static void ArcJet(Transform parent, string name, Vector3 position, Vector3 direction)
        {
            var ps = Particles(parent, name, position, StreetFurnitureBuilder.SteamMaterial(), 90);
            ps.transform.rotation = Quaternion.LookRotation(direction);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 0.88f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(5f, 5.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.13f);
            var emission = ps.emission;
            emission.rateOverTime = 80f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 2f;
            shape.radius = 0.02f;
        }

        public static void BuildFountain(Transform parent, Vector3 pos)
        {
            var go = Place(Shared("Fountain", mm => StreetPieces.Fountain(mm, Vector3.zero)), "Fountain", parent, pos, 0f, true);
            float d = StreetPieces.FountainRadius * 1.85f;
            Box(go, new Vector3(0f, 0.3f, 0f), new Vector3(d, 0.6f, d));
            var turned = new GameObject("Collider45");
            turned.transform.SetParent(go.transform, false);
            turned.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            Box(turned, new Vector3(0f, 0.3f, 0f), new Vector3(d, 0.6f, d));

            var water = Place(Shared("FountainWater", mm => StreetPieces.FountainWater(mm, Vector3.zero)), "Water", go.transform, pos, 0f, false);
            var scroller = water.AddComponent<TextureScroller>();
            var waterMaterial = MaterialLibrary.Get(Mat.FountainWater);
            scroller.tiling = waterMaterial.GetTextureScale("_BaseMap");

            var spray = StreetFurnitureBuilder.SteamMaterial();
            Jet(go.transform, "Jet", pos + Vector3.up * (StreetPieces.TopBowlY + 0.25f), spray);
            Curtain(go.transform, "UpperCurtain", pos + Vector3.up * (StreetPieces.TopBowlY + 0.04f), 0.62f, spray, 50);
            Curtain(go.transform, "LowerCurtain", pos + Vector3.up * (StreetPieces.BowlY + 0.05f), 1.27f, spray, 90);
        }

        static ParticleSystem Particles(Transform parent, string name, Vector3 position, Material material, int max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(-90f, 0f, 0f));
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new Color(0.85f, 0.95f, 1f, 0.5f);
            main.gravityModifier = 1f;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return ps;
        }

        /// <summary>Central jet rising about a metre and falling back into the top bowl.</summary>
        static void Jet(Transform parent, string name, Vector3 position, Material material)
        {
            var ps = Particles(parent, name, position, material, 120);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 4.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.18f);
            var emission = ps.emission;
            emission.rateOverTime = 110f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 4f;
            shape.radius = 0.03f;
        }

        /// <summary>Water spilling over a bowl lip all round and dropping to the tier below.</summary>
        static void Curtain(Transform parent, string name, Vector3 position, float radius, Material material, int rate)
        {
            var ps = Particles(parent, name, position, material, rate * 2);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.14f);
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;
            shape.radiusThickness = 0f;
        }
    }
}
