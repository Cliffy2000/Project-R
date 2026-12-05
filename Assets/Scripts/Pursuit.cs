// Pursuit's hits (a HitEffect, id "pursuit", named by both its attacks), as a swordsman would move:
//   the first two hits are one motion of two separate cuts: a cut down through the enemy from
//     high left, and the instant it finishes, a rising cut starting close to where the first
//     ended, back up through its right side at a clearly different angle. Each is its own clean mark (one gentle bow); they read
//     as one move by their timing, not by being joined.
//   the pursuing thrust (tsuki), only when the card raised Fervor (its level-up hit): after a beat
//     the elf lunges a step forward and a tight, bright line drives straight through the enemy's
//     centre, with a burst of light at the point, sparks and a small jolt; she settles back.
// The first hit plays the whole move; each hit lands as its cut passes through (LandAt).

using System.Collections;
using UnityEngine;

public sealed class Pursuit : HitEffect
{
    [Tooltip("The trail (copied for each stroke; hidden itself).")]
    [SerializeField] SlashTrail line;
    [Tooltip("The battle's figures (for the elf's lunge) and the parts that shake for the thrust.")]
    [SerializeField] BattleScene scene;
    [SerializeField] RectTransform[] shake;
    [Tooltip("Scales the whole effect: its paths, widths and glints (1: as set).")]
    [SerializeField] float size = 1.15f;

    [Header("The two cuts")]
    [Tooltip("Each cut: from, to (fractions of the enemy's height from its middle, up is +) and how far it bows.")]
    [SerializeField] Vector2 downFrom = new Vector2(-0.42f, 0.42f);
    [SerializeField] Vector2 downTo = new Vector2(0.20f, -0.38f);
    [SerializeField] float downBow = 0.05f;
    [SerializeField] Vector2 upFrom = new Vector2(0.12f, -0.37f);
    [SerializeField] Vector2 upTo = new Vector2(0.26f, 0.44f);
    [SerializeField] float upBow = -0.04f;
    [Tooltip("Seconds each cut takes, and the gap between them.")]
    [SerializeField] float downSweep = 0.12f;
    [SerializeField] float upSweep = 0.1f;
    [SerializeField] float gap = 0.01f;
    [SerializeField] float width = 11f;
    [SerializeField] float glow = 9f;
    [SerializeField] float glint = 12f;
    [Range(0f, 1f)] [SerializeField] float trail = 0.7f;
    [SerializeField] float shine = 0.04f;
    [SerializeField] float fade = 0.14f;

    [Header("The thrust (its level-up hit)")]
    [SerializeField] float beat = 0.1f;
    [SerializeField] float thrustSweep = 0.06f;
    [SerializeField] float thrustWidth = 7f;
    [SerializeField] float thrustGlint = 18f;
    [Tooltip("From and to, from the enemy's middle, in fractions of its height.")]
    [SerializeField] Vector2 thrustFrom = new Vector2(-0.8f, 0.1f);
    [SerializeField] Vector2 thrustTo = new Vector2(0.45f, 0.08f);
    [SerializeField] int thrustSparks = 12;
    [SerializeField] float thrustSparkReach = 0.5f;
    [SerializeField] float thrustShake = 3f;
    [Tooltip("How far the elf lunges forward (her own units), and seconds out and back.")]
    [SerializeField] float lunge = 22f;
    [SerializeField] float lungeOut = 0.07f;
    [SerializeField] float lungeBack = 0.25f;

    [Header("Sparks at each cut's pass")]
    [SerializeField] int sparks = 8;
    [SerializeField] float sparkReach = 0.45f;
    [SerializeField] float sparkTime = 0.26f;

    TrailPool _pool;
    int _count; // hits in the current play

    float UpStart => downSweep + gap;
    float ThrustStart => UpStart + upSweep + beat;
    const float Pass = 0.55f; // how far through a cut (by time) it passes the enemy's middle

    public override float LandAt(Combat.Event hit, int nth, float gap)
    {
        _count = nth == 0 ? 1 : Mathf.Max(_count, nth + 1);
        return nth == 0 ? downSweep * Pass
            : nth == 1 ? UpStart + upSweep * Pass
            : ThrustStart + thrustSweep * 0.6f + (nth - 2) * gap;
    }

    public override void Launch(Place at, Combat.Event hit, int nth)
    {
        if (nth != 0) return; // the first hit plays the whole move
        _pool ??= new TrailPool(line);
        StartCoroutine(Move(at));
    }

    IEnumerator Move(Place at)
    {
        var space = (RectTransform)transform.parent;
        float h = at.Size * size, t0 = Time.time;
        Vector2 middle = at.To - new Vector2(0f, 0.08f * at.Size); // the target point sits at 42% down the body, the middle at 50%

        Cut(space, middle, h, downFrom, downTo, downBow, downSweep);
        while (Time.time - t0 < UpStart) yield return null;
        Cut(space, middle, h, upFrom, upTo, upBow, upSweep);

        // The thrust, if the card raised Fervor (_count is complete well before this).
        if (_count < 3) yield break;
        while (Time.time - t0 < ThrustStart - lungeOut) yield return null;
        var elf = scene != null ? scene.Caster(CardView.Owner.Elf) : null;
        if (elf != null) StartCoroutine(Lunge(elf));
        while (Time.time - t0 < ThrustStart) yield return null;
        Vector2 a = middle + thrustFrom * h, b = middle + thrustTo * h;
        var thrust = _pool.Get("Thrust");
        var look = new SlashTrail.Look
        {
            Width = thrustWidth * size, Glow = glow * size, Glint = thrustGlint * size, Sweep = thrustSweep, Trail = 0.9f, Shine = 0.04f, Fade = 0.14f, Alpha = 1f,
            Ease = 1f, Depth = s => 0.5f + 0.5f * s, // it thickens toward the point
        };
        StartCoroutine(Release(thrust, thrust.Sweep(thrust.ToLocal(space, SlashTrail.Bend(a, (a + b) / 2f, b)), look)));
        StartCoroutine(Later(thrustSweep * 0.6f, () =>
        {
            Sparks(space, Vector2.Lerp(a, b, 0.72f), b - a, thrustSparks, thrustSparkReach * h);
            StartCoroutine(FieldFx.Shake(shake, thrustShake, 0.14f));
        }));
    }

    // One clean cut: two ends and a slight, even bow.
    void Cut(RectTransform space, Vector2 middle, float h, Vector2 from, Vector2 to, float bow, float sweep)
    {
        Vector2 a = middle + from * h, b = middle + to * h;
        Vector2 across = new Vector2(-(b - a).y, (b - a).x).normalized;
        var path = SlashTrail.Bend(a, (a + b) / 2f + across * bow * h, b);
        var cut = _pool.Get("Cut");
        var look = new SlashTrail.Look
        {
            Width = width * size, Glow = glow * size, Glint = glint * size, Sweep = sweep, Trail = trail, Shine = shine, Fade = fade, Alpha = 1f,
            Motion = k => k * k * (3f - 2f * k), Depth = s => 0.4f + 0.6f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(s)),
        };
        StartCoroutine(Release(cut, cut.Sweep(cut.ToLocal(space, path), look)));
        // Sparks where it passes nearest the enemy's middle, thrown along its travel.
        int best = 0;
        for (int i = 1; i < path.Count; i++) if ((path[i] - middle).sqrMagnitude < (path[best] - middle).sqrMagnitude) best = i;
        Vector2 at = path[best];
        StartCoroutine(Later(sweep * Pass, () => Sparks(space, at, b - a, sparks, sparkReach * h)));
    }

    IEnumerator Lunge(RectTransform elf)
    {
        Vector2 home = elf.anchoredPosition;
        yield return WorldMap.Animate(lungeOut, x => 1f - (1f - x) * (1f - x), x => elf.anchoredPosition = home + new Vector2(lunge * x, 0f));
        yield return WorldMap.Animate(lungeBack, WorldMap.FadeEase, x => elf.anchoredPosition = home + new Vector2(lunge * (1f - x), 0f));
        elf.anchoredPosition = home;
    }

    void Sparks(RectTransform space, Vector2 at, Vector2 dir, int count, float reach)
    {
        var s = _pool.Get("Sparks");
        var local = s.ToLocal(space, at);
        StartCoroutine(Release(s, s.Sparks(local, s.ToLocal(space, at + dir) - local, count, reach, sparkTime)));
    }

    IEnumerator Later(float delay, System.Action action)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);
        action();
    }

    IEnumerator Release(SlashTrail t, IEnumerator run)
    {
        yield return run;
        _pool.Release(t);
    }

    void OnDisable() => _pool?.ReleaseAll();
}
