// The damage number of a hit (a HitEffect, listed under BattleFx's Every Hit). Only the hits
// that matter get one: a crit, a hit from a card played at red, or a card's finishing blow
// (Dragon Blade's last hit). Everything else lands without a number.
// The look is a struck mark, not a counter: upright, tightly set crimson digits (bright crimson
// to deep wine, a dark edge and a soft shadow) that slam down onto their spot as a cut of light
// slashes across behind them, hold still for a moment, then lift a little and fade.
//   Where: round four spots about the enemy's head in turn (left high, right high, left low,
//     right low), so the numbers of a run never sit on each other.
//   A crit is larger and lands white-hot, cooling to crimson.
//   A finishing blow is the big one: centred above the head, slammed in from far larger, white-hot
//     with a shudder, two crossing cuts behind it, held longer.
// The design is fixed in code; the scene gives the number's font (the template) and the glow
// texture the cuts are drawn with.

using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class DamageNumbers : HitEffect
{
    [Tooltip("The number (copied for each hit; hidden itself): its font is the look's.")]
    [SerializeField] TMP_Text number;
    [Tooltip("The soft spot the cuts behind the numbers are drawn with (Art/Fx/glow.png).")]
    [SerializeField] Texture glow;

    // The digits: crimson to deep wine, a dark edge, a soft shadow, set tight.
    static readonly Color Top = new(0.93f, 0.17f, 0.2f), Bottom = new(0.4f, 0.03f, 0.06f);
    static readonly Color Edge = new(0.07f, 0.01f, 0.02f, 0.95f), Shadow = new(0f, 0f, 0f, 0.55f);
    const float EdgeWidth = 0.14f, Spacing = -3f;
    // The cut behind: its color, thickness (pixels), length (times the digits' width) and slant.
    static readonly Color Cut = new(1f, 0.82f, 0.8f, 0.9f);
    const float CutThick = 5f, CutLength = 1.7f, CutSlant = 18f;

    static readonly (int side, float across, float up)[] Spots = { (-1, 0.22f, 0.16f), (1, 0.24f, 0.14f), (-1, 0.12f, -0.07f), (1, 0.14f, -0.09f) };
    const float Nudge = 0.03f;

    // Timing (seconds) and sizes for a plain, a crit and a finishing number.
    const float Life = 0.7f, Slam = 0.07f, Hold = 0.32f, Lift = 16f;
    const float SlamFrom = 1.7f, RedScale = 1.08f, CritScale = 1.3f, HotTime = 0.1f;
    const float FinaleLife = 1.3f, FinaleHold = 0.7f, FinaleScale = 2.2f, FinaleSlamFrom = 3.4f, FinaleHot = 0.16f, FinaleShudder = 0.16f, ShudderPixels = 3f;
    const float FinaleAbove = 0.2f; // above the head, as a fraction of the enemy's height

    readonly List<TMP_Text> _pool = new();
    readonly List<RawImage> _cuts = new();
    int _spot = -1;
    float _last;

    // A few numbers made ready ahead (their materials set up), so the first one never shows a blank frame.
    void Start()
    {
        for (int i = 0; i < 6; i++) _pool.Add(Make());
    }

    public override void Land(Place at, Combat.Event hit)
    {
        bool crit = hit.Crit, red = hit.Level >= Combat.Red, finale = at.Finale;
        if (!crit && !red && !finale) return; // only the hits that matter

        var t = Number();
        t.text = hit.Amount.ToString();
        t.ForceMeshUpdate();
        float width = t.preferredWidth;

        Vector2 from;
        int side;
        if (finale) { from = at.Head + new Vector2(0f, FinaleAbove * at.Size); side = 1; }
        else
        {
            if (Time.time - _last > Life) _spot = -1;
            _last = Time.time;
            _spot = (_spot + 1) % Spots.Length;
            var (s, a, u) = Spots[_spot];
            side = s;
            from = at.Head + new Vector2((a + Random.Range(-Nudge, Nudge)) * s, u + Random.Range(-Nudge, Nudge)) * at.Size;
        }
        float size = finale ? FinaleScale : crit ? CritScale : RedScale;
        float slant = (CutSlant + Random.Range(-6f, 6f)) * side;
        var cuts = finale ? new[] { Cutter(), Cutter() } : new[] { Cutter() };
        StartCoroutine(Strike(t, cuts, from, width, size, slant, crit || finale, finale));
    }

    TMP_Text Number()
    {
        var t = _pool.Find(x => !x.gameObject.activeSelf);
        if (t != null) return t;
        t = Make();
        _pool.Add(t);
        return t;
    }

    TMP_Text Make()
    {
        var t = Instantiate(number, number.transform.parent);
        t.name = "Damage";
        var m = t.fontMaterial; // its own copy: the edge and the shadow
        m.EnableKeyword(ShaderUtilities.Keyword_Outline);
        m.SetFloat(ShaderUtilities.ID_OutlineWidth, EdgeWidth);
        m.SetColor(ShaderUtilities.ID_OutlineColor, Edge);
        m.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        m.SetColor(ShaderUtilities.ID_UnderlayColor, Shadow);
        m.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.6f);
        m.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.8f);
        m.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.35f);
        t.outlineWidth = EdgeWidth;
        t.outlineColor = Edge;
        t.characterSpacing = Spacing;
        t.fontStyle = FontStyles.Normal;
        t.enableVertexGradient = true;
        t.color = Color.white; // the gradient carries the color
        t.gameObject.SetActive(false);
        return t;
    }

    RawImage Cutter()
    {
        var c = _cuts.Find(x => !x.gameObject.activeSelf);
        if (c != null) { c.gameObject.SetActive(true); return c; }
        var go = new GameObject("Cut", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        go.layer = gameObject.layer;
        c = go.GetComponent<RawImage>();
        c.texture = glow;
        c.raycastTarget = false;
        c.rectTransform.SetParent(number.transform.parent, false);
        _cuts.Add(c);
        return c;
    }

    IEnumerator Strike(TMP_Text t, RawImage[] cuts, Vector2 at, float width, float size, float slant, bool hot, bool finale)
    {
        var r = t.rectTransform;
        float life = finale ? FinaleLife : Life, hold = finale ? FinaleHold : Hold, slamFrom = finale ? FinaleSlamFrom : SlamFrom;
        float hotTime = finale ? FinaleHot : HotTime;
        r.localRotation = Quaternion.identity;
        for (int i = 0; i < cuts.Length; i++)
        {
            var c = cuts[i];
            c.gameObject.SetActive(true);
            c.transform.SetAsLastSibling();
            var cr = c.rectTransform;
            cr.anchoredPosition = at;
            cr.localRotation = Quaternion.Euler(0f, 0f, i == 0 ? slant : -slant);
            cr.sizeDelta = new Vector2(width * size * CutLength, CutThick * (finale ? 1.7f : 1f) * (hot ? 1.2f : 1f));
        }
        t.transform.SetAsLastSibling(); // the digits over their cuts
        t.gameObject.SetActive(true);
        for (float s = 0f; s < life; s += Time.deltaTime)
        {
            // The slam: from larger, down onto the spot.
            float k = Mathf.Clamp01(s / Slam);
            float scale = Mathf.Lerp(slamFrom, 1f, 1f - (1f - k) * (1f - k) * (1f - k));
            // Held, then lifting a little as it fades.
            float after = Mathf.Clamp01((s - hold) / (life - hold));
            var pos = at + new Vector2(0f, Lift * after * after);
            if (finale && s < FinaleShudder) pos += new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * ShudderPixels;
            r.anchoredPosition = pos;
            r.localScale = Vector3.one * scale * size;
            t.alpha = 1f - after;
            // Hot hits land white and cool to crimson.
            float heat = hot ? 1f - Mathf.Clamp01(s / hotTime) : 0f;
            t.colorGradient = new VertexGradient(Color.Lerp(Top, Color.white, heat), Color.Lerp(Top, Color.white, heat),
                Color.Lerp(Bottom, Color.white, heat * 0.8f), Color.Lerp(Bottom, Color.white, heat * 0.8f));
            // The cuts: slashed across in an instant, then fading well before the digits.
            float draw = Mathf.Clamp01(s / (Slam * 0.9f));
            float fade = 1f - Mathf.Clamp01((s - Slam) / (finale ? 0.5f : 0.28f));
            foreach (var c in cuts)
            {
                c.rectTransform.localScale = new Vector3(draw, 1f, 1f);
                var col = Cut; col.a *= fade;
                c.color = col;
            }
            yield return null;
        }
        t.gameObject.SetActive(false);
        foreach (var c in cuts) c.gameObject.SetActive(false);
    }

    void OnDisable()
    {
        foreach (var t in _pool) t.gameObject.SetActive(false);
        foreach (var c in _cuts) c.gameObject.SetActive(false);
    }
}
