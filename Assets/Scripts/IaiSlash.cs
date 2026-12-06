// Iai Slash's cast (a CastEffect, id "iai_slash"): the draw and the cut, in the flow of an iai.
//   The draw: after a brief beat (DrawDelay), a faint shine swells at the elf's waist, the blade
//     in its scabbard catching the light; a moment after it peaks (CutPause), the cut begins.
//   The cut: a wide arc sweeps in one unbroken motion: in along the far side, round, and back
//     along the near side to the left (a flat ellipse seen from slightly above), placed so that
//     its turn, the blade's furthest reach, passes through the enemy's middle. The tip moves the way a drawn blade's does: it bursts out of the
//     scabbard, is at its fastest early in the cut, then slows through the follow-through as
//     the blade is reined in (its speed measured along the arc itself). It's drawn light: only
//     the outer edge (the blade's tip) is bright, fading out toward the handle side, and thinner
//     on the far side than the near side.
//   The strike: as the tip passes the enemy's middle the enemy flinches (BattleFx, StrikeAt), a
//     small glint flashes there, and the mark of the cut opens across its body: one straight line
//     running down to the right, the way the blade went, slicing open from its upper left end to
//     its lower right as the blade passes, widest at the middle and narrowing to sharp points. It
//     lands white-hot for an instant and settles to pale steel with only a faint haze, fading over
//     a second and a half. The mark lingers on its own: the next card doesn't wait for it.
//   The stillness (zanshin): the arc holds while a gleam glides along it, then fades.
// Iai Slash deals no damage, so no hit lands.
// The shape and timing below are the effect's design, fixed in code; Size scales it all.

using System.Collections;
using UnityEngine;

[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // Crossing is worked out from the arc's fixed shape, the same every session
public sealed class IaiSlash : CastEffect
{
    [Tooltip("The trail (copied each time; hidden itself).")]
    [SerializeField] SlashTrail line;
    [Tooltip("Scales the whole effect: the arc's size, its width and the glints (1: as designed).")]
    [SerializeField] float size = 1.15f;

    // The draw: the beat before it (seconds), where (from the elf's chest, in pixels: her waist,
    // at her front), the shine's size, its strength, how long it swells and then fades (seconds),
    // and the pause from its peak to the cut.
    const float DrawDelay = 0.1f;
    static readonly Vector2 DrawAt = new(40f, -52f);
    const float DrawShine = 24f, DrawAlpha = 0.55f, DrawRise = 0.2f, DrawFade = 0.2f, CutPause = 0.1f;
    const float CutAfter = DrawDelay + DrawRise + CutPause; // seconds from the start to the cut

    // The arc: its centre from the enemy's middle and its half-width and half-height (fractions of the
    // enemy's height); where it starts and ends, in degrees round it (90 the far side, -90 the near side).
    // The centre sits far enough left that the arc's turn passes through the enemy's middle.
    static readonly Vector2 Centre = new(-0.83f, -0.06f), Radius = new(0.85f, 0.26f);
    const float From = 176f, To = -124f;
    const float Sweep = 0.22f, Stillness = 0.25f, Fade = 0.3f;
    const float Width = 64f;     // the band, from the bright tip edge to the faded handle side, in pixels
    const float Softness = 1.6f; // how fast it fades toward the handle side
    const float Glow = 10f, Glint = 20f, Trail = 0.8f;
    const float Depth = 0.45f;   // how much thinner the far side is (and fuller the near side)
    // The mark it leaves across the enemy: how long it takes to slice open (centred on the tip's
    // passing), to fade, and to cool from white-hot (seconds); the glint where the tip passes the
    // middle (its size, rise and fall).
    const float MarkGrow = 0.1f, MarkFade = 1.6f, MarkHot = 0.25f;
    const float MarkGlint = 20f, MarkGlintRise = 0.04f, MarkGlintFall = 0.45f;
    // The mark's shape: half its length (a fraction of the enemy's height), its width at the
    // middle (pixels) and its slope (degrees, down to the right: the blade's way).
    const float MarkHalf = 0.28f, MarkWidth = 5f, MarkSlope = 14f;
    // The mark's colors once it cools: pale steel, a faint haze.
    static readonly Color SteelEdge = new(0.95f, 0.97f, 1f), SteelBody = new(0.8f, 0.85f, 0.93f), SteelHaze = new(0.65f, 0.75f, 0.9f, 0.22f);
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

    // How far through the sweep (by time) the tip passes nearest the enemy's middle: worked out
    // once from the arc's shape (in fractions of the enemy's height, so its size doesn't matter).
    static float Crossing => _crossing ??= FindCrossing();
    static float? _crossing;

    static float FindCrossing()
    {
        const int Steps = 1024;
        float total = 0f, best = float.MaxValue, bestRun = 0f;
        Vector2 last = Point(From);
        for (int i = 1; i <= Steps; i++)
        {
            var p = Point(Mathf.Lerp(From, To, (float)i / Steps));
            total += Vector2.Distance(last, p);
            last = p;
            if (p.sqrMagnitude < best) { best = p.sqrMagnitude; bestRun = total; }
        }
        float along = bestRun / total, lo = 0f, hi = 1f;
        for (int i = 0; i < 30; i++) { float mid = (lo + hi) / 2f; if (Tip(mid) < along) lo = mid; else hi = mid; }
        return lo;
    }

    // A point of the arc from the enemy's middle, in fractions of its height.
    static Vector2 Point(float deg) => Centre + new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad) * Radius.x, Mathf.Sin(deg * Mathf.Deg2Rad) * Radius.y);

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

        // The draw, after a beat. Its sound is the whole move: the draw's ring, then the cut
        // DrawRise + CutPause (0.3 s) in, the blade crossing the enemy 75 ms after that.
        yield return new WaitForSeconds(DrawDelay);
        Sfx.Play("iai_slash");
        var flash = Plain(_pool.Get("Draw"));
        StartCoroutine(Release(flash, flash.Star(flash.ToLocal(space, at.From + DrawAt), DrawShine * size, DrawRise, DrawFade, DrawAlpha)));
        yield return new WaitForSeconds(DrawRise + CutPause);

        // The cut, and the stillness after it.
        var cut = Plain(_pool.Get("Cut"));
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
        // The mark across the enemy's body, left as the tip passes its middle.
        StartCoroutine(Mark(space, middle, at.Size, Crossing * Sweep));
        var look = new SlashTrail.Look
        {
            Width = Width * size, Glow = Glow * size, Glint = Glint * size, Sweep = Sweep, Trail = Trail, Shine = Stillness, Fade = Fade,
            Alpha = 1f, Motion = Tip, Soft = Softness,
            Depth = along => 1f - Depth * Mathf.Sin(AngleAt(along) * Mathf.Deg2Rad),
        };
        yield return Release(cut, cut.Sweep(path, look));
    }

    // The cut's mark on the enemy: a glint where the tip passed the middle, and a bright line along
    // where the blade went (a white core in a soft glow), fading slowly. It's not part of the
    // cast's length, so nothing waits for it.
    IEnumerator Mark(RectTransform space, Vector2 middle, float enemy, float after)
    {
        // It starts opening just before the tip passes the middle, and is half open as it does.
        yield return new WaitForSeconds(Mathf.Max(0f, after - MarkGrow * 0.5f));
        float width = MarkWidth;
        var dir = new Vector2(Mathf.Cos(MarkSlope * Mathf.Deg2Rad), -Mathf.Sin(MarkSlope * Mathf.Deg2Rad)) * (MarkHalf * enemy);
        var line = new System.Collections.Generic.List<Vector2>(); // from its upper left end to its lower right
        for (int i = 0; i <= 24; i++) line.Add(Vector2.Lerp(middle - dir, middle + dir, i / 24f));
        StartCoroutine(FlashGlint(space, middle, MarkGrow * 0.5f));
        // White-hot for an instant (in the plain colors, with its glow), over the cooled steel line.
        var steel = _pool.Get("Mark");
        steel.edgeColor = SteelEdge; steel.color = SteelBody; steel.glowColor = SteelHaze;
        StartCoroutine(Release(steel, steel.Line(steel.ToLocal(space, line), width * size, MarkGrow, MarkFade, 1f, 0.5f, 1.2f)));
        var hot = Plain(_pool.Get("MarkHot"));
        yield return Release(hot, hot.Line(hot.ToLocal(space, line), width * 1.3f * size, MarkGrow, MarkHot, 1f, 0.5f, 2f));
    }

    // The glint where the tip passes the enemy's middle.
    IEnumerator FlashGlint(RectTransform space, Vector2 middle, float after)
    {
        yield return new WaitForSeconds(after);
        var glint = Plain(_pool.Get("MarkGlint"));
        yield return Release(glint, glint.Star(glint.ToLocal(space, middle), MarkGlint * size, MarkGlintRise, MarkGlintFall));
    }

    // A copy back in the trail's own colors (the mark tints its steel line).
    SlashTrail Plain(SlashTrail t)
    {
        t.edgeColor = line.edgeColor; t.color = line.color; t.glowColor = line.glowColor;
        return t;
    }

    IEnumerator Release(SlashTrail t, IEnumerator run)
    {
        yield return run;
        _pool.Release(t);
    }

    void OnDisable() => _pool?.ReleaseAll();
}
