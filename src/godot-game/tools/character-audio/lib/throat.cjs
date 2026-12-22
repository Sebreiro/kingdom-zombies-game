'use strict';

// Breath and voice from the parts of a real throat: air turbulence, vocal folds that open and close, and the
// resonances (formants) of throat and mouth. No recorded or trained voice is involved.

const {TAU, cos, mix} = require('./math.cjs');
const {RATE, blend, highPass, level, pink, soften, sweep, white, silence, wander} = require('./synth.cjs');

// Mouth shapes as [hertz, bandwidth, gain] per resonance, for an adult of unremarkable voice.
const SHAPES = {
  nose: [[270, 260, 0.5], [1050, 420, 0.8], [2150, 600, 1], [3300, 900, 0.7], [5200, 1600, 0.4]],
  sip: [[430, 220, 0.4], [1720, 360, 1], [2750, 480, 0.85], [3900, 700, 0.55], [5600, 1500, 0.35]],
  huh: [[660, 190, 1], [1230, 240, 0.85], [2480, 380, 0.45], [3500, 520, 0.28], [4700, 1200, 0.15]],
  heh: [[560, 180, 0.8], [1650, 260, 0.8], [2550, 360, 0.6], [3600, 560, 0.35], [5000, 1300, 0.2]],
  ooh: [[380, 120, 1], [870, 170, 0.6], [2250, 300, 0.16], [3200, 460, 0.1], [4100, 900, 0.05]],
  aah: [[720, 170, 1], [1120, 200, 0.8], [2400, 320, 0.35], [3350, 480, 0.2], [4300, 1000, 0.1]],
};

// Runs a source through the resonances of a mouth that moves from one shape to another. `size` above 1 is a longer
// throat with lower resonances.
function mouth(source, from, to, {seconds, size = 1, move = (time) => time / seconds}) {
  const result = silence(source.length / RATE);
  for (let index = 0; index < from.length; index++) {
    const [f0, b0, g0] = from[index];
    const [f1, b1, g1] = to[index];
    const at = (a, b) => (time) => mix(a, b, Math.min(1, Math.max(0, move(time))));
    const center = at(f0 / size, f1 / size);
    const width = at(b0, b1);
    const loud = at(g0, g1);
    const band = sweep(source, center, (time) => center(time) / width(time), RATE);
    const sign = index % 2 === 0 ? 1 : -1;
    for (let sample = 0; sample < result.length; sample++) result[sample] += sign * band[sample] * loud(sample / RATE);
  }
  return result;
}

// Air through the mouth: turbulence shaped by the resonances, with a little that passes unshaped. `dark` is the
// frequency above which the hiss falls away: low for a push from the chest, high for a sharp intake.
function air(rng, seconds, envelope, from, to, {size = 1, open = 0.25, flutter = 0.2, dark = 6000, move} = {}) {
  const uneven = wander(rng, seconds, 17, flutter);
  const source = white(rng, seconds);
  for (let index = 0; index < source.length; index++) source[index] *= envelope(index / RATE) * uneven(index / RATE);
  const free = pink(rng, seconds);
  for (let index = 0; index < free.length; index++) free[index] *= envelope(index / RATE) * uneven(index / RATE);
  highPass(free, 380, RATE);
  soften(source, dark, RATE);
  soften(free, dark, RATE);
  return blend(seconds, [[level(mouth(source, from, to, {seconds, size, move}), 1)], [level(free, 1), 0, open]]);
}

// Vocal folds: pulses of flow, each a little early or late and a little stronger or weaker. `sub` weakens every
// second pulse, which gives the growl of a damaged voice. Returns the pressure pulses and the flow that carries noise.
function folds(rng, seconds, pitch, {jitter = 0.02, shimmer = 0.08, sub = 0, open = 0.6} = {}) {
  const pressure = silence(seconds);
  const flow = silence(seconds);
  let start = 0;
  let odd = false;
  while (start < seconds) {
    const period = Math.max(0.002, (1 + jitter * rng.normal()) / pitch(start));
    const strength = Math.max(0.1, (1 + shimmer * rng.normal()) * (odd ? 1 - sub : 1));
    const from = Math.floor(start * RATE);
    const length = Math.floor(period * RATE);
    const rise = open * 0.68 * length;
    const fall = open * 0.32 * length;
    let last = 0;
    for (let index = 0; index < length && from + index < flow.length; index++) {
      const value = index < rise ? 0.5 - 0.5 * cos(TAU / 2 * index / rise)
        : index < rise + fall ? cos(TAU / 4 * (index - rise) / fall) : 0;
      flow[from + index] = value * strength;
      pressure[from + index] = (value - last) * strength;
      last = value;
    }
    odd = !odd;
    start += period;
  }
  return {pressure, flow};
}

// A rough voice: folds, breath that streams out with every pulse, and the mouth. `breathy` is 0 to 1.
function growl(rng, seconds, {pitch, envelope, from, to, move, size = 1, breathy = 0.5, rough = {}}) {
  const {pressure, flow} = folds(rng, seconds, pitch, rough);
  const hiss = white(rng, seconds);
  const uneven = wander(rng, seconds, 11, 0.25);
  for (let index = 0; index < pressure.length; index++) {
    const loud = envelope(index / RATE) * uneven(index / RATE);
    pressure[index] *= loud;
    hiss[index] *= loud * (0.25 + 0.75 * flow[index]);
  }
  const source = blend(seconds, [[level(pressure, 1), 0, 1 - breathy * 0.6], [level(hiss, 1), 0, breathy * 0.55]]);
  return level(mouth(source, from, to, {seconds, size, move}), 1);
}

module.exports = {SHAPES, air, folds, growl, mouth};
