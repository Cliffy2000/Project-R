// Dragon Blade's cast (a CastEffect, id "dragon_blade"): the payoff, given time to land.
//   The dash: the elf darts forward, fading out (her figure only; the Fervor gauge stays).
//   The thrust: a bright streak drives rightward into the enemy, with a glint, a flash and a
//     jolt. It deals nothing.
//   The leap: a very faint streak rises from the enemy off the top of the field: she went up, unseen.
//   The gleam: high above the enemy, a star of light swells: the blade catching the light.
//   The cut: a broad crescent comes straight down through the enemy, with a strong flash and a
//     heavy shake, and hangs, gleaming.
//   The hits land once the cut is through (Lead), numbers popping one after another (the
//     attack's fx names SilentHit "dragon_blade", so the hits draw nothing of their own).
//   The return: she fades back in, sliding from the right into her place.
// Length covers all of it, so the next card waits.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class DragonBlade : CastEffect
{
    [Tooltip("The trail (copied for each streak; hidden itself).")]
    [SerializeField] SlashTrail line;
    [Tooltip("The pale flash over the field (hidden; shared), and the parts that shake.")]
    [SerializeField] Graphic flash;
    [SerializeField] RectTransform[] shake;
    [Tooltip("Children of the elf's figure that stay put and shown (by name).")]
    [SerializeField] string[] keep = { "FervorGauge" };

    [Tooltip("Scales the whole effect: its paths, widths and glints (1: as set).")]
    [SerializeField] float size = 1.15f;

    [Header("The dash (seconds from the start)")]
    [SerializeField] float dashTime = 0.3f;
    [Tooltip("How far forward she darts, in her own units.")]
    [SerializeField] float dashDistance = 80f;

    [Header("The thrust")]
    [SerializeField] float thrustAt = 0.4f;
    [SerializeField] float thrustSweep = 0.09f;
    [SerializeField] float thrustWidth = 14f;
    [Tooltip("From and to, from the enemy's target point, in fractions of its height.")]
    [SerializeField] Vector2 thrustFrom = new Vector2(-1f, 0.02f);
    [SerializeField] Vector2 thrustTo = new Vector2(0.4f, 0f);
    [SerializeField] float thrustFlash = 0.1f;
    [SerializeField] float thrustShake = 5f;

    [Header("The leap")]
    [SerializeField] float leapAt = 0.85f;
    [SerializeField] float leapSweep = 0.16f;
    [SerializeField] float leapWidth = 7f;
    [Range(0f, 1f)] [SerializeField] float leapAlpha = 0.22f;
    [Tooltip("From (the enemy's target point) and to (the top of its head), in fractions of its height.")]
    [SerializeField] Vector2 leapFrom = new Vector2(0.05f, 0f);
    [SerializeField] Vector2 leapTo = new Vector2(0.1f, 2f);

    [Header("The gleam")]
    [SerializeField] float gleamAt = 1.1f;
    [SerializeField] float gleamRise = 0.25f;
    [SerializeField] float gleamSize = 26f;
    [Tooltip("Where, from the top of the enemy's head, in fractions of its height.")]
    [SerializeField] Vector2 gleamAbove = new Vector2(0.14f, 0.95f);

    [Header("The cut")]
    [SerializeField] float cutAt = 1.45f;
    [SerializeField] float cutSweep = 0.14f;
    [SerializeField] float cutShine = 0.35f;
    [SerializeField] float cutFade = 0.4f;
    [SerializeField] float cutWidth = 38f;
    [SerializeField] float cutGlow = 30f;
    [SerializeField] float cutGlint = 34f;
    [Tooltip("From (the top of its head) and to (its target point), in fractions of its height, and how far it bows.")]
    [SerializeField] Vector2 cutFrom = new Vector2(0.14f, 0.95f);
    [SerializeField] Vector2 cutTo = new Vector2(-0.1f, -0.75f);
    [SerializeField] float cutBow = 0.1f;
    [SerializeField] float cutFlash = 0.32f;
    [SerializeField] float cutFlashTime = 0.45f;
    [SerializeField] float cutShakeAmount = 14f;
    [SerializeField] float cutShakeTime = 0.35f;
    [Tooltip("Seconds after the cut is through before the hits land.")]
    [SerializeField] float landDelay = 0.12f;

    [Header("The return")]
    [Tooltip("Seconds after the hits start landing before she comes back, and how long that takes.")]
    [SerializeField] float returnAfter = 0.55f;
    [SerializeField] float returnTime = 0.45f;
    [Tooltip("How far to the right of her place she appears, in her own units.")]
    [SerializeField] float returnFrom = 100f;

    TrailPool _pool;
    readonly List<(RectTransform part, Vector2 home, CanvasGroup group)> _parts = new();

    public override float Lead => cutAt + cutSweep + landDelay;
    public override float Length => Lead + returnAfter + returnTime;

    public override void Play(RectTransform caster, Combat.Event play, HitEffect.Place at)
    {
        _pool ??= new TrailPool(line);
        Restore();
        foreach (RectTransform part in caster)
        {
            if (System.Array.IndexOf(keep, part.name) >= 0) continue;
            if (!part.TryGetComponent<CanvasGroup>(out var group)) group = part.gameObject.AddComponent<CanvasGroup>();
            _parts.Add((part, part.anchoredPosition, group));
        }
        StartCoroutine(Run(at));
    }

    void Move(float offset, float alpha)
    {
        foreach (var (part, home, group) in _parts)
        {
            part.anchoredPosition = home + new Vector2(offset, 0f);
            group.alpha = alpha;
        }
    }

    IEnumerator Run(HitEffect.Place at)
    {
        var space = (RectTransform)transform.parent;
        float h = at.Size * size;
        float t0 = Time.time;
        IEnumerator Until(float time) { while (Time.time - t0 < time) yield return null; }

        // The dash.
        StartCoroutine(WorldMap.Animate(dashTime, x => x * x, x => Move(dashDistance * x, 1f - x)));

        // The thrust.
        yield return Until(thrustAt);
        Streak(space, SlashTrail.Bend(at.To + thrustFrom * h, at.To + (thrustFrom + thrustTo) / 2f * h, at.To + thrustTo * h),
            new SlashTrail.Look { Width = thrustWidth * size, Glow = 12f * size, Glint = 22f * size, Sweep = thrustSweep, Trail = 0.8f, Shine = 0.08f, Fade = 0.2f, Alpha = 1f, Ease = 1f });
        StartCoroutine(After(thrustSweep * 0.7f, () =>
        {
            StartCoroutine(FieldFx.Flash(flash, thrustFlash, 0.18f));
            StartCoroutine(FieldFx.Shake(shake, thrustShake, 0.15f));
        }));

        // The leap.
        yield return Until(leapAt);
        Streak(space, SlashTrail.Bend(at.To + leapFrom * h, (at.To + leapFrom * h + at.Head + leapTo * h) / 2f, at.Head + leapTo * h),
            new SlashTrail.Look { Width = leapWidth * size, Glow = 8f * size, Sweep = leapSweep, Trail = 1f, Shine = 0f, Fade = 0.2f, Alpha = leapAlpha, Ease = 1f });

        // The gleam.
        yield return Until(gleamAt);
        var gleam = _pool.Get("Gleam");
        StartCoroutine(Release(gleam, gleam.Star(gleam.ToLocal(space, at.Head + gleamAbove * h), gleamSize * size, gleamRise, cutAt - gleamAt - gleamRise + 0.1f)));

        // The cut.
        yield return Until(cutAt);
        Vector2 a = at.Head + cutFrom * h, b = at.To + cutTo * h;
        Streak(space, SlashTrail.Bend(a, (a + b) / 2f + new Vector2(cutBow * h, 0f), b),
            new SlashTrail.Look { Width = cutWidth * size, Glow = cutGlow * size, Glint = cutGlint * size, Sweep = cutSweep, Trail = 0.9f, Shine = cutShine, Fade = cutFade, Alpha = 1f, Ease = 0.6f });
        StartCoroutine(After(cutSweep * 0.6f, () =>
        {
            StartCoroutine(FieldFx.Flash(flash, cutFlash, cutFlashTime));
            StartCoroutine(FieldFx.Shake(shake, cutShakeAmount, cutShakeTime));
        }));

        // The hits land at Lead (BattleFx); then the return.
        yield return Until(Lead + returnAfter);
        yield return WorldMap.Animate(returnTime, x => 1f - (1f - x) * (1f - x), x => Move(returnFrom * (1f - x), x));
        Restore();
    }

    void Streak(RectTransform space, List<Vector2> path, SlashTrail.Look look)
    {
        var s = _pool.Get("Streak");
        StartCoroutine(Release(s, s.Sweep(s.ToLocal(space, path), look)));
    }

    IEnumerator After(float delay, System.Action action)
    {
        yield return new WaitForSeconds(delay);
        action();
    }

    IEnumerator Release(SlashTrail t, IEnumerator run)
    {
        yield return run;
        _pool.Release(t);
    }

    // Back in place and fully shown (also if the fight ends partway).
    void Restore()
    {
        foreach (var (part, home, group) in _parts)
        {
            if (part == null) continue;
            part.anchoredPosition = home;
            group.alpha = 1f;
        }
        _parts.Clear();
    }

    void OnDisable()
    {
        StopAllCoroutines();
        Restore();
        _pool?.ReleaseAll();
    }
}
