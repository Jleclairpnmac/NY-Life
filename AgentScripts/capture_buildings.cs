using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor.SceneManagement;

EditorSceneManager.OpenScene("Assets/Scenes/City.unity", OpenSceneMode.Single);
var main = Camera.main;
var go = Object.Instantiate(main.gameObject);
foreach (var b in go.GetComponents<MonoBehaviour>()) if (!(b is UnityEngine.Rendering.Universal.UniversalAdditionalCameraData)) Object.DestroyImmediate(b);
var cam = go.GetComponent<Camera>();
cam.enabled = false;
cam.fieldOfView = 60;
cam.nearClipPlane = 0.1f;
cam.farClipPlane = 3000;
string dir = System.IO.Path.GetFullPath("Temp/Captures");
System.IO.Directory.CreateDirectory(dir);
var views = new (string name, Vector3 pos, Vector3 look)[]
{
    ("b1_street", new Vector3(255f, 1.7f, 250f), new Vector3(255f, 12f, 330f)),
    ("b2_facade", new Vector3(300f, 1.7f, 252f), new Vector3(330f, 10f, 275f)),
    ("b3_avenue_up", new Vector3(415f, 1.7f, 200f), new Vector3(470f, 60f, 260f)),
    ("b4_skyline", new Vector3(415f, 230f, 310f), new Vector3(200f, 80f, 150f)),
    ("b5_roofs", new Vector3(255f, 75f, 245f), new Vector3(300f, 15f, 320f)),
    ("b6_walkups", new Vector3(240f, 6f, 252f), new Vector3(200f, 18f, 275f)),
    ("b7_south", new Vector3(415f, 1.7f, 262f), new Vector3(415f, 120f, -400f)),
    ("b8_terrace", new Vector3(415f, 226f, 300f), new Vector3(415f, 200f, -500f)),
    ("b9_north", new Vector3(415f, 226f, 320f), new Vector3(415f, 200f, 1300f)),
    ("b10_east", new Vector3(415f, 226f, 310f), new Vector3(1055f, 220f, 310f)),
};
var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
foreach (var v in views)
{
    go.transform.SetPositionAndRotation(v.pos, Quaternion.LookRotation(v.look - v.pos));
    var req = new RenderPipeline.StandardRequest { destination = rt };
    if (RenderPipeline.SupportsRenderRequest(cam, req)) RenderPipeline.SubmitRenderRequest(cam, req);
    else { cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; }
    RenderTexture.active = rt;
    tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
    tex.Apply();
    RenderTexture.active = null;
    System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, v.name + ".png"), tex.EncodeToPNG());
}
Object.DestroyImmediate(go);
rt.Release();
return dir;
