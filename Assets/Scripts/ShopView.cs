// The shop between waves, on screen (the rules are Shop's). One panel: what the wave paid and
// the tokens you have, then the card offers, the relic offers and the services (upgrade a
// card, remove a card, reroll the offers), then Continue. Upgrade and Remove turn the panel
// into your deck to pick from (shown upgraded when upgrading), with Cancel. Everything bought
// lasts the rest of the location. Left-click an offered card to zoom it to the screen's centre
// with its tags and keywords (like the hand's zoom): the rest of the shop fades and can't be
// used, and a click anywhere (any button) puts it back. The tutorial can turn the zoom off
// (AllowZoom) while it points at an offer to buy.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class ShopView : MonoBehaviour
{
    [Header("Head")]
    [SerializeField] TMP_Text eyebrow;
    [SerializeField] TMP_Text title;
    [SerializeField] TMP_Text reward;
    [SerializeField] TMP_Text tokens;

    [Header("Offers")]
    [SerializeField] GameObject offers;
    [SerializeField] TMP_Text cardsLabel;
    [SerializeField] RectTransform cardsRow;
    [Tooltip("A card offer (copied): a Card holder and a Buy button with a Label.")]
    [SerializeField] RectTransform cardTemplate;
    [SerializeField] TMP_Text relicsLabel;
    [SerializeField] RectTransform relicsRow;
    [Tooltip("A relic offer (copied): Name, Text and a Buy button with a Label.")]
    [SerializeField] RectTransform relicTemplate;
    [SerializeField] TMP_Text relicsNote;
    [SerializeField] TMP_Text servicesLabel;
    [SerializeField] Button upgrade;
    [SerializeField] Button remove;
    [SerializeField] Button reroll;
    [SerializeField] Button continueButton;

    [Header("Picking a card from the deck")]
    [SerializeField] GameObject pick;
    [SerializeField] TMP_Text pickLabel;
    [SerializeField] RectTransform deckGrid;
    [SerializeField] ScrollRect deckScroll;
    [SerializeField] Button cancel;

    [Header("Zoom")]
    [Tooltip("The shop's panel: faded and not clickable while a card is zoomed.")]
    [SerializeField] CanvasGroup panelGroup;
    [Tooltip("A screen-wide click catcher over the panel (any click closes the zoom), holding the zoomed card at its centre.")]
    [SerializeField] RectTransform zoomLayer;
    [SerializeField] RectTransform zoomCard;
    [Tooltip("The zoomed card's size, as a multiple of a hand card.")]
    [SerializeField] float zoomScale = 1.85f;
    [SerializeField] float zoomTime = 0.2f;
    [SerializeField, Range(0f, 1f)] float zoomPanelAlpha = 0.25f;
    [Tooltip("The zoomed card's shadow (y, blur, alpha).")]
    [SerializeField] Vector3 zoomShadow = new Vector3(13.5f, 24.75f, 0.38f);

    [Header("Looks")]
    [SerializeField] CardView cardPrefab;
    [Tooltip("Cards in the shop are this size of a hand card.")]
    [SerializeField] float cardScale = 0.827f;
    [SerializeField] float soldAlpha = 0.4f;
    [SerializeField] float disabledAlpha = 0.4f;
    [SerializeField] Color tokenColor = new Color(0.949f, 0.651f, 0.353f);

    Shop _shop;
    Combat _combat;
    Sprite[] _pictures;
    Action _changed, _continue;
    enum Mode { Offers, Upgrade, Remove }
    Mode _mode;
    BattleView _battle;
    int _zoom = -1; // the zoomed offer (-1: none)
    bool _zooming;
    CardView _zoomView;
    RectTransform _zoomPanel;
    Coroutine _zoomMove;

    void OnEnable() => Language.Changed += Draw;
    void OnDisable() => Language.Changed -= Draw;

    // Opens for a gap between waves. changed: something was bought (the battle redraws its
    // tokens); onContinue: on to the next wave.
    public void Show(Shop shop, Combat combat, Sprite[] pictures, Action changed, Action onContinue)
    {
        _shop = shop; _combat = combat; _pictures = pictures;
        _changed = changed; _continue = onContinue;
        _mode = Mode.Offers;
        if (_battle == null) _battle = GetComponentInParent<BattleView>(true);
        EndZoom();
        cardTemplate.gameObject.SetActive(false);
        relicTemplate.gameObject.SetActive(false);
        gameObject.SetActive(true);
        Draw();
    }

    // For the tutorial: whether the shop is up, its parts, and the cards bought so far.
    public bool Showing => gameObject.activeSelf;
    public RectTransform Head => (RectTransform)reward.transform.parent.parent;
    public RectTransform Panel => (RectTransform)panelGroup.transform;
    public RectTransform FirstCardOffer => cardsRow.Cast<Transform>().Where(t => t != cardTemplate && t.gameObject.activeSelf).Select(t => (RectTransform)t).FirstOrDefault();
    public RectTransform ContinueButton => (RectTransform)continueButton.transform;
    public RectTransform RerollButton => (RectTransform)reroll.transform;
    public int Rerolls { get; private set; }
    public int CardsBought { get; private set; }
    // Whether a click on an offered card zooms it (the tutorial turns it off while it points at one to buy).
    public bool AllowZoom { get; set; } = true;

    public void Hide()
    {
        EndZoom();
        gameObject.SetActive(false);
    }

    // ---------- Buttons ----------

    public void Upgrade() { _mode = Mode.Upgrade; Draw(); }
    public void Remove() { _mode = Mode.Remove; Draw(); }
    public void Cancel() { _mode = Mode.Offers; Draw(); }
    public void Continue() => _continue?.Invoke();

    public void Reroll()
    {
        if (_shop.Reroll()) { Rerolls++; Bought(); }
    }

    // A purchase (a card, a relic, a service or a reroll). It makes no sound: the coins are for
    // tokens received (BattleView, on the way to the shop).
    void Bought()
    {
        _changed?.Invoke();
        Draw();
    }

    // ---------- Drawing ----------

    void Draw()
    {
        if (_shop == null || !Language.Ready) return;
        var c = _combat;
        var r = c.LastReward;
        string enemy = Language.Get($"enemies.{c.Wave.Enemy.Id}.name");
        eyebrow.text = Language.Get("shop.title");
        title.text = Language.Get("panel.defeated").Replace("{enemy}", enemy);
        var parts = new List<string>();
        if (r != null && r.Tokens > 0) parts.Add($"{Language.Get("panel.tokens")} +{r.Tokens}");
        if (r != null && r.Bonus > 0) parts.Add($"{Language.Get("panel.unusedTurns").Replace("{n}", r.UnusedTurns.ToString())} +{r.Bonus}");
        reward.text = string.Join(" · ", parts);
        tokens.text = Price(c.Tokens);

        offers.SetActive(_mode == Mode.Offers);
        pick.SetActive(_mode != Mode.Offers);
        if (_mode == Mode.Offers) DrawOffers(); else DrawPick();
    }

    void DrawOffers()
    {
        var c = _combat;
        cardsLabel.text = Language.Get("shop.cards");
        Fill(cardsRow, cardTemplate, _shop.Cards.Count, (row, i) =>
        {
            var o = _shop.Cards[i];
            var def = c.Data.Cards[o.Id];
            var holder = row.Find("Card");
            var view = CardIn(holder);
            view.Show(def.Id, def.Owner, def.Rarity, Picture(def.Id), def.Cost, false, def.Numbers());
            Fade(view.transform, i == _zoom ? 0f : o.Sold ? soldAlpha : 1f);
            Clickable(holder, e => { if (e.button == PointerEventData.InputButton.Left) Zoom(i); });
            Buy(row.Find("Buy"), o.Sold ? Language.Get("shop.sold") : Price(o.Price), _shop.CanBuyCard(i), () => { if (_shop.BuyCard(i)) { CardsBought++; Bought(); } });
        });

        relicsLabel.text = (_shop.RelicSlots < 0 ? Language.Get("shop.relicsOwned") : Language.Get("shop.relics").Replace("{max}", _shop.RelicSlots.ToString())).Replace("{n}", c.Relics.Count.ToString());
        Fill(relicsRow, relicTemplate, _shop.Relics.Count, (row, i) =>
        {
            var o = _shop.Relics[i];
            row.Find("Name").GetComponent<TMP_Text>().text = Language.Get($"relics.{o.Id}.name");
            row.Find("Text").GetComponent<TMP_Text>().text = RelicText(o.Id);
            Fade(row, o.Sold ? soldAlpha : 1f);
            Buy(row.Find("Buy"), o.Sold ? Language.Get("shop.sold") : Price(o.Price), _shop.CanBuyRelic(i), () => { if (_shop.BuyRelic(i)) Bought(); });
        });
        relicsNote.gameObject.SetActive(_shop.Relics.Count == 0 || _shop.RelicSlotsFull);
        relicsNote.text = Language.Get(_shop.Relics.Count == 0 ? "shop.noRelics" : "shop.full");

        servicesLabel.text = Language.Get("shop.services");
        Service(upgrade, Language.Get("shop.upgrade"), _shop.Rules.UpgradePrice, c.Tokens >= _shop.Rules.UpgradePrice && c.Deck.Any(d => !d.Def.Upgraded));
        Service(remove, Language.Get("shop.remove"), _shop.RemovePrice, _shop.CanRemove);
        Service(reroll, Language.Get("shop.reroll"), _shop.Rules.RerollPrice, _shop.CanReroll);
        continueButton.GetComponentInChildren<TMP_Text>().text = Language.Get("panel.continue");
        if (_zoom >= 0 && !_zooming) ZoomPanel(); // the language changed
    }

    // Your deck, to pick the card to upgrade (each shown upgraded) or remove.
    void DrawPick()
    {
        var c = _combat;
        bool upgrading = _mode == Mode.Upgrade;
        int price = upgrading ? _shop.Rules.UpgradePrice : _shop.RemovePrice;
        pickLabel.text = $"{Language.Get(upgrading ? "shop.chooseUpgrade" : "shop.chooseRemove")} · {Price(price)}";
        cancel.GetComponentInChildren<TMP_Text>().text = Language.Get("shop.cancel");
        var deck = c.Deck;
        var views = deckGrid.GetComponentsInChildren<CardView>(true);
        for (int i = 0; i < Mathf.Max(views.Length, deck.Count); i++)
        {
            var view = i < views.Length ? views[i] : CardIn(Holder(deckGrid));
            view.transform.parent.gameObject.SetActive(i < deck.Count);
            if (i >= deck.Count) continue;
            var card = deck[i];
            bool ok = upgrading ? _shop.CanUpgrade(card) : _shop.CanRemove;
            var def = upgrading && ok ? card.Def.Upgrade : card.Def;
            view.Show(def.Id, def.Owner, def.Rarity, Picture(def.Id), def.Cost, def.Upgraded, def.Numbers());
            view.SetSelected(false);
            Fade(view.transform, ok ? 1f : disabledAlpha);
            var button = view.transform.parent.GetComponent<Button>();
            button.interactable = ok;
            button.onClick.RemoveAllListeners();
            int uid = card.Uid;
            button.onClick.AddListener(() =>
            {
                bool done = upgrading ? _shop.Upgrade(uid) : _shop.Remove(uid);
                if (!done) return;
                _mode = Mode.Offers;
                Bought();
            });
        }
        deckScroll.verticalNormalizedPosition = 1f;
    }

    // ---------- Zoom ----------

    // The offered card grows from its place to the screen's centre.
    void Zoom(int i)
    {
        if (!AllowZoom || _zoom >= 0 || i < 0 || i >= _shop.Cards.Count) return;
        _zoom = i;
        if (_zoomView == null)
        {
            _zoomView = CardIn(zoomCard);
            _zoomView.transform.localScale = Vector3.one;
        }
        var def = _combat.Data.Cards[_shop.Cards[i].Id];
        _zoomView.Show(def.Id, def.Owner, def.Rarity, Picture(def.Id), def.Cost, false, def.Numbers());
        _zoomView.SetShadow(zoomShadow.x, zoomShadow.y, zoomShadow.z);
        Fade(_zoomView.transform, _shop.Cards[i].Sold ? soldAlpha : 1f);
        ZoomPanel();
        zoomLayer.gameObject.SetActive(true);
        Clickable(zoomLayer, _ => Unzoom());
        panelGroup.blocksRaycasts = false;
        var from = OfferCard(i);
        Fade(from, 0f);
        Move(from, zoomCard.parent, true);
    }

    // Any click while zoomed: it goes back to its place.
    void Unzoom()
    {
        if (_zoom < 0 || _zooming) return;
        Move(OfferCard(_zoom), zoomCard.parent, false);
    }

    void ZoomPanel()
    {
        if (_zoomPanel != null) Destroy(_zoomPanel.gameObject);
        _zoomPanel = _battle.KeywordPanel((RectTransform)_zoomView.transform, _combat.Data.Cards[_shop.Cards[_zoom].Id]);
    }

    Transform OfferCard(int i) => cardsRow.Cast<Transform>().Where(t => t != cardTemplate).ElementAt(i).Find("Card").GetComponentInChildren<CardView>(true).transform;

    // Between the offer's place and size and the centre at the zoom's size, the panel fading.
    void Move(Transform offer, Transform layer, bool open)
    {
        if (_zoomMove != null) StopCoroutine(_zoomMove);
        _zoomMove = StartCoroutine(MoveRoutine(offer, (RectTransform)layer, open));
    }

    IEnumerator MoveRoutine(Transform offer, RectTransform layer, bool open)
    {
        _zooming = true;
        Vector2 place = layer.InverseTransformPoint(offer.position);
        float small = cardScale, big = zoomScale;
        float alphaFrom = open ? 1f : zoomPanelAlpha, alphaTo = open ? zoomPanelAlpha : 1f;
        yield return WorldMap.Animate(zoomTime, WorldMap.FadeEase, k =>
        {
            float t = open ? k : 1f - k;
            zoomCard.anchoredPosition = Vector2.LerpUnclamped(place, Vector2.zero, t);
            zoomCard.localScale = Vector3.one * Mathf.LerpUnclamped(small, big, t);
            panelGroup.alpha = Mathf.Lerp(alphaFrom, alphaTo, k);
        });
        _zooming = false;
        _zoomMove = null;
        if (!open) EndZoom();
    }

    void EndZoom()
    {
        if (_zoomMove != null) StopCoroutine(_zoomMove);
        _zoomMove = null;
        _zooming = false;
        if (_zoom >= 0 && _shop != null && _zoom < _shop.Cards.Count) Fade(OfferCard(_zoom), _shop.Cards[_zoom].Sold ? soldAlpha : 1f);
        _zoom = -1;
        if (_zoomPanel != null) Destroy(_zoomPanel.gameObject);
        _zoomPanel = null;
        zoomLayer.gameObject.SetActive(false);
        panelGroup.alpha = 1f;
        panelGroup.blocksRaycasts = true;
    }

    // ---------- Pieces ----------

    // A click on t (made clickable the first time: a clear image and a click trigger).
    static void Clickable(Transform t, Action<PointerEventData> onClick)
    {
        if (t.GetComponent<Graphic>() == null) t.gameObject.AddComponent<Image>().color = Color.clear;
        var trigger = t.GetComponent<EventTrigger>();
        if (trigger == null) trigger = t.gameObject.AddComponent<EventTrigger>();
        trigger.triggers.Clear();
        var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
        entry.callback.AddListener(e => onClick((PointerEventData)e));
        trigger.triggers.Add(entry);
    }

    // A row's items: as many copies of the template as needed, each drawn by draw.
    static void Fill(RectTransform row, RectTransform template, int count, Action<RectTransform, int> draw)
    {
        var items = row.Cast<RectTransform>().Where(t => t != template).ToList();
        while (items.Count < count)
        {
            var item = Instantiate(template, row);
            items.Add(item);
        }
        for (int i = 0; i < items.Count; i++)
        {
            items[i].gameObject.SetActive(i < count);
            if (i < count) draw(items[i], i);
        }
    }

    void Buy(Transform button, string label, bool enabled, Action onBuy)
    {
        var b = button.GetComponent<Button>();
        b.interactable = enabled;
        b.onClick.RemoveAllListeners();
        b.onClick.AddListener(() => onBuy());
        button.GetComponentInChildren<TMP_Text>().text = label;
        Fade(button, enabled ? 1f : disabledAlpha);
    }

    void Service(Button b, string label, int price, bool enabled)
    {
        b.interactable = enabled;
        b.GetComponentInChildren<TMP_Text>().text = $"{label}  {Price(price)}";
        Fade(b.transform, enabled ? 1f : disabledAlpha);
    }

    // A card face in a holder (made the first time), at the shop's size.
    CardView CardIn(Transform holder)
    {
        var view = holder.GetComponentInChildren<CardView>(true);
        if (view != null) return view;
        view = Instantiate(cardPrefab, holder);
        var r = (RectTransform)view.transform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = Vector2.zero;
        r.localScale = Vector3.one * cardScale;
        foreach (var g in view.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        return view;
    }

    // A clickable spot in the deck grid for one card.
    Transform Holder(RectTransform grid)
    {
        var go = new GameObject("Card", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(grid, false);
        go.GetComponent<Image>().color = Color.clear; // the click area
        go.GetComponent<Button>().transition = Selectable.Transition.None;
        return go.transform;
    }

    static void Fade(Transform t, float alpha)
    {
        var g = t.GetComponent<CanvasGroup>();
        if (g == null) g = t.gameObject.AddComponent<CanvasGroup>();
        g.alpha = alpha;
    }

    string Price(int n) => $"<color=#{ColorUtility.ToHtmlStringRGB(tokenColor)}>●</color> {n}";

    string RelicText(string id)
    {
        string text = Language.Get($"relics.{id}.text");
        foreach (var v in _combat.Data.Relics[id].Values) text = text.Replace("{" + v.Key + "}", ((int)Math.Round(v.Value)).ToString());
        return text;
    }

    Sprite Picture(string id) => _pictures.FirstOrDefault(p => p != null && p.name == id);
}
