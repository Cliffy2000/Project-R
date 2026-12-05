// Blade Dance's hits (a HitEffect, id "blade_dance", named by its attack): one blade dancing
// around the enemy instead of separate cuts. The blade's tip follows a figure-eight laid over
// the enemy, tilted; each hit carries it on along the next stretch of that figure from where
// the last one stopped, so the strokes flow into each other as one ribbon of light. A card's
// first hit starts the dance at a random point of the figure.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class BladeDance : HitEffect
{
    [Tooltip("The trail (copied for each hit; hidden itself).")]
    [SerializeField] SlashTrail line;
    [Tooltip("Seconds from a stroke starting until its hit lands.")]
    [SerializeField] float travel = 0.08f;
    [SerializeField] float sweep = 0.16f;
    [SerializeField] float shine = 0.05f;
    [SerializeField] float fade = 0.22f;
    [Range(0f, 1f)] [SerializeField] float trail = 0.9f;
    [SerializeField] float width = 13f;
    [SerializeField] float glow = 11f;
    [SerializeField] float glint = 13f;
    [Tooltip("The figure-eight's half-width and half-height, as fractions of the enemy's height; its tilt in degrees.")]
    [SerializeField] Vector2 size = new Vector2(0.62f, 0.5f);
    [SerializeField] float tilt = -18f;
    [Tooltip("How much of the figure (a full figure is 1) each hit's stroke covers.")]
    [SerializeField] float stroke = 0.3f;

    TrailPool _pool;
    int _card = -1;
    float _phase, _lastTime;

    public override float Travel => travel;

    public override void Launch(Place at, Combat.Event hit)
    {
        _pool ??= new TrailPool(line);
        // A new card (or a long pause) starts a new dance.
        int card = hit.Card?.Uid ?? -1;
        if (card != _card || Time.time - _lastTime > 0.6f) { _card = card; _phase = Random.value; }
        _lastTime = Time.time;
        float from = _phase, to = _phase + stroke;
        _phase = to;
        var turn = Quaternion.Euler(0f, 0f, tilt);
        Vector2 middle = at.To - new Vector2(0f, 0.08f * at.Size);
        Vector2 Figure(float u)
        {
            float t = u * Mathf.PI * 2f;
            var p = new Vector3(Mathf.Sin(t) * size.x, Mathf.Sin(t) * Mathf.Cos(t) * size.y);
            return middle + (Vector2)(turn * p) * at.Size;
        }
        var slash = _pool.Get("Dance");
        var path = slash.ToLocal((RectTransform)transform.parent, SlashTrail.Curve(Figure, from, to));
        var look = new SlashTrail.Look { Width = width, Glow = glow, Glint = glint, Sweep = sweep, Trail = trail, Shine = shine, Fade = fade, Alpha = 1f, Ease = 0.4f };
        StartCoroutine(Run(slash, path, look));
    }

    IEnumerator Run(SlashTrail slash, List<Vector2> path, SlashTrail.Look look)
    {
        yield return slash.Sweep(path, look);
        _pool.Release(slash);
    }

    void OnDisable() => _pool?.ReleaseAll();
}
