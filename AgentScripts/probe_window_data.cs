using System.Collections.Generic;
using UnityEngine;
using UnityEditor.SceneManagement;

EditorSceneManager.OpenScene("Assets/Scenes/City.unity", OpenSceneMode.Single);
var sb = new System.Text.StringBuilder();
var block = GameObject.Find("Block_1_1");
var mf = block.transform.Find("Detail").GetComponent<MeshFilter>();
var mr = mf.GetComponent<MeshRenderer>();
var mesh = mf.sharedMesh;
var data = new List<Vector4>();
mesh.GetUVs(2, data);
sb.AppendLine($"verts={mesh.vertexCount} uv2={data.Count} subs={mesh.subMeshCount}");
for (int s = 0; s < mesh.subMeshCount; s++)
{
    var mat = mr.sharedMaterials[s];
    if (mat == null || mat.name != "InteriorWindow") continue;
    var tris = mesh.GetTriangles(s);
    var lit = new int[3];
    var rooms = new int[16];
    var seen = new HashSet<int>();
    foreach (int i in tris)
    {
        if (!seen.Add(i)) continue;
        lit[Mathf.Clamp((int)data[i].y, 0, 2)]++;
        rooms[Mathf.Clamp((int)data[i].x, 0, 15)]++;
    }
    sb.AppendLine($"shader={mat.shader.name} lit0={lit[0]} lit1={lit[1]} lit2={lit[2]} rooms={string.Join(",", rooms)}");
    sb.AppendLine($"rooms tex={mat.GetTexture("_Rooms")} palette={mat.GetTexture("_Palette")}");
}
return sb.ToString();
