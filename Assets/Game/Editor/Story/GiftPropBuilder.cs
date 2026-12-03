using System.IO;
using NycGame.Story;
using UnityEditor;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The three gifts as small low-poly prefabs (pivot at the base centre): a wrapped bouquet, a pizza
    /// box and a wine bottle. Used on the shop counters, in the player's hand and at the party.
    /// </summary>
    public static class GiftPropBuilder
    {
        public const string Folder = MaterialLibrary.GeneratedRoot + "/Story";

        enum Part { Paper, PetalRed, PetalPink, Leaf, Centre, Cardboard, Print, Glass, Label, Foil }

        static readonly Color[] PartColors =
        {
            new Color(0.95f, 0.91f, 0.82f), new Color(0.78f, 0.12f, 0.2f), new Color(0.96f, 0.55f, 0.58f), new Color(0.24f, 0.45f, 0.2f),
            new Color(0.99f, 0.82f, 0.35f), new Color(0.72f, 0.55f, 0.36f), new Color(0.75f, 0.14f, 0.12f), new Color(0.22f, 0.03f, 0.07f),
            new Color(0.94f, 0.88f, 0.72f), new Color(0.83f, 0.66f, 0.33f),
        };

        public static string PrefabPath(Gift gift) => $"{Folder}/Gift_{gift}.prefab";

        public static GameObject Load(Gift gift) => AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(gift));

        public static void BuildAll()
        {
            Directory.CreateDirectory(Folder);
            var materials = new Material[PartColors.Length];
            for (int i = 0; i < materials.Length; i++) materials[i] = MaterialFor((Part)i);

            Save(Gift.Flowers, Bouquet(), materials);
            Save(Gift.Pizza, PizzaBox(), materials);
            Save(Gift.Wine, Bottle(), materials);
            AssetDatabase.SaveAssets();
        }

        static Material MaterialFor(Part part)
        {
            string path = $"{Folder}/Gift_{part}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool create = m == null;
            if (create) m = MaterialLibrary.NewLit();
            m.SetColor("_BaseColor", PartColors[(int)part]);
            m.SetFloat("_Smoothness", part == Part.Glass ? 0.92f : part == Part.Foil ? 0.75f : part == Part.Paper ? 0.25f : 0.35f);
            m.SetFloat("_Metallic", part == Part.Foil ? 0.9f : 0f);
            MaterialLibrary.Finish(m);
            if (create) AssetDatabase.CreateAsset(m, path);
            else EditorUtility.SetDirty(m);
            return m;
        }

        static void Save(Gift gift, MeshBuilder mb, Material[] materials)
        {
            var mesh = PropLibrary.SaveMesh(mb.Build($"Gift_{gift}"), $"{Folder}/Gift_{gift}.asset");
            var go = new GameObject($"Gift_{gift}");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = materials;
            PrefabUtility.SaveAsPrefabAsset(go, PrefabPath(gift));
            Object.DestroyImmediate(go);
        }

        static int S(Part p) => (int)p;

        static MeshBuilder Bouquet()
        {
            var mb = new MeshBuilder(PartColors.Length);
            // Paper cone, open at the top, apex at the base.
            const int seg = 10;
            const float wrapTop = 0.34f, wrapRadius = 0.13f;
            var apex = new Vector3(0f, 0f, 0f);
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                var p0 = new Vector3(Mathf.Cos(a0) * wrapRadius, wrapTop + 0.03f * Mathf.Sin(a0 * 2f), Mathf.Sin(a0) * wrapRadius);
                var p1 = new Vector3(Mathf.Cos(a1) * wrapRadius, wrapTop + 0.03f * Mathf.Sin(a1 * 2f), Mathf.Sin(a1) * wrapRadius);
                mb.AddQuad(p0, p1, apex, apex, S(Part.Paper), 0.2f);
                mb.AddQuad(p1, p0, apex, apex, S(Part.Paper), 0.2f);
            }
            // Leaves poking out, then a dome of blooms.
            var rng = new System.Random(7);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f + 0.3f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var b = dir * 0.05f + Vector3.up * 0.3f;
                var tip = dir * 0.17f + Vector3.up * 0.42f;
                var side = Vector3.Cross(dir, Vector3.up) * 0.025f;
                mb.AddQuad(b - side, b + side, tip, tip, S(Part.Leaf), 0.1f);
                mb.AddQuad(b + side, b - side, tip, tip, S(Part.Leaf), 0.1f);
            }
            for (int i = 0; i < 9; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = i == 0 ? 0f : 0.04f + 0.06f * (float)rng.NextDouble();
                var c = new Vector3(Mathf.Cos(a) * r, 0.4f + 0.05f * (1f - r / 0.1f), Mathf.Sin(a) * r);
                Bloom(mb, c, 0.04f + 0.012f * (float)rng.NextDouble(), i % 3 == 0 ? Part.PetalPink : Part.PetalRed);
            }
            return mb;
        }

        /// <summary>A low-poly flower head: an octahedron with a gold centre on top.</summary>
        static void Bloom(MeshBuilder mb, Vector3 c, float r, Part petal)
        {
            var top = c + Vector3.up * r * 0.7f;
            var bottom = c - Vector3.up * r * 0.6f;
            var ring = new Vector3[6];
            for (int i = 0; i < 6; i++) ring[i] = c + new Vector3(Mathf.Cos(i * Mathf.PI / 3f), 0f, Mathf.Sin(i * Mathf.PI / 3f)) * r;
            for (int i = 0; i < 6; i++)
            {
                var a = ring[i];
                var b = ring[(i + 1) % 6];
                mb.AddQuad(b, a, top, top, S(petal), 0.1f);
                mb.AddQuad(a, b, bottom, bottom, S(petal), 0.1f);
            }
            mb.AddBox(top + Vector3.up * 0.004f, Vector3.one * r * 0.5f, S(Part.Centre), 0.1f);
        }

        static MeshBuilder PizzaBox()
        {
            var mb = new MeshBuilder(PartColors.Length);
            const float w = 0.4f, h = 0.05f;
            mb.AddBox(new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, w), S(Part.Cardboard), 0.4f);
            // Printed roundel and stripe on the lid.
            mb.AddCylinder(new Vector3(0f, h, 0f), 0.11f, 0.002f, 16, S(Part.Print), 0.2f, 0.0005f);
            mb.AddBox(new Vector3(0f, h + 0.001f, 0.16f), new Vector3(w * 0.9f, 0.002f, 0.025f), S(Part.Print), 0.4f);
            return mb;
        }

        static MeshBuilder Bottle()
        {
            var mb = new MeshBuilder(PartColors.Length);
            mb.AddCylinder(Vector3.zero, 0.038f, 0.21f, 14, S(Part.Glass), 0.2f, 0.05f);
            mb.AddCylinder(new Vector3(0f, 0.05f, 0f), 0.0395f, 0.085f, 14, S(Part.Label), 0.2f);
            mb.AddCylinder(new Vector3(0f, 0.24f, 0f), 0.014f, 0.07f, 10, S(Part.Glass), 0.1f);
            mb.AddCylinder(new Vector3(0f, 0.27f, 0f), 0.0155f, 0.045f, 10, S(Part.Foil), 0.1f, 0.004f);
            return mb;
        }
    }
}
