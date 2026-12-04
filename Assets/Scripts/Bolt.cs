// A lightning hit (a HitEffect, id "lightning"): a jagged bolt from the caster to the enemy
// that flickers out, as on the web version. Each hit is its own bolt (Chain Lightning's three
// hits, three bolts). The bolts are copies of a hidden BoltLine, kept and reused.
// SkyStrike (thunder) is a Bolt that strikes from above instead.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

public class Bolt : HitEffect
{
    [Tooltip("The bolt (copied for each hit; hidden itself).")]
    [SerializeField] BoltLine line;
    [Tooltip("Seconds the bolt is on screen before the hit lands.")]
    [SerializeField] float travel = 0.04f;
    [Tooltip("The core's width, in pixels.")]
    [SerializeField] float width = 3f;
    [Tooltip("Straight pieces in the bolt.")]
    [SerializeField] int segments = 8;
    [Tooltip("How far each bend may stray sideways, as a fraction of the bolt's length.")]
    [SerializeField] float spread = 0.12f;
    [Tooltip("Seconds it stays on screen.")]
    [SerializeField] float time = 0.2f;
    [Tooltip("Its brightness over its time (0 to 1): it dims, flashes back, and fades out.")]
    [SerializeField] AnimationCurve flicker = Linear((0f, 1f), (0.3f, 0.35f), (0.5f, 1f), (1f, 0f));

    ObjectPool<BoltLine> _pool;
    readonly HashSet<BoltLine> _out = new();
    readonly List<Vector2> _points = new();

    public override float Travel => travel;

    public override void Launch(Place at, Combat.Event hit) => Strike(at.From, at.To);

    // A bolt with this effect's own look, between two points in its parent's space.
    protected void Strike(Vector2 from, Vector2 to) => Strike(from, to, width, segments, spread, time);

    protected void Strike(Vector2 from, Vector2 to, float width, int segments, float spread, float time)
    {
        _pool ??= new ObjectPool<BoltLine>(
            () => Instantiate(line, line.transform.parent),
            l => { l.gameObject.SetActive(true); l.transform.SetAsLastSibling(); _out.Add(l); },
            l => { l.gameObject.SetActive(false); _out.Remove(l); });
        var bolt = _pool.Get();
        bolt.name = "Bolt";

        // The points, in the bolt's own space: evenly along the line, each bend pushed sideways.
        var space = (RectTransform)transform.parent;
        Vector2 a = bolt.rectTransform.InverseTransformPoint(space.TransformPoint(from));
        Vector2 b = bolt.rectTransform.InverseTransformPoint(space.TransformPoint(to));
        Vector2 d = b - a;
        float length = d.magnitude;
        Vector2 side = length > 0f ? new Vector2(-d.y, d.x) / length : Vector2.zero;
        _points.Clear();
        for (int i = 0; i <= segments; i++)
        {
            float push = i == 0 || i == segments ? 0f : Random.Range(-1f, 1f) * length * spread;
            _points.Add(a + d * ((float)i / segments) + side * push);
        }
        bolt.Draw(_points, width);
        StartCoroutine(Flicker(bolt, time));
    }

    IEnumerator Flicker(BoltLine bolt, float time)
    {
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            bolt.canvasRenderer.SetAlpha(flicker.Evaluate(t / time));
            yield return null;
        }
        _pool.Release(bolt);
    }

    protected virtual void OnDisable()
    {
        foreach (var bolt in new List<BoltLine>(_out)) _pool.Release(bolt);
    }

    protected static float Spread(float r) => Random.Range(-r, r);

    // A curve through these points with straight lines between them.
    protected static AnimationCurve Linear(params (float time, float value)[] points)
    {
        var keys = new Keyframe[points.Length];
        for (int i = 0; i < points.Length; i++)
        {
            float slopeIn = i > 0 ? (points[i].value - points[i - 1].value) / (points[i].time - points[i - 1].time) : 0f;
            float slopeOut = i < points.Length - 1 ? (points[i + 1].value - points[i].value) / (points[i + 1].time - points[i].time) : 0f;
            keys[i] = new Keyframe(points[i].time, points[i].value, slopeIn, slopeOut);
        }
        return new AnimationCurve(keys);
    }
}
