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

// ---------- The sword sounds ----------
// Each takes (rand, v) where v is the variant index, and returns raw samples. `trim` sets
// how loud it sits relative to the others (the same scale as the web project's sounds).

// A swish: band-passed noise whose centre rises fast then falls (a blade passing close).
function swish(s, rand, from, top, to, rise, { a = 0.02, tau = 0.05, q = 1.1 } = {}) {
  const f = (t) => (t < rise ? from * Math.pow(top / from, t / rise) : top * Math.pow(to / top, Math.min(1, (t - rise) / (s - rise))));
  return mul(bp(noise(s, rand), f, q), env(s, { a, tau }));
}

// Steel ringing: an FM pair a tritone-ish ratio apart, its brightness dying fast.
const steel = (s, freq, index, tau) => mul(fm(s, freq, 1.414, index, tau * 0.4), env(s, { a: 0.002, tau }));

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

  // Not a sword sound: arrow_pierce, reworked here (its old version came from the web tool).
  // Piercing Arrow: a sharp, needle-like snap as the point punches in, a short tearing "tch"
  // as it goes through, and a quick broad zip falling away behind the target (air, not a
  // whistle). Brighter and tighter than a plain arrow hit.
  arrow_pierce: { variants: 2, trim: -3, make(rand, v) {
    const s = 0.16;
    let x = mul(hp(noise(s, rand), 2500), env(s, { a: 0.0003, tau: 0.004 }));
    x = mixIn(x, mul(osc(s, (t) => (300 + v * 25) * Math.exp(-t * 50) + 110), env(s, { a: 0.0008, tau: 0.025 })), 0, 0.7);
    x = mixIn(x, mul(bp(noise(s, rand), 4500 + v * 300, 2), env(s, { a: 0.001, tau: 0.012 })), 0.006, 0.6);
    x = mixIn(x, mul(bp(noise(s, rand), glide(5000 + v * 300, 1800, 0.07), 1.5), env(s, { a: 0.006, tau: 0.035 })), 0.02, 0.4);
    return drive(x, 1.6);
  } },

  // A sword cut (every cut that names no other sound): a quick close swish, a short steel
  // shing and a crisp, light cut through the target.
  sword_slash: { variants: 3, trim: -6, make(rand, v) {
    const s = 0.3;
    let x = swish(s, rand, 1300 + v * 150, 5200 + v * 300, 2000, 0.06, { a: 0.025, tau: 0.05 });
    x = mixIn(x, hp(steel(s, 2600 + v * 180, 2.5, 0.07), 1200), 0.03, 0.22);
    x = mixIn(x, mul(lp(noise(0.1, rand), 2600), env(0.1, { a: 0.0005, tau: 0.012 })), 0.045, 0.5);
    x = mixIn(x, mul(osc(0.12, (t) => 180 * Math.exp(-t * 30) + 70), env(0.12, { a: 0.001, tau: 0.03 })), 0.045, 0.35);
    return drive(x, 1.5);
  } },

  // Cleave: the heavy overhead cut. A lower, fuller swish, a deeper ring and a real weight
  // landing under it, with a little room.
  sword_heavy: { variants: 2, trim: -3, make(rand, v) {
    const s = 0.55;
    let x = swish(s, rand, 700 + v * 80, 2900 + v * 200, 900, 0.07, { a: 0.04, tau: 0.07 });
    x = mixIn(x, hp(steel(s, 1500 + v * 120, 3, 0.12), 700), 0.05, 0.3);
    x = mixIn(x, mul(osc(s, (t) => (120 + v * 10) * Math.exp(-t * 18) + 45), env(s, { a: 0.001, tau: 0.09 })), 0.06, 1.0);
    x = mixIn(x, mul(lp(noise(0.3, rand), glide(3500, 400, 0.08)), env(0.3, { a: 0.0005, tau: 0.03 })), 0.06, 0.7);
    return reverb(drive(x, 2.4), { mix: 0.12, size: 0.9, tail: 0.3 });
  } },

  // A thrust (Jab, Pursuit's pursuing thrust): a short hiss of air, a thin whistle at the
  // point and a small, sharp tick as it goes in.
  sword_thrust: { variants: 2, trim: -6, make(rand, v) {
    const s = 0.24;
    let x = swish(s, rand, 2500, 6500 + v * 400, 5000, 0.04, { a: 0.015, tau: 0.02 });
    x = mixIn(x, mul(bp(noise(s, rand), glide(3500 + v * 200, 5200, 0.05), 8), env(s, { a: 0.004, tau: 0.04 })), 0, 0.5);
    x = mixIn(x, mul(osc(0.1, (t) => (260 + v * 20) * Math.exp(-t * 40) + 90), env(0.1, { a: 0.001, tau: 0.03 })), 0.045, 0.6);
    x = mixIn(x, mul(hp(noise(0.03, rand), 2000), env(0.03, { a: 0.0003, tau: 0.006 })), 0.045, 0.5);
    return drive(x, 1.6);
  } },

  // Dragon Blade's hits, landing after its cut: no swish of their own, just a crisp cut, a
  // light body and a faint tick of steel.
  blade_hit: { variants: 3, trim: -5, make(rand, v) {
    const s = 0.2;
    let x = mul(bp(noise(s, rand), 2800 + v * 300, 1), env(s, { a: 0.0005, tau: 0.015 }));
    x = mixIn(x, mul(osc(s, (t) => (170 + v * 15) * Math.exp(-t * 30) + 60), env(s, { a: 0.001, tau: 0.05 })), 0, 0.9);
    x = mixIn(x, hp(steel(s, 3200 + v * 200, 1.5, 0.04), 1500), 0, 0.15);
    return drive(x, 2);
  } },

  // Iai Slash's draw: the blade leaving the scabbard, a slight bright ring, a small high ding
  // that hangs a moment (two close partials beating, so it shimmers), over a tiny click.
  iai_ring: { trim: -12, make(rand) {
    const s = 1.3, f = 2960;
    let x = bell(s, f, { tau: 0.35, bright: 0.8 });
    x = mixIn(x, bell(s, f * 1.006, { tau: 0.3, bright: 0.5 }), 0, 0.5);
    x = mixIn(x, mul(osc(s, f * 1.51), env(s, { a: 0.001, tau: 0.12 })), 0, 0.12);
    x = mixIn(x, mul(hp(noise(0.01, rand), 4000), env(0.01, { a: 0.0002, tau: 0.002 })), 0, 0.3);
    return reverb(x, { mix: 0.3, size: 1, tail: 0.9 });
  } },

  // Iai Slash's cut: brighter and airier than the other cuts, a high, clean swish with a
  // bright ring of steel and a little room.
  iai_slash: { trim: -4, make(rand) {
    const s = 0.5;
    let x = swish(s, rand, 2200, 9000, 5000, 0.08, { a: 0.02, tau: 0.07, q: 1.3 });
    x = mixIn(x, mul(hp(noise(s, rand), 6000), env(s, { a: 0.02, tau: 0.05 })), 0, 0.3);
    x = mixIn(x, hp(steel(s, 4200, 2, 0.1), 2500), 0.03, 0.3);
    return reverb(x, { mix: 0.2, size: 0.9, tail: 0.5 });
  } },

  // Dragon Blade's cut: one heavy, sharp downward stroke. A falling swish, a big ring of
  // steel, a crack and a deep boom under it, and a long room.
  db_slash: { trim: -2, make(rand) {
    const s = 0.9;
    let x = swish(s, rand, 5000, 6000, 1500, 0.01, { a: 0.01, tau: 0.06 });
    x = mixIn(x, hp(steel(s, 2000, 3.5, 0.18), 900), 0.03, 0.35);
    x = mixIn(x, mul(hp(noise(0.05, rand), 1500), env(0.05, { a: 0.0003, tau: 0.008 })), 0.05, 0.7);
    x = mixIn(x, mul(osc(s, (t) => 90 * Math.exp(-t * 8) + 40), env(s, { a: 0.002, tau: 0.15 })), 0.05, 0.8);
    return reverb(drive(x, 2), { mix: 0.22, size: 1.1, tail: 0.8 });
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
