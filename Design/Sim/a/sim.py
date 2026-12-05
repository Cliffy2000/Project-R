"""Batch runner: many seeded waves per configuration, in parallel, aggregated.

A config is a dict:
  rules:     'live' or 'draft'
  cards:     path to a draft cards.json (optional; default Design/Draft/cards.json)
  keywords:  path to a draft keywords.json (optional)
  ov:        overrides {'rules': {...}, 'cards': {id: {...}}} (optional)
  version:   draft version to read from Design/Draft/history ('v1', 'v2'); omitted: the current files
  deck:      list of card ids (an id ending in + is the upgraded card)
  hp:        enemy HP (None = unlimited, to measure output)
  turns:     turns in the wave
  n:         waves;  seed: first seed
  player:    Player keyword arguments (optional)
"""
import math, os, sys, json, statistics
from multiprocessing import Pool

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from engine import Rules, LEVEL_NAMES
from player import Player, run_wave

_RULES = {}


def get_rules(cfg):
    key = json.dumps([cfg.get('rules'), cfg.get('cards'), cfg.get('keywords'), cfg.get('ov'), cfg.get('version')], sort_keys=True)
    if key not in _RULES:
        if cfg.get('rules') == 'live':
            r = Rules.live()
            if cfg.get('ov'): r.apply(cfg['ov'])
        else:
            r = Rules.draft(cfg.get('cards'), cfg.get('keywords'), overrides=cfg.get('ov'), version=cfg.get('version'))
        _RULES[key] = r
    return _RULES[key]


def _chunk(args):
    cfg, seeds = args
    r = get_rules(cfg)
    hp = cfg.get('hp') or math.inf
    out = []
    for s in seeds:
        p = Player(**cfg.get('player', {}))
        st = run_wave(r, cfg['deck'], hp, cfg['turns'], s, p)
        out.append(st)
    return out


_POOL = None


def pool():
    global _POOL
    if _POOL is None:
        _POOL = Pool(min(30, os.cpu_count() or 4))
    return _POOL


def run(cfg, raw=False):
    n = cfg.get('n', 2000); seed = cfg.get('seed', 1)
    seeds = list(range(seed, seed + n))
    k = 60
    chunks = [(cfg, seeds[i::k]) for i in range(k) if seeds[i::k]]
    res = []
    for part in pool().map(_chunk, chunks):
        res.extend(part)
    return res if raw else aggregate(res, cfg)


def runs(cfgs):
    """Several configs at once (better parallel use)."""
    k = 30
    jobs = []
    for ci, cfg in enumerate(cfgs):
        n = cfg.get('n', 2000); seed = cfg.get('seed', 1)
        seeds = list(range(seed, seed + n))
        for i in range(k):
            if seeds[i::k]: jobs.append((ci, (cfg, seeds[i::k])))
    results = pool().map(_chunk, [j[1] for j in jobs])
    per = [[] for _ in cfgs]
    for (ci, _), part in zip(jobs, results):
        per[ci].extend(part)
    return [aggregate(p, c) for p, c in zip(per, cfgs)]


def pct(xs, q):
    if not xs: return 0.0
    xs = sorted(xs)
    i = min(len(xs) - 1, max(0, int(round(q * (len(xs) - 1)))))
    return xs[i]


def aggregate(res, cfg):
    T = cfg['turns']
    n = len(res)
    a = {'n': n, 'turns': T, 'hp': cfg.get('hp')}
    # per-turn damage (only turns that were played)
    per_turn = []
    for t in range(T):
        xs = [r['turn_dmg'][t] for r in res if len(r['turn_dmg']) > t]
        per_turn.append({'mean': statistics.mean(xs) if xs else 0, 'sd': statistics.pstdev(xs) if len(xs) > 1 else 0,
                         'p10': pct(xs, .1), 'p50': pct(xs, .5), 'p90': pct(xs, .9), 'n': len(xs)})
    a['per_turn'] = per_turn
    tot = [sum(r['turn_dmg']) for r in res]
    a['wave'] = {'mean': statistics.mean(tot), 'sd': statistics.pstdev(tot), 'p10': pct(tot, .1),
                 'p50': pct(tot, .5), 'p90': pct(tot, .9)}
    # cumulative damage after each turn (for HP scaling)
    cum = []
    for t in range(T):
        cum.append(sorted(sum(r['turn_dmg'][:t + 1]) for r in res))
    a['cum_mean'] = [statistics.mean(c) for c in cum]
    a['_cum'] = cum
    # fervor at each turn start
    fs = []
    for t in range(T):
        xs = [r['fervor_start'][t] for r in res if len(r['fervor_start']) > t]
        fs.append({LEVEL_NAMES[l]: (sum(1 for x in xs if x == l) / len(xs) if xs else 0) for l in range(4)})
    a['fervor_start'] = fs
    rf = [r['red_first'] for r in res]
    a['red_by_turn'] = [sum(1 for x in rf if x is not None and x <= t + 1) / n for t in range(T)]
    a['red_first_turn'] = {str(t + 1): sum(1 for x in rf if x == t + 1) / n for t in range(T)}
    a['red_ever'] = sum(1 for x in rf if x is not None) / n
    a['red_turn_share'] = statistics.mean(r['red_turns'] / max(1, len(r['turn_dmg'])) for r in res)
    yf = [r.get('yellow_first') for r in res]
    a['yellow_by_turn'] = [sum(1 for x in yf if x is not None and x <= t + 1) / n for t in range(T)]
    a['red_reached_per_wave'] = statistics.mean(r.get('red_reached', 0) for r in res)
    a['red_plays_per_wave'] = statistics.mean(r.get('red_plays', 0) for r in res)
    a['red_wasted_per_wave'] = statistics.mean(r.get('red_wasted', 0) for r in res)
    rr = sum(r.get('red_reached', 0) for r in res)
    a['red_wasted_share'] = sum(r.get('red_wasted', 0) for r in res) / rr if rr else 0.0
    turns_all_ = [x for r in res for x in r['turn_dmg']]
    a['turn_p10_all'] = pct(turns_all_, .1); a['turn_p50_all'] = pct(turns_all_, .5); a['turn_p90_all'] = pct(turns_all_, .9)
    a['turn_under'] = {str(t): sum(1 for x in turns_all_ if x < t) / len(turns_all_) for t in (100, 125, 150)}
    # kills
    a['clear'] = sum(1 for r in res if r['won']) / n
    kt = [r['kill_turn'] for r in res if r['won']]
    a['kill_turn_mean'] = statistics.mean(kt) if kt else None
    a['kill_turn_dist'] = {str(t + 1): sum(1 for x in kt if x == t + 1) / n for t in range(T)}
    # per card
    plays, dmg = {}, {}
    for r in res:
        for k, v in r['plays'].items(): plays[k] = plays.get(k, 0) + v
        for k, v in r['card_dmg'].items(): dmg[k] = dmg.get(k, 0) + v
    a['plays_per_wave'] = {k: v / n for k, v in sorted(plays.items())}
    a['dmg_per_play'] = {k: dmg[k] / plays[k] for k in sorted(plays)}
    cl = {}
    for r in res:
        for (cid, L), (pn, dm, ac) in r['lvl'].items():
            e = cl.setdefault(cid, [[0, 0.0, 0] for _ in range(4)])
            e[L][0] += pn; e[L][1] += dm; e[L][2] += ac
    a['card_level'] = {cid: {LEVEL_NAMES[L]: {'plays_per_wave': e[L][0] / n,
                                              'per_play': e[L][1] / e[L][0] if e[L][0] else None,
                                              'per_action': e[L][1] / e[L][2] if e[L][2] else None}
                             for L in range(4) if e[L][0]} for cid, e in sorted(cl.items())}
    acts = sum(r['actions_used'] for r in res)
    lv = [sum(r['level_dmg'][l] for r in res) for l in range(4)]
    md = sum(r['mage_dmg'] for r in res)
    tt = sum(lv) + md
    a['dmg_share'] = {'elf_none': lv[0] / tt, 'elf_white': lv[1] / tt, 'elf_yellow': lv[2] / tt,
                      'elf_red': lv[3] / tt, 'mage': md / tt} if tt else {}
    turns_all = [x for r in res for x in r['turn_dmg']]
    a['turn_max'] = max(turns_all)
    a['turn_p99'] = pct(turns_all, .99)
    a['turn_p999'] = pct(turns_all, .999)
    a['turn_over'] = {str(t): sum(1 for x in turns_all if x >= t) / len(turns_all) for t in (400, 500, 600, 750, 1000, 1500, 2000, 3000)}
    tot_act = sum(sum(e[2] for e in r['lvl'].values()) for r in res)
    a['dmg_per_action'] = sum(tot) / tot_act if tot_act else 0
    a['card_max'] = max(r['max_card'] for r in res)
    best = max(res, key=lambda r: r['max_card'])
    a['card_max_id'] = best['max_card_id']
    a['discards_used'] = statistics.mean(r['discards_used'] for r in res)
    return a


def hp_for_clear(a, rate, turn=None):
    """The HP an enemy could have for this config to kill it by `turn` (default: last) at `rate`."""
    t = (turn or a['turns']) - 1
    xs = a['_cum'][t]
    return pct(xs, 1 - rate)


def clear_at(a, hp, turn=None):
    t = (turn or a['turns']) - 1
    xs = a['_cum'][t]
    return sum(1 for x in xs if x >= hp) / len(xs)


def strip(a):
    return {k: v for k, v in a.items() if not k.startswith('_')}


def default_version(tag):
    """Which draft files a tag runs on: v1 and simulation A's v1-based proposal (propA*) on history/v1,
    everything else on history/v2 (the draft v2 and fixes built on it)."""
    if tag == 'v1' or tag.startswith('propA') or tag.startswith('A9'): return 'v1'
    return 'v2'
