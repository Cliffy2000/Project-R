"""Q6: one card played alone at each fervor level, expected damage per action.

Fresh turn (Combo 0, no chain), gauge at the given level with 0 progress, nothing else in play.
Columns: alone; after Updraft/Gale (+1 hit on it); under Tailwind (+1 hit); the fervor points
it adds (a hint of how fast it climbs). Rules: the draft (default red).
"""
import sys, math, json
sys.path.insert(0, '.')
from engine import Rules, State, LEVEL_NAMES, NONE, WHITE, YELLOW, RED, Buff, BuffDef


def ev_play(rules, cid, level, extra_hits=0, combo=0):
    S = State(rules, [cid], math.inf, 3, seed=1, track=False)
    S.ev = True
    S.hand = list(S.deck); S.draw_pile = []; S.discard = []
    S.fervor = level; S.prog = 0; S.actions = 9; S.combo = combo
    if extra_hits:
        bd = BuffDef({'changes': 'hits', 'amount': extra_hits, 'appliesTo': 'elf', 'lasts': 'nextCard', 'uses': 1}, {})
        b = Buff.__new__(Buff); b.d = bd; b.uses = 1; b.first_play = 0; b.turn = 1; b.used_on_play = 0; b.src = 'x'
        S.buffs.append(b)
    c = S.hand[0]
    cost = c.d.cost
    s0 = S.score
    # fervor points added: measure on a copy started at none so a level never caps it
    S.play(c)
    return (S.score - s0), cost


def fervor_points(rules, cid):
    d = rules.card(cid)
    pts = 0
    for s in d.steps:
        if s[0] == 'attack' and s[3]:
            S = State(rules, [cid], math.inf, 3, seed=1, track=False)
            S.chain_cur = 0
            pts += int(s[1](S, cid)) * rules.keywords[s[3]]['fervor']
    return pts


def table(rules, cards):
    rows = []
    for cid in cards:
        row = {'card': cid, 'cost': rules.card(cid).cost, 'fervor_pts': fervor_points(rules, cid)}
        for L in range(4):
            dmg, cost = ev_play(rules, cid, L)
            row[LEVEL_NAMES[L]] = dmg / max(1, cost)
            dmg1, _ = ev_play(rules, cid, L, 1)
            row[LEVEL_NAMES[L] + '+1hit'] = dmg1 / max(1, cost)
        rows.append(row)
    return rows


if __name__ == '__main__':
    r = Rules.draft(sys.argv[1] if len(sys.argv) > 1 and sys.argv[1] != '-' else None)
    if len(sys.argv) > 2 and sys.argv[2] != '-':
        r.apply(json.load(open(sys.argv[2])))
    cards = ['longshot', 'twin_shot', 'piercing_arrow', 'volley', 'heavy_shot', 'arrowstorm',
             'slash', 'jab', 'pursuit', 'cross_slash', 'blade_dance', 'cleave', 'afterimage', 'dragon_blade']
    rows = table(r, cards)
    hdr = ['card', 'cost', 'fervor_pts'] + [f'{n}' for n in LEVEL_NAMES] + [f'{n}+1hit' for n in LEVEL_NAMES]
    print(' '.join(f'{h:>12s}' for h in hdr))
    for row in rows:
        print(' '.join(f'{row[h]:>12.0f}' if isinstance(row[h], float) else f'{str(row[h]):>12s}' for h in hdr))
    json.dump(rows, open(sys.argv[3] if len(sys.argv) > 3 else 'out/static_table.json', 'w'), indent=1)
