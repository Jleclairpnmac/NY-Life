using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor.SceneManagement;

EditorSceneManager.OpenScene("Assets/Scenes/City.unity", OpenSceneMode.Single);
foreach (var ps in Object.FindObjectsByType<ParticleSystem>()) ps.Simulate(6f, true, true);
var go = Object.Instantiate(Camera.main.gameObject);
foreach (var b in go.GetComponents<MonoBehaviour>()) if (!(b is UniversalAdditionalCameraData)) Object.DestroyImmediate(b);
var cam = go.GetComponent<Camera>();
cam.enabled = false; cam.fieldOfView = 60; cam.nearClipPlane = 0.1f; cam.farClipPlane = 3000; cam.allowHDR = true;
go.GetComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
const int W = 320, H = 180;
var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGBHalf);
var tex = new Texture2D(W, H, TextureFormat.RGBAHalf, false);
var views = new[] { (new Vector3(356f, 1.8f, 266f), Quaternion.Euler(20, 195, 0)), (new Vector3(356f, 1.8f, 266f), Quaternion.Euler(-5, 210, 0)), (new Vector3(356f, 1.8f, 266f), Quaternion.Euler(20, 225, 0)) };
int Bad()
{
    int total = 0;
    foreach (var v in views)
    {
        go.transform.SetPositionAndRotation(v.Item1, v.Item2);
        RenderPipeline.SubmitRenderRequest(cam, new RenderPipeline.StandardRequest { destination = rt });
        RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(); RenderTexture.active = null;
        foreach (var c in tex.GetPixels()) if (float.IsNaN(c.r + c.g + c.b) || float.IsInfinity(c.r + c.g + c.b)) total++;
    }
    return total;
}
var all = Object.FindObjectsByType<Renderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy).ToList();
var sb = new System.Text.StringBuilder();
sb.AppendLine($"baseline bad={Bad()} renderers={all.Count}");
var suspects = all;
while (suspects.Count > 1)
{
    var half = suspects.Take(suspects.Count / 2).ToList();
    foreach (var r in all) r.enabled = half.Contains(r);
    int b = Bad();
    suspects = b > 0 ? half : suspects.Skip(suspects.Count / 2).ToList();
}
foreach (var r in all) r.enabled = suspects.Contains(r);
int only = Bad();
foreach (var r in all) r.enabled = true;
var s = suspects[0];
string path = s.name; for (var t = s.transform.parent; t != null; t = t.parent) path = t.name + "/" + path;
sb.AppendLine($"culprit={path} type={s.GetType().Name} onlyBad={only} mats={string.Join(",", s.sharedMaterials.Select(m => m ? m.name + "(" + m.shader.name + ")" : "null"))}");
if (s is MeshRenderer) { var mf = s.GetComponent<MeshFilter>(); var mesh = mf ? mf.sharedMesh : null; if (mesh) { int badN = mesh.normals.Count(n => float.IsNaN(n.x) || n.sqrMagnitude < 1e-6f); int badT = mesh.tangents.Count(t => float.IsNaN(t.x)); sb.AppendLine($"mesh={mesh.name} verts={mesh.vertexCount} badNormals={badN} badTangents={badT} tangents={mesh.tangents.Length}"); } }
Object.DestroyImmediate(go);
rt.Release();
return sb.ToString();
