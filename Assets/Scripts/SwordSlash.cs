// A sword hit (a HitEffect, id "sword"): a quick bright arc of a blade's trail cutting
// diagonally across the enemy, landing as it crosses. Each hit is its own slash, and hits in a
// row alternate direction (down to the right, then down to the left), so Blade Dance reads as a
// flurry. The trails are copies of a hidden SlashTrail, kept and reused.

using System.Collections;
using UnityEngine;

public sealed class SwordSlash : HitEffect
{
    [Tooltip("The trail (copied for each hit; hidden itself).")]
    [SerializeField] SlashTrail line;
    [Tooltip("Seconds from the slash starting until the hit lands.")]
    [SerializeField] float travel = 0.06f;
    [Tooltip("Seconds for the blade's tip to cross.")]
    [SerializeField] float sweep = 0.11f;
    [Tooltip("Seconds for the trail to catch up and fade once it has crossed.")]
    [SerializeField] float linger = 0.14f;
    [Tooltip("How long the trail is, as a share of the slash.")]
    [Range(0f, 1f)] [SerializeField] float trail = 0.6f;
    [Tooltip("The core's width at its widest, in pixels.")]
    [SerializeField] float width = 5f;
    [Tooltip("Where the slash starts and ends from the enemy's middle (down to the right; mirrored every other hit), and how far it bows out, as fractions of the enemy's height.")]
    [SerializeField] Vector2 start = new Vector2(-0.42f, 0.36f);
    [SerializeField] Vector2 end = new Vector2(0.42f, -0.34f);
    [SerializeField] float bow = 0.12f;
    [Tooltip("Degrees each slash may turn at random.")]
    [SerializeField] float tilt = 10f;

    TrailPool _pool;
    bool _mirror;

    public override float Travel => travel;

    public override void Launch(Place at, Combat.Event hit)
    {
        _pool ??= new TrailPool(line);
        float side = _mirror ? -1f : 1f;
        _mirror = !_mirror;
        var turn = Quaternion.Euler(0f, 0f, Random.Range(-tilt, tilt));
        Vector2 P(Vector2 v) => at.To + (Vector2)(turn * new Vector3(v.x * side, v.y)) * at.Size;
        Vector2 a = P(start), b = P(end);
        Vector2 mid = (start + end) / 2f;
        Vector2 across = new Vector2(-(end - start).y, (end - start).x).normalized;
        Vector2 control = P(mid + across * bow * 2f);
        var slash = _pool.Get("Slash");
        var path = slash.ToLocal((RectTransform)transform.parent, SlashTrail.Bend(a, control, b));
        StartCoroutine(Run(slash, path));
    }

    IEnumerator Run(SlashTrail slash, System.Collections.Generic.List<Vector2> path)
    {
        yield return slash.Sweep(path, width, sweep, trail, linger);
        _pool.Release(slash);
    }

    void OnDisable() => _pool?.ReleaseAll();
}
