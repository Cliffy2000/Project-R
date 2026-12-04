// Ablation of the final package (v2): undo one change at a time.
const { V2_RULES, V2_CARDS, V2_CARD_FIXES, merge } = require('../lib/variants');
const cards = merge(V2_CARDS, V2_CARD_FIXES);
const R = (o) => Object.assign({}, V2_RULES, o);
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
