// Card and deck definitions (engine.js header). Cards and decks come from the shared
// JSON data (Resources/Data); a card is pure data: its Effects are steps run by the
// calculator in Core/Cards/Effects.cs, its text comes from Data/text/cards.json.
//
// CARD: Id, Name, Owner ("elf" | "mage"), Tags (direction: "arrow", "rune", "lightning",
//   "wind"; arrow and lightning also set the Combo color of its hits), Type ("attack" |
//   "skill"), Rarity ("common" | "uncommon" | "rare"), Cost, Text (filled from Values),
//   Keywords (keyword ids named in the text), Effects (steps), optional CostFn, Play(ctx).
//   Upgraded is the card's upgraded version (or null).
// DECK: Id, Name, Pairing, Description, List (card ids), Pool (ids the shop offers).
//
// COMBO lives for one turn: Value, Color (null | "white" | <hit type>), Ramp.
// Every hit reads Combo first (for its damage), then adds to it, by the rules in
// data/keywords.json (Cards.HitTypes), which are currently:
//   arrow hit on arrow (or white/empty) Combo: +2.
//   lightning hit on lightning (or white/empty) Combo: +Ramp, then Ramp grows (1, 2, 3...).
//   a hit of the other type: +0, and Combo takes its color (lightning's Ramp restarts at 1).
// Granting Combo changes only the number (empty Combo turns white).

using System;
using System.Collections.Generic;

namespace AdvDeck.Core
{
    public static class Owners
    {
        public const string Elf = "elf", Mage = "mage";
    }

    public static class CardTypes
    {
        public const string Attack = "attack", Skill = "skill";
    }

    public static class ComboColors
    {
        public const string White = "white", Arrow = "arrow", Lightning = "lightning";
    }

    public sealed class CardDef
    {
        public string Id;
        // Text fields read in the current language (Lang); *Zh holds the Chinese.
        string _name, _nameZh;
        public string Name { get => Lang.Pick(_name, _nameZh); set => _name = value; }
        public string NameZh { get => _nameZh; set => _nameZh = value; }
        public string Owner = Owners.Elf;
        public string[] Tags = Array.Empty<string>();
        public string Type = CardTypes.Attack;
        public string Rarity = "common";
        public string Art;            // card picture (Resources/CardFace/Art/<id>), or null for the direction emblem
        // Sound overrides (cards.json sfx): "play" (as it lands) and "hit" (each damage hit). A key
        // present with null means silent; a missing key uses the default (Sfx.CardSound).
        public Dictionary<string, string> Sfx = new Dictionary<string, string>();
        public string Strike;         // "sky": its lightning falls from above instead of leaving the mage
        public string[] Keywords = Array.Empty<string>();
        public int Cost;
        string _text, _textZh;
        public string Text { get => Lang.Pick(_text, _textZh); set => _text = value; }
        public string TextZh { get => _textZh; set => _textZh = value; }
        public Dictionary<string, int> Values = new Dictionary<string, int>();
        public bool IsUpgraded;
        public CardDef Upgraded; // the upgraded version, on a base card
        public List<Step> Effects = new List<Step>(); // what it does (data/cards.json "effects")
        public Func<CostQuery, int> CostFn; // optional dynamic cost
        public Action<CardContext> Play;

        public bool HasTag(string tag) => Array.IndexOf(Tags, tag) >= 0;
        public bool IsAttack => Type == CardTypes.Attack;

        // The Combo color this card's hits have: its first tag that names a hit type (null for none).
        public string HitType => Cards.HitTypeOf(this);
    }

    public sealed class KeywordDef
    {
        public string Id;
        public string NameEn => _name; // the English name, for finding the keyword in card text
        string _name, _nameZh;
        public string Name { get => Lang.Pick(_name, _nameZh); set => _name = value; }
        public string NameZh { get => _nameZh; set => _nameZh = value; }
        string _text, _textZh;
        public string Text { get => Lang.Pick(_text, _textZh); set => _text = value; }
        public string TextZh { get => _textZh; set => _textZh = value; }
    }

    public readonly struct HitInfo
    {
        public readonly int Amount;
        public readonly CardDef Def;
        public HitInfo(int amount, CardDef def) { Amount = amount; Def = def; }
    }

    // Combat hooks (relics).
    public class Hooks
    {
        public Action<CardContext, HitInfo> OnHit;
        public Action<CardContext, CardDef> OnPlay;
        public Action<CardContext> OnRoundStart;
        public Action<CardContext> OnRoundEnd;
    }

    public sealed class DeckDef
    {
        public string Id;
        string _name, _nameZh;
        public string Name { get => Lang.Pick(_name, _nameZh); set => _name = value; }
        public string NameZh { get => _nameZh; set => _nameZh = value; }
        string _pairing, _pairingZh;
        public string Pairing { get => Lang.Pick(_pairing, _pairingZh); set => _pairing = value; }
        public string PairingZh { get => _pairingZh; set => _pairingZh = value; }
        string _description, _descriptionZh;
        public string Description { get => Lang.Pick(_description, _descriptionZh); set => _description = value; }
        public string DescriptionZh { get => _descriptionZh; set => _descriptionZh = value; }

        public string[] List;
        public string[] Pool = Array.Empty<string>();
    }

    // The run's rules (data.js RULES), which relics may change.
    public sealed class RuleSet
    {
        public int HandSize = GameConfig.Rules.HandSize;
        public int ActionPoints = GameConfig.Rules.ActionPoints;
        public int RoundsPerWave = GameConfig.Rules.RoundsPerWave;
        public int BossRoundsPerWave = GameConfig.Rules.BossRoundsPerWave;
        public int DiscardsPerWave = GameConfig.Rules.DiscardsPerWave;
        public int TokensPerUnusedRound = GameConfig.Rules.TokensPerUnusedRound;
        public int MaxReplays = GameConfig.Rules.MaxReplays;
        public RuleSet Copy() => (RuleSet)MemberwiseClone();
    }

    public sealed class ComboState
    {
        public int Value;
        public string Color;  // null | white | arrow | lightning
        public int Ramp = 1;  // what the next lightning hit adds
        public ComboState Copy() => (ComboState)MemberwiseClone();
    }

    // This turn's stats, raised by cards (turnBonus; e.g. arrowBonus, lightningCombo, read by
    // the Combo rules). Unset ones read as 0.
    public sealed class TurnMods
    {
        public Dictionary<string, int> Stats = new Dictionary<string, int>();
        public TurnMods Copy() => new TurnMods { Stats = new Dictionary<string, int>(Stats) };
    }

    // Pending buffs for the next Attack this turn.
    public sealed class NextAttackBuff
    {
        public int Hits;
        public List<int> HitsPer = new List<int>();
        public List<int> ReplayPer = new List<int>();
        public NextAttackBuff Copy() => new NextAttackBuff { Hits = Hits, HitsPer = new List<int>(HitsPer), ReplayPer = new List<int>(ReplayPer) };
    }

    // What a CostFn can read.
    public sealed class CostQuery
    {
        readonly GameState _s;
        internal CostQuery(GameState s) { _s = s; }
        public CardDef Prev => _s.Played.Count > 0 ? _s.Played[_s.Played.Count - 1] : null;
        public IReadOnlyList<CardDef> Played => _s.Played;
        public int HitsThisRound => _s.HitsThisRound;
        public int Combo => _s.Combo.Value;
    }

    public enum ModDuration { Next, Round }

    // Relic hit bonuses.
    public sealed class Mod
    {
        public int Amount;
        public Func<CardDef, bool> Match;
        public ModDuration Duration;
        public bool Once;  // a Round bonus that only applies to the first matching hit
        public bool Used;
        public Mod Copy() => (Mod)MemberwiseClone();
    }

    // The card context passed to Play() and to relic hooks.
    public sealed class CardContext
    {
        readonly GameState _s;
        readonly List<GameEvent> _events;
        readonly int _extraHits;

        public readonly CardDef Def;
        public readonly Wave Enemy;

        internal CardContext(GameState s, CardDef def, List<GameEvent> events, int extraHits = 0)
        {
            _s = s; Def = def; _events = events; _extraHits = extraHits;
            Enemy = s.WaveIndex < s.Waves.Count ? s.CurrentEnemy : null;
        }

        public CardDef Prev => _s.Played.Count > 0 ? _s.Played[_s.Played.Count - 1] : null;
        public IReadOnlyList<CardDef> Played => _s.Played;
        public int HitsThisRound => _s.HitsThisRound;
        public int Round => _s.Round;
        public int Combo => _s.Combo.Value;
        public string ComboColor => _s.Combo.Color;
        public TurnMods Turn => _s.Turn;
        public int Ramp => _s.Combo.Ramp;
        public int Ap => _s.Ap;
        public int HandSize => _s.Hand.Count;
        public int DeckSize => _s.Deck.Count;

        // ---------- Combo ----------

        void SetComboRaw(int value, string color)
        {
            var c = _s.Combo;
            int from = c.Value;
            c.Value = Math.Max(0, value);
            c.Color = c.Value == 0 && color == ComboColors.White ? null : color;
            _events.Add(new GameEvent { Type = GameEventType.Combo, From = from, To = c.Value, Color = c.Color });
        }

        public void GainCombo(int n)
        {
            if (n != 0) SetComboRaw(_s.Combo.Value + n, _s.Combo.Color ?? ComboColors.White);
        }

        // SetCombo(0) fully resets the color and the lightning ramp.
        public void SetCombo(int v)
        {
            if (v == 0) { SetComboRaw(0, null); _s.Combo.Ramp = 1; }
            else SetComboRaw(v, _s.Combo.Color);
        }

        // ---------- Damage ----------

        // One hit: damage reads the current Combo, then the hit adds its own (Combo rules).
        int Hit(Func<double> damage)
        {
            if (Enemy == null) return 0;
            var combo = _s.Combo;
            string type = Def?.HitType;
            HitRule rule = type != null ? Cards.HitTypes[type] : null;
            double amount = damage();
            if (rule?.BonusDamage != null) amount += rule.BonusDamage.Number(Effects.MakeEnv(this));
            foreach (var m in _s.Mods)
            {
                if (m.Match != null && !m.Match(Def)) continue;
                amount += m.Amount;
                if (m.Duration == ModDuration.Next || m.Once) m.Used = true;
            }
            _s.Mods.RemoveAll(m => m.Used);

            // Overkill still counts toward the wave's score. Rounded like JavaScript's Math.round.
            int dealt = Math.Max(0, (int)Math.Floor(amount + 0.5));
            Enemy.Hp = Math.Max(0, Enemy.Hp - dealt);
            _s.Score += dealt;
            _s.HitsThisRound += 1;
            _events.Add(new GameEvent { Type = GameEventType.Damage, Amount = dealt, Hit = true, Tags = Def?.Tags, Owner = Def?.Owner, CardId = Def?.Id });

            if (rule != null)
            {
                bool fresh = combo.Color == null || combo.Color == ComboColors.White;
                if (combo.Color == type || fresh)
                {
                    int add = (int)Math.Floor(rule.Gain.Number(Effects.MakeEnv(this)));
                    if (rule.Ramp) combo.Ramp += 1;
                    SetComboRaw(combo.Value + add, type);
                }
                else
                {
                    if (rule.Ramp) combo.Ramp = 1;
                    SetComboRaw(combo.Value + (int)Math.Floor(Cards.SwitchGain.Number(Effects.MakeEnv(this))), type);
                }
            }
            GameEngine.Fire(_s, h => h.OnHit?.Invoke(this, new HitInfo(dealt, Def)));
            return dealt;
        }

        // `times` hits (+ the pending "next Attack" extra hits). damage() is read before each
        // hit adds its own Combo.
        public int Attack(int times, Func<double> damage)
        {
            int sum = 0;
            for (int i = 0; i < times + _extraHits; i++) sum += Hit(damage);
            return sum;
        }

        public int Attack(int times, int damage) => Attack(times, () => damage);

        // ---------- Buffs, draws ----------

        // Buffs the next Attack this turn: +hits, +1 hit per hitsPer Combo, 1 replay per
        // replayPer Combo (counted when that Attack is played).
        public void BuffNextAttack(int hits = 0, int hitsPer = 0, int replayPer = 0)
        {
            var b = _s.NextAttack ??= new NextAttackBuff();
            b.Hits += hits;
            if (hitsPer > 0) b.HitsPer.Add(hitsPer);
            if (replayPer > 0) b.ReplayPer.Add(replayPer);
        }

        public void Draw(int n) => GameEngine.DrawCards(_s, n, _events);

        // Draw the first copy of a card from the draw pile (nothing if none is there).
        public bool DrawCard(string id) => GameEngine.DrawSpecific(_s, id, _events);

        // Copies of a card in the deck you own.
        public int Owned(string id) => _s.Deck.FindAll(c => c.Id == id).Count;

        public void GainAp(int n) => _s.Ap += n;

        // +damage to later hits; match filters by the card dealing the hit. Next lasts until
        // used; Round lasts all turn (once: first matching hit only).
        public void BonusHits(int amount, Func<CardDef, bool> match = null, ModDuration duration = ModDuration.Next, bool once = false) =>
            _s.Mods.Add(new Mod { Amount = amount, Match = match, Duration = duration, Once = once });
    }
}
