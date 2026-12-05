# Draft v2c: simulation C tables

## Q1. Damage per turn (3-turn waves)

Each turn: mean [p10 / p50 / p90]. "<=150" and ">=500": share of all wave turns at or below 150 / at or above 500 (from the 10-turn runs).

| deck | player | T1 | T2 | T3 | per turn | wave | <=150 | >=500 |
|---|---|---|---|---|---|---|---|---|
| arrow_lightning | casual | 161 [140 / 160 / 178] | 178 [149 / 170 / 223] | 231 [156 / 217 / 333] | 190 | 570 | 7% | 0% |
| arrow_lightning | typical | 172 [147 / 169 / 206] | 183 [150 / 176 / 234] | 223 [156 / 202 / 325] | 193 | 579 | 5% | 0% |
| arrow_lightning | red | 172 [147 / 168 / 206] | 186 [151 / 176 / 237] | 239 [159 / 220 / 346] | 199 | 596 | 5% | 0% |
| arrow_lightning | expert | 183 [151 / 176 / 232] | 190 [153 / 177 / 234] | 234 [167 / 223 / 335] | 202 | 607 | 2% | 0% |
| rune_lightning | casual | 160 [140 / 154 / 185] | 155 [141 / 153 / 170] | 185 [151 / 171 / 231] | 167 | 500 | 12% | 0% |
| rune_lightning | typical | 189 [150 / 190 / 235] | 190 [149 / 189 / 235] | 225 [155 / 204 / 320] | 201 | 604 | 3% | 1% |
| rune_lightning | red | 188 [151 / 189 / 235] | 191 [148 / 189 / 235] | 241 [162 / 214 / 347] | 207 | 621 | 3% | 2% |
| rune_lightning | expert | 207 [153 / 212 / 264] | 207 [153 / 203 / 266] | 263 [178 / 235 / 372] | 226 | 677 | 2% | 2% |
| sword_wind | casual | 117 [97 / 115 / 137] | 207 [152 / 208 / 258] | 211 [151 / 211 / 268] | 178 | 535 | 18% | 0% |
| sword_wind | typical | 194 [123 / 154 / 342] | 284 [200 / 271 / 388] | 281 [198 / 265 / 383] | 253 | 759 | 5% | 0% |
| sword_wind | red | 160 [115 / 139 / 230] | 279 [201 / 265 / 376] | 285 [201 / 272 / 391] | 241 | 724 | 7% | 0% |
| sword_wind | expert | 214 [117 / 171 / 368] | 304 [213 / 283 / 425] | 303 [214 / 283 / 420] | 274 | 821 | 5% | 1% |

### 10-turn boss: mean damage by turn

| deck | player | T1 | T2 | T3 | T4 | T5 | T6 | T7 | T8 | T9 | T10 | mean | p10 / p90 over all turns |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| arrow_lightning | casual | 161 | 178 | 233 | 280 | 265 | 266 | 277 | 266 | 272 | 269 | 247 | 153 / 359 |
| arrow_lightning | typical | 172 | 184 | 223 | 266 | 272 | 275 | 277 | 275 | 279 | 275 | 250 | 158 / 361 |
| arrow_lightning | red | 172 | 186 | 236 | 280 | 277 | 278 | 279 | 275 | 282 | 276 | 254 | 158 / 362 |
| arrow_lightning | expert | 185 | 189 | 230 | 278 | 283 | 281 | 294 | 278 | 288 | 284 | 259 | 170 / 362 |
| rune_lightning | casual | 160 | 154 | 184 | 227 | 229 | 236 | 233 | 236 | 231 | 238 | 213 | 149 / 312 |
| rune_lightning | typical | 190 | 188 | 225 | 249 | 258 | 270 | 266 | 270 | 270 | 269 | 246 | 163 / 351 |
| rune_lightning | red | 189 | 189 | 237 | 267 | 265 | 280 | 268 | 278 | 267 | 279 | 252 | 162 / 366 |
| rune_lightning | expert | 208 | 206 | 261 | 287 | 295 | 310 | 297 | 299 | 310 | 291 | 276 | 172 / 408 |
| sword_wind | casual | 117 | 209 | 211 | 212 | 213 | 213 | 210 | 215 | 210 | 213 | 202 | 120 / 266 |
| sword_wind | typical | 194 | 283 | 282 | 281 | 284 | 281 | 287 | 283 | 282 | 284 | 274 | 183 / 385 |
| sword_wind | red | 160 | 278 | 284 | 281 | 285 | 283 | 284 | 284 | 284 | 284 | 271 | 180 / 381 |
| sword_wind | expert | 211 | 306 | 301 | 308 | 302 | 309 | 299 | 304 | 308 | 301 | 295 | 196 / 420 |

## Q2. Fervor timing

First yellow / first red: share of waves reaching it first on T1, T2, T3, or not in the wave. Per wave: times red was reached, red plays (elf attacks played at red), red wasted (red still unspent at turn end). Boss columns: per 10-turn fight.

| deck | player | first yellow T1/T2/T3/never | first red T1/T2/T3/never | reds reached | red plays | wasted (share) | boss: reached / plays / wasted |
|---|---|---|---|---|---|---|---|
| arrow_lightning | casual | 0%/64%/36%/0% | 0%/0%/34%/66% | 0.34 | 0.23 | 0.11 (33%) | 4.7 / 4.0 / 0.7 (15%) |
| arrow_lightning | typical | 0%/41%/39%/21% | 0%/0%/25%/75% | 0.25 | 0.19 | 0.06 (24%) | 4.2 / 3.8 / 0.5 (11%) |
| arrow_lightning | red | 1%/56%/31%/11% | 0%/0%/37%/63% | 0.37 | 0.28 | 0.09 (24%) | 4.2 / 4.2 / 0.1 (2%) |
| arrow_lightning | expert | 1%/39%/37%/23% | 0%/0%/25%/75% | 0.25 | 0.20 | 0.06 (23%) | 4.2 / 4.1 / 0.1 (1%) |
| rune_lightning | casual | 0%/21%/62%/17% | 0%/0%/14%/86% | 0.14 | 0.05 | 0.10 (67%) | 3.5 / 2.6 / 1.0 (27%) |
| rune_lightning | typical | 9%/25%/27%/39% | 0%/0%/23%/77% | 0.23 | 0.14 | 0.09 (40%) | 3.6 / 2.3 / 1.2 (34%) |
| rune_lightning | red | 10%/40%/26%/25% | 0%/0%/33%/67% | 0.33 | 0.21 | 0.13 (38%) | 3.7 / 2.9 / 0.8 (21%) |
| rune_lightning | expert | 11%/33%/28%/28% | 0%/0%/35%/65% | 0.35 | 0.20 | 0.14 (41%) | 3.9 / 2.9 / 1.0 (26%) |
| sword_wind | casual | 67%/33%/0%/0% | 2%/94%/4%/0% | 1.97 | 1.71 | 0.26 (13%) | 8.9 / 7.7 / 1.2 (13%) |
| sword_wind | typical | 87%/13%/0%/0% | 31%/69%/0%/0% | 2.66 | 2.08 | 0.58 (22%) | 11.2 / 8.9 / 2.3 (20%) |
| sword_wind | red | 92%/8%/0%/0% | 21%/79%/0%/0% | 2.55 | 2.16 | 0.39 (15%) | 10.8 / 9.1 / 1.7 (16%) |
| sword_wind | expert | 92%/8%/0%/0% | 35%/65%/0%/0% | 2.95 | 2.70 | 0.25 (8%) | 12.0 / 10.9 / 1.1 (10%) |

Gauge level at turn start (share none/white/yellow), typical: arrow_lightning T2 63/37/0, T3 21/38/41; rune_lightning T2 74/17/9, T3 34/32/34; sword_wind T2 0/13/87, T3 0/0/100.

## Q3. Cards in the starters (typical, 3-turn waves)

dmg/play by the gauge level when played (none / white / yellow / red; mage cards get no bonus) and the share of plays at each level.

| deck | card | plays/wave | dmg/action | share of deck dmg | dmg/play none / white / yellow / red | plays at none/white/yellow/red | max |
|---|---|---|---|---|---|---|---|
| arrow_lightning | discharge | 1.08 | 73.9 | 14% | 72 / 77 / 74 / 52 | 41/33/26/1 | 120 |
| arrow_lightning | twin_shot | 1.61 | 45.6 | 13% | 36 / 42 / 58 / 117 | 35/32/31/1 | 162 |
| arrow_lightning | steady_aim | 1.08 | 65.6 | 12% | 40 / 48 / 58 / 185 | 9/23/59/9 | 264 |
| arrow_lightning | longshot | 1.22 | 56.6 | 12% | 36 / 43 / 59 / 166 | 23/20/51/6 | 216 |
| arrow_lightning | chain_lightning | 1.29 | 52.4 | 12% | 51 / 55 / 52 / 44 | 62/24/13/0 | 88 |
| arrow_lightning | piercing_arrow | 1.15 | 58.3 | 12% | 51 / 63 / 63 / 83 | 40/45/15/0 | 83 |
| arrow_lightning | volley | 0.96 | 34.1 | 11% | 63 / 70 / 100 / - | 72/17/11/0 | 155 |
| arrow_lightning | thunderbolt | 1.16 | 43.0 | 9% | 43 / 44 / 39 / 41 | 51/32/16/1 | 60 |
| arrow_lightning | spark | 1.49 | 24.0 | 6% | 24 / 24 / 24 / 24 | 58/22/18/1 | 24 |
| rune_lightning | longshot | 1.75 | 110.0 | 32% | 88 / 136 / 93 / 213 | 36/27/31/6 | 648 |
| rune_lightning | chain_lightning | 1.88 | 62.0 | 19% | 62 / 64 / 61 / 39 | 71/20/8/0 | 88 |
| rune_lightning | twin_shot | 1.54 | 55.1 | 14% | 38 / 64 / 67 / 152 | 44/26/28/2 | 328 |
| rune_lightning | thunderbolt | 1.48 | 52.5 | 13% | 54 / 53 / 47 / 47 | 55/23/19/2 | 75 |
| rune_lightning | volley | 0.86 | 34.8 | 10% | 63 / 70 / 99 / 131 | 70/15/15/0 | 155 |
| rune_lightning | spark | 1.62 | 24.0 | 6% | 24 / 24 / 24 / 24 | 71/18/10/0 | 24 |
| rune_lightning | static_charge | 0.93 | 36.0 | 6% | 36 / 36 / 36 / 36 | 65/19/15/1 | 36 |
| rune_lightning | rune_of_many | 1.08 | 0.0 | 0% | 0 / 0 / 0 / 0 | 40/42/15/3 | 0 |
| rune_lightning | gather_rune | 1.33 | 0.0 | 0% | 0 / 0 / 0 / 0 | 72/17/11/0 | 0 |
| sword_wind | slash | 2.26 | 136.8 | 36% | 63 / 61 / 100 / 145 | 3/7/35/54 | 368 |
| sword_wind | pursuit | 2.11 | 83.3 | 20% | 57 / 52 / 79 / 96 | 17/17/58/8 | 283 |
| sword_wind | cross_slash | 1.32 | 121.9 | 16% | 48 / 61 / 77 / 154 | 10/11/51/27 | 324 |
| sword_wind | blade_dance | 0.73 | 146.9 | 10% | 45 / 80 / 78 / 150 | 7/25/31/37 | 228 |
| sword_wind | gale | 2.19 | 24.2 | 7% | 20 / 25 / 28 / 21 | 19/8/46/26 | 40 |
| sword_wind | jab | 1.25 | 43.5 | 7% | 20 / 35 / 45 / 130 | 22/10/63/5 | 282 |
| sword_wind | cutting_wind | 0.59 | 50.6 | 4% | - / 43 / 52 / 54 | 0/14/79/6 | 63 |
| sword_wind | iai_slash | 1.38 | 0.0 | 0% | 0 / 0 / 0 / 0 | 33/8/57/3 | 0 |
| sword_wind | updraft | 1.29 | 0.0 | 0% | 0 / 0 / 0 / 0 | 20/3/53/24 | 0 |

### Swap tests: one basic card (Longshot / Slash) replaced; change in 3-turn wave damage

| card | rarity | in arrow_lightning | in rune_lightning | in sword_wind | sword, red-chaser | sword, casual | plays/wave (home) | dmg/action (home) |
|---|---|---|---|---|---|---|---|---|
| blade_dance | common |  |  | +2.0% | +0.6% | -1.4% | 1.39 | 124.7 |
| chain_lightning | common | +0.6% | -1.1% |  |  |  | 2.57 | 53.3 |
| cutting_wind | common |  |  | -1.4% | -2.0% | -2.4% | 1.26 | 50.8 |
| gale | common |  |  | -0.0% | -0.4% | -1.4% | 3.18 | 24.0 |
| gather_rune | common |  | -1.4% |  |  |  | 2.68 | 0.0 |
| insight_rune | common |  | +0.3% |  |  |  | 0.86 | 0.0 |
| jab | common |  |  | -0.9% | -1.4% | -1.3% | 1.86 | 51.4 |
| pursuit | common |  |  | +0.6% | +0.3% | +2.3% | 3.09 | 83.3 |
| spark | common | -0.4% | -4.1% |  |  |  | 2.58 | 24.0 |
| static_charge | common | +1.0% | +0.9% |  |  |  | 1.07 | 36.0 |
| steady_aim | common | -0.3% |  |  |  |  | 1.56 | 64.1 |
| thunderbolt | common | -1.9% | -4.2% |  |  |  | 1.74 | 42.9 |
| twin_shot | common | +2.1% |  |  |  |  | 2.34 | 47.6 |
| updraft | common |  |  | -1.0% | -1.5% | -2.1% | 1.73 | 0.0 |
| volley | common | +7.4% |  |  |  |  | 1.57 | 36.1 |
| cleave | uncommon | +0.6% | -3.1% | +10.6% | +11.6% | -2.3% | 1.27 | 133.3 |
| cross_slash | uncommon | +4.0% | -1.4% | +3.5% | +2.8% | +5.3% | 0.65 | 49.0 |
| discharge | uncommon | +0.5% | +6.7% | -1.4% | -1.8% | -2.8% | 1.37 | 111.6 |
| heavy_shot | uncommon | +3.1% | +6.3% | +44.2% | +45.3% | +2.9% | 1.30 | 222.1 |
| iai_slash | uncommon | +19.7% | +14.9% | +21.7% | +18.0% | -2.1% | 2.77 | 0.0 |
| piercing_arrow | uncommon | +8.7% | +2.4% | +2.9% | +2.5% | +4.5% | 2.28 | 58.5 |
| rune_of_many | uncommon | +17.5% | +5.0% | +0.3% | -0.1% | -2.1% | 1.09 | 0.0 |
| storm_call | uncommon | +5.8% | +2.2% | +3.0% | +2.3% | +1.5% | 1.25 | 60.0 |
| tailwind | uncommon | +6.7% | -2.6% | +4.0% | +3.6% | -2.1% | 0.81 | 0.0 |
| tally_rune | uncommon | +6.0% | -2.9% | +2.2% | +0.8% | -1.9% | 0.83 | 0.0 |
| afterimage | rare | +1.5% | -4.0% | +7.9% | +9.7% | +8.4% | 1.08 | 231.2 |
| arrowstorm | rare | +12.4% | +20.3% | +0.2% | -0.6% | -5.0% | 1.25 | 93.8 |
| conductor | rare | +14.2% | +4.8% | +2.2% | +0.8% | -1.9% | 1.03 | 0.0 |
| dragon_blade | rare | +3.6% | -2.6% | +12.2% | +15.2% | +6.9% | 1.45 | 153.6 |
| heavens_wrath | rare | +0.1% | +2.7% | -1.1% | -1.5% | -9.3% | 1.30 | 72.6 |
| rune_of_echo | rare | +7.3% | +8.6% | +2.2% | +0.8% | -1.9% | 0.93 | 0.0 |

## Q4. Builds (cards added to the starter)

Turn stats over normal waves and boss turns together. ">=500 / >=750": share of turns.

### typical

| build | wave | vs starter | per turn | boss/turn | turn p90 | turn p99 | turn max | >=500 / >=750 | best card | Dragon returns/wave |
|---|---|---|---|---|---|---|---|---|---|---|
| sword_wind | 759 | - | 253 | 274 | 385 | 473 | 653 | 0% / 0% | slash 408 | 0.00 |
| sword+dragon_blade | 828 | +9.1% | 276 | 294 | 448 | 591 | 719 | 5% / 0% | dragon_blade 572 | 0.85 |
| sword+dragon+iai | 992 | +30.8% | 331 | 350 | 534 | 710 | 889 | 13% / 0% | dragon_blade 632 | 0.85 |
| sword+dragon+cleave | 845 | +11.4% | 282 | 306 | 471 | 591 | 776 | 6% / 0% | cleave 700 | 0.86 |
| sword+dragon+iai+cleave | 1026 | +35.2% | 342 | 366 | 552 | 741 | 1026 | 17% / 1% | cleave 912 | 0.86 |
| sword+dragon+afterimage | 844 | +11.3% | 281 | 309 | 464 | 602 | 776 | 6% / 0% | dragon_blade 602 | 0.86 |
| sword+2cleave | 826 | +8.9% | 275 | 306 | 464 | 588 | 798 | 5% / 0% | cleave 683 | 0.00 |
| sword+cleave+iai | 962 | +26.8% | 321 | 348 | 513 | 672 | 904 | 11% / 0% | cleave 706 | 0.00 |
| sword+afterimage+iai | 940 | +24.0% | 313 | 341 | 491 | 638 | 862 | 8% / 0% | afterimage 529 | 0.00 |
| sword+tailwind+blade_dance | 776 | +2.3% | 259 | 278 | 393 | 486 | 630 | 1% / 0% | slash 434 | 0.00 |
| arrow_lightning | 579 | - | 193 | 250 | 361 | 414 | 495 | 0% / 0% | steady_aim 264 | 0.00 |
| arrow+heavy_shot | 584 | +1.0% | 195 | 271 | 427 | 571 | 692 | 3% / 0% | heavy_shot 509 | 0.00 |
| arrow+arrowstorm | 640 | +10.6% | 213 | 258 | 363 | 424 | 504 | 0% / 0% | arrowstorm 348 | 0.00 |
| arrow+heavy_shot+arrowstorm | 654 | +13.1% | 218 | 272 | 396 | 554 | 725 | 3% / 0% | heavy_shot 509 | 0.00 |
| arrow+2piercing | 660 | +14.0% | 220 | 266 | 367 | 427 | 480 | 0% / 0% | steady_aim 264 | 0.00 |
| arrow+conductor+discharge | 641 | +10.7% | 214 | 265 | 382 | 506 | 663 | 1% / 0% | steady_aim 444 | 0.00 |
| arrow+storm_call+heavens_wrath | 603 | +4.1% | 201 | 241 | 342 | 410 | 501 | 0% / 0% | steady_aim 264 | 0.00 |
| rune_lightning | 604 | - | 201 | 246 | 351 | 522 | 752 | 1% / 0% | longshot 648 | 0.00 |
| rune+rune_of_echo | 655 | +8.4% | 218 | 258 | 377 | 604 | 1066 | 2% / 0% | longshot 1002 | 0.00 |
| rune+echo+heavens_wrath | 701 | +16.1% | 234 | 268 | 408 | 573 | 1016 | 2% / 0% | longshot 906 | 0.00 |
| rune+echo+heavy_shot | 690 | +14.2% | 230 | 294 | 478 | 900 | 1827 | 6% / 2% | heavy_shot 1785 | 0.00 |
| rune+tally+discharge | 647 | +7.2% | 216 | 251 | 349 | 507 | 704 | 1% / 0% | longshot 583 | 0.00 |
| rune+conductor+discharge | 708 | +17.2% | 236 | 269 | 386 | 574 | 911 | 3% / 0% | longshot 863 | 0.00 |
| rune+2insight+rune_of_many | 693 | +14.7% | 231 | 284 | 445 | 632 | 926 | 4% / 0% | longshot 884 | 0.00 |

### red

| build | wave | vs starter | per turn | boss/turn | turn p90 | turn p99 | turn max | >=500 / >=750 | best card | Dragon returns/wave |
|---|---|---|---|---|---|---|---|---|---|---|
| sword_wind | 724 | - | 241 | 271 | 381 | 469 | 635 | 0% / 0% | slash 464 | 0.00 |
| sword+dragon_blade | 818 | +12.9% | 273 | 293 | 452 | 593 | 751 | 5% / 0% | dragon_blade 602 | 0.69 |
| sword+dragon+iai | 948 | +30.9% | 316 | 344 | 520 | 693 | 955 | 12% / 0% | dragon_blade 620 | 0.70 |
| sword+dragon+cleave | 845 | +16.7% | 282 | 307 | 477 | 597 | 760 | 6% / 0% | cleave 700 | 0.71 |
| sword+dragon+iai+cleave | 988 | +36.4% | 329 | 361 | 545 | 718 | 1001 | 15% / 1% | cleave 865 | 0.73 |
| sword+dragon+afterimage | 836 | +15.4% | 279 | 306 | 459 | 604 | 822 | 6% / 0% | dragon_blade 572 | 0.69 |
| sword+2cleave | 822 | +13.5% | 274 | 306 | 462 | 586 | 738 | 5% / 0% | cleave 632 | 0.00 |
| sword+cleave+iai | 918 | +26.8% | 306 | 344 | 513 | 677 | 961 | 11% / 0% | cleave 775 | 0.00 |
| sword+afterimage+iai | 893 | +23.4% | 298 | 338 | 488 | 643 | 823 | 8% / 0% | afterimage 567 | 0.00 |
| sword+tailwind+blade_dance | 735 | +1.5% | 245 | 273 | 385 | 473 | 637 | 0% / 0% | slash 365 | 0.00 |
| arrow_lightning | 596 | - | 199 | 254 | 362 | 417 | 495 | 0% / 0% | steady_aim 264 | 0.00 |
| arrow+heavy_shot | 602 | +1.0% | 201 | 278 | 444 | 588 | 680 | 4% / 0% | heavy_shot 509 | 0.00 |
| arrow+arrowstorm | 662 | +11.0% | 221 | 262 | 366 | 427 | 504 | 0% / 0% | arrowstorm 338 | 0.00 |
| arrow+heavy_shot+arrowstorm | 679 | +13.9% | 226 | 279 | 413 | 554 | 725 | 3% / 0% | heavy_shot 509 | 0.00 |
| arrow+2piercing | 682 | +14.5% | 227 | 270 | 369 | 424 | 489 | 0% / 0% | steady_aim 264 | 0.00 |
| arrow+conductor+discharge | 648 | +8.7% | 216 | 269 | 384 | 506 | 663 | 1% / 0% | steady_aim 456 | 0.00 |
| arrow+storm_call+heavens_wrath | 607 | +1.8% | 202 | 249 | 351 | 413 | 474 | 0% / 0% | steady_aim 264 | 0.00 |
| rune_lightning | 621 | - | 207 | 252 | 366 | 541 | 752 | 1% / 0% | longshot 648 | 0.00 |
| rune+rune_of_echo | 663 | +6.8% | 221 | 263 | 379 | 619 | 1084 | 2% / 0% | longshot 1036 | 0.00 |
| rune+echo+heavens_wrath | 702 | +13.1% | 234 | 272 | 414 | 582 | 1035 | 2% / 0% | longshot 917 | 0.00 |
| rune+echo+heavy_shot | 707 | +14.0% | 236 | 303 | 501 | 911 | 1962 | 7% / 2% | heavy_shot 1938 | 0.00 |
| rune+tally+discharge | 653 | +5.3% | 218 | 256 | 358 | 513 | 704 | 1% / 0% | longshot 593 | 0.00 |
| rune+conductor+discharge | 713 | +14.9% | 238 | 272 | 392 | 574 | 760 | 3% / 0% | longshot 712 | 0.00 |
| rune+2insight+rune_of_many | 704 | +13.5% | 235 | 287 | 456 | 646 | 927 | 5% / 0% | longshot 884 | 0.00 |

### expert

| build | wave | vs starter | per turn | boss/turn | turn p90 | turn p99 | turn max | >=500 / >=750 | best card | Dragon returns/wave |
|---|---|---|---|---|---|---|---|---|---|---|
| sword_wind | 821 | - | 274 | 295 | 420 | 504 | 635 | 1% / 0% | slash 408 | 0.00 |
| sword+dragon_blade | 898 | +9.5% | 299 | 316 | 477 | 603 | 704 | 7% / 0% | dragon_blade 533 | 0.78 |
| sword+dragon+iai | 1083 | +32.0% | 361 | 376 | 563 | 756 | 1021 | 18% / 1% | dragon_blade 632 | 0.81 |
| sword+dragon+cleave | 920 | +12.1% | 307 | 328 | 508 | 636 | 779 | 11% / 0% | cleave 700 | 0.78 |
| sword+dragon+iai+cleave | 1125 | +37.1% | 375 | 394 | 602 | 810 | 1051 | 24% / 2% | cleave 775 | 0.78 |
| sword+dragon+afterimage | 924 | +12.6% | 308 | 331 | 500 | 631 | 750 | 10% / 0% | dragon_blade 494 | 0.78 |
| sword+2cleave | 903 | +10.0% | 301 | 329 | 511 | 657 | 812 | 10% / 0% | cleave 752 | 0.00 |
| sword+cleave+iai | 1068 | +30.1% | 356 | 379 | 571 | 748 | 953 | 17% / 1% | cleave 774 | 0.00 |
| sword+afterimage+iai | 1051 | +28.1% | 350 | 374 | 537 | 706 | 934 | 14% / 0% | afterimage 606 | 0.00 |
| sword+tailwind+blade_dance | 826 | +0.7% | 275 | 299 | 429 | 504 | 588 | 1% / 0% | slash 404 | 0.00 |
| arrow_lightning | 607 | - | 202 | 259 | 362 | 417 | 470 | 0% / 0% | steady_aim 264 | 0.00 |
| arrow+heavy_shot | 612 | +0.9% | 204 | 284 | 456 | 593 | 692 | 4% / 0% | heavy_shot 509 | 0.00 |
| arrow+arrowstorm | 673 | +11.0% | 224 | 266 | 371 | 429 | 476 | 0% / 0% | arrowstorm 328 | 0.00 |
| arrow+heavy_shot+arrowstorm | 695 | +14.6% | 232 | 285 | 425 | 571 | 692 | 4% / 0% | heavy_shot 509 | 0.00 |
| arrow+2piercing | 682 | +12.4% | 227 | 278 | 372 | 427 | 468 | 0% / 0% | steady_aim 264 | 0.00 |
| arrow+conductor+discharge | 676 | +11.5% | 225 | 276 | 395 | 554 | 663 | 2% / 0% | steady_aim 444 | 0.00 |
| arrow+storm_call+heavens_wrath | 620 | +2.1% | 207 | 250 | 350 | 412 | 486 | 0% / 0% | steady_aim 264 | 0.00 |
| rune_lightning | 677 | - | 226 | 276 | 408 | 542 | 720 | 2% / 0% | longshot 583 | 0.00 |
| rune+rune_of_echo | 776 | +14.6% | 259 | 327 | 500 | 861 | 1426 | 7% / 2% | longshot 1358 | 0.00 |
| rune+echo+heavens_wrath | 796 | +17.6% | 265 | 318 | 470 | 856 | 1621 | 5% / 1% | longshot 1553 | 0.00 |
| rune+echo+heavy_shot | 797 | +17.7% | 266 | 355 | 579 | 1044 | 1707 | 11% / 3% | heavy_shot 1632 | 0.00 |
| rune+tally+discharge | 710 | +4.9% | 237 | 281 | 398 | 555 | 783 | 2% / 0% | longshot 679 | 0.00 |
| rune+conductor+discharge | 786 | +16.1% | 262 | 309 | 479 | 791 | 1181 | 7% / 1% | longshot 1079 | 0.00 |
| rune+2insight+rune_of_many | 766 | +13.1% | 255 | 309 | 476 | 642 | 908 | 5% / 0% | longshot 884 | 0.00 |

## Q5. Enemy HP

Typical player: k from matching the live decks' kill-by-turn curves = waves x1.21, bosses x1.40; from mean damage = waves x1.26, bosses x1.52.

Suggested x1.2 (waves) and x1.4 (bosses): Pinewood 120/180/240 boss 700; Meadow / Old Ruins 120/210 boss 560.

Clear rate, mean turns to kill at the suggested HP (live decks at the live HP for comparison):

| deck | player | 120 | 180 | 210 | 240 | boss 560 | boss 700 |
|---|---|---|---|---|---|---|---|
| arrow_lightning | casual | 100%, 1.01 | 100%, 1.91 | 100%, 2.00 | 100%, 2.00 | 100%, 3.52 | 100%, 3.98 |
| arrow_lightning | typical | 100%, 1.00 | 100%, 1.75 | 100%, 1.93 | 100%, 1.97 | 100%, 3.48 | 100%, 4.03 |
| arrow_lightning | red | 100%, 1.00 | 100%, 1.77 | 100%, 1.94 | 100%, 1.97 | 100%, 3.41 | 100%, 3.94 |
| arrow_lightning | expert | 100%, 1.00 | 100%, 1.66 | 100%, 1.81 | 100%, 1.95 | 100%, 3.27 | 100%, 3.92 |
| rune_lightning | casual | 100%, 1.00 | 100%, 1.76 | 100%, 1.97 | 100%, 2.00 | 100%, 3.93 | 100%, 4.40 |
| rune_lightning | typical | 100%, 1.00 | 100%, 1.43 | 100%, 1.75 | 100%, 1.95 | 100%, 3.39 | 100%, 3.95 |
| rune_lightning | red | 100%, 1.00 | 100%, 1.44 | 100%, 1.75 | 100%, 1.95 | 100%, 3.34 | 100%, 3.88 |
| rune_lightning | expert | 100%, 1.00 | 100%, 1.30 | 100%, 1.48 | 100%, 1.81 | 100%, 3.11 | 100%, 3.66 |
| sword_wind | casual | 100%, 1.57 | 100%, 2.00 | 100%, 2.01 | 100%, 2.05 | 100%, 3.66 | 100%, 4.24 |
| sword_wind | typical | 100%, 1.09 | 100%, 1.60 | 100%, 1.70 | 100%, 1.77 | 100%, 2.84 | 100%, 3.29 |
| sword_wind | red | 100%, 1.21 | 100%, 1.70 | 100%, 1.81 | 100%, 1.92 | 100%, 2.99 | 100%, 3.45 |
| sword_wind | expert | 100%, 1.16 | 100%, 1.55 | 100%, 1.59 | 100%, 1.65 | 100%, 2.72 | 100%, 3.12 |
| live arrow-lightning (live HP 100/150/175/200, 400/500) | casual | 100%, 1.01 | 100%, 1.86 | 100%, 1.86 | 100%, 2.00 | 100%, 3.44 | 100%, 4.05 |
| live arrow-lightning (live HP 100/150/175/200, 400/500) | typical | 100%, 1.00 | 100%, 1.81 | 100%, 1.83 | 100%, 1.86 | 100%, 3.21 | 100%, 3.88 |
| live rune-lightning (live HP 100/150/175/200, 400/500) | casual | 100%, 1.05 | 100%, 2.00 | 100%, 2.00 | 100%, 2.00 | 100%, 3.99 | 100%, 4.77 |
| live rune-lightning (live HP 100/150/175/200, 400/500) | typical | 100%, 1.00 | 100%, 1.39 | 100%, 1.51 | 100%, 1.69 | 100%, 2.62 | 100%, 3.17 |
