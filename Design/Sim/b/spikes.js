// Spike frequencies: share of planner turns (expected damage) above fixed thresholds and
// above 2x / 3x the deck's starter mean turn. usage: node spikes.js <results file> [starter results file] [starter prefix]
'use strict';
const fs = require('fs');
const path = require('path');
const load = (f) => JSON.parse(fs.readFileSync(path.join(__dirname, 'results', f + '.json'), 'utf8')).filter((r) => r.name);
const R = load(process.argv[2]);
const base = load(process.argv[3] || 'main');
const bp = process.argv[4] || 'draft';
const mean = (a) => a.reduce((x, y) => x + y, 0) / a.length;
const ref = {};
for (const d of ['arrow_lightning', 'rune_lightning', 'sword_wind']) {
  const r = base.find((x) => x.name === `${bp}|${d}|planner|wave`);
  if (r) ref[d] = mean(r.exp.flat());
}
let out = '| config | starter mean turn | p99 | max | >2x starter | >3x starter | >1000 | wave-3 turns >2x |\n|---|---|---|---|---|---|---|---|\n';
for (const r of R) {
  if (!r.name.includes('|planner|wave')) continue;
  const deck = r.cfg.deck;
  const m = ref[deck];
  const ex = r.exp.flat().slice().sort((a, b) => a - b);
  const t3 = r.exp.map((w) => w[2]);
  const share = (f) => (100 * ex.filter(f).length / ex.length).toFixed(1) + '%';
  out += `| ${r.name.split('|').slice(0, 2).join('|')} | ${Math.round(m)} | ${ex[Math.floor(0.99 * ex.length)]} | ${ex[ex.length - 1]} | ${share((x) => x > 2 * m)} | ${share((x) => x > 3 * m)} | ${share((x) => x > 1000)} | ${(100 * t3.filter((x) => x > 2 * m).length / t3.length).toFixed(1)}% |\n`;
}
console.log(out);
