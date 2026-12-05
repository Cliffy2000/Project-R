"""Q4: marginal value of each draft card.

Swap one copy of a basic card in a starter for the card under test (same deck position, so
the shuffles match: common random numbers) and compare damage per wave with the unchanged deck.
  elf arrow / rune cards -> arrow_lightning and rune_lightning, replacing a Longshot
  elf sword cards        -> sword_wind, replacing a Slash
  lightning cards        -> arrow_lightning and rune_lightning, replacing a Thunderbolt
  wind cards             -> sword_wind, replacing Cutting Wind
Worth per action  E = v_B + delta / (plays of X per wave * cost of X)
  where v_B is the basic card's own damage per action in the unchanged deck. E = v_B means
  "as good as the basic"; index = E / v_B.

python exp_cards.py [tag] [overrides.json] [cards.json]
"""
import sys, json, time
sys.path.insert(0, '.')
import sim
from engine import Rules

ARROW = ['longshot', 'twin_shot', 'steady_aim', 'piercing_arrow', 'volley', 'heavy_shot', 'arrowstorm']
SWORD = ['slash', 'jab', 'pursuit', 'blade_dance', 'cross_slash', 'cleave', 'iai_slash', 'afterimage', 'dragon_blade']
RUNE = ['gather_rune', 'insight_rune', 'rune_of_many', 'tally_rune', 'rune_of_echo']
LIGHT = ['spark', 'chain_lightning', 'static_charge', 'thunderbolt', 'discharge', 'storm_call', 'conductor', 'heavens_wrath']
WIND = ['updraft', 'gale', 'cutting_wind', 'tailwind']

PLAN = ([(c, 'arrow_lightning', 'longshot') for c in ARROW + RUNE] +
        [(c, 'rune_lightning', 'longshot') for c in ARROW + RUNE] +
        [(c, 'sword_wind', 'slash') for c in SWORD] +
        [(c, 'arrow_lightning', 'thunderbolt') for c in LIGHT] +
        [(c, 'rune_lightning', 'thunderbolt') for c in LIGHT] +
        [(c, 'sword_wind', 'cutting_wind') for c in WIND])


def swap(deck, out_id, in_id):
    d = list(deck)
    i = d.index(out_id)
    d[i] = in_id
    return d


def main(tag='v1', ov=None, cards=None, turns_list=(3, 10)):
    t0 = time.time()
    version = None if cards else sim.default_version(tag)
    R = Rules.draft(cards, overrides=ov, version=version)
    rows = []
    for turns in turns_list:
        n = 3000 if turns == 3 else 600
        cfgs = []
        for x, deck, basic in PLAN:
            cfgs.append({'rules': 'draft', 'cards': cards, 'ov': ov, 'version': version, 'deck': swap(R.decks[deck], basic, x),
                         'turns': turns, 'n': n, 'seed': 1})
        res = sim.runs(cfgs)
        base = {}
        for (x, deck, basic), a in zip(PLAN, res):
            if x == basic: base[(deck, basic)] = a
        for (x, deck, basic), a in zip(PLAN, res):
            b = base[(deck, basic)]
            delta = a['wave']['mean'] - b['wave']['mean']
            vb = b['dmg_per_play'][basic] / max(1, R.cards[basic].cost)
            # plays of the added copy: the card's plays shared over its copies in the deck
            k = R.decks[deck].count(x)
            nx = a['plays_per_wave'].get(x, 0) / (k if x == basic else k + 1)
            cx = R.cards[x].cost
            E = vb + delta / (nx * cx) if cx > 0 and nx > 0.01 else None
            rows.append({'turns': turns, 'card': x, 'rarity': R.cards[x].rarity, 'cost': cx, 'deck': deck, 'replaces': basic,
                         'delta_wave': delta, 'plays': nx, 'delta_per_play': delta / nx if nx > 0.01 else None,
                         'v_basic': vb, 'E': E, 'index': (E / vb) if E is not None else None,
                         'wave': a['wave']['mean'], 'base_wave': b['wave']['mean']})
        print(f'-- turns {turns}')
        for r in rows:
            if r['turns'] != turns: continue
            print(f"{r['card']:16s} {r['rarity']:9s} c{r['cost']} {r['deck']:16s} for {r['replaces']:12s} dWave {r['delta_wave']:+7.1f}  plays {r['plays']:.2f}  "
                  f"dPlay {r['delta_per_play'] if r['delta_per_play'] is not None else float('nan'):+7.1f}  E {r['E'] if r['E'] is not None else float('nan'):6.1f}  idx {r['index'] if r['index'] is not None else float('nan'):.2f}", flush=True)
    json.dump(rows, open(f'out/cards_{tag}.json', 'w'), indent=1)
    print('time', round(time.time() - t0))


if __name__ == '__main__':
    tag = sys.argv[1] if len(sys.argv) > 1 else 'v1'
    ov = json.load(open(sys.argv[2])) if len(sys.argv) > 2 and sys.argv[2] != '-' else None
    cards = sys.argv[3] if len(sys.argv) > 3 else None
    main(tag, ov, cards)
