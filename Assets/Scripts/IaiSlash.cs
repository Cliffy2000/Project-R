// Iai Slash's cast (a CastEffect, id "iai_slash"): one drawn cut, in the flow of an iai.
//   The draw: a glint flashes where the blade leaves the scabbard, far to the enemy's left.
//   The cut: the blade's tip sweeps a flat arc round the enemy in one unbroken motion, fast and
//     slowing as it wraps: in along the far side, round past the enemy's right, back along the
//     near side to its left (a flat ellipse seen from slightly above). The whole arc hangs in the
//     air as one ribbon, thin on the far side and full on the near side.
//   The stillness (zanshin): the arc holds while a gleam glides along it, then fades.
//   The cut registers: a beat later a bright line splits across the enemy, with a pale flash and
//     a jolt. Iai Slash deals no damage, so nothing lands.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class IaiSlash : CastEffect
{
    [Tooltip("The trail (copied each time; hidden itself).")]
    [SerializeField] SlashTrail line;
    [Tooltip("The pale flash over the field (hidden; shared), and the parts that shake.")]
    [SerializeField] Graphic flash;
    [SerializeField] RectTransform[] shake;

    [Tooltip("Scales the whole effect: its paths, widths and glints (1: as set).")]
    [SerializeField] float size = 1.15f;

    [Header("The draw")]
    [SerializeField] float drawTime = 0.1f;
    [SerializeField] float drawGlint = 22f;

    [Header("The cut")]
    [SerializeField] float sweep = 0.22f;
    [SerializeField] float stillness = 0.3f;
    [SerializeField] float fade = 0.3f;
    [SerializeField] float width = 22f;
    [SerializeField] float glow = 16f;
    [SerializeField] float glint = 20f;
    [Tooltip("How much thinner the far side is and fuller the near side (0: even).")]
    [Range(0f, 0.9f)] [SerializeField] float depth = 0.45f;
    [Tooltip("The arc: its centre from the enemy's middle and its half-width and half-height, as fractions of the enemy's height; where it starts and ends, in degrees round it (90 is the far side, -90 the near side).")]
    [SerializeField] Vector2 centre = new Vector2(-0.42f, -0.06f);
    [SerializeField] Vector2 radius = new Vector2(0.74f, 0.21f);
    [SerializeField] float fromAngle = 176f;
    [SerializeField] float toAngle = -124f;
    [Tooltip("How much of the arc hangs in the air behind the tip.")]
    [Range(0f, 1f)] [SerializeField] float trail = 0.8f;

    [Header("The cut registers")]
    [SerializeField] float splitAfter = 0.12f;
    [SerializeField] float splitWidth = 5f;
    [SerializeField] float splitGrow = 0.06f;
    [SerializeField] float splitFade = 0.4f;
    [Tooltip("The split's half-length across the enemy and its tilt in degrees.")]
    [SerializeField] float splitLength = 0.5f;
    [SerializeField] float splitTilt = -6f;
    [SerializeField] float flashAlpha = 0.16f;
    [SerializeField] float flashTime = 0.25f;
    [SerializeField] float shakeAmount = 6f;
    [SerializeField] float shakeTime = 0.2f;

    TrailPool _pool;

    public override float Length => drawTime + sweep + Mathf.Max(stillness + fade, splitAfter + splitGrow + splitFade);

    public override void Play(RectTransform caster, Combat.Event play, HitEffect.Place at)
    {
        _pool ??= new TrailPool(line);
        StartCoroutine(Run(at));
    }

    IEnumerator Run(HitEffect.Place at)
    {
        var space = (RectTransform)transform.parent;
        float h = at.Size * size;
        Vector2 middle = at.To - new Vector2(0f, 0.08f * at.Size); // the target point sits at 42% down the body, the middle at 50%
        Vector2 c = middle + centre * h;
        Vector2 Arc(float deg) => c + new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad) * radius.x, Mathf.Sin(deg * Mathf.Deg2Rad) * radius.y) * h;

        // The draw.
        var star = _pool.Get("Draw");
        StartCoroutine(Release(star, star.Star(star.ToLocal(space, Arc(fromAngle)), drawGlint * size, drawTime * 0.4f, drawTime * 1.6f)));
        yield return new WaitForSeconds(drawTime);

        // The cut, and the stillness after it.
        var cut = _pool.Get("Cut");
        var path = cut.ToLocal(space, SlashTrail.Curve(Arc, fromAngle, toAngle));
        var look = new SlashTrail.Look
        {
            Width = width * size, Glow = glow * size, Glint = glint * size, Sweep = sweep, Trail = trail, Shine = stillness, Fade = fade, Alpha = 1f, Ease = 0.7f,
            Depth = along => 1f - depth * Mathf.Sin(Mathf.Lerp(fromAngle, toAngle, along) * Mathf.Deg2Rad),
        };
        StartCoroutine(Release(cut, cut.Sweep(path, look)));
        yield return new WaitForSeconds(sweep + splitAfter);

        // The cut registers.
        var split = _pool.Get("Split");
        var turn = Quaternion.Euler(0f, 0f, splitTilt);
        Vector2 a = middle + (Vector2)(turn * new Vector3(-splitLength, 0f)) * h, b = middle + (Vector2)(turn * new Vector3(splitLength, 0f)) * h;
        StartCoroutine(Release(split, split.Line(split.ToLocal(space, SlashTrail.Bend(a, (a + b) / 2f, b)), splitWidth * size, splitGrow, splitFade)));
        StartCoroutine(FieldFx.Flash(flash, flashAlpha, flashTime));
        StartCoroutine(FieldFx.Shake(shake, shakeAmount, shakeTime));
    }

    IEnumerator Release(SlashTrail t, IEnumerator run)
    {
        yield return run;
        _pool.Release(t);
    }

    void OnDisable() => _pool?.ReleaseAll();
}
