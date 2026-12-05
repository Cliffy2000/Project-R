// The elf's Fervor gauge, standing at her left (a child of her figure, so it stays with her):
// an upright gauge, its foot level with hers and half her height, in a dark frame edged in the
// current level's color. It fills toward the next level in that level's color. Reaching a level
// pops the gauge. At red it's full, plain red, with a faint, tight, steady glow round it until
// red is spent.
// BattleFx shows each change as the hit that caused it lands.
// The design is fixed in code; the scene gives its parts (frame, fill, glow).

using System.Collections;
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

    // Its place and size: Gap pixels left of her figure, Width wide, HeightShare of her height tall.
    const float Gap = 8f, Width = 12f, HeightShare = 0.5f;
    // The glow at red: its reach beyond the gauge (pixels), its softness and its strength.
    const float GlowReach = 3f, GlowSoft = 4f, GlowAlpha = 0.3f;

    // Timing: the fill's move, the pop on reaching a level, and the pulse at red (seconds per beat).
    const float FillTime = 0.18f, PopScale = 1.25f, PopTime = 0.28f;

    float _share;
    int _level = -1;
    Coroutine _fill, _pop;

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
            fill.FillColor = level >= 3 ? Colors[3] : next;
            SetShare(share);
        }
        else _fill = StartCoroutine(FillTo(up, share, level >= 3 ? Colors[3] : next));

        if (up && animate && isActiveAndEnabled)
        {
            if (_pop != null) StopCoroutine(_pop);
            _pop = StartCoroutine(WorldMap.Animate(PopTime, WorldMap.FadeEase, x => transform.localScale = Vector3.one * Mathf.Lerp(PopScale, 1f, x)));
        }
        Glow(level >= 3);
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

    // At red, a faint, tight, steady glow round the gauge.
    void Glow(bool on)
    {
        if (glow == null) return;
        glow.gameObject.SetActive(on);
        if (!on) return;
        glow.rectTransform.sizeDelta = new Vector2(GlowReach * 2f, GlowReach * 2f);
        glow.Softness = GlowSoft;
        var c = Colors[3];
        c.a = GlowAlpha;
        glow.FillColor = c;
    }

    void OnDisable()
    {
        _fill = null; _pop = null;
        transform.localScale = Vector3.one;
    }
}
