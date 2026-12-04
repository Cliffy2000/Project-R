'use strict';
// Exact expected values (no sampling): plays a fixed card sequence from a chosen state with crits
// replaced by their expectation (rounding included). Same engine as the Monte Carlo.
const { Engine } = require('./engine');

// state: { level, prog, combo, chain, actions, vulnerable, copies: {id: n} }
function evSeq(set, ids, state = {}) {
  const filler = Object.entries(state.copies || {}).flatMap(([id, n]) => Array(Math.max(0, n - ids.filter((x) => x === id).length)).fill(id));
  const eng = new Engine(set, ids.concat(filler), { ev: true });
  eng.startWave();
  eng.planning = true;
  eng.hand = eng.deck.slice(0, ids.length);
  eng.drawPile = eng.deck.slice(ids.length);
  eng.discard = [];
  eng.level = state.level || 0;
  eng.prog = state.prog || 0;
  eng.combo = state.combo || 0;
  eng.chain = state.chain || 0;
  eng.actions = state.actions === undefined ? 99 : state.actions;
  if (state.vulnerable) eng.buffs.push({ changes: 'vulnerable', amount: () => state.vulnerable, appliesTo: null, lasts: 'thisTurn', uses: -1, firstPlay: 0, turn: eng.turn, usedOnPlay: 0 });
  const a0 = eng.actions;
  const steps = [];
  for (const card of eng.hand.slice()) {
    const s0 = eng.score;
    const c0 = eng.combo;
    const l0 = eng.level;
    const p0 = eng.prog;
    eng.play(card);
    steps.push({ id: card.def.id, dmg: eng.score - s0, comboGain: eng.combo - c0, level: l0, levelAfter: eng.level, progBefore: p0, progAfter: eng.prog });
  }
  return { dmg: eng.score, actions: a0 - eng.actions, steps, level: eng.level, prog: eng.prog, combo: eng.combo };
}

// Fervor points one play of a card adds (its hits x its keyword's fervor), with extra hits.
function fervorPoints(set, id, extraHits = 0) {
  const def = set.cards[id];
  if (!def.isElfAttack) return 0;
  const kw = set.rules.keywords[def.firstKw];
  return (def.baseHits + extraHits) * ((kw && kw.fervor) || 0);
}

module.exports = { evSeq, fervorPoints };
