// Everything the fights are made of, read from the data files once and checked as a whole:
// cards (Data/cards.json), keywords (Data/keywords.json), how a fight runs
// (Data/combat_settings.json), relics (Data/relics.json), the starting decks
// (Data/decks.json), the enemies (Data/enemies.json) and the locations with their waves
// (Data/locations.json). A mistake in any of them fails here, when the game loads, saying
// where it is.

using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

public sealed class CardDef
{
    public string Id;
    public CardView.Owner Owner;
    public CardView.Rarity Rarity;
    public int Cost;
    public bool Upgraded;
    public IReadOnlyDictionary<string, double> Values;
    public Step[] Effects;
    public HashSet<string> Tags;  // its own tags, plus keywords, categories, damage/support and its id
    public string[] OwnTags;      // only the ones written on the card (per-hit buffs check these)
    public CardDef Upgrade;       // the upgraded card (null on an upgraded one)
    public string Cast;           // its cast effect's name (null: its owner's)
    public bool ElfAttack;        // an elf card that attacks: Fervor gives it bonuses, and its hits fill Fervor
    public AttackStep FirstAttack; // its first attack (red Fervor's bonus hits copy it), or null
    public bool Unique;           // one copy only: buying another upgrades it instead
    public bool ToHandOnFirstRed; // the first time Fervor turns red in a wave, it moves into the hand
    public int ReplaysAtRed;      // played at red, it plays this many more times
    public IReadOnlyDictionary<string, string> Sfx; // its own sounds by kind (play, hit); others by default (Sfx.CardSound)

    // The card's numbers, for its face.
    public CardView.Number[] Numbers() =>
        Values.Select(v => new CardView.Number { name = v.Key, value = (int)Math.Round(v.Value) }).ToArray();
}

public sealed class DamageKeyword
{
    public string Id;
    public string Category;   // physical | magical
    public string Owner;      // elf | mage
    public int Fervor;        // Fervor points each hit adds (only from elf attack cards)
    public Formula ComboGain; // null: its hits leave Combo alone
    public UnityEngine.Color Color; // the Combo counter after its hits
}

public sealed class RelicDef
{
    public string Id;
    public int Price;
    public IReadOnlyDictionary<string, double> Values;
    public BuffDef[] Buffs;
    public Trigger[] Triggers;
}

public sealed class Trigger
{
    public const string CombatStart = "combatStart", TurnStart = "turnStart", TurnEnd = "turnEnd",
        CardPlayed = "cardPlayed", Hit = "hit", EnemyDefeated = "enemyDefeated";
    public static readonly string[] Events = { CombatStart, TurnStart, TurnEnd, CardPlayed, Hit, EnemyDefeated };

    public string When;
    public Formula If; // null: always
    public Step[] Do;
}

public sealed class EnemyDef
{
    public string Id;
    public bool Boss;     // a boss wave: more turns, no unused-turn bonus
    public float Height;  // the figure's height on the field (BattleScene's units)
}

// One wave of a location: its enemy, with this wave's health and drops.
public sealed class WaveDef
{
    public EnemyDef Enemy;
    public int Hp;
    public int Tokens;
    public int Gems;
    public string[][] ShopOffers; // the shop after this wave: the cards offered by each roll in turn (then random), or null
    public bool Boss => Enemy.Boss;
}

public sealed class LocationDef
{
    public string Id;
    public string Country;  // Data/world.json
    public int Tier;        // 0 (the tutorial) is open from the start; a tier opens once every lower tier is cleared
    public string Backdrop; // the battle background picture's name
    public int RelicSlots;  // how many relics can be owned here (-1: no limit)
    public string[] Requires; // locations that must be cleared before this one opens (besides its tier)
    public string FixedDeck;  // a fixed deck (Data/decks.json) this fight always uses instead of the chosen one, or null
    public WaveDef[] Waves;
    public EnemyDef Boss => Waves[^1].Enemy; // the last enemy
}

// A conversation (Data/dialogue.json): how it looks and its lines.
public sealed class DialogueDef
{
    public string Id;
    public string Background; // a picture's name, or null: the screen behind shows through
    public float Dim;         // how much darker what's behind gets (0 to 1)
    public bool BoxTop;       // the dialogue box at the top instead of the bottom
    public bool Captions;     // lines shown as captions at the bottom: no box, no characters
    public bool Bubbles;      // lines shown as speech bubbles over the speakers' standees in a fight
    public float Black;       // seconds of black screen before it starts (0: none)
    public string Left, Right; // the characters on each side at the start, by outfit (freude1...; null: none)
    public bool Enter;        // each side's character stays off screen until their first line
    public string Music;      // a track's name (DialogueView's music), looping from its start until the conversations end; null: none
    public Dictionary<string, string> Names = new(); // a person's shown name in this conversation, by person (freude): a text key
    public DialogueLine[] Lines;

    public const string Player = "player"; // the speaker id for the player, who doesn't stand on either side

    // A character id is an outfit: its person and a number (freude1, freude2...: the same
    // person, Freude, dressed differently). The person is the id without its number.
    public static string Person(string character) => character?.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9');

    // The text key of a character's shown name: this conversation's name for its person, else
    // its person's usual one (dialogue.name.<person>; the player's is dialogue.name.player).
    public string NameKey(string character) =>
        Names.TryGetValue(Person(character), out var key) ? key : character == Player ? "dialogue.name.player" : $"dialogue.name.{Person(character)}";
}

public sealed class DialogueLine
{
    public string[] Speakers; // one or two of the characters (an outfit of Left's or Right's person) and the player; empty: narration
    public string Voice;      // instead of speakers: a name (a text key) for a voice no character on screen is tied to, or null
    public string Text;       // a key in Data/Text/<language>/dialogue.json; for captions, the key of its rows (Text.1, Text.2...); null on a pause
    public string Background; // captions: the picture behind this line (a name in DialogueView's backgrounds)
    public float Pause;       // captions: a line with no text, held this many seconds (the background alone)
    public float Transition;  // a conversation's last line: seconds for each step of the change into the next conversation (0: DialogueView's DEFAULT_TRANSITION_SECONDS)
    public string Style;      // bubbles: how the bubble looks and moves (BubbleWobble), or null for the plain one

    public const string BubbleWobble = "bubble_wobble"; // a round bubble around the text, still pointing at the speaker, that wobbles as it appears
}

// The shop's numbers (Data/shop.json).
public sealed class ShopRules
{
    public int CardOffers, RelicOffers, UpgradePrice, RemovePrice, RemovePriceStep, RerollPrice, MinDeck;
    public Dictionary<CardView.Rarity, int> RarityOdds = new(), CardPrice = new();
}

public sealed class GameData
{
    public readonly Dictionary<string, CardDef> Cards = new();
    public readonly List<CardDef> CardList = new(); // in file order
    public readonly Dictionary<string, DamageKeyword> DamageKeywords = new();
    public readonly Dictionary<string, double> Settings = new();
    public readonly Dictionary<string, RelicDef> Relics = new();
    public readonly Dictionary<string, string[]> Decks = new();
    public readonly Dictionary<string, string[][]> DeckWaveOrders = new(); // a fixed deck's draw order in each wave (waveOrders)
    public ShopRules Shop;
    public readonly List<string> DeckOrder = new();          // the decks the selector offers (fixed decks aren't)
    public readonly HashSet<string> FixedDecks = new();      // decks drawn in their listed order, never offered
    public readonly Dictionary<string, EnemyDef> Enemies = new();
    public readonly Dictionary<string, LocationDef> Locations = new();
    public readonly List<LocationDef> LocationList = new(); // in file order
    public readonly Dictionary<string, DialogueDef> Dialogues = new();
    public readonly List<string> KeywordIds = new(); // every keyword (combo, then the damage keywords), in file order
    public string ComboResets;   // turn | combat
    public UnityEngine.Color ComboColor; // the Combo counter before any hit

    // Fervor (Data/keywords.json, fervor): the levels are none, white, yellow, red (0 to 3).
    public int[] FervorToNext;        // points to go up from none, white, yellow
    public double WhiteDamage;        // white or higher: hits deal this much more (0.2: +20%)
    public double YellowCritChance;   // yellow or higher: each hit's chance to crit
    public double CritDamage;         // a crit deals this many times the damage
    public int RedBonusHits;          // red: extra hits put in front of the card's own
    public double RedBonusDamage;     // each one deals this much of the card's first hit

    // The files after settings may be null when only the cards are needed (tests); locations
    // need the enemies.
    public static GameData Load(string cards, string keywords, string settings, string relics = null, string decks = null,
        string enemies = null, string locations = null, string shop = null, string dialogue = null)
    {
        var data = new GameData();
        data.ReadSettings(JObject.Parse(settings));
        data.ReadKeywords(JObject.Parse(keywords));
        data.ReadCards(JObject.Parse(cards));
        if (relics != null) data.ReadRelics(JObject.Parse(relics));
        if (decks != null) data.ReadDecks(JObject.Parse(decks));
        if (enemies != null) data.ReadEnemies(JObject.Parse(enemies));
        if (locations != null) data.ReadLocations(JObject.Parse(locations));
        if (shop != null) data.ReadShop(JObject.Parse(shop));
        if (dialogue != null) data.ReadDialogue(JObject.Parse(dialogue));
        return data;
    }

    static UnityEngine.Color ReadColor(JToken t, string where)
    {
        if (t == null) return UnityEngine.Color.white;
        if (UnityEngine.ColorUtility.TryParseHtmlString((string)t, out var c)) return c;
        throw new FormatException($"{where}: color \"{t}\" isn't a #rrggbb color");
    }

    public int Setting(string name) => (int)Settings[name];

    // The cards' text in every language: each card has its name and first line, every {name}
    // in its text is one of its values, and a card that deals keyword damage says so; every
    // enemy has a name and every location a name and description. text(language, key) returns the key itself when there's no such text.
    public List<string> CheckText(IEnumerable<string> languages, Func<string, string, string> text)
    {
        var problems = new List<string>();
        foreach (var lang in languages)
        foreach (var card in CardList)
        {
            string Key(string part) => $"cards.{card.Id}.{part}";
            foreach (var part in new[] { "name", "line1" })
                if (text(lang, Key(part)) == Key(part)) problems.Add($"{lang}: card {card.Id} has no {part}");
            string lines = text(lang, Key("line1")) + " " + text(lang, Key("line2"));
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(lines, @"\{(\w+)\}"))
                if (!card.Values.ContainsKey(m.Groups[1].Value)) problems.Add($"{lang}: card {card.Id} shows {{{m.Groups[1].Value}}}, which isn't one of its values");
            foreach (var step in CardEffects.All(card.Effects))
                if (step is AttackStep a && a.Keyword != null && lines.IndexOf(text(lang, $"keywords.{a.Keyword}.name"), StringComparison.OrdinalIgnoreCase) < 0)
                    problems.Add($"{lang}: card {card.Id} deals {a.Keyword} damage, but its text doesn't say so");
        }
        foreach (var lang in languages)
        {
            foreach (var e in Enemies.Values)
                if (text(lang, $"enemies.{e.Id}.name") == $"enemies.{e.Id}.name") problems.Add($"{lang}: enemy {e.Id} has no name");
            foreach (var l in LocationList)
                foreach (var part in new[] { "name", "blurb" })
                    if (text(lang, $"locations.{l.Id}.{part}") == $"locations.{l.Id}.{part}") problems.Add($"{lang}: location {l.Id} has no {part}");
            foreach (var d in Dialogues.Values)
            {
                foreach (var line in d.Lines)
                {
                    if (line.Text == null) continue; // a pause
                    string first = d.Captions ? line.Text + ".1" : line.Text; // captions: at least a first row
                    if (text(lang, first) == first) problems.Add($"{lang}: dialogue {d.Id} has no text for {first}");
                    foreach (var who in d.Bubbles ? Array.Empty<string>() : line.Speakers) // bubbles show no names
                        if (text(lang, d.NameKey(who)) == d.NameKey(who)) problems.Add($"{lang}: dialogue {d.Id}: {who} has no name ({d.NameKey(who)})");
                    if (line.Voice != null && text(lang, line.Voice) == line.Voice) problems.Add($"{lang}: dialogue {d.Id}: no text for the voice {line.Voice}");
                    if (line.Speakers.Length == 2 && text(lang, "dialogue.together") == "dialogue.together") problems.Add($"{lang}: no text for dialogue.together");
                }
            }
        }
        return problems.Distinct().ToList();
    }

    // ---------- Reading ----------

    void ReadSettings(JObject o)
    {
        foreach (var p in o.Properties())
        {
            if (p.Name.StartsWith("_")) continue;
            if (p.Value.Type is not (JTokenType.Integer or JTokenType.Float)) throw new FormatException($"combat_settings: \"{p.Name}\" should be a number");
            Settings[p.Name] = (double)p.Value;
        }
        foreach (var need in new[] { "handSize", "actionsPerTurn", "turnsPerWave", "turnsPerBossWave", "discardsPerWave", "tokensPerUnusedTurn", "maxReplays", "chainStart" })
            if (!Settings.ContainsKey(need)) throw new FormatException($"combat_settings: missing \"{need}\"");

        // The documented names and the ones the game provides must match.
        var documented = (o["_names"] as JObject)?.Properties().Select(p => p.Name).Where(n => !n.StartsWith("_")).ToHashSet() ?? new HashSet<string>();
        var provided = CardEffects.GameNames.ToHashSet();
        if (!documented.SetEquals(provided))
            throw new FormatException($"combat_settings: _names should list exactly {string.Join(", ", provided)}");
    }

    CardEffects.Context Context(string where, IReadOnlyDictionary<string, double> values, List<(string, string)> drawn, params string[] extra) => new()
    {
        Where = where,
        CanRead = n => (values != null && values.ContainsKey(n)) || Array.IndexOf(extra, n) >= 0,
        HasValue = n => values != null && values.ContainsKey(n),
        IsKeyword = DamageKeywords.ContainsKey,
        IsSetting = Settings.ContainsKey,
        DrawnCards = drawn,
    };

    void ReadKeywords(JObject o)
    {
        var combo = o["combo"] as JObject ?? throw new FormatException("keywords: missing \"combo\"");
        ComboResets = (string)combo["resets"] ?? "turn";
        if (ComboResets is not ("turn" or "combat")) throw new FormatException("keywords: combo resets is turn or combat");
        ComboColor = ReadColor(combo["color"], "keyword combo");
        KeywordIds.Add("combo");

        foreach (JObject k in o["damage"] ?? new JArray())
        {
            string id = (string)k["id"];
            string where = $"keyword {id}";
            string category = (string)k["category"];
            if (category is not ("physical" or "magical")) throw new FormatException($"{where}: category is physical or magical");
            string owner = (string)k["owner"];
            if (owner is not ("elf" or "mage")) throw new FormatException($"{where}: owner is elf or mage");
            DamageKeywords[id] = new DamageKeyword
            {
                Id = id,
                Category = category,
                Owner = owner,
                Fervor = (int?)k["fervor"] ?? 0,
                ComboGain = k["comboGain"] == null ? null : CardEffects.CompileFormula(k["comboGain"], Context(where, null, null), $"{where} comboGain"),
                Color = ReadColor(k["color"], where),
            };
            KeywordIds.Add(id);
        }

        var f = o["fervor"] as JObject ?? throw new FormatException("keywords: missing \"fervor\"");
        double Num(string field) => (double?)f[field] ?? throw new FormatException($"keywords: fervor needs \"{field}\"");
        var toNext = f["pointsToNext"] as JObject ?? throw new FormatException("keywords: fervor needs \"pointsToNext\"");
        FervorToNext = new[] { "none", "white", "yellow" }
            .Select(l => (int?)toNext[l] ?? throw new FormatException($"keywords: fervor pointsToNext has no {l}")).ToArray();
        if (FervorToNext.Any(n => n <= 0)) throw new FormatException("keywords: fervor pointsToNext should all be above 0");
        WhiteDamage = Num("whiteDamage");
        YellowCritChance = Num("yellowCritChance");
        CritDamage = Num("critDamage");
        RedBonusHits = (int)Num("redBonusHits");
        RedBonusDamage = Num("redBonusDamage");
    }

    void ReadCards(JObject o)
    {
        var drawn = new List<(string card, string where)>();
        foreach (JObject c in o["cards"])
        {
            string id = (string)c["id"];
            if (id == null) continue; // a section heading
            if (Cards.ContainsKey(id)) throw new FormatException($"card {id}: listed twice");
            var values = ReadValues(c["values"]);
            var card = ReadCard(id, c, values, (int)c["cost"], c["effects"], drawn, upgraded: false);

            var up = c["upgrade"] as JObject ?? new JObject();
            var upValues = new Dictionary<string, double>(values);
            foreach (var v in ReadValues(up["values"]))
            {
                if (!values.ContainsKey(v.Key)) throw new FormatException($"card {id}: the upgrade changes \"{v.Key}\", which isn't one of its values");
                upValues[v.Key] = v.Value;
            }
            card.Upgrade = ReadCard(id, c, upValues, up["cost"] != null ? (int)up["cost"] : card.Cost, up["effects"] ?? c["effects"], drawn, upgraded: true);

            Cards[id] = card;
            CardList.Add(card);
        }
        foreach (var (card, where) in drawn)
            if (!Cards.ContainsKey(card)) throw new FormatException($"{where}: draws \"{card}\", which isn't a card");
    }

    CardDef ReadCard(string id, JObject c, Dictionary<string, double> values, int cost, JToken effects, List<(string, string)> drawn, bool upgraded)
    {
        string where = upgraded ? $"card {id} (upgraded)" : $"card {id}";
        var steps = CardEffects.Compile(effects, Context(where, values, drawn));
        var own = (c["tags"] as JArray)?.Select(t => (string)t).ToArray() ?? Array.Empty<string>();
        var tags = new HashSet<string>(own) { id };
        AttackStep first = null;
        foreach (var s in CardEffects.All(steps))
        {
            if (s is AttackStep a)
            {
                tags.Add("damage");
                first ??= a;
                if (a.Keyword != null) { tags.Add(a.Keyword); tags.Add(DamageKeywords[a.Keyword].Category); }
            }
            else if (s is not (RepeatStep or IfStep or OnLevelUpStep)) tags.Add("support");
        }
        bool elfAttack = (string)c["owner"] == "elf" && first != null;
        if (elfAttack) tags.Add("elf"); // buffs with appliesTo elf apply to elf attack cards
        return new CardDef
        {
            ElfAttack = elfAttack,
            FirstAttack = first,
            Unique = (bool?)c["unique"] ?? false,
            ToHandOnFirstRed = (bool?)c["toHandOnFirstRed"] ?? false,
            ReplaysAtRed = (int?)c["replaysAtRed"] ?? 0,
            Id = id,
            Owner = (string)c["owner"] switch
            {
                "elf" => CardView.Owner.Elf,
                "mage" => CardView.Owner.Mage,
                var x => throw new FormatException($"{where}: owner \"{x}\" is elf or mage"),
            },
            Rarity = (string)c["rarity"] switch
            {
                "common" => CardView.Rarity.Common,
                "uncommon" => CardView.Rarity.Uncommon,
                "rare" => CardView.Rarity.Rare,
                "red" => CardView.Rarity.Red,
                var x => throw new FormatException($"{where}: rarity \"{x}\" is common, uncommon, rare or red"),
            },
            Cost = cost,
            Upgraded = upgraded,
            Cast = (string)c["cast"],
            Sfx = c["sfx"] is JObject sfx ? sfx.Properties().ToDictionary(p => p.Name, p => (string)p.Value) : new Dictionary<string, string>(),
            Values = values,
            Effects = steps,
            Tags = tags,
            OwnTags = own.Append(id).ToArray(),
        };
    }

    void ReadRelics(JObject o)
    {
        foreach (JObject r in o["relics"])
        {
            string id = (string)r["id"];
            string where = $"relic {id}";
            var values = ReadValues(r["values"]);
            var buffs = new List<BuffDef>();
            int i = 0;
            foreach (JObject b in r["buffs"] ?? new JArray())
                buffs.Add(CardEffects.CompileBuff(b, Context(where, values, null), $"{where}, buff {++i}", needsLasts: false));

            var triggers = new List<Trigger>();
            i = 0;
            foreach (JObject t in r["triggers"] ?? new JArray())
            {
                string at = $"{where}, trigger {++i}";
                string when = (string)t["when"];
                if (Array.IndexOf(Trigger.Events, when) < 0) throw new FormatException($"{at}: when \"{when}\" isn't one of {string.Join(", ", Trigger.Events)}");
                var extra = when == Trigger.Hit ? new[] { "damage" } : Array.Empty<string>();
                var ctx = Context(at, values, null, extra);
                triggers.Add(new Trigger
                {
                    When = when,
                    If = t["if"] == null ? null : CardEffects.CompileFormula(t["if"], ctx, $"{at} if"),
                    Do = CardEffects.Compile(t["do"], ctx, at),
                });
            }
            Relics[id] = new RelicDef { Id = id, Price = (int)(r["price"] ?? 0), Values = values, Buffs = buffs.ToArray(), Triggers = triggers.ToArray() };
        }
    }

    void ReadDecks(JObject o)
    {
        foreach (JObject d in o["decks"])
        {
            string id = (string)d["id"];
            var list = d["list"].Select(t => (string)t).ToArray();
            foreach (var card in list)
                if (!Cards.ContainsKey(card)) throw new FormatException($"deck {id}: \"{card}\" isn't a card");
            Decks[id] = list;
            if ((bool?)d["fixed"] ?? false) FixedDecks.Add(id);
            if (d["waveOrders"] is JArray orders)
            {
                DeckWaveOrders[id] = orders.Select(w => w.Select(t => (string)t).ToArray()).ToArray();
                foreach (var card in DeckWaveOrders[id].SelectMany(w => w))
                    if (!Cards.ContainsKey(card)) throw new FormatException($"deck {id}: waveOrders lists \"{card}\", which isn't a card");
            }
            else DeckOrder.Add(id);
        }
    }

    void ReadEnemies(JObject o)
    {
        foreach (var p in ((JObject)o["enemies"]).Properties())
        {
            var e = (JObject)p.Value;
            Enemies[p.Name] = new EnemyDef
            {
                Id = p.Name,
                Boss = (bool?)e["boss"] ?? false,
                Height = (float?)e["height"] ?? throw new FormatException($"enemy {p.Name}: no height"),
            };
        }
    }

    void ReadLocations(JObject o)
    {
        foreach (JObject l in o["locations"])
        {
            string id = (string)l["id"] ?? throw new FormatException("a location has no id");
            var waves = l["waves"]?.Select((w, i) =>
            {
                string enemy = (string)w["enemy"];
                if (enemy == null || !Enemies.TryGetValue(enemy, out var e))
                    throw new FormatException($"location {id}, wave {i + 1}: enemy \"{enemy}\" isn't in Data/enemies.json");
                return new WaveDef
                {
                    Enemy = e,
                    Hp = (int?)w["hp"] ?? throw new FormatException($"location {id}, wave {i + 1}: no hp"),
                    Tokens = (int?)w["drops"]?["tokens"] ?? 0,
                    Gems = (int?)w["drops"]?["gems"] ?? 0,
                    ShopOffers = (w["shopOffers"] as JArray)?.Select(r => r.Select(t => (string)t).ToArray()).ToArray(),
                };
            }).ToArray();
            if (waves == null || waves.Length == 0) throw new FormatException($"location {id}: no waves");
            foreach (var card in waves.Where(w => w.ShopOffers != null).SelectMany(w => w.ShopOffers.SelectMany(r => r)))
                if (!Cards.ContainsKey(card)) throw new FormatException($"location {id}: shopOffers lists \"{card}\", which isn't a card");
            var loc = new LocationDef
            {
                Id = id,
                Country = (string)l["country"] ?? throw new FormatException($"location {id}: no country"),
                Tier = (int?)l["tier"] ?? throw new FormatException($"location {id}: no tier"),
                Backdrop = System.IO.Path.GetFileNameWithoutExtension((string)l["backdrop"] ?? ""),
                RelicSlots = (int?)l["relicSlots"] ?? -1,
                Requires = l["requires"]?.Select(r => (string)r).ToArray() ?? Array.Empty<string>(),
                FixedDeck = (string)l["fixedDeck"],
                Waves = waves,
            };
            if (loc.Tier < 0) throw new FormatException($"location {id}: tier {loc.Tier} (tiers start at 0)");
            Locations[id] = loc;
            LocationList.Add(loc);
        }
        foreach (var loc in LocationList)
        {
            foreach (var r in loc.Requires)
                if (!Locations.ContainsKey(r)) throw new FormatException($"location {loc.Id}: requires \"{r}\", which isn't a location");
            if (loc.FixedDeck != null && !FixedDecks.Contains(loc.FixedDeck))
                throw new FormatException($"location {loc.Id}: fixedDeck \"{loc.FixedDeck}\" isn't a fixed deck in Data/decks.json");
        }
    }

    void ReadDialogue(JObject o)
    {
        foreach (JObject d in o["dialogues"])
        {
            string id = (string)d["id"] ?? throw new FormatException("a dialogue has no id");
            string box = (string)d["box"] ?? "bottom";
            if (box != "bottom" && box != "top") throw new FormatException($"dialogue {id}: box should be \"bottom\" or \"top\"");
            var def = new DialogueDef
            {
                Id = id,
                Background = (string)d["background"],
                Dim = (float?)d["dim"] ?? (d["background"] != null || (d["lines"] as JArray)?.Any(l => l["background"] != null) == true ? 0f : 0.6f),
                BoxTop = box == "top",
                Captions = (bool?)d["captions"] ?? false,
                Bubbles = (bool?)d["bubbles"] ?? false,
                Black = (float?)d["black"] ?? 0f,
                Left = (string)d["left"],
                Right = (string)d["right"],
                Enter = (bool?)d["enter"] ?? false,
                Music = (string)d["music"],
            };
            if (d["names"] is JObject names)
                foreach (var n in names.Properties()) def.Names[n.Name] = (string)n.Value;
            if (def.Left != null && DialogueDef.Person(def.Left) == DialogueDef.Person(def.Right))
                throw new FormatException($"dialogue {id}: left and right are the same person");
            if (def.Enter && (def.Captions || def.Bubbles)) throw new FormatException($"dialogue {id}: enter is for conversations with characters standing (not captions or bubbles)");
            if (def.Bubbles && def.Captions) throw new FormatException($"dialogue {id}: bubbles and captions can't both be on");
            if (def.Black < 0f) throw new FormatException($"dialogue {id}: black should be 0 or more seconds");
            def.Lines = d["lines"]?.Select((l, i) =>
            {
                var line = new DialogueLine
                {
                    Speakers = l["speaker"] switch
                    {
                        null => Array.Empty<string>(),
                        JArray a => a.Select(x => (string)x).ToArray(),
                        var one => new[] { (string)one },
                    },
                    Voice = (string)l["voice"],
                    Text = (string)l["text"],
                    Background = (string)l["background"],
                    Pause = (float?)l["pause"] ?? 0f,
                    Transition = (float?)l["transition"] ?? 0f,
                    Style = (string)l["style"],
                };
                if (line.Style != null && (!def.Bubbles || line.Style != DialogueLine.BubbleWobble))
                    throw new FormatException($"dialogue {id}, line {i + 1}: style \"{line.Style}\" isn't one (a bubbles line can be {DialogueLine.BubbleWobble})");
                if (l["transition"] != null)
                {
                    if (i != d["lines"].Count() - 1) throw new FormatException($"dialogue {id}, line {i + 1}: only a conversation's last line has a transition");
                    if (line.Transition <= 0f) throw new FormatException($"dialogue {id}, line {i + 1}: a transition should be more than 0 seconds");
                }
                if (line.Background != null && !def.Captions)
                    throw new FormatException($"dialogue {id}, line {i + 1}: only caption lines name a background");
                if (def.Captions && line.Background == null)
                    throw new FormatException($"dialogue {id}, line {i + 1}: every caption line names its background");
                if (l["pause"] != null)
                {
                    if (!def.Captions) throw new FormatException($"dialogue {id}, line {i + 1}: only captions have pauses");
                    if (line.Text != null) throw new FormatException($"dialogue {id}, line {i + 1}: a pause has no text");
                    if (line.Pause <= 0f) throw new FormatException($"dialogue {id}, line {i + 1}: a pause should be more than 0 seconds");
                    return line;
                }
                if (line.Text == null) throw new FormatException($"dialogue {id}, line {i + 1}: no text");
                if (line.Voice != null && (line.Speakers.Length > 0 || def.Captions || def.Bubbles))
                    throw new FormatException($"dialogue {id}, line {i + 1}: a voice line has no speaker, and isn't a caption or a bubble");
                if (def.Captions && line.Speakers.Length > 0)
                    throw new FormatException($"dialogue {id}, line {i + 1}: captions have no speakers");
                if (def.Bubbles)
                {
                    if (line.Speakers.Length != 1 || line.Speakers[0] == DialogueDef.Player)
                        throw new FormatException($"dialogue {id}, line {i + 1}: a bubble needs one speaker with a standee in the fight (not the player, not narration)");
                    return line;
                }
                if (line.Speakers.Length > 2)
                    throw new FormatException($"dialogue {id}, line {i + 1}: at most two speakers at once");
                foreach (var who in line.Speakers)
                    if (who != DialogueDef.Player && DialogueDef.Person(who) != DialogueDef.Person(def.Left) && DialogueDef.Person(who) != DialogueDef.Person(def.Right))
                        throw new FormatException($"dialogue {id}, line {i + 1}: {who} isn't (an outfit of) the character standing on either side (left or right) and isn't the player");
                return line;
            }).ToArray();
            if (def.Lines == null || def.Lines.Length == 0) throw new FormatException($"dialogue {id}: no lines");
            if (def.Dim < 0f || def.Dim > 1f) throw new FormatException($"dialogue {id}: dim should be 0 to 1");
            if (!Dialogues.TryAdd(id, def)) throw new FormatException($"dialogue {id} is there twice");
        }
    }

    void ReadShop(JObject o)
    {
        int Need(string f) => o[f] != null ? (int)o[f] : throw new FormatException($"shop: missing \"{f}\"");
        Dictionary<CardView.Rarity, int> ByRarity(string f)
        {
            var map = new Dictionary<CardView.Rarity, int>();
            // No red: the shop sells a red card as a rare.
            foreach (var r in new[] { ("common", CardView.Rarity.Common), ("uncommon", CardView.Rarity.Uncommon), ("rare", CardView.Rarity.Rare) })
                map[r.Item2] = (int?)o[f]?[r.Item1] ?? throw new FormatException($"shop: {f} has no {r.Item1}");
            return map;
        }
        Shop = new ShopRules
        {
            CardOffers = Need("cardOffers"), RelicOffers = Need("relicOffers"),
            UpgradePrice = Need("upgradePrice"), RemovePrice = Need("removePrice"), RemovePriceStep = Need("removePriceStep"),
            RerollPrice = Need("rerollPrice"), MinDeck = Need("minDeck"),
            RarityOdds = ByRarity("rarityOdds"), CardPrice = ByRarity("cardPrice"),
        };
    }

    static Dictionary<string, double> ReadValues(JToken t)
    {
        var values = new Dictionary<string, double>();
        if (t is JObject o) foreach (var p in o.Properties()) values[p.Name] = (double)p.Value;
        return values;
    }
}
