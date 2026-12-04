## Q1 baseline (live rules, live starters)
| deck | policy | turn 1 | turn 2 | turn 3 | per turn | 3-turn wave (sd) | boss 10 turns |
|---|---|---|---|---|---|---|---|
| arrow-lightning | planner | 184 | 159 | 155 | 166 | 498 (66) | 1554 |
| arrow-lightning | planner-nd | 148 | 148 | 146 | 147 | 442 (48) | 1481 |
| arrow-lightning | naive | 137 | 137 | 137 | 137 | 411 (30) | 1370 |
| rune-lightning | planner | 296 | 227 | 208 | 244 | 731 (116) | 2217 |
| rune-lightning | planner-nd | 217 | 204 | 216 | 212 | 637 (109) | 2101 |
| rune-lightning | naive | 118 | 114 | 118 | 117 | 350 (18) | 1163 |

Live mean 3-turn wave: planner 614, naive 380. Live mean boss (10 turns): planner 1886.
Draft 3-turn wave (planner): 702 / 707 / 790 (arrow / rune / sword); naive 587 / 489 / 528.
Scale (planner, all three draft decks): 1.19; arrow+rune only: 1.15; naive all three: 1.41.
Boss scale (planner, 10 turns): all three 1.46; arrow+rune 1.41.

Live starters vs live HP (clear rate / mean kill turn):
| deck | policy | 100 | 150 | 175 | 200 | boss 400 | boss 500 |
|---|---|---|---|---|---|---|---|
| arrow-lightning | planner | 100% / 1.0 | 100% / 1.5 | 100% / 1.5 | 100% / 1.5 | 100% / 3.0 | 100% / 3.8 |
| arrow-lightning | naive | 100% / 1.0 | 100% / 1.9 | 100% / 1.9 | 100% / 2.0 | 100% / 3.4 | 100% / 4.0 |
| rune-lightning | planner | 100% / 1.0 | 100% / 1.1 | 100% / 1.1 | 100% / 1.1 | 100% / 2.1 | 100% / 2.5 |
| rune-lightning | naive | 100% / 1.1 | 100% / 2.0 | 100% / 2.0 | 100% / 2.0 | 100% / 4.0 | 100% / 5.0 |

## Q2 draft starters (scale used for HP: 1.3)

### default red (R1)
| deck | policy | turn 1 mean (sd) [p10-p90] | turn 2 | turn 3 | 3-turn wave | start lvl t2 (n/w/y) | start lvl t3 | red t1/t2/t3 | first red t1/t2/t3/never | boss 10t |
|---|---|---|---|---|---|---|---|---|---|---|
| arrow_lightning | planner | 202 (23) [172-234] | 228 (38) [192-288] | 272 (68) [192-375] | 702 | 10/90/0 | 0/25/76 | 0%/0%/33% | 0/0/33/67 | 2660 |
| arrow_lightning | planner-nd | 191 (28) [156-226] | 210 (35) [172-249] | 240 (58) [178-324] | 641 | 28/72/0 | 1/52/47 | 0%/0%/13% | 0/0/13/87 | 2546 |
| arrow_lightning | naive | 175 (26) [140-199] | 193 (36) [152-229] | 219 (50) [164-294] | 587 | 37/63/0 | 6/60/34 | 0%/0%/6% | 0/0/6/94 | 2316 |
| rune_lightning | planner | 229 (55) [176-330] | 227 (56) [171-297] | 252 (75) [169-360] | 707 | 21/68/11 | 0/45/54 | 0%/1%/16% | 0/1/16/83 | 2651 |
| rune_lightning | planner-nd | 194 (41) [154-268] | 210 (46) [160-272] | 234 (64) [169-321] | 638 | 40/57/3 | 5/62/33 | 0%/0%/9% | 0/0/9/92 | 2560 |
| rune_lightning | naive | 153 (23) [120-186] | 162 (25) [126-186] | 175 (42) [128-237] | 489 | 54/46/0 | 12/79/9 | 0%/0%/1% | 0/0/1/99 | 1952 |
| sword_wind | planner | 134 (61) [48-225] | 348 (83) [249-459] | 308 (60) [226-381] | 790 | 7/50/43 | 0/0/100 | 0%/69%/75% | 0/69/25/7 | 2945 |
| sword_wind | planner-nd | 128 (48) [60-198] | 311 (79) [220-416] | 300 (64) [207-379] | 739 | 7/68/25 | 0/0/100 | 0%/44%/72% | 0/44/42/14 | 2874 |
| sword_wind | naive | 145 (20) [122-172] | 171 (36) [130-226] | 211 (61) [144-298] | 528 | 25/75/0 | 1/43/56 | 0%/0%/21% | 0/0/21/79 | 2219 |

Clear rate / mean kill turn vs HP scaled by 1.3:
| deck | policy | 130 | 200 | 230 | 260 | boss 520 | boss 650 |
|---|---|---|---|---|---|---|---|
| arrow_lightning | planner | 100% / 1.0 | 100% / 1.5 | 100% / 1.9 | 100% / 2.0 | 100% / 3.0 | 100% / 3.3 |
| arrow_lightning | naive | 100% / 1.0 | 100% / 1.9 | 100% / 2.0 | 100% / 2.0 | 100% / 3.1 | 100% / 3.8 |
| rune_lightning | planner | 100% / 1.0 | 100% / 1.4 | 100% / 1.6 | 100% / 1.7 | 100% / 2.9 | 100% / 3.3 |
| rune_lightning | naive | 100% / 1.2 | 100% / 2.0 | 100% / 2.0 | 100% / 2.0 | 100% / 3.8 | 100% / 4.3 |
| sword_wind | planner | 100% / 1.5 | 100% / 1.8 | 100% / 2.0 | 100% / 2.0 | 100% / 2.9 | 100% / 3.2 |
| sword_wind | naive | 100% / 1.3 | 100% / 2.0 | 100% / 2.0 | 100% / 2.0 | 100% / 3.5 | 100% / 4.0 |

### red variant B (R1B)
| deck | policy | turn 1 mean (sd) [p10-p90] | turn 2 | turn 3 | 3-turn wave | start lvl t2 (n/w/y) | start lvl t3 | red t1/t2/t3 | first red t1/t2/t3/never | boss 10t |
|---|---|---|---|---|---|---|---|---|---|---|
| arrow_lightning | planner | 202 (23) [172-234] | 228 (38) [192-288] | 272 (68) [192-375] | 702 | 10/90/0 | 0/25/76 | 0%/0%/33% | 0/0/33/67 | 2660 |
| arrow_lightning | naive | 175 (26) [140-199] | 193 (36) [152-229] | 219 (50) [164-294] | 587 | 37/63/0 | 6/60/34 | 0%/0%/6% | 0/0/6/94 | 2316 |
| rune_lightning | planner | 229 (55) [176-330] | 227 (56) [171-297] | 252 (75) [169-360] | 707 | 21/68/11 | 0/45/54 | 0%/1%/16% | 0/1/16/83 | 2651 |
| rune_lightning | naive | 153 (23) [120-186] | 162 (25) [126-186] | 175 (42) [128-237] | 489 | 54/46/0 | 12/79/9 | 0%/0%/1% | 0/0/1/99 | 1952 |
| sword_wind | planner | 142 (58) [48-225] | 340 (81) [249-446] | 290 (55) [220-355] | 772 | 4/51/44 | 0/0/100 | 0%/66%/76% | 0/66/26/7 | 2796 |
| sword_wind | naive | 145 (20) [122-172] | 171 (36) [130-226] | 211 (61) [144-298] | 528 | 25/75/0 | 1/43/56 | 0%/0%/21% | 0/0/21/79 | 2223 |

Clear rate / mean kill turn vs HP scaled by 1.3:
| deck | policy | 130 | 200 | 230 | 260 | boss 520 | boss 650 |
|---|---|---|---|---|---|---|---|
| arrow_lightning | planner | 100% / 1.0 | 100% / 1.5 | 100% / 1.9 | 100% / 2.0 | 100% / 3.0 | 100% / 3.3 |
| arrow_lightning | naive | 100% / 1.0 | 100% / 1.9 | 100% / 2.0 | 100% / 2.0 | 100% / 3.1 | 100% / 3.8 |
| rune_lightning | planner | 100% / 1.0 | 100% / 1.4 | 100% / 1.6 | 100% / 1.7 | 100% / 2.9 | 100% / 3.3 |
| rune_lightning | naive | 100% / 1.2 | 100% / 2.0 | 100% / 2.0 | 100% / 2.0 | 100% / 3.8 | 100% / 4.3 |
| sword_wind | planner | 100% / 1.4 | 100% / 1.8 | 100% / 2.0 | 100% / 2.0 | 100% / 2.9 | 100% / 3.2 |
| sword_wind | naive | 100% / 1.3 | 100% / 2.0 | 100% / 2.0 | 100% / 2.0 | 100% / 3.5 | 100% / 4.0 |

## Q3 parity and skill gap; Q5 red variants
| deck | default planner | default naive | gap (planner/naive) | planner w/o discards | B planner | B naive | default/B (planner) | boss default | boss B |
|---|---|---|---|---|---|---|---|---|---|
| arrow_lightning | 702 | 587 | 1.20 | 641 | 702 | 587 | 1.00 | 2660 | 2660 |
| rune_lightning | 707 | 489 | 1.45 | 638 | 707 | 489 | 1.00 | 2651 | 2651 |
| sword_wind | 790 | 528 | 1.50 | 739 | 772 | 528 | 1.02 | 2945 | 2796 |
| live arrow-lightning | 498 | 411 | 1.21 | 442 | | | | 1554 | |
| live rune-lightning | 731 | 350 | 2.09 | 637 | | | | 2217 | |

## Best turns found (planner)
- R1|arrow_lightning|planner|wave: mean turn 234, p99 368, max 368, turns > 2x mean 0%. Best: 368 (twin_shot > volley > steady_aim, turn 3, start lvl 2)
- R1|arrow_lightning|planner|boss: mean turn 267, p99 368, max 368, turns > 2x mean 0%. Best: 368 (twin_shot > volley > steady_aim, turn 10, start lvl 2)
- R1|rune_lightning|planner|wave: mean turn 236, p99 396, max 476, turns > 2x mean 0%. Best: 476 (volley > gather_rune > gather_rune > rune_of_many > longshot, turn 3, start lvl 2)
- R1|rune_lightning|planner|boss: mean turn 266, p99 410, max 476, turns > 2x mean 0%. Best: 476 (volley > gather_rune > gather_rune > rune_of_many > longshot, turn 4, start lvl 2)
- R1|sword_wind|planner|wave: mean turn 264, p99 489, max 604, turns > 2x mean 0%. Best: 604 (gale > pursuit > slash > cross_slash, turn 3, start lvl 2)
- R1|sword_wind|planner|boss: mean turn 295, p99 591, max 819, turns > 2x mean 2%. Best: 819 (iai_slash > slash > jab > slash, turn 9, start lvl 2)
- R1B|arrow_lightning|planner|wave: mean turn 234, p99 368, max 368, turns > 2x mean 0%. Best: 368 (twin_shot > volley > steady_aim, turn 3, start lvl 2)
- R1B|arrow_lightning|planner|boss: mean turn 267, p99 368, max 368, turns > 2x mean 0%. Best: 368 (twin_shot > volley > steady_aim, turn 10, start lvl 2)
- R1B|rune_lightning|planner|wave: mean turn 236, p99 396, max 476, turns > 2x mean 0%. Best: 476 (volley > gather_rune > gather_rune > rune_of_many > longshot, turn 3, start lvl 2)
- R1B|rune_lightning|planner|boss: mean turn 266, p99 410, max 476, turns > 2x mean 0%. Best: 476 (volley > gather_rune > gather_rune > rune_of_many > longshot, turn 4, start lvl 2)
- R1B|sword_wind|planner|wave: mean turn 258, p99 457, max 613, turns > 2x mean 0%. Best: 613 (updraft > pursuit > slash > cross_slash, turn 3, start lvl 2)
- R1B|sword_wind|planner|boss: mean turn 280, p99 531, max 732, turns > 2x mean 1%. Best: 732 (iai_slash > gale > slash > cross_slash, turn 6, start lvl 2)

## Value tables (V.L[k] = [none, white, yellow] carried value with k turns left; H per carried hit; C per carried free sword card)
- R1|arrow_lightning: L [[0,0,0],[0,28,78],[0,72,144],[0,102,181]] H [0,0,0,0] C [0,0,0,0]
- R1|rune_lightning: L [[0,0,0],[0,24,70],[0,61,128],[0,91,166]] H [0,0,0,0] C [0,0,0,0]
- R1|sword_wind: L [[0,0,0],[0,44,113],[0,91,164],[0,88,154]] H [0,45,79,62] C [0,0,0,0]
- R1B|arrow_lightning: L [[0,0,0],[0,28,78],[0,72,144],[0,102,181]] H [0,0,0,0] C [0,0,0,0]
- R1B|rune_lightning: L [[0,0,0],[0,24,70],[0,61,128],[0,91,166]] H [0,0,0,0] C [0,0,0,0]
- R1B|sword_wind: L [[0,0,0],[0,44,97],[0,79,136],[0,75,130]] H [0,45,71,58] C [0,0,0,0]

## Card play stats (planner, 3-turn waves): plays per wave, damage per play
- R1|arrow_lightning|planner|wave: longshot 1.37x 57, twin_shot 2.24x 54, steady_aim 2.04x 72, volley 1.44x 108, piercing_arrow 1.17x 58, spark 0.40x 16, chain_lightning 0.60x 48, thunderbolt 0.32x 27, discharge 0.98x 91
- R1|rune_lightning|planner|wave: longshot 2.20x 114, twin_shot 1.76x 59, volley 1.47x 104, spark 0.74x 16, chain_lightning 1.05x 49, thunderbolt 1.30x 94, static_charge 0.51x 30, gather_rune 2.35x 0, rune_of_many 1.50x 0
- R1|sword_wind|planner|wave: slash 1.99x 148, jab 0.10x 67, pursuit 1.95x 109, blade_dance 1.12x 121, cross_slash 1.09x 87, iai_slash 1.39x 0, updraft 1.13x 0, gale 2.08x 21, cutting_wind 0.03x 40
- R1B|arrow_lightning|planner|wave: longshot 1.37x 57, twin_shot 2.24x 54, steady_aim 2.04x 72, volley 1.44x 108, piercing_arrow 1.17x 58, spark 0.40x 16, chain_lightning 0.60x 48, thunderbolt 0.32x 27, discharge 0.98x 91
- R1B|rune_lightning|planner|wave: longshot 2.20x 114, twin_shot 1.76x 59, volley 1.47x 104, spark 0.74x 16, chain_lightning 1.05x 49, thunderbolt 1.30x 94, static_charge 0.51x 30, gather_rune 2.35x 0, rune_of_many 1.50x 0
- R1B|sword_wind|planner|wave: slash 1.79x 156, jab 0.02x 47, pursuit 1.99x 102, blade_dance 1.23x 124, cross_slash 1.10x 80, iai_slash 1.31x 0, updraft 1.08x 0, gale 2.21x 22, cutting_wind 0.03x 41
## final: 3-turn wave means (planner / naive), spread = max/min - 1 across the three starters
| candidate | arrow P | rune P | sword P | spread P | arrow N | rune N | sword N | spread N | gap a/r/s | red t3 a/r/s (P) | boss P a/r/s |
|---|---|---|---|---|---|---|---|---|---|---|---|
| R1 | 702 | 707 | 790 | 12% | 587 | 489 | 528 | 20% | 1.20/1.45/1.50 | 33%/16%/75% | 2660/2651/2945 |
| R1B | 702 | 707 | 772 | 10% | 587 | 489 | 528 | 20% | 1.20/1.45/1.46 | 33%/16%/76% | 2660/2651/2796 |
