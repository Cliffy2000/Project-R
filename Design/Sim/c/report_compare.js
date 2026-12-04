'use strict';
// Q8: the draft as written against a changed version. node report_compare.js [from] [to]
const fs = require('fs');
const path = require('path');
const from = process.argv[2] || 'v1';
const to = process.argv[3] || 'v2';
const OUT = path.join(__dirname, 'out');
const load = (v) => JSON.parse(fs.readFileSync(path.join(OUT, `base_${v}.json`), 'utf8'));
const A = load(from);
const B = load(to);
const get = (R, v, k) => R.find((r) => r.key === `${v}|${k}`);
const f0 = (x) => (Number.isFinite(x) ? Math.round(x).toString() : '-');
const f2 = (x) => (Number.isFinite(x) ? x.toFixed(2) : '-');
const pct = (x) => `${Math.round(100 * x)}%`;
const DRAFT = ['arrow_lightning', 'rune_lightning', 'sword_wind'];
const md = [];
md.push(`# ${from} against ${to}`, '');
md.push('Per deck and player: 3-turn wave mean (T1/T2/T3), 10-turn boss total, red reached by turn 3 (share of waves), red turns vs other turns (turns 2+, damage ratio).', '');
md.push(`| deck | player | ${from} wave (T1/T2/T3) | ${to} wave (T1/T2/T3) | ${from} boss | ${to} boss | ${from} red by T3 | ${to} red by T3 | ${to} red-turn ratio |`, '|---|---|---|---|---|---|---|---|---|');
const ratio = (r) => (r.rt && r.rt.redN && r.rt.nonN ? (r.rt.redSum / r.rt.redN) / (r.rt.nonSum / r.rt.nonN) : NaN);
for (const d of DRAFT) for (const p of ['casual', 'typical', 'red', 'expert']) {
  const a = get(A, from, `${d}|${p}|wave`); const b = get(B, to, `${d}|${p}|wave`);
  const ab = get(A, from, `${d}|${p}|boss`); const bb = get(B, to, `${d}|${p}|boss`);
  if (!a || !b) continue;
  const r3 = (x) => x.firstRed.slice(0, 3).reduce((s, v) => s + v, 0);
  md.push(`| ${d} | ${p} | ${f0(a.wave.mean)} (${a.perTurn.map((t) => f0(t.mean)).join('/')}) | ${f0(b.wave.mean)} (${b.perTurn.map((t) => f0(t.mean)).join('/')}) | ${f0(ab.total.mean)} | ${f0(bb.total.mean)} | ${pct(r3(a))} | ${pct(r3(b))} | ${f2(ratio(b))} |`);
}
md.push('');
md.push('Spread between the three starters (max/min - 1):', '');
md.push(`| player | ${from} wave | ${to} wave | ${from} boss | ${to} boss |`, '|---|---|---|---|---|');
for (const p of ['casual', 'typical', 'red', 'expert']) {
  const sp = (R, v, kind) => { const xs = DRAFT.map((d) => get(R, v, `${d}|${p}|${kind}`)).map((r) => (kind === 'wave' ? r.wave.mean : r.total.mean)); return Math.max(...xs) / Math.min(...xs) - 1; };
  md.push(`| ${p} | ${pct(sp(A, from, 'wave'))} | ${pct(sp(B, to, 'wave'))} | ${pct(sp(A, from, 'boss'))} | ${pct(sp(B, to, 'boss'))} |`);
}
md.push('');
fs.writeFileSync(path.join(OUT, `compare_${from}_${to}.md`), md.join('\n'));
console.log(md.join('\n'));
