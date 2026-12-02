using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor.SceneManagement;

EditorSceneManager.OpenScene("Assets/Scenes/City.unity", OpenSceneMode.Single);
EditorSceneManager.OpenScene("Assets/Scenes/Penthouse.unity", OpenSceneMode.Additive);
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
    ("01_street", new Vector3(416.2f, 2.0f, 256f), new Vector3(414f, 40f, 300f)),
    ("02_aerial", new Vector3(560f, 140f, 120f), new Vector3(415f, 120f, 310f)),
    ("03_sunward", new Vector3(520f, 320f, 310f), new Vector3(0f, 150f, 310f)),
    ("04_lobby", new Vector3(415f, 1.8f, 290.5f), new Vector3(415f, 2.2f, 310f)),
    ("05_elevator", new Vector3(415f, 1.8f, 308.4f), new Vector3(415f, 1.5f, 311f)),
    ("06_penthouse", new Vector3(422f, 225.8f, 316f), new Vector3(380f, 220f, 300f)),
    ("07_terrace", new Vector3(426f, 225.8f, 296f), new Vector3(300f, 200f, 200f)),
    ("08_avenue", new Vector3(386f, 1.8f, 200f), new Vector3(386f, 8f, 500f)),
    ("09_east", new Vector3(424f, 226f, 312f), new Vector3(800f, 120f, 330f)),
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
