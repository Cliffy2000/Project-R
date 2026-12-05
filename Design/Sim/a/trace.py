"""Print a play-by-play of a few waves: python trace.py <rules: live|draft> <deck> [seeds] [hp] [turns]"""
import sys, math
sys.path.insert(0, '.')
from engine import *
import player as pl

def install():
    orig = State.play
    def play(self, card):
        s0 = self.score; lv = self.fervor; a0 = self.actions; ch = self.chain_run
        orig(self, card)
        if self.track:
            print(f"  T{self.turn} {card.d.id:15s} at {LEVEL_NAMES[lv]:6s} chain {ch} dmg {self.score-s0:6.0f} -> {LEVEL_NAMES[self.fervor]} p{self.prog} combo {self.combo:3d} act {a0}->{self.actions}")
    State.play = play
    od = State.do_discard
    def dd(self, card):
        print(f"  T{self.turn} DISCARD {card.d.id}")
        return od(self, card)
    State.do_discard = dd
    ost = State.start_turn
    def st(self):
        ost(self)
        if self.track: print(f" turn {self.turn} hand {[c.d.id for c in self.hand]} fervor {LEVEL_NAMES[self.fervor]} hp {self.hp}")
    State.start_turn = st

if __name__ == '__main__':
    install()
    rules = Rules.live() if sys.argv[1] == 'live' else Rules.draft(version=sys.argv[1] if sys.argv[1] in ('v1', 'v2') else None)
    deck = sys.argv[2]
    seeds = [int(x) for x in sys.argv[3].split(',')] if len(sys.argv) > 3 else [1]
    hp = float(sys.argv[4]) if len(sys.argv) > 4 else math.inf
    turns = int(sys.argv[5]) if len(sys.argv) > 5 else 3
    for s in seeds:
        print('seed', s)
        st = pl.run_wave(rules, rules.decks[deck], hp, turns, s)
        print(' turn damage', [round(x) for x in st['turn_dmg']], 'won', st['won'])
