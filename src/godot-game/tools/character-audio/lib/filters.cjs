'use strict';

const {TAU, cos, exp, gain, sin, tan} = require('./math.cjs');

// Second-order filter coefficients [b0, b1, b2, a1, a2] (the audio EQ cookbook forms).
function coefficients(kind, frequency, q, rate, db = 0) {
  const w = TAU * Math.min(frequency, rate * 0.49) / rate;
  const c = cos(w);
  const alpha = sin(w) / (2 * q);
  let b;
  let a;
  if (kind === 'low') {
    b = [(1 - c) / 2, 1 - c, (1 - c) / 2];
    a = [1 + alpha, -2 * c, 1 - alpha];
  } else if (kind === 'high') {
    b = [(1 + c) / 2, -1 - c, (1 + c) / 2];
    a = [1 + alpha, -2 * c, 1 - alpha];
  } else if (kind === 'band') {
    b = [alpha, 0, -alpha];
    a = [1 + alpha, -2 * c, 1 - alpha];
  } else {
    const amount = Math.sqrt(gain(db));
    if (kind === 'peak') {
      b = [1 + alpha * amount, -2 * c, 1 - alpha * amount];
      a = [1 + alpha / amount, -2 * c, 1 - alpha / amount];
    } else {
      const root = 2 * Math.sqrt(amount) * alpha;
      const sign = kind === 'highshelf' ? 1 : kind === 'lowshelf' ? -1 : null;
      if (sign === null) throw new Error('filter kind ' + kind);
      b = [
        amount * (amount + 1 + sign * (amount - 1) * c + root), -2 * sign * amount * (amount - 1 + sign * (amount + 1) * c),
        amount * (amount + 1 + sign * (amount - 1) * c - root),
      ];
      a = [
        amount + 1 - sign * (amount - 1) * c + root, 2 * sign * (amount - 1 - sign * (amount + 1) * c),
        amount + 1 - sign * (amount - 1) * c - root,
      ];
    }
  }
  return [b[0] / a[0], b[1] / a[0], b[2] / a[0], a[1] / a[0], a[2] / a[0]];
}

// Filters a signal in place and returns it.
function biquad(signal, kind, frequency, q, rate, db) {
  const [b0, b1, b2, a1, a2] = coefficients(kind, frequency, q, rate, db);
  let x1 = 0;
  let x2 = 0;
  let y1 = 0;
  let y2 = 0;
  for (let index = 0; index < signal.length; index++) {
    const x = signal[index];
    const y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
    x2 = x1;
    x1 = x;
    y2 = y1;
    y1 = y;
    signal[index] = y;
  }
  return signal;
}

const lowPass = (signal, frequency, rate, q = 0.7071) => biquad(signal, 'low', frequency, q, rate);
const highPass = (signal, frequency, rate, q = 0.7071) => biquad(signal, 'high', frequency, q, rate);
const bandPass = (signal, frequency, q, rate) => biquad(signal, 'band', frequency, q, rate);

// A one-pole low-pass (6 dB per octave), in place: the gentle slope of air, cloth and flesh.
function soften(signal, frequency, rate) {
  const keep = exp(-TAU * frequency / rate);
  let state = 0;
  for (let index = 0; index < signal.length; index++) {
    state = signal[index] + (state - signal[index]) * keep;
    signal[index] = state;
  }
  return signal;
}

// A band-pass whose center (hertz) and quality follow functions of the time in seconds. The state-variable form
// stays stable while they move. Peak gain is 1 at the center.
function sweep(signal, center, quality, rate) {
  const result = new Float64Array(signal.length);
  let s1 = 0;
  let s2 = 0;
  let g = 0;
  let k = 1;
  for (let index = 0; index < signal.length; index++) {
    if (index % 16 === 0) {
      const time = index / rate;
      g = tan(TAU / 2 * Math.min(center(time), rate * 0.45) / rate);
      k = 1 / quality(time);
    }
    const high = (signal[index] - (k + g) * s1 - s2) / (1 + g * (g + k));
    const band = g * high + s1;
    const low = g * band + s2;
    s1 = g * high + band;
    s2 = g * band + low;
    result[index] = band * k;
  }
  return result;
}

module.exports = {bandPass, biquad, coefficients, highPass, lowPass, soften, sweep};
