// A region's map: its crop of the world map at full size, with its battle and upgrade pins,
// the title and the back button. The world map zooms into WorldBounds to arrive here; the
// back button zooms back out (see WorldMap).

using UnityEngine;

public sealed class RegionMap : MonoBehaviour
{
    [Tooltip("This region's crop of the world map, in world map units (1600 x 900, from the top left). Same as worldBounds in Data/world.json.")]
    [SerializeField] Rect worldBounds;
    [Tooltip("Faded in on arrival and out on leaving: the pins, and the title with the back button.")]
    [SerializeField] CanvasGroup[] overlays;
    [Tooltip("The world map in the scene.")]
    [SerializeField] WorldMap world;

    public Rect WorldBounds => worldBounds;
    public CanvasGroup[] Overlays => overlays;

    // Hooked to the back button's On Click in the prefab.
    public void Back() => world.Return(this);
}
