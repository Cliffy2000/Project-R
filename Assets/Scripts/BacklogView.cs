// The dialogue's backlog: the lines of the conversation playing (its dialogue id), from its
// first up to the one on screen, each with its speaker's name as the name plate shows it
// (none for narration, which is in italics), in a panel the player scrolls, the newest at the
// bottom. DialogueView opens it (the Log button, or the mouse wheel rolled up over a
// conversation) and holds the conversation still while it's open (no typing, no Auto, clicks
// and keys don't move on). It closes on a click outside the panel, Escape, or the wheel rolled
// down past the newest line. It follows the language while open. Not for captions.

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class BacklogView : MonoBehaviour
{
    [SerializeField] ScrollRect scroll;
    [Tooltip("One line of the backlog (its Name and Text), copied for each line; it stays hidden itself.")]
    [SerializeField] RectTransform entryTemplate;

    readonly List<RectTransform> _entries = new();
    DialogueDef _def;
    int _upTo;
    float _nameSize = -1f, _textSize = -1f; // the template's sizes, before the language's offset
    bool _openedThisFrame;

    public bool IsOpen => gameObject.activeSelf;

    // Shows this conversation's lines, from its first to upTo (the one on screen).
    public void Open(DialogueDef def, int upTo)
    {
        _def = def;
        _upTo = upTo;
        gameObject.SetActive(true);
        Fill();
        _openedThisFrame = true;
    }

    // Hooked to the click catcher around the panel.
    public void Close() => gameObject.SetActive(false);

    void OnEnable() => Language.Changed += Fill;
    void OnDisable() => Language.Changed -= Fill;

    void Fill()
    {
        if (_def == null || !gameObject.activeSelf) return;
        var name = entryTemplate.Find("Name").GetComponent<TMP_Text>();
        var text = entryTemplate.Find("Text").GetComponent<TMP_Text>();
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
            var t = e.Find("Text").GetComponent<TMP_Text>();
            n.gameObject.SetActive(speaker != null);
            n.text = speaker ?? "";
            n.fontSize = _nameSize + Language.TextSizeOffset;
            t.text = line.Text != null ? Language.Get(line.Text) : "";
            t.fontSize = _textSize + Language.TextSizeOffset;
            t.fontStyle = speaker == null ? FontStyles.Italic : FontStyles.Normal;
        }
        // The newest line at the bottom, in view.
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
        scroll.verticalNormalizedPosition = 0f;
    }

    void Update()
    {
        var k = Keyboard.current;
        if (k != null && k.escapeKey.wasPressedThisFrame) { Close(); return; }
        // Rolled down at the bottom (or with nothing to scroll): back to the conversation. Not
        // on the frame it opened, whose wheel roll opened it.
        var m = Mouse.current;
        bool atBottom = scroll.verticalNormalizedPosition <= 0.001f || scroll.content.rect.height <= scroll.viewport.rect.height;
        if (!_openedThisFrame && m != null && m.scroll.ReadValue().y < 0f && atBottom) Close();
        _openedThisFrame = false;
    }
}
