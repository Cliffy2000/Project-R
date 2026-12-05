// Iai Slash's cast (a CastEffect, id "iai_slash"): the tip of a blade sweeping a flat arc
// around the enemy. Seen from above it would be a 60 degree arc; seen from the field's angle
// it comes in from the left along the far side, turns around past the enemy's middle and
// comes back lower along the near side, ending at the enemy's left. A thin cut line lingers
// along it, then fades. Iai Slash deals no damage, so nothing lands.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class IaiSlash : CastEffect
{
    [Tooltip("The trail (copied each time; hidden itself).")]
    [SerializeField] SlashTrail line;
    [Tooltip("Seconds for the blade's tip to go round.")]
    [SerializeField] float sweep = 0.26f;
    [Tooltip("Seconds for the trail to catch up and fade once it's round.")]
    [SerializeField] float linger = 0.12f;
    [Range(0f, 1f)] [SerializeField] float trail = 0.5f;
    [Tooltip("The core's width at its widest, in pixels.")]
    [SerializeField] float width = 3.5f;
    [Tooltip("The cut line left behind: its width and brightness, and seconds to fade.")]
    [SerializeField] float cutWidth = 1.5f;
    [SerializeField] float cutAlpha = 0.7f;
    [SerializeField] float cutTime = 0.45f;
    [Tooltip("The arc's path from the enemy's middle, in fractions of the enemy's height (up is +).")]
    [SerializeField] Vector2[] arc =
    {
        new(-0.63f, 0.08f), new(-0.30f, 0.07f), new(-0.09f, 0.04f), new(0.06f, -0.02f), new(0.15f, -0.08f),
        new(0.17f, -0.13f), new(0.14f, -0.19f), new(0.06f, -0.24f), new(-0.09f, -0.30f), new(-0.30f, -0.38f), new(-0.34f, -0.41f),
    };

    TrailPool _pool;

    public override float Length => sweep + Mathf.Max(linger, cutTime);

    public override void Play(RectTransform caster, Combat.Event play, HitEffect.Place at)
    {
        _pool ??= new TrailPool(line);
        // The enemy's middle: its target point sits at 42% down its body, the middle at 50%.
        Vector2 middle = at.To - new Vector2(0f, 0.08f * at.Size);
        var points = new List<Vector2>();
        foreach (var p in arc) points.Add(middle + p * at.Size);
        var space = (RectTransform)transform.parent;
        var tip = _pool.Get("Arc");
        var cut = _pool.Get("Cut");
        var path = SlashTrail.Through(points);
        StartCoroutine(Run(tip, cut, tip.ToLocal(space, path), cut.ToLocal(space, path)));
    }

    IEnumerator Run(SlashTrail tip, SlashTrail cut, List<Vector2> tipPath, List<Vector2> cutPath)
    {
        StartCoroutine(Release(tip, tip.Sweep(tipPath, width, sweep, trail, linger)));
        yield return new WaitForSeconds(sweep);
        yield return Release(cut, cut.Line(cutPath, cutWidth, cutTime, cutAlpha));
    }

    IEnumerator Release(SlashTrail t, IEnumerator run)
    {
        yield return run;
        _pool.Release(t);
    }

    void OnDisable() => _pool?.ReleaseAll();
}
