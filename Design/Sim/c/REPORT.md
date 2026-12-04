# Fervor / chain draft (v1): balance report, simulation C

This report was saved by the main session, because the agent couldn't write report files. The tables behind it are in out/ and the code is in this folder. "v2" here is simulation C's own proposal; it is not a version of the Design/Draft files.

**Methods**
- (a) An exact expected-value calculator: the same engine with each crit replaced by its exact expectation, rounding included.
- (b) Monte Carlo with four archetypes: 4,000 normal waves and 2,000 ten-turn boss fights per deck and archetype (800 and 300 for the expert).

There is no shop, relics or upgrades. Conclusions weight the typical player.

**Engine (lib/engine.js)**
- It follows Combat.cs for draws (refill to 6, the discard pile reshuffled into an empty draw pile), discards (3 per wave, each drawing a replacement) and buff timing (nextCard, uses, thisTurn, a card never buffing itself, extra hits on every attack step, replays capped at 2).
- The live decks use the live Combo rule; the draft adds the fervor, chain and crit rules.
- Card formulas are compiled from the JSON, so a new cards.json reruns as is.

**Archetypes** (each sees only its own hand)
- **Casual:** free cards first, then the biggest number shown; supports only with leftover actions; never discards.
- **Typical:** picks the best set of hand cards, then plays them in a fixed, sensible order:
  - setup and Iai Slash, then Combo supports;
  - then elf builders, draw and multi-hit cards;
  - then the lightning run, with chain readers late;
  - then Combo payoffs, with Discharge last.

  Next-card buffs go before their best target. Iai Slash's free card is the most expensive sword. It discards any card worth less than half a basic one, and it ignores fervor when ordering.
- **Red-chaser:**
  - plays builders first, by fervor per action;
  - holds Iai Slash until yellow;
  - plays big hits after it;
  - never plays Dragon Blade below red.
- **Expert:** a full search over play orders; a ceiling, not a target.

Clear rates and turns to kill come from cumulative damage against endless HP.

**Interpretations used**
1. A red bonus hit is 75% of the card's first-hit formula at play time. It has the card's keyword, gains Combo, can crit, and inherits Piercing Arrow's always-crit.
2. "The last hit crits" applies to each play, including each replay.
3. Replays keep the level the card was played at. Under variant B, red is spent after all the replays.
4. onLevelUp fires if one of the card's own hits raised the level. Iai Slash's level-up isn't a hit.
5. Dragon Blade moves to the hand even when the hand is full, and even if it triggered red itself (it's then already in the discard pile). That happens 0.8 times a wave.
6. Conductor extends the chain; Iai Slash and the runes pass through it; Gale breaks it.
7. Vulnerable applies to every hit, mage hits included.
8. Only elf attacks spend red (variant B).
9. Iai Slash's free card is the next sword-tagged card, which can be another Iai.

## Q1. Live baseline and HP scale

| live deck | player | T1/T2/T3 | per turn | wave (sd) | 10-turn boss |
|---|---|---|---|---|---|
| arrow-lightning | casual | 137/137/136 | 137 | 411 (31) | 1369 |
| arrow-lightning | typical | 148/147/147 | 147 | 441 (52) | 1464 |
| arrow-lightning | expert | 149/149/148 | 149 | 446 (52) | 1487 |
| rune-lightning | casual | 126/117/125 | 123 | 368 (16) | 1216 |
| rune-lightning | typical | 197/187/200 | 195 | 584 (108) | 1920 |
| rune-lightning | expert | 220/204/216 | 213 | 640 (107) | 2111 |

The typical player clears 100% of everything at live HP. Mean turns to kill:

| typical | 200 HP wave | boss 500 |
|---|---|---|
| arrow-lightning | 1.86 | 3.88 |
| rune-lightning | 1.69 | 3.17 |

**v1 as written: no single scale factor works.** Measured against the live typical means (513 per wave, 1,692 per boss):
- **Per deck:** arrow ×1.14, rune ×1.16, sword ×2.96.
- **Averaged:** ×1.76 for waves, ×2.06 for bosses.
- **Matching kill-turn curves:** ×1.33 for waves, ×1.43 for bosses. But then sword_wind kills every wave in 1.3 to 1.7 turns.

**C's v2:** by mean damage, ×1.58 for waves and ×1.64 for bosses; by kill-turn curves, ×1.45 for waves and ×1.65 for bosses. **Use ×1.45 for waves, ×1.65 for bosses.**

| location | live HP | v2 HP |
|---|---|---|
| Pinewood | 100/150/200, boss 500 | 145/220/290, boss 825 |
| Meadow, Old Ruins | 100/175, boss 400 | 145/255, boss 660 |

Tier 2 uses the same HP as tier 1 in the data.

## Q2. Draft starters by archetype (v1)

Cells are means, with the sd in brackets; level shares are none/white/yellow/red.

| deck | player | T1 | T2 | T3 | wave | level at T2 start | level at T3 start | red at T1/T2/T3 | boss |
|---|---|---|---|---|---|---|---|---|---|
| arrow_lightning | casual | 170 | 181 | 198 | 549 | 51/49/0/0 | 14/75/12/0 | 0/0/1% | 2246 |
| arrow_lightning | typical | 182 (25) | 193 (26) | 211 (42) | 586 | 50/50/0/0 | 12/75/14/0 | 0/0/2% | 2348 |
| arrow_lightning | red-chaser | 183 | 193 | 212 | 588 | 49/51/0/0 | 11/73/16/0 | 0/0/2% | 2356 |
| arrow_lightning | expert | 191 | 196 | 215 | 601 | 51/49/0/0 | 14/73/14/0 | 0/0/2% | 2389 |
| rune_lightning | casual | 157 | 159 | 173 | 489 | 64/36/0/0 | 23/77/0/0 | 0/0/0 | 1957 |
| rune_lightning | typical | 191 (42) | 194 (40) | 210 (50) | 595 | 62/38/0/0 | 24/70/5/0 | 0/0/2% | 2326 |
| rune_lightning | red-chaser | 192 | 195 | 210 | 597 | 59/41/0/0 | 21/72/7/0 | 0/0/2% | 2341 |
| rune_lightning | expert | 197 | 196 | 216 | 610 | 61/39/0/0 | 23/71/6/0 | 0/0/2% | 2387 |
| sword_wind | casual | 175 | 336 | 373 | 884 | 3/33/64/0 | 0/0/100/0 | 11/85/91% | 3528 |
| sword_wind | typical | 300 (164) | 605 (247) | 615 (248) | 1520 | 0/9/91/0 | 0/0/100/0 | 37/100/100% | 5801 |
| sword_wind | red-chaser | 255 | 602 | 617 | 1475 | 0/7/93/0 | 0/0/100/0 | 34/100/100% | 5761 |
| sword_wind | expert | 347 | 615 | 643 | 1605 | 0/8/92/0 | 0/0/100/0 | 44/100/100% | 5985 |

Mean turns to kill at the suggested HP, for the typical player (every deck clears 100%):

| deck | 145 | 220 | 255 | 290 | boss 660 | boss 825 |
|---|---|---|---|---|---|---|
| arrow_lightning | 1.06 | 1.90 | 2.00 | 2.00 | 3.91 | 4.61 |
| rune_lightning | 1.04 | 1.81 | 1.89 | 1.99 | 3.87 | 4.59 |
| sword_wind | 1.00 | 1.51 | 1.60 | 1.67 | 2.09 | 2.40 |

**Why the decks split:**
- Arrows fill fervor at 1 point per hit and lose their progress every turn, so the arrow decks sit at none or white.
- Swords fill at 2 per hit, plus wind's extra hits and Iai Slash's level-up, so they end turn 1 at yellow 91% of the time.
- Yellow carries over, so turn 2 needs only 4 sword hits to reach red, and red then lasts the whole turn.
- So half of the typical player's elf plays are at red.

## Q3. Parity (wave mean)

| player | v1 AL/RL/SW | v1 spread | C's v2 AL/RL/SW | v2 spread | v1 boss spread | v2 boss spread |
|---|---|---|---|---|---|---|
| casual | 549/489/884 | 81% | 747/644/672 | 16% | 80% | 10% |
| typical | 586/595/1520 | 159% | 778/783/864 | 11% | 149% | 10% |
| red-chaser | 588/597/1475 | 151% | 785/792/813 | 4% | 146% | 5% |
| expert | 601/610/1605 | 167% | 797/812/927 | 16% | 151% | 12% |

**Where the v1 gap comes from** (typical sword_wind, adding each layer in turn):
1. With no fervor and no vulnerable, it deals 563. The other two decks deal 540 and 567.
2. Iai Slash's +50% brings it to 672.
3. White brings it to 759.
4. Yellow's crits bring it to 949.
5. Red's last-hit crit brings it to 1,127.
6. Red's two bonus hits bring it to 1,520.

The arrow decks gain only 7% from all of fervor.

## Q4. Card values

**Exact EV, damage per action at none/white/yellow/red (v1):**
- **Commons:**
  - Longshot 40/48/66/219; Twin Shot 40/48/66/143; Volley 45/53/73/108.
  - Slash 36/43/59/197; Pursuit 36/42/59/127; Blade Dance 40/48/66/96.
  - Spark 16 plus a draw; Chain Lightning 18/36/54/72 at chain 0 to 3; Thunderbolt 24 plus 1 per Combo; Static Charge 30.
  - Gale 28 plus a hit; Cutting Wind 38.
- **Uncommons:** Piercing Arrow 50/60/60/104; Heavy Shot 50/60/83/274; Cross Slash 44/52/72/155; Cleave 45/54/74/246 (doubled with its refund); Storm Call 36.
- **Rares:** Afterimage 48/56/78/339; Dragon Blade 45/54/74/132.

Lightning never gets the bonus, so at white and yellow it is worth 16 to 36 per action, against 48 to 66 for the elf commons.

**Swap tests:** one Longshot (arrow and rune decks) or one Slash (sword_wind) is replaced by the card under test. Typical player, 4,000 waves on common seeds, standard error 1 to 8 damage.

| card | v1 | C's v2 | verdict |
|---|---|---|---|
| Discharge (U) | rune +30%, arrow +1% | rune +15%, arrow −1% | far above in v1; still high in the rune deck in v2 |
| Iai Slash (U) | +20% | +9% | far above in v1 |
| Cleave (U) | +15% (red-chaser +19%) | +10% (+16%) | above in v1; top of the band in v2 |
| Rune of Echo (R) | +15% | +15% | in band, but spiky |
| Heaven's Wrath (R) | rune +15%, arrow −1% | +11% / −1% | dead in the arrow deck |
| Rune of Many (U) | +11% | +8% | ok |
| Afterimage (R) | +10% | +9% | ok |
| Volley (C) | +9% | +5% | above the common band in v1 |
| Dragon Blade (R) | +2% | +7% | below the rare band in v1 |
| Arrowstorm (R) | +0.5% | +11% | below the rare band in v1 |
| Conductor (R) | +2% / −1% | +2% / +3% | below the rare band |
| Storm Call (U) | −1% / −3% | +1% / −1% | only common level |
| Tally Rune (U) | −1.5% | +5.5% | dead in v1 |
| Insight Rune (C) | −2% | +4% | dead in v1 |
| Tailwind (U) | −3% | +3% | low |
| Cross Slash (U) | −1.5% | +1% | common level |
| Updraft / Gale / Cutting Wind / Jab (C) | −6 / −6 / −7 / −5% | −2 / +1 / −1 / −2% | weak in v1, since red multiplies only elf cards |
| Spark / Chain Lightning / Thunderbolt (C) | −1 to −3% | −2 to −4% | slightly weak |
| Longshot in sword_wind | +1% | +9% | in v2, arrows out-hit swords |

## Q5. Red rule, default vs variant B (v1)

| deck | player | default wave | B wave | ratio | default boss | B boss | ratio |
|---|---|---|---|---|---|---|---|
| sword_wind | casual | 884 | 809 | 1.09 | 3528 | 3091 | 1.14 |
| sword_wind | typical | 1520 | 1219 | 1.25 | 5801 | 4460 | 1.30 |
| sword_wind | red-chaser | 1475 | 1175 | 1.25 | 5761 | 4411 | 1.31 |

The arrow and rune decks show a ratio of 1.00, because they almost never reach red.

**Under the default rule:**
- 50% of the typical player's elf plays are at red.
- Red turns deal 610, against 300 on turn 1.

**Red is too strong:**
- Even under B, sword_wind is still about twice the other decks.
- With both bonus hits removed, it's still 1.9 times.

## Q6. Big hits vs streams (exact EV, damage per action, v1)

| card | kind | none | white | yellow | red | red, vulnerable 50% | red + 1 hit | fervor pts per action |
|---|---|---|---|---|---|---|---|---|
| Longshot | big | 40 | 48 | 66 | 219 | 329 | 285 | 1 |
| Slash | big | 36 | 43 | 59 | 197 | 295 | 256 | 2 |
| Heavy Shot | big | 50 | 60 | 83 | 274 | 411 | 356 | 0.5 |
| Cleave | big | 45 | 54 | 74 | 246 | 369 | 321 | 1 |
| Dragon Blade | 3 hits | 45 | 54 | 74 | 132 | 197 | 156 | 3 |
| Twin Shot | stream | 40 | 48 | 66 | 143 | 214 | 176 | 2 |
| Cross Slash | stream | 44 | 52 | 72 | 155 | 234 | 191 | 4 |
| Pursuit | stream | 36 | 42 | 59 | 127 | 191 | 157 | 4 |
| Afterimage | replays | 48 | 56 | 78 | 339 | 512 | 417 | 4 |
| Volley | stream | 45 | 53 | 73 | 108 | 162 | 122 | 2.5 |
| Blade Dance | stream | 40 | 48 | 66 | 96 | 143 | 109 | 5 |

**Red multipliers, v1 then C's v2:**
- a single big hit: ×5.5, then ×4.2;
- a 2-hit card: ×3.5, then ×2.9;
- a 5-hit card: ×2.4, then ×2.1;
- Afterimage: ×7.1.

Below red, every card gets ×1.2 at white and ×1.65 at yellow, whatever its shape.

**Spike sequences (EV):**
- Iai Slash, then a free Cleave at yellow: 738.
- Rune of Echo, then Heavy Shot at red with 30 Combo: 1,643 for 2 actions.

## Q7. Altered decks and spikes (typical; tables in out/report_altered_v1.md and _v2.md)

In the table, "turns ≥1000" counts normal waves and boss turns together.

| deck | v1 vs starter | v1 turn p99 / max | v1 turns ≥1000 | C's v2 vs starter | v2 turn p99 / max |
|---|---|---|---|---|---|
| sword_wind | – | 1131 / 1398 | 6.2% | – | 495 / 661 |
| + Dragon Blade | +2% | 1238 / 1604 | 10.2% | +6% | 563 / 768 |
| + Afterimage | +8% | 1374 / 1665 | 14.9% | +6% | 594 / 829 |
| + 2 Cleave | +17% (red-chaser +25%) | 1820 / 2313 | 18.1% | +12% | 614 / 837 |
| + 2 Cleave + Tailwind | +17% | 1838 / 2868 | 17.0% | +16% | 650 / 946 |
| + Dragon Blade, Afterimage, Iai | +37% | 1615 / 2318 | 29.0% | +22% | 667 / 902 |
| + Tailwind (and Blade Dance) | −1 to −2% | 1135 / 1446 | 5% | +2 to +3% | 500 / 692 |
| arrow + Arrowstorm / + Heavy Shot | 0 / +1% | 471 max | 0 | +9 / +5% | 645 / 795 |
| arrow + 2 Chain Lightning / Storm Call / Conductor / Discharge | −2 to +1% | <520 | 0 | −6 to 0% | <960 |
| lightning-heavy | +8% | 513 max | 0 | 0% | 846 / 978 |
| arrow + Conductor + Discharge + Heaven's Wrath | −1% | 510 max | 0 | −4% | 540 / 954 |
| rune + Rune of Echo | +10% | 568 / 872 | 0 | +9% | 888 / 1815 |
| rune + Echo + Heavy Shot | +15% | 768 / 1692 | 0.2% | +14% | 951 / 2109 |
| rune + Echo + Heaven's Wrath | +25% | 1051 / 1770 | 1.1% | +20% | 1266 / 4008 (≥1000 on 2.1% of turns) |

The lightning-heavy deck swaps 2 Longshot for Chain Lightning and Twin Shot for Storm Call, and adds Conductor and Discharge. The other rows add cards to the 15-card starter.

**Spikes:**
- **Cleave refund chains (v1):** 0.7 refunds a wave. The best Cleave plays were 1,578, and 2,206 with Tailwind.
- **Iai Slash into Dragon Blade:** EV 394; the best play was 735 (877 for the expert).
- **Tailwind with Blade Dance at red:** not a spike (best 519).
- **Long chains into Discharge or Heaven's Wrath in the arrow decks:** these never spike. The best plays were 216 and 120.
- **The one real spike left in C's v2:** Rune of Echo with Heaven's Wrath in the rune deck, up to 3,966 in one play. Heaven's Wrath at 4 per Combo, instead of 5, cuts turns of 1,000 or more from 2.0% to 1.3%.

## Q8. Simulation C's recommendations (its "v2", defined in lib/variants.js)

**Rules**
1. **Red is a one-card finisher.** The first elf attack at red spends it, and the gauge drops to none. If it isn't spent, red drops to yellow at turn end.
2. **Progress is no longer cleared at turn end.**
3. **The thresholds 6/6/8 become 4/4/6.**
4. **One red bonus hit, not two.**
5. **White and yellow bonuses also apply to mage attacks.**

**Cards**
6. **Swords about 20% lower:** Slash 30, Jab 18, Pursuit 14, Blade Dance 13, Cross Slash 20, Afterimage 19.
7. **Iai Slash's vulnerable goes from 0.5 to 0.25.**
8. **Cleave drops to 54.**
9. **Discharge gives 5 per Combo, not 6.**
10. **Arrowstorm deals 16 and repeats once per 4 Combo.**
11. **Piercing Arrow rises to 12.**
12. **Storm Call rises to 18.**
13. **Conductor gives 5 Combo.**
14. **Spark rises to 10, Chain Lightning to 20.**
15. **Insight Rune costs 0 and gives 3 Combo.**
16. **Tally Rune costs 0.**

**Rerun (typical)**

| deck | v1 wave | v2 wave | v1 boss | v2 boss | red by T3 | red turn / other turn |
|---|---|---|---|---|---|---|
| arrow_lightning | 586 | 778 | 2348 | 2646 | 2% → 76% | 1.40 |
| rune_lightning | 595 | 783 | 2326 | 2748 | 2% → 46% | 1.26 |
| sword_wind | 1520 | 864 | 5801 | 2916 | 100% → 100% | 1.48 |

**Ablation: each change undone on its own from C's v2** (sweeps/s10_ablation.js)

| undone | AL / RL / SW | wave spread | boss spread |
|---|---|---|---|
| nothing (C's v2) | 779 / 783 / 864 | 11% | 10% |
| red lasts the turn | 839 / 797 / 1110 | 39% | 23% |
| a spent red drops to yellow, not none | 791 / 789 / 990 | 25% | 10% |
| progress cleared each turn | 731 / 762 / 860 | 18% | 9% |
| thresholds back to 6/6/8 | 661 / 664 / 788 | 19% | 7% |
| two red bonus hits | 820 / 799 / 930 | 16% | 13% |
| no mage bonus | 733 / 703 / 817 | 16% | 13% |
| Iai Slash back to 50% | 779 / 783 / 954 | 22% | 21% |
| sword numbers back to v1 | 779 / 783 / 1023 | 31% | 30% |

**Still open:**
- Discharge is still +15% in the rune deck.
- Conductor and Storm Call are still low.
- The Echo + Heaven's Wrath spike.
- The casual rune deck trails.
- The casual model never plays Iai Slash or Tailwind.

## Rerunning

- **Exact EV tables:** `node ev_report.js <variant>`.
- **Monte Carlo:** `node run_all.js base|swaps|altered <variant>`, then the report_*.js scripts.
- **Parameter sweeps:** `node sweep.js sweeps/sN.js [n] [players]`.
- **Single checks:** `echo_test.js`, `quick.js` and `trace.js`.
- **New card data:** variants can point to another cards file or keywords file.
