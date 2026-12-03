using System.Collections.Generic;
using System.Linq;
using NycGame.Story;
using NycGame.World;
using UnityEditor;
using UnityEngine;
using L = NycGame.EditorTools.HeroLayout;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Contents of the additive Penthouse scene: furniture, the bar, lighting, area zones and a
    /// reflection probe. The shell, core and terrace railing live in the City scene.
    /// </summary>
    public static class PenthouseBuilder
    {
        const string MeshFolder = MaterialLibrary.GeneratedRoot + "/Meshes/Penthouse";

        public static void Build(Transform root)
        {
            float y = L.PenthouseFloor, top = L.PenthouseCeiling - 0.1f;
            var r = L.PenthouseRect;
            var t = L.TierRect;

            var mm = new MatMesh();
            var colliders = new GameObject("Colliders").transform;
            colliders.SetParent(root, false);
            void Col(Vector3 min, Vector3 max)
            {
                var go = new GameObject("Collider");
                go.transform.SetParent(colliders, false);
                go.transform.position = (min + max) * 0.5f;
                go.AddComponent<BoxCollider>().size = max - min;
                go.isStatic = true;
            }

            // Bar along the north side, with a back bar under the glass.
            mm.BoxMinMax(Mat.MarbleDark, new Vector3(408.5f, y, 316.2f), new Vector3(421.5f, y + 1.05f, 317.1f), 2f);
            mm.BoxMinMax(Mat.Gold, new Vector3(408.4f, y + 1.05f, 316.1f), new Vector3(421.6f, y + 1.1f, 317.2f), 1f);
            mm.BoxMinMax(Mat.Gold, new Vector3(408.5f, y + 0.12f, 316.1f), new Vector3(421.5f, y + 0.16f, 316.2f), 1f);
            mm.BoxMinMax(Mat.Bronze, new Vector3(409f, y, 319.1f), new Vector3(421f, y + 0.95f, 319.8f), 1f);
            mm.BoxMinMax(Mat.Marble, new Vector3(408.9f, y + 0.95f, 319.05f), new Vector3(421.1f, y + 1f, 319.85f), 1.5f);
            Col(new Vector3(408.5f, y, 316.2f), new Vector3(421.5f, y + 1.1f, 317.1f));
            Col(new Vector3(409f, y, 319.1f), new Vector3(421f, y + 1f, 319.8f));

            // Rugs.
            mm.BoxMinMax(Mat.Leather, new Vector3(406.5f, y, 301.5f), new Vector3(411.5f, y + 0.012f, 306f), 2f);
            mm.BoxMinMax(Mat.Leather, new Vector3(406f, y, 309.5f), new Vector3(410.5f, y + 0.012f, 314.5f), 2f);

            // Cove lighting around the ceiling edge.
            const float cove = 0.45f;
            void Cove(float x0, float z0, float x1, float z1) =>
                mm.Quad(Mat.WarmLight, new Vector3(x0, top - 0.01f, z0), new Vector3(x1, top - 0.01f, z0), new Vector3(x1, top - 0.01f, z1), new Vector3(x0, top - 0.01f, z1), 1f);
            Cove(r.xMin + 0.3f, r.yMin + 0.3f, r.xMax - 0.3f, r.yMin + 0.3f + cove * 0.4f);
            Cove(r.xMin + 0.3f, r.yMax - 0.3f - cove * 0.4f, r.xMax - 0.3f, r.yMax - 0.3f);
            Cove(r.xMin + 0.3f, r.yMin + 0.3f, r.xMin + 0.3f + cove * 0.4f, r.yMax - 0.3f);
            Cove(r.xMax - 0.3f - cove * 0.4f, r.yMin + 0.3f, r.xMax - 0.3f, r.yMax - 0.3f);
            // Pendant lights over the bar.
            for (int i = 0; i < 4; i++)
            {
                float x = 410.5f + i * 3f;
                mm.BoxMinMax(Mat.Gold, new Vector3(x - 0.01f, y + 2.6f, 316.64f), new Vector3(x + 0.01f, top, 316.66f), 1f);
                mm[Mat.WarmLight].AddCylinder(new Vector3(x, y + 2.35f, 316.65f), 0.18f, 0.25f, 10, 0, 1f, 0.12f);
            }

            mm.CreateObject("PenthouseDecor", root, $"{MeshFolder}/PenthouseDecor.asset");

            var props = new GameObject("Furniture").transform;
            props.SetParent(root, false);
            // Living area facing the south view.
            HeroTowerBuilder.PlaceProp(Prop.Sofa, new Vector3(409f, y, 305.2f), 180f, props);
            HeroTowerBuilder.PlaceProp(Prop.CoffeeTable, new Vector3(409f, y, 303.4f), 0f, props);
            HeroTowerBuilder.PlaceProp(Prop.LoungeChair, new Vector3(421f, y, 303f), 200f, props);
            HeroTowerBuilder.PlaceProp(Prop.LoungeChair, new Vector3(423f, y, 305f), 240f, props);
            // Sunset lounge facing west.
            HeroTowerBuilder.PlaceProp(Prop.Sofa, new Vector3(409.3f, y, 312f), -90f, props);
            HeroTowerBuilder.PlaceProp(Prop.CoffeeTable, new Vector3(407.5f, y, 312f), 90f, props);
            // Bar stools.
            for (int i = 0; i < 5; i++)
                HeroTowerBuilder.PlaceProp(Prop.BarStool, new Vector3(410f + i * 2.5f, y, 315.4f), 0f, props);
            // Plants inside and on the terrace.
            foreach (var (px, pz) in new[] { (405.8f, 300.8f), (424.2f, 300.8f), (405.8f, 319.2f), (424.2f, 319.2f), (418.4f, 308.4f) })
                HeroTowerBuilder.PlaceProp(Prop.PottedPlant, new Vector3(px, y, pz), px * 7f, props);
            foreach (var (px, pz, yaw) in new[] { (409.5f, 297.6f, 0f), (420.5f, 297.6f, 0f), (402.6f, 304f, 90f), (402.6f, 316f, 90f), (427.4f, 304f, 90f), (427.4f, 316f, 90f) })
                HeroTowerBuilder.PlaceProp(Prop.Planter, new Vector3(px, y, pz), yaw, props);
            HeroTowerBuilder.PlaceProp(Prop.LoungeChair, new Vector3(413f, y, 297.8f), 180f, props);
            HeroTowerBuilder.PlaceProp(Prop.LoungeChair, new Vector3(417f, y, 297.8f), 180f, props);
            HeroTowerBuilder.PlaceProp(Prop.LoungeChair, new Vector3(402.8f, y, 310f), -90f, props);

            var lights = new GameObject("Lights").transform;
            lights.SetParent(root, false);
            foreach (var (lx, lz) in new[] { (409f, 304f), (421f, 304f), (409f, 314f), (421f, 314f) })
                HeroTowerBuilder.PointLight(lights, new Vector3(lx, top - 0.6f, lz), 9f, 2.2f);

            BuildParty(root, y);

            HeroTowerBuilder.Probe(root, "PenthouseProbe", new Vector3(r.center.x, y + 2.7f, r.center.y), new Vector3(r.width, top - y, r.height));
            HeroTowerBuilder.Zone(root, "PenthouseZone", Area.Penthouse, 5, new Vector3(r.xMin, y, r.yMin), new Vector3(r.xMax, top, r.yMax));
            HeroTowerBuilder.Zone(root, "TerraceZone", Area.Terrace, 3, new Vector3(t.xMin, y, t.yMin), new Vector3(t.xMax, y + 6f, t.yMax));
        }

        /// <summary>
        /// Guests in small groups on the west terrace (facing the sunset) and two at the bar, plus a
        /// hidden spot for each gift that <see cref="PartyRoom"/> shows once the player brings it.
        /// </summary>
        static void BuildParty(Transform root, float y)
        {
            var partyGo = new GameObject("Party");
            partyGo.transform.SetParent(root, false);
            var party = partyGo.AddComponent<PartyRoom>();

            var prefabs = AssetDatabase.FindAssets("t:Prefab Guest_", new[] { GuestFolder })
                .Select(g => AssetDatabase.GUIDToAssetPath(g)).OrderBy(p => p)
                .Select(p => AssetDatabase.LoadAssetAtPath<GameObject>(p)).Where(p => p != null).ToArray();
            var guests = new List<GuestReaction>();
            if (prefabs.Length == 0) Debug.LogError($"[NYC] No party guest prefabs in {GuestFolder}");
            else
            {
                // (x, z, yaw): two groups at the west rail either side of the player's spot, two at the bar.
                var spots = new[]
                {
                    (402.4f, 300.6f, -70f), (403.6f, 299.4f, -40f), (404.2f, 301.4f, -100f),
                    (402.6f, 314.2f, -110f), (403.9f, 315.6f, -150f), (402.5f, 316.4f, -80f),
                    (411.2f, 314.4f, 20f), (413.0f, 314.2f, -20f),
                };
                for (int i = 0; i < spots.Length; i++)
                {
                    var (gx, gz, yaw) = spots[i];
                    var guest = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[i % prefabs.Length], partyGo.transform);
                    guest.transform.SetPositionAndRotation(new Vector3(gx, y, gz), Quaternion.Euler(0f, yaw, 0f));
                    var reaction = guest.GetComponent<GuestReaction>();
                    if (reaction != null) guests.Add(reaction);
                }
            }
            party.guests = guests.ToArray();

            // Gift spots: bouquet on the bar, pizza on the sunset-lounge table, bottle by the stools.
            party.giftSpots = new[]
            {
                GiftSpot(Gift.Flowers, partyGo.transform, new Vector3(416.5f, y + 1.1f, 316.65f), 20f),
                GiftSpot(Gift.Pizza, partyGo.transform, new Vector3(407.5f, y + 0.4f, 312f), 12f),
                GiftSpot(Gift.Wine, partyGo.transform, new Vector3(411.6f, y + 1.1f, 316.6f), 0f),
            };
        }

        const string GuestFolder = PartyGuestBuilder.Folder;

        static GameObject GiftSpot(Gift gift, Transform parent, Vector3 position, float yaw)
        {
            var prefab = GiftPropBuilder.Load(gift);
            if (prefab == null) { Debug.LogError($"[NYC] Missing gift prefab {gift}"); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            return go;
        }
    }
}
