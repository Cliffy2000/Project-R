// Jab's hit (a HitEffect, id "jab", named by its attack): a thrust, tsuki, not a cut. One
// straight, level line of light drives in from the left at the enemy's chest and stops just
// inside its body; as the point lands, a tiny sharp pinpoint of light shows there, no flare,
// nothing else. Quick and light.
// The design is fixed in code; Size scales it all.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class SwordJab : HitEffect
{
    [Tooltip("The trail (copied for each thrust; hidden itself).")]
    [SerializeField] SlashTrail line;
    [Tooltip("Scales the whole effect: its path, widths and glints (1: as designed).")]
    [SerializeField] float size = 1.15f;

    // The thrust, from the enemy's middle (fractions of its height; up is +): from where, to where
    // the point stops (a little way inside the body).
    static readonly Vector2 From = new(-0.95f, 0.08f), To = new(-0.15f, 0.08f);
    // Seconds: the drive, the gleam and the fade; the tail's share; widths and glints in pixels.
    const float Sweep = 0.07f, Shine = 0.04f, Fade = 0.1f, Trail = 0.85f;
    const float Width = 8f, Glow = 9f;
    // The pinpoint at the point as it lands: its size and length (pixels) and how long it holds.
    const float PointSize = 6f, PointLength = 3f, PointHold = 0.16f;

    TrailPool _pool;

    // It lands as the point arrives.
    public override float Travel => Sweep * 0.85f;

    public override void Launch(Place at, Combat.Event hit)
    {
        _pool ??= new TrailPool(line);
        var space = (RectTransform)transform.parent;
        float h = at.Size * size;
        Vector2 middle = at.To - new Vector2(0f, 0.08f * at.Size);
        Vector2 a = middle + From * h, b = middle + To * h;
        var path = new List<Vector2>();
        for (int i = 0; i <= 24; i++) path.Add(Vector2.Lerp(a, b, i / 24f));
        var thrust = _pool.Get("Thrust");
        var look = new SlashTrail.Look
        {
            Width = Width * size, Glow = Glow * size, Glint = 0f, Sweep = Sweep, Trail = Trail, Shine = Shine, Fade = Fade,
            Alpha = 1f, Ease = 1f, Depth = k => 0.5f + 0.5f * k,
        };
        StartCoroutine(Release(thrust, thrust.Sweep(thrust.ToLocal(space, path), look)));
        StartCoroutine(Later(Travel, () =>
        {
            var g = _pool.Get("Point");
            var dot = new List<Vector2> { b - new Vector2(PointLength, 0f), b, b + new Vector2(PointLength, 0f) };
            StartCoroutine(Release(g, g.Line(g.ToLocal(space, dot), PointSize * size, 0f, PointHold)));
        }));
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
