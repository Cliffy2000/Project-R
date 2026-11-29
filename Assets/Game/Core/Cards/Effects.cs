// What each card does (js/cards/effects.js). Keyed by card id (Resources/Data/cards.json);
// v is the card's values (already upgraded for an upgraded card). Play(ctx, v) runs when
// the card is played; Cost(q, v, baseCost), if set, gives its current cost.
//
// ctx.Attack(times, damage): damage is a number or (combo, color) => number, read before
// each hit adds its own Combo. Attacks get the pending "next Attack" extra hits.

using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace AdvDeck.Core
{
    public sealed class CardEffect
    {
        public Func<CostQuery, Dictionary<string, int>, int, int> Cost;
        public Action<CardContext, Dictionary<string, int>> Play;
    }

    [NoAutoStaticsCleanup] // constant table
    public static class Effects
    {
        static CardEffect P(Action<CardContext, Dictionary<string, int>> play) => new CardEffect { Play = play };

        public static readonly Dictionary<string, CardEffect> All = new Dictionary<string, CardEffect>
        {
            // Mage · Lightning
            ["spark"] = P((c, v) => { c.Attack(2, v["d"]); c.Draw(1); }),
            ["chain_lightning"] = P((c, v) =>
            {
                int bonus = Math.Min(v["max"], v["per"] * Math.Max(0, c.Owned("chain_lightning") - 1));
                c.Attack(3, v["d"] + bonus);
            }),
            ["thunderbolt"] = P((c, v) => c.Attack(1, (combo, col) => v["d"] + combo / v["per"])),
            ["thunderclap"] = P((c, v) => c.Attack(1, (combo, col) => v["d"] + (col == ComboColors.Arrow ? v["m"] * combo : 0))),
            ["discharge"] = P((c, v) => { c.Attack(1, (combo, col) => v["m"] * combo); c.SetCombo(0); }),
            ["storm_call"] = P((c, v) => c.Attack(6, v["d"])),
            ["conductor"] = P((c, v) => c.Turn.LightningCombo += v["n"]),
            ["heavens_wrath"] = P((c, v) => c.Attack(1, (combo, col) => v["d"] + v["m"] * combo)),

            // Elf · Arrow
            ["longshot"] = P((c, v) => c.Attack(1, v["d"])),
            ["twin_shot"] = P((c, v) => c.Attack(2, v["d"])),
            ["steady_aim"] = P((c, v) => c.Attack(1, (combo, col) => v["d"] + combo)),
            ["quick_shot"] = P((c, v) => { c.Attack(1, v["d"]); c.Draw(1); }),
            ["piercing_arrow"] = P((c, v) => c.Attack(2, v["d"])),
            ["volley"] = P((c, v) => c.Attack(5, v["d"])),
            ["heavy_shot"] = P((c, v) => c.Attack(1, v["d"])),
            ["arrowstorm"] = P((c, v) =>
            {
                int repeats = 1 + c.Combo / v["per"];
                for (int i = 0; i < repeats; i++) c.Attack(3, v["d"]);
            }),

            // Elf · Rune
            ["gather_rune"] = P((c, v) => { c.GainCombo(v["n"]); c.DrawCard("chain_lightning"); }),
            ["insight_rune"] = P((c, v) => { c.GainCombo(v["n"]); c.Draw(1); }),
            ["rune_of_many"] = P((c, v) => { c.GainCombo(v["n"]); c.BuffNextAttack(hitsPer: v["per"]); }),
            ["tally_rune"] = P((c, v) => c.GainCombo(v["n"] * c.HitsThisRound)),
            ["rune_of_echo"] = P((c, v) => { c.GainCombo(v["n"]); c.BuffNextAttack(replayPer: v["per"]); }),

            // Mage · Wind
            ["tailwind"] = P((c, v) => c.Turn.ArrowBonus += v["n"]),
            ["updraft"] = P((c, v) => c.BuffNextAttack(hits: 1)),
        };
    }
}
