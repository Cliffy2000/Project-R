// Shop between waves (js/shop.js). Sells cards from the active deck's pool, upgrades,
// card removal and relics, all paid in tokens. Prices live in ShopConfig below.

using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace AdvDeck.Core
{
    public sealed class ShopOffer
    {
        public string Id;
        public int Price;
        public bool Sold;
    }

    public sealed class ShopState
    {
        public int Wave;
        public List<ShopOffer> Cards = new List<ShopOffer>();
        public List<ShopOffer> Relics = new List<ShopOffer>();
    }

    [NoAutoStaticsCleanup] // constants only
    public static class Shop
    {
        public const int CardOffers = 3, RelicOffers = 2, RelicSlots = 5;
        public const int UpgradePrice = 2, RemoveBasePrice = 2, RerollPrice = 1;

        // % chance per card offer, and card prices, by rarity.
        public static readonly (string Rarity, int Odds, int Price)[] Rarities =
        {
            ("common", 60, 3), ("uncommon", 30, 4), ("rare", 10, 6),
        };

        public static int CardPrice(string id)
        {
            string r = Cards.Get(id).Rarity;
            foreach (var x in Rarities) if (x.Rarity == r) return x.Price;
            return Rarities[0].Price;
        }

        // Each offer rolls a rarity, then a card of that rarity not already offered
        // (falling back to any rarity if that one is used up).
        static List<string> RollCards(GameState s)
        {
            var left = new List<string>(s.DeckDef.Pool);
            var outList = new List<string>();
            while (outList.Count < CardOffers && left.Count > 0)
            {
                int roll = s.Rng.Next(100);
                string rarity = Rarities[0].Rarity;
                foreach (var x in Rarities) { if (roll < x.Odds) { rarity = x.Rarity; break; } roll -= x.Odds; }
                var of = left.FindAll(id => Cards.Get(id).Rarity == rarity);
                var from = of.Count > 0 ? of : left;
                string pick = from[s.Rng.Next(from.Count)];
                left.Remove(pick);
                outList.Add(pick);
            }
            return outList;
        }

        static void RollOffers(GameState s)
        {
            var cards = RollCards(s);
            var relics = new List<string>();
            foreach (var r in Relics.All) if (!s.Relics.Contains(r.Id)) relics.Add(r.Id);
            GameEngine.Shuffle(relics, s.Rng);

            s.Shop.Cards.Clear();
            for (int i = 0; i < CardOffers && i < cards.Count; i++)
                s.Shop.Cards.Add(new ShopOffer { Id = cards[i], Price = CardPrice(cards[i]) });
            s.Shop.Relics.Clear();
            for (int i = 0; i < RelicOffers && i < relics.Count; i++)
                s.Shop.Relics.Add(new ShopOffer { Id = relics[i], Price = Relics.Get(relics[i]).Price });
        }

        // Open the shop for the current gap between waves (once per gap).
        public static ShopState Ensure(GameState s)
        {
            if (s.Phase != Phase.Between) return null;
            if (s.Shop != null && s.Shop.Wave == s.WaveIndex) return s.Shop;
            s.Shop = new ShopState { Wave = s.WaveIndex };
            RollOffers(s);
            return s.Shop;
        }

        public static int RemovePrice(GameState s) => RemoveBasePrice + s.Removals;

        static bool Pay(GameState s, int price)
        {
            if (s.Tokens < price) return false;
            s.Tokens -= price;
            return true;
        }

        public static bool BuyCard(GameState s, int i)
        {
            if (s.Shop == null || i < 0 || i >= s.Shop.Cards.Count) return false;
            var o = s.Shop.Cards[i];
            if (o.Sold || !Pay(s, o.Price)) return false;
            o.Sold = true;
            s.Deck.Add(GameEngine.MakeCard(o.Id));
            return true;
        }

        public static bool BuyRelic(GameState s, int i)
        {
            if (s.Shop == null || i < 0 || i >= s.Shop.Relics.Count) return false;
            var o = s.Shop.Relics[i];
            if (o.Sold || s.Relics.Count >= RelicSlots || !Pay(s, o.Price)) return false;
            o.Sold = true;
            s.Relics.Add(o.Id);
            GameEngine.ApplyRelicRules(s);
            return true;
        }

        // A card can be upgraded once, if its data defines an upgrade.
        public static bool CanUpgrade(GameState s, Card c) => !c.Upgraded && Cards.Get(c.Id)?.Upgraded != null;

        public static bool UpgradeCard(GameState s, int uid)
        {
            var c = s.Deck.Find(x => x.Uid == uid);
            if (c == null || !CanUpgrade(s, c) || !Pay(s, UpgradePrice)) return false;
            c.Upgraded = true;
            return true;
        }

        public static bool RemoveCard(GameState s, int uid)
        {
            int i = s.Deck.FindIndex(x => x.Uid == uid);
            if (i < 0 || s.Deck.Count <= 5 || !Pay(s, RemovePrice(s))) return false;
            s.Deck.RemoveAt(i);
            s.Removals++;
            return true;
        }

        public static bool Reroll(GameState s)
        {
            if (s.Shop == null || !Pay(s, RerollPrice)) return false;
            RollOffers(s);
            return true;
        }
    }
}
