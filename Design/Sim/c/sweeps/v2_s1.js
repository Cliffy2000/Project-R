// Card-only changes on the draft v2 rules (sim C, v2 report Q6).
const M = (o) => o;
module.exports = {
  v2: {},
  rom5_echo20: { cards: { rune_of_many: { values: { per: 5 } }, rune_of_echo: { values: { per: 20 } } } },
  all_a: { cards: {
    rune_of_many: { values: { per: 5 } }, rune_of_echo: { values: { per: 20 } },
    cross_slash: { values: { d: 16 } }, cleave: { values: { d: 38 } }, volley: { values: { d: 8 } },
    heavy_shot: { values: { d: 95 } }, heavens_wrath: { values: { d: 75 } }, arrowstorm: { values: { per: 6 } },
  } },
};
