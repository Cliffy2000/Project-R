"""Discharge follow-up: m 5 (v2) vs m 4, swapped into rune_lightning (for a Thunderbolt) and added with Conductor."""
import sys, json
sys.path.insert(0, '.')
import sim
from engine import Rules
if __name__ == '__main__':
    v2 = json.load(open('ov_v2.json'))
    d4 = json.loads(json.dumps(v2)); d4['cards']['discharge'] = {'values': {'m': 4}, 'upgrade': {'values': {'m': 5}}}
    R = Rules.draft()
    rl = R.decks['rune_lightning']; sw = list(rl); sw[sw.index('thunderbolt')] = 'discharge'
    al = R.decks['arrow_lightning']
    decks = [('RL', rl), ('RL swap Thunderbolt->Discharge', sw), ('RL +Conductor+Discharge', rl + ['conductor', 'discharge']), ('AL', al), ('AL +CL+CL+Discharge', al + ['chain_lightning', 'chain_lightning', 'discharge'])]
    cfgs = [(n, dn, {'rules': 'draft', 'ov': ov, 'deck': dk, 'turns': 3, 'n': 3000, 'seed': 1}) for n, ov in (('m5', v2), ('m4', d4)) for dn, dk in decks]
    res = sim.runs([c[2] for c in cfgs])
    rows = []
    for (n, dn, _), a in zip(cfgs, res):
        rows.append({'m': n, 'deck': dn, 'wave': a['wave']['mean'], 'turn_max': a['turn_max'], 'turn_p999': a['turn_p999'], 'card_max': a['card_max']})
        print(f"{n} {dn:34s} wave {a['wave']['mean']:6.0f}  turn p99.9 {a['turn_p999']:.0f} max {a['turn_max']:.0f} card max {a['card_max']:.0f} ({a['card_max_id']})", flush=True)
    json.dump(rows, open('out/discharge.json', 'w'), indent=1)
