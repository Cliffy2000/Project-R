// A sword hit (a HitEffect, id "sword"): one clean longsword stroke across the enemy, a
// crescent of polished light with a glint at its tip, landing as it crosses. Hits in a row
// alternate direction (down to the right, then down to the left). The trails are copies of a
// hidden SlashTrail, kept and reused.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class SwordSlash : HitEffect
{
    [Tooltip("The trail (copied for each hit; hidden itself).")]
    [SerializeField] SlashTrail line;
    [Tooltip("Seconds from the stroke starting until the hit lands.")]
    [SerializeField] float travel = 0.07f;
    [SerializeField] float sweep = 0.13f;
    [SerializeField] float shine = 0.08f;
    [SerializeField] float fade = 0.16f;
    [Range(0f, 1f)] [SerializeField] float trail = 0.75f;
    [Tooltip("Scales the whole effect: its paths, widths and glints (1: as set).")]
    [SerializeField] float size = 1.15f;
    [Tooltip("The crescent's width at its widest, the glow beyond it and the tip's glint, in pixels.")]
    [SerializeField] float width = 16f;
    [SerializeField] float glow = 12f;
    [SerializeField] float glint = 16f;
    [Tooltip("Where the stroke starts and ends from the enemy's middle (down to the right; mirrored every other hit), and how far it bows out, as fractions of the enemy's height.")]
    [SerializeField] Vector2 start = new Vector2(-0.5f, 0.42f);
    [SerializeField] Vector2 end = new Vector2(0.5f, -0.36f);
    [SerializeField] float bow = 0.16f;
    [Tooltip("Degrees each stroke may turn at random.")]
    [SerializeField] float tilt = 8f;

    TrailPool _pool;
    bool _mirror;

    public override float Travel => travel;

    public override void Launch(Place at, Combat.Event hit)
    {
        _pool ??= new TrailPool(line);
        float side = _mirror ? -1f : 1f;
        _mirror = !_mirror;
        var turn = Quaternion.Euler(0f, 0f, Random.Range(-tilt, tilt));
        Vector2 P(Vector2 v) => at.To + (Vector2)(turn * new Vector3(v.x * side, v.y)) * at.Size * size;
        Vector2 mid = (start + end) / 2f;
        Vector2 across = new Vector2(-(end - start).y, (end - start).x).normalized;
        var slash = _pool.Get("Slash");
        var path = slash.ToLocal((RectTransform)transform.parent, SlashTrail.Bend(P(start), P(mid + across * bow * 2f), P(end)));
        var look = new SlashTrail.Look { Width = width * size, Glow = glow * size, Glint = glint * size, Sweep = sweep, Trail = trail, Shine = shine, Fade = fade, Alpha = 1f, Ease = 1f };
        StartCoroutine(Run(slash, path, look));
    }

    IEnumerator Run(SlashTrail slash, List<Vector2> path, SlashTrail.Look look)
    {
        yield return slash.Sweep(path, look);
        _pool.Release(slash);
    }

    void OnDisable() => _pool?.ReleaseAll();
}
