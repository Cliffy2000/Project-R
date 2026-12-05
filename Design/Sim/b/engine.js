// Project R combat rules, data-driven from the JSON files.
// Two rule sets: "live" (Assets/Data: streak/switch Combo, no fervor) and "draft"
// (Design/Draft: fervor gauge, chain, crits, vulnerable). Follows Assets/Scripts/Combat/Combat.cs
// for draw / discard / buff timing. Card piles are kept as counts per card type: the draw
// pile is shuffled and unknown, so drawing a uniformly random card from it is equivalent.
'use strict';
const fs = require('fs');
const path = require('path');

const ROOT = path.resolve(__dirname, '..', '..', '..');
const readJson = (p) => JSON.parse(fs.readFileSync(path.join(ROOT, p), 'utf8'));

// ---------- Formulas ----------
const F = {
  floor: Math.floor, ceil: Math.ceil, abs: Math.abs, min: Math.min, max: Math.max,
  round: (x) => Math.sign(x) * Math.round(Math.abs(x)), _if: (c, a, b) => (c ? a : b),
};
function compile(src) {
  if (src === undefined || src === null) return null;
  if (typeof src === 'number') { const v = src; return () => v; }
  const s = String(src).trim();
  if (/^-?\d+(\.\d+)?$/.test(s)) { const v = +s; return () => v; }
  let js = '';
  const re = /\s*(?:([A-Za-z_]\w*)|(\d+(?:\.\d+)?)|(&&|\|\||==|!=|<=|>=|[-+*/%()<>!,]))/y;
  let m; re.lastIndex = 0;
  while (re.lastIndex < s.length && (m = re.exec(s))) {
    if (m[1]) {
      const rest = s.slice(re.lastIndex);
      if (/^\s*\(/.test(rest)) js += 'F.' + (m[1] === 'if' ? '_if' : m[1]);
      else js += 'R(' + JSON.stringify(m[1]) + ')';
    } else if (m[2]) js += m[2];
    else js += m[3];
  }
  const fn = new Function('R', 'F', 'return +(' + js + ');');
  return (R) => fn(R, F);
}

// ---------- Rules ----------
const DEFAULT_FERVOR = {
  need: [6, 6, 8],       // none->white, white->yellow, yellow->red
  white: 0.20,           // +20% per hit at white or higher
  yellowCrit: 0.25,      // crit chance per hit at yellow or higher
  redBonusHits: 2,       // hits added in front at red
  redBonusFrac: 0.75,    // each at 75% of the card's first hit
  redLastCrit: true,     // the card's last hit always crits at red
  critMult: 2.5,
  variant: 'default',    // 'default': red lasts the turn; 'B': spent by the first elf attack at red
};

// Draft versions: their data files and the rules that changed between them.
// v1: red lasts the turn, progress clears at turn end, red bonus hits at 75%.
// v2: red is spent by the first elf attack at red, progress carries (red drops to yellow 0), bonus hits at 50%.
const VERSIONS = {
  v1: { cards: 'Design/Draft/history/v1-cards.json', keywords: 'Design/Draft/history/v1-keywords.json', fervor: {} },
  v2: { cards: 'Design/Draft/history/v2-cards.json', keywords: 'Design/Draft/history/v2-keywords.json', fervor: { variant: 'B', redBonusFrac: 0.5, progressCarries: true } },
};

function loadRules(mode, overrides = {}) {
  const settings = readJson('Assets/Data/combat_settings.json');
  const rules = {
    mode,
    handSize: settings.handSize, actionsPerTurn: settings.actionsPerTurn,
    turnsPerWave: settings.turnsPerWave, turnsPerBossWave: settings.turnsPerBossWave,
    discardsPerWave: settings.discardsPerWave, maxReplays: settings.maxReplays,
    keywords: {}, switchGain: null, fervor: null,
  };
  if (mode === 'live') {
    const kw = readJson('Assets/Data/keywords.json');
    rules.switchGain = compile(kw.combo.switchGain ?? 0);
    for (const k of kw.damage) rules.keywords[k.id] = { id: k.id, category: k.category, comboGain: compile(k.comboGain), fervor: 0 };
  } else {
    const ver = VERSIONS[overrides.version || 'v1'];
    const kw = readJson(overrides.keywordsFile || ver.keywords);
    const kf = overrides.kwFervor || {}, kc = overrides.kwCombo || {};
    for (const k of kw.damage) rules.keywords[k.id] = { id: k.id, category: k.category, comboGain: compile(kc[k.id] ?? k.comboGain), fervor: kf[k.id] ?? (k.fervor || 0), owner: k.owner };
    const need = kw.fervor && kw.fervor.pointsToNext ? [kw.fervor.pointsToNext.none, kw.fervor.pointsToNext.white, kw.fervor.pointsToNext.yellow] : DEFAULT_FERVOR.need;
    rules.fervor = Object.assign({}, DEFAULT_FERVOR, { need }, ver.fervor, overrides.fervor || {});
    rules.version = overrides.version || 'v1';
  }
  let i = 0; for (const k of Object.values(rules.keywords)) k.idx = i++;
  return rules;
}

// ---------- Cards ----------
function loadCardDefs(mode, cardsFile, version) {
  const file = cardsFile || (mode === 'live' ? 'Assets/Data/cards.json' : VERSIONS[version || 'v1'].cards);
  const j = readJson(file);
  const defs = {};
  for (const c of j.cards) if (c.id) defs[c.id] = c;
  return { defs, decks: j.decks };
}
function liveDecks() {
  const j = readJson('Assets/Data/decks.json');
  const out = {}; for (const d of j.decks) if (!d.fixed) out[d.id] = d.list; return out;
}

// Apply card value / cost patches: { id: { values: {...}, cost: n, effects: [...], ... } }
function patchDefs(defs, patches) {
  const out = JSON.parse(JSON.stringify(defs));
  for (const [id, p] of Object.entries(patches || {})) {
    if (!out[id]) throw new Error('patch: no card ' + id);
    for (const [k, v] of Object.entries(p)) {
      if (k === 'values') out[id].values = Object.assign({}, out[id].values, v);
      else out[id][k] = v;
    }
  }
  return out;
}

let buffSeq = 0;
function compileSteps(list, rules, typeIndex) {
  return (list || []).map((s) => {
    switch (s.op) {
      case 'attack': {
        const kw = s.keyword ? rules.keywords[s.keyword] : null;
        if (s.keyword && !kw) throw new Error('unknown keyword ' + s.keyword);
        return { op: 'attack', hits: compile(s.hits ?? 1), damage: compile(s.damage), kw, alwaysCrit: !!s.alwaysCrit, noExtraHits: !!s.noExtraHits };
      }
      case 'gainCombo': return { op: 'gainCombo', amount: compile(s.amount) };
      case 'setCombo': return { op: 'setCombo', value: compile(s.value) };
      case 'draw': return { op: 'draw', count: compile(s.count ?? 1), card: s.card || null };
      case 'gainActions': return { op: 'gainActions', amount: compile(s.amount) };
      case 'buff': return { op: 'buff', changes: s.changes, amount: compile(s.amount), appliesTo: s.appliesTo || null, lasts: s.lasts, uses: s.uses || 0, id: ++buffSeq };
      case 'repeat': return { op: 'repeat', times: compile(s.times), steps: compileSteps(s.steps, rules, typeIndex) };
      case 'if': return { op: 'if', cond: compile(s.if), then: compileSteps(s.then, rules, typeIndex), else: compileSteps(s.else, rules, typeIndex) };
      case 'onLevelUp': return { op: 'onLevelUp', steps: compileSteps(s.steps, rules, typeIndex) };
      case 'levelUp': return { op: 'levelUp' };
      default: throw new Error('unknown op ' + s.op);
    }
  });
}
function allSteps(steps, out = []) {
  for (const s of steps) {
    out.push(s);
    if (s.steps) allSteps(s.steps, out);
    if (s.then) allSteps(s.then, out);
    if (s.else) allSteps(s.else, out);
  }
  return out;
}

// A deck: its card types (distinct ids), counts, compiled cards.
function buildDeck(list, defs, rules) {
  const ids = [...new Set(list)];
  const T = ids.length;
  const typeIndex = {}; ids.forEach((id, i) => (typeIndex[id] = i));
  const counts = new Int8Array(T); for (const id of list) counts[typeIndex[id]]++;
  const cards = ids.map((id, t) => {
    const d = defs[id]; if (!d) throw new Error('no card ' + id);
    const effects = compileSteps(d.effects, rules, typeIndex);
    const all = allSteps(effects);
    const own = (d.tags || []).slice();
    const tags = new Set(own); tags.add(id);
    let isAttack = false, firstAttack = null, lightning = own.includes('lightning');
    for (const s of all) {
      if (s.op === 'attack') {
        isAttack = true; tags.add('damage');
        if (!firstAttack) firstAttack = s;
        if (s.kw) { tags.add(s.kw.id); tags.add(s.kw.category); if (s.kw.id === 'lightning') lightning = true; }
      } else if (!['repeat', 'if', 'onLevelUp'].includes(s.op)) tags.add('support');
      if (s.op === 'draw' && s.card) {
        s.cardIdx = typeIndex[s.card] ?? -1; // not in deck: draws nothing
      }
    }
    return {
      t, id, owner: d.owner, rarity: d.rarity, cost: d.cost, values: d.values || {}, effects,
      tags, ownTags: own.concat([id]), isAttack, firstAttack, lightning,
      elfAttack: d.owner === 'elf' && isAttack,
      replaysAtRed: d.replaysAtRed || 0, toHandOnFirstRed: !!d.toHandOnFirstRed,
      copies: counts[t],
      draws: all.some((s) => s.op === 'draw' && !s.card),
    };
  });
  const formulas = (steps) => steps.flatMap((s) => [s.damage, s.hits, s.amount, s.times, s.value, s.if].filter((x) => typeof x === 'string').concat(s.steps ? formulas(s.steps) : [], s.then ? formulas(s.then) : [], s.else ? formulas(s.else) : []));
  const readsHits = cards.some((c) => formulas(defs[c.id].effects || []).some((f) => /hits/.test(f)));
  const redCards = cards.filter((c) => c.toHandOnFirstRed).map((c) => c.t);
  const specTargets = [...new Set(cards.flatMap((c) => allSteps(c.effects).filter((s) => s.op === 'draw' && s.card && s.cardIdx >= 0).map((s) => s.cardIdx)))];
  return { list, ids, T, counts, cards, typeIndex, total: list.length, readsHits, redCards, specTargets };
}

// ---------- State ----------
class State {
  constructor(T) {
    if (T === undefined) return;
    this.h = new Int8Array(T); this.p = new Int8Array(T); this.d = new Int8Array(T);
    this.hn = 0; this.pn = 0; this.dn = 0;
    this.act = 0; this.dis = 0; this.combo = 0; this.chain = 0; this.kw = -1; this.streak = 0; this.hits = 0;
    this.lvl = 0; this.prog = 0; this.red = 0; this.vuln = 0; this.turn = 0; this.playNo = 0;
    this.buffs = [];
    this.redThisTurn = 0; this.maxLvl = 0; this.redReached = 0; this.redPlays = 0; this.redWasted = 0;
  }
  clone() {
    const s = new State();
    s.h = this.h.slice(); s.p = this.p.slice(); s.d = this.d.slice();
    s.hn = this.hn; s.pn = this.pn; s.dn = this.dn;
    s.act = this.act; s.dis = this.dis; s.combo = this.combo; s.chain = this.chain; s.kw = this.kw; s.streak = this.streak; s.hits = this.hits;
    s.lvl = this.lvl; s.prog = this.prog; s.red = this.red; s.vuln = this.vuln; s.turn = this.turn; s.playNo = this.playNo;
    const b = this.buffs; const nb = new Array(b.length);
    for (let i = 0; i < b.length; i++) { const x = b[i]; nb[i] = { def: x.def, vals: x.vals, u: x.u, fp: x.fp, up: x.up }; }
    s.buffs = nb;
    s.redThisTurn = this.redThisTurn; s.maxLvl = this.maxLvl; s.redReached = this.redReached; s.redPlays = this.redPlays; s.redWasted = this.redWasted;
    return s;
  }
  key(readsHits) {
    let k = String.fromCharCode.apply(null, this.h) + String.fromCharCode.apply(null, this.d);
    k += this.act + ',' + this.combo + ',' + this.chain + ',' + this.kw + ',' + this.streak + ',' + this.lvl + ',' + this.prog + ',' + this.red + ',' + this.vuln;
    if (readsHits) k += ',' + this.hits;
    for (const b of this.buffs) k += '|' + b.def.id + ':' + b.u;
    return k;
  }
}

// ---------- Readers ----------
function gameRead(S, name, card, deck) {
  switch (name) {
    case 'combo': return S.combo;
    case 'chain': return S.chain;
    case 'streak': return S.streak;
    case 'hits': return S.hits;
    case 'turn': return S.turn;
    case 'actions': return S.act;
    case 'hand': return S.hn;
    case 'deck': return deck.total;
    case 'copies': return card ? card.copies : 0;
  }
  throw new Error('formula reads ' + name);
}
function makeReader(S, values, card, deck) {
  return (name) => (values && Object.prototype.hasOwnProperty.call(values, name) ? values[name] : gameRead(S, name, card, deck));
}

// ---------- Buffs ----------
function cardMatches(tag, card) {
  if (tag === null) return true;
  if (tag === 'elf') return card.elfAttack; // draft: "Buffs with appliesTo elf apply to elf attack cards"
  return card.tags.has(tag);
}
function hitMatches(tag, card, kw) {
  if (tag === null) return true;
  if (kw && (tag === kw.id || tag === kw.category)) return true;
  if (tag === 'elf') return !!card && card.elfAttack;
  return !!card && card.ownTags.includes(tag);
}
// Per-card buffs (hits, replays, cost). spend: this is the play (spend uses).
function cardBonus(S, change, card, spend, deck) {
  let sum = 0, spent = false;
  for (const b of S.buffs) {
    if (b.def.changes !== change) continue;
    if (!cardMatches(b.def.appliesTo, card)) continue;
    if (spend && S.playNo < b.fp) continue;
    sum += b.def.amount(makeReader(S, b.vals, null, deck));
    if (!spend) continue;
    if (b.def.lasts === 'nextCard') b.up = S.playNo;
    if (b.u > 0 && --b.u === 0) spent = true;
  }
  if (spent) S.buffs = S.buffs.filter((b) => b.u !== 0);
  return Math.floor(sum + 1e-9);
}
function hitBonus(S, change, card, kw, deck) {
  let sum = 0, spent = false;
  for (const b of S.buffs) {
    if (b.def.changes !== change) continue;
    if (!hitMatches(b.def.appliesTo, card, kw)) continue;
    if (b.def.lasts === 'nextCard') { if (!card || S.playNo < b.fp) continue; b.up = S.playNo; }
    sum += b.def.amount(makeReader(S, b.vals, null, deck));
    if (b.u > 0 && --b.u === 0) spent = true;
  }
  if (spent) S.buffs = S.buffs.filter((b) => b.u !== 0);
  return sum;
}
function costOf(S, card, deck) {
  return Math.max(0, card.cost + cardBonus(S, 'cost', card, false, deck));
}

// ---------- Fervor ----------
function onRed(S, deck) {
  S.redThisTurn = 1; S.redReached++;
  if (S.red) return;
  S.red = 1;
  for (const t of deck.redCards) {
    if (S.h[t] > 0) continue;
    if (S.p[t] > 0) { S.p[t]--; S.pn--; S.h[t]++; S.hn++; }
    else if (S.d[t] > 0) { S.d[t]--; S.dn--; S.h[t]++; S.hn++; }
  }
}
function addFervor(S, pts, ctx, rules, deck) {
  if (S.lvl >= 3) return;
  const need = rules.fervor.need;
  S.prog += pts;
  while (S.lvl < 3 && S.prog >= need[S.lvl]) {
    S.prog -= need[S.lvl]; S.lvl++; ctx.leveled = true;
    if (S.lvl > S.maxLvl) S.maxLvl = S.lvl;
    if (S.lvl === 3) { S.prog = 0; onRed(S, deck); }
  }
}

// ---------- Playing a card ----------
// Returns { e: expected damage, r: sampled damage (when rng given), draws: [-1 random | type index] }
function hit(S, ctx, step, frac, rules, deck) {
  const card = ctx.card;
  let raw = step.damage(ctx.R) * frac + hitBonus(S, 'damage', card, step.kw, deck);
  let m = 1, p = step.alwaysCrit && frac === 1 ? 1 : 0;
  const fv = rules.fervor;
  if (fv && ctx.elf) {
    if (ctx.lvl >= 1) m *= 1 + fv.white;
    if (ctx.lvl >= 2 && p < 1) p = fv.yellowCrit;
  }
  const v = fv ? 1 + S.vuln : 1;
  const nc = Math.max(0, Math.floor(raw * m * v + 1e-9));
  const cr = fv ? Math.max(0, Math.floor(raw * m * fv.critMult * v + 1e-9)) : nc;
  ctx.buf.push(nc, cr, p);
  S.hits++;
  const kw = step.kw;
  if (kw && kw.comboGain) {
    let gain;
    if (rules.mode === 'live') {
      if (S.kw < 0 || S.kw === kw.idx) { S.streak++; gain = Math.floor(kw.comboGain(ctx.R0) + 1e-9) + Math.floor(hitBonus(S, 'comboGain', card, kw, deck) + 1e-9); }
      else { S.streak = 0; gain = Math.floor(rules.switchGain(ctx.R0) + 1e-9); }
      S.kw = kw.idx;
    } else {
      gain = Math.floor(kw.comboGain(ctx.R0) + 1e-9) + Math.floor(hitBonus(S, 'comboGain', card, kw, deck) + 1e-9);
    }
    S.combo = Math.max(0, S.combo + gain);
  }
  if (fv && kw && kw.fervor > 0 && card.owner === 'elf') addFervor(S, kw.fervor, ctx, rules, deck);
}

function run(S, ctx, steps, extra, rules, deck) {
  for (const st of steps) {
    switch (st.op) {
      case 'attack': {
        const n = Math.max(0, Math.floor(st.hits(ctx.R) + 1e-9) + (st.noExtraHits ? 0 : extra)); // noExtraHits: test-only field
        for (let i = 0; i < n; i++) hit(S, ctx, st, 1, rules, deck);
        break;
      }
      case 'gainCombo': { const a = Math.floor(st.amount(ctx.R) + 1e-9); if (a) S.combo = Math.max(0, S.combo + a); break; }
      case 'setCombo': { const v = Math.floor(st.value(ctx.R) + 1e-9); if (v === 0) { S.combo = 0; S.kw = -1; S.streak = 0; } else S.combo = Math.max(0, v); break; }
      case 'draw':
        if (st.card) { if (st.cardIdx >= 0) ctx.draws.push(st.cardIdx); }
        else { const n = Math.floor(st.count(ctx.R) + 1e-9); for (let i = 0; i < n; i++) ctx.draws.push(-1); }
        break;
      case 'gainActions': S.act += Math.floor(st.amount(ctx.R) + 1e-9); break;
      case 'buff':
        if (st.changes === 'vulnerable') { S.vuln += st.amount(ctx.R); break; } // this turn
        S.buffs.push({ def: st, vals: ctx.card.values, u: st.uses > 0 ? st.uses : -1, fp: S.playNo + 1, up: 0 });
        break;
      case 'repeat': { const n = Math.floor(st.times(ctx.R) + 1e-9); for (let i = 0; i < n; i++) run(S, ctx, st.steps, extra, rules, deck); break; }
      case 'if': run(S, ctx, st.cond(ctx.R) ? st.then : st.else, extra, rules, deck); break;
      case 'onLevelUp': if (ctx.leveled) run(S, ctx, st.steps, extra, rules, deck); break;
      case 'levelUp':
        if (rules.fervor && S.lvl < 3) { S.lvl++; S.prog = 0; if (S.lvl > S.maxLvl) S.maxLvl = S.lvl; if (S.lvl === 3) onRed(S, deck); }
        break;
    }
  }
}

function play(S, t, rules, deck, rng) {
  const card = deck.cards[t];
  S.act -= costOf(S, card, deck);
  S.h[t]--; S.hn--; S.d[t]++; S.dn++;
  S.playNo++;
  cardBonus(S, 'cost', card, true, deck);
  const fv = rules.fervor;
  const elf = !!fv && card.elfAttack;
  const lvl = S.lvl;
  if (elf && lvl === 3) S.redPlays++;
  const extra = cardBonus(S, 'hits', card, true, deck);
  let replays = cardBonus(S, 'replays', card, true, deck) + (elf && lvl === 3 ? card.replaysAtRed : 0);
  replays = Math.min(rules.maxReplays, replays);
  const ctx = { card, elf, lvl, leveled: false, buf: [], draws: [], R: makeReader(S, card.values, card, deck), R0: makeReader(S, null, card, deck) };
  for (let i = 0; i <= replays; i++) {
    ctx.leveled = false;
    const start = ctx.buf.length;
    if (elf && lvl === 3 && card.firstAttack) for (let b = 0; b < fv.redBonusHits; b++) hit(S, ctx, card.firstAttack, fv.redBonusFrac, rules, deck);
    run(S, ctx, card.effects, extra, rules, deck);
    if (elf && lvl === 3 && fv.redLastCrit && ctx.buf.length > start) ctx.buf[ctx.buf.length - 1] = 1;
  }
  if (rules.mode !== 'live') {
    if (card.lightning) S.chain++;
    else if (card.isAttack) S.chain = 0;
  }
  if (elf && lvl === 3 && fv.variant === 'B' && S.lvl === 3) { S.lvl = 2; S.prog = 0; }
  if (S.buffs.length) { const pn = S.playNo; S.buffs = S.buffs.filter((b) => !(b.def.lasts === 'nextCard' && b.up === pn)); }
  let e = 0, r = 0, nh = 0;
  const buf = ctx.buf;
  for (let i = 0; i < buf.length; i += 3) {
    const nc = buf[i], cr = buf[i + 1], p = buf[i + 2];
    e += nc + p * (cr - nc); nh++;
    if (rng) r += p > 0 && rng() < p ? cr : nc;
  }
  return { e, r, draws: ctx.draws, nh, lvl };
}

// ---------- Draws, turns, waves ----------
function moveDraw(S, t) { S.p[t]--; S.pn--; S.h[t]++; S.hn++; }
function reshuffle(S) { for (let i = 0; i < S.p.length; i++) { S.p[i] += S.d[i]; S.d[i] = 0; } S.pn += S.dn; S.dn = 0; }
function drawRandom(S, rng, handSize) {
  if (S.hn >= handSize) return -2;
  if (S.pn === 0) { if (S.dn === 0) return -2; reshuffle(S); }
  let x = Math.floor(rng() * S.pn);
  for (let t = 0; t < S.p.length; t++) { x -= S.p[t]; if (x < 0) { moveDraw(S, t); return t; } }
  throw new Error('draw');
}
function drawSpecific(S, t, handSize) {
  if (S.hn >= handSize) return;
  if (S.p[t] > 0) moveDraw(S, t);
}

function newWave(deck, rules) {
  const S = new State(deck.T);
  for (let t = 0; t < deck.T; t++) S.p[t] = deck.counts[t];
  S.pn = deck.total;
  S.dis = rules.discardsPerWave;
  S.turn = 0;
  return S;
}
function startTurn(S, rules, rng) {
  S.turn++;
  S.act = rules.actionsPerTurn; S.hits = 0; S.combo = 0; S.kw = -1; S.streak = 0; S.chain = 0;
  S.redThisTurn = S.lvl === 3 ? 1 : 0; S.maxLvl = S.lvl; S.redReached = 0; S.redPlays = 0; S.redWasted = 0;
  for (let i = 0; i < rules.handSize; i++) drawRandom(S, rng, rules.handSize);
}
function endTurn(S, rules) {
  for (let t = 0; t < S.h.length; t++) { S.d[t] += S.h[t]; S.h[t] = 0; }
  S.dn += S.hn; S.hn = 0;
  S.buffs = S.buffs.filter((b) => b.def.lasts !== 'thisTurn' && b.def.lasts !== 'nextTurn');
  S.vuln = 0;
  if (rules.fervor) {
    if (S.lvl === 3) S.redWasted++;
    const g = gaugeAfterTurnEnd(S.lvl, S.prog, rules); S.lvl = g[0]; S.prog = g[1];
  }
}
// The gauge after turn end: red drops to fervor.redDropsTo (default yellow) with 0 progress; the other
// levels keep their progress when fervor.progressCarries (v2), else progress clears (v1).
function gaugeAfterTurnEnd(lvl, prog, rules) {
  const fv = rules.fervor;
  if (lvl === 3) return [fv.redDropsTo ?? 2, 0];
  if (fv.progressCarries) return [lvl, prog];
  return [Math.max(0, lvl - (fv.decay || 0)), 0];
}
// Red drops to fervor.redDropsTo (default yellow); fervor.decay (default 0) lowers the other levels.
function levelAfterTurnEnd(lvl, rules) {
  const fv = rules.fervor;
  if (lvl === 3) return fv.redDropsTo ?? 2;
  return Math.max(0, lvl - (fv.decay || 0));
}

// Deterministic RNG (mulberry32).
function mkRng(seed) {
  let a = seed >>> 0;
  return function () {
    a = (a + 0x6D2B79F5) >>> 0;
    let t = a;
    t = Math.imul(t ^ (t >>> 15), t | 1);
    t ^= t + Math.imul(t ^ (t >>> 7), t | 61);
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

module.exports = {
  ROOT, readJson, compile, loadRules, loadCardDefs, liveDecks, patchDefs, buildDeck, State,
  play, costOf, levelAfterTurnEnd, gaugeAfterTurnEnd, VERSIONS, drawRandom, drawSpecific, moveDraw, reshuffle, newWave, startTurn, endTurn, mkRng, DEFAULT_FERVOR,
};
