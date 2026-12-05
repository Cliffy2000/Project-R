"""The greedy-with-lookahead player.

Every time it has to act it searches the whole rest of the turn over the cards it can see:
a depth-first search over every order of plays from the hand (identical cards merged), run
on a copy of the state in expected-value mode (crits count as their average, cards drawn by
Spark / Jab / Updraft become a 'phantom' card worth the deck's average damage per action,
targeted draws and Dragon Blade's move are exact because they are known). It plays the
first card of the best line, then plans again whenever something new is known (a card was
drawn, or the enemy has finite HP and the crit dice changed what's left).

A line's score = damage dealt this turn (capped at the enemy's remaining HP)
               + phantom cards' value
               + fervor carry: the level the gauge keeps into next turn, valued per level
                 (none 0, white FV1, yellow FV2) times min(turns left, horizon); when progress
                 carries (draft v2), the progress too: its share of the step to the next level
                 (towards red: a share of red_value, the worth of one red play)
               + carried nextCard buffs (an unspent +1 hit, a free sword card)
A line that kills scores 100000 + a little for overkill (robust kills win ties).

Discards: at the start of each turn it throws cards the best line leaves unplayed (the worse
one first by a static value), drawing replacements, while it has more discards than it
reserves for later turns (reserve = floor(3 x turns after this one / turns in the wave), so
one on turns 1 and 2 of a normal wave and the rest on turn 3; spread out on a boss).
Because a leftover card is never played anyway, a discard of one can only help this turn.
"""
import math
from collections import Counter
from engine import State, PHANTOM_ID, PHANTOM, set_phantom_value, NONE, WHITE, YELLOW, RED

KILL = 1e5


class Player:
    def __init__(self, fv=(0.0, 15.0, 45.0), fv_scale=2.0, horizon=2, phantom_frac=0.85,
                 carry_hit=20.0, carry_cost=25.0, use_discards=True, memo=True, red_value=40.0):
        self.fv = fv; self.fv_scale = fv_scale; self.horizon = horizon
        self.phantom_frac = phantom_frac
        self.carry_hit = carry_hit; self.carry_cost = carry_cost
        self.use_discards = use_discards
        self.use_memo = memo
        self.red_value = red_value  # draft v2: worth of a future red play, for progress carried towards it
        self.static = {}
        self.nodes = 0

    # ---------------------------------------------------------------- setup
    def setup(self, S):
        """Static value per action of each card in the deck (played alone, fresh turn)."""
        vals = []
        self.static = {}
        for c in S.deck:
            if c.d.key in self.static:
                vals.append(self.static[c.d.key]); continue
            P = S.clone(); P.ev = True
            P.hp = math.inf
            P.hand = [c]; P.actions = 9; P.buffs = []; P.combo = 0; P.fervor = NONE; P.prog = 0
            P.turn_dmg = 0.0; P.bonus = 0.0; P.chain_run = 0
            s0 = P.score
            P.play(c)
            v = (P.score - s0) / max(1, c.d.cost)
            self.static[c.d.key] = v
            vals.append(v)
        avg = sum(vals) / len(vals)
        self.phantom = self.phantom_frac * avg
        set_phantom_value(self.phantom)

    # ---------------------------------------------------------------- planning
    def plan(self, S):
        set_phantom_value(self.phantom)
        P = S.clone(); P.ev = True
        self.hp0 = P.hp
        self.score0 = P.score
        self.turns_left = S.turns - S.turn
        self.memo = {}
        return self.dfs(P)

    def base(self, P):
        return (P.score - self.score0) + P.bonus

    def sig(self, P):
        """Everything about a planning state that decides what the rest of the turn can still add."""
        return (tuple(sorted(c.d.key for c in P.hand)), P.actions, P.combo, P.chain_run, P.fervor, P.prog,
                P.hits_turn, P.combo_kw, P.streak, P.red_seen, len(P.draw_pile), P.hp,
                tuple(sorted((id(b.d), b.uses, b.first_play - P.play_no, b.used_on_play == P.play_no) for b in P.buffs)))

    def dfs(self, P):
        self.nodes += 1
        if P.hp <= 0:
            return KILL + self.base(P), []
        if self.use_memo:
            key = self.sig(P)
            m = self.memo.get(key)
            if m is not None:
                return self.base(P) + m[0], m[1]
        best = self.terminal(P); best_seq = []
        tried = set()
        for c in P.hand:
            k = c.d.key
            if k in tried: continue
            tried.add(k)
            if P.cost(c) > P.actions: continue
            Q = P.clone()
            Q.play(c)
            v, seq = self.dfs(Q)
            if v > best + 1e-9:
                best = v; best_seq = [k] + seq
        if self.use_memo:
            self.memo[key] = (best - self.base(P), best_seq)
        return best, best_seq

    def terminal(self, P):
        v = self.base(P)
        tl = self.turns_left
        if tl > 0:
            if P.draft:
                L = YELLOW if P.fervor == RED else P.fervor
                k = min(tl, self.horizon)
                v += self.fv[L] * self.fv_scale * k
                if P.R.progress_carries and P.fervor != RED and P.prog:
                    # progress carried into next turn (draft v2): a share of the next level's worth
                    share = P.prog / P.R.points[L]
                    if L < YELLOW: v += share * (self.fv[L + 1] - self.fv[L]) * self.fv_scale * k
                    else: v += share * self.red_value
            for b in P.buffs:
                if b.d.lasts == 0:
                    if b.d.changes == 'hits': v += self.carry_hit * b.d.amount(P, b.src)
                    elif b.d.changes == 'cost': v += self.carry_cost
        return v

    # ---------------------------------------------------------------- acting
    def reserve(self, S):
        D = S.R.settings['discardsPerWave']
        return int(math.floor(D * (S.turns - S.turn) / S.turns + 1e-9))

    def discard_phase(self, S):
        if not self.use_discards: return
        while S.discards > self.reserve(S):
            v, seq = self.plan(S)
            if v >= KILL: return
            left = Counter(c.d.key for c in S.hand) - Counter(seq)
            if not left: return
            cid = min(left, key=lambda k: self.static.get(k, 0.0))
            card = next(c for c in S.hand if c.d.key == cid)
            S.do_discard(card)

    def play_turn(self, S):
        self.discard_phase(S)
        seq = []
        replan = True
        while not S.won:
            if replan or not seq:
                v, seq = self.plan(S)
                if not seq: break
            cid = seq.pop(0)
            if cid == PHANTOM_ID:
                replan = True; continue
            card = next((c for c in S.hand if c.d.key == cid), None)
            if card is None or S.cost(card) > S.actions:
                replan = True; seq = []; continue
            expect = Counter(c.d.key for c in S.hand); expect[cid] -= 1
            S.play(card)
            replan = (S.hp != math.inf) or (Counter(c.d.key for c in S.hand) != +expect)
            if not seq and not replan: break


def run_wave(rules, deck, hp, turns, seed, player=None):
    player = player or Player()
    S = State(rules, deck, hp, turns, seed)
    player.setup(S)
    while not S.won and not S.lost:
        player.play_turn(S)
        if S.won: break
        S.end_turn()
    st = S.stats
    st['won'] = S.won
    st['score'] = S.score
    return st
