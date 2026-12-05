const R = (...o) => Object.assign({}, ...o);
const C = (...o) => Object.assign({}, ...o);
const iai25 = { iai_slash: { values: { v: 0.25 } } };
const sw = (f) => ({ slash: { values: { d: Math.round(36 * f) } }, jab: { values: { d: Math.round(20 * f) } }, pursuit: { values: { d: Math.round(18 * f) } }, blade_dance: { values: { d: Math.round(16 * f) } }, cross_slash: { values: { d: Math.round(22 * f) } } });
const lightUp = { spark: { values: { d: 10 } }, chain_lightning: { values: { d: 22 } }, thunderbolt: { values: { d: 28 } }, static_charge: { values: { d: 12 } }, storm_call: { values: { d: 14 } } };
const B0 = { redRule: 'B', redSpendTo: 0 }; const K = { keepProgress: true }; const M = { mageLevels: 2 }; const T = { pointsToNext: [4, 4, 6] };
module.exports = {
  S2: { rules: R(B0, K, M, T), cards: C(iai25, sw(0.75)) },
  S2_defaultRed: { rules: R(K, M, T), cards: C(iai25, sw(0.75)) },
  S2_spendToYellow: { rules: R({ redRule: 'B' }, K, M, T), cards: C(iai25, sw(0.75)) },
  S2_noKeep: { rules: R(B0, M, T), cards: C(iai25, sw(0.75)) },
  S2_noMage: { rules: R(B0, K, T), cards: C(iai25, sw(0.75)) },
  S2_noMage_lightUp: { rules: R(B0, K, T), cards: C(iai25, sw(0.75), lightUp) },
  S2_iai50: { rules: R(B0, K, M, T), cards: C(sw(0.75)) },
  S2_sw100: { rules: R(B0, K, M, T), cards: C(iai25) },
  S2_sw85: { rules: R(B0, K, M, T), cards: C(iai25, sw(0.85)) },
  S2_th668: { rules: R(B0, K, M), cards: C(iai25, sw(0.75)) },
  S2_bonus1: { rules: R(B0, K, M, T, { redBonusHits: 1 }), cards: C(iai25, sw(0.75)) },
};
module.exports.__ruleset = 'v1'; // run on the v1 draft (history copies)
