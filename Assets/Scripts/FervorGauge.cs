// The elf's Fervor gauge, standing at her left (a child of her figure, so it stays with her):
// an upright gauge, its foot level with hers and half her height, in a dark frame edged in the
// current level's color. It fills toward the next level in that level's color. Reaching a level
// pops the gauge. At red it's full of magma until red is spent: a deep ember red with brighter
// molten swells drifting up through it, and a faint, tight glow round the gauge breathing slowly.
// BattleFx shows each change as the hit that caused it lands.
// The design is fixed in code; the scene gives its parts (frame, fill, glow).

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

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
    // The magma: its body, its molten swells (from orange to near yellow), and the glow round the gauge.
    static readonly Color Ember = new(0.62f, 0.07f, 0.03f), MoltenFrom = new(1f, 0.36f, 0.08f), MoltenTo = new(1f, 0.72f, 0.3f);

    // Its place and size: Gap pixels left of her figure, Width wide, HeightShare of her height tall.
    const float Gap = 8f, Width = 12f, HeightShare = 0.5f;
    // The swells: how many, their height (pixels), how fast they rise (pixels a second) and how soft
    // their edges are; the glow's reach beyond the gauge, its softness and how strong it breathes.
    const int Swells = 6;
    const float SwellMin = 9f, SwellMax = 20f, RiseMin = 8f, RiseMax = 20f, SwellSoft = 4f;
    const float GlowReach = 3f, GlowSoft = 4f, GlowLow = 0.12f, GlowHigh = 0.35f;

    // Timing: the fill's move, the pop on reaching a level, and the pulse at red (seconds per beat).
    const float FillTime = 0.18f, PopScale = 1.25f, PopTime = 0.28f, PulseTime = 1.4f;

    readonly List<(UIShape shape, float height, float speed, float offset, float phase)> _swells = new();
    float _share;
    int _level = -1;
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
        if (_fill != null) StopCoroutine(_fill);
        if (!animate || !isActiveAndEnabled)
        {
            fill.FillColor = level >= 3 ? Ember : next;
            SetShare(share);
        }
        else _fill = StartCoroutine(FillTo(up, share, level >= 3 ? Ember : next));

        if (up && animate && isActiveAndEnabled)
        {
            if (_pop != null) StopCoroutine(_pop);
            _pop = StartCoroutine(WorldMap.Animate(PopTime, WorldMap.FadeEase, x => transform.localScale = Vector3.one * Mathf.Lerp(PopScale, 1f, x)));
        }
        if (level >= 3 && _pulse == null && isActiveAndEnabled) _pulse = StartCoroutine(Pulse());
        if (level < 3 && _pulse != null) { StopCoroutine(_pulse); _pulse = null; }
        if (level < 3) Calm();
        _level = level;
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

    // Red: the magma flows (swells drifting up through the fill, each brightening and dimming) and
    // the glow breathes.
    IEnumerator Pulse()
    {
        var area = (RectTransform)fill.transform.parent;
        if (!area.TryGetComponent<RectMask2D>(out _)) area.gameObject.AddComponent<RectMask2D>(); // the swells stay inside
        while (_swells.Count < Swells)
        {
            var go = new GameObject("Swell", typeof(RectTransform), typeof(UIShape));
            go.layer = gameObject.layer;
            var s = go.GetComponent<UIShape>();
            s.material = fill.material;
            s.raycastTarget = false;
            s.ShapeType = UIShape.Shape.Box;
            s.Softness = SwellSoft;
            s.rectTransform.SetParent(area, false);
            s.rectTransform.anchorMin = new Vector2(0f, 0f);
            s.rectTransform.anchorMax = new Vector2(1f, 0f);
            _swells.Add((s, Random.Range(SwellMin, SwellMax), Random.Range(RiseMin, RiseMax), Random.value, Random.value * Mathf.PI * 2f));
        }
        foreach (var (s, _, _, _, _) in _swells) { s.gameObject.SetActive(true); s.rectTransform.SetAsLastSibling(); }
        if (glow != null)
        {
            glow.gameObject.SetActive(true);
            glow.rectTransform.sizeDelta = new Vector2(GlowReach * 2f, GlowReach * 2f);
            glow.Softness = GlowSoft;
        }
        for (float t = 0f; ; t += Time.deltaTime)
        {
            float span = area.rect.height;
            foreach (var (s, height, speed, offset, phase) in _swells)
            {
                float travel = span + height * 2f;
                float y = Mathf.Repeat(offset * travel + t * speed, travel) - height;
                var r = s.rectTransform;
                r.sizeDelta = new Vector2(2f, height);
                r.anchoredPosition = new Vector2(0f, y + height / 2f);
                s.Radius = height / 2f;
                float heat = 0.5f + 0.5f * Mathf.Sin(t * 2.2f + phase);
                var c = Color.Lerp(MoltenFrom, MoltenTo, heat);
                c.a = Mathf.Lerp(0.45f, 0.9f, heat);
                s.FillColor = c;
            }
            if (glow != null)
            {
                var g = Colors[3];
                g.a = Mathf.Lerp(GlowLow, GlowHigh, 0.5f + 0.5f * Mathf.Sin(t / PulseTime * Mathf.PI * 2f));
                glow.FillColor = g;
            }
            yield return null;
        }
    }

    // Out of red: the magma and the glow go.
    void Calm()
    {
        if (glow != null) glow.gameObject.SetActive(false);
        foreach (var (s, _, _, _, _) in _swells) s.gameObject.SetActive(false);
    }

    void OnDisable()
    {
        _pulse = null; _fill = null; _pop = null;
        transform.localScale = Vector3.one;
    }
}
