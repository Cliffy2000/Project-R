// The tutorial's steps after the opening conversation: the overlay points at the Training
// Grounds pin on the world map; when it's clicked, the hole waits while the map zooms in,
// then slides to the Drill Yard once the region is on screen; when its fight starts, the
// overlay goes away. The darkness stays up the whole time, and pins don't
// open their details on hover meanwhile. Once the fight is on, the dock is locked while
// Freude talks in speech bubbles (firstFightTalk); then the overlay frames the hand (seen,
// not clickable) with its note, and a click anywhere moves on; then the hole shrinks to the
// third card, which can only be left-clicked (zoomed); once it's zoomed, the hole frames it and
// a click anywhere zooms back out; then the same card can only be dragged out and played
// (while it's held, the hole shows the field; let go too early and it points at the card
// again). Then the left panel: what it shows (a click moves on), its View button for the
// draw pile, and closing that view; then the right panel the same way with the discard
// pile, and dragging the fourth card onto the discard area (while it's held, the hole
// shows the discard area). From then on in this fight cards can only be dragged out and played:
// play more to finish off the first dummy (the hole frames the hand, the field while a card
// is held). Then the shop: the tokens fights drop (a click moves on), rerolling its three
// fixed commons, buying the rare that comes first after the reroll (Conductor; the offers are
// the wave's shopOffers in Data/locations.json), and Continue to the second fight. There:
// right-click selects cards for a sequence; select the 2nd, 3rd and 4th (one at a time) and
// discard them together, which draws the bought card into the 6th place (the deck's
// waveOrders in Data/decks.json), then select the 6th, 4th and 5th in that order and play
// the sequence. Once the location is cleared and the
// region map is back, the hole points at the second tutorial fight; entering it plays its
// conversation, and clearing it plays the demo's closing conversation, then goes back to
// the world map.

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
    [SerializeField] string zoomOutNote = "tutorial1.3";
    [SerializeField] string playNote = "tutorial1.4";
    [SerializeField] string panelNote = "tutorial1.5";
    [SerializeField] string drawPileNote = "tutorial1.6";
    [SerializeField] string closePileNote = "tutorial1.7";
    [SerializeField] string rightPanelNote = "tutorial1.8";
    [SerializeField] string discardPileNote = "tutorial1.9";
    [SerializeField] string discardNote = "tutorial1.10";
    [SerializeField] string finishNote = "tutorial1.11";
    [SerializeField] string tokensNote = "tutorial1.12";
    [SerializeField] string rerollNote = "tutorial1.22";
    [SerializeField] string buyNote = "tutorial1.23";
    [SerializeField] string continueNote = "tutorial1.14";
    [SerializeField] string sequenceNote = "tutorial1.15";
    [SerializeField] string selectNote = "tutorial1.16";
    [SerializeField] string discardSequenceNote = "tutorial1.17";
    [SerializeField] string orderNotes = "tutorial1.18,tutorial1.19,tutorial1.20";
    [SerializeField] string playSequenceNote = "tutorial1.21";
    [Tooltip("The second tutorial fight's pin (a location id, as the pin is named), its opening conversation, and the demo's closing conversation.")]
    [SerializeField] string secondFight = "sparring_ring";
    [SerializeField] string secondFightTalk = "sparring_ring1";
    [SerializeField] string closingTalk = "demo_end";
    [Tooltip("Where the hole shows the field while a card is held (x, y from the screen's top left, in 1920 x 1080 units).")]
    [SerializeField] Rect fieldSpot = new Rect(0f, 100f, 1920f, 560f);

    // Called when the opening conversation ends.
    public void Begin() => StartCoroutine(Steps());

    // Dev mode: straight to the second tutorial fight: the main menu, any conversation and any
    // fight closed, the first tutorial fight cleared, the Training Grounds opened and the second
    // fight entered, then its conversation and the rest of the tutorial as usual.
    public void SkipTutorial()
    {
        StopAllCoroutines();
        StartCoroutine(Skip());
    }

    IEnumerator Skip()
    {
        if (battle.InFight) { battle.GiveUp(); yield return new WaitUntil(() => !battle.InFight); yield return new WaitForSeconds(0.6f); }
        battle.LockDock(false);
        battle.Shop.AllowZoom = true;
        var menu = FindAnyObjectByType<MainMenu>(FindObjectsInactive.Include);
        if (menu != null) menu.Close();
        var dialogue = FindAnyObjectByType<DialogueView>(FindObjectsInactive.Include);
        if (dialogue != null) dialogue.Stop();
        overlay.Note(null);
        overlay.Hide();
        PinHover.Paused = false;
        var progress = FindAnyObjectByType<Progress>(FindObjectsInactive.Include);
        progress.Clear(firstFight.name);
        if (!region.gameObject.activeInHierarchy)
        {
            FindAnyObjectByType<WorldMap>(FindObjectsInactive.Include).Travel(region);
            yield return new WaitUntil(() => region.gameObject.activeInHierarchy);
            yield return new WaitForSeconds(0.6f); // the zoom settles
        }
        region.Enter(region.transform.Find("Pins/" + secondFight).GetComponent<BattlePin>()); // past its lock, whatever the pin last drew
        yield return new WaitUntil(() => battle.InFight);
        yield return SecondFightSteps(progress);
    }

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
        yield return FightSteps();
    }

    IEnumerator FightSteps()
    {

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
        var clicks = overlay.Clicks;
        yield return new WaitUntil(() => overlay.Clicks > clicks);

        // The third card: left-click it to see it in detail.
        var card = battle.HandCards[2];
        battle.Allowed = BattleView.HandActions.Zoom;
        overlay.Point(new[] { card }, 16f);
        overlay.Note(cardNote);
        yield return new WaitUntil(() => battle.Zoomed);

        // Zoomed in: a click anywhere zooms back out.
        battle.Allowed = BattleView.HandActions.None;
        overlay.Note(null);
        yield return new WaitForSeconds(0.35f); // the zoom settles
        overlay.Point(battle.ZoomedCard, 16f);
        overlay.PassClicks = false;
        overlay.Note(zoomOutNote);
        clicks = overlay.Clicks;
        yield return new WaitUntil(() => overlay.Clicks > clicks);
        battle.CloseZoom();

        // Drag the same card into the field to play it.
        battle.Allowed = BattleView.HandActions.Play;
        overlay.Note(null);
        yield return new WaitForSeconds(0.3f); // the card settles back into the hand
        int played = battle.CardsPlayed;
        while (true)
        {
            overlay.Point(new[] { card }, 16f);
            overlay.Note(playNote);
            yield return new WaitUntil(() => battle.Dragging || battle.CardsPlayed > played);
            if (battle.CardsPlayed > played) break;
            overlay.Point(fieldSpot, 24f); // held: the hole shows where to let go
            yield return new WaitUntil(() => !battle.Dragging);
            yield return null;
            if (battle.CardsPlayed > played) break;
            yield return new WaitForSeconds(0.25f); // let go too early: the card flies back
        }

        // The left panel: what it shows.
        battle.Allowed = BattleView.HandActions.None;
        overlay.Note(null);
        yield return new WaitForSeconds(1f); // the card plays out
        overlay.Point(new[] { battle.LeftPanel }, 16f);
        overlay.PassClicks = false;
        overlay.Note(panelNote, clickToContinue: true);
        clicks = overlay.Clicks;
        yield return new WaitUntil(() => overlay.Clicks > clicks);

        // Its View button opens the draw pile.
        overlay.Point(new[] { battle.DrawPileButton }, 12f);
        overlay.Note(drawPileNote);
        yield return new WaitUntil(() => battle.PileOpen);

        // The draw pile: close it.
        overlay.Note(null);
        yield return null;
        overlay.Point(new[] { battle.PilePanel }, 16f);
        overlay.Note(closePileNote);
        yield return new WaitUntil(() => !battle.PileOpen);

        // The right panel: what it shows.
        overlay.Point(new[] { battle.RightPanel }, 16f);
        overlay.PassClicks = false;
        overlay.Note(rightPanelNote, clickToContinue: true);
        clicks = overlay.Clicks;
        yield return new WaitUntil(() => overlay.Clicks > clicks);

        // Its View button opens the discard pile (the card just played is in it).
        overlay.Point(new[] { battle.DiscardPileButton }, 12f);
        overlay.Note(discardPileNote);
        yield return new WaitUntil(() => battle.PileOpen);
        overlay.Note(null);
        yield return null;
        overlay.Point(new[] { battle.PilePanel }, 16f);
        overlay.Note(closePileNote);
        yield return new WaitUntil(() => !battle.PileOpen);

        // Drag the fourth card onto the discard area.
        var fourth = battle.HandCards[3];
        battle.Allowed = BattleView.HandActions.Throw;
        int discarded = battle.CardsDiscarded;
        while (true)
        {
            overlay.Point(new[] { fourth }, 16f);
            overlay.Note(discardNote);
            yield return new WaitUntil(() => battle.Dragging || battle.CardsDiscarded > discarded);
            if (battle.CardsDiscarded > discarded) break;
            overlay.Point(new[] { battle.DiscardZone }, 16f); // held: the hole shows where to let go
            yield return new WaitUntil(() => !battle.Dragging);
            yield return null;
            if (battle.CardsDiscarded > discarded) break;
            yield return new WaitForSeconds(0.25f); // let go elsewhere: the card flies back
        }

        // Play more cards to finish off the first dummy (only dragging out to play, from here on).
        battle.Allowed = BattleView.HandActions.Play;
        overlay.Note(null);
        yield return new WaitForSeconds(0.6f); // the new card is drawn
        while (!battle.Shop.Showing)
        {
            overlay.Point(battle.HandCards, 16f);
            overlay.Note(finishNote);
            yield return new WaitUntil(() => battle.Dragging || battle.Shop.Showing || battle.HandCards.Length == 0);
            if (battle.Shop.Showing) break;
            if (!battle.Dragging) { yield return new WaitUntil(() => battle.Shop.Showing || battle.HandCards.Length > 0); continue; }
            overlay.Point(fieldSpot, 24f); // held: the hole shows where to let go
            yield return new WaitUntil(() => !battle.Dragging);
            yield return new WaitForSeconds(0.25f);
        }

        // The shop: the tokens fights drop.
        overlay.Note(null);
        yield return new WaitForSeconds(0.4f); // the shop settles
        var shop = battle.Shop;
        overlay.Point(new[] { shop.Panel }, 16f);
        overlay.PassClicks = false;
        overlay.Note(tokensNote, clickToContinue: true);
        clicks = overlay.Clicks;
        yield return new WaitUntil(() => overlay.Clicks > clicks);

        // Reroll the offers.
        int rerolls = shop.Rerolls;
        overlay.Point(new[] { shop.RerollButton }, 12f);
        overlay.Note(rerollNote);
        yield return new WaitUntil(() => shop.Rerolls > rerolls);
        overlay.Note(null);
        yield return null; // the new offers are drawn

        // Buy the rare that comes first (clicking the card itself doesn't zoom it meanwhile).
        int bought = shop.CardsBought;
        shop.AllowZoom = false;
        overlay.Point(new[] { shop.FirstCardOffer }, 16f);
        overlay.Note(buyNote);
        yield return new WaitUntil(() => shop.CardsBought > bought);
        shop.AllowZoom = true;

        // On to the second fight.
        overlay.Point(new[] { shop.ContinueButton }, 12f);
        overlay.Note(continueNote);
        yield return new WaitUntil(() => !shop.Showing);
        overlay.Note(null);
        overlay.Hide(); // no overlay while the party walks on

        // The second dummy: sequences. Right-click selects cards to play or discard together.
        battle.Allowed = BattleView.HandActions.None;
        yield return new WaitForSeconds(0.3f);
        yield return new WaitUntil(() => !battle.Busy && battle.HandCards.Length > 0);
        yield return new WaitForSeconds(0.6f); // the new hand flies in
        overlay.Point(battle.HandCards, 16f);
        overlay.PassClicks = false;
        overlay.Note(sequenceNote, clickToContinue: true);
        clicks = overlay.Clicks;
        yield return new WaitUntil(() => overlay.Clicks > clicks);

        // Select the 2nd, 3rd and 4th cards, then discard them all at once.
        battle.Allowed = BattleView.HandActions.Queue;
        var hand = battle.HandCards;
        foreach (var i in new[] { 1, 2, 3 })
            yield return Select(hand[i], selectNote);
        battle.Allowed = BattleView.HandActions.None;
        overlay.Point(new[] { battle.DiscardSequenceButton }, 12f);
        overlay.Note(discardSequenceNote);
        yield return new WaitUntil(() => battle.Queued == 0);
        overlay.Note(null);
        yield return new WaitForSeconds(0.3f);
        yield return new WaitUntil(() => !battle.Busy);
        yield return new WaitForSeconds(0.6f); // the new cards fly in

        // Select the 6th, 4th and 5th in that order (Conductor, Chain Lightning, Discharge), then play the sequence.
        battle.Allowed = BattleView.HandActions.Queue;
        hand = battle.HandCards;
        var notes = orderNotes.Split(',');
        var order = new[] { 5, 3, 4 };
        for (int k = 0; k < order.Length; k++)
            yield return Select(hand[order[k]], notes[k]);
        battle.Allowed = BattleView.HandActions.None;
        overlay.Point(new[] { battle.PlaySequenceButton }, 12f);
        overlay.Note(playSequenceNote);
        yield return new WaitUntil(() => battle.Busy || battle.Queued == 0);
        battle.Allowed = BattleView.HandActions.All;
        overlay.Note(null);
        overlay.Hide();

        // The location cleared, back on the region map: the second tutorial fight.
        yield return new WaitUntil(() => !battle.InFight);
        var progress = FindAnyObjectByType<Progress>(FindObjectsInactive.Include);
        if (progress == null || !progress.IsCleared(firstFight.name)) yield break;
        // At once, so no pin can be clicked before the hole is on the second one (the hole
        // closes in while the map zooms back out, and blocks clicks until it lands).
        var second = (RectTransform)region.transform.Find("Pins/" + secondFight);
        PinHover.Paused = true;
        overlay.Point(second);
        yield return new WaitUntil(() => battle.InFight);
        overlay.Hide();
        PinHover.Paused = false;
        yield return SecondFightSteps(progress);
    }

    // The second tutorial fight, once it's on, to the demo's end.
    IEnumerator SecondFightSteps(Progress progress)
    {
        // A moment to look at the fight (the dock blocked, not grayed), its conversation, then
        // (for now) the fight as it is.
        var dialogue = FindAnyObjectByType<DialogueView>(FindObjectsInactive.Include);
        battle.LockDock(true, gray: false);
        yield return new WaitForSeconds(1.2f);
        bool spoken = false;
        dialogue.Play(secondFightTalk, () => spoken = true);
        yield return new WaitUntil(() => spoken);
        battle.LockDock(false);

        // Cleared: the demo's closing conversation, then the world map.
        yield return new WaitUntil(() => !battle.InFight);
        if (!progress.IsCleared(secondFight)) yield break;
        yield return new WaitUntil(() => region.gameObject.activeInHierarchy);
        yield return new WaitForSeconds(0.8f);
        bool closed = false;
        dialogue.Play(closingTalk, () => closed = true);
        yield return new WaitUntil(() => closed);
        region.Back();
    }

    // Points at one card until it's right-clicked into the sequence.
    IEnumerator Select(RectTransform card, string note)
    {
        overlay.Point(new[] { card }, 16f);
        overlay.Note(note);
        int uid = card.GetComponent<HandCard>().Uid;
        yield return new WaitUntil(() => battle.IsQueued(uid));
    }
}
