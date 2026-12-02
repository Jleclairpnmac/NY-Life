using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;

namespace NycGame.EditorTools
{
    /// <summary>Renders the web build at one pixel per CSS pixel; high-DPI screens otherwise draw 4x the pixels.</summary>
    public static class WebBuildPostprocess
    {
        [PostProcessBuild]
        static void OnPostprocessBuild(BuildTarget target, string path)
        {
            if (target != BuildTarget.WebGL) return;
            string index = Path.Combine(path, "index.html");
            if (!File.Exists(index)) return;
            string html = File.ReadAllText(index);
            if (html.Contains("devicePixelRatio: 1,")) return;
            File.WriteAllText(index, html.Replace("var config = {", "var config = {\n        devicePixelRatio: 1,"));
        }
    }
}
