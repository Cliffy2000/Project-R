# Fervor / chain draft (v1): balance report, simulation B (search planner)

The main session saved this report, because the agent couldn't write report files. The raw results and generated tables are in results/.

## Method

**Engine (engine.js)**
- It reads the draft or the live cards.json and keywords.json, plus combat_settings.json.
- It follows Combat.cs:
  - draws stop at a hand of 6, and the discard pile is reshuffled in when the draw pile runs out;
  - nextCard buffs carry across turns until they're used or the wave ends;
  - a card never buffs itself;
  - replays are capped at 2;
  - extra hits go on every attack step of a card.

**Planner (planner.js)**
- Each turn is searched exhaustively over the order of plays:
  - crits count at their exact expected value;
  - draws during the turn are enumerated exactly;
  - results are memoized, at 700 to 2,300 nodes a turn.
- The fervor level and the nextCard buffs a turn leaves behind are scored from value tables, fitted by simulation for 1, 2 and 3+ turns left.
- Discards happen at turn start, chosen by the same search. They're used freely while the discards left outnumber the turns left. Otherwise a discard must gain more than 10 damage (20 on a boss).

**Naive player:** it plays whatever deals the most damage now, plays supports last, and never discards.

**Samples:** 3,000 three-turn waves and 800 ten-turn bosses per configuration, and 3,000 waves per card swap. The standard error of a wave mean is 1 to 5.

**Rerunning:** `node run.js <experiment>`, then `node analyze.js <experiment>`. Patches to the data live in experiments.js.

**Interpretations**
1. Fervor bonuses apply only to elf attack cards, and appliesTo elf means elf attacks. Vulnerable multiplies every hit, mage hits included. The draft's Combo has no penalty for switching keywords.
2. A red bonus hit is 75% of the first attack step's formula, worked out again before each hit.
   - It crits at the yellow chance.
   - It doesn't inherit Piercing Arrow's always-crit.
   - It gains Combo.
   - Every replay gets its own bonus hits and last-hit crit.
   - A card's level is fixed for all its replays.
3. onLevelUp checks the hits of the current play. Extra hits also land on Pursuit's level-up hit.
4. Dragon Blade comes to the hand even when the hand is full, including from the discard pile.
5. Iai Slash's level-up clears progress.
6. The players maximise expected damage, not the chance to kill.
7. Tier 1 and tier 2 have the same HP in locations.json.

## 1. Baseline: live starters under the live rules

| deck | policy | T1/T2/T3 | per turn | wave (sd) | 10-turn boss |
|---|---|---|---|---|---|
| arrow-lightning | planner | 184/159/155 | 166 | 498 (66) | 1554 |
| arrow-lightning | naive | 137/137/137 | 137 | 411 (30) | 1370 |
| rune-lightning | planner | 296/227/208 | 244 | 731 (116) | 2217 |
| rune-lightning | naive | 118/114/118 | 117 | 350 (18) | 1163 |

Every live wave is cleared 100% of the time.
- **Arrow kills 200 HP** in 1.5 turns (planner) or 2.0 (naive).
- **Arrow kills a 500 HP boss** in 3.8 or 4.0 turns.

The live rune ceiling is one line: Chain Lightning, Gather Rune, Chain Lightning, Rune of Many, then a 7-hit Thunderbolt, for 354.

**Scale factor** (matching mean kill turns; scale.js):
- **The current draft:**
  - naive play gives ×1.27 to 1.30;
  - the arrow planner gives ×1.15;
  - the current sword starter needs ×2.2 to 3.0.
- **The final package:** ×1.32 to 1.41 for waves, ×1.44 to 1.55 for bosses.

**Suggested: ×1.35 waves, ×1.5 bosses.**

| locations | v2 HP |
|---|---|
| Pinewood, North Plains, Frost, Keep | 140/200/270, boss 750 |
| Meadow, Old Ruins, Dunes, Highlands, Ember | 140/240, boss 600 |

## 2. Draft starters, v1

The first-red column gives the share of waves first reaching red on turn 1, 2 or 3, or never.

| deck | policy | T1 | T2 | T3 | wave | start level T2 / T3 (none/white/yellow %) | red T1/T2/T3 | first red T1/T2/T3/never | boss |
|---|---|---|---|---|---|---|---|---|---|
| arrow | planner | 201 (23) | 213 (28) | 241 (51) | 655 | 24/76/0 · 1/52/47 | 0/0/12% | 0/0/12/88 | 2468 |
| arrow | naive | 171 | 181 | 199 | 552 | 51/49/0 · 14/74/12 | never | – | 2244 |
| rune | planner | 223 | 214 | 226 | 663 | 42/58/0 · 12/70/18 | 0/0/2% | 0/0/2/98 | 2522 |
| rune | naive | 150 | 155 | 164 | 469 | 64/36/0 · 24/76/0 | never | – | 1900 |
| sword | planner | 505 (273) | 603 (298) | 703 (263) | 1811 | 0/1/99 · 0/0/100 | 64/92/100% | 64/36/0/0 | 6291 |
| sword | naive | 176 | 345 | 377 | 898 | 2/32/66 · 0/0/100 | 11/87/92% | 11/79/10/0 | 3546 |

**HP each deck clears 90% of the time in 3 turns** (planner / naive):
- arrow: 594 / 500;
- rune: 574 / 427;
- sword: 1477 / 684.

## 3. Parity and skill gap

- **Planner spread:** 177%.
- **Naive spread:** 91%.
- **Skill gap** (planner ÷ naive): arrow 1.19, rune 1.41, sword 2.02. On the live cards it's arrow 1.21, rune 2.09.
- **Discards** are worth 8 to 9% everywhere.

**Planner waves as each fervor bonus is added:**

| bonuses on | arrow | rune | sword |
|---|---|---|---|
| none | 593 | 632 | 758 |
| + white | 626 | 650 | 869 |
| + yellow | 658 | 657 | 1098 |
| + red (all of v1) | 658 | 657 | 1820 |

With no fervor at all, naive play is even: 504 / 445 / 484. Most of sword's remaining raw edge at the ceiling is Iai Slash: without it, sword drops from 1820 to 1226.

## 4. Card values

**Method:** one copy of the deck's plain card (Longshot 40, or Slash 36) is swapped for the card under test. eq is the damage a plain copy would need to match the same wave total.

**Bands:** common 32 to 48, uncommon 44 to 60, rare 50 to 70.

**v1**
- **Above the band:**
  - Discharge: 140 in the rune deck (+62% wave).
  - Rune of Echo 85 / 113; Rune of Many 117 / 65.
  - Iai Slash, second copy: 85.
  - Cleave 74; Volley 73; Steady Aim 67 in the rune deck; Gather Rune 62.
- **Below the band:**
  - Thunderbolt 17 / 34; Spark 20 / 26; Insight Rune 19 / 28. A draw is worth almost nothing with 6 cards in hand and 4 actions.
  - Tally Rune 19; Storm Call 19; Heaven's Wrath 22 in the arrow deck.
  - Dragon Blade 43.
  - Every sword card that isn't a payoff sits below Slash, since Slash at red deals 197.

**After the final package (R3)**
- **Fixed:** Cleave 53, Dragon Blade 55, Afterimage 50, Iai Slash 44, Tailwind 44, Rune of Echo 60 in the arrow deck, lightning commons about 40 in the rune deck.
- **Still high:** Rune of Many 97 in the arrow deck; Volley 75; Rune of Echo 99 in the rune deck; Steady Aim 67 in the rune deck.
- **Still low (23 to 30):** Spark, Tally Rune, Storm Call, Heaven's Wrath in the arrow deck, Updraft, Jab, Cutting Wind.

## 5. Red rule, default vs variant B

- **v1 sword:** default 1811 against B 1531, so the default is 18% stronger on waves and 22% on bosses.
- **Arrow and rune:** identical under both rules.
- **Red is too strong under either rule:** a one-hit card at red is ×5.5, sword reaches red in over 90% of turns 2 and 3, and under B sword is still 2.3 times arrow.
- **After the fix:** B costs only 2%. Keep the default.

## 6. Single big hits vs streams

Damage per action at each level, with red under v1 and then under the final package:

| card | none | white | yellow | red v1 | red final | fervor pts per action (v1) |
|---|---|---|---|---|---|---|
| Longshot | 40 | 48 | 66 | 219 | 120 | 1 |
| Heavy Shot | 50 | 60 | 83 | 274 | 150 | 0.5 |
| Slash | 36 | 43 | 59 | 197 | 102 | 2 |
| Cleave | 45 | 54 | 74 | 246 | 135 | 1 |
| Twin Shot | 40 | 48 | 66 | 143 | 93 | 2 |
| Cross Slash | 44 | 52 | 72 | 155 | 102 | 4 |
| Volley | 45 | 53 | 73 | 108 | 86 | 2.5 |
| Blade Dance | 40 | 48 | 66 | 96 | 77 | 5 |
| Afterimage | 48 | 56 | 78 | 339 | 222 | 4 |

- **Below red, the two kinds are equal per action** (within 15%), but streams fill fervor 2.5 to 5 times faster.
- **Red multipliers:** v1 gives single hits ×5.5, 2-hit cards ×3.5 and 5-hit cards ×2.4. The final package gives ×3.0, ×2.3 and ×1.9.
- **Piercing Arrow** gains nothing at yellow or red.

## 7. Altered decks and spikes

Planner waves. The starters average 655 / 663 / 1811 in v1, and 698 / 749 / 790 after the final package.

**Sword**

| added | v1 wave | v1 max turn | final wave | final max turn |
|---|---|---|---|---|
| Dragon Blade | 1863 | 1575 | 893 | 772 |
| Afterimage | 2021 | 2045 | 863 | 690 |
| 2 Cleave | 2341 | 2662 | 920 | 1007 |
| Tailwind | 1791 | – | 845 | – |

**Arrow** (Arrowstorm, Heavy Shot, more lightning, Conductor, Discharge): 638 to 664 in v1, 693 to 716 after the package. These decks never spike; the best turn is 298 to 368.

**Rune**

| added | v1 wave | v1 max | final wave | final max |
|---|---|---|---|---|
| Rune of Echo | 896 | 1807 | 934 | 869 |
| Rune of Echo + Heaven's Wrath | 1020 | 1770 | 960 | 1770 |
| 2 Rune of Echo | 1108 | 1915 | 1079 | 1476 |
| Conductor + Discharge | 983 | 1938 | 770 | 528 |

**Degenerate lines**
- **Multi-hit Discharge:** Gather Rune, Gather Rune, Conductor, Static Charge, Rune of Many, Discharge. Each extra hit reads the growing Combo again, for up to 2,445.
- **Rune of Echo with Rune of Many,** on Thunderbolt or Heaven's Wrath: up to 1,807.
- **Iai Slash into Cleave at red:** 2,662.
- **Iai Slash into Dragon Blade:** 1,575.
- **Tailwind with Blade Dance at red:** not degenerate.
- **Lightning chains in the arrow deck:** these never spike (best 306).

## 8. Simulation B's recommendations

**Rules and starter cards (R1)**

| change | reason |
|---|---|
| Sword fervor 2 → 1 per hit | Sword decks land 1.5 to 2 times the elf hits; they were at red in over 90% of turns |
| Red: 2 bonus hits → 0, keeping the last-hit crit | ×5.5 on single hits; +722 per sword wave |
| Thresholds 6/6/8 → 5/5/7 | Arrows reach yellow by turn 2 (90%) and red by turn 3 (33%) |
| Iai Slash: no free sword card; vulnerable 50% → 25% | Three payoffs on a 1-cost uncommon |
| Gale 14 → 10 | It was about 64 per action |
| Slash 36 → 34 | A parity nudge |

**R1 rerun**
- **Planner waves:** 702 / 707 / 790, a 12.5% spread.
- **Naive waves:** 587 / 489 / 528.
- **Bosses:** 2660 / 2651 / 2945.

**Card fixes on top (R3)**
- **Thunderbolt 30, Chain Lightning 22, Spark 11:** the planner was skipping them.
- **Discharge 5 per Combo, and it ignores extra hits:** extra hits turned it into a multi-hit nuke.
- **Rune of Echo per 20 Combo:** it drove the 1,800 rune turns.
- **Cleave 70:** +39% wave with 2 copies.
- **Dragon Blade 40:** it was below the rare band.
- **Storm Call 16, Insight Rune 10, Tally Rune 3, Cutting Wind 44:** they were too low.

**Withdrawn after testing:**
- Volley 16 and Rune of Many per 8, which cut the arrow and rune starters.
- Conductor 5, which fed the Discharge spike.

**Final rerun**

| | arrow | rune | sword | spread |
|---|---|---|---|---|
| wave, planner | 698 | 749 | 790 | 13% |
| wave, naive | 598 | 514 | 532 | 16% |
| boss | 2676 | 2769 | 2947 | 10% |
| skill gap | 1.17 | 1.46 | 1.49 | |

**Untested next steps:**
- Rune of Echo replays capped at 1.
- Rune of Many per 7.
- Heaven's Wrath ignoring extra hits.
