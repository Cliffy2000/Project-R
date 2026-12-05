// The damage number of a hit (a HitEffect, listed under BattleFx's Every Hit). Only the hits
// that matter get one: a crit, a hit from a card played at red, or a card's finishing blow
// (Dragon Blade's last hit). Everything else lands without a number.
// The look: upright, tightly set crimson digits (bright crimson to deep wine, a dark edge and a
// soft shadow). Each number jumps out of the enemy's body, from a point on a ring round where the
// hits land (on the side it settles toward), springing up and out on a short arc to settle beside the head, holds for a moment, then drifts off a
// little (its own way, mostly upward) and fades.
//   Where they settle: round four spots about the head in turn (left high, right high, left low,
//     right low), so the numbers of a run never sit on each other.
//   A crit is larger and lands white-hot, cooling to crimson.
//   A finishing blow is the big one: it jumps from the hit straight up to centre above the head,
//     growing far larger, white-hot with a shudder, held longer.
// Each number's spot, tilt and drift are nudged at random so no two land alike.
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

    static readonly (int side, float across, float up)[] Spots = { (-1, 0.1f, 0.1f), (1, 0.11f, 0.08f), (-1, 0.09f, -0.01f), (1, 0.1f, -0.03f) }; // close in: they may cover the enemy
    const float Nudge = 0.03f;         // the spot's random nudge, as a fraction of the enemy's height
    const float Tilt = 6f;             // degrees of random tilt
    const float DriftAngle = 30f;      // degrees the drift may turn from straight up, outward-leaning

    // Timing (seconds) and sizes for a plain, a crit and a finishing number.
    const float Life = 0.7f, Hold = 0.32f, Lift = 18f;
    const float RedScale = 0.95f, CritScale = 1.15f, HotTime = 0.1f;
    const float FinaleLife = 1.3f, FinaleHold = 0.7f, FinaleScale = 2.4f, FinaleHot = 0.16f, FinaleShudder = 0.16f, ShudderPixels = 3f;
    const float FinaleAbove = 0.2f; // above the head, as a fraction of the enemy's height
    // The jump out of the hit: seconds, how high the arc bows (a fraction of the enemy's height),
    // and the size it starts at. It starts on a ring round the hit point, RingMin to RingMax of
    // the enemy's height out.
    const float Jump = 0.16f, ArcHeight = 0.1f, JumpFrom = 0.35f, RingMin = 0.1f, RingMax = 0.18f;

    readonly List<TMP_Text> _pool = new();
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
        // It jumps from a point on a ring round the hit point, on the side it settles toward (the
        // finishing number from anywhere on the ring's upper half).
        float angle = finale ? Random.Range(20f, 160f) : side > 0 ? Random.Range(-80f, 80f) : Random.Range(100f, 260f);
        var hitPoint = at.To + (Vector2)(Quaternion.Euler(0f, 0f, angle) * Vector3.right) * (Random.Range(RingMin, RingMax) * at.Size);
        float size = finale ? FinaleScale : crit ? CritScale : RedScale;
        float tilt = finale ? 0f : Random.Range(-Tilt, Tilt);
        float turn = finale ? 0f : Random.Range(0f, DriftAngle) * side; // leaning outward, its own amount
        var drift = (Vector2)(Quaternion.Euler(0f, 0f, -turn) * Vector3.up);
        StartCoroutine(Strike(t, hitPoint, from, drift, tilt, size, crit || finale, finale, ArcHeight * at.Size));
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

    IEnumerator Strike(TMP_Text t, Vector2 hitPoint, Vector2 at, Vector2 drift, float tilt, float size, bool hot, bool finale, float arc)
    {
        var r = t.rectTransform;
        float life = finale ? FinaleLife : Life, hold = finale ? FinaleHold : Hold;
        float hotTime = finale ? FinaleHot : HotTime;
        r.localRotation = Quaternion.Euler(0f, 0f, tilt);
        t.transform.SetAsLastSibling();
        t.gameObject.SetActive(true);
        for (float s = 0f; s < life; s += Time.deltaTime)
        {
            // The jump: out of the hit point on a short arc, growing past full size and settling.
            float k = Mathf.Clamp01(s / Jump), go = 1f - (1f - k) * (1f - k) * (1f - k);
            float scale = k < 1f ? Mathf.Lerp(JumpFrom, 1.12f, go) : Mathf.Lerp(1.12f, 1f, Mathf.Clamp01((s - Jump) / 0.08f));
            var jump = Vector2.Lerp(hitPoint, at, go) + new Vector2(0f, arc * Mathf.Sin(Mathf.PI * go));
            // Held, then drifting off a little its own way as it fades.
            float after = Mathf.Clamp01((s - hold) / (life - hold));
            var pos = jump + drift * (Lift * after * after);
            if (finale && s < FinaleShudder) pos += new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * ShudderPixels;
            r.anchoredPosition = pos;
            r.localScale = Vector3.one * scale * size;
            t.alpha = 1f - after;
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
