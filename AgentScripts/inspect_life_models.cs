UnityEditor.AssetDatabase.Refresh();
var sb = new System.Text.StringBuilder();
var paths = new System.Collections.Generic.List<string>();
foreach (var dir in new[] { "Assets/ThirdParty/Quaternius/Vehicles", "Assets/ThirdParty/Quaternius/People", "Assets/ThirdParty/Quaternius/Animals" })
    foreach (var f in System.IO.Directory.GetFiles(dir))
        if (f.EndsWith(".glb") || f.EndsWith(".fbx")) paths.Add(f.Replace('\\', '/'));
foreach (var path in paths)
{
    var go = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
    if (go == null) { sb.AppendLine($"{path}: not imported ({UnityEditor.AssetImporter.GetAtPath(path)?.GetType().Name})"); continue; }
    int tris = 0, verts = 0; var mats = new System.Collections.Generic.List<string>();
    float height = 0f; var size = UnityEngine.Vector3.zero;
    foreach (var r in go.GetComponentsInChildren<UnityEngine.Renderer>())
    {
        UnityEngine.Mesh mesh = r is UnityEngine.SkinnedMeshRenderer s ? s.sharedMesh : r.GetComponent<UnityEngine.MeshFilter>().sharedMesh;
        tris += mesh.triangles.Length / 3; verts += mesh.vertexCount;
        foreach (var m in r.sharedMaterials) mats.Add(m ? m.name : "null");
        if (r is UnityEngine.SkinnedMeshRenderer smr)
        {
            var inst = UnityEngine.Object.Instantiate(go);
            var baked = new UnityEngine.Mesh();
            inst.GetComponentInChildren<UnityEngine.SkinnedMeshRenderer>().BakeMesh(baked, true);
            height = baked.bounds.size.y; size = baked.bounds.size;
            UnityEngine.Object.DestroyImmediate(inst);
        }
        else size = UnityEngine.Vector3.Max(size, r.bounds.size);
    }
    var clips = new System.Collections.Generic.List<string>();
    foreach (var a in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path))
        if (a is UnityEngine.AnimationClip c && !c.name.StartsWith("__preview")) clips.Add($"{c.name}({c.length:F2}s{(c.legacy ? ",legacy" : "")})");
    var anim = go.GetComponentInChildren<UnityEngine.Animator>() != null ? "Animator" : go.GetComponentInChildren<UnityEngine.Animation>() != null ? "Animation" : "none";
    sb.AppendLine($"{System.IO.Path.GetFileName(path)}: tris={tris} verts={verts} size={size} importer={UnityEditor.AssetImporter.GetAtPath(path).GetType().Name} anim={anim} mats=[{string.Join(",", mats)}] clips=[{string.Join(",", clips)}]");
}
return sb.ToString();
