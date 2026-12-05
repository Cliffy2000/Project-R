// Run against the first round of card fixes (frozen here; lib/variants.js now holds the final ones).
const { C2_RULES, C2_CARDS, merge } = require('../lib/variants');
const ROUND1 = {
  slash: { values: { d: 32 } }, jab: { values: { d: 18 } }, cross_slash: { values: { d: 20 } },
  cleave: { values: { d: 60 } }, dragon_blade: { values: { d: 30 } },
  discharge: { values: { m: 5 } }, storm_call: { values: { d: 15 } }, conductor: { values: { n: 5 } },
  arrowstorm: { values: { d: 16 } }, piercing_arrow: { values: { d: 12 } },
  spark: { values: { d: 10 } }, chain_lightning: { values: { d: 20 } },
  insight_rune: { cost: 0 }, tally_rune: { cost: 0 },
};
const base = merge(C2_CARDS, ROUND1);
const R = (...o) => Object.assign({}, C2_RULES, ...o);
const C = (...o) => o.reduce((a, b) => merge(a, b), base);
const f1 = { insight_rune: { values: { n: 3 } }, discharge: { values: { m: 4 } }, storm_call: { values: { d: 18 } }, arrowstorm: { values: { per: 4 } }, cleave: { values: { d: 54 } } };
module.exports = {
  v2: { rules: R(), cards: C() },
  F1: { rules: R(), cards: C(f1) },
  F2_slash30: { rules: R(), cards: C(f1, { slash: { values: { d: 30 } } }) },
  F3_slash30_pursuit13: { rules: R(), cards: C(f1, { slash: { values: { d: 30 } }, pursuit: { values: { d: 13 } } }) },
  F4_slash30_mage1: { rules: R({ mageLevels: 1 }), cards: C(f1, { slash: { values: { d: 30 } } }) },
  F5_slash30_dis5: { rules: R(), cards: C(f1, { slash: { values: { d: 30 } }, discharge: { values: { m: 5 } } }) },
};
module.exports.__ruleset = 'v1'; // run on the v1 draft (history copies)
