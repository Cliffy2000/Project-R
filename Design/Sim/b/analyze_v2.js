// Tables for the v2 questions. usage:
//   node analyze_v2.js main <results file> <tag>      Q1-Q3 (+ Q5 kill turns) for a v2main-style run
//   node analyze_v2.js cards <results file> <tag>     Q4 swaps (eq, calibrated)
//   node analyze_v2.js builds <results file> <tag>    Q4 builds and spikes
// Writes results/tables_<file>.md and prints it.
'use strict';
const fs = require('fs');
const path = require('path');
const S = require('./sim');
const E = require('./engine');
const [kind, file, tag] = process.argv.slice(2);
const R = JSON.parse(fs.readFileSync(path.join(__dirname, 'results', file + '.json'), 'utf8')).filter((r) => r.name);
const by = {}; for (const r of R) by[r.name] = r;
const { defs } = E.loadCardDefs('draft', null, 'v2');
const f0 = (x) => (x == null || Number.isNaN(x) ? '-' : Math.round(x).toString());
const f1 = (x) => (x == null ? '-' : x.toFixed(1));
const f2 = (x) => (x == null ? '-' : x.toFixed(2));
const pc = (x) => (x == null ? '-' : Math.round(100 * x) + '%');
const mean = (a) => a.reduce((x, y) => x + y, 0) / a.length;
const pct = (a, q) => { const s = a.slice().sort((x, y) => x - y); return s[Math.min(s.length - 1, Math.floor(q * s.length))]; };
let out = '';
const line = (s = '') => (out += s + '\n');
const labels = [...new Set(R.map((r) => r.name.split('|')[1]))];

if (kind === 'main') {
  line(`## Q1 per-turn damage (${tag})`);
  line('| deck | policy | T1 mean [p10 / p50 / p90] | T2 | T3 | wave | share of turns < 150 / > 500 |');
  line('|---|---|---|---|---|---|---|');
  for (const d of labels) for (const p of ['planner', 'naive']) {
    const w = by[`${tag}|${d}|${p}|wave`]; if (!w) continue;
    const cell = (t) => { const a = w.dmg.map((x) => x[t]); return `${f0(mean(a))} [${f0(pct(a, 0.1))} / ${f0(pct(a, 0.5))} / ${f0(pct(a, 0.9))}]`; };
    const all = w.dmg.flat();
    line(`| ${d} | ${p} | ${cell(0)} | ${cell(1)} | ${cell(2)} | ${f0(w.summary.wave3Mean)} | ${pc(all.filter((x) => x < 150).length / all.length)} / ${pc(all.filter((x) => x > 500).length / all.length)} |`);
  }
  line();
  line('Boss (10 turns), mean damage per turn, turn 1 to 10, then the per-turn mean and [p10 / p90] over all boss turns:');
  line('| deck | policy | turns 1..10 | mean [p10 / p90] |');
  line('|---|---|---|---|');
  for (const d of labels) for (const p of ['planner', 'naive']) {
    const b = by[`${tag}|${d}|${p}|boss`]; if (!b) continue;
    const ramp = []; for (let t = 0; t < 10; t++) ramp.push(f0(mean(b.dmg.map((x) => x[t]))));
    const all = b.dmg.flat();
    line(`| ${d} | ${p} | ${ramp.join(' ')} | ${f0(mean(all))} [${f0(pct(all, 0.1))} / ${f0(pct(all, 0.9))}] |`);
  }

  line();
  line(`## Q2 fervor (${tag})`);
  line('First turn the gauge reaches yellow / red (share of 3-turn waves: T1 / T2 / T3 / never); start-of-turn points (0-5 none, 6-11 white, 12-19 yellow); red per wave.');
  line('| deck | policy | first yellow T1/T2/T3/never | first red T1/T2/T3/never | mean start points T1/T2/T3 | red reached / red plays / wasted per wave | waste rate | boss: red plays per turn, wasted per turn |');
  line('|---|---|---|---|---|---|---|---|');
  for (const d of labels) for (const p of ['planner', 'naive']) {
    const w = by[`${tag}|${d}|${p}|wave`], b = by[`${tag}|${d}|${p}|boss`]; if (!w) continue;
    const first = (pred) => { const c = [0, 0, 0, 0]; w.maxl.forEach((m, i) => { let k = 3; for (let t = 0; t < 3; t++) if (pred(w, i, t)) { k = t; break; } c[k]++; }); return c.map((x) => Math.round(100 * x / w.N)).join('/'); };
    const fy = first((r, i, t) => r.maxl[i][t] >= 2);
    const fr = first((r, i, t) => r.rreach[i][t] > 0);
    const sp = [0, 1, 2].map((t) => f1(mean(w.pts.map((x) => x[t])))).join(' / ');
    const sum = (a) => mean(a.map((x) => x.reduce((u, v) => u + v, 0)));
    const reach = sum(w.rreach), plays = sum(w.rplay), waste = sum(w.rwaste);
    const bp = b ? `${f2(mean(b.rplay.flat()))}, ${f2(mean(b.rwaste.flat()))}` : '-';
    line(`| ${d} | ${p} | ${fy} | ${fr} | ${sp} | ${f2(reach)} / ${f2(plays)} / ${f2(waste)} | ${reach ? pc(waste / reach) : '-'} | ${bp} |`);
  }

  line();
  line(`## Q3 cards in the starters (${tag}, 3-turn waves)`);
  line('plays = per wave; dmg/act = damage per action spent; by level = damage per play at none / white / yellow / red (plays at that level per wave in brackets).');
  for (const d of labels) for (const p of ['planner', 'naive']) {
    const w = by[`${tag}|${d}|${p}|wave`]; if (!w) continue;
    line();
    line(`**${d}, ${p}**`);
    line('| card | copies | plays | dmg/act | share of wave | none | white | yellow | red |');
    line('|---|---|---|---|---|---|---|---|---|');
    for (const c of w.cardStats.slice().sort((a, b) => b.dmg - a.dmg)) {
      const lv = [0, 1, 2, 3].map((l) => (c.playsLvl[l] > 0.005 ? `${f0(c.dmgLvl[l] / c.playsLvl[l])} (${f2(c.playsLvl[l])})` : '-'));
      line(`| ${c.id} | ${c.copies} | ${f2(c.plays)} | ${c.act > 0.005 ? f0(c.dmg / c.act) : '-'} | ${pc(c.dmg / w.summary.wave3Mean)} | ${lv.join(' | ')} |`);
    }
  }
}

if (kind === 'cards') {
  line(`## Q4 single swaps (${tag}): one copy of the plain card (Longshot / Slash) replaced; planner, 3-turn waves`);
  line('eq = the damage that plain card would need for the same wave total (calibrated with the plain card at -10/+10/+20).');
  for (const deck of ['arrow_lightning', 'rune_lightning', 'sword_wind']) {
    const rows = R.filter((r) => r.name.split('|')[1] === deck);
    const base = rows.find((r) => r.name.endsWith('|base')); if (!base) continue;
    const ref = rows.find((r) => r.cfg.ref) && rows.find((r) => r.cfg.ref).cfg.ref;
    const d0 = rows.find((r) => r.cfg.cal) ? rows.find((r) => r.cfg.cal).cfg.synth[0].values.d - rows.find((r) => r.cfg.cal).cfg.dd : 0;
    const pts = [[0, 0]].concat(rows.filter((r) => r.cfg.cal).map((r) => [r.cfg.dd, r.summary.wave3Mean - base.summary.wave3Mean])).sort((a, b) => a[0] - b[0]);
    const inv = (delta) => { let i = 0; while (i < pts.length - 2 && delta > pts[i + 1][1]) i++; const [x0, y0] = pts[i], [x1, y1] = pts[i + 1]; return x0 + (delta - y0) * (x1 - x0) / (y1 - y0); };
    const ex = base.exp.flat();
    line();
    line(`### ${deck}: base wave ${f0(base.summary.wave3Mean)} (per turn ${f0(base.summary.perTurnMean)}); plain ${ref} ${d0}; calibration ${pts.map(([x, y]) => (x > 0 ? '+' : '') + x + ':' + f0(y)).join(' ')}`);
    line('| card | rarity | cost | wave delta | delta % | plays/wave | eq | max turn | turns > 500 |');
    line('|---|---|---|---|---|---|---|---|---|');
    const list = rows.filter((r) => !r.name.endsWith('|base') && !r.cfg.cal).map((r) => {
      const x = r.cfg.test, st = r.cardStats.find((c) => c.id === x), bs = base.cardStats.find((c) => c.id === x);
      const delta = r.summary.wave3Mean - base.summary.wave3Mean;
      const e2 = r.exp.flat();
      return { x, delta, plays: st.plays - (bs ? bs.plays : 0), eq: d0 + inv(delta), max: Math.max(...e2), over: e2.filter((v) => v > 500).length / e2.length };
    }).sort((a, b) => b.delta - a.delta);
    for (const o of list) line(`| ${o.x} | ${defs[o.x].rarity} | ${defs[o.x].cost} | ${f0(o.delta)} | ${(100 * o.delta / base.summary.wave3Mean).toFixed(1)}% | ${f2(o.plays)} | ${f0(o.eq)} | ${f0(o.max)} | ${pc(o.over)} |`);
    line(`(base max turn ${f0(Math.max(...ex))}, turns > 500: ${pc(ex.filter((v) => v > 500).length / ex.length)})`);
  }
}

if (kind === 'builds') {
  line(`## Q4 builds (${tag}): cards added to the starter`);
  line('| build | planner T1/T2/T3 | planner turn [p10/p50/p90] | naive turn | boss turn (planner) | p99 turn | max turn | turns > 500 | best turn line |');
  line('|---|---|---|---|---|---|---|---|---|');
  for (const d of labels) {
    const w = by[`${tag}|${d}|planner|wave`], n = by[`${tag}|${d}|naive|wave`], b = by[`${tag}|${d}|planner|boss`]; if (!w) continue;
    const all = w.dmg.flat(), ex = w.exp.flat().slice().sort((x, y) => x - y);
    line(`| ${d} | ${w.summary.perTurn.map((t) => f0(t.mean)).join(' / ')} | ${f0(mean(all))} [${f0(pct(all, 0.1))}/${f0(pct(all, 0.5))}/${f0(pct(all, 0.9))}] | ${n ? f0(n.summary.perTurnMean) : '-'} | ${b ? f0(b.summary.perTurnMean) : '-'} | ${f0(ex[Math.floor(0.99 * ex.length)])} | ${f0(ex[ex.length - 1])} | ${pc(ex.filter((x) => x > 500).length / ex.length)} | ${w.top[0].line} (${w.top[0].exp}) |`);
  }
}

fs.writeFileSync(path.join(__dirname, 'results', `tables_${file}.md`), out);
console.log(out);
