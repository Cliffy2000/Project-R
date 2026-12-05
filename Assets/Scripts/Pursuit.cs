// Pursuit's hits (a HitEffect, id "pursuit", named by both its attacks), as a swordsman would move:
//   the swallow return (tsubame gaeshi): one unbroken motion. A long cut comes down through the
//     enemy from high left (the first hit), the blade turns at the bottom in a tight hook without
//     stopping, and rises straight back up through its right side (the second hit). It's drawn as
//     one ribbon in a V, opened wide enough that the two cuts never read as one line twice;
//     heavier on the way down, quicker on the way up.
//   the pursuing thrust (tsuki), only when the card raised Fervor (its level-up hit): after a beat
//     the elf lunges a step forward and a tight, bright line drives straight through the enemy's
//     centre, with a burst of light at the point, sparks and a small jolt; she settles back.
// The first hit plays the whole move; each hit lands on its own moment (LandAt).

using System.Collections;
using System.Collections.Generic;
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

    [Header("The swallow return")]
    [Tooltip("Seconds for the cut down (to the turn) and for the rise after it.")]
    [SerializeField] float down = 0.12f;
    [SerializeField] float up = 0.1f;
    [SerializeField] float width = 11f;
    [SerializeField] float glow = 9f;
    [SerializeField] float glint = 12f;
    [Range(0f, 1f)] [SerializeField] float trail = 0.75f;
    [SerializeField] float shine = 0.05f;
    [SerializeField] float fade = 0.16f;
    [Tooltip("The V's path from the enemy's middle, in fractions of its height (up is +): down through the enemy, a tight turn, straight back up.")]
    [SerializeField] Vector2[] path =
    {
        new(-0.60f, 0.60f), new(-0.32f, 0.30f), new(0.00f, -0.04f), new(0.13f, -0.32f), new(0.19f, -0.46f),
        new(0.23f, -0.52f), new(0.26f, -0.49f), new(0.25f, -0.38f), new(0.20f, -0.06f), new(0.17f, 0.32f), new(0.16f, 0.62f),
    };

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
    float _turnAt = -1f;

    // Where along the V (0 to 1) the turn is (its lowest point): the cut down is the part before it.
    float turnAt
    {
        get
        {
            if (_turnAt < 0f)
            {
                var v = SlashTrail.Through(path, 64);
                int low = 0;
                for (int i = 1; i < v.Count; i++) if (v[i].y < v[low].y) low = i;
                _turnAt = (float)low / (v.Count - 1);
            }
            return _turnAt;
        }
    }

    void OnValidate() => _turnAt = -1f;

    float Sweep => down + up;
    float ThrustStart => Sweep + beat;

    // The head's place along the V (0 to 1) over the sweep (0 to 1): the cut down eases in and out
    // into the turn; the rise snaps away from it.
    float Motion(float k)
    {
        float split = down / Sweep;
        if (k < split) { float x = k / split; return turnAt * x * x * (3f - 2f * x); }
        float y = (k - split) / (1f - split);
        return turnAt + (1f - turnAt) * (1f - (1f - y) * (1f - y));
    }

    // When the head reaches a point along the V (0 to 1), in seconds.
    float TimeAt(float along)
    {
        float lo = 0f, hi = 1f;
        for (int i = 0; i < 24; i++) { float mid = (lo + hi) / 2f; if (Motion(mid) < along) lo = mid; else hi = mid; }
        return lo * Sweep;
    }

    public override float LandAt(Combat.Event hit, int nth, float gap)
    {
        _count = nth == 0 ? 1 : Mathf.Max(_count, nth + 1);
        return nth == 0 ? TimeAt(turnAt * 0.62f)                  // the cut down, through the enemy
            : nth == 1 ? TimeAt(turnAt + (1f - turnAt) * 0.45f)   // the rise, through its right side
            : ThrustStart + thrustSweep * 0.6f + (nth - 2) * gap; // the thrust (and anything after)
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

        // The swallow return.
        var pts = new List<Vector2>();
        foreach (var p in path) pts.Add(middle + p * h);
        var v = SlashTrail.Through(pts, 64);
        var cut = _pool.Get("SwallowReturn");
        var look = new SlashTrail.Look
        {
            Width = width * size, Glow = glow * size, Glint = glint * size, Sweep = Sweep, Trail = trail, Shine = shine, Fade = fade, Alpha = 1f,
            Motion = Motion,
            // Widest where the blade is fastest, pinched through the turn.
            Depth = a => (0.45f + 0.55f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(a))) * (1f - 0.6f * Mathf.Exp(-Mathf.Pow((a - turnAt) / 0.05f, 2f))),
        };
        StartCoroutine(Release(cut, cut.Sweep(cut.ToLocal(space, v), look)));
        StartCoroutine(Later(TimeAt(turnAt * 0.62f), () => Sparks(space, PointAt(v, turnAt * 0.62f), Direction(v, turnAt * 0.62f), sparks, sparkReach * h)));
        StartCoroutine(Later(TimeAt(turnAt + (1f - turnAt) * 0.45f), () =>
            Sparks(space, PointAt(v, turnAt + (1f - turnAt) * 0.45f), Direction(v, turnAt + (1f - turnAt) * 0.45f), sparks, sparkReach * h)));

        // The thrust, if the card raised Fervor (_count is complete by the frame after the hits are scheduled).
        yield return null;
        if (_count < 3) yield break;
        while (Time.time - t0 < ThrustStart - lungeOut) yield return null;
        var elf = scene != null ? scene.Caster(CardView.Owner.Elf) : null;
        if (elf != null) StartCoroutine(Lunge(elf));
        while (Time.time - t0 < ThrustStart) yield return null;
        Vector2 a = middle + thrustFrom * h, b = middle + thrustTo * h;
        var thrust = _pool.Get("Thrust");
        var tlook = new SlashTrail.Look
        {
            Width = thrustWidth * size, Glow = glow * size, Glint = thrustGlint * size, Sweep = thrustSweep, Trail = 0.9f, Shine = 0.04f, Fade = 0.14f, Alpha = 1f,
            Ease = 1f, Depth = s => 0.5f + 0.5f * s, // it thickens toward the point
        };
        StartCoroutine(Release(thrust, thrust.Sweep(thrust.ToLocal(space, SlashTrail.Bend(a, (a + b) / 2f, b)), tlook)));
        StartCoroutine(Later(thrustSweep * 0.6f, () =>
        {
            Sparks(space, Vector2.Lerp(a, b, 0.72f), b - a, thrustSparks, thrustSparkReach * h);
            StartCoroutine(FieldFx.Shake(shake, thrustShake, 0.14f));
        }));
    }

    IEnumerator Lunge(RectTransform elf)
    {
        Vector2 home = elf.anchoredPosition;
        yield return WorldMap.Animate(lungeOut, x => 1f - (1f - x) * (1f - x), x => elf.anchoredPosition = home + new Vector2(lunge * x, 0f));
        yield return WorldMap.Animate(lungeBack, WorldMap.FadeEase, x => elf.anchoredPosition = home + new Vector2(lunge * (1f - x), 0f));
        elf.anchoredPosition = home;
    }

    static Vector2 PointAt(List<Vector2> p, float along)
    {
        float s = Mathf.Clamp01(along) * (p.Count - 1);
        int i = Mathf.Min(Mathf.FloorToInt(s), p.Count - 2);
        return Vector2.Lerp(p[i], p[i + 1], s - i);
    }

    static Vector2 Direction(List<Vector2> p, float along) => PointAt(p, along + 0.02f) - PointAt(p, along - 0.02f);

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
