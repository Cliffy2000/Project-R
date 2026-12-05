"""Tables for the draft-v2 report: python make_tables_v2.py <tag>  (reads out/base_<tag>.json, cards_, decks_)."""
import json, sys, os

tag = sys.argv[1] if len(sys.argv) > 1 else 'v2'
DECKS = ('arrow_lightning', 'rune_lightning', 'sword_wind')
LV = ('none', 'white', 'yellow', 'red')

if os.path.exists(f'out/base_{tag}.json'):
    b = json.load(open(f'out/base_{tag}.json')); R = b['runs']
    print(f'### Q1 per turn, 3-turn waves ({tag}): mean (p10 / p50 / p90)\n')
    print('| deck | T1 | T2 | T3 | wave | all turns p10/p50/p90 | turns < 100 | turns >= 500 |')
    print('|---|---|---|---|---|---|---|---|')
    for d in DECKS:
        v = R[f'draft|{d}|3|None']
        t = ' | '.join(f"{x['mean']:.0f} ({x['p10']:.0f} / {x['p50']:.0f} / {x['p90']:.0f})" for x in v['per_turn'])
        print(f"| {d} | {t} | {v['wave']['mean']:.0f} | {v['turn_p10_all']:.0f} / {v['turn_p50_all']:.0f} / {v['turn_p90_all']:.0f} | {v['turn_under']['100']*100:.1f}% | {v['turn_over']['500']*100:.1f}% |")
    print('\n### Q1 boss ramp (10 turns, mean per turn)\n')
    print('| deck | ' + ' | '.join(f'T{i}' for i in range(1, 11)) + ' | mean/turn |')
    print('|---|' + '---|' * 11)
    for d in DECKS:
        v = R[f'draft|{d}|10|None']
        print(f"| {d} | " + ' | '.join(f"{x['mean']:.0f}" for x in v['per_turn']) + f" | {v['wave']['mean']/10:.0f} |")
    print('\n### Q2 fervor (3-turn waves; boss in brackets)\n')
    print('| deck | yellow by T1/T2/T3 | red by T1/T2/T3 | reds reached per wave | red plays per wave | reds wasted per wave (share) | damage dealt at red |')
    print('|---|---|---|---|---|---|---|')
    for d in DECKS:
        v = R[f'draft|{d}|3|None']; w = R[f'draft|{d}|10|None']
        yb = '/'.join(f"{x*100:.0f}" for x in v['yellow_by_turn']); rb = '/'.join(f"{x*100:.0f}" for x in v['red_by_turn'])
        print(f"| {d} | {yb}% | {rb}% | {v['red_reached_per_wave']:.2f} ({w['red_reached_per_wave']:.1f}) | {v['red_plays_per_wave']:.2f} ({w['red_plays_per_wave']:.1f}) | "
              f"{v['red_wasted_per_wave']:.2f} ({v['red_wasted_share']*100:.0f}%) [{w['red_wasted_per_wave']:.1f} ({w['red_wasted_share']*100:.0f}%)] | {v['dmg_share'].get('elf_red',0)*100:.0f}% ({w['dmg_share'].get('elf_red',0)*100:.0f}%) |")
    print('\n### Q3 cards in the starters (3-turn): plays per wave, damage per action, per play by level\n')
    for d in DECKS:
        v = R[f'draft|{d}|3|None']
        print(f'\n{d}\n')
        print('| card | plays/wave | dmg/action | none | white | yellow | red |')
        print('|---|---|---|---|---|---|---|')
        for cid, lv in v['card_level'].items():
            tot_p = sum(e['plays_per_wave'] for e in lv.values())
            tot_d = sum(e['plays_per_wave'] * (e['per_play'] or 0) for e in lv.values())
            acts = sum(e['plays_per_wave'] * (e['per_play'] or 0) / e['per_action'] for e in lv.values() if e['per_action'])
            dpa = tot_d / acts if acts else 0
            cells = ' | '.join(f"{lv[L]['per_play']:.0f} ({lv[L]['plays_per_wave']:.2f})" if L in lv else '-' for L in LV)
            print(f"| {cid} | {tot_p:.2f} | {dpa:.0f} | {cells} |")
    if 'scaled_hp' in b:
        print(f"\nscale: draft3 {b['draft3']:.0f} live3 {b['live3']:.0f} f3 {b['f3']:.2f}; draft10 {b['draft10']:.0f} live10 {b['live10']:.0f} f10 {b['f10']:.2f}; f_t1 {b['f_t1']:.2f}")

if os.path.exists(f'out/cards_{tag}.json'):
    rows = json.load(open(f'out/cards_{tag}.json'))
    boss = {(r['card'], r['deck']): r for r in rows if r['turns'] == 10}
    print('\n### Q4 single-card swaps (one copy replaces the basic)\n')
    print('| card | rarity | deck (replaces) | plays/wave | delta per wave (3-turn) | boss delta | worth/action vs basic |')
    print('|---|---|---|---|---|---|---|')
    for r in rows:
        if r['turns'] != 3 or r['card'] == r['replaces']: continue
        bb = boss.get((r['card'], r['deck']))
        idx = f"{r['index']:.2f}" if r['index'] is not None and r['plays'] * max(1, r['cost']) >= 0.3 else ('rarely played' if r['plays'] < 0.3 else '0-cost')
        bd = f"{bb['delta_wave']:+.0f} ({bb['delta_wave']/bb['base_wave']*100:+.0f}%)" if bb else '-'
        print(f"| {r['card']} | {r['rarity']} | {r['deck']} ({r['replaces']}) | {r['plays']:.2f} | {r['delta_wave']:+.0f} ({r['delta_wave']/r['base_wave']*100:+.0f}%) | {bd} | {idx} |")

if os.path.exists(f'out/decks_{tag}.json'):
    rows = json.load(open(f'out/decks_{tag}.json'))
    boss = {(r['deck'], tuple(r['add'])): r for r in rows if r['turns'] == 10}
    print('\n### Q4 altered decks (cards added)\n')
    print('| deck + added | T1 / T2 / T3 | turn p10/p50/p90 | boss per turn | turn max | turns >= 500 | biggest card |')
    print('|---|---|---|---|---|---|---|')
    for r in rows:
        if r['turns'] != 3: continue
        bb = boss[(r['deck'], tuple(r['add']))]
        mx = max(r['turn_max'], bb['turn_max'])
        cm = r if r['card_max'] >= bb['card_max'] else bb
        print(f"| {r['deck']} + {'+'.join(r['add']) or '-'} | {' / '.join(f'{x:.0f}' for x in r['per_turn'])} | {'/'.join(f'{x:.0f}' for x in r['turn_pct_all'])} | {bb['wave']/10:.0f} | {mx:.0f} | {r['turn_over']['500']*100:.1f}% | {cm['card_max']:.0f} ({cm['card_max_id']}) |")
