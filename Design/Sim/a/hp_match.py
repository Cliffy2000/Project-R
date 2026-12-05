"""Enemy HP for the draft that gives the same mean kill turn as the live starters on live HP
(kill turn read off unlimited-HP runs: the first turn whose running total reaches the HP).
python hp_match.py overrides.json"""
import sys, json, statistics
sys.path.insert(0, '.')
import sim
from engine import Rules

def kill_turn(res, hp, T):
    ks = []
    for r in res:
        c = 0; k = T + 1
        for t, x in enumerate(r['turn_dmg']):
            c += x
            if c >= hp: k = t + 1; break
        ks.append(k)
    return statistics.mean(ks)

if __name__ == '__main__':
    ov = json.load(open(sys.argv[1])) if len(sys.argv) > 1 and sys.argv[1] != '-' else None
    ver = sys.argv[2] if len(sys.argv) > 2 else 'v2'
    out_path = sys.argv[3] if len(sys.argv) > 3 else f'out/hp_match_{ver}.json'
    L = Rules.live(); D = Rules.draft(overrides=ov, version=ver)
    cfgs = []
    for d in ('arrow-lightning', 'rune-lightning'):
        for T in (3, 10): cfgs.append(('live', d, T, {'rules': 'live', 'deck': L.decks[d], 'turns': T}))
    for d in ('arrow_lightning', 'rune_lightning', 'sword_wind'):
        for T in (3, 10): cfgs.append(('draft', d, T, {'rules': 'draft', 'ov': ov, 'version': ver, 'deck': D.decks[d], 'turns': T}))
    raw = {}
    for kind, d, T, c in cfgs:
        c['n'] = 3000 if T == 3 else 1000
        raw[(kind, d, T)] = sim.run(c, raw=True)
    out = {}
    for hp, T in ((100, 3), (150, 3), (175, 3), (200, 3), (400, 10), (500, 10)):
        live = statistics.mean(kill_turn(raw[('live', d, T)], hp, T) for d in ('arrow-lightning', 'rune-lightning'))
        best = None
        for h in range(hp, int(hp * 2.5), 5):
            dk = statistics.mean(kill_turn(raw[('draft', d, T)], h, T) for d in ('arrow_lightning', 'rune_lightning', 'sword_wind'))
            if best is None or abs(dk - live) < best[1]: best = (h, abs(dk - live), dk)
        per = {d: round(kill_turn(raw[('draft', d, T)], best[0], T), 2) for d in ('arrow_lightning', 'rune_lightning', 'sword_wind')}
        out[hp] = {'live_kill_turn': live, 'matched_hp': best[0], 'draft_kill_turn': best[2], 'per_deck': per}
        print(hp, T, 'live mean kill turn %.2f' % live, '-> draft HP', best[0], 'x%.2f' % (best[0] / hp), 'draft kill turn %.2f' % best[2], per, flush=True)
    json.dump(out, open(out_path, 'w'), indent=1)
