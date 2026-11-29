// Copies the shared game data (cards, decks, keywords, locations, strings...) from the web
// demo's data folder into Resources/Data, so both versions read the same JSON, then rebakes
// the Chinese font for any new characters.
// Menu: Tools > Adventure Deck > Sync data from web demo.

using System.IO;
using UnityEditor;
using UnityEngine;

public static class SyncData
{
    const string WebData = "../adv-balatro-game-demo/data";
    const string Target = "Assets/Game/Resources/Data";

    [MenuItem("Tools/Adventure Deck/Sync data from web demo")]
    public static void Sync()
    {
        string src = Path.GetFullPath(Path.Combine(Application.dataPath, "..", WebData));
        if (!Directory.Exists(src))
        {
            Debug.LogError($"[SyncData] Web demo data folder not found: {src}");
            return;
        }
        Directory.CreateDirectory(Target);
        int n = 0;
        // data/*.json and data/text/*.json (names and text in each language), same layout.
        foreach (var file in Directory.GetFiles(src, "*.json", SearchOption.AllDirectories))
        {
            string rel = Path.GetRelativePath(src, file);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(Target, rel)));
            File.Copy(file, Path.Combine(Target, rel), overwrite: true);
            n++;
        }
        // The Chinese font subset, cut by the web project for the same text.
        string subset = Path.GetFullPath(Path.Combine(src, "..", "assets", "fonts", "PuHuiTi-subset.ttf"));
        if (File.Exists(subset)) File.Copy(subset, "Assets/Game/Fonts/PuHuiTi-subset.ttf", overwrite: true);
        AssetDatabase.Refresh();
        BuildCjkFont.Build(); // new Chinese text may need new glyphs
        Debug.Log($"[SyncData] Copied {n} data files from {src}. Enter Play mode to use them.");
    }
}
