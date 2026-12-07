// Speech bubbles in a fight: plays a conversation (Data/dialogue.json, marked "bubbles")
// as bubbles over the speakers' standees, one line at a time. The tail points down at the
// speaker's head; the box hugs the line (up to maxWidth wide, wrapping onto more lines past
// that) and reaches out to the right, its left edge a fixed distance left of the tail
// (each speaker's tailAt of maxWidth). The bubble follows the standee (the walking bob too).
// Each line types out, stays a reading time that grows with its length, and fades; the
// fight goes on underneath. A click on the bubble shows the whole line, or moves on once
// it's shown. Game time throughout, so fast mode speeds it up.
// A line with the wobble style is the same bubble, in the same place, shaking as it appears:
// a few swings either side of upright, on the tail's tip.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // SECONDS_PER_CHARACTER: a fixed table, never changed
public sealed class SpeechBubbles : MonoBehaviour, IPointerClickHandler
{
    [Serializable]
    public struct Standee
    {
        public string id;          // a character id, as in Data/dialogue.json
        public RectTransform body; // its standee's body: the bubble points at its top
        [Tooltip("How far the box's left edge sits left of the tail, as a fraction of maxWidth.")]
        public float tailAt;
    }

    [Tooltip("Who can speak, by character id, and their standees.")]
    [SerializeField] Standee[] standees = Array.Empty<Standee>();

    [Header("Parts")]
    [SerializeField] CanvasGroup group;
    [Tooltip("The box; its text is a child, inset by padding.")]
    [SerializeField] RectTransform box;
    [SerializeField] RectTransform tail;
    [SerializeField] LocalizedText line;

    [Header("Look")]
    [Tooltip("The widest a bubble gets; longer lines wrap and the bubble grows taller.")]
    [SerializeField] float maxWidth = 400f;
    [Tooltip("Room between the box's edge and its text.")]
    [SerializeField] Vector2 padding = new Vector2(18f, 12f);
    [Tooltip("How far above the speaker's head the tail's tip sits.")]
    [SerializeField] float gap = 10f;

    // ---------- Tuning ----------
    // Timing: characters typed per second; how long a fully shown line stays (HOLD_SECONDS plus
    // SECONDS_PER_CHARACTER x characters, by language: a character of Japanese or Chinese holds
    // far more than one of English, so each language has its own; one missing uses English's);
    // and each fade in or out. drill_yard1.1 comes to about 4 seconds in every language.
    const float TYPING_SPEED = 40f;
    const float HOLD_SECONDS = 1.2f;
    const float FADE_SECONDS = 0.2f;
    static readonly Dictionary<string, float> SECONDS_PER_CHARACTER = new()
    {
        ["en"] = 0.018f,
        ["ja"] = 0.06f,
        ["zh"] = 0.095f,
    };

    // The wobble (wobble lines): the first swing's tilt in degrees (each swing after is smaller),
    // how many swings back and forth, and the seconds from the bubble appearing to still.
    const float WOBBLE_ANGLE = 7.2f, WOBBLE_SWINGS = 3f, WOBBLE_TIME = 0.6f;

    TMP_Text _text;
    Standee _speaker;         // who's talking now
    float _shown;             // characters shown
    bool _skip;               // a click asked to move on
    Action _done;

    public bool Playing { get; private set; }

    void Awake()
    {
        _text = line.GetComponent<TMP_Text>();
        if (!Playing) Hide();
    }

    // Plays a bubbles conversation (BattleView.Talk looks it up); done is called once its last line has faded.
    public void Play(DialogueDef def, Action done = null)
    {
        StopAllCoroutines();
        _done = done;
        Playing = true;
        gameObject.SetActive(true);
        StartCoroutine(Run(def));
    }

    // Ends at once, without calling done (e.g. the fight is over).
    public void Stop()
    {
        StopAllCoroutines();
        _done = null;
        Hide();
    }

    void OnDisable()
    {
        StopAllCoroutines();
        Still();
        _done = null;
        Playing = false;
        if (group != null) group.alpha = 0f;
    }

    public void OnPointerClick(PointerEventData e)
    {
        if (_shown < Total) _shown = Total;
        else _skip = true;
    }

    IEnumerator Run(DialogueDef def)
    {
        foreach (var l in def.Lines)
        {
            _speaker = standees.FirstOrDefault(s => s.id == l.Speakers[0]);
            if (_speaker.body == null)
            {
                Debug.LogWarning($"[Bubbles] {def.Id}: no standee for {l.Speakers[0]} on the SpeechBubbles", this);
                continue;
            }
            line.Key = l.Text;
            Fit();
            _shown = 0f;
            _skip = false;
            _text.maxVisibleCharacters = 0;
            Place();
            Still();
            if (l.Style == DialogueLine.Wobble) StartCoroutine(Wobble());
            yield return Fade(0f, 1f);
            while (_shown < Total)
            {
                _shown = Mathf.Min(Total, _shown + TYPING_SPEED * Time.deltaTime);
                _text.maxVisibleCharacters = Mathf.FloorToInt(_shown);
                yield return null;
            }
            _text.maxVisibleCharacters = Total;
            float perCharacter = SECONDS_PER_CHARACTER.TryGetValue(Language.Current ?? "", out var s) ? s : SECONDS_PER_CHARACTER["en"];
            float hold = HOLD_SECONDS + Total * perCharacter;
            for (float t = 0f; t < hold && !_skip; t += Time.deltaTime) yield return null;
            yield return Fade(1f, 0f);
        }
        Hide();
        var done = _done;
        _done = null;
        done?.Invoke();
    }

    int Total => _text.textInfo.characterCount;

    // The box hugs the line: as wide as it needs up to maxWidth, as tall as its wrapped lines.
    void Fit()
    {
        _text.ForceMeshUpdate();
        float inner = maxWidth - 2f * padding.x;
        var size = _text.GetPreferredValues(_text.text, inner, 0f);
        float w = Mathf.Min(size.x, inner);
        size = _text.GetPreferredValues(_text.text, w, 0f);
        box.sizeDelta = new Vector2(w + 2f * padding.x, size.y + 2f * padding.y);
        _text.ForceMeshUpdate();
    }

    void LateUpdate()
    {
        if (Playing && _speaker.body != null) Place();
    }

    // The tail's tip just above the speaker's head; the box's left edge tailAt x maxWidth left of it.
    void Place()
    {
        var r = _speaker.body.rect;
        var me = (RectTransform)transform;
        float rise = tail.rect.height / 2f; // the tail's middle to its tip
        var head = _speaker.body.TransformPoint(new Vector3(r.center.x, r.yMax, 0f));
        me.localPosition = (Vector2)me.parent.InverseTransformPoint(head) + new Vector2(0f, gap);
        tail.anchoredPosition = new Vector2(0f, rise);
        box.anchoredPosition = new Vector2(-_speaker.tailAt * maxWidth, rise);
    }

    // Swings either side of upright on the tail's tip (the bubble's own origin), smaller each
    // time, then still and upright.
    IEnumerator Wobble()
    {
        var me = transform;
        for (float t = 0f; t < WOBBLE_TIME; t += Time.deltaTime)
        {
            float k = t / WOBBLE_TIME, left = 1f - k;
            float swing = Mathf.Sin(k * WOBBLE_SWINGS * 2f * Mathf.PI) * left;
            me.localRotation = Quaternion.Euler(0f, 0f, WOBBLE_ANGLE * swing);
            yield return null;
        }
        Still();
    }

    // At rest: upright.
    void Still()
    {
        transform.localRotation = Quaternion.identity;
        transform.localScale = Vector3.one;
    }

    IEnumerator Fade(float from, float to)
    {
        group.blocksRaycasts = to > 0f;
        for (float t = 0f; t < FADE_SECONDS; t += Time.deltaTime)
        {
            group.alpha = Mathf.Lerp(from, to, WorldMap.FadeEase(t / FADE_SECONDS));
            yield return null;
        }
        group.alpha = to;
    }

    void Hide()
    {
        Playing = false;
        Still();
        _speaker = default;
        if (group != null) { group.alpha = 0f; group.blocksRaycasts = false; }
    }
}
