// Every player build ships trimmed fonts, on its own: before the build, each TrueType font
// file in Assets is cut down to the characters the game can show (FontSubsetter: all the
// text files, whatever they say at the moment of the build, plus the common punctuation and
// the kana) and reimported; right after the build, success or failure, the full fonts are
// put back, so the editor and the repo only ever see the full ones. The full files wait in
// Library/FontSubsetBackup while the build runs; if the editor stops in the middle, they're
// put back the next time it opens. The Console says how much each build saved.

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

[InitializeOnLoad]
sealed class FontSubsetBuild : IPreprocessBuildWithReport, IPostprocessBuildWithReport
{
    const string Backup = "Library/FontSubsetBackup";
    const string List = Backup + "/fonts.txt"; // guid <tab> path, a line per swapped font

    public int callbackOrder => -1000; // before anything else reads the fonts

    static FontSubsetBuild() => EditorApplication.delayCall += Restore; // a build cut short

    public void OnPreprocessBuild(BuildReport report)
    {
        Restore();
        var chars = FontSubsetter.GameCharacters(Application.dataPath);
        Directory.CreateDirectory(Backup);
        var swapped = new List<string>();
        long before = 0, after = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Font", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase)) continue;
            var full = File.ReadAllBytes(path);
            var trimmed = FontSubsetter.Subset(full, chars);
            if (trimmed == null || trimmed.Length >= full.Length) continue;
            // The full file is safe (and listed) before the trimmed one replaces it.
            File.WriteAllBytes(Path.Combine(Backup, guid + ".ttf"), full);
            File.AppendAllText(List, guid + "\t" + path + "\n");
            File.WriteAllBytes(path, trimmed);
            swapped.Add(path);
            before += full.Length;
            after += trimmed.Length;
        }
        foreach (var path in swapped) AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        EditorApplication.delayCall += Restore; // once the build is over, even a failed one
        Debug.Log($"Fonts trimmed for the build: {swapped.Count} fonts, {before / 1048576f:F1} MB to {after / 1048576f:F1} MB, {chars.Count} characters kept.");
    }

    public void OnPostprocessBuild(BuildReport report) => Restore();

    // The full fonts back where they were, reimported.
    static void Restore()
    {
        if (!File.Exists(List)) return;
        var restored = new List<string>();
        foreach (var line in File.ReadAllLines(List))
        {
            var parts = line.Split('\t');
            if (parts.Length != 2) continue;
            string saved = Path.Combine(Backup, parts[0] + ".ttf");
            if (!File.Exists(saved)) continue;
            File.Copy(saved, parts[1], true);
            restored.Add(parts[1]);
        }
        foreach (var path in restored) AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        Directory.Delete(Backup, true);
    }
}
