// Combat rules. Pure state changes, no engine or UI types (engine.js).
// Actions return a list of events the presentation layer can animate.
// The card and deck API is documented in CardModel.cs.

using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace AdvDeck.Core
{
    public enum Phase { Combat, Between, Won, Lost }

    public sealed class Card
    {
        public readonly int Uid;
        public readonly string Id;
        public Card(int uid, string id) { Uid = uid; Id = id; }
    }

    public sealed class Wave
    {
        public string Name;
        public int Hp;
        public int MaxHp;
        public int Reward;
        public bool Boss;
        public Wave Copy() => (Wave)MemberwiseClone();
    }

    public sealed class Reward
    {
        public int Base;
        public int UnusedRounds;
        public int Bonus;
        public int Total;
    }

    public enum GameEventType { Play, Damage, Draw, Defeated, Lost, NewRound }

    public sealed class GameEvent
    {
        public GameEventType Type;
        public Card Card;
        public int Amount;
        public bool Hit;     // damage events: true for hits, false for non-hit damage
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
        public Phase Phase = Phase.Combat;
        public DeckDef DeckDef;
        public List<CounterDef> CounterDefs = new List<CounterDef>();
        public List<Wave> Waves = new List<Wave>();
        public int WaveIndex;
        public int Round = 1;
        public int Ap = GameConfig.Rules.ActionPoints;
        public List<Card> Deck = new List<Card>();
        public List<Card> DrawPile = new List<Card>();
        public List<Card> Hand = new List<Card>();
        public List<Card> Discard = new List<Card>();
        public int Tokens;
        public Reward LastReward;
        public Dictionary<string, int> Counters = new Dictionary<string, int>();
        public List<Mod> Mods = new List<Mod>();          // pending hit bonuses and repeats
        public List<CardDef> Played = new List<CardDef>(); // defs played this round, in order
        public int HitsThisRound;
        public Random Rng;

        public Wave CurrentEnemy => Waves[WaveIndex];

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

        public static void Shuffle<T>(List<T> list, Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        // deckId: a registered deck (falls back to the first). seed: optional, for reproducible sims.
        public static GameState CreateGame(string deckId = null, int? seed = null) =>
            CreateGame(Decks.Find(deckId), seed);

        public static GameState CreateGame(DeckDef deck, int? seed = null)
        {
            deck = deck ?? Decks.All[0];
            var state = new GameState { DeckDef = deck, Rng = seed.HasValue ? new Random(seed.Value) : new Random() };
            state.CounterDefs.AddRange(BuiltinCounters);
            state.CounterDefs.AddRange(deck.Counters);
            foreach (var w in GameConfig.Waves)
                state.Waves.Add(new Wave { Name = w.Name, Hp = w.Hp, MaxHp = w.Hp, Reward = w.Reward, Boss = w.Boss });
            foreach (var id in deck.List)
                state.Deck.Add(new Card(_nextUid++, id));
            StartWave(state);
            return state;
        }

        public static CardDef CardDefOf(GameState state, Card card) => state.DeckDef.Cards[card.Id];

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

        static void ResetCounters(GameState state, string scope)
        {
            foreach (var c in state.CounterDefs)
                if ((c.Scope ?? "round") == scope || scope == "all") state.Counters[c.Key] = 0;
        }

        static void StartRound(GameState state)
        {
            state.Ap = GameConfig.Rules.ActionPoints;
            state.Played = new List<CardDef>();
            state.HitsThisRound = 0;
            state.Mods.RemoveAll(m => m.Duration == ModDuration.Round);
            ResetCounters(state, "round");
            DrawCards(state, GameConfig.Rules.HandSize, null);
            state.DeckDef.OnRoundStart?.Invoke(new CardContext(state, null, new List<GameEvent>()));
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
            if (state.CurrentEnemy.Hp > 0) state.DeckDef.OnPlay?.Invoke(ctx, def);

            if (state.CurrentEnemy.Hp <= 0) DefeatEnemy(state, events);
            return events;
        }

        static void DefeatEnemy(GameState state, List<GameEvent> events)
        {
            var enemy = state.CurrentEnemy;
            int unusedRounds = GameConfig.Rules.RoundsPerWave - state.Round;
            int bonus = unusedRounds * GameConfig.Rules.TokensPerUnusedRound;
            var reward = new Reward { Base = enemy.Reward, UnusedRounds = unusedRounds, Bonus = bonus, Total = enemy.Reward + bonus };

            state.Tokens += reward.Total;
            state.LastReward = reward;
            state.Discard.AddRange(state.Hand);
            state.Hand = new List<Card>();
            state.Phase = state.WaveIndex == state.Waves.Count - 1 ? Phase.Won : Phase.Between;
            events.Add(new GameEvent { Type = GameEventType.Defeated, Reward = reward });
        }

        public static List<GameEvent> EndRound(GameState state)
        {
            if (state.Phase != Phase.Combat) return new List<GameEvent>();
            if (state.Round >= GameConfig.Rules.RoundsPerWave)
            {
                state.Phase = Phase.Lost;
                return new List<GameEvent> { new GameEvent { Type = GameEventType.Lost } };
            }
            state.Discard.AddRange(state.Hand);
            state.Hand = new List<Card>();
            state.Round += 1;
            StartRound(state);
            return new List<GameEvent> { new GameEvent { Type = GameEventType.NewRound } };
        }

        public static void NextWave(GameState state)
        {
            if (state.Phase != Phase.Between) return;
            state.WaveIndex += 1;
            StartWave(state);
        }
    }
}
