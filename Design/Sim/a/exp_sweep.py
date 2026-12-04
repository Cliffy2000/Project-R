"""Q8 helper: try rule / card variants on the three draft starters, 3-turn wave and 10-turn boss.

Each variant is an overrides dict: {'rules': {attr: value}, 'cards': {id: {values: {...}, cost: n}}}.
Rule attrs: points [6,6,8], white_mult, yellow_crit, crit_mult, red_bonus_hits, red_bonus_frac,
red_last_crit, red_variant ('default' or 'B'); keyword fervor via rules 'kw_fervor': {'sword': 2}.
python exp_sweep.py variants.json [n3] [n10]
"""
import sys, json, time, statistics
sys.path.insert(0, '.')
import sim
from engine import Rules

DECKS = ['arrow_lightning', 'rune_lightning', 'sword_wind']


def run_variants(variants, n3=2000, n10=600, live3=None, live10=None):
    R = Rules.draft()
    cfgs, keys = [], []
    for name, ov in variants:
        for d in DECKS:
            for turns, n in ((3, n3), (10, n10)):
                keys.append((name, d, turns))
                cfgs.append({'rules': 'draft', 'ov': ov, 'deck': R.decks[d], 'turns': turns, 'n': n, 'seed': 1})
    res = dict(zip(keys, sim.runs(cfgs)))
    rows = []
    for name, ov in variants:
        row = {'name': name, 'ov': ov}
        for turns in (3, 10):
            ms = [res[(name, d, turns)]['wave']['mean'] for d in DECKS]
            mean = statistics.mean(ms)
            row[f'w{turns}'] = ms
            row[f'spread{turns}'] = (max(ms) - min(ms)) / mean
            row[f'red{turns}'] = [res[(name, d, turns)]['red_ever'] for d in DECKS]
            row[f'share_red{turns}'] = [res[(name, d, turns)]['dmg_share'].get('elf_red', 0) for d in DECKS]
            row[f't{turns}'] = [[t['mean'] for t in res[(name, d, turns)]['per_turn']] for d in DECKS]
        rows.append(row)
        print(f"{name:34s} 3t {' '.join(f'{x:5.0f}' for x in row['w3'])} spread {row['spread3']*100:4.0f}%  | 10t {' '.join(f'{x:5.0f}' for x in row['w10'])} spread {row['spread10']*100:4.0f}%"
              f"  | red3 {' '.join(f'{x*100:3.0f}' for x in row['red3'])}", flush=True)
    return rows


if __name__ == '__main__':
    variants = json.load(open(sys.argv[1]))
    n3 = int(sys.argv[2]) if len(sys.argv) > 2 else 2000
    n10 = int(sys.argv[3]) if len(sys.argv) > 3 else 600
    t0 = time.time()
    rows = run_variants([(v['name'], v['ov']) for v in variants], n3, n10)
    out = sys.argv[1].replace('.json', '_out.json')
    json.dump(rows, open(out, 'w'), indent=1)
    print('time', round(time.time() - t0))
