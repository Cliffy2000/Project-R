// Combat rules. Pure state changes, no engine or UI types (engine.js).
// Actions return a list of events the presentation layer can animate.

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
        public GameConfig.CardDef Def => GameConfig.Cards[Id];
    }

    public sealed class Wave
    {
        public string Name;
        public int Hp;
        public int MaxHp;
        public int Reward;
        public bool Boss;
    }

    public sealed class Reward
    {
        public int Base;
        public int UnusedRounds;
        public int Bonus;
        public int Total;
    }

    public enum GameEventType { Play, Damage, Defeated, Lost, NewRound }

    public sealed class GameEvent
    {
        public GameEventType Type;
        public Card Card;
        public int Amount;
        public Reward Reward;
    }

    // ctx passed to a card's Play: Deal(n) damages the current enemy.
    public sealed class PlayContext
    {
        readonly GameState _state;
        readonly List<GameEvent> _events;
        internal PlayContext(GameState state, List<GameEvent> events) { _state = state; _events = events; }

        public void Deal(int amount)
        {
            var enemy = _state.CurrentEnemy;
            if (enemy.Hp <= 0) return;
            enemy.Hp = Math.Max(0, enemy.Hp - amount);
            _events.Add(new GameEvent { Type = GameEventType.Damage, Amount = amount });
        }
    }

    public sealed class GameState
    {
        public Phase Phase = Phase.Combat;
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
        internal Random Rng;

        public Wave CurrentEnemy => Waves[WaveIndex];
    }

    // Card uids only need to be unique; carrying the counter across play sessions is harmless.
    [NoAutoStaticsCleanup]
    public static class GameEngine
    {
        static int _nextUid = 1;

        public static void Shuffle<T>(List<T> list, Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        // seed: optional, for reproducible simulations.
        public static GameState CreateGame(int? seed = null)
        {
            var state = new GameState { Rng = seed.HasValue ? new Random(seed.Value) : new Random() };
            foreach (var w in GameConfig.Waves)
                state.Waves.Add(new Wave { Name = w.Name, Hp = w.Hp, MaxHp = w.Hp, Reward = w.Reward, Boss = w.Boss });
            foreach (var id in GameConfig.StarterDeck)
                state.Deck.Add(new Card(_nextUid++, id));
            StartWave(state);
            return state;
        }

        public static bool CanPlay(GameState state, Card card) =>
            state.Phase == Phase.Combat && card.Def.Cost <= state.Ap;

        // Each wave is its own fight: the whole deck reshuffles.
        static void StartWave(GameState state)
        {
            state.Phase = Phase.Combat;
            state.Round = 1;
            state.Ap = GameConfig.Rules.ActionPoints;
            state.DrawPile = new List<Card>(state.Deck);
            Shuffle(state.DrawPile, state.Rng);
            state.Hand = new List<Card>();
            state.Discard = new List<Card>();
            DrawCards(state, GameConfig.Rules.HandSize);
        }

        static void DrawCards(GameState state, int n)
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
            }
        }

        public static List<GameEvent> PlayCard(GameState state, int uid)
        {
            var events = new List<GameEvent>();
            int idx = state.Hand.FindIndex(c => c.Uid == uid);
            if (idx < 0 || !CanPlay(state, state.Hand[idx])) return events;

            var card = state.Hand[idx];
            var def = card.Def;
            state.Ap -= def.Cost;
            state.Hand.RemoveAt(idx);
            state.Discard.Add(card);
            events.Add(new GameEvent { Type = GameEventType.Play, Card = card });

            def.Play(new PlayContext(state, events));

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
            state.Ap = GameConfig.Rules.ActionPoints;
            DrawCards(state, GameConfig.Rules.HandSize);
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
