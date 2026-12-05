// Afterimage's hits (a HitEffect, id "afterimage", named by its attack): a cut and its ghost.
// The first hit is a fast level cut across the enemy's chest, left to right: a thin, nearly
// straight line whose tip bursts out, is fastest early and is reined in at the end, steel lit
// a cool blue with a small cool glint at its tip. The second is its afterimage, a beat later: a
// paler, see-through copy cutting back right to left a little lower, its light only at the edge,
// fading toward the handle side, with no glint or gleam at all: an empty echo of the stroke.
// Further hits (extra hits, or the card played again at red) repeat the pair.
// The design is fixed in code; Size scales it all.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class Afterimage : HitEffect
{
    [Tooltip("The trail (copied for each cut; hidden itself).")]
    [SerializeField] SlashTrail line;
    [Tooltip("Scales the whole effect: its paths, widths and glints (1: as designed).")]
    [SerializeField] float size = 1.15f;

    // The cut, from the enemy's middle (fractions of its height; up is +), and its ghost.
    static readonly Vector2 From = new(-0.5f, 0.12f), To = new(0.48f, 0.07f);
    static readonly Vector2 GhostFrom = new(0.5f, 0.0f), GhostTo = new(-0.48f, -0.06f);
    const float Bow = 0.03f;
    // Seconds: between the two starts, each sweep, gleam and fade; the tail's share.
    const float Beat = 0.2f, Sweep = 0.11f, Shine = 0.05f, Fade = 0.1f, Trail = 0.8f;
    const float Width = 9f, Glow = 9f, Glint = 18f;
    // The ghost: its strength, its width (a share of the cut's), how soft it is toward the handle
    // side, and how much slower and longer it trails.
    const float GhostAlpha = 0.55f, GhostWidth = 1.6f, GhostSoft = 1.2f, GhostSweep = 0.13f, GhostTrail = 1f, GhostFade = 0.2f;
    // The cut's cool light: its edge and glow.
    static readonly Color CoolEdge = new(0.86f, 0.94f, 1f), CoolGlow = new(0.42f, 0.68f, 1f, 0.6f);

    TrailPool _pool;
    float _gap; // BattleFx's gap between hit starts (each hit's Launch comes that much after the last)

    float LandOf(int nth) => nth * Beat + (nth % 2 == 0 ? Sweep : GhostSweep) * 0.45f;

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
        float h = at.Size * size;
        bool ghost = nth % 2 == 1;
        Vector2 middle = at.To - new Vector2(0f, 0.08f * at.Size);
        Vector2 a = middle + (ghost ? GhostFrom : From) * h, b = middle + (ghost ? GhostTo : To) * h;
        Vector2 across = new Vector2(-(b - a).y, (b - a).x).normalized;
        var path = SlashTrail.Bend(a, (a + b) / 2f + across * Bow * h, b);
        var cut = _pool.Get(ghost ? "Ghost" : "Cut");
        cut.edgeColor = ghost ? line.edgeColor : CoolEdge;
        cut.glowColor = ghost ? line.glowColor : CoolGlow;
        var look = ghost
            ? new SlashTrail.Look
            {
                Width = Width * GhostWidth * size, Glow = Glow * size, Glint = 0f, Sweep = GhostSweep, Trail = GhostTrail, Shine = 0f, Fade = GhostFade,
                Alpha = GhostAlpha, Motion = Tip, Soft = GhostSoft,
            }
            : new SlashTrail.Look { Width = Width * size, Glow = Glow * size, Glint = Glint * size, Sweep = Sweep, Trail = Trail, Shine = Shine, Fade = Fade, Alpha = 1f, Motion = Tip };
        StartCoroutine(Release(cut, cut.Sweep(cut.ToLocal(space, path), look)));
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
