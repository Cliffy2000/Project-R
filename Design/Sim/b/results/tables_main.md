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
Draft 3-turn wave (planner): 655 / 663 / 1811 (arrow / rune / sword); naive 552 / 469 / 898.
Scale (planner, all three draft decks): 1.70; arrow+rune only: 1.07; naive all three: 1.68.
Boss scale (planner, 10 turns): all three 1.99; arrow+rune 1.32.

Live starters vs live HP (clear rate / mean kill turn):
| deck | policy | 100 | 150 | 175 | 200 | boss 400 | boss 500 |
|---|---|---|---|---|---|---|---|
| arrow-lightning | planner | 100% / 1.0 | 100% / 1.5 | 100% / 1.5 | 100% / 1.5 | 100% / 3.0 | 100% / 3.8 |
| arrow-lightning | naive | 100% / 1.0 | 100% / 1.9 | 100% / 1.9 | 100% / 2.0 | 100% / 3.4 | 100% / 4.0 |
| rune-lightning | planner | 100% / 1.0 | 100% / 1.1 | 100% / 1.1 | 100% / 1.1 | 100% / 2.1 | 100% / 2.5 |
| rune-lightning | naive | 100% / 1.1 | 100% / 2.0 | 100% / 2.0 | 100% / 2.0 | 100% / 4.0 | 100% / 5.0 |

## Q2 draft starters (scale used for HP: 1.3)

### default red (draft)
| deck | policy | turn 1 mean (sd) [p10-p90] | turn 2 | turn 3 | 3-turn wave | start lvl t2 (n/w/y) | start lvl t3 | red t1/t2/t3 | first red t1/t2/t3/never | boss 10t |
|---|---|---|---|---|---|---|---|---|---|---|
| arrow_lightning | planner | 201 (23) [174-226] | 213 (28) [190-246] | 241 (51) [190-315] | 655 | 24/76/0 | 1/52/47 | 0%/0%/12% | 0/0/12/88 | 2468 |
| arrow_lightning | planner-nd | 188 (26) [156-224] | 199 (26) [168-226] | 218 (41) [175-280] | 604 | 46/54/0 | 9/72/19 | 0%/0%/2% | 0/0/2/98 | 2379 |
| arrow_lightning | naive | 171 (21) [141-200] | 181 (23) [152-205] | 199 (37) [159-241] | 552 | 51/49/0 | 14/74/12 | 0%/0%/0% | 0/0/0/100 | 2244 |
| rune_lightning | planner | 223 (53) [173-284] | 214 (50) [167-272] | 226 (56) [167-297] | 663 | 42/58/0 | 12/70/18 | 0%/0%/2% | 0/0/2/98 | 2522 |
| rune_lightning | planner-nd | 192 (40) [153-250] | 202 (43) [154-268] | 211 (47) [169-270] | 605 | 56/44/0 | 20/73/7 | 0%/0%/1% | 0/0/1/99 | 2421 |
| rune_lightning | naive | 150 (20) [120-178] | 155 (20) [125-178] | 164 (29) [127-201] | 469 | 64/36/0 | 24/76/0 | 0%/0%/0% | 0/0/0/100 | 1900 |
| sword_wind | planner | 505 (273) [165-844] | 603 (298) [302-1022] | 703 (263) [392-1055] | 1811 | 0/1/99 | 0/0/100 | 64%/92%/100% | 64/36/0/0 | 6291 |
| sword_wind | planner-nd | 319 (221) [120-639] | 668 (280) [344-1034] | 661 (246) [383-1007] | 1648 | 1/6/93 | 0/0/100 | 40%/95%/100% | 40/59/1/0 | 6162 |
| sword_wind | naive | 176 (32) [142-235] | 345 (134) [174-517] | 377 (140) [178-546] | 898 | 2/32/66 | 0/0/100 | 11%/87%/92% | 11/79/10/0 | 3546 |

Clear rate / mean kill turn vs HP scaled by 1.3:
| deck | policy | 130 | 200 | 230 | 260 | boss 520 | boss 650 |
|---|---|---|---|---|---|---|---|
| arrow_lightning | planner | 100% / 1.0 | 100% / 1.5 | 100% / 1.9 | 100% / 2.0 | 100% / 3.0 | 100% / 3.6 |
| arrow_lightning | naive | 100% / 1.0 | 100% / 1.9 | 100% / 2.0 | 100% / 2.0 | 100% / 3.3 | 100% / 4.0 |
| rune_lightning | planner | 100% / 1.0 | 100% / 1.5 | 100% / 1.6 | 100% / 1.8 | 100% / 2.9 | 100% / 3.5 |
| rune_lightning | naive | 100% / 1.2 | 100% / 2.0 | 100% / 2.0 | 100% / 2.0 | 100% / 3.9 | 100% / 4.5 |
| sword_wind | planner | 100% / 1.0 | 100% / 1.3 | 100% / 1.4 | 100% / 1.4 | 100% / 1.4 | 100% / 1.7 |
| sword_wind | naive | 100% / 1.0 | 100% / 1.8 | 100% / 1.9 | 100% / 2.0 | 100% / 2.5 | 100% / 2.9 |

### red variant B (draftB)
| deck | policy | turn 1 mean (sd) [p10-p90] | turn 2 | turn 3 | 3-turn wave | start lvl t2 (n/w/y) | start lvl t3 | red t1/t2/t3 | first red t1/t2/t3/never | boss 10t |
|---|---|---|---|---|---|---|---|---|---|---|
| arrow_lightning | planner | 201 (23) [174-226] | 213 (28) [190-246] | 241 (51) [190-315] | 655 | 24/76/0 | 1/52/47 | 0%/0%/12% | 0/0/12/88 | 2468 |
| arrow_lightning | naive | 171 (21) [141-200] | 181 (23) [152-205] | 199 (37) [159-241] | 552 | 51/49/0 | 14/74/12 | 0%/0%/0% | 0/0/0/100 | 2244 |
| rune_lightning | planner | 223 (53) [173-284] | 214 (50) [167-272] | 226 (56) [167-297] | 663 | 42/58/0 | 12/70/18 | 0%/0%/2% | 0/0/2/98 | 2522 |
| rune_lightning | naive | 150 (20) [120-178] | 155 (20) [125-178] | 164 (29) [127-201] | 469 | 64/36/0 | 24/76/0 | 0%/0%/0% | 0/0/0/100 | 1900 |
| sword_wind | planner | 470 (232) [165-722] | 518 (190) [326-796] | 544 (160) [370-764] | 1531 | 0/3/97 | 0/0/100 | 64%/99%/100% | 64/36/0/0 | 5175 |
| sword_wind | naive | 178 (33) [142-235] | 311 (99) [174-433] | 324 (101) [176-440] | 812 | 2/30/68 | 0/0/100 | 11%/87%/92% | 11/80/9/0 | 3103 |

Clear rate / mean kill turn vs HP scaled by 1.3:
| deck | policy | 130 | 200 | 230 | 260 | boss 520 | boss 650 |
|---|---|---|---|---|---|---|---|
| arrow_lightning | planner | 100% / 1.0 | 100% / 1.5 | 100% / 1.9 | 100% / 2.0 | 100% / 3.0 | 100% / 3.6 |
| arrow_lightning | naive | 100% / 1.0 | 100% / 1.9 | 100% / 2.0 | 100% / 2.0 | 100% / 3.3 | 100% / 4.0 |
| rune_lightning | planner | 100% / 1.0 | 100% / 1.5 | 100% / 1.6 | 100% / 1.8 | 100% / 2.9 | 100% / 3.5 |
| rune_lightning | naive | 100% / 1.2 | 100% / 2.0 | 100% / 2.0 | 100% / 2.0 | 100% / 3.9 | 100% / 4.5 |
| sword_wind | planner | 100% / 1.0 | 100% / 1.3 | 100% / 1.4 | 100% / 1.4 | 100% / 1.4 | 100% / 1.8 |
| sword_wind | naive | 100% / 1.0 | 100% / 1.8 | 100% / 1.9 | 100% / 2.0 | 100% / 2.6 | 100% / 3.0 |

## Q3 parity and skill gap; Q5 red variants
| deck | default planner | default naive | gap (planner/naive) | planner w/o discards | B planner | B naive | default/B (planner) | boss default | boss B |
|---|---|---|---|---|---|---|---|---|---|
| arrow_lightning | 655 | 552 | 1.19 | 604 | 655 | 552 | 1.00 | 2468 | 2468 |
| rune_lightning | 663 | 469 | 1.41 | 605 | 663 | 469 | 1.00 | 2522 | 2522 |
| sword_wind | 1811 | 898 | 2.02 | 1648 | 1531 | 812 | 1.18 | 6291 | 5175 |
| live arrow-lightning | 498 | 411 | 1.21 | 442 | | | | 1554 | |
| live rune-lightning | 731 | 350 | 2.09 | 637 | | | | 2217 | |

## Best turns found (planner)
- live|arrow-lightning|planner|wave: mean turn 166, p99 288, max 288, turns > 2x mean 0%. Best: 288 (chain_lightning > chain_lightning > chain_lightning > discharge, turn 1, start lvl 0)
- live|arrow-lightning|planner|boss: mean turn 155, p99 288, max 288, turns > 2x mean 0%. Best: 288 (chain_lightning > chain_lightning > chain_lightning > discharge, turn 4, start lvl 0)
- live|rune-lightning|planner|wave: mean turn 244, p99 354, max 354, turns > 2x mean 0%. Best: 354 (chain_lightning > gather_rune > chain_lightning > rune_of_many > thunderbolt, turn 1, start lvl 0)
- live|rune-lightning|planner|boss: mean turn 222, p99 354, max 354, turns > 2x mean 0%. Best: 354 (chain_lightning > gather_rune > chain_lightning > rune_of_many > thunderbolt, turn 1, start lvl 0)
- draft|arrow_lightning|planner|wave: mean turn 219, p99 298, max 298, turns > 2x mean 0%. Best: 298 (twin_shot > volley > steady_aim, turn 3, start lvl 2)
- draft|arrow_lightning|planner|boss: mean turn 248, p99 298, max 298, turns > 2x mean 0%. Best: 298 (twin_shot > volley > steady_aim, turn 3, start lvl 2)
- draft|rune_lightning|planner|wave: mean turn 221, p99 356, max 476, turns > 2x mean 0%. Best: 476 (volley > gather_rune > gather_rune > rune_of_many > longshot, turn 3, start lvl 2)
- draft|rune_lightning|planner|boss: mean turn 253, p99 410, max 476, turns > 2x mean 0%. Best: 476 (volley > gather_rune > gather_rune > rune_of_many > longshot, turn 7, start lvl 2)
- draft|sword_wind|planner|wave: mean turn 605, p99 1237, max 1579, turns > 2x mean 1%. Best: 1579 (iai_slash > slash > jab > slash > updraft > slash, turn 3, start lvl 2)
- draft|sword_wind|planner|boss: mean turn 630, p99 1313, max 1783, turns > 2x mean 2%. Best: 1783 (iai_slash > slash > slash > jab > pursuit > gale, turn 5, start lvl 2)
- draftB|arrow_lightning|planner|wave: mean turn 219, p99 298, max 298, turns > 2x mean 0%. Best: 298 (twin_shot > volley > steady_aim, turn 3, start lvl 2)
- draftB|arrow_lightning|planner|boss: mean turn 248, p99 298, max 298, turns > 2x mean 0%. Best: 298 (twin_shot > volley > steady_aim, turn 3, start lvl 2)
- draftB|rune_lightning|planner|wave: mean turn 221, p99 356, max 476, turns > 2x mean 0%. Best: 476 (volley > gather_rune > gather_rune > rune_of_many > longshot, turn 3, start lvl 2)
- draftB|rune_lightning|planner|boss: mean turn 253, p99 410, max 476, turns > 2x mean 0%. Best: 476 (volley > gather_rune > gather_rune > rune_of_many > longshot, turn 7, start lvl 2)
- draftB|sword_wind|planner|wave: mean turn 511, p99 899, max 1246, turns > 2x mean 0%. Best: 1246 (iai_slash > slash > blade_dance > slash > cross_slash, turn 3, start lvl 2)
- draftB|sword_wind|planner|boss: mean turn 518, p99 918, max 1272, turns > 2x mean 0%. Best: 1272 (iai_slash > slash > cross_slash > pursuit > slash, turn 6, start lvl 2)

## Value tables (V.L[k] = [none, white, yellow] carried value with k turns left; H per carried hit; C per carried free sword card)
- live|arrow-lightning: L [[0,0,0],[0,0,0],[0,0,0],[0,0,0]] H [0,0,0,0] C [0,0,0,0]
- live|rune-lightning: L [[0,0,0],[0,0,0],[0,0,0],[0,0,0]] H [0,0,0,0] C [0,0,0,0]
- draft|arrow_lightning: L [[0,0,0],[0,24,67],[0,59,125],[0,90,163]] H [0,0,0,0] C [0,0,0,0]
- draft|rune_lightning: L [[0,0,0],[0,18,68],[0,49,130],[0,84,178]] H [0,0,0,0] C [0,0,0,0]
- draft|sword_wind: L [[0,0,0],[0,140,275],[0,134,263],[0,126,250]] H [0,103,110,109] C [0,176,178,184]
- draftB|arrow_lightning: L [[0,0,0],[0,24,67],[0,59,125],[0,90,163]] H [0,0,0,0] C [0,0,0,0]
- draftB|rune_lightning: L [[0,0,0],[0,18,68],[0,49,130],[0,84,178]] H [0,0,0,0] C [0,0,0,0]
- draftB|sword_wind: L [[0,0,0],[0,104,154],[0,104,155],[0,102,144]] H [0,75,79,81] C [0,125,130,136]

## Card play stats (planner, 3-turn waves): plays per wave, damage per play
- live|arrow-lightning|planner|wave: longshot 1.45x 32, twin_shot 1.26x 30, quick_shot 0.16x 19, chain_lightning 4.70x 36, thunderbolt 0.51x 22, spark 0.84x 10, steady_aim 0.65x 42, piercing_arrow 0.86x 32, discharge 1.58x 106
- live|rune-lightning|planner|wave: longshot 1.59x 138, twin_shot 0.45x 34, quick_shot 0.20x 44, chain_lightning 4.62x 36, thunderbolt 1.63x 193, spark 0.60x 10, gather_rune 1.52x 0, rune_of_many 2.91x 0
- draft|arrow_lightning|planner|wave: longshot 1.12x 51, twin_shot 1.91x 48, steady_aim 1.87x 64, volley 1.41x 103, piercing_arrow 1.17x 56, spark 0.62x 16, chain_lightning 0.93x 48, thunderbolt 0.48x 26, discharge 1.08x 101
- draft|rune_lightning|planner|wave: longshot 1.84x 97, twin_shot 1.44x 50, volley 1.38x 97, spark 0.80x 16, chain_lightning 1.38x 51, thunderbolt 1.59x 110, static_charge 0.66x 30, gather_rune 2.44x 0, rune_of_many 1.53x 0
- draft|sword_wind|planner|wave: slash 3.31x 271, jab 1.05x 131, pursuit 2.46x 146, blade_dance 1.03x 190, cross_slash 1.07x 163, iai_slash 1.63x 0, updraft 1.27x 0, gale 1.48x 33, cutting_wind 0.02x 40
- draftB|arrow_lightning|planner|wave: longshot 1.12x 51, twin_shot 1.91x 48, steady_aim 1.87x 64, volley 1.41x 103, piercing_arrow 1.17x 56, spark 0.62x 16, chain_lightning 0.93x 48, thunderbolt 0.48x 26, discharge 1.08x 101
- draftB|rune_lightning|planner|wave: longshot 1.84x 97, twin_shot 1.44x 50, volley 1.38x 97, spark 0.80x 16, chain_lightning 1.38x 51, thunderbolt 1.59x 110, static_charge 0.66x 30, gather_rune 2.44x 0, rune_of_many 1.53x 0
- draftB|sword_wind|planner|wave: slash 2.89x 273, jab 0.41x 90, pursuit 2.56x 147, blade_dance 0.86x 168, cross_slash 0.98x 108, iai_slash 1.56x 0, updraft 1.54x 0, gale 2.36x 34, cutting_wind 0.01x 55
