const B0 = { redRule: 'B', redSpendTo: 0 };
const K = { keepProgress: true };
const iai25 = { iai_slash: { values: { v: 0.25 } } };
const R = (...o) => Object.assign({}, ...o);
module.exports = {
  B0: { rules: R(B0) },
  B0_keep: { rules: R(B0, K) },
  B0_keep_a2: { rules: R(B0, K), keywordFervor: { arrow: 2 } },
  B0_keep_iai25: { rules: R(B0, K), cards: iai25 },
  B0_keep_a2_iai25: { rules: R(B0, K), keywordFervor: { arrow: 2 }, cards: iai25 },
  B0_keep_a2_iai25_m2: { rules: R(B0, K, { mageLevels: 2 }), keywordFervor: { arrow: 2 }, cards: iai25 },
  B0_keep_a2_iai25_th8_8_10: { rules: R(B0, K, { pointsToNext: [8, 8, 10] }), keywordFervor: { arrow: 2 }, cards: iai25 },
  B_keep: { rules: R({ redRule: 'B' }, K) },
  B_keep_a2_iai25: { rules: R({ redRule: 'B' }, K), keywordFervor: { arrow: 2 }, cards: iai25 },
  keep: { rules: R(K) },
  B0_keep_crit2: { rules: R(B0, K, { critMult: 2 }) },
  B0_keep_a2_iai25_crit2: { rules: R(B0, K, { critMult: 2 }), keywordFervor: { arrow: 2 }, cards: iai25 },
};
module.exports.__ruleset = 'v1'; // run on the v1 draft (history copies)
