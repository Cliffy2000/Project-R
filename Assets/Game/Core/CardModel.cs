// Card and deck definitions (engine.js header). Cards and decks come from the shared
// JSON data (Resources/Data); what each card does is in Core/Cards/Effects.cs.
//
// CARD: Id, Name, Owner ("elf" | "mage" | "neutral"), Tags ("arrow", "sword", "lightning",
//   "staff", ...), Cost, Text (filled from Values), Keywords, optional CostFn(query) for a
//   dynamic cost, Play(ctx). Upgraded is the card's upgraded version (or null).
// DECK: Id, Name, Pairing, Description, List (deck ids), Pool (ids the shop offers),
//   Counters (key, label, scope "round" | "wave"), hooks OnHit / OnPlay / OnRoundStart /
//   OnRoundEnd, combined from the deck's mechanics (Core/Mechanics.cs).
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
        public string[] Keywords = Array.Empty<string>();
        public int Cost;
        public string Text;
        public Dictionary<string, int> Values = new Dictionary<string, int>();
        public bool IsUpgraded;
        public CardDef Upgraded; // the upgraded version, on a base card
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

    // Combat hooks shared by decks (from mechanics) and relics.
    public class Hooks
    {
        public Action<CardContext, HitInfo> OnHit;
        public Action<CardContext, CardDef> OnPlay;
        public Action<CardContext> OnRoundStart;
        public Action<CardContext> OnRoundEnd;
    }

    public sealed class DeckDef : Hooks
    {
        public string Id;
        public string Name;
        public string Pairing;
        public string Description;
        public string[] List;
        public string[] Pool = Array.Empty<string>();
        public CounterDef[] Counters = Array.Empty<CounterDef>();

        public DeckDef Copy() => (DeckDef)MemberwiseClone();
    }

    // The run's rules (data.js RULES), which relics may change.
    public sealed class RuleSet
    {
        public int HandSize = GameConfig.Rules.HandSize;
        public int ActionPoints = GameConfig.Rules.ActionPoints;
        public int RoundsPerWave = GameConfig.Rules.RoundsPerWave;
        public int TokensPerUnusedRound = GameConfig.Rules.TokensPerUnusedRound;
        public int LodgeCap = GameConfig.Rules.LodgeCap;
        public RuleSet Copy() => (RuleSet)MemberwiseClone();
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
        public bool Once;  // a Round bonus that only applies to the first matching hit
        public int Times;
        public bool Used;
        public Mod Copy() => (Mod)MemberwiseClone();
    }

    // The card context passed to Play() and to deck and relic hooks.
    public sealed class CardContext
    {
        readonly GameState _s;
        readonly List<GameEvent> _events;

        public readonly CardDef Def;
        public readonly Wave Enemy;

        internal CardContext(GameState s, CardDef def, List<GameEvent> events)
        {
            _s = s; Def = def; _events = events; Enemy = s.WaveIndex < s.Waves.Count ? s.CurrentEnemy : null;
        }

        public CardDef Prev => _s.Played.Count > 0 ? _s.Played[_s.Played.Count - 1] : null;
        public IReadOnlyList<CardDef> Played => _s.Played;
        public int HitsThisRound => _s.HitsThisRound;
        public int Round => _s.Round;

        // ---------- Counters ('lodged' is built in, capped at the run's LodgeCap) ----------

        public int Get(string key) => _s.Counters.TryGetValue(key, out var v) ? v : 0;

        public void Set(string key, int v)
        {
            int cap = key == "lodged" ? _s.Rules.LodgeCap : int.MaxValue;
            int from = Get(key);
            int to = Math.Max(0, Math.Min(cap, v));
            _s.Counters[key] = to;
            if (to != from) _events.Add(new GameEvent { Type = GameEventType.Counter, Key = key, From = from, To = to });
        }

        public void Add(string key, int n) => Set(key, Get(key) + n);

        // ---------- Damage ----------

        // Damage that is NOT a hit (explosions, discharges).
        public int Damage(int amount)
        {
            if (Enemy == null || Enemy.Hp <= 0 || amount <= 0) return 0;
            int dealt = amount;
            Enemy.Hp = Math.Max(0, Enemy.Hp - dealt);
            _events.Add(new GameEvent { Type = GameEventType.Damage, Amount = dealt, Hit = false, Tags = Def?.Tags, Owner = Def?.Owner });
            return dealt;
        }

        // One damage instance that counts as a HIT: applies hit bonuses, fires the deck's and
        // relics' OnHit. Arrow-tagged hits lodge 1 arrow unless lodge says otherwise.
        public int Hit(int amount, int? lodge = null)
        {
            if (Enemy == null || Enemy.Hp <= 0) return 0;
            int total = amount;
            foreach (var m in _s.Mods)
            {
                if (m.Type != ModType.HitBonus || (m.Match != null && !m.Match(Def))) continue;
                total += m.Amount;
                if (m.Duration == ModDuration.Next || m.Once) m.Used = true;
            }
            _s.Mods.RemoveAll(m => m.Used);

            int dealt = Math.Max(0, total);
            Enemy.Hp = Math.Max(0, Enemy.Hp - dealt);
            _s.HitsThisRound += 1;
            _events.Add(new GameEvent { Type = GameEventType.Damage, Amount = dealt, Hit = true, Tags = Def?.Tags, Owner = Def?.Owner });

            int lodged = lodge ?? (Def != null && Def.HasTag("arrow") ? 1 : 0);
            if (lodged != 0) Add("lodged", lodged);
            GameEngine.Fire(_s, h => h.OnHit?.Invoke(this, new HitInfo(dealt, Def)));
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

        // +damage to later hits; match filters by the card dealing the hit. Next lasts until
        // used; Round lasts all round (once: first matching hit only).
        public void BonusHits(int amount, Func<CardDef, bool> match = null, ModDuration duration = ModDuration.Next, bool once = false) =>
            _s.Mods.Add(new Mod { Type = ModType.HitBonus, Amount = amount, Match = match, Duration = duration, Once = once });

        // The next played card matching match resolves its Play() extra times.
        public void RepeatNext(Func<CardDef, bool> match = null, int times = 1) =>
            _s.Mods.Add(new Mod { Type = ModType.Repeat, Match = match, Times = times, Duration = ModDuration.Round });
    }
}
