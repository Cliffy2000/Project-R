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
