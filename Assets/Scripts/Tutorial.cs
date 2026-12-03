// The tutorial's steps after the opening conversation: the overlay points at the Training
// Grounds pin on the world map; once that region is open, at the Drill Yard; when its
// fight starts, the overlay goes away. (The fight's own walkthrough comes later.)

using System.Collections;
using UnityEngine;

public sealed class Tutorial : MonoBehaviour
{
    [Tooltip("In the scene: the overlay, the world map's Training Grounds pin, the region and its first battle pin, and the battle.")]
    [SerializeField] TutorialOverlay overlay;
    [SerializeField] RectTransform regionPin;
    [SerializeField] RegionMap region;
    [SerializeField] RectTransform firstFight;
    [SerializeField] BattleView battle;

    // A pin and its name plate, for the hole to box them both.
    static RectTransform[] WithPlate(RectTransform pin) => new[] { pin, (RectTransform)pin.Find("Plate") };

    // Called when the opening conversation ends.
    public void Begin() => StartCoroutine(Steps());

    IEnumerator Steps()
    {
        overlay.Point(WithPlate(regionPin));
        yield return new WaitUntil(() => region.gameObject.activeInHierarchy);
        overlay.Hide();
        yield return new WaitForSeconds(0.9f); // the zoom and the region's pins fading in
        overlay.Point(WithPlate(firstFight));
        yield return new WaitUntil(() => battle.InFight);
        overlay.Hide();
    }
}
