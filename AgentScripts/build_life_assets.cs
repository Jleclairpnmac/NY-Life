var assets = NycGame.EditorTools.LifeAssetBuilder.BuildAll();
var sb = new System.Text.StringBuilder();
void Report(UnityEngine.GameObject prefab, string extra)
{
    int tris = 0, mats = 0;
    var size = UnityEngine.Vector3.zero;
    foreach (var r in prefab.GetComponentsInChildren<UnityEngine.Renderer>())
    {
        var mesh = r is UnityEngine.SkinnedMeshRenderer s ? s.sharedMesh : r.GetComponent<UnityEngine.MeshFilter>().sharedMesh;
        tris += mesh.triangles.Length / 3;
        mats += r.sharedMaterials.Length;
    }
    var inst = UnityEngine.Object.Instantiate(prefab);
    var b = new UnityEngine.Bounds();
    bool first = true;
    foreach (var r in inst.GetComponentsInChildren<UnityEngine.Renderer>())
    {
        UnityEngine.Bounds rb;
        if (r is UnityEngine.SkinnedMeshRenderer smr)
        {
            var baked = new UnityEngine.Mesh();
            smr.BakeMesh(baked, true);
            rb = new UnityEngine.Bounds(smr.transform.TransformPoint(baked.vertices[0]), UnityEngine.Vector3.zero);
            foreach (var v in baked.vertices) rb.Encapsulate(smr.transform.TransformPoint(v));
        }
        else rb = r.bounds;
        if (first) { b = rb; first = false; } else b.Encapsulate(rb);
    }
    UnityEngine.Object.DestroyImmediate(inst);
    var animator = prefab.GetComponentInChildren<UnityEngine.Animator>();
    sb.AppendLine($"{UnityEditor.AssetDatabase.GetAssetPath(prefab)} tris={tris} mats={mats} size={b.size:F2} min={b.min:F2} {extra} ctrl={(animator != null && animator.runtimeAnimatorController != null ? animator.runtimeAnimatorController.name : "-")}");
}
foreach (var c in assets.cars) Report(c.prefab, $"len={c.length} w={c.weight}");
foreach (var p in assets.people) Report(p, "");
Report(assets.pigeon, "");
return sb.ToString();
