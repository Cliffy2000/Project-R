// Copies the shared game data (cards, decks, keywords, locations) from the web demo's
// data folder into Resources/Data, so both versions read the same JSON.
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
        foreach (var file in Directory.GetFiles(src, "*.json"))
        {
            File.Copy(file, Path.Combine(Target, Path.GetFileName(file)), overwrite: true);
            n++;
        }
        AssetDatabase.Refresh();
        Debug.Log($"[SyncData] Copied {n} data files from {src}. Enter Play mode to use them.");
    }
}
