// Dragon Blade's cast (a CastEffect, id "dragon_blade"), in steps:
//   the elf dashes a little forward, fading out;
//   a thrust streaks rightward into the enemy (it deals nothing);
//   a very faint streak rises from the enemy and off the top: she leapt up, unseen;
//   a tall slash comes straight down through the enemy;
//   the card's hits land once that slash is through (Lead), their numbers popping one after another
//   (its attack's fx names SilentHit "dragon_blade", so the hits draw nothing of their own);
//   and the elf fades back in, sliding from the right into her place.
// Length covers all of it, so the next card waits.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class DragonBlade : CastEffect
{
    [Tooltip("The trail (copied for each streak; hidden itself).")]
    [SerializeField] SlashTrail line;

    [Header("Dash out")]
    [SerializeField] float dashTime = 0.16f;
    [Tooltip("How far forward she dashes, in her own parent's units.")]
    [SerializeField] float dashDistance = 70f;

    [Header("Thrust (seconds from the start)")]
    [SerializeField] float thrustAt = 0.2f;
    [SerializeField] float thrustSweep = 0.07f;
    [SerializeField] float thrustLinger = 0.16f;
    [SerializeField] float thrustWidth = 3.5f;
    [Tooltip("From and to, from the enemy's target point, in fractions of its height.")]
    [SerializeField] Vector2 thrustFrom = new Vector2(-0.9f, 0f);
    [SerializeField] Vector2 thrustTo = new Vector2(0.35f, 0.02f);

    [Header("Unseen leap")]
    [SerializeField] float leapAt = 0.42f;
    [SerializeField] float leapSweep = 0.12f;
    [SerializeField] float leapLinger = 0.15f;
    [SerializeField] float leapWidth = 2f;
    [Range(0f, 1f)] [SerializeField] float leapAlpha = 0.22f;
    [Tooltip("From (the enemy's target point) and to (the top of its head), in fractions of its height.")]
    [SerializeField] Vector2 leapFrom = new Vector2(0.05f, 0f);
    [SerializeField] Vector2 leapTo = new Vector2(0.1f, 1.6f);

    [Header("Downward slash")]
    [SerializeField] float slashAt = 0.62f;
    [SerializeField] float slashSweep = 0.12f;
    [SerializeField] float slashLinger = 0.25f;
    [SerializeField] float slashWidth = 6f;
    [Tooltip("From (the top of its head) and to (its target point), in fractions of its height, and how far it bows.")]
    [SerializeField] Vector2 slashFrom = new Vector2(0.12f, 0.9f);
    [SerializeField] Vector2 slashTo = new Vector2(-0.08f, -0.7f);
    [SerializeField] float slashBow = 0.06f;
    [Tooltip("Seconds after the slash is through before the hits land.")]
    [SerializeField] float landDelay = 0.05f;

    [Header("Return")]
    [Tooltip("Seconds after the hits start landing before she comes back, and how long that takes.")]
    [SerializeField] float returnAfter = 0.3f;
    [SerializeField] float returnTime = 0.3f;
    [Tooltip("How far to the right of her place she appears, in her own parent's units.")]
    [SerializeField] float returnFrom = 90f;

    TrailPool _pool;
    RectTransform _caster;
    CanvasGroup _group;
    Vector2 _home;

    public override float Lead => slashAt + slashSweep + landDelay;
    public override float Length => Lead + returnAfter + returnTime;

    public override void Play(RectTransform caster, Combat.Event play, HitEffect.Place at)
    {
        _pool ??= new TrailPool(line);
        Restore();
        _caster = caster;
        _group = caster.GetComponent<CanvasGroup>() ?? caster.gameObject.AddComponent<CanvasGroup>();
        _home = caster.anchoredPosition;
        StartCoroutine(Run(at));
    }

    IEnumerator Run(HitEffect.Place at)
    {
        var space = (RectTransform)transform.parent;
        float h = at.Size;
        float t0 = Time.time;
        IEnumerator Until(float time) { while (Time.time - t0 < time) yield return null; }

        // Dash forward, fading out.
        StartCoroutine(WorldMap.Animate(dashTime, x => 1f - (1f - x) * (1f - x), x =>
        {
            _caster.anchoredPosition = _home + new Vector2(dashDistance * x, 0f);
            _group.alpha = 1f - x;
        }));

        // The thrust.
        yield return Until(thrustAt);
        Streak(space, new[] { at.To + thrustFrom * h, at.To + thrustTo * h }, thrustWidth, thrustSweep, 0.7f, thrustLinger, 1f);

        // The unseen leap.
        yield return Until(leapAt);
        Streak(space, new[] { at.To + leapFrom * h, at.Head + leapTo * h }, leapWidth, leapSweep, 1f, leapLinger, leapAlpha);

        // The downward slash.
        yield return Until(slashAt);
        Vector2 a = at.Head + slashFrom * h, b = at.To + slashTo * h;
        Vector2 control = (a + b) / 2f + new Vector2(slashBow * h, 0f);
        Streak(space, SlashTrail.Bend(a, control, b), slashWidth, slashSweep, 0.6f, slashLinger, 1f);

        // The hits land at Lead (BattleFx); then she comes back from the right.
        yield return Until(Lead + returnAfter);
        _caster.anchoredPosition = _home + new Vector2(returnFrom, 0f);
        yield return WorldMap.Animate(returnTime, x => 1f - (1f - x) * (1f - x), x =>
        {
            _caster.anchoredPosition = _home + new Vector2(returnFrom * (1f - x), 0f);
            _group.alpha = x;
        });
        Restore();
    }

    void Streak(RectTransform space, IList<Vector2> points, float width, float sweep, float trail, float linger, float alpha)
    {
        var path = points.Count == 2 ? SlashTrail.Bend(points[0], (points[0] + points[1]) / 2f, points[1]) : new List<Vector2>(points);
        var s = _pool.Get("Streak");
        StartCoroutine(Release(s, s.Sweep(s.ToLocal(space, path), width, sweep, trail, linger, alpha)));
    }

    IEnumerator Release(SlashTrail t, IEnumerator run)
    {
        yield return run;
        _pool.Release(t);
    }

    // Back in place and fully shown (also if the fight ends partway).
    void Restore()
    {
        if (_caster == null) return;
        _caster.anchoredPosition = _home;
        if (_group != null) _group.alpha = 1f;
        _caster = null;
    }

    void OnDisable()
    {
        StopAllCoroutines();
        Restore();
        _pool?.ReleaseAll();
    }
}
