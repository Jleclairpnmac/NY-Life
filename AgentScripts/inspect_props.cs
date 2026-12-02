var sb = new System.Text.StringBuilder();
foreach (NycGame.EditorTools.Prop p in System.Enum.GetValues(typeof(NycGame.EditorTools.Prop)))
{
    var go = NycGame.EditorTools.PropLibrary.Get(p);
    var mf = go ? go.GetComponent<UnityEngine.MeshFilter>() : null;
    var mesh = mf ? mf.sharedMesh : null;
    var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>($"Assets/Game/Generated/Meshes/Prop_{p}.asset");
    sb.AppendLine($"{p}: go={(go != null)} mf={(mf != null)} mesh={(mesh != null)} asset={(asset != null)} assetSize={(asset ? asset.bounds.size.ToString() : "-")} assetVerts={(asset ? asset.vertexCount : -1)}");
}
return sb.ToString();
