'use strict';
// Runs Monte Carlo jobs on all cores. A job: { key, variant, deck (name or list), player,
// playerOpts, n, turns, boss, redRule, seed, chunk }. Big jobs are split into chunks of waves
// and merged (each chunk has its own seed range, so results don't depend on the core count).
const { Worker, isMainThread, parentPort } = require('worker_threads');
const os = require('os');
const path = require('path');

if (!isMainThread) {
  const { variantSet } = require('./variants');
  const { runDeck } = require('./sim');
  parentPort.on('message', (job) => {
    try {
      const set = variantSet(job.variant, job.variantDef);
      const deck = Array.isArray(job.deck) ? job.deck : set.decks[job.deck];
      if (!deck) throw new Error(`no deck ${job.deck} in ${job.variant}`);
      const s = runDeck(set, deck, { n: job.n, turns: job.turns, boss: job.boss, redRule: job.redRule, player: job.player, playerOpts: job.playerOpts, seed: job.seed });
      parentPort.postMessage({ ok: true, id: job._id, res: s });
    } catch (e) {
      parentPort.postMessage({ ok: false, id: job._id, err: String(e.stack || e) });
    }
  });
}

function mergeSummaries(parts) {
  // re-summarize from the per-wave arrays is not possible (they're aggregated); merge what we use
  const { stats } = require('./sim');
  const n = parts.reduce((a, p) => a + p.n, 0);
  const turns = parts[0].turns;
  const w = (f) => parts.reduce((a, p) => a + f(p) * p.n, 0) / n;
  const cum = parts.flatMap((p) => p.cum);
  const perTurn = [];
  for (let t = 0; t < turns; t++) {
    const xs = cum.map((c) => c[t] - (t ? c[t - 1] : 0));
    perTurn.push(stats(xs));
  }
  const levelStart = [];
  const redBy = [];
  for (let t = 0; t < turns; t++) {
    levelStart.push([0, 1, 2, 3].map((k) => w((p) => p.levelStart[t][k])));
    redBy.push(w((p) => p.redBy[t]));
  }
  const firstRed = [];
  for (let t = 0; t < turns; t++) firstRed.push(w((p) => p.firstRed[t]));
  const cards = {};
  for (const p of parts) for (const [id, c] of Object.entries(p.cards)) {
    const a = cards[id] || (cards[id] = { plays: 0, dmg: 0, actions: 0, max: 0, atRed: 0, lvDmg: [0, 0, 0, 0], lvN: [0, 0, 0, 0], lvAct: [0, 0, 0, 0] });
    a.plays += c.plays; a.dmg += c.dmg; a.actions += c.actions; a.atRed += c.atRed; if (c.max > a.max) a.max = c.max;
    for (let k = 0; k < 4; k++) { a.lvDmg[k] += c.lvDmg[k]; a.lvN[k] += c.lvN[k]; a.lvAct[k] += c.lvAct[k]; }
  }
  for (const a of Object.values(cards)) { a.perPlay = a.dmg / a.plays; a.playsPerWave = a.plays / n; a.redShare = a.atRed / a.plays; }
  const allTurns = [];
  for (const c of cum) for (let t = 0; t < turns; t++) allTurns.push(c[t] - (t ? c[t - 1] : 0));
  const comboAt = {};
  for (const p of parts) for (const [id, v] of Object.entries(p.comboAt)) { const b = comboAt[id] || (comboAt[id] = [0, 0]); b[0] += v * p.cards[id].plays; b[1] += p.cards[id].plays; }
  for (const k of Object.keys(comboAt)) comboAt[k] = comboAt[k][0] / comboAt[k][1];
  const turnOver = {};
  for (const th of [300, 400, 500, 600, 750, 1000, 1500, 2000]) turnOver[th] = allTurns.filter((x) => x >= th).length / allTurns.length;
  const turnUnder = {};
  for (const th of [100, 125, 150]) turnUnder[th] = allTurns.filter((x) => x <= th).length / allTurns.length;
  const rt = { redSum: 0, redN: 0, nonSum: 0, nonN: 0 };
  for (const p of parts) for (const k of Object.keys(rt)) rt[k] += p.rt[k];
  const firstYellow = [];
  for (let t = 0; t < turns; t++) firstYellow.push(w((p) => p.firstYellow[t]));
  const fv = {};
  for (const k of Object.keys(parts[0].fv)) fv[k] = w((p) => p.fv[k]);
  return {
    rt, turnOver, turnUnder, firstYellow, fv,
    n, turns, perTurn, levelStart, redBy, firstRed,
    redEver: w((p) => p.redEver),
    wave: stats(cum.map((c) => c[Math.min(turns, 3) - 1])),
    total: stats(cum.map((c) => c[turns - 1])),
    turnAll: stats(allTurns),
    cum,
    cards,
    playLevels: [0, 1, 2, 3].map((k) => w((p) => p.playLevels[k])),
    maxCard: parts.reduce((m, p) => (p.maxCard.dmg > m.dmg ? p.maxCard : m), { dmg: 0 }),
    comboAt,
    discards: w((p) => p.discards),
    refunds: w((p) => p.refunds),
    dragonReturned: w((p) => p.dragonReturned),
  };
}

async function runJobs(jobs, { threads = Math.max(1, os.cpus().length - 2), log = true } = {}) {
  const tasks = [];
  jobs.forEach((job, j) => {
    const chunk = job.chunk || 500;
    const parts = Math.max(1, Math.ceil(job.n / chunk));
    for (let k = 0; k < parts; k++) {
      tasks.push(Object.assign({}, job, { _job: j, _part: k, n: Math.min(chunk, job.n - k * chunk), seed: (job.seed || 1) * 100 + k + 1 }));
    }
  });
  const results = jobs.map(() => []);
  let next = 0;
  let done = 0;
  const t0 = Date.now();
  await new Promise((resolve, reject) => {
    const workers = [];
    const nw = Math.min(threads, tasks.length);
    if (!tasks.length) return resolve();
    for (let i = 0; i < nw; i++) {
      const w = new Worker(__filename);
      workers.push(w);
      const feed = () => {
        if (next >= tasks.length) { w.terminate(); return; }
        const t = tasks[next];
        t._id = next++;
        w.postMessage(t);
      };
      w.on('message', (m) => {
        if (!m.ok) { reject(new Error(m.err)); workers.forEach((x) => x.terminate()); return; }
        const t = tasks[m.id];
        results[t._job][t._part] = m.res;
        done++;
        if (log && (done % 20 === 0 || done === tasks.length)) process.stderr.write(`  ${done}/${tasks.length} chunks, ${((Date.now() - t0) / 1000).toFixed(0)}s\n`);
        if (done === tasks.length) resolve();
        feed();
      });
      w.on('error', reject);
      feed();
    }
  });
  return jobs.map((job, j) => Object.assign({ job }, mergeSummaries(results[j])));
}

module.exports = { runJobs };
