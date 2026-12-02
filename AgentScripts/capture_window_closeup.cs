using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using NycGame.EditorTools;

EditorSceneManager.OpenScene("Assets/Scenes/City.unity", OpenSceneMode.Single);
var mat = new Material(Shader.Find("NycGame/InteriorWindow"));
mat.SetTexture("_Rooms", InteriorAtlas.Rooms());
mat.SetTexture("_Palette", InteriorAtlas.Palette());
InteriorAtlas.Signs();
InteriorAtlas.Murals();

var mb = new MeshBuilder(1);
var rng = new System.Random(3);
for (int iy = 0; iy < 3; iy++)
for (int ix = 0; ix < 3; ix++)
{
    float x = 411f + ix * 3f, y = 1.2f + iy * 2.6f, w = 1.4f, h = 2.0f;
    int k = iy * 3 + ix;
    var data = new Vector4(k == 8 ? 13 : k, k % 3, k == 4 ? 0.4f : 0f, k == 8 ? 6f : 3.5f);
    mb.AddQuad(new Vector3(x + w, y, 270f), new Vector3(x, y, 270f), new Vector3(x, y + h, 270f), new Vector3(x + w, y + h, 270f), 0, Vector2.zero, Vector2.one, data);
}
var backdrop = GameObject.CreatePrimitive(PrimitiveType.Cube);
backdrop.transform.position = new Vector3(415.7f, 4.5f, 270.3f);
backdrop.transform.localScale = new Vector3(11f, 9f, 0.5f);
var test = new GameObject("WindowTest");
test.AddComponent<MeshFilter>().sharedMesh = mb.Build("WindowTest");
test.AddComponent<MeshRenderer>().sharedMaterial = mat;

var go = Object.Instantiate(Camera.main.gameObject);
foreach (var b in go.GetComponents<MonoBehaviour>()) if (!(b is UniversalAdditionalCameraData)) Object.DestroyImmediate(b);
var cam = go.GetComponent<Camera>();
cam.enabled = false; cam.fieldOfView = 55; cam.nearClipPlane = 0.1f; cam.farClipPlane = 3000; cam.allowHDR = true;
var extra = go.GetComponent<UniversalAdditionalCameraData>();
string dir = System.IO.Path.GetFullPath("Temp/Captures");
System.IO.Directory.CreateDirectory(dir);
var views = new (string name, Vector3 pos)[] { ("w1_front", new Vector3(415.7f, 4.5f, 262.5f)), ("w2_left", new Vector3(408f, 3f, 264f)), ("w3_right_low", new Vector3(423f, 1.5f, 265f)) };
var ldr = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32);
var hdr = new RenderTexture(320, 180, 24, RenderTextureFormat.ARGBHalf);
var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
var htex = new Texture2D(320, 180, TextureFormat.RGBAHalf, false);
var sb = new System.Text.StringBuilder();
foreach (var v in views)
{
    go.transform.SetPositionAndRotation(v.pos, Quaternion.LookRotation(new Vector3(415.7f, 4.5f, 270f) - v.pos));
    extra.renderPostProcessing = true;
    RenderPipeline.SubmitRenderRequest(cam, new RenderPipeline.StandardRequest { destination = ldr });
    RenderTexture.active = ldr; tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); tex.Apply();
    System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, v.name + ".png"), tex.EncodeToPNG());
    extra.renderPostProcessing = false;
    RenderPipeline.SubmitRenderRequest(cam, new RenderPipeline.StandardRequest { destination = hdr });
    RenderTexture.active = hdr; htex.ReadPixels(new Rect(0, 0, 320, 180), 0, 0); htex.Apply();
    RenderTexture.active = null;
    int bad = 0; float max = 0;
    foreach (var c in htex.GetPixels()) { float m = Mathf.Max(c.r, Mathf.Max(c.g, c.b)); if (float.IsNaN(m) || float.IsInfinity(m)) bad++; else max = Mathf.Max(max, m); }
    sb.AppendLine($"{v.name}: nan={bad} max={max:0.00}");
}
Object.DestroyImmediate(go);
ldr.Release(); hdr.Release();
sb.AppendLine(dir);
return sb.ToString();
