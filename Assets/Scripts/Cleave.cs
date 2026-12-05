// Cleave's hit (a HitEffect, id "cleave", named by its attack): the heavy overhead cut,
// shomen-uchi. One straight, near-vertical line of light comes down from above the enemy's head
// through its body, at full speed to the end, and stops hard just short of its feet, broader than
// a plain cut; it lands with a flash and a shake, gleams for an instant and is gone fast.
// The design is fixed in code; Size scales it all.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class Cleave : HitEffect
{
    [Tooltip("The trail (copied for each cut; hidden itself).")]
    [SerializeField] SlashTrail line;
    [Tooltip("The pale flash over the field (hidden; shared), and the parts that shake.")]
    [SerializeField] Graphic flash;
    [SerializeField] RectTransform[] shake;
    [Tooltip("Scales the whole effect: its path, widths and glints (1: as designed).")]
    [SerializeField] float size = 1.15f;

    // The cut: from above the head (Above, a fraction of the enemy's height, and Across to the
    // side) down to Down of its height from the head, leaning Lean to the left over its length.
    const float Above = 0.35f, Across = 0.02f, Down = 0.95f, Lean = 0.02f;
    // Seconds: the sweep (at full speed to the end: Ease), the gleam and the fade; the tail's share.
    const float Sweep = 0.09f, Ease = 0.3f, Shine = 0.08f, Fade = 0.1f, Trail = 0.9f;
    // Widths and glints in pixels.
    const float Width = 13f, Glow = 15f, Glint = 30f;
    // The landing: the flash and the shake.
    const float FlashPeak = 0.18f, FlashTime = 0.3f, ShakeAmount = 8f, ShakeTime = 0.22f;

    TrailPool _pool;

    // It lands as the blade passes through the body.
    public override float Travel => Sweep * 0.6f;

    public override void Launch(Place at, Combat.Event hit)
    {
        _pool ??= new TrailPool(line);
        var space = (RectTransform)transform.parent;
        float h = at.Size * size;
        Vector2 a = at.Head + new Vector2(Across * h, Above * h);
        Vector2 b = new(a.x - Lean * h, at.Head.y - Down * at.Size);
        var path = new List<Vector2>();
        for (int i = 0; i <= 24; i++) path.Add(Vector2.Lerp(a, b, i / 24f));
        var cut = _pool.Get("Cut");
        var look = new SlashTrail.Look { Width = Width * size, Glow = Glow * size, Glint = Glint * size, Sweep = Sweep, Trail = Trail, Shine = Shine, Fade = Fade, Alpha = 1f, Ease = Ease };
        StartCoroutine(Release(cut, cut.Sweep(cut.ToLocal(space, path), look)));
        StartCoroutine(Later(Travel, () =>
        {
            StartCoroutine(FieldFx.Flash(flash, FlashPeak, FlashTime));
            StartCoroutine(FieldFx.Shake(shake, ShakeAmount, ShakeTime));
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
