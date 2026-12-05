// Iai Slash's cast (a CastEffect, id "iai_slash"): the draw and the cut, in the flow of an iai.
//   The draw: a faint shine swells at the elf's waist, the blade in its scabbard catching the
//     light; as it peaks, the cut begins.
//   The cut: a wide arc sweeps round the enemy in one unbroken motion: in along the far side,
//     round past the enemy's right, back along the near side to its left (a flat ellipse seen
//     from slightly above). The tip moves the way a drawn blade's does: it bursts out of the
//     scabbard, is at its fastest early in the cut, then slows through the follow-through as
//     the blade is reined in (its speed measured along the arc itself). It's drawn light: only
//     the outer edge (the blade's tip) is bright, fading out toward the handle side, and thinner
//     on the far side than the near side.
//   The stillness (zanshin): the arc holds while a gleam glides along it, then fades.
// Iai Slash deals no damage, so nothing lands.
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

    // The arc: its centre from the enemy's middle and its half-width and half-height (fractions of the
    // enemy's height); where it starts and ends, in degrees round it (90 the far side, -90 the near side).
    static readonly Vector2 Centre = new(-0.45f, -0.06f), Radius = new(0.85f, 0.26f);
    const float From = 176f, To = -124f;
    const float Sweep = 0.22f, Stillness = 0.25f, Fade = 0.3f;
    const float Width = 64f;     // the band, from the bright tip edge to the faded handle side, in pixels
    const float Softness = 1.6f; // how fast it fades toward the handle side
    const float Glow = 10f, Glint = 20f, Trail = 0.8f;
    const float Depth = 0.45f;   // how much thinner the far side is (and fuller the near side)
    // The tip's motion: where it is (0 to 1 along the arc) over the sweep (0 to 1). Its speed peaks
    // about a third of the way through the sweep, then falls away over the rest.
    static float Tip(float k)
    {
        float u = Mathf.Pow(k, 0.6f);
        return u * u * u * (u * (u * 6f - 15f) + 10f);
    }

    TrailPool _pool;

    public override float Length => CutAfter + Sweep + Stillness + Fade;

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
        // The arc's points spaced evenly along its length (so the tip's speed is its real speed),
        // each with its angle round the enemy.
        const int Points = 64, Fine = 512;
        var fine = new Vector2[Fine + 1];
        var run = new float[Fine + 1];
        for (int i = 0; i <= Fine; i++)
        {
            fine[i] = Arc(Mathf.Lerp(From, To, (float)i / Fine));
            if (i > 0) run[i] = run[i - 1] + Vector2.Distance(fine[i - 1], fine[i]);
        }
        var even = new System.Collections.Generic.List<Vector2>();
        var angles = new float[Points + 1];
        for (int p = 0, i = 1; p <= Points; p++)
        {
            float want = run[Fine] * p / Points;
            while (i < Fine && run[i] < want) i++;
            float f = Mathf.InverseLerp(run[i - 1], run[i], want);
            even.Add(Vector2.Lerp(fine[i - 1], fine[i], f));
            angles[p] = Mathf.Lerp(From, To, (i - 1 + f) / Fine);
        }
        float AngleAt(float along)
        {
            float s = Mathf.Clamp01(along) * Points;
            int a = Mathf.Min((int)s, Points - 1);
            return Mathf.Lerp(angles[a], angles[a + 1], s - a);
        }
        var path = cut.ToLocal(space, even);
        var look = new SlashTrail.Look
        {
            Width = Width * size, Glow = Glow * size, Glint = Glint * size, Sweep = Sweep, Trail = Trail, Shine = Stillness, Fade = Fade,
            Alpha = 1f, Motion = Tip, Soft = Softness,
            Depth = along => 1f - Depth * Mathf.Sin(AngleAt(along) * Mathf.Deg2Rad),
        };
        yield return Release(cut, cut.Sweep(path, look));
    }

    IEnumerator Release(SlashTrail t, IEnumerator run)
    {
        yield return run;
        _pool.Release(t);
    }

    void OnDisable() => _pool?.ReleaseAll();
}
