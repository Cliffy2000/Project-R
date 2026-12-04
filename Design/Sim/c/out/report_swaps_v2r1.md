# Q4 swap tests (v2)

Change in 3-turn wave damage when one basic card is replaced (n = 4000 waves each, common seeds; the rough standard error of a difference is shown). "dmg/action" is what the new card itself dealt per action spent on it in the swapped deck (0 for supports: their value shows up in other cards).

## typical player

| deck | swap | rarity | wave delta | rel | +-se | plays/wave | dmg/action | at red |
|---|---|---|---|---|---|---|---|---|
| arrow_lightning | longshot > heavy_shot | uncommon | +49 | +6.3% | 3 | 1.02 | 96.3 | 19% |
| arrow_lightning | longshot > volley | common | +35 | +4.5% | 2 | 2.02 | 56.5 | 1% |
| arrow_lightning | longshot > piercing_arrow | uncommon | +25 | +3.2% | 2 | 2.15 | 69.3 | 1% |
| arrow_lightning | longshot > conductor | rare | +15 | +1.9% | 3 | 0.56 | 0.0 | 0% |
| arrow_lightning | longshot > twin_shot | common | +9 | +1.2% | 2 | 2.63 | 55.8 | 4% |
| arrow_lightning | longshot > steady_aim | common | +4 | +0.5% | 2 | 2.42 | 92.6 | 23% |
| arrow_lightning | longshot > arrowstorm | rare | +1 | +0.1% | 2 | 0.75 | 62.8 | 5% |
| arrow_lightning | longshot > storm_call | uncommon | -4 | -0.5% | 2 | 0.80 | 63.3 | 0% |
| arrow_lightning | longshot > static_charge | common | -6 | -0.8% | 2 | 0.78 | 41.9 | 0% |
| arrow_lightning | longshot > slash | common | -8 | -1.0% | 2 | 0.36 | 57.0 | 15% |
| arrow_lightning | longshot > discharge | uncommon | -8 | -1.1% | 2 | 1.83 | 87.5 | 0% |
| arrow_lightning | longshot > heavens_wrath | rare | -9 | -1.1% | 2 | 0.83 | 68.8 | 0% |
| arrow_lightning | longshot > chain_lightning | common | -15 | -1.9% | 2 | 1.88 | 63.7 | 0% |
| arrow_lightning | longshot > spark | common | -15 | -1.9% | 2 | 1.65 | 27.3 | 0% |
| arrow_lightning | longshot > thunderbolt | common | -18 | -2.3% | 2 | 0.80 | 45.6 | 0% |
| rune_lightning | longshot > discharge | uncommon | +119 | +15.3% | 5 | 1.25 | 232.2 | 0% |
| rune_lightning | longshot > rune_of_echo | rare | +117 | +14.9% | 4 | 0.74 | 0.0 | 0% |
| rune_lightning | longshot > heavens_wrath | rare | +84 | +10.7% | 4 | 1.30 | 134.1 | 0% |
| rune_lightning | longshot > insight_rune | common | +66 | +8.4% | 3 | 1.01 | 0.0 | 0% |
| rune_lightning | longshot > rune_of_many | uncommon | +64 | +8.1% | 3 | 2.43 | 0.0 | 0% |
| rune_lightning | longshot > tally_rune | uncommon | +43 | +5.5% | 3 | 0.67 | 0.0 | 0% |
| rune_lightning | longshot > conductor | rare | +20 | +2.6% | 3 | 0.42 | 0.0 | 0% |
| rune_lightning | longshot > gather_rune | common | +16 | +2.0% | 3 | 2.35 | 0.0 | 0% |
| rune_lightning | longshot > thunderbolt | common | -15 | -1.9% | 3 | 2.09 | 132.9 | 0% |
| rune_lightning | longshot > static_charge | common | -17 | -2.2% | 3 | 2.29 | 54.9 | 0% |
| rune_lightning | longshot > chain_lightning | common | -28 | -3.6% | 3 | 2.55 | 73.7 | 0% |
| rune_lightning | longshot > storm_call | uncommon | -28 | -3.6% | 3 | 0.94 | 61.5 | 0% |
| rune_lightning | longshot > spark | common | -29 | -3.7% | 3 | 1.58 | 26.8 | 0% |
| sword_wind | slash > cleave | uncommon | +111 | +12.5% | 3 | 1.21 | 169.5 | 35% |
| sword_wind | slash > iai_slash | uncommon | +72 | +8.1% | 3 | 2.46 | 0.0 | 0% |
| sword_wind | slash > afterimage | rare | +70 | +7.9% | 3 | 1.19 | 238.2 | 52% |
| sword_wind | slash > longshot | common | +61 | +6.9% | 3 | 1.32 | 204.4 | 56% |
| sword_wind | slash > dragon_blade | rare | +54 | +6.1% | 3 | 0.92 | 191.0 | 42% |
| sword_wind | slash > tailwind | uncommon | +24 | +2.7% | 2 | 0.97 | 0.0 | 0% |
| sword_wind | slash > blade_dance | common | +8 | +0.9% | 2 | 1.86 | 81.1 | 16% |
| sword_wind | slash > cross_slash | uncommon | +4 | +0.5% | 2 | 2.03 | 99.1 | 18% |
| sword_wind | slash > pursuit | common | +3 | +0.3% | 2 | 3.35 | 78.7 | 4% |
| sword_wind | slash > gale | common | +3 | +0.3% | 2 | 3.07 | 44.5 | 0% |
| sword_wind | slash > cutting_wind | common | -17 | -1.9% | 2 | 1.20 | 63.2 | 0% |
| sword_wind | slash > updraft | common | -21 | -2.3% | 2 | 1.35 | 0.0 | 0% |
| sword_wind | slash > jab | common | -25 | -2.8% | 2 | 1.09 | 46.7 | 10% |

## casual player

| deck | swap | rarity | wave delta | rel | +-se | plays/wave | dmg/action | at red |
|---|---|---|---|---|---|---|---|---|
| sword_wind | slash > afterimage | rare | +60 | +8.7% | 2 | 1.22 | 129.8 | 46% |
| sword_wind | slash > dragon_blade | rare | +17 | +2.5% | 2 | 1.31 | 75.2 | 31% |
| sword_wind | slash > cross_slash | uncommon | +12 | +1.7% | 2 | 2.13 | 64.2 | 20% |
| sword_wind | slash > pursuit | common | +9 | +1.4% | 2 | 3.41 | 56.8 | 8% |
| sword_wind | slash > cleave | uncommon | +2 | +0.2% | 2 | 1.19 | 56.2 | 12% |
| sword_wind | slash > gale | common | -11 | -1.6% | 2 | 1.70 | 36.9 | 0% |
| sword_wind | slash > blade_dance | common | -15 | -2.2% | 2 | 2.38 | 43.3 | 10% |
| sword_wind | slash > cutting_wind | common | -16 | -2.4% | 2 | 1.86 | 49.1 | 0% |
| sword_wind | slash > jab | common | -21 | -3.1% | 2 | 1.41 | 47.9 | 27% |
| sword_wind | slash > iai_slash | uncommon | -21 | -3.1% | 2 | 0.00 | 0.0 | 0% |
| sword_wind | slash > updraft | common | -21 | -3.1% | 2 | 0.20 | 0.0 | 0% |
| sword_wind | slash > tailwind | uncommon | -21 | -3.1% | 2 | 0.00 | 0.0 | 0% |

## red player

| deck | swap | rarity | wave delta | rel | +-se | plays/wave | dmg/action | at red |
|---|---|---|---|---|---|---|---|---|
| sword_wind | slash > cleave | uncommon | +154 | +18.3% | 3 | 1.26 | 227.7 | 41% |
| sword_wind | slash > afterimage | rare | +82 | +9.8% | 2 | 1.25 | 324.0 | 67% |
| sword_wind | slash > dragon_blade | rare | +58 | +6.9% | 2 | 0.64 | 512.7 | 100% |
| sword_wind | slash > iai_slash | uncommon | +29 | +3.5% | 2 | 1.96 | 0.0 | 0% |
| sword_wind | slash > tailwind | uncommon | +20 | +2.4% | 2 | 0.98 | 0.0 | 0% |
| sword_wind | slash > gale | common | +1 | +0.1% | 2 | 3.03 | 39.1 | 0% |
| sword_wind | slash > pursuit | common | -1 | -0.1% | 2 | 3.44 | 65.5 | 3% |
| sword_wind | slash > cross_slash | uncommon | -4 | -0.4% | 2 | 1.99 | 84.8 | 20% |
| sword_wind | slash > blade_dance | common | -11 | -1.3% | 2 | 1.70 | 62.7 | 24% |
| sword_wind | slash > cutting_wind | common | -15 | -1.9% | 2 | 1.24 | 62.3 | 0% |
| sword_wind | slash > updraft | common | -21 | -2.5% | 2 | 1.29 | 0.0 | 0% |
| sword_wind | slash > jab | common | -24 | -2.9% | 2 | 0.91 | 27.1 | 2% |

## Rarity bands (typical player, median relative change by host deck)

- arrow_lightning: common -0.8%, uncommon +3.2%, rare +0.1%
- sword_wind: common +0.3%, uncommon +8.1%, rare +7.9%
- rune_lightning: common -1.9%, uncommon +8.1%, rare +10.7%

## Flags (typical)

- insight_rune (common) +8.4% in rune_lightning: above the uncommon band
- discharge (uncommon) -1.1% in arrow_lightning: at or below the common band
- discharge (uncommon) +15.3% in rune_lightning: very strong
- storm_call (uncommon) -0.5% in arrow_lightning: at or below the common band
- storm_call (uncommon) -3.6% in rune_lightning: at or below the common band
- heavens_wrath (rare) -1.1% in arrow_lightning: at or below the common band
