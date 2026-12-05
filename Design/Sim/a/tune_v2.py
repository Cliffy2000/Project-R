"""Tune the planner's carry weights on draft v2 (progress carries): fervor-level scale and red_value."""
import sys, json, itertools, time
sys.path.insert(0, '.')
import sim
from engine import Rules
if __name__ == '__main__':
    R = Rules.draft(version='v2')
    decks = ['arrow_lightning', 'rune_lightning', 'sword_wind']
    grid = [{'fv_scale': fs, 'red_value': rv} for fs, rv in itertools.product([1, 2, 3], [0, 40, 80, 120])]
    out = {}
    for turns, n in ((3, 800), (10, 250)):
        cfgs = [{'rules': 'draft', 'version': 'v2', 'deck': R.decks[d], 'turns': turns, 'n': n, 'seed': 1, 'player': g} for g in grid for d in decks]
        res = sim.runs(cfgs)
        for i, g in enumerate(grid):
            row = [res[i * 3 + j]['wave']['mean'] for j in range(3)]
            out.setdefault(str(turns), {})[json.dumps(g)] = row
            print(turns, g, [round(x) for x in row], round(sum(row)), flush=True)
    json.dump(out, open('out/tune_v2.json', 'w'), indent=1)
