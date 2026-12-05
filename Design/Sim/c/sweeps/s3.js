const B = { redRule: 'B' };
const D = { turnEndDrop: 1 };
const M = { mageLevels: 2 };
const iai25 = { iai_slash: { values: { v: 0.25 } } };
module.exports = {
  mage2: { rules: M },
  arrow2_mage2: { rules: M, keywordFervor: { arrow: 2 } },
  B_drop1_mage2: { rules: Object.assign({}, B, D, M) },
  B_drop1_arrow2: { rules: Object.assign({}, B, D), keywordFervor: { arrow: 2 } },
  B_drop1_arrow2_mage2: { rules: Object.assign({}, B, D, M), keywordFervor: { arrow: 2 } },
  B_drop1_arrow2_iai25: { rules: Object.assign({}, B, D), keywordFervor: { arrow: 2 }, cards: iai25 },
  B_drop1_a2_m2_iai25: { rules: Object.assign({}, B, D, M), keywordFervor: { arrow: 2 }, cards: iai25 },
  B_a2_m2_iai25: { rules: Object.assign({}, B, M), keywordFervor: { arrow: 2 }, cards: iai25 },
  B_drop1_a2s3_th12_12_16: { rules: Object.assign({}, B, D, { pointsToNext: [12, 12, 16] }), keywordFervor: { arrow: 2, sword: 3 } },
  B_drop1_a2s3_th10_10_14_m2: { rules: Object.assign({}, B, D, M, { pointsToNext: [10, 10, 14] }), keywordFervor: { arrow: 2, sword: 3 } },
  B1x75_drop1_a2_m2_iai25: { rules: Object.assign({}, B, D, M, { redBonusHits: 1 }), keywordFervor: { arrow: 2 }, cards: iai25 },
  def1x50_drop1_a2_m2_iai25: { rules: Object.assign({}, D, M, { redBonusHits: 1, redBonusFrac: 0.5 }), keywordFervor: { arrow: 2 }, cards: iai25 },
};
module.exports.__ruleset = 'v1'; // run on the v1 draft (history copies)
