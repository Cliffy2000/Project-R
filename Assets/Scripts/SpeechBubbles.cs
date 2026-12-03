// Speech bubbles in a fight: plays a conversation (Data/dialogue.json, marked "bubbles")
// as bubbles over the speakers' standees, one line at a time. The bubble's tail points down
// at the speaker's head and the box reaches out to the right, toward the field (each speaker
// can set where along the box the tail sits); it follows
// the standee (the walking bob too). Each line types out, stays a reading time that grows
// with its length, and fades; the fight goes on underneath. A click on the bubble shows the
// whole line, or moves on once it's shown. Game time throughout, so fast mode speeds it up.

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
        [Tooltip("Where the tail sits along the box, as a fraction of its width (0: tailInset from the left edge).")]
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
    [SerializeField] float maxWidth = 380f;
    [Tooltip("Room between the box's edge and its text.")]
    [SerializeField] Vector2 padding = new Vector2(18f, 12f);
    [Tooltip("How far above the speaker's head the tail's tip sits.")]
    [SerializeField] float gap = 10f;
    [Tooltip("The tail's distance from the box's left edge.")]
    [SerializeField] float tailInset = 30f;

    [Header("Timing")]
    [SerializeField] float charactersPerSecond = 40f;
    [Tooltip("Seconds a fully shown line stays, before its length is added.")]
    [SerializeField] float holdTime = 1.2f;
    [Tooltip("Seconds a line stays per character, on top of the hold time.")]
    [SerializeField] float secondsPerCharacter = 0.08f;
    [Tooltip("Seconds for a bubble to fade in or out.")]
    [SerializeField] float fadeTime = 0.2f;

    TMP_Text _text;
    RectTransform _speaker;   // the body the bubble points at now
    float _tailAt;            // the speaker's tailAt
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
            var who = standees.FirstOrDefault(s => s.id == l.Speakers[0]);
            _speaker = who.body;
            _tailAt = who.tailAt;
            if (_speaker == null)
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
        box.sizeDelta = new Vector2(w + 2f * padding.x, size.y + 2f * padding.y);
        _text.ForceMeshUpdate();
    }

    void LateUpdate()
    {
        if (Playing && _speaker != null) Place();
    }

    // The tail's tip just above the speaker's head; the box over it, reaching right.
    void Place()
    {
        var r = _speaker.rect;
        var head = _speaker.TransformPoint(new Vector3(r.center.x, r.yMax, 0f));
        var me = (RectTransform)transform;
        Vector2 local = me.parent.InverseTransformPoint(head);
        me.localPosition = local + new Vector2(0f, gap);
        float rise = tail.rect.height / 2f;
        tail.anchoredPosition = new Vector2(0f, rise);
        float inset = _tailAt > 0f ? box.sizeDelta.x * _tailAt : tailInset;
        box.anchoredPosition = new Vector2(-inset, rise);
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
        _speaker = null;
        if (group != null) { group.alpha = 0f; group.blocksRaycasts = false; }
    }
}
