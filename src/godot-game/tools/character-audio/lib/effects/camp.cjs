'use strict';

// The camp at work: the alarm bell of the main building, the saw of the sawmill, the bench of the workshop and a hand
// that digs in the ground.

const {RATE, blend, bump, grit, jerks, level, lowPass, outdoors, pink, place, ring, shape, silence, soften, strike, sweep, swing,
  thump, varied, white} = require('../synth.cjs');
const {curve, smooth} = require('../math.cjs');
const {slide} = require('./steps.cjs');

// A cast bell as wide as two hands, hung on a post: [tone as a multiple of the prime, seconds to fall to 1/e, gain].
// The tones form no chord. The hum lies an octave under the prime, a minor third and a fifth lie over it, the nominal
// an octave over it. Over them lie the many high tones of the blow. They make the blow sound like metal on metal and
// die in a fraction of a second, the highest first, so the bell is bright for a moment and never sharp. It is one
// bell, so every variant has these tones.
const PRIME = 740;
const BELL = [
  [0.5, 0.95, 0.45], [1, 0.75, 0.8], [1.2, 0.62, 0.9], [1.5, 0.4, 0.4], [2, 0.46, 1.3], [2.52, 0.27, 0.65], [3.01, 0.22, 0.75],
  [3.56, 0.17, 0.6], [4.07, 0.15, 0.7], [4.72, 0.12, 0.55], [5.38, 0.1, 0.6], [6.1, 0.08, 0.42], [6.83, 0.065, 0.45],
  [8.41, 0.042, 0.32], [10.3, 0.028, 0.22],
];
// No bell is quite round, so each low tone is two tones a few hertz apart, and the bell beats slowly.
const TWINS = [0.0031, 0.0022, 0.0027, 0.0018, 0.0024];

// One blow of the clapper. A hard blow wakes more of the high tones; where it lands decides how much of each twin.
// The five low tones change little from blow to blow, because they are what makes this bell this bell.
// The ring of a blow is computed for a few seconds and let go softly at their end, so that its cut makes no click.
function toll(rng, hard) {
  const modes = [];
  BELL.forEach(([tone, decay, amount], index) => {
    const share = amount * rng.vary(index > 4 ? 0.25 : 0.15) * (index > 5 ? hard : 1);
    modes.push([PRIME * tone, decay, share]);
    if (index < TWINS.length) modes.push([PRIME * tone * (1 + TWINS[index]), decay * 0.9, share * rng.range(0.35, 0.9)]);
  });
  const clang = level(shape(ring(bump(0.0003 + 0.0004 * (1 - hard)), modes, 2.7), (time) => smooth((2.7 - time) / 0.5)), 1);
  const tick = level(shape(sweep(white(rng, 0.03), () => 5600, () => 0.9, RATE), strike(0.0003, 0.0035)), 1);
  return place(clang, tick, 0, 0.16 * hard);
}

// The alarm: three quick blows, then the bell rings out.
function bell(rng) {
  const gap = rng.range(0.3, 0.37);
  const target = silence(3.4);
  let at = 0.004;
  for (const hard of [1, rng.range(0.7, 0.85), rng.range(0.85, 1)]) {
    place(target, toll(rng, hard), at, 0.6 + 0.4 * hard);
    at += gap * rng.vary(0.06);
  }
  return outdoors(rng, target, 0.05);
}

// The log on the trestle answers every tooth low and dull, as wet wood does: its tones die at once and give no note
// that would drone through a day of work. The blade sings a little while it runs.
const LOG = [[176, 0.014, 0.55], [262, 0.013, 0.8], [394, 0.011, 0.9], [587, 0.008, 0.75], [846, 0.006, 0.55], [1210, 0.0045, 0.4]];
const BLADE = [[1560, 0.02, 0.8], [2380, 0.016, 1], [3470, 0.011, 0.7], [4900, 0.007, 0.4]];

// One way of the saw through the log. The teeth bite one after the other, fastest in the middle of the way, and each
// bite is a tiny jerk that the log and the blade answer. Sawdust hisses along. A `bite` under 1 is the way back: the
// teeth do not cut there, they are dragged through the cut, so they sound duller and lower.
function cut(rng, seconds, bite) {
  const speed = swing(seconds, rng.range(0.42, 0.55), 1.3);
  // The blade stands still at both ends of its way, so a stroke swells from nothing and ends in nothing.
  const force = (time) => (0.1 + 0.9 * speed(time)) * smooth(time / 0.05) * smooth((seconds - time) / 0.05);
  const teeth = shape(
    jerks(rng, seconds, (time) => 40 + 210 * speed(time), {jitter: 0.22, uneven: 0.55, width: bite < 1 ? 0.0008 : 0.0005}), force,
  );
  const rasp = sweep(teeth, (time) => (1250 + 1100 * speed(time)) * bite, () => 1.1, RATE);
  const dust = shape(sweep(pink(rng, seconds), (time) => 2800 + 1400 * speed(time), () => 0.6, RATE), (time) => speed(time) * speed(time));
  return blend(seconds + 0.08, [
    [level(rasp, 1), 0, 0.9], [level(ring(teeth, varied(rng, LOG, 0.05), seconds + 0.08), 1), 0, 0.36],
    [level(ring(teeth, varied(rng, BLADE, 0.04), seconds + 0.06), 1), 0, 0.13], [level(dust, 1), 0, 0.2],
  ]);
}

// The game starts one stroke with every cycle of the saw picture (0.8 s), so a stroke must be over before the next
// one starts, also when the game plays it a little slower.
const LONGEST = 0.75;

// One full movement of the saw, made for the saw picture: the saw is at the top when the sound starts, cuts on its
// way down, turns at the bottom after 0.4 s and comes back up lighter. The last step takes off the sharp edge of the
// hiss, because this sound runs beside the camp all day.
function saw(rng) {
  const there = rng.range(0.365, 0.385);
  const back = rng.range(0.295, 0.315);
  const turn = rng.range(0.035, 0.045);
  const stroke = outdoors(rng, blend(there + turn + back + 0.1, [
    [cut(rng, there, 1), 0, 1], [cut(rng, back, 0.8), there + turn, rng.range(0.58, 0.66)],
  ]), 0.06);
  return soften(shape(stroke, (time) => smooth((LONGEST - time) / 0.03)), 5000, RATE);
}

// A block of dry wood on the bench.
const BENCH = [
  [212, 0.02, 0.5], [348, 0.024, 0.85], [561, 0.02, 1], [873, 0.014, 0.8], [1320, 0.009, 0.6], [2050, 0.006, 0.4], [3100, 0.004, 0.25],
];

// A mallet drives a chisel into the block, and a chip jumps off.
function knock(rng, hard) {
  const wood = level(ring(bump(0.0007 + 0.0006 * (1 - hard)), varied(rng, BENCH, 0.05), 0.16), 1);
  const mallet = level(thump(rng.range(150, 175), 96, 0.014, 0.0015), 1);
  const chip = level(grit(rng, 0.05, (time) => 900 * strike(0.002, 0.012)(time), {low: 1500, high: 6000, short: 0.0003, long: 0.0015}), 1);
  return blend(0.2, [[wood, 0, 0.9], [mallet, 0, 0.35], [chip, 0.002, 0.18 * hard]]);
}

// A rasp pushed along the grain: finer and quicker teeth than a saw, and the board hums under it.
function rasp(rng, seconds) {
  const speed = swing(seconds, rng.range(0.35, 0.5), 1.5);
  const teeth = shape(jerks(rng, seconds, (time) => 160 + 520 * speed(time), {jitter: 0.3, uneven: 0.7, width: 0.0003}), speed);
  const rub = sweep(teeth, (time) => 1900 + 1500 * speed(time), () => 0.9, RATE);
  const hiss = shape(
    sweep(pink(rng, seconds), (time) => 4200 + 1400 * speed(time), () => 0.6, RATE), (time) => speed(time) * speed(time),
  );
  return blend(seconds + 0.06, [
    [level(rub, 1), 0, 0.8], [level(ring(teeth, varied(rng, BENCH.slice(1, 5), 0.06), seconds + 0.05), 1), 0, 0.3],
    [level(hiss, 1), 0, 0.26],
  ]);
}

// A moment of work at the bench. The variants are three moments: taps and then a stroke, a stroke between two taps, a
// stroke and then taps.
function bench(rng, variant) {
  const stroke = rng.range(0.28, 0.36);
  const gap = rng.range(0.15, 0.19);
  const target = silence(1.2);
  const taps = (from, count) => {
    for (let index = 0; index < count; index++) {
      const blow = knock(rng, index === 0 ? 1 : rng.range(0.6, 0.9));
      place(target, blow, from + index * gap * rng.vary(0.08), index === 0 ? 1 : rng.range(0.6, 0.85));
    }
  };
  if (variant % 3 === 1) {
    taps(0.004, 2);
    place(target, rasp(rng, stroke), 0.064 + 2 * gap, 0.55);
  } else if (variant % 3 === 2) {
    taps(0.004, 1);
    place(target, rasp(rng, stroke), 0.044 + gap, 0.55);
    taps(0.124 + gap + stroke, 1);
  } else {
    place(target, rasp(rng, stroke), 0.004, 0.55);
    taps(0.074 + stroke, 2);
  }
  return outdoors(rng, target, 0.05);
}

// A hand digs in the ground: the fingers push into the soil, pull it loose, and clods and small stones roll off.
function dig(rng) {
  const seconds = rng.range(0.3, 0.38);
  const peak = seconds * rng.range(0.3, 0.45);
  // Soil is duller than the ground under a sole, and the hand sinks in: nothing here starts at once.
  const drag = slide(rng, 'ground', seconds, (time) => curve([[0, 0], [peak, 1], [seconds * 0.75, 0.5], [seconds, 0]], time));
  const pull = level(soften(drag, 3000, RATE), 1);
  const push = level(thump(rng.range(84, 98), 58, 0.03, 0.03, 0.2), 1);
  const soil = level(shape(lowPass(pink(rng, seconds), rng.range(600, 800), RATE), strike(0.05, 0.09)), 1);
  const clods = grit(rng, seconds + 0.25, (time) => 220 * smooth(time / 0.1) * smooth((seconds + 0.25 - time) / 0.3),
    {low: 500, high: 3200, short: 0.0006, long: 0.004, sparse: 15});
  const parts = [[pull, 0.004, 0.75], [push, 0.004, 0.13], [soil, 0.004, 0.5], [level(clods, 1), 0.03, 0.3]];
  return outdoors(rng, blend(seconds + 0.3, parts), 0.05);
}

// The saw has more variants than the others, because it is heard most often: once in 0.8 s, all day.
const cues = [
  {
    id: 'camp.bell', count: 3, loudness: -14, gain: 0.9, pitch: 0.01, spread: 0.05, finish: {fadeOut: 0.35},
    use: 'The alarm bell of the main building: three blows and the ring after them (about 3.5 s)', make: bell,
  },
  {
    id: 'saw.stroke', count: 5, loudness: -21, gain: 0.6, pitch: 0.04, spread: 0.15,
    use: 'One full movement of the saw in the sawmill: the cut down and the lighter way back up (under 0.77 s)', make: saw,
  },
  {
    id: 'workshop.work', count: 3, loudness: -20, gain: 0.6, pitch: 0.05, spread: 0.15,
    use: 'A moment of work at the bench of the workshop: mallet taps and a stroke of the rasp (up to 1 s)', make: bench,
  },
  {
    id: 'forage.dig', count: 3, loudness: -26, gain: 0.55, pitch: 0.08, spread: 0.25,
    use: 'A hand digs in the ground while a gatherer searches it', make: dig,
  },
];

module.exports = {cues};
