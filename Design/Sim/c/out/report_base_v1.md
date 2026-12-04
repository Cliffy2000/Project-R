# Monte Carlo tables (v1)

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

Draft typical mean: 900 per wave (arrow_lightning 586, rune_lightning 595, sword_wind 1520), 3492 per boss fight.

k from mean damage: waves x1.76, bosses x2.06. k from matching kill-by-turn curves: waves x1.33, bosses x1.43.

Per deck (wave / boss): arrow_lightning x1.14 / x1.39; rune_lightning x1.16 / x1.37; sword_wind x2.96 / x3.43.

Suggested: waves x1.35, bosses x1.45. Tier 1 (Pinewood 100/150/200/boss 500, Meadow/Old Ruins 100/175/boss 400) -> 135/205/270/boss 725 and 135/235/boss 580. Tier 2 has the same HP as tier 1 in locations.json, so the same scaled numbers apply.

## Q2. Draft starters by archetype (normal 3-turn waves)

Damage per turn: mean (sd) [p10-p90]. Level at turn start: share none/white/yellow/red. Red: share of waves where red is reached in that turn.

### arrow_lightning

| player | T1 | T2 | T3 | wave | lvl@T2 start | lvl@T3 start | red T1/T2/T3 | first red T1/T2/T3/never | boss 10 turns |
|---|---|---|---|---|---|---|---|---|---|
| casual | 170 (21) [140-200] | 181 (22) [152-204] | 198 (37) [159-235] | 549 | 51/49/0/0 | 14/75/12/0 | 0%/0%/1% | 0%/0%/1%/99% | 2246 |
| typical | 182 (25) [152-214] | 193 (26) [160-224] | 211 (42) [170-262] | 586 | 50/50/0/0 | 12/75/14/0 | 0%/0%/2% | 0%/0%/2%/98% | 2348 |
| red | 183 (25) [150-224] | 193 (26) [160-224] | 212 (43) [170-273] | 588 | 49/51/0/0 | 11/73/16/0 | 0%/0%/2% | 0%/0%/2%/98% | 2356 |
| expert | 191 (26) [160-226] | 196 (25) [164-226] | 215 (39) [172-276] | 601 | 51/49/0/0 | 14/73/14/0 | 0%/0%/2% | 0%/0%/2%/98% | 2389 |

### rune_lightning

| player | T1 | T2 | T3 | wave | lvl@T2 start | lvl@T3 start | red T1/T2/T3 | first red T1/T2/T3/never | boss 10 turns |
|---|---|---|---|---|---|---|---|---|---|
| casual | 157 (16) [137-178] | 159 (19) [130-178] | 173 (25) [148-201] | 489 | 64/36/0/0 | 23/77/0/0 | 0%/0%/0% | 0%/0%/0%/100% | 1957 |
| typical | 191 (42) [150-268] | 194 (40) [154-256] | 210 (50) [158-273] | 595 | 62/38/0/0 | 24/70/5/0 | 0%/0%/2% | 0%/0%/2%/98% | 2326 |
| red | 192 (42) [150-268] | 195 (40) [154-256] | 210 (51) [158-273] | 597 | 59/41/0/0 | 21/72/7/0 | 0%/0%/2% | 0%/0%/2%/98% | 2341 |
| expert | 197 (42) [153-268] | 196 (40) [154-256] | 216 (51) [164-288] | 610 | 61/39/0/0 | 23/71/6/0 | 0%/0%/2% | 0%/0%/2%/98% | 2387 |

### sword_wind

| player | T1 | T2 | T3 | wave | lvl@T2 start | lvl@T3 start | red T1/T2/T3 | first red T1/T2/T3/never | boss 10 turns |
|---|---|---|---|---|---|---|---|---|---|
| casual | 175 (33) [140-235] | 336 (127) [172-508] | 373 (138) [176-545] | 884 | 3/33/64/0 | 0/0/100/0 | 11%/85%/91% | 11%/78%/11%/0% | 3528 |
| typical | 300 (164) [185-576] | 605 (247) [330-968] | 615 (248) [337-974] | 1520 | 0/9/91/0 | 0/0/100/0 | 37%/100%/100% | 37%/63%/0%/0% | 5801 |
| red | 255 (89) [182-401] | 602 (246) [330-969] | 617 (251) [332-979] | 1475 | 0/7/93/0 | 0/0/100/0 | 34%/100%/100% | 34%/66%/0%/0% | 5761 |
| expert | 347 (187) [186-616] | 615 (230) [368-956] | 643 (243) [380-992] | 1605 | 0/8/92/0 | 0/0/100/0 | 44%/100%/100% | 44%/56%/0%/0% | 5985 |

### Clear rate and turns to kill at the scaled HP (waves x1.35, bosses x1.45)

Each cell: clear rate, mean turns to kill (when cleared).

| deck | player | 135 | 205 | 235 | 270 | boss 580 | boss 725 |
|---|---|---|---|---|---|---|---|
| arrow_lightning | casual | 100%, 1.06 | 100%, 2.00 | 100%, 2.00 | 100%, 2.00 | 100%, 3.83 | 100%, 4.31 |
| arrow_lightning | typical | 100%, 1.01 | 100%, 1.82 | 100%, 1.97 | 100%, 2.00 | 100%, 3.54 | 100%, 4.08 |
| arrow_lightning | red | 100%, 1.01 | 100%, 1.81 | 100%, 1.97 | 100%, 2.00 | 100%, 3.52 | 100%, 4.07 |
| arrow_lightning | expert | 100%, 1.00 | 100%, 1.71 | 100%, 1.95 | 100%, 2.00 | 100%, 3.34 | 100%, 4.02 |
| rune_lightning | casual | 100%, 1.08 | 100%, 2.00 | 100%, 2.00 | 100%, 2.03 | 100%, 4.01 | 100%, 4.86 |
| rune_lightning | typical | 100%, 1.01 | 100%, 1.72 | 100%, 1.81 | 100%, 1.94 | 100%, 3.46 | 100%, 4.11 |
| rune_lightning | red | 100%, 1.01 | 100%, 1.70 | 100%, 1.81 | 100%, 1.94 | 100%, 3.44 | 100%, 4.09 |
| rune_lightning | expert | 100%, 1.00 | 100%, 1.65 | 100%, 1.79 | 100%, 1.93 | 100%, 3.38 | 100%, 4.03 |
| sword_wind | casual | 100%, 1.05 | 100%, 1.86 | 100%, 1.89 | 100%, 1.99 | 100%, 2.73 | 100%, 3.10 |
| sword_wind | typical | 100%, 1.00 | 100%, 1.34 | 100%, 1.54 | 100%, 1.63 | 100%, 1.97 | 100%, 2.21 |
| sword_wind | red | 100%, 1.00 | 100%, 1.37 | 100%, 1.62 | 100%, 1.70 | 100%, 2.09 | 100%, 2.34 |
| sword_wind | expert | 100%, 1.00 | 100%, 1.27 | 100%, 1.46 | 100%, 1.56 | 100%, 1.90 | 100%, 2.14 |
| live arrow-lightning at live HP | typical | 100%, 1.00 | 100%, 1.81 | 100%, 1.83 | 100%, 1.86 | 100%, 3.21 | 100%, 3.88 |
| live rune-lightning at live HP | typical | 100%, 1.00 | 100%, 1.39 | 100%, 1.51 | 100%, 1.69 | 100%, 2.62 | 100%, 3.17 |

## Q3. Deck parity (3-turn wave mean; spread = max/min - 1)

| player | arrow_lightning | rune_lightning | sword_wind | spread | boss spread |
|---|---|---|---|---|---|
| casual | 549 | 489 | 884 | 81% | 80% |
| typical | 586 | 595 | 1520 | 159% | 149% |
| red | 588 | 597 | 1475 | 151% | 146% |
| expert | 601 | 610 | 1605 | 167% | 151% |

## Q5. Red rule: default (red lasts the turn) vs variant B (spent by the first elf attack at red)

| deck | player | default wave | B wave | default/B | default boss | B boss | default/B | red turns per wave (default) | elf plays at red default / B |
|---|---|---|---|---|---|---|---|---|---|
| arrow_lightning | casual | 549 | 549 | 1.00 | 2246 | 2246 | 1.00 | 0.01 | 0% / 0% |
| arrow_lightning | typical | 586 | 586 | 1.00 | 2348 | 2348 | 1.00 | 0.02 | 0% / 0% |
| arrow_lightning | red | 588 | 588 | 1.00 | 2356 | 2356 | 1.00 | 0.02 | 0% / 0% |
| rune_lightning | casual | 489 | 489 | 1.00 | 1957 | 1957 | 1.00 | 0.00 | 0% / 0% |
| rune_lightning | typical | 595 | 595 | 1.00 | 2326 | 2326 | 1.00 | 0.02 | 0% / 0% |
| rune_lightning | red | 597 | 597 | 1.00 | 2341 | 2341 | 1.00 | 0.02 | 0% / 0% |
| sword_wind | casual | 884 | 809 | 1.09 | 3528 | 3091 | 1.14 | 1.87 | 24% / 15% |
| sword_wind | typical | 1520 | 1219 | 1.25 | 5801 | 4460 | 1.30 | 2.37 | 50% / 26% |
| sword_wind | red | 1475 | 1175 | 1.25 | 5761 | 4411 | 1.31 | 2.34 | 51% / 27% |

## Card usage in the starters (typical player, 3-turn waves)

| deck | card | plays/wave | damage/play | damage/action | share at red | max |
|---|---|---|---|---|---|---|
| arrow_lightning | volley | 1.20 | 96.0 | 48.0 | 0% | 237 |
| arrow_lightning | steady_aim | 1.87 | 55.8 | 55.8 | 0% | 210 |
| arrow_lightning | twin_shot | 1.99 | 44.9 | 44.9 | 0% | 120 |
| arrow_lightning | discharge | 1.16 | 75.3 | 75.3 | 0% | 138 |
| arrow_lightning | longshot | 1.44 | 46.8 | 46.8 | 0% | 120 |
| arrow_lightning | piercing_arrow | 1.16 | 54.7 | 54.7 | 0% | 60 |
| arrow_lightning | chain_lightning | 0.77 | 43.1 | 43.1 | 0% | 72 |
| arrow_lightning | spark | 0.82 | 16.0 | 16.0 | 0% | 16 |
| arrow_lightning | thunderbolt | 0.38 | 32.0 | 32.0 | 0% | 47 |
| rune_lightning | thunderbolt | 1.53 | 101.6 | 101.6 | 0% | 300 |
| rune_lightning | longshot | 1.93 | 72.6 | 72.6 | 0% | 384 |
| rune_lightning | volley | 1.32 | 95.0 | 47.5 | 0% | 237 |
| rune_lightning | twin_shot | 1.84 | 46.2 | 46.2 | 0% | 204 |
| rune_lightning | chain_lightning | 1.13 | 47.4 | 47.4 | 0% | 126 |
| rune_lightning | static_charge | 0.73 | 30.0 | 30.0 | 0% | 30 |
| rune_lightning | spark | 0.84 | 16.0 | 16.0 | 0% | 16 |
| rune_lightning | rune_of_many | 1.36 | 0.0 | 0.0 | 0% | 0 |
| rune_lightning | gather_rune | 1.18 | 0.0 | 0.0 | 0% | 0 |
| sword_wind | slash | 3.28 | 218.8 | 229.1 | 71% | 655 |
| sword_wind | pursuit | 2.35 | 124.0 | 148.8 | 35% | 469 |
| sword_wind | blade_dance | 1.18 | 159.0 | 126.6 | 22% | 431 |
| sword_wind | cross_slash | 1.12 | 137.9 | 191.7 | 46% | 439 |
| sword_wind | jab | 1.06 | 109.6 | 110.9 | 54% | 404 |
| sword_wind | gale | 1.50 | 33.5 | 33.5 | 0% | 42 |
| sword_wind | cutting_wind | 0.06 | 48.8 | 48.8 | 0% | 57 |
| sword_wind | iai_slash | 1.30 | 0.0 | 0.0 | 0% | 0 |
| sword_wind | updraft | 0.72 | 0.0 | 0.0 | 0% | 0 |
