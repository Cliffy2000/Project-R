"""Project R combat engine, re-implemented in Python for Monte Carlo balancing.

Follows Assets/Scripts/Combat/Combat.cs for draw / discard / buff timing (nextCard buffs,
uses, FirstPlay, replays capped at maxReplays, the discard pile reshuffled when the draw
pile runs out) and adds the draft rules of Design/Draft/keywords.json (fervor gauge, chain,
crits, vulnerable, red bonus hits, levelUp, onLevelUp, replaysAtRed, toHandOnFirstRed).

Data-driven: cards, keywords and settings are read from the JSON files; formulas are parsed
by a port of Formula.cs and compiled to Python lambdas (whitelisted tokens only).

Two rule sets:
  Rules.live(...)   the live game (arrow +2, lightning +streak, switching keyword gives 0)
  Rules.draft(...)  the fervor / chain draft

A State can run in 'ev' mode (expected-value crits, unknown draws become phantom cards):
the planner in player.py uses that to search a turn.
"""
import json, math, re, random, os

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..'))
# The live game's rules and cards as they were before draft v2.1 became the game's data (commit 9b1342d):
# a snapshot taken with git show 9b1342d^:Assets/Data/<file>, so the live baseline stays the old game.
LIVE_DIR = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'live_baseline')
if not os.path.exists(os.path.join(LIVE_DIR, 'cards.json')):
    LIVE_DIR = os.path.join(ROOT, 'Assets', 'Data')
DRAFT_DIR = os.path.join(ROOT, 'Design', 'Draft')

NONE, WHITE, YELLOW, RED = 0, 1, 2, 3
LEVEL_NAMES = ['none', 'white', 'yellow', 'red']


def load_json(path):
    with open(path, encoding='utf-8') as f:
        return json.load(f)

# ---------------------------------------------------------------- formulas (port of Formula.cs)

_TOKEN = re.compile(r'\s*(?:(\d+\.?\d*|\.\d+)|([A-Za-z_]\w*)|(==|!=|<=|>=|&&|\|\||[-+*/%<>!(),]))')
_LEVELS = [['||'], ['&&'], ['==', '!='], ['<', '<=', '>', '>='], ['+', '-'], ['*', '/', '%']]
_FUNCS = {'if': (3, 3), 'floor': (1, 1), 'ceil': (1, 1), 'round': (1, 1), 'abs': (1, 1), 'min': (1, 99), 'max': (1, 99)}
# game names a formula can read -> python expression on the state S (CID: the card's id)
GAME_NAMES = {
    'combo': 'S.combo', 'streak': 'S.streak', 'hits': 'S.hits_turn', 'turn': 'S.turn',
    'actions': 'S.actions', 'hand': 'len(S.hand)', 'deck': 'len(S.deck)',
    'copies': 'S.copies(CID)', 'chain': 'S.chain_cur', 'damage': '0.0',
}


def _tokenize(src):
    toks, pos = [], 0
    src = src.strip()
    while pos < len(src):
        m = _TOKEN.match(src, pos)
        if not m or m.end() == pos:
            raise ValueError(f'formula "{src}": unexpected "{src[pos:]}"')
        if m.group(1) is not None: toks.append(('n', m.group(1)))
        elif m.group(2) is not None: toks.append(('a', m.group(2)))
        else: toks.append(('o', m.group(3)))
        pos = m.end()
        while pos < len(src) and src[pos].isspace(): pos += 1
    return toks


class _Parser:
    def __init__(self, src, values):
        self.t = _tokenize(src); self.p = 0; self.src = src; self.values = values

    def is_op(self, op):
        return self.p < len(self.t) and self.t[self.p] == ('o', op)

    def all(self):
        e = self.level(0)
        if self.p < len(self.t): raise ValueError(f'formula "{self.src}": unexpected "{self.t[self.p][1]}"')
        return e

    def level(self, n):
        if n == len(_LEVELS): return self.unary()
        left = self.level(n + 1)
        while self.p < len(self.t) and self.t[self.p][0] == 'o' and self.t[self.p][1] in _LEVELS[n]:
            op = self.t[self.p][1]; self.p += 1
            right = self.level(n + 1)
            if op in '+-*': left = f'({left}{op}{right})'
            elif op == '/': left = f'_div({left},{right})'
            elif op == '%': left = f'_mod({left},{right})'
            elif op == '==': left = f'(1.0 if abs(({left})-({right}))<1e-9 else 0.0)'
            elif op == '!=': left = f'(0.0 if abs(({left})-({right}))<1e-9 else 1.0)'
            elif op in ('<', '<=', '>', '>='): left = f'(1.0 if ({left}){op}({right}) else 0.0)'
            elif op == '&&': left = f'(1.0 if (({left})!=0 and ({right})!=0) else 0.0)'
            elif op == '||': left = f'(1.0 if (({left})!=0 or ({right})!=0) else 0.0)'
        return left

    def unary(self):
        if self.is_op('-'): self.p += 1; return f'(-{self.unary()})'
        if self.is_op('!'): self.p += 1; return f'(0.0 if ({self.unary()})!=0 else 1.0)'
        return self.primary()

    def primary(self):
        if self.p >= len(self.t): raise ValueError(f'formula "{self.src}": unexpected end')
        kind, text = self.t[self.p]; self.p += 1
        if kind == 'n': return repr(float(text))
        if kind == 'o' and text == '(':
            e = self.level(0)
            if not self.is_op(')'): raise ValueError(f'formula "{self.src}": expected ")"')
            self.p += 1
            return e
        if kind == 'a':
            if not self.is_op('('):
                if text in self.values: return repr(float(self.values[text]))
                if text in GAME_NAMES: return GAME_NAMES[text]
                raise ValueError(f'formula "{self.src}" reads "{text}", which nothing provides')
            self.p += 1
            args = []
            if not self.is_op(')'):
                args.append(self.level(0))
                while self.is_op(','): self.p += 1; args.append(self.level(0))
            if not self.is_op(')'): raise ValueError(f'formula "{self.src}": expected ")"')
            self.p += 1
            if text not in _FUNCS: raise ValueError(f'unknown function "{text}"')
            lo, hi = _FUNCS[text]
            if not lo <= len(args) <= hi: raise ValueError(f'{text}() argument count')
            if text == 'if': return f'(({args[1]}) if ({args[0]})!=0 else ({args[2]}))'
            if text == 'floor': return f'_floor({args[0]})'
            if text == 'ceil': return f'_ceil({args[0]})'
            if text == 'round': return f'_round({args[0]})'
            if text == 'abs': return f'abs({args[0]})'
            return f'{text}({",".join(args)})'
        raise ValueError(f'formula "{self.src}": unexpected "{text}"')


def _div(a, b): return 0.0 if b == 0 else a / b
def _mod(a, b): return 0.0 if b == 0 else math.fmod(a, b)
def _floor(x): return float(math.floor(x + 0.0))
def _ceil(x): return float(math.ceil(x))
def _round(x): return float(math.floor(abs(x) + 0.5)) * (1 if x >= 0 else -1)

_ENV = {'_div': _div, '_mod': _mod, '_floor': _floor, '_ceil': _ceil, '_round': _round,
        'abs': abs, 'min': min, 'max': max, '__builtins__': {}}


def compile_formula(src, values):
    """A number or formula string -> f(S, CID). Constants are inlined."""
    if isinstance(src, (int, float)):
        v = float(src)
        return lambda S, CID, v=v: v
    code = _Parser(str(src), values).all()
    return eval(f'lambda S, CID: {code}', _ENV)  # code built from whitelisted tokens only


def eval_int(f, S, cid):
    return int(math.floor(f(S, cid) + 1e-9))

# ---------------------------------------------------------------- cards

LASTS = {'nextCard': 0, 'thisTurn': 1, 'nextTurn': 2, 'combat': 3, 'campaign': 4, 'permanent': 5}


class BuffDef:
    __slots__ = ('changes', 'amount', 'applies_to', 'lasts', 'uses')

    def __init__(self, o, values):
        self.changes = o['changes']
        self.amount = compile_formula(o['amount'], values)
        self.applies_to = o.get('appliesTo')
        self.lasts = LASTS[o.get('lasts', 'campaign')]
        self.uses = int(o.get('uses', 0))


def compile_steps(effects, values, where):
    steps = []
    for o in effects or []:
        op = o['op']
        if op == 'attack':
            steps.append(('attack', compile_formula(o.get('hits', 1), values), compile_formula(o['damage'], values),
                          o.get('keyword'), bool(o.get('alwaysCrit', False))))
        elif op == 'gainCombo': steps.append(('gainCombo', compile_formula(o['amount'], values)))
        elif op == 'setCombo': steps.append(('setCombo', compile_formula(o['value'], values)))
        elif op == 'draw':
            if o.get('card'): steps.append(('drawCard', o['card']))
            else: steps.append(('draw', compile_formula(o.get('count', 1), values)))
        elif op == 'gainActions': steps.append(('gainActions', compile_formula(o['amount'], values)))
        elif op == 'buff': steps.append(('buff', BuffDef(o, values)))
        elif op == 'repeat': steps.append(('repeat', compile_formula(o['times'], values), compile_steps(o['steps'], values, where)))
        elif op == 'if': steps.append(('if', compile_formula(o['if'], values), compile_steps(o['then'], values, where),
                                       compile_steps(o.get('else'), values, where)))
        elif op == 'onLevelUp': steps.append(('onLevelUp', compile_steps(o['steps'], values, where)))
        elif op == 'levelUp': steps.append(('levelUp',))
        elif op == 'phantom': steps.append(('phantom', float(o['value'])))
        else: raise ValueError(f'{where}: unknown op {op}')
    return steps


def all_steps(steps):
    for s in steps:
        yield s
        if s[0] == 'repeat': yield from all_steps(s[2])
        elif s[0] == 'if': yield from all_steps(s[2]); yield from all_steps(s[3])
        elif s[0] == 'onLevelUp': yield from all_steps(s[1])


class CardDef:
    def __init__(self, c, keywords, values=None, cost=None, upgraded=False):
        self.raw = c
        self.id = c['id']
        self.owner = c.get('owner', 'elf')
        self.rarity = c.get('rarity', 'common')
        self.values = dict(c.get('values', {})) if values is None else values
        self.cost = int(c.get('cost', 1)) if cost is None else cost
        self.upgraded = upgraded
        self.key = self.id + ('+' if upgraded else '')
        self.steps = compile_steps(c.get('effects', []), self.values, self.id)
        own = list(c.get('tags', []))
        tags = set(own) | {self.id}
        first_attack = None
        for s in all_steps(self.steps):
            if s[0] == 'attack':
                tags.add('damage')
                if first_attack is None: first_attack = s
                if s[3] is not None:
                    tags.add(s[3]); tags.add(keywords[s[3]]['category'])
            elif s[0] not in ('repeat', 'if', 'onLevelUp', 'phantom'):
                tags.add('support')
        self.is_attack = 'damage' in tags
        self.is_elf_attack = self.owner == 'elf' and self.is_attack
        if self.is_elf_attack: tags.add('elf')   # draft: buffs with appliesTo elf apply to elf attack cards
        self.tags = tags
        self.own_tags = set(own) | {self.id}
        self.is_lightning = 'lightning' in tags
        self.first_attack = first_attack
        self.replays_at_red = int(c.get('replaysAtRed', 0))
        self.to_hand_on_first_red = bool(c.get('toHandOnFirstRed', False))
        self.unique = bool(c.get('unique', False))
        self.name = (c.get('text') or [self.id])[0] if isinstance(c.get('text'), list) else self.id

    def upgrade(self, keywords):
        up = self.raw.get('upgrade', {})
        vals = dict(self.values); vals.update(up.get('values', {}))
        return CardDef(self.raw, keywords, vals, up.get('cost', self.cost), True)


class Card:
    __slots__ = ('uid', 'd')

    def __init__(self, uid, d): self.uid = uid; self.d = d


PHANTOM_ID = '?'

# ---------------------------------------------------------------- rules


class Rules:
    """Everything that differs between the live rules and the draft."""

    def __init__(self):
        self.mode = 'live'
        self.settings = {}
        self.keywords = {}        # id -> {category, gain(S,cid) or None, fervor, owner}
        self.switch_gain = 0
        self.cards = {}           # id -> CardDef
        self.card_json = {}
        # draft fervor
        self.points = [6, 6, 8]
        self.white_mult = 1.2
        self.yellow_crit = 0.25
        self.crit_mult = 2.5
        self.red_bonus_hits = 2
        self.red_bonus_frac = 0.75
        self.red_last_crit = True
        self.red_variant = 'default'   # or 'B'
        self.progress_carries = False  # draft v2: none/white/yellow keep progress at turn end
        self.version = 'live'
        self.extra_hits_nested = True  # extra hits from buffs apply to every attack step (live engine)
        self.decks = {}

    @staticmethod
    def live(data_dir=LIVE_DIR):
        r = Rules()
        r.mode = 'live'
        st = load_json(os.path.join(data_dir, 'combat_settings.json'))
        r.settings = {k: v for k, v in st.items() if not k.startswith('_')}
        kw = load_json(os.path.join(data_dir, 'keywords.json'))
        r.switch_gain = kw['combo'].get('switchGain', 0)
        for k in kw['damage']:
            r.keywords[k['id']] = {'category': k['category'],
                                   'gain': compile_formula(k['comboGain'], {}) if 'comboGain' in k else None,
                                   'fervor': 0, 'owner': None}
        r._load_cards(load_json(os.path.join(data_dir, 'cards.json')))
        decks = load_json(os.path.join(data_dir, 'decks.json'))
        r.decks = {d['id']: list(d['list']) for d in decks['decks'] if not d.get('fixed')}
        return r

    @staticmethod
    def draft(cards_path=None, keywords_path=None, live_dir=LIVE_DIR, overrides=None, version=None):
        """version 'v1' / 'v2' / ...: read Design/Draft/history/<version>-cards.json and -keywords.json
        (so older drafts stay reproducible); None: the current Design/Draft files. Rule switches
        (red rule, progress carry) are read from keywords.json and can be overridden."""
        if version and not cards_path:
            cards_path = os.path.join(DRAFT_DIR, 'history', f'{version}-cards.json')
        if version and not keywords_path:
            keywords_path = os.path.join(DRAFT_DIR, 'history', f'{version}-keywords.json')
        r = Rules()
        r.mode = 'draft'
        r.version = version or 'current'
        st = load_json(os.path.join(live_dir, 'combat_settings.json'))
        r.settings = {k: v for k, v in st.items() if not k.startswith('_')}
        kw = load_json(keywords_path or os.path.join(DRAFT_DIR, 'keywords.json'))
        for k in kw['damage']:
            r.keywords[k['id']] = {'category': k['category'],
                                   'gain': compile_formula(k['comboGain'], {}) if 'comboGain' in k else None,
                                   'fervor': int(k.get('fervor', 0)), 'owner': k.get('owner')}
        fv = kw.get('fervor', {})
        ptn = fv.get('pointsToNext', {})
        if ptn: r.points = [int(ptn.get('none', 6)), int(ptn.get('white', 6)), int(ptn.get('yellow', 8))]
        b = fv.get('bonuses', {})
        # The bonuses are written as prose; read their numbers, keep the v1 defaults otherwise.
        m = re.search(r'(\d+)%\s*more', b.get('white', ''))
        if m: r.white_mult = 1 + int(m.group(1)) / 100
        m = re.search(r'(\d+)%\s*chance', b.get('yellow', ''))
        if m: r.yellow_crit = int(m.group(1)) / 100
        m = re.search(r'(\w+) extra hits?', b.get('red', ''))
        words = {'one': 1, 'two': 2, 'three': 3, 'four': 4}
        if m: r.red_bonus_hits = int(m.group(1)) if m.group(1).isdigit() else words.get(m.group(1).lower(), 2)
        m = re.search(r'(\d+)%\s*of', b.get('red', ''))
        if m: r.red_bonus_frac = int(m.group(1)) / 100
        if re.search(r'no extra hits?', b.get('red', ''), re.I): r.red_bonus_hits = 0
        if 'always crits' not in b.get('red', '') and b.get('red'): r.red_last_crit = False
        if fv.get('redRule') == 'B' or 'redSpent' in fv: r.red_variant = 'B'
        te = fv.get('turnEnd', '')
        if re.search(r'progress[^.]*carr', te) or re.search(r'carr[^.]*progress', te): r.progress_carries = True
        m = re.search(r'(\d+)%', fv.get('crit', ''))
        if m: r.crit_mult = int(m.group(1)) / 100
        cj = load_json(cards_path or os.path.join(DRAFT_DIR, 'cards.json'))
        r._load_cards(cj)
        r.decks = {k: list(v) for k, v in cj.get('decks', {}).items() if not k.startswith('_')}
        if overrides: r.apply(overrides)
        return r

    def _load_cards(self, cj):
        for c in cj['cards']:
            if '_section' in c or 'id' not in c: continue
            self.card_json[c['id']] = c
            self.cards[c['id']] = CardDef(c, self.keywords)

    def apply(self, ov):
        """Overrides: {'rules': {attr: value}, 'cards': {id: {values:{}, cost:, ...}}}."""
        for k, v in ov.get('rules', {}).items():
            if k == 'kw_fervor':
                for kw, pts in v.items(): self.keywords[kw]['fervor'] = int(pts)
            elif k == 'kw_gain':
                for kw, f in v.items(): self.keywords[kw]['gain'] = compile_formula(f, {})
            elif k == 'settings':
                self.settings.update(v)
            else:
                setattr(self, k, v)
        for cid, ch in ov.get('cards', {}).items():
            c = json.loads(json.dumps(self.card_json[cid]))
            if 'values' in ch: c['values'].update(ch['values'])
            for k, v in ch.items():
                if k != 'values': c[k] = v
            self.card_json[cid] = c
            self.cards[cid] = CardDef(c, self.keywords)
        return self

    def card(self, cid):
        if cid.endswith('+'):
            return self.cards[cid[:-1]].upgrade(self.keywords)
        return self.cards[cid]

# ---------------------------------------------------------------- state


class Buff:
    __slots__ = ('d', 'uses', 'first_play', 'turn', 'used_on_play', 'src')

    def copy(self):
        b = Buff.__new__(Buff)
        b.d = self.d; b.uses = self.uses; b.first_play = self.first_play
        b.turn = self.turn; b.used_on_play = self.used_on_play; b.src = self.src
        return b


class State:
    """One wave. Mirrors Combat.cs; 'ev' mode works out expected values for the planner."""

    def __init__(self, rules, deck_ids, hp, turns, seed=0, track=True):
        self.R = rules
        self.draft = rules.mode == 'draft'
        self.rng = random.Random(seed)
        self.deck = [Card(i + 1, rules.card(c)) for i, c in enumerate(deck_ids)]
        self._copies = {}
        for c in self.deck: self._copies[c.d.id] = self._copies.get(c.d.id, 0) + 1
        self.max_hp = hp
        self.turns = turns
        self.ev = False
        self.track = track
        self.hand_size = rules.settings['handSize']
        self.apt = rules.settings['actionsPerTurn']
        self.max_replays = rules.settings['maxReplays']
        self.stats = None
        self.start_wave()

    # -- setup
    def copies(self, cid): return self._copies.get(cid, 0)

    def start_wave(self):
        self.turn = 1
        self.hp = float(self.max_hp)
        self.score = 0.0
        self.buffs = []
        self.discards = self.R.settings['discardsPerWave']
        self.draw_pile = list(self.deck)
        self.rng.shuffle(self.draw_pile)
        self.hand = []
        self.discard = []
        self.combo = 0; self.combo_kw = None; self.streak = 0
        self.chain_run = 0; self.chain_cur = 0
        self.fervor = NONE; self.prog = 0
        self.red_seen = False
        self.won = False; self.lost = False
        self.play_no = 0
        self.turn_dmg = 0.0
        self.bonus = 0.0        # planner only: value of phantom cards
        self.red_this_turn = False
        self.pending_move = False
        if self.track:
            self.stats = {'turn_dmg': [], 'fervor_start': [], 'red_first': None, 'red_turns': 0,
                          'plays': {}, 'card_dmg': {}, 'level_dmg': [0.0, 0.0, 0.0, 0.0], 'lvl': {},
                          'mage_dmg': 0.0, 'max_card': 0.0, 'max_card_id': None, 'kill_turn': None,
                          'actions_used': 0, 'discards_used': 0, 'red_turn_dmg': [],
                          'yellow_first': None, 'red_reached': 0, 'red_wasted': 0, 'red_plays': 0,
                          'turn_red_plays': [], 'turn_peak': []}
        self.start_turn()

    def start_turn(self):
        self.actions = self.apt
        self.hits_turn = 0
        self.combo = 0; self.combo_kw = None; self.streak = 0
        self.chain_run = 0
        self.turn_dmg = 0.0
        self.red_this_turn = self.fervor == RED
        self.draw(self.hand_size)
        if self.track: self.stats['fervor_start'].append(self.fervor)

    def end_turn(self):
        if self.track:
            self.stats['turn_dmg'].append(self.turn_dmg)
            if self.red_this_turn:
                self.stats['red_turns'] += 1
        if self.turn >= self.turns:
            self.lost = True
            return
        self.discard.extend(self.hand); self.hand = []
        self.buffs = [b for b in self.buffs if not (b.d.lasts == 1 or (b.d.lasts == 2 and b.turn <= self.turn))]
        if self.draft:
            if self.fervor == RED:
                if self.track: self.stats['red_wasted'] += 1
                self.fervor = YELLOW; self.prog = 0
            elif not self.R.progress_carries:
                self.prog = 0
        self.turn += 1
        self.start_turn()

    # -- piles
    def draw(self, n):
        for _ in range(n):
            if len(self.hand) >= self.hand_size: return
            if self.ev:
                self.hand.append(PHANTOM)
                continue
            if not self.draw_pile:
                if not self.discard: return
                self.draw_pile = self.discard; self.discard = []
                self.rng.shuffle(self.draw_pile)
            self.hand.append(self.draw_pile.pop())

    def draw_card(self, cid):
        if len(self.hand) >= self.hand_size: return
        for i in range(len(self.draw_pile) - 1, -1, -1):
            if self.draw_pile[i].d.id == cid:
                self.hand.append(self.draw_pile.pop(i))
                return

    def do_discard(self, card):
        if self.discards <= 0: return False
        self.hand.remove(card); self.discard.append(card)
        self.discards -= 1
        if self.track: self.stats['discards_used'] += 1
        self.draw(1)
        return True

    # -- buffs
    def active(self, b): return b.d.lasts != 2 or b.turn == self.turn

    def cost(self, card):
        d = card.d
        if d is PHANTOM_DEF: return 1
        return max(0, d.cost + self.card_bonus('cost', card, 0, False))

    def card_bonus(self, change, card, play, spend):
        total = 0.0; spent = False
        tags = card.d.tags
        for b in self.buffs:
            bd = b.d
            if bd.changes != change or not self.active(b): continue
            if bd.applies_to is not None and bd.applies_to not in tags: continue
            if play > 0 and play < b.first_play: continue
            total += bd.amount(self, b.src)
            if not spend: continue
            if bd.lasts == 0: b.used_on_play = play
            if b.uses > 0:
                b.uses -= 1
                if b.uses == 0: spent = True
        if spent: self.buffs = [b for b in self.buffs if b.uses != 0]
        return int(math.floor(total + 1e-9))

    def hit_bonus(self, change, card, keyword):
        total = 0.0; spent = False
        for b in self.buffs:
            bd = b.d
            if bd.changes != change or not self.active(b): continue
            at = bd.applies_to
            if at is not None:
                ok = False
                if keyword is not None and (at == keyword or at == self.R.keywords[keyword]['category']): ok = True
                elif card is not None and at in card.d.own_tags: ok = True
                if not ok: continue
            if bd.lasts == 0:
                if card is None or self.play_no < b.first_play: continue
                b.used_on_play = self.play_no
            total += bd.amount(self, b.src)
            if b.uses > 0:
                b.uses -= 1
                if b.uses == 0: spent = True
        if spent: self.buffs = [b for b in self.buffs if b.uses != 0]
        return total

    def vulnerable(self):
        v = 0.0
        for b in self.buffs:
            if b.d.changes == 'vulnerable' and self.active(b): v += b.d.amount(self, b.src)
        return v

    # -- combo
    def set_combo(self, v): self.combo = max(0, int(v))

    def clear_combo(self):
        self.combo = 0; self.combo_kw = None; self.streak = 0

    # -- fervor
    def add_fervor(self, pts):
        if self.fervor >= RED or pts <= 0: return
        self.prog += pts
        pt = self.R.points
        while self.fervor < RED and self.prog >= pt[self.fervor]:
            self.prog -= pt[self.fervor]
            self.fervor += 1
            if self.fervor == YELLOW and self.track and self.stats['yellow_first'] is None: self.stats['yellow_first'] = self.turn
        if self.fervor >= RED:
            self.prog = 0
            self.reached_red()

    def level_up(self):
        if self.fervor >= RED: return
        self.fervor += 1; self.prog = 0
        if self.fervor == YELLOW and self.track and self.stats['yellow_first'] is None: self.stats['yellow_first'] = self.turn
        if self.fervor == RED: self.reached_red()

    def reached_red(self):
        self.red_this_turn = True
        if self.track: self.stats['red_reached'] += 1
        if not self.red_seen:
            self.red_seen = True
            self.pending_move = True
            if self.track and self.stats['red_first'] is None: self.stats['red_first'] = self.turn

    # -- playing
    def play(self, card):
        d = card.d
        self.actions_spent = self.cost(card)
        self.actions -= self.actions_spent
        self.hand.remove(card)
        if d is PHANTOM_DEF:
            self.bonus += d.steps[0][1]
            return
        self.discard.append(card)
        self.play_no += 1
        play = self.play_no
        self.card_bonus('cost', card, play, True)
        extra = self.card_bonus('hits', card, play, True)
        replays = self.card_bonus('replays', card, play, True)
        draft = self.draft
        level = self.fervor if (draft and d.is_elf_attack) else NONE
        if draft and d.replays_at_red and level == RED: replays += d.replays_at_red
        replays = min(self.max_replays, replays)
        self.chain_cur = self.chain_run
        before = self.score
        a_after = self.actions
        self._card = card
        self._level = level
        for i in range(replays + 1):
            self._start_level = self.fervor
            self._pending = None
            if draft and level == RED and d.first_attack is not None and self.R.red_bonus_hits > 0:
                a = d.first_attack
                for _ in range(self.R.red_bonus_hits):
                    self.hit(a, frac=self.R.red_bonus_frac)
            self.run(d.steps, extra)
            if self._pending is not None:
                self._finish(self._pending, self.R.red_last_crit)
                self._pending = None
        dealt = self.score - before
        if self.track: self.actions_spent -= self.actions - a_after  # refunds (Cleave)
        if draft:
            if d.is_lightning: self.chain_run += 1
            elif d.is_attack: self.chain_run = 0
            if self.R.red_variant == 'B' and d.is_elf_attack and level == RED:
                self.fervor = YELLOW; self.prog = 0
        self.buffs = [b for b in self.buffs if not (b.d.lasts == 0 and b.used_on_play == play)]
        if self.pending_move:
            self.pending_move = False
            for pile in (self.draw_pile, self.discard):
                for c in list(pile):
                    if c.d.to_hand_on_first_red and c not in self.hand:
                        pile.remove(c); self.hand.append(c)
        if self.track:
            st = self.stats
            st['plays'][d.id] = st['plays'].get(d.id, 0) + 1
            st['card_dmg'][d.id] = st['card_dmg'].get(d.id, 0.0) + dealt
            k = (d.id, level)
            e = st['lvl'].get(k)
            if e is None: st['lvl'][k] = [1, dealt, self.actions_spent]
            else: e[0] += 1; e[1] += dealt; e[2] += self.actions_spent
            if d.owner == 'elf': st['level_dmg'][level] += dealt
            if level == RED and d.is_elf_attack: st['red_plays'] += 1
            else: st['mage_dmg'] += dealt
            if dealt > st['max_card']: st['max_card'] = dealt; st['max_card_id'] = d.id
        if self.hp <= 0:
            self.won = True
            if self.track:
                st = self.stats
                st['kill_turn'] = self.turn
                st['turn_dmg'].append(self.turn_dmg)
                if self.red_this_turn: st['red_turns'] += 1

    def run(self, steps, extra):
        for s in steps:
            op = s[0]
            if op == 'attack':
                n = eval_int(s[1], self, self._card.d.id) + (extra if (self.R.extra_hits_nested or s is self._card.d.first_attack) else 0)
                for _ in range(n): self.hit(s)
            elif op == 'gainCombo':
                a = eval_int(s[1], self, self._card.d.id)
                if a: self.set_combo(self.combo + a)
            elif op == 'setCombo':
                v = eval_int(s[1], self, self._card.d.id)
                if v == 0: self.clear_combo()
                else: self.set_combo(v)
            elif op == 'draw': self.draw(eval_int(s[1], self, self._card.d.id))
            elif op == 'drawCard': self.draw_card(s[1])
            elif op == 'gainActions': self.actions += eval_int(s[1], self, self._card.d.id)
            elif op == 'buff':
                bd = s[1]
                b = Buff.__new__(Buff)
                b.d = bd; b.uses = bd.uses if bd.uses > 0 else -1
                b.first_play = self.play_no + 1
                b.turn = self.turn + 1 if bd.lasts == 2 else self.turn
                b.used_on_play = 0; b.src = self._card.d.id
                self.buffs.append(b)
            elif op == 'repeat':
                t = eval_int(s[1], self, self._card.d.id)
                for _ in range(t): self.run(s[2], extra)
            elif op == 'if':
                self.run(s[2] if s[1](self, self._card.d.id) != 0 else s[3], extra)
            elif op == 'onLevelUp':
                if self.fervor > self._start_level: self.run(s[1], extra)
            elif op == 'levelUp':
                self.level_up()

    def hit(self, a, frac=1.0):
        card = self._card
        kw = a[3]
        raw = (a[2](self, card.d.id) + self.hit_bonus('damage', card, kw)) * frac
        if raw < 0: raw = 0.0
        if self.draft:
            level = self._level
            mult = self.R.white_mult if level >= WHITE else 1.0
            v = self.vulnerable()
            if v: mult *= 1 + v
            h = (raw * mult, a[4] and frac == 1.0, level)   # red bonus hits crit normally
            if level == RED and self.R.red_last_crit:
                if self._pending is not None: self._finish(self._pending, False)
                self._pending = h
            else:
                self._finish(h, False)
        else:
            dealt = float(int(math.floor(raw + 1e-9)))
            self._deal(dealt)
        self.hits_turn += 1
        # Combo
        if kw is not None:
            k = self.R.keywords[kw]
            g = k['gain']
            if self.draft:
                if g is not None:
                    gain = eval_int(g, self, None) + int(math.floor(self.hit_bonus('comboGain', card, kw) + 1e-9))
                    self.set_combo(self.combo + gain)
                if k['fervor'] and frac == 1.0:
                    self.add_fervor(k['fervor'])
            elif g is not None:
                if self.combo_kw is None or self.combo_kw == kw:
                    self.streak += 1
                    gain = eval_int(g, self, None) + int(math.floor(self.hit_bonus('comboGain', card, kw) + 1e-9))
                else:
                    self.streak = 0
                    gain = self.R.switch_gain
                self.combo_kw = kw
                self.set_combo(self.combo + gain)

    def _finish(self, h, forced):
        base, always, level = h
        R = self.R
        if always or forced:
            m = R.crit_mult
        elif level >= YELLOW:
            if self.ev: m = 1 + R.yellow_crit * (R.crit_mult - 1)
            else: m = R.crit_mult if self.rng.random() < R.yellow_crit else 1.0
        else:
            m = 1.0
        x = base * m
        self._deal(x if self.ev else float(int(math.floor(x + 1e-9))))

    def _deal(self, x):
        self.hp = max(0.0, self.hp - x) if self.hp != math.inf else self.hp
        self.score += x
        self.turn_dmg += x

    # -- planner support
    def clone(self):
        c = State.__new__(State)
        c.__dict__.update(self.__dict__)
        c.hand = list(self.hand)
        c.draw_pile = list(self.draw_pile)
        c.discard = list(self.discard)
        c.buffs = [b.copy() for b in self.buffs]
        c.track = False
        c.stats = None
        return c


PHANTOM_DEF = CardDef({'id': PHANTOM_ID, 'owner': 'none', 'cost': 1, 'effects': [{'op': 'phantom', 'value': 0}]}, {})
PHANTOM = Card(-1, PHANTOM_DEF)


def set_phantom_value(v):
    PHANTOM_DEF.steps = [('phantom', float(v))]
