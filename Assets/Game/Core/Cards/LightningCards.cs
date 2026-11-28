// Lightning mage cards, shared by every pairing that brings the Lightning mage, plus the
// extra elf cards the Lightning decks use (cards/lightning.js).
//
// CHARGE (round-scoped): every hit, from either character, adds 1 Charge. Small bolts
// read Charge without spending it; Thunderstorm spends it all. Bolt and arc damage is
// not a hit, so it never feeds Charge back (no loops).
//
// LIGHTNING RODS: arrows lodged in the enemy (built-in "lodged", wave-scoped, cap 8)
// are rods. An arcing card strikes every lodged arrow once for non-hit damage, and the
// arrows burn away.

using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace AdvDeck.Core
{
    [NoAutoStaticsCleanup] // constant card data
    public static class LightningCards
    {
        // Any deck that includes lightning cards adds these two: the Charge counter and
        // the OnHit hook that builds it (works with arrow, sword or staff hits alike).
        public static CounterDef ChargeCounter => new CounterDef { Key = "charge", Label = "Charge", Scope = "round" };
        public static void ChargeOnHit(CardContext ctx, HitInfo hit) => ctx.Add("charge", 1);

        // Strike each lodged arrow for `per` (not a hit), then the arrows burn away.
        static int Arc(CardContext ctx, int per)
        {
            int n = ctx.Get("lodged");
            for (int i = 0; i < n; i++) ctx.Damage(per);
            ctx.Set("lodged", 0);
            return n;
        }

        static bool IsElf(CardDef def) => def?.Owner == Owners.Elf;

        public static readonly Dictionary<string, CardDef> All = new Dictionary<string, CardDef>
        {
            // Mage: lightning
            ["spark"] = new CardDef
            {
                Id = "spark", Name = "Spark", Owner = Owners.Mage, Tags = new[] { "lightning" }, Cost = 1,
                Text = "Deal 2, +2 per Charge.",
                Play = ctx => ctx.Hit(2 + 2 * ctx.Get("charge")),
            },
            ["chain_lightning"] = new CardDef
            {
                Id = "chain_lightning", Name = "Chain Lightning", Owner = Owners.Mage, Tags = new[] { "lightning" }, Cost = 1,
                Text = "Deal 4. Arc 3 to each lodged arrow; they burn away.",
                Play = ctx => { ctx.Hit(4); Arc(ctx, 3); },
            },
            ["thunderstorm"] = new CardDef
            {
                Id = "thunderstorm", Name = "Thunderstorm", Owner = Owners.Mage, Tags = new[] { "lightning" }, Cost = 2,
                Text = "Spend all Charge. Deal 4, +3 per Charge spent.",
                Play = ctx =>
                {
                    int c = ctx.Get("charge");
                    ctx.Set("charge", 0);
                    ctx.Damage(4 + 3 * c);
                },
            },
            ["conduit"] = new CardDef
            {
                Id = "conduit", Name = "Conduit", Owner = Owners.Mage, Tags = new[] { "lightning" }, Cost = 1,
                Text = "Deal 2. Your next elf card resolves twice.",
                Play = ctx => { ctx.Hit(2); ctx.RepeatNext(IsElf); },
            },

            // Elf: arrow
            ["copper_arrow"] = new CardDef
            {
                Id = "copper_arrow", Name = "Copper Arrow", Owner = Owners.Elf, Tags = new[] { "arrow" }, Cost = 1,
                Text = "Deal 2. Lodges 3 arrows.",
                Play = ctx => ctx.Hit(2, lodge: 3),
            },

            // Elf: sword
            ["rising_cut"] = new CardDef
            {
                Id = "rising_cut", Name = "Rising Cut", Owner = Owners.Elf, Tags = new[] { "sword" }, Cost = 1,
                Text = "Deal 3, +1 per hit this round.",
                Play = ctx => ctx.Hit(3 + ctx.HitsThisRound),
            },
            ["crosscut"] = new CardDef
            {
                Id = "crosscut", Name = "Crosscut", Owner = Owners.Elf, Tags = new[] { "sword" }, Cost = 1,
                Text = "Deal 3 twice.",
                Play = ctx => ctx.Hits(2, 3),
            },
        };
    }
}
