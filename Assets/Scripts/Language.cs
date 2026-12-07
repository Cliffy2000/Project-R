// The game's languages and the current one. Each language is a set of text files
// (Data/Text/<code>/*.json): flat lists of "key": "text", merged into one table per
// language. Switching changes every LocalizedText on screen at once, and the choice is
// remembered between sessions. A key missing in a language shows the first language's
// text (English), and a key missing everywhere shows the key itself.
// Each language also picks the fonts behind the UI fonts (Segoe UI): Segoe UI always draws
// digits, Latin letters and punctuation, and only the characters it lacks come from the
// language's own font (PuHuiTi for Chinese, Zen Kaku Gothic New for Japanese), so numbers
// look the same in every language.
// Adding a language: a Data/Text/<code> folder with the same files, an entry here, and an
// option in the settings panel.

using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

[DefaultExecutionOrder(-1000)] // loaded before any text asks for it
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // Awake sets everything again each session
public sealed class Language : MonoBehaviour
{
    [Serializable]
    public sealed class Entry
    {
        public string code;       // "en", "zh", "ja"
        public TextAsset[] files; // this language's text files
        [Tooltip("For each UI font, the fonts that draw the characters it lacks in this language (Chinese or Japanese), in order. The UI font itself always draws digits, Latin letters and punctuation.")]
        public FontFallback[] fonts;
        [Tooltip("Points added to every localized text's size in this language (Chinese and Japanese characters read smaller than Latin at the same size).")]
        public float textSizeOffset;
    }

    [Serializable]
    public sealed class FontFallback
    {
        public TMP_FontAsset font;
        public TMP_FontAsset[] fallbacks;
    }

    [Tooltip("The first one is the default and the fallback for missing text.")]
    [SerializeField] Entry[] languages;

    const string SavedKey = "language";
    static Language _instance;
    static Dictionary<string, string> _current = new Dictionary<string, string>();
    static Dictionary<string, string> _fallback = new Dictionary<string, string>();

    public static string Current { get; private set; }
    public static float TextSizeOffset { get; private set; }
    public static bool Ready => _instance != null;
    public static event Action Changed;

    // While locked, the language can't be changed (a cinematic's captions, whose rows differ by language).
    public static bool Locked
    {
        get => _locked;
        set { if (_locked == value) return; _locked = value; LockChanged?.Invoke(); }
    }
    public static event Action LockChanged;
    static bool _locked;

    void Awake()
    {
        _instance = this;
        _locked = false;
        _tables.Clear();
        _fallback = Table(languages[0]);
        string saved = PlayerPrefs.GetString(SavedKey, SystemCode());
        Use(Find(saved) ?? languages[0]);
    }

    // With no saved choice: the system's language (the browser's, in a web build) if it's one
    // of ours, else the default.
    string SystemCode() => Application.systemLanguage switch
    {
        SystemLanguage.Chinese or SystemLanguage.ChineseSimplified or SystemLanguage.ChineseTraditional => "zh",
        SystemLanguage.Japanese => "ja",
        _ => languages[0].code,
    };

    void OnDestroy()
    {
        // Font assets keep the first language's fallbacks when not playing.
        UseFonts(languages[0]);
        if (_instance == this) _instance = null;
    }

    public static void Set(string code)
    {
        if (_instance == null || _locked || code == Current) return;
        var entry = _instance.Find(code);
        if (entry == null) { Debug.LogWarning($"[Language] No language '{code}'"); return; }
        _instance.Use(entry);
        PlayerPrefs.SetString(SavedKey, code);
        PlayerPrefs.Save();
        Changed?.Invoke();
        // Texts whose words didn't change (like the 日 and 中 labels) still redraw in the new fonts.
        foreach (var t in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include)) t.SetAllDirty();
    }

    public static string Get(string key)
    {
        if (string.IsNullOrEmpty(key)) return "";
        if (_current.TryGetValue(key, out var text) || _fallback.TryGetValue(key, out text)) return text;
        return key;
    }

    // Whether the current language itself has this text (not falling back to the first language's).
    public static bool Has(string key) => !string.IsNullOrEmpty(key) && _current.ContainsKey(key);

    // Every language's code, and a text in any of them (for checks that cover every language).
    public static IEnumerable<string> Codes
    {
        get { if (_instance != null) foreach (var l in _instance.languages) yield return l.code; }
    }

    public static string GetIn(string code, string key)
    {
        if (_instance == null) return key;
        if (!_tables.TryGetValue(code, out var table))
        {
            var entry = _instance.Find(code);
            if (entry == null) return key;
            _tables[code] = table = Table(entry);
        }
        return table.TryGetValue(key, out var text) || _fallback.TryGetValue(key, out text) ? text : key;
    }

    static readonly Dictionary<string, Dictionary<string, string>> _tables = new();

    Entry Find(string code) => Array.Find(languages, l => l.code == code);

    void Use(Entry entry)
    {
        Current = entry.code;
        TextSizeOffset = entry.textSizeOffset;
        _current = entry == languages[0] ? _fallback : Table(entry);
        UseFonts(entry);
    }

    static void UseFonts(Entry entry)
    {
        if (entry.fonts == null) return;
        foreach (var f in entry.fonts)
        {
            if (f.font == null) continue;
            f.font.fallbackFontAssetTable = new List<TMP_FontAsset>(f.fallbacks ?? Array.Empty<TMP_FontAsset>());
            // A font remembers which fallback drew each character; forget that, so the
            // shared characters (森, 中, ...) come from this language's font.
            f.font.ReadFontAssetDefinition();
        }
    }

    static Dictionary<string, string> Table(Entry entry)
    {
        var table = new Dictionary<string, string>();
        foreach (var file in entry.files)
        {
            if (file == null) continue;
            foreach (var kv in FlatJson.Parse(file.text, file.name))
                if (!kv.Key.StartsWith("_")) table[kv.Key] = kv.Value; // "_about" notes are skipped
        }
        return table;
    }

    // Reads a flat JSON object of string values ({"key": "text", ...}).
    static class FlatJson
    {
        public static List<KeyValuePair<string, string>> Parse(string s, string name)
        {
            var list = new List<KeyValuePair<string, string>>();
            int i = 0;
            try
            {
                Skip(s, ref i); Expect(s, ref i, '{');
                Skip(s, ref i);
                if (s[i] == '}') return list;
                while (true)
                {
                    Skip(s, ref i); string key = Str(s, ref i);
                    Skip(s, ref i); Expect(s, ref i, ':');
                    Skip(s, ref i); string value = Str(s, ref i);
                    list.Add(new KeyValuePair<string, string>(key, value));
                    Skip(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    Expect(s, ref i, '}');
                    return list;
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[Language] {name}: not a flat list of texts near character {i} ({e.Message})");
                return list;
            }
        }

        static void Skip(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

        static void Expect(string s, ref int i, char c)
        {
            if (i >= s.Length || s[i] != c) throw new FormatException($"expected '{c}'");
            i++;
        }

        static string Str(string s, ref int i)
        {
            Expect(s, ref i, '"');
            var sb = new StringBuilder();
            while (s[i] != '"')
            {
                char c = s[i++];
                if (c != '\\') { sb.Append(c); continue; }
                char e = s[i++];
                switch (e)
                {
                    case 'n': sb.Append('\n'); break;
                    case 't': sb.Append('\t'); break;
                    case 'r': sb.Append('\r'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'u': sb.Append((char)Convert.ToInt32(s.Substring(i, 4), 16)); i += 4; break;
                    default: sb.Append(e); break; // \" \\ \/
                }
            }
            i++;
            return sb.ToString();
        }
    }
}
