'use strict';
// Q7 altered decks and spikes: node report_altered.js [variant]
const fs = require('fs');
const path = require('path');
const variant = process.argv[2] || 'v1';
const OUT = path.join(__dirname, 'out');
const res = JSON.parse(fs.readFileSync(path.join(OUT, `altered_${variant}.json`), 'utf8'));
const get = (k) => res.find((r) => r.key === k);
const f0 = (x) => (Number.isFinite(x) ? Math.round(x).toString() : '-');
const f2 = (x) => (Number.isFinite(x) ? x.toFixed(2) : '-');
const sgn = (x) => `${x >= 0 ? '+' : ''}${Math.round(100 * x)}%`;
const names = [...new Set(res.map((r) => r.meta.name))];
const baseOf = (name) => (name.startsWith('sword') ? 'sword_wind' : name.startsWith('rune') ? 'rune_lightning' : 'arrow_lightning');
const md = [];
md.push(`# Q7 altered decks and spikes (${variant})`, '');
md.push('Cards are added to the 15-card starter (16-18 cards), except lightning_heavy (arrow_lightning with 2 Longshot -> Chain Lightning, Twin Shot -> Storm Call, plus Conductor and Discharge). "turn p99 / max": the 99th percentile and the largest single turn over all turns of the normal waves and the 10-turn boss fights. "best card": the largest single card play seen.', '');
for (const p of ['typical', 'red', 'expert']) {
  md.push(`## ${p}`, '');
  md.push('| deck | wave | vs starter | boss 10t | turn mean | turn p90 | turn p99 | turn max | turns >= 500 / 1000 | best card | refunds/wave | Dragon returns/wave |', '|---|---|---|---|---|---|---|---|---|---|---|---|');
  for (const name of names) {
    const w = get(`alt|${name}|${p}|wave`); const b = get(`alt|${name}|${p}|boss`);
    if (!w) continue;
    const base = get(`alt|${baseOf(name)}|${p}|wave`);
    const p99 = Math.max(w.turnAll.p99, b.turnAll.p99);
    const mx = Math.max(w.turnAll.max, b.turnAll.max);
    const bc = w.maxCard.dmg >= b.maxCard.dmg ? w.maxCard : b.maxCard;
    const ov = (th) => (w.turnOver && b.turnOver ? `${(100 * (w.turnOver[th] * w.n * 3 + b.turnOver[th] * b.n * 10) / (w.n * 3 + b.n * 10)).toFixed(1)}%` : '-');
    md.push(`| ${name} | ${f0(w.wave.mean)} | ${name === baseOf(name) ? '-' : sgn(w.wave.mean / base.wave.mean - 1)} | ${f0(b.total.mean)} | ${f0(w.turnAll.mean)} | ${f0(w.turnAll.p90)} | ${f0(p99)} | ${f0(mx)} | ${ov(500)} / ${ov(1000)} | ${bc.id} ${f0(bc.dmg)} | ${f2(w.refunds)} | ${f2(w.dragonReturned)} |`);
  }
  md.push('');
}
// spike cards: per-card max and average at red
md.push('## Spike cards (typical, normal waves): average and largest play', '');
md.push('| deck | card | plays/wave | dmg/play | max play | share at red |', '|---|---|---|---|---|---|');
const spike = ['cleave', 'dragon_blade', 'afterimage', 'blade_dance', 'discharge', 'heavens_wrath', 'heavy_shot', 'arrowstorm', 'thunderbolt', 'storm_call'];
for (const name of names) {
  const w = get(`alt|${name}|typical|wave`);
  for (const id of spike) {
    const c = w.cards[id];
    if (!c) continue;
    md.push(`| ${name} | ${id} | ${f2(c.playsPerWave)} | ${f0(c.perPlay)} | ${c.max} | ${Math.round(100 * c.redShare)}% |`);
  }
}
md.push('');
fs.writeFileSync(path.join(OUT, `report_altered_${variant}.md`), md.join('\n'));
console.log(md.join('\n'));
