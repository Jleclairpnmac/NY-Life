var path = System.IO.Directory.GetFiles("Library/PackageCache", "TMP Essential Resources.unitypackage", System.IO.SearchOption.AllDirectories)[0];
UnityEditor.AssetDatabase.ImportPackage(path, false);
return "queued import of " + path;
