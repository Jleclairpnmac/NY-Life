using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor.SceneManagement;

// Two views per enterable shop: from the sidewalk 4 m out, and from just inside the door.
EditorSceneManager.OpenScene("Assets/Scenes/City.unity", OpenSceneMode.Single);
var main = Camera.main;
var go = Object.Instantiate(main.gameObject);
foreach (var b in go.GetComponents<MonoBehaviour>()) if (!(b is UnityEngine.Rendering.Universal.UniversalAdditionalCameraData)) Object.DestroyImmediate(b);
var cam = go.GetComponent<Camera>();
cam.enabled = false;
cam.fieldOfView = 70;
cam.nearClipPlane = 0.05f;
cam.farClipPlane = 3000;
string dir = System.IO.Path.GetFullPath("Temp/Captures");
System.IO.Directory.CreateDirectory(dir);
var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
var sb = new System.Text.StringBuilder();
void Shot(string name, Vector3 pos, Vector3 look)
{
    go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos));
    var req = new RenderPipeline.StandardRequest { destination = rt };
    RenderPipeline.SubmitRenderRequest(cam, req);
    RenderTexture.active = rt;
    tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
    tex.Apply();
    RenderTexture.active = null;
    System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
    sb.AppendLine(name);
}
foreach (Transform shop in GameObject.Find("Shops").transform)
{
    shop.Find("Interior").gameObject.SetActive(true);
    var door = shop.Find("Door");
    var outward = door.forward;
    var p = door.position;
    Shot($"s_{shop.name}_out", p + outward * 4f + Vector3.up * 1.7f, p - outward * 3f + Vector3.up * 1.4f);
    var side = Vector3.Cross(Vector3.up, outward);
    Shot($"s_{shop.name}_in", p - outward * 0.8f + side * 0.3f + Vector3.up * 1.6f, shop.position - side * 1.5f + Vector3.up * 1.1f);
}
Object.DestroyImmediate(go);
rt.Release();
return sb.ToString();
