"""Q6 helper for draft v2: card-number variants on the three starters plus sword_wind + Dragon Blade,
judged per turn against the user's targets.
python exp_sweep_v2.py variants.json [n3] [n10]"""
import sys, json, time
sys.path.insert(0, '.')
import sim
from engine import Rules

DECKS = [('arrow_lightning', []), ('rune_lightning', []), ('sword_wind', []), ('sword_wind', ['dragon_blade'])]


def run_variants(variants, n3=2000, n10=500):
    R = Rules.draft(version='v2')
    cfgs, keys = [], []
    for v in variants:
        for d, add in DECKS:
            for turns, n in ((3, n3), (10, n10)):
                keys.append((v['name'], d + ('+' + '+'.join(add) if add else ''), turns))
                cfgs.append({'rules': 'draft', 'version': 'v2', 'ov': v['ov'], 'deck': R.decks[d] + add, 'turns': turns, 'n': n, 'seed': 1})
    res = dict(zip(keys, sim.runs(cfgs)))
    rows = []
    for v in variants:
        print(f"== {v['name']}")
        for d, add in DECKS:
            dk = d + ('+' + '+'.join(add) if add else '')
            a = res[(v['name'], dk, 3)]; b = res[(v['name'], dk, 10)]
            row = {'name': v['name'], 'deck': dk, 't': [t['mean'] for t in a['per_turn']], 'pct': (a['turn_p10_all'], a['turn_p50_all'], a['turn_p90_all']),
                   't1p10': a['per_turn'][0]['p10'], 'under125': a['turn_under']['125'], 'max': a['turn_max'], 'p99': a['turn_p99'],
                   'boss': b['wave']['mean'] / 10, 'boss_late': sum(t['mean'] for t in b['per_turn'][3:]) / 7, 'boss_max': b['turn_max'],
                   'over500': a['turn_over']['500'], 'red_by_t3': a['red_by_turn'][2]}
            rows.append(row)
            print(f"  {dk:24s} T1-3 {' '.join(f'{x:4.0f}' for x in row['t'])}  turns p10/50/90 {'/'.join(f'{x:.0f}' for x in row['pct'])}  T1 p10 {row['t1p10']:.0f}  <125 {row['under125']*100:4.1f}%  "
                  f">=500 {row['over500']*100:4.1f}%  p99 {row['p99']:.0f} max {row['max']:.0f} | boss/turn {row['boss']:.0f} (T4-10 {row['boss_late']:.0f}, max {row['boss_max']:.0f}) | red by T3 {row['red_by_t3']*100:.0f}%", flush=True)
    return rows


if __name__ == '__main__':
    variants = json.load(open(sys.argv[1]))
    n3 = int(sys.argv[2]) if len(sys.argv) > 2 else 2000
    n10 = int(sys.argv[3]) if len(sys.argv) > 3 else 500
    if len(sys.argv) > 4:   # decks: "sword_wind:cleave;arrow_lightning:" (deck:added cards joined by +)
        DECKS[:] = [(x.split(':')[0], [c for c in x.split(':')[1].split('+') if c]) for x in sys.argv[4].split(';')]
    t0 = time.time()
    rows = run_variants(variants, n3, n10)
    json.dump(rows, open(sys.argv[1].replace('.json', '_out.json'), 'w'), indent=1)
    print('time', round(time.time() - t0))
