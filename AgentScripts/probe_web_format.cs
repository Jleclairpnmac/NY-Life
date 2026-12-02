using UnityEditor;

// Sets the WebGL override on the street reflection probes to uncompressed RGB9E5 (same as WorldBuilder.UncompressedOnWeb).
var sb = new System.Text.StringBuilder();
foreach (var name in new[] { "City_Hero", "City_RowNorth", "City_RowSouth" })
{
    string path = $"Assets/Game/Generated/Probes/{name}.exr";
    var importer = (TextureImporter)AssetImporter.GetAtPath(path);
    var web = importer.GetPlatformTextureSettings("WebGL");
    web.overridden = true;
    web.format = TextureImporterFormat.RGB9E5;
    web.maxTextureSize = 128;
    importer.SetPlatformTextureSettings(web);
    importer.SaveAndReimport();
    sb.AppendLine($"{name}: WebGL {importer.GetPlatformTextureSettings("WebGL").format}");
}
return sb.ToString();
