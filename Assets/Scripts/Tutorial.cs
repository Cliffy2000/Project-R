// The tutorial's steps after the opening conversation: the overlay points at the Training
// Grounds pin on the world map; when it's clicked, the hole waits while the map zooms in,
// then slides to the Drill Yard once the region is on screen; when its fight starts, the
// overlay goes away. The darkness stays up the whole time, and pins don't
// open their details on hover meanwhile. Once the fight is on, Freude and Namiki talk in
// speech bubbles (firstFightTalk; a placeholder for now). (The fight's own walkthrough comes later.)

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
    [Tooltip("The bubbles conversation played once the first fight is on (an id in Data/dialogue.json).")]
    [SerializeField] string firstFightTalk = "bubbles_test";

    // Called when the opening conversation ends.
    public void Begin() => StartCoroutine(Steps());

    void OnDisable() => PinHover.Paused = false;

    IEnumerator Steps()
    {
        PinHover.Paused = true;
        overlay.Point(regionPin);
        // Clicking the pin zooms the map in; the hole waits until the region is on screen.
        yield return new WaitUntil(() => region.gameObject.activeInHierarchy);
        overlay.Point(firstFight);
        yield return new WaitUntil(() => battle.InFight);
        overlay.Hide();
        PinHover.Paused = false;
        yield return new WaitForSeconds(1f);
        if (battle.InFight) battle.Talk(firstFightTalk);
    }
}
