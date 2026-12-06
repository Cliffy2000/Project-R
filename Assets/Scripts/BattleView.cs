// The battle screen (the web version's main.js and ui.js): shows a Combat and turns the
// player's input into its actions. Every rule is in Combat and the data files; the parts
// that move are BattleScene (the field), HpBar, BattleFx (the hit timeline and Combo),
// Board (played cards) and HandCard (the pointer on a hand card).
//
// The hand: hover a card to lift it and preview its damage; drag it out of the hand to play
// it (it drops onto the table where you let go), or onto the discard area to throw it;
// right-click to queue it ("Play sequence" flies the queued cards to the middle of the
// screen and plays them in order); left-click to zoom it, with its tags and keywords
// beside it. A card's numbers show what it would really deal if played next.
//
// Opened from a battle pin (Open), it fades in over the map and fades out back to it. In a
// test scene (startLocation set) it starts by itself and starts again instead of leaving.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class BattleView : MonoBehaviour
{
    [Header("Data")]
    [Tooltip("In the scene: the game data, and the progress a cleared location is marked in (none in a test scene).")]
    [SerializeField] GameDataSource data;
    [SerializeField] Progress progress;
    [Tooltip("Card pictures, each named after its card's id.")]
    [SerializeField] Sprite[] pictures;
    [Tooltip("Battle backgrounds, each named as in its location's backdrop.")]
    [SerializeField] Sprite[] backdrops;
    [SerializeField] CardView cardPrefab;

    [Header("Test")]
    [Tooltip("A location id: the fight starts by itself in Play mode (test scenes). Empty in the game.")]
    [SerializeField] string startLocation;
    [Tooltip("A deck id (Data/decks.json); empty: the first deck.")]
    [SerializeField] string deck;
    [Tooltip("Relic ids owned from the start (for testing).")]
    [SerializeField] string[] startRelics = Array.Empty<string>();

    [Header("Parts")]
    [SerializeField] CanvasGroup group;
    [SerializeField] BattleScene scene;
    [SerializeField] HpBar hpBar;
    [SerializeField] BattleFx fx;
    [SerializeField] Board board;
    [SerializeField] Image backdrop;
    [Tooltip("The speech bubbles over the party (Talk).")]
    [SerializeField] SpeechBubbles bubbles;
    [Tooltip("A gray layer over the dock (the hand and the side panels): shown, it blocks them (LockDock).")]
    [SerializeField] CanvasGroup dockLock;
    [Tooltip("The left panel's box (turn, actions, draw pile) and its draw pile View button, for the tutorial to point at.")]
    [SerializeField] RectTransform leftPanel;
    [SerializeField] RectTransform drawPileButton;
    [Tooltip("The right panel's box (discard area, discard pile, end turn) and its discard pile View button.")]
    [SerializeField] RectTransform rightPanel;
    [SerializeField] RectTransform discardPileButton;
    [SerializeField] LocalizedText waveLabel;
    [SerializeField] LocalizedText enemyName;
    [SerializeField] TMP_Text turnValue;
    [SerializeField] RectTransform pips;
    [SerializeField] RectTransform drawPile;
    [SerializeField] TMP_Text drawCount;
    [SerializeField] TMP_Text discardCount;
    [SerializeField] CanvasGroup discardZoneGroup;
    [SerializeField] RectTransform discardZone;
    [SerializeField] UIShape discardZoneShape;
    [SerializeField] LocalizedText discardsLeft;
    [Tooltip("Play sequence and Discard selected, above the hand: shown while cards are queued.")]
    [SerializeField] GameObject queueButtons;
    [Tooltip("A screen-wide click catcher under the buttons and the zoomed card: shown while a card is zoomed, a click on it closes the zoom.")]
    [SerializeField] GameObject zoomCatcher;
    [Tooltip("How see-through the queue buttons are while a card is zoomed.")]
    [SerializeField, Range(0f, 1f)] float zoomQueueAlpha = 0.25f;
    [SerializeField] Button playSequence;
    [SerializeField] Button discardSelected;
    [SerializeField] LocalizedText discardSelectedLabel;
    [SerializeField] Button endTurn;
    [SerializeField] UIShape endTurnBackground;
    [SerializeField] UIShape endTurnBorder;
    [SerializeField] TMP_Text endTurnLabel;
    [SerializeField] CanvasGroup hudLeft;
    [SerializeField] CanvasGroup hudSide;
    [SerializeField] RectTransform hand;
    [SerializeField] CanvasGroup handGroup;
    [Tooltip("The panel the View buttons open to show a pile (the card gallery prefab).")]
    [SerializeField] CardGallery pileViewPrefab;
    [Tooltip("Where a dragged card flies (over everything).")]
    [SerializeField] RectTransform dragLayer;
    [SerializeField] TMP_FontAsset regularFont;
    [SerializeField] TMP_FontAsset boldFont;

    [Header("The shop between waves")]
    [SerializeField] ShopView shopView;

    [Header("Result panel")]
    [SerializeField] CanvasGroup overlay;
    [SerializeField] TMP_Text eyebrow;
    [SerializeField] TMP_Text title;
    [SerializeField] TMP_Text body;
    [SerializeField] RectTransform lines;
    [Tooltip("A reward line (copied); the total line has a rule above it.")]
    [SerializeField] RectTransform lineTemplate;
    [SerializeField] RectTransform totalTemplate;
    [SerializeField] TMP_Text overlayButtonLabel;

    [Header("Top bar (in the scene's top canvas)")]
    [SerializeField] GameObject tokensPill;
    [SerializeField] TMP_Text tokensCount;

    [Header("Hand (pixels, seconds)")]
    [SerializeField] float cardWidth = 168.75f;
    [SerializeField] float cardGap = 11.25f;
    [SerializeField] float hoverLift = 13.5f;
    [SerializeField] float selectedLift = 20.25f;
    [SerializeField] float selectedHoverLift = 24.75f;
    [SerializeField] float zoomLift = 27f;
    [SerializeField] float zoomScale = 1.85f;
    [SerializeField] float zoomOthersScale = 0.9f;
    [SerializeField] float zoomOthersAlpha = 0.8f;
    [SerializeField] float unplayableAlpha = 0.5f;
    [SerializeField] float cardTime = 0.18f;
    [SerializeField] float drawTime = 0.36f;
    [SerializeField] float drawStagger = 0.07f;
    [SerializeField] float returnTime = 0.22f;
    [Tooltip("Pixels a press must move before it becomes a drag.")]
    [SerializeField] int dragThreshold = 7;
    [Tooltip("A drop this close around the hand still counts as the hand.")]
    [SerializeField] float handMargin = 9f;
    [SerializeField] float sequenceBeat = 0.1f;
    [Tooltip("After a discard, the replacement is drawn this long after the throw starts.")]
    [SerializeField] float discardDrawDelay = 0.12f;
    [Tooltip("A sequence card's spot: the screen's centre, this high (fraction from the top), jittered up to this much.")]
    [SerializeField] float sequenceHeight = 0.45f;
    [SerializeField] Vector2 sequenceSpread = new Vector2(78.75f, 45f);

    [Header("Card shadows (y, blur, alpha)")]
    [SerializeField] Vector3 restShadow = new Vector3(4.5f, 12.4f, 0.28f);
    [SerializeField] Vector3 hoverShadow = new Vector3(9f, 18f, 0.32f);
    [SerializeField] Vector3 zoomShadow = new Vector3(13.5f, 24.75f, 0.38f);
    // A dragged or flying card's shadow is the Board's (lifted).

    [Header("Screen (seconds)")]
    [SerializeField] float fadeInTime = 0.36f;
    [SerializeField] float fadeOutTime = 0.18f;
    [SerializeField] float overlayFadeTime = 0.25f;
    [Tooltip("While the party walks: the hand slides down this far and fades; the side panels dim.")]
    [SerializeField] float walkHandDrop = 45f;
    [SerializeField] float walkFadeTime = 0.3f;
    [SerializeField] float walkMoveTime = 0.4f;
    [SerializeField] float walkSideAlpha = 0.4f;
    [SerializeField] float disabledAlpha = 0.4f;

    [Header("Colors")]
    [SerializeField] Color accent = Hex("#f2a65a");
    [SerializeField] Color accentSoft = Hex("#f2a65a47");
    [SerializeField] Color accentInk = Hex("#1b1208");
    [SerializeField] Color text = Hex("#ecebe8");
    [SerializeField] Color muted = Hex("#a3a8b0");
    [SerializeField] Color pipEmptyBorder = Hex("#ffffff38");
    [SerializeField] Color panel = Hex("#3d4245");
    [Tooltip("The zoomed card's side panel: its text size (a fraction of a tenth of the card's width).")]
    [SerializeField] float keywordBoxTextSize = 0.56f;
    [Tooltip("The side panel's tags and keyword explanations: Segoe UI Regular with a lighter Chinese weight (PuHuiTi Light) behind it.")]
    [SerializeField] TMP_FontAsset keywordBoxTextFont;
    [SerializeField] Color panelLine = Hex("#ffffff14");

    // One card in the hand: its view and where it's heading (CSS transitions).
    sealed class Slot
    {
        public CardView View;
        public RectTransform Rect;
        public CanvasGroup Group;
        public HandCard Input;
        public int Uid;
        public float X;
        public Ease Lift, Scale, Alpha;
        public float DrawStart = -1f; // a card flying in from the deck
        public Vector2 DrawFrom;
        public int FaceVersion = -1, FaceOrder = -1; // what its numbers were worked out for
    }

    struct Ease
    {
        public float From, To, Start, Time;
        public float Value(float now) => Time <= 0f || now >= Start + Time ? To : Mathf.LerpUnclamped(From, To, WorldMap.FadeEase((now - Start) / Time));
        public bool Moving(float now) => Time > 0f && now < Start + Time;
        public void Set(float to, float now, float time)
        {
            if (Mathf.Approximately(to, To)) return;
            From = Value(now); To = to; Start = now; Time = time;
        }
        public void Jump(float to) { From = To = to; Time = 0f; }
    }

    GameData _data;
    Combat _combat;
    Shop _shop;
    int _shopWave; // the wave the shop's offers were rolled after
    string _location;
    readonly List<Slot> _slots = new();
    readonly List<int> _selection = new(); // queued card uids, in play order
    readonly HashSet<int> _shown = new();   // uids on screen, to fly in the ones just drawn
    readonly HashSet<int> _lifted = new();  // uids whose copy is out of the hand
    readonly HashSet<int> _left = new();    // uids an action just played or threw (they may be back already)
    bool _busy, _walking, _holdOverlay;
    float _fxEnd; // when the last action's effects have played out (the next card waits)
    int _landingCost;   // actions of dropped cards still settling
    int _zoom, _hover;  // uids (0: none)
    CardView _dragGhost;
    int _dragUid;
    Vector2 _dragOffset, _dragHome;
    bool _overZone;
    RectTransform _keywordPanel;
    string _overlayShown = "", _overlaySounded = "";
    Ease _walkFade, _walkMove, _sideFade;
    Color _leftColor, _zoneFill, _zoneBorder;
    CardGallery _pileView;
    readonly System.Random _jitter = new();

    // ---------- Opening and closing ----------

    void Awake()
    {
        _data = data.Data;
        fx.Bind(_data);
        foreach (var v in hand.GetComponentsInChildren<CardView>(true)) AddSlot(v);
        board.Arrived += Chrome;
        board.Released += ReleaseGhost;
        board.Idle += Chrome;
        _leftColor = discardsLeft.GetComponent<TMP_Text>().color;
        _zoneFill = discardZoneShape.FillColor;
        _zoneBorder = discardZoneShape.BorderColor;
        eyebrow.fontStyle |= FontStyles.UpperCase;
        lineTemplate.gameObject.SetActive(false);
        totalTemplate.gameObject.SetActive(false);
        overlay.gameObject.SetActive(false);
        _walkFade.Jump(1f); _sideFade.Jump(1f); _walkMove.Jump(0f);
        _handY = hand.anchoredPosition.y;
    }

    void OnEnable()
    {
        Language.Changed += Refresh;
        if (EventSystem.current != null) EventSystem.current.pixelDragThreshold = dragThreshold;
    }

    void OnDisable()
    {
        Language.Changed -= Refresh;
        if (tokensPill != null) tokensPill.SetActive(false);
    }

    void Start()
    {
        CheckText();
        if (!string.IsNullOrEmpty(startLocation)) Begin(startLocation);
    }

    // Hooked to a battle pin: fight that location's waves.
    public void Open(string location)
    {
        if (_combat != null && gameObject.activeSelf) return;
        gameObject.SetActive(true);
        Begin(location);
        StartCoroutine(Fade(0f, 1f, fadeInTime));
    }

    void Begin(string location)
    {
        StopAllCoroutines();
        board.ResetBoard();
        fx.ResetFx();
        _location = location;
        var loc = _data.Locations[location];
        // A fight with a fixed deck always uses it, drawn in its listed order.
        string deckId = loc.FixedDeck ?? (string.IsNullOrEmpty(deck) ? _data.DeckOrder[0] : deck);
        _combat = new Combat(_data, _data.Decks[deckId].Select(id => (id, false)), loc.Waves, startRelics,
            shuffle: loc.FixedDeck == null, waveOrders: loc.FixedDeck != null && _data.DeckWaveOrders.TryGetValue(deckId, out var orders) ? orders : null);
        _shop = new Shop(_combat, _data.DeckDirections[deckId], loc.RelicSlots); // its changes last this location
        _shopWave = -1;
        shopView.Hide();
        _selection.Clear();
        _shown.Clear();
        _lifted.Clear();
        _busy = _walking = false;
        _landingCost = 0;
        _zoom = _hover = 0;
        Allowed = HandActions.All;
        CardsPlayed = CardsDiscarded = 0;
        _overlayShown = "";
        overlay.gameObject.SetActive(false);
        var art = backdrops.FirstOrDefault(b => b != null && b.name == loc.Backdrop);
        if (art != null) backdrop.sprite = art;
        waveLabel.SetValue("location", $"@locations.{location}.name");
        scene.Setup(loc.Waves);
        if (tokensPill != null) tokensPill.SetActive(true);
        group.alpha = 1f;
        Redraw(_combat.Start());
    }

    IEnumerator Fade(float from, float to, float time)
    {
        group.blocksRaycasts = false;
        yield return WorldMap.Fade(new[] { group }, from, to, time);
        group.blocksRaycasts = to > 0f;
    }

    IEnumerator Leave()
    {
        yield return Fade(1f, 0f, fadeOutTime);
        _combat = null;
        gameObject.SetActive(false);
    }

    // ---------- Input: buttons ----------

    public void PlaySequence()
    {
        if (_busy || _selection.Count == 0) return;
        StartCoroutine(PlaySequenceRoutine());
    }

    IEnumerator PlaySequenceRoutine()
    {
        var c = _combat;
        hpBar.Freeze(Mathf.Min(c.EnemyHp, c.PreviewDamage(_selection.Where(u => CardOf(u) != null).ToList())), hold: true);
        _busy = true;
        Redraw();
        _zoom = 0;
        foreach (int uid in _selection.ToList())
        {
            if (c.State != Combat.Phase.Fighting) break;
            var card = CardOf(uid);
            var slot = SlotOf(uid);
            if (card == null || slot == null || !c.CanPlay(card)) continue;
            // Fly to a spot near the centre, keeping its order number, and play there.
            var ghost = Lift(slot);
            int u = uid;
            yield return board.StartCoroutine(board.Place(ghost, SequenceSpot(), () => Redraw(c.Play(u))));
            while (Time.time < _fxEnd) yield return null; // the card's effects play out first
            yield return new WaitForSeconds(sequenceBeat);
        }
        _selection.Clear();
        _busy = false;
        hpBar.Release(); // the played preview clears once its last hits have landed
        Redraw();
    }

    public void DiscardSelected()
    {
        var uids = _selection.Where(u => CardOf(u) != null && SlotOf(u) != null).ToList();
        if (_busy || !_combat.CanDiscard(uids.Count)) return;
        board.Toss(uids.Select(u => Lift(SlotOf(u))).ToList());
        _selection.Clear();
        _zoom = 0;
        StartCoroutine(RedrawAfter(discardDrawDelay, _combat.Discard(uids)));
    }

    // Shows an action's result once the thrown cards have had their moment: the new cards
    // fly in after the old ones are on their way (a discard) or in the pile (a turn's end).
    IEnumerator RedrawAfter(float delay, List<Combat.Event> events)
    {
        _busy = true;
        Chrome();
        yield return new WaitForSeconds(delay);
        _busy = false;
        Redraw(events);
    }

    public void EndTurn()
    {
        var c = _combat;
        if (_busy || c.State != Combat.Phase.Fighting) return;
        // Unplayed cards go to the discard pile (unless this was the last turn); the next hand
        // is drawn once they've landed there.
        var thrown = c.Turn < c.TurnsInWave
            ? c.Hand.Select(card => SlotOf(card.Uid)).Where(s => s != null).Select(Lift).ToList()
            : new List<CardView>();
        board.Toss(thrown);
        _selection.Clear();
        _zoom = 0;
        var events = c.EndTurn();
        if (thrown.Count > 0) StartCoroutine(RedrawAfter(board.TossTime(thrown.Count), events));
        else Redraw(events);
    }

    // The result panel's button: the next wave (the party walks there), or back to the map.
    public void OverlayButton()
    {
        if (_combat.State == Combat.Phase.Between) StartCoroutine(Continue());
        else ReturnToMap();
    }

    IEnumerator Continue()
    {
        _combat.NextWave();
        _walking = true;
        Redraw();
        yield return scene.WalkTo(_combat.WaveIndex);
        _walking = false;
        Chrome();
    }

    void ReturnToMap()
    {
        _selection.Clear();
        _busy = _walking = false;
        board.ResetBoard();
        if (!string.IsNullOrEmpty(startLocation)) Begin(startLocation);
        else StartCoroutine(Leave());
    }

    // A location is being fought (until the battle has faded out after leaving it).
    public bool InFight => _combat != null && isActiveAndEnabled;

    // Whether a card is zoomed in (left-clicked).
    public bool Zoomed => _zoom != 0;

    // The zoomed card and its side panel (tags and keywords), or nothing.
    public RectTransform[] ZoomedCard
    {
        get
        {
            var s = _zoom != 0 ? SlotOf(_zoom) : null;
            if (s == null) return Array.Empty<RectTransform>();
            return _keywordPanel != null ? new[] { s.Rect, _keywordPanel } : new[] { s.Rect };
        }
    }

    // What the player may do with the hand's cards (the tutorial narrows it; a new fight allows all).
    [Flags] public enum HandActions { None = 0, Zoom = 1, Queue = 2, Play = 4, Throw = 8, All = Zoom | Queue | Play | Throw }
    public HandActions Allowed { get; set; } = HandActions.All;

    // Cards played from the hand so far this fight.
    public int CardsPlayed { get; private set; }

    // Whether a card is being dragged.
    public bool Dragging => _dragGhost != null;

    // The shop between waves.
    public ShopView Shop => shopView;

    // The play sequence: whether a card (by its HandCard's uid) is in it, how many are, the
    // buttons that play or discard it, and whether something is still playing out.
    public bool IsQueued(int uid) => _selection.Contains(uid);
    public int Queued => _selection.Count;
    public RectTransform PlaySequenceButton => (RectTransform)queueButtons.transform.Find("PlaySequence");
    public RectTransform DiscardSequenceButton => (RectTransform)queueButtons.transform.Find("DiscardSelected");
    public bool Busy => _busy || _walking;

    public RectTransform LeftPanel => leftPanel;
    public RectTransform DrawPileButton => drawPileButton;
    public RectTransform RightPanel => rightPanel;
    public RectTransform DiscardPileButton => discardPileButton;
    public RectTransform DiscardZone => discardZone;

    // Cards dragged onto the discard area so far this fight.
    public int CardsDiscarded { get; private set; }

    // Whether a pile (the draw pile or the discard pile) is open, and that view's panel.
    public bool PileOpen => _pileView != null && _pileView.gameObject.activeSelf;
    public RectTransform PilePanel => _pileView != null ? (RectTransform)_pileView.transform.Find("Panel") : null;

    // The hand's cards on screen, left to right.
    public RectTransform[] HandCards => _slots.Where(s => s.Rect.gameObject.activeSelf).Select(s => s.Rect).OrderBy(r => r.position.x).ToArray();

    // The leftmost card in the hand with this card id (as in Data/cards.json), or null.
    public RectTransform HandCardOf(string id) => _combat == null ? null : HandCards.FirstOrDefault(r =>
    {
        int uid = r.GetComponent<HandCard>().Uid;
        return _combat.Hand.Any(c => c.Uid == uid && c.Def.Id == id);
    });

    // The elf's Fervor gauge on screen.
    public RectTransform FervorGauge => fx.FervorGauge;

    // Grays out the dock (the hand and the side panels) and blocks it, or lifts that; with
    // gray off it only blocks it (everything stays as it looks). With the battle closed it
    // changes at once.
    public void LockDock(bool locked, bool gray = true)
    {
        dockLock.blocksRaycasts = locked;
        float from = dockLock.alpha, to = locked && gray ? 1f : 0f;
        if (!isActiveAndEnabled) { dockLock.alpha = to; return; }
        StartCoroutine(WorldMap.Animate(overlayFadeTime, WorldMap.FadeEase, k => dockLock.alpha = Mathf.Lerp(from, to, k)));
    }

    // Plays a bubbles conversation (an id in Data/dialogue.json) over the party, during a fight.
    public void Talk(string id, System.Action done = null)
    {
        if (!InFight || !data.Data.Dialogues.TryGetValue(id, out var def) || !def.Bubbles)
        {
            Debug.LogError($"[Battle] can't talk \"{id}\": not in a fight, or not a bubbles conversation in Data/dialogue.json", this);
            done?.Invoke();
            return;
        }
        bubbles.Play(def, done);
    }

    // The settings menu's give-up: leave the fight now, the location still uncleared.
    public void GiveUp()
    {
        if (!InFight) return;
        StopAllCoroutines();
        ReturnToMap();
    }

    // The View buttons: the cards in the draw pile (sorted as the card list is, so it never
    // shows what comes next) or in the discard pile (in the order they went there).
    public void ViewDeck()
    {
        var order = _data.CardList.Select((d, i) => (d.Id, i)).ToDictionary(x => x.Id, x => x.i);
        ShowPile("hud.drawPile", _combat.DrawPile.Select(c => c.Def).OrderBy(d => order[d.Id]).ThenBy(d => d.Upgraded).ToList());
    }

    public void ViewDiscard() => ShowPile("hud.discardPile", _combat.DiscardPile.Select(c => c.Def).ToList());

    void ShowPile(string titleKey, List<CardDef> cards)
    {
        if (_combat == null) return;
        if (_pileView == null)
        {
            _pileView = Instantiate(pileViewPrefab, transform);
            _pileView.name = "Pile";
            // Inside the battle's canvas it no longer fills the screen by itself: stretch it (and so its backdrop).
            var r = (RectTransform)_pileView.transform;
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.sizeDelta = Vector2.zero; r.anchoredPosition = Vector2.zero;
            var canvas = _pileView.GetComponent<Canvas>();
            if (canvas != null) { canvas.overrideSorting = true; canvas.sortingOrder = 50; }
        }
        _pileView.transform.SetAsLastSibling();
        _pileView.ShowCards(titleKey, cards, pictures);
    }

    // ---------- Input: the hand (from HandCard) ----------

    public void HoverCard(int uid, bool on)
    {
        if (_dragGhost != null) return; // while dragging, the dragged card is the preview
        if (on) _hover = uid;
        else if (_hover == uid) _hover = 0;
        Chrome();
        AimSlots();
    }

    // Right click queues cards, in order. The queue can't cost more than the actions left.
    public void ToggleCard(int uid)
    {
        var c = _combat;
        if (_busy || c.State != Combat.Phase.Fighting || CardOf(uid) == null || (Allowed & HandActions.Queue) == 0) return;
        if (!_selection.Remove(uid))
        {
            int queued = _selection.Sum(u => c.Cost(CardOf(u)));
            if (queued + c.Cost(CardOf(uid)) > c.Actions - _landingCost) return;
            _selection.Add(uid);
        }
        Redraw();
    }

    // Left click (without dragging) enlarges a card; clicking it again shrinks it back. While
    // one is zoomed the rest of the hand and the queue buttons can't be used: a click anywhere
    // that isn't a button (the catcher) closes the zoom.
    public void ZoomCard(int uid)
    {
        if (_busy || (Allowed & HandActions.Zoom) == 0) return;
        _zoom = _zoom == uid ? 0 : uid;
        Redraw();
    }

    // Hooked to the zoom catcher (any mouse button).
    public void CloseZoom()
    {
        if (_zoom == 0) return;
        _zoom = 0;
        Redraw();
    }

    public void BeginDrag(int uid, Vector2 press, Vector2 screen)
    {
        var slot = SlotOf(uid);
        if (_busy || _combat.State != Combat.Phase.Fighting || slot == null || _dragGhost != null || _zoom != 0) return;
        if ((Allowed & (HandActions.Play | HandActions.Throw)) == 0) return;
        // The grab point, scaled onto the normal-size copy (the card may be zoomed or shrunk).
        var r = slot.Rect;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(r, press, null, out var inCard);
        var center = r.rect.center;
        _dragOffset = (inCard - center) * 1f;
        _dragGhost = Lift(slot);
        _dragGhost.transform.SetParent(dragLayer, true);
        _dragHome = ((RectTransform)_dragGhost.transform).anchoredPosition;
        board.LiftCard(_dragGhost);
        _dragUid = uid;
        _hover = uid;
        handGroup.blocksRaycasts = false;
        Chrome(); // the dragged card previews its damage
        Drag(screen);
    }

    public void Drag(Vector2 screen)
    {
        if (_dragGhost == null) return;
        ((RectTransform)_dragGhost.transform).anchoredPosition = ToLayer(screen) - _dragOffset;
        bool over = InZone(screen);
        if (over != _overZone) { _overZone = over; DrawZone(); }
    }

    public void EndDrag(Vector2 screen)
    {
        if (_dragGhost == null) return;
        var ghost = _dragGhost;
        int uid = _dragUid;
        _dragGhost = null;
        _dragUid = 0;
        _overZone = false;
        _hover = 0;
        DrawZone();
        bool taken = InZone(screen)
            ? (Allowed & HandActions.Throw) != 0 && DiscardDrop(uid, ghost)
            : OutsideHand(screen) && (Allowed & HandActions.Play) != 0 && Drop(uid, ghost);
        if (taken) { if (InZone(screen)) CardsDiscarded++; else CardsPlayed++; }
        if (!taken) { StartCoroutine(FlyHome(ghost, uid)); Redraw(); }
        else Chrome(); // the hand redraws when the play lands or the discard's draw comes
    }

    // Released over the hand (or refused): the copy flies back into its slot.
    IEnumerator FlyHome(CardView ghost, int uid)
    {
        var r = (RectTransform)ghost.transform;
        Vector2 from = r.anchoredPosition;
        var slot = SlotOf(uid);
        Vector2 home = slot != null ? SlotCenter(slot) : _dragHome;
        float scale = r.localScale.x;
        yield return WorldMap.Animate(returnTime, WorldMap.FadeEase, k =>
        {
            r.anchoredPosition = Vector2.LerpUnclamped(from, home, k);
            r.localScale = Vector3.one * Mathf.Lerp(scale, 1f, k); // set back down in the hand
        });
        yield return new WaitForSeconds(0.02f);
        ReleaseGhost(ghost);
        _lifted.Remove(uid);
        AimSlots();
    }

    // Dropped outside the hand: play it where it was let go.
    bool Drop(int uid, CardView ghost)
    {
        var c = _combat;
        var card = CardOf(uid);
        if (_busy || card == null) return false;
        int cost = c.Cost(card);
        if (!c.CanPlay(card) || c.Actions - _landingCost < cost) { Sfx.Play("denied"); return false; }
        _landingCost += cost;
        _zoom = 0;
        // The card's previewed damage drains away with the health as its hits land.
        hpBar.Freeze(Mathf.Min(c.EnemyHp, c.PreviewDamage(new[] { uid })));
        ghost.SetOrder(0); // played on its own, not as part of the queue
        RemoveKeywordPanel(ghost.transform);
        board.StartCoroutine(board.Place(ghost, null, () =>
        {
            _landingCost -= cost;
            Redraw(c.Play(uid));
            StartCoroutine(HoldForFx());
        }));
        return true;
    }

    // A card played on its own: nothing else can be played until its effects have played out.
    IEnumerator HoldForFx()
    {
        if (Time.time >= _fxEnd || _busy) yield break;
        _busy = true;
        Chrome();
        while (Time.time < _fxEnd) yield return null;
        _busy = false;
        Redraw();
    }

    // Dropped on the discard area: throw it (uses a discard) and draw a replacement.
    bool DiscardDrop(int uid, CardView ghost)
    {
        if (_busy || CardOf(uid) == null || !_combat.CanDiscard()) return false;
        _selection.Remove(uid);
        if (_zoom == uid) _zoom = 0;
        board.Toss(new List<CardView> { ghost });
        StartCoroutine(RedrawAfter(discardDrawDelay, _combat.Discard(new[] { uid })));
        return true;
    }

    bool InZone(Vector2 screen) => RectTransformUtility.RectangleContainsScreenPoint(discardZone, screen, null);

    // A drop beyond the hand plays the card (a little margin around it still counts as the hand).
    bool OutsideHand(Vector2 screen)
    {
        if (_slots.All(s => !s.Rect.gameObject.activeSelf)) return true;
        float left = float.MaxValue, right = float.MinValue, top = float.MinValue, bottom = float.MaxValue;
        foreach (var s in _slots)
        {
            if (!s.Rect.gameObject.activeSelf) continue;
            var corners = new Vector3[4];
            s.Rect.GetWorldCorners(corners);
            foreach (var p in corners) { left = Mathf.Min(left, p.x); right = Mathf.Max(right, p.x); bottom = Mathf.Min(bottom, p.y); top = Mathf.Max(top, p.y); }
        }
        return screen.x < left - handMargin || screen.x > right + handMargin || screen.y < bottom - handMargin || screen.y > top + handMargin;
    }

    // ---------- Updating ----------

    // After every action: its events play, then everything redraws (web main.js update()).
    void Redraw(List<Combat.Event> events)
    {
        if (_combat == null) return;
        if (events != null)
            foreach (var e in events)
                if ((e.Kind == Combat.EventKind.Play || e.Kind == Combat.EventKind.Discard) && e.Card != null)
                {
                    _lifted.Remove(e.Card.Uid);
                    _left.Add(e.Card.Uid);
                }
        if (!_busy) PruneSelection();
        if (_combat.State == Combat.Phase.Cleared && progress != null) progress.Clear(_location);
        // Hits are scheduled before drawing, so the health bar knows they're on the way.
        bool played = events != null && events.Count > 0;
        if (played) _fxEnd = Mathf.Max(_fxEnd, Time.time + fx.Play(events, _combat.WaveIndex));
        // The wave's panel and the beaten enemy's fade wait for the effects to play out.
        _holdOverlay = _busy || board.Active || Time.time < _fxEnd;
        scene.Sync(_combat, Mathf.Max(0f, _fxEnd - Time.time));
        if (!played)
        {
            fx.ShowCombo(_combat.Combo, _combat.ComboKeyword, pop: false);
            fx.ShowFervor(_combat.Fervor, _combat.FervorPoints, animate: false);
        }
        // While a sequence fires the hand keeps its layout, so each queued card rises from where it sat.
        if (_busy) Chrome();
        else { DrawHand(); Chrome(); }
    }

    void Redraw() => Redraw(null);
    void Refresh() { if (_combat != null) Redraw(null); }

    // Drop queued or zoomed cards that left the hand; trim the queue to the actions left.
    void PruneSelection()
    {
        var c = _combat;
        _selection.RemoveAll(u => CardOf(u) == null);
        while (_selection.Count > 0 && _selection.Sum(u => c.Cost(CardOf(u))) > c.Actions - _landingCost) _selection.RemoveAt(_selection.Count - 1);
        if (_zoom != 0 && CardOf(_zoom) == null) _zoom = 0;
        if (_hover != 0 && CardOf(_hover) == null) _hover = 0;
    }

    // Per frame: the hand's eased motion, the walk's fades.
    void LateUpdate()
    {
        if (_combat == null) return;
        float now = Time.time;
        foreach (var s in _slots)
        {
            if (!s.Rect.gameObject.activeSelf) continue;
            float lift = s.Lift.Value(now), scale = s.Scale.Value(now), alpha = s.Alpha.Value(now);
            var pos = new Vector2(s.X, lift);
            if (s.DrawStart >= 0f)
            {
                float k = (now - s.DrawStart) / drawTime;
                if (k < 0f) alpha = 0f; // waiting its turn (fill: backwards)
                else if (k < 1f)
                {
                    float e = WorldMap.FadeEase(k);
                    pos += s.DrawFrom * (1f - e);
                    scale *= Mathf.Lerp(0.2f, 1f, e);
                    alpha *= e;
                }
                else s.DrawStart = -1f;
            }
            // Set only what changed, so a still hand doesn't rebuild its canvas every frame.
            if (s.Rect.anchoredPosition != pos) s.Rect.anchoredPosition = pos;
            var sc = Vector3.one * scale;
            if (s.Rect.localScale != sc) s.Rect.localScale = sc;
            if (!Mathf.Approximately(s.Group.alpha, alpha)) s.Group.alpha = alpha;
        }
        float walk = _walkFade.Value(now), side = _sideFade.Value(now);
        if (!Mathf.Approximately(handGroup.alpha, walk)) handGroup.alpha = walk;
        var handPos = new Vector2(hand.anchoredPosition.x, _handY - _walkMove.Value(now));
        if (hand.anchoredPosition != handPos) hand.anchoredPosition = handPos;
        if (!Mathf.Approximately(hudLeft.alpha, side)) hudLeft.alpha = hudSide.alpha = side;
    }

    float _handY;

    // ---------- Drawing: the hand ----------

    Slot AddSlot(CardView view)
    {
        var r = (RectTransform)view.transform;
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0f);
        r.pivot = new Vector2(0.5f, 0f); // grows and shrinks from its bottom edge (CSS transform-origin 50% 100%)
        var input = view.GetComponent<HandCard>();
        if (input == null) input = view.gameObject.AddComponent<HandCard>();
        input.View = this;
        var g = view.GetComponent<CanvasGroup>();
        if (g == null) g = view.gameObject.AddComponent<CanvasGroup>();
        var s = new Slot { View = view, Rect = r, Group = g, Input = input };
        s.Scale.Jump(1f); s.Alpha.Jump(1f);
        view.gameObject.SetActive(false);
        _slots.Add(s);
        return s;
    }

    // Each card keeps the slot showing it (only new cards get a slot and a face), so a card
    // leaving the hand doesn't rebuild the ones after it.
    void DrawHand()
    {
        var c = _combat;
        var cardsInHand = c.Hand;
        _lifted.RemoveWhere(u => CardOf(u) == null);
        var inHand = new HashSet<int>(cardsInHand.Select(h => h.Uid));
        var free = new Stack<Slot>();
        var byUid = new Dictionary<int, Slot>();
        // A card that left and came straight back (thrown, then drawn again after the reshuffle)
        // is a new card in the hand: a fresh slot, flying in from the deck.
        foreach (int uid in _left) _shown.Remove(uid);
        foreach (var s in _slots)
        {
            if (s.Uid != 0 && inHand.Contains(s.Uid) && !_left.Contains(s.Uid)) { byUid[s.Uid] = s; continue; }
            s.Uid = s.Input.Uid = 0;
            s.Rect.gameObject.SetActive(false);
            free.Push(s);
        }
        float total = cardsInHand.Count * cardWidth + Mathf.Max(0, cardsInHand.Count - 1) * cardGap;
        var added = new List<Slot>();
        for (int i = 0; i < cardsInHand.Count; i++)
        {
            var card = cardsInHand[i];
            if (!byUid.TryGetValue(card.Uid, out var s))
            {
                if (free.Count == 0) free.Push(AddSlot(Instantiate(cardPrefab, hand)));
                s = free.Pop();
                var def = card.Def;
                s.Uid = s.Input.Uid = card.Uid;
                s.View.Show(def.Id, def.Owner, def.Rarity, Picture(def.Id), def.Cost, def.Upgraded, def.Numbers());
                s.Lift.Jump(0f); s.Scale.Jump(1f); s.Alpha.Jump(1f);
                s.DrawStart = -1f;
                s.FaceVersion = -1;
            }
            s.Rect.gameObject.SetActive(true);
            s.Rect.SetSiblingIndex(i);
            s.X = -total / 2f + cardWidth / 2f + i * (cardWidth + cardGap);
            FaceSlot(s, card);
            if (!_shown.Contains(card.Uid)) added.Add(s);
        }
        _shown.Clear();
        _shown.UnionWith(inHand);
        _left.Clear();

        // Cards new to the hand fly in from the deck, one after another.
        if (added.Count > 0)
        {
            Vector2 from = (Vector2)hand.InverseTransformPoint(drawPile.TransformPoint(drawPile.rect.center));
            for (int i = 0; i < added.Count; i++)
            {
                var s = added[i];
                s.DrawStart = Time.time + i * drawStagger;
                Sfx.Play("card_draw", delay: i * drawStagger, vary: 0.04f);
                s.DrawFrom = from - new Vector2(s.X, s.Rect.rect.height / 2f);
            }
        }
        DrawKeywordPanel();
        AimSlots();
    }

    // Where each card is heading: lifted when hovered or queued, the zoomed one big, the rest small.
    void AimSlots()
    {
        var c = _combat;
        float now = Time.time;
        bool hasZoom = _zoom != 0;
        foreach (var s in _slots)
        {
            if (s.Uid == 0) continue;
            var card = CardOf(s.Uid);
            if (card == null) continue;
            bool selected = _selection.Contains(s.Uid), hovered = _hover == s.Uid && _dragGhost == null, zoomed = _zoom == s.Uid;
            float lift = 0f, scale = 1f, alpha = c.CanPlay(card) || _busy ? 1f : unplayableAlpha;
            var shadow = restShadow;
            if (zoomed) { lift = zoomLift; scale = zoomScale; alpha = 1f; shadow = zoomShadow; }
            else if (hasZoom) { scale = zoomOthersScale; alpha = zoomOthersAlpha; }
            else
            {
                if (selected) lift = hovered ? selectedHoverLift : selectedLift;
                else if (hovered) lift = hoverLift;
                if (hovered) shadow = hoverShadow;
            }
            if (_lifted.Contains(s.Uid)) alpha = 0f;
            s.Lift.Set(lift, now, cardTime);
            s.Scale.Set(scale, now, cardTime);
            s.Alpha.Set(alpha, now, _lifted.Contains(s.Uid) ? 0f : 0.2f);
            if (_lifted.Contains(s.Uid)) s.Alpha.Jump(0f);
            s.View.SetShadow(shadow.x, shadow.y, shadow.z);
            s.Group.blocksRaycasts = !hasZoom || zoomed; // with a zoom, only the zoomed card takes clicks
            if (zoomed) s.Rect.SetAsLastSibling();
        }
    }

    // A hand card's face, worked out again only when the fight changed or its queue place did
    // (the live numbers need a simulated play, the slow part).
    void FaceSlot(Slot s, Combat.Card card)
    {
        int order = _selection.IndexOf(card.Uid) + 1;
        if (s.FaceVersion == _combat.Version && s.FaceOrder == order) return;
        Face(s.View, card, order);
        s.FaceVersion = _combat.Version;
        s.FaceOrder = order;
    }

    // A card's live numbers, cost, queue badge and outline.
    void Face(CardView view, Combat.Card card, int order)
    {
        view.ResetNumbers();
        foreach (var shown in _combat.PreviewShown(card)) view.SetNumber(shown.Key, shown.Value);
        view.SetCost(_combat.Cost(card));
        view.SetOrder(order);
        view.SetSelected(order > 0);
    }

    // A copy of a hand card at its spot on screen; the slot empties until the card resolves.
    CardView Lift(Slot s)
    {
        var card = CardOf(s.Uid);
        var def = card.Def;
        var ghost = TakeGhost();
        var r = (RectTransform)ghost.transform;
        ghost.name = "Card " + def.Id;
        ghost.Show(def.Id, def.Owner, def.Rarity, Picture(def.Id), def.Cost, def.Upgraded, def.Numbers());
        Face(ghost, card, _selection.IndexOf(s.Uid) + 1);
        ghost.SetSelected(false);
        ghost.SetShadow(restShadow.x, restShadow.y, restShadow.z);
        r.anchoredPosition = SlotCenter(s);
        _lifted.Add(s.Uid);
        s.Alpha.Jump(0f);
        s.Group.alpha = 0f;
        return ghost;
    }

    // Copies of hand cards for flying around, reused: a card that reaches the pile comes back here.
    readonly Stack<CardView> _ghosts = new();

    CardView TakeGhost()
    {
        CardView g;
        if (_ghosts.Count > 0) g = _ghosts.Pop();
        else
        {
            g = Instantiate(cardPrefab, dragLayer);
            g.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
        }
        var r = (RectTransform)g.transform;
        r.SetParent(dragLayer, false);
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
        r.localScale = Vector3.one;
        r.localRotation = Quaternion.identity;
        g.GetComponent<CanvasGroup>().alpha = 1f;
        RemoveKeywordPanel(g.transform);
        g.gameObject.SetActive(true);
        return g;
    }

    void ReleaseGhost(CardView g)
    {
        if (g == null) return;
        g.gameObject.SetActive(false);
        g.transform.SetParent(dragLayer, false);
        _ghosts.Push(g);
    }

    // A slot's resting centre, in the drag layer's space (a zoomed card's copy is normal size).
    Vector2 SlotCenter(Slot s)
    {
        var world = s.Rect.TransformPoint(new Vector3(0f, s.Rect.rect.height / 2f, 0f));
        return dragLayer.InverseTransformPoint(world);
    }

    Vector2 SequenceSpot()
    {
        float J(float r) => (float)(_jitter.NextDouble() * 2 - 1) * r;
        float h = dragLayer.rect.height;
        return new Vector2(J(sequenceSpread.x), h / 2f - h * sequenceHeight - J(sequenceSpread.y));
    }

    Vector2 ToLayer(Vector2 screen)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(dragLayer, screen, null, out var p);
        return p;
    }

    // ---------- Drawing: the zoomed card's side panel ----------

    // Beside a zoomed card: a box with its tags as chips, then one box per keyword in its text.
    void DrawKeywordPanel()
    {
        if (_keywordPanel != null) Destroy(_keywordPanel.gameObject);
        _keywordPanel = null;
        var s = _zoom != 0 ? SlotOf(_zoom) : null;
        var card = _zoom != 0 ? CardOf(_zoom) : null;
        if (s == null || card == null) return;
        var p = KeywordPanel(s.Rect, card.Def);
        // Flipped to the card's left if it would leave the screen.
        float rightEdge = 960f + s.X + (cardWidth / 2f + p.anchoredPosition.x - cardWidth + p.sizeDelta.x) * zoomScale;
        if (rightEdge > 1920f - 8f) p.anchoredPosition = new Vector2(-p.sizeDelta.x - (p.anchoredPosition.x - cardWidth), 0f);
        _keywordPanel = p;
    }

    // A card's tags and keywords, in a panel on the card's right (made inside the card, at its
    // normal size, so it scales with it). The shop's zoomed card uses it too.
    public RectTransform KeywordPanel(RectTransform card, CardDef def)
    {
        float em = cardWidth / 10f * keywordBoxTextSize; // the panel's font size
        var p = new GameObject("Keywords", typeof(RectTransform)).GetComponent<RectTransform>();
        p.SetParent(card, false);
        p.anchorMin = p.anchorMax = p.pivot = new Vector2(0f, 1f);
        float width = 12f * em;
        float y = 0f;

        // Tags: the owner, its own tags, its damage keywords (in keywords.json's order) and their
        // categories, then damage / support.
        var tags = new List<string> { def.Owner == CardView.Owner.Elf ? "elf" : "mage" };
        tags.AddRange(def.OwnTags.Where(t => t != def.Id));
        foreach (var k in _data.DamageKeywords.Values) if (def.Tags.Contains(k.Id)) tags.Add(k.Id);
        foreach (var k in _data.DamageKeywords.Values) if (def.Tags.Contains(k.Id)) tags.Add(k.Category);
        foreach (var k in new[] { "damage", "support" }) if (def.Tags.Contains(k)) tags.Add(k);
        y = TagBox(p, tags.Distinct().ToList(), width, em, y);

        // Every keyword its text names (Data/keywords.json).
        string all = Language.Get($"cards.{def.Id}.line1") + " " + Language.Get($"cards.{def.Id}.line2");
        foreach (var k in _data.KeywordIds)
        {
            string name = Language.Get($"keywords.{k}.name");
            if (all.IndexOf(name, StringComparison.OrdinalIgnoreCase) < 0) continue;
            y = KeywordBox(p, name, Language.Get($"keywords.{k}.text"), width, em, y + 0.45f * em);
        }
        p.sizeDelta = new Vector2(width, y);
        p.anchoredPosition = new Vector2(cardWidth + 0.6f * em, 0f);
        return p;
    }

    float TagBox(RectTransform parent, List<string> tags, float width, float em, float top)
    {
        float pad = 0.5f * em, chipEm = 0.9f * em, gap = 0.35f * em;
        var box = Box(parent, width, top);
        float x = pad, y = pad, rowH = 0f;
        foreach (var t in tags)
        {
            var chip = Shape("Tag", box, Hex("#ffffff1a"), 999f);
            var label = Text("Text", chip, Language.Get($"tag.{t}"), keywordBoxTextFont != null ? keywordBoxTextFont : regularFont, chipEm, Color.white, TextAlignmentOptions.Center);
            label.fontStyle |= FontStyles.UpperCase;
            label.characterSpacing = 6f;
            var size = label.GetPreferredValues();
            float w = size.x + 1.2f * chipEm, h = size.y + 0.3f * chipEm;
            if (x + w > width - pad && x > pad) { x = pad; y += rowH + gap; rowH = 0f; }
            Place(chip, x, y, w, h);
            Place(label.rectTransform, 0f, 0f, w, h, stretch: true);
            x += w + gap;
            rowH = Mathf.Max(rowH, h);
        }
        float height = y + rowH + pad;
        box.sizeDelta = new Vector2(width, height);
        return top + height;
    }

    float KeywordBox(RectTransform parent, string name, string explanation, float width, float em, float top)
    {
        float padY = 0.55f * em, padX = 0.65f * em;
        var box = Box(parent, width, top);
        var head = Text("Name", box, name, boldFont, 1.1f * em, accent, TextAlignmentOptions.TopLeft);
        float inner = width - padX * 2f;
        float headH = head.GetPreferredValues(name, inner, 0f).y;
        Place(head.rectTransform, padX, padY, inner, headH);
        var line = Text("Text", box, explanation, keywordBoxTextFont != null ? keywordBoxTextFont : regularFont, em, Color.white, TextAlignmentOptions.TopLeft);
        line.lineSpacing = 12f;
        float lineH = line.GetPreferredValues(explanation, inner, 0f).y;
        Place(line.rectTransform, padX, padY + headH + 0.2f * em, inner, lineH);
        float height = padY * 2f + headH + 0.2f * em + lineH;
        box.sizeDelta = new Vector2(width, height);
        return top + height;
    }

    RectTransform Box(RectTransform parent, float width, float top)
    {
        var b = Shape("Box", parent, panel, 0.6f * cardWidth / 10f * keywordBoxTextSize);
        b.GetComponent<UIShape>().BorderWidth = 1f;
        b.GetComponent<UIShape>().BorderColor = panelLine;
        Place(b, 0f, top, width, 0f);
        return b;
    }

    RectTransform Shape(string name, RectTransform parent, Color fill, float radius)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(UIShape));
        var r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        var s = go.GetComponent<UIShape>();
        s.material = discardZoneShape.material;
        s.FillColor = fill;
        s.Radius = radius;
        s.raycastTarget = false;
        return r;
    }

    TMP_Text Text(string name, RectTransform parent, string value, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        t.font = font;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.text = value;
        return t;
    }

    // Top-left placing inside a parent anchored at its top left.
    static void Place(RectTransform r, float x, float y, float w, float h, bool stretch = false)
    {
        if (stretch) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; return; }
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
        r.anchoredPosition = new Vector2(x, -y);
        r.sizeDelta = new Vector2(w, h);
    }

    static void RemoveKeywordPanel(Transform card)
    {
        var p = card.Find("Keywords");
        if (p != null) Destroy(p.gameObject);
    }

    // ---------- Drawing: everything else ----------

    void Chrome()
    {
        if (_combat == null || !Language.Ready) return;
        _holdOverlay = _busy || board.Active || Time.time < _fxEnd;
        DrawTop();
        DrawHud();
        DrawOverlay();
        AimSlots();
    }

    void DrawTop()
    {
        var c = _combat;
        waveLabel.SetValue("n", (c.WaveIndex + 1).ToString());
        waveLabel.SetValue("total", c.WaveCount.ToString());
        enemyName.Key = $"enemies.{c.Wave.Enemy.Id}.name";
        // Preview: the queued sequence plus the hovered (or dragged) card, if not already queued.
        var uids = new List<int>(_selection);
        int look = _dragUid != 0 ? _dragUid : _hover;
        if (look != 0 && !uids.Contains(look)) uids.Add(look);
        uids.RemoveAll(u => CardOf(u) == null);
        int dmg = _busy || c.State != Combat.Phase.Fighting || uids.Count == 0 ? 0 : Mathf.Min(c.EnemyHp, c.PreviewDamage(uids));
        hpBar.Sync(c.EnemyHp, c.EnemyMaxHp, $"{_location}:{c.WaveIndex}", dmg);
        if (tokensCount != null) tokensCount.text = c.Tokens.ToString();
    }

    void DrawHud()
    {
        var c = _combat;
        float now = Time.time;
        turnValue.text = $"{c.Turn} / {c.TurnsInWave}";

        int pipCount = Mathf.Max(c.Setting("actionsPerTurn"), c.Actions);
        while (pips.childCount < pipCount) Instantiate(pips.GetChild(0), pips);
        for (int i = 0; i < pips.childCount; i++)
        {
            var pip = pips.GetChild(i);
            pip.gameObject.SetActive(i < pipCount);
            var shape = pip.GetComponent<UIShape>();
            bool full = i < c.Actions;
            shape.FillColor = full ? accent : Color.clear;
            shape.BorderColor = full ? accent : pipEmptyBorder;
        }

        drawCount.text = c.DrawPile.Count.ToString();
        discardCount.text = Mathf.Max(0, c.DiscardPile.Count - board.Pending).ToString();
        discardsLeft.SetValue("n", c.DiscardsLeft.ToString());
        bool empty = c.DiscardsLeft == 0;
        discardZoneGroup.alpha = empty ? 0.45f : 1f;
        discardsLeft.GetComponent<TMP_Text>().color = empty ? muted : _leftColor;

        bool inCombat = c.State == Combat.Phase.Fighting && !_busy;
        int selCost = _selection.Sum(u => CardOf(u) != null ? c.Cost(CardOf(u)) : 0);
        queueButtons.SetActive(_selection.Count > 0 && c.State == Combat.Phase.Fighting && !_walking);
        var queueGroup = queueButtons.GetComponent<CanvasGroup>();
        queueGroup.alpha = _zoom != 0 ? zoomQueueAlpha : 1f;
        queueGroup.blocksRaycasts = _zoom == 0; // a click on them while zoomed closes the zoom
        zoomCatcher.SetActive(_zoom != 0);
        Enable(playSequence, inCombat && _selection.Count > 0 && selCost <= c.Actions - _landingCost);
        Enable(discardSelected, inCombat && _selection.Count > 0 && _selection.Count <= c.DiscardsLeft);
        discardSelectedLabel.Key = _selection.Count > 0 ? "hud.discardSelN" : "hud.discardSel";
        discardSelectedLabel.SetValue("n", _selection.Count.ToString());
        Enable(endTurn, inCombat);
        // Out of actions: End turn lights up (the primary button's colors).
        bool ready = inCombat && c.Actions == 0;
        endTurnBackground.FillColor = ready ? accent : Hex("#ffffff0f");
        endTurnBorder.BorderColor = ready ? accent : Color.white;
        endTurnLabel.color = ready ? accentInk : text;

        // While walking: the hand steps aside, the side panels dim.
        _walkFade.Set(_walking ? 0f : 1f, now, walkFadeTime);
        _walkMove.Set(_walking ? walkHandDrop : 0f, now, walkMoveTime);
        _sideFade.Set(_walking ? walkSideAlpha : 1f, now, walkFadeTime);
        handGroup.blocksRaycasts = !_busy && !_walking && _dragGhost == null;
        hudLeft.blocksRaycasts = hudSide.blocksRaycasts = !_walking;
    }

    // The discard pile's panel is where a card is dropped to throw it: while one is dragged
    // over it, it takes the accent border and tint and grows a little.
    void DrawZone()
    {
        discardZoneShape.BorderColor = _overZone ? accent : _zoneBorder;
        discardZoneShape.FillColor = _overZone ? Color.Lerp(_zoneFill, accentSoft, 0.6f) : _zoneFill;
        discardZone.localScale = Vector3.one * (_overZone ? 1.04f : 1f);
    }

    void Enable(Button b, bool on)
    {
        b.interactable = on;
        var g = b.GetComponent<CanvasGroup>();
        if (g == null) g = b.gameObject.AddComponent<CanvasGroup>();
        g.alpha = on ? 1f : disabledAlpha;
    }

    // The wave or location panel, once the board has cleared (web renderOverlay).
    void DrawOverlay()
    {
        var c = _combat;
        string state = _holdOverlay ? "" : c.State switch
        {
            Combat.Phase.Between => $"between{c.WaveIndex}",
            Combat.Phase.Cleared => "cleared",
            Combat.Phase.Lost => "lost",
            _ => "",
        };
        if (state != "") state += Language.Current;
        if (state == _overlayShown) return;
        // Its sound once per panel (not again for a change of language): tokens on the way to the
        // shop, the reward bells for the location cleared.
        string sounded = state == "" ? "" : state[..^Language.Current.Length];
        if (sounded != _overlaySounded && sounded != "")
        {
            if (c.State == Combat.Phase.Between) Sfx.Play("coins");
            else if (c.State == Combat.Phase.Cleared) Sfx.Play("reward");
        }
        _overlaySounded = sounded;
        _overlayShown = state;
        if (state == "") { overlay.gameObject.SetActive(false); return; }

        // Between waves: the shop, with fresh offers once per gap.
        if (c.State == Combat.Phase.Between)
        {
            overlay.gameObject.SetActive(false);
            if (_shopWave != c.WaveIndex) { _shop.Open(); _shopWave = c.WaveIndex; }
            shopView.Show(_shop, c, pictures, Chrome, () =>
            {
                shopView.Hide();
                StartCoroutine(Continue());
            });
            return;
        }

        foreach (Transform t in lines) if (t != lineTemplate && t != totalTemplate) Destroy(t.gameObject);
        string loc = Language.Get($"locations.{_location}.name");
        string enemy = Language.Get($"enemies.{c.Wave.Enemy.Id}.name");
        var r = c.LastReward;
        body.gameObject.SetActive(false);
        lines.gameObject.SetActive(true);
        if (c.State == Combat.Phase.Lost)
        {
            eyebrow.text = Language.Get("panel.outOfTurns");
            title.text = Language.Get("panel.survived").Replace("{enemy}", enemy);
            body.text = Language.Get("panel.lostBody").Replace("{hp}", c.EnemyHp.ToString()).Replace("{location}", loc);
            body.gameObject.SetActive(true);
            lines.gameObject.SetActive(false);
            overlayButtonLabel.text = Language.Get("panel.returnToMap");
        }
        else
        {
            bool cleared = c.State == Combat.Phase.Cleared;
            eyebrow.text = cleared ? Language.Get("panel.locCleared").Replace("{location}", loc) : Language.Get("panel.waveCleared");
            title.text = Language.Get("panel.defeated").Replace("{enemy}", enemy);
            // After the boss, tokens no longer matter (they reset with the location): only gems.
            if (r.Tokens > 0 && !cleared) Line(lineTemplate, Language.Get("panel.tokens"), $"+{r.Tokens}");
            if (r.Bonus > 0 && !cleared) Line(lineTemplate, Language.Get("panel.unusedTurns").Replace("{n}", r.UnusedTurns.ToString()), $"+{r.Bonus}");
            if (r.Gems > 0) Line(lineTemplate, Language.Get("panel.gems"), $"+{r.Gems}");
            if (cleared) Line(lineTemplate, Language.Get("panel.score"), r.Score.ToString());
            if (cleared) Line(totalTemplate, Language.Get("panel.gems"), c.Gems.ToString());
            else Line(totalTemplate, Language.Get("panel.tokens"), c.Tokens.ToString());
            overlayButtonLabel.text = Language.Get(cleared ? "panel.returnToMap" : "panel.continue");
        }
        overlay.gameObject.SetActive(true);
        StartCoroutine(WorldMap.Animate(overlayFadeTime, WorldMap.FadeEase, k => overlay.alpha = k));
    }

    void Line(RectTransform template, string label, string value)
    {
        var row = Instantiate(template, lines);
        row.gameObject.SetActive(true);
        row.Find("Label").GetComponent<TMP_Text>().text = label;
        row.Find("Value").GetComponent<TMP_Text>().text = value;
    }

    // ---------- Lookups ----------

    Combat.Card CardOf(int uid) => _combat?.Hand.FirstOrDefault(c => c.Uid == uid);
    Slot SlotOf(int uid) => _slots.FirstOrDefault(s => s.Uid == uid && s.Rect.gameObject.activeSelf);
    Sprite Picture(string id) => pictures.FirstOrDefault(p => p != null && p.name == id);

    // The cards' text, in every language (Editor only): missing text, stray {names}, damage
    // keywords the text doesn't name.
    void CheckText()
    {
#if UNITY_EDITOR
        foreach (var problem in _data.CheckText(Language.Codes, Language.GetIn)) Debug.LogError("[Cards] " + problem);
#endif
    }

    static Color Hex(string s) => ColorUtility.TryParseHtmlString(s, out var c) ? c : Color.magenta;
}
