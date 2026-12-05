'use strict';
// Loads a card set (live or draft) from the project's JSON into engine-ready card defs and rules.
// Everything numeric that the JSON states is read from it; the fervor bonuses (stated in prose in
// the draft keywords.json) are parameters here with the draft's defaults, so variants can be run.
const fs = require('fs');
const path = require('path');
const { compile } = require('./formula');

const ROOT = path.resolve(__dirname, '..', '..', '..', '..');
const P = (...a) => path.join(ROOT, ...a);
const readJson = (f) => JSON.parse(fs.readFileSync(f, 'utf8'));

function loadSettings() {
  const s = readJson(P('Assets', 'Data', 'combat_settings.json'));
  return {
    handSize: s.handSize, actionsPerTurn: s.actionsPerTurn, turnsPerWave: s.turnsPerWave,
    turnsPerBossWave: s.turnsPerBossWave, discardsPerWave: s.discardsPerWave, maxReplays: s.maxReplays,
  };
}

// Rules Design/Draft/keywords.json states in prose, by draft version. ruleset 'v2' (the default)
// reads Design/Draft/*.json; 'v1' reads the v1 copies in Design/Draft/history/.
const DRAFT_FERVOR = {
  whiteMult: 1.2, critChance: 0.25, critMult: 2.5,
  redBonusHits: 2, redLastCrit: true,
  // turn end: red drops to this level (2 = yellow); other levels drop by turnEndDrop (0: they stay)
  redDropTo: 2,
  turnEndDrop: 0,
};
const RULESETS = {
  // v1: red lasts the turn; progress clears at turn end (level stays); bonus hits 75%
  v1: { redRule: 'default', redBonusFrac: 0.75, keepProgress: false,
    cardsFile: ['Design', 'Draft', 'history', 'v1-cards.json'], keywordsFile: ['Design', 'Draft', 'history', 'v1-keywords.json'] },
  // v2: red is spent by the first elf attack at red (gauge -> yellow, 0 progress); none/white/yellow
  // keep level and progress at turn end, unspent red -> yellow; bonus hits 50%
  v2: { redRule: 'B', redSpendTo: 2, redBonusFrac: 0.5, keepProgress: true,
    cardsFile: ['Design', 'Draft', 'cards.json'], keywordsFile: ['Design', 'Draft', 'keywords.json'] },
};

function compileSteps(list, values, info) {
  return (list || []).map((o) => {
    switch (o.op) {
      case 'attack': {
        info.attacks.push(o);
        const names = new Set();
        const st = {
          op: 'attack', keyword: o.keyword || null, alwaysCrit: !!o.alwaysCrit,
          hits: compile(o.hits === undefined ? 1 : o.hits, values, names),
          damage: compile(o.damage, values, names),
          src: o,
        };
        st.names = names; names.forEach((n) => info.names.add(n));
        return st;
      }
      case 'gainCombo': info.gainsCombo = true; return { op: 'gainCombo', amount: compile(o.amount, values, info.names) };
      case 'setCombo': info.resetsCombo = true; return { op: 'setCombo', value: compile(o.value, values, info.names) };
      case 'draw': info.draws = true; return { op: 'draw', card: o.card || null, count: compile(o.count === undefined ? 1 : o.count, values, info.names) };
      case 'gainActions': info.gainsActions = true; return { op: 'gainActions', amount: compile(o.amount, values, info.names) };
      case 'buff': {
        const bn = new Set();
        const b = { changes: o.changes, amount: compile(o.amount, values, bn), appliesTo: o.appliesTo || null, lasts: o.lasts, uses: o.uses || 0, src: o };
        b.readsCombo = bn.has('combo');
        info.buffs.push(b);
        return { op: 'buff', buff: b };
      }
      case 'repeat': {
        const names = new Set();
        const t = compile(o.times, values, names);
        names.forEach((n) => info.names.add(n));
        if (names.has('combo')) info.readsCombo = true;
        return { op: 'repeat', times: t, steps: compileSteps(o.steps, values, info) };
      }
      case 'if': return { op: 'if', cond: compile(o.if, values, info.names), then: compileSteps(o.then, values, info), else: compileSteps(o.else, values, info) };
      case 'onLevelUp': info.onLevelUp = true; return { op: 'onLevelUp', steps: compileSteps(o.steps, values, info) };
      case 'levelUp': info.levelUp = true; return { op: 'levelUp' };
      default: throw new Error(`unknown op ${o.op}`);
    }
  });
}

function buildCard(raw, keywords, overrides) {
  const ov = (overrides && overrides[raw.id]) || {};
  const values = Object.assign({}, raw.values || {}, ov.values || {});
  const info = { attacks: [], buffs: [], names: new Set() };
  const effects = compileSteps(ov.effects || raw.effects, values, info);
  const def = {
    id: raw.id, owner: raw.owner, rarity: raw.rarity, cost: ov.cost !== undefined ? ov.cost : raw.cost,
    tags: raw.tags || [], values, effects,
    replaysAtRed: ov.replaysAtRed !== undefined ? ov.replaysAtRed : (raw.replaysAtRed || 0),
    toHandOnFirstRed: !!raw.toHandOnFirstRed, unique: !!raw.unique,
  };
  const kws = [...new Set(info.attacks.map((a) => a.keyword).filter(Boolean))];
  def.isAttack = info.attacks.length > 0;
  def.kws = kws;
  def.isElfAttack = def.isAttack && raw.owner === 'elf';
  def.isLightning = kws.includes('lightning') || def.tags.includes('lightning');
  const own = new Set(def.tags); own.add(raw.id);
  def.ownTags = own;
  const tagSet = new Set(own);
  for (const k of kws) { tagSet.add(k); if (keywords[k]) tagSet.add(keywords[k].category); }
  // as GameData.ReadCard: 'damage' for any attack step, 'support' for any other step (a card can have both)
  if (def.isAttack) tagSet.add('damage');
  if ((function hasSupport(steps) { return steps.some((s) => (s.op === 'repeat' ? hasSupport(s.steps) : s.op === 'if' ? hasSupport(s.then) || hasSupport(s.else) : s.op !== 'attack')); })(effects)) tagSet.add('support');
  if (def.isElfAttack) tagSet.add('elf');
  def.tagSet = tagSet;
  const allAttackSteps = [];
  (function walk(steps) {
    for (const s of steps) {
      if (s.op === 'attack') allAttackSteps.push(s);
      if (s.steps) walk(s.steps);
      if (s.then) { walk(s.then); walk(s.else); }
    }
  })(effects);
  const attackNames = new Set();
  for (const a of allAttackSteps) a.names.forEach((n) => attackNames.add(n));
  def.readsCombo = attackNames.has('combo') || !!info.readsCombo;
  def.readsChain = attackNames.has('chain');
  def.readsHits = info.names.has('hits') || attackNames.has('hits');
  def.gainsCombo = !!info.gainsCombo;
  def.resetsCombo = !!info.resetsCombo;
  def.draws = !!info.draws;
  def.levelUp = !!info.levelUp;
  def.onLevelUp = !!info.onLevelUp;
  def.buffs = info.buffs;
  def.nextBuffs = info.buffs.filter((b) => ['hits', 'replays', 'cost'].includes(b.changes) && (b.lasts === 'nextCard' || b.uses > 0));
  def.turnBuffs = info.buffs.filter((b) => !def.nextBuffs.includes(b));
  // static numbers: first attack at combo 0, chain 0, no buffs
  const fake = { combo: 0, streak: 1, hitsThisTurn: 0, turn: 1, actions: 4, hand: [], deck: [], chain: 0, copiesOf: () => 1 };
  const first = allAttackSteps[0];
  def.baseFirstHit = first ? first.damage(fake, { card: null, chain: 0 }) : 0;
  def.baseHits = first ? Math.floor(first.hits(fake, { card: null, chain: 0 }) + 1e-9) : 0;
  def.baseTotal = def.baseFirstHit * def.baseHits;
  def.firstKw = first ? first.keyword : null;
  return def;
}

function loadKeywordsLive() {
  const k = readJson(P('Assets', 'Data', 'keywords.json'));
  const keywords = {};
  for (const d of k.damage) keywords[d.id] = { id: d.id, category: d.category, comboGain: d.comboGain === undefined ? null : compile(d.comboGain), fervor: 0 };
  return { keywords, switchGain: k.combo.switchGain || 0 };
}

function loadKeywordsDraft(file) {
  const k = readJson(file || P('Design', 'Draft', 'keywords.json'));
  const keywords = {};
  for (const d of k.damage) keywords[d.id] = { id: d.id, category: d.category, comboGain: compile(d.comboGain), fervor: d.fervor || 0, owner: d.owner };
  const f = k.fervor;
  return { keywords, pointsToNext: [f.pointsToNext.none, f.pointsToNext.white, f.pointsToNext.yellow] };
}

// opts: { cardsFile, keywordsFile, rules: {...overrides}, cards: {id: {values, cost}} overrides,
//         keywordFervor: {arrow: n}, extraCards: [raw], settings: {...} }
function loadSet(kind, opts = {}) {
  const settings = Object.assign(loadSettings(), opts.settings || {});
  let rules;
  let rawCards;
  const decks = {};
  if (kind === 'live') {
    const kw = loadKeywordsLive();
    rules = { name: 'live', fervor: false, comboMode: 'streak', switchGain: kw.switchGain, keywords: kw.keywords, ref: 32 };
    const cj = readJson(opts.cardsFile || P('Assets', 'Data', 'cards.json'));
    rawCards = cj.cards.filter((c) => c.id);
    const dj = readJson(P('Assets', 'Data', 'decks.json'));
    for (const d of dj.decks) decks[d.id] = d.list;
  } else {
    const rs = RULESETS[opts.ruleset || 'v2'];
    if (!rs) throw new Error(`no ruleset ${opts.ruleset}`);
    const { cardsFile, keywordsFile, ...rsRules } = rs;
    const kw = loadKeywordsDraft(opts.keywordsFile || P(...keywordsFile));
    rules = Object.assign({ name: `draft-${opts.ruleset || 'v2'}`, fervor: true, comboMode: 'flat', keywords: kw.keywords, pointsToNext: kw.pointsToNext, ref: 40 }, DRAFT_FERVOR, rsRules);
    const cj = readJson(opts.cardsFile || P(...cardsFile));
    rawCards = cj.cards.filter((c) => c.id);
    for (const [id, list] of Object.entries(cj.decks)) if (Array.isArray(list)) decks[id] = list;
  }
  if (opts.decks) Object.assign(decks, opts.decks);
  Object.assign(rules, opts.rules || {});
  if (opts.keywordFervor) for (const [k, v] of Object.entries(opts.keywordFervor)) rules.keywords[k].fervor = v;
  if (opts.keywordComboGain) for (const [k, v] of Object.entries(opts.keywordComboGain)) rules.keywords[k].comboGain = compile(v);
  if (opts.extraCards) rawCards = rawCards.concat(opts.extraCards);
  const cards = {};
  for (const raw of rawCards) cards[raw.id] = buildCard(raw, rules.keywords, opts.cards);
  return { kind, rules, settings, cards, decks, raw: rawCards, opts };
}

module.exports = { loadSet, ROOT, P, readJson, DRAFT_FERVOR, RULESETS };
