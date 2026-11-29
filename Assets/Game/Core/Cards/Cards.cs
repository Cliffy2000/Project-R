// Card registry (js/cards/index.js): Resources/Data/cards.json + keywords.json (gameplay)
// and Data/text/cards.json + text/keywords.json (names and text in each language) -> card
// definitions. A card is entirely data: values, effects (steps run by Core/Cards/Effects.cs)
// and text. Cards.Get(id) is the base card; .Upgraded is its upgraded version (or null).
// Keywords carry rules too: Combo's hit rules (ComboRules), and a keyword may hold its own
// effect list that cards run with { op: 'keyword', id }.

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Unity.Scripting.LifecycleManagement;

namespace AdvDeck.Core
{
    // Combo's rule for one hit type (data/keywords.json combo.rules.hitTypes).
    public sealed class HitRule
    {
        public Formula Gain;         // Combo a hit adds when it matches the Combo's color
        public bool Ramp;            // matching hits add more each time; a switch resets the ramp to 1
        public Formula BonusDamage;  // extra damage on this type's hits (or null)
    }

    [NoAutoStaticsCleanup] // built once from read-only data
    public static class Cards
    {
        static Dictionary<string, CardDef> _all;
        static List<KeywordDef> _keywords;
        static Dictionary<string, HitRule> _hitTypes;
        static Formula _switchGain;

        public static Dictionary<string, CardDef> All => _all ??= Build();
        public static CardDef Get(string id) => All.TryGetValue(id, out var d) ? d : null;

        public static List<KeywordDef> Keywords => _keywords ??= BuildKeywords();
        public static KeywordDef Keyword(string id) => Keywords.Find(k => k.Id == id);

        public static Dictionary<string, HitRule> HitTypes { get { _ = Keywords; return _hitTypes; } }
        public static Formula SwitchGain { get { _ = Keywords; return _switchGain; } }

        // A card's hit type: its first tag that names a hit type (null for none).
        public static string HitTypeOf(CardDef def)
        {
            if (def == null) return null;
            foreach (var t in def.Tags) if (HitTypes.ContainsKey(t)) return t;
            return null;
        }

        // A text entry ({ name: { en, zh }, text: { en: [lines], zh: [lines] } }) for an id.
        static Dictionary<string, object> TextOf(Dictionary<string, object> table, string id, string what)
        {
            var t = MiniJson.O(MiniJson.Get(table, id));
            if (MiniJson.S(MiniJson.O(MiniJson.Get(t, "name")), "en") == null || MiniJson.Get(MiniJson.O(MiniJson.Get(t, "text")), "en") == null)
                throw new Exception($"{what} \"{id}\" has no name or text in Data/text");
            return t;
        }
        static string NameIn(Dictionary<string, object> t, string lang) => MiniJson.S(MiniJson.O(MiniJson.Get(t, "name")), lang);
        static string LinesIn(Dictionary<string, object> textEntry, string lang, string join)
        {
            var lines = MiniJson.Get(textEntry, lang) as List<object>;
            return lines == null ? null : string.Join(join, lines.ConvertAll(l => l as string));
        }

        static List<KeywordDef> BuildKeywords()
        {
            var list = new List<KeywordDef>();
            var texts = MiniJson.O(MiniJson.Get(GameData.TextKeywords, "keywords"));
            foreach (var o in MiniJson.A(MiniJson.Get(GameData.Keywords, "keywords")))
            {
                var k = MiniJson.O(o);
                string id = MiniJson.S(k, "id");
                var t = TextOf(texts, id, "keyword");
                var text = MiniJson.O(MiniJson.Get(t, "text"));
                list.Add(new KeywordDef
                {
                    Id = id,
                    Name = NameIn(t, "en"), NameZh = NameIn(t, "zh"),
                    Text = LinesIn(text, "en", " "), TextZh = LinesIn(text, "zh", ""),
                });
                if (MiniJson.Get(k, "effects") != null)
                    Effects.KeywordSteps[id] = (Effects.Compile(MiniJson.Get(k, "effects"), $"keyword \"{id}\""), Effects.ReadInts(MiniJson.Get(k, "values")));
                if (id == "combo") ReadComboRules(MiniJson.O(MiniJson.Get(k, "rules")));
            }
            if (_hitTypes == null) throw new Exception("data/keywords.json: combo needs rules.hitTypes");
            return list;
        }

        static void ReadComboRules(Dictionary<string, object> rules)
        {
            foreach (var s in MiniJson.A(MiniJson.Get(rules, "turnStats"))) Effects.TurnStats.Add(s as string);
            _switchGain = Formula.Compile(MiniJson.Get(rules, "switchGain") ?? 0.0, "combo switchGain");
            _hitTypes = new Dictionary<string, HitRule>();
            foreach (var kv in MiniJson.O(MiniJson.Get(rules, "hitTypes")))
            {
                var r = MiniJson.O(kv.Value);
                _hitTypes[kv.Key] = new HitRule
                {
                    Gain = Formula.Compile(MiniJson.Get(r, "gain"), $"combo hit type \"{kv.Key}\""),
                    Ramp = MiniJson.B(r, "ramp"),
                    BonusDamage = MiniJson.Get(r, "bonusDamage") is object b ? Formula.Compile(b, $"combo hit type \"{kv.Key}\"") : null,
                };
            }
        }

        // Keywords a card uses: every keyword whose (English) name appears in its English text.
        static string[] KeywordsIn(string text) =>
            Keywords.FindAll(k => Regex.IsMatch(text, $@"\b{Regex.Escape(k.NameEn)}\b")).ConvertAll(k => k.Id).ToArray();

        // Fill a text template like "Deal {d}." from a card's values.
        public static string Fill(string text, Dictionary<string, int> values) =>
            text == null ? null : Regex.Replace(text, @"\{(\w+)\}", m => values.TryGetValue(m.Groups[1].Value, out var n) ? n.ToString() : m.Value);

        static CardDef BuildOne(Dictionary<string, object> card, Dictionary<string, object> upgrade, Dictionary<string, object> texts)
        {
            string id = MiniJson.S(card, "id");
            string where = $"card \"{id}\"{(upgrade != null ? " (upgraded)" : "")}";
            var values = Effects.ReadInts(MiniJson.Get(card, "values"));
            if (upgrade != null) foreach (var kv in Effects.ReadInts(MiniJson.Get(upgrade, "values"))) values[kv.Key] = kv.Value;
            int cost = upgrade != null && MiniJson.Get(upgrade, "cost") is double c ? (int)c : MiniJson.I(card, "cost");
            var effects = Effects.Compile((upgrade != null ? MiniJson.Get(upgrade, "effects") : null) ?? MiniJson.Get(card, "effects"), where);

            var t = TextOf(texts, id, "card");
            var lines = MiniJson.O(upgrade != null && MiniJson.Get(MiniJson.O(MiniJson.Get(t, "upgrade")), "text") is object ut ? ut : MiniJson.Get(t, "text"));
            string text = Fill(LinesIn(lines, "en", "\n"), values);
            string plus = upgrade != null ? "+" : "";

            var def = new CardDef
            {
                Id = id,
                Name = NameIn(t, "en") + plus,
                NameZh = NameIn(t, "zh") is string zhName ? zhName + plus : null,
                Owner = MiniJson.S(card, "owner", Owners.Elf),
                Tags = MiniJson.Strings(card, "tags"),
                Type = MiniJson.S(card, "type", CardTypes.Attack),
                Rarity = MiniJson.S(card, "rarity", "common"),
                Art = MiniJson.S(card, "art"),
                Keywords = KeywordsIn(text),
                Cost = cost,
                Values = values,
                Effects = effects,
                Text = text,
                TextZh = Fill(LinesIn(lines, "zh", "\n"), values),
                IsUpgraded = upgrade != null,
                Strike = MiniJson.S(card, "strike"),
            };
            foreach (var kv in MiniJson.O(MiniJson.Get(card, "sfx"))) def.Sfx[kv.Key] = kv.Value as string;
            def.Play = ctx => Effects.Run(effects, ctx, values);
            return def;
        }

        static Dictionary<string, CardDef> Build()
        {
            _ = Keywords; // the Combo rules and keyword effects first
            var texts = MiniJson.O(MiniJson.Get(GameData.TextCards, "cards"));
            var all = new Dictionary<string, CardDef>();
            foreach (var o in MiniJson.A(MiniJson.Get(GameData.Cards, "cards")))
            {
                var card = MiniJson.O(o);
                if (card.ContainsKey("_section")) continue;
                var baseDef = BuildOne(card, null, texts);
                var up = MiniJson.Get(card, "upgrade") as Dictionary<string, object>;
                if (up != null) baseDef.Upgraded = BuildOne(card, up, texts);
                all[baseDef.Id] = baseDef;
            }

            // Every name a formula reads must exist; cards drawn by name and keywords run must too.
            foreach (var c in all.Values)
                foreach (var d in new[] { c, c.Upgraded })
                {
                    if (d == null) continue;
                    foreach (var n in Effects.Names(d.Effects))
                        if (!Effects.Known(n, d.Values)) throw new Exception($"card \"{c.Id}\": a formula reads \"{n}\", which is not one of its values or a game name");
                    CheckRefs(c.Id, d.Effects, all);
                }
            foreach (var kv in Effects.KeywordSteps)
                foreach (var n in Effects.Names(kv.Value.Steps))
                    if (!Effects.Known(n, kv.Value.Values)) throw new Exception($"keyword \"{kv.Key}\": a formula reads \"{n}\", which is not one of its values or a game name");
            foreach (var kv in HitTypes)
                foreach (var f in new[] { kv.Value.Gain, kv.Value.BonusDamage })
                    if (f != null) foreach (var n in f.Names)
                        if (!Effects.Known(n, new Dictionary<string, int>())) throw new Exception($"combo rules, hit type \"{kv.Key}\": a formula reads \"{n}\", which is not a game name or a turn stat");
            return all;
        }

        static void CheckRefs(string id, List<Step> steps, Dictionary<string, CardDef> all)
        {
            foreach (var s in steps)
            {
                if (s.Op == "draw" && s.Card != null && !all.ContainsKey(s.Card)) throw new Exception($"card \"{id}\" draws unknown card \"{s.Card}\"");
                if (s.Op == "keyword" && !Effects.KeywordSteps.ContainsKey(s.Id)) throw new Exception($"card \"{id}\" runs keyword \"{s.Id}\", which has no effects");
                foreach (var sub in new[] { s.Steps, s.Then, s.Else }) if (sub != null) CheckRefs(id, sub, all);
            }
        }
    }
}
