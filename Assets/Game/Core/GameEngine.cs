// Combat and map rules. Pure state changes, no UI types (engine.js).
// Actions return a list of events the presentation layer can animate.
// The card, deck and Combo rules are documented in CardModel.cs.
//
// TURNS: each wave gives Rules.RoundsPerWave turns (Rules.BossRoundsPerWave against a boss; RoundsInWave). Each turn: draw Rules.HandSize cards,
// get Rules.ActionPoints. Unplayed cards are discarded at the end of the turn. The hand
// never holds more than Rules.HandSize. Rules.DiscardsPerWave discards per wave: each
// throws one card and draws a replacement (no AP).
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
        string _name, _nameZh;
        public string Name { get => Lang.Pick(_name, _nameZh); set => _name = value; }
        public string NameZh { get => _nameZh; set => _nameZh = value; }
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
        public int Bonus; // tokens for unused turns (minions only)
        public int Score; // damage dealt in the wave, overkill included
    }

    public enum GameEventType { Play, Damage, Combo, Draw, Discard, Replay, Defeated, Lost, NewRound }

    public sealed class GameEvent
    {
        public GameEventType Type;
        public Card Card;      // play, draw, discard, replay
        public int Amount;     // damage
        public bool Hit;       // damage events: always hits for now
        public string[] Tags;  // damage events: the source card's tags
        public string Owner;   // damage events: the source card's owner
        public string CardId;  // damage events: the source card's id (null for a relic's hit)
        public int From, To;   // combo events
        public string Color;   // combo events
        public Reward Reward;
    }

    public sealed class GameState
    {
        public Phase Phase = Phase.Map;
        public LocationDef Location;                   // the location being fought
        public List<string> Cleared = new List<string>();
        public string MapCountry;                      // the country map on show (null: the world map)
        public Dictionary<string, int> Upgrades = new Dictionary<string, int>(); // gem upgrades owned: id -> level; kept for the game
        public Dictionary<string, List<Card>> Decks = new Dictionary<string, List<Card>>(); // owned decks' cards
        public string ActiveDeck;
        public DeckDef DeckDef;
        public RuleSet Rules = new RuleSet();
        public List<string> Relics = new List<string>(); // this location only, in purchase order
        public int Gems;                                 // kept for the whole game
        public ShopState Shop;
        public int Removals;
        public List<Wave> Waves = new List<Wave>();
        public int WaveIndex;
        public int Round = 1;
        public int Ap = GameConfig.Rules.ActionPoints;
        public int DiscardsLeft = GameConfig.Rules.DiscardsPerWave;
        public List<Card> Deck = new List<Card>();      // the active deck (same list as Decks[ActiveDeck])
        public List<Card> DrawPile = new List<Card>();
        public List<Card> Hand = new List<Card>();
        public List<Card> Discard = new List<Card>();
        public int Tokens;                              // this location only
        public Reward LastReward;
        public int Score;                               // damage dealt this wave, overkill included
        public ComboState Combo = new ComboState();
        public TurnMods Turn = new TurnMods();
        public NextAttackBuff NextAttack;               // pending buffs for the next Attack this turn
        public List<Mod> Mods = new List<Mod>();          // relic hit bonuses
        public List<CardDef> Played = new List<CardDef>(); // defs played this turn, in order
        public int HitsThisRound;
        public Random Rng;

        public Wave CurrentEnemy => WaveIndex < Waves.Count ? Waves[WaveIndex] : null;

        // Turns this wave allows: more against a boss.
        public int RoundsInWave => CurrentEnemy != null && CurrentEnemy.Boss ? Rules.BossRoundsPerWave : Rules.RoundsPerWave;

        // Deep copy for search-based simulations (shares the random generator).
        public GameState Clone()
        {
            var c = (GameState)MemberwiseClone();
            c.Waves = Waves.ConvertAll(w => w.Copy());
            c.DrawPile = new List<Card>(DrawPile);
            c.Hand = new List<Card>(Hand);
            c.Discard = new List<Card>(Discard);
            c.Combo = Combo.Copy();
            c.Turn = Turn.Copy();
            c.NextAttack = NextAttack?.Copy();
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
            state.Deck = state.Decks[deck.Id];
        }

        // Start fighting a location's waves with the active deck. Relics start empty; tokens
        // start at what the owned upgrades give this location.
        public static void EnterLocation(GameState state, string locationId)
        {
            var loc = Locations.Get(locationId);
            if (loc == null || !Locations.IsUnlocked(loc, state.Cleared)) return; // cleared locations can be replayed
            state.Location = loc;
            state.MapCountry = loc.Country;
            state.Tokens = World.StartTokens(state, loc);
            state.Relics.Clear();
            ApplyRelicRules(state);
            state.Waves = loc.Waves.ConvertAll(w => new Wave
            {
                Name = w.Name, NameZh = w.NameZh, Hp = w.Hp, MaxHp = w.Hp, Boss = w.Boss, DropTokens = w.DropTokens, DropGems = w.DropGems,
            });
            state.WaveIndex = 0;
            state.Shop = null;
            StartWave(state, null);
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
            state.Combo = new ComboState();
            state.NextAttack = null;
        }

        // The map on show: a country's map, or the world map (null).
        public static void ShowCountry(GameState state, string countryId)
        {
            if (state.Phase == Phase.Map) state.MapCountry = countryId;
        }

        // Buy the next level of a gem upgrade. Returns whether it was bought.
        public static bool BuyUpgrade(GameState state, string id)
        {
            var step = World.NextStep(state, id);
            if (state.Phase != Phase.Map || step == null || state.Gems < step.Cost) return false;
            state.Gems -= step.Cost;
            state.Upgrades[id] = World.Level(state, id) + 1;
            return true;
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

        public static bool CanDiscard(GameState state, int n = 1) =>
            state.Phase == Phase.Combat && n > 0 && n <= state.DiscardsLeft;

        // ---------- Hooks and rules ----------

        // Run a hook on each relic, in purchase order.
        internal static void Fire(GameState state, Action<Hooks> call)
        {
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

        // ---------- Turns and waves ----------

        static void StartRound(GameState state, List<GameEvent> events)
        {
            state.Ap = state.Rules.ActionPoints;
            state.Played = new List<CardDef>();
            state.HitsThisRound = 0;
            state.Combo = new ComboState();
            state.Turn = new TurnMods();
            state.NextAttack = null;
            state.Mods.RemoveAll(m => m.Duration == ModDuration.Round);
            DrawCards(state, state.Rules.HandSize, events);
            var ctx = new CardContext(state, null, events ?? new List<GameEvent>());
            Fire(state, h => h.OnRoundStart?.Invoke(ctx));
        }

        // Each wave is its own fight: the whole deck reshuffles.
        static void StartWave(GameState state, List<GameEvent> events)
        {
            state.Phase = Phase.Combat;
            state.Round = 1;
            state.Mods = new List<Mod>();
            state.Score = 0;
            state.DiscardsLeft = state.Rules.DiscardsPerWave;
            state.DrawPile = new List<Card>(state.Deck);
            Shuffle(state.DrawPile, state.Rng);
            state.Hand = new List<Card>();
            state.Discard = new List<Card>();
            StartRound(state, events);
        }

        // Draw from the top of the draw pile, up to the hand limit. The discard pile is
        // shuffled back in when the draw pile runs out.
        internal static void DrawCards(GameState state, int n, List<GameEvent> events)
        {
            for (int i = 0; i < n && state.Hand.Count < state.Rules.HandSize; i++)
            {
                if (state.DrawPile.Count == 0)
                {
                    if (state.Discard.Count == 0) return;
                    state.DrawPile = state.Discard;
                    Shuffle(state.DrawPile, state.Rng);
                    state.Discard = new List<Card>();
                }
                int last = state.DrawPile.Count - 1;
                var card = state.DrawPile[last];
                state.Hand.Add(card);
                state.DrawPile.RemoveAt(last);
                events?.Add(new GameEvent { Type = GameEventType.Draw, Card = card });
            }
        }

        // Draw the first copy of a card from the draw pile (nothing if none is there).
        internal static bool DrawSpecific(GameState state, string id, List<GameEvent> events)
        {
            if (state.Hand.Count >= state.Rules.HandSize) return false;
            for (int i = state.DrawPile.Count - 1; i >= 0; i--)
            {
                if (state.DrawPile[i].Id != id) continue;
                var card = state.DrawPile[i];
                state.DrawPile.RemoveAt(i);
                state.Hand.Add(card);
                events?.Add(new GameEvent { Type = GameEventType.Draw, Card = card });
                return true;
            }
            return false;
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

            // An Attack takes the pending "next Attack" buffs, counted from Combo right now.
            int extraHits = 0, replays = 0;
            if (def.IsAttack && state.NextAttack != null)
            {
                var b = state.NextAttack;
                int c = state.Combo.Value;
                state.NextAttack = null;
                extraHits = b.Hits;
                foreach (int per in b.HitsPer) extraHits += c / per;
                foreach (int per in b.ReplayPer) replays += c / per;
                replays = Math.Min(state.Rules.MaxReplays, replays);
            }

            var ctx = new CardContext(state, def, events, extraHits);
            for (int i = 0; i <= replays; i++)
            {
                if (i > 0) events.Add(new GameEvent { Type = GameEventType.Replay, Card = card });
                def.Play(ctx);
            }
            state.Played.Add(def);
            Fire(state, h => h.OnPlay?.Invoke(ctx, def));

            if (state.CurrentEnemy.Hp <= 0) DefeatEnemy(state, events);
            return events;
        }

        // Damage these hand cards would deal if played now, in order (on a copy of the state,
        // with its own random generator so previews never change the real draws). 0 if none.
        public static int PreviewDamage(GameState state, IList<int> uids)
        {
            if (state.Phase != Phase.Combat || uids.Count == 0) return 0;
            var copy = state.Clone();
            copy.Rng = new Random(1);
            copy.Cleared = new List<string>(state.Cleared);
            int start = copy.Score;
            foreach (int uid in uids)
            {
                if (copy.Phase != Phase.Combat) break;
                PlayCard(copy, uid);
            }
            return copy.Score - start;
        }

        // Throw cards from the hand (one discard each) and draw replacements.
        public static List<GameEvent> DiscardCards(GameState state, IEnumerable<int> uids)
        {
            var events = new List<GameEvent>();
            if (state.Phase != Phase.Combat) return events;
            int thrown = 0;
            foreach (int uid in uids)
            {
                if (state.DiscardsLeft <= 0) break;
                int i = state.Hand.FindIndex(c => c.Uid == uid);
                if (i < 0) continue;
                var card = state.Hand[i];
                state.Hand.RemoveAt(i);
                state.Discard.Add(card);
                state.DiscardsLeft -= 1;
                thrown += 1;
                events.Add(new GameEvent { Type = GameEventType.Discard, Card = card });
            }
            DrawCards(state, thrown, events);
            return events;
        }

        static void DefeatEnemy(GameState state, List<GameEvent> events)
        {
            // Drops are set per enemy in locations.json: tokens (spent in this location's
            // shops) and/or gems (kept for the whole game). Unused turns pay bonus tokens.
            var enemy = state.CurrentEnemy;
            int unusedRounds = state.RoundsInWave - state.Round;
            var reward = new Reward
            {
                Tokens = enemy.DropTokens,
                Gems = enemy.DropGems,
                UnusedRounds = unusedRounds,
                Bonus = enemy.Boss ? 0 : unusedRounds * state.Rules.TokensPerUnusedRound,
                Score = state.Score,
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
            if (state.Round >= state.RoundsInWave)
            {
                state.Phase = Phase.Lost;
                return new List<GameEvent> { new GameEvent { Type = GameEventType.Lost } };
            }
            var events = new List<GameEvent>();
            var ctx = new CardContext(state, null, events);
            Fire(state, h => h.OnRoundEnd?.Invoke(ctx));
            foreach (var card in state.Hand) events.Add(new GameEvent { Type = GameEventType.Discard, Card = card });
            state.Discard.AddRange(state.Hand);
            state.Hand = new List<Card>();
            state.Round += 1;
            events.Add(new GameEvent { Type = GameEventType.NewRound });
            StartRound(state, events);
            return events;
        }

        public static void NextWave(GameState state)
        {
            if (state.Phase != Phase.Between) return;
            state.Shop = null;
            state.WaveIndex += 1;
            StartWave(state, null);
        }
    }
}
