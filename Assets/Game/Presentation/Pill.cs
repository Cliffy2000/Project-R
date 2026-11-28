// CSS pills (border-radius: 99px). UI Toolkit clamps an oversized radius per axis,
// which turns a pill into an ellipse, so the radius follows half the element's
// shorter side whenever its size changes.

using UnityEngine;
using UnityEngine.UIElements;

namespace AdvDeck.Presentation
{
    public static class Pill
    {
        public static void Attach(VisualElement ve)
        {
            ve.RegisterCallback<GeometryChangedEvent>(e => Apply(ve, e.newRect.size));
            Apply(ve, ve.layout.size);
        }

        static void Apply(VisualElement ve, Vector2 size)
        {
            float r = Mathf.Min(size.x, size.y) * 0.5f;
            if (float.IsNaN(r) || r <= 0f) return;
            ve.style.borderTopLeftRadius = r;
            ve.style.borderTopRightRadius = r;
            ve.style.borderBottomLeftRadius = r;
            ve.style.borderBottomRightRadius = r;
        }
    }
}
