module.exports = {
  v1: {},
  B: { rules: { redRule: 'B' } },
  bonus1x50: { rules: { redBonusHits: 1, redBonusFrac: 0.5 } },
  bonus1x50_B: { rules: { redBonusHits: 1, redBonusFrac: 0.5, redRule: 'B' } },
  bonus0: { rules: { redBonusHits: 0 } },
  bonus2x75_noLastCrit: { rules: { redLastCrit: false } },
  drop1: { rules: { turnEndDrop: 1 } },
  drop1_bonus1x50: { rules: { turnEndDrop: 1, redBonusHits: 1, redBonusFrac: 0.5 } },
  redToWhite: { rules: { redDropTo: 1 } },
  sword1: { keywordFervor: { sword: 1 } },
  sword1_th4_4_6: { keywordFervor: { sword: 1 }, rules: { pointsToNext: [4, 4, 6] } },
  th8_8_12: { rules: { pointsToNext: [8, 8, 12] } },
  arrow2: { keywordFervor: { arrow: 2 } },
  B_drop1: { rules: { redRule: 'B', turnEndDrop: 1 } },
};
module.exports.__ruleset = 'v1'; // run on the v1 draft (history copies)
