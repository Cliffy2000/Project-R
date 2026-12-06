// The tutorial's overlay: darkens the whole screen except a rounded hole, blocks every
// click outside the hole and lets clicks inside it through to what's underneath. A ring
// pulses around the hole. Point it at an object on screen (the hole sits over it and
// follows it, padded), at several (a rounded box around them all, e.g. a pin and its name
// plate) or at a fixed spot (a rect in screen units: 1920 x 1080 from the top left).
// Moving to a new target slides the hole there, with clicks blocked until it lands; shown
// from nothing, the hole starts as the whole screen and closes in on its target. Hide
// fades the overlay out. Note shows a line of text in a box just above where the hole is
// headed (below it when there's no room above, over its edge when there's room for neither; centred on it, kept on screen), optionally with a "click to continue" line under
// it; the box is as wide as its text (up to the width the scene gives it, wrapping beyond
// that); the box stays where it was put, so a card lifting on hover doesn't move it. With PassClicks
// off, the hole only shows what's under it: clicks there are caught too. Every click the
// overlay catches counts in Clicks (a step can wait for the next one). Darkness can be
// changed (0: no darkness at all, only the ring and the note); a change while it's showing
// fades to the new darkness. Hide can keep blocking clicks while it's invisible.
// The darkness is one shape: a box much bigger than the screen with a border so wide it
// covers everything, whose inside edge is the hole.

using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class TutorialOverlay : MonoBehaviour, ICanvasRaycastFilter, IPointerClickHandler
{
    [Header("Parts")]
    [SerializeField] CanvasGroup group;
    [Tooltip("The darkness (its hole is the inside of its border).")]
    [SerializeField] UIShape shade;
    [Tooltip("The pulsing ring around the hole.")]
    [SerializeField] UIShape ring;
    [Tooltip("The text box above the hole (its size follows its text).")]
    [SerializeField] RectTransform note;
    [SerializeField] LocalizedText noteText;
    [Tooltip("The \"click to continue\" line in the text box.")]
    [SerializeField] GameObject noteHint;

    [Header("Look")]
    [Tooltip("How much darker the screen looks outside the hole (0 to 1).")]
    [SerializeField, Range(0f, 1f)] float darkness = 0.6f;
    [Tooltip("Room around a pointed-at object, in screen units.")]
    [SerializeField] float padding = 14f;
    [Tooltip("Gap between the hole and the ring.")]
    [SerializeField] float ringGap = 6f;
    [Tooltip("Seconds for the ring's pulse.")]
    [SerializeField] float pulseTime = 1.8f;
    [Tooltip("Seconds for the hole to slide to a new target.")]
    [SerializeField] float moveTime = 0.525f;
    [Tooltip("Seconds to fade in or out.")]
    [SerializeField] float fadeTime = 0.375f;
    [Tooltip("Space between the hole's top and the text box.")]
    [SerializeField] float noteGap = 36f;
    [Tooltip("The text box keeps at least this far from the screen's edges.")]
    [SerializeField] float noteMargin = 24f;

    const float Cover = 4000f; // the darkness's border width: more than the screen in any direction

    RectTransform[] _targets;    // followed, or null for a fixed spot
    Rect _spot;                  // the fixed spot, in this canvas's units (centre origin)
    float _radius;               // the hole's corner radius
    Rect _hole;                  // where the hole is now
    Rect _from;                  // where a slide started
    float _slide = 1f;           // 0..1 through a slide
    bool _round;                 // a target asked for a round hole

    public bool Showing => gameObject.activeSelf && group.blocksRaycasts;

    // How much darker the screen looks outside the hole (0 to 1; the scene sets the usual one).
    public float Darkness { get => darkness; set => darkness = Mathf.Clamp01(value); }

    // Whether clicks in the hole reach what's under it (on again with every Point).
    public bool PassClicks { get; set; } = true;

    // Clicks the overlay has caught so far.
    public int Clicks { get; private set; }

    public void OnPointerClick(PointerEventData e) => Clicks++;

    float _noteMax; // the text box's widest (its width in the scene)

    void Awake()
    {
        _noteMax = note.sizeDelta.x;
        if (!Showing) gameObject.SetActive(false);
    }

    // Points the hole at an object; round makes the hole a circle around it (for pins).
    public void Point(RectTransform target, bool round = true)
    {
        _targets = new[] { target };
        _round = round;
        Begin();
    }

    // Points the hole at several objects at once: a rounded box around them all.
    public void Point(RectTransform[] targets, float radius = 16f)
    {
        _targets = targets;
        _round = false;
        _radius = radius;
        Begin();
    }

    // Points the hole at a fixed spot: x, y from the screen's top left, in 1920 x 1080 units.
    public void Point(Rect spot, float radius = 12f)
    {
        _targets = null;
        _round = false;
        _radius = radius;
        var size = ((RectTransform)transform).rect.size;
        _spot = new Rect(spot.x - size.x / 2f, size.y / 2f - spot.y - spot.height, spot.width, spot.height);
        Begin();
    }

    // Shows this text (a key in the text files) above the hole; null hides the box.
    public void Note(string key, bool clickToContinue = false)
    {
        note.gameObject.SetActive(key != null);
        if (key == null) return;
        noteText.Key = key;
        noteHint.SetActive(clickToContinue);
        // As wide as its longest line unwrapped (the text or the hint), padded, at most _noteMax.
        float Wide(GameObject g) => g.activeSelf ? g.GetComponent<TMPro.TMP_Text>().GetPreferredValues(float.PositiveInfinity, float.PositiveInfinity).x : 0f;
        if (_noteMax <= 0f) _noteMax = note.sizeDelta.x; // (before Awake has run)
        float text = Mathf.Max(Wide(noteText.gameObject), Wide(noteHint));
        float padding = note.GetComponent<HorizontalOrVerticalLayoutGroup>().padding.horizontal;
        note.sizeDelta = new Vector2(Mathf.Min(_noteMax, Mathf.Ceil(text) + 2f + padding), note.sizeDelta.y);
        LayoutRebuilder.ForceRebuildLayoutImmediate(note);
        var hole = Goal();
        var size = ((RectTransform)transform).rect.size;
        float half = note.rect.width / 2f;
        float x = Mathf.Clamp(hole.center.x, -size.x / 2f + noteMargin + half, size.x / 2f - noteMargin - half);
        float y = hole.yMax + noteGap;
        // No room above (the hole is near the top): below the hole instead.
        if (y + note.rect.height > size.y / 2f - noteMargin) y = hole.yMin - noteGap - note.rect.height;
        // No room either (a big hole): kept on screen, over the hole's edge.
        y = Mathf.Clamp(y, -size.y / 2f + noteMargin, size.y / 2f - noteMargin - note.rect.height);
        note.anchoredPosition = new Vector2(x, y);
    }

    // Fades the overlay out. With blockClicks it stays, invisible, still catching every click
    // outside the hole (until the next Point or Hide).
    public void Hide(bool blockClicks = false)
    {
        if (!gameObject.activeSelf) return;
        StopAllCoroutines();
        StartCoroutine(Fade(group.alpha, 0f, blockClicks ? null : () => gameObject.SetActive(false), blockClicks));
    }

    void Begin()
    {
        bool wasShowing = Showing && group.alpha > 0.5f;
        PassClicks = true;
        gameObject.SetActive(true);
        StopAllCoroutines();
        // Shown from nothing: at its darkness at once (sliding on, LateUpdate fades to it).
        if (!wasShowing) Shade(DarkAlpha(darkness));
        var goal = Goal();
        if (wasShowing) _from = _hole;
        else
        {
            // From nothing: the hole starts wider than the screen and closes in on the target.
            var size = ((RectTransform)transform).rect.size * 1.2f;
            _from = new Rect(-size / 2f, size);
            _hole = _from;
        }
        _slide = 0f;
        Place(_hole);
        StartCoroutine(Fade(group.alpha, 1f, null));
    }

    // Where the hole should be now, in this canvas's units (centre origin).
    Rect Goal()
    {
        if (_targets == null) return _spot;
        var r = Box(_targets);
        if (_round)
        {
            float d = Mathf.Max(r.width, r.height);
            r = new Rect(r.center.x - d / 2f, r.center.y - d / 2f, d, d);
            _radius = d / 2f;
        }
        return r;
    }

    Rect Box(RectTransform[] targets)
    {
        var me = (RectTransform)transform;
        var corners = new Vector3[4];
        Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = -min;
        bool any = false;
        foreach (var t in targets)
        {
            if (t == null) continue; // gone (e.g. a zoomed card's side panel once the zoom closes)
            any = true;
            t.GetWorldCorners(corners);
            foreach (var c in corners)
            {
                Vector2 p = me.InverseTransformPoint(c);
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
        }
        if (!any) return _hole; // nothing left to follow: the hole stays where it is
        return Rect.MinMaxRect(min.x - padding, min.y - padding, max.x + padding, max.y + padding);
    }

    void LateUpdate()
    {
        var goal = Goal();
        if (_slide < 1f)
        {
            _slide = Mathf.Min(1f, _slide + Time.deltaTime / moveTime);
            float k = WorldMap.FadeEase(_slide);
            _hole = new Rect(Vector2.Lerp(_from.position, goal.position, k), Vector2.Lerp(_from.size, goal.size, k));
        }
        else _hole = goal;
        Place(_hole);
        Shade(Mathf.MoveTowards(shade.BorderColor.a, DarkAlpha(darkness), Time.deltaTime / fadeTime));
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time / pulseTime * Mathf.PI * 2f);
        var rc = ring.BorderColor;
        ring.BorderColor = new Color(rc.r, rc.g, rc.b, Mathf.Lerp(0.35f, 1f, pulse));
        ring.rectTransform.sizeDelta = _hole.size + Vector2.one * (2f * ringGap + 4f * pulse);
    }

    void Place(Rect hole)
    {
        var s = shade.rectTransform;
        s.anchoredPosition = hole.center;
        s.sizeDelta = hole.size + Vector2.one * (2f * Cover);
        shade.BorderWidth = Cover;
        shade.Radius = _radius + Cover;
        var r = ring.rectTransform;
        r.anchoredPosition = hole.center;
        r.sizeDelta = hole.size + Vector2.one * (2f * ringGap);
        ring.Radius = _radius + ringGap;
    }

    void Shade(float alpha)
    {
        var c = shade.FillColor;
        shade.BorderColor = new Color(c.r, c.g, c.b, alpha);
    }

    // Clicks inside the hole go through to what's underneath, once it has landed.
    public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
    {
        if (_slide < 1f || !PassClicks) return true;
        RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, screenPoint, eventCamera, out var p);
        return !_hole.Contains(p);
    }

    IEnumerator Fade(float from, float to, System.Action done, bool blockClicks = false)
    {
        group.blocksRaycasts = to > 0f || blockClicks;
        yield return WorldMap.Animate(fadeTime, WorldMap.FadeEase, t => group.alpha = Mathf.Lerp(from, to, t));
        done?.Invoke();
    }

    // The alpha for a darkness as it looks; the project blends in linear light.
    static float DarkAlpha(float d) =>
        QualitySettings.activeColorSpace == ColorSpace.Linear ? 1f - Mathf.Pow(1f - d, 2.2f) : d;
}
