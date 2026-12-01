// The shop between waves, on screen (the rules are Shop's). One panel: what the wave paid and
// the tokens you have, then the card offers, the relic offers and the services (upgrade a
// card, remove a card, reroll the offers), then Continue. Upgrade and Remove turn the panel
// into your deck to pick from (shown upgraded when upgrading), with Cancel. Everything bought
// lasts the rest of the location.

using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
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
    string _location;
    Action _changed, _continue;
    enum Mode { Offers, Upgrade, Remove }
    Mode _mode;

    void OnEnable() => Language.Changed += Draw;
    void OnDisable() => Language.Changed -= Draw;

    // Opens for a gap between waves. changed: something was bought (the battle redraws its
    // tokens); onContinue: on to the next wave.
    public void Show(Shop shop, Combat combat, string location, Sprite[] pictures, Action changed, Action onContinue)
    {
        _shop = shop; _combat = combat; _location = location; _pictures = pictures;
        _changed = changed; _continue = onContinue;
        _mode = Mode.Offers;
        cardTemplate.gameObject.SetActive(false);
        relicTemplate.gameObject.SetActive(false);
        gameObject.SetActive(true);
        Draw();
    }

    public void Hide() => gameObject.SetActive(false);

    // ---------- Buttons ----------

    public void Upgrade() { _mode = Mode.Upgrade; Draw(); }
    public void Remove() { _mode = Mode.Remove; Draw(); }
    public void Cancel() { _mode = Mode.Offers; Draw(); }
    public void Continue() => _continue?.Invoke();

    public void Reroll()
    {
        if (_shop.Reroll()) Bought();
    }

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
        string enemy = Language.Get($"locations.{_location}.{(c.Wave.Boss ? "boss" : "minion")}");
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
            var view = CardIn(row.Find("Card"));
            view.Show(def.Id, def.Owner, def.Rarity, Picture(def.Id), def.Cost, false, def.Numbers());
            Fade(view.transform, o.Sold ? soldAlpha : 1f);
            Buy(row.Find("Buy"), o.Sold ? Language.Get("shop.sold") : Price(o.Price), _shop.CanBuyCard(i), () => { if (_shop.BuyCard(i)) Bought(); });
        });

        relicsLabel.text = Language.Get("shop.relics").Replace("{n}", c.Relics.Count.ToString()).Replace("{max}", _shop.Rules.RelicSlots.ToString());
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

    // ---------- Pieces ----------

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
