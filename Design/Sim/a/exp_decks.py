"""Q7: altered decks (cards added to a starter, as a shop buy would) and spike hunting.

python exp_decks.py [tag] [overrides.json] [cards.json]
"""
import sys, json, time
sys.path.insert(0, '.')
import sim
from engine import Rules

ALTERED = [
    ('sword_wind', []),
    ('sword_wind', ['dragon_blade']),
    ('sword_wind', ['afterimage']),
    ('sword_wind', ['cleave', 'cleave']),
    ('sword_wind', ['tailwind']),
    ('sword_wind', ['tailwind', 'blade_dance']),
    ('sword_wind', ['iai_slash', 'dragon_blade']),
    ('sword_wind', ['cleave', 'cleave', 'iai_slash']),
    ('sword_wind', ['afterimage', 'tailwind', 'dragon_blade']),
    ('arrow_lightning', []),
    ('arrow_lightning', ['arrowstorm']),
    ('arrow_lightning', ['heavy_shot']),
    ('arrow_lightning', ['conductor']),
    ('arrow_lightning', ['storm_call']),
    ('arrow_lightning', ['heavens_wrath']),
    ('arrow_lightning', ['chain_lightning', 'chain_lightning', 'discharge']),
    ('arrow_lightning', ['chain_lightning', 'storm_call', 'conductor', 'discharge']),
    ('arrow_lightning', ['chain_lightning', 'conductor', 'heavens_wrath']),
    ('rune_lightning', []),
    ('rune_lightning', ['rune_of_echo']),
    ('rune_lightning', ['rune_of_echo', 'heavens_wrath']),
    ('rune_lightning', ['rune_of_echo', 'storm_call']),
    ('rune_lightning', ['tally_rune']),
    ('rune_lightning', ['insight_rune']),
    ('rune_lightning', ['conductor', 'discharge']),
]

ALTERED_V2 = [
    ('sword_wind', []),
    ('sword_wind', ['dragon_blade']),
    ('sword_wind', ['afterimage']),
    ('sword_wind', ['cleave']),
    ('sword_wind', ['tailwind']),
    ('sword_wind', ['cleave', 'cleave']),
    ('sword_wind', ['dragon_blade', 'cleave']),
    ('sword_wind', ['dragon_blade', 'iai_slash']),
    ('sword_wind', ['dragon_blade', 'iai_slash', 'cleave']),
    ('sword_wind', ['cleave', 'cleave', 'iai_slash']),
    ('sword_wind', ['dragon_blade', 'afterimage', 'tailwind']),
    ('sword_wind', ['dragon_blade', 'tailwind']),
    ('arrow_lightning', []),
    ('arrow_lightning', ['arrowstorm']),
    ('arrow_lightning', ['heavy_shot']),
    ('arrow_lightning', ['conductor']),
    ('arrow_lightning', ['storm_call']),
    ('arrow_lightning', ['heavens_wrath']),
    ('arrow_lightning', ['heavy_shot', 'arrowstorm']),
    ('arrow_lightning', ['chain_lightning', 'chain_lightning', 'discharge']),
    ('arrow_lightning', ['chain_lightning', 'storm_call', 'conductor', 'discharge']),
    ('arrow_lightning', ['conductor', 'heavens_wrath']),
    ('rune_lightning', []),
    ('rune_lightning', ['rune_of_echo']),
    ('rune_lightning', ['rune_of_echo', 'heavens_wrath']),
    ('rune_lightning', ['rune_of_echo', 'storm_call']),
    ('rune_lightning', ['discharge']),
    ('rune_lightning', ['conductor', 'discharge']),
    ('rune_lightning', ['conductor', 'heavens_wrath']),
    ('rune_lightning', ['tally_rune', 'discharge']),
    ('rune_lightning', ['rune_of_many', 'heavy_shot']),
]


def main(tag='v1', ov=None, cards=None):
    t0 = time.time()
    version = None if cards else sim.default_version(tag)
    R = Rules.draft(cards, overrides=ov, version=version)
    rows = []
    altered = ALTERED if version == 'v1' else ALTERED_V2
    for turns, n in ((3, 3000), (10, 800)):
        cfgs = [{'rules': 'draft', 'cards': cards, 'ov': ov, 'version': version, 'deck': R.decks[d] + add, 'turns': turns, 'n': n, 'seed': 1}
                for d, add in altered]
        res = sim.runs(cfgs)
        print(f'-- turns {turns}')
        for (d, add), a in zip(altered, res):
            row = {'turns': turns, 'deck': d, 'add': add, 'wave': a['wave']['mean'], 'p90': a['wave']['p90'],
                   'per_turn': [t['mean'] for t in a['per_turn']], 'turn_max': a['turn_max'], 'turn_p99': a['turn_p99'],
                   'turn_p999': a['turn_p999'], 'turn_over': a['turn_over'], 'card_max': a['card_max'],
                   'card_max_id': a['card_max_id'], 'red_ever': a['red_ever'], 'red_by_turn': a['red_by_turn'],
                   'dmg_per_play': a['dmg_per_play'], 'plays': a['plays_per_wave'], 'share_red': a['dmg_share'].get('elf_red', 0),
                   'per_turn_pct': [(t['p10'], t['p50'], t['p90']) for t in a['per_turn']],
                   'turn_pct_all': (a['turn_p10_all'], a['turn_p50_all'], a['turn_p90_all']), 'turn_under': a['turn_under'],
                   'red_plays': a['red_plays_per_wave'], 'red_wasted_share': a['red_wasted_share']}
            rows.append(row)
            print(f"{d:16s} +{'+'.join(add) or '-':45s} wave {row['wave']:6.0f} t1-3 {' '.join(f'{x:.0f}' for x in row['per_turn'][:3])}  "
                  f"turn p10/50/90 {'/'.join(f'{x:.0f}' for x in row['turn_pct_all'])} p99 {row['turn_p99']:.0f} max {row['turn_max']:.0f}  >=500 {row['turn_over']['500']*100:.1f}% >=1000 {row['turn_over']['1000']*100:.2f}%  "
                  f"card max {row['card_max']:.0f} ({row['card_max_id']})", flush=True)
    json.dump(rows, open(f'out/decks_{tag}.json', 'w'), indent=1)
    print('time', round(time.time() - t0))


if __name__ == '__main__':
    tag = sys.argv[1] if len(sys.argv) > 1 else 'v1'
    ov = json.load(open(sys.argv[2])) if len(sys.argv) > 2 and sys.argv[2] != '-' else None
    cards = sys.argv[3] if len(sys.argv) > 3 else None
    main(tag, ov, cards)
