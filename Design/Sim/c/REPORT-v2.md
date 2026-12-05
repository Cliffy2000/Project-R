# Draft v2: simulation C report

The main session saved this report from the agent's hand-back.

## Headline

Draft v2 as written mostly meets the user's per-turn targets on 3-turn waves (typical player):

| deck | target | per turn (T1 / T2 / T3) | boss per turn | verdict |
|---|---|---|---|---|
| arrow_lightning | about 200 | **193** (172 / 183 / 223) | 250 | ✓ |
| rune_lightning | 150 to 300 | **176** (175 / 173 / 181) | 215 | ✓, low end |
| sword_wind | 100 to 500, ~100 rare | **246** (190 / 275 / 273) | 266 | ✓ |
| sword + Dragon Blade | peaks around 500 | p99 turn **571**, max 687; 4% of turns ≥500 | – | ✓ |

The sword deck's turns run from 116 (turn-1 p10) to 374 (p90). The starter alone never reaches 500.

Problems:
- **Iai Slash is worth +15 to +22% per copy in any deck.** Its rules are fixed, so a second copy is the main spike source: sword + Dragon Blade + 2nd Iai + Cleave reaches p99 741, a max turn of 1,122, and 17% of turns at 500 or more. My fix is to make it unique.
- **Rune of Many** (in the rune starter) and **Rune of Echo** are dead.
- **Arrow decks reach red in only 25% of 3-turn waves**, and about 20% of all reds are wasted.

Five card changes (variant `v2c`) bring the rune deck to 201 per turn and leave the other two decks in target. HP should scale by about ×1.2 for waves and ×1.4 for bosses.

**Method:**
- The v2 rules are now my default ruleset; variant `v1` (ruleset switch, reading `history/v1-*.json`) still gives 1,494 per wave for typical sword_wind at n=400, against 1,520 before.
- 4,000 waves and 2,000 ten-turn boss fights per deck and archetype (800 and 300 for the expert). The typical player is weighted; casual shows the low end.
- My earlier package from the v1 report is renamed `c2`, so the `v2` tags now mean the draft.

## Q1. Damage per turn

Each cell is mean [p10 / p50 / p90]. "≤150" is the share of all turns at 150 or less, over the 10-turn runs.

| deck | player | T1 | T2 | T3 | per turn | ≤150 |
|---|---|---|---|---|---|---|
| arrow_lightning | casual | 161 [140/160/178] | 178 [149/170/223] | 231 [156/217/333] | 190 | 7% |
| | **typical** | 172 [147/169/206] | 183 [150/176/234] | 223 [156/202/325] | **193** | 5% |
| | red-chaser | 172 | 186 | 239 | 199 | 5% |
| | expert | 183 | 190 | 234 | 202 | 2% |
| rune_lightning | casual | 160 [140/154/185] | 155 [141/153/170] | 185 [151/171/231] | 167 | 12% |
| | **typical** | 175 [147/170/214] | 173 [146/164/208] | 181 [147/170/214] | **176** | 9% |
| | red-chaser | 173 | 173 | 196 | 181 | 7% |
| | expert | 182 | 181 | 198 | 187 | 6% |
| sword_wind | casual | 115 [97/113/137] | 200 [141/203/251] | 207 [149/208/262] | 174 | 18% |
| | **typical** | 190 [116/155/333] | 275 [193/263/374] | 273 [193/262/374] | **246** | 6% |
| | red-chaser | 155 [110/139/221] | 271 | 278 | 235 | 7% |
| | expert | 206 | 296 | 292 | 265 | 5% |

**10-turn boss, typical, mean by turn:**

| deck | T1 to T10 | per turn | p10 / p90 |
|---|---|---|---|
| arrow_lightning | 172, 184, 223, 266, 272, 275, 277, 275, 279, 275 | 250 | 158 / 361 |
| rune_lightning | 176, 168, 187, 205, 217, 233, 237, 240, 245, 243 | 215 | 152 / 312 |
| sword_wind | 190, 273, 274, 273, 279, 273, 276, 276, 277, 273 | 266 | 179 / 373 |

**Casual boss ramp:**
- arrow 161 to about 270;
- rune 160 to about 235;
- sword 115, then about 210 from turn 2.

**Against the targets:**
- **Arrow: on target.** Waves are 193, but from turn 4 of a boss it settles about 37% higher, around 275, as yellow carries.
- **Rune: inside 150 to 300 but low and flat.** Waves are 176, with p10 to p90 only 146 to 214.
- **Sword: inside 100 to 500.** Low turns are a turn-1 thing.
  - Typical turn-1 p10 is 116, and only 6% of all turns are 150 or less.
  - For casual, turn 1 averages 115, which is near 100, and 18% of turns are 150 or less. The casual never plays Iai Slash or Updraft, because it plays supports last.
- **The top of sword's range goes unused:** p90 is 374 and no starter turn reaches 500.

## Q2. Fervor timing

| deck | player | first yellow T1 / T2 / T3 / never | first red T1 / T2 / T3 / never | reds per wave | red plays | wasted (share of reds) | boss: reds / plays / wasted |
|---|---|---|---|---|---|---|---|
| arrow_lightning | casual | 0 / 64 / 36 / 0 | 0 / 0 / 34 / 66 | 0.34 | 0.23 | 0.11 (33%) | 4.7 / 4.0 / 0.7 (15%) |
| | **typical** | 0 / 41 / 39 / 21 | 0 / 0 / 25 / 75 | 0.25 | 0.19 | 0.06 (24%) | 4.2 / 3.8 / 0.5 (11%) |
| | red-chaser | 1 / 56 / 31 / 11 | 0 / 0 / 37 / 63 | 0.37 | 0.28 | 0.09 (24%) | 4.2 / 4.2 / 0.1 (2%) |
| rune_lightning | **typical** | 0 / 8 / 24 / 68 | 0 / 0 / 6 / 94 | 0.06 | 0.03 | 0.03 (44%) | 2.8 / 2.1 / 0.6 (22%) |
| | red-chaser | 0 / 17 / 33 / 49 | 0 / 0 / 14 / 86 | 0.14 | 0.10 | 0.05 (33%) | 3.1 / 2.8 / 0.3 (10%) |
| sword_wind | casual | 67 / 33 / 0 / 0 | 8 / 89 / 3 / 0 | 2.01 | 1.68 | 0.33 (16%) | 9.0 / 7.9 / 1.1 (12%) |
| | **typical** | 86 / 14 / 0 / 0 | 31 / 69 / 0 / 0 | 2.64 | 2.08 | 0.56 (21%) | 11.1 / 8.9 / 2.2 (19%) |
| | red-chaser | 92 / 8 / 0 / 0 | 21 / 79 / 0 / 0 | 2.54 | 2.17 | 0.37 (15%) | 10.6 / 9.1 / 1.5 (15%) |
| | expert | 92 / 9 / 0 / 0 | 34 / 66 / 0 / 0 | 2.93 | 2.70 | 0.23 (8%) | 12.1 / 11.0 / 1.0 (9%) |

- **Sword sits at yellow from turn 2 for good:** 86% of waves start turn 2 at yellow and 100% start turn 3 there. It reaches red about once per turn.
- **Arrow reaches yellow on turn 2 or 3 and red only on turn 3**, in 25% of waves. The fixed rules (1 point per arrow hit, 20 points to red, and half the deck being mage cards) are the cause. A boss gives about 4 reds.
- **Wasted reds** are about 20 to 24% for the typical player, because the red arrives on the turn's last elf card. A planning player halves that: the expert wastes 8%.

## Q3. Cards (starters, typical; dmg/play by gauge level none / white / yellow / red)

**sword_wind:**
- **Slash** dominates: 40% of deck damage at 139 per action (65 / 61 / 103 / 144 by level); 56% of its plays are at red.
- **Pursuit** 22% of deck damage, 82 per action.
- **Blade Dance** 165 per action; **Cross Slash** 97.
- **Gale** is the weakest attack at 24 per action.
- Iai Slash and Updraft deal nothing directly; their effect shows up in other cards.

**arrow_lightning:**
- The damage spreads evenly, each card giving 9 to 14% of the deck's damage.
- **Discharge** is best at 74 per action.
- **Spark** is weakest at 24 per action.
- **Volley** gets 34 per action (7 hits for fervor and Combo).

**rune_lightning:**
- **Chain Lightning** gives 30% of the deck's damage.
- **Rune of Many is dead:** 0.39 plays a wave, and adding a second copy changes nothing (−0.2%). Its +1 hit per 10 Combo, on an elf attack only, rarely fires.
- **Gather Rune** feeds Chain Lightning.

**Swap tests:** one basic card (Longshot, or Slash) replaced by the card under test; change in wave damage.

| card | change | verdict |
|---|---|---|
| Iai Slash (U) | arrow +20%, rune +20%, sword +21% | dominates (fixed rules) |
| Cleave (U) | sword +14% (red-chaser +16%) | high |
| Discharge (U) | rune +15%, arrow +0.5% | high in rune |
| Piercing Arrow (U) | arrow +9% | ok |
| Storm Call (U) | arrow +6%, rune +10% | ok |
| Tailwind (U) | sword +3.5% | low |
| Heavy Shot (U) | arrow +3% | low |
| Cross Slash (U) | sword +0.5% | dead uncommon |
| Rune of Many (U) | rune −0.2% | dead |
| Tally Rune (U) | rune +0.7% | weak |
| Dragon Blade (R) | sword +12% (red-chaser +16%) | ok |
| Afterimage (R) | sword +8.5% | ok |
| Conductor (R) | arrow +14%, rune +10% | ok |
| Heaven's Wrath (R) | rune +11%, arrow +0.1% | dead in arrow |
| Arrowstorm (R) | arrow +7% | lowish |
| Rune of Echo (R) | 0.17 plays a wave, +1.7% | dead rare |
| Volley (C) | arrow +7.4% | strong common |
| Static Charge (C, 2nd copy) | rune +8% | strong common |
| other commons | within ±2% | fine |

**Off-direction cards:**
- Heavy Shot in sword_wind is **+44%**: arrow big hits were not cut 40% like the swords, and sword reaches red often.
- Rune of Many in arrow is +17%; Arrowstorm in rune is +20%.

These matter only if the shop can offer cards outside a deck's directions. The live shop offers only cards tagged with the deck's directions, so I don't count them.

## Q4. Builds and spikes (typical; turn stats pool normal waves and boss turns)

| build | per turn | vs starter | turn p90 / p99 / max | turns ≥500 | best card |
|---|---|---|---|---|---|
| sword_wind | 246 | – | 373 / 457 / 584 | 0% | Slash 408 |
| + Dragon Blade | 269 | +9.5% | 439 / 572 / 714 | 4% | Dragon Blade 602 |
| + Dragon Blade, Cleave | 282 | +15% | 479 / 600 / 848 | 7% | Cleave 773 |
| + Dragon Blade, Afterimage | 276 | +12% | 457 / 596 / 797 | 5% | |
| + 2 Cleave | 280 | +14% | 486 / 614 / 821 | 7% | |
| + Dragon Blade, **Iai** | 323 | +31% | 523 / 697 / 889 | 12% | |
| + Dragon Blade, **Iai**, Cleave | **342** | +39% | 557 / **743 / 1,122** | 17% | Cleave 1,008 |
| + Cleave, **Iai** | 320 | +30% | 523 / 687 / 932 | 12% | |
| + Afterimage, **Iai** | 306 | +25% | 481 / 626 / 833 | 7% | |
| + Tailwind, Blade Dance | 251 | +2% | 381 / 469 / 594 | 0% | |
| arrow + Heavy Shot | 195 | +1% | 427 / 571 / 692 | 3% | |
| arrow + Arrowstorm | 204 | +6% | – | – | |
| arrow + Heavy Shot, Arrowstorm | 208 | +8% | – | – | |
| arrow + 2 Piercing Arrow | 220 | +14% | – | – | |
| arrow + Conductor, Discharge | 214 | +11% | max 663 | – | |
| arrow + Storm Call, Heaven's Wrath | 201 | +4% | – | – | |
| rune + Rune of Echo | 179 | +1% | – | – | |
| rune + Echo, Heaven's Wrath | 192 | +9% | – | – | |
| rune + Tally Rune, Discharge | 201 | +14% | – | – | |
| rune + Conductor, Discharge | 224 | +27% | 351 / 574 / 638 | 2% | |
| rune + 2 Insight Rune, Rune of Many | 180 | +2% | – | – | |

Dragon Blade returns to the hand 0.85 times a wave.

- **The "peaks around 500" target holds with one Iai** (Dragon Blade builds: p99 570 to 600).
- **A second Iai Slash is what breaks it.** Every build with one sits 25 to 39% above the starter, with p99 690 to 740 and maxima of 900 to 1,100. Its +50% vulnerable covers the whole turn, mage hits included, and its free 2-cost sword stacks on that.
- **For the expert,** the Dragon Blade + Iai + Cleave build averages 377 per turn, and 24% of turns reach 500.
- **Lightning chains into Discharge or Heaven's Wrath never spike** (max about 660).

## Q5. Enemy HP

All three decks clear 100% of everything at both the live HP and the scaled HP, just as live does. So "feel" means turns to kill, and I matched the live decks' kill-by-turn curves (typical player).

| card data | waves | bosses | Pinewood | Meadow / Old Ruins |
|---|---|---|---|---|
| draft v2 as written | ×1.15 (×1.20 by mean damage) | ×1.32 (×1.44) | 115 / 175 / 230, boss 650 | 115 / 200, boss 520 |
| **with my card changes (v2c)** | **×1.2** | **×1.4** | **120 / 180 / 240, boss 700** | **120 / 210, boss 560** |

Tier 2 uses tier-1 HP in locations.json, so the same numbers apply.

**Typical turns to kill at the v2c HP:**

| HP | arrow | rune | sword | live, typical, at live HP |
|---|---|---|---|---|
| 240 (last normal wave) | 1.97 | 1.95 | 1.77 | 1.86 |
| 700 (boss) | 4.03 | 3.95 | 3.29 | 3.88 |

**The outlier is casual sword:** the first wave (120 HP) takes 1.57 turns, against 1.01 to 1.05 for live casual decks, because casual sword's turn 1 averages 117.

## Q6. Card changes (cards only; variant `v2c` in `lib/variants.js`)

1. **Rune of Many: +1 hit per 5 Combo, was 10** (upgrade 8 → 4). *Reason: dead in the rune starter.* It is now played 1.08 times a wave, and the rune deck goes 176 → 201 per turn.
2. **Rune of Echo: 15 Combo per replay, was 30** (upgrade 25 → 12). *Reason: dead rare.* It is now +8.6% in the rune deck (+8.4% added as a 16th card), with max turn 1,066, p99 604 and 2% of turns at 500 or more.
3. **Cleave 42 → 38** (upgrade 54 → 49). *Reason: top uncommon.* It goes from +14% to +11%; the 2-Cleave build from +14% to +9%.
4. **Cross Slash 14 → 18** (upgrade 18 → 23). *Reason: dead uncommon.* It goes from +0.5% to +3.5% (+5% for casual).
5. **Arrowstorm: repeat per 7 Combo, was 8.** *Reason: rare at +7%.* It is now +12% in the arrow deck. Per 6 overshot to +20%.
6. **Recommended, not simulated: make Iai Slash `unique`**, so buying another upgrades it instead. *Reason: a second copy is worth +20% and drives every spike in Q4.* It leaves the fixed rules and the starter untouched. A simple shop that allowed one Iai would cap Dragon Blade builds at p99 about 600 and max about 850, instead of 740 and 1,100.

**Result with v2c (typical, per turn):**

| deck | T1 / T2 / T3 | per turn | boss per turn | ≤150 | p90 / p99 |
|---|---|---|---|---|---|
| arrow_lightning | 172 / 183 / 223 | 193 | 250 | 5% | – |
| rune_lightning | 189 / 190 / 225 | 201 | 246 | 3% | 351 / 522 |
| sword_wind | 194 / 284 / 281 | 253 | 274 | 5% | 385 / 473 |
| sword + Dragon Blade | – | 276 | – | – | p99 591, max 719 |

The rune deck now reaches red by turn 3 in 23% of waves (was 6%).

Checked and left alone:
- **Discharge 4 → 3:** cuts arrow_lightning to 188 per turn. With v2c it is +6.7% in rune anyway, down from +15%.
- **Volley 9 → 8:** pulls arrow below target, to 187.
- **Heavy Shot:** fine in-direction.

Still open:
- the casual sword turn 1;
- arrows reaching red only in boss fights;
- about 20% wasted reds;
- Heaven's Wrath is dead in arrow decks.

**Files** (all in `Design/Sim/c`):
- **Rulesets:** `lib/data.js`, with v2 the default; `{ruleset: 'v1'}` reads the history copies of v1.
- **Variants:** `lib/variants.js` holds v1, v2, v2c and my old package as c2.
- **New tracking** (`lib/engine.js`, `lib/sim.js`, `lib/pool.js`): first yellow, reds reached, reds wasted, and card damage by gauge level.
- **Report tables:** `report_v2.js`.
- **Builds tool:** `builds.js`, with `sweeps/v2_s1.js` and `sweeps/v2_s2.js`.
- **Outputs:** `out/report_v2_v2.md`, `out/report_v2_v2c.md`, `out/ev_v2.md`, `out/ev_v2c.md`, plus `base_`, `swaps_` and `altered_` JSON for v2 and v2c.
- **Rerun:** `node run_all.js base|swaps|altered v2`, then `node report_v2.js v2`.
