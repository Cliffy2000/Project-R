'use strict';
// Human-like player archetypes. All of them look only at their hand (never at the draw pile's
// order). Planning runs on engine copies in expected-value mode with random draws skipped.
//
//  casual  : plays free cards first, then whatever shows the biggest number right now; supports
//            when nothing else is left. Never discards.
//  typical : picks which hand cards to play (the best-scoring subset), but always plays them in a
//            fixed "sensible" order: setup buffs, Combo supports, elf builders (draw cards, then
//            the most hits first), the lightning run (chain readers late), Combo payoffs, Discharge
//            last; next-card buffs go right before the card they help most; Iai Slash's free card
//            is the most expensive sword. Discards cards that are dead in this hand. Ignores fervor
//            when ordering and does not hold anything back.
//  red     : aggressive red-chaser. Same subset choice, but orders fervor builders first (most fervor
//            per action), then Iai Slash (to tip into red), then the big hits; never plays Dragon
//            Blade below red; values ending the turn at a higher fervor level.
//  expert  : reference ceiling (not a target): full search over play orders each decision, with the
//            same end-of-turn level values.

const GROUP_ORDER = ['A', 'B', 'C', 'P', 'D', 'E0', 'E1', 'E2', 'T', 'E3', 'F', 'G', 'H'];

function group(def) {
  if (!def.isAttack) {
    if (def.isLightning) return 'E0'; // Conductor: opens the lightning run
    if (def.levelUp || def.turnBuffs.length) return 'A'; // Iai Slash, Tailwind
    if (def.readsHits) return 'T'; // Tally Rune: after the builders, before the Combo payoffs
    if (def.nextBuffs.length) return 'N'; // Updraft, Rune of Many, Rune of Echo
    return 'B'; // Gather Rune, Insight Rune
  }
  if (def.resetsCombo) return 'H';
  if (def.nextBuffs.length) return 'N'; // Gale
  if (def.isElfAttack) return def.readsCombo ? 'F' : 'C';
  if (def.isLightning) {
    if (def.readsCombo) return def.cost >= 2 ? 'G' : 'E3';
    return def.readsChain ? 'E2' : 'E1';
  }
  return def.readsCombo ? 'G' : 'D';
}

function isRedPayoff(def, P) {
  // big hits held for red: single-hit elf attacks that don't draw (Longshot, Slash, Heavy Shot,
  // Cleave), plus replay-at-red and come-back-at-red cards
  return def.isElfAttack && !def.readsCombo && ((def.baseHits === 1 && !def.draws) || def.replaysAtRed > 0 || def.toHandOnFirstRed);
}

function within(a, b, g) {
  const A = a.def; const B = b.def;
  if (g === 'C' || g === 'E1') {
    if (A.draws !== B.draws) return A.draws ? -1 : 1;
    if (A.baseHits !== B.baseHits) return B.baseHits - A.baseHits;
    return B.cost - A.cost;
  }
  return B.baseTotal - A.baseTotal;
}

// Put next-card buffs right before the card they help most.
function insertBuffs(list, nexts) {
  for (const n of nexts) {
    const b = n.def.nextBuffs[0];
    let best = -1;
    let bestScore = -Infinity;
    for (let i = 0; i < list.length; i++) {
      const t = list[i].def;
      if (!t.isAttack || (b.appliesTo && !t.tagSet.has(b.appliesTo))) continue;
      const s = b.changes === 'replays' ? t.baseTotal : t.baseFirstHit + (t.readsCombo ? 10 : 0);
      if (s >= bestScore - 1e-9) { bestScore = s; best = i; }
    }
    if (best >= 0) list.splice(best, 0, n);
    else if (n.def.isAttack) { const k = list.findIndex((c) => GROUP_ORDER.indexOf(group(c.def)) > GROUP_ORDER.indexOf('D')); list.splice(k < 0 ? list.length : k, 0, n); }
    else list.unshift(n);
  }
  return list;
}

// Cost buffs (Iai Slash: next sword card free): the most expensive matching card right after it.
function placeCostTargets(list) {
  for (let i = 0; i < list.length; i++) {
    const cb = list[i].def.nextBuffs.find((b) => b.changes === 'cost');
    if (!cb) continue;
    let best = -1;
    for (let j = i + 1; j < list.length; j++) {
      const t = list[j].def;
      if (cb.appliesTo && !t.tagSet.has(cb.appliesTo)) continue;
      if (best < 0 || t.cost > list[best].def.cost || (t.cost === list[best].def.cost && t.baseTotal > list[best].def.baseTotal)) best = j;
    }
    if (best > i + 1) { const [c] = list.splice(best, 1); list.splice(i + 1, 0, c); }
  }
  return list;
}

function typicalOrder(cards) {
  const groups = {};
  const nexts = [];
  for (const c of cards) {
    const g = group(c.def);
    if (g === 'N') nexts.push(c); else (groups[g] || (groups[g] = [])).push(c);
  }
  const list = [];
  for (const g of GROUP_ORDER) if (groups[g]) list.push(...groups[g].sort((a, b) => within(a, b, g)));
  return placeCostTargets(insertBuffs(list, nexts));
}

function redOrder(cards, P, eng) {
  const groups = {};
  const nexts = [];
  for (const c of cards) {
    let g = group(c.def);
    if (g === 'C' && isRedPayoff(c.def, P)) g = 'P';
    if (g === 'A' && c.def.levelUp) g = 'LU';
    if (g === 'N') nexts.push(c); else (groups[g] || (groups[g] = [])).push(c);
  }
  const fpa = (d) => (d.baseHits * (d.firstKw ? (P.kwFervor[d.firstKw] || 0) : 0)) / Math.max(1, d.cost);
  const list = [];
  const order = ['A', 'B', 'C', 'P', 'D', 'E0', 'E1', 'E2', 'T', 'E3', 'F', 'G', 'H'];
  for (const g of order) {
    if (!groups[g]) continue;
    let arr = groups[g];
    if (g === 'C') arr = arr.sort((a, b) => (a.def.draws !== b.def.draws ? (a.def.draws ? -1 : 1) : fpa(b.def) - fpa(a.def)));
    else if (g === 'P') arr = arr.sort((a, b) => b.def.baseTotal * (1 + b.def.replaysAtRed) - a.def.baseTotal * (1 + a.def.replaysAtRed));
    else arr = arr.sort((a, b) => within(a, b, g));
    list.push(...arr);
  }
  insertBuffs(list, nexts);
  // Level-up cards (Iai Slash) are held for the moment the gauge is yellow, to tip it into red
  // (or played as soon as it is red); if it never gets there, just before the big hits.
  for (const lu of groups.LU || []) {
    let at = list.findIndex((c) => isRedPayoff(c.def, P));
    if (at < 0) at = list.length;
    const k = eng.clonePlan();
    for (let i = 0; i <= list.length; i++) {
      if (k.level >= 2) { at = Math.min(at, i); break; }
      if (i === list.length || i >= at) break;
      const c = list[i];
      if (k.hand.indexOf(c) < 0 || k.cost(c) > k.actions) break;
      k.play(c);
    }
    list.splice(at, 0, lu);
  }
  return placeCostTargets(list);
}

// ---------- evaluation ----------

function endLevelValue(c, eng, P) {
  if (!P.levelValue || !eng.R.fervor || eng.turn >= eng.turnsInWave) return 0;
  const lvl = c.level === 3 ? eng.R.redDropTo : c.level;
  let v = P.levelValue[lvl] || 0;
  // progress that carries (v2 rules) is worth its share of the way to the next level
  if (eng.R.keepProgress && c.level < 3 && P.levelValue[lvl + 1] !== undefined) v += (c.prog / eng.R.pointsToNext[lvl]) * (P.levelValue[lvl + 1] - v);
  return v;
}

function simSeq(eng, seq, P) {
  const c = eng.clonePlan();
  const s0 = c.score;
  const a0 = c.actions;
  for (const card of seq) {
    if (c.state !== 'fight') break;
    if (c.hand.indexOf(card) < 0) return null;
    if (c.cost(card) > c.actions) return null;
    if (P.holdForRed && card.def.toHandOnFirstRed && c.level < 3) return null;
    c.play(card);
  }
  const dmg = c.score - s0;
  return { dmg, val: dmg + P.drawBonus * c.plannedDraws + endLevelValue(c, eng, P), used: a0 - c.actions, n: seq.length };
}

function enumerate(eng, P) {
  const hand = eng.hand;
  const n = hand.length;
  const res = [];
  const orderFn = P.order === 'red' ? (cs) => redOrder(cs, P, eng) : typicalOrder;
  for (let mask = 1; mask < (1 << n); mask++) {
    const cards = [];
    for (let i = 0; i < n; i++) if (mask & (1 << i)) cards.push(hand[i]);
    const seq = orderFn(cards);
    const r = simSeq(eng, seq, P);
    if (r) res.push({ mask, seq, val: r.val, used: r.used, n: cards.length });
  }
  return res;
}

function bestOf(res) {
  let best = null;
  for (const r of res) {
    if (!best || r.val > best.val + 1e-6 || (Math.abs(r.val - best.val) <= 1e-6 && r.n > best.n)) best = r;
  }
  return best;
}

function planSubset(eng, P) {
  const best = bestOf(enumerate(eng, P));
  return best ? best.seq.slice() : [];
}

function planExpert(eng, P) {
  let best = { val: -Infinity, seq: [] };
  const root = eng.clonePlan();
  const s0 = root.score;
  const seq = [];
  (function dfs(c) {
    const v = (c.score - s0) + P.drawBonus * c.plannedDraws + endLevelValue(c, eng, P);
    if (v > best.val + 1e-6) best = { val: v, seq: seq.slice() };
    if (c.state !== 'fight') return;
    const seen = new Set();
    for (const card of c.hand) {
      if (seen.has(card.def.id)) continue;
      seen.add(card.def.id);
      if (c.cost(card) > c.actions) continue;
      const k = c.clonePlan();
      k.play(card);
      seq.push(card);
      dfs(k);
      seq.pop();
    }
  })(root);
  return best.seq;
}

// ---------- discards ----------

function discardPhase(eng, P) {
  const perTurn = eng.boss ? 1 : 2;
  const ref = eng.R.ref;
  for (let k = 0; k < perTurn && eng.discardsLeft > 0; k++) {
    const res = enumerate(eng, P.discardEval || P);
    if (!res.length) return;
    const hand = eng.hand;
    let worst = null;
    let worstV = Infinity;
    for (let i = 0; i < hand.length; i++) {
      const bit = 1 << i;
      const cost = eng.cost(hand[i]);
      let withX = -Infinity;
      let without = 0;
      for (const r of res) {
        if (r.mask & bit) { if (r.val > withX) withX = r.val; } else if (r.used <= eng.actions - cost && r.val > without) without = r.val;
      }
      const cv = (withX === -Infinity ? 0 : withX - without) / Math.max(1, cost);
      if (cv < worstV) { worstV = cv; worst = hand[i]; }
    }
    if (worst && worstV < P.deadFrac * ref) eng.discardCards([worst]);
    else return;
  }
}

// ---------- casual ----------

function casualPick(eng) {
  const playable = eng.hand.filter((c) => eng.cost(c) <= eng.actions);
  if (!playable.length) return null;
  const free = playable.find((c) => eng.cost(c) === 0);
  if (free) return free;
  let best = null;
  let bestV = 0;
  for (const c of playable) {
    if (!c.def.isAttack) continue;
    const k = eng.clonePlan();
    const s0 = k.score;
    k.play(c);
    const v = k.score - s0;
    if (v > bestV + 1e-9) { bestV = v; best = c; }
  }
  if (best) return best;
  return playable.find((c) => c.def.draws) || playable[0];
}

// ---------- turn driver ----------

const PRESETS = {
  casual: { kind: 'casual' },
  typical: { kind: 'subset', order: 'typical', drawBonus: 0.25, deadFrac: 0.5, levelValue: null, holdForRed: false },
  red: { kind: 'subset', order: 'red', drawBonus: 0.25, deadFrac: 0.5, levelValue: [0, 0.3, 0.75, 1.5], holdForRed: true },
  expert: { kind: 'expert', drawBonus: 0.25, deadFrac: 0.5, levelValue: [0, 0.3, 0.75, 1.5] },
};

// Values are given per "ref" (the basic 1-action card's damage) and scaled to the rule set.
function makePlayer(name, set, over = {}) {
  const base = Object.assign({}, PRESETS[name], over);
  const ref = set.rules.ref;
  const P = Object.assign({}, base);
  P.name = name;
  P.drawBonus = (base.drawBonus || 0) * ref;
  if (base.levelValue) P.levelValue = base.levelValue.map((v) => v * ref);
  P.kwFervor = {};
  for (const [k, v] of Object.entries(set.rules.keywords)) P.kwFervor[k] = v.fervor || 0;
  if (P.kind === 'expert') P.discardEval = Object.assign({}, PRESETS.typical, { name: 'typical', drawBonus: P.drawBonus, levelValue: P.levelValue, kwFervor: P.kwFervor, deadFrac: P.deadFrac });
  P.playTurn = (eng) => playTurn(eng, P);
  return P;
}

function playTurn(eng, P) {
  if (P.kind === 'casual') {
    for (let g = 0; g < 40 && eng.state === 'fight'; g++) {
      const c = casualPick(eng);
      if (!c) break;
      eng.play(c);
    }
    return;
  }
  discardPhase(eng, P);
  let plan = null;
  let epoch = -1;
  for (let g = 0; g < 40 && eng.state === 'fight'; g++) {
    if (!plan || !plan.length || eng.handEpoch !== epoch) {
      plan = P.kind === 'expert' ? planExpert(eng, P) : planSubset(eng, P);
      epoch = eng.handEpoch;
      if (!plan.length) break;
    }
    const card = plan.shift();
    if (eng.hand.indexOf(card) < 0 || eng.cost(card) > eng.actions) { plan = null; epoch = -1; continue; }
    eng.play(card);
  }
}

module.exports = { makePlayer, typicalOrder, redOrder, group, PRESETS };
