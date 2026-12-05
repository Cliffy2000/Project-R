// Experiment definitions: each returns a list of run configurations (see sim.js build/runWaves).
'use strict';

const DRAFT = ['arrow_lightning', 'rune_lightning', 'sword_wind'];
const LIVE = ['arrow-lightning', 'rune-lightning'];
const NW = 3000, NB = 800; // sampled normal (3-turn) and boss (10-turn) waves per configuration

function grid(base, decks, policies, waves) {
  const out = [];
  for (const deck of decks) for (const policy of policies) for (const turns of waves) {
    out.push(Object.assign({}, base, {
      name: `${base.tag}|${deck}|${policy}|${turns === 3 ? 'wave' : 'boss'}`,
      deck, policy, turns, N: turns === 3 ? NW : NB, seed: 1000 + turns,
      vKey: `${base.tag}|${deck}`,
    }));
  }
  return out;
}

// Q1-Q3, Q5: baselines, draft starters, red variant B.
exports.main = () => [
  ...grid({ tag: 'live', mode: 'live' }, LIVE, ['planner', 'planner-nd', 'naive'], [3, 10]),
  ...grid({ tag: 'draft', mode: 'draft' }, DRAFT, ['planner', 'planner-nd', 'naive'], [3, 10]),
  ...grid({ tag: 'draftB', mode: 'draft', fervor: { variant: 'B' } }, DRAFT, ['planner', 'naive'], [3, 10]),
];

// Q4: card values, one copy of the deck's plain elf card swapped for the card under test.
const ARROW_SET = ['longshot', 'twin_shot', 'steady_aim', 'piercing_arrow', 'volley', 'heavy_shot', 'arrowstorm',
  'gather_rune', 'insight_rune', 'rune_of_many', 'tally_rune', 'rune_of_echo',
  'spark', 'chain_lightning', 'static_charge', 'thunderbolt', 'discharge', 'storm_call', 'conductor', 'heavens_wrath'];
const SWORD_SET = ['slash', 'jab', 'pursuit', 'blade_dance', 'cross_slash', 'cleave', 'iai_slash', 'afterimage', 'dragon_blade',
  'updraft', 'gale', 'cutting_wind', 'tailwind'];
const REF = { arrow_lightning: 'longshot', rune_lightning: 'longshot', sword_wind: 'slash' };
function swaps(tag, extra = {}, N = 3000) {
  const out = [];
  for (const deck of DRAFT) {
    const set = deck === 'sword_wind' ? SWORD_SET : ARROW_SET;
    const vKey = `${tag}|${deck}`;
    out.push(Object.assign({ name: `${tag}|${deck}|base`, mode: 'draft', deck, policy: 'planner', turns: 3, N, seed: 77, vKey }, extra));
    for (const x of set) {
      if (x === REF[deck]) continue;
      out.push(Object.assign({ name: `${tag}|${deck}|${x}`, mode: 'draft', deck, remove: [REF[deck]], add: [x], policy: 'planner', turns: 3, N, seed: 77, vKey, test: x, ref: REF[deck] }, extra));
    }
  }
  return out;
}
exports.cards = () => swaps('draft');

// Q7: altered decks (cards added, as bought in the shop).
const ALTERED = [
  ['sword_wind', ['dragon_blade']], ['sword_wind', ['afterimage']], ['sword_wind', ['cleave', 'cleave']], ['sword_wind', ['tailwind']],
  ['sword_wind', ['dragon_blade', 'tailwind']], ['sword_wind', ['cleave', 'cleave', 'tailwind']], ['sword_wind', ['blade_dance', 'tailwind']],
  ['arrow_lightning', ['arrowstorm']], ['arrow_lightning', ['heavy_shot']], ['arrow_lightning', ['heavy_shot', 'heavy_shot']],
  ['arrow_lightning', ['chain_lightning', 'chain_lightning']], ['arrow_lightning', ['storm_call']], ['arrow_lightning', ['conductor']],
  ['arrow_lightning', ['discharge']], ['arrow_lightning', ['chain_lightning', 'storm_call', 'conductor', 'discharge']],
  ['arrow_lightning', ['conductor', 'heavens_wrath']], ['arrow_lightning', ['chain_lightning', 'conductor', 'discharge', 'heavens_wrath']],
  ['rune_lightning', ['rune_of_echo']], ['rune_lightning', ['rune_of_echo', 'heavens_wrath']], ['rune_lightning', ['rune_of_echo', 'storm_call']],
  ['rune_lightning', ['conductor', 'discharge']], ['rune_lightning', ['rune_of_echo', 'rune_of_echo']],
];
function altered(tag, extra = {}) {
  const out = [];
  for (const [deck, add] of ALTERED) for (const policy of ['planner', 'naive']) for (const turns of [3, 10]) {
    out.push(Object.assign({ name: `${tag}|${deck}+${add.join('+')}|${policy}|${turns === 3 ? 'wave' : 'boss'}`, mode: 'draft', deck, add, policy, turns, N: turns === 3 ? 2000 : 500, seed: 2000 + turns, vKey: `${tag}|${deck}+${add.join('+')}`, vSamples: 120 }, extra));
  }
  return out;
}
exports.altered = () => altered('draft');

module.exports.DRAFT = DRAFT; module.exports.SWORD_SET = SWORD_SET; module.exports.ARROW_SET = ARROW_SET; module.exports.REF = REF;
module.exports.grid = grid; module.exports.swaps = swaps; module.exports.alteredFn = altered; module.exports.ALTERED = ALTERED;

// Q8 search: candidate rule / number changes, all three starters, planner and naive.
const IAI_NOFREE = { iai_slash: { effects: [{ op: 'levelUp' }, { op: 'buff', changes: 'vulnerable', amount: 'v', lasts: 'thisTurn' }] } };
const CANDIDATES = {
  base: {},
  B: { fervor: { variant: 'B' } },
  bonus1: { fervor: { redBonusHits: 1 } },
  bonus0: { fervor: { redBonusHits: 0 } },
  noLastCrit: { fervor: { redLastCrit: false } },
  B_bonus0: { fervor: { variant: 'B', redBonusHits: 0 } },
  sword1: { kwFervor: { sword: 1 } },
  need8810: { fervor: { need: [8, 8, 10] } },
  redToWhite: { fervor: { redDropsTo: 1 } },
  decay: { fervor: { decay: 1 } },
  iaiNoFree: { patches: IAI_NOFREE },
  iaiV25: { patches: { iai_slash: { values: { v: 0.25 } } } },
  B_iaiNoFree: { fervor: { variant: 'B' }, patches: IAI_NOFREE },
  bonus0_iaiNoFree: { fervor: { redBonusHits: 0 }, patches: IAI_NOFREE },
  bonus1_iaiNoFree: { fervor: { redBonusHits: 1 }, patches: IAI_NOFREE },
  redToWhite_bonus1: { fervor: { redDropsTo: 1, redBonusHits: 1 } },
  sword1_iaiNoFree: { kwFervor: { sword: 1 }, patches: IAI_NOFREE },
};
exports.CANDIDATES = CANDIDATES; exports.IAI_NOFREE = IAI_NOFREE;
function candGrid(names, opts = {}) {
  const out = [];
  for (const nm of names) {
    const c = CANDIDATES[nm];
    for (const deck of opts.decks || DRAFT) for (const policy of opts.policies || ['planner', 'naive']) for (const turns of opts.waves || [3]) {
      out.push(Object.assign({ name: `${nm}|${deck}|${policy}|${turns === 3 ? 'wave' : 'boss'}`, mode: 'draft', deck, policy, turns,
        N: turns === 3 ? (opts.N || 1000) : (opts.NB || 400), seed: 3000 + turns, vKey: `cand:${nm}|${deck}`, vSamples: 100 }, c));
    }
  }
  return out;
}
exports.candGrid = candGrid;
exports.cand = () => [
  ...candGrid(Object.keys(CANDIDATES)),
  { name: 'noIai|sword_wind|planner|wave', mode: 'draft', deck: 'sword_wind', remove: ['iai_slash'], add: ['slash'], policy: 'planner', turns: 3, N: 1000, seed: 3003, vKey: 'cand:noIai|sword_wind', vSamples: 100 },
  { name: 'noIai|sword_wind|naive|wave', mode: 'draft', deck: 'sword_wind', remove: ['iai_slash'], add: ['slash'], policy: 'naive', turns: 3, N: 1000, seed: 3003 },
];

// Q4 calibration: the reference card itself with +/- damage, to convert wave deltas into
// "equivalent reference damage" (what a copy of the reference would need to deal).
exports.cardscal = () => {
  const out = [];
  for (const deck of DRAFT) {
    const ref = REF[deck], d0 = ref === 'slash' ? 36 : 40;
    for (const dd of [-10, 10, 20]) {
      const id = `${ref}_${dd > 0 ? 'p' : 'm'}${Math.abs(dd)}`;
      out.push({ name: `draft|${deck}|${id}`, mode: 'draft', deck, remove: [ref], add: [id], synth: [{ id, from: ref, values: { d: d0 + dd } }],
        policy: 'planner', turns: 3, N: 3000, seed: 77, vKey: `draft|${deck}`, test: id, ref, dd });
    }
  }
  return out;
};

// Where the sword deck's lead comes from: fervor bonuses switched off level by level.
Object.assign(CANDIDATES, {
  raw: { fervor: { white: 0, yellowCrit: 0, redBonusHits: 0, redLastCrit: false } },
  whiteOnly: { fervor: { yellowCrit: 0, redBonusHits: 0, redLastCrit: false } },
  noRed: { fervor: { redBonusHits: 0, redLastCrit: false } },
});
exports.decomp = () => candGrid(['raw', 'whiteOnly', 'noRed']);

// Q8 search, round 2: packages.
const IAI_NOVULN = { iai_slash: { effects: [{ op: 'levelUp' }, { op: 'buff', changes: 'cost', amount: -9, appliesTo: 'sword', lasts: 'nextCard', uses: 1 }] } };
Object.assign(CANDIDATES, {
  s1_noFree_b1: { kwFervor: { sword: 1 }, patches: IAI_NOFREE, fervor: { redBonusHits: 1 } },
  s1_noFree_b0: { kwFervor: { sword: 1 }, patches: IAI_NOFREE, fervor: { redBonusHits: 0 } },
  s1_noFree_B: { kwFervor: { sword: 1 }, patches: IAI_NOFREE, fervor: { variant: 'B' } },
  s1_noFree_B_b0: { kwFervor: { sword: 1 }, patches: IAI_NOFREE, fervor: { variant: 'B', redBonusHits: 0 } },
  s1_v25_b1: { kwFervor: { sword: 1 }, patches: { iai_slash: { values: { v: 0.25 } } }, fervor: { redBonusHits: 1 } },
  s1_b0: { kwFervor: { sword: 1 }, fervor: { redBonusHits: 0 } },
  s1_noVuln_b0: { kwFervor: { sword: 1 }, patches: IAI_NOVULN, fervor: { redBonusHits: 0 } },
  s2_noFree_B_b0: { patches: IAI_NOFREE, fervor: { variant: 'B', redBonusHits: 0 } },
  s1_noFree_b0_need557: { kwFervor: { sword: 1 }, patches: IAI_NOFREE, fervor: { redBonusHits: 0, need: [5, 5, 7] } },
  s1_noFree_b1f50: { kwFervor: { sword: 1 }, patches: IAI_NOFREE, fervor: { redBonusHits: 1, redBonusFrac: 0.5 } },
});
exports.IAI_NOVULN = IAI_NOVULN;
exports.cand2 = () => candGrid(['s1_noFree_b1', 's1_noFree_b0', 's1_noFree_B', 's1_noFree_B_b0', 's1_v25_b1', 's1_b0', 's1_noVuln_b0', 's2_noFree_B_b0', 's1_noFree_b0_need557', 's1_noFree_b1f50']);

// Q8 search, round 3.
const IAI_NOFREE_V25 = { iai_slash: { values: { v: 0.25 }, effects: IAI_NOFREE.iai_slash.effects } };
const GALE10 = { gale: { values: { d: 10 } } };
Object.assign(CANDIDATES, {
  P1: { kwFervor: { sword: 1 }, patches: IAI_NOFREE_V25, fervor: { redBonusHits: 0 } },
  P2: { kwFervor: { sword: 1 }, patches: IAI_NOFREE_V25, fervor: { redBonusHits: 0, need: [5, 5, 7] } },
  P3: { kwFervor: { arrow: 2, sword: 3 }, patches: IAI_NOFREE_V25, fervor: { redBonusHits: 0, need: [12, 12, 16] } },
  P4: { kwFervor: { sword: 1 }, patches: IAI_NOFREE_V25, fervor: { redBonusHits: 0, variant: 'B' } },
  P5: { kwFervor: { sword: 1 }, patches: Object.assign({}, IAI_NOFREE, GALE10), fervor: { redBonusHits: 0, need: [5, 5, 7] } },
  P6: { kwFervor: { sword: 1 }, patches: Object.assign({}, IAI_NOFREE_V25, GALE10), fervor: { redBonusHits: 0, need: [5, 5, 7] } },
  P7: { kwFervor: { arrow: 2, sword: 3 }, patches: IAI_NOFREE_V25, fervor: { redBonusHits: 0, need: [10, 10, 14] } },
  P8: { kwFervor: { sword: 1 }, patches: IAI_NOFREE_V25, fervor: { redBonusHits: 1, redBonusFrac: 0.5, need: [5, 5, 7] } },
});
exports.cand3 = () => candGrid(['P1', 'P2', 'P3', 'P4', 'P5', 'P6', 'P7', 'P8']);

// Q8 search, round 4 (around P6).
const P6P = Object.assign({}, IAI_NOFREE_V25, GALE10);
const withP = (extra) => ({ kwFervor: { sword: 1 }, patches: Object.assign({}, P6P, extra.patches || {}), fervor: Object.assign({ redBonusHits: 0, need: [5, 5, 7] }, extra.fervor || {}) });
Object.assign(CANDIDATES, {
  Q1: withP({ patches: { slash: { values: { d: 34 } } } }),
  Q2: withP({ patches: { thunderbolt: { values: { d: 28 } }, chain_lightning: { values: { d: 20 } } } }),
  Q3: withP({ patches: { slash: { values: { d: 34 } }, thunderbolt: { values: { d: 28 } } } }),
  Q4: withP({ patches: { slash: { values: { d: 34 } }, cross_slash: { values: { d: 20 } } } }),
  Q6: withP({ patches: { pursuit: { values: { d: 16 } } } }),
  Q7: withP({ patches: { slash: { values: { d: 34 } } }, fervor: { variant: 'B' } }),
});
exports.cand4 = () => candGrid(['Q1', 'Q2', 'Q3', 'Q4', 'Q6', 'Q7']);

// ---------- The recommended package (R1 = candidate Q1) and its reruns ----------
const R1 = CANDIDATES.Q1;
exports.R1 = R1;
exports.final = () => [
  ...grid(Object.assign({ tag: 'R1' }, R1), DRAFT, ['planner', 'planner-nd', 'naive'], [3, 10]),
  ...grid(Object.assign({ tag: 'R1B' }, R1, { fervor: Object.assign({}, R1.fervor, { variant: 'B' }) }), DRAFT, ['planner', 'naive'], [3, 10]),
];
function swapsWith(tag, pkg, N = 3000) {
  return swaps(tag, {}, N).map((c) => {
    const o = Object.assign({}, c, pkg, { name: c.name, vKey: `${tag}|${c.deck}` });
    return o;
  });
}
exports.cardsR1 = () => swapsWith('R1', R1);
function cal(tag, pkg, d0s) {
  const out = [];
  for (const deck of DRAFT) {
    const ref = REF[deck], d0 = d0s[ref];
    for (const dd of [-10, 10, 20]) {
      const id = `${ref}_${dd > 0 ? 'p' : 'm'}${Math.abs(dd)}`;
      out.push(Object.assign({}, pkg, { name: `${tag}|${deck}|${id}`, mode: 'draft', deck, remove: [ref], add: [id], synth: [{ id, from: ref, values: { d: d0 + dd } }],
        policy: 'planner', turns: 3, N: 3000, seed: 77, vKey: `${tag}|${deck}`, test: id, ref, dd }));
    }
  }
  return out;
}
exports.cardscalR1 = () => cal('R1', R1, { longshot: 40, slash: 34 });
exports.alteredR1 = () => altered('R1', R1);

// ---------- R2 = R1 plus card-value fixes from the R1 card table ----------
const R2_CARDS = {
  volley: { values: { d: 16 } }, rune_of_many: { values: { per: 8 } },
  thunderbolt: { values: { d: 30 } }, chain_lightning: { values: { d: 22 } }, spark: { values: { d: 11 } },
  discharge: { values: { m: 4 } }, cleave: { values: { d: 70 } }, dragon_blade: { values: { d: 40 } },
  storm_call: { values: { d: 16 } }, cutting_wind: { values: { d: 44 } }, rune_of_echo: { values: { per: 20 } },
  conductor: { values: { n: 5 } }, insight_rune: { values: { n: 10 } }, tally_rune: { values: { n: 3 } },
};
const R2 = Object.assign({}, R1, { patches: Object.assign({}, R1.patches, R2_CARDS) });
exports.R2 = R2; exports.R2_CARDS = R2_CARDS;
exports.finalR2 = () => grid(Object.assign({ tag: 'R2' }, R2), DRAFT, ['planner', 'naive'], [3, 10]).map((c) => Object.assign(c, { N: c.turns === 3 ? 3000 : 800 }));
exports.cardsR2 = () => {
  const keepA = new Set(['base', ...Object.keys(R2_CARDS), 'heavens_wrath', 'steady_aim', 'gather_rune', 'heavy_shot', 'arrowstorm', 'piercing_arrow', 'twin_shot', 'static_charge']);
  const keepS = new Set(['base', 'cleave', 'dragon_blade', 'cutting_wind', 'afterimage', 'iai_slash', 'tailwind', 'blade_dance', 'cross_slash', 'pursuit', 'gale', 'updraft', 'jab']);
  return swapsWith('R2', R2).filter((c) => { const x = c.test || 'base'; return c.deck === 'sword_wind' ? keepS.has(x) : keepA.has(x); });
};
exports.cardscalR2 = () => cal('R2', R2, { longshot: 40, slash: 34 });
exports.alteredR2 = () => altered('R2', R2).filter((c) => /rune_of_echo|cleave|dragon_blade|afterimage|conductor\+discharge|arrowstorm|heavy_shot\+heavy_shot|chain_lightning\+storm_call/.test(c.name));

// ---------- R3 = R1 plus card fixes that leave Volley and Rune of Many alone (R2 cut the arrow and rune starters) ----------
const R3_CARDS = {
  thunderbolt: { values: { d: 30 } }, chain_lightning: { values: { d: 22 } }, spark: { values: { d: 11 } },
  discharge: { values: { m: 5 } }, cleave: { values: { d: 70 } }, dragon_blade: { values: { d: 40 } },
  storm_call: { values: { d: 16 } }, cutting_wind: { values: { d: 44 } }, rune_of_echo: { values: { per: 20 } },
  conductor: { values: { n: 5 } }, insight_rune: { values: { n: 10 } }, tally_rune: { values: { n: 3 } },
};
const R3 = Object.assign({}, R1, { patches: Object.assign({}, R1.patches, R3_CARDS) });
exports.R3 = R3; exports.R3_CARDS = R3_CARDS;
exports.finalR3 = () => grid(Object.assign({ tag: 'R3' }, R3), DRAFT, ['planner', 'naive'], [3, 10]);
exports.cardsR3 = () => {
  const keepA = new Set(['base', 'thunderbolt', 'chain_lightning', 'spark', 'discharge', 'storm_call', 'rune_of_echo', 'conductor', 'insight_rune', 'tally_rune', 'rune_of_many', 'volley', 'heavens_wrath', 'steady_aim', 'static_charge']);
  const keepS = new Set(['base', 'cleave', 'dragon_blade', 'cutting_wind', 'afterimage', 'iai_slash', 'tailwind', 'updraft', 'jab']);
  return swapsWith('R3', R3).filter((c) => { const x = c.test || 'base'; return c.deck === 'sword_wind' ? keepS.has(x) : keepA.has(x); });
};
exports.cardscalR3 = () => cal('R3', R3, { longshot: 40, slash: 34 });
exports.alteredR3 = () => altered('R3', R3).filter((c) => /rune_of_echo|cleave|dragon_blade|afterimage|conductor\+discharge|heavy_shot\+heavy_shot|chain_lightning\+storm_call|arrowstorm/.test(c.name));

// R4 probe: R3 with Conductor back at 3, and Discharge immune to extra hits (Rune of Many / wind).
const R4 = Object.assign({}, R3, { patches: Object.assign({}, R3.patches, {
  conductor: { values: { n: 3 } },
  discharge: { values: { m: 5 }, effects: [{ op: 'attack', damage: 'm * combo', keyword: 'lightning', noExtraHits: true }, { op: 'setCombo', value: 0 }] },
}) });
exports.R4 = R4;
exports.probeR4 = () => {
  const out = [];
  for (const [tag, pkg] of [['R3', R3], ['R4', R4]]) {
    for (const [deck, add, remove] of [['rune_lightning', ['conductor', 'discharge'], []], ['rune_lightning', ['discharge'], ['longshot']], ['rune_lightning', [], []], ['arrow_lightning', [], []], ['arrow_lightning', ['rune_of_many'], ['longshot']]]) {
      const nm = `${tag}p|${deck}${add.length ? '+' + add.join('+') : ''}${remove.length ? '-' + remove.join('-') : ''}`;
      out.push(Object.assign({}, pkg, { name: nm + '|planner|wave', mode: 'draft', deck, add, remove, policy: 'planner', turns: 3, N: 2000, seed: 77, vKey: `${tag}|${deck}` }));
    }
  }
  return out;
};

// =====================================================================================
// v2 (Design/Draft/history/v2-*.json; v2 rules: red spent by the first elf attack at red,
// progress carries, red bonus hits at 50%, lightning Combo 2 + 2 x chain).
// =====================================================================================
const V2 = { mode: 'draft', version: 'v2' };
function v2grid(tag, pkg, decks, policies, opts = {}) {
  const out = [];
  for (const d of decks) {
    const [deck, add] = Array.isArray(d) ? d : [d, []];
    const label = deck + (add.length ? '+' + add.join('+') : '');
    for (const policy of policies) for (const turns of opts.waves || [3, 10]) {
      out.push(Object.assign({}, V2, pkg, {
        name: `${tag}|${label}|${policy}|${turns === 3 ? 'wave' : 'boss'}`, deck, add, policy, turns,
        N: turns === 3 ? (opts.N || 3000) : (opts.NB || 800), seed: 5000 + turns, vKey: `${tag}|${label}`, vSamples: opts.vSamples || 100,
      }));
    }
  }
  return out;
}
exports.v2grid = v2grid;
exports.v2main = () => v2grid('v2', {}, [...DRAFT, ['sword_wind', ['dragon_blade']]], ['planner', 'naive']);

// Q4: every uncommon and rare swapped for one copy of the deck's plain card, plus calibration.
const V2_UR_ARROW = ['piercing_arrow', 'heavy_shot', 'arrowstorm', 'rune_of_many', 'tally_rune', 'rune_of_echo', 'discharge', 'storm_call', 'conductor', 'heavens_wrath'];
const V2_UR_SWORD = ['cross_slash', 'cleave', 'iai_slash', 'afterimage', 'dragon_blade', 'tailwind'];
function v2swaps(tag, pkg, d0s, N = 2000) {
  const out = [];
  for (const deck of DRAFT) {
    const ref = REF[deck], set = deck === 'sword_wind' ? V2_UR_SWORD : V2_UR_ARROW;
    const base = Object.assign({}, V2, pkg, { mode: 'draft', deck, policy: 'planner', turns: 3, N, seed: 77, vKey: `${tag}|${deck}`, vSamples: 100 });
    out.push(Object.assign({}, base, { name: `${tag}|${deck}|base` }));
    for (const x of set) out.push(Object.assign({}, base, { name: `${tag}|${deck}|${x}`, remove: [ref], add: [x], test: x, ref }));
    for (const dd of [-10, 10, 20]) {
      const id = `${ref}_${dd > 0 ? 'p' : 'm'}${Math.abs(dd)}`;
      out.push(Object.assign({}, base, { name: `${tag}|${deck}|${id}`, remove: [ref], add: [id], synth: [{ id, from: ref, values: { d: d0s[ref] + dd } }], test: id, ref, dd, cal: true }));
    }
  }
  return out;
}
exports.v2swaps = v2swaps;
exports.v2cards = () => v2swaps('v2', {}, { longshot: 36, slash: 22 });

// Q4: builds of 2 to 3 bought cards.
const V2_BUILDS = [
  ['sword_wind', ['dragon_blade', 'cleave']], ['sword_wind', ['dragon_blade', 'cleave', 'iai_slash']], ['sword_wind', ['dragon_blade', 'afterimage']],
  ['sword_wind', ['cleave', 'cleave']], ['sword_wind', ['afterimage', 'tailwind']], ['sword_wind', ['dragon_blade', 'tailwind', 'afterimage']],
  ['arrow_lightning', ['heavy_shot', 'arrowstorm']], ['arrow_lightning', ['conductor', 'storm_call']], ['arrow_lightning', ['heavens_wrath', 'conductor', 'chain_lightning']],
  ['arrow_lightning', ['rune_of_many', 'heavy_shot']],
  ['rune_lightning', ['rune_of_echo', 'heavens_wrath']], ['rune_lightning', ['conductor', 'discharge']], ['rune_lightning', ['rune_of_echo', 'rune_of_echo']],
  ['rune_lightning', ['storm_call', 'conductor', 'chain_lightning']],
];
exports.V2_BUILDS = V2_BUILDS;
exports.v2builds = () => v2grid('v2', {}, V2_BUILDS, ['planner', 'naive'], { N: 1500, NB: 400, vSamples: 80 });

// Q6 (v2): card-number candidates, starters plus the Dragon Blade deck and the spike builds.
const V2A = {
  steady_aim: { values: { d: 18 } }, twin_shot: { values: { d: 16 } }, piercing_arrow: { values: { d: 6 } },
  conductor: { values: { n: 2 } }, arrowstorm: { values: { per: 10 } }, heavens_wrath: { values: { d: 80 } },
  spark: { values: { d: 14 } }, thunderbolt: { values: { d: 32 } }, rune_of_many: { values: { per: 6 } },
  pursuit: { values: { d: 13 } }, blade_dance: { values: { d: 11 } }, gale: { values: { d: 13 } }, cutting_wind: { values: { d: 48 } },
  dragon_blade: { values: { d: 18 } }, cleave: { values: { d: 34 } },
};
const V2B = Object.assign({}, V2A, { pursuit: { values: { d: 14 } }, blade_dance: { values: { d: 12 } }, slash: { values: { d: 20 } }, longshot: { values: { d: 34 } } });
exports.V2A = V2A; exports.V2B = V2B;
const V2_FIX_DECKS = [...DRAFT, ['sword_wind', ['dragon_blade']], ['sword_wind', ['dragon_blade', 'cleave', 'iai_slash']], ['arrow_lightning', ['conductor']], ['rune_lightning', ['arrowstorm']]];
exports.v2fix = () => [
  ...v2grid('v2a', { patches: V2A }, V2_FIX_DECKS, ['planner', 'naive'], { N: 2000, NB: 500, vSamples: 80 }),
  ...v2grid('v2b', { patches: V2B }, V2_FIX_DECKS, ['planner', 'naive'], { N: 2000, NB: 500, vSamples: 80 }),
];
