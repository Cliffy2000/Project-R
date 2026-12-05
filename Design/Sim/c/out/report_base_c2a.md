# Monte Carlo tables (v2a)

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

Draft typical mean: 799 per wave (arrow_lightning 781, rune_lightning 777, sword_wind 840), 2726 per boss fight.

k from mean damage: waves x1.56, bosses x1.61. k from matching kill-by-turn curves: waves x1.42, bosses x1.64.

Per deck (wave / boss): arrow_lightning x1.52 / x1.56; rune_lightning x1.52 / x1.59; sword_wind x1.64 / x1.68.

Suggested: waves x1.4, bosses x1.65. Tier 1 (Pinewood 100/150/200/boss 500, Meadow/Old Ruins 100/175/boss 400) -> 140/210/280/boss 825 and 140/245/boss 660. Tier 2 has the same HP as tier 1 in locations.json, so the same scaled numbers apply.

## Q2. Draft starters by archetype (normal 3-turn waves)

Damage per turn: mean (sd) [p10-p90]. Level at turn start: share none/white/yellow/red. Red: share of waves where red is reached in that turn.

### arrow_lightning

| player | T1 | T2 | T3 | wave | lvl@T2 start | lvl@T3 start | red T1/T2/T3 | first red T1/T2/T3/never | boss 10 turns |
|---|---|---|---|---|---|---|---|---|---|
| casual | 179 (26) [141-212] | 235 (53) [179-309] | 322 (76) [214-419] | 736 | 20/63/17/0 | 0/5/95/0 | 0%/3%/90% | 0%/3%/90%/8% | 2506 |
| typical | 192 (30) [154-238] | 247 (66) [186-333] | 341 (81) [231-438] | 781 | 23/57/20/0 | 0/10/90/0 | 0%/3%/76% | 0%/3%/75%/21% | 2644 |
| red | 192 (30) [152-238] | 249 (66) [186-336] | 345 (80) [237-438] | 786 | 18/62/20/0 | 0/7/93/0 | 0%/3%/79% | 0%/3%/78%/19% | 2657 |
| expert | 199 (28) [162-244] | 251 (68) [186-333] | 349 (84) [238-451] | 799 | 24/56/20/0 | 0/13/87/0 | 0%/2%/65% | 0%/2%/64%/33% | 2743 |

### rune_lightning

| player | T1 | T2 | T3 | wave | lvl@T2 start | lvl@T3 start | red T1/T2/T3 | first red T1/T2/T3/never | boss 10 turns |
|---|---|---|---|---|---|---|---|---|---|
| casual | 163 (20) [139-187] | 204 (46) [153-267] | 263 (66) [183-355] | 630 | 45/44/11/0 | 0/19/80/0 | 0%/0%/39% | 0%/0%/39%/61% | 2266 |
| typical | 199 (46) [154-268] | 254 (81) [183-363] | 324 (95) [210-447] | 777 | 35/40/25/0 | 2/15/83/0 | 0%/3%/50% | 0%/3%/49%/48% | 2697 |
| red | 199 (46) [154-268] | 257 (84) [183-372] | 327 (95) [213-453] | 783 | 31/43/26/0 | 1/11/88/0 | 0%/4%/51% | 0%/4%/50%/46% | 2722 |
| expert | 204 (45) [158-270] | 258 (81) [184-369] | 343 (96) [230-471] | 805 | 30/45/25/0 | 1/10/89/0 | 0%/3%/49% | 0%/3%/49%/48% | 2811 |

### sword_wind

| player | T1 | T2 | T3 | wave | lvl@T2 start | lvl@T3 start | red T1/T2/T3 | first red T1/T2/T3/never | boss 10 turns |
|---|---|---|---|---|---|---|---|---|---|
| casual | 188 (52) [129-261] | 228 (64) [137-304] | 234 (52) [161-299] | 649 | 34/8/58/0 | 28/42/30/0 | 49%/72%/87% | 49%/51%/0%/0% | 2233 |
| typical | 261 (80) [170-370] | 284 (70) [188-371] | 294 (73) [199-387] | 840 | 41/5/54/0 | 46/7/47/0 | 75%/86%/90% | 75%/25%/0%/0% | 2837 |
| red | 230 (47) [169-291] | 285 (61) [203-365] | 275 (62) [196-354] | 790 | 29/7/64/0 | 44/6/49/0 | 72%/89%/89% | 72%/28%/0%/0% | 2706 |
| expert | 283 (82) [177-403] | 304 (82) [207-411] | 315 (83) [217-428] | 903 | 64/1/36/0 | 64/3/34/0 | 83%/89%/91% | 83%/17%/0%/0% | 3029 |

### Clear rate and turns to kill at the scaled HP (waves x1.4, bosses x1.65)

Each cell: clear rate, mean turns to kill (when cleared).

| deck | player | 140 | 210 | 245 | 280 | boss 660 | boss 825 |
|---|---|---|---|---|---|---|---|
| arrow_lightning | casual | 100%, 1.08 | 100%, 1.81 | 100%, 2.00 | 100%, 2.00 | 100%, 3.20 | 100%, 3.89 |
| arrow_lightning | typical | 100%, 1.02 | 100%, 1.71 | 100%, 1.95 | 100%, 2.00 | 100%, 3.12 | 100%, 3.70 |
| arrow_lightning | red | 100%, 1.03 | 100%, 1.71 | 100%, 1.95 | 100%, 2.00 | 100%, 3.10 | 100%, 3.68 |
| arrow_lightning | expert | 100%, 1.01 | 100%, 1.61 | 100%, 1.93 | 100%, 2.00 | 100%, 3.10 | 100%, 3.63 |
| rune_lightning | casual | 100%, 1.10 | 100%, 2.00 | 100%, 2.00 | 100%, 2.02 | 100%, 3.64 | 100%, 4.25 |
| rune_lightning | typical | 100%, 1.02 | 100%, 1.69 | 100%, 1.83 | 100%, 1.92 | 100%, 3.18 | 100%, 3.71 |
| rune_lightning | red | 100%, 1.02 | 100%, 1.69 | 100%, 1.83 | 100%, 1.92 | 100%, 3.15 | 100%, 3.69 |
| rune_lightning | expert | 100%, 1.02 | 100%, 1.65 | 100%, 1.82 | 100%, 1.91 | 100%, 3.08 | 100%, 3.61 |
| sword_wind | casual | 100%, 1.17 | 100%, 1.66 | 100%, 1.81 | 100%, 1.95 | 100%, 3.57 | 100%, 4.29 |
| sword_wind | typical | 100%, 1.01 | 100%, 1.28 | 100%, 1.48 | 100%, 1.66 | 100%, 2.94 | 100%, 3.46 |
| sword_wind | red | 100%, 1.01 | 100%, 1.33 | 100%, 1.61 | 100%, 1.87 | 100%, 3.03 | 100%, 3.70 |
| sword_wind | expert | 100%, 1.00 | 100%, 1.18 | 100%, 1.35 | 100%, 1.54 | 100%, 2.78 | 100%, 3.25 |
| live arrow-lightning at live HP | typical | 100%, 1.00 | 100%, 1.81 | 100%, 1.83 | 100%, 1.86 | 100%, 3.21 | 100%, 3.88 |
| live rune-lightning at live HP | typical | 100%, 1.00 | 100%, 1.39 | 100%, 1.51 | 100%, 1.69 | 100%, 2.62 | 100%, 3.17 |

## Q3. Deck parity (3-turn wave mean; spread = max/min - 1)

| player | arrow_lightning | rune_lightning | sword_wind | spread | boss spread |
|---|---|---|---|---|---|
| casual | 736 | 630 | 649 | 17% | 12% |
| typical | 781 | 777 | 840 | 8% | 7% |
| red | 786 | 783 | 790 | 1% | 2% |
| expert | 799 | 805 | 903 | 13% | 10% |

## Card usage in the starters (typical player, 3-turn waves)

| deck | card | plays/wave | damage/play | damage/action | share at red | max |
|---|---|---|---|---|---|---|
| arrow_lightning | steady_aim | 1.80 | 97.5 | 97.5 | 26% | 285 |
| arrow_lightning | volley | 1.18 | 108.6 | 54.3 | 0% | 270 |
| arrow_lightning | discharge | 1.17 | 102.7 | 102.7 | 0% | 414 |
| arrow_lightning | twin_shot | 1.97 | 55.2 | 55.2 | 1% | 165 |
| arrow_lightning | longshot | 1.44 | 69.8 | 69.8 | 13% | 210 |
| arrow_lightning | piercing_arrow | 0.94 | 57.1 | 57.1 | 0% | 82 |
| arrow_lightning | chain_lightning | 0.80 | 55.6 | 55.6 | 0% | 162 |
| arrow_lightning | thunderbolt | 0.63 | 47.0 | 47.0 | 0% | 141 |
| arrow_lightning | spark | 0.88 | 21.4 | 21.4 | 0% | 48 |
| rune_lightning | thunderbolt | 1.60 | 130.4 | 130.4 | 0% | 774 |
| rune_lightning | longshot | 1.99 | 104.6 | 104.6 | 15% | 564 |
| rune_lightning | volley | 1.32 | 106.8 | 53.4 | 0% | 270 |
| rune_lightning | twin_shot | 1.81 | 57.8 | 57.8 | 3% | 333 |
| rune_lightning | chain_lightning | 1.06 | 63.1 | 63.1 | 0% | 258 |
| rune_lightning | static_charge | 0.73 | 41.4 | 41.4 | 0% | 90 |
| rune_lightning | spark | 0.82 | 21.0 | 21.0 | 0% | 48 |
| rune_lightning | rune_of_many | 1.34 | 0.0 | 0.0 | 0% | 0 |
| rune_lightning | gather_rune | 1.15 | 0.0 | 0.0 | 0% | 0 |
| sword_wind | slash | 2.96 | 122.1 | 137.9 | 48% | 405 |
| sword_wind | pursuit | 2.26 | 70.1 | 75.5 | 2% | 302 |
| sword_wind | blade_dance | 1.07 | 99.6 | 86.8 | 18% | 321 |
| sword_wind | gale | 2.13 | 45.3 | 45.3 | 0% | 104 |
| sword_wind | cross_slash | 0.92 | 64.6 | 87.2 | 14% | 288 |
| sword_wind | cutting_wind | 0.57 | 62.1 | 62.1 | 0% | 142 |
| sword_wind | jab | 0.55 | 40.8 | 41.4 | 10% | 198 |
| sword_wind | iai_slash | 1.20 | 0.0 | 0.0 | 0% | 0 |
| sword_wind | updraft | 0.93 | 0.0 | 0.0 | 0% | 0 |
