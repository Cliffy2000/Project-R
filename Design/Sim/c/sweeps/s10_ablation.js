// Ablation of the final package (v2): undo one change at a time.
const { C2_RULES, C2_CARDS, C2_CARD_FIXES, merge } = require('../lib/variants');
const cards = merge(C2_CARDS, C2_CARD_FIXES);
const R = (o) => Object.assign({}, C2_RULES, o);
const without = (ids) => { const c = merge(cards, {}); for (const id of ids) delete c[id]; return c; };
const swordIds = ['slash', 'jab', 'pursuit', 'blade_dance', 'cross_slash', 'cleave', 'afterimage', 'dragon_blade'];
module.exports = {
  v2: { rules: R({}), cards },
  undo_redFinisher_redLastsTurn: { rules: R({ redRule: 'default' }), cards },
  undo_spendToNone_spendToYellow: { rules: R({ redSpendTo: 2 }), cards },
  undo_keepProgress: { rules: R({ keepProgress: false }), cards },
  undo_thresholds_6_6_8: { rules: R({ pointsToNext: [6, 6, 8] }), cards },
  undo_oneBonusHit_twoHits: { rules: R({ redBonusHits: 2 }), cards },
  undo_mageLevels: { rules: R({ mageLevels: 0 }), cards },
  undo_iai25_back_to_50: { rules: R({}), cards: without(['iai_slash']) },
  undo_sword_numbers: { rules: R({}), cards: without(swordIds) },
  draft_v1: {},
};
module.exports.__ruleset = 'v1'; // run on the v1 draft (history copies)
