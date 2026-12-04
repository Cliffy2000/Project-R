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
