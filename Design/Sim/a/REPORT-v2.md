# Draft v2: simulation A (halted early; unfinished parts are marked)

The main session saved this report from the agent's hand-back. The user asked to stop the run early.

**Rule set and run sizes.** Draft v2 is read from `Design/Draft/history/v2-*.json`. v2.1 is v2 plus Conductor at 3; it was covered only in a follow-up sweep. The live game has since moved on (Conductor 4, Dragon Blade's rarity "red"), and this run doesn't cover that.

Each starter got 4000 three-turn waves and 2000 ten-turn boss waves. Card swaps used 3000/600 waves, builds 3000/800, and sweeps 2000/500.

## Headline

**v2 meets the per-turn targets except arrow_lightning's ramp.**
- **rune_lightning:** 178 / 180 / 245 per turn, inside its 150-300 target.
- **sword_wind:** 228 / 314 / 317. Turns run from 140 (10th percentile) to 421 (90th). 6% of turns are under 125, nearly all on turn 1.
- **sword_wind with Dragon Blade:** its 90th-percentile turn is 510, its 99th is 621 and its highest is 717.
- **arrow_lightning:** 172 / 203 / **302**, and about 289 per turn in long boss fights. The target is about 200.

**The ramp comes from a fixed rule.** Once progress carries, both elf decks sit at yellow from turn 2 onward, so elf damage rises about 1.65x after turn 1. Card numbers can't keep arrow_lightning near 200 on turn 1 and in long fights at once.

**The biggest outliers:**
- Iai Slash: +26% of the sword deck on its own.
- Conductor: +12-18% (0 cost).
- Cleave: +15%, and the source of the largest spikes (a 1032-damage Cleave, turns up to 1368).
- Arrowstorm: +20% in rune_lightning.

**Dead or near-dead cards:** Spark, Updraft, Cutting Wind, Jab, Rune of Many, Static Charge.

**A's card package** cuts the worst spike from 1368 to 856. Results:
- **arrow_lightning:** 178 / 194 / 269 per turn, boss 253.
- **rune_lightning:** 199 / 188 / 250, boss 244.
- **sword_wind:** 174 / 272 / 274, boss 256.
- **sword_wind with Dragon Blade:** 99th-percentile turn 503, highest 623.

**Suggested HP for v2:** normal waves 100/150/175/200 -> about 110/165/190/215, bosses 400/500 -> about 500/650.

## Sim changes

- **`engine.py`:**
  - `Rules.draft(version=...)` reads `history/<version>-*.json`.
  - It auto-detects the red rule from the `redSpent` key and progress carry from the turnEnd prose. Both can be overridden.
  - `end_turn` carries progress at none, white and yellow. An unspent red drops to yellow with 0 progress and is counted as wasted.
  - New stats: first-yellow turn, reds reached, red plays, reds wasted, and turn percentiles.
- **Player:** progress carried into the next turn is now valued as its share of the next level's worth. Progress towards red is worth a share of `red_value`, the value of one red play.
  - `red_value` and the level weight were tuned over 12 settings. The best value was 40, and the effect was 3% or less.
  - Sword decks prefer low values (spend red now); arrow decks prefer 80.
- **Live baseline:** `Assets/Data` became v2.1 at commit 9b1342d, so the live baseline now reads a snapshot of the old data in `live_baseline/` (from `git show 9b1342d^`).
- **v1 still reproduces exactly:**
  - the 30-seed check gives arrow_lightning 627.0 and sword_wind 1681.8, the same as before;
  - the live starters match the earlier baseline (a 200-seed sample).

## Q1. Per-turn damage, 3-turn waves (v2): mean (10th / 50th / 90th percentile)

| deck | turn 1 | turn 2 | turn 3 | wave | target |
|---|---|---|---|---|---|
| arrow_lightning | 172 (146 / 168 / 232) | 203 (157 / 196 / 254) | 302 (197 / 317 / 385) | 677 | about 200: turns 1-2 fit, turn 3 is high |
| rune_lightning | 178 (147 / 170 / 231) | 180 | 245 (187 / 231 / 329) | 603 | 150-300: inside |
| sword_wind | 228 (117 / 180 / 374) | 314 (210 / 295 / 434) | 317 (218 / 301 / 434) | 858 | 100-500: inside |
| sword_wind + Dragon Blade | 242 | 363 | 335 | 940 | peaks around 500: on target at the 90th percentile |

- **sword_wind:** 0.2% of turns are under 100, 6.1% under 125, and 0.8% are 500 or more. The highest turn is 592.
- **sword_wind + Dragon Blade:** turns run 140 / 283 / 510 (10th / 50th / 90th). The 99th percentile is 621, the highest is 717, and 11.6% of turns are 500 or more.

**Boss ramp (mean per turn):**

| deck | turn 1 | turn 2 | turn 3 | turn 4 | turns 5-10 | mean per turn |
|---|---|---|---|---|---|---|
| arrow_lightning | 172 | 194 | 271 | 298 | about 280-300 | 266 |
| rune_lightning | 178 | 172 | 227 | 278 | about 255-270 | 243 |
| sword_wind | 228 | 295 | 292 | 308 | about 290-310 | 290 |

## Q2. Fervor (3-turn waves; boss in brackets)

| deck | yellow by turn 1/2/3 | red by turn 1/2/3 | red plays per wave | reds wasted | damage dealt at red |
|---|---|---|---|---|---|
| arrow_lightning | 14 / 83 / 96% | 0 / 0 / 69% | 0.64 (4.7) | 0% (1%) | 11% (20%) |
| rune_lightning | 0 / 58 / 79% | 0 / 0 / 34% | 0.27 (3.5) | 0% (5%) | 5% (17%) |
| sword_wind | 96 / 100 / 100% | 40 / 100 / 100% | 2.95 (11.0) | 2% (4%) | 33% (36%) |

Wasted reds are rare because the player stops short and keeps its progress rather than reaching red with no elf attack left. The arrow decks first reach red on turn 3.

## Q3. Card outliers in the starters (v2)

**Who spends red:**
- **sword_wind:** Slash, 2.3 red plays per wave at 142 per play. It is the deck's top earner at 149 damage per action.
- **arrow_lightning:** Steady Aim, 190 at red.
- **rune_lightning:** Longshot, 187 at red.
- Streams almost never spend red: Volley has 0 red plays, Piercing Arrow 0, and Blade Dance 0.13 per wave.

**Dominant cards:** Slash; Pursuit, the sword fervor engine (2.5 plays per wave); Steady Aim and Longshot; Discharge (84 per play); Iai Slash (see Q4).

**Dead or near-dead cards** (plays per wave, damage per play):
- Spark: 0.4-0.5 plays of 2 copies, 24 per play.
- Updraft: 0.5 plays.
- Cutting Wind: 0.27 plays.
- Jab: 0.5 plays. Its damage per action looks high only because Iai Slash makes it free.
- Static Charge: 36 per play.
- Rune of Many: 0.78 plays, and -2% when swapped in.

## Q4. Swaps, builds and spikes (v2)

**Single swaps** (delta per 3-turn wave, boss in brackets):

| card | delta | worth per action vs the basic |
|---|---|---|
| Iai Slash | **+26% (+21%)** | 2.24 |
| Cleave | +15% | 1.41 |
| Dragon Blade | +13% | |
| Afterimage | +10% | |
| Conductor | +13% in arrow_lightning, +12% in rune_lightning | 0-cost |
| Arrowstorm | **+20% in rune_lightning**, +7% in arrow_lightning | |
| Discharge in rune_lightning | +9% | |
| Tailwind | +7% | |
| Heavy Shot | +5-6% (boss +10-12%) | |
| Heaven's Wrath | | 1.00 (arrow) / 1.23 (rune), weak for a rare |
| Spark in rune_lightning | | 0.51 |
| Jab | | 0.82 |

**Builds** (cards added; the 3-turn max includes boss turns):

| build | 3-turn wave | boss per turn | highest turn | biggest card |
|---|---|---|---|---|
| sword + Cleave | 956 | | 917 | Cleave 887 |
| sword + Dragon Blade + Iai Slash | 1146 | | 976 | |
| sword + Dragon Blade + Iai Slash + Cleave | **1235** | 402 | **1277** (31% of turns 500 or more) | Cleave 1032 |
| sword + 2 Cleave + Iai Slash | | 413 | **1368** | Cleave 1184 |
| arrow + 4 lightning cards | 780 | | 902 (boss) | Discharge 680 |
| rune + Rune of Many + Heavy Shot | | | | **Heavy Shot 969** |
| rune + Conductor + Discharge | 771 | | | |

The pattern: the spikes are big single hits multiplied by +hit buffs, red and vulnerable.

## Q5. Enemy HP (v2)

Live mean kill turns (the average of the two live starters):

| live wave HP | live kill turn |
|---|---|
| 150 | 1.49 |
| 175 | 1.51 |
| 200 | 1.58 |
| boss 400 | 2.73 |
| boss 500 | 3.36 |

- **Equal output:** x1.22 on normal waves, x1.46 on bosses. Draft turn 1 is only 0.95x live, so this makes kills slower.
- **Equal kill speed,** estimated from unlimited-HP runs: 100/165/175/200 and bosses 460/615.

Finite-HP checks on v2 at the suggested HP. Every clear rate is 100%:

| suggested HP | live kill turn it replaces | arrow / rune / sword kill turn |
|---|---|---|
| 110 / 165 / 190 / 215 | 1.00 / 1.49 / 1.51 / 1.58 | 1.00 / 1.28 / 1.53 / 1.69 |
| bosses 500 / 650 | 2.73 / 3.36 | 2.81 / 3.46 |

sword_wind with Dragon Blade kills the 650 boss in 2.73 turns.

**Suggestion for v2:** 110 / 165 / 190 / 215, bosses 500 / 650. Under A's card package the bosses come out 0.2-0.3 turns slower at 500 and 650, so about 470 / 610 would fit. That figure is unverified: the final HP runs were halted.

## Q6. Card changes (cards only) and results

**Changes** (upgrades scaled in proportion, not simulated):

| change | reason |
|---|---|
| Longshot 36 -> 33, Twin Shot 18 -> 16, Steady Aim 22 -> 20, Volley 9 -> 8, Piercing Arrow 7 -> 6 | Arrows ramp with yellow; moving damage into lightning flattens arrow_lightning. |
| Thunderbolt 30 -> 34, Chain Lightning 22 -> 25, Spark 12 -> 15 | Lightning never ramps; this also revives Spark. |
| Cleave 42 -> 34 | The spike card. |
| Iai Slash cost 1 -> 2 | Its effects stay as the user fixed them. This is the only lever left: it was +26%, and is +15% (index 1.35) at cost 2. |
| Heavy Shot 85 -> 75 | Boss +10-12%, and the 969 spike with Rune of Many. |
| Heaven's Wrath 60 -> 75 | It was weak for a rare. |
| Arrowstorm per 8 -> 10 | It was +20% in rune_lightning; now +7-10%. |
| Conductor 4 -> 3 | Still about +15% as a 0-cost rare. 2 would be lower still, but is untested. |
| Rune of Many per 10 -> 8 | It was dead; rune_lightning gains about 5%. |
| Jab 18 -> 22 | It was the weakest common. |

**Results (full base run):**

| deck | v2 | with A's changes |
|---|---|---|
| arrow_lightning | 172 / 202 / 304, boss 266 | **178 / 194 / 269**, boss 253 |
| rune_lightning | 178 / 179 / 247, boss 243 | **199 / 188 / 250**, boss 244 (red by turn 3: 27%) |
| sword_wind | 228 / 314 / 317, boss 291 | **174 / 272 / 274**, boss 256 (10th / 90th: 134 / 329; 6% of turns under 125) |
| sword_wind + Dragon Blade | 99th 618, max 687 | **182 / 326 / 294**; 90th 406, 99th 503, max 623 |
| sword + Dragon Blade + Iai Slash + Cleave | max 1277 | **max 896** (card 816) |
| sword + 2 Cleave + Iai Slash | max 1368 | **856** |

The spread across starters goes from 36% to 12.5% on a 3-turn wave, and to 4.5% on a boss. Without the Iai Slash change, sword_wind would stay at 228 / 314 / 317 and the worst build at 1079.

**Not run on the final package:**
- **Card swaps.** Their values come from the earlier package, which was the same minus the Conductor, Rune of Many and Jab changes.
- **Boss builds.** The final build table has 3-turn rows only, and only partly (`out/decks_v2final.txt`).
- **HP checks.**

## Problems the fixed rules cause

1. **Permanent yellow after turn 1** (progress carries, and a spent red drops to yellow). This forces a ramp of about 1.5-1.7x into every elf deck. arrow_lightning can't be about 200 on both turn 1 and in long fights.
2. **Red goes to single big hits.** Red is spent by one card, its bonus hits are a percentage of the first hit, and the last hit always crits. So red always goes to the biggest single hit, and multi-hit cards never get it. Every spike in Q4 is a big hit with extra hits added on top.
3. **Iai Slash's fixed effects** (level-up, 50% vulnerable, a free sword card) are +26% for one uncommon. Only its cost can rein it in.
4. **The sword deck is at yellow by the end of turn 1 in 96% of waves.** So its "near 100" turns happen only on turn 1.

## Files in Design/Sim/a

**Changed:**
- `engine.py`, `player.py`, `sim.py`;
- `exp_base.py`, `exp_cards.py`, `exp_decks.py` (version argument, a v2 build list, percentiles);
- `hp_match.py`, `exp_hp.py` (arguments), `trace.py`, `static_table.py`;
- `REPORT.md`, line 3 only: updated to the renamed files.

**New:**
- `live_baseline/`: 5 JSON snapshots of the old live data;
- `make_tables_v2.py`, `exp_sweep_v2.py`, `tune_v2.py`;
- `ov_v2fix.json` and `ov_v2final.json` (the recommended package);
- `variants_v2fix1-3*.json`;
- in `out/`: `*_v2.*`, `*_v2fix.*`, `*_v2final.*`, `tune_v2.*`, `tables_v2.md`, `tables_v2fix.md`.

**Renamed, not deleted:** the old v1-era proposal files, `out/*_v2.*` -> `*_propA.*`, `ov_v2*.json` -> `ov_propA*.json`, `proposed/` -> `proposed_propA/`, `out/hp_match.json` -> `hp_match_propA.json`.

**Deleted:** `out/hp_match_v2fix.*`. Its live half had run on the new v2.1 `Assets/Data`, so it was invalid.

**Unfinished:** the run was halted mid-pipeline. There is no `out/v2final_done.txt`, the final HP-match and HP-check files were never produced, and `decks_v2final.txt` is partial.
