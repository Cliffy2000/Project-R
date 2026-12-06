// The new sound generator, built around what makes each sound physically: materials ring at
// their own resonances (modal synthesis), things sliding through or along each other make a
// grainy stream of tiny impacts (friction), feathers and cloth flutter (amplitude-chopped air),
// skins and membranes pop (an ultra-short burst whose brightness collapses), and shafts and
// tubes colour what passes along them (combs). Sounds are timelines of these events.
// Written as 16-bit mono 44.1 kHz WAVs on the game's loudness scale (the loudest 30 ms at
// -8 dB plus each sound's trim, peaks under -1 dB), from seeded randomness so every run writes
// the same files.
// Usage: node "Tools~/sfx-synth.mjs" --candidates   (takes to choose between, to Tools~/candidates,
// listed for Tools~/sfx-dashboard.html; outside Assets, so the game never sees them)

import { mkdirSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const SR = 44100;
const HERE = dirname(fileURLToPath(import.meta.url));
const TARGET_DB = -8;
const PEAK_DB = -1;

// ---------- Basics ----------

function rng(seed) {
  let a = seed >>> 0;
  return () => {
    a = (a + 0x6d2b79f5) >>> 0;
    let x = Math.imul(a ^ (a >>> 15), 1 | a);
    x = (x + Math.imul(x ^ (x >>> 7), 61 | x)) ^ x;
    return ((x ^ (x >>> 14)) >>> 0) / 4294967296;
  };
}
const seedOf = (name) => [...name].reduce((h, c) => Math.imul(h ^ c.charCodeAt(0), 16777619), 2166136261);
const N = (sec) => Math.max(1, Math.round(sec * SR));
const dB = (d) => Math.pow(10, d / 20);
const at = (v, t) => (typeof v === 'function' ? v(t) : v);
const expGlide = (a, b, dur) => (t) => a * Math.pow(b / a, Math.min(1, Math.max(0, t / dur)));
const buf = (sec) => new Float32Array(N(sec));

// Lay `src` into `dst` at `time` seconds with gain (dst grows if needed).
function place(dst, src, time = 0, gain = 1) {
  const off = N(time) - (time === 0 ? 1 : 0);
  const need = off + src.length;
  if (need > dst.length) { const d = new Float32Array(need); d.set(dst); dst = d; }
  for (let i = 0; i < src.length; i++) dst[off + i] += src[i] * gain;
  return dst;
}

// An envelope: rise over `a` (a raised cosine, so no click), then fall with time constant tau.
function shape(x, { a = 0.001, hold = 0, tau = 0.05 } = {}) {
  return x.map((v, i) => {
    const t = i / SR;
    const g = t < a ? 0.5 - 0.5 * Math.cos(Math.PI * t / a) : t < a + hold ? 1 : Math.exp(-(t - a - hold) / tau);
    return v * g;
  });
}

function noise(sec, rand) { return buf(sec).map(() => rand() * 2 - 1); }

// State-variable filter (lp, hp, bp), cutoff and resonance may move over time. Stable at any
// setting, so sweeps stay clean.
function svf(x, type, freq, q = 0.7) {
  const out = new Float32Array(x.length);
  let low = 0, band = 0;
  for (let i = 0; i < x.length; i++) {
    const f = Math.min(SR * 0.24, Math.max(20, at(freq, i / SR)));
    const k = 2 * Math.sin(Math.PI * f / SR), damp = 1 / Math.max(0.5, at(q, i / SR));
    for (let pass = 0; pass < 2; pass++) { // oversampled twice for stability up high
      low += k * band;
      const high = x[i] - low - damp * band;
      band += k * high;
      if (pass === 1) out[i] = type === 'lp' ? low : type === 'hp' ? high : band;
    }
  }
  return out;
}
const lp = (x, f, q) => svf(x, 'lp', f, q);
const hp = (x, f, q) => svf(x, 'hp', f, q);
const bp = (x, f, q) => svf(x, 'bp', f, q);

const soften = (x, amt) => x.map((v) => Math.tanh(v * amt) / Math.tanh(amt));

// ---------- Physical building blocks ----------

// A material ringing: each mode is a resonance {f, tau (seconds to fall to 1/e), g}. Struck by
// `excite`, it rings the way that material does (wood: a few low, quickly damped modes; leather
// and hide: duller and shorter; steel: many high modes ringing long).
function modes(excite, list, extraSec = 0.3) {
  const len = excite.length + N(extraSec);
  const out = new Float32Array(len);
  for (const { f, tau, g = 1 } of list) {
    const r = Math.exp(-1 / (tau * SR)), w = 2 * Math.PI * f / SR;
    const c1 = 2 * r * Math.cos(w), c2 = -r * r, norm = (1 - r) * 2;
    let y1 = 0, y2 = 0;
    for (let i = 0; i < len; i++) {
      const y = (i < excite.length ? excite[i] : 0) * norm + c1 * y1 + c2 * y2;
      y2 = y1; y1 = y;
      out[i] += y * g;
    }
  }
  return out;
}

// A sharp strike to excite modes or to stand alone: a near-impulse, lightly band-limited.
function strike(rand, { bright = 9000, sec = 0.004 } = {}) {
  return lp(shape(noise(sec, rand), { a: 0.0002, tau: sec / 4 }), bright, 0.6);
}

// A membrane or skin giving way: an ultra-short dense burst whose brightness collapses from
// `from` to `to` Hz within `dur`, with a sharp body. The "pok" of a point breaking through.
function pop(rand, { from = 9000, to = 1800, dur = 0.006, tau = 0.004 } = {}) {
  const s = dur + tau * 6;
  return shape(bp(noise(s, rand), expGlide(from, to, dur), 1.4), { a: 0.0003, tau });
}

// Friction: something sliding through or along a material. A stream of tiny impacts whose rate
// follows `density` (impacts per second, falling as the motion slows), each a click of random
// size, coloured by a resonant band (`color`, Hz) — grainy and alive, unlike plain noise.
function friction(sec, rand, { density = 2500, color = 2500, q = 2.5, grain = 0.6 } = {}) {
  const x = buf(sec);
  for (let i = 0; i < x.length; i++) {
    const p = at(density, i / SR) / SR;
    if (rand() < p) x[i] = (rand() < 0.5 ? -1 : 1) * (1 - grain + grain * rand());
  }
  return bp(x, color, q);
}

// Feathers or cloth rushing past: air chopped into flaps at `rate` Hz (falling as it slows),
// each flap a soft puff, coloured around `color` Hz. The "frrrp" of fletching.
function flutter(sec, rand, { rate = 60, color = 2200, q = 0.9, depth = 0.85 } = {}) {
  const air = bp(noise(sec, rand), color, q);
  let ph = 0;
  return air.map((v, i) => {
    ph += at(rate, i / SR) / SR;
    const flap = Math.pow(0.5 + 0.5 * Math.sin(2 * Math.PI * ph), 3);
    return v * (1 - depth + depth * flap);
  });
}

// A shaft or tube colouring what runs along it: a short comb (delay `sec`, feedback fb).
function comb(x, sec, fb = 0.5) {
  const d = N(sec), out = new Float32Array(x.length + d * 6);
  for (let i = 0; i < out.length; i++) out[i] = (i < x.length ? x[i] : 0) + (i >= d ? out[i - d] * fb : 0);
  return out;
}

// A small, close room (early reflections only), for weight without a wash.
function room(x, { mix = 0.15, rand } = {}) {
  let out = new Float32Array(x.length + N(0.08));
  out.set(x);
  for (let k = 0; k < 6; k++) out = place(out, lp(x, 3000 - k * 300), 0.007 + k * 0.009 + (rand ? rand() * 0.003 : 0), mix * Math.pow(0.7, k));
  return out;
}

// ---------- Finishing ----------

function loudest(x) {
  const w = N(0.03);
  let best = 0, sum = 0;
  for (let i = 0; i < x.length; i++) {
    sum += x[i] * x[i];
    if (i >= w) sum -= x[i - w] * x[i - w];
    best = Math.max(best, sum);
  }
  return Math.sqrt(best / Math.min(w, x.length));
}
const peak = (x) => x.reduce((m, v) => Math.max(m, Math.abs(v)), 0);

function finish(x, trim) {
  x = hp(x, 30, 0.6);
  let g = dB(TARGET_DB + trim) / (loudest(x) || 1);
  g = Math.min(g, dB(PEAK_DB) / (peak(x) || 1));
  x = x.map((v) => v * g);
  let end = x.length;
  while (end > 1 && Math.abs(x[end - 1]) < dB(-62)) end--;
  x = x.slice(0, Math.min(x.length, end + N(0.01)));
  const fin = N(0.0008), fout = Math.min(N(0.012), x.length >> 2);
  for (let i = 0; i < fin; i++) x[i] *= i / fin;
  for (let i = 0; i < fout; i++) x[x.length - 1 - i] *= i / fout;
  return x;
}

function wav(x) {
  const data = Buffer.alloc(x.length * 2);
  x.forEach((v, i) => data.writeInt16LE(Math.round(Math.max(-1, Math.min(1, v)) * 32767), i * 2));
  const h = Buffer.alloc(44);
  h.write('RIFF', 0); h.writeUInt32LE(36 + data.length, 4); h.write('WAVE', 8);
  h.write('fmt ', 12); h.writeUInt32LE(16, 16); h.writeUInt16LE(1, 20); h.writeUInt16LE(1, 22);
  h.writeUInt32LE(SR, 24); h.writeUInt32LE(SR * 2, 28); h.writeUInt16LE(2, 32); h.writeUInt16LE(16, 34);
  h.write('data', 36); h.writeUInt32LE(data.length, 40);
  return Buffer.concat([h, data]);
}

// ---------- Materials ----------

const WOOD = [{ f: 310, tau: 0.035, g: 1 }, { f: 720, tau: 0.022, g: 0.6 }, { f: 1290, tau: 0.014, g: 0.4 }, { f: 2100, tau: 0.008, g: 0.25 }];
const HIDE = [{ f: 240, tau: 0.02, g: 1 }, { f: 560, tau: 0.014, g: 0.5 }, { f: 1100, tau: 0.008, g: 0.25 }];
const SHAFT = [{ f: 1850, tau: 0.04, g: 0.6 }, { f: 3900, tau: 0.025, g: 0.35 }];

// ---------- Candidates ----------
// Piercing Arrow: the point of the sound is the passage through, not the impact. Each take is
// a timeline: the point breaking in, the shaft sliding through, the fletching passing, the exit.

const CANDIDATES = {
  pierce_1: { of: 'arrow_pierce', trim: -3, what: 'Through hide: the point pops in, the shaft hisses through the hide (slowing), the fletching flutters past, a small pop out the back.', make(rand) {
    let x = buf(0.2);
    const pk = pop(rand, { from: 9000, to: 2200, dur: 0.005, tau: 0.004 });
    x = place(x, pk, 0, 1);
    x = place(x, modes(strike(rand, { bright: 5000 }), HIDE, 0.08), 0, 0.5);
    x = place(x, shape(friction(0.1, rand, { density: expGlide(5000, 900, 0.1), color: expGlide(3200, 1900, 0.1), q: 2 }), { a: 0.003, tau: 0.05 }), 0.004, 0.8);
    x = place(x, shape(flutter(0.06, rand, { rate: expGlide(70, 40, 0.06), color: 2400 }), { a: 0.01, tau: 0.025 }), 0.07, 0.4);
    x = place(x, pop(rand, { from: 6000, to: 1500, dur: 0.004, tau: 0.003 }), 0.105, 0.45);
    return soften(x, 1.4);
  } },
  pierce_2: { of: 'arrow_pierce', trim: -3, what: 'Through a board: a dry knock as the point bites, a squealing scrape of the shaft through wood, a splintering crack out the back.', make(rand) {
    let x = buf(0.22);
    x = place(x, modes(strike(rand, { bright: 7000 }), WOOD, 0.1), 0, 0.9);
    x = place(x, shape(friction(0.11, rand, { density: expGlide(7000, 1500, 0.11), color: expGlide(2600, 1500, 0.11), q: 6, grain: 0.3 }), { a: 0.004, tau: 0.06 }), 0.006, 0.7);
    x = place(x, shape(hp(noise(0.03, rand), 2500), { a: 0.0003, tau: 0.006 }), 0.11, 0.6);
    x = place(x, modes(strike(rand, { bright: 6000 }), WOOD.map((m) => ({ ...m, f: m.f * 1.3, tau: m.tau * 0.6 })), 0.06), 0.11, 0.4);
    return soften(x, 1.6);
  } },
  pierce_3: { of: 'arrow_pierce', trim: -3, what: 'Clean skewer: hardly any impact; a fast, thin "sssk" of the shaft running straight through, ringing faintly along the shaft.', make(rand) {
    let x = buf(0.16);
    x = place(x, pop(rand, { from: 10000, to: 3500, dur: 0.003, tau: 0.002 }), 0, 0.6);
    const run = shape(friction(0.09, rand, { density: expGlide(9000, 3000, 0.09), color: expGlide(5200, 3000, 0.09), q: 1.6, grain: 0.5 }), { a: 0.002, hold: 0.03, tau: 0.025 });
    x = place(x, run, 0.002, 1);
    x = place(x, modes(run.map((v) => v * 0.3), SHAFT, 0.05), 0.002, 0.5);
    return soften(x, 1.3);
  } },
  pierce_4: { of: 'arrow_pierce', trim: -3, what: 'Rip: the point punches in, then the shaft tears its way through (a dense, rising rip), and the fletching rushes after it.', make(rand) {
    let x = buf(0.2);
    x = place(x, pop(rand, { from: 8000, to: 1600, dur: 0.006, tau: 0.005 }), 0, 1);
    x = place(x, modes(strike(rand, { bright: 4000 }), HIDE, 0.06), 0, 0.4);
    const rip = shape(friction(0.09, rand, { density: (t) => 1500 + 9000 * Math.min(1, t / 0.05), color: expGlide(1500, 3800, 0.08), q: 1.8, grain: 0.8 }), { a: 0.015, hold: 0.03, tau: 0.02 });
    x = place(x, rip, 0.006, 0.9);
    x = place(x, shape(flutter(0.05, rand, { rate: 55, color: 2600 }), { a: 0.008, tau: 0.02 }), 0.08, 0.35);
    return soften(x, 1.8);
  } },
  pierce_5: { of: 'arrow_pierce', trim: -3, what: 'Thunk-through: a firm wooden thock in, a quick hiss of the shaft, a second, smaller thock out the far side.', make(rand) {
    let x = buf(0.2);
    x = place(x, modes(strike(rand, { bright: 6000 }), WOOD.map((m) => ({ ...m, tau: m.tau * 1.3 })), 0.12), 0, 1);
    x = place(x, pop(rand, { from: 7000, to: 2000, dur: 0.004, tau: 0.003 }), 0, 0.5);
    x = place(x, shape(friction(0.05, rand, { density: 6000, color: 3000, q: 2 }), { a: 0.003, tau: 0.02 }), 0.012, 0.6);
    x = place(x, modes(strike(rand, { bright: 5000 }), WOOD.map((m) => ({ ...m, f: m.f * 1.15 })), 0.08), 0.06, 0.45);
    return soften(x, 1.5);
  } },
};

// ---------- Write ----------

if (process.argv.includes('--candidates')) {
  const dir = join(HERE, 'candidates');
  mkdirSync(dir, { recursive: true });
  const list = [];
  for (const [name, c] of Object.entries(CANDIDATES)) {
    const x = finish(c.make(rng(seedOf(name))), c.trim);
    writeFileSync(join(dir, `${name}.wav`), wav(x));
    list.push({ name, of: c.of, what: c.what, file: `${name}.wav` });
    console.log(`${name.padEnd(12)} ${(x.length / SR * 1000).toFixed(0).padStart(5)} ms  peak ${(20 * Math.log10(peak(x))).toFixed(1).padStart(5)} dBFS`);
  }
  writeFileSync(join(dir, 'list.json'), JSON.stringify(list, null, 2) + '\n');
}
