var sb = new System.Text.StringBuilder();
foreach (var path in new[] { "Assets/ThirdParty/Quaternius/People/Man_Suit.glb", "Assets/ThirdParty/Quaternius/People/Woman.glb", "Assets/ThirdParty/Quaternius/Animals/Pigeon.glb" })
{
    var src = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
    var go = UnityEngine.Object.Instantiate(src);
    var smr = go.GetComponentInChildren<UnityEngine.SkinnedMeshRenderer>();
    UnityEngine.AnimationClip walk = null;
    foreach (var a in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path))
        if (a is UnityEngine.AnimationClip c && (c.name.EndsWith("Walk"))) walk = c;
    if (walk != null) walk.SampleAnimation(go, 0.1f);
    var baked = new UnityEngine.Mesh();
    smr.BakeMesh(baked, false);
    var v = baked.vertices;
    var mn = UnityEngine.Vector3.one * 1e9f; var mx = -mn;
    foreach (var p in v) { var w = smr.transform.TransformPoint(p); mn = UnityEngine.Vector3.Min(mn, w); mx = UnityEngine.Vector3.Max(mx, w); }
    var baked2 = new UnityEngine.Mesh();
    smr.BakeMesh(baked2, true);
    var mn2 = UnityEngine.Vector3.one * 1e9f; var mx2 = -mn2;
    foreach (var p in baked2.vertices) { var w = smr.transform.TransformPoint(p); mn2 = UnityEngine.Vector3.Min(mn2, w); mx2 = UnityEngine.Vector3.Max(mx2, w); }
    sb.AppendLine($"== {path} root={go.transform.localScale} smrParent={smr.transform.parent?.name} rootBone={smr.rootBone?.name} bones={smr.bones.Length}");
    sb.AppendLine($"  noScale world min={mn} max={mx}   useScale world min={mn2} max={mx2}  rendererBounds={smr.bounds}");
    foreach (var t in go.GetComponentsInChildren<UnityEngine.Transform>())
    {
        string n = t.name.ToLowerInvariant();
        if (n.Contains("foot") || n.Contains("toe") || n.Contains("head") || n.Contains("hips") || n.Contains("armature") || n.Contains("beak") || n.Contains("root"))
            sb.AppendLine($"  {t.name} world={t.position:F3} parent={t.parent?.name} lossy={t.lossyScale:F2}");
    }
    UnityEngine.Object.DestroyImmediate(go);
}
return sb.ToString();
