// Relics (js/relics.js): passives bought in a location's shops, lost when it ends.
// Each may change the run's rules and/or hook into combat like a deck does.

using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace AdvDeck.Core
{
    public sealed class RelicDef : Hooks
    {
        public string Id, Name, Text;
        public int Price;
        public Action<RuleSet> Rules;
    }

    [NoAutoStaticsCleanup] // constant table
    public static class Relics
    {
        static Func<CardDef, bool> Tagged(string tag) => d => d != null && d.HasTag(tag);

        public static readonly List<RelicDef> All = new List<RelicDef>
        {
            new RelicDef
            {
                Id = "deep_quiver", Name = "Deep Quiver", Price = 5,
                Text = "Up to 12 arrows can lodge in an enemy, instead of 8.",
                Rules = r => r.LodgeCap = 12,
            },
            new RelicDef
            {
                Id = "whetstone", Name = "Whetstone", Price = 5,
                Text = "Your first hit each round deals +4.",
                OnRoundStart = c => c.BonusHits(4, null, ModDuration.Round, once: true),
            },
            new RelicDef
            {
                Id = "second_wind", Name = "Second Wind", Price = 6,
                Text = "Gain 1 extra action in the first round of each wave.",
                OnRoundStart = c => { if (c.Round == 1) c.GainAp(1); },
            },
            new RelicDef
            {
                Id = "field_pack", Name = "Field Pack", Price = 6,
                Text = "Draw 1 extra card at the start of each round.",
                OnRoundStart = c => c.Draw(1),
            },
            new RelicDef
            {
                Id = "banked_embers", Name = "Banked Embers", Price = 5,
                Text = "Half your Heat (rounded down) carries into the next round.",
                OnRoundEnd = c => c.Set("_bankedHeat", c.Get("heat") / 2),
                OnRoundStart = c =>
                {
                    if (c.Get("_bankedHeat") > 0) c.Add("heat", c.Get("_bankedHeat"));
                    c.Set("_bankedHeat", 0);
                },
            },
            new RelicDef
            {
                Id = "storm_fletching", Name = "Storm Fletching", Price = 5,
                Text = "Arrow hits build 1 extra Charge.",
                OnHit = (c, h) => { if (Tagged("arrow")(h.Def)) c.Add("charge", 1); },
            },
            new RelicDef
            {
                Id = "rhythm_charm", Name = "Rhythm Charm", Price = 5,
                Text = "Every 5th hit in a round deals +6.",
                OnHit = (c, _) => { if (c.HitsThisRound % 5 == 4) c.BonusHits(6, null, ModDuration.Round, once: true); },
            },
            new RelicDef
            {
                Id = "sharpened_edge", Name = "Sharpened Edge", Price = 4,
                Text = "Sword hits deal +1.",
                OnRoundStart = c => c.BonusHits(1, Tagged("sword"), ModDuration.Round),
            },
            new RelicDef
            {
                Id = "fletchers_kit", Name = "Fletcher's Kit", Price = 4,
                Text = "Arrow hits deal +1.",
                OnRoundStart = c => c.BonusHits(1, Tagged("arrow"), ModDuration.Round),
            },
        };

        public static RelicDef Get(string id) => All.Find(r => r.Id == id);
    }
}
