// Relics (js/relics.js): passives bought in a location's shops, lost when it ends.
// Each may change the run's rules and/or hook into combat:
// OnHit(ctx, hit), OnPlay(ctx, def), OnRoundStart(ctx), OnRoundEnd(ctx).
// Hooks must not call ctx.Attack. Names and text (English and Chinese) come from
// Resources/Data/relics.json.

using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace AdvDeck.Core
{
    public sealed class RelicDef : Hooks
    {
        public string Id;
        string _name, _nameZh;
        public string Name { get => Lang.Pick(_name, _nameZh); set => _name = value; }
        public string NameZh { get => _nameZh; set => _nameZh = value; }
        string _text, _textZh;
        public string Text { get => Lang.Pick(_text, _textZh); set => _text = value; }
        public string TextZh { get => _textZh; set => _textZh = value; }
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
                Id = "whetstone", Price = 5,
                OnRoundStart = c => c.BonusHits(8, null, ModDuration.Round, once: true),
            },
            new RelicDef
            {
                Id = "second_wind", Price = 6,
                OnRoundStart = c => { if (c.Round == 1) c.GainAp(1); },
            },
            new RelicDef
            {
                Id = "field_pack", Price = 5,
                Rules = r => r.DiscardsPerWave += 1,
            },
            new RelicDef
            {
                Id = "static_charm", Price = 5,
                OnRoundStart = c => c.GainCombo(2),
            },
            new RelicDef
            {
                Id = "rhythm_charm", Price = 5,
                OnHit = (c, _) => { if (c.HitsThisRound % 5 == 4) c.BonusHits(12, null, ModDuration.Round, once: true); },
            },
            new RelicDef
            {
                Id = "fletchers_kit", Price = 4,
                OnRoundStart = c => c.BonusHits(2, Tagged("arrow"), ModDuration.Round),
            },
            new RelicDef
            {
                Id = "copper_coil", Price = 4,
                OnRoundStart = c => c.BonusHits(2, Tagged("lightning"), ModDuration.Round),
            },
        };

        public static RelicDef Get(string id) => All.Find(r => r.Id == id);

        // Names and text from data (English and Chinese), read once.
        static Relics()
        {
            foreach (var o in MiniJson.A(MiniJson.Get(GameData.Relics, "relics")))
            {
                var d = MiniJson.O(o);
                var r = All.Find(x => x.Id == MiniJson.S(d, "id"));
                if (r == null) continue;
                r.Name = MiniJson.S(d, "name"); r.NameZh = Lang.ZhOf(d, "name");
                r.Text = MiniJson.S(d, "text"); r.TextZh = Lang.ZhOf(d, "text");
            }
        }
    }
}
