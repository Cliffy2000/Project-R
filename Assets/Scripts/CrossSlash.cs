// Cross Slash's hits (a HitEffect, id "cross_slash", named by its attack): the two cuts of an X,
// each its own mark. The first comes down to the right; a beat later the second comes down to the
// left, a touch heavier, and as it lands a glint sparks where the two lines cross. Each cut is a
// thin, nearly straight line whose tip bursts out, is fastest early and is reined in at the end.
// Further hits (extra hits) keep alternating the two directions.
// The design is fixed in code; Size scales it all.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class CrossSlash : HitEffect
{
    [Tooltip("The trail (copied for each cut; hidden itself).")]
    [SerializeField] SlashTrail line;
    [Tooltip("Scales the whole effect: its paths, widths and glints (1: as designed).")]
    [SerializeField] float size = 1.15f;

    // The first cut, from the enemy's middle (fractions of its height; up is +); the second is its mirror.
    static readonly Vector2 From = new(-0.36f, 0.38f), To = new(0.34f, -0.34f);
    const float Bow = 0.03f;
    // Seconds: between the cuts' starts, each cut's sweep, gleam and fade; the tail's share.
    const float Beat = 0.17f, Sweep = 0.1f, Shine = 0.05f, Fade = 0.1f, Trail = 0.8f;
    // Widths and glints in pixels: the first cut, then the heavier second.
    const float Width = 9f, Glow = 9f, Glint = 18f;
    const float HeavyWidth = 11f, HeavyGlow = 11f, HeavyGlint = 22f;
    // The glint where the lines cross, and its sparks.
    const float CrossGlint = 24f, CrossRise = 0.03f, CrossFall = 0.18f, SparkReach = 0.4f, SparkTime = 0.24f;
    const int Sparks = 10;

    TrailPool _pool;
    float _gap; // BattleFx's gap between hit starts (each hit's Launch comes that much after the last)

    float LandOf(int nth) => nth * Beat + Sweep * 0.45f;

    public override float LandAt(Combat.Event hit, int nth, float gap)
    {
        _gap = gap;
        return LandOf(nth);
    }

    public override void Launch(Place at, Combat.Event hit, int nth)
    {
        _pool ??= new TrailPool(line);
        StartCoroutine(Cut(at, nth));
    }

    IEnumerator Cut(Place at, int nth)
    {
        yield return new WaitForSeconds(Mathf.Max(0f, nth * (Beat - _gap))); // on its own beat from the card's first cut
        var space = (RectTransform)transform.parent;
        float h = at.Size * size, side = nth % 2 == 0 ? 1f : -1f;
        bool heavy = nth % 2 == 1;
        Vector2 middle = at.To - new Vector2(0f, 0.08f * at.Size);
        Vector2 a = middle + new Vector2(From.x * side, From.y) * h, b = middle + new Vector2(To.x * side, To.y) * h;
        Vector2 across = new Vector2(-(b - a).y, (b - a).x).normalized;
        var path = SlashTrail.Bend(a, (a + b) / 2f + across * Bow * h * side, b);
        var cut = _pool.Get("Cut");
        var look = new SlashTrail.Look
        {
            Width = (heavy ? HeavyWidth : Width) * size, Glow = (heavy ? HeavyGlow : Glow) * size, Glint = (heavy ? HeavyGlint : Glint) * size,
            Sweep = Sweep, Trail = Trail, Shine = Shine, Fade = Fade, Alpha = 1f, Motion = Tip,
        };
        StartCoroutine(Release(cut, cut.Sweep(cut.ToLocal(space, path), look)));
        if (!heavy) yield break;
        // The second cut lands: a glint where the two lines cross, throwing sparks along its travel.
        yield return new WaitForSeconds(Sweep * 0.45f);
        Vector2 cross = middle + new Vector2(0f, (From.y + To.y) / 2f) * h;
        var g = _pool.Get("Cross");
        StartCoroutine(Release(g, g.Star(g.ToLocal(space, cross), CrossGlint * size, CrossRise, CrossFall)));
        var s = _pool.Get("Sparks");
        var local = s.ToLocal(space, cross);
        StartCoroutine(Release(s, s.Sparks(local, s.ToLocal(space, cross + (b - a)) - local, Sparks, SparkReach * h, SparkTime)));
    }

    // The tip of a drawn blade: bursting out, fastest early, reined in at the end.
    static float Tip(float k)
    {
        float u = Mathf.Pow(k, 0.6f);
        return u * u * u * (u * (u * 6f - 15f) + 10f);
    }

    IEnumerator Release(SlashTrail t, IEnumerator run)
    {
        yield return run;
        _pool.Release(t);
    }

    void OnDisable() => _pool?.ReleaseAll();
}
