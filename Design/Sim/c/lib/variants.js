'use strict';
// Named rule / card variants, so every experiment can be rerun on a changed draft.
// A variant is loadSet() options; 'v1' is Design/Draft as written. New cards.json versions:
// point cardsFile / keywordsFile at them (or edit the draft files) and rerun.
const { loadSet } = require('./data');

// Simulation C's own package from the v1 report ("c2", formerly called v2 in that report), built
// on the v1 cards and rules. Kept for reproducibility; the draft's v2 is the ruleset 'v2' default.
// The recommended rule package (v1 report, Q8): red is a one-card finisher that empties the gauge,
// progress carries over between turns, cheaper levels, one red bonus hit, white/yellow bonuses for
// the mage too.
const C2_RULES = { redRule: 'B', redSpendTo: 0, keepProgress: true, pointsToNext: [4, 4, 6], redBonusHits: 1, mageLevels: 2 };
// sword attacks x0.8 (they fill fervor twice as fast), Iai Slash's vulnerable 50% -> 25%
const C2_CARDS = {
  slash: { values: { d: 29 } }, jab: { values: { d: 16 } }, pursuit: { values: { d: 14 } }, blade_dance: { values: { d: 13 } },
  cross_slash: { values: { d: 18 } }, cleave: { values: { d: 72 } }, afterimage: { values: { d: 19 } }, dragon_blade: { values: { d: 24 } },
  iai_slash: { values: { v: 0.25 } },
};
// Card-level fixes on top of v2a, from the v2a swap tests (REPORT.md, Q8).
// (two rounds: v2a swap tests, then the v2 round-1 swap tests and a parity sweep, sweeps/s9.js)
const C2_CARD_FIXES = {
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
  v1: { kind: 'draft', ruleset: 'v1' },
  v1B: { kind: 'draft', ruleset: 'v1', rules: { redRule: 'B' } },
  c2a: { kind: 'draft', ruleset: 'v1', rules: C2_RULES, cards: C2_CARDS },
  c2: { kind: 'draft', ruleset: 'v1', rules: C2_RULES, cards: merge(C2_CARDS, C2_CARD_FIXES) },
  // the draft v2 (Design/Draft as it is now), and its variant with v1's red rule for comparison
  v2: { kind: 'draft', ruleset: 'v2' },
  v2_redLastsTurn: { kind: 'draft', ruleset: 'v2', rules: { redRule: 'default' } },
  // sim C's card-only changes on draft v2 (v2 report, Q6)
  v2c: { kind: 'draft', ruleset: 'v2', cards: {
    rune_of_many: { values: { per: 5 } }, rune_of_echo: { values: { per: 15 } },
    cross_slash: { values: { d: 18 } }, cleave: { values: { d: 38 } }, arrowstorm: { values: { per: 7 } },
  } },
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

module.exports = { VARIANTS, variantSet, C2_RULES, C2_CARDS, C2_CARD_FIXES, merge };
