// Difficulty summary per configuration: the HP a deck clears 90% of the time within 3 turns
// (10th percentile of its 3-turn total), within 2 turns, and a boss within 4 and 10 turns;
// plus mean kill turns at given HP lists.
// usage: node hpq.js <results file> <prefix> [scale]
'use strict';
const fs = require('fs');
const path = require('path');
const S = require('./sim');
const file = process.argv[2], prefix = process.argv[3], scale = +process.argv[4] || 1.3, bscale = +process.argv[5] || 1.45;
const R = JSON.parse(fs.readFileSync(path.join(__dirname, 'results', file + '.json'), 'utf8'));
const by = {}; for (const r of R) if (r.name) by[r.name] = r;
const p10 = (a) => { const s = a.slice().sort((x, y) => x - y); return s[Math.floor(0.1 * s.length)]; };
const cum = (w, n) => w.slice(0, n).reduce((a, b) => a + b, 0);
const rnd = (x) => Math.round(x / 10) * 10;
const decks = prefix === 'live' ? ['arrow-lightning', 'rune-lightning'] : ['arrow_lightning', 'rune_lightning', 'sword_wind'];
const hpW = [100, 150, 175, 200].map((h) => (prefix === 'live' ? h : rnd(h * scale)));
const hpB = [400, 500].map((h) => (prefix === 'live' ? h : rnd(h * bscale)));
let out = `| deck | policy | 90% HP in 2 turns | 90% HP in 3 turns | boss 90% HP in 4 turns | boss 90% HP in 10 | kill turn at ${hpW.join('/')} | boss kill turn at ${hpB.join('/')} |\n|---|---|---|---|---|---|---|---|\n`;
for (const d of decks) for (const p of ['planner', 'naive']) {
  const w = by[`${prefix}|${d}|${p}|wave`], b = by[`${prefix}|${d}|${p}|boss`];
  if (!w || !b) continue;
  const kt = hpW.map((hp) => S.killStats(w, hp).meanTurns.toFixed(1)).join('/');
  const kb = hpB.map((hp) => S.killStats(b, hp).meanTurns.toFixed(1)).join('/');
  out += `| ${d} | ${p} | ${p10(w.dmg.map((x) => cum(x, 2)))} | ${p10(w.dmg.map((x) => cum(x, 3)))} | ${p10(b.dmg.map((x) => cum(x, 4)))} | ${p10(b.dmg.map((x) => cum(x, 10)))} | ${kt} | ${kb} |\n`;
}
console.log(out);
