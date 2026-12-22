'use strict';

// Hands: the backpack and the pockets, picking up, putting on, and eating.

const {RATE, bandPass, blend, bubbles, bump, grit, jerks, level, lowPass, pink, place, ring, shape, silence, strike, sweep, thump,
  varied, wander, white} = require('../synth.cjs');
const {curve, smooth} = require('../math.cjs');
const {BUCKLE, arc, cloth, jingle} = require('./body.cjs');
const {meat, slap} = require('./melee.cjs');

const CATCH = [[1320, 0.0045, 0.9], [2240, 0.005, 1], [3480, 0.004, 0.8], [5150, 0.003, 0.5], [7400, 0.002, 0.3]];

// A plastic side-release buckle: press, then the two prongs spring free or snap in.
function buckle(rng, gap) {
  const target = silence(gap + 0.09);
  place(target, level(ring(bump(0.0007), varied(rng, CATCH, 0.08), 0.06), 1), 0.002, 0.45);
  place(target, level(ring(bump(0.0003), varied(rng, CATCH, 0.08), 0.06), 1), 0.002 + gap, 1);
  place(target, slap(rng, 3300, 0.002), 0.002 + gap, 0.25);
  return target;
}

// A zip: the slider clicks over one tooth after another, so its pitch is the pulling speed.
function zip(rng, seconds, speed) {
  const teeth = jerks(rng, seconds, (time) => 60 + 230 * speed(time), {jitter: 0.09, uneven: 0.45, width: 0.0004});
  const metal = ring(teeth, varied(rng, [[2350, 0.0011, 0.8], [3600, 0.0009, 1], [5400, 0.0007, 0.8], [7600, 0.0005, 0.4]], 0.05), seconds);
  const body = sweep(teeth, () => 780, () => 1.4, RATE);
  const cover = shape(sweep(pink(rng, seconds), () => 2600, () => 0.7, RATE), speed);
  const ends = (time) => smooth(time / 0.02) * smooth((seconds - time) / 0.02) * (0.4 + 0.6 * speed(time));
  return blend(seconds, [[level(shape(metal, ends), 1), 0, 0.6], [level(shape(body, ends), 1), 0, 0.35], [level(cover, 1), 0, 0.24]]);
}

// A heavy canvas flap thrown over: a dull puff inside the rustle.
function flap(rng, seconds) {
  const puff = level(shape(lowPass(pink(rng, seconds), 420, RATE), strike(0.02, 0.05, seconds * 0.45)), 1);
  return blend(seconds + 0.1, [[cloth(rng, seconds, arc(seconds, 0.5), {bright: 0.7, heavy: 0.25}), 0, 0.8], [puff, 0, 0.5]]);
}

function bagOpen(rng) {
  const target = silence(1.05);
  place(target, buckle(rng, rng.range(0.028, 0.04)), 0.005, 0.5);
  place(target, buckle(rng, rng.range(0.028, 0.04)), rng.range(0.13, 0.17), 0.42);
  const pull = rng.range(0.3, 0.36);
  place(target, zip(rng, pull, (time) => curve([[0, 0.2], [pull * 0.55, 1], [pull, 0.45]], time)), rng.range(0.25, 0.29), 0.5);
  place(target, flap(rng, 0.34), rng.range(0.58, 0.63), 0.75);
  place(target, cloth(rng, 0.5, arc(0.5, 0.4), {bright: 0.8}), 0, 0.16);
  return target;
}

function bagClose(rng) {
  const target = silence(0.95);
  place(target, flap(rng, 0.3), 0, 0.75);
  const pull = rng.range(0.24, 0.3);
  place(target, zip(rng, pull, (time) => curve([[0, 0.5], [pull * 0.4, 1], [pull, 0.6]], time)), rng.range(0.25, 0.29), 0.45);
  place(target, buckle(rng, rng.range(0.018, 0.026)), rng.range(0.63, 0.68), 0.55);
  place(target, level(thump(135, 95, 0.02, 0.004), 1), 0.73, 0.18);
  return target;
}

// Searching: the hand pushes things aside inside a canvas bag.
function rummage(rng) {
  const seconds = rng.range(0.34, 0.5);
  const target = cloth(rng, seconds, (time) => 0.45 + 0.55 * arc(seconds, rng.range(0.3, 0.6))(time), {bright: 0.72, heavy: 0.22});
  shape(target, (time) => 0.6 * smooth(time / 0.05) * smooth((seconds - time) / 0.1));
  const things = [
    () => level(
      ring(bump(0.0012), varied(rng, [[330, 0.009, 0.8], [610, 0.009, 1], [1040, 0.007, 0.8], [1750, 0.005, 0.5]], 0.15), 0.08),
      1,
    ),
    () => level(ring(bump(0.0007), varied(rng, BUCKLE, 0.2), 0.08), 1),
    () => level(shape(lowPass(pink(rng, 0.1), 650, RATE), strike(0.004, 0.014)), 1),
  ];
  for (let index = 0; index < 5; index++) {
    place(target, rng.pick(things)(), rng.range(0.03, seconds - 0.09), rng.range(0.08, 0.3));
  }
  return target;
}

function pocketOpen(rng) {
  const seconds = rng.range(0.2, 0.26);
  return blend(seconds + 0.05, [
    [cloth(rng, seconds, arc(seconds, 0.4), {heavy: 0.1}), 0, 0.7], [
      level(shape(lowPass(pink(rng, 0.1), 700, RATE), strike(0.004, 0.016)), 1), 0.02, 0.3,
    ],
    [level(ring(bump(0.0005), varied(rng, CATCH, 0.1), 0.04), 1), rng.range(0.05, 0.08), 0.12],
  ]);
}

function pocketSearch(rng) {
  const seconds = rng.range(0.26, 0.36);
  const target = cloth(
    rng, seconds,
    (time) => Math.max(arc(seconds * 0.55, 0.4)(time), 0.8 * arc(seconds * 0.5, 0.5)(time - seconds * 0.48)),
    {heavy: 0.14},
  );
  place(target, jingle(rng, seconds * 0.4, 2), seconds * 0.3, 0.07);
  return target;
}

// The hand pats the pocket flat.
function pat(rng) {
  const target = silence(0.32);
  const tap = () => blend(
    0.14,
    [[meat(rng, 620, 0.012), 0, 0.7], [slap(rng, 1500, 0.004), 0, 0.22], [cloth(rng, 0.1, arc(0.1, 0.25)), 0, 0.3]],
  );
  place(target, tap(), 0, 0.8);
  place(target, tap(), rng.range(0.12, 0.15), 0.6);
  return target;
}

// Fingers close around something and lift it.
function grab(rng) {
  const seconds = rng.range(0.22, 0.28);
  return blend(seconds + 0.08, [
    [meat(rng, 900, 0.01), 0.004, 0.5], [slap(rng, 1900, 0.0035), 0.004, 0.24],
    [grit(rng, 0.1, (time) => 900 * strike(0.004, 0.02)(time), {low: 800, high: 4800, short: 0.0003, long: 0.002}), 0.002, 0.25],
    [cloth(rng, seconds, arc(seconds, 0.55)), 0.02, 0.42],
  ]);
}

function wearCloth(rng) {
  const seconds = rng.range(0.46, 0.56);
  const speed = (time) => Math.max(arc(seconds * 0.5, 0.45)(time), 0.85 * arc(seconds * 0.55, 0.4)(time - seconds * 0.42));
  return blend(seconds + 0.02, [[cloth(rng, seconds, speed, {bright: 0.9, heavy: 0.18}), 0, 1]]);
}

function wearArmor(rng) {
  const target = silence(0.75);
  place(target, wearCloth(rng), 0, 0.42);
  place(target, meat(rng, 480, 0.024), 0.09, 0.45);
  place(target, jingle(rng, 0.26, 7), 0.07, 0.24);
  place(target, buckle(rng, 0.022), rng.range(0.47, 0.54), 0.42);
  return target;
}

// Taking a weapon in hand: the grip, and a touch of the blade or the wood.
function wield(rng) {
  const target = silence(0.45);
  const steel = shape(sweep(white(rng, 0.2), (time) => 3300 + 2400 * time / 0.2, () => 3.4, RATE), arc(0.2, 0.6));
  place(target, level(steel, 1), 0, 0.2);
  place(target, cloth(rng, 0.2, arc(0.2, 0.4)), 0, 0.3);
  place(target, meat(rng, 850, 0.013), 0.17, 0.6);
  place(target, slap(rng, 1700, 0.004), 0.17, 0.3);
  place(
    target,
    level(ring(bump(0.001), varied(rng, [[480, 0.01, 0.8], [870, 0.009, 1], [1510, 0.007, 0.7], [2600, 0.012, 0.35]], 0.1), 0.1), 1),
    0.172, 0.22,
  );
  return target;
}

// Teeth through something crisp, heard through the jaw.
function bite(rng) {
  const target = silence(0.36);
  const parts = [[0.004, 1], [rng.range(0.05, 0.075), rng.range(0.45, 0.8)], [rng.range(0.11, 0.15), rng.range(0.25, 0.5)]];
  for (const [at, weight] of parts) {
    const crisp = grit(
      rng, 0.13, (time) => 2300 * strike(0.003, 0.02)(time),
      {low: 900, high: 6200, short: 0.0004, long: 0.0026, contrast: 2.5},
    );
    place(target, level(crisp, 1), at, 0.55 * weight);
    const jaw = level(bandPass(Float64Array.from(crisp), 780, 1.3, RATE), 1);
    place(target, jaw, at, 0.42 * weight);
  }
  place(target, meat(rng, 420, 0.018), 0.004, 0.22);
  return target;
}

// Chewing with the mouth closed: soft crumbs and spit.
function chew(rng) {
  const seconds = rng.range(0.24, 0.32);
  const press = arc(seconds, rng.range(0.35, 0.5));
  const crumbs = grit(rng, seconds, (time) => 900 * press(time), {low: 420, high: 2600, short: 0.0006, long: 0.003});
  const wet = bubbles(rng, seconds, (time) => 380 * press(time), {low: 380, high: 1500, cycles: 2.4});
  const uneven = wander(rng, seconds, 30, 0.6);
  const mush = shape(sweep(pink(rng, seconds), () => 720, () => 0.9, RATE), (time) => press(time) * uneven(time));
  return lowPass(blend(seconds, [[level(crumbs, 1), 0, 0.5], [level(wet, 1), 0, 0.3], [level(mush, 1), 0, 0.5]]), 3800, RATE);
}

function swallow(rng) {
  const target = silence(0.42);
  const gulp = level(ring(bump(0.004), varied(rng, [[190, 0.014, 0.8], [330, 0.016, 1], [540, 0.01, 0.5]], 0.08), 0.14), 1);
  place(target, gulp, 0.05, 0.6);
  place(
    target,
    level(ring(bump(0.003), varied(rng, [[260, 0.012, 0.8], [470, 0.013, 1], [760, 0.008, 0.5]], 0.08), 0.12), 1),
    0.05 + rng.range(0.08, 0.11), 0.45,
  );
  const throat = shape(sweep(pink(rng, 0.3), (time) => 520 + 900 * time, () => 1.2, RATE), arc(0.3, 0.45));
  place(target, level(throat, 1), 0, 0.3);
  place(target, level(bubbles(rng, 0.2, (time) => 260 * arc(0.2, 0.4)(time), {low: 420, high: 1200}), 1), 0.05, 0.16);
  return target;
}

const cues = [
  {
    id: 'bag.open', count: 3, loudness: -22, gain: 0.5, pitch: 0.04, spread: 0.1,
    use: 'The pack: buckles, zip, flap (about 0.95 s)', make: bagOpen,
  },
  {
    id: 'bag.search', count: 6, loudness: -25, gain: 0.35, pitch: 0.08, spread: 0.25,
    use: 'One movement of the hand inside the pack; repeat every 0.7 to 1.6 s', make: rummage,
  },
  {
    id: 'bag.close', count: 3, loudness: -22, gain: 0.5, pitch: 0.04, spread: 0.1,
    use: 'The pack: flap, zip, buckle (about 0.8 s)', make: bagClose,
  },
  {id: 'pocket.open', count: 3, loudness: -26, gain: 0.35, pitch: 0.06, spread: 0.2, use: 'A pocket or pouch is opened', make: pocketOpen},
  {
    id: 'pocket.search', count: 4, loudness: -27, gain: 0.3, pitch: 0.08, spread: 0.25,
    use: 'The hand moves inside a pocket; repeat every 0.8 to 1.8 s', make: pocketSearch,
  },
  {id: 'pocket.close', count: 3, loudness: -25, gain: 0.35, pitch: 0.06, spread: 0.2, use: 'The pocket is patted flat', make: pat},
  {id: 'hand.grab', count: 5, loudness: -24, gain: 0.4, pitch: 0.08, spread: 0.2, use: 'Reaching for and picking up a thing', make: grab},
  {
    id: 'equip.cloth', count: 3, loudness: -24, gain: 0.42, pitch: 0.06, spread: 0.15,
    use: 'Clothes, gloves, boots or a cap are put on or taken off', make: wearCloth,
  },
  {
    id: 'equip.armor', count: 3, loudness: -22, gain: 0.46, pitch: 0.05, spread: 0.12,
    use: 'Armor, helmet, belt or pack is put on or taken off', make: wearArmor,
  },
  {
    id: 'equip.weapon', count: 4, loudness: -23, gain: 0.42, pitch: 0.06, spread: 0.15,
    use: 'A weapon or bow is taken in hand', make: wield,
  },
  {id: 'eat.bite', count: 5, loudness: -22, gain: 0.42, pitch: 0.08, spread: 0.2, use: 'The first bite', make: bite},
  {id: 'eat.chew', count: 5, loudness: -27, gain: 0.32, pitch: 0.08, spread: 0.25, use: 'One chew; repeat every 0.28 to 0.4 s', make: chew},
  {id: 'eat.swallow', count: 3, loudness: -28, gain: 0.3, pitch: 0.06, spread: 0.15, use: 'Swallowing at the end', make: swallow},
];

module.exports = {cues};
