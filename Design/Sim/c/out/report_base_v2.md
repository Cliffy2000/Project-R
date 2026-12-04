# Monte Carlo tables (v2)

## Q1. Live baseline (live rules and cards)

| deck | player | T1 | T2 | T3 | per turn | 3-turn wave (sd) | 10-turn boss |
|---|---|---|---|---|---|---|---|
| arrow-lightning | casual | 137 | 137 | 136 | 137 | 411 (31) | 1369 |
| arrow-lightning | typical | 148 | 147 | 147 | 147 | 441 (52) | 1464 |
| arrow-lightning | expert | 149 | 149 | 148 | 149 | 446 (52) | 1487 |
| rune-lightning | casual | 126 | 117 | 125 | 123 | 368 (16) | 1216 |
| rune-lightning | typical | 197 | 187 | 200 | 195 | 584 (108) | 1920 |
| rune-lightning | expert | 220 | 204 | 216 | 213 | 640 (107) | 2111 |

Live typical player against the live tier-1 HP (clear rate; mean turns to kill when cleared):

| deck | 100 HP | 150 HP | 175 HP | 200 HP | boss 400 | boss 500 |
|---|---|---|---|---|---|---|
| arrow-lightning | 100%, 1.00 | 100%, 1.81 | 100%, 1.83 | 100%, 1.86 | 100%, 3.21 | 100%, 3.88 |
| rune-lightning | 100%, 1.00 | 100%, 1.39 | 100%, 1.51 | 100%, 1.69 | 100%, 2.62 | 100%, 3.17 |

## HP scale factor (typical player)

Live typical mean: 513 per 3-turn wave (arrow-lightning 441, rune-lightning 584), 1692 per 10-turn boss fight.

Draft typical mean: 808 per wave (arrow_lightning 778, rune_lightning 783, sword_wind 864), 2770 per boss fight.

k from mean damage: waves x1.58, bosses x1.64. k from matching kill-by-turn curves: waves x1.45, bosses x1.65.

Per deck (wave / boss): arrow_lightning x1.52 / x1.56; rune_lightning x1.53 / x1.62; sword_wind x1.68 / x1.72.

Suggested: waves x1.45, bosses x1.65. Tier 1 (Pinewood 100/150/200/boss 500, Meadow/Old Ruins 100/175/boss 400) -> 145/220/290/boss 825 and 145/255/boss 660. Tier 2 has the same HP as tier 1 in locations.json, so the same scaled numbers apply.

## Q2. Draft starters by archetype (normal 3-turn waves)

Damage per turn: mean (sd) [p10-p90]. Level at turn start: share none/white/yellow/red. Red: share of waves where red is reached in that turn.

### arrow_lightning

| player | T1 | T2 | T3 | wave | lvl@T2 start | lvl@T3 start | red T1/T2/T3 | first red T1/T2/T3/never | boss 10 turns |
|---|---|---|---|---|---|---|---|---|---|
| casual | 183 (28) [142-224] | 237 (49) [184-306] | 326 (72) [228-420] | 747 | 18/65/17/0 | 0/5/95/0 | 0%/3%/90% | 0%/3%/90%/7% | 2538 |
| typical | 193 (27) [157-224] | 247 (59) [187-328] | 338 (79) [228-435] | 778 | 24/56/20/0 | 0/12/88/0 | 0%/3%/73% | 0%/3%/72%/24% | 2646 |
| red | 192 (27) [156-224] | 249 (59) [188-333] | 344 (77) [237-436] | 785 | 18/62/20/0 | 0/7/93/0 | 0%/4%/78% | 0%/4%/77%/20% | 2660 |
| expert | 199 (24) [166-234] | 250 (61) [188-328] | 347 (82) [234-457] | 797 | 26/54/20/0 | 0/15/85/0 | 0%/3%/62% | 0%/3%/62%/36% | 2745 |

### rune_lightning

| player | T1 | T2 | T3 | wave | lvl@T2 start | lvl@T3 start | red T1/T2/T3 | first red T1/T2/T3/never | boss 10 turns |
|---|---|---|---|---|---|---|---|---|---|
| casual | 167 (17) [144-187] | 208 (46) [160-270] | 270 (64) [189-357] | 644 | 45/44/11/0 | 0/19/80/0 | 0%/0%/39% | 0%/0%/39%/61% | 2312 |
| typical | 203 (45) [160-272] | 256 (83) [184-363] | 325 (93) [216-444] | 783 | 39/36/25/0 | 3/18/80/0 | 0%/3%/44% | 0%/3%/43%/54% | 2748 |
| red | 203 (45) [158-272] | 259 (85) [184-378] | 330 (93) [222-447] | 792 | 35/40/26/0 | 1/13/86/0 | 0%/3%/46% | 0%/3%/46%/51% | 2775 |
| expert | 208 (44) [165-272] | 259 (82) [184-372] | 344 (92) [234-471] | 812 | 35/40/25/0 | 3/15/83/0 | 0%/2%/41% | 0%/2%/40%/57% | 2868 |

### sword_wind

| player | T1 | T2 | T3 | wave | lvl@T2 start | lvl@T3 start | red T1/T2/T3 | first red T1/T2/T3/never | boss 10 turns |
|---|---|---|---|---|---|---|---|---|---|
| casual | 197 (54) [134-270] | 233 (65) [142-313] | 242 (51) [171-306] | 672 | 37/8/55/0 | 25/43/31/0 | 49%/70%/88% | 49%/51%/0%/0% | 2310 |
| typical | 269 (82) [176-383] | 292 (71) [194-379] | 302 (73) [205-395] | 864 | 42/4/55/0 | 45/6/49/0 | 76%/86%/90% | 76%/24%/0%/0% | 2916 |
| red | 236 (48) [171-298] | 293 (62) [211-372] | 284 (63) [199-365] | 813 | 28/7/65/0 | 43/7/50/0 | 72%/90%/89% | 72%/28%/0%/0% | 2782 |
| expert | 291 (84) [182-410] | 310 (83) [212-418] | 325 (83) [228-437] | 927 | 66/1/34/0 | 64/3/33/0 | 83%/88%/92% | 83%/17%/0%/0% | 3082 |

### Clear rate and turns to kill at the scaled HP (waves x1.45, bosses x1.65)

Each cell: clear rate, mean turns to kill (when cleared).

| deck | player | 145 | 220 | 255 | 290 | boss 660 | boss 825 |
|---|---|---|---|---|---|---|---|
| arrow_lightning | casual | 100%, 1.11 | 100%, 1.89 | 100%, 2.00 | 100%, 2.00 | 100%, 3.15 | 100%, 3.85 |
| arrow_lightning | typical | 100%, 1.05 | 100%, 1.81 | 100%, 2.00 | 100%, 2.00 | 100%, 3.12 | 100%, 3.70 |
| arrow_lightning | red | 100%, 1.06 | 100%, 1.81 | 100%, 2.00 | 100%, 2.00 | 100%, 3.09 | 100%, 3.68 |
| arrow_lightning | expert | 100%, 1.01 | 100%, 1.76 | 100%, 2.00 | 100%, 2.00 | 100%, 3.10 | 100%, 3.62 |
| rune_lightning | casual | 100%, 1.12 | 100%, 2.00 | 100%, 2.00 | 100%, 2.01 | 100%, 3.57 | 100%, 4.18 |
| rune_lightning | typical | 100%, 1.03 | 100%, 1.73 | 100%, 1.82 | 100%, 1.95 | 100%, 3.15 | 100%, 3.68 |
| rune_lightning | red | 100%, 1.03 | 100%, 1.73 | 100%, 1.82 | 100%, 1.95 | 100%, 3.12 | 100%, 3.65 |
| rune_lightning | expert | 100%, 1.01 | 100%, 1.67 | 100%, 1.82 | 100%, 1.94 | 100%, 3.08 | 100%, 3.57 |
| sword_wind | casual | 100%, 1.17 | 100%, 1.64 | 100%, 1.79 | 100%, 1.95 | 100%, 3.42 | 100%, 4.16 |
| sword_wind | typical | 100%, 1.01 | 100%, 1.30 | 100%, 1.48 | 100%, 1.66 | 100%, 2.90 | 100%, 3.38 |
| sword_wind | red | 100%, 1.01 | 100%, 1.36 | 100%, 1.63 | 100%, 1.88 | 100%, 2.99 | 100%, 3.59 |
| sword_wind | expert | 100%, 1.00 | 100%, 1.19 | 100%, 1.35 | 100%, 1.56 | 100%, 2.77 | 100%, 3.17 |
| live arrow-lightning at live HP | typical | 100%, 1.00 | 100%, 1.81 | 100%, 1.83 | 100%, 1.86 | 100%, 3.21 | 100%, 3.88 |
| live rune-lightning at live HP | typical | 100%, 1.00 | 100%, 1.39 | 100%, 1.51 | 100%, 1.69 | 100%, 2.62 | 100%, 3.17 |

## Q3. Deck parity (3-turn wave mean; spread = max/min - 1)

| player | arrow_lightning | rune_lightning | sword_wind | spread | boss spread |
|---|---|---|---|---|---|
| casual | 747 | 644 | 672 | 16% | 10% |
| typical | 778 | 783 | 864 | 11% | 10% |
| red | 785 | 792 | 813 | 4% | 5% |
| expert | 797 | 812 | 927 | 16% | 12% |

## Card usage in the starters (typical player, 3-turn waves)

| deck | card | plays/wave | damage/play | damage/action | share at red | max |
|---|---|---|---|---|---|---|
| arrow_lightning | steady_aim | 1.76 | 96.8 | 96.8 | 25% | 285 |
| arrow_lightning | volley | 1.16 | 108.2 | 54.1 | 0% | 270 |
| arrow_lightning | twin_shot | 1.82 | 54.6 | 54.6 | 2% | 165 |
| arrow_lightning | discharge | 1.11 | 87.8 | 87.8 | 0% | 345 |
| arrow_lightning | longshot | 1.38 | 69.5 | 69.5 | 13% | 210 |
| arrow_lightning | piercing_arrow | 1.10 | 69.0 | 69.0 | 0% | 99 |
| arrow_lightning | chain_lightning | 0.96 | 62.6 | 62.6 | 0% | 180 |
| arrow_lightning | spark | 1.05 | 27.8 | 27.8 | 0% | 60 |
| arrow_lightning | thunderbolt | 0.50 | 47.6 | 47.6 | 0% | 141 |
| rune_lightning | thunderbolt | 1.51 | 133.8 | 133.8 | 0% | 774 |
| rune_lightning | longshot | 1.88 | 103.3 | 103.3 | 14% | 516 |
| rune_lightning | volley | 1.26 | 105.5 | 52.8 | 0% | 270 |
| rune_lightning | twin_shot | 1.73 | 57.2 | 57.2 | 3% | 333 |
| rune_lightning | chain_lightning | 1.34 | 73.5 | 73.5 | 0% | 288 |
| rune_lightning | static_charge | 0.71 | 41.1 | 41.1 | 0% | 90 |
| rune_lightning | spark | 1.00 | 27.2 | 27.2 | 0% | 60 |
| rune_lightning | rune_of_many | 1.30 | 0.0 | 0.0 | 0% | 0 |
| rune_lightning | gather_rune | 1.16 | 0.0 | 0.0 | 0% | 0 |
| sword_wind | slash | 2.95 | 125.9 | 141.3 | 48% | 420 |
| sword_wind | pursuit | 2.30 | 69.6 | 75.2 | 2% | 302 |
| sword_wind | blade_dance | 1.00 | 100.0 | 92.9 | 20% | 276 |
| sword_wind | gale | 2.12 | 45.5 | 45.5 | 0% | 104 |
| sword_wind | cross_slash | 0.99 | 74.7 | 99.5 | 15% | 322 |
| sword_wind | cutting_wind | 0.53 | 62.7 | 62.7 | 0% | 142 |
| sword_wind | jab | 0.63 | 44.6 | 46.0 | 9% | 221 |
| sword_wind | iai_slash | 1.22 | 0.0 | 0.0 | 0% | 0 |
| sword_wind | updraft | 0.94 | 0.0 | 0.0 | 0% | 0 |
