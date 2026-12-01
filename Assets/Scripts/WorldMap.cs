// The world map. Clicking a region's pin zooms the map into that region's crop while the
// pins, title and deck menu fade away; the region's own map (the same picture, at full
// size) then takes over and its pins fade in. Coming back runs it in reverse: the region's
// pins fade, the world map zooms back out, and its pins fade in again.
// Region pins call Travel from their On Click; a region's back button calls Return.

using System.Collections;
using UnityEngine;

public sealed class WorldMap : MonoBehaviour
{
    [Tooltip("The world picture: it's what zooms.")]
    [SerializeField] RectTransform map;
    [Tooltip("Hidden while the map zooms: the pins, the title and the deck menu.")]
    [SerializeField] CanvasGroup[] overlays;
    [Tooltip("Seconds for the zoom in or out.")]
    [SerializeField] float zoomTime = 0.64f;
    [Tooltip("Seconds for the pins and labels to fade out before a zoom.")]
    [SerializeField] float fadeOutTime = 0.18f;
    [Tooltip("Seconds for the pins and labels to fade in after a zoom.")]
    [SerializeField] float fadeInTime = 0.36f;

    // Region crops are in world map units: the map is 1600 x 900 units, shown at 1920 x 1080.
    const float MapWidth = 1600f;
    const float ScreenWidth = 1920f, ScreenHeight = 1080f;

    bool _busy;

    // Hooked to each region pin's On Click (in the scene).
    public void Travel(RegionMap region)
    {
        if (_busy) return;
        _busy = true;
        StartCoroutine(TravelRoutine(region));
    }

    // Called by the region's back button. The world map is off at this point, so the
    // first half runs on the region.
    public void Return(RegionMap region)
    {
        if (_busy) return;
        _busy = true;
        region.StartCoroutine(LeaveRoutine(region));
    }

    IEnumerator TravelRoutine(RegionMap region)
    {
        StartCoroutine(Fade(overlays, 1f, 0f, fadeOutTime));
        Zoomed(region, out var scale, out var position);
        yield return Animate(zoomTime, ZoomEase, t => Place(Mathf.Lerp(1f, scale, t), Vector2.Lerp(Vector2.zero, position, t)));

        // The region's map is this exact crop, so the swap doesn't show.
        region.gameObject.SetActive(true);
        Show(region.Overlays, 0f);
        region.StartCoroutine(Fade(region.Overlays, 0f, 1f, fadeInTime));
        _busy = false;
        gameObject.SetActive(false); // last: this ends the coroutine
    }

    IEnumerator LeaveRoutine(RegionMap region)
    {
        yield return Fade(region.Overlays, 1f, 0f, fadeOutTime);
        gameObject.SetActive(true);
        Show(overlays, 0f);
        Zoomed(region, out var scale, out var position);
        Place(scale, position);
        StartCoroutine(ZoomOutRoutine(scale, position));
        region.gameObject.SetActive(false); // last: this ends the coroutine
    }

    IEnumerator ZoomOutRoutine(float scale, Vector2 position)
    {
        yield return Animate(zoomTime, ZoomEase, t => Place(Mathf.Lerp(scale, 1f, t), Vector2.Lerp(position, Vector2.zero, t)));
        yield return Fade(overlays, 0f, 1f, fadeInTime);
        _busy = false;
    }

    // The scale and offset at which the region's crop fills the screen. Scaling about the
    // map's centre and moving in step makes the crop's centre glide in a straight line.
    void Zoomed(RegionMap region, out float scale, out Vector2 position)
    {
        Rect b = region.WorldBounds;
        float unit = ScreenWidth / MapWidth;
        scale = MapWidth / b.width;
        float cx = b.center.x * unit, cy = b.center.y * unit; // from the top left, y down
        position = new Vector2(-(cx - ScreenWidth / 2f) * scale, (cy - ScreenHeight / 2f) * scale);
    }

    void Place(float scale, Vector2 position)
    {
        map.localScale = new Vector3(scale, scale, 1f);
        map.anchoredPosition = position;
    }

    void OnDisable() => Place(1f, Vector2.zero);

    // ---------- Shared with the region maps ----------

    public static IEnumerator Fade(CanvasGroup[] groups, float from, float to, float time)
    {
        foreach (var g in groups) g.blocksRaycasts = false;
        yield return Animate(time, FadeEase, t => Show(groups, Mathf.Lerp(from, to, t)));
        foreach (var g in groups) g.blocksRaycasts = to > 0f;
    }

    static void Show(CanvasGroup[] groups, float alpha)
    {
        foreach (var g in groups) g.alpha = alpha;
    }

    // Calls step with 0..1 (eased) every frame for time seconds, ending on exactly 1.
    public static IEnumerator Animate(float time, System.Func<float, float> ease, System.Action<float> step)
    {
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
        {
            step(ease(t / time));
            yield return null;
        }
        step(1f);
    }

    // The web version's curves: cubic-bezier(0.65, 0, 0.35, 1) for the zoom,
    // cubic-bezier(0.2, 0.8, 0.2, 1) for fades.
    static float ZoomEase(float x) => Bezier(0.65f, 0f, 0.35f, 1f, x);
    public static float FadeEase(float x) => Bezier(0.2f, 0.8f, 0.2f, 1f, x);

    // A CSS cubic-bezier timing curve: find the curve's t for x, return its y.
    public static float Bezier(float x1, float y1, float x2, float y2, float x)
    {
        static float Curve(float a, float b, float t) => ((1f - 3f * b + 3f * a) * t + (3f * b - 6f * a)) * t * t + 3f * a * t;
        float lo = 0f, hi = 1f, t = x;
        for (int i = 0; i < 20; i++)
        {
            t = (lo + hi) * 0.5f;
            if (Curve(x1, x2, t) < x) lo = t; else hi = t;
        }
        return Curve(y1, y2, t);
    }
}
