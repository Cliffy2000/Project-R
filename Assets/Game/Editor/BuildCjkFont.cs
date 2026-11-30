// Builds the Chinese font: a dynamic font asset of Alibaba PuHuiTi (Regular), made from the
// web project's subset (tools/subset-font.mjs: only the CJK characters the game's text uses,
// about 300 KB), pre-filled with those characters, saved to Resources/Fonts/PuHuiTi and set
// as the panel's fallback font, so any label in any font shows Chinese through it. (Unity
// 6.7's text system only takes dynamic fonts as fallbacks, so the small font file ships.)
// Run again after the Chinese text changes (Sync data does it automatically).
// Menu: Tools > Adventure Deck > Build Chinese font.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

public static class BuildCjkFont
{
    const string SourceFont = "Assets/Game/Fonts/PuHuiTi-subset.ttf";
    const string Target = "Assets/Game/Resources/Fonts/PuHuiTi.asset";
    const string TextSettingsPath = "Assets/Game/UI/GameTextSettings.asset";
    const string PanelSettingsPath = "Assets/Game/UI/GamePanelSettings.asset";
    const string DataDir = "Assets/Game/Resources/Data";

    const int SamplingSize = 64;   // glyph detail in the SDF atlas
    const int Padding = 6;
    const int AtlasSize = 2048;

    // CJK ideographs, punctuation, kana and full-width forms: the glyphs the Latin fonts lack.
    static bool IsCjk(char c) =>
        (c >= 0x2E80 && c <= 0x2FDF) || (c >= 0x3000 && c <= 0x30FF) || (c >= 0x3400 && c <= 0x4DBF) ||
        (c >= 0x4E00 && c <= 0x9FFF) || (c >= 0xF900 && c <= 0xFAFF) || (c >= 0xFE30 && c <= 0xFE4F) || (c >= 0xFF00 && c <= 0xFFEF);

    public static string Characters()
    {
        // Latin too: the browser build can't load system fonts, so English shows in this font.
        var set = new SortedSet<char>();
        for (char c = (char)0x20; c <= (char)0x7E; c++) set.Add(c);
        foreach (var file in Directory.GetFiles(DataDir, "*.json", SearchOption.AllDirectories))
            foreach (char c in File.ReadAllText(file, Encoding.UTF8))
                if (IsCjk(c) || c > 0x7E) set.Add(c);
        return new string(set.ToArray());
    }

    [MenuItem("Tools/Adventure Deck/Build Chinese font")]
    public static string Build()
    {
        var font = AssetDatabase.LoadAssetAtPath<Font>(SourceFont);
        if (font == null) { Debug.LogError($"[BuildCjkFont] Missing {SourceFont}"); return "missing source font"; }
        string chars = Characters();

        var fa = FontAsset.CreateFontAsset(font, SamplingSize, Padding, GlyphRenderMode.SDFAA, AtlasSize, AtlasSize,
            AtlasPopulationMode.Dynamic, enableMultiAtlasSupport: true);
        fa.name = "PuHuiTi";
        fa.TryAddCharacters(chars, out string missing);

        // A fresh asset each time (the panel's text settings are pointed at it again below).
        Directory.CreateDirectory(Path.GetDirectoryName(Target));
        AssetDatabase.DeleteAsset(Target);
        AssetDatabase.CreateAsset(fa, Target);
        var saved = fa;
        for (int i = 0; i < fa.atlasTextures.Length; i++)
        {
            var tex = fa.atlasTextures[i];
            tex.name = $"PuHuiTi Atlas {i}";
            AssetDatabase.AddObjectToAsset(tex, saved);
        }
        fa.material.name = "PuHuiTi Material";
        AssetDatabase.AddObjectToAsset(fa.material, saved);

        EditorUtility.SetDirty(saved);

        // Every panel label falls back to it for Chinese.
        var ts = AssetDatabase.LoadAssetAtPath<PanelTextSettings>(TextSettingsPath);
        if (ts == null)
        {
            ts = ScriptableObject.CreateInstance<PanelTextSettings>();
            AssetDatabase.CreateAsset(ts, TextSettingsPath);
        }
        ts.fallbackFontAssets = new List<FontAsset> { saved };
        EditorUtility.SetDirty(ts);
        var ps = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
        if (ps != null) { ps.textSettings = ts; EditorUtility.SetDirty(ps); }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        string msg = $"{chars.Length} characters, {saved.atlasTextures.Length} atlas page(s), missing '{missing}'";
        Debug.Log($"[BuildCjkFont] {msg}");
        return msg;
    }

    // The UI font for the Editor and the browser build alike: Inter (SIL Open Font License,
    // Assets/Game/Fonts/Inter-LICENSE.txt) in the weights UiFonts uses, dynamic, pre-filled
    // with printable ASCII. Chinese falls back to PuHuiTi at runtime.
    [MenuItem("Tools/Adventure Deck/Build Inter fonts")]
    public static string BuildInterFonts()
    {
        var sb = new StringBuilder();
        foreach (var name in new[] { "Inter-Regular", "Inter-SemiBold", "Inter-Bold", "Inter-ExtraBold", "Inter-ExtraBoldItalic", "Inter-BlackItalic" })
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>($"Assets/Game/Fonts/{name}.ttf");
            if (font == null) { sb.Append($"missing {name}; "); continue; }
            var fa = FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
                AtlasPopulationMode.Dynamic, enableMultiAtlasSupport: true);
            fa.name = name;
            var ascii = new StringBuilder();
            for (char c = (char)0x20; c <= (char)0x7E; c++) ascii.Append(c);
            fa.TryAddCharacters(ascii.ToString(), out string missing);
            string target = $"Assets/Game/Resources/Fonts/{name}.asset";
            AssetDatabase.DeleteAsset(target);
            AssetDatabase.CreateAsset(fa, target);
            for (int i = 0; i < fa.atlasTextures.Length; i++)
            {
                fa.atlasTextures[i].name = $"{name} Atlas {i}";
                AssetDatabase.AddObjectToAsset(fa.atlasTextures[i], fa);
            }
            fa.material.name = $"{name} Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
            EditorUtility.SetDirty(fa);
            sb.Append($"{name}: missing '{missing}'; ");
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[BuildInterFonts] {sb}");
        return sb.ToString();
    }
}
