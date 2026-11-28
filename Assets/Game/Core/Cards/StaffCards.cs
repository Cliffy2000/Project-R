// Burning Staff (mage, close-combat combo) cards, plus the elf sword cards built to chain
// with them (cards/staff.js).
//
// HEAT: every hit this round adds 1 Heat (round-scoped). Staff hits deal base + Heat, and
// Inferno vents all Heat in one big hit. Heat is tracked by deck hooks, so any deck that
// includes staff cards applies one of the heat rule sets (ApplyHeatRules) to its definition.
// The sword cards here key off "mage card" and need no deck hooks at all.

using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace AdvDeck.Core
{
    [NoAutoStaticsCleanup] // constant card data
    public static class StaffCards
    {
        static int Heat(CardContext ctx) => ctx.Get("heat");
        static bool IsMage(CardDef def) => def?.Owner == Owners.Mage;

        // mode "every":    every hit this round adds 1 Heat.
        // mode "unbroken": same, but a played card that deals no hit resets Heat to 0.
        // Hidden counters (not declared, so not shown): "_mark" = hits seen at the last play,
        // "_prevHit" = 1 if the previous card played this round dealt a hit.
        public static DeckDef ApplyHeatRules(DeckDef deck, string mode)
        {
            deck.Counters = new[] { new CounterDef { Key = "heat", Label = "Heat", Scope = "round" } };
            deck.OnRoundStart = ctx =>
            {
                ctx.Set("_mark", 0);
                ctx.Set("_prevHit", 0);
            };
            deck.OnHit = (ctx, hit) => ctx.Add("heat", 1);
            deck.OnPlay = (ctx, def) =>
            {
                bool hit = ctx.HitsThisRound > ctx.Get("_mark");
                ctx.Set("_mark", ctx.HitsThisRound);
                ctx.Set("_prevHit", hit ? 1 : 0);
                if (!hit && mode == "unbroken") ctx.Set("heat", 0);
            };
            return deck;
        }

        public static readonly Dictionary<string, CardDef> All = new Dictionary<string, CardDef>
        {
            // Mage: burning staff
            ["staff_strike"] = new CardDef
            {
                Id = "staff_strike", Name = "Staff Strike", Owner = Owners.Mage, Tags = new[] { "staff" }, Cost = 1,
                Text = "Deal 3 + Heat.",
                Play = ctx => ctx.Hit(3 + Heat(ctx)),
            },
            ["ember_jab"] = new CardDef
            {
                Id = "ember_jab", Name = "Ember Jab", Owner = Owners.Mage, Tags = new[] { "staff" }, Cost = 1,
                Text = "Deal 1 + Heat. Costs 0 after a hit.",
                CostFn = q => q.Get("_prevHit") != 0 ? 0 : 1,
                Play = ctx => ctx.Hit(1 + Heat(ctx)),
            },
            ["whirl"] = new CardDef
            {
                Id = "whirl", Name = "Whirling Staff", Owner = Owners.Mage, Tags = new[] { "staff" }, Cost = 1,
                Text = "Deal 1 + Heat twice.",
                Play = ctx => { ctx.Hit(1 + Heat(ctx)); ctx.Hit(1 + Heat(ctx)); },
            },
            ["afterburn"] = new CardDef
            {
                Id = "afterburn", Name = "Afterburn", Owner = Owners.Mage, Tags = new[] { "staff" }, Cost = 1,
                Text = "Deal 2 + Heat. Then if Heat is 5+, gain 1 AP.",
                Play = ctx =>
                {
                    ctx.Hit(2 + Heat(ctx));
                    if (Heat(ctx) >= 5) ctx.GainAp(1);
                },
            },
            ["inferno"] = new CardDef
            {
                Id = "inferno", Name = "Inferno Smash", Owner = Owners.Mage, Tags = new[] { "staff" }, Cost = 1,
                Text = "Deal 4 + 2 per Heat. Vent all Heat.",
                Play = ctx =>
                {
                    ctx.Hit(4 + 2 * Heat(ctx));
                    ctx.Set("heat", 0);
                },
            },
            ["staff_twirl"] = new CardDef
            {
                Id = "staff_twirl", Name = "Staff Twirl", Owner = Owners.Mage, Tags = new[] { "staff" }, Cost = 0,
                Text = "Draw 2.",
                Play = ctx => ctx.Draw(2),
            },

            // Elf: sword cards that chain with mage cards
            ["follow_cut"] = new CardDef
            {
                Id = "follow_cut", Name = "Follow Cut", Owner = Owners.Elf, Tags = new[] { "sword" }, Cost = 1,
                Text = "Deal 3. Costs 0 after a mage card.",
                CostFn = q => IsMage(q.Prev) ? 0 : 1,
                Play = ctx => ctx.Hit(3),
            },
            ["launcher"] = new CardDef
            {
                Id = "launcher", Name = "Launcher", Owner = Owners.Elf, Tags = new[] { "sword" }, Cost = 1,
                Text = "Deal 4. Your next mage hit deals +4.",
                Play = ctx =>
                {
                    ctx.Hit(4);
                    ctx.BonusHits(4, IsMage, ModDuration.Next);
                },
            },
            ["sidestep"] = new CardDef
            {
                Id = "sidestep", Name = "Sidestep", Owner = Owners.Elf, Tags = new[] { "sword" }, Cost = 0,
                Text = "Draw 1. Gain 1 AP.",
                Play = ctx => { ctx.Draw(1); ctx.GainAp(1); },
            },
        };
    }
}
