# Exact EV tables (v1)

Damage per action for one play, from a fresh turn state (Combo 0, chain 0, gauge at the level shown with 0 progress), crits at their expected value. "fp/a" is fervor points per action, "cb/a" Combo per action. Cards marked * read Combo or chain: their other columns are given in the rows below the table.

## 1. Attack cards: damage per action by fervor level

| card | rarity | cost | none | white | yellow | red | fp/a | cb/a |
|---|---|---|---|---|---|---|---|---|
| longshot | common | 1 | 40 | 48 | 66 | 219 | 1 | 2 |
| twin_shot | common | 1 | 40 | 48 | 66 | 142.5 | 2 | 4 |
| steady_aim* | common | 1 | 24 | 28 | 39 | 154.5 | 1 | 2 |
| piercing_arrow | uncommon | 1 | 50 | 60 | 60 | 104 | 2 | 4 |
| volley | common | 2 | 45 | 52.5 | 73.1 | 107.5 | 2.5 | 5 |
| heavy_shot | uncommon | 2 | 50 | 60 | 82.5 | 273.8 | 0.5 | 1 |
| arrowstorm* | rare | 2 | 21 | 24 | 33.8 | 60.3 | 1.5 | 3 |
| slash | common | 1 | 36 | 43 | 59.3 | 196.5 | 2 | 1 |
| jab | common | 1 | 20 | 24 | 33 | 109.5 | 2 | 1 |
| pursuit | common | 1 | 36 | 42 | 58.5 | 127.3 | 4 | 2 |
| blade_dance | common | 2 | 40 | 47.5 | 65.6 | 96 | 5 | 2.5 |
| cross_slash | uncommon | 1 | 44 | 52 | 72 | 155 | 4 | 2 |
| cleave | uncommon | 2 | 45 | 54 | 74.3 | 246.3 | 1 | 0.5 |
| afterimage | rare | 1 | 48 | 56 | 78 | 339 | 4 | 2 |
| dragon_blade | rare | 2 | 45 | 54 | 74.3 | 131.5 | 3 | 1.5 |
| spark | common | 1 | 16 | 16 | 16 | 16 | 0 | 2 |
| chain_lightning* | common | 1 | 18 | 18 | 18 | 18 | 0 | 1 |
| static_charge | common | 1 | 30 | 30 | 30 | 30 | 0 | 3 |
| thunderbolt* | common | 1 | 24 | 24 | 24 | 24 | 0 | 1 |
| discharge* | uncommon | 1 | 0 | 0 | 0 | 0 | 0 | 0 |
| storm_call | uncommon | 2 | 36 | 36 | 36 | 36 | 0 | 3 |
| heavens_wrath* | rare | 2 | 30 | 30 | 30 | 30 | 0 | 0.5 |
| gale | common | 1 | 28 | 28 | 28 | 28 | 0 | 2 |
| cutting_wind | common | 1 | 38 | 38 | 38 | 38 | 0 | 1 |

### Combo and chain readers (damage per action; mage cards get no fervor bonus)

| card | context | none | white | yellow | red |
|---|---|---|---|---|---|
| steady_aim | Combo 0 | 24 | 28 | 39 | 154.5 |
| steady_aim | Combo 10 | 44 | 52 | 72 | 264 |
| steady_aim | Combo 20 | 64 | 76 | 105 | 373.5 |
| arrowstorm | Combo 0 | 21 | 24 | 33.8 | 60.3 |
| arrowstorm | Combo 6 | 42 | 48 | 67.5 | 94 |
| arrowstorm | Combo 12 | 63 | 72 | 101.3 | 127.8 |
| arrowstorm | Combo 18 | 84 | 96 | 135 | 161.5 |
| thunderbolt | Combo 0 | 24 | (same) | | |
| thunderbolt | Combo 10 | 34 | (same) | | |
| thunderbolt | Combo 20 | 44 | (same) | | |
| thunderbolt | Combo 30 | 54 | (same) | | |
| discharge | Combo 10 | 60 | (same) | | |
| discharge | Combo 20 | 120 | (same) | | |
| discharge | Combo 30 | 180 | (same) | | |
| heavens_wrath | Combo 0 | 30 | (same) | | |
| heavens_wrath | Combo 10 | 55 | (same) | | |
| heavens_wrath | Combo 20 | 80 | (same) | | |
| heavens_wrath | Combo 30 | 105 | (same) | | |
| chain_lightning | chain 0 | 18 | (same) | | |
| chain_lightning | chain 1 | 36 | (same) | | |
| chain_lightning | chain 2 | 54 | (same) | | |
| chain_lightning | chain 3 | 72 | (same) | | |
| static_charge | 1 copies | 30 | (same) | | |
| static_charge | 2 copies | 42 | (same) | | |
| static_charge | 3 copies | 54 | (same) | | |
| static_charge | 4 copies | 66 | (same) | | |
| spark | chain 0 | 16 | (same) | | |
| spark | chain 2 | 16 | (same) | | |

### Level-up riders (the card itself raises the level)

| card | start | damage | actions | per action |
|---|---|---|---|---|
| pursuit | none, 2 progress (levels up) | 54 | 1 | 54 |
| pursuit | white, 2 progress (levels up) | 63 | 1 | 63 |
| pursuit | yellow, 4 progress (levels to red) | 87.8 | 1 | 87.8 |
| cleave | none, 4 progress (levels up, refund) | 90 | 1 | 90 |
| cleave | yellow, 6 progress (to red, refund) | 148.5 | 1 | 148.5 |
| cleave | yellow, 0 progress (no level-up) | 148.5 | 2 | 74.3 |

## 2. Supports: damage they add, per action they cost

Value = EV(with the support) - EV(without), divided by the support's cost (a 0-cost card shows the raw gain). Same start level for both.

| support | context | none | white | yellow | red |
|---|---|---|---|---|---|
| updraft | before Slash | 36 | 43 | 59.3 | 59.3 |
| updraft | before Longshot | 40 | 48 | 66 | 66 |
| updraft | before Heavy Shot | 100 | 120 | 165 | 165 |
| updraft | before Blade Dance | 16 | 19 | 26.3 | 26.3 |
| gale | own hits + before Slash | 64 | 71 | 87.3 | 87.3 |
| tailwind | then 3 Slash | 122 | 161.5 | 315 | 177.8 |
| tailwind | then Blade Dance, Slash | 91.5 | 78.3 | 85.5 | 85.5 |
| iai_slash | Iai, Blade Dance (free), 3 Slash vs BD, 2 Slash (4 actions each) | 429.3 | 865 | 645.8 | 585 |
| iai_slash | Iai, Cleave (free), 3 Slash vs Cleave, 2 Slash | 216.5 | 294.3 | 1354.5 | 736 |
| iai_slash | Iai then 4 Slash vs 4 Slash | 129.5 | 165.8 | 941 | 392 |
| rune_of_many | before Longshot, Combo 7 first | 80 | 96 | 132 | 132 |
| rune_of_many | before Thunderbolt, Combo 13 first | 137 | 137 | 137 | 137 |
| rune_of_echo | before Heavy Shot, Combo 15 | 100 | 120 | 165 | 547.5 |
| rune_of_echo | before Volley, Combo 30 | 180 | 210 | 292.5 | 430 |
| gather_rune | +5 Combo into Thunderbolt | 5 | 5 | 5 | 5 |
| gather_rune | +5 Combo into Discharge | 30 | 30 | 30 | 30 |
| insight_rune | +6 Combo into Discharge | 36 | 36 | 36 | 36 |
| tally_rune | after Volley (5 hits), into Discharge | 60 | 60 | 60 | 84 |
| tally_rune | after Volley (5 hits), into Thunderbolt | 10 | 10 | 10 | 14 |
| conductor | Conductor CL CL Discharge vs CL CL CL Discharge | 66 | 66 | 66 | 66 |

## 3. Single big hits against streams of hits (damage per action)

Columns: the start level. "+vuln" = Iai Slash's +50% this turn. "+1 hit" = one Updraft/Gale/Tailwind hit on the card (its cost not counted here).

| card | kind | none | white | yellow | red | red +vuln | red +1 hit | fp/a |
|---|---|---|---|---|---|---|---|---|
| longshot | big | 40 | 48 | 66 | 219 | 328.5 | 285 | 1 |
| slash | big | 36 | 43 | 59.3 | 196.5 | 294.5 | 255.8 | 2 |
| heavy_shot | big | 50 | 60 | 82.5 | 273.8 | 410.5 | 356.3 | 0.5 |
| cleave | big | 45 | 54 | 74.3 | 246.3 | 369 | 320.5 | 1 |
| dragon_blade | big | 45 | 54 | 74.3 | 131.5 | 197 | 156.3 | 3 |
| cutting_wind | big | 38 | 38 | 38 | 38 | 57 | - | 0 |
| twin_shot | stream | 40 | 48 | 66 | 142.5 | 213.5 | 175.5 | 2 |
| piercing_arrow | stream | 50 | 60 | 60 | 104 | 156 | 134 | 2 |
| cross_slash | stream | 44 | 52 | 72 | 155 | 233.5 | 191 | 4 |
| pursuit | stream | 36 | 42 | 58.5 | 127.3 | 191.3 | 156.5 | 4 |
| afterimage | stream | 48 | 56 | 78 | 339 | 511.5 | 417 | 4 |
| volley | stream | 45 | 52.5 | 73.1 | 107.5 | 162 | 122.1 | 2.5 |
| blade_dance | stream | 40 | 47.5 | 65.6 | 96 | 143.3 | 109.1 | 5 |
| storm_call | stream | 36 | 36 | 36 | 36 | 54 | - | 0 |

Red multiplier over the same card at none (pure fervor effect): longshot x5.47, slash x5.46, heavy_shot x5.47, cleave x5.47, dragon_blade x2.92, twin_shot x3.56, piercing_arrow x2.08, cross_slash x3.52, pursuit x3.53, afterimage x7.06, volley x2.39, blade_dance x2.40.

## 4. Spike sequences (whole sequence EV)

| sequence | start | damage | actions | per action |
|---|---|---|---|---|
| iai_slash > cleave | yellow | 738 | 1 | 738 |
| iai_slash > cleave | white | 222.8 | 1 | 222.8 |
| iai_slash > dragon_blade | yellow | 394 | 1 | 394 |
| iai_slash > dragon_blade > slash > slash | yellow | 983 | 3 | 327.7 |
| iai_slash > blade_dance > slash > slash > slash | yellow | 1170 | 4 | 292.5 |
| tailwind > blade_dance > blade_dance | red | 436.5 | 5 | 87.3 |
| tailwind > blade_dance > slash | yellow | 413.3 | 4 | 103.3 |
| updraft > heavy_shot > longshot | red | 931.5 | 4 | 232.9 |
| heavy_shot > heavy_shot | red | 1095 | 4 | 273.8 |
| rune_of_echo > heavy_shot | red, Combo 30 | 1642.5 | 2 | 821.3 |
| afterimage > afterimage > slash > slash | red | 1071 | 4 | 267.8 |
| cleave > cleave > slash | yellow 6/8 (first Cleave tips red) | 837.5 | 4 | 209.4 |
| blade_dance > cleave > cleave | white | 392 | 5 | 78.4 |
| spark > chain_lightning > chain_lightning > discharge | - | 244 | 4 | 61 |
| chain_lightning > chain_lightning > thunderbolt > discharge | - | 157 | 4 | 39.3 |
| conductor > chain_lightning > chain_lightning > discharge | - | 306 | 4 | 76.5 |
| conductor > spark > chain_lightning > chain_lightning > thunderbolt > discharge | - (6 actions) | 770 | 6 | 128.3 |
| chain_lightning > chain_lightning > heavens_wrath | - | 149 | 4 | 37.3 |
| conductor > chain_lightning > heavens_wrath | - | 156 | 4 | 39 |
| gather_rune > gather_rune > chain_lightning > chain_lightning > thunderbolt > discharge | - (4 actions) | 227 | 4 | 56.8 |
| volley > steady_aim > steady_aim | - | 191 | 4 | 47.8 |
| volley > arrowstorm | - | 174 | 4 | 43.5 |
| twin_shot > twin_shot > arrowstorm | - | 164 | 4 | 41 |

## 5. Rarity bands (attack cards, damage per action)

Reference context per card: elf cards at white and at yellow (the levels most elf cards are played at outside sword decks); Combo readers at Combo 10; Chain Lightning at chain 1; mage cards have no level.

| rarity | card | white | yellow | red |
|---|---|---|---|---|
| common | longshot | 48 | 66 | 219 |
| common | twin_shot | 48 | 66 | 142.5 |
| common | steady_aim | 52 | 72 | 264 |
| common | volley | 52.5 | 73.1 | 107.5 |
| common | slash | 43 | 59.3 | 196.5 |
| common | jab | 24 | 33 | 109.5 |
| common | pursuit | 42 | 58.5 | 127.3 |
| common | blade_dance | 47.5 | 65.6 | 96 |
| common | spark (mage) | 16 | 16 | 16 |
| common | chain_lightning (mage) | 36 | 36 | 36 |
| common | static_charge (mage) | 30 | 30 | 30 |
| common | thunderbolt (mage) | 34 | 34 | 34 |
| common | gale (mage) | 28 | 28 | 28 |
| common | cutting_wind (mage) | 38 | 38 | 38 |
| uncommon | piercing_arrow | 60 | 60 | 104 |
| uncommon | heavy_shot | 60 | 82.5 | 273.8 |
| uncommon | cross_slash | 52 | 72 | 155 |
| uncommon | cleave | 54 | 74.3 | 246.3 |
| uncommon | discharge (mage) | 60 | 60 | 60 |
| uncommon | storm_call (mage) | 36 | 36 | 36 |
| rare | arrowstorm | 48 | 67.5 | 94 |
| rare | afterimage | 56 | 78 | 339 |
| rare | dragon_blade | 54 | 74.3 | 131.5 |
| rare | heavens_wrath (mage) | 55 | 55 | 55 |
