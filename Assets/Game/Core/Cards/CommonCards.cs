// Shared cards any deck can include (cards/common.js). The elf's basic arrow and sword
// cards live here so every pairing uses the same ones. Deck-specific cards belong in
// the deck's own file.

using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace AdvDeck.Core
{
    [NoAutoStaticsCleanup] // constant card data
    public static class CommonCards
    {
        public static readonly Dictionary<string, CardDef> All = new Dictionary<string, CardDef>
        {
            ["strike"] = new CardDef
            {
                Id = "strike", Name = "Strike", Owner = Owners.Neutral, Cost = 1,
                Text = "Deal 1 damage.",
                Play = ctx => ctx.Hit(1),
            },

            // Elf: arrow
            ["quick_shot"] = new CardDef
            {
                Id = "quick_shot", Name = "Quick Shot", Owner = Owners.Elf, Tags = new[] { "arrow" }, Cost = 1,
                Text = "Deal 5.",
                Play = ctx => ctx.Hit(5),
            },
            ["volley"] = new CardDef
            {
                Id = "volley", Name = "Volley", Owner = Owners.Elf, Tags = new[] { "arrow" }, Cost = 1,
                Text = "Deal 2 four times.",
                Play = ctx => ctx.Hits(4, 2),
            },
            ["barbed_arrow"] = new CardDef
            {
                Id = "barbed_arrow", Name = "Barbed Arrow", Owner = Owners.Elf, Tags = new[] { "arrow" }, Cost = 1,
                Text = "Deal 4. Lodges 2 arrows.",
                Play = ctx => ctx.Hit(4, lodge: 2),
            },

            // Elf: sword
            ["slash"] = new CardDef
            {
                Id = "slash", Name = "Slash", Owner = Owners.Elf, Tags = new[] { "sword" }, Cost = 1,
                Text = "Deal 6.",
                Play = ctx => ctx.Hit(6),
            },
            ["flurry"] = new CardDef
            {
                Id = "flurry", Name = "Flurry", Owner = Owners.Elf, Tags = new[] { "sword" }, Cost = 1,
                Text = "Deal 2 three times.",
                Play = ctx => ctx.Hits(3, 2),
            },
        };
    }
}
