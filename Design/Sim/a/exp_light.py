"""Lightning follow-up pass on top of v2: starters + lightning-heavy and spike decks."""
import sys, json
sys.path.insert(0, '.')
import sim
from engine import Rules
if __name__ == '__main__':
    v2 = json.load(open('ov_v2.json'))
    lp = json.loads(json.dumps(v2))
    lp['cards'].update({'discharge': {'values': {'m': 4}, 'upgrade': {'values': {'m': 5}}},
                        'conductor': {'cost': 0},
                        'heavens_wrath': {'values': {'d': 80, 'm': 4}, 'upgrade': {'values': {'d': 100}}},
                        'storm_call': {'values': {'d': 18}, 'upgrade': {'values': {'d': 24}}},
                        'thunderbolt': {'values': {'d': 28}, 'upgrade': {'values': {'d': 36}}}})
    json.dump(lp, open('ov_v2_light.json', 'w'), indent=1)
    R = Rules.draft()
    decks = [('arrow_lightning', []), ('rune_lightning', []), ('sword_wind', []),
             ('arrow_lightning', ['conductor']), ('arrow_lightning', ['storm_call']), ('arrow_lightning', ['heavens_wrath']),
             ('arrow_lightning', ['chain_lightning', 'chain_lightning', 'discharge']),
             ('arrow_lightning', ['chain_lightning', 'storm_call', 'conductor', 'discharge']),
             ('rune_lightning', ['rune_of_echo', 'heavens_wrath']), ('rune_lightning', ['conductor', 'discharge'])]
    cfgs = []
    for name, ov in (('v2', v2), ('v2+light', lp)):
        for d, add in decks:
            cfgs.append((name, d, add, {'rules': 'draft', 'ov': ov, 'deck': R.decks[d] + add, 'turns': 3, 'n': 3000, 'seed': 1}))
    res = sim.runs([c[3] for c in cfgs])
    rows = []
    for (name, d, add, _), a in zip(cfgs, res):
        rows.append({'v': name, 'deck': d, 'add': add, 'wave': a['wave']['mean'], 'turn_max': a['turn_max'], 'turn_p999': a['turn_p999'], 'card_max': a['card_max'], 'card_max_id': a['card_max_id']})
        print(f"{name:9s} {d:16s} +{'+'.join(add) or '-':45s} wave {a['wave']['mean']:6.0f}  turn p99.9 {a['turn_p999']:.0f} max {a['turn_max']:.0f}  card max {a['card_max']:.0f} ({a['card_max_id']})", flush=True)
    json.dump(rows, open('out/light.json', 'w'), indent=1)
