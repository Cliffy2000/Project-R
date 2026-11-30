// Coroutine building blocks for timed effects. Durations are given in prototype
// milliseconds and scaled by the speed factor when the effect starts (timing.js t()).

using System;
using System.Collections;
using UnityEngine;

namespace AdvDeck.Presentation
{
    public static class Anim
    {
        public static float Now => Time.unscaledTime;

        // setTimeout(fn, t(ms)) / await wait(t(ms)).
        public static IEnumerator Wait(float ms)
        {
            float end = Now + Speed.T(ms);
            while (Now < end) yield return null;
        }

        // Runs step(progress 0..1) every frame for t(ms), ending with step(1).
        public static IEnumerator Run(float ms, Action<float> step, float delayMs = 0f)
        {
            if (delayMs > 0f) yield return Wait(delayMs);
            float dur = Speed.T(ms);
            float start = Now;
            while (true)
            {
                float k = dur <= 0f ? 1f : Mathf.Clamp01((Now - start) / dur);
                step(k);
                if (k >= 1f) yield break;
                yield return null;
            }
        }

        // Keyframe helper: progress k through stops (offsets ascending, 0..1); each segment
        // has its own easing, as in CSS @keyframes / WAAPI keyframes.
        public static float Keys(float k, float[] offsets, float[] values, Func<float, float>[] easings)
        {
            if (k <= offsets[0]) return values[0];
            for (int i = 0; i < offsets.Length - 1; i++)
            {
                if (k <= offsets[i + 1])
                {
                    float span = offsets[i + 1] - offsets[i];
                    float u = span <= 0f ? 1f : (k - offsets[i]) / span;
                    return Mathf.LerpUnclamped(values[i], values[i + 1], easings[i](u));
                }
            }
            return values[values.Length - 1];
        }
    }
}
