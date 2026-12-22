'use strict';

// Arithmetic with the same bits on every machine. Math.sin, exp, log and pow may round differently between engine
// builds and systems, so this module builds them from + - * / and the exactly rounded Math.floor, abs and sqrt.
// Every other module takes its functions from here; the self-test refuses the engine versions in this folder.

const TAU = 6.283185307179586;
const PI = 3.141592653589793;
const LN2_HIGH = 6.93147180369123816490e-1;
const LN2_LOW = 1.90821492927058770002e-10;
const LN10 = 2.302585092994046;

const POWERS = new Float64Array(2100);
POWERS[1050] = 1;
for (let index = 1051; index < 2100; index++) POWERS[index] = POWERS[index - 1] * 2;
for (let index = 1049; index >= 0; index--) POWERS[index] = POWERS[index + 1] / 2;

function exp(x) {
  if (x < -700) return 0;
  if (x > 700) throw new RangeError('exp ' + x);
  const k = Math.floor(x * 1.4426950408889634 + 0.5);
  const r = (x - k * LN2_HIGH) - k * LN2_LOW;
  let sum = 1;
  for (let term = 14; term > 0; term--) sum = 1 + sum * r / term;
  return sum * POWERS[1050 + k];
}

function log(x) {
  if (!(x > 0)) throw new RangeError('log ' + x);
  let k = 0;
  let m = x;
  while (m >= 65536) { m /= 65536; k += 16; }
  while (m < 1 / 65536) { m *= 65536; k -= 16; }
  while (m > 1.4142135623730951) { m /= 2; k++; }
  while (m < 0.7071067811865476) { m *= 2; k--; }
  const t = (m - 1) / (m + 1);
  const square = t * t;
  let sum = 0;
  for (let odd = 23; odd > 0; odd -= 2) sum = sum * square + 1 / odd;
  return 2 * t * sum + k * LN2_LOW + k * LN2_HIGH;
}

const pow = (base, exponent) => exp(exponent * log(base));
const log10 = (x) => log(x) / LN10;

function sin(x) {
  let r = x - TAU * Math.floor(x / TAU + 0.5);
  if (r > PI / 2) r = PI - r;
  else if (r < -PI / 2) r = -PI - r;
  const s = r * r;
  return r * (1 + s * (-1 / 6 + s * (1 / 120 + s * (-1 / 5040 + s * (1 / 362880 + s * (-1 / 39916800
    + s * (1 / 6227020800 + s * (-1 / 1307674368000))))))));
}

const cos = (x) => sin(x + PI / 2);
const tan = (x) => sin(x) / cos(x);

function tanh(x) {
  if (x > 20) return 1;
  if (x < -20) return -1;
  const e = exp(2 * x);
  return (e - 1) / (e + 1);
}

const decibels = (gain) => 20 * log10(gain < 1e-12 ? 1e-12 : gain);
const gain = (db) => exp(db * LN10 / 20);
const midi = (note) => 440 * exp((note - 69) * 0.05776226504666211);
const clamp = (x, low, high) => (x < low ? low : x > high ? high : x);
const mix = (a, b, t) => a + (b - a) * t;

// A smooth 0 to 1 ramp with flat ends.
function smooth(t) {
  const x = clamp(t, 0, 1);
  return x * x * (3 - 2 * x);
}

// The value at time t of a line through [time, value] points.
function curve(points, t) {
  if (t <= points[0][0]) return points[0][1];
  for (let index = 1; index < points.length; index++) {
    if (t < points[index][0]) {
      const [fromTime, from] = points[index - 1];
      const [toTime, to] = points[index];
      return mix(from, to, (t - fromTime) / (toTime - fromTime));
    }
  }
  return points[points.length - 1][1];
}

// Random numbers named by a text, so that adding a sound does not change any other (sfc32 with a hashed seed).
function random(name) {
  let hash = 0x811c9dc5;
  const state = [0, 0, 0, 0];
  for (let round = 0; round < 4; round++) {
    for (let index = 0; index < name.length; index++) {
      hash = Math.imul(hash ^ name.charCodeAt(index) ^ (round * 131), 0x01000193);
      hash ^= hash >>> 13;
    }
    state[round] = hash >>> 0;
  }
  let [a, b, c, d] = state;
  const next = () => {
    const t = (((a + b) >>> 0) + d) >>> 0;
    d = (d + 1) >>> 0;
    a = b ^ (b >>> 9);
    b = (c + (c << 3)) >>> 0;
    c = ((c << 21) | (c >>> 11)) >>> 0;
    c = (c + t) >>> 0;
    return t / 4294967296;
  };
  for (let index = 0; index < 20; index++) next();
  let spare = null;
  return {
    next,
    range: (low, high) => low + (high - low) * next(),
    // A factor around 1: vary(0.1) is between 0.9 and 1.1.
    vary: (spread) => 1 + spread * (2 * next() - 1),
    signed: () => 2 * next() - 1,
    pick: (list) => list[Math.floor(next() * list.length)],
    normal: () => {
      if (spare !== null) {
        const value = spare;
        spare = null;
        return value;
      }
      const radius = Math.sqrt(-2 * log(1 - next()));
      const angle = TAU * next();
      spare = radius * sin(angle);
      return radius * cos(angle);
    },
  };
}

module.exports = {
  TAU, PI, exp, log, log10, pow, sin, cos, tan, tanh, decibels, gain, midi, clamp, mix, smooth, curve, random,
};
