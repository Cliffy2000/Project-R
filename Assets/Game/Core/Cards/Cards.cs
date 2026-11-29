// Card registry (js/cards/index.js): Resources/Data/cards.json + Effects -> card definitions.
// Cards.Get(id) is the base card; .Upgraded is its upgraded version (or null).
// Keywords come from Resources/Data/keywords.json; a card uses every keyword its text names.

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

        static List<KeywordDef> _keywords;

        public static List<KeywordDef> Keywords => _keywords ??= BuildKeywords();

        public static KeywordDef Keyword(string id) => Keywords.Find(k => k.Id == id);

        static List<KeywordDef> BuildKeywords()
        {
            var list = new List<KeywordDef>();
            foreach (var o in MiniJson.A(MiniJson.Get(GameData.Keywords, "keywords")))
            {
                var k = MiniJson.O(o);
                list.Add(new KeywordDef
                {
                    Id = MiniJson.S(k, "id"),
                    Name = MiniJson.S(k, "name"), NameZh = Lang.ZhOf(k, "name"),
                    Text = MiniJson.S(k, "text"), TextZh = Lang.ZhOf(k, "text"),
                });
            }
            return list;
        }

        // Keywords a card uses: every keyword whose (English) name appears in its English text.
        static string[] KeywordsIn(string text) =>
            Keywords.FindAll(k => Regex.IsMatch(text, $@"\b{Regex.Escape(k.NameEn)}\b")).ConvertAll(k => k.Id).ToArray();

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
            string filled = Fill(text, values);

            var def = new CardDef
            {
                Id = id,
                Name = upgrade != null ? name + "+" : name,
                NameZh = Lang.ZhOf(card, "name") is string zhName ? (upgrade != null ? zhName + "+" : zhName) : null,
                Owner = MiniJson.S(card, "owner", Owners.Elf),
                Tags = MiniJson.Strings(card, "tags"),
                Type = MiniJson.S(card, "type", CardTypes.Attack),
                Rarity = MiniJson.S(card, "rarity", "common"),
                Art = MiniJson.S(card, "art"),
                Keywords = KeywordsIn(filled),
                Cost = cost,
                Values = values,
                Text = filled,
                TextZh = Lang.ZhOf(card, "text") is string zhText ? Fill(zhText, values) : null,
                IsUpgraded = upgrade != null,
                Strike = MiniJson.S(card, "strike"),
            };
            foreach (var kv in MiniJson.O(MiniJson.Get(card, "sfx"))) def.Sfx[kv.Key] = kv.Value as string;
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
