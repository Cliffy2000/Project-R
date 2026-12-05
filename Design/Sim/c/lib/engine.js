'use strict';
// One wave of combat, following Assets/Scripts/Combat/Combat.cs for draw / discard / buff timing,
// plus the draft rules of Design/Draft/keywords.json (fervor, chain, crits, red bonus hits) when
// set.rules.fervor is on. ev mode replaces crit rolls by their expected value (exact, rounding
// included); planning mode also skips random draws (a planner can't see the cards it would draw).

function mulberry32(seed) {
  let a = seed >>> 0;
  return function rng() {
    a = (a + 0x6D2B79F5) | 0;
    let t = Math.imul(a ^ (a >>> 15), 1 | a);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

class Engine {
  // opts: { seed, ev, boss, hp, redRule, track, turns }
  constructor(set, deckIds, opts = {}) {
    this.set = set;
    this.R = set.rules;
    this.S = set.settings;
    let uid = 0;
    this.deck = deckIds.map((id) => {
      const def = set.cards[id];
      if (!def) throw new Error(`no card ${id}`);
      return { uid: ++uid, def };
    });
    this.copies = {};
    for (const c of this.deck) this.copies[c.def.id] = (this.copies[c.def.id] || 0) + 1;
    this.ev = !!opts.ev;
    this.planning = false;
    this.plannedDraws = 0;
    this.rng = mulberry32(opts.seed || 12345);
    this.boss = !!opts.boss;
    this.turnsInWave = opts.turns || (this.boss ? this.S.turnsPerBossWave : this.S.turnsPerWave);
    this.hp = opts.hp === undefined ? Infinity : opts.hp;
    this.redRule = opts.redRule || this.R.redRule || 'default';
    this.track = opts.track ? { turnDmg: [], levelAtStart: [], redTurn: [], firstRed: 0, firstYellow: 0, redReaches: 0, redWasted: 0, cards: {}, maxCard: { id: null, dmg: 0 }, playLevels: [0, 0, 0, 0], discards: 0, killTurn: 0, cardsPlayed: [], comboAtPlay: {} } : null;
    this.handEpoch = 0;
    this.state = 'idle';
  }

  copiesOf(card) { return card ? (this.copies[card.def.id] || 0) : 0; }

  shuffle(a) {
    for (let i = a.length - 1; i > 0; i--) {
      const j = Math.floor(this.rng() * (i + 1));
      const t = a[i]; a[i] = a[j]; a[j] = t;
    }
    return a;
  }

  // ---------- wave / turn ----------

  startWave() {
    this.state = 'fight';
    this.turn = 1;
    this.score = 0;
    this.buffs = [];
    this.discardsLeft = this.S.discardsPerWave;
    this.drawPile = this.shuffle(this.deck.slice());
    this.hand = [];
    this.discard = [];
    this.playNo = 0;
    this.clearCombo();
    this.level = 0; this.prog = 0; this.redReached = false;
    this.startTurn();
  }

  startTurn() {
    this.actions = this.S.actionsPerTurn;
    this.hitsThisTurn = 0;
    this.clearCombo();
    this.chain = 0;
    this.redThisTurn = false;
    this.turnStartScore = this.score;
    if (this.track) this.track.levelAtStart.push(this.level);
    this.draw(this.S.handSize);
  }

  // Ends the turn (recording it). Out of turns: the wave is over (lost if the enemy lives).
  endTurn() {
    if (this.state !== 'fight') return;
    if (this.track) {
      this.track.turnDmg.push(this.score - this.turnStartScore);
      this.track.redTurn.push(this.redThisTurn ? 1 : 0);
    }
    if (this.track && this.R.fervor && this.level === 3) this.track.redWasted++;
    if (this.turn >= this.turnsInWave) { this.state = 'lost'; return; }
    for (const c of this.hand) this.discard.push(c);
    this.hand = [];
    this.buffs = this.buffs.filter((b) => !(b.lasts === 'thisTurn' || (b.lasts === 'nextTurn' && b.turn <= this.turn)));
    if (this.R.fervor) {
      if (!this.R.keepProgress || this.level === 3) this.prog = 0;
      if (this.level === 3) this.level = this.R.redDropTo;
      else if (this.R.turnEndDrop) this.level = Math.max(0, this.level - this.R.turnEndDrop);
    }
    this.turn++;
    this.startTurn();
  }

  clearCombo() { this.combo = 0; this.comboKw = null; this.streak = 0; }

  // ---------- what things cost ----------

  cost(card) { return Math.max(0, card.def.cost + this.cardBonus('cost', card, 0, false)); }

  active(b) { return b.lasts !== 'nextTurn' || b.turn === this.turn; }

  cardBonus(change, card, play, spend) {
    let sum = 0;
    let spent = false;
    for (const b of this.buffs) {
      if (b.changes !== change || !this.active(b)) continue;
      if (b.appliesTo && !card.def.tagSet.has(b.appliesTo)) continue;
      if (play > 0 && play < b.firstPlay) continue;
      sum += b.amount(this, null);
      if (!spend) continue;
      if (b.lasts === 'nextCard') b.usedOnPlay = play;
      if (b.uses > 0 && --b.uses === 0) spent = true;
    }
    if (spent) this.buffs = this.buffs.filter((b) => b.uses !== 0);
    return Math.floor(sum + 1e-9);
  }

  hitMatches(tag, card, kw) {
    if (!tag) return true;
    if (kw && (tag === kw || tag === this.R.keywords[kw].category)) return true;
    return !!card && card.def.ownTags.has(tag);
  }

  hitBonus(change, card, kw, peek) {
    let sum = 0;
    let spent = false;
    for (const b of this.buffs) {
      if (b.changes !== change || !this.active(b) || !this.hitMatches(b.appliesTo, card, kw)) continue;
      if (b.lasts === 'nextCard') {
        if (!card || this.playNo < b.firstPlay) continue;
        if (!peek) b.usedOnPlay = this.playNo;
      }
      sum += b.amount(this, null);
      if (!peek && b.uses > 0 && --b.uses === 0) spent = true;
    }
    if (spent) this.buffs = this.buffs.filter((b) => b.uses !== 0);
    return sum;
  }

  vulnerable() {
    let v = 0;
    for (const b of this.buffs) if (b.changes === 'vulnerable' && this.active(b)) v += b.amount(this, null);
    return v;
  }

  // ---------- actions ----------

  discardCards(cards) {
    if (this.onDiscard) this.onDiscard(cards);
    let n = 0;
    for (const card of cards) {
      if (this.discardsLeft <= 0) break;
      const i = this.hand.indexOf(card);
      if (i < 0) continue;
      this.hand.splice(i, 1);
      this.discard.push(card);
      this.discardsLeft--;
      n++;
      if (this.track) this.track.discards++;
    }
    this.draw(n);
  }

  play(card) {
    const def = card.def;
    const R = this.R;
    const i = this.hand.indexOf(card);
    if (i < 0) throw new Error(`${def.id} not in hand`);
    const cost = this.cost(card);
    if (cost > this.actions) throw new Error(`${def.id} unaffordable`);
    if (this.onPlay) this._before = `lvl ${this.level}+${this.prog} combo ${this.combo} chain ${this.chain} act ${this.actions}`;
    this.actions -= cost;
    this._playing = card;
    this.hand.splice(i, 1);
    this.discard.push(card);
    const play = ++this.playNo;
    this.cardBonus('cost', card, play, true);
    const extraHits = this.cardBonus('hits', card, play, true);
    let replays = this.cardBonus('replays', card, play, true);
    // fervor bonuses: elf attack cards; mageLevels > 0 (a variant) also gives mage attacks the
    // bonuses of levels up to it (2: white and yellow, never red's bonus hits)
    const elfBonus = R.fervor && def.isElfAttack;
    const bonus = elfBonus || (R.fervor && R.mageLevels > 0 && def.isAttack);
    const lvl = elfBonus ? this.level : bonus ? Math.min(this.level, R.mageLevels) : 0;
    if (bonus && lvl === 3 && def.replaysAtRed) replays += def.replaysAtRed;
    replays = Math.min(this.S.maxReplays, replays);
    const comboBefore = this.combo;
    const gaugeAtPlay = this.level;
    const ctx = { card, chain: this.chain, lvl, bonus, extraHits, recs: [], leveled: false, redPending: false, fervorPts: 0 };
    let dealt = 0;
    for (let r = 0; r <= replays; r++) {
      ctx.recs = [];
      ctx.leveled = false;
      ctx.redPending = bonus && lvl === 3 && R.redBonusHits > 0;
      this.run(def.effects, ctx);
      if (bonus && lvl === 3 && R.redLastCrit && ctx.recs.length) ctx.recs[ctx.recs.length - 1].force = true;
      dealt += this.resolve(ctx.recs);
    }
    this.score += dealt;
    this.buffs = this.buffs.filter((b) => !(b.lasts === 'nextCard' && b.usedOnPlay === play));
    if (def.isLightning) this.chain++;
    else if (def.isAttack) this.chain = 0;
    if (elfBonus && lvl === 3 && this.redRule === 'B') { this.level = R.redSpendTo === undefined ? 2 : R.redSpendTo; this.prog = 0; }
    this._playing = null;
    if (this.track) {
      const t = this.track;
      const cs = t.cards[def.id] || (t.cards[def.id] = { plays: 0, dmg: 0, max: 0, actions: 0, atRed: 0, lvDmg: [0, 0, 0, 0], lvN: [0, 0, 0, 0], lvAct: [0, 0, 0, 0] });
      cs.plays++; cs.dmg += dealt; cs.actions += cost; if (dealt > cs.max) cs.max = dealt;
      if (R.fervor) { cs.lvDmg[gaugeAtPlay] += dealt; cs.lvN[gaugeAtPlay]++; cs.lvAct[gaugeAtPlay] += cost; }
      if (lvl === 3) cs.atRed++;
      if (dealt > t.maxCard.dmg) t.maxCard = { id: def.id, dmg: dealt, turn: this.turn };
      if (elfBonus) t.playLevels[lvl]++;
      t.cardsPlayed.push(def.id);
      if (def.readsCombo) { const a = t.comboAtPlay[def.id] || (t.comboAtPlay[def.id] = [0, 0]); a[0] += comboBefore; a[1]++; }
    }
    if (this.onPlay) this.onPlay(card, dealt);
    if (this.score >= this.hp) {
      this.state = 'won';
      if (this.track) { this.track.killTurn = this.turn; this.track.turnDmg.push(this.score - this.turnStartScore); this.track.redTurn.push(this.redThisTurn ? 1 : 0); }
    }
    return dealt;
  }

  run(steps, ctx) {
    for (const st of steps) {
      switch (st.op) {
        case 'attack': {
          if (ctx.redPending) { ctx.redPending = false; this.redBonus(st, ctx); }
          const n = Math.floor(st.hits(this, ctx) + 1e-9) + ctx.extraHits;
          for (let k = 0; k < n; k++) this.hit(st, ctx);
          break;
        }
        case 'gainCombo': {
          const a = Math.floor(st.amount(this, ctx) + 1e-9);
          if (a !== 0) this.combo = Math.max(0, this.combo + a);
          break;
        }
        case 'setCombo': {
          const v = Math.floor(st.value(this, ctx) + 1e-9);
          if (v === 0) this.clearCombo(); else this.combo = Math.max(0, v);
          break;
        }
        case 'draw':
          if (st.card) this.drawCard(st.card); else this.draw(Math.floor(st.count(this, ctx) + 1e-9));
          break;
        case 'gainActions':
          this.actions += Math.floor(st.amount(this, ctx) + 1e-9);
          if (this.track) this.track.refunds = (this.track.refunds || 0) + 1;
          break;
        case 'buff': {
          const b = st.buff;
          this.buffs.push({
            changes: b.changes, amount: b.amount, appliesTo: b.appliesTo, lasts: b.lasts,
            uses: b.uses > 0 ? b.uses : -1, firstPlay: this.playNo + 1,
            turn: b.lasts === 'nextTurn' ? this.turn + 1 : this.turn, usedOnPlay: 0,
          });
          break;
        }
        case 'repeat': {
          const t = Math.floor(st.times(this, ctx) + 1e-9);
          for (let k = 0; k < t; k++) this.run(st.steps, ctx);
          break;
        }
        case 'if':
          this.run(st.cond(this, ctx) !== 0 ? st.then : st.else, ctx);
          break;
        case 'onLevelUp':
          if (ctx.leveled) this.run(st.steps, ctx);
          break;
        case 'levelUp':
          if (this.R.fervor && this.level < 3) {
            this.level++; this.prog = 0;
            if (this.level === 2 && this.track && !this.track.firstYellow) this.track.firstYellow = this.turn;
            if (this.level === 3) this.onRed();
          }
          break;
        default: throw new Error(st.op);
      }
    }
  }

  redBonus(st, ctx) {
    const first = st.damage(this, ctx) + this.hitBonus('damage', ctx.card, st.keyword, true);
    for (let k = 0; k < this.R.redBonusHits; k++) this.hit(st, ctx, this.R.redBonusFrac * first);
  }

  hit(st, ctx, rawOverride) {
    const R = this.R;
    const kwId = st.keyword;
    const kw = kwId ? R.keywords[kwId] : null;
    let raw = rawOverride !== undefined ? rawOverride : st.damage(this, ctx) + this.hitBonus('damage', ctx.card, kwId, false);
    if (raw < 0) raw = 0;
    let pre = raw;
    let p = 0;
    if (ctx.bonus) {
      if (ctx.lvl >= 1) pre *= R.whiteMult;
      if (ctx.lvl >= 2) p = R.critChance;
    }
    ctx.recs.push({ pre, p, force: st.alwaysCrit, vuln: 1 + this.vulnerable() });
    this.hitsThisTurn++;
    if (kw && kw.comboGain) {
      let gain;
      if (R.comboMode === 'streak') {
        if (this.comboKw === null || this.comboKw === kw.id) {
          this.streak++;
          gain = Math.floor(kw.comboGain(this, ctx) + 1e-9) + Math.floor(this.hitBonus('comboGain', ctx.card, kwId, false) + 1e-9);
        } else {
          this.streak = 0;
          gain = R.switchGain;
        }
        this.comboKw = kw.id;
      } else {
        gain = Math.floor(kw.comboGain(this, ctx) + 1e-9) + Math.floor(this.hitBonus('comboGain', ctx.card, kwId, false) + 1e-9);
      }
      this.combo = Math.max(0, this.combo + gain);
    }
    if (R.fervor && kw && kw.fervor > 0) {
      ctx.fervorPts += kw.fervor;
      if (this.level < 3) {
        this.prog += kw.fervor;
        const need = R.pointsToNext;
        while (this.level < 3 && this.prog >= need[this.level]) {
          this.prog -= need[this.level];
          this.level++;
          ctx.leveled = true;
          if (this.level === 2 && this.track && !this.track.firstYellow) this.track.firstYellow = this.turn;
          if (this.level === 3) { this.prog = 0; this.onRed(); }
        }
      }
    }
  }

  resolve(recs) {
    const cm = this.R.critMult || 1;
    let sum = 0;
    for (const r of recs) {
      const nc = Math.floor(r.pre * r.vuln + 1e-9);
      let d;
      if (r.force) d = Math.floor(r.pre * cm * r.vuln + 1e-9);
      else if (r.p > 0) {
        const cr = Math.floor(r.pre * cm * r.vuln + 1e-9);
        d = this.ev ? (1 - r.p) * nc + r.p * cr : (this.rng() < r.p ? cr : nc);
      } else d = nc;
      sum += d;
    }
    return sum;
  }

  onRed() {
    this.redThisTurn = true;
    if (this.track) this.track.redReaches++;
    if (this.track && !this.track.firstRed) this.track.firstRed = this.turn;
    if (this.redReached) return;
    this.redReached = true;
    for (const c of this.deck) {
      if (!c.def.toHandOnFirstRed || this.hand.includes(c)) continue;
      let k = this.drawPile.indexOf(c);
      if (k >= 0) this.drawPile.splice(k, 1);
      else {
        k = this.discard.indexOf(c);
        if (k < 0) continue;
        if (this.R.noSelfReturn && this._playing === c) continue;
        this.discard.splice(k, 1);
      }
      this.hand.push(c);
      this.handEpoch++;
      if (this.track) this.track.dragonReturned = (this.track.dragonReturned || 0) + 1;
    }
  }

  draw(n) {
    if (this.planning) { this.plannedDraws += n; return; }
    const lim = this.S.handSize;
    for (let k = 0; k < n && this.hand.length < lim; k++) {
      if (this.drawPile.length === 0) {
        if (this.discard.length === 0) return;
        this.drawPile = this.shuffle(this.discard.slice());
        this.discard = [];
      }
      this.hand.push(this.drawPile.pop());
      this.handEpoch++;
    }
  }

  drawCard(id) {
    if (this.hand.length >= this.S.handSize) return;
    for (let k = this.drawPile.length - 1; k >= 0; k--) {
      if (this.drawPile[k].def.id !== id) continue;
      this.hand.push(this.drawPile.splice(k, 1)[0]);
      this.handEpoch++;
      if (this.planning) this.plannedDraws++;
      return;
    }
  }

  // A copy for planning: expected-value damage, no random draws, nothing recorded.
  clonePlan() {
    const c = Object.create(Engine.prototype);
    Object.assign(c, this);
    c.hand = this.hand.slice();
    c.drawPile = this.drawPile.slice();
    c.discard = this.discard.slice();
    c.buffs = this.buffs.map((b) => Object.assign({}, b));
    c.ev = true;
    c.track = null;
    c.onPlay = null;
    c.onDiscard = null;
    if (!this.planning) { c.planning = true; c.plannedDraws = 0; }
    return c;
  }
}

module.exports = { Engine, mulberry32 };
