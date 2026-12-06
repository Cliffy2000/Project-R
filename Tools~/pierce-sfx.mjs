// Piercing sounds. The pierce itself is the sound: a stab, a tearing "shk" as the point goes
// through, with the plain arrow's woody crack and thunk mostly gone (those make it sound like
// an ordinary hit). Built from smooth parts only (filtered noise, gentle envelopes, soft
// saturation): no raw impulses, nothing tonal that sweeps (that reads as a laser).
//   tear     band-passed noise whose centre slides down as the point slows, roughened by a
//            fast, smooth flutter so it tears rather than hisses
//   pop      the skin of the target giving way: a short low-mid burst
//   tick     the arrowhead's steel: a tiny, bright, short ring
//   thunk    a little weight, only where a take needs it
// Takes go to Tools~/candidates (outside Assets, so the game never sees them) with list.json
// for Tools~/sfx-dashboard.html. The chosen one (GAME, at the end) is also written into the
// game: arrow_pierce is the shell take, in two variants. 16-bit mono
// 44.1 kHz WAVs on the other sounds' loudness scale (loudest 30 ms at -8 dB plus the trim,
// peaks under -1 dB). Seeded: every run writes identical files.
// Usage: node "Tools~/pierce-sfx.mjs"

import { mkdirSync, writeFileSync, readdirSync, rmSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const SR = 44100;
const OUT = join(dirname(fileURLToPath(import.meta.url)), 'candidates');
const len = (sec) => Math.max(1, Math.round(sec * SR));
const db = (d) => Math.pow(10, d / 20);
const val = (v, t) => (typeof v === 'function' ? v(t) : v);
const glide = (a, b, dur) => (t) => a * Math.pow(b / a, Math.min(1, t / dur));

function rng(seed) {
  let a = seed >>> 0;
  return () => {
    a = (a + 0x6d2b79f5) >>> 0;
    let x = Math.imul(a ^ (a >>> 15), 1 | a);
    x = (x + Math.imul(x ^ (x >>> 7), 61 | x)) ^ x;
    return ((x ^ (x >>> 14)) >>> 0) / 4294967296;
  };
}

// ---------- Parts ----------

function noise(sec, rand) {
  const out = new Float32Array(len(sec));
  for (let i = 0; i < out.length; i++) out[i] = rand() * 2 - 1;
  return out;
}

function osc(sec, freq) {
  const out = new Float32Array(len(sec));
  let ph = 0;
  for (let i = 0; i < out.length; i++) { out[i] = Math.sin(2 * Math.PI * ph); ph += val(freq, i / SR) / SR; }
  return out;
}

// Rise over a (a quarter sine, no click), hold, then decay with time constant tau.
function env(sec, { a = 0.001, hold = 0, tau = 0.03 } = {}) {
  const out = new Float32Array(len(sec));
  for (let i = 0; i < out.length; i++) {
    const t = i / SR;
    out[i] = t < a ? Math.sin((t / a) * Math.PI / 2) : t < a + hold ? 1 : Math.exp(-(t - a - hold) / tau);
  }
  return out;
}

const mul = (x, e) => x.map((v, i) => v * (i < e.length ? e[i] : 0));

// RBJ biquad; the cutoff may move (coefficients refreshed every 16 samples).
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
      else { n0 = al; n1 = 0; n2 = -al; }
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

// Soft saturation, 4x oversampled so its new overtones don't fold back as grit. The input is
// first scaled to a peak of 1, so amt means the same whatever the mix's level: 1 is nearly
// clean, 2 to 3 rounds off the peaks and thickens the body.
function drive(x, amt) {
  const pk = x.reduce((m, v) => Math.max(m, Math.abs(v)), 1e-9);
  x = x.map((v) => v / pk);
  const up = new Float32Array(x.length * 4);
  for (let i = 0; i < x.length; i++) {
    const a = x[i], b = i + 1 < x.length ? x[i + 1] : a;
    for (let k = 0; k < 4; k++) up[i * 4 + k] = Math.tanh((a + (b - a) * k / 4) * amt) / Math.tanh(amt);
  }
  // Low-pass at the original Nyquist before taking every fourth sample (two passes, steep).
  let y = up;
  for (let pass = 0; pass < 2; pass++) {
    const o = new Float32Array(y.length);
    const w = Math.PI * 0.22, cs = Math.cos(w), al = Math.sin(w) / (2 * 0.707), a0 = 1 + al;
    const b0 = (1 - cs) / 2 / a0, b1 = (1 - cs) / a0, b2 = b0, a1 = (-2 * cs) / a0, a2 = (1 - al) / a0;
    let x1 = 0, x2 = 0, y1 = 0, y2 = 0;
    for (let i = 0; i < y.length; i++) { const v = b0 * y[i] + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2; x2 = x1; x1 = y[i]; y2 = y1; y1 = v; o[i] = v; }
    y = o;
  }
  const out = new Float32Array(x.length);
  for (let i = 0; i < out.length; i++) out[i] = y[i * 4];
  return out;
}

// A slow-changing random curve around 1 (low-passed noise): roughens a tear so it reads as
// material giving way, not air. rate: how fast it moves (Hz); depth: 0 none, 1 full.
function flutter(sec, rand, rate, depth) {
  const n = lp(lp(noise(sec, rand), rate), rate);
  const p = n.reduce((m, v) => Math.max(m, Math.abs(v)), 1e-9);
  return n.map((v) => 1 - depth * 0.5 + depth * 0.5 * (v / p));
}

function mix(sec, parts) {
  const out = new Float32Array(len(sec));
  for (const [x, at = 0, gain = 1] of parts) {
    const off = len(at);
    for (let i = 0; i < x.length && off + i < out.length; i++) out[off + i] += x[i] * gain;
  }
  return out;
}

// The tear: noise through a band that slides from f0 to f1 over `slide` seconds.
function tear(rand, { sec = 0.12, f0 = 3800, f1 = 1600, slide = 0.05, q = 2, a = 0.0015, tau = 0.03, rough = 0.6, roughRate = 300 } = {}) {
  let x = bp(noise(sec, rand), glide(f0, f1, slide), q);
  x = mul(x, flutter(sec, rand, roughRate, rough));
  return mul(x, env(sec, { a, tau }));
}

// The target's skin giving way: a short, soft low-mid burst.
const pop = (rand, { f = 750, tau = 0.007 } = {}) => mul(bp(noise(0.05, rand), f, 1.4), env(0.05, { a: 0.0006, tau }));

// The arrowhead's steel: a tiny bright ring, very short.
function tick({ f = 5200, tau = 0.012 } = {}) {
  const s = 0.06;
  let x = mul(osc(s, f), env(s, { a: 0.0004, tau }));
  x = mix(s, [[x, 0, 1], [mul(osc(s, f * 1.47), env(s, { a: 0.0004, tau: tau * 0.6 })), 0, 0.5]]);
  return x;
}

// A little weight underneath.
const thunk = ({ f = 170, tau = 0.03 } = {}) => mul(osc(0.12, (t) => f * Math.exp(-t * 30) + 70), env(0.12, { a: 0.001, tau }));

// The very front of the hit: a short crack in the body's band (0.8 ms rise, so no spike).
const crack = (rand, tau = 0.0035) => mul(bp(noise(0.03, rand), 2400, 0.8), env(0.03, { a: 0.0008, tau }));

// ---------- The takes ----------
// Each ends in a gentle low-pass at 7 kHz (darken): the game's other hits keep almost nothing
// above 6 kHz, and a pierce that does sounds like hiss.
const darken = (x) => lp(lp(x, 7000), 7000);

// A short grain: band-passed noise of `dur` seconds, a sharp start and a quick fade.
const grain = (rand, f, q, dur) => mul(bp(noise(dur, rand), f, q), env(dur, { a: 0.0005, tau: dur / 3 }));

// Metal ringing: a few inharmonic partials (sines at fixed pitches, no sweep), each dying away.
function ring(sec, partials) {
  let x = new Float32Array(len(sec));
  for (const [f, tau, g] of partials) x = mix(sec, [[x], [mul(osc(sec, f), env(sec, { a: 0.002, tau })), 0, g]]);
  return x;
}

// Five takes, each built differently, so they differ in shape and timing, not only in numbers.
const TAKES = {
  pierce_speed: {
    what: 'Speed: the arrow arrives fast, a short rising rush of air in the 45 ms before it lands, cut off by a tight "tk" and a quick tear. Piercing as speed.',
    make(rand) {
      const sec = 0.045;
      const rush = mul(bp(noise(sec, rand), glide(900, 3600, sec), 1.2), env(sec, { a: sec * 0.9, tau: 1 }));
      return darken(drive(mix(0.13, [
        [rush, 0, 0.55],
        [crack(rand, 0.004), sec, 1],
        [tear(rand, { f0: 3400, f1: 1800, slide: 0.02, q: 1.8, tau: 0.015 }), sec + 0.001, 1],
      ]), 2.2));
    },
  },
  pierce_steel: {
    what: 'Steel: the arrowhead scraping through, a short bright metallic "shhing", rings of steel sounding under a scrape, about 0.2 s.',
    make(rand) {
      const s = 0.22;
      const scrape = mul(mul(bp(noise(s, rand), glide(3600, 2600, 0.1), 3), flutter(s, rand, 500, 0.6)), env(s, { a: 0.003, tau: 0.05 }));
      const steel = mul(ring(s, [[2310, 0.07, 0.5], [3670, 0.06, 0.4], [5120, 0.04, 0.3]]), env(s, { a: 0.004, tau: 0.08 }));
      return darken(drive(mix(s, [[crack(rand), 0, 0.5], [scrape, 0.001, 1], [steel, 0.002, 0.45]]), 1.8));
    },
  },
  pierce_flesh: {
    what: 'Flesh: low and wet, a dark "thlk" whose narrow band drops fast from mid to low, over a soft bump. No highs at all.',
    make(rand) {
      const s = 0.14;
      const wet = mul(bp(noise(s, rand), glide(1400, 350, 0.04), 4), env(s, { a: 0.001, tau: 0.035 }));
      const bump = mul(osc(s, (t) => 130 * Math.exp(-t * 25) + 60), env(s, { a: 0.001, tau: 0.03 }));
      return darken(lp(drive(mix(s, [[crack(rand, 0.003), 0, 0.25], [wet, 0, 1.2], [bump, 0, 0.6]]), 2.6), 3000));
    },
  },
  pierce_shell: {
    what: 'Shell: punching through something hard, a sharp crack, then a crumble of small pieces falling for about 0.1 s.',
    make(rand, v = 0) {
      const s = 0.2;
      const parts = [[mul(bp(noise(0.04, rand), 1800 + v * 220, 0.7), env(0.04, { a: 0.0008, tau: 0.011 })), 0, 1.1]];
      for (let k = 0; k < 18; k++) {
        const at = 0.012 + 0.11 * Math.pow(rand(), 1.6), f = 1800 + rand() * 3200;
        parts.push([grain(rand, f, 2, 0.003 + rand() * 0.005), at, 0.8 * (1 - at / 0.15)]);
      }
      return darken(drive(mix(s, parts), 2.8));
    },
  },
  pierce_behind: {
    what: 'Through and behind: a short tear going through, then 70 ms later a wooden "tunk" as the arrow sticks in the post behind the target.',
    make(rand) {
      const knock = mix(0.1, [[mul(osc(0.1, (t) => 240 * Math.exp(-t * 20) + 110), env(0.1, { a: 0.001, tau: 0.03 })), 0, 0.8], [mul(bp(noise(0.1, rand), 620, 3), env(0.1, { a: 0.0008, tau: 0.02 })), 0, 0.8]]);
      return darken(drive(mix(0.2, [
        [crack(rand), 0, 0.5],
        [tear(rand, { f0: 3800, f1: 2000, slide: 0.02, q: 2, tau: 0.018 }), 0.001, 1.1],
        [knock, 0.07, 0.7],
      ]), 2));
    },
  },
};

// A small, short room: a few early reflections, darker each time.
function room(x, mixAmt) {
  const taps = [[0.011, 0.5], [0.017, 0.4], [0.026, 0.3], [0.037, 0.2]];
  const out = new Float32Array(x.length + len(0.06));
  out.set(x);
  let dark = x;
  for (const [at, g] of taps) {
    dark = lp(dark, 3500);
    const off = len(at);
    for (let i = 0; i < dark.length && off + i < out.length; i++) out[off + i] += dark[i] * g * mixAmt * 4;
  }
  return out;
}

// ---------- Finishing and writing ----------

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

function finish(x, trimDb = -3) {
  x = hp(x, 30);
  let g = db(-8 + trimDb) / (loudness(x) || 1);
  g = Math.min(g, db(-1) / (peak(x) || 1));
  x = x.map((v) => v * g);
  let end = x.length;
  while (end > 1 && Math.abs(x[end - 1]) < db(-62)) end--;
  x = x.slice(0, Math.min(x.length, end + len(0.01)));
  const fin = len(0.0005), fout = Math.min(len(0.012), x.length >> 2);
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

mkdirSync(OUT, { recursive: true });
for (const f of readdirSync(OUT)) rmSync(join(OUT, f)); // only this run's takes
const list = [];
for (const [name, take] of Object.entries(TAKES)) {
  const seed = [...name].reduce((h, c) => Math.imul(h ^ c.charCodeAt(0), 16777619), 2166136261);
  const x = finish(take.make(rng(seed)), take.trim);
  writeFileSync(join(OUT, `${name}.wav`), wav(x));
  list.push({ name, of: 'arrow_pierce', what: take.what, file: `${name}.wav` });
  console.log(`${name.padEnd(16)} ${(x.length / SR * 1000).toFixed(0).padStart(5)} ms  peak ${(20 * Math.log10(peak(x))).toFixed(1).padStart(5)} dBFS`);
}
writeFileSync(join(OUT, 'list.json'), JSON.stringify(list, null, 2) + '\n');

// The chosen take, into the game: Assets/Audio, files named as audio.json lists them.
const GAME = { arrow_pierce: { take: TAKES.pierce_shell, variants: 2 } };
const AUDIO = join(dirname(fileURLToPath(import.meta.url)), '..', 'Assets', 'Audio');
for (const [name, { take, variants }] of Object.entries(GAME)) {
  for (let v = 0; v < variants; v++) {
    const seed = [...`${name}:${v}`].reduce((h, c) => Math.imul(h ^ c.charCodeAt(0), 16777619), 2166136261);
    const x = finish(take.make(rng(seed), v), take.trim);
    const file = `${name}_${v + 1}.wav`;
    writeFileSync(join(AUDIO, file), wav(x));
    console.log(`${file.padEnd(16)} ${(x.length / SR * 1000).toFixed(0).padStart(5)} ms  peak ${(20 * Math.log10(peak(x))).toFixed(1).padStart(5)} dBFS  (game)`);
  }
}
