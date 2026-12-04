// The world map. Clicking a region's pin zooms the map into that region's crop while the
// pins, title and deck menu fade away; the region's own map (the same picture, at full
// size) then takes over and its pins fade in. Coming back runs it in reverse: the region's
// pins fade, the world map zooms back out, and its pins fade in again.
// Region pins call Travel from their On Click; a region's back button calls Return.
// The title's count of cleared locations and each region pin's state come from the progress
// (again whenever it changes): a region with an open or cleared location shows how many of
// its locations are cleared, in the open look; otherwise "not yet open", in the locked look,
// with the hint for its lowest tier. A pin is named by its country's id (Data/world.json).

using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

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
    GameDataSource _data;
    Progress _progress;

    // The pins' looks (open, locked): the dot's fill and border, the flag, the status and the foot.
    static readonly Color[] OpenLook = { Hex("#1f2228"), Hex("#f2a65a"), Hex("#f2a65a"), Hex("#f2a65a"), Hex("#f2a65a") };
    static readonly Color[] LockedLook = { Hex("#3a3e45"), Hex("#8b9099"), Hex("#c9ccd1"), Hex("#9aa0a8"), Hex("#a3a8b0") };

    void OnEnable()
    {
        if (_data == null) _data = FindAnyObjectByType<GameDataSource>(FindObjectsInactive.Include);
        if (_progress == null) _progress = FindAnyObjectByType<Progress>(FindObjectsInactive.Include);
        if (_data == null || _progress == null) return;
        _progress.Changed += Draw;
        Draw();
    }

    void OnDisable()
    {
        if (_progress != null) _progress.Changed -= Draw;
        Place(1f, Vector2.zero);
    }

    void Draw()
    {
        var all = _data.Data.LocationList;
        var title = transform.Find("MapTitle/Subtitle")?.GetComponent<LocalizedText>();
        if (title != null)
        {
            title.SetValue("n", all.Count(l => _progress.IsCleared(l.Id)).ToString());
            title.SetValue("total", all.Count.ToString());
        }
        var pins = transform.Find("Pins");
        if (pins == null) return;
        foreach (Transform pin in pins)
        {
            var locations = all.Where(l => l.Country == pin.name).ToList();
            if (locations.Count == 0) continue;
            bool open = locations.Any(l => _progress.IsCleared(l.Id) || _progress.IsOpen(l));
            var look = open ? OpenLook : LockedLook;
            var dot = pin.Find("Dot").GetComponent<UIShape>();
            dot.FillColor = look[0];
            dot.BorderColor = look[1];
            pin.Find("Dot/Flag").GetComponent<Image>().color = look[2];
            var status = pin.Find("Plate/Status").GetComponent<LocalizedText>();
            if (open)
            {
                status.SetValue("n", locations.Count(l => _progress.IsCleared(l.Id)).ToString());
                status.SetValue("total", locations.Count.ToString());
                status.Key = "map.countryCleared";
            }
            else status.Key = "map.notOpen";
            status.GetComponent<TMP_Text>().color = look[3];
            var foot = pin.Find("Plate/Details/Foot")?.GetComponent<LocalizedText>();
            if (foot != null)
            {
                if (open) foot.Key = "map.travel";
                else
                {
                    int tier = locations.Min(l => l.Tier);
                    foot.SetValue("hint", tier <= 0 ? "@map.unlockOpen" : tier == 1 ? "@map.unlockTier1" : tier == 2 ? "@map.unlockTier2" : "@map.unlockTier3");
                    foot.Key = "map.lookAround";
                }
                foot.GetComponent<TMP_Text>().color = look[4];
            }
        }
    }

    static Color Hex(string s) => ColorUtility.TryParseHtmlString(s, out var c) ? c : Color.magenta;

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
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            step(ease(t / time));
            yield return null;
        }
        step(1f);
    }

    // The web version's curves: cubic-bezier(0.65, 0, 0.35, 1) for the zoom,
    // cubic-bezier(0.2, 0.8, 0.2, 1) for fades.
    public static float ZoomEase(float x) => Bezier(0.65f, 0f, 0.35f, 1f, x);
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
