// Piercing sounds, built from what physically happens when a point goes through something,
// instead of layered noise and tones:
//   friction  the point forcing through material is stick-slip: a train of tiny catches and
//             releases whose rate rises as the point bites and falls as the arrow slows. The
//             rate is heard as the pitch of the tear (the "shhk").
//   material  each catch rings the material's resonances (a bank of decaying resonators):
//             leather, mail, wood, cloth sound different because their modes differ.
//   fibers    splintering and tearing: bursts of tiny grains, each a fiber snapping.
//   shaft     an arrow left standing in the target quivers: a low mode, buzzing as it flexes.
// Each take is a timeline of those events. Written to Tools~/candidates (outside Assets, so the
// game never sees them) with list.json for Tools~/sfx-dashboard.html; the chosen take goes into
// the game as arrow_pierce. 16-bit mono 44.1 kHz WAVs on the same loudness scale as the other
// sounds (loudest 30 ms at -8 dB plus the trim, peaks under -1 dB). Seeded: every run is identical.
// Usage: node "Tools~/pierce-sfx.mjs"

import { mkdirSync, writeFileSync, readdirSync, rmSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const SR = 44100;
const OUT = join(dirname(fileURLToPath(import.meta.url)), 'candidates');
const len = (sec) => Math.max(1, Math.round(sec * SR));
const db = (d) => Math.pow(10, d / 20);

function rng(seed) {
  let a = seed >>> 0;
  return () => {
    a = (a + 0x6d2b79f5) >>> 0;
    let x = Math.imul(a ^ (a >>> 15), 1 | a);
    x = (x + Math.imul(x ^ (x >>> 7), 61 | x)) ^ x;
    return ((x ^ (x >>> 14)) >>> 0) / 4294967296;
  };
}

// ---------- Excitations ----------

// Stick-slip friction: impulses at rate(t) per second (a curve over the duration), each with a
// random strength and a little timing jitter, scaled by level(t).
function friction(sec, rate, level, rand, jitter = 0.25) {
  const out = new Float32Array(len(sec));
  let phase = 0;
  for (let i = 0; i < out.length; i++) {
    const t = i / SR;
    phase += (rate(t) / SR) * (1 + (rand() * 2 - 1) * jitter);
    if (phase >= 1) {
      phase -= 1;
      out[i] = level(t) * (0.5 + 0.5 * rand()) * (rand() < 0.5 ? -1 : 1);
    }
  }
  return out;
}

// Fibers snapping: grains at density(t) per second, each a few milliseconds of a sine at a
// random pitch in [lo, hi], under a short smooth window.
function fibers(sec, density, lo, hi, rand, level = () => 1) {
  const out = new Float32Array(len(sec));
  for (let i = 0; i < out.length; i++) {
    const t = i / SR;
    if (rand() >= density(t) / SR) continue;
    const f = lo * Math.pow(hi / lo, rand()), n = len(0.0015 + rand() * 0.004), a = level(t) * (0.4 + 0.6 * rand());
    for (let k = 0; k < n && i + k < out.length; k++) out[i + k] += a * Math.sin(2 * Math.PI * f * k / SR) * Math.sin(Math.PI * k / n);
  }
  return out;
}

// One sharp impulse (the point's first contact).
function strike(sec, at = 0, amp = 1) {
  const out = new Float32Array(len(sec));
  out[Math.min(out.length - 1, len(at))] = amp;
  return out;
}

// ---------- Materials: resonator banks ----------

// A two-pole resonator per mode: [frequency Hz, decay seconds, gain]. The excitation rings each one.
function resonate(x, modes) {
  const out = new Float32Array(x.length);
  for (const [f, decay, gain] of modes) {
    const r = Math.exp(-1 / (decay * SR)), c = 2 * r * Math.cos(2 * Math.PI * f / SR), g = gain * (1 - r * r);
    let y1 = 0, y2 = 0;
    for (let i = 0; i < x.length; i++) {
      const y = c * y1 - r * r * y2 + g * x[i];
      y2 = y1; y1 = y;
      out[i] += y;
    }
  }
  return out;
}

const MATERIAL = {
  // Hide and leather: dull, damped, a few low-mid modes and a papery top.
  leather: [[620, 0.012, 1], [1150, 0.009, 0.8], [1900, 0.006, 0.6], [3100, 0.004, 0.45], [4700, 0.003, 0.3]],
  // Mail and plate: bright, inharmonic, ringing longer.
  mail: [[2150, 0.05, 0.7], [3720, 0.04, 0.8], [5230, 0.03, 0.6], [6890, 0.025, 0.5], [8400, 0.018, 0.35]],
  // A wooden shield or plank: woody body, hollow mids.
  wood: [[340, 0.03, 1], [780, 0.02, 0.8], [1450, 0.012, 0.6], [2600, 0.008, 0.4]],
  // Cloth and straw: almost no ring, just a soft band of air.
  cloth: [[1800, 0.003, 0.6], [2900, 0.002, 0.6], [4200, 0.002, 0.5], [6000, 0.0015, 0.4]],
};

// The arrow's own shaft, standing in the target: a low bending mode and its overtone, buzzing
// (rattling against the wound) as it flexes, dying away.
function quiver(sec, f, rand) {
  const out = new Float32Array(len(sec));
  for (let i = 0; i < out.length; i++) {
    const t = i / SR, e = Math.exp(-t / (sec * 0.3));
    const flex = Math.sin(2 * Math.PI * f * t) + 0.35 * Math.sin(2 * Math.PI * f * 2.76 * t);
    const rattle = 0.5 + 0.5 * Math.sin(2 * Math.PI * (f / 6) * t); // slaps the sides a few times per flex
    out[i] = e * flex * (0.55 + 0.45 * rattle) + e * 0.08 * (rand() * 2 - 1);
  }
  return out;
}

// ---------- Mixing and shaping ----------

function mix(sec, parts) {
  const out = new Float32Array(len(sec));
  for (const [x, at = 0, gain = 1] of parts) {
    const off = len(at);
    for (let i = 0; i < x.length && off + i < out.length; i++) out[off + i] += x[i] * gain;
  }
  return out;
}

// A curve through points [[t, v], ...], straight between them.
const curve = (...pts) => (t) => {
  if (t <= pts[0][0]) return pts[0][1];
  for (let k = 1; k < pts.length; k++) if (t <= pts[k][0]) {
    const [t0, v0] = pts[k - 1], [t1, v1] = pts[k];
    return v0 + (v1 - v0) * (t - t0) / (t1 - t0);
  }
  return pts[pts.length - 1][1];
};

// One-pole high-pass (removes rumble and offset).
function highpass(x, f) {
  const a = Math.exp(-2 * Math.PI * f / SR), out = new Float32Array(x.length);
  let px = 0, py = 0;
  for (let i = 0; i < x.length; i++) { py = a * (py + x[i] - px); px = x[i]; out[i] = py; }
  return out;
}

const saturate = (x, amt) => x.map((v) => Math.tanh(v * amt) / Math.tanh(amt));

// ---------- The takes ----------
// Each: what it is (shown on the dashboard), its length, and its events.

const TAKES = {
  pierce_leather: {
    what: 'Through leather: the point bites with a dull click, the friction rises into a short squeaking tear as it forces through the hide, then pops free out the back.',
    make(rand) {
      const s = 0.16;
      const bite = resonate(strike(s, 0, 1.2), MATERIAL.leather);
      const tear = resonate(friction(0.05, curve([0, 400], [0.02, 2200], [0.05, 900]), curve([0, 0.3], [0.012, 1], [0.05, 0]), rand), MATERIAL.leather);
      const exit = resonate(strike(0.04, 0, 0.7), MATERIAL.cloth);
      return mix(s, [[bite, 0, 1], [tear, 0.004, 1.3], [exit, 0.05, 0.8]]);
    },
  },
  pierce_mail: {
    what: 'Through mail: a bright tick of steel on steel, then the point scraping through the rings, a quick metallic shhink, and a soft tear behind it.',
    make(rand) {
      const s = 0.22;
      const ting = resonate(strike(s, 0, 1), MATERIAL.mail);
      const scrape = resonate(friction(0.045, curve([0, 1500], [0.015, 4200], [0.045, 1800]), curve([0, 1], [0.03, 0.6], [0.045, 0]), rand, 0.4), MATERIAL.mail);
      const tear = resonate(friction(0.04, curve([0, 900], [0.04, 500]), curve([0, 0.6], [0.04, 0]), rand), MATERIAL.leather);
      return mix(s, [[ting, 0, 0.7], [scrape, 0.003, 0.9], [tear, 0.035, 0.7]]);
    },
  },
  pierce_wood: {
    what: 'Through a shield: the point splits the wood, a dense crackle of fibres snapping as it drives in, then a spray of splinters as it breaks out the back.',
    make(rand) {
      const s = 0.2;
      const bite = resonate(strike(s, 0, 1.4), MATERIAL.wood);
      const split = resonate(fibers(0.05, curve([0, 4000], [0.02, 9000], [0.05, 0]), 900, 4500, rand, curve([0, 1], [0.05, 0.4])), MATERIAL.wood);
      const splinters = fibers(0.06, curve([0, 6000], [0.06, 0]), 2500, 7000, rand, curve([0, 0.7], [0.06, 0]));
      return saturate(mix(s, [[bite, 0, 1], [split, 0.002, 1.2], [splinters, 0.045, 0.5]]), 1.6);
    },
  },
  pierce_cloth: {
    what: 'A clean stab: almost no impact, all pierce. One fast, high friction tear that drops as the arrow slows, a "tsshk" through cloth and flesh, ending in a dull stop.',
    make(rand) {
      const s = 0.14;
      const tear = resonate(friction(0.07, curve([0, 2600], [0.012, 3800], [0.07, 700]), curve([0, 0.2], [0.008, 1], [0.07, 0]), rand, 0.35), MATERIAL.cloth);
      const body = resonate(friction(0.06, curve([0, 900], [0.06, 400]), curve([0, 0.5], [0.06, 0]), rand), MATERIAL.leather);
      const stop = resonate(strike(0.05, 0, 0.5), MATERIAL.leather);
      return mix(s, [[tear, 0, 1.2], [body, 0.01, 0.6], [stop, 0.065, 0.6]]);
    },
  },
  pierce_quiver: {
    what: 'Pierce and stick: a short leather tear as it goes in, then the arrow left standing in the target, its shaft quivering with a low buzz.',
    make(rand) {
      const s = 0.4;
      const bite = resonate(strike(s, 0, 1), MATERIAL.leather);
      const tear = resonate(friction(0.035, curve([0, 600], [0.015, 2400], [0.035, 1000]), curve([0, 0.4], [0.01, 1], [0.035, 0]), rand), MATERIAL.leather);
      const shaft = quiver(0.33, 190, rand);
      return mix(s, [[bite, 0, 0.9], [tear, 0.003, 1.2], [shaft, 0.03, 0.35]]);
    },
  },
};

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
  x = highpass(x, 40);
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
