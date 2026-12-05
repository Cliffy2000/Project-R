
### Output, unlimited HP (v2)

| deck | rules | t1 | t2 | t3 | 3-turn wave (p10-p90) | 10-turn boss |
|---|---|---|---|---|---|---|
| arrow_lightning | draft | 201 ±37 | 276 ±83 | 327 ±104 | 804 (628-981) | 2920 |
| rune_lightning | draft | 208 ±48 | 278 ±80 | 304 ±90 | 789 (643-948) | 2807 |
| sword_wind | draft | 215 ±51 | 286 ±51 | 284 ±49 | 786 (693-884) | 2695 |

scale: live3 583 draft3 793 f3 1.36; live10 1821 draft10 2808 f10 1.54; scaled {'100': 135, '150': 205, '175': 240, '200': 270, '400': 615, '500': 770}

### Fervor at turn start (none/white/yellow %), red reached by turn 1/2/3, red turns, damage share at red

| deck | turn 1 | turn 2 | turn 3 | red by t1/t2/t3 | boss: red ever, first-red turn median | share of damage at red (3t / boss) |
|---|---|---|---|---|---|---|
| arrow_lightning | 100/0/0 | 6/28/67 | 0/0/100 | 0/37/78% | 100%, t3 | 17% / 23% |
| arrow_lightning (draftDefaultRed) | 100/0/0 | 6/28/67 | 0/0/100 | 0/37/78% | 100%, t3 | 17% / 23% |
| rune_lightning | 100/0/0 | 12/35/53 | 0/1/99 | 0/27/62% | 100%, t3 | 5% / 10% |
| rune_lightning (draftDefaultRed) | 100/0/0 | 12/35/53 | 0/1/99 | 0/27/62% | 100%, t3 | 5% / 10% |
| sword_wind | 100/0/0 | 0/4/96 | 0/0/100 | 37/100/100% | 100%, t2 | 34% / 37% |
| sword_wind (draftDefaultRed) | 100/0/0 | 0/4/96 | 0/0/100 | 37/100/100% | 100%, t2 | 56% / 60% |

### Kills (clear rate, mean kill turn)

| deck | rules | HP | turns | clear | mean kill turn | kill-turn distribution |
|---|---|---|---|---|---|---|
| arrow_lightning | draft | 135 | 3 | 100.0% | 1.00 | t1: 100% |
| arrow_lightning | draft | 205 | 3 | 100.0% | 1.64 | t1: 36%, t2: 64% |
| arrow_lightning | draft | 240 | 3 | 100.0% | 1.90 | t1: 10%, t2: 90% |
| arrow_lightning | draft | 270 | 3 | 100.0% | 1.91 | t1: 9%, t2: 91% |
| arrow_lightning | draft | 615 | 10 | 100.0% | 3.06 | t2: 7%, t3: 80%, t4: 13% |
| arrow_lightning | draft | 770 | 10 | 100.0% | 3.56 | t3: 45%, t4: 55%, t5: 1% |
| rune_lightning | draft | 135 | 3 | 100.0% | 1.00 | t1: 100% |
| rune_lightning | draft | 205 | 3 | 100.0% | 1.52 | t1: 48%, t2: 52% |
| rune_lightning | draft | 240 | 3 | 100.0% | 1.71 | t1: 29%, t2: 71% |
| rune_lightning | draft | 270 | 3 | 100.0% | 1.80 | t1: 20%, t2: 80% |
| rune_lightning | draft | 615 | 10 | 100.0% | 3.07 | t2: 4%, t3: 86%, t4: 11% |
| rune_lightning | draft | 770 | 10 | 100.0% | 3.62 | t3: 38%, t4: 61%, t5: 1% |
| sword_wind | draft | 135 | 3 | 100.0% | 1.01 | t1: 99%, t2: 1% |
| sword_wind | draft | 205 | 3 | 100.0% | 1.48 | t1: 52%, t2: 48% |
| sword_wind | draft | 240 | 3 | 100.0% | 1.70 | t1: 30%, t2: 70% |
| sword_wind | draft | 270 | 3 | 100.0% | 1.85 | t1: 15%, t2: 85% |
| sword_wind | draft | 615 | 10 | 100.0% | 3.00 | t2: 2%, t3: 96%, t4: 2% |
| sword_wind | draft | 770 | 10 | 100.0% | 3.56 | t3: 44%, t4: 56% |

### Red rule: this version vs draftDefaultRed

| deck | 3-turn this | 3-turn alt | this/alt | boss this | boss alt | this/alt | red share this / alt |
|---|---|---|---|---|---|---|---|
| arrow_lightning | 804 | 804 | 1.00 | 2920 | 2920 | 1.00 | 17% / 17% |
| rune_lightning | 789 | 789 | 1.00 | 2807 | 2807 | 1.00 | 5% / 5% |
| sword_wind | 786 | 907 | 0.87 | 2695 | 3148 | 0.86 | 34% / 56% |

### Card values (one copy swapped for the basic; 3-turn waves; boss delta in brackets)

| card | rarity | cost | deck (replaces) | plays/wave | delta per wave | delta per play | worth/action vs basic | boss delta |
|---|---|---|---|---|---|---|---|---|
| twin_shot | common | 1 | arrow_lightning (longshot) | 1.05 | +37 (+5%) | +35 | 1.50 | +70 |
| steady_aim | common | 1 | arrow_lightning (longshot) | 1.09 | +7 (+1%) | +7 | 1.09 | +17 |
| piercing_arrow | uncommon | 1 | arrow_lightning (longshot) | 1.07 | +37 (+5%) | +34 | 1.50 | +67 |
| volley | common | 2 | arrow_lightning (longshot) | 1.16 | +110 (+14%) | +94 | 1.68 | +330 |
| heavy_shot | uncommon | 2 | arrow_lightning (longshot) | 0.92 | +15 (+2%) | +16 | 1.12 | +60 |
| arrowstorm | rare | 2 | arrow_lightning (longshot) | 0.75 | +18 (+2%) | +24 | 1.17 | -11 |
| gather_rune | common | 0 | arrow_lightning (longshot) | 1.40 | +18 (+2%) | +13 | n/a (0 cost) | +57 |
| insight_rune | common | 0 | arrow_lightning (longshot) | 1.45 | +30 (+4%) | +21 | n/a (0 cost) | +77 |
| rune_of_many | uncommon | 1 | arrow_lightning (longshot) | 1.17 | +85 (+11%) | +73 | 2.05 | +207 |
| tally_rune | uncommon | 0 | arrow_lightning (longshot) | 1.35 | +34 (+4%) | +25 | n/a (0 cost) | +99 |
| rune_of_echo | rare | 0 | arrow_lightning (longshot) | 1.36 | +16 (+2%) | +12 | n/a (0 cost) | +34 |
| twin_shot | common | 1 | rune_lightning (longshot) | 1.11 | -11 (-1%) | -10 | 0.93 | -46 |
| steady_aim | common | 1 | rune_lightning (longshot) | 1.42 | +131 (+17%) | +92 | 1.71 | +438 |
| piercing_arrow | uncommon | 1 | rune_lightning (longshot) | 1.13 | -6 (-1%) | -5 | 0.96 | -50 |
| volley | common | 2 | rune_lightning (longshot) | 1.28 | +30 (+4%) | +24 | 1.09 | +82 |
| heavy_shot | uncommon | 2 | rune_lightning (longshot) | 1.26 | +78 (+10%) | +62 | 1.24 | +279 |
| arrowstorm | rare | 2 | rune_lightning (longshot) | 1.27 | +92 (+12%) | +72 | 1.28 | +231 |
| gather_rune | common | 0 | rune_lightning (longshot) | 1.39 | -7 (-1%) | -5 | n/a (0 cost) | -42 |
| insight_rune | common | 0 | rune_lightning (longshot) | 1.50 | +2 (+0%) | +2 | n/a (0 cost) | +2 |
| rune_of_many | uncommon | 1 | rune_lightning (longshot) | 1.30 | +70 (+9%) | +54 | 1.41 | +178 |
| tally_rune | uncommon | 0 | rune_lightning (longshot) | 1.37 | +15 (+2%) | +11 | n/a (0 cost) | +5 |
| rune_of_echo | rare | 0 | rune_lightning (longshot) | 1.43 | +137 (+17%) | +96 | n/a (0 cost) | +341 |
| jab | common | 1 | sword_wind (slash) | 0.27 | -11 (-1%) | - | rarely played | -28 |
| pursuit | common | 1 | sword_wind (slash) | 1.09 | +5 (+1%) | +4 | 1.04 | -3 |
| blade_dance | common | 2 | sword_wind (slash) | 1.03 | +9 (+1%) | +8 | 1.04 | +35 |
| cross_slash | uncommon | 1 | sword_wind (slash) | 1.27 | +9 (+1%) | +7 | 1.07 | +23 |
| cleave | uncommon | 2 | sword_wind (slash) | 1.38 | +124 (+16%) | +90 | 1.41 | +416 |
| iai_slash | uncommon | 1 | sword_wind (slash) | 1.43 | +61 (+8%) | +43 | 1.39 | +181 |
| afterimage | rare | 1 | sword_wind (slash) | 1.38 | +79 (+10%) | +58 | 1.52 | +287 |
| dragon_blade | rare | 2 | sword_wind (slash) | 1.79 | +128 (+16%) | +72 | 1.33 | +292 |
| spark | common | 1 | arrow_lightning (thunderbolt) | 0.14 | +1 (+0%) | - | rarely played | -13 |
| chain_lightning | common | 1 | arrow_lightning (thunderbolt) | 0.30 | +3 (+0%) | +9 | 1.31 | +7 |
| static_charge | common | 1 | arrow_lightning (thunderbolt) | 0.42 | +5 (+1%) | +12 | 1.42 | +12 |
| discharge | uncommon | 1 | arrow_lightning (thunderbolt) | 0.34 | +4 (+0%) | +11 | 1.40 | -3 |
| storm_call | uncommon | 2 | arrow_lightning (thunderbolt) | 0.35 | +4 (+1%) | +12 | 1.21 | +6 |
| conductor | rare | 1 | arrow_lightning (thunderbolt) | 0.25 | +5 (+1%) | - | rarely played | +17 |
| heavens_wrath | rare | 2 | arrow_lightning (thunderbolt) | 0.23 | +2 (+0%) | - | 1.18 | -11 |
| spark | common | 1 | rune_lightning (thunderbolt) | 0.14 | -11 (-1%) | - | rarely played | -26 |
| chain_lightning | common | 1 | rune_lightning (thunderbolt) | 0.58 | -9 (-1%) | -16 | 0.77 | -5 |
| static_charge | common | 1 | rune_lightning (thunderbolt) | 0.79 | +10 (+1%) | +13 | 1.18 | +25 |
| discharge | uncommon | 1 | rune_lightning (thunderbolt) | 1.27 | +193 (+24%) | +151 | 3.22 | +507 |
| storm_call | uncommon | 2 | rune_lightning (thunderbolt) | 0.38 | -9 (-1%) | -24 | 0.82 | -16 |
| conductor | rare | 1 | rune_lightning (thunderbolt) | 0.10 | -6 (-1%) | - | rarely played | -16 |
| heavens_wrath | rare | 2 | rune_lightning (thunderbolt) | 0.98 | +94 (+12%) | +96 | 1.70 | +247 |
| updraft | common | 1 | sword_wind (cutting_wind) | 0.30 | +2 (+0%) | - | rarely played | +6 |
| gale | common | 1 | sword_wind (cutting_wind) | 1.14 | +23 (+3%) | +20 | 1.53 | +74 |
| tailwind | uncommon | 1 | sword_wind (cutting_wind) | 1.32 | +43 (+5%) | +32 | 1.85 | +133 |

### Altered decks (cards added)

| deck | added | 3-turn wave | boss | turn p99 | turn p99.9 | turn max | turns >= 1000 | >= 2000 | biggest card |
|---|---|---|---|---|---|---|---|---|---|
| sword_wind | - | 786 | 2696 | 400 | 443 | 536 | 0.0% | 0.00% | 427 (slash) |
| sword_wind | dragon_blade | 894 | 2948 | 523 | 577 | 651 | 0.0% | 0.00% | 517 (dragon_blade) |
| sword_wind | afterimage | 850 | 2923 | 474 | 534 | 562 | 0.0% | 0.00% | 506 (afterimage) |
| sword_wind | cleave+cleave | 931 | 3171 | 624 | 725 | 778 | 0.0% | 0.00% | 722 (cleave) |
| sword_wind | tailwind | 808 | 2772 | 411 | 455 | 546 | 0.0% | 0.00% | 427 (slash) |
| sword_wind | tailwind+blade_dance | 805 | 2783 | 404 | 451 | 551 | 0.0% | 0.00% | 427 (slash) |
| sword_wind | iai_slash+dragon_blade | 967 | 3160 | 554 | 616 | 700 | 0.0% | 0.00% | 513 (dragon_blade) |
| sword_wind | cleave+cleave+iai_slash | 1036 | 3503 | 652 | 750 | 828 | 0.0% | 0.00% | 764 (cleave) |
| sword_wind | afterimage+tailwind+dragon_blade | 931 | 3119 | 531 | 585 | 733 | 0.0% | 0.00% | 513 (dragon_blade) |
| arrow_lightning | - | 802 | 2930 | 510 | 573 | 642 | 0.0% | 0.00% | 285 (steady_aim) |
| arrow_lightning | arrowstorm | 815 | 2910 | 516 | 573 | 642 | 0.0% | 0.00% | 285 (steady_aim) |
| arrow_lightning | heavy_shot | 812 | 2975 | 507 | 573 | 600 | 0.0% | 0.00% | 300 (heavy_shot) |
| arrow_lightning | conductor | 776 | 2844 | 507 | 570 | 609 | 0.0% | 0.00% | 288 (steady_aim) |
| arrow_lightning | storm_call | 776 | 2836 | 507 | 573 | 621 | 0.0% | 0.00% | 285 (steady_aim) |
| arrow_lightning | heavens_wrath | 774 | 2829 | 507 | 573 | 621 | 0.0% | 0.00% | 285 (steady_aim) |
| arrow_lightning | chain_lightning+chain_lightning+discharge | 733 | 2673 | 504 | 555 | 600 | 0.0% | 0.00% | 285 (steady_aim) |
| arrow_lightning | chain_lightning+storm_call+conductor+discharge | 723 | 2652 | 483 | 543 | 609 | 0.0% | 0.00% | 288 (steady_aim) |
| arrow_lightning | chain_lightning+conductor+heavens_wrath | 732 | 2668 | 504 | 549 | 588 | 0.0% | 0.00% | 288 (steady_aim) |
| rune_lightning | - | 788 | 2806 | 489 | 579 | 699 | 0.0% | 0.00% | 528 (longshot) |
| rune_lightning | rune_of_echo | 918 | 3172 | 805 | 1028 | 1185 | 0.2% | 0.00% | 1080 (longshot) |
| rune_lightning | rune_of_echo+heavens_wrath | 949 | 3181 | 818 | 1850 | 2109 | 0.5% | 0.10% | 2025 (heavens_wrath) |
| rune_lightning | rune_of_echo+storm_call | 868 | 3003 | 801 | 1028 | 1290 | 0.1% | 0.00% | 1152 (longshot) |
| rune_lightning | tally_rune | 814 | 2873 | 552 | 642 | 747 | 0.0% | 0.00% | 624 (longshot) |
| rune_lightning | insight_rune | 809 | 2880 | 522 | 609 | 732 | 0.0% | 0.00% | 576 (longshot) |
| rune_lightning | conductor+discharge | 918 | 3109 | 1000 | 1165 | 1680 | 1.1% | 0.00% | 1650 (discharge) |
