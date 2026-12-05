const R = (...o) => Object.assign({}, ...o);
const C = (...o) => Object.assign({}, ...o);
const iai25 = { iai_slash: { values: { v: 0.25 } } };
const sw = (f) => ({ slash: { values: { d: Math.round(36 * f) } }, jab: { values: { d: Math.round(20 * f) } }, pursuit: { values: { d: Math.round(18 * f) } }, blade_dance: { values: { d: Math.round(16 * f) } }, cross_slash: { values: { d: Math.round(22 * f) } } });
const lightUp = { spark: { values: { d: 10 } }, chain_lightning: { values: { d: 22 } }, thunderbolt: { values: { d: 28 } }, static_charge: { values: { d: 12 } }, storm_call: { values: { d: 14 } } };
const B0 = { redRule: 'B', redSpendTo: 0 }; const K = { keepProgress: true }; const M = { mageLevels: 2 }; const T = { pointsToNext: [4, 4, 6] }; const H1 = { redBonusHits: 1 };
module.exports = {
  a_ref: { rules: R(B0, K, M, T, H1), cards: C(iai25, sw(0.75)) },
  b_sw80: { rules: R(B0, K, M, T, H1), cards: C(iai25, sw(0.8)) },
  c_sw80_noM: { rules: R(B0, K, T, H1), cards: C(iai25, sw(0.8)) },
  d_sw75_noM: { rules: R(B0, K, T, H1), cards: C(iai25, sw(0.75)) },
  e_sw80_noM_light: { rules: R(B0, K, T, H1), cards: C(iai25, sw(0.8), lightUp) },
  f_sw80_iai50: { rules: R(B0, K, M, T, H1), cards: C(sw(0.8)) },
  g_sw85: { rules: R(B0, K, M, T, H1), cards: C(iai25, sw(0.85)) },
  h_frac50_sw80: { rules: R(B0, K, M, T, H1, { redBonusFrac: 0.5 }), cards: C(iai25, sw(0.8)) },
  i_sw80_noKeep: { rules: R(B0, M, T, H1), cards: C(iai25, sw(0.8)) },
  j_sw80_th5_5_6: { rules: R(B0, K, M, H1, { pointsToNext: [5, 5, 6] }), cards: C(iai25, sw(0.8)) },
  k_sw80_th4_4_8: { rules: R(B0, K, M, H1, { pointsToNext: [4, 4, 8] }), cards: C(iai25, sw(0.8)) },
};
module.exports.__ruleset = 'v1'; // run on the v1 draft (history copies)
