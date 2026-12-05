// Runs a named experiment (a list of configurations from experiments.js) on a worker pool.
// usage: node run.js <experiment> [workers]
// Writes results/<experiment>.json: one entry per configuration (summary, kill data, top turns).
'use strict';
const { Worker, isMainThread, parentPort, workerData } = require('worker_threads');
const fs = require('fs');
const path = require('path');
const os = require('os');

if (!isMainThread) {
  const S = require('./sim');
  const P = require('./planner');
  parentPort.on('message', (job) => {
    try {
      if (job.kind === 'V') {
        const { rules, deck } = S.build(job.cfg);
        const V = P.estimateV(rules, deck, { samples: job.cfg.vSamples || 150, K: 3, seed: 4242 });
        parentPort.postMessage({ id: job.id, V });
        return;
      }
      const r = S.runWaves(job.cfg);
      const s = S.summarize(r);
      parentPort.postMessage({
        id: job.id,
        res: {
          name: job.cfg.name, cfg: r.cfg, deckList: r.deckList, turns: r.turns, N: r.N, V: r.V,
          summary: s, top: r.top, cardStats: r.cardStats, nodesPerTurn: r.nodesPerTurn, maxNodes: r.maxNodes, ms: r.ms,
          dmg: r.dmg, exp: r.exp.map((w) => w.map((x) => Math.round(x))),
          lvl: r.lvl, pts: r.pts, maxl: r.maxl, rreach: r.rreach, rplay: r.rplay, rwaste: r.rwaste,
        },
      });
    } catch (e) { parentPort.postMessage({ id: job.id, error: String(e.stack || e) }); }
  });
  return;
}

async function main() {
  const name = process.argv[2];
  const nw = +process.argv[3] || Math.max(1, os.cpus().length - 2);
  const X = require('./experiments');
  if (!X[name]) { console.error('unknown experiment ' + name + '; have: ' + Object.keys(X).join(', ')); process.exit(1); }
  const cfgs = X[name]();
  const outDir = path.join(__dirname, 'results');
  fs.mkdirSync(outDir, { recursive: true });
  const vFile = path.join(outDir, 'V_cache.json');
  const vCache = fs.existsSync(vFile) ? JSON.parse(fs.readFileSync(vFile, 'utf8')) : {};

  const workers = [];
  const pending = new Map();
  let seq = 0;
  for (let i = 0; i < nw; i++) {
    const w = new Worker(__filename);
    w.on('message', (m) => { const p = pending.get(m.id); pending.delete(m.id); p(m); });
    w.on('error', (e) => console.error('worker error', e));
    workers.push(w);
  }
  const idle = workers.slice();
  const queue = [];
  function submit(job) {
    return new Promise((resolve) => { job.id = ++seq; queue.push({ job, resolve }); pump(); });
  }
  function pump() {
    while (idle.length && queue.length) {
      const w = idle.pop(); const { job, resolve } = queue.shift();
      pending.set(job.id, (m) => { idle.push(w); resolve(m); pump(); });
      w.postMessage(job);
    }
  }

  // Phase 1: value tables for planner configurations that name a vKey and have none cached.
  const t0 = Date.now();
  const needV = new Map();
  for (const c of cfgs) {
    if ((c.policy || 'planner') === 'naive' || c.V) continue;
    const key = c.vKey || JSON.stringify({ mode: c.mode, deck: c.deck, add: c.add, remove: c.remove, patches: c.patches, fervor: c.fervor, cardsFile: c.cardsFile, kwFervor: c.kwFervor, kwCombo: c.kwCombo, synth: c.synth, version: c.version });
    c._vKey = key;
    if (!vCache[key] && !needV.has(key)) needV.set(key, c.vBase || c);
  }
  await Promise.all([...needV.entries()].map(([key, base]) => submit({ kind: 'V', cfg: base }).then((m) => {
    if (m.error) throw new Error(m.error);
    vCache[key] = m.V;
  })));
  fs.writeFileSync(vFile, JSON.stringify(vCache));
  console.log(`V tables: ${needV.size} computed in ${((Date.now() - t0) / 1000).toFixed(0)}s`);

  // Phase 2: the runs.
  let done = 0;
  const results = await Promise.all(cfgs.map((c) => {
    if (c._vKey) c.V = vCache[c._vKey];
    return submit({ kind: 'run', cfg: c }).then((m) => {
      done++;
      if (m.error) { console.error(c.name, m.error); return { name: c.name, error: m.error }; }
      const s = m.res.summary;
      console.log(`[${done}/${cfgs.length}] ${c.name}: turn ${s.perTurnMean.toFixed(1)}, wave3 ${s.wave3Mean.toFixed(1)}, ${(m.res.ms / 1000).toFixed(0)}s`);
      return m.res;
    });
  }));
  fs.writeFileSync(path.join(outDir, name + '.json'), JSON.stringify(results));
  console.log(`done ${name} in ${((Date.now() - t0) / 1000).toFixed(0)}s`);
  for (const w of workers) w.terminate();
}
main().catch((e) => { console.error(e); process.exit(1); });
