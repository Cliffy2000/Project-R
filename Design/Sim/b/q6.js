// Q6: one card in isolation at each fervor level: expected damage per action, and fervor
// points it adds. Also with one extra hit (Updraft/Gale/Tailwind) and with Iai's vulnerable.
// usage: node q6.js [patches.json] > results/q6.txt
'use strict';
const E = require('./engine');
const S = require('./sim');
const fs = require('fs');

const patches = process.argv[2] ? JSON.parse(fs.readFileSync(process.argv[2], 'utf8')) : {};
const CARDS = ['longshot', 'twin_shot', 'piercing_arrow', 'steady_aim', 'heavy_shot', 'volley', 'arrowstorm',
  'slash', 'jab', 'pursuit', 'cross_slash', 'cleave', 'blade_dance', 'afterimage', 'dragon_blade'];
const fervor = patches._fervor || {};
const kwFervor = patches._kwFervor || undefined;
delete patches._fervor; delete patches._kwFervor;

function one(id, lvl, extraHit, vuln, combo = 0) {
  const { rules, deck } = S.build({ mode: 'draft', deck: [id, 'tailwind'], patches, fervor, kwFervor });
  const st = E.newWave(deck, rules);
  for (let t = 0; t < deck.T; t++) { st.h[t] = st.p[t]; st.p[t] = 0; }
  st.hn = st.pn; st.pn = 0; st.act = 99; st.lvl = lvl; st.turn = 1; st.combo = combo; st.vuln = vuln;
  if (extraHit) E.play(st, deck.typeIndex.tailwind, rules, deck, null);
  const lvl0 = st.lvl, prog0 = st.prog;
  const r = E.play(st, deck.typeIndex[id], rules, deck, null);
  const cost = Math.max(1, deck.cards[deck.typeIndex[id]].cost);
  return { e: r.e, cost, per: r.e / cost, hits: r.nh };
}
const names = ['none', 'white', 'yellow', 'red'];
const pad = (s, n) => String(s).padStart(n);
let out = 'Expected damage per action at each fervor level (combo 0; Steady Aim/Arrowstorm read Combo)\n';
for (const [label, xh, vu] of [['plain', 0, 0], ['+1 hit (Tailwind/Updraft/Gale)', 1, 0], ['Iai vulnerable (+50%)', 0, 0.5]]) {
  out += `\n== ${label} ==\n` + 'card'.padEnd(16) + names.map((n) => pad(n, 8)).join('') + pad('fervor pts', 12) + pad('red/none', 10) + '\n';
  for (const id of CARDS) {
    const row = [0, 1, 2, 3].map((L) => one(id, L, xh, vu));
    const { rules, deck } = S.build({ mode: 'draft', deck: [id], patches, fervor, kwFervor });
    const c = deck.cards[0];
    // fervor points of the card's own hits (at none, no buffs)
    const st = E.newWave(deck, rules); st.h[0] = 1; st.p[0] = 0; st.hn = 1; st.pn = 0; st.act = 9;
    const before = 0; E.play(st, 0, rules, deck, null);
    const need = rules.fervor.need; const pts = (st.lvl > 0 ? need.slice(0, st.lvl).reduce((a, b) => a + b, 0) : 0) + st.prog;
    out += id.padEnd(16) + row.map((r) => pad(r.per.toFixed(0), 8)).join('') + pad((pts / Math.max(1, c.cost)).toFixed(1) + '/act', 12) + pad((row[3].per / row[0].per).toFixed(2), 10) + '\n';
  }
}
console.log(out);
