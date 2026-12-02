using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor.SceneManagement;

EditorSceneManager.OpenScene("Assets/Scenes/City.unity", OpenSceneMode.Single);
foreach (var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) ps.Simulate(6f, true, true);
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
    ("s1_corner", new Vector3(356f, 1.7f, 266f), new Vector3(335f, 3f, 250f)),
    ("s2_overhead", new Vector3(335f, 45f, 215f), new Vector3(335f, 0f, 252f)),
    ("s3_stacks", new Vector3(410f, 2f, 236f), new Vector3(385f, 1f, 250f)),
    ("s4_flags", new Vector3(415f, 2f, 268f), new Vector3(415f, 6f, 285f)),
    ("s5_signal_close", new Vector3(345f, 3.2f, 236f), new Vector3(351f, 3.5f, 261f)),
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

