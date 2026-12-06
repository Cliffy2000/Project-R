// Speech bubbles in a fight: plays a conversation (Data/dialogue.json, marked "bubbles")
// as bubbles over the speakers' standees, one line at a time. The tail points down at the
// speaker's head; the box hugs the line (up to maxWidth wide, wrapping onto more lines past
// that) and reaches out to the right, its left edge a fixed distance left of the tail
// (each speaker's tailAt of maxWidth). The bubble follows the standee (the walking bob too).
// Each line types out, stays a reading time that grows with its length, and fades; the
// fight goes on underneath. A click on the bubble shows the whole line, or moves on once
// it's shown. Game time throughout, so fast mode speeds it up.
// A line with the bubble_wobble style is an ellipse around its text instead (the text
// centered), off to the speaker's upper right: its tail comes out of its bottom left and
// points down at 45 degrees to just off the standee's top right corner. As it appears it
// wobbles: a few swings on the tail's tip with a slight squash, dying away.

using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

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

    [Header("Timing")]
    [SerializeField] float charactersPerSecond = 40f;
    [Tooltip("Seconds a fully shown line stays, before its length is added.")]
    [SerializeField] float holdTime = 1.2f;
    [Tooltip("Seconds a line stays per character, on top of the hold time.")]
    [SerializeField] float secondsPerCharacter = 0.08f;
    [Tooltip("Seconds for a bubble to fade in or out.")]
    [SerializeField] float fadeTime = 0.2f;

    [Header("Wobble (bubble_wobble lines)")]
    [Tooltip("Where the tail's tip points: in from the standee's top right corner, down and left, as a fraction of the standee's width.")]
    [SerializeField] float wobbleTipIn = 0.12f;
    [Tooltip("The ellipse's height at least this much of its width (1: a circle).")]
    [SerializeField] float wobbleRoundness = 0.62f;
    [Tooltip("The first swing's tilt, in degrees; each swing after is smaller.")]
    [SerializeField] float wobbleAngle = 9f;
    [Tooltip("How many swings back and forth.")]
    [SerializeField] float wobbleSwings = 3f;
    [Tooltip("Seconds the wobble takes, from the bubble appearing to still.")]
    [SerializeField] float wobbleTime = 0.6f;
    [Tooltip("How much the bubble squashes with each swing (0.06: 6% wider and shorter at most).")]
    [SerializeField] float wobbleSquash = 0.06f;

    TMP_Text _text;
    UIShape _boxShape;
    UIShape.Shape _plainShape;
    TextAlignmentOptions _plainAlignment;
    bool _round;              // this line's bubble is round (bubble_wobble)
    Standee _speaker;         // who's talking now
    float _shown;             // characters shown
    bool _skip;               // a click asked to move on
    Action _done;

    public bool Playing { get; private set; }

    void Awake()
    {
        _text = line.GetComponent<TMP_Text>();
        _boxShape = box.GetComponent<UIShape>();
        _plainShape = _boxShape.ShapeType;
        _plainAlignment = _text.alignment;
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
        _round = false;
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
            _round = l.Style == DialogueLine.BubbleWobble;
            _boxShape.ShapeType = _round ? UIShape.Shape.Ellipse : _plainShape;
            _text.alignment = _round ? TextAlignmentOptions.Center : _plainAlignment;
            line.Key = l.Text;
            Fit();
            _shown = 0f;
            _skip = false;
            _text.maxVisibleCharacters = 0;
            Place();
            Still();
            if (_round) StartCoroutine(Wobble());
            yield return Fade(0f, 1f);
            while (_shown < Total)
            {
                _shown = Mathf.Min(Total, _shown + charactersPerSecond * Time.deltaTime);
                _text.maxVisibleCharacters = Mathf.FloorToInt(_shown);
                yield return null;
            }
            _text.maxVisibleCharacters = Total;
            float hold = holdTime + Total * secondsPerCharacter;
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
        if (_round)
        {
            // An ellipse through the text block's corners (no flatter than wobbleRoundness),
            // with room around them.
            float h = size.y, ratio = Mathf.Clamp(h / Mathf.Max(w, 1f), wobbleRoundness, 1f);
            float across = Mathf.Sqrt(w * w + (h / ratio) * (h / ratio));
            box.sizeDelta = new Vector2(across + 2f * padding.x, across * ratio + 2f * padding.y);
        }
        else box.sizeDelta = new Vector2(w + 2f * padding.x, size.y + 2f * padding.y);
        _text.ForceMeshUpdate();
    }

    void LateUpdate()
    {
        if (Playing && _speaker.body != null) Place();
    }

    // The tail's tip just above the speaker's head; the box's left edge tailAt x maxWidth left of it.
    // A round bubble: the tip just off the standee's top right corner, the tail up and to the
    // right of it at 45 degrees, the ellipse's edge through the tail's middle.
    void Place()
    {
        var r = _speaker.body.rect;
        var me = (RectTransform)transform;
        float rise = tail.rect.height / 2f; // the tail's middle to its tip
        if (!_round)
        {
            var head = _speaker.body.TransformPoint(new Vector3(r.center.x, r.yMax, 0f));
            me.localPosition = (Vector2)me.parent.InverseTransformPoint(head) + new Vector2(0f, gap);
            tail.localRotation = Quaternion.identity;
            tail.anchoredPosition = new Vector2(0f, rise);
            box.anchoredPosition = new Vector2(-_speaker.tailAt * maxWidth, rise);
            return;
        }
        float inset = wobbleTipIn * r.width;
        var corner = _speaker.body.TransformPoint(new Vector3(r.xMax - inset, r.yMax - inset, 0f));
        var up = new Vector2(1f, 1f).normalized; // up and to the right
        me.localPosition = (Vector2)me.parent.InverseTransformPoint(corner) + up * gap;
        tail.localRotation = Quaternion.Euler(0f, 0f, 45f); // a corner pointing down and left
        Vector2 middle = up * rise;
        tail.anchoredPosition = middle;
        // The ellipse's edge, seen down and left from its center, runs through the tail's middle.
        float a = box.sizeDelta.x / 2f, b = box.sizeDelta.y / 2f;
        float toEdge = 1f / Mathf.Sqrt(0.5f / (a * a) + 0.5f / (b * b));
        Vector2 center = middle + up * toEdge;
        box.anchoredPosition = center - box.sizeDelta / 2f;
    }

    // Swings side to side on the tail's tip (the bubble's own origin), squashing a little with
    // each swing, smaller each time, then still.
    IEnumerator Wobble()
    {
        var me = transform;
        for (float t = 0f; t < wobbleTime; t += Time.deltaTime)
        {
            float k = t / wobbleTime, left = 1f - k;
            float swing = Mathf.Sin(k * wobbleSwings * 2f * Mathf.PI) * left;
            me.localRotation = Quaternion.Euler(0f, 0f, wobbleAngle * swing);
            float squash = wobbleSquash * Mathf.Abs(swing);
            me.localScale = new Vector3(1f + squash, 1f - squash, 1f);
            yield return null;
        }
        Still();
    }

    void Still()
    {
        transform.localRotation = Quaternion.identity;
        transform.localScale = Vector3.one;
    }

    IEnumerator Fade(float from, float to)
    {
        group.blocksRaycasts = to > 0f;
        for (float t = 0f; t < fadeTime; t += Time.deltaTime)
        {
            group.alpha = Mathf.Lerp(from, to, WorldMap.FadeEase(t / fadeTime));
            yield return null;
        }
        group.alpha = to;
    }

    void Hide()
    {
        Playing = false;
        _round = false;
        Still();
        _speaker = default;
        if (group != null) { group.alpha = 0f; group.blocksRaycasts = false; }
    }
}
