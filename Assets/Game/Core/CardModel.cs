// Card and deck definitions (engine.js header). Cards and decks are data plus small
// effect functions; see Core/Cards and Core/Decks.
//
// CARD: Id, Name, Owner ("elf" | "mage" | "neutral"), Tags ("arrow", "sword", "lightning",
//   "staff", ...), Cost, Text, optional CostFn(query) for a dynamic cost, Play(ctx).
// DECK: Id, Name, Pairing, Description, Cards (id -> def), List (deck ids),
//   Counters (key, label, scope "round" | "wave"), hooks OnHit / OnPlay / OnRoundStart.
//   Hooks must not call ctx.Hit (no recursion); use ctx.Damage or counters.

using System;
using System.Collections.Generic;

namespace AdvDeck.Core
{
    public static class Owners
    {
        public const string Elf = "elf", Mage = "mage", Neutral = "neutral";
    }

    public sealed class CardDef
    {
        public string Id;
        public string Name;
        public string Owner = Owners.Neutral;
        public string[] Tags = Array.Empty<string>();
        public int Cost;
        public string Text;
        public Func<CostQuery, int> CostFn; // optional dynamic cost
        public Action<CardContext> Play;

        public bool HasTag(string tag) => Array.IndexOf(Tags, tag) >= 0;
    }

    public sealed class CounterDef
    {
        public string Key;
        public string Label;
        public string Scope = "round"; // "round" | "wave"
    }

    public readonly struct HitInfo
    {
        public readonly int Amount;
        public readonly CardDef Def;
        public HitInfo(int amount, CardDef def) { Amount = amount; Def = def; }
    }

    public sealed class DeckDef
    {
        public string Id;
        public string Name;
        public string Pairing;
        public string Description;
        public Dictionary<string, CardDef> Cards;
        public string[] List;
        public CounterDef[] Counters = Array.Empty<CounterDef>();
        public Action<CardContext, HitInfo> OnHit;
        public Action<CardContext, CardDef> OnPlay;
        public Action<CardContext> OnRoundStart;

        public DeckDef Copy() => (DeckDef)MemberwiseClone();

        // Merges card maps (later maps win), like { ...COMMON_CARDS, ...LIGHTNING_CARDS }.
        public static Dictionary<string, CardDef> Merge(params Dictionary<string, CardDef>[] maps)
        {
            var all = new Dictionary<string, CardDef>();
            foreach (var m in maps) foreach (var kv in m) all[kv.Key] = kv.Value;
            return all;
        }
    }

    // What a CostFn can read: q = { prev, played, hitsThisRound, get(key) }.
    public sealed class CostQuery
    {
        readonly GameState _s;
        internal CostQuery(GameState s) { _s = s; }
        public CardDef Prev => _s.Played.Count > 0 ? _s.Played[_s.Played.Count - 1] : null;
        public IReadOnlyList<CardDef> Played => _s.Played;
        public int HitsThisRound => _s.HitsThisRound;
        public int Get(string key) => _s.Counters.TryGetValue(key, out var v) ? v : 0;
    }

    public enum ModType { HitBonus, Repeat }
    public enum ModDuration { Next, Round }

    // Pending hit bonuses and repeats.
    public sealed class Mod
    {
        public ModType Type;
        public int Amount;
        public Func<CardDef, bool> Match;
        public ModDuration Duration;
        public int Times;
        public bool Used;
        public Mod Copy() => (Mod)MemberwiseClone();
    }

    // The card context passed to Play() and to deck hooks.
    public sealed class CardContext
    {
        readonly GameState _s;
        readonly List<GameEvent> _events;

        public readonly CardDef Def;
        public readonly Wave Enemy;

        internal CardContext(GameState s, CardDef def, List<GameEvent> events)
        {
            _s = s; Def = def; _events = events; Enemy = s.CurrentEnemy;
        }

        public CardDef Prev => _s.Played.Count > 0 ? _s.Played[_s.Played.Count - 1] : null;
        public IReadOnlyList<CardDef> Played => _s.Played;
        public int HitsThisRound => _s.HitsThisRound;

        // ---------- Counters ('lodged' is built in, capped at Rules.LodgeCap) ----------

        public int Get(string key) => _s.Counters.TryGetValue(key, out var v) ? v : 0;

        public void Set(string key, int v)
        {
            int cap = key == "lodged" ? GameConfig.Rules.LodgeCap : int.MaxValue;
            _s.Counters[key] = Math.Max(0, Math.Min(cap, v));
        }

        public void Add(string key, int n) => Set(key, Get(key) + n);

        // ---------- Damage ----------

        // Damage that is NOT a hit (explosions, discharges).
        public int Damage(int amount)
        {
            if (Enemy.Hp <= 0 || amount <= 0) return 0;
            int dealt = amount;
            Enemy.Hp = Math.Max(0, Enemy.Hp - dealt);
            _events.Add(new GameEvent { Type = GameEventType.Damage, Amount = dealt, Hit = false });
            return dealt;
        }

        // One damage instance that counts as a HIT: applies hit bonuses, fires the deck's
        // OnHit. Arrow-tagged hits lodge 1 arrow unless lodge says otherwise.
        public int Hit(int amount, int? lodge = null)
        {
            if (Enemy.Hp <= 0) return 0;
            int total = amount;
            foreach (var m in _s.Mods)
            {
                if (m.Type != ModType.HitBonus || (m.Match != null && !m.Match(Def))) continue;
                total += m.Amount;
                if (m.Duration == ModDuration.Next) m.Used = true;
            }
            _s.Mods.RemoveAll(m => m.Used);

            int dealt = Math.Max(0, total);
            Enemy.Hp = Math.Max(0, Enemy.Hp - dealt);
            _s.HitsThisRound += 1;
            _events.Add(new GameEvent { Type = GameEventType.Damage, Amount = dealt, Hit = true });

            int lodged = lodge ?? (Def != null && Def.HasTag("arrow") ? 1 : 0);
            if (lodged != 0) Add("lodged", lodged);
            _s.DeckDef.OnHit?.Invoke(this, new HitInfo(dealt, Def));
            return dealt;
        }

        // Several hits in a row.
        public int Hits(int times, int amount, int? lodge = null)
        {
            int sum = 0;
            for (int i = 0; i < times; i++) sum += Hit(amount, lodge);
            return sum;
        }

        public void Draw(int n) => GameEngine.DrawCards(_s, n, _events);
        public void GainAp(int n) => _s.Ap += n;

        // +damage to later hits; match filters by the card dealing the hit.
        public void BonusHits(int amount, Func<CardDef, bool> match = null, ModDuration duration = ModDuration.Next) =>
            _s.Mods.Add(new Mod { Type = ModType.HitBonus, Amount = amount, Match = match, Duration = duration });

        // The next played card matching match resolves its Play() extra times.
        public void RepeatNext(Func<CardDef, bool> match = null, int times = 1) =>
            _s.Mods.Add(new Mod { Type = ModType.Repeat, Match = match, Times = times, Duration = ModDuration.Round });
    }
}
