using System.Collections.Generic;
using UnityEngine;
using UnityEditor.SceneManagement;

// Worst-case triangles per capture view: every renderer in the frustum at its highest LOD.
EditorSceneManager.OpenScene("Assets/Scenes/City.unity", OpenSceneMode.Single);
var lowerLod = new HashSet<Renderer>();
foreach (var g in Object.FindObjectsByType<LODGroup>())
{
    var lods = g.GetLODs();
    var top = new HashSet<Renderer>(lods[0].renderers);
    for (int i = 1; i < lods.Length; i++)
        foreach (var r in lods[i].renderers) if (r != null && !top.Contains(r)) lowerLod.Add(r);
}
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
var sb = new System.Text.StringBuilder();
foreach (var v in views)
{
    go.transform.SetPositionAndRotation(v.pos, Quaternion.LookRotation(v.look - v.pos));
    var planes = GeometryUtility.CalculateFrustumPlanes(cam);
    long tris = 0; int count = 0;
    foreach (var r in renderers)
    {
        if (!r.enabled || lowerLod.Contains(r) || !GeometryUtility.TestPlanesAABB(planes, r.bounds)) continue;
        var mf = r.GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null) continue;
        var m = mf.sharedMesh;
        for (int s = 0; s < m.subMeshCount; s++) tris += m.GetIndexCount(s) / 3;
        count++;
    }
    sb.AppendLine($"{v.name}: renderers={count} triangles={tris / 1000}k");
}
Object.DestroyImmediate(go);
return sb.ToString();
