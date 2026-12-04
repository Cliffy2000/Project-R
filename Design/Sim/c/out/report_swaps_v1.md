# Q4 swap tests (v1)

Change in 3-turn wave damage when one basic card is replaced (n = 4000 waves each, common seeds; the rough standard error of a difference is shown). "dmg/action" is what the new card itself dealt per action spent on it in the swapped deck (0 for supports: their value shows up in other cards).

## typical player

| deck | swap | rarity | wave delta | rel | +-se | plays/wave | dmg/action | at red |
|---|---|---|---|---|---|---|---|---|
| arrow_lightning | longshot > volley | common | +55 | +9.3% | 1 | 2.07 | 51.5 | 0% |
| arrow_lightning | longshot > piercing_arrow | uncommon | +25 | +4.3% | 1 | 2.24 | 55.1 | 0% |
| arrow_lightning | longshot > heavy_shot | uncommon | +15 | +2.6% | 1 | 0.83 | 56.6 | 0% |
| arrow_lightning | longshot > twin_shot | common | +14 | +2.4% | 1 | 2.88 | 45.9 | 0% |
| arrow_lightning | longshot > conductor | rare | +12 | +2.1% | 1 | 0.42 | 0.0 | 0% |
| arrow_lightning | longshot > discharge | uncommon | +5 | +0.8% | 1 | 1.92 | 77.6 | 0% |
| arrow_lightning | longshot > static_charge | common | +4 | +0.7% | 1 | 0.73 | 30.0 | 0% |
| arrow_lightning | longshot > arrowstorm | rare | +3 | +0.5% | 1 | 0.42 | 46.5 | 0% |
| arrow_lightning | longshot > slash | common | +1 | +0.2% | 1 | 0.53 | 42.5 | 0% |
| arrow_lightning | longshot > chain_lightning | common | 0 | -0.0% | 1 | 1.71 | 43.1 | 0% |
| arrow_lightning | longshot > steady_aim | common | -1 | -0.1% | 1 | 2.55 | 54.6 | 0% |
| arrow_lightning | longshot > storm_call | uncommon | -4 | -0.7% | 1 | 0.52 | 36.0 | 0% |
| arrow_lightning | longshot > spark | common | -6 | -1.0% | 1 | 1.49 | 16.0 | 0% |
| arrow_lightning | longshot > heavens_wrath | rare | -8 | -1.4% | 1 | 0.73 | 49.1 | 0% |
| arrow_lightning | longshot > thunderbolt | common | -14 | -2.3% | 1 | 0.72 | 31.9 | 0% |
| rune_lightning | longshot > discharge | uncommon | +179 | +30.2% | 4 | 1.34 | 230.0 | 0% |
| rune_lightning | longshot > heavens_wrath | rare | +89 | +14.9% | 2 | 1.35 | 101.8 | 0% |
| rune_lightning | longshot > rune_of_echo | rare | +88 | +14.7% | 3 | 0.74 | 0.0 | 0% |
| rune_lightning | longshot > rune_of_many | uncommon | +64 | +10.8% | 2 | 2.52 | 0.0 | 0% |
| rune_lightning | longshot > gather_rune | common | +13 | +2.1% | 2 | 2.35 | 0.0 | 0% |
| rune_lightning | longshot > static_charge | common | +7 | +1.2% | 1 | 2.22 | 42.0 | 0% |
| rune_lightning | longshot > conductor | rare | -4 | -0.6% | 2 | 0.22 | 0.0 | 0% |
| rune_lightning | longshot > thunderbolt | common | -7 | -1.1% | 1 | 2.22 | 98.9 | 0% |
| rune_lightning | longshot > tally_rune | uncommon | -9 | -1.5% | 1 | 0.04 | 0.0 | 0% |
| rune_lightning | longshot > chain_lightning | common | -12 | -2.0% | 1 | 2.30 | 49.9 | 0% |
| rune_lightning | longshot > insight_rune | common | -12 | -2.1% | 1 | 0.17 | 0.0 | 0% |
| rune_lightning | longshot > spark | common | -19 | -3.2% | 1 | 1.40 | 16.0 | 0% |
| rune_lightning | longshot > storm_call | uncommon | -20 | -3.4% | 1 | 0.47 | 36.0 | 0% |
| sword_wind | slash > iai_slash | uncommon | +309 | +20.3% | 7 | 2.68 | 0.0 | 0% |
| sword_wind | slash > cleave | uncommon | +232 | +15.3% | 8 | 1.28 | 355.8 | 52% |
| sword_wind | slash > afterimage | rare | +146 | +9.6% | 7 | 1.27 | 370.2 | 52% |
| sword_wind | slash > dragon_blade | rare | +34 | +2.3% | 7 | 0.99 | 265.9 | 50% |
| sword_wind | slash > longshot | common | +16 | +1.1% | 7 | 1.25 | 246.6 | 70% |
| sword_wind | slash > blade_dance | common | -7 | -0.5% | 6 | 2.10 | 131.3 | 28% |
| sword_wind | slash > cross_slash | uncommon | -22 | -1.5% | 6 | 2.27 | 184.0 | 49% |
| sword_wind | slash > pursuit | common | -36 | -2.3% | 6 | 3.51 | 146.1 | 41% |
| sword_wind | slash > tailwind | uncommon | -51 | -3.3% | 6 | 0.93 | 0.0 | 0% |
| sword_wind | slash > jab | common | -68 | -4.5% | 6 | 1.65 | 112.2 | 53% |
| sword_wind | slash > updraft | common | -83 | -5.5% | 6 | 1.18 | 0.0 | 0% |
| sword_wind | slash > gale | common | -90 | -5.9% | 6 | 2.49 | 33.3 | 0% |
| sword_wind | slash > cutting_wind | common | -99 | -6.5% | 6 | 0.23 | 51.3 | 0% |

## casual player

| deck | swap | rarity | wave delta | rel | +-se | plays/wave | dmg/action | at red |
|---|---|---|---|---|---|---|---|---|
| sword_wind | slash > afterimage | rare | +97 | +11.0% | 4 | 1.22 | 131.4 | 23% |
| sword_wind | slash > blade_dance | common | +41 | +4.7% | 4 | 2.27 | 57.9 | 5% |
| sword_wind | slash > cross_slash | uncommon | +41 | +4.7% | 4 | 2.31 | 85.9 | 25% |
| sword_wind | slash > pursuit | common | +21 | +2.4% | 3 | 3.44 | 82.1 | 20% |
| sword_wind | slash > dragon_blade | rare | -22 | -2.4% | 3 | 1.37 | 80.0 | 24% |
| sword_wind | slash > jab | common | -44 | -5.0% | 4 | 2.09 | 63.7 | 39% |
| sword_wind | slash > gale | common | -45 | -5.1% | 4 | 1.13 | 28.0 | 0% |
| sword_wind | slash > iai_slash | uncommon | -50 | -5.7% | 4 | 0.00 | 0.0 | 0% |
| sword_wind | slash > updraft | common | -50 | -5.7% | 4 | 0.20 | 0.0 | 0% |
| sword_wind | slash > tailwind | uncommon | -50 | -5.7% | 4 | 0.00 | 0.0 | 0% |
| sword_wind | slash > cleave | uncommon | -70 | -7.9% | 4 | 1.19 | 69.5 | 0% |
| sword_wind | slash > cutting_wind | common | -75 | -8.5% | 4 | 1.59 | 38.0 | 0% |

## red player

| deck | swap | rarity | wave delta | rel | +-se | plays/wave | dmg/action | at red |
|---|---|---|---|---|---|---|---|---|
| sword_wind | slash > cleave | uncommon | +278 | +18.9% | 8 | 1.35 | 421.1 | 59% |
| sword_wind | slash > iai_slash | uncommon | +243 | +16.5% | 7 | 2.41 | 0.0 | 0% |
| sword_wind | slash > afterimage | rare | +177 | +12.0% | 7 | 1.31 | 433.8 | 61% |
| sword_wind | slash > dragon_blade | rare | +55 | +3.7% | 7 | 0.80 | 600.4 | 100% |
| sword_wind | slash > blade_dance | common | -25 | -1.7% | 6 | 2.11 | 105.3 | 29% |
| sword_wind | slash > cross_slash | uncommon | -25 | -1.7% | 7 | 2.20 | 173.1 | 52% |
| sword_wind | slash > pursuit | common | -39 | -2.6% | 6 | 3.51 | 134.8 | 41% |
| sword_wind | slash > tailwind | uncommon | -47 | -3.2% | 6 | 0.90 | 0.0 | 0% |
| sword_wind | slash > jab | common | -64 | -4.3% | 7 | 1.60 | 109.0 | 55% |
| sword_wind | slash > updraft | common | -86 | -5.8% | 7 | 1.15 | 0.0 | 0% |
| sword_wind | slash > gale | common | -93 | -6.3% | 7 | 2.44 | 31.4 | 0% |
| sword_wind | slash > cutting_wind | common | -101 | -6.8% | 7 | 0.22 | 50.3 | 0% |

## Rarity bands (typical player, median relative change by host deck)

- arrow_lightning: common -0.0%, uncommon +2.6%, rare +0.5%
- sword_wind: common -4.5%, uncommon +15.3%, rare +9.6%
- rune_lightning: common -1.1%, uncommon +10.8%, rare +14.7%

## Flags (typical)

- volley (common) +9.3% in arrow_lightning: above the uncommon band
- cross_slash (uncommon) -1.5% in sword_wind: at or below the common band
- cleave (uncommon) +15.3% in sword_wind: very strong
- iai_slash (uncommon) +20.3% in sword_wind: very strong
- tally_rune (uncommon) -1.5% in rune_lightning: at or below the common band
- discharge (uncommon) +30.2% in rune_lightning: very strong
- storm_call (uncommon) -0.7% in arrow_lightning: at or below the common band
- storm_call (uncommon) -3.4% in rune_lightning: at or below the common band
- conductor (rare) -0.6% in rune_lightning: at or below the common band
- heavens_wrath (rare) -1.4% in arrow_lightning: at or below the common band
- updraft (common) -5.5% in sword_wind: worse than the basic card it replaces
- gale (common) -5.9% in sword_wind: worse than the basic card it replaces
- cutting_wind (common) -6.5% in sword_wind: worse than the basic card it replaces
- tailwind (uncommon) -3.3% in sword_wind: at or below the common band
