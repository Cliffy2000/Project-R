// The damage number of a hit as it lands (a HitEffect, listed under BattleFx's Every Hit).
// Each one belongs to its hit: it appears at a point around the enemy's head (hits in a row go
// round four spots, left high, right high, left low, right low: a side's newer number starts
// below its older one, which is drifting up and away, so no two recent numbers meet), punches in (overshooting, then
// settling), and drifts away outward and up on a slight arc, tilted the way it travels, as it
// fades. The digits are a heavy italic in a red-to-dark-red gradient with a dark outline.
// A crit is bigger, flashes white as it lands and shudders for an instant; a hit from a card
// played at red is a little bigger too; bigger hits are slightly larger numbers.
// The design below is fixed in code; the number (its font) is the template in the scene.

using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public sealed class DamageNumbers : HitEffect
{
    [Tooltip("The number (copied for each hit; hidden itself): its font and size are the base look.")]
    [SerializeField] TMP_Text number;

    // Colors: the gradient's top and bottom, a crit's, and the outline.
    static readonly Color Top = new(1f, 0.33f, 0.27f), Bottom = new(0.52f, 0.04f, 0.04f);
    static readonly Color CritTop = new(1f, 0.5f, 0.42f), CritBottom = new(0.72f, 0.05f, 0.05f);
    static readonly Color Outline = new(0.1f, 0.02f, 0.02f, 0.9f);
    const float OutlineWidth = 0.2f;

    // Where: four spots around the top of the head, taken in turn (side, how far across and how high,
    // as fractions of the enemy's height), each nudged a little at random.
    static readonly (int side, float across, float up)[] Spots = { (-1, 0.22f, 0.16f), (1, 0.24f, 0.14f), (-1, 0.12f, -0.07f), (1, 0.14f, -0.09f) };
    const float Nudge = 0.04f;
    // The drift over its life, in pixels (outward, and up), with a slight fall at the end.
    const float DriftOutMin = 40f, DriftOutMax = 70f, DriftUpMin = 22f, DriftUpMax = 40f, Fall = 12f;
    const float TiltMin = 4f, TiltMax = 11f; // degrees, leaning the way it goes

    // Timing: punch in, settle, hold, fade (seconds).
    const float Life = 0.8f, Punch = 0.08f, Settle = 0.1f, FadeFrom = 0.55f; // fades over the last 45%
    const float StartScale = 0.35f, Overshoot = 1.28f;
    const float CritScale = 1.38f, RedScale = 1.12f, CritFlash = 0.09f, CritShudder = 0.1f, ShudderPixels = 2.5f;

    readonly List<TMP_Text> _pool = new();
    int _spot = -1;
    float _last;

    public override void Land(Place at, Combat.Event hit)
    {
        var t = _pool.Find(x => !x.gameObject.activeSelf);
        if (t == null)
        {
            t = Instantiate(number, number.transform.parent);
            t.name = "Damage";
            var m = t.fontMaterial; // its own copy, with the outline on
            m.EnableKeyword(ShaderUtilities.Keyword_Outline);
            m.SetFloat(ShaderUtilities.ID_OutlineWidth, OutlineWidth);
            m.SetColor(ShaderUtilities.ID_OutlineColor, Outline);
            t.outlineWidth = OutlineWidth;
            t.outlineColor = Outline;
            t.enableVertexGradient = true;
            _pool.Add(t);
        }
        t.text = hit.Amount.ToString();
        t.color = Color.white; // the gradient carries the color
        bool crit = hit.Crit;
        t.colorGradient = crit ? new VertexGradient(CritTop, CritTop, CritBottom, CritBottom) : new VertexGradient(Top, Top, Bottom, Bottom);

        // The next spot round the head (a pause starts the round again); vary it, the drift and the tilt.
        if (Time.time - _last > Life) _spot = -1;
        _last = Time.time;
        _spot = (_spot + 1) % Spots.Length;
        var (side, a, u) = Spots[_spot];
        var from = at.Head + new Vector2((a + Random.Range(-Nudge, Nudge)) * side, u + Random.Range(-Nudge, Nudge)) * at.Size;
        var drift = new Vector2(Random.Range(DriftOutMin, DriftOutMax) * side, Random.Range(DriftUpMin, DriftUpMax));
        float tilt = -Random.Range(TiltMin, TiltMax) * side;
        float size = Mathf.Clamp(0.9f + 0.12f * Mathf.Log10(Mathf.Max(1, hit.Amount)), 0.9f, 1.25f)
            * (crit ? CritScale : hit.Level >= Combat.Red ? RedScale : 1f);
        StartCoroutine(Pop(t, from, drift, tilt, size, crit));
    }

    IEnumerator Pop(TMP_Text t, Vector2 from, Vector2 drift, float tilt, float size, bool crit)
    {
        var r = t.rectTransform;
        t.transform.SetAsLastSibling();
        t.gameObject.SetActive(true);
        r.localRotation = Quaternion.Euler(0f, 0f, tilt);
        for (float s = 0f; s < Life; s += Time.deltaTime)
        {
            float k = s / Life;
            // The punch: in fast, past full size, back.
            float scale = s < Punch ? Mathf.Lerp(StartScale, Overshoot, 1f - (1f - s / Punch) * (1f - s / Punch))
                : s < Punch + Settle ? Mathf.Lerp(Overshoot, 1f, WorldMap.FadeEase((s - Punch) / Settle))
                : 1f;
            // The drift: quick at first, easing off, then a slight fall.
            float go = 1f - (1f - k) * (1f - k);
            var pos = from + drift * go - new Vector2(0f, Fall * k * k);
            if (crit && s < CritShudder) pos += new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * ShudderPixels;
            r.anchoredPosition = pos;
            r.localScale = Vector3.one * scale * size;
            t.alpha = k < FadeFrom ? 1f : 1f - (k - FadeFrom) / (1f - FadeFrom);
            // A crit flashes white as it lands.
            if (crit) t.colorGradient = s < CritFlash
                ? new VertexGradient(Color.white, Color.white, Color.Lerp(Color.white, CritBottom, s / CritFlash), Color.Lerp(Color.white, CritBottom, s / CritFlash))
                : new VertexGradient(CritTop, CritTop, CritBottom, CritBottom);
            yield return null;
        }
        t.gameObject.SetActive(false);
    }

    void OnDisable()
    {
        foreach (var t in _pool) t.gameObject.SetActive(false);
    }
}
