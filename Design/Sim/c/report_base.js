'use strict';
// Tables for Q1, Q2, Q3, Q5 from out/base_<variant>.json. node report_base.js [variant] [baselineFile]
// The live baseline is read from out/base_v1.json (it is only run there).
const fs = require('fs');
const path = require('path');
const { killFromQuant } = require('./lib/sim');

const variant = process.argv[2] || 'v1';
const OUT = path.join(__dirname, 'out');
const res = JSON.parse(fs.readFileSync(path.join(OUT, `base_${variant}.json`), 'utf8'));
const live = JSON.parse(fs.readFileSync(path.join(OUT, 'base_v1.json'), 'utf8')).filter((r) => r.key.startsWith('live|'));
const all = res.concat(variant === 'v1' ? [] : live);
const get = (k) => all.find((r) => r.key === k);
const f0 = (x) => (Number.isFinite(x) ? Math.round(x).toString() : '-');
const f1 = (x) => (Number.isFinite(x) ? x.toFixed(1) : '-');
const f2 = (x) => (Number.isFinite(x) ? x.toFixed(2) : '-');
const pct = (x) => (Number.isFinite(x) ? `${Math.round(100 * x)}%` : '-');
const md = [];
const json = {};
const LIVE = ['arrow-lightning', 'rune-lightning'];
const DRAFT = ['arrow_lightning', 'rune_lightning', 'sword_wind'];
const HP_WAVE = [100, 150, 175, 200];
const HP_BOSS = [400, 500];

// ---------- Q1 baseline ----------
md.push(`# Monte Carlo tables (${variant})`, '');
md.push('## Q1. Live baseline (live rules and cards)', '');
md.push('| deck | player | T1 | T2 | T3 | per turn | 3-turn wave (sd) | 10-turn boss |', '|---|---|---|---|---|---|---|---|');
for (const d of LIVE) for (const p of ['casual', 'typical', 'expert']) {
  const w = get(`live|${d}|${p}|wave`); const b = get(`live|${d}|${p}|boss`);
  md.push(`| ${d} | ${p} | ${w.perTurn.map((t) => f0(t.mean)).join(' | ')} | ${f0(w.wave.mean / 3)} | ${f0(w.wave.mean)} (${f0(w.wave.sd)}) | ${f0(b.total.mean)} |`);
}
md.push('');
const liveTyp = LIVE.map((d) => get(`live|${d}|typical|wave`).wave.mean);
const liveTypB = LIVE.map((d) => get(`live|${d}|typical|boss`).total.mean);
const liveMean = liveTyp.reduce((a, b) => a + b, 0) / LIVE.length;
const liveMeanB = liveTypB.reduce((a, b) => a + b, 0) / LIVE.length;
// live clear / kill turns at live HP (typical)
md.push('Live typical player against the live tier-1 HP (clear rate; mean turns to kill when cleared):', '');
md.push('| deck | ' + HP_WAVE.map((h) => `${h} HP`).join(' | ') + ' | ' + HP_BOSS.map((h) => `boss ${h}`).join(' | ') + ' |', '|---|' + HP_WAVE.concat(HP_BOSS).map(() => '---').join('|') + '|');
for (const d of LIVE) {
  const w = get(`live|${d}|typical|wave`); const b = get(`live|${d}|typical|boss`);
  md.push(`| ${d} | ${HP_WAVE.map((h) => { const k = killFromQuant(w.cumQ, h); return `${pct(k.clear)}, ${f2(k.meanTurns)}`; }).join(' | ')} | ${HP_BOSS.map((h) => { const k = killFromQuant(b.cumQ, h); return `${pct(k.clear)}, ${f2(k.meanTurns)}`; }).join(' | ')} |`);
}
md.push('');

// ---------- scale factor ----------
const draftTyp = DRAFT.map((d) => get(`${variant}|${d}|typical|wave`).wave.mean);
const draftTypB = DRAFT.map((d) => get(`${variant}|${d}|typical|boss`).total.mean);
const draftMean = draftTyp.reduce((a, b) => a + b, 0) / DRAFT.length;
const draftMeanB = draftTypB.reduce((a, b) => a + b, 0) / DRAFT.length;
const kWave = draftMean / liveMean;
const kBoss = draftMeanB / liveMeanB;
// kill-turn matching: choose k so that the draft decks' average P(kill by turn t) at k*hp matches the live decks' average at hp
function avgBy(results, hp, turns) {
  const by = new Array(turns).fill(0);
  for (const r of results) { const k = killFromQuant(r.cumQ, hp); for (let t = 0; t < turns; t++) by[t] += k.by[t] / results.length; }
  return by;
}
function matchK(liveRes, draftRes, hps, turns) {
  let best = { k: 1, err: Infinity };
  for (let k = 0.5; k <= 5; k += 0.01) {
    let err = 0;
    for (const h of hps) {
      const a = avgBy(liveRes, h, turns); const b = avgBy(draftRes, h * k, turns);
      for (let t = 0; t < turns; t++) err += (a[t] - b[t]) ** 2;
    }
    if (err < best.err) best = { k, err };
  }
  return best.k;
}
const liveW = LIVE.map((d) => get(`live|${d}|typical|wave`));
const liveB = LIVE.map((d) => get(`live|${d}|typical|boss`));
const drW = DRAFT.map((d) => get(`${variant}|${d}|typical|wave`));
const drB = DRAFT.map((d) => get(`${variant}|${d}|typical|boss`));
const kMatchW = matchK(liveW, drW, HP_WAVE.concat([300, 400]), 3);
const kMatchB = matchK(liveB, drB, HP_BOSS.concat([800, 1200]), 10);
const kPerDeck = {};
DRAFT.forEach((d, i) => { kPerDeck[d] = { wave: draftTyp[i] / liveMean, boss: draftTypB[i] / liveMeanB }; });
md.push('## HP scale factor (typical player)', '');
md.push(`Live typical mean: ${f0(liveMean)} per 3-turn wave (${LIVE.map((d, i) => `${d} ${f0(liveTyp[i])}`).join(', ')}), ${f0(liveMeanB)} per 10-turn boss fight.`, '');
md.push(`Draft typical mean: ${f0(draftMean)} per wave (${DRAFT.map((d, i) => `${d} ${f0(draftTyp[i])}`).join(', ')}), ${f0(draftMeanB)} per boss fight.`, '');
md.push(`k from mean damage: waves x${f2(kWave)}, bosses x${f2(kBoss)}. k from matching kill-by-turn curves: waves x${f2(kMatchW)}, bosses x${f2(kMatchB)}.`, '');
md.push(`Per deck (wave / boss): ${DRAFT.map((d) => `${d} x${f2(kPerDeck[d].wave)} / x${f2(kPerDeck[d].boss)}`).join('; ')}.`, '');
const kW = Math.round(kMatchW * 20) / 20;
const kB = Math.round(kMatchB * 20) / 20;
const round5 = (x) => Math.round(x / 5) * 5;
md.push(`Suggested: waves x${kW}, bosses x${kB}. Tier 1 (Pinewood 100/150/200/boss 500, Meadow/Old Ruins 100/175/boss 400) -> ${[100, 150, 200].map((h) => round5(h * kW)).join('/')}/boss ${round5(500 * kB)} and ${[100, 175].map((h) => round5(h * kW)).join('/')}/boss ${round5(400 * kB)}. Tier 2 has the same HP as tier 1 in locations.json, so the same scaled numbers apply.`, '');
json.k = { kWave, kBoss, kMatchW, kMatchB, kW, kB, kPerDeck, liveMean, liveMeanB, draftMean, draftMeanB };

// ---------- Q2 per deck / archetype ----------
md.push('## Q2. Draft starters by archetype (normal 3-turn waves)', '');
md.push('Damage per turn: mean (sd) [p10-p90]. Level at turn start: share none/white/yellow/red. Red: share of waves where red is reached in that turn.', '');
const players = ['casual', 'typical', 'red', 'expert'];
for (const d of DRAFT) {
  md.push(`### ${d}`, '');
  md.push('| player | T1 | T2 | T3 | wave | lvl@T2 start | lvl@T3 start | red T1/T2/T3 | first red T1/T2/T3/never | boss 10 turns |', '|---|---|---|---|---|---|---|---|---|---|');
  for (const p of players) {
    const w = get(`${variant}|${d}|${p}|wave`); const b = get(`${variant}|${d}|${p}|boss`);
    if (!w) continue;
    const lv = (t) => w.levelStart[t].map((x) => Math.round(100 * x)).join('/');
    md.push(`| ${p} | ${w.perTurn.map((t) => `${f0(t.mean)} (${f0(t.sd)}) [${f0(t.p10)}-${f0(t.p90)}]`).join(' | ')} | ${f0(w.wave.mean)} | ${lv(1)} | ${lv(2)} | ${w.redBy.map(pct).join('/')} | ${w.firstRed.map(pct).join('/')}/${pct(1 - w.redEver)} | ${f0(b.total.mean)} |`);
  }
  md.push('');
}
// kill stats at scaled HP
md.push(`### Clear rate and turns to kill at the scaled HP (waves x${kW}, bosses x${kB})`, '');
const hpW = HP_WAVE.map((h) => round5(h * kW));
const hpB = HP_BOSS.map((h) => round5(h * kB));
md.push('Each cell: clear rate, mean turns to kill (when cleared).', '');
md.push('| deck | player | ' + hpW.map((h) => `${h}`).join(' | ') + ' | ' + hpB.map((h) => `boss ${h}`).join(' | ') + ' |', '|---|---|' + hpW.concat(hpB).map(() => '---').join('|') + '|');
for (const d of DRAFT) for (const p of players) {
  const w = get(`${variant}|${d}|${p}|wave`); const b = get(`${variant}|${d}|${p}|boss`);
  if (!w) continue;
  md.push(`| ${d} | ${p} | ${hpW.map((h) => { const k = killFromQuant(w.cumQ, h); return `${pct(k.clear)}, ${f2(k.meanTurns)}`; }).join(' | ')} | ${hpB.map((h) => { const k = killFromQuant(b.cumQ, h); return `${pct(k.clear)}, ${f2(k.meanTurns)}`; }).join(' | ')} |`);
}
for (const d of LIVE) {
  const w = get(`live|${d}|typical|wave`); const b = get(`live|${d}|typical|boss`);
  md.push(`| live ${d} at live HP | typical | ${HP_WAVE.map((h) => { const k = killFromQuant(w.cumQ, h); return `${pct(k.clear)}, ${f2(k.meanTurns)}`; }).join(' | ')} | ${HP_BOSS.map((h) => { const k = killFromQuant(b.cumQ, h); return `${pct(k.clear)}, ${f2(k.meanTurns)}`; }).join(' | ')} |`);
}
md.push('');

// ---------- Q3 parity ----------
md.push('## Q3. Deck parity (3-turn wave mean; spread = max/min - 1)', '');
md.push('| player | ' + DRAFT.join(' | ') + ' | spread | boss spread |', '|---|---|---|---|---|---|');
json.parity = {};
for (const p of players) {
  const ws = DRAFT.map((d) => get(`${variant}|${d}|${p}|wave`)).filter(Boolean);
  if (ws.length < 3) continue;
  const v = ws.map((w) => w.wave.mean);
  const bs = DRAFT.map((d) => get(`${variant}|${d}|${p}|boss`).total.mean);
  const sp = Math.max(...v) / Math.min(...v) - 1;
  const spb = Math.max(...bs) / Math.min(...bs) - 1;
  json.parity[p] = { v, bs, sp, spb };
  md.push(`| ${p} | ${v.map(f0).join(' | ')} | ${pct(sp)} | ${pct(spb)} |`);
}
md.push('');

// ---------- Q5 red rule ----------
if (variant === 'v1') {
  md.push('## Q5. Red rule: default (red lasts the turn) vs variant B (spent by the first elf attack at red)', '');
  md.push('| deck | player | default wave | B wave | default/B | default boss | B boss | default/B | red turns per wave (default) | elf plays at red default / B |', '|---|---|---|---|---|---|---|---|---|---|');
  for (const d of DRAFT) for (const p of ['casual', 'typical', 'red']) {
    const a = get(`v1|${d}|${p}|wave`); const b = get(`v1B|${d}|${p}|wave`);
    const ab = get(`v1|${d}|${p}|boss`); const bb = get(`v1B|${d}|${p}|boss`);
    md.push(`| ${d} | ${p} | ${f0(a.wave.mean)} | ${f0(b.wave.mean)} | ${f2(a.wave.mean / b.wave.mean)} | ${f0(ab.total.mean)} | ${f0(bb.total.mean)} | ${f2(ab.total.mean / bb.total.mean)} | ${f2(a.redBy.reduce((x, y) => x + y, 0))} | ${pct(a.playLevels[3])} / ${pct(b.playLevels[3])} |`);
  }
  md.push('');
}

// card usage per deck (typical)
md.push('## Card usage in the starters (typical player, 3-turn waves)', '');
md.push('| deck | card | plays/wave | damage/play | damage/action | share at red | max |', '|---|---|---|---|---|---|---|');
for (const d of DRAFT) {
  const w = get(`${variant}|${d}|typical|wave`);
  for (const [id, c] of Object.entries(w.cards).sort((a, b) => b[1].dmg - a[1].dmg)) md.push(`| ${d} | ${id} | ${f2(c.playsPerWave)} | ${f1(c.perPlay)} | ${f1(c.dmg / Math.max(1, c.actions))} | ${pct(c.redShare)} | ${c.max} |`);
}
md.push('');

fs.writeFileSync(path.join(OUT, `report_base_${variant}.md`), md.join('\n'));
fs.writeFileSync(path.join(OUT, `report_base_${variant}.json`), JSON.stringify(json, null, 1));
console.log(md.join('\n'));
