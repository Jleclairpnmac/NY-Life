var sw = System.Diagnostics.Stopwatch.StartNew();
NycGame.EditorTools.MaterialLibrary.RebuildAll();
return "materials rebuilt in " + sw.Elapsed.TotalSeconds.ToString("F1") + "s";
