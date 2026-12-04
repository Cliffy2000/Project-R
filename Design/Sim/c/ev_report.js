'use strict';
// Part (a): exact expected values. node ev_report.js [variant] -> out/ev_<variant>.md / .json
// Variants are defined in lib/variants.js (v1 = the draft as written).
const fs = require('fs');
const path = require('path');
const { loadSet } = require('./lib/data');
const { evSeq, fervorPoints } = require('./lib/ev');
const { variantSet } = require('./lib/variants');

const variant = process.argv[2] || 'v1';
const set = variantSet(variant);
const LV = ['none', 'white', 'yellow', 'red'];
const r1 = (x) => (Math.round(x * 10) / 10).toFixed(1).replace(/\.0$/, '');
const out = { variant, cards: {}, supports: [], sequences: [], grid: [] };
const md = [];
md.push(`# Exact EV tables (${variant})`, '');
md.push('Damage per action for one play, from a fresh turn state (Combo 0, chain 0, gauge at the level shown with 0 progress), crits at their expected value. "fp/a" is fervor points per action, "cb/a" Combo per action. Cards marked * read Combo or chain: their other columns are given in the rows below the table.', '');

// ---------- 1. attack cards ----------
const attacks = Object.values(set.cards).filter((c) => c.isAttack);
md.push('## 1. Attack cards: damage per action by fervor level', '');
md.push('| card | rarity | cost | none | white | yellow | red | fp/a | cb/a |', '|---|---|---|---|---|---|---|---|---|');
for (const c of attacks) {
  const row = LV.map((_, L) => evSeq(set, [c.id], { level: L }));
  const per = row.map((r) => r.dmg / Math.max(1, r.actions || c.cost || 1));
  const cost = Math.max(1, c.cost);
  const fp = fervorPoints(set, c.id) / cost;
  const cb = row[0].steps[0].comboGain / cost;
  out.cards[c.id] = { rarity: c.rarity, cost: c.cost, perAction: per, fp, cb };
  md.push(`| ${c.id}${c.readsCombo || c.readsChain ? '*' : ''} | ${c.rarity} | ${c.cost} | ${per.map(r1).join(' | ')} | ${r1(fp)} | ${r1(cb)} |`);
}
md.push('');

// combo / chain readers
md.push(`### Combo and chain readers (damage per action; ${set.rules.mageLevels ? 'mage cards get the white and yellow bonuses' : 'mage cards get no fervor bonus'})`, '');
md.push('| card | context | none | white | yellow | red |', '|---|---|---|---|---|---|');
const readerRows = [
  ['steady_aim', [0, 10, 20].map((c) => ({ combo: c, label: `Combo ${c}` }))],
  ['arrowstorm', [0, 6, 12, 18].map((c) => ({ combo: c, label: `Combo ${c}` }))],
  ['thunderbolt', [0, 10, 20, 30].map((c) => ({ combo: c, label: `Combo ${c}` }))],
  ['discharge', [10, 20, 30].map((c) => ({ combo: c, label: `Combo ${c}` }))],
  ['heavens_wrath', [0, 10, 20, 30].map((c) => ({ combo: c, label: `Combo ${c}` }))],
  ['chain_lightning', [0, 1, 2, 3].map((k) => ({ chain: k, label: `chain ${k}` }))],
  ['static_charge', [1, 2, 3, 4].map((k) => ({ copies: { static_charge: k }, label: `${k} copies` }))],
  ['spark', [0, 2].map((k) => ({ chain: k, label: `chain ${k}` }))],
];
for (const [id, ctxs] of readerRows) {
  if (!set.cards[id]) continue;
  for (const ctx of ctxs) {
    const per = LV.map((_, L) => { const r = evSeq(set, [id], Object.assign({ level: L }, ctx)); return r.dmg / Math.max(1, r.actions); });
    const set0 = set.cards[id].isElfAttack || set.rules.mageLevels ? per : [per[0]];
    md.push(`| ${id} | ${ctx.label} | ${set0.map(r1).join(' | ')}${set0.length === 1 ? ' | (same) | | |' : ' |'}`);
  }
}
md.push('');

const need = set.rules.pointsToNext;
// level-up riders
md.push('### Level-up riders (the card itself raises the level)', '');
md.push('| card | start | damage | actions | per action |', '|---|---|---|---|---|');
for (const [id, label, st] of [
  ['pursuit', 'none, 2 progress (levels up)', { level: 0, prog: 2 }],
  ['pursuit', 'white, 2 progress (levels up)', { level: 1, prog: 2 }],
  ['pursuit', `yellow, ${need[2] - 4} progress (levels to red)`, { level: 2, prog: need[2] - 4 }],
  ['cleave', `none, ${need[0] - 2} progress (levels up, refund)`, { level: 0, prog: need[0] - 2 }],
  ['cleave', `yellow, ${need[2] - 2} progress (to red, refund)`, { level: 2, prog: need[2] - 2 }],
  ['cleave', 'yellow, 0 progress (no level-up)', { level: 2, prog: 0 }],
]) {
  if (!set.cards[id]) continue;
  const r = evSeq(set, [id], st);
  md.push(`| ${id} | ${label} | ${r1(r.dmg)} | ${r.actions} | ${r1(r.dmg / Math.max(1, r.actions))} |`);
}
md.push('');

// ---------- 2. supports in context ----------
md.push('## 2. Supports: damage they add, per action they cost', '');
md.push('Value = EV(with the support) - EV(without), divided by the support\'s cost (a 0-cost card shows the raw gain). Same start level for both.', '');
md.push('| support | context | none | white | yellow | red |', '|---|---|---|---|---|---|');
function supportRow(sup, withSeq, withoutSeq, label, extra = {}) {
  if (!set.cards[sup]) return;
  const vals = LV.map((_, L) => {
    const a = evSeq(set, withSeq, Object.assign({ level: L }, extra));
    const b = evSeq(set, withoutSeq, Object.assign({ level: L }, extra));
    const sc = Math.max(1, a.actions - b.actions);
    return (a.dmg - b.dmg) / (set.cards[sup].cost === 0 ? 1 : sc);
  });
  out.supports.push({ sup, label, vals });
  md.push(`| ${sup} | ${label} | ${vals.map(r1).join(' | ')} |`);
}
supportRow('updraft', ['updraft', 'slash'], ['slash'], 'before Slash');
supportRow('updraft', ['updraft', 'longshot'], ['longshot'], 'before Longshot');
supportRow('updraft', ['updraft', 'heavy_shot'], ['heavy_shot'], 'before Heavy Shot');
supportRow('updraft', ['updraft', 'blade_dance'], ['blade_dance'], 'before Blade Dance');
supportRow('gale', ['gale', 'slash'], ['slash'], 'own hits + before Slash');
supportRow('tailwind', ['tailwind', 'slash', 'slash', 'slash'], ['slash', 'slash', 'slash'], 'then 3 Slash');
supportRow('tailwind', ['tailwind', 'blade_dance', 'slash'], ['blade_dance', 'slash'], 'then Blade Dance, Slash');
supportRow('iai_slash', ['iai_slash', 'blade_dance', 'slash', 'slash', 'slash'], ['blade_dance', 'slash', 'slash'], 'Iai, Blade Dance (free), 3 Slash vs BD, 2 Slash (4 actions each)');
supportRow('iai_slash', ['iai_slash', 'cleave', 'slash', 'slash', 'slash'], ['cleave', 'slash', 'slash'], 'Iai, Cleave (free), 3 Slash vs Cleave, 2 Slash');
supportRow('iai_slash', ['iai_slash', 'slash', 'slash', 'slash', 'slash'], ['slash', 'slash', 'slash', 'slash'], 'Iai then 4 Slash vs 4 Slash');
supportRow('rune_of_many', ['rune_of_many', 'longshot'], ['longshot'], 'before Longshot, Combo 7 first', { combo: 7 });
supportRow('rune_of_many', ['rune_of_many', 'thunderbolt'], ['thunderbolt'], 'before Thunderbolt, Combo 13 first', { combo: 13 });
supportRow('rune_of_echo', ['rune_of_echo', 'heavy_shot'], ['heavy_shot'], 'before Heavy Shot, Combo 15', { combo: 15 });
supportRow('rune_of_echo', ['rune_of_echo', 'volley'], ['volley'], 'before Volley, Combo 30', { combo: 30 });
supportRow('gather_rune', ['gather_rune', 'thunderbolt'], ['thunderbolt'], '+5 Combo into Thunderbolt');
supportRow('gather_rune', ['gather_rune', 'discharge'], ['discharge'], '+5 Combo into Discharge', { combo: 10 });
supportRow('insight_rune', ['insight_rune', 'discharge'], ['discharge'], '+6 Combo into Discharge', { combo: 10 });
supportRow('tally_rune', ['volley', 'tally_rune', 'discharge'], ['volley', 'discharge'], 'after Volley (5 hits), into Discharge');
supportRow('tally_rune', ['volley', 'tally_rune', 'thunderbolt'], ['volley', 'thunderbolt'], 'after Volley (5 hits), into Thunderbolt');
supportRow('conductor', ['conductor', 'chain_lightning', 'chain_lightning', 'discharge'], ['chain_lightning', 'chain_lightning', 'chain_lightning', 'discharge'], 'Conductor CL CL Discharge vs CL CL CL Discharge');
md.push('');

// ---------- 3. Q6 grid: big single hits vs streams ----------
const VULN = set.cards.iai_slash ? set.cards.iai_slash.values.v : 0.5;
md.push('## 3. Single big hits against streams of hits (damage per action)', '');
md.push(`Columns: the start level. "+vuln" = Iai Slash's +${Math.round(100 * VULN)}% this turn. "+1 hit" = one Updraft/Gale/Tailwind hit on the card (its cost not counted here).`, '');
md.push('| card | kind | none | white | yellow | red | red +vuln | red +1 hit | fp/a |', '|---|---|---|---|---|---|---|---|---|');
const big = ['longshot', 'slash', 'heavy_shot', 'cleave', 'dragon_blade', 'cutting_wind'];
const stream = ['twin_shot', 'piercing_arrow', 'cross_slash', 'pursuit', 'afterimage', 'volley', 'blade_dance', 'storm_call'];
for (const id of big.concat(stream)) {
  if (!set.cards[id]) continue;
  const cost = Math.max(1, set.cards[id].cost);
  const per = LV.map((_, L) => evSeq(set, [id], { level: L }).dmg / cost);
  const vuln = evSeq(set, [id], { level: 3, vulnerable: VULN }).dmg / cost;
  const plus = set.cards[id].isElfAttack ? (evSeq(set, ['updraft', id], { level: 3 }).dmg) / cost : NaN;
  const fp = fervorPoints(set, id) / cost;
  out.grid.push({ id, per, vuln, plus, fp });
  md.push(`| ${id} | ${big.includes(id) ? 'big' : 'stream'} | ${per.map(r1).join(' | ')} | ${r1(vuln)} | ${Number.isNaN(plus) ? '-' : r1(plus)} | ${r1(fp)} |`);
}
md.push('');
md.push('Red multiplier over the same card at none (pure fervor effect): ' + big.concat(stream).filter((id) => set.cards[id] && set.cards[id].isElfAttack).map((id) => {
  const a = evSeq(set, [id], { level: 0 }).dmg; const b = evSeq(set, [id], { level: 3 }).dmg; return `${id} x${(b / a).toFixed(2)}`;
}).join(', ') + '.', '');

// ---------- 4. spike sequences ----------
md.push('## 4. Spike sequences (whole sequence EV)', '');
md.push('| sequence | start | damage | actions | per action |', '|---|---|---|---|---|');
const seqs = [
  [['iai_slash', 'cleave'], { level: 2 }, 'yellow'],
  [['iai_slash', 'cleave'], { level: 1 }, 'white'],
  [['iai_slash', 'dragon_blade'], { level: 2 }, 'yellow'],
  [['iai_slash', 'dragon_blade', 'slash', 'slash'], { level: 2 }, 'yellow'],
  [['iai_slash', 'blade_dance', 'slash', 'slash', 'slash'], { level: 2 }, 'yellow'],
  [['tailwind', 'blade_dance', 'blade_dance'], { level: 3 }, 'red'],
  [['tailwind', 'blade_dance', 'slash'], { level: 2 }, 'yellow'],
  [['updraft', 'heavy_shot', 'longshot'], { level: 3 }, 'red'],
  [['heavy_shot', 'heavy_shot'], { level: 3 }, 'red'],
  [['rune_of_echo', 'heavy_shot'], { level: 3, combo: 30 }, 'red, Combo 30'],
  [['afterimage', 'afterimage', 'slash', 'slash'], { level: 3 }, 'red'],
  [['cleave', 'cleave', 'slash'], { level: 2, prog: need[2] - 2 }, `yellow ${need[2] - 2}/${need[2]} (first Cleave tips red)`],
  [['blade_dance', 'cleave', 'cleave'], { level: 1, prog: 0 }, 'white'],
  [['spark', 'chain_lightning', 'chain_lightning', 'discharge'], {}, '-'],
  [['chain_lightning', 'chain_lightning', 'thunderbolt', 'discharge'], {}, '-'],
  [['conductor', 'chain_lightning', 'chain_lightning', 'discharge'], {}, '-'],
  [['conductor', 'spark', 'chain_lightning', 'chain_lightning', 'thunderbolt', 'discharge'], {}, '- (6 actions)'],
  [['chain_lightning', 'chain_lightning', 'heavens_wrath'], {}, '-'],
  [['conductor', 'chain_lightning', 'heavens_wrath'], {}, '-'],
  [['gather_rune', 'gather_rune', 'chain_lightning', 'chain_lightning', 'thunderbolt', 'discharge'], {}, '- (4 actions)'],
  [['volley', 'steady_aim', 'steady_aim'], {}, '-'],
  [['volley', 'arrowstorm'], {}, '-'],
  [['twin_shot', 'twin_shot', 'arrowstorm'], {}, '-'],
];
for (const [ids, st, label] of seqs) {
  if (!ids.every((id) => set.cards[id])) continue;
  const r = evSeq(set, ids, st);
  out.sequences.push({ ids, label, dmg: r.dmg, actions: r.actions });
  md.push(`| ${ids.join(' > ')} | ${label} | ${r1(r.dmg)} | ${r.actions} | ${r1(r.dmg / Math.max(1, r.actions))} |`);
}
md.push('');

// ---------- 5. rarity bands ----------
md.push('## 5. Rarity bands (attack cards, damage per action)', '');
md.push('Reference context per card: elf cards at white and at yellow (the levels most elf cards are played at outside sword decks); Combo readers at Combo 10; Chain Lightning at chain 1; mage cards have no level.', '');
md.push('| rarity | card | white | yellow | red |', '|---|---|---|---|---|');
const bandRows = [];
for (const c of attacks) {
  const ctx = c.readsCombo ? { combo: 10 } : c.readsChain ? { chain: 1 } : {};
  const per = [1, 2, 3].map((L) => { const r = evSeq(set, [c.id], Object.assign({ level: L }, ctx)); return r.dmg / Math.max(1, c.cost); });
  bandRows.push({ id: c.id, rarity: c.rarity, per, elf: c.isElfAttack });
}
for (const rar of ['common', 'uncommon', 'rare']) {
  for (const b of bandRows.filter((x) => x.rarity === rar)) md.push(`| ${rar} | ${b.id}${b.elf ? '' : ' (mage)'} | ${b.per.map(r1).join(' | ')} |`);
}
md.push('');
out.bands = bandRows;

fs.mkdirSync(path.join(__dirname, 'out'), { recursive: true });
fs.writeFileSync(path.join(__dirname, 'out', `ev_${variant}.md`), md.join('\n'));
fs.writeFileSync(path.join(__dirname, 'out', `ev_${variant}.json`), JSON.stringify(out, null, 1));
console.log(md.join('\n'));
