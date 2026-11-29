// Languages (i18n.js): English and Chinese. Interface text comes from
// Resources/Data/strings.json by key; game content carries its Chinese beside the English
// in its own data file, under "zh", and the content classes pick the right one when read.
// The language is chosen in the settings; switching reloads the game (GameRoot).

using System.Collections.Generic;
using System.Text.RegularExpressions;
using Unity.Scripting.LifecycleManagement;

namespace AdvDeck.Core
{
    [NoAutoStaticsCleanup] // the current language is set again at the start of every session
    public static class Lang
    {
        public static readonly string[] Ids = { "en", "zh" };
        // Each option names itself in its own language (lang.* in strings.json, so the Chinese
        // font always has the glyph).
        public static string Label(string id) => MiniJson.S(MiniJson.O(MiniJson.Get(GameData.Strings, "en")), "lang." + id) ?? id;

        public static string Current { get; private set; } = "en";
        public static bool Zh => Current == "zh";

        public static void Set(string id) => Current = id == "zh" ? "zh" : "en";

        // A content field in the current language: the Chinese when there is one, else the English.
        public static string Pick(string en, string zh) => Zh && !string.IsNullOrEmpty(zh) ? zh : en;

        // Interface text by key, with {name} placeholders filled from name/value pairs:
        // Tr("hud.discardsLeft", "n", 3).
        public static string Tr(string key, params object[] args)
        {
            var table = MiniJson.O(MiniJson.Get(GameData.Strings, Current));
            string s = MiniJson.S(table, key) ?? MiniJson.S(MiniJson.O(MiniJson.Get(GameData.Strings, "en")), key) ?? key;
            if (args.Length == 0) return s;
            var values = new Dictionary<string, string>();
            for (int i = 0; i + 1 < args.Length; i += 2) values[args[i].ToString()] = args[i + 1]?.ToString() ?? "";
            return Regex.Replace(s, @"\{(\w+)\}", m => values.TryGetValue(m.Groups[1].Value, out var v) ? v : m.Value);
        }

        // The Chinese for a field of a data entry ({"zh": {field: ...}}), or null.
        public static string ZhOf(Dictionary<string, object> entry, string field) =>
            MiniJson.S(MiniJson.O(MiniJson.Get(entry, "zh")), field);
    }
}
