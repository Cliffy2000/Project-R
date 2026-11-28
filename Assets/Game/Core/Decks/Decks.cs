// Deck registry (js/decks/index.js): Resources/Data/decks.json + mechanics -> decks.
// Pool is every card tagged with one of the deck's directions (what the shop offers).

using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace AdvDeck.Core
{
    [NoAutoStaticsCleanup] // built once from read-only data
    public static class Decks
    {
        static List<DeckDef> _all;

        public static List<DeckDef> All => _all ??= Build();

        public static DeckDef Find(string id) => All.Find(d => d.Id == id) ?? All[0];

        // The deck a new game starts with: the first real (non-filler) deck.
        public static string DefaultId => (All.Find(d => d.Id != "filler") ?? All[0]).Id;

        static List<DeckDef> Build()
        {
            var list = new List<DeckDef>();
            foreach (var o in MiniJson.A(MiniJson.Get(GameData.Decks, "decks")))
            {
                var d = MiniJson.O(o);
                var deck = new DeckDef
                {
                    Id = MiniJson.S(d, "id"),
                    Name = MiniJson.S(d, "name"),
                    Pairing = MiniJson.S(d, "pairing"),
                    Description = MiniJson.S(d, "description"),
                    List = MiniJson.Strings(d, "list"),
                };
                foreach (var id in deck.List)
                    if (Cards.Get(id) == null) throw new Exception($"Deck \"{deck.Id}\" lists unknown card \"{id}\"");
                var dirs = MiniJson.Strings(d, "directions");
                var pool = new List<string>();
                foreach (var c in Cards.All.Values)
                    if (Array.Exists(c.Tags, t => Array.IndexOf(dirs, t) >= 0)) pool.Add(c.Id);
                deck.Pool = pool.ToArray();
                Mechanics.ApplyTo(deck, MiniJson.Strings(d, "mechanics"));
                list.Add(deck);
            }
            return list;
        }
    }
}
