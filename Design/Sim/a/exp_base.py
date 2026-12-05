"""Q1, Q2, Q3, Q5: live baseline, draft starters, parity, red rule B.

python exp_base.py [tag] [overrides.json] [cards.json]
Writes out/base_<tag>.json and prints a summary.
"""
import sys, json, math, statistics, time
sys.path.insert(0, '.')
import sim
from engine import Rules

LIVE_DECKS = ['arrow-lightning', 'rune-lightning']
DRAFT_DECKS = ['arrow_lightning', 'rune_lightning', 'sword_wind']
NORMAL_HP = [100, 150, 175, 200]
BOSS_HP = [400, 500]
N3, N10 = 4000, 2000


def main(tag='v1', ov=None, cards=None, do_live=True, do_b=True):
    t0 = time.time()
    version = None if cards else sim.default_version(tag)
    live = Rules.live(); draft = Rules.draft(cards, overrides=ov, version=version)
    out = {'tag': tag, 'ov': ov}
    cfgs, keys = [], []
    def add(key, cfg):
        keys.append(key); cfgs.append(cfg)
    if do_live:
        for d in LIVE_DECKS:
            add(('live', d, 3, None), {'rules': 'live', 'deck': live.decks[d], 'turns': 3, 'n': N3})
            add(('live', d, 10, None), {'rules': 'live', 'deck': live.decks[d], 'turns': 10, 'n': N10})
            for hp in NORMAL_HP: add(('live', d, 3, hp), {'rules': 'live', 'deck': live.decks[d], 'turns': 3, 'hp': hp, 'n': N3})
            for hp in BOSS_HP: add(('live', d, 10, hp), {'rules': 'live', 'deck': live.decks[d], 'turns': 10, 'hp': hp, 'n': N10})
    for d in DRAFT_DECKS:
        base = {'rules': 'draft', 'cards': cards, 'ov': ov, 'deck': draft.decks[d], 'version': version}
        add(('draft', d, 3, None), dict(base, turns=3, n=N3))
        add(('draft', d, 10, None), dict(base, turns=10, n=N10))
        if do_b:
            ovb = json.loads(json.dumps(ov or {}))
            alt = 'default' if (ov or {}).get('rules', {}).get('red_variant') == 'B' else 'B'
            ovb.setdefault('rules', {})['red_variant'] = alt
            add(('draftB' if alt == 'B' else 'draftDefaultRed', d, 3, None), dict(base, ov=ovb, turns=3, n=N3))
            add(('draftB' if alt == 'B' else 'draftDefaultRed', d, 10, None), dict(base, ov=ovb, turns=10, n=N10))
    res = sim.runs(cfgs)
    R = dict(zip(keys, res))
    # scale factor: draft output / live output
    if do_live:
        live3 = statistics.mean(R[('live', d, 3, None)]['wave']['mean'] for d in LIVE_DECKS)
        live10 = statistics.mean(R[('live', d, 10, None)]['wave']['mean'] for d in LIVE_DECKS)
        live_t1 = statistics.mean(R[('live', d, 3, None)]['per_turn'][0]['mean'] for d in LIVE_DECKS)
    else:
        prev = json.load(open('out/base_v1.json'))
        live3, live10, live_t1 = prev['live3'], prev['live10'], prev['live_t1']
    draft3 = statistics.mean(R[('draft', d, 3, None)]['wave']['mean'] for d in DRAFT_DECKS)
    draft10 = statistics.mean(R[('draft', d, 10, None)]['wave']['mean'] for d in DRAFT_DECKS)
    draft_t1 = statistics.mean(R[('draft', d, 3, None)]['per_turn'][0]['mean'] for d in DRAFT_DECKS)
    f3, f10 = draft3 / live3, draft10 / live10
    out.update({'live3': live3, 'live10': live10, 'live_t1': live_t1, 'draft3': draft3, 'draft10': draft10,
                'draft_t1': draft_t1, 'f3': f3, 'f10': f10, 'f_t1': draft_t1 / live_t1})
    # finite-HP runs against scaled HP
    scaled = {hp: int(round(hp * f3 / 5) * 5) for hp in NORMAL_HP}
    scaled.update({hp: int(round(hp * f10 / 5) * 5) for hp in BOSS_HP})
    out['scaled_hp'] = scaled
    cfgs2, keys2 = [], []
    for d in DRAFT_DECKS:
        base = {'rules': 'draft', 'cards': cards, 'ov': ov, 'deck': draft.decks[d], 'version': version}
        for hp in NORMAL_HP:
            keys2.append(('draft', d, 3, scaled[hp])); cfgs2.append(dict(base, turns=3, hp=scaled[hp], n=N3))
        for hp in BOSS_HP:
            keys2.append(('draft', d, 10, scaled[hp])); cfgs2.append(dict(base, turns=10, hp=scaled[hp], n=N10))
    for k, v in zip(keys2, sim.runs(cfgs2)): R[k] = v
    out['runs'] = {'|'.join(str(x) for x in k): sim.strip(v) for k, v in R.items()}
    # implied HP at matched clear odds (from unlimited-HP cumulative damage)
    out['hp_at_clear'] = {}
    for k, v in R.items():
        if k[3] is None:
            out['hp_at_clear']['|'.join(str(x) for x in k)] = {str(q): sim.hp_for_clear(v, q) for q in (0.5, 0.8, 0.9, 0.95)}
    json.dump(out, open(f'out/base_{tag}.json', 'w'), indent=1)
    summary(out)
    print('time', round(time.time() - t0))
    return out


def summary(out):
    print(f"== {out['tag']}  live3 {out['live3']:.0f}  draft3 {out['draft3']:.0f}  f3 {out['f3']:.2f}   live10 {out['live10']:.0f} draft10 {out['draft10']:.0f} f10 {out['f10']:.2f}  f_t1 {out['f_t1']:.2f}")
    for k, v in out['runs'].items():
        if k.endswith('|None'):
            pt = ' '.join(f"{t['mean']:.0f}±{t['sd']:.0f}" for t in v['per_turn'][:3])
            extra = ''
            if not k.startswith('live'):
                fs = v['fervor_start']
                extra = ' fervor@start ' + ' '.join('/'.join(f"{fs[t][n]*100:.0f}" for n in ('none', 'white', 'yellow')) for t in range(min(3, len(fs))))
                extra += f" red by t1/t2/t3 {v['red_by_turn'][0]*100:.0f}/{v['red_by_turn'][1]*100:.0f}/{v['red_by_turn'][2]*100:.0f}% share_red {v['dmg_share'].get('elf_red',0)*100:.0f}%"
            print(f"{k:32s} wave {v['wave']['mean']:6.0f} (p10 {v['wave']['p10']:.0f} p90 {v['wave']['p90']:.0f})  turns {pt}{extra}")
        else:
            print(f"{k:32s} clear {v['clear']*100:5.1f}%  kill turn {v['kill_turn_mean'] or 0:.2f}  dist {v['kill_turn_dist']}")


if __name__ == '__main__':
    tag = sys.argv[1] if len(sys.argv) > 1 else 'v1'
    ov = json.load(open(sys.argv[2])) if len(sys.argv) > 2 and sys.argv[2] != '-' else None
    cards = sys.argv[3] if len(sys.argv) > 3 else None
    main(tag, ov, cards, do_live=(tag == 'v1'), do_b=(sim.default_version(tag) == 'v1'))
