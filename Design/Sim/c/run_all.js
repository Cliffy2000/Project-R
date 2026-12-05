'use strict';
// Part (b) experiments. node run_all.js <phase> [variant] [scale]
//   base     : live + draft starters x archetypes, normal and boss waves (Q1, Q2, Q3, Q5)
//   swaps    : one-card swap tests (Q4)
//   altered  : altered decks and degenerate loops (Q7)
// Results: out/<phase>_<variant>.json (summaries; per-wave data reduced to quantiles).
const fs = require('fs');
const path = require('path');
const { runJobs } = require('./lib/pool');
const { slim } = require('./lib/sim');
const { variantSet } = require('./lib/variants');

const phase = process.argv[2] || 'base';
const variant = process.argv[3] || 'v1';
const scale = +(process.argv[4] || 1);
const OUT = path.join(__dirname, 'out');
fs.mkdirSync(OUT, { recursive: true });

const N = Math.round(4000 * scale);
const NB = Math.round(2000 * scale);
const NX = Math.round(800 * scale);
const NXB = Math.round(300 * scale);

function job(key, o) { return Object.assign({ key, variant, n: N, turns: 3, boss: false, player: 'typical', seed: 1, chunk: 250 }, o); }

function draftDecks() { return ['arrow_lightning', 'rune_lightning', 'sword_wind']; }

function baseJobs() {
  const jobs = [];
  const players = ['casual', 'typical', 'red', 'expert'];
  const add = (v, deck, p, boss) => {
    const n = p === 'expert' ? (boss ? NXB : NX) : (boss ? NB : N);
    jobs.push(job(`${v}|${deck}|${p}|${boss ? 'boss' : 'wave'}`, { variant: v, deck, player: p, boss, turns: boss ? 10 : 3, n, chunk: p === 'expert' ? 50 : 250 }));
  };
  if (variant === 'v1') {
    for (const deck of ['arrow-lightning', 'rune-lightning']) for (const p of ['casual', 'typical', 'expert']) for (const boss of [false, true]) add('live', deck, p, boss);
  }
  for (const deck of draftDecks()) for (const p of players) for (const boss of [false, true]) add(variant, deck, p, boss);
  if (variant === 'v1') for (const deck of draftDecks()) for (const p of ['casual', 'typical', 'red']) for (const boss of [false, true]) add('v1B', deck, p, boss);
  return jobs;
}

function replaceOne(list, from, to) {
  const i = list.indexOf(from);
  if (i < 0) throw new Error(`${from} not in deck`);
  const l = list.slice(); l[i] = to; return l;
}

function swapJobs() {
  const set = variantSet(variant);
  const D = set.decks;
  const jobs = [];
  const hosts = {
    arrow: [['arrow_lightning', 'longshot']],
    sword: [['sword_wind', 'slash']],
    wind: [['sword_wind', 'slash']],
    rune: [['rune_lightning', 'longshot']],
    lightning: [['arrow_lightning', 'longshot'], ['rune_lightning', 'longshot']],
  };
  const fam = (c) => (c.tags.includes('rune') ? 'rune' : c.kws.includes('sword') || c.tags.includes('sword') ? 'sword' : c.kws.includes('arrow') ? 'arrow' : c.kws.includes('wind') || c.tags.includes('wind') ? 'wind' : 'lightning');
  for (const p of ['typical', 'casual', 'red']) {
    for (const deck of draftDecks()) jobs.push(job(`base|${deck}|${p}`, { deck, player: p }));
    for (const c of Object.values(set.cards)) {
      for (const [deck, from] of hosts[fam(c)]) {
        if (c.id === from) continue;
        if (p !== 'typical' && fam(c) !== 'sword' && fam(c) !== 'wind') continue; // other archetypes: sword deck only
        jobs.push(job(`swap|${deck}|${from}>${c.id}|${p}`, { deck: replaceOne(D[deck], from, c.id), player: p, meta: { deck, from, to: c.id, rarity: c.rarity } }));
      }
    }
    // cross-family references
    if (p === 'typical') {
      jobs.push(job(`swap|sword_wind|slash>longshot|${p}`, { deck: replaceOne(D.sword_wind, 'slash', 'longshot'), player: p, meta: { deck: 'sword_wind', from: 'slash', to: 'longshot', rarity: 'common' } }));
      jobs.push(job(`swap|arrow_lightning|longshot>slash|${p}`, { deck: replaceOne(D.arrow_lightning, 'longshot', 'slash'), player: p, meta: { deck: 'arrow_lightning', from: 'longshot', to: 'slash', rarity: 'common' } }));
    }
  }
  return jobs;
}

// Draft v2 design (Q3/Q4 of the v2 report): every uncommon and rare into each of the three starters,
// commons into their home deck; typical for all, red-chaser and casual for the sword deck.
function swapJobsAll() {
  const set = variantSet(variant);
  const D = set.decks;
  const jobs = [];
  const basic = { arrow_lightning: 'longshot', rune_lightning: 'longshot', sword_wind: 'slash' };
  const fam = (c) => (c.tags.includes('rune') ? 'rune' : c.kws.includes('sword') || c.tags.includes('sword') ? 'sword' : c.kws.includes('arrow') ? 'arrow' : c.kws.includes('wind') || c.tags.includes('wind') ? 'wind' : 'lightning');
  const home = { arrow: ['arrow_lightning'], sword: ['sword_wind'], wind: ['sword_wind'], rune: ['rune_lightning'], lightning: ['arrow_lightning', 'rune_lightning'] };
  for (const p of ['typical', 'red', 'casual']) {
    for (const deck of draftDecks()) jobs.push(job(`base|${deck}|${p}`, { deck, player: p }));
    for (const c of Object.values(set.cards)) {
      const hosts = c.rarity === 'common' ? home[fam(c)] : draftDecks();
      for (const deck of hosts) {
        const from = basic[deck];
        if (c.id === from) continue;
        if (p !== 'typical' && deck !== 'sword_wind') continue;
        jobs.push(job(`swap|${deck}|${from}>${c.id}|${p}`, { deck: replaceOne(D[deck], from, c.id), player: p, meta: { deck, from, to: c.id, rarity: c.rarity } }));
      }
    }
  }
  return jobs;
}

function alteredDecksV2() {
  const D = variantSet(variant).decks;
  const add = (deck, ...ids) => D[deck].concat(ids);
  return {
    'sword_wind': D.sword_wind,
    'sword+dragon_blade': add('sword_wind', 'dragon_blade'),
    'sword+dragon+iai': add('sword_wind', 'dragon_blade', 'iai_slash'),
    'sword+dragon+cleave': add('sword_wind', 'dragon_blade', 'cleave'),
    'sword+dragon+iai+cleave': add('sword_wind', 'dragon_blade', 'iai_slash', 'cleave'),
    'sword+dragon+afterimage': add('sword_wind', 'dragon_blade', 'afterimage'),
    'sword+2cleave': add('sword_wind', 'cleave', 'cleave'),
    'sword+cleave+iai': add('sword_wind', 'cleave', 'iai_slash'),
    'sword+afterimage+iai': add('sword_wind', 'afterimage', 'iai_slash'),
    'sword+tailwind+blade_dance': add('sword_wind', 'tailwind', 'blade_dance'),
    'arrow_lightning': D.arrow_lightning,
    'arrow+heavy_shot': add('arrow_lightning', 'heavy_shot'),
    'arrow+arrowstorm': add('arrow_lightning', 'arrowstorm'),
    'arrow+heavy_shot+arrowstorm': add('arrow_lightning', 'heavy_shot', 'arrowstorm'),
    'arrow+2piercing': add('arrow_lightning', 'piercing_arrow', 'piercing_arrow'),
    'arrow+conductor+discharge': add('arrow_lightning', 'conductor', 'discharge'),
    'arrow+storm_call+heavens_wrath': add('arrow_lightning', 'storm_call', 'heavens_wrath'),
    'rune_lightning': D.rune_lightning,
    'rune+rune_of_echo': add('rune_lightning', 'rune_of_echo'),
    'rune+echo+heavens_wrath': add('rune_lightning', 'rune_of_echo', 'heavens_wrath'),
    'rune+echo+heavy_shot': add('rune_lightning', 'rune_of_echo', 'heavy_shot'),
    'rune+tally+discharge': add('rune_lightning', 'tally_rune', 'discharge'),
    'rune+conductor+discharge': add('rune_lightning', 'conductor', 'discharge'),
    'rune+2insight+rune_of_many': add('rune_lightning', 'insight_rune', 'insight_rune', 'rune_of_many'),
  };
}

function alteredDecks() {
  const D = variantSet(variant).decks;
  const add = (deck, ...ids) => D[deck].concat(ids);
  return {
    'sword_wind': D.sword_wind,
    'sword+dragon_blade': add('sword_wind', 'dragon_blade'),
    'sword+afterimage': add('sword_wind', 'afterimage'),
    'sword+2cleave': add('sword_wind', 'cleave', 'cleave'),
    'sword+tailwind': add('sword_wind', 'tailwind'),
    'sword+tailwind+blade_dance': add('sword_wind', 'tailwind', 'blade_dance'),
    'sword+2cleave+tailwind': add('sword_wind', 'cleave', 'cleave', 'tailwind'),
    'sword+dragon+afterimage+iai': add('sword_wind', 'dragon_blade', 'afterimage', 'iai_slash'),
    'arrow_lightning': D.arrow_lightning,
    'arrow+arrowstorm': add('arrow_lightning', 'arrowstorm'),
    'arrow+heavy_shot': add('arrow_lightning', 'heavy_shot'),
    'arrow+2chain_lightning': add('arrow_lightning', 'chain_lightning', 'chain_lightning'),
    'arrow+storm_call': add('arrow_lightning', 'storm_call'),
    'arrow+conductor': add('arrow_lightning', 'conductor'),
    'arrow+discharge': add('arrow_lightning', 'discharge'),
    'lightning_heavy': replaceOne(replaceOne(replaceOne(add('arrow_lightning', 'conductor', 'discharge'), 'longshot', 'chain_lightning'), 'longshot', 'chain_lightning'), 'twin_shot', 'storm_call'),
    'arrow+conductor+discharge+heavens_wrath': add('arrow_lightning', 'conductor', 'discharge', 'heavens_wrath'),
    'rune_lightning': D.rune_lightning,
    'rune+rune_of_echo': add('rune_lightning', 'rune_of_echo'),
    'rune+rune_of_echo+heavy_shot': add('rune_lightning', 'rune_of_echo', 'heavy_shot'),
    'rune+rune_of_echo+heavens_wrath': add('rune_lightning', 'rune_of_echo', 'heavens_wrath'),
    'rune+2gather+conductor': add('rune_lightning', 'gather_rune', 'conductor'),
  };
}

function alteredJobs() {
  const jobs = [];
  const v1style = ['v1', 'c2', 'c2a'].includes(variant);
  for (const [name, deck] of Object.entries(v1style ? alteredDecks() : alteredDecksV2())) {
    for (const p of ['typical', 'red', 'expert']) {
      for (const boss of [false, true]) {
        const n = p === 'expert' ? (boss ? NXB : NX) : (boss ? NB : N);
        jobs.push(job(`alt|${name}|${p}|${boss ? 'boss' : 'wave'}`, { deck, player: p, boss, turns: boss ? 10 : 3, n, chunk: p === 'expert' ? 50 : 250, meta: { name } }));
      }
    }
  }
  return jobs;
}

(async () => {
  const v1style = ['v1', 'c2', 'c2a'].includes(variant);
  const jobs = phase === 'base' ? baseJobs() : phase === 'swaps' ? (v1style ? swapJobs() : swapJobsAll()) : phase === 'altered' ? alteredJobs() : null;
  if (!jobs) throw new Error(`unknown phase ${phase}`);
  process.stderr.write(`${phase} ${variant}: ${jobs.length} jobs\n`);
  const t0 = Date.now();
  const res = await runJobs(jobs);
  const out = res.map((r) => { const s = slim(r); s.key = r.job.key; s.meta = r.job.meta || null; s.job = Object.assign({}, r.job); if (Array.isArray(s.job.deck)) s.job.deck = s.job.deck.join(','); return s; });
  fs.writeFileSync(path.join(OUT, `${phase}_${variant}.json`), JSON.stringify(out));
  process.stderr.write(`done in ${((Date.now() - t0) / 1000).toFixed(0)}s\n`);
})().catch((e) => { console.error(e); process.exit(1); });
