'use strict';
// Rule / number sweeps on the three draft starters. node sweep.js <configFile.js> [n] [players]
// configFile exports { name: variantDef } (loadSet options: rules, cards, keywordFervor, decks).
const path = require('path');
const fs = require('fs');
const { runJobs } = require('./lib/pool');
const { killFromQuant, slim } = require('./lib/sim');
const file = process.argv[2];
const n = +(process.argv[3] || 1500);
const players = (process.argv[4] || 'typical').split(',');
const loaded = require(path.resolve(file));
const ruleset = loaded.__ruleset || 'v2';
const configs = {};
for (const [k, v] of Object.entries(loaded)) if (!k.startsWith('__')) configs[k] = v;
const DECKS = ['arrow_lightning', 'rune_lightning', 'sword_wind'];
(async () => {
  const jobs = [];
  for (const [name, def] of Object.entries(configs)) for (const deck of DECKS) for (const p of players) for (const boss of [false, true]) {
    jobs.push({ key: `${name}|${deck}|${p}|${boss ? 'boss' : 'wave'}`, variant: name, variantDef: Object.assign({ kind: 'draft', ruleset }, def), deck, player: p, n: boss ? Math.round(n / 2) : n, turns: boss ? 10 : 3, boss, seed: 1, chunk: 125 });
  }
  const res = await runJobs(jobs, { log: false });
  const out = res.map((r) => { const s = slim(r); s.key = r.job.key; return s; });
  const get = (k) => out.find((r) => r.key === k);
  const f0 = (x) => Math.round(x).toString();
  const lines = [];
  const ab = { arrow_lightning: 'AL', rune_lightning: 'RL', sword_wind: 'SW' };
  for (const p of players) {
    lines.push(`player ${p}: wave means AL/RL/SW, spread; boss means, spread; per deck T1/T2/T3, red reached by T3 (share of waves), xN = red turn / non-red turn damage (turns 2+)`);
    for (const name of Object.keys(configs)) {
      const w = DECKS.map((d) => get(`${name}|${d}|${p}|wave`));
      const b = DECKS.map((d) => get(`${name}|${d}|${p}|boss`));
      const wm = w.map((x) => x.wave.mean); const bm = b.map((x) => x.total.mean);
      const sp = Math.max(...wm) / Math.min(...wm) - 1; const spb = Math.max(...bm) / Math.min(...bm) - 1;
      const redBy3 = (x) => x.firstRed.slice(0, 3).reduce((a, c) => a + c, 0);
      lines.push(name.padEnd(30) + wm.map((x) => f0(x).padStart(6)).join('') + `${(100 * sp).toFixed(0).padStart(5)}% |` + bm.map((x) => f0(x).padStart(6)).join('') + `${(100 * spb).toFixed(0).padStart(5)}% | ` + DECKS.map((d, i) => `${ab[d]} ${w[i].perTurn.map((t) => f0(t.mean)).join('/')} r${Math.round(100 * redBy3(w[i]))}% x${(w[i].rt.redN && w[i].rt.nonN ? (w[i].rt.redSum / w[i].rt.redN) / (w[i].rt.nonSum / w[i].rt.nonN) : NaN).toFixed(2)}`).join('  '));
    }
  }
  console.log(lines.join('\n'));
  fs.writeFileSync(path.join(__dirname, 'out', `sweep_${path.basename(file, '.js')}.json`), JSON.stringify(out));
  fs.writeFileSync(path.join(__dirname, 'out', `sweep_${path.basename(file, '.js')}.txt`), lines.join('\n'));
})().catch((e) => { console.error(e); process.exit(1); });
