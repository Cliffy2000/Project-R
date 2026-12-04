"""Print the markdown tables used in REPORT.md from the out/ JSON files.
python make_tables.py <tag>   (reads out/base_<tag>.json, out/cards_<tag>.json, out/decks_<tag>.json)"""
import json, sys, os

tag = sys.argv[1] if len(sys.argv) > 1 else 'v1'
LV = ('none', 'white', 'yellow')


def f0(x): return f'{x:.0f}'


def base_tables(b):
    R = b['runs']
    print(f"\n### Output, unlimited HP ({tag})\n")
    print('| deck | rules | t1 | t2 | t3 | 3-turn wave (p10-p90) | 10-turn boss |')
    print('|---|---|---|---|---|---|---|')
    for k in R:
        p = k.split('|')
        if p[2] != '3' or p[3] != 'None' or p[0] in ('draftB', 'draftDefaultRed'): continue
        v = R[k]; v10 = R['|'.join([p[0], p[1], '10', 'None'])]
        t = ' | '.join(f"{x['mean']:.0f} ±{x['sd']:.0f}" for x in v['per_turn'])
        print(f"| {p[1]} | {p[0]} | {t} | {v['wave']['mean']:.0f} ({v['wave']['p10']:.0f}-{v['wave']['p90']:.0f}) | {v10['wave']['mean']:.0f} |")
    print(f"\nscale: live3 {b['live3']:.0f} draft3 {b['draft3']:.0f} f3 {b['f3']:.2f}; live10 {b['live10']:.0f} draft10 {b['draft10']:.0f} f10 {b['f10']:.2f}; scaled {b['scaled_hp']}")
    print('\n### Fervor at turn start (none/white/yellow %), red reached by turn 1/2/3, red turns, damage share at red\n')
    print('| deck | turn 1 | turn 2 | turn 3 | red by t1/t2/t3 | boss: red ever, first-red turn median | share of damage at red (3t / boss) |')
    print('|---|---|---|---|---|---|---|')
    for k in R:
        p = k.split('|')
        if p[0] not in ('draft', 'draftB', 'draftDefaultRed') or p[2] != '3' or p[3] != 'None': continue
        v = R[k]; v10 = R['|'.join([p[0], p[1], '10', 'None'])]
        fs = ' | '.join('/'.join(f"{v['fervor_start'][t][n]*100:.0f}" for n in LV) for t in range(3))
        rb = '/'.join(f"{x*100:.0f}" for x in v['red_by_turn'])
        cum = 0; med = None
        for t in range(10):
            cum += v10['red_first_turn'].get(str(t + 1), 0)
            if med is None and cum >= 0.5 * v10['red_ever']: med = t + 1
        print(f"| {p[1]}{'' if p[0] == 'draft' else ' (' + p[0] + ')'} | {fs} | {rb}% | {v10['red_ever']*100:.0f}%, t{med} | {v['dmg_share'].get('elf_red',0)*100:.0f}% / {v10['dmg_share'].get('elf_red',0)*100:.0f}% |")
    print('\n### Kills (clear rate, mean kill turn)\n')
    print('| deck | rules | HP | turns | clear | mean kill turn | kill-turn distribution |')
    print('|---|---|---|---|---|---|---|')
    for k, v in R.items():
        p = k.split('|')
        if p[3] == 'None': continue
        dist = ', '.join(f"t{t}: {x*100:.0f}%" for t, x in v['kill_turn_dist'].items() if x >= 0.005)
        print(f"| {p[1]} | {p[0]} | {p[3]} | {p[2]} | {v['clear']*100:.1f}% | {v['kill_turn_mean'] or 0:.2f} | {dist} |")
    alt = 'draftB' if any(k.startswith('draftB') for k in R) else ('draftDefaultRed' if any(k.startswith('draftDefaultRed') for k in R) else None)
    if alt:
        print(f'\n### Red rule: this version vs {alt}\n')
        print('| deck | 3-turn this | 3-turn alt | this/alt | boss this | boss alt | this/alt | red share this / alt |')
        print('|---|---|---|---|---|---|---|---|')
        for d in ('arrow_lightning', 'rune_lightning', 'sword_wind'):
            a3 = R[f'draft|{d}|3|None']; b3 = R[f'{alt}|{d}|3|None']; a10 = R[f'draft|{d}|10|None']; b10 = R[f'{alt}|{d}|10|None']
            print(f"| {d} | {a3['wave']['mean']:.0f} | {b3['wave']['mean']:.0f} | {a3['wave']['mean']/b3['wave']['mean']:.2f} | {a10['wave']['mean']:.0f} | {b10['wave']['mean']:.0f} | {a10['wave']['mean']/b10['wave']['mean']:.2f} | {a3['dmg_share'].get('elf_red',0)*100:.0f}% / {b3['dmg_share'].get('elf_red',0)*100:.0f}% |")


def card_tables(rows):
    print('\n### Card values (one copy swapped for the basic; 3-turn waves; boss delta in brackets)\n')
    print('| card | rarity | cost | deck (replaces) | plays/wave | delta per wave | delta per play | worth/action vs basic | boss delta |')
    print('|---|---|---|---|---|---|---|---|---|')
    boss = {(r['card'], r['deck']): r for r in rows if r['turns'] == 10}
    for r in rows:
        if r['turns'] != 3 or r['card'] == r['replaces']: continue
        bb = boss.get((r['card'], r['deck']))
        idx = f"{r['index']:.2f}" if r['index'] is not None and r['plays'] * max(1, r['cost']) >= 0.3 else ('rarely played' if r['plays'] < 0.3 else 'n/a (0 cost)')
        dp = f"{r['delta_per_play']:+.0f}" if r['delta_per_play'] is not None and r['plays'] >= 0.3 else '-'
        print(f"| {r['card']} | {r['rarity']} | {r['cost']} | {r['deck']} ({r['replaces']}) | {r['plays']:.2f} | {r['delta_wave']:+.0f} ({r['delta_wave']/r['base_wave']*100:+.0f}%) | {dp} | {idx} | {bb['delta_wave']:+.0f} |" if bb else '')


def deck_tables(rows):
    print('\n### Altered decks (cards added)\n')
    print('| deck | added | 3-turn wave | boss | turn p99 | turn p99.9 | turn max | turns >= 1000 | >= 2000 | biggest card |')
    print('|---|---|---|---|---|---|---|---|---|---|')
    boss = {(r['deck'], tuple(r['add'])): r for r in rows if r['turns'] == 10}
    for r in rows:
        if r['turns'] != 3: continue
        b = boss[(r['deck'], tuple(r['add']))]
        mx = max(r['turn_max'], b['turn_max'])
        print(f"| {r['deck']} | {'+'.join(r['add']) or '-'} | {r['wave']:.0f} | {b['wave']:.0f} | {r['turn_p99']:.0f} | {r['turn_p999']:.0f} | {mx:.0f} | {r['turn_over']['1000']*100:.1f}% | {r['turn_over']['2000']*100:.2f}% | {max(r['card_max'], b['card_max']):.0f} ({r['card_max_id'] if r['card_max'] >= b['card_max'] else b['card_max_id']}) |")


if os.path.exists(f'out/base_{tag}.json'): base_tables(json.load(open(f'out/base_{tag}.json')))
if os.path.exists(f'out/cards_{tag}.json'): card_tables(json.load(open(f'out/cards_{tag}.json')))
if os.path.exists(f'out/decks_{tag}.json'): deck_tables(json.load(open(f'out/decks_{tag}.json')))
