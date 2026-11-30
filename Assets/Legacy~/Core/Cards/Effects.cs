// The card calculator (js/cards/effects.js): runs a card's (or relic trigger's, or keyword's)
// effect list from the data step by step. Steps are compiled once when the data loads, so a
// typo fails at startup with the card's id. Formulas are in Core/Cards/Formula.cs.
//
// STEPS ("op" plus formula fields; see js/cards/effects.js for the full description)
//   attack { hits = 1, damage }     gainCombo { amount }     setCombo { value }
//   draw { count = 1 } | { card }   nextAttack { hits, hitsPer, replayPer }
//   turnBonus { stat, amount }      repeat { times, steps }  if { when, then, else }
//   keyword { id, with }            gainAp { amount }
//   hitBonus { amount, duration: next | turn, once, match: tag }
//
// NAMES a formula can read: the values; combo, color, ramp, hits, round, ap, hand, deck,
// copies; this-turn stats (turnBonus names, 0 until raised); owned('id'); and, in a relic's
// hit trigger, damage.

using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace AdvDeck.Core
{
    public sealed class Step
    {
        public string Op;
        public Formula Hits, Damage, Amount, Value, Count, HitsPer, ReplayPer, Times, When;
        public string Card, Stat, Id, Match;
        public bool Once;
        public ModDuration Duration = ModDuration.Next;
        public List<Step> Steps, Then, Else;
        public Dictionary<string, int> With;
    }

    [NoAutoStaticsCleanup] // filled once from read-only data
    public static class Effects
    {
        // This-turn stats: every name a turnBonus step raises, plus any the keyword rules declare.
        public static readonly HashSet<string> TurnStats = new HashSet<string>();

        // Names the game provides to every formula.
        public static readonly HashSet<string> GameNames = new HashSet<string> { "combo", "color", "ramp", "hits", "round", "ap", "hand", "deck", "copies" };

        // Keyword effect lists by id (data/keywords.json "effects").
        public static readonly Dictionary<string, (List<Step> Steps, Dictionary<string, int> Values)> KeywordSteps =
            new Dictionary<string, (List<Step>, Dictionary<string, int>)>();

        static readonly Dictionary<string, string[]> Ops = new Dictionary<string, string[]>
        {
            ["attack"] = new[] { "hits", "damage" },
            ["gainCombo"] = new[] { "amount" },
            ["setCombo"] = new[] { "value" },
            ["draw"] = new[] { "count" },
            ["nextAttack"] = new[] { "hits", "hitsPer", "replayPer" },
            ["turnBonus"] = new[] { "amount" },
            ["repeat"] = new[] { "times" },
            ["if"] = new[] { "when" },
            ["keyword"] = new string[0],
            ["gainAp"] = new[] { "amount" },
            ["hitBonus"] = new[] { "amount" },
        };
        static readonly Dictionary<string, string[]> Required = new Dictionary<string, string[]>
        {
            ["attack"] = new[] { "damage" }, ["gainCombo"] = new[] { "amount" }, ["setCombo"] = new[] { "value" },
            ["turnBonus"] = new[] { "stat", "amount" }, ["repeat"] = new[] { "times", "steps" }, ["if"] = new[] { "when", "then" },
            ["keyword"] = new[] { "id" }, ["gainAp"] = new[] { "amount" }, ["hitBonus"] = new[] { "amount" },
        };

        // Steps from the data -> steps with compiled formulas (throws on a bad step or formula).
        public static List<Step> Compile(object raw, string where)
        {
            if (!(raw is List<object> list)) throw new Exception($"{where}: \"effects\" must be a list of steps");
            var steps = new List<Step>();
            for (int i = 0; i < list.Count; i++)
            {
                string at = $"{where}, step {i + 1}";
                var d = MiniJson.O(list[i]);
                string op = MiniJson.S(d, "op");
                if (op == null || !Ops.ContainsKey(op)) throw new Exception($"{at}: unknown op \"{op}\"");
                if (Required.TryGetValue(op, out var req))
                    foreach (var k in req) if (MiniJson.Get(d, k) == null) throw new Exception($"{at}: \"{op}\" needs \"{k}\"");
                var s = new Step { Op = op };
                Formula F(string key) => MiniJson.Get(d, key) is object v ? Formula.Compile(v, at) : null;
                foreach (var k in Ops[op])
                {
                    var f = F(k);
                    switch (k)
                    {
                        case "hits": s.Hits = f; break;
                        case "damage": s.Damage = f; break;
                        case "amount": s.Amount = f; break;
                        case "value": s.Value = f; break;
                        case "count": s.Count = f; break;
                        case "hitsPer": s.HitsPer = f; break;
                        case "replayPer": s.ReplayPer = f; break;
                        case "times": s.Times = f; break;
                        case "when": s.When = f; break;
                    }
                }
                if (op == "draw") s.Card = MiniJson.S(d, "card");
                if (op == "turnBonus") { s.Stat = MiniJson.S(d, "stat"); TurnStats.Add(s.Stat); }
                if (op == "repeat") s.Steps = Compile(MiniJson.Get(d, "steps"), $"{at} (repeat)");
                if (op == "if")
                {
                    s.Then = Compile(MiniJson.Get(d, "then"), $"{at} (then)");
                    s.Else = MiniJson.Get(d, "else") != null ? Compile(MiniJson.Get(d, "else"), $"{at} (else)") : new List<Step>();
                }
                if (op == "keyword") { s.Id = MiniJson.S(d, "id"); s.With = ReadInts(MiniJson.Get(d, "with")); }
                if (op == "hitBonus")
                {
                    string dur = MiniJson.S(d, "duration");
                    if (dur != null && dur != "next" && dur != "turn") throw new Exception($"{at}: duration is 'next' or 'turn'");
                    s.Duration = dur == "turn" ? ModDuration.Round : ModDuration.Next;
                    s.Once = MiniJson.B(d, "once");
                    s.Match = MiniJson.S(d, "match");
                }
                steps.Add(s);
            }
            return steps;
        }

        public static Dictionary<string, int> ReadInts(object o)
        {
            var d = new Dictionary<string, int>();
            foreach (var kv in MiniJson.O(o)) if (kv.Value is double n) d[kv.Key] = (int)Math.Round(n);
            return d;
        }

        // Every name a list of steps reads (for checks).
        public static HashSet<string> Names(List<Step> steps, HashSet<string> o = null)
        {
            o ??= new HashSet<string>();
            foreach (var s in steps)
            {
                foreach (var f in new[] { s.Hits, s.Damage, s.Amount, s.Value, s.Count, s.HitsPer, s.ReplayPer, s.Times, s.When })
                    if (f != null) o.UnionWith(f.Names);
                foreach (var sub in new[] { s.Steps, s.Then, s.Else }) if (sub != null) Names(sub, o);
            }
            return o;
        }

        // A name is known: a value, a game name or a this-turn stat.
        public static bool Known(string n, IDictionary<string, int> values, params string[] extra) =>
            values.ContainsKey(n) || GameNames.Contains(n) || TurnStats.Contains(n) || Array.IndexOf(extra, n) >= 0;

        // What a formula can read: the given values first, then the live game (read when it's
        // evaluated, so a damage formula sees the Combo before each hit).
        sealed class Env : IFormulaEnv
        {
            readonly CardContext _c;
            readonly IDictionary<string, int> _v;
            public Env(CardContext c, IDictionary<string, int> v) { _c = c; _v = v; }

            public object Get(string name)
            {
                if (_v != null && _v.TryGetValue(name, out int n)) return n;
                switch (name)
                {
                    case "combo": return _c.Combo;
                    case "color": return _c.ComboColor ?? "";
                    case "ramp": return _c.Ramp;
                    case "hits": return _c.HitsThisRound;
                    case "round": return _c.Round;
                    case "ap": return _c.Ap;
                    case "hand": return _c.HandSize;
                    case "deck": return _c.DeckSize;
                    case "copies": return _c.Def != null ? _c.Owned(_c.Def.Id) : 0;
                }
                if (_c.Turn.Stats.TryGetValue(name, out int t)) return t;
                if (TurnStats.Contains(name)) return 0;
                return null;
            }

            public int Owned(string id) => _c.Owned(id);
        }

        public static IFormulaEnv MakeEnv(CardContext ctx, IDictionary<string, int> values = null) => new Env(ctx, values);

        // Run steps for a card being played (or a relic trigger, or a keyword).
        public static void Run(List<Step> steps, CardContext ctx, IDictionary<string, int> values)
        {
            var env = new Env(ctx, values);
            int Num(Formula f) => (int)Math.Floor(f.Number(env));
            foreach (var s in steps)
            {
                switch (s.Op)
                {
                    case "attack":
                        ctx.Attack(s.Hits != null ? Num(s.Hits) : 1, () => s.Damage.Number(env));
                        break;
                    case "gainCombo": ctx.GainCombo(Num(s.Amount)); break;
                    case "setCombo": ctx.SetCombo(Num(s.Value)); break;
                    case "draw":
                        if (s.Card != null) ctx.DrawCard(s.Card);
                        else ctx.Draw(s.Count != null ? Num(s.Count) : 1);
                        break;
                    case "nextAttack":
                        ctx.BuffNextAttack(
                            hits: s.Hits != null ? Num(s.Hits) : 0,
                            hitsPer: s.HitsPer != null ? Num(s.HitsPer) : 0,
                            replayPer: s.ReplayPer != null ? Num(s.ReplayPer) : 0);
                        break;
                    case "turnBonus":
                        ctx.Turn.Stats.TryGetValue(s.Stat, out int cur);
                        ctx.Turn.Stats[s.Stat] = cur + Num(s.Amount);
                        break;
                    case "repeat":
                    {
                        int n = Num(s.Times);
                        for (int i = 0; i < n; i++) Run(s.Steps, ctx, values);
                        break;
                    }
                    case "if": Run(s.When.Truthy(env) ? s.Then : s.Else, ctx, values); break;
                    case "keyword":
                    {
                        if (!KeywordSteps.TryGetValue(s.Id, out var kw)) throw new Exception($"No keyword \"{s.Id}\" with effects");
                        var merged = new Dictionary<string, int>(kw.Values);
                        if (values != null) foreach (var kv in values) merged[kv.Key] = kv.Value;
                        foreach (var kv in s.With) merged[kv.Key] = kv.Value;
                        Run(kw.Steps, ctx, merged);
                        break;
                    }
                    case "gainAp": ctx.GainAp(Num(s.Amount)); break;
                    case "hitBonus":
                    {
                        string tag = s.Match;
                        ctx.BonusHits(Num(s.Amount), tag != null ? (Func<CardDef, bool>)(d => d != null && d.HasTag(tag)) : null, s.Duration, s.Once);
                        break;
                    }
                }
            }
        }
    }
}
