// HP scale that gives a draft deck the same mean kill turn as a live deck (fractional kill
// turn: the turn the cumulative damage reaches the HP, interpolated within that turn).
// usage: node scale.js <results file of the draft runs> [prefix] ; live runs come from results/main.json
'use strict';
const fs = require('fs');
const path = require('path');
const load = (f) => { const by = {}; for (const r of JSON.parse(fs.readFileSync(path.join(__dirname, 'results', f + '.json'), 'utf8'))) if (r.name) by[r.name] = r; return by; };
const live = load('main');
const draftFile = process.argv[2] || 'main';
const prefix = process.argv[3] || 'draft';
const draft = load(draftFile);

function fracKill(w, hp) {
  let c = 0;
  for (let t = 0; t < w.length; t++) { if (c + w[t] >= hp) return t + (hp - c) / Math.max(1, w[t]); c += w[t]; }
  return w.length + 1;
}
const meanKill = (r, hp) => r.dmg.reduce((a, w) => a + fracKill(w, hp), 0) / r.dmg.length;
function matchScale(L, D, hp) {
  const target = meanKill(L, hp);
  let lo = 0.3, hi = 6;
  for (let i = 0; i < 40; i++) { const m = (lo + hi) / 2; if (meanKill(D, hp * m) < target) lo = m; else hi = m; }
  return { s: (lo + hi) / 2, target };
}
const pairs = [['arrow-lightning', 'arrow_lightning'], ['rune-lightning', 'rune_lightning'], ['arrow-lightning', 'sword_wind'], ['rune-lightning', 'sword_wind']];
let out = `HP scale matching mean kill turn (draft ${draftFile}/${prefix} vs live)\n`;
for (const pol of ['planner', 'naive']) {
  for (const [kind, hps] of [['wave', [100, 150, 175, 200]], ['boss', [400, 500]]]) {
    for (const [l, d] of pairs) {
      const L = live[`live|${l}|${pol}|${kind}`], D = draft[`${prefix}|${d}|${pol}|${kind}`];
      if (!L || !D) continue;
      out += `${pol} ${kind} live ${l} -> ${d}: ` + hps.map((hp) => { const m = matchScale(L, D, hp); return `${hp}hp (live kill ${m.target.toFixed(2)}) x${m.s.toFixed(2)}`; }).join(', ') + '\n';
    }
  }
}
console.log(out);
fs.writeFileSync(path.join(__dirname, 'results', `scale_${draftFile}_${prefix}.txt`), out);
