# Card art status

Card art lives in `Assets/Art/CardFace/Art/`, one PNG per card, named exactly after the card's id
(for example `slash.png`). The game finds a card's art by that name. Each new file also has to be
added to the Pictures list on the battle view in `Assets/Prefabs/Battle.prefab` and on the gallery
in `Assets/Prefabs/CardGallery.prefab`. The existing 22 files are all hooked up in both.

33 cards in all: 21 have art and 12 are missing it.

## Missing art (12)

Sword (elf), all 9:
- [ ] slash — Slash (common)
- [ ] jab — Jab (common)
- [ ] pursuit — Pursuit (common)
- [ ] blade_dance — Blade Dance (common)
- [ ] cross_slash — Cross Slash (uncommon)
- [ ] cleave — Cleave (uncommon)
- [ ] iai_slash — Iai Slash (uncommon)
- [ ] afterimage — Afterimage (rare)
- [ ] dragon_blade — Dragon Blade (red)

Lightning (mage):
- [ ] static_charge — Static Charge (common)

Wind (mage):
- [ ] gale — Gale (common)
- [ ] cutting_wind — Cutting Wind (common)

## Has art (21)

Arrow (elf): longshot, twin_shot, steady_aim, piercing_arrow, volley, heavy_shot, arrowstorm

Rune (elf): gather_rune, insight_rune, rune_of_many, tally_rune, rune_of_echo

Lightning (mage): spark, chain_lightning, thunderbolt, discharge, storm_call, conductor, heavens_wrath

Wind (mage): updraft, tailwind

## Leftover

- `quick_shot.png` has art but no card uses it any more (no quick_shot card in cards.json).
