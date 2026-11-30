// Shows a text in the current language: put it on a text object and give it a key from
// Data/Text (e.g. "settings.fast"). It updates when the language changes. {name}
// placeholders in the text are filled from Values; a value starting with @ is itself a
// key (e.g. "@decks.arrow-lightning.pairing"). Game code changes values with SetValue.
// The text's size is its own size plus the language's text size offset (see Language).
// In Edit mode the text object keeps whatever it was typed with, as a preview.

using System;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
public sealed class LocalizedText : MonoBehaviour
{
    [Serializable]
    public struct Value
    {
        public string name;
        public string value;
    }

    [SerializeField] string key;
    [SerializeField] Value[] values = Array.Empty<Value>();

    TMP_Text _text;
    float _baseSize = -1f; // the size set on the text object, before the language's offset

    public string Key { get => key; set { key = value; Apply(); } }

    void OnEnable()
    {
        Language.Changed += Apply;
        Apply();
    }

    void OnDisable() => Language.Changed -= Apply;

    public void SetValue(string name, string value)
    {
        for (int i = 0; i < values.Length; i++)
            if (values[i].name == name) { values[i].value = value; Apply(); return; }
        Array.Resize(ref values, values.Length + 1);
        values[values.Length - 1] = new Value { name = name, value = value };
        Apply();
    }

    void Apply()
    {
        if (!Language.Ready) return;
        if (_text == null) _text = GetComponent<TMP_Text>();
        if (_baseSize < 0f) _baseSize = _text.fontSize;
        _text.fontSize = _baseSize + Language.TextSizeOffset;
        string s = Language.Get(key);
        foreach (var v in values)
        {
            if (string.IsNullOrEmpty(v.name)) continue;
            string filled = v.value != null && v.value.StartsWith("@") ? Language.Get(v.value.Substring(1)) : v.value;
            s = s.Replace("{" + v.name + "}", filled);
        }
        _text.text = s;
    }
}
