// What each card does (js/cards/effects.js). Keyed by card id (Resources/Data/cards.json);
// v is the card's values (already upgraded for an upgraded card). Play(ctx, v) runs when
// the card is played; Cost(q, v, baseCost), if set, gives its current cost.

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
        static int Heat(CardContext c) => c.Get("heat");
        static bool IsElf(CardDef d) => d?.Owner == Owners.Elf;
        static bool IsMage(CardDef d) => d?.Owner == Owners.Mage;

        static CardEffect P(Action<CardContext, Dictionary<string, int>> play) => new CardEffect { Play = play };

        public static readonly Dictionary<string, CardEffect> All = new Dictionary<string, CardEffect>
        {
            ["strike"] = P((c, v) => c.Hit(v["damage"])),

            // Elf · Arrow
            ["quick_shot"] = P((c, v) => c.Hit(v["damage"])),
            ["volley"] = P((c, v) => c.Hits(v["times"], v["damage"])),
            ["barbed_arrow"] = P((c, v) => c.Hit(v["damage"], v["lodge"])),
            ["copper_arrow"] = P((c, v) => c.Hit(v["damage"], v["lodge"])),

            // Elf · Sword
            ["slash"] = P((c, v) => c.Hit(v["damage"])),
            ["flurry"] = P((c, v) => c.Hits(v["times"], v["damage"])),
            ["rising_cut"] = P((c, v) => c.Hit(v["damage"] + v["perHit"] * c.HitsThisRound)),
            ["crosscut"] = P((c, v) => c.Hits(v["times"], v["damage"])),
            ["follow_cut"] = new CardEffect
            {
                Cost = (q, v, baseCost) => IsMage(q.Prev) ? 0 : baseCost,
                Play = (c, v) => c.Hit(v["damage"]),
            },
            ["launcher"] = P((c, v) =>
            {
                c.Hit(v["damage"]);
                c.BonusHits(v["bonus"], IsMage, ModDuration.Next);
            }),
            ["sidestep"] = P((c, v) => { c.Draw(v["draw"]); c.GainAp(v["ap"]); }),

            // Mage · Lightning
            ["spark"] = P((c, v) => c.Hit(v["damage"] + v["perCharge"] * c.Get("charge"))),
            ["chain_lightning"] = P((c, v) => { c.Hit(v["damage"]); Mechanics.Arc(c, v["arc"]); }),
            ["thunderstorm"] = P((c, v) =>
            {
                int charge = c.Get("charge");
                c.Set("charge", 0);
                c.Damage(v["damage"] + v["perCharge"] * charge);
            }),
            ["conduit"] = P((c, v) => { c.Hit(v["damage"]); c.RepeatNext(IsElf); }),

            // Mage · Burning staff
            ["staff_strike"] = P((c, v) => c.Hit(v["damage"] + Heat(c))),
            ["ember_jab"] = new CardEffect
            {
                Cost = (q, v, baseCost) => q.Get("_prevHit") != 0 ? 0 : baseCost,
                Play = (c, v) => c.Hit(v["damage"] + Heat(c)),
            },
            ["whirl"] = P((c, v) => { for (int i = 0; i < v["times"]; i++) c.Hit(v["damage"] + Heat(c)); }),
            ["afterburn"] = P((c, v) =>
            {
                c.Hit(v["damage"] + Heat(c));
                if (Heat(c) >= v["threshold"]) c.GainAp(1);
            }),
            ["inferno"] = P((c, v) =>
            {
                c.Hit(v["damage"] + v["perHeat"] * Heat(c));
                c.Set("heat", 0);
            }),
            ["staff_twirl"] = P((c, v) => c.Draw(v["draw"])),
        };
    }
}
