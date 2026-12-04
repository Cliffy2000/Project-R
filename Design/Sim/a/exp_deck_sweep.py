"""Run one or more decks over a list of variants (faster than exp_sweep when only one deck changes).
python exp_deck_sweep.py variants.json deck1,deck2 [n3] [n10]"""
import sys, json, time
sys.path.insert(0, '.')
import sim
from engine import Rules

if __name__ == '__main__':
    variants = json.load(open(sys.argv[1])); decks = sys.argv[2].split(',')
    n3 = int(sys.argv[3]) if len(sys.argv) > 3 else 1000; n10 = int(sys.argv[4]) if len(sys.argv) > 4 else 250
    R = Rules.draft()
    cfgs, keys = [], []
    for v in variants:
        for d in decks:
            for turns, n in ((3, n3), (10, n10)):
                if n <= 0: continue
                keys.append((v['name'], d, turns))
                cfgs.append({'rules': 'draft', 'ov': v['ov'], 'deck': R.decks[d] + v.get('add', []), 'turns': turns, 'n': n, 'seed': 1})
    res = dict(zip(keys, sim.runs(cfgs)))
    rows = []
    for v in variants:
        for d in decks:
            r3 = res.get((v['name'], d, 3)); r10 = res.get((v['name'], d, 10))
            row = {'name': v['name'], 'deck': d, 'w3': r3['wave']['mean'] if r3 else None, 'w10': r10['wave']['mean'] if r10 else None,
                   'red_by_turn3': r3['red_by_turn'] if r3 else None, 'red10': r10['red_ever'] if r10 else None,
                   'share_red3': r3['dmg_share'].get('elf_red', 0) if r3 else None, 't3': [t['mean'] for t in r3['per_turn']] if r3 else None}
            rows.append(row)
            print(f"{v['name']:44s} {d:16s} 3t {row['w3'] or 0:6.0f} ({' '.join(f'{x:.0f}' for x in row['t3'] or [])}) red by t1/2/3 {' '.join(f'{x*100:.0f}' for x in row['red_by_turn3'] or [])}  share_red {(row['share_red3'] or 0)*100:.0f}% | 10t {row['w10'] or 0:6.0f}", flush=True)
    json.dump(rows, open(sys.argv[1].replace('.json', '_out.json'), 'w'), indent=1)
