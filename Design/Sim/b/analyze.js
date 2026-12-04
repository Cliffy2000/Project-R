// Turns results/*.json into the tables used in REPORT.md (written to results/tables_<exp>.md).
// usage: node analyze.js main|cards|altered|<other> [scale]
'use strict';
const fs = require('fs');
const path = require('path');
const S = require('./sim');

const exp = process.argv[2] || 'main';
const R = JSON.parse(fs.readFileSync(path.join(__dirname, 'results', exp + '.json'), 'utf8'));
const by = {}; for (const r of R) by[r.name] = r;
const f0 = (x) => (x == null ? '-' : Math.round(x).toString());
const f1 = (x) => (x == null ? '-' : x.toFixed(1));
const pc = (x) => (x == null ? '-' : Math.round(100 * x) + '%');
const LIVE_HP = { wave: [100, 150, 175, 200], boss: [400, 500] };
let out = '';
const line = (s = '') => (out += s + '\n');
const roundHp = (x) => Math.round(x / 10) * 10;

function waveMean(name) { const r = by[name]; return r ? r.summary.wave3Mean : null; }
function bossMean(name) { const r = by[name]; return r ? r.summary.totalMean : null; }

const TA = process.argv[3] || 'draft', TB = process.argv[4] || 'draftB';
if (exp !== 'main' && exp === 'final') { for (const r of JSON.parse(fs.readFileSync(path.join(__dirname, 'results', 'main.json'), 'utf8'))) if (r.name && r.name.startsWith('live|')) by[r.name] = r; }
if (exp === 'main' || exp === 'final') {
  // ---------- Q1 ----------
  line('## Q1 baseline (live rules, live starters)');
  line('| deck | policy | turn 1 | turn 2 | turn 3 | per turn | 3-turn wave (sd) | boss 10 turns |');
  line('|---|---|---|---|---|---|---|---|');
  for (const d of ['arrow-lightning', 'rune-lightning']) for (const p of ['planner', 'planner-nd', 'naive']) {
    const w = by[`live|${d}|${p}|wave`], b = by[`live|${d}|${p}|boss`];
    if (!w) continue;
    const t = w.summary.perTurn;
    line(`| ${d} | ${p} | ${f0(t[0].mean)} | ${f0(t[1].mean)} | ${f0(t[2].mean)} | ${f0(w.summary.perTurnMean)} | ${f0(w.summary.wave3Mean)} (${f0(w.summary.wave3Sd)}) | ${b ? f0(b.summary.totalMean) : '-'} |`);
  }
  const liveP = (waveMean('live|arrow-lightning|planner|wave') + waveMean('live|rune-lightning|planner|wave')) / 2;
  const liveN = (waveMean('live|arrow-lightning|naive|wave') + waveMean('live|rune-lightning|naive|wave')) / 2;
  const draftP = ['arrow_lightning', 'rune_lightning', 'sword_wind'].map((d) => waveMean(`${TA}|${d}|planner|wave`));
  const draftN = ['arrow_lightning', 'rune_lightning', 'sword_wind'].map((d) => waveMean(`${TA}|${d}|naive|wave`));
  const avg = (a) => a.reduce((x, y) => x + y, 0) / a.length;
  const liveBP = (bossMean('live|arrow-lightning|planner|boss') + bossMean('live|rune-lightning|planner|boss')) / 2;
  const draftBP = ['arrow_lightning', 'rune_lightning', 'sword_wind'].map((d) => bossMean(`${TA}|${d}|planner|boss`));
  line();
  line(`Live mean 3-turn wave: planner ${f0(liveP)}, naive ${f0(liveN)}. Live mean boss (10 turns): planner ${f0(liveBP)}.`);
  line(`Draft 3-turn wave (planner): ${draftP.map(f0).join(' / ')} (arrow / rune / sword); naive ${draftN.map(f0).join(' / ')}.`);
  line(`Scale (planner, all three draft decks): ${(avg(draftP) / liveP).toFixed(2)}; arrow+rune only: ${(avg(draftP.slice(0, 2)) / liveP).toFixed(2)}; naive all three: ${(avg(draftN) / liveN).toFixed(2)}.`);
  line(`Boss scale (planner, 10 turns): all three ${(avg(draftBP) / liveBP).toFixed(2)}; arrow+rune ${(avg(draftBP.slice(0, 2)) / liveBP).toFixed(2)}.`);
  // per-deck kill turns on live HP under live rules
  line();
  line('Live starters vs live HP (clear rate / mean kill turn):');
  line('| deck | policy | 100 | 150 | 175 | 200 | boss 400 | boss 500 |');
  line('|---|---|---|---|---|---|---|---|');
  for (const d of ['arrow-lightning', 'rune-lightning']) for (const p of ['planner', 'naive']) {
    const w = by[`live|${d}|${p}|wave`], b = by[`live|${d}|${p}|boss`];
    const cells = LIVE_HP.wave.map((hp) => { const k = S.killStats(w, hp); return `${pc(k.clear)} / ${f1(k.meanTurns)}`; })
      .concat(LIVE_HP.boss.map((hp) => { const k = S.killStats(b, hp); return `${pc(k.clear)} / ${f1(k.meanTurns)}`; }));
    line(`| ${d} | ${p} | ${cells.join(' | ')} |`);
  }

  // ---------- Q2 ----------
  const scale = +process.argv[5] || +(avg(draftP) / liveP).toFixed(2);
  line();
  line(`## Q2 draft starters (scale used for HP: ${scale})`);
  for (const tag of [TA, TB]) {
    line();
    line(`### ${tag === TA ? 'default red' : 'red variant B'} (${tag})`);
    line('| deck | policy | turn 1 mean (sd) [p10-p90] | turn 2 | turn 3 | 3-turn wave | start lvl t2 (n/w/y) | start lvl t3 | red t1/t2/t3 | first red t1/t2/t3/never | boss 10t |');
    line('|---|---|---|---|---|---|---|---|---|---|---|');
    for (const d of ['arrow_lightning', 'rune_lightning', 'sword_wind']) for (const p of ['planner', 'planner-nd', 'naive']) {
      const w = by[`${tag}|${d}|${p}|wave`], b = by[`${tag}|${d}|${p}|boss`];
      if (!w) continue;
      const t = w.summary.perTurn;
      const cell = (x) => `${f0(x.mean)} (${f0(x.sd)}) [${f0(x.p10)}-${f0(x.p90)}]`;
      const lv = (x) => x.lvlStart.map((v) => Math.round(100 * v)).join('/');
      const fr = w.summary.firstRed.map((v) => Math.round(100 * v)).join('/');
      line(`| ${d} | ${p} | ${cell(t[0])} | ${cell(t[1])} | ${cell(t[2])} | ${f0(w.summary.wave3Mean)} | ${lv(t[1])} | ${lv(t[2])} | ${t.map((x) => pc(x.redRate)).join('/')} | ${fr} | ${b ? f0(b.summary.totalMean) : '-'} |`);
    }
    line();
    line(`Clear rate / mean kill turn vs HP scaled by ${scale}:`);
    const hpW = LIVE_HP.wave.map((h) => roundHp(h * scale)), hpB = LIVE_HP.boss.map((h) => roundHp(h * scale));
    line(`| deck | policy | ${hpW.join(' | ')} | boss ${hpB.join(' | boss ')} |`);
    line('|---|---|' + hpW.map(() => '---|').join('') + hpB.map(() => '---|').join(''));
    for (const d of ['arrow_lightning', 'rune_lightning', 'sword_wind']) for (const p of ['planner', 'naive']) {
      const w = by[`${tag}|${d}|${p}|wave`], b = by[`${tag}|${d}|${p}|boss`];
      if (!w) continue;
      const cells = hpW.map((hp) => { const k = S.killStats(w, hp); return `${pc(k.clear)} / ${f1(k.meanTurns)}`; })
        .concat(hpB.map((hp) => { const k = S.killStats(b, hp); return `${pc(k.clear)} / ${f1(k.meanTurns)}`; }));
      line(`| ${d} | ${p} | ${cells.join(' | ')} |`);
    }
  }
  // ---------- Q3 / Q5 ----------
  line();
  line('## Q3 parity and skill gap; Q5 red variants');
  line('| deck | default planner | default naive | gap (planner/naive) | planner w/o discards | B planner | B naive | default/B (planner) | boss default | boss B |');
  line('|---|---|---|---|---|---|---|---|---|---|');
  for (const d of ['arrow_lightning', 'rune_lightning', 'sword_wind']) {
    const a = waveMean(`${TA}|${d}|planner|wave`), n = waveMean(`${TA}|${d}|naive|wave`), nd = waveMean(`${TA}|${d}|planner-nd|wave`);
    const bp = waveMean(`${TB}|${d}|planner|wave`), bn = waveMean(`${TB}|${d}|naive|wave`);
    line(`| ${d} | ${f0(a)} | ${f0(n)} | ${(a / n).toFixed(2)} | ${f0(nd)} | ${f0(bp)} | ${f0(bn)} | ${(a / bp).toFixed(2)} | ${f0(bossMean(`${TA}|${d}|planner|boss`))} | ${f0(bossMean(`${TB}|${d}|planner|boss`))} |`);
  }
  for (const d of ['arrow-lightning', 'rune-lightning']) {
    const a = waveMean(`live|${d}|planner|wave`), n = waveMean(`live|${d}|naive|wave`);
    line(`| live ${d} | ${f0(a)} | ${f0(n)} | ${(a / n).toFixed(2)} | ${f0(waveMean(`live|${d}|planner-nd|wave`))} | | | | ${f0(bossMean(`live|${d}|planner|boss`))} | |`);
  }
  // Top turns
  line();
  line('## Best turns found (planner)');
  for (const r of R) {
    if (!r.name || !r.name.includes('|planner|')) continue;
    const ex = r.exp.flat(); ex.sort((a, b) => a - b);
    const m = ex.reduce((a, b) => a + b, 0) / ex.length;
    const p99 = ex[Math.floor(0.99 * ex.length)];
    const over2 = ex.filter((x) => x > 2 * m).length / ex.length;
    line(`- ${r.name}: mean turn ${f0(m)}, p99 ${f0(p99)}, max ${f0(ex[ex.length - 1])}, turns > 2x mean ${pc(over2)}. Best: ${r.top[0].exp} (${r.top[0].line}, turn ${r.top[0].turn}, start lvl ${r.top[0].lvlStart})`);
  }
  line();
  line('## Value tables (V.L[k] = [none, white, yellow] carried value with k turns left; H per carried hit; C per carried free sword card)');
  const seen = new Set();
  for (const r of R) { if (!r.V || seen.has(r.name.split('|').slice(0, 2).join('|'))) continue; seen.add(r.name.split('|').slice(0, 2).join('|')); line(`- ${r.name.split('|').slice(0, 2).join('|')}: L ${JSON.stringify(r.V.L.map((a) => a.map(Math.round)))} H ${JSON.stringify(r.V.H.map(Math.round))} C ${JSON.stringify(r.V.C.map(Math.round))}`); }
  line();
  line('## Card play stats (planner, 3-turn waves): plays per wave, damage per play');
  for (const r of R) {
    if (!r.name || !r.name.endsWith('|planner|wave')) continue;
    line(`- ${r.name}: ` + r.cardStats.map((c) => `${c.id} ${c.plays.toFixed(2)}x ${f0(c.dmg / Math.max(1e-9, c.plays))}`).join(', '));
  }
}

if (exp.startsWith('cards')) {
  const X = require('./experiments');
  const calFile = path.join(__dirname, 'results', exp.replace('cards', 'cardscal') + '.json');
  const CAL = fs.existsSync(calFile) ? JSON.parse(fs.readFileSync(calFile, 'utf8')) : [];
  const { defs } = require('./engine').loadCardDefs('draft');
  line('## Q4 card values (one copy of the reference card swapped for the card under test; planner; 3-turn waves)');
  line('eq = the damage a copy of the reference card would need to give the same wave total (calibrated by swapping in the reference with -10/+10/+20 damage);');
  line('eq/act divides by the cost (0-cost cards: per card).');
  for (const deck of X.DRAFT) {
    const tagged = R.filter((r) => r.name && r.name.split('|')[1] === deck);
    const base = tagged.find((r) => r.name.endsWith('|base'));
    if (!base) continue;
    const ref = X.REF[deck];
    const pts = [[0, 0]].concat(CAL.filter((r) => r.name.split('|')[1] === deck).map((r) => [r.cfg.dd, r.summary.wave3Mean - base.summary.wave3Mean])).sort((a, b) => a[0] - b[0]);
    const d0 = (base.cfg.patches && base.cfg.patches[ref] && base.cfg.patches[ref].values && base.cfg.patches[ref].values.d) || defs[ref].values.d;
    const inv = (delta) => { // piecewise-linear inverse of the calibration curve, extrapolated at both ends
      let i = 0; while (i < pts.length - 2 && delta > pts[i + 1][1]) i++;
      const [x0, y0] = pts[i], [x1, y1] = pts[i + 1];
      return x0 + (delta - y0) * (x1 - x0) / (y1 - y0);
    };
    const se = base.summary.wave3Sd / Math.sqrt(base.N) * Math.SQRT2;
    line();
    line(`### ${deck} (base wave ${f0(base.summary.wave3Mean)}; reference ${ref} ${d0}; calibration ${pts.map(([x, y]) => (x >= 0 ? '+' : '') + x + ':' + f0(y)).join(' ')}; delta SE about ${f0(se)})`);
    line('| card | rarity | cost | wave delta | delta % | extra plays/wave | eq | eq/act |');
    line('|---|---|---|---|---|---|---|---|');
    const rows = [];
    for (const r of tagged) {
      if (r.name.endsWith('|base') || !r.cfg.test || CAL.some((c) => c.name === r.name)) continue;
      const x = r.cfg.test;
      if (!defs[x]) continue;
      const st = r.cardStats.find((c) => c.id === x);
      const bst = base.cardStats.find((c) => c.id === x);
      const delta = r.summary.wave3Mean - base.summary.wave3Mean;
      const eq = pts.length > 1 ? d0 + inv(delta) : null;
      const cost = (r.cfg.patches && r.cfg.patches[x] && r.cfg.patches[x].cost) ?? defs[x].cost;
      rows.push({ x, delta, pct: delta / base.summary.wave3Mean, plays: st.plays - (bst ? bst.plays : 0), eq, per: eq == null ? null : eq / Math.max(1, cost), cost });
    }
    rows.sort((a, b) => b.delta - a.delta);
    for (const o of rows) line(`| ${o.x} | ${defs[o.x].rarity} | ${o.cost} | ${f0(o.delta)} | ${(100 * o.pct).toFixed(1)}% | ${o.plays.toFixed(2)} | ${f0(o.eq)} | ${f0(o.per)} |`);
  }
}

if (exp.startsWith('altered') || exp.startsWith('rec')) {
  line(`## ${exp}`);
  line('| config | policy | turn 1 | turn 2 | turn 3 | 3-turn wave | naive wave | gap | boss 10t | red t1/t2/t3 | p99 turn | max turn | best line |');
  line('|---|---|---|---|---|---|---|---|---|---|---|---|---|');
  const names = [...new Set(R.filter((r) => r.name).map((r) => r.name.split('|').slice(0, 2).join('|')))];
  for (const nm of names) {
    const w = by[`${nm}|planner|wave`], n = by[`${nm}|naive|wave`], b = by[`${nm}|planner|boss`];
    if (!w) continue;
    const t = w.summary.perTurn;
    const ex = w.exp.flat().sort((a, b2) => a - b2);
    line(`| ${nm} | planner | ${t.map((x) => f0(x.mean)).join(' | ')} | ${f0(w.summary.wave3Mean)} | ${n ? f0(n.summary.wave3Mean) : '-'} | ${n ? (w.summary.wave3Mean / n.summary.wave3Mean).toFixed(2) : '-'} | ${b ? f0(b.summary.totalMean) : '-'} | ${t.map((x) => pc(x.redRate)).join('/')} | ${f0(ex[Math.floor(0.99 * ex.length)])} | ${f0(ex[ex.length - 1])} | ${w.top[0].line} |`);
  }
}

if (exp !== 'main' && !exp.startsWith('cards') && !exp.startsWith('altered')) {
  line(`## ${exp}: 3-turn wave means (planner / naive), spread = max/min - 1 across the three starters`);
  line('| candidate | arrow P | rune P | sword P | spread P | arrow N | rune N | sword N | spread N | gap a/r/s | red t3 a/r/s (P) | boss P a/r/s |');
  line('|---|---|---|---|---|---|---|---|---|---|---|---|');
  const cands = [...new Set(R.filter((r) => r.name).map((r) => r.name.split('|')[0]))];
  const D = ['arrow_lightning', 'rune_lightning', 'sword_wind'];
  for (const c of cands) {
    const P = D.map((d) => by[`${c}|${d}|planner|wave`]), N = D.map((d) => by[`${c}|${d}|naive|wave`]), B = D.map((d) => by[`${c}|${d}|planner|boss`]);
    const pm = P.map((r) => (r ? r.summary.wave3Mean : null)), nm = N.map((r) => (r ? r.summary.wave3Mean : null));
    const spread = (a) => (a.every((x) => x) ? (Math.max(...a) / Math.min(...a) - 1) : null);
    line(`| ${c} | ${pm.map(f0).join(' | ')} | ${spread(pm) == null ? '-' : pc(spread(pm))} | ${nm.map(f0).join(' | ')} | ${spread(nm) == null ? '-' : pc(spread(nm))} | ${pm.map((x, i) => (x && nm[i] ? (x / nm[i]).toFixed(2) : '-')).join('/')} | ${P.map((r) => (r ? pc(r.summary.perTurn[2].redRate) : '-')).join('/')} | ${B.map((r) => (r ? f0(r.summary.totalMean) : '-')).join('/')} |`);
  }
}

const file = path.join(__dirname, 'results', `tables_${exp}.md`);
fs.writeFileSync(file, out);
console.log(out);
