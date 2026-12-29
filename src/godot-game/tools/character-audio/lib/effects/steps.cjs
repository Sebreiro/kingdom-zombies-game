'use strict';

// Feet: steps on nine grounds in three gaits, take-off, landings, turning scuffs and skids. A step is two contacts, the
// heel and the ball of the foot; running joins them, walking backward puts the ball down first and drags it.

const {blend, bubbles, bump, grit, level, lowPass, pink, place, ring, shape, silence, strike, sweep, thump, varied, wander,
  white, outdoors} = require('../synth.cjs');
const {curve, smooth} = require('../math.cjs');

const WOOD = [
  [92, 0.022, 0.2], [151, 0.024, 0.36], [203, 0.022, 0.4], [236, 0.021, 0.5], [291, 0.018, 0.5], [347, 0.018, 0.65],
  [431, 0.015, 0.6], [512, 0.014, 0.75], [628, 0.012, 0.6], [742, 0.011, 0.8], [905, 0.009, 0.7], [1090, 0.008, 0.85],
  [1340, 0.007, 0.7], [1630, 0.006, 0.8], [2010, 0.005, 0.65], [2480, 0.0045, 0.75], [3150, 0.0036, 0.55], [3950, 0.003, 0.45],
];
const STONE = [
  [148, 0.01, 0.16], [410, 0.006, 0.34], [1240, 0.0045, 0.35], [1980, 0.0042, 0.4], [2870, 0.0036, 0.42], [3920, 0.003, 0.3],
  [5350, 0.0024, 0.2],
];
// A dry twig that breaks under the sole.
const TWIG = [[760, 0.006, 0.5], [1420, 0.005, 0.7], [2380, 0.004, 0.6], [3900, 0.003, 0.4]];
const METAL = [
  [138, 0.04, 0.25], [226, 0.06, 0.45], [371, 0.075, 0.6], [548, 0.08, 0.6], [823, 0.07, 0.55], [1187, 0.06, 0.5],
  [1694, 0.048, 0.42], [2411, 0.036, 0.36], [3370, 0.026, 0.28], [4720, 0.018, 0.2],
];

// One contact of the sole with the ground. `weight` is how hard, `soft` how slowly the foot rolls on.
const CONTACT = {
  ground(rng, weight, soft) {
    const seconds = 0.2;
    const body = level(thump(rng.range(98, 118), rng.range(56, 66), 0.02 + 0.012 * weight, 0.003 + soft * 0.004, seconds), 1);
    const soil = level(
      shape(lowPass(pink(rng, seconds), rng.range(850, 1250), 44100), strike(0.0015 + soft * 0.006, 0.014 + soft * 0.01)),
      1,
    );
    const litter = level(grit(rng, seconds, (t) => 2600 * strike(0.003 + soft * 0.012, 0.022 + soft * 0.02)(t),
      {low: 750, high: 6200, short: 0.0004, long: 0.0028}), 1);
    const press = level(
      shape(sweep(white(rng, seconds), () => rng.range(1500, 1900), () => 0.6, 44100), strike(0.001 + soft * 0.006, 0.007 + soft * 0.02)),
      1,
    );
    return blend(seconds, [[body, 0, 0.2 * weight * weight], [soil, 0, 0.42 * weight], [litter, 0.001, 0.4], [press, 0, 0.34]]);
  },
  wood(rng, weight, soft) {
    const seconds = 0.26;
    const force = bump(0.0006 + soft * 0.0016);
    const plank = level(ring(force, varied(rng, WOOD, 0.06), seconds), 1);
    const sole = level(
      shape(sweep(white(rng, seconds), () => 2300, () => 0.8, 44100), strike(0.0006 + soft * 0.004, 0.004 + soft * 0.01)),
      1,
    );
    const hollow = level(thump(118, 84, 0.028, 0.003, seconds), 1);
    return blend(seconds, [[plank, 0, 0.8 * weight], [sole, 0, 0.36 - 0.1 * soft], [hollow, 0.001, 0.14 * weight]]);
  },
  stone(rng, weight, soft) {
    const seconds = 0.14;
    const force = bump(0.0006 + soft * 0.0022);
    const block = level(ring(force, varied(rng, STONE, 0.07), seconds), 1);
    const sole = level(
      shape(sweep(white(rng, seconds), () => rng.range(2100, 2700), () => 0.7, 44100), strike(0.0005 + soft * 0.004, 0.005 + soft * 0.012)),
      1,
    );
    const grains = level(grit(rng, seconds, (t) => 1700 * strike(0.002, 0.02 + soft * 0.02)(t),
      {low: 2100, high: 8200, short: 0.0002, long: 0.0012}), 1);
    const body = level(thump(104, 68, 0.016, 0.002, seconds), 1);
    return blend(seconds, [[block, 0, 0.62 * weight], [sole, 0, 0.3], [grains, 0.002, 0.26], [body, 0, 0.09 * weight]]);
  },
  metal(rng, weight, soft) {
    const seconds = 0.42;
    const force = bump(0.0008 + soft * 0.003);
    const sheet = level(ring(force, varied(rng, METAL, 0.035), seconds), 1);
    const sole = level(
      shape(sweep(white(rng, seconds), () => 2600, () => 0.7, 44100), strike(0.0005 + soft * 0.004, 0.004 + soft * 0.01)),
      1,
    );
    const loose = level(ring(bump(0.0007), varied(rng, METAL.slice(3), 0.05), seconds), 1);
    return blend(seconds, [[sheet, 0, 0.75 * weight], [sole, 0, 0.18], [loose, rng.range(0.018, 0.034), 0.13 * weight]]);
  },
  // Meadow: the turf gives way with a soft thump, and the blades brush the shoe.
  grass(rng, weight, soft) {
    const seconds = 0.24;
    const body = level(thump(rng.range(88, 104), rng.range(52, 60), 0.024 + 0.012 * weight, 0.005 + soft * 0.005, seconds), 1);
    const turf = level(
      shape(lowPass(pink(rng, seconds), rng.range(520, 760), 44100), strike(0.004 + soft * 0.008, 0.02 + soft * 0.012)),
      1,
    );
    const brush = rng.range(2100, 2900);
    const blades = level(
      shape(sweep(white(rng, seconds), () => brush, () => 0.9, 44100), strike(0.006 + soft * 0.014, 0.03 + soft * 0.03)),
      1,
    );
    const stems = level(grit(rng, seconds, (t) => 900 * strike(0.006 + soft * 0.012, 0.035 + soft * 0.02)(t),
      {low: 1800, high: 7500, short: 0.0003, long: 0.0016}), 1);
    return blend(seconds, [[body, 0, 0.24 * weight * weight], [turf, 0, 0.5 * weight], [blades, 0.002, 0.24], [stems, 0.003, 0.14]]);
  },
  // Forest floor: dry leaves crunch in hundreds of ticks, and now and then a twig breaks.
  leaves(rng, weight, soft) {
    const seconds = 0.3;
    const body = level(thump(rng.range(92, 110), rng.range(54, 62), 0.018 + 0.01 * weight, 0.004 + soft * 0.004, seconds), 1);
    const crunch = level(grit(rng, seconds, (t) => 5200 * strike(0.004 + soft * 0.014, 0.04 + soft * 0.03)(t),
      {low: 1400, high: 9000, short: 0.0003, long: 0.0022, contrast: 4}), 1);
    const dry = rng.range(4200, 5600);
    const rustle = level(
      shape(sweep(white(rng, seconds), () => dry, () => 0.6, 44100), strike(0.004 + soft * 0.01, 0.045 + soft * 0.03)),
      1,
    );
    const parts = [[body, 0, 0.14 * weight * weight], [crunch, 0.001, 0.62], [rustle, 0.002, 0.3]];
    if (rng.next() < 0.3) {
      parts.push([level(ring(bump(0.0004), varied(rng, TWIG, 0.15), 0.08), 1), rng.range(0.01, 0.05), 0.3 * weight]);
    }
    return blend(seconds, parts);
  },
  // Gravel: pebbles knock and grind against each other.
  gravel(rng, weight, soft) {
    const seconds = 0.26;
    const stones = level(grit(rng, seconds, (t) => 3400 * strike(0.002 + soft * 0.008, 0.03 + soft * 0.025)(t),
      {low: 2200, high: 9500, short: 0.0002, long: 0.0014, contrast: 2.2}), 1);
    const knocks = level(grit(rng, seconds, (t) => 420 * strike(0.002, 0.04 + soft * 0.02)(t),
      {low: 700, high: 2600, short: 0.0012, long: 0.005, contrast: 2, sparse: 20}), 1);
    const rub = rng.range(2400, 3200);
    const grind = level(
      shape(sweep(pink(rng, seconds), () => rub, () => 0.8, 44100), strike(0.003 + soft * 0.008, 0.03 + soft * 0.02)),
      1,
    );
    const body = level(thump(rng.range(100, 118), 66, 0.014, 0.003, seconds), 1);
    return blend(seconds, [[stones, 0.001, 0.6], [knocks, 0.002, 0.42 * weight], [grind, 0, 0.3], [body, 0, 0.24 * weight]]);
  },
  // Mud: the foot sinks with a low thump, the mud closes around it and lets go with a suck.
  mud(rng, weight, soft) {
    const seconds = 0.34;
    const body = level(thump(rng.range(84, 98), rng.range(46, 54), 0.03 + 0.014 * weight, 0.006 + soft * 0.006, seconds), 1);
    const squelch = level(
      shape(
        sweep(pink(rng, seconds), (t) => 520 + 900 * curve([[0, 0], [0.03, 1], [0.12, 0.35], [seconds, 0.2]], t), () => 2.2, 44100),
        strike(0.006 + soft * 0.01, 0.05 + soft * 0.03),
      ),
      1,
    );
    const wet = level(bubbles(rng, seconds, (t) => 260 * strike(0.008, 0.07)(t), {low: 300, high: 1500, rise: 0.6, sparse: 20}), 1);
    const smack = level(shape(lowPass(white(rng, seconds), 2400, 44100), strike(0.001, 0.006 + soft * 0.01)), 1);
    return blend(seconds, [[body, 0, 0.3 * weight * weight], [squelch, 0.002, 0.55], [wet, 0.01, 0.4], [smack, 0, 0.2 * weight]]);
  },
  // Ash and burnt earth: a muffled puff of powder, and brittle cinders that break.
  ash(rng, weight, soft) {
    const seconds = 0.26;
    const body = level(thump(rng.range(80, 94), rng.range(50, 58), 0.022 + 0.01 * weight, 0.006 + soft * 0.005, seconds), 1);
    const puff = level(
      shape(lowPass(pink(rng, seconds), rng.range(1300, 1700), 44100), strike(0.006 + soft * 0.012, 0.04 + soft * 0.025)),
      1,
    );
    const cinders = level(grit(rng, seconds, (t) => 700 * strike(0.004 + soft * 0.01, 0.05 + soft * 0.02)(t),
      {low: 2600, high: 7000, short: 0.0004, long: 0.003, contrast: 5, sparse: 30}), 1);
    const fine = rng.range(5200, 6400);
    const dust = level(shape(sweep(white(rng, seconds), () => fine, () => 0.5, 44100), strike(0.01 + soft * 0.015, 0.06)), 1);
    return blend(seconds, [[body, 0, 0.2 * weight * weight], [puff, 0, 0.6 * weight], [cinders, 0.002, 0.3], [dust, 0.004, 0.12]]);
  },
};

// The sole sliding over the ground: noise and grains that follow the sliding speed.
const SLIDE = {
  ground: {center: 1750, quality: 0.7, low: 900, high: 6500, grains: 2400, hiss: 0.8},
  wood: {center: 1150, quality: 0.9, low: 700, high: 4200, grains: 700, hiss: 1},
  stone: {center: 2700, quality: 0.8, low: 1900, high: 8500, grains: 2100, hiss: 0.7},
  metal: {center: 2200, quality: 1.3, low: 1500, high: 7000, grains: 800, hiss: 1},
  grass: {center: 3200, quality: 0.8, low: 1800, high: 7000, grains: 900, hiss: 1},
  leaves: {center: 3800, quality: 0.6, low: 1400, high: 9000, grains: 3600, hiss: 0.7},
  gravel: {center: 2600, quality: 0.8, low: 2000, high: 9000, grains: 3000, hiss: 0.6},
  mud: {center: 700, quality: 1.6, low: 300, high: 1800, grains: 300, hiss: 1},
  ash: {center: 1500, quality: 0.6, low: 2400, high: 6500, grains: 500, hiss: 0.9},
};

function slide(rng, surface, seconds, speed) {
  const {center, quality, low, high, grains, hiss} = SLIDE[surface];
  const rough = wander(rng, seconds, 70, 0.55);
  const slow = wander(rng, seconds, 14, 0.3);
  const rub = sweep(pink(rng, seconds), (t) => center * (0.65 + 0.5 * speed(t)), () => quality, 44100);
  shape(rub, (t) => speed(t) * rough(t) * slow(t));
  const ticks = grit(rng, seconds, (t) => grains * speed(t) * slow(t), {low, high, short: 0.0003, long: 0.002});
  return blend(seconds, [[level(rub, 1), 0, 0.62 * hiss], [level(ticks, 1), 0, 0.6]]);
}

function walk(rng, surface) {
  const gap = rng.range(0.082, 0.112);
  const contact = CONTACT[surface];
  const roll = slide(rng, surface, gap + 0.1, (t) => 0.5 * curve([[0, 0], [gap * 0.7, 0.5], [gap, 1], [gap + 0.1, 0]], t));
  return outdoors(rng, blend(0.62, [
    [contact(rng, 1, 0), 0.004, 1], [contact(rng, 0.62, 0.8), 0.004 + gap, rng.range(0.42, 0.56)],
    [roll, 0.004, rng.range(0.05, 0.09)],
  ]));
}

function run(rng, surface) {
  const gap = rng.range(0.028, 0.042);
  const contact = CONTACT[surface];
  const push = slide(rng, surface, 0.13, (t) => curve([[0, 0], [0.03, 1], [0.13, 0]], t));
  return outdoors(rng, blend(0.6, [
    [contact(rng, 1.25, 0.1), 0.004, 1], [contact(rng, 1, 0.45), 0.004 + gap, rng.range(0.6, 0.78)],
    [push, 0.05, rng.range(0.13, 0.2)],
  ]));
}

function back(rng, surface) {
  const drag = rng.range(0.1, 0.14);
  const gap = drag + rng.range(0.055, 0.085);
  const contact = CONTACT[surface];
  const scuff = slide(rng, surface, drag + 0.05, (t) => curve([[0, 0], [0.03, 0.6], [drag, 1], [drag + 0.05, 0]], t));
  return outdoors(rng, blend(0.62, [
    [scuff, 0, rng.range(0.3, 0.42)], [contact(rng, 0.6, 1), drag, rng.range(0.55, 0.7)],
    [contact(rng, 0.9, 0.35), gap, rng.range(0.6, 0.75)],
  ]));
}

function takeOff(rng) {
  const push = slide(rng, 'ground', 0.16, (t) => curve([[0, 0], [0.07, 1], [0.12, 0.7], [0.16, 0]], t));
  const press = level(thump(74, 96, 0.045, 0.02, 0.2), 1);
  const soil = level(shape(lowPass(pink(rng, 0.2), 520, 44100), strike(0.03, 0.035)), 1);
  return outdoors(rng, blend(0.4, [
    [push, 0, 0.8], [press, 0.02, 0.2], [soil, 0.02, 0.4], [CONTACT.ground(rng, 0.5, 0.6), 0.1, 0.35],
  ]));
}

function landing(rng, heavy) {
  const seconds = heavy ? 0.95 : 0.55;
  const gap = rng.range(0.012, 0.026);
  const target = silence(seconds);
  const deep = thump(heavy ? 104 : 112, heavy ? 57 : 66, heavy ? 0.05 : 0.03, 0.004, heavy ? 0.4 : 0.25);
  place(target, level(deep, 1), 0.003, heavy ? 0.6 : 0.34);
  const dull = shape(lowPass(pink(rng, 0.4), heavy ? 420 : 560, 44100), strike(0.003, heavy ? 0.05 : 0.028));
  place(target, level(dull, 1), 0.002, heavy ? 0.7 : 0.45);
  place(target, CONTACT.ground(rng, 1.3, 0.1), 0.002, 0.8);
  place(target, CONTACT.ground(rng, 1.2, 0.3), 0.002 + gap, 0.7);
  const spray = grit(rng, seconds - 0.05, (t) => (heavy ? 1900 : 1100) * strike(0.01, heavy ? 0.085 : 0.05)(t),
    {low: 900, high: 6800, short: 0.0003, long: 0.0024});
  place(target, level(spray, 1), 0.01, heavy ? 0.42 : 0.3);
  if (heavy) {
    const weight = level(shape(lowPass(pink(rng, 0.4), 260, 44100), strike(0.006, 0.07)), 1);
    place(target, weight, 0.004, 0.4);
    // Clods and twigs that fall back down.
    const debris = grit(
      rng, 0.6, (t) => 130 * curve([[0, 0], [0.12, 1], [0.6, 0]], t),
      {low: 500, high: 3600, short: 0.0008, long: 0.005, sparse: 8},
    );
    place(target, level(debris, 1), 0.16, 0.13);
  }
  return outdoors(rng, target, 0.07);
}

const scuff = (rng) => {
  const seconds = rng.range(0.15, 0.2);
  const peak = seconds * rng.range(0.3, 0.45);
  const twist = slide(rng, 'ground', seconds, (t) => curve([[0, 0], [peak, 1], [seconds * 0.7, 0.55], [seconds, 0]], t));
  return outdoors(rng, blend(seconds + 0.16, [
    [twist, 0, 1], [CONTACT.ground(rng, 0.55, 0.9), seconds * 0.78, 0.4],
  ]));
};

const skid = (rng) => {
  const seconds = rng.range(0.42, 0.56);
  const speed = (t) => curve([[0, 0], [0.018, 1], [seconds * 0.45, 0.72], [seconds, 0]], t);
  const long = slide(rng, 'ground', seconds, speed);
  const plough = level(shape(lowPass(pink(rng, seconds), 480, 44100), (t) => speed(t)), 1);
  const pebbles = grit(rng, seconds + 0.2, (t) => 240 * smooth(t / 0.08) * smooth((seconds + 0.2 - t) / 0.3),
    {low: 1300, high: 5200, short: 0.0006, long: 0.004, sparse: 20});
  return outdoors(rng, blend(seconds + 0.3, [
    [CONTACT.ground(rng, 1.1, 0.2), 0, 0.6], [long, 0.004, 0.85], [plough, 0.004, 0.42], [level(pebbles, 1), 0.02, 0.3],
    [CONTACT.ground(rng, 0.7, 0.6), seconds * 0.86, 0.3],
  ]));
};

// The kinds of ground of the map (the ground art generator names the same ones in `step`) and what a structure is
// made of.
const SURFACES = {
  ground: 'trodden earth and bare soil', wood: 'planks and floors', stone: 'stone and packed rubble',
  metal: 'metal plates and grates', grass: 'meadow grass', leaves: 'the dry leaves and twigs of the forest floor',
  gravel: 'loose gravel and pebbles', mud: 'wet mud', ash: 'ash and burnt earth',
};
const LOUDNESS = {ground: -24, wood: -23, stone: -24, metal: -23, grass: -25, leaves: -23.5, gravel: -23, mud: -24, ash: -25.5};

const cues = Object.keys(SURFACES).flatMap((surface) => [
  {
    id: 'step.' + surface + '.walk', count: 6, loudness: LOUDNESS[surface], gain: 0.62, pitch: 0.06, spread: 0.2,
    use: 'Heel contact of a walking step on ' + SURFACES[surface], make: (rng) => walk(rng, surface),
  },
  {
    id: 'step.' + surface + '.run', count: 6, loudness: LOUDNESS[surface] + 3, gain: 0.75, pitch: 0.06, spread: 0.2,
    use: 'Foot contact of a jogging or running step on ' + SURFACES[surface], make: (rng) => run(rng, surface),
  },
  {
    id: 'step.' + surface + '.back', count: 5, loudness: LOUDNESS[surface] - 1, gain: 0.6, pitch: 0.06, spread: 0.2,
    use: 'A backward step on ' + SURFACES[surface] + '; the drag starts about 0.12 s before the contact', make: (rng) => back(rng, surface),
  },
]).concat([
  {id: 'jump.takeoff', count: 4, loudness: -22, gain: 0.7, pitch: 0.05, spread: 0.15, use: 'The feet push off the ground', make: takeOff},
  {
    id: 'land.light', count: 4, loudness: -19, gain: 0.75, pitch: 0.05, spread: 0.15,
    use: 'Landing after an ordinary jump', make: (rng) => landing(rng, false),
  },
  {
    id: 'land.heavy', count: 4, loudness: -15.5, gain: 0.9, pitch: 0.05, spread: 0.1,
    use: 'Landing after a high fall or with a heavy load', make: (rng) => landing(rng, true),
  },
  {id: 'turn.scuff', count: 5, loudness: -25, gain: 0.6, pitch: 0.08, spread: 0.25, use: 'The foot turns on the spot', make: scuff},
  {id: 'turn.skid', count: 4, loudness: -21, gain: 0.7, pitch: 0.06, spread: 0.15, use: 'Braking and reversing at a run', make: skid},
]);

module.exports = {CONTACT, cues, slide};
