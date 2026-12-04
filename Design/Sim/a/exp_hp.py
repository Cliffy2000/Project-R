"""Clear rate and kill turns of the final proposal against the suggested HP (finite-HP play)."""
import sys, json
sys.path.insert(0, '.')
import sim
from engine import Rules
if __name__ == '__main__':
    ov = json.load(open('ov_v2_final.json'))
    R = Rules.draft(overrides=ov)
    hps = [(int(x.split(':')[0]), int(x.split(':')[1])) for x in sys.argv[1].split(',')] if len(sys.argv) > 1 else [(130, 3), (195, 3), (230, 3), (260, 3), (580, 10), (725, 10)]
    cfgs = [(d, hp, T, {'rules': 'draft', 'ov': ov, 'deck': R.decks[d], 'turns': T, 'hp': hp, 'n': 3000 if T == 3 else 1500, 'seed': 1})
            for d in ('arrow_lightning', 'rune_lightning', 'sword_wind') for hp, T in hps]
    res = sim.runs([c[3] for c in cfgs])
    rows = []
    for (d, hp, T, _), a in zip(cfgs, res):
        rows.append({'deck': d, 'hp': hp, 'turns': T, 'clear': a['clear'], 'kill_turn': a['kill_turn_mean'], 'dist': a['kill_turn_dist']})
        print(f"{d:16s} HP {hp:4d} turns {T:2d} clear {a['clear']*100:5.1f}% kill turn {a['kill_turn_mean']:.2f} " + ', '.join(f't{k}: {v*100:.0f}%' for k, v in a['kill_turn_dist'].items() if v >= 0.005), flush=True)
    json.dump(rows, open(sys.argv[2] if len(sys.argv) > 2 else 'out/hp_v2_final.json', 'w'), indent=1)
