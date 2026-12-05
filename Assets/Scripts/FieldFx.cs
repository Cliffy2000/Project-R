// Whole-field effects for heavy hits: the field shakes (the backdrop, the figures and the
// effects move together; overlapping shakes share the parts' resting places), and a pale flash
// washes over it. Effects that use them list the parts and the flash in their inspector.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup] // the resting places are per play session
public static partial class FieldFx
{
    static readonly Dictionary<RectTransform, (Vector2 rest, int shakes)> Parts = new();

    // amount: pixels at the start, dying away over time seconds.
    public static IEnumerator Shake(RectTransform[] parts, float amount, float time)
    {
        if (parts == null || parts.Length == 0 || amount <= 0f) yield break;
        foreach (var p in parts)
        {
            if (p == null) continue;
            Parts[p] = Parts.TryGetValue(p, out var e) ? (e.rest, e.shakes + 1) : (p.anchoredPosition, 1);
        }
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            float k = 1f - t / time;
            var off = new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * amount * k * k;
            foreach (var p in parts) if (p != null) p.anchoredPosition = Parts[p].rest + off;
            yield return null;
        }
        foreach (var p in parts)
        {
            if (p == null || !Parts.TryGetValue(p, out var e)) continue;
            p.anchoredPosition = e.rest;
            if (e.shakes <= 1) Parts.Remove(p); else Parts[p] = (e.rest, e.shakes - 1);
        }
    }

    // The flash rises to peak alpha almost at once and fades over time seconds.
    public static IEnumerator Flash(Graphic flash, float peak, float time)
    {
        if (flash == null || peak <= 0f) yield break;
        flash.gameObject.SetActive(true);
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            float k = t / time;
            var c = flash.color;
            c.a = peak * (k < 0.08f ? k / 0.08f : 1f - (k - 0.08f) / 0.92f);
            flash.color = c;
            yield return null;
        }
        var end = flash.color; end.a = 0f; flash.color = end;
        flash.gameObject.SetActive(false);
    }
}
