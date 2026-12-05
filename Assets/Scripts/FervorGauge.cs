// The elf's Fervor gauge, standing beside her (a child of her figure, so it stays with her):
// a slim upright bar that fills toward the next level in that level's color, three pips above
// it for white, yellow and red (lit once reached), and a frame in the current level's color.
// Reaching a level pops the gauge; at red the bar is full and pulses until red is spent.
// BattleFx shows each change as the hit that caused it lands.

using System.Collections;
using UnityEngine;

public sealed class FervorGauge : MonoBehaviour
{
    [SerializeField] UIShape frame;
    [Tooltip("The fill: anchored to the bar's bottom; its height is the share filled.")]
    [SerializeField] UIShape fill;
    [Tooltip("The pips for white, yellow and red.")]
    [SerializeField] UIShape[] pips = new UIShape[3];
    [Tooltip("A soft glow behind the bar, shown at red.")]
    [SerializeField] UIShape glow;
    [Tooltip("The level colors: none, white, yellow, red.")]
    [SerializeField] Color[] colors =
    {
        new Color(0.55f, 0.57f, 0.62f), new Color(0.95f, 0.96f, 0.98f), new Color(1f, 0.82f, 0.25f), new Color(1f, 0.29f, 0.24f),
    };
    [SerializeField] float fillTime = 0.18f;
    [SerializeField] float popScale = 1.25f;
    [SerializeField] float popTime = 0.28f;
    [Tooltip("Seconds per pulse at red.")]
    [SerializeField] float pulseTime = 0.7f;
    [Range(0f, 1f)] [SerializeField] float dimPip = 0.18f;

    float _share;
    int _level = -1;
    Coroutine _fill, _pop, _pulse;

    // level: 0 none to 3 red. points: inside the level; toNext: points to the next (0 at red).
    public void Show(int level, int points, int toNext, bool animate)
    {
        float share = level >= 3 ? 1f : toNext > 0 ? Mathf.Clamp01((float)points / toNext) : 0f;
        bool up = _level >= 0 && level > _level;
        Color next = colors[Mathf.Min(3, level + 1)];
        Color current = colors[Mathf.Clamp(level, 0, 3)];

        frame.BorderColor = level == 0 ? new Color(1f, 1f, 1f, 0.25f) : current;
        for (int i = 0; i < pips.Length; i++)
        {
            var c = colors[i + 1];
            if (level < i + 1) c.a = dimPip;
            pips[i].FillColor = c;
        }
        if (_fill != null) StopCoroutine(_fill);
        if (!animate || !isActiveAndEnabled)
        {
            fill.FillColor = level >= 3 ? colors[3] : next;
            SetShare(share);
        }
        else _fill = StartCoroutine(FillTo(up, share, level >= 3 ? colors[3] : next));

        if (up && animate && isActiveAndEnabled)
        {
            if (_pop != null) StopCoroutine(_pop);
            _pop = StartCoroutine(WorldMap.Animate(popTime, WorldMap.FadeEase, x => transform.localScale = Vector3.one * Mathf.Lerp(popScale, 1f, x)));
        }
        if (level >= 3 && _pulse == null && isActiveAndEnabled) _pulse = StartCoroutine(Pulse());
        if (level < 3 && _pulse != null) { StopCoroutine(_pulse); _pulse = null; }
        if (level < 3 && glow != null) glow.gameObject.SetActive(false);
        _level = level;
    }

    // A level reached: the bar tops up in the old color first, then starts over in the new one.
    IEnumerator FillTo(bool up, float share, Color color)
    {
        if (up)
        {
            float from = _share;
            yield return WorldMap.Animate(fillTime * 0.6f, x => x, x => SetShare(Mathf.Lerp(from, 1f, x)));
            SetShare(0f);
        }
        fill.FillColor = color;
        float start = _share;
        yield return WorldMap.Animate(fillTime, WorldMap.FadeEase, x => SetShare(Mathf.Lerp(start, share, x)));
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
        var c = colors[3];
        for (float t = 0f; ; t += Time.deltaTime)
        {
            float k = 0.5f + 0.5f * Mathf.Sin(t / pulseTime * Mathf.PI * 2f);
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
