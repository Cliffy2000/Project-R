// Keyword mechanics that need code (js/mechanics.js): counters and combat hooks.
// Decks list the mechanics they use (Resources/Data/decks.json); keyword descriptions
// are in Resources/Data/keywords.json. Lodge is built into the engine.

using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace AdvDeck.Core
{
    public sealed class Mechanic : Hooks
    {
        public CounterDef[] Counters = Array.Empty<CounterDef>();
    }

    [NoAutoStaticsCleanup] // constant table
    public static class Mechanics
    {
        // Arc: strike each lodged arrow for `per` (not a hit), then the arrows burn away.
        public static int Arc(CardContext ctx, int per)
        {
            int n = ctx.Get("lodged");
            for (int i = 0; i < n; i++) ctx.Damage(per);
            ctx.Set("lodged", 0);
            return n;
        }

        // Heat. "every": every hit this round adds 1. "unbroken": same, but a card that deals
        // no hit resets Heat to 0. Hidden helper counters: _mark (hits at the last play),
        // _prevHit (1 if the previous card hit).
        static Mechanic Heat(bool unbroken) => new Mechanic
        {
            Counters = new[] { new CounterDef { Key = "heat", Label = "Heat", Scope = "round" } },
            OnRoundStart = ctx => { ctx.Set("_mark", 0); ctx.Set("_prevHit", 0); },
            OnHit = (ctx, _) => ctx.Add("heat", 1),
            OnPlay = (ctx, _) =>
            {
                bool hit = ctx.HitsThisRound > ctx.Get("_mark");
                ctx.Set("_mark", ctx.HitsThisRound);
                ctx.Set("_prevHit", hit ? 1 : 0);
                if (!hit && unbroken) ctx.Set("heat", 0);
            },
        };

        public static readonly Dictionary<string, Mechanic> All = new Dictionary<string, Mechanic>
        {
            // Charge: every hit, from either character, adds 1. Resets each round.
            ["charge"] = new Mechanic
            {
                Counters = new[] { new CounterDef { Key = "charge", Label = "Charge", Scope = "round" } },
                OnHit = (ctx, _) => ctx.Add("charge", 1),
            },
            ["heat-every"] = Heat(false),
            ["heat-unbroken"] = Heat(true),
        };

        // Merge several mechanics' counters and hooks into a deck.
        public static void ApplyTo(DeckDef deck, string[] ids)
        {
            var counters = new List<CounterDef>();
            foreach (var id in ids)
            {
                if (!All.TryGetValue(id, out var m)) throw new Exception($"Unknown mechanic \"{id}\"");
                counters.AddRange(m.Counters);
                deck.OnHit += m.OnHit;
                deck.OnPlay += m.OnPlay;
                deck.OnRoundStart += m.OnRoundStart;
                deck.OnRoundEnd += m.OnRoundEnd;
            }
            deck.Counters = counters.ToArray();
        }
    }
}
