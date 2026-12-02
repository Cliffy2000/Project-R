// A region's map: its crop of the world map at full size, with its battle and upgrade pins,
// the title and the back button. The world map zooms into WorldBounds to arrive here; the
// back button zooms back out (see WorldMap). It draws its battle pins from the game data and
// the progress (again whenever the progress changes), with the title's count of cleared
// locations, and starts a pin's fight in the battle.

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

    public Rect WorldBounds => worldBounds;
    public CanvasGroup[] Overlays => overlays;

    void OnEnable()
    {
        progress.Changed += Draw;
        Draw();
    }

    void OnDisable() => progress.Changed -= Draw;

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
    public void Enter(string location) => battle.Open(location);
}
