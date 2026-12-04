"""Write an overrides file out as full draft data files (Design/Sim/a/proposed/cards.json and
keywords.json), so the proposal can be read, diffed, and rerun straight from JSON:
    python exp_base.py v2json - proposed/cards.json   (with keywords from proposed/keywords.json via sim config)
python write_proposed.py overrides.json
"""
import json, sys, os, copy
sys.path.insert(0, '.')
from engine import DRAFT_DIR

WORDS = {0: 'No', 1: 'One', 2: 'Two', 3: 'Three'}


def main(ov_path):
    ov = json.load(open(ov_path))
    cards = json.load(open(os.path.join(DRAFT_DIR, 'cards.json'), encoding='utf-8'))
    kw = json.load(open(os.path.join(DRAFT_DIR, 'keywords.json'), encoding='utf-8'))
    for c in cards['cards']:
        ch = ov.get('cards', {}).get(c.get('id'))
        if not ch: continue
        if 'values' in ch: c['values'].update(ch['values'])
        for k, v in ch.items():
            if k != 'values': c[k] = v
    r = ov.get('rules', {})
    for k in kw['damage']:
        if k['id'] in r.get('kw_fervor', {}): k['fervor'] = r['kw_fervor'][k['id']]
    fv = kw['fervor']
    if 'points' in r:
        fv['pointsToNext'] = {'none': r['points'][0], 'white': r['points'][1], 'yellow': r['points'][2]}
    hits = r.get('red_bonus_hits', 2); frac = r.get('red_bonus_frac', 0.75); last = r.get('red_last_crit', True)
    word = WORDS.get(hits, str(hits))
    red = (f"{word} extra hit{'s' if hits != 1 else ''} {'are' if hits != 1 else 'is'} added in front of the card's hits, "
           f"{'each ' if hits != 1 else ''}dealing {int(frac * 100)}% of the card's first hit (they can crit, like any hit)")
    red += ", and the card's last hit always crits." if last else "."
    fv['bonuses']['red'] = red
    if 'white_mult' in r: fv['bonuses']['white'] = f"Every hit of the card deals {round((r['white_mult'] - 1) * 100)}% more."
    if 'yellow_crit' in r: fv['bonuses']['yellow'] = f"Every hit has a {round(r['yellow_crit'] * 100)}% chance to crit."
    if r.get('red_variant') == 'B':
        fv['redRule'] = 'B'
        fv['turnEnd'] += ' (Variant B adopted: red is spent by the first elf attack card played at red.)'
    kw['_about'] = 'PROPOSED by simulation a (Design/Sim/a/REPORT.md). ' + kw['_about']
    cards['_about'] = 'PROPOSED by simulation a (Design/Sim/a/REPORT.md). ' + cards['_about']
    os.makedirs('proposed', exist_ok=True)
    json.dump(cards, open('proposed/cards.json', 'w', encoding='utf-8'), indent=1, ensure_ascii=False)
    json.dump(kw, open('proposed/keywords.json', 'w', encoding='utf-8'), indent=1, ensure_ascii=False)
    print('wrote proposed/cards.json and proposed/keywords.json')


if __name__ == '__main__':
    main(sys.argv[1])
