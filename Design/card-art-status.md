# Card art status

Card art lives in `Assets/Art/CardFace/Art/`, one PNG per card, named exactly after the card's id
(for example `slash.png`). The game finds a card's art by that name. Each new file also has to be
added to the Pictures list on the battle view in `Assets/Prefabs/Battle.prefab` and on the gallery
in `Assets/Prefabs/CardGallery.prefab`. All 34 files are hooked up in both.

Card text is the English text with the base (not upgraded) numbers filled in.

33 cards in all, and every one has art. The sword art is revision 6 of the sword pack; Static Charge, Gale and Cutting Wind were drawn in the same style on the mage palette.

## Added (12)

Sword (elf):
- [x] slash — Slash (common, cost 1): "Deal 22 sword damage."
- [x] jab — Jab (common, cost 1): "Deal 18 sword damage. Draw a card."
- [x] pursuit — Pursuit (common, cost 1): "Deal 11 sword damage 2 times. Level-up: 1 more hit."
- [x] blade_dance — Blade Dance (common, cost 2): "Deal 9 sword damage 5 times."
- [x] cross_slash — Cross Slash (uncommon, cost 1): "Deal 14 sword damage 2 times."
- [x] cleave — Cleave (uncommon, cost 2): "Deal 42 sword damage. Level-up: refund 1 action."
- [x] iai_slash — Iai Slash (uncommon, cost 1): "Level up Fervor. The enemy takes 50% more damage this turn. Your next sword card is free."
- [x] afterimage — Afterimage (rare, cost 1): "Deal 13 sword damage 2 times. At red, play it twice."
- [x] dragon_blade — Dragon Blade (red, cost 2): "Deal 22 sword damage 3 times. Comes to your hand when Fervor first turns red."

Lightning (mage):
- [x] static_charge — Static Charge (common, cost 1): "Deal 12 lightning damage 3 times. +4 per other copy you own (max +12)."

Wind (mage):
- [x] gale — Gale (common, cost 1): "Deal 10 wind damage 2 times. Next elf attack: +1 hit."
- [x] cutting_wind — Cutting Wind (common, cost 1): "Deal 42 wind damage."

## Earlier art (21)

Arrow (elf):
- [x] longshot — Longshot (common, cost 1): "Deal 36 arrow damage."
- [x] twin_shot — Twin Shot (common, cost 1): "Deal 18 arrow damage 2 times."
- [x] steady_aim — Steady Aim (common, cost 1): "Deal 22 arrow damage. +1 per Combo."
- [x] piercing_arrow — Piercing Arrow (uncommon, cost 1): "Deal 7 arrow damage 3 times. Its hits always crit."
- [x] volley — Volley (common, cost 2): "Deal 9 arrow damage 7 times."
- [x] heavy_shot — Heavy Shot (uncommon, cost 2): "Deal 85 arrow damage."
- [x] arrowstorm — Arrowstorm (rare, cost 2): "Deal 11 arrow damage 4 times. Repeat once per 8 Combo."

Rune (elf):
- [x] gather_rune — Gather Rune (common, cost 0): "Gain 5 Combo. Draw a Chain Lightning."
- [x] insight_rune — Insight Rune (common, cost 0): "Gain 3 Combo. Draw a card."
- [x] rune_of_many — Rune of Many (uncommon, cost 1): "Gain 5 Combo. Next elf attack: +1 hit per 10 Combo."
- [x] tally_rune — Tally Rune (uncommon, cost 0): "Gain 2 Combo per hit. Counts this turn's hits."
- [x] rune_of_echo — Rune of Echo (rare, cost 0): "Replay your next Attack. Once per 30 Combo (max 2). Gain 3 Combo."

Lightning (mage):
- [x] spark — Spark (common, cost 1): "Deal 12 lightning damage 2 times. Draw a card."
- [x] chain_lightning — Chain Lightning (common, cost 1): "Deal 22 lightning damage. +1 hit per Chain."
- [x] thunderbolt — Thunderbolt (common, cost 1): "Deal 30 lightning damage. +1 per Combo."
- [x] discharge — Discharge (uncommon, cost 1): "Deal 4 lightning damage per Combo. Then reset Combo to 0."
- [x] storm_call — Storm Call (uncommon, cost 2): "Deal 20 lightning damage 6 times."
- [x] conductor — Conductor (rare, cost 0): "Lightning hits add +4 Combo. Lasts this turn."
- [x] heavens_wrath — Heaven's Wrath (rare, cost 2): "Deal 60 lightning damage. +5 per Combo."

Wind (mage):
- [x] updraft — Updraft (common, cost 1): "Next elf attack: +1 hit. Draw a card."
- [x] tailwind — Tailwind (uncommon, cost 1): "Elf attacks: +1 hit. Lasts this turn."

## Leftover

- `quick_shot.png` has art but no card uses it any more (no quick_shot card in cards.json).
