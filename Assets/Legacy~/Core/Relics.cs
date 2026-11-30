// Relics (js/relics.js): passives bought in a location's shops, lost when it ends. Entirely
// data: Resources/Data/relics.json (values, price, rule changes as formulas, and triggers whose
// steps run on the card calculator, Core/Cards/Effects.cs) and Data/text/relics.json (names
// and text in each language, templates filled from the values). Triggers become the hooks:
//   turnStart -> OnRoundStart, turnEnd -> OnRoundEnd, play -> OnPlay, hit -> OnHit
// A trigger may have a when formula (fire only if true); a hit trigger can read damage.

using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace AdvDeck.Core
{
    public sealed class RelicDef : Hooks
    {
        public string Id;
        string _name, _nameZh;
        public string Name { get => Lang.Pick(_name, _nameZh); set => _name = value; }
        public string NameZh { get => _nameZh; set => _nameZh = value; }
        string _text, _textZh;
        public string Text { get => Lang.Pick(_text, _textZh); set => _text = value; }
        public string TextZh { get => _textZh; set => _textZh = value; }
        public int Price;
        public Dictionary<string, int> Values = new Dictionary<string, int>();
        public Action<RuleSet> Rules;
    }

    [NoAutoStaticsCleanup] // built once from read-only data
    public static class Relics
    {
        static List<RelicDef> _all;
        public static List<RelicDef> All => _all ??= Build();
        public static RelicDef Get(string id) => All.Find(r => r.Id == id);

        sealed class Trigger { public Formula When; public List<Step> Steps; }

        // The rule fields relics may add to (RuleSet), by their data names (js/data.js RULES).
        static readonly Dictionary<string, Action<RuleSet, int>> RuleFields = new Dictionary<string, Action<RuleSet, int>>
        {
            ["handSize"] = (r, n) => r.HandSize += n,
            ["actionPoints"] = (r, n) => r.ActionPoints += n,
            ["roundsPerWave"] = (r, n) => r.RoundsPerWave += n,
            ["bossRoundsPerWave"] = (r, n) => r.BossRoundsPerWave += n,
            ["discardsPerWave"] = (r, n) => r.DiscardsPerWave += n,
            ["tokensPerUnusedRound"] = (r, n) => r.TokensPerUnusedRound += n,
            ["maxReplays"] = (r, n) => r.MaxReplays += n,
        };

        sealed class ValuesEnv : IFormulaEnv
        {
            readonly Dictionary<string, int> _v;
            public ValuesEnv(Dictionary<string, int> v) { _v = v; }
            public object Get(string name) => _v.TryGetValue(name, out int n) ? n : (object)null;
            public int Owned(string id) => 0;
        }

        static List<RelicDef> Build()
        {
            _ = Cards.All; // cards first: they register the this-turn stats relic formulas may read
            var texts = MiniJson.O(MiniJson.Get(GameData.TextRelics, "relics"));
            var list = new List<RelicDef>();
            foreach (var o in MiniJson.A(MiniJson.Get(GameData.Relics, "relics")))
            {
                var d = MiniJson.O(o);
                string id = MiniJson.S(d, "id");
                string where = $"relic \"{id}\"";
                var values = Effects.ReadInts(MiniJson.Get(d, "values"));
                var r = new RelicDef { Id = id, Price = MiniJson.I(d, "price"), Values = values };

                // Text: name and lines in each language, filled from the values.
                var t = MiniJson.O(MiniJson.Get(texts, id));
                var name = MiniJson.O(MiniJson.Get(t, "name"));
                var text = MiniJson.O(MiniJson.Get(t, "text"));
                if (MiniJson.S(name, "en") == null || !(MiniJson.Get(text, "en") is List<object> en))
                    throw new Exception($"{where} has no name or text in Data/text/relics.json");
                r.Name = MiniJson.S(name, "en");
                r.NameZh = MiniJson.S(name, "zh");
                r.Text = Cards.Fill(string.Join(" ", en.ConvertAll(x => x as string)), values);
                if (MiniJson.Get(text, "zh") is List<object> zh) r.TextZh = Cards.Fill(string.Join("", zh.ConvertAll(x => x as string)), values);

                // Rules: each a formula over the relic's values, added to the base rule while owned.
                var rules = new List<(Action<RuleSet, int> Add, Formula F)>();
                foreach (var kv in MiniJson.O(MiniJson.Get(d, "rules")))
                {
                    if (!RuleFields.TryGetValue(kv.Key, out var add)) throw new Exception($"{where}: no rule \"{kv.Key}\"");
                    rules.Add((add, Formula.Compile(kv.Value, $"{where} rule {kv.Key}")));
                }
                if (rules.Count > 0)
                {
                    var env = new ValuesEnv(values);
                    r.Rules = rs => { foreach (var (add, f) in rules) add(rs, (int)Math.Floor(f.Number(env))); };
                }

                // Triggers -> hooks.
                var byHook = new Dictionary<string, List<Trigger>>();
                var trig = MiniJson.A(MiniJson.Get(d, "triggers"));
                for (int i = 0; i < trig.Count; i++)
                {
                    var td = MiniJson.O(trig[i]);
                    string at = $"{where}, trigger {i + 1}";
                    string on = MiniJson.S(td, "on");
                    if (on != "turnStart" && on != "turnEnd" && on != "play" && on != "hit")
                        throw new Exception($"{at}: unknown \"on\" \"{on}\" (use turnStart, turnEnd, play, hit)");
                    var tr = new Trigger
                    {
                        When = MiniJson.Get(td, "when") is object w ? Formula.Compile(w, at) : null,
                        Steps = Effects.Compile(MiniJson.Get(td, "steps") ?? new List<object>(), at),
                    };
                    var extra = on == "hit" ? new[] { "damage" } : new string[0];
                    var names = Effects.Names(tr.Steps);
                    if (tr.When != null) names.UnionWith(tr.When.Names);
                    foreach (var n in names)
                        if (!Effects.Known(n, values, extra)) throw new Exception($"{at}: a formula reads \"{n}\", which is not one of its values or a game name");
                    if (!byHook.TryGetValue(on, out var l)) byHook[on] = l = new List<Trigger>();
                    l.Add(tr);
                }

                void Fire(List<Trigger> ts, CardContext ctx, Dictionary<string, int> v)
                {
                    foreach (var tr in ts)
                    {
                        if (tr.When != null && !tr.When.Truthy(Effects.MakeEnv(ctx, v))) continue;
                        Effects.Run(tr.Steps, ctx, v);
                    }
                }
                if (byHook.TryGetValue("turnStart", out var ts1)) r.OnRoundStart = ctx => Fire(ts1, ctx, values);
                if (byHook.TryGetValue("turnEnd", out var ts2)) r.OnRoundEnd = ctx => Fire(ts2, ctx, values);
                if (byHook.TryGetValue("play", out var ts3)) r.OnPlay = (ctx, def) => Fire(ts3, ctx, values);
                if (byHook.TryGetValue("hit", out var ts4))
                    r.OnHit = (ctx, hit) => Fire(ts4, ctx, new Dictionary<string, int>(values) { ["damage"] = hit.Amount });
                list.Add(r);
            }
            return list;
        }
    }
}
