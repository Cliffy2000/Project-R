// Relics (js/relics.js): passives bought in a location's shops, lost when it ends.
// Each may change the run's rules and/or hook into combat:
// OnHit(ctx, hit), OnPlay(ctx, def), OnRoundStart(ctx), OnRoundEnd(ctx).
// Hooks must not call ctx.Attack.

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
                Id = "whetstone", Name = "Whetstone", Price = 5,
                Text = "Your first hit each turn deals +8.",
                OnRoundStart = c => c.BonusHits(8, null, ModDuration.Round, once: true),
            },
            new RelicDef
            {
                Id = "second_wind", Name = "Second Wind", Price = 6,
                Text = "Gain 1 extra action on the first turn of each wave.",
                OnRoundStart = c => { if (c.Round == 1) c.GainAp(1); },
            },
            new RelicDef
            {
                Id = "field_pack", Name = "Field Pack", Price = 5,
                Text = "+1 discard each wave.",
                Rules = r => r.DiscardsPerWave += 1,
            },
            new RelicDef
            {
                Id = "static_charm", Name = "Static Charm", Price = 5,
                Text = "Start each turn with 2 Combo.",
                OnRoundStart = c => c.GainCombo(2),
            },
            new RelicDef
            {
                Id = "rhythm_charm", Name = "Rhythm Charm", Price = 5,
                Text = "Every 5th hit in a turn deals +12.",
                OnHit = (c, _) => { if (c.HitsThisRound % 5 == 4) c.BonusHits(12, null, ModDuration.Round, once: true); },
            },
            new RelicDef
            {
                Id = "fletchers_kit", Name = "Fletcher's Kit", Price = 4,
                Text = "Arrow hits deal +2.",
                OnRoundStart = c => c.BonusHits(2, Tagged("arrow"), ModDuration.Round),
            },
            new RelicDef
            {
                Id = "copper_coil", Name = "Copper Coil", Price = 4,
                Text = "Lightning hits deal +2.",
                OnRoundStart = c => c.BonusHits(2, Tagged("lightning"), ModDuration.Round),
            },
        };

        public static RelicDef Get(string id) => All.Find(r => r.Id == id);
    }
}
