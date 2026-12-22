'use strict';

// The space around the music and the endless tape it is recorded on. Every signal is a loop: a note or a tail that runs
// past the end continues at the start, so the piece repeats without a seam.

const {TAU, exp, gain, sin} = require('../math.cjs');
const {coefficients} = require('../filters.cjs');
const {MUSIC_RATE} = require('./instruments.cjs');

const loop = (samples) => [new Float64Array(samples), new Float64Array(samples)];

// Adds a stereo signal into a loop, starting at a sample position; it wraps around the end.
function add(target, [left, right], start, amount) {
  const size = target[0].length;
  let at = ((Math.round(start) % size) + size) % size;
  for (let index = 0; index < left.length; index++) {
    target[0][at] += left[index] * amount;
    target[1][at] += right[index] * amount;
    at++;
    if (at === size) at = 0;
  }
}

// Filters a loop so that the state at the end meets the state at the start: the first pass only settles the filter.
function filterLoop(channel, kind, frequency, q, db) {
  const [b0, b1, b2, a1, a2] = coefficients(kind, frequency, q, MUSIC_RATE, db);
  const source = Float64Array.from(channel);
  let x1 = 0;
  let x2 = 0;
  let y1 = 0;
  let y2 = 0;
  for (let pass = 0; pass < 2; pass++) {
    for (let index = pass === 0 ? Math.max(0, source.length - MUSIC_RATE * 2) : 0; index < source.length; index++) {
      const x = source[index];
      const y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
      x2 = x1;
      x1 = x;
      y2 = y1;
      y1 = y;
      if (pass === 1) channel[index] = y;
    }
  }
  return channel;
}

const DELAYS = [1123, 1289, 1447, 1621, 1789, 1951, 2141, 2333];

// A large quiet hall: eight delay lines that feed each other through a loss-free mix, each slowly changing its length and
// losing high tones on every turn. `seconds` is the time to fall by 60 dB at low tones, `dark` the corner of the losses.
function hall(send, {seconds = 4.5, dark = 2600, delay = 0.028, size = 1}) {
  const count = send[0].length;
  const wet = loop(count);
  const lines = DELAYS.map((samples) => new Float64Array(Math.ceil(samples * size) + 64));
  const lengths = DELAYS.map((samples) => samples * size);
  const losses = lengths.map((samples) => gain(-60 * samples / MUSIC_RATE / seconds));
  const keep = exp(-TAU * dark / MUSIC_RATE);
  const memory = new Float64Array(8);
  const heads = new Int32Array(8);
  const outputs = new Float64Array(8);
  const shifts = new Float64Array(8);
  const wait = Math.round(delay * MUSIC_RATE);
  // Diffusers smear the attack before it enters the lines.
  const smear = [[142, 0.62], [107, 0.62], [379, 0.5], [277, 0.5]].map(([samples, amount]) => ({
    amount, left: new Float64Array(samples), right: new Float64Array(samples + 13), a: 0, b: 0,
  }));
  const from = Math.max(0, count - Math.round(seconds * 1.6 * MUSIC_RATE));
  for (let pass = 0; pass < 2; pass++) {
    for (let index = pass === 0 ? from : 0; index < count; index++) {
      const source = index >= wait ? index - wait : index - wait + count;
      let left = send[0][source];
      let right = send[1][source];
      for (const stage of smear) {
        const oldLeft = stage.left[stage.a];
        const inLeft = left - oldLeft * stage.amount;
        stage.left[stage.a] = inLeft;
        left = oldLeft + inLeft * stage.amount;
        stage.a = stage.a + 1 === stage.left.length ? 0 : stage.a + 1;
        const oldRight = stage.right[stage.b];
        const inRight = right - oldRight * stage.amount;
        stage.right[stage.b] = inRight;
        right = oldRight + inRight * stage.amount;
        stage.b = stage.b + 1 === stage.right.length ? 0 : stage.b + 1;
      }
      if (index % 32 === 0 || (pass === 0 && index === from)) {
        // Whole numbers of slow waves per loop keep the movement seamless.
        for (let line = 0; line < 8; line++) {
          const waves = Math.round(count / MUSIC_RATE * (0.13 + 0.047 * line));
          shifts[line] = 9 + 7 * sin(TAU * (waves * index / count + line / 8));
        }
      }
      let sum = 0;
      for (let line = 0; line < 8; line++) {
        const store = lines[line];
        let at = heads[line] - (lengths[line] - shifts[line]);
        if (at < 0) at += store.length;
        const cell = Math.floor(at);
        const after = cell + 1 === store.length ? 0 : cell + 1;
        const value = store[cell] + (store[after] - store[cell]) * (at - cell);
        memory[line] = value + (memory[line] - value) * keep;
        outputs[line] = memory[line] * losses[line];
        sum += outputs[line];
      }
      sum *= 0.25;
      for (let line = 0; line < 8; line++) {
        const store = lines[line];
        store[heads[line]] = outputs[line] - sum + (line % 2 === 0 ? left : right) * 0.35;
        heads[line] = heads[line] + 1 === store.length ? 0 : heads[line] + 1;
      }
      if (pass === 1) {
        wet[0][index] = (outputs[0] - outputs[2] + outputs[4] - outputs[6] + 0.4 * (outputs[1] - outputs[5])) * 0.7;
        wet[1][index] = (outputs[1] - outputs[3] + outputs[5] - outputs[7] + 0.4 * (outputs[0] - outputs[4])) * 0.7;
      }
    }
  }
  return wet;
}

module.exports = {add, filterLoop, hall, loop};
