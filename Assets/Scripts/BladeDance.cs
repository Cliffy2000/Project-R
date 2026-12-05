// Blade Dance's hits (a HitEffect, id "blade_dance", named by its attack): a choreographed
// combo, one distinct stroke per hit, on a rhythm (quick, quick, a breath, heavy, quick, cross):
//   1 a rising cut, low left to high right, ending in a flick;
//   2 a flat cut back, right to left at the waist, seen in perspective (full in the middle, thin at the ends);
//   3 a heavy cut down from high right, its follow-through hooking at the bottom;
//   4 a short rising cut back, low right to high left;
//   5 the finisher: two quick strokes crossing in an X; the hit lands as they cross.
// Further hits (wind's extra hits) take mirrored strokes in turn. Every stroke is drawn as a
// blade moves: slow through its hook, fastest (and widest) through the middle, slowing into
// its follow-through. Each hit lands as its stroke passes through the enemy, throwing sparks.
// The card's first hit starts the whole combo; the hits after it just land on cue (LandAt).

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class BladeDance : HitEffect
{
    [Tooltip("The trail (copied for each stroke; hidden itself).")]
    [SerializeField] SlashTrail line;
    [Tooltip("The strokes' width at their fastest, the glow beyond and the tip's glint, in pixels.")]
    [SerializeField] float glow = 12f;
    [SerializeField] float glint = 14f;
    [SerializeField] float shine = 0.04f;
    [SerializeField] float fade = 0.18f;
    [Range(0f, 1f)] [SerializeField] float trail = 0.85f;
    [Tooltip("Sparks at each pass: how many, how far they fly (a share of the enemy's height) and for how long.")]
    [SerializeField] int sparks = 9;
    [SerializeField] float sparkReach = 0.5f;
    [SerializeField] float sparkTime = 0.28f;
    [Tooltip("Seconds between the extra strokes after the fifth.")]
    [SerializeField] float extraBeat = 0.17f;
    [Tooltip("The whole combo's timing is stretched by this (1: as written below; above 1 slower).")]
    [SerializeField] float pace = 1.1f;

    // A stroke: its path (fractions of the enemy's height from its middle, up is +), when it
    // starts and how long it takes, when its hit lands, its width, and its width along it.
    sealed class Stroke
    {
        public Vector2[] Points;  // through these
        public float Start, Sweep, Land, Width;
        public System.Func<float, float> Shape;
        public Stroke Partner;    // drawn with this one (the cross)
    }

    static float Speed(float along) => 0.4f + 0.6f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(along));
    static float Smooth(float k) => k * k * (3f - 2f * k);

    static readonly Vector2[] Rising = { new(-0.62f, -0.40f), new(-0.44f, -0.40f), new(-0.30f, -0.30f), new(0.05f, 0.02f), new(0.38f, 0.34f), new(0.52f, 0.50f), new(0.55f, 0.60f) };
    static readonly Vector2[] Flat = { new(0.72f, 0.06f), new(0.55f, -0.02f), new(0.20f, -0.09f), new(-0.20f, -0.09f), new(-0.52f, -0.03f), new(-0.66f, 0.04f), new(-0.68f, 0.10f) };
    static readonly Vector2[] Heavy = { new(0.48f, 0.66f), new(0.36f, 0.50f), new(0.15f, 0.15f), new(-0.12f, -0.28f), new(-0.28f, -0.50f), new(-0.30f, -0.62f), new(-0.20f, -0.70f) };
    static readonly Vector2[] CrossA = { new(-0.42f, 0.45f), new(-0.30f, 0.33f), new(0f, 0.02f), new(0.30f, -0.30f), new(0.40f, -0.42f) };

    static Vector2[] Mirror(Vector2[] p, float scale = 1f) { var m = new Vector2[p.Length]; for (int i = 0; i < p.Length; i++) m[i] = new Vector2(-p[i].x, p[i].y) * scale; return m; }

    static readonly Stroke[] Combo =
    {
        new Stroke { Points = Rising, Start = 0f, Sweep = 0.13f, Land = 0.08f, Width = 18f, Shape = Speed },
        new Stroke { Points = Flat, Start = 0.15f, Sweep = 0.14f, Land = 0.23f, Width = 17f, Shape = a => Speed(a) * (0.65f + 0.6f * Mathf.Sin(Mathf.PI * a)) },
        new Stroke { Points = Heavy, Start = 0.40f, Sweep = 0.16f, Land = 0.49f, Width = 26f, Shape = Speed },
        new Stroke { Points = Mirror(Rising, 0.85f), Start = 0.62f, Sweep = 0.13f, Land = 0.70f, Width = 17f, Shape = Speed },
        new Stroke { Points = CrossA, Start = 0.90f, Sweep = 0.08f, Land = 0.99f, Width = 20f, Shape = Speed,
            Partner = new Stroke { Points = Mirror(CrossA), Start = 0.95f, Sweep = 0.08f, Width = 20f, Shape = Speed } },
    };
    static readonly Stroke[] Extras =
    {
        new Stroke { Points = Mirror(Heavy), Sweep = 0.15f, Width = 24f, Shape = Speed },
        new Stroke { Points = Mirror(Flat), Sweep = 0.14f, Width = 17f, Shape = a => Speed(a) * (0.65f + 0.6f * Mathf.Sin(Mathf.PI * a)) },
        new Stroke { Points = Rising, Sweep = 0.13f, Width = 18f, Shape = Speed },
    };

    TrailPool _pool;
    int _count; // hits in the current play

    // The nth hit's stroke, its times stretched by pace.
    Stroke StrokeFor(int nth)
    {
        Stroke s;
        if (nth < Combo.Length) s = Combo[nth];
        else
        {
            var e = Extras[(nth - Combo.Length) % Extras.Length];
            float start = Combo[^1].Land + 0.09f + (nth - Combo.Length) * extraBeat;
            s = new Stroke { Points = e.Points, Sweep = e.Sweep, Width = e.Width, Shape = e.Shape, Start = start, Land = start + e.Sweep * 0.55f };
        }
        return Paced(s);
    }

    Stroke Paced(Stroke s) => s == null ? null : new Stroke
    {
        Points = s.Points, Width = s.Width, Shape = s.Shape,
        Start = s.Start * pace, Sweep = s.Sweep * pace, Land = s.Land * pace, Partner = Paced(s.Partner),
    };

    public override float LandAt(Combat.Event hit, int nth, float gap)
    {
        _count = nth == 0 ? 1 : Mathf.Max(_count, nth + 1);
        return StrokeFor(nth).Land;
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
        float h = at.Size, t0 = Time.time;
        Vector2 middle = at.To - new Vector2(0f, 0.08f * h); // the target point sits at 42% down the body, the middle at 50%
        // _count is complete within the frame the hits are scheduled; a stroke past it isn't drawn.
        for (int i = 0; ; i++)
        {
            yield return null;
            if (i >= _count) yield break;
            var s = StrokeFor(i);
            while (Time.time - t0 < s.Start) yield return null;
            var path = Draw(space, middle, h, s);
            if (s.Partner != null) StartCoroutine(Later(s.Partner.Start - s.Start, () => Draw(space, middle, h, s.Partner)));
            StartCoroutine(Later(s.Land - s.Start, () => Sparks(space, middle, h, path)));
        }
    }

    // Draws a stroke; returns its path (in the effect's parent's space).
    List<Vector2> Draw(RectTransform space, Vector2 middle, float h, Stroke s)
    {
        var pts = new List<Vector2>();
        foreach (var p in s.Points) pts.Add(middle + p * h);
        var path = SlashTrail.Through(pts);
        System.Func<float, float> shape = s.Shape;
        var trailObj = _pool.Get("Stroke");
        var look = new SlashTrail.Look
        {
            Width = s.Width, Glow = glow, Glint = glint, Sweep = s.Sweep, Trail = trail, Shine = shine * pace, Fade = fade * pace, Alpha = 1f,
            Motion = Smooth, Depth = shape,
        };
        StartCoroutine(Release(trailObj, trailObj.Sweep(trailObj.ToLocal(space, path), look)));
        return path;
    }

    // Sparks where the stroke passes nearest the enemy's middle, thrown along its travel.
    void Sparks(RectTransform space, Vector2 middle, float h, List<Vector2> path)
    {
        int best = 0;
        for (int i = 1; i < path.Count; i++)
            if ((path[i] - middle).sqrMagnitude < (path[best] - middle).sqrMagnitude) best = i;
        Vector2 dir = path[Mathf.Min(best + 1, path.Count - 1)] - path[Mathf.Max(best - 1, 0)];
        var s = _pool.Get("Sparks");
        var local = s.ToLocal(space, path[best]);
        var localDir = s.ToLocal(space, path[best] + dir) - local;
        StartCoroutine(Release(s, s.Sparks(local, localDir, sparks, sparkReach * h, sparkTime)));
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
