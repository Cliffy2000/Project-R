// A UI shape drawn by its shader at the exact pixel size: crisp at any size, no image.
// Pick the shape, then set its fill, border and (for Box and Diamond) corner radius, all
// in canvas pixels. The border sits inside the shape's edge, over the fill (CSS border-box).
// A Box can also round each corner differently (Per Corner), like CSS border-radius with four values.
// The standard Color field tints the whole shape (white = as set), which is what a
// Button's color tint changes on hover.

using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class UIShape : MaskableGraphic
{
    public enum Shape { Box, Circle, Diamond, Ellipse }

    [SerializeField] Shape shape = Shape.Box;
    [Tooltip("Corner radius in pixels (Box, Diamond). Larger than half the short side makes a pill.")]
    [SerializeField, Min(0)] float radius = 12f;
    [Tooltip("Round each corner on its own (Box only), instead of Radius.")]
    [SerializeField] bool perCorner;
    [Tooltip("Corner radii in pixels: top left, top right, bottom right, bottom left.")]
    [SerializeField] Vector4 corners = new Vector4(12f, 12f, 12f, 12f);
    [SerializeField] Color fillColor = Color.white;
    [Tooltip("Border width in pixels, inside the edge. 0 for none.")]
    [SerializeField, Min(0)] float borderWidth = 0f;
    [SerializeField] Color borderColor = new Color(1f, 1f, 1f, 0f);
    [Tooltip("Edge blur in pixels, for shadows and glows (CSS box-shadow blur). 0 for a sharp edge; a soft shape has no border.")]
    [SerializeField, Min(0)] float softness = 0f;

    // The shader reads the shape from these vertex channels.
    const AdditionalCanvasShaderChannels Channels =
        AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.TexCoord2 | AdditionalCanvasShaderChannels.TexCoord3 |
        AdditionalCanvasShaderChannels.Tangent;

    public Shape ShapeType { get => shape; set { shape = value; SetVerticesDirty(); } }
    public float Radius { get => radius; set { radius = value; SetVerticesDirty(); } }
    // Top left, top right, bottom right, bottom left; setting it turns Per Corner on.
    public Vector4 Corners { get => perCorner ? corners : new Vector4(radius, radius, radius, radius); set { corners = value; perCorner = true; SetVerticesDirty(); } }
    public Color FillColor { get => fillColor; set { fillColor = value; SetVerticesDirty(); } }
    public float BorderWidth { get => borderWidth; set { borderWidth = value; SetVerticesDirty(); } }
    public Color BorderColor { get => borderColor; set { borderColor = value; SetVerticesDirty(); } }
    public float Softness { get => softness; set { softness = value; SetVerticesDirty(); } }

    protected override void OnEnable()
    {
        base.OnEnable();
        if (canvas != null) canvas.additionalShaderChannels |= Channels;
    }

    protected override void OnCanvasHierarchyChanged()
    {
        base.OnCanvasHierarchyChanged();
        if (canvas != null) canvas.additionalShaderChannels |= Channels;
    }

#if UNITY_EDITOR
    // Adding the component in the Inspector picks up the shape material.
    protected override void Reset()
    {
        base.Reset();
        material = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/UI/UIShape.mat");
    }

    protected override void OnValidate()
    {
        base.OnValidate();
        SetVerticesDirty();
    }
#endif

    static Vector4 Linear(Color c)
    {
        // Vertex colors reach UI shaders in linear space; these custom channels must match.
        var l = QualitySettings.activeColorSpace == ColorSpace.Linear ? c.linear : c;
        return new Vector4(l.r, l.g, l.b, c.a);
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = GetPixelAdjustedRect();
        Vector2 half = r.size * 0.5f;
        Vector2 center = r.center;
        float pad = 1f + softness; // room for the anti-aliased (or blurred) edge
        var fill = Linear(fillColor);
        var border = Linear(borderColor);
        var info = new Vector4(radius, borderWidth, (float)shape, softness);
        var radii = Corners;
        Color32 tint = color;

        void Corner(float sx, float sy)
        {
            var local = new Vector2(sx * (half.x + pad), sy * (half.y + pad));
            vh.AddVert(new UIVertex
            {
                position = center + local,
                color = tint,
                uv0 = new Vector4(local.x, local.y, half.x, half.y),
                uv1 = info,
                uv2 = fill,
                uv3 = border,
                tangent = radii,
            });
        }

        Corner(-1, -1); Corner(-1, 1); Corner(1, 1); Corner(1, -1);
        vh.AddTriangle(0, 1, 2);
        vh.AddTriangle(2, 3, 0);
    }
}
