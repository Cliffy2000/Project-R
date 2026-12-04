'use strict';
// Compiles the game's formula strings ("d + m * combo", "floor(combo / per)", "1 + 2 * chain")
// into JS functions (e, c) => number. e: the engine (game state), c: the play context
// ({card, chain}). A card's own values are folded in as constants (they win over game names,
// as in Combat.cs Reader.Read).

const FUNCS = new Set(['floor', 'ceil', 'round', 'abs', 'min', 'max', 'if']);
const STATE = {
  combo: 'e.combo', streak: 'e.streak', hits: 'e.hitsThisTurn', turn: 'e.turn',
  actions: 'e.actions', hand: 'e.hand.length', deck: 'e.deck.length',
  copies: 'e.copiesOf(c && c.card)', chain: '(c ? c.chain : e.chain)', damage: '0',
};

function tokenize(s) {
  const out = [];
  let i = 0;
  while (i < s.length) {
    const ch = s[i];
    if (/\s/.test(ch)) { i++; continue; }
    if (/[0-9.]/.test(ch)) {
      let j = i; while (j < s.length && /[0-9.]/.test(s[j])) j++;
      out.push({ t: 'num', v: s.slice(i, j) }); i = j; continue;
    }
    if (/[A-Za-z_]/.test(ch)) {
      let j = i; while (j < s.length && /[A-Za-z_0-9]/.test(s[j])) j++;
      out.push({ t: 'id', v: s.slice(i, j) }); i = j; continue;
    }
    const two = s.slice(i, i + 2);
    if (['==', '!=', '<=', '>=', '&&', '||'].includes(two)) { out.push({ t: 'op', v: two }); i += 2; continue; }
    if ('+-*/%()<>!,'.includes(ch)) { out.push({ t: 'op', v: ch }); i++; continue; }
    throw new Error(`formula "${s}": bad character ${ch}`);
  }
  return out;
}

function compile(src, values = {}, names = new Set()) {
  if (typeof src === 'number') { const v = src; return () => v; }
  if (src === undefined || src === null) return null;
  const toks = tokenize(String(src));
  let p = 0;
  const peek = () => toks[p];
  const eat = (v) => { const t = toks[p]; if (!t || (v && t.v !== v)) throw new Error(`formula "${src}": expected ${v}`); p++; return t; };
  const B = (x) => `((${x})?1:0)`;
  function primary() {
    const t = peek();
    if (!t) throw new Error(`formula "${src}": unexpected end`);
    if (t.t === 'num') { p++; return t.v; }
    if (t.v === '(') { p++; const x = expr(); eat(')'); return `(${x})`; }
    if (t.t === 'id') {
      p++;
      if (peek() && peek().v === '(' && FUNCS.has(t.v)) {
        p++; const args = [];
        if (peek().v !== ')') { args.push(expr()); while (peek().v === ',') { p++; args.push(expr()); } }
        eat(')');
        if (t.v === 'if') return `((${args[0]})!==0?(${args[1]}):(${args[2]}))`;
        return `Math.${t.v}(${args.join(',')})`;
      }
      names.add(t.v);
      if (Object.prototype.hasOwnProperty.call(values, t.v)) return `(${values[t.v]})`;
      if (STATE[t.v]) return `(${STATE[t.v]})`;
      throw new Error(`formula "${src}": reads "${t.v}", which nothing provides`);
    }
    throw new Error(`formula "${src}": unexpected ${t.v}`);
  }
  function unary() {
    const t = peek();
    if (t && t.v === '-') { p++; return `(-${unary()})`; }
    if (t && t.v === '!') { p++; return `((${unary()})===0?1:0)`; }
    return primary();
  }
  function mul() { let x = unary(); while (peek() && '*/%'.includes(peek().v) && peek().v.length === 1) { const o = eat().v; x = `(${x}${o}${unary()})`; } return x; }
  function add() { let x = mul(); while (peek() && (peek().v === '+' || peek().v === '-')) { const o = eat().v; x = `(${x}${o}${mul()})`; } return x; }
  function cmp() {
    let x = add();
    const t = peek();
    if (t && ['==', '!=', '<', '>', '<=', '>='].includes(t.v)) { p++; const y = add(); const o = t.v === '==' ? '===' : t.v === '!=' ? '!==' : t.v; x = B(`${x}${o}${y}`); }
    return x;
  }
  function and() { let x = cmp(); while (peek() && peek().v === '&&') { p++; const y = cmp(); x = B(`(${x})!==0&&(${y})!==0`); } return x; }
  function or() { let x = and(); while (peek() && peek().v === '||') { p++; const y = and(); x = B(`(${x})!==0||(${y})!==0`); } return x; }
  function expr() { return or(); }
  const body = expr();
  if (p !== toks.length) throw new Error(`formula "${src}": trailing tokens`);
  // eslint-disable-next-line no-new-func
  const f = new Function('e', 'c', `return ${body};`);
  f.src = String(src);
  return f;
}

module.exports = { compile };
