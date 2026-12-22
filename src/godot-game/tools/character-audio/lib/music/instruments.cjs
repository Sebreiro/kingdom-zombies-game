'use strict';

// The instruments of the music: a felted piano, plucked strings, a warm string ensemble, a distant bowed string, a low
// drone, glassy tones and the soft drums of the tension piece. Each returns [left, right] at MUSIC_RATE.

const {TAU, cos, exp, midi, pow, sin, smooth} = require('../math.cjs');
const {biquad, lowPass} = require('../filters.cjs');

const MUSIC_RATE = 24000;
const length = (seconds) => Math.max(1, Math.round(seconds * MUSIC_RATE));

// Equal-power position between left (-1) and right (1).
function pan(signal, position) {
  const angle = (position + 1) * TAU / 8;
  const left = cos(angle);
  const right = sin(angle);
  return [signal.map((value) => value * left), signal.map((value) => value * right)];
}

// Adds a decaying partial with the two-term recurrence of a damped sine.
function partial(target, frequency, decay, amount, phase) {
  if (frequency > MUSIC_RATE * 0.45) return;
  const turn = TAU * frequency / MUSIC_RATE;
  const fall = exp(-1 / (decay * MUSIC_RATE));
  const a1 = 2 * fall * cos(turn);
  const a2 = -fall * fall;
  let y1 = amount * sin(phase - turn) / fall;
  let y2 = amount * sin(phase - 2 * turn) / (fall * fall);
  const count = Math.min(target.length, Math.ceil(decay * MUSIC_RATE * 9));
  for (let index = 0; index < count; index++) {
    const y = a1 * y1 + a2 * y2;
    y2 = y1;
    y1 = y;
    target[index] += y;
  }
}

// A piano with felt between hammers and strings: few overtones, a soft knock, two slightly detuned strings per note.
// The first string dies fast and the second slowly, as on a real soundboard. `hold` is when the damper falls.
function piano(rng, note, velocity, hold) {
  const seconds = hold + 1.1;
  const base = midi(note);
  const stiff = 0.0004 * pow(2, (note - 60) / 9);
  const decay = 1.5 * pow(2, (60 - note) / 19);
  const bright = 640 + 2300 * velocity + base * 0.6;
  const left = new Float64Array(length(seconds));
  const right = new Float64Array(length(seconds));
  for (let order = 1; order <= 16; order++) {
    const frequency = base * order * Math.sqrt((1 + stiff * order * order) / (1 + stiff));
    const strength = pow(order, -0.75) * exp(-(frequency - base) / bright) * (0.25 + 0.75 * Math.abs(sin(TAU / 2 * order * 0.13)))
      * rng.vary(0.18);
    if (strength < 0.0008) break;
    const life = decay / (1 + pow(frequency / 1900, 1.4) * 0.8 + 0.12 * (order - 1));
    partial(left, frequency * (1 + 0.00016 * rng.signed()), life, strength * 0.8, rng.range(0, 0.6));
    partial(right, frequency * (1 + 0.00016 * rng.signed()), life, strength * 0.72, rng.range(0, 0.6));
    const slow = new Float64Array(left.length);
    partial(slow, frequency * (1 + 0.00042 * rng.vary(0.5)), life * 3.1, strength * 0.3, rng.range(0, 0.6));
    for (let index = 0; index < slow.length; index++) {
      left[index] += slow[index] * 0.8;
      right[index] += slow[index];
    }
  }
  const knock = new Float64Array(length(0.12));
  for (let index = 0; index < knock.length; index++) knock[index] = rng.signed() * exp(-index / MUSIC_RATE / 0.014);
  lowPass(knock, 480 + 500 * velocity, MUSIC_RATE);
  for (let index = 0; index < left.length; index++) {
    const time = index / MUSIC_RATE;
    const damper = time < hold ? 1 : exp(-(time - hold) / 0.16);
    const onset = smooth(time / 0.0065);
    const touch = index < knock.length ? knock[index] * 0.16 : 0;
    left[index] = (left[index] * onset + touch) * damper * velocity;
    right[index] = (right[index] * onset + touch) * damper * velocity;
  }
  const lean = Math.max(-0.35, Math.min(0.35, (note - 60) / 55));
  return [left.map((value) => value * (1 - Math.max(0, lean)) * 0.5), right.map((value) => value * (1 + Math.min(0, lean)) * 0.5)];
}

// A plucked nylon string: a burst of noise runs around a delay line that loses its high tones first.
function pluck(rng, note, velocity, {ring = 3.2, soft = 1500, position = 0, damp = 0.5} = {}) {
  const frequency = midi(note) * (1 + 0.0004 * rng.signed());
  const seconds = Math.min(ring * 1.4, 6);
  const period = MUSIC_RATE / frequency - damp;
  const size = Math.floor(period);
  const part = period - size;
  const tune = (1 - part) / (1 + part);
  const line = new Float64Array(size);
  for (let index = 0; index < size; index++) line[index] = rng.signed();
  lowPass(line, soft * (0.6 + 0.8 * velocity), MUSIC_RATE);
  // Plucking a third of the way along the string removes every third overtone.
  const pick = Math.floor(size * 0.29);
  const shaped = line.map((value, index) => value - 0.9 * line[(index + size - pick) % size]);
  const mean = shaped.reduce((sum, value) => sum + value, 0) / size;
  const loss = exp(-6.9 / (ring * pow(220 / frequency, 0.35) * frequency));
  const signal = new Float64Array(length(seconds));
  let at = 0;
  let last = 0;
  let input = 0;
  let output = 0;
  for (let index = 0; index < size; index++) shaped[index] -= mean;
  for (let index = 0; index < signal.length; index++) {
    const value = shaped[at];
    signal[index] = value;
    const smoothed = ((1 - damp) * value + damp * last) * loss;
    last = value;
    output = tune * (smoothed - output) + input;
    input = smoothed;
    shaped[at] = output;
    at = (at + 1) % size;
  }
  let energy = 0;
  for (let index = 0; index < length(0.25); index++) energy += signal[index] * signal[index];
  const amount = 0.17 * velocity / Math.sqrt(energy / length(0.25) + 1e-12);
  const body = Float64Array.from(signal);
  biquad(body, 'band', 205, 2.2, MUSIC_RATE);
  for (let index = 0; index < signal.length; index++) {
    signal[index] = (signal[index] + body[index] * 0.7) * amount * smooth(index / 40) * smooth((signal.length - index) / 2400);
  }
  return pan(signal, position);
}

// One cycle of a tone with the given strengths of its overtones.
function table(strengths) {
  const size = 2048;
  const wave = new Float64Array(size + 1);
  strengths.forEach((amount, index) => {
    for (let at = 0; at <= size; at++) wave[at] += amount * sin(TAU * (((index + 1) * at) % size) / size);
  });
  return wave;
}

// Overtones that fall by the given exponent and die above a corner frequency.
const overtones = (base, slope, corner, count = 40) => Array.from({length: count}, (_, index) => {
  const frequency = base * (index + 1);
  return frequency > 7000 ? 0 : pow(index + 1, -slope) / (1 + pow(frequency / corner, 3));
});

// Adds an oscillator that reads a wave table; `drift` and `amount` are functions of the time in seconds.
function oscillate(target, wave, frequency, phase, drift, amount) {
  let at = phase * 2048;
  let step = 0;
  let loud = 0;
  let next = 0;
  for (let index = 0; index < target.length; index++) {
    if (index % 32 === 0) {
      const time = index / MUSIC_RATE;
      step = frequency * drift(time) * 2048 / MUSIC_RATE;
      loud = next;
      next = amount(time + 32 / MUSIC_RATE);
    }
    const cell = Math.floor(at);
    const value = wave[cell] + (wave[cell + 1] - wave[cell]) * (at - cell);
    target[index] += value * (loud + (next - loud) * (index % 32) / 32);
    at += step;
    if (at >= 2048) at -= 2048;
  }
}

const swell = (seconds, rise, fall) => (time) => smooth(time / rise) * smooth((seconds - time) / fall);

// A small string section: six players per note, each a little out of tune and out of step, spread over the stage.
function ensemble(rng, note, velocity, seconds, {rise = 2.6, fall = 3.2, corner = 1100, slope = 1.15, tremble = 0} = {}) {
  const left = new Float64Array(length(seconds));
  const right = new Float64Array(length(seconds));
  const base = midi(note);
  const dark = table(overtones(base, slope + 0.35, corner * 0.6));
  const light = table(overtones(base, slope, corner));
  const shape = swell(seconds, rise, fall);
  for (let player = 0; player < 6; player++) {
    const side = (player - 2.5) / 2.5 * 0.8;
    const angle = (side + 1) * TAU / 8;
    const detune = 1 + 0.0032 * (rng.normal() * 0.6);
    const speed = rng.range(0.11, 0.31);
    const start = rng.next();
    const pulse = rng.range(6.2, 8.4);
    const voice = new Float64Array(left.length);
    const drift = (time) => {
      return detune * (1 + 0.0011 * sin(TAU * (speed * time + start)) + 0.0007 * sin(TAU * (speed * 2.7 * time + start * 3)));
    };
    const breathe = (time) => 0.8 + 0.2 * sin(TAU * (speed * 0.7 * time + start * 5));
    const shake = tremble === 0 ? () => 1 : (time) => 1 - tremble * (0.5 + 0.5 * sin(TAU * (pulse * time + start)));
    const phase = rng.next();
    const opening = (time) => 0.35 + 0.65 * shape(time) * (0.6 + 0.4 * sin(TAU * (0.07 * time + start)));
    oscillate(voice, dark, base, phase, drift, (time) => shape(time) * breathe(time) * shake(time) * (1 - opening(time) * 0.6));
    oscillate(voice, light, base, phase, drift, (time) => shape(time) * breathe(time) * shake(time) * opening(time) * 0.6);
    for (let index = 0; index < voice.length; index++) {
      left[index] += voice[index] * cos(angle) * velocity * 0.12;
      right[index] += voice[index] * sin(angle) * velocity * 0.12;
    }
  }
  return [left, right];
}

// One bowed string far away: slow start, late vibrato, the resonances of a wooden body, a little rosin.
function bowed(rng, note, velocity, seconds, {rise = 1.3, fall = 1.8, position = 0.2} = {}) {
  const base = midi(note);
  const signal = new Float64Array(length(seconds));
  const wave = table(overtones(base, 1, 1700));
  const shape = swell(seconds, rise, fall);
  const vibrato = rng.range(4.6, 5.3);
  const phase = rng.next();
  const drift = (time) => {
    const depth = 0.0042 * smooth((time - 0.9) / 1.6);
    return 1 + depth * sin(TAU * (vibrato * time + phase)) + 0.0012 * sin(TAU * (0.4 * time + phase));
  };
  oscillate(signal, wave, base, 0, drift, (time) => shape(time) * (0.86 + 0.14 * sin(TAU * (0.6 * time + phase))));
  const rosin = new Float64Array(signal.length);
  for (let index = 0; index < rosin.length; index++) rosin[index] = rng.signed() * shape(index / MUSIC_RATE);
  biquad(rosin, 'band', Math.min(base * 4, 2200), 1.2, MUSIC_RATE);
  const body = Float64Array.from(signal);
  biquad(body, 'peak', 290, 2.2, MUSIC_RATE, 5);
  biquad(body, 'peak', 560, 2.6, MUSIC_RATE, 4);
  biquad(body, 'peak', 1150, 2, MUSIC_RATE, -3);
  for (let index = 0; index < body.length; index++) body[index] = (body[index] * 0.32 + rosin[index] * 0.05) * velocity;
  return pan(lowPass(body, 2300, MUSIC_RATE), position);
}

// Thin high tones, like a finger on the rim of a glass.
function glass(rng, note, velocity, seconds, position) {
  const signal = new Float64Array(length(seconds));
  const base = midi(note);
  const wave = table([1, 0.12, 0.05]);
  const shape = swell(seconds, seconds * 0.4, seconds * 0.55);
  const phase = rng.next();
  oscillate(
    signal, wave, base, phase, (time) => 1 + 0.0008 * sin(TAU * (0.31 * time + phase)),
    (time) => shape(time) * (0.8 + 0.2 * sin(TAU * (0.9 * time + phase))),
  );
  oscillate(signal, wave, base * 1.0016, phase * 0.7, () => 1, (time) => shape(time) * 0.6);
  return pan(signal.map((value) => value * velocity * 0.12), position);
}

// Struck metal in the distance: overtones that belong to no scale, swelling and fading.
function metal(rng, note, velocity, seconds, position) {
  const signal = new Float64Array(length(seconds));
  const base = midi(note);
  const shape = swell(seconds, seconds * 0.45, seconds * 0.5);
  const wave = table([1]);
  [[1, 1], [2.004, 0.5], [2.98, 0.42], [4.47, 0.22], [5.96, 0.12]].forEach(([ratio, amount]) => {
    const speed = rng.range(0.2, 0.7);
    const phase = rng.next();
    oscillate(
      signal, wave, base * ratio, phase, () => 1,
      (time) => shape(time) * amount * (0.55 + 0.45 * sin(TAU * (speed * time + phase))),
    );
  });
  return pan(signal.map((value) => value * velocity * 0.12), position);
}

// A large soft drum: skin that drops in pitch, and the felt of the beater.
function drum(rng, velocity, {from = 88, to = 49, decay = 0.2, felt = 0.25, position = 0} = {}) {
  const signal = new Float64Array(length(decay * 7));
  const touch = new Float64Array(signal.length);
  let phase = 0;
  for (let index = 0; index < signal.length; index++) {
    const time = index / MUSIC_RATE;
    phase += TAU * (to + (from - to) * exp(-time / 0.035)) / MUSIC_RATE;
    signal[index] = sin(phase) * smooth(time / 0.005) * exp(-time / decay);
    touch[index] = rng.signed() * exp(-time / 0.022) * smooth(time / 0.002);
  }
  lowPass(touch, 420, MUSIC_RATE);
  return pan(signal.map((value, index) => (value + touch[index] * felt * 4) * velocity * 0.5), position);
}

module.exports = {MUSIC_RATE, bowed, drum, ensemble, glass, length, metal, pan, piano, pluck};
