// The actions cards, relics and keywords are made of, read from their data (the list is in
// Data/combat_settings.json, _actions and _buffs). Compile checks everything once, when the
// data loads: an unknown action, a missing field, a formula naming something it can't read,
// an unknown keyword or card. The error says where (card id, action number). Combat runs them.

using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

public abstract class Step
{
    // Steps inside this one (repeat, if), for walking the whole list.
    public virtual IEnumerable<Step[]> Children { get { yield break; } }
}

public sealed class AttackStep : Step
{
    public Formula Hits;
    public Formula Damage;
    public string Keyword; // a damage keyword id, or null
    public string Shows;   // the value in the card's text that shows one hit's real damage, or null
    public string Fx;      // the visual effect of its hits, by name, or null for its keyword's
    public bool AlwaysCrit; // its hits always crit
}

public sealed class GainComboStep : Step { public Formula Amount; }
public sealed class SetComboStep : Step { public Formula Value; }
public sealed class GainActionsStep : Step { public Formula Amount; }

public sealed class DrawStep : Step
{
    public Formula Count; // when Card is null
    public string Card;   // a card id: draw the first copy in the draw pile
}

public sealed class BuffStep : Step { public BuffDef Buff; }

// Fervor (Data/keywords.json): raise it one level at once.
public sealed class LevelUpStep : Step { }

// Runs its steps if one of the card's own hits so far raised the Fervor level.
public sealed class OnLevelUpStep : Step
{
    public Step[] Steps;
    public override IEnumerable<Step[]> Children { get { yield return Steps; } }
}

public sealed class RepeatStep : Step
{
    public Formula Times;
    public Step[] Steps;
    public override IEnumerable<Step[]> Children { get { yield return Steps; } }
}

public sealed class IfStep : Step
{
    public Formula If;
    public Step[] Then;
    public Step[] Else;
    public override IEnumerable<Step[]> Children { get { yield return Then; yield return Else; } }
}

public enum Lasts { NextCard, ThisTurn, NextTurn, Combat, Campaign, Permanent }

public sealed class BuffDef
{
    // What it changes: one of these, or a combat setting's name.
    public const string Damage = "damage", ComboGain = "comboGain", Hits = "hits", Replays = "replays", Cost = "cost",
        Vulnerable = "vulnerable", // the enemy takes this much more damage (0.5: +50%), from every hit
        Multiplier = "multiplier", // a hit's damage times (1 + amount): 1 doubles it
        CritDamage = "critDamage"; // a crit deals this much more (0.5: x3 instead of x2.5)

    public string Changes;
    public Formula Amount;
    public string AppliesTo; // a tag, or null for everything
    public Lasts Lasts;
    public int Uses;         // 0: no limit

    public bool PerHit => Changes == Damage || Changes == ComboGain || Changes == Multiplier || Changes == CritDamage;
    public bool PerCard => Changes == Hits || Changes == Replays || Changes == Cost;
}

[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // fixed tables, never changed
public static class CardEffects
{
    // Names every formula can read, besides its source's values (Data/combat_settings.json, _names).
    public static readonly string[] GameNames = { "combo", "chain", "hits", "turn", "actions", "hand", "deck", "copies", "discards" };

    static readonly Dictionary<string, Lasts> LastsByName = new()
    {
        ["nextCard"] = Lasts.NextCard, ["thisTurn"] = Lasts.ThisTurn, ["nextTurn"] = Lasts.NextTurn,
        ["combat"] = Lasts.Combat, ["campaign"] = Lasts.Campaign, ["permanent"] = Lasts.Permanent,
    };

    // Everything a list of steps needs checked against the rest of the data.
    public sealed class Context
    {
        public string Where;                      // "card spark", for errors
        public Func<string, bool> CanRead;        // the source's values and extra names (game names are always fine)
        public Func<string, bool> IsKeyword;      // a damage keyword id
        public Func<string, bool> IsSetting;      // a combat setting name
        public List<(string card, string where)> DrawnCards; // checked once every card is known
        public Func<string, bool> HasValue;       // the source's own values (for "shows")
    }

    public static Step[] Compile(JToken token, Context c, string where = null)
    {
        where ??= c.Where;
        if (token == null || token.Type == JTokenType.Null) return Array.Empty<Step>();
        if (token is not JArray list) throw new FormatException($"{where}: expected a list of actions");
        var steps = new Step[list.Count];
        for (int i = 0; i < list.Count; i++) steps[i] = CompileOne(list[i] as JObject, c, $"{where}, action {i + 1}");
        return steps;
    }

    static Step CompileOne(JObject o, Context c, string at)
    {
        if (o == null) throw new FormatException($"{at}: expected an action");
        string op = (string)o["op"];
        switch (op)
        {
            case "attack":
            {
                string keyword = (string)o["keyword"];
                if (keyword != null && !c.IsKeyword(keyword)) throw new FormatException($"{at}: no damage keyword \"{keyword}\"");
                string shows = (string)o["shows"];
                if (shows != null && (c.HasValue == null || !c.HasValue(shows))) throw new FormatException($"{at}: shows \"{shows}\", which isn't one of its values");
                return new AttackStep
                {
                    Hits = Optional(o, "hits", 1, c, at),
                    Damage = Required(o, "damage", c, at),
                    Keyword = keyword,
                    Shows = shows,
                    Fx = (string)o["fx"],
                    AlwaysCrit = (bool?)o["alwaysCrit"] ?? false,
                };
            }
            case "gainCombo": return new GainComboStep { Amount = Required(o, "amount", c, at) };
            case "setCombo": return new SetComboStep { Value = Required(o, "value", c, at) };
            case "gainActions": return new GainActionsStep { Amount = Required(o, "amount", c, at) };
            case "draw":
            {
                string card = (string)o["card"];
                if (card != null) { c.DrawnCards?.Add((card, at)); return new DrawStep { Card = card }; }
                return new DrawStep { Count = Optional(o, "count", 1, c, at) };
            }
            case "buff": return new BuffStep { Buff = CompileBuff(o, c, at, needsLasts: true) };
            case "levelUp": return new LevelUpStep();
            case "onLevelUp": return new OnLevelUpStep { Steps = Compile(Need(o, "steps", at), c, $"{at} (steps)") };
            case "repeat":
                return new RepeatStep { Times = Required(o, "times", c, at), Steps = Compile(Need(o, "steps", at), c, $"{at} (steps)") };
            case "if":
                return new IfStep
                {
                    If = Required(o, "if", c, at),
                    Then = Compile(Need(o, "then", at), c, $"{at} (then)"),
                    Else = Compile(o["else"], c, $"{at} (else)"),
                };
            case null: throw new FormatException($"{at}: no \"op\"");
            default: throw new FormatException($"{at}: unknown action \"{op}\"");
        }
    }

    // A buff, from an action or a relic's buff list (which lasts as long as the relic).
    public static BuffDef CompileBuff(JObject o, Context c, string at, bool needsLasts)
    {
        string changes = (string)o["changes"];
        if (changes == null) throw new FormatException($"{at}: a buff needs \"changes\"");
        bool known = changes is BuffDef.Damage or BuffDef.ComboGain or BuffDef.Hits or BuffDef.Replays or BuffDef.Cost or BuffDef.Vulnerable
            or BuffDef.Multiplier or BuffDef.CritDamage;
        if (!known && !c.IsSetting(changes)) throw new FormatException($"{at}: a buff can't change \"{changes}\" (damage, comboGain, multiplier, critDamage, hits, replays, cost, vulnerable or a combat setting)");

        var lasts = Lasts.Campaign;
        string lastsName = (string)o["lasts"];
        if (lastsName != null)
        {
            if (!LastsByName.TryGetValue(lastsName, out lasts)) throw new FormatException($"{at}: lasts \"{lastsName}\" isn't one of {string.Join(", ", LastsByName.Keys)}");
        }
        else if (needsLasts) throw new FormatException($"{at}: a buff needs \"lasts\"");

        int uses = o["uses"] == null ? 0 : (int)o["uses"];
        if (uses < 0) throw new FormatException($"{at}: uses can't be negative");

        return new BuffDef
        {
            Changes = changes,
            Amount = Required(o, "amount", c, at),
            AppliesTo = (string)o["appliesTo"],
            Lasts = lasts,
            Uses = uses,
        };
    }

    // A trigger's or keyword's lone formula (if, comboGain).
    public static Formula CompileFormula(JToken token, Context c, string at)
    {
        var f = ToFormula(token, at);
        CheckNames(f, c, at);
        return f;
    }

    static JToken Need(JObject o, string field, string at) =>
        o[field] ?? throw new FormatException($"{at}: \"{(string)o["op"]}\" needs \"{field}\"");

    static Formula Required(JObject o, string field, Context c, string at) => CompileFormula(Need(o, field, at), c, $"{at} {field}");

    static Formula Optional(JObject o, string field, double fallback, Context c, string at) =>
        o[field] == null ? Formula.Constant(fallback) : CompileFormula(o[field], c, $"{at} {field}");

    static Formula ToFormula(JToken t, string at) =>
        t.Type is JTokenType.Integer or JTokenType.Float
            ? Formula.Constant((double)t)
            : t.Type == JTokenType.String ? Formula.Parse((string)t, at) : throw new FormatException($"{at}: expected a number or a formula");

    static void CheckNames(Formula f, Context c, string at)
    {
        foreach (var name in f.Names)
            if (Array.IndexOf(GameNames, name) < 0 && (c.CanRead == null || !c.CanRead(name)))
                throw new FormatException($"{at}: \"{f.Source}\" reads \"{name}\", which isn't one of its values or a game name");
    }

    // Every step in a list, nested ones included.
    public static IEnumerable<Step> All(Step[] steps)
    {
        foreach (var s in steps)
        {
            yield return s;
            foreach (var child in s.Children)
                foreach (var inner in All(child)) yield return inner;
        }
    }
}
