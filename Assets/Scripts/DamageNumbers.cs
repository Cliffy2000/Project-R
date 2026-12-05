// The damage number of a hit (a HitEffect, listed under BattleFx's Every Hit). Only the hits
// that matter get one: a crit, a hit from a card played at red, or a card's finishing blow
// (Dragon Blade's last hit). Everything else lands without a number.
// The look: upright, tightly set crimson digits (bright crimson to deep wine, a dark edge and a
// soft shadow), stamped right onto the enemy where the hit lands, the way a struck spot reads.
// Each one snaps in at the spot (a quick punch from a touch larger), holds, then rises a few
// pixels as it fades. Nothing flies or arcs.
//   Where: a random point in a disc over the enemy's upper body, kept clear of the last few
//     numbers so a quick run reads as a tight cluster of separate hits.
//   A crit is larger and lands white-hot, cooling to crimson.
//   The hits leading up to a finishing blow are a little smaller and thinner, so the finish stands out.
//   A finishing blow is the big one: higher, by the top of the head, and it pops out rather than
//     stamps: growing from small as it moves up and a little to the right into its place, far
//     larger, white-hot, held longer.
// The design is fixed in code; the scene gives the number's font (the template).

using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public sealed class DamageNumbers : HitEffect
{
    [Tooltip("The number (copied for each hit; hidden itself): its font is the look's.")]
    [SerializeField] TMP_Text number;

    // The digits: crimson to deep wine, a dark edge, a soft shadow, set tight.
    static readonly Color Top = new(1f, 0.26f, 0.28f), Bottom = new(0.56f, 0.06f, 0.09f);
    static readonly Color Edge = new(0.07f, 0.01f, 0.02f, 0.95f), Shadow = new(0f, 0f, 0f, 0.55f);
    const float EdgeWidth = 0.14f, Spacing = -3f;

    // Where they're stamped: a disc over the upper body (its centre below the head, and its
    // radius, as fractions of the enemy's height), each at least Apart from the last Recent ones.
    const float Below = 0.22f, Radius = 0.2f, Apart = 0.11f;
    const int Recent = 3, Tries = 12;

    // Timing (seconds) and sizes for a plain, a crit and a finishing number.
    const float Life = 0.6f, Hold = 0.3f, Rise = 10f, Punch = 0.06f, PunchFrom = 1.3f;
    const float RedScale = 0.95f, CritScale = 1.15f, HotTime = 0.08f;
    const float LeadUpScale = 0.85f, LeadUpEdge = 0.7f, LeadUpThin = -0.12f; // size, edge width (a share) and face dilate
    const float FinaleLife = 1.3f, FinaleHold = 0.7f, FinaleScale = 2.4f, FinaleHot = 0.16f;
    // The finishing number's place (below the head's top, a fraction of the enemy's height, then
    // FinaleLean along its pop), its pop (seconds, pixels travelled, the size it starts at) and the
    // pop's direction (degrees from straight up, to the right).
    const float FinaleBelow = 0.13f, FinaleLean = 0.05f, FinalePop = 0.16f, FinaleTravel = 16f, FinaleFrom = 0.55f, FinaleTurn = 20f;
    static Vector2 PopDirection => new(Mathf.Sin(FinaleTurn * Mathf.Deg2Rad), Mathf.Cos(FinaleTurn * Mathf.Deg2Rad));

    readonly List<TMP_Text> _pool = new();
    readonly List<Vector2> _recent = new();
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

        var centre = at.Head - new Vector2(0f, Below * at.Size);
        if (Time.time - _last > Life) _recent.Clear();
        _last = Time.time;
        Vector2 spot = at.Head + (new Vector2(0f, -FinaleBelow) + PopDirection * FinaleLean) * at.Size;
        if (!finale)
        {
            // A random point in the disc, the first that's clear of the last few (or the clearest tried).
            float best = -1f;
            for (int i = 0; i < Tries; i++)
            {
                var p = centre + Random.insideUnitCircle * (Radius * at.Size);
                float near = float.MaxValue;
                foreach (var q in _recent) near = Mathf.Min(near, Vector2.Distance(p, q));
                if (near > best) { best = near; spot = p; }
                if (near >= Apart * at.Size) break;
            }
            _recent.Add(spot);
            if (_recent.Count > Recent) _recent.RemoveAt(0);
        }
        float size = (finale ? FinaleScale : crit ? CritScale : RedScale) * (at.LeadUp ? LeadUpScale : 1f);
        float edge = EdgeWidth * (at.LeadUp ? LeadUpEdge : 1f);
        t.outlineWidth = edge;
        t.fontMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth, edge);
        t.fontMaterial.SetFloat(ShaderUtilities.ID_FaceDilate, at.LeadUp ? LeadUpThin : 0f);
        StartCoroutine(Stamp(t, spot, size, crit || finale, finale));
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

    IEnumerator Stamp(TMP_Text t, Vector2 at, float size, bool hot, bool finale)
    {
        var r = t.rectTransform;
        float life = finale ? FinaleLife : Life, hold = finale ? FinaleHold : Hold;
        float hotTime = finale ? FinaleHot : HotTime;
        r.localRotation = Quaternion.identity;
        t.transform.SetAsLastSibling();
        t.gameObject.SetActive(true);
        for (float s = 0f; s < life; s += Time.deltaTime)
        {
            float scale;
            var pos = at;
            if (finale)
            {
                // The pop: growing from small with a little overshoot as it moves out into its place.
                float k = Mathf.Clamp01(s / FinalePop), go = 1f - (1f - k) * (1f - k) * (1f - k);
                scale = Mathf.Lerp(FinaleFrom, 1f, go) + 0.08f * Mathf.Sin(Mathf.PI * k);
                pos -= PopDirection * (FinaleTravel * (1f - go));
            }
            else
            {
                // The stamp: a quick punch down from a touch larger, right on the spot.
                float k = Mathf.Clamp01(s / Punch);
                scale = Mathf.Lerp(PunchFrom, 1f, 1f - (1f - k) * (1f - k));
            }
            // Held, then rising a little as it fades.
            float after = Mathf.Clamp01((s - hold) / (life - hold));
            pos += new Vector2(0f, Rise * after);
            r.anchoredPosition = pos;
            r.localScale = Vector3.one * scale * size;
            t.alpha = 1f - after * after;
            // Hot hits land white and cool to crimson.
            float heat = hot ? 1f - Mathf.Clamp01(s / hotTime) : 0f;
            t.colorGradient = new VertexGradient(Color.Lerp(Top, Color.white, heat), Color.Lerp(Top, Color.white, heat),
                Color.Lerp(Bottom, Color.white, heat * 0.8f), Color.Lerp(Bottom, Color.white, heat * 0.8f));
            yield return null;
        }
        t.gameObject.SetActive(false);
    }

    void OnDisable()
    {
        foreach (var t in _pool) t.gameObject.SetActive(false);
    }
}
