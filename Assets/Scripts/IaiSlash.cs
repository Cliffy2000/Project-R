// Iai Slash's cast (a CastEffect, id "iai_slash"): the draw and the cut, in the flow of an iai.
//   The draw: a flash of steel at the elf's hip as the blade leaves the scabbard.
//   The cut: a beat later, a wide arc sweeps round the enemy in one unbroken motion, fast and
//     slowing as it wraps: in along the far side, round past the enemy's right, back along the
//     near side to its left (a flat ellipse seen from slightly above). It's drawn light: only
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

    // The draw: where (from the elf's chest, in pixels), the flash's size, and its rise and fade (seconds).
    static readonly Vector2 DrawAt = new(62f, -40f); // at her front, clear of her figure
    const float DrawFlash = 42f, DrawRise = 0.03f, DrawFade = 0.16f;
    const float CutAfter = 0.08f; // seconds from the draw to the cut

    // The arc: its centre from the enemy's middle and its half-width and half-height (fractions of the
    // enemy's height); where it starts and ends, in degrees round it (90 the far side, -90 the near side).
    static readonly Vector2 Centre = new(-0.45f, -0.06f), Radius = new(0.85f, 0.26f);
    const float From = 176f, To = -124f;
    const float Sweep = 0.22f, Stillness = 0.25f, Fade = 0.3f;
    const float Width = 64f;     // the band, from the bright tip edge to the faded handle side, in pixels
    const float Softness = 1.6f; // how fast it fades toward the handle side
    const float Glow = 10f, Glint = 20f, Trail = 0.8f;
    const float Depth = 0.45f;   // how much thinner the far side is (and fuller the near side)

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
        var flash = _pool.Get("Draw");
        StartCoroutine(Release(flash, flash.Star(flash.ToLocal(space, at.From + DrawAt), DrawFlash * size, DrawRise, DrawFade)));
        yield return new WaitForSeconds(CutAfter);

        // The cut, and the stillness after it.
        var cut = _pool.Get("Cut");
        var path = cut.ToLocal(space, SlashTrail.Curve(Arc, From, To, 64));
        var look = new SlashTrail.Look
        {
            Width = Width * size, Glow = Glow * size, Glint = Glint * size, Sweep = Sweep, Trail = Trail, Shine = Stillness, Fade = Fade,
            Alpha = 1f, Ease = 0.7f, Soft = Softness,
            Depth = along => 1f - Depth * Mathf.Sin(Mathf.Lerp(From, To, along) * Mathf.Deg2Rad),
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
