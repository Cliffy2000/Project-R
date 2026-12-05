'use strict';
// Monte Carlo: run many waves of one deck with one player, against a dummy with endless HP, and
// record every turn. Kill turns for any HP come from the cumulative damage (the players don't
// play differently by enemy HP, and a wave's turns before the kill are the same as the dummy's).
const { Engine } = require('./engine');
const { makePlayer } = require('./players');

function quant(sorted, q) {
  if (!sorted.length) return 0;
  const i = Math.min(sorted.length - 1, Math.max(0, Math.round(q * (sorted.length - 1))));
  return sorted[i];
}
function stats(arr) {
  const n = arr.length;
  if (!n) return { mean: 0, sd: 0, p10: 0, p50: 0, p90: 0, min: 0, max: 0 };
  const mean = arr.reduce((a, b) => a + b, 0) / n;
  const sd = Math.sqrt(arr.reduce((a, b) => a + (b - mean) * (b - mean), 0) / Math.max(1, n - 1));
  const s = arr.slice().sort((a, b) => a - b);
  return { mean, sd, p10: quant(s, 0.1), p50: quant(s, 0.5), p90: quant(s, 0.9), p99: quant(s, 0.99), min: s[0], max: s[n - 1] };
}

// opts: { n, turns, boss, seed, redRule, player, playerOpts }
function runDeck(set, deckIds, opts = {}) {
  const n = opts.n || 2000;
  const boss = !!opts.boss;
  const turns = opts.turns || (boss ? set.settings.turnsPerBossWave : set.settings.turnsPerWave);
  const P = makePlayer(opts.player || 'typical', set, opts.playerOpts || {});
  const waves = [];
  for (let i = 0; i < n; i++) {
    const eng = new Engine(set, deckIds, { seed: (opts.seed || 1) * 1000003 + i * 7919, boss, turns, redRule: opts.redRule, track: true });
    eng.startWave();
    for (let t = 1; t <= turns && eng.state === 'fight'; t++) {
      P.playTurn(eng);
      eng.endTurn();
    }
    waves.push(eng.track);
  }
  return summarize(waves, turns, set);
}

function summarize(waves, turns, set) {
  const n = waves.length;
  const perTurn = [];
  const levelStart = [];
  const redBy = [];
  for (let t = 0; t < turns; t++) {
    perTurn.push(stats(waves.map((w) => w.turnDmg[t] || 0)));
    const lv = [0, 0, 0, 0];
    for (const w of waves) lv[w.levelAtStart[t] || 0]++;
    levelStart.push(lv.map((x) => x / n));
    redBy.push(waves.filter((w) => w.redTurn[t]).length / n);
  }
  const cum = waves.map((w) => { const c = []; let s = 0; for (let t = 0; t < turns; t++) { s += w.turnDmg[t] || 0; c.push(s); } return c; });
  const firstRed = [];
  for (let t = 1; t <= turns; t++) firstRed.push(waves.filter((w) => w.firstRed === t).length / n);
  const cards = {};
  for (const w of waves) for (const [id, c] of Object.entries(w.cards)) {
    const a = cards[id] || (cards[id] = { plays: 0, dmg: 0, actions: 0, max: 0, atRed: 0, lvDmg: [0, 0, 0, 0], lvN: [0, 0, 0, 0], lvAct: [0, 0, 0, 0] });
    a.plays += c.plays; a.dmg += c.dmg; a.actions += c.actions; a.atRed += c.atRed; if (c.max > a.max) a.max = c.max;
    for (let k = 0; k < 4; k++) { a.lvDmg[k] += c.lvDmg[k]; a.lvN[k] += c.lvN[k]; a.lvAct[k] += c.lvAct[k]; }
  }
  for (const a of Object.values(cards)) { a.perPlay = a.dmg / a.plays; a.playsPerWave = a.plays / n; a.redShare = a.atRed / a.plays; }
  const allTurns = [];
  for (const w of waves) for (let t = 0; t < turns; t++) allTurns.push(w.turnDmg[t] || 0);
  const lv = [0, 0, 0, 0];
  for (const w of waves) for (let k = 0; k < 4; k++) lv[k] += w.playLevels[k];
  const lvTot = lv.reduce((a, b) => a + b, 0) || 1;
  const maxCard = waves.reduce((m, w) => (w.maxCard.dmg > m.dmg ? w.maxCard : m), { dmg: 0 });
  const comboAt = {};
  for (const w of waves) for (const [id, a] of Object.entries(w.comboAtPlay)) { const b = comboAt[id] || (comboAt[id] = [0, 0]); b[0] += a[0]; b[1] += a[1]; }
  for (const k of Object.keys(comboAt)) comboAt[k] = comboAt[k][0] / comboAt[k][1];
  // damage of turns where red was reached vs turns where it wasn't (turn 2 onward, so the
  // fresh-gauge turn 1 doesn't skew the comparison)
  const rt = { redSum: 0, redN: 0, nonSum: 0, nonN: 0 };
  for (const w of waves) for (let t = 1; t < turns; t++) {
    if (w.turnDmg[t] === undefined) continue;
    if (w.redTurn[t]) { rt.redSum += w.turnDmg[t]; rt.redN++; } else { rt.nonSum += w.turnDmg[t]; rt.nonN++; }
  }
  const firstYellow = [];
  for (let t = 1; t <= turns; t++) firstYellow.push(waves.filter((w) => w.firstYellow === t).length / n);
  const fv = { redReaches: 0, redWasted: 0, redPlays: 0 };
  for (const w of waves) { fv.redReaches += w.redReaches; fv.redWasted += w.redWasted; fv.redPlays += w.playLevels[3]; }
  for (const k of Object.keys(fv)) fv[k] /= n;
  return {
    rt, firstYellow, fv,
    n, turns, perTurn, levelStart, redBy, firstRed,
    redEver: waves.filter((w) => w.firstRed).length / n,
    wave: stats(cum.map((c) => c[Math.min(turns, 3) - 1])),
    total: stats(cum.map((c) => c[turns - 1])),
    turnAll: stats(allTurns),
    cum,
    cards,
    playLevels: lv.map((x) => x / lvTot),
    maxCard,
    comboAt,
    discards: waves.reduce((a, w) => a + w.discards, 0) / n,
    refunds: waves.reduce((a, w) => a + (w.refunds || 0), 0) / n,
    dragonReturned: waves.reduce((a, w) => a + (w.dragonReturned || 0), 0) / n,
  };
}

// Clear rate and turns to kill for an HP, from the cumulative damage.
function killStats(summary, hp) {
  const n = summary.cum.length;
  const turns = summary.turns;
  const dist = new Array(turns + 1).fill(0);
  let sumT = 0;
  let k = 0;
  for (const c of summary.cum) {
    let t = c.findIndex((x) => x >= hp);
    if (t < 0) dist[0]++;
    else { dist[t + 1]++; sumT += t + 1; k++; }
  }
  return { clear: k / n, meanTurns: k ? sumT / k : NaN, dist: dist.map((x) => x / n) };
}

// Quantiles (0.5% steps) of the cumulative damage after each turn: enough to get clear rates
// and turns to kill for any HP after the fact.
function cumQuantiles(cum, turns) {
  const out = [];
  for (let t = 0; t < turns; t++) {
    const s = cum.map((c) => c[t]).sort((a, b) => a - b);
    const q = [];
    for (let k = 0; k <= 200; k++) q.push(quant(s, k / 200));
    out.push(q);
  }
  return out;
}

// P(cumulative damage after turn t >= hp), from the quantiles.
function pAtLeast(q, hp) {
  // q ascending; fraction of mass >= hp
  if (hp <= q[0]) return 1;
  if (hp > q[q.length - 1]) return 0;
  let k = 0;
  while (k < q.length - 1 && q[k + 1] < hp) k++;
  // hp in (q[k], q[k+1]]
  const lo = q[k]; const hi = q[k + 1];
  const frac = hi > lo ? (hp - lo) / (hi - lo) : 1;
  const below = (k + frac) / (q.length - 1);
  return Math.max(0, Math.min(1, 1 - below));
}

function killFromQuant(cq, hp) {
  const turns = cq.length;
  const by = cq.map((q) => pAtLeast(q, hp));
  for (let t = 1; t < turns; t++) by[t] = Math.max(by[t], by[t - 1]);
  let mean = 0;
  for (let t = 0; t < turns; t++) mean += (t + 1) * (by[t] - (t ? by[t - 1] : 0));
  const clear = by[turns - 1];
  return { clear, meanTurns: clear > 0 ? mean / clear : NaN, by };
}

// Strip the per-wave arrays before saving (keeping their quantiles).
function slim(s) { const o = Object.assign({}, s); o.cumQ = cumQuantiles(s.cum, s.turns); delete o.cum; return o; }

module.exports = { runDeck, killStats, stats, slim, cumQuantiles, killFromQuant, pAtLeast };
