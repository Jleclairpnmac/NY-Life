using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using NycGame.Core;
using NycGame.Look;

// Play mode: switch quality Low/Medium/High, report the QualityLook toggles and capture the facade view at each level.
var look = Object.FindAnyObjectByType<QualityLook>();
if (look == null) return "no QualityLook in scene (is play mode running in City?)";
int original = GameServices.Settings.Quality;

var go = Object.Instantiate(Camera.main.gameObject);
foreach (var b in go.GetComponents<MonoBehaviour>()) if (!(b is UniversalAdditionalCameraData)) Object.DestroyImmediate(b);
var cam = go.GetComponent<Camera>();
cam.enabled = false;
cam.fieldOfView = 60;
cam.farClipPlane = 3000;
var pos = new Vector3(300f, 1.7f, 252f);
go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(new Vector3(330f, 10f, 275f) - pos));

string dir = System.IO.Path.GetFullPath("Temp/Captures");
System.IO.Directory.CreateDirectory(dir);
var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
var report = new System.Text.StringBuilder();
for (int level = 0; level <= 2; level++)
{
    GameServices.Settings.Quality = level;
    look.volume.profile.TryGet<Bloom>(out var bloom);
    int probes = 0; foreach (var p in look.cityProbes) if (p.enabled) probes++;
    int lights = 0; foreach (var l in look.shopLights) if (l.enabled) lights++;
    report.AppendLine($"level {level} ({QualitySettings.names[QualitySettings.GetQualityLevel()]}): interiorOff={Shader.IsKeywordEnabled(QualityLook.InteriorOffKeyword)} bloom={bloom.active} lodBias={QualitySettings.lodBias} cityProbes={probes}/{look.cityProbes.Length} shopLights={lights}/{look.shopLights.Length}");

    var req = new RenderPipeline.StandardRequest { destination = rt };
    if (RenderPipeline.SupportsRenderRequest(cam, req)) RenderPipeline.SubmitRenderRequest(cam, req);
    else { cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; }
    RenderTexture.active = rt;
    tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
    tex.Apply();
    RenderTexture.active = null;
    System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, $"q{level}_facade.png"), tex.EncodeToPNG());
}
GameServices.Settings.Quality = original;
Object.DestroyImmediate(go);
rt.Release();
return report.ToString();
