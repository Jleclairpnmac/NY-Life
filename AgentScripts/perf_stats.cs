using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor.SceneManagement;
using System.Linq;

EditorSceneManager.OpenScene("Assets/Scenes/City.unity", OpenSceneMode.Single);
var sb = new System.Text.StringBuilder();
var groups = Object.FindObjectsByType<MeshRenderer>()
    .Select(r => (r, mf: r.GetComponent<MeshFilter>()))
    .Where(x => x.mf && x.mf.sharedMesh)
    .GroupBy(x => x.mf.sharedMesh.name.StartsWith("Block") ? "Block meshes" : x.mf.sharedMesh.name)
    .Select(g => (name: g.Key, count: g.Count(), tris: g.Sum(x => (long)x.mf.sharedMesh.triangles.Length / 3), shadow: g.Count(x => x.r.shadowCastingMode != ShadowCastingMode.Off)))
    .OrderByDescending(g => g.tris).Take(12);
foreach (var g in groups) sb.AppendLine($"{g.name}: {g.count} objects, {g.tris / 1000}k tris total, {g.shadow} cast shadows");
var lights = Object.FindObjectsByType<Light>();
sb.AppendLine($"lights: {lights.Length} ({lights.Count(l => l.type == LightType.Point)} point)");
string[] names = QualitySettings.names;
var webIndex = 1;
var asset = QualitySettings.GetRenderPipelineAssetAt(webIndex) as UniversalRenderPipelineAsset;
sb.AppendLine($"WebGL tier {names[webIndex]}: renderScale {asset.renderScale} msaa {asset.msaaSampleCount} hdr {asset.supportsHDR} shadowDist {asset.shadowDistance} shadowRes {asset.mainLightShadowmapResolution} cascades {asset.shadowCascadeCount} addLights {asset.additionalLightsRenderingMode} perObj {asset.maxAdditionalLightsCount} softShadows {asset.supportsSoftShadows}");
return sb.ToString();
