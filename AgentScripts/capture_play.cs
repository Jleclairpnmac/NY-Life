using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor.SceneManagement;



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
    ("p1_street", new Vector3(416.2f, 1.8f, 256f), new Vector3(380f, 2f, 252f)),
    ("p2_avenue", new Vector3(352f, 1.7f, 230f), new Vector3(335f, 1.5f, 290f)),
    ("p3_crossing", new Vector3(356f, 1.7f, 266f), new Vector3(335f, 1f, 250f)),
    ("p4_high", new Vector3(380f, 25f, 215f), new Vector3(335f, 0f, 260f)),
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


