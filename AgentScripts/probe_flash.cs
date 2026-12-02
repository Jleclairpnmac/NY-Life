using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor.SceneManagement;

if (!Application.isPlaying) EditorSceneManager.OpenScene("Assets/Scenes/City.unity", OpenSceneMode.Single);
foreach (var ps in Object.FindObjectsByType<ParticleSystem>()) if (!Application.isPlaying) ps.Simulate(6f, true, true);
var main = Camera.main;
var go = Object.Instantiate(main.gameObject);
foreach (var b in go.GetComponents<MonoBehaviour>()) if (!(b is UniversalAdditionalCameraData)) Object.DestroyImmediate(b);
foreach (var l in go.GetComponents<AudioListener>()) Object.DestroyImmediate(l);
var cam = go.GetComponent<Camera>();
cam.enabled = false;
cam.fieldOfView = 60;
cam.nearClipPlane = 0.1f;
cam.farClipPlane = 3000;
cam.allowHDR = true;
go.GetComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
const int W = 320, H = 180;
var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGBHalf);
var tex = new Texture2D(W, H, TextureFormat.RGBAHalf, false);
var spots = new[] { new Vector3(415f, 1.8f, 262f), new Vector3(356f, 1.8f, 266f), new Vector3(400f, 1.8f, 240f), new Vector3(330f, 1.8f, 300f), new Vector3(415f, 1.8f, 275f) };
var sb = new System.Text.StringBuilder();
var hits = new System.Collections.Generic.Dictionary<string, int>();
foreach (var pos in spots)
for (int yaw = 0; yaw < 360; yaw += 15)
for (int pitch = -20; pitch <= 30; pitch += 25)
{
    go.transform.SetPositionAndRotation(pos, Quaternion.Euler(-pitch, yaw, 0));
    var req = new RenderPipeline.StandardRequest { destination = rt };
    RenderPipeline.SubmitRenderRequest(cam, req);
    RenderTexture.active = rt;
    tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
    tex.Apply();
    RenderTexture.active = null;
    var px = tex.GetPixels();
    int bad = 0, hot = 0; float max = 0; int maxI = -1;
    for (int i = 0; i < px.Length; i++)
    {
        var c = px[i];
        float m = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
        if (float.IsNaN(m) || float.IsInfinity(m) || float.IsNaN(c.r + c.g + c.b)) { bad++; if (maxI < 0 || max < 1e9f) { max = 1e9f; maxI = i; } continue; }
        if (m > 20f) hot++;
        if (m > max) { max = m; maxI = i; }
    }
    if (bad > 0 || max > 20f)
    {
        string what = "?";
        var ray = cam.ScreenPointToRay(new Vector3((maxI % W) * cam.pixelWidth / (float)W, (maxI / W) * cam.pixelHeight / (float)H, 0));
        if (Physics.Raycast(ray, out var hit, 3000f)) what = hit.collider.name + "/" + (hit.collider.transform.parent ? hit.collider.transform.parent.name : "");
        string key = what;
        hits[key] = hits.TryGetValue(key, out var n) ? n + 1 : 1;
        if (hits[key] <= 3) sb.AppendLine($"pos={pos} yaw={yaw} pitch={pitch} bad={bad} hot={hot} max={max:0.0} px=({maxI % W},{maxI / W}) hit={what}");
    }
}
sb.AppendLine("summary: " + string.Join(", ", hits));
Object.DestroyImmediate(go);
rt.Release();
return sb.ToString();
