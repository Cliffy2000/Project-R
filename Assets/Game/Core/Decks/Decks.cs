// Deck registry (decks/index.js) and the deck definitions (decks/*.js): every deck in
// the picker, in picker order. Add one definition and one entry per deck.

using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using W = AdvDeck.Core.GameConfig.WaveDef;

namespace AdvDeck.Core
{
    [NoAutoStaticsCleanup] // constant deck data
    public static class Decks
    {
        // Baseline deck: twelve 1-damage strikes. Useful for testing the framework itself.
        public static readonly DeckDef Filler = new DeckDef
        {
            Id = "filler",
            Name = "Filler",
            Pairing = "None",
            Description = "Twelve basic strikes. A baseline for testing.",
            Cards = DeckDef.Merge(CommonCards.All),
            List = Repeat("strike", 12),
        };

        // Arrow + Lightning: the ranged burst build. Volleys lodge arrows that act as
        // lightning rods; one arcing bolt strikes every lodged arrow at once.
        public static readonly DeckDef ArrowLightning = new DeckDef
        {
            Id = "arrow-lightning",
            Name = "Arrow + Lightning",
            Pairing = "Arrow + Lightning",
            Description = "Load the enemy with arrows, then one bolt arcs through every one of them.",
            Cards = DeckDef.Merge(CommonCards.All, LightningCards.All),
            List = new[]
            {
                "volley", "barbed_arrow", "barbed_arrow", "copper_arrow", "copper_arrow",
                "quick_shot", "quick_shot", "quick_shot",
                "spark", "spark", "spark", "chain_lightning", "chain_lightning", "thunderstorm", "conduit",
            },
            Counters = new[] { LightningCards.ChargeCounter },
            Waves = new[]
            {
                new W { Name = "Minion", Hp = 10, Reward = 3, Boss = false },
                new W { Name = "Minion", Hp = 15, Reward = 3, Boss = false },
                new W { Name = "Boss", Hp = 30, Reward = 6, Boss = true },
            },
            OnHit = LightningCards.ChargeOnHit,
        };

        // Sword + Lightning: the steady build. Every sword hit builds Charge, and a
        // lightning finisher cashes it in every round.
        public static readonly DeckDef SwordLightning = new DeckDef
        {
            Id = "sword-lightning",
            Name = "Sword + Lightning",
            Pairing = "Sword + Lightning",
            Description = "Every sword hit builds Charge, and a lightning finisher lands every round.",
            Cards = DeckDef.Merge(CommonCards.All, LightningCards.All),
            List = new[]
            {
                "slash", "flurry", "flurry", "flurry", "rising_cut", "rising_cut", "crosscut", "crosscut",
                "spark", "spark", "spark", "chain_lightning", "chain_lightning", "thunderstorm", "conduit",
            },
            Counters = new[] { LightningCards.ChargeCounter },
            Waves = new[]
            {
                new W { Name = "Minion", Hp = 10, Reward = 3, Boss = false },
                new W { Name = "Minion", Hp = 15, Reward = 3, Boss = false },
                new W { Name = "Boss", Hp = 30, Reward = 6, Boss = true },
            },
            OnHit = LightningCards.ChargeOnHit,
        };

        // Sword + Burning staff: the elf's light sword and the mage's flaming staff trade
        // blows in one combo string. Two variants with the same cards for A/B testing;
        // they differ only in the Heat rule (StaffCards.ApplyHeatRules).
        public static readonly string[] SwordStaffList =
        {
            // Elf (7)
            "slash", "slash", "flurry", "follow_cut", "follow_cut", "launcher", "sidestep",
            // Mage (8)
            "staff_strike", "staff_strike", "ember_jab", "ember_jab", "whirl", "afterburn",
            "inferno", "staff_twirl",
        };

        static DeckDef SwordStaffBase() => new DeckDef
        {
            Pairing = "Sword + Burning staff",
            Cards = DeckDef.Merge(CommonCards.All, StaffCards.All),
            List = SwordStaffList,
            Waves = new[]
            {
                new W { Name = "Minion", Hp = 10, Reward = 3, Boss = false },
                new W { Name = "Minion", Hp = 15, Reward = 3, Boss = false },
                new W { Name = "Boss", Hp = 30, Reward = 6, Boss = true },
            },
        };

        public static readonly DeckDef SwordStaffEvery = StaffCards.ApplyHeatRules(With(SwordStaffBase(),
            "sword-staff-every", "Sword + Staff: Every Hit",
            "Every hit this round adds 1 Heat, whatever you play in between."), "every");

        public static readonly DeckDef SwordStaffUnbroken = StaffCards.ApplyHeatRules(With(SwordStaffBase(),
            "sword-staff-unbroken", "Sword + Staff: Unbroken String",
            "Every hit adds 1 Heat, but any card that deals no hit drops Heat to 0."), "unbroken");

        public static readonly List<DeckDef> All = new List<DeckDef>
        {
            Filler,
            ArrowLightning,
            SwordLightning,
            SwordStaffEvery,
            SwordStaffUnbroken,
        };

        public static DeckDef Find(string id)
        {
            if (id != null) foreach (var d in All) if (d.Id == id) return d;
            return All[0];
        }

        static DeckDef With(DeckDef d, string id, string name, string description)
        {
            d.Id = id; d.Name = name; d.Description = description;
            return d;
        }

        static string[] Repeat(string id, int n)
        {
            var a = new string[n];
            for (int i = 0; i < n; i++) a[i] = id;
            return a;
        }
    }
}
