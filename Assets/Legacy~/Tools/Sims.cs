// Engine check, a C# port of the prototype's tools/sim.mjs: plays waves with the real
// engine and reports the best turn per wave. Each turn tries every play order on copies
// of the state (so draws are known: an upper bound on play) and keeps the most damaging.
// Enemy HP is set very high so all turns are played. No discards are used.
// Editor-only; run through the Unity CLI, e.g.
//   unity command script eval --code 'return AdvDeck.Tools.Sims.BestTurns(150);'

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using AdvDeck.Core;
using Unity.Scripting.LifecycleManagement;

namespace AdvDeck.Tools
{
    [NoAutoStaticsCleanup] // no state
    public static class Sims
    {
        // Best damage this turn from `state`, trying every order of playable cards.
        static (int Dmg, List<int> Seq) BestTurn(GameState state)
        {
            int start = state.Score;
            int bestDmg = 0;
            var bestSeq = new List<int>();
            var seq = new List<int>();
            void Rec(GameState s)
            {
                int dmg = s.Score - start;
                if (dmg > bestDmg) { bestDmg = dmg; bestSeq = new List<int>(seq); }
                var tried = new HashSet<string>();
                foreach (var c in s.Hand.ToList())
                {
                    string key = c.Id + (c.Upgraded ? "+" : "");
                    if (tried.Contains(key) || !GameEngine.CanPlay(s, c)) continue;
                    tried.Add(key);
                    var s2 = s.Clone();
                    GameEngine.PlayCard(s2, c.Uid);
                    seq.Add(c.Uid);
                    Rec(s2);
                    seq.RemoveAt(seq.Count - 1);
                }
            }
            Rec(state);
            return (bestDmg, bestSeq);
        }

        public static string BestTurns(int waves = 150, int seed = 1)
        {
            var rng = new Random(seed);
            var sb = new StringBuilder();
            foreach (var deck in Decks.All)
            {
                var bests = new List<int>();
                for (int n = 0; n < waves; n++)
                {
                    var state = GameEngine.CreateGame(deck.Id, rng.Next());
                    state.CurrentEnemy.Hp = state.CurrentEnemy.MaxHp = 1_000_000_000;
                    int best = 0;
                    for (int t = 0; t < state.Rules.RoundsPerWave; t++)
                    {
                        var b = BestTurn(state);
                        int before = state.Score;
                        foreach (int uid in b.Seq) GameEngine.PlayCard(state, uid);
                        best = Math.Max(best, state.Score - before);
                        GameEngine.EndRound(state);
                    }
                    bests.Add(best);
                }
                bests.Sort();
                int Q(double f) => bests[(int)Math.Floor(bests.Count * f)];
                sb.AppendLine($"{deck.Name,-18} best turn per wave: mean {Math.Round(bests.Average())}  p10 {Q(0.1)}  median {Q(0.5)}  p90 {Q(0.9)}");
            }
            return sb.ToString();
        }
    }
}
