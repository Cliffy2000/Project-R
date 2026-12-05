# Fervor / chain draft (v1): simulation A (Monte Carlo, search player)

The main session saved this report, because the agent couldn't write report files. "v2" here is simulation A's own proposal (renamed to ov_propA_final.json, written out in full in proposed_propA/; its outputs are now out/*_propA.*); it is not a version of the Design/Draft files.

## Headline

- **v1 is badly lopsided:**
  - sword_wind deals 1776 per 3-turn wave;
  - arrow_lightning deals 634 and rune_lightning 639.

  That puts sword at 2.8 times the others: a 112% spread on waves and 102% on bosses.
- **The cause is red:**
  - sword_wind reaches red on turn 1 in 54% of waves, and by turn 2 in 100%, dealing 74% of its damage at red;
  - the arrow decks reach red by turn 3 in only 8% and 3% of waves, dealing 0% of their damage there.
- **Outliers:**
  - Iai Slash adds +23% to the sword deck by itself.
  - Also above the band: Cleave (+21%), Rune of Many (+20% in arrow_lightning), Discharge (+46% in rune_lightning) and Rune of Echo (+37% in rune_lightning).
  - Far under: Jab, Insight Rune and Tally Rune.
- **A's v2** makes 4 rule changes and 17 card changes:
  - waves: 804 / 789 / 786, a 2% spread;
  - bosses: 2920 / 2807 / 2695, an 8% spread;
  - the arrow decks reach red by turn 3 in 62 to 78% of waves;
  - the largest sword turn falls from 3161 to 828.
- **HP scale:** v2's output is ×1.36 the live game on waves and ×1.54 on bosses.

## Method

**Engine (engine.py)**
- A port of Combat.cs: draws, discards, buff timing, replays capped at 2, targeted draws, gainActions, and the live Combo rule.
- It adds fervor, chain, crits, vulnerable, red bonus hits, levelUp, onLevelUp, replaysAtRed and toHandOnFirstRed.
- Cards, decks and settings come from the JSON; formulas use a port of Formula.cs.

**Player (player.py)**
- Before each action, it searches every order of plays for the rest of the turn over the visible cards.
- That search uses expected values. Crits count at their average, and an unknown card drawn counts as 85% of an average action.
- Each line is scored as:
  - damage, capped at the HP left;
  - plus a value for the level carried into next turn (white 30, yellow 90 per remaining turn, up to 2 turns);
  - plus small values for a leftover +1-hit buff or a free sword card.
- It plays the first card of the best line, then searches again.
- It discards unplayed leftovers, spread across the wave.
- Grid-tuning those carry values moved results by under 3%.

**Interpretations**
- A red bonus hit:
  - comes before the card's own hits;
  - deals 75% of the first attack's formula plus flat buffs;
  - gains Combo but adds no fervor;
  - gets white, vulnerable and the normal crit chance, but not alwaysCrit or extra hits from buffs.
- Each replay's last hit crits.
- Buff extra hits apply to every attack step.
- Replays use the level the card was played at.
- Variant B drops to yellow (0 progress) after the whole card; red can be reached again in the same turn.
- Dragon Blade moves to the hand after the card that reached red, even over the hand size.
- Vulnerable stacks additively and boosts mage hits. Mage cards never get fervor bonuses.
- Discharge doesn't break the chain.

## 1. Live baseline

| deck | T1 | T2 | T3 | wave (p10–p90) | boss |
|---|---|---|---|---|---|
| arrow-lightning | 158 | 157 | 156 | 472 (410–558) | 1499 |
| rune-lightning | 246 | 218 | 230 | 693 (523–853) | 2143 |
| mean | 194 | | | 583 | 1821 |

Every live wave is cleared 100% of the time. Mean kill turns, arrow / rune:
- 100 HP: 1.00 / 1.00
- 150 HP: 1.74 / 1.24
- 200 HP: 1.82 / 1.34
- 400 HP boss: 3.08 / 2.39
- 500 HP boss: 3.85 / 2.85

The v1 scale factor, ×1.74 for waves and ×2.01 for bosses, can't be used. It averages the arrow decks' ×1.1 with sword's ×3.05.

## 2. Draft starters (v1)

| deck | T1 | T2 | T3 | wave (p10–p90) | boss |
|---|---|---|---|---|---|
| arrow_lightning | 193 | 207 | 233 | 634 (572–715) | 2400 |
| rune_lightning | 202 | 211 | 226 | 639 (559–726) | 2443 |
| sword_wind | 399 | 685 | 693 | 1776 (1414–2191) | 6112 |

Fervor at each turn's start (% none/white/yellow) and red reached:

| deck | T1 | T2 | T3 | red by T1/T2/T3 | boss: red ever (median first turn) | damage at red |
|---|---|---|---|---|---|---|
| arrow_lightning | 100/0/0 | 36/64/0 | 2/68/30 | 0/0/8% | 86% (T6) | 0% |
| rune_lightning | 100/0/0 | 53/47/0 | 11/78/11 | 0/0/3% | 89% (T6) | 0% |
| sword_wind | 100/0/0 | 0/4/96 | 0/0/100 | 54/100/100% | 100% (T1) | 74% |

## 3. Parity (v1)

Rules alone can't close the gap. With sword fervor at 1, sword is still 1.9 times the others. That's because the deck is 10 elf cards plus wind hits plus Iai Slash. About 30% of the arrow decks' damage is mage damage, which fervor never boosts. 86 rule-only variants found no spread below 44%.

## 4. Card values (v1)

**Method:** swap one copy of a basic card for the card under test, at the same deck position, so the shuffles match. The index is damage per action relative to the basic card.

**Bands:** common 0.85–1.15, uncommon 1.0–1.35, rare 1.15–1.6.

**Well above:**
- Iai Slash: +412 per wave (+23%), index 2.19.
- Cleave: +21% (1.57).
- Rune of Many: +20% in the arrow deck (2.89), +13% in the rune deck.
- Discharge: +46% in the rune deck (3.33).
- Rune of Echo: +37% in the rune deck, +11% in the arrow deck.
- Afterimage: +12% (1.66).
- Steady Aim in the rune deck: 1.63.
- Arrowstorm in the rune deck: 1.47.
- Volley: 1.47.
- Tailwind: 2.19.

**Well below:**
- Jab 0.29.
- Insight Rune and Tally Rune: almost never played.
- Spark 0.18 in the rune deck.
- Storm Call 0.72, Conductor 0.46, Heaven's Wrath in the arrow deck 0.95.
- Dragon Blade 1.10, Heavy Shot 1.11, Cross Slash 0.90.

## 5. Red rule (v1)

| deck | default | B | ratio | boss default | boss B | ratio | damage at red (default / B) |
|---|---|---|---|---|---|---|---|
| arrow_lightning | 634 | 634 | 1.00 | 2400 | 2400 | 1.00 | 0 / 0% |
| rune_lightning | 639 | 639 | 1.00 | 2443 | 2443 | 1.00 | 0 / 0% |
| sword_wind | 1776 | 1487 | 1.19 | 6112 | 5032 | 1.21 | 74 / 50% |

**Red is too strong under the default:**
- sword is at red in 85% of its turns;
- a red Slash averages 262 per play;
- single hits at red get 3.3 times their yellow damage.

Even under B, sword reaches red again within a turn, since 8 points is only 4 hits.

## 6. Single hits vs streams (damage per action, played alone)

| card | none | white | yellow | red v1 | red ÷ yellow | red, A's v2 | yellow + 1 hit |
|---|---|---|---|---|---|---|---|
| Longshot | 40 | 48 | 66 | 219 | 3.3 | 170 | 132 |
| Heavy Shot | 50 | 60 | 82 | 274 | 3.3 | 212 | 165 |
| Slash | 36 | 43 | 59 | 197 | 3.3 | 127 | 119 |
| Cleave | 45 | 54 | 74 | 246 | 3.3 | 119 | 148 |
| Twin Shot | 40 | 48 | 66 | 142 | 2.2 | 118 | 99 |
| Cross Slash | 44 | 53 | 73 | 157 | 2.2 | 106 | 109 |
| Volley | 45 | 54 | 74 | 109 | 1.5 | 98 | 89 |
| Blade Dance | 40 | 48 | 66 | 97 | 1.5 | 65 | 79 |
| Afterimage | 48 | 58 | 79 | 342 | 4.3 | 212 | 119 |

Below red, streams match or beat single hits, and they fill fervor 2 to 5 times faster. At red, single hits are worth 2 to 2.5 times streams. A +1-hit buff doubles a single-hit card.

## 7. Altered decks and spikes (v1)

| deck + added | wave | boss | turn p99 | turn max | turns ≥1000 | ≥2000 | biggest card |
|---|---|---|---|---|---|---|---|
| sword_wind | 1774 | 6133 | 1176 | 1475 | 9.3% | 0 | Slash 728 |
| + Dragon Blade | 1819 | 6179 | 1294 | 1539 | 15.8% | 0 | 728 |
| + Afterimage | 1961 | 6801 | 1408 | 1664 | 18.2% | 0 | Afterimage 960 |
| + 2 Cleave | 2232 | 7756 | 1916 | 2287 | 22.6% | 0.31% | Cleave 1862 |
| + Tailwind | 1748 | 5945 | 1176 | 1454 | 8.3% | 0 | 792 |
| + Iai Slash + Dragon Blade | 2298 | 7572 | 1572 | 1902 | 28.7% | 0 | Dragon Blade 972 |
| + 2 Cleave + Iai Slash | 2858 | 9688 | 2207 | 3161 | 39.5% | 2.7% | Cleave 2727 |
| arrow_lightning | 634 | 2406 | 345 | 513 | 0 | 0 | Volley 270 |
| + Arrowstorm / Heavy Shot | 643 / 637 | ~2450 | ~370 | ~530 | 0 | 0 | 300 |
| + extra lightning | 620–641 | 2304–2371 | ~310–330 | ~500 | 0 | 0 | 288 |
| rune_lightning | 639 | 2439 | 356 | 612 | 0 | 0 | Longshot 480 |
| + Rune of Echo | 846 | 3047 | 751 | 1155 | 0 | 0 | 984 |
| + Rune of Echo + Heaven's Wrath | 927 | 3148 | 1051 | 1770 | 1.6% | 0 | Heaven's Wrath 1740 |
| + Conductor + Discharge | 900 | 2939 | 1126 | 1938 | 1.2% | 0 | Discharge 1908 |

- **Cleave refund chains** give the biggest numbers. With Iai Slash's vulnerable at red, Cleave hit 2727 and one turn reached 3161.
- **Iai Slash into Dragon Blade:** +30% wave damage.
- **Tailwind with Blade Dance:** not a problem.
- **Lightning chains:** spiky only in rune decks, where Gather Rune feeds Combo.

## 8. Simulation A's proposal (v2)

**Rules**
1. Arrows fill 2 fervor points per hit, not 1. Otherwise the arrow decks, half mage, never reach red.
2. The yellow-to-red threshold goes from 8 to 12.
3. Red gives 1 bonus hit, not 2; the last hit still crits.
4. Adopt variant B. The default is +19 to 21% for sword only.

**Cards**
- **Swords:**
  - Slash 30, Pursuit 14, Blade Dance 12, Cross Slash 18, Afterimage 18;
  - Jab 24;
  - Iai Slash loses its vulnerable, and its upgrade becomes cost 0;
  - Cleave 56.
- **Runes and lightning:**
  - Gather Rune 6 Combo;
  - Discharge 4 per Combo;
  - Rune of Echo per 20 Combo;
  - Insight Rune costs 0 and gives 4 Combo;
  - Tally Rune costs 0;
  - Chain Lightning 20, Storm Call 15, Spark 10.
- **Wind:** Tailwind gives +1 hit to the next 2 elf attacks.

**Rerun**

| deck | T1 | T2 | T3 | wave | boss | red by T1/T2/T3 | damage at red |
|---|---|---|---|---|---|---|---|
| arrow_lightning | 201 | 276 | 327 | 804 | 2920 | 0/37/78% | 17% |
| rune_lightning | 208 | 278 | 304 | 789 | 2807 | 0/27/62% | 5% |
| sword_wind | 215 | 286 | 284 | 786 | 2695 | 37/100/100% | 34% |

- **Spread:** 2.3% on waves, 8% on bosses.
- **Back to the default red rule,** sword would be +15%.
- **Spikes:** the worst sword build peaks at 828. The biggest remaining spike is rune + Rune of Echo + Heaven's Wrath, at 2025.

**HP:** about ×1.3 on waves and ×1.45 on bosses.
- 100 / 150 / 175 / 200 become 130 / 195 / 230 / 260.
- The 400 and 500 bosses become 580 and 725.

At those values, the kill turns roughly match the live game.

**Not fixed yet:**
- Discharge in the rune deck: +15% even at 4 per Combo.
- Steady Aim in the rune deck.
- Volley and Rune of Many in the arrow deck.
- Lightning shop cards slightly weak.
- Conductor at cost 0 reached 4250-damage turns, so don't make it free.
