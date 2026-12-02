// A region's map: its crop of the world map at full size, with its battle and upgrade pins,
// the title and the back button. The world map zooms into WorldBounds to arrive here; the
// back button zooms back out (see WorldMap). It draws its battle pins from the game data and
// the progress (again whenever the progress changes), with the title's count of cleared
// locations, and starts a pin's fight in the battle: the map zooms in toward the pin while
// it fades to dark, the battle fades in, and after the fight the map zooms back out.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class RegionMap : MonoBehaviour
{
    [Tooltip("This region's crop of the world map, in world map units (1600 x 900, from the top left).")]
    [SerializeField] Rect worldBounds;
    [Tooltip("Faded in on arrival and out on leaving: the pins, and the title with the back button.")]
    [SerializeField] CanvasGroup[] overlays;
    [Tooltip("The world map in the scene.")]
    [SerializeField] WorldMap world;
    [Tooltip("In the scene: the game data, the progress and the battle the pins start.")]
    [SerializeField] GameDataSource data;
    [SerializeField] Progress progress;
    [SerializeField] BattleView battle;
    [Tooltip("The title's \"n of total locations cleared\" line.")]
    [SerializeField] LocalizedText clearedCount;
    [Header("Into a fight")]
    [Tooltip("How far the map zooms in toward the pin while it fades to dark, before the battle fades in.")]
    [SerializeField] float enterZoom = 1.35f;
    [Tooltip("Seconds for that zoom and fade, and for the zoom back out after the fight.")]
    [SerializeField] float enterTime = 0.45f;

    bool _entering;

    public Rect WorldBounds => worldBounds;
    public CanvasGroup[] Overlays => overlays;

    void OnEnable()
    {
        progress.Changed += Draw;
        Draw();
    }

    void OnDisable()
    {
        progress.Changed -= Draw;
        _entering = false;
        GetComponent<CanvasGroup>().alpha = 1f;
        GetComponent<CanvasGroup>().blocksRaycasts = true;
    }

    void Draw()
    {
        var pins = GetComponentsInChildren<BattlePin>(true);
        int done = 0;
        foreach (var pin in pins)
        {
            pin.Show(data.Data, progress);
            if (progress.IsCleared(pin.Location)) done++;
        }
        clearedCount.SetValue("n", done.ToString());
        clearedCount.SetValue("total", pins.Length.ToString());
    }

    // Hooked to the back button's On Click in the prefab.
    public void Back() => world.Return(this);

    // A pin was clicked: fight that location's waves.
    public void Enter(BattlePin pin)
    {
        if (_entering) return;
        _entering = true;
        StartCoroutine(EnterRoutine(pin));
    }

    IEnumerator EnterRoutine(BattlePin pin)
    {
        var group = GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        var zoom = Zoom(pin.transform.position);
        yield return WorldMap.Animate(enterTime, WorldMap.ZoomEase, t => { zoom(Mathf.Lerp(1f, enterZoom, t)); group.alpha = 1f - t; });
        battle.Open(pin.Location);
        while (battle.InFight) yield return null;
        yield return WorldMap.Animate(enterTime, WorldMap.ZoomEase, t => { zoom(Mathf.Lerp(enterZoom, 1f, t)); group.alpha = t; });
        group.blocksRaycasts = true;
        _entering = false;
    }

    // Scales the map's parts (each from where it sits now) about a point on screen.
    System.Action<float> Zoom(Vector3 point)
    {
        var root = (RectTransform)transform;
        Vector2 focus = root.InverseTransformPoint(point);
        var parts = new List<(RectTransform part, Vector2 position, Vector2 pivot)>();
        foreach (RectTransform part in transform)
            parts.Add((part, part.anchoredPosition, root.InverseTransformPoint(part.position)));
        return scale =>
        {
            foreach (var (part, position, pivot) in parts)
            {
                part.localScale = new Vector3(scale, scale, 1f);
                part.anchoredPosition = position + (focus + (pivot - focus) * scale - pivot);
            }
        };
    }
}
