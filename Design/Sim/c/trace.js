'use strict';
// Print one wave play by play: node trace.js <variant: live|v1|v2|c2> <deck|card,card,...> <player> [seed] [turns] [redRule]
const { variantSet } = require('./lib/variants');
const { Engine } = require('./lib/engine');
const { makePlayer } = require('./lib/players');
const [kind = 'v2', deckArg = 'sword_wind', player = 'typical', seed = '1', turns = '3', red = 'default'] = process.argv.slice(2);
const set = variantSet(kind);
const deck = set.decks[deckArg] || deckArg.split(',');
const P = makePlayer(player, set);
const eng = new Engine(set, deck, { seed: +seed, turns: +turns, redRule: red, track: true });
const LV = ['none', 'white', 'yellow', 'RED'];
eng.onPlay = (card, d) => console.log(`   ${card.def.id.padEnd(16)} ${String(Math.round(d)).padStart(5)}   [${eng._before}] -> lvl ${eng.level}+${eng.prog} combo ${eng.combo} act ${eng.actions}`);
eng.onDiscard = (cs) => console.log(`   discard ${cs.map((c) => c.def.id).join(',')}`);
eng.startWave();
for (let t = 1; t <= +turns && eng.state === 'fight'; t++) {
  console.log(`T${t} hand: ${eng.hand.map((c) => c.def.id).join(', ')}  (lvl ${LV[eng.level]})`);
  const s0 = eng.score;
  P.playTurn(eng);
  console.log(`   = ${eng.score - s0}`);
  eng.endTurn();
}
console.log(`total ${eng.score}`);
