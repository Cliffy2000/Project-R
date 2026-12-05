'use strict';
// Tables for the draft-v2 report (Q1 to Q5): node report_v2.js [variant] -> out/report_v2_<variant>.md
// Reads out/base_<variant>.json (+ swaps / altered when present) and the live baseline in base_v1.json.
const fs = require('fs');
const path = require('path');
const { killFromQuant } = require('./lib/sim');

const variant = process.argv[2] || 'v2';
const OUT = path.join(__dirname, 'out');
const read = (f) => (fs.existsSync(path.join(OUT, f)) ? JSON.parse(fs.readFileSync(path.join(OUT, f), 'utf8')) : null);
const base = read(`base_${variant}.json`);
const live = read('base_v1.json').filter((r) => r.key.startsWith('live|'));
const swaps = read(`swaps_${variant}.json`);
const alt = read(`altered_${variant}.json`);
const get = (k) => base.find((r) => r.key === `${variant}|${k}`);
const f0 = (x) => (Number.isFinite(x) ? Math.round(x).toString() : '-');
const f1 = (x) => (Number.isFinite(x) ? x.toFixed(1) : '-');
const f2 = (x) => (Number.isFinite(x) ? x.toFixed(2) : '-');
const pct = (x) => (Number.isFinite(x) ? `${Math.round(100 * x)}%` : '-');
const sgn = (x) => `${x >= 0 ? '+' : ''}${(100 * x).toFixed(1)}%`;
const DECKS = ['arrow_lightning', 'rune_lightning', 'sword_wind'];
const PL = ['casual', 'typical', 'red', 'expert'];
const md = [];
const json = {};
md.push(`# Draft ${variant}: simulation C tables`, '');

// ---------- Q1 ----------
md.push('## Q1. Damage per turn (3-turn waves)', '');
md.push('Each turn: mean [p10 / p50 / p90]. "<=150" and ">=500": share of all wave turns at or below 150 / at or above 500 (from the 10-turn runs).', '');
md.push('| deck | player | T1 | T2 | T3 | per turn | wave | <=150 | >=500 |', '|---|---|---|---|---|---|---|---|---|');
for (const d of DECKS) for (const p of PL) {
  const w = get(`${d}|${p}|wave`); const b = get(`${d}|${p}|boss`);
  if (!w) continue;
  const cell = (t) => `${f0(t.mean)} [${f0(t.p10)} / ${f0(t.p50)} / ${f0(t.p90)}]`;
  const under = b.turnUnder ? pct(b.turnUnder[150]) : '-';
  const over = b.turnOver && b.turnOver[500] !== undefined ? pct(b.turnOver[500]) : '-';
  md.push(`| ${d} | ${p} | ${w.perTurn.map(cell).join(' | ')} | ${f0(w.wave.mean / 3)} | ${f0(w.wave.mean)} | ${under} | ${over} |`);
}
md.push('');
md.push('### 10-turn boss: mean damage by turn', '');
md.push('| deck | player | T1 | T2 | T3 | T4 | T5 | T6 | T7 | T8 | T9 | T10 | mean | p10 / p90 over all turns |', '|---|---|---|---|---|---|---|---|---|---|---|---|---|---|');
for (const d of DECKS) for (const p of PL) {
  const b = get(`${d}|${p}|boss`);
  if (!b) continue;
  md.push(`| ${d} | ${p} | ${b.perTurn.map((t) => f0(t.mean)).join(' | ')} | ${f0(b.total.mean / 10)} | ${f0(b.turnAll.p10)} / ${f0(b.turnAll.p90)} |`);
}
md.push('');

// ---------- Q2 ----------
md.push('## Q2. Fervor timing', '');
md.push('First yellow / first red: share of waves reaching it first on T1, T2, T3, or not in the wave. Per wave: times red was reached, red plays (elf attacks played at red), red wasted (red still unspent at turn end). Boss columns: per 10-turn fight.', '');
md.push('| deck | player | first yellow T1/T2/T3/never | first red T1/T2/T3/never | reds reached | red plays | wasted (share) | boss: reached / plays / wasted |', '|---|---|---|---|---|---|---|---|');
json.fervor = {};
for (const d of DECKS) for (const p of PL) {
  const w = get(`${d}|${p}|wave`); const b = get(`${d}|${p}|boss`);
  if (!w || !w.fv) continue;
  const fy = w.firstYellow; const fr = w.firstRed;
  const never = (a) => 1 - a.reduce((x, y) => x + y, 0);
  md.push(`| ${d} | ${p} | ${fy.map(pct).join('/')}/${pct(never(fy))} | ${fr.map(pct).join('/')}/${pct(never(fr))} | ${f2(w.fv.redReaches)} | ${f2(w.fv.redPlays)} | ${f2(w.fv.redWasted)} (${pct(w.fv.redWasted / Math.max(1e-9, w.fv.redReaches))}) | ${f1(b.fv.redReaches)} / ${f1(b.fv.redPlays)} / ${f1(b.fv.redWasted)} (${pct(b.fv.redWasted / Math.max(1e-9, b.fv.redReaches))}) |`);
  json.fervor[`${d}|${p}`] = { wave: w.fv, boss: b.fv };
}
md.push('');
md.push('Gauge level at turn start (share none/white/yellow), typical: ' + DECKS.map((d) => { const w = get(`${d}|typical|wave`); return `${d} T2 ${w.levelStart[1].slice(0, 3).map((x) => Math.round(100 * x)).join('/')}, T3 ${w.levelStart[2].slice(0, 3).map((x) => Math.round(100 * x)).join('/')}`; }).join('; ') + '.', '');

// ---------- Q3 ----------
md.push('## Q3. Cards in the starters (typical, 3-turn waves)', '');
md.push('dmg/play by the gauge level when played (none / white / yellow / red; mage cards get no bonus) and the share of plays at each level.', '');
md.push('| deck | card | plays/wave | dmg/action | share of deck dmg | dmg/play none / white / yellow / red | plays at none/white/yellow/red | max |', '|---|---|---|---|---|---|---|---|');
for (const d of DECKS) {
  const w = get(`${d}|typical|wave`);
  const tot = Object.values(w.cards).reduce((a, c) => a + c.dmg, 0);
  for (const [id, c] of Object.entries(w.cards).sort((a, b) => b[1].dmg - a[1].dmg)) {
    const byL = c.lvN ? c.lvN.map((n, k) => (n ? f0(c.lvDmg[k] / n) : '-')).join(' / ') : '-';
    const share = c.lvN ? c.lvN.map((n) => Math.round((100 * n) / c.plays)).join('/') : '-';
    md.push(`| ${d} | ${id} | ${f2(c.playsPerWave)} | ${f1(c.dmg / Math.max(1, c.actions))} | ${pct(c.dmg / tot)} | ${byL} | ${share} | ${c.max} |`);
  }
}
md.push('');

// swaps
if (swaps) {
  const sb = {};
  for (const r of swaps.filter((x) => x.key.startsWith('base|'))) { const [, d, p] = r.key.split('|'); sb[`${d}|${p}`] = r; }
  const rows = swaps.filter((x) => x.key.startsWith('swap|')).map((r) => {
    const [, d, , p] = r.key.split('|');
    const b = sb[`${d}|${p}`]; const c = r.cards[r.meta.to] || { dmg: 0, actions: 0, playsPerWave: 0 };
    return { d, p, to: r.meta.to, from: r.meta.from, rarity: r.meta.rarity, rel: r.wave.mean / b.wave.mean - 1, bossRel: null, plays: c.playsPerWave || 0, dpa: c.dmg / Math.max(1, c.actions), turnP90: r.turnAll.p90, max: r.turnAll.max };
  });
  json.swaps = rows;
  md.push('### Swap tests: one basic card (Longshot / Slash) replaced; change in 3-turn wave damage', '');
  const cards = [...new Set(rows.map((r) => r.to))];
  const rar = { common: 0, uncommon: 1, rare: 2 };
  cards.sort((a, b) => rar[rows.find((r) => r.to === a).rarity] - rar[rows.find((r) => r.to === b).rarity] || a.localeCompare(b));
  md.push('| card | rarity | in arrow_lightning | in rune_lightning | in sword_wind | sword, red-chaser | sword, casual | plays/wave (home) | dmg/action (home) |', '|---|---|---|---|---|---|---|---|---|');
  for (const id of cards) {
    const R = (d, p) => rows.find((r) => r.to === id && r.d === d && r.p === p);
    const cell = (x) => (x ? sgn(x.rel) : '');
    const homeRow = ['sword_wind', 'arrow_lightning', 'rune_lightning'].map((d) => R(d, 'typical')).filter(Boolean).sort((a, b) => b.rel - a.rel)[0];
    md.push(`| ${id} | ${rows.find((r) => r.to === id).rarity} | ${cell(R('arrow_lightning', 'typical'))} | ${cell(R('rune_lightning', 'typical'))} | ${cell(R('sword_wind', 'typical'))} | ${cell(R('sword_wind', 'red'))} | ${cell(R('sword_wind', 'casual'))} | ${f2(homeRow.plays)} | ${f1(homeRow.dpa)} |`);
  }
  md.push('');
}

// ---------- Q4 ----------
if (alt) {
  const ag = (k) => alt.find((r) => r.key === k);
  const names = [...new Set(alt.map((r) => r.meta.name))];
  const baseOf = (n) => (n.startsWith('sword') ? 'sword_wind' : n.startsWith('rune') ? 'rune_lightning' : 'arrow_lightning');
  md.push('## Q4. Builds (cards added to the starter)', '');
  md.push('Turn stats over normal waves and boss turns together. ">=500 / >=750": share of turns.', '');
  for (const p of ['typical', 'red', 'expert']) {
    md.push(`### ${p}`, '');
    md.push('| build | wave | vs starter | per turn | boss/turn | turn p90 | turn p99 | turn max | >=500 / >=750 | best card | Dragon returns/wave |', '|---|---|---|---|---|---|---|---|---|---|---|');
    for (const n of names) {
      const w = ag(`alt|${n}|${p}|wave`); const b = ag(`alt|${n}|${p}|boss`);
      if (!w) continue;
      const bs = ag(`alt|${baseOf(n)}|${p}|wave`);
      const tw = (th) => (w.turnOver && w.turnOver[th] !== undefined ? pct((w.turnOver[th] * w.n * 3 + b.turnOver[th] * b.n * 10) / (w.n * 3 + b.n * 10)) : '-');
      const bc = w.maxCard.dmg >= b.maxCard.dmg ? w.maxCard : b.maxCard;
      md.push(`| ${n} | ${f0(w.wave.mean)} | ${n === baseOf(n) ? '-' : sgn(w.wave.mean / bs.wave.mean - 1)} | ${f0(w.wave.mean / 3)} | ${f0(b.total.mean / 10)} | ${f0(Math.max(w.turnAll.p90, b.turnAll.p90))} | ${f0(Math.max(w.turnAll.p99, b.turnAll.p99))} | ${f0(Math.max(w.turnAll.max, b.turnAll.max))} | ${tw(500)} / ${tw(750)} | ${bc.id} ${f0(bc.dmg)} | ${f2(w.dragonReturned)} |`);
    }
    md.push('');
  }
}

// ---------- Q5 ----------
md.push('## Q5. Enemy HP', '');
const HPW = [100, 150, 175, 200];
const HPB = [400, 500];
function avgBy(results, hp, turns) {
  const by = new Array(turns).fill(0);
  for (const r of results) { const k = killFromQuant(r.cumQ, hp); for (let t = 0; t < turns; t++) by[t] += k.by[t] / results.length; }
  return by;
}
function matchK(liveRes, draftRes, hps, turns) {
  let best = { k: 1, err: Infinity };
  for (let k = 0.5; k <= 4; k += 0.01) {
    let err = 0;
    for (const h of hps) { const a = avgBy(liveRes, h, turns); const b = avgBy(draftRes, h * k, turns); for (let t = 0; t < turns; t++) err += (a[t] - b[t]) ** 2; }
    if (err < best.err) best = { k, err };
  }
  return best.k;
}
const lg = (k) => live.find((r) => r.key === `live|${k}`);
const liveW = ['arrow-lightning', 'rune-lightning'].map((d) => lg(`${d}|typical|wave`));
const liveB = ['arrow-lightning', 'rune-lightning'].map((d) => lg(`${d}|typical|boss`));
const drW = DECKS.map((d) => get(`${d}|typical|wave`));
const drB = DECKS.map((d) => get(`${d}|typical|boss`));
const kW = matchK(liveW, drW, HPW.concat([300, 400]), 3);
const kB = matchK(liveB, drB, HPB.concat([800, 1200]), 10);
const meanW = drW.reduce((a, r) => a + r.wave.mean, 0) / 3 / (liveW.reduce((a, r) => a + r.wave.mean, 0) / 2);
const meanB = drB.reduce((a, r) => a + r.total.mean, 0) / 3 / (liveB.reduce((a, r) => a + r.total.mean, 0) / 2);
const rk = (x) => Math.round(x * 20) / 20;
const r5 = (x) => Math.round(x / 5) * 5;
json.k = { kW, kB, meanW, meanB };
md.push(`Typical player: k from matching the live decks' kill-by-turn curves = waves x${f2(kW)}, bosses x${f2(kB)}; from mean damage = waves x${f2(meanW)}, bosses x${f2(meanB)}.`, '');
const KW = rk(kW); const KB = rk(kB);
md.push(`Suggested x${KW} (waves) and x${KB} (bosses): Pinewood ${[100, 150, 200].map((h) => r5(h * KW)).join('/')} boss ${r5(500 * KB)}; Meadow / Old Ruins ${[100, 175].map((h) => r5(h * KW)).join('/')} boss ${r5(400 * KB)}.`, '');
const hw = [100, 150, 175, 200].map((h) => r5(h * KW)); const hb = [400, 500].map((h) => r5(h * KB));
md.push('Clear rate, mean turns to kill at the suggested HP (live decks at the live HP for comparison):', '');
md.push(`| deck | player | ${hw.join(' | ')} | ${hb.map((h) => `boss ${h}`).join(' | ')} |`, `|---|---|${hw.concat(hb).map(() => '---').join('|')}|`);
const cell = (r, h) => { const k = killFromQuant(r.cumQ, h); return `${pct(k.clear)}, ${f2(k.meanTurns)}`; };
for (const d of DECKS) for (const p of PL) {
  const w = get(`${d}|${p}|wave`); const b = get(`${d}|${p}|boss`);
  if (w) md.push(`| ${d} | ${p} | ${hw.map((h) => cell(w, h)).join(' | ')} | ${hb.map((h) => cell(b, h)).join(' | ')} |`);
}
for (const d of ['arrow-lightning', 'rune-lightning']) for (const p of ['casual', 'typical']) {
  const w = lg(`${d}|${p}|wave`); const b = lg(`${d}|${p}|boss`);
  md.push(`| live ${d} (live HP 100/150/175/200, 400/500) | ${p} | ${[100, 150, 175, 200].map((h) => cell(w, h)).join(' | ')} | ${[400, 500].map((h) => cell(b, h)).join(' | ')} |`);
}
md.push('');

fs.writeFileSync(path.join(OUT, `report_v2_${variant}.md`), md.join('\n'));
fs.writeFileSync(path.join(OUT, `report_v2_${variant}.json`), JSON.stringify(json, null, 1));
console.log(md.join('\n'));
