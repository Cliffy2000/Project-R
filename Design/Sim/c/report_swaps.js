'use strict';
// Q4 swap tests: node report_swaps.js [variant]. One copy of the deck's basic card (Longshot in the
// arrow / rune decks, Slash in sword_wind) replaced by the card under test; same seeds as the base
// deck (common random numbers), so the difference is mostly the card.
const fs = require('fs');
const path = require('path');
const variant = process.argv[2] || 'v1';
const OUT = path.join(__dirname, 'out');
const res = JSON.parse(fs.readFileSync(path.join(OUT, `swaps_${variant}.json`), 'utf8'));
const ev = JSON.parse(fs.readFileSync(path.join(OUT, `ev_${variant}.json`), 'utf8'));
const f0 = (x) => Math.round(x).toString();
const f1 = (x) => (Number.isFinite(x) ? x.toFixed(1) : '-');
const sgn = (x) => `${x >= 0 ? '+' : ''}${(100 * x).toFixed(1)}%`;
const base = {};
for (const r of res.filter((x) => x.key.startsWith('base|'))) { const [, d, p] = r.key.split('|'); base[`${d}|${p}`] = r; }
const rows = [];
for (const r of res.filter((x) => x.key.startsWith('swap|'))) {
  const [, d, swap, p] = r.key.split('|');
  const b = base[`${d}|${p}`];
  const m = r.meta;
  const c = r.cards[m.to] || { plays: 0, dmg: 0, actions: 0, perPlay: 0, playsPerWave: 0, redShare: 0 };
  // paired standard error: approximate from both sds and n (common seeds make it smaller in practice)
  const se = Math.sqrt((r.wave.sd ** 2 + b.wave.sd ** 2) / r.n);
  rows.push({ deck: d, player: p, swap, to: m.to, from: m.from, rarity: m.rarity, delta: r.wave.mean - b.wave.mean, rel: r.wave.mean / b.wave.mean - 1, se, plays: c.playsPerWave, perPlay: c.perPlay, perAction: c.dmg / Math.max(1, c.actions), redShare: c.redShare, wave: r.wave.mean });
}
const md = [];
md.push(`# Q4 swap tests (${variant})`, '');
md.push('Change in 3-turn wave damage when one basic card is replaced (n = 4000 waves each, common seeds; the rough standard error of a difference is shown). "dmg/action" is what the new card itself dealt per action spent on it in the swapped deck (0 for supports: their value shows up in other cards).', '');
for (const p of ['typical', 'casual', 'red']) {
  const rs = rows.filter((r) => r.player === p).sort((a, b) => a.deck.localeCompare(b.deck) || b.rel - a.rel);
  if (!rs.length) continue;
  md.push(`## ${p} player`, '');
  md.push('| deck | swap | rarity | wave delta | rel | +-se | plays/wave | dmg/action | at red |', '|---|---|---|---|---|---|---|---|---|');
  for (const r of rs) md.push(`| ${r.deck} | ${r.from} > ${r.to} | ${r.rarity} | ${r.delta >= 0 ? '+' : ''}${f0(r.delta)} | ${sgn(r.rel)} | ${f0(r.se)} | ${r.plays.toFixed(2)} | ${f1(r.perAction)} | ${Math.round(100 * r.redShare)}% |`);
  md.push('');
}
// bands (typical), per deck family
md.push('## Rarity bands (typical player, median relative change by host deck)', '');
const typ = rows.filter((r) => r.player === 'typical');
const band = {};
for (const d of [...new Set(typ.map((r) => r.deck))]) {
  band[d] = {};
  for (const rar of ['common', 'uncommon', 'rare']) {
    const xs = typ.filter((r) => r.deck === d && r.rarity === rar && r.to !== 'longshot' && r.to !== 'slash').map((r) => r.rel).sort((a, b) => a - b);
    band[d][rar] = xs.length ? xs[Math.floor(xs.length / 2)] : NaN;
  }
  md.push(`- ${d}: common ${sgn(band[d].common)}, uncommon ${sgn(band[d].uncommon)}, rare ${sgn(band[d].rare)}`);
}
md.push('');
// flags
md.push('## Flags (typical)', '');
const flags = [];
for (const r of typ) {
  const b = band[r.deck];
  if (r.rarity === 'common' && r.rel > 0.08) flags.push(`${r.to} (common) ${sgn(r.rel)} in ${r.deck}: above the uncommon band`);
  if (r.rarity !== 'common' && r.rel < Math.max(0, b.common)) flags.push(`${r.to} (${r.rarity}) ${sgn(r.rel)} in ${r.deck}: at or below the common band`);
  if (r.rel < -0.05) flags.push(`${r.to} (${r.rarity}) ${sgn(r.rel)} in ${r.deck}: worse than the basic card it replaces`);
  if (r.rel > 0.15) flags.push(`${r.to} (${r.rarity}) ${sgn(r.rel)} in ${r.deck}: very strong`);
}
md.push(...flags.map((x) => `- ${x}`), '');
fs.writeFileSync(path.join(OUT, `report_swaps_${variant}.md`), md.join('\n'));
fs.writeFileSync(path.join(OUT, `report_swaps_${variant}.json`), JSON.stringify({ rows, band }, null, 1));
console.log(md.join('\n'));
