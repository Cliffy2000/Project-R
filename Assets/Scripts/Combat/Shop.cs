// The shop between a location's waves (Data/shop.json). One per fight, so what it counts
// (cards removed, for the rising removal price) lasts the location and starts over with the
// next. Everything it sells changes the fight itself: cards bought, upgraded or removed are
// the deck for the location's remaining waves, relics last the location, tokens are spent.
//
// Open rolls fresh offers for this gap between waves: each card offer rolls a rarity by the
// odds, then a card of that rarity from every card in the game not already offered (any
// rarity if that one's used up); a red card counts as a rare here, for its odds and its price.
// Relic offers are relics not owned. A unique card is never
// offered once its only copy is upgraded; buying it while owning it upgrades that copy.

using System;
using System.Collections.Generic;
using System.Linq;

public sealed class Shop
{
    public sealed class Offer
    {
        public string Id;
        public int Price;
        public bool Sold;
    }

    readonly Combat _c;
    readonly ShopRules _rules;
    readonly List<CardDef> _pool;
    readonly Random _rng;
    readonly List<Offer> _cards = new(), _relics = new();
    readonly int _relicSlots;
    int _removed;
    int _rolls; // rolls in this gap between waves (a wave's shopOffers fixes them in turn)

    public IReadOnlyList<Offer> Cards => _cards;
    public IReadOnlyList<Offer> Relics => _relics;
    public ShopRules Rules => _rules;
    public int RemovePrice => _rules.RemovePrice + _removed * _rules.RemovePriceStep;
    public int RelicSlots => _relicSlots; // -1: no limit
    public bool RelicSlotsFull => _relicSlots >= 0 && _c.Relics.Count >= _relicSlots;

    // relicSlots: how many relics can be owned (the location's, Data/locations.json; -1: no limit).
    public Shop(Combat combat, int relicSlots = -1, int seed = 0)
    {
        _c = combat;
        _relicSlots = relicSlots;
        _rules = combat.Data.Shop;
        _pool = combat.Data.CardList.ToList();
        _rng = seed == 0 ? new Random() : new Random(seed);
    }

    public void Open()
    {
        _rolls = 0;
        Roll();
    }

    public bool CanBuyCard(int i) => _c.Between && i >= 0 && i < _cards.Count && !_cards[i].Sold && _c.Tokens >= _cards[i].Price;

    public bool BuyCard(int i)
    {
        if (!CanBuyCard(i) || !_c.SpendTokens(_cards[i].Price)) return false;
        _cards[i].Sold = true;
        var owned = _c.Data.Cards[_cards[i].Id].Unique ? _c.Deck.FirstOrDefault(d => d.Def.Id == _cards[i].Id) : null;
        if (owned != null) _c.UpgradeCard(owned.Uid); // unique: one copy only
        else _c.AddCard(_cards[i].Id);
        return true;
    }

    public bool CanBuyRelic(int i) => _c.Between && i >= 0 && i < _relics.Count && !_relics[i].Sold && !RelicSlotsFull && _c.Tokens >= _relics[i].Price;

    public bool BuyRelic(int i)
    {
        if (!CanBuyRelic(i) || !_c.SpendTokens(_relics[i].Price)) return false;
        _relics[i].Sold = true;
        _c.AddRelic(_relics[i].Id);
        return true;
    }

    // A card can be upgraded once.
    public bool CanUpgrade(Combat.Card card) => _c.Between && !card.Def.Upgraded && _c.Tokens >= _rules.UpgradePrice;

    public bool Upgrade(int uid)
    {
        var card = _c.Deck.FirstOrDefault(d => d.Uid == uid);
        if (card == null || !CanUpgrade(card) || !_c.SpendTokens(_rules.UpgradePrice)) return false;
        return _c.UpgradeCard(uid);
    }

    public bool CanRemove => _c.Between && _c.Deck.Count > _rules.MinDeck && _c.Tokens >= RemovePrice;

    public bool Remove(int uid)
    {
        if (!CanRemove || _c.Deck.All(d => d.Uid != uid) || !_c.SpendTokens(RemovePrice)) return false;
        _removed++;
        return _c.RemoveCard(uid);
    }

    public bool CanReroll => _c.Between && _c.Tokens >= _rules.RerollPrice;

    public bool Reroll()
    {
        if (!CanReroll || !_c.SpendTokens(_rules.RerollPrice)) return false;
        Roll();
        return true;
    }

    void Roll()
    {
        _cards.Clear();
        _relics.Clear();
        var fixedOffers = _c.Wave.ShopOffers;
        if (fixedOffers != null && _rolls < fixedOffers.Length)
        {
            foreach (var id in fixedOffers[_rolls]) _cards.Add(new Offer { Id = id, Price = _rules.CardPrice[ShopRarity(_c.Data.Cards[id].Rarity)] });
            _rolls++;
            RollRelics();
            return;
        }
        _rolls++;
        var left = _pool.Where(d => !(d.Unique && _c.Deck.Any(o => o.Def.Id == d.Id && o.Def.Upgraded))).ToList();
        for (int n = 0; n < _rules.CardOffers && left.Count > 0; n++)
        {
            var rarity = RollRarity();
            var of = left.Where(d => ShopRarity(d.Rarity) == rarity).ToList();
            var pick = (of.Count > 0 ? of : left)[_rng.Next(of.Count > 0 ? of.Count : left.Count)];
            left.Remove(pick);
            _cards.Add(new Offer { Id = pick.Id, Price = _rules.CardPrice[ShopRarity(pick.Rarity)] });
        }
        RollRelics();
    }

    void RollRelics()
    {
        var owned = new HashSet<string>(_c.Relics.Select(r => r.Id));
        var relics = _c.Data.Relics.Values.Where(r => !owned.Contains(r.Id)).OrderBy(_ => _rng.Next()).Take(_rules.RelicOffers);
        foreach (var r in relics) _relics.Add(new Offer { Id = r.Id, Price = r.Price });
    }

    // The rarity a card is sold as: a red card as a rare.
    static CardView.Rarity ShopRarity(CardView.Rarity r) => r == CardView.Rarity.Red ? CardView.Rarity.Rare : r;

    CardView.Rarity RollRarity()
    {
        int total = _rules.RarityOdds.Values.Sum();
        int roll = _rng.Next(Math.Max(1, total));
        foreach (var kv in _rules.RarityOdds)
        {
            if (roll < kv.Value) return kv.Key;
            roll -= kv.Value;
        }
        return CardView.Rarity.Common;
    }
}
