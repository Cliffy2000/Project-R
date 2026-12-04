"""Tune the planner's few weights (fervor carry, phantom value) for the best mean damage."""
import sys, json, itertools, time
sys.path.insert(0, '.')
import sim
from engine import Rules

if __name__ == '__main__':
    t0 = time.time()
    d = Rules.draft()
    decks = [('draft', k, d.decks[k]) for k in ('arrow_lightning', 'rune_lightning', 'sword_wind')]
    grid = []
    for fs, hz, ph in itertools.product([0, 0.5, 1, 2, 3], [1, 2], [0.7, 0.85, 1.0]):
        grid.append({'fv_scale': fs, 'horizon': hz, 'phantom_frac': ph})
    out = {}
    for turns in (3, 10):
        cfgs = []
        for g in grid:
            for rules, name, deck in decks:
                cfgs.append({'rules': rules, 'deck': deck, 'turns': turns, 'n': 600 if turns == 3 else 200, 'seed': 1, 'player': g})
        res = sim.runs(cfgs)
        i = 0
        for g in grid:
            row = []
            for rules, name, deck in decks:
                row.append(res[i]['wave']['mean']); i += 1
            key = json.dumps(g)
            out.setdefault(str(turns), {})[key] = row
            print(turns, g, [round(x) for x in row], flush=True)
    json.dump(out, open('out/tune.json', 'w'), indent=1)
    print('time', time.time() - t0)
