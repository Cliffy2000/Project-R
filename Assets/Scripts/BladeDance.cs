// Blade Dance's hits (a HitEffect, id "blade_dance", named by its attack): five short, clean
// cuts on a rhythm (quick, quick, quick, quick, a breath, heavy), each at its own angle:
//   1 down to the right; 2 rising to the right (crossing the first in an X); 3 a steep cut
//   down, leaning the other way; 4 a shallow cut back to the left; 5 the heavy one: a long flat
//   cut straight across, a little broader and brighter than the rest, with a few more sparks. No two cuts in a
//   row lie on the same line.
// Further hits (wind's extra hits) repeat the four quick cuts in turn before the heavy one
// would come. The cuts are short and nearly straight (a slight bow), so they read as quick
// blade work rather than arcs: drawn slow-fast-slow and widest at speed, with a short tail
// that clears quickly. Each hit lands as its cut passes through the enemy, throwing sparks.
// The card's first hit starts the whole combo; the hits after it just land on cue (LandAt).

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class BladeDance : HitEffect
{
    [Tooltip("The trail (copied for each cut; hidden itself).")]
    [SerializeField] SlashTrail line;
    [Tooltip("Scales the whole effect: its paths, widths and glints (1: as set).")]
    [SerializeField] float size = 1.15f;
    [Tooltip("The parts that shake for the heavy cut.")]
    [SerializeField] RectTransform[] shake;
    [Tooltip("The quick cuts' width at their fastest, glow and tip glint, in pixels.")]
    [SerializeField] float width = 8f;
    [SerializeField] float glow = 7f;
    [SerializeField] float glint = 9f;
    [Tooltip("The heavy cut's.")]
    [SerializeField] float heavyWidth = 14f;
    [SerializeField] float heavyGlow = 12f;
    [SerializeField] float heavyGlint = 18f;
    [SerializeField] float heavyShake = 6f;
    [SerializeField] float heavyShakeTime = 0.18f;
    [Tooltip("How long a cut's tail is (a share of the cut), how long the finished cut gleams and fades.")]
    [Range(0f, 1f)] [SerializeField] float trail = 0.6f;
    [SerializeField] float shine = 0.03f;
    [SerializeField] float fade = 0.12f;
    [Tooltip("Sparks at each pass: how many, how far they fly (a share of the enemy's height) and for how long; the heavy cut throws more.")]
    [SerializeField] int sparks = 8;
    [SerializeField] int heavySparks = 16;
    [SerializeField] float sparkReach = 0.45f;
    [SerializeField] float heavySparkReach = 0.7f;
    [SerializeField] float sparkTime = 0.26f;
    [Tooltip("Seconds between the cuts' starts, the breath before the heavy cut, and each cut's sweep (quick, heavy).")]
    [SerializeField] float beat = 0.115f;
    [SerializeField] float breath = 0.08f;
    [SerializeField] float sweep = 0.078f;
    [SerializeField] float heavySweep = 0.113f;
    [Tooltip("The whole combo's timing is stretched by this (above 1 slower).")]
    [SerializeField] float pace = 1.1f;

    // The quick cuts: from, to and how far the middle bows out (fractions of the enemy's height
    // from its middle, up is +); the heavy cut last.
    static readonly (Vector2 from, Vector2 to, float bow)[] Quick =
    {
        (new(-0.32f, 0.30f), new(0.30f, -0.24f), 0.07f),   // down to the right
        (new(-0.30f, -0.28f), new(0.32f, 0.26f), -0.07f),  // rising to the right, crossing it
        (new(-0.10f, 0.42f), new(0.12f, -0.38f), 0.05f),   // steep, down
        (new(0.40f, 0.18f), new(-0.38f, -0.10f), 0.06f),   // shallow, back to the left
    };
    static readonly (Vector2 from, Vector2 to, float bow) Heavy = (new(-0.44f, 0.02f), new(0.44f, -0.03f), -0.05f); // flat, straight across

    TrailPool _pool;
    int _count; // hits in the current play

    // The nth hit: is it the heavy cut, when it starts and when it lands (seconds after the first starts).
    bool IsHeavy(int nth) => nth == Quick.Length;
    float StartOf(int nth) => pace * (nth * beat + (nth >= Quick.Length ? breath : 0f));
    float LandOf(int nth) => StartOf(nth) + pace * (IsHeavy(nth) ? heavySweep : sweep) * 0.55f;

    public override float LandAt(Combat.Event hit, int nth, float gap)
    {
        _count = nth == 0 ? 1 : Mathf.Max(_count, nth + 1);
        return LandOf(nth);
    }

    public override void Launch(Place at, Combat.Event hit, int nth)
    {
        if (nth != 0) return; // the first hit plays the whole combo
        _pool ??= new TrailPool(line);
        StartCoroutine(Dance(at));
    }

    IEnumerator Dance(Place at)
    {
        var space = (RectTransform)transform.parent;
        float h = at.Size * size, t0 = Time.time;
        Vector2 middle = at.To - new Vector2(0f, 0.08f * at.Size); // the target point sits at 42% down the body, the middle at 50%
        // _count is complete within the frame the hits are scheduled; a cut past it isn't drawn.
        for (int i = 0; ; i++)
        {
            yield return null;
            if (i >= _count) yield break;
            while (Time.time - t0 < StartOf(i)) yield return null;
            bool heavy = IsHeavy(i);
            var (from, to, bow) = heavy ? Heavy : Quick[(i > Quick.Length ? i - 1 : i) % Quick.Length];
            Vector2 a = middle + from * h, b = middle + to * h;
            Vector2 across = new Vector2(-(b - a).y, (b - a).x).normalized;
            var path = SlashTrail.Bend(a, (a + b) / 2f + across * bow * h, b);
            var cut = _pool.Get("Cut");
            float s = pace * (heavy ? heavySweep : sweep);
            var look = new SlashTrail.Look
            {
                Width = (heavy ? heavyWidth : width) * size, Glow = (heavy ? heavyGlow : glow) * size, Glint = (heavy ? heavyGlint : glint) * size,
                Sweep = s, Trail = trail, Shine = shine * pace, Fade = fade * pace, Alpha = 1f,
                Motion = k => k * k * (3f - 2f * k), Depth = along => 0.4f + 0.6f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(along)),
            };
            StartCoroutine(Release(cut, cut.Sweep(cut.ToLocal(space, path), look)));
            StartCoroutine(Later(s * 0.55f, () =>
            {
                Sparks(space, middle, h, path, heavy ? heavySparks : sparks, (heavy ? heavySparkReach : sparkReach) * h);
                if (heavy) StartCoroutine(FieldFx.Shake(shake, heavyShake, heavyShakeTime));
            }));
        }
    }

    // Sparks where the cut passes nearest the enemy's middle, thrown along its travel.
    void Sparks(RectTransform space, Vector2 middle, float h, List<Vector2> path, int count, float reach)
    {
        int best = 0;
        for (int i = 1; i < path.Count; i++)
            if ((path[i] - middle).sqrMagnitude < (path[best] - middle).sqrMagnitude) best = i;
        Vector2 dir = path[Mathf.Min(best + 1, path.Count - 1)] - path[Mathf.Max(best - 1, 0)];
        var s = _pool.Get("Sparks");
        var local = s.ToLocal(space, path[best]);
        var localDir = s.ToLocal(space, path[best] + dir) - local;
        StartCoroutine(Release(s, s.Sparks(local, localDir, count, reach, sparkTime)));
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
