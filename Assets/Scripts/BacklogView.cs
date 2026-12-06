// The dialogue's backlog: the lines of the conversation playing (its dialogue id), from its
// first up to the one on screen, each with its speaker's name as the name plate shows it
// (none for narration, which is in italics), in a panel the newest at the bottom, which the
// mouse wheel scrolls once the lines run longer than it. DialogueView opens it (the Log
// button) and holds the conversation still while it's open (no typing, no Auto, clicks and
// keys don't move on). It closes on its X button in the top right corner, or Escape; the
// screen around it takes no clicks. It follows the language while open. Not for captions.
// A line's text sits in a TextBox the layout sizes, its height taken from the drawn text: TMP
// can't measure text with a superscript (<sup>) without failing, though it draws it fine.

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class BacklogView : MonoBehaviour
{
    [SerializeField] ScrollRect scroll;
    [Tooltip("One line of the backlog (its Name, and its Text in a TextBox), copied for each line; it stays hidden itself.")]
    [SerializeField] RectTransform entryTemplate;

    readonly List<RectTransform> _entries = new();
    DialogueDef _def;
    int _upTo;
    float _nameSize = -1f, _textSize = -1f; // the template's sizes, before the language's offset

    public bool IsOpen => gameObject.activeSelf;

    // Shows this conversation's lines, from its first to upTo (the one on screen).
    public void Open(DialogueDef def, int upTo)
    {
        _def = def;
        _upTo = upTo;
        gameObject.SetActive(true);
        Fill();
    }

    // Hooked to the X button.
    public void Close() => gameObject.SetActive(false);

    void OnEnable() => Language.Changed += Fill;
    void OnDisable() => Language.Changed -= Fill;

    void Fill()
    {
        if (_def == null || !gameObject.activeSelf) return;
        var name = entryTemplate.Find("Name").GetComponent<TMP_Text>();
        var text = entryTemplate.Find("TextBox/Text").GetComponent<TMP_Text>();
        if (_nameSize < 0f) { _nameSize = name.fontSize; _textSize = text.fontSize; }
        entryTemplate.gameObject.SetActive(false);
        int count = Mathf.Min(_upTo + 1, _def.Lines.Length);
        while (_entries.Count < count) _entries.Add(Instantiate(entryTemplate, entryTemplate.parent));
        for (int i = 0; i < _entries.Count; i++)
        {
            var e = _entries[i];
            e.gameObject.SetActive(i < count);
            if (i >= count) continue;
            var line = _def.Lines[i];
            string speaker = DialogueView.NameOf(_def, line);
            var n = e.Find("Name").GetComponent<TMP_Text>();
            var t = e.Find("TextBox/Text").GetComponent<TMP_Text>();
            n.gameObject.SetActive(speaker != null);
            n.text = speaker ?? "";
            n.fontSize = _nameSize + Language.TextSizeOffset;
            t.text = line.Text != null ? Language.Get(line.Text) : "";
            t.fontSize = _textSize + Language.TextSizeOffset;
            t.fontStyle = speaker == null ? FontStyles.Italic : FontStyles.Normal;
        }
        // The widths first, then each text drawn at its width gives its box's height.
        LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
        for (int i = 0; i < count; i++)
        {
            var box = _entries[i].Find("TextBox");
            var t = box.Find("Text").GetComponent<TMP_Text>();
            t.ForceMeshUpdate();
            var info = t.textInfo;
            box.GetComponent<LayoutElement>().preferredHeight =
                info.lineCount > 0 ? info.lineInfo[0].ascender - info.lineInfo[info.lineCount - 1].descender : 0f;
        }
        LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
        // The newest line at the bottom, in view.
        scroll.verticalNormalizedPosition = 0f;
    }

    void Update()
    {
        var k = Keyboard.current;
        if (k != null && k.escapeKey.wasPressedThisFrame) Close();
        // The wheel scrolls only lines longer than the panel (shorter ones stay put).
        scroll.vertical = scroll.content.rect.height > scroll.viewport.rect.height + 0.5f;
    }
}
