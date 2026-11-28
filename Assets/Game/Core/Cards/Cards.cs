// Card registry (js/cards/index.js): Resources/Data/cards.json + Effects -> card definitions.
// Cards.Get(id) is the base card; .Upgraded is its upgraded version (or null).

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Unity.Scripting.LifecycleManagement;

namespace AdvDeck.Core
{
    [NoAutoStaticsCleanup] // built once from read-only data
    public static class Cards
    {
        static Dictionary<string, CardDef> _all;

        public static Dictionary<string, CardDef> All => _all ??= Build();

        public static CardDef Get(string id) => All.TryGetValue(id, out var d) ? d : null;

        // Fill a text template like "Deal {damage}." from a card's values.
        static string Fill(string text, Dictionary<string, int> values) =>
            Regex.Replace(text, @"\{(\w+)\}", m => values.TryGetValue(m.Groups[1].Value, out var n) ? n.ToString() : m.Value);

        static Dictionary<string, int> ReadValues(object o)
        {
            var d = new Dictionary<string, int>();
            foreach (var kv in MiniJson.O(o)) if (kv.Value is double n) d[kv.Key] = (int)Math.Round(n);
            return d;
        }

        static CardDef BuildOne(Dictionary<string, object> card, Dictionary<string, object> upgrade)
        {
            string id = MiniJson.S(card, "id");
            if (!Effects.All.TryGetValue(id, out var effect))
                throw new Exception($"Card \"{id}\" has no effect in Core/Cards/Effects.cs");
            var values = ReadValues(MiniJson.Get(card, "values"));
            if (upgrade != null) foreach (var kv in ReadValues(MiniJson.Get(upgrade, "values"))) values[kv.Key] = kv.Value;
            int cost = upgrade != null && MiniJson.Get(upgrade, "cost") is double c ? (int)c : MiniJson.I(card, "cost");
            string text = (upgrade != null ? MiniJson.S(upgrade, "text") : null) ?? MiniJson.S(card, "text", "");
            string name = MiniJson.S(card, "name");

            var def = new CardDef
            {
                Id = id,
                Name = upgrade != null ? name + "+" : name,
                Owner = MiniJson.S(card, "owner", Owners.Neutral),
                Tags = MiniJson.Strings(card, "tags"),
                Keywords = MiniJson.Strings(card, "keywords"),
                Cost = cost,
                Values = values,
                Text = Fill(text, values),
                IsUpgraded = upgrade != null,
            };
            if (effect.Cost != null) def.CostFn = q => effect.Cost(q, values, cost);
            def.Play = ctx => effect.Play(ctx, values);
            return def;
        }

        static Dictionary<string, CardDef> Build()
        {
            var all = new Dictionary<string, CardDef>();
            foreach (var o in MiniJson.A(MiniJson.Get(GameData.Cards, "cards")))
            {
                var card = MiniJson.O(o);
                if (card.ContainsKey("_section")) continue;
                var baseDef = BuildOne(card, null);
                var up = MiniJson.Get(card, "upgrade") as Dictionary<string, object>;
                if (up != null) baseDef.Upgraded = BuildOne(card, up);
                all[baseDef.Id] = baseDef;
            }
            return all;
        }
    }
}
