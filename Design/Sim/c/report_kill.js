'use strict';
// Clear rate and turns to kill at given HP: node report_kill.js <variant> <waveHPs,> <bossHPs,>
const fs = require('fs');
const path = require('path');
const { killFromQuant } = require('./lib/sim');
const [variant = 'v2', hw = '145,220,255,290', hb = '660,825'] = process.argv.slice(2);
const res = JSON.parse(fs.readFileSync(path.join(__dirname, 'out', `base_${variant}.json`), 'utf8'));
const W = hw.split(',').map(Number); const Bs = hb.split(',').map(Number);
const pct = (x) => `${Math.round(100 * x)}%`;
const lines = [`| deck | player | ${W.join(' | ')} | ${Bs.map((h) => `boss ${h}`).join(' | ')} |`, `|---|---|${W.concat(Bs).map(() => '---').join('|')}|`];
for (const d of ['arrow_lightning', 'rune_lightning', 'sword_wind']) for (const p of ['casual', 'typical', 'red', 'expert']) {
  const w = res.find((r) => r.key === `${variant}|${d}|${p}|wave`); const b = res.find((r) => r.key === `${variant}|${d}|${p}|boss`);
  if (!w) continue;
  const cell = (r, h) => { const k = killFromQuant(r.cumQ, h); return `${pct(k.clear)}, ${k.meanTurns.toFixed(2)}`; };
  lines.push(`| ${d} | ${p} | ${W.map((h) => cell(w, h)).join(' | ')} | ${Bs.map((h) => cell(b, h)).join(' | ')} |`);
}
console.log(lines.join('\n'));
