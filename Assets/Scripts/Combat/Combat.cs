// One location's fight: its waves, one after another, with the player's deck and relics.
// Pure rules, nothing on screen: every action (Start, Play, Discard, EndTurn, NextWave)
// changes the state and returns what happened, in order, for the screen to show.
//
// A WAVE is one combat: the whole deck reshuffles, and it has its own turns
// (turnsPerWave, or turnsPerBossWave against a boss). Each turn draws up to handSize and
// gives actionsPerTurn actions; unplayed cards are discarded at its end. discardsPerWave
// discards per wave, each throwing one card and drawing a replacement. Running out of
// turns loses; defeating the last wave clears the location.
//
// A HIT works out its damage (its formula, then flat damage buffs, rounded down), then
// adds to Combo by its keyword's rule (Data/keywords.json): a hit of the same keyword as
// the last one (or the first since Combo was cleared) adds comboGain and grows the
// streak; a different keyword adds switchGain and restarts the streak.
//
// BUFFS come from cards, relics (while owned) and, later, map upgrades. Each changes one
// number (damage, comboGain, hits, replays, cost or a setting), applies to a tag (or
// everything), lasts a while and may have a number of uses (Data/combat_settings.json, _buffs).

using System;
using System.Collections.Generic;
using System.Linq;

public sealed class Combat
{
    public enum Phase { Fighting, Between, Cleared, Lost }

    public sealed class Card
    {
        public readonly int Uid;
        public readonly CardDef Def;
        public Card(int uid, CardDef def) { Uid = uid; Def = def; }
    }

    public sealed class Buff
    {
        public BuffDef Def;
        public IReadOnlyDictionary<string, double> Values; // its source's values
        public string Source;  // the card or relic it came from
        public int UsesLeft;   // -1: no limit
        public int FirstPlay;  // the first card play it can apply to (per-card and nextCard buffs)
        public int Turn;       // nextTurn: the turn it's for
        public int UsedOnPlay; // nextCard: the play that spent it
        public Buff Clone() => (Buff)MemberwiseClone();
    }

    public enum EventKind { Play, Hit, Combo, Draw, Discard, Replay, NewTurn, Defeated, Lost }

    public readonly struct Event
    {
        public readonly EventKind Kind;
        public readonly Card Card;     // Play, Hit (null from a relic), Draw, Discard, Replay
        public readonly int Amount;    // Hit: damage; Combo: the new value
        public readonly int From;      // Combo: the old value
        public readonly string Keyword; // Hit: its keyword; Combo: the last hit's keyword
        public readonly string Shows;  // Hit: the value in the card's text this hit's damage shows in
        public readonly string Fx;     // Hit: its visual effect's name (null: its keyword's)
        public Event(EventKind kind, Card card = null, int amount = 0, int from = 0, string keyword = null, string shows = null, string fx = null)
        { Kind = kind; Card = card; Amount = amount; From = from; Keyword = keyword; Shows = shows; Fx = fx; }
    }

    public sealed class Reward
    {
        public int Tokens, Gems, UnusedTurns, Bonus, Score;
    }

    // ---------- State ----------

    public readonly GameData Data;
    public Phase State { get; private set; }
    public int WaveIndex { get; private set; }
    public int WaveCount => _waves.Length;
    public WaveDef Wave => _waves[WaveIndex];
    public int EnemyHp { get; private set; }
    public int EnemyMaxHp => Wave.Hp;
    public int Turn { get; private set; }
    public int TurnsInWave => Wave.Boss ? Setting("turnsPerBossWave") : Setting("turnsPerWave");
    public int Actions { get; private set; }
    public int DiscardsLeft { get; private set; }
    public int Combo { get; private set; }
    public string ComboKeyword { get; private set; } // the last hit's keyword; null when cleared
    public int Streak { get; private set; }
    public int HitsThisTurn { get; private set; }
    public int Score { get; private set; }  // damage this wave, overkill included
    public int Tokens { get; private set; }
    public int Gems { get; private set; }
    public Reward LastReward { get; private set; }
    // Goes up with every action, so the screen knows when what it worked out is stale.
    public int Version { get; private set; }

    public IReadOnlyList<Card> Deck => _deck;
    public IReadOnlyList<Card> Hand => _hand;
    public IReadOnlyList<Card> DrawPile => _drawPile; // the top is the last
    public IReadOnlyList<Card> DiscardPile => _discard;
    public IReadOnlyList<Buff> Buffs => _buffs;
    public IReadOnlyList<RelicDef> Relics => _relics;

    WaveDef[] _waves;
    List<Card> _deck, _hand, _drawPile, _discard;
    List<Buff> _buffs;
    List<RelicDef> _relics;
    Random _rng;
    List<Event> _events;
    int _playNo;     // card plays so far (the one being played, during a play)
    int _fireDepth;  // triggers inside triggers, capped
    bool _shuffle;   // false: the deck is drawn in its listed order (scripted fights)

    public Combat(GameData data, IEnumerable<(string id, bool upgraded)> deck, WaveDef[] waves,
        IEnumerable<string> relics = null, IEnumerable<Buff> permanent = null, int seed = 0, bool shuffle = true)
    {
        _shuffle = shuffle;
        Data = data;
        _waves = waves;
        int uid = 0;
        _deck = deck.Select(c => new Card(++uid, c.upgraded ? data.Cards[c.id].Upgrade : data.Cards[c.id])).ToList();
        _hand = new List<Card>();
        _drawPile = new List<Card>();
        _discard = new List<Card>();
        _buffs = new List<Buff>();
        _relics = new List<RelicDef>();
        _rng = seed == 0 ? new Random() : new Random(seed);
        if (permanent != null) _buffs.AddRange(permanent.Select(b => b.Clone()));
        foreach (var id in relics ?? Enumerable.Empty<string>()) AddRelic(id);
    }

    // ---------- Between waves (the shop): changes that last the rest of the location ----------

    public bool Between => State == Phase.Between;

    public bool SpendTokens(int n)
    {
        if (n < 0 || Tokens < n) return false;
        Tokens -= n;
        return true;
    }

    public Card AddCard(string id, bool upgraded = false)
    {
        var def = upgraded ? Data.Cards[id].Upgrade : Data.Cards[id];
        var card = new Card(_deck.Count == 0 ? 1 : _deck.Max(c => c.Uid) + 1, def);
        _deck.Add(card);
        return card;
    }

    public bool UpgradeCard(int uid)
    {
        int i = _deck.FindIndex(c => c.Uid == uid);
        if (i < 0 || _deck[i].Def.Upgraded) return false;
        _deck[i] = new Card(uid, _deck[i].Def.Upgrade);
        return true;
    }

    public bool RemoveCard(int uid) => _deck.RemoveAll(c => c.Uid == uid) > 0;

    // A relic (bought between waves): its buffs last while it's owned, its triggers fire from now on.
    public void AddRelic(string id)
    {
        var relic = Data.Relics[id];
        _relics.Add(relic);
        foreach (var def in relic.Buffs)
            _buffs.Add(new Buff { Def = def, Values = relic.Values, Source = id, UsesLeft = def.Uses > 0 ? def.Uses : -1 });
    }

    // ---------- Actions ----------

    public List<Event> Start() => Act(StartWave);

    public List<Event> NextWave() => Act(() =>
    {
        if (State != Phase.Between) return;
        WaveIndex++;
        StartWave();
    });

    public bool CanPlay(Card card) => State == Phase.Fighting && _hand.Contains(card) && Cost(card) <= Actions;

    public List<Event> Play(int uid) => Act(() =>
    {
        var card = _hand.Find(c => c.Uid == uid);
        if (card == null || !CanPlay(card)) return;
        PlayCard(card);
    });

    public bool CanDiscard(int n = 1) => State == Phase.Fighting && n > 0 && n <= DiscardsLeft;

    // Throw cards from the hand (one discard each) and draw replacements.
    public List<Event> Discard(IEnumerable<int> uids) => Act(() =>
    {
        if (State != Phase.Fighting) return;
        int thrown = 0;
        foreach (int uid in uids)
        {
            if (DiscardsLeft <= 0) break;
            var card = _hand.Find(c => c.Uid == uid);
            if (card == null) continue;
            _hand.Remove(card);
            _discard.Add(card);
            DiscardsLeft--;
            thrown++;
            _events.Add(new Event(EventKind.Discard, card));
        }
        Draw(thrown);
    });

    public List<Event> EndTurn() => Act(() =>
    {
        if (State != Phase.Fighting) return;
        if (Turn >= TurnsInWave)
        {
            State = Phase.Lost;
            _events.Add(new Event(EventKind.Lost));
            return;
        }
        Fire(Trigger.TurnEnd);
        foreach (var card in _hand) _events.Add(new Event(EventKind.Discard, card));
        _discard.AddRange(_hand);
        _hand.Clear();
        _buffs.RemoveAll(b => b.Def.Lasts == Lasts.ThisTurn || (b.Def.Lasts == Lasts.NextTurn && b.Turn <= Turn));
        Turn++;
        _events.Add(new Event(EventKind.NewTurn));
        StartTurn();
    });

    // ---------- What things cost and do right now ----------

    // A setting with its buffs (handSize, discardsPerWave...).
    public int Setting(string name)
    {
        double value = Data.Settings[name];
        foreach (var b in _buffs)
            if (b.Def.Changes == name && Active(b)) value += b.Def.Amount.Eval(BuffReader(b.Values));
        return (int)Math.Floor(value + 1e-9);
    }

    public int Cost(Card card) => Math.Max(0, card.Def.Cost + CardBonus(BuffDef.Cost, card, 0, false));

    // Damage these hand cards would deal if played now, in order (on a copy: nothing changes here).
    public int PreviewDamage(IReadOnlyList<int> uids)
    {
        var copy = Clone();
        int before = copy.Score;
        foreach (int uid in uids)
        {
            if (copy.State != Phase.Fighting) break;
            copy.Play(uid);
        }
        return copy.Score - before;
    }

    // What a card's first hits would deal if it were played next, by the value its text shows
    // them in (only those whose attack names one). Its cost is ignored.
    public Dictionary<string, int> PreviewShown(Card card)
    {
        var shown = new Dictionary<string, int>();
        if (State != Phase.Fighting || !_hand.Contains(card)) return shown;
        var copy = Clone();
        copy.Actions = 999;
        foreach (var e in copy.Play(card.Uid))
            if (e.Kind == EventKind.Hit && e.Shows != null && !shown.ContainsKey(e.Shows)) shown[e.Shows] = e.Amount;
        return shown;
    }

    // ---------- Inside ----------

    List<Event> Act(Action action)
    {
        Version++;
        _events = new List<Event>();
        action();
        var done = _events;
        _events = null;
        return done;
    }

    void StartWave()
    {
        State = Phase.Fighting;
        Turn = 1;
        Score = 0;
        EnemyHp = Wave.Hp;
        _buffs.RemoveAll(b => b.Def.Lasts <= Lasts.Combat);
        DiscardsLeft = Setting("discardsPerWave");
        _drawPile = new List<Card>(_deck);
        if (_shuffle) Shuffle(_drawPile); else _drawPile.Reverse(); // the first listed is drawn first
        _hand.Clear();
        _discard.Clear();
        ClearCombo();
        Fire(Trigger.CombatStart);
        StartTurn();
    }

    void StartTurn()
    {
        Actions = Setting("actionsPerTurn");
        HitsThisTurn = 0;
        if (Data.ComboResets == "turn") ClearCombo();
        Draw(Setting("handSize"));
        Fire(Trigger.TurnStart);
    }

    void PlayCard(Card card)
    {
        Actions -= Cost(card);
        _hand.Remove(card);
        _discard.Add(card);
        _playNo++;
        CardBonus(BuffDef.Cost, card, _playNo, true);
        _events.Add(new Event(EventKind.Play, card));

        int extraHits = CardBonus(BuffDef.Hits, card, _playNo, true);
        int replays = Math.Min(Setting("maxReplays"), CardBonus(BuffDef.Replays, card, _playNo, true));
        var reader = new Reader(this, card.Def.Values, card);
        for (int i = 0; i <= replays; i++)
        {
            if (i > 0) _events.Add(new Event(EventKind.Replay, card));
            Run(card.Def.Effects, reader, extraHits);
        }
        int play = _playNo;
        _buffs.RemoveAll(b => b.Def.Lasts == Lasts.NextCard && b.UsedOnPlay == play);
        Fire(Trigger.CardPlayed);
        if (EnemyHp <= 0) Defeat();
    }

    void Run(Step[] steps, Reader reader, int extraHits)
    {
        foreach (var step in steps)
        {
            switch (step)
            {
                case AttackStep a:
                {
                    int n = a.Hits.EvalInt(reader) + extraHits;
                    for (int i = 0; i < n; i++) Hit(a, reader);
                    break;
                }
                case GainComboStep g:
                {
                    int amount = g.Amount.EvalInt(reader);
                    if (amount != 0) SetCombo(Combo + amount);
                    break;
                }
                case SetComboStep s:
                {
                    int value = s.Value.EvalInt(reader);
                    if (value == 0) ClearCombo(); else SetCombo(value);
                    break;
                }
                case DrawStep d:
                    if (d.Card != null) DrawCard(d.Card); else Draw(d.Count.EvalInt(reader));
                    break;
                case GainActionsStep g:
                    Actions += g.Amount.EvalInt(reader);
                    break;
                case BuffStep b:
                    _buffs.Add(new Buff
                    {
                        Def = b.Buff,
                        Values = reader.Values,
                        Source = reader.Card?.Def.Id ?? reader.Source,
                        UsesLeft = b.Buff.Uses > 0 ? b.Buff.Uses : -1,
                        FirstPlay = _playNo + 1,
                        Turn = b.Buff.Lasts == Lasts.NextTurn ? Turn + 1 : Turn,
                    });
                    break;
                case RepeatStep r:
                {
                    int times = r.Times.EvalInt(reader);
                    for (int i = 0; i < times; i++) Run(r.Steps, reader, extraHits);
                    break;
                }
                case IfStep f:
                    Run(f.If.Eval(reader) != 0 ? f.Then : f.Else, reader, extraHits);
                    break;
            }
        }
    }

    void Hit(AttackStep a, Reader reader)
    {
        var card = reader.Card;
        double raw = a.Damage.Eval(reader) + HitBonus(BuffDef.Damage, card, a.Keyword);
        int dealt = Math.Max(0, (int)Math.Floor(raw + 1e-9));
        EnemyHp = Math.Max(0, EnemyHp - dealt);
        Score += dealt;
        HitsThisTurn++;
        _events.Add(new Event(EventKind.Hit, card, dealt, keyword: a.Keyword, shows: card != null ? a.Shows : null, fx: a.Fx));

        var keyword = a.Keyword != null ? Data.DamageKeywords[a.Keyword] : null;
        if (keyword?.ComboGain != null)
        {
            var plain = new Reader(this, null, null);
            int gain;
            if (ComboKeyword == null || ComboKeyword == keyword.Id)
            {
                Streak++;
                gain = keyword.ComboGain.EvalInt(plain) + (int)Math.Floor(HitBonus(BuffDef.ComboGain, card, a.Keyword) + 1e-9);
            }
            else
            {
                Streak = 0;
                gain = Data.SwitchGain.EvalInt(plain);
            }
            ComboKeyword = keyword.Id;
            SetCombo(Combo + gain);
        }
        Fire(Trigger.Hit, dealt);
    }

    // Per-hit buffs (damage, comboGain) on this hit; spends their uses.
    double HitBonus(string change, Card card, string keyword)
    {
        double sum = 0;
        bool spent = false;
        foreach (var b in _buffs)
        {
            if (b.Def.Changes != change || !Active(b) || !HitMatches(b.Def.AppliesTo, card, keyword)) continue;
            if (b.Def.Lasts == Lasts.NextCard)
            {
                if (card == null || _playNo < b.FirstPlay) continue;
                b.UsedOnPlay = _playNo;
            }
            sum += b.Def.Amount.Eval(BuffReader(b.Values));
            if (b.UsesLeft > 0 && --b.UsesLeft == 0) spent = true;
        }
        if (spent) _buffs.RemoveAll(b => b.UsesLeft == 0);
        return sum;
    }

    // Per-card buffs (hits, replays, cost) on a card. play 0: just looking (nothing is spent).
    int CardBonus(string change, Card card, int play, bool spend)
    {
        double sum = 0;
        bool spent = false;
        foreach (var b in _buffs)
        {
            if (b.Def.Changes != change || !Active(b)) continue;
            if (b.Def.AppliesTo != null && !card.Def.Tags.Contains(b.Def.AppliesTo)) continue;
            if (play > 0 && play < b.FirstPlay) continue;
            sum += b.Def.Amount.Eval(BuffReader(b.Values));
            if (!spend) continue;
            if (b.Def.Lasts == Lasts.NextCard) b.UsedOnPlay = play;
            if (b.UsesLeft > 0 && --b.UsesLeft == 0) spent = true;
        }
        if (spent) _buffs.RemoveAll(b => b.UsesLeft == 0);
        return (int)Math.Floor(sum + 1e-9);
    }

    bool Active(Buff b) => b.Def.Lasts != Lasts.NextTurn || b.Turn == Turn;

    bool HitMatches(string tag, Card card, string keyword)
    {
        if (tag == null) return true;
        if (keyword != null && (tag == keyword || tag == Data.DamageKeywords[keyword].Category)) return true;
        return card != null && Array.IndexOf(card.Def.OwnTags, tag) >= 0;
    }

    void SetCombo(int value)
    {
        int from = Combo;
        Combo = Math.Max(0, value);
        _events?.Add(new Event(EventKind.Combo, amount: Combo, from: from, keyword: ComboKeyword));
    }

    void ClearCombo()
    {
        int from = Combo;
        Combo = 0;
        ComboKeyword = null;
        Streak = 0;
        if (from != 0) _events?.Add(new Event(EventKind.Combo, amount: 0, from: from));
    }

    // From the top of the draw pile, up to the hand limit; the discard pile is shuffled back
    // in when the draw pile runs out.
    void Draw(int n)
    {
        int limit = Setting("handSize");
        for (int i = 0; i < n && _hand.Count < limit; i++)
        {
            if (_drawPile.Count == 0)
            {
                if (_discard.Count == 0) return;
                _drawPile = Shuffle(new List<Card>(_discard));
                _discard.Clear();
            }
            var card = _drawPile[^1];
            _drawPile.RemoveAt(_drawPile.Count - 1);
            _hand.Add(card);
            _events.Add(new Event(EventKind.Draw, card));
        }
    }

    // The first copy of a card from the draw pile (nothing if none is there).
    void DrawCard(string id)
    {
        if (_hand.Count >= Setting("handSize")) return;
        for (int i = _drawPile.Count - 1; i >= 0; i--)
        {
            if (_drawPile[i].Def.Id != id) continue;
            var card = _drawPile[i];
            _drawPile.RemoveAt(i);
            _hand.Add(card);
            _events.Add(new Event(EventKind.Draw, card));
            return;
        }
    }

    void Defeat()
    {
        int unused = TurnsInWave - Turn;
        var reward = new Reward
        {
            Tokens = Wave.Tokens,
            Gems = Wave.Gems,
            UnusedTurns = unused,
            Bonus = Wave.Boss ? 0 : unused * Setting("tokensPerUnusedTurn"),
            Score = Score,
        };
        Tokens += reward.Tokens + reward.Bonus;
        Gems += reward.Gems;
        LastReward = reward;
        Fire(Trigger.EnemyDefeated);
        _discard.AddRange(_hand);
        _hand.Clear();
        _buffs.RemoveAll(b => b.Def.Lasts <= Lasts.Combat);
        State = WaveIndex < _waves.Length - 1 ? Phase.Between : Phase.Cleared;
        _events.Add(new Event(EventKind.Defeated));
    }

    // Every owned relic's triggers for an event, in the order they were bought.
    void Fire(string when, int damage = 0)
    {
        if (_fireDepth > 8) return; // a trigger that keeps setting itself off
        _fireDepth++;
        foreach (var relic in _relics)
        {
            foreach (var t in relic.Triggers)
            {
                if (t.When != when) continue;
                var reader = new Reader(this, relic.Values, null, relic.Id, damage);
                if (t.If != null && t.If.Eval(reader) == 0) continue;
                Run(t.Do, reader, 0);
            }
        }
        _fireDepth--;
    }

    List<Card> Shuffle(List<Card> cards)
    {
        for (int i = cards.Count - 1; i > 0; i--)
        {
            int j = _rng.Next(i + 1);
            (cards[i], cards[j]) = (cards[j], cards[i]);
        }
        return cards;
    }

    // Buff amounts are worked out on the spot (nothing runs inside them), so one reader serves them all.
    Reader _buffReader;
    Reader BuffReader(IReadOnlyDictionary<string, double> values)
    {
        _buffReader ??= new Reader(this, null, null);
        _buffReader.Values = values;
        return _buffReader;
    }

    Combat Clone()
    {
        var c = (Combat)MemberwiseClone();
        c._deck = new List<Card>(_deck);
        c._hand = new List<Card>(_hand);
        c._drawPile = new List<Card>(_drawPile);
        c._discard = new List<Card>(_discard);
        c._buffs = _buffs.Select(b => b.Clone()).ToList();
        c._relics = new List<RelicDef>(_relics);
        c._rng = new Random(1);
        c._events = null;
        c._buffReader = null; // its own, reading the copy
        return c;
    }

    // What formulas read: their source's values first, then the game (Data/combat_settings.json, _names).
    sealed class Reader : Formula.IReader
    {
        public IReadOnlyDictionary<string, double> Values;
        public readonly Card Card;
        public readonly string Source;
        readonly Combat _c;
        readonly double _damage;

        public Reader(Combat c, IReadOnlyDictionary<string, double> values, Card card, string source = null, double damage = 0)
        { _c = c; Values = values; Card = card; Source = source; _damage = damage; }

        public double Read(string name)
        {
            if (Values != null && Values.TryGetValue(name, out double v)) return v;
            switch (name)
            {
                case "combo": return _c.Combo;
                case "streak": return _c.Streak;
                case "hits": return _c.HitsThisTurn;
                case "turn": return _c.Turn;
                case "actions": return _c.Actions;
                case "hand": return _c._hand.Count;
                case "deck": return _c._deck.Count;
                case "copies":
                {
                    if (Card == null) return 0;
                    int n = 0;
                    foreach (var d in _c._deck) if (d.Def.Id == Card.Def.Id) n++;
                    return n;
                }
                case "damage": return _damage;
            }
            throw new InvalidOperationException($"A formula reads \"{name}\", which nothing provides");
        }
    }
}
