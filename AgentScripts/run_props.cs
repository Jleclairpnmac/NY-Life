var sw = System.Diagnostics.Stopwatch.StartNew();
NycGame.EditorTools.PropLibrary.RebuildAll();
var sb = new System.Text.StringBuilder("props rebuilt in " + sw.Elapsed.TotalSeconds.ToString("F1") + "s\n");
foreach (NycGame.EditorTools.Prop p in System.Enum.GetValues(typeof(NycGame.EditorTools.Prop)))
{
    var go = NycGame.EditorTools.PropLibrary.Get(p);
    var mesh = go.GetComponent<UnityEngine.MeshFilter>().sharedMesh;
    var mats = go.GetComponent<UnityEngine.MeshRenderer>().sharedMaterials;
    sb.AppendLine($"{p}: size={mesh.bounds.size} tris={System.Linq.Enumerable.Sum(System.Linq.Enumerable.Range(0, mesh.subMeshCount), i => (long)mesh.GetIndexCount(i)) / 3} mats={string.Join(",", System.Array.ConvertAll(mats, m => m ? m.name + (m.GetTexture("_BaseMap") ? "+tex" : "") : "null"))}");
}
return sb.ToString();
