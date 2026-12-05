# Fervor / chain card draft: iterations

Every version of the draft cards and rules, newest last. The current files are
cards.json and keywords.json beside this one; each version's copy is in history/.

## v1: first full draft

**Rules (keywords.json)**
- Fervor, the elf's gauge. Arrow hits are worth 1 point and sword hits 2. Levels go none, white, yellow, red, needing 6, 6 and 8 points.
- Progress inside a level clears at turn end, but the level stays. Red drops to yellow at turn end. Variant B, to test against: red is spent by the first elf attack played at red.
- The gauge clears at every new wave.
- Bonuses stack:
  - white: hits deal 20% more;
  - yellow: a 25% crit chance;
  - red: two bonus hits in front at 75% of the first hit, and a guaranteed crit on the last hit.
- A crit deals 250%.
- Combo is shared and clears every turn. Each hit adds Combo:
  - arrow: 2;
  - sword: 1;
  - wind: 1;
  - lightning: 1 + 2 × chain.
- Chain counts the lightning cards (support included) played in a row before this one this turn. A non-lightning attack breaks it; non-lightning supports pass through.

**Scale.** The basic 1-action card is about 40 damage, against about 32 on the live cards. Enemy HP is to be scaled to match, from what the simulations show.

**Cards**
- **Arrows.** Quick Shot is removed: without its draw it was Longshot.
  - Piercing Arrow's hits always crit.
  - Volley became common, mirroring the sword's 5-hit common.
  - Steady Aim and Arrowstorm still read Combo.
- **Swords** are new:
  - Slash, Jab, Pursuit and Blade Dance are common.
  - Cross Slash, Cleave and Iai Slash are uncommon.
  - Afterimage and Dragon Blade are rare. Dragon Blade is never in a starter.
  - Sword hits fill fervor twice as fast, so they carry slightly less damage per action than arrows.
- **Lightning:**
  - Chain Lightning was reworked to 1 hit + 1 per Chain.
  - Its old copies mechanic became Static Charge.
  - Combo-reading numbers were rescaled.
- **Wind:**
  - Updraft (common, +1 hit to the next elf attack, draw).
  - Gale (common attack, +1 hit to the next elf attack).
  - Cutting Wind (common attack).
  - Tailwind (uncommon, elf attacks +1 hit this turn).
- **Runes** are kept, with their Combo thresholds retuned.

**Starters**, 15 cards each: arrow + lightning, rune + lightning, sword + wind (with Iai Slash).

### v1 results: the three simulations (reports in Design/Sim/a, b, c)

**All three agree:**
- **sword_wind deals 2.4 to 2.8 times the other starters.**
  - Waves: A 1776 / 634 / 639, B (planner) 1811 / 655 / 663, C (typical) 1520 / 586 / 595.
  - Swords reach red on turn 1 or 2 in every wave.
  - Red then covers the whole turn, and every elf card at red gets the two bonus hits. A one-hit card is worth 5.5 times its printed damage there.
- **The arrow decks almost never reach red** (2 to 12% of waves, and only on the last card of turn 3). Progress clears every turn, arrows fill at half speed, and half the deck is mage cards.
- **Red is too strong under the default rule.** Variant B cuts sword by 18 to 25%, which isn't enough on its own.
- **The biggest card outliers:**
  - Iai Slash (+20 to 23% of the sword deck by itself);
  - Cleave (its refund, with Iai Slash at red, gave the 2,700-damage turns);
  - Discharge and Rune of Echo in the rune deck;
  - Rune of Many.
- **The weakest cards:**
  - Jab;
  - Insight Rune and Tally Rune (almost never played at cost 1);
  - Spark, Storm Call and Conductor;
  - Heaven's Wrath in the arrow deck.
- **Enemy HP**, once parity is fixed: about ×1.3 to 1.45 on normal waves and ×1.45 to 1.65 on bosses.

**Where they differ** (each one's rule package, which reaches an 11% to 2% spread):
- **A:** arrows 2 points per hit; yellow-to-red 12; 1 red bonus hit; variant B; swords −20%; Iai Slash without vulnerable.
- **B:** swords 1 point per hit; thresholds 5/5/7; no red bonus hits; keep the default red rule; Iai Slash without the free card, vulnerable 25%.
- **C:** variant B, with the spent red dropping to none; progress kept between turns; thresholds 4/4/6; 1 red bonus hit; white and yellow also on mage attacks; swords −20%; Iai Slash vulnerable 25%.

Their rule changes touch rules the user set, so nothing is adopted until the user decides.

## v2: the user's rule decisions, and a full retune

**Rules the user set for v2**
- **Fervor progress carries.** At none, white and yellow, the level and the progress inside it both carry into the next turn. Red never carries.
- **Red is spent** by the first elf attack played at red. The gauge then drops to yellow with 0 progress, and red can be reached again in the same turn. An unspent red drops to yellow at turn end. At red, the gauge shows full.
- **Red bonus hits** deal 50% of the first hit (was 75%). 40% was also tested; it cut only 1 to 3% more, so the payoff keeps 50%.
- **Lightning Combo** per hit is 2 + 2 × chain: 2, 4, 6, 8 (was 1, 3, 5, 7).
- **Iai Slash** keeps 50% vulnerable.
- **Some arrow cards get more hits**, for a wider spread of hit counts.
- **Targets, per turn:**
  - arrow + lightning: about 200;
  - rune + lightning (the Chain Lightning style): 150 to 300;
  - sword: 100 to 500, where 100 is a rare turn when fervor doesn't build.
- **The sword nerf** belongs on the non-red levels, heavily; red stays the big payoff.

**What tuning found** (a quick harness on simulation A's engine, with the v2 rules patched in)
- **Both elf decks sit at yellow from turn 2 on.** Progress carries and a spent red falls back to yellow, so every elf hit keeps +20% and the crit chance for the rest of the fight; mage hits never get them.
  - So the sword deck is rarely at none or white after turn 1. Cutting its base numbers is what cuts its non-red play.
  - And the arrow deck stopped playing its lightning cards. In boss fights it pulled ahead of sword, at about 320 a turn against 280. So damage moved from arrows into lightning, which steadies the arrow deck.
- **Dragon Blade at 34 added a third to the sword deck,** with turns up to 1,000. It comes to hand at the first red, is shuffled back and drawn again (about twice a wave), and Iai Slash makes it free. At 22 it adds about a tenth, and the sword deck's best turns reach about 550.

**Cards** (upgrades in brackets)
- **Arrows:**
  - Piercing Arrow: 3 hits of 7, always crit (9).
  - Volley: 7 hits of 9 (12).
  - Arrowstorm: 4 hits of 11, repeat per 8 Combo (14).
  - Longshot 36 (47); Twin Shot 2 × 18 (23); Steady Aim 22 + 1 per Combo (28 + 2); Heavy Shot 85 (110).
- **Swords**, cut about 40% at base:
  - Slash 22 (28); Jab 18 (24); Pursuit 2 × 11 (14); Blade Dance 5 × 9 (12); Cross Slash 2 × 14 (18).
  - Cleave 42 (54); Afterimage 2 × 13 (17); Dragon Blade 3 × 22 (29).
- **Lightning**, raised:
  - Spark 2 × 12 (15); Chain Lightning 22 (28); Static Charge 3 × 12 (15); Thunderbolt 30 + Combo (38); Storm Call 6 × 20 (26).
  - Discharge 4 per Combo (6).
  - Conductor now costs 0.
- **Runes:**
  - Insight Rune costs 0, 3 Combo (5).
  - Tally Rune costs 0.
  - Rune of Many now gives the next elf attack (not any attack) +1 hit per 10 Combo (8). That also ends the Rune of Many plus Discharge spike.
  - Rune of Echo needs 30 Combo per replay (25).
- **Wind:** Gale 2 × 10 (14); Cutting Wind 42 (56).

### v2 results: tuning harness (simulation A's engine and search player, 3-turn waves, no HP cap)
- **arrow_lightning:**
  - turns 1 / 2 / 3: 176 / 201 / 302;
  - turn 2 ranges 155 to 254 (10th to 90th percentile);
  - boss turns about 268.
- **rune_lightning:**
  - 181 / 179 / 242;
  - turns range about 147 to 330;
  - boss about 243.
- **sword_wind:**
  - 224 / 312 / 320;
  - turn 1 ranges 110 to 374, later turns 209 to 446;
  - boss about 279.
- **The sword deck with Dragon Blade:**
  - 232 / 362 / 342;
  - turn 2 ranges 216 to 557, with a highest turn of 687.
- **Single-card swaps** add 4 to 11%: Heavy Shot, Arrowstorm, Conductor, Rune of Echo, Storm Call, Heaven's Wrath, Afterimage, Tailwind.
  - Dragon Blade plus Cleave in place of Jab adds 19%.
- **Turn 3 runs high** in the arrow decks because the player saves up to reach red on the wave's last turn. With real HP, most normal waves end before turn 3.

## v2.1: into the game

The user kept Dragon Blade at 22 and set Conductor to 3 Combo per hit (upgrade 4). Simulation B had asked for 2, and C for 4. Iai Slash's vulnerable is now written in percent (v 50, upgrade 75, amount v / 100), so its text can show {v}%.

v2.1 is now the game's live data:
- Assets/Data cards, keywords and decks;
- the en, zh and ja card, keyword and deck text;
- chain added to the formula names in combat_settings.

The starters are arrow-lightning, rune-lightning and the new sword-wind. Quick Shot is gone. The tutorial decks are set to the plan:
- tutorial1's first hand is all arrows. Twin Shot is the third card, and Chain Lightning and Discharge are its seventh and eighth.
- tutorial2 has only had Quick Shot replaced.

The other number changes the simulations asked for (Cleave, Rune of Many, Rune of Echo, Cross Slash, Arrowstorm, the arrow trims, the sword floor, Iai Slash unique) are not applied.

The combat code doesn't run these rules yet. Until it does, the game rejects this data when it loads.

## v2.2: the rules in the code

Card and data changes from the user:
- Conductor goes back to 4 Combo per hit (upgrade 6).
- Dragon Blade gets a new rarity, red, for the harder-to-reach playstyle. Red has its own ribbon, comes up in the shop as often as rare (weight 10) and costs the same (6).
- The sword keyword is silver (#c9d1db).
- Iai Slash stays uncommon. The simulations' other number changes wait.

The keyword rules now run in the combat code (Combat.cs, with CardEffects.cs and GameData.cs):
- Fervor, chain, crits and vulnerable.
- levelUp and onLevelUp.
- alwaysCrit, replaysAtRed, toHandOnFirstRed, and unique in the shop.

Fervor's numbers are fields in keywords.json: whiteDamage, yellowCritChance, critDamage, redBonusHits, redBonusDamage. The prose notes became _ fields.

Combo no longer has switchGain or a streak; chain replaces streak among the formula names.

The scripts compile. The screen doesn't show the Fervor gauge, crits or the red rarity's look beyond its ribbon yet.
