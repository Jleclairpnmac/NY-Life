var sb = new System.Text.StringBuilder();
foreach (var path in new[] {
    "Assets/ThirdParty/Quaternius/Vehicles/Sedan_A.glb", "Assets/ThirdParty/Quaternius/Vehicles/Taxi.glb", "Assets/ThirdParty/Quaternius/Vehicles/Bus.fbx",
    "Assets/ThirdParty/Quaternius/People/Man_Suit.glb", "Assets/ThirdParty/Quaternius/People/Woman_Dress.glb", "Assets/ThirdParty/Quaternius/Animals/Pigeon.glb" })
{
    var go = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
    sb.AppendLine("== " + path);
    foreach (var t in go.GetComponentsInChildren<UnityEngine.Transform>())
    {
        var r = t.GetComponent<UnityEngine.Renderer>();
        if (r == null) continue;
        UnityEngine.Mesh mesh = r is UnityEngine.SkinnedMeshRenderer s ? s.sharedMesh : t.GetComponent<UnityEngine.MeshFilter>().sharedMesh;
        sb.AppendLine($"  {UnityEditor.AnimationUtility.CalculateTransformPath(t, go.transform)} {r.GetType().Name} pos={t.position} rot={t.rotation.eulerAngles} lossy={t.lossyScale} subs={mesh.subMeshCount} bounds={mesh.bounds.size} uv={mesh.uv.Length > 0} readable={mesh.isReadable}");
        foreach (var m in r.sharedMaterials)
        {
            string col = m == null ? "-" : m.HasProperty("baseColorFactor") ? m.GetColor("baseColorFactor").ToString() : m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString() : m.HasProperty("_Color") ? m.GetColor("_Color").ToString() : "?";
            string tex = m != null && m.mainTexture != null ? m.mainTexture.name : "";
            sb.AppendLine($"     mat {(m ? m.name : "null")} shader={(m ? m.shader.name : "")} col={col} tex={tex}");
        }
    }
    var animator = go.GetComponentInChildren<UnityEngine.Animator>();
    sb.AppendLine($"  animator={(animator != null)} avatar={(animator != null && animator.avatar != null ? animator.avatar.name : "none")} ctrl={(animator != null && animator.runtimeAnimatorController != null)}");
    foreach (var a in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path))
        if (a is UnityEngine.AnimationClip c && !c.name.StartsWith("__preview")) sb.Append($"{c.name} ");
    sb.AppendLine();
}
return sb.ToString();
