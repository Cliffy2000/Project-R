# Draft v2: simulation C tables

## Q1. Damage per turn (3-turn waves)

Each turn: mean [p10 / p50 / p90]. "<=150" and ">=500": share of all wave turns at or below 150 / at or above 500 (from the 10-turn runs).

| deck | player | T1 | T2 | T3 | per turn | wave | <=150 | >=500 |
|---|---|---|---|---|---|---|---|---|
| arrow_lightning | casual | 161 [140 / 160 / 178] | 178 [149 / 170 / 223] | 231 [156 / 217 / 333] | 190 | 570 | 7% | 0% |
| arrow_lightning | typical | 172 [147 / 169 / 206] | 183 [150 / 176 / 234] | 223 [156 / 202 / 325] | 193 | 579 | 5% | 0% |
| arrow_lightning | red | 172 [147 / 168 / 206] | 186 [151 / 176 / 237] | 239 [159 / 220 / 346] | 199 | 596 | 5% | 0% |
| arrow_lightning | expert | 183 [151 / 176 / 232] | 190 [153 / 177 / 234] | 234 [167 / 223 / 335] | 202 | 607 | 2% | 0% |
| rune_lightning | casual | 160 [140 / 154 / 185] | 155 [141 / 153 / 170] | 185 [151 / 171 / 231] | 167 | 500 | 12% | 0% |
| rune_lightning | typical | 175 [147 / 170 / 214] | 173 [146 / 164 / 208] | 181 [147 / 170 / 214] | 176 | 529 | 9% | 0% |
| rune_lightning | red | 173 [147 / 166 / 214] | 173 [148 / 164 / 213] | 196 [150 / 190 / 264] | 181 | 543 | 7% | 0% |
| rune_lightning | expert | 182 [148 / 180 / 217] | 181 [148 / 178 / 217] | 198 [154 / 194 / 236] | 187 | 561 | 6% | 0% |
| sword_wind | casual | 115 [97 / 113 / 137] | 200 [141 / 203 / 251] | 207 [149 / 208 / 262] | 174 | 523 | 18% | 0% |
| sword_wind | typical | 190 [116 / 155 / 333] | 275 [193 / 263 / 374] | 273 [193 / 262 / 374] | 246 | 738 | 6% | 0% |
| sword_wind | red | 155 [110 / 139 / 221] | 271 [195 / 261 / 367] | 278 [196 / 265 / 374] | 235 | 704 | 7% | 0% |
| sword_wind | expert | 206 [115 / 155 / 350] | 296 [205 / 271 / 411] | 292 [205 / 271 / 408] | 265 | 794 | 5% | 0% |

### 10-turn boss: mean damage by turn

| deck | player | T1 | T2 | T3 | T4 | T5 | T6 | T7 | T8 | T9 | T10 | mean | p10 / p90 over all turns |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| arrow_lightning | casual | 161 | 178 | 233 | 280 | 265 | 266 | 277 | 266 | 272 | 269 | 247 | 153 / 359 |
| arrow_lightning | typical | 172 | 184 | 223 | 266 | 272 | 275 | 277 | 275 | 279 | 275 | 250 | 158 / 361 |
| arrow_lightning | red | 172 | 186 | 236 | 280 | 277 | 278 | 279 | 275 | 282 | 276 | 254 | 158 / 362 |
| arrow_lightning | expert | 185 | 189 | 230 | 278 | 283 | 281 | 294 | 278 | 288 | 284 | 259 | 170 / 362 |
| rune_lightning | casual | 160 | 154 | 184 | 227 | 229 | 236 | 233 | 236 | 231 | 238 | 213 | 149 / 312 |
| rune_lightning | typical | 176 | 168 | 187 | 205 | 217 | 233 | 237 | 240 | 245 | 243 | 215 | 152 / 312 |
| rune_lightning | red | 175 | 169 | 199 | 226 | 236 | 247 | 244 | 249 | 246 | 250 | 224 | 153 / 325 |
| rune_lightning | expert | 184 | 176 | 198 | 226 | 247 | 249 | 252 | 264 | 256 | 262 | 231 | 155 / 329 |
| sword_wind | casual | 115 | 201 | 207 | 210 | 210 | 210 | 208 | 213 | 209 | 209 | 199 | 118 / 258 |
| sword_wind | typical | 190 | 273 | 274 | 273 | 279 | 273 | 276 | 276 | 277 | 273 | 266 | 179 / 373 |
| sword_wind | red | 155 | 270 | 279 | 272 | 277 | 275 | 279 | 272 | 275 | 276 | 263 | 173 / 368 |
| sword_wind | expert | 202 | 297 | 294 | 300 | 296 | 295 | 295 | 293 | 295 | 304 | 287 | 188 / 409 |

## Q2. Fervor timing

First yellow / first red: share of waves reaching it first on T1, T2, T3, or not in the wave. Per wave: times red was reached, red plays (elf attacks played at red), red wasted (red still unspent at turn end). Boss columns: per 10-turn fight.

| deck | player | first yellow T1/T2/T3/never | first red T1/T2/T3/never | reds reached | red plays | wasted (share) | boss: reached / plays / wasted |
|---|---|---|---|---|---|---|---|
| arrow_lightning | casual | 0%/64%/36%/0% | 0%/0%/34%/66% | 0.34 | 0.23 | 0.11 (33%) | 4.7 / 4.0 / 0.7 (15%) |
| arrow_lightning | typical | 0%/41%/39%/21% | 0%/0%/25%/75% | 0.25 | 0.19 | 0.06 (24%) | 4.2 / 3.8 / 0.5 (11%) |
| arrow_lightning | red | 1%/56%/31%/11% | 0%/0%/37%/63% | 0.37 | 0.28 | 0.09 (24%) | 4.2 / 4.2 / 0.1 (2%) |
| arrow_lightning | expert | 1%/39%/37%/23% | 0%/0%/25%/75% | 0.25 | 0.20 | 0.06 (23%) | 4.2 / 4.1 / 0.1 (1%) |
| rune_lightning | casual | 0%/21%/62%/17% | 0%/0%/14%/86% | 0.14 | 0.05 | 0.10 (67%) | 3.5 / 2.6 / 1.0 (27%) |
| rune_lightning | typical | 0%/8%/24%/68% | 0%/0%/6%/94% | 0.06 | 0.03 | 0.03 (44%) | 2.8 / 2.1 / 0.6 (22%) |
| rune_lightning | red | 0%/17%/33%/49% | 0%/0%/14%/86% | 0.14 | 0.10 | 0.05 (33%) | 3.1 / 2.8 / 0.3 (10%) |
| rune_lightning | expert | 0%/9%/27%/64% | 0%/0%/10%/90% | 0.10 | 0.06 | 0.04 (42%) | 3.0 / 2.8 / 0.2 (7%) |
| sword_wind | casual | 67%/33%/0%/0% | 8%/89%/3%/0% | 2.01 | 1.68 | 0.33 (16%) | 9.0 / 7.9 / 1.1 (12%) |
| sword_wind | typical | 86%/14%/0%/0% | 31%/69%/0%/0% | 2.64 | 2.08 | 0.56 (21%) | 11.1 / 8.9 / 2.2 (19%) |
| sword_wind | red | 92%/8%/0%/0% | 21%/79%/0%/0% | 2.54 | 2.17 | 0.37 (15%) | 10.6 / 9.1 / 1.5 (15%) |
| sword_wind | expert | 92%/9%/0%/0% | 34%/66%/0%/0% | 2.93 | 2.70 | 0.23 (8%) | 12.1 / 11.0 / 1.0 (9%) |

Gauge level at turn start (share none/white/yellow), typical: arrow_lightning T2 63/37/0, T3 21/38/41; rune_lightning T2 83/17/0, T3 59/33/8; sword_wind T2 0/14/86, T3 0/0/100.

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
| rune_lightning | chain_lightning | 2.55 | 62.3 | 30% | 62 / 65 / 63 / - | 80/18/2/0 | 88 |
| rune_lightning | thunderbolt | 1.81 | 52.8 | 18% | 54 / 52 / 45 / 45 | 66/26/8/0 | 74 |
| rune_lightning | longshot | 1.22 | 65.2 | 15% | 43 / 77 / 76 / 192 | 42/34/22/2 | 367 |
| rune_lightning | twin_shot | 1.44 | 41.0 | 11% | 36 / 43 / 63 / 115 | 61/29/10/1 | 216 |
| rune_lightning | spark | 2.11 | 24.0 | 10% | 24 / 24 / 24 / 24 | 82/16/2/0 | 24 |
| rune_lightning | volley | 0.66 | 33.0 | 8% | 63 / 70 / 102 / - | 79/15/5/0 | 172 |
| rune_lightning | static_charge | 1.15 | 36.0 | 8% | 36 / 36 / 36 / 36 | 77/18/5/0 | 36 |
| rune_lightning | gather_rune | 1.34 | 0.0 | 0% | 0 / 0 / 0 / - | 80/17/2/0 | 0 |
| rune_lightning | rune_of_many | 0.39 | 0.0 | 0% | 0 / 0 / 0 / 0 | 27/54/17/2 | 0 |
| sword_wind | slash | 2.45 | 138.8 | 40% | 65 / 61 / 103 / 144 | 3/8/33/56 | 368 |
| sword_wind | pursuit | 2.24 | 82.0 | 22% | 59 / 53 / 77 / 97 | 17/16/60/7 | 283 |
| sword_wind | blade_dance | 0.70 | 164.6 | 10% | 45 / 80 / 78 / 150 | 4/27/31/38 | 257 |
| sword_wind | cross_slash | 0.92 | 96.8 | 8% | 28 / 47 / 55 / 124 | 8/14/55/23 | 232 |
| sword_wind | jab | 1.30 | 48.6 | 8% | 23 / 38 / 50 / 128 | 22/10/63/5 | 269 |
| sword_wind | gale | 2.23 | 24.2 | 7% | 20 / 26 / 27 / 21 | 20/8/47/25 | 30 |
| sword_wind | cutting_wind | 0.58 | 51.0 | 4% | - / 43 / 52 / 55 | 0/15/79/6 | 84 |
| sword_wind | iai_slash | 1.40 | 0.0 | 0% | 0 / 0 / 0 / 0 | 33/8/56/3 | 0 |
| sword_wind | updraft | 1.35 | 0.0 | 0% | 0 / 0 / 0 / 0 | 22/4/51/23 | 0 |

### Swap tests: one basic card (Longshot / Slash) replaced; change in 3-turn wave damage

| card | rarity | in arrow_lightning | in rune_lightning | in sword_wind | sword, red-chaser | sword, casual | plays/wave (home) | dmg/action (home) |
|---|---|---|---|---|---|---|---|---|
| blade_dance | common |  |  | +1.8% | +0.3% | -1.7% | 1.33 | 135.9 |
| chain_lightning | common | +0.6% | +5.3% |  |  |  | 4.29 | 63.3 |
| cutting_wind | common |  |  | -1.7% | -2.4% | -2.2% | 1.21 | 50.9 |
| gale | common |  |  | -0.4% | -0.9% | -1.9% | 3.26 | 23.9 |
| gather_rune | common |  | +0.6% |  |  |  | 2.79 | 0.0 |
| insight_rune | common |  | +1.9% |  |  |  | 0.97 | 0.0 |
| jab | common |  |  | -1.2% | -1.6% | -1.7% | 1.94 | 57.6 |
| pursuit | common |  |  | +0.6% | +0.0% | +2.0% | 3.25 | 83.2 |
| spark | common | -0.4% | +0.8% |  |  |  | 3.01 | 24.0 |
| static_charge | common | +1.0% | +8.2% |  |  |  | 2.78 | 48.0 |
| steady_aim | common | -0.3% |  |  |  |  | 1.56 | 64.1 |
| thunderbolt | common | -1.9% | +0.5% |  |  |  | 2.64 | 53.4 |
| twin_shot | common | +2.1% |  |  |  |  | 2.34 | 47.6 |
| updraft | common |  |  | -1.2% | -2.0% | -2.5% | 1.87 | 0.0 |
| volley | common | +7.4% |  |  |  |  | 1.57 | 36.1 |
| cleave | uncommon | -0.1% | -0.6% | +13.8% | +15.9% | -0.7% | 1.29 | 142.8 |
| cross_slash | uncommon | +1.8% | -0.6% | +0.5% | -0.1% | +2.4% | 0.39 | 39.3 |
| discharge | uncommon | +0.5% | +15.1% | -1.7% | -2.2% | -3.0% | 1.50 | 110.8 |
| heavy_shot | uncommon | +3.1% | +4.2% | +44.4% | +46.3% | +3.7% | 1.28 | 220.5 |
| iai_slash | uncommon | +19.7% | +20.1% | +20.9% | +17.1% | -2.5% | 2.79 | 0.0 |
| piercing_arrow | uncommon | +8.7% | +5.5% | +2.5% | +2.4% | +4.5% | 2.28 | 58.5 |
| rune_of_many | uncommon | +0.4% | -0.2% | +0.3% | -0.8% | -2.5% | 0.49 | 0.0 |
| storm_call | uncommon | +5.8% | +10.1% | +2.8% | +1.9% | +2.0% | 1.41 | 60.0 |
| tailwind | uncommon | +6.7% | +1.1% | +3.5% | +2.8% | -2.5% | 0.81 | 0.0 |
| tally_rune | uncommon | +6.0% | +0.7% | +1.5% | +0.2% | -2.5% | 0.83 | 0.0 |
| afterimage | rare | +1.5% | -0.7% | +8.5% | +10.2% | +8.3% | 1.06 | 247.5 |
| arrowstorm | rare | +6.7% | +20.8% | -0.2% | -1.0% | -5.0% | 1.21 | 74.9 |
| conductor | rare | +14.2% | +10.2% | +1.5% | +0.2% | -2.5% | 1.03 | 0.0 |
| dragon_blade | rare | +3.6% | -0.1% | +12.3% | +16.1% | +7.0% | 1.48 | 148.8 |
| heavens_wrath | rare | +0.1% | +10.7% | -1.2% | -2.0% | -9.0% | 1.44 | 72.5 |
| rune_of_echo | rare | +2.7% | +1.7% | +1.5% | +0.2% | -2.5% | 0.17 | 0.0 |

## Q4. Builds (cards added to the starter)

Turn stats over normal waves and boss turns together. ">=500 / >=750": share of turns.

### typical

| build | wave | vs starter | per turn | boss/turn | turn p90 | turn p99 | turn max | >=500 / >=750 | best card | Dragon returns/wave |
|---|---|---|---|---|---|---|---|---|---|---|
| sword_wind | 738 | - | 246 | 266 | 373 | 457 | 584 | 0% / 0% | slash 408 | 0.00 |
| sword+dragon_blade | 808 | +9.5% | 269 | 288 | 439 | 572 | 714 | 4% / 0% | dragon_blade 602 | 0.85 |
| sword+dragon+iai | 970 | +31.4% | 323 | 341 | 523 | 697 | 889 | 12% / 0% | dragon_blade 632 | 0.85 |
| sword+dragon+cleave | 846 | +14.7% | 282 | 307 | 479 | 600 | 848 | 7% / 0% | cleave 773 | 0.86 |
| sword+dragon+iai+cleave | 1027 | +39.1% | 342 | 366 | 557 | 743 | 1122 | 17% / 1% | cleave 1008 | 0.86 |
| sword+dragon+afterimage | 829 | +12.3% | 276 | 302 | 457 | 596 | 797 | 5% / 0% | dragon_blade 602 | 0.86 |
| sword+2cleave | 841 | +14.0% | 280 | 315 | 486 | 614 | 821 | 7% / 0% | cleave 584 | 0.00 |
| sword+cleave+iai | 960 | +30.1% | 320 | 349 | 523 | 687 | 932 | 12% / 0% | cleave 659 | 0.00 |
| sword+afterimage+iai | 919 | +24.5% | 306 | 333 | 481 | 626 | 833 | 7% / 0% | afterimage 520 | 0.00 |
| sword+tailwind+blade_dance | 754 | +2.2% | 251 | 270 | 381 | 469 | 594 | 0% / 0% | slash 404 | 0.00 |
| arrow_lightning | 579 | - | 193 | 250 | 361 | 414 | 495 | 0% / 0% | steady_aim 264 | 0.00 |
| arrow+heavy_shot | 584 | +1.0% | 195 | 271 | 427 | 571 | 692 | 3% / 0% | heavy_shot 509 | 0.00 |
| arrow+arrowstorm | 611 | +5.7% | 204 | 253 | 359 | 417 | 501 | 0% / 0% | steady_aim 264 | 0.00 |
| arrow+heavy_shot+arrowstorm | 625 | +8.0% | 208 | 267 | 393 | 554 | 725 | 2% / 0% | heavy_shot 509 | 0.00 |
| arrow+2piercing | 660 | +14.0% | 220 | 266 | 367 | 427 | 480 | 0% / 0% | steady_aim 264 | 0.00 |
| arrow+conductor+discharge | 641 | +10.7% | 214 | 265 | 382 | 506 | 663 | 1% / 0% | steady_aim 444 | 0.00 |
| arrow+storm_call+heavens_wrath | 603 | +4.1% | 201 | 241 | 342 | 410 | 501 | 0% / 0% | steady_aim 264 | 0.00 |
| rune_lightning | 529 | - | 176 | 215 | 312 | 404 | 537 | 0% / 0% | longshot 432 | 0.00 |
| rune+rune_of_echo | 536 | +1.3% | 179 | 215 | 308 | 396 | 536 | 0% / 0% | longshot 474 | 0.00 |
| rune+echo+heavens_wrath | 575 | +8.7% | 192 | 219 | 297 | 391 | 563 | 0% / 0% | longshot 442 | 0.00 |
| rune+echo+heavy_shot | 551 | +4.2% | 184 | 239 | 376 | 554 | 806 | 2% / 0% | heavy_shot 764 | 0.00 |
| rune+tally+discharge | 603 | +14.1% | 201 | 230 | 325 | 412 | 520 | 0% / 0% | longshot 399 | 0.00 |
| rune+conductor+discharge | 671 | +26.9% | 224 | 247 | 351 | 574 | 638 | 2% / 0% | discharge 448 | 0.00 |
| rune+2insight+rune_of_many | 539 | +2.0% | 180 | 224 | 329 | 438 | 611 | 0% / 0% | longshot 517 | 0.00 |

### red

| build | wave | vs starter | per turn | boss/turn | turn p90 | turn p99 | turn max | >=500 / >=750 | best card | Dragon returns/wave |
|---|---|---|---|---|---|---|---|---|---|---|
| sword_wind | 704 | - | 235 | 263 | 368 | 457 | 635 | 0% / 0% | slash 448 | 0.00 |
| sword+dragon_blade | 801 | +13.8% | 267 | 287 | 446 | 579 | 737 | 5% / 0% | dragon_blade 602 | 0.69 |
| sword+dragon+iai | 930 | +32.1% | 310 | 336 | 511 | 684 | 921 | 11% / 0% | dragon_blade 620 | 0.70 |
| sword+dragon+cleave | 851 | +20.9% | 284 | 309 | 480 | 614 | 833 | 7% / 0% | cleave 773 | 0.71 |
| sword+dragon+iai+cleave | 993 | +41.1% | 331 | 362 | 548 | 730 | 1103 | 16% / 1% | cleave 956 | 0.73 |
| sword+dragon+afterimage | 824 | +17.0% | 275 | 301 | 456 | 597 | 822 | 6% / 0% | dragon_blade 602 | 0.69 |
| sword+2cleave | 843 | +19.7% | 281 | 314 | 480 | 614 | 818 | 7% / 0% | cleave 755 | 0.00 |
| sword+cleave+iai | 925 | +31.3% | 308 | 346 | 523 | 680 | 1027 | 12% / 0% | cleave 773 | 0.00 |
| sword+afterimage+iai | 874 | +24.1% | 291 | 331 | 482 | 636 | 876 | 7% / 0% | afterimage 576 | 0.00 |
| sword+tailwind+blade_dance | 716 | +1.7% | 239 | 265 | 373 | 457 | 601 | 0% / 0% | slash 404 | 0.00 |
| arrow_lightning | 596 | - | 199 | 254 | 362 | 417 | 495 | 0% / 0% | steady_aim 264 | 0.00 |
| arrow+heavy_shot | 602 | +1.0% | 201 | 278 | 444 | 588 | 680 | 4% / 0% | heavy_shot 509 | 0.00 |
| arrow+arrowstorm | 643 | +7.8% | 214 | 258 | 362 | 423 | 499 | 0% / 0% | steady_aim 264 | 0.00 |
| arrow+heavy_shot+arrowstorm | 661 | +10.9% | 220 | 275 | 410 | 554 | 725 | 3% / 0% | heavy_shot 509 | 0.00 |
| arrow+2piercing | 682 | +14.5% | 227 | 270 | 369 | 424 | 489 | 0% / 0% | steady_aim 264 | 0.00 |
| arrow+conductor+discharge | 648 | +8.7% | 216 | 269 | 384 | 506 | 663 | 1% / 0% | steady_aim 456 | 0.00 |
| arrow+storm_call+heavens_wrath | 607 | +1.8% | 202 | 249 | 351 | 413 | 474 | 0% / 0% | steady_aim 264 | 0.00 |
| rune_lightning | 543 | - | 181 | 224 | 325 | 408 | 537 | 0% / 0% | longshot 432 | 0.00 |
| rune+rune_of_echo | 548 | +1.0% | 183 | 222 | 320 | 407 | 652 | 0% / 0% | longshot 604 | 0.00 |
| rune+echo+heavens_wrath | 579 | +6.7% | 193 | 227 | 313 | 396 | 652 | 0% / 0% | longshot 604 | 0.00 |
| rune+echo+heavy_shot | 570 | +5.0% | 190 | 249 | 404 | 556 | 839 | 3% / 0% | heavy_shot 764 | 0.00 |
| rune+tally+discharge | 607 | +11.9% | 202 | 237 | 332 | 420 | 550 | 0% / 0% | longshot 399 | 0.00 |
| rune+conductor+discharge | 673 | +24.1% | 224 | 254 | 358 | 574 | 638 | 2% / 0% | longshot 474 | 0.00 |
| rune+2insight+rune_of_many | 551 | +1.5% | 184 | 230 | 340 | 453 | 625 | 0% / 0% | longshot 582 | 0.00 |

### expert

| build | wave | vs starter | per turn | boss/turn | turn p90 | turn p99 | turn max | >=500 / >=750 | best card | Dragon returns/wave |
|---|---|---|---|---|---|---|---|---|---|---|
| sword_wind | 794 | - | 265 | 287 | 409 | 484 | 635 | 0% / 0% | slash 408 | 0.00 |
| sword+dragon_blade | 879 | +10.7% | 293 | 308 | 471 | 587 | 687 | 6% / 0% | dragon_blade 533 | 0.78 |
| sword+dragon+iai | 1062 | +33.8% | 354 | 367 | 549 | 739 | 987 | 16% / 1% | dragon_blade 620 | 0.81 |
| sword+dragon+cleave | 923 | +16.3% | 308 | 330 | 525 | 683 | 836 | 12% / 0% | cleave 773 | 0.79 |
| sword+dragon+iai+cleave | 1132 | +42.7% | 377 | 398 | 612 | 844 | 1125 | 24% / 3% | cleave 856 | 0.81 |
| sword+dragon+afterimage | 908 | +14.4% | 303 | 325 | 493 | 620 | 741 | 9% / 0% | afterimage 555 | 0.80 |
| sword+2cleave | 921 | +16.1% | 307 | 337 | 537 | 706 | 890 | 12% / 0% | cleave 830 | 0.00 |
| sword+cleave+iai | 1076 | +35.6% | 359 | 382 | 582 | 791 | 1109 | 19% / 2% | cleave 1032 | 0.00 |
| sword+afterimage+iai | 1034 | +30.3% | 345 | 367 | 521 | 698 | 809 | 12% / 0% | afterimage 590 | 0.00 |
| sword+tailwind+blade_dance | 803 | +1.1% | 268 | 290 | 414 | 486 | 564 | 1% / 0% | slash 404 | 0.00 |
| arrow_lightning | 607 | - | 202 | 259 | 362 | 417 | 470 | 0% / 0% | steady_aim 264 | 0.00 |
| arrow+heavy_shot | 612 | +0.9% | 204 | 284 | 456 | 593 | 692 | 4% / 0% | heavy_shot 509 | 0.00 |
| arrow+arrowstorm | 652 | +7.5% | 217 | 262 | 363 | 428 | 486 | 0% / 0% | steady_aim 264 | 0.00 |
| arrow+heavy_shot+arrowstorm | 674 | +11.1% | 225 | 281 | 422 | 571 | 659 | 4% / 0% | heavy_shot 509 | 0.00 |
| arrow+2piercing | 682 | +12.4% | 227 | 278 | 372 | 427 | 468 | 0% / 0% | steady_aim 264 | 0.00 |
| arrow+conductor+discharge | 676 | +11.5% | 225 | 276 | 395 | 554 | 663 | 2% / 0% | steady_aim 444 | 0.00 |
| arrow+storm_call+heavens_wrath | 620 | +2.1% | 207 | 250 | 350 | 412 | 486 | 0% / 0% | steady_aim 264 | 0.00 |
| rune_lightning | 561 | - | 187 | 231 | 329 | 405 | 488 | 0% / 0% | longshot 367 | 0.00 |
| rune+rune_of_echo | 576 | +2.7% | 192 | 238 | 331 | 412 | 542 | 0% / 0% | longshot 474 | 0.00 |
| rune+echo+heavens_wrath | 598 | +6.6% | 199 | 238 | 326 | 412 | 607 | 0% / 0% | longshot 539 | 0.00 |
| rune+echo+heavy_shot | 589 | +4.9% | 196 | 261 | 422 | 584 | 807 | 3% / 0% | heavy_shot 764 | 0.00 |
| rune+tally+discharge | 636 | +13.4% | 212 | 247 | 341 | 427 | 518 | 0% / 0% | longshot 399 | 0.00 |
| rune+conductor+discharge | 709 | +26.4% | 236 | 270 | 385 | 578 | 618 | 4% / 0% | longshot 518 | 0.00 |
| rune+2insight+rune_of_many | 572 | +1.9% | 191 | 239 | 344 | 441 | 565 | 0% / 0% | longshot 517 | 0.00 |

## Q5. Enemy HP

Typical player: k from matching the live decks' kill-by-turn curves = waves x1.15, bosses x1.32; from mean damage = waves x1.20, bosses x1.44.

Suggested x1.15 (waves) and x1.3 (bosses): Pinewood 115/175/230 boss 650; Meadow / Old Ruins 115/200 boss 520.

Clear rate, mean turns to kill at the suggested HP (live decks at the live HP for comparison):

| deck | player | 115 | 175 | 200 | 230 | boss 520 | boss 650 |
|---|---|---|---|---|---|---|---|
| arrow_lightning | casual | 100%, 1.01 | 100%, 1.80 | 100%, 1.95 | 100%, 2.00 | 100%, 3.30 | 100%, 3.83 |
| arrow_lightning | typical | 100%, 1.00 | 100%, 1.61 | 100%, 1.87 | 100%, 1.93 | 100%, 3.25 | 100%, 3.83 |
| arrow_lightning | red | 100%, 1.00 | 100%, 1.61 | 100%, 1.88 | 100%, 1.94 | 100%, 3.20 | 100%, 3.75 |
| arrow_lightning | expert | 100%, 1.00 | 100%, 1.46 | 100%, 1.75 | 100%, 1.86 | 100%, 3.08 | 100%, 3.78 |
| rune_lightning | casual | 100%, 1.00 | 100%, 1.75 | 100%, 1.96 | 100%, 2.00 | 100%, 3.77 | 100%, 4.15 |
| rune_lightning | typical | 100%, 1.00 | 100%, 1.56 | 100%, 1.80 | 100%, 2.00 | 100%, 3.47 | 100%, 4.04 |
| rune_lightning | red | 100%, 1.00 | 100%, 1.59 | 100%, 1.81 | 100%, 2.00 | 100%, 3.38 | 100%, 3.99 |
| rune_lightning | expert | 100%, 1.00 | 100%, 1.42 | 100%, 1.72 | 100%, 1.98 | 100%, 3.20 | 100%, 3.95 |
| sword_wind | casual | 100%, 1.53 | 100%, 2.00 | 100%, 2.00 | 100%, 2.04 | 100%, 3.47 | 100%, 4.10 |
| sword_wind | typical | 100%, 1.06 | 100%, 1.57 | 100%, 1.67 | 100%, 1.76 | 100%, 2.78 | 100%, 3.17 |
| sword_wind | red | 100%, 1.16 | 100%, 1.69 | 100%, 1.76 | 100%, 1.92 | 100%, 2.95 | 100%, 3.28 |
| sword_wind | expert | 100%, 1.09 | 100%, 1.56 | 100%, 1.59 | 100%, 1.65 | 100%, 2.59 | 100%, 3.04 |
| live arrow-lightning (live HP 100/150/175/200, 400/500) | casual | 100%, 1.01 | 100%, 1.86 | 100%, 1.86 | 100%, 2.00 | 100%, 3.44 | 100%, 4.05 |
| live arrow-lightning (live HP 100/150/175/200, 400/500) | typical | 100%, 1.00 | 100%, 1.81 | 100%, 1.83 | 100%, 1.86 | 100%, 3.21 | 100%, 3.88 |
| live rune-lightning (live HP 100/150/175/200, 400/500) | casual | 100%, 1.05 | 100%, 2.00 | 100%, 2.00 | 100%, 2.00 | 100%, 3.99 | 100%, 4.77 |
| live rune-lightning (live HP 100/150/175/200, 400/500) | typical | 100%, 1.00 | 100%, 1.39 | 100%, 1.51 | 100%, 1.69 | 100%, 2.62 | 100%, 3.17 |
