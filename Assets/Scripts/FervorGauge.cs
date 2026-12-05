// The elf's Fervor gauge, standing at her left (a child of her figure, so it stays with her):
// an upright gauge, its foot level with hers and half her height, in a dark frame edged in the
// current level's color. It fills toward the next level in that level's color, notched into one
// segment per Fervor point, so the points still needed can be counted at a glance. Reaching a
// level pops the gauge; at red it's full, unnotched, and pulses until red is spent.
// BattleFx shows each change as the hit that caused it lands.
// The design is fixed in code; the scene gives its parts (frame, fill, glow).

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class FervorGauge : MonoBehaviour
{
    [SerializeField] UIShape frame;
    [Tooltip("The fill: anchored to the bar's bottom; its height is the share filled.")]
    [SerializeField] UIShape fill;
    [Tooltip("A soft glow behind the bar, shown at red.")]
    [SerializeField] UIShape glow;

    // The level colors: none, white, yellow, red.
    static readonly Color[] Colors =
    {
        new(0.55f, 0.57f, 0.62f), new(0.95f, 0.96f, 0.98f), new(1f, 0.82f, 0.25f), new(1f, 0.29f, 0.24f),
    };
    static readonly Color Notch = new(0.05f, 0.055f, 0.07f, 0.9f);

    // Its place and size: Gap pixels left of her figure, Width wide, HeightShare of her height tall.
    const float Gap = 8f, Width = 12f, HeightShare = 0.5f;
    const float NotchHeight = 1.5f;

    // Timing: the fill's move, the pop on reaching a level, and the pulse at red (seconds per beat).
    const float FillTime = 0.18f, PopScale = 1.25f, PopTime = 0.28f, PulseTime = 0.7f;

    readonly List<UIShape> _notches = new();
    float _share;
    int _level = -1, _segments = -1;
    Coroutine _fill, _pop, _pulse;

    void Awake() => Place();

    // At her left, its foot level with hers, half her height.
    void Place()
    {
        var body = transform.parent != null ? transform.parent.Find("Body") as RectTransform : null;
        if (body == null) return;
        var r = (RectTransform)transform;
        Vector2 foot = transform.parent.InverseTransformPoint(body.TransformPoint(new Vector3(body.rect.xMin, body.rect.yMin, 0f)));
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.pivot = new Vector2(1f, 0f);
        r.sizeDelta = new Vector2(Width, body.rect.height * HeightShare);
        r.localPosition = new Vector3(foot.x - Gap, foot.y, 0f);
    }

    // level: 0 none to 3 red. points: inside the level; toNext: points to the next (0 at red).
    public void Show(int level, int points, int toNext, bool animate)
    {
        float share = level >= 3 ? 1f : toNext > 0 ? Mathf.Clamp01((float)points / toNext) : 0f;
        bool up = _level >= 0 && level > _level;
        Color next = Colors[Mathf.Min(3, level + 1)];
        Color current = Colors[Mathf.Clamp(level, 0, 3)];

        frame.BorderColor = level == 0 ? new Color(1f, 1f, 1f, 0.25f) : current;
        Notches(level >= 3 ? 0 : toNext);
        if (_fill != null) StopCoroutine(_fill);
        if (!animate || !isActiveAndEnabled)
        {
            fill.FillColor = level >= 3 ? Colors[3] : next;
            SetShare(share);
        }
        else _fill = StartCoroutine(FillTo(up, share, level >= 3 ? Colors[3] : next));

        if (up && animate && isActiveAndEnabled)
        {
            if (_pop != null) StopCoroutine(_pop);
            _pop = StartCoroutine(WorldMap.Animate(PopTime, WorldMap.FadeEase, x => transform.localScale = Vector3.one * Mathf.Lerp(PopScale, 1f, x)));
        }
        if (level >= 3 && _pulse == null && isActiveAndEnabled) _pulse = StartCoroutine(Pulse());
        if (level < 3 && _pulse != null) { StopCoroutine(_pulse); _pulse = null; }
        if (level < 3 && glow != null) glow.gameObject.SetActive(false);
        _level = level;
    }

    // One notch between each pair of segments (segments: the level's points; 0: none).
    void Notches(int segments)
    {
        if (segments == _segments) return;
        _segments = segments;
        var area = (RectTransform)fill.transform.parent;
        while (_notches.Count < Mathf.Max(0, segments - 1))
        {
            var go = new GameObject("Notch", typeof(RectTransform), typeof(UIShape));
            go.layer = gameObject.layer;
            var n = go.GetComponent<UIShape>();
            n.raycastTarget = false;
            n.rectTransform.SetParent(area, false);
            _notches.Add(n);
        }
        for (int i = 0; i < _notches.Count; i++)
        {
            var n = _notches[i];
            bool on = i < segments - 1;
            n.gameObject.SetActive(on);
            if (!on) continue;
            float y = (i + 1f) / segments;
            var r = n.rectTransform;
            r.anchorMin = new Vector2(0f, y);
            r.anchorMax = new Vector2(1f, y);
            r.sizeDelta = new Vector2(0f, NotchHeight);
            r.anchoredPosition = Vector2.zero;
            r.SetAsLastSibling(); // over the fill
            n.FillColor = Notch;
        }
    }

    // A level reached: the bar tops up in the old color first, then starts over in the new one.
    IEnumerator FillTo(bool up, float share, Color color)
    {
        if (up)
        {
            float from = _share;
            yield return WorldMap.Animate(FillTime * 0.6f, x => x, x => SetShare(Mathf.Lerp(from, 1f, x)));
            SetShare(0f);
        }
        fill.FillColor = color;
        float start = _share;
        yield return WorldMap.Animate(FillTime, WorldMap.FadeEase, x => SetShare(Mathf.Lerp(start, share, x)));
        _fill = null;
    }

    void SetShare(float share)
    {
        _share = share;
        var r = fill.rectTransform;
        r.anchorMax = new Vector2(r.anchorMax.x, share);
        fill.enabled = share > 0.001f;
    }

    IEnumerator Pulse()
    {
        if (glow == null) yield break;
        glow.gameObject.SetActive(true);
        var c = Colors[3];
        for (float t = 0f; ; t += Time.deltaTime)
        {
            float k = 0.5f + 0.5f * Mathf.Sin(t / PulseTime * Mathf.PI * 2f);
            c.a = Mathf.Lerp(0.25f, 0.7f, k);
            glow.FillColor = c;
            yield return null;
        }
    }

    void OnDisable()
    {
        _pulse = null; _fill = null; _pop = null;
        transform.localScale = Vector3.one;
    }
}
