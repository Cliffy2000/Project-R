// The tutorial's steps after the opening conversation: the overlay points at the Training
// Grounds pin on the world map; when it's clicked, the hole slides to where the Drill Yard
// will be while the map zooms in, and follows that pin once the region is open; when its
// fight starts, the overlay goes away. The darkness stays up the whole time, and pins don't
// open their details on hover meanwhile. (The fight's own walkthrough comes later.)

using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public sealed class Tutorial : MonoBehaviour
{
    [Tooltip("In the scene: the overlay, the world map's Training Grounds pin, the region and its first battle pin, and the battle.")]
    [SerializeField] TutorialOverlay overlay;
    [SerializeField] RectTransform regionPin;
    [SerializeField] RegionMap region;
    [SerializeField] RectTransform firstFight;
    [SerializeField] BattleView battle;
    [Tooltip("Corner radius of the hole around a pin and its name plate.")]
    [SerializeField] float boxRadius = 16f;

    // Called when the opening conversation ends.
    public void Begin() => StartCoroutine(Steps());

    void OnDisable() => PinHover.Paused = false;

    IEnumerator Steps()
    {
        PinHover.Paused = true;
        overlay.Point(WithPlate(regionPin), boxRadius);
        var next = WhereWillBe(region, WithPlate(firstFight));

        var button = regionPin.GetComponent<Button>();
        bool clicked = false;
        void Clicked() => clicked = true;
        button.onClick.AddListener(Clicked);
        yield return new WaitUntil(() => clicked);
        button.onClick.RemoveListener(Clicked);

        overlay.Point(next, boxRadius); // slides while the map zooms in
        yield return new WaitUntil(() => region.gameObject.activeInHierarchy);
        overlay.Point(WithPlate(firstFight), boxRadius); // the same place: from here it follows the pin
        yield return new WaitUntil(() => battle.InFight);
        overlay.Hide();
        PinHover.Paused = false;
    }

    // A pin and its name plate, for the hole to box them both.
    static RectTransform[] WithPlate(RectTransform pin) => new[] { pin, (RectTransform)pin.Find("Plate") };

    // Where objects on a region that isn't open yet will be: the region is laid out for a
    // moment, unseen and unclickable, then put away again.
    Rect WhereWillBe(RegionMap map, RectTransform[] targets)
    {
        var group = map.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        map.gameObject.SetActive(true);
        Canvas.ForceUpdateCanvases();
        foreach (var t in targets) LayoutRebuilder.ForceRebuildLayoutImmediate(t);
        var spot = overlay.Measure(targets);
        map.gameObject.SetActive(false); // its OnDisable restores the group
        return spot;
    }
}
