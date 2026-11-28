// Shared presentation helpers: palette parsing, the global animation speed
// (timing.js), and the CSS easing curves the prototype uses.

using System;
using AdvDeck.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace AdvDeck.Presentation
{
    public static class Pal
    {
        public static Color C(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }

        public static Color WithAlpha(this Color c, float a) { c.a = a; return c; }
    }

    // Fast mode lowers the factor; every timed effect scales with it (timing.js).
    // Settings re-applies the stored value on startup, so it needs no reset between play sessions.
    [NoAutoStaticsCleanup]
    public static class Speed
    {
        public static float Factor = 1f;
        public static event Action Changed;

        public static void Set(float factor)
        {
            Factor = factor;
            Changed?.Invoke();
        }

        // t(ms) from timing.js, returned in seconds.
        public static float T(float ms) => ms * Factor / 1000f;
    }

    // A CSS cubic-bezier timing function.
    public readonly struct CubicBezier
    {
        readonly float _x1, _y1, _x2, _y2;

        public CubicBezier(float x1, float y1, float x2, float y2) { _x1 = x1; _y1 = y1; _x2 = x2; _y2 = y2; }

        static float Bez(float t, float p1, float p2)
        {
            float u = 1f - t;
            return 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t;
        }

        static float BezDeriv(float t, float p1, float p2)
        {
            float u = 1f - t;
            return 3f * u * u * p1 + 6f * u * t * (p2 - p1) + 3f * t * t * (1f - p2);
        }

        public float Evaluate(float x)
        {
            if (x <= 0f) return 0f;
            if (x >= 1f) return 1f;
            float t = x;
            for (int i = 0; i < 8; i++)
            {
                float err = Bez(t, _x1, _x2) - x;
                if (Mathf.Abs(err) < 1e-5f) break;
                float d = BezDeriv(t, _x1, _x2);
                if (Mathf.Abs(d) < 1e-6f) break;
                t -= err / d;
            }
            if (t < 0f || t > 1f || Mathf.Abs(Bez(t, _x1, _x2) - x) > 1e-3f)
            {
                float lo = 0f, hi = 1f;
                t = x;
                for (int i = 0; i < 30; i++)
                {
                    float v = Bez(t, _x1, _x2);
                    if (Mathf.Abs(v - x) < 1e-5f) break;
                    if (v < x) lo = t; else hi = t;
                    t = (lo + hi) * 0.5f;
                }
            }
            return Bez(t, _y1, _y2);
        }
    }

    [NoAutoStaticsCleanup]
    public static class Ease
    {
        public static readonly CubicBezier Out = new CubicBezier(0.2f, 0.8f, 0.2f, 1f);   // --ease
        public static readonly CubicBezier In = new CubicBezier(0.5f, 0f, 0.75f, 0f);     // board EASE_IN
        public static readonly CubicBezier Fall = new CubicBezier(0.55f, 0f, 1f, 0.45f);  // settle first leg
        public static readonly CubicBezier CssEase = new CubicBezier(0.25f, 0.1f, 0.25f, 1f);
        public static readonly CubicBezier CssEaseOut = new CubicBezier(0f, 0f, 0.58f, 1f);
        public static readonly CubicBezier CssEaseInOut = new CubicBezier(0.42f, 0f, 0.58f, 1f);

        // scene.js walk easing.
        public static float InOutQuad(float t) => t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) / 2f;
    }
}
