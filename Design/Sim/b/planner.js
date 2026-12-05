// Turn planner (expectimax over play orders and in-turn draws; crits taken in exact
// expectation), a discard phase, the naive policy, and the carried-state value tables.
'use strict';
const E = require('./engine');

// ---------- Value of what a turn leaves behind ----------
// env.V.L[k][lvl]: extra expected damage over the k turns left when the next turn starts at
// fervor lvl (0 none, 1 white, 2 yellow) instead of none. V.H[k]: per carried "+1 hit to the
// next elf attack" buff. V.C[k]: per carried "next sword card free" buff.
function endValue(S, env) {
  const k = env.k;
  if (k <= 0 || !env.V) return 0;
  const V = env.V, kk = Math.min(k, V.L.length - 1);
  let v = 0;
  if (env.rules.fervor) {
    if (V.P) { // v2: value by total fervor points carried (none 0-5, white 6-11, yellow 12-19)
      const g = E.gaugeAfterTurnEnd(S.lvl, S.prog, env.rules), need = env.rules.fervor.need;
      let pts = g[1]; for (let i = 0; i < g[0]; i++) pts += need[i];
      v += V.P[kk][Math.min(pts, V.P[kk].length - 1)];
    } else v += V.L[kk][E.levelAfterTurnEnd(S.lvl, env.rules)];
  }
  for (const b of S.buffs) {
    if (b.def.lasts !== 'nextCard') continue;
    if (b.def.changes === 'hits') v += V.H[kk] * b.def.amount(() => 0);
    else if (b.def.changes === 'cost') v += V.C[kk];
  }
  return v;
}

// ---------- Full search ----------
function search(S, M, env) {
  const key = S.key(env.deck.readsHits);
  const m = M.get(key);
  if (m !== undefined) return m.v;
  env.nodes++;
  const { rules, deck } = env;
  let best = endValue(S, env), ba = -1;
  for (let t = 0; t < deck.T; t++) {
    if (S.h[t] === 0) continue;
    const card = deck.cards[t];
    if (E.costOf(S, card, deck) > S.act) continue;
    const S2 = S.clone();
    const res = E.play(S2, t, rules, deck, null);
    const v = res.e + afterDraws(S2, res.draws, 0, M, env);
    if (v > best + 1e-9) { best = v; ba = t; }
  }
  M.set(key, { v: best, a: ba });
  return best;
}
function afterDraws(S, draws, i, M, env) {
  const hs = env.rules.handSize;
  let bonus = 0;
  for (; i < draws.length; i++) {
    const d = draws[i];
    if (d >= 0) { E.drawSpecific(S, d, hs); continue; }
    if (S.hn >= hs) continue;
    if (S.pn === 0) { if (S.dn === 0) continue; E.reshuffle(S); }
    if (env.proxy) { bonus += env.drawValue; continue; }
    // chance node
    let v = 0; const pn = S.pn;
    for (let t = 0; t < S.p.length; t++) {
      const c = S.p[t]; if (!c) continue;
      const S3 = S.clone(); E.moveDraw(S3, t);
      v += (c / pn) * afterDraws(S3, draws, i + 1, M, env);
    }
    return v;
  }
  return bonus + (env.proxy ? proxySearch(S, M, env) : search(S, M, env));
}

// Proxy for the discard decision: same search, in-turn draws not resolved (each worth drawValue).
function proxySearch(S, M, env) {
  const key = S.key(env.deck.readsHits);
  const m = M.get(key);
  if (m !== undefined) return m.v;
  env.nodes++;
  const { rules, deck } = env;
  let best = endValue(S, env);
  for (let t = 0; t < deck.T; t++) {
    if (S.h[t] === 0) continue;
    const card = deck.cards[t];
    if (E.costOf(S, card, deck) > S.act) continue;
    const S2 = S.clone();
    const res = E.play(S2, t, rules, deck, null);
    const v = res.e + afterDraws(S2, res.draws, 0, M, env);
    if (v > best + 1e-9) best = v;
  }
  M.set(key, { v: best, a: -1 });
  return best;
}
function proxyRoot(S, env) {
  const deck = env.deck;
  let key = String.fromCharCode.apply(null, S.h) + S.lvl + ',' + S.red + ',' + env.k;
  for (const t of deck.specTargets) key += S.p[t] > 0 ? '1' : '0';
  for (const b of S.buffs) key += '|' + b.def.id + ':' + b.u;
  const c = env.proxyCache.get(key);
  if (c !== undefined) return c;
  const was = env.proxy; env.proxy = true;
  const v = proxySearch(S, new Map(), env);
  env.proxy = was;
  env.proxyCache.set(key, v);
  return v;
}

// ---------- Discards (turn start, one card at a time) ----------
function discardPhase(S, env, rng) {
  let used = 0;
  const hs = env.rules.handSize;
  while (S.dis > 0) {
    const lam = env.k === 0 || S.dis > env.k ? 0 : env.lambda;
    const base = proxyRoot(S, env);
    let bestGain = 0, bx = -1;
    for (let x = 0; x < env.deck.T; x++) {
      if (!S.h[x]) continue;
      const S1 = S.clone();
      S1.h[x]--; S1.hn--; S1.d[x]++; S1.dn++; S1.dis--;
      if (S1.pn === 0) E.reshuffle(S1);
      let est = 0; const pn = S1.pn;
      if (pn === 0) continue;
      for (let y = 0; y < S1.p.length; y++) {
        const c = S1.p[y]; if (!c) continue;
        const S2 = S1.clone(); E.moveDraw(S2, y);
        est += (c / pn) * proxyRoot(S2, env);
      }
      const gain = est - base;
      if (gain > bestGain) { bestGain = gain; bx = x; }
    }
    if (bx < 0 || bestGain <= lam) break;
    S.h[bx]--; S.hn--; S.d[bx]++; S.dn++; S.dis--;
    E.drawRandom(S, rng, hs);
    used++;
  }
  return used;
}

// ---------- Executing a turn ----------
function plannerTurn(S, env, rng, opts = {}) {
  const { rules, deck } = env;
  const discards = opts.noDiscard ? 0 : discardPhase(S, env, rng);
  const M = new Map();
  const root = search(S, M, env);
  let real = 0, exp = 0; const line = [];
  for (;;) {
    let node = M.get(S.key(deck.readsHits));
    if (!node) { search(S, M, env); node = M.get(S.key(deck.readsHits)); }
    if (node.a < 0) break;
    if (opts.stats) { opts.stats.plays[node.a]++; opts.stats.act[node.a] += E.costOf(S, deck.cards[node.a], deck); }
    const res = E.play(S, node.a, rules, deck, rng);
    if (opts.stats) { opts.stats.dmg[node.a] += res.r; opts.stats.byLvl[node.a * 4 + res.lvl] += res.r; opts.stats.playsLvl[node.a * 4 + res.lvl]++; }
    real += res.r; exp += res.e; line.push(deck.ids[node.a]);
    for (const d of res.draws) { if (d >= 0) E.drawSpecific(S, d, rules.handSize); else E.drawRandom(S, rng, rules.handSize); }
  }
  return { real, exp, root, line, discards, nodes: M.size };
}

function naiveTurn(S, env, rng, opts = {}) {
  const { rules, deck } = env;
  let real = 0, exp = 0; const line = [];
  for (;;) {
    let bt = -1, be = -1;
    for (let t = 0; t < deck.T; t++) {
      if (!S.h[t]) continue;
      const card = deck.cards[t];
      if (E.costOf(S, card, deck) > S.act) continue;
      const S2 = S.clone();
      const e = card.isAttack ? E.play(S2, t, rules, deck, null).e : 0;
      if (e > be) { be = e; bt = t; }
    }
    if (bt < 0) break;
    if (opts.stats) { opts.stats.plays[bt]++; opts.stats.act[bt] += E.costOf(S, deck.cards[bt], deck); }
    const res = E.play(S, bt, rules, deck, rng);
    if (opts.stats) { opts.stats.dmg[bt] += res.r; opts.stats.byLvl[bt * 4 + res.lvl] += res.r; opts.stats.playsLvl[bt * 4 + res.lvl]++; }
    real += res.r; exp += res.e; line.push(deck.ids[bt]);
    for (const d of res.draws) { if (d >= 0) E.drawSpecific(S, d, rules.handSize); else E.drawRandom(S, rng, rules.handSize); }
  }
  return { real, exp, root: exp, line, discards: 0, nodes: 0 };
}

// ---------- Estimating the carried-state values ----------
function findBuff(deck, changes) {
  for (const c of deck.cards) {
    const stack = [...c.effects];
    while (stack.length) {
      const s = stack.pop();
      if (s.op === 'buff' && s.changes === changes && s.lasts === 'nextCard') return { def: s, vals: c.values };
      if (s.steps) stack.push(...s.steps);
    }
  }
  return null;
}
function estimateV(rules, deck, opts = {}) {
  const N = opts.samples || 200, K = opts.K || 3;
  const rng = E.mkRng(opts.seed || 12345);
  const V = { L: [[0, 0, 0]], H: [0], C: [0] };
  const hb = findBuff(deck, 'hits'), cb = findBuff(deck, 'cost');
  const carry = rules.fervor && rules.fervor.progressCarries;
  const need = rules.fervor ? rules.fervor.need : [6, 6, 8];
  const NP = need[0] + need[1] + need[2];
  const ptState = (pt) => (pt < need[0] ? [0, pt] : pt < need[0] + need[1] ? [1, pt - need[0]] : [2, Math.min(pt - need[0] - need[1], need[2] - 1)]);
  let conds;
  if (!rules.fervor) conds = [{ lvl: 0, prog: 0 }];
  else if (carry) conds = Array.from({ length: NP }, (_, pt) => { const [l, p] = ptState(pt); return { lvl: l, prog: p }; });
  else conds = [{ lvl: 0, prog: 0 }, { lvl: 1, prog: 0 }, { lvl: 2, prog: 0 }];
  const nBase = conds.length;
  const buffAt = carry ? need[0] + need[1] : 0; // v2 decks sit at yellow from turn 2: buffs are valued there
  if (hb && rules.fervor) conds.push(Object.assign({}, conds[buffAt], { buff: hb }));
  if (cb && rules.fervor) conds.push(Object.assign({}, conds[buffAt], { buff: cb }));
  if (carry) V.P = [new Array(NP).fill(0)];
  if (!rules.fervor) {
    for (let k = 1; k <= K; k++) { V.L.push([0, 0, 0]); V.H.push(0); V.C.push(0); }
    return V;
  }
  for (let k = 1; k <= K; k++) {
    const sums = conds.map(() => 0);
    for (let n = 0; n < N; n++) {
      const S0 = E.newWave(deck, rules);
      E.startTurn(S0, rules, rng);
      conds.forEach((c, i) => {
        const S = S0.clone();
        S.lvl = c.lvl; S.prog = c.prog || 0;
        if (c.buff) S.buffs.push({ def: c.buff.def, vals: c.buff.vals, u: c.buff.def.uses > 0 ? c.buff.def.uses : -1, fp: 0, up: 0 });
        const env = { rules, deck, V, k: k - 1, nodes: 0, drawValue: 0, proxyCache: new Map() };
        sums[i] += search(S, new Map(), env);
      });
    }
    const mean = sums.map((s) => s / N);
    let L;
    if (carry) {
      const P = mean.slice(0, nBase).map((m) => m - mean[0]);
      V.P.push(P);
      L = [0, P[need[0]], P[need[0] + need[1]]];
    } else L = [0, mean[1] - mean[0], mean[2] - mean[0]];
    let i = nBase;
    const H = hb ? mean[i++] - mean[buffAt] : 0;
    const C = cb ? mean[i++] - mean[buffAt] : 0;
    V.L.push(L); V.H.push(H); V.C.push(C);
  }
  return V;
}

module.exports = { search, plannerTurn, naiveTurn, estimateV, discardPhase, proxyRoot, endValue };
