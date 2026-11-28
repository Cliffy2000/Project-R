// Headless balance sims, C# ports of the prototype's tools/sim.mjs, sim-lightning.mjs and
// sim-staff.mjs. Same policies, same report lines, so numbers can be compared with the web
// version. Editor-only; run through the Unity CLI, e.g.
//   unity command script eval --code 'return AdvDeck.Tools.Sims.Basic("filler", 2000);'

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using AdvDeck.Core;
using Unity.Scripting.LifecycleManagement;

namespace AdvDeck.Tools
{
    [NoAutoStaticsCleanup] // constant lists only
    public static class Sims
    {
        static double Avg(IEnumerable<double> a) { var l = a.ToList(); return l.Count == 0 ? 0 : l.Average(); }
        static double Pct(IEnumerable<int> a, double p) { var s = a.OrderBy(x => x).ToList(); return s[(int)Math.Floor((s.Count - 1) * p)]; }
        static string F1(double x) => x.ToString("0.0");
        static string F2(double x) => x.ToString("0.00");

        // ---------- sim.mjs: random affordable cards in random order ----------

        public static string Basic(string deckId, int trials = 500, int seed = 1)
        {
            var rng = new Random(seed);
            int wins = 0;
            var roundDamage = new List<int>();
            var wavesCleared = new List<int>();
            for (int n = 0; n < trials; n++)
            {
                var state = GameEngine.CreateGame(deckId, rng.Next());
                int cleared = 0;
                for (int guard = 0; guard < 100; guard++)
                {
                    if (state.Phase == Phase.Between) { cleared++; GameEngine.NextWave(state); continue; }
                    if (state.Phase != Phase.Combat) break;
                    int before = state.CurrentEnemy.Hp;
                    while (true)
                    {
                        var playable = state.Hand.Where(c => GameEngine.CanPlay(state, c)).ToList();
                        if (playable.Count == 0 || state.Phase != Phase.Combat) break;
                        GameEngine.PlayCard(state, playable[rng.Next(playable.Count)].Uid);
                    }
                    roundDamage.Add(before - state.CurrentEnemy.Hp);
                    if (state.Phase == Phase.Combat) GameEngine.EndRound(state);
                }
                if ((state.Phase == Phase.Won || state.Phase == Phase.Cleared)) { wins++; cleared++; }
                wavesCleared.Add(cleared);
            }
            var sb = new StringBuilder();
            sb.AppendLine($"deck: {deckId}, trials: {trials}");
            sb.AppendLine($"win rate: {F1(100.0 * wins / trials)}%, avg waves cleared: {F2(Avg(wavesCleared.Select(x => (double)x)))}");
            sb.AppendLine($"damage per round (capped by enemy HP): avg {F1(Avg(roundDamage.Select(x => (double)x)))}, p10 {Pct(roundDamage, 0.1)}, median {Pct(roundDamage, 0.5)}, p90 {Pct(roundDamage, 0.9)}");
            return sb.ToString();
        }

        // ---------- sim-lightning.mjs: best play order of the whole hand each round ----------

        const int BankValue = 2; // worth of one lodged arrow carried into a later round

        static double LightningScore(GameState s, int startHp)
        {
            if (s.Phase != Phase.Combat) return 1e6 + s.Ap; // killed: best, prefer cheaper kills
            int lodged = s.Counters.TryGetValue("lodged", out var v) ? v : 0;
            int banked = s.Round < GameConfig.Rules.RoundsPerWave ? lodged * BankValue : 0;
            return startHp - s.CurrentEnemy.Hp + banked;
        }

        static (double value, List<int> seq) Best(GameState s, int startHp)
        {
            var top = (value: LightningScore(s, startHp), seq: new List<int>());
            if (s.Phase != Phase.Combat) return top;
            var seen = new HashSet<string>();
            foreach (var c in s.Hand)
            {
                if (seen.Contains(c.Id) || !GameEngine.CanPlay(s, c)) continue;
                seen.Add(c.Id);
                var next = s.Clone();
                GameEngine.PlayCard(next, c.Uid);
                var r = Best(next, startHp);
                if (r.value > top.value)
                {
                    var seq = new List<int> { c.Uid };
                    seq.AddRange(r.seq);
                    top = (r.value, seq);
                }
            }
            return top;
        }

        static int PlayRoundBest(GameState state)
        {
            int startHp = state.CurrentEnemy.Hp;
            foreach (int uid in Best(state, startHp).seq) GameEngine.PlayCard(state, uid);
            return startHp - state.CurrentEnemy.Hp;
        }

        static string Fmt(List<int> a) => $"avg {F1(Avg(a.Select(x => (double)x)))}, p10 {Pct(a, 0.1)}, p90 {Pct(a, 0.9)}";

        public static string Lightning(string deckId, int trials = 2000, int seed = 1)
        {
            var rng = new Random(seed);
            int wins = 0;
            var roundDmg = new List<int>();
            var roundsToKill = new Dictionary<int, List<int>>();
            var oneRoundKills = new Dictionary<int, int>();
            var kills = new Dictionary<int, int>();
            for (int n = 0; n < trials; n++)
            {
                var state = GameEngine.CreateGame(deckId, rng.Next());
                for (int guard = 0; guard < 100; guard++)
                {
                    if (state.Phase == Phase.Between) { GameEngine.NextWave(state); continue; }
                    if (state.Phase != Phase.Combat) break;
                    int w = state.WaveIndex;
                    roundDmg.Add(PlayRoundBest(state));
                    if (state.Phase != Phase.Combat)
                    {
                        kills[w] = kills.TryGetValue(w, out var k) ? k + 1 : 1;
                        if (!roundsToKill.ContainsKey(w)) roundsToKill[w] = new List<int>();
                        roundsToKill[w].Add(state.Round);
                        if (state.Round == 1) oneRoundKills[w] = oneRoundKills.TryGetValue(w, out var o) ? o + 1 : 1;
                    }
                    else GameEngine.EndRound(state);
                }
                if ((state.Phase == Phase.Won || state.Phase == Phase.Cleared)) wins++;
            }

            // Uncapped potential: fight a dummy for 3 rounds, record damage by round.
            var byRound = new[] { new List<int>(), new List<int>(), new List<int>() };
            for (int n = 0; n < trials; n++)
            {
                var state = GameEngine.CreateGame(deckId, rng.Next());
                var e = state.CurrentEnemy;
                e.Hp = e.MaxHp = 1_000_000_000;
                for (int r = 0; r < 3; r++)
                {
                    byRound[r].Add(PlayRoundBest(state));
                    if (r < 2) GameEngine.EndRound(state);
                }
            }
            var all = byRound.SelectMany(x => x).ToList();
            double mean = Avg(all.Select(x => (double)x));
            double sd = Math.Sqrt(Avg(all.Select(x => (x - mean) * (x - mean))));

            var probe = GameEngine.CreateGame(deckId, 0);
            var sb = new StringBuilder();
            sb.AppendLine($"== {deckId} ({trials} runs, best-order policy) ==");
            sb.AppendLine("waves: " + string.Join(", ", probe.Waves.Select(w => $"{w.Name} {w.Hp}")));
            sb.AppendLine($"win rate: {F1(100.0 * wins / trials)}%");
            sb.AppendLine($"fight damage per round (capped by HP): {Fmt(roundDmg)}");
            for (int i = 0; i < probe.Waves.Count; i++)
            {
                int k = kills.TryGetValue(i, out var kv) ? kv : 0;
                int o = oneRoundKills.TryGetValue(i, out var ov) ? ov : 0;
                var rk = roundsToKill.TryGetValue(i, out var rl) ? rl : new List<int>();
                sb.AppendLine($"  wave {i + 1} {probe.Waves[i].Name}: killed {F1(100.0 * k / trials)}%, 1-round kill {F1(100.0 * o / trials)}%, avg rounds when killed {F2(Avg(rk.Select(x => (double)x)))}");
            }
            sb.AppendLine($"potential damage per round (uncapped): {Fmt(all)}, stdev/avg {F2(sd / mean)}");
            for (int r = 0; r < 3; r++) sb.AppendLine($"  round {r + 1}: {Fmt(byRound[r])}");
            return sb.ToString();
        }

        // ---------- sim-staff.mjs: re-planning search with unknown draws, or a casual rule ----------

        const int DrawValue = 4;
        const string Phantom = "__unknown_draw__";

        // Throwaway Arrow + Staff lists: the same mage half, elf half swapped for arrows.
        static readonly string[] ArrowList =
        {
            "quick_shot", "quick_shot", "volley", "volley", "barbed_arrow", "barbed_arrow", "quick_shot",
            "staff_strike", "staff_strike", "ember_jab", "ember_jab", "whirl", "afterburn",
            "inferno", "staff_twirl",
        };

        static DeckDef StaffDeck(string id)
        {
            foreach (var v in new[] { Decks.Find("sword-staff-every"), Decks.Find("sword-staff-unbroken") })
            {
                if (v.Id == id) return v;
                if (v.Id.Replace("sword", "test-arrow") == id)
                {
                    var d = v.Copy();
                    d.Id = id;
                    d.List = ArrowList;
                    return d;
                }
            }
            return Decks.Find(id);
        }

        static GameState CloneForSearch(GameState state)
        {
            var c = state.Clone();
            c.Discard = new List<Card>();
            // Draws during the search pull placeholders: the planner can't peek at the deck.
            c.DrawPile = Enumerable.Range(0, 12).Select(i => new Card(-1 - i, Phantom)).ToList();
            return c;
        }

        static bool Real(Card c) => c.Id != Phantom;

        static (double best, Card first) Search(GameState state)
        {
            double Value(GameState s) => (s.Phase != Phase.Combat ? 1000 : 0) - s.CurrentEnemy.Hp
                + s.Hand.Count(c => !Real(c)) * DrawValue;
            double best = Value(state);
            Card first = null;
            if (state.Phase != Phase.Combat) return (best, first);
            var tried = new HashSet<string>();
            foreach (var card in state.Hand)
            {
                if (!Real(card) || tried.Contains(card.Id) || !GameEngine.CanPlay(state, card)) continue;
                tried.Add(card.Id);
                var next = CloneForSearch(state);
                GameEngine.PlayCard(next, card.Uid);
                var r = Search(next);
                if (r.best > best) { best = r.best; first = card; }
            }
            return (best, first);
        }

        // Casual policy: draw cards first, free cards whenever possible, elf cards before
        // staff cards, Inferno Smash last.
        static Card CasualPick(GameState state)
        {
            bool unbroken = state.DeckDef.Id.Contains("unbroken");
            int Rank(Card c)
            {
                var def = GameEngine.CardDefOf(state, c);
                int heat = state.Counters.TryGetValue("heat", out var h) ? h : 0;
                if (c.Id == "staff_twirl" || c.Id == "sidestep") return unbroken && heat > 0 ? -10 : 100;
                if (c.Id == "inferno") return 0;
                if (GameEngine.EffectiveCost(state, c) == 0) return 50;
                return def.Owner == Owners.Elf ? 30 : 20;
            }
            // Stable sort by rank, highest first (Array.prototype.sort is stable).
            return state.Hand.Where(c => GameEngine.CanPlay(state, c)).OrderByDescending(Rank).FirstOrDefault();
        }

        static void PlayRoundStaff(GameState state, bool casual)
        {
            while (true)
            {
                if (state.Phase != Phase.Combat) return;
                var first = casual ? CasualPick(state) : Search(CloneForSearch(state)).first;
                if (first == null) return;
                GameEngine.PlayCard(state, first.Uid);
            }
        }

        public static string Staff(string deckId, int trials = 300, bool casual = false, int seed = 1)
        {
            var rng = new Random(seed);
            var deck = StaffDeck(deckId);
            int wins = 0;
            var minionKillRound = new int[4]; // index = round killed, 0 = not killed
            var bossKillRound = new int[4];
            var roundDmg = new List<int>();
            var cardsPerRound = new List<int>();

            for (int n = 0; n < trials; n++)
            {
                var state = GameEngine.CreateGame(deck, rng.Next());
                for (int guard = 0; guard < 50; guard++)
                {
                    if (state.Phase == Phase.Between) { GameEngine.NextWave(state); continue; }
                    if (state.Phase != Phase.Combat) break;
                    var enemy = state.CurrentEnemy;
                    PlayRoundStaff(state, casual);
                    if (state.Phase != Phase.Combat) (enemy.Boss ? bossKillRound : minionKillRound)[state.Round]++;
                    else if (state.Round == 3) (enemy.Boss ? bossKillRound : minionKillRound)[0]++;
                    if (state.Phase == Phase.Combat) GameEngine.EndRound(state);
                }
                if ((state.Phase == Phase.Won || state.Phase == Phase.Cleared)) wins++;

                // Uncapped damage potential: three rounds against a dummy with huge HP.
                var dummy = GameEngine.CreateGame(deck, rng.Next());
                dummy.Waves[0].Hp = 1_000_000;
                for (int r = 0; r < 3; r++)
                {
                    int before = dummy.Waves[0].Hp;
                    PlayRoundStaff(dummy, casual);
                    roundDmg.Add(before - dummy.Waves[0].Hp);
                    cardsPerRound.Add(dummy.Played.Count);
                    if (r < 2) GameEngine.EndRound(dummy);
                }
            }

            string Share(int[] arr, int i) => $"{Math.Round(100.0 * arr[i] / arr.Sum()):0}%";
            var cs = cardsPerRound.OrderBy(x => x).ToList();
            var sorted = roundDmg.OrderBy(x => x).ToList();
            var sb = new StringBuilder();
            sb.AppendLine($"{deckId} ({trials} runs, {(casual ? "casual" : "search")} policy)");
            sb.AppendLine($"  win rate {F1(100.0 * wins / trials)}%");
            sb.AppendLine($"  damage per round (uncapped): avg {F1(Avg(roundDmg.Select(x => (double)x)))}, p10 {Pct(roundDmg, 0.1)}, median {Pct(roundDmg, 0.5)}, p90 {Pct(roundDmg, 0.9)}, max {sorted[sorted.Count - 1]}");
            sb.AppendLine($"  cards played per round: avg {F1(Avg(cardsPerRound.Select(x => (double)x)))}, p90 {cs[(int)Math.Floor((cs.Count - 1) * 0.9)]}, 7+ cards {Math.Round(100.0 * cs.Count(x => x >= 7) / cs.Count):0}%");
            sb.AppendLine($"  minions killed in round 1/2/3/never: {Share(minionKillRound, 1)} / {Share(minionKillRound, 2)} / {Share(minionKillRound, 3)} / {Share(minionKillRound, 0)}");
            sb.AppendLine($"  boss killed in round 1/2/3/never: {Share(bossKillRound, 1)} / {Share(bossKillRound, 2)} / {Share(bossKillRound, 3)} / {Share(bossKillRound, 0)}");
            return sb.ToString();
        }
    }
}
