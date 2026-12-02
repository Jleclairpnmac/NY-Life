var sb = new System.Text.StringBuilder();
foreach (var id in new[] { "fire_hydrant", "metal_trash_can", "street_lamp_01", "potted_plant_02", "sofa_03" })
{
    var go = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>($"Assets/ThirdParty/PolyHaven/Models/{id}/{id}.fbx");
    foreach (var r in go.GetComponentsInChildren<UnityEngine.Renderer>())
    {
        var mats = new System.Collections.Generic.List<string>();
        foreach (var m in r.sharedMaterials) mats.Add(m ? m.name : "null");
        sb.AppendLine($"{id}: {r.name} parent={r.transform.parent?.name} center={r.bounds.center} size={r.bounds.size} tris={r.GetComponent<UnityEngine.MeshFilter>().sharedMesh.triangles.Length / 3} mats={string.Join(",", mats)}");
    }
}
return sb.ToString();
