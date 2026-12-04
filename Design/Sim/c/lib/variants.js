'use strict';
// Named rule / card variants, so every experiment can be rerun on a changed draft.
// A variant is loadSet() options; 'v1' is Design/Draft as written. New cards.json versions:
// point cardsFile / keywordsFile at them (or edit the draft files) and rerun.
const { loadSet } = require('./data');

// The recommended rule package (REPORT.md, Q8): red is a one-card finisher that empties the gauge,
// progress carries over between turns, cheaper levels, one red bonus hit, white/yellow bonuses for
// the mage too.
const V2_RULES = { redRule: 'B', redSpendTo: 0, keepProgress: true, pointsToNext: [4, 4, 6], redBonusHits: 1, mageLevels: 2 };
// sword attacks x0.8 (they fill fervor twice as fast), Iai Slash's vulnerable 50% -> 25%
const V2_CARDS = {
  slash: { values: { d: 29 } }, jab: { values: { d: 16 } }, pursuit: { values: { d: 14 } }, blade_dance: { values: { d: 13 } },
  cross_slash: { values: { d: 18 } }, cleave: { values: { d: 72 } }, afterimage: { values: { d: 19 } }, dragon_blade: { values: { d: 24 } },
  iai_slash: { values: { v: 0.25 } },
};
// Card-level fixes on top of v2a, from the v2a swap tests (REPORT.md, Q8).
// (two rounds: v2a swap tests, then the v2 round-1 swap tests and a parity sweep, sweeps/s9.js)
const V2_CARD_FIXES = {
  slash: { values: { d: 30 } }, jab: { values: { d: 18 } }, cross_slash: { values: { d: 20 } },
  cleave: { values: { d: 54 } }, dragon_blade: { values: { d: 30 } },
  discharge: { values: { m: 5 } }, storm_call: { values: { d: 18 } }, conductor: { values: { n: 5 } },
  arrowstorm: { values: { d: 16, per: 4 } }, piercing_arrow: { values: { d: 12 } },
  spark: { values: { d: 10 } }, chain_lightning: { values: { d: 20 } },
  insight_rune: { cost: 0, values: { n: 3 } }, tally_rune: { cost: 0 },
};
const merge = (a, b) => { const o = {}; for (const k of new Set([...Object.keys(a), ...Object.keys(b)])) o[k] = Object.assign({}, a[k] || {}, b[k] || {}, { values: Object.assign({}, (a[k] || {}).values || {}, (b[k] || {}).values || {}) }); return o; };
const VARIANTS = {
  live: { kind: 'live' },
  v1: { kind: 'draft' },
  v1B: { kind: 'draft', rules: { redRule: 'B' } },
  v2a: { kind: 'draft', rules: V2_RULES, cards: V2_CARDS },
  v2: { kind: 'draft', rules: V2_RULES, cards: merge(V2_CARDS, V2_CARD_FIXES) },
  v2_defaultRed: { kind: 'draft', rules: Object.assign({}, V2_RULES, { redRule: 'default' }), cards: merge(V2_CARDS, V2_CARD_FIXES) },
};

const cache = new Map();
// name: a registered variant, or def: an inline variant (loadSet options with kind)
function variantSet(name, def) {
  const key = def ? `${name}:${JSON.stringify(def)}` : name;
  if (!cache.has(key)) {
    const v = def || VARIANTS[name];
    if (!v) throw new Error(`no variant ${name}`);
    cache.set(key, loadSet(v.kind || 'draft', v));
  }
  return cache.get(key);
}

module.exports = { VARIANTS, variantSet, V2_RULES, V2_CARDS, V2_CARD_FIXES, merge };
