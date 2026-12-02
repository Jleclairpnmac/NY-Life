var sw = System.Diagnostics.Stopwatch.StartNew();
NycGame.EditorTools.WorldBuilder.BuildAll();
return "world built in " + sw.Elapsed.TotalSeconds.ToString("F0") + "s";
