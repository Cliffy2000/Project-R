// A blade's trail of light (the sword effects), drawn as one mesh:
//   the body: a crescent along the path, widest just behind the head, tapering to nothing at
//     the tail and to a point at the head; across it, a hard bright edge on the outside of the
//     curve (the blade's edge) fading to nothing on the inside, so it reads as polished steel;
//   a soft glow around it (the spot texture, Art/Fx/glow.png, as BoltLine uses);
//   a glint: a star of light (a soft spot with two flares) at the head, or anywhere (Star);
//   sparks: short streaks thrown out from a point where a blade passes through (Sparks).
// Sweep runs the head along a path and leaves the crescent to shine: a band of extra light
// glides along it from tail to head, then it fades. Width can follow a profile (depth: a
// curve's near side drawn wider than its far side).

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class SlashTrail : MaskableGraphic
{
    [Tooltip("The glow's soft round spot: white, opaque in its middle.")]
    [SerializeField] Texture glowTexture;
    [Tooltip("The edge's color (this graphic's Color is the body's).")]
    public Color edgeColor = Color.white;
    [Tooltip("The glow's color.")]
    public Color glowColor = new Color(0.72f, 0.82f, 1f, 0.5f);

    // How one sweep looks.
    public struct Look
    {
        public float Width;      // the body's at its widest, in pixels
        public float Glow;       // pixels the glow reaches beyond the body
        public float Glint;      // the head's star, its radius in pixels (0: none)
        public float Sweep;      // seconds for the head to run the path
        public float Trail;      // the body's length behind the head, as a share of the path
        public float Shine;      // seconds the finished crescent shines (a band of light glides along it)
        public float Fade;       // seconds it then takes to fade
        public float Alpha;      // the whole thing's
        public float Ease;       // the head's easing: 0 even, 1 fast start and slowing, -1 slow start and speeding
        public System.Func<float, float> Depth; // width factor along the path (0 to 1), or null
        public System.Func<float, float> Motion; // where the head is (0 to 1) over the sweep (0 to 1), or null for Ease
        public float Soft;       // 0: a solid band of steel; above 0: only the edge (the blade's tip) is bright, fading toward the handle side, faster the higher it is

        public static Look Light => new Look { Width = 14f, Glow = 10f, Glint = 14f, Sweep = 0.12f, Trail = 0.7f, Shine = 0.06f, Fade = 0.14f, Alpha = 1f, Ease = 1f };
    }

    readonly List<Vector2> _points = new();
    readonly List<float> _widths = new();  // the body's width at each point
    readonly List<float> _alphas = new();
    readonly List<(Vector2 at, float size, float alpha)> _stars = new();
    readonly List<(Vector2 at, Vector2 dir, float length, float width, float alpha)> _sparks = new();
    [Tooltip("The sparks' color.")]
    public Color sparkColor = new Color(1f, 0.9f, 0.62f, 1f);
    float _glow;
    float _soft;
    int _side = 1; // which side the edge is on (the outside of the curve)

    public override Texture mainTexture => glowTexture != null ? glowTexture : s_WhiteTexture;

    // A path given in a space (the effect's parent), as points in this graphic's own space.
    public List<Vector2> ToLocal(RectTransform space, IEnumerable<Vector2> path)
    {
        var local = new List<Vector2>();
        foreach (var p in path) local.Add(rectTransform.InverseTransformPoint(space.TransformPoint(p)));
        return local;
    }

    public Vector2 ToLocal(RectTransform space, Vector2 p) => rectTransform.InverseTransformPoint(space.TransformPoint(p));

    public IEnumerator Sweep(List<Vector2> path, Look look)
    {
        _side = OutsideOf(path);
        // The head runs the path.
        for (float t = 0f; t < look.Sweep; t += Time.deltaTime)
        {
            float k = t / look.Sweep;
            float head = look.Motion != null ? look.Motion(k)
                : look.Ease > 0f ? Mathf.Lerp(k, 1f - (1f - k) * (1f - k) * (1f - k), look.Ease)
                : Mathf.Lerp(k, k * k, -look.Ease);
            Draw(path, Mathf.Max(0f, head - look.Trail), head, look, look.Alpha, -1f, true);
            yield return null;
        }
        // The crescent shines: a band of light glides from its tail to its head.
        float tail = Mathf.Max(0f, 1f - look.Trail);
        for (float t = 0f; t < look.Shine; t += Time.deltaTime)
        {
            Draw(path, tail, 1f, look, look.Alpha, t / look.Shine, t < look.Shine * 0.5f);
            yield return null;
        }
        // It fades, thinning toward its head.
        for (float t = 0f; t < look.Fade; t += Time.deltaTime)
        {
            float k = t / look.Fade;
            Draw(path, Mathf.Lerp(tail, 1f, k * k * 0.8f), 1f, look, look.Alpha * (1f - k) * (1f - k), -1f, false);
            yield return null;
        }
        Clear();
    }

    // Sparks thrown from a point, mostly along dir (a blade's travel) and fanning out: each a short
    // bright streak that flies out, shrinking and fading over time seconds. size: how far they fly, in pixels.
    public IEnumerator Sparks(Vector2 at, Vector2 dir, int count, float size, float time)
    {
        dir = dir.sqrMagnitude > 0f ? dir.normalized : Vector2.right;
        var shots = new List<(Vector2 dir, float speed, float length)>();
        for (int i = 0; i < count; i++)
        {
            float spread = Random.Range(-75f, 75f) * (Random.value < 0.75f ? 0.5f : 1.4f);
            var d = (Vector2)(Quaternion.Euler(0f, 0f, spread) * dir);
            shots.Add((d, Random.Range(0.45f, 1f), Random.Range(0.12f, 0.3f)));
        }
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            float k = t / time, travel = 1f - (1f - k) * (1f - k);
            _points.Clear(); _widths.Clear(); _alphas.Clear(); _stars.Clear(); _sparks.Clear();
            foreach (var (d, speed, length) in shots)
                _sparks.Add((at + d * size * speed * travel, d, size * length * (1f - k * 0.7f), 2.2f * (1f - k * 0.5f), 1f - k));
            SetVerticesDirty();
            yield return null;
        }
        Clear();
    }

    // A star of light at a point: it flares up over rise seconds, then fades over fall.
    public IEnumerator Star(Vector2 at, float size, float rise, float fall, float alpha = 1f)
    {
        _side = 1;
        for (float t = 0f; t < rise + fall; t += Time.deltaTime)
        {
            float k = t < rise ? 1f - (1f - t / rise) * (1f - t / rise) : 1f - (t - rise) / fall;
            _points.Clear(); _widths.Clear(); _alphas.Clear(); _stars.Clear();
            _stars.Add((at, size * (0.6f + 0.4f * k), alpha * k));
            SetVerticesDirty();
            yield return null;
        }
        Clear();
    }

    // A thin bright line along a whole path, growing from its start in grow seconds and fading over fade.
    // taper: the share of the line at each end over which it narrows to a point and fades (0.5:
    // widest only at the middle, like a blade's mark); glow: its glow's reach, as times its width.
    public IEnumerator Line(List<Vector2> path, float width, float grow, float fade, float alpha = 1f, float taper = 0.1f, float glow = 3f)
    {
        _side = OutsideOf(path);
        var look = new Look { Width = width, Glow = width * glow, Alpha = alpha };
        for (float t = 0f; t < grow + fade; t += Time.deltaTime)
        {
            float g = grow > 0f ? Mathf.Clamp01(t / grow) : 1f;
            float a = t < grow ? alpha : alpha * (1f - (t - grow) / fade);
            _points.Clear(); _widths.Clear(); _alphas.Clear(); _stars.Clear();
            int last = path.Count - 1, n = Mathf.Max(2, Mathf.CeilToInt(last * g) + 1);
            for (int i = 0; i < n; i++)
            {
                float u = (float)i / (n - 1);
                float s = u * g * last;
                int j = Mathf.Min(Mathf.FloorToInt(s), last - 1);
                float ends = Mathf.Clamp01(Mathf.Min(u * g, 1f - u * g) / taper);
                _points.Add(Vector2.Lerp(path[j], path[j + 1], s - j));
                _widths.Add(width * Mathf.Max(ends, 0.2f));
                _alphas.Add(a * ends);
            }
            _glow = look.Glow;
            _soft = 0f;
            SetVerticesDirty();
            yield return null;
        }
        Clear();
    }

    public void Clear()
    {
        _points.Clear(); _widths.Clear(); _alphas.Clear(); _stars.Clear(); _sparks.Clear();
        SetVerticesDirty();
    }

    // The part of the path from tail to head (0 to 1). shine: where the gliding band is (0 to 1 over
    // the part; below 0: none). glint: a star at the head.
    void Draw(List<Vector2> path, float tail, float head, Look look, float alpha, float shine, bool glint)
    {
        _points.Clear(); _widths.Clear(); _alphas.Clear(); _stars.Clear();
        _glow = look.Glow;
        _soft = look.Soft;
        int last = path.Count - 1;
        if (last < 1 || head - tail <= 0.0001f) { SetVerticesDirty(); return; }
        const int steps = 40;
        for (int i = 0; i <= steps; i++)
        {
            float u = (float)i / steps;                // 0 at the tail, 1 at the head
            float along = Mathf.Lerp(tail, head, u);   // 0 to 1 along the whole path
            float s = along * last;
            int a = Mathf.Min(Mathf.FloorToInt(s), last - 1);
            _points.Add(Vector2.Lerp(path[a], path[a + 1], s - a));
            float body = Mathf.Pow(u, 0.55f);
            float tip = u > 0.9f ? Mathf.Lerp(1f, 0.15f, (u - 0.9f) / 0.1f) : 1f;
            float depth = look.Depth != null ? look.Depth(along) : 1f;
            float band = shine >= 0f ? Mathf.Exp(-Mathf.Pow((u - shine) / 0.12f, 2f)) : 0f;
            _widths.Add(look.Width * body * tip * depth * (1f + 0.35f * band));
            _alphas.Add(alpha * Mathf.Min(1f, Mathf.Pow(u, 0.9f) + band * 0.6f));
        }
        if (glint && look.Glint > 0f) _stars.Add((_points[^1], look.Glint, alpha));
        SetVerticesDirty();
    }

    // +1 or -1: the side (by the path's left-hand normal) away from where it curves.
    static int OutsideOf(List<Vector2> path)
    {
        float turn = 0f;
        for (int i = 1; i < path.Count - 1; i++)
        {
            Vector2 a = path[i] - path[i - 1], b = path[i + 1] - path[i];
            turn += a.x * b.y - a.y * b.x;
        }
        return turn > 0f ? -1 : 1;
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (_points.Count >= 2)
        {
            Glow(vh);
            Body(vh);
        }
        foreach (var s in _stars) StarQuads(vh, s.at, s.size, s.alpha);
        foreach (var s in _sparks)
        {
            var c = sparkColor; c.a *= s.alpha;
            var core = edgeColor; core.a *= s.alpha;
            Streak(vh, s.at, s.dir, s.length, s.width * 2.6f, c);
            Streak(vh, s.at, s.dir, s.length * 0.8f, s.width, core);
        }
    }

    // A soft streak (the spot stretched) from at back along -dir, length long.
    static void Streak(VertexHelper vh, Vector2 at, Vector2 dir, float length, float width, Color c)
    {
        var side = new Vector2(-dir.y, dir.x) * (width / 2f);
        Vector2 front = at, back = at - dir * length;
        int v = vh.currentVertCount;
        vh.AddVert(back - side, c, new Vector2(0f, 0f));
        vh.AddVert(back + side, c, new Vector2(0f, 1f));
        vh.AddVert(front + side, c, new Vector2(1f, 1f));
        vh.AddVert(front - side, c, new Vector2(1f, 0f));
        vh.AddTriangle(v, v + 1, v + 2);
        vh.AddTriangle(v, v + 2, v + 3);
    }

    Vector2 Normal(int i)
    {
        int n = _points.Count;
        var d = i == 0 ? _points[1] - _points[0] : i == n - 1 ? _points[n - 1] - _points[n - 2] : _points[i + 1] - _points[i - 1];
        d = d.sqrMagnitude > 0f ? d.normalized : Vector2.right;
        return new Vector2(-d.y, d.x) * _side; // toward the edge
    }

    // Across the body, from the edge (offset 0) inward (offset 1): the hard edge, the steel, a fade to nothing.
    static readonly float[] Rows = { -0.1f, 0.16f, 0.58f, 1f };
    // A soft trail's rows: the bright edge, then a fade toward the handle side.
    static readonly float[] SoftRows = { -0.04f, 0.03f, 0.1f, 0.22f, 0.4f, 0.62f, 0.82f, 1f };

    void Body(VertexHelper vh)
    {
        var rows = _soft > 0f ? SoftRows : Rows;
        int n = _points.Count, first = vh.currentVertCount, r = rows.Length;
        var uv = new Vector2(0.5f, 0.5f);
        for (int i = 0; i < n; i++)
        {
            var normal = Normal(i);
            float w = _widths[i], a = _alphas[i];
            for (int j = 0; j < r; j++)
            {
                // The path is the edge: the body lies on the inside of it.
                var at = _points[i] - normal * (w * rows[j]);
                Color c = j <= 1 ? edgeColor : color;
                float k = _soft > 0f
                    ? (j <= 1 ? 1f : j == r - 1 ? 0f : 0.85f * Mathf.Pow(1f - rows[j], _soft))
                    : (j == 0 ? 1f : j == 1 ? 1f : j == 2 ? 0.8f : 0f);
                c.a *= a * k;
                vh.AddVert(at, c, uv);
            }
        }
        for (int i = 0; i < n - 1; i++)
            for (int j = 0; j < r - 1; j++)
            {
                int v = first + i * r + j;
                vh.AddTriangle(v, v + 1, v + r + 1);
                vh.AddTriangle(v, v + r + 1, v + r);
            }
    }

    void Glow(VertexHelper vh)
    {
        int n = _points.Count, first = vh.currentVertCount;
        for (int i = 0; i < n; i++)
        {
            var normal = Normal(i);
            float w = _widths[i];
            float reach = _glow * Mathf.Clamp01(w / 6f);
            var c = glowColor;
            c.a *= _alphas[i];
            vh.AddVert(_points[i] + normal * reach, c, new Vector2(0.5f, 0f));
            // A soft trail's glow hugs the edge rather than covering the whole fade.
            vh.AddVert(_points[i] - normal * ((_soft > 0f ? w * 0.3f : w) + reach), c, new Vector2(0.5f, 1f));
        }
        for (int i = 0; i < n - 1; i++)
        {
            int v = first + i * 2;
            vh.AddTriangle(v, v + 1, v + 3);
            vh.AddTriangle(v, v + 3, v + 2);
        }
    }

    // A soft spot with a long horizontal flare and a shorter vertical one.
    void StarQuads(VertexHelper vh, Vector2 at, float size, float alpha)
    {
        var glow = glowColor; glow.a = Mathf.Min(1f, glow.a * 1.6f) * alpha;
        var white = edgeColor; white.a *= alpha;
        Quad(vh, at, new Vector2(size * 1.6f, size * 1.6f), glow);
        Quad(vh, at, new Vector2(size * 0.7f, size * 0.7f), white);
        Quad(vh, at, new Vector2(size * 3.2f, size * 0.16f), white);
        Quad(vh, at, new Vector2(size * 0.14f, size * 2f), white);
    }

    static void Quad(VertexHelper vh, Vector2 at, Vector2 half, Color c)
    {
        int v = vh.currentVertCount;
        vh.AddVert(at + new Vector2(-half.x, -half.y), c, new Vector2(0f, 0f));
        vh.AddVert(at + new Vector2(-half.x, half.y), c, new Vector2(0f, 1f));
        vh.AddVert(at + new Vector2(half.x, half.y), c, new Vector2(1f, 1f));
        vh.AddVert(at + new Vector2(half.x, -half.y), c, new Vector2(1f, 0f));
        vh.AddTriangle(v, v + 1, v + 2);
        vh.AddTriangle(v, v + 2, v + 3);
    }

    // ---------- Paths (in any space; evenly spaced points) ----------

    // A curve from a to b, pulled toward control.
    public static List<Vector2> Bend(Vector2 a, Vector2 control, Vector2 b, int count = 40)
    {
        var raw = new List<Vector2>();
        for (int i = 0; i <= count * 2; i++)
        {
            float t = (float)i / (count * 2);
            raw.Add((1 - t) * (1 - t) * a + 2 * (1 - t) * t * control + t * t * b);
        }
        return Even(raw, count);
    }

    // A smooth curve through these points (spaced unevenly, it bends tight where they crowd).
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

    // Points along a curve given as a function of t from t0 to t1.
    public static List<Vector2> Curve(System.Func<float, Vector2> f, float t0, float t1, int count = 48)
    {
        var raw = new List<Vector2>();
        for (int i = 0; i <= count * 2; i++) raw.Add(f(Mathf.Lerp(t0, t1, (float)i / (count * 2))));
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
}
