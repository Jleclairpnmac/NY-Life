using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace NycGame.EditorTools
{
    public enum Prop { StreetLamp, Hydrant, TrashCan, Planter, PottedPlant, Sofa, CoffeeTable, BarStool, LoungeChair }

    /// <summary>
    /// Turns the Poly Haven FBX files into clean prefabs: chosen parts merged into one mesh (one submesh per
    /// material), pivot at the base center, scaled to a target height, URP materials built from the
    /// model's texture set, a box collider, and an LOD group that culls the prop at distance.
    /// </summary>
    public static class PropLibrary
    {
        const string ModelRoot = "Assets/ThirdParty/PolyHaven/Models";
        const string PrefabFolder = MaterialLibrary.GeneratedRoot + "/Props";
        const string MeshFolder = MaterialLibrary.GeneratedRoot + "/Meshes";
        const string PropMaterialFolder = MaterialLibrary.GeneratedRoot + "/Materials/Props";

        class Spec
        {
            public string model;
            public float height;
            public float cullScreen;
            public bool collider = true;
            public bool castShadows;
            public System.Func<string, bool> include = _ => true;
        }

        // The street props are repeated hundreds of times, so they skip shadows and cull early; the lamp is
        // modeled procedurally because the Poly Haven lamp is ~30k triangles.
        static readonly Dictionary<Prop, Spec> Specs = new Dictionary<Prop, Spec>
        {
            [Prop.StreetLamp] = new Spec { height = 4.6f, cullScreen = 0.03f },
            [Prop.Hydrant] = new Spec { model = "fire_hydrant", height = 0.8f, cullScreen = 0.04f, include = n => !n.Contains("aged") },
            [Prop.TrashCan] = new Spec { model = "metal_trash_can", height = 0.91f, cullScreen = 0.03f, include = n => !n.Contains("rust") && !n.Contains("lid") },
            [Prop.Planter] = new Spec { model = "planter_box_01", height = 0.6f, cullScreen = 0.02f },
            [Prop.PottedPlant] = new Spec { model = "potted_plant_02", height = 1.25f, cullScreen = 0.01f, collider = false, castShadows = true, include = n => !n.Contains("dirt") },
            [Prop.Sofa] = new Spec { model = "sofa_03", height = 0.9f, cullScreen = 0.01f, castShadows = true },
            [Prop.CoffeeTable] = new Spec { model = "modern_coffee_table_01", height = 0.4f, cullScreen = 0.01f, castShadows = true },
            [Prop.BarStool] = new Spec { model = "bar_chair_round_01", height = 0.78f, cullScreen = 0.01f, castShadows = true },
            [Prop.LoungeChair] = new Spec { model = "mid_century_lounge_chair", height = 0.95f, cullScreen = 0.01f, castShadows = true },
        };

        public static GameObject Get(Prop prop)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/{prop}.prefab");
            return prefab != null ? prefab : Build(prop);
        }

        public static void RebuildAll()
        {
            foreach (Prop prop in System.Enum.GetValues(typeof(Prop))) Build(prop);
            AssetDatabase.SaveAssets();
        }

        static GameObject Build(Prop prop)
        {
            var spec = Specs[prop];
            if (spec.model == null)
            {
                var (lampMesh, lampMaterials) = StreetLampMesh().Build(prop.ToString());
                return SavePrefab(prop, spec, SaveMesh(lampMesh, $"{MeshFolder}/Prop_{prop}.asset"), lampMaterials);
            }

            string fbxPath = $"{ModelRoot}/{spec.model}/{spec.model}.fbx";
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);

            var groups = new Dictionary<string, List<CombineInstance>>();
            foreach (var renderer in source.GetComponentsInChildren<MeshRenderer>())
            {
                if (!spec.include(renderer.name)) continue;
                var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                var toRoot = renderer.transform.localToWorldMatrix;
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    string matName = renderer.sharedMaterials[Mathf.Min(sub, renderer.sharedMaterials.Length - 1)].name;
                    if (!groups.TryGetValue(matName, out var list)) groups[matName] = list = new List<CombineInstance>();
                    list.Add(new CombineInstance { mesh = mesh, subMeshIndex = sub, transform = toRoot });
                }
            }

            // Merge each material group into one submesh, then stack the groups as submeshes.
            var names = groups.Keys.ToList();
            var parts = new List<CombineInstance>();
            foreach (var name in names)
            {
                var part = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                part.CombineMeshes(groups[name].ToArray(), true, true);
                parts.Add(new CombineInstance { mesh = part, transform = Matrix4x4.identity });
            }
            var combined = new Mesh { name = prop.ToString(), indexFormat = IndexFormatFor(parts.Sum(p => p.mesh.vertexCount)) };
            combined.CombineMeshes(parts.ToArray(), false, false);

            // Re-pivot to base center and scale to the target height.
            var b = combined.bounds;
            float scale = spec.height / b.size.y;
            var offset = new Vector3(-b.center.x, -b.min.y, -b.center.z);
            var vertices = combined.vertices;
            for (int i = 0; i < vertices.Length; i++) vertices[i] = (vertices[i] + offset) * scale;
            combined.vertices = vertices;
            combined.RecalculateBounds();
            foreach (var part in parts) Object.DestroyImmediate(part.mesh);

            combined = SaveMesh(combined, $"{MeshFolder}/Prop_{prop}.asset");
            return SavePrefab(prop, spec, combined, names.Select(n => PropMaterial(spec.model, n)).ToArray());
        }

        /// <summary>NYC-style post lamp: fluted base, pole, glowing lantern and cap, about 250 triangles.</summary>
        static MatMesh StreetLampMesh()
        {
            var mm = new MatMesh();
            var metal = mm[Mat.DarkTrim];
            metal.AddCylinder(Vector3.zero, 0.17f, 0.55f, 8, 0, 1f, 0.12f);
            metal.AddCylinder(new Vector3(0f, 0.55f, 0f), 0.065f, 3.4f, 8, 0, 1f);
            metal.AddBox(new Vector3(0f, 3.98f, 0f), new Vector3(0.24f, 0.06f, 0.24f), 0, 1f);
            metal.AddCylinder(new Vector3(0f, 4.38f, 0f), 0.24f, 0.04f, 8, 0, 1f, 0.17f);
            metal.AddBox(new Vector3(0f, 4.58f, 0f), new Vector3(0.04f, 0.04f, 0.04f), 0, 1f);
            mm[Mat.LampGlow].AddBox(new Vector3(0f, 4.19f, 0f), new Vector3(0.32f, 0.38f, 0.32f), 0, 1f);
            return mm;
        }

        static GameObject SavePrefab(Prop prop, Spec spec, Mesh combined, Material[] materials)
        {
            var go = new GameObject(prop.ToString());
            go.AddComponent<MeshFilter>().sharedMesh = combined;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = materials;
            mr.shadowCastingMode = spec.castShadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            go.isStatic = true;

            if (spec.collider)
            {
                var box = go.AddComponent<BoxCollider>();
                box.center = combined.bounds.center;
                box.size = prop == Prop.StreetLamp ? new Vector3(0.3f, combined.bounds.size.y, 0.3f) : combined.bounds.size;
            }

            var lod = go.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(spec.cullScreen, new Renderer[] { mr }) });

            Directory.CreateDirectory(PrefabFolder);
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabFolder}/{prop}.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        /// <summary>Saves a mesh asset, overwriting an existing one in place so references stay valid.</summary>
        public static UnityEngine.Rendering.IndexFormat IndexFormatFor(int vertexCount) =>
            vertexCount > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;

        public static Mesh SaveMesh(Mesh mesh, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            existing.Clear();
            existing.indexFormat = mesh.indexFormat;
            existing.SetVertices(mesh.vertices);
            existing.SetNormals(mesh.normals);
            existing.SetTangents(mesh.tangents);
            existing.SetUVs(0, mesh.uv);
            if (mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord2))
            {
                var data = new List<Vector4>();
                mesh.GetUVs(2, data);
                existing.SetUVs(2, data);
            }
            if (mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color)) existing.SetColors(mesh.colors);
            existing.subMeshCount = mesh.subMeshCount;
            for (int i = 0; i < mesh.subMeshCount; i++) existing.SetTriangles(mesh.GetTriangles(i), i);
            existing.RecalculateBounds();
            existing.name = Path.GetFileNameWithoutExtension(path);
            Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        static Material PropMaterial(string model, string sourceName)
        {
            string safe = sourceName.Replace(' ', '_');
            string path = $"{PropMaterialFolder}/{safe}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            string texDir = $"{ModelRoot}/{model}/textures";
            var m = MaterialLibrary.NewLit();
            m.name = safe;

            if (safe.EndsWith("_glass"))
            {
                m.SetColor("_BaseColor", new Color(0.95f, 0.92f, 0.85f, 0.35f));
                m.SetFloat("_Smoothness", 0.95f);
                m.SetFloat("_Surface", 1f);
                m.SetColor("_EmissionColor", new Color(1f, 0.8f, 0.55f) * 0.6f);
            }
            else if (safe.EndsWith("_bulb"))
            {
                m.SetColor("_BaseColor", new Color(1f, 0.9f, 0.75f));
                m.SetColor("_EmissionColor", new Color(1f, 0.78f, 0.5f) * 6f);
            }
            else
            {
                string prefix = Directory.Exists(texDir) && Directory.GetFiles(texDir, safe + "_diff_*").Length > 0 ? safe : model;
                string diff = Find(texDir, prefix, "diff");
                string nor = Find(texDir, prefix, "nor_gl");
                string rough = Find(texDir, prefix, "rough");
                string metal = Find(texDir, prefix, "metal");
                string alpha = Find(texDir, prefix, "alpha") ?? Find(texDir, model, "opacity");
                bool cutout = alpha != null && (safe.Contains("leaves") || safe.Contains("fringe"));

                Texture2D baseMap;
                if (cutout)
                {
                    baseMap = TextureTools.BuildColorWithAlpha(diff, alpha, $"{ProceduralTextures.Folder}/props/{safe}_ca.png", 1024);
                    m.SetFloat("_AlphaClip", 1f);
                    m.SetFloat("_Cutoff", 0.45f);
                    m.SetFloat("_Cull", 0f);
                }
                else
                {
                    TextureTools.Configure(diff, TextureTools.Kind.Color, 1024, 512);
                    baseMap = AssetDatabase.LoadAssetAtPath<Texture2D>(diff);
                }
                m.SetTexture("_BaseMap", baseMap);
                m.SetColor("_BaseColor", Color.white);

                if (nor != null)
                {
                    TextureTools.Configure(nor, TextureTools.Kind.Normal, 1024, 512);
                    m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(nor));
                }
                if (rough != null)
                {
                    var ms = TextureTools.BuildMetalSmoothness(rough, metal, $"{ProceduralTextures.Folder}/props/{safe}_ms.png", 512);
                    m.SetTexture("_MetallicGlossMap", ms);
                    m.SetFloat("_Smoothness", 1f);
                }
            }

            m.enableInstancing = true;
            MaterialLibrary.Finish(m);
            Directory.CreateDirectory(PropMaterialFolder);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static string Find(string dir, string prefix, string map)
        {
            if (!Directory.Exists(dir)) return null;
            var match = Directory.GetFiles(dir, $"{prefix}_{map}_1k.*").FirstOrDefault(f => !f.EndsWith(".meta"));
            return match?.Replace('\\', '/');
        }
    }
}
