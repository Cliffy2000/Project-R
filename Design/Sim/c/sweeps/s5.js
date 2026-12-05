const B0 = { redRule: 'B', redSpendTo: 0 };
const K = { keepProgress: true };
const R = (...o) => Object.assign({}, ...o);
const C = (...o) => Object.assign({}, ...o);
const iai25 = { iai_slash: { values: { v: 0.25 } } };
const swordM10 = { slash: { values: { d: 32 } }, jab: { values: { d: 18 } }, pursuit: { values: { d: 16 } }, blade_dance: { values: { d: 14 } }, cross_slash: { values: { d: 20 } } };
const lightUp = { spark: { values: { d: 10 } }, chain_lightning: { values: { d: 22 } }, thunderbolt: { values: { d: 28 } }, static_charge: { values: { d: 12 } }, storm_call: { values: { d: 14 } } };
module.exports = {
  v1: {},
  B0_keep_iai25: { rules: R(B0, K), cards: C(iai25) },
  B0_keep_iai25_swM10: { rules: R(B0, K), cards: C(iai25, swordM10) },
  A_B0_keep_iai25_swM10_lightUp: { rules: R(B0, K), cards: C(iai25, swordM10, lightUp) },
  B_B0_keep_iai25_swM10_m2: { rules: R(B0, K, { mageLevels: 2 }), cards: C(iai25, swordM10) },
  C_B0_keep_a2_iai25_m2_swM10: { rules: R(B0, K, { mageLevels: 2 }), keywordFervor: { arrow: 2 }, cards: C(iai25, swordM10) },
  D_B0_keep_a2_iai25_swM10: { rules: R(B0, K), keywordFervor: { arrow: 2 }, cards: C(iai25, swordM10) },
  E_B0_keep_a2_iai25_swM10_lightUp: { rules: R(B0, K), keywordFervor: { arrow: 2 }, cards: C(iai25, swordM10, lightUp) },
};
module.exports.__ruleset = 'v1'; // run on the v1 draft (history copies)
