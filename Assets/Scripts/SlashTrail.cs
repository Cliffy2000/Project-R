// A blade's trail of light (the sword effects), drawn as one mesh: a soft glow around a bright
// core, both tapering to nothing at the tail and to a point at the head, fading toward the
// tail. Sweep moves it along a path: the head runs from the path's start to its end and the
// tail follows, then the tail catches up as it fades. Line draws a thin even line along a whole
// path (a cut left behind). The glow uses the same soft spot texture as BoltLine (Art/Fx/glow.png).

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class SlashTrail : MaskableGraphic
{
    [Tooltip("The glow's soft round spot: white, opaque in its middle.")]
    [SerializeField] Texture glowTexture;
    [Tooltip("The glow's color (the core is this graphic's Color).")]
    public Color glowColor = new Color(0.79f, 0.82f, 0.86f, 0.55f);
    [Tooltip("Pixels the glow reaches beyond each side of the core, at the trail's widest.")]
    public float glowReach = 9f;

    readonly List<Vector2> _points = new();
    readonly List<float> _widths = new();  // the core's half-width at each point
    readonly List<float> _alphas = new();  // 0 to 1 at each point
    float _glowShare = 1f;                  // how much of glowReach this drawing gets (0: none)

    public override Texture mainTexture => glowTexture != null ? glowTexture : s_WhiteTexture;

    // A path given in a space (the effect's parent), as points in this graphic's own space.
    public List<Vector2> ToLocal(RectTransform space, IEnumerable<Vector2> path)
    {
        var local = new List<Vector2>();
        foreach (var p in path) local.Add(rectTransform.InverseTransformPoint(space.TransformPoint(p)));
        return local;
    }

    // The head runs along path (local points, evenly spaced) in sweep seconds, eased out; the
    // trail behind it is trail (0 to 1) of the path long. Then the tail catches up over linger
    // seconds as it fades. width: the core's at its widest, in pixels. alpha: the whole trail's.
    public IEnumerator Sweep(List<Vector2> path, float width, float sweep, float trail, float linger, float alpha = 1f)
    {
        for (float t = 0f; ; t += Time.deltaTime)
        {
            float head, tail, fade;
            if (t < sweep)
            {
                float k = t / sweep;
                head = 1f - (1f - k) * (1f - k);
                tail = Mathf.Max(0f, head - trail);
                fade = 1f;
            }
            else
            {
                float k = linger > 0f ? Mathf.Clamp01((t - sweep) / linger) : 1f;
                head = 1f;
                tail = Mathf.Lerp(Mathf.Max(0f, 1f - trail), 1f, k * k);
                fade = 1f - k;
            }
            DrawPart(path, tail, head, width / 2f, alpha * fade);
            if (t >= sweep + linger) break;
            yield return null;
        }
        Clear();
    }

    // A thin even line along the whole path, fading out over time seconds.
    public IEnumerator Line(List<Vector2> path, float width, float time, float alpha = 1f)
    {
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            float a = alpha * (1f - t / time);
            _points.Clear(); _widths.Clear(); _alphas.Clear();
            for (int i = 0; i < path.Count; i++)
            {
                float u = (float)i / (path.Count - 1);
                float ends = Mathf.Clamp01(Mathf.Min(u, 1f - u) * 12f); // soft ends
                _points.Add(path[i]); _widths.Add(width / 2f * ends); _alphas.Add(a * ends);
            }
            _glowShare = 0.35f;
            SetVerticesDirty();
            yield return null;
        }
        Clear();
    }

    // ---------- Paths (in any space; evenly spaced points) ----------

    // A curve from a to b, pulled toward control.
    public static List<Vector2> Bend(Vector2 a, Vector2 control, Vector2 b, int count = 32)
    {
        var raw = new List<Vector2>();
        for (int i = 0; i <= count * 2; i++)
        {
            float t = (float)i / (count * 2);
            raw.Add((1 - t) * (1 - t) * a + 2 * (1 - t) * t * control + t * t * b);
        }
        return Even(raw, count);
    }

    // A smooth curve through these points.
    public static List<Vector2> Through(IReadOnlyList<Vector2> p, int count = 48)
    {
        var raw = new List<Vector2>();
        for (int i = 0; i < p.Count - 1; i++)
        {
            Vector2 p0 = p[Mathf.Max(0, i - 1)], p1 = p[i], p2 = p[i + 1], p3 = p[Mathf.Min(p.Count - 1, i + 2)];
            for (int j = 0; j < 12; j++)
            {
                float t = j / 12f, t2 = t * t, t3 = t2 * t;
                raw.Add(0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
            }
        }
        raw.Add(p[p.Count - 1]);
        return Even(raw, count);
    }

    // The same line, as count + 1 points evenly spaced along it.
    static List<Vector2> Even(List<Vector2> raw, int count)
    {
        var at = new float[raw.Count];
        for (int i = 1; i < raw.Count; i++) at[i] = at[i - 1] + Vector2.Distance(raw[i - 1], raw[i]);
        float total = at[^1];
        var even = new List<Vector2>();
        int k = 0;
        for (int i = 0; i <= count; i++)
        {
            float d = total * i / count;
            while (k < raw.Count - 2 && at[k + 1] < d) k++;
            float span = at[k + 1] - at[k];
            even.Add(Vector2.Lerp(raw[k], raw[k + 1], span > 0f ? (d - at[k]) / span : 0f));
        }
        return even;
    }

    public void Clear()
    {
        _points.Clear(); _widths.Clear(); _alphas.Clear();
        SetVerticesDirty();
    }

    // The part of the path from tail to head (0 to 1 along it): widening from nothing at the
    // tail, narrowing to a point at the head, brightest near the head.
    void DrawPart(List<Vector2> path, float tail, float head, float half, float alpha)
    {
        _points.Clear(); _widths.Clear(); _alphas.Clear();
        _glowShare = 1f;
        int last = path.Count - 1;
        if (last < 1 || head - tail <= 0.0001f) { SetVerticesDirty(); return; }
        const int steps = 24;
        for (int i = 0; i <= steps; i++)
        {
            float u = (float)i / steps;               // 0 at the tail, 1 at the head
            float s = Mathf.Lerp(tail, head, u) * last;
            int a = Mathf.Min(Mathf.FloorToInt(s), last - 1);
            _points.Add(Vector2.Lerp(path[a], path[a + 1], s - a));
            float body = Mathf.Pow(u, 0.7f);
            float point = u > 0.85f ? Mathf.Lerp(1f, 0.35f, (u - 0.85f) / 0.15f) : 1f;
            _widths.Add(half * body * point);
            _alphas.Add(alpha * Mathf.Pow(u, 0.8f));
        }
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (_points.Count < 2) return;
        if (_glowShare > 0f) Strip(vh, true);
        Strip(vh, false);
    }

    void Strip(VertexHelper vh, bool glow)
    {
        int n = _points.Count, first = vh.currentVertCount;
        Vector2 Normal(int i)
        {
            var d = i == 0 ? _points[1] - _points[0] : i == n - 1 ? _points[n - 1] - _points[n - 2] : _points[i + 1] - _points[i - 1];
            d = d.sqrMagnitude > 0f ? d.normalized : Vector2.right;
            return new Vector2(-d.y, d.x);
        }
        for (int i = 0; i < n; i++)
        {
            float w = _widths[i];
            float half = glow ? w + glowReach * _glowShare * (w > 0f ? Mathf.Clamp01(w / 2f) : 0f) : w;
            var c = glow ? glowColor : color;
            c.a *= _alphas[i];
            var normal = Normal(i);
            vh.AddVert(_points[i] - normal * half, c, glow ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 0.5f));
            vh.AddVert(_points[i] + normal * half, c, glow ? new Vector2(0.5f, 1f) : new Vector2(0.5f, 0.5f));
        }
        for (int i = 0; i < n - 1; i++)
        {
            int v = first + i * 2;
            vh.AddTriangle(v, v + 1, v + 3);
            vh.AddTriangle(v, v + 3, v + 2);
        }
    }
}
