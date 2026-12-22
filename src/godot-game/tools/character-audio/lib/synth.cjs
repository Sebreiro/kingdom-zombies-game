'use strict';

// Building blocks of the effects: noise, grains, resonators and pulses that follow how the real sound arises, and the
// finishing steps every effect goes through. All signals are Float64Array at RATE, one channel.

const {TAU, cos, curve, decibels, exp, gain, log, mix, pow, sin, smooth, tanh} = require('./math.cjs');
const {bandPass, highPass, lowPass, soften, sweep} = require('./filters.cjs');
const {peak, shortLoudness} = require('./measure.cjs');

const RATE = 44100;
const samples = (seconds) => Math.max(1, Math.round(seconds * RATE));
const silence = (seconds) => new Float64Array(samples(seconds));

function white(rng, seconds) {
  const signal = silence(seconds);
  for (let index = 0; index < signal.length; index++) signal[index] = rng.signed();
  return signal;
}

// Noise that loses 3 dB per octave, closer to moving air and friction than white noise.
function pink(rng, seconds) {
  const signal = silence(seconds);
  let a = 0;
  let b = 0;
  let c = 0;
  for (let index = 0; index < signal.length; index++) {
    const value = rng.signed();
    a = 0.99765 * a + value * 0.0990460;
    b = 0.96300 * b + value * 0.2965164;
    c = 0.57000 * c + value * 1.0526913;
    signal[index] = (a + b + c + value * 0.1848) * 0.3;
  }
  return signal;
}

// Multiplies the signal by a function of the time in seconds.
function shape(signal, envelope) {
  for (let index = 0; index < signal.length; index++) signal[index] *= envelope(index / RATE);
  return signal;
}

const scale = (signal, factor) => {
  for (let index = 0; index < signal.length; index++) signal[index] *= factor;
  return signal;
};

// Scales the signal to the given peak.
function level(signal, target) {
  const top = peak([signal]);
  return top > 0 ? scale(signal, target / top) : signal;
}

// Adds a signal into another at a time in seconds.
function place(target, signal, at = 0, amount = 1) {
  const start = Math.round(at * RATE);
  for (let index = Math.max(0, -start); index < signal.length && start + index < target.length; index++) {
    target[start + index] += signal[index] * amount;
  }
  return target;
}

function blend(seconds, layers) {
  const target = silence(seconds);
  for (const [signal, at = 0, amount = 1] of layers) place(target, signal, at, amount);
  return target;
}

// Rises in `attack` seconds, then falls to 1/e every `decay` seconds.
const strike = (attack, decay, start = 0) => (time) => {
  const t = time - start;
  if (t < 0) return 0;
  return t < attack ? smooth(t / attack) : exp(-(t - attack) / decay);
};

// A slowly wandering value around 1: the unevenness of muscle, wind and friction.
function wander(rng, seconds, rateHz, depth) {
  const count = Math.ceil(seconds * rateHz) + 3;
  const points = Array.from({length: count}, () => 1 + depth * rng.normal() * 0.6);
  return (time) => {
    const position = Math.max(0, time * rateHz);
    const index = Math.min(count - 2, Math.floor(position));
    return Math.max(0, mix(points[index], points[index + 1], smooth(position - index)));
  };
}

// The blow itself: a short bump of force, `width` seconds long. A wide bump excites only low tones (soft contact).
function bump(width) {
  const signal = silence(width);
  for (let index = 0; index < signal.length; index++) {
    signal[index] = 0.5 - 0.5 * cos(TAU * (index + 0.5) / signal.length);
  }
  return scale(signal, 40 / signal.length);
}

// A body that rings: [frequency, seconds to fall to 1/e, gain] for each of its tones, driven by a force signal.
function ring(force, modes, seconds) {
  const result = silence(seconds);
  for (const [frequency, decay, amount] of modes) {
    if (frequency > RATE * 0.45) continue;
    const radius = exp(-1 / (decay * RATE));
    const a1 = 2 * radius * cos(TAU * frequency / RATE);
    const a2 = -radius * radius;
    const drive = amount * sin(TAU * frequency / RATE);
    let y1 = 0;
    let y2 = 0;
    for (let index = 0; index < result.length; index++) {
      const y = (index < force.length ? force[index] * drive : 0) + a1 * y1 + a2 * y2;
      y2 = y1;
      y1 = y;
      result[index] += y;
    }
  }
  return result;
}

// The same tones moved a little, as no two blows hit the same spot.
const varied = (rng, modes, spread = 0.05) => modes.map(([frequency, decay, amount]) => [
  frequency * rng.vary(spread), decay * rng.vary(0.2), amount * rng.vary(0.35),
]);

// A dull thump whose pitch falls while it dies away: soil, a chest, a mattress of leaves.
function thump(from, to, decay, attack = 0.004, seconds = decay * 7) {
  const signal = silence(seconds);
  let phase = 0;
  for (let index = 0; index < signal.length; index++) {
    const time = index / RATE;
    phase += TAU * (to + (from - to) * exp(-time / (decay * 0.6))) / RATE;
    signal[index] = sin(phase) * (time < attack ? smooth(time / attack) : exp(-(time - attack) / decay));
  }
  return signal;
}

// Many tiny random ticks: sand, dry leaves, fibres, splinters. `density` gives ticks per second over time; each tick is a
// damped tone between `low` and `high` hertz. Few ticks are strong and most are weak, as in a real crunch. Below `sparse`
// ticks per second there are none.
function grit(rng, seconds, density, {low, high, short, long, contrast = 3, sparse = 60}) {
  const signal = silence(seconds);
  let time = 0;
  while (time < seconds) {
    const rate = density(time);
    if (rate < sparse) {
      time += 0.002;
      continue;
    }
    time += -log(1 - rng.next()) / rate;
    const start = Math.floor(time * RATE);
    const frequency = low * exp(rng.next() * log(high / low));
    const decay = mix(short, long, rng.next() * rng.next());
    const amount = pow(rng.next() + 1e-9, contrast) * (rng.next() < 0.5 ? -1 : 1);
    const turn = TAU * frequency / RATE;
    const fall = exp(-1 / (decay * RATE));
    const phase = rng.range(0, TAU);
    // Two-term recurrence of a damped sine.
    const a1 = 2 * fall * cos(turn);
    const a2 = -fall * fall;
    let y1 = sin(phase - turn) / fall;
    let y2 = sin(phase - 2 * turn) / (fall * fall);
    const length = Math.min(signal.length - start, Math.ceil(decay * RATE * 7));
    for (let index = 0; index < length; index++) {
      const y = a1 * y1 + a2 * y2;
      y2 = y1;
      y1 = y;
      signal[start + index] += y * amount * (index < 6 ? (index + 1) / 7 : 1);
    }
  }
  return signal;
}

// Stick and slip: a train of tiny jerks, `rate` per second, uneven in time and strength. Creaks, zips, drags.
function jerks(rng, seconds, rate, {jitter = 0.25, uneven = 0.6, width = 0.0006} = {}) {
  const signal = silence(seconds);
  const single = bump(width);
  let time = rng.range(0, 1 / Math.max(1, rate(0)));
  while (time < seconds) {
    place(signal, single, time, (1 - uneven * rng.next()) * (rng.next() < 0.5 ? -1 : 1));
    time += rng.vary(jitter) / Math.max(1, rate(time));
  }
  return signal;
}

// Bubbles of spit or blood: each is a tone that rises a little while it dies, too short to be heard as a note.
function bubbles(rng, seconds, density, {low = 350, high = 1600, rise = 0.5, cycles = 3, sparse = 60} = {}) {
  const signal = silence(seconds);
  let time = 0;
  while (time < seconds) {
    const rate = density(time);
    if (rate < sparse) {
      time += 0.004;
      continue;
    }
    time += -log(1 - rng.next()) / rate;
    const start = Math.floor(time * RATE);
    const frequency = low * exp(rng.next() * log(high / low));
    const decay = cycles / frequency * rng.range(0.6, 1.5);
    const amount = pow(rng.next() + 1e-9, 2);
    let phase = 0;
    const length = Math.min(signal.length - start, Math.ceil(decay * RATE * 6));
    for (let index = 0; index < length; index++) {
      const t = index / RATE;
      phase += TAU * frequency * (1 + rise * t / decay * 0.25) / RATE;
      signal[start + index] += amount * sin(phase) * exp(-t / decay) * Math.min(1, index / 40);
    }
  }
  return signal;
}

// Air pushed aside by a fast limb, stick or blade. `speed` is 0 to 1 over time: the pitch follows it and the loudness
// follows it much more steeply, as with real turbulence.
function rush(rng, seconds, speed, {center, quality = 1.1, steep = 2.6, flutter = 0.35, hiss = 0.2}) {
  const uneven = wander(rng, seconds, 45, flutter);
  const amount = (time) => pow(Math.max(speed(time), 1e-4), steep) * uneven(time);
  const body = sweep(pink(rng, seconds), (time) => Math.max(60, center * (0.25 + 0.75 * speed(time))), () => quality, RATE);
  const air = sweep(white(rng, seconds), (time) => Math.max(200, center * 2.6 * (0.4 + 0.6 * speed(time))), () => 0.7, RATE);
  shape(body, amount);
  shape(air, (time) => amount(time) * speed(time));
  return blend(seconds, [[level(body, 1)], [level(air, 1), 0, hiss]]);
}

// The speed of a swing: slow start, fastest at `at` (0 to 1 of the time), then a quick stop.
const swing = (seconds, at, sharp = 2) => (time) => {
  const t = time / seconds;
  if (t <= 0 || t >= 1) return 0;
  return pow(t < at ? smooth(t / at) + 1e-9 : smooth((1 - t) / (1 - at)) + 1e-9, sharp / 2);
};

// Faint echoes from the ground and the nearest trees, so that a sound does not stand in a vacuum.
function outdoors(rng, signal, amount = 0.05) {
  const tail = 0.07;
  const result = new Float64Array(signal.length + samples(tail));
  const dull = soften(Float64Array.from(signal), 2400, RATE);
  result.set(signal);
  for (const delay of [0.0067, 0.0131, 0.0219, 0.0347, 0.0523]) {
    place(result, dull, delay * rng.vary(0.15), amount * (rng.next() < 0.5 ? -1 : 1) * exp(-delay / 0.03));
  }
  return result;
}

// Bends peaks over instead of cutting them.
function saturate(signal, drive) {
  const top = tanh(drive);
  for (let index = 0; index < signal.length; index++) signal[index] = tanh(signal[index] * drive) / top;
  return signal;
}

// Finishes an effect: removes the offset and rumble, cuts silence, fades the ends and sets the loudness (LUFS of the
// loudest tenth of a second) without passing the peak limit.
function finish(signal, {loudness, rumble = 32, fadeIn = 0.002, fadeOut = 0.012, limit = -2.5, floor = -62}) {
  highPass(signal, rumble, RATE, 0.6);
  const top = peak([signal]);
  const threshold = top * gain(floor);
  let start = signal.findIndex((value) => Math.abs(value) > threshold);
  start = Math.max(0, start - samples(fadeIn));
  let end = signal.length;
  while (end > start + 64 && Math.abs(signal[end - 1]) < threshold) end--;
  end = Math.min(signal.length, end + samples(fadeOut));
  const result = signal.slice(start, end);
  const ramp = samples(fadeIn);
  const tail = Math.min(samples(fadeOut), Math.floor(result.length / 3));
  for (let index = 0; index < ramp; index++) result[index] *= smooth(index / ramp);
  for (let index = 0; index < tail; index++) result[result.length - 1 - index] *= smooth(index / tail);
  // What is left of an offset goes under a slow arch, so both ends stay at zero.
  const offset = result.reduce((sum, value) => sum + value, 0) / result.length;
  for (let index = 0; index < result.length; index++) result[index] -= offset * (1 - cos(TAU * index / (result.length - 1)));
  // Bend the highest peaks when the loudness needs it, by at most a few decibels.
  const highest = gain(limit);
  for (let pass = 0; pass < 4; pass++) {
    scale(result, gain(loudness - shortLoudness([result], RATE)));
    const over = peak([result]) / highest;
    if (over <= 1) break;
    if (pass === 3) throw new Error('EFFECT_LOUDNESS ' + decibels(over).toFixed(1) + ' dB over the peak limit');
    for (let index = 0; index < result.length; index++) {
      const value = result[index] / highest;
      const size = Math.abs(value);
      if (size > 0.6) result[index] = highest * (value < 0 ? -1 : 1) * (0.6 + 0.4 * tanh((size - 0.6) / 0.4));
    }
  }
  return result;
}

module.exports = {
  RATE, bandPass, blend, bubbles, bump, curve, finish, grit, highPass, jerks, level, lowPass, outdoors, pink, place, ring,
  rush, samples, saturate, scale, shape, silence, soften, strike, sweep, swing, thump, varied, wander, white,
};
