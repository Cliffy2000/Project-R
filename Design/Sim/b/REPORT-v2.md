# Draft v2: search planner (sim b)

The main session saved this report from the agent's hand-back.

## Headline

**Against the targets, at the skilled (planner) level:**
- Rune and sword per-turn means sit inside their target ranges; arrow sits about 15% over on 3-turn waves.
- Arrow runs high in long fights.
- The sword deck with Dragon Blade peaks above 500.

**At the naive level:**
- Sword's turn 1 is always about 100 to 140, so "turns near 100 should be rare" fails there.
- Rune naive sits at the bottom of its range.

**One fixed rule causes most of the misses.**
- Carried progress, plus a spent red falling back to yellow, keeps both elf decks at yellow from turn 2 onward.
- Yellow adds about 65% to every elf hit, and mage hits never get it.
- So arrow ramps from 180 on turn 1 to about 290 on boss turns. Its lightning half mostly goes unplayed (Spark 24 per action, 2% of wave damage).
- Card numbers can trim the ramp but not remove it.

**Cards I'd change (set v2a, tested):**
- Conductor 4 → 2 at cost 0: it gave +19% and 900-damage turns.
- Dragon Blade 22 → 18 per hit.
- Cleave 42 → 34.
- Rune of Many per 10 → 6: it was dead in both decks.
- A trim to Steady Aim, Twin Shot and Piercing Arrow.
- More for the sword builders (Pursuit, Blade Dance) and the wind cards (Gale, Cutting Wind).

**Code** (in `Design/Sim/b`)
- `engine.js` now has a version switch (`version: 'v1' | 'v2'`).
  - Each version reads its own copies in `Design/Draft/history`.
  - v2 adds: red spent by the first elf attack at red, progress that carries, bonus hits at 50%.
  - v1 still reproduces exactly: I checked the first 200 waves against the earlier run, number for number.
- The planner now values the 20 fervor-point states a turn can end in (0 to 19), by simulation.
- New counters: red reached, red plays, wasted reds, and damage per card per level.
- New experiments: `v2main`, `v2cards`, `v2builds`, `v2fix`. New script: `analyze_v2.js`.
- Outputs are `results/v2*.json` and `results/tables_v2*.md`.

**v2 interpretations I chose**
- Two Iai Slashes in one turn stack their vulnerable.
- Dragon Blade comes back to the hand at the wave's first red, even from the discard pile.
- A "wasted" red is a turn that ends at red.
- The naive player plays supports last, so it never plays Updraft and almost never plays Iai Slash. That makes it a floor for support-heavy decks.

## Q1. Per-turn damage, 3-turn waves (3,000 waves; bosses 800)

| deck | policy | T1 mean [p10 / p50 / p90] | T2 | T3 | boss turns 1→10 (mean) |
|---|---|---|---|---|---|
| arrow | planner | 180 [147 / 168 / 234] | 204 [157 / 193 / 261] | 306 [202 / 318 / 384] | 170, 204, 305, then ~290 (272) |
| arrow | naive | 160 [140 / 161 / 176] | 178 [150 / 170 / 223] | 233 [158 / 218 / 340] | 162, 179, 235, then ~270 (247) |
| rune | planner | 202 [148 / 216 / 231] | 194 [148 / 194 / 226] | 217 [157 / 202 / 307] | 179, 178, 235, then ~265 (247) |
| rune | naive | 149 [132 / 149 / 164] | 151 [136 / 150 / 166] | 180 [144 / 165 / 232] | 148, then ~225 (208) |
| sword | planner | 267 [95 / 320 / 403] | 297 [187 / 260 / 459] | 322 [218 / 302 / 454] | 254, then ~310 (303) |
| sword | naive | 116 [97 / 115 / 141] | 203 [146 / 204 / 255] | 208 [152 / 207 / 260] | 116, then ~208 (199) |
| sword + Dragon Blade | planner | 281 [97 / 342 / 442] | 335 [179 / 263 / 581] | 346 [218 / 314 / 521] | ~325 (323) |
| sword + Dragon Blade | naive | 120 | 233 | 204 | (208) |

**Judged against the targets:**
- **Arrow (target ~200):** the 3-turn mean is 230 for the planner and 190 for naive.
  - Turn 3 is inflated (306) because the planner saves up to reach red on the wave's last turn.
  - In long fights arrow climbs to about 290 a turn: too high.
- **Rune (150 to 300):** in range (204 planner, 160 naive). But 39% of naive turns fall below 150.
- **Sword (100 to 500):**
  - Planner: 12% of turns fall below 150, almost all on turn 1, when the planner deliberately banks fervor. 3% exceed 500.
  - Naive: every turn 1 is about 116, and 39% of turns overall fall below 150.
- **Sword + Dragon Blade (peaks ~500):** too high.
  - The 90th percentile is 581 on turn 2, and 13% of turns exceed 500.
  - The best turn is 824 (912 on a boss): Iai Slash, Updraft, Dragon Blade, Slash, Iai Slash again (drawn back after a reshuffle), Dragon Blade.

## Q2. Fervor

Shares of 3-turn waves; T = turn.

| deck | policy | first yellow T1 / T2 / T3 / never | first red T1 / T2 / T3 / never | per wave: reds reached / red plays / wasted | waste rate | boss: red plays per turn |
|---|---|---|---|---|---|---|
| arrow | planner | 12 / 78 / 6 / 4% | 0 / 0 / 75 / 25% | 0.75 / 0.72 / 0.03 | 4% | 0.51 |
| arrow | naive | 0 / 62 / 37 / 1% | 0 / 0 / 34 / 66% | 0.34 / 0.23 / 0.11 | 32% | 0.40 |
| rune | planner | 0 / 28 / 15 / 58% | 0 / 0 / 22 / 78% | 0.22 / 0.17 / 0.05 | 23% | 0.37 |
| rune | naive | 0 / 27 / 61 / 11% | 0 / 0 / 16 / 84% | 0.16 / 0.07 / 0.10 | 60% | 0.27 |
| sword | planner | 89 / 11 / 0 / 0% | 65 / 35 / 0 / 0% | 3.17 / 2.94 / 0.22 | 7% | 1.13 |
| sword | naive | 70 / 30 / 0 / 0% | 9 / 90 / 1 / 0% | 2.06 / 1.70 / 0.36 | 18% | 0.79 |

- **Sword reds every turn,** about three times a wave, because Iai Slash and the reset to yellow make red re-reachable.
- **Arrow first reaches red on turn 3** in 75% of waves for the planner.
- **Naive players waste red** about a third of the time (arrow) to 60% (rune): red usually arrives on the turn's last card.

## Q3. Card outliers (starters, planner unless noted)

**Dominant**
- **Slash at red:** 156 per play, 45% of sword's damage.
- **Dragon Blade:** 283 per play at red, 1.43 plays a wave, 38% of that deck's damage.
- **Steady Aim:** 88 per action, 186 at red, the top arrow card.
- **Chain Lightning in the rune deck:** 35% of the deck's damage, 74 per action.

**Dead or near-dead**
- **Spark:** 24 per action in both decks; 2% of arrow's damage.
- **Thunderbolt and Chain Lightning in the arrow deck:** about 0.5 plays a wave each. The planner prefers arrows, because arrows fill fervor.
- **Rune of Many:** 0.71 plays for the planner and 0.01 for naive. Elf-only at 1 hit per 10 Combo, it rarely adds a hit.
- **Gale:** 24 per action.
- **Updraft and Iai Slash:** zero plays for naive (they are supports).

**From the single swaps:**
- Rune of Many: -0.1% / -0.7%.
- Heaven's Wrath in the arrow deck: -2.5%.

## Q4. Altered decks and spikes

**Single swaps** (the card replaces one Longshot or Slash; planner, wave delta):

| deck | card | wave delta | best turn / turns over 500 |
|---|---|---|---|
| arrow | Conductor | +19% | 902 / 7% |
| arrow | Arrowstorm | +8% | |
| arrow | Heavy Shot | +6% | |
| arrow | Tally Rune | +6% | |
| arrow | Piercing Arrow | +5% | |
| arrow | Rune of Echo | +2% | |
| arrow | Storm Call | +1% | |
| arrow | Discharge (second copy) | -1% | |
| arrow | Heaven's Wrath | -3% | |
| rune | Arrowstorm | +22% | |
| rune | Conductor | +17% | |
| rune | Rune of Echo | +13% | |
| rune | Discharge | +13% | |
| rune | Heaven's Wrath, Storm Call, Piercing Arrow, Heavy Shot | +4 to +5% each | |
| sword | Iai Slash (second copy) | +30% | 842 / 18% |
| sword | Cleave | +17% | 1015 |
| sword | Afterimage | +12% | |
| sword | Dragon Blade | +11% | 777 |
| sword | Tailwind | +5% | |
| sword | Cross Slash | 0% | |

**Builds** (cards added; planner per turn):

| build | per turn | best turn | turns over 500 |
|---|---|---|---|
| sword + Dragon Blade + Cleave + second Iai Slash | 432 | **1241** | 35% |
| sword + 2 Cleave | 353 | 1107 | 20% |
| sword + Dragon Blade + Cleave | 344 | 1076 | 17% |
| sword + Dragon Blade + Afterimage | 337 | 796 | |
| rune + Conductor + Discharge | 280 (turn 1: 360) | 693 | |
| arrow + Conductor + Storm Call | 264 | 554 | |
| arrow + Heavy Shot + Arrowstorm | 258 | 517 | |
| rune + 2 Rune of Echo | 241 | 781 | |

**The biggest spikes:**
- The biggest turns all start with Iai Slash. Two Iais in one turn mean two level-ups and +100% vulnerable, followed by Cleave or Dragon Blade at red.
- Iai Slash is fixed, so the levers are Cleave and Dragon Blade.

## Q5. Enemy HP

Each draft deck's mean kill turn matched to the live deck's:
- **Normal waves:** naive ×1.17 to 1.28; planner on arrow ×1.02.
- **Bosses:** ×1.30 to 1.54, because fervor carries through a long fight.
- **Sword** needs ×1.4 to 1.8 for the planner but only ×1.0 for naive: the widest skill gap.

**Suggested:** ×1.2 on normal waves, ×1.45 on bosses.
- Pinewood, North Plains, Frost and Keep: 120 / 180 / 240, boss 720.
- Meadow, Old Ruins, Dunes, Highlands and Ember: 120 / 210, boss 580.

At these values:
- The clear rate stays 100%. The weakest deck still clears 436 HP 90% of the time within 3 turns.
- Arrow naive kill turns are 1.0 / 1.9 / 2.0 / 2.0 and bosses 3.6 / 4.0, against live arrow naive 1.0 / 1.9 / 1.9 / 2.0 and 3.4 / 4.0.

## Q6. Card changes (set v2a) and the result after them

**Changes:**
- Steady Aim 22 → **18**; Twin Shot 18 → **16**; Piercing Arrow 7 → **6**. These trim the arrow ramp.
- Spark 12 → **14**; Thunderbolt 30 → **32**. These shift damage onto lightning, which fervor doesn't touch.
- Conductor 4 → **2** per hit.
- Arrowstorm per 8 → **10** Combo.
- Heaven's Wrath 60 → **80**: it was a dead rare in the arrow deck.
- Rune of Many per 10 → **6**: it was dead.
- Pursuit 11 → **13**; Blade Dance 9 → **11**; Gale 10 → **13**; Cutting Wind 42 → **48**. These raise sword's floor on the non-red cards the naive player uses.
- Dragon Blade 22 → **18**; Cleave 42 → **34**.

**Result** (2,000 waves; planner / naive):

| deck | policy | T1 / T2 / T3 | per turn [p10 / p50 / p90] | under 150 / over 500 | best turn | boss turn |
|---|---|---|---|---|---|---|
| arrow | planner | 184 / 193 / 277 | [150 / 200 / 319] | 10% / 0% | 346 | 259 (was 272) |
| arrow | naive | 158 / 169 / 213 | | | | 232 (was 247) |
| rune | planner | 228 / 226 / 271 | | 5% / – | | 276 |
| rune | naive | 149 / 151 / 176 | | 41% / – | | 204 |
| sword | planner | 301 / 324 / 346 | [143 / 328 / 468] | 11% / 5% | | 327 |
| sword | naive | 131 / 212 / 221 | | 36% / – | | 215 |
| sword + Dragon Blade | planner | 292 / 348 / 346 | p90 500 | – / 10% | 753 | 331 |
| sword + DB + Cleave + Iai | planner | | 410 a turn | | 1190 | |
| arrow + Conductor | planner | | | | 558 (was 902) | |
| rune + Arrowstorm | planner | | +6% (was +22%) | | | |

- Sword + Dragon Blade now peaks around 500, on target; its best turn drops from 824 to 753.
- Rune of Many at per 6 lifts the rune planner by 12%. Per 8 is the safer middle; I did not test it.
- Variant v2b also cut Slash to 20 and Longshot to 34. It changed nothing material (arrow boss 256, sword 329), so I recommend v2a.

**What the fixed rules leave unsolved:**
- Arrow's long-fight level (~260 planner, ~230 naive) stays about 25% over 200, because the elf decks sit at permanent yellow. Trimming further would push arrow's turn 1 below about 160.
- Naive sword turn 1 stays about 130.
- The double-Iai turns (about 1,200) remain.
