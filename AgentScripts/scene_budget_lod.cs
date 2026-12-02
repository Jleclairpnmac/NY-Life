using System.Collections.Generic;
using UnityEngine;
using UnityEditor.SceneManagement;

// Triangles per view with LOD selection as Unity does it for a given QualitySettings.lodBias (Low 0.45, High 1.7).
EditorSceneManager.OpenScene("Assets/Scenes/City.unity", OpenSceneMode.Single);
var groups = Object.FindObjectsByType<LODGroup>();
var inGroup = new HashSet<Renderer>();
foreach (var g in groups) foreach (var l in g.GetLODs()) foreach (var r in l.renderers) if (r != null) inGroup.Add(r);

var go = new GameObject("BudgetCam");
var cam = go.AddComponent<Camera>();
cam.fieldOfView = 60; cam.nearClipPlane = 0.1f; cam.farClipPlane = 3000; cam.aspect = 16f / 9f;
var views = new (string name, Vector3 pos, Vector3 look)[]
{
    ("b1_street", new Vector3(255f, 1.7f, 250f), new Vector3(255f, 12f, 330f)),
    ("b2_facade", new Vector3(300f, 1.7f, 252f), new Vector3(330f, 10f, 275f)),
    ("b3_avenue_up", new Vector3(415f, 1.7f, 200f), new Vector3(470f, 60f, 260f)),
    ("b4_skyline", new Vector3(415f, 230f, 310f), new Vector3(200f, 80f, 150f)),
    ("b6_walkups", new Vector3(240f, 6f, 252f), new Vector3(200f, 18f, 275f)),
};
var renderers = Object.FindObjectsByType<MeshRenderer>();
long Tris(Renderer r)
{
    var mf = r.GetComponent<MeshFilter>();
    if (mf == null || mf.sharedMesh == null) return 0;
    long t = 0;
    for (int s = 0; s < mf.sharedMesh.subMeshCount; s++) t += mf.sharedMesh.GetIndexCount(s) / 3;
    return t;
}
float halfTan = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
var sb = new System.Text.StringBuilder();
foreach (float bias in new[] { 0.45f, 1f, 1.7f })
foreach (var v in views)
{
    go.transform.SetPositionAndRotation(v.pos, Quaternion.LookRotation(v.look - v.pos));
    var planes = GeometryUtility.CalculateFrustumPlanes(cam);
    long tris = 0;
    foreach (var r in renderers)
        if (r.enabled && !inGroup.Contains(r) && GeometryUtility.TestPlanesAABB(planes, r.bounds)) tris += Tris(r);
    foreach (var g in groups)
    {
        var t = g.transform;
        float size = g.size * Mathf.Max(Mathf.Abs(t.lossyScale.x), Mathf.Abs(t.lossyScale.y), Mathf.Abs(t.lossyScale.z));
        float dist = Vector3.Distance(v.pos, t.TransformPoint(g.localReferencePoint));
        float height = size / (2f * Mathf.Max(dist, 0.01f) * halfTan) * bias;
        var lods = g.GetLODs();
        for (int i = 0; i < lods.Length; i++)
        {
            if (height < lods[i].screenRelativeTransitionHeight) continue;
            foreach (var r in lods[i].renderers)
                if (r != null && r.enabled && GeometryUtility.TestPlanesAABB(planes, r.bounds)) tris += Tris(r);
            break;
        }
    }
    sb.AppendLine($"bias {bias} {v.name}: triangles={tris / 1000}k");
}
Object.DestroyImmediate(go);
return sb.ToString();
