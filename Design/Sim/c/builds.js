'use strict';
// Starters plus key builds under several card variants: node builds.js <configFile.js> [n] [players]
// configFile exports { name: variantDef } on the v2 rules (loadSet options: cards, rules...).
const path = require('path');
const fs = require('fs');
const { runJobs } = require('./lib/pool');
const { variantSet } = require('./lib/variants');
const file = process.argv[2];
const n = +(process.argv[3] || 1500);
const players = (process.argv[4] || 'typical,red').split(',');
const loaded = require(path.resolve(file));
const configs = {};
for (const [k, v] of Object.entries(loaded)) if (!k.startsWith('__')) configs[k] = v;
const D = variantSet('v2').decks;
const add = (d, ...ids) => D[d].concat(ids);
const DECKS = {
  arrow: D.arrow_lightning, rune: D.rune_lightning, sword: D.sword_wind,
  'sword+DB': add('sword_wind', 'dragon_blade'),
  'sword+DB+iai+cleave': add('sword_wind', 'dragon_blade', 'iai_slash', 'cleave'),
  'sword+2cleave': add('sword_wind', 'cleave', 'cleave'),
  'rune+echo': add('rune_lightning', 'rune_of_echo'),
  'rune+RoM': add('rune_lightning', 'rune_of_many'),
  'arrow+heavy': add('arrow_lightning', 'heavy_shot'),
  'arrow+arrowstorm': add('arrow_lightning', 'arrowstorm'),
  'sword+cross': add('sword_wind', 'cross_slash'),
  'rune+discharge': add('rune_lightning', 'discharge'),
  'rune+echo+hw': add('rune_lightning', 'rune_of_echo', 'heavens_wrath'),
};
(async () => {
  const jobs = [];
  for (const [name, def] of Object.entries(configs)) for (const [dn, deck] of Object.entries(DECKS)) for (const p of players) for (const boss of [false, true]) {
    jobs.push({ key: `${name}|${dn}|${p}|${boss}`, variant: name, variantDef: Object.assign({ kind: 'draft', ruleset: 'v2' }, def), deck, player: p, n: boss ? Math.round(n / 2) : n, turns: boss ? 10 : 3, boss, seed: 1, chunk: 125 });
  }
  const res = await runJobs(jobs, { log: false });
  const get = (k) => res.find((r) => r.job.key === k);
  const lines = [];
  for (const p of players) {
    lines.push(`player ${p}: per deck  turn mean (T1/T2/T3) boss/turn | p90/p99/max turn, >=500 share`);
    for (const name of Object.keys(configs)) {
      const parts = [];
      for (const dn of Object.keys(DECKS)) {
        const w = get(`${name}|${dn}|${p}|false`); const b = get(`${name}|${dn}|${p}|true`);
        const o5 = (w.turnOver[500] * w.n * 3 + b.turnOver[500] * b.n * 10) / (w.n * 3 + b.n * 10);
        parts.push(`${dn} ${Math.round(w.wave.mean / 3)} (${w.perTurn.map((t) => Math.round(t.mean)).join('/')}) b${Math.round(b.total.mean / 10)} | ${Math.round(Math.max(w.turnAll.p90, b.turnAll.p90))}/${Math.round(Math.max(w.turnAll.p99, b.turnAll.p99))}/${Math.round(Math.max(w.turnAll.max, b.turnAll.max))} ${(100 * o5).toFixed(1)}%`);
      }
      lines.push(`  ${name}`);
      for (const x of parts) lines.push(`      ${x}`);
    }
  }
  console.log(lines.join('\n'));
  fs.writeFileSync(path.join(__dirname, 'out', `builds_${path.basename(file, '.js')}.txt`), lines.join('\n'));
})().catch((e) => { console.error(e); process.exit(1); });
