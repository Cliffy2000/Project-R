// Wave simulation: builds a configuration from the JSON, runs sampled waves with a policy,
// and returns per-turn records plus aggregates.
'use strict';
const E = require('./engine');
const P = require('./planner');

// cfg: { mode: 'live'|'draft', deck: name or [ids], add: [ids], remove: [ids], patches: {...},
//        fervor: {...overrides}, cardsFile, keywordsFile, policy: 'planner'|'naive'|'planner-nd',
//        turns: 3|10, N, seed, V, lambda, drawValue, vSamples }
function build(cfg) {
  const rules = E.loadRules(cfg.mode, { fervor: cfg.fervor, keywordsFile: cfg.keywordsFile, kwFervor: cfg.kwFervor, kwCombo: cfg.kwCombo, version: cfg.version });
  const { defs, decks } = E.loadCardDefs(cfg.mode, cfg.cardsFile, cfg.version);
  const pdefs = E.patchDefs(defs, cfg.patches);
  for (const sy of cfg.synth || []) { // synthetic copies of a card with other values (for calibration)
    pdefs[sy.id] = JSON.parse(JSON.stringify(pdefs[sy.from]));
    pdefs[sy.id].id = sy.id;
    Object.assign(pdefs[sy.id].values, sy.values || {});
  }
  let list;
  if (Array.isArray(cfg.deck)) list = cfg.deck.slice();
  else if (cfg.mode === 'live') list = E.liveDecks()[cfg.deck].slice();
  else list = decks[cfg.deck].slice();
  for (const id of cfg.remove || []) { const i = list.indexOf(id); if (i < 0) throw new Error('remove: ' + id + ' not in deck'); list.splice(i, 1); }
  for (const id of cfg.add || []) list.push(id);
  const deck = E.buildDeck(list, pdefs, rules);
  return { rules, deck };
}

function runWaves(cfg) {
  const { rules, deck } = build(cfg);
  const turns = cfg.turns || rules.turnsPerWave;
  const N = cfg.N || 1000;
  const policy = cfg.policy || 'planner';
  const V = cfg.V || (policy === 'naive' ? null : P.estimateV(rules, deck, { samples: cfg.vSamples || 150, K: 3, seed: (cfg.seed || 1) * 7 + 3 }));
  const env = {
    rules, deck, V, k: 0, nodes: 0, proxy: false, proxyCache: new Map(),
    drawValue: cfg.drawValue ?? (cfg.mode === 'live' ? 6 : 8),
    lambda: cfg.lambda ?? (turns > 3 ? 20 : 10),
  };
  const rng = E.mkRng(cfg.seed || 1);
  const T = deck.T;
  const stats = { plays: new Float64Array(T), act: new Float64Array(T), dmg: new Float64Array(T), byLvl: new Float64Array(T * 4), playsLvl: new Float64Array(T * 4) };
  const dmg = [], exp = [], lvl = [], red = [], disc = [], pts = [], maxl = [], rreach = [], rplay = [], rwaste = [];
  const top = [];
  let nodes = 0, maxNodes = 0;
  const t0 = Date.now();
  for (let w = 0; w < N; w++) {
    const S = E.newWave(deck, rules);
    const wd = [], we = [], wl = [], wr = [], wdisc = [], wpts = [], wmax = [], wrr = [], wrp = [], wrw = [];
    for (let t = 1; t <= turns; t++) {
      E.startTurn(S, rules, rng);
      env.k = turns - t;
      wl.push(S.lvl);
      if (rules.fervor) { let p0 = S.prog; for (let i = 0; i < S.lvl; i++) p0 += rules.fervor.need[i]; wpts.push(p0); }
      const res = policy === 'naive' ? P.naiveTurn(S, env, rng, { stats })
        : P.plannerTurn(S, env, rng, { stats, noDiscard: policy === 'planner-nd' });
      wd.push(res.real); we.push(res.exp); wr.push(S.redThisTurn); wdisc.push(res.discards);
      nodes += res.nodes; if (res.nodes > maxNodes) maxNodes = res.nodes;
      if (top.length < 12 || res.exp > top[top.length - 1].exp) {
        top.push({ exp: Math.round(res.exp), real: res.real, turn: t, lvlStart: wl[wl.length - 1], line: res.line.join(' > ') });
        top.sort((a, b) => b.exp - a.exp); if (top.length > 12) top.pop();
      }
      wmax.push(S.maxLvl); wrr.push(S.redReached); wrp.push(S.redPlays);
      E.endTurn(S, rules);
      wrw.push(S.redWasted);
    }
    dmg.push(wd); exp.push(we); lvl.push(wl); red.push(wr); disc.push(wdisc); pts.push(wpts); maxl.push(wmax); rreach.push(wrr); rplay.push(wrp); rwaste.push(wrw);
  }
  return {
    cfg: Object.assign({}, cfg, { V: undefined }), deckList: deck.list, ids: deck.ids, V,
    turns, N, dmg, exp, lvl, red, disc, top,
    cardStats: deck.ids.map((id, t) => ({ id, copies: deck.counts[t], plays: stats.plays[t] / N, act: stats.act[t] / N, dmg: stats.dmg[t] / N,
      dmgLvl: [0, 1, 2, 3].map((l) => stats.byLvl[t * 4 + l] / N), playsLvl: [0, 1, 2, 3].map((l) => stats.playsLvl[t * 4 + l] / N) })),
    pts, maxl, rreach, rplay, rwaste,
    nodesPerTurn: nodes / (N * turns), maxNodes, ms: Date.now() - t0,
  };
}

// ---------- Aggregates ----------
const mean = (a) => a.reduce((x, y) => x + y, 0) / a.length;
const sd = (a) => { const m = mean(a); return Math.sqrt(a.reduce((x, y) => x + (y - m) * (y - m), 0) / Math.max(1, a.length - 1)); };
const pct = (a, q) => { const s = a.slice().sort((x, y) => x - y); return s[Math.min(s.length - 1, Math.floor(q * s.length))]; };

function summarize(r) {
  const T = r.turns;
  const perTurn = [];
  for (let t = 0; t < T; t++) {
    const d = r.dmg.map((w) => w[t]);
    const lv = r.lvl.map((w) => w[t]);
    perTurn.push({
      turn: t + 1, mean: mean(d), sd: sd(d), p10: pct(d, 0.1), p50: pct(d, 0.5), p90: pct(d, 0.9),
      exp: mean(r.exp.map((w) => w[t])),
      lvlStart: [0, 1, 2].map((L) => lv.filter((x) => x === L).length / lv.length),
      redRate: mean(r.red.map((w) => w[t])),
      disc: mean(r.disc.map((w) => w[t])),
    });
  }
  const wave3 = r.dmg.map((w) => w.slice(0, Math.min(3, T)).reduce((a, b) => a + b, 0));
  const total = r.dmg.map((w) => w.reduce((a, b) => a + b, 0));
  const firstRed = [];
  for (let t = 0; t <= T; t++) firstRed.push(0);
  for (const w of r.red) { const i = w.indexOf(1); firstRed[i < 0 ? T : i]++; }
  return {
    perTurn, perTurnMean: mean(r.dmg.flat()), wave3Mean: mean(wave3), wave3Sd: sd(wave3), totalMean: mean(total),
    firstRed: firstRed.map((c) => c / r.N), redAny: 1 - firstRed[T] / r.N,
  };
}

// Kill turn for an HP: first turn whose cumulative damage reaches it (Infinity: not cleared).
function killStats(r, hp) {
  const kt = r.dmg.map((w) => { let c = 0; for (let t = 0; t < w.length; t++) { c += w[t]; if (c >= hp) return t + 1; } return Infinity; });
  const cleared = kt.filter((x) => x !== Infinity);
  const byTurn = []; for (let t = 1; t <= r.turns; t++) byTurn.push(kt.filter((x) => x <= t).length / kt.length);
  return { hp, clear: cleared.length / kt.length, meanTurns: cleared.length ? mean(cleared) : null, byTurn };
}

module.exports = { build, runWaves, summarize, killStats, mean, sd, pct };
