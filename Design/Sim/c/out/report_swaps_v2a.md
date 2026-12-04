# Q4 swap tests (v2a)

Change in 3-turn wave damage when one basic card is replaced (n = 4000 waves each, common seeds; the rough standard error of a difference is shown). "dmg/action" is what the new card itself dealt per action spent on it in the swapped deck (0 for supports: their value shows up in other cards).

## typical player

| deck | swap | rarity | wave delta | rel | +-se | plays/wave | dmg/action | at red |
|---|---|---|---|---|---|---|---|---|
| arrow_lightning | longshot > heavy_shot | uncommon | +53 | +6.8% | 3 | 1.00 | 100.6 | 22% |
| arrow_lightning | longshot > volley | common | +38 | +4.8% | 2 | 2.05 | 56.6 | 1% |
| arrow_lightning | longshot > piercing_arrow | uncommon | +14 | +1.7% | 2 | 1.80 | 57.2 | 1% |
| arrow_lightning | longshot > twin_shot | common | +9 | +1.1% | 2 | 2.82 | 56.1 | 3% |
| arrow_lightning | longshot > conductor | rare | +4 | +0.5% | 3 | 0.41 | 0.0 | 0% |
| arrow_lightning | longshot > steady_aim | common | +3 | +0.4% | 2 | 2.48 | 93.3 | 24% |
| arrow_lightning | longshot > discharge | uncommon | +1 | +0.1% | 2 | 1.92 | 103.8 | 0% |
| arrow_lightning | longshot > static_charge | common | -5 | -0.6% | 3 | 0.77 | 42.0 | 0% |
| arrow_lightning | longshot > slash | common | -11 | -1.3% | 2 | 0.31 | 49.3 | 12% |
| arrow_lightning | longshot > arrowstorm | rare | -12 | -1.6% | 2 | 0.42 | 52.7 | 7% |
| arrow_lightning | longshot > heavens_wrath | rare | -13 | -1.6% | 2 | 0.77 | 68.1 | 0% |
| arrow_lightning | longshot > storm_call | uncommon | -14 | -1.8% | 3 | 0.54 | 50.3 | 0% |
| arrow_lightning | longshot > spark | common | -16 | -2.0% | 3 | 1.44 | 21.3 | 0% |
| arrow_lightning | longshot > chain_lightning | common | -16 | -2.1% | 3 | 1.66 | 56.6 | 0% |
| arrow_lightning | longshot > thunderbolt | common | -19 | -2.4% | 2 | 1.03 | 45.5 | 0% |
| rune_lightning | longshot > discharge | uncommon | +184 | +23.7% | 6 | 1.31 | 289.3 | 0% |
| rune_lightning | longshot > rune_of_echo | rare | +105 | +13.6% | 4 | 0.73 | 0.0 | 0% |
| rune_lightning | longshot > heavens_wrath | rare | +84 | +10.8% | 4 | 1.33 | 132.4 | 0% |
| rune_lightning | longshot > rune_of_many | uncommon | +61 | +7.8% | 3 | 2.49 | 0.0 | 0% |
| rune_lightning | longshot > gather_rune | common | +9 | +1.2% | 3 | 2.32 | 0.0 | 0% |
| rune_lightning | longshot > tally_rune | uncommon | -10 | -1.2% | 3 | 0.00 | 0.0 | 0% |
| rune_lightning | longshot > conductor | rare | -14 | -1.8% | 3 | 0.24 | 0.0 | 0% |
| rune_lightning | longshot > static_charge | common | -15 | -1.9% | 3 | 2.28 | 55.7 | 0% |
| rune_lightning | longshot > thunderbolt | common | -20 | -2.5% | 3 | 2.32 | 126.3 | 0% |
| rune_lightning | longshot > insight_rune | common | -23 | -2.9% | 3 | 0.16 | 0.0 | 0% |
| rune_lightning | longshot > storm_call | uncommon | -32 | -4.1% | 3 | 0.52 | 50.7 | 0% |
| rune_lightning | longshot > spark | common | -37 | -4.7% | 3 | 1.32 | 20.9 | 0% |
| rune_lightning | longshot > chain_lightning | common | -37 | -4.8% | 3 | 2.15 | 64.2 | 0% |
| sword_wind | slash > cleave | uncommon | +157 | +18.7% | 3 | 1.24 | 190.1 | 28% |
| sword_wind | slash > afterimage | rare | +82 | +9.8% | 3 | 1.22 | 243.9 | 49% |
| sword_wind | slash > longshot | common | +80 | +9.5% | 3 | 1.32 | 207.1 | 58% |
| sword_wind | slash > iai_slash | uncommon | +72 | +8.5% | 2 | 2.44 | 0.0 | 0% |
| sword_wind | slash > dragon_blade | rare | +28 | +3.4% | 2 | 0.74 | 190.2 | 44% |
| sword_wind | slash > tailwind | uncommon | +23 | +2.8% | 2 | 0.94 | 0.0 | 0% |
| sword_wind | slash > blade_dance | common | +15 | +1.8% | 2 | 1.95 | 80.5 | 17% |
| sword_wind | slash > pursuit | common | +11 | +1.3% | 2 | 3.33 | 80.3 | 4% |
| sword_wind | slash > gale | common | +8 | +1.0% | 2 | 3.12 | 44.2 | 0% |
| sword_wind | slash > cross_slash | uncommon | +4 | +0.4% | 2 | 1.92 | 90.9 | 19% |
| sword_wind | slash > cutting_wind | common | -9 | -1.0% | 2 | 1.36 | 62.9 | 0% |
| sword_wind | slash > updraft | common | -16 | -1.9% | 2 | 1.26 | 0.0 | 0% |
| sword_wind | slash > jab | common | -20 | -2.4% | 2 | 0.96 | 41.7 | 11% |

## casual player

| deck | swap | rarity | wave delta | rel | +-se | plays/wave | dmg/action | at red |
|---|---|---|---|---|---|---|---|---|
| sword_wind | slash > afterimage | rare | +59 | +9.1% | 2 | 1.22 | 114.8 | 38% |
| sword_wind | slash > cleave | uncommon | +15 | +2.3% | 2 | 1.20 | 52.8 | 0% |
| sword_wind | slash > pursuit | common | +15 | +2.3% | 2 | 3.41 | 56.9 | 8% |
| sword_wind | slash > cross_slash | uncommon | +8 | +1.2% | 2 | 2.07 | 58.2 | 20% |
| sword_wind | slash > blade_dance | common | -6 | -0.9% | 2 | 2.39 | 43.6 | 10% |
| sword_wind | slash > gale | common | -6 | -1.0% | 2 | 1.70 | 36.8 | 0% |
| sword_wind | slash > dragon_blade | rare | -9 | -1.4% | 2 | 1.32 | 59.9 | 32% |
| sword_wind | slash > cutting_wind | common | -12 | -1.9% | 2 | 2.01 | 48.2 | 0% |
| sword_wind | slash > iai_slash | uncommon | -17 | -2.6% | 2 | 0.00 | 0.0 | 0% |
| sword_wind | slash > updraft | common | -17 | -2.6% | 2 | 0.20 | 0.0 | 0% |
| sword_wind | slash > tailwind | uncommon | -17 | -2.6% | 2 | 0.00 | 0.0 | 0% |
| sword_wind | slash > jab | common | -17 | -2.6% | 2 | 1.39 | 42.6 | 27% |

## red player

| deck | swap | rarity | wave delta | rel | +-se | plays/wave | dmg/action | at red |
|---|---|---|---|---|---|---|---|---|
| sword_wind | slash > cleave | uncommon | +237 | +30.0% | 3 | 1.30 | 266.4 | 43% |
| sword_wind | slash > afterimage | rare | +99 | +12.6% | 2 | 1.27 | 312.5 | 64% |
| sword_wind | slash > iai_slash | uncommon | +33 | +4.2% | 2 | 1.95 | 0.0 | 0% |
| sword_wind | slash > dragon_blade | rare | +33 | +4.1% | 2 | 0.54 | 549.0 | 100% |
| sword_wind | slash > tailwind | uncommon | +20 | +2.5% | 2 | 0.95 | 0.0 | 0% |
| sword_wind | slash > gale | common | +7 | +0.9% | 2 | 3.10 | 38.8 | 0% |
| sword_wind | slash > pursuit | common | +6 | +0.7% | 2 | 3.40 | 66.5 | 3% |
| sword_wind | slash > blade_dance | common | -2 | -0.3% | 2 | 1.85 | 61.2 | 22% |
| sword_wind | slash > cross_slash | uncommon | -3 | -0.4% | 2 | 1.83 | 76.2 | 21% |
| sword_wind | slash > cutting_wind | common | -8 | -1.0% | 2 | 1.42 | 61.9 | 0% |
| sword_wind | slash > updraft | common | -15 | -1.9% | 2 | 1.23 | 0.0 | 0% |
| sword_wind | slash > jab | common | -19 | -2.4% | 2 | 0.77 | 23.1 | 1% |

## Rarity bands (typical player, median relative change by host deck)

- arrow_lightning: common -0.6%, uncommon +1.7%, rare -1.6%
- sword_wind: common +1.0%, uncommon +8.5%, rare +9.8%
- rune_lightning: common -2.5%, uncommon +7.8%, rare +10.8%

## Flags (typical)

- arrowstorm (rare) -1.6% in arrow_lightning: at or below the common band
- cross_slash (uncommon) +0.4% in sword_wind: at or below the common band
- cleave (uncommon) +18.7% in sword_wind: very strong
- tally_rune (uncommon) -1.2% in rune_lightning: at or below the common band
- discharge (uncommon) +23.7% in rune_lightning: very strong
- storm_call (uncommon) -1.8% in arrow_lightning: at or below the common band
- storm_call (uncommon) -4.1% in rune_lightning: at or below the common band
- conductor (rare) -1.8% in rune_lightning: at or below the common band
- heavens_wrath (rare) -1.6% in arrow_lightning: at or below the common band
- longshot (common) +9.5% in sword_wind: above the uncommon band
