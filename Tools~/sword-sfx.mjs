// The sword sounds, synthesized offline in plain JS and written as 16-bit mono 44.1 kHz WAVs
// to Assets/Audio (each sound's variants added to Assets/Data/audio.json). The building blocks
// are the web project's tools/sfx.mjs (which made the other sounds), copied so both sets sit on
// the same loudness scale; a seeded random source, so every run writes identical files.
// Usage: node "Tools~/sword-sfx.mjs"  (Tools~ is skipped by Unity)

import { mkdirSync, writeFileSync, readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const SR = 44100;
const OUT = join(dirname(fileURLToPath(import.meta.url)), '..', 'Assets', 'Audio');
const TARGET_DB = -8;  // loudest 30 ms window of every sound lands here, before its trim
const PEAK_DB = -1;    // hard ceiling after the trim

// ---------- Basics ----------

// Mulberry32: tiny, fast, and the same sequence for the same seed.
function rng(seed) {
  let a = seed >>> 0;
  return () => {
    a = (a + 0x6d2b79f5) >>> 0;
    let x = Math.imul(a ^ (a >>> 15), 1 | a);
    x = (x + Math.imul(x ^ (x >>> 7), 61 | x)) ^ x;
    return ((x ^ (x >>> 14)) >>> 0) / 4294967296;
  };
}

const len = (sec) => Math.round(sec * SR);
const db = (d) => Math.pow(10, d / 20);
const val = (v, t) => (typeof v === 'function' ? v(t) : v);
const NOTE = (n) => 440 * Math.pow(2, (n - 69) / 12); // MIDI note to Hz

// An exponential glide from a to b over `dur` seconds (pitch and filter sweeps sound even).
const glide = (a, b, dur) => (t) => a * Math.pow(b / a, Math.min(1, t / dur));

// Oscillator with phase accumulation, so swept frequencies stay smooth.
function osc(sec, freq, type = 'sine') {
  const out = new Float32Array(len(sec));
  let ph = 0;
  for (let i = 0; i < out.length; i++) {
    const t = i / SR;
    const p = ph % 1;
    out[i] = type === 'sine' ? Math.sin(2 * Math.PI * p)
      : type === 'saw' ? 2 * p - 1
      : type === 'square' ? (p < 0.5 ? 1 : -1)
      : 1 - 4 * Math.abs(p - 0.5); // triangle
    ph += val(freq, t) / SR;
  }
  return out;
}

// FM pair: a bell or metallic tone whose brightness (index) decays faster than its body.
function fm(sec, freq, ratio, index, indexTau) {
  const out = new Float32Array(len(sec));
  let pc = 0, pm = 0;
  for (let i = 0; i < out.length; i++) {
    const t = i / SR;
    const f = val(freq, t);
    const idx = index * Math.exp(-t / indexTau);
    out[i] = Math.sin(2 * Math.PI * pc + idx * Math.sin(2 * Math.PI * pm));
    pc += f / SR;
    pm += (f * ratio) / SR;
  }
  return out;
}

function noise(sec, rand) {
  const out = new Float32Array(len(sec));
  for (let i = 0; i < out.length; i++) out[i] = rand() * 2 - 1;
  return out;
}

// Attack ramp then exponential decay (tau seconds), optionally held flat first.
function env(sec, { a = 0.002, hold = 0, tau = 0.1 } = {}) {
  const out = new Float32Array(len(sec));
  for (let i = 0; i < out.length; i++) {
    const t = i / SR;
    out[i] = t < a ? Math.sin((t / a) * Math.PI / 2)
      : t < a + hold ? 1
      : Math.exp(-(t - a - hold) / tau);
  }
  return out;
}

const mul = (x, e) => x.map((v, i) => v * (i < e.length ? e[i] : 0));

// Mix `src` into `dst` at `at` seconds with gain (dst grows if needed).
function mixIn(dst, src, at = 0, gain = 1) {
  const off = len(at);
  const need = off + src.length;
  if (need > dst.length) { const d = new Float32Array(need); d.set(dst); dst = d; }
  for (let i = 0; i < src.length; i++) dst[off + i] += src[i] * gain;
  return dst;
}

// RBJ biquad with a cutoff that may move over time (coefficients refreshed every 16 samples).
function biquad(x, type, freq, q = 0.707) {
  const out = new Float32Array(x.length);
  let b0, b1, b2, a1, a2, x1 = 0, x2 = 0, y1 = 0, y2 = 0;
  for (let i = 0; i < x.length; i++) {
    if (i % 16 === 0) {
      const f = Math.min(SR * 0.45, Math.max(20, val(freq, i / SR)));
      const w = (2 * Math.PI * f) / SR, cs = Math.cos(w), al = Math.sin(w) / (2 * q);
      let n0, n1, n2;
      if (type === 'lp') { n0 = (1 - cs) / 2; n1 = 1 - cs; n2 = n0; }
      else if (type === 'hp') { n0 = (1 + cs) / 2; n1 = -(1 + cs); n2 = n0; }
      else { n0 = al; n1 = 0; n2 = -al; } // band-pass, 0 dB peak
      const a0 = 1 + al;
      b0 = n0 / a0; b1 = n1 / a0; b2 = n2 / a0; a1 = (-2 * cs) / a0; a2 = (1 - al) / a0;
    }
    const y = b0 * x[i] + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
    x2 = x1; x1 = x[i]; y2 = y1; y1 = y;
    out[i] = y;
  }
  return out;
}

const lp = (x, f, q) => biquad(x, 'lp', f, q);
const hp = (x, f, q) => biquad(x, 'hp', f, q);
const bp = (x, f, q) => biquad(x, 'bp', f, q);

// Soft saturation: adds grit and density to punches without hard clipping.
const drive = (x, amt) => x.map((v) => Math.tanh(v * amt) / Math.tanh(amt));

// Karplus-Strong pluck: a noise burst circulating in a damped delay line, like a string.
function pluck(sec, freq, rand, damp = 0.996) {
  const out = new Float32Array(len(sec));
  const n = Math.round(SR / freq);
  const line = Float32Array.from({ length: n }, () => rand() * 2 - 1);
  for (let i = 0; i < out.length; i++) {
    const j = i % n;
    const next = line[(j + 1) % n];
    out[i] = line[j];
    line[j] = damp * 0.5 * (line[j] + next);
  }
  return out;
}

// Echoes: the sound repeated `repeats` times, each `time` later, `feedback` quieter and
// darker (low-passed at `darken`), like a voice bouncing off far walls.
function echo(x, { time = 0.2, feedback = 0.4, repeats = 4, darken = 2000 } = {}) {
  let out = new Float32Array(x.length + len(time * repeats));
  out.set(x);
  let tap = x;
  for (let k = 1; k <= repeats; k++) {
    tap = lp(tap, darken);
    out = mixIn(out, tap, time * k, Math.pow(feedback, k));
  }
  return out;
}

// Schroeder room: four damped combs into two all-passes. Gives chimes and big moments a tail.
function reverb(x, { mix = 0.25, size = 1, tail = 1.2 } = {}) {
  const extra = len(tail);
  const dry = new Float32Array(x.length + extra);
  dry.set(x);
  const wet = new Float32Array(dry.length);
  for (const d of [1116, 1188, 1277, 1356]) {
    const n = Math.round(d * size), buf = new Float32Array(n);
    let store = 0;
    for (let i = 0; i < dry.length; i++) {
      const y = buf[i % n];
      store = y * 0.7 + store * 0.3; // high frequencies die first, like a real room
      buf[i % n] = dry[i] + store * 0.82;
      wet[i] += y * 0.25;
    }
  }
  let y = wet;
  for (const d of [556, 441]) {
    const n = Math.round(d * size), buf = new Float32Array(n), o = new Float32Array(y.length);
    for (let i = 0; i < y.length; i++) {
      const b = buf[i % n];
      o[i] = -y[i] + b;
      buf[i % n] = y[i] + b * 0.5;
    }
    y = o;
  }
  return dry.map((v, i) => v + y[i] * mix);
}

// A bell-like note: a few partials (one slightly inharmonic for glint) decaying at different rates.
function bell(sec, freq, { tau = 0.3, bright = 1 } = {}) {
  let x = mul(osc(sec, freq), env(sec, { a: 0.002, tau }));
  x = mixIn(x, mul(osc(sec, freq * 2), env(sec, { a: 0.002, tau: tau * 0.5 })), 0, 0.35 * bright);
  x = mixIn(x, mul(osc(sec, freq * 2.76), env(sec, { a: 0.001, tau: tau * 0.22 })), 0, 0.22 * bright);
  x = mixIn(x, mul(osc(sec, freq * 5.4), env(sec, { a: 0.001, tau: tau * 0.08 })), 0, 0.12 * bright);
  return x;
}

// ---------- Finishing ----------

function loudness(x) {
  const w = len(0.03);
  let best = 0, sum = 0;
  for (let i = 0; i < x.length; i++) {
    sum += x[i] * x[i];
    if (i >= w) sum -= x[i - w] * x[i - w];
    best = Math.max(best, sum);
  }
  return Math.sqrt(best / Math.min(w, x.length));
}

const peak = (x) => x.reduce((m, v) => Math.max(m, Math.abs(v)), 0);

// Normalize, trim the silent tail, and fade both ends so nothing clicks.
function finish(x, trimDb) {
  // A DC blocker first: pitched-down thumps can leave an offset that wastes headroom.
  x = hp(x, 25);
  let g = db(TARGET_DB + trimDb) / (loudness(x) || 1);
  g = Math.min(g, db(PEAK_DB) / (peak(x) || 1));
  x = x.map((v) => v * g);
  let end = x.length;
  const floor = db(-62);
  while (end > 1 && Math.abs(x[end - 1]) < floor) end--;
  x = x.slice(0, Math.min(x.length, end + len(0.01)));
  const fin = len(0.001), fout = Math.min(len(0.012), x.length >> 2);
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

// ---------- The sounds ----------
// Each takes (rand, v) where v is the variant index, and returns raw samples. `trim` sets
// how loud it sits relative to the others (the same scale as the web project's sounds).

// A swish: band-passed noise whose centre rises fast then falls (a blade passing close).
function swish(s, rand, from, top, to, rise, { a = 0.02, tau = 0.05, q = 1.1 } = {}) {
  const f = (t) => (t < rise ? from * Math.pow(top / from, t / rise) : top * Math.pow(to / top, Math.min(1, (t - rise) / (s - rise))));
  return mul(bp(noise(s, rand), f, q), env(s, { a, tau }));
}

// Steel ringing: an FM pair a tritone-ish ratio apart, its brightness dying fast.
const steel = (s, freq, index, tau) => mul(fm(s, freq, 1.414, index, tau * 0.4), env(s, { a: 0.002, tau }));

// ---------- Sword parts ----------
// A sword hit is two things: the swing (air torn by the moving blade) and the cut (the blade
// through the target). No metal rings: steel tones a few apart clash like pots and pans.

// Saturation, 4x oversampled so its overtones don't fold back as grit; the input is scaled to
// a peak of 1 first, so amt means the same at any level (1 nearly clean, 2 to 3 dense).
function sat(x, amt) {
  const pk = x.reduce((m, v) => Math.max(m, Math.abs(v)), 1e-9);
  const up = new Float32Array(x.length * 4);
  for (let i = 0; i < x.length; i++) {
    const a = x[i] / pk, b = (i + 1 < x.length ? x[i + 1] : x[i]) / pk;
    for (let k = 0; k < 4; k++) up[i * 4 + k] = Math.tanh((a + (b - a) * k / 4) * amt) / Math.tanh(amt);
  }
  // lp reads its cutoff against SR; on the 4x signal SR * 0.11 lands at 0.44 of the original
  // rate, just under its Nyquist (0.5).
  const down = lp(lp(up, SR * 0.11), SR * 0.11);
  const out = new Float32Array(x.length);
  for (let i = 0; i < out.length; i++) out[i] = down[i * 4];
  return out;
}

// Nothing above about `f` Hz (two gentle passes): the cuts keep their bite without hiss.
const darken = (x, f = 7500) => lp(lp(x, f), f);

// The swing: a body band and a thinner edge band of noise whose centres follow the blade's
// speed, rising to the moment it passes closest (`at` seconds) and falling away after
// (`decay`); the loudness follows the speed too.
function swing(rand, { sec, at, low, high, end, q = 1.3, edge = 0.4, decay = 0.05 }) {
  const speed = (t) => (t < at ? Math.pow(t / at, 2) : Math.exp(-(t - at) / decay));
  const centre = (t) => (t < at ? low + (high - low) * speed(t) : end + (high - end) * speed(t));
  const loud = new Float32Array(len(sec));
  for (let i = 0; i < loud.length; i++) loud[i] = Math.pow(speed(i / SR), 1.5);
  const body = bp(noise(sec, rand), centre, q);
  const thin = bp(noise(sec, rand), (t) => centre(t) * 1.9, q * 2.5);
  return mul(mixIn(body, thin, 0, edge), loud);
}

// The cut: the blade biting in (a dense, short burst in the upper mids), the weight behind it
// (a low-mid thud) and the blade drawing through (a band sliding down).
function cut(rand, { c = 2400, tau = 0.018, body = 300, bodyGain = 0.5, draw = 0.4, drawTau = 0.04 } = {}) {
  const s = 0.2;
  let x = mul(bp(noise(s, rand), c, 0.9), env(s, { a: 0.001, tau }));
  x = mixIn(x, mul(bp(noise(s, rand), body, 1), env(s, { a: 0.0015, tau: 0.03 })), 0, bodyGain);
  if (draw > 0) x = mixIn(x, mul(bp(noise(s, rand), glide(c, c * 0.6, 0.04), 1.6), env(s, { a: 0.003, tau: drawTau })), 0.004, draw);
  return x;
}

// A heavy blow's weight: a short falling low tone.
const thump = (f, tau, sec = 0.4) => mul(osc(sec, (t) => f * Math.exp(-t * 20) + f * 0.45), env(sec, { a: 0.0015, tau }));

// A small, short room: a few early reflections, darker each time.
function room(x, amount) {
  const out = new Float32Array(x.length + len(0.06));
  out.set(x);
  let dark = x;
  for (const [at, g] of [[0.011, 0.5], [0.017, 0.4], [0.026, 0.3], [0.037, 0.2]]) {
    dark = lp(dark, 3500);
    const off = len(at);
    for (let i = 0; i < dark.length && off + i < out.length; i++) out[off + i] += dark[i] * g * amount;
  }
  return out;
}

// ---------- The anime cut ----------
// A sharp, bright longsword cut with a ring (Slash, Iai Slash, Dragon Blade's cut), where a
// plain swing (a broad, low-mid band of air) would sound like a broom waved through the air:
//   zip    the blade's rush just before it lands: a thin, high band rising fast and loud, cut off
//   bite   the cut itself: a sharp, bright crack over a short slice in the mids, a little weight
//   edge   the edge's thin whistle trailing after, falling away
//   shing  a short, clean ring of steel: one pitch and its octaves (harmonic, so it rings clean;
//          tones a few apart clash and clatter)

function zip(rand, { at, from, to, q = 3 }) {
  const sec = at + 0.03;
  const amp = new Float32Array(len(sec));
  for (let i = 0; i < amp.length; i++) { const t = i / SR; amp[i] = t < at ? Math.pow(t / at, 3) : Math.exp(-(t - at) / 0.006); }
  return mul(bp(noise(sec, rand), glide(from, to, at), q), amp);
}

function bite(rand, { bright = 5200, mid = 2300, weight = 260, tau = 0.02, weightGain = 0.35 } = {}) {
  const s = 0.15;
  let x = mul(bp(noise(s, rand), bright, 0.8), env(s, { a: 0.0005, tau: 0.007 }));
  x = mixIn(x, mul(bp(noise(s, rand), mid, 1), env(s, { a: 0.001, tau })), 0, 0.8);
  x = mixIn(x, mul(bp(noise(s, rand), weight, 1), env(s, { a: 0.0015, tau: 0.025 })), 0, weightGain);
  return x;
}

// A blade sweeping round in an arc (Iai Slash): a thin band rising in pitch and loudness as the
// blade comes round to its nearest point (peakAt, where it crosses the enemy), then falling away
// smoothly over the rest of the arc and its follow-through, never cut off.
function arc(rand, { sec, peakAt, low, high, end, q = 2.5 }) {
  const speed = (t) => (t < peakAt ? Math.pow(t / peakAt, 2) : Math.exp(-Math.pow((t - peakAt) / ((sec - peakAt) * 0.45), 2)));
  const centre = (t) => (t < peakAt ? low + (high - low) * speed(t) : end + (high - end) * speed(t));
  const amp = new Float32Array(len(sec));
  for (let i = 0; i < amp.length; i++) amp[i] = Math.pow(speed(i / SR), 1.4);
  return mul(bp(noise(sec, rand), centre, q), amp);
}

const edge = (rand, { f0 = 7000, f1 = 4000, slide = 0.08, tau = 0.05, q = 10 } = {}) =>
  mul(bp(noise(slide + tau * 4, rand), glide(f0, f1, slide), q), env(slide + tau * 4, { a: 0.004, tau }));

function shing({ f = 3800, tau = 0.09, octaves = [[1, 1], [2, 0.25], [3, 0.1]] } = {}) {
  const s = tau * 6;
  let x = new Float32Array(len(s));
  for (const [k, g] of octaves) x = mixIn(x, mul(osc(s, f * k), env(s, { a: 0.002, tau: tau / Math.sqrt(k) })), 0, g);
  return x;
}

// Brighter than the plain cuts (anime cuts sparkle) but still nothing hissing above 11 kHz.
const sparkle = (x) => lp(lp(x, 11000), 11000);

// A part at a level (its loudest 30 ms, in dB, relative to the others), and parts laid out in
// time: [[samples, at seconds], ...].
const lvl = (x, d) => x.map((v) => (v * db(d)) / (loudness(x) || 1));
const layers = (parts) => parts.reduce((out, [x, at]) => mixIn(out, x, at, 1), new Float32Array(1));

const SOUNDS = {
  // Not a sword sound: card_land, reworked here (its old version came from the web tool).
  // A card played (a support with no cast of its own): a gentle slap of a card on the table.
  // Dark, soft-edged noise in the low mids, swelling in over a few milliseconds so there's no
  // click at the front, and gone quickly. No low body and nothing bright. Very quiet.
  card_land: { variants: 3, trim: -24, make(rand, v) {
    const s = 0.13;
    let x = mul(lp(hp(noise(s, rand), 200), glide(1100 + v * 80, 500, 0.06)), env(s, { a: 0.01, tau: 0.024 }));
    x = mixIn(x, mul(bp(noise(s, rand), 600 + v * 50, 0.8), env(s, { a: 0.009, tau: 0.028 })), 0, 0.5);
    return x;
  } },

  // Not a sword sound: denied, reworked here (its old version came from the web tool).
  // Not enough actions: a deep "du-du", two short, equal buzzes at the same low pitch. The
  // same pitch twice reads as a refusal; a falling pair read as a sad little tune.
  denied: { trim: -7, make() {
    let x = new Float32Array(len(0.24));
    for (const at of [0, 0.1]) x = mixIn(x, mul(lp(osc(0.09, 98, 'square'), 600), env(0.09, { a: 0.004, hold: 0.035, tau: 0.018 })), at, 1);
    return x;
  } },

  // (arrow_pierce is made by Tools~/pierce-sfx.mjs.)

  // A sword cut (Slash, Blade Dance, Cross Slash, Afterimage, Pursuit's first hits): an anime
  // cut, landing 20 ms in: the blade's thin rush, a sharp bright bite, the edge's whistle and a
  // short clean shing.
  sword_slash: { variants: 3, trim: -6, make(rand, v) {
    const at = 0.02;
    return sparkle(sat(layers([
      [lvl(zip(rand, { at, from: 2500 + v * 200, to: 6500 + v * 300 }), -4), 0],
      [lvl(bite(rand, { bright: 5200 + v * 300, mid: 2300 + v * 150 }), 0), at],
      [lvl(edge(rand, { f0: 7000 + v * 300, f1: 4200 }), -9), at + 0.004],
      // One ring pitch for every variant, and short: fast hits (Blade Dance) overlap, and close
      // pitches ringing together clash.
      [lvl(shing({ f: 3800, tau: 0.06 }), -11), at + 0.003],
    ]), 1.6));
  } },

  // Cleave: the heavy chop. A big, low swing, a chop with real weight landing under it, and
  // a little room.
  sword_heavy: { variants: 2, trim: -3, make(rand, v) {
    const at = 0.05;
    let x = swing(rand, { sec: 0.45, at, low: 250 + v * 30, high: 1300 + v * 120, end: 350, q: 1, edge: 0.25, decay: 0.09 });
    x = mixIn(x, cut(rand, { c: 1800 + v * 150, tau: 0.025, body: 220, bodyGain: 0.6, draw: 0.5, drawTau: 0.05 }), at, 1);
    x = mixIn(x, thump(110 + v * 10, 0.08), at, 0.9);
    return room(darken(sat(x, 2.6)), 0.35);
  } },

  // A thrust (Jab, Pursuit's later hits): a short lunge of air and a tight stab, no
  // drawing cut.
  sword_thrust: { variants: 2, trim: -6, make(rand, v) {
    const at = 0.022;
    const x = mixIn(swing(rand, { sec: 0.15, at, low: 900 + v * 80, high: 2800 + v * 200, end: 1500, q: 1.6, edge: 0.2, decay: 0.025 }),
      cut(rand, { c: 3000 + v * 200, tau: 0.012, body: 380, draw: 0 }), at, 0.9);
    return darken(sat(x, 2));
  } },

  // Dragon Blade's hits, landing after its cut: the cuts alone, no swing of their own.
  blade_hit: { variants: 3, trim: -5, make(rand, v) {
    return darken(sat(cut(rand, { c: 2600 + v * 250, tau: 0.016, body: 280 + v * 20, bodyGain: 0.6, draw: 0.45, drawTau: 0.035 }), 2.2));
  } },

  // Iai Slash, the whole move in one sound (played as the draw starts, IaiSlash.cs). The draw:
  // a crisp, small "ting" of the blade leaving the scabbard, a sharp contact tick and a bright,
  // clean ring that fades fast, dry (no room). Then 0.3 s in (DrawRise + CutPause, IaiSlash.cs:
  // change those and this gap must change too) the cut, a wide arc: the blade sweeping round,
  // rising to its nearest point where it crosses the enemy 75 ms in and falling away over the
  // rest of the arc (Sweep, 0.22 s) and the follow-through; a bite as it crosses, the edge's
  // long whistle and a clean shing, lower than Slash's, with a little room. Each part is set to
  // its own level first, the ring 8 dB under the cut.
  iai_slash: { trim: -4, make(rand) {
    const cutAt = 0.3, f = 2960, s = 0.7;
    let ring = new Float32Array(len(s));
    for (const [ratio, tau, g] of [[1, 0.22, 1], [2, 0.11, 0.3], [2.76, 0.07, 0.35], [5.4, 0.025, 0.2]]) {
      ring = mixIn(ring, mul(osc(s, f * ratio), env(s, { a: 0.0004, tau })), 0, g);
    }
    ring = mixIn(ring, mul(hp(noise(0.004, rand), 6000), env(0.004, { a: 0.0001, tau: 0.0008 })), 0, 0.5);
    const at = 0.075;
    const stroke = room(sparkle(sat(layers([
      [lvl(arc(rand, { sec: 0.4, peakAt: at, low: 700, high: 3800, end: 900 }), -2), 0],
      [lvl(bite(rand, { bright: 4200, mid: 2000, weightGain: 0.35 }), 0), at],
      [lvl(edge(rand, { f0: 5500, f1: 2600, slide: 0.18, tau: 0.09, q: 8 }), -8), at + 0.004],
      [lvl(shing({ f: 3100, tau: 0.16 }), -9), at + 0.003],
    ]), 1.6)), 0.25);
    const level = (x, d) => x.map((v) => (v * db(d)) / (loudness(x) || 1));
    return mixIn(level(ring, -8), level(stroke, 0), cutAt, 1);
  } },

  // Dragon Blade's cut: one extremely sharp, straight downward stroke that ends precisely (its
  // line takes 78 ms, DragonBlade.cs CutSweep, stopping hard). No rush of air and no room: a
  // sharp crack as it starts, a deep, dense, held stroke falling in pitch as the blade goes
  // straight down for exactly those 78 ms, then a deep, hard blow where it stops, and silence
  // by 0.17 s. A short, low steel ring at the start, gone with the rest.
  db_slash: { trim: -2, make(rand) {
    const stroke = 0.078, s = 0.25;
    const held = new Float32Array(len(s));
    for (let i = 0; i < held.length; i++) {
      const t = i / SR;
      held[i] = t < 0.002 ? t / 0.002 : t < stroke ? 1 : Math.exp(-(t - stroke) / 0.006); // held, then stopped
    }
    const body = mul(bp(noise(s, rand), glide(1300, 650, stroke), 1.2), held);
    const crack = mul(bp(noise(0.05, rand), 3000, 0.8), env(0.05, { a: 0.0005, tau: 0.006 }));
    const blow = layers([[thump(62, 0.035, 0.3), 0], [mul(bp(noise(0.1, rand), 850, 1), env(0.1, { a: 0.0008, tau: 0.012 })), 0]]);
    const steel = shing({ f: 1800, tau: 0.05, octaves: [[1, 1], [2, 0.3]] });
    let x = sat(layers([
      [lvl(crack, -4), 0],
      [lvl(body, 0), 0],
      [lvl(mul(osc(stroke + 0.02, 58), held), -4), 0], // the weight under the stroke
      [lvl(steel, -13), 0.002],
      [lvl(blow, 1), stroke],
    ]), 2.6);
    // Nothing after 0.17 s: a 12 ms fade to silence.
    const end = len(0.17), fade = len(0.012);
    x = x.slice(0, end);
    for (let i = 0; i < fade; i++) x[end - 1 - i] *= i / fade;
    return darken(x, 9000);
  } },
};

// ---------- Candidates ----------
// Takes on a sound to choose between, written only with --candidates to Tools~/candidates
// (outside Assets, so the game never sees them) with list.json for the dashboard. The chosen
// one moves into SOUNDS.

const CANDIDATES = {
  pierce_a: { of: 'arrow_pierce', what: 'Crit snap: a hard, bright crack with a short metallic ping on top (the crit), a quick tear, no tail.', trim: -3, make(rand) {
    const s = 0.14;
    let x = mul(hp(noise(s, rand), 3000), env(s, { a: 0.0002, tau: 0.003 }));
    x = mixIn(x, mul(osc(s, (t) => 340 * Math.exp(-t * 60) + 120), env(s, { a: 0.0006, tau: 0.02 })), 0, 0.8);
    x = mixIn(x, hp(steel(s, 3600, 2.2, 0.03), 2000), 0.002, 0.35);
    x = mixIn(x, mul(bp(noise(s, rand), 5200, 2.5), env(s, { a: 0.0008, tau: 0.01 })), 0.005, 0.5);
    return drive(x, 2.2);
  } },
  pierce_b: { of: 'arrow_pierce', what: 'Punch-through: a solid hit, then a second, drier crack 15 ms later as it bursts out the back, and a short zip away.', trim: -3, make(rand) {
    const s = 0.18;
    let x = mul(osc(s, (t) => 240 * Math.exp(-t * 35) + 80), env(s, { a: 0.0008, tau: 0.035 }));
    x = mixIn(x, mul(lp(noise(s, rand), 4000), env(s, { a: 0.0004, tau: 0.007 })), 0, 0.7);
    x = mixIn(x, mul(hp(noise(s, rand), 2200), env(s, { a: 0.0003, tau: 0.005 })), 0.015, 0.8);
    x = mixIn(x, mul(bp(noise(s, rand), glide(4500, 1600, 0.06), 1.4), env(s, { a: 0.005, tau: 0.03 })), 0.025, 0.35);
    return drive(x, 2);
  } },
  pierce_c: { of: 'arrow_pierce', what: 'Whip: a whip-crack snap (a very fast swept burst) with a thin high sizzle that dies at once.', trim: -3, make(rand) {
    const s = 0.12;
    let x = mul(bp(noise(s, rand), (t) => (t < 0.006 ? 2000 * Math.pow(4, t / 0.006) : 8000 * Math.pow(0.4, Math.min(1, (t - 0.006) / 0.03))), 1.8), env(s, { a: 0.0005, tau: 0.012 }));
    x = mixIn(x, mul(hp(noise(s, rand), 6500), env(s, { a: 0.001, tau: 0.02 })), 0.004, 0.35);
    x = mixIn(x, mul(osc(s, (t) => 320 * Math.exp(-t * 55) + 120), env(s, { a: 0.0006, tau: 0.018 })), 0, 0.6);
    return drive(x, 1.8);
  } },
  pierce_d: { of: 'arrow_pierce', what: 'Splitting: a dry wood-splitting crack, driven hard, with a falling zip through and a touch of room.', trim: -3, make(rand) {
    const s = 0.2;
    let x = mul(bp(noise(s, rand), 1300, 3), env(s, { a: 0.0005, tau: 0.018 }));
    x = mixIn(x, mul(hp(noise(s, rand), 3500), env(s, { a: 0.0003, tau: 0.004 })), 0, 0.9);
    x = mixIn(x, mul(osc(s, (t) => 260 * Math.exp(-t * 40) + 90), env(s, { a: 0.0008, tau: 0.03 })), 0, 0.6);
    x = mixIn(x, mul(bp(noise(s, rand), glide(5500, 2000, 0.08), 1.6), env(s, { a: 0.005, tau: 0.035 })), 0.015, 0.35);
    return reverb(drive(x, 2.6), { mix: 0.1, size: 0.7, tail: 0.2 });
  } },
  pierce_e: { of: 'arrow_pierce', what: 'Chirp: a sharp tick and a very quick falling tone (a short "pew" through the target), bright and clean.', trim: -3, make(rand) {
    const s = 0.12;
    let x = mul(hp(noise(s, rand), 2500), env(s, { a: 0.0003, tau: 0.004 }));
    x = mixIn(x, mul(osc(s, glide(2400, 500, 0.04), 'triangle'), env(s, { a: 0.0008, tau: 0.025 })), 0.002, 0.5);
    x = mixIn(x, mul(osc(s, (t) => 300 * Math.exp(-t * 50) + 110), env(s, { a: 0.0006, tau: 0.02 })), 0, 0.6);
    return drive(x, 1.5);
  } },
};

if (process.argv.includes('--candidates')) {
  const dir = join(dirname(fileURLToPath(import.meta.url)), 'candidates');
  mkdirSync(dir, { recursive: true });
  const list = [];
  for (const [name, c] of Object.entries(CANDIDATES)) {
    const seed = [...name].reduce((h, ch) => Math.imul(h ^ ch.charCodeAt(0), 16777619), 2166136261);
    const x = finish(c.make(rng(seed)), c.trim);
    writeFileSync(join(dir, `${name}.wav`), wav(x));
    list.push({ name, of: c.of, what: c.what, file: `${name}.wav` });
    console.log(`${name.padEnd(12)} ${(x.length / SR * 1000).toFixed(0).padStart(5)} ms`);
  }
  writeFileSync(join(dir, 'list.json'), JSON.stringify(list, null, 2) + '\n');
  process.exit(0);
}

// ---------- Write ----------

mkdirSync(OUT, { recursive: true });
const manifestPath = join(OUT, '..', 'Data', 'audio.json');
const manifest = JSON.parse(readFileSync(manifestPath, 'utf8'));
for (const name of Object.keys(SOUNDS)) {
  const { variants = 1, trim, make } = SOUNDS[name];
  manifest[name] = [];
  for (let v = 0; v < variants; v++) {
    const seed = [...`${name}:${v}`].reduce((h, c) => Math.imul(h ^ c.charCodeAt(0), 16777619), 2166136261);
    const x = finish(make(rng(seed), v), trim);
    const file = variants > 1 ? `${name}_${v + 1}.wav` : `${name}.wav`;
    writeFileSync(join(OUT, file), wav(x));
    manifest[name].push(file);
    console.log(`${file.padEnd(20)} ${(x.length / SR * 1000).toFixed(0).padStart(5)} ms  peak ${(20 * Math.log10(peak(x))).toFixed(1).padStart(5)} dBFS`);
  }
}
writeFileSync(manifestPath, JSON.stringify(manifest, null, 2) + '\n');
