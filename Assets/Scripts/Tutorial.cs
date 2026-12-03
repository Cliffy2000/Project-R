// The tutorial's steps after the opening conversation: the overlay points at the Training
// Grounds pin on the world map; when it's clicked, the hole waits while the map zooms in,
// then slides to the Drill Yard once the region is on screen; when its fight starts, the
// overlay goes away. The darkness stays up the whole time, and pins don't
// open their details on hover meanwhile. Once the fight is on, the dock is locked while
// Freude talks in speech bubbles (firstFightTalk); then the overlay frames the hand (seen,
// not clickable) with its note, and a click anywhere moves on; then the hole shrinks to the
// third card, which can be left-clicked, and the overlay goes once it's zoomed in. (More steps come later.)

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
    [SerializeField] string firstFightTalk = "drill_yard1";
    [Tooltip("The note over the hand (a key in the text files).")]
    [SerializeField] string handNote = "tutorial1.1";
    [Tooltip("The note over the third card (a key in the text files).")]
    [SerializeField] string cardNote = "tutorial1.2";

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

        // The fight: the dock stays locked while Freude talks.
        battle.LockDock(true);
        yield return new WaitForSeconds(1f);
        bool talked = false;
        battle.Talk(firstFightTalk, () => talked = true);
        yield return new WaitUntil(() => talked);

        // The hand, framed and shown but not clickable; a click anywhere moves on.
        battle.LockDock(false);
        overlay.Point(battle.HandCards, 16f);
        overlay.PassClicks = false;
        overlay.Note(handNote, clickToContinue: true);
        int clicks = overlay.Clicks;
        yield return new WaitUntil(() => overlay.Clicks > clicks);

        // The third card: left-click it to see it in detail.
        overlay.Point(new[] { battle.HandCards[2] }, 16f);
        overlay.Note(cardNote);
        yield return new WaitUntil(() => battle.Zoomed);
        overlay.Note(null);
        overlay.Hide();
    }
}
