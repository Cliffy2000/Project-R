# Exact EV tables (v2c)

Damage per action for one play, from a fresh turn state (Combo 0, chain 0, gauge at the level shown with 0 progress), crits at their expected value. "fp/a" is fervor points per action, "cb/a" Combo per action. Cards marked * read Combo or chain: their other columns are given in the rows below the table.

## 1. Attack cards: damage per action by fervor level

| card | rarity | cost | none | white | yellow | red | fp/a | cb/a |
|---|---|---|---|---|---|---|---|---|
| longshot | common | 1 | 36 | 43 | 59.3 | 166.5 | 1 | 2 |
| twin_shot | common | 1 | 36 | 42 | 58.5 | 111.8 | 2 | 4 |
| steady_aim* | common | 1 | 22 | 26 | 36 | 114 | 1 | 2 |
| piercing_arrow | uncommon | 1 | 51 | 63 | 63 | 83 | 3 | 6 |
| volley | common | 2 | 31.5 | 35 | 49.9 | 63.3 | 3.5 | 7 |
| heavy_shot | uncommon | 2 | 42.5 | 51 | 70.1 | 197.5 | 0.5 | 1 |
| arrowstorm* | rare | 2 | 22 | 26 | 36 | 52 | 2 | 4 |
| slash | common | 1 | 22 | 26 | 36 | 102 | 2 | 1 |
| jab | common | 1 | 18 | 21 | 29.3 | 82.5 | 2 | 1 |
| pursuit | common | 1 | 22 | 26 | 36 | 68 | 4 | 2 |
| blade_dance | common | 2 | 22.5 | 25 | 35.6 | 49 | 5 | 2.5 |
| cross_slash | uncommon | 1 | 36 | 42 | 58.5 | 111.8 | 4 | 2 |
| cleave | uncommon | 2 | 19 | 22.5 | 31.1 | 87.8 | 1 | 0.5 |
| afterimage | rare | 1 | 26 | 30 | 42 | 160 | 4 | 2 |
| dragon_blade | rare | 2 | 33 | 39 | 54 | 87 | 3 | 1.5 |
| spark | common | 1 | 24 | 24 | 24 | 24 | 0 | 4 |
| chain_lightning* | common | 1 | 22 | 22 | 22 | 22 | 0 | 2 |
| static_charge | common | 1 | 36 | 36 | 36 | 36 | 0 | 6 |
| thunderbolt* | common | 1 | 30 | 30 | 30 | 30 | 0 | 2 |
| discharge* | uncommon | 1 | 0 | 0 | 0 | 0 | 0 | 0 |
| storm_call | uncommon | 2 | 60 | 60 | 60 | 60 | 0 | 6 |
| heavens_wrath* | rare | 2 | 30 | 30 | 30 | 30 | 0 | 1 |
| gale | common | 1 | 20 | 20 | 20 | 20 | 0 | 2 |
| cutting_wind | common | 1 | 42 | 42 | 42 | 42 | 0 | 1 |

### Combo and chain readers (damage per action; mage cards get no fervor bonus)

| card | context | none | white | yellow | red |
|---|---|---|---|---|---|
| steady_aim | Combo 0 | 22 | 26 | 36 | 114 |
| steady_aim | Combo 10 | 32 | 38 | 52.5 | 160.5 |
| steady_aim | Combo 20 | 42 | 50 | 69 | 207 |
| arrowstorm | Combo 0 | 22 | 26 | 36 | 52 |
| arrowstorm | Combo 6 | 22 | 26 | 36 | 52 |
| arrowstorm | Combo 12 | 44 | 52 | 72 | 88 |
| arrowstorm | Combo 18 | 66 | 78 | 108 | 124 |
| thunderbolt | Combo 0 | 30 | (same) | | |
| thunderbolt | Combo 10 | 40 | (same) | | |
| thunderbolt | Combo 20 | 50 | (same) | | |
| thunderbolt | Combo 30 | 60 | (same) | | |
| discharge | Combo 10 | 40 | (same) | | |
| discharge | Combo 20 | 80 | (same) | | |
| discharge | Combo 30 | 120 | (same) | | |
| heavens_wrath | Combo 0 | 30 | (same) | | |
| heavens_wrath | Combo 10 | 55 | (same) | | |
| heavens_wrath | Combo 20 | 80 | (same) | | |
| heavens_wrath | Combo 30 | 105 | (same) | | |
| chain_lightning | chain 0 | 22 | (same) | | |
| chain_lightning | chain 1 | 44 | (same) | | |
| chain_lightning | chain 2 | 66 | (same) | | |
| chain_lightning | chain 3 | 88 | (same) | | |
| static_charge | 1 copies | 36 | (same) | | |
| static_charge | 2 copies | 48 | (same) | | |
| static_charge | 3 copies | 60 | (same) | | |
| static_charge | 4 copies | 72 | (same) | | |
| spark | chain 0 | 24 | (same) | | |
| spark | chain 2 | 24 | (same) | | |

### Level-up riders (the card itself raises the level)

| card | start | damage | actions | per action |
|---|---|---|---|---|
| pursuit | none, 2 progress (levels up) | 33 | 1 | 33 |
| pursuit | white, 2 progress (levels up) | 39 | 1 | 39 |
| pursuit | yellow, 4 progress (levels to red) | 54 | 1 | 54 |
| cleave | none, 4 progress (levels up, refund) | 38 | 1 | 38 |
| cleave | yellow, 6 progress (to red, refund) | 62.3 | 1 | 62.3 |
| cleave | yellow, 0 progress (no level-up) | 62.3 | 2 | 31.1 |

## 2. Supports: damage they add, per action they cost

Value = EV(with the support) - EV(without), divided by the support's cost (a 0-cost card shows the raw gain). Same start level for both.

| support | context | none | white | yellow | red |
|---|---|---|---|---|---|
| updraft | before Slash | 22 | 26 | 36 | 36 |
| updraft | before Longshot | 36 | 43 | 59.3 | 59.3 |
| updraft | before Heavy Shot | 85 | 102 | 140.3 | 140.3 |
| updraft | before Blade Dance | 9 | 10 | 14.3 | 14.3 |
| gale | own hits + before Slash | 42 | 46 | 56 | 56 |
| tailwind | then 3 Slash | 74 | 98 | 174 | 108 |
| tailwind | then Blade Dance, Slash | 55 | 46 | 50.3 | 50.3 |
| iai_slash | Iai, Blade Dance (free), 3 Slash vs BD, 2 Slash (4 actions each) | 233 | 248 | 102.8 | 142 |
| iai_slash | Iai, Cleave (free), 3 Slash vs Cleave, 2 Slash | 118 | 158.8 | 292.3 | 179 |
| iai_slash | Iai then 4 Slash vs 4 Slash | 79 | 102 | 170 | 104 |
| rune_of_many | before Longshot, Combo 7 first | 72 | 86 | 118.5 | 118.5 |
| rune_of_many | before Thunderbolt, Combo 13 first | 5 | 5 | 5 | 5 |
| rune_of_echo | before Heavy Shot, Combo 15 | 85 | 102 | 140.3 | 395 |
| rune_of_echo | before Volley, Combo 30 | 126 | 140 | 199.5 | 253 |
| gather_rune | Gather Rune into Thunderbolt | 5 | 5 | 5 | 5 |
| gather_rune | Gather Rune into Discharge | 20 | 20 | 20 | 20 |
| insight_rune | Insight Rune into Discharge | 12 | 12 | 12 | 12 |
| tally_rune | after Volley, into Discharge | 56 | 56 | 56 | 72 |
| tally_rune | after Volley, into Thunderbolt | 14 | 14 | 14 | 18 |
| conductor | Conductor CL CL Discharge vs CL CL CL Discharge | 50 | 50 | 50 | 50 |

## 3. Single big hits against streams of hits (damage per action)

Columns: the start level. "+vuln" = Iai Slash's +50% this turn. "+1 hit" = one Updraft/Gale/Tailwind hit on the card (its cost not counted here).

| card | kind | none | white | yellow | red | red +vuln | red +1 hit | fp/a |
|---|---|---|---|---|---|---|---|---|
| longshot | big | 36 | 43 | 59.3 | 166.5 | 250.5 | 225.8 | 1 |
| slash | big | 22 | 26 | 36 | 102 | 152 | 138 | 2 |
| heavy_shot | big | 42.5 | 51 | 70.1 | 197.5 | 295.8 | 267.6 | 0.5 |
| cleave | big | 19 | 22.5 | 31.1 | 87.8 | 132.3 | 118.9 | 1 |
| dragon_blade | big | 33 | 39 | 54 | 87 | 130 | 105 | 3 |
| cutting_wind | big | 42 | 42 | 42 | 42 | 63 | - | 0 |
| twin_shot | stream | 36 | 42 | 58.5 | 111.8 | 169.3 | 141 | 2 |
| piercing_arrow | stream | 51 | 63 | 63 | 83 | 123 | 104 | 3 |
| cross_slash | stream | 36 | 42 | 58.5 | 111.8 | 169.3 | 141 | 4 |
| pursuit | stream | 22 | 26 | 36 | 68 | 101 | 86 | 4 |
| afterimage | stream | 26 | 30 | 42 | 160 | 241.5 | 202 | 4 |
| volley | stream | 31.5 | 35 | 49.9 | 63.3 | 97 | 70.4 | 3.5 |
| blade_dance | stream | 22.5 | 25 | 35.6 | 49 | 75 | 56.1 | 5 |
| storm_call | stream | 60 | 60 | 60 | 60 | 90 | - | 0 |

Red multiplier over the same card at none (pure fervor effect): longshot x4.63, slash x4.64, heavy_shot x4.65, cleave x4.62, dragon_blade x2.64, twin_shot x3.10, piercing_arrow x1.63, cross_slash x3.10, pursuit x3.09, afterimage x6.15, volley x2.01, blade_dance x2.18.

## 4. Spike sequences (whole sequence EV)

| sequence | start | damage | actions | per action |
|---|---|---|---|---|
| iai_slash > cleave | yellow | 264.5 | 1 | 264.5 |
| iai_slash > cleave | white | 93.8 | 1 | 93.8 |
| iai_slash > dragon_blade | yellow | 260 | 1 | 260 |
| iai_slash > dragon_blade > slash > slash | yellow | 368 | 3 | 122.7 |
| iai_slash > blade_dance > slash > slash > slash | yellow | 312 | 4 | 78 |
| tailwind > blade_dance > blade_dance | red | 197.8 | 5 | 39.6 |
| tailwind > blade_dance > slash | yellow | 223.5 | 4 | 55.9 |
| updraft > heavy_shot > longshot | red | 594.5 | 4 | 148.6 |
| heavy_shot > heavy_shot | red | 535.3 | 4 | 133.8 |
| rune_of_echo > heavy_shot | red, Combo 30 | 1185 | 2 | 592.5 |
| afterimage > afterimage > slash > slash | red | 274 | 4 | 68.5 |
| cleave > cleave > slash | yellow 6/8 (first Cleave tips red) | 273.8 | 4 | 68.4 |
| blade_dance > cleave > cleave | white | 174.5 | 5 | 34.9 |
| spark > chain_lightning > chain_lightning > discharge | - | 254 | 4 | 63.5 |
| chain_lightning > chain_lightning > thunderbolt > discharge | - | 170 | 4 | 42.5 |
| conductor > chain_lightning > chain_lightning > discharge | - | 294 | 3 | 98 |
| conductor > spark > chain_lightning > chain_lightning > thunderbolt > discharge | - (6 actions) | 734 | 5 | 146.8 |
| chain_lightning > chain_lightning > heavens_wrath | - | 176 | 4 | 44 |
| conductor > chain_lightning > heavens_wrath | - | 184 | 3 | 61.3 |
| gather_rune > gather_rune > chain_lightning > chain_lightning > thunderbolt > discharge | - (4 actions) | 220 | 4 | 55 |
| volley > steady_aim > steady_aim | - | 151 | 4 | 37.8 |
| volley > arrowstorm | - | 219 | 4 | 54.8 |
| twin_shot > twin_shot > arrowstorm | - | 160 | 4 | 40 |

## 5. Rarity bands (attack cards, damage per action)

Reference context per card: elf cards at white and at yellow (the levels most elf cards are played at outside sword decks); Combo readers at Combo 10; Chain Lightning at chain 1; mage cards have no level.

| rarity | card | white | yellow | red |
|---|---|---|---|---|
| common | longshot | 43 | 59.3 | 166.5 |
| common | twin_shot | 42 | 58.5 | 111.8 |
| common | steady_aim | 38 | 52.5 | 160.5 |
| common | volley | 35 | 49.9 | 63.3 |
| common | slash | 26 | 36 | 102 |
| common | jab | 21 | 29.3 | 82.5 |
| common | pursuit | 26 | 36 | 68 |
| common | blade_dance | 25 | 35.6 | 49 |
| common | spark (mage) | 24 | 24 | 24 |
| common | chain_lightning (mage) | 44 | 44 | 44 |
| common | static_charge (mage) | 36 | 36 | 36 |
| common | thunderbolt (mage) | 40 | 40 | 40 |
| common | gale (mage) | 20 | 20 | 20 |
| common | cutting_wind (mage) | 42 | 42 | 42 |
| uncommon | piercing_arrow | 63 | 63 | 83 |
| uncommon | heavy_shot | 51 | 70.1 | 197.5 |
| uncommon | cross_slash | 42 | 58.5 | 111.8 |
| uncommon | cleave | 22.5 | 31.1 | 87.8 |
| uncommon | discharge (mage) | 40 | 40 | 40 |
| uncommon | storm_call (mage) | 60 | 60 | 60 |
| rare | arrowstorm | 52 | 72 | 88 |
| rare | afterimage | 30 | 42 | 160 |
| rare | dragon_blade | 39 | 54 | 87 |
| rare | heavens_wrath (mage) | 55 | 55 | 55 |
