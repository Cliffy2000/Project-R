// Combat and map rules. Pure state changes, no UI types (engine.js).
// Actions return a list of events the presentation layer can animate.
// The card and deck API is documented in CardModel.cs.
//
// The player's game: the world map, every deck they own (one is active) and the gems
// they've earned. Shop changes apply to the active deck. Tokens and relics are earned
// and spent within one location and reset when it ends.

using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace AdvDeck.Core
{
    // Map: between locations. Cleared: a location's boss is down. Won: every location cleared.
    public enum Phase { Map, Combat, Between, Cleared, Won, Lost }

    public sealed class Card
    {
        public readonly int Uid;
        public readonly string Id;
        public bool Upgraded;
        public Card(int uid, string id) { Uid = uid; Id = id; }
    }

    public sealed class Wave
    {
        public string Name;
        public int Hp;
        public int MaxHp;
        public bool Boss;
        public int DropTokens, DropGems;
        public Wave Copy() => (Wave)MemberwiseClone();
    }

    public sealed class Reward
    {
        public int Tokens;
        public int Gems;
        public int UnusedRounds;
        public int Bonus; // tokens for unused rounds
    }

    public enum GameEventType { Play, Damage, Counter, Draw, Defeated, Lost, NewRound }

    public sealed class GameEvent
    {
        public GameEventType Type;
        public Card Card;
        public int Amount;
        public bool Hit;       // damage events: true for hits, false for non-hit damage
        public string[] Tags;  // damage events: the source card's tags
        public string Owner;   // damage events: the source card's owner
        public string Key;     // counter events
        public int From, To;   // counter events
        public Reward Reward;
    }

    public readonly struct CounterValue
    {
        public readonly CounterDef Def;
        public readonly int Value;
        public CounterValue(CounterDef def, int value) { Def = def; Value = value; }
    }

    public sealed class GameState
    {
        public Phase Phase = Phase.Map;
        public LocationDef Location;                   // the location being fought
        public List<string> Cleared = new List<string>();
        public Dictionary<string, List<Card>> Decks = new Dictionary<string, List<Card>>(); // owned decks' cards
        public string ActiveDeck;
        public DeckDef DeckDef;
        public RuleSet Rules = new RuleSet();
        public List<string> Relics = new List<string>(); // this location only, in purchase order
        public int Gems;                                 // kept for the whole game
        public ShopState Shop;
        public int Removals;
        public List<CounterDef> CounterDefs = new List<CounterDef>();
        public List<Wave> Waves = new List<Wave>();
        public int WaveIndex;
        public int Round = 1;
        public int Ap = GameConfig.Rules.ActionPoints;
        public List<Card> Deck = new List<Card>();      // the active deck (same list as Decks[ActiveDeck])
        public List<Card> DrawPile = new List<Card>();
        public List<Card> Hand = new List<Card>();
        public List<Card> Discard = new List<Card>();
        public int Tokens;                              // this location only
        public Reward LastReward;
        public Dictionary<string, int> Counters = new Dictionary<string, int>();
        public List<Mod> Mods = new List<Mod>();          // pending hit bonuses and repeats
        public List<CardDef> Played = new List<CardDef>(); // defs played this round, in order
        public int HitsThisRound;
        public Random Rng;

        public Wave CurrentEnemy => WaveIndex < Waves.Count ? Waves[WaveIndex] : null;

        // Deep copy for search-based simulations (shares the random generator).
        public GameState Clone()
        {
            var c = (GameState)MemberwiseClone();
            c.Waves = Waves.ConvertAll(w => w.Copy());
            c.DrawPile = new List<Card>(DrawPile);
            c.Hand = new List<Card>(Hand);
            c.Discard = new List<Card>(Discard);
            c.Counters = new Dictionary<string, int>(Counters);
            c.Mods = Mods.ConvertAll(m => m.Copy());
            c.Played = new List<CardDef>(Played);
            return c;
        }
    }

    // Card uids only need to be unique; carrying the counter across play sessions is harmless.
    [NoAutoStaticsCleanup]
    public static class GameEngine
    {
        static int _nextUid = 1;

        static readonly CounterDef[] BuiltinCounters =
        {
            new CounterDef { Key = "lodged", Label = "Lodged arrows", Scope = "wave" },
        };

        public static Card MakeCard(string id) => new Card(_nextUid++, id);

        public static void Shuffle<T>(List<T> list, Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        // ---------- Game and map ----------

        public static GameState CreateRun(string deckId = null, int? seed = null)
        {
            var state = new GameState { Rng = seed.HasValue ? new Random(seed.Value) : new Random() };
            foreach (var d in Decks.All) state.Decks[d.Id] = new List<Card>(Array.ConvertAll(d.List, MakeCard));
            SetActiveDeck(state, deckId ?? Decks.DefaultId);
            return state;
        }

        // Switch the active deck (on the map only).
        public static void SetActiveDeck(GameState state, string deckId)
        {
            if (state.Phase != Phase.Map) return;
            var deck = Decks.Find(deckId);
            state.ActiveDeck = deck.Id;
            state.DeckDef = deck;
            state.CounterDefs = new List<CounterDef>(BuiltinCounters);
            state.CounterDefs.AddRange(deck.Counters);
            state.Deck = state.Decks[deck.Id];
        }

        // Start fighting a location's waves with the active deck. Tokens and relics start fresh.
        public static void EnterLocation(GameState state, string locationId)
        {
            var loc = Locations.Get(locationId);
            if (loc == null || !Locations.IsUnlocked(loc, state.Cleared)) return; // cleared locations can be replayed
            state.Location = loc;
            state.Tokens = 0;
            state.Relics.Clear();
            ApplyRelicRules(state);
            state.Waves = loc.Waves.ConvertAll(w => new Wave
            {
                Name = w.Name, Hp = w.Hp, MaxHp = w.Hp, Boss = w.Boss, DropTokens = w.DropTokens, DropGems = w.DropGems,
            });
            state.WaveIndex = 0;
            state.Shop = null;
            StartWave(state);
        }

        // Back to the map: after clearing a location, after losing, or by giving up.
        // An unfinished location stays uncleared; tokens and relics are lost.
        public static void ReturnToMap(GameState state)
        {
            if (state.Phase == Phase.Won) return;
            state.Phase = Phase.Map;
            state.Location = null;
            state.Tokens = 0;
            state.Relics.Clear();
            ApplyRelicRules(state);
            state.Waves = new List<Wave>();
            state.Shop = null;
            state.Hand = new List<Card>();
            state.DrawPile = new List<Card>();
            state.Discard = new List<Card>();
            state.Mods = new List<Mod>();
        }

        // A game that goes straight into a location (simulations and tests).
        public static GameState CreateGame(string deckId = null, int? seed = null, string locationId = null)
        {
            var state = CreateRun(deckId, seed);
            var loc = locationId != null ? Locations.Get(locationId) : Locations.All[0];
            foreach (var l in Locations.All) if (l.Tier < loc.Tier) state.Cleared.Add(l.Id);
            EnterLocation(state, loc.Id);
            state.Cleared.Clear();
            return state;
        }

        public static GameState CreateGame(DeckDef deck, int? seed = null)
        {
            var state = CreateGame((string)null, seed);
            // A deck that isn't registered (simulation variants): swap it in directly.
            state.DeckDef = deck;
            state.CounterDefs = new List<CounterDef>(BuiltinCounters);
            state.CounterDefs.AddRange(deck.Counters);
            state.Deck = new List<Card>(Array.ConvertAll(deck.List, MakeCard));
            StartWave(state);
            return state;
        }

        // ---------- Cards ----------

        public static CardDef CardDefOf(GameState state, Card card)
        {
            var def = Cards.Get(card.Id);
            return card.Upgraded && def.Upgraded != null ? def.Upgraded : def;
        }

        public static int EffectiveCost(GameState state, Card card)
        {
            var def = CardDefOf(state, card);
            return Math.Max(0, def.CostFn != null ? def.CostFn(new CostQuery(state)) : def.Cost);
        }

        public static bool CanPlay(GameState state, Card card) =>
            state.Phase == Phase.Combat && EffectiveCost(state, card) <= state.Ap;

        // Visible counters with their current values (the UI reads this).
        public static List<CounterValue> CounterList(GameState state) =>
            state.CounterDefs.ConvertAll(c => new CounterValue(c, state.Counters.TryGetValue(c.Key, out var v) ? v : 0));

        // ---------- Hooks and rules ----------

        // Run a hook on the deck, then on each relic in purchase order.
        internal static void Fire(GameState state, Action<Hooks> call)
        {
            call(state.DeckDef);
            foreach (var id in state.Relics)
            {
                var r = Relics.Get(id);
                if (r != null) call(r);
            }
        }

        // Rebuild the run's rules from the base rules plus every owned relic.
        public static void ApplyRelicRules(GameState state)
        {
            state.Rules = new RuleSet();
            foreach (var id in state.Relics) Relics.Get(id)?.Rules?.Invoke(state.Rules);
        }

        static void ResetCounters(GameState state, string scope)
        {
            if (scope == "all") { state.Counters.Clear(); return; } // includes hidden helper counters
            foreach (var c in state.CounterDefs)
                if ((c.Scope ?? "round") == scope) state.Counters[c.Key] = 0;
        }

        // ---------- Rounds and waves ----------

        static void StartRound(GameState state)
        {
            state.Ap = state.Rules.ActionPoints;
            state.Played = new List<CardDef>();
            state.HitsThisRound = 0;
            state.Mods.RemoveAll(m => m.Duration == ModDuration.Round);
            ResetCounters(state, "round");
            DrawCards(state, state.Rules.HandSize, null);
            var ctx = new CardContext(state, null, new List<GameEvent>());
            Fire(state, h => h.OnRoundStart?.Invoke(ctx));
        }

        // Each wave is its own fight: the whole deck reshuffles and all counters reset.
        static void StartWave(GameState state)
        {
            state.Phase = Phase.Combat;
            state.Round = 1;
            state.Mods = new List<Mod>();
            ResetCounters(state, "all");
            state.DrawPile = new List<Card>(state.Deck);
            Shuffle(state.DrawPile, state.Rng);
            state.Hand = new List<Card>();
            state.Discard = new List<Card>();
            StartRound(state);
        }

        internal static void DrawCards(GameState state, int n, List<GameEvent> events)
        {
            for (int i = 0; i < n; i++)
            {
                if (state.DrawPile.Count == 0)
                {
                    if (state.Discard.Count == 0) return;
                    state.DrawPile = state.Discard;
                    Shuffle(state.DrawPile, state.Rng);
                    state.Discard = new List<Card>();
                }
                int last = state.DrawPile.Count - 1;
                state.Hand.Add(state.DrawPile[last]);
                state.DrawPile.RemoveAt(last);
                events?.Add(new GameEvent { Type = GameEventType.Draw });
            }
        }

        public static List<GameEvent> PlayCard(GameState state, int uid)
        {
            var events = new List<GameEvent>();
            int idx = state.Hand.FindIndex(c => c.Uid == uid);
            if (idx < 0 || !CanPlay(state, state.Hand[idx])) return events;

            var card = state.Hand[idx];
            var def = CardDefOf(state, card);
            state.Ap -= EffectiveCost(state, card);
            state.Hand.RemoveAt(idx);
            state.Discard.Add(card);
            events.Add(new GameEvent { Type = GameEventType.Play, Card = card });

            // A pending repeat that matches this card makes it resolve extra times.
            int times = 1;
            var rep = state.Mods.Find(m => m.Type == ModType.Repeat && (m.Match == null || m.Match(def)));
            if (rep != null)
            {
                times += rep.Times;
                state.Mods.Remove(rep);
            }

            var ctx = new CardContext(state, def, events);
            for (int i = 0; i < times && state.CurrentEnemy.Hp > 0; i++) def.Play(ctx);
            state.Played.Add(def);
            if (state.CurrentEnemy.Hp > 0) Fire(state, h => h.OnPlay?.Invoke(ctx, def));

            if (state.CurrentEnemy.Hp <= 0) DefeatEnemy(state, events);
            return events;
        }

        static void DefeatEnemy(GameState state, List<GameEvent> events)
        {
            // Drops are set per enemy in locations.json: tokens (spent in this location's
            // shops) and/or gems (kept for the whole game). Unused rounds pay bonus tokens.
            var enemy = state.CurrentEnemy;
            int unusedRounds = state.Rules.RoundsPerWave - state.Round;
            var reward = new Reward
            {
                Tokens = enemy.DropTokens,
                Gems = enemy.DropGems,
                UnusedRounds = unusedRounds,
                Bonus = unusedRounds * state.Rules.TokensPerUnusedRound,
            };
            state.Tokens += reward.Tokens + reward.Bonus;
            state.Gems += reward.Gems;
            state.LastReward = reward;
            state.Discard.AddRange(state.Hand);
            state.Hand = new List<Card>();
            if (state.WaveIndex < state.Waves.Count - 1)
            {
                state.Phase = Phase.Between;
            }
            else
            {
                // The run is won the first time every location is cleared; replays after that just clear.
                bool first = state.Location != null && !state.Cleared.Contains(state.Location.Id);
                if (first) state.Cleared.Add(state.Location.Id);
                state.Phase = first && state.Cleared.Count == Locations.All.Count ? Phase.Won : Phase.Cleared;
            }
            events.Add(new GameEvent { Type = GameEventType.Defeated, Reward = reward });
        }

        public static List<GameEvent> EndRound(GameState state)
        {
            if (state.Phase != Phase.Combat) return new List<GameEvent>();
            if (state.Round >= state.Rules.RoundsPerWave)
            {
                state.Phase = Phase.Lost;
                return new List<GameEvent> { new GameEvent { Type = GameEventType.Lost } };
            }
            var ctx = new CardContext(state, null, new List<GameEvent>());
            Fire(state, h => h.OnRoundEnd?.Invoke(ctx));
            state.Discard.AddRange(state.Hand);
            state.Hand = new List<Card>();
            state.Round += 1;
            StartRound(state);
            return new List<GameEvent> { new GameEvent { Type = GameEventType.NewRound } };
        }

        public static void NextWave(GameState state)
        {
            if (state.Phase != Phase.Between) return;
            state.Shop = null;
            state.WaveIndex += 1;
            StartWave(state);
        }
    }
}
