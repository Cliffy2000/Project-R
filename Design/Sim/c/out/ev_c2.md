# Exact EV tables (v2)

Damage per action for one play, from a fresh turn state (Combo 0, chain 0, gauge at the level shown with 0 progress), crits at their expected value. "fp/a" is fervor points per action, "cb/a" Combo per action. Cards marked * read Combo or chain: their other columns are given in the rows below the table.

## 1. Attack cards: damage per action by fervor level

| card | rarity | cost | none | white | yellow | red | fp/a | cb/a |
|---|---|---|---|---|---|---|---|---|
| longshot | common | 1 | 40 | 48 | 66 | 169.5 | 1 | 2 |
| twin_shot | common | 1 | 40 | 48 | 66 | 117.8 | 2 | 4 |
| steady_aim* | common | 1 | 24 | 28 | 39 | 113.3 | 1 | 2 |
| piercing_arrow | uncommon | 1 | 60 | 72 | 72 | 99 | 2 | 4 |
| volley | common | 2 | 45 | 52.5 | 73.1 | 96.5 | 2.5 | 5 |
| heavy_shot | uncommon | 2 | 50 | 60 | 82.5 | 211.9 | 0.5 | 1 |
| arrowstorm* | rare | 2 | 24 | 28.5 | 39.4 | 60 | 1.5 | 3 |
| slash | common | 1 | 30 | 36 | 49.5 | 127 | 2 | 1 |
| jab | common | 1 | 18 | 21 | 29.3 | 76 | 2 | 1 |
| pursuit | common | 1 | 42 | 48 | 45 | 81.3 | 4 | 3 |
| blade_dance | common | 2 | 32.5 | 37.5 | 52.5 | 69.3 | 5 | 2.5 |
| cross_slash | uncommon | 1 | 40 | 48 | 66 | 117.8 | 4 | 2 |
| cleave | uncommon | 2 | 27 | 32 | 44.3 | 114.1 | 1 | 0.5 |
| afterimage | rare | 1 | 38 | 44 | 61.5 | 222 | 4 | 2 |
| dragon_blade | rare | 2 | 45 | 54 | 74.3 | 113 | 3 | 1.5 |
| spark | common | 1 | 20 | 24 | 33 | 33 | 0 | 2 |
| chain_lightning* | common | 1 | 20 | 24 | 33 | 33 | 0 | 1 |
| static_charge | common | 1 | 30 | 36 | 49.5 | 49.5 | 0 | 3 |
| thunderbolt* | common | 1 | 24 | 28 | 39 | 39 | 0 | 1 |
| discharge* | uncommon | 1 | 0 | 0 | 0 | 0 | 0 | 0 |
| storm_call | uncommon | 2 | 54 | 63 | 87.8 | 87.8 | 0 | 3 |
| heavens_wrath* | rare | 2 | 30 | 36 | 49.5 | 49.5 | 0 | 0.5 |
| gale | common | 1 | 28 | 32 | 45 | 45 | 0 | 2 |
| cutting_wind | common | 1 | 38 | 45 | 62.3 | 62.3 | 0 | 1 |

### Combo and chain readers (damage per action; mage cards get the white and yellow bonuses)

| card | context | none | white | yellow | red |
|---|---|---|---|---|---|
| steady_aim | Combo 0 | 24 | 28 | 39 | 113.3 |
| steady_aim | Combo 10 | 44 | 52 | 72 | 198 |
| steady_aim | Combo 20 | 64 | 76 | 105 | 282.8 |
| arrowstorm | Combo 0 | 24 | 28.5 | 39.4 | 60 |
| arrowstorm | Combo 6 | 48 | 57 | 78.8 | 99.4 |
| arrowstorm | Combo 12 | 96 | 114 | 157.5 | 178.1 |
| arrowstorm | Combo 18 | 120 | 142.5 | 196.9 | 217.5 |
| thunderbolt | Combo 0 | 24 | 28 | 39 | 39 |
| thunderbolt | Combo 10 | 34 | 40 | 55.5 | 55.5 |
| thunderbolt | Combo 20 | 44 | 52 | 72 | 72 |
| thunderbolt | Combo 30 | 54 | 64 | 88.5 | 88.5 |
| discharge | Combo 10 | 50 | 60 | 82.5 | 82.5 |
| discharge | Combo 20 | 100 | 120 | 165 | 165 |
| discharge | Combo 30 | 150 | 180 | 247.5 | 247.5 |
| heavens_wrath | Combo 0 | 30 | 36 | 49.5 | 49.5 |
| heavens_wrath | Combo 10 | 55 | 66 | 90.8 | 90.8 |
| heavens_wrath | Combo 20 | 80 | 96 | 132 | 132 |
| heavens_wrath | Combo 30 | 105 | 126 | 173.3 | 173.3 |
| chain_lightning | chain 0 | 20 | 24 | 33 | 33 |
| chain_lightning | chain 1 | 40 | 48 | 66 | 66 |
| chain_lightning | chain 2 | 60 | 72 | 99 | 99 |
| chain_lightning | chain 3 | 80 | 96 | 132 | 132 |
| static_charge | 1 copies | 30 | 36 | 49.5 | 49.5 |
| static_charge | 2 copies | 42 | 48 | 67.5 | 67.5 |
| static_charge | 3 copies | 54 | 63 | 87.8 | 87.8 |
| static_charge | 4 copies | 66 | 78 | 108 | 108 |
| spark | chain 0 | 20 | 24 | 33 | 33 |
| spark | chain 2 | 20 | 24 | 33 | 33 |

### Level-up riders (the card itself raises the level)

| card | start | damage | actions | per action |
|---|---|---|---|---|
| pursuit | none, 2 progress (levels up) | 42 | 1 | 42 |
| pursuit | white, 2 progress (levels up) | 48 | 1 | 48 |
| pursuit | yellow, 2 progress (levels to red) | 67.5 | 1 | 67.5 |
| cleave | none, 2 progress (levels up, refund) | 54 | 1 | 54 |
| cleave | yellow, 4 progress (to red, refund) | 88.5 | 1 | 88.5 |
| cleave | yellow, 0 progress (no level-up) | 88.5 | 2 | 44.3 |

## 2. Supports: damage they add, per action they cost

Value = EV(with the support) - EV(without), divided by the support's cost (a 0-cost card shows the raw gain). Same start level for both.

| support | context | none | white | yellow | red |
|---|---|---|---|---|---|
| updraft | before Slash | 30 | 36 | 49.5 | 49.5 |
| updraft | before Longshot | 40 | 48 | 66 | 66 |
| updraft | before Heavy Shot | 100 | 120 | 165 | 165 |
| updraft | before Blade Dance | 13 | 15 | 21 | 21 |
| gale | own hits + before Slash | 58 | 68 | 94.5 | 94.5 |
| tailwind | then 3 Slash | 135 | 148.5 | 226 | 121.5 |
| tailwind | then Blade Dance, Slash | 62.5 | 64.5 | 70.5 | 51 |
| iai_slash | Iai, Blade Dance (free), 3 Slash vs BD, 2 Slash (4 actions each) | 162.8 | 131 | 29.5 | 93 |
| iai_slash | Iai, Cleave (free), 3 Slash vs Cleave, 2 Slash | 129.5 | 243 | 216.3 | 115.5 |
| iai_slash | Iai then 4 Slash vs 4 Slash | 81.5 | 172 | 1.3 | 53.8 |
| rune_of_many | before Longshot, Combo 7 first | 80 | 96 | 132 | 132 |
| rune_of_many | before Thunderbolt, Combo 13 first | 137 | 163 | 225 | 225 |
| rune_of_echo | before Heavy Shot, Combo 15 | 100 | 120 | 165 | 423.8 |
| rune_of_echo | before Volley, Combo 30 | 180 | 210 | 292.5 | 386 |
| gather_rune | +5 Combo into Thunderbolt | 5 | 6 | 8.3 | 8.3 |
| gather_rune | +5 Combo into Discharge | 25 | 30 | 41.3 | 41.3 |
| insight_rune | +6 Combo into Discharge | 15 | 18 | 24.8 | 24.8 |
| tally_rune | after Volley (5 hits), into Discharge | 60 | 82.5 | 82.5 | 60 |
| tally_rune | after Volley (5 hits), into Thunderbolt | 12 | 16.5 | 16.5 | 12 |
| conductor | Conductor CL CL Discharge vs CL CL CL Discharge | 100 | 120 | 165 | 165 |

## 3. Single big hits against streams of hits (damage per action)

Columns: the start level. "+vuln" = Iai Slash's +25% this turn. "+1 hit" = one Updraft/Gale/Tailwind hit on the card (its cost not counted here).

| card | kind | none | white | yellow | red | red +vuln | red +1 hit | fp/a |
|---|---|---|---|---|---|---|---|---|
| longshot | big | 40 | 48 | 66 | 169.5 | 211.8 | 235.5 | 1 |
| slash | big | 30 | 36 | 49.5 | 127 | 157.8 | 176.5 | 2 |
| heavy_shot | big | 50 | 60 | 82.5 | 211.9 | 264.6 | 294.4 | 0.5 |
| cleave | big | 27 | 32 | 44.3 | 114.1 | 142.4 | 158.4 | 1 |
| dragon_blade | big | 45 | 54 | 74.3 | 113 | 140.6 | 137.8 | 3 |
| cutting_wind | big | 38 | 45 | 62.3 | 62.3 | 78.3 | - | 0 |
| twin_shot | stream | 40 | 48 | 66 | 117.8 | 146.8 | 150.8 | 2 |
| piercing_arrow | stream | 60 | 72 | 72 | 99 | 123 | 135 | 2 |
| cross_slash | stream | 40 | 48 | 66 | 117.8 | 146.8 | 150.8 | 4 |
| pursuit | stream | 42 | 48 | 45 | 81.3 | 101.8 | 103.8 | 4 |
| afterimage | stream | 38 | 44 | 61.5 | 222 | 277.5 | 283.5 | 4 |
| volley | stream | 45 | 52.5 | 73.1 | 96.5 | 121.3 | 111.1 | 2.5 |
| blade_dance | stream | 32.5 | 37.5 | 52.5 | 69.3 | 86.3 | 79.8 | 5 |
| storm_call | stream | 54 | 63 | 87.8 | 87.8 | 111 | - | 0 |

Red multiplier over the same card at none (pure fervor effect): longshot x4.24, slash x4.23, heavy_shot x4.24, cleave x4.23, dragon_blade x2.51, twin_shot x2.94, piercing_arrow x1.65, cross_slash x2.94, pursuit x1.93, afterimage x5.84, volley x2.14, blade_dance x2.13.

## 4. Spike sequences (whole sequence EV)

| sequence | start | damage | actions | per action |
|---|---|---|---|---|
| iai_slash > cleave | yellow | 284.8 | 1 | 284.8 |
| iai_slash > cleave | white | 111.3 | 1 | 111.3 |
| iai_slash > dragon_blade | yellow | 281.3 | 1 | 281.3 |
| iai_slash > dragon_blade > slash > slash | yellow | 355.3 | 3 | 118.4 |
| iai_slash > blade_dance > slash > slash > slash | yellow | 291.5 | 4 | 72.9 |
| tailwind > blade_dance > blade_dance | red | 237.5 | 5 | 47.5 |
| tailwind > blade_dance > slash | yellow | 302.5 | 4 | 75.6 |
| updraft > heavy_shot > longshot | red | 628.8 | 4 | 157.2 |
| heavy_shot > heavy_shot | red | 523.8 | 4 | 130.9 |
| rune_of_echo > heavy_shot | red, Combo 30 | 1271.3 | 2 | 635.6 |
| afterimage > afterimage > slash > slash | red | 332 | 4 | 83 |
| cleave > cleave > slash | yellow 4/6 (first Cleave tips red) | 346.8 | 4 | 86.7 |
| blade_dance > cleave > cleave | white | 357.3 | 6 | 59.5 |
| spark > chain_lightning > chain_lightning > discharge | - | 235 | 4 | 58.8 |
| chain_lightning > chain_lightning > thunderbolt > discharge | - | 151 | 4 | 37.8 |
| conductor > chain_lightning > chain_lightning > discharge | - | 330 | 4 | 82.5 |
| conductor > spark > chain_lightning > chain_lightning > thunderbolt > discharge | - (6 actions) | 818 | 6 | 136.3 |
| chain_lightning > chain_lightning > heavens_wrath | - | 155 | 4 | 38.8 |
| conductor > chain_lightning > heavens_wrath | - | 180 | 4 | 45 |
| gather_rune > gather_rune > chain_lightning > chain_lightning > thunderbolt > discharge | - (4 actions) | 211 | 4 | 52.8 |
| volley > steady_aim > steady_aim | - | 199 | 4 | 49.8 |
| volley > arrowstorm | - | 261 | 4 | 65.3 |
| twin_shot > twin_shot > arrowstorm | - | 251 | 4 | 62.8 |

## 5. Rarity bands (attack cards, damage per action)

Reference context per card: elf cards at white and at yellow (the levels most elf cards are played at outside sword decks); Combo readers at Combo 10; Chain Lightning at chain 1; mage cards have no level.

| rarity | card | white | yellow | red |
|---|---|---|---|---|
| common | longshot | 48 | 66 | 169.5 |
| common | twin_shot | 48 | 66 | 117.8 |
| common | steady_aim | 52 | 72 | 198 |
| common | volley | 52.5 | 73.1 | 96.5 |
| common | slash | 36 | 49.5 | 127 |
| common | jab | 21 | 29.3 | 76 |
| common | pursuit | 48 | 45 | 81.3 |
| common | blade_dance | 37.5 | 52.5 | 69.3 |
| common | spark (mage) | 24 | 33 | 33 |
| common | chain_lightning (mage) | 48 | 66 | 66 |
| common | static_charge (mage) | 36 | 49.5 | 49.5 |
| common | thunderbolt (mage) | 40 | 55.5 | 55.5 |
| common | gale (mage) | 32 | 45 | 45 |
| common | cutting_wind (mage) | 45 | 62.3 | 62.3 |
| uncommon | piercing_arrow | 72 | 72 | 99 |
| uncommon | heavy_shot | 60 | 82.5 | 211.9 |
| uncommon | cross_slash | 48 | 66 | 117.8 |
| uncommon | cleave | 32 | 44.3 | 114.1 |
| uncommon | discharge (mage) | 60 | 82.5 | 82.5 |
| uncommon | storm_call (mage) | 63 | 87.8 | 87.8 |
| rare | arrowstorm | 85.5 | 118.1 | 138.8 |
| rare | afterimage | 44 | 61.5 | 222 |
| rare | dragon_blade | 54 | 74.3 | 113 |
| rare | heavens_wrath (mage) | 66 | 90.8 | 90.8 |
