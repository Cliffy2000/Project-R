'use strict';
// Rune of Echo spike check on v2: node echo_test.js
const { runJobs } = require('./lib/pool');
const { V2_RULES, V2_CARDS, V2_CARD_FIXES, merge } = require('./lib/variants');
const { variantSet } = require('./lib/variants');
const base = merge(V2_CARDS, V2_CARD_FIXES);
const echoEffects = (cap) => [
  { op: 'gainCombo', amount: 'n' },
  { op: 'buff', changes: 'replays', amount: cap ? 'min(1, floor(combo / per))' : 'floor(combo / per)', appliesTo: 'damage', lasts: 'thisTurn', uses: 1 },
];
const variants = {
  v2: { rules: V2_RULES, cards: base },
  echo_per20: { rules: V2_RULES, cards: merge(base, { rune_of_echo: { values: { per: 20 } } }) },
  hw_m4: { rules: V2_RULES, cards: merge(base, { heavens_wrath: { values: { m: 4 } } }) },
  mageWhiteOnly: { rules: Object.assign({}, V2_RULES, { mageLevels: 1 }), cards: base },
  mageNoCritOnCombo: { rules: V2_RULES, cards: merge(base, { heavens_wrath: { values: { m: 4 } }, rune_of_echo: { values: { per: 20 } } }) },
};
const D = variantSet('v2').decks;
const decks = { 'rune+echo': D.rune_lightning.concat(['rune_of_echo']), 'rune+echo+hw': D.rune_lightning.concat(['rune_of_echo', 'heavens_wrath']), 'rune+echo+heavy': D.rune_lightning.concat(['rune_of_echo', 'heavy_shot']), rune: D.rune_lightning };
(async () => {
  const jobs = [];
  for (const [v, def] of Object.entries(variants)) for (const [dn, deck] of Object.entries(decks)) for (const boss of [false, true]) {
    jobs.push({ key: `${v}|${dn}|${boss}`, variant: v, variantDef: Object.assign({ kind: 'draft' }, def), deck, player: 'typical', n: boss ? 1000 : 3000, turns: boss ? 10 : 3, boss, seed: 1, chunk: 250 });
  }
  const res = await runJobs(jobs, { log: false });
  for (const r of res) {
    const k = r.job.key;
    if (k.endsWith('true')) continue;
    const b = res.find((x) => x.job.key === k.replace('false', 'true'));
    console.log(k.padEnd(32), 'wave', r.wave.mean.toFixed(0), 'boss', b.total.mean.toFixed(0), 'turn p99', Math.max(r.turnAll.p99, b.turnAll.p99), 'max', Math.max(r.turnAll.max, b.turnAll.max), '>=1000', (100 * (r.turnOver[1000] * r.n * 3 + b.turnOver[1000] * b.n * 10) / (r.n * 3 + b.n * 10)).toFixed(1) + '%', 'best', JSON.stringify(r.maxCard.dmg > b.maxCard.dmg ? r.maxCard : b.maxCard));
  }
})();
