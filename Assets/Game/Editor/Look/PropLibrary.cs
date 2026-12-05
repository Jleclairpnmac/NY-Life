using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace NycGame.EditorTools
{
    public enum Prop
    {
        StreetLamp, Hydrant, TrashCan, Planter, PottedPlant, Sofa, CoffeeTable, BarStool, LoungeChair,
        // Penthouse (Art Deco kit)
        SofaVelvet, SofaWine, ArmChairVelvet, ArmChairLeather, DiningTable, DiningChair,
        ArtFancy, ArtTall, ArtWide, Daybed, FirePit, SideTable,
    }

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
            public System.Func<string, bool> keepMaterial = _ => true;
            public (string name, Color color)? tint;   // recolours the light, unsaturated fabric in the texture
            public int webTexture = 512;
        }

        static readonly (string, Color) Emerald = ("emerald", new Color(0.05f, 0.26f, 0.16f));
        static readonly (string, Color) Wine = ("wine", new Color(0.34f, 0.04f, 0.09f));
        static readonly (string, Color) Cognac = ("cognac", new Color(0.45f, 0.25f, 0.13f));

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
            [Prop.SofaVelvet] = new Spec { model = "Sofa_01", height = 0.8f, cullScreen = 0.01f, castShadows = true, tint = Emerald },
            [Prop.SofaWine] = new Spec { model = "Sofa_01", height = 0.8f, cullScreen = 0.01f, castShadows = true, tint = Wine },
            [Prop.ArmChairVelvet] = new Spec { model = "ArmChair_01", height = 1.07f, cullScreen = 0.01f, castShadows = true, tint = Emerald, webTexture = 256 },
            [Prop.ArmChairLeather] = new Spec { model = "ArmChair_01", height = 1.07f, cullScreen = 0.01f, castShadows = true, tint = Cognac, webTexture = 256 },
            [Prop.DiningTable] = new Spec { model = "dining_table", height = 0.88f, cullScreen = 0.01f, castShadows = true },
            [Prop.DiningChair] = new Spec { model = "GreenChair_01", height = 1.06f, cullScreen = 0.01f, castShadows = true, webTexture = 256 },
            [Prop.ArtFancy] = new Spec { model = "fancy_picture_frame_01", height = 0.46f, cullScreen = 0.01f, collider = false, webTexture = 256 },
            [Prop.ArtTall] = new Spec { model = "hanging_picture_frame_01", height = 0.84f, cullScreen = 0.01f, collider = false, webTexture = 256, keepMaterial = m => !m.EndsWith("_glass") },
            [Prop.ArtWide] = new Spec { model = "hanging_picture_frame_02", height = 0.5f, cullScreen = 0.01f, collider = false, webTexture = 256, keepMaterial = m => !m.EndsWith("_glass") },
            [Prop.Daybed] = new Spec { model = "vintage_day_bed", height = 1.13f, cullScreen = 0.01f, castShadows = true },
            [Prop.FirePit] = new Spec { model = "stone_fire_pit", height = 0.39f, cullScreen = 0.01f, castShadows = true },
            [Prop.SideTable] = new Spec { model = "side_table_01", height = 0.55f, cullScreen = 0.01f, castShadows = true, webTexture = 256 },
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

        public static bool HasSpec(Prop prop) => Specs.ContainsKey(prop);

        public static int TriangleCount(Prop prop)
        {
            var mesh = Get(prop).GetComponent<MeshFilter>().sharedMesh;
            int n = 0;
            for (int i = 0; i < mesh.subMeshCount; i++) n += (int)mesh.GetIndexCount(i) / 3;
            return n;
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
                    if (!spec.keepMaterial(matName)) continue;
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
            return SavePrefab(prop, spec, combined, names.Select(n => PropMaterial(spec.model, n, spec.webTexture, spec.tint)).ToArray());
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

        static Material PropMaterial(string model, string sourceName, int webTexture, (string name, Color color)? tint)
        {
            string safe = sourceName.Replace(' ', '_');
            string matName = tint.HasValue ? $"{safe}_{tint.Value.name}" : safe;
            string path = $"{PropMaterialFolder}/{matName}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            string texDir = $"{ModelRoot}/{model}/textures";
            var m = MaterialLibrary.NewLit();
            m.name = matName;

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
                string rough = Find(texDir, prefix, "rough") ?? Find(texDir, prefix, "roughness");
                string metal = Find(texDir, prefix, "metal") ?? Find(texDir, prefix, "metallic");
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
                else if (tint.HasValue)
                    baseMap = Recolour(diff, tint.Value.color, $"{ProceduralTextures.Folder}/props/{matName}.png", webTexture);
                else
                {
                    TextureTools.Configure(diff, TextureTools.Kind.Color, 1024, webTexture);
                    baseMap = AssetDatabase.LoadAssetAtPath<Texture2D>(diff);
                }
                m.SetTexture("_BaseMap", baseMap);
                m.SetColor("_BaseColor", Color.white);

                if (nor != null)
                {
                    TextureTools.Configure(nor, TextureTools.Kind.Normal, 1024, webTexture);
                    m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(nor));
                }
                if (rough != null)
                {
                    var ms = TextureTools.BuildMetalSmoothness(rough, metal, $"{ProceduralTextures.Folder}/props/{safe}_ms.png", webTexture);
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

        /// <summary>
        /// Copy of a diffuse map with the light, unsaturated upholstery turned to <paramref name="tint"/>,
        /// keeping its shading; darker or coloured parts (wood, stitching) stay as they are.
        /// </summary>
        static Texture2D Recolour(string diff, Color tint, string outPath, int webTexture)
        {
            var px = TextureTools.ReadPixels(diff, out int w, out int h);
            for (int i = 0; i < px.Length; i++)
            {
                var c = px[i];
                float lum = c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;
                float sat = Mathf.Max(c.r, Mathf.Max(c.g, c.b)) - Mathf.Min(c.r, Mathf.Min(c.g, c.b));
                float fabric = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.45f, lum)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.06f, 0.14f, sat)));
                var dyed = tint * (lum / 0.6f);
                dyed.a = 1f;
                px[i] = Color.Lerp(c, dyed, fabric);
            }
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            return TextureTools.Save(px, w, h, outPath, TextureTools.Kind.Color, 1024, webTexture);
        }

        static string Find(string dir, string prefix, string map)
        {
            if (!Directory.Exists(dir)) return null;
            var match = Directory.GetFiles(dir, $"{prefix}_{map}_1k.*").FirstOrDefault(f => !f.EndsWith(".meta"));
            return match?.Replace('\\', '/');
        }
    }
}
