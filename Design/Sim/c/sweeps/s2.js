const off = { whiteMult: 1, critChance: 0, redBonusHits: 0, redLastCrit: false };
module.exports = {
  nofervor: { rules: off },
  whiteOnly: { rules: Object.assign({}, off, { whiteMult: 1.2 }) },
  whiteYellow: { rules: Object.assign({}, off, { whiteMult: 1.2, critChance: 0.25 }) },
  wyLastCrit: { rules: Object.assign({}, off, { whiteMult: 1.2, critChance: 0.25, redLastCrit: true }) },
  nofervor_noVuln: { rules: off, cards: { iai_slash: { values: { v: 0 } } } },
};
module.exports.__ruleset = 'v1'; // run on the v1 draft (history copies)
