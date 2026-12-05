// Iai Slash's cast (a CastEffect, id "iai_slash"): the draw and the cut, in the flow of an iai.
//   The draw: a faint shine swells at the elf's waist, the blade in its scabbard catching the
//     light; as it peaks, the cut begins.
//   The cut: a wide, flat arc (a sixth of a long ellipse, bowing up a little) sweeps left to
//     right straight through the enemy's middle in one unbroken motion. The tip moves the way a
//     drawn blade's does: it bursts out of the scabbard, is at its fastest early in the cut, then
//     slows through the follow-through as the blade is reined in (its speed measured along the
//     arc itself). It's drawn light: only the outer edge (the blade's tip) is bright, fading out
//     toward the handle side, fullest where it crosses the enemy.
//   The strike: as the tip crosses the enemy's middle the enemy flinches (BattleFx, StrikeAt),
//     and a thin mark of the cut is left across its body, fading over a second and a half. The
//     mark lingers on its own: the next card doesn't wait for it.
//   The stillness (zanshin): the arc holds while a gleam glides along it, then fades.
// Iai Slash deals no damage, so no hit lands.
// The shape and timing below are the effect's design, fixed in code; Size scales it all.

using System.Collections;
using UnityEngine;

public sealed class IaiSlash : CastEffect
{
    [Tooltip("The trail (copied each time; hidden itself).")]
    [SerializeField] SlashTrail line;
    [Tooltip("Scales the whole effect: the arc's size, its width and the glints (1: as designed).")]
    [SerializeField] float size = 1.15f;

    // The draw: where (from the elf's chest, in pixels: her waist, at her front), the shine's size,
    // its strength, how long it swells (the cut starts as it peaks) and how long it then fades (seconds).
    static readonly Vector2 DrawAt = new(40f, -52f);
    const float DrawShine = 24f, DrawAlpha = 0.55f, DrawRise = 0.2f, DrawFade = 0.2f;
    const float CutAfter = DrawRise; // seconds from the draw to the cut

    // The arc: part of an ellipse whose top passes through the enemy's middle: its centre from the
    // middle and its half-width and half-height (fractions of the enemy's height); where it starts
    // and ends, in degrees round it (90 the top, at the enemy's middle).
    static readonly Vector2 Centre = new(0f, -0.5f), Radius = new(1.6f, 0.5f);
    const float From = 120f, To = 60f;
    const float Sweep = 0.22f, Stillness = 0.25f, Fade = 0.3f;
    const float Width = 64f;     // the band, from the bright tip edge to the faded handle side, in pixels
    const float Softness = 1.6f; // how fast it fades toward the handle side
    const float Glow = 10f, Glint = 20f, Trail = 0.8f;
    const float Depth = 0.45f;   // how much thinner its ends are than where it crosses the enemy
    // The mark it leaves across the enemy: how far either side of the middle (a fraction of the
    // enemy's height), its width (pixels), strength, and seconds to fade.
    const float MarkHalf = 0.26f, MarkWidth = 2.2f, MarkAlpha = 0.85f, MarkGrow = 0.04f, MarkFade = 1.6f;
    // How far through the sweep (by time) the tip crosses the middle: where Tip reaches half way.
    static readonly float Crossing = Mathf.Pow(0.5f, 1f / 0.6f);
    // The tip's motion: where it is (0 to 1 along the arc) over the sweep (0 to 1). Its speed peaks
    // about a third of the way through the sweep, then falls away over the rest.
    static float Tip(float k)
    {
        float u = Mathf.Pow(k, 0.6f);
        return u * u * u * (u * (u * 6f - 15f) + 10f);
    }

    TrailPool _pool;

    public override float Length => CutAfter + Sweep + Stillness + Fade;
    public override float StrikeAt => CutAfter + Crossing * Sweep;

    public override void Play(RectTransform caster, Combat.Event play, HitEffect.Place at)
    {
        _pool ??= new TrailPool(line);
        StartCoroutine(Run(at));
    }

    IEnumerator Run(HitEffect.Place at)
    {
        var space = (RectTransform)transform.parent;
        float h = at.Size * size;
        Vector2 middle = at.To - new Vector2(0f, 0.08f * at.Size); // the target point sits at 42% down the body, the middle at 50%
        Vector2 c = middle + Centre * h;
        Vector2 Arc(float deg) => c + new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad) * Radius.x, Mathf.Sin(deg * Mathf.Deg2Rad) * Radius.y) * h;

        // The draw.
        Sfx.Play("iai_ring");
        var flash = _pool.Get("Draw");
        StartCoroutine(Release(flash, flash.Star(flash.ToLocal(space, at.From + DrawAt), DrawShine * size, DrawRise, DrawFade, DrawAlpha)));
        yield return new WaitForSeconds(CutAfter);

        // The cut, and the stillness after it.
        Sfx.Play("iai_slash");
        var cut = _pool.Get("Cut");
        // The arc's points spaced evenly along its length (so the tip's speed is its real speed).
        const int Points = 64, Fine = 512;
        var fine = new Vector2[Fine + 1];
        var run = new float[Fine + 1];
        for (int i = 0; i <= Fine; i++)
        {
            fine[i] = Arc(Mathf.Lerp(From, To, (float)i / Fine));
            if (i > 0) run[i] = run[i - 1] + Vector2.Distance(fine[i - 1], fine[i]);
        }
        var even = new System.Collections.Generic.List<Vector2>();
        for (int p = 0, i = 1; p <= Points; p++)
        {
            float want = run[Fine] * p / Points;
            while (i < Fine && run[i] < want) i++;
            float f = Mathf.InverseLerp(run[i - 1], run[i], want);
            even.Add(Vector2.Lerp(fine[i - 1], fine[i], f));
        }
        var path = cut.ToLocal(space, even);
        // The mark across the enemy's body, left as the tip crosses its middle.
        var across = even.FindAll(p => Mathf.Abs(p.x - middle.x) <= MarkHalf * at.Size);
        if (across.Count >= 3) StartCoroutine(Mark(space, across, Crossing * Sweep));
        var look = new SlashTrail.Look
        {
            Width = Width * size, Glow = Glow * size, Glint = Glint * size, Sweep = Sweep, Trail = Trail, Shine = Stillness, Fade = Fade,
            Alpha = 1f, Motion = Tip, Soft = Softness,
            Depth = along => 1f - Depth * (1f - Mathf.Sin(Mathf.PI * Mathf.Clamp01(along))),
        };
        yield return Release(cut, cut.Sweep(path, look));
    }

    // The cut's mark on the enemy: a thin line drawn along where it passed, fading slowly. It's
    // not part of the cast's length, so nothing waits for it.
    IEnumerator Mark(RectTransform space, System.Collections.Generic.List<Vector2> across, float after)
    {
        yield return new WaitForSeconds(after);
        var mark = _pool.Get("Mark");
        yield return Release(mark, mark.Line(mark.ToLocal(space, across), MarkWidth * size, MarkGrow, MarkFade, MarkAlpha));
    }

    IEnumerator Release(SlashTrail t, IEnumerator run)
    {
        yield return run;
        _pool.Release(t);
    }

    void OnDisable() => _pool?.ReleaseAll();
}
