// A sword hit (a HitEffect, id "sword": Slash's, and any sword attack that names no effect of
// its own): one clean diagonal cut, kesa-giri, from above the enemy's shoulder down through the
// body and out past the hip. A thin, nearly straight line of light: the tip bursts out, is at its
// fastest early, then is reined in, stopping hard just past the far side, throwing a few sparks
// where it crosses the body. No star at the tip: as it stops, a thin bright highlight runs down
// the whole line, end to end, like light catching the blade's edge; then it's gone.
// Further hits in a row come back the other way (down to the left), so no two lie on one line.
// The design is fixed in code; Size scales it all.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class SwordSlash : HitEffect
{
    [Tooltip("The trail (copied for each cut; hidden itself).")]
    [SerializeField] SlashTrail line;
    [Tooltip("Scales the whole effect: its path, widths and glints (1: as designed).")]
    [SerializeField] float size = 1.15f;

    // The cut, from the enemy's middle (fractions of its height; up is +): from, to and its bow.
    static readonly Vector2 From = new(-0.42f, 0.40f), To = new(0.40f, -0.38f);
    const float Bow = 0.03f;
    // Seconds: the sweep, the gleam and the fade; the tail's share; widths and glints in pixels.
    const float Sweep = 0.12f, Shine = 0.1f, Fade = 0.1f, Trail = 0.8f;
    const float Width = 10f, Glow = 10f;
    // Sparks where it crosses the body: how many, how far (a share of the height), how long.
    const int Sparks = 8;
    const float SparkReach = 0.45f, SparkTime = 0.24f;

    TrailPool _pool;
    bool _back;

    // It lands as the tip crosses the body.
    public override float Travel => Sweep * 0.4f;

    public override void Launch(Place at, Combat.Event hit)
    {
        _pool ??= new TrailPool(line);
        float side = _back ? -1f : 1f;
        _back = !_back;
        var space = (RectTransform)transform.parent;
        float h = at.Size * size;
        Vector2 middle = at.To - new Vector2(0f, 0.08f * at.Size);
        Vector2 a = middle + new Vector2(From.x * side, From.y) * h, b = middle + new Vector2(To.x * side, To.y) * h;
        var path = SlashTrail.Bend(a, (a + b) / 2f + Across(a, b) * Bow * h * side, b);
        var cut = _pool.Get("Cut");
        var look = new SlashTrail.Look { Width = Width * size, Glow = Glow * size, Glint = 0f, Sweep = Sweep, Trail = Trail, Shine = Shine, Fade = Fade, Alpha = 1f, Motion = Tip };
        StartCoroutine(Release(cut, cut.Sweep(cut.ToLocal(space, path), look)));
        StartCoroutine(Later(Travel, () => Spray(space, middle, path, Sparks, SparkReach * h)));
    }

    // The tip of a drawn blade: bursting out, fastest early, reined in at the end.
    static float Tip(float k)
    {
        float u = Mathf.Pow(k, 0.6f);
        return u * u * u * (u * (u * 6f - 15f) + 10f);
    }

    static Vector2 Across(Vector2 a, Vector2 b) => new Vector2(-(b - a).y, (b - a).x).normalized;

    // Sparks where the cut passes nearest the enemy's middle, thrown along its travel.
    void Spray(RectTransform space, Vector2 middle, List<Vector2> path, int count, float reach)
    {
        int best = 0;
        for (int i = 1; i < path.Count; i++)
            if ((path[i] - middle).sqrMagnitude < (path[best] - middle).sqrMagnitude) best = i;
        Vector2 dir = path[Mathf.Min(best + 1, path.Count - 1)] - path[Mathf.Max(best - 1, 0)];
        var s = _pool.Get("Sparks");
        var local = s.ToLocal(space, path[best]);
        StartCoroutine(Release(s, s.Sparks(local, s.ToLocal(space, path[best] + dir) - local, count, reach, SparkTime)));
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
