# Q4 swap tests (v2)

Change in 3-turn wave damage when one basic card is replaced (n = 4000 waves each, common seeds; the rough standard error of a difference is shown). "dmg/action" is what the new card itself dealt per action spent on it in the swapped deck (0 for supports: their value shows up in other cards).

## typical player

| deck | swap | rarity | wave delta | rel | +-se | plays/wave | dmg/action | at red |
|---|---|---|---|---|---|---|---|---|
| arrow_lightning | longshot > arrowstorm | rare | +83 | +10.7% | 2 | 1.17 | 83.3 | 6% |
| arrow_lightning | longshot > heavy_shot | uncommon | +49 | +6.3% | 3 | 1.02 | 96.3 | 19% |
| arrow_lightning | longshot > volley | common | +35 | +4.5% | 2 | 2.02 | 56.5 | 1% |
| arrow_lightning | longshot > piercing_arrow | uncommon | +25 | +3.2% | 2 | 2.15 | 69.3 | 1% |
| arrow_lightning | longshot > conductor | rare | +15 | +1.9% | 3 | 0.56 | 0.0 | 0% |
| arrow_lightning | longshot > twin_shot | common | +9 | +1.2% | 2 | 2.63 | 55.8 | 4% |
| arrow_lightning | longshot > storm_call | uncommon | +7 | +0.9% | 2 | 1.05 | 74.2 | 0% |
| arrow_lightning | longshot > steady_aim | common | +4 | +0.5% | 2 | 2.42 | 92.6 | 23% |
| arrow_lightning | longshot > static_charge | common | -6 | -0.8% | 2 | 0.78 | 41.9 | 0% |
| arrow_lightning | longshot > discharge | uncommon | -8 | -1.1% | 2 | 1.83 | 87.5 | 0% |
| arrow_lightning | longshot > heavens_wrath | rare | -9 | -1.1% | 2 | 0.83 | 68.8 | 0% |
| arrow_lightning | longshot > slash | common | -9 | -1.2% | 2 | 0.31 | 55.8 | 17% |
| arrow_lightning | longshot > chain_lightning | common | -15 | -1.9% | 2 | 1.88 | 63.7 | 0% |
| arrow_lightning | longshot > spark | common | -15 | -1.9% | 2 | 1.65 | 27.3 | 0% |
| arrow_lightning | longshot > thunderbolt | common | -18 | -2.3% | 2 | 0.80 | 45.6 | 0% |
| rune_lightning | longshot > discharge | uncommon | +119 | +15.3% | 5 | 1.25 | 232.2 | 0% |
| rune_lightning | longshot > rune_of_echo | rare | +117 | +14.9% | 4 | 0.74 | 0.0 | 0% |
| rune_lightning | longshot > heavens_wrath | rare | +84 | +10.7% | 4 | 1.30 | 134.1 | 0% |
| rune_lightning | longshot > rune_of_many | uncommon | +64 | +8.1% | 3 | 2.43 | 0.0 | 0% |
| rune_lightning | longshot > tally_rune | uncommon | +43 | +5.5% | 3 | 0.67 | 0.0 | 0% |
| rune_lightning | longshot > insight_rune | common | +30 | +3.9% | 3 | 0.78 | 0.0 | 0% |
| rune_lightning | longshot > conductor | rare | +20 | +2.6% | 3 | 0.42 | 0.0 | 0% |
| rune_lightning | longshot > gather_rune | common | +16 | +2.0% | 3 | 2.35 | 0.0 | 0% |
| rune_lightning | longshot > storm_call | uncommon | -5 | -0.7% | 3 | 1.07 | 72.8 | 0% |
| rune_lightning | longshot > thunderbolt | common | -15 | -1.9% | 3 | 2.09 | 132.9 | 0% |
| rune_lightning | longshot > static_charge | common | -17 | -2.2% | 3 | 2.29 | 54.9 | 0% |
| rune_lightning | longshot > chain_lightning | common | -28 | -3.6% | 3 | 2.55 | 73.7 | 0% |
| rune_lightning | longshot > spark | common | -29 | -3.7% | 3 | 1.58 | 26.8 | 0% |
| sword_wind | slash > cleave | uncommon | +86 | +9.9% | 3 | 1.14 | 157.0 | 36% |
| sword_wind | slash > afterimage | rare | +80 | +9.2% | 3 | 1.19 | 237.5 | 52% |
| sword_wind | slash > iai_slash | uncommon | +75 | +8.6% | 2 | 2.47 | 0.0 | 0% |
| sword_wind | slash > longshot | common | +74 | +8.6% | 3 | 1.33 | 207.7 | 58% |
| sword_wind | slash > dragon_blade | rare | +62 | +7.1% | 3 | 1.01 | 175.7 | 43% |
| sword_wind | slash > tailwind | uncommon | +25 | +2.9% | 2 | 0.97 | 0.0 | 0% |
| sword_wind | slash > blade_dance | common | +13 | +1.5% | 2 | 1.87 | 83.6 | 18% |
| sword_wind | slash > cross_slash | uncommon | +11 | +1.2% | 2 | 2.04 | 101.2 | 19% |
| sword_wind | slash > pursuit | common | +9 | +1.0% | 2 | 3.34 | 79.9 | 4% |
| sword_wind | slash > gale | common | +7 | +0.8% | 2 | 3.09 | 44.4 | 0% |
| sword_wind | slash > cutting_wind | common | -11 | -1.3% | 2 | 1.27 | 63.5 | 0% |
| sword_wind | slash > updraft | common | -16 | -1.9% | 2 | 1.30 | 0.0 | 0% |
| sword_wind | slash > jab | common | -20 | -2.3% | 2 | 1.09 | 47.5 | 11% |

## casual player

| deck | swap | rarity | wave delta | rel | +-se | plays/wave | dmg/action | at red |
|---|---|---|---|---|---|---|---|---|
| sword_wind | slash > afterimage | rare | +66 | +9.8% | 2 | 1.22 | 129.7 | 46% |
| sword_wind | slash > dragon_blade | rare | +25 | +3.8% | 2 | 1.31 | 75.2 | 31% |
| sword_wind | slash > cross_slash | uncommon | +15 | +2.3% | 2 | 2.13 | 63.9 | 19% |
| sword_wind | slash > pursuit | common | +13 | +2.0% | 2 | 3.42 | 57.1 | 8% |
| sword_wind | slash > cleave | uncommon | -6 | -1.0% | 2 | 1.19 | 50.3 | 12% |
| sword_wind | slash > gale | common | -7 | -1.0% | 2 | 1.71 | 36.8 | 0% |
| sword_wind | slash > blade_dance | common | -10 | -1.5% | 2 | 2.38 | 43.3 | 10% |
| sword_wind | slash > cutting_wind | common | -12 | -1.7% | 2 | 1.87 | 49.0 | 0% |
| sword_wind | slash > jab | common | -17 | -2.5% | 2 | 1.41 | 47.7 | 27% |
| sword_wind | slash > iai_slash | uncommon | -18 | -2.6% | 2 | 0.00 | 0.0 | 0% |
| sword_wind | slash > updraft | common | -18 | -2.6% | 2 | 0.20 | 0.0 | 0% |
| sword_wind | slash > tailwind | uncommon | -18 | -2.6% | 2 | 0.00 | 0.0 | 0% |

## red player

| deck | swap | rarity | wave delta | rel | +-se | plays/wave | dmg/action | at red |
|---|---|---|---|---|---|---|---|---|
| sword_wind | slash > cleave | uncommon | +126 | +15.5% | 2 | 1.24 | 206.2 | 41% |
| sword_wind | slash > afterimage | rare | +93 | +11.4% | 2 | 1.25 | 322.3 | 67% |
| sword_wind | slash > dragon_blade | rare | +64 | +7.9% | 2 | 0.68 | 406.9 | 100% |
| sword_wind | slash > iai_slash | uncommon | +32 | +3.9% | 2 | 1.95 | 0.0 | 0% |
| sword_wind | slash > tailwind | uncommon | +22 | +2.7% | 2 | 0.97 | 0.0 | 0% |
| sword_wind | slash > gale | common | +5 | +0.6% | 2 | 3.07 | 39.1 | 0% |
| sword_wind | slash > pursuit | common | +4 | +0.4% | 2 | 3.43 | 66.0 | 3% |
| sword_wind | slash > cross_slash | uncommon | +2 | +0.2% | 2 | 2.03 | 86.7 | 21% |
| sword_wind | slash > blade_dance | common | -5 | -0.6% | 2 | 1.70 | 64.2 | 25% |
| sword_wind | slash > cutting_wind | common | -10 | -1.3% | 2 | 1.34 | 62.7 | 0% |
| sword_wind | slash > updraft | common | -17 | -2.1% | 2 | 1.22 | 0.0 | 0% |
| sword_wind | slash > jab | common | -20 | -2.4% | 2 | 0.91 | 27.2 | 2% |

## Rarity bands (typical player, median relative change by host deck)

- arrow_lightning: common -0.8%, uncommon +3.2%, rare +1.9%
- sword_wind: common +0.8%, uncommon +8.6%, rare +9.2%
- rune_lightning: common -1.9%, uncommon +8.1%, rare +10.7%

## Flags (typical)

- discharge (uncommon) -1.1% in arrow_lightning: at or below the common band
- discharge (uncommon) +15.3% in rune_lightning: very strong
- storm_call (uncommon) -0.7% in rune_lightning: at or below the common band
- heavens_wrath (rare) -1.1% in arrow_lightning: at or below the common band
- longshot (common) +8.6% in sword_wind: above the uncommon band
