const B0 = { redRule: 'B', redSpendTo: 0 };
const K = { keepProgress: true };
const R = (...o) => Object.assign({}, ...o);
const C = (...o) => Object.assign({}, ...o);
const iai25 = { iai_slash: { values: { v: 0.25 } } };
const sw = (f) => ({ slash: { values: { d: Math.round(36 * f) } }, jab: { values: { d: Math.round(20 * f) } }, pursuit: { values: { d: Math.round(18 * f) } }, blade_dance: { values: { d: Math.round(16 * f) } }, cross_slash: { values: { d: Math.round(22 * f) } } });
const lightUp = { spark: { values: { d: 10 } }, chain_lightning: { values: { d: 22 } }, thunderbolt: { values: { d: 28 } }, static_charge: { values: { d: 12 } }, storm_call: { values: { d: 14 } } };
module.exports = {
  S2_sw80: { rules: R(B0, K), cards: C(iai25, sw(0.8)) },
  S2_sw75: { rules: R(B0, K), cards: C(iai25, sw(0.75)) },
  S2_sw80_m2: { rules: R(B0, K, { mageLevels: 2 }), cards: C(iai25, sw(0.8)) },
  S2_sw80_m2_light: { rules: R(B0, K, { mageLevels: 2 }), cards: C(iai25, sw(0.8), lightUp) },
  S2_sw80_m2_th5_5_7: { rules: R(B0, K, { mageLevels: 2, pointsToNext: [5, 5, 7] }), cards: C(iai25, sw(0.8)) },
  S2_sw80_m2_th4_4_6: { rules: R(B0, K, { mageLevels: 2, pointsToNext: [4, 4, 6] }), cards: C(iai25, sw(0.8)) },
  S2_sw75_m2_th4_4_6: { rules: R(B0, K, { mageLevels: 2, pointsToNext: [4, 4, 6] }), cards: C(iai25, sw(0.75)) },
  S1_C: { rules: R(B0, K, { mageLevels: 2 }), keywordFervor: { arrow: 2 }, cards: C(iai25, sw(0.9)) },
  S1_C_bonus1: { rules: R(B0, K, { mageLevels: 2, redBonusHits: 1 }), keywordFervor: { arrow: 2 }, cards: C(iai25, sw(0.9)) },
};
module.exports.__ruleset = 'v1'; // run on the v1 draft (history copies)
