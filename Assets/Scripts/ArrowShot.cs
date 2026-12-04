// An arrow hit (a HitEffect, id "arrow"): an arrow streaks in a straight line from the elf to
// the enemy and the hit lands as it arrives, as on the web version. Each hit is its own arrow
// (Twin Shot's two hits, two arrows), landing a little apart. The arrows are copies of a
// hidden one, kept and reused.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

public sealed class ArrowShot : HitEffect
{
    [Tooltip("The arrow (copied for each hit; hidden itself). Its pivot is its tip.")]
    [SerializeField] RectTransform arrow;
    [Tooltip("Seconds in flight.")]
    [SerializeField] float flightTime = 0.264f;
    [Tooltip("How far from the enemy's middle it may land, across and up or down, as a fraction of the enemy's height.")]
    [SerializeField] Vector2 scatter = new Vector2(0.08f, 0.15f);

    ObjectPool<RectTransform> _pool;
    readonly HashSet<RectTransform> _out = new();

    public override float Travel => flightTime;

    public override void Launch(Place at, Combat.Event hit)
    {
        _pool ??= new ObjectPool<RectTransform>(
            () => Instantiate(arrow, arrow.parent),
            a => { a.gameObject.SetActive(true); a.SetAsLastSibling(); _out.Add(a); },
            a => { a.gameObject.SetActive(false); _out.Remove(a); });
        var shot = _pool.Get();
        shot.name = "Arrow";
        var to = at.To + new Vector2(Random.Range(-scatter.x, scatter.x), Random.Range(-scatter.y, scatter.y)) * at.Size;
        StartCoroutine(Fly(shot, at.From, to));
    }

    IEnumerator Fly(RectTransform shot, Vector2 from, Vector2 to)
    {
        // The points in the arrow's parent's space; it points along its flight.
        var space = (RectTransform)transform.parent;
        Vector3 a = shot.parent.InverseTransformPoint(space.TransformPoint(from));
        Vector3 b = shot.parent.InverseTransformPoint(space.TransformPoint(to));
        shot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
        for (float t = 0f; t < flightTime; t += Time.deltaTime)
        {
            shot.localPosition = Vector3.Lerp(a, b, t / flightTime);
            yield return null;
        }
        _pool.Release(shot);
    }

    void OnDisable()
    {
        foreach (var shot in new List<RectTransform>(_out)) _pool.Release(shot);
    }
}
