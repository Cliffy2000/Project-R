// Round 2 of card-only changes on the draft v2 rules.
const base = { rune_of_many: { values: { per: 5 } }, cross_slash: { values: { d: 16 } }, cleave: { values: { d: 38 } }, arrowstorm: { values: { per: 6 } } };
const C = (o) => Object.assign({}, base, o);
module.exports = {
  v2: {},
  r2_echo20: { cards: C({ rune_of_echo: { values: { per: 20 } } }) },
  r2_echo15: { cards: C({ rune_of_echo: { values: { per: 15 } } }) },
  r2_echo20_dis3: { cards: C({ rune_of_echo: { values: { per: 20 } }, discharge: { values: { m: 3 } } }) },
};
