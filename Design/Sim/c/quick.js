'use strict';
// Quick look: node quick.js <variant: live|v1|v2|c2> <deck> <player> [n] [turns] [redRule]
const { variantSet } = require('./lib/variants');
const { runDeck } = require('./lib/sim');
const [kind = 'v2', deck = 'sword_wind', player = 'typical', n = '500', turns = '3', red = 'default'] = process.argv.slice(2);
const set = variantSet(kind);
const t0 = Date.now();
const s = runDeck(set, set.decks[deck], { n: +n, turns: +turns, player, redRule: red });
const f = (x) => x.toFixed(1);
console.log(`${kind} ${deck} ${player} n=${n} (${((Date.now() - t0) / 1000).toFixed(1)}s)`);
s.perTurn.forEach((p, t) => console.log(`  T${t + 1}: mean ${f(p.mean)} sd ${f(p.sd)} p10 ${p.p10} p90 ${p.p90} | lvl@start ${s.levelStart[t].map((x) => x.toFixed(2)).join('/')} | red ${s.redBy[t].toFixed(2)}`));
console.log(`  wave(3) mean ${f(s.wave.mean)} sd ${f(s.wave.sd)}; total ${f(s.total.mean)}; red ever ${s.redEver.toFixed(2)}; playLevels ${s.playLevels.map((x) => x.toFixed(2)).join('/')}; discards ${s.discards.toFixed(2)}; max card ${JSON.stringify(s.maxCard)}`);
for (const [id, c] of Object.entries(s.cards).sort((a, b) => b[1].dmg - a[1].dmg)) console.log(`    ${id.padEnd(16)} plays/wave ${c.playsPerWave.toFixed(2)} perPlay ${c.perPlay.toFixed(1)} perAction ${(c.dmg / Math.max(1, c.actions)).toFixed(1)} max ${c.max} red ${c.redShare.toFixed(2)}`);
