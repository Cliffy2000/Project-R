// Custom UI Toolkit visuals for CSS features USS lacks (box-shadow, linear-gradient),
// and the system UI font (CSS "system-ui") in the weights the prototype uses.

using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace AdvDeck.Presentation
{
    // A CSS box-shadow (offset-y, blur, color) approximated by stacked translucent rounded rects.
    // The element is laid out Inset px larger than its owner on every side (see .card__shadow).
    [UxmlElement]
    public partial class SoftShadow : VisualElement
    {
        float _offsetY = 16f, _blur = 40f, _alpha = 0.35f, _radius = 16f, _inset = 60f;
        Color _color = Color.black;

        [UxmlAttribute] public float OffsetY { get => _offsetY; set { _offsetY = value; MarkDirtyRepaint(); } }
        [UxmlAttribute] public float BlurRadius { get => _blur; set { _blur = value; MarkDirtyRepaint(); } }
        [UxmlAttribute] public float Alpha { get => _alpha; set { _alpha = value; MarkDirtyRepaint(); } }
        [UxmlAttribute] public float Radius { get => _radius; set { _radius = value; MarkDirtyRepaint(); } }
        [UxmlAttribute] public float Inset { get => _inset; set { _inset = value; MarkDirtyRepaint(); } }

        public SoftShadow()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        public SoftShadow(float offsetY, float blur, float alpha, float radius) : this()
        {
            _offsetY = offsetY; _blur = blur; _alpha = alpha; _radius = radius;
        }

        void Draw(MeshGenerationContext ctx)
        {
            float w = contentRect.width - 2f * _inset, h = contentRect.height - 2f * _inset;
            if (w < 1f || h < 1f) return;
            var p = ctx.painter2D;
            int layers = Mathf.Clamp(Mathf.RoundToInt(_blur / 2f), 4, 14);
            float a = 1f - Mathf.Pow(1f - _alpha, 1f / layers);
            for (int i = 0; i < layers; i++)
            {
                float e = -_blur / 2f + _blur * (i + 0.5f) / layers; // spread of this layer
                float x = _inset - e, y = _inset + _offsetY - e, lw = w + 2f * e, lh = h + 2f * e;
                if (lw < 1f || lh < 1f) continue;
                var c = _color; c.a = a;
                p.fillColor = c;
                p.BeginPath();
                TraceRoundedRect(p, x, y, lw, lh, Mathf.Max(0f, _radius + e));
                p.Fill();
            }
        }

        public static void TraceRoundedRect(Painter2D p, float x, float y, float w, float h, float r)
        {
            r = Mathf.Min(r, Mathf.Min(w, h) * 0.5f);
            p.MoveTo(new Vector2(x + r, y));
            p.LineTo(new Vector2(x + w - r, y));
            p.ArcTo(new Vector2(x + w, y), new Vector2(x + w, y + r), r);
            p.LineTo(new Vector2(x + w, y + h - r));
            p.ArcTo(new Vector2(x + w, y + h), new Vector2(x + w - r, y + h), r);
            p.LineTo(new Vector2(x + r, y + h));
            p.ArcTo(new Vector2(x, y + h), new Vector2(x, y + h - r), r);
            p.LineTo(new Vector2(x, y + r));
            p.ArcTo(new Vector2(x, y), new Vector2(x + r, y), r);
            p.ClosePath();
        }
    }

    // A top-to-bottom linear gradient (the HUD's darkening shade).
    [UxmlElement]
    public partial class VerticalGradient : VisualElement
    {
        Color _top = new Color(12f / 255f, 13f / 255f, 16f / 255f, 0f);
        Color _bottom = new Color(12f / 255f, 13f / 255f, 16f / 255f, 0.55f);

        [UxmlAttribute] public Color TopColor { get => _top; set { _top = value; MarkDirtyRepaint(); } }
        [UxmlAttribute] public Color BottomColor { get => _bottom; set { _bottom = value; MarkDirtyRepaint(); } }

        public VerticalGradient()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext ctx)
        {
            float w = contentRect.width, h = contentRect.height;
            if (w < 1f || h < 1f) return;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(_top, 0f), new GradientColorKey(_bottom, 1f) },
                new[] { new GradientAlphaKey(_top.a, 0f), new GradientAlphaKey(_bottom.a, 1f) });
            var p = ctx.painter2D;
            p.fillGradient = FillGradient.MakeLinearGradient(g, Vector2.zero, new Vector2(0f, h), AddressMode.Clamp);
            p.BeginPath();
            p.MoveTo(Vector2.zero);
            p.LineTo(new Vector2(w, 0f));
            p.LineTo(new Vector2(w, h));
            p.LineTo(new Vector2(0f, h));
            p.ClosePath();
            p.Fill();
        }
    }

    // CSS font: system-ui. Loaded from the OS at runtime in the four weights the prototype uses:
    // 400, 600 (w-600), 650/700 (w-700), 800 (w-800). Falls back to the panel's default font.
    [NoAutoStaticsCleanup] // OS font assets are reusable across play sessions
    public static class UiFonts
    {
        static readonly string[] Families = { "Segoe UI", "SF Pro Text", "Helvetica Neue", "Roboto", "Arial" };
        static readonly Dictionary<string, FontAsset> Cache = new Dictionary<string, FontAsset>();

        static FontAsset Get(params string[] styles)
        {
            string key = string.Join("|", styles);
            if (Cache.TryGetValue(key, out var cached) && cached != null && cached.material != null) return cached;
            FontAsset found = null;
            foreach (var family in Families)
            {
                foreach (var style in styles)
                {
                    found = FontAsset.CreateFontAsset(family, style);
                    if (found != null) break;
                }
                if (found != null) break;
            }
            if (found != null)
            {
                // Keep the font, its material and atlas alive across Edit/Play mode switches.
                found.hideFlags = HideFlags.DontSave;
                if (found.material != null) found.material.hideFlags = HideFlags.DontSave;
                if (found.atlasTextures != null)
                    foreach (var tex in found.atlasTextures) if (tex != null) tex.hideFlags = HideFlags.DontSave;
            }
            Cache[key] = found;
            return found;
        }

        static void Set(VisualElement ve, FontAsset font)
        {
            if (font != null) ve.style.unityFontDefinition = FontDefinition.FromSDFFont(font);
        }

        // Regular on the root (inherited), weight classes on the elements that carry them.
        public static void ApplyRoot(VisualElement root)
        {
            Set(root, Get("Regular"));
            Apply(root);
        }

        public static void Apply(VisualElement tree)
        {
            tree.Query(className: "w-600").ForEach(e => Set(e, Get("Semibold", "Bold")));
            tree.Query(className: "w-700").ForEach(e => Set(e, Get("Bold")));
            tree.Query(className: "w-800").ForEach(e => Set(e, Get("Black", "Bold")));
        }
    }
}
