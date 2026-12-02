using UnityEngine;
using UnityEditor.SceneManagement;

EditorSceneManager.OpenScene("Assets/Scenes/City.unity", OpenSceneMode.Single);
var sb = new System.Text.StringBuilder();
var shops = GameObject.Find("Shops");
if (shops == null) return "no Shops root";
foreach (Transform shop in shops.transform)
{
    var mf = shop.GetComponentInChildren<MeshFilter>(true);
    var zone = shop.GetComponentInChildren<NycGame.World.AreaZone>(true);
    var box = zone.GetComponent<BoxCollider>();
    var clerk = shop.GetComponentInChildren<NycGame.World.ShopClerk>(true);
    sb.AppendLine($"{shop.name} at {shop.position} tris={mf.sharedMesh.triangles.Length / 3} zone={box.size} ambience={zone.ambience} clerk={(clerk ? clerk.transform.position.ToString() : "none")} colliders={shop.Find("Shell").GetComponents<BoxCollider>().Length}");
}
var streamer = Object.FindAnyObjectByType<NycGame.World.ShopInteriorStreamer>();
sb.AppendLine($"streamer interiors={streamer?.interiors?.Length} player={streamer?.player}");
return sb.ToString();
