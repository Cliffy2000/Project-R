// A jagged line of light (a lightning bolt), drawn as one mesh: a soft glow around a bright
// core. Bolt and SkyStrike give it its points. The glow comes from the texture (Art/Fx/glow.png,
// a soft white spot): along the line the glow samples the spot's middle column, so it fades
// across the line's width, and at the two ends it samples the spot's halves, so it rounds
// off. The core samples the spot's opaque centre, so it's a solid line in this graphic's Color.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class BoltLine : MaskableGraphic
{
    [Tooltip("The glow's soft round spot: white, opaque in its middle.")]
    [SerializeField] Texture glowTexture;
    [Tooltip("The glow's color (the core is this graphic's Color).")]
    [SerializeField] Color glowColor = new Color(0.56f, 0.72f, 1f, 0.6f);
    [Tooltip("Pixels the glow reaches beyond each side of the core.")]
    [SerializeField] float glowReach = 10f;

    readonly List<Vector2> _points = new();
    float _width = 3f;

    public override Texture mainTexture => glowTexture != null ? glowTexture : s_WhiteTexture;

    // points: in this graphic's own space. width: the core's, in pixels.
    public void Draw(List<Vector2> points, float width)
    {
        _points.Clear();
        _points.AddRange(points);
        _width = width;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (_points.Count < 2) return;
        Strip(vh, _width / 2f + glowReach, glowColor, true);
        Strip(vh, _width / 2f, color, false);
    }

    // A band of half-width half along the points, each end carried on by half (a cap).
    void Strip(VertexHelper vh, float half, Color c, bool glow)
    {
        int n = _points.Count, first = vh.currentVertCount;
        Vector2 Dir(int i) => (_points[i + 1] - _points[i]).normalized;
        Vector2 Normal(Vector2 d) => new Vector2(-d.y, d.x);

        // The columns: the start cap, each point, the end cap. u runs 0 -> 0.5 over the start
        // cap, stays 0.5 along the line, and 0.5 -> 1 over the end cap.
        void Column(Vector2 at, Vector2 normal, float u)
        {
            var uvLow = glow ? new Vector2(u, 0f) : new Vector2(0.5f, 0.5f);
            var uvHigh = glow ? new Vector2(u, 1f) : new Vector2(0.5f, 0.5f);
            vh.AddVert(at - normal * half, c, uvLow);
            vh.AddVert(at + normal * half, c, uvHigh);
        }

        Column(_points[0] - Dir(0) * half, Normal(Dir(0)), 0f);
        for (int i = 0; i < n; i++)
        {
            Vector2 normal;
            if (i == 0) normal = Normal(Dir(0));
            else if (i == n - 1) normal = Normal(Dir(n - 2));
            else
            {
                // The joint: halfway between the two segments' sides, lengthened so the band
                // keeps its width (up to a point, so sharp bends don't spike).
                Vector2 a = Normal(Dir(i - 1)), b = Normal(Dir(i));
                Vector2 mid = (a + b).normalized;
                normal = mid / Mathf.Max(Vector2.Dot(mid, b), 0.5f);
            }
            Column(_points[i], normal, 0.5f);
        }
        Column(_points[n - 1] + Dir(n - 2) * half, Normal(Dir(n - 2)), 1f);

        for (int i = 0; i < n + 1; i++)
        {
            int v = first + i * 2;
            vh.AddTriangle(v, v + 1, v + 3);
            vh.AddTriangle(v, v + 3, v + 2);
        }
    }
}
